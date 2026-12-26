using System;
using System.IO;
using PawAI.Core;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.Networking;

namespace PawAI.App
{
    /// <summary>Tải model đang ở bước nào (hòm thư hiện theo).</summary>
    public enum ModelDownloadState { Idle = 0, Downloading = 1, Done = 2, Failed = 3 }

    /// <summary>
    /// Tải file model GGUF về máy (Phase 14.3) bằng UnityWebRequest: ghi thẳng ra file ".part" (không giữ 500 MB trong RAM),
    /// tải dở thì lần sau tải tiếp từ chỗ dừng (Range), mạng đứng quá lâu thì dừng (giữ phần đã tải).
    /// Xong thì kiểm 4 byte đầu "GGUF" (không phải trang lỗi / file hỏng) rồi mới đổi tên thành file thật.
    /// </summary>
    public sealed class ModelDownloader
    {
        /// <summary>Không nhận thêm byte nào trong bấy nhiêu giây = mạng đứng: dừng, giữ phần đã tải.</summary>
        public const float StallSeconds = 60f;

        private UnityWebRequest _req;
        private string _url, _part, _final;
        private long _startBytes, _approx;
        private bool _resumed;
        private ulong _lastBytes;
        private float _stall;

        public ModelDownloadState State { get; private set; }
        public string Error { get; private set; }

        /// <summary>Đã có bao nhiêu byte (cả phần tải từ lần trước) / tổng bao nhiêu (chưa biết thì lấy cỡ ước lượng).</summary>
        public long Bytes { get; private set; }
        public long Total { get; private set; }

        public float Progress => Total > 0 ? Mathf.Clamp01((float)((double)Bytes / Total)) : 0f;

        public bool Busy => _req != null;

        /// <summary>Phần đã tải dở của file này (để hòm thư ghi "tải tiếp").</summary>
        public static long PartBytes(string finalPath)
        {
            string part = finalPath + ".part";
            return File.Exists(part) ? new FileInfo(part).Length : 0L;
        }

        public void Start(string url, string finalPath, long approxBytes)
        {
            if (_req != null) return;
            _url = url;
            _final = finalPath;
            _part = finalPath + ".part";
            _approx = approxBytes;
            Error = null;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(finalPath));
            }
            catch (Exception e)
            {
                Fail("không tạo được thư mục: " + e.Message);
                return;
            }
            Begin(File.Exists(_part) ? new FileInfo(_part).Length : 0L);
        }

        private void Begin(long from)
        {
            _startBytes = from;
            _resumed = from > 0;
            _lastBytes = 0;
            _stall = 0f;
            _req = UnityWebRequest.Get(_url);
            // ghi thẳng ra file; tải tiếp thì ghi nối vào cuối. Dừng giữa chừng KHÔNG xóa phần đã tải.
            var file = new DownloadHandlerFile(_part, _resumed) { removeFileOnAbort = false };
            _req.downloadHandler = file;
            if (_resumed) _req.SetRequestHeader("Range", "bytes=" + from + "-");
            Bytes = from;
            Total = Math.Max(from, _approx);
            State = ModelDownloadState.Downloading;
            _req.SendWebRequest();
        }

        /// <summary>Dừng tải (giữ phần đã tải để lần sau tải tiếp).</summary>
        public void Cancel()
        {
            if (_req == null) return;
            _req.Abort();
            _req.Dispose();
            _req = null;
            State = ModelDownloadState.Idle;
        }

        /// <summary>Gọi mỗi frame.</summary>
        public void Tick(float dt)
        {
            if (_req == null) return;
            long code = _req.responseCode;
            if (_resumed && code == 200)   // máy chủ không cho tải tiếp: phần cũ + file mới sẽ hỏng → tải lại từ đầu
            {
                Restart();
                return;
            }
            if (_resumed && code == 416)   // phần đã tải lớn hơn / bằng file: tải lại từ đầu cho chắc
            {
                Restart();
                return;
            }
            ulong got = _req.downloadedBytes;
            if (got != _lastBytes)
            {
                _lastBytes = got;
                _stall = 0f;
            }
            else _stall += dt;
            Bytes = _startBytes + (long)got;
            long length = ParseLong(_req.GetResponseHeader("Content-Length"));
            if (length > 0) Total = _startBytes + length;
            if (!_req.isDone)
            {
                if (_stall < StallSeconds) return;
                Cancel();
                Fail("mạng đứng quá lâu — chạm Tải tiếp nhé");
                return;
            }
            UnityWebRequest req = _req;
            _req = null;
            bool ok = req.result == UnityWebRequest.Result.Success && (code == 200 || code == 206);
            string error = req.error;
            req.Dispose();
            if (!ok)
            {
                Fail(code >= 400 ? "máy chủ trả lỗi " + code : string.IsNullOrEmpty(error) ? "không tải được" : error);
                return;
            }
            Finish();
        }

        private void Restart()
        {
            Cancel();
            TryDelete(_part);
            Begin(0L);
        }

        private void Finish()
        {
            try
            {
                var head = new byte[4];
                int n;
                using (FileStream fs = File.OpenRead(_part)) n = fs.Read(head, 0, 4);
                if (n < 4 || !LocalModels.LooksLikeGguf(head))
                {
                    TryDelete(_part);
                    Fail("file tải về không phải model (đường link sai?)");
                    return;
                }
                if (File.Exists(_final)) File.Delete(_final);
                File.Move(_part, _final);
                Bytes = Total = new FileInfo(_final).Length;
#if UNITY_IOS
                UnityEngine.iOS.Device.SetNoBackupFlag(_final);   // tải lại được: không sao lưu 500 MB lên iCloud
#endif
                State = ModelDownloadState.Done;
            }
            catch (Exception e)
            {
                Fail("không lưu được file (máy hết chỗ trống?): " + e.Message);
            }
        }

        private void Fail(string error)
        {
            Error = error;
            State = ModelDownloadState.Failed;
            Debug.LogWarning("[PawAI] Tải model lỗi: " + error);
        }

        private static long ParseLong(string s) => long.TryParse(s, out long v) ? v : 0L;

        public static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawAI] Không xóa được " + path + ": " + e.Message);
            }
        }
    }

    /// <summary>
    /// Giữ bộ não AI trên máy (Phase 14.3): file model ở persistentDataPath/models, bộ chạy LLM (plugin LLMUnity, null nếu bản build
    /// chưa cài plugin), đường nối <see cref="LocalMindLink"/> cho BrainService, bộ tải model.
    /// Model chỉ nạp khi bé có việc cần nghĩ; nghỉ lâu / ẩn app thì giải phóng cho nhẹ máy.
    /// Không chứa luật game: chỉ quản lý file + bộ nhớ. GameBootstrap gọi <see cref="Tick"/> mỗi frame.
    /// </summary>
    public sealed class MindHost
    {
        /// <summary>Bấy nhiêu giây không nhờ gì thì giải phóng model (nạp lại mất vài giây).</summary>
        public const float IdleUnloadSeconds = 180f;

        private readonly SettingsService _settings;
        private readonly ILocalLlm _llm;
        private readonly ModelDownloader _download = new ModelDownloader();
        private readonly OfflineMind _offline = new OfflineMind();
        private readonly ModelAutoFetch _auto = new ModelAutoFetch();
        private bool _hasModel, _manual;
        private float _idle;

        /// <summary>
        /// Tải model xong (true) / lỗi (false + lý do): App báo cho bạn dù đang ở đâu trong vườn. Tự tải (Phase 18) mà lỗi thì không báo
        /// (tự thử lại sau), chỉ báo khi chính bạn bấm tải.
        /// </summary>
        public event Action<bool, string> DownloadFinished;

        public MindHost(SettingsService settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _llm = LocalLlmRegistry.Create();   // null = chưa cài plugin LLMUnity (bé dùng bộ não cục bộ)
            DropOtherModels();
            Refresh();
            if (_llm == null) return;
            Link = new LocalMindLink(_llm)
            {
                Enabled = settings.MindOn,
                CanLoad = () => _hasModel && RamOk,
                Wake = Load,
            };
        }

        /// <summary>Đường nối cho BrainService (chưa có plugin = OfflineMind).</summary>
        public IMindLink Mind => (IMindLink)Link ?? _offline;

        public LocalMindLink Link { get; }

        /// <summary>Bản build này có bộ chạy LLM không (đã cài plugin LLMUnity).</summary>
        public bool Installed => _llm != null;

        /// <summary>Model game tự chọn theo RAM máy (người chơi không đổi được): đủ RAM thì Qwen 3.5, máy 3 đến 3,5 GB thì Qwen 2.5 nhẹ hơn.</summary>
        public LocalModelInfo Model => LocalModels.ForRam(RamMb);

        public static string ModelDir => Path.Combine(Application.persistentDataPath, SaveLayout.Models);

        public string ModelPath => Path.Combine(ModelDir, Model.File);

        public bool HasModel => _hasModel;

        /// <summary>RAM của máy (MB). 0 = không đọc được.</summary>
        public static int RamMb => SystemInfo.systemMemorySize;

        public bool RamOk => RamMb <= 0 || RamMb >= Model.MinRamMb;

        public bool On => _settings.MindOn;

        public LocalLlmState LlmState => _llm?.State ?? LocalLlmState.Off;

        public string LlmError => _llm?.Error;

        public ModelDownloader Download => _download;

        /// <summary>Tự tải bộ não AI khi có Wi-Fi (Phase 18): chờ Wi-Fi, thử lại khi lỗi.</summary>
        public ModelAutoFetch Auto => _auto;

        /// <summary>Mạng của máy lúc này.</summary>
        public static NetKind Net =>
            Application.internetReachability == NetworkReachability.ReachableViaLocalAreaNetwork ? NetKind.Wifi
          : Application.internetReachability == NetworkReachability.ReachableViaCarrierDataNetwork ? NetKind.Cellular : NetKind.None;

        /// <summary>Đang chờ gì để tải model (chữ hiện ở hòm thư).</summary>
        public FetchWait FetchState => _auto.State(Installed, RamOk, _hasModel, _download.Busy, _settings.MindOn, Net, _settings.MindOnCellular);

        /// <summary>Bé đang nghĩ bằng AI (đang nạp model hoặc đang viết).</summary>
        public bool Working => Link != null && (Link.Busy || Link.Waiting);

        /// <summary>Đang dùng mạng di động (4G/5G): hòm thư hỏi lại trước khi tải 500 MB.</summary>
        public static bool OnCarrier => Application.internetReachability == NetworkReachability.ReachableViaCarrierDataNetwork;

        public static bool Offline => Application.internetReachability == NetworkReachability.NotReachable;

        private void Refresh() => _hasModel = File.Exists(ModelPath);

        private void Load()
        {
            if (_llm == null) return;
            Refresh();   // file model có thể đã bị xóa (dọn máy): biết ngay để tự tải lại, không chờ hỏng mỗi 10 phút
            if (!_hasModel || !RamOk || !_settings.MindOn) return;
            _idle = 0f;
            _llm.Load(ModelPath, MindPrompts.System);
        }

        public void Tick(float dt)
        {
            // tự tải (Phase 18): có Wi-Fi thì tải, rời Wi-Fi / tắt bộ não AI thì tạm dừng (giữ phần đã tải), lỗi thì tự thử lại sau
            FetchAction act = _auto.Tick(dt, Installed, RamOk, _hasModel, _download.Busy, _settings.MindOn, Net, _settings.MindOnCellular);
            if (act == FetchAction.Start) BeginDownload(false);
            else if (act == FetchAction.Pause && _download.Busy)
            {
                _download.Cancel();
                Debug.Log("[PawAI] Tạm dừng tải bộ não AI (" + (_settings.MindOn ? "đang dùng 4G / 5G, chờ Wi-Fi" : "bộ não AI đang tắt") + ")");
            }
            if (_download.Busy)
            {
                _download.Tick(dt);
                if (!_download.Busy)
                {
                    bool ok = _download.State == ModelDownloadState.Done;
                    bool failed = _download.State == ModelDownloadState.Failed;
                    if (ok)
                    {
                        Refresh();
                        _auto.Reset();
                    }
                    else if (failed) _auto.Failed();   // tự thử lại sau 20 giây, 1, 3, 10 phút...
                    if (ok || (failed && _manual)) DownloadFinished?.Invoke(ok, _download.Error);
                    if (failed && !_manual) Debug.Log("[PawAI] Tự tải bộ não AI lỗi (" + _download.Error + "), thử lại sau " + Mathf.RoundToInt(_auto.RetryIn) + " giây");
                    _manual = false;
                }
            }
            if (Link == null) return;
            Link.Enabled = _settings.MindOn;
            Link.Tick(dt);
            _idle = Working ? 0f : _idle + dt;
            if (_idle >= IdleUnloadSeconds && _llm.State == LocalLlmState.Ready)   // đang nạp thì để nạp xong (máy chậm nạp tới ~2 phút)
            {
                _llm.Unload();
                Debug.Log("[PawAI] Bộ não AI nghỉ lâu: giải phóng model cho nhẹ máy");
            }
        }

        /// <summary>Ẩn app: dừng việc đang nghĩ + giải phóng model (máy hay tắt app chạy nền đang giữ nhiều RAM).</summary>
        public void OnPause()
        {
            if (_llm == null) return;
            Link.Cancel();
            _llm.Unload();
        }

        /// <summary>Bạn bấm tải ngay (hòm thư): không chờ lượt thử lại, lỗi thì báo.</summary>
        public void StartDownload()
        {
            _auto.Reset();
            BeginDownload(true);
        }

        private void BeginDownload(bool manual)
        {
            if (_download.Busy || _hasModel) return;
            _manual = manual;
            LocalModelInfo m = Model;
            Debug.Log("[PawAI] " + (manual ? "Bắt đầu" : "Tự") + " tải bộ não AI: " + m.Name + " (" + LocalModels.Size(m.ApproxBytes) + ")");
            _download.Start(m.Url, ModelPath, m.ApproxBytes);
        }

        public void CancelDownload() => _download.Cancel();

        /// <summary>Xóa model (và phần tải dở) khỏi máy: giải phóng chỗ trống. Bé quay về bộ não cục bộ.</summary>
        public void DeleteModel()
        {
            _download.Cancel();
            Link?.Cancel();
            _llm?.Unload();
            ModelDownloader.TryDelete(ModelPath);
            ModelDownloader.TryDelete(ModelPath + ".part");
            Refresh();
        }

        /// <summary>Xóa file model khác với model game đã chọn cho máy này (bản cũ cho đổi model, hoặc máy được nâng RAM): máy chỉ giữ 1 model.</summary>
        private void DropOtherModels()
        {
            foreach (LocalModelInfo m in LocalModels.Catalog)
            {
                if (m.Id == Model.Id) continue;
                string path = Path.Combine(ModelDir, m.File);
                if (File.Exists(path)) ModelDownloader.TryDelete(path);
                if (File.Exists(path + ".part")) ModelDownloader.TryDelete(path + ".part");
            }
        }

        /// <summary>Model lỗi lúc nạp: cho thử lại (lần nhờ sau nạp lại từ đầu).</summary>
        public void Retry()
        {
            if (_llm == null) return;
            _llm.Unload();
            Refresh();
        }

        /// <summary>1 dòng trạng thái cho hòm thư / bảng DEV.</summary>
        public string Status()
        {
            if (_llm == null) return "bản game này chưa gắn bộ chạy AI";
            if (!RamOk) return "máy có " + RamText(RamMb) + " RAM, cần từ " + RamText(Model.MinRamMb) + " để bé nghĩ bằng AI";
            if (_download.Busy) return "đang tải " + Mathf.RoundToInt(_download.Progress * 100f) + "% (" + LocalModels.Size(_download.Bytes) + " / " + LocalModels.Size(_download.Total) + ")";
            if (!_hasModel)
            {
                long part = ModelDownloader.PartBytes(ModelPath);
                string done = part > 0 ? " (đã tải " + LocalModels.Size(part) + ")" : "";
                switch (FetchState)
                {
                    case FetchWait.Off: return "đang tắt · bật lại thì bé tự tải model" + done;
                    case FetchWait.WaitWifi: return "chờ Wi-Fi để tự tải" + done + " — hoặc cho phép tải bằng 4G / 5G";
                    case FetchWait.WaitNet: return "chưa có mạng · có mạng là bé tự tải" + done;
                    case FetchWait.Retrying:
                        return "tải chưa được (" + (_download.Error ?? "mạng chập chờn") + ") · tự thử lại sau " + Mathf.CeilToInt(_auto.RetryIn) + " giây" + done;
                    default: return "sắp tự tải" + done;
                }
            }
            if (!_settings.MindOn) return "đang tắt";
            switch (_llm.State)
            {
                case LocalLlmState.Loading: return "đang nạp model...";
                case LocalLlmState.Ready: return Working ? "đang nghĩ..." : "sẵn sàng";
                case LocalLlmState.Failed: return "lỗi lúc nạp model: " + (_llm.Error ?? "không rõ");
                default: return Working ? "đang nạp model..." : "đã bật · nạp khi bé cần nghĩ";
            }
        }

        public static string RamText(int mb) => mb >= 1000 ? (mb / 1024f).ToString("0.#").Replace('.', ',') + " GB" : mb + " MB";
    }
}
