using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;

namespace PawAI.Tests
{
    /// <summary>Chiêu theo hệ (Phase 11): mở theo tiến hóa, tác dụng từng hệ, nhiều đòn, máy chủ / máy khớp từng bit, cân bằng các hệ.</summary>
    public class ElementSkillTests
    {
        private static readonly FighterStats Mid = new FighterStats(400f, 30f, 20f, 20f, 0f);

        private static SwipeResult S(SwipeKind k) => new SwipeResult { Kind = k, Quality = 1f };

        /// <summary>Vẽ hình của ô chiêu `slot` (0..2 = chiêu hệ mở lúc Child / Teen / Adult, 3 = Tuyệt chiêu) — Phase 16.</summary>
        private static SwipeResult Draw(int slot) => new SwipeResult { Kind = SwipeKind.Skill, Quality = 1f, Direction = slot };

        /// <summary>Trận chiêu hệ `a` (bên 0, giai đoạn `stage`) đấu hình nộm không hệ (bên 1). Huấn luyện: Z không cần Nộ.</summary>
        private static BattleSimulation Sim(BattleElement a, int stage, BattleElement b = BattleElement.None, int stageB = 4, bool rage = false)
        {
            var cfg = new BattleConfig { UltimateNeedsRage = rage };
            return new BattleSimulation(Mid, Mid, cfg, 7, null, null, 0, new BattleKit(a, stage), new BattleKit(b, stageB));
        }

        private static List<BattleEvent> Run(BattleSimulation sim, float seconds)
        {
            var ev = new List<BattleEvent>();
            for (float t = 0; t < seconds && !sim.IsOver; t += sim.Config.TickSeconds) sim.Tick(ev);
            return ev;
        }

        [Test]
        public void Kit_UnlocksByStage()
        {
            var baby = BattleKit.For(0, 1);
            Assert.IsFalse(baby.HasSpecial);
            Assert.IsFalse(baby.HasUltimate);
            Assert.IsFalse(baby.ElementGuard);
            // Dat 16/12: thú chưa tiến hóa vào hệ (Child / Teen) chưa có hệ, dù dạng gửi lên là dạng đang nghiêng (cả máy chủ dựng 1vs1)
            Assert.AreEqual(BattleElement.None, BattleKit.For(1, 1).Element, "Child: chưa có hệ");
            Assert.AreEqual(1, BattleKit.For(1, 1).SpecialLevel, "Child: Chiêu riêng");
            Assert.AreEqual(BattleElement.None, BattleKit.For(2, 4).Element, "Teen: chưa có hệ");
            Assert.IsFalse(BattleKit.For(2, 4).ElementGuard, "Teen: chưa có thế thủ hệ");
            Assert.AreEqual(BattleElement.Steel, BattleKit.For(3, 4).Element, "Adult: hệ đã chốt");
            Assert.IsTrue(BattleKit.For(3, 4).ElementGuard && BattleKit.For(3, 4).HasSpecial3, "Adult: mở hết chiêu hệ + thế thủ hệ");
            Assert.AreEqual("Chiêu riêng", FormSkills.SpecialLabel(BattleKit.For(1, 1)));
            // bộ chiêu dựng thẳng (Tháp, boss) vẫn mở dần theo giai đoạn
            Assert.AreEqual(1, new BattleKit(BattleElement.Fire, 1).SpecialLevel, "Child có hệ: chiêu hệ cấp 1");
            Assert.IsTrue(new BattleKit(BattleElement.Steel, 2).ElementGuard, "Teen có hệ: thế thủ hệ");
            Assert.AreEqual(2, BattleKit.For(3, 1).SpecialLevel, "Adult: chiêu riêng");
            Assert.AreEqual(1, BattleKit.For(3, 1).UltimateLevel);
            Assert.AreEqual(2, BattleKit.For(4, 1).UltimateLevel, "Ultimate: Tuyệt chiêu cấp 2");
            Assert.AreEqual(BattleElement.None, BattleKit.For(3, 0).Element);
            Assert.AreEqual("Cầu lửa", FormSkills.SpecialLabel(new BattleKit(BattleElement.Fire, 1)));
            Assert.AreEqual("Cầu lửa", FormSkills.SpecialLabel(BattleKit.For(3, 1)), "chiêu hệ 1 giữ nguyên khi lớn (Phase 16)");
            Assert.IsNull(FormSkills.SlotSpec(new BattleKit(BattleElement.Fire, 1), 1), "Child có hệ: chưa có chiêu hệ 2");
            Assert.AreEqual("Lốc lửa", FormSkills.SlotSpec(new BattleKit(BattleElement.Fire, 2), 1).Name, "Teen có hệ: chiêu hệ 2 (lốc xoáy)");
            Assert.IsNull(FormSkills.SlotSpec(new BattleKit(BattleElement.Fire, 2), 2));
            Assert.AreEqual("Phun lửa", FormSkills.SlotSpec(BattleKit.For(3, 1), 2).Name, "Adult: chiêu hệ 3");
            Assert.IsNull(FormSkills.SlotSpec(BattleKit.For(3, 0), 0), "không hệ: không có ô chiêu hệ");
            Assert.AreEqual("Giáp thép", ElementSkills.Guard(BattleElement.Steel, true).Name);
            StringAssert.Contains("Child", FormSkills.SpecialLabel(BattleKit.For(0, 1)));
            foreach (BattleElement e in ElementSkills.Elements)
                for (int lv = 1; lv <= 2; lv++)
                {
                    Assert.IsNotEmpty(ElementSkills.Special(e, lv).Name);
                    Assert.IsNotEmpty(ElementSkills.Describe(ElementSkills.Special(e, lv)));
                    Assert.IsNotEmpty(ElementSkills.Ultimate(e, lv).Name);
                }
        }

        [Test]
        public void UnlockText_AnnouncesWhatEachEvolutionOpens()
        {
            Assert.IsNull(FormSkills.UnlockText(new BattleKit(BattleElement.Fire, 0)), "Baby: chưa mở gì");
            StringAssert.Contains("Cầu lửa", FormSkills.UnlockText(new BattleKit(BattleElement.Fire, 1)));
            StringAssert.Contains("vẽ dấu mũ", FormSkills.UnlockText(new BattleKit(BattleElement.Fire, 1)), "báo luôn hình cần vẽ");
            StringAssert.Contains("Lốc lửa", FormSkills.UnlockText(new BattleKit(BattleElement.Fire, 2)));
            StringAssert.Contains("xoắn ốc", FormSkills.UnlockText(new BattleKit(BattleElement.Fire, 2)));
            StringAssert.Contains("Giáp thép", FormSkills.UnlockText(new BattleKit(BattleElement.Steel, 2)));
            string adult = FormSkills.UnlockText(new BattleKit(BattleElement.Shadow, 3));
            StringAssert.Contains("Phân thân", adult);
            StringAssert.Contains("Hố đen", adult);
            StringAssert.Contains("Mưa thiên thạch", FormSkills.UnlockText(new BattleKit(BattleElement.Fire, 4)));
            Assert.IsNull(FormSkills.UnlockText(new BattleKit(BattleElement.None, 1)), "chưa có hệ: không báo chiêu hệ");
            foreach (BattleElement e in ElementSkills.Elements)
                for (int stage = 1; stage <= 4; stage++)
                    Assert.IsNotEmpty(FormSkills.UnlockText(new BattleKit(e, stage)), e + " giai đoạn " + stage);
        }

        [Test]
        public void LockedMove_IsRefused_WithoutPenalty()
        {
            BattleSimulation sim = Sim(BattleElement.Fire, 0);
            var ev = new List<BattleEvent>();
            Assert.IsFalse(sim.Submit(0, S(SwipeKind.V), ev));
            Assert.IsFalse(sim.Submit(0, S(SwipeKind.Z), ev));
            Assert.AreEqual(2, ev.FindAll(e => e.Kind == BattleEventKind.Locked).Count);
            Assert.AreEqual(0f, sim.Fighters[0].Open, "không bị hở như vuốt sai");
            Assert.IsTrue(sim.Submit(0, S(SwipeKind.Horizontal)), "cắn vẫn được");
        }

        [Test]
        public void Fire_Fireball_BurnsOverTime_AndBurnCanKnockOut()
        {
            BattleSimulation sim = Sim(BattleElement.Fire, 1);
            Assert.IsTrue(sim.Submit(0, S(SwipeKind.V)));
            List<BattleEvent> ev = Run(sim, 0.6f);
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Hit && e.Move == MoveKind.Special));
            float afterHit = sim.Fighters[1].Hp;
            ev = Run(sim, 2f);
            Assert.Less(sim.Fighters[1].Hp, afterHit, "đang cháy: mất máu dần");
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Burn && e.Side == 1 && e.Damage > 0f));
            sim.Fighters[1].Hp = 0.5f;
            sim.Fighters[1].BurnLeft = 1f;
            Run(sim, 1f);
            Assert.AreEqual(BattleOutcome.Win0, sim.Outcome, "cháy hết máu: bên đốt thắng");
        }

        [Test]
        public void Water_Bubble_SlowsTheOpponent()
        {
            BattleSimulation sim = Sim(BattleElement.Water, 1);
            sim.Submit(0, S(SwipeKind.V));
            List<BattleEvent> ev = Run(sim, 0.6f);
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Slowed && e.Side == 1));
            Assert.Greater(sim.Fighters[1].SlowLeft, 0f);
            Assert.IsTrue(sim.Submit(1, S(SwipeKind.Up)));
            Assert.AreEqual(new BattleConfig().WindupSeconds[1] * BattleSimulation.SlowFactor, sim.Fighters[1].WindupLeft, 1e-4f,
                            "bị chậm: lấy đà lâu hơn");
        }

        [Test]
        public void Light_Ray_CannotBeParried_Pillar_Stuns()
        {
            BattleSimulation sim = Sim(BattleElement.Light, 1);
            sim.Submit(0, S(SwipeKind.V));
            Run(sim, 0.25f);
            sim.Submit(1, S(SwipeKind.Down));   // đỡ sát lúc (trong khung phản đòn)
            List<BattleEvent> ev = Run(sim, 0.3f);
            Assert.IsFalse(ev.Exists(e => e.Kind == BattleEventKind.Countered), "tia sáng: không phản đòn được");
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Blocked));

            BattleSimulation adult = Sim(BattleElement.Light, 3);
            Assert.AreEqual("Cột sáng", adult.SpecOf(0, MoveKind.Special3).Name);
            adult.Submit(0, Draw(2));
            ev = Run(adult, 0.7f);
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Stunned && e.Side == 1), "cột sáng: choáng");
            Assert.Greater(adult.Fighters[1].Open, 0f);
        }

        [Test]
        public void Steel_GuardGrowsArmorPlates_BlocksAlmostAll_ThenStaysArmored()
        {
            BattleSimulation steel = Sim(BattleElement.None, 4, BattleElement.Steel, 2);   // bên 1 là Thép Teen
            BattleSimulation plain = Sim(BattleElement.None, 4, BattleElement.Steel, 1);   // Thép Child: đỡ thường
            foreach (BattleSimulation s in new[] { steel, plain })
            {
                s.Submit(0, S(SwipeKind.Up));
                s.Submit(1, S(SwipeKind.Down));
            }
            List<BattleEvent> e1 = Run(steel, 0.5f), e2 = Run(plain, 0.5f);
            float full = Mid.Hp * steel.Config.HpScale;
            float lostSteel = full - steel.Fighters[1].Hp, lostPlain = full - plain.Fighters[1].Hp;
            Assert.IsTrue(e1.Exists(e => e.Kind == BattleEventKind.Blocked || e.Kind == BattleEventKind.Countered));
            Assert.LessOrEqual(lostSteel, lostPlain, "giáp thép: đỡ mất ít máu hơn đỡ thường");
            Assert.IsTrue(e1.Exists(e => e.Kind == BattleEventKind.Armored && e.Side == 1), "đỡ xong còn giáp trên thân");
            Assert.Less(steel.Fighters[1].ArmorFactor, 1f);
        }

        [Test]
        public void Shadow_ParryEvades_CounterCrits_AndPutsOutFire()
        {
            BattleSimulation sim = Sim(BattleElement.Fire, 1, BattleElement.Shadow, 2);
            sim.Fighters[1].BurnLeft = 3f;
            sim.Fighters[1].BurnDps = 5f;
            sim.Submit(0, S(SwipeKind.Up));   // húc: lấy đà 0,35 giây
            Run(sim, 0.2f);
            sim.Submit(1, S(SwipeKind.Down));   // ẩn mình sát lúc
            List<BattleEvent> ev = Run(sim, 0.3f);
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Evaded && e.Side == 1), "né hẳn");
            BattleEvent counter = ev.Find(e => e.Kind == BattleEventKind.Countered);
            Assert.IsTrue(counter.Crit, "đòn phản chắc chắn chí mạng");
            Assert.AreEqual(0f, sim.Fighters[1].BurnLeft, "dập lửa đang cháy");
        }

        [Test]
        public void FireBreath_HitsFiveTimes_ComboDoesNotSnowball_BusyUntilDone()
        {
            BattleSimulation sim = Sim(BattleElement.Fire, 3);
            Assert.AreEqual("Phun lửa", sim.SpecOf(0, MoveKind.Special3).Name);
            Assert.AreEqual("Cầu lửa", sim.SpecOf(0, MoveKind.Special).Name, "vuốt V đời cũ = chiêu hệ 1");
            sim.Submit(0, Draw(2));
            List<BattleEvent> ev = Run(sim, 0.45f);
            Assert.IsTrue(sim.Fighters[0].Channeling, "đang phun lửa");
            Assert.IsFalse(sim.Submit(0, S(SwipeKind.Horizontal)) && !sim.Fighters[0].HasBuffered, "đang phun: không ra đòn khác ngay");
            ev.AddRange(Run(sim, 1f));
            List<BattleEvent> hits = ev.FindAll(e => e.Kind == BattleEventKind.Hit && e.Move == MoveKind.Special3);
            Assert.AreEqual(5, hits.Count, "5 luồng lửa");
            for (int i = 0; i < hits.Count; i++) Assert.AreEqual(i, hits[i].Index);
            Assert.AreEqual(hits[0].Combo, hits[4].Combo, "các đòn sau không đẩy combo");
            Assert.IsFalse(sim.Fighters[0].Channeling);
        }

        [Test]
        public void Steel_Hammer_HasSuperArmor()
        {
            BattleSimulation sim = Sim(BattleElement.Steel, 3);
            sim.Fighters[1].Cooldown = 0f;
            Assert.AreEqual("Búa thép", sim.SpecOf(0, MoveKind.Special3).Name);
            sim.Submit(0, Draw(2));   // búa thép lấy đà 0,6 giây
            sim.Submit(1, S(SwipeKind.Up));   // bị húc giữa lúc lấy đà
            List<BattleEvent> ev = Run(sim, 0.8f);
            Assert.IsFalse(ev.Exists(e => e.Kind == BattleEventKind.Interrupted && e.Side == 0), "không bị cắt ngang");
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Hit && e.Side == 0 && e.Move == MoveKind.Special3));
        }

        [Test]
        public void Ultimates_Water_Heals_Shadow_DrainsRage_Steel_Armors()
        {
            BattleSimulation water = Sim(BattleElement.Water, 3);
            water.Fighters[0].Hp *= 0.5f;
            water.Submit(0, S(SwipeKind.Z));
            List<BattleEvent> ev = Run(water, 1f);
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Healed && e.Side == 0), "sóng thần: hồi máu");

            BattleSimulation shadow = Sim(BattleElement.Shadow, 3);
            shadow.Fighters[1].Rage = 80f;
            shadow.Fighters[0].Hp *= 0.5f;
            float before = shadow.Fighters[0].Hp;
            shadow.Submit(0, S(SwipeKind.Z));
            ev = Run(shadow, 1f);
            Assert.AreEqual(0f, shadow.Fighters[1].Rage, "hố đen: hút sạch Nộ");
            Assert.Greater(shadow.Fighters[0].Hp, before, "hút máu");
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.RageDrained));

            BattleSimulation steel = Sim(BattleElement.Steel, 4);
            steel.Submit(0, S(SwipeKind.Z));
            Run(steel, 1f);
            Assert.AreEqual(0.4f, steel.Fighters[0].ArmorFactor, 1e-4f, "thành trì thép: giáp 60%");
        }

        [Test]
        public void Mirrored_WithKits_ServerAndClientMatchBitExact()
        {
            var a = new FighterStats(300f, 30f, 25f, 22f, 20f);
            var b = new FighterStats(310f, 29f, 26f, 22f, 20f);
            var ka = new BattleKit(BattleElement.Fire, 3);
            var kb = new BattleKit(BattleElement.Shadow, 4);
            for (ulong seed = 1; seed <= 12; seed++)
            {
                var server = new BattleSimulation(a, b, null, seed, null, null, 0, ka, kb);
                var mirror = new BattleSimulation(b, a, null, seed, null, null, 1, kb, ka);
                var bot0 = new BattleBot(0, BotLevel.Hard, seed * 3);
                var bot1 = new BattleBot(1, BotLevel.Hard, seed * 5);
                for (int tick = 0; tick < 2700 && !server.IsOver; tick++)
                {
                    SwipeResult? x = bot0.Think(server);
                    SwipeResult? y = bot1.Think(server);
                    if (x.HasValue)
                    {
                        server.Submit(0, x.Value);
                        mirror.Submit(1, x.Value);
                    }
                    if (y.HasValue)
                    {
                        server.Submit(1, y.Value);
                        mirror.Submit(0, y.Value);
                    }
                    server.Tick();
                    mirror.Tick();
                }
                Assert.AreEqual(BitConverter.SingleToInt32Bits(server.Fighters[0].Hp), BitConverter.SingleToInt32Bits(mirror.Fighters[1].Hp), "seed " + seed);
                Assert.AreEqual(BitConverter.SingleToInt32Bits(server.Fighters[1].Hp), BitConverter.SingleToInt32Bits(mirror.Fighters[0].Hp), "seed " + seed);
            }
        }

        /// <summary>Điểm cộng của dạng Adult như StatsRules.Compute (+15% ATK / SPD / HP / DEF, Bóng Tối +5% chí mạng) — giống Tools/BattleBalance.</summary>
        private static FighterStats WithForm(FighterStats s, BattleElement e)
        {
            switch (e)
            {
                case BattleElement.Fire: s.Atk *= 1.15f; break;
                case BattleElement.Water: s.Spd *= 1.15f; break;
                case BattleElement.Light: s.Hp *= 1.15f; break;
                case BattleElement.Steel: s.Def *= 1.15f; break;
                case BattleElement.Shadow: s.Crit += 5f; break;
            }
            return s;
        }

        [Test]
        public void BothBurnOutSameTick_ServerAndMirrorAgreeOnWinner()
        {
            var server = new BattleSimulation(Mid, Mid, null, 3, null, null, 0, new BattleKit(BattleElement.Fire, 3), new BattleKit(BattleElement.Fire, 3));
            var mirror = new BattleSimulation(Mid, Mid, null, 3, null, null, 1, new BattleKit(BattleElement.Fire, 3), new BattleKit(BattleElement.Fire, 3));
            foreach (BattleSimulation s in new[] { server, mirror })
                for (int i = 0; i < 2; i++)
                {
                    s.Fighters[i].Hp = 0.1f;
                    s.Fighters[i].BurnLeft = 1f;
                    s.Fighters[i].BurnDps = 30f;
                    s.Fighters[i].BurnBy = 1 - i;
                }
            server.Tick();
            mirror.Tick();
            Assert.AreNotEqual(BattleOutcome.Ongoing, server.Outcome);
            Assert.AreEqual(server.Outcome == BattleOutcome.Win0 ? BattleOutcome.Win1 : BattleOutcome.Win0, mirror.Outcome,
                            "cùng 1 bé thắng ở cả 2 máy");
        }

        [Test]
        public void Elements_AreRoughlyBalanced_AtAdult()
        {
            var basis = new FighterStats(320, 32, 32, 32, 5);
            var report = new System.Text.StringBuilder();
            var rates = new List<double>();
            foreach (BattleElement row in ElementSkills.Elements)
            {
                double wins = 0;
                int games = 0;
                foreach (BattleElement col in ElementSkills.Elements)
                    for (ulong seed = 1; seed <= 40; seed++)
                    {
                        bool flip = seed % 2 == 0;   // nửa số trận đổi bên: bỏ lợi thế bên 0
                        BattleElement e0 = flip ? col : row, e1 = flip ? row : col;
                        var sim = new BattleSimulation(WithForm(basis, e0), WithForm(basis, e1), null, seed, null, null, 0,
                                                       new BattleKit(e0, 3), new BattleKit(e1, 3));
                        BattleBot.Simulate(sim, new BattleBot(0, BotLevel.Normal, seed * 3), new BattleBot(1, BotLevel.Normal, seed * 5));
                        BattleOutcome mine = flip ? BattleOutcome.Win1 : BattleOutcome.Win0;
                        wins += sim.Outcome == mine ? 1 : sim.Outcome == BattleOutcome.Draw ? 0.5 : 0;
                        games++;
                    }
                double pct = 100.0 * wins / games;
                rates.Add(pct);
                report.Append(row).Append(' ').Append(pct.ToString("0")).Append("%  ");
            }
            TestContext.WriteLine(report.ToString());
            foreach (double pct in rates) Assert.That(pct, Is.InRange(38.0, 62.0), "không hệ nào áp đảo: " + report);
        }
    }
}
