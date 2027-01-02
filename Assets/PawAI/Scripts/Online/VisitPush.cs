using System;

namespace PawAI.Online
{
    /// <summary>Chỗ xin địa chỉ nhận thông báo đẩy của máy này (bản Unity: MobilePushTokens ở PawAI.App; Editor / test: bản giả).</summary>
    public interface IPushTokens
    {
        /// <summary>Với những gì máy chủ đang bật, máy này nhận được kiểu nào (<see cref="PushKinds"/>). null = không nhận được.</summary>
        string KindFor(PushInfo server);

        /// <summary>Xin địa chỉ. done(null) = không xin được (máy chặn thông báo, không có mạng...). Gọi lại trên luồng chính.</summary>
        void Fetch(PushInfo server, Action<string> done);
    }

    /// <summary>
    /// Đăng ký máy này với máy chủ để được báo khi có bạn xin qua chơi lúc game đang tắt (GDD G117, C# thuần). Mỗi lần mở game gửi lại địa chỉ 1 lần (địa chỉ có thể đổi);
    /// đổi công tắc, đổi tài khoản, sang múi giờ khác thì gửi lại ngay. Máy chủ bản cũ hoặc chưa cài khóa: không làm gì, Cài đặt cũng giấu công tắc.
    /// </summary>
    public sealed class VisitPush
    {
        /// <summary>Không được thì thử lại sau bấy nhiêu giây, lần sau lâu gấp đôi, tới nhiều nhất 30 phút.</summary>
        public const float RetrySeconds = 60f, RetryMaxSeconds = 1800f;

        private readonly ServerApi _api;
        private readonly IPushTokens _os;
        private PushInfo _server;
        private bool _asked, _busy;
        private float _wait;
        private int _fails;
        private string _done;

        public VisitPush(ServerApi api, IPushTokens os)
        {
            _api = api ?? throw new ArgumentNullException(nameof(api));
            _os = os ?? throw new ArgumentNullException(nameof(os));
        }

        /// <summary>Đang nối máy chủ + tài khoản nào (null = chưa có), công tắc đang bật không, giờ trên máy − UTC. App nối vào.</summary>
        public Func<string> Account { get; set; }
        public Func<bool> Wanted { get; set; }
        public Func<int> OffsetMinutes { get; set; }

        /// <summary>Máy chủ gửi được và máy này nhận được: lúc đó Cài đặt mới hiện công tắc.</summary>
        public bool Available => _server != null && _os.KindFor(_server) != null;

        /// <summary>Máy chủ đã nhận địa chỉ của máy này.</summary>
        public bool Registered { get; private set; }

        /// <summary>1 dòng cho bảng DEV.</summary>
        public string Status => !_asked ? "chưa hỏi máy chủ" : _server == null ? "máy chủ bản cũ" : !Available ? "máy chủ chưa cài cho máy này" : Registered ? "đã đăng ký" : _busy ? "đang đăng ký" : Wanted?.Invoke() == true ? "chưa xin được địa chỉ" : "tắt";

        public void Update(float dt)
        {
            _wait -= Math.Max(0f, dt);
            if (_busy || _wait > 0f) return;
            string me = Account?.Invoke();
            if (string.IsNullOrEmpty(me)) return;
            if (!_asked)
            {
                _busy = true;
                _api.Push(r =>
                {
                    _busy = false;
                    _asked = r.Ok || r.Status == 404;   // 404 = máy chủ bản cũ, khỏi hỏi lại trong lần mở game này
                    _server = r.Ok ? r.Value : null;
                    if (!_asked) Later();
                });
                return;
            }
            if (!Available) return;
            bool want = Wanted?.Invoke() == true;
            int offset = OffsetMinutes?.Invoke() ?? 0;
            string now = me + "|" + (want ? offset.ToString() : "off");
            if (now == _done) return;
            _busy = true;
            if (!want)
            {
                _api.DeletePush(r => Finish(r, now, false));
                return;
            }
            string kind = _os.KindFor(_server);
            _os.Fetch(_server, token =>
            {
                if (token == null)
                {
                    _busy = false;
                    Later();
                    return;
                }
                _api.PutPush(new PushTarget { Kind = kind, Token = token, OffsetMinutes = offset }, r => Finish(r, now, true));
            });
        }

        private void Finish(ApiResult<PushInfo> r, string state, bool on)
        {
            _busy = false;
            if (r.Ok)
            {
                _done = state;
                Registered = on;
                _fails = 0;
            }
            else Later();
        }

        private void Later() => _wait = Math.Min(RetryMaxSeconds, RetrySeconds * (1 << Math.Min(_fails++, 5)));

        /// <summary>Người chơi vừa bật công tắc: thử ngay, không đợi hết nhịp chờ.</summary>
        public void RetryNow()
        {
            _wait = 0f;
            _fails = 0;
        }
    }
}
