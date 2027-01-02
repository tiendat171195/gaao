using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Economy;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Kịch bản pháo hoa / đèn trời (2/1, Dat: "Làm nhiều kịch bản khác nhau và tap ko dismiss mà chỉ thay đổi góc nhìn. Auto chạy cảnh theo kịch bản từng món"):
    /// đủ nhiều và không lặp, kịch bản nào cũng tự chạy tới hết, chỗ bé chạy tới đứng được, máy quay không chui vào vật và thấy bé, chạm không làm tắt cảnh.
    /// </summary>
    public class ShowScriptsTests
    {
        private static readonly GardenLayout Layout = GardenLayout.CreateDefault();
        private static readonly GardenTerrain Terrain = new GardenTerrain(Layout);
        private static readonly SceneryPlan Scene = SceneryPlan.Build(Terrain);
        private static readonly ShowPlaces Places = new ShowPlaces(Layout, Scene.Trees, Scene.HideBushes);
        private static readonly ShopGood[] Goods = { ShopGood.FireworksSmall, ShopGood.FireworksBig, ShopGood.SkyLantern };
        private static readonly HabitKind[] Fears = { HabitKind.ShowPeekTree, HabitKind.ShowHideBush, HabitKind.ShowHideCorner };

        public static IEnumerable<string> Ids() => ShowScripts.All.Select(s => s.Id);

        private static ShowDirector NewDirector() => new ShowDirector(Places, Terrain.HeightAt);

        /// <summary>1 khung hình của buổi diễn giả lập.</summary>
        private sealed class Frame
        {
            public float T;
            public ShowFrame F;
            public SkyPose Pose;
            public ShowRunner Run;
            public ShowDirector Director;
        }

        /// <summary>Diễn cả kịch bản: bé chạy thẳng tới chỗ của từng nhịp, pháo nổ đúng lịch thật. Trả số giây tới lúc hết (âm = không bao giờ hết).</summary>
        private static float Perform(ShowScript s, Vector2 from, float tall, float aspect, bool stuck, Action<Frame> each, float dt = 1f / 30f)
        {
            bool lantern = s.Goods[0] == ShopGood.SkyLantern;
            List<ShellPlan> plan = lantern ? null : FireworkShow.Plan(s.Goods[0] == ShopGood.FireworksBig, ShowRules.RocketsOf(s.Goods[0]), new Random(7));
            List<float> booms = lantern ? new List<float> { SkyStage.Inflate + SkyStage.Hover, SkyStage.LanternSeconds }
                                        : plan.Select(p => p.LaunchAt + p.Flight).ToList();
            float end = lantern ? SkyStage.LanternSeconds + 0.5f : FireworkShow.SecondsOf(plan);
            var run = new ShowRunner(s);
            ShowDirector dir = NewDirector();
            Vector2 pet = from, spot = from;
            int act = 0, lap = 0, bush = Places.NearestBush(from);
            float show = 0f, yaw = 0f, lit = 0f;
            var frame = new Frame { Run = run, Director = dir };
            for (float t = 0f; t < 60f; t += dt)
            {
                if (run.Ready || (lit += dt) > 7f) show += dt;
                int bangs = booms.Count(b => b <= show);
                Vector3 l = SkyStage.Lantern(Math.Min(show, SkyStage.LanternSeconds));
                Vector2 lampAt = SkyStage.Spot + SkyStage.Right * l.X + SkyStage.Away * l.Z;
                run.Step(dt, bangs, show >= end, act == run.ActSerial && Vector2.Distance(pet, spot) < 0.32f);
                if (run.Over) return t;
                ShowBeat b = run.Acting;
                if (act != run.ActSerial || b.Go == ShowSpot.UnderLantern)
                {
                    act = run.ActSerial;
                    spot = b.Go == ShowSpot.Stay ? pet : b.Go == ShowSpot.Lap ? ShowPlaces.Lap(lap) : Places.At(b.Go, from, tall, Math.Max(1, bangs), bush, lantern, lampAt);
                }
                if (b.Go == ShowSpot.Lap && Vector2.Distance(pet, spot) < 0.25f) spot = ShowPlaces.Lap(++lap);
                Vector2 go = spot - pet;
                if (!stuck && go.Length() > 0.2f)
                {
                    pet += Vector2.Normalize(go) * Math.Min(go.Length(), (b.Run ? 3.4f * b.Speed : 1.8f) * dt);
                    yaw = (float)(Math.Atan2(go.X, go.Y) * 180.0 / Math.PI);
                }
                frame.T = t;
                frame.F = new ShowFrame
                {
                    Pet = new Vector3(pet.X, Terrain.HeightAt(pet), pet.Y), Goal = new Vector3(spot.X, Terrain.HeightAt(spot), spot.Y), PetYaw = yaw, PetTall = tall,
                    FaceYaw = b.Look == ShowLook.You ? float.NaN : yaw, Lantern = new Vector3(lampAt.X, Terrain.HeightAt(SkyStage.Spot) + l.Y, lampAt.Y), IsLantern = lantern, T = show, Aspect = aspect,
                };
                frame.Pose = dir.Step(dt, run.Cam, run.CamSerial, frame.F);
                each?.Invoke(frame);
            }
            return -1f;
        }

        private static Vector2 OnScreen(SkyPose p, Vector3 at, float aspect)
        {
            float yaw = p.Yaw * (float)Math.PI / 180f, pitch = p.Pitch * (float)Math.PI / 180f;
            var right = new Vector3((float)Math.Cos(yaw), 0f, -(float)Math.Sin(yaw));
            var fwd = new Vector3((float)(Math.Sin(yaw) * Math.Cos(pitch)), -(float)Math.Sin(pitch), (float)(Math.Cos(yaw) * Math.Cos(pitch)));
            Vector3 v = at - p.Eye, up = Vector3.Cross(fwd, right);
            float z = Vector3.Dot(v, fwd), tan = (float)Math.Tan(p.Fov * Math.PI / 360.0);
            return z < 0.05f ? new Vector2(9f, 9f) : new Vector2(Vector3.Dot(v, right) / (z * tan * aspect), Vector3.Dot(v, up) / (z * tan));
        }

        // ------------------------------------------------------------------ nhiều kịch bản, không lặp

        [Test]
        public void EveryGood_HasItsOwnScripts_ForBraveAndScaredPets()
        {
            Assert.AreEqual(ShowScripts.All.Count, Ids().Distinct().Count());
            Assert.AreEqual(ShowScripts.All.Count, ShowScripts.All.Select(s => s.Name).Distinct().Count());
            foreach (ShowScript s in ShowScripts.All)
            {
                Assert.AreEqual(1, s.Goods.Length, s.Id + ": mỗi món một bộ riêng");
                StringAssert.Contains("{0}", s.Line);
                Assert.AreSame(s, ShowScripts.Find(s.Id));
                Assert.AreEqual(ShowCue.After, s.Beats[0].Cue);
                Assert.IsTrue(s.Beats.Any(b => b.Cue == ShowCue.End), s.Id + ": phải có đoạn kết");
                Assert.GreaterOrEqual(s.Beats.Where(b => b.Cam != ShowCam.Keep).Select(b => b.Cam).Distinct().Count(), 3, s.Id + ": ít nhất 3 góc máy");
            }
            foreach (ShopGood g in Goods) Assert.GreaterOrEqual(ShowScripts.All.Count(s => s.Plays(g)), 5, g.ToString());
            foreach (ShopGood g in new[] { ShopGood.FireworksSmall, ShopGood.FireworksBig })
            {
                Assert.GreaterOrEqual(ShowScripts.All.Count(s => s.Plays(g) && s.Reaction == HabitKind.ShowWatch), 2, g + ": bé thích");
                foreach (HabitKind k in Fears) Assert.IsTrue(ShowScripts.All.Any(s => s.Plays(g) && s.Reaction == k), g + " " + k);
                Assert.GreaterOrEqual(ShowScripts.All.Count(s => s.Plays(g) && Fears.Contains(s.Reaction)), 3, g + ": bé sợ");
            }
        }

        [Test]
        public void Pick_NeverRepeatsTheLastOne_AndUsesEveryScript()
        {
            var rng = new Random(5);
            foreach (ShopGood g in Goods)
                foreach (HabitKind k in Fears.Concat(new[] { HabitKind.ShowWatch }))
                {
                    List<ShowScript> group = ShowScripts.All.Where(s => s.Plays(g) && s.Reaction == k).ToList();
                    if (group.Count == 0) group = ShowScripts.All.Where(s => s.Plays(g)).ToList();
                    var recent = new List<string>();
                    var seen = new HashSet<string>();
                    for (int i = 0; i < 60; i++)
                    {
                        ShowScript s = ShowScripts.Pick(g, k, (Personality)rng.Next(6), recent, rng.NextDouble());
                        CollectionAssert.Contains(group, s);
                        if (group.Count > 1 && recent.Count > 0) Assert.AreNotEqual(recent[recent.Count - 1], s.Id, "vừa diễn xong");
                        recent.Remove(s.Id);
                        recent.Add(s.Id);
                        if (recent.Count > 9) recent.RemoveAt(0);
                        seen.Add(s.Id);
                    }
                    Assert.AreEqual(group.Count, seen.Count, g + " " + k + ": kịch bản nào cũng có lượt");
                }
        }

        /// <summary>Lỗi Dat báo: xem vài lần là bé nào cũng hết sợ nên chỉ còn 1 kịch bản. Bé nhát xem cả chục lần vẫn có lúc sợ, bé thường thì khi thích khi sợ.</summary>
        [Test]
        public void ScaredScripts_KeepShowingUp_AfterManyShows()
        {
            var rng = new Random(11);
            int Scared(ShopGood g, float brave, Personality p) =>
                Enumerable.Range(0, 400).Count(_ => ShowRules.React(ShowRules.Fear(g, brave, p, 12, rng.NextDouble()), true, rng.NextDouble()) != ShowReaction.Admire);
            Assert.Greater(Scared(ShopGood.FireworksSmall, 0.3f, Personality.Shy), 200, "bé nhát");
            int mid = Scared(ShopGood.FireworksBig, 0.5f, Personality.Calm);
            Assert.Greater(mid, 80, "bé thường vẫn có lúc sợ pháo lớn");
            Assert.Less(mid, 340, "mà không phải lúc nào cũng sợ");
            Assert.Less(Scared(ShopGood.FireworksSmall, 0.9f, Personality.Fiery), 60, "bé gan");
        }

        // ------------------------------------------------------------------ tự chạy tới hết

        [TestCaseSource(nameof(Ids))]
        public void Script_PlaysItselfToTheEnd(string id)
        {
            ShowScript s = ShowScripts.Find(id);
            foreach (bool stuck in new[] { false, true })   // bé chạy tới nơi, hoặc bị vướng / bị gọi đi
            {
                int last = 0;
                float sec = Perform(s, new Vector2(1.9f, -5.6f), 0.6f, 9f / 16f, stuck, f => last = f.Run.Index);
                Assert.Greater(sec, 8f, "quá ngắn");
                Assert.Less(sec, 40f, "phải tự hết");
                Assert.AreEqual(s.Beats.Length - 1, last, "tới nhịp cuối");
            }
        }

        [Test]
        public void Spots_AreStandable_ForEverySize()
        {
            GardenZone pond = Layout.Get(ZoneType.Pond);
            foreach (float tall in new[] { 0.35f, 0.6f, 1.1f })
                foreach (Vector2 from in new[] { new Vector2(1.9f, -5.6f), new Vector2(-4f, 2f), new Vector2(0f, 7f) })
                    foreach (ShowSpot spot in (ShowSpot[])Enum.GetValues(typeof(ShowSpot)))
                        foreach (bool lantern in new[] { false, true })
                        {
                            Vector2 p = Places.At(spot, from, tall, 2, Places.NearestBush(from), lantern, SkyStage.Spot + SkyStage.Away * 9f);
                            string why = spot + " bé " + tall;
                            Assert.Less(Vector2.Distance(p, Layout.Clamp(p, 0.4f)), 0.01f, why + ": ngoài rào");
                            Assert.Greater(Vector2.Distance(p, pond.Center), pond.Radius - 0.2f, why + ": dưới hồ");
                        }
        }

        // ------------------------------------------------------------------ máy quay

        [TestCaseSource(nameof(Ids))]
        public void Camera_StaysInTheOpen_AndKeepsThePetInView(string id)
        {
            ShowScript s = ShowScripts.Find(id);
            foreach (float tall in new[] { 0.35f, 0.65f, 1.1f })
                foreach (float aspect in new[] { 9f / 16f, 9f / 21f })
                {
                    int close = 0, seen = 0, inside = 0, all = 0, serial = 0;
                    Vector3 was = default;
                    float jump = -9f;
                    Perform(s, new Vector2(1.9f, -5.6f), tall, aspect, false, f =>
                    {
                        SkyPose p = f.Pose;
                        Assert.IsFalse(float.IsNaN(p.Eye.X + p.Eye.Y + p.Eye.Z + p.Yaw + p.Pitch + p.Fov), "khung hình hỏng");
                        Assert.Greater(p.Eye.Y, Terrain.HeightAt(p.Eye.X, p.Eye.Z) + 0.1f, "máy chui xuống đất ở giây " + f.T);
                        Assert.That(p.Fov, Is.InRange(20f, 100f));
                        if (all++ > 0 && serial == f.Run.CamSerial && Vector3.Distance(was, p.Eye) > 1f)   // tự cắt để né vật che: không được nháy liên tục
                        {
                            Assert.Greater(f.T - jump, 1.2f, "máy cắt cảnh liên tục ở giây " + f.T);
                            jump = f.T;
                        }
                        was = p.Eye;
                        serial = f.Run.CamSerial;
                        foreach (ShowBlocker b in Places.Blockers)
                            if (p.Eye.Y < f.F.Pet.Y + b.Tall && Vector2.Distance(new Vector2(p.Eye.X, p.Eye.Z), b.At) < b.Radius * 0.9f) { inside++; break; }
                        if (f.Director.Now != ShowCam.Face && f.Director.Now != ShowCam.Side) return;
                        close++;
                        Vector2 at = OnScreen(p, f.F.Pet + new Vector3(0f, tall * 0.6f, 0f), aspect);
                        if (Math.Abs(at.X) < 1f && Math.Abs(at.Y) < 1f) seen++;
                    });
                    string who = " (bé " + tall + ", màn " + aspect.ToString("0.00") + ")";
                    Assert.Greater(close, 30, "phải có cảnh quay bé" + who);
                    Assert.GreaterOrEqual(seen, close * 0.9f, "cảnh quay bé mà bé ra khỏi hình" + who);
                    Assert.LessOrEqual(inside, all * 0.02f, "máy chui vào cây, nhà, bụi" + who);
                }
        }

        [Test]
        public void Tap_OnlyChangesTheView_AndComesBackToAuto()
        {
            foreach (string id in Ids())
            {
                ShowScript s = ShowScripts.Find(id);
                float plain = Perform(s, new Vector2(1.9f, -5.6f), 0.6f, 9f / 16f, false, null);
                var names = new HashSet<string>();
                int taps = 0, autos = 0;
                float next = 1f;
                float tapped = Perform(s, new Vector2(1.9f, -5.6f), 0.6f, 9f / 16f, false, f =>
                {
                    if (f.T < next) return;
                    next += 0.7f;
                    ShowCam before = f.Director.Now;
                    SkyPose was = f.Pose;
                    string name = f.Director.Tap();
                    names.Add(name);
                    taps++;
                    if (f.Director.Auto) autos++;
                    else
                    {
                        SkyPose now = f.Director.Step(0.9f, f.Run.Cam, f.Run.CamSerial, f.F);
                        Assert.IsTrue(Vector3.Distance(was.Eye, now.Eye) > 0.3f || Math.Abs(was.Yaw - now.Yaw) > 3f || Math.Abs(was.Pitch - now.Pitch) > 3f, id + ": chạm mà hình không đổi, " + before + " → " + name);
                    }
                });
                Assert.AreEqual(plain, tapped, 0.05f, id + ": chạm không được làm cảnh ngắn đi hay dài ra");
                Assert.Greater(taps, 10);
                Assert.Greater(autos, 1, id + ": chạm hết vòng thì về tự động");
                CollectionAssert.Contains(names, "Mặt bé");
                CollectionAssert.Contains(names, "Từ trên cao");
                CollectionAssert.Contains(names, "Tự động");
            }
        }

        [Test]
        public void Drag_LooksAround_ThenTheCameraComesBack()
        {
            ShowDirector a = NewDirector(), b = NewDirector();
            var f = new ShowFrame { Pet = new Vector3(1.5f, 0f, -4f), Goal = new Vector3(1.5f, 0f, -4f), PetTall = 0.6f, FaceYaw = 40f, Aspect = 9f / 16f };
            a.Step(0.1f, ShowCam.Sky, 1, f);
            SkyPose still = b.Step(0.1f, ShowCam.Sky, 1, f);
            a.Drag(0.4f, 0.1f);
            SkyPose turned = a.Step(0.1f, ShowCam.Sky, 1, f);
            Assert.Greater(Math.Abs(turned.Yaw - still.Yaw), 8f);
            Assert.IsTrue(a.Auto, "kéo không đổi góc đang chọn");
            for (int i = 0; i < 200; i++) turned = a.Step(0.05f, ShowCam.Sky, 1, f);
            Assert.AreEqual(still.Yaw, turned.Yaw, 0.5f);
            Assert.AreEqual(still.Pitch, turned.Pitch, 0.5f);
        }
    }
}
