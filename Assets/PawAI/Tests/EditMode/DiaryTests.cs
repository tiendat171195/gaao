using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Bé "nói" (Brain v2 mốc 4): không còn câu mẫu. Chữ chỉ đến từ câu bộ não LLM viết sẵn;
    /// không có thì bé kêu theo loài với cảm xúc hợp tình huống. Ngủ thì im.</summary>
    public class ChatterTests
    {
        private GardenFixture _f;
        private ChatterService _chat;

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _chat = new ChatterService(_f.Pets, _f.Health, new SeededRandom(4));
            foreach (NeedType t in new[] { NeedType.Satiety, NeedType.Hygiene, NeedType.Energy, NeedType.Mood }) _f.Pets.SetNeedForDebug(t, 90f);
        }

        private VoiceMood Mood(ChatterCue cue)
        {
            PetLine? l = _chat.Say(cue);
            Assert.IsTrue(l.HasValue, cue + ": bé phải phản ứng");
            Assert.IsFalse(l.Value.Spoken, cue + ": không có câu LLM thì không có chữ");
            return l.Value.Mood;
        }

        [Test]
        public void Needs_ComeFirst_AsSounds()
        {
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 10f);
            Assert.AreEqual(VoiceMood.Ask, Mood(ChatterCue.Idle), "đói: meo đòi ăn");
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 90f);
            _f.Pets.SetNeedForDebug(NeedType.Energy, 10f);
            Assert.AreEqual(VoiceMood.Sleepy, Mood(ChatterCue.Tapped), "buồn ngủ: ngáp");
            _f.Pets.SetNeedForDebug(NeedType.Energy, 90f);
            _f.Pets.SetNeedForDebug(NeedType.Hygiene, 10f);
            Assert.AreEqual(VoiceMood.Grumble, Mood(ChatterCue.Idle), "bẩn: càu nhàu");
            _f.Pets.SetNeedForDebug(NeedType.Hygiene, 90f);
            _f.Pets.SetNeglectForDebug(_f.Pets.Config.Health.SickAfterHours + 1);
            Assert.AreEqual(VoiceMood.Sad, Mood(ChatterCue.Idle), "ốm: kêu buồn");
        }

        [Test]
        public void NeverText_WithoutBrainThought()
        {
            foreach (Personality p in Enum.GetValues(typeof(Personality)))
            {
                _f.Pets.Current.Hidden.Personality = p;
                foreach (ChatterCue c in Enum.GetValues(typeof(ChatterCue)))
                {
                    PetLine? l = _chat.Say(c);
                    Assert.IsTrue(l.HasValue, p + " / " + c);
                    Assert.IsNull(l.Value.Text, p + " / " + c + ": không còn câu mẫu");
                    Assert.IsFalse(string.IsNullOrEmpty(PetVoices.Glyph(l.Value.Mood)));
                }
            }
        }

        [Test]
        public void BrainThought_IsSpoken_WithCueMood()
        {
            string next = "Bạn ơi chơi bóng không";
            _chat.BrainLine = cue => next;
            PetLine l = _chat.Say(ChatterCue.Played).Value;
            Assert.AreEqual(next, l.Text);
            Assert.AreEqual(VoiceMood.Happy, l.Mood, "câu nói kèm tiếng kêu vui");
            Assert.IsFalse(_chat.Say(ChatterCue.Played).Value.Spoken, "không lặp câu vừa nói, chỉ kêu");
        }

        [Test]
        public void Wish_Murmurs_SoCloudStaysVisible()
        {
            _chat.Wish = () => new WishState { Kind = WishKind.Fruit, Value = (int)CropKind.Strawberry };
            PetLine l = _chat.Say(ChatterCue.WishMade).Value;
            Assert.IsTrue(l.Quiet, "kêu nhỏ, không che đám mây mong muốn");
            Assert.AreEqual(VoiceMood.Ask, l.Mood);
            Assert.IsNull(l.Text);
        }

        [Test]
        public void Rain_LoverAndHater_SoundDifferent()
        {
            _chat.Weather = () => new WeatherNow { Day = WeatherKind.Showers, Raining = true, Rain01 = 1f, Cloud01 = 1f };
            _f.Pets.Current.Hidden.Personality = Personality.Playful;
            Assert.AreEqual(VoiceMood.Happy, Mood(ChatterCue.Idle), "thích mưa: kêu vui");
            _f.Pets.Current.Hidden.Personality = Personality.Proud;
            Assert.AreEqual(VoiceMood.Grumble, Mood(ChatterCue.Idle), "ghét mưa: càu nhàu");
        }

        [Test]
        public void Sleeping_Silent()
        {
            _f.Pets.SetNeedForDebug(NeedType.Energy, 30f);
            _f.Pets.SetSleeping(true);
            Assert.IsNull(_chat.Say(ChatterCue.Idle));
        }
    }

    /// <summary>Nhật ký của bé (Phase 13.2): đếm việc trong ngày, sang ngày viết trang giọng của bé, trang ngày vắng, giữ 30 trang.</summary>
    public class DiaryTests
    {
        private GardenFixture _f;
        private DiaryService _diary;
        private readonly List<DiaryWritten> _written = new List<DiaryWritten>();

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _diary = new DiaryService(_f.Pets, _f.Time, _f.Bus, utc => utc) { WeatherOf = day => "Mưa phùn" };
            _written.Clear();
            _f.Bus.Subscribe<DiaryWritten>(e => _written.Add(e));
        }

        private void NextDay() => _f.Time.Advance(TimeSpan.FromDays(1));

        [Test]
        public void Compose_TellsTheDay_InPetVoice()
        {
            var d = new DiaryDay { Day = "2026-11-26", Feeds = 3, FavoriteFruit = true, Baths = 1, Cuddles = 5, Walks = 1, Wishes = 2, Gifts = 1, LevelUp = 2 };
            d.Places.Add(2);
            d.Friends.Add("Vịt Con");
            d.Learned.Add((int)TrickKind.Sit);
            string t = DiaryService.Compose(d, "Kem", Personality.Playful, "Mưa phùn");
            StringAssert.StartsWith("Hôm nay mưa phùn.", t);
            StringAssert.Contains("Bạn cho Kem ăn 3 bữa, có cả loại quả Kem mê nhất!", t);
            StringAssert.Contains("Kem được tắm thơm tho và được vuốt ve thật nhiều.", t);
            StringAssert.Contains("Hai bạn đi dạo ở Hồ Sương, Kem kết bạn với Vịt Con.", t);
            StringAssert.Contains("Kem học được trò Ngồi!", t);
            StringAssert.Contains("Bạn hiểu ý Kem 2 lần.", t);
            StringAssert.Contains("Thân thiết", t);
            StringAssert.EndsWith("Mai mình chơi tiếp nha!", t);
            string proud = DiaryService.Compose(new DiaryDay { Feeds = 1 }, "Kem", Personality.Proud, "Nắng đẹp");
            StringAssert.StartsWith("Trời nắng đẹp.", proud);
            StringAssert.EndsWith("Hừm, hôm nay cũng tạm được đó.", proud);
        }

        [Test]
        public void Compose_NothingTogether_PetWaited()
        {
            string t = DiaryService.Compose(new DiaryDay(), "Kem", Personality.Shy, null);
            StringAssert.Contains("chờ bạn", t);
            StringAssert.Contains("ghé", DiaryService.ComposeMissed(4, "Kem"));
        }

        [Test]
        public void Day_CountedFromRealCare_WrittenNextDayOnce()
        {
            Assert.AreEqual(0, _diary.Entries.Count);
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 10f);
            _f.Care.Feed();
            _f.Care.Bathe();
            _f.Bus.Publish(new WalkDone(0, 3));
            NextDay();
            Assert.AreEqual(1, _diary.Entries.Count);
            DiaryEntry e = _diary.Latest;
            Assert.AreEqual("2026-11-26", e.Day);
            StringAssert.Contains("ăn 1 bữa", e.Text);
            StringAssert.Contains("tắm", e.Text);
            StringAssert.Contains("Đồi Cỏ Gió", e.Text);
            Assert.AreEqual(1, _written.Count);
            Assert.AreEqual(1, _diary.Entries.Count, "hỏi lại không viết thêm");
            Assert.IsTrue(_diary.HasUnread);
            _diary.MarkRead();
            Assert.IsFalse(_diary.HasUnread);
            Assert.AreEqual("Thứ năm 26/11", DiaryService.DayTitle(e.Day));
        }

        [Test]
        public void Absence_ExtraPageForMissedDays()
        {
            Assert.AreEqual(0, _diary.Entries.Count);   // mở trang đếm hôm nay
            _f.Time.Advance(TimeSpan.FromDays(4));
            IReadOnlyList<DiaryEntry> pages = _diary.Entries;
            Assert.AreEqual(2, pages.Count);
            StringAssert.Contains("chờ", pages[1].Text);
            Assert.AreEqual("2026-11-29", pages[1].Day, "trang ngày vắng ghi hôm qua");
        }

        [Test]
        public void Keeps30Pages()
        {
            for (int i = 0; i < 40; i++)
            {
                Assert.IsNotNull(_diary.Entries);
                _f.Bus.Publish(new WishFulfilled(WishKind.Cuddle, -1, 5, i + 1));
                _f.Time.Advance(TimeSpan.FromHours(24));
            }
            Assert.AreEqual(DiaryService.MaxPages, _diary.Entries.Count);
        }

        [Test]
        public void Diary_SavedWithPet()
        {
            _f.Bus.Publish(new TreasureDug(DigPrize.Coins));
            var again = new GardenFixture(save: _f.Save, time: _f.Time);
            Assert.AreEqual(1, again.Pets.Bond.DiaryToday.Treasures);
            var diary2 = new DiaryService(again.Pets, again.Time, again.Bus, utc => utc);
            again.Time.Advance(TimeSpan.FromDays(1));
            StringAssert.Contains("kho báu", diary2.Latest.Text);
        }
    }
}
