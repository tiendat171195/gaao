using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>
    /// G74 "Vẽ đường săn": ngón tay này đang CHẠM hay đang VẼ? (C# thuần để test.)
    /// Đặt tay xuống thì chưa vội làm gì; ngón tay rời chỗ quá <see cref="Still"/> mới là vẽ (kể cả đoạn vừa đi), nhấc tay tại chỗ là chạm.
    /// Toạ độ tính bằng bề cao màn hình, nên máy to máy nhỏ đều như nhau.
    /// </summary>
    public sealed class PathTouch
    {
        /// <summary>Ngón tay xê dịch dưới mức này vẫn là đứng yên (≈ 2 mm trên điện thoại).</summary>
        public const float Still = 0.015f;

        /// <summary>Gõ nhanh dưới TapSeconds giây thì tay có trượt tới Slip vẫn là chạm.</summary>
        public const float Slip = 0.026f, TapSeconds = 0.16f;

        public enum Result { None, Tap, Stroke }

        private readonly List<GPoint> _held = new List<GPoint>(16);
        private float _x0, _y0, _t0, _movedAt, _far;

        public bool Down { get; private set; }

        /// <summary>Đang vẽ (đã rời chỗ chạm ban đầu).</summary>
        public bool Drawing { get; private set; }

        public float StartX => _x0;
        public float StartY => _y0;

        /// <summary>Các điểm đi được trước khi biết là đang vẽ: đưa hết vào nét.</summary>
        public IReadOnlyList<GPoint> Held => _held;

        public void Begin(float x, float y, float now)
        {
            Down = true;
            Drawing = false;
            _x0 = x;
            _y0 = y;
            _t0 = _movedAt = now;
            _far = 0f;
            _held.Clear();
            _held.Add(new GPoint(x, y));
        }

        /// <summary>Ngón tay đi tới (x, y). true = vừa biết đây là vẽ (đọc <see cref="Held"/>, đã gồm điểm này).</summary>
        public bool Move(float x, float y, float now)
        {
            if (!Down || Drawing) return false;
            float dx = x - _x0, dy = y - _y0, d = (float)Math.Sqrt(dx * dx + dy * dy);
            _far = Math.Max(_far, d);
            if (d < Still * 0.4f) _movedAt = now;   // giữ yên một lúc rồi mới quẹt: tính giờ từ lúc bắt đầu quẹt
            _held.Add(new GPoint(x, y));
            if (_far < (now - _t0 < TapSeconds ? Slip : Still)) return false;
            Drawing = true;
            return true;
        }

        /// <summary>Nhấc tay: chạm hay vẽ. Gọi <see cref="Move"/> với điểm cuối trước đã.</summary>
        public Result End()
        {
            if (!Down) return Result.None;
            Down = false;
            return Drawing ? Result.Stroke : Result.Tap;
        }

        /// <summary>Vẽ được bao nhiêu giây rồi (không tính lúc giữ yên ban đầu).</summary>
        public float Seconds(float now) => Math.Max(0f, now - _movedAt);

        public void Cancel()
        {
            Down = Drawing = false;
            _held.Clear();
        }
    }
}
