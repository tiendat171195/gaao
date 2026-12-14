using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Lông ướt mưa + bé phản ứng với mưa / nắng theo bộ não: bé mê nước ham chơi ra chơi mưa (ướt sũng), bé sợ ướt / lười / mệt
    /// chạy vào nhà ngủ hoặc gốc cây trú; nắng gắt thì tìm râm, nằm phơi hoặc chạy nhảy tùy tính. Dưới tán cây / trong nhà không ướt,
    /// nắng to khô lông nhanh.
    /// </summary>
    public class WeatherReactionTests
    {
        private static WeatherMind Mind(float waterLove, float playful, float lazy, float energy = 80f) => new WeatherMind
        {
            Personality = Personality.Calm, Mindset = MindsetKind.Curious,
            WaterLove = waterLove, Restless = playful, Napper = 0.5f, Chronotype = 0.5f, Groomer = 0.5f,
            Playful = playful, Lazy = lazy, Curious = 0.5f, Brave = 0.5f, Energy = energy, Hygiene = 80f,
        };

        private static TreeSpot Tree(float x, float z, float canopy = 2f) =>
            new TreeSpot { Base = new Vector3(x, 0f, z), CanopyRadius = canopy, TrunkRadius = 0.25f, Height = 4f };

        // ------------------------------------------------------------------ lông ướt mưa

        [Test]
        public void Rain_SoaksFurFromAbove_TreeSlowsIt_HouseKeepsDry()
        {
            var open = new PetWetness();
            for (int i = 0; i < 250; i++) open.InRain(0.1f, 1f, 0f);
            Assert.AreEqual(1f, open.Rain, 1e-4f, "đứng giữa mưa rào 25 giây: ướt sũng");
            Assert.AreEqual(0f, open.Wet, "mưa không làm ướt kiểu tắm (mực nước)");
            Assert.AreEqual(1f, open.Any, 1e-4f);

            var tree = new PetWetness();
            for (int i = 0; i < 250; i++) tree.InRain(0.1f, 1f, 0.6f);
            Assert.Greater(tree.Rain, 0.1f);
            Assert.Less(tree.Rain, 0.6f, "dưới tán cây ướt chậm hẳn");

            var house = new PetWetness();
            for (int i = 0; i < 250; i++) house.InRain(0.1f, 1f, 1f);
            Assert.AreEqual(0f, house.Rain, "trong nhà ngủ: khô ráo");

            var drizzle = new PetWetness();
            for (int i = 0; i < 250; i++) drizzle.InRain(0.1f, 0.45f, 0f);
            Assert.Less(drizzle.Rain, 0.6f, "mưa phùn ướt chậm hơn mưa rào");

            open.Shake();
            Assert.AreEqual(0.6f, open.Rain, 1e-4f, "lắc mình rũ bớt nước mưa");
        }

        [Test]
        public void Drying_FastInHotSun_SlowInShadeAndRain()
        {
            float hot = PetWetness.DryRate(1f, false, 0f), shade = PetWetness.DryRate(1f, false, 1f), mild = PetWetness.DryRate(0f, false, 0f);
            float rain = PetWetness.DryRate(1f, true, 1f);
            Assert.Greater(hot, mild * 2f, "nắng gắt khô nhanh gấp hơn 2");
            Assert.Less(shade, hot);
            Assert.Less(rain, mild, "trời mưa (dù đang trú) lông khô chậm");

            var w = new PetWetness();
            for (int i = 0; i < 250; i++) w.InRain(0.1f, 1f, 0f);
            for (int i = 0; i < 700; i++) w.Dry(0.1f, hot);
            Assert.AreEqual(0f, w.Rain, "nắng gắt ~1 phút: khô hẳn");
        }

        [Test]
        public void Cover_HouseFull_TreeMostly_OpenNone()
        {
            var trees = new List<TreeSpot> { Tree(5f, 5f) };
            var house = new Vector2(-4f, 0f);
            Assert.AreEqual(1f, WeatherComfort.Cover(house, trees, house), 1e-4f, "trong nhà ngủ");
            float underTree = WeatherComfort.Cover(new Vector2(5.5f, 5f), trees, house);
            Assert.Greater(underTree, 0.5f, "dưới tán cây");
            Assert.Less(underTree, 1f, "tán lá không kín như mái nhà");
            Assert.AreEqual(0f, WeatherComfort.Cover(new Vector2(0f, -5f), trees, house), "giữa trời trống");
        }

        [Test]
        public void OpenSpot_IsAwayFromTreesAndHouse_UnderTree_IsInsideCanopy()
        {
            var trees = new List<TreeSpot> { Tree(2f, 0f) };
            var spots = new List<Vector2> { new Vector2(2.5f, 0f), new Vector2(-1f, 4f), new Vector2(-1.5f, 0f) };
            Vector2 open = WeatherComfort.OpenSpot(spots, Vector2.Zero, trees, new Vector2(-2f, 0f));
            Assert.AreEqual(new Vector2(-1f, 4f), open, "chơi mưa / phơi nắng: ra chỗ trống");
            Vector2 under = WeatherComfort.UnderTree(trees[0], new Vector2(-3f, 0f));
            Assert.Greater(WeatherComfort.CanopyCover(trees[0], under), 0.4f, "chỗ nằm râm nằm trong tán cây");
        }

        // ------------------------------------------------------------------ bộ não chọn

        [Test]
        public void RainChoice_FollowsBrain_WaterLoverPlays_LazyDryLoverShelters()
        {
            float lover = WeatherComfort.PlayInRainChance(Mind(0.95f, 0.85f, 0.2f), 0.45f);
            float hater = WeatherComfort.PlayInRainChance(Mind(0.05f, 0.3f, 0.8f), 0.45f);
            Assert.Greater(lover, 0.7f, "bé mê nước, ham chơi: thường ra chơi mưa");
            Assert.Less(hater, 0.1f, "bé sợ ướt, lười: chạy vào trú");

            WeatherMind loverMind = Mind(0.95f, 0.85f, 0.2f);
            WeatherMind tired = Mind(0.95f, 0.85f, 0.2f, energy: 10f);
            Assert.Less(WeatherComfort.PlayInRainChance(tired, 0.45f), lover - 0.3f, "mệt: muốn vào nằm");
            loverMind.Sick = true;
            Assert.AreEqual(0f, WeatherComfort.PlayInRainChance(loverMind, 0.45f), "ốm: không ra mưa");
            WeatherMind soaked = Mind(0.95f, 0.85f, 0.2f);
            soaked.FurWet = 0.95f;
            Assert.Less(WeatherComfort.PlayInRainChance(soaked, 0.45f), lover, "ướt sũng rồi: dễ vào trú");
            WeatherMind fan = Mind(0.5f, 0.5f, 0.5f), plain = fan;
            fan.RainFeeling = 0.8f;
            fan.WaterPull = 0.5f;
            Assert.Greater(WeatherComfort.PlayInRainChance(fan, 0.45f), WeatherComfort.PlayInRainChance(plain, 0.45f) + 0.3f,
                           "đã quen mê mưa / đang nghiêng hệ Nước: ra chơi nhiều hơn");
            Assert.Greater(WeatherComfort.PlayInRainChance(plain, 0.45f), WeatherComfort.PlayInRainChance(plain, 1f), "mưa rào to: ít dám chơi");
        }

        [Test]
        public void SunChoice_FollowsBrain_LightLoverBasks_ShadowLoverShades_PlayfulRuns()
        {
            WeatherMind light = Mind(0.5f, 0.3f, 0.5f), shadow = light;
            light.LightPull = 0.6f;
            light.Chronotype = 0.1f;
            shadow.ShadowPull = 0.6f;
            shadow.Chronotype = 0.9f;
            Assert.Greater(WeatherComfort.SunbatheChance(light, 0.7f), 0.6f, "nghiêng hệ Ánh sáng, dậy sớm: nằm phơi nắng");
            Assert.Less(WeatherComfort.SunbatheChance(shadow, 0.7f), 0.15f, "nghiêng hệ Bóng tối, cú đêm: tìm râm");
            WeatherMind plain = Mind(0.5f, 0.3f, 0.5f), wet = plain;
            wet.FurWet = 0.8f;
            Assert.Greater(WeatherComfort.SunbatheChance(wet, 0.7f), WeatherComfort.SunbatheChance(plain, 0.7f) + 0.3f, "lông ướt: ra nắng hong");
            Assert.Greater(WeatherComfort.SunbatheChance(plain, 0.6f), WeatherComfort.SunbatheChance(plain, 1f), "nắng càng gắt càng ít chịu phơi");

            Assert.Greater(WeatherComfort.PlayInSunChance(Mind(0.5f, 0.95f, 0.1f), 0.6f), 0.3f, "hiếu động ham chơi: chạy nhảy ngoài nắng");
            Assert.AreEqual(0f, WeatherComfort.PlayInSunChance(Mind(0.5f, 0.95f, 0.1f, energy: 30f), 0.6f), "hết sức: không chạy");
            Assert.AreEqual(SunPick.Shade, WeatherComfort.PickSun(shadow, 0.9f, 0.99), "tung số cao: chọn râm");
        }

        // ------------------------------------------------------------------ InstinctService: bé thật sự chạy đi

        private static (InstinctService svc, GardenFixture f) Make(uint seed, float waterLove, float rain, float heat, List<TreeSpot> trees)
        {
            var f = new GardenFixture();
            var svc = new InstinctService(f.Pets, f.Time, f.Bus, f.Layout, new SeededRandom(seed), utc => utc)
            {
                Raining = () => rain > 0f, RainAmount = () => rain, SunHeat = () => heat, Trees = () => trees,
            };
            svc.Config.LineGapSeconds = 0f;
            foreach (NeedType n in new[] { NeedType.Satiety, NeedType.Energy, NeedType.Hygiene, NeedType.Mood })
                f.Pets.SetNeedForDebug(n, 90f);
            Quirks q = svc.Recall.Quirks;
            q.WaterLove = waterLove;
            q.Restless = waterLove;
            q.Groomer = 1f - waterLove;
            return (svc, f);
        }

        [Test]
        public void Raining_WaterHaterRunsToShelter_WaterLoverOftenPlaysInRain()
        {
            var trees = new List<TreeSpot>();
            int shelter = 0, play = 0;
            for (uint s = 1; s <= 30; s++)
            {
                var (hate, f) = Make(s, 0f, 1f, 0f, trees);
                f.Time.Advance(TimeSpan.FromMinutes(10));   // qua lúc ra đón bạn
                InstinctChoice c = hate.Choose(new Vector2(3f, 3f));
                if (c != null && c.Drive == PetDrive.Shelter)
                {
                    shelter++;
                    GardenZone bed = f.Layout.Get(ZoneType.Bed);
                    Assert.Less(Vector2.Distance(c.Target.Value, GardenSpots.BedShelter), 0.5f, "sợ ướt: chạy vào trú dưới mái hiên nhà ngủ");
                    Assert.AreEqual(RainPick.Shelter, hate.RainMood);
                }
                var (love, f2) = Make(s, 1f, 0.45f, 0f, trees);
                love.Recall.Quirks.Restless = 1f;
                f2.Time.Advance(TimeSpan.FromMinutes(10));
                for (int k = 0; k < 3; k++)
                {
                    InstinctChoice p = love.Choose(new Vector2(3f, 3f));
                    if (p != null && p.Drive == PetDrive.RainPlay) { play++; break; }
                }
            }
            Assert.GreaterOrEqual(shelter, 28, "bé sợ nước: gần như luôn vào trú");
            Assert.GreaterOrEqual(play, 15, "bé mê nước: phần lớn ra chơi mưa");
        }

        [Test]
        public void Raining_TreeLoverNearTree_SheltersUnderCanopy()
        {
            var (svc, f) = Make(3, 0.35f, 1f, 0f, null);
            GardenZone bed = f.Layout.Get(ZoneType.Bed);
            Vector2 far = Vector2.Zero;   // góc vườn xa nhà ngủ nhất
            foreach (Vector2 corner in new[] { f.Layout.Min, f.Layout.Max, new Vector2(f.Layout.Min.X, f.Layout.Max.Y), new Vector2(f.Layout.Max.X, f.Layout.Min.Y) })
            {
                Vector2 inside = f.Layout.Clamp(corner, 2.5f);
                if (Vector2.Distance(inside, bed.UsePoint) > Vector2.Distance(far, bed.UsePoint)) far = inside;
            }
            Assert.Greater(Vector2.Distance(far, bed.UsePoint), 5f);
            var trees = new List<TreeSpot> { Tree(far.X + 0.8f, far.Y) };
            svc.Trees = () => trees;
            svc.Recall.Quirks.Restless = 0f;
            svc.Recall.Quirks.Groomer = 1f;
            f.Time.Advance(TimeSpan.FromMinutes(10));
            InstinctChoice c = null;
            for (int i = 0; i < 6 && (c == null || c.Drive != PetDrive.Shelter); i++) c = svc.Choose(far);
            Assert.IsNotNull(c);
            Assert.AreEqual(PetDrive.Shelter, c.Drive);
            Assert.Greater(WeatherComfort.CanopyCover(trees[0], c.Target.Value), 0.3f, "nhà xa, cây gần: núp dưới tán cây");
            Assert.IsNotNull(c.Poses, "đứng trú thì đổi dáng (ngồi, liếm lông, ngó quanh)");
        }

        [Test]
        public void HotSun_PetPicksShadeSunbatheOrPlay_AndFeedsElementSparsely()
        {
            var trees = new List<TreeSpot> { Tree(0f, 0f, 2.5f) };
            var seen = new HashSet<PetDrive>();
            var lived = new Dictionary<AdultForm, float>();
            for (uint s = 1; s <= 40; s++)
            {
                var (svc, f) = Make(s, 0.5f, 0f, 0.8f, trees);
                svc.Recall.Quirks.Restless = s % 3 == 0 ? 1f : 0f;
                svc.Recall.Quirks.Chronotype = s % 2 == 0 ? 0f : 1f;
                svc.Lived = (form, v) => lived[form] = (lived.TryGetValue(form, out float o) ? o : 0f) + v;
                f.Time.Advance(TimeSpan.FromMinutes(10));
                for (int k = 0; k < 4; k++)
                {
                    InstinctChoice c = svc.Choose(new Vector2(4f, 4f));
                    if (c != null && c.Weather) seen.Add(c.Drive);
                }
            }
            Assert.IsTrue(seen.Contains(PetDrive.Shade), "có bé tìm bóng cây");
            Assert.IsTrue(seen.Contains(PetDrive.Sunbathe), "có bé nằm phơi nắng");
            Assert.IsTrue(lived.ContainsKey(AdultForm.Shadow) || lived.ContainsKey(AdultForm.Light), "phản ứng nắng góp vào thang hệ (tập tính)");

            // nắng dịu: không phản ứng thời tiết
            var (calm, f3) = Make(1, 0.5f, 0f, 0.2f, trees);
            f3.Time.Advance(TimeSpan.FromMinutes(10));
            InstinctChoice none = calm.Choose(new Vector2(4f, 4f));
            Assert.IsTrue(none == null || !none.Weather);
            Assert.AreEqual(SunPick.None, calm.SunMood);
        }

        [Test]
        public void LongRain_ElementPointsCountedSparsely()
        {
            var (svc, f) = Make(7, 1f, 0.45f, 0f, new List<TreeSpot>());
            float water = 0f;
            int calls = 0;
            svc.Lived = (form, v) => { if (form == AdultForm.Water) { water += v; calls++; } };
            f.Time.Advance(TimeSpan.FromMinutes(10));
            for (int i = 0; i < 40; i++)
            {
                svc.Choose(new Vector2(3f, 3f));
                f.Time.Advance(TimeSpan.FromMinutes(1));
            }
            Assert.LessOrEqual(calls, 2, "mưa 40 phút: điểm tập tính Nước chỉ tính 1-2 lần, không dồn");
        }

        [Test]
        public void WeatherDrives_HaveElementsAndLines()
        {
            Assert.AreEqual(AdultForm.Water, InstinctService.ElementOf(PetDrive.RainPlay));
            Assert.AreEqual(AdultForm.Shadow, InstinctService.ElementOf(PetDrive.Shade));
            Assert.AreEqual(AdultForm.Light, InstinctService.ElementOf(PetDrive.SunPlay));
            foreach (PetDrive d in new[] { PetDrive.RainPlay, PetDrive.Shade, PetDrive.SunPlay })
                Assert.IsNotNull(InstinctService.HabitLine(new OwnHabit { Cue = HabitCue.Rain, Drive = d }), d.ToString());
        }

        [Test]
        public void SunHeat_PeaksAtNoonOnClearDays_NoneWhenRaining()
        {
            var f = new GardenFixture();
            var w = new WeatherService(f.Time, utc => utc, () => 1U, f.Bus, null, f.Pets);
            var clear = new WeatherNow { Cloud01 = 0f };
            Assert.Greater(w.SunHeat(12.5f, clear), 0.95f, "trưa trời quang: nắng gắt nhất");
            Assert.Less(w.SunHeat(8f, clear), WeatherComfort.HotSun, "sáng sớm: nắng dịu");
            Assert.AreEqual(0f, w.SunHeat(20f, clear), "tối: không nắng");
            Assert.Less(w.SunHeat(12.5f, new WeatherNow { Cloud01 = 0.7f }), WeatherComfort.HotSun, "nhiều mây: dịu");
            Assert.AreEqual(0f, w.SunHeat(12.5f, new WeatherNow { Raining = true }));
        }
    }
}
