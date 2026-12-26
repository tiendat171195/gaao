using System.Collections.Generic;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using PawAI.Pet.View;
using UnityEngine;
using UnityEngine.Rendering;
using NVec3 = System.Numerics.Vector3;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Chiếc khăn bông lau khô bé sau tắm (17/12; làm lại 26/12, Dat: "đang không thật"). Khăn làm gì do <see cref="TowelMotion"/> tính (vải thật: gấp tư trên cỏ →
    /// bung ra vắt qua lưng → chà theo tay, dồn nếp → nhấc lên biến đi); ở đây chỉ đưa lưới lên màn hình với shader PawAI/Towel (mặt vải + vài lớp vòng bông).
    /// Vải tính theo tọa độ của bé nên bé xoay người, nhún nhảy thì khăn đi theo.
    /// 27/12 (Dat: "Đổi luôn khăn ấm"): khăn ấm lau người lúc bé ốm dùng chung, khác khăn (<see cref="TowelGen.Warm"/>), tự lau 1 lượt mỗi lần chạm, có hơi ấm bay lên.
    /// </summary>
    public sealed class TowelView : MonoBehaviour
    {
        /// <summary>Số lớp vòng bông (máy yếu ít hơn).</summary>
        private const int Shells = 5, ShellsLowEnd = 3;

        /// <summary>Màu hơi ấm (GlowFx cộng màu này lên nền đã che bớt theo Opacity, nên màu ~ độ đục: sương trắng mỏng, không chói).</summary>
        private static readonly Color Mist = new Color(0.23f, 0.225f, 0.22f);

        private static readonly List<Vector3> Pos = new List<Vector3>(), Nrm = new List<Vector3>();
        private static readonly Dictionary<string, Texture2D> Designs = new Dictionary<string, Texture2D>();
        private static Texture2D _terry;

        public TowelMotion Motion { get; private set; }

        private Transform _pet, _fold;
        private Mesh _mesh;
        private MeshRenderer _cloth;
        private Material[] _mats;
        private bool _foldPlaced;
        private float _tiled, _steamT;
        private GlowFx _steam;

        public static TowelView Create(Transform parent, TowelGen.Style style = null)
        {
            style = style ?? TowelGen.Bath;
            var go = new GameObject(style.Name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TowelView>();
            t.Motion = new TowelMotion(style);
            t.Build();
            return t;
        }

        /// <summary>Đang hiện (vắt trên lưng hoặc gấp cạnh bé).</summary>
        public bool Showing => Motion.Showing;

        /// <summary>Chỗ khăn đang áp lên lưng bé (thế giới): nước vắt ra nhỏ giọt ở đây.</summary>
        public Vector3 Contact => _pet != null ? _pet.TransformPoint(ToUnity(Motion.Contact)) : transform.position;

        /// <summary>Đang xoa: khăn áp vào người bé `pet` ở chỗ tay `hand` (thế giới). `wet` = lông còn ướt bao nhiêu 0..1.</summary>
        public void Rub(Transform pet, Vector3 hand, float wet)
        {
            _pet = pet;
            Vector3 h = pet.InverseTransformPoint(hand);
            Motion.Rub(new NVec3(h.x, h.y, h.z), wet);
        }

        /// <summary>Bé ngồi chờ lau: khăn gấp gọn nằm trên cỏ cạnh bé.</summary>
        public void Offer(Transform pet)
        {
            _pet = pet;
            Motion.Offer();
        }

        /// <summary>Tự lau 1 lượt trên lưng bé rồi cất (khăn ấm lúc bé ốm).</summary>
        public void WipeOnce(Transform pet)
        {
            _pet = pet;
            Motion.WipeOnce();
        }

        public void Hide() => Motion.Hide();

        private void Build()
        {
            _mats = Materials(Motion.Style);
            // vải đang rủ: tam giác + UV cố định, mỗi khung chỉ ghi vị trí + pháp tuyến
            _mesh = SceneryUnity.ToMesh(Motion.Sheet.Mesh, out Material[] plain);
            _mesh.MarkDynamic();
            _cloth = Layer(transform, "Cloth", _mesh, _mats ?? plain);   // thiếu shader khăn: vẫn thấy khăn trắng trơn
            _cloth.enabled = false;
            if (Motion.Style.Damp > 0f)   // khăn ấm: không có lúc nằm gấp trên cỏ, có hơi ấm
            {
                _steam = GlowFx.Create(transform.parent, 24);
                return;
            }
            Mesh folded = SceneryUnity.ToMesh(TowelGen.Folded(), out plain);
            folded.UploadMeshData(true);
            _fold = Layer(transform, "Folded", folded, _mats ?? plain).transform;
            _fold.gameObject.SetActive(false);
        }

        internal static MeshRenderer Layer(Transform parent, string name, Mesh mesh, Material[] mats)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
            return r;
        }

        internal static Material[] Materials(TowelGen.Style style)
        {
            Shader s = Shader.Find("PawAI/Towel");
            if (s == null || !s.isSupported)
            {
                Debug.LogWarning("[PawAI] Thiếu shader PawAI/Towel, khăn lau sẽ không có vòng bông. Gửi tôi dòng lỗi shader trong Console.");
                return null;
            }
            if (!Designs.TryGetValue(style.Name, out Texture2D design) || design == null)
                Designs[style.Name] = design = SceneryUnity.ToTexture(TowelGen.Design(style), true, TextureWrapMode.Clamp);
            if (_terry == null) _terry = SceneryUnity.ToTexture(TowelGen.Terry(), true, TextureWrapMode.Repeat, true);
            int n = FurShell.LowEnd ? ShellsLowEnd : Shells;
            var mats = new Material[n + 1];
            for (int i = 0; i <= n; i++)
            {
                var m = new Material(s) { name = "Towel" + i };
                m.SetTexture("_DesignTex", design);
                m.SetTexture("_TerryTex", _terry);
                m.SetFloat("_Shell", i / (float)n);
                m.SetFloat("_Damp", style.Damp);
                if (i > 0)   // vỏ vòng bông: trong mờ, vẽ sau cảnh đặc, trước lớp lông của bé (2510+)
                {
                    m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    m.renderQueue = 2502 + i;
                    m.SetShaderPassEnabled("ShadowCaster", false);
                }
                mats[i] = m;
            }
            return mats;
        }

        private void LateUpdate()
        {
            if (_pet == null)
            {
                _cloth.enabled = false;
                if (_fold != null) _fold.gameObject.SetActive(false);
                return;
            }
            bool moved = Motion.Update(Time.deltaTime);
            Tile(Motion.Scale);
            _cloth.enabled = moved;
            if (moved)
            {
                transform.SetPositionAndRotation(_pet.position, _pet.rotation);
                transform.localScale = _pet.lossyScale;
                Upload(_mesh, Motion.Sheet.Mesh);
            }
            if (_fold != null) PlaceFolded();
            if (_steam != null) Steam(Time.deltaTime);
        }

        /// <summary>Hơi ấm: vài cụm trắng mỏng bay lên từ chỗ khăn đang chà, phai trong 1 giây.</summary>
        private void Steam(float dt)
        {
            if (!Motion.Draped || Motion.AutoLeft <= 0f) return;
            _steamT -= dt;
            if (_steamT > 0f) return;
            _steamT = 0.11f;
            float k = Motion.Scale * _pet.lossyScale.x;
            _steam.Emit(new Glow
            {
                Pos = Contact + new Vector3(Random.Range(-0.08f, 0.08f), 0.02f, Random.Range(-0.08f, 0.08f)) * k,
                Vel = new Vector3(Random.Range(-0.04f, 0.04f), 0.26f, Random.Range(-0.04f, 0.04f)),
                Color = Mist, EndColor = Mist,
                Size = 0.08f * k, EndSize = 0.2f * k, Life = 1.1f, FadeIn = 0.25f, Drag = 0.4f, Opacity = 0.2f,
                Angle = Random.Range(0f, 360f), Spin = Random.Range(-25f, 25f), Shape = GlowShape.Smoke, Facing = GlowFacing.Camera,
            });
        }

        internal static void Upload(Mesh mesh, MeshData d)
        {
            Pos.Clear();
            Nrm.Clear();
            for (int i = 0; i < d.VertexCount; i++)
            {
                NVec3 p = d.Pos[i], n = d.Nrm[i];
                Pos.Add(new Vector3(p.X, p.Y, p.Z));
                Nrm.Add(new Vector3(n.X, n.Y, n.Z));
            }
            mesh.SetVertices(Pos);
            mesh.SetNormals(Nrm);
            mesh.RecalculateBounds();
        }

        /// <summary>Khăn gấp: đặt 1 lần lúc hiện ra, nằm theo dốc của bãi cỏ, bé cựa quậy khăn vẫn nằm yên.</summary>
        private void PlaceFolded()
        {
            float show = Motion.FoldShown;
            bool on = show > 0.01f;
            if (_fold.gameObject.activeSelf != on) _fold.gameObject.SetActive(on);
            if (!on)
            {
                _foldPlaced = false;
                return;
            }
            if (!_foldPlaced)
            {
                _foldPlaced = true;
                Vector3 at = _pet.TransformPoint(ToUnity(Motion.FoldAt)), fwd = _pet.rotation * (Quaternion.Euler(0f, TowelMotion.FoldYaw, 0f) * Vector3.forward);
                Vector3 up = Vector3.up;
                if (GardenGround.Terrain != null)
                {
                    const float e = 0.12f;
                    float hx = GardenGround.Height(at.x + e, at.z) - GardenGround.Height(at.x - e, at.z), hz = GardenGround.Height(at.x, at.z + e) - GardenGround.Height(at.x, at.z - e);
                    up = new Vector3(-hx, 2f * e, -hz).normalized;
                    at = GardenGround.Rest(GardenGround.Snap(at), 0.1f);
                }
                _foldAt = at;
                _foldRot = Quaternion.LookRotation(Vector3.ProjectOnPlane(fwd, up), up);
            }
            _fold.SetPositionAndRotation(_foldAt, _foldRot);
            float k = Motion.Scale * show * show * (3f - 2f * show);
            Vector3 mine = transform.lossyScale, pet = _pet.lossyScale;
            _fold.localScale = new Vector3(k * pet.x / Mathf.Max(1e-4f, mine.x), k * pet.y / Mathf.Max(1e-4f, mine.y), k * pet.z / Mathf.Max(1e-4f, mine.z));
        }

        private Vector3 _foldAt;
        private Quaternion _foldRot = Quaternion.identity;

        /// <summary>Bé to nhỏ khác nhau thì khăn to nhỏ theo, còn vòng bông luôn cỡ thật.</summary>
        private void Tile(float scale)
        {
            if (_mats == null || Mathf.Abs(scale - _tiled) < 0.02f) return;
            _tiled = scale;
            Tile(_mats, Motion.Style, scale);
        }

        internal static void Tile(Material[] mats, TowelGen.Style style, float scale)
        {
            var tile = new Vector4(style.Width * scale / TowelGen.TerryTile, style.Length * scale / TowelGen.TerryTile, 0f, 0f);
            foreach (Material m in mats)
            {
                m.SetVector("_Tile", tile);
                m.SetFloat("_Pile", style.Pile);
            }
        }

        private static Vector3 ToUnity(NVec3 v) => new Vector3(v.X, v.Y, v.Z);

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_steam != null) Destroy(_steam.gameObject);
            if (_fold != null) Destroy(_fold.GetComponent<MeshFilter>().sharedMesh);
            if (_mats == null) return;
            foreach (Material m in _mats) Destroy(m);
        }
    }
}
