using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;
using NVec2 = System.Numerics.Vector2;
using NVec3 = System.Numerics.Vector3;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Cảnh vật vườn 3D (Phase 21): địa hình có đồi / sân sau / hồ sâu / suối + thác, mặt nước, cỏ, cây, bụi, đá, hoa, lau sậy, lá súng,
    /// hàng rào, nhà gỗ, rừng + núi xa, vòm trời có mây. Mọi hình dựng bằng code C# thuần (Garden/Terrain + Garden/Scenery, chạy song song
    /// nhiều luồng lúc vào vườn) — món nào có model ngoài (Resources/Garden/Models/&lt;Slot&gt;) thì dùng model đó.
    /// Mỗi khung hình: báo shader chỗ bé (cỏ rạp), gió, mặt nước; đổi khúc cỏ gần / xa theo camera.
    /// </summary>
    public sealed class GardenScenery : MonoBehaviour
    {
        /// <summary>Tất cả ô model ngoài game tìm (Docs/GARDEN_SPEC.md mục 3; danh mục C# thuần: SceneryCatalog).</summary>
        public static readonly string[] SlotNames = Array.ConvertAll(SceneryCatalog.Slots, sl => sl.Name);

        private sealed class GrassLod
        {
            public Vector3 Center;
            public GameObject Near, Far;
            public int State = -1;
        }

        /// <summary>4 chỗ bày đồ theo mùa (G118).</summary>
        public readonly SeasonProps Season = new SeasonProps();

        public GardenTerrain Terrain { get; private set; }
        public SceneryPlan Plan { get; private set; }

        /// <summary>Cây trong vườn (gốc, cao, tán, chỗ chim đậu) cho tập tính vườn.</summary>
        public IReadOnlyList<TreeSpot> Trees => Plan != null ? Plan.Trees : (IReadOnlyList<TreeSpot>)Array.Empty<TreeSpot>();

        /// <summary>Bụi to bé chui vào trốn được (16/12).</summary>
        public IReadOnlyList<BushSpot> HideBushes => Plan != null ? Plan.HideBushes : (IReadOnlyList<BushSpot>)Array.Empty<BushSpot>();

        /// <summary>16/12: chỗ bé ra vọc nước (bờ suối + bờ ao sen), tính sẵn lúc dựng vườn.</summary>
        public IReadOnlyList<WaterSpot> WaterSpots { get; private set; } = Array.Empty<WaterSpot>();

        /// <summary>Gốc nhà gỗ (khu chòi ăn) trong nhóm vật cản: đèn lồng / khay đồ ăn gắn quanh đây.</summary>
        public Transform House { get; private set; }

        /// <summary>Khối chặn lòng hồ cho NavMesh (bé không tự đi xuống nước).</summary>
        public Mesh PondPlug { get; private set; }

        /// <summary>Collider mặt đất (chạm đất, bóng lăn, NavMesh).</summary>
        public MeshCollider Ground { get; private set; }

        /// <summary>Sức gió 0..1 (thời tiết mưa gió đặt cao hơn). Cỏ, lá, cành lay theo.</summary>
        public float Wind { get; set; } = 0.35f;

        /// <summary>Gợn sóng quanh bé (PondBathView đặt khi bé ở dưới nước): xyz = chỗ, w = độ mạnh.</summary>
        public Vector4 Ripple { get; set; }

        /// <summary>Hướng gió lúc này (mặt phẳng ngang, đơn vị) — lá rơi, bướm, mây trôi theo hướng này.</summary>
        public Vector3 WindDirection { get; private set; } = new Vector3(0.8f, 0f, 0.6f);

        /// <summary>Mây trên trời (GardenAtmosphere xoay chậm cho mây trôi).</summary>
        public Transform Clouds { get; private set; }

        private readonly WakeTrail _wake = new WakeTrail();

        public Func<Vector3?> PetFeet { get; set; }

        /// <summary>Bán kính (m) lỗ nhìn xuyên tán lá quanh bé khi cây che mất bé (23/12).</summary>
        public const float SeeRadius = 1.25f;

        private readonly Dictionary<string, Vector3> _houseAnchors = new Dictionary<string, Vector3>();
        private readonly List<GrassLod> _grass = new List<GrassLod>();
        private Camera _cam;
        private float _lodIn;
        private Vector4 _inflow, _fall;   // cửa suối + chân thác cho shader nước (16/12)

        // nước bắn (bé vọc nước, chuồn chuồn chấm đuôi): x, độ mạnh, z, tuổi (giây) — shader nước vẽ gợn vòng loang ra rồi tắt
        private static readonly string[] SplashIds = { "_PawAISplash0", "_PawAISplash1", "_PawAISplash2" };
        private readonly Vector4[] _splash = { new Vector4(0f, 0f, 0f, 99f), new Vector4(0f, 0f, 0f, 99f), new Vector4(0f, 0f, 0f, 99f) };
        private int _splashNext;

        /// <summary>Nước bắn ở `at` (mặt suối hoặc mặt ao), `strength` 0..1: mặt nước gợn vòng loang ra ~1,5 giây.</summary>
        public void Splash(Vector3 at, float strength)
        {
            _splash[_splashNext] = new Vector4(at.x, Mathf.Clamp01(strength), at.z, 0f);
            _splashNext = (_splashNext + 1) % _splash.Length;
            Splashed?.Invoke(at, strength);
        }

        /// <summary>Mặt nước vừa bị khuấy ở đâu, mạnh chừng nào (cá koi giật mình).</summary>
        public event Action<Vector3, float> Splashed;

        /// <summary>
        /// Dựng cảnh vật vào `parent`. Collider mặt đất vào `walkable`, collider cây / đá / rào / nhà vào `obstacles` (NavMesh đánh dấu không đi được).
        /// Lỗi bất kỳ (thiếu shader, lỗi dựng) → null: GardenBuilder dùng lại vườn khối cũ.
        /// </summary>
        public static GardenScenery Build(GardenLayout layout, Transform parent, Transform walkable, Transform obstacles)
        {
            if (!SceneryUnity.ShadersReady) return null;
            var sw = Stopwatch.StartNew();
            SceneryModels.BeginBuild();
            var available = new HashSet<string>();
            foreach (string slot in SlotNames)
                if (SceneryModels.Prefab(slot) != null) available.Add(slot);

            var terrain = new GardenTerrain(layout);
            TerrainMeshes tm = null;
            SceneryPlan plan = null;
            List<GrassField.Chunk> grass = null;
            List<MeshData> big = null, small = null;
            List<WaterSpot> spots = null;
            TexData cloud = null, water = null;
            MeshData mountains = null, dome = null, clouds = null;
            bool Generated(SceneryItem it) => !available.Contains(it.Slot) && it.Kind != PropKind.House;
            bool Small(SceneryItem it) => SceneryCatalog.IsSmall(it.Kind);
            try
            {
                // phần C# thuần chạy song song (điện thoại nhiều nhân: vào vườn nhanh gấp đôi)
                Task.WaitAll(
                    Task.Run(() =>
                    {
                        cloud = TextureGen.Cloud();
                        water = TextureGen.WaterNoise();
                    }),
                    Task.Run(() =>
                    {
                        plan = SceneryPlan.Build(terrain);
                        foreach (SceneryItem it in plan.Items)   // sen dựng bằng code: bông dựng riêng để nở / khép theo giờ (GardenLotusBloom)
                            if (it.Kind == PropKind.Lotus && Generated(it)) it.Flag = true;
                        GroundShade shade = GroundShade.From(plan);   // bóng râm quanh gốc cây, bụi, đá, nhà: mặt đất + cỏ cùng dùng
                        Task.WaitAll(
                            Task.Run(() => tm = TerrainMesher.Build(terrain, shade.At)),
                            Task.Run(() => grass = GrassField.Build(plan, shade)),
                            Task.Run(() =>
                            {
                                spots = WaterPlay.Spots(terrain, plan.Items);
                                big = SceneryMeshes.Batch(plan.Items, 8f, it => Generated(it) && !Small(it) && !plan.IsFar(it), "Props");
                                small = SceneryMeshes.Batch(plan.Items, 6f, it => Generated(it) && Small(it) && !plan.IsFar(it), "Plants");
                                big.AddRange(SceneryMeshes.Batch(plan.Items, SceneryPlan.FarBatchCell, it => Generated(it) && !Small(it) && plan.IsFar(it), "FarProps"));
                                small.AddRange(SceneryMeshes.Batch(plan.Items, SceneryPlan.FarBatchCell, it => Generated(it) && Small(it) && plan.IsFar(it), "FarPlants"));
                            }));
                    }),
                    Task.Run(() =>
                    {
                        mountains = SkyGen.Mountains(41);
                        dome = SkyGen.Dome();
                        clouds = SkyGen.Clouds(17);
                    }));
            }
            catch (Exception e)
            {
                Debug.LogError("[PawAI] Dựng cảnh vật vườn lỗi — dùng vườn khối cũ. " + e);
                return null;
            }
            long tPure = sw.ElapsedMilliseconds;

            SceneryUnity.UseTextures(cloud, water);
            GardenGround.Terrain = terrain;
            GardenGround.Stones.Clear();
            foreach (SceneryItem it in plan.Items)
                if (it.Kind == PropKind.SteppingStone) GardenGround.Stones.Add(new Vector4(it.Pos.X, it.Pos.Z, it.Scale * 0.5f, it.Pos.Y + RockGen.StepTop(it.Seed)));
            var root = new GameObject("Scenery");
            root.transform.SetParent(parent, false);
            var s = root.AddComponent<GardenScenery>();
            s.Terrain = terrain;
            s.Plan = plan;
            s.WaterSpots = spots ?? new List<WaterSpot>();
            s._cam = Camera.main;
            NVec2 mouth = terrain.StreamMouth(out NVec2 mdir);
            s._inflow = new Vector4(mouth.X, mouth.Y, mdir.X, mdir.Y);
            NVec3 foot = terrain.FallFoot();
            s._fall = new Vector4(foot.X, foot.Y, foot.Z, 1f);

            // mặt đất: khúc hiển thị + 1 collider
            Transform tRoot = Prim.Group(root.transform, "Terrain");
            foreach (MeshData c in tm.Chunks) SceneryUnity.Spawn(c, tRoot, null, ShadowCastingMode.Off);
            var groundGo = new GameObject("Ground");
            groundGo.transform.SetParent(walkable, false);
            s.Ground = groundGo.AddComponent<MeshCollider>();
            s.Ground.sharedMesh = SceneryUnity.ToCollisionMesh(tm.Collider);
            s.PondPlug = SceneryUnity.ToCollisionMesh(tm.PondPlug);

            // nước, trời, núi
            Transform wRoot = Prim.Group(root.transform, "Water");
            SceneryUnity.Spawn(tm.PondWater, wRoot, "PondWater", ShadowCastingMode.Off);
            SceneryUnity.Spawn(tm.StreamWater, wRoot, "StreamWater", ShadowCastingMode.Off);
            Transform sky = Prim.Group(root.transform, "Sky");
            s.Clouds = SceneryUnity.SpawnSky(dome, clouds, mountains, sky);

            // món dựng bằng code (gộp lô) + món có model ngoài
            Transform pRoot = Prim.Group(root.transform, "Props");
            foreach (MeshData b in big) SceneryUnity.Spawn(b, pRoot, null, ShadowCastingMode.On);
            foreach (MeshData b in small) SceneryUnity.Spawn(b, pRoot, null, ShadowCastingMode.Off);
            Transform mRoot = Prim.Group(root.transform, "Models");
            foreach (SceneryItem it in plan.Items)
            {
                if (it.Kind == PropKind.House || !available.Contains(it.Slot)) continue;
                Transform holder = SceneryModels.Place(it, SceneryModels.Pick(it), mRoot);   // khung giữ: chỗ, hướng, tỉ lệ của món; rào nối 2 cột theo dốc
                if (it.Kind == PropKind.Tree && it.Inside) s.UseModelTree(it, holder);
            }
            int batched = SceneryModels.Batch(mRoot);   // đặt xong mới gộp lô (UseModelTree đọc chỗ cành đậu trước đó)

            // cỏ: khúc gần / xa đổi theo camera, không đổ bóng (nhẹ máy)
            Transform gRoot = Prim.Group(root.transform, "Grass");
            foreach (GrassField.Chunk c in grass)
            {
                var lod = new GrassLod
                {
                    Center = new Vector3(c.Min.X + GrassField.ChunkSize * 0.5f, terrain.HeightAt(c.Min.X + 1.25f, c.Min.Y + 1.25f), c.Min.Y + GrassField.ChunkSize * 0.5f),
                    Near = SceneryUnity.Spawn(c.Near, gRoot),
                    Far = SceneryUnity.Spawn(c.Far, gRoot),
                };
                if (lod.Near == null && lod.Far == null) continue;
                if (lod.Near != null) lod.Near.SetActive(false);
                if (lod.Far != null) lod.Far.SetActive(false);
                s._grass.Add(lod);
            }

            s.BuildHouse(plan, obstacles, available.Contains("House_FoodHut"));
            s.BuildColliders(plan, obstacles);
            s.PushGlobals();
            s.UpdateGrass(true);
            Debug.Log("[PawAI] Cảnh vườn 3D dựng xong trong " + sw.ElapsedMilliseconds + " ms (phần C# thuần " + tPure + " ms, " +
                      plan.Items.Count + " món, " + s._grass.Count + " khúc cỏ, " + available.Count + " ô model ngoài" +
                      (available.Count > 0 ? ", gộp lô " + batched + " lưới" : "") + ")");
            return s;
        }

        private static Vector3 V(NVec3 v) => new Vector3(v.X, v.Y, v.Z);

        // ------------------------------------------------------------------ nhà gỗ + collider

        private void BuildHouse(SceneryPlan plan, Transform obstacles, bool external)
        {
            SceneryItem item = null;
            foreach (SceneryItem it in plan.Items)
                if (it.Kind == PropKind.House) { item = it; break; }
            if (item == null) return;
            StructureModel sm = StructureGen.Cottage(item.Seed);
            House = Prim.Group(obstacles, "FoodHut", V(item.Pos));
            House.localRotation = Quaternion.Euler(0f, item.Yaw, 0f);
            var col = House.gameObject.AddComponent<BoxCollider>();   // chạm trúng + vật cản NavMesh
            col.center = V(sm.BlockCenter);
            col.size = V(sm.BlockSize);
            foreach (KeyValuePair<string, NVec3> a in sm.Anchors) _houseAnchors[a.Key] = V(a.Value);
            if (external)
            {
                GameObject go = SceneryModels.Mount(item.Slot, SceneryModels.Pick(item), House, false);   // gốc file = chân nhà, cửa nhìn +X
                foreach (Transform t in go.transform.GetComponentsInChildren<Transform>())   // điểm gắn của model ngoài (Anchor_Lamp...) đè điểm gắn mặc định
                    if (t.name.StartsWith("Anchor_")) _houseAnchors[t.name] = House.InverseTransformPoint(t.position);
                CabinModel = true;
                Renderer glass = SceneryUnity.Spawn(DressingGen.CabinGlass(), House, "CabinGlass", ShadowCastingMode.Off).GetComponent<Renderer>();   // kính sáng đèn khi tối
                var amber = new Material(glass.sharedMaterial) { name = "Garden_CabinGlass" };
                amber.SetVector("_GlowColor", new Vector4(2.6f, 1.3f, 0.4f, 1f));   // màu đèn dầu (màu chung là trắng kem)
                glass.sharedMaterial = amber;
            }
            else SceneryUnity.Spawn(sm.Mesh, House, "House_FoodHut", ShadowCastingMode.On);
        }

        /// <summary>Nhà đang dùng model ngoài House_FoodHut (cửa sổ + đèn tường đo sẵn trong DressingGen).</summary>
        public bool CabinModel { get; private set; }

        /// <summary>Điểm gắn của nhà (trong khung nhà, gốc = chân nhà): Anchor_Lamp, Anchor_Door, Anchor_Chimney.</summary>
        public Vector3? HouseAnchor(string name) => _houseAnchors.TryGetValue(name, out Vector3 v) ? v : (Vector3?)null;

        /// <summary>
        /// Cây trong vườn dùng model ngoài: chỗ chim đậu lấy từ Empty "Perch_*" trong model (nếu có), cao / tán đo từ model —
        /// tập tính (chim đậu cành, mèo cào gốc, rắn nằm bóng mát) bám đúng cây mới. Không có Perch_* thì giữ chỗ đậu của cây chuẩn.
        /// </summary>
        private void UseModelTree(SceneryItem it, Transform holder)
        {
            TreeSpot spot = null;
            foreach (TreeSpot t in Plan.Trees)
                if (t.Base == it.Pos) { spot = t; break; }
            if (spot == null) return;
            var perches = new List<NVec3>();
            foreach (Transform t in holder.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Perch")) perches.Add(new NVec3(t.position.x, t.position.y, t.position.z));
            if (perches.Count > 0)
            {
                spot.Perches.Clear();
                spot.Perches.AddRange(perches);
            }
            Transform fit = holder.childCount > 0 ? holder.GetChild(0) : null;
            string file = fit != null && fit.childCount > 0 ? fit.GetChild(0).name : it.Slot;   // kiểu model món này dùng
            foreach (SceneryModelReport r in SceneryModels.Reports)
            {
                Vector3 size = r.Size;
                if (r.File != file || size.y <= 0.1f) continue;
                float k = SceneryCatalog.ModelScale(it);
                spot.Height = size.y * k;
                spot.CanopyRadius = Mathf.Max(size.x, size.z) * 0.5f * k;
                break;
            }
        }

        private void BuildColliders(SceneryPlan plan, Transform obstacles)
        {
            Transform cRoot = Prim.Group(obstacles, "SceneryColliders");
            foreach (SceneryItem it in plan.Items)
            {
                if (!it.Inside) continue;
                switch (it.Kind)
                {
                    case PropKind.Tree:
                    case PropKind.Bush:
                    case PropKind.Rock:
                    {
                        if (it.Block <= 0f) break;
                        var go = new GameObject(it.Slot + "_col");
                        go.transform.SetParent(cRoot, false);
                        go.transform.position = V(it.Pos);
                        var cap = go.AddComponent<CapsuleCollider>();
                        float h = it.Kind == PropKind.Tree ? 2.2f : Mathf.Max(0.5f, it.Kind == PropKind.Rock ? it.Size.Y : it.Scale * 1.4f);
                        cap.radius = it.Block;
                        cap.height = Mathf.Max(h, it.Block * 2f + 0.01f);
                        cap.center = new Vector3(0f, h * 0.5f, 0f);
                        break;
                    }
                    case PropKind.FencePost:
                    case PropKind.GatePost:
                    {
                        var go = new GameObject(it.Slot + "_col");
                        go.transform.SetParent(cRoot, false);
                        go.transform.position = V(it.Pos);
                        var box = go.AddComponent<BoxCollider>();
                        box.center = new Vector3(0f, 0.45f, 0f);
                        box.size = new Vector3(0.16f, 0.9f, 0.16f);
                        break;
                    }
                    case PropKind.FenceRails:
                    {
                        Vector3 a = V(it.Pos), b = V(it.End), d = b - a;
                        float len = new Vector2(d.x, d.z).magnitude;
                        if (len < 0.1f) break;
                        var go = new GameObject("Fence_Rails_col");
                        go.transform.SetParent(cRoot, false);
                        go.transform.SetPositionAndRotation((a + b) * 0.5f, Quaternion.LookRotation(new Vector3(d.x, 0f, d.z)));
                        var box = go.AddComponent<BoxCollider>();
                        box.center = new Vector3(0f, 0.42f, 0f);
                        box.size = new Vector3(0.1f, 0.84f, len);
                        break;
                    }
                }
            }
        }

        // ------------------------------------------------------------------ mỗi khung hình

        private void Update()
        {
            PushGlobals();
            _lodIn -= Time.deltaTime;
            if (_lodIn <= 0f)
            {
                _lodIn = 0.25f;
                UpdateGrass(false);
            }
        }

        private void PushGlobals()
        {
            Vector3? feet = PetFeet != null ? PetFeet() : null;
            Vector3 f = feet ?? new Vector3(0f, -100f, 0f);
            Shader.SetGlobalVector("_PawAIPet", new Vector4(f.x, f.y, f.z, 0.55f));
            Shader.SetGlobalVector("_PawAISee", new Vector4(f.x, f.y + 0.3f, f.z, feet.HasValue ? SeeRadius : 0f));
            float t = Time.time;
            var dir = new Vector3(Mathf.Cos(0.6f + Mathf.Sin(t * 0.03f) * 0.4f), 0f, Mathf.Sin(0.6f + Mathf.Sin(t * 0.03f) * 0.4f));
            Shader.SetGlobalVector("_PawAIWind", new Vector4(dir.x, 0f, dir.z, Wind));
            WindDirection = dir;
            if (Terrain != null)
            {
                NVec2 c = Terrain.Pond.Center;
                Shader.SetGlobalVector("_PawAIWater", new Vector4(Terrain.WaterLevel, c.X, c.Y, Terrain.Pond.Radius0));
            }
            Shader.SetGlobalVector("_PawAIRipple", Ripple);
            Shader.SetGlobalVector("_PawAIInflow", _inflow);
            Shader.SetGlobalVector("_PawAIFall", _fall);
            for (int i = 0; i < _splash.Length; i++)
            {
                if (_splash[i].w < 5f) _splash[i].w += Time.deltaTime;
                Shader.SetGlobalVector(SplashIds[i], _splash[i]);
            }
            // vệt sóng loang sau lưng bé đang bơi (shader nước vẽ vòng sóng nhạt dần ở từng điểm)
            _wake.Step(Time.deltaTime, new System.Numerics.Vector3(Ripple.x, Ripple.y, Ripple.z), Ripple.w);
            for (int i = 0; i < WakeTrail.Count; i++)
            {
                System.Numerics.Vector4 w = _wake.Get(i);
                Shader.SetGlobalVector(WakeIds[i], new Vector4(w.X, w.Y, w.Z, w.W));
            }
        }

        private static readonly string[] WakeIds = { "_PawAIWake0", "_PawAIWake1", "_PawAIWake2" };

        /// <summary>Hệ số tầm cỏ (máy yếu thì cỏ dày co gần lại, <see cref="FrameGuard"/>).</summary>
        public static float GrassReach = 1f;

        /// <summary>Khúc cỏ gần camera dùng bản dày, xa dùng bản thưa, rất xa thì tắt hẳn.</summary>
        private void UpdateGrass(bool force)
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            Vector3 eye = _cam.transform.position;
            float near = 19f * GrassReach, far = 34f * GrassReach;
            foreach (GrassLod g in _grass)
            {
                float d = Vector3.Distance(eye, g.Center);
                int state = d < near ? 0 : d < far ? 1 : 2;
                if (!force && state == g.State) continue;
                g.State = state;
                if (g.Near != null) g.Near.SetActive(state == 0);
                if (g.Far != null) g.Far.SetActive(state == 1 || (state == 0 && g.Near == null));
            }
        }

        private void OnDisable()
        {
            // đi dạo / đấu trường dùng chung shader nước: tắt gợn cửa suối + chân thác của vườn (Update bật lại khi về vườn)
            Shader.SetGlobalVector("_PawAIInflow", Vector4.zero);
            Shader.SetGlobalVector("_PawAIFall", Vector4.zero);
            Shader.SetGlobalVector("_PawAISee", Vector4.zero);
            foreach (string id in SplashIds) Shader.SetGlobalVector(id, new Vector4(0f, 0f, 0f, 99f));
        }

        private void OnDestroy()
        {
            if (GardenGround.Terrain != Terrain) return;
            GardenGround.Terrain = null;
            GardenGround.Stones.Clear();
        }
    }
}
