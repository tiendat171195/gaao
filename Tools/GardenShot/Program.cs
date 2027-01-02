using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using PawAI.Battle.View;
using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Economy;
using PawAI.Garden;
using PawAI.Garden.View;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using NVec2 = System.Numerics.Vector2;

namespace GardenShot
{
    /// <summary>Dựng vườn bằng mã thật của game (GardenBuilder...) rồi ghi từng góc máy × giờ trong ngày ra file cho engine.js.</summary>
    public static class GardenProgram
    {
        public static float Saturation = 8f;

        /// <summary>Góc máy: điểm nhìn, xoay, nghiêng, khoảng cách (như GardenCamera) — "game_*" là đúng góc người chơi thấy.</summary>
        private static readonly Dictionary<string, (float x, float z, float yaw, float pitch, float dist)> Cams = new Dictionary<string, (float, float, float, float, float)>
        {
            ["spawn"] = (0f, -2.5f, 0f, 50f, 12.5f),
            ["pond"] = (5.6f, 0.4f, 0f, 50f, 12.5f),
            ["house"] = (-6.4f, -4.2f, 0f, 50f, 12.5f),
            ["farm"] = (-4.6f, 5.2f, 0f, 50f, 12.5f),
            ["grow"] = (-3.55f, 4.35f, 0f, 46f, 5.6f),      // 3 luống nhìn gần (dùng với -crop= -grow=)
            ["rows"] = (-4.0f, 4.0f, 0f, 46f, 4.6f),         // soi luống rau
            ["rowclose"] = (-4.4f, 3.45f, 0f, 38f, 1.9f),    // sát cây rau luống trước
            ["dummy"] = (0.2f, 11.4f, 0f, 32f, 6.5f),        // soi hình nộm
            ["terrace"] = (3.6f, 9.2f, 0f, 50f, 12.5f),
            ["gate"] = (6.2f, -9.6f, 0f, 50f, 12.5f),
            ["leaves"] = (9.5f, -10.3f, 58f, 30f, 5.4f),      // soi 2 cánh cổng (G116), như người chơi xoay máy về phía cổng
            ["leavesgame"] = (8.6f, -10.2f, 0f, 50f, 8f),     // cổng nhìn từ hướng máy mặc định
            ["leavesout"] = (10.3f, -10.4f, -96f, 22f, 5.2f),   // từ ngoài vườn nhìn vào
            ["low"] = (0.6f, 0.6f, -14f, 30f, 12.5f),        // người chơi hạ máy thấp nhất: thấy trời, núi
            ["lowpond"] = (5.8f, 1.2f, 24f, 30f, 11f),
            ["season0"] = (-3.0f, 0.6f, 0f, 34f, 6f),        // 4 chỗ bày đồ theo mùa (G118), thêm -season=0..3
            ["season1"] = (-5.6f, -4.4f, -12f, 42f, 5.2f),
            ["season2"] = (5.1f, -3.1f, 0f, 34f, 6f),
            ["season3"] = (-4.5f, 10.3f, 0f, 34f, 6f),
            ["near"] = (0.4f, -1.6f, 0f, 38f, 7f),
            ["nearpond"] = (5.4f, -0.6f, 10f, 40f, 7.5f),
            ["stream"] = (7.5f, 5.0f, 0f, 46f, 8f),
            ["fall"] = (7.9f, 7.0f, 62f, 34f, 5.5f),
            ["rock"] = (-4.3f, 9.0f, 0f, 42f, 4.2f),         // tảng đá khô cạnh sân tập
            ["back"] = (2.5f, 12.0f, 0f, 30f, 12.5f),        // hạ máy thấp ở sân sau: thấy rừng ngoài rào
            ["left"] = (-6.5f, 4.5f, -68f, 30f, 12.5f),      // xoay máy nhìn ra 2 bên
            ["right"] = (6.5f, -6.0f, 72f, 30f, 12.5f),
            ["far"] = (0f, 0.5f, 0f, 50f, 20f),
            ["mill"] = (-7.6f, 9.6f, 0f, 38f, 7.5f),
            ["book"] = (-5.3f, -1.9f, 0f, 44f, 3.2f),        // gốc cây có sổ tay
            ["dig"] = (2.5f, -10.5f, 0f, 46f, 3.2f),         // ụ đất kho báu
            ["sand"] = (-6.5f, 6.4f, 0f, 46f, 5f),           // góc cát
            ["bubble"] = (GardenSpots.Toy(ToyKind.Bubbles).X, GardenSpots.Toy(ToyKind.Bubbles).Y, 0f, 40f, 3.4f),   // máy thổi bong bóng
            ["basket"] = (-6.1f, 2.3f, 0f, 46f, 2.2f),       // giỏ quả cạnh khay ăn
            ["feed"] = (-5.95f, 1.75f, 0f, 48f, 4.2f),       // chỗ cho ăn: khay + giỏ (thêm -tray=Fish: món trong khay)
            ["feedgame"] = (-5.3f, 0.8f, 0f, 50f, 12.5f),    // như người chơi thấy lúc bé ra ăn
            ["tray"] = (-5.85f, 1.4f, 0f, 50f, 2.0f),
            ["ball"] = (1.2f, 0.75f, 0f, 44f, 2.6f),
            ["meal"] = (0.2f, -3.15f, 0f, 52f, 3.1f),
            ["puddle"] = (-1.9f, -2.0f, 0f, 46f, 4.2f),      // vũng nước mưa trên lối đất (cần -wet=1)
            ["puddle2"] = (2.3f, -4.7f, 0f, 42f, 5.5f),
            ["arch"] = (3.0f, 1.9f, 0f, 36f, 7.5f),          // vòm hồng đầu lối dạo ven hồ
            ["archgame"] = (2.9f, 0.6f, 0f, 50f, 12.5f),     // như người chơi thấy lúc bé đi dạo tới vòm
            ["archlow"] = (2.75f, 1.9f, 10f, 20f, 8.4f),       // đứng ở bãi cỏ nhìn qua vòm ra ghế, đèn lồng, cầu
            ["memorial"] = (7.8f, 11.4f, 0f, 40f, 6.5f),
            ["bench"] = (5.4f, 4.6f, 0f, 40f, 7.5f),
            ["bed"] = (-8.2f, -1.4f, 0f, 42f, 7f),
            ["bridge"] = (7.4f, 5.2f, 8f, 36f, 6f),
            ["hut"] = (-7.4f, 1.4f, -28f, 34f, 9f),
            ["window"] = (-6.4f, 1.9f, -72f, 24f, 5.2f),
            ["apple"] = (-8.2f, -5.2f, 0f, 40f, 7f),
            ["hutback"] = (-7.4f, 1.8f, -150f, 38f, 9f),
            ["smoke"] = (-8.2f, 4.2f, 0f, 40f, 12.5f),
            ["ducks"] = (6.2f, 0.2f, 0f, 34f, 2.6f),        // máy bám theo vịt mẹ (Follow)
            ["ducksgame"] = (6.2f, 0.2f, 0f, 50f, 7f),
            ["poses"] = (2.4f, -6.6f, 0f, 16f, 3.9f),       // soi dáng nai, thỏ, vịt xếp hàng trên cỏ (ShowPoses)
            ["trees"] = (0f, -4f, 0f, 9f, 17f),              // hàng cây mẫu nhìn ngang (ShowTrees): sồi, táo, anh đào, bạch dương, liễu, thông
            ["rabbit"] = (0f, 0f, 0f, 44f, 6f),              // máy bám theo con thỏ / con nai đang ghé vườn, hướng máy mặc định
            ["deer"] = (0f, 0f, 0f, 40f, 9.5f),
            ["birch"] = (9.2f, -4.6f, 0f, 24f, 6f),          // nhóm bạch dương bên phải: soi vỏ cây
            ["birchfar"] = (-5.2f, 17.4f, 0f, 26f, 8f),      // bạch dương ngoài rào sau vườn
            ["birds"] = (1.6f, -4.6f, 0f, 24f, 2.1f),   // soi từng loài: xếp 3 dáng đứng + 3 dáng bay ngay trước máy (ShowBirds)
        };

        /// <summary>-season=0..3 (xuân, hạ, thu, đông), mặc định mùa xuân.</summary>
        public static PawAI.Core.YearSeason SeasonArg(string[] args)
        {
            string s = args.FirstOrDefault(x => x.StartsWith("-season="));
            return s == null ? PawAI.Core.YearSeason.Spring : (PawAI.Core.YearSeason)int.Parse(s.Substring(8));
        }

        public static int Main(string[] args)
        {
            if (args.Length < 3)
            {
                Console.WriteLine("dotnet run -c Release: <thư mục model của fbx.js> <thư mục ra> <góc máy>@<giờ> ...   góc máy: " + string.Join(" ", Cams.Keys) + " overview");
                return 1;
            }
            string root = AppContext.BaseDirectory;
            while (root != null && !Directory.Exists(Path.Combine(root, "Assets/PawAI"))) root = Path.GetDirectoryName(root);
            Models.Use(args[0], Path.Combine(root, "Assets/PawAI/Resources"));
            if (args.Contains("-walk")) return WalkPreview.Run(args);
            if (args.Contains("-park")) return ParkPreview.Run(args);
            if (args.Contains("-show")) return ShowPreview.Run(args);
            if (args.Contains("-arena")) return ArenaPreview.Run(args);

            var layout = GardenLayout.CreateDefault();
            var parent = new GameObject("Garden");
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadowStrength = 0.7f;
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.fieldOfView = 40f;
            Camera.main = cam;
            GardenBuildResult built = GardenBuilder.Build(layout, parent.transform);
            RenderSettings.fog = true;
            RenderSettings.fogStartDistance = 32f;
            RenderSettings.fogEndDistance = 210f;
            cam.farClipPlane = 420f;

            var cycle = new DayCycle(() => DateTime.Now) { DebugHour = 12f };
            var color = new ColorAdjustments();
            PetController pet = null;
            var day = parent.AddComponent<DayNightView>();
            day.Init(cycle, sun, cam, color, layout, built, () => pet);
            bool Has(string f) => args.Contains(f);
            var decor = new List<DecorKind> { DecorKind.Bench };   // -plain: vườn người chơi mới (có sẵn ghế gỗ + vòm hồng)
            if (Has("-plain")) args = args.Concat(new[] { "-lanterns", "-windmill" }).ToArray();
            if (!Has("-lanterns")) decor.Add(DecorKind.Lanterns);
            if (!Has("-windmill")) decor.Add(DecorKind.Windmill);
            if (!Has("-arch")) decor.Add(DecorKind.FlowerArch);
            foreach (DecorKind d in decor) DecorBuilder.Build(d, built.Obstacles);
            FarmView farmView = FarmView.Build(parent.transform, built.Obstacles, layout, Farm(args.FirstOrDefault(a => a.StartsWith("-crop="))?.Substring(6) ?? (args.Contains("-berry") ? "Blueberry" : null), args.FirstOrDefault(a => a.StartsWith("-grow="))?.Substring(6), args.Contains("-dry"), args.Contains("-pest"), args.Contains("-asked")), () => pet);
            // -leaf=x,y,z,hướng,nghiêng[,Carrot] = lá sen bé ngậm (GardenHabits.TickLotus) lơ lửng ở đó: đựng nước, hay đựng 1 vụ quả
            foreach (string leafArg in args.Where(a => a.StartsWith("-leaf=")))
            {
                string[] q = leafArg.Substring(6).Split(',');
                float F(int k) => float.Parse(q[k], CultureInfo.InvariantCulture);
                Transform leaf = new GameObject("Lotus").transform;
                leaf.SetParent(parent.transform, false);
                leaf.localPosition = new Vector3(F(0), F(1), F(2));
                leaf.localRotation = Quaternion.Euler(0f, F(3), 0f) * Quaternion.Euler(-8f + 55f * F(4), 0f, 0f);
                SceneryUnity.Spawn(PawAI.Garden.Scenery.TrinketGen.HeldLeaf(0.16f), leaf, "Leaf");
                if (q.Length < 6) continue;
                var fruit = (CropKind)Enum.Parse(typeof(CropKind), q[5]);
                for (int k = 0; k < new FarmConfig().Crops.First(c => c.Kind == fruit).Yield; k++) farmView.FruitOn(fruit, leaf, FarmView.LeafSpot(k), 0.045f);
            }
            var weather = new GameObject("Weather").AddComponent<WeatherView>();
            weather.Now = new WeatherNow { Day = WeatherKind.Sunny, Cloud01 = 0.2f };
            if (args.Contains("-rain")) weather.Now = new WeatherNow { Day = WeatherKind.Showers, Raining = true, Rain01 = 0.8f, Cloud01 = 0.9f };
            if (args.Contains("-snow")) weather.Now = new WeatherNow { Day = WeatherKind.Snow, Snowing = true, Snow01 = 1f, Cloud01 = 0.75f };
            if (!args.Contains("-noseason")) weather.SeasonNow = SeasonArg(args);   // mùa xuân (G112); -noseason = cảnh thường
            string soaked = args.FirstOrDefault(x => x.StartsWith("-wet="));   // -wet=0..1: đất ướt + vũng nước (sau mưa)
            if (soaked != null) weather.Wet = float.Parse(soaked.Substring(5), CultureInfo.InvariantCulture);
            GardenAtmosphere atmo = GardenAtmosphere.Create(parent.transform, built.Scenery, weather, day, () => pet);

            Extras(parent.transform, built, layout, args);

            // bé đứng giữa vườn để ước cỡ (không gắn PetController: bướm không giật mình)
            var cat = new GameObject("Pet").AddComponent<ActorModel>();
            string body = args.FirstOrDefault(a => a.StartsWith("-model="));   // -model=Cat_Baby,0.36: bé nào, cao bao nhiêu mét
            string[] who = body?.Substring(7).Split(',');
            cat.Path = "Pets/Species/" + (who != null ? who[0] : "Cat_Teen");
            cat.Height = who != null && who.Length > 1 ? float.Parse(who[1], CultureInfo.InvariantCulture) : 0.62f;
            string at = args.FirstOrDefault(a => a.StartsWith("-pet="));   // -pet=7.4,5.95: chỗ bé đứng (mặt cầu, sau gốc cây...)
            float[] xz = at?.Substring(5).Split(',').Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray();
            cat.transform.position = (xz != null ? new NVec2(xz[0], xz[1]) : new NVec2(0.35f, -2.6f)).ToGarden();
            string facing = args.FirstOrDefault(a => a.StartsWith("-face="));   // -face=158: mặt bé quay hướng nào (độ)
            cat.transform.rotation = Quaternion.Euler(0f, facing != null ? float.Parse(facing.Substring(6), CultureInfo.InvariantCulture) : 158f, 0f);
            built.Scenery.PetFeet = () => cat.transform.position;
            bool board = args.Any(a => a.StartsWith("-board=") || a.StartsWith("-visit="));   // bàn cờ ca-rô 2 bé vẽ trên đất (BoardPreview): bé mẫu lẻ cất đi
            if (board) BoardPreview.Build(parent.transform, args);
            if (args.Contains("-cpu") && !board && !args.Any(a => a.StartsWith("-stink=")))   // Raster không vẽ ActorModel: dựng lưới thật của bé tại chỗ
                ArenaPreview.Actor(cat.transform, cat.Path, cat.Path.Substring(cat.Path.LastIndexOf('/') + 1), Vector3.zero, 0f, cat.Height, Color.white);

            var bow = new GardenRainbow();
            GlowFx bowFx = null;

            // cổng vườn (G116): -gate=open (mặc định) | closed | ajar (đóng, đang có bé khách đi qua)
            GardenGateView gate = GardenGateView.Create(parent.transform);
            string how = args.FirstOrDefault(a => a.StartsWith("-gate="))?.Substring(6) ?? "open";
            gate.Set(how == "open", true);
            if (how == "ajar")
                for (int i = 0; i < 90; i++)
                {
                    Time.deltaTime = 1f / 30f;
                    gate.Pass(gate.Center);
                    gate.Tick();
                }
            if (args.Any(a => a.StartsWith("-visit="))) return BoardPreview.Visit(parent.transform, cam, args[1], args, new YardMap(layout, GardenGround.Terrain, built.Scenery.Plan.Trees, built.Scenery.Plan.HideBushes), gate);

            if (Has("-tap")) return TapCheck.Run(cam, layout, farmView) == 0 ? 0 : 1;

            foreach (string a in args.Skip(2))
            {
                if (a.StartsWith("-")) continue;
                string[] p = a.Split('@');
                float hour = p.Length > 1 ? float.Parse(p[1], CultureInfo.InvariantCulture) : 12f;
                cycle.DebugHour = hour;
                day.Paused = true;    // đổi giờ là đổi ngay, không chuyển dần
                day.Paused = false;
                Place(cam, p[0], layout, out Vector3 focus, out float push);
                atmo.FogPush = () => push;
                RenderSettings.fogStartDistance = 32f;
                typeof(GardenAtmosphere).GetField("_fogPushed", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(atmo, false);
                typeof(GardenAtmosphere).GetMethod("Sample", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(atmo, null);
                typeof(GardenAtmosphere).GetMethod("Snap", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(atmo, null);
                UnityEngine.Random.InitState(11);
                string sec = args.FirstOrDefault(q => q.StartsWith("-sec="));
                int seconds = sec != null ? int.Parse(sec.Substring(5)) : 7;   // chạy 7 giây cho lá rơi, bướm bay vào khung
                for (int i = 0; i < 30 * seconds; i++)
                {
                    Time.deltaTime = 1f / 30f;
                    Time.time += Time.deltaTime;
                    foreach (MonoBehaviour m in parent.GetComponentsInChildren<MonoBehaviour>(false)) if (m.enabled) m.Tick();
                }
                if (p[0] == "birds") ShowBirds(cam, focus);
                if (p[0] == "poses") ShowPoses(focus);
                if (p[0] == "trees") ShowTrees(focus);
                if ((p[0] == "rabbit" || p[0] == "deer") && parent.GetComponentsInChildren<GardenWildlife>(true).FirstOrDefault() is GardenWildlife wild)
                    foreach (PawAI.Garden.Scenery.WildAnimal w in wild.Life.Animals)
                    {
                        Console.WriteLine("thú: " + w.Kind + " " + w.State + " " + w.Pos + " cúi " + w.Graze.ToString("0.00"));
                        if (w.State == PawAI.Garden.Scenery.WildAnimal.Mode.Gone || w.Kind.ToString().ToLowerInvariant() != p[0]) continue;
                        focus = w.Pos.ToGarden();
                        Set(cam, focus, Cams[p[0]].Item3, Cams[p[0]].Item4, Cams[p[0]].Item5);
                        break;
                    }
                if (p[0].StartsWith("ducks") && parent.GetComponentsInChildren<GardenDucks>(true).FirstOrDefault() is GardenDucks ducks)
                {
                    PawAI.Garden.Scenery.Duck m = ducks.Family.Ducks[0];
                    Console.WriteLine("vịt: " + ducks.Family.State + ", mẹ " + m.Pos + " hướng " + (m.Heading * 57.3f).ToString("0") + "° tốc độ " + m.Speed.ToString("0.00") + " chúi " + m.Pitch.ToString("0.00"));
                    focus = new Vector3(m.Pos.X, built.Scenery.Terrain.WaterLevel - 0.4f, m.Pos.Y);
                    Set(cam, focus, Cams[p[0]].Item3, Cams[p[0]].Item4, Cams[p[0]].Item5);
                }
                for (int i = 0; i < 3; i++)   // DecorLife (không chạy ở đây) thắp lồng đèn theo giờ
                    foreach (Transform t in built.Obstacles.GetComponentsInChildren<Transform>(true))
                        if (t.name == "Lantern" + i)
                            foreach (MeshRenderer r in t.GetComponentsInChildren<MeshRenderer>(true))
                            {
                                var m = new Material(r.sharedMaterial);
                                DecorBuilder.LightLantern(m, m.color, Mathf.Clamp01(day.Night * 1.8f) * 0.62f);
                                r.sharedMaterial = m;
                            }
                Saturation = color.saturation.value;
                string evolve = args.FirstOrDefault(q => q.StartsWith("-evolve="));   // lễ tiến hóa giữa vườn: xem EvolvePreview
                if (evolve != null)
                {
                    EvolvePreview.Run(args[1], a, evolve.Substring(8), parent, cam, layout, cat);
                    continue;
                }
                string stink = args.FirstOrDefault(q => q.StartsWith("-stink="));   // bé dơ: khói mùi (xem StinkPreview), -face= hướng mặt bé (độ)
                if (stink != null)
                {
                    string face = args.FirstOrDefault(q => q.StartsWith("-face="));
                    if (face != null) cat.transform.rotation = Quaternion.Euler(0f, float.Parse(face.Substring(6), CultureInfo.InvariantCulture), 0f);
                    StinkPreview.Run(cat.transform, stink.Substring(7), args.FirstOrDefault(q => q.StartsWith("-rumble="))?.Substring(8));
                }
                if (Has("-rainbow"))   // cầu vồng sau mưa: đứng yên trong vườn, đổi góc máy để soi
                {
                    bowFx ??= GlowFx.Create(parent.transform, 200);
                    bow.Draw(bowFx, 1f, cam.transform.position, 1f / 30f);
                    bowFx.Tick();
                }
                if (Has("-cpu"))   // không có trình duyệt: tô bằng Raster (thêm -tex=<thư mục raster_tex.py> -size=rộngxcao)
                {
                    Directory.CreateDirectory(args[1]);
                    Raster.TexDir = args.First(q => q.StartsWith("-tex=")).Substring(5);
                    int[] wh = (args.FirstOrDefault(q => q.StartsWith("-size="))?.Substring(6) ?? "540x1170").Split('x').Select(int.Parse).ToArray();
                    Raster.ShadowAt = focus;
                    var r = new Raster(wh[0], wh[1]);
                    r.Draw(cam);
                    using var f = File.Create(Path.Combine(args[1], a + ".ppm"));
                    f.Write(System.Text.Encoding.ASCII.GetBytes("P6\n" + wh[0] + " " + wh[1] + "\n255\n"));
                    f.Write(r.Finish(0.35f, color.saturation.value));
                }
                else GardenDump.Write(args[1], a, focus, p[0] == "overview" ? 24f : 17f, 0.35f);
            }
            return 0;
        }

        /// <summary>Món GardenScene thêm lúc chạy (ngoài GardenBuilder): gốc cây có sổ, 2 ụ kho báu, góc cát, bóng, hộp quà (-gift), tô ăn (-meal=Porridge).</summary>
        private static void Extras(Transform parent, GardenBuildResult built, GardenLayout layout, string[] args)
        {
            PetBookStand.Build(built.Obstacles, () => { }).HasNews = () => true;
            TreasureSpotView first = TreasureSpotView.Create(parent, layout.DigSpots[1].ToGarden(), 0);
            TreasureSpotView.Create(parent, layout.DigSpots[5].ToGarden(), 1);
            if (args.Contains("-dig")) first.Pop();
            var time = new ManualTimeProvider(new DateTime(2026, 12, 22, 8, 0, 0, DateTimeKind.Utc));
            var pets = new PetService(time, new SeededRandom(1), new InMemorySaveService(new NewtonsoftSerializer()), new EventBus(), GameConfig.CreateDefault());
            pets.LoadOrCreate("Kem");
            var toilet = new ToiletService(pets, time, new EventBus());
            GardenToilet corner = GardenToilet.Create(parent, toilet, null);
            if (args.Contains("-dirty"))
            {
                toilet.Data.Dirt = 4;
                toilet.Data.Mess.Add(new ToiletMess { X = GardenSpots.LitterBox.X + 1.5f, Y = GardenSpots.LitterBox.Y - 0.8f });
                typeof(GardenToilet).GetMethod("Sync", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(corner, null);
            }
            if (args.Contains("-dug"))   // bé vừa cào 1 hố, lấp 1 hố, đi vài bước trên cát
            {
                SandView sand = corner.GetComponentsInChildren<SandView>(true)[0];
                var spots = new[] { new NVec2(0.26f, -0.38f), new NVec2(-0.3f, -0.5f) };
                for (int i = 0; i < 6; i++) foreach (NVec2 q in spots) sand.Bed.Scoop(q + new NVec2(i % 2 == 0 ? 0.035f : -0.035f, 0f), new NVec2(i % 2 == 0 ? 0.35f : -0.35f, 1f));
                for (int i = 0; i < 7; i++) sand.Bed.Fill(spots[1], 0.012f, 1.25f);
                for (int i = 0; i < 9; i++) sand.Bed.Press(new NVec2(0.75f - i * 0.11f, 0.35f + (i % 2) * 0.1f - i * 0.03f));
            }
            var bubbles = new GameObject("BubbleMachine");
            bubbles.transform.SetParent(parent, false);
            bubbles.transform.position = GardenSpots.Toy(ToyKind.Bubbles).ToGarden();
            PropModels.Mount("Toy_BubbleMachine", bubbles.transform);
            var ball = new GameObject("Ball");
            ball.transform.SetParent(parent, false);
            ball.transform.position = GardenSpots.Toy(ToyKind.Ball).ToGarden() + Vector3.up * 0.08f;
            PropModels.Mount("Toy_Ball", ball.transform);
            if (args.Contains("-gift")) GiftBoxView.Create(parent, () => { });
            string meal = args.FirstOrDefault(a => a.StartsWith("-meal="));
            if (meal != null)
            {
                MealView dish = MealView.Create(parent, (FoodKind)Enum.Parse(typeof(FoodKind), meal.Substring(6)), new NVec2(0.2f, -3.1f).ToGarden());
                dish.SetPortion(args.Contains("-half") ? 0.5f : 1f);
            }
            string tray = args.FirstOrDefault(a => a.StartsWith("-tray="));   // món bày trong khay như PetController.ServeMeal (bé đứng ở UsePoint)
            if (tray != null)
            {
                string[] q = tray.Substring(6).Split(',');
                MealView dish = MealView.Create(parent, (FoodKind)Enum.Parse(typeof(FoodKind), q[0]), GardenBuilder.TrayFloor.Value, null, q.Length > 1 ? q[1] : null);
                dish.PlaceInTray(layout.Get(ZoneType.FoodHut).UsePoint.ToGarden());
                Console.WriteLine("khay: tâm " + GardenBuilder.TrayFloor.Value + " lòng " + GardenBuilder.TrayInner + " m · " + q[0] + " bán kính " + dish.Radius + " lệch " + (dish.transform.position - GardenBuilder.TrayFloor.Value).magnitude);
            }
            if (args.Contains("-foods"))   // đủ món xếp hàng (so cỡ, màu)
            {
                var kinds = new[] { FoodKind.Kibble, FoodKind.Fish, FoodKind.Apple, FoodKind.Milk, FoodKind.Porridge, FoodKind.Pate, FoodKind.Fruit, FoodKind.Snack };
                for (int i = 0; i < kinds.Length; i++)
                    MealView.Create(parent, kinds[i], new NVec2(-0.75f + i % 4 * 0.62f, -2.85f - i / 4 * 0.6f).ToGarden(), null, args.Contains("-carrot") ? "Prop_Carrot" : args.Contains("-pumpkin") ? "Prop_Pumpkin" : args.Contains("-blue") ? "Prop_Blueberry" : "Prop_Strawberry").SetPortion(args.Contains("-half") ? 0.5f : 1f);
            }
            string wet = args.FirstOrDefault(a => a.StartsWith("-wet="));
            if (wet != null)
            {
                GardenPuddles.Create(parent).Step(float.Parse(wet.Substring(5), System.Globalization.CultureInfo.InvariantCulture));
                foreach (System.Numerics.Vector4 s in PawAI.Garden.Scenery.TrinketGen.PuddleSpots(GardenGround.Terrain)) Console.WriteLine("vũng nước " + s);
            }
            if (args.Contains("-trinkets"))   // giỏ bánh cối xay, lá sen bé ngậm, trái tim, bãi bậy
            {
                Vector3 At(float x, float z) => new NVec2(x, z).ToGarden();
                Transform basket = Prim.Group(parent, "Basket", At(0.9f, 0.75f));
                SceneryUnity.Spawn(PawAI.Garden.Scenery.TrinketGen.WickerBasket(), basket, "Wicker");
                for (int i = 0; i < 2; i++)
                {
                    Transform pile = Prim.Group(basket, "Cookies", new Vector3(i == 0 ? -0.045f : 0.05f, PawAI.Garden.Scenery.TrinketGen.BasketFloor + 0.005f, i == 0 ? 0.02f : -0.03f));
                    pile.localRotation = Quaternion.Euler(i == 0 ? 6f : -5f, i * 140f, 0f);
                    pile.localScale = Vector3.one * 0.62f;
                    PropModels.Mount("Prop_Cookies", pile);
                }
                Transform leaf = Prim.Group(parent, "Leaf", At(1.4f, 0.65f) + Vector3.up * 0.12f);
                leaf.localRotation = Quaternion.Euler(-8f, 0f, 4f);
                SceneryUnity.Spawn(PawAI.Garden.Scenery.TrinketGen.HeldLeaf(0.16f), leaf, "Leaf");
                GameObject drop = SceneryUnity.Spawn(PawAI.Garden.Scenery.TrinketGen.LeafWater(0.1f), leaf, "Water");
                drop.transform.localPosition = new Vector3(0f, -0.008f, 0f);
                drop.GetComponent<MeshRenderer>().sharedMaterial = SceneryUnity.PuddleMat;
                SceneryUnity.Spawn(PawAI.Garden.Scenery.TrinketGen.Curl(2), Prim.Group(parent, "Curl", At(1.85f, 0.75f)), "Curl");
                SceneryUnity.Spawn(PawAI.Garden.Scenery.TrinketGen.Heart(0.24f, PawAI.Garden.Scenery.Pal.Hex("#EE6684")), Prim.Group(parent, "Heart", At(1.95f, 1.15f) + Vector3.up * 0.25f), "Heart");
            }
        }

        /// <summary>Hàng mẫu chim nhỏ: 3 loài đứng trên cỏ, 3 loài đang bay phía sau.</summary>
        private static void ShowBirds(Camera cam, Vector3 focus)
        {
            var feather = (Material)typeof(GardenBirds).GetProperty("Feather", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            for (int k = 0; k < 3; k++)
            {
                var kind = (PawAI.Garden.Scenery.BirdKind)k;
                Transform stand = SceneryUnity.Spawn(PawAI.Garden.Scenery.BirdGen.Standing(kind), null, "SampleStand" + k).transform;
                stand.position = new Vector3(focus.x + (k - 1) * 0.3f, GardenGround.Height(focus.x + (k - 1) * 0.3f, focus.z - 0.1f), focus.z - 0.1f);
                stand.rotation = Quaternion.Euler(k == 1 ? 40f : 0f, 118f + k * 52f, 0f);
                Transform fly = Prim.Group(null, "SampleFly" + k);
                SceneryUnity.Spawn(PawAI.Garden.Scenery.BirdGen.Flying(kind), fly, "Body");
                for (int s = -1; s <= 1; s += 2)
                {
                    Transform w = SceneryUnity.Spawn(PawAI.Garden.Scenery.BirdGen.Wing(kind, s), fly, "Wing").transform;
                    w.localPosition = new Vector3(PawAI.Garden.Scenery.BirdGen.Shoulder.X * s, PawAI.Garden.Scenery.BirdGen.Shoulder.Y, PawAI.Garden.Scenery.BirdGen.Shoulder.Z);
                    w.localRotation = Quaternion.Euler(0f, 0f, s * (k == 0 ? 35f : k == 1 ? 5f : -28f));
                }
                fly.position = new Vector3(focus.x + (k - 1) * 0.36f, focus.y + 0.42f, focus.z + 0.25f);
                fly.rotation = Quaternion.Euler(-8f, 60f + k * 55f, 0f);
                foreach (MeshRenderer r in stand.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = feather;
                foreach (MeshRenderer r in fly.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = feather;
            }
        }

        /// <summary>Hàng cây mẫu nhìn ngang tầm mắt (cảnh đi dạo nhìn cây kiểu này): bản đủ chi tiết ở trước, bản ít chi tiết ở sau.</summary>
        private static void ShowTrees(Vector3 focus)
        {
            var kinds = new[] { PawAI.Garden.Scenery.TreeKind.Oak, PawAI.Garden.Scenery.TreeKind.Apple, PawAI.Garden.Scenery.TreeKind.Cherry };
            for (int i = 0; i < 6; i++)
            {
                bool low = i >= 3;
                PawAI.Garden.Scenery.TreeModel t = PawAI.Garden.Scenery.TreeGen.Build(kinds[i % 3], 9300 + (int)kinds[i % 3] * 10 + i, 1f, low);
                Transform at = SceneryUnity.Spawn(t.Mesh, null, "Tree" + i).transform;
                at.position = new Vector3(focus.x + (i % 3 - 1) * 3.1f, GardenGround.Height(focus.x, focus.z + (low ? 6f : 0f)), focus.z + (low ? 6f : 0f));
                if (low) at.position += new Vector3(1.4f, 0f, 0f);
                Console.WriteLine("cây " + t.Kind + (low ? " ít chi tiết" : "") + ": " + t.Mesh.TriangleCount + " tam giác, cao " + t.Height.ToString("0.0") + " m, tán " + t.CanopyRadius.ToString("0.0") + " m");
            }
        }

        /// <summary>Hàng mẫu dáng thú: nai đứng / gặm cỏ / bước / chạy, thỏ ngồi / gặm / bật nhảy, vịt.</summary>
        private static void ShowPoses(Vector3 focus)
        {
            void One(PawAI.Garden.Scenery.WildAnimal a, float x, float z)
            {
                bool deer = a.Kind == PawAI.Garden.Scenery.WildKind.Deer;
                GardenCritter c = GardenCritter.Create(deer ? CritterRig.Deer : CritterRig.Rabbit, null, "Pose", 0f, true);
                a.Pos = new NVec2(focus.x + x, focus.z + z);
                a.Heading = 1.9f;
                GardenWildlife.Pose(c, a, 0.4f);
            }
            var deerKind = PawAI.Garden.Scenery.WildKind.Deer;
            One(new PawAI.Garden.Scenery.WildAnimal { Kind = deerKind, Graze = 0.5f }, -1.6f, 0.9f);
            One(new PawAI.Garden.Scenery.WildAnimal { Kind = deerKind, Graze = 1f }, -0.3f, 0.9f);
            One(new PawAI.Garden.Scenery.WildAnimal { Kind = deerKind, Stride = 0.5f, Gait = 0.9f, Look = 0.5f }, 0.9f, 0.9f);
            One(new PawAI.Garden.Scenery.WildAnimal { Kind = deerKind, Stride = 1f, Gait = 1.6f, Speed = 3f }, 2.2f, 1.0f);
            One(new PawAI.Garden.Scenery.WildAnimal(), -1.3f, -0.55f);
            One(new PawAI.Garden.Scenery.WildAnimal { Crouch = 1f, Graze = 1f }, -0.75f, -0.55f);
            One(new PawAI.Garden.Scenery.WildAnimal { Crouch = 1f }, -0.2f, -0.55f);
            One(new PawAI.Garden.Scenery.WildAnimal { Crouch = 1f, Hop = 0.1f, Pitch = -0.3f, Speed = 2f }, 0.35f, -0.55f);
            One(new PawAI.Garden.Scenery.WildAnimal { Crouch = 0.35f, Look = -0.8f }, 0.9f, -0.55f);
        }

        private static void Place(Camera cam, string name, GardenLayout layout, out Vector3 focus, out float push)
        {
            push = 0f;
            if (name == "overview")   // cảnh mở đầu: CameraIntro tính khung cho màn dọc 1080 × 1920
            {
                (NVec2 c, float d, float pitch) = Overview(layout);
                focus = new Vector3(c.X, 0f, c.Y);
                Set(cam, focus, -CameraIntro.DriftDegrees, pitch, d);
                push = d - 12.5f;
                return;
            }
            (float x, float z, float yaw, float pitch, float dist) v;
            if (name.StartsWith("at_"))   // góc tự đặt: at_<x>_<z>_<xoay>_<nghiêng>_<cách>
            {
                float[] q = name.Substring(3).Split('_').Select(t => float.Parse(t, CultureInfo.InvariantCulture)).ToArray();
                v = (q[0], q[1], q[2], q[3], q[4]);
            }
            else v = Cams[name];
            focus = new Vector3(v.x, GardenGround.Height(v.x, v.z), v.z);
            Set(cam, focus, v.yaw, v.pitch, v.dist);
        }

        private static (NVec2, float, float) Overview(GardenLayout layout)
        {
            float d = CameraIntro.FrameDistance(layout.Min, layout.Max, 40f, 1080f / 1920f, -CameraIntro.DriftDegrees, CameraIntro.Pitch);
            return ((layout.Min + layout.Max) * 0.5f, d, CameraIntro.Pitch);
        }

        /// <summary>Như GardenCamera.Apply: nhìn vào điểm trên mặt đất + 0,5 m.</summary>
        private static void Set(Camera cam, Vector3 focus, float yaw, float pitch, float dist)
        {
            Quaternion r = Quaternion.Euler(pitch, yaw, 0f);
            cam.transform.rotation = r;
            cam.transform.position = focus + Vector3.up * 0.5f - r * Vector3.forward * dist;
        }

        // Vườn rau đang có cây: luống 1 chín, luống 2 đang lớn, luống 3 mầm. `crop` (-crop=Pumpkin) = cả 3 luống loại đó: chín / đang lớn / vừa gieo.
        /// <summary>`pest` (-pest) = luống nào có cây chưa chín thì có sâu; `asked` (-asked) = đã nhờ bé tưới / bắt sâu / hái cả 3 luống (dấu chân).
        /// `grow` (-grow=0.1,0.5,1) = 3 luống lớn tới bấy nhiêu phần; `dry` = đất khô 8 giờ rồi, cây rũ.</summary>
        private static FarmService Farm(string crop, string grow = null, bool dry = false, bool pest = false, bool asked = false)
        {
            var t0 = new DateTime(2026, 12, 22, 8, 0, 0, DateTimeKind.Utc);
            var time = new ManualTimeProvider(t0);
            var bus = new EventBus();
            GameConfig cfg = GameConfig.CreateDefault();
            var pets = new PetService(time, new SeededRandom(1), new InMemorySaveService(new NewtonsoftSerializer()), bus, cfg);
            pets.LoadOrCreate("Kem");
            var health = new HealthService(pets, time, cfg);
            var evo = new EvolutionService(pets, health, time, bus, cfg);
            var care = new CareActionService(pets, health, evo, new GardenConfig(), time, bus);
            var farm = new FarmService(pets, care, time, bus);
            if (crop != null)
            {
                var kind = (CropKind)Enum.Parse(typeof(CropKind), crop);
                farm.Stage(0);   // tạo dữ liệu vườn rau
                while (pets.Farm.Seeds.Count <= (int)kind) pets.Farm.Seeds.Add(0);
                pets.Farm.Seeds[(int)kind] = 3;
                double need = farm.Def(kind).GrowHours;
                double[] at = grow != null ? grow.Split(',').Select(v => double.Parse(v, CultureInfo.InvariantCulture)).ToArray() : new[] { 1.0, 0.75, 0.05 };
                for (int i = 0; i < 3; i++) if (at[i] >= 0) farm.Plant(i, kind);   // số âm = luống để trống
                for (int i = 0; i < 3; i++) pets.Farm.Plots[i].GrownHours = need * at[i];
                if (dry) for (int i = 0; i < 3; i++) pets.Farm.Plots[i].WetUntilUtc = t0.AddHours(-8);
                for (int i = 0; i < 3 && pest; i++) farm.AddPest(i);
                for (int i = 0; i < 3 && asked; i++) if (farm.NeedOf(i) is FarmJob job) farm.Order(i, job);
                Console.WriteLine(crop + ": " + farm.Stage(0) + " / " + farm.Stage(1) + " / " + farm.Stage(2));
                return farm;
            }
            farm.Plant(0, CropKind.Strawberry);
            farm.Plant(1, CropKind.Carrot);
            farm.Plant(2, CropKind.Strawberry);
            pets.Farm.Plots[0].GrownHours = 24;
            pets.Farm.Plots[1].GrownHours = 50;
            pets.Farm.Plots[2].GrownHours = 3;
            pets.Farm.Basket[0] = 5;
            pets.Farm.Basket[1] = 6;
            pets.Farm.Basket[2] = 4;
            return farm;
        }
    }
}
