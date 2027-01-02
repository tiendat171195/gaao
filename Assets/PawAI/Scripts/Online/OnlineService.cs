using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Online
{
    public enum OnlineState { Offline = 0, Connecting = 1, Online = 2 }

    /// <summary>Tài khoản trên máy chủ riêng. Lưu file riêng "account" (không nằm trong file game).</summary>
    public sealed class AccountData
    {
        public string PlayerId;

        /// <summary>Mã đăng nhập (bí mật, máy chủ chỉ giữ bản băm). Mất mã = mất tài khoản, nên có mã chuyển máy.</summary>
        public string Token;

        /// <summary>Biệt danh (đối thủ PvP thấy).</summary>
        public string Name;

        /// <summary>Bản lưu game trên máy chủ mà file trên máy đang dựa vào.</summary>
        public long SaveRevision;

        /// <summary>Dấu nội dung lần tải lên gần nhất: file game không đổi thì không tải lại.</summary>
        public string UploadedHash;

        /// <summary>Bản đã được máy chủ xác nhận (phần tử đầu) + những lần gửi chưa nghe trả lời.</summary>
        public List<string> SaveIds;

        /// <summary>Tài khoản trước không còn dùng được, đang xin tài khoản mới.</summary>
        public bool Renewed;

        /// <summary>Lần gần nhất máy chủ kiểm xong dữ liệu (UTC).</summary>
        public DateTime? CheckedUtc;

        /// <summary>Vừa nhập mã chuyển máy, chưa tải được dữ liệu về: cấm tải file trên máy lên (kẻo đè mất thú đã chuyển).</summary>
        public bool NeedsDownload;

        /// <summary>Giờ máy chủ − giờ máy lần đồng bộ gần nhất (giây), dùng ngay lúc mở app khi chưa kịp đồng bộ.</summary>
        public double ClockOffsetSeconds;

        /// <summary>Lịch mùa máy chủ gửi lần gần nhất (GDD G112): mở game lúc mất mạng vẫn đúng mùa. null = chưa từng nhận.</summary>
        public List<SeasonStep> Seasons;

        /// <summary>Bản Dev: địa chỉ máy chủ gõ ở bảng DEV (trống = dùng địa chỉ trong bản build).</summary>
        public string ServerUrlOverride;
    }

    public sealed class OnlineConfig
    {
        /// <summary>Đang chơi thì cứ bấy nhiêu giây tải file game lên 1 lần (nếu có đổi). Ẩn app thì tải ngay.</summary>
        public float UploadEverySeconds = 120f;

        /// <summary>Không nối được máy chủ thì thử lại sau bấy nhiêu giây.</summary>
        public float RetryEverySeconds = 30f;

        /// <summary>Đồng bộ lại giờ mỗi bấy nhiêu giây.</summary>
        public float ResyncEverySeconds = 600f;
    }

    /// <summary>Trạng thái nối máy chủ vừa đổi (hòm thư / bảng DEV hiện theo).</summary>
    public readonly struct OnlineChanged
    {
        public readonly OnlineState State;
        public OnlineChanged(OnlineState state) { State = state; }
    }

    /// <summary>
    /// Tài khoản + đồng bộ với máy chủ riêng (Phase 4.1, C# thuần):
    ///  * Mở game lần đầu: tạo tài khoản khách (không cần email / mật khẩu), máy chủ đặt sẵn biệt danh.
    ///  * Mỗi lần nối: lấy giờ máy chủ (<see cref="ServerClock"/>) + rank thật (<see cref="RankService.Adopt"/>).
    ///  * Tải file game lên máy chủ (sao lưu) mỗi 2 phút nếu có đổi + khi ẩn app.
    ///  * Mã chuyển máy: máy cũ xin mã, máy mới nhập mã → tài khoản + thú chuyển sang máy mới (máy cũ mất quyền).
    ///    Dữ liệu tải về được đặt chờ ở khóa "restore", lần mở game sau mới thay file game (<see cref="ApplyPendingRestore"/>).
    ///  * Máy chủ báo mã đăng nhập hết hiệu lực (đã chuyển máy / máy chủ làm lại dữ liệu): tự tạo tài khoản mới, giữ thú trên máy.
    /// Gọi <see cref="Update"/> mỗi frame trên luồng chính.
    /// </summary>
    public sealed class OnlineService
    {
        public const string AccountKey = "account";
        public const string PendingRestoreKey = "restore";

        private readonly ServerApi _api;
        private readonly ISaveService _save;
        private readonly ISerializer _serializer;
        private readonly PetService _pets;
        private readonly RankService _rank;
        private readonly ServerClock _clock;
        private readonly EventBus _bus;
        private readonly ILog _log;
        private readonly OnlineConfig _cfg;
        private readonly AccountData _account;
        private float _retryIn = -1f, _uploadIn, _resyncIn;
        private bool _uploading;
        private bool _downloading;

        public OnlineService(ServerApi api, ISaveService save, ISerializer serializer, PetService pets, RankService rank,
                             ServerClock clock, EventBus bus, ILog log = null, OnlineConfig cfg = null)
        {
            _api = api ?? throw new ArgumentNullException(nameof(api));
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _rank = rank ?? throw new ArgumentNullException(nameof(rank));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _log = log ?? NullLog.Instance;
            _cfg = cfg ?? new OnlineConfig();
            _account = LoadAccount(save);
            _api.Token = _account.Token;
        }

        public OnlineState State { get; private set; } = OnlineState.Offline;
        public AccountData Account => _account;
        public ServerApi Api => _api;
        public string PlayerId => _account.PlayerId;
        public string Name => _account.Name;
        public string LastError { get; private set; }

        /// <summary>Đang gửi file game lên (1vs1 chờ xong mới tìm trận, để máy chủ biết bé lúc này).</summary>
        public bool Uploading => _uploading;

        /// <summary>Đang nối máy chủ nên dùng Ngọc được (GDD G105).</summary>
        public bool Connected => State == OnlineState.Online && !RestartPending && !_account.NeedsDownload;

        /// <summary>Bản Dev của game (App đặt): báo cho máy chủ biết, xem <see cref="SavePut.Dev"/>.</summary>
        public bool DevBuild { get; set; }

        /// <summary>Vừa nhận dữ liệu từ mã chuyển máy: phải mở lại game. Từ lúc này không tải gì lên nữa.</summary>
        public bool RestartPending { get; private set; }

        /// <summary>Dữ liệu từ mã chuyển máy đã sẵn: App báo người chơi đóng game rồi mở lại.</summary>
        public event Action RestartNeeded;

        public static AccountData LoadAccount(ISaveService save) =>
            save != null && save.TryLoad(AccountKey, out AccountData a) && a != null ? a : new AccountData();

        /// <summary>Bản Dev: đổi địa chỉ máy chủ (trống = dùng địa chỉ trong bản build). Mở lại app mới dùng.</summary>
        public void SetServerUrlOverride(string url)
        {
            _account.ServerUrlOverride = string.IsNullOrWhiteSpace(url) ? null : url.Trim();
            SaveAccount();
        }

        /// <summary>Như trên, lúc chưa có OnlineService (đang chơi offline).</summary>
        public static void SetServerUrlOverride(ISaveService save, string url)
        {
            AccountData a = LoadAccount(save);
            a.ServerUrlOverride = string.IsNullOrWhiteSpace(url) ? null : url.Trim();
            save.Save(AccountKey, a);
        }

        /// <summary>
        /// Gọi lúc mở game, TRƯỚC khi PetService đọc file: vừa nhập mã chuyển máy thì thay file game bằng bản đã tải về.
        /// Trả true nếu vừa thay.
        /// </summary>
        public static bool ApplyPendingRestore(ISaveService save)
        {
            if (save == null || !save.TryLoad(PendingRestoreKey, out GameSave g) || g == null) return false;
            save.Save(PetService.SaveKey, g);
            save.Delete(PendingRestoreKey);
            return true;
        }

        /// <summary>Nối máy chủ: chưa có tài khoản thì tạo tài khoản khách, rồi lấy giờ + rank, rồi tải file game lên.</summary>
        public void Start()
        {
            if (State != OnlineState.Offline || RestartPending) return;
            SetState(OnlineState.Connecting);
            if (string.IsNullOrEmpty(_account.Token)) RegisterGuest();
            else FetchMe();
        }

        public void Update(float deltaSeconds)
        {
            _api.Update();
            float dt = Math.Max(0f, deltaSeconds);
            TickWhenSent(dt);
            if (RestartPending) return;
            if (State == OnlineState.Offline && _retryIn >= 0f)
            {
                _retryIn -= dt;
                if (_retryIn < 0f) Start();
            }
            if (State != OnlineState.Online) return;
            if (_pets.RankResetPending) ResetServerRank();   // bé vừa mất lúc đang nối máy chủ
            _uploadIn -= dt;
            if (_uploadIn <= 0f)
            {
                _uploadIn = _cfg.UploadEverySeconds;
                UploadIfChanged();
            }
            _resyncIn -= dt;
            if (_resyncIn <= 0f)
            {
                _resyncIn = _cfg.ResyncEverySeconds;
                SyncTime();
            }
        }

        /// <summary>Lấy lại hồ sơ + rank + giờ từ máy chủ (vd sau trận bỏ cuộc, máy chủ đã tính Elo mà máy chưa nhận).</summary>
        public void Refresh()
        {
            if (State == OnlineState.Online && !RestartPending) FetchMe();
        }

        /// <summary>Ẩn app: tải file game lên ngay (có thể bị tắt hẳn sau đó).</summary>
        public void OnPause()
        {
            if (State == OnlineState.Online && !RestartPending) UploadIfChanged();
        }

        /// <summary>Quay lại app: đồng bộ giờ lại (giờ máy có thể đã bị chỉnh lúc ẩn app), mất nối thì nối lại ngay.</summary>
        public void OnResume()
        {
            if (RestartPending) return;
            if (State == OnlineState.Online) SyncTime();
            else if (State == OnlineState.Offline) _retryIn = 0f;
        }

        // ------------------------------------------------------------------

        private void RegisterGuest()
        {
            _api.Guest(new GuestRequest { Proto = NetProto.Version }, r =>
            {
                if (!r.Ok || r.Value == null || string.IsNullOrEmpty(r.Value.Token))
                {
                    Fail(r.Error);
                    return;
                }
                if (_account.Renewed) _pets.RestartBook();   // máy chủ không biết gì về máy này nữa: lấy số đang có làm mốc mới
                _account.Renewed = false;
                _account.PlayerId = r.Value.PlayerId;
                _account.Token = r.Value.Token;
                _account.Name = r.Value.Name;
                _account.SaveRevision = 0;
                _account.SaveIds = null;
                _account.UploadedHash = null;
                _account.NeedsDownload = false;
                _api.Token = _account.Token;
                SaveAccount();
                _log.Info("[PawAI] Tạo tài khoản khách " + _account.PlayerId + " (" + _account.Name + ")");
                FetchMe();
            });
        }

        private void FetchMe()
        {
            _api.Token = _account.Token;
            _api.Me(r =>
            {
                if (r.Status == 401)   // mã đăng nhập hết hiệu lực: tạo tài khoản mới, giữ nguyên thú trên máy
                {
                    _log.Warn("[PawAI] Tài khoản " + _account.PlayerId + " không còn trên máy chủ, tạo tài khoản mới");
                    _account.Token = null;
                    _account.PlayerId = null;
                    _account.NeedsDownload = false;
                    _account.Renewed = true;
                    SaveAccount();
                    RegisterGuest();
                    return;
                }
                if (!r.Ok || r.Value == null)
                {
                    Fail(r.Error);
                    return;
                }
                MeReply me = r.Value;
                _clock.Sync(NetProto.FromMs(me.UtcMs), r.RoundTripSeconds);
                _account.ClockOffsetSeconds = _clock.OffsetSeconds;
                _account.PlayerId = me.PlayerId;
                _account.Name = me.Name;
                // máy chủ có bản mới hơn mà máy này chưa từng gửi: người chơi vừa khôi phục bản sao lưu cũ của điện thoại, hoặc đã chơi ở máy khác. Lấy bản mới hơn.
                // Bản do game cũ gửi thì không có mã: coi máy đang giữ tài khoản là đúng, như trước.
                bool newer = me.SaveRevision > _account.SaveRevision && !_account.NeedsDownload;
                if (newer && me.SaveId != null && !Knows(me.SaveId)) Forked();
                else if (newer)
                {
                    _account.SaveRevision = me.SaveRevision;
                    if (me.SaveId != null) _account.SaveIds = new List<string> { me.SaveId };   // lần gửi trước tới nơi rồi, chỉ là không nghe được trả lời
                }
                SaveAccount();
                if (_pets.RankResetPending) ResetServerRank();   // bé đã mất: xóa rank trên máy chủ, không chép rank cũ về
                else _rank.Adopt(me.Rank);   // rank thật nằm ở máy chủ
                _resyncIn = _cfg.ResyncEverySeconds;
                _uploadIn = _cfg.UploadEverySeconds;
                SetState(OnlineState.Online);
                FetchNotices();
                FetchSeason();
                _log.Info("[PawAI] Đã nối máy chủ " + _api.BaseUrl + " · " + _account.Name + " · lệch giờ " +
                          _clock.OffsetSeconds.ToString("0.0") + " giây");
                if (_account.NeedsDownload) DownloadForRestart(null);
                else UploadIfChanged();
            });
        }

        /// <summary>Hòm thư (GDD G93). null = không tải thư (test, công cụ).</summary>
        public NoticeService Mail { get; set; }

        /// <summary>Tải thư của máy chủ: lúc nối được, lúc quay lại app và mỗi lần đồng bộ giờ (10 phút).</summary>
        private void FetchNotices()
        {
            if (Mail == null) return;
            _api.Notices(r =>
            {
                if (r.Ok && r.Value?.Items != null) Mail.Receive(r.Value.Items);
            });
        }

        private SeasonService _seasons;

        /// <summary>Mùa trong game (GDD G112). Gắn vào là nhận ngay lịch đã nhớ. null = không theo mùa (test, công cụ).</summary>
        public SeasonService Seasons
        {
            get => _seasons;
            set
            {
                _seasons = value;
                _seasons?.Receive(_account.Seasons);
            }
        }

        /// <summary>Lịch mùa của máy chủ: tải cùng nhịp với hòm thư. Máy chủ cũ chưa có đường này (404) thì giữ lịch đang nhớ.</summary>
        private void FetchSeason()
        {
            if (_seasons == null) return;
            _api.Season(r =>
            {
                if (!r.Ok || r.Value?.Steps == null) return;
                if (!_seasons.Receive(r.Value.Steps) && _account.Seasons != null) return;
                _account.Seasons = new List<SeasonStep>(_seasons.Steps);
                SaveAccount();
            });
        }

        private bool _resettingRank;

        /// <summary>Bé mất thì rank về lại từ đầu (Dat, 13/12): báo máy chủ, xong thì chép rank mới về + bỏ cờ chờ.</summary>
        private void ResetServerRank()
        {
            if (_resettingRank) return;
            _resettingRank = true;
            _api.ResetRank(r =>
            {
                _resettingRank = false;
                if (!r.Ok || r.Value == null) return;   // lần nối sau thử lại
                _pets.RankResetPending = false;
                _rank.Adopt(r.Value);
                _log.Info("[PawAI] Bé mất: rank trên máy chủ về Elo " + r.Value.Elo);
            });
        }

        private void SyncTime()
        {
            FetchNotices();
            FetchSeason();
            _api.Time(r =>
            {
                if (!r.Ok || r.Value == null) return;
                _clock.Sync(NetProto.FromMs(r.Value.UtcMs), r.RoundTripSeconds);
                _account.ClockOffsetSeconds = _clock.OffsetSeconds;
                SaveAccount();
            });
        }

        /// <summary>Tải file game lên nếu khác lần trước.</summary>
        public void UploadIfChanged()
        {
            if (_uploading || RestartPending || _account.NeedsDownload || State != OnlineState.Online) return;
            _pets.Save();
            if (!_save.TryLoad(PetService.SaveKey, out GameSave g) || g == null) return;
            string json = _serializer.Serialize(g);
            string hash = NetProto.Hash(json);
            if (hash == _account.UploadedHash) return;
            _uploading = true;
            string id = Guid.NewGuid().ToString("N");
            var known = new List<string>(_account.SaveIds ?? new List<string>());
            if (_account.SaveIds == null) _account.SaveIds = new List<string>();
            _account.SaveIds.Add(id);   // ghi trước khi gửi: máy chủ nhận rồi mà máy tắt trước khi nghe trả lời thì lần sau vẫn biết là bản của mình
            if (_account.SaveIds.Count > 30) _account.SaveIds.RemoveAt(1);
            SaveAccount();
            List<string> gone = g.Gone?.ConvertAll(x => x?.Id);
            _api.PutSave(new SavePut { BaseRevision = _account.SaveRevision, Data = json, Id = id, Known = known, Dev = DevBuild }, r =>
            {
                _uploading = false;
                if (RestartPending) return;
                if (r.Ok && r.Value != null)
                {
                    _account.SaveRevision = r.Value.Revision;
                    _account.SaveIds = new List<string> { id };
                    _account.UploadedHash = hash;
                    if (r.Value.Checked)
                    {
                        _account.CheckedUtc = _clock.UtcNow;
                        _pets.ForgetGone(gone);
                    }
                    SaveAccount();
                    if (r.Value.Fix != null && r.Value.Fix.Any)
                    {
                        List<string> lines = SaveFixer.Apply(_pets, r.Value.Fix, _bus, _clock.UtcNow);
                        _log.Warn("[PawAI] Máy chủ chỉnh dữ liệu: " + string.Join(" · ", lines));
                        if (lines.Count > 0) _bus.Publish(new SaveFixed(lines));
                        _uploadIn = 1f;   // gửi lại bản đã sửa
                    }
                    return;
                }
                if (r.Status == 409 && r.ErrorCode == NetProto.Forked)
                {
                    Forked();
                    DownloadForRestart(null);
                    return;
                }
                if (r.Status == 409)   // bản trên máy chủ do game cũ gửi: máy đang giữ tài khoản ghi đè ở lần sau
                {
                    _account.SaveRevision = r.ConflictRevision;
                    SaveAccount();
                    _uploadIn = 1f;
                    return;
                }
                if (r.Status == 401 || r.Unreachable)
                {
                    Fail(r.Error);
                    return;
                }
                _account.SaveIds.Remove(id);   // máy chủ từ chối hẳn
                _log.Warn("[PawAI] Lưu game lên máy chủ lỗi: " + r.Error);
            });
        }

        private Action _whenSent;
        private float _whenSentIn;
        private bool _sendAgain;

        /// <summary>
        /// Gửi file game lên rồi mới làm `go` (khiêu chiến bạn: máy chủ chỉ nhận bé nó đã kiểm, GDD G105). Không có gì mới thì làm ngay. Quá `maxSeconds` thì cứ
        /// làm: máy chủ tự kẹp chỉ số theo lần gửi trước. Gọi lần nữa lúc đang chờ thì việc trước bỏ.
        /// </summary>
        public void WhenSent(Action go, float maxSeconds = 8f)
        {
            if (go == null) throw new ArgumentNullException(nameof(go));
            _whenSent = null;
            _sendAgain = _uploading;   // lần gửi đang chạy có từ trước: có thể chưa có bé lúc này
            UploadIfChanged();
            if (!_uploading)
            {
                go();
                return;
            }
            _whenSent = go;
            _whenSentIn = Math.Max(0f, maxSeconds);
        }

        private void TickWhenSent(float dt)
        {
            if (_whenSent == null) return;
            _whenSentIn -= dt;
            if (!_uploading && _sendAgain)
            {
                _sendAgain = false;
                UploadIfChanged();
            }
            if (_uploading && _whenSentIn > 0f) return;
            Action go = _whenSent;
            _whenSent = null;
            go();
        }

        private bool Knows(string id) => _account.SaveIds != null && _account.SaveIds.Contains(id);

        private bool _forked;

        /// <summary>Máy chủ giữ bản mới hơn của 1 mạch chơi khác: thôi gửi bản trên máy, tải bản đó về (mở lại game mới thay).</summary>
        private void Forked()
        {
            _log.Warn("[PawAI] Máy chủ có bản chơi mới hơn bản trên máy, tải về");
            _forked = true;
            _account.NeedsDownload = true;
            SaveAccount();
        }

        // ------------------------------------------------------------------
        // Biệt danh + mã chuyển máy (hòm thư)
        // ------------------------------------------------------------------

        public void Rename(string name, Action<bool, string> done)
        {
            string clean = NetProto.CleanName(name);
            if (clean == null)
            {
                done?.Invoke(false, "Biệt danh cần " + NetProto.NameMin + "–" + NetProto.NameMax + " ký tự");
                return;
            }
            if (State != OnlineState.Online)
            {
                done?.Invoke(false, "Chưa nối được máy chủ");
                return;
            }
            _api.Rename(clean, r =>
            {
                if (!r.Ok || r.Value == null)
                {
                    done?.Invoke(false, r.Error);
                    return;
                }
                _account.Name = r.Value.Name;
                SaveAccount();
                done?.Invoke(true, _account.Name);
            });
        }

        /// <summary>Xin mã chuyển máy (dùng 1 lần, có hạn). Tải file game lên trước để máy mới nhận đúng bản mới nhất.</summary>
        public void RequestTransferCode(Action<TransferCodeReply, string> done)
        {
            if (State != OnlineState.Online)
            {
                done?.Invoke(null, "Chưa nối được máy chủ");
                return;
            }
            UploadIfChanged();
            _api.TransferCode(r => done?.Invoke(r.Ok ? r.Value : null, r.Ok ? null : r.Error));
        }

        /// <summary>
        /// Nhập mã chuyển máy ở máy mới: nhận tài khoản + tải dữ liệu game về (đặt chờ, mở lại game mới thay).
        /// done(ok, lời nhắn cho người chơi).
        /// </summary>
        public void RedeemTransferCode(string code, Action<bool, string> done)
        {
            string clean = NetProto.NormalizeCode(code);
            if (clean == null)
            {
                done?.Invoke(false, "Mã gồm " + NetProto.CodeLength + " chữ / số, dạng XXXX-XXXX-XXXX");
                return;
            }
            if (RestartPending)
            {
                done?.Invoke(false, "Đã nhận dữ liệu rồi, hãy mở lại game");
                return;
            }
            _api.Redeem(clean, r =>
            {
                if (!r.Ok || r.Value == null || string.IsNullOrEmpty(r.Value.Token))
                {
                    done?.Invoke(false, r.Status == 404 ? "Mã không đúng hoặc đã hết hạn" : r.Error);
                    return;
                }
                // từ giây này tài khoản đã thuộc máy này (máy cũ mất quyền): lưu ngay, kể cả khi bước tải về lỗi
                _account.PlayerId = r.Value.PlayerId;
                _account.Token = r.Value.Token;
                _account.Name = r.Value.Name;
                _account.SaveRevision = 0;
                _account.SaveIds = null;
                _account.UploadedHash = null;
                _account.NeedsDownload = true;
                _api.Token = _account.Token;
                SaveAccount();
                DownloadForRestart(done);
            });
        }

        /// <summary>Tải dữ liệu game của tài khoản về, đặt chờ ở khóa "restore", báo App mở lại game.</summary>
        private void DownloadForRestart(Action<bool, string> done)
        {
            if (_downloading) return;
            _downloading = true;
            _api.GetSave(s =>
            {
                _downloading = false;
                if (!s.Ok || s.Value == null)
                {
                    done?.Invoke(false, "Đã nhận tài khoản nhưng chưa tải được dữ liệu (" + s.Error + "). Game sẽ tự thử lại khi có mạng.");
                    if (s.Unreachable) Fail(s.Error);
                    return;
                }
                if (string.IsNullOrEmpty(s.Value.Data))   // tài khoản chưa từng lưu game lên: giữ thú đang có trên máy
                {
                    _account.NeedsDownload = false;
                    _account.SaveRevision = s.Value.Revision;
                    SaveAccount();
                    done?.Invoke(true, "Đã nhận tài khoản " + _account.Name + " (chưa có dữ liệu thú trên máy chủ, giữ thú trên máy này)");
                    UploadIfChanged();
                    return;
                }
                GameSave g;
                try
                {
                    g = _serializer.Deserialize<GameSave>(s.Value.Data);
                }
                catch (Exception e)
                {
                    g = null;
                    _log.Error("[PawAI] Dữ liệu trên máy chủ hỏng: " + e.Message);
                }
                if (g == null)
                {
                    done?.Invoke(false, "Dữ liệu trên máy chủ bị hỏng");
                    return;
                }
                _save.Save(PendingRestoreKey, g);
                _account.NeedsDownload = false;
                _account.SaveRevision = s.Value.Revision;
                _account.SaveIds = s.Value.Id == null ? null : new List<string> { s.Value.Id };
                _account.UploadedHash = null;
                SaveAccount();
                RestartPending = true;
                string pet = g.Pet != null ? g.Pet.Name : "thú";
                _log.Info("[PawAI] Đã tải dữ liệu chuyển máy (" + pet + "), chờ mở lại game");
                done?.Invoke(true, "Đã nhận " + pet + " của " + _account.Name + ". Đóng game rồi mở lại để chơi tiếp.");
                RestartNeeded?.Invoke();
                if (_forked) _bus.Publish(new NewerSaveFound());
            });
        }

        // ------------------------------------------------------------------

        private void Fail(string error)
        {
            LastError = error;
            _retryIn = _cfg.RetryEverySeconds;
            SetState(OnlineState.Offline);
            _log.Warn("[PawAI] Máy chủ: " + error + " (thử lại sau " + _cfg.RetryEverySeconds.ToString("0") + " giây)");
        }

        private void SetState(OnlineState s)
        {
            if (State == s) return;
            State = s;
            _bus.Publish(new OnlineChanged(s));
        }

        private void SaveAccount() => _save.Save(AccountKey, _account);
    }
}
