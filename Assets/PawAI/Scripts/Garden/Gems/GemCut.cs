using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>1 đỉnh đã chiếu lên mặt phẳng giao diện (bán kính viên đá = 1, y hướng lên) và đã có màu.</summary>
    public struct GemVert
    {
        public float X, Y, R, G, B, A;
    }

    /// <summary>1 mặt đá đang hắt thẳng ánh đèn vào mắt: chỗ nở tia lấp lánh.</summary>
    public struct GemFlash
    {
        public float X, Y, Power;
    }

    /// <summary>
    /// Viên đá chọn hệ mài 3D (Dat 2/1 "Làm hiệu ứng đá xoay vòng và lấp lánh. Tạo cảm giác luxury và premium"). Cùng dáng, cùng dải màu với icon ở Tools/Icons/paint_gems.py
    /// nhưng là khối thật, mài cả 2 mặt: xoay tới đâu, từng mặt cắt tự bắt ánh đèn studio tới đó, nhìn xuyên thấy các mặt cắt phía sau. C# thuần, không cần shader hay ảnh.
    /// </summary>
    public sealed class GemCut
    {
        private const float Girdle = 0.045f, Eye = 5.2f;

        private readonly Vector3[] _p;
        private readonly int[] _t;
        private readonly Vector3[] _n;
        private readonly float[] _seed;
        private readonly int[] _ea, _eb, _e0, _e1;   // cạnh: 2 đỉnh + 2 mặt 2 bên
        private readonly bool[] _crease;
        private readonly Vector3[] _ramp;

        // đồ dùng lại mỗi lần dựng: không cấp phát khi đang xoay
        private readonly Vector3[] _q, _m;
        private readonly float[] _key;
        private readonly int[] _order;

        public readonly List<GemVert> Verts = new List<GemVert>(1024);
        public readonly List<int> Tris = new List<int>(2048);
        public readonly List<GemFlash> Flashes = new List<GemFlash>(8);

        public int Facets => _n.Length;

        // ------------------------------------------------------------------ dáng đá

        private static readonly Dictionary<AdultForm, GemCut> Cuts = new Dictionary<AdultForm, GemCut>();

        public static GemCut Of(AdultForm f)
        {
            if (Cuts.TryGetValue(f, out GemCut c)) return c;
            return Cuts[f] = Cut(f);
        }

        private static GemCut _cat;

        /// <summary>Ngọc Mắt Mèo: đầu mèo mài mặt, con ngươi khắc trên mặt bàn ở cả 2 phía.</summary>
        public static GemCut CatEye
        {
            get
            {
                if (_cat != null) return _cat;
                _cat = Brilliant(new[] { -.80f, 1f, -.30f, .66f, .30f, .66f, .80f, 1f, .94f, .10f, .76f, -.46f, .34f, -.86f, -.34f, -.86f, -.76f, -.46f, -.94f, .10f },
                                 0.62f, new Vector2(0f, -.08f), 0.40f, "065242", "0C9A70", "1FCF90", "8CF7B4", "F4FFD8");
                _cat._eye = new Vector3(0f, -.10f, 0.404f);
                return _cat;
            }
        }

        private Vector3 _eye;   // tâm con ngươi; z = 0 là viên đá không có

        private static GemCut Cut(AdultForm f)
        {
            switch (f)
            {
                case AdultForm.Fire:
                    return Brilliant(new[] { .05f, 1.05f, .36f, .58f, .52f, .30f, .74f, .52f, .84f, -.10f, .70f, -.62f, .30f, -.98f, -.30f, -.98f, -.70f, -.62f, -.84f, -.10f, -.66f, .42f, -.40f, .22f, -.24f, .66f },
                                     0.50f, new Vector2(0f, -.28f), 0.40f, "7A1206", "C92A0C", "F4561B", "FF9A3D", "FFE9A8");
                case AdultForm.Water:
                    return Brilliant(new[] { 0f, 1.06f, .30f, .52f, .60f, .06f, .72f, -.36f, .52f, -.78f, 0f, -.98f, -.52f, -.78f, -.72f, -.36f, -.60f, .06f, -.30f, .52f },
                                     0.54f, new Vector2(0f, -.22f), 0.42f, "0A2E7A", "1259C4", "2489F0", "6CC4FF", "E2F7FF");
                case AdultForm.Light:
                {
                    var o = new float[32];
                    for (int i = 0; i < 16; i++)
                    {
                        float r = i % 2 == 1 ? 0.70f : i % 4 == 0 ? 1.03f : 0.92f, a = MathF.PI * i / 8f;
                        o[i * 2] = r * MathF.Sin(a);
                        o[i * 2 + 1] = r * MathF.Cos(a);
                    }
                    return Brilliant(o, 0.50f, Vector2.Zero, 0.42f, "B0660A", "E89A12", "FFC42E", "FFE27A", "FFFBE0");
                }
                case AdultForm.Steel:
                    return Brilliant(new[] { -.52f, .92f, .52f, .92f, .88f, .56f, .88f, -.20f, .50f, -.72f, 0f, -1.02f, -.50f, -.72f, -.88f, -.20f, -.88f, .56f },
                                     0.58f, new Vector2(0f, .06f), 0.42f, "3E5570", "7191B0", "A6C0D8", "DCE8F2", "FFFFFF");
                default:
                    return Crescent("24104E", "4A1F96", "7437CC", "A974F2", "EBDBFF");
            }
        }

        /// <summary>Kiểu mài kim cương theo 1 đường viền: mặt bàn ở giữa, vành mặt xiên quanh nó; mặt sau mài y hệt nên quay lưng vẫn đẹp.</summary>
        private static GemCut Brilliant(float[] xy, float table, Vector2 mid, float high, params string[] ramp)
        {
            int n = xy.Length / 2;
            var p = new List<Vector3>();
            var t = new List<int>();
            for (int s = 1; s >= -1; s -= 2)
            {
                int b = p.Count;
                for (int i = 0; i < n; i++) p.Add(new Vector3(xy[i * 2], xy[i * 2 + 1], s * Girdle));
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    var h = new Vector2(xy[i * 2] + xy[j * 2], xy[i * 2 + 1] + xy[j * 2 + 1]) * 0.5f;
                    h = mid + (h - mid) * (0.5f + table * 0.5f);
                    p.Add(new Vector3(h, s * (Girdle + (high - Girdle) * 0.66f)));
                }
                for (int i = 0; i < n; i++) p.Add(new Vector3(mid + (new Vector2(xy[i * 2], xy[i * 2 + 1]) - mid) * table, s * high));
                p.Add(new Vector3(mid, s * high));
                void Tri(int x, int y, int z) => t.AddRange(s < 0 ? new[] { b + x, b + y, b + z } : new[] { b + x, b + z, b + y });   // đường viền đi theo chiều kim đồng hồ
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    Tri(i, j, n + i);
                    Tri(n * 2 + i, n + i, n * 2 + j);
                    Tri(i, n + i, n * 2 + i);
                    Tri(j, n * 2 + j, n + i);
                    Tri(n * 3, n * 2 + i, n * 2 + j);
                }
            }
            int back = n * 3 + 1;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                t.AddRange(new[] { i, back + j, back + i, i, j, back + j });
            }
            return new GemCut(p, t, ramp);
        }

        /// <summary>Trăng khuyết: 2 cung, sống giữa nhô cao ở cả 2 mặt.</summary>
        private static GemCut Crescent(params string[] ramp)
        {
            const int N = 8;
            var outer = new Vector2[N + 1];
            var inner = new Vector2[N + 1];
            for (int i = 0; i <= N; i++)
            {
                float u = i / (float)N, a = -.62f + (MathF.PI + 1.24f) * u, b = -.10f + (MathF.PI + .26f) * u;
                outer[i] = new Vector2(.10f - .98f * MathF.Sin(a), .98f * MathF.Cos(a));
                inner[i] = new Vector2(.50f - .60f * MathF.Sin(b), .10f + .62f * MathF.Cos(b));
            }
            inner[0] = outer[0];
            inner[N] = outer[N];
            var p = new List<Vector3>();
            var t = new List<int>();
            for (int s = 1; s >= -1; s -= 2)
            {
                int b = p.Count;
                for (int i = 0; i <= N; i++)
                {
                    bool tip = i == 0 || i == N;
                    float thick = MathF.Sin(MathF.PI * i / N);
                    p.Add(new Vector3(outer[i], tip ? 0f : s * Girdle));
                    p.Add(new Vector3(Vector2.Lerp(outer[i], inner[i], 0.46f), tip ? 0f : s * (0.10f + 0.28f * thick)));
                    p.Add(new Vector3(inner[i], tip ? 0f : s * Girdle));
                }
                void Tri(int x, int y, int z)
                {
                    if (Vector3.Cross(p[b + y] - p[b + x], p[b + z] - p[b + x]).Length() < 1e-5f) return;   // đầu nhọn: 3 đỉnh chụm làm 1
                    t.AddRange(s > 0 ? new[] { b + x, b + y, b + z } : new[] { b + x, b + z, b + y });
                }
                for (int i = 0; i < N; i++)
                    for (int k = 0; k < 2; k++)   // đi ngược chiều kim đồng hồ từ đỉnh trên: phía ngoài ở bên trái
                    {
                        int a0 = i * 3 + k, a1 = a0 + 3;
                        Tri(a0, a1, a1 + 1);
                        Tri(a0, a1 + 1, a0 + 1);
                    }
            }
            int back = (N + 1) * 3;
            void Side(int a, int b)
            {
                foreach ((int x, int y, int z) in new[] { (a, back + a, back + b), (a, back + b, b) })
                    if (Vector3.Cross(p[y] - p[x], p[z] - p[x]).Length() > 1e-5f) t.AddRange(new[] { x, y, z });
            }
            for (int i = 0; i < N; i++)
            {
                Side(i * 3, (i + 1) * 3);
                Side((i + 1) * 3 + 2, i * 3 + 2);
            }
            return new GemCut(p, t, ramp);
        }

        private GemCut(List<Vector3> p, List<int> t, string[] ramp)
        {
            // gộp đỉnh trùng chỗ để tìm được 2 mặt của mỗi cạnh
            var at = new List<Vector3>();
            var map = new int[p.Count];
            for (int i = 0; i < p.Count; i++)
            {
                map[i] = at.FindIndex(q => (q - p[i]).LengthSquared() < 1e-9f);
                if (map[i] >= 0) continue;
                map[i] = at.Count;
                at.Add(p[i]);
            }
            _p = at.ToArray();
            _t = new int[t.Count];
            for (int i = 0; i < t.Count; i++) _t[i] = map[t[i]];
            int n = _t.Length / 3;
            _n = new Vector3[n];
            _seed = new float[n];
            var edges = new Dictionary<(int, int), int>();
            var ea = new List<int>();
            var eb = new List<int>();
            var e0 = new List<int>();
            var e1 = new List<int>();
            for (int i = 0; i < n; i++)
            {
                _n[i] = Vector3.Normalize(Vector3.Cross(_p[_t[i * 3 + 1]] - _p[_t[i * 3]], _p[_t[i * 3 + 2]] - _p[_t[i * 3]]));
                float s = MathF.Sin(_n[i].X * 91.7f + _n[i].Y * 47.3f + _n[i].Z * 13.1f) * 437.58f;   // cùng mặt phẳng thì cùng số: mặt bàn không bị chia miếng
                _seed[i] = MathF.Abs(_n[i].Z) > 0.999f ? 0.5f : s - MathF.Floor(s);
                for (int k = 0; k < 3; k++)
                {
                    int a = _t[i * 3 + k], b = _t[i * 3 + (k + 1) % 3];
                    if (edges.TryGetValue((b, a), out int e)) e1[e] = i;
                    else
                    {
                        edges[(a, b)] = ea.Count;
                        ea.Add(a);
                        eb.Add(b);
                        e0.Add(i);
                        e1.Add(-1);
                    }
                }
            }
            _ea = ea.ToArray();
            _eb = eb.ToArray();
            _e0 = e0.ToArray();
            _e1 = e1.ToArray();
            _crease = new bool[_ea.Length];
            for (int i = 0; i < _ea.Length; i++) _crease[i] = _e1[i] >= 0 && Vector3.Dot(_n[_e0[i]], _n[_e1[i]]) < 0.985f;
            _ramp = new Vector3[ramp.Length];
            for (int i = 0; i < ramp.Length; i++)
            {
                int c = Convert.ToInt32(ramp[i], 16);
                _ramp[i] = new Vector3(c >> 16 & 255, c >> 8 & 255, c & 255) / 255f;
            }
            _q = new Vector3[_p.Length];
            _m = new Vector3[n];
            _key = new float[n];
            _order = new int[n];
        }

        /// <summary>Thể tích có dấu: dương = mọi mặt quay ra ngoài.</summary>
        public float Volume
        {
            get
            {
                float v = 0f;
                for (int i = 0; i < _t.Length; i += 3) v += Vector3.Dot(_p[_t[i]], Vector3.Cross(_p[_t[i + 1]], _p[_t[i + 2]])) / 6f;
                return v;
            }
        }

        /// <summary>Khối kín: cạnh nào cũng có đúng 2 mặt 2 bên (test giữ điều này, hở 1 cạnh là viên đá lòi lỗ khi xoay).</summary>
        public bool Closed => Array.IndexOf(_e1, -1) < 0;

        public Vector3 Tint(float t) => Ramp(t);

        // ------------------------------------------------------------------ ánh sáng

        private static readonly Vector3 KeyLight = Vector3.Normalize(new Vector3(-.50f, .68f, .58f)), FillLight = Vector3.Normalize(new Vector3(.82f, -.18f, .48f)), TopLight = Vector3.Normalize(new Vector3(.18f, .93f, .20f));

        private static float Smooth(float a, float b, float x)
        {
            x = Math.Clamp((x - a) / (b - a), 0f, 1f);
            return x * x * (3f - 2f * x);
        }

        private Vector3 Ramp(float t)
        {
            t = Math.Clamp(t, 0f, 1f) * (_ramp.Length - 1);
            int i = Math.Min((int)t, _ramp.Length - 2);
            return Vector3.Lerp(_ramp[i], _ramp[i + 1], t - i);
        }

        /// <summary>Gương soi phòng chụp đá quý: 1 hộp đèn lớn trên trái, 1 dải đèn hẹp, 1 đèn viền phải, sàn tối.</summary>
        private static float Studio(Vector3 r, out float white)
        {
            float key = Smooth(0.70f, 0.96f, Vector3.Dot(r, KeyLight)), fill = Smooth(0.86f, 0.985f, Vector3.Dot(r, FillLight)), top = Smooth(0.80f, 0.97f, Vector3.Dot(r, TopLight));
            float strip = Smooth(0.13f, 0.03f, MathF.Abs(r.X * 0.82f + r.Y * 0.42f - 0.34f)) * Smooth(-0.1f, 0.5f, r.Z);
            white = MathF.Min(1f, key * key * 0.92f + fill * 0.55f + strip * 0.42f + top * 0.35f);
            return 0.36f + 0.34f * r.Y + 0.42f * key + 0.24f * strip + 0.2f * fill;
        }

        /// <summary>
        /// Dựng lưới của viên đá ở góc xoay này: mặt sau trước, mặt trước đè lên (trong), rồi cạnh mài sáng và viền mịn.
        /// </summary>
        /// <param name="yaw">Xoay quanh trục đứng, radian.</param>
        /// <param name="tilt">Ngả tới / lui, radian.</param>
        /// <param name="soft">Bề rộng viền mịn (giao diện không khử răng cưa), tính theo bán kính viên đá.</param>
        public void Build(float yaw, float tilt, float soft)
        {
            Verts.Clear();
            Tris.Clear();
            Flashes.Clear();
            float cy = MathF.Cos(yaw), sy = MathF.Sin(yaw), cx = MathF.Cos(tilt), sx = MathF.Sin(tilt);
            Vector3 Turn(Vector3 v)
            {
                float x = v.X * cy + v.Z * sy, z = -v.X * sy + v.Z * cy;
                return new Vector3(x, v.Y * cx - z * sx, v.Y * sx + z * cx);
            }
            for (int i = 0; i < _p.Length; i++) _q[i] = Turn(_p[i]);
            int n = _n.Length;
            for (int i = 0; i < n; i++)
            {
                _m[i] = Turn(_n[i]);
                _key[i] = (_q[_t[i * 3]].Z + _q[_t[i * 3 + 1]].Z + _q[_t[i * 3 + 2]].Z) / 3f;
                _order[i] = i;
            }
            Array.Sort(_key, _order);

            for (int pass = 0; pass < 2; pass++)
                for (int o = 0; o < n; o++)
                {
                    int f = _order[o];
                    bool front = Faces(f);
                    if (front != (pass == 1)) continue;
                    Facet(f, front);
                }
            if (_eye.Z > 0f)
                for (int s = -1; s <= 1; s += 2)
                {
                    var at = new Vector3(_eye.X, _eye.Y, _eye.Z * s);
                    if (Vector3.Dot(Turn(new Vector3(0f, 0f, s)), new Vector3(0f, 0f, Eye) - Turn(at)) <= 0f) continue;
                    Vector2 Lens(float side, float k, float wide, float high) =>   // hạt thon: k = -1 đáy, 1 đỉnh
                        Flat(Turn(at + new Vector3(side * wide * (1f - MathF.Pow(Math.Abs(k), 1.7f)), k * high, 0f)));
                    void Slit(float wide, float high, float edge, Vector3 c, float alpha)
                    {
                        const int N = 12;
                        int v = Verts.Count;
                        for (int i = 0; i <= N; i++)
                        {
                            float k = i * 2f / N - 1f;
                            Put(Lens(-1f, k, wide + edge, high + edge), c, 0f);
                            Put(Lens(-1f, k, wide, high), c, alpha);
                            Put(Lens(1f, k, wide, high), c, alpha);
                            Put(Lens(1f, k, wide + edge, high + edge), c, 0f);
                            if (i == 0) continue;
                            int q = v + i * 4;
                            for (int j = 0; j < 3; j++) Quad(q - 4 + j, q - 3 + j, q + 1 + j, q + j);
                        }
                    }
                    Slit(.17f, .56f, .13f, new Vector3(.95f, 1f, .75f), 0.9f);
                    Slit(.16f, .54f, soft, new Vector3(.03f, .15f, .13f), 1f);
                }
            for (int e = 0; e < _ea.Length; e++)
            {
                bool a = Faces(_e0[e]), b = _e1[e] >= 0 && Faces(_e1[e]);
                if (a && b && _crease[e]) Ridge(e, soft);
                if (a != b) Fringe(e, a, soft);
            }
        }

        private bool Faces(int f)
        {
            Vector3 p = _q[_t[f * 3]];
            return Vector3.Dot(_m[f], new Vector3(0f, 0f, Eye) - p) > 0f;
        }

        private static Vector2 Flat(Vector3 p) => new Vector2(p.X, p.Y) * (Eye / (Eye - p.Z));

        private Vector3 Shade(Vector3 at, Vector3 nor, float seed, bool front, out float white)
        {
            Vector3 view = Vector3.Normalize(new Vector3(0f, 0f, Eye * 0.6f) - at);   // mắt gần hơn thật 1 chút: trong 1 mặt cắt ánh sáng cũng đổi, không phẳng lì
            if (!front)
            {
                // thành trong phía sau: ánh đèn lọt qua rồi dội ngược, sáng tối xen kẽ nên lòng đá lung linh
                Vector3 bent = Vector3.Normalize(Vector3.Reflect(-view, -nor) + nor * 0.35f);
                float deep = 0.5f + 0.5f * MathF.Sin(bent.X * 6.5f - bent.Y * 5.1f + seed * 6.28f);
                white = 0f;
                return Ramp(0.14f + 0.78f * deep * deep + 0.14f * bent.Y);
            }
            Vector3 r = Vector3.Reflect(-view, nor);
            float t = Studio(r, out white) + 0.20f * Math.Max(0f, Vector3.Dot(nor, KeyLight)) + 0.10f * (seed - 0.5f);
            Vector3 c = Ramp(t);
            // lửa kim cương: mặt đang chớm sáng ngả chút màu cầu vồng
            float fire = white * (1f - white) * 0.55f, hue = (r.X * 1.7f + r.Y * 1.1f + seed) * 6.28f;
            c += new Vector3(MathF.Sin(hue), MathF.Sin(hue + 2.09f), MathF.Sin(hue + 4.19f)) * fire * 0.5f;
            return Vector3.Lerp(c, Vector3.One, white * 0.9f);
        }

        private void Facet(int f, bool front)
        {
            int b = Verts.Count;
            float most = 0f;
            var sum = Vector2.Zero;
            for (int k = 0; k < 3; k++)
            {
                Vector3 p = _q[_t[f * 3 + k]];
                Vector3 c = Shade(p, _m[f], _seed[f], front, out float white);
                Vector2 s = Flat(p);
                // nhìn thẳng thì trong, nhìn xiên thì mặt đá phản chiếu nhiều hơn nên đục lại
                float a = front ? Math.Min(1f, 0.50f + 0.40f * (1f - Math.Abs(_m[f].Z)) + 0.6f * white) : 1f;
                Put(s, c, a);
                most += white / 3f;
                sum += s / 3f;
            }
            Tris.Add(b);
            Tris.Add(b + 1);
            Tris.Add(b + 2);
            if (front && most > 0.76f) Flashes.Add(new GemFlash { X = sum.X, Y = sum.Y, Power = (most - 0.76f) / 0.24f });
        }

        private void Ridge(int e, float soft)
        {
            Vector3 p = _q[_ea[e]], q = _q[_eb[e]], n = Vector3.Normalize(_m[_e0[e]] + _m[_e1[e]]);
            Vector2 a = Flat(p), b = Flat(q), d = b - a;
            float len = d.Length();
            if (len < 0.02f) return;
            d = new Vector2(-d.Y, d.X) / len * soft * 0.75f;
            Shade((p + q) * 0.5f, n, 0.5f, true, out float white);
            float k = 0.16f + 0.64f * white;
            int v = Verts.Count;
            Put(a + d, Vector3.One, 0f);
            Put(b + d, Vector3.One, 0f);
            Put(a, Vector3.One, k);
            Put(b, Vector3.One, k);
            Put(a - d, Vector3.One, 0f);
            Put(b - d, Vector3.One, 0f);
            Quad(v, v + 1, v + 3, v + 2);
            Quad(v + 2, v + 3, v + 5, v + 4);
        }

        /// <summary>Mép ngoài của bóng viên đá: 1 dải mờ dần ra ngoài.</summary>
        private void Fringe(int e, bool first, float soft)
        {
            int f = first ? _e0[e] : _e1[e];
            Vector3 p = _q[_ea[e]], q = _q[_eb[e]];
            Vector2 a = Flat(p), b = Flat(q), d = b - a;
            float len = d.Length();
            if (len < 1e-4f) return;
            d = new Vector2(d.Y, -d.X) / len * soft;
            if (!first) d = -d;   // cạnh ghi theo chiều của mặt e0; mặt bên kia đi ngược lại
            Vector3 ca = Shade(p, _m[f], _seed[f], true, out _), cb = Shade(q, _m[f], _seed[f], true, out _);
            int v = Verts.Count;
            Put(a, ca, 1f);
            Put(b, cb, 1f);
            Put(b + d, cb, 0f);
            Put(a + d, ca, 0f);
            Quad(v, v + 1, v + 2, v + 3);
        }

        private void Put(Vector2 s, Vector3 c, float a) =>
            Verts.Add(new GemVert { X = s.X, Y = s.Y, R = Math.Clamp(c.X, 0f, 1f), G = Math.Clamp(c.Y, 0f, 1f), B = Math.Clamp(c.Z, 0f, 1f), A = Math.Clamp(a, 0f, 1f) });

        private void Quad(int a, int b, int c, int d)
        {
            Tris.Add(a);
            Tris.Add(b);
            Tris.Add(c);
            Tris.Add(a);
            Tris.Add(c);
            Tris.Add(d);
        }
    }

    /// <summary>Nhịp xoay của viên đá: thong thả, nán lại lúc quay mặt, lướt nhanh lúc quay cạnh, để lúc nào cũng nhận ra hệ nào.</summary>
    public static class GemMotion
    {
        /// <summary>1 vòng đủ, giây.</summary>
        public const float Turn = 7.5f;

        /// <summary>Lúc thẻ vừa mở: quay tít rồi chậm dần.</summary>
        public const float Entrance = 1.1f;

        /// <summary>Góc xoay, radian. Đá mài 2 mặt nên nửa vòng đã thấy lại mặt đẹp.</summary>
        public static float Yaw(float t, float offset = 0f)
        {
            float a = t / Turn * MathF.PI * 2f + offset;
            float spin = 1f - Math.Clamp(t / Entrance, 0f, 1f);
            return a - 0.44f * MathF.Sin(2f * a) - spin * spin * spin * MathF.PI * 2f;
        }

        /// <summary>Nghiêng qua nghiêng lại quanh mặt trước, radian (Ngọc Mắt Mèo).</summary>
        public static float Sway(float t, float offset = 0f) => 0.62f * MathF.Sin(t / 5.6f * MathF.PI * 2f + offset);

        public static float Tilt(float t, float offset = 0f) => 0.13f + 0.07f * MathF.Sin(t * 0.9f + offset * 1.7f);

        /// <summary>Cỡ lúc mới hiện 0 → 1, nảy nhẹ qua 1.</summary>
        public static float Grow(float t)
        {
            float x = Math.Clamp(t / (Entrance * 0.6f), 0f, 1f) - 1f;
            return 1f + 2.2f * x * x * x + 1.2f * x * x;
        }
    }
}
