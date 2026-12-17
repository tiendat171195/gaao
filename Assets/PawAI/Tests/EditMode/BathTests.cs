using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Phase 21.5: tắm thật ở hồ sâu — mỗi loài một kiểu (nhúng chân, té nước, lội, bơi, ngâm), chỗ ngâm đúng độ sâu thật của hồ,
    /// bơi thì nổi lên chỉ ló đầu, đường đi mượt không dịch chuyển tức thời, không trèo bờ đá, vừa thời gian tắm của bộ não; lông ướt
    /// tới mực nước, lắc mình rũ bớt, khô dần.
    /// </summary>
    public class BathTests
    {
        /// <summary>Chiều cao thân (m) đại diện từng loài lúc trưởng thành (Unity đo thật từ hình bé).</summary>
        private static readonly Dictionary<Species, float> Body = new Dictionary<Species, float>
        {
            { Species.Cat, 0.55f }, { Species.Dog, 0.6f }, { Species.Tiger, 0.75f }, { Species.Fox, 0.52f }, { Species.Rabbit, 0.45f },
            { Species.Bear, 0.85f }, { Species.Chicken, 0.5f }, { Species.Sparrow, 0.35f }, { Species.Eagle, 0.6f },
            { Species.Snake, 0.3f }, { Species.Turtle, 0.35f }, { Species.Dragon, 1.0f },
        };

        private const float Seconds = 9f;

        private static GardenTerrain Make(out Vector2 entry)
        {
            GardenLayout layout = GardenLayout.CreateDefault();
            entry = layout.Get(ZoneType.Pond).UsePoint;
            return new GardenTerrain(layout);
        }

        private static IEnumerable<Species> AllSpecies()
        {
            foreach (Species s in Enum.GetValues(typeof(Species))) yield return s;
        }

        [Test]
        public void EverySpecies_HasABathStyle_AndEveryStyleIsUsed()
        {
            var used = new HashSet<BathStyle>();
            foreach (Species s in AllSpecies()) used.Add(BathRules.StyleOf(s));
            foreach (BathStyle st in Enum.GetValues(typeof(BathStyle)))   // bơi xa (17/12) không là kiểu quen của loài nào: bộ não thỉnh thoảng mới chọn
                Assert.AreEqual(st != BathStyle.SwimFar, used.Contains(st), "có loài tắm kiểu " + st);
            Assert.AreEqual(BathStyle.Dip, BathRules.StyleOf(Species.Cat), "mèo sợ nước: chỉ nhúng chân");
            Assert.AreEqual(BathStyle.Splash, BathRules.StyleOf(Species.Sparrow), "chim tắm chỗ nông, xòe cánh té nước");
            Assert.AreEqual(BathStyle.Wade, BathRules.StyleOf(Species.Dog), "chó lội ngập bụng");
            Assert.AreEqual(BathStyle.Swim, BathRules.StyleOf(Species.Tiger), "hổ bơi giỏi");
            Assert.AreEqual(BathStyle.Soak, BathRules.StyleOf(Species.Dragon), "rồng ngâm mình");
            Assert.AreEqual(VoiceMood.Grumble, BathRules.Mood(BathStyle.Dip), "mèo nhúng chân: cằn nhằn (không có câu viết sẵn)");
        }

        [Test]
        public void SoakSpot_IsInTheWater_AtTheDepthOfTheStyle()
        {
            GardenTerrain t = Make(out Vector2 entry);
            Assert.AreEqual(0f, t.WaterDepth(entry), "bắt đầu từ bãi cát khô");
            foreach (Species s in AllSpecies())
            {
                BathPlan p = BathRules.Plan(t, entry, s, Body[s], Seconds);
                BathStyle st = p.Style;
                Assert.IsTrue(t.Pond.Contains(p.Soak), s + ": chỗ ngâm ở trong hồ");
                float target = Math.Min(BathRules.TargetDepth(st, p.BodyHeight), 1.15f);
                Assert.GreaterOrEqual(p.SoakDepth, target - 0.03f, s + ": đủ sâu cho kiểu " + st);
                if (st == BathStyle.Dip || st == BathStyle.Splash)
                    Assert.Less(p.SoakDepth, 0.15f, s + ": chỉ chỗ nước nông");
                if (st == BathStyle.Swim)
                    Assert.Greater(p.SoakDepth, 0.85f * p.BodyHeight, s + ": chỗ bơi sâu hơn thân");
            }
        }

        [Test]
        public void Plan_FitsTheBrainBathTime_StagesInOrder()
        {
            GardenTerrain t = Make(out Vector2 entry);
            foreach (Species s in AllSpecies())
            {
                BathPlan p = BathRules.Plan(t, entry, s, Body[s], Seconds);
                Assert.LessOrEqual(p.Total, Seconds + 1e-3f, s + ": không dài hơn thời gian tắm của bộ não");
                Assert.Greater(p.Total, 4.5f, s + ": tắm đủ lâu để bạn kịp xem");
                Assert.Greater(p.SoakSeconds, 1.5f, s + ": có đoạn ngâm / bơi / té nước");
                BathStage last = BathStage.WadeIn;
                for (float time = 0f; time <= p.Total + 0.5f; time += 0.05f)
                {
                    BathStage st = p.StageAt(time, out float k);
                    Assert.GreaterOrEqual((int)st, (int)last, s + ": đoạn đi đúng thứ tự");
                    Assert.That(k, Is.InRange(0f, 1f));
                    last = st;
                }
                Assert.AreEqual(BathStage.Done, p.StageAt(p.Total + 0.01f, out _));
                Assert.Less(Vector2.Distance(p.PositionAt(p.Total + 1f), entry), 1e-4f, s + ": tắm xong đứng lại trên bãi cát");
            }
            BathPlan quick = BathRules.Plan(t, entry, Species.Tiger, 0.75f, 3f);
            Assert.LessOrEqual(quick.Total, 3f + 1e-3f, "thời gian ngắn: thu nhỏ các đoạn cho vừa");
        }

        [Test]
        public void Path_IsSmooth_NeverClimbsTheRockBank()
        {
            GardenTerrain t = Make(out Vector2 entry);
            foreach (Species s in AllSpecies())
            {
                BathPlan p = BathRules.Plan(t, entry, s, Body[s], Seconds);
                const float dt = 0.02f;
                Vector2 prev = p.PositionAt(0f);
                float prevY = p.RootHeight(t, prev);
                for (float time = dt; time <= p.Total + 0.2f; time += dt)
                {
                    Vector2 pos = p.PositionAt(time);
                    float y = p.RootHeight(t, pos);
                    Assert.Less(Vector2.Distance(pos, prev), 2.4f * dt, s + ": không dịch chuyển tức thời (" + time.ToString("0.00") + " s)");
                    Assert.Less(Math.Abs(y - prevY), 0.05f, s + ": lên xuống nước mượt");
                    Assert.GreaterOrEqual(y, t.HeightAt(pos) - 1e-4f, s + ": không chui xuống đáy hồ");
                    bool floating = p.FloatAmount(t.WaterDepth(pos)) > 0.99f;
                    if (!floating) Assert.Less(t.SlopeDeg(pos), 30f, s + ": chân chạm chỗ thoai thoải, không trèo bờ đá");
                    prev = pos;
                    prevY = y;
                }
            }
        }

        [Test]
        public void Swimmers_Float_WithTheHeadAboveWater_OnADeepLoop()
        {
            GardenTerrain t = Make(out Vector2 entry);
            foreach (Species s in new[] { Species.Tiger, Species.Turtle, Species.Snake })
            {
                BathPlan p = BathRules.Plan(t, entry, s, Body[s], Seconds, seed: (int)s);
                Assert.AreEqual(BathStyle.Swim, p.Style);
                Assert.AreEqual(12, p.Swim.Count, s + ": có vòng bơi");
                foreach (Vector2 q in p.Swim)
                {
                    Assert.GreaterOrEqual(t.WaterDepth(q), 0.75f * p.BodyHeight, s + ": cả vòng bơi đều sâu");
                    Assert.IsTrue(t.Pond.Contains(q));
                }
                float mid = p.InSeconds + p.SoakSeconds * 0.5f;
                Vector2 at = p.PositionAt(mid);
                float root = p.RootHeight(t, at);
                Assert.Greater(Vector2.Distance(at, p.Soak), 0.3f, s + ": bơi ra xa chỗ xuống nước");
                Assert.That(p.Submerged(t, at), Is.InRange(0.5f, 0.7f), s + ": chìm hơn nửa thân");
                Assert.Greater(root + p.BodyHeight, t.WaterLevel + 0.3f * p.BodyHeight, s + ": đầu ló khỏi mặt nước");
                Assert.Greater(root, t.HeightAt(at) + 0.05f, s + ": nổi, không chạm đáy");
            }
            BathPlan left = BathRules.Plan(t, entry, Species.Tiger, 0.75f, Seconds, seed: 1);
            BathPlan right = BathRules.Plan(t, entry, Species.Tiger, 0.75f, Seconds, seed: 2);
            Assert.Greater(Vector2.Distance(left.Swim[2], right.Swim[2]), 0.1f, "seed đổi chiều bơi vòng");
        }

        [Test]
        public void Waders_StandOnTheBottom_Dippers_OnlyWetTheirPaws()
        {
            GardenTerrain t = Make(out Vector2 entry);
            BathPlan dog = BathRules.Plan(t, entry, Species.Dog, Body[Species.Dog], Seconds);
            Assert.AreEqual(t.HeightAt(dog.Soak), dog.RootHeight(t, dog.Soak), 1e-4f, "chó lội: chân chạm đáy");
            Assert.That(dog.Submerged(t, dog.Soak), Is.InRange(0.3f, 0.55f), "chó: nước ngập bụng");
            BathPlan dragon = BathRules.Plan(t, entry, Species.Dragon, Body[Species.Dragon], Seconds);
            Assert.That(dragon.Submerged(t, dragon.Soak), Is.InRange(0.45f, 0.7f), "rồng ngâm hơn nửa thân");
            BathPlan cat = BathRules.Plan(t, entry, Species.Cat, Body[Species.Cat], Seconds);
            Assert.Less(cat.Submerged(t, cat.Soak), 0.2f, "mèo: chỉ ướt chân");
            Assert.Greater(cat.Submerged(t, cat.Soak), 0f, "mèo: có chạm nước");
            Assert.AreEqual(0f, cat.Submerged(t, entry), "trên bờ: không chìm");
        }

        [Test]
        public void Facing_LooksWhereItGoes_AndAtTheGardenWhenStill()
        {
            GardenTerrain t = Make(out Vector2 entry);
            BathPlan p = BathRules.Plan(t, entry, Species.Dog, Body[Species.Dog], Seconds);
            Vector2 fwd = p.Forward();
            Assert.Greater(Vector2.Dot(p.FacingAt(p.InSeconds * 0.5f), fwd), 0.9f, "lội xuống: nhìn ra hồ");
            Assert.Less(Vector2.Dot(p.FacingAt(p.InSeconds + p.SoakSeconds + p.OutSeconds * 0.5f), fwd), -0.9f, "lội lên: nhìn về bờ");
            Assert.Less(Vector2.Dot(p.FacingAt(p.Total - 0.1f), fwd), -0.9f, "lắc mình: quay mặt ra vườn");
        }

        [Test]
        public void Plan_IsDeterministic()
        {
            GardenTerrain t = Make(out Vector2 entry);
            BathPlan a = BathRules.Plan(t, entry, Species.Turtle, 0.35f, Seconds, 7);
            BathPlan b = BathRules.Plan(t, entry, Species.Turtle, 0.35f, Seconds, 7);
            for (float time = 0f; time < a.Total; time += 0.37f)
                Assert.AreEqual(a.PositionAt(time), b.PositionAt(time));
            Assert.AreEqual(a.Total, b.Total);
        }

        [Test]
        public void Wetness_SoaksToTheWaterLine_ShakeAndSunDryIt()
        {
            var w = new PetWetness();
            Assert.AreEqual(0f, w.Wet);
            w.InWater(0.1f, 0f);
            Assert.AreEqual(0f, w.Wet, "trên cạn: không ướt");
            for (int i = 0; i < 20; i++) w.InWater(0.05f, 0.3f);
            Assert.AreEqual(1f, w.Wet, 1e-4f, "ngâm 1 giây: ướt sũng");
            Assert.AreEqual(0.33f, w.Line, 1e-4f, "ướt tới mực nước + nước té lên");
            w.InWater(0.05f, 0.1f);
            Assert.AreEqual(0.33f, w.Line, 1e-4f, "lên chỗ cạn: mực ướt không tụt");
            w.Shake();
            Assert.AreEqual(0.6f, w.Wet, 1e-4f, "lắc mình rũ bớt nước");
            w.Splash(0.5f, 0.8f);
            Assert.AreEqual(0.8f, w.Wet, 1e-4f);
            Assert.AreEqual(0.5f, w.Line, 1e-4f, "té nước lên lưng");
            for (int i = 0; i < 1500; i++) w.Dry(0.1f);
            Assert.AreEqual(0f, w.Wet, "150 giây sau: khô hẳn");
            Assert.AreEqual(0f, w.Line);
        }
    }
}
