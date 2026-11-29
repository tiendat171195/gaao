using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawFit.Battle;
using PawFit.Core;

namespace PawFit.Tests
{
    /// <summary>
    /// Luật trận Phase 16: nhảy (đòn dưới đất trượt qua), húc đón trên không, bổ xuống phá thế đỡ, né sang bên + né đẹp,
    /// đòn có tên (Sao băng, Phản công, Liên hoàn trảo, Bổ núi), 3 chiêu hệ theo ô vẽ hình, bot dùng đòn mới, đấu lại ra đúng như cũ.
    /// </summary>
    public class PvpMovesTests
    {
        /// <summary>Nhiều máu, ATK 10, DEF 0, không chí mạng, SPD bằng nhau (không ai phải chờ ra đòn đầu) => damage = 10 × sức chiêu × hệ số.</summary>
        private static readonly FighterStats Tough = new FighterStats(100000, 10, 0, 10, 0);

        private static SwipeResult K(SwipeKind k, float q = 1f, int dir = 0) => new SwipeResult { Kind = k, Quality = q, Direction = dir };

        private static SwipeResult Draw(int slot) => K(SwipeKind.Skill, 1f, slot);

        private static BattleSimulation Sim(BattleConfig cfg = null, BattleKit? a = null, BattleKit? b = null) =>
            new BattleSimulation(Tough, Tough, cfg, 3, null, null, 0, a, b);

        private static List<BattleEvent> Run(BattleSimulation sim, float seconds, List<BattleEvent> ev = null)
        {
            ev = ev ?? new List<BattleEvent>();
            int n = (int)Math.Round(seconds / sim.Config.TickSeconds);
            for (int i = 0; i < n && !sim.IsOver; i++) sim.Tick(ev);
            return ev;
        }

        private static float Lost(BattleSimulation sim, int side) => sim.Fighters[side].Stats.Hp - sim.Fighters[side].Hp;

        [Test]
        public void Inputs_MapToMoves_AirborneTapOrDownIsDive()
        {
            Assert.AreEqual(MoveKind.Quick, BattleSimulation.MoveOf(SwipeKind.Tap));
            Assert.AreEqual(MoveKind.Heavy, BattleSimulation.MoveOf(SwipeKind.Hold));
            Assert.IsNull(BattleSimulation.MoveOf(SwipeKind.Jump));
            Assert.IsNull(BattleSimulation.MoveOf(SwipeKind.Dodge));
            Assert.IsNull(BattleSimulation.MoveOf(SwipeKind.Down), "đứng dưới đất vuốt xuống = đỡ");
            Assert.AreEqual(MoveKind.Special, BattleSimulation.MoveOf(Draw(0)));
            Assert.AreEqual(MoveKind.Special2, BattleSimulation.MoveOf(Draw(1)));
            Assert.AreEqual(MoveKind.Special3, BattleSimulation.MoveOf(Draw(2)));
            Assert.AreEqual(MoveKind.Ultimate, BattleSimulation.MoveOf(Draw(3)));
            Assert.IsNull(BattleSimulation.MoveOf(Draw(7)));

            BattleSimulation sim = Sim();
            var ev = new List<BattleEvent>();
            Assert.IsTrue(sim.Submit(0, K(SwipeKind.Jump), ev));
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Jumped && e.Side == 0));
            Assert.IsTrue(sim.Fighters[0].Airborne);
            Assert.AreEqual(MoveKind.Dive, sim.MoveFor(0, K(SwipeKind.Tap)));
            Assert.AreEqual(MoveKind.Dive, sim.MoveFor(0, K(SwipeKind.Hold)));
            Assert.AreEqual(MoveKind.Dive, sim.MoveFor(0, K(SwipeKind.Down)));
            Assert.AreEqual(MoveKind.Special, sim.MoveFor(0, Draw(0)), "vẽ hình lúc đang nhảy: chạm đất mới ra");
            Assert.IsFalse(sim.Submit(0, K(SwipeKind.Jump)), "đang trên không: không nhảy thêm được");
        }

        [Test]
        public void Jump_GroundAttacksMiss_ThenLands()
        {
            BattleSimulation sim = Sim();
            sim.Submit(1, K(SwipeKind.Jump));
            sim.Submit(0, K(SwipeKind.Tap));   // cắn lấy đà 0,15 giây: tới nơi lúc bên 1 còn trên không
            List<BattleEvent> ev = Run(sim, 0.3f);
            BattleEvent miss = ev.Find(e => e.Kind == BattleEventKind.Missed);
            Assert.AreEqual(BattleEventKind.Missed, miss.Kind);
            Assert.AreEqual(0, miss.Side);
            Assert.AreEqual(1, miss.Index, "trượt vì đối thủ nhảy qua");
            Assert.AreEqual(0f, Lost(sim, 1), 1e-4f);
            Assert.AreEqual(0, sim.Fighters[0].Combo, "đánh trượt: mất combo");
            ev = Run(sim, 0.4f);
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Landed && e.Side == 1 && e.Index == 0), "hết 0,6 giây thì chạm đất");
            Assert.IsFalse(sim.Fighters[1].Airborne);
        }

        [Test]
        public void Heavy_CatchesJumper_AntiAirBonus_KnocksDown()
        {
            BattleSimulation sim = Sim();
            sim.Submit(1, K(SwipeKind.Jump));
            sim.Submit(0, K(SwipeKind.Hold));   // húc lấy đà 0,35 giây < 0,6 giây trên không
            List<BattleEvent> ev = Run(sim, 0.4f);
            BattleEvent hit = ev.Find(e => e.Kind == BattleEventKind.Hit);
            Assert.AreEqual(MoveKind.Heavy, hit.Move);
            Assert.AreEqual(10f * 1.6f * sim.Config.AntiAirFactor, hit.Damage, 1e-3f, "húc trúng đối thủ đang nhảy: ×1,25");
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Landed && e.Side == 1 && e.Index == 2), "bị kéo xuống đất");
            Assert.IsFalse(sim.Fighters[1].Airborne);
            Assert.Greater(sim.Fighters[1].LandLag, 0.1f, "khựng lại sau khi bị kéo xuống");
        }

        [Test]
        public void Dive_BreaksGuard_Lands_ThenMeteorFollowUp()
        {
            BattleSimulation sim = Sim();
            var ev = new List<BattleEvent>();
            sim.Submit(0, K(SwipeKind.Jump));
            Run(sim, 0.1f, ev);
            Assert.IsTrue(sim.Submit(0, K(SwipeKind.Down), ev), "đang nhảy vuốt xuống = bổ xuống");
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.AttackStarted && e.Move == MoveKind.Dive));
            sim.Submit(1, K(SwipeKind.Down));   // bên 1 đỡ ngay (cả trong khung phản đòn) — bổ xuống vẫn phá được
            Run(sim, 0.2f, ev);
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.GuardBroken && e.Side == 0 && e.Move == MoveKind.Dive));
            Assert.IsFalse(ev.Exists(e => e.Kind == BattleEventKind.Countered || e.Kind == BattleEventKind.Blocked), "không bị đỡ, không bị phản đòn");
            BattleEvent dive = ev.Find(e => e.Kind == BattleEventKind.Hit && e.Move == MoveKind.Dive);
            Assert.AreEqual(10f * sim.Config.DivePower, dive.Damage, 1e-3f, "trúng đủ sát thương");
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Landed && e.Side == 0 && e.Index == 1), "bổ xuống tới đất");
            Assert.IsFalse(sim.Fighters[0].Airborne);
            Assert.Greater(sim.Fighters[0].MeteorLeft, 0f);

            // đánh tiếp ngay khi rảnh: Sao băng (×1,6 + hất văng)
            for (int i = 0; i < 60 && sim.AttackReadyIn(0) > 0f; i++) sim.Tick(ev);
            Assert.IsTrue(sim.Submit(0, K(SwipeKind.Tap), ev));
            for (int i = 0; i < 30 && !ev.Exists(e => e.Kind == BattleEventKind.Named); i++) sim.Tick(ev);
            BattleEvent named = ev.Find(e => e.Kind == BattleEventKind.Named);
            Assert.AreEqual(Signature.Meteor, named.Signature);
            BattleEvent follow = ev.FindLast(e => e.Kind == BattleEventKind.Hit && e.Move == MoveKind.Quick);
            Assert.AreEqual(10f * sim.ComboFactor(2) * sim.Config.MeteorFactor, follow.Damage, 1e-3f);
            Assert.GreaterOrEqual(sim.Fighters[1].Cooldown, BattleSimulation.KnockbackDelay - sim.Config.TickSeconds, "bị hất văng");
        }

        [Test]
        public void Dodge_PerfectTiming_WhiffOpens_RiposteAlwaysCrits()
        {
            BattleSimulation sim = Sim();
            var ev = new List<BattleEvent>();
            sim.Submit(0, K(SwipeKind.Hold));   // húc: tới nơi sau 0,35 giây
            Run(sim, 0.25f, ev);
            Assert.IsTrue(sim.Submit(1, K(SwipeKind.Dodge, 1f, -1), ev));
            BattleEvent dodged = ev.Find(e => e.Kind == BattleEventKind.Dodged);
            Assert.AreEqual(-1, dodged.Dir, "né sang trái");
            Run(sim, 0.15f, ev);
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Missed && e.Side == 0 && e.Index == 0), "đòn húc bị né");
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.PerfectDodge && e.Side == 1), "né sát lúc đòn tới = né đẹp");
            Assert.AreEqual(0f, Lost(sim, 1), 1e-4f);
            Assert.Greater(sim.Fighters[0].Open, 0f, "kẻ đánh hụt bị hở");
            Assert.Greater(sim.Fighters[1].CounterLeft, 0f);

            Assert.IsTrue(sim.Submit(1, K(SwipeKind.Hold), ev), "né đẹp: đánh trả ngay được");
            Run(sim, 0.45f, ev);
            BattleEvent riposte = ev.FindLast(e => e.Kind == BattleEventKind.Hit && e.Side == 1);
            Assert.IsTrue(riposte.Crit, "Phản công chắc chắn chí mạng");
            Assert.AreEqual(10f * 1.6f * sim.Config.CounterBoostFactor * sim.Config.CritMultiplier, riposte.Damage, 1e-3f);
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Named && e.Signature == Signature.Riposte && e.Side == 1));
        }

        [Test]
        public void Dodge_Timing_LateIsPlainDodge_TooEarlyGetsHit()
        {
            BattleSimulation plain = Sim();
            plain.Submit(0, K(SwipeKind.Hold));
            Run(plain, 0.1f);
            plain.Submit(1, K(SwipeKind.Dodge, 1f, 1));   // né 0,25 giây trước đòn: vẫn né được nhưng không đẹp
            List<BattleEvent> ev = Run(plain, 0.35f);
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Missed));
            Assert.IsFalse(ev.Exists(e => e.Kind == BattleEventKind.PerfectDodge));
            Assert.AreEqual(0f, plain.Fighters[1].CounterLeft);

            BattleSimulation early = Sim();
            early.Submit(1, K(SwipeKind.Dodge, 1f, 1));   // né trước cả lúc đối thủ vung đòn: hết né thì dính
            early.Submit(0, K(SwipeKind.Hold));
            ev = Run(early, 0.45f);
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Hit && e.Side == 0));
            Assert.IsFalse(early.Submit(1, K(SwipeKind.Dodge, 1f, 1)), "vừa né xong: chờ né lại");
        }

        [Test]
        public void Dodge_CannotEscapeUltimate_OrVortex()
        {
            var cfg = new BattleConfig { UltimateNeedsRage = false };
            BattleSimulation sim = Sim(cfg, BattleKit.Classic);
            sim.Submit(0, K(SwipeKind.Z));   // Tuyệt chiêu lấy đà 0,7 giây
            Run(sim, 0.6f);
            sim.Submit(1, K(SwipeKind.Dodge, 1f, 1));
            List<BattleEvent> ev = Run(sim, 0.3f);
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Hit && e.Move == MoveKind.Ultimate), "Tuyệt chiêu: không né được");

            BattleSimulation water = Sim(cfg, new BattleKit(BattleElement.Water, 2));
            Assert.IsTrue(water.SpecOf(0, MoveKind.Special2).Undodgeable);
            water.Submit(0, Draw(1));   // Xoáy nước cuốn lại
            Run(water, 0.3f);
            water.Submit(1, K(SwipeKind.Dodge, 1f, -1));
            ev = Run(water, 0.3f);
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Hit && e.Move == MoveKind.Special2), "xoáy nước cuốn cả kẻ đang né");
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Slowed && e.Side == 1));
        }

        [Test]
        public void Dive_CanBeDodged_PerfectDodgePunishesDiver()
        {
            BattleSimulation sim = Sim();
            sim.Submit(0, K(SwipeKind.Jump));
            Run(sim, 0.1f);
            sim.Submit(0, K(SwipeKind.Tap));   // chạm lúc đang nhảy = bổ xuống
            sim.Submit(1, K(SwipeKind.Dodge, 1f, 1));
            List<BattleEvent> ev = Run(sim, 0.2f);
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Missed && e.Move == MoveKind.Dive));
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.PerfectDodge && e.Side == 1));
            Assert.IsFalse(sim.Fighters[0].Airborne, "bổ hụt vẫn rơi xuống đất");
            Assert.AreEqual(0f, sim.Fighters[0].MeteorLeft, "bổ hụt: không có Sao băng");
        }

        [Test]
        public void Crush_FullyChargedHeavy_BreaksGuard_NormalHeavyIsBlocked()
        {
            BattleSimulation crush = Sim();
            crush.Submit(1, K(SwipeKind.Down));   // đỡ sớm (quá khung phản đòn)
            crush.Submit(0, K(SwipeKind.Hold, 1.3f));
            List<BattleEvent> ev = Run(crush, 0.45f);
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.GuardBroken && e.Side == 0));
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Named && e.Signature == Signature.Crush));
            Assert.AreEqual(10f * 1.6f * 1.3f, ev.Find(e => e.Kind == BattleEventKind.Hit).Damage, 1e-3f, "phá thế đỡ: trúng đủ");

            BattleSimulation normal = Sim();
            normal.Submit(1, K(SwipeKind.Down));
            normal.Submit(0, K(SwipeKind.Hold, 1.1f));
            ev = Run(normal, 0.45f);
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Blocked));
            Assert.IsFalse(ev.Exists(e => e.Kind == BattleEventKind.GuardBroken));
            Assert.AreEqual(10f * 1.6f * 1.1f * normal.Config.GuardDamageFactor, ev.Find(e => e.Kind == BattleEventKind.Blocked).Damage, 1e-3f);
        }

        [Test]
        public void Flurry_ThirdBiteInARow_HeavierAndKnocksBack_HeavyBreaksTheChain()
        {
            BattleSimulation sim = Sim();
            var ev = new List<BattleEvent>();
            for (int i = 0; i < 3; i++)
            {
                sim.Submit(0, K(SwipeKind.Tap));
                Run(sim, 0.7f, ev);
            }
            List<BattleEvent> bites = ev.FindAll(e => e.Kind == BattleEventKind.Hit);
            Assert.AreEqual(3, bites.Count);
            Assert.AreEqual(10f * sim.ComboFactor(3) * sim.Config.FlurryFactor, bites[2].Damage, 1e-3f);
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Named && e.Signature == Signature.Flurry));

            BattleSimulation mixed = Sim();
            ev.Clear();
            foreach (SwipeKind k in new[] { SwipeKind.Tap, SwipeKind.Tap, SwipeKind.Hold, SwipeKind.Tap })
            {
                mixed.Submit(0, K(k));
                Run(mixed, 0.7f, ev);
            }
            Assert.IsFalse(ev.Exists(e => e.Kind == BattleEventKind.Named), "chen 1 đòn húc: chuỗi cắn bắt đầu lại");
        }

        [Test]
        public void Airborne_DrawnSkill_WaitsInBuffer_UntilLanding()
        {
            BattleSimulation sim = Sim(null, new BattleKit(BattleElement.Fire, 1));
            var ev = new List<BattleEvent>();
            sim.Submit(0, K(SwipeKind.Jump));
            Run(sim, 0.4f, ev);
            Assert.IsTrue(sim.Submit(0, Draw(0), ev), "sắp chạm đất: giữ lại");
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Queued));
            Assert.IsFalse(ev.Exists(e => e.Kind == BattleEventKind.AttackStarted));
            Run(sim, 0.4f, ev);
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.AttackStarted && e.Move == MoveKind.Special), "chạm đất xong thì ra chiêu");
        }

        [Test]
        public void HitsAir_Specials_CatchJumpers_OthersPassUnder()
        {
            BattleSimulation light = Sim(null, new BattleKit(BattleElement.Light, 1));
            Assert.IsTrue(light.SpecOf(0, MoveKind.Special).HitsAir, "tia sáng bắn trúng cả trên không");
            light.Submit(1, K(SwipeKind.Jump));
            light.Submit(0, Draw(0));
            List<BattleEvent> ev = Run(light, 0.5f);
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Hit && e.Move == MoveKind.Special));

            BattleSimulation fire = Sim(null, new BattleKit(BattleElement.Fire, 1));
            Assert.IsFalse(fire.SpecOf(0, MoveKind.Special).HitsAir);
            fire.Submit(1, K(SwipeKind.Jump));
            fire.Submit(0, Draw(0));
            ev = Run(fire, 0.5f);
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Missed && e.Move == MoveKind.Special), "cầu lửa bay dưới chân");
        }

        [Test]
        public void ElementKits_ThreeSpecials_UnlockChildTeenAdult_EachWithItsOwnGesture()
        {
            foreach (BattleElement e in ElementSkills.Elements)
            {
                for (int stage = 0; stage <= 4; stage++)
                {
                    BattleSimulation sim = Sim(new BattleConfig { UltimateNeedsRage = false }, new BattleKit(e, stage));
                    Assert.AreEqual(stage >= 1, sim.IsUnlocked(0, MoveKind.Special), e + " " + stage);
                    Assert.AreEqual(stage >= 2, sim.IsUnlocked(0, MoveKind.Special2), e + " " + stage);
                    Assert.AreEqual(stage >= 3, sim.IsUnlocked(0, MoveKind.Special3), e + " " + stage);
                    Assert.AreEqual(stage >= 3, sim.IsUnlocked(0, MoveKind.Ultimate), e + " " + stage);
                    Assert.IsTrue(sim.IsUnlocked(0, MoveKind.Dive), "bổ xuống: ai cũng có");
                    var ev = new List<BattleEvent>();
                    if (stage < 2)
                    {
                        Assert.IsFalse(sim.Submit(0, Draw(1), ev));
                        Assert.IsTrue(ev.Exists(x => x.Kind == BattleEventKind.Locked && x.Move == MoveKind.Special2), "chưa lớn tới: báo chưa mở");
                    }
                    else Assert.IsTrue(sim.Submit(0, Draw(1)));
                }
                SkillSpec s2 = ElementSkills.Special2(e);
                Assert.IsNotEmpty(s2.Name);
                Assert.IsNotEmpty(ElementSkills.Describe(s2));
                var shapes = new HashSet<Shape>();
                for (int slot = 0; slot < 4; slot++) Assert.IsTrue(shapes.Add(SkillGestures.Of(e, slot)), e + ": mỗi chiêu 1 hình riêng");
                for (int slot = 0; slot < 4; slot++) Assert.AreEqual(slot, SkillGestures.SlotOf(e, SkillGestures.Of(e, slot)));
            }
            BattleSimulation none = Sim(null, new BattleKit(BattleElement.None, 4));
            Assert.IsFalse(none.IsUnlocked(0, MoveKind.Special2), "chưa có hệ: không có chiêu hệ 2 / 3");
            Assert.IsFalse(none.IsUnlocked(0, MoveKind.Special3));
            Assert.AreEqual("Lốc lửa", ElementSkills.Special2(BattleElement.Fire).Name);
            Assert.IsTrue(ElementSkills.Special2(BattleElement.Fire).HitsAir, "lốc xoáy cuốn cả trên không");
        }

        [Test]
        public void Bots_UseJumpDodgeDiveAndNamedMoves_AndReplayExactly()
        {
            var kinds = new HashSet<BattleEventKind>();
            var moves = new HashSet<MoveKind>();
            var sigs = new HashSet<Signature>();
            var mid = new FighterStats(600, 30, 20, 20, 5);
            for (ulong seed = 1; seed <= 12; seed++)
            {
                var ev = new List<BattleEvent>();
                BattleKit kit = new BattleKit((BattleElement)(1 + (int)(seed % 5)), 4);
                var sim = new BattleSimulation(mid, mid, null, seed, null, null, 0, kit, kit);
                var a = new BattleBot(0, BotLevel.Hard, seed * 3, BotConfig.Persona(0.9f, (BotStyle)(seed % 4)));
                var b = new BattleBot(1, BotLevel.Hard, seed * 5, BotConfig.Persona(0.8f, (BotStyle)((seed + 1) % 4)));
                while (!sim.IsOver)
                {
                    SwipeResult? sa = a.Think(sim);
                    if (sa.HasValue) sim.Submit(0, sa.Value, ev);
                    SwipeResult? sb = b.Think(sim);
                    if (sb.HasValue) sim.Submit(1, sb.Value, ev);
                    sim.Tick(ev);
                }
                foreach (BattleEvent e in ev)
                {
                    kinds.Add(e.Kind);
                    if (e.Kind == BattleEventKind.AttackStarted) moves.Add(e.Move);
                    if (e.Kind == BattleEventKind.Named) sigs.Add(e.Signature);
                }
            }
            foreach (BattleEventKind k in new[] { BattleEventKind.Jumped, BattleEventKind.Dodged, BattleEventKind.Missed, BattleEventKind.PerfectDodge,
                                                  BattleEventKind.GuardBroken, BattleEventKind.Named, BattleEventKind.Landed })
                Assert.IsTrue(kinds.Contains(k), "bot giỏi có dùng: " + k);
            foreach (MoveKind m in new[] { MoveKind.Dive, MoveKind.Special, MoveKind.Special2, MoveKind.Special3, MoveKind.Ultimate })
                Assert.IsTrue(moves.Contains(m), "bot dùng đủ chiêu đã mở: " + m);
            Assert.GreaterOrEqual(sigs.Count, 3, "đòn có tên: " + string.Join(", ", sigs));

            // máy chủ và máy cùng seed + cùng nét: ra đúng kết quả từng bit
            BattleSimulation x = Replay(77), y = Replay(77);
            Assert.AreEqual(x.Outcome, y.Outcome);
            Assert.AreEqual(x.Fighters[0].Hp, y.Fighters[0].Hp);
            Assert.AreEqual(x.Fighters[1].Hp, y.Fighters[1].Hp);
            Assert.AreEqual(x.Time, y.Time);
        }

        private static BattleSimulation Replay(ulong seed)
        {
            var kit = new BattleKit(BattleElement.Shadow, 3);
            var sim = new BattleSimulation(new FighterStats(500, 30, 20, 20, 10), new FighterStats(500, 30, 20, 21, 10), null, seed, null, null, 0, kit,
                                           new BattleKit(BattleElement.Steel, 3));
            BattleBot.Simulate(sim, new BattleBot(0, BotLevel.Hard, 5, BotConfig.Persona(1f, BotStyle.Technical)),
                               new BattleBot(1, BotLevel.Hard, 6, BotConfig.Persona(1f, BotStyle.Defensive)));
            return sim;
        }

        [Test]
        public void TrainingDummy_NeverJumpsOrDodges()
        {
            var sim = new BattleSimulation(Tough, Tough, new BattleConfig { DurationSeconds = 30f }, 4);
            var dummy = new BattleBot(1, BotLevel.Easy, 9);
            var ev = new List<BattleEvent>();
            for (int i = 0; i < 30 * 30 && !sim.IsOver; i++)
            {
                if (i % 30 == 0) sim.Submit(0, K(i % 60 == 0 ? SwipeKind.Hold : SwipeKind.Jump), ev);
                SwipeResult? s = dummy.Think(sim);
                if (s.HasValue) sim.Submit(1, s.Value, ev);
                sim.Tick(ev);
            }
            Assert.IsFalse(ev.Exists(e => (e.Kind == BattleEventKind.Jumped || e.Kind == BattleEventKind.Dodged) && e.Side == 1),
                           "hình nộm Dễ (sân tập) không nhảy / né: người mới tập cho dễ");
        }

        [Test]
        public void LearnedMask_SevenMoves_LessonOrder()
        {
            Assert.AreEqual(127, FeedSides.LearnedBits);
            bool[] all = FeedSides.Learned(FeedSides.LearnedBits);
            Assert.AreEqual(BattleSimulation.MoveCount, all.Length);
            Assert.IsTrue(Array.TrueForAll(all, v => v));
            int mask = (1 << (int)MoveKind.Quick) | (1 << (int)MoveKind.Special3);
            Assert.AreEqual(mask, FeedSides.Mask(FeedSides.Learned(mask)));
            Assert.AreEqual(mask, FeedSides.Mask(FeedSides.Learned(mask | 1024)) & mask, "bit lạ bị bỏ");
            Assert.AreEqual(3, BattleSession.LessonMask(2), "học xong 2 bài: cắn + húc");
            Assert.AreEqual(3 | (1 << (int)MoveKind.Dive), BattleSession.LessonMask(3), "bài thứ 3 = bổ xuống");
            Assert.AreEqual(FeedSides.LearnedBits, BattleSession.LessonMask(99));
            Assert.AreEqual(MoveKind.Ultimate, BattleSession.LessonOrder[BattleSession.LessonOrder.Length - 1], "Tuyệt chiêu học sau cùng");
        }
    }

    /// <summary>Nhận thao tác màn dọc (Phase 16): chạm / giữ / vuốt thẳng / vẽ hình theo hệ (mỗi hệ 4 hình), kể cả vẽ lệch, run tay, ngược chiều.</summary>
    public class TouchRecognizerTests
    {
        private readonly TouchRecognizer _rec = new TouchRecognizer();

        /// <summary>
        /// Nét vẽ theo mẫu hình: cỡ `size` px, nghiêng `tilt` độ, run tay ±`noise` px, vẽ ngược chiều (`reverse`), lật trái-phải (`mirror`),
        /// hình kín bắt đầu từ điểm thứ `start`, hết `seconds` giây.
        /// </summary>
        internal static List<SwipePoint> Stroke(Shape shape, float size = 300f, float tilt = 0f, float noise = 0f, bool reverse = false,
                                               bool mirror = false, int start = 0, double seconds = 0.6, ulong seed = 1)
        {
            List<GPoint> t = ShapeBook.Template(shape);
            var dense = new List<GPoint>();
            for (int i = 1; i < t.Count; i++)   // chia nhỏ mỗi đoạn thành bước ~1/60 khung
            {
                GPoint a = t[i - 1], b = t[i];
                float len = (float)Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));
                int n = Math.Max(1, (int)(len * 60f));
                for (int k = i == 1 ? 0 : 1; k <= n; k++)
                    dense.Add(new GPoint(a.X + (b.X - a.X) * k / n, a.Y + (b.Y - a.Y) * k / n));
            }
            if (start > 0 && GestureMatcher.Closed(shape))
            {
                dense.RemoveAt(dense.Count - 1);
                int s = start % dense.Count;
                var rot = new List<GPoint>(dense.GetRange(s, dense.Count - s));
                rot.AddRange(dense.GetRange(0, s));
                rot.Add(rot[0]);
                dense = rot;
            }
            if (reverse) dense.Reverse();
            var rng = new SeededRandom(seed, 5UL);
            double rad = tilt * Math.PI / 180.0, cos = Math.Cos(rad), sin = Math.Sin(rad);
            var pts = new List<SwipePoint>();
            for (int i = 0; i < dense.Count; i++)
            {
                double x = (dense[i].X - 0.5) * size, y = (dense[i].Y - 0.5) * size;
                if (mirror) x = -x;
                double rx = x * cos - y * sin, ry = x * sin + y * cos;
                float nx = noise * (float)(rng.NextDouble() * 2.0 - 1.0), ny = noise * (float)(rng.NextDouble() * 2.0 - 1.0);
                pts.Add(new SwipePoint(540f + (float)rx + nx, 960f + (float)ry + ny, seconds * i / Math.Max(1, dense.Count - 1)));
            }
            return pts;
        }

        private static List<SwipePoint> Line(float dx, float dy, double seconds = 0.15, float bend = 0f)
        {
            var pts = new List<SwipePoint>();
            for (int i = 0; i <= 20; i++)
            {
                float u = i / 20f, arc = bend * (float)Math.Sin(Math.PI * u);   // ngón cái quét hơi cong
                pts.Add(new SwipePoint(300f + dx * u - dy / 300f * arc, 300f + dy * u + dx / 300f * arc, seconds * u));
            }
            return pts;
        }

        private static List<SwipePoint> Still(double seconds, float wobble = 6f)
        {
            var pts = new List<SwipePoint>();
            for (int i = 0; i <= 10; i++) pts.Add(new SwipePoint(400f + wobble * (float)Math.Sin(i), 500f + wobble * (float)Math.Cos(i * 1.7), seconds * i / 10.0));
            return pts;
        }

        [Test]
        public void Tap_And_Hold_ChargeMakesHeavier()
        {
            Assert.AreEqual(SwipeKind.Tap, _rec.Recognize(Still(0.12), BattleElement.Fire).Kind);
            SwipeResult mid = _rec.Recognize(Still(0.55), BattleElement.Fire);
            Assert.AreEqual(SwipeKind.Hold, mid.Kind);
            Assert.That(mid.Quality, Is.InRange(0.9f, 1.2f));
            SwipeResult full = _rec.Recognize(Still(1.3), BattleElement.Fire);
            Assert.AreEqual(SwipeKind.Hold, full.Kind);
            Assert.GreaterOrEqual(full.Quality, new BattleConfig().CrushQuality, "giữ đủ lâu = gồng đủ lực (Bổ núi)");
            Assert.Greater(full.Quality, mid.Quality);
        }

        [Test]
        public void StraightSwipes_JumpDownDodge_EvenWithThumbCurve()
        {
            Assert.AreEqual(SwipeKind.Jump, _rec.Recognize(Line(10, 320), BattleElement.Water).Kind);
            Assert.AreEqual(SwipeKind.Down, _rec.Recognize(Line(-12, -300), BattleElement.Water).Kind);
            SwipeResult right = _rec.Recognize(Line(320, 15), BattleElement.Water);
            Assert.AreEqual(SwipeKind.Dodge, right.Kind);
            Assert.AreEqual(1, right.Direction);
            Assert.AreEqual(-1, _rec.Recognize(Line(-300, -20), BattleElement.Water).Direction);
            Assert.AreEqual(SwipeKind.Dodge, _rec.Recognize(Line(320, 0, 0.2, 40f), BattleElement.Shadow).Kind, "cong nhẹ theo ngón cái");
            Assert.AreEqual(SwipeKind.Jump, _rec.Recognize(Line(0, 300, 0.2, -40f), BattleElement.None).Kind);
        }

        [Test]
        public void EveryElement_EveryShape_IsItsSlot_EvenSloppy()
        {
            var misses = new List<string>();
            foreach (BattleElement e in ElementSkills.Elements)
                for (int slot = 0; slot < 4; slot++)
                {
                    Shape shape = SkillGestures.Of(e, slot);
                    var variants = new List<List<SwipePoint>>
                    {
                        Stroke(shape),
                        Stroke(shape, 200f, 10f, 6f, seed: 3),
                        Stroke(shape, 420f, -10f, 8f, seed: 4),
                        Stroke(shape, 300f, 5f, 5f, reverse: true, seed: 5),
                    };
                    if (GestureMatcher.Closed(shape))
                    {
                        variants.Add(Stroke(shape, 300f, 0f, 5f, start: 17, seed: 6));
                        variants.Add(Stroke(shape, 300f, -6f, 5f, reverse: true, start: 40, seed: 7));
                    }
                    if (shape == Shape.Spiral || shape == Shape.Infinity)
                        variants.Add(Stroke(shape, 300f, 0f, 5f, mirror: true, seed: 8));   // xoay ngược chiều kim đồng hồ
                    for (int v = 0; v < variants.Count; v++)
                    {
                        SwipeResult r = _rec.Recognize(variants[v], e);
                        if (r.Kind != SwipeKind.Skill || r.Direction != slot)
                            misses.Add(e + " ô " + slot + " (" + ShapeBook.Name(shape) + ") cách " + v + " => " + r.Kind + " " + r.Direction + " " + r.Reason);
                    }
                }
            Assert.IsEmpty(misses, string.Join("\n", misses));
        }

        [Test]
        public void NoElement_StillDrawsVAndZ()
        {
            Assert.AreEqual(SwipeKind.V, _rec.Recognize(Stroke(Shape.V, 260f, 6f, 5f), BattleElement.None).Kind);
            Assert.AreEqual(SwipeKind.Z, _rec.Recognize(Stroke(Shape.Z, 260f, -6f, 5f), BattleElement.None).Kind);
        }

        [Test]
        public void Scribble_IsWrong_SlowStrokeIsTooSlow()
        {
            var rng = new SeededRandom(11, 2UL);
            var pts = new List<SwipePoint>();
            float x = 500f, y = 900f;
            for (int i = 0; i < 40; i++)   // nguệch ngoạc qua lại
            {
                x += (float)(rng.NextDouble() * 160.0 - 80.0);
                y += (float)(rng.NextDouble() * 160.0 - 80.0);
                pts.Add(new SwipePoint(x, y, i * 0.015));
            }
            SwipeResult r = _rec.Recognize(pts, BattleElement.Light);
            Assert.AreEqual(SwipeKind.None, r.Kind, "nguệch ngoạc: không đoán bừa thành chiêu");
            Assert.AreEqual(SwipeFail.Unclear, r.Fail);
            SwipeResult slow = _rec.Recognize(Stroke(Shape.Check, seconds: 3.0), BattleElement.Light);
            Assert.AreEqual(SwipeFail.TooSlow, slow.Fail);
            Assert.AreEqual(SwipeFail.TooShort, _rec.Recognize(new List<SwipePoint>(), BattleElement.Light).Fail);
        }

        [Test]
        public void OtherElementsShapes_AreNotGuessed()
        {
            // vẽ ngôi sao (Tuyệt chiêu của Lửa / Ánh Sáng) khi bé hệ Nước: hệ Nước không có ngôi sao => không ra chiêu của hệ khác
            SwipeResult r = _rec.Recognize(Stroke(Shape.Star), BattleElement.Water);
            Assert.IsFalse(r.Kind == SwipeKind.Skill && SkillGestures.Of(BattleElement.Water, r.Direction) == Shape.Star);
        }
    }
}
