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
                    Color fog = RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(s.FogTint.X, s.FogTint.Y, s.FogTint.Z), s.FogMix);
                    if (s.Land != HuntLand.None)   // như HuntScene.ApplyFog
                    {
                        Shader.SetGlobalColor("_PawAISkyHorizon", fog);
                        Shader.SetGlobalColor("_PawAISkyTop", Color.Lerp(new Color(RenderSettings.ambientSkyColor.r * 0.62f, RenderSettings.ambientSkyColor.g * 0.78f, RenderSettings.ambientSkyColor.b * 0.98f), fog, 0.45f));
                    }
                }
                if (args.Contains("-count"))
                {
                    int draws = 0, tris = 0, verts = 0, cast = 0;
                    foreach (MeshRenderer m in root.GetComponentsInChildren<MeshRenderer>(false))
                    {
                        MeshFilter f = m.GetComponent<MeshFilter>();
                        if (f == null || f.sharedMesh == null) continue;
                        int t = f.sharedMesh.Subs.Sum(q => q.Count) / 3;
                        draws += f.sharedMesh.subMeshCount;
                        tris += t;
                        verts += f.sharedMesh.Verts.Count;
                        if (m.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) cast += t;
                    }
                    Console.WriteLine($"COUNT {a}: {draws} lượt vẽ, {tris} tam giác, {verts} đỉnh, {cast} tam giác đổ bóng");
                }
                PawAI.Core.Unity.GlowFx fx = null;
                if (duel) foreach (float x in new[] { -1.8f, 1.8f }) Actor(root, "Pets/Species/Cat_Teen", "Cat_Teen", new Vector3(x, 0f, 0f), -90f * Mathf.Sign(x), 0.9f, Color.white);
                else
                {
                    Actor(root, "Pets/Species/Cat_Teen", "Cat_Teen", new Vector3(0f, 0f, 0f), 60f, 0.8f, new Color(1f, 0.95f, 0.86f));
                    Color Body(int kind) => Color.Lerp(PawAI.Core.Unity.Prim.Hex(Bodies[kind][map.Kin]), Color.white, 0.2f);
                    Actor(root, "Battle/Monsters/Mon_Slime", "Mon_Slime", new Vector3(2.3f, 0f, 1.1f), -100f, 0.55f, Body(0));
                    Actor(root, "Battle/Monsters/Mon_Mushroom", "Mon_Mushroom", new Vector3(-1.9f, 0f, -2.2f), 40f, 0.85f, Body(2));
                    Actor(root, "Battle/Monsters/Mon_Bat", "Mon_Bat", new Vector3(-1.4f, 0.9f, 2.4f), 160f, 0.6f, Body(1));
                    Actor(root, "Battle/Monsters/Mon_Golem", "Mon_Golem", new Vector3(0.9f, 0f, 4.1f), 180f, 1.2f, Body(3));
                    if (args.Contains("-fight"))   // vệt báo đòn đỏ + nét vẽ của bé: xem có nổi trên nền không (đúng số của HuntFx)
                    {
                        fx = PawAI.Core.Unity.GlowFx.Create(root);
                        Vector3 c = At + new Vector3(0.9f, 0.02f, 1.9f);
                        void G(Vector3 at, float size, Color col, float power, PawAI.Core.Unity.GlowShape shape, float op, float stretch = 1f, float ang = 0f) =>
                            fx.Draw(new PawAI.Core.Unity.Glow { Pos = at, Size = size, Color = PawAI.Core.Unity.GlowFx.Hdr(col, power), Shape = shape, Facing = PawAI.Core.Unity.GlowFacing.Ground, Opacity = op, Stretch = stretch, Angle = ang });
                        var danger = new Color(2.2f, 0.22f, 0.12f);
                        G(c, 2.2f, danger, 0.35f, PawAI.Core.Unity.GlowShape.Dot, 0.35f);
                        G(c, 1.6f, danger, 0.55f, PawAI.Core.Unity.GlowShape.Dot, 0.4f);
                        G(c, 2.2f / 0.74f, new Color(2.8f, 0.6f, 0.3f), 0.6f, PawAI.Core.Unity.GlowShape.Ring, 0.25f);
                        Vector3[] v = { new Vector3(-2.6f, 0.05f, -0.2f), new Vector3(-1.7f, 0.05f, -1.3f), new Vector3(-0.8f, 0.05f, -0.2f) };
                        for (int i = 0; i < 2; i++)
                        {
                            Vector3 d = v[i + 1] - v[i];
                            G(At + (v[i] + v[i + 1]) * 0.5f, 0.3f, new Color(1f, 0.85f, 0.5f), 1.5f, PawAI.Core.Unity.GlowShape.Streak, 0.4f, d.magnitude / 0.3f, Mathf.Atan2(d.z, d.x) * Mathf.Rad2Deg);
                        }
                    }
                }
                float yaw = n.Length > 1 ? float.Parse(n[1], CultureInfo.InvariantCulture) : duel ? 90f : 0f, pitch = duel ? DuelPitch : 44f, dist = duel ? 12.6f : 19.5f * 1.217f;   // săn: đúng HuntScene (chúi 44°, máy 9:19,5 lùi thêm 21,7%)
                if (args.Contains("-cine")) { pitch = 24f + 0.28f * 20f; dist *= 0.58f; }   // cảnh thắng: máy hạ thấp, lại gần → thấy chân trời
                if (args.Contains("-pad")) dist = 19.5f;   // máy tính bảng 3:4: đứng gần hơn, thấy rộng hơn
                foreach (string v in args) if (v.StartsWith("-pan=")) root.position = At - Vector3.right * float.Parse(v.Substring(5), CultureInfo.InvariantCulture);   // máy trôi theo bé tới mép bãi
                cam.fieldOfView = duel ? DuelFov : 48f;
                Vector3 focus = At + (duel ? new Vector3(0f, 0.4f, 0f) : new Vector3(0f, 0.3f, 0.9f));
                Vector3 fwd = Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
                cam.transform.position = focus - fwd * dist;
                cam.transform.rotation = Quaternion.LookRotation(fwd);
                fx?.Tick();
                Shader.SetGlobalVector("_PawAIPet", new Vector4(0f, -100f, 0f, 0f));
                Shader.SetGlobalVector("_PawAISee", new Vector4(0f, -100f, 0f, 0f));
                Shader.SetGlobalVector("_PawAIRipple", Vector4.zero);
                GardenProgram.Saturation = color.saturation.value;
                if (args.Contains("-cpu"))   // không có trình duyệt: tô bằng Raster (thêm -tex=<thư mục raster_tex.py> -size=rộngxcao)
                {
                    Raster.TexDir = args.First(x => x.StartsWith("-tex=")).Substring(5);
                    int[] wh = (args.FirstOrDefault(x => x.StartsWith("-size="))?.Substring(6) ?? "540x1170").Split('x').Select(int.Parse).ToArray();
                    Raster.ShadowAt = At + new Vector3(0f, 0f, 6f);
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

        /// <summary>Màu quái theo loại (nhờn, dơi, nấm, đá) và Kin: chép từ MonsterView.BodyColor.</summary>
        private static readonly string[][] Bodies =
        {
            new[] { "#7DDB6B", "#C6EC62", "#6EC6FF", "#FF8C2E", "#C08CF2" }, new[] { "#7B5EA7", "#B98BF0", "#A9BEE6", "#B8432E", "#E3A6F5" },
            new[] { "#D9443B", "#D9443B", "#4FB3A9", "#E36A2E", "#7FE3F0" }, new[] { "#9AA0A6", "#8C9A86", "#8C9A86", "#5C4A45", "#8E7BC0" },
        };

        /// <summary>Bé / quái đứng trong bãi: model FBX của game + ảnh màu, không hoạt cảnh.</summary>
        internal static void Actor(Transform root, string path, string tex, Vector3 at, float yaw, float height, Color tint)
        {
            GameObject prefab = Resources.Load<GameObject>(path);
            if (prefab == null) return;
            var body = new GameObject("Actor").transform;
            body.SetParent(root, false);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.color = tint;
            mat.SetTexture("_BaseMap", Resources.Load<Texture2D>("ModelTextures/" + tex + "_Albedo"));
            float lo = 1e9f, hi = -1e9f;
            foreach (MeshFilter f in prefab.GetComponentsInChildren<MeshFilter>(true))
                foreach (Vector3 v in f.sharedMesh.Verts) { float y = v.y + f.transform.localPosition.y; lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); }
            float k = height / Mathf.Max(0.01f, hi - lo);
            foreach (MeshFilter f in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                var g = new GameObject("Part");
                g.transform.SetParent(body, false);
                g.transform.localPosition = f.transform.localPosition;
                g.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh;
                g.AddComponent<MeshRenderer>().sharedMaterials = f.sharedMesh.Subs.Select(_ => mat).ToArray();
            }
            body.localScale = Vector3.one * k;
            body.localPosition = at - Vector3.up * lo * k;
            body.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private const float DuelPitch = 40f, DuelFov = 46f;
    }
}
