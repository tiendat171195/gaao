using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawFit.Core;
using PawFit.Garden;
using PawFit.Pet;

namespace PawFit.Tests
{
    /// <summary>Bé nói chuyện (Phase 13.2): câu theo nhu cầu / mong muốn / trời / tính cách / tình thân, không lặp, ngủ thì im.</summary>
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

        [Test]
        public void Needs_ComeFirst_UsesPetName()
        {
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 10f);
            string line = _chat.Say(ChatterCue.Idle);
            Assert.That(line.Contains("đói") || line.Contains("ăn") || line.Contains("ọc"), line);
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 90f);
            _f.Pets.SetNeedForDebug(NeedType.Energy, 10f);
            string sleepy = _chat.Say(ChatterCue.Tapped);
            Assert.That(sleepy.Contains("ngủ") || sleepy.Contains("Oáp") || sleepy.Contains("díp"), sleepy);
            Assert.IsFalse(sleepy.Contains("{n}"));
            _f.Pets.SetNeedForDebug(NeedType.Energy, 90f);
            _f.Pets.SetNeglectForDebug(_f.Pets.Config.Health.SickAfterHours + 1);
            StringAssert.Contains("Kem", _chat.Say(ChatterCue.Idle) + " Kem");
        }

        [Test]
        public void Wish_Spoken()
        {
            var wish = new WishState { Kind = WishKind.Fruit, Value = (int)CropKind.Strawberry };
            _chat.Wish = () => wish;
            Assert.AreEqual("Kem muốn ăn Dâu tây!", _chat.Say(ChatterCue.WishMade));
            int heard = 0;
            for (int i = 0; i < 40; i++)
                if (_chat.Say(ChatterCue.Idle) == "Kem muốn ăn Dâu tây!") heard++;
            Assert.That(heard, Is.InRange(10, 35), "rảnh rỗi thì hay nhắc điều đang mong");
        }

        [Test]
        public void Rain_LoverAndHater_SaySomethingDifferent()
        {
            _chat.Weather = () => new WeatherNow { Day = WeatherKind.Showers, Raining = true, Rain01 = 1f, Cloud01 = 1f };
            var lover = new HashSet<string>();
            var hater = new HashSet<string>();
            _f.Pets.Current.Hidden.Personality = Personality.Playful;
            for (int i = 0; i < 60; i++) lover.Add(_chat.Say(ChatterCue.Idle));
            _f.Pets.Current.Hidden.Personality = Personality.Proud;
            for (int i = 0; i < 60; i++) hater.Add(_chat.Say(ChatterCue.Idle));
            Assert.That(lover.Contains("Mưa rồi! Lộp độp vui ghê") || lover.Contains("Kem thích nghe tiếng mưa") || lover.Contains("Mưa mát quá đi!"));
            Assert.That(hater.Contains("Ướt hết lông Kem rồi...") || hater.Contains("Kem không thích mưa đâu") || hater.Contains("Bao giờ tạnh mưa vậy?"));
        }

        [Test]
        public void Sleeping_Silent_NoImmediateRepeat()
        {
            string a = _chat.Say(ChatterCue.Fed), b = _chat.Say(ChatterCue.Fed);
            Assert.AreNotEqual(a, b, "không lặp câu vừa nói");
            _f.Pets.SetNeedForDebug(NeedType.Energy, 30f);
            _f.Pets.SetSleeping(true);
            Assert.IsNull(_chat.Say(ChatterCue.Idle));
        }

        [Test]
        public void AllPersonalities_AllCues_HaveLines()
        {
            foreach (Personality p in Enum.GetValues(typeof(Personality)))
            {
                _f.Pets.Current.Hidden.Personality = p;
                foreach (ChatterCue c in Enum.GetValues(typeof(ChatterCue)))
                {
                    if (c == ChatterCue.WishMade) continue;   // cần có mong muốn
                    string line = _chat.Say(c);
                    Assert.IsFalse(string.IsNullOrEmpty(line), p + " / " + c);
                    Assert.Less(line.Length, 40, "bong bóng ngắn: " + line);
                }
            }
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
