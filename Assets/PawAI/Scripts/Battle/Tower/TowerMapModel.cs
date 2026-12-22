using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>Trạng thái 1 tầng trên bản đồ: đã qua / tầng đang tới lượt / còn khóa.</summary>
    public enum TowerNodeState { Cleared = 0, Current = 1, Locked = 2 }

    /// <summary>1 khoản thưởng của tầng (thẻ tầng liệt kê, khoản đã lấy thì mờ đi).</summary>
    public enum TowerPrizeKind { FirstClear = 0, NewStar = 1, Trial = 2, BossChest = 3, Title = 4, Repeat = 5 }

    public readonly struct TowerPrize
    {
        public readonly TowerPrizeKind Kind;
        public readonly int Coins;
        public readonly bool Taken;

        public TowerPrize(TowerPrizeKind kind, int coins, bool taken)
        {
            Kind = kind;
            Coins = coins;
            Taken = taken;
        }
    }

    /// <summary>Mọi thứ bản đồ cần vẽ cho 1 tầng (đọc 1 lần từ TowerService).</summary>
    public sealed class TowerNodeInfo
    {
        public TowerFloor Floor;
        public TowerNodeState State;
        public int Stars;
        public bool TrialDone;

        /// <summary>Hệ của đối thủ (bé nhiễm bóng); None = quái hoặc bé nhỏ chưa có hệ.</summary>
        public BattleElement Element;

        /// <summary>Quái không mang hệ nhưng sợ / kháng 1 hệ.</summary>
        public BattleElement Weak, Resist;

        /// <summary>+1 = đòn hệ của bé mình đau hơn ở tầng này, -1 = bất lợi, 0 = ngang.</summary>
        public int Match;

        /// <summary>Coin nhận nếu thắng ngay bây giờ (lần đầu, hoặc đánh lại) + rương trùm nếu chưa mở.</summary>
        public int Coins, ChestCoins;

        public bool Cleared => State == TowerNodeState.Cleared;
        public bool Current => State == TowerNodeState.Current;
        public bool Locked => State == TowerNodeState.Locked;
    }

    /// <summary>Luật hiển thị của bản đồ tháp (C# thuần, có test): trạng thái tầng, khắc hệ, danh sách thưởng.</summary>
    public static class TowerMapModel
    {
        public static TowerNodeState StateOf(TowerService tower, int floor) =>
            tower.Cleared(floor) ? TowerNodeState.Cleared : tower.IsUnlocked(floor) ? TowerNodeState.Current : TowerNodeState.Locked;

        /// <summary>Khối mở khi trùm khối trước đã bị hạ (khối 0 luôn mở).</summary>
        public static bool BlockOpen(TowerService tower, int block) => block <= 0 || tower.Cleared(block * TowerConfig.BlockSize);

        public static TowerNodeInfo Node(TowerService tower, int floor, BattleElement mine)
        {
            TowerFloor f = TowerBook.Get(floor);
            var n = new TowerNodeInfo
            {
                Floor = f,
                State = StateOf(tower, floor),
                Stars = tower.StarsOf(floor),
                TrialDone = tower.TrialDone(floor),
                Element = TowerFights.FoeElementFor(f, mine),
                Match = MatchFor(f, mine),
            };
            if (f.Monster)
            {
                MonsterDef m = MonsterBook.Get(f.MonsterKind);
                n.Weak = m.Weak;
                n.Resist = m.Resist;
            }
            n.Coins = n.Cleared ? RepeatCoins(floor, tower.Config) : f.Coins;
            n.ChestCoins = f.Boss && !tower.BossChestTaken(f.Block) ? tower.BossChestCoins(f.Block) : 0;
            return n;
        }

        /// <summary>Bé mình lợi (+1) hay bất lợi (-1) về hệ: bé nhiễm bóng theo vòng khắc 5 hệ, quái theo hệ nó sợ / kháng.</summary>
        public static int MatchFor(TowerFloor f, BattleElement mine)
        {
            if (mine == BattleElement.None) return 0;
            if (!f.Monster) return DuelElements.Match(mine, TowerFights.FoeElementFor(f, mine));
            MonsterDef m = MonsterBook.Get(f.MonsterKind);
            return m.Weak == mine ? 1 : m.Resist == mine ? -1 : 0;
        }

        public static int RepeatCoins(int floor, TowerConfig c) => 1 + floor / Math.Max(1, c.RepeatPer);

        /// <summary>Coin thêm khi đạt đủ 3 sao trong 1 trận, đang có `stars` sao (chưa qua = 0; đã đủ thì trả tổng 2 sao thêm để hiện mờ).</summary>
        public static int StarCoins(TowerFloor f, int stars, TowerConfig c)
        {
            if (stars > 0 && stars < 3) return (int)Math.Round((3 - stars) * c.NewStarCoins * f.Coins);
            return (int)Math.Round(f.Coins + 2f * c.NewStarCoins * f.Coins) - f.Coins;   // cùng cách làm tròn với TowerService.Complete
        }

        /// <summary>Thưởng của tầng, đúng số TowerService.Complete sẽ cộng: lần đầu, đủ 3 sao, thử thách, rương trùm + danh hiệu, đánh lại.</summary>
        public static List<TowerPrize> Prizes(TowerService tower, int floor)
        {
            TowerFloor f = TowerBook.Get(floor);
            TowerConfig c = tower.Config;
            bool cleared = tower.Cleared(floor);
            var l = new List<TowerPrize> { new TowerPrize(TowerPrizeKind.FirstClear, f.Coins, cleared) };
            l.Add(new TowerPrize(TowerPrizeKind.NewStar, StarCoins(f, tower.StarsOf(floor), c), tower.StarsOf(floor) >= 3));
            if (f.Trial != TowerTrial.None)
                l.Add(new TowerPrize(TowerPrizeKind.Trial, (int)Math.Round(c.TrialCoins * f.Coins), tower.TrialDone(floor)));
            if (f.Boss)
            {
                bool open = tower.BossChestTaken(f.Block);
                l.Add(new TowerPrize(TowerPrizeKind.BossChest, tower.BossChestCoins(f.Block), open));
                l.Add(new TowerPrize(TowerPrizeKind.Title, 0, open));
            }
            if (cleared) l.Add(new TowerPrize(TowerPrizeKind.Repeat, RepeatCoins(floor, c), tower.RepeatsLeftToday <= 0));
            return l;
        }
    }

    /// <summary>
    /// Bố cục cột tháp (đơn vị UI, y tính từ chân tháp lên): chân tháp → từng khối [bảng tên + 9 tầng + tầng trùm cao hơn] → chóp tháp.
    /// Khối chưa mở co lại thành 1 đoạn niêm phong. Bản đồ chỉ dựng khối đang ở gần khung nhìn.
    /// </summary>
    public sealed class TowerMapLayout
    {
        public const float FloorH = 196f, BossH = 350f, PlateH = 178f, SealedH = 400f;

        /// <summary>Chừa dưới tầng 1 (thẻ tầng che đáy màn) và trên tầng 100 (chóp tháp, thanh trên che đỉnh màn).</summary>
        public const float BaseH = 760f, TopH = 1000f;

        private readonly bool[] _open;
        private readonly float[] _y;

        public int Blocks => _open.Length;
        public float Total { get; }

        public TowerMapLayout(Func<int, bool> blockOpen, int blocks)
        {
            _open = new bool[blocks];
            _y = new float[blocks];
            float y = BaseH;
            for (int b = 0; b < blocks; b++)
            {
                _open[b] = blockOpen(b);
                _y[b] = y;
                y += BlockH(b);
            }
            Total = y + TopH;
        }

        public bool Open(int block) => _open[block];
        public float BlockY(int block) => _y[block];
        public float BlockH(int block) => _open[block] ? PlateH + (TowerConfig.BlockSize - 1) * FloorH + BossH : SealedH;

        /// <summary>Mép dưới của tầng trong khối (k = 1..10), tính từ đáy khối.</summary>
        public static float FloorInBlock(int k) => PlateH + (k - 1) * FloorH;

        public static float HeightOf(int k) => k >= TowerConfig.BlockSize ? BossH : FloorH;

        /// <summary>Giữa tầng `floor` (khối còn niêm phong thì trả giữa đoạn niêm phong).</summary>
        public float FloorY(int floor)
        {
            int b = Math.Max(0, Math.Min(Blocks - 1, (floor - 1) / TowerConfig.BlockSize)), k = (floor - 1) % TowerConfig.BlockSize + 1;
            return _open[b] ? _y[b] + FloorInBlock(k) + HeightOf(k) * 0.5f : _y[b] + SealedH * 0.5f;
        }

        /// <summary>Khối ở độ cao y.</summary>
        public int BlockAt(float y)
        {
            for (int b = Blocks - 1; b > 0; b--)
                if (y >= _y[b]) return b;
            return 0;
        }

        /// <summary>Cuộn bao nhiêu để độ cao y nằm cách đáy màn `fromBottom`, kẹp trong tháp.</summary>
        public float ScrollTo(float y, float viewH, float fromBottom) => Math.Max(0f, Math.Min(Math.Max(0f, Total - viewH), y - fromBottom));

        /// <summary>Khối có lọt vào khung nhìn [scroll - lề, scroll + viewH + lề] không.</summary>
        public bool Visible(int block, float scroll, float viewH, float margin) =>
            _y[block] <= scroll + viewH + margin && _y[block] + BlockH(block) >= scroll - margin;
    }
}
