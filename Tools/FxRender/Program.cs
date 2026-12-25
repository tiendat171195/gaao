using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using PawAI.Battle;
using PawAI.Battle.View;
using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;
using Random = UnityEngine.Random;

namespace FxRender
{
    /// <summary>
    /// Dựng ảnh xem trước: chạy đúng GlowFx + MoveFx theo dòng thời gian dựng tay (Cast → chờ Delay thật của chiêu → Resolve),
    /// số liệu vùng đòn lấy thẳng từ HuntSkills (bán kính, số nhát, Delay, Gap). Mỗi frame ghi 1 PNG vào thư mục ra.
    /// </summary>
    public static class Program
    {
        private const float Dt = 1f / 60f;
        private static string _out;
        private static GlowFx _g;
        private static MethodInfo _late;
        private static Mesh _mesh;
        private static Atlas _atlas;
        private static Transform _cam;
        private static readonly Vector3 CatFeet = Vector3.zero, CatCenter = new Vector3(0f, 0.36f, 0f), CatMouth = new Vector3(0f, 0.5f, 0.42f);
        private static readonly Vector3 Aim = Vector3.forward;

        public static int Main(string[] args)
        {
            _out = args.Length > 0 ? args[0] : "fx-out";
            Directory.CreateDirectory(_out);
            var root = new GameObject("root");
            var camGo = new GameObject("cam");
            Camera.main = camGo.AddComponent<Camera>();
            _cam = camGo.transform;
            _g = GlowFx.Create(root.transform, 4000);
            _late = typeof(GlowFx).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            _mesh = _g.gameObject.GetComponent<MeshFilter>().sharedMesh;
            var mat = (Material)typeof(GlowFx).GetField("_material", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            _atlas = new Atlas((Texture2D)mat.Textures["_MainTex"]);

            string only = args.Length > 1 ? args[1] : "all";
            File.Delete(Path.Combine(_out, "labels.txt"));
            if (only == "yard") return Yard.Run(args, _g, _mesh, _atlas, _cam, Step);
            if (only == "all" || only == "claw") ClawSheet();
            if (only == "all" || only == "claw" || only == "dash") DashSheet();
            if (only == "all" || only == "guard") GuardSheet();
            if (only == "all" || only == "skills") SkillSheets();
            Console.WriteLine("RENDER_OK " + _out);
            return 0;
        }

        // ------------------------------------------------------------------ khung cảnh

        private static void LookFrom(Vector3 focus, float dist)
        {
            Vector3 eye = focus + new Vector3(0f, 14f, -8.8f) * dist;   // đúng góc camera màn Săn (HuntScene), chỉ kéo gần lại
            _cam.position = eye;
            _cam.rotation = Quaternion.LookRotation(focus - eye, Vector3.up);
        }

        private static Renderer NewFrame(int w, int h, Vector3[] monsters, bool cat = true)
        {
            var r = new Renderer(w, h);
            if (cat)
            {
                var fur = new Color(0.82f, 0.74f, 0.6f);
                r.Blobs.Add(new Renderer.Blob { C = new Vector3(0f, 0.3f, -0.05f), Rad = new Vector3(0.24f, 0.21f, 0.36f), Col = fur });
                r.Blobs.Add(new Renderer.Blob { C = new Vector3(0f, 0.55f, 0.3f), Rad = new Vector3(0.19f, 0.18f, 0.18f), Col = fur });
            }
            foreach (Vector3 m in monsters)
                r.Blobs.Add(new Renderer.Blob { C = m + new Vector3(0f, 0.42f, 0f), Rad = new Vector3(0.45f, 0.42f, 0.45f), Col = new Color(0.36f, 0.27f, 0.45f) });
            r.SetCamera(_cam, 50f);
            return r;
        }

        private static void Step()
        {
            Time.deltaTime = Dt;
            _late.Invoke(_g, null);
        }

        private static void Shoot(string name, int w, int h, Vector3[] monsters, bool cat = true)
        {
            Renderer r = NewFrame(w, h, monsters, cat);
            r.DrawBackdrop();
            r.DrawMesh(_mesh, _atlas);
            var px = r.Finish();
            FxPreview.Png.Write(Path.Combine(_out, name + ".png"), w, h, (x, y) => px[y * w + x]);
        }

        private static void Reset(int seed)
        {
            _g.Clear();
            Random.InitState(seed);
            Step();
        }

        // ------------------------------------------------------------------ 1. vết cào (đánh thường)

        private static void ClawSheet()
        {
            var pals = new (string n, BattleElement e)[] { ("fur", BattleElement.None), ("fire", BattleElement.Fire), ("water", BattleElement.Water), ("light", BattleElement.Light), ("steel", BattleElement.Steel), ("shadow", BattleElement.Shadow) };
            float[] times = { 0.04f, 0.1f, 0.18f, 0.3f, 0.48f };
            var monster = new Vector3(0f, 0f, 0f);
            Vector3 at = monster + new Vector3(0f, 0.5f, 0f);
            foreach (var (n, e) in pals)
            {
                var fx = new MoveFx(_g, (int)Species.Cat, e) { FloorY = 0f };
                Reset(11);
                LookFrom(monster + new Vector3(0f, 0.4f, 0f), 0.13f);
                fx.ElementClaw(at, true, false);
                float t = 0f;
                int k = 0;
                while (k < times.Length)
                {
                    fx.Tick(Dt);
                    Step();
                    t += Dt;
                    if (t + 1e-4f >= times[k]) Shoot($"claw_{n}_{k++}", 400, 360, new[] { monster }, false);
                }
            }
        }

        // ------------------------------------------------------------------ 1b. áp sát theo hệ (đánh thường cận chiến)

        private static void DashSheet()
        {
            var rows = new (string n, BattleElement e, int dash)[] { ("fur", BattleElement.None, 0), ("fire", BattleElement.Fire, 1), ("water", BattleElement.Water, 2), ("light", BattleElement.Light, 3), ("steel", BattleElement.Steel, 4), ("shadow", BattleElement.Shadow, 5) };
            float[] times = { 0.1f, 0.24f, 0.34f, 0.5f };
            var monster = new Vector3(0f, 0f, 1.6f);
            Vector3 from = new Vector3(0f, 0f, -1.4f), to = new Vector3(0f, 0f, 0.9f);
            foreach (var (n, e, dash) in rows)
            {
                var fx = new MoveFx(_g, (int)Species.Cat, e) { FloorY = 0f };
                Reset(31);
                LookFrom(new Vector3(0f, 0.3f, 0.2f), 0.22f);
                float travel = dash == 5 ? 0f : 0.3f;
                fx.DashStart(dash, from, dash == 5 ? to : from, Vector3.forward);
                float t = 0f;
                int k = 0;
                bool hit = false;
                while (k < times.Length)
                {
                    float q = travel > 0f ? Mathf.Clamp01(t / travel) : 1f;
                    Vector3 feet = Vector3.Lerp(from, to, q);
                    fx.Tick(Dt);
                    if (q < 1f) fx.DashTrail(dash, feet + new Vector3(0f, 0.36f, 0f), feet, Vector3.forward, Dt);
                    else if (!hit) { fx.ElementClaw(monster + new Vector3(0f, 0.5f, 0f), true, false); hit = true; }
                    Step();
                    t += Dt;
                    if (t + 1e-4f >= times[k]) Shoot($"dash_{n}_{k++}", 360, 300, new[] { monster }, false);
                }
            }
        }

        // ------------------------------------------------------------------ 2. khiên theo loài × hệ

        private static void GuardSheet()
        {
            var species = new[] { Species.Cat, Species.Tiger, Species.Sparrow, Species.Snake, Species.Dragon };
            foreach (Species sp in species)
                for (int e = 1; e <= 5; e++)
                {
                    var fx = new MoveFx(_g, (int)sp, (BattleElement)e) { FloorY = 0f };
                    Reset(23 + e);
                    LookFrom(CatCenter, 0.2f);
                    fx.GuardBurst(CatCenter);
                    for (int i = 0; i < 40; i++)
                    {
                        fx.Tick(Dt);
                        fx.DrawGuard(CatCenter, CatFeet, 1f, 1.6f, Dt);
                        if (i == 30) fx.GuardImpact(CatCenter + new Vector3(0f, 0f, 0.4f));
                        Step();
                    }
                    Shoot($"guard_{sp}_{(BattleElement)e}".ToLowerInvariant(), 300, 300, Array.Empty<Vector3>());
                }
        }

        // ------------------------------------------------------------------ 3. chiêu mèo theo hệ

        private struct Hit { public MoveZone Zone; public float Delay; }

        private static void SkillSheets()
        {
            Vector3[] one = { new Vector3(0f, 0f, 2.6f) };
            Vector3[] many = { new Vector3(-1.4f, 0f, 2.4f), new Vector3(0.2f, 0f, 3.1f), new Vector3(1.5f, 0f, 2.2f), new Vector3(-0.3f, 0f, 1.7f) };
            for (int e = 1; e <= 5; e++)
            {
                var el = (BattleElement)e;
                RunMove(el, 1, "small", one);
                RunMove(el, 3, "big", many);
                RunMove(el, 4, "ult", many);
            }
        }

        private static void RunMove(BattleElement el, int stage, string tag, Vector3[] monsters)
        {
            var kit = new BattleKit(el, stage, (int)Species.Cat, 0);
            HuntSkillDef def = tag == "ult" ? HuntSkills.Ultimate(kit) : HuntSkills.Special(kit);
            MoveStyle st = def.Style;
            var fx = new MoveFx(_g, (int)Species.Cat, el) { FloorY = 0f };
            Reset(100 + (int)st);
            Vector3 focus = new Vector3(0f, 0f, 1.3f);
            LookFrom(focus, tag == "small" ? 0.36f : 0.5f);
            bool big = kit.UltimateLevel >= 2;
            fx.Cast(st, CatCenter, CatFeet, Aim, big);

            var hits = new List<Hit>();
            MoveZone Base() => new MoveZone { Caster = CatCenter, CasterFeet = CatFeet, Mouth = CatMouth, Big = big, Count = Math.Max(1, def.Count), Dir = Aim };
            switch (def.Form)
            {
                case HuntSkillForm.Line:
                { MoveZone z = Base(); z.Ground = CatFeet; z.Length = def.Length; z.Width = def.Width; hits.Add(new Hit { Zone = z, Delay = def.Delay }); break; }
                case HuntSkillForm.Cone:
                    for (int i = 0; i < Math.Max(1, def.Count); i++)
                    { MoveZone z = Base(); z.Ground = CatFeet; z.Radius = def.Radius; z.HalfAngle = def.HalfAngle * Mathf.Deg2Rad; z.Index = i; hits.Add(new Hit { Zone = z, Delay = def.Delay + i * def.Gap }); }
                    break;
                case HuntSkillForm.AtTargets:
                {
                    int n = Math.Min(def.Count, Math.Max(monsters.Length, Math.Min(def.Count, 4)));
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 p = i < monsters.Length ? monsters[i] : new Vector3(Mathf.Cos(i * 2.1f) * 2.2f, 0f, Mathf.Sin(i * 2.1f) * 2.2f + 0.6f);
                        MoveZone z = Base(); z.Ground = p; z.Radius = def.Radius; z.Index = i; hits.Add(new Hit { Zone = z, Delay = def.Delay + i * def.Gap });
                    }
                    break;
                }
                case HuntSkillForm.AroundSelf:
                { MoveZone z = Base(); z.Ground = CatFeet; z.Radius = def.Radius; hits.Add(new Hit { Zone = z, Delay = def.Delay }); break; }
                case HuntSkillForm.Vortex:
                { MoveZone z = Base(); z.Ground = new Vector3(0f, 0f, 2.5f); z.Radius = def.Radius; z.Length = def.Length; hits.Add(new Hit { Zone = z, Delay = def.PullSeconds }); break; }
            }

            // đạn / lao: bay từ miệng tới quái gần nhất
            var shots = new List<(Vector3 from, Vector3 vel, float hitT)>();
            if (def.Form == HuntSkillForm.Projectile)
                for (int i = 0; i < Math.Max(1, def.Count); i++)
                {
                    float off = def.Count > 1 ? (i - (def.Count - 1) * 0.5f) * def.Spread * Mathf.Deg2Rad : 0f;
                    Vector3 d = new Vector3(Mathf.Sin(off), 0f, Mathf.Cos(off));
                    float dist = (monsters[0] - CatFeet).magnitude - 0.35f;
                    shots.Add((CatMouth, d * def.Speed, dist / def.Speed));
                }
            float dashHit = def.Form == HuntSkillForm.Dash ? 0.22f : -1f;

            float end = 0f;
            foreach (Hit h in hits) end = Math.Max(end, h.Delay);
            foreach (var s in shots) end = Math.Max(end, s.hitT);
            end = Math.Max(end, dashHit);
            float total = end + 0.75f;
            // 5 khung: lúc tung, giữa lúc chờ, ngay trước khi nổ, nổ, dư âm
            float first = hits.Count > 0 ? hits[0].Delay : end;
            float[] frames = { 0.06f, first * 0.5f + 0.02f, Math.Max(0.1f, first - 0.03f), end + 0.08f, end + 0.38f };
            Array.Sort(frames);
            var resolved = new bool[hits.Count];
            var burst = new bool[shots.Count];
            bool dashed = false;
            float t = 0f;
            int k = 0;
            while (t < total && k < frames.Length)
            {
                fx.Tick(Dt);
                for (int i = 0; i < hits.Count; i++)
                {
                    if (resolved[i]) continue;
                    if (t >= hits[i].Delay) { fx.Resolve(st, hits[i].Zone); resolved[i] = true; continue; }
                    float q = hits[i].Delay > 0f ? Mathf.Clamp01(t / hits[i].Delay) : 1f;
                    fx.Pending(st, hits[i].Zone, q, Dt);
                }
                for (int i = 0; i < shots.Count; i++)
                {
                    if (burst[i]) continue;
                    if (t >= shots[i].hitT)
                    {
                        Vector3 at = shots[i].from + shots[i].vel * shots[i].hitT;
                        if (def.Look == HuntLook.Spikes) fx.ShotBurst(st, at, 0.5f); else fx.ShotBurst(st, at, def.Radius);
                        burst[i] = true;
                        continue;
                    }
                    fx.Shot(st, shots[i].from + shots[i].vel * t, shots[i].vel, Dt);
                }
                if (dashHit >= 0f && !dashed && t >= dashHit)
                {
                    fx.Hit(st, monsters[0] + new Vector3(0f, 0.5f, 0f), false);
                    dashed = true;
                }
                Step();
                t += Dt;
                while (k < frames.Length && t + 1e-4f >= frames[k]) Shoot($"skill_{el}_{tag}_{k++}".ToLowerInvariant(), 360, 300, monsters);
            }
            Console.WriteLine($"{el} {tag}: {st} form={def.Form} look={def.Look} delay={def.Delay} hits={hits.Count} shots={shots.Count}");
            File.AppendAllText(Path.Combine(_out, "labels.txt"), $"skill_{el}_{tag}".ToLowerInvariant() + "\t" + def.Name + "\t" + string.Join(",", Array.ConvertAll(frames, f => f.ToString("0.00"))) + "\n");
        }
    }
}
