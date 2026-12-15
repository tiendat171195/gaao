using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.View;
using UnityEngine;

namespace PawAI.Walk.View
{
    /// <summary>Hình bạn thú gặp trên đường (vịt con tách riêng vịt mẹ vì nhỏ hơn và khác màu).</summary>
    public enum CritterLook { Rabbit = 0, Duck = 1, Duckling = 2, Squirrel = 3, Frog = 4, Fish = 5, Deer = 6 }

    /// <summary>
    /// Dựng bạn thú + kỷ vật cho màn đi dạo. Có model ngoài (Resources/Garden/Models/Critter_*, gen trên Hunyuan theo
    /// Docs/WALK_MODELS_TODO.md) thì dùng model, tự co về đúng cỡ, chân chạm đất; chưa có thì dựng khối tròn tạm dễ thương.
    /// Gốc của bạn thú = giữa 2 chân trên mặt đất (cá: giữa thân), đầu hướng +Z. Bạn thú để tĩnh, <see cref="WalkMomentView"/> làm nhún, nhảy, bơi.
    /// </summary>
    public static class WalkCritters
    {
        private static readonly string[] Slots =
        {
            "Critter_Rabbit", "Critter_Duck", "Critter_Duckling", "Critter_Squirrel", "Critter_Frog", "Critter_Fish", "Critter_Deer",
        };

        /// <summary>Chiều cao (cá: chiều dài) của từng bạn thú, mét. Mèo con cao khoảng 0,5 m.</summary>
        private static readonly float[] Sizes = { 0.32f, 0.34f, 0.15f, 0.3f, 0.1f, 0.2f, 1.25f };

        public static string Slot(CritterLook c) => Slots[(int)c];

        public static float Size(CritterLook c) => Sizes[(int)c];

        /// <summary>Dựng 1 bạn thú. Trả về gốc; con "Body" bên trong là phần để nhún / nghiêng.</summary>
        public static Transform Make(CritterLook c, Transform parent, string name = null)
        {
            Transform root = Prim.Group(parent, name ?? c.ToString());
            Transform body = Prim.Group(root, "Body");
            GameObject prefab = SceneryModels.Prefab(Slot(c));
            if (prefab == null || !Mount(c, prefab, body)) Placeholder(c, body);
            return root;
        }

        /// <summary>Model ngoài: đặt ở gốc toạ độ, đo khung bao, co về đúng cỡ, dời cho chân chạm đất (cá: tâm ở gốc).</summary>
        private static bool Mount(CritterLook c, GameObject prefab, Transform body)
        {
            var fit = new GameObject("Fit").transform;
            GameObject go = Object.Instantiate(prefab, fit);
            go.name = prefab.name;
            ModelTextures.Fill(go, prefab.name);
            SceneryModels.Prepare(go, true);
            Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0)
            {
                Object.Destroy(fit.gameObject);
                return false;
            }
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            float measured = c == CritterLook.Fish ? Mathf.Max(b.size.x, b.size.z) : b.size.y;
            float k = measured > 1e-4f ? Size(c) / measured : 1f;
            Vector3 anchor = c == CritterLook.Fish ? b.center : new Vector3(b.center.x, b.min.y, b.center.z);
            go.transform.position -= anchor;
            fit.localScale = Vector3.one * k;
            fit.SetParent(body, false);
            return true;
        }

        // ------------------------------------------------------------------ khối tạm

        private static readonly Color Ink = Prim.Hex("#2A2220");

        private static void Placeholder(CritterLook c, Transform b)
        {
            switch (c)
            {
                case CritterLook.Rabbit: Rabbit(b); break;
                case CritterLook.Duck: Duck(b, 1f, Prim.Hex("#8C6A4A"), Prim.Hex("#6E5038"), Prim.Hex("#7A5A40")); break;
                case CritterLook.Duckling: Duck(b, 0.46f, Prim.Hex("#F6D85A"), Prim.Hex("#EBC64A"), Prim.Hex("#F8DE6A")); break;
                case CritterLook.Squirrel: Squirrel(b); break;
                case CritterLook.Frog: Frog(b); break;
                case CritterLook.Fish: Fish(b); break;
                case CritterLook.Deer: Deer(b); break;
            }
        }

        private static void S(Transform p, Vector3 at, Vector3 scale, Color col, Quaternion? rot = null, PrimitiveType t = PrimitiveType.Sphere) =>
            Prim.Make(t, p, at, scale, col, false, 0.25f, rot);

        private static void Eyes(Transform p, float x, float y, float z, float size)
        {
            S(p, new Vector3(-x, y, z), Vector3.one * size, Ink);
            S(p, new Vector3(x, y, z), Vector3.one * size, Ink);
            Color glint = Color.white;   // đốm sáng trong mắt: nhìn "sống" hơn
            S(p, new Vector3(-x + size * 0.18f, y + size * 0.22f, z + size * 0.35f), Vector3.one * size * 0.35f, glint);
            S(p, new Vector3(x + size * 0.18f, y + size * 0.22f, z + size * 0.35f), Vector3.one * size * 0.35f, glint);
        }

        private static void Rabbit(Transform b)
        {
            Color fur = Prim.Hex("#C9A27E"), pale = Prim.Hex("#F4EEE6"), ear = Prim.Hex("#E8B4B0");
            S(b, new Vector3(0f, 0.12f, -0.01f), new Vector3(0.2f, 0.2f, 0.26f), fur);
            S(b, new Vector3(0f, 0.1f, 0.05f), new Vector3(0.13f, 0.14f, 0.14f), pale);
            S(b, new Vector3(0f, 0.235f, 0.1f), new Vector3(0.15f, 0.14f, 0.15f), fur);
            for (int side = -1; side <= 1; side += 2)
            {
                Quaternion r = Quaternion.Euler(-12f, 0f, side * -10f);
                S(b, new Vector3(side * 0.035f, 0.345f, 0.075f), new Vector3(0.036f, 0.075f, 0.024f), fur, r, PrimitiveType.Capsule);
                S(b, new Vector3(side * 0.035f, 0.35f, 0.087f), new Vector3(0.02f, 0.058f, 0.01f), ear, r, PrimitiveType.Capsule);
                S(b, new Vector3(side * 0.045f, 0.02f, 0.09f), new Vector3(0.04f, 0.03f, 0.06f), pale);
                S(b, new Vector3(side * 0.075f, 0.05f, -0.06f), new Vector3(0.06f, 0.06f, 0.11f), fur);
            }
            Eyes(b, 0.045f, 0.255f, 0.16f, 0.026f);
            S(b, new Vector3(0f, 0.226f, 0.177f), new Vector3(0.018f, 0.013f, 0.012f), ear);
            S(b, new Vector3(0f, 0.14f, -0.14f), Vector3.one * 0.075f, pale);
        }

        private static void Duck(Transform b, float k, Color body, Color wing, Color head)
        {
            Color beak = Prim.Hex("#F0A030");
            S(b, new Vector3(0f, 0.13f, 0f) * k, new Vector3(0.22f, 0.18f, 0.32f) * k, body);
            S(b, new Vector3(0f, 0.17f, -0.15f) * k, new Vector3(0.08f, 0.05f, 0.11f) * k, wing, Quaternion.Euler(-25f, 0f, 0f));
            for (int side = -1; side <= 1; side += 2)
            {
                S(b, new Vector3(side * 0.09f, 0.145f, -0.02f) * k, new Vector3(0.06f, 0.11f, 0.22f) * k, wing);
                S(b, new Vector3(side * 0.05f, 0.012f, 0.03f) * k, new Vector3(0.05f, 0.015f, 0.065f) * k, beak);
            }
            S(b, new Vector3(0f, 0.27f, 0.12f) * k, Vector3.one * 0.13f * k, head);
            S(b, new Vector3(0f, 0.25f, 0.195f) * k, new Vector3(0.06f, 0.025f, 0.08f) * k, beak);
            Eyes(b, 0.042f * k, 0.29f * k, 0.165f * k, 0.022f * k);
        }

        private static void Squirrel(Transform b)
        {
            Color fur = Prim.Hex("#B5653A"), pale = Prim.Hex("#F0D9B5");
            S(b, new Vector3(0f, 0.1f, 0f), new Vector3(0.13f, 0.17f, 0.13f), fur);
            S(b, new Vector3(0f, 0.1f, 0.035f), new Vector3(0.09f, 0.13f, 0.08f), pale);
            S(b, new Vector3(0f, 0.22f, 0.03f), Vector3.one * 0.11f, fur);
            S(b, new Vector3(0f, 0.205f, 0.075f), new Vector3(0.05f, 0.04f, 0.04f), pale);
            for (int side = -1; side <= 1; side += 2)
            {
                S(b, new Vector3(side * 0.032f, 0.285f, 0.015f), new Vector3(0.022f, 0.04f, 0.016f), fur, Quaternion.Euler(0f, 0f, side * -12f), PrimitiveType.Capsule);
                S(b, new Vector3(side * 0.04f, 0.015f, 0.04f), new Vector3(0.035f, 0.025f, 0.055f), fur);
            }
            Eyes(b, 0.032f, 0.232f, 0.072f, 0.02f);
            S(b, new Vector3(0f, 0.14f, 0.075f), new Vector3(0.05f, 0.04f, 0.04f), fur);   // 2 tay chụm trước ngực
            // đuôi xù cong lên sau lưng
            S(b, new Vector3(0f, 0.07f, -0.09f), Vector3.one * 0.09f, fur);
            S(b, new Vector3(0f, 0.16f, -0.125f), new Vector3(0.1f, 0.11f, 0.1f), fur);
            S(b, new Vector3(0f, 0.255f, -0.1f), new Vector3(0.09f, 0.09f, 0.085f), fur);
            S(b, new Vector3(0f, 0.3f, -0.06f), Vector3.one * 0.05f, pale);
        }

        private static void Frog(Transform b)
        {
            Color skin = Prim.Hex("#6DBE5A"), pale = Prim.Hex("#CFE8A0");
            S(b, new Vector3(0f, 0.045f, 0f), new Vector3(0.14f, 0.08f, 0.14f), skin);
            S(b, new Vector3(0f, 0.036f, 0.025f), new Vector3(0.11f, 0.06f, 0.11f), pale);
            for (int side = -1; side <= 1; side += 2)
            {
                S(b, new Vector3(side * 0.035f, 0.082f, 0.035f), Vector3.one * 0.042f, skin);
                S(b, new Vector3(side * 0.035f, 0.088f, 0.052f), Vector3.one * 0.02f, Ink);
                S(b, new Vector3(side * 0.065f, 0.02f, -0.03f), new Vector3(0.05f, 0.03f, 0.075f), skin);
                S(b, new Vector3(side * 0.04f, 0.012f, 0.06f), new Vector3(0.025f, 0.015f, 0.03f), skin);
            }
        }

        private static void Fish(Transform b)
        {
            Color skin = Prim.Hex("#E8945A"), fin = Prim.Hex("#F2C28A");
            S(b, Vector3.zero, new Vector3(0.05f, 0.07f, 0.18f), skin);
            S(b, new Vector3(0f, 0f, -0.11f), new Vector3(0.012f, 0.065f, 0.05f), fin);
            S(b, new Vector3(0f, 0.04f, 0f), new Vector3(0.01f, 0.03f, 0.06f), fin);
            Eyes(b, 0.022f, 0.012f, 0.055f, 0.013f);
        }

        private static void Deer(Transform b)
        {
            Color fur = Prim.Hex("#B8865A"), pale = Prim.Hex("#F3E8D8"), dark = Prim.Hex("#4A3628");
            S(b, new Vector3(0f, 0.72f, 0f), new Vector3(0.28f, 0.3f, 0.28f), fur, Quaternion.Euler(90f, 0f, 0f), PrimitiveType.Capsule);
            S(b, new Vector3(0f, 0.66f, 0.02f), new Vector3(0.2f, 0.16f, 0.4f), pale);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    S(b, new Vector3(x * 0.08f, 0.3f, z * 0.2f), new Vector3(0.045f, 0.3f, 0.045f), fur, null, PrimitiveType.Cylinder);
                    S(b, new Vector3(x * 0.08f, 0.02f, z * 0.2f), new Vector3(0.05f, 0.035f, 0.05f), dark);
                }
            S(b, new Vector3(0f, 0.95f, 0.22f), new Vector3(0.1f, 0.18f, 0.1f), fur, Quaternion.Euler(25f, 0f, 0f), PrimitiveType.Capsule);
            S(b, new Vector3(0f, 1.12f, 0.3f), new Vector3(0.15f, 0.15f, 0.2f), fur);
            S(b, new Vector3(0f, 1.08f, 0.4f), new Vector3(0.08f, 0.07f, 0.1f), pale);
            S(b, new Vector3(0f, 1.09f, 0.45f), Vector3.one * 0.025f, dark);
            for (int side = -1; side <= 1; side += 2)
                S(b, new Vector3(side * 0.085f, 1.2f, 0.26f), new Vector3(0.04f, 0.1f, 0.025f), fur, Quaternion.Euler(0f, 0f, side * -45f));
            Eyes(b, 0.06f, 1.14f, 0.365f, 0.028f);
            S(b, new Vector3(0f, 0.82f, -0.3f), Vector3.one * 0.07f, pale);
            float[] spots = { -0.08f, 0.04f, 0.15f, -0.18f, 0.1f };
            for (int i = 0; i < spots.Length; i++)
                S(b, new Vector3((i % 2 == 0 ? 1 : -1) * 0.07f, 0.86f, spots[i]), Vector3.one * 0.035f, pale);
        }

        // ------------------------------------------------------------------ kỷ vật bé ngậm về

        /// <summary>Món kỷ vật nhỏ (khoảng 5 cm) bé ngậm ở miệng tới cuối chuyến. Gốc ở giữa món.</summary>
        public static Transform Keepsake(int k, Transform parent)
        {
            Transform t = Prim.Group(parent, "Keepsake");
            switch ((WalkKeepsake)k)
            {
                case WalkKeepsake.MapleLeaf:
                    S(t, Vector3.zero, new Vector3(0.07f, 0.006f, 0.06f), Prim.Hex("#D9502E"));
                    S(t, new Vector3(0f, 0f, -0.04f), new Vector3(0.004f, 0.004f, 0.03f), Prim.Hex("#8A3A22"), null, PrimitiveType.Cube);
                    break;
                case WalkKeepsake.PineNeedle:
                    S(t, Vector3.zero, new Vector3(0.006f, 0.006f, 0.08f), Prim.Hex("#4F7A3A"), Quaternion.Euler(0f, 20f, 0f), PrimitiveType.Cube);
                    S(t, Vector3.zero, new Vector3(0.006f, 0.006f, 0.08f), Prim.Hex("#5C8A44"), Quaternion.Euler(0f, -20f, 0f), PrimitiveType.Cube);
                    break;
                case WalkKeepsake.RoundPebble:
                    S(t, Vector3.zero, new Vector3(0.045f, 0.03f, 0.04f), Prim.Hex("#8F8A84"));
                    break;
                case WalkKeepsake.WhitePebble:
                    S(t, Vector3.zero, new Vector3(0.04f, 0.028f, 0.035f), Prim.Hex("#F1EEE8"));
                    break;
                case WalkKeepsake.DuckFeather:
                    S(t, Vector3.zero, new Vector3(0.025f, 0.006f, 0.08f), Prim.Hex("#9C7A5A"));
                    S(t, new Vector3(0f, 0.002f, -0.005f), new Vector3(0.003f, 0.003f, 0.085f), Prim.Hex("#E8DCCB"), null, PrimitiveType.Cube);
                    break;
                case WalkKeepsake.Pinecone:
                    S(t, Vector3.zero, new Vector3(0.04f, 0.035f, 0.04f), Prim.Hex("#7A5232"), Quaternion.Euler(90f, 0f, 0f), PrimitiveType.Capsule);
                    break;
                case WalkKeepsake.DryDandelion:
                    S(t, new Vector3(0f, 0f, -0.02f), new Vector3(0.004f, 0.004f, 0.05f), Prim.Hex("#7FA35A"), null, PrimitiveType.Cube);
                    S(t, new Vector3(0f, 0f, 0.015f), Vector3.one * 0.04f, Prim.Hex("#F7F5EE"));
                    break;
                case WalkKeepsake.SnailShell:
                    S(t, Vector3.zero, new Vector3(0.035f, 0.035f, 0.03f), Prim.Hex("#C9A57A"));
                    S(t, new Vector3(0.008f, 0.006f, 0.008f), Vector3.one * 0.018f, Prim.Hex("#E3CBA6"));
                    break;
                case WalkKeepsake.PressedFlower:
                    S(t, new Vector3(0f, 0f, -0.025f), new Vector3(0.004f, 0.004f, 0.05f), Prim.Hex("#6E9A4E"), null, PrimitiveType.Cube);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 72f * Mathf.Deg2Rad;
                        S(t, new Vector3(Mathf.Cos(a) * 0.012f, 0f, 0.012f + Mathf.Sin(a) * 0.012f), new Vector3(0.016f, 0.004f, 0.016f), Prim.Hex("#F2A7C3"));
                    }
                    S(t, new Vector3(0f, 0.002f, 0.012f), Vector3.one * 0.01f, Prim.Hex("#F6D24A"));
                    break;
                case WalkKeepsake.WillowTwig:
                    S(t, Vector3.zero, new Vector3(0.006f, 0.006f, 0.09f), Prim.Hex("#7A6040"), null, PrimitiveType.Cube);
                    S(t, new Vector3(0.008f, 0f, 0.02f), new Vector3(0.012f, 0.003f, 0.03f), Prim.Hex("#9CC46A"));
                    break;
                case WalkKeepsake.Acorn:
                    S(t, new Vector3(0f, 0f, -0.004f), new Vector3(0.03f, 0.03f, 0.036f), Prim.Hex("#A8753E"));
                    S(t, new Vector3(0f, 0f, 0.012f), new Vector3(0.033f, 0.02f, 0.02f), Prim.Hex("#6A4A2A"));
                    break;
                case WalkKeepsake.GlowStone:
                    S(t, Vector3.zero, new Vector3(0.035f, 0.03f, 0.035f), Prim.Hex("#BFE4FF"));
                    break;
                default:
                    S(t, Vector3.zero, Vector3.one * 0.03f, Prim.Hex("#C8C0B0"));
                    break;
            }
            return t;
        }
    }
}
