using System;
using System.Globalization;

namespace PawAI.Garden
{
    /// <summary>Góc máy có sẵn khi đi dạo.</summary>
    public enum WalkView
    {
        /// <summary>Chếch sau lưng: thấy cả bé lẫn đường phía trước (mặc định).</summary>
        Behind,
        /// <summary>Đi ngang bên hông: thấy trọn dáng đi.</summary>
        Side,
        /// <summary>Đi lùi trước mặt bé.</summary>
        Front,
        /// <summary>Từ trên cao nhìn xuống.</summary>
        High,
        /// <summary>Sát đất, ngang tầm mắt bé.</summary>
        Low,
        /// <summary>Cận mặt.</summary>
        Close,
    }

    /// <summary>
    /// 1 góc máy cho mèo Teen, đỉnh đầu cao 0,84 m (bé nhỏ / to hơn thì camera co giãn khoảng cách theo): xoay quanh bé bao nhiêu độ so với hướng đi
    /// (0 = sau lưng, 90 = bên trái bé, 180 = trước mặt), ngước lên bao nhiêu độ, xa bao nhiêu mét, nhìn vào chỗ cao bao nhiêu, đón trước bao nhiêu.
    /// 2/1 (Dat: "làm lại góc camera để ngắm cảnh"): máy lùi ra, hạ thấp, nhìn vào khoảng không TRÊN đầu bé → bé đứng ở 1/3 dưới màn, 2/3 trên là cây, đồi, trời.
    /// </summary>
    public readonly struct WalkFrame
    {
        public readonly float Yaw, Pitch, Dist, Up, Lead;

        public WalkFrame(float yaw, float pitch, float dist, float up, float lead)
        {
            Yaw = yaw;
            Pitch = pitch;
            Dist = dist;
            Up = up;
            Lead = lead;
        }
    }

    /// <summary>
    /// Góc máy bạn chọn khi đi dạo (25/12, Dat: "camera hơi khó xem, thêm nhiều cách chỉnh góc"): 1 góc sẵn + phần bạn tự xoay, ngước, phóng.
    /// Buông tay thì GIỮ NGUYÊN (trước đây 3 giây là tự về sau lưng). Nhớ qua các chuyến (<see cref="Save"/> / <see cref="Load"/>). C# thuần.
    /// </summary>
    public sealed class WalkOrbit
    {
        public const float MinPitch = -6f, MaxPitch = 72f, MinDist = 0.8f, MaxDist = 6.5f;

        /// <summary>1 điểm ảnh (đã chia theo mật độ màn) kéo thì xoay / ngước bấy nhiêu độ.</summary>
        public const float YawPerPx = 0.36f, PitchPerPx = 0.22f;

        private static readonly WalkFrame[] Frames =
        {
            new WalkFrame(24f, 6f, 3.5f, 1.02f, 0.55f),
            new WalkFrame(66f, 7f, 2.9f, 0.72f, 0.02f),
            new WalkFrame(154f, 4f, 2.8f, 0.8f, 0.12f),
            new WalkFrame(18f, 40f, 5f, 0.75f, 0.9f),
            new WalkFrame(42f, 0f, 3f, 0.68f, 0.05f),
            new WalkFrame(150f, 5f, 1.75f, 0.6f, 0.34f),
        };

        public WalkView View { get; private set; } = WalkView.Behind;

        /// <summary>Phần bạn tự chỉnh thêm trên góc sẵn.</summary>
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public float Zoom { get; private set; } = 1f;

        /// <summary>Đang để góc mặc định, chưa chỉnh gì: máy được phép tự lia theo cảnh.</summary>
        public bool Auto => View == WalkView.Behind && !Touched;

        public bool Touched => Math.Abs(Yaw) > 1f || Math.Abs(Pitch) > 1f || Math.Abs(Zoom - 1f) > 0.03f;

        public static WalkFrame Of(WalkView v) => Frames[(int)v >= 0 && (int)v < Frames.Length ? (int)v : 0];

        public static string Name(WalkView v) =>
            v == WalkView.Side ? "Bên hông" : v == WalkView.Front ? "Trước mặt" : v == WalkView.High ? "Trên cao"
            : v == WalkView.Low ? "Sát đất" : v == WalkView.Close ? "Cận mặt" : "Sau lưng";

        /// <summary>Góc cuối cùng = góc sẵn + phần bạn chỉnh.</summary>
        public WalkFrame Now
        {
            get
            {
                WalkFrame f = Of(View);
                return new WalkFrame(Wrap(f.Yaw + Yaw), Clamp(f.Pitch + Pitch, MinPitch, MaxPitch), Clamp(f.Dist * Zoom, MinDist, MaxDist), f.Up, f.Lead);
            }
        }

        /// <summary>1 ngón kéo: ngang = xoay quanh bé (không giới hạn), dọc = lên cao / xuống thấp.</summary>
        public void Drag(float dx, float dy)
        {
            Yaw = Wrap(Yaw + dx * YawPerPx);
            WalkFrame f = Of(View);
            Pitch = Clamp(f.Pitch + Pitch - dy * PitchPerPx, MinPitch, MaxPitch) - f.Pitch;
        }

        /// <summary>Chụm / xoè 2 ngón: `ratio` = khoảng cách 2 ngón bây giờ chia cho lúc trước (&gt; 1 = lại gần).</summary>
        public void Pinch(float ratio)
        {
            if (!(ratio > 0.01f) || float.IsInfinity(ratio)) return;
            float d = Of(View).Dist;
            Zoom = Clamp(d * Zoom / ratio, MinDist, MaxDist) / d;
        }

        /// <summary>Chọn 1 góc sẵn: bỏ phần đã chỉnh.</summary>
        public void Pick(WalkView v)
        {
            View = v;
            Yaw = Pitch = 0f;
            Zoom = 1f;
        }

        public string Save() => string.Format(CultureInfo.InvariantCulture, "{0};{1:0.#};{2:0.#};{3:0.##}", (int)View, Yaw, Pitch, Zoom);

        /// <summary>Đọc góc đã nhớ; chuỗi hỏng thì về mặc định.</summary>
        public void Load(string s)
        {
            Pick(WalkView.Behind);
            string[] p = (s ?? "").Split(';');
            if (p.Length != 4 || !int.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) || v < 0 || v >= Frames.Length) return;
            if (!Num(p[1], out float yaw) || !Num(p[2], out float pitch) || !Num(p[3], out float zoom) || zoom <= 0f) return;
            View = (WalkView)v;
            Yaw = Wrap(yaw);
            WalkFrame f = Of(View);
            Pitch = Clamp(f.Pitch + pitch, MinPitch, MaxPitch) - f.Pitch;
            Zoom = Clamp(f.Dist * zoom, MinDist, MaxDist) / f.Dist;
        }

        private static bool Num(string s, out float v) =>
            float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && !float.IsInfinity(v);

        private static float Wrap(float a)
        {
            a %= 360f;
            return a > 180f ? a - 360f : a < -180f ? a + 360f : a;
        }

        private static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
