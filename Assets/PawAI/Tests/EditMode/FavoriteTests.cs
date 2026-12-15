using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Brain thêm 3: bé tự chọn chỗ yêu thích + trò mê nhất từ những lần vui, rồi hay quay lại đó.</summary>
    public class FavoriteRulesTests
    {
        [Test]
        public void HappyMomentsInOnePlace_BecomeFavorite_FadeWhenForgotten()
        {
            var r = new RecallData();
            var a = new Vector2(3f, 2f);
            Assert.IsNull(FavoriteRules.Learn(r, a, 0.8f, "được bạn vuốt ve", "d1"));
            Assert.IsNull(FavoriteRules.Learn(r, a + new Vector2(0.5f, 0f), 0.8f, "chơi với bạn", "d1"));
            Assert.IsNull(FavoriteRules.Learn(r, new Vector2(-6f, -4f), 0.9f, "được ăn món khoái", "d1"), "chỗ khác là chỗ riêng");
            PlaceMemory fav = FavoriteRules.Learn(r, a, 0.8f, "chơi với bạn", "d1");
            Assert.IsNotNull(fav, "vui vài lần ở cùng 1 chỗ: thành chỗ yêu thích");
            Assert.AreSame(fav, FavoriteRules.Favorite(r));
            Assert.AreEqual("chơi với bạn", fav.Moment);
            Assert.Less(Vector2.Distance(new Vector2(fav.X, fav.Y), a), 0.5f);
            Assert.AreEqual(2, r.Places.Count);
            Assert.IsNull(FavoriteRules.Learn(r, a, 0.8f, null, "d1"), "đã chọn rồi thì không báo lại");
            FavoriteRules.Decay(r, 14);
            Assert.IsNull(FavoriteRules.Favorite(r), "lâu không vui ở đó thì nhạt dần");
        }

        [Test]
        public void PlacesCapped_WeakestForgotten()
        {
            var r = new RecallData();
            for (int i = 0; i < 10; i++) FavoriteRules.Learn(r, new Vector2(i * 4f, 0f), 0.1f + i * 0.05f, null, "d1");
            Assert.AreEqual(FavoriteRules.MaxPlaces, r.Places.Count);
            Assert.IsFalse(r.Places.Any(p => p.X < 1f), "chỗ nhạt nhất quên trước");
        }

        [Test]
        public void FavoriteToy_NeedsSeveralHappyTimes()
        {
            var r = new RecallData();
            Assert.AreEqual(-1, FavoriteRules.FavoriteToy(r));
            for (int i = 0; i < 2; i++) RecallRules.Learn(r, FavoriteRules.ToyKey((int)PlayKind.Butterfly), 0.8f, "d1");
            Assert.AreEqual(-1, FavoriteRules.FavoriteToy(r), "chơi 2 lần chưa đủ biết mê");
            for (int i = 0; i < 3; i++) RecallRules.Learn(r, FavoriteRules.ToyKey((int)PlayKind.Butterfly), 0.8f, "d1");
            for (int i = 0; i < 5; i++) RecallRules.Learn(r, FavoriteRules.ToyKey((int)PlayKind.Fetch), 0.4f, "d1");
            Assert.AreEqual((int)PlayKind.Butterfly, FavoriteRules.FavoriteToy(r));
            StringAssert.Contains("đuổi bướm", FavoriteRules.ToyFacts((int)PlayKind.Butterfly));
            Assert.IsTrue(FavoriteRules.IsBall((int)PlayKind.SelfPlay));
            StringAssert.Contains("bờ hồ nước", FavoriteRules.PlaceName((int)ZoneType.Pond, false));
            StringAssert.Contains("gốc cây", FavoriteRules.PlaceName(0, true));
        }

        [Test]
        public void FavoriteSpot_PullsPetBack()
        {
            var r = new RecallData();
            var ctx = new DriveContext { Satiety = 90, Energy = 90, Hygiene = 90, Mood = 80, Hour = 15, SinceMealMin = -1, SinceBathMin = -1, SincePlayMin = -1 };
            Assert.AreEqual(0f, Score(r, ctx));
            for (int i = 0; i < 6; i++) FavoriteRules.Learn(r, new Vector2(1f, 1f), 0.9f, null, "d1");
            Assert.Greater(Score(r, ctx), 0.12f);
        }

        private static float Score(RecallData r, DriveContext ctx) =>
            RecallRules.Score(r, ctx, null, new DateTime(2026, 12, 15, 8, 0, 0, DateTimeKind.Utc)).Where(s => s.Drive == PetDrive.FavSpot).Sum(s => s.Score);
    }

    public class FavoriteInstinctTests
    {
        private GardenFixture _f;
        private InstinctService _in;
        private readonly List<string> _facts = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _in = new InstinctService(_f.Pets, _f.Time, _f.Bus, _f.Layout, new SeededRandom(7), utc => utc)
            {
                SayMoment = (facts, mood) => { _facts.Add(facts); return true; },
            };
            _in.Config.LineGapSeconds = 0f;
            _facts.Clear();
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 90f);
            _f.Pets.SetNeedForDebug(NeedType.Energy, 90f);
            _f.Pets.SetNeedForDebug(NeedType.Hygiene, 90f);
            _f.Pets.SetNeedForDebug(NeedType.Mood, 80f);
        }

        [Test]
        public void PlayingInOneCorner_BecomesFavoriteSpot_PetGoesBack_TellsWhy()
        {
            GardenZone pond = _f.Layout.Get(ZoneType.Pond);
            Vector2 corner = pond.UsePoint + new Vector2(0.3f, 0.3f);
            for (int i = 0; i < 6; i++)
            {
                _in.Choose(corner);
                _f.Bus.Publish(new PlayDone(PlayKind.Fetch));
                _f.Time.Advance(TimeSpan.FromMinutes(3));
            }
            PlaceMemory fav = _in.FavoritePlace;
            Assert.IsNotNull(fav, "chơi với bạn mãi ở bờ hồ: bé chọn chỗ đó");
            Assert.AreEqual("bờ hồ nước", _in.PlaceName(fav));
            Assert.IsTrue(_f.Pets.Brain.Memories.Exists(m => m.Text.Contains("bờ hồ nước làm chỗ yêu thích")), "bé nhớ (kể lại được)");
            CollectionAssert.Contains(_in.FavoriteLikes(), "bờ hồ nước");
            // bé đi chỗ khác chơi, rảnh là hay quay lại chỗ yêu thích
            Vector2 far = _f.Layout.Get(ZoneType.Bed).UsePoint;
            InstinctChoice back = null;
            for (int i = 0; i < 300 && back == null; i++)
            {
                _f.Time.Advance(TimeSpan.FromMinutes(2));
                InstinctChoice c = _in.Choose(far);
                if (c?.Drive == PetDrive.FavSpot) back = c;
            }
            Assert.IsNotNull(back, "rảnh thì quay lại chỗ yêu thích");
            Assert.Less(Vector2.Distance(back.Target.Value, new Vector2(fav.X, fav.Y)), 1.5f);
            Assert.IsTrue(_facts.Any(f => f.Contains("bờ hồ nước") && f.Contains("chơi với bạn")), "LLM biết vì sao bé thích chỗ này");
        }

        [Test]
        public void ChasingButterfliesOften_BecomesFavoriteToy_SaidOnce()
        {
            for (int i = 0; i < 5; i++)
            {
                _f.Bus.Publish(new PlayDone(PlayKind.Butterfly));
                _f.Time.Advance(TimeSpan.FromMinutes(5));
            }
            Assert.AreEqual((int)PlayKind.Butterfly, _in.FavoriteToy);
            Assert.AreEqual(1, _facts.Count(f => f.Contains("đuổi bướm")), "nhận ra 1 lần thì nói 1 lần");
            Assert.IsTrue(_f.Pets.Brain.Memories.Exists(m => m.Text.Contains("mê đuổi bướm")));
            _f.Bus.Publish(new PlayDone(PlayKind.Butterfly));
            Assert.AreEqual(1, _facts.Count(f => f.Contains("đuổi bướm")));
        }
    }
}
