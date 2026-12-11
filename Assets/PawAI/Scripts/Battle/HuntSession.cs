using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Battle
{
    /// <summary>
    /// 1 lần đi Săn quái (Thám hiểm, C# thuần; kiểu đánh mới từ Phase 11.3): chạy HuntSimulation theo bước cố định, nhận lệnh từ View
    /// (cần điều khiển + 3 nút chiêu theo hệ của bé), hết trận thì: cộng điểm tập (hạ quái = Sức mạnh, né sát vùng đỏ = Tốc độ),
    /// trừ năng lượng + no như 1 trận đấu, tính sao + Coin qua AdventureService, báo BattleEnded (nhiệm vụ ngày).
    /// Phase 10.3: quái bị hạ có thể rơi hạt giống (trùm luôn rơi hạt quý) — thua / bỏ cuộc vẫn giữ hạt đã nhặt;
    /// ghi sổ tay quái rừng (đủ mốc số con hạ thì thưởng Coin), báo MonstersHunted (nhiệm vụ "hạ N quái").
    /// </summary>
    public sealed class HuntSession
    {
        private readonly PetService _pets;
        private readonly EvolutionService _evo;
        private readonly AdventureService _adv;
        private readonly BattleSessionConfig _costs;
        private readonly ISeedBag _seeds;
        private readonly HuntLootConfig _loot;
        private readonly IRandom _lootRng;
        private readonly List<HuntEvent> _out = new List<HuntEvent>();
        private readonly List<SeedDrop> _drops = new List<SeedDrop>();
        private int _commonDrops;
        private float _acc;
        private bool _quit;

        public HuntSession(PetService pets, EvolutionService evo, AdventureService adv, int stage, ulong seed,
                           HuntConfig cfg = null, BattleSessionConfig costs = null, ISeedBag seeds = null, HuntLootConfig loot = null)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _evo = evo ?? throw new ArgumentNullException(nameof(evo));
            _adv = adv ?? throw new ArgumentNullException(nameof(adv));
            _costs = costs ?? new BattleSessionConfig();
            Stage = stage;
            Plan = adv.PlanFor(stage);
            Sim = new HuntSimulation(Plan, HunterStats.From(evo.Stats), seed, cfg, BattleSession.KitOf(evo));   // chiêu theo hệ + giai đoạn của bé
            _seeds = seeds;
            _loot = loot ?? new HuntLootConfig();
            _lootRng = new SeededRandom(seed ^ 0x5EED5EEDUL, 23UL);   // quay số rơi hạt riêng: không đổi diễn biến trận
        }

        /// <summary>Hạt giống đã nhặt lần săn này (đã bỏ vào vườn rau khi hết trận).</summary>
        public IReadOnlyList<SeedDrop> Drops => _drops;

        /// <summary>Thưởng sổ tay quái rừng lần săn này (có sau khi hết trận).</summary>
        public IReadOnlyList<BookReward> BookRewards { get; private set; } = new List<BookReward>();

        public int Stage { get; }
        public HuntPlan Plan { get; }
        public HuntSimulation Sim { get; }

        /// <summary>Có thì hết trận phát <see cref="BattleEnded"/> (nhiệm vụ ngày "thắng N trận").</summary>
        public EventBus Events { get; set; }

        public bool Finished { get; private set; }
        public bool Won => Sim.Outcome == HuntOutcome.Won && !_quit;

        /// <summary>Sao + Coin (có sau khi hết trận).</summary>
        public AdventureResult Result { get; private set; }

        public float StrengthGained { get; private set; }
        public float SpeedGained { get; private set; }

        /// <summary>Chạy mô phỏng theo thời gian thật (View gọi mỗi frame). Việc xảy ra gom vào hàng chờ, lấy bằng <see cref="TakeEvents"/>.</summary>
        public void Update(float dt)
        {
            if (Finished) return;
            float tick = Sim.Config.TickSeconds;
            _acc = Math.Min(_acc + Math.Max(0f, dt), 0.25f);   // máy giật 1 lúc thì chạy dồn tối đa 0,25 giây
            while (_acc >= tick)
            {
                _acc -= tick;
                Sim.Step();
                _out.AddRange(Sim.Events);
                foreach (HuntEvent e in Sim.Events)
                    if (e.Kind == HuntEventKind.Kill) RollDrop(e);
                if (Sim.Outcome != HuntOutcome.None)
                {
                    Finish();
                    return;
                }
            }
        }

        /// <summary>Quái vừa hạ: quay số rơi hạt (có nơi cất hạt mới quay), rơi thì báo View bằng việc Drop.</summary>
        private void RollDrop(HuntEvent kill)
        {
            if (_seeds == null) return;
            HuntMonster m = Sim.Find(kill.Monster);
            if (m == null) return;
            SeedDrop? drop = HuntLoot.Roll(m.Kind, Plan.Region, _commonDrops, _lootRng, _loot);
            if (!drop.HasValue) return;
            if (!MonsterBook.Get(m.Kind).Boss) _commonDrops++;
            _drops.Add(drop.Value);
            _out.Add(new HuntEvent
            {
                Kind = HuntEventKind.Drop, Monster = kill.Monster, Amount = drop.Value.Count, X = kill.X, Y = kill.Y, Value = (int)drop.Value.Kind,
            });
        }

        /// <summary>Lấy các việc đã xảy ra từ lần lấy trước (rồi xóa hàng chờ).</summary>
        public void TakeEvents(List<HuntEvent> into)
        {
            into.AddRange(_out);
            _out.Clear();
        }

        /// <summary>Cần điều khiển (-1..1, mỗi frame): (0, 0) = đứng yên cho bé tự đánh.</summary>
        public void Move(float x, float y)
        {
            if (!Finished) Sim.SetMove(x, y);
        }

        /// <summary>Nút chiêu hệ / thủ hệ / Tuyệt chiêu. false = chưa mở (Sim báo Locked) hoặc chưa dùng được.</summary>
        public bool Skill() => !Finished && Sim.Skill();

        public bool Defend() => !Finished && Sim.Defend();

        public bool Ultimate() => !Finished && Sim.Ultimate();

        /// <summary>Nút Vồ (đòn mạnh của loài, Phase 24). false = đang hồi / không có quái trong tầm.</summary>
        public bool Pounce() => !Finished && Sim.Pounce();

        /// <summary>Bỏ cuộc = thua (vẫn tốn sức như đã đi săn).</summary>
        public void Quit()
        {
            if (Finished) return;
            _quit = true;
            Finish();
        }

        private void Finish()
        {
            if (Finished) return;
            Finished = true;
            bool won = Won;
            HuntConfig c = Sim.Config;
            // Phase 24: chuỗi đòn dài thêm Sức mạnh, phản đòn sau né đẹp thêm Tốc độ (vẫn trong trần mỗi lần săn)
            float strength = Sim.Kills * c.KillStrength + (Sim.Hunter.MaxCombo >= c.ComboStrengthAt ? c.ComboStrength : 0f);
            float speed = Sim.Dodges * c.DodgeSpeed + Sim.Counters * c.CounterSpeed;
            StrengthGained = _evo.AddTraining(TrainingAxis.Strength, Math.Min(c.MaxStrengthPoints, strength));
            SpeedGained = _evo.AddTraining(TrainingAxis.Speed, Math.Min(c.MaxSpeedPoints, speed));
            _evo.Live(LifeActivity.Train, 1f);
            if (_pets.HasPet)
            {
                _pets.Spend(NeedType.Energy, _costs.FightEnergyCost);
                _pets.Spend(NeedType.Satiety, _costs.FightSatietyCost);
            }
            Result = _adv.Complete(Stage, won, won ? Sim.ScoreHp01 : 0f);
            foreach (SeedDrop d in _drops) _seeds?.AddSeeds(d.Kind, d.Count);   // thua / bỏ cuộc vẫn giữ hạt đã nhặt
            BookRewards = _adv.RecordKills(Sim.KillsByKind);
            if (Sim.Kills > 0) Events?.Publish(new MonstersHunted(Sim.Kills));
            Events?.Publish(new BattleEnded((int)BattleMode.Adventure, won));
        }
    }
}
