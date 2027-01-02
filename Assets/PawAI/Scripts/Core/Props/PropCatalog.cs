using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Core
{
    /// <summary>Game khớp cạnh nào của model ngoài với cỡ chuẩn của ô (co đều 3 trục theo cạnh đó).</summary>
    public enum PropFit
    {
        /// <summary>Theo bề cao (món đứng: hình nộm, cổng, hòm thư, quầy...).</summary>
        Height = 0,

        /// <summary>Theo bề ngang lớn nhất trên mặt đất, max(X, Z) (món dẹt: ổ ngủ, khay, luống rau, giỏ).</summary>
        Width = 1,

        /// <summary>Theo cạnh dài nhất (món nhỏ cầm tay: quả, bóng, bánh, phụ kiện).</summary>
        Longest = 2,
    }

    /// <summary>Gốc của món: đáy chạm đất (món đặt trong vườn) hay tâm khối (món cầm tay / bay / đội trên đầu).</summary>
    public enum PropPivot { Bottom = 0, Center = 1 }

    /// <summary>Nhóm đồ (bảng DEV, tài liệu, bóng đổ).</summary>
    public enum PropGroup { Zone = 0, Care = 1, Food = 2, Toy = 3, Accessory = 4, Decor = 5, Walk = 6, Shop = 7 }

    /// <summary>
    /// 1 ô model ngoài cho đồ vật (không phải thú, không phải ô cảnh vật của SceneryCatalog): có file Resources/Garden/Props/&lt;Name&gt; (FBX / GLB / prefab)
    /// thì game đặt model đó thay cho bản dựng bằng code. Game tự co cỡ, đặt gốc, (nếu cần) xoay 90° cho đúng chiều dài, nên model từ tool AI
    /// thả vào là dùng được. Quy ước file: trục Y lên, mặt trước nhìn +Z của Unity (như Meshy / glTF xuất ra; Blender: −Y) —
    /// game tự quay đồ trong vườn 180° cho mặt trước nhìn về camera (−Z), phụ kiện giữ nguyên (+Z = hướng mặt bé).
    /// </summary>
    public sealed class PropSlot
    {
        public readonly string Name;
        public readonly string Title;
        public readonly PropGroup Group;
        public readonly PropFit Fit;
        public readonly PropPivot Pivot;

        /// <summary>Cỡ gần đúng của bản code (m: X rộng, Y cao, Z sâu). Cạnh theo <see cref="Fit"/> là cỡ game co model về.</summary>
        public readonly Vector3 Size;

        public readonly int TriBudget;

        /// <summary>Trục dài của món trong game (luống rau dọc Z, ghế dọc X): model nằm sai trục thì game xoay 90°. null = không quan tâm.</summary>
        public readonly char? LongAxis;

        /// <summary>Phần chuyển động / tô màu model nên tách thành object con có đúng tên này (không có thì game bỏ qua, dùng bản code nếu có).</summary>
        public readonly string[] Parts;

        /// <summary>
        /// Model dựng đúng mét, đúng gốc trong Blender (Tools/Blender/garden_build.py): file có khung bao khớp cỡ chuẩn thì game giữ nguyên gốc của file
        /// (phần chôn dưới đất nằm dưới đất, cây leo / chậu cây dựng bằng code khớp đúng khung). File khác cỡ (model AI thả vào thay) vẫn tự khớp như mọi ô.
        /// </summary>
        public bool Exact { get; private set; }

        public PropSlot InMeters()
        {
            Exact = true;
            return this;
        }

        public PropSlot(string name, string title, PropGroup group, PropFit fit, PropPivot pivot, Vector3 size, int triBudget,
                        char? longAxis = null, params string[] parts)
        {
            Name = name;
            Title = title;
            Group = group;
            Fit = fit;
            Pivot = pivot;
            Size = size;
            TriBudget = triBudget;
            LongAxis = longAxis;
            Parts = parts ?? Array.Empty<string>();
        }

        /// <summary>Cỡ đích (m) của cạnh game khớp.</summary>
        public float Target => Measure(Size, Fit);

        /// <summary>Mặt trước của món trong game nhìn về camera (−Z) → game quay file 180°. Phụ kiện: false (đầu bé nhìn +Z).</summary>
        public bool FaceCamera => Group != PropGroup.Accessory;

        /// <summary>Cạnh đo theo kiểu khớp.</summary>
        public static float Measure(Vector3 size, PropFit fit) =>
            fit == PropFit.Height ? size.Y : fit == PropFit.Width ? Math.Max(size.X, size.Z) : Math.Max(size.X, Math.Max(size.Y, size.Z));

        /// <summary>Khung bao chuẩn quanh gốc (đáy ở y = 0 hoặc tâm ở gốc) — khuôn cho lệnh Blender garden_slots.py fit.</summary>
        public Vector3 Min => Pivot == PropPivot.Bottom ? new Vector3(-Size.X * 0.5f, 0f, -Size.Z * 0.5f) : -Size * 0.5f;

        public Vector3 Max => Pivot == PropPivot.Bottom ? new Vector3(Size.X * 0.5f, Size.Y, Size.Z * 0.5f) : Size * 0.5f;
    }

    /// <summary>Kết quả tự khớp 1 model ngoài: xoay, co, dời để vừa ô. Áp theo thứ tự: xoay quanh Y → co đều → dời.</summary>
    public struct PropFitResult
    {
        public int Yaw;          // góc quay quanh Y game đặt cho file (0 / 90 / 180 / 270, độ, theo Quaternion.Euler của Unity)
        public bool Turn90;      // có thêm 90° vì trục dài sai
        public float Scale;      // co đều
        public Vector3 Offset;   // dời sau khi co (khung món)
        public Vector3 Min, Max; // khung bao sau khi khớp (khung món)
        public bool TrisOk;
        public bool UnitSuspect; // phải co quá 30 lần / còn 1/30: có thể sai đơn vị (cm / mm)
        public bool LyingSuspect;   // món đứng mà model đang nằm (bề ngang sau khi co quá 3 lần chuẩn)

        public Vector3 Size => Max - Min;
        public bool Ok => TrisOk && !LyingSuspect;
    }

    /// <summary>
    /// Danh mục ô model đồ vật (C# thuần, test được): ổ ngủ, khay, quầy, hòm thư, hình nộm, cổng, biển, gốc cây sổ tay, luống rau, giỏ, nồi,
    /// quả, món ăn, đồ chơi, phụ kiện, đồ trang trí. Tên ô = tên file trong Docs/MODEL_GEN_PLAN.md. Mỗi ô có thể có thêm kiểu &lt;Tên&gt;_2.._4.
    /// </summary>
    public static class PropCatalog
    {
        /// <summary>Thư mục trong Resources (file: Assets/PawAI/Resources/Garden/Props/&lt;Tên&gt;.fbx).</summary>
        public const string Folder = "Garden/Props/";

        public const int MaxVariants = 4;

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static readonly PropSlot[] Slots =
        {
            // ---- khu chơi trong vườn
            new PropSlot("Zone_Bed", "Ổ ngủ", PropGroup.Zone, PropFit.Width, PropPivot.Bottom, V(2.5f, 0.35f, 2.5f), 3000),
            new PropSlot("FoodTray", "Khay đồ ăn (rỗng, món chọn đặt vào lòng khay)", PropGroup.Zone, PropFit.Width, PropPivot.Bottom, V(1.1f, 0.17f, 1.1f), 1500),
            new PropSlot("Zone_Shop", "Quầy hàng", PropGroup.Zone, PropFit.Height, PropPivot.Bottom, V(2.2f, 2.6f, 1.25f), 6000, 'X'),
            new PropSlot("Mailbox", "Hòm thư", PropGroup.Zone, PropFit.Height, PropPivot.Bottom, V(0.5f, 1.3f, 0.75f), 1500, null, "Flag"),
            new PropSlot("Dummy_0", "Hình nộm (Dễ; Thường / Khó dùng chung nếu thiếu Dummy_1 / Dummy_2)", PropGroup.Zone, PropFit.Height,
                         PropPivot.Bottom, V(0.6f, 2.05f, 0.6f), 3000, null, "Tint"),
            new PropSlot("Dummy_1", "Hình nộm Thường (riêng, không bắt buộc)", PropGroup.Zone, PropFit.Height, PropPivot.Bottom, V(0.6f, 2.05f, 0.6f), 3000),
            new PropSlot("Dummy_2", "Hình nộm Khó (riêng, không bắt buộc)", PropGroup.Zone, PropFit.Height, PropPivot.Bottom, V(0.6f, 2.05f, 0.6f), 3000),
            new PropSlot("ArenaGate", "Cổng đấu trường", PropGroup.Zone, PropFit.Height, PropPivot.Bottom, V(3.2f, 2.6f, 0.4f), 3000, 'X'),
            new PropSlot("AdventureSign", "Biển Thám hiểm", PropGroup.Zone, PropFit.Height, PropPivot.Bottom, V(1.6f, 1.9f, 0.5f), 2000),
            new PropSlot("NotebookStump", "Gốc cây đặt sổ tay", PropGroup.Zone, PropFit.Width, PropPivot.Bottom, V(0.68f, 0.48f, 0.67f), 1500).InMeters(),
            new PropSlot("Garden_SandCorner", "Đá + cào tre của góc cát đi vệ sinh (cào tách Rake; mặt cát do SandBed dựng trong game)", PropGroup.Zone, PropFit.Width, PropPivot.Bottom,
                         V(2.3f, 0.39f, 1.49f), 3600, null, "Rake").InMeters(),
            new PropSlot("Prop_TreasureChest", "Rương kho báu (nắp tách Lid, gốc ở bản lề)", PropGroup.Zone, PropFit.Width, PropPivot.Bottom, V(0.46f, 0.31f, 0.31f), 2500,
                         null, "Lid").InMeters(),
            new PropSlot("FarmBed", "Luống rau (sống luống dài, 3 luống dùng chung; game giãn về đúng cỡ luống)", PropGroup.Zone, PropFit.Width, PropPivot.Bottom,
                         V(3.3f, 0.18f, 0.8f), 1500, 'X'),
            new PropSlot("GiftBox", "Hộp quà bạn bè (phần nắp + nơ tách tên Lid, bật lên khi mở)", PropGroup.Zone, PropFit.Height, PropPivot.Bottom,
                         V(0.42f, 0.5f, 0.42f), 2000, null, "Lid"),

            // ---- đồ chăm bé đặt trong vườn
            new PropSlot("Prop_FruitBasket", "Giỏ quả", PropGroup.Care, PropFit.Width, PropPivot.Bottom, V(0.6f, 0.52f, 0.6f), 1500),
            new PropSlot("Prop_CookPot", "Nồi nấu nhỏ", PropGroup.Care, PropFit.Width, PropPivot.Bottom, V(0.34f, 0.27f, 0.32f), 1500),
            new PropSlot("Prop_Egg", "Quả trứng (cảnh nở bé lần đầu + trứng sau khi bé mất; vỏ trắng kem, đốm tô màu lông bằng code)",
                         PropGroup.Care, PropFit.Height, PropPivot.Bottom, V(0.44f, 0.56f, 0.44f), 2000),
            // cây trên luống theo giai đoạn (18/12): mỗi cây có ụ đất nhỏ ở gốc, game cắm vào sống luống
            new PropSlot("Crop_Seeds", "Hốc vừa gieo hạt", PropGroup.Care, PropFit.Width, PropPivot.Bottom, V(0.3f, 0.08f, 0.3f), 1200),
            new PropSlot("Crop_Sprout", "Mầm 2 lá", PropGroup.Care, PropFit.Width, PropPivot.Bottom, V(0.26f, 0.22f, 0.26f), 800),
            new PropSlot("Crop_Strawberry", "Cây dâu đang lớn (có hoa)", PropGroup.Care, PropFit.Width, PropPivot.Bottom, V(0.42f, 0.3f, 0.42f), 1500),
            new PropSlot("Crop_Strawberry_Ripe", "Cây dâu chín", PropGroup.Care, PropFit.Width, PropPivot.Bottom, V(0.44f, 0.3f, 0.44f), 2500),
            new PropSlot("Crop_Carrot", "Cây cà rốt đang lớn", PropGroup.Care, PropFit.Width, PropPivot.Bottom, V(0.42f, 0.36f, 0.42f), 1500),
            new PropSlot("Crop_Carrot_Ripe", "Cây cà rốt chín (củ nhô khỏi đất)", PropGroup.Care, PropFit.Width, PropPivot.Bottom, V(0.44f, 0.38f, 0.44f), 1500),
            new PropSlot("Crop_Blueberry", "Bụi việt quất đang lớn", PropGroup.Care, PropFit.Width, PropPivot.Bottom, V(0.42f, 0.42f, 0.42f), 1500),
            new PropSlot("Crop_Blueberry_Ripe", "Bụi việt quất chín", PropGroup.Care, PropFit.Width, PropPivot.Bottom, V(0.44f, 0.44f, 0.44f), 1500),
            new PropSlot("Crop_Pumpkin", "Dây bí đang lớn (có hoa)", PropGroup.Care, PropFit.Width, PropPivot.Bottom, V(0.75f, 0.42f, 0.75f), 2000),
            new PropSlot("Crop_Pumpkin_Young", "Dây bí chưa có hoa", PropGroup.Care, PropFit.Width, PropPivot.Bottom, V(0.75f, 0.42f, 0.75f), 2000),
            new PropSlot("Crop_Pumpkin_Fruit", "Dây bí có quả non còn xanh", PropGroup.Care, PropFit.Width, PropPivot.Bottom, V(0.8f, 0.45f, 0.8f), 2000),
            new PropSlot("Crop_Pumpkin_Ripe", "Dây bí có quả", PropGroup.Care, PropFit.Width, PropPivot.Bottom, V(0.8f, 0.45f, 0.8f), 2000),
            new PropSlot("Prop_EggNest", "Ổ rơm đặt trứng (cảnh nở bé lần đầu + trứng sau khi bé mất)", PropGroup.Care, PropFit.Width, PropPivot.Bottom,
                         V(0.95f, 0.3f, 0.95f), 3000),

            // ---- đồ ăn (cầm tay / bày trong giỏ / bay vào miệng)
            new PropSlot("Prop_Apple", "Quả táo", PropGroup.Food, PropFit.Longest, PropPivot.Center, V(0.3f, 0.3f, 0.3f), 800),
            new PropSlot("Prop_Strawberry", "Dâu tây", PropGroup.Food, PropFit.Longest, PropPivot.Center, V(0.11f, 0.13f, 0.11f), 800),
            new PropSlot("Prop_Carrot", "Cà rốt", PropGroup.Food, PropFit.Longest, PropPivot.Center, V(0.06f, 0.18f, 0.06f), 800),
            new PropSlot("Prop_Blueberry", "Việt quất", PropGroup.Food, PropFit.Longest, PropPivot.Center, V(0.1f, 0.1f, 0.1f), 800),
            new PropSlot("Prop_Pumpkin", "Bí ngô", PropGroup.Food, PropFit.Longest, PropPivot.Center, V(0.2f, 0.16f, 0.2f), 1000),
            new PropSlot("Prop_DishBowl", "Bát món nấu (10 món dùng chung)", PropGroup.Food, PropFit.Width, PropPivot.Center, V(0.32f, 0.16f, 0.32f), 1000,
                         null, "Tint"),
            new PropSlot("Prop_Porridge", "Cháo trong tô (mặt cháo có hành + cà rốt, đặt vào lòng tô)", PropGroup.Food, PropFit.Width, PropPivot.Bottom, V(0.31f, 0.07f, 0.31f), 1500).InMeters(),
            new PropSlot("Prop_Pate", "Pate trong tô", PropGroup.Food, PropFit.Width, PropPivot.Bottom, V(0.27f, 0.09f, 0.27f), 800).InMeters(),

            // ---- bữa ăn đặt dưới đất (MealView, Docs/MEAL_MODELS_TODO.md): đồ đựng + món tách phần ăn dần (Bite_0.. mất từ số lớn về số nhỏ)
            new PropSlot("Prop_FoodBowl", "Tô ăn (hạt, cháo, món nấu, pate)", PropGroup.Food, PropFit.Width, PropPivot.Bottom, V(0.42f, 0.11f, 0.42f), 900),
            new PropSlot("Prop_FoodPlate", "Đĩa ăn (cá, táo, bánh)", PropGroup.Food, PropFit.Width, PropPivot.Bottom, V(0.5f, 0.03f, 0.5f), 600),
            new PropSlot("Prop_MilkSaucer", "Chén sữa (mặt sữa tách tên Milk)", PropGroup.Food, PropFit.Width, PropPivot.Bottom, V(0.4f, 0.05f, 0.4f), 700,
                         null, "Milk"),
            new PropSlot("Prop_Kibble", "Đống hạt trong tô (Bite_0 đáy .. Bite_5 đỉnh)", PropGroup.Food, PropFit.Width, PropPivot.Bottom, V(0.3f, 0.06f, 0.3f), 2000,
                         null, "Bite_0", "Bite_1", "Bite_2", "Bite_3", "Bite_4", "Bite_5"),
            new PropSlot("Prop_Fish", "Cá nướng trên đĩa (Bite_0 đuôi .. Bite_4 đầu)", PropGroup.Food, PropFit.Longest, PropPivot.Bottom, V(0.42f, 0.08f, 0.14f), 1200,
                         'X', "Bite_0", "Bite_1", "Bite_2", "Bite_3", "Bite_4"),
            new PropSlot("Prop_AppleSlices", "Táo cắt miếng trên đĩa (Bite_0..3 + lõi Core)", PropGroup.Food, PropFit.Width, PropPivot.Bottom, V(0.3f, 0.08f, 0.3f), 1000,
                         null, "Bite_0", "Bite_1", "Bite_2", "Bite_3", "Core"),
            new PropSlot("Prop_Cookies", "Bánh quy trên đĩa (cả đống nhỏ dần khi ăn)", PropGroup.Food, PropFit.Width, PropPivot.Bottom, V(0.26f, 0.08f, 0.26f), 800),

            // ---- hàng ở quầy (quầy làm lại 18/12, tên file = ShopCatalog.Slot): bày trên quầy, bay vào túi lúc mua, bay vào miệng bé lúc dùng.
            // Đồ ăn / thuốc: món cầm tay (gốc ở tâm). Pháo hoa: hộp đặt trên cỏ lúc bắn (gốc ở đáy). Đèn trời: bay lên (gốc ở tâm, phần "Flame" sáng).
            new PropSlot("Shop_Kibble", "Túi hạt (5 bát)", PropGroup.Shop, PropFit.Height, PropPivot.Center, V(0.22f, 0.3f, 0.12f), 1200),
            new PropSlot("Shop_Fish", "Gói cá (3 con)", PropGroup.Shop, PropFit.Longest, PropPivot.Center, V(0.3f, 0.08f, 0.14f), 1200),
            new PropSlot("Shop_Apple", "Túi táo (4 quả)", PropGroup.Shop, PropFit.Height, PropPivot.Center, V(0.22f, 0.24f, 0.18f), 3000),
            new PropSlot("Shop_Milk", "Hộp sữa (4 chén)", PropGroup.Shop, PropFit.Height, PropPivot.Center, V(0.1f, 0.22f, 0.1f), 1000),
            new PropSlot("Shop_Pate", "Hộp pate (3 hộp)", PropGroup.Shop, PropFit.Width, PropPivot.Center, V(0.14f, 0.07f, 0.14f), 1000),
            new PropSlot("Shop_Porridge", "Gói cháo (3 bát, cho bé ốm)", PropGroup.Shop, PropFit.Height, PropPivot.Center, V(0.16f, 0.22f, 0.08f), 1000),
            new PropSlot("Shop_FireworksSmall", "Hộp pháo hoa nhỏ (3 quả)", PropGroup.Shop, PropFit.Height, PropPivot.Bottom, V(0.3f, 0.32f, 0.3f), 2000,
                         null, "Fuse"),
            new PropSlot("Shop_FireworksBig", "Hộp pháo hoa lớn (8 quả)", PropGroup.Shop, PropFit.Height, PropPivot.Bottom, V(0.5f, 0.45f, 0.4f), 2500,
                         null, "Fuse"),
            new PropSlot("Shop_SkyLantern", "Đèn trời", PropGroup.Shop, PropFit.Height, PropPivot.Center, V(0.4f, 0.55f, 0.4f), 1500, null, "Flame"),
            new PropSlot("Shop_Medicine", "Lọ thuốc cảm", PropGroup.Shop, PropFit.Height, PropPivot.Center, V(0.1f, 0.18f, 0.1f), 800),
            new PropSlot("Shop_StrongMedicine", "Lọ thuốc đặc trị", PropGroup.Shop, PropFit.Height, PropPivot.Center, V(0.11f, 0.2f, 0.11f), 800),
            new PropSlot("Shop_Vitamin", "Lọ vitamin", PropGroup.Shop, PropFit.Height, PropPivot.Center, V(0.1f, 0.16f, 0.1f), 800),
            new PropSlot("Shop_EnergyDrink", "Chai nước tăng lực", PropGroup.Shop, PropFit.Height, PropPivot.Center, V(0.1f, 0.24f, 0.1f), 800),
            new PropSlot("Shop_StoneAny", "Đá tự chọn hệ (cụm 5 viên)", PropGroup.Shop, PropFit.Height, PropPivot.Center, V(0.2f, 0.22f, 0.2f), 1200),
            new PropSlot("Shop_StoneFire", "Đá Lửa (ngọn lửa mài mặt)", PropGroup.Shop, PropFit.Height, PropPivot.Center, V(0.2f, 0.22f, 0.2f), 800),
            new PropSlot("Shop_StoneWater", "Đá Nước (giọt nước mài mặt)", PropGroup.Shop, PropFit.Height, PropPivot.Center, V(0.2f, 0.22f, 0.2f), 800),
            new PropSlot("Shop_StoneLight", "Đá Ánh sáng (sao 8 cánh)", PropGroup.Shop, PropFit.Height, PropPivot.Center, V(0.2f, 0.22f, 0.2f), 800),
            new PropSlot("Shop_StoneSteel", "Đá Thép (hình khiên)", PropGroup.Shop, PropFit.Height, PropPivot.Center, V(0.2f, 0.22f, 0.2f), 800),
            new PropSlot("Shop_StoneShadow", "Đá Bóng tối (trăng khuyết)", PropGroup.Shop, PropFit.Height, PropPivot.Center, V(0.2f, 0.22f, 0.2f), 800),

            // ---- đồ chơi
            new PropSlot("Toy_Ball", "Bóng cao su", PropGroup.Toy, PropFit.Longest, PropPivot.Center, V(0.16f, 0.16f, 0.16f), 600),
            new PropSlot("Toy_FeatherWand", "Cần lông vũ", PropGroup.Toy, PropFit.Longest, PropPivot.Bottom, V(0.4f, 1f, 0.4f), 1000, null, "Lure"),
            new PropSlot("Toy_BubbleMachine", "Máy thổi bong bóng (thùng gỗ, loa kèn đồng; tay quay tách Crank)", PropGroup.Toy, PropFit.Height, PropPivot.Bottom, V(0.56f, 0.94f, 0.48f), 2600, null, "Crank").InMeters(),

            // ---- phụ kiện (khung đầu bán kính 1 m, game co theo đầu thật)
            new PropSlot("Acc_Bow", "Nơ", PropGroup.Accessory, PropFit.Longest, PropPivot.Center, V(1.1f, 0.6f, 0.3f), 1500),
            new PropSlot("Acc_Beanie", "Mũ len", PropGroup.Accessory, PropFit.Width, PropPivot.Bottom, V(2.1f, 1.5f, 2.1f), 1500),
            new PropSlot("Acc_Scarf", "Khăn quàng", PropGroup.Accessory, PropFit.Width, PropPivot.Center, V(1.7f, 1f, 1.7f), 2000),
            new PropSlot("Acc_Crown", "Vương miện", PropGroup.Accessory, PropFit.Width, PropPivot.Bottom, V(1.05f, 0.6f, 1.05f), 1500),

            // ---- đồ trang trí mua ở quầy
            new PropSlot("Decor_Lanterns", "Dây lồng đèn lụa (gốc phần = điểm treo trên dây)", PropGroup.Decor, PropFit.Height, PropPivot.Bottom, V(2.93f, 2.41f, 0.45f), 3000, 'X',
                         "Lantern0", "Lantern1", "Lantern2").InMeters(),
            new PropSlot("Decor_Bench", "Ghế gỗ", PropGroup.Decor, PropFit.Width, PropPivot.Bottom, V(1.6f, 1f, 0.5f), 3000, 'X'),
            new PropSlot("Decor_Windmill", "Cối xay gió", PropGroup.Decor, PropFit.Height, PropPivot.Bottom, V(2.2f, 3.68f, 1.75f), 5000, null, "Blades").InMeters(),
            new PropSlot("Decor_FlowerArch", "Vòm hồng (khung gỗ cao 2,9 m + đá kê chôn 0,26 m, hồng leo mọc bằng code)", PropGroup.Decor, PropFit.Height, PropPivot.Bottom,
                         V(2.1f, 3.14f, 0.66f), 3000, 'X').InMeters(),

            // ---- đồ cảnh có sẵn của vườn (22/12; chỗ đặt GardenSpots.Dressing / Bridge). Dựng đúng mét bằng Tools/Blender/garden_build.py
            new PropSlot("Garden_Bridge", "Cầu gỗ vồng qua suối", PropGroup.Decor, PropFit.Width, PropPivot.Bottom, V(3.27f, 0.95f, 1.72f), 3000, 'X').InMeters(),
            new PropSlot("Garden_StoneLantern", "Đèn đá bên hồ", PropGroup.Decor, PropFit.Height, PropPivot.Bottom, V(0.7f, 1.04f, 0.61f), 1500, null, "Glow").InMeters(),
            new PropSlot("Garden_NightLamp", "Đèn bão treo cành gỗ cạnh ổ ngủ", PropGroup.Decor, PropFit.Height, PropPivot.Bottom, V(0.46f, 1.1f, 0.32f), 2000, null, "Glow").InMeters(),
            new PropSlot("Garden_HutLamp", "Đèn bão treo cửa nhà (giá gỗ gắn tường phía -X)", PropGroup.Decor, PropFit.Height, PropPivot.Center,
                         V(0.31f, 0.54f, 0.16f), 1200, null, "Glow").InMeters(),
            new PropSlot("Garden_Barrel", "Thùng hứng nước mưa", PropGroup.Decor, PropFit.Height, PropPivot.Bottom, V(0.63f, 0.78f, 0.63f), 1000).InMeters(),
            new PropSlot("Garden_WoodPile", "Kệ củi có mái", PropGroup.Decor, PropFit.Width, PropPivot.Bottom, V(1.53f, 1.27f, 0.67f), 2500, 'X').InMeters(),
            new PropSlot("Garden_Pots", "3 chậu đất (cây trong chậu mọc bằng code)", PropGroup.Decor, PropFit.Width, PropPivot.Bottom, V(0.73f, 0.34f, 0.66f), 1500).InMeters(),
            new PropSlot("Garden_BirdHouse", "Nhà chim trên cột", PropGroup.Decor, PropFit.Height, PropPivot.Bottom, V(0.38f, 1.88f, 0.38f), 1500).InMeters(),

            // ---- đồ bày theo mùa (G118; mùa nào bày món nào: Scripts/Garden/Scenery/SeasonAssets.cs). Dựng đúng mét bằng Tools/Blender/season_build.py
            new PropSlot("Spring_Kumquat", "Chậu quất Tết", PropGroup.Decor, PropFit.Height, PropPivot.Bottom, V(0.82f, 1.11f, 0.79f), 6000).InMeters(),
            new PropSlot("Spring_Nest", "Tổ chim 3 trứng trên chạc cây", PropGroup.Decor, PropFit.Height, PropPivot.Bottom, V(0.55f, 1.09f, 0.48f), 6000).InMeters(),
            new PropSlot("Spring_Barrow", "Xe cút kít chở hoa", PropGroup.Decor, PropFit.Height, PropPivot.Bottom, V(1.51f, 0.93f, 0.60f), 6000).InMeters(),
            new PropSlot("Spring_Mai", "Chậu mai vàng", PropGroup.Decor, PropFit.Height, PropPivot.Bottom, V(0.81f, 1.14f, 0.44f), 6000).InMeters(),
            new PropSlot("Summer_Sunflowers", "Khóm hướng dương", PropGroup.Decor, PropFit.Height, PropPivot.Bottom, V(0.84f, 1.51f, 0.74f), 6000).InMeters(),
            new PropSlot("Summer_Melons", "Thùng dưa hấu", PropGroup.Decor, PropFit.Height, PropPivot.Bottom, V(0.81f, 0.58f, 0.81f), 6000).InMeters(),
            new PropSlot("Summer_Parasol", "Ô che nắng, tấm trải, giỏ mây", PropGroup.Decor, PropFit.Height, PropPivot.Bottom, V(1.72f, 1.87f, 1.68f), 6000).InMeters(),
            new PropSlot("Summer_Pool", "Bể phao, vịt cao su", PropGroup.Decor, PropFit.Height, PropPivot.Bottom, V(1.09f, 0.37f, 1.08f), 6000).InMeters(),
            new PropSlot("Autumn_StarLantern", "Đèn ông sao", PropGroup.Decor, PropFit.Height, PropPivot.Bottom, V(0.81f, 1.62f, 0.23f), 6000).InMeters(),
            new PropSlot("Autumn_Mums", "3 chậu cúc", PropGroup.Decor, PropFit.Height, PropPivot.Bottom, V(1.00f, 0.53f, 0.72f), 6000).InMeters(),
            new PropSlot("Autumn_Harvest", "Rơm, bí ngô, bắp", PropGroup.Decor, PropFit.Height, PropPivot.Bottom, V(1.03f, 0.78f, 0.85f), 6000).InMeters(),
            new PropSlot("Autumn_LeafPile", "Đống lá phong, cào tre", PropGroup.Decor, PropFit.Height, PropPivot.Bottom, V(1.28f, 1.18f, 1.09f), 6000).InMeters(),
            new PropSlot("Winter_Fir", "Cây thông đèn phủ tuyết", PropGroup.Decor, PropFit.Height, PropPivot.Bottom, V(1.22f, 1.76f, 1.22f), 6000).InMeters(),
            new PropSlot("Winter_RedPlum", "Chậu mai đỏ trong tuyết", PropGroup.Decor, PropFit.Height, PropPivot.Bottom, V(0.75f, 1.13f, 0.41f), 6000).InMeters(),
            new PropSlot("Winter_Snowman", "Người tuyết", PropGroup.Decor, PropFit.Height, PropPivot.Bottom, V(1.16f, 1.45f, 0.92f), 6000).InMeters(),
            new PropSlot("Winter_Sled", "Xe trượt tuyết chở quà", PropGroup.Decor, PropFit.Height, PropPivot.Bottom, V(1.35f, 0.56f, 0.44f), 6000).InMeters(),

            // ---- đồ trên đường đi dạo (Docs/WALK_MODELS_TODO.md; mặt trước nhìn về phía bé đi tới). Cầu + đá bước giữ bản code:
            // mặt cầu / đá phải khớp đúng chỗ bé bước.
            new PropSlot("Walk_Bench", "Ghế gỗ ven đường", PropGroup.Walk, PropFit.Width, PropPivot.Bottom, V(1.6f, 1f, 0.55f), 6000, 'X'),
            new PropSlot("Walk_Lantern", "Cột đèn lồng", PropGroup.Walk, PropFit.Height, PropPivot.Bottom, V(0.4f, 1.85f, 0.4f), 4000),
            new PropSlot("Walk_Signpost", "Biển chỉ đường", PropGroup.Walk, PropFit.Height, PropPivot.Bottom, V(1.1f, 1.65f, 0.3f), 4000, 'X'),
            new PropSlot("Walk_Fence", "Đoạn rào gỗ (2 m, game giãn theo đoạn)", PropGroup.Walk, PropFit.Width, PropPivot.Bottom, V(2f, 0.85f, 0.16f), 2000, 'X'),
            new PropSlot("Walk_Lotus", "Lá sen + hoa sen", PropGroup.Walk, PropFit.Width, PropPivot.Bottom, V(1.2f, 0.3f, 1.2f), 4000),
            new PropSlot("Walk_MossStump", "Gốc cây phủ rêu", PropGroup.Walk, PropFit.Width, PropPivot.Bottom, V(0.75f, 0.5f, 0.75f), 4000),
            new PropSlot("Walk_Dandelion", "Cụm bồ công anh", PropGroup.Walk, PropFit.Width, PropPivot.Bottom, V(0.4f, 0.38f, 0.4f), 3000),
            // chốn nhỏ trên đường đi dạo (23/12, dựng bằng Tools/Blender/garden_build.py)
            new PropSlot("Walk_CatShrine", "Miếu mèo đá trong rừng thông", PropGroup.Walk, PropFit.Height, PropPivot.Bottom, V(1.11f, 1.39f, 0.97f), 2500).InMeters(),
            new PropSlot("Walk_HollowTree", "Gốc cổ thụ rỗng ruột", PropGroup.Walk, PropFit.Width, PropPivot.Bottom, V(2.46f, 2.45f, 1.95f), 4500, 'X').InMeters(),
            new PropSlot("Walk_Pergola", "Giàn gỗ tử đằng", PropGroup.Walk, PropFit.Height, PropPivot.Bottom, V(3.08f, 2.65f, 3.65f), 3000).InMeters(),
        };

        private static readonly Dictionary<string, PropSlot> ByName = BuildIndex();

        private static Dictionary<string, PropSlot> BuildIndex()
        {
            var d = new Dictionary<string, PropSlot>(StringComparer.Ordinal);
            foreach (PropSlot s in Slots) d[s.Name] = s;
            return d;
        }

        public static PropSlot Get(string name) => name != null && ByName.TryGetValue(name, out PropSlot s) ? s : null;

        /// <summary>
        /// Ô chưa có model riêng thì mượn model thật (GLB raw-glb đã gắn) của ô khác cùng kiểu dáng, khớp theo cỡ của ô đang cần
        /// (18/12, Dat: vườn còn ghế / gốc cây khối trơn trong khi đã có ghế, gốc cây rêu của đường đi dạo). Có file riêng thì luôn dùng file riêng.
        /// </summary>
        private static readonly Dictionary<string, string> StandIns = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "Decor_Bench", "Walk_Bench" },        // ghế gỗ trong vườn = ghế gỗ ven đường
            { "NotebookStump", "Walk_MossStump" },  // gốc cây đặt sổ = gốc cây phủ rêu (sổ tay đặt lên mặt gốc bằng code)
        };

        /// <summary>Ô mượn model khi chưa có file riêng (null = không mượn).</summary>
        public static string StandIn(string slot) => slot != null && StandIns.TryGetValue(slot, out string s) ? s : null;

        /// <summary>Các cặp ô → ô mượn (test, tài liệu).</summary>
        public static IEnumerable<KeyValuePair<string, string>> AllStandIns => StandIns;

        /// <summary>Tên file kiểu thứ `variant` (0 = &lt;Tên&gt;, 1 = &lt;Tên&gt;_2 ...).</summary>
        public static string VariantName(string slot, int variant) => variant <= 0 ? slot : slot + "_" + (variant + 1);

        /// <summary>Kiểu nào cho món có hạt giống `seed` khi ô có `count` kiểu (tất định, trộn bit để món liền số không lặp đều).</summary>
        public static int PickVariant(int seed, int count)
        {
            if (count <= 1) return 0;
            uint h = (uint)seed;
            h ^= h >> 16;
            h *= 0x7feb352du;
            h ^= h >> 15;
            h *= 0x846ca68bu;
            h ^= h >> 16;
            return (int)(h % (uint)count);
        }

        /// <summary>Ô của quả theo loại rau trong vườn.</summary>
        public static string CropSlot(CropKind kind)
        {
            switch (kind)
            {
                case CropKind.Carrot: return "Prop_Carrot";
                case CropKind.Blueberry: return "Prop_Blueberry";
                case CropKind.Pumpkin: return "Prop_Pumpkin";
                default: return "Prop_Strawberry";
            }
        }

        public static string AccessorySlot(AccessoryKind kind)
        {
            switch (kind)
            {
                case AccessoryKind.Bow: return "Acc_Bow";
                case AccessoryKind.Beanie: return "Acc_Beanie";
                case AccessoryKind.Scarf: return "Acc_Scarf";
                case AccessoryKind.Crown: return "Acc_Crown";
                default: return null;
            }
        }

        public static string DecorSlot(DecorKind kind)
        {
            switch (kind)
            {
                case DecorKind.Lanterns: return "Decor_Lanterns";
                case DecorKind.Bench: return "Decor_Bench";
                case DecorKind.Windmill: return "Decor_Windmill";
                case DecorKind.FlowerArch: return "Decor_FlowerArch";
                default: return null;
            }
        }

        public static string ToySlot(ToyKind kind)
        {
            switch (kind)
            {
                case ToyKind.Ball: return "Toy_Ball";
                case ToyKind.Feather: return "Toy_FeatherWand";
                case ToyKind.Bubbles: return "Toy_BubbleMachine";
                default: return null;
            }
        }

        /// <summary>
        /// Tự khớp model: `min` / `max` = khung bao đo được (khung model, chưa đổi gì), `tris` = số tam giác.
        /// Trục dài sai (luống rau, ghế, cổng...) → xoay 90°. Co đều cho cạnh theo <see cref="PropSlot.Fit"/> bằng cỡ chuẩn,
        /// rồi dời: giữa khối về X = Z = 0, đáy về y = 0 (hoặc tâm khối về gốc).
        /// </summary>
        public static PropFitResult Fit(PropSlot slot, Vector3 min, Vector3 max, int tris)
        {
            var r = new PropFitResult { Scale = 1f, TrisOk = tris <= slot.TriBudget * 3 / 2 };
            Vector3 size = max - min;
            if (slot.Exact && Near(size.X, slot.Size.X) && Near(size.Y, slot.Size.Y) && Near(size.Z, slot.Size.Z))
            {
                r.Yaw = slot.FaceCamera ? 180 : 0;
                RotateBox(r.Yaw, ref min, ref max);
                r.Min = min;
                r.Max = max;
                return r;
            }
            if (slot.LongAxis.HasValue)
            {
                bool wantX = slot.LongAxis.Value == 'X';
                r.Turn90 = wantX ? size.Z > size.X * 1.15f : size.X > size.Z * 1.15f;
            }
            r.Yaw = ((slot.FaceCamera ? 180 : 0) + (r.Turn90 ? 90 : 0)) % 360;
            RotateBox(r.Yaw, ref min, ref max);
            size = max - min;
            float measured = PropSlot.Measure(size, slot.Fit);
            if (measured > 1e-5f) r.Scale = slot.Target / measured;
            r.UnitSuspect = r.Scale > 30f || r.Scale < 1f / 30f;
            Vector3 c = (min + max) * 0.5f * r.Scale;
            float y = slot.Pivot == PropPivot.Bottom ? min.Y * r.Scale : c.Y;
            r.Offset = new Vector3(-c.X, -y, -c.Z);
            r.Min = min * r.Scale + r.Offset;
            r.Max = max * r.Scale + r.Offset;
            Vector3 s = r.Size, std = slot.Size;
            r.LyingSuspect = slot.Fit == PropFit.Height && std.Y > 0.6f * Math.Max(std.X, std.Z) && Math.Max(s.X, s.Z) > 3f * Math.Max(std.X, std.Z);
            return r;
        }

        private static bool Near(float a, float b) => Math.Abs(a - b) <= Math.Max(0.03f, b * 0.06f);

        /// <summary>Khung bao sau khi quay `yaw` độ quanh Y (Unity: +90° đưa x → −z, z → x).</summary>
        public static void RotateBox(int yaw, ref Vector3 min, ref Vector3 max)
        {
            Vector3 a = min, b = max;
            switch (((yaw % 360) + 360) % 360)
            {
                case 90:   // (x, z) → (z, −x)
                    min = new Vector3(a.Z, a.Y, -b.X);
                    max = new Vector3(b.Z, b.Y, -a.X);
                    break;
                case 180:  // (x, z) → (−x, −z)
                    min = new Vector3(-b.X, a.Y, -b.Z);
                    max = new Vector3(-a.X, b.Y, -a.Z);
                    break;
                case 270:  // (x, z) → (−z, x)
                    min = new Vector3(-b.Z, a.Y, a.X);
                    max = new Vector3(-a.Z, b.Y, b.X);
                    break;
            }
        }

        /// <summary>Câu ngắn cho người làm model: đạt, hoặc lệch gì + cách sửa.</summary>
        public static string Verdict(PropSlot slot, PropFitResult r, int tris)
        {
            var why = new List<string>();
            if (r.LyingSuspect) why.Add("model có vẻ đang nằm (file trục Z lên?) — dựng đứng trong Blender (garden_slots.py fit --up z)");
            if (!r.TrisOk) why.Add(tris.ToString("N0") + " tam giác, quá ngân sách " + slot.TriBudget.ToString("N0"));
            string fix = "game co ×" + r.Scale.ToString(r.Scale < 0.1f || r.Scale > 10f ? "0.###" : "0.00") + (r.Turn90 ? ", xoay 90°" : "");
            if (r.UnitSuspect) fix += " (lệch đơn vị? vẫn dùng được)";
            return why.Count == 0 ? "đạt, " + fix : string.Join("; ", why) + "; " + fix;
        }
    }
}
