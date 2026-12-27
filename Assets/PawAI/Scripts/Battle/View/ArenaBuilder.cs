using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>Dựng sân bằng code: đấu trường (trận 1-1) hoặc cảnh 5 vùng Thám hiểm (dùng chung cho màn đấu + màn Săn quái).</summary>
    public static class ArenaBuilder
    {
        /// <summary>Model cây rừng tối cho bãi săn chapter 2 (Rừng Nấm), Docs/MODEL_GEN_PLAN.md.</summary>
        public const string DarkTree = "Garden/Models/Arena_DarkTree";

        /// <summary>
        /// Bãi rừng tròn cho Săn quái kiểu mới (Phase 11.4, nhìn từ trên xuống): nền tròn bán kính `radius` m theo màu vùng,
        /// viền đậm ở mép (quái đi vào từ đây), vòng cây / nấm / đá / tinh thể quanh bãi, đất ngoài bãi tối hơn.
        /// </summary>
        /// <param name="scenic">false = luôn dựng bãi tròn bằng code (Leo tháp: bãi tròn trơn khớp luật trận, 10 chủ đề 0–9).</param>
        public static ArenaScene BuildClearing(Transform transform, int theme, float radius, bool scenic = true) => BuildClearing(transform, theme, radius, scenic, null);

        /// <summary>Bãi của 1 map săn quái (G96): hình bãi dùng lại, khoác màu + sương của map.</summary>
        public static ArenaScene BuildClearing(Transform transform, HuntMap map, float radius) => BuildClearing(transform, map.Arena, radius, true, map);

        private static ArenaScene BuildClearing(Transform transform, int theme, float radius, bool scenic, HuntMap look)
        {
            ArenaScene built = scenic ? ArenaScenic.Build(transform, theme, radius, look) : null;   // chương 1–3: cảnh đẹp dùng chung cây / đá / nấm của vườn
            if (built != null) return built;
            int t = Mathf.Clamp(theme, 0, ThemeColors.Length - 1);
            string[] c = ThemeColors[t];
            Prim.Make(PrimitiveType.Cylinder, transform, new Vector3(0f, -0.08f, 0f), new Vector3(60f, 0.05f, 60f), Prim.Hex(c[2]) * 0.8f, smoothness: 0.02f);
            Prim.Make(PrimitiveType.Cylinder, transform, new Vector3(0f, -0.04f, 0f), new Vector3(radius * 2f + 0.8f, 0.04f, radius * 2f + 0.8f), Prim.Hex(c[0]) * 0.85f, smoothness: 0.05f);
            Prim.Make(PrimitiveType.Cylinder, transform, new Vector3(0f, -0.02f, 0f), new Vector3(radius * 2f, 0.03f, radius * 2f), Prim.Hex(c[1]), smoothness: 0.05f);
            var rng = new System.Random(31 + t);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (int i = 0; i < 18; i++)   // mảng cỏ / đá nhỏ trong bãi (để thấy bé chạy)
            {
                float a = R(0f, Mathf.PI * 2f), r = Mathf.Sqrt(R(0.05f, 0.9f)) * radius;
                Prim.Make(PrimitiveType.Cylinder, transform, new Vector3(Mathf.Cos(a) * r, -0.005f, Mathf.Sin(a) * r), new Vector3(R(0.5f, 1.2f), 0.01f, R(0.4f, 0.9f)),
                          Prim.Hex(c[0]), smoothness: 0.05f, rotation: Quaternion.Euler(0f, R(0f, 180f), 0f));
            }
            int ring = 26;
            for (int i = 0; i < ring; i++)   // vòng cảnh quanh bãi
            {
                float a = (i + R(-0.3f, 0.3f)) / ring * Mathf.PI * 2f, r = radius + R(1f, 3.2f);
                Vector3 p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                switch (t)
                {
                    case 0:   // đồi cỏ: bụi cây tròn + hoa
                        Prim.Make(PrimitiveType.Sphere, transform, p + Vector3.up * 0.3f, Vector3.one * R(0.9f, 1.6f), Prim.Hex(i % 3 == 0 ? "#5FA84F" : "#6DB85A"), smoothness: 0.1f);
                        if (i % 2 == 0) Prim.Make(PrimitiveType.Sphere, transform, p * 0.93f + Vector3.up * 0.06f, Vector3.one * 0.16f, Prim.Hex(i % 4 == 0 ? "#F7C6D9" : "#FFF1A8"));
                        break;
                    case 1:   // rừng nấm: thân cây + nấm
                        if (i % 2 == 0 && ModelMount.Has(DarkTree))   // cây rừng tối: model ngoài thay thân + tán khối, tô tối cho hợp rừng nấm
                        {
                            Transform tree = ModelMount.Place(DarkTree, transform, p, R(3.2f, 4.4f), R(0f, 360f), Quaternion.identity, out Vector3 _);
                            if (tree != null) PropModels.Tint(tree.gameObject, Prim.Hex("#55684A"), 1f, 0.45f);
                        }
                        else if (i % 2 == 0)
                        {
                            Prim.Make(PrimitiveType.Cylinder, transform, p + Vector3.up * 1.2f, new Vector3(0.45f, 1.2f, 0.45f), Prim.Hex("#5B4636"));
                            Prim.Make(PrimitiveType.Sphere, transform, p + Vector3.up * 2.5f, Vector3.one * R(1.6f, 2.2f), Prim.Hex("#3F5A33"), smoothness: 0.05f);
                        }
                        else
                        {
                            float h = R(0.5f, 1f);
                            Prim.Make(PrimitiveType.Cylinder, transform, p + Vector3.up * h * 0.5f, new Vector3(0.18f, h * 0.5f, 0.18f), Prim.Hex("#F3E6C4"));
                            Prim.Make(PrimitiveType.Sphere, transform, p + Vector3.up * h, new Vector3(0.9f, 0.45f, 0.9f), Prim.Hex(i % 4 == 1 ? "#D9443B" : "#B04BC0"), smoothness: 0.4f);
                        }
                        break;
                    case 2:   // hồ sương: cỏ lau + đá ướt
                        Prim.Make(PrimitiveType.Cylinder, transform, p + Vector3.up * 0.45f, new Vector3(0.05f, R(0.35f, 0.6f), 0.05f), Prim.Hex("#8FA86E"));
                        Prim.Make(PrimitiveType.Sphere, transform, p + new Vector3(0.3f, 0.12f, 0.2f), new Vector3(R(0.5f, 0.9f), 0.35f, R(0.4f, 0.7f)), Prim.Hex("#9AA9AE"), smoothness: 0.6f);
                        break;
                    case 3:   // núi lửa: đá đen + vũng dung nham
                        Prim.Make(PrimitiveType.Sphere, transform, p + Vector3.up * 0.25f, new Vector3(R(0.7f, 1.3f), R(0.5f, 0.9f), R(0.6f, 1.1f)), Prim.Hex("#3A2E2B"), smoothness: 0.1f);
                        if (i % 3 == 0) Prim.Make(PrimitiveType.Cylinder, transform, p * 1.05f + Vector3.up * -0.01f, new Vector3(R(0.8f, 1.4f), 0.01f, R(0.6f, 1f)), Prim.Hex("#FF8C2E"), smoothness: 0.9f);
                        break;
                    case 5:   // đầm lầy độc: cây chết, lau sậy, vũng độc phát sáng
                        if (i % 3 == 0)
                        {
                            float h = R(1.6f, 2.6f);
                            Prim.Make(PrimitiveType.Cylinder, transform, p + Vector3.up * h * 0.5f, new Vector3(0.28f, h * 0.5f, 0.28f), Prim.Hex("#3B3328"),
                                      rotation: Quaternion.Euler(R(-10f, 10f), 0f, R(-12f, 12f)));
                            Prim.Make(PrimitiveType.Cylinder, transform, p + new Vector3(0.3f, h * 0.8f, 0f), new Vector3(0.1f, 0.5f, 0.1f), Prim.Hex("#3B3328"),
                                      rotation: Quaternion.Euler(0f, 0f, -50f));
                        }
                        else if (i % 3 == 1)
                            for (int k = 0; k < 3; k++)
                                Prim.Make(PrimitiveType.Cylinder, transform, p + new Vector3(R(-0.3f, 0.3f), 0.35f, R(-0.3f, 0.3f)), new Vector3(0.04f, R(0.3f, 0.55f), 0.04f), Prim.Hex("#6F7A3E"));
                        else Prim.Make(PrimitiveType.Cylinder, transform, p * 1.02f + Vector3.up * -0.01f, new Vector3(R(0.9f, 1.5f), 0.01f, R(0.7f, 1.1f)), Prim.Hex("#8FD14F"), smoothness: 0.9f);
                        break;
                    case 6:   // đồng tuyết: thông phủ tuyết, ụ tuyết, gai băng
                        if (i % 2 == 0)
                        {
                            float h = R(1.4f, 2.4f);
                            Prim.Make(PrimitiveType.Cylinder, transform, p + Vector3.up * 0.3f, new Vector3(0.22f, 0.3f, 0.22f), Prim.Hex("#5B4636"));
                            for (int k = 0; k < 3; k++)
                                Prim.Make(PrimitiveType.Cube, transform, p + Vector3.up * (0.6f + k * h * 0.28f), Vector3.one * (h * (0.55f - k * 0.13f)),
                                          Prim.Hex(k == 2 ? "#F4F8FB" : "#3F6B57"), smoothness: 0.1f, rotation: Quaternion.Euler(45f, 45f + k * 15f, 0f));
                        }
                        else if (i % 4 == 1) Prim.Make(PrimitiveType.Sphere, transform, p + Vector3.up * 0.1f, new Vector3(R(1f, 1.8f), R(0.5f, 0.9f), R(0.9f, 1.4f)), Prim.Hex("#F4F8FB"), smoothness: 0.3f);
                        else
                        {
                            float h = R(0.6f, 1.4f);
                            Prim.Make(PrimitiveType.Cube, transform, p + Vector3.up * h * 0.4f, new Vector3(0.25f, h, 0.25f), Prim.Hex("#A9DDF5"), smoothness: 0.95f,
                                      rotation: Quaternion.Euler(R(-15f, 15f), R(0f, 90f), R(-15f, 15f)));
                        }
                        break;
                    case 7:   // sa mạc cát: xương rồng, đá sa thạch, cồn cát
                        if (i % 3 == 0)
                        {
                            float h = R(0.9f, 1.6f);
                            Prim.Make(PrimitiveType.Capsule, transform, p + Vector3.up * h * 0.5f, new Vector3(0.32f, h * 0.5f, 0.32f), Prim.Hex("#4E8F47"), smoothness: 0.2f);
                            Prim.Make(PrimitiveType.Capsule, transform, p + new Vector3(0.28f, h * 0.55f, 0f), new Vector3(0.18f, h * 0.22f, 0.18f), Prim.Hex("#4E8F47"), smoothness: 0.2f);
                        }
                        else if (i % 3 == 1) Prim.Make(PrimitiveType.Cube, transform, p + Vector3.up * 0.3f, new Vector3(R(0.8f, 1.4f), R(0.5f, 1.1f), R(0.7f, 1.2f)), Prim.Hex("#C9824F"),
                                                       smoothness: 0.05f, rotation: Quaternion.Euler(R(-8f, 8f), R(0f, 90f), R(-8f, 8f)));
                        else Prim.Make(PrimitiveType.Sphere, transform, p + Vector3.up * -0.3f, new Vector3(R(2f, 3.2f), 1f, R(1.4f, 2.2f)), Prim.Hex("#E6C07E"), smoothness: 0.05f);
                        break;
                    case 8:   // thành cổ bóng tối: cột đá gãy, đuốc, cờ rách tím
                        if (i % 2 == 0)
                        {
                            float h = R(1.2f, 3f);
                            Prim.Make(PrimitiveType.Cylinder, transform, p + Vector3.up * h * 0.5f, new Vector3(0.5f, h * 0.5f, 0.5f), Prim.Hex("#575166"), smoothness: 0.1f);
                            if (i % 4 == 0) Prim.Make(PrimitiveType.Cube, transform, p + Vector3.up * (h * 0.6f) + new Vector3(0f, 0f, 0.28f), new Vector3(0.45f, h * 0.5f, 0.02f), Prim.Hex("#5A2E7A"));
                        }
                        else
                        {
                            Prim.Make(PrimitiveType.Cylinder, transform, p + Vector3.up * 0.55f, new Vector3(0.08f, 0.55f, 0.08f), Prim.Hex("#3B3328"));
                            Prim.Make(PrimitiveType.Sphere, transform, p + Vector3.up * 1.18f, Vector3.one * 0.22f, Prim.Hex("#FFB347") * 1.6f, smoothness: 0.9f);
                        }
                        break;
                    case 9:   // đỉnh tháp sấm: mỏm đá nhọn, cột thu sét, mây đen thấp
                        if (i % 3 == 0)
                        {
                            float h = R(1.5f, 3.2f);
                            Prim.Make(PrimitiveType.Cube, transform, p + Vector3.up * h * 0.45f, new Vector3(0.6f, h, 0.6f), Prim.Hex("#3F4656"), smoothness: 0.1f,
                                      rotation: Quaternion.Euler(R(-10f, 10f), R(0f, 90f), R(-10f, 10f)));
                        }
                        else if (i % 3 == 1)
                        {
                            Prim.Make(PrimitiveType.Cylinder, transform, p + Vector3.up * 1.1f, new Vector3(0.06f, 1.1f, 0.06f), Prim.Hex("#9AA3B5"), smoothness: 0.8f);
                            Prim.Make(PrimitiveType.Sphere, transform, p + Vector3.up * 2.25f, Vector3.one * 0.16f, Prim.Hex("#8FD8FF") * 1.8f, smoothness: 0.9f);
                        }
                        else Prim.Make(PrimitiveType.Sphere, transform, p * 1.15f + Vector3.up * R(3.5f, 5f), new Vector3(R(3f, 4.5f), 1.1f, R(2f, 3f)), Prim.Hex("#2E3344"), smoothness: 0f);
                        break;
                    default:   // hang pha lê: tinh thể
                    {
                        float h = R(0.8f, 2f);
                        Prim.Make(PrimitiveType.Cube, transform, p + Vector3.up * h * 0.45f, new Vector3(0.4f, h, 0.4f),
                                  Prim.Hex(i % 3 == 0 ? "#7FE3F0" : i % 3 == 1 ? "#B58CF2" : "#E3A6F5"), smoothness: 0.95f,
                                  rotation: Quaternion.Euler(R(-12f, 12f), R(0f, 90f), R(-15f, 15f)));
                        break;
                    }
                }
            }
            return null;
        }

        // màu sân theo vùng: sân ngoài, sân trong, nền đất, trời / vách
        public static readonly string[][] ThemeColors =
        {
            new[] { "#B9DB8A", "#A7CF77", "#8CC36A", "#CDEBF7" },   // 0 Đồi Cỏ Gió
            new[] { "#7D9A5E", "#6E8C52", "#4F6B3E", "#8E7BB5" },   // 1 Rừng Nấm
            new[] { "#CFE0E2", "#BCD3D7", "#9FC3C9", "#DDE8EE" },   // 2 Hồ Sương
            new[] { "#6B5751", "#5C4A45", "#4A3B37", "#E9967A" },   // 3 Núi Lửa
            new[] { "#5A4E7D", "#4C416B", "#3E3557", "#2B2547" },   // 4 Hang Pha Lê
            // Leo tháp (bãi tròn dựng bằng code)
            new[] { "#5E6B3A", "#55613A", "#3B4428", "#6B7A4E" },   // 5 Đầm Lầy Độc
            new[] { "#E8F1F7", "#DCE9F2", "#C3D6E3", "#D7E6F2" },   // 6 Đồng Tuyết
            new[] { "#E8C88A", "#E0BC78", "#C9A060", "#F6D9A0" },   // 7 Sa Mạc Cát
            new[] { "#4A4458", "#3E394B", "#2C2836", "#1E1B28" },   // 8 Thành Cổ Bóng Tối
            new[] { "#5D6576", "#4F5666", "#3A404D", "#2A3040" },   // 9 Đỉnh Tháp Sấm
        };

        /// <summary>
        /// Sân: theme -1 = đấu trường (cát + hàng rào gỗ); 0..4 = vùng Thám hiểm, mỗi vùng màu + đồ vật riêng.
        /// `lane` = Săn quái (Phase 9.3): nền là dải đường dài thay cho sân tròn, quái đi vào từ 2 bên.
        /// </summary>
        public static void Build(Transform transform, int theme, bool lane = false)
        {
            bool region = theme >= 0 && theme < ThemeColors.Length;
            string[] c = region ? ThemeColors[theme] : new[] { "#E3C88F", "#D9B877", "#8CC36A", "#BFE0F2" };
            if (lane)   // dải đường dài cho Săn quái
            {
                Prim.Make(PrimitiveType.Cube, transform, new Vector3(0f, -0.06f, 0f), new Vector3(19f, 0.05f, 3.4f), Prim.Hex(c[0]), smoothness: 0.05f);
                Prim.Make(PrimitiveType.Cube, transform, new Vector3(0f, -0.03f, 0f), new Vector3(18f, 0.03f, 2.4f), Prim.Hex(c[1]), smoothness: 0.05f);
            }
            else
            {
                Prim.Make(PrimitiveType.Cylinder, transform, new Vector3(0f, -0.05f, 0f), new Vector3(6.5f, 0.05f, 4f), Prim.Hex(c[0]), smoothness: 0.05f);
                Prim.Make(PrimitiveType.Cylinder, transform, new Vector3(0f, -0.02f, 0f), new Vector3(5.6f, 0.03f, 3.3f), Prim.Hex(c[1]), smoothness: 0.05f);
            }
            Prim.Make(PrimitiveType.Cube, transform, new Vector3(0f, -0.3f, 6f), new Vector3(40f, 0.5f, 20f), Prim.Hex(c[2]), smoothness: 0.05f);
            Prim.Make(PrimitiveType.Cube, transform, new Vector3(0f, 3f, 7f), new Vector3(40f, 8f, 0.2f), Prim.Hex(c[3]), smoothness: 0f);
            if (!region)
            {
                for (int i = -4; i <= 4; i++)   // hàng rào gỗ phía sau
                {
                    Prim.Make(PrimitiveType.Cylinder, transform, new Vector3(i * 1.2f, 0.45f, 2.6f), new Vector3(0.12f, 0.45f, 0.12f), Prim.Hex("#B9865A"));
                    if (i < 4) Prim.Make(PrimitiveType.Cube, transform, new Vector3(i * 1.2f + 0.6f, 0.65f, 2.6f), new Vector3(1.2f, 0.08f, 0.06f), Prim.Hex("#7A5236"));
                }
                return;
            }
            var rng = new System.Random(17 + theme);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            switch (theme)
            {
                case 0:   // đồi cỏ: 3 quả đồi xa + bụi cây + hoa
                    for (int i = 0; i < 3; i++)
                        Prim.Make(PrimitiveType.Sphere, transform, new Vector3(-7f + i * 7f, -0.5f, 6f), new Vector3(9f, 4.5f, 4f),
                                  Prim.Hex(i == 1 ? "#7FBF5A" : "#93CC6B"), smoothness: 0.05f);
                    for (int i = 0; i < 7; i++)
                    {
                        float x = R(-6f, 6f);
                        Prim.Make(PrimitiveType.Sphere, transform, new Vector3(x, 0.2f, R(2.6f, 4f)), Vector3.one * R(0.5f, 0.9f), Prim.Hex("#5FA84F"), smoothness: 0.1f);
                        Prim.Make(PrimitiveType.Sphere, transform, new Vector3(R(-5f, 5f), 0.05f, R(1.8f, 3f)), Vector3.one * 0.14f,
                                  Prim.Hex(i % 2 == 0 ? "#F7C6D9" : "#FFF1A8"));
                    }
                    break;
                case 1:   // rừng nấm: thân cây tối + nấm đỏ chấm trắng
                    for (int i = 0; i < 6; i++)
                        Prim.Make(PrimitiveType.Cylinder, transform, new Vector3(-7.5f + i * 3f, 2f, R(4.5f, 6f)), new Vector3(0.6f, 2.5f, 0.6f),
                                  Prim.Hex("#5B4636"));
                    for (int i = 0; i < 6; i++)
                    {
                        float x = (i < 3 ? -1f : 1f) * R(3.4f, 6f), z = R(2.4f, 4f), h = R(0.5f, 1.1f);
                        Prim.Make(PrimitiveType.Cylinder, transform, new Vector3(x, h * 0.5f, z), new Vector3(0.18f, h * 0.5f, 0.18f), Prim.Hex("#F3E6C4"));
                        Prim.Make(PrimitiveType.Sphere, transform, new Vector3(x, h, z), new Vector3(0.9f, 0.45f, 0.9f) * (0.6f + h * 0.5f),
                                  Prim.Hex(i % 2 == 0 ? "#D9443B" : "#B04BC0"), smoothness: 0.4f);
                        Prim.Make(PrimitiveType.Sphere, transform, new Vector3(x + 0.15f, h + 0.18f, z - 0.25f), Vector3.one * 0.12f, Color.white);
                    }
                    break;
                case 2:   // hồ sương: mặt hồ phía sau, cỏ lau, sương mờ
                    Prim.Make(PrimitiveType.Cylinder, transform, new Vector3(0f, -0.04f, 5f), new Vector3(18f, 0.02f, 5f), Prim.Hex("#7FB7D6"), smoothness: 0.9f);
                    for (int i = 0; i < 12; i++)
                        Prim.Make(PrimitiveType.Cylinder, transform, new Vector3(R(-7f, 7f), 0.45f, R(2.4f, 3f)), new Vector3(0.04f, R(0.35f, 0.6f), 0.04f),
                                  Prim.Hex("#8FA86E"));
                    for (int i = 0; i < 5; i++)
                        Prim.Make(PrimitiveType.Sphere, transform, new Vector3(-8f + i * 4f, R(0.6f, 1.2f), R(5.5f, 6.5f)), new Vector3(4f, 1.2f, 1.5f),
                                  Prim.Hex("#EEF3F6"), smoothness: 0f);
                    break;
                case 3:   // núi lửa: núi xa đỉnh lửa, vũng dung nham, đá
                    Prim.Make(PrimitiveType.Sphere, transform, new Vector3(2f, 1f, 6.5f), new Vector3(10f, 7f, 3f), Prim.Hex("#4A3B37"), smoothness: 0.05f);
                    Prim.Make(PrimitiveType.Sphere, transform, new Vector3(2f, 4.3f, 6.2f), new Vector3(2.2f, 0.8f, 1f), Prim.Hex("#FF7A2F"), smoothness: 0.9f);
                    for (int i = 0; i < 4; i++)
                        Prim.Make(PrimitiveType.Cylinder, transform, new Vector3((i % 2 == 0 ? -1f : 1f) * R(3.8f, 6f), -0.01f, R(2f, 3.6f)),
                                  new Vector3(R(0.9f, 1.6f), 0.01f, R(0.6f, 1f)), Prim.Hex("#FF8C2E"), smoothness: 0.9f);
                    for (int i = 0; i < 6; i++)
                        Prim.Make(PrimitiveType.Sphere, transform, new Vector3(R(-6.5f, 6.5f), 0.15f, R(2.6f, 4.2f)), new Vector3(R(0.5f, 1f), R(0.4f, 0.7f), R(0.5f, 0.9f)),
                                  Prim.Hex("#3A2E2B"), smoothness: 0.1f);
                    break;
                default:   // hang pha lê: tinh thể xanh / tím lấp lánh, nhũ đá
                    for (int i = 0; i < 9; i++)
                    {
                        float x = (i % 2 == 0 ? -1f : 1f) * R(3.2f, 7f), h = R(0.8f, 2f);
                        Prim.Make(PrimitiveType.Cube, transform, new Vector3(x, h * 0.45f, R(2.4f, 4.5f)), new Vector3(0.35f, h, 0.35f),
                                  Prim.Hex(i % 3 == 0 ? "#7FE3F0" : i % 3 == 1 ? "#B58CF2" : "#E3A6F5"), smoothness: 0.95f,
                                  rotation: Quaternion.Euler(R(-12f, 12f), R(0f, 90f), R(-15f, 15f)));
                    }
                    for (int i = 0; i < 6; i++)
                        Prim.Make(PrimitiveType.Capsule, transform, new Vector3(-7.5f + i * 3f, 6f, R(5f, 6.5f)), new Vector3(0.5f, R(1f, 1.8f), 0.5f),
                                  Prim.Hex("#463C66"));
                    break;
            }
        }
    }
}
