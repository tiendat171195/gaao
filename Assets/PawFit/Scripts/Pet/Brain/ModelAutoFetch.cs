using System;

namespace PawFit.Pet
{
    /// <summary>Mạng của máy lúc này (App đọc từ Application.internetReachability).</summary>
    public enum NetKind { None = 0, Wifi = 1, Cellular = 2 }

    /// <summary>Việc nên làm với bộ tải model lúc này.</summary>
    public enum FetchAction { None = 0, Start = 1, Pause = 2 }

    /// <summary>Trạng thái để hiện cho bạn (chip trên HUD / hòm thư).</summary>
    public enum FetchWait { None = 0, Downloading = 1, WaitWifi = 2, WaitNet = 3, Retrying = 4, Done = 5, Unsupported = 6, Off = 7 }

    /// <summary>
    /// Tự tải bộ não AI (Phase 18, C# thuần): không cần bấm gì. Vào game một lúc (vườn dựng xong, máy đỡ bận) thì tự tải khi có
    /// Wi-Fi; đang tải mà chuyển sang 4G / 5G thì tạm dừng (giữ phần đã tải) trừ khi bạn cho phép tải bằng 4G ở hòm thư; mất mạng
    /// / lỗi thì tự thử lại sau 20 giây, 1, 3, 10 phút rồi cứ 10 phút 1 lần. Máy không đủ RAM, bản build chưa có bộ chạy AI,
    /// bạn đã tắt bộ não AI thì không tải. Tải xong thì App tự bật (bé tự nghĩ bằng AI, có báo 1 dòng).
    /// </summary>
    public sealed class ModelAutoFetch
    {
        /// <summary>Vào game bấy nhiêu giây mới bắt đầu tải (để vườn / hướng dẫn chạy mượt lúc đầu).</summary>
        public float FirstDelaySeconds = 6f;

        /// <summary>Lỗi lần 1, 2, 3, 4 thì chờ bấy nhiêu giây rồi thử lại (sau đó giữ khoảng cuối).</summary>
        public float[] RetrySeconds = { 20f, 60f, 180f, 600f };

        private float _played, _wait;
        private int _fails;
        private bool _pausedForCellular;

        /// <summary>Số lần tải lỗi liên tiếp (tải xong / bạn tự bấm thì về 0).</summary>
        public int Fails => _fails;

        /// <summary>Còn bao nhiêu giây nữa thì thử tải lại (0 = không chờ).</summary>
        public float RetryIn => Math.Max(0f, _wait);

        /// <summary>Đang tạm dừng vì chuyển sang 4G / 5G.</summary>
        public bool PausedForCellular => _pausedForCellular;

        /// <summary>
        /// Gọi đều đặn (mỗi frame / mỗi giây). Trả việc App cần làm: bắt đầu / tải tiếp, tạm dừng, hoặc không làm gì.
        /// installed = bản build có bộ chạy AI; ramOk = máy đủ RAM; hasModel = đã có file model; busy = đang tải;
        /// mindOn = bạn chưa tắt bộ não AI; allowCellular = bạn cho tải bằng 4G / 5G.
        /// </summary>
        public FetchAction Tick(float seconds, bool installed, bool ramOk, bool hasModel, bool busy, bool mindOn, NetKind net, bool allowCellular)
        {
            seconds = Math.Max(0f, seconds);
            _played += seconds;
            if (!installed || !ramOk || hasModel || !mindOn)
                return busy && (!mindOn || hasModel) ? FetchAction.Pause : FetchAction.None;
            bool netOk = net == NetKind.Wifi || (net == NetKind.Cellular && allowCellular);
            if (busy)
            {
                if (net == NetKind.Cellular && !allowCellular)
                {
                    _pausedForCellular = true;   // vừa rời Wi-Fi: dừng, giữ phần đã tải, có Wi-Fi lại thì tải tiếp ngay
                    return FetchAction.Pause;
                }
                return FetchAction.None;
            }
            if (_wait > 0f) _wait -= seconds;
            if (_played < FirstDelaySeconds || _wait > 0f || !netOk) return FetchAction.None;
            _pausedForCellular = false;
            return FetchAction.Start;
        }

        /// <summary>Tải lỗi (mất mạng, máy chủ lỗi, mạng đứng): chờ rồi tự thử lại, mỗi lần chờ lâu hơn.</summary>
        public void Failed()
        {
            _fails++;
            int i = Math.Min(_fails, RetrySeconds.Length) - 1;
            _wait = RetrySeconds.Length > 0 ? RetrySeconds[Math.Max(0, i)] : 60f;
        }

        /// <summary>Tải xong / bạn tự bấm tải: hết đếm lỗi, không chờ.</summary>
        public void Reset()
        {
            _fails = 0;
            _wait = 0f;
            _pausedForCellular = false;
        }

        /// <summary>Đang ở tình trạng nào (để hiện chữ).</summary>
        public FetchWait State(bool installed, bool ramOk, bool hasModel, bool busy, bool mindOn, NetKind net, bool allowCellular)
        {
            if (!installed || !ramOk) return FetchWait.Unsupported;
            if (hasModel) return FetchWait.Done;
            if (!mindOn) return FetchWait.Off;
            if (busy) return FetchWait.Downloading;
            if (_wait > 0f) return FetchWait.Retrying;
            if (net == NetKind.None) return FetchWait.WaitNet;
            if (net == NetKind.Cellular && !allowCellular) return FetchWait.WaitWifi;
            return FetchWait.None;
        }
    }
}
