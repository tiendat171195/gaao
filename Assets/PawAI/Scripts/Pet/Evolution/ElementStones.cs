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
    }
}
