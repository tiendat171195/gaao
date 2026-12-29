using System;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;
using UnityEngine.Rendering;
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
            stand._heart = Prim.Group(t, "Heart", new Vector3(0f, 0.78f, 0f));
            SceneryUnity.Spawn(TrinketGen.Heart(0.24f, Pal.Hex("#EE6684")), stand._heart, "Shape", ShadowCastingMode.Off);
            var col = t.gameObject.AddComponent<BoxCollider>();   // chạm dễ hơn: cả gốc cây + trái tim
            col.size = new Vector3(0.9f, 1.25f, 0.9f);
            col.center = new Vector3(0f, 0.6f, 0f);
            t.gameObject.AddComponent<TapHandle>().Tapped = tapped;
            return stand;
        }

        /// <summary>Gốc cây + sổ tay mở bằng khối (dự phòng khi thiếu model NotebookStump).</summary>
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
            _heart.localPosition = new Vector3(0f, 0.78f + Mathf.Sin(_t * 1.8f) * 0.04f, 0f);
            _heart.localRotation = Quaternion.Euler(0f, Mathf.Sin(_t * 0.9f) * 38f, 0f);   // lắc qua lại, luôn thấy mặt tim (xoay tròn thì nửa thời gian chỉ thấy cạnh)
            _heart.localScale = Vector3.one * (Mathf.Lerp(0.6f, 1f, _news) + beat);
        }
    }

    /// <summary>
    /// Hộp quà bé tặng hôm nay (tình thân từ cấp Thân thiết, Phase 12.1): hộp nơ trên bãi cỏ, thỉnh thoảng lắc lư gọi bạn.
    /// Chạm = mở quà (29/12, <see cref="GiftBoxMotion"/>): nắp bật lên, lộn 1 vòng rồi rơi xuống cỏ; trong hộp có thành, có đáy, xu và sao văng ra; hộp + nắp thu nhỏ rồi biến mất.
    /// </summary>
    public sealed class GiftBoxView : MonoBehaviour
    {
        public static readonly NVec2 Spot = GardenSpots.GiftBox;
        private static readonly Color Gold = new Color(1f, 0.82f, 0.38f);

        private struct Coin
        {
            public Transform T;
            public Vector3 V, Spin;
            public bool Down;
        }

        private Transform _box, _lid;
        private readonly Coin[] _coins = new Coin[5];
        private GlowFx _fx;
        private Mesh _coinMesh;
        private float _t, _openT = -1f, _tilt, _lift, _rest = 0.36f, _under = 0.03f, _floor;
        private bool _popped;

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
            TapHandle handle = go.AddComponent<TapHandle>();
            handle.Tapped = tapped;
            handle.Still = true;   // hộp tự nhún lúc mở, TapBounce chen vào thì 2 bên giành nhau cỡ hộp
            go.transform.localScale = Vector3.one * 0.01f;   // PopIn chạy từ hình sau: không có dòng này thì hộp hiện nguyên cỡ 1 hình rồi mới phồng lên
            go.AddComponent<PopIn>();
        }

        /// <summary>Model hộp quà (GiftBox). Phần "Lid" (nắp) bọc trong nhóm xoay đặt ở tâm nắp; model không tách nắp thì cả hộp nhún rồi nhỏ dần, nắp là nhóm rỗng.</summary>
        private bool MountModel()
        {
            PropMount m = PropModels.Mount("GiftBox", _box);
            if (m == null) return false;
            Transform part = m.Part("Lid");
            Renderer r = part != null ? part.GetComponent<Renderer>() : null;
            _rest = r != null ? _box.InverseTransformPoint(r.bounds.center).y : m.Height;
            _under = r != null ? r.bounds.extents.y : 0f;
            _lid = Prim.Group(_box, "Lid", new Vector3(0f, _rest, 0f));
            if (part != null) part.SetParent(_lid, true);
            return true;
        }

        /// <summary>Mở quà: nắp bật khỏi hộp rơi sang bên, xu và sao văng ra, hộp mở 1 lúc rồi thu nhỏ, tự hủy.</summary>
        public void Open()
        {
            if (Opening) return;
            _openT = 0f;
            Collider c = GetComponent<Collider>();
            if (c != null) Destroy(c);
            PopIn grow = GetComponent<PopIn>();   // chạm lúc hộp còn đang hiện ra
            if (grow != null) Destroy(grow);
            transform.localScale = Vector3.one;
            Vector3 land = transform.position + new Vector3(GiftBoxMotion.Landing.X, 0f, GiftBoxMotion.Landing.Y);
            _floor = GardenGround.Height(land) - transform.position.y + _under;
            _fx = GlowFx.Create(transform, 120);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _t += dt;
            if (_openT >= 0f)
            {
                _openT += dt;
                if (_openT >= GiftBoxMotion.Seconds) Destroy(gameObject);
                else TickOpen(_openT, dt);
                return;
            }
            float cycle = _t % 2.6f;   // lắc lư gọi bạn mỗi 2,6 giây
            _tilt = cycle < 0.5f ? Mathf.Sin(cycle / 0.5f * Mathf.PI * 3f) * 9f * (1f - cycle / 0.5f) : 0f;
            _lift = cycle < 0.5f ? Mathf.Abs(Mathf.Sin(cycle / 0.5f * Mathf.PI)) * 0.06f : 0f;
            _box.localRotation = Quaternion.Euler(0f, 0f, _tilt);
            _box.localPosition = Vector3.up * _lift;
        }

        private void TickOpen(float t, float dt)
        {
            float calm = 1f - Mathf.Clamp01(t / GiftBoxMotion.PopAt), size = GiftBoxMotion.Shrink(t);   // đang lắc dở thì ngồi thẳng lại trước khi nắp bật
            NVec2 q = GiftBoxMotion.Squash(t);
            _box.localRotation = Quaternion.Euler(0f, 0f, _tilt * calm);
            _box.localPosition = Vector3.up * (_lift * calm);
            _box.localScale = new Vector3(q.X, q.Y, q.X) * size;
            if (t < GiftBoxMotion.PopAt) return;
            if (!_popped) Pop();
            GiftBoxMotion.Pose p = GiftBoxMotion.Lid(t, _rest, _floor);
            Vector3 dir = new Vector3(GiftBoxMotion.Landing.X, 0f, GiftBoxMotion.Landing.Y).normalized;
            float ground = _floor - _under;
            _lid.localPosition = new Vector3(p.At.X, ground + (p.At.Y - ground) * size, p.At.Z);
            _lid.localRotation = Quaternion.AngleAxis(p.Roll + p.Rock, Vector3.Cross(Vector3.up, dir));
            _lid.localScale = Vector3.one * size;
            TickCoins(dt, size);
        }

        private void Pop()
        {
            _popped = true;
            _lid.SetParent(transform, false);   // rời hộp: hộp co giãn, thu nhỏ không kéo nắp theo nữa
            Vector3 mouth = transform.position + Vector3.up * 0.34f;
            _fx.Flash(mouth, GlowFx.Hdr(Gold, 1.6f), 0.8f, 0.3f);
            _fx.Burst(mouth, GlowFx.Hdr(Gold, 2.2f), 18, 1.5f, 0.055f, 0.9f, GlowFx.Hdr(new Color(1f, 0.6f, 0.2f), 1.2f), gravity: -0.6f, drag: 2.2f, shape: GlowShape.Star);
            _coinMesh = SceneryUnity.ToMesh(DigSpotGen.Coin(), out Material[] mats);
            for (int i = 0; i < _coins.Length; i++)
            {
                var go = new GameObject("Coin");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = _coinMesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.Off;
                float a = (150f + i * 52f + UnityEngine.Random.Range(-12f, 12f)) * Mathf.Deg2Rad, speed = UnityEngine.Random.Range(0.42f, 0.62f);   // chừa phía nắp rơi
                go.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.05f, 0.24f, Mathf.Sin(a) * 0.05f);
                _coins[i] = new Coin { T = go.transform, V = new Vector3(Mathf.Cos(a) * speed, UnityEngine.Random.Range(2.3f, 2.9f), Mathf.Sin(a) * speed), Spin = UnityEngine.Random.insideUnitSphere * 800f };
            }
        }

        private void TickCoins(float dt, float size)
        {
            for (int i = 0; i < _coins.Length; i++)
            {
                Coin c = _coins[i];
                if (c.T == null) continue;
                c.T.localScale = Vector3.one * (1.5f * size);
                if (c.Down) continue;
                c.V += Vector3.down * (7f * dt);
                Vector3 at = c.T.localPosition + c.V * dt;
                float low = GardenGround.Height(transform.position + at) - transform.position.y + 0.012f;
                if (at.y > low) c.T.Rotate(c.Spin.x * dt, c.Spin.y * dt, c.Spin.z * dt);
                else   // chạm cỏ: nảy 1 cái nhỏ rồi nằm bẹp
                {
                    at.y = low;
                    c.Down = c.V.y > -1.2f;
                    c.V = new Vector3(c.V.x * 0.4f, -c.V.y * 0.3f, c.V.z * 0.4f);
                    c.Spin *= 0.4f;
                    if (c.Down) c.T.localRotation = Quaternion.Euler(6f, i * 71f, 4f);
                }
                c.T.localPosition = at;
                _coins[i] = c;
            }
        }

        private void OnDestroy()
        {
            if (_coinMesh != null) Destroy(_coinMesh);
        }
    }
}
