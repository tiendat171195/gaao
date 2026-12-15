using System;

namespace PawAI.Battle
{
    /// <summary>Thao tác nhận được khi nhấc ngón tay (Drag = chỉ kéo chạy, không ra đòn).</summary>
    public enum DuelGesture { None = 0, Tap = 1, FlickForward = 2, FlickBack = 3, Circle = 4, Drag = 5 }

    /// <summary>Ngưỡng nhận dạng gesture 1vs1. Toạ độ màn hình chia cho chiều cao màn hình (0..1), nên máy nào cũng như nhau.</summary>
    public sealed class DuelGestureConfig
    {
        /// <summary>Chạm: nhấc tay trong bấy nhiêu giây, ngón đi chưa quá bấy nhiêu.</summary>
        public float TapSeconds = 0.25f;
        public float TapDistance = 0.035f;

        /// <summary>Vuốt nhanh: nhấc tay trong bấy nhiêu giây, đi ít nhất bấy nhiêu, tốc độ trung bình ít nhất bấy nhiêu (chiều cao màn / giây).</summary>
        public float FlickSeconds = 0.32f;
        public float FlickDistance = 0.08f;
        public float FlickSpeed = 0.55f;

        /// <summary>Kéo: lệch khỏi chỗ đặt tay dưới DeadZone = đứng yên; tới FullAt = chạy hết tốc.</summary>
        public float DeadZone = 0.025f;
        public float FullAt = 0.11f;

        /// <summary>Vẽ vòng: tổng góc quay ≥ CircleDegrees, khung vòng ≥ CircleSize. Quay quá StartDrawDegrees thì bé đứng lại (đang vẽ, không chạy).</summary>
        public float CircleDegrees = 290f;
        public float CircleSize = 0.08f;
        public float StartDrawDegrees = 160f;
        public float CircleSeconds = 1.6f;

        /// <summary>Lấy mẫu điểm cách nhau ít nhất bấy nhiêu (đếm góc quay không bị rung tay làm sai).</summary>
        public float SampleStep = 0.012f;
    }

    /// <summary>
    /// Gesture trận 1vs1 (C# thuần, test được). Không có nút: 1 ngón tay làm hết.
    ///  * <b>Giữ + kéo</b> = bé chạy theo hướng kéo (cần điều khiển ảo ở chỗ đặt tay); <b>thả</b> = đứng yên, bé tự áp sát + cào.
    ///  * <b>Chạm nhanh</b> = <b>Vồ</b> (đòn mạnh của loài).
    ///  * <b>Vuốt nhanh về phía đối thủ</b> = <b>chiêu hệ</b>; <b>vuốt nhanh lùi về</b> = <b>khiên hệ</b>.
    ///  * <b>Vẽ 1 vòng</b> = <b>Tuyệt chiêu</b> (cần đầy Nộ).
    /// Hướng trên màn được đổi ra hướng trên bãi theo camera (<see cref="SetView"/>): camera nghiêng 45°, kéo lên = đi về phía trước màn.
    /// </summary>
    public sealed class DuelGestures
    {
        private readonly DuelGestureConfig _c;
        private bool _down;
        private float _x0, _y0, _t0, _lx, _ly, _lt;
        private float _minX, _maxX, _minY, _maxY;
        private float _turn;   // tổng góc quay có dấu (độ)
        private float _absTurn;
        private float _sx, _sy, _hx, _hy;   // điểm mẫu trước + hướng đoạn trước
        private bool _hasHeading;
        private float _fx = 0f, _fy = 1f;   // hướng trên bãi ứng với "lên" trên màn

        public DuelGestures(DuelGestureConfig cfg = null)
        {
            _c = cfg ?? new DuelGestureConfig();
        }

        public DuelGestureConfig Config => _c;

        /// <summary>Đang giữ tay.</summary>
        public bool Down => _down;

        /// <summary>Đang vẽ vòng (bé đứng lại chờ).</summary>
        public bool Drawing => _down && _absTurn >= _c.StartDrawDegrees;

        /// <summary>Hướng chạy trên bãi (-1..1) theo ngón đang kéo; (0, 0) = đứng yên.</summary>
        public float MoveX { get; private set; }
        public float MoveY { get; private set; }

        /// <summary>Chỗ đặt tay + chỗ ngón đang ở (màn, để vẽ cần điều khiển + vệt sáng).</summary>
        public float StartX => _x0;
        public float StartY => _y0;
        public float X => _lx;
        public float Y => _ly;

        /// <summary>Tổng góc đã quay khi vẽ vòng (0..1 = tiến độ tới 1 vòng đủ).</summary>
        public float Circle01 => Math.Min(1f, _absTurn / _c.CircleDegrees);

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
            _turn = _absTurn = 0f;
            _hasHeading = false;
            MoveX = MoveY = 0f;
        }

        public void Move(float x, float y, float t)
        {
            if (!_down) return;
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
                    float a = (float)(Math.Atan2(cross, dot) * 180.0 / Math.PI);
                    _turn += a;
                    _absTurn = Math.Abs(_turn);
                }
                _hx = hx;
                _hy = hy;
                _hasHeading = true;
                _sx = x;
                _sy = y;
            }
            UpdateStick();
        }

        /// <summary>
        /// Nhấc tay: trả gesture nhận được. `towardX / towardY` = hướng từ bé tới đối thủ trên bãi (vuốt tới / lùi so theo hướng này).
        /// </summary>
        public DuelGesture End(float x, float y, float t, float towardX, float towardY)
        {
            if (!_down) return DuelGesture.None;
            Move(x, y, t);
            _down = false;
            MoveX = MoveY = 0f;
            float dt = t - _t0;
            float dx = x - _x0, dy = y - _y0, dist = (float)Math.Sqrt(dx * dx + dy * dy);
            float size = Math.Max(_maxX - _minX, _maxY - _minY);
            if (_absTurn >= _c.CircleDegrees && size >= _c.CircleSize && dt <= _c.CircleSeconds) return DuelGesture.Circle;
            if (dt <= _c.TapSeconds && Math.Max(dist, size) <= _c.TapDistance) return DuelGesture.Tap;
            if (dt <= _c.FlickSeconds && dist >= _c.FlickDistance && dist / Math.Max(0.016f, dt) >= _c.FlickSpeed && _absTurn < _c.StartDrawDegrees)
            {
                ToWorld(dx, dy, out float wx, out float wy);
                return wx * towardX + wy * towardY >= 0f ? DuelGesture.FlickForward : DuelGesture.FlickBack;
            }
            return DuelGesture.Drag;
        }

        /// <summary>Hủy (ngón thứ 2, mất tiêu điểm...): bé đứng yên, không ra đòn.</summary>
        public void Cancel()
        {
            _down = false;
            MoveX = MoveY = 0f;
        }

        /// <summary>Gesture ra thao tác nào trong trận.</summary>
        public static DuelAction ActionOf(DuelGesture g)
        {
            switch (g)
            {
                case DuelGesture.Tap: return DuelAction.Pounce;
                case DuelGesture.FlickForward: return DuelAction.Skill;
                case DuelGesture.FlickBack: return DuelAction.Defend;
                case DuelGesture.Circle: return DuelAction.Ultimate;
                default: return DuelAction.None;
            }
        }

        private void UpdateStick()
        {
            if (Drawing)   // đang vẽ vòng: bé đứng lại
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
