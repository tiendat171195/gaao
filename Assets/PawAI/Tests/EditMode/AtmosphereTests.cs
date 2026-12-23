using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>
    /// Vườn sống động: gió theo thời tiết, độ lay từng đỉnh model AI, bóng mây / vệt nắng / bướm theo giờ + trời, đường bay bướm,
    /// vệt sóng sau lưng bé bơi, lá rơi trôi trên mặt hồ, ảnh bóng mây + cánh bướm.
    /// </summary>
    public class AtmosphereTests
    {
        private static WeatherNow Sunny => new WeatherNow { Day = WeatherKind.Sunny, Cloud01 = 0.15f };
        private static WeatherNow Cloudy => new WeatherNow { Day = WeatherKind.Cloudy, Cloud01 = 0.6f };
        private static WeatherNow Showers => new WeatherNow { Day = WeatherKind.Showers, Raining = true, Rain01 = 1f, Cloud01 = 0.95f };
        private static WeatherNow Drizzle => new WeatherNow { Day = WeatherKind.Drizzle, Raining = true, Rain01 = 0.45f, Cloud01 = 0.85f };

        // ------------------------------------------------------------------ không khí

        [Test]
        public void Wind_RisesWithWeather()
        {
            var sun = Atmosphere.Compute(Sunny, 0f, 0f, 45f);
            var cloud = Atmosphere.Compute(Cloudy, 0f, 0f, 45f);
            var drizzle = Atmosphere.Compute(Drizzle, 0.5f, 0f, 45f);
            var showers = Atmosphere.Compute(Showers, 0.8f, 0f, 45f);
            Assert.That(sun.Wind, Is.GreaterThan(0.2f), "trời nắng vẫn có gió hiu hiu (cây không đứng im)");
            Assert.That(cloud.Wind, Is.GreaterThan(sun.Wind));
            Assert.That(drizzle.Wind, Is.GreaterThan(cloud.Wind));
            Assert.That(showers.Wind, Is.GreaterThan(drizzle.Wind));
            Assert.That(showers.Gust, Is.GreaterThan(sun.Gust), "mưa rào gió giật mạnh");
            Assert.That(showers.Wind, Is.LessThanOrEqualTo(1f));
        }

        [Test]
        public void Night_CalmerAndNoSunOrButterflies()
        {
            var day = Atmosphere.Compute(Sunny, 0f, 0f, 20f);
            var night = Atmosphere.Compute(Sunny, 0f, 1f, -20f);
            Assert.That(night.Wind, Is.LessThan(day.Wind));
            Assert.That(night.Shafts, Is.EqualTo(0f));
            Assert.That(night.CloudShadow, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(night.Butterflies, Is.EqualTo(0));
            Assert.That(day.Butterflies, Is.GreaterThan(0));
        }

        [Test]
        public void Rain_WetsGround_HidesButterflies_ThickensFog()
        {
            var sun = Atmosphere.Compute(Sunny, 0f, 0f, 30f);
            var rain = Atmosphere.Compute(Showers, 0.2f, 0f, 30f);
            Assert.That(rain.Rain, Is.GreaterThan(0.5f));
            Assert.That(rain.Wet, Is.GreaterThanOrEqualTo(0.6f), "đang mưa thì đất ướt ngay");
            Assert.That(rain.Butterflies, Is.EqualTo(0), "mưa bướm trốn");
            Assert.That(rain.Shafts, Is.EqualTo(0f), "mưa không có vệt nắng");
            Assert.That(rain.FogEnd, Is.LessThan(sun.FogEnd), "mưa sương dày");
            Assert.That(sun.Wet, Is.EqualTo(0f));
            // tạnh mưa: đất còn ướt theo WetnessNow
            var after = Atmosphere.Compute(new WeatherNow { Day = WeatherKind.Showers, Cloud01 = 0.4f, Rainbow = true }, 0.7f, 0f, 30f);
            Assert.That(after.Wet, Is.EqualTo(0.7f).Within(1e-4f));
            Assert.That(after.Rain, Is.EqualTo(0f));
        }

        [Test]
        public void ChimneySmoke_AtMealTimes_PondMist_AtDawn()
        {
            Assert.Greater(Atmosphere.ChimneySmoke(18.3f), 0.9f, "chiều tối đỏ lửa");
            Assert.Greater(Atmosphere.ChimneySmoke(7f), 0.9f, "sáng nấu ăn");
            Assert.That(Atmosphere.ChimneySmoke(11.7f), Is.InRange(0.4f, 0.7f), "trưa khói thưa hơn");
            Assert.AreEqual(0f, Atmosphere.ChimneySmoke(14.5f), 1e-4f);
            Assert.AreEqual(0f, Atmosphere.ChimneySmoke(1f), 1e-4f, "khuya tắt bếp");
            Assert.Less(Atmosphere.ChimneySmoke(18.3f, 1f), 0.5f, "mưa: khói thưa");
            Assert.Greater(Atmosphere.PondMist(6f), 0.9f);
            Assert.Greater(Atmosphere.PondMist(6f), Atmosphere.PondMist(8f), "nắng lên sương tan dần");
            Assert.AreEqual(0f, Atmosphere.PondMist(10f), 1e-4f);
            Assert.AreEqual(0f, Atmosphere.PondMist(6f, 1f), 1e-4f, "mưa: không có sương");
            Assert.Less(Atmosphere.PondMist(6f, 0f, 1f), 0.5f, "gió to: sương không đọng");
            for (float h = 0f; h < 24f; h += 0.05f)   // không nhảy cóc
            {
                Assert.Less(Math.Abs(Atmosphere.ChimneySmoke(h + 0.05f) - Atmosphere.ChimneySmoke(h)), 0.15f);
                Assert.Less(Math.Abs(Atmosphere.PondMist(h + 0.05f) - Atmosphere.PondMist(h)), 0.15f);
            }
        }

        [Test]
        public void SunShafts_StrongestWhenSunIsSlanted()
        {
            var morning = Atmosphere.Compute(Sunny, 0f, 0f, 30f);
            Assert.That(Atmosphere.Compute(Sunny, 0f, 0f, 10f).Shafts, Is.EqualTo(0f), "mặt trời sát chân trời: vệt nắng nằm ngang thành dải mờ vắt qua vườn, tắt");
            var noon = Atmosphere.Compute(Sunny, 0f, 0f, 75f);
            var set = Atmosphere.Compute(Sunny, 0f, 0f, 0f);
            Assert.That(morning.Shafts, Is.GreaterThan(noon.Shafts));
            Assert.That(noon.Shafts, Is.GreaterThan(0f), "trưa vẫn còn chút vệt nắng");
            Assert.That(set.Shafts, Is.EqualTo(0f), "mặt trời dưới chân trời thì tắt");
            var overcast = Atmosphere.Compute(new WeatherNow { Day = WeatherKind.Cloudy, Cloud01 = 0.95f }, 0f, 0f, 30f);
            Assert.That(overcast.Shafts, Is.LessThan(morning.Shafts * 0.3f), "u ám thì gần như không có vệt nắng");
        }

        [Test]
        public void CloudShadows_VisibleOnPartlyCloudyDays()
        {
            var sun = Atmosphere.Compute(Sunny, 0f, 0f, 45f);
            var cloud = Atmosphere.Compute(Cloudy, 0f, 0f, 45f);
            var overcast = Atmosphere.Compute(new WeatherNow { Day = WeatherKind.Cloudy, Cloud01 = 1f }, 0f, 0f, 45f);
            Assert.That(sun.CloudShadow, Is.GreaterThan(0.2f), "trời nắng có vài đám mây in bóng trôi qua");
            Assert.That(cloud.CloudShadow, Is.GreaterThan(0.2f));
            Assert.That(overcast.CloudShadow, Is.LessThan(cloud.CloudShadow), "u ám hẳn: nắng đã yếu, bóng mây nhạt");
            Assert.That(cloud.CloudSpeed, Is.GreaterThan(0f));
            Assert.That(Atmosphere.Compute(Cloudy, 0f, 0f, 45f).Butterflies, Is.LessThan(sun.Butterflies + 1));
        }

        // ------------------------------------------------------------------ độ lay model AI

        [Test]
        public void WindProfiles_PlantsSway_StoneAndFenceStill()
        {
            Assert.That(WindProfiles.For(PropKind.Flower).Moves, Is.True);
            Assert.That(WindProfiles.For(PropKind.Tree, "Tree_Oak").Moves, Is.True);
            Assert.That(WindProfiles.For(PropKind.Reeds).Sway, Is.GreaterThan(WindProfiles.For(PropKind.Tree, "Tree_Oak").Sway));
            Assert.That(WindProfiles.For(PropKind.Tree, "Tree_Willow").Sway, Is.GreaterThan(WindProfiles.For(PropKind.Tree, "Tree_Pine").Sway));
            Assert.That(WindProfiles.For(PropKind.Rock).Moves, Is.False);
            Assert.That(WindProfiles.For(PropKind.FencePost).Moves, Is.False);
            Assert.That(WindProfiles.For(PropKind.House).Moves, Is.False);
            Assert.That(WindProfiles.For(PropKind.SteppingStone).Moves, Is.False);
        }

        [Test]
        public void WindBake_TrunkStill_CanopyEdgeSwaysMost()
        {
            var prof = WindProfiles.For(PropKind.Tree, "Tree_Oak");
            var min = new Vector3(-2f, 0f, -2f);
            var max = new Vector3(2f, 5f, 2f);
            float root = WindBake.Weight(new Vector3(0f, 0f, 0f), min, max, prof);
            float trunk = WindBake.Weight(new Vector3(0.1f, 1.2f, 0f), min, max, prof);
            float core = WindBake.Weight(new Vector3(0f, 4.2f, 0f), min, max, prof);
            float edge = WindBake.Weight(new Vector3(1.9f, 4.2f, 0f), min, max, prof);
            float top = WindBake.Weight(new Vector3(0f, 5f, 0f), min, max, prof);
            Assert.That(root, Is.EqualTo(0f), "gốc cây không lay");
            Assert.That(trunk, Is.EqualTo(0f), "thân dưới không lay");
            Assert.That(edge, Is.GreaterThan(core), "mép tán lay hơn lõi tán");
            Assert.That(top, Is.GreaterThan(core));
            Assert.That(edge, Is.LessThanOrEqualTo(1f));
            Assert.That(WindBake.Weight(new Vector3(1f, 4f, 0f), min, max, WindProfiles.For(PropKind.Rock)), Is.EqualTo(0f));
        }

        [Test]
        public void WindBake_FlowerTopSways_PhasesVaryByCluster()
        {
            var prof = WindProfiles.For(PropKind.Flower);
            var min = new Vector3(-0.2f, 0f, -0.2f);
            var max = new Vector3(0.2f, 0.5f, 0.2f);
            var pts = new List<Vector3>();
            for (int i = 0; i < 40; i++) pts.Add(new Vector3((i % 5) * 0.4f - 1f, (i / 5) * 0.06f, (i % 7) * 0.3f - 1f));
            var w = WindBake.Bake(pts, min, max, prof);
            Assert.That(w.Length, Is.EqualTo(pts.Count));
            Assert.That(WindBake.Weight(new Vector3(0f, 0.5f, 0f), min, max, prof), Is.GreaterThan(0.9f), "bông hoa trên ngọn lay mạnh");
            var phases = new HashSet<float>();
            foreach (var v in w)
            {
                Assert.That(v.X, Is.InRange(0f, 1f));
                Assert.That(v.Y, Is.InRange(0f, 1f));
                phases.Add((float)Math.Round(v.Y, 3));
            }
            Assert.That(phases.Count, Is.GreaterThan(5), "các cụm lay lệch nhịp nhau");
            Assert.That(WindBake.Bake(pts, min, max, prof)[7], Is.EqualTo(w[7]), "tất định");
        }

        // ------------------------------------------------------------------ bướm

        private static readonly Vector2 GardenMin = new Vector2(-10f, -10f), GardenMax = new Vector2(10f, 10f);

        private static List<Vector3> Flowers() => new List<Vector3>
        {
            new Vector3(2f, 0.4f, 1f), new Vector3(-3f, 0.35f, 4f), new Vector3(5f, 0.5f, -2f), new Vector3(-1f, 0.3f, -6f),
        };

        [Test]
        public void Butterfly_FliesToFlowers_PerchesAndFlaps()
        {
            var b = new ButterflyFlight(7, GardenMin, GardenMax);
            var flowers = Flowers();
            bool perched = false, wingMoved = false;
            float minWing = 1f, maxWing = 0f;
            for (int i = 0; i < 60 * 60 && !perched; i++)
            {
                b.Step(1f / 60f, flowers, null, true);
                minWing = Math.Min(minWing, b.Wing);
                maxWing = Math.Max(maxWing, b.Wing);
                if (b.State == ButterflyFlight.Mode.Perched) perched = true;
                Assert.That(b.Pos.X, Is.InRange(GardenMin.X - 0.01f, GardenMax.X + 0.01f));
                Assert.That(b.Pos.Z, Is.InRange(GardenMin.Y - 0.01f, GardenMax.Y + 0.01f));
            }
            wingMoved = maxWing - minWing > 0.8f;
            Assert.That(perched, Is.True, "bướm đậu được lên 1 khóm hoa trong 60 giây");
            Assert.That(wingMoved, Is.True, "cánh vỗ (khép mở)");
            Assert.That(b.Target, Is.InRange(0, flowers.Count - 1));
            Assert.That(Vector3.Distance(b.Pos, flowers[b.Target]), Is.LessThan(0.1f), "đậu ngay trên hoa");
        }

        [Test]
        public void Butterfly_StartledByPet()
        {
            var b = new ButterflyFlight(3, GardenMin, GardenMax);
            var flowers = Flowers();
            for (int i = 0; i < 60 * 90 && b.State != ButterflyFlight.Mode.Perched; i++) b.Step(1f / 60f, flowers, null, true);
            Assert.That(b.State, Is.EqualTo(ButterflyFlight.Mode.Perched));
            var at = b.Pos;
            b.Step(1f / 60f, flowers, at + new Vector3(0.3f, 0f, 0f), true);
            Assert.That(b.State, Is.EqualTo(ButterflyFlight.Mode.Flying), "bé lại gần, bướm giật mình bay đi");
            for (int i = 0; i < 30; i++) b.Step(1f / 60f, flowers, null, true);
            Assert.That(b.Pos.Y, Is.GreaterThan(at.Y), "bay vụt lên");
        }

        [Test]
        public void Butterfly_LeavesAtNightOrRain_ComesBack()
        {
            var b = new ButterflyFlight(11, GardenMin, GardenMax);
            var flowers = Flowers();
            for (int i = 0; i < 120; i++) b.Step(1f / 60f, flowers, null, true);
            Assert.That(b.State, Is.Not.EqualTo(ButterflyFlight.Mode.Gone));
            for (int i = 0; i < 60 * 30 && b.State != ButterflyFlight.Mode.Gone; i++) b.Step(1f / 60f, flowers, null, false);
            Assert.That(b.State, Is.EqualTo(ButterflyFlight.Mode.Gone), "tối / mưa bướm bay đi");
            b.Step(1f / 60f, flowers, null, true);
            Assert.That(b.State, Is.EqualTo(ButterflyFlight.Mode.Flying), "nắng lên bướm bay về");
        }

        [Test]
        public void Butterfly_WandersWithoutFlowers()
        {
            var b = new ButterflyFlight(5, GardenMin, GardenMax);
            var none = new List<Vector3>();
            var start = Vector3.Zero;
            for (int i = 0; i < 60 * 20; i++)
            {
                b.Step(1f / 60f, none, null, true);
                if (i == 10) start = b.Pos;
                Assert.That(float.IsNaN(b.Pos.X), Is.False);
            }
            Assert.That(b.State, Is.EqualTo(ButterflyFlight.Mode.Flying));
            Assert.That(Vector3.Distance(start, b.Pos), Is.GreaterThan(0.5f), "không có hoa thì bay lang thang");
        }

        // ------------------------------------------------------------------ vệt sóng khi bơi

        [Test]
        public void WakeTrail_LeavesFadingPointsBehindSwimmer()
        {
            var w = new WakeTrail();
            var p = new Vector3(0f, 0f, 0f);
            for (int i = 0; i < 120; i++)
            {
                p += new Vector3(0.6f / 60f, 0f, 0f);
                w.Step(1f / 60f, p, 1f);
            }
            var a = w.Get(0);
            var c = w.Get(WakeTrail.Count - 1);
            Assert.That(a.W, Is.GreaterThan(0.3f), "vệt sóng ngay sau lưng còn rõ");
            Assert.That(a.X, Is.LessThan(p.X), "vệt sóng nằm sau lưng");
            Assert.That(c.X, Is.LessThan(a.X), "điểm cũ hơn xa hơn");
            Assert.That(c.W, Is.LessThan(a.W), "điểm cũ nhạt hơn");
            for (int i = 0; i < 60 * 4; i++) w.Step(1f / 60f, p, 0f);
            for (int i = 0; i < WakeTrail.Count; i++) Assert.That(w.Get(i).W, Is.EqualTo(0f), "lên bờ vệt sóng tan hết");
        }

        [Test]
        public void WakeTrail_NoTrailWhenStill()
        {
            var w = new WakeTrail();
            for (int i = 0; i < 200; i++) w.Step(1f / 60f, new Vector3(1f, 0f, 1f), 1f);
            for (int i = 0; i < WakeTrail.Count; i++) Assert.That(w.Get(i).W, Is.EqualTo(0f));
        }

        // ------------------------------------------------------------------ lá rơi

        [Test]
        public void Leaf_FallsWithWind_LandsOnGround()
        {
            var l = new DriftLeaf { Pos = new Vector3(0f, 3f, 0f), Life = 30f, TumbleSpeed = 200f, Seed = 3 };
            float t = 0f;
            for (int i = 0; i < 60 * 20 && l.State == DriftLeaf.Mode.Falling; i++, t += 1f / 60f)
                LeafPhysics.Step(ref l, 1f / 60f, new Vector3(1f, 0f, 0f), 0f, null, Vector3.Zero, t);
            Assert.That(l.State, Is.EqualTo(DriftLeaf.Mode.Resting));
            Assert.That(l.Pos.X, Is.GreaterThan(1f), "gió thổi lá dạt đi");
            Assert.That(t, Is.GreaterThan(2f), "lá rơi chậm, không rơi như đá");
        }

        [Test]
        public void Leaf_FloatsOnPond_DriftsWithWindAndFlow()
        {
            var l = new DriftLeaf { Pos = new Vector3(0f, 1f, 0f), Life = 10f, TumbleSpeed = 150f, Seed = 9 };
            float t = 0f;
            for (int i = 0; i < 60 * 20 && l.State == DriftLeaf.Mode.Falling; i++, t += 1f / 60f)
                LeafPhysics.Step(ref l, 1f / 60f, new Vector3(0.5f, 0f, 0f), -0.6f, 0f, Vector3.Zero, t);
            Assert.That(l.State, Is.EqualTo(DriftLeaf.Mode.Floating), "rơi xuống hồ thì nổi");
            Assert.That(l.Life, Is.GreaterThan(10f), "nổi trôi lâu");
            float x0 = l.Pos.X;
            for (int i = 0; i < 60 * 5; i++, t += 1f / 60f)
            {
                LeafPhysics.Step(ref l, 1f / 60f, new Vector3(0.5f, 0f, 0f), -0.6f, 0f, new Vector3(0.2f, 0f, 0f), t);
                Assert.That(l.Pos.Y, Is.EqualTo(0.01f).Within(0.01f), "nổi trên mặt nước");
            }
            Assert.That(l.Pos.X, Is.GreaterThan(x0 + 0.3f), "trôi theo gió + dòng chảy");
            Assert.That(LeafPhysics.Fade(l), Is.GreaterThan(0.5f));
        }

        [Test]
        public void Leaf_DiesAfterLife()
        {
            var l = new DriftLeaf { Pos = new Vector3(0f, 0.5f, 0f), Life = 3f, Seed = 1 };
            for (int i = 0; i < 60 * 12; i++) LeafPhysics.Step(ref l, 1f / 60f, Vector3.Zero, 0f, null, Vector3.Zero, i / 60f);
            Assert.That(l.State, Is.EqualTo(DriftLeaf.Mode.Dead));
            Assert.That(LeafPhysics.Fade(l), Is.EqualTo(0f));
        }

        // ------------------------------------------------------------------ ảnh

        [Test]
        public void CloudShadow_TilesSeamlessly_HasCloudsAndGaps()
        {
            var t = AtmosphereTextures.CloudShadow(64);
            float lo = 1f, hi = 0f, seam = 0f;
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float v = t.Get(x, y, 0);
                lo = Math.Min(lo, v);
                hi = Math.Max(hi, v);
            }
            for (int y = 0; y < 64; y++) seam = Math.Max(seam, Math.Abs(t.Get(0, y, 0) - t.Get(63, y, 0)));
            Assert.That(lo, Is.LessThan(0.25f), "có chỗ trời quang");
            Assert.That(hi, Is.GreaterThan(0.75f), "có đám mây dày");
            Assert.That(seam, Is.LessThan(0.15f), "ghép liền không thấy đường nối");
        }

        [Test]
        public void ButterflyAtlas_FourWingsWithShapeAndColor()
        {
            var t = AtmosphereTextures.ButterflyAtlas(64);
            Assert.That(t.Width, Is.EqualTo(128));
            for (int k = 0; k < AtmosphereTextures.ButterflyKinds; k++)
            {
                var cell = AtmosphereTextures.ButterflyCell(k);
                int ox = (int)(cell.X * 128), oy = (int)(cell.Y * 128);
                int inside = 0;
                float r = 0f, g = 0f, b = 0f;
                for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    if (t.Get(ox + x, oy + y, 3) < 0.5f) continue;
                    inside++;
                    r += t.Get(ox + x, oy + y, 0);
                    g += t.Get(ox + x, oy + y, 1);
                    b += t.Get(ox + x, oy + y, 2);
                }
                Assert.That(inside, Is.InRange(64 * 64 / 5, 64 * 64 * 4 / 5), "loài " + k + " có hình cánh, quanh là trong suốt");
                Assert.That(t.Get(ox + 63, oy + 1, 3), Is.EqualTo(0f), "góc ô trong suốt");
                r /= inside;
                g /= inside;
                b /= inside;
                if (k == 0) Assert.That(r, Is.GreaterThan(b + 0.2f), "bướm vua màu cam");
                if (k == 1) Assert.That(b, Is.GreaterThan(r + 0.2f), "bướm xanh lam");
                if (k == 2) Assert.That(Math.Min(r, Math.Min(g, b)), Is.GreaterThan(0.6f), "bướm trắng");
                if (k == 3) Assert.That(r + g, Is.GreaterThan(b * 2f + 0.6f), "bướm vàng");
            }
            Assert.That(AtmosphereTextures.WingShape(0.01f, 0.5f, 0), Is.LessThan(0.5f), "gốc cánh thu nhỏ vào thân");
        }
    }
}
