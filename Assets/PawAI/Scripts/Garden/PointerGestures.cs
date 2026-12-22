using System.Numerics;

namespace PawAI.Garden
{
    /// <summary>Ngón tay chạm xuống trúng cái gì.</summary>
    /// <summary>Chạm trúng cái gì trong vườn. Handle (Phase 12) = đồ vật chạm được bất kỳ (sổ tay của bé, hộp quà...).</summary>
    public enum PointerTarget { Ground = 0, Pet = 1, FoodSource = 2, Egg = 3, Memorial = 4, Dummy = 5, Shop = 6, Mailbox = 7, Arena = 8, Adventure = 9, Treasure = 10, Toy = 11, Decor = 12, Farm = 13, Handle = 14 }

    public enum GestureKind { Tap, DragStart, DragMove, DragEnd }

    /// <summary>1 cử chỉ đã nhận diện. Position / StartPosition tính bằng pixel màn hình.</summary>
    public readonly struct GestureEvent
    {
        public readonly GestureKind Kind;
        public readonly PointerTarget Target;
        public readonly Vector2 Position;
        public readonly Vector2 StartPosition;

        public GestureEvent(GestureKind kind, PointerTarget target, Vector2 position, Vector2 startPosition)
        {
            Kind = kind;
            Target = target;
            Position = position;
            StartPosition = startPosition;
        }
    }

    /// <summary>
    /// Phân biệt "chạm" và "kéo" từ dữ liệu con trỏ thô (pixel + thời gian). Không phụ thuộc Unity.
    /// Luật: chạm = nhả nhanh (≤ TapMaxSeconds) và gần như không dịch; dịch quá ngưỡng = kéo.
    /// Mục tiêu (đất / thú / đồ ăn) chốt lúc chạm xuống, kéo đi đâu cũng không đổi.
    /// </summary>
    public sealed class PointerGestureClassifier
    {
        private readonly float _tapMaxSeconds;
        private readonly float _dragThresholdPx;
        private bool _down;
        private bool _dragging;
        private Vector2 _start;
        private double _startTime;
        private PointerTarget _target;

        public PointerGestureClassifier(float tapMaxSeconds, float dragThresholdPx)
        {
            _tapMaxSeconds = tapMaxSeconds;
            _dragThresholdPx = dragThresholdPx;
        }

        public bool IsDown => _down;
        public bool IsDragging => _dragging;
        public PointerTarget Target => _target;

        public void Down(Vector2 position, double time, PointerTarget target)
        {
            _down = true;
            _dragging = false;
            _start = position;
            _startTime = time;
            _target = target;
        }

        /// <summary>Ngón tay di chuyển: trả DragStart (lần đầu vượt ngưỡng) rồi DragMove; chưa vượt ngưỡng thì null.</summary>
        public GestureEvent? Move(Vector2 position, double time)
        {
            if (!_down) return null;
            if (!_dragging)
            {
                if (Vector2.Distance(position, _start) < _dragThresholdPx) return null;
                _dragging = true;
                return new GestureEvent(GestureKind.DragStart, _target, position, _start);
            }
            return new GestureEvent(GestureKind.DragMove, _target, position, _start);
        }

        /// <summary>Nhấc tay: trả DragEnd nếu đang kéo, Tap nếu nhanh + không dịch, ngược lại null (giữ lâu).</summary>
        public GestureEvent? Up(Vector2 position, double time)
        {
            if (!_down) return null;
            _down = false;
            if (_dragging)
            {
                _dragging = false;
                return new GestureEvent(GestureKind.DragEnd, _target, position, _start);
            }
            bool quick = time - _startTime <= _tapMaxSeconds;
            bool still = Vector2.Distance(position, _start) < _dragThresholdPx;
            if (quick && still) return new GestureEvent(GestureKind.Tap, _target, position, _start);
            return null;
        }

        public void Cancel()
        {
            _down = false;
            _dragging = false;
        }
    }

    /// <summary>
    /// Nhận "chạm 2 lần" (C# thuần, Dat 12/12: chạm 2 lần vào 1 chỗ = gọi bé tới đó). Lần chạm thứ 2 phải tới trong WindowSeconds
    /// và gần chỗ chạm đầu (RadiusPx). Chạm 1 lần rồi để quá thời gian = chạm đơn (Expired báo 1 lần để nhắc cách gọi bé).
    /// </summary>
    public sealed class DoubleTapDetector
    {
        public readonly float WindowSeconds;
        public readonly float RadiusPx;
        private bool _pending;
        private Vector2 _pos;
        private double _time;

        public DoubleTapDetector(float windowSeconds = 0.4f, float radiusPx = 60f)
        {
            WindowSeconds = windowSeconds;
            RadiusPx = radiusPx;
        }

        /// <summary>
        /// Bộ đếm cho vườn theo mật độ điểm ảnh (`dpiScale` = dpi / 160): 60 px chỉ ~4 mm trên máy 400 dpi, 2 lần chạm của ngón tay
        /// thường lệch hơn thế nên trước đây hay bị tính thành 2 lần chạm rời.
        /// </summary>
        public static DoubleTapDetector ForScreen(float dpiScale) => new DoubleTapDetector(0.45f, 60f * System.Math.Max(1f, dpiScale));

        /// <summary>Chạm ở đây lúc này có thành lần thứ 2 không (chưa ghi nhận gì).</summary>
        public bool WouldDouble(Vector2 position, double time) =>
            _pending && time - _time <= WindowSeconds && Vector2.Distance(position, _pos) <= RadiusPx;

        /// <summary>Đang chờ lần chạm thứ 2.</summary>
        public bool Pending => _pending;

        /// <summary>1 lần chạm: true = đây là lần thứ 2 (đủ nhanh, đủ gần) → chạm 2 lần; false = lần đầu (chờ lần sau).</summary>
        public bool Tap(Vector2 position, double time)
        {
            if (WouldDouble(position, time))
            {
                _pending = false;
                return true;
            }
            _pending = true;
            _pos = position;
            _time = time;
            return false;
        }

        /// <summary>Lần chạm đầu đã quá thời gian chờ mà không có lần 2: true đúng 1 lần (rồi thôi chờ).</summary>
        public bool Expired(double time)
        {
            if (!_pending || time - _time <= WindowSeconds) return false;
            _pending = false;
            return true;
        }

        public void Cancel() => _pending = false;
    }
}
