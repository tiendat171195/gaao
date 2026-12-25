using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>
    /// Khi nào hiện bảng ấn hướng dẫn giữa trận 1vs1 / Leo tháp (G60, Dat: "guide gesture làm nét lại, đẹp hơn"; G69: 4 ấn). C# thuần, test được.
    ///  * Ấn dùng được mà chưa thuộc: hiện <see cref="ShowSeconds"/> giây, 1 lần mỗi trận (trận nhanh, không che màn lâu).
    ///  * Vừa vẽ gần giống: hiện lại ấn đó <see cref="RemindSeconds"/> giây.
    ///  * Vẽ trúng: ẩn ngay, ấn đó coi như đã thuộc.
    /// </summary>
    public sealed class RuneCoach
    {
        public const float ShowSeconds = 2.6f, RemindSeconds = 2.8f;

        private readonly HashSet<Shape> _known = new HashSet<Shape>(), _showed = new HashSet<Shape>();
        private Shape _shown = Shape.None;
        private float _left;

        /// <summary>Vẽ gần giống ấn `s`: chỉ lại.</summary>
        public void Remind(Shape s)
        {
            if (s != Shape.None) Show(s, RemindSeconds);
        }

        /// <summary>Người chơi đã thuộc ấn này từ trận trước: không tự hiện nữa.</summary>
        public void Know(Shape s) => _known.Add(s);

        /// <summary>
        /// Đang hiện ấn nào trong 4 ấn của trận (chỉ số trong `runes`, -1 = không). `runes` xếp theo thứ tự nên học trước; ấn vừa sẵn sàng mà chưa thuộc thì hiện.
        /// </summary>
        public int Want(IReadOnlyList<Shape> runes, IReadOnlyList<bool> ready, float dt)
        {
            if (_left > 0f) _left -= dt;
            if (_left <= 0f) _shown = Shape.None;
            for (int i = 0; i < runes.Count && _shown == Shape.None; i++)
            {
                Shape s = runes[i];
                if (s == Shape.None || !ready[i] || _known.Contains(s) || !_showed.Add(s)) continue;
                Show(s, ShowSeconds);
            }
            for (int i = 0; i < runes.Count; i++)
                if (_shown != Shape.None && runes[i] == _shown) return i;
            return -1;
        }

        /// <summary>Vẽ trúng 1 trong 4 ấn: thuộc rồi, cất bảng.</summary>
        public void Learn(Shape s)
        {
            _known.Add(s);
            if (s != _shown) return;
            _shown = Shape.None;
            _left = 0f;
        }

        private void Show(Shape s, float seconds)
        {
            _left = _shown == s ? Math.Max(_left, seconds) : seconds;
            _shown = s;
        }
    }
}
