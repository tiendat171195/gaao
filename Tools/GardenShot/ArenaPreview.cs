using System;
using System.Globalization;
using System.Linq;
using PawAI.Battle;
using PawAI.Battle.View;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GardenShot
{
    /// <summary>
    /// Chụp bãi Săn quái + sân 1vs1 (23/12): đúng ArenaBuilder của game, nắng của vườn (DayNightView), sương + máy quay như HuntScene / DuelScene.
    /// Tên cảnh: h&lt;map 0..9&gt; (săn, giờ riêng của map), d&lt;vùng&gt;[_&lt;độ xoay&gt;]@&lt;giờ&gt; (1vs1). Gọi: tham số -arena.
    /// </summary>
    internal static class ArenaPreview
    {
        private static readonly Vector3 At = new Vector3(300f, 0f, 0f);

        public static int Run(string[] args)
        {
            var layout = GardenLayout.CreateDefault();
            var garden = new GameObject("Garden");
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadowStrength = 0.7f;
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            Camera.main = cam;
            cam.farClipPlane = 420f;
            GardenBuildResult built = GardenBuilder.Build(layout, garden.transform);
            var cycle = new DayCycle(() => DateTime.Now) { DebugHour = 12f };
            var color = new ColorAdjustments();
            var day = garden.AddComponent<DayNightView>();
            day.Init(cycle, sun, cam, color, layout, built, () => null);
            foreach (string a in args.Skip(2))
            {
                if (a.StartsWith("-")) continue;
                string[] p = a.Split('@');
                string[] n = p[0].Substring(1).Split('_');
                bool duel = p[0][0] == 'd';
                int region = int.Parse(n[0]);
                garden.SetActive(true);
                RenderSettings.fog = true;
                RenderSettings.fogStartDistance = 32f;
                RenderSettings.fogEndDistance = 210f;
                cycle.DebugHour = p.Length > 1 ? float.Parse(p[1], CultureInfo.InvariantCulture) : 12f;
                day.Paused = true;
                day.Paused = false;
                for (int i = 0; i < 30; i++)
                {
                    Time.deltaTime = 1f / 30f;
                    Time.time += Time.deltaTime;
                    day.Tick();
                }
                HuntMap map = duel ? null : HuntMaps.Get(region);
                if (map != null)   // như HuntScene: giờ riêng của map
                {
                    day.Paused = true;
                    DayNightView.FightHour(map.Hour);
                }
                garden.SetActive(false);
                var root = new GameObject("Arena").transform;
                root.position = At;
                float radius = duel ? 5.2f : 6f;
                ArenaScene s = map != null ? ArenaBuilder.BuildClearing(root, map, radius) : ArenaBuilder.BuildClearing(root, region, radius);
                if (s != null)
                {
                    RenderSettings.fogStartDistance = s.FogStart;
                    RenderSettings.fogEndDistance = s.FogEnd;
                    RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(s.FogTint.X, s.FogTint.Y, s.FogTint.Z), s.FogMix);
                }
                foreach (float x in duel ? new[] { -1.8f, 1.8f } : new[] { 0f })
                {
                    var cat = new GameObject("Pet").AddComponent<ActorModel>();
                    cat.Path = "Pets/Species/Cat_Teen";
                    cat.Height = duel ? 0.9f : 0.8f;
                    cat.transform.SetParent(root, false);
                    cat.transform.localPosition = new Vector3(x, 0f, 0f);
                    cat.transform.localRotation = Quaternion.Euler(0f, duel ? -90f * Mathf.Sign(x) : 180f, 0f);
                }
                float yaw = n.Length > 1 ? float.Parse(n[1], CultureInfo.InvariantCulture) : duel ? 90f : 0f, pitch = duel ? DuelPitch : 31f, dist = duel ? 12.6f : 19f;
                cam.fieldOfView = duel ? DuelFov : 48f;
                Vector3 focus = At + (duel ? new Vector3(0f, 0.4f, 0f) : new Vector3(0f, 0.3f, 0.9f));
                Vector3 fwd = Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
                cam.transform.position = focus - fwd * dist;
                cam.transform.rotation = Quaternion.LookRotation(fwd);
                Shader.SetGlobalVector("_PawAIPet", new Vector4(0f, -100f, 0f, 0f));
                Shader.SetGlobalVector("_PawAISee", new Vector4(0f, -100f, 0f, 0f));
                Shader.SetGlobalVector("_PawAIRipple", Vector4.zero);
                GardenProgram.Saturation = color.saturation.value;
                if (args.Contains("-cpu"))   // không có trình duyệt: tô bằng Raster (thêm -tex=<thư mục raster_tex.py> -size=rộngxcao)
                {
                    Raster.TexDir = args.First(x => x.StartsWith("-tex=")).Substring(5);
                    int[] wh = (args.FirstOrDefault(x => x.StartsWith("-size="))?.Substring(6) ?? "540x1170").Split('x').Select(int.Parse).ToArray();
                    var r = new Raster(wh[0], wh[1]);
                    r.Draw(cam);
                    using var f = System.IO.File.Create(System.IO.Path.Combine(args[1], a + ".ppm"));
                    f.Write(System.Text.Encoding.ASCII.GetBytes("P6\n" + wh[0] + " " + wh[1] + "\n255\n"));
                    f.Write(r.Finish(0.35f, color.saturation.value));
                }
                else GardenDump.Write(args[1], a, focus, 14f, 0.35f);
                root.gameObject.SetActive(false);
            }
            return 0;
        }

        private const float DuelPitch = 40f, DuelFov = 46f;
    }
}
