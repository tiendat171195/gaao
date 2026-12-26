using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using PawAI.Pet;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Các thẻ của đá chọn hệ (GDD G89): hỏi, chọn hệ, xác nhận, mua. Chỉ vẽ + trả lời, luật ở EvolutionService / PaymentService, nối ở SceneFlowStone.
    /// Theo luật chung: bong bóng đóng được, các lựa chọn ngang hàng cùng 1 màu giấy.
    /// </summary>
    public static class StoneCards
    {
        public static string ElementName(AdultForm f)
        {
            switch (f)
            {
                case AdultForm.Fire: return "Lửa";
                case AdultForm.Water: return "Nước";
                case AdultForm.Light: return "Ánh sáng";
                case AdultForm.Steel: return "Thép";
                case AdultForm.Shadow: return "Bóng tối";
                default: return "?";
            }
        }

        public static UiIcon ElementIcon(AdultForm f)
        {
            switch (f)
            {
                case AdultForm.Fire: return UiIcon.Flame;
                case AdultForm.Water: return UiIcon.Drop;
                case AdultForm.Light: return UiIcon.Sun;
                case AdultForm.Steel: return UiIcon.Shield;
                default: return UiIcon.Moon;
            }
        }

        /// <summary>Hệ mạnh ở đâu (StatsRules: +FormBonus 1 chỉ số, Bóng tối thêm chí mạng).</summary>
        private static string Strong(AdultForm f)
        {
            switch (f)
            {
                case AdultForm.Fire: return "Đánh mạnh hơn";
                case AdultForm.Water: return "Nhanh hơn";
                case AdultForm.Light: return "Nhiều máu hơn";
                case AdultForm.Steel: return "Đỡ đòn tốt hơn";
                default: return "Hay ra đòn chí mạng";
            }
        }

        /// <param name="stones">Số đá đang có.</param>
        /// <param name="coinPrice">Giá đá bằng Coin, vd "1.200 Coin".</param>
        /// <param name="moneyPrice">Giá bằng tiền thật (chữ của cửa hàng); null = bản này không bán bằng tiền.</param>
        /// <param name="chosen">0 = để bé tự chọn, 1 = dùng đá, -1 = đóng thẻ (chưa quyết).</param>
        public static void Ask(string pet, AdultForm leaning, string leaningForm, int stones, string coinPrice, string moneyPrice, Action<int> chosen)
        {
            GardenUi.ShowGrid(pet + " sắp có hệ", pet + " đủ lớn rồi! Hệ sẽ theo bé mãi, không đổi lại được. Chưa quyết thì đóng thẻ, bé vẫn chờ bạn.", new[]
            {
                new GardenUi.GridTile { Name = "Để bé tự chọn", Sub = "Theo cách bạn nuôi: đang nghiêng về hệ " + ElementName(leaning) + " (" + leaningForm + ")", Icon = UiIcon.Heart },
                new GardenUi.GridTile
                {
                    Name = "Dùng đá chọn hệ", Icon = UiIcon.Stone,
                    Sub = "Bạn chọn 1 trong 5 hệ\n" + (stones > 0 ? "Bạn đang có " + stones + " viên" : coinPrice + (string.IsNullOrEmpty(moneyPrice) ? "" : " hoặc " + moneyPrice)),
                },
            }, GardenUi.GridKind.Icon, chosen, UiIcon.Sparkle);
        }

        /// <param name="chosen">None = quay lại.</param>
        public static void Pick(string pet, int stones, Func<AdultForm, string> formName, Action<AdultForm> chosen)
        {
            var tiles = new List<GardenUi.GridTile>();
            foreach (AdultForm f in EvolutionRules.Forms)
                tiles.Add(new GardenUi.GridTile { Name = ElementName(f), Sub = formName(f) + "\n" + Strong(f), Icon = ElementIcon(f) });
            GardenUi.ShowGrid("Chọn hệ cho " + pet, "Dùng 1 viên đá (đang có " + stones + "). Chạm 1 hệ, đá chưa bị trừ cho tới khi bạn đồng ý.", tiles, GardenUi.GridKind.Icon,
                              i => chosen(i < 0 ? AdultForm.None : EvolutionRules.Forms[i]), UiIcon.Stone);
        }

        public static void Confirm(string pet, AdultForm f, string formName, Action<bool> done) =>
            GardenUi.ShowChoice("Hệ " + ElementName(f), pet + " sẽ thành " + formName + ". Tốn 1 viên đá, chọn rồi không đổi lại được.",
                                new[] { "Dùng đá", "Chọn lại" }, i => done(i == 0), null, new[] { UiIcon.Check, UiIcon.Back });

        /// <param name="noCoins">Lý do chưa mua được bằng Coin; null = mua được.</param>
        /// <param name="money">Giá bằng tiền thật; null = bản này không bán bằng tiền (ẩn ô).</param>
        /// <param name="noMoney">Lý do chưa mua được bằng tiền; null = mua được.</param>
        /// <param name="settled">Bé hiện tại đã có hệ: nói rõ đá để dành cho bé sau.</param>
        /// <param name="test">Bản thử: ghi rõ không trừ tiền thật.</param>
        /// <param name="chosen">0 = Coin, 1 = tiền, -1 = đóng.</param>
        public static void Buy(int coins, int have, int price, string noCoins, string money, string noMoney, bool settled, bool test, Action<int> chosen)
        {
            var tiles = new List<GardenUi.GridTile>
            {
                new GardenUi.GridTile { Name = "Bằng Coin", Sub = "1 viên\nDành dụm từ quà ngày, đi săn, leo tháp", Icon = UiIcon.Coin, Price = price.ToString(), Locked = noCoins },
            };
            if (money != null)
                tiles.Add(new GardenUi.GridTile
                {
                    Name = "Bằng tiền", Sub = "1 viên\n" + (test ? "BẢN THỬ: không trừ tiền thật" : "Trả qua cửa hàng ứng dụng của máy"), Icon = UiIcon.Stone, Price = money, Money = true, Locked = noMoney,
                });
            string body = "Bạn có " + coins + " Coin" + (have > 0 ? " · " + have + " viên đá trong túi" : "") + "\n" +
                          (settled ? "Bé đã có hệ nên chưa dùng tới đá. Đá để trong túi được mãi, dành cho bé sau."
                                   : "Dùng lúc bé lên Adult để tự chọn hệ. Đá để trong túi được mãi, bé mất vẫn còn.");
            GardenUi.ShowGrid("Đá chọn hệ", body, tiles, GardenUi.GridKind.Goods, chosen, UiIcon.Stone);
        }
    }
}
