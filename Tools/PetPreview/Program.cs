using System;
using System.Collections.Generic;
using System.Globalization;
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
    /// Dựng cảnh "dàn mèo" cho Tools/TowerPreview/engine.js: PetPreview [thư mục lưới của dump.py] [thư mục ra] [file cảnh .json].
    /// File cảnh: { "name": "dna", "cols": 6, "view": "front|side|face", "pets": [ { "model": "Cat_Teen", "dna": { "Variant": 1, ... } hoặc mã "PF-...", "seed": 5, "cute": 0.3, "cool": 0.7, "close": 0, "old": false } ] }
    /// "old": true = cách tô trước 24/12 (1 màu lông, chưa có ảnh vùng).
    /// </summary>
    public static class PetPreviewProgram
    {
        internal sealed class Model
        {
            public Vector3[] Pos, Nrm;
            public Vector2[] Uv;
            public ModelMorph.Zone[] Zones;
            public float[] Leg, ChestW;
            public int[] Tris;
            public Dictionary<string, Vector3> Bones;
            public MorphAnchors Anchors;
            public Quaternion FaceRest;
            public string[] Order;                       // xương, cha trước con
            public Dictionary<string, string> Parents;
            public int[] Bone;                           // 4 xương + 4 trọng số mỗi đỉnh
            public float[] Weight;
        }

        /// <summary>Lưới đã nắn theo DNA + phong cách (dáng nghỉ), xương đã dời theo, thông số shader.</summary>
        internal sealed class Dressed
        {
            public Vector3[] Pos, Nrm;
            public Dictionary<string, Vector3> Bones;
            public Dictionary<string, float[]> Props;
            public Dictionary<string, string> Texs;
            public CoatProps.RestFrame Rest;
            public float Hip;
            public FurCoat Fur;                          // null = không mọc lông ("fur": 0)
            public int Shells;
            public Whiskers Whisk;                       // null = không mọc râu ("whiskers": 0)

            public void Grow(float big)                  // Child dùng model Baby phóng to
            {
                for (int i = 0; i < Pos.Length; i++) Pos[i] *= big;
                foreach (string b in Bones.Keys.ToList()) Bones[b] *= big;
                if (Whisk == null) return;
                for (int i = 0; i < Whisk.Pos.Length; i++)
                {
                    Whisk.Pos[i] *= big;
                    Whisk.Width[i] *= big;
                    Whisk.Tag[i].Z *= big;
                }
                Whisk.TipL *= big;
                Whisk.TipR *= big;
                Whisk.Reach *= big;
            }
        }

        /// <summary>Biến môi trường OLD_RIG=1: giữ khớp chân cũ của FBX (trước 24/12) để so trước / sau.</summary>
        private static readonly bool OldRig = Environment.GetEnvironmentVariable("OLD_RIG") == "1";

        private static readonly Dictionary<string, Model> Cache = new Dictionary<string, Model>();

        private static int Main(string[] args)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            string meshes = args[0], outDir = args[1];
            Directory.CreateDirectory(outDir);
            WriteStrands(outDir);
            foreach (string file in args.Skip(2))
            {
                JObject scene = JObject.Parse(File.ReadAllText(file));
                if (scene["gait"] != null) Gait.Measure(meshes, scene);
                else if (scene["shake"] != null) Shake.Measure(meshes, scene);
                else if (scene["film"] != null) Film.Shoot(meshes, outDir, scene);
                else Scene(meshes, outDir, scene);
            }
            return 0;
        }

        internal static Model Load(string dir, string name)
        {
            if (Cache.TryGetValue(name, out Model m)) return m;
            JObject o = JObject.Parse(File.ReadAllText(Path.Combine(dir, name + ".json")));
            float[][] v = o["verts"].ToObject<float[][]>();
            m = new Model
            {
                Pos = v.Select(a => new Vector3(a[0], a[1], a[2])).ToArray(),
                Nrm = v.Select(a => new Vector3(a[3], a[4], a[5])).ToArray(),
                Uv = v.Select(a => new Vector2(a[6], a[7])).ToArray(),
                Zones = v.Select(a => new ModelMorph.Zone { Head = a[8], Ear0 = a[9], Ear1 = a[10], Tail = a[11] }).ToArray(),
                Leg = v.Select(a => a[12]).ToArray(),
                ChestW = v.Select(a => a[13]).ToArray(),
                Tris = o["tris"].ToObject<int[]>(),
                Bones = o["bones"].ToObject<Dictionary<string, float[]>>().ToDictionary(k => k.Key, k => new Vector3(k.Value[0], k.Value[1], k.Value[2])),
            };
            // Blender thuận tay phải → Unity tay trái; rồi sửa mảng lộn mặt như Editor/PetModelPostprocessor
            for (int t = 0; t < m.Tris.Length; t += 3) (m.Tris[t + 1], m.Tris[t + 2]) = (m.Tris[t + 2], m.Tris[t + 1]);
            int flipped = MeshWinding.Sound(m.Pos, m.Tris, m.Nrm) ? 0 : MeshWinding.Repair(m.Pos, m.Tris);
            if (flipped > 0)
            {
                MeshWinding.FixNormals(m.Pos, m.Tris, m.Nrm);
                Console.WriteLine(name + ": lật lại " + flipped + " / " + m.Tris.Length / 3 + " mặt quay vào trong");
            }
            string lids = Path.Combine("Assets/PawAI/Resources/Pets/Lids", name + ".txt");
            EyeLidData d = EyeLidData.Parse(File.ReadAllText(lids), out string err) ?? throw new Exception(name + ": " + err);
            Vector3 B(string b) => m.Bones[b];
            m.Anchors = new MorphAnchors
            {
                Eyes = d.Eyes.OrderBy(e => e.Center.X).Select(e => new MorphAnchors.Eye { Center = e.Center, Normal = e.Normal, Up = e.Up, A = e.A, B = e.B }).ToArray(),
                Neck = B("neck"), Chest = B("chest"),
                Ear0 = B("ear_l"), Ear0Tip = B("ear_l_tip"), Ear1 = B("ear_r"), Ear1Tip = B("ear_r_tip"),
                Tail = Enumerable.Range(0, 6).Select(i => B("tail_" + i)).Append(B("socket_tail_tip")).ToArray(),
            };
            m.Anchors.FindNose(m.Pos);
            m.Anchors.FindEars(m.Pos, m.Zones);
            m.FaceRest = HeadAim.FaceRest(d);
            m.Order = o["order"].ToObject<string[]>();
            m.Parents = o["parents"].ToObject<Dictionary<string, string>>();
            float[][] skin = o["skin"].ToObject<float[][]>();
            m.Bone = skin.SelectMany(a => a.Take(4).Select(x => (int)x)).ToArray();
            m.Weight = skin.SelectMany(a => a.Skip(4)).ToArray();
            // dọn trọng số đuôi như lúc Unity nhập model (Editor/PetModelPostprocessor)
            int At(string b) => Array.IndexOf(m.Order, b);
            TailSkin.Tidy(m.Pos, m.Bone, m.Weight, Enumerable.Range(0, 6).Select(i => At("tail_" + i)).ToArray(), m.Anchors.Tail, At("body"));
            TailSkin.Fins(m.Pos, m.Tris, m.Bone, m.Weight, Enumerable.Range(0, 6).Select(i => At("tail_" + i)).ToArray(), m.Anchors.Tail);
            if (!OldRig)
            {
                var legs = new List<LegRig.Leg>();
                foreach (string l in new[] { "leg_fl", "leg_fr", "leg_bl", "leg_br" })
                    legs.Add(new LegRig.Leg
                    {
                        Front = l[4] == 'f', Upper = At(l), Lower = At(l + "_lower"), Hock = At(l + "_hock"), Foot = At(l + "_foot"),
                        UpperAt = B(l), LowerAt = B(l + "_lower"), HockAt = l[4] == 'f' ? default : B(l + "_hock"), FootAt = B(l + "_foot"),
                    });
                LegRig.Refit(m.Pos, m.Bone, m.Weight, legs);
                if (Environment.GetEnvironmentVariable("NO_HEAD") != "1")
                    foreach (KeyValuePair<string, Vector3> k in HeadRig.Refit(m.Pos, m.Tris, m.Bone, m.Weight, m.Order, n => m.Bones.TryGetValue(n, out Vector3 q) ? q : (Vector3?)null,
                                                                             d.Eyes[0].Center, d.Eyes[1].Center, d.Eyes[0].Normal + d.Eyes[1].Normal))
                        m.Bones[k.Key] = k.Value;
                if (Environment.GetEnvironmentVariable("NO_SMOOTH") != "1") SkinSmooth.Relax(m.Pos, m.Tris, m.Bone, m.Weight, m.Order);
                foreach (LegRig.Leg l in legs)
                {
                    m.Bones[m.Order[l.Lower]] = l.LowerAt;
                    m.Bones[m.Order[l.Foot]] = l.FootAt;
                    if (l.Hock >= 0) m.Bones[m.Order[l.Hock]] = l.HockAt;
                }
            }
            if (!OldRig)   // da thịt mềm: thêm xương như lúc game dựng bé (CoatDress)
            {
                int[] bone = m.Bone;
                foreach (SoftFlesh.Bone b in SoftFlesh.Add(m.Pos, bone, m.Weight, m.Order, n => m.Bones.TryGetValue(n, out Vector3 v3) ? v3 : (Vector3?)null))
                {
                    m.Order = m.Order.Append(b.Name).ToArray();
                    m.Parents[b.Name] = b.Host;
                    m.Bones[b.Name] = b.At;
                }
            }
            // vùng đầu / tai / đuôi / chân đọc từ trọng số cuối cùng, như CoatDress.Zones và việc co giãn xương trong game
            if (!OldRig)
            {
                for (int v0 = 0; v0 < m.Pos.Length; v0++)
                {
                    var zn = new ModelMorph.Zone();
                    float lg = 0f, ch = 0f;
                    for (int k = 0; k < 4; k++)
                    {
                        float w = m.Weight[4 * v0 + k];
                        if (w <= 0f) continue;
                        string b = m.Order[m.Bone[4 * v0 + k]];
                        b = SoftFlesh.HostOf(b) ?? b;
                        if (b == "head" || b == "jaw") zn.Head += w;
                        else if (b.StartsWith("ear_l", StringComparison.Ordinal)) { zn.Ear0 += w; zn.Head += w; }
                        else if (b.StartsWith("ear_r", StringComparison.Ordinal)) { zn.Ear1 += w; zn.Head += w; }
                        else if (b.StartsWith("tail_", StringComparison.Ordinal)) zn.Tail += w;
                        else if (b.StartsWith("leg_", StringComparison.Ordinal)) lg += w;
                        if (b == "chest" || b == "neck" || b.StartsWith("leg_f", StringComparison.Ordinal)) ch += w;
                    }
                    m.Zones[v0] = zn;
                    m.Leg[v0] = lg;
                    m.ChestW[v0] = ch;
                }
                m.Anchors.Neck = B("neck");
                m.Anchors.Chest = B("chest");
                (m.Anchors.Ear0, m.Anchors.Ear0Tip, m.Anchors.Ear1, m.Anchors.Ear1Tip) = (B("ear_l"), B("ear_l_tip"), B("ear_r"), B("ear_r_tip"));
                m.Anchors.FindEars(m.Pos, m.Zones);
            }
            // PET_FIXED=<thư mục>: ghi lưới + trọng số đúng như trong game (sau mọi bước sửa lúc nhập) để soát lỗi
            if (Environment.GetEnvironmentVariable("PET_FIXED") is string fixedDir && fixedDir.Length > 0)
                File.WriteAllText(Path.Combine(fixedDir, name + ".json"), Newtonsoft.Json.JsonConvert.SerializeObject(new
                {
                    pos = m.Pos.SelectMany(q => new[] { q.X, q.Y, q.Z }), nrm = m.Nrm.SelectMany(q => new[] { q.X, q.Y, q.Z }), tris = m.Tris, bone = m.Bone,
                    weight = m.Weight, order = m.Order, parents = m.Parents, bones = m.Bones.ToDictionary(k => k.Key, k => new[] { k.Value.X, k.Value.Y, k.Value.Z }),
                }));
            return Cache[name] = m;
        }

        private static PetDna DnaOf(JToken t, int seed)
        {
            if (t != null && t.Type == JTokenType.String) return DnaCodec.Decode((string)t);
            PetDna d = DnaGenerator.Random(new SeededRandom((ulong)seed * 7919UL + 3UL), 1, Species.Cat);
            if (t is JObject o)
                foreach (JProperty p in o.Properties())
                {
                    var f = typeof(PetDna).GetField(p.Name) ?? throw new Exception("gene lạ " + p.Name);
                    f.SetValue(d, f.FieldType.IsEnum ? Enum.ToObject(f.FieldType, (int)p.Value) : (object)(int)p.Value);
                }
            d.Validate();
            return d;
        }

        private static float Lin(float c) => c <= 0.04045f ? c / 12.92f : MathF.Pow((c + 0.055f) / 1.055f, 2.4f);

        /// <summary>Nắn lưới + dời xương theo DNA, giai đoạn, phong cách (khoá "dna", "seed", "child", "cute", "cool", "fat", "fit", "old", "close" của `p`).</summary>
        internal static Dressed Dress(Model m, string file, JObject p, int seed = 1)
        {
            PetDna dna = DnaOf(p["dna"], (int?)p["seed"] ?? seed);
            EvolutionStage stage = p["child"] != null ? EvolutionStage.Child : ModelCatalog.StageOf(file, EvolutionStage.Teen);
            AdultForm form = ModelCatalog.Forms.FirstOrDefault(f => file.EndsWith("_" + f, StringComparison.Ordinal));
            var style = new PetStyle((float?)p["cute"] ?? 0.3f, (float?)p["cool"] ?? 0.2f);
            float fat = (float?)p["fat"] ?? 0f, fit = (float?)p["fit"] ?? 0f;
            bool old = (bool?)p["old"] ?? false;
            CoatLook look = CoatLook.For(dna, stage, form, style);
            MorphLook morph = MorphLook.For(dna, stage, form, style);
            var z = new Dressed { Pos = (Vector3[])m.Pos.Clone(), Nrm = (Vector3[])m.Nrm.Clone(), Rest = CoatProps.RestFrame.Measure(m.Pos, file) };
            if (!old)
            {
                ModelMorph.Apply(z.Pos, z.Nrm, m.Zones, m.Anchors, morph);
                ModelMorph.SmoothFold(m.Pos, z.Pos, z.Nrm, m.Tris, m.Zones, m.Anchors, morph);
            }
            z.Shells = old ? 0 : (int?)p["fur"] ?? 8;
            if (z.Shells > 0)
                z.Fur = FurCoat.Grow(z.Pos, z.Nrm, m.Uv, m.Tris, m.Bone, m.Weight, m.Order, m.Anchors, morph, (float?)p["fluff"] ?? FurCoat.FluffOf(dna, stage, style));
            if ((bool?)p["whiskers"] ?? !old)
                z.Whisk = Whiskers.Grow(z.Pos, m.Tris, m.Anchors, ModelMorph.Point(m.Anchors.Nose, new ModelMorph.Zone { Head = 1f }, m.Anchors, morph), WhiskerLook.For(stage, form, style));
            // cỡ đầu / chân / ngực / mập = co giãn xương của ModelDress.Shape
            float head = old ? 1f : morph.Head, leg = old ? 1f : morph.Leg;
            float girth = old ? 1f : morph.Girth * (1f + 0.22f * fat - 0.05f * fit) + (stage == EvolutionStage.Child ? 0.06f : 0f);
            float chest = old ? 1f : morph.Chest * (1f + 0.08f * fit);
            Vector3 hb = m.Bones["head"];
            float hip = z.Hip = (m.Bones["leg_fl"].Y + m.Bones["leg_bl"].Y) * 0.5f;
            Vector3 Shape(Vector3 b, float legW, float chestW, float tailW, float headW)
            {
                Vector3 q = hb + (b - hb) * head;
                float g = girth * (1f + (chest - 1f) * chestW * (1f - legW));
                b.X *= 1f + (g - 1f) * (1f - tailW);
                b.Y = b.Y < hip ? b.Y * leg : b.Y + hip * (leg - 1f);
                q.Y += hip * (leg - 1f);
                return Vector3.Lerp(b, q, headW);
            }
            for (int i = 0; i < z.Pos.Length; i++) z.Pos[i] = Shape(z.Pos[i], m.Leg[i], m.ChestW[i], m.Zones[i].Tail, m.Zones[i].Head);
            if (z.Whisk != null)   // râu là con của xương đầu: to nhỏ theo đầu
            {
                for (int i = 0; i < z.Whisk.Pos.Length; i++)
                {
                    z.Whisk.Pos[i] = Shape(z.Whisk.Pos[i], 0f, 0f, 0f, 1f);
                    z.Whisk.Width[i] *= head;
                    z.Whisk.Tag[i].Z *= head;
                }
                z.Whisk.TipL = Shape(z.Whisk.TipL, 0f, 0f, 0f, 1f);
                z.Whisk.TipR = Shape(z.Whisk.TipR, 0f, 0f, 0f, 1f);
                z.Whisk.Reach *= head;
            }
            z.Bones = m.Bones.ToDictionary(k => k.Key, k =>
            {
                string n = k.Key;
                bool h = n == "head" || n == "jaw" || n.StartsWith("ear_", StringComparison.Ordinal) || n == "socket_mouth" || n == "socket_head_top" || SoftFlesh.HostOf(n) == "head";
                return Shape(k.Value, n.StartsWith("leg_", StringComparison.Ordinal) ? 1f : 0f, n == "chest" ? 1f : 0f, n.StartsWith("tail_", StringComparison.Ordinal) ? 1f : 0f, h ? 1f : 0f);
            });
            z.Props = new Dictionary<string, float[]> { ["_TintAmount"] = new[] { 1f }, ["_GlowFromTex"] = new[] { form != AdultForm.None && form != AdultForm.Steel ? 1.6f : 0f }, ["_Close"] = new[] { (float?)p["close"] ?? 0f } };
            if (old)
            {
                PetColor c = PetColor.Hex(BlueprintBuilder.For(dna, EvolutionStage.Teen, AdultForm.None).Color(ColorSlot.Main));
                float mix = ModelCatalog.ElementFurMix(stage, form);
                if (mix > 0f) c = PetColor.Lerp(c, PetColor.Hex(BlueprintBuilder.GlowOf(form, "#FFFFFF")), mix);
                z.Props["_FurColor"] = new[] { Lin(c.R), Lin(c.G), Lin(c.B), 1f };
            }
            else
                foreach (CoatProps.Item it in CoatProps.For(look, m.Anchors, z.Rest).Items)
                    z.Props[it.Name] = it.IsFloat ? new[] { it.Value.X } : it.IsColor ? new[] { Lin(it.Value.X), Lin(it.Value.Y), Lin(it.Value.Z), it.Value.W } : new[] { it.Value.X, it.Value.Y, it.Value.Z, it.Value.W };
            z.Texs = new Dictionary<string, string> { ["_BaseMap"] = "file:ModelTextures/" + file + "_Albedo.jpg", ["_CoatMap"] = "file:ModelTextures/" + file + "_Coat.png", ["_MarkMap"] = "file:ModelTextures/" + file + "_Mark.png" };
            return z;
        }

        /// <summary>Ghi lưới 1 bé (vị trí, pháp tuyến, chiều chải + dài lông, uv, toạ độ nghỉ) rồi trả mục "meshes": da + các lớp vỏ lông.</summary>
        internal static IEnumerable<object> Write(BinaryWriter w, string file, Model m, Dressed z, Vector3[] pos, Vector3[] nrm, Vector3[] comb, Vector3 sway, float[] model, Matrix4x4? head = null, Vector3 whiskL = default, Vector3 whiskR = default)
        {
            long at = w.BaseStream.Position;
            for (int i = 0; i < pos.Length; i++)
            {
                Vector4 r = z.Rest.Of(m.Pos[i]);
                Vector3 c = comb != null ? comb[i] : default;
                foreach (float x in new[] { pos[i].X, pos[i].Y, pos[i].Z, nrm[i].X, nrm[i].Y, nrm[i].Z, c.X, c.Y, c.Z, z.Fur?.Length[i] ?? 0f, m.Uv[i].X, m.Uv[i].Y, r.X, r.Y, r.Z, r.W }) w.Write(x);
            }
            long ia = w.BaseStream.Position;
            foreach (int t in m.Tris) w.Write(t);
            yield return new { name = file, at, verts = pos.Length, cast = true, subs = new[] { new { mat = "Skin", at = ia, count = m.Tris.Length } }, props = z.Props, texs = z.Texs, model };
            for (int k = 1; z.Fur != null && k <= z.Shells; k++)
            {
                var props = new Dictionary<string, float[]>(z.Props) { ["_Shell"] = new[] { k / (float)z.Shells }, ["_FurTile"] = new[] { z.Fur.Tile }, ["_FurSway"] = new[] { sway.X, sway.Y, sway.Z, 0f } };
                yield return new { name = file, at, verts = pos.Length, cast = false, subs = new[] { new { mat = "Fur", at = ia, count = m.Tris.Length } }, props, texs = z.Texs, model };
            }
            if (z.Whisk != null && head != null) yield return Whisk(w, file, z.Whisk, head.Value, whiskL, whiskR, model);
        }

        /// <summary>Râu (PawAI/ModelWhisker): cứng theo xương đầu (`head` = dáng nghỉ → dáng lúc này), lệch ngọn tính trong hệ trục mặt lúc nghỉ.</summary>
        private static object Whisk(BinaryWriter w, string file, Whiskers k, Matrix4x4 head, Vector3 left, Vector3 right, float[] model)
        {
            long at = w.BaseStream.Position;
            for (int i = 0; i < k.Pos.Length; i++)
            {
                Vector3 p = Vector3.Transform(k.Pos[i], head), n = Vector3.Normalize(Vector3.TransformNormal(k.Dir[i], head));
                foreach (float x in new[] { p.X, p.Y, p.Z, n.X, n.Y, n.Z, 0f, 0f, 0f, k.Width[i], k.U[i].X, k.U[i].Y, k.Tag[i].X, k.Tag[i].Y, k.Tag[i].Z, k.Tag[i].W }) w.Write(x);
            }
            long ia = w.BaseStream.Position;
            foreach (int t in k.Tris) w.Write(t);
            Vector3 l = Vector3.TransformNormal(left, head), r = Vector3.TransformNormal(right, head);
            return new { name = file + "_rau", at, verts = k.Pos.Length, cast = false, subs = new[] { new { mat = "Whisker", at = ia, count = k.Tris.Length } },
                         props = new Dictionary<string, float[]> { ["_SwayL"] = new[] { l.X, l.Y, l.Z, 0f }, ["_SwayR"] = new[] { r.X, r.Y, r.Z, 0f }, ["_Floor"] = new[] { model[7] } }, texs = new Dictionary<string, string>(), model };
        }

        /// <summary>Ảnh sợi lông dựng bằng code (FurCoat.Strands) cho engine.js.</summary>
        internal static void WriteStrands(string outDir)
        {
            using (var w = new BinaryWriter(File.Create(Path.Combine(outDir, "tex_FurNoise.bin"))))
            {
                w.Write(256);
                w.Write(256);
                w.Write(FurCoat.Strands());
            }
        }

        /// <summary>Ánh nhìn đứng yên cho ảnh tĩnh: đúng công thức của EyeGaze.</summary>
        internal static void Eyes(Dictionary<string, float[]> props, float yaw, float pitch, float light, float happy, float tired, float alert)
        {
            var g = new EyeGaze(1) { Light = light, Happy = happy, Tired = tired, Alert = alert };
            for (int i = 0; i < 300; i++) g.Step(1f / 60f);
            Vector2 a = EyeGaze.Offset(0, yaw, pitch, 0.3f), b = EyeGaze.Offset(1, yaw, pitch, 0.3f);
            props["_EyeGaze"] = new[] { a.X, a.Y, b.X, b.Y };
            props["_EyeLids"] = new[] { g.UpperLid, g.LowerLid, 0f, 0f };
            if (props.TryGetValue("_EyeLook", out float[] l)) props["_EyeLook"] = new[] { MotionMath.Clamp(l[0] * g.Pupil, 0.1f, 0.84f), l[1], l[2], l[3] };
        }

        private static void Scene(string meshDir, string outDir, JObject scene)
        {
            string name = (string)scene["name"];
            int cols = (int?)scene["cols"] ?? 6;
            string view = (string)scene["view"] ?? "front";
            bool night = (bool?)scene["night"] ?? false;
            float gapX = (float?)scene["gap"] ?? (view == "face" ? 0.52f : 0.95f), gapY = (float?)scene["row"] ?? (view == "face" ? 0.56f : 1.12f);
            var pets = (JArray)scene["pets"];
            int rows = (pets.Count + cols - 1) / cols;
            var list = new List<object>();
            using (var w = new BinaryWriter(File.Create(Path.Combine(outDir, name + ".bin"))))
                for (int k = 0; k < pets.Count; k++)
                {
                    JObject p = (JObject)pets[k];
                    string file = (string)p["model"] ?? "Cat_Teen";
                    Model m = Load(meshDir, file);
                    Dressed z = Dress(m, file, p, k + 1);
                    Vector3[] pos = z.Pos, nrm = z.Nrm, comb = z.Fur?.Comb;
                    // đứng yên: đầu quay thẳng lại như game (FaceRest)
                    Quaternion back = Quaternion.Inverse(m.FaceRest);
                    Vector3 hb = m.Bones["head"], hz = z.Bones["head"];
                    for (int i = 0; i < pos.Length; i++)
                    {
                        float h = m.Zones[i].Head;
                        pos[i] = Vector3.Lerp(pos[i], hz + Vector3.Transform(pos[i] - hz, back), h);
                        nrm[i] = Vector3.Normalize(Vector3.Lerp(nrm[i], Vector3.Transform(nrm[i], back), h));
                        if (comb != null) comb[i] = Vector3.Lerp(comb[i], Vector3.Transform(comb[i], back), h);
                    }
                    // đứng xoay 3/4 về phía máy (máy nhìn từ −Z)
                    float yaw = ((float?)p["yaw"] ?? (view == "side" ? 90f : view == "face" ? 180f : 145f)) * MathF.PI / 180f, cs = MathF.Cos(yaw), sn = MathF.Sin(yaw);
                    Quaternion turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw) * back;
                    z.Props["_EyeTurn"] = new[] { turn.X, turn.Y, turn.Z, turn.W };
                    // mắt: mặc định nhìn vào máy; "look": [ngang, dọc] độ = nhìn chỗ khác; "happy", "tired", "alert" như trong game
                    float high = (float?)scene["high"] ?? (view == "face" ? 1.6f : 13f), wide0 = (yaw * 180f / MathF.PI - 180f);
                    JArray to = p["look"] as JArray;
                    Eyes(z.Props, to != null ? (float)to[0] : MotionMath.Clamp(BodyTrack.Wrap(-wide0), -EyeGaze.MaxYaw, EyeGaze.MaxYaw), to != null ? (float)to[1] : MathF.Min(high, EyeGaze.MaxUp),
                         night ? 0.1f : 0.8f, (float?)p["happy"] ?? 0f, (float?)p["tired"] ?? 0f, (float?)p["alert"] ?? 0f);
                    int col = k % cols, row = k / cols;
                    float px = (col - (cols - 1) / 2f) * gapX, py = (rows - 1 - row) * gapY - (view == "face" ? hb.Y + 0.09f : 0f);
                    float ox = 0f, oz = 0f;
                    if (scene["at"] is JArray at)   // soi 1 điểm của model (toạ độ lúc nghỉ, m)
                    {
                        float ax = (float)at[0], az = (float)at[2];
                        ox = -(cs * ax + sn * az); oz = -(-sn * ax + cs * az); py -= (float)at[1];
                    }
                    else if (view == "face") { ox = -(cs * hb.X + sn * hb.Z); oz = -(-sn * hb.X + cs * hb.Z); }
                    list.AddRange(Write(w, file, m, z, pos, nrm, comb, default, new[] { cs, 0f, sn, px + ox, 0f, 1f, 0f, py, -sn, 0f, cs, oz, 0f, 0f, 0f, 1f },
                                        Matrix4x4.CreateTranslation(-hz) * Matrix4x4.CreateFromQuaternion(back) * Matrix4x4.CreateTranslation(hz)));
                    if ((bool?)scene["log"] ?? false) {
                        PetDna dna = DnaOf(p["dna"], (int?)p["seed"] ?? k + 1);
                        Console.WriteLine(k + " " + DnaCodec.Encode(dna) + " " + dna);
                    }
                }
            float wide = cols * gapX, tall = rows * gapY, dist = 14f;
            float fov = 2f * MathF.Atan(tall * 0.5f / dist) * 180f / MathF.PI, midY = (rows - 1) * gapY * 0.5f + (scene["at"] != null ? 0f : view == "face" ? 0.02f : 0.47f);
            var json = new Dictionary<string, object>
            {
                // nắng vườn buổi sáng (DayNightView): nắng ấm xiên, trời xanh dịu
                ["look"] = new
                {
                    toSun = new[] { -0.42f, 0.72f, -0.55f }, sun = night ? new[] { 0.3f, 0.36f, 0.52f } : new[] { 1.55f, 1.42f, 1.18f }, shadow = 0.6f, ambSky = night ? new[] { 0.17f, 0.2f, 0.33f } : new[] { 0.36f, 0.44f, 0.56f }, ambSide = night ? new[] { 0.13f, 0.14f, 0.22f } : new[] { 0.32f, 0.34f, 0.33f }, ambGround = new[] { 0.17f, 0.18f, 0.12f },
                    fog = new[] { 0.36f, 0.47f, 0.42f }, fogStart = 100f, fogEnd = 200f, bloom = 0.35f, saturation = 8f, globals = new Dictionary<string, object> { ["_PawAIWind"] = scene["wind"] ?? new JArray(0f, 0f, 0f, 0f) }, mats = new { },
                },
                ["far"] = 60f, ["time"] = 1f, ["shadowCenter"] = new[] { 0f, midY, 0f }, ["shadowRange"] = MathF.Max(wide, tall) * 0.7f, ["actors"] = new object[0], ["meshes"] = list,
                ["cams"] = new Dictionary<string, object> { ["main"] = new { eye = scene["high"] != null ? new[] { 0f, midY + dist * MathF.Sin((float)scene["high"] * MathF.PI / 180f), -dist * MathF.Cos((float)scene["high"] * MathF.PI / 180f) } : new[] { 0f, midY + (view == "face" ? 0.4f : 3.2f), -dist }, look = new[] { 0f, midY, 0f }, fov } },
            };
            File.WriteAllText(Path.Combine(outDir, name + ".json"), JsonConvert.SerializeObject(json));
            Console.WriteLine(name + ": " + pets.Count + " bé, khung " + (wide / tall).ToString("0.00"));
        }
    }
}
