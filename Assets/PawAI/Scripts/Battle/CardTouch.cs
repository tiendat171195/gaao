using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>
    /// Ngón tay đặt xuống đúng 1 lá bùa (thẻ chiêu) ở đáy màn: CHẠM, KÉO LÊN hay đang VẼ / VUỐT như mọi chỗ khác? (Dat 25/12: "bấm vào lá bùa hoặc
    /// kéo thả lá bùa lên trên thì hiện nét vẽ ánh sáng"; C# thuần để test.)
    ///  * Nhấc tay tại chỗ = chạm; đi lên gần thẳng rồi thả = kéo lên. Cả 2 đều là chọn lá bùa đó.
    ///  * Đi ngang, đi xuống, hoặc đang đi lên mà bẻ hướng = không phải kéo bùa: trả lại các điểm đã đi (<see cref="Held"/>) cho nét vẽ / cú vuốt né.
    ///  * Kéo lên rồi đưa về chỗ cũ = đổi ý, không chọn.
    /// Toạ độ tính bằng bề cao màn hình.
    /// </summary>
    public sealed class CardTouch
    {
        public enum Result { None, Tap, Lift, Back }

        /// <summary>Hướng kéo lệch khỏi phương thẳng đứng quá mức này (tan 50°) thì không phải kéo lên.</summary>
        private const float Lean = 1.19f;

        /// <summary>Đường kéo cong tới bấy nhiêu (so với quãng xa nhất) vẫn là kéo; hơn nữa là đang vẽ hình.</summary>
        private const float Sway = 0.17f, SwayMin = 0.02f;

        private readonly List<GPoint> _held = new List<GPoint>(32);
        private float _t0, _far, _x, _y;
        private int _farAt;

        /// <summary>Lá bùa đang nằm dưới ngón tay (-1 = không có).</summary>
        public int Card { get; private set; } = -1;

        public bool Down => Card >= 0;

        /// <summary>Lá bùa đã rời chỗ, đang đi theo ngón tay.</summary>
        public bool Lifting => Down && _far > PathTouch.Slip;

        public float DX => Down ? _x - _held[0].X : 0f;
        public float DY => Down ? _y - _held[0].Y : 0f;

        /// <summary>Các điểm đã đi (điểm đầu = chỗ đặt tay).</summary>
        public IReadOnlyList<GPoint> Held => _held;
        public float StartTime => _t0;

        public void Begin(int card, float x, float y, float now)
        {
            Card = card;
            _x = x;
            _y = y;
            _t0 = now;
            _far = 0f;
            _farAt = 0;
            _held.Clear();
            _held.Add(new GPoint(x, y));
        }

        /// <summary>Ngón tay tới (x, y). true = hóa ra đang vẽ / vuốt: lá bùa buông ra, đưa <see cref="Held"/> (đã gồm điểm này) vào nét.</summary>
        public bool Move(float x, float y)
        {
            if (!Down) return false;
            _x = x;
            _y = y;
            GPoint last = _held[_held.Count - 1];
            if (Dist(last.X, last.Y, x, y) < 0.002f) return false;
            _held.Add(new GPoint(x, y));
            float d = Dist(_held[0].X, _held[0].Y, x, y);
            if (d > _far)
            {
                _far = d;
                _farAt = _held.Count - 1;
            }
            if (_far <= PathTouch.Slip || IsLift()) return false;
            Card = -1;
            return true;
        }

        /// <summary>Nhấc tay. Gọi <see cref="Move"/> với điểm cuối trước đã.</summary>
        public Result End()
        {
            if (!Down) return Result.None;
            float up = _y - _held[0].Y, top = _held[_farAt].Y - _held[0].Y;
            Card = -1;
            if (_far <= PathTouch.Slip) return Result.Tap;
            return up >= 0.5f * top ? Result.Lift : Result.Back;
        }

        public void Cancel()
        {
            Card = -1;
            _held.Clear();
        }

        /// <summary>Đường đi tới giờ có phải 1 cú kéo lên gần thẳng không.</summary>
        private bool IsLift()
        {
            float ax = _held[_farAt].X - _held[0].X, ay = _held[_farAt].Y - _held[0].Y;
            if (ay <= 0f || Math.Abs(ax) > ay * Lean) return false;
            float room = Math.Max(SwayMin, Sway * _far);
            foreach (GPoint p in _held)
                if (Math.Abs((p.X - _held[0].X) * ay - (p.Y - _held[0].Y) * ax) / _far > room) return false;
            return true;
        }

        private static float Dist(float ax, float ay, float bx, float by) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));
    }
}
