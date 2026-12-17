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
    /// Tắm theo bộ não (17/12, Dat): tắm không lặp đi lặp lại — kiểu tắm / cảm giác lúc chạm nước / cách làm khô tùy bộ não lúc đó;
    /// nhúng chân kêu lạnh chỉ thỉnh thoảng; thỉnh thoảng bơi ra xa ngụp cả người; tắm xong có lúc ngồi chờ bạn lau khăn, có lúc chui bụi cọ người.
    /// </summary>
    public class BathMoodTests
    {
        /// <summary>1 bé mèo "trung bình": sợ nước vừa vừa, trời đẹp buổi sáng, còn sức, có bụi cây trong vườn.</summary>
        private static BathMind Cat(float waterLove = 0.4f) => new BathMind
        {
            Species = Species.Cat, Mindset = MindsetKind.Cozy,
            WaterLove = waterLove, Groomer = 0.5f, Social = 0.55f,
            Brave = 0.5f, Playful = 0.5f, Curious = 0.5f, Lazy = 0.4f, Clingy = 0.5f,
            Energy = 80f, Hygiene = 50f, Chill = 0.1f, SunHeat = 0.4f, HasBush = true,
        };

        /// <summary>Tắm `n` lần liền, lần sau nhớ lần trước (như trong vườn).</summary>
        private static List<BathChoice> Run(BathMind m, int n, int seed, bool commanded = false)
        {
            var rng = new System.Random(seed);
            var list = new List<BathChoice>();
            for (int i = 0; i < n; i++)
            {
                m.Commanded = commanded;
                BathChoice c = BathMood.Choose(m, rng.NextDouble(), rng.NextDouble(), rng.NextDouble());
                list.Add(c);
                m.HasLast = true;
                m.LastStyle = c.Style;
                m.LastFeel = c.Feel;
                m.LastDry = c.Dry;
            }
            return list;
        }

        private static float Share(List<BathChoice> l, Func<BathChoice, bool> f)
        {
            int k = 0;
            foreach (BathChoice c in l) if (f(c)) k++;
            return k / (float)l.Count;
        }

        [Test]
        public void CatBaths_AreVaried_DipMostly_SometimesSwimsFar_NotTheSameEveryTime()
        {
            List<BathChoice> l = Run(Cat(), 600, 3);
            float dip = Share(l, c => c.Style == BathStyle.Dip), far = Share(l, c => c.Style == BathStyle.SwimFar), wade = Share(l, c => c.Style == BathStyle.Wade);
            Assert.That(dip, Is.InRange(0.45f, 0.85f), "mèo vẫn chủ yếu nhúng chân");
            Assert.That(far, Is.InRange(0.04f, 0.25f), "thỉnh thoảng bơi hẳn ra xa tắm cả người");
            Assert.That(wade, Is.GreaterThan(0.05f), "có lúc dạn nước lội xuống");
            int same = 0, coldTwice = 0, cold = 0;
            for (int i = 1; i < l.Count; i++)
            {
                if (l[i].Style == l[i - 1].Style && l[i].Feel == l[i - 1].Feel && l[i].Dry == l[i - 1].Dry) same++;
                if (l[i].Feel == BathFeel.Cold)
                {
                    cold++;
                    if (l[i - 1].Feel == BathFeel.Cold) coldTwice++;
                }
            }
            Assert.That(same / (float)(l.Count - 1), Is.LessThan(0.2f), "hiếm khi 2 lần tắm y hệt nhau");
            Assert.That(cold / (float)l.Count, Is.InRange(0.08f, 0.45f), "kêu lạnh chỉ là 1 trong nhiều cảm giác");
            Assert.That(coldTwice / (float)Math.Max(1, cold), Is.LessThan(0.3f), "hiếm khi 2 lần liền đều kêu lạnh");
            foreach (BathFeel f in Enum.GetValues(typeof(BathFeel))) Assert.That(Share(l, c => c.Feel == f), Is.GreaterThan(0.05f), "có lúc " + f);
        }

        [Test]
        public void Brain_AndWeather_ShapeTheBath()
        {
            BathMind hot = Cat(0.55f);
            hot.SunHeat = 0.95f;
            hot.Mindset = MindsetKind.Playful;
            BathMind cold = Cat(0.25f);
            cold.Chill = 0.9f;
            cold.Raining = true;
            cold.SunHeat = 0f;
            float deepHot = Share(Run(hot, 500, 5), c => c.Style != BathStyle.Dip);
            float deepCold = Share(Run(cold, 500, 5), c => c.Style != BathStyle.Dip);
            Assert.That(deepHot, Is.GreaterThan(deepCold * 2.5f), "nắng gắt + mê nước + ham chơi: dám xuống sâu hơn hẳn trời mưa lạnh");
            Assert.That(Share(Run(cold, 500, 6), c => c.Feel == BathFeel.Cold), Is.GreaterThan(Share(Run(hot, 500, 6), c => c.Feel == BathFeel.Cold) * 2f),
                "trời lạnh mới hay kêu lạnh");

            BathMind tired = Cat(0.7f);
            tired.Energy = 15f;
            Assert.AreEqual(0f, Share(Run(tired, 300, 7), c => c.Style == BathStyle.SwimFar), "mệt thì không bơi xa");

            BathMind dog = Cat(0.6f);
            dog.Species = Species.Dog;
            List<BathChoice> d = Run(dog, 500, 8);
            Assert.That(Share(d, c => c.Style == BathStyle.Wade), Is.GreaterThan(0.35f), "chó vẫn lội là chính");
            Assert.That(Share(d, c => c.Style == BathStyle.SwimFar), Is.InRange(0.08f, 0.4f), "chó mê nước hay bơi ra xa hơn mèo");
            BathMind bird = Cat();
            bird.Species = Species.Sparrow;
            foreach (BathChoice c in Run(bird, 300, 9))
                Assert.IsTrue(c.Style == BathStyle.Splash || c.Style == BathStyle.Dip, "chim không bơi: " + c);
        }

        [Test]
        public void Drying_TowelWhenYouAreThere_BushOnlySometimes_SunOnHotDays()
        {
            List<BathChoice> mine = Run(Cat(), 600, 11, commanded: true), self = Run(Cat(), 600, 11, commanded: false);
            float towelMine = Share(mine, c => c.Dry == BathDry.Towel), towelSelf = Share(self, c => c.Dry == BathDry.Towel);
            Assert.That(towelMine, Is.InRange(0.15f, 0.6f), "bạn bảo bé đi tắm: có lúc bé ngồi chờ bạn lau khăn");
            Assert.That(towelMine, Is.GreaterThan(towelSelf * 3f), "bé tự đi tắm thì ít khi chờ lau");
            float bush = Share(self, c => c.Dry == BathDry.Bush);
            Assert.That(bush, Is.InRange(0.04f, 0.35f), "chui bụi cọ người: thỉnh thoảng thôi");
            int bushTwice = 0, bushes = 0;
            for (int i = 1; i < self.Count; i++)
                if (self[i].Dry == BathDry.Bush)
                {
                    bushes++;
                    if (self[i - 1].Dry == BathDry.Bush) bushTwice++;
                }
            Assert.That(bushTwice / (float)Math.Max(1, bushes), Is.LessThan(0.25f), "không lần nào tắm xong cũng chui bụi");
            Assert.That(Share(self, c => c.Dry == BathDry.Groom), Is.GreaterThan(0.3f), "tự liếm lông vẫn là chính");

            BathMind rain = Cat();
            rain.Raining = true;
            BathMind noBush = Cat();
            noBush.HasBush = false;
            BathMind snake = Cat();
            snake.Species = Species.Snake;
            BathMind bird = Cat();
            bird.Species = Species.Chicken;
            foreach (BathMind m in new[] { rain, noBush, snake, bird })
                Assert.AreEqual(0f, Share(Run(m, 200, 12, true), c => c.Dry == BathDry.Bush), m.Species + " mưa / không bụi / rắn / chim: không chui bụi");
            Assert.AreEqual(0f, Share(Run(snake, 200, 13, true), c => c.Dry == BathDry.Towel), "rắn không cần lau khăn");
            Assert.AreEqual(0f, Share(Run(rain, 200, 14), c => c.Dry == BathDry.Sun), "trời mưa không ra phơi nắng");
            BathMind sunny = Cat();
            sunny.SunHeat = 0.95f;
            Assert.That(Share(Run(sunny, 400, 15), c => c.Dry == BathDry.Sun), Is.GreaterThan(0.1f), "nắng gắt: có lúc ra nằm phơi cho khô");
        }

        [Test]
        public void Seconds_GrowForFarSwimAndTowelWait_PlainIsTheSpeciesHabit()
        {
            Assert.AreEqual(9f, BathMood.Seconds(new BathChoice(BathStyle.Dip, BathFeel.Cold, BathDry.Groom), 9f));
            Assert.AreEqual(9f + BathMood.SwimFarExtraSeconds, BathMood.Seconds(new BathChoice(BathStyle.SwimFar, BathFeel.Happy, BathDry.Groom), 9f));
            Assert.AreEqual(9f + BathMood.TowelWaitSeconds, BathMood.Seconds(new BathChoice(BathStyle.Wade, BathFeel.Happy, BathDry.Towel), 9f));
            foreach (Species s in Enum.GetValues(typeof(Species)))
            {
                BathChoice p = BathChoice.Plain(s);
                Assert.AreEqual(BathRules.StyleOf(s), p.Style);
                Assert.AreEqual(BathDry.Groom, p.Dry);
            }
            Assert.AreEqual(VoiceMood.Grumble, BathRules.Voice(BathFeel.Cold));
            Assert.AreEqual(VoiceMood.Happy, BathRules.Voice(BathFeel.Happy));
        }

        private static GardenTerrain Terrain(out Vector2 entry)
        {
            GardenLayout layout = GardenLayout.CreateDefault();
            entry = layout.Get(ZoneType.Pond).UsePoint;
            return new GardenTerrain(layout);
        }

        [Test]
        public void SwimFar_GoesOutAcrossThePond_DunksTheWholeBody_ThenSwimsBack()
        {
            GardenTerrain t = Terrain(out Vector2 entry);
            foreach (Species s in new[] { Species.Cat, Species.Dog, Species.Tiger, Species.Dragon })
            {
                float body = s == Species.Dragon ? 1f : s == Species.Tiger ? 0.75f : 0.55f;
                var choice = new BathChoice(BathStyle.SwimFar, BathFeel.Happy, BathDry.Groom);
                float secs = BathMood.Seconds(choice, 9f);
                BathPlan far = BathRules.Plan(t, entry, choice, body, secs, 4);
                BathPlan near = BathRules.Plan(t, entry, new BathChoice(BathStyle.Swim, BathFeel.Happy, BathDry.Groom), body, 9f, 4);
                Assert.That(far.Total, Is.LessThanOrEqualTo(secs + 1e-3f), s + ": vừa giờ tắm của bộ não");
                Assert.That(far.Swim.Count, Is.GreaterThan(8), s + ": có vòng bơi xa");
                float reachFar = 0f, reachNear = 0f;
                for (float x = 0f; x <= far.Total; x += 0.05f) reachFar = Math.Max(reachFar, Vector2.Distance(entry, far.PositionAt(x)));
                for (float x = 0f; x <= near.Total; x += 0.05f) reachNear = Math.Max(reachNear, Vector2.Distance(entry, near.PositionAt(x)));
                Assert.That(reachFar, Is.GreaterThan(reachNear + 0.5f), $"{s}: bơi ra xa hẳn ({reachFar:F2} m so với vòng gần {reachNear:F2} m)");
                Assert.That(reachFar, Is.GreaterThan(Vector2.Distance(entry, t.Pond.Center) + 1.2f), s + ": băng qua giữa hồ ra gần bờ bên kia");
                foreach (Vector2 p in far.Swim)
                    Assert.That(t.WaterDepth(p), Is.GreaterThanOrEqualTo(body * 0.75f - 1e-3f), s + ": cả vòng đủ sâu để nổi");

                // ngụp: trong lúc bơi, tới chỗ xa; đỉnh ngụp thì đầu chìm dưới mặt nước
                Assert.That(far.DunkAt, Is.InRange(far.InSeconds, far.InSeconds + far.SoakSeconds - BathPlan.DunkSeconds), s + ": ngụp lúc đang bơi");
                float peak = far.DunkAt + BathPlan.DunkSeconds * 0.5f;
                Vector2 at = far.PositionAt(peak);
                Assert.That(Vector2.Distance(entry, at), Is.GreaterThan(reachFar * 0.75f), s + ": ngụp ở chỗ xa");
                float headTop = far.RootHeight(t, at) - far.Dunk(peak) * body * 0.55f + body;
                Assert.That(headTop, Is.LessThan(t.WaterLevel), s + ": ngụp cả người, đầu chìm hẳn");
                Assert.AreEqual(0f, far.Dunk(far.DunkAt - 0.1f), 1e-4f);
                Assert.AreEqual(0f, far.Dunk(far.DunkAt + BathPlan.DunkSeconds + 0.1f), 1e-4f, "ngụp xong trồi lên");
                Assert.AreEqual(-1f, near.DunkAt, "bơi gần không ngụp");
            }
        }

        [Test]
        public void TowelWait_IsOnTheShore_AfterTheShake_FacingYou()
        {
            GardenTerrain t = Terrain(out Vector2 entry);
            var choice = new BathChoice(BathStyle.Dip, BathFeel.Curious, BathDry.Towel);
            float secs = BathMood.Seconds(choice, 9f);
            BathPlan p = BathRules.Plan(t, entry, choice, 0.55f, secs, 1);
            Assert.AreEqual(BathMood.TowelWaitSeconds, p.DrySeconds, 1e-3f);
            Assert.That(p.Total, Is.LessThanOrEqualTo(secs + 1e-3f));
            float startWait = p.InSeconds + p.SoakSeconds + p.OutSeconds + p.ShakeSeconds;
            Assert.AreEqual(BathStage.Shake, p.StageAt(startWait - 0.05f, out _));
            Assert.AreEqual(BathStage.DryWait, p.StageAt(startWait + 0.1f, out _));
            Assert.AreEqual(BathStage.DryWait, p.StageAt(p.Total - 0.1f, out _));
            Assert.AreEqual(BathStage.Done, p.StageAt(p.Total + 0.05f, out _));
            Assert.AreEqual(0f, Vector2.Distance(p.PositionAt(startWait + 1f), entry), 1e-4f, "ngồi trên bờ");
            Assert.AreEqual(0f, t.WaterDepth(p.PositionAt(startWait + 1f)));
            Assert.That(Vector2.Dot(p.FacingAt(startWait + 1f), -p.Forward()), Is.GreaterThan(0.99f), "quay mặt ra phía bạn");
            BathPlan cold = BathRules.Plan(t, entry, new BathChoice(BathStyle.Dip, BathFeel.Cold, BathDry.Groom), 0.55f, 9f, 1);
            Assert.That(p.SoakSeconds, Is.GreaterThan(cold.SoakSeconds), "tò mò khều nước thì nán lâu hơn rụt chân vì lạnh");
        }

        [Test]
        public void Wetness_RubsDry_UnderTheTowel()
        {
            var w = new PetWetness();
            w.InWater(1f, 0.3f);
            w.InRain(30f, 1f, 0f);
            Assert.That(w.Any, Is.GreaterThan(0.9f));
            for (int i = 0; i < 5; i++) w.Rub(0.11f);
            Assert.That(w.Wet, Is.InRange(0.3f, 0.6f), "lau dần");
            for (int i = 0; i < 6; i++) w.Rub(0.11f);
            Assert.AreEqual(0f, w.Any, 1e-4f, "khoảng 10 lượt xoa là khô");
            Assert.AreEqual(0f, w.Line, 1e-4f);
        }

        [Test]
        public void Towel_IsACleanDrapedClothMesh()
        {
            MeshData m = TowelGen.Towel(3);
            Assert.IsTrue(m.IsValid(out string why), why);
            m.Bounds(out Vector3 min, out Vector3 max);
            Assert.That(max.X - min.X, Is.InRange(TowelGen.Width * 0.85f, TowelGen.Width * 1.1f), "vắt qua lưng: bề ngang co lại vì buông xuống");
            Assert.That(max.Y, Is.LessThan(0.02f), "nằm trên lưng (gốc = chỗ chạm lưng)");
            Assert.That(min.Y, Is.InRange(-TowelGen.Drape * 1.4f, -TowelGen.Drape * 0.7f), "2 mép buông xuống 2 bên hông");
            Assert.That(TowelGen.Sag(0f), Is.EqualTo(0f).Within(1e-5f));
            Assert.That(TowelGen.Sag(TowelGen.Width * 0.25f), Is.LessThan(0f));
            Assert.That(TowelGen.Sag(TowelGen.Width * 0.5f), Is.LessThan(TowelGen.Sag(TowelGen.Width * 0.25f)), "càng ra mép càng buông");
            Assert.AreNotEqual(TowelGen.Paint(0.5f, 0.5f, 1), TowelGen.Paint(0.85f, 0.5f, 1), "có sọc màu gần 2 mép");
        }

        // ------------------------------------------------------------------ nối với bộ não

        [Test]
        public void Brain_AsksTheMindWhenBathing_KnowsYouSentIt_AndGoesToTheBushAfter()
        {
            var f = new GardenFixture();
            f.Pets.Care(NeedType.Energy, 100f);
            bool? sentByYou = null;
            f.Brain.ChooseBath = mine =>
            {
                sentByYou = mine;
                return new BathChoice(BathStyle.SwimFar, BathFeel.Happy, BathDry.Bush);
            };
            Assert.IsTrue(f.Brain.CommandUseZone(ZoneType.Pond, f.Pos));
            for (int i = 0; i < 400 && f.Brain.Activity != PetActivity.Bathing; i++) f.Simulate(0.1f);
            Assert.AreEqual(PetActivity.Bathing, f.Brain.Activity);
            Assert.AreEqual(true, sentByYou, "bạn bảo bé đi tắm");
            Assert.AreEqual(BathStyle.SwimFar, f.Brain.Bath.Style);
            Assert.IsTrue(f.Brain.HasBathed);
            f.Simulate(9f + 1f);
            Assert.AreEqual(PetActivity.Bathing, f.Brain.Activity, "bơi xa: tắm lâu hơn giờ tắm thường");
            f.Simulate(BathMood.SwimFarExtraSeconds);
            Assert.AreEqual(PetActivity.Habit, f.Brain.Activity, "tắm xong đi chui bụi cọ người");
            Assert.AreEqual(HabitKind.BushDry, f.Brain.Habit.Kind);
        }

        [Test]
        public void TowelDry_IsACareMoment_WithMoodAndBond()
        {
            var f = new GardenFixture();
            var done = new List<CareKind>();
            f.Bus.Subscribe<CareDone>(e => { if (e.Result == CareResult.Ok) done.Add(e.Kind); });
            f.Time.Advance(TimeSpan.FromHours(3));   // vui vơi bớt cho thấy được lau thì vui lên
            f.Pets.Tick();
            float mood = f.Pets.Current.Needs.Mood;
            Assert.That(mood, Is.LessThan(99f));
            f.Brain.TowelDried();
            CollectionAssert.Contains(done, CareKind.Towel);
            Assert.That(f.Pets.Current.Needs.Mood, Is.GreaterThan(mood), "được lau khô: vui");
            Assert.AreEqual(HabitService.SecondsOf(HabitKind.BushDry), BathMood.BushDrySeconds);
        }
    }
}
