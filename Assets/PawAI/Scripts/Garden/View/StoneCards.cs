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
        /// <param name="coinPrice">Giá đá bằng Coin, vd "1.500 Coin".</param>
        /// <param name="gemPrice">Giá đá bằng Ngọc, vd "50 Ngọc"; null = bản này không có Ngọc.</param>
        /// <param name="chosen">0 = để bé tự chọn, 1 = dùng đá, -1 = đóng thẻ (chưa quyết).</param>
        public static void Ask(string pet, AdultForm leaning, string leaningForm, int stones, string coinPrice, string gemPrice, Action<int> chosen)
        {
            GardenUi.ShowGrid(pet + " sắp có hệ", pet + " đủ lớn rồi! Hệ sẽ theo bé mãi, không đổi lại được. Chưa quyết thì đóng thẻ, bé vẫn chờ bạn.", new[]
            {
                new GardenUi.GridTile { Name = "Để bé tự chọn", Sub = "Theo cách bạn nuôi: đang nghiêng về hệ " + ElementName(leaning) + " (" + leaningForm + ")", Icon = UiIcon.Heart },
                new GardenUi.GridTile
                {
                    Name = "Dùng đá chọn hệ", Icon = UiIcon.Stone,
                    Sub = "Bạn chọn 1 trong 5 hệ\n" + (stones > 0 ? "Bạn đang có " + stones + " viên" : coinPrice + (string.IsNullOrEmpty(gemPrice) ? "" : " hoặc " + gemPrice)),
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
        /// <param name="gems">Số Ngọc đang có; âm = bản này không có Ngọc (ẩn ô).</param>
        /// <param name="noGems">Lý do chưa đổi được bằng Ngọc (túi đầy); null = chạm được. Thiếu Ngọc thì vẫn chạm được: bên gọi mở thẻ mua Ngọc.</param>
        /// <param name="settled">Bé hiện tại đã có hệ: nói rõ đá để dành cho bé sau.</param>
        /// <param name="chosen">0 = Coin, 1 = Ngọc, -1 = đóng.</param>
        public static void Buy(int coins, int gems, int have, int price, int gemPrice, string noCoins, string noGems, bool settled, Action<int> chosen)
        {
            var tiles = new List<GardenUi.GridTile>
            {
                new GardenUi.GridTile { Name = "Bằng Coin", Sub = "1 viên\nDành dụm từ quà ngày, đi săn, leo tháp", Icon = UiIcon.Coin, Price = price.ToString(), Locked = noCoins },
            };
            if (gems >= 0)
                tiles.Add(new GardenUi.GridTile
                {
                    Name = "Bằng Ngọc", Icon = UiIcon.Gem, Price = gemPrice.ToString(), PriceIcon = UiIcon.Gem, Locked = noGems,
                    Sub = "1 viên\n" + (gems >= gemPrice ? "Bạn có đủ Ngọc Mắt Mèo" : "Còn thiếu " + (gemPrice - gems) + " Ngọc, chạm để mua thêm"),
                });
            string body = "Bạn có " + coins + " Coin" + (gems >= 0 ? " · " + gems + " Ngọc" : "") + (have > 0 ? " · " + have + " viên đá" : "") + "\n" +
                          (settled ? "Bé đã có hệ nên chưa dùng tới đá. Đá để trong túi được mãi, dành cho bé sau."
                                   : "Dùng lúc bé lên Adult để tự chọn hệ. Đá để trong túi được mãi, bé mất vẫn còn.");
            GardenUi.ShowGrid("Đá chọn hệ", body, tiles, GardenUi.GridKind.Goods, chosen, UiIcon.Stone);
        }
    }

    /// <summary>1 gói Ngọc trên thẻ mua: số Ngọc, giá do cửa hàng ứng dụng đưa.</summary>
    public struct GemPack
    {
        public int Gems;
        public string Price;
    }

    /// <summary>Thẻ mua Ngọc Mắt Mèo (GDD G90): chỗ duy nhất trong game hiện tiền thật.</summary>
    public static class GemCards
    {
        /// <param name="blocked">Lý do chưa trả tiền được lúc này; null = mua được.</param>
        /// <param name="test">Bản thử: ghi rõ không trừ tiền thật.</param>
        /// <param name="chosen">Thứ tự gói, -1 = đóng.</param>
        public static void Packs(int have, IReadOnlyList<GemPack> packs, string blocked, bool test, Action<int> chosen)
        {
            var tiles = new List<GardenUi.GridTile>();
            for (int i = 0; i < packs.Count; i++)
            {
                GemPack p = packs[i];
                int extra = i == 0 ? 0 : p.Gems - p.Gems / packs[0].Gems * packs[0].Gems;   // so với mua lẻ nhiều gói nhỏ nhất
                tiles.Add(new GardenUi.GridTile
                {
                    Name = p.Gems + " Ngọc", Icon = UiIcon.Gem, Price = p.Price ?? "", Money = true, Locked = blocked,
                    Sub = (i == 0 ? "Gói lẻ" : "Thêm " + extra + " Ngọc") + "\n" + (i == 0 ? "Vừa đủ 1 viên đá chọn hệ" : "So với mua " + p.Gems / packs[0].Gems + " gói lẻ"),
                });
            }
            GardenUi.ShowGrid("Ngọc Mắt Mèo", "Bạn có " + have + " Ngọc. Ngọc để được mãi, bé mất vẫn còn.\n" +
                              (test ? "BẢN THỬ: không trừ tiền thật." : "Trước khi xóa game hoặc đổi máy, lấy mã chuyển máy ở Cài đặt để giữ Ngọc."),
                              tiles, GardenUi.GridKind.Goods, chosen, UiIcon.Gem);
        }
    }
}
