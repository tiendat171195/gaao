using System;
using System.Collections.Generic;
using PawAI.Core;

namespace PawAI.Pet
{
    /// <summary>
    /// 5 viên đá chọn hệ (GDD G89, Dat 26/12: "Đá chọn hệ phải chia ra theo hệ, dùng được 1 lần thôi"): mỗi viên chỉ cho đúng 1 hệ, dùng lúc bé Teen lên Adult rồi hết.
    /// </summary>
    public static class ElementStones
    {
        public static ShopGood Of(AdultForm f)
        {
            switch (f)
            {
                case AdultForm.Fire: return ShopGood.StoneFire;
                case AdultForm.Water: return ShopGood.StoneWater;
                case AdultForm.Light: return ShopGood.StoneLight;
                case AdultForm.Steel: return ShopGood.StoneSteel;
                case AdultForm.Shadow: return ShopGood.StoneShadow;
                default: throw new ArgumentOutOfRangeException(nameof(f), "Không có đá hệ " + f);
            }
        }

        /// <summary>Viên này cho hệ nào; None = không phải đá.</summary>
        public static AdultForm FormOf(ShopGood g)
        {
            foreach (AdultForm f in EvolutionRules.Forms)
                if (Of(f) == g) return f;
            return AdultForm.None;
        }

        public static int Count(BagData bag, AdultForm f)
        {
            int i = (int)Of(f);
            return bag == null || bag.Counts.Count <= i ? 0 : bag.Counts[i];
        }

        /// <summary>Bản sáng 26/12 bán 1 loại đá dùng cho hệ nào cũng được. Còn trong túi thì đổi lại đúng giá Coin để người chơi tự mua viên mình muốn. Trả số Coin đã đổi.</summary>
        public static int RefundOldStones(BagData bag)
        {
            const int old = (int)ShopGood.OldStone;
            if (bag == null || bag.Counts.Count <= old || bag.Counts[old] <= 0) return 0;
            int coins = bag.Counts[old] * ShopCatalog.StonePrice;
            bag.Counts[old] = 0;
            return coins;
        }
    }
}
