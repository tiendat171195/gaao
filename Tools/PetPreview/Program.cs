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
        private sealed class Model
        {
            public Vector3[] Pos, Nrm;
            public Vector2[] Uv;
            public ModelMorph.Zone[] Zones;
            public float[] Leg, ChestW;
            public int[] Tris;
            public Dictionary<string, Vector3> Bones;
            public MorphAnchors Anchors;
            public Quaternion FaceRest;
        }

        private static readonly Dictionary<string, Model> Cache = new Dictionary<string, Model>();

        private static int Main(string[] args)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            string meshes = args[0], outDir = args[1];
            Directory.CreateDirectory(outDir);
            foreach (string file in args.Skip(2)) Scene(meshes, outDir, JObject.Parse(File.ReadAllText(file)));
            return 0;
        }

        private static Model Load(string dir, string name)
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
            int flipped = MeshWinding.Repair(m.Pos, m.Tris);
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
            m.FaceRest = HeadAim.FaceRest(d);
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

        private static void Scene(string meshDir, string outDir, JObject scene)
        {
            string name = (string)scene["name"];
            int cols = (int?)scene["cols"] ?? 6;
            string view = (string)scene["view"] ?? "front";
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
                    PetDna dna = DnaOf(p["dna"], (int?)p["seed"] ?? k + 1);
                    EvolutionStage stage = p["child"] != null ? EvolutionStage.Child : ModelCatalog.StageOf(file, EvolutionStage.Teen);
                    AdultForm form = ModelCatalog.Forms.FirstOrDefault(f => file.EndsWith("_" + f, StringComparison.Ordinal));
                    var style = new PetStyle((float?)p["cute"] ?? 0.3f, (float?)p["cool"] ?? 0.2f);
                    bool old = (bool?)p["old"] ?? false;
                    CoatLook look = CoatLook.For(dna, stage, form, style);
                    MorphLook morph = MorphLook.For(dna, stage, form, style);
                    var pos = (Vector3[])m.Pos.Clone();
                    var nrm = (Vector3[])m.Nrm.Clone();
                    CoatProps.RestFrame rest = CoatProps.RestFrame.Measure(m.Pos);
                    if (!old) ModelMorph.Apply(pos, nrm, m.Zones, m.Anchors, morph);
                    // tư thế: đầu quay thẳng lại như game (FaceRest), cỡ đầu / chân / ngực = co giãn xương của ModelDress
                    float head = old ? 1f : morph.Head, leg = old ? 1f : morph.Leg;
                    float girth = old ? 1f : morph.Girth + (stage == EvolutionStage.Child ? 0.06f : 0f);
                    Quaternion back = Quaternion.Inverse(m.FaceRest);
                    Vector3 hb = m.Bones["head"], sh = m.Bones["chest"];
                    float hip = (m.Bones["leg_fl"].Y + m.Bones["leg_bl"].Y) * 0.5f;
                    for (int i = 0; i < pos.Length; i++)
                    {
                        float h = m.Zones[i].Head;
                        Vector3 q = hb + Vector3.Transform((pos[i] - hb) * head, back);
                        Vector3 b = pos[i];
                        float g = girth * (1f + (morph.Chest - 1f) * (old ? 0f : m.ChestW[i] * (1f - m.Leg[i])));
                        b.X *= 1f + (g - 1f) * (1f - m.Zones[i].Tail);
                        b.Y = b.Y < hip ? b.Y * leg : b.Y + hip * (leg - 1f);
                        q.Y += hip * (leg - 1f);
                        pos[i] = Vector3.Lerp(b, q, h);
                        nrm[i] = Vector3.Normalize(Vector3.Lerp(nrm[i], Vector3.Transform(nrm[i], back), h));
                    }
                    long at = w.BaseStream.Position;
                    for (int i = 0; i < pos.Length; i++)
                    {
                        Vector4 r = rest.Of(m.Pos[i]);
                        foreach (float x in new[] { pos[i].X, pos[i].Y, pos[i].Z, nrm[i].X, nrm[i].Y, nrm[i].Z, 1f, 1f, 1f, 1f, m.Uv[i].X, m.Uv[i].Y, r.X, r.Y, r.Z, r.W }) w.Write(x);
                    }
                    long ia = w.BaseStream.Position;
                    foreach (int t in m.Tris) w.Write(t);
                    var props = new Dictionary<string, float[]> { ["_TintAmount"] = new[] { 1f }, ["_GlowFromTex"] = new[] { form != AdultForm.None && form != AdultForm.Steel ? 1.6f : 0f }, ["_Close"] = new[] { (float?)p["close"] ?? 0f } };
                    if (old)
                    {
                        PetColor c = PetColor.Hex(BlueprintBuilder.For(dna, EvolutionStage.Teen, AdultForm.None).Color(ColorSlot.Main));
                        float mix = ModelCatalog.ElementFurMix(stage, form);
                        if (mix > 0f) c = PetColor.Lerp(c, PetColor.Hex(BlueprintBuilder.GlowOf(form, "#FFFFFF")), mix);
                        props["_FurColor"] = new[] { Lin(c.R), Lin(c.G), Lin(c.B), 1f };
                    }
                    else
                        foreach (CoatProps.Item it in CoatProps.For(look, m.Anchors, rest).Items)
                            props[it.Name] = it.IsFloat ? new[] { it.Value.X } : it.IsColor ? new[] { Lin(it.Value.X), Lin(it.Value.Y), Lin(it.Value.Z), it.Value.W } : new[] { it.Value.X, it.Value.Y, it.Value.Z, it.Value.W };
                    // đứng xoay 3/4 về phía máy (máy nhìn từ −Z)
                    float yaw = ((float?)p["yaw"] ?? (view == "side" ? 90f : view == "face" ? 180f : 145f)) * MathF.PI / 180f, cs = MathF.Cos(yaw), sn = MathF.Sin(yaw);
                    int col = k % cols, row = k / cols;
                    float px = (col - (cols - 1) / 2f) * gapX, py = (rows - 1 - row) * gapY - (view == "face" ? hb.Y + 0.09f : 0f);
                    float ox = 0f, oz = 0f;
                    if (view == "face") { ox = -(cs * hb.X + sn * hb.Z); oz = -(-sn * hb.X + cs * hb.Z); }
                    list.Add(new
                    {
                        name = file, at, verts = pos.Length, cast = true, subs = new[] { new { mat = "Skin", at = ia, count = m.Tris.Length } }, props,
                        texs = new Dictionary<string, string> { ["_BaseMap"] = "file:ModelTextures/" + file + "_Albedo.jpg", ["_CoatMap"] = "file:ModelTextures/" + file + "_Coat.png", ["_MarkMap"] = "file:ModelTextures/" + file + "_Mark.png" },
                        model = new[] { cs, 0f, sn, px + ox, 0f, 1f, 0f, py, -sn, 0f, cs, oz, 0f, 0f, 0f, 1f },
                    });
                    if ((bool?)scene["log"] ?? false) Console.WriteLine(k + " " + DnaCodec.Encode(dna) + " " + dna + " · " + style);
                }
            float wide = cols * gapX, tall = rows * gapY, dist = 14f;
            float fov = 2f * MathF.Atan(tall * 0.5f / dist) * 180f / MathF.PI, midY = (rows - 1) * gapY * 0.5f + (view == "face" ? 0.02f : 0.47f);
            var json = new Dictionary<string, object>
            {
                // nắng vườn buổi sáng (DayNightView): nắng ấm xiên, trời xanh dịu
                ["look"] = new
                {
                    toSun = new[] { -0.42f, 0.72f, -0.55f }, sun = new[] { 1.55f, 1.42f, 1.18f }, shadow = 0.6f, ambSky = new[] { 0.36f, 0.44f, 0.56f }, ambSide = new[] { 0.32f, 0.34f, 0.33f }, ambGround = new[] { 0.17f, 0.18f, 0.12f },
                    fog = new[] { 0.36f, 0.47f, 0.42f }, fogStart = 100f, fogEnd = 200f, bloom = 0.35f, saturation = 8f, globals = new { }, mats = new { },
                },
                ["far"] = 60f, ["time"] = 1f, ["shadowCenter"] = new[] { 0f, midY, 0f }, ["shadowRange"] = MathF.Max(wide, tall) * 0.7f, ["actors"] = new object[0], ["meshes"] = list,
                ["cams"] = new Dictionary<string, object> { ["main"] = new { eye = new[] { 0f, midY + (view == "face" ? 0.4f : 3.2f), -dist }, look = new[] { 0f, midY, 0f }, fov } },
            };
            File.WriteAllText(Path.Combine(outDir, name + ".json"), JsonConvert.SerializeObject(json));
            Console.WriteLine(name + ": " + pets.Count + " bé, khung " + (wide / tall).ToString("0.00"));
        }
    }
}
