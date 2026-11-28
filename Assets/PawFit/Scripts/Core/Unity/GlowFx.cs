using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PawFit.Core.Unity
{
    /// <summary>Hình của 1 hạt sáng = 1 ô trong tấm texture tạo bằng code.</summary>
    public enum GlowShape { Dot = 0, Ring = 1, Streak = 2, Star = 3 }

    /// <summary>Mặt hạt quay về đâu: về camera / nằm phẳng trên đất / kéo dài theo hướng bay / kéo dài theo 1 đoạn cố định (tia).</summary>
    public enum GlowFacing { Camera = 0, Ground = 1, Velocity = 2, Axis = 3 }

    /// <summary>Thông số 1 hạt sáng lúc phát ra. Màu là màu HDR: lớn hơn 1 thì Bloom làm tỏa sáng.</summary>
    public struct Glow
    {
        public Vector3 Pos, Vel;
        public Color Color, EndColor;
        public float Size, EndSize, Life;

        /// <summary>Lực cản (1/giây): hạt chậm dần. Gravity &gt; 0: rơi xuống, &lt; 0: bay lên (lửa, khói).</summary>
        public float Drag, Gravity;

        /// <summary>Velocity / Ground: hạt dài gấp mấy lần bề rộng (tia lửa văng, vệt đỏ báo đòn nằm trên đất theo hướng Angle).</summary>
        public float Stretch;

        /// <summary>Góc (độ) + tốc độ xoay (độ / giây) — hạt quay về camera hoặc nằm trên đất.</summary>
        public float Angle, Spin;

        /// <summary>Phần đầu đời (0..1) hiện dần lên; 0 = hiện ngay.</summary>
        public float FadeIn;

        /// <summary>Độ đục 0..1: 0 = cộng sáng thuần (tia lửa, lõi sáng); &gt; 0 = che bớt nền (thân lửa, nước, khói tối) — rõ màu trên nền sáng.</summary>
        public float Opacity;

        public GlowShape Shape;
        public GlowFacing Facing;

        /// <summary>Facing = Axis: đoạn thẳng (thế giới) mà hạt phủ kín từ đầu này tới đầu kia, Pos là điểm giữa.</summary>
        public Vector3 Axis;

        /// <summary>Đi theo vật này (Pos là vị trí so với vật) — vd vòng khiên bám theo thú đang lao tới.</summary>
        public Transform Follow;
    }

    /// <summary>
    /// Hạt sáng cộng màu cho hiệu ứng chiêu (Phase 11.2). Mọi hạt gom vào 1 mesh động, vẽ 1 lần bằng shader "PawFit/GlowAdd"
    /// (Resources/Shaders): nhẹ cho điện thoại. Mỗi hạt là 1 tấm vuông quay về camera (hoặc nằm trên đất / kéo dài thành vệt),
    /// màu HDR + Bloom => phát sáng. Không có shader (lỗi biên dịch) thì không vẽ gì, chỉ báo 1 lần.
    /// Chỉ là hình: không ảnh hưởng luật trận.
    /// </summary>
    public sealed class GlowFx : MonoBehaviour
    {
        private const int Cells = 4;
        private const int CellPixels = 64;
        private const float Inset = 0.5f / (CellPixels * Cells);

        private struct Particle
        {
            public Glow G;
            public float Age;
        }

        private static Material _material;
        private static bool _warned;

        private Particle[] _p;
        private int _count;
        private Mesh _mesh;
        private readonly List<Vector3> _verts = new List<Vector3>();
        private readonly List<Color> _cols = new List<Color>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<Vector2> _opacity = new List<Vector2>();
        private readonly List<int> _tris = new List<int>();
        private readonly List<Glow> _now = new List<Glow>();

        /// <summary>Có shader để vẽ (false = bỏ qua mọi lệnh phát hạt).</summary>
        public bool Ready { get; private set; }

        /// <summary>Hạt chạy nhanh / chậm theo trận (Mode Huấn luyện 0,75×). Khựng hình / slow-mo đã theo Time.timeScale.</summary>
        public float TimeScale { get; set; } = 1f;

        public int Count => _count;

        public static GlowFx Create(Transform parent, int capacity = 1400)
        {
            var go = new GameObject("GlowFx");
            go.transform.SetParent(parent, false);
            var fx = go.AddComponent<GlowFx>();
            fx.Init(capacity);
            return fx;
        }

        private void Init(int capacity)
        {
            transform.position = Vector3.zero;   // đỉnh tính bằng tọa độ thế giới
            transform.rotation = Quaternion.identity;
            _p = new Particle[capacity < 16 ? 16 : capacity];
            _mesh = new Mesh { name = "GlowFx" };
            _mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var r = gameObject.AddComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            Material m = SharedMaterial();
            Ready = m != null;
            if (Ready) r.sharedMaterial = m;
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }

        /// <summary>Phát 1 hạt. Đầy chỗ thì bỏ (không bao giờ quá `capacity` hạt).</summary>
        public void Emit(Glow g)
        {
            if (!Ready || g.Life <= 0f || _count >= _p.Length) return;
            if (g.Stretch <= 0f) g.Stretch = 1f;
            _p[_count++] = new Particle { G = g };
        }

        /// <summary>
        /// Vẽ 1 tấm CHỈ trong frame này (gọi mỗi frame từ Update): khiên, tia, vòng dưới chân bám theo thú đang chạy.
        /// Size / Color dùng y nguyên (không đổi theo đời hạt).
        /// </summary>
        public void Draw(Glow g)
        {
            if (!Ready || _now.Count >= _p.Length) return;
            if (g.Stretch <= 0f) g.Stretch = 1f;
            g.FadeIn = 0f;
            g.Life = 1f;
            g.EndSize = g.Size;
            g.EndColor = g.Color;
            _now.Add(g);
        }

        /// <summary>Xóa hết hạt (vd lúc rời màn đấu).</summary>
        public void Clear()
        {
            _count = 0;
            _now.Clear();
        }

        // ------------------------------------------------------------------ hiệu ứng hay dùng

        /// <summary>Chùm hạt văng tứ phía. streaks = tia lửa kéo dài theo hướng bay.</summary>
        public void Burst(Vector3 at, Color color, int count, float speed, float size, float life, Color? end = null,
                          float gravity = 0f, float drag = 2.5f, bool streaks = false, GlowShape shape = GlowShape.Dot, float opacity = 0f)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = RandomDirection();
                Emit(new Glow
                {
                    Pos = at,
                    Vel = dir * (speed * Random.Range(0.45f, 1f)),
                    Color = color,
                    EndColor = end ?? color,
                    Size = size * Random.Range(0.7f, 1.25f),
                    EndSize = streaks ? size * 0.3f : 0f,
                    Life = life * Random.Range(0.65f, 1.1f),
                    Gravity = gravity,
                    Drag = drag,
                    Stretch = streaks ? 4.5f : 1f,
                    Shape = streaks ? GlowShape.Streak : shape,
                    Facing = streaks ? GlowFacing.Velocity : GlowFacing.Camera,
                    Angle = Random.Range(0f, 360f),
                    Opacity = opacity,
                });
            }
        }

        /// <summary>Chớp sáng to, tắt nhanh (lúc đòn chạm).</summary>
        public void Flash(Vector3 at, Color color, float size, float life = 0.14f, Transform follow = null)
        {
            Emit(new Glow { Pos = at, Color = color, EndColor = color, Size = size, EndSize = size * 1.25f, Life = life, Shape = GlowShape.Dot, Follow = follow });
        }

        /// <summary>Vòng sáng loang ra (sóng xung kích). ground = nằm phẳng trên đất.</summary>
        public void Ring(Vector3 at, Color color, float from, float to, float life, bool ground = false, Transform follow = null)
        {
            Emit(new Glow
            {
                Pos = at, Color = color, EndColor = Hdr(color, 0.6f), Size = from, EndSize = to, Life = life,
                Shape = GlowShape.Ring, Facing = ground ? GlowFacing.Ground : GlowFacing.Camera, Follow = follow, Opacity = 0.15f,
            });
        }

        /// <summary>Tia sáng phủ kín đoạn a → b, bề rộng `width` co dần về `endWidth`.</summary>
        public void Beam(Vector3 a, Vector3 b, Color color, float width, float life, float endWidth = 0f, Color? end = null)
        {
            Emit(new Glow
            {
                Pos = (a + b) * 0.5f, Axis = b - a, Color = color, EndColor = end ?? color, Size = width, EndSize = endWidth,
                Life = life, Shape = GlowShape.Streak, Facing = GlowFacing.Axis,
            });
        }

        /// <summary>Sao lấp lánh 4 cánh.</summary>
        public void Twinkle(Vector3 at, Color color, float size, float life = 0.4f, float spin = 90f)
        {
            Emit(new Glow
            {
                Pos = at, Color = color, EndColor = color, Size = size * 0.4f, EndSize = size, Life = life, FadeIn = 0.25f,
                Shape = GlowShape.Star, Angle = Random.Range(0f, 90f), Spin = spin,
            });
        }

        /// <summary>Hướng ngẫu nhiên đều trên mặt cầu.</summary>
        public static Vector3 RandomDirection()
        {
            float z = Random.Range(-1f, 1f), a = Random.Range(0f, Mathf.PI * 2f), r = Mathf.Sqrt(Mathf.Max(0f, 1f - z * z));
            return new Vector3(r * Mathf.Cos(a), r * Mathf.Sin(a), z);
        }

        /// <summary>Màu HDR: nhân độ sáng (giữ alpha).</summary>
        public static Color Hdr(Color c, float intensity) => new Color(c.r * intensity, c.g * intensity, c.b * intensity, c.a);

        // ------------------------------------------------------------------ chạy + dựng mesh

        private void LateUpdate()
        {
            if (!Ready) return;
            float dt = Time.deltaTime * Mathf.Max(0f, TimeScale);
            Camera cam = Camera.main;
            Vector3 camRight = cam != null ? cam.transform.right : Vector3.right;
            Vector3 camUp = cam != null ? cam.transform.up : Vector3.up;
            Vector3 camFwd = cam != null ? cam.transform.forward : Vector3.forward;
            _verts.Clear();
            _cols.Clear();
            _uvs.Clear();
            _opacity.Clear();
            _tris.Clear();
            int alive = 0;
            for (int i = 0; i < _count; i++)
            {
                Particle p = _p[i];
                p.Age += dt;
                if (p.Age >= p.G.Life) continue;
                p.G.Vel.y -= p.G.Gravity * dt;
                if (p.G.Drag > 0f) p.G.Vel *= Mathf.Exp(-p.G.Drag * dt);
                p.G.Pos += p.G.Vel * dt;
                p.G.Angle += p.G.Spin * dt;
                _p[alive++] = p;
                AddQuad(p, camRight, camUp, camFwd);
            }
            _count = alive;
            foreach (Glow g in _now) AddQuad(new Particle { G = g }, camRight, camUp, camFwd);
            _now.Clear();
            _mesh.Clear();
            if (_verts.Count == 0) return;
            _mesh.SetVertices(_verts);
            _mesh.SetColors(_cols);
            _mesh.SetUVs(0, _uvs);
            _mesh.SetUVs(1, _opacity);
            _mesh.SetTriangles(_tris, 0);   // tự tính lại khung bao
        }

        private void AddQuad(in Particle p, Vector3 camRight, Vector3 camUp, Vector3 camFwd)
        {
            Glow g = p.G;
            float t = Mathf.Clamp01(p.Age / g.Life);
            float size = Mathf.Lerp(g.Size, g.EndSize, t);
            if (size <= 0.0005f && g.Facing != GlowFacing.Axis) return;
            Color c = Color.Lerp(g.Color, g.EndColor, t);
            float fadeIn = g.FadeIn > 0f ? Mathf.Clamp01(t / g.FadeIn) : 1f;
            float fadeOut = 1f - Smooth(Mathf.Clamp01((t - 0.35f) / 0.65f));   // giữ sáng 1/3 đầu đời rồi mờ dần
            c.a *= fadeIn * fadeOut;
            if (c.a <= 0.002f) return;
            Vector3 center = g.Follow != null ? g.Follow.position + g.Pos : g.Pos;
            Vector3 ax, ay;   // nửa cạnh ngang / dọc của tấm
            switch (g.Facing)
            {
                case GlowFacing.Ground:   // nằm phẳng trên đất; Stretch > 1 = vệt dài theo hướng Angle (độ, 0 = +x, 90 = +z)
                    Rotate(Vector3.right, Vector3.forward, g.Angle, out ax, out ay);
                    ax *= size * 0.5f * g.Stretch;
                    ay *= size * 0.5f;
                    break;
                case GlowFacing.Velocity:
                {
                    Vector3 dir = OnScreen(g.Vel, camFwd, out float len);
                    if (len < 1e-5f) dir = camRight;
                    ax = dir * (size * g.Stretch * 0.5f);
                    ay = Normalized(Cross(camFwd, dir)) * (size * 0.5f);
                    break;
                }
                case GlowFacing.Axis:
                {
                    Vector3 dir = OnScreen(g.Axis, camFwd, out float len);
                    if (len < 1e-5f) return;
                    ax = dir * (len * 0.5f);
                    ay = Normalized(Cross(camFwd, dir)) * (Mathf.Max(0f, size) * 0.5f);
                    break;
                }
                default:
                    Rotate(camRight, camUp, g.Angle, out ax, out ay);
                    ax *= size * 0.5f;
                    ay *= size * 0.5f;
                    break;
            }
            int b = _verts.Count;
            _verts.Add(center - ax - ay);
            _verts.Add(center - ax + ay);
            _verts.Add(center + ax + ay);
            _verts.Add(center + ax - ay);
            float u0 = (int)g.Shape / (float)Cells + Inset, u1 = ((int)g.Shape + 1) / (float)Cells - Inset;
            _uvs.Add(new Vector2(u0, 0f));
            _uvs.Add(new Vector2(u0, 1f));
            _uvs.Add(new Vector2(u1, 1f));
            _uvs.Add(new Vector2(u1, 0f));
            var op = new Vector2(Mathf.Clamp01(g.Opacity), 0f);
            for (int k = 0; k < 4; k++)
            {
                _cols.Add(c);
                _opacity.Add(op);
            }
            _tris.Add(b);
            _tris.Add(b + 1);
            _tris.Add(b + 2);
            _tris.Add(b);
            _tris.Add(b + 2);
            _tris.Add(b + 3);
        }

        private static float Smooth(float t) => t * t * (3f - 2f * t);

        private static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;

        private static Vector3 Cross(Vector3 a, Vector3 b) =>
            new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);

        private static Vector3 Normalized(Vector3 v)
        {
            float m = Mathf.Sqrt(Dot(v, v));
            return m > 1e-6f ? v / m : Vector3.zero;
        }

        /// <summary>Hướng của `v` trên mặt màn hình (bỏ phần dọc theo hướng nhìn); `len` = độ dài phần đó.</summary>
        private static Vector3 OnScreen(Vector3 v, Vector3 camFwd, out float len)
        {
            Vector3 s = v - camFwd * Dot(v, camFwd);
            len = Mathf.Sqrt(Dot(s, s));
            return len > 1e-6f ? s / len : Vector3.zero;
        }

        private static void Rotate(Vector3 x, Vector3 y, float deg, out Vector3 rx, out Vector3 ry)
        {
            float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            rx = x * c + y * s;
            ry = y * c - x * s;
        }

        // ------------------------------------------------------------------ vật liệu + texture

        private static Material SharedMaterial()
        {
            if (_material != null) return _material;
            Shader sh = Shader.Find("PawFit/GlowAdd");
            if (sh == null || !sh.isSupported)
            {
                if (!_warned) Debug.LogWarning("[PawFit] Không có shader PawFit/GlowAdd (Resources/Shaders/GlowAdd.shader) — hiệu ứng phát sáng tắt.");
                _warned = true;
                return null;
            }
            _material = new Material(sh) { name = "GlowFx" };
            _material.SetTexture("_MainTex", BuildAtlas());
            return _material;
        }

        /// <summary>Tấm 256×64: chấm mềm | vòng | vệt | sao 4 cánh (chỉ kênh alpha có nghĩa).</summary>
        private static Texture2D BuildAtlas()
        {
            const int s = CellPixels, w = CellPixels * Cells;
            var tex = new Texture2D(w, s, TextureFormat.RGBA32, false)
            {
                name = "GlowAtlas",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var px = new Color32[w * s];
            for (int cell = 0; cell < Cells; cell++)
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        float u = (x + 0.5f) / s * 2f - 1f, v = (y + 0.5f) / s * 2f - 1f;
                        float a = Mathf.Clamp01(Mask(cell, u, v));
                        px[y * w + cell * s + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                    }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        /// <summary>Độ đậm tại (u, v) ∈ [-1, 1]² của từng ô. Mép ô luôn về 0 (không lem sang ô bên cạnh).</summary>
        private static float Mask(int cell, float u, float v)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            float edge = Mathf.Clamp01((1f - r) * 6f);
            switch (cell)
            {
                case 0:   // chấm mềm: lõi sáng + quầng mờ (không cắt phẳng ở giữa => không thành đĩa cứng)
                    return (Mathf.Exp(-r * r * 9f) * 0.7f + Mathf.Exp(-r * r * 2.6f) * 0.35f) * edge;
                case 1:   // vòng mảnh + chút sáng bên trong
                {
                    float d = (r - 0.74f) / 0.12f;
                    return (Mathf.Exp(-d * d) + Mathf.Exp(-r * r * 2.5f) * 0.07f) * edge;
                }
                case 2:   // vệt: mềm theo bề ngang, thon dần 2 đầu
                {
                    float across = Mathf.Exp(-v * v * 7f);
                    float along = Mathf.Clamp01((1f - Mathf.Abs(u)) * 4f);
                    return across * along * Mathf.Clamp01((1f - Mathf.Abs(v)) * 6f);
                }
                default:   // sao 4 cánh
                {
                    float ax = Mathf.Abs(u), ay = Mathf.Abs(v);
                    float arms = Mathf.Exp(-ax * 16f) * Mathf.Exp(-ay * 2.4f) + Mathf.Exp(-ay * 16f) * Mathf.Exp(-ax * 2.4f);
                    return Mathf.Min(1f, arms + Mathf.Exp(-r * r * 18f)) * edge;
                }
            }
        }
    }
}
