using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Newtonsoft.Json;
using PawAI.Battle;
using PawAI.Garden.Scenery;

namespace TowerPreview
{
    /// <summary>Xuất cảnh Leo tháp ra <tên>.json + <tên>.bin (đỉnh 16 số thực, chỉ số tam giác) cho render.js.</summary>
    public static class Program
    {
        private static string _out;

        public static int Main(string[] args)
        {
            _out = args.Length > 0 ? args[0] : "tower-out";
            Directory.CreateDirectory(_out);
            Textures();
            var names = new List<string>();
            for (int i = 1; i < args.Length; i++) names.Add(args[i]);
            if (names.Count == 0)
                for (int t = 0; t < TowerArenaScenery.Themes; t++) names.Add("arena" + t);
            foreach (string n in names)
            {
                bool boss = n.StartsWith("boss");
                if (n.StartsWith("map"))   // map<số tầng đã qua>_<tầng đang xem>
                {
                    string[] q = n.Substring(3).Split('_');
                    Spire(n, int.Parse(q[0]), float.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture));
                }
                if (n.StartsWith("arena") || boss) Arena(n, int.Parse(n.Substring(boss ? 4 : 5)), boss);
            }
            Console.WriteLine("EXPORT_OK " + _out);
            return 0;
        }

        private static void Textures()
        {
            foreach (TexData t in new[] { TextureGen.SurfaceDetail(), TextureGen.WaterNoise(), TextureGen.LeafAtlas(), TextureGen.Cloud() })
            {
                string f = Path.Combine(_out, "tex_" + t.Name + ".bin");
                if (File.Exists(f)) continue;
                using (var w = new BinaryWriter(File.Create(f)))
                {
                    w.Write(t.Width);
                    w.Write(t.Height);
                    w.Write(t.Rgba);
                }
            }
        }

        // ------------------------------------------------------------------ ghi lưới

        private sealed class Writer : IDisposable
        {
            private readonly BinaryWriter _w;
            private readonly List<object> _meshes = new List<object>();
            private readonly string _name;
            public readonly Dictionary<string, object> Info = new Dictionary<string, object>();
            public int Verts, Tris;

            public Writer(string name)
            {
                _name = name;
                _w = new BinaryWriter(File.Create(Path.Combine(_out, name + ".bin")));
            }

            /// <summary>`mats` = đổi tên vật liệu theo loại (Solid → "Arena"...).</summary>
            public void Add(MeshData d, string name, bool cast, Dictionary<string, string> mats = null, Matrix4x4? model = null, Dictionary<string, object> props = null, bool overlay = false)
            {
                if (d == null || d.IsEmpty) return;
                if (!d.IsValid(out string why)) throw new Exception(name + ": " + why);
                long at = _w.BaseStream.Position;
                for (int i = 0; i < d.VertexCount; i++)
                {
                    Vector3 p = d.Pos[i], n = d.Nrm[i];
                    Vector4 c = d.Col[i], e = d.Extra[i];
                    Vector2 u = d.Uv[i];
                    foreach (float f in new[] { p.X, p.Y, p.Z, n.X, n.Y, n.Z, c.X, c.Y, c.Z, c.W, u.X, u.Y, e.X, e.Y, e.Z, e.W }) _w.Write(f);
                }
                var subs = new List<object>();
                for (int k = 0; k < d.Tris.Length; k++)
                {
                    if (d.Tris[k].Count == 0) continue;
                    string mat = ((SceneryMat)k).ToString();
                    if (mats != null && mats.TryGetValue(mat, out string to)) mat = to;
                    long ia = _w.BaseStream.Position;
                    foreach (int t in d.Tris[k]) _w.Write(t);
                    subs.Add(new { mat, at = ia, count = d.Tris[k].Count });
                    Tris += d.Tris[k].Count / 3;
                }
                Verts += d.VertexCount;
                Matrix4x4 m = model ?? Matrix4x4.Identity;
                _meshes.Add(new { name, at, verts = d.VertexCount, cast, subs, props, model = new[] { m.M11, m.M21, m.M31, m.M41, m.M12, m.M22, m.M32, m.M42, m.M13, m.M23, m.M33, m.M43, m.M14, m.M24, m.M34, m.M44 } });
            }

            public void Dispose()
            {
                _w.Dispose();
                Info["meshes"] = _meshes;
                File.WriteAllText(Path.Combine(_out, _name + ".json"), JsonConvert.SerializeObject(Info));
                Console.WriteLine(_name + ": " + Verts + " đỉnh, " + Tris + " tam giác, " + _meshes.Count + " lưới");
            }
        }

        private static float[] V(Vector4 v) => new[] { v.X, v.Y, v.Z, v.W };
        private static float[] V(Vector3 v) => new[] { v.X, v.Y, v.Z };

        /// <summary>Ánh sáng + biến shader của chủ đề (giống TowerArena.ApplyLook).</summary>
        private static object Look(TowerArenaLook l)
        {
            float rp = l.SunPitch * MathF.PI / 180f, ry = l.SunYaw * MathF.PI / 180f;
            var fwd = new Vector3(MathF.Cos(rp) * MathF.Sin(ry), -MathF.Sin(rp), MathF.Cos(rp) * MathF.Cos(ry));   // Quaternion.Euler(pitch, yaw, 0) * forward
            Vector4 low = TowerArenaLook.Linear(l.SkyLow), top = TowerArenaLook.Linear(l.SkyTop);
            return new
            {
                toSun = V(-fwd),
                sun = V(TowerArenaLook.Linear(l.Sun, l.SunPower)),
                shadow = l.Shadow,
                ambSky = V(TowerArenaLook.Linear(l.AmbSky)),
                ambSide = V(TowerArenaLook.Linear(l.AmbSide)),
                ambGround = V(TowerArenaLook.Linear(l.AmbGround)),
                fog = V(TowerArenaLook.Linear(l.Fog)),
                fogStart = l.FogStart,
                fogEnd = l.FogEnd,
                bloom = 0.6f,
                globals = new Dictionary<string, float[]>
                {
                    ["_PawAISkyTop"] = V(top),
                    ["_PawAISkyHorizon"] = V(low),
                    ["_PawAISkyColor"] = V(Vector4.Lerp(low, top, 0.55f)),
                    ["_PawAICloudTint"] = V(TowerArenaLook.Linear(l.Cloud)),
                    ["_PawAINight"] = new[] { l.Night },
                    ["_PawAIWind"] = new[] { 0.8f, 0f, 0.6f, l.Wind },
                    ["_PawAIWeather"] = new[] { 0f, 0f, 0f, l.Wind * 0.4f },
                    ["_PawAICloudShadow"] = new[] { 0f, 0f, 0.02f, 0f },
                    ["_ArenaGlowA"] = V(TowerArenaLook.Linear(l.GlowA, l.PowerA)),
                    ["_ArenaGlowB"] = V(TowerArenaLook.Linear(l.GlowB, l.PowerB)),
                    ["_ArenaMist"] = new[] { l.MistTop, l.MistDepth, l.MistMax, 0f },
                    ["_ArenaMistColor"] = V(TowerArenaLook.Linear(l.Mist)),
                },
                mats = new Dictionary<string, Dictionary<string, float[]>>
                {
                    ["Water"] = new Dictionary<string, float[]> { ["_ShallowColor"] = V(TowerArenaLook.Linear(l.WaterShallow)), ["_DeepColor"] = V(TowerArenaLook.Linear(l.WaterDeep)), ["_FoamColor"] = V(TowerArenaLook.Linear(l.WaterFoam)), ["_WaveStrength"] = new[] { l.WaterWave } },
                    ["Flow"] = new Dictionary<string, float[]> { ["_ColA"] = V(TowerArenaLook.Linear(l.FlowA, l.FlowPower)), ["_ColB"] = V(TowerArenaLook.Linear(l.FlowB)), ["_ColC"] = V(TowerArenaLook.Linear(l.FlowC)), ["_Scale"] = new[] { l.FlowScale }, ["_Speed"] = new[] { l.FlowSpeed } },
                    ["Door"] = new Dictionary<string, float[]> { ["_ColA"] = V(TowerArenaLook.Linear(l.GlowA, l.PowerA * 1.1f)), ["_ColB"] = V(TowerArenaLook.Linear(l.GlowA, 0.55f)), ["_ColC"] = V(TowerArenaLook.Linear(l.SkyTop, 0.8f)) },
                },
            };
        }

        // ------------------------------------------------------------------ bản đồ tháp 3D

        private static readonly string[] ElementTint = { "#FF7A4A", "#4FA8FF", "#6FD36A", "#FFD95C", "#A07BFF", "#D8DEE8" };

        private static SpireFloor FloorInfo(int floor, int cleared)
        {
            TowerFloor f = TowerBook.Get(floor);
            return new SpireFloor
            {
                State = floor <= cleared ? SpireState.Cleared : floor == cleared + 1 ? SpireState.Current : SpireState.Locked,
                Kind = f.Boss ? SpireKind.Boss : f.Elite ? SpireKind.Elite : f.Trial != TowerTrial.None ? SpireKind.Trial : SpireKind.Normal,
                Tint = f.Element == BattleElement.None ? null : ElementColor(f.Element),
            };
        }

        private static string ElementColor(BattleElement e)
        {
            switch (e.ToString())
            {
                case "Fire": return "#FF7A4A";
                case "Water": return "#4FA8FF";
                case "Light": return "#FFD95C";
                case "Shadow": return "#A07BFF";
                case "Steel": return "#BFD0E0";
                default: return "#7FD36A";
            }
        }

        private static object ActorAt(int floor, bool locked)
        {
            TowerFloor f = TowerBook.Get(floor);
            Vector3 p = TowerSpireMath.Spot(floor);
            float yaw = 90f - TowerSpireMath.Angle(floor) * 180f / MathF.PI;
            string path = f.Monster ? MonsterModelCatalog.Path(f.MonsterKind) : "Pets/Species/Cat_Adult_" + (f.Element.ToString() == "None" ? "Shadow" : f.Element.ToString());
            if (!File.Exists("Assets/PawAI/Resources/" + path + ".fbx")) path = "Pets/Species/Cat_Adult_Shadow";
            float h = f.Boss ? 1.95f : f.Monster ? Math.Clamp(MonsterModelCatalog.Height(f.MonsterKind, 0.5f) * 1.05f, 0.85f, 1.3f) : 1.2f;
            float[] tint = null, fur = null;   // quái thường nhân màu thân theo vùng, bé nhân màu lông (giống MonsterView / ModelDress)
            if (f.Monster && MonsterModelCatalog.Tinted(f.MonsterKind)) tint = V(Vector4.Lerp(TowerArenaLook.Linear(Body(f.MonsterKind, Math.Clamp(f.Theme.Arena, 0, 4))), Vector4.One, 0.2f));
            if (!f.Monster) fur = V(TowerArenaLook.Linear(new[] { "#E9A15E", "#8FA6B8", "#6E5A8C", "#D9D3C4", "#B9764C" }[floor % 5]));
            return new { path, height = h, pos = V(p), yaw, tintLinear = locked ? new[] { 0.05f, 0.05f, 0.09f, 1f } : tint, fur };
        }

        private static string Body(MonsterKind k, int region)
        {
            switch (k)
            {
                case MonsterKind.Slime: return new[] { "#7DDB6B", "#9CC24D", "#6EC6FF", "#FF8C2E", "#C08CF2" }[region];
                case MonsterKind.Bat: return new[] { "#7B5EA7", "#5B4636", "#8796B0", "#B8432E", "#E3A6F5" }[region];
                case MonsterKind.Mushroom: return new[] { "#D9443B", "#D9443B", "#4FB3A9", "#E36A2E", "#7FE3F0" }[region];
                default: return new[] { "#9AA0A6", "#8C9A86", "#8C9A86", "#5C4A45", "#8E7BC0" }[region];
            }
        }

        private static void Spire(string name, int cleared, float focus)
        {
            Func<int, SpireFloor> info = f => FloorInfo(f, cleared);
            int home = TowerSpireMath.BlockOf((int)MathF.Round(focus));
            using (var w = new Writer(name))
            {
                TowerCam cam = TowerSpireMath.Camera(focus, 1080f / 1920f, 0.46f, 0.49f);
                float a = TowerSpireMath.Angle(focus), dist = new Vector2(cam.Eye.X, cam.Eye.Z).Length();
                SpireLook l = SpireLook.At(focus, dist);
                w.Info["look"] = SpireLookJson(l, a, focus);
                w.Info["far"] = 260f;
                w.Info["flames"] = new object[0];
                w.Info["shadowCenter"] = V(new Vector3(0f, TowerSpireMath.Height(focus), 0f));
                Vector3 back = -TowerSpireMath.Dir(a), right = new Vector3(-MathF.Sin(a), 0f, MathF.Cos(a));
                var rig = new Matrix4x4(right.X, right.Y, right.Z, 0f, 0f, 1f, 0f, 0f, back.X, back.Y, back.Z, 0f, 0f, 0f, 0f, 1f);
                var eye = rig * Matrix4x4.CreateTranslation(cam.Eye);
                w.Add(TowerSpire.Backdrop(), "Backdrop", false, model: eye);
                w.Add(TowerSpire.Heaven(home), "Heaven", false, new Dictionary<string, string> { ["Glow"] = "Halo" }, eye);
                for (int b = Math.Max(0, home - 1); b <= Math.Min(9, home + 1); b++) Part(w, TowerSpire.Block(b, info), "Block" + b, b, cleared, rig);
                if (home == 0) Part(w, TowerSpire.Base(info), "Base", 0, 100, rig);
                if (home == 9) Part(w, TowerSpire.Roof(info), "Roof", 9, 100, rig);
                Motes(w, home, new Vector3(0f, TowerSpireMath.Height(focus) + 0.5f, 0f) + TowerSpireMath.Dir(a) * 2.5f, new Vector3(15f, 17f, 15f), 4f, 1f);
                Vector3 now0 = TowerSpireMath.Spot(Math.Min(100, cleared + 1));
                Mote(w, "Gold", TowerMotes.Gold, TowerMotes.Mesh(26, 9), now0 + new Vector3(0f, 1.1f, 0f), new Vector3(1.9f, 2.6f, 1.9f), 0f, 1f);
                var cams = new Dictionary<string, object>();
                foreach ((string n, float asp) in new[] { ("map", 1080f / 1920f), ("tall", 1080f / 2400f), ("tablet", 0.75f) })
                {
                    TowerCam c = TowerSpireMath.Camera(focus, asp, 0.46f, 0.49f);
                    cams[n] = new { eye = V(c.Eye), look = V(c.Eye + c.Forward * 10f), fov = c.Fov };
                }
                TowerCam z = TowerSpireMath.Camera(focus, 1080f / 1920f, 0.5f, 0.4f, 0.34f, 0.2f);
                cams["close"] = new { eye = V(z.Eye), look = V(z.Eye + z.Forward * 10f), fov = z.Fov };
                w.Info["cams"] = cams;
                var actors = new List<object>();
                int now = Math.Min(100, cleared + 1), at = (int)MathF.Round(focus), boss = (home + 1) * 10;
                if (at >= 1) actors.Add(ActorAt(at, at > now));
                if (now != at && Math.Abs(now - at) < 6) actors.Add(ActorAt(now, false));
                if (boss != at && boss != now && boss - at < 6) actors.Add(ActorAt(boss, boss > now));
                if (Math.Abs(cleared - at) < 6)
                {
                    float yaw = 90f - (TowerSpireMath.Angle(cleared) + 0.5f) * 180f / MathF.PI;
                    actors.Add(new { path = "Pets/Species/Cat_Adult_Fire", height = 1.2f, pos = V(TowerSpireMath.Spot(cleared)), yaw, fur = V(TowerArenaLook.Linear("#F0A45C")) });
                }
                w.Info["actors"] = actors;
            }
        }

        private static void Motes(Writer w, int theme, Vector3 center, Vector3 box, float near, float amount)
        {
            MeshData mesh = TowerMotes.Mesh(260, 3);
            int i = 0;
            foreach (MoteLayer l in TowerMotes.Of(theme)) Mote(w, "Motes" + i++, l, mesh, center, box, near, amount);
        }

        private static void Mote(Writer w, string name, MoteLayer l, MeshData mesh, Vector3 center, Vector3 box, float near, float amount)
        {
            var props = new Dictionary<string, object>();
            foreach (KeyValuePair<string, Vector4> kv in TowerMotes.Values(l, center, box, near, amount)) props[kv.Key] = V(kv.Value);
            w.Add(mesh, name, false, new Dictionary<string, string> { ["Glow"] = "Motes" }, props: props);
        }

        private static void Part(Writer w, TowerSpirePart p, string name, int block, int cleared, Matrix4x4 rig)
        {
            TowerArenaLook look = TowerArenaLook.Of(block);
            float lit = Math.Clamp(cleared + 1 - block * 10, 0, 100);
            var props = new Dictionary<string, object>
            {
                ["_OwnGlow"] = new[] { 1f }, ["_GlowA"] = V(TowerArenaLook.Linear(look.GlowA, look.PowerA)), ["_GlowB"] = V(TowerArenaLook.Linear(look.GlowB, Math.Max(1.2f, look.PowerB))),
                ["_LitFloor"] = new[] { lit }, ["_LockTint"] = V(TowerSpire.LockTint),
            };
            var arena = new Dictionary<string, string> { ["Solid"] = "Arena", ["Grass"] = "ArenaCloth" };
            w.Add(p.Stone, name, true, arena, props: props);
            w.Add(p.Far, name + "Far", false, arena, rig, new Dictionary<string, object>(props) { ["_LitFloor"] = new[] { 100f } });
            w.Add(p.Cloud, name + "Cloud", false, new Dictionary<string, string> { ["Sky"] = "Cloud" }, rig);
            w.Add(p.Halo, name + "Halo", false, new Dictionary<string, string> { ["Glow"] = "Halo" });
            TowerSpire.FallColors(block, out Vector4 hot, out Vector4 mid, out Vector4 dark);
            w.Add(p.Falls, name + "Falls", false, new Dictionary<string, string> { ["Glow"] = "Door" }, props: new Dictionary<string, object> { ["_Mode"] = new[] { 5f }, ["_Level"] = new[] { 1f }, ["_ColA"] = V(hot), ["_ColB"] = V(mid), ["_ColC"] = V(dark) });
            w.Add(p.Gate, name + "Gate", false, new Dictionary<string, string> { ["Glow"] = "Door" }, props: new Dictionary<string, object>
            {
                ["_Mode"] = new[] { 2f }, ["_Level"] = new[] { lit >= 10f ? 1f : 0.12f },
                ["_ColA"] = V(TowerArenaLook.Linear("#FF5A6E", 1.9f)), ["_ColB"] = V(TowerArenaLook.Linear("#B0203C", 0.8f)), ["_ColC"] = V(TowerArenaLook.Linear("#1A0A16", 1f)),
            });
            Console.WriteLine("   " + name + ": đá " + p.Stone.VertexCount + ", xa " + p.Far.VertexCount + ", quầng " + p.Halo.VertexCount);
        }

        private static object SpireLookJson(SpireLook l, float azimuth, float focus) => new
        {
            toSun = V(-l.SunDir(azimuth)), sun = V(l.Sun), shadow = l.Shadow, ambSky = V(l.AmbSky), ambSide = V(l.AmbSide), ambGround = V(l.AmbGround),
            fog = V(l.Fog), fogStart = l.FogStart, fogEnd = l.FogEnd, bloom = 0.6f,
            globals = new Dictionary<string, float[]>
            {
                ["_PawAISkyTop"] = V(l.SkyTop), ["_PawAISkyHorizon"] = V(l.SkyLow), ["_PawAISkyColor"] = V(Vector4.Lerp(l.SkyLow, l.SkyTop, 0.5f)), ["_PawAICloudTint"] = V(l.Cloud),
                ["_PawAINight"] = new[] { l.Night }, ["_PawAIWind"] = new[] { 0.8f, 0f, 0.6f, l.Wind }, ["_PawAIWeather"] = new[] { 0f, 0f, 0f, l.Wind * 0.4f }, ["_PawAICloudShadow"] = new[] { 0f, 0f, 0.02f, 0f },
                ["_ArenaGlowA"] = new[] { 0f, 0f, 0f, 1f }, ["_ArenaGlowB"] = new[] { 0f, 0f, 0f, 1f },
                ["_ArenaMist"] = new[] { TowerSpireMath.Height(focus) - TowerSpire.MistDrop, TowerSpire.MistDepth, 0.9f, 0f }, ["_ArenaMistColor"] = V(l.Mist),
            },
            mats = new Dictionary<string, Dictionary<string, float[]>>(),
        };

        // ------------------------------------------------------------------ sân đấu

        private static void Arena(string name, int theme, bool boss)
        {
            const float gap = 4.6f, turn = 38f * MathF.PI / 180f, pitch = 40f * MathF.PI / 180f;
            int floor = theme * 10 + (boss ? 10 : 4);
            TowerFloor tf = TowerBook.Get(floor);
            var spec = new TowerArenaSpec { Theme = theme, Floor = floor, Boss = boss, GateAngle = turn };
            Hazards(spec, tf.Theme.Hazard);
            TowerArenaScene s = TowerArenaScenery.Build(spec);
            var part = new List<string>();
            foreach (MeshData d in s.All()) if (!d.IsEmpty) part.Add(d.Name.Replace("Tower", "") + " " + d.VertexCount);
            Console.WriteLine("   " + string.Join(", ", part));
            using (var w = new Writer(name))
            {
                TowerArenaLook look = TowerArenaLook.Of(theme);
                w.Info["look"] = Look(look);
                w.Info["theme"] = theme;
                w.Info["flames"] = s.Flames.ConvertAll(V);
                w.Info["sparks"] = s.Sparks.ConvertAll(V);
                var solid = new Dictionary<string, string> { ["Solid"] = "Arena" };
                Vector3 fwd = new Vector3(MathF.Cos(turn), 0f, MathF.Sin(turn));
                var sky = new Matrix4x4(fwd.Z, 0f, -fwd.X, 0f, 0f, 1f, 0f, 0f, fwd.X, 0f, fwd.Z, 0f, 0f, 4f, 0f, 1f);   // +Z = hướng cổng; trong game gốc trời đi theo camera
                w.Info["far"] = 170f;
                w.Add(TowerArenaScenery.Sky(theme), "Sky", false, new Dictionary<string, string> { ["Sky"] = "Cloud" }, sky);
                w.Add(TowerArenaScenery.Heaven(theme), "Heaven", false, new Dictionary<string, string> { ["Glow"] = "Halo" }, sky, new Dictionary<string, object> { ["_Fogless"] = new[] { 1f } });
                w.Add(s.Ground, "Ground", false, solid);
                w.Add(s.Low, "Low", true, solid);
                w.Add(s.Plants, "Plants", false, solid);
                for (int k = 0; k < s.Sectors.Length; k++)
                {
                    float a = (k + 0.5f) / s.Sectors.Length * 2f * MathF.PI;
                    bool front = Vector3.Dot(new Vector3(MathF.Cos(a), 0f, MathF.Sin(a)), -fwd) > 0.35f;   // cung phía camera: chỉ đổ bóng
                    w.Add(s.Sectors[k], (front ? "Hidden" : "Sector") + k, true, solid);
                }
                w.Add(s.Far, "Far", false, solid);
                w.Add(s.Gate, "Gate", true, solid);
                w.Add(s.Runes, "Runes", false, new Dictionary<string, string> { ["Glow"] = "Runes" });
                w.Add(s.Cards, "Cards", false, new Dictionary<string, string> { ["Glow"] = "Halo" });
                TowerSpire.FallColors(theme, out Vector4 hot, out Vector4 mid, out Vector4 dark);
                w.Add(s.Falls, "Falls", false, new Dictionary<string, string> { ["Glow"] = "Door" }, props: new Dictionary<string, object> { ["_Mode"] = new[] { 5f }, ["_Level"] = new[] { 1f }, ["_ColA"] = V(hot), ["_ColB"] = V(mid), ["_ColC"] = V(dark) });
                Motes(w, theme, new Vector3(0f, 2.2f, 0f) + new Vector3(MathF.Cos(turn), 0f, MathF.Sin(turn)) * 2f, new Vector3(17f, 7f, 17f), 5f, 1f);
                w.Add(s.Flow, "Flow", false, new Dictionary<string, string> { ["Glow"] = "Flow" }, props: new Dictionary<string, object> { ["_Mode"] = new[] { s.FlowKind == TowerFlowKind.Clouds ? 1f : 0f } });
                w.Add(s.Water, "Water", false);
                w.Add(s.GateDoor, "Door", false, new Dictionary<string, string> { ["Glow"] = "Door" }, props: new Dictionary<string, object> { ["_Mode"] = new[] { 2f }, ["_Level"] = new[] { 0.15f } });
                if (!s.Spin.IsEmpty) w.Add(s.Spin, "Spin", true, solid, Matrix4x4.CreateRotationZ(0.35f) * Matrix4x4.CreateRotationY(s.SpinYaw * MathF.PI / 180f) * Matrix4x4.CreateTranslation(s.SpinPos));
                float dist = Math.Clamp(8.5f + gap * 1.15f, 9f, 16f);
                Vector3 focus = new Vector3(0f, 0.4f, 0f);
                object Cam(float p, float d, Vector3 at, float fov, float yaw = 0f)
                {
                    float c = MathF.Cos(yaw), q = MathF.Sin(yaw);
                    var f = new Vector3(fwd.X * c - fwd.Z * q, 0f, fwd.X * q + fwd.Z * c);
                    return new { eye = V(at - f * (MathF.Cos(p) * d) + Vector3.UnitY * (MathF.Sin(p) * d)), look = V(at), fov };
                }
                w.Info["cams"] = new Dictionary<string, object>
                {
                    ["fight"] = Cam(pitch, dist, focus, 46f),
                    ["enter"] = Cam(0.2f, 15.5f, new Vector3(0f, 2.4f, 0f), 52f),
                    ["side"] = Cam(pitch, dist, focus, 46f, 1.9f),
                    ["top"] = Cam(1.2f, 22f, focus, 46f),
                };
                string monster = null;
                if (tf.Monster) monster = MonsterModelCatalog.Path(tf.MonsterKind);
                w.Info["actors"] = new object[]
                {
                    new { path = "Pets/Species/Cat_Adult_Fire", height = 1.02f, pos = new[] { -gap / 2f, 0f, 0f }, yaw = 90f, tint = (string)null },
                    new { path = monster ?? "Pets/Species/Cat_Adult_Shadow", height = monster != null ? MathF.Min(1.9f, MonsterModelCatalog.Height(tf.MonsterKind, boss ? 0.8f : 0.5f)) : 1.02f, pos = new[] { gap / 2f, 0f, 0f }, yaw = -90f, tint = (string)null },
                };
            }
        }

        /// <summary>Đồ cố định của luật bãi đúng chỗ như DuelSimulation dựng.</summary>
        private static void Hazards(TowerArenaSpec spec, DuelHazard h)
        {
            if (h == DuelHazard.Crystals)
                foreach ((float x, float y) in new[] { (0f, 2.2f), (0f, -2.2f), (3.2f, 0f), (-3.2f, 0f) }) spec.Pillars.Add(new Vector3(x, y, 0.45f));
            if (h == DuelHazard.Swamp) spec.Pools.AddRange(new[] { new Vector3(-1.3f, 1.3f, 1.2f), new Vector3(1.3f, -1.3f, 1.2f), new Vector3(0f, 0f, 0.8f) });
            if (h == DuelHazard.Darkness) spec.Lamps.AddRange(new[] { new Vector3(-1.45f, 1.45f, 1.35f), new Vector3(1.45f, -1.45f, 1.35f) });
        }
    }
}
