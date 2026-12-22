using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Quà vừa nhận khi bé lớn (View hiện thẻ / chữ nổi). Text = câu tiếng Việt kể quà.</summary>
    public readonly struct GrowthRewarded
    {
        public readonly EvolutionStage Stage;
        public readonly int Coins;
        public readonly string Text;

        public GrowthRewarded(EvolutionStage stage, int coins, string text)
        {
            Stage = stage;
            Coins = coins;
            Text = text;
        }
    }

    /// <summary>
    /// Nhịp lớn mấy ngày đầu (Phase 23, C# thuần — Docs/PACING_PROPOSAL.md mục 3):
    ///  * Nghe các sự kiện có sẵn (chăm, ăn quả / món, chơi, hiểu ý, đi dạo, săn, sân tập, thuộc trò, nhiệm vụ) rồi cộng giờ thưởng
    ///    qua <see cref="EvolutionService.AddGrowth(GrowthSource)"/> (trần 8 giờ / ngày, bé ốm không được).
    ///  * Thưởng mỗi lần lớn: Child 30 Coin · Teen 60 Coin + 3 hạt việt quất · Adult 100 Coin + 1 đồ trang trí theo hệ ·
    ///    Ultimate 200 Coin + Vương miện (đã có thì đổi ra Coin bằng giá bán). Mỗi sao Ultimate: Coin.
    /// </summary>
    public sealed class GrowthService : IDisposable
    {
        private readonly EvolutionService _evo;
        private readonly EventBus _bus;
        private readonly GameConfig _cfg;
        private readonly ICoinWallet _wallet;
        private readonly ISeedBag _seeds;
        private readonly ICosmeticsGrant _cosmetics;
        private readonly ILog _log;
        private readonly List<IDisposable> _subs = new List<IDisposable>();

        public GrowthService(EvolutionService evo, EventBus bus, GameConfig cfg, ICoinWallet wallet = null, ISeedBag seeds = null,
                             ICosmeticsGrant cosmetics = null, ILog log = null)
        {
            _evo = evo ?? throw new ArgumentNullException(nameof(evo));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _cfg = cfg ?? throw new ArgumentNullException(nameof(cfg));
            _wallet = wallet;
            _seeds = seeds;
            _cosmetics = cosmetics;
            _log = log ?? NullLog.Instance;
            _subs.Add(bus.Subscribe<CareDone>(OnCare));
            _subs.Add(bus.Subscribe<FruitEaten>(e => Grow(GrowthSource.Fruit)));
            _subs.Add(bus.Subscribe<DishEaten>(e => Grow(GrowthSource.Dish)));
            _subs.Add(bus.Subscribe<PlayDone>(e => Grow(GrowthSource.Toy)));
            _subs.Add(bus.Subscribe<WishFulfilled>(e => Grow(GrowthSource.Wish)));
            _subs.Add(bus.Subscribe<WalkDone>(e =>
            {
                if (e.Counted) Grow(GrowthSource.Walk);   // chuyến đầu trong ngày (đủ lâu) mới thêm giờ lớn: không cày được
            }));
            _subs.Add(bus.Subscribe<TrickLearned>(e => Grow(GrowthSource.Learn)));
            _subs.Add(bus.Subscribe<QuestCompleted>(e => Grow(GrowthSource.Quest)));
            _subs.Add(bus.Subscribe<AdventureWon>(e =>
            {
                if (e.FirstClear) Grow(GrowthSource.FirstClear);
            }));
            _subs.Add(bus.Subscribe<BattleEnded>(e =>
            {
                if (e.Mode == 3 && e.Won) Grow(GrowthSource.HuntWin);   // 3 = Thám hiểm (săn quái)
                else if (e.Mode == 0 || e.Mode == 1) Grow(GrowthSource.Training);   // 0 Huấn luyện, 1 đấu Bot
            }));
            _subs.Add(bus.Subscribe<PetEvolved>(OnEvolved));
            _subs.Add(bus.Subscribe<PetUltimateStar>(e => Pay(_cfg.Economy.UltimateStarCoins, "sao Ultimate ★" + e.Stars)));
        }

        /// <summary>Xong hướng dẫn người mới lần đầu: +1 giờ lớn (App gọi khi có quà hướng dẫn).</summary>
        public double TutorialDone() => Grow(GrowthSource.Tutorial);

        /// <summary>Quà của 1 lần lớn: Coin + câu kể quà (chưa trao). Dạng Adult quyết định đồ trang trí tặng.</summary>
        public static int CoinsFor(EvolutionStage to, EconomyConfig e)
        {
            int i = (int)to - 1;
            return e.EvolveCoins != null && i >= 0 && i < e.EvolveCoins.Length ? e.EvolveCoins[i] : 0;
        }

        /// <summary>Đồ trang trí tặng khi lên Adult theo hệ: Lửa đèn lồng, Nước cối xay gió, Ánh Sáng cổng hoa, Thép ghế gỗ, Bóng Tối đèn lồng.</summary>
        public static DecorKind DecorFor(AdultForm form)
        {
            switch (form)
            {
                case AdultForm.Water: return DecorKind.Windmill;
                case AdultForm.Light: return Features.FlowerArch ? DecorKind.FlowerArch : DecorKind.Lanterns;   // 17/12: cổng hoa đang tắt
                case AdultForm.Steel: return DecorKind.Bench;
                default: return DecorKind.Lanterns;
            }
        }

        public void Dispose()
        {
            foreach (IDisposable s in _subs) s.Dispose();
            _subs.Clear();
        }

        private void OnCare(CareDone e)
        {
            if (e.Result != CareResult.Ok) return;
            switch (e.Kind)
            {
                case CareKind.Feed: Grow(GrowthSource.Feed); break;
                case CareKind.Bathe: Grow(GrowthSource.Bath); break;
                case CareKind.Sleep: Grow(GrowthSource.Sleep); break;
                case CareKind.Pet: Grow(GrowthSource.Stroke); break;
                case CareKind.Workout: Grow(GrowthSource.Training); break;
            }
        }

        private double Grow(GrowthSource s) => _evo.AddGrowth(s);

        private void OnEvolved(PetEvolved e)
        {
            int coins = CoinsFor(e.To, _cfg.Economy);
            var parts = new List<string>();
            if (coins > 0) parts.Add("+" + coins + " Coin");
            switch (e.To)
            {
                case EvolutionStage.Teen:
                    int n = _cfg.Economy.TeenBlueberrySeeds;
                    if (n > 0 && _seeds != null)
                    {
                        _seeds.AddSeeds(CropKind.Blueberry, n);
                        parts.Add(n + " hạt việt quất");
                    }
                    break;
                case EvolutionStage.Adult:
                    if (_cosmetics != null)
                    {
                        DecorKind d = DecorFor(e.Form);
                        if (_cosmetics.Grant(d)) parts.Add("1 " + DecorName(d) + " cho vườn");
                        else coins += Math.Max(0, _cosmetics.PriceOf(d));   // đã có: đổi ra Coin
                    }
                    break;
                case EvolutionStage.Ultimate:
                    if (_cosmetics != null)
                    {
                        // phụ kiện đang gác (Features.DurableGoods): không có chỗ đeo / xem phụ kiện → tặng Coin thay vương miện
                        if (!Features.DurableGoods) coins += Math.Max(0, _cfg.Economy.UltimateGiftCoins);
                        else if (_cosmetics.Grant(AccessoryKind.Crown)) parts.Add("Vương miện");
                        else coins += Math.Max(0, _cosmetics.PriceOf(AccessoryKind.Crown));
                    }
                    break;
            }
            if (coins > 0 && parts.Count > 0) parts[0] = "+" + coins + " Coin";
            Pay(coins, "lên " + e.To);
            string text = parts.Count > 0 ? "Quà lớn lên: " + string.Join(" · ", parts) : null;
            _log.Info("[PawAI] Bé lên " + e.To + (text != null ? " · " + text : ""));
            _bus.Publish(new GrowthRewarded(e.To, coins, text));
        }

        private void Pay(int coins, string reason)
        {
            if (coins > 0) _wallet?.Add(coins, reason);
        }

        private static string DecorName(DecorKind d)
        {
            switch (d)
            {
                case DecorKind.Lanterns: return "dây đèn lồng";
                case DecorKind.Bench: return "ghế gỗ";
                case DecorKind.Windmill: return "cối xay gió";
                default: return "cổng hoa";
            }
        }
    }
}
