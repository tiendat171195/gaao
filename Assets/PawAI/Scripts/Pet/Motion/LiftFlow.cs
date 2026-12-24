using System;
using System.Numerics;
using static PawAI.Pet.MotionMath;

namespace PawAI.Pet
{
    /// <summary>
    /// Làm êm phần nâng khỏi mặt đất: phép nâng tính lại từ đầu mỗi khung nên chỗ chạm đổi từ gót sang gối là góc xoay nhảy theo.
    /// Ở đây giữ góc ĐANG nâng của từng khớp rồi cho nó trôi tới góc cần nâng qua 2 lớp trễ (bắt đầu từ vận tốc 0, tới nơi êm), có chặn tốc độ xoay. C# thuần, không cấp phát lúc chạy.
    /// </summary>
    public sealed class LiftFlow
    {
        /// <summary>Khớp nâng nhanh nhất bấy nhiêu độ mỗi giây (gối lật sang nghiệm khác thì cũng chỉ xoay từ từ).</summary>
        private const float Fastest = 900f;

        private readonly float _rate;
        private readonly CreatureRig _rig;
        private readonly Quaternion[] _was, _slow, _shown;

        public LiftFlow(CreatureRig rig, float rate)
        {
            _rate = rate;
            _rig = rig;
            _was = new Quaternion[rig.Count];
            _slow = new Quaternion[rig.Count];
            _shown = new Quaternion[rig.Count];
            Reset();
        }

        /// <summary>Không khớp nào còn đang được nâng.</summary>
        public bool Idle { get; private set; }

        public void Reset()
        {
            for (int i = 0; i < _shown.Length; i++) _slow[i] = _shown[i] = Quaternion.Identity;
            Idle = true;
        }

        /// <summary>Gọi trước khi nâng: nhớ dáng gốc.</summary>
        public void Begin() => Array.Copy(_rig.Local, _was, _was.Length);

        /// <summary>Gọi sau khi nâng: đổi dáng "nâng ngay lập tức" thành dáng nâng êm rồi tính lại cả bộ xương.</summary>
        public void End(float dt)
        {
            float k = 1f - MathF.Exp(-_rate * dt);
            Idle = true;
            for (int i = 0; i < _was.Length; i++)
            {
                Quaternion want = Quaternion.Normalize(_rig.Local[i] * Inv(_was[i]));
                _slow[i] = Slerp(_slow[i], want, k);
                float turn = 2f * MathF.Acos(Math.Min(1f, MathF.Abs(Quaternion.Dot(_shown[i], _slow[i])))) / Deg;
                _shown[i] = Slerp(_shown[i], _slow[i], Math.Min(k, Fastest * dt / Math.Max(1e-3f, turn)));
                if (MathF.Abs(_shown[i].W) > 0.999999f && MathF.Abs(_slow[i].W) > 0.999999f)
                {
                    _rig.Local[i] = _was[i];
                    continue;
                }
                Idle = false;
                _rig.Local[i] = Quaternion.Normalize(_shown[i] * _was[i]);
            }
            _rig.Fk();
        }
    }
}
