using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PawAI.Core;
using PawAI.Pet;

namespace PetPreview
{
    /// <summary>
    /// Quay phim chuyển động: chạy bộ chuyển động THẬT của game (CreatureMotion) theo kịch bản, bọc da theo đúng xương + trọng số của FBX
    /// (cùng phép đổi xương như SpeciesAvatar), rồi xuất dải ảnh ("strip": nhiều thời điểm trong 1 ảnh) hoặc từng khung hình ("movie").
    /// Kịch bản xem Tools/PetPreview/README.md.
    /// </summary>
    internal static class Film
    {
        /// <summary>1 bé đã nắn hình theo DNA + khung xương đã dời theo dáng, sẵn sàng bọc da.</summary>
        internal sealed class Actor
        {
            public PetPreviewProgram.Model M;
            public PetPreviewProgram.Dressed D;
            public CreatureMotion Cm;
            public CreatureRig Shown;
            public string File;
            public float Scale = 1f, EyeGlow0;   // mắt sáng sẵn bao nhiêu (theo hệ / phong cách)
            public float[] EyeLook0;
            public float PettedNow;
            public Vector3 Pos;
            public float Yaw, Speed, Turn, Hold = 1e9f;
            public readonly List<Solid> Solids = new List<Solid>();
            public readonly FurSway Sway = new FurSway();
            public WhiskerSway Whisk;
            public readonly EyeGaze Gaze = new EyeGaze(5) { Light = 0.8f };
            public Vector4? Perch;   // chỗ ngồi trên ghế vườn: x y z + hướng ("seat")
            public bool Seated;
            public TailChase Tail;
            public EvolutionStage Stage;
            public bool Up;   // đang ngồi / đang lên ghế ("mount")
            public Vector3 Seat, Floor;
            public float SeatYaw, Stand, Aim, Rise, Ride, RideTime = 0.5f;
            public Vector3? Look, Owner;   // điểm bé nhìn / chỗ máy quay (thế giới; Owner tính từ chân bé)
        }

        public static void Shoot(string meshDir, string outDir, JObject scene)
        {
            JObject f = (JObject)scene["film"];
            string name = (string)scene["name"];
            float fps0 = (float?)f["fps"] ?? 0f;
            Actor a = Cast(meshDir, f);
            if (scene["cam"] is JArray from0 && fps0 > 0f) a.Owner = new Vector3(MathF.Sin((float)from0[0] * MotionMath.Deg) * 9f, (float)from0[1] + 0.4f, -MathF.Cos((float)from0[0] * MotionMath.Deg) * 9f);
            var steps = ((JArray)f["steps"] ?? new JArray()).Cast<JObject>().OrderBy(s => (float?)s["t"] ?? 0f).ToList();
            float dt = 1f / 60f, end = (float?)f["to"] ?? 2f, from = (float?)f["from"] ?? 0f;
            float fps = (float?)f["fps"] ?? 0f;
            var at = new List<float>();
            if (f["at"] is JArray times) at.AddRange(times.Select(x => (float)x));
            else if (fps > 0f) for (float t = from; t < end - 1e-4f; t += 1f / fps) at.Add(t);
            else
            {
                int n = (int?)f["n"] ?? 8;
                for (int i = 0; i < n; i++) at.Add(from + (end - from) * i / Math.Max(1, n - 1));
            }
            var shots = new List<Shot>();
            int next = 0, step = 0;
            float clock = -((float?)f["warm"] ?? 1f);   // chạy nháp cho các lò xo, nhịp thở ổn định
            for (; next < at.Count; clock += dt)
            {
                while (step < steps.Count && ((float?)steps[step]["t"] ?? 0f) <= clock + 1e-5f) Do(a, steps[step++]);
                Tick(a, dt);
                while (next < at.Count && clock + dt >= at[next] - 1e-5f)
                {
                    shots.Add(Take(a, at[next]));
                    next++;
                }
            }
            if ((bool?)f["log"] ?? false) Depths(a, shots);
            if ((bool?)f["head"] ?? false) HeadLine(name, a);
            if ((bool?)f["size"] ?? false)
            {
                Warp.Size(name, a, shots[shots.Count - 1]);
                SitBox b = a.Cm.MeasureSit();
                HeadWear hw = WearOf(a, out Vector3 hc, out float hr);
                Console.WriteLine($"    đầu r {hr:0.000} (da {a.Cm.Fit.HeadRadius:0.000}) đỉnh {a.Cm.Fit.HeadSkin.Count}  vương miện {hw.CrownAt.X:0.00} {hw.CrownAt.Y:0.00} {hw.CrownAt.Z:0.00} hướng {hw.CrownUp.X:0.00} {hw.CrownUp.Z:0.00}  nơ {hw.BowAt.Length():0.00}  sọ {hw.Skull:0.00}  mũi {hw.Nose.X:0.00} {hw.Nose.Y:0.00} {hw.Nose.Z:0.00}  miệng {hw.Mouth.X:0.00} {hw.Mouth.Y:0.00} {hw.Mouth.Z:0.00}  mũi thật {(a.M.Anchors.Nose - a.M.Bones["head"]) / hr:0.00} miệng {(a.M.Anchors.Mouth - a.M.Bones["head"]) / hr:0.00} mặt {MotionMath.Rotate(a.M.FaceRest, Vector3.UnitZ):0.00} C {(hc-a.D.Bones["head"])/hr:0.00}");
                Console.WriteLine("    -box=" + string.Join(",", new[] { b.FootBack, b.FootFront, b.FootHalf, b.BodyBack, b.BodyFront, b.BodyHalf, b.HeadFront, b.HeadHalf, b.Top }.Select(v => v.ToString("0.000"))));
                Console.WriteLine($"    SitBox chân {b.FootBack:0.00}..{b.FootFront:0.00} ±{b.FootHalf:0.00}  thân {b.BodyBack:0.00}..{b.BodyFront:0.00} ±{b.BodyHalf:0.00}  đầu {b.HeadFront:0.00} ±{b.HeadHalf:0.00} cao {b.Top:0.00}");
                return;
            }
            if ((bool?)f["warp"] ?? false)   // chỉ đo độ méo, không xuất cảnh
            {
                Warp.Measure(name, a, shots);
                return;
            }
            if (f["clip"] != null)   // chỉ ghi lưới từng khung (gốc ở chân bé) cho GardenShot -show đặt vào vườn
            {
                Clip(Path.Combine(outDir, name + ".clip"), a, shots);
                return;
            }
            if ((bool?)f["pops"] ?? false)   // chỉ đo, không xuất cảnh
            {
                Pops(name, a, shots);
                return;
            }
            if (fps > 0f || (bool?)f["movie"] == true) Movie(outDir, name, scene, a, shots);
            else Strip(outDir, name, scene, a, shots);
        }

        private static void Clip(string file, Actor a, List<Shot> shots)
        {
            using var w = new BinaryWriter(File.Create(file));
            w.Write(a.M.Pos.Length);
            w.Write(a.M.Tris.Length);
            w.Write(shots.Count);
            foreach (Vector2 uv in a.M.Uv) Write(w, uv.X, uv.Y);
            foreach (int i in a.M.Tris) w.Write(i);
            foreach (Shot s in shots)
                for (int i = 0; i < s.P.Length; i++) Write(w, s.P[i].X, s.P[i].Y, s.P[i].Z, s.N[i].X, s.N[i].Y, s.N[i].Z);
        }

        private static HeadWear WearOf(Actor a, out Vector3 center, out float r)
        {
            Vector3 up = a.D.Bones["socket_head_top"] - a.D.Bones["head"], hc = a.D.Bones["head"] + up * 0.35f;   // như ModelDress.Head
            float hr = MathF.Max(0.03f, up.Length() * 0.75f);
            center = hc;
            r = hr;
            return HeadWear.Measure(a.Cm.Fit.HeadSkin.Select(v => MotionMath.Rotate(Quaternion.Inverse(a.M.FaceRest), (v - hc) / hr)).ToList());
        }

        /// <summary>Khung đầu lúc này (vị trí, hướng, bán kính) + chỗ đội mũ / ngậm đồ: dán vào `-head=` của GardenShot để gắn phụ kiện thật của game.</summary>
        private static void HeadLine(string name, Actor a)
        {
            HeadWear w = WearOf(a, out Vector3 hc, out float hr);
            Matrix4x4 m = a.Shown.SkinMatrices(MotionSkin.RootMatrix(a.Cm))[Array.IndexOf(a.M.Order, "head")];
            Vector3 p = Vector3.Transform(hc, m), x = Vector3.TransformNormal(MotionMath.Rotate(a.M.FaceRest, Vector3.UnitX), m);
            Vector3 y = Vector3.TransformNormal(MotionMath.Rotate(a.M.FaceRest, Vector3.UnitY), m), z = Vector3.TransformNormal(MotionMath.Rotate(a.M.FaceRest, Vector3.UnitZ), m);
            float s = y.Length();
            x = Vector3.Normalize(x);
            y = Vector3.Normalize(y);
            z = Vector3.Normalize(z);
            Quaternion q = Quaternion.CreateFromRotationMatrix(new Matrix4x4(x.X, x.Y, x.Z, 0f, y.X, y.Y, y.Z, 0f, z.X, z.Y, z.Z, 0f, 0f, 0f, 0f, 1f));
            var v = new List<float> { p.X, p.Y, p.Z, q.X, q.Y, q.Z, q.W, hr * s };
            foreach (Vector3 k in new[] { w.CrownAt, w.CrownUp, w.BowAt, w.BowUp, w.Nose, w.Mouth }) v.AddRange(new[] { k.X, k.Y, k.Z });
            v.Add(w.Skull);
            v.Add(w.CrownRing);
            Console.WriteLine(name + " -head=" + string.Join(",", v.Select(n => n.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture))));
        }

        internal sealed class Shot
        {
            public float T, Yaw, Shut;
            public Vector3 Pos, Sway;
            public Vector3[] P, N, C;
            public Quaternion Head;   // hướng xương đầu (cho bóng mắt)
            public float[] Gaze, Lids;
            public float Pupil = 1f;
            public Matrix4x4 HeadAt = Matrix4x4.Identity;   // râu: dáng nghỉ → dáng lúc này
            public Vector3 WhiskL, WhiskR;
        }

        internal static Actor Cast(string meshDir, JObject f)
        {
            string file = (string)f["model"] ?? "Cat_Teen";
            var a = new Actor { File = file, M = PetPreviewProgram.Load(meshDir, file) };
            a.D = PetPreviewProgram.Dress(a.M, file, f);
            if (f["child"] != null)   // Child dùng model Baby phóng to (ModelDress nhân localScale rồi mới đo xương)
            {
                float big = ModelCatalog.Rescale(EvolutionStage.Child, EvolutionStage.Baby);
                a.D.Grow(big);
            }
            a.EyeGlow0 = a.D.Props.TryGetValue("_EyeGlow", out float[] glow) ? glow[0] : 0f;
            SculptSpec spec = new SculptSpec { Name = file };
            foreach (string b in a.M.Order) spec.AddBone(b, a.M.Parents[b], a.D.Bones[b]);
            Vector3 head = a.D.Bones["head"], top = a.D.Bones["socket_head_top"];
            spec.HeadRadius = MathF.Max(0.03f, (top - head).Length() * 0.75f);   // như ModelDress.Head
            spec.HeadCenter = head + (top - head) * 0.35f;
            spec.HeadTopY = top.Y;
            a.Cm = CreatureMotion.Create(spec, SpeciesCatalog.Get(Species.Cat), (int?)f["seed"] ?? 7);
            a.Cm.RigidMesh = true;
            a.Cm.FaceRest = a.M.FaceRest;
            a.Cm.TailRootShare = 0.3f;
            a.Shown = new CreatureRig(spec);
            a.Cm.Fit = BodyFit.Measure(a.D.Pos, a.M.Bone, a.M.Weight, a.M.Order, Enumerable.Range(0, 6).Select(i => a.D.Bones["tail_" + i]).Append(a.D.Bones["socket_tail_tip"]).ToArray());
            a.Cm.Flab = MotionMath.Clamp01(0.3f + 0.6f * ((float?)f["fat"] ?? 0f) - 0.25f * ((float?)f["fit"] ?? 0f));
            a.Cm.HardBack = ModelCatalog.HardBack(file);
            a.Stage = f["child"] != null ? EvolutionStage.Child : ModelCatalog.StageOf(file, EvolutionStage.Teen);
            a.Cm.Supple = (float?)f["supple"] ?? CreatureMotion.SuppleOf(a.Stage);
            a.Cm.Mood = new BodyMood { Bounce = (float?)f["bounce"] ?? 0f };
            a.Cm.Cute = (float?)f["cute"] ?? 0.3f;
            a.Cm.Cool = (float?)f["cool"] ?? 0.2f;
            if (f["wind"] is JArray w)
            {
                float k = (float)w[3];
                float face = (float?)f["fps"] > 0f ? 0f : (float?)f["face"] ?? 90f;   // dải ảnh xoay cả cảnh: gió ghi theo hướng nhìn của ảnh
                a.Cm.Wind = MotionMath.Rotate(MotionMath.Euler(0f, -face, 0f), new Vector3((float)w[0], 0f, (float)w[2]) * (k * 2.5f));
            }
            foreach (JToken o in f["solids"] as JArray ?? new JArray())
                a.Solids.Add(PawAI.Pet.Solid.Box(new Vector3((float)o["at"][0], (float)o["at"][1], (float)o["at"][2]),
                             new Vector3((float)o["size"][0], (float)o["size"][1], (float)o["size"][2]) * 0.5f, MotionMath.Euler(0f, (float?)o["yaw"] ?? 0f, 0f)));
            a.Cm.Solids = a.Solids;
            if (a.Cm is FelineMotion cat && f["rest"] != null) cat.RestWish = (int)Enum.Parse<FelineMotion.RestStyle>((string)f["rest"]);
            a.Pos = f["pos"] is JArray at0 ? new Vector3((float)at0[0], 0f, (float)at0[1]) : default;
            a.Yaw = (float?)f["yaw"] ?? 0f;
            a.Hold = (float?)f["hold"] ?? 1e9f;
            return a;
        }

        private static void Joints(Actor a, float t)
        {
            Console.WriteLine("    t " + t.ToString("0.00") + " đích " + a.Cm.Track.Goal.ToString("0") + " thân " + a.Cm.Track.Yaw.ToString("0") + " gốc " + a.Cm.RootPos.ToString("0.00") + " chỗ " + a.Pos.ToString("0.00"));
            string o = "    đuôi r " + a.Cm.Fit.TailRadius.ToString("0.000");
            for (int i = 0; i < 6; i++) { Vector3 p = a.Cm.ToWorld(a.Cm.Rig.WorldPos[a.Cm.Rig["tail_" + i]]); o += "  (" + p.X.ToString("0.00") + " " + p.Y.ToString("0.00") + " " + p.Z.ToString("0.00") + ")"; }
            Console.WriteLine(o);
            o = "    chân";
            Console.WriteLine("    đầu r " + a.Cm.Fit.HeadRadius.ToString("0.000") + "  nửa thân " + a.Cm.Fit.HalfWidth.ToString("0.000") + "  bụng " + a.Cm.Fit.BellyY.ToString("0.000"));
            foreach (string b in new[] { "leg_bl_lower", "leg_bl_hock", "leg_bl_foot", "leg_br_lower", "leg_br_hock", "leg_br_foot", "leg_fl_lower", "leg_fl_foot" }) o += "  " + b.Substring(4) + " " + a.Cm.ToWorld(a.Cm.Rig.WorldPos[a.Cm.Rig[b]]).Y.ToString("0.000") + "/" + a.Cm.Rig.Rest[a.Cm.Rig[b]].Y.ToString("0.000");
            Console.WriteLine(o);
        }

        private static void Do(Actor a, JObject s)
        {
            if (s["speed"] != null) a.Speed = (float)s["speed"];
            if (s["turn"] != null) a.Turn = (float)s["turn"];
            if (s["face"] != null) a.Yaw = (float)s["face"];   // như PetController.FaceTowards / NavMeshAgent: hướng đích đổi ngay
            if (s["sleep"] != null) a.Cm.Sleep = (bool)s["sleep"];
            if (s["rest"] != null && a.Cm is FelineMotion c) c.RestWish = (int)Enum.Parse<FelineMotion.RestStyle>((string)s["rest"]);
            if (s["knead"] != null) a.Cm.KneadGoal = (float)s["knead"];
            if (s["sit"] != null) a.Cm.SitGoal = (float)s["sit"];
            if (s["belly"] != null) a.Cm.BellyGoal = (float)s["belly"];
            if (s["chase"] != null)
            {
                a.Tail = new TailChase();
                a.Tail.Start((float)s["chase"], a.Stage);
            }
            if (s["guard"] != null) a.Cm.SetGuard((float)s["guard"]);
            if (s["prowl"] != null) a.Cm.Prowl = (float)s["prowl"];
            if (s["plank"] is JArray pl) a.Cm.Plank = new Vector3((float)pl[0], (float)pl[1], (float)pl[2]);
            if (s["petted"] != null) a.Cm.PettedGoal = (float)s["petted"];
            if (s["lean"] != null) a.Cm.Lean = (float)s["lean"];
            if (s["perch"] is JArray pe) a.Cm.SetPerch(new Vector3((float)pe[0], (float)pe[1], (float)pe[2]));
            if (s["emote"] != null) a.Cm.PlayEmote(Enum.Parse<PetEmote>((string)s["emote"]));
            if (s["eat"] != null) a.Cm.PlayEat();
            if (s["idle"] != null) a.Cm.PlayIdle(Enum.Parse<IdleAct>((string)s["idle"]), (float?)s["sec"] ?? 2.6f);
            if (s["attack"] != null) a.Cm.PlayAttack(Enum.Parse<AttackMotion>((string)s["attack"]), (float?)s["windup"] ?? 0.35f, (float?)s["hold"] ?? 0f);
            if ((string)s["do"] == "hop") a.Cm.PlayHop();
            if ((string)s["do"] == "bathe") a.Cm.PlayBathe();
            if (s["jump"] != null) a.Cm.PlayHop(Enum.Parse<CreatureMotion.JumpKind>((string)s["jump"]));
            if (s["leap"] != null) a.Cm.PlayLeap((float)s["leap"]);
            if (s["mount"] is JArray mo)   // [x, y, z, hướng]: lên ghế / xích đu đúng như WalkPetView.Mount (quay về phía ghế, bật nhảy, đáp xuống)
            {
                a.Seat = new Vector3((float)mo[0], (float)mo[1], (float)mo[2]);
                a.SeatYaw = (float)mo[3];
                a.Up = true;
            }
            if (s["dismount"] != null) a.Up = false;
            if (s["seat"] is JArray st) a.Perch = new Vector4((float)st[0], (float)st[1], (float)st[2], (float)st[3]);   // như PetController.UpdatePerch: bé đứng yên, hình nhảy lên chỗ ngồi
            else if (s["seat"] != null) a.Perch = null;
            if (s["look"] is JArray lo) a.Look = new Vector3((float)lo[0], (float)lo[1], (float)lo[2]);
            else if (s["look"] != null) a.Look = null;   // "look": false = thôi nhìn, tự đưa mắt
        }

        private static void Tick(Actor a, float dt)
        {
            float speed = a.Speed;
            if (a.Tail != null)   // đuổi đuôi: như GardenHabits.ChaseTail + PetController.HabitSpin
            {
                a.Tail.Step(dt);
                if (a.Tail.Entered)
                {
                    PetEmote e = a.Tail.Now == TailChase.Beat.Notice ? PetEmote.ButtWiggle : a.Tail.Now == TailChase.Beat.Catch ? PetEmote.PawBat : a.Tail.Now == TailChase.Beat.Dizzy ? PetEmote.Dizzy : PetEmote.None;
                    if (e != PetEmote.None) a.Cm.PlayEmote(e);
                }
                a.Yaw += a.Tail.Turn * dt;
                speed = a.Tail.Speed;
                a.Cm.BendGoal = a.Tail.Bend;
                a.Cm.TurnLed = a.Tail.Now != TailChase.Beat.Done;
                if (a.Tail.Now == TailChase.Beat.Done) a.Tail = null;
            }
            if (a.Speed > 0f && a.Cm.OnFloor)   // như PetController: đang nằm thì gọi dậy, đứng lên rồi mới đi
            {
                a.Cm.GetUp();
                speed = 0f;
            }
            a.Yaw += a.Turn * dt;
            float r = a.Yaw * MathF.PI / 180f;
            a.Pos += new Vector3(MathF.Sin(r), 0f, MathF.Cos(r)) * (speed * dt);
            if (a.Up || a.Ride > 0f) Mount(a, dt);
            if (a.Perch.HasValue)
            {
                Vector4 st = a.Perch.Value;
                a.Yaw += BodyTrack.Wrap(st.W - a.Yaw) * MathF.Min(1f, dt * 6f);
                a.Cm.SetPerch(MotionMath.Rotate(MotionMath.Euler(0f, -a.Yaw, 0f), new Vector3(st.X, st.Y, st.Z) - a.Pos));
                a.Seated = true;
            }
            else if (a.Seated)
            {
                a.Cm.SetPerch(Vector3.Zero);
                a.Seated = false;
            }
            a.Cm.Speed = speed;
            a.Cm.Place(a.Pos, a.Yaw);
            Vector3 L(Vector3 world) => MotionMath.Rotate(MotionMath.Euler(0f, -a.Yaw, 0f), world - a.Pos);
            a.Cm.LookAt = a.Look.HasValue ? L(a.Look.Value) : (Vector3?)null;
            a.Cm.Update(dt);
            // mắt: như SpeciesAvatar.UpdateGaze
            CreatureRig rig = a.Cm.Rig;
            int head = rig["head"];
            if (head >= 0)
            {
                Quaternion q = Quaternion.Normalize(MotionMath.Euler(0f, a.Yaw, 0f) * a.Cm.RootRot * rig.WorldRot[head] * a.Cm.FaceRest);
                Vector3 eyes = a.Cm.ToWorld(rig.WorldPos[head]) + MotionMath.Rotate(q, new Vector3(0f, 0.05f, 0.12f) * a.Scale);
                a.Gaze.Head = q;
                a.Gaze.Target = a.Look.HasValue ? a.Look.Value - eyes : (Vector3?)null;
                a.Gaze.Owner = a.Owner.HasValue ? a.Pos + a.Owner.Value - eyes : (Vector3?)null;
                a.Gaze.Happy = a.PettedNow;
                a.PettedNow = MotionMath.Damp(a.PettedNow, a.Cm.PettedGoal, 4f, dt);
                a.Gaze.Alert = MotionMath.Clamp01(a.Speed / 5f);
                a.Gaze.Step(dt);
            }
            a.Sway.Step(a.Pos + MotionMath.Rotate(MotionMath.Euler(0f, a.Yaw, 0f), a.Cm.RootPos), dt);
            StepWhiskers(a, a.Pos, a.Yaw, dt);
        }

        /// <summary>Như WalkPetView.Mount + Tick: `Floor` = chỗ đứng dưới đất, `Ride` 0..1 = đi được bao nhiêu đường lên ghế.</summary>
        /// <summary>Râu trễ theo đầu như SpeciesAvatar: khung nghỉ của đầu → thế giới.</summary>
        internal static void StepWhiskers(Actor a, Vector3 pos, float yaw, float dt)
        {
            Whiskers k = a.D.Whisk;
            if (k == null) return;
            a.Whisk = a.Whisk ?? new WhiskerSway(k.TipL, k.TipR, k.Up, k.Fwd, k.Reach);
            a.Whisk.Mood = WhiskerSway.MoodOf(a.Gaze.Alert, a.Gaze.Happy, a.Gaze.Tired, a.Cm.EyeOpen);
            ModelPose.Copy(a.Cm.Rig, a.Shown, a.Cm.NeckShareLeft);
            Matrix4x4 m = a.Shown.SkinMatrices(MotionSkin.RootMatrix(a.Cm))[Array.IndexOf(a.M.Order, "head")];
            if (!Matrix4x4.Decompose(m, out Vector3 size, out Quaternion r, out Vector3 at)) return;
            Quaternion turn = MotionMath.Euler(0f, yaw, 0f);
            a.Whisk.Step(turn * r, pos + MotionMath.Rotate(turn, at), size.Y, dt);
        }

        private static void Mount(Actor a, float dt)
        {
            if (a.Ride <= 0f && a.Aim <= 0f) a.Floor = a.Pos;
            Vector3 way = a.Seat - a.Floor;
            float flat = new Vector2(way.X, way.Z).Length(), to = MathF.Atan2(way.X, way.Z) * 180f / MathF.PI;
            if (a.Up && a.Ride < 1f) 
            {
                if (a.Aim <= 0f) a.Stand = a.Yaw;
                a.Stand += BodyTrack.Wrap(to - a.Stand) * (1f - MathF.Exp(-dt * 9f));
            }
            if (a.Up && a.Ride <= 0f)
            {
                a.Aim += dt;
                a.Yaw = a.Stand;
                if (flat > 0.3f && MathF.Abs(BodyTrack.Wrap(a.Stand - to)) > 20f && a.Aim < 0.7f) return;
            }
            a.Rise = !a.Up && a.Ride >= 1f ? a.Rise + dt : 0f;
            if (!a.Up && a.Ride >= 1f && a.Rise < SeatFit.RiseTime)
            {
                a.Cm.SitGoal = 0f;
                return;
            }
            if (a.Up && a.Ride <= 0f || !a.Up && a.Ride >= 1f)
            {
                a.RideTime = MotionMath.Clamp(0.4f + 0.16f * flat, 0.42f, 0.7f);
                a.Cm.PlayLeap(a.RideTime);
            }
            a.Ride = MotionMath.Clamp01(a.Ride + (a.Up ? dt : -dt) / a.RideTime);
            float k = a.Ride;
            a.Pos = Vector3.Lerp(a.Floor, a.Seat, k);
            a.Pos.Y = a.Floor.Y + SeatFit.Hop(k, a.Seat.Y - a.Floor.Y);
            a.Yaw = a.Stand + BodyTrack.Wrap(a.SeatYaw - a.Stand) * SeatFit.Swivel(k);
            a.Cm.Solids = k > 0f && k < 1f ? null : a.Solids;   // như MotionSolids.Quiet lúc đang bay
            a.Cm.SitGoal = k >= 1f ? 1f : 0f;
            if (k <= 0f) a.Aim = 0f;
        }

        /// <summary>Bọc da ở tư thế hiện tại (toạ độ của avatar: gốc dưới chân, chưa nhân vị trí / hướng trong vườn).</summary>
        internal static Shot Take(Actor a, float t)
        {
            if (Environment.GetEnvironmentVariable("JOINTS") == "1") Joints(a, t);
            ModelPose.Copy(a.Cm.Rig, a.Shown, a.Cm.NeckShareLeft);
            Matrix4x4[] skin = a.Shown.SkinMatrices(MotionSkin.RootMatrix(a.Cm));
            int n = a.D.Pos.Length;
            var s = new Shot { T = t, Shut = MotionMath.Clamp01(1f - a.Cm.EyeOpen), Pos = a.Pos, Yaw = a.Yaw, P = new Vector3[n], N = new Vector3[n], C = a.D.Fur != null ? new Vector3[n] : null, Sway = a.Sway.Lean };
            Matrix4x4.Decompose(skin[Array.IndexOf(a.M.Order, "head")], out _, out s.Head, out _);
            s.HeadAt = skin[Array.IndexOf(a.M.Order, "head")];
            s.WhiskL = a.Whisk?.Left ?? default;
            s.WhiskR = a.Whisk?.Right ?? default;
            Vector2 g0 = a.Gaze.Offset(0), g1 = a.Gaze.Offset(1);
            s.Gaze = new[] { g0.X, g0.Y, g1.X, g1.Y };
            s.Lids = new[] { a.Gaze.UpperLid, a.Gaze.LowerLid, ModelPose.MouthOpen(a.Cm.Rig, a.Cm.Rig["jaw"]), 0f };
            s.Pupil = a.Gaze.Pupil * (1f + 0.45f * a.PettedNow);
            for (int v = 0; v < n; v++)
            {
                Vector3 p = Vector3.Zero, q = Vector3.Zero, c = Vector3.Zero;
                for (int k = 0; k < 4; k++)
                {
                    float w = a.M.Weight[4 * v + k];
                    if (w <= 0f) continue;
                    Matrix4x4 m = skin[a.M.Bone[4 * v + k]];
                    p += Vector3.Transform(a.D.Pos[v], m) * w;
                    q += Vector3.TransformNormal(a.D.Nrm[v], m) * w;
                    if (s.C != null) c += Vector3.TransformNormal(a.D.Fur.Comb[v], m) * w;
                }
                s.P[v] = p;
                s.N[v] = q.LengthSquared() > 1e-12f ? Vector3.Normalize(q) : a.D.Nrm[v];
                if (s.C != null) s.C[v] = c;
            }
            return s;
        }

        /// <summary>"log": true = in chỗ da lún sâu nhất vào vật cứng / dưới mặt đất ở từng thời điểm (mm) + xương của đỉnh đó.</summary>
        private static void Depths(Actor a, List<Shot> shots)
        {
            foreach (Shot s in shots)
            {
                float worst = 0f, low = 0f;
                string at = "-", lowAt = "-";
                Quaternion q = MotionMath.Euler(0f, s.Yaw, 0f);
                for (int v = 0; v < s.P.Length; v++)
                {
                    Vector3 p = s.Pos + MotionMath.Rotate(q, s.P[v]);
                    if (-p.Y > low)
                    {
                        low = -p.Y;
                        lowAt = a.M.Order[a.M.Bone[4 * v]];
                    }
                    foreach (Solid b in a.Solids)
                    {
                        Vector3 l = MotionMath.Rotate(MotionMath.Inv(b.Rot), p - b.Center);
                        float d = MathF.Min(b.Half.X - MathF.Abs(l.X), MathF.Min(b.Half.Y - MathF.Abs(l.Y), b.Half.Z - MathF.Abs(l.Z)));
                        if (d <= worst) continue;
                        worst = d;
                        at = a.M.Order[a.M.Bone[4 * v]] + ")(khối " + a.Solids.IndexOf(b) + " chỗ " + p.X.ToString("0.00") + " " + p.Y.ToString("0.00") + " " + p.Z.ToString("0.00");
                    }
                }
                Console.WriteLine("  t " + s.T.ToString("0.00") + "  vật cứng " + (worst * 1000f).ToString("0") + " mm (" + at + ")   đất " + (low * 1000f).ToString("0") + " mm (" + lowAt + ")");
            }
        }

        /// <summary>
        /// "pops": true (kèm "fps": 60) = soi lỗi cử động: giật (1 khung đi xa gấp 3 khung trước lẫn khung sau) và da kéo giãn (cạnh lưới dài gấp mấy lần lúc nghỉ).
        /// </summary>
        private static void Pops(string name, Actor a, List<Shot> shots)
        {
            var world = shots.Select(s =>
            {
                Quaternion q = MotionMath.Euler(0f, s.Yaw, 0f);
                return s.P.Select(p => s.Pos + MotionMath.Rotate(q, p)).ToArray();
            }).ToList();
            float worst = 0f, when = 0f, stretch = 1f, stretchAt = 0f;
            string bone = "-", skin = "-";
            for (int k = 3; k < world.Count; k++)
                for (int v = 0; v < world[k].Length; v += 3)
                {
                    float d0 = Vector3.Distance(world[k - 2][v], world[k - 3][v]), d1 = Vector3.Distance(world[k - 1][v], world[k - 2][v]), d2 = Vector3.Distance(world[k][v], world[k - 1][v]);
                    float jump = d1 - 3f * MathF.Max(d0, d2);
                    if (jump <= worst) continue;
                    worst = jump;
                    when = shots[k - 1].T;
                    bone = a.M.Order[a.M.Bone[4 * v]];
                }
            for (int k = 0; k < shots.Count; k += 4)
                for (int t = 0; t + 2 < a.M.Tris.Length; t += 3)
                    for (int e = 0; e < 3; e++)
                    {
                        int i = a.M.Tris[t + e], j = a.M.Tris[t + (e + 1) % 3];
                        float rest = MathF.Max(0.012f, Vector3.Distance(a.D.Pos[i], a.D.Pos[j])), now = Vector3.Distance(shots[k].P[i], shots[k].P[j]) / rest;
                        if (now <= stretch) continue;
                        stretch = now;
                        stretchAt = shots[k].T;
                        skin = a.M.Order[a.M.Bone[4 * i]];
                    }
            if (Environment.GetEnvironmentVariable("TRACE") is string tr && tr.Length > 0)   // quãng đi mỗi khung của 1 điểm da thuộc xương `tr` quanh lúc bật
            {
                int v = Enumerable.Range(0, world[0].Length).Where(i => a.M.Order[a.M.Bone[4 * i]] == tr).OrderByDescending(i => a.M.Weight[4 * i]).First();
                Console.WriteLine("  " + name + " " + tr + ": " + string.Join(" ", Enumerable.Range(1, world.Count - 1).Where(k => MathF.Abs(shots[k].T - when) < 0.1f)
                    .Select(k => shots[k].T.ToString("0.00") + "=" + ((world[k][v] - world[k - 1][v]) * 1000f).ToString("0"))));
            }
            if (Environment.GetEnvironmentVariable("EDGES") == "1")
            {
                string Skin(int v) => string.Join("+", Enumerable.Range(0, 4).Where(k => a.M.Weight[4 * v + k] > 0.02f).Select(k => a.M.Order[a.M.Bone[4 * v + k]] + a.M.Weight[4 * v + k].ToString("0.00")));
                Shot s = shots.OrderBy(x => MathF.Abs(x.T - stretchAt)).First();
                var bad = new List<(float r, int i, int j)>();
                for (int t = 0; t + 2 < a.M.Tris.Length; t += 3)
                    for (int e = 0; e < 3; e++)
                    {
                        int i = a.M.Tris[t + e], j = a.M.Tris[t + (e + 1) % 3];
                        if (i < j) bad.Add((Vector3.Distance(s.P[i], s.P[j]) / MathF.Max(0.012f, Vector3.Distance(a.D.Pos[i], a.D.Pos[j])), i, j));
                    }
                Console.WriteLine("  cạnh giãn > 2,5 lần: " + bad.Count(b => b.r > 2.5f) + " / " + bad.Count);
                foreach ((float r, int i, int j) in bad.OrderByDescending(b => b.r).Take(8)) Console.WriteLine($"  x{r:0.0}  {a.D.Pos[i]:0.000} {Skin(i)}  |  {a.D.Pos[j]:0.000} {Skin(j)}");
            }
            Sink(name, a, shots, world);
            Console.WriteLine("POP " + name + "|" + (worst * 1000f).ToString("0") + "|" + when.ToString("0.00") + "|" + bone + "|" + stretch.ToString("0.0") + "|" + stretchAt.ToString("0.00") + "|" + skin);
        }

        /// <summary>Kèm "pops": da chìm dưới mặt đất sâu nhất ở từng phần (mm @ giây), và ở giây "hold" (âm = hở khỏi đất).</summary>
        private static void Sink(string name, Actor a, List<Shot> shots, List<Vector3[]> world)
        {
            string[] parts = { "thân", "đầu", "chân", "đuôi" };
            int n = a.D.Pos.Length;
            var part = new int[n];
            for (int v = 0; v < n; v++)
            {
                string b = a.M.Order[a.M.Bone[4 * v]];
                part[v] = b.StartsWith("leg_") ? 2 : b.StartsWith("tail_") ? 3 : b.StartsWith("ear_") || b == "head" || b == "jaw" || b.StartsWith("soft_cheek") ? 1 : 0;
            }
            var deep = new float[4];
            var when = new float[4];
            var who = new string[4];
            var last = new float[4];
            int hold = shots.FindLastIndex(x => x.T <= a.Hold);
            for (int k = 0; k < world.Count; k++)
            {
                if (k == hold) for (int i = 0; i < 4; i++) last[i] = float.MinValue;
                for (int v = 0; v < n; v++)
                {
                    float d = -world[k][v].Y;
                    int i = part[v];
                    if (k == hold) last[i] = MathF.Max(last[i], d);
                    if (d <= deep[i]) continue;
                    deep[i] = d;
                    when[i] = shots[k].T;
                    who[i] = a.M.Order[a.M.Bone[4 * v]];
                }
            }
            if (Environment.GetEnvironmentVariable("DEEP") == "1" && hold >= 0)   // 10 đỉnh chìm sâu nhất lúc giữ dáng: chỗ nghỉ + trọng số
                foreach (int v in Enumerable.Range(0, n).OrderBy(i => world[hold][i].Y).Take(10))
                    Console.WriteLine($"  sâu {-world[hold][v].Y * 1000f:0} nghỉ {a.D.Pos[v] * 1000f:0} " + string.Join("+", Enumerable.Range(0, 4).Where(k => a.M.Weight[4 * v + k] > 0.02f).Select(k => a.M.Order[a.M.Bone[4 * v + k]] + a.M.Weight[4 * v + k].ToString("0.00"))));
            if (hold >= 0)   // từng phần cách đất bao nhiêu lúc giữ dáng (mm, âm = lún); da pha với chân (nách, háng) tách riêng
            {
                var gap = new SortedDictionary<string, float>();
                for (int v = 0; v < n; v++)
                {
                    string b = a.M.Order[a.M.Bone[4 * v]];
                    float leg = Enumerable.Range(0, 4).Where(k => a.M.Order[a.M.Bone[4 * v + k]].StartsWith("leg_")).Sum(k => a.M.Weight[4 * v + k]);
                    float torso = Enumerable.Range(0, 4).Where(k => a.M.Order[a.M.Bone[4 * v + k]] is "body" or "waist" or "chest" or "neck" or "soft_belly" or "soft_bust" or "soft_rump").Sum(k => a.M.Weight[4 * v + k]);
                    string key = leg > 0.12f && torso > 0.12f ? "nếp" : b.StartsWith("leg_") ? (b.EndsWith("_foot") || b.EndsWith("_hock") ? "bàn " : "đùi ") + b.Substring(4, 2) : part[v] != 0 ? null : b == "chest" || b == "soft_bust" ? "ngực" : b == "neck" ? null : "bụng";
                    if (key == null) continue;
                    gap[key] = MathF.Min(gap.TryGetValue(key, out float g) ? g : 9f, world[hold][v].Y);
                }
                Console.WriteLine("GAP " + name + "|" + string.Join("|", gap.Select(g => g.Key + " " + (g.Value * 1000f).ToString("0"))));
            }
            Console.WriteLine("SINK " + name + "|" + string.Join("|", Enumerable.Range(0, 4).Select(i => parts[i] + " " + (deep[i] * 1000f).ToString("0") + "@" + when[i].ToString("0.00") + " " + who[i] + " cuối " + (last[i] * 1000f).ToString("0"))));
        }

        // ---------------------------------------------------------------- xuất cảnh

        private static void Write(BinaryWriter w, params float[] v)
        {
            foreach (float x in v) w.Write(x);
        }

        /// <summary>`turn` = cả cảnh xoay thêm bao nhiêu độ (dải ảnh): lông ngả tính trong thế giới nên xoay theo.</summary>
        private static IEnumerable<object> PetMesh(BinaryWriter w, Actor a, Shot s, float[] model, float turn = 0f)
        {
            var spin = new Matrix4x4(model[0], model[4], model[8], 0f, model[1], model[5], model[9], 0f, model[2], model[6], model[10], 0f, 0f, 0f, 0f, 1f);
            Quaternion h = Quaternion.CreateFromRotationMatrix(spin) * s.Head;
            a.D.Props = new Dictionary<string, float[]>(a.D.Props) { ["_Close"] = new[] { s.Shut }, ["_EyeTurn"] = new[] { h.X, h.Y, h.Z, h.W } };   // chớp mắt, ngủ nhắm mắt như ModelLids
            if (s.Gaze != null)
            {
                a.D.Props["_EyeGaze"] = s.Gaze;
                a.D.Props["_EyeLids"] = s.Lids;
                if (a.EyeLook0 == null && a.D.Props.TryGetValue("_EyeLook", out float[] l0)) a.EyeLook0 = l0;
                if (a.EyeLook0 != null) a.D.Props["_EyeLook"] = new[] { MotionMath.Clamp(a.EyeLook0[0] * s.Pupil, 0.1f, 0.84f), a.EyeLook0[1], a.EyeLook0[2], a.EyeLook0[3] };
            }
            return PetPreviewProgram.Write(w, a.File, a.M, a.D, s.P, s.N, s.C, MotionMath.Rotate(MotionMath.Euler(0f, turn, 0f), s.Sway), model, s.HeadAt, s.WhiskL, s.WhiskR);
        }

        /// <summary>Hộp màu (nền ô bàn cờ, vật cản).</summary>
        private sealed class Blocks
        {
            private readonly List<float> _v = new List<float>();
            private readonly List<int> _i = new List<int>();

            public void Box(Vector3 c, Vector3 size, Vector3 color, float yaw = 0f, bool flat = false)
            {
                Quaternion q = MotionMath.Euler(0f, yaw, 0f);
                foreach (Vector3 n in flat ? new[] { Vector3.UnitY } : new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ })
                {
                    Vector3 u = MathF.Abs(n.Y) > 0.5f ? Vector3.UnitX : Vector3.UnitY, r = Vector3.Cross(u, n);
                    int b = _v.Count / 16;
                    foreach ((float x, float y) in new[] { (-1f, -1f), (-1f, 1f), (1f, 1f), (1f, -1f) })
                    {
                        Vector3 p = c + MotionMath.Rotate(q, (n + r * x + u * y) * size * 0.5f), nn = MotionMath.Rotate(q, n);
                        _v.AddRange(new[] { p.X, p.Y, p.Z, nn.X, nn.Y, nn.Z, color.X, color.Y, color.Z, 1f, 0f, 0f, 0f, 0f, 0f, 0f });
                    }
                    _i.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
                }
            }

            public object Write(BinaryWriter w)
            {
                long at = w.BaseStream.Position;
                foreach (float x in _v) w.Write(x);
                long ia = w.BaseStream.Position;
                foreach (int x in _i) w.Write(x);
                return new { name = "Blocks", at, verts = _v.Count / 16, cast = true, subs = new[] { new { mat = "Lit", at = ia, count = _i.Count } }, model = Identity };
            }
        }

        private static readonly float[] Identity = { 1f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 1f };

        private static float[] Place(Vector3 p, float yawDeg)
        {
            float y = yawDeg * MathF.PI / 180f, c = MathF.Cos(y), s = MathF.Sin(y);
            return new[] { c, 0f, s, p.X, 0f, 1f, 0f, p.Y, -s, 0f, c, p.Z, 0f, 0f, 0f, 1f };
        }

        private static object Look(float shadowRange, JObject f)
        {
            var globals = new Dictionary<string, float[]>();
            if (f["wind"] is JArray w) globals["_PawAIWind"] = w.Select(x => (float)x).ToArray();
            return new
            {
                toSun = new[] { -0.42f, 0.72f, -0.55f }, sun = new[] { 1.55f, 1.42f, 1.18f }, shadow = 0.6f, ambSky = new[] { 0.36f, 0.44f, 0.56f }, ambSide = new[] { 0.32f, 0.34f, 0.33f }, ambGround = new[] { 0.17f, 0.18f, 0.12f },
                fog = new[] { 0.36f, 0.47f, 0.42f }, fogStart = 100f, fogEnd = 200f, bloom = 0.35f, saturation = 8f, globals, mats = new { },
            };
        }

        private static readonly Vector3 TileA = new Vector3(0.17f, 0.24f, 0.13f), TileB = new Vector3(0.12f, 0.18f, 0.1f);

        /// <summary>Dải ảnh: mỗi thời điểm 1 ô, máy quay nhìn ngang hơi chúi; bé giữ nguyên hướng thật so với lúc đầu ("face" = góc quay thêm).</summary>
        private static void Strip(string outDir, string name, JObject scene, Actor a, List<Shot> shots)
        {
            JObject f = (JObject)scene["film"];
            int cols = (int?)scene["cols"] ?? shots.Count, rows = (shots.Count + cols - 1) / cols;
            float gx = (float?)scene["gap"] ?? 1.05f, gy = (float?)scene["row"] ?? 1.15f, face = (float?)scene["face"] ?? (float?)f["face"] ?? 90f;
            bool ground = (bool?)scene["ground"] ?? true;
            var list = new List<object>();
            using (var w = new BinaryWriter(File.Create(Path.Combine(outDir, name + ".bin"))))
            {
                var blocks = new Blocks();
                for (int k = 0; k < shots.Count; k++)
                {
                    int c = k % cols, r = k / cols;
                    var at = new Vector3((c - (cols - 1) / 2f) * gx, (rows - 1 - r) * gy, 0f);
                    list.AddRange(PetMesh(w, a, shots[k], Place(at, face + shots[k].Yaw), face));
                    if (ground) blocks.Box(at + new Vector3(0f, -0.02f, 0f), new Vector3(gx * 0.96f, 0.04f, 0.9f), k % 2 == 0 ? TileA : TileB);
                    foreach (JToken s in f["solids"] as JArray ?? new JArray()) SolidBox(blocks, s, at, face);
                }
                list.Add(blocks.Write(w));
            }
            float wide = cols * gx, tall = rows * gy, dist = 14f, midY = (rows - 1) * gy * 0.5f + 0.42f + ((float?)scene["lift"] ?? 0f);
            Save(outDir, name, list, Look(0f, f), new[] { 0f, midY, 0f }, MathF.Max(wide, tall) * 0.7f,
                 new[] { 0f, midY + ((float?)scene["up"] ?? 2.6f), -dist }, new[] { 0f, midY, 0f }, 2f * MathF.Atan(tall * 0.5f / dist) * 180f / MathF.PI);
            Console.WriteLine(name + ": " + shots.Count + " thời điểm, khung " + (wide / tall).ToString("0.00"));
        }

        private static void SolidBox(Blocks b, JToken s, Vector3 at, float yaw)
        {
            var c = new Vector3((float)s["at"][0], (float)s["at"][1], (float)s["at"][2]);
            var z = new Vector3((float)s["size"][0], (float)s["size"][1], (float)s["size"][2]);
            b.Box(at + MotionMath.Rotate(MotionMath.Euler(0f, yaw, 0f), c), z, new Vector3(0.45f, 0.3f, 0.18f), yaw + ((float?)s["yaw"] ?? 0f));
        }

        /// <summary>Phim: mỗi khung 1 cảnh tên_0000; nền bàn cờ đứng yên (thấy rõ chân trượt hay không), máy quay trượt theo bé.</summary>
        private static void Movie(string outDir, string name, JObject scene, Actor a, List<Shot> shots)
        {
            JObject f = (JObject)scene["film"];
            Vector3 lo = shots.Aggregate(shots[0].Pos, (m, s) => Vector3.Min(m, s.Pos)), hi = shots.Aggregate(shots[0].Pos, (m, s) => Vector3.Max(m, s.Pos));
            float tall = (float?)scene["tall"] ?? 1.3f, dist = 9f, midY = (float?)scene["mid"] ?? 0.42f;
            JArray cam = scene["cam"] as JArray;   // hướng máy: [quanh Y, cao]
            float az = cam != null ? (float)cam[0] * MathF.PI / 180f : 0f, el = cam != null ? (float)cam[1] : 2.4f;
            Vector3 eye0 = new Vector3(MathF.Sin(az), 0f, -MathF.Cos(az)) * dist + new Vector3(0f, el, 0f);
            bool follow = (bool?)scene["follow"] ?? true;
            for (int k = 0; k < shots.Count; k++)
            {
                Shot s = shots[k];
                string part = name + "_" + k.ToString("0000");
                var list = new List<object>();
                using (var w = new BinaryWriter(File.Create(Path.Combine(outDir, part + ".bin"))))
                {
                    list.AddRange(PetMesh(w, a, s, Place(s.Pos, s.Yaw)));
                    var blocks = new Blocks();
                    const float tile = 0.25f;
                    for (int x = (int)MathF.Floor((lo.X - 2f) / tile); x < (hi.X + 2f) / tile; x++)
                        for (int z = (int)MathF.Floor((lo.Z - 2.5f) / tile); z < (hi.Z + 2.5f) / tile; z++)
                            blocks.Box(new Vector3((x + 0.5f) * tile, -0.02f, (z + 0.5f) * tile), new Vector3(tile, 0.04f, tile), ((x + z) & 1) == 0 ? TileA : TileB, 0f, true);   // chỉ mặt trên: thành gạch không đổ bóng sọc
                    foreach (JToken o in f["solids"] as JArray ?? new JArray()) SolidBox(blocks, o, Vector3.Zero, 0f);
                    list.Add(blocks.Write(w));
                }
                Vector3 mid = follow ? s.Pos : (lo + hi) * 0.5f;
                Save(outDir, part, list, Look(0f, f), new[] { mid.X, 0.4f, mid.Z }, 2.2f, new[] { mid.X + eye0.X, midY + eye0.Y, mid.Z + eye0.Z }, new[] { mid.X, midY, mid.Z },
                     2f * MathF.Atan(tall * 0.5f / dist) * 180f / MathF.PI, s.T);
            }
            Console.WriteLine(name + ": " + shots.Count + " khung hình");
        }

        private static void Save(string outDir, string name, List<object> meshes, object look, float[] shadowCenter, float shadowRange, float[] eye, float[] target, float fov, float time = 1f)
        {
            var json = new Dictionary<string, object>
            {
                ["look"] = look, ["far"] = 60f, ["time"] = time, ["shadowCenter"] = shadowCenter, ["shadowRange"] = shadowRange, ["actors"] = new object[0], ["meshes"] = meshes,
                ["cams"] = new Dictionary<string, object> { ["main"] = new { eye, look = target, fov } },
            };
            File.WriteAllText(Path.Combine(outDir, name + ".json"), JsonConvert.SerializeObject(json));
        }
    }
}
