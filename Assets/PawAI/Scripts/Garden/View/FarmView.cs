using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>Vùng chạm của vườn rau (router đọc Plot): số luống 0.., -1 = giỏ quả cạnh chòi ăn.</summary>
    public sealed class FarmHandle : MonoBehaviour
    {
        public int Plot;
    }

    /// <summary>
    /// Vườn rau trong vườn (Phase 10.2) — chỉ có hình + đưa lệnh, luật nằm ở <see cref="FarmService"/> (C# thuần):
    ///  * 16/12: 3 luống đất cong trên nền đất xới (không còn 3 ô gỗ): chạm luống trống = chọn hạt để gieo (hạt rơi dọc luống);
    ///    đang lớn + đất khô = nhờ bé ngậm lá sen ra ao múc nước về tưới (bé ngủ / bận thì bạn tự tưới); có sâu = nhặt sâu;
    ///    cây rau lắc lư theo gió, bé đi giữa các luống thì cây ngả ra;
    ///    chín (có ngôi sao lấp lánh) = hái, quả bay vào giỏ cạnh khay táo;
    ///  * cây lớn dần theo giờ thật: ụ hạt → mầm 2 lá → cây lá xum xuê → ra quả (dâu tây đỏ, cà rốt cam, việt quất xanh, bí ngô to);
    ///  * giỏ quả: chạm để chọn quả cho bé ăn — bé chạy ra giỏ ăn (mỗi loại quả 1 tác dụng);
    ///  * bé đang thức thì chạy ra luống cúi xuống tưới / gieo; bé đang ngủ thì để bé ngủ, việc vẫn xong.
    /// Giỏ có collider trong nhóm vật cản (dựng trước khi nướng NavMesh); luống chỉ có vùng chạm nên bé đi giữa các luống được.
    /// </summary>
    public sealed class FarmView : MonoBehaviour
    {
        private enum Trip { None, Tend, Eat, Dish }

        private sealed class PlotView
        {
            public Transform Root, Crop, Sparkle, Pest;
            public readonly List<Renderer> Soil = new List<Renderer>();
            public GameObject Bed;   // model luống (FarmBed) nếu có: ướt / khô tô màu thay vì đổi vật liệu
            public readonly List<Transform> Plants = new List<Transform>();
            public readonly List<float> Phase = new List<float>();
            public PlotStage Stage = (PlotStage)(-1);
            public CropKind Kind;
            public bool Wet, HasPest;
            public float PestU, PestDir = 1f, Squash;
        }

        /// <summary>Luống đất (16/12): dài bấy nhiêu mét theo X, cong võng giữa bấy nhiêu mét về phía camera.</summary>
        public const float RowLength = 3.1f, RowBow = 0.22f, RowWidth = 0.5f;

        /// <summary>18/12: có model luống (FarmBed, khối luống thẳng) thì luống thẳng, không võng.</summary>
        private static bool BedModel => PropModels.Has("FarmBed");
        private static float Bow => BedModel ? 0f : RowBow;

        private static readonly Color DrySoil = Prim.Hex("#8A5A3A");
        private static readonly Color WetSoil = Prim.Hex("#5B3A27");
        private static readonly Color WetTint = new Color(0.62f, 0.52f, 0.46f);
        private static readonly Color Wood = Prim.Hex("#B9865A");
        private static readonly Color Leaf = Prim.Hex("#5FA84F");
        private static readonly Color LeafLight = Prim.Hex("#7CC36B");

        /// <summary>Màu quả theo loại (chỉ số = CropKind).</summary>
        public static readonly Color[] FruitColors = { Prim.Hex("#E8453C"), Prim.Hex("#F29A2E"), Prim.Hex("#4A5FC1"), Prim.Hex("#F28C28") };

        private FarmService _farm;
        private GardenLayout _layout;
        private Func<PetController> _pet;
        private readonly List<PlotView> _plots = new List<PlotView>();
        private Transform _basket, _basketFruit;
        private int _basketShown = -1;
        private float _refreshIn;
        private Trip _trip;
        private Vector3 _tripStand;
        private CropKind _tripCrop;
        private DishKind _tripDish;
        private float _tripLeft;
        private KitchenService _kitchen;
        private Transform _pot;

        /// <summary>Gió lúc này 0..1 (GardenScene gắn từ GardenScenery.Wind): cây rau lắc lư theo gió.</summary>
        public Func<float> Wind { get; set; }

        /// <summary>
        /// Bạn chạm luống khô: nhờ bé ngậm lá sen ra ao lấy nước tưới luống này (GardenScene gắn qua GardenHabits). false = bé đang ngủ / bận:
        /// bạn tự tưới như cũ.
        /// </summary>
        public Func<int, bool> AskPetWater { get; set; }

        /// <summary>Bạn chạm bắt sâu (GardenScene: bé nhìn theo, không ghi nếp cho bé).</summary>
        public Action<int> PestPicked { get; set; }

        /// <summary>Mở quầy hạt giống (SceneFlow đặt qua GardenScene).</summary>
        public Action OpenSeedShop { get; set; }

        public bool Paused { get; set; }

        /// <summary>Bếp nhỏ (Phase 13.4, GardenScene gắn): nấu 2 quả thành 1 món, cho bé ăn món trong hộp. null = chưa có bếp.</summary>
        public KitchenService Kitchen
        {
            get => _kitchen;
            set
            {
                _kitchen = value;
                if (_pot != null) _pot.gameObject.SetActive(value != null);
            }
        }

        /// <summary>Món khoái của bé nếu bạn đã biết (hộp món đánh dấu ♥). GardenScene gắn; null = chưa biết.</summary>
        public Func<DishKind?> FavoriteDish { get; set; }

        /// <summary>Dựng luống + giỏ (gọi TRƯỚC khi nướng NavMesh: collider nằm trong nhóm vật cản `obstacles`).</summary>
        public static FarmView Build(Transform parent, Transform obstacles, GardenLayout layout, FarmService farm, Func<PetController> pet)
        {
            var go = new GameObject("Farm");
            go.transform.SetParent(parent, false);
            FarmView v = go.AddComponent<FarmView>();
            v._farm = farm;
            v._layout = layout;
            v._pet = pet;
            // luống đất không chặn đường (16/12): bé đi giữa các luống, cây rau ngả ra khi bé đi qua
            if (layout.FarmPlots.Count > 0) v.BuildTilledGround(layout);
            for (int i = 0; i < layout.FarmPlots.Count && i < farm.PlotCount; i++) v._plots.Add(v.BuildPlot(go.transform, i, layout.FarmPlots[i].ToGarden()));
            v.BuildBasket(obstacles, layout.FarmBasket.ToGarden());
            v.Refresh(true);
            return v;
        }

        // ------------------------------------------------------------------ dựng hình

        /// <summary>Điểm trên sống luống i, u = 0 (đầu trái) .. 1 (đầu phải), toạ độ trong luống. Luống võng nhẹ về phía camera ở giữa.</summary>
        public static Vector3 RowLocal(float u)
        {
            float x = (u - 0.5f) * RowLength;
            float k = 2f * u - 1f;
            return new Vector3(x, 0f, -Bow * (1f - k * k));
        }

        public int RowCount => _plots.Count;

        /// <summary>Điểm trên luống i (thế giới), u 0..1 dọc luống.</summary>
        public Vector3 RowPoint(int i, float u) => i >= 0 && i < _plots.Count ? _plots[i].Root.TransformPoint(RowLocal(Mathf.Clamp01(u))) : transform.position;

        /// <summary>Chỗ bé đứng chăm luống i: sau luống (phía xa camera) ở đoạn u, mặt nhìn về luống / camera.</summary>
        public Vector3 RowStand(int i, float u = 0.5f) => RowPoint(i, u) + new Vector3(0f, 0f, RowWidth * 0.5f + 0.32f);

        /// <summary>Con sâu đang ở đâu trên luống i (thế giới). null = không có sâu.</summary>
        public Vector3? PestAt(int i)
        {
            if (i < 0 || i >= _plots.Count || !_plots[i].HasPest || _plots[i].Pest == null) return null;
            return _plots[i].Pest.position;
        }

        /// <summary>
        /// Quanh luống (17/12, Dat: "vườn cây hơi xấu, không giống thật"): nền đất do địa hình tô (GroundKind.Soil), ở đây chỉ rải vài cục đất
        /// vỡ + sỏi nhỏ ở rãnh giữa các luống, không còn 2 đĩa đất phẳng.
        /// </summary>
        private void BuildTilledGround(GardenLayout layout)
        {
            Transform g = Prim.Group(transform, "TilledGround", Vector3.zero);
            for (int i = 0; i < layout.FarmPlots.Count; i++)
            {
                Vector3 row = layout.FarmPlots[i].ToGarden();
                for (int k = 0; k < 7; k++)
                {
                    float h = Hash(i * 31 + k);
                    float u = (k + 0.5f + (h - 0.5f) * 0.6f) / 7f;
                    Vector3 at = row + RowLocal(u) + new Vector3(0f, 0.01f, (k % 2 == 0 ? -1f : 1f) * (RowWidth * 0.5f + 0.16f + h * 0.08f));
                    at.y = row.y + 0.012f;
                    bool pebble = k % 3 == 2;
                    Prim.Make(PrimitiveType.Sphere, g, at, (pebble ? new Vector3(0.07f, 0.035f, 0.055f) : new Vector3(0.09f, 0.045f, 0.075f)) * (0.8f + 0.5f * h),
                              pebble ? Prim.Hex("#A39C90") : Prim.Hex("#6E4A31"), smoothness: pebble ? 0.2f : 0.04f, rotation: Quaternion.Euler(h * 20f, k * 53f, 0f));
                }
            }
        }

        private static float Hash(int n)
        {
            float x = Mathf.Sin(n * 12.9898f + 78.233f) * 43758.5453f;
            return x - Mathf.Floor(x);
        }

        /// <summary>Luống to, dễ chạm (17/12): vùng chạm phủ cả rãnh hai bên luống, cao hơn ngọn cây.</summary>
        private const float TapDepth = 0.9f;

        private PlotView BuildPlot(Transform parent, int index, Vector3 at)
        {
            Transform root = Prim.Group(parent, "FarmRow" + index, at);
            var col = root.gameObject.AddComponent<BoxCollider>();   // chỉ để chạm (trigger): bé đi qua được
            col.isTrigger = true;
            col.size = new Vector3(RowLength + 0.6f, 0.8f, TapDepth + Bow);
            col.center = new Vector3(0f, 0.4f, -Bow * 0.5f);
            root.gameObject.AddComponent<FarmHandle>().Plot = index;
            var pv = new PlotView { Root = root };
            BuildRowMound(root, pv, index);
            pv.Crop = Prim.Group(root, "Crop", new Vector3(0f, CropY, 0f));
            pv.Sparkle = Prim.Group(root, "Sparkle", new Vector3(0f, 0.95f, -Bow));
            Prim.Make(PrimitiveType.Cube, pv.Sparkle, Vector3.zero, new Vector3(0.12f, 0.12f, 0.025f), Prim.Hex("#FFE066"), smoothness: 0.8f,
                      rotation: Quaternion.Euler(0f, 0f, 45f));
            Prim.Make(PrimitiveType.Cube, pv.Sparkle, Vector3.zero, new Vector3(0.07f, 0.07f, 0.03f), Color.white, smoothness: 0.9f);
            pv.Sparkle.gameObject.SetActive(false);
            pv.Pest = BuildPest(root);
            pv.Pest.gameObject.SetActive(false);
            return pv;
        }

        /// <summary>Vùng luống chứa điểm trên mặt đất (router dùng khi tia chạm trúng đất ở rãnh / mép luống). null = không có luống.</summary>
        public FarmHandle PlotAt(Vector3 world)
        {
            FarmHandle best = null;
            float bestD = float.MaxValue;
            foreach (PlotView pv in _plots)
            {
                Vector3 local = pv.Root.InverseTransformPoint(world);
                if (Mathf.Abs(local.x) > RowLength * 0.5f + 0.3f) continue;
                float u = Mathf.Clamp01(local.x / RowLength + 0.5f);
                float dz = Mathf.Abs(local.z - RowLocal(u).z);
                if (dz < TapDepth * 0.5f && dz < bestD)
                {
                    bestD = dz;
                    best = pv.Root.GetComponent<FarmHandle>();
                }
            }
            return best;
        }

        /// <summary>Chiều cao gốc cây (nhóm Crop) so với chân luống.</summary>
        private const float CropY = 0.14f;

        /// <summary>Luống cao bấy nhiêu ở giữa, 2 đầu thoải dần về đất.</summary>
        private const float MoundHeight = 0.16f;

        /// <summary>Model luống: mặt đất ở giữa bằng bấy nhiêu phần chiều cao model; bề ngang luống (m).</summary>
        private const float BedTop = 0.655f, BedWidth = 0.8f;

        private static float EndTaper(float u) => Mathf.Pow(Mathf.Clamp01(Mathf.Sin(u * Mathf.PI) * 1.6f), 0.55f);

        /// <summary>Độ cao mặt luống tại u (dọc luống) và s (-1 mép gần .. 1 mép xa), có rãnh gieo nông giữa sống luống.</summary>
        public static float MoundTop(float u, float s = 0f)
        {
            if (BedModel)   // model luống: mặt đất giữa luống ở 0,655 chiều cao model (đo bằng tia), 2 đầu thấp hơn chút (0,61)
            {
                float k = 2f * u - 1f;
                return MoundHeight * (1f - 0.07f * k * k);
            }
            float a = Mathf.Abs(s);
            float side = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 1f, a));   // mặt luống phẳng, 2 sườn dốc
            float groove = 0.012f * Mathf.Exp(-a * a * 60f);
            return MoundHeight * EndTaper(u) * side - groove * EndTaper(u);
        }

        /// <summary>
        /// Sống luống (17/12): một khối đất liền mặt phẳng, sườn dốc, 2 đầu bo tròn, mép chìm xuống đất — thay 11 cục đất tròn nối nhau.
        /// Mặt đất có cục đất nhỏ lổn nhổn; màu khô / ướt đổi qua pv.Soil như cũ.
        /// </summary>
        private static void BuildRowMound(Transform root, PlotView pv, int index)
        {
            // 18/12: có model luống thì gắn model (thẳng, dài hơn luống 0,2 m), giãn cho mặt đất giữa luống đúng cao MoundHeight
            var bed = Prim.Group(root, "Bed", Vector3.zero);
            if (PropModels.Mount("FarmBed", bed, index) is PropMount bm && bm.Size.x > 0.01f && bm.Size.y > 0.01f && bm.Size.z > 0.01f)
            {
                bed.localScale = new Vector3((RowLength + 0.2f) / bm.Size.x, MoundHeight / BedTop / bm.Size.y, BedWidth / bm.Size.z);
                bed.localPosition = new Vector3(-(bm.Min.x + bm.Max.x) * 0.5f * bed.localScale.x, -0.01f, -(bm.Min.z + bm.Max.z) * 0.5f * bed.localScale.z);
                pv.Bed = bm.Model;
                return;
            }
            Destroy(bed.gameObject);
            const int Along = 40, Across = 14;
            float half = RowWidth * 0.5f + 0.13f;
            var verts = new Vector3[(Along + 1) * (Across + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new int[Along * Across * 6];
            for (int i = 0; i <= Along; i++)
            {
                float u = i / (float)Along;
                Vector3 c = RowLocal(u);
                Vector3 t = RowLocal(Mathf.Min(1f, u + 0.01f)) - RowLocal(Mathf.Max(0f, u - 0.01f));
                Vector3 n = new Vector3(-t.z, 0f, t.x).normalized;   // vuông góc dọc luống, hướng ra xa camera
                float w = half * (0.55f + 0.45f * EndTaper(u));
                for (int j = 0; j <= Across; j++)
                {
                    float s = j / (float)Across * 2f - 1f;
                    float clod = (Hash(index * 977 + i * 31 + j) - 0.5f) * 0.018f * (1f - Mathf.Abs(s)) * EndTaper(u);
                    float y = MoundTop(u, s) + clod;
                    if (Mathf.Abs(s) > 0.97f || i == 0 || i == Along) y = -0.02f;   // mép chìm xuống đất cho liền với nền
                    float edge = 1f + 0.06f * (Hash(index * 131 + i) - 0.5f);
                    verts[i * (Across + 1) + j] = c + n * (s * w * edge) + Vector3.up * y;
                    uvs[i * (Across + 1) + j] = new Vector2(u * 6f, (s + 1f) * 0.5f);
                }
            }
            int q = 0;
            for (int i = 0; i < Along; i++)
                for (int j = 0; j < Across; j++)
                {
                    int a = i * (Across + 1) + j, b = a + Across + 1;
                    tris[q++] = a; tris[q++] = a + 1; tris[q++] = b;
                    tris[q++] = b; tris[q++] = a + 1; tris[q++] = b + 1;
                }
            var mesh = new Mesh { name = "FarmRowMound" + index, vertices = verts, uv = uvs, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject("Soil");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = MaterialFactory.Lit(DrySoil, 0.05f);
            pv.Soil.Add(r);
            // vài cục đất to hơn nằm trên sườn luống (cùng màu đất, đổi ướt / khô theo luống)
            for (int k = 0; k < 6; k++)
            {
                float h = Hash(index * 53 + k);
                float u = 0.1f + 0.8f * (k + h * 0.7f) / 6f;
                float s = (k % 2 == 0 ? -1f : 1f) * (0.62f + 0.15f * h);
                Vector3 c = RowLocal(u);
                Vector3 at = c + new Vector3(0f, MoundTop(u, s) * 0.85f, s * half * 0.9f);
                pv.Soil.Add(Prim.Make(PrimitiveType.Sphere, root, at, new Vector3(0.07f, 0.04f, 0.06f) * (0.8f + 0.5f * h), DrySoil, smoothness: 0.05f,
                                      rotation: Quaternion.Euler(0f, k * 61f, s * 20f), name: "Clod").GetComponent<Renderer>());
            }
        }

        /// <summary>Con sâu xanh: 5 đốt tròn + đầu có 2 râu, nằm trên lá (bò dọc luống, uốn mình).</summary>
        private static Transform BuildPest(Transform root)
        {
            Transform t = Prim.Group(root, "Pest", Vector3.zero);
            for (int k = 0; k < 5; k++)
                Prim.Make(PrimitiveType.Sphere, t, new Vector3(-k * 0.035f, 0.025f, 0f), Vector3.one * (0.05f - k * 0.004f),
                          k % 2 == 0 ? Prim.Hex("#8BCF3F") : Prim.Hex("#7AB935"), smoothness: 0.55f, name: "Seg" + k);
            Prim.Make(PrimitiveType.Sphere, t, new Vector3(0.035f, 0.035f, 0f), Vector3.one * 0.052f, Prim.Hex("#A6DB55"), smoothness: 0.6f, name: "Head");
            foreach (float s in new[] { -1f, 1f })
            {
                Prim.Make(PrimitiveType.Sphere, t, new Vector3(0.055f, 0.045f, 0.014f * s), Vector3.one * 0.012f, Prim.Hex("#1E1E1E"), smoothness: 0.9f);
                Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0.05f, 0.075f, 0.012f * s), new Vector3(0.004f, 0.02f, 0.004f), Prim.Hex("#4E7A1E"),
                          rotation: Quaternion.Euler(20f * s, 0f, -25f));
            }
            return t;
        }

        private void BuildBasket(Transform obstacles, Vector3 at)
        {
            _basket = Prim.Group(obstacles, "FruitBasket", at);
            var col = _basket.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(0.7f, 0.6f, 0.7f);
            col.center = new Vector3(0f, 0.3f, 0f);
            _basket.gameObject.AddComponent<FarmHandle>().Plot = -1;
            float fruitY = 0.3f;
            if (PropModels.Mount("Prop_FruitBasket", _basket) is PropMount bm) fruitY = bm.Height * 0.6f;   // model ngoài: quả bày trên miệng giỏ
            else BuildBasketShape(_basket);
            _basketFruit = Prim.Group(_basket, "Fruit", new Vector3(0f, fruitY, 0f));
            // nồi nhỏ cạnh giỏ (Phase 13.4): chỗ nấu món, nấu xong khói thơm bốc lên
            _pot = Prim.Group(_basket, "Pot", new Vector3(-0.48f, 0f, 0.32f));
            if (PropModels.Mount("Prop_CookPot", _pot) == null) BuildPotShape(_pot);
            _pot.gameObject.SetActive(false);
        }

        private static void BuildBasketShape(Transform b)
        {
            Prim.Make(PrimitiveType.Cylinder, b, new Vector3(0f, 0.14f, 0f), new Vector3(0.56f, 0.14f, 0.56f), Prim.Hex("#C08A4A"), smoothness: 0.1f);
            Prim.Make(PrimitiveType.Cylinder, b, new Vector3(0f, 0.285f, 0f), new Vector3(0.6f, 0.02f, 0.6f), Prim.Hex("#8A5A2B"));
            Prim.Make(PrimitiveType.Cube, b, new Vector3(0f, 0.5f, 0f), new Vector3(0.5f, 0.03f, 0.03f), Prim.Hex("#8A5A2B"));   // quai
            foreach (float s in new[] { -1f, 1f })
                Prim.Make(PrimitiveType.Cube, b, new Vector3(0.25f * s, 0.4f, 0f), new Vector3(0.03f, 0.22f, 0.03f), Prim.Hex("#8A5A2B"));
        }

        private static void BuildPotShape(Transform pot)
        {
            Color iron = Prim.Hex("#4A4E57");
            Prim.Make(PrimitiveType.Cylinder, pot, new Vector3(0f, 0.11f, 0f), new Vector3(0.3f, 0.1f, 0.3f), iron, smoothness: 0.45f);
            Prim.Make(PrimitiveType.Cylinder, pot, new Vector3(0f, 0.215f, 0f), new Vector3(0.32f, 0.012f, 0.32f), Prim.Hex("#5A5F69"), smoothness: 0.5f);
            Prim.Make(PrimitiveType.Sphere, pot, new Vector3(0f, 0.245f, 0f), new Vector3(0.06f, 0.04f, 0.06f), Prim.Hex("#C9A35A"), smoothness: 0.6f);
            foreach (float s in new[] { -1f, 1f })   // 2 quai nồi
                Prim.Make(PrimitiveType.Cube, pot, new Vector3(0.17f * s, 0.17f, 0f), new Vector3(0.05f, 0.025f, 0.06f), iron);
        }

        /// <summary>Dựng lại cây của 1 luống theo loại + giai đoạn (3 cây / luống, bí ngô 2 quả to).</summary>
        private static void BuildCrop(PlotView pv, CropKind kind, PlotStage stage)
        {
            Transform crop = pv.Crop;
            for (int i = crop.childCount - 1; i >= 0; i--) Destroy(crop.GetChild(i).gameObject);
            pv.Plants.Clear();
            pv.Phase.Clear();
            if (stage == PlotStage.Empty) return;
            bool pumpkin = kind == CropKind.Pumpkin;
            int n = pumpkin ? 3 : 6;   // cây trồng dọc sống luống
            for (int j = 0; j < n; j++)
            {
                float u = (j + 0.5f) / n;
                Transform p = Prim.Group(crop, "Plant", RowLocal(u) + new Vector3(0f, MoundTop(u) - CropY, 0f));
                p.localRotation = Quaternion.Euler(0f, j * 67f, 0f);
                pv.Plants.Add(p);
                pv.Phase.Add(j * 1.37f + u * 2f);
                string slot = CropModel(kind, stage);   // 18/12: model cây theo giai đoạn, không có file thì dựng bằng code như cũ
                if (slot != null && PropModels.Mount(slot, p, j) != null)
                {
                    p.localPosition += new Vector3(0f, -0.02f, 0f);   // chân cây lún nhẹ vào đất
                    continue;
                }
                switch (stage)
                {
                    case PlotStage.Seeded:   // hốc vừa gieo: vệt đất ẩm sẫm màu + 2 hạt nhú trên mặt
                        Prim.Make(PrimitiveType.Sphere, p, Vector3.zero, new Vector3(0.16f, 0.022f, 0.13f), Prim.Hex("#5E3B28"), smoothness: 0.25f);
                        Prim.Make(PrimitiveType.Sphere, p, new Vector3(0.025f, 0.012f, 0.01f), new Vector3(0.025f, 0.015f, 0.018f), Prim.Hex("#D9C79A"), smoothness: 0.4f);
                        Prim.Make(PrimitiveType.Sphere, p, new Vector3(-0.02f, 0.01f, -0.015f), new Vector3(0.022f, 0.013f, 0.016f), Prim.Hex("#D9C79A"), smoothness: 0.4f);
                        break;
                    case PlotStage.Sprout:   // mầm 2 lá
                        Prim.Make(PrimitiveType.Cylinder, p, new Vector3(0f, 0.05f, 0f), new Vector3(0.02f, 0.05f, 0.02f), LeafLight);
                        Prim.Make(PrimitiveType.Sphere, p, new Vector3(-0.05f, 0.1f, 0f), new Vector3(0.1f, 0.025f, 0.06f), LeafLight,
                                  rotation: Quaternion.Euler(0f, 0f, 25f));
                        Prim.Make(PrimitiveType.Sphere, p, new Vector3(0.05f, 0.1f, 0f), new Vector3(0.1f, 0.025f, 0.06f), LeafLight,
                                  rotation: Quaternion.Euler(0f, 0f, -25f));
                        break;
                    default:   // đang lớn / chín: lá xum xuê (+ quả khi chín)
                        BuildLeaves(p, kind);
                        if (stage == PlotStage.Ripe) BuildFruit(p, kind);
                        break;
                }
            }
        }

        /// <summary>Ô model cây theo loại + giai đoạn: hạt vừa gieo / mầm dùng chung, đang lớn / chín theo loại.</summary>
        public static string CropModel(CropKind kind, PlotStage stage)
        {
            switch (stage)
            {
                case PlotStage.Seeded: return "Crop_Seeds";
                case PlotStage.Sprout: return "Crop_Sprout";
                case PlotStage.Growing: return "Crop_" + kind;
                case PlotStage.Ripe: return "Crop_" + kind + "_Ripe";
                default: return null;
            }
        }

        /// <summary>Lá theo loại cây (17/12: nhiều lá nhỏ chồng nhau, 2 sắc xanh, thay 1 khối tròn).</summary>
        private static void BuildLeaves(Transform p, CropKind kind)
        {
            switch (kind)
            {
                case CropKind.Carrot:   // lá cà rốt: chùm cọng mảnh xoè ra, đầu cọng có lá xẻ
                    for (int k = 0; k < 6; k++)
                    {
                        float a = k * 60f;
                        float tilt = 18f + (k % 3) * 9f;
                        var rot = Quaternion.Euler(0f, a, tilt);
                        Prim.Make(PrimitiveType.Cylinder, p, rot * new Vector3(0f, 0.09f, 0f), new Vector3(0.012f, 0.09f, 0.012f), Prim.Hex("#4E8F3A"), rotation: rot);
                        Prim.Make(PrimitiveType.Sphere, p, rot * new Vector3(0f, 0.19f, 0f), new Vector3(0.07f, 0.09f, 0.03f), k % 2 == 0 ? Leaf : LeafLight,
                                  smoothness: 0.15f, rotation: rot);
                    }
                    break;
                case CropKind.Blueberry:   // bụi nhỏ: 5 chùm lá chồng nhau, thân gỗ ngắn
                    Prim.Make(PrimitiveType.Cylinder, p, new Vector3(0f, 0.05f, 0f), new Vector3(0.025f, 0.05f, 0.025f), Prim.Hex("#6B4A32"));
                    for (int k = 0; k < 5; k++)
                    {
                        float a = k * 1.26f;
                        float r = k == 4 ? 0f : 0.08f;
                        Prim.Make(PrimitiveType.Sphere, p, new Vector3(Mathf.Cos(a) * r, 0.15f + (k == 4 ? 0.06f : 0f), Mathf.Sin(a) * r), new Vector3(0.15f, 0.12f, 0.14f),
                                  k % 2 == 0 ? Prim.Hex("#3F7F3A") : Prim.Hex("#55964A"), smoothness: 0.12f, rotation: Quaternion.Euler(0f, k * 47f, 0f));
                    }
                    break;
                case CropKind.Pumpkin:   // dây bí: lá to bè ra sát đất + đoạn dây bò
                    for (int k = 0; k < 4; k++)
                    {
                        float a = k * 1.57f + 0.4f;
                        Prim.Make(PrimitiveType.Sphere, p, new Vector3(Mathf.Cos(a) * 0.17f, 0.05f, Mathf.Sin(a) * 0.13f), new Vector3(0.2f, 0.035f, 0.17f),
                                  k % 2 == 0 ? Leaf : Prim.Hex("#4C9443"), smoothness: 0.15f, rotation: Quaternion.Euler(8f, a * 57f, 0f));
                    }
                    Prim.Make(PrimitiveType.Cylinder, p, new Vector3(0.12f, 0.03f, 0f), new Vector3(0.015f, 0.14f, 0.015f), Prim.Hex("#6E9E3A"),
                              rotation: Quaternion.Euler(0f, 0f, 90f));
                    break;
                default:   // dâu tây: 5 lá thấp xoè quanh gốc, có cuống
                    for (int k = 0; k < 5; k++)
                    {
                        float a = k * 1.26f;
                        Prim.Make(PrimitiveType.Sphere, p, new Vector3(Mathf.Cos(a) * 0.075f, 0.07f, Mathf.Sin(a) * 0.075f), new Vector3(0.11f, 0.028f, 0.08f),
                                  k % 2 == 0 ? Leaf : LeafLight, smoothness: 0.2f, rotation: Quaternion.Euler(0f, -a * 57f, 12f));
                    }
                    break;
            }
        }

        private static void BuildFruit(Transform p, CropKind kind)
        {
            Color c = FruitColors[(int)kind];
            switch (kind)
            {
                case CropKind.Carrot:   // đầu cà rốt cam nhô khỏi đất
                    Prim.Make(PrimitiveType.Cylinder, p, new Vector3(0f, 0.03f, 0f), new Vector3(0.1f, 0.04f, 0.1f), c, smoothness: 0.3f);
                    break;
                case CropKind.Blueberry:   // chùm quả xanh tím trên bụi
                    for (int k = 0; k < 6; k++)
                    {
                        float a = k * 1.05f;
                        Prim.Make(PrimitiveType.Sphere, p, new Vector3(Mathf.Cos(a) * 0.155f, 0.14f + (k % 2) * 0.07f, Mathf.Sin(a) * 0.15f), Vector3.one * 0.048f,
                                  c, smoothness: 0.5f);
                    }
                    break;
                case CropKind.Pumpkin:   // quả bí to có múi
                    Prim.Make(PrimitiveType.Sphere, p, new Vector3(0f, 0.13f, 0f), new Vector3(0.36f, 0.26f, 0.36f), c, smoothness: 0.35f);
                    Prim.Make(PrimitiveType.Sphere, p, new Vector3(0f, 0.13f, 0f), new Vector3(0.24f, 0.27f, 0.38f), Prim.Hex("#E07A1F"), smoothness: 0.35f);
                    Prim.Make(PrimitiveType.Cylinder, p, new Vector3(0f, 0.28f, 0f), new Vector3(0.03f, 0.04f, 0.03f), Prim.Hex("#6B8E23"));
                    break;
                default:   // dâu tây đỏ treo quanh gốc
                    for (int k = 0; k < 3; k++)
                    {
                        float a = k * 2.1f + 1f;
                        var at = new Vector3(Mathf.Cos(a) * 0.1f, 0.05f, Mathf.Sin(a) * 0.1f);
                        Prim.Make(PrimitiveType.Sphere, p, at, new Vector3(0.07f, 0.085f, 0.07f), c, smoothness: 0.6f);
                        Prim.Make(PrimitiveType.Sphere, p, at + new Vector3(0f, 0.045f, 0f), new Vector3(0.06f, 0.015f, 0.06f), Leaf);   // đài lá xanh trên quả
                    }
                    break;
            }
        }

        /// <summary>Quả trong giỏ: tối đa 9 quả bày trên miệng giỏ, theo loại đang có.</summary>
        private void BuildBasketFruit()
        {
            for (int i = _basketFruit.childCount - 1; i >= 0; i--) Destroy(_basketFruit.GetChild(i).gameObject);
            int shown = 0;
            foreach (CropKind k in FarmService.Kinds)
            {
                int n = Mathf.Min(_farm.InBasket(k), 3);
                for (int j = 0; j < n && shown < 9; j++, shown++)
                {
                    float a = shown * 2.4f, r = 0.07f + (shown % 3) * 0.06f;
                    float size = k == CropKind.Pumpkin ? 0.16f : k == CropKind.Blueberry ? 0.07f : 0.1f;
                    var at = new Vector3(Mathf.Cos(a) * r, 0.02f + (shown / 5) * 0.04f, Mathf.Sin(a) * r);
                    Transform holder = Prim.Group(_basketFruit, "Fruit" + shown, at);
                    holder.localRotation = Quaternion.Euler(0f, shown * 47f, 0f);
                    if (PropModels.Mount(PropCatalog.CropSlot(k), holder, shown) == null)   // model quả ngoài (Prop_Strawberry...) nếu có
                        Prim.Make(PrimitiveType.Sphere, holder, Vector3.zero, Vector3.one * size, FruitColors[(int)k], smoothness: 0.5f);
                }
            }
        }

        // ------------------------------------------------------------------ cập nhật

        private void Update()
        {
            float dt = Time.deltaTime;
            _refreshIn -= dt;
            if (_refreshIn <= 0f)
            {
                _refreshIn = 0.5f;
                Refresh(false);
            }
            float t = Time.time;
            Sway(t, dt);
            foreach (PlotView pv in _plots)
            {
                if (pv.HasPest) Crawl(pv, t, dt);
                if (!pv.Sparkle.gameObject.activeSelf) continue;
                pv.Sparkle.localRotation = Quaternion.Euler(0f, t * 90f, 0f);
                pv.Sparkle.localPosition = new Vector3(0f, 0.95f + Mathf.Sin(t * 2.4f) * 0.05f, -Bow);
            }
            UpdateTrip(dt);
        }

        /// <summary>Cây rau lắc lư theo gió (gió mạnh lắc nhiều), bé đi ngang qua thì cây ngả ra hai bên rồi bật lại.</summary>
        private void Sway(float t, float dt)
        {
            if (Paused) return;
            float wind = Mathf.Clamp01(Wind?.Invoke() ?? 0.3f);
            PetController pet = _pet?.Invoke();
            Vector3 petPos = pet != null ? pet.transform.position : new Vector3(1e4f, 0f, 1e4f);
            float amp = 2.5f + 9f * wind;
            foreach (PlotView pv in _plots)
            {
                if (pv.Plants.Count == 0) continue;
                float stage = pv.Stage == PlotStage.Seeded ? 0f : pv.Stage == PlotStage.Sprout ? 0.6f : 1f;
                bool near = (Flat(petPos) - Flat(pv.Root.position)).sqrMagnitude < 4f;
                for (int j = 0; j < pv.Plants.Count; j++)
                {
                    Transform p = pv.Plants[j];
                    float ph = pv.Phase[j];
                    float a = amp * stage * (Mathf.Sin(t * (1.3f + 0.9f * wind) + ph) * 0.7f + Mathf.Sin(t * 3.1f + ph * 1.7f) * 0.3f);
                    float bx = 0f, bz = a + 4f * wind * stage;   // gió thổi theo trục X: cây ngả quanh trục Z
                    if (near)
                    {
                        Vector3 d = Flat(p.position - petPos);
                        float m = d.magnitude;
                        if (m < 0.45f && m > 1e-3f)
                        {
                            float push = (1f - m / 0.45f) * 28f * stage;   // bé chen qua: cây ngả ra xa bé
                            bz -= d.x / m * push;
                            bx += d.z / m * push;
                        }
                    }
                    Quaternion want = Quaternion.Euler(bx, p.localEulerAngles.y, bz);
                    p.localRotation = Quaternion.Slerp(p.localRotation, want, 1f - Mathf.Exp(-dt * 8f));
                }
            }
        }

        /// <summary>Sâu bò dọc luống, uốn mình từng nhịp; bị bắt thì bẹp lại rồi biến mất.</summary>
        private void Crawl(PlotView pv, float t, float dt)
        {
            float inch = Mathf.Max(0f, Mathf.Sin(t * 5f));
            pv.PestU += pv.PestDir * dt * 0.025f * inch;
            if (pv.PestU > 0.9f) pv.PestDir = -1f;
            else if (pv.PestU < 0.1f) pv.PestDir = 1f;
            Vector3 at = RowLocal(pv.PestU) + new Vector3(0f, 0.17f, 0.04f);
            pv.Pest.localPosition = at;
            pv.Pest.localRotation = Quaternion.Euler(0f, pv.PestDir > 0f ? 0f : 180f, 0f);
            for (int k = 0; k < pv.Pest.childCount && k < 5; k++)
            {
                Transform seg = pv.Pest.GetChild(k);
                Vector3 lp = seg.localPosition;
                lp.y = 0.025f + 0.022f * inch * Mathf.Sin((k + 0.5f) / 5f * Mathf.PI);
                seg.localPosition = lp;
            }
        }

        /// <summary>Lá con bay lên từ luống (mầm nhú, gieo hạt, bắt sâu).</summary>
        private void LeafPuff(int plot, int count, Color c)
        {
            if (plot < 0 || plot >= _plots.Count) return;
            for (int k = 0; k < count; k++)
            {
                Vector3 from = RowPoint(plot, (k + 0.5f) / count) + Vector3.up * 0.2f;
                FlyingFruit.Launch(transform, from, from + new Vector3(UnityEngine.Random.Range(-0.3f, 0.3f), 0.45f, UnityEngine.Random.Range(-0.2f, 0.2f)), c, k * 0.04f);
            }
        }

        /// <summary>Gieo hạt: hạt rơi thành vòng cung xuống dọc sống luống + đất bung nhẹ.</summary>
        private void SowFx(int plot)
        {
            for (int k = 0; k < 8; k++)
            {
                float u = (k + 0.5f) / 8f;
                Vector3 to = RowPoint(plot, u) + Vector3.up * 0.15f;
                Vector3 from = RowPoint(plot, 0.5f) + new Vector3(0f, 1.1f, 0.5f);
                FlyingFruit.Launch(transform, from, to, Prim.Hex("#C9A36A"), k * 0.07f);
            }
            LeafPuff(plot, 4, Prim.Hex("#6E4630"));
        }

        /// <summary>Nước từ lá sen rơi xuống luống (bé nghiêng lá): giọt nước rơi dọc luống. GardenHabits gọi khi bé đổ nước.</summary>
        public void PourFx(int plot, Vector3 from)
        {
            if (plot < 0 || plot >= _plots.Count) return;
            for (int k = 0; k < 10; k++)
            {
                float u = 0.15f + 0.7f * (k / 9f);
                Vector3 to = RowPoint(plot, u) + Vector3.up * 0.12f;
                FlyingFruit.Launch(transform, from + new Vector3(UnityEngine.Random.Range(-0.06f, 0.06f), 0f, 0f), to, Prim.Hex("#8FD3FF"), k * 0.05f);
            }
        }

        /// <summary>Sâu bị bắt (bé vồ hoặc bạn nhặt): bẹp + lá bay.</summary>
        public void PestCaughtFx(int plot)
        {
            if (plot < 0 || plot >= _plots.Count) return;
            PlotView pv = _plots[plot];
            if (pv.Pest != null)
            {
                Vector3 at = pv.Pest.position;
                FlyingFruit.Launch(transform, at, at + new Vector3(0f, 0.5f, 0f), Prim.Hex("#8BCF3F"), 0f);
            }
            LeafPuff(plot, 3, Leaf);
            Sfx.Play(SoundId.Pop, 0.45f, 1.3f);
        }

        /// <summary>Đọc lại ngay (bé vừa tưới / bắt sâu).</summary>
        public void RefreshNow() => Refresh(false);

        /// <summary>Đọc lại vườn rau: luống nào đổi giai đoạn thì dựng lại cây (bật lên), đất ướt / khô, ngôi sao khi chín, quả trong giỏ.</summary>
        private void Refresh(bool first)
        {
            for (int i = 0; i < _plots.Count; i++)
            {
                PlotView pv = _plots[i];
                PlotStage stage = _farm.Stage(i);
                PlotState state = _farm.Plot(i);
                CropKind kind = state != null ? state.Crop : CropKind.Strawberry;
                if (stage != pv.Stage || (stage != PlotStage.Empty && kind != pv.Kind))
                {
                    bool grew = !first && stage > pv.Stage && stage != PlotStage.Empty;
                    pv.Stage = stage;
                    pv.Kind = kind;
                    BuildCrop(pv, kind, stage);
                    if (grew)
                    {
                        pv.Crop.gameObject.AddComponent<PopIn>();   // vừa lớn thêm 1 bậc: cây bật lên
                        if (stage != PlotStage.Seeded) Sfx.PlayVaried(stage == PlotStage.Ripe ? SoundId.Pop : SoundId.Sprout, 0.35f);
                        if (stage == PlotStage.Sprout) LeafPuff(i, 6, LeafLight);   // mầm nhú: lá non lấp lánh
                    }
                    pv.Sparkle.gameObject.SetActive(stage == PlotStage.Ripe);
                }
                if (stage == PlotStage.Growing && pv.Crop.GetComponent<PopIn>() == null)   // đang lớn: to dần theo tiến độ
                {
                    float s = Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(0.5f, 1f, _farm.Progress01(i)));
                    pv.Crop.localScale = Vector3.one * s;
                }
                else if (stage != PlotStage.Growing && pv.Crop.GetComponent<PopIn>() == null) pv.Crop.localScale = Vector3.one;
                bool pest = _farm.HasPest(i);
                if (pest != pv.HasPest)
                {
                    pv.HasPest = pest;
                    pv.Pest.gameObject.SetActive(pest);
                    if (pest) { pv.PestU = 0.2f + 0.6f * UnityEngine.Random.value; pv.Squash = 0f; }
                }
                bool wet = _farm.IsWet(i);
                if (wet != pv.Wet || first)
                {
                    pv.Wet = wet;
                    Material m = MaterialFactory.Lit(wet ? WetSoil : DrySoil, wet ? 0.35f : 0.05f);
                    foreach (Renderer r in pv.Soil) r.sharedMaterial = m;
                    if (pv.Bed != null) PropModels.Tint(pv.Bed, WetTint, whole: wet ? 1f : 0f);   // model luống: đất ướt sẫm lại
                }
            }
            int total = 0;
            foreach (CropKind k in FarmService.Kinds) total = total * 31 + _farm.InBasket(k);
            if (total != _basketShown)
            {
                _basketShown = total;
                BuildBasketFruit();
            }
        }

        // ------------------------------------------------------------------ chạm

        /// <summary>Chạm luống `plot` (0..) hoặc giỏ quả (-1).</summary>
        public void Tap(int plot)
        {
            if (Paused) return;
            if (plot < 0)
            {
                TapBasket();
                return;
            }
            if (plot >= _plots.Count) return;
            Sfx.Play(SoundId.UiTap, 0.35f);
            PlotState p = _farm.Plot(plot);
            if (p == null) return;
            if (!p.Planted)
            {
                AskPlant(plot);
                return;
            }
            CropDef def = _farm.Def(p.Crop);
            if (_farm.HasPest(plot))   // nhặt sâu trước
            {
                PestCaughtFx(plot);
                _farm.CatchPest(plot);
                PestPicked?.Invoke(plot);
                Refresh(false);
                GardenUi.Toast("Đã nhặt sâu ở luống " + (plot + 1) + " · " + def.Name + " lớn lại bình thường", 2.5f);
                return;
            }
            if (_farm.IsRipe(plot))
            {
                Harvest(plot, def);
                return;
            }
            if (_farm.IsWet(plot))
            {
                GardenUi.Toast(def.Name + " đang lớn · chín sau " + Span(_farm.TimeToRipe(plot)) + " · đất còn ẩm, khô rồi tưới tiếp nhé", 3f);
                return;
            }
            if (AskPetWater != null && AskPetWater(plot))   // bé ngậm lá sen ra ao múc nước về tưới
            {
                GardenUi.Toast("Bé chạy ra ao sen lấy nước tưới luống " + (plot + 1), 2.5f);
                return;
            }
            if (_farm.Water(plot) != FarmResult.Ok) return;
            Tend(plot);
            Sfx.Play(SoundId.Splash, 0.25f, 1.25f);
            Refresh(false);
            GardenUi.Toast("Đã tưới luống " + (plot + 1) + ": " + def.Name + " lớn nhanh gấp đôi trong " + _farm.Config.WaterHours.ToString("0.#") +
                           " giờ tới · chín sau " + Span(_farm.TimeToRipe(plot)), 3f);
        }

        private void AskPlant(int plot)
        {
            if (_farm.SeedTotal <= 0)
            {
                // Phase 1 gác quầy hàng: hạt mua ngay ở vườn rau (Features.SeedShop); tắt cả 2 thì chỉ còn nhặt hạt khi săn quái
                if (!Features.Shop && !Features.SeedShop)
                {
                    GardenUi.ShowChoice("Hết hạt giống", "Đi săn quái rừng để nhặt hạt, hoặc chờ quà của bé.", new[] { "Được rồi" }, null);
                    return;
                }
                GardenUi.ShowChoice("Hết hạt giống", (Features.Shop ? "Mua hạt ở quầy hàng (trước bên phải)" : "Mua hạt ngay ở đây") +
                                                     ", hoặc đi săn quái rừng để nhặt hạt.",
                                    new[] { "Mua hạt giống", "Thôi" }, i => { if (i == 0) OpenSeedShop?.Invoke(); });
                return;
            }
            var labels = new List<string>();
            var enabled = new List<bool>();
            var kinds = new List<CropKind>();
            foreach (CropKind k in FarmService.Kinds)
            {
                CropDef d = _farm.Def(k);
                int n = _farm.Seeds(k);
                labels.Add(n > 0 ? "Gieo " + d.Name + " · còn " + n + " hạt · chín sau " + GrowText(d, _farm.Config) + " · " + d.Effect
                                 : d.Name + " · hết hạt");
                enabled.Add(n > 0);
                kinds.Add(k);
            }
            bool canBuy = Features.Shop || Features.SeedShop;
            if (canBuy)
            {
                labels.Add("Mua thêm hạt giống...");
                enabled.Add(true);
            }
            labels.Add("Thôi");
            enabled.Add(true);
            GardenUi.ShowChoice("Luống " + (plot + 1) + " đang trống",
                                "Chọn hạt để gieo (gieo xong là tưới luôn). Tưới đều thì cây lớn nhanh gấp đôi.",
                                labels.ToArray(), i =>
                                {
                                    if (i < kinds.Count) Plant(plot, kinds[i]);
                                    else if (canBuy && i == kinds.Count) OpenSeedShop?.Invoke();
                                }, enabled.ToArray());
        }

        private void Plant(int plot, CropKind kind)
        {
            if (_farm.Plant(plot, kind) != FarmResult.Ok)
            {
                GardenUi.Toast("Chưa gieo được");
                return;
            }
            Tend(plot);
            SowFx(plot);
            Sfx.Play(SoundId.Dig, 0.45f);
            Refresh(false);
            CropDef d = _farm.Def(kind);
            GardenUi.Toast("Đã gieo " + d.Name + " ở luống " + (plot + 1) + " · chín sau " + Span(_farm.TimeToRipe(plot)) + " · đất khô thì chạm để tưới", 3.5f);
        }

        private void Harvest(int plot, CropDef def)
        {
            FarmResult r = _farm.Harvest(plot, out int count);
            if (r == FarmResult.BasketFull)
            {
                GardenUi.Toast("Giỏ đầy " + def.Name + " rồi, cho bé ăn bớt nhé (chạm giỏ cạnh chòi ăn)");
                return;
            }
            if (r != FarmResult.Ok) return;
            Vector3 from = _plots[plot].Root.position + Vector3.up * 0.3f;
            Vector3 into = _basket.position + Vector3.up * 0.4f;
            for (int i = 0; i < count; i++)
                if (PropFly.Launch(PropCatalog.CropSlot(def.Kind), transform, from, () => into, 0.8f, i * 0.12f, 1.6f) == null)   // model quả ngoài bay vào giỏ
                    FlyingFruit.Launch(transform, from, into, FruitColors[(int)def.Kind], i * 0.12f);
            Sfx.Play(SoundId.Pop, 0.45f);
            Sfx.Play(SoundId.Treasure, 0.35f, 1.1f);
            Refresh(false);
            PetController pet = _pet();
            if (pet != null && pet.IsFree && Vector3.Distance(pet.transform.position, _plots[plot].Root.position) < 10f) pet.Cheer(1);
            GardenUi.Toast("+" + count + " " + def.Name + " vào giỏ quả cạnh chòi ăn · chạm giỏ để cho bé ăn", 3f);
        }

        /// <summary>Bé đang thức thì chạy ra đứng sau luống (mặt nhìn về camera) cúi xuống chăm cây; đang ngủ thì để bé ngủ.</summary>
        private void Tend(int plot)
        {
            PetController pet = _pet();
            if (pet == null || pet.IsSleeping || plot >= _plots.Count) return;
            _trip = Trip.Tend;
            _tripStand = RowStand(plot);
            _tripLeft = 12f;
            pet.MoveTo(_tripStand);
        }

        private void TapBasket()
        {
            Sfx.Play(SoundId.UiTap, 0.35f);
            int dishes = _kitchen != null ? _kitchen.BoxTotal : 0;
            if (_farm.BasketTotal <= 0 && dishes <= 0)
            {
                GardenUi.Toast("Giỏ quả trống · hái quả ở vườn rau trước chòi ăn (chạm luống có ngôi sao lấp lánh)", 3f);
                return;
            }
            var labels = new List<string>();
            var enabled = new List<bool>();
            var actions = new List<Action>();
            foreach (CropKind k in FarmService.Kinds)
            {
                int n = _farm.InBasket(k);
                if (n <= 0) continue;
                CropDef d = _farm.Def(k);
                bool ok = _farm.CanEat(k, out string why);
                labels.Add(d.Name + " ×" + n + " · " + d.Effect + (ok ? "" : " (" + why + ")"));
                enabled.Add(ok);
                CropKind kind = k;
                actions.Add(() => StartEat(kind));
            }
            if (_kitchen != null)   // bếp nhỏ (Phase 13.4)
            {
                bool can = _kitchen.CanCookAny;
                labels.Add("Nấu món (2 quả → 1 món) · sổ công thức " + _kitchen.KnownCount + "/" + DishBook.Count + (can ? "" : " (cần 2 quả)"));
                enabled.Add(can);
                actions.Add(AskCookFirst);
                if (dishes > 0)
                {
                    labels.Add("Hộp món · " + dishes + " phần đã nấu");
                    enabled.Add(true);
                    actions.Add(ShowDishes);
                }
            }
            labels.Add("Thôi");
            enabled.Add(true);
            actions.Add(null);
            string body = _kitchen != null ? "Chọn quả cho bé ăn ngay, hoặc nấu 2 quả thành 1 món (no + vui hơn, mỗi bé có 1 món khoái)."
                                           : "Chọn quả cho bé ăn: bé sẽ chạy ra giỏ ăn ngay.";
            GardenUi.ShowChoice("Giỏ quả", body, labels.ToArray(), i => actions[i]?.Invoke(), enabled.ToArray());
        }

        // ------------------------------------------------------------------ bếp (Phase 13.4)

        /// <summary>Nấu món, bước 1: chọn quả thứ nhất.</summary>
        private void AskCookFirst()
        {
            var labels = new List<string>();
            var enabled = new List<bool>();
            var kinds = new List<CropKind>();
            foreach (CropKind k in FarmService.Kinds)
            {
                int n = _farm.InBasket(k);
                bool any = false;
                foreach (CropKind b in FarmService.Kinds)
                    if (_kitchen.CanCook(k, b, out _)) any = true;
                labels.Add(_farm.Def(k).Name + (n > 0 ? " ×" + n : " · hết"));
                enabled.Add(any);
                kinds.Add(k);
            }
            labels.Add("Thôi");
            enabled.Add(true);
            GardenUi.ShowChoice("Nấu món · quả thứ nhất", "Chọn 2 quả trong giỏ: cặp nào cũng ra 1 món. Thử đủ 10 món cho đầy sổ công thức nhé!",
                                labels.ToArray(), i =>
                                {
                                    if (i < kinds.Count) AskCookSecond(kinds[i]);
                                }, enabled.ToArray());
        }

        /// <summary>Nấu món, bước 2: chọn quả thứ hai (món chưa nấu bao giờ thì giấu tên: nấu mới biết).</summary>
        private void AskCookSecond(CropKind first)
        {
            var labels = new List<string>();
            var enabled = new List<bool>();
            var kinds = new List<CropKind>();
            foreach (CropKind k in FarmService.Kinds)
            {
                DishKind dish = DishBook.Of(first, k);
                bool ok = _kitchen.CanCook(first, k, out string why);
                string result = _kitchen.Known(dish) ? DishBook.Name(dish) : "món mới ???";
                labels.Add("+ " + _farm.Def(k).Name + " → " + result + (ok ? "" : " (" + why + ")"));
                enabled.Add(ok);
                kinds.Add(k);
            }
            labels.Add("Thôi");
            enabled.Add(true);
            GardenUi.ShowChoice("Nấu món · " + _farm.Def(first).Name + " với...", "Chọn quả thứ hai.", labels.ToArray(), i =>
            {
                if (i < kinds.Count) Cook(first, kinds[i]);
            }, enabled.ToArray());
        }

        private void Cook(CropKind a, CropKind b)
        {
            bool isNew = !_kitchen.Known(DishBook.Of(a, b));   // món lần đầu nấu: vào sổ công thức
            CookResult r = _kitchen.Cook(a, b, out DishKind dish);
            if (r != CookResult.Ok)
            {
                _kitchen.CanCook(a, b, out string why);
                GardenUi.Toast("Chưa nấu được: " + (why ?? "thiếu quả"));
                return;
            }
            Refresh(false);
            Sfx.Play(SoundId.Pop, 0.4f);
            Sfx.Play(SoundId.Chime, 0.45f, 1.1f);
            Vector3 top = (_pot != null && _pot.gameObject.activeSelf ? _pot.position : _basket.position) + Vector3.up * 0.3f;
            for (int i = 0; i < 4; i++) SteamPuff.Launch(transform, top, i * 0.18f);
            DishDef def = _kitchen.Def(dish);
            string head = isNew ? "Món mới: " + def.Name + "! Sổ công thức " + _kitchen.KnownCount + "/" + DishBook.Count
                                : "Nấu xong " + def.Name + "!";
            PetController pet = _pet();
            bool canServe = pet != null && _kitchen.CanServe(dish, out _);
            GardenUi.ShowChoice(head, def.Effect + " · món cất trong hộp (tối đa " + _kitchen.Config.MaxPerDish + " phần mỗi món).",
                                canServe ? new[] { "Cho bé ăn ngay", "Cất vào hộp" } : new[] { "Cất vào hộp" }, i =>
                                {
                                    if (canServe && i == 0) StartDish(dish);
                                });
        }

        /// <summary>Hộp món: các món đã nấu, chọn món cho bé ăn (♥ = món khoái của bé).</summary>
        private void ShowDishes()
        {
            var labels = new List<string>();
            var enabled = new List<bool>();
            var kinds = new List<DishKind>();
            DishKind? fav = FavoriteDish?.Invoke();
            foreach (DishKind d in KitchenService.Kinds)
            {
                int n = _kitchen.InBox(d);
                if (n <= 0) continue;
                DishDef def = _kitchen.Def(d);
                bool ok = _kitchen.CanServe(d, out string why);
                labels.Add((fav.HasValue && fav.Value == d ? "♥ " : "") + def.Name + " ×" + n + " · " + def.Effect + (ok ? "" : " (" + why + ")"));
                enabled.Add(ok);
                kinds.Add(d);
            }
            labels.Add("Thôi");
            enabled.Add(true);
            GardenUi.ShowChoice("Hộp món", "Chọn món cho bé ăn: bé chạy ra giỏ ăn ngay.", labels.ToArray(), i =>
            {
                if (i < kinds.Count) StartDish(kinds[i]);
            }, enabled.ToArray());
        }

        private void StartDish(DishKind dish)
        {
            PetController pet = _pet();
            bool can = _kitchen.CanServe(dish, out string why);
            if (pet == null || !can)
            {
                GardenUi.Toast("Bé chưa ăn được: " + (pet == null ? "chưa có bé" : why));
                return;
            }
            _trip = Trip.Dish;
            _tripDish = dish;
            _tripStand = _layout.FarmBasketStand.ToGarden();
            _tripLeft = 15f;
            pet.MoveTo(_tripStand);
        }

        private void StartEat(CropKind kind)
        {
            PetController pet = _pet();
            bool can = _farm.CanEat(kind, out string why);
            if (pet == null || !can)
            {
                GardenUi.Toast("Bé chưa ăn được: " + (pet == null ? "chưa có bé" : why));
                return;
            }
            _trip = Trip.Eat;
            _tripCrop = kind;
            _tripStand = _layout.FarmBasketStand.ToGarden();
            _tripLeft = 15f;
            pet.MoveTo(_tripStand);
        }

        /// <summary>Bé chạy tới chỗ đứng: tới nơi thì cúi chăm cây / ăn quả; bạn bảo bé đi chỗ khác thì thôi.</summary>
        private void UpdateTrip(float dt)
        {
            if (_trip == Trip.None) return;
            PetController pet = _pet();
            _tripLeft -= dt;
            if (pet == null || _tripLeft <= 0f)
            {
                _trip = Trip.None;
                return;
            }
            float d = Vector3.Distance(Flat(pet.transform.position), Flat(_tripStand));
            if (d > 0.9f && pet.IsGoingTo(_tripStand, 0.5f)) return;   // còn đang chạy tới
            Trip trip = _trip;
            _trip = Trip.None;
            if (d > 1.6f) return;   // bé được bảo đi chỗ khác
            if (trip == Trip.Tend)
            {
                pet.Avatar?.PlayEat();   // cúi xuống luống
                return;
            }
            if (trip == Trip.Dish)
            {
                ServeDish(pet);
                return;
            }
            if (pet.InMeal)
            {
                GardenUi.Toast("Bé đang ăn dở, chờ bé ăn xong nhé", 2f);
                return;
            }
            CareResult r = _farm.Eat(_tripCrop);
            CropDef def = _farm.Def(_tripCrop);
            if (r == CareResult.Ok)
            {
                // Dat 16/12: quả cắt miếng bày ra đĩa dưới đất, bé cắn từng miếng (bữa ăn từ từ)
                pet.ServeMeal(FoodKind.Fruit, MealSpot(pet), FruitColors[(int)_tripCrop]);
                Refresh(false);
                GardenUi.Toast("Bé ăn " + def.Name + ": " + def.Effect + "!", 2.5f);
            }
            else
            {
                pet.Refuse();
                _farm.CanEat(_tripCrop, out string why);
                GardenUi.Toast("Bé chưa ăn được: " + (why ?? "bé không muốn ăn"));
            }
        }

        private void ServeDish(PetController pet)
        {
            DishDef def = _kitchen.Def(_tripDish);
            if (pet.InMeal)
            {
                GardenUi.Toast("Bé đang ăn dở, chờ bé ăn xong nhé", 2f);
                return;
            }
            if (_kitchen.Serve(_tripDish) == CareResult.Ok)
            {
                Color dish = Prim.Hex(PetTalkView.DishColor((int)_tripDish));
                pet.ServeMeal(FoodKind.Dish, MealSpot(pet), dish);   // Dat 16/12: món múc ra tô dưới đất, bé ăn từ từ
                GardenUi.Toast("Bé ăn " + def.Name + ": " + def.Effect + "!", 2.6f);
                return;
            }
            pet.Refuse();
            _kitchen.CanServe(_tripDish, out string why);
            GardenUi.Toast("Bé chưa ăn được: " + (why ?? "bé không muốn ăn"));
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// <summary>Chỗ đặt đĩa / tô trên đất giữa bé và giỏ quả.</summary>
        private Vector3 MealSpot(PetController pet)
        {
            Vector3 p = pet.transform.position, b = _basket.position;
            Vector3 d = Flat(b - p);
            Vector3 at = p + (d.sqrMagnitude > 1e-4f ? d.normalized : pet.transform.forward) * 0.65f;
            at.y = p.y;
            return at;
        }

        /// <summary>"45 phút", "1 giờ 20 phút", "chưa tới 1 phút" (thời gian còn lại).</summary>
        private static string Span(TimeSpan? left) => left.HasValue ? Minutes(left.Value.TotalMinutes) : "?";

        public static string Hours(float hours) => Minutes(hours * 60.0);

        /// <summary>"3 giờ (tưới đều: 1 giờ 30 phút)".</summary>
        public static string GrowText(CropDef d, FarmConfig c) =>
            Hours(d.GrowHours) + " (tưới đều: " + Hours(d.GrowHours / Mathf.Max(1f, c.WaterSpeed)) + ")";

        private static string Minutes(double minutes)
        {
            if (minutes < 1.5) return "chưa tới 1 phút";
            int m = (int)Math.Round(minutes);
            if (m < 60) return m + " phút";
            int h = m / 60, rest = m % 60;
            return h + " giờ" + (rest > 0 ? " " + rest + " phút" : "");
        }
    }

    /// <summary>Khói thơm bốc lên từ nồi khi nấu xong món (Phase 13.4): cục khói trắng bay lên, lắc lư, to dần rồi tan.</summary>
    public sealed class SteamPuff : MonoBehaviour
    {
        private const float Seconds = 1.4f;
        private Vector3 _from;
        private float _t, _delay, _seed;

        public static void Launch(Transform parent, Vector3 from, float delay)
        {
            GameObject g = Prim.Make(PrimitiveType.Sphere, parent, Vector3.zero, Vector3.zero, Prim.Hex("#F4F6F8"), smoothness: 0.1f, name: "Steam");
            g.transform.position = from;
            var s = g.AddComponent<SteamPuff>();
            s._from = from;
            s._delay = delay;
            s._seed = UnityEngine.Random.value * 6f;
        }

        private void Update()
        {
            if (_delay > 0f)
            {
                _delay -= Time.deltaTime;
                return;
            }
            _t += Time.deltaTime / Seconds;
            if (_t >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            transform.position = _from + new Vector3(Mathf.Sin(_t * 7f + _seed) * 0.06f, 0.7f * _t, 0f);
            float s = Mathf.Sin(_t * Mathf.PI) * (0.1f + 0.12f * _t);
            transform.localScale = Vector3.one * s;
        }
    }

    /// <summary>1 quả vừa hái bay vòng cung từ luống vào giỏ rồi biến mất.</summary>
    public sealed class FlyingFruit : MonoBehaviour
    {
        private Vector3 _from, _to;
        private float _t, _delay;

        public static void Launch(Transform parent, Vector3 from, Vector3 to, Color color, float delay)
        {
            GameObject go = Prim.Make(PrimitiveType.Sphere, parent, Vector3.zero, Vector3.one * 0.12f, color, smoothness: 0.55f, name: "FlyingFruit");
            go.transform.position = from;
            FlyingFruit f = go.AddComponent<FlyingFruit>();
            f._from = from;
            f._to = to;
            f._delay = delay;
        }

        private void Update()
        {
            if (_delay > 0f)
            {
                _delay -= Time.deltaTime;
                return;
            }
            _t += Time.deltaTime / 0.8f;
            float k = Mathf.Clamp01(_t);
            Vector3 p = Vector3.Lerp(_from, _to, k);
            p.y += Mathf.Sin(k * Mathf.PI) * 1.6f;   // bay vòng cung
            transform.position = p;
            if (k >= 1f) Destroy(gameObject);
        }
    }
}
