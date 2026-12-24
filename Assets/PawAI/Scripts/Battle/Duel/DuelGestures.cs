using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>
    /// Thao tác nhận được (G60). Tap = chạm (Vồ, hoặc đỡ đòn nếu đúng lúc lóe vàng), Flick = vuốt nhanh (lướt né theo hướng vuốt),
    /// Hold = giữ yên tại chỗ (khiên hệ), Rune = vẽ ấn chiêu (chiêu hệ / Tuyệt chiêu), Drag = chỉ kéo chạy.
    /// </summary>
    public enum DuelGesture { None = 0, Tap = 1, Flick = 2, Hold = 3, Rune = 4, Drag = 5 }

    /// <summary>Ngưỡng nhận dạng gesture trận. Toạ độ màn hình chia cho chiều cao màn hình (0..1), nên máy nào cũng như nhau.</summary>
    public sealed class DuelGestureConfig
    {
        /// <summary>Chạm: nhấc tay trong bấy nhiêu giây, ngón đi chưa quá bấy nhiêu.</summary>
        public float TapSeconds = 0.25f;
        public float TapDistance = 0.035f;

        /// <summary>Giữ yên (ngón đi chưa quá HoldDistance) đủ HoldSeconds giây = bật khiên hệ, ngay lúc đang giữ.</summary>
        public float HoldSeconds = 0.42f;
        public float HoldDistance = 0.04f;

        /// <summary>Vuốt nhanh = lướt né: nhấc tay trong bấy nhiêu giây, đi ít nhất bấy nhiêu, tốc độ ít nhất bấy nhiêu (chiều cao màn / giây), nét gần thẳng.</summary>
        public float FlickSeconds = 0.3f;
        public float FlickDistance = 0.07f;
        public float FlickSpeed = 0.5f;
        public float FlickStraight = 0.8f;

        /// <summary>Kéo: lệch khỏi chỗ đặt tay dưới DeadZone = đứng yên; tới FullAt = chạy hết tốc.</summary>
        public float DeadZone = 0.025f;
        public float FullAt = 0.11f;

        /// <summary>Vẽ ấn: nét cong / gãy (thẳng dưới RuneStraight), khung ≥ RuneSize, vẽ xong trong RuneSeconds giây, giống mẫu ≥ RuneMinScore.
        /// Ngoặt tổng cộng quá StartDrawDegrees trong RuneSeconds giây đầu thì bé đứng lại (đang vẽ, không chạy).</summary>
        public float RuneStraight = 0.86f;
        public float RuneSize = 0.06f;
        public float RuneSeconds = 1.6f;
        public float RuneMinScore = 0.74f;

        /// <summary>Vẽ chưa đủ giống mà vẫn trên mức này (và có ngoặt rõ) thì chỉ lại ấn gần giống nhất.</summary>
        public float NearScore = 0.55f;
        public float StartDrawDegrees = 140f;

        /// <summary>Lấy mẫu điểm cách nhau ít nhất bấy nhiêu (đếm góc ngoặt không bị rung tay làm sai).</summary>
        public float SampleStep = 0.012f;

        /// <summary>
        /// Trận 1vs1 / Leo tháp (G69): chỉ còn vuốt và vẽ. Không kéo chạy nên mọi nét thẳng đều là vuốt né (chậm hơn, ngắn hơn vẫn nhận);
        /// không chạm / giữ yên nên ấn nhỏ và hơi méo cũng nhận.
        /// </summary>
        public static DuelGestureConfig Duel() => new DuelGestureConfig
        {
            FlickSeconds = 0.7f, FlickDistance = 0.045f, FlickSpeed = 0.12f, FlickStraight = 0.8f,
            RuneSize = 0.05f, RuneSeconds = 2.2f, RuneMinScore = 0.7f, StartDrawDegrees = 60f, NearScore = 0.5f,
        };
    }

    /// <summary>
    /// Gesture trận (C# thuần, test được), dùng chung Săn quái / 1vs1 / Leo tháp (G60, Dat: "phụ thuộc vào thao tác tay").
    /// <b>1vs1 / Leo tháp (G69, <see cref="ForDuel"/>)</b>: bé tự chạy + tự cào, tay chỉ còn <b>vuốt = né</b> và <b>vẽ 1 trong 4 ấn = ra đòn</b>
    /// (Vồ, chiêu hệ, khiên hệ, Tuyệt chiêu); chạm và giữ yên không ra gì. Phần dưới đây là của Săn quái:
    /// Không có nút chiêu: 1 ngón tay làm hết.
    ///  * <b>Giữ + kéo</b> = bé chạy theo hướng kéo; <b>thả</b> = đứng yên, bé tự áp sát + cào (Dat: "Giữ tự cào").
    ///  * <b>Chạm nhanh</b> = <b>Vồ</b>; chạm đúng lúc vùng đỏ của đối thủ lóe vàng = <b>đỡ đòn</b>.
    ///  * <b>Vuốt nhanh</b> 1 hướng = <b>lướt né</b> theo hướng đó (lướt sát giờ đòn trúng = né chuẩn).
    ///  * <b>Giữ yên</b> 1 chút = <b>khiên hệ</b>.
    ///  * <b>Vẽ ấn</b> của hệ = <b>chiêu hệ</b>; vẽ ấn Tuyệt chiêu = <b>Tuyệt chiêu</b> (cần đầy Nộ). Vẽ càng giống càng mạnh.
    /// Hướng trên màn đổi ra hướng trên bãi theo camera (<see cref="SetView"/>).
    /// </summary>
    public sealed class DuelGestures
    {
        private readonly DuelGestureConfig _c;
        private readonly List<GPoint> _stroke = new List<GPoint>(64);
        private bool _down, _held;
        private float _x0, _y0, _t0, _lx, _ly, _lt;
        private float _minX, _maxX, _minY, _maxY, _path;
        private float _bend;   // tổng góc ngoặt (độ, không dấu)
        private float _sx, _sy, _hx, _hy;
        private bool _hasHeading;
        private float _fx = 0f, _fy = 1f;   // hướng trên bãi ứng với "lên" trên màn
        private Shape _skillRune = Shape.V, _ultRune = Shape.Z, _pounceRune = Shape.None, _guardRune = Shape.None;
        private readonly bool _duel;

        public DuelGestures(DuelGestureConfig cfg = null) : this(cfg, false) { }

        private DuelGestures(DuelGestureConfig cfg, bool duel)
        {
            _duel = duel;
            _c = cfg ?? (duel ? DuelGestureConfig.Duel() : new DuelGestureConfig());
        }

        /// <summary>Bộ gesture của trận 1vs1 / Leo tháp (G69): chỉ vuốt né + vẽ 4 ấn.</summary>
        public static DuelGestures ForDuel(DuelGestureConfig cfg = null) => new DuelGestures(cfg, true);

        public DuelGestureConfig Config => _c;

        /// <summary>Đang giữ tay.</summary>
        public bool Down => _down;

        /// <summary>Đang vẽ ấn (bé đứng lại chờ).</summary>
        public bool Drawing => _down && !_held && _bend >= _c.StartDrawDegrees && _lt - _t0 <= _c.RuneSeconds;

        /// <summary>Tiến độ giữ yên tới khiên (0..1; 0 = không giữ yên).</summary>
        public float Hold01 => _duel || !_down || _held || Spread() > _c.HoldDistance ? 0f : Math.Min(1f, (_lt - _t0) / _c.HoldSeconds);

        /// <summary>Hướng chạy trên bãi (-1..1) theo ngón đang kéo; (0, 0) = đứng yên.</summary>
        public float MoveX { get; private set; }
        public float MoveY { get; private set; }

        /// <summary>Chỗ đặt tay + chỗ ngón đang ở (màn, để vẽ cần điều khiển + vệt sáng).</summary>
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

        /// <summary>1vs1 / Leo tháp: ấn Vồ + ấn khiên hệ (None ở Săn quái: chạm / giữ yên).</summary>
        public Shape PounceRune => _pounceRune;
        public Shape GuardRune => _guardRune;

        public void SetRunes(Shape skill, Shape ultimate)
        {
            _skillRune = skill;
            _ultRune = ultimate;
        }

        public void SetRunes(BattleElement e)
        {
            SetRunes(SkillGestures.Drawn(e, 0), _duel ? SkillGestures.UltimateRune(e) : SkillGestures.Drawn(e, 3));
            _pounceRune = _duel ? SkillGestures.PounceRune(e) : Shape.None;
            _guardRune = _duel ? SkillGestures.GuardRune(e) : Shape.None;
        }

        /// <summary>1vs1 / Leo tháp: chiêu nào chưa mở thì ấn đó bỏ khỏi bảng so (vẽ hơi giống cũng không nhận nhầm sang nó).</summary>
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
            _held = false;
            _x0 = _lx = _sx = _minX = _maxX = x;
            _y0 = _ly = _sy = _minY = _maxY = y;
            _t0 = _lt = t;
            _bend = _path = 0f;
            _hasHeading = false;
            _stroke.Clear();
            _stroke.Add(new GPoint(x, y));
            MoveX = MoveY = 0f;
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
            UpdateStick();
        }

        /// <summary>Gọi mỗi frame lúc đang giữ tay: giữ yên đủ lâu thì trả <see cref="DuelGesture.Hold"/> đúng 1 lần (bật khiên ngay, chưa cần nhấc tay).</summary>
        public DuelGesture Poll(float t)
        {
            if (_duel || !_down || _held) return DuelGesture.None;
            _lt = Math.Max(_lt, t);
            if (Spread() > _c.HoldDistance || _lt - _t0 < _c.HoldSeconds) return DuelGesture.None;
            _held = true;
            MoveX = MoveY = 0f;
            return DuelGesture.Hold;
        }

        /// <summary>Nhấc tay: trả gesture nhận được (Hold đã báo lúc giữ thì nhấc tay không ra gì nữa).</summary>
        public DuelGesture End(float x, float y, float t)
        {
            if (!_down) return DuelGesture.None;
            Move(x, y, t);
            _down = false;
            MoveX = MoveY = 0f;
            LastRune = Shape.None;
            LastSlot = -1;
            LastScore = 0f;
            NearRune = Shape.None;
            if (_held) return DuelGesture.None;
            float dt = t - _t0;
            float dx = x - _x0, dy = y - _y0, dist = (float)Math.Sqrt(dx * dx + dy * dy);
            float size = Math.Max(_maxX - _minX, _maxY - _minY);
            float straight = _path > 1e-5f ? dist / _path : 1f;
            if (dt <= _c.TapSeconds && Math.Max(dist, size) <= _c.TapDistance) return DuelGesture.Tap;   // 1vs1: không ra đòn (ActionOf)
            if (!_duel && dt >= _c.HoldSeconds && size <= _c.HoldDistance) return DuelGesture.Hold;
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

        /// <summary>Bản cũ (hướng tới đối thủ không còn dùng: lướt né theo đúng hướng vuốt).</summary>
        public DuelGesture End(float x, float y, float t, float towardX, float towardY) => End(x, y, t);

        /// <summary>Hủy (ngón thứ 2, mất tiêu điểm...): bé đứng yên, không ra đòn.</summary>
        public void Cancel()
        {
            _down = false;
            MoveX = MoveY = 0f;
        }

        /// <summary>Gesture ra thao tác nào trong trận (Rune: theo ô của ấn vừa vẽ).</summary>
        public DuelAction ActionOf(DuelGesture g)
        {
            switch (g)
            {
                case DuelGesture.Tap: return _duel ? DuelAction.None : DuelAction.Pounce;
                case DuelGesture.Flick: return DuelAction.Dodge;
                case DuelGesture.Hold: return _duel ? DuelAction.None : DuelAction.Defend;
                case DuelGesture.Rune when _duel: return ActionOf(LastRune);
                case DuelGesture.Rune: return LastSlot == 3 ? DuelAction.Ultimate : DuelAction.Skill;
                default: return DuelAction.None;
            }
        }

        private IEnumerable<Shape> Candidates()
        {
            if (_skillRune != Shape.None) yield return _skillRune;
            if (_ultRune != Shape.None && _ultRune != _skillRune) yield return _ultRune;
            if (_pounceRune != Shape.None) yield return _pounceRune;
            if (_guardRune != Shape.None) yield return _guardRune;
        }

        private float Spread() =>
            Math.Max(Math.Max(_maxX - _minX, _maxY - _minY), (float)Math.Sqrt((_lx - _x0) * (_lx - _x0) + (_ly - _y0) * (_ly - _y0)));

        private void UpdateStick()
        {
            if (_duel || Drawing || _held)   // 1vs1: bé tự chạy; đang vẽ ấn / đang giữ khiên: bé đứng lại
            {
                MoveX = MoveY = 0f;
                return;
            }
            float dx = _lx - _x0, dy = _ly - _y0, d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d < _c.DeadZone)
            {
                MoveX = MoveY = 0f;
                return;
            }
            float k = Math.Min(1f, (d - _c.DeadZone) / Math.Max(1e-4f, _c.FullAt - _c.DeadZone));
            k = 0.35f + 0.65f * k;   // vừa qua vùng chết đã đi (không lết)
            ToWorld(dx / d * k, dy / d * k, out float wx, out float wy);
            MoveX = wx;
            MoveY = wy;
        }
    }
}
