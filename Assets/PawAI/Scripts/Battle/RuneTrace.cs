using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>
    /// Nét sáng hướng dẫn sau khi chọn 1 lá bùa (C# thuần để test; hình ở GestureLayer): hình đang hiện, nằm ở đâu trên màn, ngón tay lần theo được tới đâu.
    ///  * Lần theo gần hết nét là coi như vẽ đúng, dù tay run hay vẽ chậm; bắt đầu từ đầu nào cũng được.
    ///  * Tự tắt sau <see cref="Seconds"/> giây không đụng tới; đang đặt tay thì không đếm.
    /// Toạ độ tính bằng bề cao màn hình.
    /// </summary>
    public sealed class RuneTrace
    {
        /// <summary>Nét sáng chờ bao lâu.</summary>
        public const float Seconds = 6f;

        /// <summary>Lá bùa còn hồi trong bấy nhiêu giây thì vẫn mở nét sáng (vẽ xong là vừa kịp); lâu hơn thì chỉ báo còn mấy giây.</summary>
        public const float EarlySeconds = 1.2f;

        /// <summary>Lần theo tới đâu thì tính là xong / tới đâu thì rõ ràng là đang cố lần theo.</summary>
        public const float DoneAt = 0.88f, TriedAt = 0.3f;

        private const int N = 48, Ahead = 7;
        private const float Near = 0.15f, Wander = 1.9f;   // lệch tối đa (so với khung hình); đi lòng vòng quá Wander lần độ dài nét thì không tính

        private GPoint[] _path;
        private float _length, _left, _x, _y, _walked;
        private int _fore = -1, _back = -1;   // lần xuôi / lần ngược tới điểm nào (-1 = chưa đặt tay vào đầu đó). Vòng tròn thì 2 đầu trùng nhau: theo cả 2
        private bool _touching;

        public Shape Shape { get; private set; } = Shape.None;
        public bool On => Shape != Shape.None;

        /// <summary>Tâm + cạnh khung của nét sáng.</summary>
        public float CX { get; private set; }
        public float CY { get; private set; }
        public float Size { get; private set; } = 0.2f;

        public float Left01 => On ? Math.Max(0f, _left / Seconds) : 0f;

        /// <summary>Đang lần từ cuối nét ngược về đầu.</summary>
        public bool Reverse => _back > _fore;

        /// <summary>Đã lần theo được bao nhiêu phần nét (0..1).</summary>
        public float Progress => On ? Math.Max(0, Math.Max(_fore, _back)) / (float)(N - 1) : 0f;

        /// <summary>Lần theo gần trọn nét: nhấc tay là ra đúng chiêu này.</summary>
        public bool Done => On && Progress >= DoneAt && _walked <= Wander * _length * Size;

        /// <summary>Có lần theo mà chưa tới nơi (nhấc tay thì mời vẽ lại, không tính là nét khác).</summary>
        public bool Tried => On && !Done && Progress >= TriedAt;

        /// <summary>Lá bùa còn hồi `wait` giây: có mở nét sáng không.</summary>
        public static bool CanOpen(float wait) => wait <= EarlySeconds;

        /// <summary>Chọn lá bùa. Đang mở đúng hình đó thì tắt đi (chạm lần nữa = thôi). true = nét sáng đang mở.</summary>
        public bool Pick(Shape s)
        {
            if (s == Shape.None || s == Shape)
            {
                Close();
                return false;
            }
            Shape = s;
            _path = RunePath.Even(RunePath.Fitted(s), N);
            _length = RunePath.Length(_path);
            _left = Seconds;
            Release();
            return true;
        }

        public void Close()
        {
            Shape = Shape.None;
            Release();
        }

        private bool Started => _fore >= 0 || _back >= 0;

        /// <summary>Đặt nét sáng ở đâu. Đang lần theo thì nét đứng yên cho dễ vẽ.</summary>
        public void Place(float cx, float cy, float size)
        {
            if (_touching && Started) return;
            CX = cx;
            CY = cy;
            Size = size;
        }

        /// <summary>Đếm giờ chờ. true = vừa tự tắt.</summary>
        public bool Tick(float dt)
        {
            if (!On || _touching) return false;
            if ((_left -= dt) > 0f) return false;
            Close();
            return true;
        }

        public void Begin(float x, float y)
        {
            _touching = true;
            _fore = _back = -1;
            _walked = 0f;
            _x = x;
            _y = y;
            _left = Seconds;
            if (On) Step(x, y);
        }

        public void Move(float x, float y)
        {
            if (!_touching || !On) return;
            float dx = x - _x, dy = y - _y, d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d < 1e-5f) return;
            if (Started) _walked += d;
            int n = Math.Max(1, (int)Math.Ceiling(d / (0.04f * Size)));   // ngón tay lướt nhanh: chêm điểm cho khỏi nhảy cóc
            float x0 = _x, y0 = _y;
            for (int i = 1; i <= n; i++) Step(x0 + dx * i / n, y0 + dy * i / n);
            _x = x;
            _y = y;
        }

        /// <summary>Nhấc tay (đọc <see cref="Done"/> / <see cref="Tried"/> trước khi gọi).</summary>
        public void Release()
        {
            _touching = false;
            _fore = _back = -1;
            _walked = 0f;
        }

        private void Step(float x, float y)
        {
            float ux = (x - CX) / Size + 0.5f, uy = (y - CY) / Size + 0.5f;
            if (!Started)
            {
                if (Dist2(_path[0], ux, uy) <= Near * Near * 1.7f) _fore = 0;   // đặt tay vào đầu nét thì dễ tính hơn
                if (Dist2(_path[N - 1], ux, uy) <= Near * Near * 1.7f) _back = 0;
                return;
            }
            _fore = Along(_fore, false, ux, uy);
            _back = Along(_back, true, ux, uy);
        }

        /// <summary>Đang ở điểm `at`: ngón tay (x, y) đưa tới điểm nào kế tiếp (không lùi, không nhảy cóc xa).</summary>
        private int Along(int at, bool reverse, float x, float y)
        {
            if (at < 0) return at;
            float best = Near * Near;
            int hit = at;
            for (int i = at; i <= Math.Min(N - 1, at + Ahead); i++)
            {
                float d = Dist2(_path[reverse ? N - 1 - i : i], x, y);
                if (d > best) continue;
                best = d;
                hit = i;
            }
            return hit;
        }

        private static float Dist2(GPoint p, float x, float y) => (p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y);
    }
}
