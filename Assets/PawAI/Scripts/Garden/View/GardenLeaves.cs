using System.Collections.Generic;
using PawAI.Garden.Scenery;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;
using NVec3 = System.Numerics.Vector3;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Lá rơi theo gió (thấy rõ gió thổi): lá xanh / vàng từ tán cây gần bé, cánh anh đào hồng; rơi chậm, lắc lư, lộn vòng, bị gió thổi dạt,
    /// chạm cỏ nằm lại rồi mờ đi, rơi xuống hồ / suối thì nổi trôi theo gió + dòng chảy, dập dềnh theo sóng. Gió giật thì lá rơi nhiều hơn.
    /// Vật lý = <see cref="LeafPhysics"/> (C# thuần, có test); cả vườn 1 lô vẽ.
    /// </summary>
    public sealed class GardenLeaves : MonoBehaviour
    {
        private const float Size = 0.075f;

        private DriftLeaf[] _leaves;
        private Color[] _color;
        private GardenScenery _scenery;
        private QuadBatch _mesh;
        private float _spawn;
        private int _seed;

        public static GardenLeaves Create(Transform parent, GardenScenery scenery, int max)
        {
            var go = new GameObject("Leaves");
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<GardenLeaves>();
            l.Init(scenery, max);
            return l;
        }

        private void Init(GardenScenery scenery, int max)
        {
            _scenery = scenery;
            _leaves = new DriftLeaf[Mathf.Max(1, max)];
            _color = new Color[_leaves.Length];
            for (int i = 0; i < _leaves.Length; i++) _leaves[i].State = DriftLeaf.Mode.Dead;
            Material mat = AtmosphereTex.Card("Garden_Leaves", AtmosphereTex.Leaf, 0.4f);
            if (mat != null) _mesh = QuadBatch.Create(transform, "LeafMesh", mat, _leaves.Length);
        }

        /// <param name="perSecond">Số lá rơi mỗi giây (cả vùng quanh camera).</param>
        public void Step(float dt, float perSecond, float wind, float gust)
        {
            if (_mesh == null || dt <= 0f) return;
            GardenTerrain terrain = _scenery.Terrain;
            Vector3 wd = _scenery.WindDirection;
            // gió thổi lá (m/giây): gió giật thổi mạnh hơn theo từng đợt
            float gustNow = 1f + gust * Mathf.Max(0f, Mathf.Sin(Time.time * 0.9f)) * 1.5f;
            var w = new NVec3(wd.x, 0f, wd.z) * (0.25f + wind * 1.6f) * gustNow;
            _spawn += dt * perSecond * gustNow;
            while (_spawn >= 1f)
            {
                _spawn -= 1f;
                Spawn();
            }
            // lá / cánh hoa trôi trên suối (16/12 tối, Dat: "suối chưa có hiệu ứng dòng nước"): luôn có vài chiếc trôi xuôi dòng cho thấy nước chảy
            _streamSpawn += dt;
            if (perSecond > 0f && terrain != null && _streamCount < StreamLeaves && _streamSpawn >= 2.4f)
            {
                _streamSpawn = Random.Range(0f, 0.8f);
                SpawnOnStream(terrain);
            }
            int onStream = 0;
            float t = Time.time;
            _mesh.Begin();
            Camera cam = Camera.main;
            for (int i = 0; i < _leaves.Length; i++)
            {
                ref DriftLeaf l = ref _leaves[i];
                if (l.State == DriftLeaf.Mode.Dead) continue;
                var p = new NVec2(l.Pos.X, l.Pos.Z);
                float ground = terrain != null ? terrain.HeightAt(p) : 0f;
                float? water = null;
                NVec3 flow = NVec3.Zero;
                if (terrain != null && terrain.WaterSurface(p, out float surface))
                {
                    water = surface;
                    if (terrain.InStream(p, out _))
                    {
                        flow = StreamFlow(terrain, p) * 0.45f;
                        if (l.State == DriftLeaf.Mode.Floating) onStream++;
                    }
                }
                LeafPhysics.Step(ref l, dt, w, ground, water, flow, t);
                if (l.State == DriftLeaf.Mode.Dead) continue;
                Draw(ref l, _color[i], cam);
            }
            _mesh.End();
            _mesh.Visible = _mesh.Count > 0;
            _streamCount = onStream;
        }

        private const int StreamLeaves = 3;
        private float _streamSpawn;
        private int _streamCount;

        /// <summary>Thả 1 chiếc lá nổi giữa dòng suối, đoạn dưới chân thác tới cửa suối (đoạn bé hay ra chơi, camera thấy rõ).</summary>
        private void SpawnOnStream(GardenTerrain t)
        {
            int slot = -1;
            for (int i = 0; i < _leaves.Length; i++)
                if (_leaves[i].State == DriftLeaf.Mode.Dead) { slot = i; break; }
            if (slot < 0 || t.Stream == null || t.Stream.Count < 2) return;
            float len = TerrainMath.PolylineLength(t.Stream);
            float a0 = t.PoolAlong + 0.4f, a1 = len - 1.2f;
            if (a1 <= a0) return;
            float a = Random.Range(a0, a0 + (a1 - a0) * 0.45f);   // nửa trên đoạn dưới: trôi được một quãng dài trước khi ra hồ
            NVec2 p = TerrainMath.PolylinePoint(t.Stream, a, out NVec2 dir);
            p += new NVec2(-dir.Y, dir.X) * Random.Range(-0.06f, 0.06f);
            if (!t.InStream(p, out float surface) || t.Pond.Contains(p)) return;
            _seed++;
            _leaves[slot] = new DriftLeaf
            {
                Pos = new NVec3(p.X, surface + 0.01f, p.Y),
                Vel = new NVec3(dir.X, 0f, dir.Y) * 0.4f,
                Tumble = 0f,
                TumbleSpeed = 0f,
                Yaw = Random.Range(0f, 360f),
                Life = Random.Range(16f, 22f),
                State = DriftLeaf.Mode.Floating,
                Seed = _seed,
            };
            _color[slot] = LeafColor(Random.value < 0.35f ? TreeKind.Cherry : TreeKind.Oak);
        }

        /// <summary>Hướng nước chảy ở chỗ p (theo đoạn suối gần nhất; suối chảy theo thứ tự điểm).</summary>
        private static NVec3 StreamFlow(GardenTerrain terrain, NVec2 p)
        {
            List<NVec2> s = terrain.Stream;
            if (s == null || s.Count < 2) return NVec3.Zero;
            float best = float.MaxValue;
            NVec2 dir = NVec2.Zero;
            for (int i = 0; i + 1 < s.Count; i++)
            {
                NVec2 a = s[i], b = s[i + 1], ab = b - a;
                float len2 = ab.LengthSquared();
                if (len2 < 1e-6f) continue;
                float k = Mathf.Clamp01(NVec2.Dot(p - a, ab) / len2);
                float d = NVec2.DistanceSquared(p, a + ab * k);
                if (d >= best) continue;
                best = d;
                dir = NVec2.Normalize(ab);
            }
            return new NVec3(dir.X, 0f, dir.Y);
        }

        /// <summary>Đợt gió lùa: cây gần chỗ đang nhìn rụng ào `count` lá cùng lúc (16/12).</summary>
        public void Burst(int count)
        {
            for (int i = 0; i < count; i++) Spawn();
        }

        /// <summary>Bé chui vào / lách qua bụi cây: vài chiếc lá bật ra khỏi bụi, rơi lả tả quanh đó (16/12).</summary>
        public void BurstAt(Vector3 center, float radius, int count)
        {
            for (int k = 0; k < count; k++)
            {
                int slot = -1;
                for (int i = 0; i < _leaves.Length; i++)
                    if (_leaves[i].State == DriftLeaf.Mode.Dead) { slot = i; break; }
                if (slot < 0) return;
                Vector2 r = Random.insideUnitCircle.normalized * radius * Random.Range(0.6f, 1f);
                _seed++;
                _leaves[slot] = new DriftLeaf
                {
                    Pos = new NVec3(center.x + r.x, center.y + Random.Range(0.35f, 0.75f), center.z + r.y),
                    Vel = new NVec3(r.x * 1.6f, Random.Range(0.6f, 1.3f), r.y * 1.6f),
                    Tumble = Random.Range(0f, 360f),
                    TumbleSpeed = Random.Range(160f, 380f) * (Random.value < 0.5f ? -1f : 1f),
                    Yaw = Random.Range(0f, 360f),
                    Life = Random.Range(10f, 16f),
                    State = DriftLeaf.Mode.Falling,
                    Seed = _seed,
                };
                _color[slot] = LeafColor(TreeKind.Oak);
            }
        }

        /// <summary>Mùa xuân: lá rụng là lá non + cánh hoa.</summary>
        public bool Spring { get; set; }

        private float _drift;

        /// <summary>Cánh hoa từ đâu bay tới, băng ngang chỗ đang nhìn theo gió (`perSecond` cánh mỗi giây).</summary>
        public void Drift(float dt, float perSecond)
        {
            if (perSecond <= 0f || _mesh == null) return;
            _drift += dt * perSecond;
            Camera cam = Camera.main;
            while (_drift >= 1f)
            {
                _drift -= 1f;
                int slot = -1;
                for (int i = 0; i < _leaves.Length; i++)
                    if (_leaves[i].State == DriftLeaf.Mode.Dead) { slot = i; break; }
                if (slot < 0 || cam == null) return;
                Vector3 f = cam.transform.forward, at = cam.transform.position + f * (f.y < -0.1f ? Mathf.Min(13f, cam.transform.position.y / -f.y * 0.8f) : 8f), wd = _scenery.WindDirection;
                Vector2 r = Random.insideUnitCircle * 5f;
                _seed++;
                _leaves[slot] = new DriftLeaf
                {
                    Pos = new NVec3(at.x + r.x - wd.x * 2f, GardenGround.Height(at) + Random.Range(1.2f, 3.6f), at.z + r.y - wd.z * 2f),
                    Vel = new NVec3(wd.x, 0f, wd.z) * 0.8f, Tumble = Random.Range(0f, 360f), TumbleSpeed = Random.Range(160f, 340f), Yaw = Random.Range(0f, 360f), Life = Random.Range(8f, 12f),
                    State = DriftLeaf.Mode.Falling, Seed = _seed,
                };
                _color[slot] = LeafColor(TreeKind.Cherry);
            }
        }

        private void Spawn()
        {
            IReadOnlyList<TreeSpot> trees = _scenery.Trees;
            if (trees.Count == 0) return;
            int slot = -1;
            for (int i = 0; i < _leaves.Length; i++)
                if (_leaves[i].State == DriftLeaf.Mode.Dead) { slot = i; break; }
            if (slot < 0) return;
            // cây gần camera trước (lá rơi chỗ người chơi đang nhìn)
            Camera cam = Camera.main;
            Vector3 focus = cam != null ? cam.transform.position + cam.transform.forward * 12f : Vector3.zero;
            TreeSpot tree = null;
            float bestD = float.MaxValue;
            for (int tries = 0; tries < 6; tries++)
            {
                TreeSpot c = trees[Random.Range(0, trees.Count)];
                if (c.Kind == TreeKind.Pine) continue;
                float d = (c.Base.X - focus.x) * (c.Base.X - focus.x) + (c.Base.Z - focus.z) * (c.Base.Z - focus.z);
                if (d < bestD) { bestD = d; tree = c; }
            }
            if (tree == null || bestD > 22f * 22f) return;
            Vector2 r = Random.insideUnitCircle * tree.CanopyRadius * 0.85f;
            _seed++;
            _leaves[slot] = new DriftLeaf
            {
                Pos = tree.CanopyCenter + new NVec3(r.x, Random.Range(-0.3f, 0.2f) * tree.CanopyRadius, r.y),
                Vel = NVec3.Zero,
                Tumble = Random.Range(0f, 360f),
                TumbleSpeed = Random.Range(120f, 320f) * (Random.value < 0.5f ? -1f : 1f),
                Yaw = Random.Range(0f, 360f),
                Life = Random.Range(18f, 26f),
                State = DriftLeaf.Mode.Falling,
                Seed = _seed,
            };
            _color[slot] = LeafColor(Spring && tree.Kind != TreeKind.Willow && Random.value < 0.5f ? TreeKind.Cherry : tree.Kind, Spring);
        }

        private static Color LeafColor(TreeKind kind, bool spring = false)
        {
            float v = Random.value;
            switch (kind)
            {
                case TreeKind.Cherry: return Color.Lerp(new Color(1f, 0.78f, 0.86f), new Color(0.98f, 0.9f, 0.93f), v);   // cánh hoa anh đào
                case TreeKind.Birch: return v < 0.5f ? new Color(0.95f, 0.82f, 0.3f) : new Color(0.62f, 0.78f, 0.32f);
                case TreeKind.Willow: return Color.Lerp(new Color(0.6f, 0.78f, 0.38f), new Color(0.82f, 0.84f, 0.42f), v);
                default:
                    if (spring) v = 1f;   // mùa xuân không có lá úa
                    if (v < 0.22f) return new Color(0.92f, 0.66f, 0.24f);   // lá vàng úa
                    if (v < 0.3f) return new Color(0.82f, 0.42f, 0.2f);     // lá đỏ cam
                    return Color.Lerp(new Color(0.36f, 0.6f, 0.22f), new Color(0.55f, 0.72f, 0.3f), Random.value);
            }
        }

        private void Draw(ref DriftLeaf l, Color color, Camera cam)
        {
            float fade = LeafPhysics.Fade(l);
            if (fade <= 0.02f) return;
            float s = Size * (0.7f + 0.3f * fade) * (0.8f + 0.4f * Mathf.Repeat(l.Seed * 0.618f, 1f));
            Quaternion rot = Quaternion.Euler(0f, l.Yaw, 0f) * Quaternion.Euler(l.Tumble * 0.35f, 0f, l.Tumble);
            var c = new Vector3(l.Pos.X, l.Pos.Y, l.Pos.Z);
            Vector3 ax = rot * new Vector3(s * 0.5f, 0f, 0f), az = rot * new Vector3(0f, 0f, s);
            Vector3 n = rot * Vector3.up;
            var col = new Color(color.r, color.g, color.b, 0f);
            // mép dưới ảnh = cuống lá
            _mesh.Add(c - ax - az * 0.5f, c + ax - az * 0.5f, c + ax + az * 0.5f, c - ax + az * 0.5f, new Rect(0f, 0f, 1f, 1f), col, n);
        }
    }
}
