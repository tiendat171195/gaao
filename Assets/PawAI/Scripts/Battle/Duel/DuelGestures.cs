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
    /// <b>vuốt = né</b> và <b>vẽ 1 trong 4 ấn = ra đòn</b> (Vồ, chiêu hệ, khiên hệ, Tuyệt chiêu); vẽ càng giống càng mạnh. Chạm không ra gì.
    /// Săn quái có cách đọc nét riêng (<see cref="HuntStroke"/>, <see cref="HuntGlyph"/>).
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
        private Shape _skillRune = Shape.V, _ultRune = Shape.Z, _pounceRune = Shape.None, _guardRune = Shape.None;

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

        /// <summary>Kết quả lần nhấc tay gần nhất: hướng lướt trên bãi (Flick); ấn đã vẽ, ô (0 chiêu hệ, 3 Tuyệt chiêu), điểm giống (Rune).</summary>
        public float FlickX { get; private set; }
        public float FlickY { get; private set; }
        public Shape LastRune { get; private set; }
        public int LastSlot { get; private set; } = -1;
        public float LastScore { get; private set; }

        /// <summary>Nét cong đủ to mà không đủ giống ấn nào: ấn gần giống nhất (để chỉ lại cách vẽ). None = không có.</summary>
        public Shape NearRune { get; private set; }

        /// <summary>Tâm + cỡ khung nét vừa vẽ (màn, chia chiều cao màn): ấn mẫu bừng sáng đúng chỗ đó.</summary>
        public float RuneCenterX => (_minX + _maxX) * 0.5f;
        public float RuneCenterY => (_minY + _maxY) * 0.5f;
        public float RuneSize => Math.Max(_maxX - _minX, _maxY - _minY);

        /// <summary>2 ấn bé này vẽ được: chiêu hệ + Tuyệt chiêu (theo hệ, <see cref="SkillGestures.Drawn"/>).</summary>
        public Shape SkillRune => _skillRune;
        public Shape UltimateRune => _ultRune;

        /// <summary>Ấn Vồ + ấn khiên hệ.</summary>
        public Shape PounceRune => _pounceRune;
        public Shape GuardRune => _guardRune;

        public void SetRunes(Shape skill, Shape ultimate)
        {
            _skillRune = skill;
            _ultRune = ultimate;
        }

        public void SetRunes(BattleElement e)
        {
            SetRunes(SkillGestures.Drawn(e, 0), SkillGestures.UltimateRune(e));
            _pounceRune = SkillGestures.PounceRune(e);
            _guardRune = SkillGestures.GuardRune(e);
        }

        /// <summary>Chiêu nào chưa mở thì ấn đó bỏ khỏi bảng so (vẽ hơi giống cũng không nhận nhầm sang nó).</summary>
        public void Lock(bool skill, bool guard, bool ultimate)
        {
            if (skill) _skillRune = Shape.None;
            if (guard) _guardRune = Shape.None;
            if (ultimate) _ultRune = Shape.None;
        }

        /// <summary>Ấn này ra thao tác nào.</summary>
        public DuelAction ActionOf(Shape s)
        {
            if (s == Shape.None) return DuelAction.None;
            if (s == _skillRune) return DuelAction.Skill;
            if (s == _pounceRune) return DuelAction.Pounce;
            if (s == _guardRune) return DuelAction.Defend;
            return s == _ultRune ? DuelAction.Ultimate : DuelAction.None;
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
            LastSlot = -1;
            LastScore = 0f;
            NearRune = Shape.None;
            float dt = t - _t0;
            float dx = x - _x0, dy = y - _y0, dist = (float)Math.Sqrt(dx * dx + dy * dy);
            float size = Math.Max(_maxX - _minX, _maxY - _minY);
            float straight = _path > 1e-5f ? dist / _path : 1f;
            if (dt <= _c.TapSeconds && Math.Max(dist, size) <= _c.TapDistance) return DuelGesture.Tap;   // không ra đòn (ActionOf)
            if (Picked != Shape.None && _stroke.Count >= 4)
            {
                GestureMatcher.Best(_stroke, new[] { Picked }, out float sure);
                bool other = !Traced && GestureMatcher.Best(_stroke, Candidates(), out float rival) != Picked && rival >= _c.RuneMinScore;   // rõ ràng vẽ hình khác
                if (Traced || !other && dt <= DrawSeconds && size >= _c.RuneSize && straight < _c.RuneStraight && sure >= _c.PickedMinScore)
                {
                    LastRune = Picked;
                    LastScore = Math.Max(sure, _c.RuneMinScore);
                    LastSlot = Picked == _ultRune && Picked != _skillRune ? 3 : 0;
                    return DuelGesture.Rune;
                }
            }
            if (dt <= _c.RuneSeconds && size >= _c.RuneSize && straight < _c.RuneStraight && _stroke.Count >= 4)
            {
                Shape best = GestureMatcher.Best(_stroke, Candidates(), out float score);
                if (best != Shape.None && score >= _c.RuneMinScore)
                {
                    LastRune = best;
                    LastScore = score;
                    LastSlot = best == _ultRune && best != _skillRune ? 3 : 0;
                    return DuelGesture.Rune;
                }
                if (best != Shape.None && score >= _c.NearScore && _bend >= _c.StartDrawDegrees) NearRune = best;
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

        /// <summary>Hủy (ngón thứ 2, mất tiêu điểm...): không ra đòn.</summary>
        public void Cancel() => _down = false;

        /// <summary>Gesture ra thao tác nào trong trận (Rune: theo ấn vừa vẽ).</summary>
        public DuelAction ActionOf(DuelGesture g) =>
            g == DuelGesture.Flick ? DuelAction.Dodge : g == DuelGesture.Rune ? ActionOf(LastRune) : DuelAction.None;

        private IEnumerable<Shape> Candidates()
        {
            if (_skillRune != Shape.None) yield return _skillRune;
            if (_ultRune != Shape.None && _ultRune != _skillRune) yield return _ultRune;
            if (_pounceRune != Shape.None) yield return _pounceRune;
            if (_guardRune != Shape.None) yield return _guardRune;
        }
    }
}
