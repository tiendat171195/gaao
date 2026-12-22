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
    /// Soát 1vs1 + Leo tháp sau khi gộp (16/12): chạy trọn luồng như trên điện thoại không có máy chủ (mạng giả lập ghép người chơi ảo
    /// → trận → Elo), 100 tầng tháp bot đấu bot không lỗi / không kẹt; người chơi ảo là Mèo khi bản chỉ có Mèo.
    /// </summary>
    public class DuelTowerAuditTests
    {
        [TearDown]
        public void TearDown() => Features.Reset();

        [Test]
        public void Ghosts_AreCats_WhenOnlyCatsExist_SameIdentityOtherwise()
        {
            var cfg = GameConfig.CreateDefault();
            Features.AllSpecies = false;
            for (int i = 0; i < 80; i++)
            {
                OpponentInfo o = BotPlayers.Create(i, 1000, 500f, EvolutionStage.Teen, cfg);
                Assert.AreEqual((int)Species.Cat, DnaCodec.Decode(o.DnaCode).Species, "người chơi ảo " + i + " phải là Mèo");
                Assert.AreEqual((int)Species.Cat, o.Dna.Species);
                Assert.IsTrue(BattleKit.For((int)o.Stage, (int)o.Form, o.DnaCode).HasSpecies);
            }
            OpponentInfo cat = BotPlayers.Create(5, 1000, 500f, EvolutionStage.Teen, cfg);
            Features.AllSpecies = true;
            var kinds = new HashSet<int>();
            for (int i = 0; i < 80; i++) kinds.Add(BotPlayers.Create(i, 1000, 500f, EvolutionStage.Teen, cfg).Dna.Species);
            Assert.Greater(kinds.Count, 4, "đủ loài thì người chơi ảo nhiều loài như trước");
            OpponentInfo any = BotPlayers.Create(5, 1000, 500f, EvolutionStage.Teen, cfg);
            Assert.AreEqual(cat.Name, any.Name, "ép loài không đổi người");
            Assert.AreEqual(cat.PetName, any.PetName);
            Assert.AreEqual(cat.Style, any.Style);
            Assert.AreEqual(cat.Dna.FurHue, any.Dna.FurHue, "màu lông giữ nguyên");
        }

        /// <summary>Như GameBootstrap khi không có máy chủ: LocalNetworkManager ghép người chơi ảo → trận DuelSession xong → Elo đổi → về Online, tìm lại được.</summary>
        [Test]
        public void NoServer_SearchMatchFightRank_Loop()
        {
            var cfg = GameConfig.CreateDefault();
            var time = new ManualTimeProvider(new DateTime(2026, 12, 16, 8, 0, 0, DateTimeKind.Utc));
            var net = new LocalNetworkManager(time, new SeededRandom(42), cfg);
            PetStats ps = StatsRules.Compute(EvolutionStage.Teen, AdultForm.None, 1f, cfg.Stats);
            MatchInfo found = null;
            net.MatchFound += m => found = m;
            for (int round = 0; round < 6; round++)
            {
                found = null;
                net.Connect("local", null);
                Assert.AreEqual(NetworkState.Online, net.State, "vòng " + round);
                net.FindMatch(new MatchTicket { Name = "Bạn", Elo = 1000, Power = ps.Power, Stage = EvolutionStage.Teen, Stats = new FighterStats(ps.Hp, ps.Atk, ps.Def, ps.Spd, ps.Crit) });
                double t = 0;
                while (found == null && t < 120)
                {
                    time.Advance(TimeSpan.FromSeconds(1.0 / 30));
                    t += 1.0 / 30;
                    net.Update();
                }
                Assert.IsNotNull(found, "ghép được người chơi ảo trong 2 phút");
                Assert.AreEqual(NetworkState.InMatch, net.State);
                OpponentInfo o = found.Opponent;
                Assert.IsTrue(o.IsGhost);
                var sim = new DuelSimulation(HunterStats.From(ps), FeedSides.Hunter(o.Stats), new BattleKit(BattleElement.Fire, 2, (int)Species.Cat, 0),
                                             BattleKit.For((int)o.Stage, (int)o.Form, o.DnaCode), found.Seed);
                var session = new DuelSession(sim, new BotController(0.6f, 9, BotStyle.Balanced), BotPlayers.DuelBotFor(o, found.Seed * 7 + 3));
                var events = new List<DuelEvent>();
                float clock = 0f;
                while (!session.Finished && clock < 400f)
                {
                    session.Advance(round == 3 ? 0.5f : 1f / 30, events);   // vòng 3: máy giật
                    clock += 1f / 30;
                }
                Assert.IsTrue(session.Finished, "trận phải kết thúc");
                net.LeaveMatch();
                Assert.AreEqual(NetworkState.Online, net.State, "hết trận về Online để tìm tiếp");
            }
        }

        /// <summary>100 tầng × 5 hệ: dựng trận, bot đánh tới hết với nhịp khung hình thất thường (có lúc khựng 3 giây) — không lỗi, không NaN, không kẹt.</summary>
        [Test]
        public void Tower_AllFloors_RunToTheEnd()
        {
            var cfg = GameConfig.CreateDefault();
            BattleElement[] els = { BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Steel, BattleElement.Shadow };
            for (int floor = 1; floor <= TowerConfig.Floors; floor++)
            {
                TowerFloor f = TowerBook.Get(floor);
                BattleElement e = els[floor % els.Length];
                int stage = (int)f.Stage;
                var kit = new BattleKit(stage >= 3 ? e : BattleElement.None, stage, (int)Species.Cat, 0);   // bé người chơi chỉ có hệ từ Adult (G58)
                PetStats me = StatsRules.Compute(f.Stage, stage >= 3 ? (AdultForm)(int)e : AdultForm.None, 1f, cfg.Stats);
                ulong seed = (ulong)(floor * 977 + (int)e);
                TowerFight fight = TowerFights.Build(f, HunterStats.From(me), kit, TowerService.FoeStatsFor(f, cfg.Stats), seed);
                var session = new DuelSession(fight.Sim, new BotController(0.6f, seed + 1, BotStyle.Balanced), fight.Foe);
                var rnd = new SeededRandom(seed, 3UL);
                float t = 0f;
                while (!session.Finished && t < 400f)
                {
                    float dt = rnd.Next(400) == 0 ? 3f : 0.008f + (float)rnd.NextDouble() * 0.06f;
                    session.Advance(dt, null);
                    t += dt;
                    for (int s = 0; s < 2; s++)
                    {
                        Hunter h = fight.Sim.Fighters[s].Body;
                        Assert.IsFalse(float.IsNaN(h.Hp) || float.IsNaN(h.X) || float.IsNaN(h.Y), f.Code + " bên " + s + " NaN");
                    }
                }
                Assert.IsTrue(session.Finished, f.Code + " không kết thúc");
            }
        }
    }
}
