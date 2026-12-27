using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace UiPreview
{
    /// <summary>Đi hết cây UI theo đúng thứ tự vẽ của uGUI, ghi từng hình / chữ (ma trận, khung, màu, sprite) ra JSON cho shot.js tô.</summary>
    public static class UiDump
    {
        private struct M
        {
            public float A, B, C, D, E, F;   // x' = A x + C y + E, y' = B x + D y + F
            public static M Id => new M { A = 1f, D = 1f };
            public M Then(M n) => new M
            {
                A = A * n.A + C * n.B, B = B * n.A + D * n.B, C = A * n.C + C * n.D, D = B * n.C + D * n.D,
                E = A * n.E + C * n.F + E, F = B * n.E + D * n.F + F,
            };
        }

        private static readonly Dictionary<Texture2D, string> Files = new Dictionary<Texture2D, string>();
        private static string _dir;

        /// <summary>Chạy hoạt cảnh `seconds` giây (Update mọi thành phần đang bật).</summary>
        public static void Run(float seconds, float dt = 1f / 30f)
        {
            for (float t = 0f; t < seconds - 1e-4f; t += dt)
            {
                Time.deltaTime = Time.unscaledDeltaTime = dt;
                Time.time += dt;
                Time.unscaledTime += dt;
                foreach (GameObject g in GameObject.Roots.ToArray()) Tick(g, "Update");
                foreach (GameObject g in GameObject.Roots.ToArray()) Tick(g, "LateUpdate");
            }
        }

        private static void Tick(GameObject g, string method)
        {
            if (g.Dead || !g.activeSelf) return;
            foreach (Component c in g.Parts.ToArray())
            {
                if (!(c is MonoBehaviour m) || m.Dead) continue;
                m.Sync();
                if (!m.enabled) continue;
                if (!m.RanStart) { m.RanStart = true; m.Call("Start"); }
                m.Call(method);
            }
            foreach (Transform t in g.transform.Kids.ToArray()) Tick(t.gameObject, method);
        }

        /// <summary>Nút bấm không ăn tìm thấy ở các cảnh đã qua. DryRun = chỉ dò, không ghi ảnh (Tools/UiTapTests).</summary>
        public static readonly List<string> Faults = new List<string>();
        public static bool DryRun;

        public static void Write(string dir, string name, string backdrop = null)
        {
            foreach (string f in UiTap.Faults()) Faults.Add(name + " · " + f);
            _dir = dir;
            if (DryRun) return;
            Directory.CreateDirectory(Path.Combine(dir, "sprites"));
            var items = new JArray();
            var canvases = new List<Canvas>();
            foreach (GameObject g in GameObject.Roots) Collect(g, canvases);
            if (Glows) foreach (MeshRenderer g in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) Glow3D(g, items);
            foreach (TextMesh t in UnityEngine.Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None))
                if (Camera.main == null || (Camera.main.cullingMask >> t.gameObject.layer & 1) != 0) Text3D(t, items);
            foreach (Canvas c in canvases.OrderBy(x => x.sortingOrder))
            {
                var root = (RectTransform)c.transform;
                var m = new M { A = 1f, D = 1f, E = Screen.CanvasW * 0.5f, F = Screen.CanvasH * 0.5f };
                Draw(root, m, 1f, null, items, true);
            }
            var o = new JObject { ["w"] = Screen.CanvasW, ["h"] = Screen.CanvasH, ["pxW"] = (int)(Screen.width * Scale), ["pxH"] = (int)(Screen.height * Scale), ["backdrop"] = backdrop, ["items"] = items };
            File.WriteAllText(Path.Combine(dir, name + ".json"), o.ToString(Newtonsoft.Json.Formatting.None));
            Console.WriteLine(name + ": " + items.Count + " hình / chữ");
        }

        /// <summary>Ảnh nhỏ lại bao nhiêu lần so với màn thật (biến PREVIEW_SCALE): bố cục vẫn tính ở cỡ màn thật.</summary>
        public static readonly float Scale = float.TryParse(Environment.GetEnvironmentVariable("PREVIEW_SCALE"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float k) ? k : 1f;

        /// <summary>Chữ 3D trong cảnh (số sát thương...) → chữ trên màn, đúng chỗ + cỡ chiếu qua máy quay. TextMesh: 1 dòng cao fontSize × characterSize / 10.</summary>
        private static void Text3D(TextMesh t, JArray items)
        {
            Camera cam = Camera.main;
            Transform e = cam.transform;
            Vector3 v = t.transform.position - e.position;
            float z = Vector3.Dot(v, e.forward), h = MathF.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * z;
            float size = t.fontSize * t.characterSize * 0.1f * t.transform.lossyScale.y / (2f * h) * Screen.CanvasH;
            if (z < 0.3f || size < 2f || string.IsNullOrEmpty(t.text)) return;
            items.Add(new JObject
            {
                ["m"] = new JArray(1f, 0f, 0f, 1f, (Vector3.Dot(v, e.right) / (h * cam.aspect) * 0.5f + 0.5f) * Screen.CanvasW, (Vector3.Dot(v, e.up) / h * 0.5f + 0.5f) * Screen.CanvasH),
                ["r"] = new JArray(-500f, -100f, 1000f, 200f), ["c"] = Col(t.color), ["t"] = "txt", ["text"] = t.text, ["font"] = "Title", ["size"] = size, ["align"] = 4,
                ["wrap"] = false, ["over"] = true, ["ls"] = 1f,
            });
        }

        private static void Collect(GameObject g, List<Canvas> l)
        {
            if (!g.activeSelf) return;
            Canvas c = g.GetComponent<Canvas>();
            if (!(c is null))
            {
                l.Add(c);
                return;
            }
            foreach (Transform t in g.transform.Kids) Collect(t.gameObject, l);
        }

        private static void Draw(RectTransform rt, M m, float alpha, float[] clip, JArray items, bool root)
        {
            GameObject g = rt.gameObject;
            if (!g.activeSelf) return;
            if (!root)
            {
                Vector2 p = rt.PivotInParent();
                float a = rt.localRotation.Z * Mathf.Deg2Rad, cs = MathF.Cos(a), sn = MathF.Sin(a), sx = rt.localScale.x, sy = rt.localScale.y;
                m = m.Then(new M { A = cs * sx, B = sn * sx, C = -sn * sy, D = cs * sy, E = p.x, F = p.y });
            }
            CanvasGroup cg = g.GetComponent<CanvasGroup>();
            if (!(cg is null)) alpha *= cg.alpha;
            if (alpha <= 0.002f) return;
            Rect r = rt.rect;
            foreach (Component c in g.Parts)
            {
                if (!(c is Graphic gr) || !gr.enabled) continue;
                Color col = gr.color;
                col.a *= alpha;
                if (col.a <= 0.002f) continue;
                var o = new JObject
                {
                    ["m"] = new JArray(m.A, m.B, m.C, m.D, m.E, m.F),
                    ["r"] = new JArray(r.x, r.y, r.width, r.height),
                    ["c"] = Col(col),
                };
                if (clip != null) o["clip"] = new JArray(clip[0], clip[1], clip[2], clip[3]);
                if (gr is Image im)
                {
                    o["t"] = "img";
                    o["type"] = (int)im.type;
                    if (im.sprite != null)
                    {
                        o["s"] = Sprite(im.sprite);
                        o["sw"] = im.sprite.Tex.width;
                        o["sh"] = im.sprite.Tex.height;
                        o["b"] = new JArray(im.sprite.Border.x, im.sprite.Border.y, im.sprite.Border.z, im.sprite.Border.w);
                        o["k"] = im.pixelsPerUnitMultiplier;
                        o["aspect"] = im.preserveAspect;
                    }
                    if (im.type == Image.Type.Filled)
                        o["fill"] = new JArray((int)im.fillMethod, im.fillAmount, im.fillOrigin, im.fillClockwise ? 1 : 0);
                }
                else if (gr is Text t)
                {
                    if (string.IsNullOrEmpty(t.text)) continue;
                    o["t"] = "txt";
                    o["text"] = t.text;
                    o["font"] = t.font != null && t.font.name.EndsWith("Title") ? "Title" : "Body";
                    o["size"] = t.fontSize;
                    o["align"] = (int)t.alignment;
                    o["wrap"] = t.horizontalOverflow == HorizontalWrapMode.Wrap;
                    o["over"] = t.verticalOverflow == VerticalWrapMode.Overflow;
                    o["ls"] = t.lineSpacing;
                    if (t.resizeTextForBestFit) o["fit"] = new JArray(t.resizeTextMinSize, t.resizeTextMaxSize);
                    var fx = new JArray();
                    foreach (Component e in g.Parts)
                        if (e is Shadow s)
                        {
                            Color ec = s.effectColor;
                            ec.a *= col.a;
                            fx.Add(new JObject { ["o"] = s is Outline, ["c"] = Col(ec), ["x"] = s.effectDistance.x, ["y"] = s.effectDistance.y });
                        }
                    if (fx.Count > 0) o["fx"] = fx;
                }
                else
                {
                    VertexHelper vh = gr.Populate();
                    if (vh.I.Count == 0 || !(gr.mainTexture is Texture2D tex)) continue;
                    o["t"] = "mesh";
                    o["s"] = Sheet(tex);
                    var v = new JArray();
                    foreach (UIVertex p in vh.V)
                        foreach (float f in new[] { m.A * p.position.x + m.C * p.position.y + m.E, m.B * p.position.x + m.D * p.position.y + m.F, p.uv0.x, p.uv0.y, p.color.r / 255f, p.color.g / 255f, p.color.b / 255f, p.color.a / 255f * alpha })
                            v.Add(Math.Round(f, 4));
                    o["v"] = v;
                    o["i"] = new JArray(vh.I);
                }
                items.Add(o);
            }
            if (!(g.GetComponent<RectMask2D>() is null))
            {
                float x0 = m.A * r.x + m.E, y0 = m.D * r.y + m.F, x1 = x0 + m.A * r.width, y1 = y0 + m.D * r.height;
                clip = clip == null ? new[] { x0, y0, x1, y1 }
                     : new[] { Math.Max(clip[0], x0), Math.Max(clip[1], y0), Math.Min(clip[2], x1), Math.Min(clip[3], y1) };
            }
            foreach (Transform t in rt.Kids)
                if (t is RectTransform k) Draw(k, m, alpha, clip, items, false);
        }

        private static JArray Col(Color c) => new JArray(R(c.r), R(c.g), R(c.b), R(c.a));
        private static double R(float v) => Math.Round(Math.Clamp(v, 0f, 1f), 4);

        /// <summary>Ảnh có sẵn trong Resources (icon màu): chép nguyên file, khỏi giải nén.</summary>
        public static UnityEngine.Object LoadImage(string path, Type type)
        {
            if (type != typeof(Texture2D)) return null;
            string file = Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/PawAI/Resources", path);
            return LoadFile(file + ".png") ?? LoadFile(file + ".jpg");
        }

        /// <summary>1 file PNG / JPG bất kỳ (ảnh mẫu cho album, tranh bản đồ).</summary>
        public static Texture2D LoadFile(string file)
        {
            if (!File.Exists(file)) return null;
            byte[] b = File.ReadAllBytes(file);
            int Int(int at) => b[at] << 24 | b[at + 1] << 16 | b[at + 2] << 8 | b[at + 3];
            int w, h;
            if (b[0] == 0xFF && b[1] == 0xD8)   // JPG: cỡ ảnh nằm ở khối SOF
            {
                int at = 2;
                while (b[at + 1] < 0xC0 || b[at + 1] > 0xC2) at += 2 + (b[at + 2] << 8 | b[at + 3]);
                h = b[at + 5] << 8 | b[at + 6];
                w = b[at + 7] << 8 | b[at + 8];
            }
            else
            {
                w = Int(16);
                h = Int(20);
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Ready[t] = file;
            return t;
        }

        private static readonly Dictionary<Texture2D, string> Ready = new Dictionary<Texture2D, string>();

        /// <summary>Vẽ luôn hạt sáng 3D (GlowFx) vào ảnh ghép, khỏi cần tô cảnh 3D: chỉ bật ở cảnh nền dựng sẵn (Casts). Không có Bloom.</summary>
        public static bool Glows;

        /// <summary>Lưới GlowFx chiếu qua máy quay: x, y, u, v, màu HDR, độ đục.</summary>
        private static void Glow3D(MeshRenderer r, JArray items)
        {
            Mesh mesh = r.gameObject.name == "GlowFx" ? r.gameObject.GetComponent<MeshFilter>()?.sharedMesh : null;
            Camera cam = Camera.main;
            if (mesh is null || cam is null || mesh.Verts.Count == 0 || !r.sharedMaterial.Textures.TryGetValue("_MainTex", out Texture t)) return;
            var v = new JArray();
            float k = Screen.CanvasW / Screen.width;
            for (int i = 0; i < mesh.Verts.Count; i++)
            {
                Vector3 s = cam.WorldToScreenPoint(mesh.Verts[i]);
                Color c = mesh.Cols[i];
                foreach (float f in new[] { s.x * k, s.y * k, mesh.Uv0[i].x, mesh.Uv0[i].y, c.r, c.g, c.b, c.a, mesh.Uv1[i].x }) v.Add(Math.Round(f, 4));
            }
            items.Add(new JObject { ["t"] = "glow", ["s"] = Sheet((Texture2D)t), ["v"] = v, ["i"] = new JArray(mesh.Subs[0]) });
        }

        private static string Sheet(Texture2D t)
        {
            if (Files.TryGetValue(t, out string f)) return f;
            f = "sprites/s" + Files.Count + ".png";
            Files[t] = f;
            if (Ready.TryGetValue(t, out string image)) File.Copy(image, Path.Combine(_dir, f), true);
            else WritePng(Path.Combine(_dir, f), t.width, t.height, t.Pixels);
            return f;
        }

        private static string Sprite(Sprite s)
        {
            if (Files.TryGetValue(s.Tex, out string f)) return f;
            f = "sprites/s" + Files.Count + ".png";
            Files[s.Tex] = f;
            if (Ready.TryGetValue(s.Tex, out string image))
            {
                File.Copy(image, Path.Combine(_dir, f), true);
                return f;
            }
            WritePng(Path.Combine(_dir, f), s.Tex.width, s.Tex.height, s.Tex.Pixels);
            return f;
        }

        /// <summary>PNG RGBA (texture Unity gốc ở dưới lên → lật lại).</summary>
        public static void WritePng(string path, int w, int h, Color32[] px)
        {
            var raw = new byte[(w * 4 + 1) * h];
            int i = 0;
            for (int y = h - 1; y >= 0; y--)
            {
                raw[i++] = 0;
                for (int x = 0; x < w; x++)
                {
                    Color32 c = px[y * w + x];
                    raw[i++] = c.r;
                    raw[i++] = c.g;
                    raw[i++] = c.b;
                    raw[i++] = c.a;
                }
            }
            using var fs = File.Create(path);
            fs.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            var hdr = new byte[13];
            Be(hdr, 0, w);
            Be(hdr, 4, h);
            hdr[8] = 8;
            hdr[9] = 6;
            Chunk(fs, "IHDR", hdr);
            using (var ms = new MemoryStream())
            {
                using (var z = new ZLibStream(ms, CompressionLevel.Fastest, true)) z.Write(raw);
                Chunk(fs, "IDAT", ms.ToArray());
            }
            Chunk(fs, "IEND", Array.Empty<byte>());
        }

        private static void Be(byte[] a, int o, int v)
        {
            a[o] = (byte)(v >> 24);
            a[o + 1] = (byte)(v >> 16);
            a[o + 2] = (byte)(v >> 8);
            a[o + 3] = (byte)v;
        }

        private static void Chunk(Stream s, string type, byte[] data)
        {
            var len = new byte[4];
            Be(len, 0, data.Length);
            s.Write(len);
            byte[] td = Encoding.ASCII.GetBytes(type).Concat(data).ToArray();
            s.Write(td);
            uint crc = 0xFFFFFFFFu;
            foreach (byte b in td)
            {
                crc ^= b;
                for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xEDB88320u ^ (crc >> 1) : crc >> 1;
            }
            var cb = new byte[4];
            Be(cb, 0, (int)(crc ^ 0xFFFFFFFFu));
            s.Write(cb);
        }
    }
}
