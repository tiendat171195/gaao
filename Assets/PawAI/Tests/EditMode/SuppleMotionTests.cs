using System;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// 26/12 (Dat: "child và teen hiện tại còn hơi cứng", "động tác nằm xoay chân lên trời chưa mượt, lâu lâu vừa nằm vừa làm hành động khác",
    /// "dí đuôi xoay vòng chưa mượt", "giai đoạn cao hơn cũng đang hơi cứng"): sống lưng lượn khi đi (Baby giữ nguyên), nằm lăn là 1 đường liền và 1 lúc
    /// 1 việc, đuổi đuôi xoay nhanh dần chậm dần, cất bước và dừng bước có đà.
    /// </summary>
    public class SuppleMotionTests
    {
        private const float Dt = 1f / 60f;

        private static CreatureMotion Cat(float supple = 1f)
        {
            SculptSpec spec = SpeciesSculpt.For(DnaGenerator.Random(new SeededRandom(21), 1, Species.Cat, 0), EvolutionStage.Adult, AdultForm.Fire);
            CreatureMotion cm = CreatureMotion.Create(spec, SpeciesCatalog.Get(Species.Cat), 3);
            cm.Supple = supple;
            return cm;
        }

        private static void Run(CreatureMotion cm, float seconds, Action each = null)
        {
            for (int i = 0, n = (int)MathF.Round(seconds / Dt); i < n; i++)
            {
                cm.Update(Dt);
                each?.Invoke();
            }
        }

        private static float YawOf(Quaternion q)
        {
            Vector3 f = Vector3.Transform(Vector3.UnitZ, q);
            return MathF.Atan2(f.X, f.Z) * 180f / MathF.PI;
        }

        // ---------------------------------------------------------------- dáng đi

        [Test]
        public void Supple_EveryStageButBaby()
        {
            Assert.AreEqual(0f, CreatureMotion.SuppleOf(EvolutionStage.Baby), "Baby đã được khen mượt: giữ nguyên");
            foreach (EvolutionStage s in new[] { EvolutionStage.Child, EvolutionStage.Teen, EvolutionStage.Adult, EvolutionStage.Ultimate })
                Assert.AreEqual(1f, CreatureMotion.SuppleOf(s), s.ToString());
        }

        [Test]
        public void Walk_SpineSwings_WhenSupple()
        {
            float Swing(float supple)
            {
                CreatureMotion cm = Cat(supple);
                cm.Speed = 1.1f;
                Run(cm, 3f);
                int body = cm.Rig[SpeciesBones.Body], chest = cm.Rig[SpeciesBones.Chest];
                float lo = 999f, hi = -999f;
                Run(cm, 3f, () =>
                {
                    float twist = YawOf(cm.Rig.WorldRot[chest]) - YawOf(cm.Rig.WorldRot[body]);
                    lo = Math.Min(lo, twist);
                    hi = Math.Max(hi, twist);
                });
                return hi - lo;
            }
            float stiff = Swing(0f), supple = Swing(1f);
            Assert.Greater(supple, stiff + 4f, "ngực và hông phải xoay lệch nhau theo nhịp chân (cứng " + stiff + "°, dẻo " + supple + "°)");
            Assert.Less(supple, 30f, "nhưng không uốn éo như rắn");
        }

        [Test]
        public void Pace_BabyUnchanged_OthersEaseInAndOut()
        {
            Assert.AreEqual(1.6f, GardenPace.Step(0f, 1.6f, 3f, EvolutionStage.Baby, Dt), "Baby giữ nguyên");
            float v = 0f, x = 0f, was = 0f, most = 0f;
            int n = 0;
            while (x < 2.95f && n++ < 2000)
            {
                v = GardenPace.Step(v, 1.6f, 3f - x, EvolutionStage.Teen, Dt);
                if (n > 1) most = Math.Max(most, Math.Abs(v - was));
                was = v;
                x += v * Dt;
                if (n == 6) Assert.Less(v, 0.8f, "0,1 giây đầu chưa được chạy hết tốc độ");
            }
            Assert.Less(n * Dt, 4f, "vẫn phải tới nơi");
            Assert.Less(v, 0.8f, "tới nơi thì đã chậm lại");
            Assert.Less(most, 0.09f, "không đổi tốc độ đột ngột");
            Assert.AreEqual(1.6f, GardenPace.Step(1.6f, 1.6f, 0f, EvolutionStage.Teen, Dt), "điểm đi ngang qua: khỏi hãm");
        }

        // ---------------------------------------------------------------- nằm lăn

        [Test]
        public void RollOver_LiesFirst_RollsAfter_StandsLast_OneSmoothCurve()
        {
            var l = new LoungeMove();
            l.Start(false, 5.4f);
            float down = 0f, over = 0f, dv = 0f, ov = 0f, t = 0f, up = -1f, top = 0f;
            for (int i = 0; i < 480; i++)
            {
                l.Step(Dt, false, false);
                t += Dt;
                float v = (l.Down - down) / Dt, w = (l.Over - over) / Dt;
                Assert.Less(Math.Abs(v - dv), 0.6f, "hạ người giật ở " + t);
                Assert.Less(Math.Abs(w - ov), 0.6f, "lăn giật ở " + t);
                if (l.Over > 0.03f) Assert.Greater(l.Down, 0.4f, "chưa nằm mà đã lăn ở " + t);
                (down, over, dv, ov) = (l.Down, l.Over, v, w);
                top = Math.Max(top, l.Over);
                if (up < 0f && t > 1f && l.Down <= 0f) up = t;
            }
            Assert.AreEqual(1f, top, 0.01f, "phải ngửa hẳn");
            Assert.AreEqual(5.4f, up, 0.35f, "đứng dậy đúng giờ");
            Assert.IsFalse(l.Live);
        }

        [Test]
        public void WhileLying_OtherActionWaits_ThenRuns()
        {
            CreatureMotion cm = Cat();
            Run(cm, 0.5f);
            cm.PlayIdle(IdleAct.RollOver, 5.4f);
            Run(cm, 2f);
            Assert.Greater(cm.Lounge.Over, 0.9f, "đang nằm ngửa");
            cm.PlayEmote(PetEmote.ButtWiggle);
            Assert.IsTrue(cm.Waiting);
            float t = 0f;
            Run(cm, 3f, () =>
            {
                t += Dt;
                if (cm.CurrentEmote == PetEmote.ButtWiggle) Assert.Less(cm.Lounge.Down, 0.02f, "vừa nằm vừa lắc mông ở " + t);
            });
            Assert.IsFalse(cm.Waiting, "đứng dậy rồi thì phải làm việc đã hẹn");
            Assert.IsFalse(cm.OnFloor);
        }

        [Test]
        public void WhileLying_LaterRequestReplacesEarlier()
        {
            CreatureMotion cm = Cat();
            cm.PlayIdle(IdleAct.RollOver, 5.4f);
            Run(cm, 2f);
            cm.PlayEmote(PetEmote.ButtWiggle);
            cm.PlayEmote(PetEmote.Content);
            bool wiggled = false, sat = false;
            Run(cm, 3f, () =>
            {
                wiggled |= cm.CurrentEmote == PetEmote.ButtWiggle;
                sat |= cm.CurrentEmote == PetEmote.Content;
            });
            Assert.IsFalse(wiggled);
            Assert.IsTrue(sat);
        }

        [Test]
        public void WhileLying_AttackIsImmediate()
        {
            CreatureMotion cm = Cat();
            cm.PlayIdle(IdleAct.RollOver, 5.4f);
            Run(cm, 2f);
            cm.PlayAttack(AttackMotion.ClawSwipe, 0.31f);
            Assert.IsTrue(cm.Attacking, "nhịp đánh không được chờ bé đứng dậy");
            Assert.IsFalse(cm.Waiting);
        }

        [Test]
        public void Lying_WalkAway_GetsUpFirst()
        {
            CreatureMotion cm = Cat();
            cm.PlayIdle(IdleAct.RollOver, 5.4f);
            Run(cm, 2f);
            Assert.IsTrue(cm.OnFloor);
            cm.GetUp();
            float t = 0f;
            while (cm.OnFloor && t < 3f)
            {
                cm.Update(Dt);
                t += Dt;
            }
            Assert.Less(t, LoungeMove.UpSeconds, "bị gọi thì dậy nhanh hơn lúc tự dậy");
            Assert.Greater(t, 0.3f, "nhưng không bật phắt dậy");
        }

        [Test]
        public void Busy_RollWaitsForTheActionToFinish()
        {
            CreatureMotion cm = Cat();
            cm.PlayAttack(AttackMotion.ClawSwipe, 0.4f, 0.2f);
            cm.PlayIdle(IdleAct.RollOver, 5f);
            bool both = false;
            Run(cm, 2f, () => both |= cm.Attacking && cm.Lounge.Down > 0.15f);
            Assert.IsFalse(both, "đang cào thì chưa được nằm");
            Assert.Greater(cm.Lounge.Down, 0.5f, "cào xong thì nằm");
        }

        // ---------------------------------------------------------------- đuổi đuôi

        [Test]
        public void TailChase_IsOneSmoothCurve_BothWays([Values(EvolutionStage.Baby, EvolutionStage.Child, EvolutionStage.Teen, EvolutionStage.Ultimate)] EvolutionStage stage)
        {
            var c = new TailChase();
            c.Start(1f, stage);
            float turn = 0f, bend = 0f, bendV = 0f, t = 0f, left = 0f, right = 0f, fast = 0f;
            while (c.Now != TailChase.Beat.Done && t < 20f)
            {
                c.Step(Dt);
                t += Dt;
                float v = (c.Bend - bend) / Dt;
                Assert.Less(Math.Abs(c.Turn - turn), 9f, "tốc độ xoay nhảy ở " + t);
                Assert.Less(Math.Abs(c.Bend - bend), 6f, "người cong nhảy ở " + t);
                Assert.Less(Math.Abs(v - bendV), 60f, "người cong giật ở " + t);
                if (Math.Abs(c.Turn) > 60f) Assert.Greater(-c.Turn * c.Bend, 0f, "đuổi thì phải cong về phía đang xoay, ở " + t);
                (turn, bend, bendV) = (c.Turn, c.Bend, v);
                if (c.Turn < 0f) left -= c.Turn * Dt;
                else right += c.Turn * Dt;
                fast = Math.Max(fast, Math.Abs(c.Turn));
            }
            Assert.AreEqual(TailChase.Seconds, t, 0.05f);
            Assert.Greater(left, 330f, "đuổi gần đủ 1 vòng");
            Assert.Greater(right, 330f, "rồi đuổi ngược lại");
            Assert.Less(fast, 250f, "không xoay như chong chóng");
            Assert.AreEqual(0f, c.Bend, 0.01f);
            Assert.AreEqual(0f, c.Turn, 0.01f);
        }

        [Test]
        public void TailChase_BabySlowerThanTeen()
        {
            float Fastest(EvolutionStage s)
            {
                var c = new TailChase();
                c.Start(-1f, s);
                float f = 0f;
                for (float t = 0f; t < TailChase.Seconds; t += Dt)
                {
                    c.Step(Dt);
                    f = Math.Max(f, Math.Abs(c.Turn));
                }
                return f;
            }
            Assert.Less(Fastest(EvolutionStage.Baby), Fastest(EvolutionStage.Child));
            Assert.Less(Fastest(EvolutionStage.Child), Fastest(EvolutionStage.Teen));
        }

        [Test]
        public void TailChase_BodyFollowsTheCurve_PawsNeverTwistBackwards()
        {
            CreatureMotion cm = Cat();
            var c = new TailChase();
            Vector3 pos = Vector3.Zero;
            float yaw = 0f;
            cm.Place(pos, yaw);
            Run(cm, 0.5f, () => cm.Place(pos, yaw));
            c.Start(1f, EvolutionStage.Adult);
            int[] feet = { cm.Rig[SpeciesBones.LegFL + "_foot"], cm.Rig[SpeciesBones.LegFR + "_foot"], cm.Rig[SpeciesBones.LegBL + "_foot"], cm.Rig[SpeciesBones.LegBR + "_foot"] };
            var last = new Vector3[4];
            float t = 0f, lag = 0f, hop = 0f;
            while (c.Now != TailChase.Beat.Done)
            {
                c.Step(Dt);
                t += Dt;
                yaw += c.Turn * Dt;
                float r = yaw * MathF.PI / 180f;
                pos += new Vector3(MathF.Sin(r), 0f, MathF.Cos(r)) * (c.Speed * Dt);
                cm.TurnLed = true;
                cm.BendGoal = c.Bend;
                cm.Speed = c.Speed;
                cm.Place(pos, yaw);
                cm.Update(Dt);
                lag = Math.Max(lag, Math.Abs(BodyTrack.Wrap(yaw - cm.Track.Yaw)));
                for (int i = 0; i < 4; i++)
                {
                    if (feet[i] < 0) continue;
                    Vector3 at = cm.ToWorld(cm.Rig.WorldPos[feet[i]]);
                    if (t > 0.1f) hop = Math.Max(hop, (at - last[i]).Length());
                    last[i] = at;
                }
            }
            Assert.Less(lag, 15f, "thân phải bám theo vòng xoay (trước đây trễ cả 60°)");
            Assert.Less(hop, 0.1f, "bàn chân không nhảy cóc");
        }

        // ---------------------------------------------------------------- vườn, đi dạo

        [Test]
        public void Habits_HaveTimeToFinish()
        {
            Assert.GreaterOrEqual(HabitService.SecondsOf(HabitKind.ChaseTail), TailChase.Seconds + 1f);
            Assert.GreaterOrEqual(HabitService.SecondsOf(HabitKind.RollGrass), 5f + 5.4f + 0.5f);
            Assert.GreaterOrEqual(HabitService.SecondsOf(HabitKind.BellyUp), 5f + LoungeMove.Shortest);
        }
    }
}
