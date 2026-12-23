using System;
using System.Numerics;
using static PawAI.Garden.Scenery.ArenaKit;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Ánh sáng của sân 1vs1, theo giờ đang có trong vườn lúc vào trận.</summary>
    public enum CourtLight : byte { Day = 0, Dusk = 1, Night = 2 }

    /// <summary>
    /// Sân 1vs1 (23/12, Dat: "làm lại sân 1vs1 theo kiểu mới"; C# thuần): sới hội làng giữa đồng hoa, dựng bằng đất, cỏ, cây, đá của vườn mới.
    /// Nền sới, vật cảnh ở <c>DuelCourtBuild.cs</c>; ở đây là ánh sáng 3 buổi, trời, hạt bay. Dùng chung bộ khung sân tháp (TowerArena), không đổi luật trận.
    /// </summary>
    public static class DuelCourt
    {
        /// <summary>Số chủ đề của sân 1vs1 trong <see cref="TowerArenaSpec.Theme"/> (0..9 là 10 nhóm tầng tháp).</summary>
        public const int Theme = 10;

        private static readonly TowerArenaLook[] Looks =
        {
            // ngày: nắng xiên từ sau vai phải máy quay, bóng cây lọt vào mép sới
            new TowerArenaLook
            {
                Sun = "#FFF0D2", SunPower = 1.42f, SunPitch = 43f, SunYaw = -50f, Shadow = 0.72f, AmbSky = "#A7C8E8", AmbSide = "#B2C2A0", AmbGround = "#848455",
                Fog = "#C6DFE6", FogStart = 26f, FogEnd = 130f, SkyTop = "#2C78CC", SkyLow = "#CBE6F0", Night = 0f,
                GlowA = "#FFC27A", GlowB = "#FFE9B0", PowerA = 0.4f, PowerB = 1f, Wind = 0.5f, Mote = ArenaMote.Petals, Fight = 0.8f,
            },
            // chiều: nắng thấp bên phải, bóng dài, đèn lồng vừa thắp
            new TowerArenaLook
            {
                Sun = "#FFB06C", SunPower = 1.6f, SunPitch = 23f, SunYaw = -104f, Shadow = 0.58f, AmbSky = "#A9A2D0", AmbSide = "#CBA2A0", AmbGround = "#8A6E5A",
                Fog = "#F0B79C", FogStart = 24f, FogEnd = 120f, SkyTop = "#4A62BC", SkyLow = "#FFBE94", Cloud = "#FFD0B4", Night = 0.3f,
                GlowA = "#FFAE58", GlowB = "#FFD79A", PowerA = 1.35f, PowerB = 1.2f, Wind = 0.4f, Mote = ArenaMote.Petals, Fight = 0.86f,
            },
            // tối: trăng xanh dịu, đèn lồng ấm quanh sới, đom đóm
            new TowerArenaLook
            {
                Sun = "#BFD0FF", SunPower = 0.95f, SunPitch = 50f, SunYaw = -44f, Shadow = 0.6f, AmbSky = "#6880C0", AmbSide = "#596E9C", AmbGround = "#4A5650",
                Fog = "#263A68", FogStart = 16f, FogEnd = 64f, SkyTop = "#0A1332", SkyLow = "#40609C", Cloud = "#4A5F96", Night = 0.85f,
                GlowA = "#FFA64A", GlowB = "#FFCB86", PowerA = 2.3f, PowerB = 1.6f, Wind = 0.28f, Mote = ArenaMote.Wisps,
            },
        };

        public static TowerArenaLook Look(CourtLight light) => Looks[Math.Min((int)light, Looks.Length - 1)];

        /// <summary>Chọn buổi theo vườn: `night` 0..1 (độ tối của vườn), `sunHeight` = sin góc nắng so với đất. Chạng vạng, bình minh, nắng thấp đều là buổi chiều.</summary>
        public static CourtLight LightOf(float night, float sunHeight) => night > 0.62f ? CourtLight.Night : night > 0.16f || sunHeight < 0.42f ? CourtLight.Dusk : CourtLight.Day;

        /// <summary>Màu vải cờ hội (sRGB "#RRGGBB" → màu đỉnh) cho <see cref="TowerArenaScene.Dye"/>.</summary>
        public static Vector4 Cloth(string hex) => C(hex);

        private static readonly MoteLayer Petals = new MoteLayer
        {
            Shape = MoteShape.Petal, Amount = 0.7f, SizeMin = 0.035f, SizeMax = 0.075f, Drift = new Vector3(0.75f, -0.34f, 0.28f), Sway = 0.75f, Rate = 0.9f, Spin = 2.2f, Flicker = 0f,
            ColorA = "#FFB9CD", ColorB = "#FFF1F4", PowerA = 0.95f, PowerB = 0.95f,
        };

        private static readonly MoteLayer[][] Motes =
        {
            new[] { Petals, new MoteLayer { Shape = MoteShape.Glow, Amount = 0.45f, SizeMin = 0.016f, SizeMax = 0.045f, Drift = new Vector3(0.3f, 0.08f, 0.1f), Sway = 0.5f, ColorA = "#FFF6C0", ColorB = "#F3FFD0", PowerA = 1.1f, PowerB = 1f, Flicker = 0.6f } },
            new[] { Petals, new MoteLayer { Shape = MoteShape.Glow, Amount = 0.6f, SizeMin = 0.02f, SizeMax = 0.055f, Drift = new Vector3(0.25f, 0.1f, 0.08f), Sway = 0.5f, ColorA = "#FFD98A", ColorB = "#FFB56A", PowerA = 1.7f, PowerB = 1.6f, Flicker = 0.6f } },
            new[]   // đom đóm lượn thấp + vài cánh hoa
            {
                new MoteLayer { Shape = MoteShape.Glow, Amount = 0.42f, SizeMin = 0.045f, SizeMax = 0.105f, Drift = new Vector3(0.05f, 0.03f, 0.05f), Sway = 1.2f, Rate = 0.75f, ColorA = "#E2FF8C", ColorB = "#FFE58A", PowerA = 2.3f, PowerB = 2f, Flicker = 0.96f },
                new MoteLayer { Shape = MoteShape.Petal, Amount = 0.34f, SizeMin = 0.03f, SizeMax = 0.065f, Drift = new Vector3(0.45f, -0.3f, 0.16f), Sway = 0.7f, Rate = 0.8f, Spin = 2f, Flicker = 0f, ColorA = "#C9A3C4", ColorB = "#D9D3EC", PowerA = 0.6f, PowerB = 0.6f },
            },
        };

        public static MoteLayer[] MotesOf(CourtLight light) => Motes[Math.Min((int)light, Motes.Length - 1)];
    }

    public static partial class TowerArenaScenery
    {
        /// <summary>
        /// Dãy núi có sườn hứng nắng (shader Sky, kênh B): `top` = độ cao (rad) theo hướng, `amount` = rõ tới đâu, còn lại chìm vào hơi nước chân trời.
        /// </summary>
        private static void Peaks(MeshData into, int seg, Func<float, float> top, float amount, int seed, int rows = 6)
        {
            var m = new MeshData();
            for (int j = 0; j <= rows; j++)
            for (int i = 0; i <= seg; i++)
            {
                float az = (i / (float)seg - 0.5f) * 2f * Pi, v = j / (float)rows, h = top(az);
                // sống núi toả xuống: khe sườn xô ngang theo độ cao
                float fold = Fbm(az * 13f + 0.6f * v + seed, v * 1.7f, 3, 780 + seed) - 0.5f;
                m.AddVertex(Sphere(az, Lerp(-0.08f, h, v), SkyR * (0.9f - 0.2f * (1f - v) + 0.3f * fold * (0.35f + 0.65f * (1f - v)))), Vector3.UnitY, new Vector4(v, 0f, amount, 1f));
            }
            for (int j = 0; j < rows; j++)
            for (int i = 0; i < seg; i++)
            {
                int a = j * (seg + 1) + i;
                m.AddQuad(SceneryMat.Sky, a, a + seg + 1, a + seg + 2, a + 1);
            }
            m.RecalculateNormals(false);
            into.Append(m);
        }

        /// <summary>Trời sân 1vs1 (cùng khung với <see cref="Sky"/>; +Z = hướng cổng, máy quay chỉ thấy khoảng ±15° quanh đó): núi, đồi cây, mây.</summary>
        public static MeshData CourtSky()
        {
            var m = new MeshData("CourtSky");
            Dome(m);
            float Peak(float az, float at, float wide, float high) => high * (float)Math.Pow(Math.Max(0f, 1f - Math.Abs(WrapAngle(az - at)) / wide), 1.25);
            Peaks(m, 150, az => 0.035f + 0.07f * Hills(az, 2.1f, 31, 4) + Math.Max(Peak(az, -0.13f, 0.34f, 0.115f), Math.Max(Peak(az, 0.38f, 0.2f, 0.09f), Peak(az, 1.5f, 0.6f, 0.09f))) * (0.86f + 0.28f * Hills(az, 9f, 36)), 0.62f, 31);
            Peaks(m, 120, az => 0.014f + 0.075f * Hills(az, 2.9f, 32, 4) + Peak(az, 0.34f, 0.3f, 0.035f), 0.95f, 32);
            // rặng cây: tán tròn lô nhô trên lưng đồi thấp
            Peaks(m, 300, az =>
            {
                float crowns = Math.Abs((float)Math.Sin(az * 47f + 3f * Hills(az, 5f, 34))) * 0.6f + Math.Abs((float)Math.Sin(az * 29f + 1.3f)) * 0.4f;
                return 0.002f + 0.022f * Hills(az, 3.3f, 33) + 0.015f * crowns * Smooth(0.3f, 0.5f, Hills(az, 4.1f, 35));
            }, 1.25f, 33, 2);
            // mây trong khung nhìn lúc vào trận, rồi rải quanh trời
            foreach ((float az, float el, float w, float h) in new[] { (-0.16f, 0.235f, 17f, 5.2f), (0.09f, 0.195f, 13f, 3.6f), (0.25f, 0.27f, 20f, 6f), (-0.02f, 0.31f, 24f, 6f), (-0.3f, 0.17f, 15f, 4f) }) Cloud(m, az, el, w, h);
            var rnd = new SceneryRng(83);
            for (int i = 1; i < 10; i++) Cloud(m, i * 2f * Pi / 10f + rnd.Range(-0.2f, 0.2f), rnd.Range(0.16f, 0.5f), rnd.Range(18f, 32f), rnd.Range(5f, 8f));
            return m;
        }

        /// <summary>Nắng / trăng / sao của sân 1vs1 (cùng khung với <see cref="Heaven"/>).</summary>
        public static MeshData CourtHeaven(CourtLight light)
        {
            var m = new MeshData("CourtHeaven");
            var rnd = new SceneryRng(29);
            switch (light)
            {
                case CourtLight.Day:
                    Card(m, Sphere(0.3f, 0.34f), 40f, 40f, 0, C("#FFF1C8"), 0.2f);
                    break;
                case CourtLight.Dusk:   // mặt trời khuất sau rặng cây bên phải, chân trời hửng cam
                    Card(m, Sphere(0.3f, 0.055f), 9f, 9f, 1, C("#FFE0A0"), 1.1f);
                    Card(m, Sphere(0.3f, 0.055f), 46f, 46f, 6, C("#FFB25E"), 0.42f, 0.4f);
                    Card(m, Sphere(0.12f, 0.02f), 84f, 26f, 0, C("#FF9A5A"), 0.4f);
                    break;
                default:   // trăng vừa lên khỏi yên ngựa giữa 2 ngọn núi, thấp hơn chỗ chữ của màn giới thiệu
                    Card(m, Sphere(0.15f, 0.118f), 13f, 13f, 1, C("#E8EEFF"), 0.95f);
                    Card(m, Sphere(0.15f, 0.118f), 46f, 46f, 0, C("#9DB8FF"), 0.3f);
                    for (int i = 0; i < 54; i++)
                    {
                        float az = i < 27 ? rnd.Range(-0.7f, 0.7f) : rnd.Range(-Pi, Pi), s = rnd.Range(0.32f, 0.8f) * (i % 9 == 0 ? 1.9f : 1f);
                        Card(m, Sphere(az, rnd.Range(0.14f, 1.1f)), s, s, 3, Pal.Lerp(Vector4.One, C("#A9C4FF"), rnd.Next()), 1.5f * rnd.Range(0.5f, 1.3f), rnd.Next());
                    }
                    foreach ((float az, float el, float p) in new[] { (0.36f, 0.4f, 0.1f), (-0.2f, 0.34f, 0.55f) }) Card(m, Sphere(az, el), 8f, 0.3f, 7, C("#DCE8FF"), 2.2f, p);
                    break;
            }
            return m;
        }
    }
}
