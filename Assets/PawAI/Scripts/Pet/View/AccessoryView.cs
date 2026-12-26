using PawAI.Core;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Pet.View
{
    /// <summary>
    /// Phụ kiện trên đầu thú (Phase 5.2), dựng bằng khối cơ bản, gắn vào <see cref="IPetAvatar.HeadAnchor"/>
    /// nên xoay / gật / lớn lên cùng đầu. Mọi kích thước tính theo bán kính đầu (r = 1), chạy được cho cả thú Gen 1 lẫn thú tạm.
    /// Chỉ là hình: đeo món nào do CosmeticsService quyết định.
    /// </summary>
    public static class AccessoryView
    {
        public const string NodeName = "PF_Accessory";

        /// <summary>Gắn phụ kiện lên đầu thú, gỡ món cũ nếu có. None = chỉ gỡ. Trả về gốc của phụ kiện (null nếu không gắn).</summary>
        public static Transform Attach(IPetAvatar avatar, AccessoryKind kind)
        {
            Transform head = avatar?.HeadAnchor;
            if (head == null) return null;
            Transform old = head.Find(NodeName);
            if (old != null)
            {
                old.name = NodeName + "_Old";   // Destroy chạy cuối frame: đổi tên để lần tìm sau không trúng món cũ
                Object.Destroy(old.gameObject);
            }
            if (kind == AccessoryKind.None) return null;
            Transform root = Prim.Group(head, NodeName);
            root.localRotation = Quaternion.identity;
            root.localScale = Vector3.one * Mathf.Max(0.01f, avatar.HeadRadius);
            HeadWear w = avatar.Wear;
            if (MountModel(root, kind, w)) return root;   // model ngoài Resources/Garden/Props/Acc_*
            switch (kind)
            {
                case AccessoryKind.Bow: BuildBow(root, w); break;
                case AccessoryKind.Beanie: BuildBeanie(root, w); break;
                case AccessoryKind.Scarf: BuildScarf(root); break;
                case AccessoryKind.Crown: BuildCrown(root, w); break;
            }
            return root;
        }

        /// <summary>
        /// Phụ kiện model ngoài (Acc_Bow / Acc_Beanie / Acc_Scarf / Acc_Crown): khung đầu bán kính 1, mặt trước +Z (hướng mặt bé), game co theo
        /// đầu thật rồi đặt đúng chỗ bản code đang đeo — nơ cài lệch phải đỉnh đầu, mũ / vương miện đặt đáy lên đầu, khăn quanh cổ dưới cằm.
        /// </summary>
        private static bool MountModel(Transform root, AccessoryKind kind, HeadWear w)
        {
            string slot = PropCatalog.AccessorySlot(kind);
            if (!PropModels.Has(slot)) return false;
            Transform at;
            switch (kind)
            {
                case AccessoryKind.Bow:
                    at = BowSpot(root, w);
                    break;
                case AccessoryKind.Beanie:
                    at = Prim.Group(root, "Beanie", new Vector3(0f, 0.35f, -0.05f));
                    at.localScale = BeanieFit(w);
                    break;
                case AccessoryKind.Scarf:
                    at = Prim.Group(root, "Scarf", new Vector3(0f, -0.95f, -0.25f));
                    at.localRotation = Quaternion.Euler(18f, 0f, 0f);
                    break;
                default:
                    at = CrownSpot(root, w, 0f);
                    break;
            }
            return PropModels.Mount(slot, at) != null;
        }

        /// <summary>
        /// Chỗ đội vương miện: vành dưới nằm trên lông, nghiêng theo chỏm đầu thật (đo ở <see cref="HeadWear"/>). `half` = tâm món cao hơn vành dưới bao nhiêu.
        /// Đặt theo bán kính đầu như trước thì có bé vành chìm trong lông, có bé lơ lửng.
        /// </summary>
        private static Transform CrownSpot(Transform root, HeadWear w, float half)
        {
            if (w == null)
            {
                Transform old = Prim.Group(root, "Crown", new Vector3(0f, 0.8f + half, 0f));
                old.localRotation = Quaternion.Euler(-6f, 0f, 10f);
                return old;
            }
            Vector3 up = V(w.CrownUp);
            Transform at = Prim.Group(root, "Crown", V(w.CrownAt) + up * (half + FurGap));
            at.localRotation = Quaternion.LookRotation(Vector3.Cross(Vector3.right, up), up) * Quaternion.Euler(0f, 0f, 4f);
            return at;
        }

        private static Transform BowSpot(Transform root, HeadWear w)
        {
            Transform bow = Prim.Group(root, "Bow", w != null ? V(w.BowAt) + V(w.BowUp) * (2f * FurGap) : new Vector3(0.52f, 0.86f, 0.1f));
            bow.localRotation = Quaternion.Euler(0f, 0f, -30f);
            return bow;
        }

        /// <summary>Mũ len co giãn theo sọ thật: rộng trùm hết trán, cao vừa chạm chỏm đầu; mép mũ giữ nguyên trên mắt.</summary>
        private static Vector3 BeanieFit(HeadWear w)
        {
            if (w == null) return Vector3.one;
            float wide = Mathf.Clamp((w.Skull + 0.04f) / 1.0f, 0.88f, 1.22f), high = Mathf.Clamp((w.CrownAt.Y + 0.42f - 0.4f) / 0.925f, 0.62f, 1.15f);
            return new Vector3(wide, high, wide);
        }

        /// <summary>Lớp lông dày chừng này (theo bán kính đầu): đồ đội nằm trên lông chứ không chìm vào.</summary>
        private const float FurGap = 0.05f;

        private static Vector3 V(System.Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);

        /// <summary>Nơ hồng đỏ cài lệch 1 bên đỉnh đầu.</summary>
        private static void BuildBow(Transform root, HeadWear w)
        {
            Color ribbon = Prim.Hex("#E8456B"), knot = Prim.Hex("#C7304F");
            Transform bow = BowSpot(root, w);
            bow.localScale = Vector3.one * 1.25f;
            Prim.Make(PrimitiveType.Sphere, bow, new Vector3(-0.25f, 0.02f, 0f), new Vector3(0.38f, 0.27f, 0.15f), ribbon, smoothness: 0.55f,
                      rotation: Quaternion.Euler(0f, 0f, 15f));
            Prim.Make(PrimitiveType.Sphere, bow, new Vector3(0.25f, 0.02f, 0f), new Vector3(0.38f, 0.27f, 0.15f), ribbon, smoothness: 0.55f,
                      rotation: Quaternion.Euler(0f, 0f, -15f));
            Prim.Make(PrimitiveType.Sphere, bow, Vector3.zero, new Vector3(0.2f, 0.2f, 0.19f), knot, smoothness: 0.55f);
            Prim.Make(PrimitiveType.Cube, bow, new Vector3(-0.08f, -0.17f, 0f), new Vector3(0.08f, 0.2f, 0.04f), ribbon,
                      rotation: Quaternion.Euler(0f, 0f, 18f));
            Prim.Make(PrimitiveType.Cube, bow, new Vector3(0.08f, -0.17f, 0f), new Vector3(0.08f, 0.2f, 0.04f), ribbon,
                      rotation: Quaternion.Euler(0f, 0f, -18f));
        }

        /// <summary>Mũ len xanh có viền gập + quả bông trắng. Mép mũ nằm trên mắt.</summary>
        private static void BuildBeanie(Transform head, HeadWear w)
        {
            Transform root = Prim.Group(head, "Beanie", new Vector3(0f, 0.4f, -0.04f));
            root.localScale = BeanieFit(w);
            Color knit = Prim.Hex("#4A90D9"), rim = Prim.Hex("#3A78BE"), pom = Prim.Hex("#F5F0E6");
            Prim.Make(PrimitiveType.Sphere, root, new Vector3(0f, 0.2f, -0.02f), new Vector3(2.06f, 1.45f, 2.06f), knit, smoothness: 0.05f);
            Prim.Make(PrimitiveType.Cylinder, root, Vector3.zero, new Vector3(2.1f, 0.07f, 2.1f), rim, smoothness: 0.05f);
            Prim.Make(PrimitiveType.Sphere, root, new Vector3(0f, 0.98f, -0.06f), new Vector3(0.44f / root.localScale.x, 0.44f / root.localScale.y, 0.44f / root.localScale.z), pom, smoothness: 0.02f);
        }

        /// <summary>Khăn quàng sọc đỏ kem quanh cổ (dưới cằm), có 1 đuôi khăn thả trước ngực.</summary>
        private static void BuildScarf(Transform root)
        {
            Color red = Prim.Hex("#D9483B"), cream = Prim.Hex("#FFF4E6");
            Transform ring = Prim.Group(root, "Scarf", new Vector3(0f, -0.86f, -0.3f));
            ring.localRotation = Quaternion.Euler(18f, 0f, 0f);   // trước thấp hơn sau, ôm theo cổ
            const int n = 14;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                Prim.Make(PrimitiveType.Sphere, ring, new Vector3(Mathf.Cos(a) * 0.62f, 0f, Mathf.Sin(a) * 0.62f), new Vector3(0.44f, 0.38f, 0.44f),
                          (i / 2) % 2 == 0 ? red : cream, smoothness: 0.05f);
            }
            Prim.Make(PrimitiveType.Sphere, ring, new Vector3(0.32f, -0.3f, 0.6f), new Vector3(0.34f, 0.42f, 0.2f), red, smoothness: 0.05f);
            Prim.Make(PrimitiveType.Sphere, ring, new Vector3(0.38f, -0.62f, 0.62f), new Vector3(0.3f, 0.36f, 0.18f), cream, smoothness: 0.05f);
        }

        /// <summary>Vương miện vàng: vòng 12 mảnh + 6 chóp hình thoi có hạt ngọc, đội hơi lệch.</summary>
        private static void BuildCrown(Transform root, HeadWear w)
        {
            Color gold = Prim.Hex("#F2C84B"), ruby = Prim.Hex("#E2463F"), sapphire = Prim.Hex("#3D7BD9");
            Transform crown = CrownSpot(root, w, 0.1f);
            const int n = 12;
            for (int i = 0; i < n; i++)
            {
                float deg = i * 360f / n, a = deg * Mathf.Deg2Rad;
                var pos = new Vector3(Mathf.Sin(a) * 0.46f, 0f, Mathf.Cos(a) * 0.46f);
                Prim.Make(PrimitiveType.Cube, crown, pos, new Vector3(0.26f, 0.2f, 0.06f), gold, smoothness: 0.85f,
                          rotation: Quaternion.Euler(0f, deg, 0f));
                if (i % 2 != 0) continue;   // 6 chóp
                Prim.Make(PrimitiveType.Cube, crown, pos + Vector3.up * 0.16f, new Vector3(0.13f, 0.13f, 0.05f), gold, smoothness: 0.85f,
                          rotation: Quaternion.Euler(0f, deg, 45f));
                Prim.Make(PrimitiveType.Sphere, crown, pos + Vector3.up * 0.3f, Vector3.one * 0.08f, i % 4 == 0 ? ruby : sapphire,
                          smoothness: 0.9f);
            }
            Prim.Make(PrimitiveType.Sphere, crown, new Vector3(0f, 0f, 0.49f), new Vector3(0.13f, 0.13f, 0.07f), ruby, smoothness: 0.9f);
        }
    }
}
