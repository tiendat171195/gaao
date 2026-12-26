using System;
using System.Collections.Generic;

namespace PawAI.Core
{
    /// <summary>Quầy hàng làm lại (18/12): 3 kệ — Thức ăn · Đồ chơi 1 lần · Thuốc &amp; vitamin.</summary>
    public enum ShopShelf { Food = 0, Toy = 1, Care = 2, Stone = 3 }

    /// <summary>
    /// Món bán ở quầy hàng (18/12, Dat: "làm lại phần cửa hàng, không giữ các phần trước đó"). Mua xong vào TÚI ĐỒ, dùng lúc cần:
    /// thức ăn dùng ở khay chòi ăn, đồ chơi 1 lần + thuốc / vitamin dùng ở túi đồ. Số = thứ tự lưu trong file, thêm mới thì thêm số mới.
    /// </summary>
    public enum ShopGood
    {
        // ---- thức ăn (khay chòi ăn chỉ đưa món còn trong túi)
        Kibble = 0,
        Fish = 1,
        Apple = 2,
        Milk = 3,
        Pate = 4,
        Porridge = 5,

        // ---- đồ chơi dùng 1 lần
        FireworksSmall = 10,
        FireworksBig = 11,
        SkyLantern = 12,

        // ---- thuốc, vitamin
        Medicine = 20,
        StrongMedicine = 21,
        Vitamin = 22,
        EnergyDrink = 23,

        // ---- 26/12: 5 viên đá chọn hệ, mỗi viên 1 hệ, dùng 1 lần lúc bé lên Adult (GDD G89)
        /// <summary>Đá chưa chọn hệ: quà battle pass (và đá chung bán sáng 26/12 còn trong file cũ). Không bán; đổi miễn phí lấy 1 trong 5 viên (ShopService.PickStone).</summary>
        StoneAny = 30,
        StoneFire = 31,
        StoneWater = 32,
        StoneLight = 33,
        StoneSteel = 34,
        StoneShadow = 35,
    }

    /// <summary>1 món trên quầy: kệ nào, tên, ghi chú tác dụng, 1 lần mua được mấy phần, giá 1 lần mua, file model của món.</summary>
    public sealed class ShopGoodDef
    {
        public ShopGood Good;
        public ShopShelf Shelf;
        public string Name;

        /// <summary>Đơn vị 1 phần ("bát", "con", "quả"...).</summary>
        public string Unit;

        /// <summary>Tác dụng (hiện dưới tên món trên quầy).</summary>
        public string Note;

        /// <summary>1 lần mua được bấy nhiêu phần (gói hạt 5 bát, hộp pate 3 hộp...).</summary>
        public int Pack = 1;

        /// <summary>Giá 1 lần mua (cả gói), Coin.</summary>
        public int Price;

        /// <summary>Giá 1 lần mua bằng Ngọc Mắt Mèo (GDD G90); 0 = không bán bằng Ngọc.</summary>
        public int GemPrice;

        /// <summary>Chỉ được tặng, không bày bán.</summary>
        public bool GiftOnly;

        /// <summary>Túi đồ giữ tối đa bấy nhiêu phần món này (chặn mua dồn quá nhiều).</summary>
        public int MaxStock = 30;

        /// <summary>File model đặt ở Resources/Garden/Props/&lt;Slot&gt; (GLB / FBX). Chưa có file: game dùng bản dựng bằng code.</summary>
        public string Slot;

        /// <summary>Giá 1 phần (để so món rẻ / đắt).</summary>
        public float UnitPrice => Pack <= 0 ? Price : (float)Price / Pack;
    }

    /// <summary>
    /// Danh mục quầy hàng (C# thuần, số liệu chỉnh ở đây). Giá chỉnh theo Docs/ECONOMY.md (EconomyForecast mô phỏng, Tools/EconomyBalance in bảng):
    /// 1 bữa 8–15 Coin; người chơi thường thu đều ~55 Coin / ngày, tiền ăn + thuốc bổ ~35, phần dư cho pháo hoa hoặc để dành mua đá.
    /// </summary>
    public static class ShopCatalog
    {
        private static readonly ShopGoodDef[] Defs =
        {
            // ---- thức ăn: 1 phần = 1 bữa ở khay chòi ăn
            new ShopGoodDef { Good = ShopGood.Kibble, Shelf = ShopShelf.Food, Name = "Hạt", Unit = "bát", Pack = 5, Price = 50,
                              Note = "Bữa chính rẻ, no lâu, ăn xong hay khát", Slot = "Shop_Kibble" },
            new ShopGoodDef { Good = ShopGood.Apple, Shelf = ShopShelf.Food, Name = "Táo", Unit = "quả", Pack = 4, Price = 32,
                              Note = "Nhẹ bụng, thêm sức, đỡ khát", Slot = "Shop_Apple" },
            new ShopGoodDef { Good = ShopGood.Milk, Shelf = ShopShelf.Food, Name = "Sữa", Unit = "chén", Pack = 4, Price = 34,
                              Note = "Hết khát, vui, lưng lửng bụng", Slot = "Shop_Milk" },
            new ShopGoodDef { Good = ShopGood.Fish, Shelf = ShopShelf.Food, Name = "Cá", Unit = "con", Pack = 3, Price = 40,
                              Note = "Bé mê, vui nhiều, hơi khát", Slot = "Shop_Fish" },
            new ShopGoodDef { Good = ShopGood.Pate, Shelf = ShopShelf.Food, Name = "Pate", Unit = "hộp", Pack = 3, Price = 45,
                              Note = "Bữa sang: no nhất, vui nhất", Slot = "Shop_Pate" },
            new ShopGoodDef { Good = ShopGood.Porridge, Shelf = ShopShelf.Food, Name = "Cháo", Unit = "bát", Pack = 3, Price = 27, MaxStock = 12,
                              Note = "Bé ốm chỉ ăn được cháo (1 việc chăm kỹ)", Slot = "Shop_Porridge" },

            // ---- đồ chơi 1 lần: dùng xong là hết
            new ShopGoodDef { Good = ShopGood.FireworksSmall, Shelf = ShopShelf.Toy, Name = "Pháo hoa nhỏ", Unit = "hộp", Pack = 1, Price = 45, MaxStock = 5,
                              Note = "3 quả pháo hoa. Bé ngắm say mê, hoặc sợ núp đi", Slot = "Shop_FireworksSmall" },
            new ShopGoodDef { Good = ShopGood.FireworksBig, Shelf = ShopShelf.Toy, Name = "Pháo hoa lớn", Unit = "hộp", Pack = 1, Price = 100, MaxStock = 5,
                              Note = "8 quả nổ to rực trời. Bé nhát dễ sợ trốn hơn", Slot = "Shop_FireworksBig" },
            new ShopGoodDef { Good = ShopGood.SkyLantern, Shelf = ShopShelf.Toy, Name = "Đèn trời", Unit = "chiếc", Pack = 1, Price = 35, MaxStock = 5,
                              Note = "Ghi điều ước rồi thả bay lên trời (vui)", Slot = "Shop_SkyLantern" },

            // ---- thuốc, vitamin
            new ShopGoodDef { Good = ShopGood.Medicine, Shelf = ShopShelf.Care, Name = "Thuốc cảm", Unit = "lọ", Pack = 1, Price = 50, MaxStock = 5,
                              Note = "Chữa Ốm (bệnh nặng cần thuốc đặc trị)", Slot = "Shop_Medicine" },
            new ShopGoodDef { Good = ShopGood.StrongMedicine, Shelf = ShopShelf.Care, Name = "Thuốc đặc trị", Unit = "lọ", Pack = 1, Price = 120, MaxStock = 3,
                              Note = "Chữa cả Ốm lẫn Nguy kịch", Slot = "Shop_StrongMedicine" },
            new ShopGoodDef { Good = ShopGood.Vitamin, Shelf = ShopShelf.Care, Name = "Vitamin", Unit = "viên", Pack = 3, Price = 42, MaxStock = 12,
                              Note = "+năng lượng, +vui (mỗi ngày 1 viên có tác dụng)", Slot = "Shop_Vitamin" },
            new ShopGoodDef { Good = ShopGood.EnergyDrink, Shelf = ShopShelf.Care, Name = "Nước tăng lực", Unit = "chai", Pack = 1, Price = 28, MaxStock = 10,
                              Note = "+năng lượng nhiều, đi săn tiếp được ngay", Slot = "Shop_EnergyDrink" },

            // ---- đá chọn hệ: đắt có chủ ý, người chơi thường để dành khoảng 2 tuần (Docs/ECONOMY.md mục 5). 5 viên cùng giá, không hệ nào "xịn" hơn
            Stone(ShopGood.StoneFire, "Đá Lửa", "Shop_StoneFire"),
            Stone(ShopGood.StoneWater, "Đá Nước", "Shop_StoneWater"),
            Stone(ShopGood.StoneLight, "Đá Ánh sáng", "Shop_StoneLight"),
            Stone(ShopGood.StoneSteel, "Đá Thép", "Shop_StoneSteel"),
            Stone(ShopGood.StoneShadow, "Đá Bóng tối", "Shop_StoneShadow"),
            new ShopGoodDef { Good = ShopGood.StoneAny, Shelf = ShopShelf.Stone, Name = "Đá tự chọn hệ", Unit = "viên", Pack = 1, Price = StonePrice, GiftOnly = true,
                              Note = "Đổi lấy 1 trong 5 viên đá theo hệ", Slot = "Shop_StoneAny" },
        };

        /// <summary>Giá 1 viên đá chọn hệ, hệ nào cũng vậy (Dat 26/12: "Giữ giá").</summary>
        public const int StonePrice = 1500, StoneGems = 50;

        private static ShopGoodDef Stone(ShopGood g, string name, string slot) => new ShopGoodDef
        {
            Good = g, Shelf = ShopShelf.Stone, Name = name, Unit = "viên", Pack = 1, Price = StonePrice, GemPrice = StoneGems, MaxStock = 3,
            Note = "Dùng 1 lần, lúc bé lên Adult", Slot = slot,
        };

        public static IReadOnlyList<ShopGoodDef> All => Defs;

        public static ShopGoodDef Of(ShopGood g)
        {
            foreach (ShopGoodDef d in Defs)
                if (d.Good == g) return d;
            throw new ArgumentOutOfRangeException(nameof(g), "Quầy không bán " + g);
        }

        public static bool Sells(ShopGood g)
        {
            foreach (ShopGoodDef d in Defs)
                if (d.Good == g) return true;
            return false;
        }

        /// <summary>Các món trên 1 kệ, theo thứ tự bày.</summary>
        public static List<ShopGoodDef> OnShelf(ShopShelf shelf)
        {
            var list = new List<ShopGoodDef>();
            foreach (ShopGoodDef d in Defs)
                if (d.Shelf == shelf && !d.GiftOnly) list.Add(d);
            return list;
        }

        public static string ShelfName(ShopShelf s) => s == ShopShelf.Food ? "Thức ăn" : s == ShopShelf.Toy ? "Đồ chơi 1 lần" : s == ShopShelf.Stone ? "Đá chọn hệ" : "Thuốc & vitamin";

        /// <summary>Món ăn rẻ nhất (tính 1 lần mua): ví dưới mức này mà túi hết đồ ăn = "không có tiền mua ăn" (bát cứu đói).</summary>
        public static int CheapestFoodPrice
        {
            get
            {
                int best = int.MaxValue;
                foreach (ShopGoodDef d in Defs)
                    if (d.Shelf == ShopShelf.Food && d.Good != ShopGood.Porridge && d.Price < best) best = d.Price;
                return best == int.MaxValue ? 0 : best;
            }
        }
    }

    /// <summary>
    /// Túi đồ của người chơi (18/12): đồ đã mua ở quầy chưa dùng. Nằm trong file lưu (GameSave.Bag), còn nguyên khi bé mất.
    /// Counts[i] = số phần của ShopGood có giá trị i.
    /// </summary>
    public sealed class BagData
    {
        public List<int> Counts = new List<int>();

        /// <summary>Bát cứu đói (lưới đỡ khi hết tiền + hết đồ ăn): ngày (yyyy-MM-dd giờ máy) + đã phát mấy bát hôm đó.</summary>
        public string RationDay;
        public int RationsToday;

        /// <summary>Ngày uống vitamin gần nhất (mỗi ngày 1 viên có tác dụng).</summary>
        public string VitaminDay;

        /// <summary>Thống kê: đã mua / đã dùng bao nhiêu phần (cân bằng kinh tế).</summary>
        public long Bought, Used;
    }

    /// <summary>Túi đồ vừa đổi (View cập nhật số trên khay / túi).</summary>
    public readonly struct BagChanged
    {
        public readonly ShopGood Good;
        public readonly int Count;
        public readonly int Delta;

        public BagChanged(ShopGood good, int count, int delta)
        {
            Good = good;
            Count = count;
            Delta = delta;
        }
    }

    /// <summary>
    /// Kho đồ ăn cho khay chòi ăn (Garden dùng, không cần biết túi lưu ở đâu). Bản thật: PawAI.Economy.ShopService.
    /// null = khay miễn phí như trước (test cũ, công cụ).
    /// </summary>
    public interface IPantry
    {
        int Count(ShopGood good);

        /// <summary>Lấy 1 phần ra khỏi túi. false = hết.</summary>
        bool Take(ShopGood good);

        /// <summary>Lúc này có được phát bát cứu đói không (bé đói + túi hết đồ ăn bé ăn được + ví không đủ mua gói rẻ nhất + còn lượt hôm nay).</summary>
        bool RationReady(float satiety, bool ill);

        /// <summary>Phát 1 bát cứu đói (tính lượt). false = không được.</summary>
        bool TakeRation(float satiety, bool ill);
    }
}
