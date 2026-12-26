using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using Newtonsoft.Json.Linq;
using PawAI.Garden.Scenery;

namespace PawAI.Tools.TowelPreview
{
    /// <summary>
    /// Chạy khăn lau của game trên khung hình bé do Tools/PetPreview xuất (60 hình / giây): TowelPreview &lt;khung&gt; &lt;lưới của dump.py&gt; &lt;ra&gt; &lt;tên cảnh&gt;...
    /// Kịch bản: khăn gấp cạnh bé → giây 0,8 tay nhấc khăn lên lưng, chà qua lại → giây 4,6 thả tay. Ghi &lt;ra&gt;/&lt;tên&gt;_0000.towel (mỗi 4 khung 1 file),
    /// folded.towel, TowelDesign.bin, TowelTerry.bin; in chỗ khăn lún vào da sâu nhất, vải giãn nhất và thời gian tính mỗi khung.
    /// </summary>
    public static class Program
    {
        private const float Grab = 0.8f, Release = 4.6f;

        public static int Main(string[] args)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            string from = args[0], to = args[2];
            Directory.CreateDirectory(to);
            foreach (TexData t in new[] { TowelGen.Design(), TowelGen.Design(TowelGen.Warm), TowelGen.Terry() })
                using (var w = new BinaryWriter(File.Create(Path.Combine(to, t.Name + ".bin"))))
                {
                    w.Write(t.Width);
                    w.Write(t.Height);
                    w.Write(t.Rgba);
                }
            Save(Path.Combine(to, "folded.towel"), TowelGen.Folded());
            foreach (string name in args.Skip(3)) Film(from, args[1], to, name);
            return 0;
        }

        private static void Film(string from, string meshes, string to, string name)
        {
            // tên cảnh có "om_" = khăn ấm lúc bé ốm (tự lau 1 lượt từ giây 0,2), "ngu_" = như vậy nhưng bé đang ngủ đắp chăn
            bool asleep = name.StartsWith("ngu_"), warm = asleep || name.StartsWith("om_");
            var m = new TowelMotion(warm ? TowelGen.Warm : TowelGen.Bath);
            if (asleep) m.Body.Cover(new Vector3(0f, 0.36f, -0.05f), new Vector3(0.35f, 0.05f, 0.39f));   // PetMoodFx.MakeBlanket
            var pts = new List<Vector3>();
            var clock = new System.Diagnostics.Stopwatch();
            int poked = 0;
            float deep = 0f, stretch = 0f, wet = 1f;
            int links = 0, loose = 0;
            int n = Directory.GetFiles(from, name + "_*.json").Length, ran = 0;
            string log = "";
            string file = (string)JObject.Parse(File.ReadAllText(Path.Combine(from, name + "_0000.json")))["meshes"][0]["name"];
            // chỉ lấy da thân (bỏ đầu, đuôi) như PetController.MeasureBody: cột 8 = đầu, 11 = đuôi
            bool[] body = JObject.Parse(File.ReadAllText(Path.Combine(meshes, file + ".json")))["verts"].Select(v => (float)v[8] < 0.5f && (float)v[11] < 0.5f).ToArray();
            bool[] skull = JObject.Parse(File.ReadAllText(Path.Combine(meshes, file + ".json")))["verts"].Select(v => (float)v[8] > 0.9f && (float)v[9] + (float)v[10] < 0.05f).ToArray();
            for (int f = 0; f < n; f++)
            {
                float t = f / 60f;
                string part = Path.Combine(from, name + "_" + f.ToString("0000"));
                Vector3[] skin = Skin(part);
                if (f % 7 == 0)
                {
                    pts.Clear();
                    int step = Math.Max(1, skin.Length / 4000);
                    for (int i = 0; i < skin.Length; i += step) if (body[i]) pts.Add(skin[i]);
                    m.Body.Measure(pts, 0.6f);
                    m.Body.MeasureHead(skin.Where((_, i) => skull[i]).ToList(), 0.6f);
                }
                if (warm)
                {
                    if (f == 12) m.WipeOnce();
                }
                else if (t < Grab) m.Offer();
                else if (t < Release)
                {
                    // tay chà qua lại dọc lưng và sang 2 bên hông, như ngón tay xoa trên màn hình
                    float s = t - Grab, len = m.Body.Back, h = m.Body.Half;
                    float a = MathF.Max(0f, s - 0.45f);
                    wet = MathF.Max(0f, 1f - a / 3.4f);
                    m.Rub(new Vector3(MathF.Sin(a * 7.5f) * h * 0.75f, m.Body.CenterY(0f) + h, m.Body.MinZ + len * (0.5f + 0.25f * MathF.Sin(a * 2.6f))), wet);
                }
                else m.Hide();
                clock.Start();
                bool live = m.Update(1f / 60f);
                clock.Stop();
                if (live) ran++;
                if (live && f % 6 == 0 && (warm ? t > 0.7f && m.AutoLeft > 0f : t > Grab + 0.6f && t < Release))
                {
                    deep = MathF.Max(deep, Poke(m, skin, body, ref poked));
                    for (int i = 0; i + 1 < TowelCloth.Nu; i++)
                    for (int k = 0; k < TowelCloth.Nv; k++)
                    {
                        float x = (m.Cloth.Pos[TowelCloth.At(i + 1, k)] - m.Cloth.Pos[TowelCloth.At(i, k)]).Length() / (m.Cloth.Width / (TowelCloth.Nu - 1));
                        links++;
                        if (x > 1.15f) loose++;
                        if (x <= stretch) continue;
                        stretch = x;
                        log = $" (giây {t:0.00} chỗ {i},{k})";
                    }
                }
                if (f % 4 != 0) continue;
                using (var w = new BinaryWriter(File.Create(Path.Combine(to, name + "_" + (f / 4).ToString("0000") + ".pose"))))
                {
                    w.Write(m.FoldShown);
                    Vector3 at = m.FoldAt;
                    foreach (float x in new[] { at.X, at.Y, at.Z, TowelMotion.FoldYaw, m.Scale, live ? 1f : 0f, wet, m.Style.Width, m.Style.Length, m.Style.Pile, m.Style.Damp, asleep ? 1f : 0f, m.Contact.X, m.Contact.Y, m.Contact.Z }) w.Write(x);
                }
                if (live) Save(Path.Combine(to, name + "_" + (f / 4).ToString("0000") + ".towel"), m.Sheet.Mesh);
            }
            Console.WriteLine($"{name}: nửa thân {m.Body.Half:0.000} dài {m.Body.MinZ:0.00}..{m.Body.MaxZ:0.00} lưng trống {m.Body.Back:0.00} khăn x{m.Scale:0.00} · da thò qua khăn sâu nhất {deep * 1000f:0.0} mm, tổng {poked} đỉnh · giãn nhất x{stretch:0.00}{log}, {100f * loose / Math.Max(1, links):0.0}% sợi giãn quá 15% · {clock.Elapsed.TotalMilliseconds / Math.Max(1, ran):0.00} ms mỗi khung");
        }

        /// <summary>Đỉnh da thật thò ra ngoài mặt khăn (đo với các tam giác của khăn, chỉ tính chỗ khăn áp lưng: da nằm giữa khăn và tâm thân).</summary>
        private static float Poke(TowelMotion m, Vector3[] skin, bool[] body, ref int count)
        {
            float worst = 0f;
            for (int v = 0; v < skin.Length; v += 2)
            {
                if (!body[v]) continue;
                Vector3 o = new Vector3(m.Body.CenterX(skin[v].Z), m.Body.CenterY(skin[v].Z), skin[v].Z), d = skin[v] - o;
                float l = d.Length();
                if (l < 1e-4f) continue;
                d /= l;
                float hit = 0f;   // chỗ xa nhất tia từ tâm thân qua đỉnh da cắt khăn
                for (int i = 0; i + 1 < TowelCloth.Nu; i++)
                for (int k = 0; k + 1 < TowelCloth.Nv; k++)
                {
                    Vector3 a = m.Cloth.Pos[TowelCloth.At(i, k)], b = m.Cloth.Pos[TowelCloth.At(i, k + 1)], c = m.Cloth.Pos[TowelCloth.At(i + 1, k + 1)], e = m.Cloth.Pos[TowelCloth.At(i + 1, k)];
                    if (Vector3.DistanceSquared(a, skin[v]) > 0.02f) continue;
                    hit = MathF.Max(hit, MathF.Max(Ray(o, d, a, b, c), Ray(o, d, a, c, e)));
                }
                if (hit <= 0f || hit >= l) continue;
                count++;
                worst = MathF.Max(worst, l - hit);
            }
            return worst;
        }

        private static float Ray(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 e1 = b - a, e2 = c - a, p = Vector3.Cross(d, e2);
            float det = Vector3.Dot(e1, p);
            if (MathF.Abs(det) < 1e-9f) return 0f;
            Vector3 t = o - a, q = Vector3.Cross(t, e1);
            float u = Vector3.Dot(t, p) / det, v = Vector3.Dot(d, q) / det;
            return u < 0f || v < 0f || u + v > 1f ? 0f : MathF.Max(0f, Vector3.Dot(e2, q) / det);
        }

        private static Vector3[] Skin(string part)
        {
            JToken mesh = JObject.Parse(File.ReadAllText(part + ".json"))["meshes"][0];
            int n = (int)mesh["verts"];
            long at = (long)mesh["at"];
            byte[] raw = File.ReadAllBytes(part + ".bin");
            var p = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                int o = (int)at + i * 64;
                p[i] = new Vector3(BitConverter.ToSingle(raw, o), BitConverter.ToSingle(raw, o + 4), BitConverter.ToSingle(raw, o + 8));
            }
            return p;
        }

        private static void Save(string file, MeshData m)
        {
            if (!m.IsValid(out string why)) throw new Exception(file + ": " + why);
            List<int> tris = m.Tris[(int)SceneryMat.Solid];
            using (var w = new BinaryWriter(File.Create(file)))
            {
                w.Write(m.VertexCount);
                w.Write(tris.Count);
                for (int i = 0; i < m.VertexCount; i++)
                    foreach (float x in new[] { m.Pos[i].X, m.Pos[i].Y, m.Pos[i].Z, m.Nrm[i].X, m.Nrm[i].Y, m.Nrm[i].Z, m.Uv[i].X, m.Uv[i].Y, m.Extra[i].Z, m.Extra[i].W }) w.Write(x);
                foreach (int t in tris) w.Write(t);
            }
        }
    }
}
