using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Lau khô bé sau tắm (17/12, Dat: "thêm việc lau cho bé sau tắm nữa"): bé còn ướt (vừa tắm / dầm mưa) mà bạn xoa lên người bé thì là lau khăn —
    /// khăn bông vắt trên lưng chà theo tay, nước vắt ra nhỏ giọt, lông khô dần; khô hẳn thì lông xù bông, bé sướng kêu, tim bay, được tính 1 lần
    /// chăm sóc (CareKind.Towel: vui + tình thân + bộ não nhớ "bạn lau khô cho mình"). Bộ não chọn ngồi chờ lau (BathDry.Towel): lắc mình xong
    /// bé ngồi trên bờ nhìn bạn, khăn gấp sẵn trên cỏ cạnh bé.
    /// </summary>
    public sealed partial class PetController
    {
        /// <summary>Mỗi lượt xoa lau bớt bấy nhiêu phần ướt (ướt sũng ~ 9–10 lượt là khô).</summary>
        private const float TowelPerPass = 0.11f;

        private TowelView _towel;
        private bool _towelAwarded, _towelWaiting;
        private float _towelSizeT;
        private float _towelScale = 0.55f, _backMinZ = -0.35f, _backMaxZ = 0.35f;
        private readonly List<Vector3> _backPts = new List<Vector3>(), _verts = new List<Vector3>();
        private Mesh _bake;

        /// <summary>Bộ não chọn lần tắm (GardenScene nối vào InstinctService + <see cref="BathMood"/>).</summary>
        public void SetChooseBath(Func<bool, BathChoice> choose) => _brain.ChooseBath = choose;

        /// <summary>Lần tắm gần nhất bộ não chọn (đọc trước khi chọn lần mới để đổi kiểu, không lặp).</summary>
        public BathChoice LastBath => _brain.Bath;

        public bool HasBathed => _brain.HasBathed;

        private void InitTowel()
        {
            if (_bath == null) return;
            _bath.Choice = () => _brain.Bath;
            _bath.TowelAsked += OnTowelAsked;
        }

        private void OnTowelAsked()
        {
            _towelWaiting = true;
            MeasureBody();
            Towel()?.Offer(transform, _towelScale);
            GardenUi.Toast("Bé tắm xong ướt sũng, ngồi chờ bạn lau · xoa lên người bé để lau khô", 3f);
        }

        private TowelView Towel()
        {
            if (_towel == null) _towel = TowelView.Create(transform.parent != null ? transform.parent : transform);
            return _towel;
        }

        /// <summary>Mỗi frame: bé thôi chờ lau (bạn tới lau / hết giờ chờ) thì cất khăn gấp; ướt trở lại thì lần lau sau lại được tính.</summary>
        private void UpdateTowel()
        {
            if (_bath == null) return;
            float wet = _bath.WetAny;
            if (_towelAwarded && wet > 0.35f) _towelAwarded = false;
            if (_towelWaiting && !_bath.WaitingForTowel)
            {
                _towelWaiting = false;
                if (!_stroking) _towel?.Hide();
            }
        }

        /// <summary>Đang xoa lên người bé: bé còn ướt thì là lau khăn.</summary>
        private void TowelStroke(Vector3 hand, int passes)
        {
            if (_bath == null || _avatar == null) return;
            float wet = _bath.WetAny;
            if (wet < 0.03f && (_towel == null || !_towel.Showing)) return;
            if (Time.time >= _towelSizeT) MeasureBody();
            Vector3 back = BackPoint(hand);
            Towel().Rub(transform, back, hand, _towelScale);
            if (passes <= 0 || wet <= 0f) return;
            bool dried = _bath.TowelRub(TowelPerPass * passes, back);
            if (UnityEngine.Random.value < 0.5f) Sfx.PlayVaried(SoundId.BushRustle, 0.12f, 0.15f);   // khăn bông sột soạt trên lông
            if (!dried) return;
            // khô hẳn: lông xù bông, bé sướng
            _fx.Hearts(3);
            PetVoicePlayer.Play(VoiceMood.Content, 0.5f, 0.06f);
            _towel.Hide();
            if (!_towelAwarded)
            {
                _towelAwarded = true;
                _brain.TowelDried();
            }
        }

        /// <summary>Thả tay: cất khăn (trừ khi bé vẫn đang ngồi chờ lau — khăn về lại chỗ gấp).</summary>
        private void EndTowelStroke()
        {
            if (_towel == null) return;
            if (_bath != null && _bath.WaitingForTowel) _towel.Offer(transform, _towelScale);
            else _towel.Hide();
        }

        /// <summary>
        /// Đo hình bé (mỗi giây 1 lần lúc đang lau): lấy lưới hình thật đang cử động (bake), giữ các điểm theo tọa độ của bé — khăn đặt đúng trên
        /// đỉnh lông ở chỗ tay xoa (không chìm vào thân, không lơ lửng ngoài vùng chạm to hơn hình), cỡ khăn theo bề ngang thân.
        /// </summary>
        private void MeasureBody()
        {
            _towelSizeT = Time.time + 1f;
            _backPts.Clear();
            Transform root = (_avatar as Component) != null ? ((Component)_avatar).transform : transform;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null)
                {
                    if (_bake == null) _bake = new Mesh();
                    smr.BakeMesh(_bake, true);
                    _bake.GetVertices(_verts);
                    Transform tr = smr.transform;
                    int step = Mathf.Max(1, _verts.Count / 2500);
                    for (int i = 0; i < _verts.Count; i += step) _backPts.Add(transform.InverseTransformPoint(tr.position + tr.rotation * _verts[i]));
                }
                else if (r is MeshRenderer)
                {
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                    mf.sharedMesh.GetVertices(_verts);
                    Matrix4x4 m = r.transform.localToWorldMatrix;
                    int step = Mathf.Max(1, _verts.Count / 600);
                    for (int i = 0; i < _verts.Count; i += step) _backPts.Add(transform.InverseTransformPoint(m.MultiplyPoint3x4(_verts[i])));
                }
            }
            if (_backPts.Count < 8)   // không đọc được hình: ước theo chiều cao
            {
                _towelScale = 0.55f;
                _backMinZ = -0.35f;
                _backMaxZ = 0.35f;
                return;
            }
            float minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (Vector3 p in _backPts)
            {
                minZ = Mathf.Min(minZ, p.z);
                maxZ = Mathf.Max(maxZ, p.z);
            }
            _backMinZ = minZ;
            _backMaxZ = maxZ;
            // bề ngang thân ở giữa mình (bỏ đầu, đuôi): khăn rộng hơn chút cho 2 mép buông xuống hông
            float mid = Mathf.Lerp(minZ, maxZ, 0.45f), win = (maxZ - minZ) * 0.15f, half = 0f;
            foreach (Vector3 p in _backPts)
                if (Mathf.Abs(p.z - mid) < win) half = Mathf.Max(half, Mathf.Abs(p.x));
            _towelScale = Mathf.Clamp(2.5f * half / TowelGen.Width, 0.35f, 2.6f) * 0.55f;   // TowelView: 0,55 = khăn chuẩn
        }

        /// <summary>Chỗ trên lưng bé ngay dưới tay xoa: dọc sống lưng (tránh đầu, đuôi), cao đúng bằng đỉnh lông ở đó.</summary>
        private Vector3 BackPoint(Vector3 hand)
        {
            float len = Mathf.Max(0.1f, _backMaxZ - _backMinZ);
            Vector3 lh = transform.InverseTransformPoint(hand);
            float z = Mathf.Clamp(lh.z, _backMinZ + 0.3f * len, _backMaxZ - 0.42f * len);
            float top = float.MinValue, near = Mathf.Max(0.04f, len * 0.07f);
            foreach (Vector3 p in _backPts)
                if (Mathf.Abs(p.z - z) < near && Mathf.Abs(p.x) < len * 0.12f) top = Mathf.Max(top, p.y);
            if (top == float.MinValue) top = 0.5f;
            return transform.TransformPoint(new Vector3(0f, top, z));
        }
    }
}
