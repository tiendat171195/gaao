using System;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Ánh sáng, trời, sương của bản đồ tháp 3D ở 1 độ cao (C# thuần): lấy từ <see cref="TowerArenaLook"/> của khối, pha dần sang khối kế quanh ranh giới.
    /// Mọi màu đã là số tuyến tính (đặt thẳng vào shader). TowerMapWorld (Unity) và Tools/TowerPreview đọc chung.
    /// </summary>
    public struct SpireLook
    {
        public Vector4 Sun, AmbSky, AmbSide, AmbGround, Fog, SkyTop, SkyLow, Cloud, Mist;
        public float SunPitch, Shadow, Night, Wind, FogStart, FogEnd;

        /// <summary>Hướng đèn xoay theo máy quay: lệch bao nhiêu độ so với hướng nhìn (tháp xoay dưới 1 ngọn đèn đứng yên trên màn).</summary>
        public const float SunSide = -42f;

        /// <summary>Độ trộn giữa khối `block` và khối kế tại vị trí cuộn `floor`: 0 = thuần khối này.</summary>
        public static float Blend(float floor, out int block)
        {
            float t = (Clamp(floor, 1f, TowerSpireMath.Floors) - 0.5f) / TowerSpireMath.PerBlock;
            block = Math.Max(0, Math.Min(TowerSpireMath.Blocks - 1, (int)Math.Floor(t - 0.5f)));
            int home = Math.Max(0, Math.Min(TowerSpireMath.Blocks - 1, (int)Math.Floor(t)));
            float edge = (float)Math.Round(t);   // ranh gần nhất
            if (edge <= 0f || edge >= TowerSpireMath.Blocks) { block = home; return 0f; }
            float k = Smooth(-0.14f, 0.14f, t - edge);
            block = (int)edge - 1;
            return k;
        }

        /// <summary>`distance` = khoảng cách máy quay tới trục tháp (m): sương bắt đầu sau lưng tháp.</summary>
        public static SpireLook At(float floor, float distance)
        {
            float k = Blend(floor, out int b);
            SpireLook a = Of(b);
            if (k > 0.001f && b + 1 < TowerSpireMath.Blocks) a = Lerp(a, Of(b + 1), k);
            a.FogStart = distance + 3f;
            a.FogEnd = distance + 62f;
            return a;
        }

        /// <summary>Trời của bản đồ (đỉnh, chân trời): đậm màu hơn trong trận để tháp nổi lên.</summary>
        private static readonly string[,] Skies =
        {
            { "#1A1048", "#8A55CC" }, { "#1F6E98", "#B4DCE4" }, { "#2F86E0", "#D9F4DE" }, { "#140A3C", "#7A4AD6" }, { "#2A0A14", "#E8602A" },
            { "#123236", "#93B04E" }, { "#3F88DA", "#E2F1FB" }, { "#A84E7C", "#FFCF8C" }, { "#0A0722", "#5A48B0" }, { "#0B142E", "#7A9EDC" },
        };

        private static SpireLook Of(int block)
        {
            TowerArenaLook l = TowerArenaLook.Of(block);
            Vector4 low = TowerArenaLook.Linear(Skies[block, 1]), top = TowerArenaLook.Linear(Skies[block, 0]), fog = TowerArenaLook.Linear(l.Fog);
            // cảnh bản đồ cần sáng, thoáng hơn trong trận: nâng ánh sáng môi trường, sương ngả về màu chân trời.
            // Hồ sương vốn sáng đều khắp nơi: bớt sáng nền, thêm nắng để đá có khối.
            float air = block == 1 ? 0.84f : 1.12f, sun = block == 1 ? 1.5f : 1.12f;
            return new SpireLook
            {
                Sun = TowerArenaLook.Linear(l.Sun, l.SunPower * sun), AmbSky = TowerArenaLook.Linear(l.AmbSky, air), AmbSide = TowerArenaLook.Linear(l.AmbSide, air * 0.965f),
                AmbGround = TowerArenaLook.Linear(l.AmbGround), Fog = Vector4.Lerp(Vector4.Lerp(low, top, 0.42f), fog, 0.25f), SkyTop = top, SkyLow = low,
                Cloud = TowerArenaLook.Linear(l.Cloud), Mist = Vector4.Lerp(low, fog, 0.35f), SunPitch = Math.Min(48f, l.SunPitch), Shadow = l.Shadow, Night = l.Night, Wind = l.Wind,
            };
        }

        private static SpireLook Lerp(SpireLook a, SpireLook b, float k) => new SpireLook
        {
            Sun = Vector4.Lerp(a.Sun, b.Sun, k), AmbSky = Vector4.Lerp(a.AmbSky, b.AmbSky, k), AmbSide = Vector4.Lerp(a.AmbSide, b.AmbSide, k), AmbGround = Vector4.Lerp(a.AmbGround, b.AmbGround, k),
            Fog = Vector4.Lerp(a.Fog, b.Fog, k), SkyTop = Vector4.Lerp(a.SkyTop, b.SkyTop, k), SkyLow = Vector4.Lerp(a.SkyLow, b.SkyLow, k), Cloud = Vector4.Lerp(a.Cloud, b.Cloud, k), Mist = Vector4.Lerp(a.Mist, b.Mist, k),
            SunPitch = TerrainMath.Lerp(a.SunPitch, b.SunPitch, k), Shadow = TerrainMath.Lerp(a.Shadow, b.Shadow, k), Night = TerrainMath.Lerp(a.Night, b.Night, k), Wind = TerrainMath.Lerp(a.Wind, b.Wind, k),
        };

        /// <summary>Hướng tia nắng khi máy quay nhìn vào tháp từ góc `azimuth` (rad).</summary>
        public Vector3 SunDir(float azimuth)
        {
            float p = SunPitch * Pi / 180f, s = SunSide * Pi / 180f;
            Vector3 fwd = -TowerSpireMath.Dir(azimuth), right = new Vector3(-(float)Math.Sin(azimuth), 0f, (float)Math.Cos(azimuth));
            Vector3 flat = fwd * (float)Math.Cos(s) + right * (float)Math.Sin(s);
            return Vector3.Normalize(flat * (float)Math.Cos(p) - Vector3.UnitY * (float)Math.Sin(p));
        }

        /// <summary>Chủ đề ban ngày: sau lưng tháp là nắng thay vì trăng sao.</summary>
        public static bool Day(int block) => TowerArenaLook.Of(block).Night < 0.3f;
    }
}
