using System.Collections.Generic;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;
using NVec3 = System.Numerics.Vector3;
using Random = UnityEngine.Random;

namespace PawAI.Walk.View
{
    /// <summary>
    /// Cánh hoa, lá rơi trên đường đi dạo (23/12): rụng từ đúng cây gần chỗ đang nhìn nên qua rặng anh đào là mưa cánh hồng, hàng phong là lá đỏ, rừng bạch dương
    /// là lá vàng; rơi xuống suối, ao thì trôi theo dòng. Chốn nhỏ thả thêm được (<see cref="Burst"/>) và có thể hút về đầu ngón tay (<see cref="Pull"/>).
    /// Vật lý = <see cref="LeafPhysics"/> (C# thuần, dùng chung với vườn), cả đám 1 lô vẽ. Toạ độ trong cảnh đi dạo.
    /// </summary>
    public sealed class WalkLeaves : MonoBehaviour
    {
        private struct Crown
        {
            public Vector3 At;
            public float R, Rate;
            public TreeKind Kind;
        }

        private const float Reach = 17f, Cell = 16f;

        private readonly Dictionary<long, List<Crown>> _trees = new Dictionary<long, List<Crown>>();
        private readonly List<Crown> _near = new List<Crown>();
        private DriftLeaf[] _leaves;
        private Color[] _color;
        private float[] _size;
        private QuadBatch _mesh;
        private Transform _stage;
        private WalkMap _map;
        private float _spawn, _refresh;
        private int _seed, _cursor;

        /// <summary>Chỗ đang hút cánh hoa (toạ độ trong cảnh) + độ mạnh 0..1: ngón tay kéo qua giàn hoa.</summary>
        public Vector3 Pull { get; set; }
        public float PullPower { get; set; }

        /// <summary>Cánh hoa xuân bay ngang đường (cánh / giây). 0 = không.</summary>
        public float Petals { get; set; }
        private float _petal;

        public static WalkLeaves Create(Transform stage, WalkScene scene, int max)
        {
            var go = new GameObject("WalkLeaves");
            go.transform.SetParent(stage, false);
            var l = go.AddComponent<WalkLeaves>();
            l._stage = stage;
            l._map = scene.Map;
            foreach (SceneryItem it in scene.Items)
            {
                if (it.Kind != PropKind.Tree) continue;
                Crown c = CrownOf(it);
                long key = Key(c.At.x, c.At.z);
                if (!l._trees.TryGetValue(key, out List<Crown> list)) l._trees[key] = list = new List<Crown>();
                list.Add(c);
            }
            l._leaves = new DriftLeaf[Mathf.Max(1, max)];
            l._color = new Color[l._leaves.Length];
            l._size = new float[l._leaves.Length];
            for (int i = 0; i < l._leaves.Length; i++) l._leaves[i].State = DriftLeaf.Mode.Dead;
            Material mat = AtmosphereTex.Card("Walk_Leaves", AtmosphereTex.Leaf, 0.4f);
            if (mat != null) l._mesh = QuadBatch.Create(go.transform, "WalkLeafMesh", mat, l._leaves.Length);
            return l;
        }

        private static long Key(float x, float z) => ((long)Mathf.FloorToInt(x / Cell) << 32) ^ (uint)Mathf.FloorToInt(z / Cell);

        /// <summary>Tán của từng loại cây: cao, rộng, rụng nhiều hay ít.</summary>
        private static Crown CrownOf(SceneryItem it)
        {
            float h, r, rate;
            switch (it.Tree)
            {
                case TreeKind.Cherry: h = 2.5f; r = 1.5f; rate = 1f; break;
                case TreeKind.Maple: h = 2.5f; r = 1.5f; rate = 0.55f; break;
                case TreeKind.Birch: h = 3.4f; r = 0.9f; rate = 0.32f; break;
                case TreeKind.Willow: h = 2.6f; r = 1.6f; rate = 0.16f; break;
                case TreeKind.GreatOak: h = 3.4f; r = 3.6f; rate = 0.4f; break;
                case TreeKind.Oak: h = 2.6f; r = 1.4f; rate = 0.12f; break;
                case TreeKind.Pine: h = 1.7f; r = 1f; rate = 0f; break;
                default: h = 6.6f; r = 1.7f; rate = 0f; break;
            }
            return new Crown { At = new Vector3(it.Pos.X, it.Pos.Y + h * it.Scale, it.Pos.Z), R = r * it.Scale, Rate = rate, Kind = it.Tree };
        }

        /// <summary>Mùa xuân: phong đang ra lá non nên lá rụng cũng xanh (G112).</summary>
        public static bool Young { get; set; }

        public static Color ColorOf(TreeKind k)
        {
            float v = Random.value;
            switch (k)
            {
                case TreeKind.Cherry: return Color.Lerp(new Color(1f, 0.76f, 0.85f), new Color(1f, 0.92f, 0.95f), v);
                case TreeKind.Maple when Young: return Color.Lerp(new Color(0.62f, 0.8f, 0.34f), new Color(0.8f, 0.9f, 0.5f), v);
                case TreeKind.Maple: return Color.Lerp(new Color(0.86f, 0.3f, 0.12f), new Color(0.98f, 0.66f, 0.2f), v);
                case TreeKind.Birch: return Color.Lerp(new Color(0.97f, 0.84f, 0.3f), new Color(0.72f, 0.8f, 0.32f), v * v);
                case TreeKind.Willow: return Color.Lerp(new Color(0.6f, 0.78f, 0.38f), new Color(0.84f, 0.85f, 0.45f), v);
                default: return v < 0.3f ? new Color(0.9f, 0.66f, 0.25f) : Color.Lerp(new Color(0.4f, 0.62f, 0.24f), new Color(0.6f, 0.74f, 0.32f), v);
            }
        }

        private int Slot()
        {
            for (int n = 0; n < _leaves.Length; n++)
            {
                _cursor = (_cursor + 1) % _leaves.Length;
                if (_leaves[_cursor].State == DriftLeaf.Mode.Dead) return _cursor;
            }
            return -1;
        }

        private void Add(Vector3 at, Vector3 vel, Color color, float size, float life)
        {
            int i = Slot();
            if (i < 0) return;
            _leaves[i] = new DriftLeaf
            {
                Pos = new NVec3(at.x, at.y, at.z), Vel = new NVec3(vel.x, vel.y, vel.z), Tumble = Random.Range(0f, 360f),
                TumbleSpeed = Random.Range(110f, 300f) * (Random.value < 0.5f ? -1f : 1f), Yaw = Random.Range(0f, 360f), Life = life, State = DriftLeaf.Mode.Falling, Seed = ++_seed,
            };
            _color[i] = color;
            _size[i] = size;
        }

        /// <summary>Rung 1 chùm rụng `count` cánh quanh `at` (toạ độ trong cảnh); `up` = văng lên trước khi rơi (m/giây).</summary>
        public void Burst(Vector3 at, float radius, int count, Color a, Color b, float up = 0.4f, float size = 0.05f)
        {
            for (int k = 0; k < count; k++)
            {
                Vector3 d = Random.insideUnitSphere;
                Add(at + d * radius, new Vector3(d.x, 0f, d.z) * up + Vector3.up * (up * Random.Range(0.3f, 1f)), Color.Lerp(a, b, Random.value), size * Random.Range(0.75f, 1.25f), Random.Range(9f, 14f));
            }
        }

        /// <summary>Tán cây đầu tiên tia nhìn đi qua trong `far` mét (toạ độ trong cảnh); `at` = chỗ chạm vào tán.</summary>
        public bool Hit(Vector3 from, Vector3 dir, float far, out Vector3 at, out TreeKind kind)
        {
            at = default;
            kind = default;
            float best = far;
            int reach = Mathf.CeilToInt(Mathf.Max(0f, far) / Cell);
            for (int x = -reach; x <= reach; x++)
                for (int z = -reach; z <= reach; z++)
                {
                    if (!_trees.TryGetValue(Key(from.x + x * Cell, from.z + z * Cell), out List<Crown> list)) continue;
                    foreach (Crown c in list)
                    {
                        Vector3 o = c.At - from;
                        float along = Vector3.Dot(o, dir), off = (o - dir * along).magnitude;
                        if (off > c.R) continue;
                        float t = Mathf.Max(0.8f, along - Mathf.Sqrt(c.R * c.R - off * off) * 0.8f);
                        if (along <= 0f || t >= best) continue;
                        best = t;
                        at = from + dir * t;
                        kind = c.Kind;
                    }
                }
            return best < far;
        }

        /// <param name="focus">Chỗ đang nhìn (trong cảnh): cây quanh đây mới rụng lá.</param>
        public void Step(float dt, Vector3 focus, Vector3 windDir, float wind, float gust)
        {
            if (_mesh == null || dt <= 0f) return;
            if ((_refresh -= dt) <= 0f)
            {
                _refresh = 0.7f;
                _near.Clear();
                for (float x = -Cell; x <= Cell; x += Cell)
                    for (float z = -Cell; z <= Cell; z += Cell)
                        if (_trees.TryGetValue(Key(focus.x + x, focus.z + z), out List<Crown> list))
                            foreach (Crown c in list)
                                if (c.Rate > 0f && (c.At.x - focus.x) * (c.At.x - focus.x) + (c.At.z - focus.z) * (c.At.z - focus.z) < Reach * Reach) _near.Add(c);
            }
            if (Petals > 0f)   // mùa xuân: cánh hoa từ đâu bay tới, qua đồng nào cũng có (G112)
            {
                _petal += dt * Petals;
                for (int n = 0; _petal >= 1f && n < 6; n++)
                {
                    _petal -= 1f;
                    Vector2 r = Random.insideUnitCircle * 5.5f;
                    var at = new Vector3(focus.x + r.x - windDir.x * 2f, 0f, focus.z + r.y - windDir.z * 2f);
                    at.y = _map.Height(at.x, at.z) + Random.Range(1f, 3.4f);
                    Add(at, windDir * 0.8f, ColorOf(TreeKind.Cherry), 0.045f, Random.Range(8f, 12f));
                }
            }
            float t = Time.time, blow = 1f + gust * Mathf.Max(0f, Mathf.Sin(t * 0.9f)) * 1.5f;
            if (_near.Count > 0)
            {
                _spawn += dt * Mathf.Min(15f, 2f + 0.8f * _near.Count) * blow;
                for (int n = 0; _spawn >= 1f && n < 6; n++)
                {
                    _spawn -= 1f;
                    Crown c = _near[Random.Range(0, _near.Count)];
                    if (Random.value > c.Rate) continue;
                    Vector2 r = Random.insideUnitCircle * c.R;
                    Add(c.At + new Vector3(r.x, Random.Range(-0.5f, 0.1f) * c.R, r.y), Vector3.zero, ColorOf(c.Kind), c.Kind == TreeKind.Cherry ? 0.05f : c.Kind == TreeKind.Maple ? 0.095f : 0.07f, Random.Range(11f, 17f));
                }
            }
            var w = new NVec3(windDir.x, 0f, windDir.z) * (0.2f + wind * 1.3f) * blow;
            var pull = new NVec3(Pull.x, Pull.y, Pull.z);
            _mesh.Begin();
            for (int i = 0; i < _leaves.Length; i++)
            {
                ref DriftLeaf l = ref _leaves[i];
                if (l.State == DriftLeaf.Mode.Dead) continue;
                float ground = _map.Height(l.Pos.X, l.Pos.Z);
                float? water = _map.Water(l.Pos.X, l.Pos.Z, out float surface) ? surface : (float?)null;
                NVec3 flow = NVec3.Zero;
                if (water.HasValue && l.State == DriftLeaf.Mode.Floating && _map.StreamDistance(l.Pos.X, l.Pos.Z, 4f, out float along) < 4f)
                {
                    TerrainMath.PolylinePoint(_map.Stream, along, out NVec2 dir);
                    flow = new NVec3(dir.X, 0f, dir.Y) * 0.5f;
                }
                if (PullPower > 0.01f)   // cánh hoa cuộn về ngón tay, bay vòng quanh rồi mới rơi tiếp
                {
                    NVec3 v = pull - l.Pos;
                    float d = v.Length();
                    if (d < 2.6f && d > 0.02f)
                    {
                        if (l.State == DriftLeaf.Mode.Resting)
                        {
                            l.State = DriftLeaf.Mode.Falling;   // cánh nằm đất cũng bay lên
                            l.Life = Mathf.Max(l.Life, l.Age + 6f);
                        }
                        float k = PullPower * (1f - d / 2.6f);
                        NVec3 n = v / d, spin = NVec3.Cross(NVec3.UnitY, n);
                        l.Vel += (n * (3.4f * Mathf.Clamp01(d / 0.45f)) + spin * 2.6f + NVec3.UnitY * 1.3f) * (k * dt * 2.4f);
                    }
                }
                LeafPhysics.Step(ref l, dt, w, ground, water, flow, t);
                if (l.State != DriftLeaf.Mode.Dead) Draw(ref l, _color[i], _size[i]);
            }
            _mesh.End();
            _mesh.Visible = _mesh.Count > 0;
        }

        private void Draw(ref DriftLeaf l, Color color, float size)
        {
            float fade = LeafPhysics.Fade(l);
            if (fade <= 0.02f) return;
            float s = size * (0.4f + 0.6f * fade);
            Quaternion rot = Quaternion.Euler(0f, l.Yaw, 0f) * Quaternion.Euler(l.Tumble * 0.35f, 0f, l.Tumble);
            Vector3 c = _stage.TransformPoint(new Vector3(l.Pos.X, l.Pos.Y, l.Pos.Z));
            Vector3 ax = rot * new Vector3(s * 0.5f, 0f, 0f), az = rot * new Vector3(0f, 0f, s);
            _mesh.Add(c - ax - az * 0.5f, c + ax - az * 0.5f, c + ax + az * 0.5f, c - ax + az * 0.5f, new Rect(0f, 0f, 1f, 1f), new Color(color.r, color.g, color.b, 0f), rot * Vector3.up);
        }
    }
}
