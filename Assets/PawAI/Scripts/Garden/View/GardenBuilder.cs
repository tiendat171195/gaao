using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Garden.View
{
    /// <summary>Đánh dấu khay đồ ăn ở chòi ăn: chạm = chọn món cho bé ăn (17/12: bỏ kéo thả).</summary>
    public sealed class FoodSourceView : MonoBehaviour
    {
    }

    /// <summary>Hình nộm ở sân tập: chạm vào = vào sân tập (Huấn luyện / Đấu Bot). Level 0 = Dễ, 1 = Thường, 2 = Khó.</summary>
    public sealed class TrainingDummyView : MonoBehaviour
    {
        public int Level;
    }

    /// <summary>Quầy hàng (Phase 5.1): chạm vào = mở quầy (mua thuốc / bánh / nước, xem quảng cáo lấy thưởng).</summary>
    public sealed class ShopStallView : MonoBehaviour
    {
    }

    /// <summary>Cổng đấu trường phía sau sân tập (PvP, GDD): chạm vào = thẻ rank / tìm trận.</summary>
    public sealed class ArenaGateView : MonoBehaviour
    {
    }

    /// <summary>Hòm thư cạnh cổng đấu trường (GDD: "cài đặt = hòm thư ở cổng"): chạm vào = mở cài đặt.</summary>
    public sealed class MailboxView : MonoBehaviour
    {
    }

    /// <summary>Biển chỉ đường Thám hiểm ở góc sau bên trái vườn (Phase 7.2): chạm vào = mở bản đồ Thám hiểm.</summary>
    public sealed class AdventureSignView : MonoBehaviour
    {
    }

    /// <summary>Đồ vật chạm được bất kỳ (Phase 12: sổ tay của bé, hộp quà bé tặng): chạm = gọi Tapped (đồ vật nảy nhẹ).</summary>
    public sealed class TapHandle : MonoBehaviour
    {
        public System.Action Tapped;

        /// <summary>Chạm thì đứng yên, không nảy (mặt đất, bãi cát: cả bãi co giãn trông như đồ giả).</summary>
        public bool Still;
    }

    /// <summary>Đồ vật nảy nhẹ khi được chạm (quầy hàng, hình nộm): co xuống rồi bật lên, về đúng cỡ sau 0,35 giây.</summary>
    public sealed class TapBounce : MonoBehaviour
    {
        private const float Seconds = 0.35f;
        private Vector3 _rest;
        private float _t = -1f;

        /// <summary>Cho `target` nảy (tự gắn TapBounce nếu chưa có).</summary>
        public static void Play(Component target)
        {
            if (target == null) return;
            TapBounce b = target.GetComponent<TapBounce>();
            if (b == null) b = target.gameObject.AddComponent<TapBounce>();
            b.Bounce();
        }

        public void Bounce()
        {
            if (_t < 0f) _rest = transform.localScale;   // đang nảy dở thì giữ cỡ gốc cũ
            _t = 0f;
        }

        private void Update()
        {
            if (_t < 0f) return;
            _t += Time.deltaTime / Seconds;
            float k = Mathf.Clamp01(_t);
            float wave = -0.1f * Mathf.Sin(k * Mathf.PI * 2f) * (1f - k);   // âm = co xuống, dương = vươn lên
            transform.localScale = Vector3.Scale(_rest, new Vector3(1f - wave * 0.5f, 1f + wave, 1f - wave * 0.5f));
            if (k < 1f) return;
            transform.localScale = _rest;
            _t = -1f;
        }
    }

    public sealed class GardenBuildResult
    {
        public Transform Root;
        public Transform Walkable;    // mặt đất (đi được)
        public Transform Obstacles;   // vật cản (NavMesh đánh dấu không đi được)
        public FoodSourceView FoodSource;

        /// <summary>Cảnh vật 3D Phase 21 (địa hình, nước, cây, nhà...). null = vườn khối cũ (thiếu shader / bảng DEV chọn).</summary>
        public GardenScenery Scenery;

        /// <summary>Đèn bão cạnh ổ ngủ, đèn treo cửa nhà, đèn đá bên hồ: tối tự sáng (Phase 10.1). Phần sáng = con "Glow" của model
        /// (bản dựng bằng code: "Cap" + "Dot0..4" của đèn nấm, "Core" của đèn lồng).</summary>
        public Transform NightLamp, HutLamp, StoneLamp;
    }

    /// <summary>
    /// Dựng toàn bộ vườn bằng code từ GardenLayout (không cần scene / prefab vẽ tay).
    /// Phase 21: nền, cỏ, cây, nhà, hàng rào, hồ, suối, đá, hoa do <see cref="GardenScenery"/> dựng (địa hình có độ cao / độ sâu thật);
    /// ở đây chỉ còn các đồ chạm được (ổ ngủ, khay táo, sân tập, hình nộm, cổng đấu trường, hòm thư, quầy hàng, biển Thám hiểm, bia mộ, đèn)
    /// — đặt theo độ cao địa hình. Thiếu shader cảnh vật / bảng DEV chọn "vườn kiểu cũ" thì dựng lại vườn khối phẳng như trước.
    /// Đồ trang trí không có collider; chỉ mặt đất + vật cản có collider để NavMesh và chạm trúng.
    /// </summary>
    public static class GardenBuilder
    {
        /// <summary>Bảng DEV: dùng lại vườn khối phẳng cũ (so sánh / phòng khi máy yếu). Đổi xong phải vào lại vườn.</summary>
        public static bool Legacy { get; set; }

        private static bool _flat = true;

        private static readonly Color Grass = Prim.Hex("#8CC36A");
        private static readonly Color GrassFar = Prim.Hex("#7AAE58");
        private static readonly Color Wood = Prim.Hex("#B9865A");
        private static readonly Color WoodDark = Prim.Hex("#7A5236");
        private static readonly Color Stone = Prim.Hex("#A9A9A0");

        public static GardenBuildResult Build(GardenLayout layout, Transform parent)
        {
            var r = new GardenBuildResult { Root = Prim.Group(parent, "Garden") };
            r.Walkable = Prim.Group(r.Root, "Walkable");
            r.Obstacles = Prim.Group(r.Root, "Obstacles");
            Transform decor = Prim.Group(r.Root, "Decor");
            GardenGround.Terrain = null;
            r.Scenery = Legacy ? null : GardenScenery.Build(layout, r.Root, r.Walkable, r.Obstacles);
            bool flat = r.Scenery == null;
            _flat = flat;
            if (flat)   // vườn khối phẳng cũ
            {
                BuildGround(layout, r.Walkable, decor);
                BuildFence(layout, r.Obstacles);
                BuildPond(layout.Get(ZoneType.Pond), decor);
                BuildTrees(r.Obstacles, decor);
                BuildFlowers(layout, decor);
            }
            BuildBed(layout.Get(ZoneType.Bed), decor, r.Obstacles);
            r.FoodSource = BuildFoodHut(layout.Get(ZoneType.FoodHut), r.Obstacles, decor, flat);
            BuildTraining(layout.Get(ZoneType.TrainingGround), r.Obstacles, decor);   // Phase 1 ẩn sân tập: chỉ còn hòm thư
            if (PawAI.Core.Features.Memorial) BuildMemorial(layout.Get(ZoneType.Memorial), r.Obstacles, decor);   // Phase 1 gác khu tưởng niệm
            if (PawAI.Core.Features.Shop) BuildShop(layout.Get(ZoneType.Shop), r.Obstacles);   // Phase 1 gác quầy hàng
            BuildAdventure(layout, r.Obstacles, decor, flat);
            BuildNightLights(layout, r);
            if (!flat) GardenDressing.Build(r);
            return r;
        }

        /// <summary>
        /// Đèn bão treo cành gỗ cạnh ổ (Garden_NightLamp) + đèn treo ở cửa nhà (Garden_HutLamp): ban ngày là đồ trang trí,
        /// tối thì DayNightView cho tự sáng + bật đèn điểm (bé ngủ có ánh đèn ấm, khay táo vẫn thấy rõ). Thiếu model: đèn nấm + đèn lồng khối cũ.
        /// Chân đèn giữ collider (trong nhóm vật cản) để bé đi vòng qua chứ không đi xuyên.
        /// </summary>
        private static void BuildNightLights(GardenLayout l, GardenBuildResult r)
        {
            GardenZone bed = l.Get(ZoneType.Bed);
            if (bed != null)
            {
                Transform lamp = Prim.Group(r.Obstacles, "NightLamp", W(bed.Center + GardenSpots.NightLampOffset));
                r.NightLamp = lamp;
                if (PropModels.Mount("Garden_NightLamp", lamp) != null)
                {
                    var col = lamp.gameObject.AddComponent<BoxCollider>();
                    col.center = new Vector3(0f, 0.5f, 0f);
                    col.size = new Vector3(0.24f, 1f, 0.24f);
                }
                else BuildMushroomLamp(lamp);
            }
            Transform hut = r.Obstacles.Find("FoodHut");
            if (hut != null)
            {
                // nhà gỗ mới (Phase 21): treo ở điểm gắn Anchor_Lamp của nhà (model ngoài có điểm gắn riêng); chòi khối cũ: chỗ cũ
                Vector3 at = r.Scenery != null && r.Scenery.HouseAnchor("Anchor_Lamp").HasValue ? r.Scenery.HouseAnchor("Anchor_Lamp").Value : new Vector3(1.3f, 1.5f, -0.78f);
                Transform lantern = Prim.Group(hut, "HutLamp", at);
                r.HutLamp = lantern;
                if (PropModels.Mount("Garden_HutLamp", lantern) != null) return;
                Prim.Make(PrimitiveType.Cube, hut, at + new Vector3(-0.08f, 0.28f, 0f), new Vector3(0.24f, 0.03f, 0.03f), WoodDark);   // cần treo
                Prim.Make(PrimitiveType.Cylinder, lantern, new Vector3(0f, 0.2f, 0f), new Vector3(0.01f, 0.08f, 0.01f), WoodDark);   // dây
                Prim.Make(PrimitiveType.Cube, lantern, new Vector3(0f, 0.11f, 0f), new Vector3(0.2f, 0.03f, 0.2f), WoodDark);
                Prim.Make(PrimitiveType.Cube, lantern, new Vector3(0f, -0.11f, 0f), new Vector3(0.2f, 0.03f, 0.2f), WoodDark);
                Prim.Make(PrimitiveType.Cube, lantern, Vector3.zero, new Vector3(0.15f, 0.19f, 0.15f), Prim.Hex("#F6E7B8"), smoothness: 0.6f, name: "Core");
            }
        }

        /// <summary>Đèn ngủ hình nấm dựng bằng khối (khi thiếu model đèn bão).</summary>
        private static void BuildMushroomLamp(Transform lamp)
        {
            Prim.Make(PrimitiveType.Cylinder, lamp, new Vector3(0f, 0.16f, 0f), new Vector3(0.12f, 0.16f, 0.12f), Prim.Hex("#F3E9D2"), keepCollider: true, name: "Stem");
            Prim.Make(PrimitiveType.Sphere, lamp, new Vector3(0f, 0.36f, 0f), new Vector3(0.42f, 0.22f, 0.42f), Prim.Hex("#E86A5C"), smoothness: 0.35f, name: "Cap");
            for (int i = 0; i < 5; i++)   // chấm trắng trên mũ nấm
            {
                float a = i * Mathf.PI * 2f / 5f + 0.4f;
                Prim.Make(PrimitiveType.Sphere, lamp, new Vector3(Mathf.Cos(a) * 0.12f, 0.44f, Mathf.Sin(a) * 0.12f), new Vector3(0.07f, 0.035f, 0.07f),
                          Color.white, smoothness: 0.3f, name: "Dot" + i);
            }
        }

        /// <summary>Điểm (x, z) đặt lên mặt đất vườn (Phase 21: theo độ cao địa hình; vườn cũ: y = 0), cao thêm `y`.</summary>
        private static Vector3 W(NVec2 p, float y = 0f) => p.ToGarden(y);

        private static void BuildGround(GardenLayout l, Transform walk, Transform decor)
        {
            NVec2 size = l.Max - l.Min, c = (l.Min + l.Max) * 0.5f;
            Prim.Make(PrimitiveType.Cube, walk, new Vector3(c.X, -0.1f, c.Y), new Vector3(size.X, 0.2f, size.Y), Grass,
                      keepCollider: true, smoothness: 0.05f, name: "Ground");
            // nền cỏ ngoài vườn: đủ rộng để mép luôn chìm trong sương (sương dày hẳn ở 70 m) kể cả khi xoay / nhìn thấp (Phase 9.1)
            Prim.Make(PrimitiveType.Cube, decor, new Vector3(c.X, -0.22f, c.Y), new Vector3(240f, 0.1f, 240f), GrassFar,
                      smoothness: 0.02f, name: "FarGround");
            // đường đá nhỏ từ chỗ thú đứng tới các khu
            foreach (ZoneType z in new[] { ZoneType.FoodHut, ZoneType.Pond, ZoneType.TrainingGround, ZoneType.Shop })
            {
                GardenZone zone = l.Get(z);
                if (zone == null) continue;
                NVec2 a = l.PetSpawn, b = zone.UsePoint;
                for (int i = 1; i < 8; i++)
                {
                    NVec2 p = NVec2.Lerp(a, b, i / 8f) + new NVec2((i % 2 == 0 ? 0.18f : -0.18f), 0f);
                    if (l.ZoneAt(p) != ZoneType.None) continue;
                    Prim.Make(PrimitiveType.Cylinder, decor, W(p, 0.01f), new Vector3(0.45f, 0.01f, 0.38f), Prim.Hex("#D8D2C4"), smoothness: 0.1f);
                }
            }
        }

        /// <summary>Khe hở ở hàng rào phải (16/12: cổng vườn góc phải phía trước) cho lối đi dạo / săn quái ra ngoài vườn.</summary>
        private const float GateZ0 = GardenSpots.GateZ0, GateZ1 = GardenSpots.GateZ1;

        private static void BuildFence(GardenLayout l, Transform obstacles)
        {
            Transform f = Prim.Group(obstacles, "Fence");
            float x0 = l.Min.X, x1 = l.Max.X, z0 = l.Min.Y, z1 = l.Max.Y;
            for (float x = x0; x <= x1 + 0.01f; x += 2f)
            {
                Prim.Make(PrimitiveType.Cylinder, f, new Vector3(x, 0.4f, z0), new Vector3(0.14f, 0.4f, 0.14f), Wood, keepCollider: true);
                Prim.Make(PrimitiveType.Cylinder, f, new Vector3(x, 0.4f, z1), new Vector3(0.14f, 0.4f, 0.14f), Wood, keepCollider: true);
            }
            for (float z = z0 + 2f; z < z1; z += 2f)
            {
                Prim.Make(PrimitiveType.Cylinder, f, new Vector3(x0, 0.4f, z), new Vector3(0.14f, 0.4f, 0.14f), Wood, keepCollider: true);
                Prim.Make(PrimitiveType.Cylinder, f, new Vector3(x1, 0.4f, z), new Vector3(0.14f, 0.4f, 0.14f), Wood, keepCollider: true);
            }
            foreach (float y in new[] { 0.3f, 0.6f })
            {
                Prim.Make(PrimitiveType.Cube, f, new Vector3((x0 + x1) / 2, y, z0), new Vector3(x1 - x0, 0.07f, 0.06f), Wood, keepCollider: true);
                Prim.Make(PrimitiveType.Cube, f, new Vector3((x0 + x1) / 2, y, z1), new Vector3(x1 - x0, 0.07f, 0.06f), Wood, keepCollider: true);
                // hàng rào phải chừa khe GateZ0..GateZ1 cho cổng vườn
                Prim.Make(PrimitiveType.Cube, f, new Vector3(x1, y, (z0 + GateZ0) / 2), new Vector3(0.06f, 0.07f, GateZ0 - z0), Wood, keepCollider: true);
                Prim.Make(PrimitiveType.Cube, f, new Vector3(x1, y, (GateZ1 + z1) / 2), new Vector3(0.06f, 0.07f, z1 - GateZ1), Wood, keepCollider: true);
                Prim.Make(PrimitiveType.Cube, f, new Vector3(x0, y, (z0 + z1) / 2), new Vector3(0.06f, 0.07f, z1 - z0), Wood, keepCollider: true);
            }
            foreach (float z in new[] { GateZ0, GateZ1 })   // 2 cột cổng cao hơn, có đèn
            {
                Prim.Make(PrimitiveType.Cylinder, f, new Vector3(x1, 0.75f, z), new Vector3(0.2f, 0.75f, 0.2f), WoodDark, keepCollider: true);
                Prim.Make(PrimitiveType.Sphere, f, new Vector3(x1, 1.6f, z), Vector3.one * 0.22f, Prim.Hex("#FFD27A"), smoothness: 0.8f);
            }
        }

        /// <summary>
        /// Cổng vườn (16/12, góc phải phía trước): biển gỗ 2 tấm ĐI DẠO + SĂN QUÁI chỉ ra khe hàng rào phải (chạm = chọn đi dạo hay săn),
        /// ba lô + cuộn bản đồ dưới chân biển, rồi đường đất đi xa ra ngoài vườn (gợi cảm giác "còn cả thế giới bên ngoài").
        /// </summary>
        private static void BuildAdventure(GardenLayout l, Transform obstacles, Transform decor, bool flat)
        {
            GardenZone z = l.Get(ZoneType.Adventure);
            if (z == null) return;
            Transform s = Prim.Group(obstacles, "AdventureSign", W(z.Center));
            s.localRotation = Quaternion.Euler(0f, -28f, 0f);   // mặt biển quay về giữa vườn / camera, mũi tên chỉ sang phải ra cổng
            s.gameObject.AddComponent<AdventureSignView>();
            var col = s.gameObject.AddComponent<BoxCollider>();   // chạm trúng + vật cản NavMesh
            col.center = new Vector3(0f, 0.9f, 0f);
            col.size = new Vector3(1.5f, 1.8f, 0.7f);
            if (PropModels.Mount("AdventureSign", s) is PropMount sm)   // model ngoài (Resources/Garden/Props/AdventureSign): chữ trên biển do model vẽ
                FitBox(col, sm, 1.5f, 0.7f);
            else BuildAdventureSign(s);
            if (!flat) return;   // vườn 3D: lối mòn, đá lát, lối đất ra đồi do GardenScenery dựng
            BuildAdventurePath(l, z, decor);
        }

        private static void BuildAdventureSign(Transform s)
        {
            Prim.Make(PrimitiveType.Cylinder, s, new Vector3(0f, 0.95f, 0f), new Vector3(0.12f, 0.95f, 0.12f), WoodDark);
            Prim.Make(PrimitiveType.Sphere, s, new Vector3(0f, 1.98f, 0f), Vector3.one * 0.2f, Prim.Hex("#FFD27A"), smoothness: 0.8f);   // đèn đầu cột
            // 2 tấm biển mũi tên chỉ sang phải (ra cổng): trên ĐI DẠO (xanh lá), dưới SĂN QUÁI (đỏ gạch)
            Board(s, 1.55f, "ĐI DẠO", Prim.Hex("#8DBF6A"), Prim.Hex("#2F4A22"), 0.05f);
            Board(s, 1.08f, "SĂN QUÁI", Prim.Hex("#C9774D"), Prim.Hex("#4A2010"), -0.05f);
            // ba lô + cuộn bản đồ dưới chân biển
            Prim.Make(PrimitiveType.Cube, s, new Vector3(-0.42f, 0.2f, -0.1f), new Vector3(0.32f, 0.38f, 0.2f), Prim.Hex("#C0573E"));
            Prim.Make(PrimitiveType.Cube, s, new Vector3(-0.42f, 0.27f, -0.21f), new Vector3(0.22f, 0.14f, 0.04f), Prim.Hex("#9E4430"));
            Prim.Make(PrimitiveType.Cylinder, s, new Vector3(0.4f, 0.07f, -0.15f), new Vector3(0.12f, 0.22f, 0.12f), Prim.Hex("#F3E6C4"),
                      rotation: Quaternion.Euler(0f, 30f, 90f));
        }

        private static void Board(Transform s, float y, string label, Color wood, Color ink, float tilt)
        {
            var b = new GameObject("Board_" + label).transform;
            b.SetParent(s, false);
            b.localPosition = new Vector3(0.12f, y, -0.07f);
            b.localRotation = Quaternion.Euler(0f, 0f, tilt * Mathf.Rad2Deg);
            Prim.Make(PrimitiveType.Cube, b, Vector3.zero, new Vector3(1.25f, 0.34f, 0.06f), wood);
            Prim.Make(PrimitiveType.Cube, b, new Vector3(0.66f, 0f, 0f), new Vector3(0.24f, 0.24f, 0.06f), wood, rotation: Quaternion.Euler(0f, 0f, 45f));
            MemorialView.Text3D(b, new Vector3(0.02f, 0f, -0.04f), label, 0.16f, ink, FontStyle.Bold);
        }

        private static void BuildAdventurePath(GardenLayout l, GardenZone z, Transform decor)
        {
            // đường đá từ biển ra khe hở hàng rào
            var gate = new NVec2(l.Max.X, (GateZ0 + GateZ1) * 0.5f);
            for (int i = 1; i <= 6; i++)
            {
                NVec2 p = NVec2.Lerp(z.Center, gate, i / 6.5f) + new NVec2(0f, i % 2 == 0 ? 0.16f : -0.16f);
                Prim.Make(PrimitiveType.Cylinder, decor, W(p, 0.01f), new Vector3(0.42f, 0.01f, 0.36f), Prim.Hex("#D8D2C4"), smoothness: 0.1f);
            }
            // ngoài vườn: đường đất uốn lượn đi xa + bụi cây, tảng đá 2 bên
            Color dirt = Prim.Hex("#C9A46B");
            for (int i = 0; i < 9; i++)
            {
                float x = l.Max.X + 0.8f + i * 1.6f;
                float zz = gate.Y + Mathf.Sin(i * 0.7f) * 1.1f;
                Prim.Make(PrimitiveType.Cube, decor, new Vector3(x, -0.165f, zz), new Vector3(1.8f, 0.02f, 1.1f), dirt, smoothness: 0.05f,
                          rotation: Quaternion.Euler(0f, Mathf.Cos(i * 0.7f) * 25f, 0f));
                if (i % 2 == 0)
                    Prim.Make(PrimitiveType.Sphere, decor, new Vector3(x - 0.4f, 0.05f, zz + 1.4f), new Vector3(0.9f, 0.6f, 0.9f),
                              Prim.Hex(i % 4 == 0 ? "#5FA84F" : "#6FBF5C"), smoothness: 0.1f);
                else
                    Prim.Make(PrimitiveType.Sphere, decor, new Vector3(x + 0.3f, -0.05f, zz - 1.3f), new Vector3(0.6f, 0.35f, 0.5f), Stone, smoothness: 0.15f);
            }
        }

        /// <summary>Tâm lòng đệm trong chòi ngủ (thế giới): bé đi ngủ thì nhảy vào nằm đây. null = chưa dựng vườn.</summary>
        public static Vector3? BedNest { get; private set; }

        // Đệm tròn có sẵn trong model chòi Zone_Bed, tính theo khung bao model. Đo lại bằng Blender 16/12 tối (bắn tia từ trên xuống, bỏ mái):
        // tâm đệm lệch PHẢI 3,8% bề ngang và lùi VÀO TRONG 9,3% bề sâu, lòng đệm cao ~20% chiều cao chòi. Số cũ (-6,3% / -8,5%) sai dấu
        // cả 2 trục nên bé nằm lệch trái ~25 cm và lòi ra trước ~35 cm, ngoài đệm (Dat: "bé ngủ cũng chưa đúng ô").
        private static readonly Vector3 NestInBox = new Vector3(0.038f, 0.20f, 0.093f);

        /// <summary>
        /// Chòi ngủ = chỗ ngủ duy nhất (15/12, Dat: "gom lại thành 1"): bé ngủ trên đệm có sẵn trong chòi, không còn đệm riêng ngoài trời.
        /// Chòi có khối chặn NavMesh (Dat 13/12: bé "đi xuyên qua" chòi): bé đi vòng quanh chòi, đi ngủ thì đứng trước cửa rồi nhảy vào đệm.
        /// </summary>
        private static void BuildBed(GardenZone z, Transform decor, Transform obstacles)
        {
            Transform b = Prim.Group(decor, "Bed", W(z.Center));
            b.rotation = Quaternion.Euler(0f, GardenSpots.BedYaw, 0f);   // 17/12: cửa chòi cùng hướng cửa nhà gỗ (+X), tính cả 180° bộ khớp xoay thêm
            var block = new GameObject("BedHouseBlock");   // chỉ là vật cản (không vẽ): NavMesh khoét chỗ chòi
            block.transform.SetParent(obstacles, false);
            block.transform.position = b.position;
            block.transform.rotation = b.rotation;
            var col = block.AddComponent<BoxCollider>();
            if (PropModels.Mount("Zone_Bed", b) is PropMount m)   // model ngoài Resources/Garden/Props/Zone_Bed
            {
                Vector3 c = (m.Min + m.Max) * 0.5f;
                col.center = new Vector3(c.x, m.Height * 0.5f, c.z);
                col.size = new Vector3(Mathf.Max(0.5f, m.Size.x - 0.3f), m.Height, Mathf.Max(0.5f, m.Size.z - 0.45f));   // khung bao tính cả mái hiên: chặn đúng thân chòi, bé vẫn đứng trú dưới hiên
                BedNest = b.TransformPoint(new Vector3(c.x + NestInBox.x * m.Size.x, m.Min.y + NestInBox.y * m.Height, c.z + NestInBox.z * m.Size.z));
                return;
            }
            BedNest = b.TransformPoint(new Vector3(0f, 0.16f, 0f));   // chòi khối cũ: nằm giữa nệm hồng
            col.center = new Vector3(0f, 0.3f, 0f);
            col.size = new Vector3(2.3f, 0.6f, 2.3f);
            Prim.Make(PrimitiveType.Cylinder, b, new Vector3(0f, 0.06f, 0f), new Vector3(2.5f, 0.06f, 2.5f), Prim.Hex("#E8D9C4"));
            Prim.Make(PrimitiveType.Cylinder, b, new Vector3(0f, 0.13f, 0f), new Vector3(1.9f, 0.05f, 1.9f), Prim.Hex("#F2B8B0"), smoothness: 0.1f);
            Prim.Make(PrimitiveType.Sphere, b, new Vector3(0f, 0.22f, 0.75f), new Vector3(0.9f, 0.26f, 0.5f), Prim.Hex("#FFF4E6"));
        }

        /// <summary>Lòng khay đồ ăn trước nhà gỗ (thế giới): tô / đĩa món vừa chọn đặt ở đây. null = chưa dựng vườn.</summary>
        public static Vector3? TrayFloor { get; private set; }

        private const float TrayRadius = 0.46f, TrayFloorY = 0.045f;

        /// <summary>Đáy lòng khay của model FoodTray rỗng: 0,033 / 0,156 bề cao model (đo trong Blender 18/12).</summary>
        private const float TrayModelFloor = 0.37f;   // lòng khay gỗ (model 18/12, đo bằng Blender)

        /// <summary>Tô / đĩa đặt lệch khỏi tâm khay về phía bé (m): vẫn nằm trong vành (tô rộng ~0,21 m).</summary>
        public const float TrayDishInset = 0.22f;

        /// <summary>Lớp cho vùng chạm không phải vật cản (khay đồ ăn): nướng NavMesh bỏ lớp này, tia chạm (lớp mặc định) vẫn trúng.</summary>
        public const int TapOnlyLayer = 30;

        /// <summary>Khay gỗ tròn thấp: đáy ván ghép + vành 14 thanh gỗ, lòng khay sáng hơn, vài cọng rơm lót.</summary>
        private static void BuildTray(Transform t)
        {
            Color wood = Prim.Hex("#9A6A43"), woodLight = Prim.Hex("#C9925E"), band = Prim.Hex("#6E4A2E");
            Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0f, 0.02f, 0f), new Vector3(TrayRadius * 2f, 0.02f, TrayRadius * 2f), wood, smoothness: 0.2f, name: "TrayBase");
            Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0f, TrayFloorY - 0.004f, 0f), new Vector3(TrayRadius * 1.8f, 0.004f, TrayRadius * 1.8f), woodLight, smoothness: 0.15f, name: "TrayFloor");
            for (int k = 0; k < 3; k++)   // khe ván đáy
                Prim.Make(PrimitiveType.Cube, t, new Vector3((k - 1) * 0.22f, TrayFloorY - 0.001f, 0f), new Vector3(0.012f, 0.003f, TrayRadius * 1.55f), band);
            const int staves = 14;
            for (int i = 0; i < staves; i++)   // vành khay: thanh gỗ đứng xếp vòng
            {
                float a = i * Mathf.PI * 2f / staves;
                var pos = new Vector3(Mathf.Cos(a) * TrayRadius * 0.94f, 0.07f, Mathf.Sin(a) * TrayRadius * 0.94f);
                Prim.Make(PrimitiveType.Cube, t, pos, new Vector3(0.05f, 0.1f, TrayRadius * 2f * Mathf.PI / staves + 0.012f),
                          i % 2 == 0 ? wood : Color.Lerp(wood, woodLight, 0.35f), smoothness: 0.2f, rotation: Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f));
            }
            Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0f, 0.085f, 0f), new Vector3(TrayRadius * 2.02f, 0.008f, TrayRadius * 2.02f), band, smoothness: 0.3f, name: "TrayBand");   // đai quanh vành
        }

        private static FoodSourceView BuildFoodHut(GardenZone z, Transform obstacles, Transform decor, bool flat)
        {
            if (flat)   // chòi khối cũ (vườn phẳng); vườn 3D: nhà gỗ do GardenScenery dựng (cùng tên "FoodHut")
            {
                Transform hut = Prim.Group(obstacles, "FoodHut", W(z.Center + new NVec2(-0.6f, 0.2f)));
                Prim.Make(PrimitiveType.Cube, hut, new Vector3(0f, 0.85f, 0f), new Vector3(2.2f, 1.7f, 2f), Wood, keepCollider: true);
                Prim.Make(PrimitiveType.Cube, hut, new Vector3(1.11f, 0.6f, 0f), new Vector3(0.04f, 1.1f, 0.7f), WoodDark);   // cửa nhìn ra vườn
                foreach (float s in new[] { 1f, -1f })   // mái chữ A
                    Prim.Make(PrimitiveType.Cube, hut, new Vector3(0.62f * s, 2.0f, 0f), new Vector3(1.55f, 0.12f, 2.4f), Prim.Hex("#D9534F"),
                              rotation: Quaternion.Euler(0f, 0f, -32f * s));
            }
            // khay đồ ăn: khay gỗ tròn thấp, TRỐNG (Dat 17/12: "khay ăn thì bỏ táo đi, vì cho ăn nhiều loại, fill thẳng đồ ăn vào khay này").
            // Chạm để chọn món; món chọn hiện ngay trong lòng khay (TrayFloor). Khay không chặn NavMesh để bé đứng sát mép cúi vào ăn;
            // vùng chạm (trigger) to hơn khay cho dễ chạm. 18/12: model FoodTray (GLB raw-glb #35) đã bỏ táo + lấp đáy gỗ trong Blender
            // (khay rỗng thật, có ảnh màu); thiếu file thì dựng khay khối như cũ.
            NVec2 trayPos = GardenSpots.FoodTray(z);
            var tray = new GameObject("FoodTray");
            tray.transform.SetParent(decor, false);
            tray.transform.position = W(trayPos);
            var tap = new GameObject("TrayTap") { layer = TapOnlyLayer };   // lớp riêng: NavMesh bỏ qua, tia chạm vẫn trúng
            tap.transform.SetParent(tray.transform, false);
            var col = tap.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(1.1f, 0.6f, 1.1f);
            col.center = new Vector3(0f, 0.3f, 0f);
            float floorY = TrayFloorY;
            if (PropModels.Mount("FoodTray", tray.transform) is PropMount tm) floorY = tm.Height * TrayModelFloor;
            else BuildTray(tray.transform);
            TrayFloor = tray.transform.position + Vector3.up * floorY;
            return tray.AddComponent<FoodSourceView>();
        }

        private static void BuildPond(GardenZone z, Transform decor)
        {
            Transform p = Prim.Group(decor, "Pond", W(z.Center));
            float d = z.Radius * 2f;
            Prim.Make(PrimitiveType.Cylinder, p, new Vector3(0f, 0.015f, 0f), new Vector3(d, 0.015f, d), Prim.Hex("#5EC1E3"), smoothness: 0.92f);
            Prim.Make(PrimitiveType.Cylinder, p, new Vector3(0f, 0.02f, 0f), new Vector3(d * 0.72f, 0.015f, d * 0.72f), Prim.Hex("#3A9CC9"), smoothness: 0.95f);
            var rng = new System.Random(11);
            for (int i = 0; i < 18; i++)   // đá viền hồ
            {
                float a = i * Mathf.PI * 2f / 18f;
                float s = 0.35f + (float)rng.NextDouble() * 0.25f;
                Prim.Make(PrimitiveType.Sphere, p, new Vector3(Mathf.Cos(a) * z.Radius, 0.05f, Mathf.Sin(a) * z.Radius),
                          new Vector3(s, s * 0.55f, s), Stone, smoothness: 0.15f);
            }
            foreach (Vector3 lp in new[] { new Vector3(0.9f, 0.03f, 0.6f), new Vector3(-0.7f, 0.03f, -0.9f), new Vector3(-1.1f, 0.03f, 0.8f) })
                Prim.Make(PrimitiveType.Cylinder, p, lp, new Vector3(0.45f, 0.01f, 0.45f), Prim.Hex("#4E9A3F"), smoothness: 0.4f);
        }

        private static void BuildTraining(GardenZone z, Transform obstacles, Transform decor)
        {
            BuildMailbox(obstacles, GardenSpots.Mailbox);   // 16/12: hòm thư dời ra cạnh cổng vườn
            if (!PawAI.Core.Features.TrainingGround)   // tắt sân tập (DEV): không hình nộm, không nền đất; cổng đấu trường vẫn ở đó
            {
                BuildArenaGate(z, obstacles);
                return;
            }
            Transform t = Prim.Group(decor, "Training", W(z.Center));
            if (_flat)   // vườn 3D: nền đất nện đã tô trên mặt đất (sân sau)
                Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0f, 0.01f, 0f), new Vector3(z.Radius * 2f, 0.01f, z.Radius * 2f), Prim.Hex("#E3C88F"), smoothness: 0.05f);
            // 3 hình nộm: Easy / Normal / Hard (Phase 3 dùng để chọn cấp Bot)
            string[] colors = { "#7BC67B", "#F2C84B", "#E06A5A" };
            NVec2[] spots = GardenSpots.DummyOffsets;
            for (int i = 0; i < 3; i++)
            {
                Transform dummy = Prim.Group(obstacles, "Dummy" + i, W(z.Center + spots[i]));
                dummy.gameObject.AddComponent<TrainingDummyView>().Level = i;
                if (MountDummy(dummy, i)) continue;
                Prim.Make(PrimitiveType.Cylinder, dummy, new Vector3(0f, 0.6f, 0f), new Vector3(0.14f, 0.6f, 0.14f), Wood, keepCollider: true);
                Prim.Make(PrimitiveType.Capsule, dummy, new Vector3(0f, 1.25f, 0f), new Vector3(0.55f, 0.42f, 0.55f), Prim.Hex(colors[i]),
                          keepCollider: true);   // giữ collider để chạm trúng hình nộm
                Prim.Make(PrimitiveType.Sphere, dummy, new Vector3(0f, 1.85f, 0f), Vector3.one * 0.38f, Prim.Hex("#E8D9C4"));
            }
            BuildArenaGate(z, obstacles);
            BuildTrainingSign(z, obstacles);
        }

        // Walk_Signpost (đo trong Blender 24/12): cột giữa ±0,09 m, 2 cánh biển hai bên cao 1,26 → 1,52 m, chỗ viết được mỗi cánh rộng ~0,44 m quanh x = ±0,34,
        // mặt trước cánh ở z = -0,041 (cột nhô ra tới -0,095). Model cao 1,65 m
        private const float SignpostHeight = 1.65f, SignArmX = 0.34f, SignArmY = 1.39f, SignArmFace = 0.041f, SignScale = 1.4f;

        /// <summary>
        /// Biển gỗ đầu sân: "SÂN TẬP" ở cánh trái, "ĐẤU TRƯỜNG" ở cánh phải — chạm hình nộm / cổng / biển đều mở sảnh Tập luyện · 1vs1 · Leo tháp.
        /// 24/12 (Dat: "bảng chỉ đường ở đấu trường hiện text sai layout"): trước viết 2 dòng đè lên cây cột ở giữa.
        /// </summary>
        private static void BuildTrainingSign(GardenZone z, Transform obstacles)
        {
            Transform s = Prim.Group(obstacles, "TrainingSign", W(z.UsePoint + new NVec2(-1.9f, 0.5f)));
            s.localRotation = Quaternion.Euler(0f, 12f, 0f);
            s.gameObject.AddComponent<ArenaGateView>();   // chạm biển = mở sảnh như chạm cổng
            if (PropModels.Mount("Walk_Signpost", s) is PropMount sp)
            {
                s.localScale = Vector3.one * SignScale;   // to hơn biển ở đường dạo: đọc được từ camera vườn
                var col = s.gameObject.AddComponent<BoxCollider>();
                FitBox(col, sp, 1.4f, 0.4f);
                float k = sp.Height / SignpostHeight;
                SignText(s, new Vector3(-SignArmX * k, SignArmY * k, -(SignArmFace + 0.008f) * k), "SÂN\nTẬP", 0.105f * k, 0.44f * k);
                SignText(s, new Vector3(SignArmX * k, SignArmY * k, -(SignArmFace + 0.008f) * k), "ĐẤU\nTRƯỜNG", 0.105f * k, 0.44f * k);
                return;
            }
            foreach (float x in new[] { -0.75f, 0.75f })
                Prim.Make(PrimitiveType.Cylinder, s, new Vector3(x, 0.55f, 0f), new Vector3(0.1f, 0.55f, 0.1f), WoodDark, keepCollider: true);
            Prim.Make(PrimitiveType.Cube, s, new Vector3(0f, 1.0f, -0.05f), new Vector3(1.9f, 0.5f, 0.07f), Prim.Hex("#7A5230"), keepCollider: true);
            SignText(s, new Vector3(-0.47f, 1.0f, -0.1f), "SÂN\nTẬP", 0.2f, 0.85f);
            SignText(s, new Vector3(0.42f, 1.0f, -0.1f), "ĐẤU\nTRƯỜNG", 0.2f, 0.85f);
        }

        /// <summary>
        /// Chữ trên biển gỗ: 2 dòng khít, màu kem có bóng tối phía sau cho nổi trên vân gỗ. Đo khung chữ thật (đã có dấu) rồi canh đúng giữa cánh biển,
        /// dài hơn `maxWidth` thì tự nhỏ lại.
        /// </summary>
        private static void SignText(Transform sign, Vector3 at, string text, float height, float maxWidth)
        {
            TextMesh shade = MemorialView.Text3D(sign, at, text, height, Prim.Hex("#24140A"), FontStyle.Normal);
            TextMesh face = MemorialView.Text3D(sign, at + new Vector3(0f, 0f, -0.002f), text, height, Prim.Hex("#FFF1D0"), FontStyle.Normal);
            shade.lineSpacing = face.lineSpacing = 0.62f;   // Baloo 2 chừa khoảng dòng rất rộng (1,6 lần cỡ chữ)
            var r = face.GetComponent<MeshRenderer>();
            if (r != null)
            {
                r.sortingOrder = 1;   // luôn vẽ sau bóng chữ
                Bounds b = r.bounds;
                float unit = Mathf.Max(1e-3f, sign.lossyScale.y);
                if (b.size.y > 1e-3f)
                {
                    float fit = Mathf.Min(1f, maxWidth * unit / Mathf.Max(1e-3f, b.size.x));
                    shade.transform.localScale = face.transform.localScale = Vector3.one * fit;
                    at.y += (sign.TransformPoint(at).y - b.center.y) / unit * fit;
                }
            }
            face.transform.localPosition = at + new Vector3(0f, 0f, -0.002f);
            shade.transform.localPosition = at + new Vector3(0.05f, -0.06f, 0f) * height;
        }

        /// <summary>
        /// Cổng đấu trường ở sân sau, cạnh hòm thư (PvP 1vs1 G52 + Leo tháp G53; Dat 16/12 bật cả 2). Dựng cả khi sân tập đang gác.
        /// Tắt cả 2 cờ (Features.Pvp / Features.Tower) thì không dựng cổng.
        /// </summary>
        private static void BuildArenaGate(GardenZone z, Transform obstacles)
        {
            if (!PawAI.Core.Features.Pvp && !PawAI.Core.Features.Tower) return;
            Transform gate = Prim.Group(obstacles, "ArenaGate", W(z.Center + GardenSpots.ArenaGateOffset));
            gate.gameObject.AddComponent<ArenaGateView>();   // 2 cột có collider => chạm trúng cổng
            if (PropModels.Mount("ArenaGate", gate) is PropMount gm)   // model ngoài: 2 cột vật cản ở 2 mép cổng, giữa vẫn đi qua được
            {
                foreach (float x in new[] { gm.Min.x + 0.2f, gm.Max.x - 0.2f })
                {
                    var pc = gate.gameObject.AddComponent<BoxCollider>();
                    pc.center = new Vector3(x, gm.Height * 0.5f, 0f);
                    pc.size = new Vector3(0.4f, gm.Height, Mathf.Max(0.4f, gm.Size.z));
                }
            }
            else BuildGateCode(gate);
        }

        private static void BuildGateCode(Transform gate)
        {
            foreach (float s in new[] { -1.3f, 1.3f })
                Prim.Make(PrimitiveType.Cylinder, gate, new Vector3(s, 1.2f, 0f), new Vector3(0.3f, 1.2f, 0.3f), Prim.Hex("#9AA0A6"), keepCollider: true);
            Prim.Make(PrimitiveType.Cube, gate, new Vector3(0f, 2.45f, 0f), new Vector3(3.2f, 0.3f, 0.4f), Prim.Hex("#7E8389"));
            Prim.Make(PrimitiveType.Cube, gate, new Vector3(0f, 1.95f, 0f), new Vector3(1.6f, 0.5f, 0.05f), Prim.Hex("#C0392B"));
        }

        /// <summary>
        /// Hình nộm model ngoài: Dummy_1 / Dummy_2 riêng nếu có (và đủ cả 2), không thì cả 3 dùng chung Dummy_0, quàng khăn 3 màu Dễ / Thường / Khó
        /// (23/12: trước phủ màu cả người nên vải bố nhìn như đất sét hồng). false = không có model, dựng bằng code.
        /// </summary>
        private static bool MountDummy(Transform dummy, int level)
        {
            PropMount m = DummyModel(dummy, level);
            if (m == null) return false;
            var col = dummy.gameObject.AddComponent<BoxCollider>();   // chạm trúng + vật cản NavMesh
            FitBox(col, m, 0.6f, 0.6f);
            return true;
        }

        /// <summary>Model hình nộm + khăn theo mức (sân tập và trận tập dùng chung). null = không có file model.</summary>
        public static PropMount DummyModel(Transform dummy, int level)
        {
            bool own = PropModels.Has("Dummy_1") && PropModels.Has("Dummy_2");
            PropMount m = PropModels.Mount(own ? "Dummy_" + level : "Dummy_0", dummy);
            if (m != null && !own) SceneryUnity.Spawn(DressingGen.Scarf(level, m.Height), dummy, "Scarf");
            return m;
        }

        /// <summary>Collider hộp ôm model đã khớp (đáy ở 0), bề ngang / sâu không nhỏ hơn mức tối thiểu cho dễ chạm.</summary>
        private static void FitBox(BoxCollider col, PropMount m, float minX, float minZ)
        {
            Vector3 c = (m.Min + m.Max) * 0.5f;
            col.center = new Vector3(c.x, m.Height * 0.5f, c.z);
            col.size = new Vector3(Mathf.Max(minX, m.Size.x), m.Height, Mathf.Max(minZ, m.Size.z));
        }

        /// <summary>Hòm thư: cột gỗ, thân xanh mái tròn, cờ đỏ, phong thư trắng thò ra ở cửa (mặt cửa nhìn về camera).</summary>
        private static void BuildMailbox(Transform obstacles, NVec2 at)
        {
            Transform m = Prim.Group(obstacles, "Mailbox", W(at));
            m.localRotation = Quaternion.Euler(0f, -15f, 0f);
            m.gameObject.AddComponent<MailboxView>();
            var col = m.gameObject.AddComponent<BoxCollider>();   // vừa để chạm trúng, vừa là vật cản NavMesh
            col.center = new Vector3(0f, 0.75f, 0f);
            col.size = new Vector3(0.8f, 1.5f, 1.0f);
            if (PropModels.Mount("Mailbox", m) is PropMount mm)   // model ngoài: cờ là phần "Flag" của model (gốc ở chân cán), thiếu thì gắn cờ code
            {
                FitBox(col, mm, 0.8f, 1.0f);
                if (mm.Part("Flag") is Transform part && part.GetComponent<Renderer>() is Renderer fr)
                {
                    // cờ của model: bọc vào khung "Flag" gốc ở chân cờ (trục phần trong FBX có thể xoay khi nhập, MailboxFlag xoay khung này)
                    Bounds b = fr.bounds;
                    Transform pivot = new GameObject("Flag").transform;
                    pivot.SetParent(m, false);
                    pivot.position = new Vector3(b.center.x, b.min.y, b.center.z);
                    part.name = "FlagMesh";
                    part.SetParent(pivot, true);
                }
                else BuildMailboxFlag(m, new Vector3(mm.Max.x + 0.02f, mm.Height * 0.8f, 0.1f));
                return;
            }
            Color blue = Prim.Hex("#4A90D9");
            Prim.Make(PrimitiveType.Cube, m, new Vector3(0f, 0.5f, 0f), new Vector3(0.12f, 1.0f, 0.12f), WoodDark);
            Prim.Make(PrimitiveType.Cube, m, new Vector3(0f, 1.12f, 0f), new Vector3(0.46f, 0.3f, 0.7f), blue, smoothness: 0.45f);
            Prim.Make(PrimitiveType.Cylinder, m, new Vector3(0f, 1.27f, 0f), new Vector3(0.46f, 0.35f, 0.46f), blue, smoothness: 0.45f,
                      rotation: Quaternion.Euler(90f, 0f, 0f));   // mái tròn (nửa trên của trụ nằm ngang)
            Prim.Make(PrimitiveType.Cube, m, new Vector3(0f, 1.16f, -0.36f), new Vector3(0.42f, 0.36f, 0.02f), Prim.Hex("#3A78BE"));   // cửa
            Prim.Make(PrimitiveType.Cube, m, new Vector3(0f, 1.38f, -0.37f), new Vector3(0.28f, 0.16f, 0.02f), Color.white);   // phong thư
            BuildMailboxFlag(m, new Vector3(0.26f, 1.2f, 0.12f));
        }

        private static void BuildMailboxFlag(Transform m, Vector3 at)
        {
            Transform flag = Prim.Group(m, "Flag", at);   // xoay quanh chân cán: dựng = có quà (MailboxFlag)
            Prim.Make(PrimitiveType.Cube, flag, new Vector3(0f, 0.15f, 0f), new Vector3(0.03f, 0.34f, 0.03f), WoodDark);   // cán cờ
            Prim.Make(PrimitiveType.Cube, flag, new Vector3(0.01f, 0.26f, -0.1f), new Vector3(0.02f, 0.12f, 0.18f), Prim.Hex("#E2463F"));   // cờ
        }

        private static void BuildMemorial(GardenZone z, Transform obstacles, Transform decor)
        {
            Transform m = Prim.Group(obstacles, "Memorial", W(z.Center));
            Prim.Make(PrimitiveType.Cube, m, new Vector3(0f, 0.06f, 0f), new Vector3(1.2f, 0.12f, 0.7f), Stone);
            Prim.Make(PrimitiveType.Cube, m, new Vector3(0f, 0.55f, 0f), new Vector3(0.75f, 0.9f, 0.22f), Prim.Hex("#C2C2BA"),
                      keepCollider: true, rotation: Quaternion.Euler(0f, -25f, 2f));
            string[] flowers = { "#F7C6D9", "#FFFFFF", "#F2C84B", "#F7C6D9", "#B39DDB" };
            for (int i = 0; i < flowers.Length; i++)
                Prim.Make(PrimitiveType.Sphere, decor, W(z.Center + new NVec2(-0.6f + 0.3f * i, -0.55f), 0.08f), Vector3.one * 0.14f, Prim.Hex(flowers[i]));
        }

        /// <summary>Quầy hàng gỗ mái bạt sọc, biển "QUẦY HÀNG" + đồng Coin, trên quầy bày lọ thuốc / bánh / lon nước.</summary>
        private static void BuildShop(GardenZone z, Transform obstacles)
        {
            if (z == null) return;
            Transform s = Prim.Group(obstacles, "ShopStall", W(z.Center));
            s.localRotation = Quaternion.Euler(0f, z.Center.X < 0f ? -20f : 20f, 0f);   // mặt quầy nhìn về camera, hơi nghiêng vào giữa vườn
            s.gameObject.AddComponent<ShopStallView>();
            var col = s.gameObject.AddComponent<BoxCollider>();   // 1 hộp: vừa để chạm trúng, vừa là vật cản cho NavMesh
            col.center = new Vector3(0f, 1.3f, 0f);
            col.size = new Vector3(2.4f, 2.6f, 1.3f);
            if (PropModels.Mount("Zone_Shop", s) is PropMount shop)   // model ngoài: quầy + mái + hàng bày + biển trong 1 model
            {
                FitBox(col, shop, 2.4f, 1.3f);
                return;
            }
            Color red = Prim.Hex("#E2463F"), cream = Prim.Hex("#FFF4E6");

            // quầy gỗ + mặt quầy + dải màu mặt trước
            Prim.Make(PrimitiveType.Cube, s, new Vector3(0f, 0.45f, 0f), new Vector3(2.0f, 0.9f, 0.8f), Wood);
            Prim.Make(PrimitiveType.Cube, s, new Vector3(0f, 0.93f, -0.03f), new Vector3(2.2f, 0.07f, 0.95f), WoodDark);
            Prim.Make(PrimitiveType.Cube, s, new Vector3(0f, 0.5f, -0.41f), new Vector3(1.9f, 0.32f, 0.02f), Prim.Hex("#6FC2B0"));
            foreach (float x in new[] { -1f, 1f })   // 4 cột, cột sau cao hơn để mái nghiêng về trước
            {
                Prim.Make(PrimitiveType.Cylinder, s, new Vector3(x, 1.2f, -0.38f), new Vector3(0.08f, 1.2f, 0.08f), WoodDark);
                Prim.Make(PrimitiveType.Cylinder, s, new Vector3(x, 1.3f, 0.38f), new Vector3(0.08f, 1.3f, 0.08f), WoodDark);
            }
            // mái bạt sọc đỏ trắng (mép trước thấp hơn) + diềm hạt tròn
            for (int i = 0; i < 5; i++)
                Prim.Make(PrimitiveType.Cube, s, new Vector3(-0.92f + i * 0.46f, 2.5f, 0f), new Vector3(0.46f, 0.05f, 1.25f),
                          i % 2 == 0 ? red : cream, rotation: Quaternion.Euler(-14f, 0f, 0f));
            for (int i = 0; i < 9; i++)
                Prim.Make(PrimitiveType.Sphere, s, new Vector3(-1f + i * 0.25f, 2.31f, -0.62f), Vector3.one * 0.12f, i % 2 == 0 ? red : cream);

            // biển hiệu ngửa nhẹ về phía camera (camera nhìn chéo từ trên xuống)
            Transform sign = Prim.Group(s, "Sign", new Vector3(0f, 2.95f, 0.1f));
            sign.localRotation = Quaternion.Euler(25f, 0f, 0f);
            Prim.Make(PrimitiveType.Cube, sign, Vector3.zero, new Vector3(1.8f, 0.42f, 0.06f), cream);
            Prim.Make(PrimitiveType.Cube, sign, new Vector3(0f, 0f, 0.01f), new Vector3(1.9f, 0.5f, 0.04f), WoodDark);
            MemorialView.Text3D(sign, new Vector3(-0.14f, 0f, -0.05f), "QUẦY HÀNG", 0.2f, Prim.Hex("#7A3B2E"), FontStyle.Bold);
            Prim.Make(PrimitiveType.Cylinder, sign, new Vector3(0.68f, 0f, -0.05f), new Vector3(0.28f, 0.02f, 0.28f), Prim.Hex("#F2C84B"),
                      smoothness: 0.85f, rotation: Quaternion.Euler(90f, 0f, 0f));   // đồng Coin
            foreach (float x in new[] { -0.6f, 0.6f })
                Prim.Make(PrimitiveType.Cylinder, s, new Vector3(x, 2.63f, 0.1f), new Vector3(0.04f, 0.11f, 0.04f), WoodDark);

            // hàng bày trên quầy: lọ thuốc (nắp đỏ, chữ thập đỏ), bánh hồng có quả anh đào, lon nước tăng lực
            Prim.Make(PrimitiveType.Cylinder, s, new Vector3(-0.62f, 1.1f, -0.1f), new Vector3(0.16f, 0.13f, 0.16f), Color.white, smoothness: 0.6f);
            Prim.Make(PrimitiveType.Cylinder, s, new Vector3(-0.62f, 1.25f, -0.1f), new Vector3(0.17f, 0.04f, 0.17f), red);
            Prim.Make(PrimitiveType.Cube, s, new Vector3(-0.62f, 1.1f, -0.185f), new Vector3(0.08f, 0.025f, 0.01f), red);
            Prim.Make(PrimitiveType.Cube, s, new Vector3(-0.62f, 1.1f, -0.185f), new Vector3(0.025f, 0.08f, 0.01f), red);
            Prim.Make(PrimitiveType.Cylinder, s, new Vector3(0f, 1.04f, -0.1f), new Vector3(0.3f, 0.07f, 0.3f), Prim.Hex("#F7C6D9"));
            Prim.Make(PrimitiveType.Cylinder, s, new Vector3(0f, 1.12f, -0.1f), new Vector3(0.31f, 0.015f, 0.31f), Color.white);
            Prim.Make(PrimitiveType.Sphere, s, new Vector3(0f, 1.17f, -0.1f), Vector3.one * 0.08f, red, smoothness: 0.7f);
            Prim.Make(PrimitiveType.Cylinder, s, new Vector3(0.6f, 1.1f, -0.1f), new Vector3(0.12f, 0.13f, 0.12f), Prim.Hex("#B5E655"), smoothness: 0.75f);
            Prim.Make(PrimitiveType.Cylinder, s, new Vector3(0.6f, 1.12f, -0.1f), new Vector3(0.125f, 0.03f, 0.125f), Prim.Hex("#2E86C1"), smoothness: 0.75f);
        }

        /// <summary>Cây của vườn khối cũ: (x, cỡ, z). Vườn 3D (Phase 21) dùng GardenScenery.Trees (có chỗ chim đậu thật trên cành).</summary>
        public static readonly Vector3[] Trees =
        {
            new Vector3(-8.5f, 1.0f, -11f), new Vector3(8.4f, 1.1f, -10.5f), new Vector3(-8.7f, 0.9f, -5.5f),
            new Vector3(9f, 0.9f, 5f), new Vector3(-8.7f, 1.1f, 6.5f), new Vector3(-5f, 1f, 12.7f),
            new Vector3(4.7f, 1.2f, 13f), new Vector3(9f, 1f, 8.6f), new Vector3(-8.8f, 1f, 12.4f),
            new Vector3(4.6f, 0.9f, -11.6f), new Vector3(-4.4f, 1f, -11.8f),
        };

        private static void BuildTrees(Transform obstacles, Transform decor)
        {
            Vector3[] trees = Trees;
            string[] greens = { "#5FA84F", "#6FBF5C", "#4E9444" };
            for (int i = 0; i < trees.Length; i++)
            {
                Vector3 p = new Vector3(trees[i].x, 0f, trees[i].z);
                float s = trees[i].y;
                Transform t = Prim.Group(obstacles, "Tree" + i, p);
                Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0f, 0.8f * s, 0f), new Vector3(0.32f, 0.8f, 0.32f) * s, Prim.Hex("#8B5E3C"), keepCollider: true);
                Transform crown = Prim.Group(decor, "Crown" + i, p);
                Prim.Make(PrimitiveType.Sphere, crown, new Vector3(0f, 2.2f * s, 0f), Vector3.one * 2.0f * s, Prim.Hex(greens[i % 3]), smoothness: 0.1f);
                Prim.Make(PrimitiveType.Sphere, crown, new Vector3(0.55f * s, 2.7f * s, 0.2f), Vector3.one * 1.3f * s, Prim.Hex(greens[(i + 1) % 3]), smoothness: 0.1f);
                Prim.Make(PrimitiveType.Sphere, crown, new Vector3(-0.5f * s, 2.55f * s, -0.25f), Vector3.one * 1.2f * s, Prim.Hex(greens[(i + 2) % 3]), smoothness: 0.1f);
            }
        }

        private static void BuildFlowers(GardenLayout l, Transform decor)
        {
            var rng = new System.Random(7);
            string[] colors = { "#F7C6D9", "#FFFFFF", "#F2C84B", "#B39DDB", "#F29A9A" };
            Transform f = Prim.Group(decor, "Flowers");
            for (int i = 0; i < 70; i++)
            {
                var p = new NVec2(Mathf.Lerp(l.Min.X + 0.8f, l.Max.X - 0.8f, (float)rng.NextDouble()),
                                  Mathf.Lerp(l.Min.Y + 0.8f, l.Max.Y - 0.8f, (float)rng.NextDouble()));
                if (l.ZoneAt(p) != ZoneType.None || NVec2.Distance(p, l.PetSpawn) < 2.5f) continue;
                Prim.Make(PrimitiveType.Sphere, f, W(p, 0.07f), Vector3.one * (0.1f + (float)rng.NextDouble() * 0.08f), Prim.Hex(colors[i % colors.Length]));
                Prim.Make(PrimitiveType.Sphere, f, W(p + new NVec2(0.12f, 0.05f), 0.04f), new Vector3(0.14f, 0.05f, 0.1f), Prim.Hex("#5FA84F"));
            }
        }
    }
}
