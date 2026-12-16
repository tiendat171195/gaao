using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>
    /// 16/12 (Dat: "có chuồn chuồn bay trên mặt hồ, sen nở theo ngày, bé vọc nước ở cả dòng suối lẫn ao sen"): sen nở / khép theo giờ,
    /// chỗ bé đứng vọc nước, đường bay chuồn chuồn, tập tính vọc nước.
    /// </summary>
    public class PondLifeTests
    {
        private static GardenTerrain _terrain;
        private static SceneryPlan _plan;

        private static SceneryPlan Plan()
        {
            if (_plan != null) return _plan;
            _terrain = new GardenTerrain(GardenLayout.CreateDefault());
            _plan = SceneryPlan.Build(_terrain);
            return _plan;
        }

        private static float Width(MeshData m)
        {
            float min = float.MaxValue, max = float.MinValue;
            foreach (Vector3 q in m.Pos)
            {
                min = Math.Min(min, q.X);
                max = Math.Max(max, q.X);
            }
            return max - min;
        }

        // ------------------------------------------------------------------ sen nở theo giờ

        [Test]
        public void Lotus_OpensInTheMorning_ClosesByEvening()
        {
            Assert.AreEqual(0f, LotusBloom.Openness(2f), 1e-4f, "nửa đêm: khép");
            Assert.AreEqual(0f, LotusBloom.Openness(21f), 1e-4f, "tối: khép");
            Assert.Less(LotusBloom.Openness(6f), 0.5f, "tờ mờ sáng: mới hé");
            Assert.AreEqual(1f, LotusBloom.Openness(10f), 1e-4f, "sáng: nở xòe");
            Assert.Greater(LotusBloom.Openness(10f), LotusBloom.Openness(16f), "chiều khép dần");
            Assert.Less(LotusBloom.Openness(18f), 0.05f, "chiều tối khép thành nụ");
            Assert.Less(LotusBloom.Openness(10f, 1f), LotusBloom.Openness(10f), "mưa khép bớt");
            Assert.Greater(LotusBloom.Openness(10f, 1f), 0.3f, "mưa vẫn hé");
            Assert.AreEqual(LotusBloom.Openness(34f), LotusBloom.Openness(10f), 1e-4f, "giờ vòng qua ngày");
            Assert.AreEqual(0, LotusBloom.Step(0f));
            Assert.AreEqual(LotusBloom.Steps - 1, LotusBloom.Step(1f));
            Assert.AreEqual(1f, LotusBloom.OpenOf(LotusBloom.Steps - 1), 1e-4f);
        }

        [Test]
        public void LotusBlossom_OpenIsWiderThanBud()
        {
            float bud = Width(FloraGen.LotusBlossom(0f, 91)), open = Width(FloraGen.LotusBlossom(1f, 91));
            Assert.Greater(open, bud * 1.5f, "bông nở xòe rộng hơn hẳn nụ khép");
            Assert.Greater(bud, 0.01f, "nụ vẫn thấy được");
        }

        [Test]
        public void LotusHeads_MatchTheClump()
        {
            for (int seed = 90; seed < 96; seed++)
            {
                List<FloraGen.LotusHead> heads = FloraGen.LotusHeads(seed);
                Assert.That(heads.Count, Is.InRange(1, 2));
                foreach (FloraGen.LotusHead h in heads)
                {
                    Assert.Greater(h.Pos.Y, 0.25f, "bông vươn cao khỏi mặt nước");
                    Assert.Less(new Vector2(h.Pos.X, h.Pos.Z).Length(), 0.3f, "bông ngay trên khóm");
                }
                // khóm có bông dựng riêng: lưới khóm nhẹ hơn (không có cánh hoa)
                Assert.Less(FloraGen.Lotus(seed, 1f, true).VertexCount, FloraGen.Lotus(seed, 1f, false).VertexCount);
            }
        }

        // ------------------------------------------------------------------ chỗ vọc nước

        [Test]
        public void WaterSpots_OnBothStreamAndPond_DryBankWithinReach()
        {
            SceneryPlan plan = Plan();
            List<WaterSpot> spots = WaterPlay.Spots(_terrain, plan.Items);
            int stream = 0, pond = 0;
            foreach (WaterSpot s in spots)
            {
                if (s.Stream) stream++;
                else pond++;
                Assert.IsFalse(_terrain.WaterSurface(s.Stand, out _), "chỗ đứng là bờ khô");
                Assert.IsTrue(_terrain.WaterSurface(s.Water, out float surf) || _terrain.Pond.Contains(s.Water), "chỗ khều là mặt nước");
                float h = _terrain.HeightAt(s.Stand);
                Assert.LessOrEqual(h - s.Surface, WaterPlay.Reach + 1e-3f, "chân với tới mặt nước");
                Assert.Less(Vector2.Distance(s.Stand, s.Water), 0.6f, "mặt nước ngay trước chân");
                Assert.IsTrue(_terrain.Layout.Contains(s.Stand, 0.3f), "trong vườn");
            }
            Assert.GreaterOrEqual(stream, 3, "có chỗ vọc ở bờ suối");
            Assert.GreaterOrEqual(pond, 3, "có chỗ vọc ở bờ ao sen");
        }

        [Test]
        public void Wade_StepsIntoTheStream_WadesAlong_ClimbsOutOnDryBank()
        {
            // Dat 16/12 tối: "suối thì bé chưa đi lên chơi được" — bé bước xuống lội suối, không chỉ đứng bờ khều
            SceneryPlan plan = Plan();
            List<WaterSpot> spots = WaterPlay.Spots(_terrain, plan.Items);
            int wadeable = 0;
            foreach (WaterSpot s in spots)
            {
                if (!WaterPlay.WadePath(_terrain, s, plan.Items, out Vector2 enter, out Vector2 end, out Vector2 exit)) continue;
                Assert.IsTrue(s.Stream, "chỉ lội suối, không lội ao (ao sâu: tắm ở bãi tắm)");
                wadeable++;
                Assert.IsTrue(_terrain.InStream(enter, out _), "bước xuống giữa dòng");
                Assert.IsTrue(_terrain.InStream(end, out float surface), "lội tới vẫn trong lòng suối");
                Assert.AreEqual(WaterPlay.WadeLength, Vector2.Distance(enter, end), 0.35f, "lội 1 đoạn ngắn dọc suối");
                Assert.IsFalse(_terrain.WaterSurface(exit, out _), "lên bờ khô");
                Assert.Less(Vector2.Distance(exit, end), 0.9f, "bờ ngay cạnh chỗ lội tới");
                Assert.LessOrEqual(_terrain.HeightAt(exit) - surface, WaterPlay.Reach + 1e-3f, "bờ thấp, nhảy lên được");
                for (float k = 0f; k <= 1f; k += 0.1f)
                {
                    Vector2 p = Vector2.Lerp(enter, end, k);
                    Assert.IsFalse(_terrain.Pond.Contains(p), "không lội ra hồ");
                }
            }
            Assert.GreaterOrEqual(wadeable, 3, "suối có vài chỗ lội được");
            foreach (WaterSpot s in spots)
                Assert.AreEqual(s.Stream && WaterPlay.WadePath(_terrain, s, plan.Items, out _, out _, out _), s.CanWade, "chỗ vọc nước biết sẵn có lội được không");
            Assert.IsFalse(WaterPlay.WadePath(_terrain, new WaterSpot { Stream = false }, plan.Items, out _, out _, out _));
        }

        [Test]
        public void WaterSpots_Pick_StreamOrPondByRoll()
        {
            List<WaterSpot> spots = WaterPlay.Spots(new GardenTerrain(GardenLayout.CreateDefault()), Plan().Items);
            WaterSpot a = WaterPlay.Pick(spots, Vector2.Zero, 0.1, 0.3), b = WaterPlay.Pick(spots, Vector2.Zero, 0.9, 0.3);
            Assert.IsNotNull(a);
            Assert.IsNotNull(b);
            Assert.IsTrue(a.Stream, "roll < 0,5 = bờ suối");
            Assert.IsFalse(b.Stream, "roll ≥ 0,5 = bờ ao");
            Assert.IsNull(WaterPlay.Pick(new List<WaterSpot>(), Vector2.Zero, 0.5, 0.5));
            var onlyPond = new List<WaterSpot> { new WaterSpot { Stand = Vector2.One, Water = Vector2.Zero, Stream = false } };
            Assert.AreSame(onlyPond[0], WaterPlay.Pick(onlyPond, Vector2.Zero, 0.1, 0.5), "không có suối thì ra ao");
        }

        // ------------------------------------------------------------------ chuồn chuồn

        [Test]
        public void Dragonfly_HoversOverPond_DipsPerches_LeavesAtDusk()
        {
            var center = new Vector2(3f, -2f);
            const float radius = 2.5f, level = -0.4f;
            var f = new DragonflyFlight(7, center, radius, level);
            var perches = new List<Vector3> { new Vector3(3.5f, level + 0.45f, -2.2f), new Vector3(2.2f, level + 0.6f, -1.5f) };
            int dips = 0, perched = 0, darts = 0, hover = 0;
            DragonflyFlight.Mode last = f.State;
            for (int i = 0; i < 6000; i++)   // 200 giây
            {
                f.Step(1f / 30f, perches, null, true);
                if (f.Dipped) dips++;
                if (f.State == DragonflyFlight.Mode.Perched) perched++;
                if (f.State == DragonflyFlight.Mode.Hover) hover++;
                if (f.State == DragonflyFlight.Mode.Dart && last != DragonflyFlight.Mode.Dart) darts++;
                last = f.State;
                Assert.GreaterOrEqual(f.Pos.Y, level, "không chui xuống nước");
                if (i > 300)
                {
                    float d = Vector2.Distance(new Vector2(f.Pos.X, f.Pos.Z), center);
                    Assert.Less(d, radius + 1.5f, "lượn quanh ao");
                    Assert.Less(f.Pos.Y, level + 1.2f, "bay sát mặt nước");
                }
            }
            Assert.Greater(dips, 2, "chấm đuôi xuống nước");
            Assert.Greater(perched, 0, "đậu lên bông sen / ngọn cỏ");
            Assert.Greater(darts, 10, "vụt đi vụt lại");
            Assert.Greater(hover, 0, "đứng khựng giữa không");
            for (int i = 0; i < 600; i++) f.Step(1f / 30f, perches, null, false);
            Assert.AreEqual(DragonflyFlight.Mode.Gone, f.State, "tối / mưa bay đi mất");
        }

        [Test]
        public void Dragonfly_DartsAwayFromThePet()
        {
            var f = new DragonflyFlight(3, Vector2.Zero, 2f, 0f);
            for (int i = 0; i < 300; i++) f.Step(1f / 30f, null, null, true);
            int guard = 0;
            while (f.State != DragonflyFlight.Mode.Hover && guard++ < 3000) f.Step(1f / 30f, null, null, true);
            Assert.AreEqual(DragonflyFlight.Mode.Hover, f.State);
            Vector3 pet = f.Pos - new Vector3(0.3f, f.Pos.Y, 0f);
            f.Step(1f / 30f, null, pet, true);
            Assert.AreEqual(DragonflyFlight.Mode.Dart, f.State, "bé tới gần thì vụt đi");
        }

        [Test]
        public void Dragonflies_OnlyByDayWithoutRain()
        {
            var sunny = new WeatherNow { Day = WeatherKind.Sunny, Cloud01 = 0.15f };
            var rain = new WeatherNow { Day = WeatherKind.Showers, Raining = true, Rain01 = 1f, Cloud01 = 0.95f };
            Assert.AreEqual(Atmosphere.MaxDragonflies, Atmosphere.Compute(sunny, 0f, 0f, 45f).Dragonflies);
            Assert.AreEqual(0, Atmosphere.Compute(sunny, 0f, 1f, -10f).Dragonflies, "đêm không có chuồn chuồn");
            Assert.AreEqual(0, Atmosphere.Compute(rain, 1f, 0f, 30f).Dragonflies, "mưa không có chuồn chuồn");
        }

        [Test]
        public void DragonflyAtlas_HasWingAndBody()
        {
            TexData t = AtmosphereTextures.DragonflyAtlas(64);
            Assert.AreEqual(128, t.Width);
            int wing = 0, body = 0;
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 128; x++)
            {
                if (t.Rgba[(y * 128 + x) * 4 + 3] < 128) continue;
                if (x < 64) wing++;
                else body++;
            }
            Assert.Greater(wing, 64 * 64 / 8, "cánh");
            Assert.Greater(body, 64 * 64 / 20, "thân");
        }

        // ------------------------------------------------------------------ tập tính vọc nước

        [Test]
        public void PawWater_IsAHabitOfCatsDogsFoxesTigersBears()
        {
            foreach (PawAI.Pet.Species s in new[] { PawAI.Pet.Species.Cat, PawAI.Pet.Species.Dog, PawAI.Pet.Species.Fox, PawAI.Pet.Species.Tiger, PawAI.Pet.Species.Bear })
                CollectionAssert.Contains(HabitService.HabitsOf(s), HabitKind.PawWater, s.ToString());
            CollectionAssert.DoesNotContain(HabitService.HabitsOf(PawAI.Pet.Species.Sparrow), HabitKind.PawWater, "chim không vọc nước");
            Assert.IsTrue(HabitService.IsPlay(HabitKind.PawWater), "vọc nước là trò chơi (bé buồn / mệt thì thôi)");
            Assert.Greater(HabitService.SecondsOf(HabitKind.PawWater), 10f);
        }
    }
}
