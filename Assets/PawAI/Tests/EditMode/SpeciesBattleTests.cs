using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Online;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Trận đấu theo loài (Phase 19): bộ chiêu đọc loài từ DNA, hệ số chỉ số loài nhân TRONG trận (máy chủ + 2 máy như nhau),
    /// đòn nhiều nhát (3 đầu mổ 3 nhát), tên đòn theo loài, độc / chảy máu (không đỡ được), choáng, mai rùa chặn + dội đòn,
    /// chim bay vút né, thỏ nhảy lâu hơn, đấu lại ra y hệt.
    /// </summary>
    public class SpeciesBattleTests
    {
        /// <summary>Nhiều máu, ATK 10, DEF 0, không chí mạng, SPD bằng nhau.</summary>
        private static readonly FighterStats Tough = new FighterStats(100000, 10, 0, 10, 0);

        private static SwipeResult K(SwipeKind k, float q = 1f, int dir = 0) => new SwipeResult { Kind = k, Quality = q, Direction = dir };

        private static BattleKit Kit(Species s, int variant = 0, int stage = 3, BattleElement e = BattleElement.None) =>
            new BattleKit(e, stage, (int)s, variant);

        private static BattleSimulation Sim(BattleKit? a, BattleKit? b, ulong seed = 3, FighterStats? sa = null, FighterStats? sb = null) =>
            new BattleSimulation(sa ?? Tough, sb ?? Tough, null, seed, null, null, 0, a, b);

        private static List<BattleEvent> Run(BattleSimulation sim, float seconds, List<BattleEvent> ev = null)
        {
            ev = ev ?? new List<BattleEvent>();
            int n = (int)Math.Round(seconds / sim.Config.TickSeconds);
            for (int i = 0; i < n && !sim.IsOver; i++) sim.Tick(ev);
            return ev;
        }

        /// <summary>Chạy tới khi điều kiện đúng (tối đa maxSeconds). Trả true nếu đạt.</summary>
        private static bool RunUntil(BattleSimulation sim, Func<bool> done, List<BattleEvent> ev, float maxSeconds = 3f)
        {
            int n = (int)Math.Round(maxSeconds / sim.Config.TickSeconds);
            for (int i = 0; i < n && !sim.IsOver; i++)
            {
                if (done()) return true;
                sim.Tick(ev);
            }
            return done();
        }

        [Test]
        public void Kit_ReadsSpeciesAndVariant_FromDnaCode()
        {
            PetDna dna = DnaGenerator.Random(new SeededRandom(5), 1, Species.Eagle, 5);
            BattleKit k = BattleKit.For(3, (int)AdultForm.Shadow, DnaCodec.Encode(dna));
            Assert.AreEqual((int)Species.Eagle, k.Species);
            Assert.AreEqual(5, k.Variant);
            Assert.IsTrue(k.HasSpecies);
            Assert.AreEqual(BattleElement.Shadow, k.Element);
            Assert.AreEqual(-1, BattleKit.For(3, 1, "PF-HONG").Species, "mã hỏng: không theo loài");
            Assert.AreEqual(-1, BattleKit.For(3, 1, null).Species);
            Assert.AreEqual(-1, BattleKit.For(3, 1).Species, "luật cũ");
            Assert.AreNotEqual(k, k.WithSpecies((int)Species.Cat, 0), "khác loài = khác bộ chiêu");
            Assert.AreEqual(k, BattleKit.For(3, (int)AdultForm.Shadow, DnaCodec.Encode(dna)));
            Assert.AreEqual(-1, new BattleKit(BattleElement.Fire, 2, 99, 1).Species, "loài lạ = không theo loài");
        }

        [Test]
        public void SpeciesStats_AreMultiplied_InsideTheBattle()
        {
            var raw = new FighterStats(100, 10, 10, 10, 5);
            BattleSimulation sim = Sim(Kit(Species.Bear), Kit(Species.Sparrow), 1, raw, raw);
            float hpScale = new BattleConfig().HpScale;
            StatMul bear = SpeciesCatalog.Get(Species.Bear).Stats, sparrow = SpeciesCatalog.Get(Species.Sparrow).Stats;
            Assert.AreEqual(100f * bear.Hp * hpScale, sim.Fighters[0].Stats.Hp, 1e-3f, "gấu nhiều máu");
            Assert.AreEqual(10f * bear.Def, sim.Fighters[0].Stats.Def, 1e-4f);
            Assert.AreEqual(10f * sparrow.Spd, sim.Fighters[1].Stats.Spd, 1e-4f, "chim sẻ nhanh");
            Assert.Greater(sim.Fighters[0].Cooldown, 0f, "gấu chậm hơn phải chờ ra đòn đầu (so SPD đã nhân hệ số loài)");
            BattleSimulation classic = Sim(null, null, 1, raw, raw);
            Assert.AreEqual(100f * hpScale, classic.Fighters[0].Stats.Hp, 1e-3f, "không theo loài: như cũ");
        }

        [Test]
        public void MoveNames_FollowTheSpecies()
        {
            BattleSimulation sim = Sim(Kit(Species.Tiger), Kit(Species.Snake));
            SpeciesDef tiger = SpeciesCatalog.Get(Species.Tiger), snake = SpeciesCatalog.Get(Species.Snake);
            Assert.AreEqual(tiger.QuickName, sim.SpecOf(0, MoveKind.Quick).Name);
            Assert.AreEqual(tiger.HeavyName, sim.SpecOf(0, MoveKind.Heavy).Name);
            Assert.AreEqual(snake.HeavyName, sim.SpecOf(1, MoveKind.Heavy).Name);
            Assert.AreEqual(snake.DiveName, sim.SpecOf(1, MoveKind.Dive).Name);
            Assert.AreEqual("Cắn", Sim(null, null).SpecOf(0, MoveKind.Quick).Name, "luật cũ giữ tên cũ");
        }

        [Test]
        public void ThreeHeadedEagle_QuickPeck_HitsThreeTimes()
        {
            BattleSimulation sim = Sim(Kit(Species.Eagle, 5), null);
            CombatTraits t = SpeciesCatalog.CombatOf(Species.Eagle, 5);
            Assert.AreEqual(3, t.QuickHits);
            var ev = new List<BattleEvent>();
            Assert.IsTrue(sim.Submit(0, K(SwipeKind.Tap), ev));
            Run(sim, 1f, ev);
            List<BattleEvent> hits = ev.FindAll(e => e.Kind == BattleEventKind.Hit && e.Side == 0);
            Assert.AreEqual(3, hits.Count, "3 đầu = 3 nhát");
            Assert.AreEqual(0, hits[0].Index);
            Assert.AreEqual(2, hits[2].Index);
            float total = 0f;
            foreach (BattleEvent e in hits) total += e.Damage;
            float atk = 10f * SpeciesCatalog.Get(Species.Eagle).Stats.Atk;
            Assert.AreEqual(atk * new BattleConfig().MoveMultiplier[0] * t.QuickTotal, total, 0.05f, "tổng sức 3 nhát = sức đòn nhanh × hệ số loài");
        }

        [Test]
        public void SnakeBite_Poisons_AndPoisonCannotBeBlocked()
        {
            int poisoned = 0;
            for (ulong seed = 1; seed <= 30; seed++)
            {
                BattleSimulation sim = Sim(Kit(Species.Snake), null, seed);
                var ev = new List<BattleEvent>();
                sim.Submit(0, K(SwipeKind.Tap), ev);
                Run(sim, 0.8f, ev);
                if (!ev.Exists(e => e.Kind == BattleEventKind.Afflicted && e.Side == 1 && e.Index == (int)DotKind.Poison)) continue;
                poisoned++;
                float before = sim.Fighters[1].Hp;
                sim.Submit(1, K(SwipeKind.Down), ev);   // đỡ cũng không chặn được độc
                Run(sim, 1f, ev);
                Assert.Less(sim.Fighters[1].Hp, before, "độc vẫn ngấm khi đang đỡ");
                Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Dot && e.Side == 1 && e.Damage > 0f && e.Index == (int)DotKind.Poison));
            }
            float chance = SpeciesCatalog.Get(Species.Snake).Combat.QuickDotChance;
            Assert.That(poisoned, Is.InRange((int)(30 * chance * 0.4f), (int)(30 * chance * 1.8f) + 1), "tỉ lệ ngấm độc gần đúng số của loài");
        }

        [Test]
        public void BearSlam_CanStun()
        {
            int stunned = 0;
            for (ulong seed = 1; seed <= 60; seed++)
            {
                BattleSimulation sim = Sim(Kit(Species.Bear), null, seed);
                var ev = new List<BattleEvent>();
                sim.Submit(0, K(SwipeKind.Hold), ev);
                Run(sim, 1f, ev);
                if (ev.Exists(e => e.Kind == BattleEventKind.Stunned && e.Side == 1)) stunned++;
            }
            Assert.That(stunned, Is.InRange(2, 25), "gấu đập: thỉnh thoảng làm choáng (~15%)");
        }

        [Test]
        public void TurtleShell_BlocksMore_AndReflects()
        {
            float Blocked(Species defender, out bool reflected)
            {
                BattleSimulation sim = Sim(null, Kit(defender));
                var ev = new List<BattleEvent>();
                sim.Submit(0, K(SwipeKind.Hold), ev);
                Assert.IsTrue(RunUntil(sim, () => sim.Fighters[0].WindingUp && sim.Fighters[0].WindupLeft < 0.25f, ev), "đòn mạnh phải bắt đầu vung");
                sim.Submit(1, K(SwipeKind.Down), ev);   // đỡ (không phải đỡ đúng lúc: còn > 0,2 giây mới tới)
                Run(sim, 0.6f, ev);
                reflected = ev.Exists(e => e.Kind == BattleEventKind.Reflected && e.Side == 1 && e.Damage > 0f);
                BattleEvent b = ev.Find(e => e.Kind == BattleEventKind.Blocked);
                Assert.AreEqual(BattleEventKind.Blocked, b.Kind, defender + " phải đỡ được");
                return b.Damage;
            }
            float cat = Blocked(Species.Cat, out bool catReflect), turtle = Blocked(Species.Turtle, out bool turtleReflect);
            Assert.Less(turtle, cat * 0.8f, "mai rùa chặn tốt hơn hẳn");
            Assert.IsTrue(turtleReflect, "mai gai dội lại 1 phần đòn");
            Assert.IsFalse(catReflect);
        }

        [Test]
        public void Sparrow_SometimesFliesAwayFromQuickHits()
        {
            int flew = 0;
            for (ulong seed = 1; seed <= 80; seed++)
            {
                BattleSimulation sim = Sim(null, Kit(Species.Sparrow), seed);
                var ev = new List<BattleEvent>();
                sim.Submit(0, K(SwipeKind.Tap), ev);
                Run(sim, 0.8f, ev);
                if (ev.Exists(e => e.Kind == BattleEventKind.Missed && e.Side == 0 && e.Index == 2)) flew++;
            }
            Assert.That(flew, Is.InRange(2, 30), "chim sẻ bay vút né ~12% đòn nhanh");
        }

        [Test]
        public void Rabbit_StaysInTheAirLonger_Turtle_DodgesSlower()
        {
            BattleSimulation sim = Sim(Kit(Species.Rabbit), Kit(Species.Turtle));
            sim.Submit(0, K(SwipeKind.Jump));
            sim.Submit(1, K(SwipeKind.Dodge, 1f, 1));
            var cfg = new BattleConfig();
            Assert.AreEqual(cfg.JumpSeconds * SpeciesCatalog.Get(Species.Rabbit).Combat.AirTime, sim.Fighters[0].AirLeft, 1e-4f);
            Assert.Greater(sim.Fighters[1].DodgeCooldown, cfg.DodgeCooldownSeconds, "rùa né lại chậm");
        }

        [Test]
        public void SameSeed_SameBattle_WithSpecies()
        {
            List<BattleEvent> Play()
            {
                BattleSimulation sim = Sim(Kit(Species.Snake, 4, 3, BattleElement.Shadow), Kit(Species.Tiger, 1, 3, BattleElement.Fire), 77,
                                           new FighterStats(320, 32, 32, 32, 5), new FighterStats(320, 32, 32, 32, 5));
                var a = new BattleBot(0, BotLevel.Normal, 5);
                var b = new BattleBot(1, BotLevel.Hard, 9);
                var ev = new List<BattleEvent>();
                while (!sim.IsOver)
                {
                    SwipeResult? x = a.Think(sim);
                    if (x.HasValue) sim.Submit(0, x.Value, ev);
                    SwipeResult? y = b.Think(sim);
                    if (y.HasValue) sim.Submit(1, y.Value, ev);
                    sim.Tick(ev);
                }
                return ev;
            }
            List<BattleEvent> p = Play(), q = Play();
            Assert.AreEqual(p.Count, q.Count);
            for (int i = 0; i < p.Count; i++)
            {
                Assert.AreEqual(p[i].Kind, q[i].Kind);
                Assert.AreEqual(p[i].Damage, q[i].Damage);
            }
            Assert.IsTrue(p.Exists(e => e.Kind == BattleEventKind.Dot), "rắn độc tím: trận phải có độc ngấm");
        }

        [Test]
        public void NetFeed_And_Bots_UseTheSpeciesInTheDna()
        {
            PetDna mine = DnaGenerator.Random(new SeededRandom(8), 1, Species.Turtle, 0);
            var found = new FoundMsg
            {
                MatchId = "m1", Side = 0, Seed = 5,
                Players = new[]
                {
                    new NetPlayer { PlayerId = "a", DnaCode = DnaCodec.Encode(mine), Stage = 3, Form = 4, Stats = NetStats.From(new FighterStats(300, 30, 30, 30, 5)) },
                    new NetPlayer { PlayerId = "b", DnaCode = null, Stage = 3, Form = 1, Stats = NetStats.From(new FighterStats(300, 30, 30, 30, 5)) },
                },
            };
            var feed = new NetMatchFeed(found);
            Assert.AreEqual((int)Species.Turtle, feed.KitOf(0).Species);
            Assert.AreEqual(-1, feed.KitOf(1).Species, "không gửi DNA: luật cũ");
            GameConfig cfg = GameConfig.CreateDefault();
            for (int id = 0; id < 40; id++)
            {
                OpponentInfo o = BotPlayers.Create(id, 1000, 300f, EvolutionStage.Adult, cfg);
                BattleKit kit = BattleKit.For((int)o.Stage, (int)o.Form, o.DnaCode);   // như SceneFlow / máy chủ dựng trận 1vs1
                Assert.AreEqual(o.Dna.Species, kit.Species, "người chơi ảo đánh theo loài trong DNA");
                Assert.AreEqual((int)o.Form, (int)kit.Element, "người chơi ảo đánh theo hệ của dạng (không theo DNA)");
            }
        }

        [Test]
        public void Ghosts_AnyElement_AnySpecies_NotTiedToStyle()
        {
            GameConfig cfg = GameConfig.CreateDefault();
            var forms = new Dictionary<AdultForm, int>();
            var species = new HashSet<int>();
            var formsByStyle = new Dictionary<BotStyle, HashSet<AdultForm>>();
            for (int id = 0; id < BotPlayers.IdentityCount; id++)
            {
                OpponentInfo o = BotPlayers.Create(id, 1000, 300f, EvolutionStage.Teen, cfg);
                forms[o.Form] = forms.TryGetValue(o.Form, out int n) ? n + 1 : 1;
                species.Add(o.Dna.Species);
                if (!formsByStyle.TryGetValue(o.Style, out HashSet<AdultForm> set)) formsByStyle[o.Style] = set = new HashSet<AdultForm>();
                set.Add(o.Form);
            }
            foreach (AdultForm f in EvolutionRules.Forms)
            {
                forms.TryGetValue(f, out int n);
                Assert.That(n, Is.InRange(BotPlayers.IdentityCount * 12 / 100, BotPlayers.IdentityCount * 28 / 100), "hệ " + f + " ra đều (~20%)");
            }
            Assert.IsFalse(forms.ContainsKey(AdultForm.None), "từ Child người chơi ảo đã có hệ");
            if (Features.AllSpecies) Assert.Greater(species.Count, 3, "nhiều loài khác nhau");
            else Assert.AreEqual(1, species.Count, "bản chỉ có Mèo: người chơi ảo đều là Mèo (DuelTowerAuditTests soát cả hai)");
            foreach (KeyValuePair<BotStyle, HashSet<AdultForm>> kv in formsByStyle)
                Assert.AreEqual(EvolutionRules.Forms.Length, kv.Value.Count, "lối đánh " + kv.Key + " gặp đủ 5 hệ");
            Assert.AreEqual(AdultForm.None, BotPlayers.Create(3, 1000, 100f, EvolutionStage.Baby, cfg).Form, "Baby chưa có hệ (như bé thật)");
        }
    }
}
