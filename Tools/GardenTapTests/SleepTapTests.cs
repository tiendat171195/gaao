using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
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
    /// Dat 25/12: "Nếu người chơi gõ 2 lần vào chòi ngủ thì mới ép vào chòi ngủ". Gõ lên đúng hình chòi (điểm lấy từ lưới model Zone_Bed thật)
    /// ở nhiều góc máy, bé nằm ngủ ở nhiều chỗ, rồi xem bé có vào chòi thật không.
    /// </summary>
    public partial class SleepTapTests
    {
        private static readonly NVec2 BenchStand = GardenSpots.BenchStand;
        private static readonly Dictionary<string, List<Vector3>> Points = new Dictionary<string, List<Vector3>>();
        private static GameObject _garden;
        private static List<Vector3> _hut;
        private static SleepGround _ground;
        private static Vector3 _seat;

        [OneTimeSetUp]
        public void Build()
        {
            string key = null;
            foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "points.txt")))
                if (line[0] == '#') Points[key = line.Split(' ')[2]] = new List<Vector3>();
                else
                {
                    float[] v = line.Split(' ').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
                    Points[key].Add(new Vector3(v[0], v[1], v[2]));
                }
            Resources.Loader = (path, type) => type == typeof(GameObject) && Points.TryGetValue(path, out List<Vector3> pts) ? Cloud(path, pts) : null;
            Screen.width = 1080;
            Screen.height = 1920;
            GardenLayout layout = GardenLayout.CreateDefault();
            _garden = new GameObject("Garden");
            GardenBuildResult built = GardenBuilder.Build(layout, _garden.transform);
            DecorBuilder.Build(DecorKind.Bench, built.Obstacles);
            _hut = _garden.GetComponentsInChildren<MeshFilter>(true).Where(m => m.sharedMesh != null && m.sharedMesh.name == "Garden/Props/Zone_Bed")
                .SelectMany(m => Points["Garden/Props/Zone_Bed"].Select(p => m.transform.TransformPoint(p))).ToList();
            Assert.Greater(_hut.Count, 500, "vườn phải có chòi ngủ dựng từ model thật");
            var terrain = new GardenTerrain(layout);
            SceneryPlan plan = SceneryPlan.Build(terrain);
            _ground = new SleepGround(layout, terrain, plan.Trees, plan.Footprints);
            _seat = GardenSpots.Decor(DecorKind.Bench).ToGarden() + Vector3.up * 0.45f;
        }

        private static GameObject Cloud(string path, List<Vector3> pts)
        {
            var go = new GameObject(path);
            GameObject.Roots.Remove(go);
            var mesh = new Mesh { name = path };
            mesh.SetVertices(pts);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>();
            return go;
        }

        /// <summary>Vườn + bé + máy quay + router thật, ngón tay giả.</summary>
        private sealed class Play : IPointerInput, IDisposable
        {
            public readonly PetController Pet;
            public readonly PetService Pets;
            public readonly GardenCamera Ctl;
            public readonly Camera Cam;
            public GardenInputRouter Router => _router;
            private readonly GardenConfig _cfg = new GardenConfig();
            private readonly GardenInputRouter _router;
            private readonly ManualTimeProvider _time = new ManualTimeProvider(new DateTime(2026, 11, 26, 8, 0, 0, DateTimeKind.Utc));
            private readonly GameObject _camGo, _routerGo;
            private PointerSample _next;
            private static readonly MethodInfo RouterUpdate = typeof(GardenInputRouter).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance);
            private static readonly MethodInfo CamUpdate = typeof(GardenCamera).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance);

            public Play(NVec2 at, SleepPlace place, float yaw = 0f, float pitch = 50f, float dist = 12.5f)
            {
                var bus = new EventBus();
                GameConfig game = GameConfig.CreateDefault();
                GardenLayout layout = GardenLayout.CreateDefault();
                Pets = new PetService(_time, new SeededRandom(3), new InMemorySaveService(new NewtonsoftSerializer()), bus, game);
                Pets.LoadOrCreate("Kem");
                foreach (NeedType n in new[] { NeedType.Satiety, NeedType.Hygiene, NeedType.Mood }) Pets.SetNeedForDebug(n, 85f);
                Pets.SetNeedForDebug(NeedType.Energy, 60f);
                var health = new HealthService(Pets, _time, game);
                var evo = new EvolutionService(Pets, health, _time, bus, game);
                var care = new CareActionService(Pets, health, evo, _cfg, _time, bus);
                var brain = new PetBrain(layout, _cfg, new SeededRandom(9), Pets, care) { BenchStand = BenchStand, BenchCenter = GardenSpots.Decor(DecorKind.Bench) };
                Pet = PetController.Spawn(brain, at.ToGarden());
                Pet.BenchSeat = _seat;
                if (place != SleepPlace.None)
                {
                    brain.ChooseSleep = _ => new SleepSpot(place, at);
                    brain.SleepForDebug(place, at);
                    for (int i = 0; i < 40 && !Pet.IsSleeping; i++) Step(0.1f);
                    Assert.IsTrue(Pet.IsSleeping, "dựng cảnh: bé phải đang ngủ");
                    Assert.AreEqual(place, Pet.SleepingAt);
                    Step(0.1f);   // hình nhảy lên ghế
                }
                _camGo = new GameObject("Cam");
                Cam = _camGo.AddComponent<Camera>();
                Cam.fieldOfView = 40f;
                Ctl = _camGo.AddComponent<GardenCamera>();
                var orbit = new CameraOrbit();
                orbit.Set(yaw, pitch, dist);
                Ctl.Init(Cam, Pet.transform, layout, orbit);
                _routerGo = new GameObject("Router");
                _router = _routerGo.AddComponent<GardenInputRouter>();
                _router.Init(Cam, this, Ctl, Pet, _cfg, new NullLog());
            }

            public PointerSample Read() => _next;

            public void Step(float seconds, float dt = 1f / 30f)
            {
                for (float t = 0f; t < seconds; t += dt)
                {
                    Time.deltaTime = Time.unscaledDeltaTime = dt;
                    Time.time += dt;
                    Time.unscaledTime += dt;
                    _time.Advance(TimeSpan.FromSeconds(dt));
                    Pet.Step(dt, _cfg);
                    if (_router is null) continue;
                    RouterUpdate.Invoke(_router, null);
                    CamUpdate.Invoke(Ctl, null);
                    _next = default;
                }
            }

            /// <summary>1 lần chạm như ngón tay: đặt xuống, 2 khung sau nhấc lên.</summary>
            public void Tap(Vector2 at)
            {
                _next = new PointerSample { Phase = PointerPhase.Began, Position = at, Time = Time.unscaledTime, Count = 1 };
                Step(0.03f);
                Step(0.05f);
                _next = new PointerSample { Phase = PointerPhase.Ended, Position = at, Time = Time.unscaledTime };
                Step(0.03f);
            }

            /// <summary>1 mẫu ngón tay bất kỳ (kéo, chụm, giữ).</summary>
            public void Touch(PointerPhase phase, Vector2 at, int count = 1, Vector2 second = default)
            {
                _next = new PointerSample { Phase = phase, Position = at, Second = second, Count = count, Time = Time.unscaledTime };
                Step(0.03f);
            }

            public void DoubleTap(Vector2 at)
            {
                Tap(at);
                Step(0.12f);
                Tap(at);
            }

            /// <summary>Kéo máy cho `at` vào giữa màn hình (như người chơi kéo đất).</summary>
            public void LookAt(Vector3 at)
            {
                typeof(GardenCamera).GetField("_focus", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(Ctl, at);
                typeof(GardenCamera).GetField("_resumeAt", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(Ctl, Time.time + 5f);
                typeof(GardenCamera).GetMethod("Apply", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(Ctl, null);
            }

            public bool OnScreen(Vector3 world, out Vector2 px)
            {
                Vector3 s = Cam.WorldToScreenPoint(world);
                px = new Vector2(s.x, s.y);
                return s.z > 0f && px.x > 20f && px.y > 20f && px.x < Screen.width - 20f && px.y < Screen.height - 20f;
            }

            /// <summary>Tia ngón tay trúng thân bé trước khi tới chòi (bé che mất chỗ đó của chòi).</summary>
            public bool PetCovers(Vector2 px, Vector3 hutPoint)
            {
                Ray ray = Cam.ScreenPointToRay(px);
                var hits = new RaycastHit[32];
                int n = Physics.RaycastNonAlloc(ray, hits, 200f);
                for (int i = 0; i < n; i++)
                    if (hits[i].collider.GetComponent<PetController>() != null) return hits[i].distance < (hutPoint - ray.origin).magnitude;
                return false;
            }

            /// <summary>Tên vật đầu tiên dưới ngón tay (để đọc khi bài hỏng).</summary>
            public string What(Vector2 px)
            {
                if (!Physics.Raycast(Cam.ScreenPointToRay(px), out RaycastHit hit, 200f)) return "không gì";
                string s = "";
                for (Transform t = hit.collider.transform; t is Transform && s.Length < 80; t = t.parent) s += "/" + t.gameObject.name;
                return s + " " + V(hit.point);
            }

            public void Dispose()
            {
                foreach (GameObject g in new[] { Pet.gameObject, _camGo, _routerGo }) UnityEngine.Object.DestroyImmediate(g);
            }
        }

        private static string V(Vector3 p) => string.Format(CultureInfo.InvariantCulture, "({0:0.00}, {1:0.00}, {2:0.00})", p.x, p.y, p.z);

        private static Vector3 HutCenter => _hut.Aggregate((a, b) => a + b) / _hut.Count;

        /// <summary>Chỗ ngủ: rải khắp bãi cỏ (cả sát chòi, sau chòi), trên ghế, hiên chòi.</summary>
        private static IEnumerable<(NVec2 at, SleepPlace place)> Beds()
        {
            NVec2 hut = GardenSpots.BedCenter;
            var near = new List<NVec2>();
            for (float x = -10f; x <= 9f; x += 0.4f)
                for (float z = -10f; z <= 9f; z += 0.4f)
                    if (_ground.CanLie(new NVec2(x, z))) near.Add(new NVec2(x, z));
            foreach (NVec2 p in near.OrderBy(p => NVec2.Distance(p, hut)).Take(10)) yield return (p, SleepPlace.Grass);
            for (int i = 10; i < near.Count; i += Math.Max(1, near.Count / 8)) yield return (near[i], SleepPlace.Grass);
            yield return (BenchStand, SleepPlace.Bench);
            yield return (GardenLayout.CreateDefault().Get(ZoneType.Bed).UsePoint, SleepPlace.Porch);
        }

        [TestCase(0f, 50f, 12.5f)]
        [TestCase(0f, 35f, 9f)]
        [TestCase(-60f, 40f, 11f)]
        [TestCase(70f, 45f, 14f)]
        [TestCase(180f, 50f, 12.5f)]
        public void DoubleTapHut_FromAnyView_SendsThePetInside(float yaw, float pitch, float dist)
        {
            int tried = 0, covered = 0, house = 0, k = 0;
            var bad = new List<string>();
            foreach ((NVec2 at, SleepPlace place) in Beds())
                for (int i = k++ % 60; i < _hut.Count; i += 60)
                {
                    using (var play = new Play(at, place, yaw, pitch, dist))
                    {
                        play.LookAt(HutCenter);
                        Assert.IsTrue(play.OnScreen(_hut[i], out Vector2 px), "chòi phải lọt khung");
                        if (play.PetCovers(px, _hut[i])) { covered++; continue; }
                        if (play.What(px).StartsWith("/FoodHut")) { house++; continue; }   // nhìn từ sau vườn: nhà gỗ đứng chắn trước chòi thật
                        tried++;
                        string what = play.What(px);
                        play.DoubleTap(px);
                        if (play.Pet.Brain.SleepGoal != SleepPlace.Hut && play.Pet.SleepingAt != SleepPlace.Hut)
                            bad.Add($"bé ở {at} ({place}), gõ {V(_hut[i])} trúng {what} → {play.Pet.Brain.Activity} {play.Pet.SleepingAt}, chạm trúng bé {play.Pet.Taps} lần");
                    }
                }
            TestContext.WriteLine($"{tried} lần gõ vào chòi, {covered} điểm bị bé che, {house} điểm bị nhà gỗ che");
            Assert.Greater(tried, 100);
            CollectionAssert.IsEmpty(bad, bad.Count + "/" + tried + "\n" + string.Join("\n", bad.Take(12)));
        }

        [Test]
        public void DoubleTapHut_PetWalksInAndSleepsThere_ThenTapsWakeIt()
        {
            foreach ((NVec2 at, SleepPlace place) in Beds().Where((_, i) => i % 5 == 0).Append((new NVec2(0f, -2.5f), SleepPlace.None)))
                using (var play = new Play(at, place))
                {
                    play.LookAt(HutCenter);
                    play.OnScreen(HutCenter + Vector3.up * 0.6f, out Vector2 roof);
                    play.DoubleTap(roof);
                    for (int i = 0; i < 40 && !(play.Pet.IsSleeping && play.Pet.SleepingAt == SleepPlace.Hut); i++) play.Step(1f);
                    Assert.AreEqual(SleepPlace.Hut, play.Pet.SleepingAt, "bé từ " + at + " phải vào chòi ngủ");
                    Assert.IsTrue(play.Pets.Current.IsSleeping);
                    play.Step(2f);
                    play.OnScreen(play.Pet.BodyCenter, out Vector2 body);
                    int before = play.Pet.Taps;
                    play.Tap(body);
                    play.Step(0.6f);
                    play.OnScreen(play.Pet.BodyCenter, out body);
                    play.Tap(body);
                    Assert.AreEqual(before + 2, play.Pet.Taps, "bé trong chòi: chạm vào bé vẫn trúng bé");
                    Assert.IsFalse(play.Pet.IsSleeping, "chạm 2 lượt lên bé: dậy");
                }
        }

        /// <summary>Bé nằm TRÊN nệm chòi: thân dài hơn chỗ trũng giữa nệm nên phải kê ngang vành nệm, không theo đáy trũng (26/12: từng lún 13-18 cm).</summary>
        [Test]
        public void HutNest_HoldsTheBodyOnTopOfThePillow()
        {
            Vector3 nest = GardenBuilder.BedNest.Value;
            List<float> rim = _hut.Where(p => p.y > 0.4f && p.y < 0.75f)
                .Where(p => { float r = new Vector2(p.x - nest.x, p.z - nest.z).magnitude; return r > 0.25f && r < 0.45f; }).Select(p => p.y).OrderByDescending(y => y).ToList();
            Assert.Greater(rim.Count, 5, "phải lấy được điểm trên vành nệm");
            float top = rim[0];
            TestContext.WriteLine($"vành nệm {top:0.000} m, bé kê ở {nest.y:0.000} m ({rim.Count} điểm)");
            Assert.Less(top - nest.y, 0.06f, "lún vào nệm quá 6 cm là mất thân bé");
            Assert.Greater(top - nest.y, 0.01f, "bé phải ấn nhẹ vào nệm, không lơ lửng");
        }

        [Test]
        public void SingleTapHut_LeavesASleepingPetAlone()
        {
            foreach ((NVec2 at, SleepPlace place) in Beds())
                using (var play = new Play(at, place))
                {
                    play.LookAt(HutCenter);
                    play.OnScreen(HutCenter + Vector3.up * 0.5f, out Vector2 px);
                    if (play.PetCovers(px, HutCenter)) continue;
                    play.Tap(px);
                    play.Step(3f);
                    play.LookAt(HutCenter);
                    play.OnScreen(HutCenter + Vector3.up * 0.5f, out px);
                    play.Tap(px);   // 2 chạm cách nhau 3 giây không phải gõ 2 lần
                    play.Step(3f);
                    Assert.AreEqual(place, play.Pet.SleepingAt, "1 chạm vào chòi không bắt bé dời chỗ (" + at + ")");
                    Assert.AreEqual(0, play.Pet.Taps);
                }
        }

        [Test]
        public void DoubleTapGrass_LeavesASleepingPetAlone()
        {
            using (var play = new Play(new NVec2(0f, -2.5f), SleepPlace.Grass))
            {
                play.OnScreen(new NVec2(2.6f, -4.5f).ToGarden(), out Vector2 px);
                play.DoubleTap(px);
                play.Step(3f);
                Assert.AreEqual(SleepPlace.Grass, play.Pet.SleepingAt);
            }
        }

        [Test]
        public void TapSleepingPet_AnywhereOutside_StillWakesIt()
        {
            foreach ((NVec2 at, SleepPlace place) in Beds())
                using (var play = new Play(at, place))
                {
                    play.OnScreen(play.Pet.BodyCenter, out Vector2 px);
                    string what = play.What(px);
                    play.Tap(px);
                    play.Step(0.6f);
                    play.Tap(px);
                    play.Step(0.2f);
                    Assert.AreEqual(2, play.Pet.Taps, "bé ngủ ở " + at + " (" + place + ") phải chạm trúng được, đang trúng " + what);
                    Assert.IsFalse(play.Pet.IsSleeping, "chạm 2 lượt: dậy (" + at + ")");
                }
        }
    }
}
