using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>
    /// Điều khiển 1 bên bằng lệnh đã chốt từ máy chủ (PvP qua mạng): máy chủ áp lệnh nào ở bước nào thì máy này áp đúng lệnh đó
    /// ở đúng bước đó. Hướng chạy giữ tới lệnh sau (như máy chủ), thao tác chỉ ra 1 lần ở bước của nó.
    /// Máy chủ chốt tối đa 1 lệnh / bên / bước nên mỗi bước lấy nhiều nhất 1 lệnh.
    /// </summary>
    public sealed class RemoteController : IDuelController
    {
        private readonly Queue<DuelInput> _queue = new Queue<DuelInput>();
        private DuelCommand _held;

        /// <summary>Lệnh đã chốt chưa tới bước.</summary>
        public int Pending => _queue.Count;

        /// <summary>Lệnh máy chủ chốt cho bên này ở bước `tick`.</summary>
        public void Push(int tick, DuelCommand command) => _queue.Enqueue(new DuelInput { Tick = tick, Command = command });

        public DuelCommand Think(DuelSimulation sim, int side)
        {
            if (_queue.Count > 0 && _queue.Peek().Tick <= sim.Ticks)
            {
                DuelCommand c = _queue.Dequeue().Command;
                if (c.Action == DuelAction.Dodge)   // lướt né: hướng là hướng lướt, nhấc tay rồi nên đứng yên
                {
                    _held = default;
                    return c;
                }
                _held = DuelCommand.Move(c.X, c.Y);
                return c;
            }
            return DuelCommand.Move(_held.X, _held.Y);
        }
    }

    /// <summary>
    /// Chạy 1 trận 1vs1 theo thời gian thật (View gọi <see cref="Advance"/> mỗi frame), C# thuần để test được.
    /// Cùng 1 <see cref="DuelSimulation"/> cho mọi kiểu đối thủ, chỉ khác ai cho lệnh:
    ///  * <b>trên máy</b> (đấu bot / người chơi ảo chạy trên máy): mỗi bước hỏi 2 <see cref="IDuelController"/> rồi áp;
    ///  * <b>qua máy chủ</b> (<see cref="IDuelFeed"/>): lệnh của mình (<see cref="LocalController"/>) gửi lên máy chủ chứ không áp thẳng;
    ///    cả 2 bên đều chạy bằng <see cref="RemoteController"/> theo lệnh máy chủ đã chốt; chạy chậm vài bước so với máy chủ cho đều,
    ///    tụt xa thì chạy dồn; máu lệch thì theo máy chủ; kết quả theo máy chủ.
    /// </summary>
    public sealed class DuelSession
    {
        /// <summary>Qua máy chủ: chạy sau máy chủ bấy nhiêu bước cho đều (mạng giật không khựng hình).</summary>
        public int NetBufferTicks = 2;

        /// <summary>Tụt sau máy chủ quá bấy nhiêu bước (ngoài phần đệm) thì chạy dồn cho kịp.</summary>
        public int NetCatchUpTicks = 6;

        private readonly IDuelController[] _ctrl = new IDuelController[2];
        private readonly RemoteController[] _remote;
        private readonly IDuelFeed _feed;
        private readonly LocalController _local;
        private DuelCommand _sent;
        private bool _readySent;
        private float _accum;

        /// <summary>Trận chạy trên máy: `side0` / `side1` cho lệnh 2 bên (LocalController, BotController...).</summary>
        public DuelSession(DuelSimulation sim, IDuelController side0, IDuelController side1, int mySide = 0)
        {
            Sim = sim ?? throw new ArgumentNullException(nameof(sim));
            _ctrl[0] = side0 ?? throw new ArgumentNullException(nameof(side0));
            _ctrl[1] = side1 ?? throw new ArgumentNullException(nameof(side1));
            MySide = mySide == 1 ? 1 : 0;
        }

        /// <summary>Trận qua máy chủ: mình là <see cref="IDuelFeed.ServerSide"/>, lệnh của `me` gửi lên máy chủ.</summary>
        public DuelSession(IDuelFeed feed, LocalController me, DuelConfig cfg = null)
        {
            _feed = feed ?? throw new ArgumentNullException(nameof(feed));
            _local = me ?? throw new ArgumentNullException(nameof(me));
            DuelConfig c = cfg ?? new DuelConfig();
            if (feed.DurationSeconds > 0f) c.DurationSeconds = feed.DurationSeconds;
            Sim = new DuelSimulation(FeedSides.Safe(feed.StatsOf(0)), FeedSides.Safe(feed.StatsOf(1)), feed.KitOf(0), feed.KitOf(1), feed.Seed, c);
            MySide = feed.ServerSide == 1 ? 1 : 0;
            _remote = new[] { new RemoteController(), new RemoteController() };
            _ctrl[0] = _remote[0];
            _ctrl[1] = _remote[1];
        }

        public DuelSimulation Sim { get; }

        /// <summary>Mình là bên nào trong <see cref="Sim"/> (qua máy chủ = bên theo máy chủ).</summary>
        public int MySide { get; }

        public int FoeSide => 1 - MySide;

        public bool Networked => _feed != null;

        public IDuelFeed Feed => _feed;

        public bool Finished { get; private set; }

        /// <summary>Kết quả theo bên trong <see cref="Sim"/> (Win0 = bên 0 thắng). Ongoing khi chưa xong.</summary>
        public BattleOutcome Outcome { get; private set; } = BattleOutcome.Ongoing;

        /// <summary>Kết quả theo mình: Win0 = mình thắng, Win1 = mình thua.</summary>
        public BattleOutcome MyOutcome => FeedSides.Local(Outcome, MySide);

        public bool Won => Finished && MyOutcome == BattleOutcome.Win0;

        /// <summary>Vì sao hết trận: ko / time / left.</summary>
        public string Reason { get; private set; }

        /// <summary>Qua máy chủ: số lần máu lệch máy chủ phải sửa (lẽ ra luôn 0).</summary>
        public int HpFixes { get; private set; }

        /// <summary>Chạy theo thời gian thật. `events` nhận mọi việc xảy ra trong các bước vừa chạy.</summary>
        public void Advance(float realSeconds, List<DuelEvent> events = null)
        {
            if (Finished) return;
            if (_feed != null)
            {
                AdvanceFeed(realSeconds, events);
                return;
            }
            float dt = Sim.Config.Hunt.TickSeconds;
            _accum += Math.Max(0f, realSeconds);
            _accum = Math.Min(_accum, dt * 8f);   // máy khựng lâu (vào nền) thì không chạy dồn cả trận
            while (_accum >= dt - 1e-6f && !Sim.IsOver)
            {
                _accum -= dt;
                for (int side = 0; side < 2; side++) Sim.Apply(side, _ctrl[side].Think(Sim, side));
                Sim.Step();
                if (events != null) events.AddRange(Sim.Events);
            }
            if (Sim.IsOver) Finish(Sim.Outcome, Sim.Reason);
        }

        /// <summary>Bỏ cuộc (= thua). Qua máy chủ: báo máy chủ; máy chủ đã chốt kết quả rồi thì theo máy chủ.</summary>
        public void Quit()
        {
            if (Finished) return;
            if (_feed == null)
            {
                Sim.Forfeit(MySide);
                Finish(Sim.Outcome, "left");
                return;
            }
            if (_feed.Ended)
            {
                Finish(_feed.EndOutcome, _feed.EndReason);
                return;
            }
            _feed.Leave();
            Finish(MySide == 0 ? BattleOutcome.Win1 : BattleOutcome.Win0, "left");
        }

        private void AdvanceFeed(float realSeconds, List<DuelEvent> events)
        {
            if (!_readySent)
            {
                _readySent = true;
                _feed.Ready();
            }
            SendLocal();
            if (_feed.Started)
            {
                float dt = Sim.Config.Hunt.TickSeconds;
                _accum += Math.Max(0f, realSeconds);
                int avail = Math.Max(0, _feed.ConfirmedTicks - Sim.Ticks);
                int ahead = _feed.Ended ? avail : Math.Max(0, avail - Math.Max(0, NetBufferTicks));
                int steps = (int)(_accum / dt + 1e-3f);   // + chút xíu: 2 × (1/30) cộng float có thể ra 1,99999
                if (ahead > steps + Math.Max(1, NetCatchUpTicks)) steps = ahead;   // tụt lại quá xa: chạy dồn cho kịp
                steps = Math.Min(steps, ahead);
                _accum = Math.Max(0f, Math.Min(_accum - steps * dt, dt * 2f));   // đang chờ máy chủ thì không dồn thời gian
                for (int i = 0; i < steps && !Sim.IsOver; i++)
                {
                    StepFeed();
                    if (events != null) events.AddRange(Sim.Events);
                }
            }
            if (_feed.Ended)
            {
                if (Sim.Ticks >= _feed.EndTick || Sim.IsOver) Finish(_feed.EndOutcome, _feed.EndReason);
            }
            else if (_feed.Lost)   // mất kết nối giữa trận: máy chủ tính bỏ cuộc
                Finish(MySide == 0 ? BattleOutcome.Win1 : BattleOutcome.Win0, "left");
        }

        /// <summary>Lệnh của mình (từ gesture) → máy chủ: chỉ gửi khi đổi hướng chạy hoặc có thao tác.</summary>
        private void SendLocal()
        {
            if (_feed.Ended || _feed.Lost) return;
            DuelCommand c = _local.Think(Sim, MySide);
            if (c.Action == DuelAction.None && c.SameMove(_sent)) return;
            _sent = c;
            _feed.SendCommand(c);
        }

        /// <summary>1 bước: chuyển lệnh máy chủ đã chốt ở bước này cho 2 bên, chạy bước, so máu với máy chủ.</summary>
        private void StepFeed()
        {
            while (_feed.TryPeekInput(out DuelInput input) && input.Tick <= Sim.Ticks)
            {
                _feed.PopInput();
                _remote[input.Side == 1 ? 1 : 0].Push(input.Tick, input.Command);
            }
            for (int side = 0; side < 2; side++) Sim.Apply(side, _ctrl[side].Think(Sim, side));
            Sim.Step();
            while (_feed.TryPeekHp(out HpCheck c) && c.Ticks <= Sim.Ticks)
            {
                _feed.PopHp();
                if (c.Ticks != Sim.Ticks || Sim.IsOver) continue;
                FixHp(0, c.Hp0);
                FixHp(1, c.Hp1);
            }
        }

        /// <summary>Máu lệch so với máy chủ (lẽ ra không xảy ra vì cùng seed + cùng chỉ số tới từng bit) thì theo máy chủ.</summary>
        private void FixHp(int side, float hp)
        {
            Hunter h = Sim.Fighters[side].Body;
            if (float.IsNaN(hp) || h.Hp == hp) return;
            h.Hp = Math.Max(0f, Math.Min(h.MaxHp, hp));
            HpFixes++;
        }

        private void Finish(BattleOutcome outcome, string reason)
        {
            if (Finished) return;
            Finished = true;
            Outcome = outcome == BattleOutcome.Ongoing ? BattleOutcome.Draw : outcome;
            Reason = reason;
        }
    }
}
