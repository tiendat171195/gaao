using System;
using PawAI.Core.Unity;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Sổ tay của bé (Phase 12): gốc cây nhỏ bên trái ổ ngủ, trên đặt cuốn sổ mở + trái tim lơ lửng.
    /// Có điều mới (quà, trò dạy được, kỷ niệm mới...) thì trái tim to + đập rộn ràng. Chạm = mở sổ tay.
    /// </summary>
    public sealed class PetBookStand : MonoBehaviour
    {
        public static readonly NVec2 Spot = GardenSpots.BookStand;

        private Transform _heart;
        private float _t, _news, _poll;
        private bool _hasNews;

        /// <summary>Có điều mới để xem không (App gắn). null = không.</summary>
        public Func<bool> HasNews { get; set; }

        public static PetBookStand Build(Transform obstacles, Action tapped)
        {
            Transform t = Prim.Group(obstacles, "PetBook", Spot.ToGarden());
            PropMount sm = PropModels.Mount("NotebookStump", t);   // model ngoài Resources/Garden/Props/NotebookStump (gốc cây + sổ)
            if (sm == null) BuildStump(t);
            else if (sm.StandIn) BuildBook(t, sm.Height);   // mượn gốc cây rêu Walk_MossStump: đặt sổ tay mở lên mặt gốc
            var stand = t.gameObject.AddComponent<PetBookStand>();
            stand._heart = Prim.Group(t, "Heart", new Vector3(0f, 0.95f, 0f));
            Color pink = Prim.Hex("#F06A8A");
            Material glow = MaterialFactory.Glow(pink * 1.4f);
            foreach (float s in new[] { -1f, 1f })
                Prim.Make(PrimitiveType.Sphere, stand._heart, new Vector3(0.07f * s, 0.03f, 0f), Vector3.one * 0.16f, pink).GetComponent<Renderer>().sharedMaterial = glow;
            Prim.Make(PrimitiveType.Cube, stand._heart, new Vector3(0f, -0.05f, 0f), new Vector3(0.16f, 0.16f, 0.1f), pink,
                      rotation: Quaternion.Euler(0f, 0f, 45f)).GetComponent<Renderer>().sharedMaterial = glow;
            var col = t.gameObject.AddComponent<BoxCollider>();   // chạm dễ hơn: cả gốc cây + trái tim
            col.size = new Vector3(0.9f, 1.25f, 0.9f);
            col.center = new Vector3(0f, 0.6f, 0f);
            t.gameObject.AddComponent<TapHandle>().Tapped = tapped;
            return stand;
        }

        /// <summary>Gốc cây + sổ tay mở bằng khối (khi không có model ngoài).</summary>
        private static void BuildStump(Transform t)
        {
            Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0f, 0.22f, 0f), new Vector3(0.62f, 0.22f, 0.62f), Prim.Hex("#8A6243"), keepCollider: true);
            Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0f, 0.445f, 0f), new Vector3(0.56f, 0.01f, 0.56f), Prim.Hex("#D8B98E"));
            BuildBook(t, 0.455f);
        }

        /// <summary>Sổ tay mở (bìa hồng, 2 trang, vài dòng chữ) nằm trên mặt gốc cây cao `top` m.</summary>
        private static void BuildBook(Transform t, float top)
        {
            float y = top - 0.455f;   // số gốc đo theo gốc cây khối cao 0,455 m
            Prim.Make(PrimitiveType.Cube, t, new Vector3(0f, 0.47f + y, 0f), new Vector3(0.5f, 0.03f, 0.36f), Prim.Hex("#D9536F"));   // bìa sổ
            Prim.Make(PrimitiveType.Cube, t, new Vector3(-0.115f, 0.5f + y, 0f), new Vector3(0.22f, 0.02f, 0.32f), Prim.Hex("#FFF8EC"),
                      rotation: Quaternion.Euler(0f, 0f, 8f));
            Prim.Make(PrimitiveType.Cube, t, new Vector3(0.115f, 0.5f + y, 0f), new Vector3(0.22f, 0.02f, 0.32f), Prim.Hex("#FFF8EC"),
                      rotation: Quaternion.Euler(0f, 0f, -8f));
            for (int i = 0; i < 3; i++)   // vài dòng chữ nguệch ngoạc
                Prim.Make(PrimitiveType.Cube, t, new Vector3(-0.115f, 0.513f + y, -0.08f + i * 0.08f), new Vector3(0.15f, 0.004f, 0.015f), Prim.Hex("#9C8E86"),
                          rotation: Quaternion.Euler(0f, 0f, 8f));
        }

        private void Update()
        {
            if (_heart == null) return;
            float dt = Time.deltaTime;
            _t += dt;
            if ((_poll -= dt) <= 0f)   // hỏi App nửa giây 1 lần là đủ (khỏi tạo rác mỗi frame)
            {
                _poll = 0.5f;
                _hasNews = HasNews != null && HasNews();
            }
            bool news = _hasNews;
            _news = Mathf.MoveTowards(_news, news ? 1f : 0f, dt * 2f);
            float beat = news ? Mathf.Pow(Mathf.Abs(Mathf.Sin(_t * 3.2f)), 6f) * 0.25f : 0f;
            _heart.localPosition = new Vector3(0f, 0.95f + Mathf.Sin(_t * 1.8f) * 0.05f, 0f);
            _heart.localRotation = Quaternion.Euler(0f, _t * 50f, 0f);
            _heart.localScale = Vector3.one * (Mathf.Lerp(0.6f, 1f, _news) + beat);
        }
    }

    /// <summary>
    /// Hộp quà bé tặng hôm nay (tình thân từ cấp Thân thiết, Phase 12.1): hộp nơ đặt trước ổ ngủ, thỉnh thoảng lắc lư gọi bạn.
    /// Chạm = mở quà (nắp bay lên, hộp nhỏ dần rồi biến mất).
    /// </summary>
    public sealed class GiftBoxView : MonoBehaviour
    {
        public static readonly NVec2 Spot = GardenSpots.GiftBox;

        private Transform _box, _lid;
        private float _t, _openT = -1f, _lidX, _lidY = 0.36f, _lidZ;

        public bool Opening => _openT >= 0f;

        public static GiftBoxView Create(Transform parent, Action tapped)
        {
            var go = new GameObject("GiftBox");
            go.transform.SetParent(parent, false);
            go.transform.position = Spot.ToGarden();
            var v = go.AddComponent<GiftBoxView>();
            v._box = Prim.Group(go.transform, "Box");
            if (v.MountModel()) { v.Finish(go, tapped); return v; }
            Color paper = Prim.Hex("#8FC9F2"), ribbon = Prim.Hex("#F2C84B");
            Prim.Make(PrimitiveType.Cube, v._box, new Vector3(0f, 0.17f, 0f), new Vector3(0.34f, 0.34f, 0.34f), paper, smoothness: 0.3f);
            Prim.Make(PrimitiveType.Cube, v._box, new Vector3(0f, 0.17f, 0f), new Vector3(0.36f, 0.35f, 0.07f), ribbon, smoothness: 0.6f);
            Prim.Make(PrimitiveType.Cube, v._box, new Vector3(0f, 0.17f, 0f), new Vector3(0.07f, 0.35f, 0.36f), ribbon, smoothness: 0.6f);
            v._lid = Prim.Group(v._box, "Lid", new Vector3(0f, 0.36f, 0f));
            Prim.Make(PrimitiveType.Cube, v._lid, Vector3.zero, new Vector3(0.39f, 0.06f, 0.39f), paper, smoothness: 0.3f);
            foreach (float s in new[] { -1f, 1f })   // nơ
                Prim.Make(PrimitiveType.Sphere, v._lid, new Vector3(0.06f * s, 0.07f, 0f), new Vector3(0.12f, 0.08f, 0.06f), ribbon, smoothness: 0.6f,
                          rotation: Quaternion.Euler(0f, 0f, 25f * s));
            v.Finish(go, tapped);
            return v;
        }

        private void Finish(GameObject go, Action tapped)
        {
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.6f, 0.7f, 0.6f);
            col.center = new Vector3(0f, 0.3f, 0f);
            go.AddComponent<TapHandle>().Tapped = tapped;
            go.AddComponent<PopIn>();
        }

        /// <summary>
        /// 18/12: model hộp quà (GiftBox). Phần "Lid" (nắp) được bọc trong nhóm xoay đặt ở tâm nắp để nắp bật lên như bản code;
        /// model không tách nắp thì cả hộp nhún rồi nhỏ dần, nắp là nhóm rỗng.
        /// </summary>
        private bool MountModel()
        {
            PropMount m = PropModels.Mount("GiftBox", _box);
            if (m == null) return false;
            Transform part = m.Part("Lid");
            Renderer r = part != null ? part.GetComponent<Renderer>() : null;
            Vector3 at = r != null ? _box.InverseTransformPoint(r.bounds.center) : new Vector3(0f, m.Height, 0f);
            _lid = new GameObject("Lid").transform;
            _lid.SetParent(_box, false);
            _lid.localPosition = at;
            if (part != null) part.SetParent(_lid, true);
            _lidX = at.x; _lidY = at.y; _lidZ = at.z;
            return true;
        }

        /// <summary>Mở quà: nắp bật lên xoay tít, hộp nhún rồi nhỏ dần, tự hủy.</summary>
        public void Open()
        {
            if (Opening) return;
            _openT = 0f;
            Collider c = GetComponent<Collider>();
            if (c != null) Destroy(c);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _t += dt;
            if (_openT >= 0f)
            {
                _openT += dt;
                _lid.localPosition = new Vector3(_lidX, _lidY + _openT * 2.2f, _lidZ);
                _lid.localRotation = Quaternion.Euler(_openT * 300f, _openT * 500f, 0f);
                float k = Mathf.Clamp01((_openT - 0.25f) / 0.45f);
                _box.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(Mathf.Min(1f, _openT / 0.25f) * Mathf.PI)) * (1f - k);
                if (_openT >= 0.75f) Destroy(gameObject);
                return;
            }
            float cycle = _t % 2.6f;   // lắc lư gọi bạn mỗi 2,6 giây
            float wob = cycle < 0.5f ? Mathf.Sin(cycle / 0.5f * Mathf.PI * 3f) * 9f * (1f - cycle / 0.5f) : 0f;
            _box.localRotation = Quaternion.Euler(0f, 0f, wob);
            _box.localPosition = Vector3.up * (cycle < 0.5f ? Mathf.Abs(Mathf.Sin(cycle / 0.5f * Mathf.PI)) * 0.06f : 0f);
        }
    }
}
