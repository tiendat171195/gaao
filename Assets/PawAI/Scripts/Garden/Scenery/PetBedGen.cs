using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Đệm ngủ tròn của bé trước chòi ngủ (Dat 13/12: "lỗi ổ ngủ rồi... làm kiểu bé nằm lên"): 1 khối xoay liền (C# thuần, không còn
    /// 10 viên bi tròn ghép lại): viền gối ôm phồng màu bánh quy, lòng đệm kem lõm nhẹ ở giữa, đường may quanh lòng đệm.
    /// Cùng hình dạng dùng để tính chỗ bé đặt chân / nằm lên (<see cref="SurfaceHeight"/>), nên bé nằm đúng trên mặt đệm, không lún, không lơ lửng.
    /// </summary>
    public static class PetBedGen
    {
        /// <summary>Bán kính ngoài cùng của đệm (m).</summary>
        public const float Radius = 0.66f;

        /// <summary>Lòng đệm (chỗ bé nằm) rộng bấy nhiêu (m) — trong vòng này mặt đệm gần phẳng.</summary>
        public const float PadRadius = 0.42f;

        /// <summary>Mặt lòng đệm cao bấy nhiêu (m) — bé nằm ngủ thì thân nâng lên đúng chừng này.</summary>
        public const float PadTop = 0.11f;

        /// <summary>Đỉnh viền gối cao bấy nhiêu (m).</summary>
        public const float RimTop = 0.23f;

        /// <summary>Đường viền (bán kính, độ cao) từ đáy ra mép ngoài, lên đỉnh viền, vào lòng đệm rồi tới tâm.</summary>
        public static IReadOnlyList<Vector2> Profile() => new[]
        {
            new Vector2(0f, 0.004f), new Vector2(0.6f, 0f), new Vector2(0.645f, 0.035f), new Vector2(0.66f, 0.09f), new Vector2(0.65f, 0.16f),
            new Vector2(0.615f, 0.21f), new Vector2(0.56f, RimTop), new Vector2(0.5f, 0.222f), new Vector2(0.455f, 0.19f), new Vector2(0.43f, 0.145f),
            new Vector2(PadRadius, 0.12f), new Vector2(0.36f, PadTop + 0.004f), new Vector2(0.2f, PadTop - 0.006f), new Vector2(0f, PadTop - 0.012f),
        };

        /// <summary>Mặt trên của đệm cao bấy nhiêu ở cách tâm `r` mét (0 = ngoài đệm).</summary>
        public static float SurfaceHeight(float r)
        {
            r = Math.Abs(r);
            if (r >= Radius) return 0f;
            IReadOnlyList<Vector2> p = Profile();
            float best = 0f;
            for (int i = 0; i + 1 < p.Count; i++)   // mặt trên = độ cao lớn nhất của đường viền ở bán kính r
            {
                Vector2 a = p[i], b = p[i + 1];
                float lo = Math.Min(a.X, b.X), hi = Math.Max(a.X, b.X);
                if (r < lo || r > hi || hi - lo < 1e-5f) continue;
                float t = (r - a.X) / (b.X - a.X);
                best = Math.Max(best, a.Y + (b.Y - a.Y) * t);
            }
            return best;
        }

        /// <summary>Dựng lưới đệm (gốc = tâm đáy đệm, cỡ `scale`).</summary>
        public static MeshData Build(float scale = 1f)
        {
            var m = new MeshData("BedCushion");
            Vector4 rim = Pal.Hex("#C98A5C"), rimLight = Pal.Hex("#E3AE7E"), pad = Pal.Hex("#FFF1DC"), padShade = Pal.Hex("#F1DCC0"), seam = Pal.Hex("#B07148");
            Matrix4x4 xf = Matrix4x4.CreateScale(scale);
            Shapes.Lathe(m, SceneryMat.Solid, xf, Profile(), 40, (local, n) =>
            {
                float r = new Vector2(local.X, local.Z).Length();
                float a = MathF.Atan2(local.Z, local.X);
                if (r > PadRadius + 0.005f)   // viền gối: sáng ở đỉnh, có nếp vải chạy vòng (12 múi)
                {
                    float fold = 0.5f + 0.5f * MathF.Cos(a * 12f);
                    Vector4 c = Pal.Lerp(rim, rimLight, Math.Max(0f, n.Y) * 0.7f);
                    return Pal.Mul(c, 0.94f + 0.08f * fold);
                }
                if (r > PadRadius - 0.03f) return seam;   // đường may giữa viền và lòng đệm
                float dimple = 1f - r / PadRadius;   // lõm nhẹ giữa: hơi sẫm như vải bị đè
                return Pal.Lerp(pad, padShade, dimple * 0.6f);
            });
            return m;
        }
    }
}
