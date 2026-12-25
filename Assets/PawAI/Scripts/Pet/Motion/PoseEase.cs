using System;
using System.Numerics;
using static PawAI.Pet.MotionMath;

namespace PawAI.Pet
{
    /// <summary>
    /// Lưới an toàn chống giật (24/12, Dat: "không lỗi"): các phép giải (gập gối 2 khớp, tựa cằm xuống đất, đổi động tác) đôi khi cho 2 nghiệm cách xa nhau
    /// ở 2 khung liền kề nên khớp bật 1 cái. Ở đây khớp nào đổi góc nhanh ĐỘT NGỘT so với khung trước thì giữ dáng đang hiện rồi trôi êm về dáng mới
    /// trong ~0,2 giây (bắt đầu từ vận tốc 0, hãm dần). Cử động nhanh mà có đà (vung tay cào, chạy) không bị đụng tới. C# thuần, không cấp phát lúc chạy.
    /// </summary>
    public sealed class PoseEase
    {
        private readonly Quaternion[] _shown, _fix;
        private readonly Vector3[] _shownAt, _fixAt;
        private readonly float[] _turn, _move, _age;
        private readonly int[] _group;   // 1 chân = 1 nhóm: đỡ cả chân cùng lúc thì bàn chân mới đi thẳng đường
        private readonly bool[] _hit = new bool[4];
        private bool _ready;

        public PoseEase(string[] names)
        {
            int bones = names.Length;
            _group = new int[bones];
            for (int b = 0; b < bones; b++)
            {
                string s = names[b] ?? "";
                _group[b] = s.StartsWith("leg_", StringComparison.Ordinal) && s.Length >= 6 ? (s[4] == 'f' ? 0 : 2) + (s[5] == 'l' ? 0 : 1) : -1;
            }
            _shown = new Quaternion[bones];
            _fix = new Quaternion[bones];
            _shownAt = new Vector3[bones];
            _fixAt = new Vector3[bones];
            _turn = new float[bones];
            _move = new float[bones];
            _age = new float[bones];
        }

        /// <summary>Số lần đã phải đỡ (test / bảng DEV đọc).</summary>
        public int Caught { get; private set; }

        public void Reset() => _ready = false;

        /// <summary>
        /// `watch` = đang ở đoạn hay bật (nằm, ngồi, lăn); đi, chạy, nhảy, đánh thì bước chân đã có đà riêng, chỉ để phần đang đỡ tan nốt.
        /// `sharp` = độ được phép tăng tốc mỗi khung 1/60 giây. `far` = quãng dời khớp được phép tăng (m). Sửa rig tại chỗ, true = có đổi (cần tính lại Fk).
        /// </summary>
        public bool Step(CreatureRig rig, float dt, bool watch, float sharp = 7f, float far = 0.012f)
        {
            int n = _shown.Length;
            float k = Clamp(dt * 60f, 0.5f, 4f);
            bool any = false;
            Array.Clear(_hit, 0, 4);
            for (int b = 0; b < n && watch && _ready; b++)
                if (_group[b] >= 0 && Sudden(Between(_shown[b], _fix[b] * rig.Local[b]), _turn[b], sharp * k)) _hit[_group[b]] = true;
            for (int b = 0; b < n; b++)
            {
                Quaternion q = rig.Local[b];
                Vector3 o = rig.Offset[b];
                if (!_ready)
                {
                    _shown[b] = q;
                    _shownAt[b] = o;
                    _fix[b] = Quaternion.Identity;
                    _fixAt[b] = Vector3.Zero;
                    _turn[b] = _move[b] = 0f;
                    continue;
                }
                float turn = Between(_shown[b], _fix[b] * q), move = (o + _fixAt[b] - _shownAt[b]).Length();   // so với dáng ĐANG HIỆN: nghiệm nhảy qua nhảy lại từng khung cũng đỡ được
                if (watch && (_group[b] >= 0 ? _hit[_group[b]] : Sudden(turn, _turn[b], sharp * k)))
                {
                    _fix[b] = Quaternion.Normalize(_shown[b] * Inv(q));
                    _age[b] = 0f;
                    Caught++;
                }
                if (watch && (move - 1.6f * _move[b] > far * k || (_group[b] >= 0 && _hit[_group[b]])))
                {
                    _fixAt[b] = _shownAt[b] - o;
                    _age[b] = 0f;
                    Caught++;
                }
                bool idle = MathF.Abs(_fix[b].W) > 0.99999f && _fixAt[b].LengthSquared() < 1e-8f;
                if (!idle)
                {
                    float left = Left(_age[b]), fade = left > 1e-12f ? 1f - Left(_age[b] + dt) / left : 1f;   // đỡ lâu quá: phần còn lại về 0, đừng chia 0/0
                    _age[b] += dt;
                    _fix[b] = Slerp(_fix[b], Quaternion.Identity, fade);
                    _fixAt[b] *= 1f - fade;
                    rig.Local[b] = Quaternion.Normalize(_fix[b] * q);
                    rig.Offset[b] = o + _fixAt[b];
                    any = true;
                }
                else
                {
                    _fix[b] = Quaternion.Identity;
                    _fixAt[b] = Vector3.Zero;
                }
                _turn[b] = Between(_shown[b], rig.Local[b]);
                _move[b] = (rig.Offset[b] - _shownAt[b]).Length();
                _shown[b] = rig.Local[b];
                _shownAt[b] = rig.Offset[b];
            }
            _ready = true;
            return any;
        }

        /// <summary>Quay nhanh hơn hẳn khung trước, hoặc nhanh quá mức một khớp thật quay nổi (~1200°/giây).</summary>
        private static bool Sudden(float turn, float before, float sharp) => turn - 1.6f * before > sharp || turn > 2.8f * sharp;

        /// <summary>Phần lệch còn lại sau t giây (tắt dần tới hạn).</summary>
        private static float Left(float t) => (1f + 22f * t) * MathF.Exp(-22f * t);

        private static float Between(Quaternion a, Quaternion b) => 2f * MathF.Acos(Math.Min(1f, MathF.Abs(Quaternion.Dot(a, b)))) / Deg;
    }
}
