using System;

namespace PawFit.Battle
{
    /// <summary>
    /// Cần điều khiển ảo cho Săn quái (Phase 11.3, C# thuần, có test): chạm xuống chỗ nào thì gốc cần ở đó, kéo ra = hướng + độ chạy.
    /// Kéo quá xa thì gốc trượt theo ngón tay (không bị "kẹt" ở mép). Thả tay = đứng yên (bé tự đánh).
    /// Tọa độ màn hình (pixel, y hướng lên); kết quả X / Y trong -1..1, dưới DeadZone = 0.
    /// </summary>
    public sealed class HuntStick
    {
        /// <summary>Kéo xa bấy nhiêu pixel (đã nhân mật độ màn hình) là chạy hết cỡ.</summary>
        public float Radius { get; }

        /// <summary>Kéo dưới bấy nhiêu phần bán kính thì coi như đứng yên.</summary>
        public float DeadZone { get; }

        public bool Active { get; private set; }
        public float BaseX { get; private set; }
        public float BaseY { get; private set; }
        public float KnobX { get; private set; }
        public float KnobY { get; private set; }

        public HuntStick(float dpiScale = 1f, float radius = 70f, float deadZone = 0.15f)
        {
            Radius = Math.Max(10f, radius * Math.Max(0.5f, dpiScale));
            DeadZone = Math.Max(0f, Math.Min(0.9f, deadZone));
        }

        public void Down(float x, float y)
        {
            Active = true;
            BaseX = KnobX = x;
            BaseY = KnobY = y;
        }

        public void Drag(float x, float y)
        {
            if (!Active) return;
            float dx = x - BaseX, dy = y - BaseY, d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d > Radius * 1.5f)   // kéo quá xa: gốc trượt theo cho ngón tay luôn ở cách gốc 1,5 bán kính
            {
                float k = (d - Radius * 1.5f) / d;
                BaseX += dx * k;
                BaseY += dy * k;
            }
            KnobX = x;
            KnobY = y;
        }

        public void Up() => Active = false;

        /// <summary>Hướng chạy (-1..1), độ dài ≤ 1.</summary>
        public float X => Value(true);

        public float Y => Value(false);

        private float Value(bool x)
        {
            if (!Active) return 0f;
            float dx = KnobX - BaseX, dy = KnobY - BaseY, d = (float)Math.Sqrt(dx * dx + dy * dy);
            float r = d / Radius;
            if (r < DeadZone || d < 1e-4f) return 0f;
            float mag = Math.Min(1f, (r - DeadZone) / (1f - DeadZone));   // bỏ phần vùng chết rồi kéo dần lên 1
            return (x ? dx : dy) / d * mag;
        }
    }
}
