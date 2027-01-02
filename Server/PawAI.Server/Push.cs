using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Online;

namespace PawAI.Server
{
    public enum PushResult { Sent, Gone, Retry, Failed }

    /// <summary>
    /// Gửi thông báo đẩy qua Firebase Cloud Messaging (Android) và Apple Push Notification service (iPhone) bằng HttpClient có sẵn của .NET, không thêm gói nào.
    /// Khóa nằm ở file ngoài git (Server/README.md mục 12). Thiếu khóa bên nào thì bên đó tắt.
    /// </summary>
    public sealed class PushSender : IDisposable
    {
        private const string FcmScope = "https://www.googleapis.com/auth/firebase.messaging";
        private const string ApnsHost = "https://api.push.apple.com", ApnsSandboxHost = "https://api.sandbox.push.apple.com";

        /// <summary>Mọi lời xin dùng chung 1 mã: thông báo mới thay thông báo cũ, không xếp chồng.</summary>
        public const string Collapse = "visit";

        private readonly ServerOptions _opt;
        private readonly ITimeProvider _time;
        private readonly ILogger _log;
        private readonly HttpClient _http;
        private readonly GoogleAccount _google;
        private readonly string _apnsPem;
        private readonly object _jwtGate = new object();
        private string _jwt;
        private DateTime _jwtUntil;

        public PushSender(ServerOptions opt, ITimeProvider time, ILoggerFactory logs)
        {
            _opt = opt;
            _time = time;
            _log = logs.CreateLogger("PawAI.Push");
            _http = opt.PushHttp != null ? new HttpClient(opt.PushHttp, false) : new HttpClient(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromHours(1) });
            _http.Timeout = TimeSpan.FromSeconds(10);
            if (!string.IsNullOrWhiteSpace(opt.FcmKeyFile) || !string.IsNullOrWhiteSpace(opt.FcmAppFile))
                try
                {
                    FcmApp app = ReadFcmApp(opt.FcmAppFile, opt.GooglePackage);
                    _google = new GoogleAccount(opt.FcmKeyFile, FcmScope);
                    if (_google.ProjectId != app.ProjectId) throw new InvalidOperationException("2 file thuộc 2 dự án Firebase khác nhau");
                    Info.Fcm = app;
                }
                catch (Exception e)
                {
                    _log.LogError("Thông báo Android tắt, chưa đọc được file Firebase: {Error}", e.Message);
                }
            if (!string.IsNullOrWhiteSpace(opt.ApnsKeyFile))
                try
                {
                    _apnsPem = File.ReadAllText(opt.ApnsKeyFile);
                    using (ECDsa k = ECDsa.Create()) k.ImportFromPem(_apnsPem);
                    if (string.IsNullOrWhiteSpace(opt.ApnsKeyId) || string.IsNullOrWhiteSpace(opt.ApnsTeamId)) throw new InvalidOperationException("thiếu Key ID hoặc Team ID");
                    Info.Apns = true;
                }
                catch (Exception e)
                {
                    _log.LogError("Thông báo iPhone tắt, chưa đọc được khóa APNs: {Error}", e.Message);
                }
            _log.LogInformation("Thông báo đẩy: Android {A}, iPhone {I}", Info.Fcm != null ? "bật" : "tắt", Info.Apns ? "bật" : "tắt");
        }

        public PushInfo Info { get; } = new PushInfo();
        public bool Any => Info.Fcm != null || Info.Apns;

        /// <summary>Địa chỉ máy gửi lên có đúng dạng của loại máy mà máy chủ này gửi được không (địa chỉ Apple nằm trong đường dẫn nên chỉ nhận chữ số hex).</summary>
        public bool Accepts(PushTarget t) =>
            t?.Token != null && (t.Kind == PushKinds.Fcm ? Info.Fcm != null && Regex.IsMatch(t.Token, @"\A[A-Za-z0-9_:\-]{8,1024}\z") : t.Kind == PushKinds.Apns && Info.Apns && Regex.IsMatch(t.Token, @"\A[0-9a-fA-F]{32,400}\z"));

        private static FcmApp ReadFcmApp(string file, string package)
        {
            JObject o = JObject.Parse(File.ReadAllText(file));
            JToken app = (o["client"] as JArray)?.FirstOrDefault(c => (string)c.SelectToken("client_info.android_client_info.package_name") == package)
                         ?? throw new InvalidOperationException("google-services.json không có app " + package);
            var r = new FcmApp
            {
                ProjectId = (string)o.SelectToken("project_info.project_id"), SenderId = (string)o.SelectToken("project_info.project_number"),
                AppId = (string)app.SelectToken("client_info.mobilesdk_app_id"), ApiKey = (string)app.SelectToken("api_key[0].current_key"),
            };
            if (string.IsNullOrEmpty(r.ProjectId) || string.IsNullOrEmpty(r.SenderId) || string.IsNullOrEmpty(r.AppId) || string.IsNullOrEmpty(r.ApiKey)) throw new InvalidOperationException("google-services.json thiếu mã của app");
            return r;
        }

        /// <summary>Gửi 1 lần. `sandbox` ra ngoài = cổng Apple nào nhận (iPhone cài từ Xcode dùng cổng thử).</summary>
        public async Task<(PushResult result, bool sandbox)> SendAsync(PushPlan p)
        {
            DateTime ends = NetProto.FromMs(p.EndsMs);
            string body = PushRules.Body(p.Name, p.Others, ends.AddMinutes(p.OffsetMinutes));
            try
            {
                if (p.Kind == PushKinds.Fcm && Info.Fcm != null) return (await FcmAsync(p, body), false);
                if (p.Kind != PushKinds.Apns || !Info.Apns) return (PushResult.Failed, p.Sandbox);   // vừa tắt bên này
                PushResult r = await ApnsAsync(p, body, p.Sandbox);
                if (r != PushResult.Gone) return (r, p.Sandbox);
                PushResult other = await ApnsAsync(p, body, !p.Sandbox);   // sai cổng thì Apple cũng báo "địa chỉ hỏng": thử cổng kia rồi mới bỏ
                return other == PushResult.Gone ? (PushResult.Gone, p.Sandbox) : (other, !p.Sandbox);
            }
            catch (Exception e)
            {
                _log.LogWarning("Chưa gửi được thông báo {Kind}: {Error}", p.Kind, e.Message);
                return (PushResult.Retry, p.Sandbox);
            }
        }

        private int Left(PushPlan p) => (int)Math.Max(1, (p.EndsMs - NetProto.ToMs(_time.UtcNow)) / 1000);

        private async Task<PushResult> FcmAsync(PushPlan p, string body)
        {
            // Chỉ có data: app tự dựng thông báo, nhờ vậy lời xin hết hạn là thông báo tự tắt, tới trễ thì không hiện. ttl: máy tắt nguồn quá giờ thì Google bỏ luôn.
            var message = new JObject
            {
                ["token"] = p.Token,   // Google đang chuyển sang "fid"; trường này nhận cả 2 loại địa chỉ trong lúc chuyển
                ["data"] = new JObject { ["t"] = Collapse, ["title"] = PushRules.Title, ["body"] = body, ["until"] = p.EndsMs.ToString(System.Globalization.CultureInfo.InvariantCulture) },
                ["android"] = new JObject { ["priority"] = "HIGH", ["ttl"] = Left(p) + "s", ["collapse_key"] = Collapse },
            };
            using (var req = new HttpRequestMessage(HttpMethod.Post, "https://fcm.googleapis.com/v1/projects/" + Uri.EscapeDataString(Info.Fcm.ProjectId) + "/messages:send"))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await _google.TokenAsync(_http, _time.UtcNow));
                req.Content = Body(new JObject { ["message"] = message });
                using (HttpResponseMessage res = await _http.SendAsync(req))
                {
                    if (res.IsSuccessStatusCode) return PushResult.Sent;
                    string text = await res.Content.ReadAsStringAsync();
                    if (res.StatusCode == HttpStatusCode.NotFound && text.Contains("UNREGISTERED")) return PushResult.Gone;   // đã gỡ game
                    return Refused("Firebase", res.StatusCode, text);
                }
            }
        }

        private async Task<PushResult> ApnsAsync(PushPlan p, string body, bool sandbox)
        {
            using (var req = new HttpRequestMessage(HttpMethod.Post, (sandbox ? ApnsSandboxHost : ApnsHost) + "/3/device/" + p.Token) { Version = HttpVersion.Version20, VersionPolicy = HttpVersionPolicy.RequestVersionExact })
            {
                req.Headers.TryAddWithoutValidation("authorization", "bearer " + ApnsJwt());
                req.Headers.Add("apns-push-type", "alert");
                req.Headers.Add("apns-topic", _opt.AppleBundle);
                req.Headers.Add("apns-priority", "10");
                req.Headers.Add("apns-expiration", (p.EndsMs / 1000).ToString(System.Globalization.CultureInfo.InvariantCulture));
                req.Headers.Add("apns-collapse-id", Collapse);
                req.Content = Body(new JObject { ["aps"] = new JObject { ["alert"] = new JObject { ["title"] = PushRules.Title, ["body"] = body }, ["sound"] = "default", ["thread-id"] = Collapse } });
                using (HttpResponseMessage res = await _http.SendAsync(req))
                {
                    if (res.IsSuccessStatusCode) return PushResult.Sent;
                    string text = await res.Content.ReadAsStringAsync();
                    if (res.StatusCode == HttpStatusCode.Gone || text.Contains("BadDeviceToken")) return PushResult.Gone;
                    if (text.Contains("ExpiredProviderToken"))
                    {
                        lock (_jwtGate) _jwt = null;
                        return PushResult.Retry;
                    }
                    return Refused("Apple", res.StatusCode, text);
                }
            }
        }

        private PushResult Refused(string who, HttpStatusCode status, string text)
        {
            bool later = (int)status >= 500 || status == HttpStatusCode.TooManyRequests;
            if (later) _log.LogWarning("{Who} bận ({Status})", who, (int)status);
            else _log.LogError("{Who} từ chối thông báo ({Status}): {Body}", who, (int)status, text.Length > 300 ? text.Substring(0, 300) : text);   // thiếu quyền, sai khóa: lỗi cài đặt của mình
            return later ? PushResult.Retry : PushResult.Failed;
        }

        private static StringContent Body(JObject o) => new StringContent(o.ToString(Formatting.None), Encoding.UTF8, "application/json");

        /// <summary>Vé vào Apple: ký ES256 bằng khóa .p8. Apple bắt đổi sau 20 tới 60 phút, nên giữ 40 phút.</summary>
        private string ApnsJwt()
        {
            lock (_jwtGate)
            {
                DateTime now = _time.UtcNow;
                if (_jwt != null && now < _jwtUntil) return _jwt;
                string head = Jwt.Part(new JObject { ["alg"] = "ES256", ["kid"] = _opt.ApnsKeyId.Trim() }) + "." + Jwt.Part(new JObject { ["iss"] = _opt.ApnsTeamId.Trim(), ["iat"] = NetProto.ToMs(now) / 1000 });
                using (ECDsa k = ECDsa.Create())
                {
                    k.ImportFromPem(_apnsPem);
                    _jwt = head + "." + Jwt.Base64Url(k.SignData(Encoding.ASCII.GetBytes(head), HashAlgorithmName.SHA256));
                }
                _jwtUntil = now.AddMinutes(40);
                return _jwt;
            }
        }

        public void Dispose() => _http.Dispose();
    }

    /// <summary>
    /// Có người xin qua chơi (G116) mà chủ vườn không ở trong game thì báo về điện thoại (G117). Xếp hàng rồi gửi ở luồng riêng: lời xin của người bạn không phải đợi Google / Apple trả lời.
    /// Trước khi gửi luôn xem lại: lời xin còn chờ không, chủ vườn có đang ở trong game không, có phải nửa đêm ở chỗ chủ vườn không, hôm nay đã báo nhiều chưa.
    /// </summary>
    public sealed class PushService : BackgroundService
    {
        private readonly struct Job
        {
            public readonly string From, Owner;
            public readonly long AtTick;
            public Job(string from, string owner) { From = from; Owner = owner; AtTick = Environment.TickCount64; }
        }

        private static readonly NotificationConfig Quiet = new NotificationConfig();

        private readonly PushSender _sender;
        private readonly GameStore _store;
        private readonly PvpHub _hub;
        private readonly ITimeProvider _time;
        private readonly ServerOptions _opt;
        private readonly ILogger _log;
        private readonly Channel<Job> _jobs = Channel.CreateBounded<Job>(new BoundedChannelOptions(2000) { FullMode = BoundedChannelFullMode.DropWrite });
        private readonly SemaphoreSlim _lanes = new SemaphoreSlim(8);

        public PushService(PushSender sender, GameStore store, PvpHub hub, ITimeProvider time, ServerOptions opt, ILoggerFactory logs)
        {
            _sender = sender;
            _store = store;
            _hub = hub;
            _time = time;
            _opt = opt;
            _log = logs.CreateLogger("PawAI.Push");
        }

        /// <summary>`from` vừa xin qua vườn của `owner`.</summary>
        public void Knocked(string from, string owner)
        {
            if (_sender.Any && _store.HasPush(owner)) _jobs.Writer.TryWrite(new Job(from, owner));
        }

        protected override async Task ExecuteAsync(CancellationToken stop)
        {
            await foreach (Job j in _jobs.Reader.ReadAllAsync(stop))
            {
                long wait = j.AtTick + (long)(_opt.PushHoldSeconds * 1000) - Environment.TickCount64;   // vào trước thì tới lượt trước, nên chờ nối tiếp nhau không làm ai trễ thêm
                if (wait > 0) await Task.Delay((int)wait, stop);
                await _lanes.WaitAsync(stop);
                _ = HandleAsync(j, stop);
            }
        }

        private async Task HandleAsync(Job j, CancellationToken stop)
        {
            try
            {
                if (_hub.HeardSince(j.Owner, j.AtTick)) return;   // đang ở trong game: hòm thư đã báo rồi
                PushPlan plan = _store.PlanPush(j.From, j.Owner, _time.UtcNow);
                if (plan == null || Asleep(plan) || !_store.CountPush(j.From, j.Owner, _time.UtcNow)) return;
                for (int i = 0; ; i++)
                {
                    (PushResult r, bool sandbox) = await _sender.SendAsync(plan);
                    if (r == PushResult.Sent && sandbox != plan.Sandbox) _store.SetPushSandbox(plan.Owner, plan.Token, sandbox);
                    if (r == PushResult.Gone) _store.ClearPush(plan.Owner, plan.Token);
                    if (r != PushResult.Retry || i >= _opt.PushRetrySeconds.Length)
                    {
                        _log.LogInformation("Báo {Owner} có người xin qua ({Kind}): {Result}", plan.Owner, plan.Kind, r);
                        return;
                    }
                    await Task.Delay(TimeSpan.FromSeconds(_opt.PushRetrySeconds[i]), stop);
                    plan = _store.PlanPush(j.From, j.Owner, _time.UtcNow);   // trong lúc chờ có thể đã trả lời, đã rút, đã hết giờ
                    if (plan == null) return;
                }
            }
            catch (OperationCanceledException)
            {
                // máy chủ đang tắt
            }
            catch (Exception e)
            {
                _log.LogError(e, "Gửi thông báo đẩy lỗi");
            }
            finally
            {
                _lanes.Release();
            }
        }

        /// <summary>Giờ yên tĩnh giống thông báo nhắc chăm bé (22:00 tới 08:00 theo giờ trên máy). Lời xin chỉ sống 15 phút nên không dời sang sáng, chỉ bỏ qua.</summary>
        private bool Asleep(PushPlan p)
        {
            DateTime now = _time.UtcNow;
            return NotificationPlanner.OutOfQuietHours(now, TimeSpan.FromMinutes(p.OffsetMinutes), Quiet) != now;
        }
    }
}
