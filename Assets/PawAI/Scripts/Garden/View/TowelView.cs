using System.Collections.Generic;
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
    /// </summary>
    public sealed class TowelView : MonoBehaviour
    {
        /// <summary>Số lớp vòng bông (máy yếu ít hơn).</summary>
        private const int Shells = 5, ShellsLowEnd = 3;

        private static readonly List<Vector3> Pos = new List<Vector3>(), Nrm = new List<Vector3>();
        private static Texture2D _design, _terry;

        public readonly TowelMotion Motion = new TowelMotion();

        private Transform _pet, _fold;
        private Mesh _mesh;
        private MeshRenderer _cloth;
        private Material[] _mats;
        private bool _foldPlaced;
        private float _tiled;

        public static TowelView Create(Transform parent)
        {
            var go = new GameObject("Towel");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TowelView>();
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

        public void Hide() => Motion.Hide();

        private void Build()
        {
            _mats = Materials();
            // vải đang rủ: tam giác + UV cố định, mỗi khung chỉ ghi vị trí + pháp tuyến
            _mesh = SceneryUnity.ToMesh(Motion.Sheet.Mesh, out Material[] plain);
            _mesh.MarkDynamic();
            _cloth = Layer("Cloth", _mesh, plain);
            Mesh folded = SceneryUnity.ToMesh(TowelGen.Folded(), out plain);
            folded.UploadMeshData(true);
            _fold = Layer("Folded", folded, plain).transform;
            _cloth.enabled = false;
            _fold.gameObject.SetActive(false);
        }

        private MeshRenderer Layer(string name, Mesh mesh, Material[] plain)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = _mats ?? plain;   // thiếu shader khăn: vẫn thấy khăn trắng trơn
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
            return r;
        }

        private static Material[] Materials()
        {
            Shader s = Shader.Find("PawAI/Towel");
            if (s == null || !s.isSupported)
            {
                Debug.LogWarning("[PawAI] Thiếu shader PawAI/Towel, khăn lau sẽ không có vòng bông. Gửi tôi dòng lỗi shader trong Console.");
                return null;
            }
            if (_design == null) _design = SceneryUnity.ToTexture(TowelGen.Design(), true, TextureWrapMode.Clamp);
            if (_terry == null) _terry = SceneryUnity.ToTexture(TowelGen.Terry(), true, TextureWrapMode.Repeat, true);
            int n = FurShell.LowEnd ? ShellsLowEnd : Shells;
            var mats = new Material[n + 1];
            for (int i = 0; i <= n; i++)
            {
                var m = new Material(s) { name = "Towel" + i };
                m.SetTexture("_DesignTex", _design);
                m.SetTexture("_TerryTex", _terry);
                m.SetFloat("_Shell", i / (float)n);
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
                _fold.gameObject.SetActive(false);
                return;
            }
            bool moved = Motion.Update(Time.deltaTime);
            Tile(Motion.Scale);
            _cloth.enabled = moved;
            if (moved)
            {
                transform.SetPositionAndRotation(_pet.position, _pet.rotation);
                transform.localScale = _pet.lossyScale;
                Upload(Motion.Sheet.Mesh);
            }
            PlaceFolded();
        }

        private void Upload(MeshData d)
        {
            Pos.Clear();
            Nrm.Clear();
            for (int i = 0; i < d.VertexCount; i++)
            {
                NVec3 p = d.Pos[i], n = d.Nrm[i];
                Pos.Add(new Vector3(p.X, p.Y, p.Z));
                Nrm.Add(new Vector3(n.X, n.Y, n.Z));
            }
            _mesh.SetVertices(Pos);
            _mesh.SetNormals(Nrm);
            _mesh.RecalculateBounds();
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
            var tile = new Vector4(TowelGen.Width * scale / TowelGen.TerryTile, TowelGen.Length * scale / TowelGen.TerryTile, 0f, 0f);
            foreach (Material m in _mats)
            {
                m.SetVector("_Tile", tile);
                m.SetFloat("_Pile", TowelGen.Pile);
            }
        }

        private static Vector3 ToUnity(NVec3 v) => new Vector3(v.X, v.Y, v.Z);

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_fold != null) Destroy(_fold.GetComponent<MeshFilter>().sharedMesh);
            if (_mats == null) return;
            foreach (Material m in _mats) Destroy(m);
        }
    }
}
