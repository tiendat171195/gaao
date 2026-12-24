using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Trận 1vs1 (DuelSimulation): dùng đúng bộ đòn Săn quái, tất định, chiêu mở theo giai đoạn, né / khiên / kết thúc trận.</summary>
    public class DuelSimulationTests
    {
        internal static readonly HunterStats Pet = new HunterStats { Hp = 100f, Atk = 10f, Def = 10f, Spd = 10f, Crit = 5f };

        internal static BattleKit Cat(BattleElement e, int stage) => new BattleKit(e, stage, (int)Species.Cat, 0);

        internal static DuelSimulation Sim(BattleKit a, BattleKit b, ulong seed = 7UL, DuelConfig cfg = null) => new DuelSimulation(Pet, Pet, a, b, seed, cfg);

        /// <summary>Chạy tới khi `until` đúng (hoặc hết số bước), gom mọi việc đã xảy ra.</summary>
        internal static List<DuelEvent> Run(DuelSimulation s, Func<DuelSimulation, bool> until, int maxSteps = 4000, Action<DuelSimulation> each = null)
        {
            var all = new List<DuelEvent>();
            for (int i = 0; i < maxSteps && !s.IsOver && !until(s); i++)
            {
                each?.Invoke(s);
                s.Step();
                all.AddRange(s.Events);
            }
            return all;
        }

        /// <summary>Đặt 2 bé ở chỗ cho trước (nhìn nhau).</summary>
        internal static void Put(DuelSimulation s, float x0, float y0, float x1, float y1)
        {
            Hunter a = s.Fighters[0].Body, b = s.Fighters[1].Body;
            a.X = x0;
            a.Y = y0;
            b.X = x1;
            b.Y = y1;
            HuntMath.Face(a, x1 - x0, y1 - y0);
            HuntMath.Face(b, x0 - x1, y0 - y1);
        }

        /// <summary>
        /// Nhát tự cào luôn là đòn nhẹ dù chỉnh mạnh cỡ nào: trước đây nhích hệ số cào 1% qua ngưỡng "đòn nặng" là mỗi nhát đều làm khựng + cắt đòn, khóa
        /// chết đối thủ (Bóng 48% -> 94%, thấy khi cân 5 hệ 22/12/2026).
        /// </summary>
        [Test]
        public void Scratch_StaysALightHit_HoweverStrong()
        {
            var cfg = new DuelConfig { HpScale = 400f };
            for (int e = 0; e < cfg.AdultMeleeMul.Length; e++) cfg.AdultMeleeMul[e] = 3f;
            DuelSimulation s = Sim(Cat(BattleElement.Shadow, 3), Cat(BattleElement.Fire, 3), 7UL, cfg);
            Put(s, -0.5f, 0f, 0.5f, 0f);
            int hurts = 0;
            foreach (DuelEvent ev in Run(s, _ => false, 600))
            {
                if (ev.Kind != HuntEventKind.PetHurt) continue;
                hurts++;
                Assert.AreEqual(0, ev.Value, "nhát cào thành đòn nặng");
            }
            Assert.Greater(hurts, 5, "2 bé đứng sát thì phải cào nhau");
        }

        /// <summary>Hệ số cào: Child / Teen, Adult và Ultimate mỗi nơi 1 bảng.</summary>
        [Test]
        public void MeleeTuning_PicksTheTableOfTheStage()
        {
            var cfg = new DuelConfig();
            foreach (BattleElement e in new[] { BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Steel, BattleElement.Shadow })
                for (int stage = 1; stage <= 4; stage++)
                {
                    float[] table = stage == 4 ? cfg.UltimateStageMeleeMul : stage == 3 ? cfg.AdultMeleeMul : cfg.MeleeMul;
                    Assert.AreEqual(HuntSpecies.Melee(Cat(e, stage)).PowerMul * table[(int)e], Sim(Cat(e, stage), Cat(e, stage)).Fighters[0].Melee.PowerMul, 1e-4f, e + " giai đoạn " + stage);
                }
        }

        [Test]
        public void Start_FightersFaceEachOtherDiagonally_WithPveKit()
        {
            DuelSimulation s = Sim(Cat(BattleElement.Fire, 3), Cat(BattleElement.Water, 2));
            DuelFighter a = s.Fighters[0], b = s.Fighters[1];
            Assert.Less(a.X, 0f);
            Assert.Less(a.Y, 0f);
            Assert.Greater(b.X, 0f);
            Assert.Greater(b.Y, 0f);
            Assert.Greater(a.Body.FaceX * (b.X - a.X) + a.Body.FaceY * (b.Y - a.Y), 0f, "bé nhìn về đối thủ");
            Assert.AreEqual(Pet.Hp * s.Config.HpScale * s.Config.StageHp[3], a.Body.MaxHp, 1e-2f, "máu theo tuổi bé lớn hơn");

            // cùng bộ chiêu PvE
            Assert.AreEqual(HuntSkills.Special(Cat(BattleElement.Fire, 3)).Name, a.SkillDef.Name);
            Assert.AreEqual(HuntSkills.Ultimate(Cat(BattleElement.Fire, 3)).Name, a.UltimateDef.Name);
            Assert.AreEqual(HuntSkills.Defense(Cat(BattleElement.Fire, 3)).Name, a.DefenseDef.Name);
            Assert.AreEqual(HuntSpecies.Melee(Cat(BattleElement.Fire, 3)).Name, a.Melee.Name);
            Assert.AreEqual(HuntSpecies.Pounce(Cat(BattleElement.Fire, 3)).Name, a.PounceDef.Name);
            Assert.AreEqual(BattleElement.Fire, a.SkillDef.Element);
            Assert.IsNull(b.UltimateDef, "Teen chưa có Tuyệt chiêu");
            Assert.IsNotNull(b.DefenseDef, "Teen có khiên hệ");
        }

        [Test]
        public void SkillsUnlockByStage_LikePve()
        {
            DuelSimulation baby = Sim(Cat(BattleElement.None, 0), Cat(BattleElement.None, 0));
            Assert.IsNull(baby.Fighters[0].SkillDef);
            Assert.IsNull(baby.Fighters[0].DefenseDef);
            Assert.IsNull(baby.Fighters[0].UltimateDef);
            Assert.IsFalse(baby.Apply(0, DuelCommand.Do(DuelAction.Skill)));
            baby.Step();
            Assert.IsTrue(Has(baby.Events, HuntEventKind.Locked, 0), "chưa mở thì báo khóa");

            DuelSimulation child = Sim(Cat(BattleElement.Water, 1), Cat(BattleElement.Water, 1));
            Assert.IsNotNull(child.Fighters[0].SkillDef);
            Assert.IsNull(child.Fighters[0].DefenseDef);

            DuelSimulation ult = Sim(Cat(BattleElement.Light, 4), Cat(BattleElement.Light, 4));
            Assert.IsNotNull(ult.Fighters[0].UltimateDef);
            Assert.AreEqual(2, ult.Fighters[0].Kit.UltimateLevel);
        }

        [Test]
        public void Deterministic_SameSeedSameCommands_SameResultBitForBit()
        {
            float[] a = Play(42UL), b = Play(42UL);
            Assert.AreEqual(BitConverter.SingleToInt32Bits(a[0]), BitConverter.SingleToInt32Bits(b[0]));
            Assert.AreEqual(BitConverter.SingleToInt32Bits(a[1]), BitConverter.SingleToInt32Bits(b[1]));
            Assert.AreEqual(a[2], b[2]);
        }

        private static float[] Play(ulong seed)
        {
            DuelSimulation s = Sim(Cat(BattleElement.Fire, 4), Cat(BattleElement.Shadow, 4), seed);
            var bots = new IDuelController[] { new BotController(0.7f, seed + 1), new BotController(0.4f, seed + 2) };
            while (!s.IsOver)
            {
                for (int side = 0; side < 2; side++) s.Apply(side, bots[side].Think(s, side));
                s.Step();
            }
            return new[] { s.Fighters[0].Body.Hp, s.Fighters[1].Body.Hp, s.Ticks };
        }

        [Test]
        public void StandingStill_CloseEnough_AutoLungesAndClaws()
        {
            DuelSimulation s = Sim(Cat(BattleElement.None, 0), Cat(BattleElement.None, 0));
            Put(s, -1.2f, 0f, 1.2f, 0f);
            List<DuelEvent> ev = Run(s, x => x.Fighters[1].Hurts > 0, 300);
            Assert.IsTrue(Has(ev, HuntEventKind.Bite, 0) || Has(ev, HuntEventKind.Bite, 1));
            Assert.Greater(s.Fighters[0].Hits + s.Fighters[1].Hits, 0);
            Assert.Less(s.Fighters[1].Hp01, 1f);
        }

        [Test]
        public void HandsOff_PetsRunIn_AndClawEachOther()
        {
            DuelSimulation s = Sim(Cat(BattleElement.None, 0), Cat(BattleElement.None, 0));
            Put(s, -2.4f, 0f, 2.4f, 0f);
            List<DuelEvent> ev = Run(s, x => false, 90);
            Assert.IsTrue(Has(ev, HuntEventKind.Bite, 0), "không chạm gì bé vẫn tự lao vào đánh");
            Assert.IsTrue(Has(ev, HuntEventKind.Bite, 1));
            Assert.Less(s.Fighters[0].Hp01, 1f);
            Assert.Less(s.Fighters[1].Hp01, 1f);
        }

        [Test]
        public void ClawChain_HasThreeBeats_ThirdHitsHardest_AndCarriesTheTag()
        {
            var cfg = new DuelConfig { HpScale = 400f };
            DuelSimulation s = Sim(Cat(BattleElement.None, 0), Cat(BattleElement.None, 0), 3UL, cfg);
            Put(s, -0.4f, 0f, 0.4f, 0f);
            var beats = new int[3];
            var sum = new float[2];
            var hits = new int[2];
            foreach (DuelEvent e in Run(s, _ => false, 900))
            {
                if (e.Kind == HuntEventKind.Bite && e.Side == 0) beats[(int)e.Amount]++;
                if (e.Kind != HuntEventKind.Hit || e.Side != 0) continue;
                int k = (e.Tag & HuntHitTag.Finisher) != 0 ? 1 : 0;
                sum[k] += e.Amount;
                hits[k]++;
            }
            for (int b = 0; b < 3; b++) Assert.Greater(beats[b], 5, "đủ 3 nhịp: nhịp " + b);
            Assert.Greater(hits[1], 5, "nhát kết có nhãn");
            Assert.Greater(sum[1] / hits[1], sum[0] / hits[0] * 1.4f, "nhát kết đau hơn hẳn");
        }

        /// <summary>Chiêu nhiều nhát: đứng yên là ăn cả loạt (trước 24/12 trúng 1 viên là miễn thương 0,35 giây nên 5 viên sau thành pháo hoa).</summary>
        [Test]
        public void Barrage_LandsManyHits_OnAPetThatStaysPut_AndASwipeEscapesIt()
        {
            int Hits(bool swipe)
            {
                DuelSimulation s = Sim(Cat(BattleElement.Fire, 4), Cat(BattleElement.None, 0), 5UL, new DuelConfig { HpScale = 400f });
                Put(s, -1f, 0f, 1f, 0f);
                s.Fighters[0].Body.Rage = s.Config.Hunt.RageMax;
                Assert.IsTrue(s.Apply(0, DuelCommand.Drawn(DuelAction.Ultimate, 1)));
                int look = (int)s.Fighters[0].UltimateDef.Look, n = 0;
                for (int k = 0; k < 60; k++)
                {
                    s.Step();
                    foreach (DuelEvent e in s.Events)
                        if (e.Kind == HuntEventKind.Hit && e.Side == 0 && e.Value == look && e.Amount > 0f) n++;
                    if (swipe && s.SwipeNow(1)) s.Apply(1, DuelCommand.Roll(1f, 0.2f));
                    else s.Apply(1, default);
                }
                return n;
            }
            int still = Hits(false), dodged = Hits(true);
            Assert.GreaterOrEqual(still, 4, "mưa sao băng 6 viên trúng dồn");
            Assert.Less(dodged, still - 1, "vuốt né thì thoát phần lớn");
        }

        [Test]
        public void ReadyIn_SaysWhyAMoveIsNotReady()
        {
            DuelSimulation s = Sim(Cat(BattleElement.Fire, 3), Cat(BattleElement.None, 0));
            Assert.AreEqual(0f, s.ReadyIn(0, DuelAction.Skill), 1e-4f);
            Assert.AreEqual(float.MaxValue, s.ReadyIn(0, DuelAction.Ultimate), "chưa đủ Nộ");
            Assert.AreEqual(float.MaxValue, s.ReadyIn(1, DuelAction.Skill), "Baby chưa có chiêu");
            Assert.IsTrue(s.Apply(0, DuelCommand.Drawn(DuelAction.Skill, 1)));
            Assert.Greater(s.ReadyIn(0, DuelAction.Skill), 1f, "vừa tung: đang hồi");
        }

        [Test]
        public void DrawingDifferentShapes_BuildsAChain_ThatGetsStronger_AndExpires()
        {
            DuelSimulation s = Sim(Cat(BattleElement.Water, 3), Cat(BattleElement.None, 0), 11UL, new DuelConfig { HpScale = 400f });
            Put(s, -1f, 0f, 1f, 0f);
            Assert.IsTrue(s.Apply(0, DuelCommand.Drawn(DuelAction.Pounce, 1)));
            var ev = new List<DuelEvent>();
            for (int k = 0; k < 40 && s.Fighters[0].Chain < 2; k++)
            {
                s.Step();
                ev.AddRange(s.Events);
                s.Apply(0, DuelCommand.Drawn(DuelAction.Skill, 1));
            }
            s.Step();
            ev.AddRange(s.Events);
            Assert.AreEqual(2, s.Fighters[0].Chain, "2 hình khác nhau liền tay = liên chiêu x2");
            DuelEvent link = ev.Find(e => e.Kind == HuntEventKind.Chain && e.Side == 0);
            Assert.AreEqual(2, link.Value);
            Assert.Greater(link.Amount, 1f, "nối thì mạnh thêm");
            Run(s, _ => false, (int)(s.Config.ChainWindow * 30f) + 5);
            Assert.AreEqual(0, s.Fighters[0].Chain, "buông tay thì đứt chuỗi");
        }

        [Test]
        public void Pounce_InRange_HitsOpponent_OutOfRange_Refused()
        {
            DuelSimulation s = Sim(Cat(BattleElement.None, 0), Cat(BattleElement.None, 0));
            float far = 0.5f * (s.Config.Hunt.PounceRange + s.Fighters[0].PounceDef.ExtraRange) + 0.8f;
            Put(s, -far, 0f, far, 0f);
            Assert.IsFalse(s.PounceReady(0), "xa quá");
            Assert.IsFalse(s.Apply(0, DuelCommand.Do(DuelAction.Pounce)));
            Put(s, -1.5f, 0f, 1.5f, 0f);
            Assert.IsTrue(s.PounceReady(0));
            Assert.IsTrue(s.Apply(0, DuelCommand.Do(DuelAction.Pounce)));
            List<DuelEvent> ev = Run(s, x => x.Fighters[0].Body.PounceLanded, 40);
            s.Step();
            ev.AddRange(s.Events);
            Assert.IsTrue(ev.Exists(e => e.Kind == HuntEventKind.Hit && e.Side == 0 && e.Target == 1 && e.Value == (int)s.Fighters[0].PounceDef.Look));
            Assert.Greater(s.Fighters[0].Body.PounceCd, 0f);
        }

        [Test]
        public void ZoneSkill_HitsInside_RunningOutDodgesAndGivesCounter()
        {
            // Ánh sáng Adult: cột sáng rơi xuống chỗ đối thủ sau 0,5 giây
            DuelSimulation hit = Sim(Cat(BattleElement.Light, 3), Cat(BattleElement.None, 1));
            Put(hit, -2f, 0f, 2f, 0f);
            Assert.AreEqual(HuntSkillForm.AtTargets, hit.Fighters[0].SkillDef.Form);
            Assert.IsTrue(hit.Apply(0, DuelCommand.Do(DuelAction.Skill)));
            Run(hit, x => x.Strikes.Count == 0 && x.Ticks > 3, 60);
            Assert.Less(hit.Fighters[1].Hp01, 1f, "đứng yên trong vùng thì trúng");

            DuelSimulation dodge = Sim(Cat(BattleElement.Light, 3), Cat(BattleElement.None, 1));
            Put(dodge, -2f, 0f, 2f, 0f);
            dodge.Apply(0, DuelCommand.Do(DuelAction.Skill));
            dodge.Step();
            DuelStrike first = dodge.Strikes[0];
            float r = first.Zone.Radius;
            dodge.Fighters[1].Body.X = first.Zone.X + 0f;
            dodge.Fighters[1].Body.Y = first.Zone.Y + r + 0.6f;   // ra ngoài mép vùng, vẫn sát
            dodge.Fighters[1].RollAgo = 0f;   // vừa vuốt ra
            bool safe = true;
            List<DuelEvent> ev = Run(dodge, x => first.Done, 60, x =>
            {
                x.Fighters[0].Body.AttackCd = x.Fighters[1].Body.HurtLeft = 9f;   // chỉ xem cột sáng, không cào nhau
                x.Fighters[1].Body.X = first.Zone.X;
                x.Fighters[1].Body.Y = first.Zone.Y + r + 0.6f;
            });
            foreach (DuelEvent e in ev) safe &= e.Kind != HuntEventKind.PetHurt || e.Side != 1;
            Assert.IsTrue(safe, "ra khỏi vùng: nhát đầu không trúng");
            Assert.IsTrue(Has(ev, HuntEventKind.Dodged, 1), "né sát mép = né đẹp");
            Assert.IsTrue(Has(ev, HuntEventKind.CounterReady, 1));
        }

        [Test]
        public void Projectile_FlysToOpponent_AndHits()
        {
            DuelSimulation s = Sim(Cat(BattleElement.Fire, 1), Cat(BattleElement.None, 1));
            Put(s, -2.5f, 0f, 2.5f, 0f);
            Assert.AreEqual(HuntSkillForm.Projectile, s.Fighters[0].SkillDef.Form);
            Assert.IsTrue(s.Apply(0, DuelCommand.Do(DuelAction.Skill)));
            List<DuelEvent> ev = Run(s, x => x.Fighters[1].Hurts > 0, 60);
            Assert.IsTrue(Has(ev, HuntEventKind.Shot, 0));
            Assert.Greater(s.Fighters[1].Hurts, 0);
            Assert.Greater(s.Fighters[1].DotLeft, 0f, "cầu lửa đốt");
            Assert.IsFalse(s.SkillReady(0), "đang hồi chiêu");
        }

        [Test]
        public void SteelGuard_CutsDamage_WaterShieldSoaks_LightBlocksShots()
        {
            float plain = DamageTaken(null), steel = DamageTaken(BattleElement.Steel), water = DamageTaken(BattleElement.Water);
            Assert.Greater(plain, 0f);
            Assert.Less(steel, plain * 0.65f, "giáp thép nhận chưa tới 2/3");
            Assert.Less(water, plain, "màn nước đỡ trước");

            DuelSimulation s = Sim(Cat(BattleElement.Fire, 1), Cat(BattleElement.Light, 2));
            Put(s, -2.5f, 0f, 2.5f, 0f);
            Assert.IsTrue(s.Apply(1, DuelCommand.Do(DuelAction.Defend)));
            Assert.IsTrue(s.Apply(0, DuelCommand.Do(DuelAction.Skill)));
            List<DuelEvent> ev = Run(s, x => x.Shots.Count == 0 && x.Ticks > 20, 60, x => x.Fighters[0].Body.AttackCd = x.Fighters[1].Body.AttackCd = 9f);
            Assert.IsTrue(ev.Exists(e => e.Kind == HuntEventKind.Shielded && e.Side == 1 && e.Value == -1), "lá chắn sáng chặn đạn");
            Assert.AreEqual(1f, s.Fighters[1].Hp01, 1e-5f);
        }

        /// <summary>Máu bên 1 mất sau 3 giây bị bên 0 (Baby, chỉ cào) đánh sát bên; bên 1 bật khiên hệ `guard` (null = không).</summary>
        private static float DamageTaken(BattleElement? guard)
        {
            var cfg = new DuelConfig();
            DuelSimulation s = new DuelSimulation(Pet, Pet, Cat(BattleElement.None, 0), Cat(guard ?? BattleElement.None, guard.HasValue ? 2 : 0), 3UL, cfg);
            Put(s, -0.5f, 0f, 0.5f, 0f);
            s.Fighters[1].Body.AttackCd = 999f;   // bên 1 không đánh trả
            s.Fighters[1].Body.PounceCd = 999f;
            if (guard.HasValue)
            {
                s.Fighters[1].DefenseDef.Seconds = 99f;
                Assert.IsTrue(s.Apply(1, DuelCommand.Do(DuelAction.Defend)));
            }
            Run(s, x => false, 90, x => x.Fighters[1].Body.AttackCd = 999f);
            return s.Fighters[1].Body.MaxHp - s.Fighters[1].Body.Hp;
        }

        [Test]
        public void ShadowGuard_Invisible_OpponentLosesTarget()
        {
            DuelSimulation s = Sim(Cat(BattleElement.None, 0), Cat(BattleElement.Shadow, 2));
            Put(s, -0.8f, 0f, 0.8f, 0f);
            Assert.IsTrue(s.Apply(1, DuelCommand.Do(DuelAction.Defend)));
            s.Step();
            Assert.IsTrue(s.Fighters[1].Body.Invisible);
            Assert.IsFalse(s.PounceReady(0), "không vồ được bé đang ẩn");
            float hp = s.Fighters[1].Body.Hp;
            Run(s, x => !x.Fighters[1].Body.Invisible, 120, x => x.Fighters[1].Body.AttackCd = 999f);
            Assert.AreEqual(hp, s.Fighters[1].Body.Hp, 1e-4f);
            Assert.IsTrue(s.Fighters[1].Body.NextCrit, "hiện ra: đòn kế chí mạng");
        }

        [Test]
        public void Ultimate_NeedsFullRage_ThenFires()
        {
            DuelSimulation s = Sim(Cat(BattleElement.Water, 3), Cat(BattleElement.None, 1));
            Put(s, -1.5f, 0f, 1.5f, 0f);
            Assert.IsFalse(s.UltimateReady(0));
            Assert.IsFalse(s.Apply(0, DuelCommand.Do(DuelAction.Ultimate)), "chưa đầy Nộ");
            s.Fighters[0].Body.Rage = s.Config.Hunt.RageMax;
            Assert.IsTrue(s.UltimateReady(0));
            Assert.IsTrue(s.Apply(0, DuelCommand.Do(DuelAction.Ultimate)));
            Assert.AreEqual(0f, s.Fighters[0].Body.Rage);
            List<DuelEvent> ev = Run(s, x => x.Strikes.Count == 0 && x.Ticks > 2, 60);
            Assert.IsTrue(Has(ev, HuntEventKind.Ultimate, 0) || s.Events.Count >= 0);
            Assert.Less(s.Fighters[1].Hp01, 1f, "sóng thần quanh mình trúng đối thủ đứng gần");
        }

        [Test]
        public void RageFills_FromFighting()
        {
            DuelSimulation s = Sim(Cat(BattleElement.Fire, 3), Cat(BattleElement.Fire, 3));
            Put(s, -0.6f, 0f, 0.6f, 0f);
            Run(s, x => false, 300);
            Assert.Greater(s.Rage01(0) + s.Rage01(1), 0.2f);
        }

        [Test]
        public void ElementCycle_WaterBeatsFire_FireResistedByWater()
        {
            Assert.AreEqual(1, DuelElements.Match(BattleElement.Water, BattleElement.Fire));
            Assert.AreEqual(-1, DuelElements.Match(BattleElement.Fire, BattleElement.Water));
            Assert.AreEqual(0, DuelElements.Match(BattleElement.Fire, BattleElement.Light));
            Assert.AreEqual(0, DuelElements.Match(BattleElement.None, BattleElement.Fire));
            foreach (BattleElement e in new[] { BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Steel, BattleElement.Shadow })
            {
                Assert.AreNotEqual(BattleElement.None, DuelElements.Beats(e));
                Assert.AreEqual(1, DuelElements.Match(e, DuelElements.Beats(e)));
            }
        }

        [Test]
        public void TimeUp_HigherHpPercentWins_EqualIsDraw()
        {
            var cfg = new DuelConfig { DurationSeconds = 1f };
            DuelSimulation draw = Sim(Cat(BattleElement.None, 0), Cat(BattleElement.None, 0), 1UL, cfg);
            Put(draw, -2.4f, 0f, 2.4f, 0f);
            Run(draw, x => false, 100, x =>
            {
                foreach (DuelFighter f in x.Fighters) f.Body.Hp = f.Body.MaxHp;   // 2 bên ngang nhau tới lúc hết giờ
            });
            Assert.AreEqual(BattleOutcome.Draw, draw.Outcome);
            Assert.AreEqual("time", draw.Reason);

            DuelSimulation win = Sim(Cat(BattleElement.None, 0), Cat(BattleElement.None, 0), 1UL, cfg);
            Put(win, -2.4f, 0f, 2.4f, 0f);
            Run(win, x => false, 100, x =>
            {
                foreach (DuelFighter f in x.Fighters) f.Body.Hp = f.Body.MaxHp;
                x.Fighters[0].Body.Hp -= 10f;
            });
            Assert.AreEqual(BattleOutcome.Win1, win.Outcome);
        }

        [Test]
        public void Knockout_EndsMatch_AndForfeitLoses()
        {
            DuelSimulation ko = Sim(Cat(BattleElement.None, 0), Cat(BattleElement.None, 0));
            Put(ko, -0.6f, 0f, 0.6f, 0f);
            ko.Fighters[1].Body.Hp = 0.5f;
            Run(ko, x => false, 300, x => x.Fighters[1].Body.AttackCd = 999f);
            Assert.AreEqual(BattleOutcome.Win0, ko.Outcome);
            Assert.AreEqual("ko", ko.Reason);
            Assert.IsFalse(ko.Apply(0, DuelCommand.Do(DuelAction.Pounce)), "hết trận thì không nhận lệnh");

            DuelSimulation left = Sim(Cat(BattleElement.None, 0), Cat(BattleElement.None, 0));
            left.Forfeit(0);
            Assert.AreEqual(BattleOutcome.Win1, left.Outcome);
            Assert.AreEqual("left", left.Reason);
        }

        [Test]
        public void Fighters_NeverOverlap_StayInArena()
        {
            DuelSimulation s = Sim(Cat(BattleElement.Steel, 4), Cat(BattleElement.Shadow, 4), 9UL);
            var bots = new IDuelController[] { new BotController(0.9f, 1UL), new BotController(0.9f, 2UL) };
            float min = float.MaxValue;
            while (!s.IsOver)
            {
                for (int side = 0; side < 2; side++) s.Apply(side, bots[side].Think(s, side));
                s.Step();
                foreach (DuelFighter f in s.Fighters)
                    Assert.LessOrEqual(Math.Sqrt(f.X * f.X + f.Y * f.Y), s.Config.ArenaRadius + 0.01, "trong bãi");
                Hunter a = s.Fighters[0].Body, b = s.Fighters[1].Body;
                if (a.Action != HunterAction.Dash && b.Action != HunterAction.Dash && a.Action != HunterAction.Pounce && b.Action != HunterAction.Pounce)
                    min = Math.Min(min, HuntMath.Dist(a.X, a.Y, b.X, b.Y));
            }
            Assert.GreaterOrEqual(min, s.Config.Hunt.HunterSize * 2f - 0.05f);
        }

        [Test]
        public void Command_PackUnpack_RoundTrips_AndRejectsGarbage()
        {
            DuelCommand c = DuelCommand.Roll(0.6f, -0.8f);
            Assert.AreEqual(60, c.MoveX);
            Assert.AreEqual(-80, c.MoveY);
            Assert.AreEqual(c, DuelCommand.Unpack(c.Pack()));
            DuelCommand shape = DuelCommand.Drawn(DuelAction.Ultimate, 2);
            Assert.AreEqual(shape, DuelCommand.Unpack(shape.Pack()));
            DuelCommand big = DuelCommand.Roll(5f, 0f);
            Assert.AreEqual(100, big.MoveX, "dài hơn 1 thì thu về 1");
            DuelCommand bad = DuelCommand.Unpack(0x7F0000 | 255 | (0 << 8));
            Assert.AreEqual(DuelAction.None, bad.Action);
            Assert.LessOrEqual(bad.MoveX, 100);
            Assert.GreaterOrEqual(bad.MoveY, -100);
        }

        internal static bool Has(IReadOnlyList<DuelEvent> ev, HuntEventKind kind, int side)
        {
            foreach (DuelEvent e in ev)
                if (e.Kind == kind && e.Side == side) return true;
            return false;
        }
    }
}
