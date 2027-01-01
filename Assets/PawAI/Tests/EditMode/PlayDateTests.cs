using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>2 bé chơi với nhau ở vườn nhà bạn (G103): chạy buổi chơi với bước đi đơn giản (thẳng tới đích).</summary>
    public class PlayDateTests
    {
        private sealed class Stage
        {
            public readonly MeetPet A = new MeetPet { Pos = PlayDate.Field + new Vector2(-2.6f, 0.4f), Walk = 0.9f, Run = 2.2f };
            public readonly MeetPet B;
            public readonly PlayDate Date;
            public readonly List<MeetBeat> Beats = new List<MeetBeat>();
            public readonly List<MeetAct> Done = new List<MeetAct>();
            public float Time, Nearest = 99f;

            public Stage(int bond, ulong seed, float otherReach = 0.4f, float otherRun = 2.2f)
            {
                B = new MeetPet { Pos = PlayDate.Field + new Vector2(2.2f, -0.3f), Walk = 0.9f, Run = otherRun, Reach = otherReach, Half = otherReach * 0.4f };
                Date = new PlayDate(A, B, "Kem", "Bơ", bond, new SeededRandom(seed));
                Date.Finished += Done.Add;
            }

            public void Tick(float dt = 1f / 30f)
            {
                Date.Update(dt);
                while (Date.TryBeat(out MeetBeat b)) Beats.Add(b);
                foreach (MeetPet p in new[] { A, B })
                {
                    if (!p.Moving) continue;
                    Vector2 d = p.Goal - p.Pos;
                    float step = p.Speed * dt, len = d.Length();
                    p.Pos = len <= step ? p.Goal : p.Pos + d / len * step;
                }
                Vector2 apart = Date.Apart();
                A.Pos += apart;
                B.Pos -= apart;
                Nearest = System.Math.Min(Nearest, Vector2.Distance(A.Pos, B.Pos));
                Time += dt;
            }

            public bool Until(MeetAct act, float seconds)
            {
                int had = Done.Count(d => d == act);
                for (float end = Time + seconds; Time < end;)
                {
                    Tick();
                    if (Done.Count(d => d == act) > had) return true;
                }
                return false;
            }
        }

        [Test]
        public void EveryAct_PlaysThrough_OnDemand()
        {
            for (ulong seed = 1; seed <= 12; seed++)
            {
                var s = new Stage(2, seed);
                Assert.IsTrue(s.Until(MeetAct.Greet, 15f), "chào, seed " + seed);
                foreach (MeetAct a in new[] { MeetAct.Chase, MeetAct.Spar, MeetAct.Lick, MeetAct.Cuddle, MeetAct.Romp, MeetAct.Sing })
                {
                    s.Beats.Clear();
                    s.Date.Ask(a);
                    s.Tick();
                    s.Tick();
                    Assert.AreEqual(a, s.Date.Act, "bấm là sang trò ngay");
                    Assert.IsTrue(s.Until(a, 60f), a + ", seed " + seed);
                    Assert.AreEqual(1, s.Done.Count(x => x == a) >= 1 ? 1 : 0);
                    bool Saw(MeetCue c) => s.Beats.Any(b => b.Cue == c && b.Who == 0) && s.Beats.Any(b => b.Cue == c && b.Who == 1);
                    switch (a)
                    {
                        case MeetAct.Chase: Assert.IsTrue(Saw(MeetCue.Tag), "cả 2 bé đều có lúc đuổi, lúc bị đuổi, seed " + seed); break;
                        case MeetAct.Spar: Assert.IsTrue(s.Beats.Any(b => b.Cue == MeetCue.Swipe) && s.Beats.Any(b => b.Cue == MeetCue.Tumble)); break;
                        case MeetAct.Lick: Assert.IsTrue(Saw(MeetCue.LickOnce), "liếm qua liếm lại"); break;
                        case MeetAct.Sing: Assert.IsTrue(Saw(MeetCue.Call)); break;
                        case MeetAct.Romp: Assert.IsTrue(Saw(MeetCue.Trick)); break;
                    }
                }
            }
        }

        [Test]
        public void Strangers_RefuseLicking_UntilTheyPlay()
        {
            var s = new Stage(0, 5);
            Assert.IsTrue(s.Until(MeetAct.Greet, 20f));
            s.Date.Ask(MeetAct.Lick);
            for (float t = 0f; t < 6f; t += 1f / 30f) s.Tick();
            Assert.IsTrue(s.Beats.Any(b => b.Cue == MeetCue.Refuse), "chưa quen: né ra");
            Assert.AreEqual(0, s.Date.Done(MeetAct.Lick));
            for (int i = 0; i < 3; i++)
            {
                s.Date.Ask(MeetAct.Chase);
                Assert.IsTrue(s.Until(MeetAct.Chase, 60f));
            }
            Assert.GreaterOrEqual(s.Date.Warmth, PlayDate.LickFrom);
            s.Date.Ask(MeetAct.Lick);
            Assert.IsTrue(s.Until(MeetAct.Lick, 30f), "chơi quen rồi thì cho liếm");
        }

        [Test]
        public void LeftAlone_TheyKeepPlaying_StayInField_NeverOverlap()
        {
            for (ulong seed = 20; seed < 26; seed++)
            {
                var s = new Stage(1, seed);
                while (s.Time < 240f)
                {
                    s.Tick();
                    Assert.Less(Vector2.Distance(s.A.Pos, PlayDate.Field), PlayDate.FieldRadius + 0.6f);
                    Assert.Less(Vector2.Distance(s.B.Pos, PlayDate.Field), PlayDate.FieldRadius + 0.6f);
                    Assert.That(s.Date.Tired, Is.InRange(0f, 1f));
                }
                Assert.GreaterOrEqual(s.Done.Distinct().Count(), 5, "tự chơi nhiều trò khác nhau, seed " + seed);
                Assert.Greater(s.Nearest, 0.2f, "không đè lên nhau, seed " + seed);
                Assert.IsNotEmpty(s.Date.Say);
            }
        }

        [Test]
        public void BabyAndGrownUp_CanStillPlayTogether()
        {
            var s = new Stage(1, 9, 0.85f, 3.2f);   // bé bạn lớn gấp đôi, chạy nhanh hơn hẳn
            foreach (MeetAct a in new[] { MeetAct.Chase, MeetAct.Spar, MeetAct.Lick, MeetAct.Cuddle })
            {
                s.Date.Ask(a);
                Assert.IsTrue(s.Until(a, 70f), a.ToString());
            }
        }

        [Test]
        public void Field_IsOpenGrass()
        {
            GardenLayout l = GardenLayout.CreateDefault();
            foreach (TreeSpot t in SceneryPlan.Build(new GardenTerrain(l)).Trees)
                Assert.Greater(Vector2.Distance(new Vector2(t.Base.X, t.Base.Z), PlayDate.Field), PlayDate.FieldRadius + 0.3f, "cây mọc giữa bãi chơi");
            for (int i = 0; i < 48; i++)
            {
                double a = i * System.Math.PI / 24.0;
                Vector2 rim = PlayDate.Field + new Vector2((float)System.Math.Cos(a), (float)System.Math.Sin(a)) * PlayDate.FieldRadius;
                Assert.IsTrue(l.Contains(rim, 0.5f));
                Assert.AreEqual(ZoneType.None, l.ZoneAt(rim), "vướng khu ở " + rim);
                foreach (DressingSpot d in GardenSpots.Dressing) Assert.IsFalse(d.Contains(rim, 0.2f), "vướng " + d.Slot);
            }
        }
    }
}
