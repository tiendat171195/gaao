using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;
using NVec3 = System.Numerics.Vector3;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Lau khô bé sau tắm (17/12, Dat: "thêm việc lau cho bé sau tắm nữa"): bé còn ướt (vừa tắm / dầm mưa) mà bạn xoa lên người bé thì là lau khăn —
    /// khăn bông vắt trên lưng chà theo tay (vải thật, 26/12: <see cref="TowelMotion"/>), nước vắt ra nhỏ giọt, lông khô dần; khô hẳn thì lông xù bông, bé sướng kêu, tim bay, được tính 1 lần
    /// chăm sóc (CareKind.Towel: vui + tình thân + bộ não nhớ "bạn lau khô cho mình"). Bộ não chọn ngồi chờ lau (BathDry.Towel): lắc mình xong
    /// bé ngồi trên bờ nhìn bạn, khăn gấp sẵn trên cỏ cạnh bé.
    /// Bé ốm: chạm = lau người bằng khăn ấm (27/12, Dat: "Đổi luôn khăn ấm"), cũng vải thật, tự lau 1 lượt mỗi lần chạm (<see cref="WarmWipe"/>).
    /// </summary>
    public sealed partial class PetController
    {
        /// <summary>Mỗi lượt xoa lau bớt bấy nhiêu phần ướt (ướt sũng ~ 9–10 lượt là khô).</summary>
        private const float TowelPerPass = 0.11f;

        private TowelView _towel, _warm;
        private bool _towelAwarded, _towelWaiting;
        private float _towelSizeT;
        private readonly List<NVec3> _bodyPts = new List<NVec3>(), _headPts = new List<NVec3>();
        private readonly List<Vector3> _verts = new List<Vector3>();
        private Mesh _bake;
        private readonly Dictionary<Mesh, byte[]> _parts = new Dictionary<Mesh, byte[]>();   // mỗi đỉnh da thuộc phần nào: 0 = thân + chân, 1 = đầu, 2 = tai (không đo), 3 = đuôi (chỉ chăn cần)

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
            MeasureBody(Towel().Motion.Body);
            Towel().Offer(transform);
            GardenUi.Toast("Bé tắm xong ướt sũng, ngồi chờ bạn lau · xoa lên người bé để lau khô", 3f);
        }

        private TowelView Towel()
        {
            if (_towel != null && _towel.Showing) return _towel;
            TowelGen.Style style = TowelGen.Bath;
            if (_dna != null)   // bé lông xanh, tím thì khăn vàng cho nổi
            {
                PetColor fur = CoatLook.For(_dna, _evo != null ? _evo.Stage : EvolutionStage.Baby, _evo != null ? _evo.Form : AdultForm.None, default).Signature;
                style = TowelGen.BathFor(fur.R, fur.G, fur.B);
            }
            if (_towel != null && _towel.Motion.Style == style) return _towel;
            if (_towel != null) Destroy(_towel.gameObject);   // bé đổi màu lông (lớn lên, thú mới): đổi khăn
            _towel = TowelView.Create(transform.parent != null ? transform.parent : transform, style);
            return _towel;
        }

        /// <summary>Mỗi frame: bé thôi chờ lau (bạn tới lau / hết giờ chờ) thì cất khăn gấp; ướt trở lại thì lần lau sau lại được tính.</summary>
        private void UpdateTowel()
        {
            if (_warm != null && _warm.Motion.AutoLeft > 0f && Time.time >= _towelSizeT) MeasureWarm();
            if (_bath == null) return;
            float wet = _bath.WetAny;
            if (_towelAwarded && wet > 0.35f) _towelAwarded = false;
            if (_towelWaiting && !_bath.WaitingForTowel)
            {
                _towelWaiting = false;
                if (!_stroking) _towel?.Hide();
            }
        }

        /// <summary>Lau người cho bé ốm: khăn ấm hạ xuống lưng, chà vài nhát rồi cất. Chạm tiếp lúc đang lau thì lau thêm.</summary>
        private void WarmWipe()
        {
            if (_warm == null) _warm = TowelView.Create(transform.parent != null ? transform.parent : transform, TowelGen.Warm);
            _towel?.Hide();
            if (!_warm.Showing) MeasureWarm();
            _warm.WipeOnce(transform);
        }

        /// <summary>Đo lưng bé cho khăn ấm; bé đang ngủ đắp chăn thì khăn lau trên mặt chăn.</summary>
        private void MeasureWarm()
        {
            _towelSizeT = Time.time + 0.12f;
            CollectSkin();
            _warm.Motion.Over = _blanket != null ? _blanket.Motion.Top(_bodyPts) : null;
            MeasureShell(_warm.Motion.Body);
        }

        /// <summary>Đang xoa lên người bé: bé còn ướt thì là lau khăn.</summary>
        private void TowelStroke(Vector3 hand, int passes)
        {
            if (_bath == null || _avatar == null) return;
            float wet = _bath.WetAny;
            if (wet < 0.03f)   // lông khô rồi: cất khăn, xoa tiếp chỉ là vuốt ve
            {
                _towel?.Hide();
                return;
            }
            if (Time.time >= _towelSizeT) MeasureBody(Towel().Motion.Body);
            Towel().Rub(transform, hand, wet);
            if (passes <= 0) return;
            bool dried = _bath.TowelRub(TowelPerPass * passes, _towel.Contact);
            if (UnityEngine.Random.value < 0.5f) Sfx.Play(SoundId.StrokeFur, 0.4f, 0.9f);   // khăn bông sột soạt trên lông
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
            if (_bath != null && _bath.WaitingForTowel) _towel.Offer(transform);
            else _towel.Hide();
        }

        /// <summary>
        /// Đo hình bé (8 lần mỗi giây lúc đang lau): lấy lưới hình thật đang cử động (bake) theo tọa độ của bé, da thân và da đầu riêng, để vải khăn
        /// ôm đúng lưng, không chìm vào thân, không chui vào đầu (<see cref="BodyShell"/>).
        /// </summary>
        private void MeasureBody(BodyShell body)
        {
            _towelSizeT = Time.time + 0.12f;
            CollectSkin();
            MeasureShell(body);
        }

        private void MeasureShell(BodyShell body)
        {
            if (!body.Measure(_bodyPts, 0.6f))
            {
                if (!body.Ready) body.Round(0.13f, 0.45f, -0.3f, 0.3f);   // không đọc được hình: thân tròn cỡ mèo
                return;
            }
            body.MeasureHead(_headPts, 0.6f);
        }

        /// <summary>Lấy các điểm da đang thấy (tọa độ của bé), chia thân / đầu / đuôi.</summary>
        private void CollectSkin()
        {
            _bodyPts.Clear();
            _headPts.Clear();
            _tailPts.Clear();
            Transform root = (_avatar as Component) != null ? ((Component)_avatar).transform : transform;
            SkinnedMeshRenderer[] skins = root.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (SkinnedMeshRenderer smr in skins)
            {
                if (!smr.enabled || smr.sharedMesh == null) continue;
                if (_bake == null) _bake = new Mesh();
                smr.BakeMesh(_bake, true);
                _bake.GetVertices(_verts);
                byte[] parts = PartsOf(smr, _verts.Count);
                Transform tr = smr.transform;
                int step = Mathf.Max(1, _verts.Count / 3500);
                for (int i = 0; i < _verts.Count; i += step)
                {
                    int part = parts != null ? parts[i] : 0;
                    if (part == 2) continue;
                    Vector3 p = transform.InverseTransformPoint(tr.position + tr.rotation * _verts[i]);
                    (part == 1 ? _headPts : part == 3 ? _tailPts : _bodyPts).Add(new NVec3(p.x, p.y, p.z));
                }
            }
            if (skins.Length == 0)   // thú dựng từ khối (không có da bọc xương)
                foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>())
                {
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    if (!r.enabled || mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                    mf.sharedMesh.GetVertices(_verts);
                    Matrix4x4 m = r.transform.localToWorldMatrix;
                    int step = Mathf.Max(1, _verts.Count / 600);
                    for (int i = 0; i < _verts.Count; i += step)
                    {
                        Vector3 p = transform.InverseTransformPoint(m.MultiplyPoint3x4(_verts[i]));
                        _bodyPts.Add(new NVec3(p.x, p.y, p.z));
                    }
                }
        }

        /// <summary>Phần của từng đỉnh da theo xương nặng nhất (tính 1 lần cho mỗi lưới). null = không đọc được, coi cả bé là thân.</summary>
        private byte[] PartsOf(SkinnedMeshRenderer smr, int count)
        {
            Mesh mesh = smr.sharedMesh;
            if (_parts.TryGetValue(mesh, out byte[] parts)) return parts;
            if (_parts.Count > 8) _parts.Clear();   // bé lớn lên thay lưới nhiều lần
            _parts[mesh] = null;
            if (!mesh.isReadable || smr.bones == null) return null;
            BoneWeight[] w = mesh.boneWeights;
            if (w == null || w.Length != count) return null;
            var kind = new byte[smr.bones.Length];
            for (int b = 0; b < kind.Length; b++)
            {
                string n = smr.bones[b] != null ? smr.bones[b].name : "";
                kind[b] = n.StartsWith("tail", StringComparison.Ordinal) ? (byte)3 : n.StartsWith("ear", StringComparison.Ordinal) ? (byte)2
                    : n == "head" || n == "jaw" || n.StartsWith("soft_cheek", StringComparison.Ordinal) ? (byte)1 : (byte)0;
            }
            parts = new byte[count];
            for (int i = 0; i < count; i++) parts[i] = kind[w[i].boneIndex0];   // Unity xếp xương nặng nhất ở ô đầu
            _parts[mesh] = parts;
            return parts;
        }
    }
}
