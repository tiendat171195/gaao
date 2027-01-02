using System;
using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PawAI.Core;
using PawAI.Online;

namespace PawAI.Server
{
    /// <summary>Cấu hình máy chủ (appsettings.json mục "PawAI", hoặc biến môi trường PawAI__Tên).</summary>
    public sealed class ServerOptions
    {
        /// <summary>File SQLite (thư mục tự tạo). Docker: đặt trong volume để không mất khi cập nhật.</summary>
        public string DbPath = "data/pawai.db";

        /// <summary>Chạy sau Caddy / nginx: tin header X-Forwarded-For để biết IP thật (giới hạn tạo tài khoản theo IP).</summary>
        public bool BehindProxy;

        /// <summary>Mỗi IP tạo tối đa bấy nhiêu tài khoản khách / nhập mã chuyển máy mỗi giờ.</summary>
        public int GuestPerHourPerIp = 30;
        public int RedeemPerHourPerIp = 30;

        /// <summary>Tìm trận: chờ người thật bấy nhiêu giây rồi mới thả người chơi ảo vào hàng của người đó.</summary>
        public double BotDelaySeconds = 6.0;

        /// <summary>Ghép xong mà 1 bên chưa vào màn đấu sau bấy nhiêu giây thì vẫn bắt đầu.</summary>
        public double ReadyTimeoutSeconds = 15.0;

        /// <summary>Cứ bấy nhiêu bước gửi nhịp trận 1 lần (1 = 30 tin / giây, mượt nhất).</summary>
        public int FrameEveryTicks = 1;

        /// <summary>Thời lượng trận PvP (giây). Test đặt ngắn cho nhanh.</summary>
        public float BattleSeconds = 90f;

        /// <summary>File game tải lên tối đa bấy nhiêu byte.</summary>
        public int MaxSaveBytes = 256 * 1024;

        /// <summary>Mã chuyển máy hết hạn sau bấy nhiêu ngày.</summary>
        public int TransferCodeDays = 7;

        // ---- nạp tiền (Purchases.cs, Server/README.md mục 6). Trống = chưa kiểm được biên lai của cửa hàng đó, game không cho trả tiền

        /// <summary>File khóa JSON của tài khoản dịch vụ Google Cloud có quyền xem đơn hàng ở Play Console. BÍ MẬT, không đưa lên git.</summary>
        public string GoogleKeyFile = "";
        public string GooglePackage = "com.tiedee.pawai";

        /// <summary>File chứng thư "Apple Root CA - G3" tải ở trang chứng thư của Apple (công khai, không bí mật).</summary>
        public string AppleRootCert = "";
        public string AppleBundle = "com.tiedee.pawai";

        /// <summary>
        /// Nhận đơn thử (người thử của Play Console, Sandbox / TestFlight của Apple). Chỉ người Dat mời mới tạo được đơn thử, nhưng họ không mất tiền,
        /// nên để false khi không thử. Phải bật lúc Apple duyệt app: người duyệt mua bằng đơn Sandbox.
        /// </summary>
        public bool AllowSandbox;

        /// <summary>Test: đường mạng giả tới Google.</summary>
        public System.Net.Http.HttpMessageHandler StoreHttp;

        /// <summary>Mỗi IP gửi tối đa bấy nhiêu biên lai mỗi giờ.</summary>
        public int PurchasesPerHourPerIp = 240;

        // ---- thông báo đẩy khi có người xin qua chơi (Push.cs, README mục 12). Trống = bên đó tắt, game giấu công tắc

        /// <summary>Firebase: file khóa JSON của tài khoản dịch vụ (BÍ MẬT) + file google-services.json của app Android.</summary>
        public string FcmKeyFile = "";
        public string FcmAppFile = "";

        /// <summary>Apple: file khóa APNs .p8 (BÍ MẬT), Key ID của nó và Team ID. Bundle dùng chung AppleBundle.</summary>
        public string ApnsKeyFile = "";
        public string ApnsKeyId = "";
        public string ApnsTeamId = "";

        /// <summary>Đợi bấy nhiêu giây trước khi gửi; gửi trượt thì thử lại sau từng này giây. Test đặt ngắn.</summary>
        public double PushHoldSeconds = PushRules.HoldSeconds;
        public double[] PushRetrySeconds = { 5, 30 };

        /// <summary>Test: đường mạng giả tới Google / Apple.</summary>
        public System.Net.Http.HttpMessageHandler PushHttp;

        /// <summary>
        /// Kiểm file game (GDD G105, README mục 8): Enforce = kiểm và sửa phần sai; Observe = kiểm, chỉ ghi lại, không sửa gì của người chơi (nút lùi khi nghi
        /// phạt oan); Off = chỉ cất như trước.
        /// </summary>
        public VerifyMode Verify = VerifyMode.Enforce;

        /// <summary>Bản Dev của game (có bảng DEV) được giữ nguyên số đã chỉnh. Chỉ bật ở máy chủ thử: máy chủ thật mà bật thì app sửa lại chỉ cần khai là bản Dev.</summary>
        public bool AllowDev;

        /// <summary>Còn nhận bản game trước khi có phần kiểm (chỉ cất, không kiểm). Khi mọi người đã cập nhật thì đặt false để khỏi có đường vòng.</summary>
        public bool AllowOldBuilds = true;

        /// <summary>Test: đồng hồ giả.</summary>
        public ITimeProvider Clock;

        /// <summary>Mỗi IP nhập mã kết bạn tối đa bấy nhiêu lần mỗi giờ (không cho dò mã).</summary>
        public int FriendAddsPerHourPerIp = 60;

        /// <summary>Lời khiêu chiến chờ bấy nhiêu giây.</summary>
        public double ChallengeSeconds = FriendRules.ChallengeSeconds;

        /// <summary>
        /// Giờ đông nhất, công viên vắng hơn bấy nhiêu bé thì hàng xóm của game dắt bé ra cho vui, thẻ của bé ghi rõ là hàng xóm; khuya thì khoảng một nửa. 0 = tắt.
        /// </summary>
        public int ParkNeighbours = LocalPark.Busy;

        /// <summary>Người chơi ảo (cùng số liệu với mạng giả lập trên máy).</summary>
        public LocalNetworkConfig Ghosts = new LocalNetworkConfig();
    }

    /// <summary>Dựng ứng dụng máy chủ (Program.cs và test cùng gọi).</summary>
    public static class ServerApp
    {
        public const int DefaultPort = 5080;

        public static WebApplication Build(string[] args, Action<ServerOptions> configure = null)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args ?? Array.Empty<string>());
            ServerOptions opt = ReadOptions(builder.Configuration);
            configure?.Invoke(opt);

            builder.Services.AddSingleton(opt);
            builder.Services.AddSingleton(GameConfig.CreateDefault());
            builder.Services.AddSingleton<ITimeProvider>(opt.Clock ?? new SystemTimeProvider());
            builder.Services.AddSingleton(_ => new GameStore(opt.DbPath, GameConfig.CreateDefault().Rank));
            builder.Services.AddSingleton<SaveKeeper>();
            builder.Services.AddSingleton<MatchService>();
            builder.Services.AddHostedService(sp => sp.GetRequiredService<MatchService>());
            builder.Services.AddSingleton<PvpHub>();
            builder.Services.AddSingleton<ReceiptVerifier>();
            builder.Services.AddSingleton(new NoticeBoard(NoticeBoard.FileFor(opt.DbPath)));
            builder.Services.AddSingleton(new SeasonBoard(SeasonBoard.FileFor(opt.DbPath)));
            builder.Services.AddRateLimiter(o =>
            {
                o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                o.AddPolicy("guest", ctx => PerIp(ctx, opt.GuestPerHourPerIp));
                o.AddPolicy("redeem", ctx => PerIp(ctx, opt.RedeemPerHourPerIp));
                o.AddPolicy("purchase", ctx => PerIp(ctx, opt.PurchasesPerHourPerIp));
                o.AddPolicy("friend", ctx => PerIp(ctx, opt.FriendAddsPerHourPerIp));
            });
            builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = Math.Max(64 * 1024, opt.MaxSaveBytes * 2 + 4096));
            // cổng mặc định 5080 (mọi địa chỉ mạng); đổi bằng --urls hoặc biến ASPNETCORE_URLS
            if (string.IsNullOrWhiteSpace(builder.Configuration["urls"])) builder.WebHost.UseUrls("http://0.0.0.0:" + DefaultPort);

            builder.Services.AddSingleton<RefundWatcher>();
            builder.Services.AddHostedService(s => s.GetRequiredService<RefundWatcher>());
            builder.Services.AddSingleton<PushSender>();
            builder.Services.AddSingleton<PushService>();
            builder.Services.AddHostedService(s => s.GetRequiredService<PushService>());

            WebApplication app = builder.Build();
            if (opt.BehindProxy)
            {
                var fh = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto };
                fh.KnownNetworks.Clear();   // cổng máy chủ chỉ mở cho Caddy (docker-compose) nên tin được header của nó
                fh.KnownProxies.Clear();
                app.UseForwardedHeaders(fh);
            }
            app.UseRateLimiter();
            app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(20) });
            Api.Map(app);
            return app;
        }

        /// <summary>File dữ liệu theo đúng cấu hình của máy chủ (lệnh notice dùng).</summary>
        public static string DbPath() => ReadOptions(WebApplication.CreateBuilder().Configuration).DbPath;

        private static ServerOptions ReadOptions(IConfiguration c)
        {
            var o = new ServerOptions();
            IConfigurationSection s = c.GetSection("PawAI");
            if (!string.IsNullOrWhiteSpace(s["DbPath"])) o.DbPath = s["DbPath"];
            if (bool.TryParse(s["BehindProxy"], out bool proxy)) o.BehindProxy = proxy;
            if (int.TryParse(s["GuestPerHourPerIp"], NumberStyles.Integer, CultureInfo.InvariantCulture, out int g)) o.GuestPerHourPerIp = g;
            if (int.TryParse(s["RedeemPerHourPerIp"], NumberStyles.Integer, CultureInfo.InvariantCulture, out int r)) o.RedeemPerHourPerIp = r;
            if (double.TryParse(s["BotDelaySeconds"], NumberStyles.Float, CultureInfo.InvariantCulture, out double d)) o.BotDelaySeconds = d;
            if (double.TryParse(s["ReadyTimeoutSeconds"], NumberStyles.Float, CultureInfo.InvariantCulture, out double rt)) o.ReadyTimeoutSeconds = rt;
            if (int.TryParse(s["FrameEveryTicks"], NumberStyles.Integer, CultureInfo.InvariantCulture, out int f)) o.FrameEveryTicks = Math.Max(1, f);
            if (int.TryParse(s["ParkNeighbours"], NumberStyles.Integer, CultureInfo.InvariantCulture, out int pn)) o.ParkNeighbours = Math.Max(0, pn);
            if (int.TryParse(s["TransferCodeDays"], NumberStyles.Integer, CultureInfo.InvariantCulture, out int days)) o.TransferCodeDays = Math.Max(1, days);
            if (!string.IsNullOrWhiteSpace(s["GoogleKeyFile"])) o.GoogleKeyFile = s["GoogleKeyFile"];
            if (!string.IsNullOrWhiteSpace(s["GooglePackage"])) o.GooglePackage = s["GooglePackage"];
            if (!string.IsNullOrWhiteSpace(s["AppleRootCert"])) o.AppleRootCert = s["AppleRootCert"];
            if (!string.IsNullOrWhiteSpace(s["AppleBundle"])) o.AppleBundle = s["AppleBundle"];
            if (!string.IsNullOrWhiteSpace(s["FcmKeyFile"])) o.FcmKeyFile = s["FcmKeyFile"];
            if (!string.IsNullOrWhiteSpace(s["FcmAppFile"])) o.FcmAppFile = s["FcmAppFile"];
            if (!string.IsNullOrWhiteSpace(s["ApnsKeyFile"])) o.ApnsKeyFile = s["ApnsKeyFile"];
            if (!string.IsNullOrWhiteSpace(s["ApnsKeyId"])) o.ApnsKeyId = s["ApnsKeyId"];
            if (!string.IsNullOrWhiteSpace(s["ApnsTeamId"])) o.ApnsTeamId = s["ApnsTeamId"];
            if (bool.TryParse(s["AllowSandbox"], out bool sandbox)) o.AllowSandbox = sandbox;
            if (Enum.TryParse(s["Verify"], true, out VerifyMode verify)) o.Verify = verify;
            if (bool.TryParse(s["AllowDev"], out bool dev)) o.AllowDev = dev;
            if (bool.TryParse(s["AllowOldBuilds"], out bool oldBuilds)) o.AllowOldBuilds = oldBuilds;
            return o;
        }

        private static RateLimitPartition<string> PerIp(HttpContext ctx, int perHour) =>
            RateLimitPartition.GetFixedWindowLimiter(ctx.Connection.RemoteIpAddress?.ToString() ?? "?", _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = Math.Max(1, perHour),
                Window = TimeSpan.FromHours(1),
                QueueLimit = 0,
            });
    }
}
