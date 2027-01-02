using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PawAI.Battle.View;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using PawAI.Pet;
using PawAI.Walk.View;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace GardenShot
{
/// <summary>
/// Chụp cảnh ĐI DẠO (23/12): đúng WalkWorld + WalkSkyView + WalkCamera của game. Tên cảnh: w&lt;đoạn đường&gt;_&lt;mét&gt;[l|r]@&lt;giờ&gt;, vd w0_12@9,
/// w1_30l@17 (l / r = người chơi kéo nhìn sang trái / phải 75 độ); n&lt;số&gt;@&lt;giờ&gt; = chốn nhỏ (bé đứng đúng chỗ, camera chốn nhỏ);
/// t&lt;số&gt;_&lt;mét&gt; = trên lối cỏ rạp vào chốn nhỏ; e&lt;số&gt; = từ đường mòn nhìn vào lối rẽ. Gọi: tham số -walk.
/// d&lt;đoạn đường&gt;_&lt;mét&gt; = bé đi tới đúng mét đó (chim giữa đường thấy bé tới, bướm bay theo hoa phía trước), "-poke=x,y" = vài giây cuối chạm liên tục vào chỗ x,y (phần màn hình, y từ dưới lên); nhiều chỗ thì ngăn bằng dấu ;
/// "-flock=6" = có sẵn đàn chim nhỏ đậu cách đó 6 m (bé tới gần hơn 3 m thì chúng bay lên).
/// "-rain" = đang mưa rào, "-drizzle" = mưa phùn; "-turn=30" / "-tilt=-0.5" = người chơi kéo nhìn sang phải 30 độ / ngước lên.
/// Thêm "-act" để vài giây cuối có người chạm vào giữa cảnh (đẩy xích đu, gõ chuông, thắp đèn...), "-visits=3" = đã ghé 3 lần, "-sec=8" = chờ bao lâu mới chụp.
/// </summary>
internal static class WalkPreview
{
    /// <summary>"-grass": đi hết tuyến với tốc độ thật (2 m/giây, 60 hình/giây), đếm lúc nào khúc cỏ cần thấy mà chưa dựng kịp + số lưới giữ cùng lúc.</summary>
    private static int Grass(WalkScene scene, Transform root)
    {
        var view = new WalkGrassView(root, scene.Grass, 20f, 40f);
        int frames = 0, late = 0, most = 0;
        double worst = 0;
        bool first = true;
        foreach (WalkEdge e in scene.Map.Edges)
            for (float s = 0f; s < e.Length; s += 2f / 60f)
            {
                NVec2 p = e.Point(s);
                var eye = new Vector3(p.X, 1.8f, p.Y);
                if (first || frames > 0 && s == 0f) view.Fill(eye);   // đầu mỗi đoạn: coi như vừa vào cảnh
                first = false;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                view.Step(eye, 1f / 60f);
                worst = Math.Max(worst, sw.Elapsed.TotalMilliseconds);
                frames++;
                late += view.Missing(eye);
                most = Math.Max(most, view.Built);
                if (frames % 4 == 0) System.Threading.Thread.Sleep(1);
            }
        Console.WriteLine("cỏ: " + frames + " khung hình, " + late + " lần thiếu khúc cần thấy, giữ nhiều nhất " + most + " lưới, bước lâu nhất " + worst.ToString("0.0") + " ms");
        view.Free();
        Console.WriteLine("cỏ: sau khi rời cảnh còn " + view.Built + " lưới");
        return late > 0 ? 1 : 0;
    }

    /// <summary>
    /// -camera: cho máy quay chạy hết vòng đường ở từng góc sẵn (đúng WalkRunner + WalkCamera), đo: bé lệch giữa màn bao nhiêu độ, máy vọt nhanh nhất
    /// so với bé, rung nhanh (gia tốc), chui vào thân cây / đá, sát đất, đứng quá gần bé.
    /// </summary>
    private static int Cameras(WalkScene scene)
    {
        WalkMap map = scene.Map;
        const float dt = 1f / 30f;
        int bad = 0;
        foreach (WalkView view in Enum.GetValues(typeof(WalkView)))
        {
            float off = 0f, fast = 0f, jerk = 0f, low = 99f, near = 99f, total = 0f, mean = 0f;
            int inside = 0, frames = 0, hidden = 0;
            string where = "";
            var stuck = new Dictionary<string, int>();
            for (int seed = 1; seed <= 3; seed++)
            {
                var rng = new System.Random(seed);
                var r = new WalkRunner(map, new WalkRunnerConfig { Seed = seed, Speed = 1.2f }) { Blocked = p => scene.Blocked(p) };
                r.NookVisits = _ => 0;
                r.Pace = a => WalkPace.Decide(a, PaceMood.Fine, k => k == PawAI.Pet.TraitKind.Playful ? 0.9f : 0.4f, null, -1, null, rng);
                var rig = new WalkCamera((x, z) => map.Height(x, z), q => scene.Blocked(new NVec2(q.x, q.y), 0.12f));
                rig.Orbit.Pick(view);
                Vector3 pet = Foot(r.Pos), was = Vector3.zero, rel0 = Vector3.zero, v0 = Vector3.zero;
                rig.Snap(pet, new Vector2(r.Facing.X, r.Facing.Y));
                Vector3 Foot(NVec2 p) => new Vector3(p.X, map.FootY(p.X, p.Y), p.Y);
                for (int i = 0; i < 30000 && !r.Done; i++)
                {
                    r.Tick(dt);
                    r.Events.Clear();
                    pet = Vector3.Lerp(pet, Foot(r.Pos), 1f - Mathf.Exp(-dt * 18f));
                    WalkPhase ph = r.Phase;
                    WalkShot shot = ph == WalkPhase.AtFork ? WalkShot.Fork : ph == WalkPhase.Resting ? WalkShot.Rest : ph == WalkPhase.AtNook ? WalkShot.Nook
                        : ph == WalkPhase.TrailIn || ph == WalkPhase.TrailOut ? WalkShot.Trail
                        : ph == WalkPhase.Sniff || (ph == WalkPhase.Linger && r.CurrentSpot != null) ? WalkShot.Spot : WalkShot.Follow;
                    if (ph == WalkPhase.AtNook && r.Nook != null) rig.Nook = WalkNookProps.Frame(r.Nook.Act);
                    rig.PetSpeed = r.Speed;
                    rig.Scenic = WalkScenic.Yaw(map, r.Edge, r.S, r.Pos, r.Facing);
                    rig.Tick(pet, new Vector2(r.Facing.X, r.Facing.Y), shot, Foot(r.LookAt), dt);
                    if (i < 5) { was = rig.Position; rel0 = rig.Position - pet; continue; }
                    Vector3 rel = rig.Position - pet, v = (rel - rel0) / dt;
                    rel0 = rel;
                    fast = Mathf.Max(fast, v.magnitude);
                    float acc = (v - v0).magnitude / dt;
                    if (acc > jerk) { jerk = acc; where = "đoạn " + r.Edge + " mét " + r.S.ToString("0") + " " + ph; }
                    v0 = v;
                    frames++;
                    low = Mathf.Min(low, rig.Position.y - map.Height(rig.Position.x, rig.Position.z));
                    near = Mathf.Min(near, rel.magnitude);
                    mean += rel.magnitude;
                    if (scene.Blocked(new NVec2(rig.Position.x, rig.Position.z), 0f)) { inside++; string key = ph + " đoạn " + r.Edge + " mét " + (int)(r.S / 4f) * 4; stuck[key] = stuck.TryGetValue(key, out int c0) ? c0 + 1 : 1; }
                    for (float t = 0.25f; t < 0.95f; t += 0.1f)   // thân cây, đá chắn giữa máy và bé
                    {
                        Vector3 q = Vector3.Lerp(pet, rig.Position, t);
                        if (!scene.Blocked(new NVec2(q.x, q.z), 0f)) continue;
                        hidden++;
                        break;
                    }
                    if (shot == WalkShot.Follow)
                    {
                        Vector3 look = (rig.LookPoint - rig.Position).normalized, to = (pet + Vector3.up * 0.4f - rig.Position).normalized;
                        float yaw = Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg));
                        total += yaw;
                        off = Mathf.Max(off, yaw);
                    }
                }
            }
            Console.WriteLine($"{view,-7} lệch ngang TB {total / frames:0.0}° (nhiều nhất {off:0}°) · vọt {fast:0.0} m/s · gia tốc {jerk:0} m/s² ({where}) · cách bé TB {mean / frames:0.00}, gần nhất {near:0.00} m · cách đất {low:0.00} m · trong cây {100f * inside / frames:0.00}% · bị che {100f * hidden / frames:0.0}%");
            if (stuck.Count > 0) Console.WriteLine("        trong cây lâu nhất: " + string.Join(", ", stuck.OrderByDescending(x => x.Value).Take(4).Select(x => x.Key + " " + (x.Value * dt).ToString("0.0") + "s")));
            if (inside > frames / 200 || low < 0.1f) bad++;
        }
        return bad;
    }

    /// <summary>-seek: bé đi bình thường qua từng chỗ nấp (góc mặc định), đo mỗi bạn tí hon thò ra trong khung hình, không bị thân cây / đá khác che, được bao nhiêu giây.</summary>
    private static int Seek(WalkScene scene)
    {
        WalkMap map = scene.Map;
        const float dt = 1f / 30f;
        const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
        var got = new List<(float T, float Far, string Where)>();
        for (int seed = 1; seed <= 5; seed++)
        {
            UnityEngine.Random.InitState(seed);
            WalkExtrasPlan plan = WalkExtras.Plan(map, scene.Blockers, WalkConditions.Plain(10f), null, new System.Random(seed));
            foreach (WalkHider h in plan.Hiders)
            {
                WalkEdge e = map.Edges[h.Edge];
                var view = WalkPeekView.Create(new GameObject("s").transform, map, null, null, new[] { h });
                object hid = ((System.Collections.IList)typeof(WalkPeekView).GetField("_hidden", Any).GetValue(view))[0];
                System.Reflection.FieldInfo body = hid.GetType().GetField("T", Any), outs = hid.GetType().GetField("Out", Any);
                var rig = new WalkCamera((x, z) => map.Height(x, z), q => scene.Blocked(new NVec2(q.x, q.y), 0.12f)) { PetSpeed = 1.2f };
                float seen = 0f, best = 0f, wide = 0f, blocked = 0f, from = Mathf.Max(0f, h.S - 22f);
                for (float s = from; s < Mathf.Min(h.S + 2f, e.Length); s += 1.2f * dt)
                {
                    NVec2 q = e.Point(s, out NVec2 way);
                    var pet = new Vector3(q.X, map.FootY(q.X, q.Y), q.Y);
                    if (s == from) rig.Snap(pet, new Vector2(way.X, way.Y));
                    view.Step(dt, h.Edge, s, pet, 1.2f);
                    rig.ScenicTime = 2.6f;
                    if (view.Near is Vector3 n) view.Lean(rig, n, q, way);
                    else rig.Scenic = WalkScenic.Yaw(map, h.Edge, s, q, way);
                    rig.Tick(pet, new Vector2(way.X, way.Y), WalkShot.Follow, pet, dt);
                    if (!(body.GetValue(hid) is Transform b) || b == null || (float)outs.GetValue(hid) < 0.6f) continue;
                    Vector3 to = b.localPosition + Vector3.up * 0.3f - rig.Position, look = rig.LookPoint - rig.Position;
                    if (Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg)) > 12.5f) { wide += dt; continue; }
                    bool hide = false;
                    for (float k = 0.05f; k < 0.99f && !hide; k += 0.02f) hide = scene.Blocked(new NVec2(rig.Position.x + to.x * k, rig.Position.z + to.z * k), 0f);
                    if (hide) { blocked += dt; continue; }
                    seen += dt;
                    best = best == 0f ? to.magnitude : Mathf.Min(best, to.magnitude);
                }
                got.Add((seen, best, "đoạn " + h.Edge + " mét " + h.S.ToString("0") + " cách đường " + (NVec2.Distance(e.Point(h.S), new NVec2(h.Cover.X, h.Cover.Y)) - h.Cover.Z).ToString("0.0") + " r=" + h.Cover.Z.ToString("0.00") + $" · ngoài khung {wide:0.0}s, bị che {blocked:0.0}s"));
            }
        }
        int poor = got.Count(g => g.T < 1.5f);
        Console.WriteLine($"{got.Count} chỗ nấp · thấy TB {got.Average(g => g.T):0.0}s · dưới 1,5s: {poor} · lúc gần nhất TB {got.Where(g => g.T > 0f).Average(g => g.Far):0.0} m");
        foreach (var g in got.OrderBy(g => g.T).Take(8)) Console.WriteLine($"   {g.T:0.0}s {g.Where}");
        return poor > got.Count / 5 ? 1 : 0;
    }

    /// <summary>
    /// -swing: đổi từ mỗi góc sang mỗi góc khác lúc bé đang đi, đo lúc máy đang vòng: thân bé (mũi tới đuôi) tràn ra ngoài mép màn bao nhiêu
    /// (1 = chạm mép, màn 9:19,5) và trong bao lâu, so với lúc máy đã yên ở 2 đầu.
    /// </summary>
    private static int Swings(WalkScene scene)
    {
        WalkMap map = scene.Map;
        const float dt = 1f / 60f;
        float half = Mathf.Tan(WalkCamera.Fov * 0.5f * Mathf.Deg2Rad) * 9f / 19.5f;
        int bad = 0;
        foreach (float tall in new[] { WalkCamera.RefHeight, 0.5f })
            foreach (WalkView from in Enum.GetValues(typeof(WalkView)))
            {
                string line = "";
                foreach (WalkView to in Enum.GetValues(typeof(WalkView)))
                {
                    if (to == from) continue;
                    float worst = 0f, ends = 0f, over = 0f, fast = 0f;
                    foreach (float v in new[] { 1.25f, 2.8f })
                    {
                        // đường tập phẳng, thẳng, không cây: chỉ đo cú vòng máy
                        var rig = new WalkCamera((x, z) => 0f) { PetHeight = tall, PetSpeed = v };
                        rig.Orbit.Pick(from);
                        Vector3 feet = Vector3.zero, rel0 = Vector3.zero;
                        rig.Snap(feet, new Vector2(0f, 1f));
                        for (int i = 0; i < 480; i++)
                        {
                            if (i == 180) rig.Orbit.Pick(to);
                            feet.z += v * dt;
                            rig.Tick(feet, new Vector2(0f, 1f), WalkShot.Follow, feet, dt);
                            Vector3 fwd = (rig.LookPoint - rig.Position).normalized, right = Vector3.Cross(Vector3.up, fwd).normalized;
                            float most = 0f;
                            foreach (float along in new[] { 0.62f, -0.62f })
                                foreach (float up in new[] { 0.1f, 0.85f })
                                {
                                    Vector3 d = feet + new Vector3(0f, up, along) * (tall / WalkCamera.RefHeight) - rig.Position;
                                    most = Mathf.Max(most, Mathf.Abs(Vector3.Dot(d, right)) / (Mathf.Max(0.05f, Vector3.Dot(d, fwd)) * half));
                                }
                            if (i == 179 || i == 479) ends = Mathf.Max(ends, most);
                            if (i >= 180) { worst = Mathf.Max(worst, most); if (most > 1.05f) over += dt * 0.5f; fast = Mathf.Max(fast, (rig.Position - feet - rel0).magnitude / dt); }
                            rel0 = rig.Position - feet;
                        }
                    }
                    if (worst > Mathf.Max(1.05f, ends + 0.03f)) bad++;
                    line += $" {to} {worst:0.00} ({ends:0.00}; {over:0.0}s; {fast:0.0} m/s)";
                }
                Console.WriteLine($"cao {tall:0.00} {from,-7}→{line}");
            }
        Console.WriteLine("tràn mép: " + bad + " / 60 cú đổi góc");
        return bad;
    }

    public static int Run(string[] args)
    {
        var stage = new GameObject("WalkStage");
        stage.transform.position = new Vector3(StageX, 0f, 0f);   // như game (WalkStage.WorldPos)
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
        WalkWorld.Prepared prep = WalkWorld.Prepare(WalkRoute.HillsAndStream, WalkWorld.AvailableModels());
        WalkWorld world = WalkWorld.Spawn(stage.transform, prep);
        WalkMap map = prep.Scene.Map;
        if (args.Contains("-grass")) return Grass(prep.Scene, stage.transform);
        if (args.Contains("-camera")) return Cameras(prep.Scene);
        if (args.Contains("-seek")) return Seek(prep.Scene);
        if (args.Contains("-swing")) return Swings(prep.Scene);
        float seconds = Opt(args, "-sec=", 5f);
        int visits = (int)Opt(args, "-visits=", 3f);
        bool act = args.Contains("-act");
        // mùa xuân là cảnh đang chạy (G112); -noseason = cảnh thường. -rain, -drizzle, -snow: trời
        WeatherService rain = new WeatherService(new PawAI.Core.SystemTimeProvider())
        {
            ForcedForDebug = args.Contains("-rain") ? WeatherKind.Showers : args.Contains("-drizzle") ? WeatherKind.Drizzle : args.Contains("-snow") ? WeatherKind.Snow : WeatherKind.Sunny,
        };
        if (!args.Contains("-noseason")) rain.Season = _ => GardenShot.GardenProgram.SeasonArg(args);
        var cat = new GameObject("Pet").AddComponent<ActorModel>();
        cat.Path = "Pets/Species/Cat_Teen";
        cat.Height = 0.62f;
        cat.transform.SetParent(stage.transform, false);
        var head = new GameObject("Head");   // tâm đầu của mèo mẫu: chỗ gắn lá sen che mưa
        head.transform.SetParent(cat.transform, false);
        head.transform.localPosition = new Vector3(0f, 0.486f, 0.205f);
        foreach (string a in args.Skip(2))
        {
            if (a.StartsWith("-")) continue;
            string[] p = a.Split('@');
            string name = p[0].Substring(1);
            float drag = name.EndsWith("l") ? -75f : name.EndsWith("r") ? 75f : Opt(args, "-turn=", 0f), tilt = Opt(args, "-tilt=", 0f);
            string[] es = name.TrimEnd('l', 'r').Split('_');
            char what = a[0];
            NVec2 at, dir, focus;
            WalkShot shot = WalkShot.Follow;
            if (what == 'n')
            {
                WalkNook k = map.Nooks[int.Parse(es[0])];
                at = k.At;
                focus = k.Look;
                dir = NVec2.Normalize(k.Look - k.At);
                shot = WalkShot.Nook;
            }
            else if (what == 't')
            {
                WalkNook k = map.Nooks[int.Parse(es[0])];
                at = k.Point(float.Parse(es[1], CultureInfo.InvariantCulture), out dir);
                focus = at + dir;
                shot = WalkShot.Trail;
            }
            else if (what == 'b')   // b0, b1: bé ngồi ghế gỗ ven đường (khổ người lấy ở -box=)
            {
                WalkSpot k = map.Spots.Where(s => s.Rest).ElementAt(int.Parse(es[0]));
                at = k.At;
                focus = k.Look;
                dir = WalkBench.Facing(k);
                shot = WalkShot.Rest;
            }
            else if (what == 'e')
            {
                WalkNook k = map.Nooks[int.Parse(es[0])];
                at = map.Edges[k.Edge].Point(k.S, out dir);
                focus = k.Point(3f, out _);
                dir = NVec2.Normalize(focus - at);
                shot = WalkShot.Spot;
            }
            else
            {
                at = map.Edges[int.Parse(es[0])].Point(float.Parse(es[1], CultureInfo.InvariantCulture), out dir);
                focus = at;
            }
            var feet = new Vector3(at.X, map.FootY(at.X, at.Y), at.Y);
            var look = new Vector3(focus.X, map.Height(focus.X, focus.Y), focus.Y);
            cat.transform.localPosition = feet;
            cat.transform.localRotation = Quaternion.LookRotation(new Vector3(dir.X, 0f, dir.Y));
            var cycle = new DayCycle(() => DateTime.Now) { DebugHour = p.Length > 1 ? float.Parse(p[1], CultureInfo.InvariantCulture) : 12f };
            var old = stage.GetComponentsInChildren<WalkSkyView>(true).FirstOrDefault();
            if (old != null) old.gameObject.SetActive(false);
            WalkSkyView sky = WalkSkyView.Create(stage.transform, prep.Scene, cam, cycle, rain, () => cat.transform.position, stage.GetComponentsInChildren<WalkWorld>(true).First().Season);
            foreach (WalkAir v in stage.GetComponentsInChildren<WalkAir>(true)) v.gameObject.SetActive(false);
            foreach (WalkNookView v in stage.GetComponentsInChildren<WalkNookView>(true)) v.gameObject.SetActive(false);
            foreach (WalkLife v in stage.GetComponentsInChildren<WalkLife>(true)) v.gameObject.SetActive(false);
            foreach (WalkRipples v in stage.GetComponentsInChildren<WalkRipples>(true)) v.gameObject.SetActive(false);
            foreach (WalkLeaves v in stage.GetComponentsInChildren<WalkLeaves>(true)) v.gameObject.SetActive(false);
            foreach (PawAI.Core.Unity.GlowFx v in stage.GetComponentsInChildren<PawAI.Core.Unity.GlowFx>(true)) if (v.transform.parent == stage.transform) v.gameObject.SetActive(false);
            PawAI.Core.Unity.GlowFx glow = PawAI.Core.Unity.GlowFx.Create(stage.transform, 900);
            WalkLeaves leaves = WalkLeaves.Create(stage.transform, prep.Scene, 150);
            WalkNookView nooks = WalkNookView.Create(new NookHost
            {
                Stage = stage.transform, Map = map, Cam = cam, Fx = glow, Leaves = leaves, PetFeet = () => cat.transform.position, PetSit = () => Box(args), Night = () => sky.Night, Rain = () => sky.Rain, Name = "Mochi",
            }, i => visits);
            var rig = new WalkCamera((x, z) => map.Height(x, z), q => prep.Scene.Blocked(new NVec2(q.x, q.y), 0.12f));
            if (what == 'n') rig.Nook = WalkNookProps.Frame(map.Nooks[int.Parse(es[0])].Act);
            if (what == 'b')
            {
                WalkSeat seat = prep.Scene.Seats.Values.Where(s => s.Spot.At == at).First();
                NVec2 q = WalkBench.Sit(seat.Spot, args.Contains("-lie") ? SeatFit.Lying(Box(args)) : Box(args), seat.Back, seat.Front, Opt(args, "-side=", 1f), out float yaw);
                cat.transform.localPosition = new Vector3(q.X, seat.Y, q.Y);
                cat.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }
            rig.PetHeight = Opt(args, "-tall=", WalkCamera.RefHeight);
            rig.PetSpeed = shot == WalkShot.Follow ? 1.2f : 0f;
            string pick = args.FirstOrDefault(v => v.StartsWith("-view="));   // góc máy sẵn: behind, side, front, high, low, close
            if (pick != null) rig.Orbit.Pick((WalkView)Enum.Parse(typeof(WalkView), pick.Substring(6), true));
            if (what == 'w' || what == 'd') rig.Scenic = WalkScenic.Yaw(map, int.Parse(es[0]), float.Parse(es[1], CultureInfo.InvariantCulture), at, dir);
            rig.Snap(feet, new Vector2(dir.X, dir.Y));
            if (drag != 0f || tilt != 0f) rig.Drag(drag / WalkOrbit.YawPerPx, -tilt / WalkOrbit.PitchPerPx);
            if (drag != 0f || tilt != 0f || shot != WalkShot.Follow || pick != null)
                for (int i = 0; i < 300; i++) rig.Tick(feet, new Vector2(dir.X, dir.Y), shot, look, 1f / 30f);
            cam.transform.position = stage.transform.TransformPoint(rig.Position);
            cam.transform.rotation = Quaternion.LookRotation(stage.transform.TransformPoint(rig.LookPoint) - cam.transform.position);
            world.Refresh(cam);
            WalkAir.Create(stage.transform, prep.Scene, sky, cam);
            WalkRipples ripples = WalkRipples.Create(stage.transform);
            WalkLife life = WalkLife.Create(stage.transform, prep.Scene, sky, ripples);
            var scent = new WalkScent(stage.transform, map, glow);
            foreach (WalkRainLeaf v in stage.GetComponentsInChildren<WalkRainLeaf>(true)) v.gameObject.SetActive(false);
            WalkRainLeaf cover = WalkRainLeaf.Create(stage.transform, head.transform, HeadR, () => head.transform.TransformPoint(new Vector3(0f, -0.64f, 0.85f) * HeadR), glow);
            var touch = new WalkTouch(stage.transform, prep.Scene, cam, glow, leaves, ripples, sky, life);
            Shader.SetGlobalVector("_PawAIPet", new Vector4(feet.x + StageX, feet.y, feet.z, 0.55f));
            Shader.SetGlobalVector("_PawAISee", new Vector4(feet.x + StageX, feet.y + 0.3f, feet.z, GardenScenery.SeeRadius));
            Shader.SetGlobalVector("_PawAIRipple", Vector4.zero);
            Shader.SetGlobalVector("_PawAINear", new Vector4(cam.transform.position.x, cam.transform.position.y, cam.transform.position.z, rig.PartNow));
            UnityEngine.Random.InitState(11);
            if (what == 'n') nooks.Enter(int.Parse(es[0]));
            int frames = Mathf.RoundToInt(30f * seconds);
            int edge = what == 'w' || what == 'd' ? int.Parse(es[0]) : what == 'n' || what == 't' || what == 'e' ? map.Nooks[int.Parse(es[0])].Edge : what == 'b' ? 4 : 0;
            float along = what == 'w' || what == 'd' ? float.Parse(es[1], CultureInfo.InvariantCulture) : map.Nooks[int.Parse(es[0])].S, came = what == 'd' ? Mathf.Min(along, 0.9f * seconds) : 0f;
            string poke = args.FirstOrDefault(v => v.StartsWith("-poke="));
            float flock = Opt(args, "-flock=", -1f);
            if (flock > 0f) typeof(WalkLife).GetMethod("Settle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(life, new object[] { edge, along + flock });
            // -wonder=Balloons: điều lạ trên trời; -peeks=3: có 3 bạn tí hon đi theo + bạn đang nấp phía trước; -parade: bày đủ bạn tí hon trước ống kính
            foreach (WalkWonderView v in stage.GetComponentsInChildren<WalkWonderView>(true)) v.gameObject.SetActive(false);
            foreach (WalkPeekView v in stage.GetComponentsInChildren<WalkPeekView>(true)) v.gameObject.SetActive(false);
            WalkWonderView wonders = null;
            WalkPeekView peeks = null;
            string wonder = args.FirstOrDefault(v => v.StartsWith("-wonder="));
            if (wonder != null)
            {
                wonders = WalkWonderView.Create(stage.transform, map, cam, glow, sky);
                wonders.Begin((WalkWonder)Enum.Parse(typeof(WalkWonder), wonder.Substring(8), true), 999f);
            }
            int follow = (int)Opt(args, "-peeks=", -1f);
            if (follow >= 0)
            {
                WalkExtrasPlan plan = WalkExtras.Plan(map, prep.Scene.Blockers, WalkConditions.Plain(cycle.Hour), null, new System.Random(7));
                foreach (WalkHider h in plan.Hiders) Console.WriteLine("nấp: " + WalkExtras.PeekName(h.Kind) + " đoạn " + h.Edge + " mét " + h.S.ToString("0") + " sau vật r=" + h.Cover.Z.ToString("0.00"));
                peeks = WalkPeekView.Create(stage.transform, map, cam, glow, plan.Hiders);
                for (int i = 0; i < follow; i++) typeof(WalkPeekView).GetMethod("Join", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(peeks, new object[] { i * 3, feet });
            }
            if (args.Contains("-parade"))
                for (int i = 0; i < WalkExtras.PeekCount; i++)
                {
                    Transform one = SceneryUnity.Spawn(WalkWonderGen.Peek((WalkPeek)i), stage.transform, "Parade" + i).transform;
                    Vector3 p0 = rig.Position, f0 = (rig.LookPoint - rig.Position).normalized, r0 = Vector3.Cross(Vector3.up, f0).normalized;
                    one.localPosition = p0 + f0 * 1.9f + r0 * ((i % 4 - 1.5f) * 0.3f) + Vector3.up * (0.42f - i / 4 * 0.46f);
                    one.localRotation = Quaternion.LookRotation(-f0) * Quaternion.Euler(0f, 14f, 0f);
                }
            for (int i = 0; i < frames; i++)
            {
                wonders?.Step(1f / 30f, Vector3.zero);
                peeks?.Step(1f / 30f, edge, along - came + came * (i + 1f) / frames, cat.transform.localPosition, 1.2f);
                if (peeks?.Near is Vector3 hid) peeks.Lean(rig, hid, at, dir);
                if (peeks != null)
                {
                    rig.Snap(feet, new Vector2(dir.X, dir.Y));
                    cam.transform.position = stage.transform.TransformPoint(rig.Position);
                    cam.transform.rotation = Quaternion.LookRotation(stage.transform.TransformPoint(rig.LookPoint) - cam.transform.position);
                }
                Time.deltaTime = 1f / 30f;
                Time.time += Time.deltaTime;
                Vector3 stand = feet;
                if (what == 'd')   // bé đi bộ tới nơi cho kịp thấy chim, bướm, cảnh phía trước
                {
                    float s = along - came + came * (i + 1f) / frames;
                    NVec2 q = map.Edges[edge].Point(s, out NVec2 way);
                    stand = new Vector3(q.X, map.FootY(q.X, q.Y), q.Y);
                    cat.transform.localPosition = stand;
                    cat.transform.localRotation = Quaternion.LookRotation(new Vector3(way.X, 0f, way.Y));
                }
                life.Step(Time.deltaTime, edge, along - came + came * (i + 1f) / frames, stand, new Vector2(dir.X, dir.Y));
                if (poke != null && i > frames - 60 && i % 20 == 10)
                {
                    string[] spots = poke.Substring(6).Split(';'), xy = spots[(i - frames + 60) / 20 % spots.Length].Split(',');
                    Touched hit = touch.Poke(new Vector2(float.Parse(xy[0], CultureInfo.InvariantCulture) * Screen.width, float.Parse(xy[1], CultureInfo.InvariantCulture) * Screen.height), out Vector3 where);
                    Console.WriteLine("chạm " + hit + " " + (where.x - StageX).ToString("0.0") + "," + where.y.ToString("0.0") + "," + where.z.ToString("0.0"));
                }
                cover.Tick(sky.Rain, Time.deltaTime);
                foreach (MonoBehaviour m in stage.GetComponentsInChildren<MonoBehaviour>(false)) if (m.enabled) m.Tick();
                leaves.Petals = sky.Petals;
                leaves.Step(Time.deltaTime, feet + new Vector3(dir.X, 0f, dir.Y) * 4f, new Vector3(0.8f, 0f, 0.6f), 0.35f, 0.3f);
                if (what == 'e') scent.Draw(map.Nooks[int.Parse(es[0])], Time.deltaTime, 1f);
                if (nooks.Current == null) continue;
                if (act) Touch(nooks.Current, i, frames);
                if (nooks.Current.Seat(out Vector3 sit, out Quaternion facing))
                {
                    cat.transform.localPosition = sit;
                    cat.transform.localRotation = facing;
                }
            }
            float orbit = Opt(args, "-orbit=", -999f);   // soi món bé đang mang: máy quay đứng cách bé 1,5 m, góc 0 = trước mặt, 90 = bên phải
            if (orbit > -998f)
            {
                Transform wearing = HeadWearShot.Dress(cat.transform, args);
                bool close = wearing != null && args.Contains("-face");   // -face: máy ngắm tâm đầu, góc xoay tính từ hướng mặt
                Vector3 mid = close ? wearing.position : cat.transform.position + Vector3.up * 0.5f;
                Vector3 ahead = close ? wearing.forward : cat.transform.forward;
                cam.transform.position = mid + Quaternion.LookRotation(new Vector3(ahead.x, 0f, ahead.z)) * Quaternion.Euler(0f, orbit, 0f) * new Vector3(0f, Opt(args, "-oup=", 0.12f), Opt(args, "-odist=", 1.5f));
                cam.transform.rotation = Quaternion.LookRotation(mid - cam.transform.position);
                Shader.SetGlobalVector("_PawAINear", new Vector4(cam.transform.position.x, cam.transform.position.y, cam.transform.position.z, rig.PartNow));
            }
            string film = args.FirstOrDefault(v => v.StartsWith("-film="));
            if (film != null) Film(film.Substring(6), args[1], a, map, prep.Scene, int.Parse(es[0]), float.Parse(es[1], CultureInfo.InvariantCulture));
            GardenProgram.Saturation = Mathf.Lerp(8f, -4f, sky.Night);
            GardenDump.Write(args[1], a, cat.transform.position + stage.transform.forward * 0f, 24f, 0.35f);
        }
        return 0;
    }

    /// <summary>
    /// -film=behind:0.78:3,side:1.5:3...: bé đi dọc đường từ điểm đó, mỗi đoạn "góc máy : nhịp bước : số giây". Ghi &lt;tên&gt;.film.json = từng khung
    /// (chỗ máy, chỗ bé, hướng, vận tốc) theo đúng WalkCamera, để ghép với phim mèo của Tools/PetPreview.
    /// </summary>
    private static void Film(string plan, string dir, string name, WalkMap map, WalkScene scene, int edge, float s)
    {
        const float dt = 1f / 60f;
        float fps = 12f, v = 0f, t = 0f;
        var rig = new WalkCamera((x, z) => map.Height(x, z), q => scene.Blocked(new NVec2(q.x, q.y), 0.12f));
        var rows = new List<string>();
        bool first = true;
        foreach (string part in plan.Split(','))
        {
            string[] p = part.Split(':');
            var view = (WalkView)Enum.Parse(typeof(WalkView), p[0], true);
            float goal = 1.25f * float.Parse(p[1], CultureInfo.InvariantCulture), len = float.Parse(p[2], CultureInfo.InvariantCulture);
            rig.Orbit.Pick(view);
            for (float u = 0f; u < len - 1e-4f; u += dt, t += dt)
            {
                if (first) v = goal;
                v = Mathf.MoveTowards(v, goal, (goal > v ? WalkPace.SpeedUp : WalkPace.SlowDown) * dt);
                s += v * dt;
                NVec2 at = map.Edges[edge].Point(s, out NVec2 way);
                var feet = new Vector3(at.X, map.FootY(at.X, at.Y), at.Y);
                rig.PetSpeed = v;
                if (first) rig.Snap(feet, new Vector2(way.X, way.Y));
                first = false;
                rig.Tick(feet, new Vector2(way.X, way.Y), WalkShot.Follow, feet, dt);
                if (rows.Count > t * fps) continue;
                string N(float x) => x.ToString("0.####", CultureInfo.InvariantCulture);
                Vector3 e = rig.Position, l = rig.LookPoint;
                rows.Add($"{{\"t\":{N(t)},\"view\":\"{WalkOrbit.Name(view)}\",\"v\":{N(v)},\"yaw\":{N(Mathf.Atan2(way.X, way.Y) * Mathf.Rad2Deg)},\"feet\":[{N(feet.x + StageX)},{N(feet.y)},{N(feet.z)}],"
                    + $"\"eye\":[{N(e.x + StageX)},{N(e.y)},{N(e.z)}],\"look\":[{N(l.x + StageX)},{N(l.y)},{N(l.z)}],\"part\":{N(rig.PartNow)}}}");
            }
        }
        System.IO.File.WriteAllText(System.IO.Path.Combine(dir, name + ".film.json"), "[" + string.Join(",\n", rows) + "]");
        Console.WriteLine("phim: " + rows.Count + " khung");
    }

    /// <summary>Chỗ đặt cảnh đi dạo, như WalkStage.WorldPos.</summary>
    private const float StageX = 720f;

    /// <summary>Bán kính đầu của mèo mẫu (Cat_Teen cao 0,62 m).</summary>
    private const float HeadR = 0.11f;

    /// <summary>-box= khổ người lúc ngồi (9 số, dòng "SitBox" của PetPreview "size": true); không có thì cỡ trung bình.</summary>
    private static SitBox Box(string[] args)
    {
        string v = args.FirstOrDefault(a => a.StartsWith("-box="));
        if (v == null) return SitBox.Default;
        float[] f = v.Substring(5).Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
        return new SitBox { FootBack = f[0], FootFront = f[1], FootHalf = f[2], BodyBack = f[3], BodyFront = f[4], BodyHalf = f[5], HeadFront = f[6], HeadHalf = f[7], Top = f[8] };
    }

    private static float Opt(string[] args, string key, float def)
    {
        string v = args.FirstOrDefault(a => a.StartsWith(key));
        return v == null ? def : float.Parse(v.Substring(key.Length), CultureInfo.InvariantCulture);
    }

    /// <summary>Ngón tay giả: chạm đều mỗi 1,2 giây quanh giữa màn, chuông gió + giàn hoa thì vuốt ngang.</summary>
    private static void Touch(NookPlay p, int frame, int frames)
    {
        var mid = new Vector2(Screen.width * 0.5f, Screen.height * 0.55f);
        if (p.Nook.Act == NookAct.Chimes || p.Nook.Act == NookAct.Petals)
        {
            float a = frame / 30f * 2.2f, b = (frame + 1) / 30f * 2.2f, y = Screen.height * (p.Nook.Act == NookAct.Chimes ? 0.68f : 0.6f);
            p.Drag(new Vector2(mid.x + Mathf.Sin(a) * Screen.width * 0.34f, y), new Vector2(mid.x + Mathf.Sin(b) * Screen.width * 0.34f, y + Mathf.Cos(b) * 20f));
            return;
        }
        if (frame % 36 != 18) return;
        float t = frame * 0.61f;
        p.Tap(p.Nook.Act == NookAct.Swing ? mid : mid + new Vector2(Mathf.Sin(t) * Screen.width * 0.3f, Mathf.Cos(t * 1.7f) * Screen.height * 0.16f - Screen.height * 0.1f));
    }
}
}
