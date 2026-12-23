using System;
using System.Collections.Generic;
using System.Diagnostics;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using PawAI.Garden;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace PawAI.Walk.View
{
    /// <summary>
    /// Cảnh tuyến đi dạo trong Unity (Dạo cùng bé, mốc 2): mặt đất từng ô, đồi xa, suối, ao, cầu / ghế / biển / đèn, cây cỏ hoa đá
    /// (model ngoài nếu có file như ở vườn, không thì dựng bằng code), trời + mây + núi đi theo camera. Phần C# thuần (<see cref="WalkScenery"/>)
    /// dựng ở luồng phụ và giữ lại cho các chuyến sau (tuyến cố định). Khúc cỏ gần / xa và lô cây bụi bật tắt theo khoảng cách camera.
    /// </summary>
    public sealed class WalkWorld : MonoBehaviour
    {
        /// <summary>Phần C# thuần đã dựng (luồng phụ được): cảnh + lô lưới gộp + trời.</summary>
        public sealed class Prepared
        {
            public WalkScene Scene;
            public List<SceneryMeshes.CellLots> Big;
            public List<MeshData> Small, Far;
            public MeshData Dome, Clouds, Mountains;
            public HashSet<string> Models;
            public string Key;
            public long Ms;
        }

        private sealed class Lod
        {
            public Vector3 Center;
            public GameObject Near, Far;
            public float NearMax, FarMax;
            public int State = -1;
        }

        public const float SkyRadius = 290f, CloudRadius = 230f, MountainRadius = 250f;
        private const float BigCell = 16f, SmallCell = 12f, FarCell = 64f;

        private static Prepared _cache;

        /// <summary>Chiều dài chuẩn của ô Walk_Fence (PropCatalog): đoạn rào thật dài / ngắn hơn thì giãn theo trục X.</summary>
        private const float FenceModelLength = 2f;

        /// <summary>Máy yếu (chất lượng thấp nhất hoặc RAM dưới 2,5 GB, như vườn): cỏ / hoa tắt gần hơn, mưa thưa hơn.</summary>
        public static bool LowEnd => QualitySettings.GetQualityLevel() <= 0 || SystemInfo.systemMemorySize < 2500;
        private static readonly object CacheLock = new object();

        private readonly List<Lod> _lods = new List<Lod>();
        private Transform _sky;
        private Camera _cam;
        private float _lodIn;

        public WalkScene Scene { get; private set; }

        /// <summary>Mây (xoay chậm).</summary>
        public Transform Clouds { get; private set; }

        /// <summary>Ô model ngoài đang có (gọi ở luồng chính: đọc Resources).</summary>
        public static HashSet<string> AvailableModels()
        {
            var set = new HashSet<string>();
            foreach (string slot in GardenScenery.SlotNames)
                if (SceneryModels.Prefab(slot) != null) set.Add(slot);
            if (PropModels.Enabled)   // đồ trên đường (ghế, đèn, biển, rào, sen...): Resources/Garden/Props
                foreach (string slot in WalkScenery.ModelSlots)
                    if (PropModels.Has(slot)) set.Add(slot);
            return set;
        }

        /// <summary>Dựng phần C# thuần (chạy ở luồng phụ được). Lần sau cùng bộ model thì dùng lại bản đã dựng.</summary>
        public static Prepared Prepare(WalkRoute route, HashSet<string> models)
        {
            string key = (int)route + "|" + string.Join(",", Sorted(models));
            lock (CacheLock)
                if (_cache != null && _cache.Key == key) return _cache;
            var sw = Stopwatch.StartNew();
            WalkScene scene = WalkScenery.Build(WalkMap.For(route), models);
            bool Generated(SceneryItem it) => it.Kind == PropKind.FarTree || !models.Contains(it.Slot);
            var p = new Prepared
            {
                Scene = scene,
                Models = models,
                Key = key,
                Big = SceneryMeshes.BatchLod(scene.Items, BigCell, it => it.Kind != PropKind.FarTree && Generated(it) && !SceneryCatalog.IsSmall(it), "WalkProps"),
                Small = SceneryMeshes.Batch(scene.Items, SmallCell, it => Generated(it) && SceneryCatalog.IsSmall(it), "WalkPlants"),
                Far = SceneryMeshes.Batch(scene.Items, FarCell, it => it.Kind == PropKind.FarTree, "WalkFarTrees"),
                Dome = SkyGen.Dome(SkyRadius),
                Clouds = SkyGen.Clouds(61, 16, CloudRadius),
                Mountains = SkyGen.Mountains(67, MountainRadius),
            };
            p.Ms = sw.ElapsedMilliseconds;
            lock (CacheLock) _cache = p;
            return p;
        }

        private static List<string> Sorted(HashSet<string> s)
        {
            var l = new List<string>(s);
            l.Sort(StringComparer.Ordinal);
            return l;
        }

        /// <summary>Dựng GameObject từ phần đã chuẩn bị (luồng chính). Lỗi → null (màn đi dạo báo lỗi rồi về vườn).</summary>
        public static WalkWorld Spawn(Transform parent, Prepared p)
        {
            if (p == null || !SceneryUnity.ShadersReady) return null;
            var sw = Stopwatch.StartNew();
            var go = new GameObject("WalkWorld");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<WalkWorld>();
            w.Scene = p.Scene;
            try
            {
                w.Build(p);
            }
            catch (Exception e)
            {
                Debug.LogError("[PawAI] Dựng cảnh đi dạo lỗi. " + e);
                Destroy(go);
                return null;
            }
            Debug.Log("[PawAI] Cảnh đi dạo: C# thuần " + p.Ms + " ms, Unity " + sw.ElapsedMilliseconds + " ms, " + p.Scene.Items.Count + " món, " +
                      p.Scene.Grass.Count + " khúc cỏ, " + p.Models.Count + " ô model ngoài");
            return w;
        }

        private void Build(Prepared p)
        {
            WalkScene s = p.Scene;
            Transform ground = Prim.Group(transform, "Ground");
            foreach (MeshData tile in s.Ground) SceneryUnity.Spawn(tile, ground, null, ShadowCastingMode.Off);
            SceneryUnity.Spawn(s.FarGround, ground, "FarHills", ShadowCastingMode.Off);
            SceneryUnity.Spawn(s.Stream, ground, "Stream", ShadowCastingMode.Off);
            SceneryUnity.Spawn(s.Falls, ground, "Falls", ShadowCastingMode.Off);
            SceneryUnity.Spawn(s.Pond, ground, "Pond", ShadowCastingMode.Off);
            foreach (MeshData m in s.Vista)   // cách đáy thung lũng ~60 m là tới mỏm đá; đi chỗ khác thì khỏi vẽ
                if (m.Name == "WalkValley") SceneryUnity.Spawn(m, ground, m.Name, ShadowCastingMode.Off);
                else AddLod(SceneryUnity.Spawn(m, ground, m.Name, ShadowCastingMode.Off), null, 112f, 112f);
            Transform built = Prim.Group(transform, "Structures");
            foreach (MeshData m in s.Structures) AddLod(SceneryUnity.Spawn(m, built, m.Name, ShadowCastingMode.On), null, 120f, 120f);

            // trời: vòm + mây + núi đi theo camera (luôn ở chân trời)
            _sky = Prim.Group(transform, "Sky");
            Clouds = SceneryUnity.SpawnSky(p.Dome, p.Clouds, p.Mountains, _sky);

            // cây bụi dựng bằng code: lô lớn tắt khi rất xa (sương đã che), lô nhỏ (hoa, nấm, đá cuội) tắt sớm hơn
            Transform props = Prim.Group(transform, "Props");
            bool low = LowEnd;
            foreach (SceneryMeshes.CellLots c in p.Big) AddLots(c, props, low ? 14f : 22f, 150f);
            float smallMax = low ? 38f : 52f;
            foreach (MeshData b in p.Small) AddLod(SceneryUnity.Spawn(b, props, null, ShadowCastingMode.Off), null, smallMax, smallMax);
            foreach (MeshData b in p.Far) SceneryUnity.Spawn(b, props, null, ShadowCastingMode.Off);

            // model ngoài (cùng ô với vườn): đặt theo toạ độ trong cảnh rồi gộp lô
            Transform models = Prim.Group(transform, "Models");
            int placed = 0;
            foreach (SceneryItem it in s.Items)
            {
                if (it.Kind == PropKind.FarTree || !p.Models.Contains(it.Slot)) continue;
                Transform holder = SceneryModels.Place(it, SceneryModels.Pick(it), models);
                holder.localPosition = new Vector3(it.Pos.X, it.Pos.Y, it.Pos.Z);
                Hide(holder, it.Slot, low);
                placed++;
            }
            // đồ trên đường có model (ghế, đèn, biển, rào, sen, gốc rêu, hoa dại): game tự khớp cỡ, mặt trước nhìn theo Yaw
            foreach (WalkPlacement pl in s.Placements)
            {
                var holder = new GameObject(pl.Slot).transform;
                holder.SetParent(models, false);
                holder.localPosition = new Vector3(pl.Pos.X, pl.Pos.Y, pl.Pos.Z);
                holder.localRotation = Quaternion.Euler(0f, pl.Yaw, 0f);
                if (pl.Length > 0f)   // đoạn rào: giãn trục X cho khít 2 đầu (cỡ chuẩn 2 m)
                    holder.localScale = new Vector3(pl.Length / FenceModelLength, 1f, 1f);
                if (PropModels.Mount(pl.Slot, holder, pl.Seed) != null)
                {
                    placed++;
                    Hide(holder, pl.Slot, low);
                }
                else Destroy(holder.gameObject);
            }
            if (placed > 0) SceneryModels.Batch(models);

            // cỏ: khúc 8 m, gần dày / xa thưa / rất xa tắt
            Transform grass = Prim.Group(transform, "Grass");
            float half = WalkScene.GrassChunk * 0.5f;
            foreach (GrassField.Chunk c in s.Grass)
            {
                GameObject near = SceneryUnity.Spawn(c.Near, grass);
                GameObject far = SceneryUnity.Spawn(c.Far, grass);
                if (near == null && far == null) continue;
                float cx = c.Min.X + half, cz = c.Min.Y + half;
                _lods.Add(new Lod
                {
                    Center = new Vector3(cx, s.HeightAt(cx, cz), cz),
                    Near = near,
                    Far = far,
                    NearMax = low ? 14f : 20f,
                    FarMax = low ? 30f : 40f,
                });
            }
            foreach (Lod l in _lods)
            {
                if (l.Near != null) l.Near.SetActive(false);
                if (l.Far != null) l.Far.SetActive(false);
            }
        }

        /// <summary>Model lẻ (đèn, ghế, rào, nấm...) tắt khi camera ở xa: món nhỏ tắt sớm.</summary>
        private void Hide(Transform holder, string slot, bool low)
        {
            float max = slot == "Plant_Mushroom" || slot == "Walk_Dandelion" ? 26f : slot == "Walk_Lotus" || slot == "Walk_MossStump" || slot == "Walk_Fence" ? 45f : 62f;
            if (low) max *= 0.75f;
            _lods.Add(new Lod { Center = holder.localPosition, Near = holder.gameObject, NearMax = max, FarMax = max });
        }

        /// <summary>1 ô cây + đá: camera gần (`nearMax`) vẽ bản nhiều chi tiết, xa vẽ bản nhẹ, xa hơn nữa thì tắt.</summary>
        private void AddLots(SceneryMeshes.CellLots c, Transform parent, float nearMax, float farMax)
        {
            var b = new Bounds();
            GameObject Group(List<MeshData> lots, string name)
            {
                var g = new GameObject(name);
                g.transform.SetParent(parent, false);
                foreach (MeshData m in lots)
                {
                    GameObject go = SceneryUnity.Spawn(m, g.transform, null, ShadowCastingMode.On);
                    if (go == null) continue;
                    Bounds one = go.GetComponent<MeshFilter>().sharedMesh.bounds;
                    if (b.size.sqrMagnitude < 1e-6f) b = one;
                    else b.Encapsulate(one);
                }
                g.SetActive(false);
                return g;
            }
            GameObject near = Group(c.Near, "Near"), far = Group(c.Far, "Far");
            _lods.Add(new Lod { Center = b.center, Near = near, Far = far, NearMax = nearMax, FarMax = farMax });
        }

        /// <summary>Lô lưới tắt khi camera xa hơn `max` (tâm lấy theo khung bao, toạ độ trong cảnh).</summary>
        private void AddLod(GameObject go, GameObject far, float nearMax, float farMax)
        {
            if (go == null) return;
            Bounds b = go.GetComponent<MeshFilter>().sharedMesh.bounds;
            _lods.Add(new Lod { Center = b.center, Near = go, Far = far, NearMax = nearMax, FarMax = farMax });
            go.SetActive(false);
        }

        /// <summary>Bật tắt theo khoảng cách camera ngay (lúc vào cảnh, sau khi đặt camera).</summary>
        public void Refresh(Camera cam)
        {
            _cam = cam;
            UpdateLods(true);
            FollowSky();
        }

        private void LateUpdate()
        {
            FollowSky();
            if (Clouds != null) Clouds.Rotate(0f, Time.deltaTime * 0.35f, 0f, Space.Self);
            _lodIn -= Time.deltaTime;
            if (_lodIn > 0f) return;
            _lodIn = 0.25f;
            UpdateLods(false);
        }

        private void FollowSky()
        {
            if (_sky == null || _cam == null) return;
            Vector3 c = _cam.transform.position;
            _sky.position = new Vector3(c.x, transform.position.y, c.z);
        }

        private void UpdateLods(bool force)
        {
            if (_cam == null) return;
            Vector3 eye = transform.InverseTransformPoint(_cam.transform.position);
            foreach (Lod l in _lods)
            {
                float dx = eye.x - l.Center.x, dz = eye.z - l.Center.z;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                int state = d < l.NearMax ? 0 : d < l.FarMax ? 1 : 2;
                if (!force && state == l.State) continue;
                l.State = state;
                if (l.Near != null) l.Near.SetActive(state == 0 || (state == 1 && l.Far == null && l.FarMax > l.NearMax));
                if (l.Far != null) l.Far.SetActive(state == 1 || (state == 0 && l.Near == null));
            }
        }
    }
}
