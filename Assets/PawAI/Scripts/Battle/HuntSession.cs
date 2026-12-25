using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Battle
{
    /// <summary>
    /// 1 lần đi Săn quái (Thám hiểm, C# thuần): chạy HuntSimulation theo bước cố định, nhận nét vẽ / cú chạm của người chơi, cho bé học cách chủ vẽ
    /// (đủ trận thì bé tự đánh được), hết trận thì: cộng điểm tập (hạ quái = Sức mạnh, né sát vùng đỏ = Tốc độ),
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

        // Phase 27 mốc 3: bé học cách chủ đánh, đủ trận thì tự đánh theo đúng cách đó
        private readonly HuntStyle _style;
        private readonly Species _species;
        private readonly HuntRecorder _recorder;
        private readonly HuntPilot _pilot;
        private float _ownerSeconds, _autoSeconds;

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
            if (pets.HasPet)
            {
                _style = pets.Brain?.Hunt;
                _species = PetService.SpeciesOf(pets.Current);
            }
            if (_style != null)
            {
                OwnerRules.Fix(_style);
                _recorder = new HuntRecorder(_style);
                _pilot = new HuntPilot(_style, seed);
            }
        }

        /// <summary>Bé đang tự đánh theo cách chủ dạy (nút Auto).</summary>
        public bool Auto { get; private set; }

        /// <summary>Đã dạy đủ số trận để bật Auto.</summary>
        public bool CanAuto => _style != null && HuntLearn.CanAuto(_style, _species);

        /// <summary>Số trận chủ đã tự đánh (dạy bé) / số trận cần.</summary>
        public int Taught => _style?.OwnerFights ?? 0;
        public int FightsToLearn => HuntLearn.FightsToLearn(_species);

        /// <summary>Trận này tính là chủ dạy (chủ tự đánh lâu hơn bé tự đánh).</summary>
        public bool TaughtThisFight => !(_autoSeconds > _ownerSeconds) && (_ownerSeconds >= HuntLearn.MinTeachSeconds || Won);

        /// <summary>Bé tự đánh / chủ lấy lại tay. false = chưa dạy đủ (hoặc trận đã xong).</summary>
        public bool SetAuto(bool on)
        {
            if (Finished || (on && !CanAuto)) return false;
            Auto = on;
            if (!on) _pilot.Drop(Sim);
            return true;
        }

        /// <summary>Trận vừa xong dạy đủ để mở nút Tự đánh.</summary>
        public bool UnlockedThisFight { get; private set; }

        /// <summary>Bé tự đánh: việc đang làm (View / test).</summary>
        public HuntPilot Pilot => _pilot;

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
                if (Auto && _pilot != null)
                {
                    _pilot.Act(Sim, tick);
                    _autoSeconds += tick;
                }
                else
                {
                    _recorder?.Observe(Sim, tick);
                    _ownerSeconds += tick;
                }
                Sim.Step();
                _out.AddRange(Sim.Events);
                foreach (HuntEvent e in Sim.Events)
                {
                    if (e.Kind == HuntEventKind.Kill) RollDrop(e);
                    if (!Auto) _recorder?.Saw(e);
                }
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
            if (m == null || m.Extra) return;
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

        /// <summary>Chủ vừa lấy lại tay giữa lúc bé tự đánh (View đọc rồi xóa để hiện gợi ý).</summary>
        public bool TookBack { get; set; }

        /// <summary>Ngón tay của chủ vừa chạm bãi: đang Tự đánh thì trả tay lại cho chủ. true = vừa lấy lại (cú chạm này chưa phải lệnh).</summary>
        public bool TakeBack()
        {
            if (Finished || !Auto) return false;
            SetAuto(false);
            TookBack = true;
            return true;
        }

        /// <summary>Ngón tay bắt đầu vẽ / bỏ nét (quái chậm lại lúc đang vẽ).</summary>
        public void Draw(bool on)
        {
            if (!Finished && !Auto) Sim.SetDrawing(on);
        }

        /// <summary>Nhấc tay: bé lao theo nét. seconds = vẽ mất bao lâu. false = nét quá ngắn / gần hết mực / bé đang tự đánh.</summary>
        public bool Stroke(HuntStroke s, float seconds)
        {
            if (Finished || Auto) return false;
            HuntRoute r = _recorder != null && s != null && s.Count >= 2 && Sim.CanStroke(s, seconds) ? Sim.Plot(s, seconds) : null;
            _recorder?.Stroked(Sim, r, s?.Length ?? 0f, seconds);
            return Sim.Stroke(s, seconds);
        }

        /// <summary>G74: chạm bãi, bé chạy tới (x, y); monster ≥ 0 = chạm vào con quái đó, chạy tới đánh nó.</summary>
        public bool MoveTo(float x, float y, int monster = -1)
        {
            if (Finished || Auto || !Sim.MoveTo(x, y, monster)) return false;
            _recorder?.Tapped();
            return true;
        }

        /// <summary>G71 Bão nét: bấm nút lúc đầy thanh thì bung; rồi ngón tay tới đâu bé chém tới đó.</summary>
        public bool StartStorm() => !Finished && !Auto && Sim.StartStorm();

        public void StormMove(float x, float y)
        {
            if (!Finished && !Auto) Sim.StormMove(x, y);
        }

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
            float strength = Sim.CountedKills * c.KillStrength + Sim.BigSweeps * c.Path.SweepStrength + (Sim.Hunter.MaxCombo >= c.ComboStrengthAt ? c.ComboStrength : 0f);
            float speed = Sim.Dodges * c.DodgeSpeed + Sim.Counters * c.CounterSpeed;
            StrengthGained = _evo.AddTraining(TrainingAxis.Strength, Math.Min(c.MaxStrengthPoints, strength));
            SpeedGained = _evo.AddTraining(TrainingAxis.Speed, Math.Min(c.MaxSpeedPoints, speed));
            _evo.Live(LifeActivity.Train, 1f);
            bool auto = _autoSeconds > _ownerSeconds;
            bool taught = TaughtThisFight;
            bool unlocked = false;
            if (_style != null)
            {
                bool before = CanAuto;
                if (auto || taught) HuntLearn.Credit(_style, auto, won, Sim.ScoreHp01);
                unlocked = !before && CanAuto;
            }
            UnlockedThisFight = unlocked;
            if (_pets.HasPet)
            {
                _pets.Spend(NeedType.Energy, _costs.FightEnergyCost);
                _pets.Spend(NeedType.Satiety, _costs.FightSatietyCost);
            }
            Result = _adv.Complete(Stage, won, won ? Sim.ScoreHp01 : 0f);
            foreach (SeedDrop d in _drops) _seeds?.AddSeeds(d.Kind, d.Count);   // thua / bỏ cuộc vẫn giữ hạt đã nhặt
            BookRewards = _adv.RecordKills(Sim.KillsByKind);
            if (Sim.CountedKills > 0) Events?.Publish(new MonstersHunted(Sim.CountedKills));
            Events?.Publish(new HuntFinished(won, auto, taught && !auto, unlocked));
            Events?.Publish(new BattleEnded((int)BattleMode.Adventure, won));
        }
    }
}
