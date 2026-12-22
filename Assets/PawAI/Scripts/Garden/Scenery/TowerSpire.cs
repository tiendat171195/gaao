using System;
using System.Collections.Generic;
using System.Numerics;
using Noise3 = PawAI.Pet.Noise;
using static PawAI.Garden.Scenery.ArenaKit;
using static PawAI.Garden.Scenery.TowerSpireMath;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Tầng trên bản đồ tháp 3D: đã qua (đèn sáng), đang tới lượt (cửa vàng rực), còn khóa (cửa gỗ + ổ khóa, chìm trong tối).</summary>
    public enum SpireState : byte { Cleared = 0, Current = 1, Locked = 2 }

    public enum SpireKind : byte { Normal = 0, Elite = 1, Trial = 2, Boss = 3 }

    /// <summary>Điều bản đồ cho bộ dựng biết về 1 tầng.</summary>
    public struct SpireFloor
    {
        public SpireState State;
        public SpireKind Kind;

        /// <summary>Màu hệ của đối thủ #RRGGBB (vòng ấn + ngọc trên mặt bệ); null = không hệ, dùng màu chủ đề.</summary>
        public string Tint;
    }

    /// <summary>1 đoạn tháp đã dựng (C# thuần): Unity đổi ra Mesh, công cụ xem trước đổi ra ảnh.</summary>
    public sealed class TowerSpirePart
    {
        /// <summary>Đá, gỗ, vật trang trí (vật liệu PawAI/Arena: Solid = 1 mặt, Grass = vải / lá 2 mặt).</summary>
        public readonly MeshData Stone = new MeshData("SpireStone");

        /// <summary>Quầng sáng (PawAI/ArenaFlow kiểu 3) và màng cổng trùm (kiểu 2).</summary>
        public readonly MeshData Halo = new MeshData("SpireHalo"), Gate = new MeshData("SpireGate");

        /// <summary>Thác đổ dọc tường (kiểu 5): nước, dung nham, nhựa độc, cát, lửa hồn. Rỗng = chủ đề không có.</summary>
        public readonly MeshData Falls = new MeshData("SpireFalls");

        /// <summary>Đảo bay, núi, tháp xa quanh đoạn này (không đổ bóng) và mây.</summary>
        public readonly MeshData Far = new MeshData("SpireFar"), Cloud = new MeshData("SpireCloud");

        /// <summary>Chỗ vẽ lửa bằng hạt: vị trí, W = cỡ.</summary>
        public readonly List<Vector4> Flames = new List<Vector4>();

        public IEnumerable<MeshData> All()
        {
            yield return Stone;
            yield return Halo;
            yield return Gate;
            yield return Falls;
            yield return Far;
            yield return Cloud;
        }

        public int VertexCount
        {
            get
            {
                int n = 0;
                foreach (MeshData m in All()) n += m.VertexCount;
                return n;
            }
        }
    }

    /// <summary>
    /// Dựng tháp 3D của bản đồ Leo tháp (22/12, C# thuần, tất định): mỗi khối 10 tầng là 1 đoạn tháp có đá, đồ trang trí, đảo bay theo chủ đề.
    ///  * Mỗi tầng 1 bệ tròn chìa ra + bảng số khắc trên bệ, cửa vòm trên tường (sáng vàng / sáng ấm / cửa gỗ khóa), đèn lồng, bậc nhảy lên tầng kế.
    ///    Vòng ấn + ngọc trên bệ mang màu hệ của đối thủ.
    ///  * Tầng trùm là sân thượng vòng quanh tháp + ban công lớn, cổng có sừng, cờ, chậu lửa.
    ///  * Số thứ tự tầng (1..10) gói trong UV1.w: shader tắt đèn + phủ tối các tầng còn khóa, sáng dần lên khi qua tầng.
    /// Góc 0 của khối UV0: đỉnh thường = độ hắt sáng nguồn A / B, đã nướng sẵn từ đèn lồng, cửa, nấm, pha lê...
    /// </summary>
    public static partial class TowerSpire
    {
        /// <summary>Số lát đá của 1 khối 10 tầng: nhiều hơn thì bớt đỉnh thừa ngoài khung hình nhưng thêm lượt vẽ.</summary>
        public const int Slices = 5;

        /// <summary>
        /// Cắt lưới thành `parts` lát theo độ cao (mỗi tam giác về lát chứa trọng tâm của nó): lát nằm ngoài khung hình thì máy khỏi vẽ.
        /// Lát rỗng bị bỏ; 1 lát thì trả nguyên lưới.
        /// </summary>
        public static List<MeshData> Slice(MeshData m, int parts)
        {
            var o = new List<MeshData>();
            if (m.IsEmpty) return o;
            if (parts <= 1)
            {
                o.Add(m);
                return o;
            }
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (Vector3 p in m.Pos)
            {
                lo = Math.Min(lo, p.Y);
                hi = Math.Max(hi, p.Y);
            }
            float step = Math.Max(1e-4f, (hi - lo) / parts);
            var map = new int[parts][];
            for (int i = 0; i < parts; i++)
            {
                o.Add(new MeshData(m.Name + i));
                map[i] = new int[m.VertexCount];
                for (int k = 0; k < map[i].Length; k++) map[i][k] = -1;
            }
            for (int k = 0; k < m.Tris.Length; k++)
            {
                List<int> t = m.Tris[k];
                for (int i = 0; i < t.Count; i += 3)
                {
                    float y = (m.Pos[t[i]].Y + m.Pos[t[i + 1]].Y + m.Pos[t[i + 2]].Y) / 3f;
                    int s = Math.Max(0, Math.Min(parts - 1, (int)((y - lo) / step)));
                    int Move(int v)
                    {
                        if (map[s][v] < 0) map[s][v] = o[s].AddVertex(m.Pos[v], m.Nrm[v], m.Col[v], m.Uv[v], m.Extra[v]);
                        return map[s][v];
                    }
                    o[s].AddTri((SceneryMat)k, Move(t[i]), Move(t[i + 1]), Move(t[i + 2]));
                }
            }
            o.RemoveAll(d => d.IsEmpty);
            return o;
        }

        public static TowerSpirePart Block(int block, Func<int, SpireFloor> floors)
        {
            if (floors == null) throw new ArgumentNullException(nameof(floors));
            var b = new Builder(Math.Max(0, Math.Min(Blocks - 1, block)), floors);
            return b.Run();
        }

        /// <summary>Đảo dưới chân tháp: bãi cỏ, lối đá, cổng vào, cây, vách đá thả xuống mây.</summary>
        public static TowerSpirePart Base(Func<int, SpireFloor> floors) => new Builder(0, floors).Ground();

        /// <summary>Chóp tháp trên tầng 100: tường, mái nhọn, tháp con, tinh thể đỉnh.</summary>
        public static TowerSpirePart Roof(Func<int, SpireFloor> floors) => new Builder(Blocks - 1, floors).Top();

        /// <summary>Khung toạ độ dán lên tường cong hoặc 1 mặt phẳng: x = bên phải người nhìn (m), y = lên, z = nhô ra.</summary>
        private readonly struct Frame
        {
            private readonly bool _round;
            private readonly float _a, _y;
            private readonly Vector3 _o, _r, _u, _n;

            private Frame(bool round, float a, float y, Vector3 o, Vector3 r, Vector3 u)
            {
                _round = round;
                _a = a;
                _y = y;
                _o = o;
                _r = r;
                _u = u;
                _n = Vector3.Cross(u, r);
            }

            public static Frame Wall(float a, float y) => new Frame(true, a, y, default, Tangent(a), Vector3.UnitY);
            public static Frame Flat(Vector3 o, Vector3 right, Vector3 up) => new Frame(false, 0f, 0f, o, right, up);

            /// <summary>Mặt đứng đối diện người nhìn, tâm ở `o`, quay ra ngoài theo góc `a`.</summary>
            public static Frame Upright(Vector3 o, float a) => Flat(o, Tangent(a), Vector3.UnitY);

            public Vector3 P(float x, float y, float z)
            {
                if (!_round) return _o + _r * x + _u * y + _n * z;
                return Dir(_a + x / WallR) * (WallR + z) + new Vector3(0f, _y + y, 0f);
            }

            public Vector3 N(float x, float ex, float ey, float ez)
            {
                Vector3 v = _round ? Tangent(_a + x / WallR) * ex + Vector3.UnitY * ey + Dir(_a + x / WallR) * ez : _r * ex + _u * ey + _n * ez;
                return v.LengthSquared() > 1e-10f ? Vector3.Normalize(v) : Vector3.UnitY;
            }

            /// <summary>Ma trận đưa lưới vẽ trên mặt phẳng XZ (nét ấn: x, z) lên mặt này tại (x, y, z).</summary>
            public Matrix4x4 OnFace(float x, float y, float z, float scale)
            {
                Vector3 o = P(x, y, z), r = N(x, 1f, 0f, 0f) * scale, n = N(x, 0f, 0f, 1f) * scale, u = N(x, 0f, 1f, 0f) * scale;
                return new Matrix4x4(r.X, r.Y, r.Z, 0f, n.X, n.Y, n.Z, 0f, u.X, u.Y, u.Z, 0f, o.X, o.Y, o.Z, 1f);
            }

            /// <summary>Khung đứng thẳng tại (x, y, z): x = phải, y = lên, z = nhô ra (đặt khối thường lên tường).</summary>
            public Matrix4x4 OnFaceUp(float x, float y, float z)
            {
                Vector3 o = P(x, y, z), r = N(x, 1f, 0f, 0f), n = N(x, 0f, 0f, 1f), u = N(x, 0f, 1f, 0f);
                return new Matrix4x4(r.X, r.Y, r.Z, 0f, u.X, u.Y, u.Z, 0f, n.X, n.Y, n.Z, 0f, o.X, o.Y, o.Z, 1f);
            }
        }

        internal static Vector3 Tangent(float a) => new Vector3(-(float)Math.Sin(a), 0f, (float)Math.Cos(a));

        /// <summary>Tầng còn khóa: nhân màu này (tối xanh tím, vẫn thấy khối).</summary>
        public static readonly Vector4 LockTint = new Vector4(0.36f, 0.37f, 0.5f, 1f);

        /// <summary>Mù dưới chân màn hình: bắt đầu thấp hơn tầng đang xem bao nhiêu mét, sâu thêm bao nhiêu thì kín.</summary>
        public const float MistDrop = 5.5f, MistDepth = 9f;

        private static readonly Vector4 White = new Vector4(0.95f, 0.95f, 0.95f, 0f);

        private sealed partial class Builder
        {
            private readonly int _b, _seed;
            private readonly Func<int, SpireFloor> _floors;
            private readonly TowerArenaScenery.Style _st;
            private readonly TowerArenaLook _look;
            private readonly SceneryRng _rng;
            private readonly TowerSpirePart _s = new TowerSpirePart();
            private readonly MeshData _m;
            private readonly List<ArenaGlow> _glows = new List<ArenaGlow>(), _darks = new List<ArenaGlow>();
            private readonly List<Vector4> _holes = new List<Vector4>();   // cửa, cổng, cửa sổ: góc, y dưới, y trên, nửa rộng (m) — đá ốp chừa ra
            private readonly Vector4 _wood = C("#7A5236"), _iron = C("#3B3646"), _brass = C("#E0A83E"), _gold = C("#FFC857");
            private readonly Vector4 _ex;

            public Builder(int block, Func<int, SpireFloor> floors)
            {
                _b = block;
                _floors = floors;
                _seed = 900 + block * 17;
                _st = StoneOf(block);
                _look = TowerArenaLook.Of(block);
                _rng = new SceneryRng(_seed);
                _m = _s.Stone;
                _ex = new Vector4(_st.Gloss * 0.6f, 0f, 0f, 0.9f);
            }

            /// <summary>Đá thân tháp: bảng màu của sân đấu cùng chủ đề, chỉnh lại khối nào chìm vào màu trời.</summary>
            private static TowerArenaScenery.Style StoneOf(int block)
            {
                TowerArenaScenery.Style s = TowerArenaScenery.StyleOf(block);
                if (block == 3)
                {
                    s.StoneA = C("#A79CC8");
                    s.StoneB = C("#8A7FB4");
                    s.Curb = C("#C3B8E0");
                    s.Medal = C("#6A5C9A");
                    s.Joint = C("#2A1C52");
                    s.JointGlow = 0f;
                    s.Gloss = 0.35f;
                }
                if (block == 4)
                {
                    s.StoneA = C("#7D6660");
                    s.StoneB = C("#66504B");
                    s.Curb = C("#8F766C");
                    s.Medal = C("#4A3634");
                }
                if (block == 5)
                {
                    s.StoneA = C("#8E8B78");
                    s.StoneB = C("#757363");
                    s.Curb = C("#A09C86");
                    s.Cover = C("#6F9A3A");
                    s.Cover0 = 0.26f;
                }
                if (block == 7)
                {
                    s.StoneA = C("#E0B081");
                    s.StoneB = C("#C98F68");
                    s.Curb = C("#EBC79A");
                    s.Cover0 = 0.16f;
                }
                if (block == 8)
                {
                    s.StoneA = C("#6F6A8E");
                    s.StoneB = C("#5A5578");
                    s.Curb = C("#85809F");
                }
                return s;
            }

            private float Low => BlockLow(_b);
            private float High => BlockHigh(_b);

            public TowerSpirePart Run()
            {
                for (int k = 1; k <= PerBlock; k++)
                {
                    int floor = _b * PerBlock + k;
                    SpireFloor f = _floors(floor);
                    if (k == PerBlock) Terrace(floor, k, f);
                    else Ledge(floor, k, f);
                }
                if (_b > 0) _holes.Add(new Vector4(Angle(_b * PerBlock), Low - 0.1f, Low + GateSpring + GateHalf * 0.95f, GateHalf + 0.03f));   // cổng trùm của khối dưới dựa vào chân tường khối này
                else _holes.Add(new Vector4(Angle(0), -0.2f, 1.82f, 0.76f));
                Pour();
                Dress();
                Masonry(Low, High - 0.45f);
                Belts();
                Skyline();
                Bake(_m);
                Bake(_s.Far, false);
                return _s;
            }

            // ------------------------------------------------------------------ tiện ích

            /// <summary>Gắn số thứ tự tầng (1..10, 0 = luôn sáng) cho các đỉnh vừa dựng.</summary>
            private static void Tag(MeshData m, int from, int k)
            {
                for (int i = from; i < m.VertexCount; i++)
                {
                    Vector4 e = m.Extra[i];
                    float speck = e.W - (float)Math.Floor(Math.Max(0f, e.W - 0.001f));
                    e.W = k + Clamp(speck, 0.01f, 1f);
                    m.Extra[i] = e;
                }
            }

            /// <summary>Độ cao y trên tường thuộc tầng nào (đèn tầng đó tắt thì đoạn tường này tối).</summary>
            private int TagAt(float y)
            {
                for (int k = 1; k < PerBlock; k++)
                    if (y < HeightOf(_b * PerBlock + k) + Rise * 0.92f) return k;
                return PerBlock;
            }

            private bool Lit(int k) => k <= 0 || _floors(_b * PerBlock + Math.Min(k, PerBlock)).State != SpireState.Locked;

            private void Glow(Vector3 at, float r, float a, float b) => _glows.Add(new ArenaGlow(at, r, a, b));

            /// <summary>Bóng tiếp xúc: tối dần quanh 1 điểm (gầm bệ, gầm sân thượng).</summary>
            private void Dark(Vector3 at, float r, float k) => _darks.Add(new ArenaGlow(at, r, k, 0f));

            private PaintFn Stone(Vector4 c, int id, float cover = 1f)
            {
                var off = new Vector3(id * 1.31f, id * 0.57f, _seed * 0.13f);
                return (p, n) =>
                {
                    float v = Noise3.Fbm(p * 2.1f + off, 2);
                    Vector4 o = Pal.Mul(c, 0.74f + 0.5f * v);
                    float k = Math.Min(1f, _st.Cover0 * 1.7f) * cover * Smooth(0.45f, 0.85f, n.Y);
                    return Pal.WithA(Pal.Lerp(o, Pal.Mul(_st.Cover, 0.85f + 0.3f * v), k), 0f);
                };
            }

            private static void TriOut(MeshData m, SceneryMat mat, int a, int b, int c, Vector3 o)
            {
                if (Vector3.Dot(Vector3.Cross(m.Pos[b] - m.Pos[a], m.Pos[c] - m.Pos[a]), o) >= 0f) m.AddTri(mat, a, b, c);
                else m.AddTri(mat, a, c, b);
            }

            /// <summary>
            /// Viên đá / tấm gỗ ốp lên mặt `f`: đa giác lồi `poly` (x, y), mặt trước nhô `z1`, mép vát `bevel`, chân viên ở `z0` (z0 ≥ z1 - bevel = bỏ cạnh).
            /// Mép trên sáng + phủ rêu / tuyết `cover`, mép dưới tối: nhìn ra khối mà chỉ tốn 12-18 đỉnh.
            /// </summary>
            private void Brick(MeshData m, in Frame f, IReadOnlyList<Vector2> poly, float z0, float z1, float bevel, Vector4 col, Vector4 extra, float cover = 0f, float emit = 0f)
            {
                int n = poly.Count, start = m.VertexCount;
                Vector2 c = Vector2.Zero;
                foreach (Vector2 p in poly) c += p / n;
                float hx = 1e-3f, hy = 1e-3f;
                foreach (Vector2 p in poly)
                {
                    hx = Math.Max(hx, Math.Abs(p.X - c.X));
                    hy = Math.Max(hy, Math.Abs(p.Y - c.Y));
                }
                bool sides = z0 < z1 - bevel - 1e-3f;
                extra.Y = emit;
                for (int ring = 0; ring < (sides ? 3 : 2); ring++)
                for (int i = 0; i < n; i++)
                {
                    Vector2 p = poly[i], e = new Vector2((p.X - c.X) / hx, (p.Y - c.Y) / hy);
                    Vector2 q = ring == 0 ? p - new Vector2(e.X * Math.Min(bevel, hx * 0.8f), e.Y * Math.Min(bevel, hy * 0.8f)) : p;
                    float z = ring == 0 ? z1 : ring == 1 ? z1 - bevel * 0.85f : z0;
                    Vector3 w = f.P(q.X, q.Y, z);
                    Vector3 nrm = ring == 0 ? f.N(q.X, e.X * 0.12f, e.Y * 0.12f, 1f) : f.N(q.X, e.X, e.Y, ring == 1 ? 0.75f : 0.05f);
                    float v = 0.88f + 0.24f * Noise3.Value(w * 3.1f);
                    Vector4 cc = Pal.Mul(col, v * (ring == 0 ? 1f + 0.07f * e.Y : ring == 1 ? (e.Y > 0.5f ? 1.16f : 0.66f) : 0.4f));
                    float k = cover * (ring == 0 ? 0.45f * Smooth(0.2f, 1f, e.Y) : Smooth(0.3f, 0.9f, e.Y));
                    if (k > 0f) cc = Pal.Lerp(cc, Pal.Mul(_st.Cover, 0.85f + 0.3f * v), Math.Min(1f, k));
                    m.AddVertex(w, nrm, Pal.WithA(cc, 0f), default, extra);
                }
                Vector3 o = f.N(c.X, 0f, 0f, 1f);
                for (int i = 1; i + 1 < n; i++) TriOut(m, SceneryMat.Solid, start, start + i, start + i + 1, o);
                for (int ring = 0; ring < (sides ? 2 : 1); ring++)
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n, a = start + ring * n + i, b = start + ring * n + j, d = a + n, g = b + n;
                    Vector2 mid = (poly[i] + poly[j]) * 0.5f - c;
                    Vector3 s = f.N(c.X, mid.X / hx, mid.Y / hy, 0.35f);
                    TriOut(m, SceneryMat.Solid, a, b, g, s);
                    TriOut(m, SceneryMat.Solid, a, g, d, s);
                }
            }

            private static Vector2[] Rect(float x0, float y0, float x1, float y1) => new[] { new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1) };

            /// <summary>Mặt phẳng tự sáng theo đa giác (ruột cửa, kính cửa sổ): `paint(x, y)` = màu, `power(x, y)` = độ sáng.</summary>
            private static void Pane(MeshData m, in Frame f, IReadOnlyList<Vector2> poly, Vector2 center, float z, Func<Vector2, Vector4> paint, Func<Vector2, float> power)
            {
                Vector3 o = f.N(center.X, 0f, 0f, 1f);
                int c = m.AddVertex(f.P(center.X, center.Y, z), o, paint(center), Own(0f, 0f), new Vector4(0f, power(center), 0f, 0f)), first = m.VertexCount;
                foreach (Vector2 p in poly) m.AddVertex(f.P(p.X, p.Y, z), o, paint(p), Own(0f, 0f), new Vector4(0f, power(p), 0f, 0f));
                for (int i = 0; i < poly.Count; i++) TriOut(m, SceneryMat.Solid, c, first + i, first + (i + 1) % poly.Count, o);
            }

            private static List<Vector2> ArchShape(float half, float spring, int seg = 8)
            {
                var o = new List<Vector2> { new Vector2(-half, 0f), new Vector2(half, 0f) };
                for (int i = 0; i <= seg; i++)
                {
                    float a = Pi * i / seg;
                    o.Add(new Vector2((float)Math.Cos(a) * half, spring + (float)Math.Sin(a) * half));
                }
                return o;
            }

            /// <summary>Khung vòm đá: 2 trụ `jambs` viên mỗi bên + `vous` viên nêm, viên khoá vòm to hơn.</summary>
            private void ArchFrame(MeshData m, in Frame f, float half, float spring, float band, float z1, int jambs, int vous, Vector4 stone, int id, float key = 1.35f)
            {
                for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < jambs; i++)
                {
                    float y0 = spring * i / jambs, y1 = spring * (i + 1) / jambs, w = band * (i % 2 == 0 ? 1.12f : 0.94f);
                    float x0 = s < 0 ? -half - w : half, x1 = s < 0 ? -half : half + w;
                    Brick(m, f, Rect(x0, y0 + 0.008f, x1, y1 - 0.008f), -0.02f, z1 * (0.94f + 0.12f * Rand(id, i + s * 9, 811)), 0.03f, Pal.Mul(stone, 0.86f + 0.28f * Rand(id, i + s * 5, 812)), _ex, 0.25f * _st.Cover0);
                }
                for (int i = 0; i < vous; i++)
                {
                    bool k = i == vous / 2;
                    float a0 = Pi * i / vous + 0.012f, a1 = Pi * (i + 1) / vous - 0.012f, r1 = half + band * (k ? key : 1f);
                    Vector2 Q(float a, float r) => new Vector2((float)Math.Cos(a) * r, spring + (float)Math.Sin(a) * r);
                    Brick(m, f, new[] { Q(a0, half), Q(a0, r1), Q((a0 + a1) * 0.5f, r1 * 1.01f), Q(a1, r1), Q(a1, half) }, -0.02f, z1 * (k ? 1.25f : 1f), 0.03f, Pal.Mul(stone, 0.86f + 0.28f * Rand(id, i, 813)), _ex, 0.5f * _st.Cover0);
                }
            }

            /// <summary>Viên ngọc 4 cạnh gắn trên mặt đứng, tự sáng.</summary>
            private static void Gem(MeshData m, Vector3 at, Vector3 right, Vector3 up, float rx, float ry, Vector4 col, float emit)
            {
                Vector3 o = Vector3.Cross(up, right);
                Vector3[] q = { at + right * rx, at + up * ry, at - right * rx, at - up * ry };
                Vector3 tip = at + o * Math.Min(rx, ry) * 0.8f;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 a = q[i], b = q[(i + 1) % 4], n = Vector3.Normalize(Vector3.Cross(b - a, tip - a));
                    if (Vector3.Dot(n, o) < 0f) n = -n;
                    float lit = 0.75f + 0.5f * Math.Max(0f, n.Y + 0.3f);
                    var ex = new Vector4(0.8f, emit * lit, 0f, 0f);
                    int s = m.AddVertex(a, n, col, Own(0f, 0f), ex);
                    m.AddVertex(b, n, col, Own(0f, 0f), ex);
                    m.AddVertex(tip, n, Pal.Mul(col, 1.3f), Own(0f, 0f), ex);
                    TriOut(m, SceneryMat.Solid, s, s + 1, s + 2, n);
                }
            }

            /// <summary>Thẻ sáng quay về camera (shader ArenaFlow kiểu 3). shape: 0 quầng, 1 trăng, 2 cột sáng, 3 sao.</summary>
            private void Halo(Vector3 at, float w, float h, int shape, Vector4 rgb, float power) => LightCard(_s.Halo, at, w, h, shape, rgb, power, Rand((int)(at.X * 97f), (int)(at.Y * 31f), 821));

            /// <summary>Ngọn lửa động (đáy lửa ở `at`) + quầng nhẹ quanh lửa.</summary>
            private void Flame(Vector3 at, float h, Vector4 rgb, float power = 1.7f)
            {
                Halo(at + new Vector3(0f, h * 0.42f, 0f), h * 0.34f, h * 0.5f, 4, rgb, power);
                Halo(at + new Vector3(0f, h * 0.4f, 0f), h * 1.15f, h * 1.25f, 0, rgb, 0.55f);
            }

            // ------------------------------------------------------------------ thân tháp

            /// <summary>Đá ốp thân tháp từ y0 tới y1 (viên nào chạm lỗ cửa thì cắt bớt phần chạm); lõi tối sau khe đá.</summary>
            private void Masonry(float y0, float y1)
            {
                const int cols = 16, seg = 32;
                int rows = Math.Max(1, (int)Math.Round((y1 - y0) / 0.56f));
                float h = (y1 - y0) / rows;
                MeshData m = _m;
                int start = m.VertexCount, lines = Math.Max(2, rows / 2);
                for (int j = 0; j <= lines; j++)
                for (int i = 0; i <= seg; i++)
                {
                    float y = Lerp(y0, y1, j / (float)lines), a = i / (float)seg * 2f * Pi;
                    int v = m.AddVertex(Dir(a) * (WallR - 0.05f) + new Vector3(0f, y, 0f), Dir(a), _st.Joint, _st.JointGlow > 0.05f ? Own(_st.JointGlow * 0.9f, 0f) : default, new Vector4(0f, 0f, 0f, 0.5f));
                    Tag(m, v, TagAt(y));
                }
                for (int j = 0; j < lines; j++)
                for (int i = 0; i < seg; i++)
                {
                    int q = start + j * (seg + 1) + i;
                    Vector3 o = m.Nrm[q];
                    TriOut(m, SceneryMat.Solid, q, q + 1, q + seg + 2, o);
                    TriOut(m, SceneryMat.Solid, q, q + seg + 2, q + seg + 1, o);
                }
                float w = 2f * Pi * WallR / cols;
                var cut = new List<Vector4>();
                for (int r = 0; r < rows; r++)
                {
                    float ya = y0 + r * h, mid = ya + h * 0.5f;
                    int tag = TagAt(mid);
                    float Joint(int c) => (c + (r % 2) * 0.5f + 0.34f * (Rand(((c % cols) + cols) % cols, r + _seed, 801) - 0.5f)) * w;
                    for (int c = 0; c < cols; c++)
                    {
                        const float g = 0.013f;
                        float x0 = Joint(c) + g, x1 = (c == cols - 1 ? Joint(0) + cols * w : Joint(c + 1)) - g, xm = (x0 + x1) * 0.5f;
                        int id = r * 31 + c;
                        float roll = Rand(id, _seed, 802), tone = 0.8f + 0.36f * Rand(id, _seed, 803);
                        Vector4 stone = Pal.Lerp(_st.StoneA, _st.StoneB, Rand(id, _seed, 804));
                        if (roll > 0.93f) stone = Pal.Lerp(stone, _st.Wall, 0.6f);
                        float cover = Math.Min(1f, _st.Cover0 * (0.7f + 1.5f * Fbm(xm * 0.5f, mid * 0.35f + _seed, 2, 805)));
                        float z = 0.035f + 0.045f * Rand(id, _seed, 806) + (roll < 0.07f ? 0.05f : 0f);
                        cut.Clear();
                        cut.Add(new Vector4(x0, ya + g, x1, ya + h - g));
                        foreach (Vector4 q in _holes) Carve(cut, q);
                        int from = m.VertexCount;
                        foreach (Vector4 k in cut)
                            Brick(m, Frame.Wall(0f, 0f), Rect(k.X, k.Y, k.Z, k.W), 0f, z, 0.045f, Pal.Mul(stone, tone), new Vector4(_st.Gloss * 0.45f, 0f, 0f, 0.75f), cover);
                        Tag(m, from, tag);
                    }
                }
            }

            /// <summary>Trừ lỗ `q` (góc, y dưới, y trên, nửa rộng m) khỏi các mảnh đá đang có (x0, y0, x1, y1): còn lại tối đa 4 mảnh quanh lỗ.</summary>
            private static void Carve(List<Vector4> cut, Vector4 q)
            {
                const float min = 0.07f;
                for (int i = cut.Count - 1; i >= 0; i--)
                {
                    Vector4 k = cut[i];
                    if (k.W <= q.Y || k.Y >= q.Z) continue;
                    float mid = (k.X + k.Z) * 0.5f, hx = mid + WrapAngle(q.X - mid / WallR) * WallR, l = hx - q.W, r = hx + q.W;
                    if (k.Z <= l || k.X >= r) continue;
                    cut.RemoveAt(i);
                    if (l - k.X > min) cut.Add(new Vector4(k.X, k.Y, l - 0.01f, k.W));
                    if (k.Z - r > min) cut.Add(new Vector4(r + 0.01f, k.Y, k.Z, k.W));
                    float a = Math.Max(k.X, l), b = Math.Min(k.Z, r);
                    if (b - a < min) continue;
                    if (k.W - q.Z > min) cut.Add(new Vector4(a, q.Z, b, k.W));
                    if (q.Y - k.Y > min) cut.Add(new Vector4(a, k.Y, b, q.Y));
                }
            }

            /// <summary>Gờ đá vòng quanh thân tháp (chân khối, dưới sân thượng) + vòng chữ cổ phát sáng.</summary>
            private void Belts()
            {
                int from = _m.VertexCount;
                if (_b > 0)
                {
                    Moulding(Low, new[] { new Vector2(WallR + 0.02f, -0.02f), new Vector2(WallR + 0.17f, 0f), new Vector2(WallR + 0.17f, 0.16f), new Vector2(WallR + 0.09f, 0.24f), new Vector2(WallR - 0.03f, 0.3f) }, 61);
                    Tag(_m, from, 1);
                }
                // vòng ấn dưới sân thượng trùm
                float y = High - 1.28f;
                from = _m.VertexCount;
                Moulding(y - 0.3f, new[] { new Vector2(WallR - 0.02f, 0f), new Vector2(WallR + 0.12f, 0.04f), new Vector2(WallR + 0.12f, 0.1f), new Vector2(WallR + 0.05f, 0.13f), new Vector2(WallR + 0.05f, 0.49f), new Vector2(WallR + 0.12f, 0.52f), new Vector2(WallR + 0.12f, 0.6f), new Vector2(WallR - 0.02f, 0.66f) }, 62);
                const int runes = 22;
                Vector4 ink = Pal.WithA(C(_look.GlowA), 0f);
                for (int i = 0; i < runes; i++)
                {
                    float turn = i / (float)runes * 2f * Pi;
                    if (Math.Abs(WrapAngle(turn - Angle(PerBlock))) < 0.85f) continue;   // sau lưng bệ trùm: chữ chỉ thò nửa nét, bỏ
                    var one = new MeshData();
                    Rune(one, 1f, Pi * 0.5f, 1f, 0.11f, 0f, 830 + i + _b * 40, ink, 0.95f, 0f);
                    Frame f = Frame.Wall(turn, y);
                    _m.Append(one, Matrix4x4.CreateTranslation(0f, 0f, -1f) * f.OnFace(0f, 0.01f, 0.062f, 0.27f));
                }
                Tag(_m, from, PerBlock);
            }

            /// <summary>Gờ tròn xoay quanh trục tháp theo mặt cắt `profile` (bán kính, cao).</summary>
            private void Moulding(float y, IReadOnlyList<Vector2> profile, int id, Vector4? color = null, int sides = 40) =>
                Shapes.Lathe(_m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, y, 0f), profile, sides, Stone(color ?? _st.Curb, id), _ex);

            // ------------------------------------------------------------------ bệ tầng

            private void Ledge(int floor, int k, SpireFloor f)
            {
                float a = Angle(floor), h = HeightOf(floor);
                Vector3 o = Dir(a), at = o * LedgeR + new Vector3(0f, h, 0f);
                int from = _m.VertexCount;
                Vector4 tint = f.Tint != null ? C(f.Tint) : Pal.WithA(C(_look.GlowA), 0f);
                var top = new MeshData();
                Disc(top, LedgeS, floor, tint, f.State, 11);
                _m.Append(top, Shapes.Place(at, YawOut(a)));
                Corbel(at, a, LedgeS, 1.18f, floor, 13);
                Gems(at, a, LedgeS, 5, tint, f.State == SpireState.Locked ? 0.55f : 1.5f);
                Plaque(at, a, LedgeS, floor, f);
                Door(a, h, floor, f);
                Lantern(a, h, f.State);
                Hops(floor, k);
                LedgeProps(at, a, floor);
                Tag(_m, from, k);
                Dark(o * (LedgeR - 0.35f) + new Vector3(0f, h - 0.75f, 0f), 1.5f, 0.55f);
                Dark(o * (WallR + 0.3f) + new Vector3(0f, h, 0f), 0.6f, 0.35f);
            }

            /// <summary>Mặt bệ tròn (gốc ở tâm mặt bệ): 1 phiến giữa, vòng phiến lát, viền đá, vòng ấn màu hệ.</summary>
            private void Disc(MeshData m, float s, int id, Vector4 tint, SpireState state, int rim)
            {
                var extra = new Vector4(_st.Gloss, 0f, 0f, 0.85f);
                Shapes.Disc(m, SceneryMat.Solid, Shapes.Place(new Vector3(0f, -0.05f, 0f)), s * 0.96f, 20, (p, n) => _st.Joint);
                Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.Identity, new[] { new Vector2(s * 0.42f, -0.05f), new Vector2(s * 0.42f, -0.008f), new Vector2(s * 0.4f, 0f), new Vector2(0.001f, 0f) }, 16, Stone(_st.Medal, id), extra);
                const int slabs = 8;
                for (int i = 0; i < slabs; i++)
                    Slab(m, s * 0.42f, s * 0.82f, i / (float)slabs * 2f * Pi, (i + 1) / (float)slabs * 2f * Pi, 0.022f, -0.004f * Rand(i, id, 831), default, 0.02f, 0.05f, 2, 1, Stone(Pal.Mul(_st.StoneA, 0.88f + 0.3f * Rand(i, id, 832)), id + i), extra);
                for (int i = 0; i < rim; i++)
                    Slab(m, s * 0.8f, s, i / (float)rim * 2f * Pi, (i + 1) / (float)rim * 2f * Pi, 0.022f, 0.045f + 0.012f * Rand(i, id, 833), default, 0.026f, 0.2f, 2, 1, Stone(Pal.Mul(_st.Curb, 0.9f + 0.25f * Rand(i, id, 834)), id + i + 20), extra);
                float emit = state == SpireState.Locked ? 0.6f : 1.35f;
                int from = m.VertexCount;
                Ring(m, s * 0.7f, s * 0.045f, 0.008f, 26, tint, 0f, 0f);
                Ring(m, s * 0.36f, s * 0.035f, 0.008f, 16, tint, 0f, 0f);
                for (int i = 0; i < 6; i++)
                {
                    float a = (i + 0.5f) / 6f * 2f * Pi;
                    Strip(m, new[] { Polar(s * 0.4f, a), Polar(s * 0.66f, a) }, s * 0.03f, 0.008f, false, tint, 0f, 0f);
                }
                for (int i = from; i < m.VertexCount; i++) m.Extra[i] = new Vector4(0f, emit, 0f, 0f);
            }

            /// <summary>Đế bệ hình chóp ngược thu dần vào tường (như ổ gác chìa ra ở thành cổ).</summary>
            private void Corbel(Vector3 at, float a, float s, float depth, int id, int sides)
            {
                (float y, float r)[] prof = { (-0.13f, 0.98f), (-0.26f, 0.98f), (-0.31f, 0.88f), (-0.45f, 0.84f), (-0.5f, 0.7f), (-0.68f, 0.62f), (-0.73f, 0.48f), (-0.92f, 0.38f), (-1f, 0.16f) };
                MeshData m = _m;
                Vector3 o = Dir(a), wall = o * (WallR - 0.1f) + new Vector3(0f, at.Y, 0f);
                PaintFn paint = Stone(_st.StoneB, id + 7, 0.5f);
                int start = m.VertexCount, n = prof.Length;
                for (int j = 0; j < n; j++)
                for (int i = 0; i <= sides; i++)
                {
                    float t = -prof[j].y, ang = i / (float)sides * 2f * Pi;
                    Vector3 c = Vector3.Lerp(at, wall, (float)Math.Pow(t, 1.25)), d = Dir(ang);
                    float dr = j == 0 ? 0f : (prof[j - 1].r - prof[j].r) * s / Math.Max(0.02f, (prof[j - 1].y - prof[j].y) * depth);
                    var p = new Vector3(c.X, at.Y - t * depth, c.Z) + d * prof[j].r * s;
                    Vector4 col = paint(p, Vector3.UnitX);
                    m.AddVertex(p, Vector3.Normalize(d - new Vector3(0f, Math.Min(1.4f, dr), 0f)), Pal.Mul(col, (j % 2 == 0 ? 0.98f : 0.74f) * (1f - 0.42f * t)), default, _ex);
                }
                for (int j = 0; j + 1 < n; j++)
                for (int i = 0; i < sides; i++)
                {
                    int q = start + j * (sides + 1) + i;
                    Vector3 d = Dir((i + 0.5f) / sides * 2f * Pi) - new Vector3(0f, 0.3f, 0f);
                    TriOut(m, SceneryMat.Solid, q, q + 1, q + sides + 2, d);
                    TriOut(m, SceneryMat.Solid, q, q + sides + 2, q + sides + 1, d);
                }
            }

            /// <summary>Ngọc màu hệ gắn quanh mép trước của bệ (chừa giữa cho bảng số).</summary>
            private void Gems(Vector3 at, float a, float s, int perSide, Vector4 tint, float emit)
            {
                for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < perSide; i++)
                {
                    float q = a + side * (0.55f + i * 0.27f);
                    Gem(_m, at + Dir(q) * (s + 0.012f) - new Vector3(0f, 0.215f, 0f), Tangent(q), Vector3.UnitY, 0.05f, 0.062f, tint, emit);
                }
            }

            /// <summary>Bảng số tầng: khiên kim loại treo trước bệ, số nổi vàng (khóa = xám). Tinh nhuệ tím, thử thách xanh ngọc, trùm đỏ rượu.</summary>
            private void Plaque(Vector3 at, float a, float s, int floor, SpireFloor f)
            {
                bool boss = f.Kind == SpireKind.Boss;
                float k = boss ? 1.55f : 1f;
                Frame p = Frame.Upright(at + Dir(a) * (s + 0.05f) - new Vector3(0f, 0.23f * k, 0f), a);
                Vector4 back = f.Kind == SpireKind.Boss ? C("#7E1730") : f.Kind == SpireKind.Elite ? C("#5B3A9C") : f.Kind == SpireKind.Trial ? C("#1F6F74") : C("#2E2740");
                Vector4 rim = f.State == SpireState.Locked ? C("#8A87A0") : _gold;
                Vector2[] Shield(float g) => new[]
                {
                    new Vector2(-0.33f * g, 0.2f * g), new Vector2(-0.34f * g, -0.06f * g), new Vector2(-0.2f * g, -0.23f * g), new Vector2(0f, -0.32f * g),
                    new Vector2(0.2f * g, -0.23f * g), new Vector2(0.34f * g, -0.06f * g), new Vector2(0.33f * g, 0.2f * g), new Vector2(0f, 0.25f * g),
                };
                var ex = new Vector4(0.65f, 0f, 0f, 0.05f);
                Brick(_m, p, Shield(k), -0.08f, 0.05f, 0.03f, rim, ex);
                Brick(_m, p, Shield(k * 0.87f), 0.03f, 0.072f, 0.015f, back, ex, 0f, 0.12f);
                Vector4 ink = f.State == SpireState.Locked ? C("#C9C6D8") : f.State == SpireState.Current ? C("#FFE08A") : C("#FFF1CF");
                var num = new MeshData();
                Number(num, floor, 0.31f, 0.052f, ink);
                int from = _m.VertexCount;
                _m.Append(num, p.OnFace(0f, -0.045f * k, 0.082f, k));
                for (int i = from; i < _m.VertexCount; i++) _m.Extra[i] = new Vector4(0.3f, f.State == SpireState.Locked ? 1.1f : f.State == SpireState.Current ? 1.35f : 0.95f, 0f, 0f);
            }

            /// <summary>Cửa vòm của tầng: đang tới lượt = ánh vàng tràn ra, đã qua = sáng ấm, khóa = cửa gỗ đai sắt + ổ khóa đồng.</summary>
            private void Door(float a, float h, int floor, SpireFloor f)
            {
                const float half = 0.4f, spring = 0.84f;
                Frame w = Frame.Wall(a, h);
                _holes.Add(new Vector4(a, h - 0.1f, h + spring + half * 0.93f, half + 0.02f));
                Vector4 frame = f.Kind == SpireKind.Elite ? Pal.Lerp(_st.Curb, C("#8E6BE0"), 0.45f) : f.Kind == SpireKind.Trial ? Pal.Lerp(_st.Curb, C("#3FB7B0"), 0.45f) : _st.Curb;
                ArchFrame(_m, w, half, spring, 0.19f, 0.17f, 3, 7, Pal.Mul(frame, 1.08f), floor * 13);
                List<Vector2> shape = ArchShape(half, spring);
                Vector3 mid = w.P(0f, 0.62f, 0.5f);
                if (f.State == SpireState.Locked)
                {
                    LockedDoor(w, half, spring, floor);
                    return;
                }
                bool now = f.State == SpireState.Current;
                Vector4 hot = now ? C("#FFE9A8") : C("#FFC27A"), low = now ? C("#FFA62E") : C("#C9642A");
                Pane(_m, w, shape, new Vector2(0f, 0.5f), 0.0f, p => Pal.Lerp(hot, low, Smooth(0.1f, 1.1f, Math.Abs(p.X) * 1.4f + p.Y * 0.55f)), p => now ? 1.7f : 1.1f);
                // cánh cửa mở áp 2 bên
                for (int s = -1; s <= 1; s += 2)
                    Brick(_m, w, Rect(s < 0 ? -half - 0.02f : half - 0.09f, 0.02f, s < 0 ? -half + 0.09f : half + 0.02f, spring + 0.12f), -0.02f, 0.1f, 0.012f, Pal.Mul(_wood, 0.9f), new Vector4(0.1f, 0f, 1f, 0f));
                if (now) Halo(w.P(0f, 1.95f, 0.02f), 0.95f, 2f, 2, C("#FFCB62"), 1.25f);   // cột sáng sau lưng quái: chỗ đang tới lượt
                if (now) Halo(w.P(0f, 0.86f, 0.02f), 1.75f, 1.75f, 6, C("#FFC95E"), 0.95f);
                Halo(w.P(0f, 0.62f, 0.04f), now ? 1.35f : 0.8f, now ? 1.35f : 0.9f, 0, now ? C("#FFC45A") : C("#FFA95A"), now ? 0.8f : 0.4f);
                Glow(mid, now ? 2.3f : 1.7f, 0f, now ? 1.1f : 0.6f);
            }

            private void LockedDoor(in Frame w, float half, float spring, int id)
            {
                const int planks = 5;
                var wood = new Vector4(0.08f, 0f, 1f, 0f);
                float Top(float x) => spring + (float)Math.Sqrt(Math.Max(0f, half * half - x * x));
                for (int i = 0; i < planks; i++)
                {
                    float x0 = -half + 2f * half * i / planks + 0.006f, x1 = -half + 2f * half * (i + 1) / planks - 0.006f, m = (x0 + x1) * 0.5f;
                    Brick(_m, w, new[] { new Vector2(x0, 0f), new Vector2(x1, 0f), new Vector2(x1, Top(x1)), new Vector2(m, Top(m)), new Vector2(x0, Top(x0)) }, 0.03f, 0.05f, 0.014f, Pal.Mul(_wood, 0.8f + 0.4f * Rand(id, i, 841)), wood);
                }
                var iron = new Vector4(0.45f, 0f, 0f, 0.4f);
                foreach (float y in new[] { 0.24f, 0.78f }) Brick(_m, w, Rect(-half, y - 0.045f, half, y + 0.045f), 0.04f, 0.085f, 0.014f, _iron, iron);
                Padlock(w, 0f, 0.49f, 0.08f, 1f);
            }

            /// <summary>Đèn lồng treo trên tay sắt bên phải cửa: tầng đã mở thì sáng (nguồn B của chủ đề hoặc vàng ấm).</summary>
            private void Lantern(float a, float h, SpireState state)
            {
                Frame w = Frame.Wall(a, h);
                const float x = -0.82f, y = 1.34f, z = 0.34f;
                var ex = new Vector4(0.45f, 0f, 0f, 0.3f);
                Shapes.Tube(_m, SceneryMat.Solid, new[] { w.P(x, y - 0.24f, 0.02f), w.P(x, y - 0.02f, z * 0.45f), w.P(x, y, z) }, new[] { 0.022f, 0.02f, 0.016f }, 5, Shapes.Flat(_iron), extra: ex);
                Vector3 c = w.P(x, y - 0.22f, z);
                Prism(_m, Shapes.Place(c + new Vector3(0f, 0.09f, 0f)), 6, 0.115f, 0.02f, 0.09f, 0f, Shapes.Flat(_iron), Shapes.Flat(_iron), ex);
                int from = _m.VertexCount;
                Prism(_m, Shapes.Place(c - new Vector3(0f, 0.1f, 0f)), 6, 0.075f, 0.085f, 0.19f, 0f, Shapes.Flat(C("#FFDFA0")), Shapes.Flat(White), new Vector4(0f, state == SpireState.Locked ? 0.25f : 2f, 0f, 0f));
                SetOwn(_m, from, 0f, 0f);
                Prism(_m, Shapes.Place(c - new Vector3(0f, 0.14f, 0f)), 6, 0.05f, 0.095f, 0.045f, 0f, Shapes.Flat(_iron), Shapes.Flat(_iron), ex);
                if (state == SpireState.Locked) return;
                Halo(c, 0.62f, 0.62f, 0, C("#FFB45E"), 0.75f);
                Glow(c, 2f, 0f, 1.05f);
            }

            // ------------------------------------------------------------------ số tầng

            /// <summary>Số tầng bằng nét dày trên mặt phẳng XZ (x phải, z lên), giữa ở gốc, cao `h`.</summary>
            private static void Number(MeshData m, int value, float h, float width, Vector4 col)
            {
                string s = value.ToString();
                float w = h * 0.6f, gap = h * 0.17f, one = h * 0.34f, total = -gap;
                foreach (char c in s) total += (c == '1' ? one : w) + gap;
                float x = -total * 0.5f;
                foreach (char c in s)
                {
                    float cw = c == '1' ? one : w;
                    foreach (Vector2[] line in Digit(c - '0'))
                    {
                        var p = new Vector2[line.Length];
                        for (int i = 0; i < p.Length; i++) p[i] = new Vector2(x + line[i].X * cw, (line[i].Y - 0.5f) * h);
                        Strip(m, p, width, 0f, (line[0] - line[line.Length - 1]).LengthSquared() < 1e-6f && line.Length > 4, col, 0f, 0f);
                    }
                    x += cw + gap;
                }
            }

            private static Vector2[] Curve(float cx, float cy, float rx, float ry, float d0, float d1, int n)
            {
                var o = new Vector2[n + 1];
                for (int i = 0; i <= n; i++)
                {
                    float a = Lerp(d0, d1, i / (float)n) * Pi / 180f;
                    o[i] = new Vector2(cx + (float)Math.Cos(a) * rx, cy + (float)Math.Sin(a) * ry);
                }
                return o;
            }

            /// <summary>Nét chữ số trong ô 0..1 × 0..1.</summary>
            private static IEnumerable<Vector2[]> Digit(int d)
            {
                Vector2 V(float x, float y) => new Vector2(x, y);
                switch (d)
                {
                    case 0: yield return Curve(0.5f, 0.5f, 0.5f, 0.5f, 90f, -270f, 12); break;
                    case 1: yield return new[] { V(0f, 0.78f), V(0.62f, 1f), V(0.62f, 0f) }; break;
                    case 2:
                    {
                        var l = new List<Vector2>(Curve(0.5f, 0.69f, 0.48f, 0.31f, 165f, -28f, 7)) { V(0.03f, 0.03f), V(1f, 0.03f) };
                        yield return l.ToArray();
                        break;
                    }
                    case 3: yield return Curve(0.45f, 0.74f, 0.46f, 0.26f, 150f, -90f, 7); yield return Curve(0.45f, 0.26f, 0.52f, 0.27f, 90f, -155f, 8); yield return new[] { V(0.24f, 0.495f), V(0.6f, 0.495f) }; break;
                    case 4: yield return new[] { V(0.72f, 0f), V(0.72f, 1f), V(0f, 0.3f), V(1f, 0.3f) }; break;
                    case 5:
                    {
                        var l = new List<Vector2> { V(0.92f, 0.97f), V(0.16f, 0.97f), V(0.09f, 0.55f) };
                        l.AddRange(Curve(0.46f, 0.32f, 0.52f, 0.32f, 118f, -150f, 8));
                        yield return l.ToArray();
                        break;
                    }
                    case 6: yield return new[] { V(0.8f, 1f), V(0.42f, 0.78f), V(0.12f, 0.48f), V(0.02f, 0.3f) }; yield return Curve(0.5f, 0.31f, 0.48f, 0.31f, 180f, -180f, 11); break;
                    case 7: yield return new[] { V(0f, 0.97f), V(0.97f, 0.97f), V(0.34f, 0f) }; break;
                    case 8: yield return Curve(0.5f, 0.755f, 0.4f, 0.245f, 90f, -270f, 10); yield return Curve(0.5f, 0.26f, 0.5f, 0.26f, 90f, -270f, 11); break;
                    default: yield return new[] { V(0.2f, 0f), V(0.58f, 0.22f), V(0.88f, 0.52f), V(0.98f, 0.7f) }; yield return Curve(0.5f, 0.69f, 0.48f, 0.31f, 0f, -360f, 11); break;
                }
            }

            // ------------------------------------------------------------------ nướng ánh sáng

            /// <summary>UV0 = hắt sáng nguồn A / B từ đèn, cửa, vật phát sáng; bóng tiếp xúc nhân thẳng vào màu đỉnh.</summary>
            private void Bake(MeshData m, bool dark = true)
            {
                for (int i = 0; i < m.VertexCount; i++)
                {
                    Vector3 p = m.Pos[i], n = m.Nrm[i];
                    if (dark)
                    {
                        float ao = 1f;
                        foreach (ArenaGlow g in _darks)
                        {
                            float dy = g.Pos.Y - p.Y;
                            if (dy > g.Radius || dy < -g.Radius) continue;
                            float q = 1f - (g.Pos - p).LengthSquared() / (g.Radius * g.Radius);
                            if (q > 0f) ao *= 1f - g.A * q * q;
                        }
                        if (ao < 0.999f) m.Col[i] = Pal.Mul(m.Col[i], ao);
                    }
                    Vector2 uv = m.Uv[i];
                    if (uv.X <= -1f)
                    {
                        m.Uv[i] = new Vector2(-1f - uv.X, -1f - uv.Y);
                        continue;
                    }
                    float a = 0f, b = 0f;
                    foreach (ArenaGlow g in _glows)
                    {
                        float dy = g.Pos.Y - p.Y;
                        if (dy > g.Radius || dy < -g.Radius) continue;
                        Vector3 d = g.Pos - p;
                        float d2 = d.LengthSquared(), r2 = g.Radius * g.Radius;
                        if (d2 >= r2) continue;
                        float k = 1f - d2 / r2, len = (float)Math.Sqrt(d2);
                        k *= k * (0.25f + 0.75f * Math.Max(0f, len > 1e-3f ? Vector3.Dot(n, d / len) : 1f));
                        a += g.A * k;
                        b += g.B * k;
                    }
                    m.Uv[i] = new Vector2(Math.Min(a, 2.5f), Math.Min(b, 2.5f));
                }
            }
        }

        /// <summary>1 thẻ sáng quay về camera (PawAI/ArenaFlow kiểu 3): nửa rộng w, nửa cao h; độ mạnh gói trong A đỉnh (÷ 8).</summary>
        public static void LightCard(MeshData m, Vector3 at, float w, float h, int shape, Vector4 rgb, float power, float phase = 0f)
        {
            var c = new Vector4(rgb.X, rgb.Y, rgb.Z, Clamp01(power / 8f));
            var e = new Vector4(w, h, shape, phase);
            int i = m.AddVertex(at, Vector3.UnitY, c, new Vector2(-1f, -1f), e);
            m.AddVertex(at, Vector3.UnitY, c, new Vector2(-1f, 1f), e);
            m.AddVertex(at, Vector3.UnitY, c, new Vector2(1f, 1f), e);
            m.AddVertex(at, Vector3.UnitY, c, new Vector2(1f, -1f), e);
            // góc thẻ nằm ở UV: vị trí đỉnh trùng nhau, shader đẩy ra theo (nửa rộng, nửa cao)
            m.AddQuad(SceneryMat.Glow, i, i + 1, i + 2, i + 3);
        }
    }
}
