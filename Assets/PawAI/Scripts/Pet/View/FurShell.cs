using System;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Pet.View
{
    /// <summary>
    /// Lớp lông bay của 1 bé (24/12): thêm N vật liệu PawAI/ModelFur lên chính SkinnedMeshRenderer của model — da bọc xương 1 lần, các lớp vỏ vẽ lại
    /// lưới đã bọc nên luôn dính đúng thân dù bé làm gì. Số lớp theo máy và theo cỡ bé trên màn hình (xa thì ít dần rồi tắt hẳn, mắt không nhận ra).
    /// Chiều chải + độ dài sợi nằm trong lưới (<see cref="FurCoat"/>, CoatDress ghi); gió do shader đọc _PawAIWind; quán tính: <see cref="Tick"/>.
    /// </summary>
    public sealed class FurShell
    {
        /// <summary>DEV: −1 = tự chọn, 0 = tắt lông, số khác = ép số lớp.</summary>
        public static int Force = -1;

        /// <summary>Các mức số lớp; vỏ thưa thì sợi ngắn lại để không lộ vân từng lớp.</summary>
        private static readonly int[] Layers = { 0, 5, 8, 12 };
        private static readonly float[] Longness = { 0f, 0.55f, 0.8f, 1f };

        /// <summary>Máy yếu (như các cảnh khác): tối đa 5 lớp.</summary>
        public static bool LowEnd => QualitySettings.GetQualityLevel() <= 0 || SystemInfo.systemMemorySize < 2500;

        private static readonly int ShellId = Shader.PropertyToID("_Shell"), LenId = Shader.PropertyToID("_FurLen"), SwayId = Shader.PropertyToID("_FurSway");
        private static Shader _shader;
        private static Texture2D _strands;

        private readonly SkinnedMeshRenderer _smr;
        private readonly SpeciesModel.Built _built;
        private readonly Material[] _shells = new Material[Layers[Layers.Length - 1]];
        private readonly Material[][] _sets = new Material[Layers.Length][];
        private Material _skin;
        private int _level = -1;
        private float _long, _lenSet = -1f, _swaySet = -1f;

        /// <summary>Số lớp đang vẽ (bảng DEV).</summary>
        public int Shown => _level < 0 ? 0 : Layers[_level];

        private FurShell(SkinnedMeshRenderer smr, SpeciesModel.Built b)
        {
            _smr = smr;
            _built = b;
        }

        /// <summary>Mọc lông cho model vừa mặc bộ lông DNA. null = không mọc được (thiếu shader, lưới nhiều mảnh vật liệu).</summary>
        public static FurShell Attach(SkinnedMeshRenderer smr, float tile, SpeciesModel.Built b)
        {
            if (smr == null || smr.sharedMesh == null || smr.sharedMesh.subMeshCount != 1) return null;
            if (_shader == null) _shader = Shader.Find("PawAI/ModelFur");
            Material skin = smr.sharedMaterial;
            if (_shader == null || skin == null) return null;
            var f = new FurShell(smr, b) { _skin = skin };
            for (int i = 0; i < f._shells.Length; i++)
            {
                var m = new Material(_shader) { name = "ModelFur" + (i + 1) };
                m.CopyPropertiesFromMaterial(skin);
                m.renderQueue = 2510 + i;           // trong ra ngoài; sau trời, trước nước / hiệu ứng
                m.SetTexture("_FurNoise", Strands());
                m.SetFloat("_FurTile", tile);
                m.SetFloat(LenId, 0f);
                f._shells[i] = m;
                b.Owned.Add(m);
                b.Tint.Add(m);                      // bẩn, ướt, nhợt màu, hoá đá: đổi cùng da
                b.TintBase.Add(Color.white);
            }
            f.MakeSets();
            f.Show(LowEnd ? 1 : Layers.Length - 1);
            f._long = Longness[f._level];
            return f;
        }

        private void MakeSets()
        {
            for (int l = 0; l < Layers.Length; l++)
            {
                _sets[l] = new Material[1 + Layers[l]];
                _sets[l][0] = _skin;
                Array.Copy(_shells, 0, _sets[l], 1, Layers[l]);
            }
        }

        private void Show(int level)
        {
            if (level == _level) return;
            _level = level;
            int n = Layers[level];
            for (int i = 0; i < n; i++) _shells[i].SetFloat(ShellId, (i + 1f) / n);
            _smr.sharedMaterials = _sets[level];
            _lenSet = _swaySet = -1f;
        }

        /// <summary>Mỗi khung: chọn số lớp theo cỡ bé trên màn hình, đặt độ dài sợi (cỡ bé, lông ướt thì bết ngắn) và độ ngả vì quán tính.</summary>
        public void Tick(Camera cam, Vector3 at, float scale, float wet, System.Numerics.Vector3 sway, float dt)
        {
            if (_smr == null) return;
            if (_smr.sharedMaterial != _skin) Adopt();
            int want = Force >= 0 ? Nearest(Force) : Want(cam, at, scale);
            if (want < _level && Force < 0 && Want(cam, at, scale * 1.15f) >= _level) want = _level;   // ở ranh giới: đừng nhảy qua nhảy lại
            Show(want);
            if (_level == 0)
            {
                _long = 0f;
                return;
            }
            _long = Mathf.MoveTowards(_long, Longness[_level], dt * 1.5f);   // đổi mức: sợi dài / ngắn dần, không giật
            float len = scale * _long * (1f - 0.6f * Mathf.Clamp01(wet));
            float lean = sway.X * 3.1f + sway.Y * 5.3f + sway.Z * 7.7f;
            int n = Layers[_level];
            if (Mathf.Abs(len - _lenSet) > 0.004f)
            {
                _lenSet = len;
                for (int i = 0; i < n; i++) _shells[i].SetFloat(LenId, len);
            }
            if (Mathf.Abs(lean - _swaySet) > 0.004f)
            {
                _swaySet = lean;
                var v = new Vector4(sway.X, sway.Y, sway.Z, 0f);
                for (int i = 0; i < n; i++) _shells[i].SetVector(SwayId, v);
            }
        }

        private int Want(Camera cam, Vector3 at, float scale)
        {
            if (cam == null) return LowEnd ? 1 : 2;
            float d = Mathf.Max(0.3f, Vector3.Distance(cam.transform.position, at)), share = 0.85f * scale / (2f * d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad));   // bé chiếm mấy phần chiều cao màn hình
            int l = share > 0.2f ? 3 : share > 0.11f ? 2 : share > 0.05f ? 1 : 0;
            return LowEnd ? (share > 0.11f ? 1 : 0) : l;
        }

        private static int Nearest(int layers)
        {
            int l = 0;
            while (l + 1 < Layers.Length && Layers[l + 1] <= layers) l++;
            return l;
        }

        /// <summary>Có chỗ khác vừa thay vật liệu của bé bằng bản sao (đối thủ nhiễm bóng: VillainLook): dùng luôn bộ mới, đừng trả lại màu cũ.</summary>
        private void Adopt()
        {
            Material[] now = _smr.sharedMaterials;
            if (now == null || now.Length == 0 || now[0] == null) return;
            _skin = now[0];
            for (int i = 0; i < _shells.Length; i++)
                if (i + 1 < now.Length && now[i + 1] != null) _shells[i] = now[i + 1];
                else
                {
                    _shells[i] = new Material(_shells[i]);
                    MatColor.Set(_shells[i], MatColor.Get(_skin));
                    _built.Owned.Add(_shells[i]);
                }
            MakeSets();
            _level = -1;
        }

        /// <summary>Ảnh sợi lông dựng bằng code, chung cho mọi bé.</summary>
        private static Texture2D Strands()
        {
            if (_strands != null) return _strands;
            const int size = 256;
            byte[] d = FurCoat.Strands(size);
            var px = new Color32[size * size];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(d[4 * i], d[4 * i + 1], d[4 * i + 2], 255);
            _strands = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { name = "FurStrands", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
            _strands.SetPixels32(px);
            _strands.Apply(true, true);
            return _strands;
        }
    }
}
