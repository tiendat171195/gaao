using System;

namespace PawAI.Battle
{
    /// <summary>
    /// Khi nào hiện bảng ấn hướng dẫn giữa màn (G60, Dat: "guide gesture làm nét lại, đẹp hơn"). C# thuần, test được.
    ///  * Chiêu hệ / Tuyệt chiêu vừa sẵn sàng mà trận này chưa vẽ trúng ấn đó lần nào: hiện ấn <see cref="ShowSeconds"/> giây
    ///    (tối đa <see cref="MaxShows"/> lần mỗi ấn, Tuyệt chiêu được ưu tiên).
    ///  * Vừa vẽ gần giống: hiện lại ấn đó <see cref="RemindSeconds"/> giây.
    ///  * Vẽ trúng: ẩn ngay, ấn đó coi như đã thuộc trong trận.
    /// </summary>
    public sealed class RuneCoach
    {
        public const float ShowSeconds = 4.5f, RemindSeconds = 2.8f;
        public const int MaxShows = 3;

        private Shape _shown = Shape.None;
        private bool _shownUlt;
        private float _left;
        private bool _skillWas, _ultWas;
        private int _skillCasts, _ultCasts, _skillShows, _ultShows;
        private Shape _skill = Shape.None, _ult = Shape.None;

        /// <summary>Đang hiện ấn nào (None = không hiện). Gọi mỗi frame.</summary>
        public Shape Want(bool skillReady, bool ultReady, Shape skill, Shape ult, float dt, out bool isUlt)
        {
            _skill = skill;
            _ult = ult;
            if (ultReady && !_ultWas && _ultCasts == 0 && _ultShows < MaxShows && ult != Shape.None)
            {
                _ultShows++;
                Show(ult, true, ShowSeconds);
            }
            else if (skillReady && !_skillWas && _skillCasts == 0 && _skillShows < MaxShows && skill != Shape.None && !(_left > 0f && _shownUlt))
            {
                _skillShows++;
                Show(skill, false, ShowSeconds);
            }
            _skillWas = skillReady;
            _ultWas = ultReady;
            if (_left > 0f) _left -= dt;
            if (_left <= 0f) _shown = Shape.None;
            isUlt = _shownUlt;
            return _shown;
        }

        /// <summary>Vẽ gần giống ấn `s`: chỉ lại.</summary>
        public void Remind(Shape s)
        {
            if (s == Shape.None) return;
            Show(s, s == _ult && s != _skill, RemindSeconds);
        }

        /// <summary>Vẽ trúng ấn `s`.</summary>
        public void Cast(Shape s)
        {
            if (s == _ult && s != _skill) _ultCasts++;
            else _skillCasts++;
            if (s == _shown)
            {
                _shown = Shape.None;
                _left = 0f;
            }
        }

        private void Show(Shape s, bool ult, float seconds)
        {
            _left = _shown == s ? Math.Max(_left, seconds) : seconds;
            _shown = s;
            _shownUlt = ult;
        }
    }
}
