using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>Vùng chạm của vườn rau (router đọc Plot): số luống 0...</summary>
    public sealed class FarmHandle : MonoBehaviour
    {
        public int Plot;
    }

    /// <summary>
    /// Vườn rau trong vườn (Phase 10.2) — chỉ có hình + đưa lệnh, luật nằm ở <see cref="FarmService"/> (C# thuần):
    ///  * 28/12 (Dat: "mọi thao tác nên để bé làm"): chạm luống = nhờ bé, vườn không tự đổi theo ngón tay nữa. Trống = chọn hạt rồi bé ra gieo; có sâu = bé
    ///    rình rồi vồ; chín (lấp lánh) = bé hái tha ra giỏ cạnh khay ăn; đất khô = bé ngậm lá sen ra ao múc nước về tưới. Bé ngủ / bận / ốm thì việc chờ ở đó,
    ///    trên luống có dấu chân bé. Hình bé làm: GardenHabits.Farm.cs;
    ///  * cây rau lắc lư theo gió, bé đi giữa các luống thì cây ngả ra;
    ///  * 25/12: cây lớn 1 / 3 / 5 / 7 ngày qua 7 dáng: ụ hạt → mầm → cây con → cây lớn → ra hoa → quả non xanh → chín, trong mỗi dáng còn to dần;
    ///    đất khô dần thì nhạt màu dần, khô hẳn thì lá rũ và có giọt nước nhấp nháy trên luống; chạm luống còn ẩm = thẻ nhỏ: cây gì, đất ẩm tới mấy giờ;
    ///  * giỏ quả đứng cạnh khay ăn, chạm giỏ hay khay đều mở 1 thẻ cho ăn, quả nào chọn cũng bày vào khay;
    /// Giỏ có collider trong nhóm vật cản (dựng trước khi nướng NavMesh); luống chỉ có vùng chạm nên bé đi giữa các luống được.
    /// </summary>
    public sealed class FarmView : MonoBehaviour
    {
        private sealed class PlotView
        {
            public Transform Root, Crop, Drop, Mark;
            public CaterpillarView Pest;
            public float Wilt, Scale = 1f;   // lá rũ (0..1), cỡ cây hiện tại
            public readonly List<float> Yaw = new List<float>();
            public Material Soak;    // đất của luống này: _Soak 0 khô .. 1 vừa tưới đẫm
            public float SoakNow, Moist;
            public GameObject Bed;   // model luống (FarmBed) nếu có: ướt / khô tô màu thay vì đổi vật liệu
            public readonly List<Transform> Plants = new List<Transform>();
            public readonly List<float> Phase = new List<float>();
            public PlotStage Stage = (PlotStage)(-1);
            public CropKind Kind;
            public bool Wet, HasPest;
            public float Rustle, Dash;   // cây rung khi bạn chạm luống; sâu búng mình né (giây còn lại)
            public float PestU, PestDir = 1f, PestT, GlintIn;
        }

        /// <summary>Luống đất (16/12): dài bấy nhiêu mét theo X, cong võng giữa bấy nhiêu mét về phía camera.</summary>
        public const float RowLength = 3.1f, RowBow = 0.22f, RowWidth = 0.5f;

        /// <summary>18/12: có model luống (FarmBed, khối luống thẳng) thì luống thẳng, không võng.</summary>
        private static bool BedModel => PropModels.Has("FarmBed");
        private static float Bow => BedModel ? 0f : RowBow;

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
        private bool _basketHold;
        private KitchenService _kitchen;
        private Transform _pot;
        private GlowFx _glow;

        /// <summary>Gió lúc này 0..1 (GardenScene gắn từ GardenScenery.Wind): cây rau lắc lư theo gió.</summary>
        public Func<float> Wind { get; set; }

        /// <summary>Nhờ bé 1 việc ở luống này (luống, việc, hạt gì nếu là gieo). GardenScene gắn qua GardenHabits. null / Nobody = chưa có bé.</summary>
        public Func<int, FarmJob, CropKind, PetHelp> AskPet { get; set; }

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

        /// <summary>Qua thăm nhà bạn (G102): cất cây rau của mình, chỉ còn luống đất trống.</summary>
        public void ShowCrops(bool on)
        {
            foreach (PlotView p in _plots)
            {
                p.Crop.gameObject.SetActive(on);
                if (!on && p.Drop != null) p.Drop.gameObject.SetActive(false);   // giọt nước / dấu chín: vườn chạy lại thì tự hiện theo luống
                if (!on && p.Mark != null) p.Mark.gameObject.SetActive(false);
                if (p.Pest != null) p.Pest.gameObject.SetActive(on && p.HasPest);
            }
        }


        /// <summary>Điểm trên luống i (thế giới), u 0..1 dọc luống.</summary>
        public Vector3 RowPoint(int i, float u) => i >= 0 && i < _plots.Count ? _plots[i].Root.TransformPoint(RowLocal(Mathf.Clamp01(u))) : transform.position;

        /// <summary>Chỗ bé đứng chăm luống i: sau luống (phía xa camera) ở đoạn u, mặt nhìn về luống / camera.</summary>
        public Vector3 RowStand(int i, float u = 0.5f) => RowPoint(i, u) + new Vector3(0f, 0f, RowWidth * 0.5f + 0.32f);

        /// <summary>Con sâu đang ở đâu trên luống i (thế giới). null = không có sâu.</summary>
        public Vector3? PestAt(int i)
        {
            if (i < 0 || i >= _plots.Count || !_plots[i].HasPest || _plots[i].Pest == null) return null;
            return _plots[i].Pest.transform.position;
        }

        private PlotView BuildPlot(Transform parent, int index, Vector3 at)
        {
            Transform root = Prim.Group(parent, "FarmRow" + index, at);
            // 24/12: bỏ khối chạm cao 0,8 m của từng luống: nhìn từ camera nó che mất luống ngay sau, chạm luống 2 lại trúng luống 1.
            // Giờ router hỏi PlotAt theo điểm chạm trên mặt đất
            root.gameObject.AddComponent<FarmHandle>().Plot = index;
            var pv = new PlotView { Root = root };
            BuildRowMound(root, pv, index);
            pv.Crop = Prim.Group(root, "Crop", new Vector3(0f, CropY, 0f));
            pv.Pest = CaterpillarView.Create(root);
            pv.Pest.transform.localScale = Vector3.one * PestSize;
            pv.Pest.gameObject.SetActive(false);
            pv.Drop = Prim.Group(root, "NeedsWater", new Vector3(0f, 0.62f, 0f));
            SceneryUnity.Spawn(TrinketGen.WaterDrop(0.2f), pv.Drop, "Drop", UnityEngine.Rendering.ShadowCastingMode.Off);
            pv.Drop.gameObject.SetActive(false);
            pv.Mark = Prim.Group(root, "PetOrder", new Vector3(0f, 0.62f, 0f));   // bạn đã nhờ bé việc ở luống này, bé chưa làm xong
            pv.Mark.localRotation = Quaternion.Euler(35f, 0f, 0f);   // ngửa mặt về phía camera vườn
            SceneryUnity.Spawn(TrinketGen.PawMark(0.24f), pv.Mark, "Paw", UnityEngine.Rendering.ShadowCastingMode.Off);
            pv.Mark.gameObject.SetActive(false);
            return pv;
        }

        /// <summary>Luống gần điểm mặt đất này nhất (24/12: chia đều khoảng giữa 2 luống, không có khe chết). null = ngoài vườn rau.</summary>
        public FarmHandle PlotAt(Vector3 world)
        {
            int i = _layout.FarmRowAt(new System.Numerics.Vector2(world.x, world.z));
            return i >= 0 && i < _plots.Count ? _plots[i].Root.GetComponent<FarmHandle>() : null;
        }

        /// <summary>Chiều cao gốc cây (nhóm Crop) so với chân luống.</summary>
        private const float CropY = 0.14f;

        /// <summary>Model luống (FarmBed): mặt đất giữa luống cao bấy nhiêu.</summary>
        private const float MoundHeight = 0.16f;

        /// <summary>Model luống: mặt đất ở giữa bằng bấy nhiêu phần chiều cao model; bề ngang luống (m).</summary>
        private const float BedTop = 0.655f, BedWidth = 0.8f;

        /// <summary>Độ cao mặt luống tại u (dọc luống) và s (-1 mép gần .. 1 mép xa), có rãnh gieo nông giữa sống luống.</summary>
        public static float MoundTop(float u, float s = 0f)
        {
            if (BedModel)   // model luống: mặt đất giữa luống ở 0,655 chiều cao model (đo bằng tia), 2 đầu thấp hơn chút (0,61)
            {
                float k = 2f * u - 1f;
                return MoundHeight * (1f - 0.07f * k * k);
            }
            return SoilGen.Top(u, s);
        }

        /// <summary>
        /// Sống luống: đất tơi đắp bằng code (<see cref="SoilGen"/>, 23/12), cùng vân đất với nền; có file FarmBed thì gắn model đó.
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
            pv.Soak = new Material(SceneryUnity.Mat(SceneryMat.Terrain)) { name = "Farm_Soil" + index };
            pv.Soak.SetFloat(GrainId, 2.3f);   // đất xới: hạt nhỏ, không có sỏi to như lối đi
            pv.Soak.SetVector("_MudTint", new Vector4(0.5f, 0.375f, 0.28f, 0f));   // mùn nâu ấm (bùn bờ nước thì xám lạnh)
            UseSoak(pv, SceneryUnity.Spawn(SoilGen.Bed(index, RowLength + 0.24f, Bow), root, "Soil"));
        }

        /// <summary>Đất trên luống này dùng vật liệu riêng của luống: tưới luống nào thì chỉ luống đó sẫm.</summary>
        private static void UseSoak(PlotView pv, GameObject go)
        {
            if (go == null || pv.Soak == null) return;
            var r = go.GetComponent<Renderer>();
            Material ground = SceneryUnity.Mat(SceneryMat.Terrain);
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) if (mats[i] == ground) mats[i] = pv.Soak;
            r.sharedMaterials = mats;
        }

        private void OnDestroy()
        {
            foreach (PlotView pv in _plots) if (pv.Soak != null) Destroy(pv.Soak);
        }

        /// <summary>Con sâu trên luống to gấp bấy nhiêu lần cỡ gốc (31 cm): thấy rõ từ camera vườn.</summary>
        private const float PestSize = 1.1f;

        private void BuildBasket(Transform obstacles, Vector3 at)
        {
            _basket = Prim.Group(obstacles, "FruitBasket", at);
            var col = _basket.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(0.7f, 0.6f, 0.7f);
            col.center = new Vector3(0f, 0.3f, 0f);
            _basket.gameObject.AddComponent<FoodSourceView>();   // 25/12: chạm giỏ = chạm khay, cùng 1 thẻ cho ăn
            float fruitY = 0f;   // model giỏ rỗng ruột: quả chất từ đáy giỏ
            if (PropModels.Mount("Prop_FruitBasket", _basket) == null)
            {
                BuildBasketShape(_basket);   // giỏ khối đặc: quả bày trên nắp
                fruitY = 0.27f;
            }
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
            pv.Yaw.Clear();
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
                pv.Yaw.Add(j * 67f);
                string slot = CropModel(kind, stage);   // 18/12: model cây theo giai đoạn, không có file thì dựng bằng code như cũ
                if (slot != null && PropModels.Mount(slot, p, j) != null)
                {
                    p.localPosition += new Vector3(0f, -0.02f, 0f);   // chân cây lún nhẹ vào đất
                    continue;
                }
                MeshData grown = Grown(kind, stage, j);   // 23/12: ụ gieo hạt + cây lá thật
                if (grown != null)
                {
                    UseSoak(pv, SceneryUnity.Spawn(grown, p, "Plant"));
                    continue;
                }
                switch (stage)
                {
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

        /// <summary>Cây dựng bằng code từ ảnh lá thật. null = loại / giai đoạn này chưa có, dùng khối đơn giản.</summary>
        private static MeshData Grown(CropKind kind, PlotStage stage, int j)
        {
            if (stage == PlotStage.Seeded) return SoilGen.SeedHole(j);
            if (stage < PlotStage.Young) return null;
            switch (kind)
            {
                case CropKind.Strawberry: return CropGen.Strawberry(j % 3, stage);
                case CropKind.Carrot: return CropGen.Carrot(j % 3, stage);
                case CropKind.Blueberry: return CropGen.Blueberry(j % 3, stage);
                default: return null;
            }
        }

        /// <summary>Ô model cây theo loại + giai đoạn: hạt vừa gieo / mầm dùng chung; dâu, cà rốt, việt quất dựng bằng code (null), bí ngô 4 model.</summary>
        public static string CropModel(CropKind kind, PlotStage stage)
        {
            switch (stage)
            {
                case PlotStage.Seeded: return "Crop_Seeds";
                case PlotStage.Sprout: return "Crop_Sprout";
                case PlotStage.Young: case PlotStage.Growing: return kind == CropKind.Pumpkin ? "Crop_Pumpkin_Young" : null;
                case PlotStage.Bloom: return kind == CropKind.Pumpkin ? "Crop_Pumpkin" : null;
                case PlotStage.Fruiting: return kind == CropKind.Pumpkin ? "Crop_Pumpkin_Fruit" : null;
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

        /// <summary>Quả trong giỏ (24/12): to rõ, chất từ đáy lên, nhiều thì vun đầy miệng giỏ (<see cref="BasketPile"/>).</summary>
        private void BuildBasketFruit()
        {
            for (int i = _basketFruit.childCount - 1; i >= 0; i--) Destroy(_basketFruit.GetChild(i).gameObject);
            var counts = new int[FarmService.Kinds.Length];
            foreach (CropKind k in FarmService.Kinds) counts[(int)k] = _farm.InBasket(k);
            int shown = 0;
            foreach (BasketFruit f in BasketPile.Arrange(counts))
            {
                Transform holder = Prim.Group(_basketFruit, "Fruit" + shown, new Vector3(f.At.X, f.At.Y, f.At.Z));
                holder.localRotation = Quaternion.Euler(f.Tilt, f.Yaw, 0f);
                if (PropModels.Mount(PropCatalog.CropSlot(f.Kind), holder, shown) is PropMount m)   // model quả (Prop_Strawberry...): tâm quả nằm đúng tâm holder
                {
                    holder.localScale = Vector3.one * f.Scale;
                    if (m.Model != null) m.Model.transform.localPosition -= new Vector3((m.Min.x + m.Max.x) * 0.5f, (m.Min.y + m.Max.y) * 0.5f, (m.Min.z + m.Max.z) * 0.5f);
                }
                else Prim.Make(PrimitiveType.Sphere, holder, Vector3.zero, Vector3.one * (BasketPile.Radius(f.Kind) * 2f), FruitColors[(int)f.Kind], smoothness: 0.5f);
                shown++;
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
                float want = pv.Wet ? 0.35f + 0.65f * pv.Moist : 0f;   // vơi ẩm thì đất nhạt dần, khô hẳn thì bạc màu
                float soak = Mathf.MoveTowards(pv.SoakNow, want, dt / (want > pv.SoakNow ? 1.6f : 6f));   // ngấm nhanh, khô chậm
                if (soak != pv.SoakNow) SetSoak(pv, soak);
                if (pv.HasPest) Crawl(pv, t, dt);
                if (pv.Drop.gameObject.activeSelf) pv.Drop.localPosition = new Vector3(0f, 0.62f + 0.05f * Mathf.Sin(t * 2.4f + pv.Root.position.z), 0f);
                if (pv.Mark.gameObject.activeSelf) pv.Mark.localPosition = new Vector3(0f, 0.64f + 0.04f * Mathf.Sin(t * 2.4f + pv.Root.position.z), 0f);
                if (pv.Stage == PlotStage.Ripe && !Paused) Glint(pv, dt);
            }
        }

        private static readonly int SoakId = Shader.PropertyToID("_Soak"), GrainId = Shader.PropertyToID("_Grain");

        private static void SetSoak(PlotView pv, float k)
        {
            pv.SoakNow = k;
            if (pv.Soak != null) pv.Soak.SetFloat(SoakId, k);
        }

        /// <summary>Luống chín: ánh lấp lánh nhỏ lóe lần lượt trên từng cây (23/12: thay khối vuông vàng xoay lơ lửng giữa luống).</summary>
        private void Glint(PlotView pv, float dt)
        {
            if ((pv.GlintIn -= dt) > 0f || pv.Plants.Count == 0) return;
            pv.GlintIn = UnityEngine.Random.Range(0.28f, 0.6f);
            if (_glow == null) _glow = GlowFx.Create(transform, 40);
            Vector3 at = pv.Plants[UnityEngine.Random.Range(0, pv.Plants.Count)].position;
            Vector2 r = UnityEngine.Random.insideUnitCircle * 0.17f;
            _glow.Emit(new Glow
            {
                Pos = at + new Vector3(r.x, UnityEngine.Random.Range(0.16f, 0.34f), r.y - 0.08f), Vel = new Vector3(0f, 0.09f, 0f), Color = new Color(1f, 0.9f, 0.55f), EndColor = new Color(1f, 0.72f, 0.3f),
                Size = 0.2f, EndSize = 0.05f, Life = 0.85f, FadeIn = 0.3f, Spin = 40f, Opacity = 1f, Shape = GlowShape.Star,
            });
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
                pv.Rustle = Mathf.MoveTowards(pv.Rustle, 0f, dt * 1.8f);
                bool near = (Flat(petPos) - Flat(pv.Root.position)).sqrMagnitude < 4f;
                for (int j = 0; j < pv.Plants.Count; j++)
                {
                    Transform p = pv.Plants[j];
                    float ph = pv.Phase[j];
                    float a = amp * stage * (Mathf.Sin(t * (1.3f + 0.9f * wind) + ph) * 0.7f + Mathf.Sin(t * 3.1f + ph * 1.7f) * 0.3f);
                    a += pv.Rustle * 9f * stage * Mathf.Sin(t * 26f + ph);   // bạn vừa chạm luống: cây rung
                    float droop = pv.Wilt * (j % 2 == 0 ? 17f : -14f);   // khát nước: cây ngả nghiêng, xẹp xuống
                    float bx = pv.Wilt * 9f, bz = a * (1f - 0.6f * pv.Wilt) + 4f * wind * stage + droop;   // gió thổi theo trục X: cây ngả quanh trục Z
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
                    Quaternion want = Quaternion.Euler(bx, 0f, bz) * Quaternion.Euler(0f, pv.Yaw[j], 0f);
                    p.localRotation = Quaternion.Slerp(p.localRotation, want, 1f - Mathf.Exp(-dt * 8f));
                }
            }
        }

        /// <summary>Sâu bò dọc luống theo nhịp: cong lưng thu mình (đuôi theo kịp đầu) rồi duỗi ra (đầu vươn tới); thỉnh thoảng dừng ngóc đầu gặm lá.</summary>
        private void Crawl(PlotView pv, float t, float dt)
        {
            bool dash = (pv.Dash -= dt) > 0f;   // vừa bị vồ hụt: bò thật nhanh
            bool eat = !dash && Mathf.Repeat(t * 0.11f + pv.Root.position.z, 1f) > 0.62f;
            if (!eat) pv.PestT += dt * (dash ? 3.4f : 0.8f);
            float beat = pv.PestT * Mathf.PI * 2f, arch = eat ? 0.25f : 0.5f - 0.5f * Mathf.Cos(beat);
            if (!eat) pv.PestU += pv.PestDir * dt * (dash ? 0.3f : 0.022f) * Mathf.Max(0f, -Mathf.Sin(beat)) * 1.6f;   // chỉ tiến lúc duỗi mình
            if (pv.PestU > 0.9f) pv.PestDir = -1f;
            else if (pv.PestU < 0.1f) pv.PestDir = 1f;
            Transform p = pv.Pest.transform;
            p.localPosition = RowLocal(pv.PestU) + new Vector3(0f, MoundTop(pv.PestU, 0.12f) + 0.004f, -0.16f);   // mép luống phía camera: không khuất sau lá
            p.localRotation = Quaternion.Slerp(p.localRotation, Quaternion.Euler(0f, pv.PestDir > 0f ? 14f : 166f, 0f), 1f - Mathf.Exp(-dt * 5f));   // hơi quay mặt ra camera
            pv.Pest.Pose(arch, beat * 0.5f, eat ? 14f + 12f * Mathf.Sin(t * 9f) : 5f * Mathf.Sin(beat));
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

        /// <summary>Bé nhả hạt: 3 hạt nhỏ rơi từ miệng xuống hố.</summary>
        public void SeedsFall(Vector3 mouth, Vector3 hole)
        {
            for (int k = 0; k < 3; k++)
                FlyingFruit.Launch(transform, mouth, hole + new Vector3((k - 1) * 0.04f, -0.03f, 0f), Prim.Hex("#E3C48C"), k * 0.09f, 0.035f, 0.06f, 0.3f);
        }

        // ------------------------------------------------------------------ bé hái (GardenHabits.Farm.cs gọi)

        /// <summary>Miệng giỏ quả, và chỗ bé đứng đổ quả vào giỏ.</summary>
        public Vector3 BasketTop => _basket.position + Vector3.up * 0.38f;
        public Vector3 BasketStand => Flat(_basket.position) + new Vector3(0.66f, 0f, 0.05f);

        /// <summary>Quả đã tính vào giỏ nhưng bé còn đang tha ra: hình giỏ chưa đổi.</summary>
        public void HoldBasket(bool hold)
        {
            if (_basketHold == hold) return;
            _basketHold = hold;
            if (!hold) Refresh(false);
        }

        /// <summary>Bé vừa hái cụm cây quanh điểm u (rộng ± half) của luống: cây đó biến mất, lá rung bay lên.</summary>
        public void Pick(int plot, float u, float half)
        {
            if (plot < 0 || plot >= _plots.Count) return;
            PlotView pv = _plots[plot];
            for (int j = 0; j < pv.Plants.Count; j++)
                if (Mathf.Abs((j + 0.5f) / pv.Plants.Count - u) <= half) pv.Plants[j].gameObject.SetActive(false);
            pv.Rustle = 1f;
            for (int k = 0; k < 3; k++)
            {
                Vector3 from = RowPoint(plot, u + (k - 1) * 0.06f) + Vector3.up * 0.2f;
                FlyingFruit.Launch(transform, from, from + new Vector3(UnityEngine.Random.Range(-0.25f, 0.25f), -0.1f, UnityEngine.Random.Range(-0.2f, 0.2f)), Leaf, k * 0.04f, 0.05f, 0.35f, 0.6f);
            }
        }

        /// <summary>Bé bị gọi đi lúc hái dở: các cây chưa hái xong còn nguyên trên luống.</summary>
        public void PutBack(int plot)
        {
            if (plot < 0 || plot >= _plots.Count) return;
            foreach (Transform p in _plots[plot].Plants)
                if (p != null) p.gameObject.SetActive(true);
        }

        /// <summary>Quả thứ i nằm đâu trong lòng lá sen: 1 quả giữa, còn lại xoắn ốc ra ngoài.</summary>
        public static Vector3 LeafSpot(int i)
        {
            float a = i * 2.4f, r = i == 0 ? 0f : 0.045f + 0.028f * Mathf.Min(2, i / 3);
            return new Vector3(Mathf.Cos(a) * r, 0.03f + 0.012f * (i / 3), Mathf.Sin(a) * r);
        }

        /// <summary>1 quả đặt trên lá sen bé tha, bán kính không quá `max` mét.</summary>
        public Transform FruitOn(CropKind kind, Transform parent, Vector3 at, float max)
        {
            Transform h = Prim.Group(parent, "Fruit", at);
            float k = Mathf.Min(1f, max / BasketPile.Radius(kind));
            if (PropModels.Mount(PropCatalog.CropSlot(kind), h) is PropMount m)
            {
                h.localScale = Vector3.one * (BasketPile.Scale(kind) * k);
                if (m.Model != null) m.Model.transform.localPosition -= new Vector3((m.Min.x + m.Max.x) * 0.5f, (m.Min.y + m.Max.y) * 0.5f, (m.Min.z + m.Max.z) * 0.5f);
            }
            else Prim.Make(PrimitiveType.Sphere, h, Vector3.zero, Vector3.one * (BasketPile.Radius(kind) * 2f * k), FruitColors[(int)kind], smoothness: 0.5f);
            return h;
        }

        /// <summary>1 quả nhảy từ đây tới kia (cây → lá sen, lá sen → giỏ).</summary>
        public void FruitHop(CropKind kind, Vector3 from, Func<Vector3> to, float seconds, float delay, float arc)
        {
            float k = Mathf.Min(1f, 0.06f / BasketPile.Radius(kind));
            if (PropFly.Launch(PropCatalog.CropSlot(kind), transform, from, to, seconds, delay, arc, size: BasketPile.Scale(kind) * k) == null)
                FlyingFruit.Launch(transform, from, to(), FruitColors[(int)kind], delay, 0.09f, arc, seconds);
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

        /// <summary>Bé vồ trúng sâu: sâu văng ra bãi cỏ trước luống + lá bay.</summary>
        public void PestCaughtFx(int plot)
        {
            if (plot < 0 || plot >= _plots.Count) return;
            PlotView pv = _plots[plot];
            if (pv.HasPest) pv.Pest.Fling(transform, new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), 0f, -0.75f));
            LeafPuff(plot, 3, Leaf);
            Sfx.Play(SoundId.PlantPop, 0.45f, 1.15f);
        }

        /// <summary>Bé vồ hụt: sâu búng mình bò vội sang chỗ khác trên luống, lá rung.</summary>
        public void PestDodge(int plot)
        {
            if (plot < 0 || plot >= _plots.Count) return;
            PlotView pv = _plots[plot];
            pv.Dash = 0.9f;
            pv.PestDir = pv.PestU > 0.5f ? -1f : 1f;
            pv.Rustle = 1f;
            LeafPuff(plot, 2, Leaf);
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
                        if (stage != PlotStage.Seeded) Sfx.PlayVaried(stage == PlotStage.Ripe ? SoundId.PlantPop : SoundId.Sprout, 0.35f);
                        if (stage == PlotStage.Sprout) LeafPuff(i, 6, LeafLight);   // mầm nhú: lá non lấp lánh
                    }
                }
                if (pv.Crop.GetComponent<PopIn>() == null) pv.Crop.localScale = Vector3.one;
                // cây to dần liền mạch trong từng giai đoạn, từng cây tại chỗ; khát nước thì xẹp xuống
                pv.Wilt = _farm.Wilt01(i);
                pv.Moist = _farm.Moisture01(i);
                if (stage > PlotStage.Seeded)
                {
                    pv.Scale = CropStages.Size(stage, _farm.Progress01(i));
                    for (int j = 0; j < pv.Plants.Count; j++)
                    {
                        float own = pv.Scale * (1f + 0.07f * Mathf.Sin(pv.Phase[j] * 2.3f));   // mỗi cây to nhỏ hơi khác nhau
                        pv.Plants[j].localScale = new Vector3(own * (1f + 0.06f * pv.Wilt), own * (1f - 0.3f * pv.Wilt), own * (1f + 0.06f * pv.Wilt));
                    }
                }
                bool asked = _farm.HasOrder(i);
                if (pv.Mark.gameObject.activeSelf != asked) pv.Mark.gameObject.SetActive(asked);
                bool thirsty = stage != PlotStage.Empty && stage != PlotStage.Ripe && !_farm.IsWet(i) && !asked;   // đã nhờ bé rồi: dấu chân thay giọt nước
                if (pv.Drop.gameObject.activeSelf != thirsty) pv.Drop.gameObject.SetActive(thirsty);
                bool pest = _farm.HasPest(i);
                if (pest != pv.HasPest)
                {
                    pv.HasPest = pest;
                    pv.Pest.gameObject.SetActive(pest);
                    if (pest) { pv.PestU = 0.2f + 0.6f * UnityEngine.Random.value; pv.PestT = 0f; }
                }
                bool wet = _farm.IsWet(i);
                if (wet != pv.Wet || first)
                {
                    pv.Wet = wet;
                    if (first) SetSoak(pv, wet ? 0.35f + 0.65f * pv.Moist : 0f);   // đang chơi thì đất ngấm nước dần (Update)
                    if (pv.Bed != null) PropModels.Tint(pv.Bed, WetTint, whole: wet ? 1f : 0f);   // model luống: đất ướt sẫm lại
                }
            }
            int total = 0;
            foreach (CropKind k in FarmService.Kinds) total = total * 31 + _farm.InBasket(k);
            if (total != _basketShown && !_basketHold)
            {
                _basketShown = total;
                BuildBasketFruit();
            }
        }

        // ------------------------------------------------------------------ chạm

        /// <summary>Chạm luống `plot` (0..): nhờ bé làm việc luống đang cần nhất. Không cần gì thì xem cây gì, đất còn ẩm tới lúc nào.</summary>
        public void Tap(int plot)
        {
            if (Paused || plot < 0 || plot >= _plots.Count) return;
            _plots[plot].Rustle = 1f;
            Sfx.Play(SoundId.UiTap, 0.35f);
            PlotState p = _farm.Plot(plot);
            if (p == null) return;
            if (!p.Planted)
            {
                if (_farm.OrderAt(plot, FarmJob.Sow) is FarmOrder sow) GardenUi.Toast("Bé nhớ rồi, bé sẽ ra gieo " + _farm.Def(sow.Crop).Name + " ở luống " + (plot + 1));
                else AskPlant(plot);
                return;
            }
            CropDef def = _farm.Def(p.Crop);
            FarmJob? job = _farm.NeedOf(plot);
            if (job == FarmJob.Harvest && _farm.BasketFull(p.Crop))
            {
                GardenUi.Toast("Giỏ đầy " + def.Name + " rồi, cho bé ăn bớt nhé (chạm giỏ cạnh khay ăn)");
                return;
            }
            if (job == null) ShowStatus(plot, def);
            else Ask(plot, job.Value, p.Crop);
        }

        /// <summary>Nhờ bé và nói lại cho bạn biết: bé đi ngay, hay vì sao chưa đi.</summary>
        private void Ask(int plot, FarmJob job, CropKind crop)
        {
            string name = _farm.Def(crop).Name, row = " luống " + (plot + 1);
            string what = job == FarmJob.Sow ? "ra gieo " + name + " ở" + row : job == FarmJob.Bug ? "ra bắt sâu ở" + row
                        : job == FarmJob.Water ? "đi lấy nước tưới" + row : "ra hái " + name + " ở" + row;
            switch (AskPet != null ? AskPet(plot, job, crop) : PetHelp.Nobody)
            {
                case PetHelp.Going: GardenUi.Toast("Bé " + what, 2.4f); break;
                case PetHelp.Later: GardenUi.Toast("Xong việc đang làm, bé sẽ " + what, 2.6f); break;
                case PetHelp.Asleep: GardenUi.Toast("Bé đang ngủ, dậy là bé " + what + " · chạm 2 lần vào bé để gọi dậy", 3.2f); break;
                case PetHelp.Ill: GardenUi.Toast("Bé đang ốm, khỏe lại bé sẽ " + what, 3f); break;
                default: GardenUi.Toast("Chờ có bé rồi bé sẽ làm vườn nhé"); return;
            }
            Refresh(false);
        }

        /// <summary>Thẻ xem luống: cây gì, đất còn ẩm bao lâu (tới mấy giờ) để biết lúc vào tưới.</summary>
        private void ShowStatus(int plot, CropDef def)
        {
            float wet = _farm.Moisture01(plot);
            bool asked = _farm.OrderAt(plot, FarmJob.Water) != null;
            float hours = wet * _farm.Config.WaterHours;
            string soil = _farm.IsRipe(plot) ? "Chín rồi, bé sắp ra hái"
                        : wet <= 0f ? (asked ? "Đất khô, bé sắp ra tưới" : "Đất đang khô")
                        : "Đất còn ẩm " + Hours(hours) + ", tới " + ClockText(DateTime.Now, hours);
            GardenUi.ShowCrop(def.Name + " · luống " + (plot + 1), CropIcon(def.Kind), soil, wet);
        }

        /// <summary>"19:30", qua nửa đêm thì "7:30 sáng mai" (giờ máy bạn, làm tròn 5 phút).</summary>
        public static string ClockText(DateTime now, float hours)
        {
            DateTime at = now.AddHours(hours);
            at = at.AddMinutes(-(at.Minute % 5));
            return at.Hour + ":" + at.Minute.ToString("00") + (at.Date > now.Date ? (at.Hour < 11 ? " sáng mai" : " ngày mai") : "");
        }

        private void AskPlant(int plot)
        {
            if (_farm.SeedTotal <= 0)
            {
                // Phase 1 không bán hạt (Features.SeedShop tắt): chỉ còn nhặt hạt khi săn quái + quà của bé
                if (!Features.SeedShop)
                {
                    GardenUi.ShowChoice("Hết hạt giống", "Đi săn quái rừng để nhặt hạt, hoặc chờ quà của bé.", new[] { "Được rồi" }, null);
                    return;
                }
                GardenUi.ShowChoice("Hết hạt giống", "Mua hạt ngay ở đây" + (Features.Shop ? " hay ở quầy hàng" : "") +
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
                int n = _farm.SeedsFree(k);   // đã trừ hạt bé đang chờ ra gieo ở luống khác
                labels.Add(n > 0 ? "Gieo " + d.Name + " · còn " + n + " hạt · " + GrowText(d) + " · " + d.Effect
                                 : d.Name + " · hết hạt");
                enabled.Add(n > 0);
                kinds.Add(k);
            }
            bool canBuy = Features.SeedShop;
            if (canBuy)
            {
                labels.Add("Mua thêm hạt giống...");
                enabled.Add(true);
            }
            labels.Add("Thôi");
            enabled.Add(true);
            GardenUi.ShowChoice("Luống " + (plot + 1) + " đang trống",
                                "Chọn hạt, bé sẽ ra gieo rồi đi lấy nước tưới.",
                                labels.ToArray(), i =>
                                {
                                    if (i < kinds.Count) Ask(plot, FarmJob.Sow, kinds[i]);
                                    else if (canBuy && i == kinds.Count) OpenSeedShop?.Invoke();
                                }, enabled.ToArray());
        }

        /// <summary>Icon màu của quả.</summary>
        public static UiIcon CropIcon(CropKind k) =>
            k == CropKind.Carrot ? UiIcon.Carrot : k == CropKind.Blueberry ? UiIcon.Blueberry : k == CropKind.Pumpkin ? UiIcon.Pumpkin : UiIcon.Strawberry;

        /// <summary>
        /// Phần "trong giỏ quả" của thẻ cho ăn (router ghép dưới các món trong túi): mỗi loại quả đang có 1 ô, có bếp thì thêm ô nấu món / món đã nấu.
        /// </summary>
        public List<FeedOption> FeedOptions()
        {
            var o = new List<FeedOption>();
            foreach (CropKind k in FarmService.Kinds)
            {
                int n = _farm.InBasket(k);
                if (n <= 0) continue;
                CropKind kind = k;
                o.Add(new FeedOption { Name = _farm.Def(k).Name + " · còn " + n, Sub = FruitEffect(k), Icon = CropIcon(k), Pick = () => ServeFruit(kind) });
            }
            if (_kitchen == null) return o;
            if (_kitchen.CanCookAny)
                o.Add(new FeedOption { Name = "Nấu món", Sub = "2 quả thành 1 món · đã biết " + _kitchen.KnownCount + "/" + DishBook.Count, Icon = UiIcon.Flame, Pick = AskCookFirst });
            if (_kitchen.BoxTotal > 0)
                o.Add(new FeedOption { Name = "Hộp món · còn " + _kitchen.BoxTotal, Sub = "Món đã nấu, no và vui hơn quả", Icon = UiIcon.Bowl, Pick = ShowDishes });
            return o;
        }

        /// <summary>Tác dụng của quả; quả bổ thì kèm đã tăng được bao nhiêu.</summary>
        private string FruitEffect(CropKind k)
        {
            CropDef d = _farm.Def(k);
            string s = char.ToUpper(d.Effect[0]) + d.Effect.Substring(1);
            if (!d.Tonic) return s;
            return _farm.TonicFull ? "No lâu · Máu và Công đã tăng tối đa" : s + " (đã +" + _farm.TonicPercent + "%)";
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
            Sfx.Play(SoundId.Bubble, 0.5f, 0.8f);
            Sfx.Play(SoundId.Success, 0.5f);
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
            GardenUi.ShowChoice("Hộp món", "Chọn món cho bé ăn: món bày vào khay, bé ra ăn ngay.", labels.ToArray(), i =>
            {
                if (i < kinds.Count) StartDish(kinds[i]);
            }, enabled.ToArray());
        }

        /// <summary>Bày món vào khay ăn trước nhà gỗ (25/12: quả, món nấu và đồ ăn mua ở quầy đều ăn ở 1 chỗ này).</summary>
        private static Vector3 Tray(PetController pet) => GardenBuilder.TrayFloor ?? pet.transform.position + pet.transform.forward * 0.7f;

        private bool Busy(PetController pet, string why)
        {
            if (pet != null && pet.InMeal) GardenUi.Toast("Bé đang ăn dở, chờ bé ăn xong nhé", 2f);
            else if (pet == null || why != null) GardenUi.Toast(why == "bé no rồi" ? "Bé no căng bụng rồi, lát nữa hẵng ăn nhé" : "Bé chưa ăn được: " + (pet == null ? "chưa có bé" : why), 2.4f);
            else return false;
            return true;
        }

        private void StartDish(DishKind dish)
        {
            PetController pet = _pet();
            _kitchen.CanServe(dish, out string why);
            if (Busy(pet, why)) return;
            if (_kitchen.Serve(dish) != CareResult.Ok)
            {
                pet.Refuse();
                return;
            }
            pet.ServeMeal(FoodKind.Dish, Tray(pet), Prim.Hex(PetTalkView.DishColor((int)dish)));   // món múc ra tô, bé ăn từ từ
            DishDef def = _kitchen.Def(dish);
            GardenUi.Toast("Bé ăn " + def.Name + ": " + def.Effect + "!", 2.6f);
        }

        private void ServeFruit(CropKind kind)
        {
            PetController pet = _pet();
            _farm.CanEat(kind, out string why);
            if (Busy(pet, why)) return;
            int had = _farm.TonicPercent;
            if (_farm.Eat(kind) != CareResult.Ok)
            {
                pet.Refuse();
                return;
            }
            pet.ServeMeal(FoodKind.Fruit, Tray(pet), FruitColors[(int)kind], fruit: PropCatalog.CropSlot(kind));   // quả bày ra đĩa trong khay, bé cắn từng miếng
            Refresh(false);
            CropDef def = _farm.Def(kind);
            int now = _farm.TonicPercent;
            GardenUi.Toast(def.Tonic && now > had ? "Bé ăn " + def.Name + ": Máu và Công tăng hẳn, tổng cộng +" + now + "%" + (_farm.TonicFull ? " (tối đa)" : "")
                         : def.Tonic ? "Bé ăn " + def.Name + ": no lâu lắm · Máu và Công đã tăng tối đa"
                         : "Bé ăn " + def.Name + ": " + def.Effect + "!", 3f);
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// <summary>"45 phút", "1 giờ 20 phút", "chưa tới 1 phút".</summary>
        public static string Hours(float hours) => Minutes(hours * 60.0);

        /// <summary>"chín sau 7 ngày".</summary>
        public static string GrowText(CropDef d) => "chín sau " + d.Days + " ngày";

        private static string Minutes(double minutes)
        {
            if (minutes < 1.5) return "chưa tới 1 phút";
            int m = (int)Math.Round(minutes);
            if (m < 60) return m + " phút";
            int h = m / 60, rest = m % 60;
            if (h < 24) return h + " giờ" + (rest > 0 && h < 6 ? " " + rest + " phút" : "");
            int d = h / 24, more = h % 24;
            return d + " ngày" + (more > 0 ? " " + more + " giờ" : "");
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
        private float _t, _delay, _arc, _dur;

        public static void Launch(Transform parent, Vector3 from, Vector3 to, Color color, float delay, float size = 0.12f, float arc = 1.6f, float seconds = 0.8f)
        {
            GameObject go = Prim.Make(PrimitiveType.Sphere, parent, Vector3.zero, Vector3.one * size, color, smoothness: 0.55f, name: "FlyingFruit");
            go.transform.position = from;
            FlyingFruit f = go.AddComponent<FlyingFruit>();
            f._from = from;
            f._to = to;
            f._delay = delay;
            f._arc = arc;
            f._dur = seconds;
        }

        private void Update()
        {
            if (_delay > 0f)
            {
                _delay -= Time.deltaTime;
                return;
            }
            _t += Time.deltaTime / _dur;
            float k = Mathf.Clamp01(_t);
            Vector3 p = Vector3.Lerp(_from, _to, k);
            p.y += Mathf.Sin(k * Mathf.PI) * _arc;   // bay vòng cung
            transform.position = p;
            if (k >= 1f) Destroy(gameObject);
        }
    }
}
