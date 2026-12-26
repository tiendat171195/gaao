using System.Collections;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Sân khấu của màn chọn mèo (26/12): 4 bé thật (đúng model, bộ lông DNA, lông bay, cử động) đứng trên 4 bục cỏ ở xa vườn, mỗi bé 1 máy quay vào ô nhỏ,
    /// thêm 1 máy to cho bé đang chọn. Mỗi khung hình chỉ vẽ máy to + 1 ô nhỏ (luân phiên) cho nhẹ. Hủy thì trả hết ảnh, máy quay.
    /// </summary>
    public sealed class CatPickBooth : MonoBehaviour
    {
        private static readonly Vector3 Studio = new Vector3(600f, 0f, -600f);   // xa vườn, xa góc chụp chân dung (600, 0, 600)
        private const float Apart = 12f, Fov = 24f;
        /// <summary>Phông: xanh lá mạ dịu. Bé trắng, kem, đen đều nổi lên được.</summary>
        public static readonly Color Backdrop = GardenUi.CatPickBack;
        private static readonly Color Grass = Prim.Hex("#8DB56C"), Rim = Prim.Hex("#C79A64");

        private sealed class Stall
        {
            public Transform Root;
            public GameObject Pet;
            public IPetAvatar Avatar;
            public Camera Cam;
            public RenderTexture Shot;
        }

        private readonly Stall[] _stalls = new Stall[CatLitter.Count];
        private Camera _big;
        private RenderTexture _bigShot;
        private EvolutionConfig _evo;
        private int _focus, _warm;
        private bool _grown;
        private float _aspect = 1f, _turn, _turnShown, _radius = 0.57f, _middle = 0.3f, _radiusGoal = 0.57f, _middleGoal = 0.3f, _clock;
        private Coroutine _building;

        public Texture Tile(int i) => _stalls[i].Shot;
        public Texture Big => _bigShot;

        public static CatPickBooth Create(IList<PetDna> four, EvolutionConfig evo)
        {
            var b = new GameObject("CatPickBooth").AddComponent<CatPickBooth>();
            b._evo = evo;
            b.transform.position = Studio;
            for (int i = 0; i < b._stalls.Length; i++) b._stalls[i] = b.MakeStall(i);
            int size = FurShell.LowEnd ? 640 : 1024;
            b._bigShot = Film(size, 24);
            b._big = MakeCamera(b.transform, "Big", b._bigShot);
            b.Show(four);
            return b;
        }

        private Stall MakeStall(int i)
        {
            var s = new Stall { Root = Prim.Group(transform, "Stall" + i, new Vector3(i * Apart, 0f, 0f)) };
            // bục gỗ phủ cỏ: bé đứng trên đất chứ không lơ lửng
            Prim.Make(PrimitiveType.Cylinder, s.Root, new Vector3(0f, -0.09f, 0f), new Vector3(1.42f, 0.075f, 1.42f), Rim, smoothness: 0.15f);
            Prim.Make(PrimitiveType.Cylinder, s.Root, new Vector3(0f, -0.03f, 0f), new Vector3(1.34f, 0.03f, 1.34f), Grass, smoothness: 0.05f);
            int size = FurShell.LowEnd ? 192 : 288;
            s.Shot = Film(size, 24);
            s.Cam = MakeCamera(s.Root, "Cam", s.Shot);
            return s;
        }

        /// <summary>
        /// Ảnh không có kênh trong suốt: lớp lông vẽ trộn mờ làm alpha của ảnh tụt dưới 1, ảnh có alpha thì giấy phía sau lộ qua mình bé.
        /// Máy không hỗ trợ thì dùng ảnh thường (màn chọn có lót màu phông ở sau).
        /// </summary>
        private static RenderTexture Film(int size, int depth) =>
            SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGB111110Float) ? new RenderTexture(size, size, depth, RenderTextureFormat.RGB111110Float) : new RenderTexture(size, size, depth);

        private static Camera MakeCamera(Transform parent, string name, RenderTexture to)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var cam = go.AddComponent<Camera>();
            cam.targetTexture = to;   // đặt ngay: máy này không bao giờ vẽ ra màn hình
            cam.fieldOfView = Fov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = Apart * 0.8f;   // không thấy bục bên cạnh
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Backdrop;
            return cam;
        }

        /// <summary>Bày 4 bé (mở màn / "Xem 4 bé khác"). Dựng mỗi khung hình 1 bé cho khỏi khựng, bé đang chọn trước.</summary>
        public void Show(IList<PetDna> four)
        {
            _focus = 0;
            _turn = _turnShown = 0f;
            if (_building != null) StopCoroutine(_building);
            foreach (Stall s in _stalls)
            {
                if (s.Pet != null) Destroy(s.Pet);
                s.Pet = null;
                s.Avatar = null;
            }
            _building = StartCoroutine(Build(new List<PetDna>(four)));
        }

        private IEnumerator Build(List<PetDna> four)
        {
            for (int i = 0; i < _stalls.Length && i < four.Count; i++)
            {
                Stall s = _stalls[i];
                s.Pet = new GameObject("Pet");
                s.Pet.transform.SetParent(s.Root, false);
                s.Avatar = PetAvatarFactory.Create(s.Pet, four[i], PetController.UsePlaceholder);
                s.Avatar.SetGrowth(Look());
                s.Avatar.SetPose(AvatarPose.Idle);
                Aim(i);
                _warm = Time.frameCount + 12;
                if (i == 0) Measure(true);
                yield return null;
            }
            _building = null;
            Measure(false);
        }

        /// <summary>Dáng của bé vừa nở / của bé Teen nuôi bình thường (chưa có hệ), đúng luật như bé trong vườn.</summary>
        private GrowthLook Look()
        {
            EvolutionStage stage = _grown ? EvolutionStage.Teen : EvolutionStage.Baby;
            GrowthLook look = EvolutionRules.LookOf(stage, AdultForm.None, _evo);
            look.Style = new PetStyle(PetStyleRules.CuteFloor(stage), 0f);
            return look;
        }

        public void SetGrown(bool grown)
        {
            if (_grown == grown) return;
            _grown = grown;
            foreach (Stall s in _stalls) s.Avatar?.SetGrowth(Look());
            _warm = Time.frameCount + 12;
            Measure(false);
        }

        public void Focus(int i)
        {
            if (i < 0 || i >= _stalls.Length) return;
            bool again = _focus != i;
            _focus = i;
            _turn = _turnShown = 0f;
            for (int k = 0; k < _stalls.Length; k++) Aim(k);
            if (again) _stalls[i].Avatar?.PlayHop();
        }

        /// <summary>Kéo ngang `pixels` điểm trên khung xem to.</summary>
        public void Turn(float pixels) => _turn -= pixels * 360f / Mathf.Max(400f, Screen.width);

        public void SetAspect(float aspect)
        {
            _aspect = Mathf.Clamp(aspect, 0.3f, 3f);
            _big.aspect = _aspect;
        }

        /// <summary>Bé này nhìn máy nào: số lớp lông tính theo máy đó.</summary>
        private void Aim(int i)
        {
            Stall s = _stalls[i];
            Camera cam = i == _focus ? _big : s.Cam;
            if (s.Avatar is SpeciesAvatar a) a.ViewFrom = cam;
        }

        /// <summary>
        /// Khung vừa bé ở giai đoạn đang xem (cùng 1 cỡ máy cho cả 4 bé). Model mèo dài ~1 m, cao 0,65 m (Baby) / 0,85 m (Teen): nửa khung chừa đủ cho lúc bé quay ngang.
        /// </summary>
        private void Measure(bool now)
        {
            _radiusGoal = _grown ? 0.62f : 0.57f;
            _middleGoal = _grown ? 0.37f : 0.3f;   // hơi thấp cho chân bé nằm trên 2 nhãn Lúc nhỏ / Lúc lớn
            if (!now) return;
            _radius = _radiusGoal;
            _middle = _middleGoal;
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime, k = 1f - Mathf.Exp(-6f * dt);
            _clock += dt;
            _radius = Mathf.Lerp(_radius, _radiusGoal, k);
            _middle = Mathf.Lerp(_middle, _middleGoal, k);
            _turnShown = Mathf.Lerp(_turnShown, _turn, 1f - Mathf.Exp(-14f * dt));
            bool warm = Time.frameCount < _warm;
            for (int i = 0; i < _stalls.Length; i++)
            {
                Stall s = _stalls[i];
                bool big = i == _focus;
                Place(s.Cam, s.Root, _radius * 0.84f, 1f);   // ô nhỏ: bé không xoay ngang nên đứng sát hơn
                if (big) Place(_big, s.Root, _radius, _aspect);
                s.Cam.enabled = warm || Time.frameCount % _stalls.Length == i;
                if (s.Pet == null) continue;
                // đứng chếch 3/4; bé đang xem đung đưa chậm + xoay theo tay kéo
                float yaw = -30f + (big ? Mathf.Sin(_clock * 0.55f) * 14f + _turnShown : 0f);
                s.Pet.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                bool facing = Mathf.Abs(Mathf.DeltaAngle(yaw, 0f)) < 75f;
                s.Avatar.LookAt(facing ? (big ? _big : s.Cam).transform.position : (Vector3?)null);
                s.Avatar.SetMoveSpeed(0f);
            }
        }

        private void Place(Camera cam, Transform root, float radius, float aspect)
        {
            float d = radius / Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) / Mathf.Min(1f, aspect);
            Vector3 mid = root.position + Vector3.up * _middle;
            cam.transform.position = mid + new Vector3(0f, 0.2f, 1f).normalized * d;
            cam.transform.rotation = Quaternion.LookRotation(mid - cam.transform.position);
        }

        private void OnDestroy()
        {
            foreach (Stall s in _stalls) Free(s?.Cam, s?.Shot);
            Free(_big, _bigShot);
        }

        private static void Free(Camera cam, RenderTexture rt)
        {
            if (cam != null) cam.targetTexture = null;
            if (rt == null) return;
            rt.Release();
            Destroy(rt);
        }
    }
}
