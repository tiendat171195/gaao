using System;
using System.Numerics;
using static PawAI.Pet.MotionMath;

namespace PawAI.Pet
{
    /// <summary>
    /// Ánh nhìn của mắt vẽ bằng shader (26/12, Dat: "mắt vẫn hơi vô hồn"): trước đây con ngươi đóng đinh giữa khe mắt nên bé nhìn xuyên qua mọi thứ.
    /// Giờ 2 mắt cùng nhắm vào 1 điểm như thú thật:
    ///  * có chỗ để nhìn thì mắt đảo tới trước, đầu quay theo sau; đầu quay thì mắt vẫn giữ điểm đang nhìn;
    ///  * rảnh thì tự đưa mắt chỗ này chỗ kia, hay ngước nhìn bạn;
    ///  * mắt không bao giờ đứng im hẳn: những cú nhích rất nhỏ vài lần mỗi giây;
    ///  * con ngươi co giãn theo ánh sáng, giãn lên khi thấy thứ mới, mí trên lên xuống theo mắt, vui thì mí dưới đẩy lên.
    /// C# thuần. Hướng tính trong thế giới, số đưa cho shader tính trong toạ độ khe mắt.
    /// </summary>
    public sealed class EyeGaze
    {
        /// <summary>Mắt đảo trong hốc tối đa (độ): ngang, xuống, lên.</summary>
        public const float MaxYaw = 27f, MaxDown = 17f, MaxUp = 20f;

        /// <summary>Từ mắt tới thứ đang nhìn (mét, thế giới). null = tự đưa mắt.</summary>
        public Vector3? Target;

        /// <summary>Từ mắt tới người chơi (camera). null = không ở gần.</summary>
        public Vector3? Owner;

        /// <summary>Hướng mặt lúc này: mặt nhìn thẳng (+Z) → thế giới.</summary>
        public Quaternion Head = Quaternion.Identity;

        /// <summary>0 = đêm tối .. 1 = nắng gắt.</summary>
        public float Light = 0.7f;

        /// <summary>0..1: vui / được vuốt; mệt, buồn ngủ; chăm chú (rình, đánh, chạy).</summary>
        public float Happy, Tired, Alert;

        /// <summary>Mắt đang đảo bao nhiêu trong hốc (độ): + phải của bé, + lên.</summary>
        public float Yaw { get; private set; }

        public float Pitch { get; private set; }

        /// <summary>Thứ đang nhìn gần tới đâu (0 = xa .. 1 = sát mũi): 2 con ngươi chụm vào.</summary>
        public float Near { get; private set; }

        /// <summary>Cỡ con ngươi so với gene (1 = như gene).</summary>
        public float Pupil { get; private set; } = 1f;

        /// <summary>Mí trên hạ (phần của nửa trên mắt), mí dưới đẩy lên.</summary>
        public float UpperLid { get; private set; } = RelaxedLid;

        public float LowerLid { get; private set; }

        /// <summary>Đang ngước nhìn bạn.</summary>
        public bool AtOwner { get; private set; }

        /// <summary>Mắt đang đảo nhanh sang chỗ khác.</summary>
        public bool Jumping => _jump >= 0f;

        /// <summary>Mí trên lúc thường: che nhẹ mép trên mống mắt. Mở toang thấy trọn vòng tròn thì nhìn như đang hoảng.</summary>
        public const float RelaxedLid = 0.07f;

        private readonly Random _rnd;
        private Vector3 _aim = Vector3.UnitZ, _from, _to, _fix = Vector3.UnitZ;
        private float _jump = -1f, _jumpSeconds, _rest, _hold, _jitterT, _jx, _jy, _surprise, _wave;
        private bool _ready;

        public EyeGaze(int seed) { _rnd = new Random(seed * 17 + 3); }

        private float R(float a, float b) => a + (b - a) * (float)_rnd.NextDouble();

        /// <summary>Hướng (thế giới) → góc trong đầu (độ).</summary>
        private void Angles(Vector3 dir, out float yaw, out float pitch)
        {
            Vector3 d = Rotate(Inv(Head), dir);
            yaw = MathF.Atan2(d.X, d.Z) / Deg;
            pitch = MathF.Asin(Clamp(d.Y, -1f, 1f)) / Deg;
        }

        private Vector3 Ahead(float yaw, float pitch)
        {
            float cp = MathF.Cos(pitch * Deg);
            return Rotate(Head, new Vector3(MathF.Sin(yaw * Deg) * cp, MathF.Sin(pitch * Deg), MathF.Cos(yaw * Deg) * cp));
        }

        private static Vector3 Unit(Vector3 v) => v.LengthSquared() > 1e-10f ? Vector3.Normalize(v) : Vector3.UnitZ;

        private static bool Usable(Vector3? v) => v.HasValue && Finite(v.Value) && v.Value.LengthSquared() > 1e-6f;

        public void Step(float dt)
        {
            if (!(dt > 0f)) return;
            dt = Math.Min(dt, 0.1f);
            if (!Finite(Head) || Head.LengthSquared() < 1e-6f) Head = Quaternion.Identity;

            // ---- nhìn vào đâu
            Vector3 want;
            float far = 4f;
            _hold -= dt;
            if (Usable(Target))
            {
                far = Target.Value.Length();
                want = Target.Value / far;
                AtOwner = false;
                _hold = 0f;
            }
            else
            {
                Angles(_fix, out float fy, out float fp);
                bool lost = Math.Abs(fy) > MaxYaw + 6f || fp > MaxUp + 6f || fp < -MaxDown - 6f;
                if (!_ready || _hold <= 0f || lost || (AtOwner && !Usable(Owner))) Wander();
                if (AtOwner)
                {
                    far = Owner.Value.Length();
                    _fix = Owner.Value / far;
                }
                want = _fix;
            }

            // ---- mắt đảo: nhích xa thì phóng 1 cú rồi dừng, nhích gần thì trôi theo
            _jitterT -= dt;
            if (_jitterT <= 0f)
            {
                _jitterT = R(0.35f, 1.3f);
                float k = 1f - 0.6f * Clamp01(Alert);
                _jx = R(-1.5f, 1.5f) * k;
                _jy = R(-1.1f, 1.1f) * k;
            }
            Angles(want, out float wy, out float wp);
            want = Ahead(wy + _jx, wp + _jy);
            if (!_ready)
            {
                _aim = want;
                _ready = true;
            }
            _rest -= dt;
            float miss = MathF.Acos(Clamp(Vector3.Dot(_aim, want), -1f, 1f)) / Deg;
            if (_jump < 0f && miss > 2.2f && _rest <= 0f)
            {
                _from = _aim;
                _to = want;
                _jump = 0f;
                _jumpSeconds = 0.035f + 0.0022f * Math.Min(miss, 45f);
                if (miss > 14f) _surprise = Math.Max(_surprise, Usable(Target) ? 1f : 0.35f);   // thấy thứ mới: con ngươi giãn lên một nhịp
            }
            if (_jump >= 0f)
            {
                _jump += dt / _jumpSeconds;
                _aim = Unit(Vector3.Lerp(_from, _to, Smooth(Clamp01(_jump))));
                if (_jump >= 1f)
                {
                    _jump = -1f;
                    _rest = 0.09f;
                }
            }
            else _aim = Unit(Vector3.Lerp(_aim, want, 1f - MathF.Exp(-9f * dt)));

            Angles(_aim, out float ey, out float ep);
            Yaw = Clamp(ey, -MaxYaw, MaxYaw);
            Pitch = Clamp(ep, -MaxDown, MaxUp);
            Near = Damp(Near, Clamp01(0.45f / Math.Max(0.2f, far)), 6f, dt);

            // ---- con ngươi + mí
            _wave += dt;
            _surprise = Math.Max(0f, _surprise - dt * 0.9f);
            float light = Clamp01(Light), breathe = 0.022f * MathF.Sin(_wave * 1.9f) + 0.016f * MathF.Sin(_wave * 3.1f + 1.3f);
            float pupil = Lerp(1.38f, 0.86f, light) * (1f + 0.16f * _surprise + breathe);
            Pupil = Damp(Pupil, pupil, pupil < Pupil ? 5f : 2.2f, dt);   // co nhanh, giãn chậm
            float up = RelaxedLid * (1f - 0.9f * Clamp01(Alert)) * (1f - 0.7f * Clamp01(_surprise)) + 0.2f * Clamp01(Tired) + 0.05f * Clamp01(Happy);
            UpperLid = Damp(UpperLid, up, 8f, dt);
            LowerLid = Damp(LowerLid, 0.34f * Clamp01(Happy) + 0.1f * Clamp01(Tired), 6f, dt);
        }

        /// <summary>Rảnh: chọn chỗ mới để nhìn. Gần nửa số lần là ngước nhìn bạn, nếu bạn ở trong tầm mắt.</summary>
        private void Wander()
        {
            bool was = AtOwner;
            AtOwner = false;
            if (Usable(Owner))
            {
                Angles(Vector3.Normalize(Owner.Value), out float oy, out float op);
                AtOwner = Math.Abs(oy) < MaxYaw + 2f && op < MaxUp + 4f && op > -MaxDown && _rnd.NextDouble() < (was ? 0.3 : 0.62);
            }
            if (AtOwner)
            {
                _fix = Vector3.Normalize(Owner.Value);
                _hold = R(1.6f, 4.2f);
                return;
            }
            float calm = 1f - 0.6f * Clamp01(Alert);
            _fix = Ahead((R(-1f, 1f) + R(-1f, 1f)) * 11f * calm, (R(-1f, 1f) + R(-0.9f, 0.7f)) * 6.5f * calm);
            _hold = R(0.7f, 2.6f);
        }

        /// <summary>Tâm mống mắt lệch bao nhiêu trong khe mắt (đơn vị = nửa bề ngang mắt; X + = phía thái dương, Y + = lên). `eye` 0 = trái (−X), 1 = phải.</summary>
        public Vector2 Offset(int eye) => Offset(eye, Yaw, Pitch, Near);

        public static Vector2 Offset(int eye, float yaw, float pitch, float near)
        {
            float side = eye == 0 ? -1f : 1f;
            // mắt mèo gắn hơi chếch ra 2 bên: nhìn thẳng thì con ngươi đã ngả vào trong một chút, nhìn gần thì chụm thêm
            return new Vector2(side * 0.6f * MathF.Sin(yaw * Deg) - 0.06f - 0.07f * Clamp01(near), 0.52f * MathF.Sin(pitch * Deg));
        }
    }
}
