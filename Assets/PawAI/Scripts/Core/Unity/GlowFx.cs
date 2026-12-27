using System.Collections.Generic;
using PawAI.Core.Fx;
using UnityEngine;
using UnityEngine.Rendering;

namespace PawAI.Core.Unity
{
    /// <summary>
    /// Hình của 1 hạt sáng = 1 ô trong tấm texture tạo bằng code (<see cref="FxTextureMath"/>). Phase 25 thêm các ô có nhiễu:
    /// lưỡi lửa, bông khói, sóng xung kích, tia kim, vệt chém (dải cung), vết móng, nứt đất, nước bắn, sét, lông vũ, vòng phép, mảnh pha lê.
    /// </summary>
    public enum GlowShape
    {
        Dot = 0, Ring = 1, Streak = 2, Star = 3,
        Flame = 4, Smoke = 5, Shock = 6, Spark = 7, Slash = 8, Claw = 9, Crack = 10, Splash = 11, Bolt = 12, Feather = 13, Rune = 14, Shard = 15,
        /// <summary>Lễ tiến hóa (26/12): cánh hoa sáng, viền vòng phép dấu chân mèo (DrawRim), tia nắng loe, dấu chân, chớp ống kính, vành mảnh, tim, rèm sáng.</summary>
        Petal = 16, Rim = 17, Ray = 18, Paw = 19, Flare = 20, Halo = 21, Heart = 22, Curtain = 23,
    }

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
    /// Vệt chém hình cung (Phase 25): dải cong trên mặt phẳng (U, V) quanh Center, quét từ góc From tới To (độ).
    /// Đầu vệt chạy hết trong Sweep giây, đuôi đuổi theo, gặp đầu lúc hết Life. Mép ngoài sắc + lõi trắng nóng, mép trong mờ dần (ô Slash).
    /// </summary>
    public struct ArcGlow
    {
        public Vector3 Center, U, V;
        public float Radius, From, To, Width, Sweep, Life, Opacity;
        public Color Color, EndColor;

        /// <summary>Ô texture (mặc định Slash).</summary>
        public GlowShape Shape;

        /// <summary>Bán kính nở thêm (m) suốt đời vệt (sóng chém bay ra).</summary>
        public float Grow;

        public Transform Follow;
    }

    /// <summary>
    /// Hạt sáng cộng màu cho hiệu ứng chiêu (Phase 11.2). Mọi hạt gom vào 1 mesh động, vẽ 1 lần bằng shader "PawAI/GlowAdd"
    /// (Resources/Shaders): nhẹ cho điện thoại. Mỗi hạt là 1 tấm vuông quay về camera (hoặc nằm trên đất / kéo dài thành vệt),
    /// màu HDR + Bloom => phát sáng. Không có shader (lỗi biên dịch) thì không vẽ gì, chỉ báo 1 lần.
    /// Chỉ là hình: không ảnh hưởng luật trận.
    /// </summary>
    public sealed class GlowFx : MonoBehaviour
    {
        private const int Cols = FxTextureMath.Columns, Rows = FxTextureMath.Rows;
        private const int CellPixels = 128;
        private const float InsetU = 0.5f / (CellPixels * Cols), InsetV = 0.5f / (CellPixels * Rows);
        private const int ArcSegments = 14;

        private struct Ribbon
        {
            public ArcGlow A;
            public float Age;
        }

        private struct Particle
        {
            public Glow G;
            public float Age;
        }

        private static Material _material;
        private static bool _warned;
        private static float _soften;

        /// <summary>Quầng + khói được chồng tới mức này (tổng m² × độ sáng) thì để nguyên; hơn nữa thì cả nhóm cùng dịu (chỉ khi `soften` bật).</summary>
        private const float BlobRoom = 70f, VeilSize = 60f;
        private float _blobs, _blobsNew, _blobGain = 1f;
        private bool _nanWarned;

        /// <summary>Thân 2 bé (chỗ người chơi phải luôn nhìn thấy): khung hình này đang bị phủ bao nhiêu sáng, vượt `_room` thì lớp nào phủ lên đó phải dịu còn mấy phần.</summary>
        private readonly Vector3[] _bodies = new Vector3[2];
        private readonly float[] _heat = new float[2], _ease = new float[2];
        private int _bodyCount;
        private float _room;

        private Particle[] _p;
        private int _count;
        private readonly Ribbon[] _arcs = new Ribbon[64];
        private int _arcCount;
        private readonly List<ArcGlow> _nowArcs = new List<ArcGlow>();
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

        private float _veil;
        private Color _veilTint;

        /// <summary>
        /// Phase 25: tối cả sân trong frame này (tuyệt kỹ): 1 tấm tối phủ trước camera, vẽ TRƯỚC mọi hạt sáng nên hiệu ứng
        /// vẫn rực trên nền tối. amount 0..1; gọi mỗi frame muốn giữ tối, lấy mức lớn nhất trong frame.
        /// </summary>
        public void Veil(float amount, Color tint)
        {
            if (amount <= _veil) return;
            _veil = Mathf.Clamp01(amount);
            _veilTint = tint;
        }

        public int Count => _count;

        /// <summary>
        /// Độ sáng chung + lõi trắng của MỌI hạt (vật liệu dùng chung), mặt sân cao bao nhiêu để hạt mờ dần khi chạm đất, quầng / khói to hơn `soften` mét
        /// (tia nổ, vòng phép: to hơn 2,4 lần số đó) thì dịu dần để vụ nổ lớn không phủ trắng cả 2 bé. Mặc định 1, 1, không có mặt sân, không dịu;
        /// sân tháp dùng mức dịu hơn vì nền nhiều chi tiết, xong trận trả về mặc định.
        /// </summary>
        public static void Tone(float gain = 1f, float hot = 1f, float floorY = -1000f, float soften = 0f)
        {
            _soften = soften;
            Material m = SharedMaterial();
            if (m == null) return;
            m.SetFloat("_Gain", gain);
            m.SetFloat("_Hot", hot);
            m.SetFloat("_FloorY", floorY);
        }

        /// <summary>
        /// Gọi mỗi khung hình: giữ cho thân 2 bé không bị cháy trắng. Khiên + ấn + vệt chém + lửa thường nổ cùng lúc ngay trên thân; tổng sáng phủ lên thân vượt `room`
        /// thì riêng những lớp đang phủ thân dịu bớt, tia văng ra ngoài + vòng dưới đất giữ nguyên. Không gọi thì vẽ như cũ.
        /// </summary>
        public void Protect(Vector3 a, Vector3 b, float room)
        {
            _bodies[0] = a;
            _bodies[1] = b;
            _bodyCount = 2;
            _room = room;
        }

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
            if (!Ready || !(g.Life > 0f) || _count >= _p.Length || !Finite(g.Pos) || !Finite(g.Vel)) return;
            if (g.Stretch <= 0f) g.Stretch = 1f;
            if (Blob(g)) _blobsNew += g.Size * g.Size * Bright(g.Color);
            _p[_count++] = new Particle { G = g };
        }

        /// <summary>
        /// Vẽ 1 tấm CHỈ trong frame này (gọi mỗi frame từ Update): khiên, tia, vòng dưới chân bám theo thú đang chạy.
        /// Size / Color dùng y nguyên (không đổi theo đời hạt).
        /// </summary>
        public void Draw(Glow g)
        {
            if (!Ready || _now.Count >= _p.Length || !Finite(g.Pos)) return;
            if (g.Stretch <= 0f) g.Stretch = 1f;
            g.FadeIn = 0f;
            g.Life = 1f;
            g.EndSize = g.Size;
            g.EndColor = g.Color;
            _now.Add(g);
        }

        /// <summary>Phát 1 vệt chém hình cung (tối đa 64 vệt cùng lúc, đầy thì bỏ).</summary>
        public void Arc(ArcGlow a)
        {
            if (!Ready || a.Life <= 0f || _arcCount >= _arcs.Length || a.Radius <= 0f) return;
            if (a.Sweep <= 0f) a.Sweep = a.Life * 0.3f;
            if (a.Shape == GlowShape.Dot) a.Shape = GlowShape.Slash;
            _arcs[_arcCount++] = new Ribbon { A = a };
        }

        /// <summary>Vẽ trọn 1 dải cung CHỈ frame này (khiên, cánh khép...): cả cung hiện đủ, không quét, không mờ.</summary>
        public void DrawArc(ArcGlow a)
        {
            if (!Ready || a.Radius <= 0f || _nowArcs.Count >= 64) return;
            if (a.Shape == GlowShape.Dot) a.Shape = GlowShape.Slash;
            _nowArcs.Add(a);
        }

        /// <summary>
        /// Mặt đất cao bao nhiêu ở (x, z). Có thì vòng sáng / vòng phép nằm trên đất uốn theo gò đất (26/12: vòng tiến hóa bị mô đất cắt cụt);
        /// không có thì nằm phẳng như cũ (sân đấu).
        /// </summary>
        public System.Func<float, float, float> GroundHeight { get; set; }

        private struct Patch
        {
            public int From, Cols, Rows;
            public GlowShape Shape;
            public Color Color;
            public float Opacity;
            public bool Soft;
        }

        private readonly List<Patch> _patches = new List<Patch>();
        private readonly List<Vector3> _patchPts = new List<Vector3>();

        /// <summary>
        /// 1 mặt cong (cánh hoa, rèm sáng) CHỈ trong frame này: `p` gồm rows hàng × cols điểm, hàng đầu = đáy ô (v = -1), cột đầu = mép trái ô.
        /// `soft`: chỗ mặt cong quay cạnh về phía máy thì mờ đi (rèm sáng tròn không còn 2 vạch đứng ở 2 bên).
        /// </summary>
        public void DrawPatch(List<Vector3> p, int cols, int rows, GlowShape shape, Color color, float opacity, bool soft = false)
        {
            if (!Ready || cols < 2 || rows < 2 || p.Count != cols * rows || color.a <= 0.002f || _patches.Count >= 48 || _patchPts.Count + p.Count > 4000) return;
            foreach (Vector3 v in p)
                if (!Finite(v)) return;
            _patches.Add(new Patch { From = _patchPts.Count, Cols = cols, Rows = rows, Shape = shape, Color = color, Opacity = opacity, Soft = soft });
            _patchPts.AddRange(p);
        }

        private void AddPatch(in Patch d, Vector3 eye)
        {
            CellUv(d.Shape, out float u0, out float u1, out float v0, out float v1);
            var op = new Vector2(Mathf.Clamp01(d.Opacity), 0f);
            int b = _verts.Count;
            for (int y = 0; y < d.Rows; y++)
                for (int x = 0; x < d.Cols; x++)
                {
                    Vector3 at = _patchPts[d.From + y * d.Cols + x];
                    _verts.Add(at);
                    _uvs.Add(new Vector2(Mathf.Lerp(u0, u1, x / (d.Cols - 1f)), Mathf.Lerp(v0, v1, y / (d.Rows - 1f))));
                    Color c = d.Color;
                    if (d.Soft)
                    {
                        Vector3 side = _patchPts[d.From + y * d.Cols + Mathf.Min(x + 1, d.Cols - 1)] - _patchPts[d.From + y * d.Cols + Mathf.Max(x - 1, 0)];
                        Vector3 rise = _patchPts[d.From + Mathf.Min(y + 1, d.Rows - 1) * d.Cols + x] - _patchPts[d.From + Mathf.Max(y - 1, 0) * d.Cols + x];
                        float face = Mathf.Abs(Vector3.Dot(Vector3.Cross(side, rise).normalized, (eye - at).normalized));
                        c.a *= Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(face * 1.5f - 0.12f));
                    }
                    _cols.Add(c);
                    _opacity.Add(op);
                }
            GridTris(b, d.Cols, d.Rows);
        }

        private struct Sheet
        {
            public int From, Cols, Rows;
            public float Opacity;
        }

        private readonly List<Sheet> _sheets = new List<Sheet>();
        private readonly List<Vector3> _sheetPts = new List<Vector3>();
        private readonly List<Color> _sheetCols = new List<Color>();

        /// <summary>
        /// 1 tấm lưới đứng yên trong thế giới, mỗi đỉnh 1 màu (cầu vồng của vườn) CHỈ trong frame này: `p` gồm nhiều hàng × cols điểm. Không quay theo máy quay,
        /// không dùng hình của ô texture: đậm nhạt nằm hết ở alpha của `c`.
        /// </summary>
        public void DrawSheet(List<Vector3> p, List<Color> c, int cols, float opacity)
        {
            if (!Ready || cols < 2 || p.Count < cols * 2 || p.Count % cols != 0 || c.Count != p.Count || _sheetPts.Count + p.Count > 4000) return;
            foreach (Vector3 v in p)
                if (!Finite(v)) return;
            _sheets.Add(new Sheet { From = _sheetPts.Count, Cols = cols, Rows = p.Count / cols, Opacity = opacity });
            _sheetPts.AddRange(p);
            _sheetCols.AddRange(c);
        }

        private void AddSheet(in Sheet d)
        {
            CellUv(GlowShape.Dot, out float u0, out float u1, out float v0, out float v1);
            var mid = new Vector2((u0 + u1) * 0.5f, (v0 + v1) * 0.5f);   // giữa chấm mềm = đặc
            var op = new Vector2(Mathf.Clamp01(d.Opacity), 0f);
            int b = _verts.Count;
            for (int i = 0; i < d.Cols * d.Rows; i++)
            {
                _verts.Add(_sheetPts[d.From + i]);
                _uvs.Add(mid);
                _cols.Add(_sheetCols[d.From + i]);
                _opacity.Add(op);
            }
            GridTris(b, d.Cols, d.Rows);
        }

        private void GridTris(int b, int cols, int rows)
        {
            for (int y = 0; y + 1 < rows; y++)
                for (int x = 0; x + 1 < cols; x++)
                {
                    int q = b + y * cols + x;
                    _tris.Add(q);
                    _tris.Add(q + cols);
                    _tris.Add(q + cols + 1);
                    _tris.Add(q);
                    _tris.Add(q + cols + 1);
                    _tris.Add(q + 1);
                }
        }

        /// <summary>Tấm nằm đất chia lưới, từng đỉnh đặt theo mặt đất: vòng phép to không bị gò đất cắt.</summary>
        private void AddDraped(Vector3 center, Vector3 ax, Vector3 ay, float reach, GlowShape shape, Color c, float opacity)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt(reach / 0.3f), 2, 9) + 1;
            CellUv(shape, out float u0, out float u1, out float v0, out float v1);
            var op = new Vector2(Mathf.Clamp01(opacity), 0f);
            float lift = Mathf.Clamp(center.y - GroundHeight(center.x, center.z), 0.03f, 0.3f);
            int b = _verts.Count;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float s = x / (n - 1f), t = y / (n - 1f);
                    Vector3 at = center + ax * (s * 2f - 1f) + ay * (t * 2f - 1f);
                    at.y = GroundHeight(at.x, at.z) + lift;
                    _verts.Add(at);
                    _uvs.Add(new Vector2(Mathf.Lerp(u0, u1, s), Mathf.Lerp(v0, v1, t)));
                    _cols.Add(c);
                    _opacity.Add(op);
                }
            GridTris(b, n, n);
        }

        /// <summary>
        /// Vành tròn nằm trên đất (uốn theo mặt đất) CHỈ trong frame này, từ bán kính `inner` tới `outer`: ô `shape` lặp `beats` nhịp quanh vòng nên nét căng dù
        /// vòng to. beats = 0: vành trơn (đường tròn mảnh, mép mềm). `sweep` 0..1: mới vẽ được bao nhiêu vòng (vòng phép tự vẽ ra).
        /// </summary>
        public void DrawRim(Vector3 center, float inner, float outer, float angle, int beats, GlowShape shape, Color color, float opacity, float sweep = 1f)
        {
            if (!Ready || _rims.Count >= 16 || outer <= 0.01f || outer <= inner || color.a <= 0.002f || sweep <= 0.001f || !Finite(center)) return;
            _rims.Add(new Rim { Center = center, Inner = Mathf.Max(0f, inner), Outer = outer, Angle = angle, Beats = Mathf.Max(0, beats), Shape = shape, Color = color, Opacity = opacity,
                                Sweep = Mathf.Clamp01(sweep) });
        }

        private struct Rim
        {
            public Vector3 Center;
            public float Inner, Outer, Angle, Opacity, Sweep;
            public int Beats;
            public GlowShape Shape;
            public Color Color;
        }

        private readonly List<Rim> _rims = new List<Rim>();

        private void AddRim(in Rim r)
        {
            CellUv(r.Beats > 0 ? r.Shape : GlowShape.Streak, out float u0, out float u1, out float v0, out float v1);
            float mid = (u0 + u1) * 0.5f;
            int per = r.Beats > 0 ? Mathf.Max(2, Mathf.CeilToInt(48f / r.Beats)) : 1, n = r.Beats > 0 ? r.Beats * per : 48;
            var op = new Vector2(Mathf.Clamp01(r.Opacity), 0f);
            float ground = GroundHeight != null ? GroundHeight(r.Center.x, r.Center.z) : r.Center.y, lift = Mathf.Clamp(r.Center.y - ground, 0.02f, 0.3f);
            int b = _verts.Count;
            for (int i = 0; i <= n; i++)
            {
                float k = i / (float)n, a = (r.Angle + 360f * k * r.Sweep) * Mathf.Deg2Rad, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                float beat = i / (float)per, f = beat - Mathf.Floor(beat);
                if (((int)Mathf.Floor(beat) & 1) == 1) f = 1f - f;   // soi gương từng nhịp: 2 nhịp cạnh nhau liền nét
                float u = r.Beats > 0 ? Mathf.Lerp(u0, u1, f) : mid;
                Color c = r.Color;
                if (r.Sweep < 0.999f) c.a *= Mathf.Clamp01((1f - k) * 6f) * 0.7f + 0.3f;
                for (int e = 0; e < 2; e++)
                {
                    float rad = e == 0 ? r.Inner : r.Outer;
                    var at = new Vector3(r.Center.x + cos * rad, r.Center.y, r.Center.z + sin * rad);
                    if (GroundHeight != null) at.y = GroundHeight(at.x, at.z) + lift;
                    _verts.Add(at);
                    _uvs.Add(new Vector2(u, e == 0 ? v0 : v1));
                    _cols.Add(c);
                    _opacity.Add(op);
                }
                if (i == 0) continue;
                int q = b + (i - 1) * 2;
                _tris.Add(q);
                _tris.Add(q + 1);
                _tris.Add(q + 3);
                _tris.Add(q);
                _tris.Add(q + 3);
                _tris.Add(q + 2);
            }
        }

        private struct Band
        {
            public bool Air;   // dải lụa bay trong không khí (mặt quay về máy quay), không nằm trên đất
            public int From, Count;
            public float Width, Opacity;
            public Color Color;
        }

        private readonly List<Band> _bands = new List<Band>();
        private readonly List<Vector3> _bandPts = new List<Vector3>();

        /// <summary>
        /// 1 dải sáng LIỀN nằm trên mặt đất theo đường gấp khúc, chỉ frame này: mép mềm, 2 đầu thon, góc quay không hở và không chồng thành hạt
        /// (khác vẽ từng đoạn vệt gối đầu nhau). Các điểm nên cách nhau đều đều.
        /// </summary>
        public void DrawBand(List<Vector3> p, float width, Color color, float opacity)
        {
            if (!Ready || p.Count < 2 || width <= 0.005f || _bands.Count >= 16 || _bandPts.Count + p.Count > 2000) return;
            foreach (Vector3 v in p)
                if (!Finite(v)) return;
            _bands.Add(new Band { From = _bandPts.Count, Count = p.Count, Width = width, Opacity = opacity, Color = color });
            _bandPts.AddRange(p);
        }

        /// <summary>
        /// Dải lụa sáng bay trong không khí, chỉ frame này: điểm đầu danh sách = đuôi (mờ, thon), điểm cuối = đầu dải (sáng, đầy). Mặt dải luôn quay về máy quay.
        /// </summary>
        public void DrawRibbon(List<Vector3> p, float width, Color color, float opacity)
        {
            int had = _bands.Count;
            DrawBand(p, width, color, opacity);
            if (_bands.Count == had) return;
            Band d = _bands[had];
            d.Air = true;
            _bands[had] = d;
        }

        private void AddBand(in Band d, Vector3 camFwd)
        {
            CellUv(GlowShape.Streak, out float u0, out float u1, out float v0, out float v1);
            float mid = (u0 + u1) * 0.5f;
            var op = new Vector2(Mathf.Clamp01(d.Opacity), 0f);
            int b = _verts.Count, last = d.Count - 1;
            for (int i = 0; i <= last; i++)
            {
                Vector3 at = _bandPts[d.From + i], t = _bandPts[d.From + Mathf.Min(last, i + 1)] - _bandPts[d.From + Mathf.Max(0, i - 1)];
                Vector3 side = Normalized(d.Air ? Cross(camFwd, t) : new Vector3(-t.z, 0f, t.x));
                float k = last > 0 ? i / (float)last : 0f, thin = Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(k / 0.16f)) * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01((1f - k) / 0.08f));
                if (d.Air) thin = Mathf.Lerp(0.12f, 1f, k * k);
                side *= d.Width * 0.5f * thin;
                _verts.Add(at + side);
                _verts.Add(at - side);
                _uvs.Add(new Vector2(mid, v1));
                _uvs.Add(new Vector2(mid, v0));
                Color c = d.Color;
                c.a *= d.Air ? k * Mathf.Clamp01(0.3f + k) : Mathf.Clamp01(0.25f + k / 0.12f) * Mathf.Clamp01(0.25f + (1f - k) / 0.05f);
                _cols.Add(c);
                _cols.Add(c);
                _opacity.Add(op);
                _opacity.Add(op);
                if (i == 0) continue;
                int q = b + (i - 1) * 2;
                _tris.Add(q);
                _tris.Add(q + 1);
                _tris.Add(q + 3);
                _tris.Add(q);
                _tris.Add(q + 3);
                _tris.Add(q + 2);
            }
        }

        private struct Comet
        {
            public Vector3 Head, Mid, Tail;
            public float Width;
            public Color Hot, Cold;
        }

        private readonly List<Comet> _comets = new List<Comet>();

        /// <summary>
        /// 1 tia có đuôi (pháo hoa, sao băng), chỉ frame này: dải liền đầu → giữa → đuôi quay về camera, đầu to và sáng, đuôi thon và tắt dần.
        /// 6 đỉnh mỗi tia: rẻ hơn hẳn so với rải hạt dọc đường bay. Cộng sáng thuần.
        /// </summary>
        public void DrawComet(Vector3 head, Vector3 mid, Vector3 tail, float width, Color hot, Color cold)
        {
            if (!Ready || width <= 0.002f || _comets.Count >= 1200 || !Finite(head) || !Finite(mid) || !Finite(tail)) return;
            _comets.Add(new Comet { Head = head, Mid = mid, Tail = tail, Width = width, Hot = hot, Cold = cold });
        }

        private void AddComet(in Comet c, Vector3 camFwd)
        {
            Vector3 a = OnScreen(c.Head - c.Mid, camFwd, out float la), b = OnScreen(c.Mid - c.Tail, camFwd, out float lb);
            if (la + lb < 1e-4f) return;
            if (la < 1e-4f) a = b;
            if (lb < 1e-4f) b = a;
            CellUv(GlowShape.Streak, out float u0, out float u1, out float v0, out float v1);
            float mid = (u0 + u1) * 0.5f;
            Color half = Color.Lerp(c.Cold, c.Hot, 0.42f), end = c.Cold;
            end.a = 0f;
            int i = _verts.Count;
            Pair(c.Head, Normalized(Cross(camFwd, a)) * (c.Width * 0.5f), c.Hot);
            Pair(c.Mid, Normalized(Cross(camFwd, a + b)) * (c.Width * 0.36f), half);
            Pair(c.Tail, Normalized(Cross(camFwd, b)) * (c.Width * 0.1f), end);
            for (int k = 0; k < 2; k++, i += 2)
            {
                _tris.Add(i);
                _tris.Add(i + 1);
                _tris.Add(i + 3);
                _tris.Add(i);
                _tris.Add(i + 3);
                _tris.Add(i + 2);
            }

            void Pair(Vector3 at, Vector3 side, Color col)
            {
                _verts.Add(at + side);
                _verts.Add(at - side);
                _uvs.Add(new Vector2(mid, v1));
                _uvs.Add(new Vector2(mid, v0));
                for (int k = 0; k < 2; k++)
                {
                    _cols.Add(col);
                    _opacity.Add(Vector2.zero);
                }
            }
        }

        /// <summary>Xóa hết hạt (vd lúc rời màn đấu).</summary>
        public void Clear()
        {
            _count = 0;
            _arcCount = 0;
            _nowArcs.Clear();
            _now.Clear();
            _bands.Clear();
            _bandPts.Clear();
            _patches.Clear();
            _patchPts.Clear();
            _sheets.Clear();
            _sheetPts.Clear();
            _sheetCols.Clear();
            _rims.Clear();
            _comets.Clear();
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
            float heat = _blobs + _blobsNew;   // khung hình trước + hạt vừa phát: nhiều quầng chồng 1 chỗ thì cùng dịu, không cháy trắng
            _blobGain = heat > BlobRoom ? (BlobRoom + (heat - BlobRoom) * 0.2f) / heat : 1f;
            _blobs = _blobsNew = 0f;
            if (_veil > 0.005f && cam != null)
            {
                Color vt = _veilTint;
                vt.a = 1f;
                AddQuad(new Particle { G = new Glow { Pos = cam.transform.position + camFwd * 1f, Size = VeilSize, Color = vt, Opacity = _veil, Life = 1f, Shape = GlowShape.Dot } }, camRight, camUp, camFwd);
            }
            _veil = 0f;
            Weigh(dt, camRight, camUp, camFwd);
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
                { int f = _verts.Count; AddQuad(p, camRight, camUp, camFwd); Guard(f); }
            }
            _count = alive;
            int arcs = 0;
            for (int i = 0; i < _arcCount; i++)
            {
                Ribbon r = _arcs[i];
                r.Age += dt;
                if (r.Age >= r.A.Life) continue;
                _arcs[arcs++] = r;
                { int f = _verts.Count; AddRibbon(r, camFwd); Guard(f); }
            }
            _arcCount = arcs;
            foreach (ArcGlow a in _nowArcs)
            {
                ArcGlow full = a;
                full.Sweep = 1e-3f;
                full.Life = 1e3f;
                full.Grow = 0f;
                if (full.EndColor.a <= 0f && full.EndColor.r <= 0f && full.EndColor.g <= 0f && full.EndColor.b <= 0f) full.EndColor = full.Color;
                { int f = _verts.Count; AddRibbon(new Ribbon { A = full, Age = 2e-3f }, camFwd); Guard(f); }
            }
            _nowArcs.Clear();
            foreach (Rim d in _rims) { int f = _verts.Count; AddRim(d); Guard(f); }
            _rims.Clear();
            foreach (Patch d in _patches) { int f = _verts.Count; AddPatch(d, cam.transform.position); Guard(f); }
            _patches.Clear();
            _patchPts.Clear();
            foreach (Sheet d in _sheets) { int f = _verts.Count; AddSheet(d); Guard(f); }
            _sheets.Clear();
            _sheetPts.Clear();
            _sheetCols.Clear();
            foreach (Band d in _bands) { int f = _verts.Count; AddBand(d, camFwd); Guard(f); }
            _bands.Clear();
            _bandPts.Clear();
            foreach (Comet c in _comets) { int f = _verts.Count; AddComet(c, camFwd); Guard(f); }
            _comets.Clear();
            foreach (Glow g in _now) { int f = _verts.Count; AddQuad(new Particle { G = g }, camRight, camUp, camFwd); Guard(f); }
            _now.Clear();
            _bodyCount = 0;
            _mesh.Clear();
            if (_verts.Count == 0) return;
            _mesh.SetVertices(_verts);
            _mesh.SetColors(_cols);
            _mesh.SetUVs(0, _uvs);
            _mesh.SetUVs(1, _opacity);
            _mesh.SetTriangles(_tris, 0);   // tự tính lại khung bao
        }

        /// <summary>Cỡ + màu của hạt lúc này (đã tính hiện dần, mờ dần, dịu theo cỡ).</summary>
        private static Color Now(in Particle p, out float size)
        {
            Glow g = p.G;
            float t = Mathf.Clamp01(p.Age / g.Life);
            size = Mathf.Lerp(g.Size, g.EndSize, t);
            Color c = Color.Lerp(g.Color, g.EndColor, t);
            float fadeIn = g.FadeIn > 0f ? Mathf.Clamp01(t / g.FadeIn) : 1f;
            float fadeOut = 1f - Smooth(Mathf.Clamp01((t - 0.35f) / 0.65f));   // giữ sáng 1/3 đầu đời rồi mờ dần
            c.a *= fadeIn * fadeOut;
            if (_soften > 0f && size > _soften)
            {
                float room = _soften * RoomOf(g);
                if (size > room) c.a *= room / size;
            }
            return c;
        }

        /// <summary>Đo trước khi vẽ: mỗi thân đang bị phủ tổng bao nhiêu sáng, từ đó ra mức dịu của khung hình này.</summary>
        private void Weigh(float dt, Vector3 camRight, Vector3 camUp, Vector3 camFwd)
        {
            for (int k = 0; k < _bodyCount; k++) _heat[k] = 0f;
            if (_bodyCount == 0) return;
            for (int i = 0; i < _count; i++)
            {
                Particle p = _p[i];
                p.Age += dt;
                if (p.Age < p.G.Life) WeighQuad(p, camRight, camUp, camFwd);
            }
            foreach (Glow g in _now) WeighQuad(new Particle { G = g }, camRight, camUp, camFwd);
            for (int i = 0; i < _arcCount; i++) WeighArc(_arcs[i].A, 1f - Smooth(Mathf.Clamp01((_arcs[i].Age / _arcs[i].A.Life - 0.55f) / 0.45f)), camFwd);
            foreach (ArcGlow a in _nowArcs) WeighArc(a, 1f, camFwd);
            for (int k = 0; k < _bodyCount; k++) _ease[k] = _heat[k] > _room ? (_room + (_heat[k] - _room) * 0.12f) / _heat[k] : 1f;
        }

        private void WeighQuad(in Particle p, Vector3 camRight, Vector3 camUp, Vector3 camFwd)
        {
            if (p.G.Facing == GlowFacing.Ground || p.G.Size >= VeilSize) return;
            Color c = Now(p, out float size);
            float b = Bright(c);
            if (b < 0.02f) return;
            for (int k = 0; k < _bodyCount; k++) _heat[k] += b * Cover(p.G, size, k, camRight, camUp, camFwd);
        }

        private void WeighArc(in ArcGlow a, float fade, Vector3 camFwd)
        {
            float b = Bright(a.Color) * fade;
            if (b < 0.02f) return;
            for (int k = 0; k < _bodyCount; k++) _heat[k] += b * CoverArc(a, k, camFwd);
        }

        /// <summary>Tấm này phủ lên thân `k` bao nhiêu (0..1) nhìn từ máy quay: càng gần tâm tấm càng nhiều; tấm nằm sau lưng thì không phủ.</summary>
        private float Cover(in Glow g, float size, int k, Vector3 camRight, Vector3 camUp, Vector3 camFwd)
        {
            Vector3 d = _bodies[k] - (g.Follow != null ? g.Follow.position + g.Pos : g.Pos);
            if (Dot(d, camFwd) < -0.8f) return 0f;
            float half = size * 0.5f;
            if (g.Facing == GlowFacing.Velocity || g.Facing == GlowFacing.Axis)   // vệt dài
            {
                Vector3 dir = OnScreen(g.Facing == GlowFacing.Axis ? g.Axis : g.Vel, camFwd, out float len);
                float reach = g.Facing == GlowFacing.Axis ? len * 0.5f : half * g.Stretch, u = (Mathf.Abs(Dot(d, dir)) - BodyRadius) / Mathf.Max(0.01f, reach);
                float v = (Mathf.Abs(Dot(d, Cross(camFwd, dir))) - BodyRadius) / Mathf.Max(0.01f, half);
                return Fall(u) * Fall(v) * 0.7f;
            }
            float x = Dot(d, camRight), y = Dot(d, camUp);
            return Fall((Mathf.Sqrt(x * x + y * y) - BodyRadius) / Mathf.Max(0.01f, half)) * Fill(g.Shape);
        }

        private float CoverArc(in ArcGlow a, int k, Vector3 camFwd)
        {
            Vector3 d = _bodies[k] - (a.Follow != null ? a.Follow.position + a.Center : a.Center);
            float u = Dot(d, a.U), v = Dot(d, a.V), off = Mathf.Abs(Mathf.Sqrt(u * u + v * v) - a.Radius);
            Vector3 flat = d - a.U * u - a.V * v;
            if (Dot(flat, flat) > 0.6f) return 0f;   // cung nằm ở mặt phẳng khác (vd vòng sát đất)
            return Fall((off - BodyRadius) / Mathf.Max(0.05f, a.Width * 0.8f)) * 0.6f;
        }

        private const float BodyRadius = 0.22f;

        private static float Fall(float r) => r <= 0f ? 1f : r >= 1f ? 0f : (1f - r * r) * (1f - r * r);

        /// <summary>Hình nào đặc, hình nào rỗng: phần thật sự sáng ở giữa ô.</summary>
        private static float Fill(GlowShape s)
        {
            switch (s)
            {
                case GlowShape.Dot:
                case GlowShape.Flame:
                case GlowShape.Star:
                    return 0.9f;
                case GlowShape.Smoke:
                case GlowShape.Shard:
                    return 0.7f;
                case GlowShape.Ring:
                case GlowShape.Rune:
                case GlowShape.Shock:
                    return 0.45f;
                default:
                    return 0.55f;
            }
        }

        private void AddQuad(in Particle p, Vector3 camRight, Vector3 camUp, Vector3 camFwd)
        {
            Glow g = p.G;
            Color c = Now(p, out float size);
            if (size <= 0.0005f && g.Facing != GlowFacing.Axis) return;
            if (g.Facing != GlowFacing.Ground && g.Size < VeilSize)
                for (int k = 0; k < _bodyCount; k++)
                    if (_ease[k] < 1f) c.a *= Mathf.Lerp(1f, _ease[k], Mathf.Clamp01(Cover(g, size, k, camRight, camUp, camFwd) * 2.5f));
            if (Blob(g))
            {
                _blobs += size * size * Bright(c);
                c.a *= _blobGain;
            }
            if (c.a <= 0.002f) return;
            Vector3 center = g.Follow != null ? g.Follow.position + g.Pos : g.Pos;
            Vector3 ax, ay;   // nửa cạnh ngang / dọc của tấm
            switch (g.Facing)
            {
                case GlowFacing.Ground:   // nằm phẳng trên đất; Stretch > 1 = vệt dài theo hướng Angle (độ, 0 = +x, 90 = +z)
                    Rotate(Vector3.right, Vector3.forward, g.Angle, out ax, out ay);
                    ax *= size * 0.5f * g.Stretch;
                    ay *= size * 0.5f;
                    if (GroundHeight != null)
                    {
                        AddDraped(center, ax, ay, size * g.Stretch, g.Shape, c, g.Opacity);
                        return;
                    }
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
            CellUv(g.Shape, out float u0, out float u1, out float v0, out float v1);
            _uvs.Add(new Vector2(u0, v0));
            _uvs.Add(new Vector2(u0, v1));
            _uvs.Add(new Vector2(u1, v1));
            _uvs.Add(new Vector2(u1, v0));
            var op = new Vector2(Mathf.Clamp01(g.Opacity), g.Facing == GlowFacing.Ground ? 0f : Mathf.Clamp(size * 0.3f, 0.04f, 0.6f));   // y: mờ dần khi chạm mặt sân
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

        /// <summary>Quầng tròn / khói quay về camera (thứ chồng nhiều lớp là cháy trắng); màn tối cả màn hình thì không tính.</summary>
        private static bool Blob(in Glow g) => _soften > 0f && g.Facing == GlowFacing.Camera && (g.Shape == GlowShape.Dot || g.Shape == GlowShape.Smoke) && g.Size < VeilSize;

        private static float Bright(Color c) => Mathf.Max(c.r, Mathf.Max(c.g, c.b)) * Mathf.Clamp01(c.a);

        /// <summary>Hạt được to gấp mấy lần `soften` trước khi bị dịu. Vùng báo đòn dưới đất (đốm, vòng nằm phẳng), tia dài và màn tối không bao giờ bị dịu.</summary>
        private static float RoomOf(in Glow g)
        {
            bool flat = g.Facing == GlowFacing.Ground;
            if (g.Facing != GlowFacing.Camera && !flat || g.Size >= VeilSize) return 1e6f;
            switch (g.Shape)
            {
                case GlowShape.Dot:
                case GlowShape.Smoke:
                    return flat ? 1e6f : 1f;
                case GlowShape.Shock:
                case GlowShape.Star:
                case GlowShape.Splash:
                    return flat ? 1e6f : 2.4f;
                case GlowShape.Rune:
                    return 2.4f;
                default:
                    return 1e6f;
            }
        }

        private static void CellUv(GlowShape shape, out float u0, out float u1, out float v0, out float v1)
        {
            int c = (int)shape, col = c % Cols, row = c / Cols;
            u0 = col / (float)Cols + InsetU;
            u1 = (col + 1) / (float)Cols - InsetU;
            v0 = row / (float)Rows + InsetV;
            v1 = (row + 1) / (float)Rows - InsetV;
        }

        /// <summary>Dải cung: ArcSegments đoạn từ đuôi tới đầu vệt, mép ngoài = mép sắc của ô (v0), mép trong = v1.</summary>
        private void AddRibbon(in Ribbon r, Vector3 camFwd)
        {
            ArcGlow a = r.A;
            FxTextureMath.RibbonSpan(r.Age, a.Sweep, a.Life, out float tail, out float head);
            if (head - tail < 0.01f) return;
            float t = Mathf.Clamp01(r.Age / a.Life);
            Color c = Color.Lerp(a.Color, a.EndColor.a <= 0f && a.EndColor.r <= 0f && a.EndColor.g <= 0f && a.EndColor.b <= 0f ? a.Color : a.EndColor, t);
            c.a *= 1f - Smooth(Mathf.Clamp01((t - 0.55f) / 0.45f));
            for (int k = 0; k < _bodyCount; k++)
                if (_ease[k] < 1f) c.a *= Mathf.Lerp(1f, _ease[k], Mathf.Clamp01(CoverArc(a, k, camFwd) * 2.5f));
            if (c.a <= 0.002f) return;
            Vector3 center = a.Follow != null ? a.Follow.position + a.Center : a.Center;
            float radius = a.Radius + a.Grow * t;
            CellUv(a.Shape, out float u0, out float u1, out float v0, out float v1);
            var op = new Vector2(Mathf.Clamp01(a.Opacity), 0f);
            int b = _verts.Count;
            for (int i = 0; i <= ArcSegments; i++)
            {
                float s = i / (float)ArcSegments;
                float k = Mathf.Lerp(tail, head, s);
                float ang = Mathf.Lerp(a.From, a.To, k) * Mathf.Deg2Rad;
                Vector3 dir = a.U * Mathf.Cos(ang) + a.V * Mathf.Sin(ang);
                float w = a.Width * FxTextureMath.RibbonWidth(s) * (1f - 0.35f * t);
                _verts.Add(center + dir * (radius + w * 0.8f));   // mép ngoài phồng, mép trong gần như cung tròn → hình lưỡi liềm
                _verts.Add(center + dir * (radius - w * 0.2f));
                float u = Mathf.Lerp(u0, u1, s);
                _uvs.Add(new Vector2(u, v0));
                _uvs.Add(new Vector2(u, v1));
                _cols.Add(c);
                _cols.Add(c);
                _opacity.Add(op);
                _opacity.Add(op);
                if (i == 0) continue;
                int q = b + (i - 1) * 2;
                _tris.Add(q);
                _tris.Add(q + 1);
                _tris.Add(q + 3);
                _tris.Add(q);
                _tris.Add(q + 3);
                _tris.Add(q + 2);
            }
        }

        private static float Smooth(float t) => t * t * (3f - 2f * t);

        private static bool Finite(Vector3 v) => !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) || float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z));

        /// <summary>
        /// Bản chạy thử 12/12: console đỏ "Mesh GlowFx: abnormal mesh bounds (nan)" — 1 hạt có vị trí NaN (bám theo xương / vật đã lỗi)
        /// làm hỏng khung bao cả mesh. Tấm vừa thêm có đỉnh NaN / vô cực thì bỏ tấm đó (cảnh báo 1 lần, nêu tên cụm hiệu ứng).
        /// </summary>
        private void Guard(int from)
        {
            for (int i = from; i < _verts.Count; i++)
            {
                if (Finite(_verts[i])) continue;
                _verts.RemoveRange(from, _verts.Count - from);
                _uvs.RemoveRange(from, _uvs.Count - from);
                _cols.RemoveRange(from, _cols.Count - from);
                _opacity.RemoveRange(from, _opacity.Count - from);
                int t = _tris.Count;
                while (t > 0 && _tris[t - 1] >= from) t--;
                _tris.RemoveRange(t, _tris.Count - t);
                if (!_nanWarned)
                {
                    _nanWarned = true;
                    Debug.LogWarning("[PawAI] GlowFx (" + (transform.parent != null ? transform.parent.name : name) + "): bỏ 1 hạt có vị trí NaN.");
                }
                return;
            }
        }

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
            Shader sh = Shader.Find("PawAI/GlowAdd");
            if (sh == null || !sh.isSupported)
            {
                if (!_warned) Debug.LogWarning("[PawAI] Không có shader PawAI/GlowAdd (Resources/Shaders/GlowAdd.shader) — hiệu ứng phát sáng tắt.");
                _warned = true;
                return null;
            }
            _material = new Material(sh) { name = "GlowFx" };
            _material.SetTexture("_MainTex", BuildAtlas());
            return _material;
        }

        /// <summary>
        /// Tấm 1024×256 = 8 × 2 ô 128 px (<see cref="FxTextureMath"/>). Alpha = độ đậm; R = vùng nóng (shader đẩy màu về trắng).
        /// 4 ô đầu giữ đúng hình cũ (R = 0, không đổi màu hiệu ứng cũ).
        /// </summary>
        private static Texture2D BuildAtlas()
        {
            const int s = CellPixels, w = CellPixels * Cols, h = CellPixels * Rows;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                name = "GlowAtlas",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var px = new Color32[w * h];
            for (int cell = 0; cell < FxTextureMath.Count; cell++)
            {
                int ox = (cell % Cols) * s, oy = (cell / Cols) * s;
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        float u = (x + 0.5f) / s * 2f - 1f, v = (y + 0.5f) / s * 2f - 1f;
                        float a = Mathf.Clamp01(FxTextureMath.Mask(cell, u, v, out float hot));
                        px[(oy + y) * w + ox + x] = new Color32((byte)Mathf.RoundToInt(Mathf.Clamp01(hot) * 255f), 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                    }
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);   // có mipmap (hạt nhỏ xa camera không lấp lánh), xong thì bỏ bản trên RAM
            return tex;
        }
    }
}
