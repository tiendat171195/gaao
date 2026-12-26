using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Economy;
using PawAI.Garden;
using PawAI.Garden.View;
using PawAI.Pet;
using UnityEngine;

namespace PawAI.App
{
    /// <summary>
    /// Quầy hàng làm lại (Dat 18/12). Luật ở <see cref="ShopService"/> / <see cref="ShopCatalog"/>; đây chỉ nối UI:
    /// <list type="bullet">
    /// <item>Thẻ chính (<see cref="ShopMenu"/>): Thức ăn · Pháo hoa &amp; đèn trời · Thuốc &amp; vitamin · Túi đồ. Mục của quầy cũ (hạt giống, đồ chơi
    /// vườn, phụ kiện, trang trí, quảng cáo) đang gác, chỉ hiện khi bật Features.SeedShop / DurableGoods / ShopAds.</item>
    /// <item>Kệ: từng món (gói mấy phần, giá, tác dụng, đang có mấy). Mua đồ chơi / thuốc xong hỏi "Dùng ngay?".</item>
    /// <item>Túi đồ: các món đang có; thức ăn cho ăn ở khay chòi ăn, còn lại chạm để cho bé dùng.</item>
    /// <item>Pháo hoa / đèn trời: ShopService chọn phản ứng theo tính cách → vườn diễn (GardenScene.PlaySkyShow). Đèn trời: ghi điều ước trước khi thả.</item>
    /// </list>
    /// </summary>
    public static partial class SceneFlow
    {
        private static bool _shopHooked;

        /// <summary>Nối ShopService với vườn: hỏi có bụi gần bé không, nghe "bắt đầu đốt pháo / thả đèn" để diễn.</summary>
        private static void HookShop()
        {
            if (_shopHooked || _services == null || !_services.TryGet(out ShopService shop)) return;
            _shopHooked = true;
            shop.BushNearby = () => Garden == null || Garden.Habits == null || Garden.Habits.BushNearPet();
            _services.Get<EventBus>().Subscribe<ToyShowStarted>(OnToyShow);
        }

        private static UiIcon IconOf(ShopGood g)
        {
            switch (g)
            {
                case ShopGood.Kibble: return UiIcon.Kibble;
                case ShopGood.Fish: return UiIcon.Fish;
                case ShopGood.Apple: return UiIcon.Apple;
                case ShopGood.Milk: return UiIcon.Milk;
                case ShopGood.Pate: return UiIcon.Pate;
                case ShopGood.Porridge: return UiIcon.Porridge;
                case ShopGood.FireworksSmall:
                case ShopGood.FireworksBig: return UiIcon.Firework;
                case ShopGood.SkyLantern: return UiIcon.Lantern;
                case ShopGood.Medicine:
                case ShopGood.StrongMedicine: return UiIcon.Medicine;
                case ShopGood.Vitamin: return UiIcon.Vitamin;
                case ShopGood.EnergyDrink: return UiIcon.Energy;
                default: return ElementStones.FormOf(g) != AdultForm.None ? StoneCards.StoneIcon(ElementStones.FormOf(g)) : UiIcon.Bag;
            }
        }

        /// <summary>Chạm quầy hàng / Coin trên HUD: thẻ chính của quầy.</summary>
        public static void OpenShop()
        {
            if (Garden == null || InFight) return;
            HookShop();
            TipDone(TipId.Shop);
            TutorialDid(TutorialSignal.ShopOpened);
            var shop = _services.Get<ShopService>();
            var eco = _services.Get<EconomyService>();
            EconomyConfig e = eco.Config;
            var tiles = new List<GardenUi.GridTile>();
            var actions = new List<Action>();
            void Add(string label, UiIcon icon, Action act, string locked = null)
            {
                int dot = label.IndexOf(" · ", StringComparison.Ordinal);
                tiles.Add(new GardenUi.GridTile { Name = dot > 0 ? label.Substring(0, dot) : label, Sub = dot > 0 ? label.Substring(dot + 3) : "", Icon = icon, Locked = locked });
                actions.Add(act);
            }
            int kinds = shop.InBag().Count;
            foreach (ShopEntry entry in ShopMenu.Entries(_services.TryGet(out FarmService _)))
                switch (entry)
                {
                    case ShopEntry.Food: Add("Thức ăn · Hạt, cá, táo, sữa, pate, cháo", UiIcon.Kibble, () => OpenShelf(ShopShelf.Food)); break;
                    case ShopEntry.OneTimeToys: Add("Pháo hoa, đèn trời · Đốt 1 lần cho bé xem", UiIcon.Lantern, () => OpenShelf(ShopShelf.Toy)); break;
                    case ShopEntry.Care: Add("Thuốc, vitamin · Chữa bệnh, thêm sức", UiIcon.Medicine, () => OpenShelf(ShopShelf.Care)); break;
                    case ShopEntry.Bag: Add("Túi đồ" + (kinds > 0 ? " · Đang có " + kinds + " loại món" : " · Đang trống"), UiIcon.Bag, OpenBag); break;
                    case ShopEntry.Stone: Add("Đá chọn hệ · 5 viên cho 5 hệ, dùng 1 lần", UiIcon.Stone, OpenStones); break;
                    case ShopEntry.Gems:
                        if (GemsShown) Add(GemWallet.Name + " · Đang có " + _services.Get<IGemWallet>().Gems, UiIcon.Gem, () => OpenGems());
                        break;
                    case ShopEntry.Seeds: Add("Hạt giống cho vườn rau...", UiIcon.Leaf, OpenSeeds); break;
                    case ShopEntry.GardenToys: Add("Đồ chơi trong vườn (mua 1 lần, có mãi)...", UiIcon.Ball, OpenToys); break;
                    case ShopEntry.Accessories: Add("Phụ kiện cho bé...", UiIcon.Gift, OpenAccessories); break;
                    case ShopEntry.Decor: Add("Trang trí vườn...", UiIcon.Home, OpenDecor); break;
                    case ShopEntry.AdCoins:
                        AdRefusal coinAd = eco.CanWatchAd(AdReward.Coins);
                        Add("Xem quảng cáo · +" + e.AdCoins + " Coin", UiIcon.Play, () => WatchAd(AdReward.Coins), coinAd == AdRefusal.None ? null : AdNote(coinAd));
                        break;
                    case ShopEntry.AdEnergy:
                        AdRefusal energyAd = eco.CanWatchAd(AdReward.Energy);
                        Add("Xem quảng cáo · +" + e.AdEnergy.ToString("0") + " năng lượng", UiIcon.Play, () => WatchAd(AdReward.Energy), energyAd == AdRefusal.None ? null : AdNote(energyAd));
                        break;
                }
            string food = FoodSummary(shop);
            string body = "Bạn có " + eco.Coins + " Coin" + (Features.ShopAds ? " · quảng cáo còn " + eco.AdsLeftToday + "/" + eco.MaxAdsPerDay + " lượt hôm nay" : "") + "\n" +
                          (food.Length > 0 ? "Đồ ăn trong túi: " + food : "Túi hết đồ ăn: mua ở kệ Thức ăn để cho bé ăn ở khay chòi ăn");
            GardenUi.ShowGrid("Quầy hàng", body, tiles, GardenUi.GridKind.Icon, i =>
            {
                if (i >= 0) actions[i]?.Invoke();
            });
        }

        /// <summary>"4 bát hạt, 2 chén sữa" (thức ăn đang có trong túi), rỗng = hết.</summary>
        private static string FoodSummary(ShopService shop)
        {
            var parts = new List<string>();
            foreach (ShopGoodDef d in shop.InBag(ShopShelf.Food)) parts.Add(shop.Count(d.Good) + " " + d.Unit + " " + d.Name.ToLowerInvariant());
            return string.Join(", ", parts);
        }

        private static string ShelfBody(ShopShelf shelf, ShopService shop, int coins)
        {
            switch (shelf)
            {
                case ShopShelf.Food:
                    return "Bạn có " + coins + " Coin · mua về cất trong túi, cho ăn ở khay chòi ăn" +
                           (coins < ShopCatalog.CheapestFoodPrice ? "\nHết tiền mà hết đồ ăn: khay vẫn có bát cứu đói (còn " + shop.RationsLeftToday + " bát hôm nay)" : "");
                case ShopShelf.Toy:
                    return "Bạn có " + coins + " Coin · đốt 1 lần là hết\n" +
                           "Bé gan thì ngồi ngắm, bé nhát có khi núp sau cây, chui bụi hay trốn vào góc. Xem nhiều lần bé quen dần";
                default:
                    return "Bạn có " + coins + " Coin · cất trong túi, cần lúc nào dùng lúc đó\n" +
                           "Thuốc cảm chữa ốm thường, thuốc đặc trị chữa cả lúc nguy kịch · vitamin mỗi ngày 1 viên có tác dụng";
            }
        }

        /// <summary>Một kệ của quầy: các món, giá, tác dụng, đang có mấy (xám nếu túi đầy / thiếu Coin).</summary>
        private static void OpenShelf(ShopShelf shelf)
        {
            if (Garden == null || InFight) return;
            var shop = _services.Get<ShopService>();
            var eco = _services.Get<EconomyService>();
            var tiles = new List<GardenUi.GridTile>();
            var goods = new List<ShopGood>();
            foreach (ShopGoodDef d in ShopCatalog.OnShelf(shelf))
            {
                ShopRefusal r = shop.CheckBuy(d.Good);
                bool gift = shop.FreeMedicineNow(d.Good);
                int have = shop.Count(d.Good), price = shop.PriceOf(d.Good);
                tiles.Add(new GardenUi.GridTile
                {
                    Name = d.Name,
                    Sub = (gift ? 1 : d.Pack) + " " + d.Unit + (have > 0 ? " · có " + have : "") + "\n" + d.Note,
                    Icon = IconOf(d.Good),
                    Price = gift ? "Tặng lần ốm đầu" : price.ToString(),
                    Locked = r == ShopRefusal.None ? null : r == ShopRefusal.NotEnoughCoins ? price + " Coin · thiếu " + Math.Max(1, price - eco.Coins) : r == ShopRefusal.BagFull ? "Túi đầy" : "Hết hàng",
                });
                goods.Add(d.Good);
            }
            GardenUi.ShowGrid(ShopCatalog.ShelfName(shelf), ShelfBody(shelf, shop, eco.Coins), tiles, GardenUi.GridKind.Goods, i =>
            {
                if (i < 0) OpenShop();
                else BuyGood(goods[i]);
            }, shelf == ShopShelf.Food ? UiIcon.Kibble : shelf == ShopShelf.Toy ? UiIcon.Lantern : UiIcon.Medicine);
        }

        private static string WhyNotBuy(ShopRefusal r)
        {
            switch (r)
            {
                case ShopRefusal.NotEnoughCoins: return "thiếu Coin";
                case ShopRefusal.BagFull: return "túi đầy món này";
                case ShopRefusal.NotSold: return "hết hàng";
                default: return r.ToString();
            }
        }

        private static void BuyGood(ShopGood g)
        {
            var shop = _services.Get<ShopService>();
            ShopGoodDef d = ShopCatalog.Of(g);
            int price = shop.PriceOf(g);
            ShopRefusal r = shop.Buy(g);
            if (r != ShopRefusal.None)
            {
                GardenUi.Toast("Chưa mua được: " + WhyNotBuy(r));
                OpenShelf(d.Shelf);
                return;
            }
            FlyFromStall(g, null);   // món bay ra khỏi quầy (có model thì thấy)
            string paid = price > 0 ? " · -" + price + " Coin · còn " + _services.Get<EconomyService>().Coins + " Coin" : " · quà lần ốm đầu";
            GardenUi.Toast("+" + (price > 0 ? d.Pack : 1) + " " + d.Unit + " " + d.Name.ToLowerInvariant() + " vào túi" + paid, 2.6f);
            if (d.Shelf != ShopShelf.Food && shop.CheckUse(g) == UseRefusal.None)   // thuốc / vitamin / pháo: hỏi dùng luôn
            {
                bool lantern = g == ShopGood.SkyLantern;
                GardenUi.ShowChoice(d.Name, lantern ? "Ghi điều ước rồi thả đèn ngay bây giờ?" : d.Shelf == ShopShelf.Toy ? "Đốt ngay trong vườn cho bé xem?" : "Cho bé dùng ngay bây giờ?",
                                    new[] { lantern ? "Ghi điều ước" : d.Shelf == ShopShelf.Toy ? "Đốt ngay" : "Dùng ngay", "Cất vào túi" },
                                    i => { if (i == 0) UseGood(g, false); else OpenShelf(d.Shelf); },
                                    null, new[] { d.Shelf == ShopShelf.Toy ? UiIcon.Flame : UiIcon.Check, UiIcon.Bag });   // nút chỉ có nét 1 màu, hình món hàng không có nét nên thành chấm trắng
                return;
            }
            OpenShelf(d.Shelf);
        }

        /// <summary>Túi đồ: thức ăn (cho ăn ở khay), thuốc / vitamin / pháo hoa (chạm để dùng).</summary>
        public static void OpenBag()
        {
            if (Garden == null || InFight) return;
            HookShop();
            var shop = _services.Get<ShopService>();
            var tiles = new List<GardenUi.GridTile>();
            var actions = new List<Action>();
            foreach (ShopGoodDef d in shop.InBag())
            {
                if (d.Shelf == ShopShelf.Food) continue;
                ShopGood g = d.Good;
                UseRefusal r = shop.CheckUse(g);
                string left = "Còn " + shop.Count(g) + " " + d.Unit;
                AdultForm stone = ElementStones.FormOf(g);
                if (stone != AdultForm.None)
                {
                    bool now = _services.Get<EvolutionService>().AsksElement;
                    tiles.Add(new GardenUi.GridTile { Name = d.Name, Icon = IconOf(g), Sub = left + " · dùng 1 lần\n" + (now ? "Chạm để dùng cho bé" : "Dùng lúc bé lên Adult") });
                    actions.Add(() =>
                    {
                        if (_services.Get<EvolutionService>().AsksElement) { UseStone(stone, OpenBag); return; }
                        GardenUi.Toast("Lúc bé đủ lớn để lên Adult, chạm vào bé là dùng được đá", 3.5f);
                        OpenBag();
                    });
                    continue;
                }
                tiles.Add(new GardenUi.GridTile
                {
                    Name = d.Name, Icon = IconOf(g), Locked = r == UseRefusal.None ? null : left + " · " + WhyNotUse(r),
                    Sub = left + "\n" + (g == ShopGood.SkyLantern ? "Chạm để thả" : d.Shelf == ShopShelf.Toy ? "Chạm để đốt" : "Chạm để cho bé dùng"),
                });
                actions.Add(() => UseGood(g, true));
            }
            bool empty = tiles.Count == 0;
            tiles.Add(new GardenUi.GridTile { Name = "Mua thêm", Sub = "Ra quầy hàng", Icon = UiIcon.Coin });
            actions.Add(OpenShop);
            string food = FoodSummary(shop);
            string body = (food.Length > 0 ? "Đồ ăn: " + food + " (cho ăn ở khay chòi ăn)" : "Hết đồ ăn: mua ở quầy, kệ Thức ăn") + (empty ? "\nChưa có thuốc, vitamin hay pháo hoa" : "");
            GardenUi.ShowGrid("Túi đồ", body, tiles, GardenUi.GridKind.Icon, i =>
            {
                if (i >= 0) actions[i]?.Invoke();
            }, UiIcon.Bag);
        }

        private static string WhyNotUse(UseRefusal r)
        {
            switch (r)
            {
                case UseRefusal.NoneLeft: return "hết rồi";
                case UseRefusal.NoPet: return "chưa có bé";
                case UseRefusal.Sleeping: return "bé đang ngủ";
                case UseRefusal.NotIll: return "bé đang khỏe";
                case UseRefusal.TooSick: return "bé nguy kịch, cần thuốc đặc trị";
                case UseRefusal.AlreadyMedicated: return "đã uống thuốc đợt này";
                case UseRefusal.NotNeeded: return "bé còn khỏe re";
                case UseRefusal.AlreadyToday: return "hôm nay uống rồi";
                case UseRefusal.AtTray: return "cho ăn ở khay chòi ăn";
                case UseRefusal.Ill: return "bé đang ốm, để bé nghỉ";
                case UseRefusal.AtEvolution: return "dùng lúc bé lên Adult";
                default: return r.ToString();
            }
        }

        private static string _wish = "";

        private static void UseGood(ShopGood g, bool backToBag)
        {
            var shop = _services.Get<ShopService>();
            ShopGoodDef d = ShopCatalog.Of(g);
            if (g == ShopGood.SkyLantern && shop.CheckUse(g) == UseRefusal.None)   // 26/12 (Dat): ghi điều ước rồi mới thả; đóng thẻ thì đèn còn nguyên
            {
                GardenUi.AskWish(wish =>
                {
                    _wish = wish;   // chỉ đi thẳng lên chiếc đèn: không lưu, không gửi đi đâu
                    UseRefusal no = shop.Use(g);
                    _wish = "";
                    if (no != UseRefusal.None) GardenUi.Toast("Chưa thả được: " + WhyNotUse(no));   // bé vừa ngủ / vừa ốm trong lúc viết
                });
                return;
            }
            UseRefusal r = shop.Use(g);
            if (r != UseRefusal.None)
            {
                GardenUi.Toast("Chưa dùng được: " + WhyNotUse(r));
                if (backToBag) OpenBag();
                return;
            }
            if (d.Shelf == ShopShelf.Toy) return;   // OnToyShow diễn + báo
            PetController pet = Garden != null ? Garden.Pet : null;
            if (pet != null && pet.Avatar != null) pet.Avatar.PlayEat();
            FlyFromStall(g, pet);
            Sfx.Play(SoundId.Gulp, 0.5f);
            EconomyConfig e = _services.Get<EconomyService>().Config;
            string what;
            switch (g)
            {
                case ShopGood.Vitamin: what = "+" + e.VitaminEnergy.ToString("0") + " năng lượng, +" + e.VitaminMood.ToString("0") + " vui"; break;
                case ShopGood.EnergyDrink: what = "+" + e.EnergyDrinkEnergy.ToString("0") + " năng lượng"; break;
                default: what = "bé đang hồi phục, nghỉ ngơi sẽ mau khỏe"; break;
            }
            GardenUi.Toast(PetName + " dùng " + d.Name.ToLowerInvariant() + ": " + what + " · còn " + shop.Count(g), 3f);
            if (backToBag) OpenBag();
        }

        /// <summary>Món bay từ quầy (vào túi lúc mua, vào miệng bé lúc dùng). Chưa có model Shop_* thì không có gì bay.</summary>
        private static void FlyFromStall(ShopGood g, PetController pet)
        {
            if (Garden == null) return;
            ShopStallView stall = UnityEngine.Object.FindAnyObjectByType<ShopStallView>();
            Vector3 from = stall != null ? stall.transform.position + Vector3.up * 1.1f
                         : pet != null ? pet.transform.position + Vector3.up * 2.2f : Vector3.zero;
            if (stall == null && pet == null) return;
            Func<Vector3> to = pet != null ? () => pet != null ? pet.MouthPosition : from
                             : (Func<Vector3>)(() => from + Vector3.up * 1.6f);
            PropFly.Launch(ShopCatalog.Of(g).Slot, Garden.transform, from, to, 0.6f, 0f, 0.8f);
        }

        /// <summary>ShopService vừa cho đốt pháo / thả đèn: vườn dựng màn diễn + bé phản ứng, dòng báo theo phản ứng.</summary>
        private static void OnToyShow(ToyShowStarted e)
        {
            if (Garden == null || Garden.Habits == null) return;
            GardenUi.Close();
            Garden.PlaySkyShow(e.Good, e.Rockets, HabitOf(e.Reaction), _wish);
            string name = PetName;
            string text;
            switch (e.Reaction)
            {
                case ShowReaction.Admire:
                    text = e.Good == ShopGood.SkyLantern ? name + " ngước nhìn đèn trời bay lên, mắt long lanh" : name + " ngồi ngắm pháo hoa, mê tít!";
                    break;
                case ShowReaction.PeekTree: text = name + " hơi sợ, núp sau gốc cây ló đầu ra xem"; break;
                case ShowReaction.HideBush: text = name + " sợ tiếng nổ, chui tọt vào bụi cây!"; break;
                default: text = name + " sợ quá, chạy vào góc trốn mất rồi..."; break;
            }
            string mood = e.MoodDelta > 0f ? " (+" + Mathf.RoundToInt(e.MoodDelta) + " vui)" : e.MoodDelta < 0f ? " (" + Mathf.RoundToInt(e.MoodDelta) + " vui)" : "";
            GardenUi.Toast(text + mood, 3.5f);
        }

        private static HabitKind HabitOf(ShowReaction r)
        {
            switch (r)
            {
                case ShowReaction.PeekTree: return HabitKind.ShowPeekTree;
                case ShowReaction.HideBush: return HabitKind.ShowHideBush;
                case ShowReaction.HideCorner: return HabitKind.ShowHideCorner;
                default: return HabitKind.ShowWatch;
            }
        }
    }
}
