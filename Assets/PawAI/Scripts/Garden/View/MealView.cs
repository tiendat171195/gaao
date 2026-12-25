using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Đồ đựng + món ăn trên mặt đất trong lúc bé ăn từ từ (Dat 16/12). Dựng tạm bằng khối (model Hunyuan sau: Docs/MEAL_MODELS_TODO.md):
    ///  * tô hạt: đống hạt vơi dần từng ngụm, tô trống thì lộ đáy;
    ///  * đĩa cá: con cá bị gặm từ đuôi lên đầu, hết thì còn bộ xương;
    ///  * đĩa táo: 4 miếng táo cắt, cắn hết từng miếng, còn cái lõi;
    ///  * chén sữa: mặt sữa hạ dần, mỗi lần liếm gợn tròn;
    ///  * cháo / món nấu: tô có món màu theo món, vơi dần; quả vườn: các miếng quả màu theo quả; bánh: 3 cái bánh.
    /// Vụn / giọt văng ra ngoài rơi xuống cỏ, nằm lại 1 lúc rồi tan. Ăn xong đồ đựng nằm lại vài giây rồi lặn xuống.
    /// </summary>
    public sealed class MealView : MonoBehaviour
    {
        private FoodKind _food;
        private Color _tint;
        private string _fruit;
        private readonly List<Transform> _pieces = new List<Transform>();   // phần ăn được, mất dần từ cuối danh sách
        private Transform _heap, _milk, _bones, _core, _ripple, _shrink;
        private Vector3 _milkScale, _milkPos, _shrinkScale;
        private bool _milkModel, _sinks;   // _sinks: món mềm trong lòng tô (cháo, pate) vơi dần từ trên xuống
        private float _portion = 1f, _rippleT = -1f, _fade, _fadeDelay, _nudgeT = -1f;
        private bool _fading;
        private Vector3 _nudgeFrom, _nudgeTo;
        private bool _inTray;

        /// <summary>Bán kính đồ đựng (để vụn văng ra ngoài mép).</summary>
        public float Radius { get; private set; } = 0.22f;

        /// <summary>Miệng đồ đựng (điểm bé cúi vào).</summary>
        public Vector3 Mouth => transform.position + Vector3.up * (_food == FoodKind.Milk ? 0.04f : 0.08f);

        public FoodKind Food => _food;

        /// <summary>Phần còn lại 0..1.</summary>
        public float Portion => _portion;

        /// <param name="fruit">Quả vườn: ô model của quả (PropCatalog.CropSlot) để bày quả thật lên đĩa; null = miếng cắt bằng khối tô màu `tint`.</param>
        public static MealView Create(Transform parent, FoodKind food, Vector3 ground, Color? tint = null, string fruit = null)
        {
            var go = new GameObject("Meal_" + food);
            go.transform.SetParent(parent, true);
            go.transform.position = GardenGround.Rest(ground, 0.16f);
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            MealView v = go.AddComponent<MealView>();
            v._food = food;
            v._tint = tint ?? DefaultTint(food);
            v._fruit = fruit;
            v.Build();
            v.SetPortion(1f);
            return v;
        }

        /// <summary>Đặt vào lòng khay, lệch về phía `from`; từ đó đẩy / xê dịch cũng không ra khỏi vành.</summary>
        public void PlaceInTray(Vector3 from)
        {
            _inTray = true;
            transform.position = GardenBuilder.TraySpot(from, Radius);
        }

        private static Color DefaultTint(FoodKind f)
        {
            switch (f)
            {
                case FoodKind.Kibble: return Prim.Hex("#B8743A");
                case FoodKind.Fish: return Prim.Hex("#C98B4F");
                case FoodKind.Apple: return Prim.Hex("#E2463F");
                case FoodKind.Milk: return Prim.Hex("#FFFDF4");
                case FoodKind.Porridge: return Prim.Hex("#FFF3D6");
                case FoodKind.Snack: return Prim.Hex("#D9A066");
                case FoodKind.Pate: return Prim.Hex("#C98A6E");   // pate: hồng nâu trên chén nông
                default: return Prim.Hex("#F2A65A");
            }
        }

        /// <summary>Màu vụn văng ra (theo món).</summary>
        public Color CrumbColor => _food == FoodKind.Fish ? Prim.Hex("#E7C9A0") : _food == FoodKind.Apple ? Prim.Hex("#FFE9B8") : _tint;

        // ------------------------------------------------------------------ dựng hình

        private void Build()
        {
            Transform t = transform;
            switch (FoodBook.Of(_food).Vessel)
            {
                case Vessel.Bowl when PropModels.Mount("Prop_FoodBowl", t) is PropMount bm:   // tô model ngoài (lòng tô ở 18% bề cao)
                    Radius = Mathf.Max(bm.Size.x, bm.Size.z) * 0.5f;
                    if (_food == FoodKind.Kibble || _food == FoodKind.Snack) BuildKibble(t, bm.Height * BowlFloor);
                    else if (!SoftFood(t, bm.Height * BowlFloor)) BuildHeap(t);
                    break;
                case Vessel.Saucer when PropModels.Mount("Prop_MilkSaucer", t) is PropMount sm:
                    Radius = Mathf.Max(sm.Size.x, sm.Size.z) * 0.5f;
                    if (SoftFood(t, sm.Height * 0.52f)) break;   // pate đặt trên lòng chén trắng (mặt "Milk" của model), không phải chén sữa
                    if (sm.Part("Milk") is Transform milk)
                    {
                        _milk = milk;   // mặt sữa của model: hạ + co tương đối (không ẩn: dưới mặt sữa là lỗ của chén)
                        _milkModel = true;
                        _milkScale = milk.localScale;
                        _milkPos = milk.localPosition;
                    }
                    else   // model chưa tách mặt sữa: đĩa sữa code trong lòng chén
                        _milk = Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0f, sm.Height * 0.55f, 0f), new Vector3(0.34f, 0.006f, 0.34f), _tint, smoothness: 0.85f,
                                          name: "Milk").transform;
                    _ripple = Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0f, sm.Height * 0.56f, 0f), new Vector3(0.1f, 0.002f, 0.1f), Color.white, smoothness: 0.9f).transform;
                    _ripple.gameObject.SetActive(false);
                    break;
                case Vessel.Plate when PropModels.Mount("Prop_FoodPlate", t) is PropMount pm:   // đĩa model ngoài: món đặt lên lòng đĩa
                    Radius = Mathf.Max(pm.Size.x, pm.Size.z) * 0.5f;
                    float top = pm.Height * PlateTop;
                    if (_food == FoodKind.Fish) BuildFish(t, top);
                    else if (_food == FoodKind.Snack) BuildCookies(t, top);
                    else BuildSlices(t, top);
                    break;
                case Vessel.Bowl:
                    Radius = 0.21f;
                    Color bowl = _food == FoodKind.Porridge ? Prim.Hex("#8D5A3B") : _food == FoodKind.Dish ? Prim.Hex("#E9E2D3") : Prim.Hex("#6FA8DC");
                    Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0f, 0.05f, 0f), new Vector3(0.42f, 0.05f, 0.42f), bowl, smoothness: 0.55f, name: "Bowl");
                    Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0f, 0.015f, 0f), new Vector3(0.32f, 0.015f, 0.32f), bowl * 0.8f, smoothness: 0.4f);   // chân tô
                    Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0f, 0.1f, 0f), new Vector3(0.44f, 0.006f, 0.44f), Color.Lerp(bowl, Color.white, 0.35f), smoothness: 0.6f);   // viền miệng
                    Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0f, 0.101f, 0f), new Vector3(0.36f, 0.006f, 0.36f), Prim.Hex("#F4EFE6"), smoothness: 0.6f, name: "Floor");   // lòng tô
                    if (_food == FoodKind.Kibble || _food == FoodKind.Snack) BuildKibble(t, 0.1f);
                    else BuildHeap(t);
                    break;
                case Vessel.Saucer:
                    Radius = 0.19f;
                    Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0f, 0.018f, 0f), new Vector3(0.4f, 0.018f, 0.4f), Prim.Hex("#F7F2EA"), smoothness: 0.65f, name: "Saucer");
                    Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0f, 0.038f, 0f), new Vector3(0.42f, 0.004f, 0.42f), Prim.Hex("#9CC5E8"), smoothness: 0.6f);   // viền xanh
                    _milk = Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0f, 0.04f, 0f), new Vector3(0.34f, 0.006f, 0.34f), _tint, smoothness: 0.85f, name: "Milk").transform;
                    _ripple = Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0f, 0.046f, 0f), new Vector3(0.1f, 0.002f, 0.1f), Color.white, smoothness: 0.9f).transform;
                    _ripple.gameObject.SetActive(false);
                    break;
                default:   // đĩa
                    Radius = 0.24f;
                    Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0f, 0.012f, 0f), new Vector3(0.5f, 0.012f, 0.5f), Prim.Hex("#F4EFE6"), smoothness: 0.65f, name: "Plate");
                    Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0f, 0.026f, 0f), new Vector3(0.52f, 0.003f, 0.52f), Prim.Hex("#E3B26B"), smoothness: 0.6f);   // viền
                    if (_food == FoodKind.Fish) BuildFish(t, 0.026f);
                    else if (_food == FoodKind.Snack) BuildCookies(t, 0.026f);
                    else BuildSlices(t, 0.026f);
                    break;
            }
        }

        /// <summary>Lòng tô model Prop_FoodBowl / mặt đĩa Prop_FoodPlate (tỉ lệ bề cao, đo bằng Blender 18/12).</summary>
        private const float BowlFloor = 0.18f, PlateTop = 0.34f;

        /// <summary>Món model ngoài đặt lên mặt `floor` của đồ đựng; phần Bite_0.. (đủ `bites` phần) thành các miếng mất dần, Bite_0 mất sau cùng.
        /// Không tách phần thì cả món co dần. null = không có model (dựng bằng code).</summary>
        private PropMount MountFood(Transform t, string slot, float floor, int bites)
        {
            Transform holder = Prim.Group(t, slot, new Vector3(0f, floor, 0f));
            if (!(PropModels.Mount(slot, holder) is PropMount m))
            {
                Destroy(holder.gameObject);
                return null;
            }
            for (int i = bites - 1; i >= 0; i--)
                if (m.Part("Bite_" + i) is Transform b) _pieces.Add(b);
            _pieces.Reverse();   // Bite_0 đầu danh sách (mất sau cùng)
            if (_pieces.Count == 0)
            {
                _shrink = holder;
                _shrinkScale = holder.localScale;
            }
            return m;
        }

        private void BuildKibble(Transform t, float floor)
        {
            if (_food == FoodKind.Snack)
            {
                BuildCookies(t, floor);
                return;
            }
            if (MountFood(t, "Prop_Kibble", floor, 6) != null) return;   // đống hạt model: Bite_0 đáy .. Bite_5 đỉnh (đỉnh mất trước)
            var rng = new System.Random(7);
            for (int i = 0; i < 26; i++)   // hạt xếp thành đống: hạt trên đỉnh mất trước
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt((float)rng.NextDouble()) * 0.15f;
                float y = floor + 0.01f + (0.15f - r) * 0.35f + (float)rng.NextDouble() * 0.02f;
                Color c = Color.Lerp(_tint, i % 3 == 0 ? Prim.Hex("#8A5429") : Prim.Hex("#D69A5B"), 0.35f);
                _pieces.Add(Prim.Make(i % 2 == 0 ? PrimitiveType.Sphere : PrimitiveType.Cube, t, new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r),
                                      Vector3.one * (0.035f + (float)rng.NextDouble() * 0.012f), c, smoothness: 0.3f,
                                      rotation: Quaternion.Euler(rng.Next(360), rng.Next(360), 0f)).transform);
            }
            _pieces.Sort((x, y) => x.localPosition.y.CompareTo(y.localPosition.y));   // thấp trước, cao sau (cuối danh sách mất trước)
        }

        /// <summary>Cháo / pate bằng model trong lòng tô: vơi dần (mặt hạ xuống, thu vào theo lòng tô).</summary>
        private bool SoftFood(Transform t, float floor)
        {
            string slot = _food == FoodKind.Porridge ? "Prop_Porridge" : _food == FoodKind.Pate ? "Prop_Pate" : null;
            if (slot == null || MountFood(t, slot, floor, 0) == null) return false;
            _sinks = true;
            return true;
        }

        private void BuildHeap(Transform t)
        {
            _heap = Prim.Make(PrimitiveType.Sphere, t, new Vector3(0f, 0.1f, 0f), new Vector3(0.34f, 0.09f, 0.34f), _tint, smoothness: 0.45f, name: "Heap").transform;
            if (_food == FoodKind.Porridge)   // hành lá
                Prim.Make(PrimitiveType.Sphere, _heap, new Vector3(0.12f, 0.45f, 0.05f), new Vector3(0.15f, 0.2f, 0.15f), Prim.Hex("#7CC36B"));
            else if (_food == FoodKind.Dish)   // vài miếng nổi trên món
                for (int i = 0; i < 4; i++)
                    Prim.Make(PrimitiveType.Cube, _heap, new Vector3(Mathf.Cos(i * 1.7f) * 0.25f, 0.42f, Mathf.Sin(i * 1.7f) * 0.25f), Vector3.one * 0.16f,
                              Color.Lerp(_tint, Color.white, 0.3f), rotation: Quaternion.Euler(0f, i * 40f, 20f));
        }

        private void BuildFish(Transform t, float floor)
        {
            if (MountFood(t, "Prop_Fish", floor, 5) is PropMount fm)   // cá model: Bite_0 đuôi .. Bite_4 đầu, đuôi mất trước
            {
                _pieces.Reverse();
                BuildBones(t, floor);
                if (fm.Part("Bite_0") is Transform tip && t.InverseTransformPoint(tip.position).x > 0f)
                    _bones.localRotation = Quaternion.Euler(0f, 180f, 0f);   // game quay model cho mặt trước nhìn camera: đuôi sang +x thì xương quay theo
                return;
            }
            // cá nằm dọc đĩa: đuôi (−x) → đầu (+x); khúc thân mất dần từ đuôi
            Color skin = _tint, belly = Prim.Hex("#F1D6AE");
            Transform tail = Prim.Group(t, "Tail", new Vector3(-0.19f, 0.045f, 0f));
            Prim.Make(PrimitiveType.Cube, tail, Vector3.zero, new Vector3(0.08f, 0.012f, 0.1f), skin * 0.9f, rotation: Quaternion.Euler(0f, 45f, 0f));
            _pieces.Add(tail);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.13f + i * 0.07f, w = 0.075f + 0.02f * Mathf.Sin((i + 1) / 5f * Mathf.PI);
                Transform seg = Prim.Group(t, "Body" + i, new Vector3(x, 0.05f, 0f));
                Prim.Make(PrimitiveType.Sphere, seg, Vector3.zero, new Vector3(0.085f, 0.05f, w), skin, smoothness: 0.5f);
                Prim.Make(PrimitiveType.Sphere, seg, new Vector3(0f, -0.012f, 0f), new Vector3(0.08f, 0.035f, w * 0.85f), belly, smoothness: 0.4f);
                Prim.Make(PrimitiveType.Cube, seg, new Vector3(0f, 0.022f, 0f), new Vector3(0.012f, 0.008f, w * 0.7f), skin * 0.7f);   // vệt nướng
                _pieces.Add(seg);
            }
            Transform head = Prim.Group(t, "Head", new Vector3(0.17f, 0.05f, 0f));
            Prim.Make(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.09f, 0.055f, 0.075f), skin, smoothness: 0.5f);
            Prim.Make(PrimitiveType.Sphere, head, new Vector3(0.02f, 0.012f, 0.032f), Vector3.one * 0.014f, Prim.Hex("#2B2B2B"), smoothness: 0.9f);
            _pieces.Add(head);
            _pieces.Reverse();   // cuối danh sách (mất trước) là đuôi
            BuildBones(t, floor);
        }

        /// <summary>Bộ xương cá: hiện dần theo chỗ thịt đã mất (đuôi −x, đầu +x).</summary>
        private void BuildBones(Transform t, float floor)
        {
            _bones = Prim.Group(t, "Bones", new Vector3(0f, floor + 0.004f, 0f));
            Color bone = Prim.Hex("#F6F1E4");
            Prim.Make(PrimitiveType.Cylinder, _bones, Vector3.zero, new Vector3(0.012f, 0.17f, 0.012f), bone, rotation: Quaternion.Euler(0f, 0f, 90f));
            for (int i = 0; i < 5; i++)
                Prim.Make(PrimitiveType.Cube, _bones, new Vector3(-0.12f + i * 0.055f, 0f, 0f), new Vector3(0.008f, 0.006f, 0.09f - 0.01f * Mathf.Abs(i - 2)), bone);
            Prim.Make(PrimitiveType.Cube, _bones, new Vector3(-0.19f, 0f, 0f), new Vector3(0.05f, 0.006f, 0.07f), bone, rotation: Quaternion.Euler(0f, 45f, 0f));
        }

        /// <summary>Quả vườn bày trên đĩa bằng model quả thật: dâu / việt quất xếp vòng, cà rốt nằm cạnh nhau, bí nhỏ chụm lại; ăn hết quả nào mất quả đó.</summary>
        private bool BuildFruit(Transform t, float floor)
        {
            if (_fruit == null || !PropModels.Has(_fruit)) return false;
            bool carrot = _fruit == "Prop_Carrot", pumpkin = _fruit == "Prop_Pumpkin";
            int n = pumpkin ? 3 : carrot ? 4 : 5;
            var rng = new System.Random(11);
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f + 0.5f, r = pumpkin ? 0.075f : 0.092f, wild = (float)rng.NextDouble();
                Vector3 at = carrot ? new Vector3((i - 1.5f) * 0.062f, floor + 0.026f, (wild - 0.5f) * 0.04f)
                    : new Vector3(Mathf.Cos(a) * r, floor + (pumpkin ? 0.05f : 0.044f), Mathf.Sin(a) * r);
                Transform s = Prim.Group(t, "Fruit" + i, at);
                s.localRotation = carrot ? Quaternion.Euler(90f, 0f, (wild - 0.5f) * 26f) : pumpkin ? Quaternion.Euler(0f, wild * 360f, 0f) : Quaternion.Euler(72f + 30f * wild, a * Mathf.Rad2Deg, 0f);
                s.localScale = Vector3.one * (pumpkin ? 0.66f : 0.92f);
                PropModels.Mount(_fruit, s, i);
                _pieces.Add(s);
            }
            return true;
        }

        private void BuildSlices(Transform t, float floor)
        {
            if (_food == FoodKind.Fruit && BuildFruit(t, floor)) return;
            if (_food == FoodKind.Apple && MountFood(t, "Prop_AppleSlices", floor, 4) is PropMount am)   // táo model: 4 miếng + lõi
            {
                _core = am.Part("Core");
                return;
            }
            int n = 4;
            for (int i = 0; i < n; i++)   // miếng cắt hình múi cau xếp vòng
            {
                float a = i / (float)n * Mathf.PI * 2f + 0.4f;
                Transform s = Prim.Group(t, "Slice" + i, new Vector3(Mathf.Cos(a) * 0.1f, floor + 0.014f, Mathf.Sin(a) * 0.1f));
                s.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                Prim.Make(PrimitiveType.Sphere, s, Vector3.zero, new Vector3(0.12f, 0.05f, 0.06f), Prim.Hex("#FFF1CF"), smoothness: 0.35f);   // ruột
                Prim.Make(PrimitiveType.Sphere, s, new Vector3(0.035f, 0.004f, 0f), new Vector3(0.06f, 0.052f, 0.062f), _tint, smoothness: 0.6f);   // vỏ
                _pieces.Add(s);
            }
            if (_food == FoodKind.Apple)
            {
                _core = Prim.Group(t, "Core", new Vector3(0f, floor + 0.024f, 0f));
                Prim.Make(PrimitiveType.Cylinder, _core, Vector3.zero, new Vector3(0.035f, 0.04f, 0.035f), Prim.Hex("#F5E6B8"));
                Prim.Make(PrimitiveType.Cube, _core, new Vector3(0f, 0.05f, 0f), new Vector3(0.008f, 0.03f, 0.008f), Prim.Hex("#6B4A2B"));
            }
        }

        private void BuildCookies(Transform t, float floor)
        {
            if (MountFood(t, "Prop_Cookies", floor, 0) != null) return;   // bánh model: cả đống co dần
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.1f;
                _pieces.Add(Prim.Make(PrimitiveType.Cylinder, t, new Vector3(Mathf.Cos(a) * 0.09f, floor + 0.009f + i * 0.012f, Mathf.Sin(a) * 0.09f),
                                      new Vector3(0.11f, 0.012f, 0.11f), _tint, smoothness: 0.3f).transform);
            }
        }

        // ------------------------------------------------------------------ ăn dần

        /// <summary>Đặt phần còn lại 0..1: ẩn bớt hạt / khúc cá / miếng quả, hạ mặt sữa, xẹp đống cháo; hiện xương / lõi khi gần hết.</summary>
        public void SetPortion(float portion)
        {
            _portion = Mathf.Clamp01(portion);
            if (_pieces.Count > 0)
            {
                int keep = Mathf.CeilToInt(_portion * _pieces.Count - 0.001f);
                for (int i = 0; i < _pieces.Count; i++)
                {
                    bool on = i < keep;
                    if (_pieces[i].gameObject.activeSelf != on)
                    {
                        _pieces[i].gameObject.SetActive(on);
                        if (!on && _food == FoodKind.Fish && _bones != null) _bones.gameObject.SetActive(true);
                    }
                }
            }
            if (_heap != null)
            {
                float k = Mathf.Lerp(0.15f, 1f, _portion);
                _heap.localScale = new Vector3(0.34f * Mathf.Lerp(0.55f, 1f, _portion), 0.09f * k, 0.34f * Mathf.Lerp(0.55f, 1f, _portion));
                _heap.localPosition = new Vector3(0f, 0.1f - 0.03f * (1f - _portion), 0f);
                _heap.gameObject.SetActive(_portion > 0.02f);
            }
            if (_shrink != null)
            {
                _shrink.localScale = _sinks ? Vector3.Scale(_shrinkScale, new Vector3(Mathf.Lerp(0.8f, 1f, _portion), Mathf.Lerp(0.18f, 1f, _portion), Mathf.Lerp(0.8f, 1f, _portion)))
                                            : _shrinkScale * Mathf.Lerp(0.35f, 1f, _portion);
                _shrink.gameObject.SetActive(_portion > 0.02f);
            }
            if (_milk != null && _milkModel)
            {
                float k = Mathf.Lerp(0.82f, 1f, _portion);
                _milk.localScale = _milkScale * k;   // co đều (trục phần trong FBX có thể đã xoay khi nhập, mặt sữa mỏng nên dày thêm không thấy)
                _milk.localPosition = _milkPos + _milk.parent.InverseTransformVector(Vector3.down * 0.018f * (1f - _portion));
            }
            else if (_milk != null)
            {
                float r = Mathf.Lerp(0.2f, 0.34f, _portion);
                _milk.localScale = new Vector3(r, 0.006f, r);
                _milk.localPosition = new Vector3(0f, Mathf.Lerp(0.02f, 0.04f, _portion), 0f);
                _milk.gameObject.SetActive(_portion > 0.02f);
            }
            if (_bones != null) _bones.gameObject.SetActive(_portion < 0.999f);
            if (_core != null) _core.gameObject.SetActive(_portion < 0.3f);
        }

        /// <summary>Lưỡi / mõm chạm món: mặt sữa gợn tròn, tô / đĩa rung nhẹ.</summary>
        public void Touch(bool hard)
        {
            if (_ripple != null && _portion > 0.02f)
            {
                _rippleT = 0f;
                _ripple.gameObject.SetActive(true);
            }
            if (hard) Nudge(0.025f);
        }

        /// <summary>Ăn vội: đẩy đồ đựng xê dịch 1 đoạn (rúc mặt liếm sạch tô).</summary>
        public void Nudge(float meters)
        {
            _nudgeFrom = transform.position;
            Vector3 dir = Random.insideUnitSphere;
            dir.y = 0f;
            _nudgeTo = _nudgeFrom + dir.normalized * meters;
            if (_inTray && GardenBuilder.TrayFloor is Vector3 c)   // trong khay: xô tới chạm vành là dừng
            {
                Vector3 off = _nudgeTo - c;
                off.y = 0f;
                float room = Mathf.Max(0f, GardenBuilder.TrayInner - Radius - 0.015f);
                if (off.magnitude > room) _nudgeTo = c + off.normalized * room;
            }
            _nudgeT = 0f;
        }

        /// <summary>Văng `count` vụn / giọt ra (xa hơn khi ăn vội). Vụn rơi xuống cỏ nằm lại rồi tan.</summary>
        public void Spill(int count, Vector3 mouth, bool far)
        {
            Color c = CrumbColor;
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Random.insideUnitSphere;
                dir.y = 0f;
                dir = dir.sqrMagnitude < 1e-4f ? Vector3.right : dir.normalized;
                float speed = far ? Random.Range(0.9f, 1.8f) : Random.Range(0.3f, 0.7f);
                Vector3 v = dir * speed + Vector3.up * Random.Range(0.8f, 1.6f);
                MealCrumb.Spawn(transform.parent, Vector3.Lerp(mouth, Mouth, 0.5f), v, c, _food == FoodKind.Milk || _food == FoodKind.Porridge,
                                transform.position.y);
            }
        }

        /// <summary>Ăn xong: đồ đựng nằm lại `delay` giây rồi lặn xuống đất (hoặc bỏ ngay nếu bé bỏ dở quá lâu).</summary>
        public void Finish(float delay)
        {
            _fading = true;
            _fadeDelay = Mathf.Max(0f, delay);
            _fade = 0f;
        }

        public bool Finishing => _fading;

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_rippleT >= 0f && _ripple != null)
            {
                _rippleT += dt / 0.45f;
                float r = Mathf.Lerp(0.04f, Mathf.Lerp(0.2f, 0.32f, _portion), _rippleT);
                _ripple.localScale = new Vector3(r, 0.002f, r);
                float my = _milk == null ? 0.046f : _milkModel ? transform.InverseTransformPoint(_milk.position).y + 0.004f : _milk.localPosition.y + 0.004f;
                _ripple.localPosition = new Vector3(0f, my, 0f);
                if (_rippleT >= 1f)
                {
                    _rippleT = -1f;
                    _ripple.gameObject.SetActive(false);
                }
            }
            if (_nudgeT >= 0f)
            {
                _nudgeT += dt / 0.25f;
                transform.position = Vector3.Lerp(_nudgeFrom, _nudgeTo, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_nudgeT)));
                transform.rotation *= Quaternion.Euler(0f, Mathf.Sin(_nudgeT * 12f) * 40f * dt, 0f);
                if (_nudgeT >= 1f) _nudgeT = -1f;
            }
            if (_fading)
            {
                if (_fadeDelay > 0f)
                {
                    _fadeDelay -= dt;
                    return;
                }
                _fade += dt / 0.8f;
                if (!_inTray) transform.position += Vector3.down * dt * 0.25f;   // trong khay thì chỉ thu nhỏ, không chìm xuyên đáy khay
                transform.localScale = Vector3.one * Mathf.Clamp01(1f - _fade);
                if (_fade >= 1f) Destroy(gameObject);
            }
        }
    }

    /// <summary>1 vụn hạt / giọt sữa văng ra ngoài: bay theo đường parabol, rơi xuống cỏ nằm lại ~15 giây rồi teo dần.</summary>
    public sealed class MealCrumb : MonoBehaviour
    {
        private Vector3 _v;
        private float _floor, _life, _size;
        private bool _landed, _drop;

        public static void Spawn(Transform parent, Vector3 at, Vector3 velocity, Color color, bool drop, float floorY)
        {
            float size = drop ? Random.Range(0.025f, 0.04f) : Random.Range(0.02f, 0.035f);
            GameObject g = Prim.Make(drop ? PrimitiveType.Sphere : PrimitiveType.Cube, parent, Vector3.zero, Vector3.one * size, color, smoothness: drop ? 0.8f : 0.3f,
                                     rotation: Quaternion.Euler(Random.Range(0f, 360f), Random.Range(0f, 360f), 0f), name: "Crumb");
            g.transform.position = at;
            var c = g.AddComponent<MealCrumb>();
            c._v = velocity;
            c._floor = floorY + size * 0.4f;
            c._size = size;
            c._drop = drop;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _life += dt;
            if (!_landed)
            {
                _v += new Vector3(0f, -9.81f, 0f) * dt;
                Vector3 p = transform.position + _v * dt;
                if (p.y <= _floor)
                {
                    p.y = _floor;
                    _landed = true;
                    if (_drop) transform.localScale = new Vector3(_size * 1.8f, _size * 0.25f, _size * 1.8f);   // giọt sữa loang thành vệt
                }
                transform.position = p;
                return;
            }
            if (_life > 15f)
            {
                float k = Mathf.Clamp01(1f - (_life - 15f) / 2f);
                transform.localScale *= Mathf.Lerp(1f, k, 0.2f);
                if (k <= 0f) Destroy(gameObject);
            }
        }
    }
}
