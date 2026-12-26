using System.Collections.Generic;
using PawAI.Core;

namespace PawAI.Economy
{
    /// <summary>1 mục ở thẻ chính của quầy hàng.</summary>
    public enum ShopEntry
    {
        Food = 0,
        OneTimeToys = 1,
        Care = 2,
        Bag = 3,

        // ---- quầy cũ, đang gác (Features.SeedShop / DurableGoods / ShopAds)
        Seeds = 4,
        GardenToys = 5,
        Accessories = 6,
        Decor = 7,
        AdCoins = 8,
        AdEnergy = 9,

        /// <summary>26/12: đá chọn hệ (Features.ElementStone).</summary>
        Stone = 10,

        /// <summary>26/12: mua Ngọc Mắt Mèo bằng tiền thật (Features.RealMoney).</summary>
        Gems = 11,
    }

    /// <summary>
    /// Thẻ chính của quầy có những mục nào (C# thuần, test được). Dat 18/12: quầy làm lại, không giữ các phần trước đó → mặc định chỉ có
    /// Thức ăn, Đồ chơi 1 lần (pháo hoa, đèn trời), Thuốc &amp; vitamin (kèm nước tăng lực) và Túi đồ để dùng món đã mua.
    /// </summary>
    public static class ShopMenu
    {
        public static List<ShopEntry> Entries(bool hasFarm = true)
        {
            var list = new List<ShopEntry> { ShopEntry.Food, ShopEntry.OneTimeToys, ShopEntry.Care, ShopEntry.Bag };
            if (Features.ElementStone) list.Add(ShopEntry.Stone);
            if (Features.RealMoney) list.Add(ShopEntry.Gems);
            if (Features.SeedShop && hasFarm) list.Add(ShopEntry.Seeds);
            if (Features.DurableGoods)
            {
                list.Add(ShopEntry.GardenToys);
                list.Add(ShopEntry.Accessories);
                list.Add(ShopEntry.Decor);
            }
            if (Features.ShopAds)
            {
                list.Add(ShopEntry.AdCoins);
                list.Add(ShopEntry.AdEnergy);
            }
            return list;
        }
    }
}
