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

        public static UiIcon StoneIcon(AdultForm f)
        {
            switch (f)
            {
                case AdultForm.Fire: return UiIcon.StoneFire;
                case AdultForm.Water: return UiIcon.StoneWater;
                case AdultForm.Light: return UiIcon.StoneLight;
                case AdultForm.Steel: return UiIcon.StoneSteel;
                default: return UiIcon.StoneShadow;
            }
        }

        public static string StoneName(AdultForm f) => "Đá " + ElementName(f);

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

        /// <param name="have">Đang có mấy viên đá của 1 hệ.</param>
        /// <param name="gift">Số đá chưa chọn hệ (quà battle pass).</param>
        /// <param name="price">Giá 1 viên, vd "1.500 Coin hoặc 50 Ngọc".</param>
        /// <param name="chosen">0 = để bé tự chọn, 1 = dùng đá, -1 = đóng thẻ (chưa quyết).</param>
        public static void Ask(string pet, AdultForm leaning, string leaningForm, Func<AdultForm, int> have, int gift, string price, Action<int> chosen)
        {
            var own = new List<string>();
            foreach (AdultForm f in EvolutionRules.Forms)
                if (have(f) > 0) own.Add(ElementName(f));
            string mine = own.Count > 0 ? "Bạn đang có đá " + string.Join(", ", own) : gift > 0 ? "Bạn đang có viên tự chọn hệ" : price;
            GardenUi.ShowGrid(pet + " sắp có hệ", pet + " đủ lớn rồi! Hệ sẽ theo bé mãi, không đổi lại được. Chưa quyết thì đóng thẻ, bé vẫn chờ bạn.", new[]
            {
                new GardenUi.GridTile { Name = "Để bé tự chọn", Sub = "Theo cách bạn nuôi: đang nghiêng về hệ " + ElementName(leaning) + " (" + leaningForm + ")", Icon = UiIcon.Heart },
                new GardenUi.GridTile
                {
                    Name = "Dùng đá chọn hệ", Icon = UiIcon.Stone,
                    Sub = "Mỗi hệ 1 viên đá, dùng 1 lần\n" + mine,
                },
            }, GardenUi.GridKind.Icon, chosen, UiIcon.Sparkle);
        }

        /// <summary>Lúc bé chờ lớn: 5 viên đá, viên đang có và viên phải mua.</summary>
        /// <param name="chosen">None = quay lại.</param>
        public static void Pick(string pet, Func<AdultForm, int> have, int gift, Func<AdultForm, string> formName, string price, Action<AdultForm> chosen)
        {
            var tiles = new List<GardenUi.GridTile>();
            foreach (AdultForm f in EvolutionRules.Forms)
                tiles.Add(new GardenUi.GridTile { Name = StoneName(f), Sub = "Thành " + formName(f) + "\n" + (have(f) > 0 ? "Đang có " + have(f) + " viên" : gift > 0 ? "Dùng viên tự chọn hệ" : "Chưa có, chạm để mua"), Icon = StoneIcon(f) });
            GardenUi.ShowGrid("Chọn đá cho " + pet, "Mỗi viên cho đúng 1 hệ, dùng 1 lần là hết. Chưa có thì mua, viên nào cũng " + price + ".", tiles, GardenUi.GridKind.Icon,
                              i => chosen(i < 0 ? AdultForm.None : EvolutionRules.Forms[i]), UiIcon.Stone);
        }

        /// <summary>Kệ đá ở quầy hàng: mua để dành.</summary>
        /// <param name="gems">Số Ngọc đang có; âm = bản này không có Ngọc.</param>
        /// <param name="chosen">None = đóng.</param>
        public static void Shelf(int coins, int gems, Func<AdultForm, int> have, string price, bool settled, Action<AdultForm> chosen)
        {
            var tiles = new List<GardenUi.GridTile>();
            foreach (AdultForm f in EvolutionRules.Forms)
                tiles.Add(new GardenUi.GridTile { Name = StoneName(f), Sub = Strong(f) + "\n" + (have(f) > 0 ? "Đang có " + have(f) + " viên" : "Chưa có"), Icon = StoneIcon(f) });
            GardenUi.ShowGrid("Đá chọn hệ", "Bạn có " + coins + " Coin" + (gems >= 0 ? " · " + gems + " Ngọc" : "") + "\nViên nào cũng " + price + ". Mỗi viên cho bé 1 hệ, dùng 1 lần " +
                              (settled ? "lúc bé lên Adult. Bé đã có hệ nên đá để dành cho bé sau." : "lúc bé lên Adult. Để trong túi được mãi, bé mất vẫn còn."),
                              tiles, GardenUi.GridKind.Icon, i => chosen(i < 0 ? AdultForm.None : EvolutionRules.Forms[i]), UiIcon.Stone);
        }

        /// <summary>Đá quà: chọn lấy 1 trong 5 viên.</summary>
        /// <param name="chosen">None = để sau.</param>
        public static void Gift(Func<AdultForm, int> have, Action<AdultForm> chosen)
        {
            var tiles = new List<GardenUi.GridTile>();
            foreach (AdultForm f in EvolutionRules.Forms)
                tiles.Add(new GardenUi.GridTile { Name = StoneName(f), Sub = Strong(f) + (have(f) > 0 ? "\nĐang có " + have(f) + " viên" : ""), Icon = StoneIcon(f) });
            GardenUi.ShowGrid("Chọn 1 viên đá", "Bạn được tặng 1 viên đá chọn hệ. Lấy viên nào thì bé thành hệ đó, dùng 1 lần lúc bé lên Adult. Chưa quyết thì đóng thẻ, viên đá nằm trong túi.",
                              tiles, GardenUi.GridKind.Icon, i => chosen(i < 0 ? AdultForm.None : EvolutionRules.Forms[i]), UiIcon.Stone);
        }

        public static void ConfirmGift(AdultForm f, string formName, Action<bool> done) =>
            GardenUi.ShowChoice("Lấy " + StoneName(f), "Viên này cho bé thành " + formName + ". Lấy rồi không đổi sang viên khác được.",
                                new[] { "Lấy viên này", "Chọn lại" }, i => done(i == 0), null, new[] { UiIcon.Check, UiIcon.Back });

        public static void Confirm(string pet, AdultForm f, string formName, Action<bool> done) =>
            GardenUi.ShowChoice("Dùng " + StoneName(f), pet + " sẽ thành " + formName + ". Viên đá dùng 1 lần là hết, hệ chọn rồi không đổi lại được.",
                                new[] { "Dùng đá", "Chọn lại" }, i => done(i == 0), null, new[] { UiIcon.Check, UiIcon.Back });

        /// <param name="noCoins">Lý do chưa mua được bằng Coin; null = mua được.</param>
        /// <param name="gems">Số Ngọc đang có; âm = bản này không có Ngọc (ẩn ô).</param>
        /// <param name="noGems">Lý do chưa đổi được bằng Ngọc (túi đầy); null = chạm được. Thiếu Ngọc thì vẫn chạm được: bên gọi mở thẻ mua Ngọc.</param>
        /// <param name="settled">Bé hiện tại đã có hệ: nói rõ đá để dành cho bé sau.</param>
        /// <param name="chosen">0 = Coin, 1 = Ngọc, -1 = đóng.</param>
        public static void Buy(AdultForm f, string formName, int coins, int gems, int have, int price, int gemPrice, string noCoins, string noGems, bool settled, Action<int> chosen)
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
            string body = "Bạn có " + coins + " Coin" + (gems >= 0 ? " · " + gems + " Ngọc" : "") + (have > 0 ? " · " + have + " " + StoneName(f) : "") + "\n" +
                          "Cho bé thành " + formName + ". Dùng 1 lần lúc bé lên Adult rồi hết. " +
                          (settled ? "Bé đã có hệ nên đá để dành cho bé sau." : "Bé mất thì đá chưa dùng vẫn còn.");
            GardenUi.ShowGrid(StoneName(f), body, tiles, GardenUi.GridKind.Goods, chosen, StoneIcon(f));
        }
    }

    /// <summary>1 gói Ngọc trên thẻ mua: số Ngọc, giá do cửa hàng ứng dụng đưa.</summary>
    public struct GemPack
    {
        public int Gems;
        public string Price;
    }

    /// <summary>Món đang định mua mà thiếu Ngọc: thẻ nạp ghi rõ cần bao nhiêu, còn thiếu bao nhiêu.</summary>
    public sealed class GemNeed
    {
        public int Cost;

        /// <summary>"mở VIP mùa 1".</summary>
        public string What;

        /// <summary>1 câu nên biết trước khi trả tiền; null = không có.</summary>
        public string Note;

        /// <summary>Đóng thẻ nạp thì về đâu.</summary>
        public Action Cancel;
    }

    /// <summary>Thẻ mua Ngọc Mắt Mèo (GDD G90): chỗ duy nhất trong game hiện tiền thật.</summary>
    public static class GemCards
    {
        /// <param name="blocked">Lý do chưa trả tiền được lúc này; null = mua được.</param>
        /// <param name="test">Bản thử: ghi rõ không trừ tiền thật.</param>
        /// <param name="chosen">Thứ tự gói, -1 = đóng.</param>
        public static void Packs(int have, IReadOnlyList<GemPack> packs, string blocked, bool test, Action<int> chosen, GemNeed need = null)
        {
            int missing = need != null ? Math.Max(0, need.Cost - have) : 0;
            var tiles = new List<GardenUi.GridTile>();
            for (int i = 0; i < packs.Count; i++)
            {
                GemPack p = packs[i];
                int extra = i == 0 ? 0 : p.Gems - p.Gems / packs[0].Gems * packs[0].Gems;   // so với mua lẻ nhiều gói nhỏ nhất
                string fits = have + p.Gems >= (need?.Cost ?? 0) ? "Đủ, còn dư " + (have + p.Gems - (need?.Cost ?? 0)) : "Chưa đủ, thiếu " + (need.Cost - have - p.Gems);
                tiles.Add(new GardenUi.GridTile
                {
                    Name = p.Gems + " Ngọc", Icon = UiIcon.Gem, Price = p.Price ?? "", Money = true, Locked = blocked,
                    Sub = (i == 0 ? "Gói lẻ" : "Thêm " + extra + " Ngọc") + "\n" + (missing > 0 ? fits : i == 0 ? "Vừa đủ 1 viên đá chọn hệ" : "So với mua " + p.Gems / packs[0].Gems + " gói lẻ"),
                });
            }
            string first = missing > 0
                ? "Để " + need.What + " cần " + need.Cost + " Ngọc. Bạn có " + have + ", còn thiếu " + missing + "." + (need.Note != null ? " " + need.Note : "")
                : "Bạn có " + have + " Ngọc. Ngọc để được mãi, bé mất vẫn còn.";
            GardenUi.ShowGrid(missing > 0 ? "Thiếu " + missing + " Ngọc" : "Ngọc Mắt Mèo", first + "\n" +
                              (test ? "BẢN THỬ: không trừ tiền thật." : "Trước khi xóa game hoặc đổi máy, lấy mã chuyển máy ở Cài đặt để giữ Ngọc."),
                              tiles, GardenUi.GridKind.Goods, chosen, UiIcon.Gem);
        }
    }
}
