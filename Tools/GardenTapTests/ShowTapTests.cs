using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using PawAI.Pet;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace GardenTapTests
{
    /// <summary>
    /// Dat 2/1, màn pháo hoa / đèn trời: "tap ko dismiss mà chỉ thay đổi góc nhìn". Chạm, chạm đúp, giữ, kéo, chụm ở khắp màn hình trong lúc cảnh chạy:
    /// máy quay không bao giờ bị trả về vườn, bé không nhận lệnh nào; cảnh hết thì vườn lại nhận chạm như cũ.
    /// </summary>
    public partial class SleepTapTests
    {
        private sealed class Showing : IDisposable
        {
            public readonly Play Play = new Play(new NVec2(1.5f, -4.2f), SleepPlace.None);
            public readonly ShowDirector Director;
            private bool _on = true;
            private float _last;

            public Showing()
            {
                GardenLayout layout = GardenLayout.CreateDefault();
                SceneryPlan plan = SceneryPlan.Build(new GardenTerrain(layout));
                Director = new ShowDirector(new ShowPlaces(layout, plan.Trees, plan.HideBushes), GardenGround.Height);
                Play.Router.Show = () => _on ? Director : null;
                Play.Ctl.PlayShot(t =>
                {
                    float dt = Mathf.Max(0f, t - _last);
                    _last = t;
                    var pet = Play.Pet.transform.position.ToNumerics();
                    return Director.Step(dt, ShowCam.Sky, 1, new ShowFrame { Pet = pet, Goal = pet, PetTall = 0.6f, FaceYaw = float.NaN, Aspect = 9f / 16f });
                }, float.MaxValue, true);
                Play.Step(2f);
            }

            public Vector3 Eye => Play.Cam.transform.position;

            public void Finish()
            {
                _on = false;
                Play.Ctl.FinishShot();
            }

            public void Dispose() => Play.Dispose();
        }

        private static IEnumerable<Vector2> WholeScreen()
        {
            for (float x = 0.08f; x < 1f; x += 0.21f)
                for (float y = 0.06f; y < 1f; y += 0.16f) yield return new Vector2(x * Screen.width, y * Screen.height);
        }

        /// <summary>Bé đi đâu trong lúc đó (bộ não giả lập chạy theo hạt giống: không ai chạm thì lần nào cũng đi y như nhau).</summary>
        private static List<Vector3> Walk(bool touch, Action<Showing, Vector2> each, out int taps, out bool inShot)
        {
            var path = new List<Vector3>();
            using (var s = new Showing())
            {
                foreach (Vector2 at in WholeScreen())
                {
                    if (touch) each(s, at);
                    else each(s, new Vector2(-1f, -1f));
                    path.Add(s.Play.Pet.transform.position);
                }
                taps = s.Play.Pet.Taps;
                inShot = s.Play.Ctl.InShot;
            }
            return path;
        }

        private static void SameAsUntouched(Action<Showing, Vector2> gesture)
        {
            List<Vector3> touched = Walk(true, gesture, out int taps, out bool inShot), alone = Walk(false, gesture, out _, out _);
            Assert.IsTrue(inShot, "cảnh bị tắt giữa chừng");
            Assert.AreEqual(0, taps, "chạm lọt tới bé");
            for (int i = 0; i < alone.Count; i++) Assert.Less((touched[i] - alone[i]).magnitude, 0.01f, "chạm làm bé bỏ dở việc đang làm");
        }

        [Test]
        public void TapAnywhere_ChangesTheView_AndNeverEndsTheShow()
        {
            var views = new HashSet<ShowCam>();
            SameAsUntouched((s, at) =>
            {
                bool auto = s.Director.Auto, real = at.x >= 0f;
                ShowCam before = s.Director.Now;
                if (real) s.Play.Tap(at);
                else { s.Play.Step(0.03f); s.Play.Step(0.05f); s.Play.Step(0.03f); }
                if (real) Assert.IsTrue(s.Director.Auto != auto || s.Director.Now != before, "chạm " + at + " mà góc không đổi");
                if (real) Assert.IsTrue(s.Play.Ctl.InShot, "chạm " + at + " làm tắt cảnh");
                s.Play.Step(1f);
                if (real) views.Add(s.Director.Now);
            });
            Assert.GreaterOrEqual(views.Count, 3, "phải đi qua nhiều góc");
        }

        [Test]
        public void DragPinchAndHold_DoNotEndTheShowEither()
        {
            SameAsUntouched((s, at) =>
            {
                void Move(PointerPhase p, Vector2 a, int n = 1, Vector2 b = default)
                {
                    if (at.x >= 0f) s.Play.Touch(p, a, n, b);
                    else s.Play.Step(0.03f);
                }
                Move(PointerPhase.Began, at);   // kéo ngang
                for (int i = 1; i <= 8; i++) Move(PointerPhase.Moved, at + new Vector2(i * 50f, 0f));
                Move(PointerPhase.Ended, at + new Vector2(400f, 0f));
                if (at.x >= 0f) Assert.IsTrue(s.Director.Auto, "kéo không phải là chạm đổi góc");
                Move(PointerPhase.Began, at);   // chụm 2 ngón
                for (int i = 0; i < 8; i++) Move(PointerPhase.Moved, at + new Vector2(i * 20f, 0f), 2, at + new Vector2(300f - i * 20f, 100f));
                Move(PointerPhase.Ended, at + new Vector2(140f, 0f));
                Move(PointerPhase.Began, at);   // giữ lâu rồi kéo (bình thường là dắt bé)
                for (int i = 0; i < 30; i++) Move(PointerPhase.Moved, at);
                for (int i = 1; i <= 5; i++) Move(PointerPhase.Moved, at + new Vector2(0f, i * 40f));
                Move(PointerPhase.Ended, at + new Vector2(0f, 200f));
            });
        }

        [Test]
        public void Drag_LooksAround()
        {
            using (var s = new Showing())
            {
                Vector3 before = s.Play.Cam.transform.forward;
                s.Play.Touch(PointerPhase.Began, new Vector2(800f, 900f));
                for (int i = 1; i <= 8; i++) s.Play.Touch(PointerPhase.Moved, new Vector2(800f - i * 60f, 900f));
                Assert.Greater((s.Play.Cam.transform.forward - before).magnitude, 0.1f, "kéo là xoay nhìn quanh");
            }
        }

        [Test]
        public void AfterTheShow_TapsReachTheGardenAgain()
        {
            using (var s = new Showing())
            {
                s.Play.Tap(new Vector2(540f, 900f));
                s.Finish();
                s.Play.Step(1.5f);
                Assert.IsTrue(s.Play.OnScreen(s.Play.Pet.BodyCenter, out Vector2 body));
                s.Play.Tap(body);
                Assert.AreEqual(1, s.Play.Pet.Taps, "hết cảnh thì chạm bé lại là vuốt ve");
            }
        }
    }
}
