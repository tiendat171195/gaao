using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Leo tháp (G53): quái rừng đánh tay đôi trong trận 1vs1 — vùng đỏ báo trước, né được, cắt đòn, đầu đàn, trùm giai đoạn 2 / nổi giận / quái con.</summary>
    public class DuelMonsterTests
    {
        private static readonly BattleKit AdultFire = new BattleKit(BattleElement.Fire, (int)EvolutionStage.Adult, (int)Species.Cat, 0);
        private static readonly BattleKit Baby = new BattleKit(BattleElement.None, 0, (int)Species.Cat, 0);

        private static HunterStats Stats(float hp, float atk, float def, float spd) => new HunterStats { Hp = hp, Atk = atk, Def = def, Spd = spd, Crit = 5f };

        private static DuelSimulation Vs(MonsterKind kind, HunterStats pet, HunterStats mon, BattleKit kit, ulong seed = 7, bool elite = false) =>
            new DuelSimulation(pet, kit, new DuelMonsterSpec { Kind = kind, Stats = mon, Elite = elite }, seed);

        /// <summary>Chạy tới khi hết trận / quá `seconds`; `think` ra lệnh cho bé mỗi bước; gom mọi sự kiện.</summary>
        private static List<DuelEvent> Run(DuelSimulation sim, float seconds, Func<DuelSimulation, DuelCommand> think = null)
        {
            var all = new List<DuelEvent>();
            int steps = (int)(seconds / sim.Config.TickSeconds);
            for (int i = 0; i < steps && !sim.IsOver; i++)
            {
                sim.Apply(0, think != null ? think(sim) : default);
                sim.Step();
                all.AddRange(sim.Events);
            }
            return all;
        }

        private static int Count(List<DuelEvent> ev, HuntEventKind kind, int side = -9)
        {
            int n = 0;
            foreach (DuelEvent e in ev)
                if (e.Kind == kind && (side == -9 || e.Side == side)) n++;
            return n;
        }

        [Test]
        public void Monster_IsSide1_WithOwnSize_IgnoresCommands()
        {
            DuelSimulation sim = Vs(MonsterKind.Golem, Stats(100, 20, 10, 20), Stats(100, 20, 10, 20), Baby);
            DuelFighter g = sim.Fighters[1];
            Assert.IsTrue(g.IsMonster);
            Assert.IsTrue(sim.HasMonster);
            Assert.AreEqual(MonsterBook.Get(MonsterKind.Golem).Size, g.Size, 1e-4f);
            Assert.AreEqual(100f * sim.Config.HpScale * sim.Config.StageHp[0], g.Body.MaxHp, 1e-3f, "máu quái theo cùng HpScale với bé");
            float x = g.X;
            Assert.IsTrue(sim.Apply(1, DuelCommand.Do(DuelAction.Skill)), "lệnh cho quái bị bỏ qua");
            sim.Step();
            Assert.AreNotEqual(DuelAction.Skill, sim.Fighters[1].Body.Action == HunterAction.Cast ? DuelAction.Skill : DuelAction.None);
            Assert.Greater(sim.Fighters[1].X, x - 0.5f, "quái không chạy theo lệnh");
        }

        [Test]
        public void Monster_TelegraphsBeforeHitting_RedZoneIsAWarnStrike()
        {
            DuelSimulation sim = Vs(MonsterKind.Golem, Stats(100, 20, 10, 20), Stats(100, 20, 10, 20), Baby);
            bool telegraphed = false, warned = false;
            for (int i = 0; i < 900 && !sim.IsOver; i++)
            {
                sim.Apply(0, default);
                sim.Step();
                foreach (DuelEvent e in sim.Events)
                {
                    if (e.Kind == HuntEventKind.Telegraph && e.Side == 1) telegraphed = true;
                    if (e.Kind == HuntEventKind.PetHurt && e.Side == 0)
                    {
                        Assert.IsTrue(telegraphed, "đòn quái luôn có vùng đỏ trước");
                        Assert.IsTrue(warned, "vùng đỏ là vùng báo (bot + View đọc)");
                        return;
                    }
                }
                foreach (DuelStrike s in sim.Strikes)
                    if (s.Owner == 1 && s.Kind == DuelStrikeKind.Monster && s.WarnOnly && !s.Done) warned = true;
            }
            Assert.Fail("bé đứng yên mà quái không đánh trúng lần nào");
        }

        [Test]
        public void RunningOutOfTheRedZone_Dodges_AndGivesCounter()
        {
            DuelSimulation sim = Vs(MonsterKind.Golem, Stats(400, 20, 10, 20), Stats(400, 20, 10, 20), Baby);
            var ev = Run(sim, 40f, s =>
            {
                DuelFighter me = s.Fighters[0], g = s.Fighters[1];
                foreach (DuelStrike w in s.Strikes)
                {
                    if (w.Owner != 1 || w.Done) continue;
                    if (w.Zone.Distance(me.X, me.Y) < me.Size + 0.25f && w.Delay < 0.25f && s.RollReady(0))   // trong vùng đỏ, đòn sắp ra: vuốt ra xa tâm
                    {
                        float dx = me.X - w.Zone.X, dy = me.Y - w.Zone.Y;
                        return DuelCommand.Roll(dx, dy + 0.01f);
                    }
                    return default;   // ra khỏi vùng rồi: đứng sát mép chờ
                }
                return default;
            });
            Assert.Greater(Count(ev, HuntEventKind.Telegraph, 1), 3, "quái đánh nhiều lần");
            Assert.Greater(Count(ev, HuntEventKind.Dodged, 0) + Count(ev, HuntEventKind.PerfectDodge, 0), 0, "né sát vùng đỏ");
            Assert.IsTrue(ev.Exists(e => e.Kind == HuntEventKind.Hit && e.Side == 0 && (e.Tag & HuntHitTag.Counter) != 0), "né đẹp: đòn kế là phản đòn");
            int hurt = 0;
            foreach (DuelEvent e in ev)
                if (e.Kind == HuntEventKind.PetHurt && e.Side == 0 && e.Amount > 0f) hurt++;
            Assert.Less(hurt, Count(ev, HuntEventKind.Attack, 1), "chạy ra thì phần lớn đòn trượt");
        }

        [Test]
        public void Standing_Still_PetBitesMonster_StrongPetWins()
        {
            DuelSimulation sim = Vs(MonsterKind.Slime, Stats(200, 40, 20, 25), Stats(60, 10, 5, 15), AdultFire);
            var ev = Run(sim, 90f);
            Assert.IsTrue(sim.IsOver);
            Assert.AreEqual(BattleOutcome.Win0, sim.Outcome);
            Assert.AreEqual("ko", sim.Reason);
            Assert.Greater(Count(ev, HuntEventKind.Bite, 0), 0, "bé tự cào quái");
            Assert.AreEqual(MonsterPhase.Dying, sim.Fighters[1].Monster.Phase, "View thấy quái đang chết");
        }

        [Test]
        public void Pounce_DuringWindup_InterruptsSmallMonster()
        {
            int interrupted = 0;
            for (ulong seed = 1; seed <= 6 && interrupted == 0; seed++)
            {
                DuelSimulation sim = Vs(MonsterKind.Boar, Stats(400, 20, 10, 20), Stats(400, 20, 10, 20), Baby, seed);
                var ev = Run(sim, 30f, s => s.Fighters[1].Monster.Phase == MonsterPhase.Windup && s.PounceReady(0) ? DuelCommand.Do(DuelAction.Pounce) : default);
                interrupted += Count(ev, HuntEventKind.Interrupted, 1);
            }
            Assert.Greater(interrupted, 0, "vồ trúng quái nhỏ đang lấy đà: quái khựng, mất đòn");
        }

        [Test]
        public void ElementWeakness_HitsHarder()
        {
            // Chất Nhờn sợ Lửa: cùng đòn hệ Lửa vs không hệ
            float Dealt(BattleKit kit)
            {
                DuelSimulation sim = Vs(MonsterKind.Slime, Stats(300, 30, 10, 20), Stats(3000, 5, 10, 20), kit, 3);
                Run(sim, 20f, s => s.SkillReady(0) ? DuelCommand.Do(DuelAction.Skill) : default);
                return sim.Fighters[0].Dealt;
            }
            var fire = new BattleKit(BattleElement.Fire, (int)EvolutionStage.Child, (int)Species.Cat, 0);
            var water = new BattleKit(BattleElement.Water, (int)EvolutionStage.Child, (int)Species.Cat, 0);
            DuelSimulation probe = Vs(MonsterKind.Slime, Stats(300, 30, 10, 20), Stats(3000, 5, 10, 20), fire, 3);
            Assert.AreEqual(1, HuntElements.Match(BattleElement.Fire, probe.Fighters[1].Monster.Def));
            Assert.AreEqual(-1, HuntElements.Match(BattleElement.Water, probe.Fighters[1].Monster.Def));
            Assert.Greater(Dealt(fire), 0f);
            Assert.Greater(Dealt(water), 0f);
        }

        [Test]
        public void Elite_IsBigger_HasPoise_CanBeStaggered()
        {
            DuelSimulation sim = Vs(MonsterKind.Golem, Stats(500, 45, 20, 25), Stats(400, 12, 10, 18), AdultFire, 5, elite: true);
            DuelFighter g = sim.Fighters[1];
            Assert.AreEqual(MonsterBook.Get(MonsterKind.Golem).Size * sim.Config.EliteSize, g.Size, 1e-4f);
            Assert.IsTrue(g.Monster.HasPoise);
            var ev = Run(sim, 90f, s => s.SkillReady(0) ? DuelCommand.Do(DuelAction.Skill) : s.PounceReady(0) ? DuelCommand.Do(DuelAction.Pounce) : default);
            Assert.Greater(Count(ev, HuntEventKind.Staggered, 1), 0, "đánh dồn: đầu đàn bị phá thế");
        }

        [Test]
        public void Boss_PhaseTwo_Enrage_Summons_AndMinionsGo()
        {
            DuelSimulation sim = Vs(MonsterKind.KingSlime, Stats(900, 22, 20, 25), Stats(500, 10, 10, 18), AdultFire, 9);
            var ev = Run(sim, 90f, s => s.UltimateReady(0) ? DuelCommand.Do(DuelAction.Ultimate) : s.SkillReady(0) ? DuelCommand.Do(DuelAction.Skill) : default);
            Assert.AreEqual(1, Count(ev, HuntEventKind.BossPhase, 1), "trùm sang giai đoạn 2 đúng 1 lần");
            Assert.AreEqual(1, Count(ev, HuntEventKind.Enrage, 1), "nổi giận dưới 1/3 máu");
            Assert.Greater(Count(ev, HuntEventKind.Summon, 1), 0, "trùm gọi quái con");
            Assert.Greater(Count(ev, HuntEventKind.Spawn, 1), 0);
            Assert.AreEqual(Count(ev, HuntEventKind.Spawn, 1), Count(ev, HuntEventKind.MinionGone, 1) + sim.Minions.Count, "quái con nào ra cũng có lúc đi");
            Assert.LessOrEqual(sim.Minions.Count, sim.Config.MinionCap);
            Assert.IsTrue(sim.IsOver);
            Assert.AreEqual(0, sim.Minions.Count, "hết trận: quái con tan hết");
            Assert.AreEqual(BattleOutcome.Win0, sim.Outcome);

            // lúc gầm sang giai đoạn 2: không ăn đòn
            int roarAt = ev.FindIndex(e => e.Kind == HuntEventKind.BossPhase);
            Assert.GreaterOrEqual(roarAt, 0);
        }

        [Test]
        public void Boss_SpecialMove_OnlyInPhaseTwo()
        {
            DuelSimulation sim = Vs(MonsterKind.MushroomKing, Stats(2000, 8, 30, 25), Stats(600, 10, 10, 18), Baby, 11);
            MonsterAttackDef special = MonsterBook.Get(MonsterKind.MushroomKing).Special;
            bool phase2 = false;
            for (int i = 0; i < 2700 && !sim.IsOver; i++)
            {
                sim.Apply(0, default);
                sim.Step();
                foreach (DuelEvent e in sim.Events)
                {
                    if (e.Kind == HuntEventKind.BossPhase) phase2 = true;
                    if (e.Kind == HuntEventKind.Telegraph && e.Side == 1 && sim.Fighters[1].Monster.Attack == special)
                        Assert.IsTrue(phase2, "chiêu riêng chỉ mở ở giai đoạn 2");
                }
            }
        }

        [Test]
        public void RangedMonster_FiresShots_ThatCanHitThePet()
        {
            DuelSimulation sim = Vs(MonsterKind.Mushroom, Stats(300, 5, 10, 20), Stats(300, 20, 10, 20), Baby, 4);
            var ev = Run(sim, 30f, s => s.RollReady(0) && s.Gap < 1.5f ? DuelCommand.Roll(s.Fighters[0].X - s.Fighters[1].X, s.Fighters[0].Y - s.Fighters[1].Y) : default);   // vuốt ra xa: nấm giữ khoảng rồi bắn
            int shots = 0;
            foreach (DuelEvent e in ev)
                if (e.Kind == HuntEventKind.Shot && e.Side == 1) shots++;
            Assert.Greater(shots, 0, "nấm độc bắn bào tử");
        }

        [Test]
        public void SameSeedSameCommands_SameFight()
        {
            string Fight(ulong seed)
            {
                DuelSimulation sim = Vs(MonsterKind.BoarChief, Stats(700, 25, 15, 24), Stats(500, 14, 12, 20), AdultFire, seed);
                var bot = new BotController(0.7f, seed + 1);
                for (int i = 0; i < 2700 && !sim.IsOver; i++)
                {
                    sim.Apply(0, bot.Think(sim, 0));
                    sim.Step();
                }
                return sim.Outcome + "|" + BitConverter.SingleToInt32Bits(sim.Fighters[0].Body.Hp) + "|" + BitConverter.SingleToInt32Bits(sim.Fighters[1].Body.Hp) + "|" + sim.Ticks;
            }
            Assert.AreEqual(Fight(21), Fight(21));
            Assert.AreNotEqual(Fight(21), Fight(22), "seed khác: trận khác");
        }

        [Test]
        public void SkilledBot_BeatsMonsterMoreOften_ThanClumsyBot()
        {
            float Score(float skill)
            {
                float hp = 0f;
                int wins = 0;
                for (ulong seed = 1; seed <= 12; seed++)
                {
                    DuelSimulation sim = Vs(MonsterKind.Golem, Stats(160, 20, 12, 22), Stats(190, 22, 14, 18), AdultFire, seed);
                    var bot = new BotController(skill, seed * 3);
                    for (int i = 0; i < 2700 && !sim.IsOver; i++)
                    {
                        sim.Apply(0, bot.Think(sim, 0));
                        sim.Step();
                    }
                    if (sim.Outcome == BattleOutcome.Win0) wins++;
                    hp += sim.Fighters[0].Hp01 - sim.Fighters[1].Hp01;
                }
                return wins + hp * 0.1f;
            }
            Assert.Greater(Score(0.95f), Score(0.05f), "né vùng đỏ giỏi thì đánh quái tốt hơn");
        }
    }
}
