using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;
using NVec3 = System.Numerics.Vector3;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Bướm bay quanh vườn (ban ngày, không mưa): 4 loài cánh vẽ đẹp (bướm vua cam viền đen chấm trắng, bướm xanh lam, bướm trắng cải,
    /// bướm vàng chanh), vỗ cánh nhanh khi bay, nhấp nhô chập chờn, đậu lên khóm hoa phơi cánh khép mở chậm, bé chạy tới thì giật mình bay vụt.
    /// Tối / mưa bay đi mất, nắng lên bay về. Đường bay = <see cref="ButterflyFlight"/> (C# thuần, có test); đây chỉ dựng hình — cả đàn 1 lô vẽ.
    /// </summary>
    public sealed class GardenButterflies : MonoBehaviour
    {
        private const float WingLen = 0.075f;    // dọc thân (m)
        private const float WingSpan = 0.07f;    // 1 bên cánh (m) → sải cánh ~14 cm (to hơn bướm thật 1 chút cho dễ thấy từ camera vườn)

        private sealed class Fly
        {
            public ButterflyFlight Flight;
            public int Kind;
            public float Size;
        }

        private readonly List<Fly> _flies = new List<Fly>();
        private readonly List<NVec3> _flowers = new List<NVec3>();
        private QuadBatch _mesh;
        private Func<Vector3?> _pet;
        private int _max;

        /// <summary>Số bướm đang ở trong vườn (đang bay hoặc đậu).</summary>
        public int Active
        {
            get
            {
                int n = 0;
                foreach (Fly f in _flies) if (f.Flight.State != ButterflyFlight.Mode.Gone) n++;
                return n;
            }
        }

        public static GardenButterflies Create(Transform parent, GardenScenery scenery, Func<Vector3?> pet, int max)
        {
            var go = new GameObject("Butterflies");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<GardenButterflies>();
            b.Init(scenery, pet, max);
            return b;
        }

        private void Init(GardenScenery scenery, Func<Vector3?> pet, int max)
        {
            _pet = pet;
            _max = Mathf.Max(0, max);
            GardenLayout layout = scenery.Terrain != null ? scenery.Terrain.Layout : GardenLayout.CreateDefault();
            if (scenery.Plan != null)
                foreach (SceneryItem it in scenery.Plan.Items)
                {
                    bool flower = it.Kind == PropKind.Flower || it.Slot == "Bush_Flower" || (it.Kind == PropKind.Clump && (it.Clump == ClumpKind.Lavender || it.Clump == ClumpKind.Meadow));
                    if (!flower || !layout.Contains(new NVec2(it.Pos.X, it.Pos.Z), -1f)) continue;
                    SlotInfo info = SceneryCatalog.Get(it.Slot);
                    float h = info != null ? info.Max.Y * SceneryCatalog.ModelScale(it) : 0.3f;
                    _flowers.Add(it.Pos + new NVec3(0f, Mathf.Max(0.12f, h * 0.92f), 0f));
                }
            var min = new NVec2(layout.Min.X - 1f, layout.Min.Y - 1f);
            var maxB = new NVec2(layout.Max.X + 1f, layout.Max.Y + 1f);
            for (int i = 0; i < _max; i++)
                _flies.Add(new Fly
                {
                    Flight = new ButterflyFlight(1000 + i * 37, min, maxB),
                    Kind = i % AtmosphereTextures.ButterflyKinds,
                    Size = 0.85f + 0.3f * Mathf.Repeat(i * 0.618f, 1f),
                });
            Material mat = AtmosphereTex.Card("Garden_Butterflies", AtmosphereTex.Butterflies, 0.35f);
            if (mat != null) _mesh = QuadBatch.Create(transform, "ButterflyMesh", mat, _max * 4);
        }

        /// <param name="wanted">Số bướm nên có lúc này (0 = tối / mưa: bay đi hết).</param>
        public void Step(float dt, int wanted)
        {
            if (_mesh == null) return;
            Vector3? pet = _pet != null ? _pet() : null;
            NVec3? petN = pet.HasValue ? new NVec3(pet.Value.x, pet.Value.y, pet.Value.z) : (NVec3?)null;
            _mesh.Begin();
            for (int i = 0; i < _flies.Count; i++)
            {
                Fly f = _flies[i];
                f.Flight.Step(dt, _flowers, petN, i < wanted);
                if (f.Flight.State != ButterflyFlight.Mode.Gone) Draw(_mesh, f.Flight, f.Kind, f.Size);
            }
            _mesh.End();
            _mesh.Visible = _mesh.Count > 0;
        }

        /// <summary>Số tấm của 1 con.</summary>
        public const int Quads = 3;

        /// <summary>Vẽ 1 con vào lô (dùng chung với màn đi dạo).</summary>
        public static void Draw(QuadBatch mesh, ButterflyFlight b, int kind, float size)
        {
            var pos = new Vector3(b.Pos.X, b.Pos.Y, b.Pos.Z);
            float pitch = b.State == ButterflyFlight.Mode.Perched ? 0f : Mathf.Clamp(-b.Vel.Y * 25f, -25f, 25f);
            Quaternion rot = Quaternion.Euler(pitch, b.Heading * Mathf.Rad2Deg, 0f);
            float ang = Mathf.Lerp(6f, 82f, b.Wing) * Mathf.Deg2Rad;   // cánh: xòe phẳng → khép dựng
            float span = WingSpan * size, len = WingLen * size;
            System.Numerics.Vector4 cell = AtmosphereTextures.ButterflyCell(kind);
            var uv = new Rect(cell.X, cell.Y, cell.Z - cell.X, cell.W - cell.Y);
            Color white = new Color(1f, 1f, 1f, 0f);   // A = 0: không lay theo gió
            // cánh phải (+X) và trái (-X, lật hình): gốc dính thân, mép trước hướng đầu (+Z)
            for (int side = -1; side <= 1; side += 2)
            {
                var tip = new Vector3(side * Mathf.Cos(ang) * span, Mathf.Sin(ang) * span, 0f);
                Vector3 r0 = pos + rot * new Vector3(0f, 0f, -len * 0.5f);
                Vector3 r1 = pos + rot * new Vector3(0f, 0f, len * 0.5f);
                Vector3 t0 = pos + rot * (tip + new Vector3(0f, 0f, -len * 0.5f));
                Vector3 t1 = pos + rot * (tip + new Vector3(0f, 0f, len * 0.5f));
                Vector3 n = rot * new Vector3(-side * Mathf.Sin(ang), Mathf.Cos(ang), 0f);
                // ô ảnh: u 0 = gốc cánh → 1 = chóp, v 0 = đuôi → 1 = đầu
                mesh.Add(r0, t0, t1, r1, uv, white, n);
            }
            // thân: 1 dải mảnh màu thân (lấy ô ảnh chỗ gốc cánh đặc, nhuộm màu thân)
            System.Numerics.Vector3 bc = AtmosphereTextures.ButterflyBody(kind);
            var body = new Color(bc.X * 2.2f, bc.Y * 2.2f, bc.Z * 2.2f, 0f);
            float bw = 0.006f * size;
            var bodyUv = new Rect(cell.X + (cell.Z - cell.X) * 0.12f, cell.Y + (cell.W - cell.Y) * 0.48f, (cell.Z - cell.X) * 0.04f, (cell.W - cell.Y) * 0.04f);
            Vector3 up = rot * Vector3.up;
            mesh.Add(pos + rot * new Vector3(-bw, 0.004f, -len * 0.45f), pos + rot * new Vector3(bw, 0.004f, -len * 0.45f),
                      pos + rot * new Vector3(bw, 0.004f, len * 0.5f), pos + rot * new Vector3(-bw, 0.004f, len * 0.5f), bodyUv, body, up);
        }
    }

    /// <summary>
    /// 1 con bướm riêng lẻ cùng kiểu với đàn bướm vườn (<see cref="GardenButterflies"/>: cánh vẽ 4 loài trong ảnh cánh bướm, thân mảnh nhuộm
    /// màu loài). Dùng cho bướm bé đuổi (tập tính mèo, vòm hoa) thay mẫu bướm khối vuông cũ (Dat 13/12: "các model bướm mới đẹp rồi, ẩn model
    /// bướm cũ đi"). Gốc = thân bướm, đầu hướng +Z; WingL / WingR là 2 nút để vỗ cánh (xoay quanh trục Z, cánh nằm phẳng khi góc 0).
    /// Không có shader cảnh vật (test / máy lạ) thì trả null để bên gọi dùng tạm hình khối.
    /// </summary>
    public static class ButterflyModel
    {
        private const float WingLen = 0.075f, WingSpan = 0.07f;
        private static Material _mat;
        private static readonly Dictionary<int, Mesh> _wing = new Dictionary<int, Mesh>();
        private static readonly Dictionary<int, Mesh> _body = new Dictionary<int, Mesh>();

        public static Transform Build(Transform parent, string name, int kind, float size, out Transform wingL, out Transform wingR)
        {
            wingL = wingR = null;
            if (_mat == null) _mat = AtmosphereTex.Card("Garden_Butterfly", AtmosphereTex.Butterflies, 0.35f);
            if (_mat == null) return null;
            kind = ((kind % AtmosphereTextures.ButterflyKinds) + AtmosphereTextures.ButterflyKinds) % AtmosphereTextures.ButterflyKinds;
            Transform root = Prim.Group(parent, name);
            root.localScale = Vector3.one * size;
            Part(root, "Body", BodyMesh(kind));
            wingR = Prim.Group(root, "WingR");
            Part(wingR, "Wing", WingMesh(kind, 1));
            wingL = Prim.Group(root, "WingL");
            Part(wingL, "Wing", WingMesh(kind, -1));
            return root;
        }

        private static void Part(Transform parent, string name, Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static Rect Cell(int kind)
        {
            System.Numerics.Vector4 c = AtmosphereTextures.ButterflyCell(kind);
            return new Rect(c.X, c.Y, c.Z - c.X, c.W - c.Y);
        }

        /// <summary>1 bên cánh nằm phẳng: gốc ở thân (x = 0), chóp ở x = side × sải; u 0 = gốc → 1 = chóp, v 0 = đuôi → 1 = đầu (như đàn bướm).</summary>
        private static Mesh WingMesh(int kind, int side)
        {
            int key = kind * 2 + (side > 0 ? 1 : 0);
            if (_wing.TryGetValue(key, out Mesh m) && m != null) return m;
            Rect uv = Cell(kind);
            m = Quad("ButterflyWing" + key,
                     new Vector3(0f, 0f, -WingLen * 0.5f), new Vector3(side * WingSpan, 0f, -WingLen * 0.5f),
                     new Vector3(side * WingSpan, 0f, WingLen * 0.5f), new Vector3(0f, 0f, WingLen * 0.5f), uv, new Color(1f, 1f, 1f, 0f));
            _wing[key] = m;
            return m;
        }

        /// <summary>Thân: 1 dải mảnh lấy chỗ gốc cánh đặc trong ảnh, nhuộm màu thân của loài.</summary>
        private static Mesh BodyMesh(int kind)
        {
            if (_body.TryGetValue(kind, out Mesh m) && m != null) return m;
            Rect c = Cell(kind);
            var uv = new Rect(c.x + c.width * 0.12f, c.y + c.height * 0.48f, c.width * 0.04f, c.height * 0.04f);
            System.Numerics.Vector3 bc = AtmosphereTextures.ButterflyBody(kind);
            const float bw = 0.007f;
            m = Quad("ButterflyBody" + kind, new Vector3(-bw, 0.004f, -WingLen * 0.45f), new Vector3(bw, 0.004f, -WingLen * 0.45f),
                     new Vector3(bw, 0.004f, WingLen * 0.5f), new Vector3(-bw, 0.004f, WingLen * 0.5f), uv, new Color(bc.X * 2.2f, bc.Y * 2.2f, bc.Z * 2.2f, 0f));
            _body[kind] = m;
            return m;
        }

        private static Mesh Quad(string name, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rect uv, Color color)
        {
            var m = new Mesh { name = name };
            m.SetVertices(new List<Vector3> { a, b, c, d });
            m.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            m.SetColors(new List<Color> { color, color, color, color });
            m.SetUVs(0, new List<Vector2>
            {
                new Vector2(uv.xMin, uv.yMin), new Vector2(uv.xMax, uv.yMin), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.xMin, uv.yMax),
            });
            m.SetTriangles(new List<int> { 0, 2, 1, 0, 3, 2 }, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
