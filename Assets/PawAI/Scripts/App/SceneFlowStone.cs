using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Economy;
using PawAI.Garden.View;
using PawAI.Pet;

namespace PawAI.App
{
    /// <summary>
    /// Đá chọn hệ (GDD G89) + mua Ngọc Mắt Mèo bằng tiền thật (G90), phần giao diện. Dat 26/12: "Đến lúc thú trưởng thành chọn hệ thì sẽ hỏi họ có muốn mua đá để tiến
    /// hóa theo hệ mong muốn không, nếu không sẽ tiến hóa theo rule hiện tại."
    /// Chạm bé Teen đang chờ lớn → 2 ô ngang hàng: để bé tự chọn / dùng đá → 5 viên đá theo hệ (chưa có viên đó: mua bằng Coin hoặc Ngọc, thiếu Ngọc thì mua Ngọc) → xác nhận → lễ tiến hóa.
    /// Mọi thẻ là bong bóng đóng được: đóng là chưa quyết, bé cứ chờ ở Teen, vẫn chơi bình thường.
    /// </summary>
    public static partial class SceneFlow
    {
        private static bool _stoneHooked, _moneyAsked;

        /// <summary>Việc làm tiếp khi Ngọc vừa mua tới ví (chỉ khi người chơi còn đang chờ ở bước đó).</summary>
        private static Action _afterGems;

        /// <summary>Đang mua Ngọc cho 1 món mà thôi / hỏng: về lại chỗ bán món đó (battle pass). null = ở lại vườn.</summary>
        private static Action _quitGems;

        private static void HookStone()
        {
            PetController.AskBeforeGrowing = AskElement;
            if (_stoneHooked || _services == null) return;
            _stoneHooked = true;
            _services.Get<EventBus>().Subscribe<PaymentStepped>(OnPayment);
        }

        private static string CoinText(int coins) => coins.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.') + " Coin";

        private static string FormName(AdultForm f)
        {
            PetService pets = _services.Get<PetService>();
            return SpeciesForms.DisplayName(pets.HasPet ? pets.Current.Dna : null, EvolutionStage.Adult, f);
        }

        private static string StonePriceText => CoinText(ShopCatalog.StonePrice) + (GemsShown ? " hoặc " + ShopCatalog.StoneGems + " " + GemWallet.Short : "");

        /// <summary>Số đá chưa chọn hệ (quà battle pass) đang có.</summary>
        private static int GiftStones => _services.Get<ShopService>().Count(ShopGood.StoneAny);

        /// <summary>Vừa nhận đá quà (battle pass) hoặc chạm nó trong túi: chọn 1 trong 5 viên. Đóng thẻ thì viên đá nằm trong túi, chọn sau cũng được.</summary>
        private static void PickGiftStone(Action back)
        {
            if (Garden == null || InFight) return;
            if (GiftStones <= 0) { back(); return; }
            StoneCards.Gift(_services.Get<EvolutionService>().StonesOf, f =>
            {
                if (f == AdultForm.None)
                {
                    GardenUi.Toast("Viên đá nằm trong túi đồ, bạn chọn hệ lúc nào cũng được", 3.5f);
                    back();
                    return;
                }
                StoneCards.ConfirmGift(f, FormName(f), yes =>
                {
                    if (!yes) { PickGiftStone(back); return; }
                    if (_services.Get<ShopService>().PickStone(f)) GardenUi.Toast("+1 " + StoneCards.StoneName(f) + " vào túi", 3f);
                    back();
                });
            });
        }

        /// <summary>Bé sắp lên Adult: hỏi. Trả false = không cần hỏi, cứ làm lễ.</summary>
        private static bool AskElement()
        {
            if (Garden == null || InFight || _services == null) return false;
            var evo = _services.Get<EvolutionService>();
            if (!evo.AsksElement) return false;
            evo.ClearChoice();
            StoneCards.Ask(PetName, evo.LeaningForm, FormName(evo.LeaningForm), evo.StonesOf, GiftStones, StonePriceText, i =>
            {
                if (i == 0) Grow();
                else if (i == 1) PickElement();
            });
            return true;
        }

        /// <summary>5 viên đá ngang hàng: có viên nào thì dùng được viên đó, chưa có thì mua đúng viên đó.</summary>
        private static void PickElement()
        {
            if (Garden == null || InFight) return;
            var evo = _services.Get<EvolutionService>();
            if (!evo.AsksElement) return;   // bé vừa ốm / vừa mất trong lúc mua: đá nằm trong túi chờ lần sau
            StoneCards.Pick(PetName, evo.StonesOf, GiftStones, FormName, StonePriceText, f =>
            {
                if (f == AdultForm.None) AskElement();
                else if (GiftStones > 0 || _services.Get<EvolutionService>().StonesOf(f) > 0) UseStone(f, PickElement);
                else BuyStone(f, true);
            });
        }

        /// <summary>Hỏi lại 1 lần rồi dùng: đá dùng xong là hết, hệ theo bé mãi.</summary>
        private static void UseStone(AdultForm f, Action back)
        {
            if (Garden == null || InFight || !_services.Get<EvolutionService>().AsksElement) return;
            StoneCards.Confirm(PetName, f, FormName(f), yes =>
            {
                if (!yes) { back(); return; }
                var e = _services.Get<EvolutionService>();
                if (e.StonesOf(f) == 0) _services.Get<ShopService>().PickStone(f);   // dùng viên chưa chọn hệ: thành viên của hệ này
                if (!e.ChooseElement(f)) { GardenUi.Toast("Chưa dùng được đá lúc này"); return; }
                Grow();
            });
        }

        private static void Grow()
        {
            PetController pet = Garden != null ? Garden.Pet : null;
            if (pet != null && pet.StartGrowing()) return;
            _services.Get<EvolutionService>().ClearChoice();
            GardenUi.Toast(PetName + " chưa lớn được lúc này. Bé đang ốm thì chữa khỏi trước nhé");
        }

        // ------------------------------------------------------------------ mua đá

        /// <summary>Bản này có Ngọc không: bán được, hoặc người chơi còn Ngọc từ trước.</summary>
        private static bool GemsShown =>
            _services.Get<IGemWallet>().Gems > 0 || _services.Get<PaymentService>().CheckBuy(StoreProducts.Gems50) != PayBlock.NotOffered;

        /// <summary>Kệ đá ở quầy hàng: 5 viên, đang có mấy viên mỗi hệ. Chạm viên nào thì mua viên đó để dành.</summary>
        public static void OpenStones()
        {
            if (Garden == null || InFight) return;
            HookShop();
            var evo = _services.Get<EvolutionService>();
            StoneCards.Shelf(_services.Get<EconomyService>().Coins, GemsShown ? _services.Get<IGemWallet>().Gems : -1, evo.StonesOf, StonePriceText, Settled, f =>
            {
                if (f == AdultForm.None) OpenShop();
                else BuyStone(f, false);
            });
        }

        /// <summary>Bé hiện tại đã có hệ: nói trước là đá để dành cho bé sau.</summary>
        private static bool Settled => _services.Get<PetService>().HasPet && _services.Get<EvolutionService>().Stage >= EvolutionStage.Adult;

        /// <summary>Thẻ mua viên đá hệ `f`: bằng Coin hoặc bằng Ngọc. `growing` = bé đang chờ lớn: mua xong hỏi dùng luôn; không thì về kệ đá.</summary>
        private static void BuyStone(AdultForm f, bool growing)
        {
            if (Garden == null || InFight) return;
            var shop = _services.Get<ShopService>();
            var eco = _services.Get<EconomyService>();
            var gems = _services.Get<IGemWallet>();
            Action back = growing ? (Action)PickElement : OpenStones;
            ShopGoodDef d = ShopCatalog.Of(ElementStones.Of(f));
            ShopRefusal r = shop.CheckBuy(d.Good);
            int price = shop.PriceOf(d.Good);
            StoneCards.Buy(f, FormName(f), eco.Coins, GemsShown ? gems.Gems : -1, shop.Count(d.Good), price, d.GemPrice,
                           r == ShopRefusal.None ? null : r == ShopRefusal.BagFull ? "Túi đầy" : "Thiếu " + CoinText(price - eco.Coins),
                           r == ShopRefusal.BagFull ? "Túi đầy" : null, Settled, i =>
            {
                if (i < 0) { back(); return; }
                if (i == 1 && shop.CheckBuyWithGems(d.Good, gems) == ShopRefusal.NotEnoughCoins)   // thiếu Ngọc: sang thẻ mua Ngọc, mua xong quay lại đây
                {
                    OpenGems(() => BuyStone(f, growing));
                    return;
                }
                ShopRefusal no = i == 0 ? shop.Buy(d.Good) : shop.BuyWithGems(d.Good, gems);
                if (no != ShopRefusal.None)
                {
                    GardenUi.Toast("Chưa mua được: " + WhyNotBuy(no));
                    BuyStone(f, growing);
                    return;
                }
                GardenUi.Toast("+1 " + d.Name + " vào túi · -" + (i == 0 ? CoinText(price) : d.GemPrice + " " + GemWallet.Short), 2.6f);
                if (growing && _services.Get<EvolutionService>().AsksElement) UseStone(f, PickElement);
                else OpenStones();
            });
        }

        // ------------------------------------------------------------------ mua Ngọc bằng tiền thật

        /// <summary>
        /// Thẻ mua Ngọc Mắt Mèo, chỗ duy nhất hiện tiền thật. Tính năng khác thiếu Ngọc thì gọi hàm này. `after` = làm tiếp khi Ngọc tới ví hoặc khi đóng thẻ
        /// (thường là mở lại thẻ vừa rồi); null = về quầy hàng. `need` = đang thiếu Ngọc để mua món gì: thẻ ghi còn thiếu bao nhiêu, đóng thẻ thì về need.Cancel.
        /// </summary>
        public static void OpenGems(Action after = null, GemNeed need = null)
        {
            if (Garden == null || InFight) return;
            var pay = _services.Get<PaymentService>();
            Action back = after ?? OpenShop;
            PayBlock b = pay.CheckBuy(StoreProducts.Gems50);
            if (b == PayBlock.NotOffered)
            {
                GardenUi.Toast("Bản này chưa bán Ngọc", 3f);
                back();
                return;
            }
            var packs = new List<GemPack>();
            foreach (StoreProduct p in StoreProducts.All) packs.Add(new GemPack { Gems = p.Gems, Price = pay.PriceOf(p.Id) });
            string blocked = b == PayBlock.None ? null : WhyNotPay(b);
            GemCards.Packs(_services.Get<IGemWallet>().Gems, packs, blocked, pay.IsTest, i =>
            {
                if (i < 0)
                {
                    (need?.Cancel ?? back)();
                    return;
                }
                if (blocked != null)
                {
                    GardenUi.Toast(blocked + ", bạn thử lại sau nhé");
                    OpenGems(after, need);
                    return;
                }
                _afterGems = back;
                _quitGems = need?.Cancel;
                _moneyAsked = true;
                if (pay.Buy(StoreProducts.All[i].Id) == PayBlock.None) return;
                _afterGems = null;
                _moneyAsked = false;
                GardenUi.Toast("Chưa mở được bảng thanh toán, bạn thử lại sau nhé");
            }, need);
        }

        private static string WhyNotPay(PayBlock b)
        {
            switch (b)
            {
                case PayBlock.Connecting: return "Đang nối cửa hàng";
                case PayBlock.NoServer: return "Cần nối máy chủ";
                case PayBlock.Busy: return "Đơn trước đang chờ";
                default: return "Cửa hàng đang bận";
            }
        }

        private static void OnPayment(PaymentStepped e)
        {
            if (e.Product == null) return;
            string item = e.Product.Gems + " " + GemWallet.Short;
            switch (e.Step)
            {
                case PayStep.Delivered:
                    Sfx.Play(SoundId.Treasure, 0.5f);
                    Action next = _afterGems;
                    _afterGems = null;
                    _moneyAsked = false;
                    _careToasts.Insert(0, "+" + item + " vào ví. Cảm ơn bạn!");
                    _careToastFree = 0f;
                    FlushCareNews();   // đang đánh / đi dạo thì báo khi về vườn
                    if (next != null && Garden != null && !InFight && !_inCeremony && !GardenUi.IsOpen) next();
                    break;
                case PayStep.Waiting:
                    if (_moneyAsked) GardenUi.Toast("Đã nhận thanh toán. Chưa nối được máy chủ nên " + item + " sẽ tự vào ví khi có mạng", 5f);
                    _moneyAsked = false;   // báo 1 lần, các lần hỏi lại sau thì im
                    _afterGems = null;
                    break;
                case PayStep.Deferred:
                    GardenUi.Toast("Đơn đang chờ duyệt. Duyệt xong " + item + " sẽ tự vào ví", 5f);
                    _afterGems = null;
                    _moneyAsked = false;
                    break;
                case PayStep.Cancelled:
                case PayStep.Failed:
                    GardenUi.Toast(e.Step == PayStep.Cancelled ? "Đã thôi mua, bạn chưa bị trừ tiền" : "Chưa mua được, bạn chưa bị trừ tiền", 3.5f);
                    bool asked = _moneyAsked;
                    _moneyAsked = false;
                    _afterGems = null;
                    if (asked && _quitGems != null && Garden != null && !InFight && !_inCeremony && !GardenUi.IsOpen) _quitGems();
                    break;
                case PayStep.Rejected:
                    if (_moneyAsked) GardenUi.Toast("Cửa hàng chưa xác nhận đơn này nên " + item + " chưa vào ví. Nếu tiền đã bị trừ, bạn yêu cầu hoàn tiền ở cửa hàng nhé", 7f);
                    _moneyAsked = false;
                    _afterGems = null;
                    break;
            }
        }
    }
}
