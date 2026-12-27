using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>
    /// Thao tác nhận được ở trận 1vs1 / Leo tháp (G69). Flick = vuốt (lướt né theo hướng vuốt), Rune = vẽ 1 trong 4 ấn (ra đòn),
    /// Tap = chạm và Drag = nét không rõ là gì: không ra đòn, chỉ để nhắc cách chơi.
    /// </summary>
    public enum DuelGesture { None = 0, Tap = 1, Flick = 2, Rune = 4, Drag = 5 }

    /// <summary>Ngưỡng nhận dạng gesture trận. Toạ độ màn hình chia cho chiều cao màn hình (0..1), nên máy nào cũng như nhau.</summary>
    public sealed class DuelGestureConfig
    {
        /// <summary>Chạm: nhấc tay trong bấy nhiêu giây, ngón đi chưa quá bấy nhiêu.</summary>
        public float TapSeconds = 0.25f;
        public float TapDistance = 0.035f;

        /// <summary>Vuốt = lướt né: nhấc tay trong bấy nhiêu giây, đi ít nhất bấy nhiêu, tốc độ ít nhất bấy nhiêu (chiều cao màn / giây), nét gần thẳng.
        /// Không kéo chạy nên nét thẳng chậm, ngắn vẫn nhận.</summary>
        public float FlickSeconds = 0.7f;
        public float FlickDistance = 0.045f;
        public float FlickSpeed = 0.12f;
        public float FlickStraight = 0.8f;

        /// <summary>Vẽ ấn: nét cong / gãy (thẳng dưới RuneStraight), khung ≥ RuneSize, vẽ xong trong RuneSeconds giây, giống mẫu ≥ RuneMinScore
        /// (ấn nhỏ và hơi méo cũng nhận). Ngoặt tổng cộng quá StartDrawDegrees thì coi là đang vẽ ấn.</summary>
        public float RuneStraight = 0.86f;
        public float RuneSize = 0.05f;
        public float RuneSeconds = 2.2f;
        public float RuneMinScore = 0.7f;

        /// <summary>Vẽ chưa đủ giống mà vẫn trên mức này (và có ngoặt rõ) thì chỉ lại ấn gần giống nhất.</summary>
        public float NearScore = 0.5f;

        /// <summary>Đã chọn 1 lá bùa: vẽ hình đó thì dễ tính hơn và được vẽ chậm hơn (đang lần theo nét sáng).</summary>
        public float PickedMinScore = 0.6f;
        public float PickedSeconds = 6f;
        public float StartDrawDegrees = 60f;

        /// <summary>Lấy mẫu điểm cách nhau ít nhất bấy nhiêu (đếm góc ngoặt không bị rung tay làm sai).</summary>
        public float SampleStep = 0.012f;
    }

    /// <summary>
    /// Gesture trận 1vs1 / Leo tháp (C# thuần, test được; G60, Dat: "phụ thuộc vào thao tác tay"). Từ G69 bé tự chạy + tự cào, tay chỉ còn
    /// <b>vuốt = né</b> và <b>vẽ hình của 1 trong các chiêu đang mang = ra đòn</b> (G96: tối đa 6 chiêu, cùng hình với Săn quái); vẽ càng giống càng mạnh. Chạm không ra gì.
    /// Đọc hình bằng <see cref="RuneReader"/> như Săn quái, chỉ so với chiêu đang mang.
    /// Hướng trên màn đổi ra hướng trên bãi theo camera (<see cref="SetView"/>).
    /// </summary>
    public sealed class DuelGestures
    {
        private readonly DuelGestureConfig _c;
        private readonly List<GPoint> _stroke = new List<GPoint>(64);
        private bool _down;
        private float _x0, _y0, _t0, _lx, _ly, _lt;
        private float _minX, _maxX, _minY, _maxY, _path;
        private float _bend;   // tổng góc ngoặt (độ, không dấu)
        private float _sx, _sy, _hx, _hy;
        private bool _hasHeading;
        private float _fx = 0f, _fy = 1f;   // hướng trên bãi ứng với "lên" trên màn

        public DuelGestures(DuelGestureConfig cfg = null)
        {
            _c = cfg ?? new DuelGestureConfig();
        }

        public DuelGestureConfig Config => _c;

        /// <summary>Ấn đang chọn (chạm / kéo lá bùa, None = vẽ tự do). Traced = đã lần theo trọn nét sáng: nhấc tay là ra ấn này.</summary>
        public Shape Picked { get; set; } = Shape.None;
        public bool Traced { get; set; }

        private float DrawSeconds => Picked != Shape.None ? _c.PickedSeconds : _c.RuneSeconds;

        /// <summary>Đang giữ tay.</summary>
        public bool Down => _down;

        /// <summary>Đang vẽ ấn.</summary>
        public bool Drawing => _down && _bend >= _c.StartDrawDegrees && _lt - _t0 <= DrawSeconds;

        /// <summary>Chỗ đặt tay + chỗ ngón đang ở (màn, để vẽ vệt sáng).</summary>
        public float StartX => _x0;
        public float StartY => _y0;
        public float X => _lx;
        public float Y => _ly;

        /// <summary>Kết quả lần nhấc tay gần nhất: hướng lướt trên bãi (Flick); ấn đã vẽ, điểm giống (Rune).</summary>
        public float FlickX { get; private set; }
        public float FlickY { get; private set; }
        public Shape LastRune { get; private set; }
        public float LastScore { get; private set; }

        /// <summary>Nét cong đủ to mà không đủ giống ấn nào: ấn gần giống nhất (để chỉ lại cách vẽ). None = không có.</summary>
        public Shape NearRune { get; private set; }

        /// <summary>Tâm + cỡ khung nét vừa vẽ (màn, chia chiều cao màn): ấn mẫu bừng sáng đúng chỗ đó.</summary>
        public float RuneCenterX => (_minX + _maxX) * 0.5f;
        public float RuneCenterY => (_minY + _maxY) * 0.5f;
        public float RuneSize => Math.Max(_maxX - _minX, _maxY - _minY);

        /// <summary>Các chiêu đang mang (G96, tối đa 6): hình nào ra thao tác nào.</summary>
        private readonly List<(Shape Shape, DuelAction Action)> _moves = new List<(Shape, DuelAction)>();
        private int _known;

        /// <summary>Các hình vẽ được lúc này.</summary>
        public int Known => _known;

        public Shape ShapeOf(DuelAction a)
        {
            foreach ((Shape s, DuelAction act) in _moves)
                if (act == a) return s;
            return Shape.None;
        }

        /// <summary>Nạp bộ hình của bé trong trận: chỉ những chiêu mang theo và đã mở (hình khác không bị nhận nhầm).</summary>
        public void SetMoves(DuelFighter f)
        {
            _moves.Clear();
            _known = 0;
            if (f.HasPounce) Add(DuelAction.Pounce);
            if (f.SkillDef != null) Add(DuelAction.Skill);
            if (f.DefenseDef != null) Add(DuelAction.Defend);
            foreach (DuelMove m in f.Extras) Add(DuelMoves.ActionOf(m.Info.Id));
            if (f.UltimateDef != null) Add(DuelAction.Ultimate);
        }

        public void SetMoves(int moves)
        {
            _moves.Clear();
            _known = 0;
            foreach (SkillInfo k in SkillBook.All)
                if (SkillBook.Has(moves, k.Id)) Add(DuelMoves.ActionOf(k.Id));
        }

        private void Add(DuelAction a)
        {
            Shape s = SkillBook.Get(DuelMoves.SkillOf(a)).Shape;
            _moves.Add((s, a));
            _known |= HuntGlyph.Bit(s);
        }

        /// <summary>Ấn này ra thao tác nào.</summary>
        public DuelAction ActionOf(Shape s)
        {
            foreach ((Shape k, DuelAction act) in _moves)
                if (k == s) return act;
            return DuelAction.None;
        }

        /// <summary>Hướng "lên" trên màn ứng với hướng nào trên bãi (camera xoay theo trận).</summary>
        public void SetView(float upX, float upY)
        {
            float m = (float)Math.Sqrt(upX * upX + upY * upY);
            if (m < 1e-5f) return;
            _fx = upX / m;
            _fy = upY / m;
        }

        /// <summary>Đổi 1 vector trên màn (x sang phải, y lên trên) ra hướng trên bãi.</summary>
        public void ToWorld(float sx, float sy, out float wx, out float wy)
        {
            float rx = _fy, ry = -_fx;   // "phải" trên bãi
            wx = rx * sx + _fx * sy;
            wy = ry * sx + _fy * sy;
        }

        public void Begin(float x, float y, float t)
        {
            _down = true;
            _x0 = _lx = _sx = _minX = _maxX = x;
            _y0 = _ly = _sy = _minY = _maxY = y;
            _t0 = _lt = t;
            _bend = _path = 0f;
            _hasHeading = false;
            _stroke.Clear();
            _stroke.Add(new GPoint(x, y));
        }

        public void Move(float x, float y, float t)
        {
            if (!_down) return;
            _path += (float)Math.Sqrt((x - _lx) * (x - _lx) + (y - _ly) * (y - _ly));
            _lx = x;
            _ly = y;
            _lt = t;
            _minX = Math.Min(_minX, x);
            _maxX = Math.Max(_maxX, x);
            _minY = Math.Min(_minY, y);
            _maxY = Math.Max(_maxY, y);
            float dx = x - _sx, dy = y - _sy, d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d >= _c.SampleStep)
            {
                float hx = dx / d, hy = dy / d;
                if (_hasHeading)
                {
                    float cross = _hx * hy - _hy * hx, dot = _hx * hx + _hy * hy;
                    _bend += Math.Abs((float)(Math.Atan2(cross, dot) * 180.0 / Math.PI));
                }
                _hx = hx;
                _hy = hy;
                _hasHeading = true;
                _sx = x;
                _sy = y;
                if (_stroke.Count < 256) _stroke.Add(new GPoint(x, y));
            }
        }

        /// <summary>Nhấc tay: trả gesture nhận được.</summary>
        public DuelGesture End(float x, float y, float t)
        {
            if (!_down) return DuelGesture.None;
            Move(x, y, t);
            _down = false;
            LastRune = Shape.None;
            LastScore = 0f;
            NearRune = Shape.None;
            float dt = t - _t0;
            float dx = x - _x0, dy = y - _y0, dist = (float)Math.Sqrt(dx * dx + dy * dy);
            float size = Math.Max(_maxX - _minX, _maxY - _minY);
            float straight = _path > 1e-5f ? dist / _path : 1f;
            if (dt <= _c.TapSeconds && Math.Max(dist, size) <= _c.TapDistance) return DuelGesture.Tap;   // không ra đòn (ActionOf)
            bool curved = size >= _c.RuneSize && straight < _c.RuneStraight && _stroke.Count >= 4;
            Shape read = curved ? RuneReader.Read(_stroke, _c.RuneSize, _known, 0) : Shape.None;
            if (Picked != Shape.None && _stroke.Count >= 4)
            {
                float sure = Score(Picked);
                bool other = !Traced && read != Shape.None && read != Picked && Score(read) > sure;   // rõ ràng vẽ hình khác
                if (Traced || !other && dt <= DrawSeconds && curved && sure >= _c.PickedMinScore)
                {
                    LastRune = Picked;
                    LastScore = Math.Max(sure, _c.RuneMinScore);
                    return DuelGesture.Rune;
                }
            }
            if (dt <= _c.RuneSeconds && curved)
            {
                if (read != Shape.None)
                {
                    LastRune = read;
                    LastScore = Math.Max(Score(read), _c.RuneMinScore);
                    return DuelGesture.Rune;
                }
                Shape near = RuneReader.Best(_stroke, _known, out float off);
                if (near != Shape.None && ScoreOf(off) >= _c.NearScore && _bend >= _c.StartDrawDegrees) NearRune = near;
            }
            if (dt <= _c.FlickSeconds && dist >= _c.FlickDistance && dist / Math.Max(0.016f, dt) >= _c.FlickSpeed && straight >= _c.FlickStraight)
            {
                ToWorld(dx / dist, dy / dist, out float wx, out float wy);
                FlickX = wx;
                FlickY = wy;
                return DuelGesture.Flick;
            }
            return DuelGesture.Drag;
        }

        /// <summary>Nét vừa vẽ giống hình `s` cỡ nào: 1 = khít, 0,7 = vừa đủ nhận (cùng thang với hạng nét vẽ của HandPlay).</summary>
        private float Score(Shape s)
        {
            RuneReader.Best(_stroke, HuntGlyph.Bit(s), out float off);
            return ScoreOf(off);
        }

        private float ScoreOf(float off) => Math.Max(0f, 1f - off * (1f - _c.RuneMinScore) / RuneReader.Loose);

        /// <summary>Hủy (ngón thứ 2, mất tiêu điểm...): không ra đòn.</summary>
        public void Cancel() => _down = false;

        /// <summary>Gesture ra thao tác nào trong trận (Rune: theo ấn vừa vẽ).</summary>
        public DuelAction ActionOf(DuelGesture g) =>
            g == DuelGesture.Flick ? DuelAction.Dodge : g == DuelGesture.Rune ? ActionOf(LastRune) : DuelAction.None;
    }
}
