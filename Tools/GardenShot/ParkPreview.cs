using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Walk.View;
using PawAI.Garden.View;
using PawAI.Battle.View;
using UnityEngine;

namespace GardenShot
{
/// <summary>
/// Chụp CÔNG VIÊN (G108) bằng đúng ParkScenery + WalkWorld + WalkSkyView của game, tô trên CPU. Gọi: tham số -park -tex=... -size=540x1170.
/// Tên cảnh: p_&lt;x&gt;_&lt;z&gt;_&lt;xoay&gt;_&lt;nghiêng&gt;_&lt;cách&gt;@&lt;giờ&gt; (điểm nhìn, hướng máy). Mỗi chỗ chơi có 1 bé mẫu đứng đúng chỗ của <see cref="ParkSpots"/>.
/// </summary>
internal static class ParkPreview
{
    private static readonly Color[] Coats = { new Color(1f, 1f, 1f), new Color(1f, 0.78f, 0.5f), new Color(0.72f, 0.74f, 0.8f), new Color(0.95f, 0.85f, 0.7f) };

    internal static GameObject Cat(Transform stage, Vector3 at, Vector3 facing, bool baby, int coat, string posed = null)
    {
        string name = baby ? "Cat_Baby" : "Cat_Teen";
        GameObject prefab = Resources.Load<GameObject>(posed ?? "Pets/Species/" + name);
        if (prefab == null) return null;
        GameObject cat = UnityEngine.Object.Instantiate(prefab);
        cat.transform.SetParent(stage, false);
        cat.transform.localPosition = at;
        cat.transform.localRotation = Quaternion.LookRotation(facing);
        cat.transform.localScale = Vector3.one * (baby ? 0.42f : 0.62f);
        var fur = new Material(Shader.Find("PawAI/Model")) { color = Coats[coat] };
        fur.SetTexture("_BaseMap", Resources.Load<Texture2D>("ModelTextures/" + name + "_Albedo"));
        foreach (MeshRenderer r in cat.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = fur;
        return cat;
    }

    /// <summary>"-play": chạy đúng ParkStage của game với công viên không mạng (bé hàng xóm), lần lượt ra từng chỗ chơi rồi rủ 1 bé chơi; chụp dọc đường.</summary>
    private static int Play(string[] args)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var cam = new GameObject("Main Camera").AddComponent<Camera>();
        Camera.main = cam;
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadowStrength = 0.7f;
        sun.shadows = LightShadows.Soft;
        var cfg = PawAI.Core.GameConfig.CreateDefault();
        var services = new PawAI.Core.ServiceLocator();
        services.Register(cfg);
        services.Register(new GardenConfig());
        services.Register(new DayCycle(() => DateTime.Now) { DebugHour = 10f });
        var dna = PawAI.Pet.DnaGenerator.Random(new PawAI.Core.SeededRandom(3));
        PawAI.Pet.PetWays ways = PawAI.Pet.PetWays.Read("1QSDEMHMKQ0e4a");   // G111: bé quấn chủ, hiếu động; thấy bạn tới là vẫy chân, chơi xong xoay một vòng
        var local = new PawAI.Online.LocalPark(new PawAI.Core.SeededRandom(5), cfg, () => new DateTime(2027, 1, 2, 13, 0, 0, DateTimeKind.Utc));   // 20 giờ ở Việt Nam
        ParkTrip trip = null;
        bool closed = false;
        ParkStage stage = ParkStage.Enter(services, new ParkPlanIn
        {
            Mine = new VisitGuest { Name = "Kem", Dna = dna, Stage = PawAI.Pet.EvolutionStage.Child, Ways = ways },
            Source = local,
            Ticket = () => new PawAI.Online.NetTicket { PetName = "Kem", DnaCode = PawAI.Pet.DnaCodec.Encode(dna), Stage = 2, Ways = ways.Write() },
        }, t => { trip = t; closed = true; });
        var begin = (System.Collections.IEnumerator)typeof(ParkStage).GetMethod("Begin", flags).Invoke(stage, null);
        bool loading = true;
        void Frame(int n)
        {
            for (int i = 0; i < n && !closed; i++)
            {
                Time.deltaTime = Time.unscaledDeltaTime = 1f / 30f;
                Time.time += Time.deltaTime;
                if (loading) loading = begin.MoveNext();
                foreach (MonoBehaviour m in stage.GetComponentsInChildren<MonoBehaviour>(false)) if (m.enabled) m.Tick();
            }
        }
        for (int i = 0; i < 2000 && loading; i++)
        {
            Frame(1);
            System.Threading.Thread.Sleep(1);
        }
        if (loading) throw new Exception("không vào được công viên");
        Frame(450);   // chờ hàng xóm tới
        var session = (PawAI.Online.ParkSession)typeof(ParkStage).GetField("_session", flags).GetValue(stage);
        ParkHud hud = ParkHud.Last;
        Console.WriteLine("vào: " + hud.Info + " | " + string.Join(", ", hud.Names.Select(p => p.Key + "=" + (p.Value ?? "(bé mình)"))));
        Directory.CreateDirectory(args[1]);
        Raster.TexDir = args.First(q => q.StartsWith("-tex=")).Substring(5);
        int[] wh = (args.FirstOrDefault(q => q.StartsWith("-size="))?.Substring(6) ?? "540x1170").Split('x').Select(int.Parse).ToArray();
        int shot = 0;
        void Shoot(string name)
        {
            Raster.ShadowAt = cam.transform.position + cam.transform.forward * 8f;
            var r = new Raster(wh[0], wh[1]);
            r.Draw(cam);
            using var f = File.Create(Path.Combine(args[1], (shot++).ToString("00") + "_" + name + ".ppm"));
            f.Write(System.Text.Encoding.ASCII.GetBytes("P6\n" + wh[0] + " " + wh[1] + "\n255\n"));
            f.Write(r.Finish(0.35f, 8f));
        }
        foreach (int spot in new[] { 0, 2, 3, 5 })
        {
            hud.Press(spot);
            Frame(420);
            Console.WriteLine("chỗ " + spot + ": đang ở " + session.Mine.Spot + " | " + string.Join(" ", PlayActor.Log.Distinct().Take(18)));
            PlayActor.Log.Clear();
            Shoot("cho" + spot);
        }
        hud.Speak(0);
        PawAI.Online.ParkPet other = session.Pets.First(p => p.Bot);
        typeof(ParkStage).GetField("_picked", flags).SetValue(stage, other.N);
        for (int act = 1; act <= 6; act++)
        {
            bool began = false;
            int frames = 0;
            hud.Ask((MeetAct)act);
            for (; frames < 3000; frames += 5)
            {
                Frame(5);
                bool now = session.PlayOf(session.Me) != null;
                if (now && !began && act == 1)
                {
                    Frame(330);
                    Shoot("choi");
                }
                began |= now;
                if (began && !now || !began && frames > 600) break;
            }
            Console.WriteLine("rủ " + (MeetAct)act + ": " + (began ? "chơi " + frames / 30 + " giây" : "không chơi") + " | " + string.Join(" ", PlayActor.Log.Where(l => l.StartsWith("Kem")).Distinct()));
            PlayActor.Log.Clear();
        }
        stage.CloseNow();
        Console.WriteLine("về: " + (trip == null ? "null" : trip.Plays + " lượt chơi, " + trip.Spots + " chỗ"));
        return trip != null && trip.Spots == 4 ? 0 : 1;
    }

    public static int Run(string[] args)
    {
        if (args.Contains("-play")) return Play(args);
        var stage = new GameObject("ParkStage");
        stage.transform.position = new Vector3(720f, 0f, 0f);
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadowStrength = 0.7f;
        sun.shadows = LightShadows.Soft;
        var cam = new GameObject("Main Camera").AddComponent<Camera>();
        cam.fieldOfView = WalkCamera.Fov;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 420f;
        Camera.main = cam;
        RenderSettings.fog = true;
        WalkWorld.Prepared prep = WalkWorld.PreparePark(WalkWorld.AvailableModels(ParkScenery.ModelSlots));
        WalkWorld world = WalkWorld.Spawn(stage.transform, prep);
        Console.WriteLine("dựng " + prep.Ms + " ms, " + prep.Scene.Items.Count + " món, khóm cỏ " + prep.Scene.Grass.Sum(g => g.Count) + ", đỉnh đồ " + prep.Scene.Structures.Sum(m => m.VertexCount));
        if (!args.Contains("-empty"))
            for (int s = 0; s < PawAI.Core.ParkPlan.Spots.Length; s++)
                for (int seat = 0; seat < PawAI.Core.ParkPlan.SpotSeats[s]; seat++)
                {
                    ParkPose p = ParkSpots.At(s, seat, 21.3f);
                    Cat(stage.transform, new Vector3(p.At.X, ParkMap.Height(p.At) + p.Up, p.At.Y), new Vector3(p.Face.X - p.At.X, 0f, p.Face.Y - p.At.Y), (s + seat) % 3 == 1, (s * 3 + seat) % Coats.Length);
                }
        foreach (string a in args.Where(q => q.StartsWith("-cat=")))   // thêm bé: -cat=x,z,hướng,lông[,nhỏ]
        {
            float[] v = a.Substring(5).Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
            Cat(stage.transform, new Vector3(v[0], ParkMap.Height(v[0], v[1]) + 0.03f, v[1]), Quaternion.Euler(0f, v[2], 0f) * Vector3.forward, v.Length > 4, (int)v[3]);
        }
        Directory.CreateDirectory(args[1]);
        Raster.TexDir = args.First(q => q.StartsWith("-tex=")).Substring(5);
        int[] wh = (args.FirstOrDefault(q => q.StartsWith("-size="))?.Substring(6) ?? "540x1170").Split('x').Select(int.Parse).ToArray();
        WalkSkyView sky = null;
        foreach (string a in args.Skip(2))
        {
            if (a.StartsWith("-")) continue;
            string[] at = a.Split('@');
            float[] v = at[0].Substring(2).Split('_').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
            var cycle = new DayCycle(() => DateTime.Now) { DebugHour = at.Length > 1 ? float.Parse(at[1], CultureInfo.InvariantCulture) : 11f };
            if (sky != null) sky.gameObject.SetActive(false);
            sky = WalkSkyView.Create(stage.transform, prep.Scene, cam, cycle, null, () => stage.transform.position);
            Vector3 focus = stage.transform.position + new Vector3(v[0], ParkMap.Height(v[0], v[1]) + 0.5f, v[1]);
            cam.transform.rotation = Quaternion.Euler(v[3], v[2], 0f);
            cam.transform.position = focus - cam.transform.forward * v[4];
            world.Refresh(cam);
            for (int i = 0; i < 40; i++)
            {
                Time.deltaTime = 1f / 30f;
                Time.time += Time.deltaTime;
                foreach (MonoBehaviour m in stage.GetComponentsInChildren<MonoBehaviour>(false)) if (m.enabled) m.Tick();
            }
            Raster.ShadowAt = focus;
            var r = new Raster(wh[0], wh[1]);
            r.Draw(cam);
            using var f = File.Create(Path.Combine(args[1], a + ".ppm"));
            f.Write(System.Text.Encoding.ASCII.GetBytes("P6\n" + wh[0] + " " + wh[1] + "\n255\n"));
            f.Write(r.Finish(0.35f, 8f));
        }
        return 0;
    }
}
}
