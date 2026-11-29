using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawFit.Core;
using PawFit.Garden;
using PawFit.Pet;

namespace PawFit.Tests
{
    /// <summary>Điều bé mong nhất hôm nay (Phase 14.5): luật / bộ não AI chọn trong danh sách, luật thực hiện (mong muốn, tự chơi), nhớ khi được chiều.</summary>
    public class DayIntentTests
    {
        private GardenFixture _f;
        private BrainService _brain;
        private WishService _wishes;
        private FakeMind _mind;
        private List<IntentOption> _options;

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _wishes = new WishService(_f.Pets, _f.Health, _f.Time, _f.Bus, new SeededRandom(9), null, null, utc => utc) { CanWalk = () => true };
            _brain = new BrainService(_f.Pets, _f.Time, _f.Bus, utc => utc)
            {
                IntentOptions = () => _options ?? _wishes.DayOptions(),
                RainyDay = () => false,
            };
            _wishes.Leaning = () => _brain.TodayIntent;
            _mind = new FakeMind();
            _options = null;
            _f.Pets.SetNeedForDebug(NeedType.Hygiene, 100f);   // sạch + khỏe: không đòi tắm / ngủ trưa
            _f.Pets.SetNeedForDebug(NeedType.Energy, 100f);
        }

        private BrainData B => _f.Pets.Brain;

        private static IntentOption Opt(WishKind k, int value = -1) =>
            new IntentOption { Kind = (int)k, Value = value, Label = WishService.Label(k, value) };

        private static BrainData Brain(float playful, float brave, float clingy, float greedy, float lazy, float curious)
        {
            var b = new BrainData { Traits = new List<float> { playful, brave, clingy, greedy, 0.5f, curious, lazy } };
            BrainRules.Fix(b);
            return b;
        }

        [Test]
        public void Score_FollowsTraitsWeatherAndYesterday_RankIsStable()
        {
            IntentOption walk = Opt(WishKind.Walk), nap = Opt(WishKind.Nap), cuddle = Opt(WishKind.Cuddle), ball = Opt(WishKind.Toy, (int)ToyKind.Ball);
            BrainData lazy = Brain(0.2f, 0.2f, 0.2f, 0.2f, 0.95f, 0.2f);
            Assert.Greater(DayIntents.Score(nap, lazy, Personality.Moody, false, -1), DayIntents.Score(walk, lazy, Personality.Moody, false, -1),
                           "bé lười: mong ngủ trưa hơn đi dạo");
            BrainData explorer = Brain(0.3f, 0.9f, 0.2f, 0.2f, 0.1f, 0.95f);
            float sunny = DayIntents.Score(walk, explorer, Personality.Moody, false, -1);
            Assert.Greater(sunny, DayIntents.Score(nap, explorer, Personality.Moody, false, -1), "bé tò mò, dạn dĩ: mong đi dạo");
            Assert.Less(DayIntents.Score(walk, explorer, Personality.Moody, true, -1), sunny, "trời mưa: bớt mong đi dạo");
            Assert.Less(DayIntents.Score(walk, explorer, Personality.Moody, false, (int)WishKind.Walk), sunny, "hôm qua mong rồi: hôm nay đổi");
            IntentOption favBall = Opt(WishKind.Toy, (int)ToyKind.Ball);
            favBall.Favorite = true;
            Assert.Greater(DayIntents.Score(favBall, explorer, Personality.Moody, false, -1), DayIntents.Score(ball, explorer, Personality.Moody, false, -1));
            var options = new List<IntentOption> { walk, nap, cuddle, ball, Opt(WishKind.Bath), Opt(WishKind.Treasure), Opt(WishKind.Trick) };
            List<IntentOption> a = DayIntents.Rank(options, explorer, Personality.Moody, false, -1, DayIntents.Seed(7, "2026-11-27"));
            List<IntentOption> b = DayIntents.Rank(options, explorer, Personality.Moody, false, -1, DayIntents.Seed(7, "2026-11-27"));
            Assert.AreEqual(DayIntents.MaxOptions, a.Count, "đưa AI tối đa 5 lựa chọn");
            for (int i = 0; i < a.Count; i++) Assert.AreSame(a[i], b[i], "cùng bé + cùng ngày: xếp y như cũ (mở lại game không đổi)");
            for (int i = 1; i < a.Count; i++) Assert.GreaterOrEqual(a[i - 1].Score, a[i].Score);
        }

        [Test]
        public void NoMind_RulesPickAtOnce_AnnouncesAndFirstWishOfTheDay()
        {
            _options = new List<IntentOption> { Opt(WishKind.Walk), Opt(WishKind.Cuddle) };
            _brain.Update();
            DayIntent it = _brain.TodayIntent;
            Assert.IsNotNull(it, "không có AI: luật chọn ngay");
            Assert.IsFalse(it.FromMind);
            Assert.AreEqual("Hôm nay mình muốn " + it.Label + "!", _brain.TakeLine());
            Assert.AreEqual(it.Reason, _brain.TakeLine(), "rồi nói vì sao (câu mẫu)");
            Assert.IsNull(_brain.TakeLine());
            WishState w = null;
            for (int i = 0; i < 30 && w == null; i++)
            {
                _wishes.Update();
                w = _wishes.Current;
                _f.Time.Advance(TimeSpan.FromMinutes(1));
            }
            Assert.IsNotNull(w);
            Assert.AreEqual(it.Kind, (int)w.Kind, "điều bé đòi đầu tiên trong ngày = điều bé mong nhất");
        }

        [Test]
        public void WithMind_AiChoosesFromList_ReasonInPetsVoice_YesterdayTold()
        {
            _brain.Mind = _mind;
            _options = new List<IntentOption> { Opt(WishKind.Walk), Opt(WishKind.Cuddle), Opt(WishKind.Nap) };
            _mind.Reply = r => r.Kind == (int)MindKind.Intent ? new MindReply { Choice = 1, Reason = "Trời đẹp ghê, mình muốn ở cạnh bạn!" } : null;
            _brain.Update();
            MindRequest req = _mind.Requests.Find(r => r.Kind == (int)MindKind.Intent);
            Assert.IsNotNull(req, "có bộ não AI: nhờ AI chọn");
            Assert.AreEqual(3, req.Options.Count);
            Assert.IsTrue(MindRules.Valid(req, out string why), why);
            DayIntent it = B.Intent;
            Assert.IsTrue(it.FromMind);
            Assert.AreEqual(req.Options[1], it.Label, "AI chọn việc thứ 2 trong danh sách luật đưa");
            Assert.AreEqual("Trời đẹp ghê, mình muốn ở cạnh bạn!", it.Reason);
            Assert.AreEqual(DayIntents.Opening(it.Label), _brain.TakeLine());
            Assert.AreEqual(it.Reason, _brain.TakeLine());
            _f.Time.Advance(TimeSpan.FromDays(1));
            _mind.Requests.Clear();
            _brain.Update();
            req = _mind.Requests.Find(r => r.Kind == (int)MindKind.Intent);
            Assert.IsNotNull(req);
            StringAssert.Contains("Hôm qua bé mong " + it.Label + ", bạn chưa kịp chiều bé", req.DayFacts, "AI biết chuyện hôm qua");
            Assert.AreEqual(it.Kind, B.Intent.PrevKind);
        }

        [Test]
        public void MindBadChoice_Error_OrTimeout_FallsBackToRules()
        {
            _brain.Mind = _mind;
            _options = new List<IntentOption> { Opt(WishKind.Walk), Opt(WishKind.Cuddle) };
            _mind.Reply = r => r.Kind == (int)MindKind.Intent ? new MindReply { Choice = 7 } : null;   // chọn ngoài danh sách
            _brain.Update();
            Assert.IsNotNull(_brain.TodayIntent);
            Assert.IsFalse(B.Intent.FromMind, "AI chọn sai: luật chọn");
            _brain.PlanDayNowForDebug();
            _mind.Reply = null;   // AI im lặng
            _mind.Held.Clear();
            _brain.PlanDayNowForDebug();
            Assert.IsTrue(B.Intent.Pending, "đang chờ AI: chưa nghiêng mong muốn");
            Assert.IsNull(_brain.TodayIntent);
            _f.Time.Advance(TimeSpan.FromMinutes(1));   // FakeMind: chờ tối đa 30 giây
            _brain.Update();
            _brain.Update();
            Assert.IsFalse(B.Intent.Pending, "AI quá giờ: luật chọn");
            Assert.IsNotNull(_brain.TodayIntent);
            Assert.IsFalse(B.Intent.FromMind);
        }

        [Test]
        public void Fulfilled_DirectlyOrByWish_RemembersOnce_RightValueOnly()
        {
            _options = new List<IntentOption> { Opt(WishKind.Walk) };
            float clingy = BrainRules.Trait(B, TraitKind.Clingy);
            _brain.Update();
            Assert.AreEqual((int)WishKind.Walk, _brain.TodayIntent.Kind);
            _brain.TakeLine();
            _brain.TakeLine();
            _f.Bus.Publish(new WalkDone(0, 0));   // dắt bé đi dạo (không cần chờ bong bóng mong muốn)
            Assert.IsTrue(B.Intent.Done);
            Assert.IsNull(_brain.TodayIntent, "đã chiều bé: thôi nghiêng mong muốn");
            Assert.AreEqual(DayIntents.DoneLine, _brain.TakeLine());
            Assert.IsTrue(B.Memories.Exists(m => m.Text == DayIntents.Memory("đi dạo")), "bé nhớ hôm được chiều");
            Assert.Greater(BrainRules.Trait(B, TraitKind.Clingy), clingy);
            int memories = B.Memories.Count;
            _f.Bus.Publish(new WalkDone(0, 0));
            Assert.AreEqual(memories, B.Memories.Count, "chỉ tính 1 lần");

            _f.Time.Advance(TimeSpan.FromDays(1));
            _options = new List<IntentOption> { Opt(WishKind.Fruit, (int)CropKind.Strawberry) };
            _brain.Update();
            Assert.AreEqual((int)WishKind.Fruit, _brain.TodayIntent.Kind);
            _f.Bus.Publish(new FruitEaten(CropKind.Carrot));
            Assert.IsFalse(B.Intent.Done, "thèm dâu tây mà cho cà rốt: chưa đúng");
            _f.Bus.Publish(new WishFulfilled(WishKind.Fruit, (int)CropKind.Strawberry, 5, 1));
            Assert.IsTrue(B.Intent.Done, "hiểu ý bé qua bong bóng mong muốn cũng tính");
        }

        [Test]
        public void EagerSelfPlay_WhenTodayIsBallDay()
        {
            var play = new PlayService(_f.Pets, _f.Health, _f.Evo, _f.Time, _f.Bus);
            foreach (NeedType t in new[] { NeedType.Satiety, NeedType.Hygiene, NeedType.Energy }) _f.Pets.SetNeedForDebug(t, 90f);
            _f.Pets.SetNeedForDebug(NeedType.Mood, 85f);
            Assert.IsFalse(play.WantsSelfPlay(0.3), "đang vui: thường không tự chơi");
            play.Eager = () => true;
            Assert.IsTrue(play.WantsSelfPlay(0.3), "hôm nay mong chơi bóng: vui vẫn tự đẩy bóng chơi, hay chơi gấp đôi");
        }

        [Test]
        public void LocalMind_IntentPromptGrammarAndParse()
        {
            var req = new MindRequest
            {
                Kind = (int)MindKind.Intent,
                Pet = new MindPet { Name = "Kem", Traits = new List<float> { 0.8f, 0.5f, 0.5f, 0.5f, 0.5f, 0.6f, 0.2f } },
                Options = { "đi dạo", "chơi bóng cao su", "ngủ trưa" },
            };
            LlmCall call = MindPrompts.Intent(req);
            StringAssert.Contains("[1-3]", call.Grammar, "chỉ chọn được số trong danh sách");
            StringAssert.Contains("2. chơi bóng cao su", call.User);
            Assert.AreEqual(1, MindPrompts.ParseIntent("Chọn: 2\nVì: Mình muốn chạy nhảy cho đã!", 3, "Kem", out string reason));
            Assert.AreEqual("Mình muốn chạy nhảy cho đã!", reason);
            Assert.AreEqual(-1, MindPrompts.ParseIntent("Chọn: 5\nVì: Vui ghê!", 3, "Kem", out _), "số ngoài danh sách");
            Assert.AreEqual(0, MindPrompts.ParseIntent("Chọn: 1\nVì: I want to walk with you", 3, "Kem", out reason));
            Assert.IsNull(reason, "câu tiếng Anh: bỏ, dùng câu mẫu");
            var llm = new FakeLlm { Answer = c => "Chọn: 3\nVì: Kem buồn ngủ ghê á!" };
            MindReply got = null;
            new LocalMindLink(llm).Think(req, (r, e) => got = r);
            Assert.AreEqual(2, got.Choice);
            Assert.AreEqual(1, llm.Calls.Count, "chọn việc trong ngày: 1 lần nhờ ngắn");
            req.Options.RemoveRange(1, 2);
            Assert.IsFalse(MindRules.Valid(req, out _), "1 lựa chọn thì không cần hỏi");
        }
    }
}
