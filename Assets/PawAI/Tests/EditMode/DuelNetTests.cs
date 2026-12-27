using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Online;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Đấu 1vs1 qua máy chủ: lệnh gửi qua mạng, máy chủ (<see cref="DuelMatch"/>) chốt lệnh theo bước, 2 máy (<see cref="DuelSession"/>
    /// + <see cref="NetMatchFeed"/> + <see cref="RemoteController"/>) chạy lại => 3 nơi ra đúng 1 trận tới từng bit.
    /// </summary>
    public class DuelNetTests
    {
        private const float Dt = 1f / 30f;

        private static NetPlayer Player(string id, HunterStats s, int stage, AdultForm form) => new NetPlayer
        {
            PlayerId = id,
            Name = id,
            PetName = id,
            Stage = stage,
            Form = (int)form,
            Stats = NetStats.From(new FighterStats(s.Hp, s.Atk, s.Def, s.Spd, s.Crit)),
        };

        private static FoundMsg Found(NetPlayer a, NetPlayer b, int side, ulong seed, int durationMs) => new FoundMsg
        {
            T = MsgType.Found,
            MatchId = "m-duel",
            Seed = seed,
            Side = side,
            DurationMs = durationMs,
            Players = new[] { a, b },
        };

        /// <summary>Máy chủ dựng trận từ đúng tin ghép trận (như MatchService).</summary>
        private static DuelMatch Server(FoundMsg m, IDuelController botB = null)
        {
            HunterStats Stats(NetPlayer p) => FeedSides.Hunter(p.Stats.ToStats());
            BattleKit Kit(NetPlayer p) => BattleKit.For(p.Stage, p.Form, p.DnaCode, p.Moves);
            return new DuelMatch(Stats(m.Players[0]), Stats(m.Players[1]), Kit(m.Players[0]), Kit(m.Players[1]), m.Seed,
                                 new DuelConfig { DurationSeconds = m.DurationMs / 1000f }, null, botB);
        }

        /// <summary>Đường truyền giả: lệnh của máy → tin JSON → máy chủ (đúng như qua WebSocket).</summary>
        private static Action<DuelCommand> Wire(DuelMatch server, int side) => c =>
        {
            CmdMsg m = NetProto.Read<CmdMsg>(NetProto.Write(CmdMsg.From(c)));
            server.Submit(side, DuelCommand.Unpack(m.C));
        };

        private static void Deliver(NetMatchFeed feed, NetMsg m)
        {
            string json = NetProto.Write(m);   // đi qua JSON như thật
            if (m is FrameMsg) feed.ApplyFrame(NetProto.Read<FrameMsg>(json));
            else if (m is EndMsg) feed.ApplyEnd(NetProto.Read<EndMsg>(json));
            else feed.ApplyStart();
        }

        private static EndMsg End(DuelMatch m) =>
            new EndMsg { T = MsgType.End, MatchId = "m-duel", Outcome = (int)m.Outcome, EndTick = m.Tick, Reason = m.Reason };

        private static float Lost(DuelSimulation s) =>
            s.Fighters[0].Body.MaxHp - s.Fighters[0].Body.Hp + s.Fighters[1].Body.MaxHp - s.Fighters[1].Body.Hp;

        private static void AssertSameHp(DuelSimulation server, DuelSimulation client, string who)
        {
            for (int side = 0; side < 2; side++)
                Assert.AreEqual(NetProto.Bits(server.Fighters[side].Body.Hp), NetProto.Bits(client.Fighters[side].Body.Hp), who + " bên " + side);
        }

        // ------------------------------------------------------------------ lệnh

        [Test]
        public void Command_PackUnpack_RoundTrip_AndSanitized()
        {
            foreach (DuelAction a in new[] { DuelAction.Pounce, DuelAction.Skill, DuelAction.Defend, DuelAction.Ultimate, DuelAction.Dodge })
            {
                DuelCommand c = a == DuelAction.Dodge ? DuelCommand.Roll(-0.37f, 0.81f) : DuelCommand.Drawn(a, 2);
                Assert.AreEqual(c, DuelCommand.Unpack(c.Pack()));
                CmdMsg wire = NetProto.Read<CmdMsg>(NetProto.Write(CmdMsg.From(c)));
                Assert.AreEqual(MsgType.Cmd, wire.T);
                Assert.AreEqual(c, DuelCommand.Unpack(wire.C), "qua JSON không đổi");
            }
            DuelCommand junk = DuelCommand.Unpack(unchecked((int)0xFFFFFFFF));
            Assert.AreEqual(DuelAction.None, junk.Action, "thao tác lạ: bỏ");
            Assert.LessOrEqual(Math.Abs(junk.X), 1f, "hướng vuốt kẹp trong -1..1");
            Assert.LessOrEqual(Math.Abs(junk.Y), 1f);
            Assert.AreEqual(DuelAction.None, DuelCommand.Unpack(99 << 16).Action);
        }

        [Test]
        public void Protocol_Version_IsDuel()
        {
            Assert.GreaterOrEqual(NetProto.Version, 8, "đổi luật trận (G69: bé tự di chuyển): bản game cũ phải bị máy chủ từ chối");
        }

        // ------------------------------------------------------------------ máy chủ

        [Test]
        public void Match_OneActionPerTick_KeepsDodgeDirection_AndCapsQueue()
        {
            HunterStats st = DuelSimulationTests.Pet;
            var m = new DuelMatch(st, st, DuelSimulationTests.Cat(BattleElement.Fire, 4), DuelSimulationTests.Cat(BattleElement.Water, 4), 3UL);
            Assert.IsTrue(m.Submit(0, DuelCommand.Drawn(DuelAction.Skill, 2)));
            Assert.IsTrue(m.Submit(0, DuelCommand.Drawn(DuelAction.Defend, 1)));
            Assert.IsTrue(m.Submit(0, DuelCommand.Roll(0f, -1f)));
            Assert.IsFalse(m.Submit(0, DuelCommand.Do(DuelAction.Ultimate)), "hàng thao tác đầy: bỏ bớt");
            Assert.IsFalse(m.Submit(2, DuelCommand.Do(DuelAction.Skill)), "bên lạ");
            m.Step();
            int[] rec = m.TakeInputs();
            Assert.NotNull(rec);
            Assert.AreEqual(3, rec.Length, "1 lệnh / bên / bước (bên 1 đứng yên: không ghi)");
            Assert.AreEqual(0, rec[0]);
            Assert.AreEqual(0, rec[1]);
            DuelCommand first = DuelCommand.Unpack(rec[2]);
            Assert.AreEqual(DuelAction.Skill, first.Action, "thao tác đầu tiên ra trước");
            Assert.AreEqual(2, first.RuneGrade, "kèm hạng nét vẽ");
            m.Step();
            Assert.AreEqual(DuelAction.Defend, DuelCommand.Unpack(m.TakeInputs()[2]).Action, "thao tác kế ra ở bước sau");
            m.Step();
            int[] after = m.TakeInputs();
            Assert.NotNull(after, "vuốt né ở bước 3");
            Assert.AreEqual(3, after.Length);
            DuelCommand roll = DuelCommand.Unpack(after[2]);
            Assert.AreEqual(DuelAction.Dodge, roll.Action);
            Assert.AreEqual(-1f, roll.Y, 1e-6f, "giữ hướng vuốt");
            m.Step();
            Assert.IsNull(m.TakeInputs(), "không thao tác: không ghi gì");
        }

        [Test]
        public void Match_BotSide_RejectsHumanInput_AndRecordsBotCommands()
        {
            HunterStats st = DuelSimulationTests.Pet;
            var m = new DuelMatch(st, st, DuelSimulationTests.Cat(BattleElement.Steel, 4), DuelSimulationTests.Cat(BattleElement.Shadow, 4), 9UL,
                                  null, null, new BotController(0.8f, 5UL, BotStyle.Aggressive));
            Assert.IsTrue(m.IsBot(1));
            Assert.IsFalse(m.IsBot(0));
            Assert.IsFalse(m.Submit(1, DuelCommand.Do(DuelAction.Skill)), "không ai gửi thay người chơi ảo được");
            int botCmds = 0;
            for (int i = 0; i < 600 && !m.IsOver; i++)
            {
                m.Step();
                int[] rec = m.TakeInputs();
                if (rec != null)
                    for (int k = 1; k < rec.Length; k += 3)
                        if (rec[k] == 1) botCmds++;
            }
            Assert.Greater(botCmds, 3, "người chơi ảo trên máy chủ có đánh");
        }

        // ------------------------------------------------------------------ lockstep

        [Test]
        public void Lockstep_TwoClients_ReplayServer_BitExact()
        {
            var hs = new HunterStats { Hp = 120f, Atk = 12f, Def = 9f, Spd = 11f, Crit = 20f };
            var hb = new HunterStats { Hp = 115f, Atk = 11f, Def = 10f, Spd = 11f, Crit = 20f };   // SPD bằng nhau: thứ tự tính trong bước phải khớp
            const ulong seed = 0xC0FFEE1234UL;
            NetPlayer pa = Player("A", hs, 4, AdultForm.Fire), pb = Player("B", hb, 4, AdultForm.Light);
            DuelMatch server = Server(Found(pa, pb, 0, seed, 30000));
            var fa = new NetMatchFeed(Found(pa, pb, 0, seed, 30000), null, Wire(server, 0));
            var fb = new NetMatchFeed(Found(pa, pb, 1, seed, 30000), null, Wire(server, 1));
            var la = new LocalController();
            var lb = new LocalController();
            var sa = new DuelSession(fa, la);
            var sb = new DuelSession(fb, lb);
            Assert.AreEqual(0, sa.MySide);
            Assert.AreEqual(1, sb.MySide);
            Assert.AreEqual(30f, sb.Sim.Config.DurationSeconds, "thời lượng theo máy chủ");
            Assert.AreEqual(BattleElement.Light, sa.Sim.Fighters[1].Kit.Element, "bộ chiêu đối thủ dựng từ tin máy chủ");

            Deliver(fa, new MatchMsg { T = MsgType.Start });
            Deliver(fb, new MatchMsg { T = MsgType.Start });
            server.Step();   // máy chủ chạy trước máy 1 chút (độ trễ)
            Deliver(fa, server.Frame());
            Deliver(fb, server.Frame());
            for (int i = 0; i < 2400 && !server.IsOver; i++)
            {
                // 2 người chơi: vuốt né, vẽ Vồ / chiêu / khiên / Tuyệt chiêu theo nhịp khác nhau (có lúc cùng bước)
                float ang = i * 0.05f;
                if (i % 80 == 25) la.Press(DuelAction.Dodge, sa.Sim.Time, -1, (float)Math.Cos(ang), (float)Math.Sin(ang));
                if (i % 95 == 50) lb.Press(DuelAction.Dodge, sb.Sim.Time, -1, -(float)Math.Sin(ang), 0.4f);
                if (i % 45 == 10) la.Press(DuelAction.Skill, sa.Sim.Time);
                if (i % 70 == 30) la.Press(DuelAction.Pounce, sa.Sim.Time);
                if (i % 120 == 60) lb.Press(DuelAction.Defend, sb.Sim.Time);
                if (i % 50 == 5) lb.Press(DuelAction.Skill, sb.Sim.Time);
                if (i % 30 == 0) la.Press(DuelAction.Ultimate, sa.Sim.Time);
                if (i % 30 == 15) lb.Press(DuelAction.Ultimate, sb.Sim.Time);
                sa.Advance(Dt);
                sb.Advance(Dt);
                server.Step();
                FrameMsg f = server.Frame();
                Deliver(fa, f);
                Deliver(fb, f);
            }
            Assert.IsTrue(server.IsOver, "trận ở máy chủ kết thúc");
            EndMsg end = End(server);
            Deliver(fa, end);
            Deliver(fb, end);
            for (int i = 0; i < 30 && !(sa.Finished && sb.Finished); i++)
            {
                sa.Advance(Dt);
                sb.Advance(Dt);
            }
            Assert.IsTrue(sa.Finished && sb.Finished, "2 máy chạy hết phần đệm rồi kết thúc");
            Assert.AreEqual(server.Tick, sa.Sim.Ticks, "máy A chạy đủ số bước của máy chủ");
            Assert.AreEqual(server.Tick, sb.Sim.Ticks);
            Assert.AreEqual(0, sa.HpFixes, "máu khớp máy chủ từng bit, không phải sửa");
            Assert.AreEqual(0, sb.HpFixes);
            AssertSameHp(server.Sim, sa.Sim, "máy A");
            AssertSameHp(server.Sim, sb.Sim, "máy B");
            Assert.AreEqual(server.Outcome, sa.Outcome);
            Assert.AreEqual(server.Outcome, sb.Outcome);
            Assert.AreEqual(sa.MyOutcome, FeedSides.Local(sb.MyOutcome, 1), "1 người thắng thì người kia thua");
            Assert.Greater(Lost(server.Sim), 20f, "trận có đánh trúng thật");
        }

        [Test]
        public void Lockstep_ServerBot_ClientReplays()
        {
            HunterStats me = DuelSimulationTests.Pet;
            const ulong seed = 77UL;
            NetPlayer pa = Player("Me", me, 3, AdultForm.Water), pb = Player("Bot", me, 4, AdultForm.Shadow);
            DuelMatch server = Server(Found(pa, pb, 0, seed, 20000), new BotController(0.7f, seed * 7 + 3, BotStyle.Technical));
            var feed = new NetMatchFeed(Found(pa, pb, 0, seed, 20000), null, Wire(server, 0));
            var local = new LocalController();
            var s = new DuelSession(feed, local);
            feed.ApplyStart();
            for (int i = 0; i < 1000 && !server.IsOver; i++)
            {
                if (i % 40 == 0) local.Press(DuelAction.Pounce, s.Sim.Time);
                if (i % 60 == 20) local.Press(DuelAction.Skill, s.Sim.Time);
                s.Advance(Dt);
                server.Step();
                Deliver(feed, server.Frame());
            }
            Deliver(feed, End(server));
            for (int i = 0; i < 10 && !s.Finished; i++) s.Advance(Dt);
            Assert.IsTrue(s.Finished);
            Assert.AreEqual(0, s.HpFixes);
            AssertSameHp(server.Sim, s.Sim, "máy");
            Assert.AreEqual(server.Outcome, s.Outcome);
        }

        [Test]
        public void Lockstep_Forfeit_ServerOutcomeWins_AndLostConnectionIsLoss()
        {
            HunterStats st = DuelSimulationTests.Pet;
            NetPlayer pa = Player("A", st, 2, AdultForm.Fire), pb = Player("B", st, 2, AdultForm.Water);
            DuelMatch server = Server(Found(pa, pb, 0, 5UL, 90000));
            var feed = new NetMatchFeed(Found(pa, pb, 0, 5UL, 90000), null, Wire(server, 0));
            var s = new DuelSession(feed, new LocalController());
            feed.ApplyStart();
            for (int i = 0; i < 40; i++)
            {
                s.Advance(Dt);
                server.Step();
                Deliver(feed, server.Frame());
            }
            server.Forfeit(1);   // đối thủ thoát giữa trận
            Assert.AreEqual(BattleOutcome.Win0, server.Outcome);
            Assert.AreEqual("left", server.Reason);
            Deliver(feed, End(server));
            for (int i = 0; i < 10 && !s.Finished; i++) s.Advance(Dt);
            Assert.IsTrue(s.Won, "đối thủ bỏ cuộc: mình thắng theo máy chủ");
            Assert.AreEqual("left", s.Reason);

            DuelMatch server2 = Server(Found(pa, pb, 1, 6UL, 90000));
            var feed2 = new NetMatchFeed(Found(pa, pb, 1, 6UL, 90000), null, Wire(server2, 1));
            var s2 = new DuelSession(feed2, new LocalController());
            feed2.ApplyStart();
            server2.Step();
            Deliver(feed2, server2.Frame());
            feed2.MarkLost();
            s2.Advance(0.1f);
            Assert.IsTrue(s2.Finished, "mất kết nối giữa trận: kết thúc");
            Assert.IsFalse(s2.Won, "tính thua (máy chủ cũng tính bỏ cuộc)");
            Assert.AreEqual(BattleOutcome.Win1, s2.MyOutcome);
        }

        [Test]
        public void Lockstep_Quit_TellsServer()
        {
            HunterStats st = DuelSimulationTests.Pet;
            NetPlayer pa = Player("A", st, 2, AdultForm.Fire), pb = Player("B", st, 2, AdultForm.Water);
            bool left = false;
            var feed = new NetMatchFeed(Found(pa, pb, 1, 5UL, 90000), null, null, () => left = true);
            var s = new DuelSession(feed, new LocalController());
            s.Quit();
            Assert.IsTrue(left, "báo máy chủ bỏ cuộc");
            Assert.IsTrue(s.Finished);
            Assert.AreEqual(BattleOutcome.Win1, s.MyOutcome, "bỏ cuộc = thua");
            Assert.AreEqual(BattleOutcome.Win0, s.Outcome, "bên 1 bỏ cuộc: bên 0 thắng");
        }

        [Test]
        public void Lockstep_KeepsBuffer_AndCatchesUpAfterStall()
        {
            HunterStats st = DuelSimulationTests.Pet;
            NetPlayer pa = Player("A", st, 1, AdultForm.Fire), pb = Player("B", st, 1, AdultForm.Water);
            DuelMatch server = Server(Found(pa, pb, 0, 9UL, 90000));
            var feed = new NetMatchFeed(Found(pa, pb, 0, 9UL, 90000));
            var s = new DuelSession(feed, new LocalController());
            s.Advance(Dt);
            Assert.AreEqual(0, s.Sim.Ticks, "chưa có tin bắt đầu: chờ");
            feed.ApplyStart();
            for (int i = 0; i < 30; i++)
            {
                server.Step();
                Deliver(feed, server.Frame());
                s.Advance(Dt);
            }
            Assert.AreEqual(30 - s.NetBufferTicks, s.Sim.Ticks, "chạy chậm hơn máy chủ đúng số bước đệm");
            for (int i = 0; i < 25; i++)   // mạng nghẽn: 25 bước dồn lại tới cùng lúc
            {
                server.Step();
                Deliver(feed, server.Frame());
            }
            s.Advance(Dt);
            Assert.AreEqual(55 - s.NetBufferTicks, s.Sim.Ticks, "tụt xa: chạy dồn cho kịp ngay (vẫn giữ đệm)");
            s.Advance(1.0f);   // không có bước mới: đứng chờ, không dồn thời gian
            Assert.AreEqual(55 - s.NetBufferTicks, s.Sim.Ticks);
            server.Step();
            Deliver(feed, server.Frame());
            s.Advance(Dt);
            Assert.AreEqual(56 - s.NetBufferTicks, s.Sim.Ticks, "chờ lâu xong không chạy vọt");
        }

        // ------------------------------------------------------------------ trên máy

        [Test]
        public void LocalSession_BotVsBot_Finishes_AndQuitIsLoss()
        {
            DuelSimulation sim = DuelSimulationTests.Sim(DuelSimulationTests.Cat(BattleElement.Fire, 4), DuelSimulationTests.Cat(BattleElement.Steel, 4), 11UL);
            var s = new DuelSession(sim, new BotController(0.6f, 1UL), new BotController(0.6f, 2UL));
            var events = new List<DuelEvent>();
            for (int i = 0; i < 4000 && !s.Finished; i++) s.Advance(Dt, events);
            Assert.IsTrue(s.Finished, "trận trên máy chạy tới hết");
            Assert.AreNotEqual(BattleOutcome.Ongoing, s.Outcome);
            Assert.IsTrue(events.Exists(e => e.Kind == HuntEventKind.Hit || e.Kind == HuntEventKind.Skill), "có việc cho View vẽ");

            DuelSimulation sim2 = DuelSimulationTests.Sim(DuelSimulationTests.Cat(BattleElement.Fire, 4), DuelSimulationTests.Cat(BattleElement.Steel, 4), 12UL);
            var s2 = new DuelSession(sim2, new LocalController(), new BotController(0.6f, 2UL));
            s2.Advance(1f);
            s2.Quit();
            Assert.IsTrue(s2.Finished);
            Assert.AreEqual(BattleOutcome.Win1, s2.Outcome, "bỏ cuộc = thua");
            Assert.AreEqual("left", s2.Reason);
        }
    }
}
