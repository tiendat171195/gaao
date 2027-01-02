using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// "Dạo cùng bé" làm lại từ đầu (mốc 1): dữ liệu mới, về nhà cộng gì, chuyến đầu trong ngày, kỷ niệm, bưu thiếp, file cũ,
    /// bé mất thì về 0. Không có Coin, không có cách nào thua.
    /// </summary>
    public class WalkTests
    {
        private GardenFixture _f;
        private WalkService _walks;
        private readonly List<WalkDone> _done = new List<WalkDone>();

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _walks = new WalkService(_f.Pets, _f.Evo, _f.Health, _f.Time, _f.Bus, toLocal: utc => utc);
            _done.Clear();
            _f.Bus.Subscribe<WalkDone>(e => _done.Add(e));
            _f.Pets.SetNeedForDebug(NeedType.Mood, 40f);
            _f.Pets.SetNeedForDebug(NeedType.Energy, 80f);
        }

        private static WalkTrip Trip(float minutes, params WalkMoment[] moments)
        {
            var t = new WalkTrip { Minutes = minutes };
            foreach (WalkMoment m in moments) t.Moments.Add((int)m);
            return t;
        }

        [Test]
        public void Conditions_FollowTheGardenClock_WhenHooked()
        {
            Assert.That(_walks.Conditions().Hour, Is.EqualTo((float)_f.Time.UtcNow.TimeOfDay.TotalHours).Within(0.01f), "chưa nối: giờ đồng hồ");
            _walks.Hour = () => 22.5f;   // vườn đang ép giờ (bảng DEV) hoặc tắt ngày đêm
            WalkConditions c = _walks.Conditions();
            Assert.That(c.Hour, Is.EqualTo(22.5f));
            Assert.That(c.Time, Is.EqualTo(WalkTime.Night), "trời + khoảnh khắc của chuyến đi theo đúng giờ của vườn");
        }

        // ---------------------------------------------------------------- danh mục

        [Test]
        public void Catalog_17Moments_12Keepsakes_AllNamed_IndexesMatch()
        {
            Assert.AreEqual(17, WalkCatalog.MomentCount);
            Assert.AreEqual(12, WalkCatalog.KeepsakeCount);
            Assert.AreEqual(Enum.GetValues(typeof(WalkCritter)).Length, WalkCatalog.CritterCount);
            for (int i = 0; i < WalkCatalog.MomentCount; i++)
            {
                WalkMomentDef d = WalkCatalog.Moments[i];
                Assert.AreEqual(i, (int)d.Kind, "Moments[i] phải đúng thứ tự enum (lưu file theo số)");
                Assert.IsFalse(string.IsNullOrEmpty(d.Name));
                Assert.IsTrue(d.Critter >= -1 && d.Critter < WalkCatalog.CritterCount);
                foreach (WalkKeepsake k in d.Keepsakes)
                    Assert.IsTrue(!WalkCatalog.RareKeepsake((int)k) || d.Rare, "kỷ vật hiếm chỉ có ở khoảnh khắc hiếm");
            }
            for (int k = 0; k < WalkCatalog.KeepsakeCount; k++) Assert.IsFalse(string.IsNullOrEmpty(WalkCatalog.KeepsakeName(k)));
            Assert.AreEqual("Đồi Cỏ và Suối", WalkCatalog.RouteName((int)WalkRoute.HillsAndStream));
        }

        [Test]
        public void Catalog_EveryCritterAndKeepsake_ReachableFromSomeMoment()
        {
            var critters = new HashSet<int>();
            var keeps = new HashSet<int>();
            foreach (WalkMomentDef d in WalkCatalog.Moments)
            {
                if (d.Critter >= 0) critters.Add(d.Critter);
                foreach (WalkKeepsake k in d.Keepsakes) keeps.Add((int)k);
            }
            Assert.AreEqual(WalkCatalog.CritterCount, critters.Count, "bạn thú nào cũng gặp được");
            Assert.AreEqual(WalkCatalog.KeepsakeCount, keeps.Count, "kỷ vật nào cũng mang về được");
        }

        [Test]
        public void TimeOf_Bands()
        {
            Assert.AreEqual(WalkTime.Dawn, WalkCatalog.TimeOf(6f));
            Assert.AreEqual(WalkTime.Day, WalkCatalog.TimeOf(12f));
            Assert.AreEqual(WalkTime.Sunset, WalkCatalog.TimeOf(17f));
            Assert.AreEqual(WalkTime.Evening, WalkCatalog.TimeOf(19f));
            Assert.AreEqual(WalkTime.Night, WalkCatalog.TimeOf(23f));
            Assert.AreEqual(WalkTime.Night, WalkCatalog.TimeOf(3f));
            Assert.IsTrue(WalkCatalog.FitsTime(WalkCatalog.Moment((int)WalkMoment.PounceFirefly), WalkTime.Evening));
            Assert.IsFalse(WalkCatalog.FitsTime(WalkCatalog.Moment((int)WalkMoment.PounceFirefly), WalkTime.Day));
            Assert.IsTrue(WalkCatalog.FitsTime(WalkCatalog.Moment((int)WalkMoment.DrinkStream), WalkTime.Night), "Times = 0: giờ nào cũng được");
        }

        // ---------------------------------------------------------------- đi được không

        [Test]
        public void CanStart_NoDailyLimit_OnlyRestsWhenTiredSleepingOrIll()
        {
            Assert.IsTrue(_walks.CanStart(out _));
            for (int i = 0; i < 6; i++) _walks.Finish(Trip(3f));
            _f.Pets.SetNeedForDebug(NeedType.Energy, 80f);
            Assert.IsTrue(_walks.CanStart(out _), "không giới hạn số chuyến trong ngày");
            _f.Pets.SetNeedForDebug(NeedType.Energy, 5f);
            Assert.IsFalse(_walks.CanStart(out string why));
            StringAssert.Contains("buồn ngủ", why);
            _f.Pets.SetNeedForDebug(NeedType.Energy, 80f);
            _f.Pets.SetSleeping(true);
            Assert.IsFalse(_walks.CanStart(out why));
            StringAssert.Contains("ngủ", why);
        }

        // ---------------------------------------------------------------- mỗi chuyến 1 khác (G110)

        [Test]
        public void Extras_FriendsWondersAndStamp_GoIntoTheBook()
        {
            WalkTrip t = Trip(5f);
            t.Peeks.AddRange(new[] { 0, 0, 3, 99 });
            t.Wonders.AddRange(new[] { 1, 99 });
            t.Wishes.AddRange(new[] { 0, 2, 4 });
            t.WishesDone = true;
            WalkResult r = _walks.Finish(t);
            Assert.AreEqual(new[] { 0, 3 }, r.NewPeeks, "trùng chỉ tính mới 1 lần, số lạ bỏ qua");
            Assert.AreEqual(new[] { 1 }, r.NewWonders);
            Assert.IsTrue(r.Stamp);
            Assert.AreEqual(2, _walks.Peeked(0));
            Assert.AreEqual(1, _walks.Data.Stamps);
            Assert.AreEqual(new[] { 0, 2, 4 }, _walks.Data.LastWishes);

            WalkTrip again = Trip(5f);
            again.Peeks.Add(0);
            r = _walks.Finish(again);
            Assert.IsEmpty(r.NewPeeks);
            Assert.IsFalse(r.Stamp);
            Assert.AreEqual(1, _walks.Data.Stamps, "chuyến không làm đủ thì không mất, không thêm tem");
        }

        // ---------------------------------------------------------------- về nhà

        [Test]
        public void FirstTripOfDay_Counted_LaterTripsSmaller_NoCoins()
        {
            int coins = _f.Pets.Wallet.Coins;
            WalkResult a = _walks.Finish(Trip(5f));
            Assert.IsTrue(a.Counted);
            _f.Pets.SetNeedForDebug(NeedType.Mood, 40f);
            WalkResult b = _walks.Finish(Trip(5f));
            Assert.IsFalse(b.Counted, "chuyến 2 trong ngày không tính phần thưởng lớn");
            Assert.Greater(a.MoodGained, b.MoodGained);
            Assert.Greater(b.MoodGained, 0f, "chuyến sau bé vẫn vui");
            Assert.AreEqual(coins, _f.Pets.Wallet.Coins, "đi dạo không có Coin");
            Assert.AreEqual(2, _walks.TripsToday);
            Assert.AreEqual(2, _walks.Data.Trips);
            Assert.AreEqual(new[] { true, false }, new[] { _done[0].Counted, _done[1].Counted });

            _f.Time.Advance(TimeSpan.FromDays(1));
            Assert.AreEqual(0, _walks.TripsToday, "sang ngày mới đếm lại");
            Assert.IsTrue(_walks.Finish(Trip(5f)).Counted, "ngày mới: chuyến đầu lại tính");
        }

        [Test]
        public void ShortTrip_NotCounted_NextLongerTripStillCounts()
        {
            WalkResult quick = _walks.Finish(Trip(1f));
            Assert.IsFalse(quick.Counted, "đi chưa tới 2 phút");
            Assert.IsFalse(_walks.RewardedToday);
            Assert.IsTrue(_walks.Finish(Trip(4f)).Counted, "chuyến đủ lâu đầu tiên trong ngày vẫn được tính");
            Assert.IsTrue(_walks.RewardedToday);
        }

        [Test]
        public void Growth_OnlyFromCountedTrip()
        {
            using (new GrowthService(_f.Evo, _f.Bus, GameConfig.CreateDefault()))
            {
                double h0 = _f.Evo.GrowthHours;
                _walks.Finish(Trip(5f));
                double h1 = _f.Evo.GrowthHours;
                Assert.Greater(h1, h0, "chuyến đầu ngày thêm giờ lớn");
                _walks.Finish(Trip(5f));
                Assert.AreEqual(h1, _f.Evo.GrowthHours, 1e-9, "chuyến sau không cày giờ lớn");
            }
        }

        [Test]
        public void Moments_Counted_LastTripRemembered_DuplicatesIgnored()
        {
            WalkResult r = _walks.Finish(Trip(5f, WalkMoment.SniffFlower, WalkMoment.WatchFish, WalkMoment.SniffFlower));
            CollectionAssert.AreEquivalent(new[] { (int)WalkMoment.SniffFlower, (int)WalkMoment.WatchFish }, r.NewMoments);
            Assert.AreEqual(1, _walks.Seen(WalkMoment.SniffFlower));
            CollectionAssert.AreEqual(new[] { (int)WalkMoment.SniffFlower, (int)WalkMoment.WatchFish }, _walks.Data.LastMoments);
            Assert.AreEqual(2, _done[0].Moments);
            Assert.AreEqual(2, _done[0].NewMoments);

            r = _walks.Finish(Trip(5f, WalkMoment.SniffFlower));
            Assert.AreEqual(0, r.NewMoments.Count);
            Assert.AreEqual(2, _walks.Seen(WalkMoment.SniffFlower));
            CollectionAssert.AreEqual(new[] { (int)WalkMoment.SniffFlower }, _walks.Data.LastMoments);
        }

        [Test]
        public void Memories_FirstWalk_NewCritterFriend_FirstRareMoment_Once()
        {
            var trip = Trip(5f, WalkMoment.ShootingStar, WalkMoment.SniffFlower);
            trip.Critters.Add((int)WalkCritter.Rabbit);
            trip.Critters.Add((int)WalkCritter.Rabbit);
            WalkResult r = _walks.Finish(trip);
            BondData b = _f.Pets.Bond;
            Assert.IsTrue(MemoryLog.Has(b, MemoryKind.FirstWalk));
            Assert.IsTrue(MemoryLog.Has(b, MemoryKind.NewFriend, WalkRules.CritterMemoryValue((int)WalkCritter.Rabbit)));
            Assert.IsTrue(MemoryLog.Has(b, MemoryKind.WalkMoment, (int)WalkMoment.ShootingStar));
            Assert.IsFalse(MemoryLog.Has(b, MemoryKind.WalkMoment, (int)WalkMoment.SniffFlower), "khoảnh khắc thường không vào sổ kỷ niệm");
            CollectionAssert.AreEqual(new[] { (int)WalkCritter.Rabbit }, r.NewCritters);
            Assert.AreEqual(1, _walks.Met(WalkCritter.Rabbit), "gặp 2 lần trong 1 chuyến tính 1");
            int count = b.Memories.Count;

            var again = Trip(5f, WalkMoment.ShootingStar);
            again.Critters.Add((int)WalkCritter.Rabbit);
            r = _walks.Finish(again);
            Assert.AreEqual(count, b.Memories.Count, "lần sau không ghi lại kỷ niệm");
            Assert.AreEqual(0, r.NewCritters.Count);
            Assert.AreEqual(2, _walks.Met(WalkCritter.Rabbit), "bạn quen: đếm số lần gặp");
            StringAssert.Contains("sao băng", MemoryLog.Text(b.Memories.Find(m => m.Kind == MemoryKind.WalkMoment), "Kem"));
        }

        [Test]
        public void Keepsake_And_Postcard_BestMomentPicked_AlbumKeeps60()
        {
            var trip = Trip(6f, WalkMoment.SniffFlower, WalkMoment.DuckParade, WalkMoment.DrinkStream);
            trip.Keepsake = (int)WalkKeepsake.DuckFeather;
            trip.Caption = "Vịt con đi chậm ghê";
            trip.Weather = (int)WeatherKind.Cloudy;
            WalkResult r = _walks.Finish(trip);
            Assert.IsTrue(r.NewKeepsake);
            Assert.AreEqual(1, _walks.Kept(WalkKeepsake.DuckFeather));
            Assert.AreEqual(1, _walks.KeepsakeKinds);
            WalkPostcard p = r.Postcard;
            Assert.AreEqual((int)WalkMoment.DuckParade, p.Moment, "khoảnh khắc lớn lên bưu thiếp");
            Assert.AreEqual((int)WalkKeepsake.DuckFeather, p.Keepsake);
            Assert.AreEqual("Vịt con đi chậm ghê", p.Caption);
            Assert.AreEqual("2026-11-26", p.Day);
            Assert.AreEqual(8, p.Hour);
            Assert.AreEqual(_done[0].Keepsake, (int)WalkKeepsake.DuckFeather);

            for (int i = 0; i < 70; i++) _walks.Finish(Trip(2.5f));
            Assert.AreEqual(60, _walks.Data.Postcards.Count, "album giữ 60 tấm gần nhất");
            Assert.AreEqual(-1, _walks.Data.Postcards[59].Moment, "chuyến chỉ đi dạo: không có khoảnh khắc");
        }

        [Test]
        public void BestMoment_RareBeatsBigBeatsFirst()
        {
            Assert.AreEqual(-1, WalkRules.BestMoment(new int[0]));
            Assert.AreEqual((int)WalkMoment.SniffFlower, WalkRules.BestMoment(new[] { (int)WalkMoment.SniffFlower, (int)WalkMoment.DrinkStream }));
            Assert.AreEqual((int)WalkMoment.ChaseButterfly,
                            WalkRules.BestMoment(new[] { (int)WalkMoment.SniffFlower, (int)WalkMoment.ChaseButterfly, (int)WalkMoment.PounceFirefly }));
            Assert.AreEqual((int)WalkMoment.Deer, WalkRules.BestMoment(new[] { (int)WalkMoment.ChaseButterfly, (int)WalkMoment.Deer }));
        }

        [Test]
        public void BadIndexes_Ignored_NoCrash()
        {
            var trip = Trip(3f);
            trip.Moments.Add(99);
            trip.Moments.Add(-3);
            trip.Critters.Add(40);
            trip.Keepsake = 77;
            WalkResult r = _walks.Finish(trip);
            Assert.AreEqual(0, r.NewMoments.Count);
            Assert.AreEqual(0, r.NewCritters.Count);
            Assert.AreEqual(-1, r.Postcard.Keepsake);
            Assert.AreEqual(0, _walks.KeepsakeKinds);
        }

        [Test]
        public void HugeTrip_CappedForRewards_EnergyCostSmall()
        {
            float energy = _f.Pets.Current.Needs.Energy;
            _walks.Finish(Trip(500f));
            Assert.AreEqual(30f, _walks.Data.Minutes, 1e-4, "tối đa 30 phút được tính");
            Assert.GreaterOrEqual(_f.Pets.Current.Needs.Energy, energy - _walks.Config.MaxEnergyCost - 1f, "đi dạo là thư giãn: tốn ít sức");
        }

        // ---------------------------------------------------------------- lưu file

        [Test]
        public void SavedAndLoaded()
        {
            var trip = Trip(5f, WalkMoment.FrogJump);
            trip.Critters.Add((int)WalkCritter.Frog);
            trip.Keepsake = (int)WalkKeepsake.SnailShell;
            _walks.Finish(trip);
            var again = new GardenFixture(save: _f.Save, time: _f.Time);
            WalkData w = again.Pets.Walk;
            Assert.AreEqual(1, w.Trips);
            Assert.AreEqual(1, w.Moments[(int)WalkMoment.FrogJump]);
            Assert.AreEqual(1, w.Critters[(int)WalkCritter.Frog]);
            Assert.AreEqual(1, w.Keepsakes[(int)WalkKeepsake.SnailShell]);
            Assert.AreEqual(1, w.Postcards.Count);
            Assert.AreEqual("2026-11-26", w.RewardDay);
        }

        [Test]
        public void OldSave_Version13_OldWalkBookDropped_StillLoads()
        {
            _f.Pets.Save();
            JObject file = JObject.Parse(_f.Save.RawJson(PetService.SaveKey));   // làm giả file bản 13: sổ đi dạo kiểu cũ
            file["Version"] = 13;
            file["Walk"] = JObject.Parse("{ \"Flowers\": [1, 2], \"Places\": [3], \"Total\": 4, \"Explored\": [\"AAAA\"], \"Landmarks\": [7], \"Milestones\": [2] }");
            _f.Save.Save(PetService.SaveKey, file);

            var again = new GardenFixture(save: _f.Save, time: _f.Time);
            WalkData w = again.Pets.Walk;
            Assert.IsNotNull(w);
            Assert.AreEqual(0, w.Trips, "sổ đi dạo cũ bỏ đi, sổ mới từ 0");
            Assert.AreEqual(0, w.Postcards.Count);
            var walks = new WalkService(again.Pets, again.Evo, again.Health, again.Time, again.Bus, toLocal: utc => utc);
            Assert.IsTrue(walks.Finish(Trip(3f)).Counted);
        }
    }
}
