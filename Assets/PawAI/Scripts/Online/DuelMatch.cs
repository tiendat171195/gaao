using System.Collections.Generic;
using PawAI.Battle;

namespace PawAI.Online
{
    /// <summary>
    /// 1 trận 1vs1 chạy ở máy chủ (C# thuần; máy chủ chỉ bọc thêm phần mạng). Máy chủ là trọng tài:
    ///  * Lệnh người thật gửi lên được giữ lại: hướng chạy lấy cái mới nhất, thao tác xếp hàng (tối đa <see cref="MaxPendingActions"/>);
    ///    mỗi bước mỗi bên áp tối đa 1 lệnh (bên 0 trước, bên 1 sau) rồi chạy bước.
    ///  * Bên là người chơi ảo thì <see cref="IDuelController"/> (BotController) nghĩ ngay trên máy chủ, qua đúng cổng lệnh như người.
    ///  * Lệnh nào đổi hướng chạy hoặc có thao tác thì ghi lại kèm số bước => gửi cho 2 máy chạy lại y hệt (<see cref="IDuelFeed"/>).
    ///  * Bỏ cuộc / mất kết nối = thua ngay.
    /// </summary>
    public sealed class DuelMatch
    {
        /// <summary>Mỗi bên tối đa bấy nhiêu thao tác chờ (bấm dồn / phá thì bỏ bớt).</summary>
        public const int MaxPendingActions = 3;

        private readonly IDuelController[] _bots = new IDuelController[2];
        private readonly DuelCommand[] _move = new DuelCommand[2];
        private readonly DuelCommand[] _last = new DuelCommand[2];
        private readonly Queue<DuelAction>[] _actions = { new Queue<DuelAction>(), new Queue<DuelAction>() };
        private readonly List<int> _record = new List<int>();

        /// <param name="botA">Người chơi ảo điều khiển bên 0 (null = người thật).</param>
        /// <param name="botB">Người chơi ảo điều khiển bên 1.</param>
        public DuelMatch(HunterStats a, HunterStats b, BattleKit kitA, BattleKit kitB, ulong seed,
                         DuelConfig cfg = null, IDuelController botA = null, IDuelController botB = null)
        {
            Seed = seed;
            Sim = new DuelSimulation(FeedSides.Safe(a), FeedSides.Safe(b), kitA, kitB, seed, cfg);
            _bots[0] = botA;
            _bots[1] = botB;
        }

        public ulong Seed { get; }
        public DuelSimulation Sim { get; }

        /// <summary>Số bước đã chạy.</summary>
        public int Tick => Sim.Ticks;

        public bool IsBot(int side) => _bots[side == 1 ? 1 : 0] != null;

        public bool IsOver => Sim.IsOver;
        public BattleOutcome Outcome => Sim.Outcome;

        /// <summary>Vì sao hết trận: ko / time / left (null khi chưa hết).</summary>
        public string Reason => Sim.Reason;

        /// <summary>Nhận 1 lệnh (đã giải mã) của người thật bên `side`: áp từ bước kế tiếp. Trả false nếu bỏ qua.</summary>
        public bool Submit(int side, DuelCommand cmd)
        {
            if (IsOver || side < 0 || side > 1 || _bots[side] != null) return false;
            _move[side] = DuelCommand.Move(cmd.X, cmd.Y);
            if (cmd.Action == DuelAction.None) return true;
            if (_actions[side].Count >= MaxPendingActions) return false;
            _actions[side].Enqueue(cmd.Action);
            return true;
        }

        /// <summary>Bỏ cuộc / mất kết nối: bên `side` thua ngay.</summary>
        public void Forfeit(int side) => Sim.Forfeit(side);

        /// <summary>Chạy 1 bước cố định.</summary>
        public void Step()
        {
            if (IsOver) return;
            for (int side = 0; side < 2; side++)
            {
                DuelCommand cmd;
                if (_bots[side] != null) cmd = _bots[side].Think(Sim, side);
                else
                {
                    DuelAction act = _actions[side].Count > 0 ? _actions[side].Dequeue() : DuelAction.None;
                    cmd = DuelCommand.Move(_move[side].X, _move[side].Y, act);
                }
                if (cmd.Action != DuelAction.None || !cmd.SameMove(_last[side]))
                {
                    _record.Add(Sim.Ticks);
                    _record.Add(side);
                    _record.Add(cmd.Pack());
                    _last[side] = cmd;
                }
                Sim.Apply(side, cmd);
            }
            Sim.Step();
        }

        /// <summary>Các lệnh đã chốt từ lần lấy trước, dạng phẳng 3 số / lệnh: [bước, bên, lệnh (DuelCommand.Pack)].</summary>
        public int[] TakeInputs()
        {
            if (_record.Count == 0) return null;
            int[] a = _record.ToArray();
            _record.Clear();
            return a;
        }

        /// <summary>Máu 2 bên (bit) để 2 máy đối chiếu.</summary>
        public int[] HpBits() => new[] { NetProto.Bits(Sim.Fighters[0].Body.Hp), NetProto.Bits(Sim.Fighters[1].Body.Hp) };

        /// <summary>Tin nhịp trận gửi 2 máy sau bước vừa chạy.</summary>
        public FrameMsg Frame() => new FrameMsg { T = MsgType.Frame, N = Tick, I = TakeInputs(), H = HpBits() };
    }
}
