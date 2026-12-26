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
    /// Đá chọn hệ (GDD G89) + mua bằng tiền thật (G90), phần giao diện. Dat 26/12: "Đến lúc thú trưởng thành chọn hệ thì sẽ hỏi họ có muốn mua đá để tiến
    /// hóa theo hệ mong muốn không, nếu không sẽ tiến hóa theo rule hiện tại."
    /// Chạm bé Teen đang chờ lớn → 2 ô ngang hàng: để bé tự chọn / dùng đá → (chưa có đá: mua) → 5 hệ → xác nhận → lễ tiến hóa.
    /// Mọi thẻ là bong bóng đóng được: đóng là chưa quyết, bé cứ chờ ở Teen, vẫn chơi bình thường.
    /// </summary>
    public static partial class SceneFlow
    {
        private static bool _stoneHooked, _moneyAsked;

        /// <summary>Việc làm tiếp khi đá mua bằng tiền vừa tới túi (chỉ khi người chơi còn đang chờ ở bước đó).</summary>
        private static Action _afterStone;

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

        /// <summary>Bé sắp lên Adult: hỏi. Trả false = không cần hỏi, cứ làm lễ.</summary>
        private static bool AskElement()
        {
            if (Garden == null || InFight || _services == null) return false;
            var evo = _services.Get<EvolutionService>();
            if (!evo.AsksElement) return false;
            evo.ClearChoice();
            var pay = _services.Get<PaymentService>();
            string money = pay.CheckBuy(StoreProducts.Stone) == PayBlock.NotOffered ? null : pay.PriceOf(StoreProducts.Stone);
            StoneCards.Ask(PetName, evo.LeaningForm, FormName(evo.LeaningForm), evo.Stones, CoinText(ShopCatalog.Of(ShopGood.ElementStone).Price), money, i =>
            {
                if (i == 0) Grow();
                else if (i == 1 && _services.Get<EvolutionService>().Stones > 0) PickElement();
                else if (i == 1) OpenStone(PickElement);
            });
            return true;
        }

        /// <summary>5 hệ ngang hàng, chọn xong hỏi lại 1 lần vì đá dùng rồi không lấy lại được.</summary>
        private static void PickElement()
        {
            if (Garden == null || InFight) return;
            var evo = _services.Get<EvolutionService>();
            if (!evo.AsksElement) return;   // bé vừa ốm / vừa mất trong lúc mua: đá nằm trong túi chờ lần sau
            StoneCards.Pick(PetName, evo.Stones, FormName, f =>
            {
                if (f == AdultForm.None) { AskElement(); return; }
                StoneCards.Confirm(PetName, f, FormName(f), yes =>
                {
                    if (!yes) { PickElement(); return; }
                    if (!_services.Get<EvolutionService>().ChooseElement(f)) { GardenUi.Toast("Chưa dùng được đá lúc này"); return; }
                    Grow();
                });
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

        /// <summary>Thẻ mua đá: bằng Coin hoặc bằng tiền. `after` = làm tiếp khi có đá (null = mua để dành ở quầy).</summary>
        public static void OpenStone(Action after = null)
        {
            if (Garden == null || InFight) return;
            HookShop();
            var shop = _services.Get<ShopService>();
            var eco = _services.Get<EconomyService>();
            var pay = _services.Get<PaymentService>();
            var evo = _services.Get<EvolutionService>();
            var pets = _services.Get<PetService>();
            ShopRefusal r = shop.CheckBuy(ShopGood.ElementStone);
            int price = shop.PriceOf(ShopGood.ElementStone);
            PayBlock b = pay.CheckBuy(StoreProducts.Stone);
            bool settled = pets.HasPet && evo.Stage >= EvolutionStage.Adult;   // bé đã có hệ: đừng mời trả tiền thật cho món chưa dùng được
            string noMoney = b == PayBlock.None ? settled ? "Bé đã có hệ" : null : WhyNotPay(b);
            StoneCards.Buy(eco.Coins, shop.Count(ShopGood.ElementStone), price,
                           r == ShopRefusal.None ? null : r == ShopRefusal.BagFull ? "Túi đầy" : "Thiếu " + CoinText(price - eco.Coins),
                           b == PayBlock.NotOffered ? null : pay.PriceOf(StoreProducts.Stone) ?? "", noMoney, settled, pay.IsTest, i =>
            {
                if (i < 0)
                {
                    if (after == null) OpenShop();
                    else AskElement();
                    return;
                }
                if (i == 0)
                {
                    ShopRefusal no = shop.Buy(ShopGood.ElementStone);
                    if (no != ShopRefusal.None)
                    {
                        GardenUi.Toast("Chưa mua được: " + WhyNotBuy(no));
                        OpenStone(after);
                        return;
                    }
                    GardenUi.Toast("+1 đá chọn hệ vào túi · -" + CoinText(price), 2.6f);
                    if (after != null) after();
                    else OpenStone();
                    return;
                }
                if (noMoney != null)
                {
                    GardenUi.Toast(settled ? "Bé đã có hệ rồi, đá chỉ dùng được cho bé sau" : noMoney + ", bạn thử lại sau nhé");
                    OpenStone(after);
                    return;
                }
                _afterStone = after ?? (() => OpenStone());
                _moneyAsked = true;
                if (pay.Buy(StoreProducts.Stone) == PayBlock.None) return;
                _afterStone = null;
                GardenUi.Toast("Chưa mở được bảng thanh toán, bạn thử lại sau nhé");
            });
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
            string item = ShopCatalog.Of(e.Product.Good).Name.ToLowerInvariant();
            switch (e.Step)
            {
                case PayStep.Delivered:
                    Sfx.Play(SoundId.Treasure, 0.5f);
                    Action next = _afterStone;
                    _afterStone = null;
                    _moneyAsked = false;
                    _careToasts.Insert(0, "+" + e.Product.Count + " " + item + " vào túi. Cảm ơn bạn!");
                    _careToastFree = 0f;
                    FlushCareNews();   // đang đánh / đi dạo thì báo khi về vườn
                    if (next != null && Garden != null && !InFight && !_inCeremony && !GardenUi.IsOpen) next();
                    break;
                case PayStep.Waiting:
                    if (_moneyAsked) GardenUi.Toast("Đã nhận thanh toán. Chưa nối được máy chủ nên " + item + " sẽ tự vào túi khi có mạng", 5f);
                    _moneyAsked = false;   // báo 1 lần, các lần hỏi lại sau thì im
                    _afterStone = null;
                    break;
                case PayStep.Deferred:
                    GardenUi.Toast("Đơn đang chờ duyệt. Duyệt xong " + item + " sẽ tự vào túi", 5f);
                    _afterStone = null;
                    _moneyAsked = false;
                    break;
                case PayStep.Cancelled:
                case PayStep.Failed:
                    GardenUi.Toast(e.Step == PayStep.Cancelled ? "Đã thôi mua, bạn chưa bị trừ tiền" : "Chưa mua được, bạn chưa bị trừ tiền", 3.5f);
                    _moneyAsked = false;
                    _afterStone = null;
                    break;
                case PayStep.Rejected:
                    if (_moneyAsked) GardenUi.Toast("Cửa hàng chưa xác nhận đơn này nên " + item + " chưa vào túi. Nếu tiền đã bị trừ, bạn yêu cầu hoàn tiền ở cửa hàng nhé", 7f);
                    _moneyAsked = false;
                    _afterStone = null;
                    break;
            }
        }
    }
}
