using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// "Dạo cùng bé" mốc 6: ngồi nghỉ (bé ngồi thêm khi đang trò chuyện), ảnh đẹp nhất của chuyến, bưu thiếp (bé viết 1 câu, album
    /// mới nhất trước, ảnh không còn dùng thì dọn).
    /// </summary>
    public class WalkPostcardRulesTests
    {
        [Test]
        public void PhotoScore_RareBeatsBigBeatsSmall_FreshBeatsSeen()
        {
            WalkMoment rare = Enumerable.Range(0, WalkCatalog.Moments.Length).Select(i => (WalkMoment)i).First(m => WalkCatalog.Moment((int)m).Rare);
            WalkMoment big = Enumerable.Range(0, WalkCatalog.Moments.Length).Select(i => (WalkMoment)i)
                                       .First(m => !WalkCatalog.Moment((int)m).Rare && WalkCatalog.Moment((int)m).Big);
            WalkMoment small = Enumerable.Range(0, WalkCatalog.Moments.Length).Select(i => (WalkMoment)i)
                                         .First(m => !WalkCatalog.Moment((int)m).Rare && !WalkCatalog.Moment((int)m).Big);
            Assert.Greater(WalkMind.PhotoScore((int)rare, false), WalkMind.PhotoScore((int)big, true));
            Assert.Greater(WalkMind.PhotoScore((int)big, true), WalkMind.PhotoScore((int)big, false));
            Assert.Greater(WalkMind.PhotoScore((int)big, false), WalkMind.PhotoScore((int)small, true));
            Assert.Greater(WalkMind.PhotoScore((int)small, true), WalkMind.PhotoScore((int)small, false));
            Assert.AreEqual(0, WalkMind.PhotoScore(-1, false), "không có gì thì không tự chụp");
            Assert.Greater(WalkMind.PhotoScore(-1, false, true), 0, "tới góc bé thích thì chụp");
            Assert.Greater(WalkMind.ManualPhoto, WalkMind.PhotoScore((int)rare, true), "ảnh bạn tự chụp luôn thắng");
        }

        [Test]
        public void PostcardFacts_InstructionFirst_FitsTheBrain()
        {
            var card = new WalkPostcard { Day = "2026-12-15", Hour = 17, Route = 0, Moment = 0, Keepsake = 0, Rain = true };
            var moments = new List<int>();
            for (int i = 0; i < WalkCatalog.Moments.Length; i++) moments.Add(i);
            string f = WalkMind.PostcardFacts(card, moments, new List<int> { 0, 1, 2, 3 }, rested: true);
            StringAssert.StartsWith("Bé viết lên bưu thiếp", f, "lời dặn đứng đầu: cắt bớt chuyện cũng không mất");
            StringAssert.Contains(WalkCatalog.RouteName(0), f);
            StringAssert.Contains("mưa", f);
            StringAssert.Contains("ngồi nghỉ", f);
            StringAssert.Contains(WalkCatalog.KeepsakeName(0), f);
            Assert.LessOrEqual(moments.Count(m => f.Contains(WalkCatalog.MomentName(m))), 3, "tối đa 3 khoảnh khắc");
            Assert.IsTrue(f.Contains(WalkCatalog.MomentName(0)), "khoảnh khắc của tấm thiếp đứng đầu");
        }

        [Test]
        public void Stamp_DayTimeRouteSky()
        {
            var card = new WalkPostcard { Day = "2026-12-05", Hour = 6, Route = 0, Weather = (int)WeatherKind.Sunny };
            string s = WalkMind.PostcardStamp(card);
            StringAssert.StartsWith("05/12 · ", s);
            StringAssert.Contains(WalkCatalog.RouteName(0), s);
            StringAssert.EndsWith("trời nắng", s);
            card.Rain = true;
            StringAssert.EndsWith("mưa lất phất", WalkMind.PostcardStamp(card));
            Assert.AreEqual("", WalkMind.PostcardStamp(null));
        }

        [Test]
        public void CleanCaption_ShortAndPlain()
        {
            Assert.IsNull(WalkMind.CleanCaption("   "));
            string c = WalkMind.CleanCaption("**Hôm nay** " + new string('a', 400));
            Assert.IsNotNull(c);
            Assert.LessOrEqual(c.Length, WalkMind.CaptionChars + 1, "cắt gọn (thêm dấu …)");
            StringAssert.DoesNotContain("*", c);
        }

        [Test]
        public void Runner_StayKeepsThePetSeated_WhileChatting()
        {
            var r = new WalkRunner(WalkMap.For(WalkRoute.HillsAndStream), new WalkRunnerConfig { Seed = 4, StopsMin = 0, StopsMax = 0, RestMax = 20f });
            const float dt = 1f / 30f;
            for (int i = 0; i < 30 * 900 && r.Phase != WalkPhase.Resting; i++)
            {
                r.Tick(dt);
                if (r.NearRest != null && !r.RestingOrGoing)
                {
                    Assert.IsTrue(r.Rest());
                    Assert.IsTrue(r.RestingOrGoing, "đang đi tới ghế");
                }
            }
            Assert.AreEqual(WalkPhase.Resting, r.Phase);
            for (int i = 0; i < 30 * 60; i++)
            {
                r.Tick(dt);
                r.Stay();
            }
            Assert.AreEqual(WalkPhase.Resting, r.Phase, "đang trò chuyện: bé ngồi thêm");
            for (int i = 0; i < 30 * 15 && r.Phase == WalkPhase.Resting; i++) r.Tick(dt);
            Assert.AreNotEqual(WalkPhase.Resting, r.Phase, "thôi trò chuyện: bé đứng dậy đi tiếp");
            Assert.IsFalse(r.RestingOrGoing);
        }
    }

    public class WalkPostcardServiceTests
    {
        private GardenFixture _f;
        private WalkService _walks;
        private BrainService _brain;
        private FakeMind _mind;
        private readonly List<PetLine> _said = new List<PetLine>();

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _walks = new WalkService(_f.Pets, _f.Evo, _f.Health, _f.Time, _f.Bus, toLocal: utc => utc);
            _brain = new BrainService(_f.Pets, _f.Time, _f.Bus, utc => utc) { Roll = () => 0.5 };
            _mind = new FakeMind();
            _brain.Mind = _mind;
            _said.Clear();
            _f.Bus.Subscribe<PetAnswered>(e => _said.Add(e.Line));
            _f.Pets.SetNeedForDebug(NeedType.Energy, 90f);
        }

        private WalkResult Walk(string photo, bool rested = false, params WalkMoment[] moments)
        {
            var t = new WalkTrip { Minutes = 5f, Photo = photo, Rested = rested };
            foreach (WalkMoment m in moments) t.Moments.Add((int)m);
            t.Critters.Add((int)WalkCritter.Frog);
            WalkResult r = _walks.Finish(t);
            _f.Time.Advance(System.TimeSpan.FromHours(3));
            return r;
        }

        [Test]
        public void Finish_KeepsWhatThePostcardTells()
        {
            WalkResult r = Walk("a.jpg", true, WalkMoment.FrogJump);
            Assert.IsTrue(r.Rested);
            CollectionAssert.AreEqual(new[] { (int)WalkMoment.FrogJump }, r.Moments);
            CollectionAssert.AreEqual(new[] { (int)WalkCritter.Frog }, r.Critters);
            Assert.AreEqual("a.jpg", r.Postcard.Photo);
            string f = _walks.PostcardFacts(r);
            StringAssert.Contains("ngồi nghỉ", f);
            StringAssert.Contains(WalkCatalog.CritterName((int)WalkCritter.Frog), f);
        }

        [Test]
        public void Caption_SetOnce_OnlyOnOwnPostcard()
        {
            WalkResult r = Walk("a.jpg");
            Assert.IsFalse(_walks.SetCaption(new WalkPostcard(), "Vui ghê"), "bưu thiếp lạ");
            Assert.IsFalse(_walks.SetCaption(r.Postcard, "  "));
            Assert.IsTrue(_walks.SetCaption(r.Postcard, "Hôm nay mình thấy ếch nhảy!"));
            Assert.AreEqual("Hôm nay mình thấy ếch nhảy!", r.Postcard.Caption);
            Assert.IsFalse(_walks.SetCaption(r.Postcard, "Câu khác"), "đã viết rồi thì giữ");
            Assert.AreEqual("Hôm nay mình thấy ếch nhảy!", r.Postcard.Caption);
        }

        [Test]
        public void Album_NewestFirst_PhotosInUseForCleanup()
        {
            WalkResult a = Walk("a.jpg"), b = Walk(null), c = Walk("c.jpg");
            List<WalkPostcard> album = _walks.Album();
            Assert.AreEqual(3, album.Count);
            Assert.AreSame(c.Postcard, album[0]);
            Assert.AreSame(a.Postcard, album[2]);
            HashSet<string> used = _walks.PhotosInUse();
            CollectionAssert.AreEquivalent(new[] { "a.jpg", "c.jpg" }, used);
        }

        [Test]
        public void AskWrite_AnswerGoesToThePostcard_NotSpokenAloud()
        {
            WalkResult r = Walk("a.jpg", false, WalkMoment.FrogJump);
            _mind.Reply = q => new MindReply { Answer = "Bạn ơi, chú ếch nhảy cao ghê!" };
            string got = null;
            Assert.IsTrue(_brain.AskWrite(_walks.PostcardFacts(r), t => got = t));
            Assert.AreEqual((int)MindKind.Say, _mind.Requests.Last().Kind);
            Assert.IsNotNull(got);
            Assert.IsTrue(_walks.SetCaption(r.Postcard, got));
            Assert.AreEqual(0, _said.Count, "câu viết lên thiệp, bé không nói ra");
            Assert.IsFalse(_brain.AskWrite("", t => { }), "không có chuyện thì không xin");
            Assert.IsFalse(_brain.AskWrite("chuyện", null));
            _mind.Available = false;
            Assert.IsFalse(_brain.AskWrite("chuyện", t => { }), "chưa có bộ não AI");
        }

        [Test]
        public void NoteSaid_PutsThePetsQuestionInTheChat()
        {
            int before = _f.Pets.Brain.Chat?.Count ?? 0;
            _brain.NoteSaid(PetLine.Words("Bạn có mệt không?", VoiceMood.Ask));
            Assert.AreEqual(before + 1, _f.Pets.Brain.Chat.Count);
            Assert.AreEqual("Bạn có mệt không?", _f.Pets.Brain.Chat.Last().Text);
            _brain.NoteSaid(PetLine.Sound(VoiceMood.Happy));
            Assert.AreEqual(before + 1, _f.Pets.Brain.Chat.Count, "chỉ kêu thì không ghi");
        }
    }
}
