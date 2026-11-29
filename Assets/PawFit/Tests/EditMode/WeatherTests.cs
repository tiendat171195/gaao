using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawFit.Core;
using PawFit.Garden;
using PawFit.Pet;

namespace PawFit.Tests
{
    /// <summary>Thời tiết theo ngày (Phase 13.3): cố định theo ngày + người chơi, giờ mưa, cầu vồng, mưa tưới vườn rau, bé thích / ghét mưa.</summary>
    public class WeatherTests
    {
        private GardenFixture _f;
        private readonly List<WeatherChanged> _changes = new List<WeatherChanged>();

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _changes.Clear();
            _f.Bus.Subscribe<WeatherChanged>(e => _changes.Add(e));
        }

        private WeatherService Make(uint salt, WeatherConfig cfg = null) =>
            new WeatherService(_f.Time, utc => utc, () => salt, _f.Bus, cfg, _f.Pets);

        /// <summary>Tìm 1 người chơi (salt) mà hôm nay (ngày của T0) mưa ban ngày sau 8 giờ sáng, tạnh trước 17 giờ.</summary>
        private uint RainySalt(out WeatherDay day)
        {
            for (uint s = 1; s < 5000; s++)
            {
                day = Make(s).DayOf(GardenFixture.T0.Date);
                if (day.Rainy && day.RainFrom > 8.6f && day.RainTo < 16.8f) return s;
            }
            throw new Exception("không tìm được ngày mưa");
        }

        private WeatherService RainyToday(out WeatherDay day) => Make(RainySalt(out day));

        private void At(double hourOfDay) => _f.Time.UtcNow = GardenFixture.T0.Date.AddHours(hourOfDay);

        [Test]
        public void SameDaySamePlayer_SameWeather_RoughlyByWeights()
        {
            WeatherService a = Make(7), b = Make(7);
            var count = new int[4];
            for (int i = 0; i < 400; i++)
            {
                DateTime d = new DateTime(2026, 1, 1).AddDays(i);
                WeatherDay x = a.DayOf(d), y = b.DayOf(d);
                Assert.AreEqual(x.Kind, y.Kind);
                Assert.AreEqual(x.RainFrom, y.RainFrom);
                count[(int)x.Kind]++;
                if (!x.Rainy) continue;
                Assert.That(x.Kind == WeatherKind.Drizzle || x.Kind == WeatherKind.Showers);
                Assert.That(x.RainFrom, Is.InRange(a.Config.RainEarliest, a.Config.RainLatest));
                float len = x.RainTo - x.RainFrom;
                Assert.That(len, Is.InRange(0.5f, a.Config.DrizzleMaxHours + 0.01f));
            }
            Assert.That(count[0], Is.InRange(140, 220), "nắng ~45%");
            Assert.That(count[2] + count[3], Is.InRange(80, 160), "mưa ~30%");
            int diff = 0;
            WeatherService other = Make(99991);
            for (int i = 0; i < 60; i++)
                if (other.DayOf(new DateTime(2026, 1, 1).AddDays(i)).Kind != a.DayOf(new DateTime(2026, 1, 1).AddDays(i)).Kind) diff++;
            Assert.Greater(diff, 15, "người chơi khác thì trời khác");
        }

        [Test]
        public void At_RainWindow_ThenRainbowInDaytime()
        {
            WeatherService w = Make(1);
            var d = new WeatherDay { Kind = WeatherKind.Showers, RainFrom = 10f, RainTo = 12f };
            Assert.IsFalse(w.At(9f, d).Raining);
            Assert.Greater(w.At(9.5f, d).Cloud01, w.At(8f, d).Cloud01, "mây kéo tới trước cơn mưa");
            WeatherNow rain = w.At(11f, d);
            Assert.IsTrue(rain.Raining);
            Assert.AreEqual(1f, rain.Rain01);
            Assert.IsTrue(w.At(12.5f, d).Rainbow, "tạnh mưa ban ngày: cầu vồng");
            Assert.IsFalse(w.At(13.5f, d).Rainbow);
            var evening = new WeatherDay { Kind = WeatherKind.Drizzle, RainFrom = 17f, RainTo = 19.5f };
            Assert.AreEqual(0.45f, w.At(18f, evening).Rain01, 1e-4f, "mưa phùn nhẹ hơn");
            Assert.IsFalse(w.At(19.8f, evening).Rainbow, "tạnh lúc tối: không có cầu vồng");
            StringAssert.Contains("Nắng", WeatherService.Name(WeatherKind.Sunny));
        }

        [Test]
        public void Update_RainStartsStopsRainbow_Remembered()
        {
            WeatherService w = RainyToday(out WeatherDay day);
            At(day.RainFrom - 0.1);
            Assert.IsTrue(w.Update(), "lần đầu: báo trời hiện tại");
            Assert.IsFalse(_changes[0].Now.Raining);
            At(day.RainFrom + 0.05);
            Assert.IsTrue(w.Update());
            Assert.IsTrue(_changes[_changes.Count - 1].RainStarted);
            Assert.IsFalse(w.Update(), "đang mưa tiếp: không báo lại");
            At(day.RainTo + 0.05);
            Assert.IsTrue(w.Update());
            WeatherChanged last = _changes[_changes.Count - 1];
            Assert.IsTrue(last.RainStopped);
            Assert.IsTrue(last.RainbowStarted);
            var kinds = new List<MemoryKind>();
            foreach (MemoryEntry m in _f.Pets.Bond.Memories) kinds.Add(m.Kind);
            CollectionAssert.Contains(kinds, MemoryKind.FirstRain);
            CollectionAssert.Contains(kinds, MemoryKind.Rainbow);
            StringAssert.Contains("giờ", w.Forecast);
        }

        [TestCase(Personality.Playful, 1)]
        [TestCase(Personality.Proud, -1)]
        [TestCase(Personality.Shy, 0)]
        public void RainStarts_LoverHappy_HaterALittleSad(Personality personality, int taste)
        {
            WeatherService w = RainyToday(out WeatherDay day);
            Assert.AreEqual(taste, WeatherService.RainTaste(personality));
            _f.Pets.Current.Hidden.Personality = personality;
            At(day.RainFrom - 0.1);
            w.Update();
            _f.Pets.SetNeedForDebug(NeedType.Mood, 50f);
            At(day.RainFrom + 0.05);
            w.Update();
            float want = taste > 0 ? 50f + w.Config.RainLoverMood : taste < 0 ? 50f - w.Config.RainHaterMood : 50f;
            Assert.AreEqual(want, _f.Pets.Current.Needs.Mood, 1f);   // vui tự hao chút trong 9 phút
        }

        [Test]
        public void Rain_WatersTheFarm_WithoutSavingEverySecond()
        {
            var farm = new FarmService(_f.Pets, _f.Care, _f.Time, _f.Bus, new TestWallet());
            WeatherService w = RainyToday(out WeatherDay day);
            w.Farm = farm;
            At(day.RainFrom - 2.5);
            farm.AddSeedsForDebug(2);
            Assert.AreEqual(FarmResult.Ok, farm.Plant(0, CropKind.Pumpkin));   // bí ngô lớn 10 giờ: chưa chín trong lúc test
            At(day.RainFrom - 0.1);
            Assert.IsFalse(farm.IsWet(0), "tưới lúc gieo đã khô");
            At(day.RainFrom + 0.05);
            int changes = 0;
            _f.Bus.Subscribe<FarmChanged>(e => changes++);
            w.Update();
            Assert.IsTrue(farm.IsWet(0), "trời mưa: đất ướt");
            int after = changes;
            for (int s = 0; s < 60; s++)
            {
                _f.Time.UtcNow = _f.Time.UtcNow.AddSeconds(1);
                w.Update();
            }
            Assert.LessOrEqual(changes - after, 1, "mưa cả phút: không lưu file mỗi giây");
        }

        [Test]
        public void Rain_WhileAway_SoilStillWetAfter()
        {
            var farm = new FarmService(_f.Pets, _f.Care, _f.Time, _f.Bus, new TestWallet());
            WeatherService w = RainyToday(out WeatherDay day);
            w.Farm = farm;
            At(day.RainFrom - 2.5);
            farm.AddSeedsForDebug(2);
            Assert.AreEqual(FarmResult.Ok, farm.Plant(0, CropKind.Pumpkin));   // bí ngô lớn 10 giờ: chưa chín trong lúc test
            At(day.RainTo + 0.5);   // mở game lại sau khi mưa đã tạnh
            Assert.IsFalse(farm.IsWet(0), "tưới lúc gieo đã khô");
            w.Update();
            Assert.IsTrue(farm.IsWet(0), "mưa lúc vắng: đất còn ướt sau giờ tạnh");
        }

        [Test]
        public void Forced_ForDebug()
        {
            WeatherService w = Make(3);
            w.ForcedForDebug = WeatherKind.Showers;
            Assert.IsTrue(w.Now.Raining);
            w.ForcedForDebug = WeatherKind.Sunny;
            Assert.IsFalse(w.Now.Raining);
            w.RainbowForDebug = true;
            Assert.IsTrue(w.Now.Rainbow);
            Assert.AreEqual("Nắng đẹp", w.Forecast);
        }
    }
}
