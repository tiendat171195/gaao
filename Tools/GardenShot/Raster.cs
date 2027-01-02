using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using PawAI.Battle.View;
using PawAI.Garden.View;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace GardenShot
{
    /// <summary>
    /// Tô cả cảnh vườn ngay trên CPU, không cần trình duyệt hay gói ngoài (26/12): đủ nhanh để quay phim (~0,2 giây một hình 432 × 768).
    /// Ánh sáng tính gọn theo PawAIScenery.hlsl: nắng / trăng + ánh trời 3 tầng + đèn điểm + sương; trời có sao, trăng; hạt sáng đúng công thức GlowAdd;
    /// Bloom giả + tone map Neutral. Bóng nắng thô (27/12), vật tự sáng, dung nham / biển mây / cổng / thẻ sáng của ArenaFlow vẽ gần đúng. KHÔNG có soi gương mặt nước, vân đất: chỉ để xem bố cục, góc máy và hiệu ứng.
    /// Ảnh màu: thư mục .raw (rộng, cao, RGBA, dòng dưới trước) do raster_tex.py đổi sẵn.
    /// </summary>
    public sealed class Raster
    {
        private readonly int _w, _h, _ss;
        private readonly float[] _r, _g, _b, _z;
        private static readonly ConcurrentDictionary<string, Tex> Texs = new ConcurrentDictionary<string, Tex>();
        public static string TexDir;
        private Vector3 _eye, _right, _up, _fwd, _toSun;
        private float _tan, _aspect, _fogA, _fogB;
        private Color _sun, _skyAmb, _side, _ground, _fog;
        private (Vector3 at, Color c, float range)[] _lights;

        private sealed class Tex
        {
            public int W, H;
            public float[] R, G, B, A;

            public void Sample(float u, float v, out float r, out float g, out float b, out float a)
            {
                int x = (int)((u - MathF.Floor(u)) * W), y = (int)((v - MathF.Floor(v)) * H), i = Math.Min(H - 1, y) * W + Math.Min(W - 1, x);
                r = R[i];
                g = G[i];
                b = B[i];
                a = A[i];
            }
        }

        public Raster(int w, int h, int ss = 2)
        {
            _ss = ss;
            _w = w * ss;
            _h = h * ss;
            _r = new float[_w * _h];
            _g = new float[_w * _h];
            _b = new float[_w * _h];
            _z = new float[_w * _h];
        }

        private static float Lin(byte c) { float x = c / 255f; return x <= 0.04045f ? x / 12.92f : MathF.Pow((x + 0.055f) / 1.055f, 2.4f); }

        private static Tex Load(Texture t)
        {
            if (t == null) return null;
            return Texs.GetOrAdd(t.name.Length > 0 ? t.name : "id" + t.GetInstanceID(), _ =>
            {
                byte[] px;
                int w, h, at = 0;
                bool srgb = true;
                if (t is Texture2D q && q.Pixels != null && !t.name.StartsWith("file:"))
                {
                    w = q.width;
                    h = q.height;
                    srgb = !q.Linear;
                    px = new byte[w * h * 4];
                    for (int i = 0; i < w * h; i++) { px[i * 4] = q.Pixels[i].r; px[i * 4 + 1] = q.Pixels[i].g; px[i * 4 + 2] = q.Pixels[i].b; px[i * 4 + 3] = q.Pixels[i].a; }
                }
                else
                {
                    string f = Path.Combine(TexDir, t.name.Replace("file:", "").Replace("/", "__") + ".raw");
                    if (!File.Exists(f)) return null;
                    px = File.ReadAllBytes(f);
                    w = BitConverter.ToInt32(px, 0);
                    h = BitConverter.ToInt32(px, 4);
                    at = 8;
                }
                var x = new Tex { W = w, H = h, R = new float[w * h], G = new float[w * h], B = new float[w * h], A = new float[w * h] };
                for (int i = 0; i < w * h; i++)
                {
                    x.R[i] = srgb ? Lin(px[at + i * 4]) : px[at + i * 4] / 255f;
                    x.G[i] = srgb ? Lin(px[at + i * 4 + 1]) : px[at + i * 4 + 1] / 255f;
                    x.B[i] = srgb ? Lin(px[at + i * 4 + 2]) : px[at + i * 4 + 2] / 255f;
                    x.A[i] = px[at + i * 4 + 3] / 255f;
                }
                return x;
            });
        }

        private struct V { public float X, Y, Z, IW, U, Vv, Op; public Color C; public Vector3 P; }

        private enum Kind { Lit, Leaf, Sky, Cloud, Ridge, Glow, Skip, Unlit, Text, Flow, Card }

        private sealed class Batch
        {
            public Kind Kind;
            public V[] Vs;
            public List<int> Tris;
            public Tex Tex;
            public Color Tint;
            public float Glow;
            public bool TwoSided, HideBack;
            public int Mode;
            public Color A, B, C;
            public float Scale, Level;
            public bool Pond;
        }

        public void Draw(Camera cam)
        {
            Transform t = cam.transform;
            _eye = t.position;
            _right = t.right;
            _up = t.up;
            _fwd = t.forward;
            _tan = MathF.Tan(cam.fieldOfView * Mathf.Deg2Rad * 0.5f);
            _aspect = _w / (float)_h;
            Light sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l => l.type == LightType.Directional);
            _toSun = -sun.transform.forward;
            _sun = sun.color.linear * sun.intensity;
            _skyAmb = RenderSettings.ambientSkyColor.linear;
            _side = RenderSettings.ambientEquatorColor.linear;
            _ground = RenderSettings.ambientGroundColor.linear;
            _fog = RenderSettings.fogColor.linear;
            _fogA = RenderSettings.fogStartDistance;
            _fogB = RenderSettings.fogEndDistance;
            _lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Point && l.enabled && l.intensity > 0.01f)
                            .Select(l => (l.transform.position, l.color.linear * l.intensity, l.range)).ToArray();
            Array.Fill(_z, 1e9f);
            for (int i = 0; i < _r.Length; i++) { _r[i] = _fog.r; _g[i] = _fog.g; _b[i] = _fog.b; }

            var solid = new List<(Mesh m, Transform t, Material mat, int sub, Kind k)>();
            var late = new List<(Mesh m, Transform t, Material mat, int sub, Kind k)>();
            foreach (GameObject g in GameObject.Roots) Walk(g);
            void Walk(GameObject g)
            {
                if (!g.activeSelf) return;
                MeshFilter f = g.GetComponent<MeshFilter>();
                MeshRenderer r = g.GetComponent<MeshRenderer>();
                if (!(f is null) && !(r is null) && r.enabled && r.shadowCastingMode != ShadowCastingMode.ShadowsOnly && f.sharedMesh != null && f.sharedMesh.Verts.Count > 0)
                    for (int k = 0; k < f.sharedMesh.subMeshCount; k++)
                    {
                        Material mat = r.sharedMaterials[Math.Min(k, r.sharedMaterials.Length - 1)];
                        if (mat == null || f.sharedMesh.Subs[k].Count == 0) continue;
                        Kind kind = KindOf(mat);
                        if (kind == Kind.Skip) continue;
                        (kind == Kind.Glow || kind == Kind.Card || kind == Kind.Flow && mat.GetFloat("_Mode") > 1.5f || kind == Kind.Sky || kind == Kind.Cloud || kind == Kind.Ridge ? late : solid).Add((f.sharedMesh, g.transform, mat, k, kind));
                    }
                foreach (Transform c in g.transform.Kids) Walk(c.gameObject);
            }

            foreach (var o in late.Where(x => x.k == Kind.Sky)) Paint(o);       // vòm trời trước, rồi mây, núi
            foreach (var o in late.Where(x => x.k == Kind.Cloud)) Paint(o);
            foreach (var o in late.Where(x => x.k == Kind.Ridge)) Paint(o);
            var ready = new Batch[solid.Count];
            Parallel.For(0, solid.Count, i => ready[i] = Make(solid[i]));
            Shadows(solid, ready);
            Bands(ready);
            foreach (GameObject g in GameObject.Roots) foreach (TextMesh word in g.GetComponentsInChildren<TextMesh>(false)) Word(word);
            foreach (var o in late.Where(x => x.k == Kind.Flow)) Paint(o);
            foreach (var o in late.Where(x => x.k == Kind.Glow || x.k == Kind.Card)) Paint(o);
        }

        /// <summary>1 dòng chữ 3D (như TextMesh của Unity: phẳng, không bị vật khác che). Ảnh chữ: raster_tex.py viết bằng phông thật, 96 điểm một cỡ chữ.</summary>
        private void Word(TextMesh t)
        {
            Tex x = Load(new Texture2D(1, 1, TextureFormat.RGBA32, false) { name = "file:text__" + Convert.ToHexString(System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes(t.text))) });
            if (x == null || t.color.a <= 0f) return;
            float w = x.W / 96f * t.characterSize * 0.5f, h = x.H / 96f * t.characterSize * 0.5f;
            Color ink = t.color.linear;
            ink.a = t.color.a;
            var m = new Mesh();
            m.Verts.AddRange(new[] { new Vector3(-w, -h, 0f), new Vector3(-w, h, 0f), new Vector3(w, h, 0f), new Vector3(w, -h, 0f) });
            m.Uv0.AddRange(new[] { new Vector2(0f, 0.001f), new Vector2(0f, 0.999f), new Vector2(0.999f, 0.999f), new Vector2(0.999f, 0.001f) });
            for (int i = 0; i < 4; i++) m.Cols.Add(ink);
            m.Subs.Add(new List<int> { 0, 1, 2, 0, 2, 3 });
            Batch b = Make((m, t.transform, new Material(Shader.Find("Text")), 0, Kind.Text));
            if (b == null) return;
            b.Tex = x;
            Bands(new[] { b });
        }

        private void Paint((Mesh m, Transform t, Material mat, int sub, Kind k) o) => Bands(new[] { Make(o) });

        private void Bands(Batch[] all)
        {
            const int n = 16;
            Parallel.For(0, n, b =>
            {
                int y0 = _h * b / n, y1 = _h * (b + 1) / n - 1;
                foreach (Batch q in all)
                {
                    if (q == null) continue;
                    for (int t = 0; t + 2 < q.Tris.Count; t += 3) Tri(q.Vs[q.Tris[t]], q.Vs[q.Tris[t + 1]], q.Vs[q.Tris[t + 2]], q, y0, y1);
                }
            });
        }

        private static Kind KindOf(Material m)
        {
            switch (m.shader.name)
            {
                case "PawAI/Foliage": return Kind.Leaf;
                case "PawAI/GlowAdd": return Kind.Glow;
                case "PawAI/Sky": return m == SceneryUnity.CloudMat ? Kind.Cloud : m == SceneryUnity.MountainMat ? Kind.Ridge : Kind.Sky;
                case "PawAI/SunShaft":
                case "PawAI/Koi":
                case "PawAI/ArenaMotes":
                case "PawAI/Mist": return Kind.Skip;
                case "PawAI/ArenaFlow": return m.GetFloat("_Mode") < 2.5f ? Kind.Flow : m.GetFloat("_Mode") < 3.5f ? Kind.Card : Kind.Skip;
                case "Universal Render Pipeline/Unlit": return Kind.Unlit;
                default: return Kind.Lit;
            }
        }

        private Batch Make((Mesh m, Transform t, Material mat, int sub, Kind k) o)
        {
            Mesh m = o.m;
            Mat34 w = o.t.World;
            var b = new Batch { Kind = o.k, Tris = m.Subs[o.sub], Tint = Color.white };
            string shader = o.mat.shader.name;
            Texture tex = o.k == Kind.Leaf ? o.mat.GetTexture("_LeafTex") : o.k == Kind.Glow ? o.mat.GetTexture("_MainTex") : o.k == Kind.Cloud ? o.mat.GetTexture("_CloudTex")
                        : shader == "PawAI/Model" || shader == "PawAI/Critter" || shader.StartsWith("Universal") ? o.mat.GetTexture("_BaseMap") : null;
            b.Tex = tex != null ? Load(tex) : null;
            if (shader == "PawAI/Model" || shader.StartsWith("Universal")) b.Tint = o.mat.color.linear;
            if (o.k == Kind.Unlit && o.mat.GetTexture("_BaseMap") == null) b.Tint = o.mat.color;
            if (shader == "PawAI/Model") b.Glow = o.mat.GetFloat("_Glow");
            b.HideBack = shader == "PawAI/Model" && o.mat.GetFloat("_Cull") == 2f;   // như Cull Back: vỏ hở nhìn từ trong ra thì thấy xuyên qua
            bool water = shader == "PawAI/Water";
            var vs = new V[m.Verts.Count];
            Color waterC = Color.black;
            if (water) { float[] s = Shader.Globals["_PawAISkyColor"]; waterC = new Color(s[0] * 0.8f, s[1] * 0.85f, s[2] * 0.85f); }
            if (water && o.mat.Props.TryGetValue("_ShallowColor", out float[] wc)) waterC = Color.Lerp(waterC, new Color(wc[0], wc[1], wc[2]), 0.6f);   // hồ có màu riêng (map băng)
            bool pond = b.Pond = water && !o.mat.Props.ContainsKey("_ShallowColor");
            bool any = false;
            if (o.k == Kind.Flow || o.k == Kind.Card)
            {
                b.Mode = (int)o.mat.GetFloat("_Mode");
                Color V(string n) => o.mat.Props.TryGetValue(n, out float[] q) ? new Color(q[0], q[1], q[2]) : Color.white;
                b.A = V("_ColA");
                b.B = V("_ColB");
                b.C = V("_ColC");
                b.Scale = o.mat.GetFloat("_Scale");
                b.Level = o.mat.GetFloat("_Level");
            }
            float night = Shader.Globals.TryGetValue("_PawAINight", out float[] ng) ? ng[0] : 0f;
            float[] bd = (shader == "PawAI/Grass" || shader == "PawAI/Foliage") && Shader.Globals.TryGetValue("_PawAIBoard", out float[] bg) && bg[3] > 0f ? bg : null;
            Tex dirt = m.name == "BoardBed" ? Load(new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = "file:Garden/Textures/Ground_Dirt.png" }) : null;
            for (int i = 0; i < vs.Length; i++)
            {
                Vector3 p = w.Point(m.Verts[i]);
                if (bd != null) p.y -= BoardPress(p, bd);
                if (o.k == Kind.Card)   // thẻ quay về camera, nhích ra trước (đúng Vert của shader)
                {
                    Vector4 e = m.Uv1[i];
                    Vector3 cam = (_eye - p).normalized, rt = Vector3.Cross(Vector3.up, cam).normalized;
                    p += rt * (m.Uv0[i].x * e.x) + Vector3.Cross(cam, rt) * (m.Uv0[i].y * e.y) + cam * Mathf.Min(0.3f, e.x * 0.4f);
                }
                Vector3 d = p - _eye;
                float z = Vector3.Dot(d, _fwd);
                var v = new V { Z = z, P = p };
                if (i < m.Uv0.Count) { v.U = m.Uv0[i].x; v.Vv = m.Uv0[i].y; }
                Color c = i < m.Cols.Count ? m.Cols[i] : Color.white;
                if (o.k == Kind.Card) v.Op = m.Uv1[i].z;
                if (o.k == Kind.Glow) v.Op = m.Uv1[i].x;
                else if (o.k == Kind.Lit || o.k == Kind.Leaf)
                {
                    if (water && pond && c.b < 0.05f && c.a > 0f)   // ao trong vườn: nông xanh ngọc, sâu xanh thẫm như _ShallowColor / _DeepColor của shader
                    {
                        Color deep = Color.Lerp(new Color(0.30f, 0.50f, 0.40f), new Color(0.075f, 0.27f, 0.22f), Mathf.Pow(Mathf.Clamp01(c.r), 0.75f));
                        c = new Color(deep.r * (_skyAmb.r * 0.6f + _sun.r * 0.55f), deep.g * (_skyAmb.g * 0.6f + _sun.g * 0.55f), deep.b * (_skyAmb.b * 0.6f + _sun.b * 0.55f), 1f);
                    }
                    else if (water) c = waterC;
                    else
                    {
                        Vector3 n = i < m.Normals.Count ? w.Dir(m.Normals[i]).normalized : Vector3.up;
                        if (shader == "PawAI/Terrain" && i < m.Uv1.Count) c = dirt != null ? Soil(c, m.Uv0[i].x, m.Uv1[i].z, p, dirt) : Ground(c, new Vector4(m.Uv0[i].x, m.Uv0[i].y, m.Uv1[i].x, m.Uv1[i].z));
                        float a = c.a;
                        Color raw = c;
                        c = Shade(c, p, n, o.k == Kind.Leaf || shader == "PawAI/Grass" ? 0.6f : 0.3f);
                        if (shader == "PawAI/Scenery" && i < m.Uv1.Count && m.Uv1[i].y > 0f)   // vật tự sáng (nấm, pha lê, đèn)
                        {
                            float e = m.Uv1[i].y * (0.15f + 1.2f * night);
                            c += new Color(raw.r * e, raw.g * e, raw.b * e);
                        }
                        c.a = o.k == Kind.Leaf ? 1f : a;
                    }
                }
                v.C = c;
                if (z > 0.1f)
                {
                    v.IW = 1f / z;
                    v.X = (Vector3.Dot(d, _right) / (z * _tan * _aspect) * 0.5f + 0.5f) * _w;
                    v.Y = (0.5f - Vector3.Dot(d, _up) / (z * _tan) * 0.5f) * _h;
                    if (v.X > -200f && v.X < _w + 200f && v.Y > -200f && v.Y < _h + 200f) any = true;
                }
                vs[i] = v;
            }
            b.Vs = vs;
            return any || vs.Length < 5000 ? b : null;
        }

        /// <summary>Đất: phần đất / sỏi / đá (UV1) pha màu nâu xám lên màu cỏ của đỉnh.</summary>
        private static Color Ground(Color c, Vector4 mix)
        {
            float d = Mathf.Clamp01(mix.x), r = Mathf.Clamp01(mix.y), p = Mathf.Clamp01(mix.z);
            Color o = c * Mathf.Clamp01(1f - d - r - p) + Color.Lerp(new Color(0.258f, 0.165f, 0.084f), new Color(0.42f, 0.32f, 0.19f), mix.w) * d + new Color(0.2f, 0.19f, 0.17f) * r + new Color(0.3f, 0.26f, 0.2f) * p;
            return o * (1f - Mathf.Clamp01(c.a));
        }

        /// <summary>Cỏ rạp ở bàn cờ trên đất: như PawAIBoardPress trong PawAIScenery.hlsl.</summary>
        private static float BoardPress(Vector3 p, float[] b)
        {
            float r = b[2] * 0.45f, qx = MathF.Abs(p.x - b[0]) - (b[2] - r), qz = MathF.Abs(p.z - b[1]) - (b[2] - r);
            float ox = MathF.Max(0f, qx), oz = MathF.Max(0f, qz);
            float outside = MathF.Sqrt(ox * ox + oz * oz) + MathF.Min(0f, MathF.Max(qx, qz)) - r + 0.05f * MathF.Sin(p.x * 7f + 1.3f) * MathF.Sin(p.z * 8f);
            float t = Mathf.Clamp01((outside - 0.07f) / -0.14f);
            float up = p.y - (Shader.Globals.TryGetValue("_PawAIBoardY", out float[] y) ? y[0] : 0f);
            return up > 0.6f ? 0f : (up + 0.12f) * b[3] * t * t * (3f - 2f * t);
        }

        /// <summary>Đất trơ của bàn cờ: ảnh vân đất thật + giọng đất khô / ẩm, trộn với cỏ theo độ cao như shader PawAI/Terrain.</summary>
        private static Color Soil(Color c, float soil, float tone, Vector3 p, Tex dirt)
        {
            dirt.Sample(p.x * 0.4167f, p.z * 0.4167f, out float r, out float g, out float b, out float h);
            float k = Mathf.Clamp01(MathF.Abs(tone));
            Vector3 t = tone > 0f ? new Vector3(1.75f, 2.2f, 2.45f) : new Vector3(0.3f, 0.38f, 0.42f);
            float w = soil + h * Mathf.Clamp01(soil * 6f) * 0.75f, v = 1f - soil + 0.4f * Mathf.Clamp01((1f - soil) * 6f) * 0.75f, top = MathF.Max(w, v) - 0.16f;
            float kd = MathF.Max(0f, w - top) * (soil > 0.004f ? 1f : 0f), kg = MathF.Max(0f, v - top), s = MathF.Max(1e-3f, kd + kg);
            var o = new Color(r * Mathf.Lerp(1f, t.x, k), g * Mathf.Lerp(1f, t.y, k), b * Mathf.Lerp(1f, t.z, k));
            return (o * (kd / s) + c * (kg / s)) * (1f - Mathf.Clamp01(c.a));
        }

        private Color Shade(Color a, Vector3 p, Vector3 n, float wrap)
        {
            float d = Mathf.Clamp01((Vector3.Dot(n, _toSun) + wrap) / (1f + wrap)) * 0.8f;   // 0,8: bù phần bóng lá không tính
            Color amb = n.y >= 0f ? Color.Lerp(_side, _skyAmb, n.y) : Color.Lerp(_side, _ground, -n.y);
            Color l = _sun * d + amb;
            foreach ((Vector3 at, Color c, float range) in _lights)
            {
                Vector3 to = at - p;
                float q = to.sqrMagnitude;
                if (q > range * range) continue;
                float f = q / (range * range), win = Mathf.Clamp01(1f - f * f), att = Mathf.Min(2.5f, win * win / Mathf.Max(q, 1e-4f));
                l += c * (att * Mathf.Clamp01((Vector3.Dot(n, to.normalized) + wrap) / (1f + wrap)));
            }
            return new Color(a.r * l.r, a.g * l.g, a.b * l.b, 1f);
        }

        private void Tri(in V a, in V b, in V c, Batch q, int by0, int by1)
        {
            if (a.Z <= 0.1f || b.Z <= 0.1f || c.Z <= 0.1f) return;
            float minY = MathF.Min(a.Y, MathF.Min(b.Y, c.Y)), maxY = MathF.Max(a.Y, MathF.Max(b.Y, c.Y));
            if (maxY < by0 || minY > by1 + 1) return;
            float minX = MathF.Min(a.X, MathF.Min(b.X, c.X)), maxX = MathF.Max(a.X, MathF.Max(b.X, c.X));
            if (maxX < 0f || minX > _w) return;
            float area = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
            if (MathF.Abs(area) < 1e-6f || q.HideBack && area < 0f) return;
            int x0 = Math.Max(0, (int)minX), x1 = Math.Min(_w - 1, (int)maxX), y0 = Math.Max(by0, (int)minY), y1 = Math.Min(by1, (int)maxY);
            float inv = 1f / area;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float w0 = ((b.X - px) * (c.Y - py) - (b.Y - py) * (c.X - px)) * inv, w1 = ((c.X - px) * (a.Y - py) - (c.Y - py) * (a.X - px)) * inv, w2 = 1f - w0 - w1;
                    if (w0 < 0f || w1 < 0f || w2 < 0f) continue;
                    float z = 1f / (w0 * a.IW + w1 * b.IW + w2 * c.IW);
                    int i = y * _w + x;
                    bool sky = q.Kind == Kind.Sky || q.Kind == Kind.Cloud || q.Kind == Kind.Ridge;
                    if (!sky && q.Kind != Kind.Text && z > _z[i]) continue;
                    if (q.Kind == Kind.Flow || q.Kind == Kind.Card)
                    {
                        float c0 = w0 * a.IW * z, c1 = w1 * b.IW * z, c2 = w2 * c.IW * z;
                        Flow(q, a.P * c0 + b.P * c1 + c.P * c2, c0 * a.C.r + c1 * b.C.r + c2 * c.C.r, c0 * a.C.g + c1 * b.C.g + c2 * c.C.g, c0 * a.C.b + c1 * b.C.b + c2 * c.C.b, c0 * a.C.a + c1 * b.C.a + c2 * c.C.a,
                             c0 * a.U + c1 * b.U + c2 * c.U, c0 * a.Vv + c1 * b.Vv + c2 * c.Vv, a.Op, z, i);
                        continue;
                    }
                    float k0 = w0 * a.IW * z, k1 = w1 * b.IW * z, k2 = w2 * c.IW * z;
                    float r = k0 * a.C.r + k1 * b.C.r + k2 * c.C.r, g = k0 * a.C.g + k1 * b.C.g + k2 * c.C.g, bl = k0 * a.C.b + k1 * b.C.b + k2 * c.C.b, al = k0 * a.C.a + k1 * b.C.a + k2 * c.C.a;
                    float u = k0 * a.U + k1 * b.U + k2 * c.U, v = k0 * a.Vv + k1 * b.Vv + k2 * c.Vv;
                    if (sky)
                    {
                        Vector3 dir = (_fwd + _right * ((px / _w * 2f - 1f) * _tan * _aspect) + _up * ((1f - py / _h * 2f) * _tan)).normalized;
                        Sky(q, r, g, bl, al, u, v, dir, i);
                        continue;
                    }
                    if (q.Kind == Kind.Text)
                    {
                        Bilinear(q.Tex, u, v, out float ink, out _);
                        ink *= al;
                        _r[i] += (r - _r[i]) * ink;
                        _g[i] += (g - _g[i]) * ink;
                        _b[i] += (bl - _b[i]) * ink;
                        continue;
                    }
                    if (q.Kind == Kind.Glow)
                    {
                        if (q.Tex == null) continue;
                        Bilinear(q.Tex, u, v, out float ta, out float tr);
                        float mm = ta * Mathf.Clamp01(al), op = Mathf.Clamp01(k0 * a.Op + k1 * b.Op + k2 * c.Op);
                        if (mm <= 0f) continue;
                        float peak = MathF.Max(r, MathF.Max(g, bl)) * 1.1f;
                        r += (peak - r) * tr;
                        g += (peak - g) * tr;
                        bl += (peak - bl) * tr;
                        float sa = mm * op;
                        _r[i] = r * mm + _r[i] * (1f - sa);
                        _g[i] = g * mm + _g[i] * (1f - sa);
                        _b[i] = bl * mm + _b[i] * (1f - sa);
                        continue;
                    }
                    if (q.Tex != null)
                    {
                        q.Tex.Sample(u, v, out float tr, out float tg, out float tb, out float ta);
                        if (q.Kind == Kind.Leaf)
                        {
                            if (ta < 0.4f) continue;
                            tr *= 2f;
                            tg *= 2f;
                            tb *= 2f;
                        }
                        r *= tr;
                        g *= tg;
                        bl *= tb;
                        if (q.Glow > 0f)
                        {
                            r += tr * (0.25f + tr) * 1.9f * q.Glow * 0.9f;
                            g += tg * (0.25f + tg) * 1.35f * q.Glow * 0.9f;
                            bl += tb * (0.25f + tb) * 0.8f * q.Glow * 0.9f;
                        }
                    }
                    if (q.Kind == Kind.Lit || q.Kind == Kind.Leaf)
                    {
                        float dark = Shadow(a.P * k0 + b.P * k1 + c.P * k2);
                        r *= dark;
                        g *= dark;
                        bl *= dark;
                    }
                    if (q.Pond) DuckWater(a.P * k0 + b.P * k1 + c.P * k2, ref r, ref g, ref bl);
                    r *= q.Tint.r;
                    g *= q.Tint.g;
                    bl *= q.Tint.b;
                    float fog = Mathf.Clamp01((z - _fogA) / (_fogB - _fogA));
                    _r[i] = r + (_fog.r - r) * fog;
                    _g[i] = g + (_fog.g - g) * fog;
                    _b[i] = bl + (_fog.b - bl) * fog;
                    _z[i] = z;
                }
        }

        // ------------------------------------------------------------------ gợn nước quanh vịt (đúng DuckWake + 2 dòng tô của PawAIWater.shader)

        private static readonly string[] DuckIds = { "_PawAIDuck0", "_PawAIDuck1", "_PawAIDuck2", "_PawAIDuck3" };

        private void DuckWater(Vector3 p, ref float r, ref float g, ref float b)
        {
            if (!Shader.Globals.TryGetValue("_PawAIDuckBox", out float[] box) || box[3] < 0.5f) return;
            if ((p.x - box[0]) * (p.x - box[0]) + (p.z - box[1]) * (p.z - box[1]) > box[2] * box[2]) return;
            float duck = 0f, under = 0f;
            for (int i = 0; i < (int)box[3]; i++) duck += DuckWake(p.x, p.z, Shader.Globals[DuckIds[i]], i == 0 ? 0.17f : 0.062f, i == 0 ? 0.085f : 0.038f, Time.time, ref under) * (i == 0 ? 1f : 0.7f);
            float dark = 1f + MathF.Min(duck, 0f) * 0.35f - under * 0.3f, light = MathF.Max(duck, 0f);
            float[] hor = Shader.Globals.TryGetValue("_PawAISkyHorizon", out float[] h) ? h : Shader.Globals["_PawAISkyColor"];
            r = r * dark + (hor[0] * 0.2f + _sun.r * 0.07f) * light;
            g = g * dark + (hor[1] * 0.2f + _sun.g * 0.07f) * light;
            b = b * dark + (hor[2] * 0.2f + _sun.b * 0.07f) * light;
        }

        private static float DuckWake(float x, float z, float[] k, float bx, float by, float t, ref float under)
        {
            float dx = x - k[0], dz = z - k[1], s = MathF.Max(MathF.Sqrt(k[2] * k[2] + k[3] * k[3]), 0.05f), fx = k[2] / s, fz = k[3] / s;
            float a = dx * fx + dz * fz, b = dx * fz - dz * fx;
            float e = MathF.Sqrt(a * a / (bx * bx) + b * b / (by * by)), gap = MathF.Max((e - 1f) * by, 0f);
            float near = e < 0.9f ? 0f : MathF.Cos(gap * 95f - t * (3f + s * 4f)) * MathF.Exp(-gap * 20f) * (0.45f + 0.55f * s);
            under = MathF.Max(under, Mathf.Clamp01(1.7f - e * 0.85f));
            float tail = a + bx * 0.55f, far = MathF.Sqrt(tail * tail + b * b), wide = by * 0.9f + far * 0.35f, u = Mathf.Clamp01(-tail / (bx * 0.5f));
            float soft = MathF.Cos(far * 46f - t * 5f) * MathF.Exp(-b * b / (wide * wide)) * MathF.Exp(-far / bx * 2.2f) * u * u * (3f - 2f * u) * Mathf.Clamp01(s * 1.4f - 0.3f) * 0.5f;
            return near * 0.6f + soft * 0.6f;
        }

        // ------------------------------------------------------------------ bóng nắng (1 ảnh độ sâu quanh bãi, chỉ khi ShadowAt được đặt)

        public static Vector3? ShadowAt;
        private const int ShadowSize = 1400;
        private const float ShadowHalf = 20f;
        private float[] _shadow;
        private Vector3 _sx, _sy;

        private void Shadows(List<(Mesh m, Transform t, Material mat, int sub, Kind k)> solid, Batch[] ready)
        {
            _shadow = null;
            if (ShadowAt == null) return;
            _sx = Vector3.Cross(Vector3.up, _toSun).normalized;
            _sy = Vector3.Cross(_toSun, _sx);
            var map = new float[ShadowSize * ShadowSize];
            Array.Fill(map, -1e9f);
            for (int q = 0; q < ready.Length; q++)
            {
                if (ready[q] == null || ready[q].Kind == Kind.Flow || solid[q].m.name == "LandGround" || solid[q].mat.shader.name == "PawAI/Terrain" || solid[q].mat.shader.name == "PawAI/Grass") continue;
                V[] vs = ready[q].Vs;
                List<int> tr = ready[q].Tris;
                for (int t = 0; t + 2 < tr.Count; t += 3)
                {
                    Vector3 a = Sun(vs[tr[t]].P), b = Sun(vs[tr[t + 1]].P), c = Sun(vs[tr[t + 2]].P);
                    float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                    if (MathF.Abs(area) < 1e-6f) continue;
                    int x0 = Math.Max(0, (int)MathF.Min(a.x, MathF.Min(b.x, c.x))), x1 = Math.Min(ShadowSize - 1, (int)MathF.Max(a.x, MathF.Max(b.x, c.x)) + 1);
                    int y0 = Math.Max(0, (int)MathF.Min(a.y, MathF.Min(b.y, c.y))), y1 = Math.Min(ShadowSize - 1, (int)MathF.Max(a.y, MathF.Max(b.y, c.y)) + 1);
                    for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float w0 = ((b.x - x) * (c.y - y) - (b.y - y) * (c.x - x)) / area, w1 = ((c.x - x) * (a.y - y) - (c.y - y) * (a.x - x)) / area, w2 = 1f - w0 - w1;
                        if (w0 < 0f || w1 < 0f || w2 < 0f) continue;
                        float d = w0 * a.z + w1 * b.z + w2 * c.z;
                        if (d > map[y * ShadowSize + x]) map[y * ShadowSize + x] = d;
                    }
                }
            }
            _shadow = map;
        }

        private Vector3 Sun(Vector3 p)
        {
            Vector3 d = p - ShadowAt.Value;
            float k = ShadowSize / (2f * ShadowHalf);
            return new Vector3((Vector3.Dot(d, _sx) + ShadowHalf) * k, (Vector3.Dot(d, _sy) + ShadowHalf) * k, Vector3.Dot(d, _toSun));
        }

        private float Shadow(Vector3 p)
        {
            if (_shadow == null) return 1f;
            Vector3 s = Sun(p);
            int x = (int)s.x, y = (int)s.y, hit = 0;
            if (x < 2 || y < 2 || x > ShadowSize - 3 || y > ShadowSize - 3) return 1f;
            for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
                if (_shadow[(y + j * 2) * ShadowSize + x + i * 2] > s.z + 0.16f) hit++;
            float amb = _skyAmb.g + _side.g * 0.3f, full = amb + _sun.g * 0.8f * Mathf.Max(0.15f, _toSun.y);
            return Mathf.Lerp(1f, amb / full, hit / 9f * 0.85f);
        }

        // ------------------------------------------------------------------ ArenaFlow gần đúng (nhiễu Perlin thay ảnh nhiễu)

        private static float N(float x, float y) => PawAI.Garden.TerrainMath.Fbm(x * 9f, y * 9f, 3, 7);

        private void Flow(Batch q, Vector3 p, float r, float g, float b, float al, float u, float v, float shape, float z, int i)
        {
            float fog = Mathf.Clamp01((z - _fogA) / (_fogB - _fogA));
            void Put(Color c, float cover, float haze)
            {
                c = Color.Lerp(c, _fog, haze);
                _r[i] = c.r * cover + _r[i] * (1f - cover);
                _g[i] = c.g * cover + _g[i] * (1f - cover);
                _b[i] = c.b * cover + _b[i] * (1f - cover);
            }
            float S(float a, float e, float x) { float t = Mathf.Clamp01((x - a) / (e - a)); return t * t * (3f - 2f * t); }
            if (q.Mode == 0)
            {
                float x = p.x * q.Scale, y = p.z * q.Scale, wx = N(x * 0.5f, y * 0.5f) - 0.5f, wy = N(x * 0.5f + 3f, y * 0.5f + 1f) - 0.5f;
                x += wx * 0.6f;
                y += wy * 0.6f;
                float vein = Mathf.Clamp01(1f - MathF.Abs(N(x * 0.85f, y * 0.85f) - 0.5f) * 11f), thin = Mathf.Clamp01(1f - MathF.Abs(N(x * 1.9f + 5f, y * 1.9f) - 0.5f) * 9f);
                float hot = Mathf.Clamp01((N(x * 0.33f + 8f, y * 0.33f) - 0.5f) * 4f + r * 0.6f), k = Mathf.Clamp01(vein * vein * 0.85f + thin * thin * 0.4f + 0.15f * hot + hot * hot * 0.62f);
                Put(Color.Lerp(Color.Lerp(q.C, q.B, S(0.03f, 0.45f, k)), q.A, S(0.5f, 1f, k)), 1f, fog);
                _z[i] = z;
            }
            else if (q.Mode == 1)
            {
                float x = p.x * q.Scale, y = p.z * q.Scale;
                float H(float a, float e) => N(a * 0.4f, e * 0.4f) * 0.55f + N(a * 0.95f + 4f, e * 0.95f) * 0.32f + N(a * 2.3f, e * 2.3f) * 0.13f;
                float h = H(x, y), lit = Mathf.Clamp01(0.45f + (h - H(x + 0.05f, y + 0.03f)) * 5.5f);
                Put(Color.Lerp(Color.Lerp(q.C, q.B, S(0.34f, 0.62f, h)), q.A, lit * S(0.4f, 0.68f, h)), 1f, fog);
                _z[i] = z;
            }
            else if (q.Mode == 2)
            {
                float x = u * 2f - 1f, y = (v * 2f - 1f) * 1.15f, rr = MathF.Sqrt(x * x + y * y), an = MathF.Atan2(y, x) + rr * 3.2f;
                float s = Mathf.Clamp01((N(MathF.Cos(an) * 0.35f + 2f, MathF.Sin(an) * 0.35f + rr * 0.25f) * 1.15f - 0.38f) * 2.4f), core = Mathf.Clamp01(1f - rr * 0.95f);
                Color c = Color.Lerp(q.C, q.B, s * (0.35f + 0.65f * q.Level)) + q.A * (s * s * 0.87f + core * core * 1.4f * q.Level);
                Put(c, 0.95f, 0f);
            }
            else
            {
                float rr = MathF.Sqrt(u * u + v * v), soft = Mathf.Clamp01(1f - rr), k = al * 8f * q.Level;
                if (shape < 0.5f) k *= soft * soft * (0.35f + 0.65f * soft) * (1f - fog);
                else if (shape > 5.5f && shape < 6.5f) k *= soft * soft * (0.25f * soft + S(0.44f, 0.66f, N(MathF.Atan2(v, u) * 0.6f, 0.3f)) * 0.7f) * (1f - fog);
                else k *= soft * soft * soft + 0.5f * Mathf.Clamp01(1f - MathF.Abs(u) * 9f) * soft * soft + 0.5f * Mathf.Clamp01(1f - MathF.Abs(v) * 9f) * soft * soft;
                _r[i] += r * k;
                _g[i] += g * k;
                _b[i] += b * k;
            }
        }

        private static void Bilinear(Tex t, float u, float v, out float a, out float r)
        {
            float x = Math.Clamp(u * t.W - 0.5f, 0f, t.W - 1.001f), y = Math.Clamp(v * t.H - 0.5f, 0f, t.H - 1.001f);
            int x0 = (int)x, y0 = (int)y, i = y0 * t.W + x0;
            float fx = x - x0, fy = y - y0;
            float L(float[] q) => (q[i] + (q[i + 1] - q[i]) * fx) * (1 - fy) + (q[i + t.W] + (q[i + t.W + 1] - q[i + t.W]) * fx) * fy;
            a = L(t.A);
            r = L(t.R);
        }

        // ------------------------------------------------------------------ trời (PawAISky.shader rút gọn: dải màu, sao, trăng; không có ngân hà)

        private static float Hash(float a, float b, int k) { float s = MathF.Sin(a * 127.1f + b * 311.7f + k * 74.7f) * 43758.547f; return s - MathF.Floor(s); }

        private void Sky(Batch q, float r, float g, float b, float a, float u, float v, Vector3 d, int i)
        {
            float[] hor = Shader.Globals["_PawAISkyHorizon"], top = Shader.Globals["_PawAISkyTop"], tint = Shader.Globals["_PawAICloudTint"], moon = Shader.Globals["_PawAIMoon"];
            if (q.Kind == Kind.Cloud)
            {
                if (q.Tex == null) return;
                q.Tex.Sample(u, v, out _, out _, out _, out float ta);
                float rx = Mathf.Clamp01(MathF.Min(u, 1f - u) * 7f), ry = Mathf.Clamp01(MathF.Min(v, 1f - v) * 5f), k = ta * rx * ry * (3f - 2f * rx) * rx * 0.92f * a;
                _r[i] += (tint[0] - _r[i]) * k;
                _g[i] += (tint[1] - _g[i]) * k;
                _b[i] += (tint[2] - _b[i]) * k;
                return;
            }
            if (q.Kind == Kind.Ridge)
            {
                float s = Mathf.Clamp01((r - 0.03f) / 0.87f);
                s = s * s * (3f - 2f * s) * b;
                float[] body = { 0.46f, 0.6f, 0.62f };
                float Mix(int c) => hor[c] + ((hor[c] + (top[c] - hor[c]) * 0.55f) * body[c] + (c == 0 ? _sun.r : c == 1 ? _sun.g : _sun.b) * 0.03f - hor[c]) * s;
                _r[i] = Mix(0);
                _g[i] = Mix(1);
                _b[i] = Mix(2);
                return;
            }
            float h = MathF.Pow(Mathf.Clamp01(r), 0.55f), sr = hor[0] + (top[0] - hor[0]) * h, sg = hor[1] + (top[1] - hor[1]) * h, sb = hor[2] + (top[2] - hor[2]) * h;
            float stars = Shader.Globals["_PawAIStars"][0];
            if (stars > 0.01f)
            {
                float gx = d.x / (1f + MathF.Max(d.y, -0.5f)) * 42f, gy = d.z / (1f + MathF.Max(d.y, -0.5f)) * 42f, ix = MathF.Floor(gx), iy = MathF.Floor(gy);
                float m = Hash(ix, iy, 0);
                if (m > 0.62f && d.y > 0.05f)
                {
                    m = (m - 0.62f) / 0.38f;
                    float ex = gx - ix - 0.2f - 0.6f * Hash(ix, iy, 1), ey = gy - iy - 0.2f - 0.6f * Hash(ix, iy, 2), rad = 0.045f + 0.03f * m, s = MathF.Exp(-(ex * ex + ey * ey) / (rad * rad)) * (0.3f + 1.3f * m * m * m) * stars;
                    sr += s;
                    sg += s;
                    sb += s * 1.1f;
                }
                float da = (d - new Vector3(moon[0], moon[1], moon[2])).magnitude, mk = moon[3];
                float disc = Mathf.Clamp01((0.034f - da) * 400f) * mk, halo = MathF.Exp(-da * 8f) * mk;
                sr += 0.2f * halo;
                sg += 0.25f * halo;
                sb += 0.38f * halo;
                sr += (1f - sr) * disc;
                sg += (0.97f - sg) * disc;
                sb += (0.88f - sb) * disc;
            }
            _r[i] = sr;
            _g[i] = sg;
            _b[i] = sb;
        }

        // ------------------------------------------------------------------ hậu kỳ

        public byte[] Finish(float bloom, float saturation)
        {
            int w = _w / _ss, h = _h / _ss, n = w * h;
            var c = new[] { new float[n], new float[n], new float[n] };
            var src = new[] { _r, _g, _b };
            Parallel.For(0, 3, k =>
            {
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float s = 0f;
                        for (int j = 0; j < _ss; j++) for (int i = 0; i < _ss; i++) s += src[k][(y * _ss + j) * _w + x * _ss + i];
                        c[k][y * w + x] = s / (_ss * _ss);
                    }
            });
            var hot = new[] { new float[n], new float[n], new float[n] };
            for (int i = 0; i < n; i++)
            {
                float l = MathF.Max(c[0][i], MathF.Max(c[1][i], c[2][i])), k = l > 1.05f ? (l - 1.05f) / l : 0f;
                for (int q = 0; q < 3; q++) hot[q][i] = c[q][i] * k;
            }
            var acc = new[] { new float[n], new float[n], new float[n] };
            Parallel.For(0, 3, q => { foreach (int rad in new[] { 2, 7, 18 }) { float[] b = Blur(hot[q], w, h, rad); for (int i = 0; i < n; i++) acc[q][i] += b[i] / 3f; } });
            var o = new byte[n * 3];
            for (int i = 0; i < n; i++)
            {
                float r = Tone(c[0][i] + acc[0][i] * bloom), g = Tone(c[1][i] + acc[1][i] * bloom), b = Tone(c[2][i] + acc[2][i] * bloom), l = r * 0.2126f + g * 0.7152f + b * 0.0722f, s = 1f + saturation / 100f;
                o[i * 3] = Byte(l + (r - l) * s);
                o[i * 3 + 1] = Byte(l + (g - l) * s);
                o[i * 3 + 2] = Byte(l + (b - l) * s);
            }
            return o;
        }

        private static byte Byte(float x) { x = Mathf.Clamp01(x); x = x <= 0.0031308f ? x * 12.92f : 1.055f * MathF.Pow(x, 1f / 2.4f) - 0.055f; return (byte)(x * 255f + 0.5f); }

        private static float[] Blur(float[] s, int w, int h, int rad)
        {
            float[] o = s;
            for (int pass = 0; pass < 2; pass++)
            {
                float[] t = new float[s.Length], q = new float[s.Length];
                for (int y = 0; y < h; y++)
                {
                    float sum = 0f;
                    for (int x = -rad; x < w; x++)
                    {
                        if (x + rad < w) sum += o[y * w + x + rad];
                        if (x - rad - 1 >= 0) sum -= o[y * w + x - rad - 1];
                        if (x >= 0) t[y * w + x] = sum / (2 * rad + 1);
                    }
                }
                for (int x = 0; x < w; x++)
                {
                    float sum = 0f;
                    for (int y = -rad; y < h; y++)
                    {
                        if (y + rad < h) sum += t[(y + rad) * w + x];
                        if (y - rad - 1 >= 0) sum -= t[(y - rad - 1) * w + x];
                        if (y >= 0) q[y * w + x] = sum / (2 * rad + 1);
                    }
                }
                o = q;
            }
            return o;
        }

        private static float Tone(float x)
        {
            x *= 1.0718f;
            const float white = 5.3f;
            float ws = 1f / Curve(white);
            return Math.Clamp(Curve(x * ws) * ws, 0f, 1f);
        }

        private static float Curve(float x) => (x * (0.2f * x + 0.24f * 0.29f) + 0.272f * 0.02f) / (x * (0.2f * x + 0.29f) + 0.272f * 0.3f) - 0.02f / 0.3f;
    }
}
