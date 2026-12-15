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
    /// Phase 4 máy chủ riêng (phần C# thuần, chạy được cả Unity Test Runner): luật dùng chung, giao thức, giờ máy chủ,
    /// người chơi ảo. Trận 1vs1 chạy theo nhịp máy chủ: xem DuelNetTests.
    /// </summary>
    public class NetTests
    {
        private static readonly DateTime T0 = new DateTime(2026, 11, 27, 9, 0, 0, DateTimeKind.Utc);

        internal static FoundMsg Found(FighterStats a, FighterStats b, int side, ulong seed, int durationMs, int maskA = 15, int maskB = 15) =>
            new FoundMsg
            {
                T = MsgType.Found,
                MatchId = "m-test",
                Seed = seed,
                Side = side,
                DurationMs = durationMs,
                Players = new[]
                {
                    new NetPlayer { PlayerId = "pA", Name = "A", PetName = "Mun", Stats = NetStats.From(a), LearnedMask = maskA, Stage = 4 },
                    new NetPlayer { PlayerId = "pB", Name = "B", PetName = "Bơ", Stats = NetStats.From(b), LearnedMask = maskB, Stage = 4 },
                },
            };

        // ------------------------------------------------------------------
        // Giao thức
        // ------------------------------------------------------------------

        [Test]
        public void FloatBits_RoundTripExactly()
        {
            foreach (float v in new[] { 0f, 1f, -1f, 0.1f, 123.456f, float.Epsilon, float.MaxValue, 1f / 3f, -0f })
                Assert.AreEqual(NetProto.Bits(v), NetProto.Bits(NetProto.Float(NetProto.Bits(v))));
            Assert.AreEqual(1f / 3f, NetProto.Float(NetProto.Bits(1f / 3f)));
            Assert.IsTrue(float.IsNaN(NetProto.Float(NetProto.Bits(float.NaN))));
        }

        [Test]
        public void Protocol_JsonRoundTrip_KeepsSeedAndExactStats()
        {
            var stats = new FighterStats(123.456f, 7.7f, 8.8f, 9.9f, 5.5f);
            FoundMsg m = Found(stats, stats, 1, ulong.MaxValue - 5, 90000);
            string json = NetProto.Write(m);
            Assert.AreEqual(MsgType.Found, NetProto.Read<NetMsg>(json).T, "đọc loại tin trước");
            FoundMsg back = NetProto.Read<FoundMsg>(json);
            Assert.AreEqual(ulong.MaxValue - 5, back.Seed, "seed 64 bit không mất số");
            Assert.AreEqual(NetProto.Bits(123.456f), NetProto.Bits(back.Players[0].Stats.ToStats().Hp), "chỉ số đúng từng bit");
            Assert.AreEqual(1, back.Side);
            StringAssert.DoesNotContain("\n", json, "tin WebSocket viết gọn 1 dòng");
        }

        [Test]
        public void TransferCode_And_Name_Rules()
        {
            Assert.AreEqual("ABCDEFGHJKLM", NetProto.NormalizeCode("abcd-efgh jklm"), "chữ thường + gạch + khoảng trắng đều được");
            Assert.IsNull(NetProto.NormalizeCode("ABCD-EFGH-IJKL"), "không có chữ I (dễ nhầm số 1)");
            Assert.IsNull(NetProto.NormalizeCode("ABCD"));
            Assert.AreEqual("ABCD-EFGH-JKLM", NetProto.FormatCode("ABCDEFGHJKLM"));
            Assert.AreEqual("Bé Na", NetProto.CleanName("  Bé   Na \n"));
            Assert.IsNull(NetProto.CleanName(" a "), "ngắn quá");
            Assert.AreEqual(NetProto.NameMax, NetProto.CleanName(new string('x', 40)).Length);
            Assert.AreEqual("ab", NetProto.CleanName("<a\u0007b>"), "bỏ ký tự điều khiển + < >");
            Assert.AreNotEqual(NetProto.Hash("a"), NetProto.Hash("b"));
            Assert.AreEqual(NetProto.Hash("game"), NetProto.Hash("game"));
        }

        [Test]
        public void ServerClock_UsesServerTime_AndIgnoresJitter()
        {
            var device = new ManualTimeProvider(T0);
            var clock = new ServerClock(device);
            Assert.AreEqual(T0, clock.UtcNow, "chưa đồng bộ: giờ máy");
            clock.Sync(T0.AddHours(-2), 0.2);   // giờ máy bị chỉnh nhanh 2 tiếng
            Assert.AreEqual(-2 * 3600 + 0.1, clock.OffsetSeconds, 1e-6);
            device.Advance(TimeSpan.FromMinutes(5));
            Assert.AreEqual(0.0, (T0.AddHours(-2).AddMinutes(5).AddSeconds(0.1) - clock.UtcNow).TotalMilliseconds, 1.0,
                            "giờ trôi theo máy, lệch theo máy chủ");
            double before = clock.OffsetSeconds;
            clock.Sync(device.UtcNow.AddSeconds(before + 0.3), 0.0);
            Assert.AreEqual(before, clock.OffsetSeconds, "lệch dưới 1 giây: giữ nguyên cho khỏi giật giờ");
            var reopened = new ServerClock(device, before);
            Assert.AreEqual(0.0, (clock.UtcNow - reopened.UtcNow).TotalMilliseconds, 1.0, "mở lại app: dùng độ lệch lần trước ngay");
        }

        // ------------------------------------------------------------------
        // Luật dùng chung (máy chủ + máy)
        // ------------------------------------------------------------------

        [Test]
        public void RankRules_RollSeasonApplyCopy()
        {
            RankConfig c = GameConfig.CreateDefault().Rank;
            var d = new RankData { Elo = 1400, Season = 0, SeasonPeakElo = 1400 };
            Assert.IsFalse(RankRules.RollSeason(d, c.SeasonEpochUtc.AddDays(45), c), "dữ liệu mới: chỉ ghi mùa");
            Assert.AreEqual(2, d.Season);
            Assert.IsTrue(RankRules.RollSeason(d, c.SeasonEpochUtc.AddDays(65), c), "qua mốc mùa 3");
            Assert.AreEqual(1200, d.Elo, "reset mềm 1000 + 400/2");
            Assert.AreEqual(RankTier.Gold, d.LastSeasonTier);
            Assert.IsFalse(RankRules.RollSeason(d, c.SeasonEpochUtc.AddDays(10), c), "đồng hồ lùi: giữ mùa");
            RankResult r = RankRules.Apply(d, 1200, 1.0, c);
            Assert.AreEqual(1216, r.EloAfter);
            Assert.AreEqual(1, d.Wins);
            var copy = new RankData();
            RankRules.Copy(d, copy);
            Assert.AreEqual(d.Elo, copy.Elo);
            Assert.AreEqual(d.Season, copy.Season);
            Assert.AreEqual(d.Wins, copy.Wins);
        }

        [Test]
        public void GhostSearch_FindsGhostOnlyAfterDelay()
        {
            GameConfig cfg = GameConfig.CreateDefault();
            var search = new GhostSearch(new SeededRandom(3), cfg);
            var mine = new MatchTicket
            {
                PlayerId = "me", Elo = 1000, Power = 300f, Stage = EvolutionStage.Child, QueuedUtc = T0,
                Stats = new FighterStats(150, 15, 15, 15, 5),
            };
            search.Start(mine, T0, 8.0);
            Assert.IsTrue(search.Active);
            Assert.IsNull(search.Update(T0.AddSeconds(8.0)), "máy chủ chờ người thật trước: chưa thả người chơi ảo");
            OpponentInfo o = null;
            DateTime t = T0.AddSeconds(8.0);
            for (int i = 0; i < 1200 && o == null; i++)
            {
                t = t.AddSeconds(0.1);
                o = search.Update(t);
            }
            Assert.NotNull(o, "vẫn tìm được người chơi ảo");
            Assert.IsTrue(o.IsGhost);
            Assert.AreEqual(EvolutionStage.Child, o.Stage);
            Assert.IsFalse(search.Active, "ghép xong tự dừng");
            search.Start(mine, t);
            search.Stop();
            Assert.IsNull(search.Update(t.AddMinutes(5)), "dừng rồi thì không ghép nữa");
        }
    }
}
