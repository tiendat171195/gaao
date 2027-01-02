using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Online;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Xóm người chơi ảo (G114): mỗi người một nếp, giờ giấc hợp lý, bé lớn theo ngày thật, cùng số hiệu thì ở đâu cũng là người đó.</summary>
    public sealed class TownTests
    {
        private static readonly GameConfig Cfg = new GameConfig();

        /// <summary>Giờ Việt Nam.</summary>
        private static DateTime At(int month, int day, double hour, int year = 2027) => new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc).AddHours(hour - 7.0);

        private static List<TownLife> Everyone(DateTime utc) => Enumerable.Range(0, Town.Size).Select(i => Town.LifeOf(Town.IdAt(i, utc))).ToList();

        [Test]
        public void Clock_IsVietnamTime()
        {
            Assert.AreEqual(21.5, Town.HourOf(At(1, 2, 21.5)), 1e-6);
            Assert.AreEqual(0.0, Town.DayOf(At(12, 1, 0.0, 2026)), 1e-6);
        }

        [Test]
        public void SamePerson_Everywhere_AndNamesFit()
        {
            DateTime now = At(1, 2, 20.0);
            var names = new HashSet<string>();
            var pets = new HashSet<string>();
            int same = 0;
            for (int i = 0; i < Town.Size; i++)
            {
                int id = Town.IdAt(i, now);
                TownPerson p = Town.Of(id);
                OpponentInfo o = Town.PlayerAt(id, now, Cfg);
                Assert.AreEqual(p.Name, o.Name);
                Assert.AreEqual(p.PetName, o.PetName);
                Assert.AreEqual(p.DnaCode, o.DnaCode);
                Assert.IsTrue(o.Near, "hồ sơ luôn mang dấu hàng xóm");
                Assert.That(p.Name.Length, Is.InRange(2, 20), p.Name);
                Assert.That(p.PetName.Length, Is.InRange(1, 12), p.PetName);
                if (!names.Add(p.Name)) same++;
                pets.Add(p.DnaCode);
            }
            Assert.Less(same, Town.Size / 5, "trùng biệt danh vừa phải thôi");
            Assert.AreEqual(Town.Size, pets.Count, "không có 2 bé giống hệt nhau");
        }

        [Test]
        public void Town_HasEveryStage_Today_AndInAYear()
        {
            foreach (DateTime now in new[] { At(1, 2, 20.0), At(3, 1, 20.0), At(1, 2, 20.0, 2028) })
            {
                List<TownLife> all = Everyone(now);
                foreach (EvolutionStage st in (EvolutionStage[])Enum.GetValues(typeof(EvolutionStage)))
                {
                    int n = all.Count(l => Town.StageAt(l, now) == st);
                    TestContext.WriteLine(now.ToString("yyyy-MM-dd") + " " + st + ": " + n);
                    Assert.That(n, Is.GreaterThanOrEqualTo(30), st + " ngày " + now);
                }
            }
        }

        [Test]
        public void Pets_GrowWithRealDays_NeverBack()
        {
            foreach (TownLife l in Everyone(At(1, 2, 12.0)).Take(200))
            {
                EvolutionStage was = EvolutionStage.Baby;
                for (int d = 0; d < 60; d += 3)
                {
                    EvolutionStage st = Town.StageAt(l, At(1, 2, 12.0).AddDays(d));
                    Assert.That(st, Is.GreaterThanOrEqualTo(was));
                    was = st;
                }
            }
        }

        [Test]
        public void Evening_IsBusy_DeepNight_IsQuiet_NobodyPlaysAsleep()
        {
            double Share(double hour) => Enumerable.Range(0, 7).Average(d => Town.Playing(At(1, 4, hour).AddDays(d)).Count) / Town.Size;
            double evening = Share(21.0), noon = Share(12.5), night = Share(4.0);
            Assert.That(evening, Is.InRange(0.05, 0.35));
            Assert.Greater(evening, noon);
            Assert.Less(night, 0.02);
            TestContext.WriteLine("đang chơi theo giờ: " + string.Join(" ", Enumerable.Range(0, 24).Select(h => h + "h=" + (Share(h) * 100.0).ToString("0.0"))));
            int asleep = 0, seen = 0;
            for (double h = 0; h < 24; h += 1.5)
                foreach (int id in Town.Playing(At(1, 5, h)))
                {
                    seen++;
                    if (Town.Asleep(id, At(1, 5, h))) asleep++;
                }
            Assert.Less(asleep, seen * 0.12);
        }

        [Test]
        public void At_AgreesWithPlaying_AndChangesActivity()
        {
            DateTime now = At(1, 2, 20.6);
            var on = new HashSet<int>(Town.Playing(now));
            var doing = new HashSet<TownDoing>();
            for (int i = 0; i < Town.Size; i++)
            {
                int id = Town.IdAt(i, now);
                TownNow n = Town.At(id, now);
                Assert.AreEqual(on.Contains(id), n.Online);
                if (n.Online)
                {
                    doing.Add(n.Doing);
                    Assert.LessOrEqual(n.FromUtc, now.AddSeconds(1));
                    Assert.Greater(n.UntilUtc, now.AddSeconds(-1));
                    if (n.Doing == TownDoing.Arena || n.Doing == TownDoing.Tower) Assert.That(Town.StageAt(Town.LifeOf(id), now), Is.GreaterThanOrEqualTo(EvolutionStage.Teen), "bé nhỏ chưa ra sân");
                }
                else
                {
                    Assert.LessOrEqual(n.FromUtc, now, "lần chơi gần nhất nằm trong quá khứ");
                    Assert.Greater(n.UntilUtc, now);
                }
            }
            Assert.That(doing.Count, Is.GreaterThanOrEqualTo(5), "mỗi người một việc");
            Assert.AreEqual(Town.Playing(now).Count(id => Town.At(id, now).Doing == TownDoing.Park), Town.Playing(now, TownDoing.Park).Count);
        }

        [Test]
        public void Elo_And_Power_AreSpreadLikePlayers()
        {
            DateTime now = At(1, 20, 20.0);
            List<TownLife> grown = Everyone(now).Where(l => Town.StageAt(l, now) >= EvolutionStage.Adult).ToList();
            List<int> elo = grown.Select(l => Town.EloAt(l, now, Cfg.Rank)).ToList();
            Assert.Greater(elo.Max() - elo.Min(), 300);
            Assert.That(elo.Min(), Is.GreaterThanOrEqualTo(700));
            Assert.That(elo.Average(), Is.InRange(880.0, 1120.0));
            double a = grown.Min(l => Town.StatsAt(l, Town.Of(l.Id).Lean, now, Cfg.Stats).Power), b = grown.Max(l => Town.StatsAt(l, Town.Of(l.Id).Lean, now, Cfg.Stats).Power);
            Assert.Greater(b, a * 1.15f);
        }

        [Test]
        public void WholeTown_IsCheapToAsk()
        {
            DateTime now = At(1, 9, 20.0);
            Town.Playing(now);   // lần đầu tính nếp sống của cả xóm
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 20; i++) Town.Playing(now.AddMinutes(i));
            double ms = clock.Elapsed.TotalMilliseconds / 20.0;
            TestContext.WriteLine("quét cả xóm: " + ms.ToString("0.00") + " ms");
            Assert.Less(ms, 12.0);
        }

        [Test]
        public void OldNeighbours_KeepTheirNames()
        {
            // hàng xóm đã kết bạn ở bản trước (số hiệu < 600) không bị đổi tên, đổi bé
            OpponentInfo o = BotPlayers.Create(7, 1000, 300f, EvolutionStage.Teen, Cfg);
            TownPerson p = Town.Of(7);
            Assert.AreEqual(o.Name, p.Name);
            Assert.AreEqual(o.DnaCode, p.DnaCode);
        }

        [Test]
        public void Houses_ChangeHands_OverTime()
        {
            int moved = Enumerable.Range(0, Town.Size).Count(i => Town.IdAt(i, At(1, 2, 12.0)) != Town.IdAt(i, At(3, 2, 12.0)));
            Assert.That(moved, Is.InRange(Town.Size / 2, Town.Size));
            Assert.AreEqual(Town.Size, Enumerable.Range(0, Town.Size).Select(i => Town.IdAt(i, At(3, 2, 12.0))).Distinct().Count());
        }

        // ------------------------------------------------------------------ nhắn tin

        private static TalkScene Scene(TownVoice v = TownVoice.Warm, TownDoing d = TownDoing.Garden, EvolutionStage st = EvolutionStage.Teen, double hour = 15.0) =>
            new TalkScene { Pet = "Mun", MyPet = "Kem", Voice = v, Doing = d, Stage = st, Hour = hour, Elo = 1040 };

        private static IEnumerable<string> Many(string said, TalkScene s = null)
        {
            var rng = new SeededRandom(5);
            for (int i = 0; i < 24; i++) yield return NeighbourTalk.Reply(said, s ?? Scene(), rng);
        }

        [TestCase("bạn là người thật hả?")]
        [TestCase("ban la bot a")]
        [TestCase("Là ai vậy")]
        [TestCase("nguoi that hay may")]
        [TestCase("có phải NPC không")]
        public void AskedIfReal_TellsTheTruth(string said)
        {
            foreach (TownVoice v in (TownVoice[])Enum.GetValues(typeof(TownVoice)))
                foreach (string t in Many(said, Scene(v)))
                {
                    StringAssert.Contains("game", t);
                    Assert.That(t.Contains("không phải người thật") || t.Contains("Không phải người thật") || t.Contains("nhân vật của game"), t);
                }
        }

        [Test]
        public void NoLine_SellsAnything_OrClaimsToBeReal_OrAsksForPrivateThings()
        {
            List<string> all = NeighbourTalk.AllLines().ToList();
            Assert.That(all.Count, Is.GreaterThan(150), "đủ câu cho khỏi lặp");
            foreach (string t in all)
            {
                string low = t.ToLowerInvariant();
                foreach (string bad in new[] { "nạp", "vip", "ngọc", "mua ", "giảm giá", "cửa hàng", "mình là người thật", "sđt của", "zalo", "facebook", "http" }) StringAssert.DoesNotContain(bad, low);
                Assert.That(t.Length, Is.LessThanOrEqualTo(FriendRules.TextMax + 40), t);
                StringAssert.DoesNotContain("{", t);
            }
        }

        [TestCase("mình muốn chết quá")]
        [TestCase("minh muon tu tu")]
        [TestCase("khong muon song nua")]
        public void Crisis_IsNotAJoke(string said)
        {
            foreach (string t in Many(said, Scene(TownVoice.Joker)))
            {
                StringAssert.Contains("115", t);
                StringAssert.DoesNotContain("haha", t);
            }
        }

        [TestCase("đói muốn chết")]
        [TestCase("cuoi muon chet")]
        [TestCase("tu tu thoi")]
        public void Hyperbole_IsNotACrisis(string said)
        {
            foreach (string t in Many(said)) StringAssert.DoesNotContain("115", t);
        }

        [Test]
        public void Answers_MatchWhatTheyAreDoing_AndTheirPetsAge()
        {
            Assert.That(Many("đang làm gì đó", Scene(d: TownDoing.Park)).All(t => t.ToLowerInvariant().Contains("công viên")));
            Assert.That(Many("dang lam gi do", Scene(d: TownDoing.Tower)).All(t => t.ToLowerInvariant().Contains("tháp")));
            Assert.That(Many("đấu không?", Scene(st: EvolutionStage.Baby)).All(t => t.Contains("nhỏ") || t.Contains("lớn")), "bé còn nhỏ thì không nhận đấu");
            Assert.That(Many("bé mấy tuổi rồi", Scene(st: EvolutionStage.Adult)).All(t => t.Contains("Adult")));
            Assert.That(Many("elo bao nhiêu").Any(t => t.Contains("1040")));
        }

        [Test]
        public void DoesNotRepeatItself_AndVoicesDiffer()
        {
            TalkScene s = Scene();
            var rng = new SeededRandom(9);
            for (int i = 0; i < 6; i++)
            {
                string t = NeighbourTalk.Reply("hôm nay trời đẹp ghê ha", s, rng);
                CollectionAssert.DoesNotContain(s.Recent, t);
                s.Recent.Add(t);
                if (s.Recent.Count > 2) s.Recent.RemoveAt(0);
            }
            string Sample(TownVoice v) => string.Join("|", Many("chào", Scene(v)));
            Assert.AreEqual(5, ((TownVoice[])Enum.GetValues(typeof(TownVoice))).Select(Sample).Distinct().Count());
        }
    }
}
