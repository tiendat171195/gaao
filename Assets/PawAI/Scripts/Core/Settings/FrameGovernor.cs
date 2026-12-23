namespace PawAI.Core
{
    /// <summary>
    /// Canh khung hình (23/12, vườn mới nhiều chi tiết hơn): máy chạy chậm kéo dài thì hạ dần độ nét cảnh 3D, chữ + nút vẫn nét.
    /// Hạ rồi mà không nhanh hơn (nghẽn ở CPU, máy tự khóa 30 hình/giây để tiết kiệm pin) thì trả lại nét và thôi không thử nữa.
    /// Không tự nâng lại giữa chừng: hình lúc nét lúc mờ khó chịu hơn là mờ nhẹ.
    /// </summary>
    public sealed class FrameGovernor
    {
        public const int MaxLevel = 2;

        /// <summary>Đo từng quãng 4 giây; dưới 42 hình/giây suốt 2 quãng liền thì hạ 1 nấc.</summary>
        public const float Window = 4f, Floor = 42f;
        public const int SlowWindows = 2;

        /// <summary>Khung hình dài hơn mức này là đang nạp cảnh / vừa mở lại app, không tính.</summary>
        public const float Hitch = 0.2f;

        /// <summary>Hạ 1 nấc phải nhanh hơn ít nhất 8% mới đáng giữ.</summary>
        public const float Gain = 1.08f;

        private float _time, _rest = 6f, _before;
        private int _frames, _slow;
        private bool _judge, _locked;

        /// <summary>0 = nét nhất, <see cref="MaxLevel"/> = nhẹ nhất.</summary>
        public int Level { get; private set; }

        /// <summary>Số hình/giây của quãng vừa đo.</summary>
        public float Fps { get; private set; }

        /// <summary>Gọi mỗi khung hình (giây thật). true = vừa đổi nấc.</summary>
        public bool Step(float dt)
        {
            if (dt <= 0f) return false;
            if (dt > Hitch)
            {
                _judge = false;   // vừa sang cảnh khác: không so được với lúc trước khi hạ nấc
                _slow = 0;
                Rest(2f);
                return false;
            }
            if (_rest > 0f)
            {
                _rest -= dt;
                return false;
            }
            _time += dt;
            _frames++;
            if (_time < Window) return false;
            Fps = _frames / _time;
            _time = 0f;
            _frames = 0;
            if (_judge)
            {
                _judge = false;
                if (Fps < _before * Gain)
                {
                    _locked = true;
                    return Change(-1);
                }
            }
            _slow = Fps < Floor ? _slow + 1 : 0;
            if (_locked || Level >= MaxLevel || _slow < SlowWindows) return false;
            _before = Fps;
            _judge = true;
            return Change(1);
        }

        private bool Change(int by)
        {
            Level += by;
            _slow = 0;
            Rest(1.5f);   // đổi nấc phải cấp lại khung vẽ, khựng 1–2 hình
            return true;
        }

        private void Rest(float seconds)
        {
            _rest = seconds;
            _time = 0f;
            _frames = 0;
        }
    }
}
