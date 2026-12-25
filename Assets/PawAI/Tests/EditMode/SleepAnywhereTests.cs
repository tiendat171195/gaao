using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Dat 25/12: "bé có thể tự ngủ bất kì đâu ngoài vườn, trên bãi cỏ, trên ghế gỗ. Chứ ko cần phải vào chòi ngủ. Nếu người chơi gõ 2 lần
    /// vào chòi ngủ thì mới ép vào chòi ngủ". Chạy trên vườn thật (địa hình, cây, bụi, đá như lúc chơi).
    /// </summary>
    public class SleepAnywhereTests
    {
        private static SleepGround _ground;
        private static readonly Vector2 Bench = new Vector2(4.6f, 3.45f);

        private static SleepGround Ground
        {
            get
            {
                if (_ground != null) return _ground;
                var terrain = new GardenTerrain(GardenLayout.CreateDefault());
                SceneryPlan plan = SceneryPlan.Build(terrain);
                return _ground = new SleepGround(terrain.Layout, terrain, plan.Trees, plan.Footprints);
            }
        }

        /// <summary>Bé + bộ não + lớp phản ứng nối như GameBootstrap.</summary>
        private sealed class Yard
        {
            public readonly GardenFixture F;
            public readonly InstinctService In;
            public bool Rain;
            public float Heat;
            public readonly List<CareDone> Done = new List<CareDone>();

            public Yard(ulong seed = 1, GardenFixture f = null)
            {
                F = f ?? new GardenFixture(seed);
                In = new InstinctService(F.Pets, F.Time, F.Bus, F.Layout, new SeededRandom(seed * 31 + 5), utc => utc)
                {
                    Raining = () => Rain, SunHeat = () => Heat, Trees = () => Ground.Trees, Ground = Ground, BenchStand = () => F.Brain.BenchStand,
                };
                F.Brain.BenchStand = Bench;
                F.Brain.BenchCenter = GardenSpots.Decor(DecorKind.Bench);
                F.Brain.ChooseSleep = In.ChooseSleep;
                F.Brain.SleepDisturbed = In.SleepDisturbed;
                F.Brain.SleptWell = In.SleptWell;
                F.Brain.Sense = In.Sense;
                F.Bus.Subscribe<CareDone>(e => Done.Add(e));
                foreach (NeedType n in new[] { NeedType.Satiety, NeedType.Energy, NeedType.Hygiene, NeedType.Mood }) F.Pets.SetNeedForDebug(n, 85f);
            }

            public PetData Pet => F.Pets.Current;
            public Vector2 Hut => F.Layout.Get(ZoneType.Bed).Center;
            public int Count(CareKind k) => Done.Count(e => e.Kind == k && e.Result == CareResult.Ok);

            public void FallAsleep(float energy = 12f)
            {
                F.Pets.SetNeedForDebug(NeedType.Energy, energy);
                for (int i = 0; i < 90 && !Pet.IsSleeping; i++) F.Simulate(1f);
                Assert.IsTrue(Pet.IsSleeping, "buồn ngủ thì phải ngủ được");
            }
        }

        private static readonly Vector2[] Starts =
        {
            new Vector2(0f, -2.5f), new Vector2(3f, -6f), new Vector2(-3f, -8f), new Vector2(-5.5f, -0.9f), new Vector2(3.6f, 3.2f), new Vector2(0f, 7f), new Vector2(7f, -8f),
        };

        private static Dictionary<SleepPlace, int> Pick(int n, Action<Yard> set, bool benchLover, float energy = 18f)
        {
            var count = new Dictionary<SleepPlace, int>();
            foreach (SleepPlace p in Enum.GetValues(typeof(SleepPlace))) count[p] = 0;
            var y = new Yard(3);
            y.In.Recall.Quirks.NapSpot = benchLover ? 1 : 0;
            y.F.Pets.SetNeedForDebug(NeedType.Energy, energy);
            set(y);
            for (int i = 0; i < n; i++) count[y.In.ChooseSleep(Starts[i % Starts.Length]).Place]++;
            return count;
        }

        // ------------------------------------------------------------------ bé tự chọn

        [Test]
        public void SelfSleep_UsesGrassTreeAndBench_NeverTheHut()
        {
            Dictionary<SleepPlace, int> c = Pick(700, y => { }, false), b = Pick(700, y => { }, true);
            TestContext.WriteLine("mê cỏ: " + string.Join(", ", c.Select(k => k.Key + " " + k.Value / 7 + "%")));
            TestContext.WriteLine("mê ghế: " + string.Join(", ", b.Select(k => k.Key + " " + k.Value / 7 + "%")));
            foreach (Dictionary<SleepPlace, int> d in new[] { c, b })
            {
                Assert.AreEqual(0, d[SleepPlace.Hut], "không tự vào chòi");
                Assert.AreEqual(0, d[SleepPlace.None], "lúc nào cũng có chỗ nằm");
                foreach (SleepPlace p in new[] { SleepPlace.Grass, SleepPlace.Tree, SleepPlace.Bench }) Assert.Greater(d[p], 35, p + ": chỗ nào cũng có lúc ngủ");
            }
            Assert.Greater(c[SleepPlace.Grass], c[SleepPlace.Bench], "bé mê cỏ: hay nằm cỏ hơn");
            Assert.Greater(b[SleepPlace.Bench], c[SleepPlace.Bench] * 3 / 2, "bé mê ghế ra ghế nhiều hơn hẳn");
        }

        [Test]
        public void EverySpot_IsFlatDryFree_AndBodyLiesFlush()
        {
            var y = new Yard(9);
            y.F.Pets.SetNeedForDebug(NeedType.Energy, 30f);
            int lawns = 0;
            foreach (bool rain in new[] { false, true })
            {
                y.Rain = rain;
                for (int i = 0; i < 400; i++)
                {
                    SleepSpot s = y.In.ChooseSleep(Starts[i % Starts.Length]);
                    if (s.Place == SleepPlace.Bench || s.Place == SleepPlace.Porch) continue;
                    lawns++;
                    Assert.IsTrue(Ground.CanLie(s.At), s.Place + " " + s.At);
                    Assert.LessOrEqual(Ground.Bump(s.At), SleepGround.MaxBump, "đất dưới thân phẳng: không lún hông, không hở bụng");
                    Assert.AreEqual(ZoneType.None, y.F.Layout.ZoneAt(s.At));
                }
            }
            Assert.Greater(lawns, 300);
        }

        [Test]
        public void Lawn_HasPlentyOfPlacesToLie()
        {
            int ok = 0, all = 0;
            for (float x = -9f; x <= 9f; x += 0.5f)
            for (float z = -12f; z <= 6f; z += 0.5f)
            {
                all++;
                if (Ground.CanLie(new Vector2(x, z))) ok++;
            }
            TestContext.WriteLine(ok + " / " + all + " điểm nằm được");
            Assert.Greater(ok, all / 10, "vườn đủ chỗ để mỗi lần ngủ một nơi");
        }

        [Test]
        public void Rain_OnlyCoveredSpots_StillNotInsideTheHut()
        {
            var y = new Yard(4) { Rain = true };
            y.F.Pets.SetNeedForDebug(NeedType.Energy, 18f);
            for (int i = 0; i < 300; i++)
            {
                SleepSpot s = y.In.ChooseSleep(Starts[i % Starts.Length]);
                Assert.IsTrue(s.Place == SleepPlace.Tree || s.Place == SleepPlace.Porch, "mưa mà nằm " + s.Place);
                Assert.IsFalse(SleepSpots.RainedOut(s.Place, s.At, true, Ground), "chỗ đã chọn thì không bị ướt nữa");
                if (s.Place == SleepPlace.Tree) Assert.GreaterOrEqual(WeatherComfort.Cover(s.At, Ground.Trees, null), SleepSpots.RainCover - 0.001f);
            }
        }

        [Test]
        public void HotSun_PrefersShade_AndExhausted_LiesDownNearby()
        {
            int cool = Pick(700, y => y.Heat = 0f, false)[SleepPlace.Tree], hot = Pick(700, y => y.Heat = 0.9f, false)[SleepPlace.Tree];
            Assert.Greater(hot, cool * 3 / 2, "nắng gắt: hay vào bóng cây hơn");
            Assert.Greater(hot, 350);
            float Far(float energy)
            {
                var y = new Yard(6);
                y.F.Pets.SetNeedForDebug(NeedType.Energy, energy);
                float sum = 0f;
                for (int i = 0; i < 400; i++) sum += Vector2.Distance(Starts[i % Starts.Length], y.In.ChooseSleep(Starts[i % Starts.Length]).At);
                return sum / 400f;
            }
            float spent = Far(3f), fine = Far(50f);
            TestContext.WriteLine($"mệt lả đi {spent:0.0} m, còn khỏe đi {fine:0.0} m");
            Assert.Less(spent, fine * 0.75f, "mệt lả thì nằm gần");
        }

        [Test]
        public void SleptWell_MakesAFavouriteBed_RainMakesItWary()
        {
            Dictionary<SleepPlace, int> before = Pick(700, y => { }, false);
            Dictionary<SleepPlace, int> after = Pick(700, y => { for (int i = 0; i < 6; i++) y.In.SleptWell(SleepPlace.Bench); }, false);
            Assert.Greater(after[SleepPlace.Bench], before[SleepPlace.Bench] * 5 / 4, "ngủ ngon ở ghế nhiều lần: thành chỗ ngủ quen");
            var yard = new Yard(2);
            yard.In.SleptWell(SleepPlace.Hut);
            Assert.AreEqual(0f, RecallRules.Affinity(yard.In.Recall, InstinctService.NapKey(SleepPlace.Hut)), "chòi do bạn bảo vào: không tính là bé chọn");
        }

        // ------------------------------------------------------------------ cả giấc ngủ

        [Test]
        public void FullNap_SameEnergyAndPoints_WhereverItSleeps()
        {
            float Rest(bool hut, out int sleeps, out float care)
            {
                var y = new Yard(8);
                if (hut)
                {
                    y.F.Pets.SetNeedForDebug(NeedType.Energy, 12f);
                    y.F.Brain.CommandGoTo(y.Hut, y.F.Pos, out _);
                    y.F.Simulate(30f);
                }
                else y.FallAsleep();
                Assert.AreEqual(hut, y.F.Brain.SleepingAt == SleepPlace.Hut);
                y.F.Pets.SetNeedForDebug(NeedType.Energy, 12f);
                y.F.Time.Advance(TimeSpan.FromHours(2));
                y.F.Pets.Tick();
                sleeps = y.Count(CareKind.Sleep);
                care = y.Pet.Growth.Training.Care;
                return y.Pet.Needs.Energy;
            }
            float grass = Rest(false, out int s1, out float c1), inHut = Rest(true, out int s2, out float c2);
            Assert.AreEqual(inHut, grass, 0.01f, "hồi năng lượng như nhau");
            Assert.AreEqual(1, s1);
            Assert.AreEqual(1, s2);
            Assert.AreEqual(c2, c1, 0.001f, "điểm Chăm sóc như nhau");
        }

        [Test]
        public void RainStarts_MovesToDrySpot_AndGoesOnSleeping_WithoutCountingTwice()
        {
            var y = new Yard(5);
            y.F.Pos = new Vector2(3f, -6f);
            SleepSpot open = default;
            y.F.Brain.ChooseSleep = p => open = new SleepSpot(SleepPlace.Grass, p);
            y.FallAsleep();
            Assert.AreEqual(SleepPlace.Grass, y.F.Brain.SleepingAt);
            y.Rain = true;
            for (int i = 0; i < 60 && !(y.Pet.IsSleeping && y.F.Brain.SleepingAt != SleepPlace.Grass); i++) y.F.Simulate(0.5f);
            Assert.IsTrue(y.F.Brain.SleepingAt == SleepPlace.Tree || y.F.Brain.SleepingAt == SleepPlace.Porch, "chạy vào chỗ khô ngủ tiếp, không phải chòi");
            Assert.AreEqual(1, y.Count(CareKind.Sleep), "vẫn là 1 giấc");
            Assert.AreEqual(0, y.Count(CareKind.Wake));
            Assert.AreEqual(WakeReason.None, y.F.Brain.LastWake);
            Vector2 at = y.F.Pos;
            y.F.Simulate(60f);
            Assert.IsTrue(y.Pet.IsSleeping, "khô rồi thì ngủ yên");
            Assert.Less(Vector2.Distance(at, y.F.Pos), 0.01f);
        }

        [Test]
        public void TiredOnTheBench_DozesOffRightThere()
        {
            var y = new Yard(5);
            y.F.Pets.SetNeedForDebug(NeedType.Energy, 15f);
            y.F.Brain.CommandUseZone(ZoneType.Bench, y.F.Pos);
            for (int i = 0; i < 60 && !y.Pet.IsSleeping; i++) y.F.Simulate(0.5f);
            Assert.AreEqual(SleepPlace.Bench, y.F.Brain.SleepingAt, "ngồi ghế mà buồn ngủ: ngủ gật luôn trên ghế, không nhảy xuống");
        }

        [Test]
        public void Reopen_PetIsWhereItFellAsleep_OldSaveMeansHut()
        {
            var y = new Yard(5);
            y.F.Brain.ChooseSleep = p => new SleepSpot(SleepPlace.Bench, Bench);
            y.FallAsleep();
            var again = new GardenFixture(2, y.F.Save, y.F.Time);
            Assert.AreEqual(SleepPlace.Bench, again.Brain.SleepingAt);
            Assert.Less(Vector2.Distance(Bench, new Vector2(again.Pets.Current.SleepX, again.Pets.Current.SleepZ)), 0.25f);
            y.Pet.SleepPlace = SleepPlace.None;   // file trước 25/12
            y.F.Pets.Save();
            Assert.AreEqual(SleepPlace.Hut, new GardenFixture(2, y.F.Save, y.F.Time).Brain.SleepingAt, "file cũ: hồi đó chỉ ngủ trong chòi");
            y.F.Care.Wake();
            Assert.AreEqual(SleepPlace.None, y.F.Brain.SleepingAt);
        }

        // ------------------------------------------------------------------ chạm 2 lần vào chòi

        [Test]
        public void DoubleTapHut_WhileAsleepOutside_WalksIn_AndKeepsSleeping()
        {
            var y = new Yard(5);
            y.FallAsleep();
            Vector2 spot = y.F.Pos;
            Assert.IsFalse(y.F.Brain.CommandMoveTo(y.Hut, y.F.Pos), "chạm 1 lần: bé ngủ yên");
            y.F.Simulate(1f);
            Assert.IsTrue(y.Pet.IsSleeping);
            Assert.IsTrue(y.F.Brain.CommandGoTo(y.Hut, y.F.Pos, out ZoneType zone), "chạm 2 lần vào chòi: bé nghe");
            Assert.AreEqual(ZoneType.Bed, zone);
            Assert.AreEqual(SleepPlace.Hut, y.F.Brain.SleepGoal);
            y.F.Simulate(30f);
            Assert.AreEqual(SleepPlace.Hut, y.F.Brain.SleepingAt);
            Assert.Less(Vector2.Distance(y.F.Pos, y.F.Layout.Get(ZoneType.Bed).UsePoint), 0.5f);
            Assert.AreNotEqual(spot, y.F.Pos);
            Assert.AreEqual(1, y.Count(CareKind.Sleep), "ngủ tiếp giấc đó, không cộng điểm lần 2");
            Assert.AreEqual(0f, RecallRules.Affinity(y.In.Recall, "act:wake"), "không tính là bị đánh thức: không dỗi");
            Assert.IsFalse(y.F.Brain.CommandGoTo(y.Hut, y.F.Pos, out _), "đang ở trong chòi rồi: cứ ngủ");
            Assert.IsTrue(y.Pet.IsSleeping);
            Assert.IsFalse(y.F.Brain.CommandGoTo(new Vector2(0f, -4f), y.F.Pos, out _), "chỗ khác: đang ngủ vẫn không nghe");
        }

        [Test]
        public void DoubleTapHut_ForcesEvenAWideAwakePet_ButGivesNoPoints()
        {
            var y = new Yard(5);
            y.F.Pets.SetNeedForDebug(NeedType.Energy, 100f);
            float care = y.Pet.Growth.Training.Care;
            Assert.IsTrue(y.F.Brain.CommandGoTo(y.Hut, y.F.Pos, out _));
            for (int i = 0; i < 60 && !y.Pet.IsSleeping; i++) y.F.Simulate(0.5f);
            Assert.AreEqual(SleepPlace.Hut, y.F.Brain.SleepingAt, "ép vào thì phải vào");
            Assert.AreEqual(0, y.Count(CareKind.Sleep), "chưa buồn ngủ mà bị bắt nằm: không phải 1 giấc ngủ");
            Assert.AreEqual(1, y.Count(CareKind.LieDown));
            Assert.AreEqual(care, y.Pet.Growth.Training.Care, 0.001f);
            y.F.Simulate(y.F.Cfg.ForcedRestSeconds - 10f);
            Assert.IsTrue(y.Pet.IsSleeping, "nằm một lúc, không bật dậy ngay");
            y.F.Simulate(15f);
            Assert.IsFalse(y.Pet.IsSleeping, "tỉnh như sáo thì nằm chán rồi dậy");
        }

        [Test]
        public void DoubleTapHut_SleepyAwakePet_CountsAsANormalSleep_AndWakingByTapStillWorks()
        {
            var y = new Yard(5);
            y.F.Pets.SetNeedForDebug(NeedType.Energy, 50f);
            Assert.IsTrue(y.F.Brain.CommandGoTo(y.Hut, y.F.Pos, out _));
            for (int i = 0; i < 60 && !y.Pet.IsSleeping; i++) y.F.Simulate(0.5f);
            Assert.AreEqual(SleepPlace.Hut, y.F.Brain.SleepingAt);
            Assert.AreEqual(1, y.Count(CareKind.Sleep));
            Assert.AreEqual(PetTapResult.Nudged, y.F.Brain.OnTapped());
            Assert.AreEqual(PetTapResult.Woke, y.F.Brain.OnTapped());
            Assert.AreEqual(SleepPlace.None, y.F.Brain.SleepingAt);
        }

        [Test]
        public void SickPet_RestsOutside_BlanketStillCounts()
        {
            var y = new Yard(5);
            y.F.Pets.SetNeglectForDebug(y.F.Pets.Config.Health.SickAfterHours + 1);
            y.FallAsleep(30f);
            Assert.AreNotEqual(SleepPlace.Hut, y.F.Brain.SleepingAt);
            Assert.IsTrue(y.F.Health.CarefulDone(CarefulCareKind.Blanket), "ốm nằm nghỉ ở đâu cũng được đắp chăn như trước, chữa bệnh không khó hơn");
        }
    }
}
