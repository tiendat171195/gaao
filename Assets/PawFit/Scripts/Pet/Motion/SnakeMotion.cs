using System;
using System.Collections.Generic;
using System.Numerics;
using static PawFit.Pet.MotionMath;

namespace PawFit.Pet
{
    /// <summary>
    /// Chuyển động Rắn (Phase 20.4) trên bộ xương thân da liền (thân trước → spine_1..9 → chóp đuôi, cổ dựng lên từ thân trước):
    /// trườn = sóng uốn chạy từ đầu về đuôi (lúc trườn duỗi bớt chữ S lúc nghỉ cho sóng rõ), đầu luôn giữ hướng nhìn; nghỉ thì cổ đung đưa,
    /// thè lưỡi. Đòn: rụt cổ thành chữ S rồi phóng mổ (nanh), quấn siết (cuộn thân bóp từng nhịp rồi táp), phun (ngửa cổ ra sau rồi hất tới),
    /// nhìn hóa đá (ngẩng cao, đầu đứng im, mắt lóe sáng), rít (Tuyệt chiêu: ngẩng cao nhất, há rộng). Thủ: cuộn tròn, rụt đầu vào giữa.
    /// Tập tính: thè lưỡi, cuộn nghỉ, đung đưa, phơi nắng (duỗi thẳng). Ngủ: cuộn tròn, gục đầu lên thân.
    /// Dòng Mãng Xà Hai Đầu: 2 cổ, mỗi đầu ngó 1 kiểu.
    /// </summary>
    public sealed class SnakeMotion : CreatureMotion
    {
        private readonly int _body;
        private readonly int[] _spine;
        private readonly float[] _kappa;
        private readonly float _align;
        private readonly List<int> _necks = new List<int>(), _ups = new List<int>(), _heads = new List<int>(), _jaws = new List<int>();
        private readonly float _neckLen, _bodyR;
        private float _wave, _tongueT = -1f, _tongueTimer = 2.5f;

        public SnakeMotion(SculptSpec spec, SpeciesDef def, int seed) : base(spec, def, seed)
        {
            _body = Rig[SpeciesBones.Body];
            var sp = new List<int>();
            for (int i = 1; ; i++)
            {
                int b = Rig[SpeciesBones.SpineN(i)];
                if (b < 0) break;
                sp.Add(b);
            }
            _spine = sp.ToArray();
            // độ cong chữ S lúc nghỉ ở từng khớp (để duỗi thẳng khi cần)
            _kappa = new float[_spine.Length];
            int tip = Rig[SpeciesBones.SocketTailTip];
            Vector3 Pt(int k) => k < 0 ? Rig.Rest[_body] : k < _spine.Length ? Rig.Rest[_spine[k]] : tip >= 0 ? Rig.Rest[tip] : Rig.Rest[_spine[_spine.Length - 1]] - Vector3.UnitZ * 0.04f;
            for (int k = 0; k < _spine.Length; k++) _kappa[k] = YawBetween(Pt(k) - Pt(k - 1), Pt(k + 1) - Pt(k));
            _align = _spine.Length > 0 ? YawBetween(Pt(0) - Pt(-1), -Vector3.UnitZ) : 0f;
            for (int h = 1; h <= 3; h++)
            {
                int head = Rig[SpeciesBones.HeadN(h)];
                if (head < 0) break;
                _heads.Add(head);
                _necks.Add(Rig[SpeciesBones.NeckN(h)]);
                _ups.Add(Rig[SpeciesBones.NeckN(h) + "_up"]);
                _jaws.Add(Rig[SpeciesBones.JawN(h)]);
            }
            _neckLen = _necks.Count > 0 && _necks[0] >= 0 && _heads[0] >= 0 ? (Rig.Rest[_heads[0]] - Rig.Rest[_necks[0]]).Length() : 0.2f;
            _bodyR = _body >= 0 ? Math.Max(0.03f, Rig.Rest[_body].Y) : 0.06f;
        }

        /// <summary>Góc quay ngang (độ, quanh Y theo quy ước Unity) từ hướng a sang hướng b.</summary>
        private static float YawBetween(Vector3 a, Vector3 b)
        {
            a.Y = 0f;
            b.Y = 0f;
            if (a.LengthSquared() < 1e-10f || b.LengthSquared() < 1e-10f) return 0f;
            float cross = a.Z * b.X - a.X * b.Z;
            return MathF.Atan2(cross, Vector3.Dot(a, b)) / Deg;
        }

        protected override float MoveRef => 1.1f;
        protected override float BodyCenter => _bodyR;

        // ================================================================ trườn

        protected override void Locomotion(float dt, float m, ref MotionPose p)
        {
            float v = Speed / Math.Max(0.3f, Scale);
            _wave += dt * (0.5f + 0.25f * (1f - m) + (0.9f + 0.9f * v) * m);
            p.Straight += 0.55f * m;
            p.Sway += MathF.Sin(Clock * 0.9f) * 5f * (1f - m);   // nghỉ: cổ đung đưa nhẹ
            // thè lưỡi ngẫu nhiên
            if (_tongueT < 0f && (_tongueTimer -= dt) <= 0f)
            {
                _tongueT = 0f;
                _tongueTimer = Rand(1.8f, 4.5f);
            }
            if (_tongueT >= 0f)
            {
                _tongueT += dt / 0.5f;
                p.Jaw += Math.Max(0f, MathF.Sin(_tongueT * Pi * 4f)) * 7f;
                if (_tongueT >= 1f) _tongueT = -1f;
            }
        }

        // ================================================================ dựng xương

        protected override void Solve(float dt, float m, ref MotionPose p)
        {
            float straight = Clamp01(p.Straight), coil = Clamp01(p.Coil), raise = Clamp(p.NeckRaise, -1f, 1f);
            float amp = 4f + 26f * m;
            float ph = _wave * Tau;
            if (_body >= 0) Rig.Local[_body] = Euler(p.BodyPitch - raise * 10f, _align * Math.Max(straight, coil) + MathF.Sin(ph) * amp * 0.35f * (1f - coil) + p.BodyYaw, p.BodyRoll);
            int n = _spine.Length;
            for (int k = 0; k < n; k++)
            {
                float u = n > 1 ? k / (float)(n - 1) : 0f;
                float yaw = -_kappa[k] * Math.Max(straight, coil) + MathF.Sin(ph - (k + 1) * 0.95f) * amp * (0.7f + 0.5f * u) * (1f - 0.7f * coil)
                            + coil * (24f + 22f * u) + p.Sway * (1f - u) * 0.25f;   // cuộn: vòng ngoài rộng, chóp đuôi cuộn chặt vào trong
                float pitch = (k == 0 ? raise * 10f : 0f) - coil * 3f * Smooth(0.5f, 1f, u);
                Rig.Local[_spine[k]] = Euler(pitch, yaw, 0f);
            }
            Rig.Fk();

            // cổ: vươn (+) / rụt chữ S (−), ngẩng cao; đầu giữ hướng nhìn chính xác
            float reach = Clamp(p.NeckReach, -1f, 1f), sCurve = Math.Max(0f, -reach), lunge = Math.Max(0f, reach);
            Quaternion bw = _body >= 0 ? Rig.WorldRot[_body] : Quaternion.Identity;
            for (int h = 0; h < _heads.Count; h++)
            {
                int neck = _necks[h], up = _ups[h], head = _heads[h];
                float own = _heads.Count > 1 ? MathF.Sin(Clock * 1.2f + h * 2.3f) * 14f : 0f;
                if (neck >= 0)
                {
                    Rig.Local[neck] = Euler(lunge * 34f - raise * 18f - sCurve * 32f, p.Sway * 0.7f + own * 0.4f, 0f);
                    Rig.Offset[neck] = new Vector3(0f, raise * 0.1f, lunge * 0.3f) * _neckLen;
                }
                if (up >= 0) Rig.Local[up] = Euler(-lunge * 10f + raise * 8f + sCurve * 50f, p.Sway * 0.4f, 0f);
                if (neck >= 0) Rig.FkFrom(neck);
                Quaternion want = Slerp(bw, Quaternion.Identity, 0.9f) * Euler(p.HeadPitch, p.HeadYaw + own, p.HeadRoll);
                int par = Rig.Parent[head];
                Rig.SetWorldRot(head, want);
                if (par >= 0) Rig.Local[head] = Quaternion.Normalize(Inv(Rig.WorldRot[par]) * want);
                int jaw = _jaws[h];
                if (jaw >= 0) Rig.Local[jaw] = Euler(Clamp(p.Jaw, 0f, 45f), 0f, 0f);
            }
        }

        // ================================================================ đòn

        protected override void AttackPose(AttackMotion motion, AttackClock c, ref MotionPose p)
        {
            float ant = c.Ant, hit = c.Hit, on = Math.Max(ant, hit);
            float tau = c.T / Math.Max(0.05f, c.Windup);
            switch (motion)
            {
                case AttackMotion.Constrict:   // cuộn thân bóp từng nhịp, vươn táp
                {
                    float squeeze = MathF.Sin(c.T * 14f);
                    p.Coil += (0.35f + 0.12f * squeeze) * on;
                    p.Sway += squeeze * 10f * on;
                    p.NeckReach += -0.4f * ant + 0.7f * hit;
                    p.NeckRaise += 0.3f * ant;
                    p.Jaw += 20f * ant + 26f * hit;
                    p.HeadPitch += 10f * hit;
                    break;
                }
                case AttackMotion.Spit:
                case AttackMotion.Breath:   // ngửa cổ ra sau rồi hất tới phun
                    p.NeckRaise += 0.55f * ant + 0.1f * hit;
                    p.NeckReach += -0.55f * ant + 0.55f * hit;
                    p.HeadPitch += -26f * ant + 14f * hit;
                    p.Jaw += 8f * ant + 40f * hit;
                    p.Coil += 0.15f * on;
                    break;
                case AttackMotion.Gaze:   // ngẩng cao, đầu đứng im, mắt lóe sáng
                    p.NeckRaise += 0.95f * on;
                    p.NeckReach += 0.15f * hit;
                    p.HeadPitch += 6f * on;
                    p.Coil += 0.25f * on;
                    p.Glare = Math.Max(p.Glare, Smooth(0.2f, 0.8f, tau) * (1f - c.Rec));
                    p.Sway += MathF.Sin(c.T * 3f) * 6f * ant;
                    break;
                case AttackMotion.Roar:   // rít: ngẩng cao nhất, há rộng
                    p.NeckRaise += 1f * on;
                    p.NeckReach += -0.3f * ant + 0.35f * hit;
                    p.HeadPitch += -14f * ant + 8f * hit;
                    p.Jaw += 14f * ant + 42f * hit;
                    p.Coil += 0.3f * on;
                    break;
                default:   // rụt chữ S rồi phóng mổ (đòn nhiều nhát: táp liên tiếp)
                {
                    float rapid = c.Before ? 0f : Math.Max(0f, MathF.Sin(c.After * 30f));
                    p.NeckReach += -0.8f * ant + Math.Max(hit * (c.Before ? 1f : 0.55f), rapid);
                    p.NeckRaise += 0.3f * ant;
                    p.HeadPitch += -6f * ant + 12f * hit;
                    p.Jaw += 26f * ant + 30f * Math.Max(hit, rapid);
                    p.Coil += 0.22f * ant;
                    p.Straight += 0.35f * hit;
                    break;
                }
            }
        }

        protected override void GuardPose(float g, ref MotionPose p)
        {
            p.Coil += 0.85f * g;
            p.NeckReach -= 0.65f * g;
            p.NeckRaise -= 0.25f * g;
            p.HeadPitch -= 8f * g;
            p.Jaw += 12f * g;
        }

        // ================================================================ tập tính, ăn, ngủ, trò

        protected override void IdlePose(IdleAct act, float t, ref MotionPose p)
        {
            float hold = Hold(t, 0.2f, 0.8f), bell = Bell(t);
            switch (act)
            {
                case IdleAct.TongueFlick:   // ngẩng nhẹ, thè lưỡi liên tục
                    p.NeckRaise += 0.3f * hold;
                    p.Jaw += Math.Max(0f, MathF.Sin(t * Pi * 10f)) * 9f * hold;
                    p.HeadYaw += MathF.Sin(t * Tau) * 20f * hold;
                    break;
                case IdleAct.CoilRest:
                    p.Coil += hold;
                    p.NeckRaise -= 0.4f * hold;
                    p.HeadPitch += 12f * hold;
                    break;
                case IdleAct.Sway:   // đung đưa hình số 8
                    p.Sway += MathF.Sin(t * Tau * 1.5f) * 24f * hold;
                    p.HeadRoll += MathF.Sin(t * Tau * 3f) * 10f * hold;
                    p.NeckRaise += 0.4f * hold;
                    break;
                case IdleAct.Sunbathe:   // phơi nắng: duỗi thẳng, cằm sát đất
                    p.Straight += hold;
                    p.NeckRaise -= 0.8f * hold;
                    p.HeadPitch += 18f * hold;
                    break;
                default:
                    p.Sway += MathF.Sin(t * Tau) * 15f * bell;
                    break;
            }
        }

        protected override void EatPose(float t, ref MotionPose p)   // nuốt chửng: vươn cổ há to rồi nuốt
        {
            float bell = Bell(t);
            p.NeckReach += 0.6f * bell;
            p.HeadPitch += 18f * bell;
            p.Jaw += (t < 0.5f ? Bell(t * 2f) : 0f) * 40f;
            p.Sway += MathF.Sin(t * 20f) * 6f * (t > 0.5f ? bell : 0f);
        }

        protected override void SleepPose(float k, ref MotionPose p)
        {
            p.Coil += k;
            p.NeckRaise -= 0.9f * k;
            p.NeckReach -= 0.2f * k;
            p.HeadPitch += 24f * k;
        }

        protected override void CryPose(float s, ref MotionPose p)   // rít
        {
            p.NeckRaise += 0.5f * s;
            p.Jaw += 30f * s;
            p.HeadPitch -= 10f * s;
        }

        protected override void YawnPose(float s, ref MotionPose p)
        {
            p.NeckRaise += 0.3f * s;
            p.Jaw += 44f * s;
            p.HeadPitch -= 14f * s;
        }

        /// <summary>Rắn bơi (Phase 21.5): trườn sóng trên mặt nước như trên cạn, đầu ngẩng khỏi nước, thân duỗi dài hơn.</summary>
        protected override void SwimPose(float s, float m, ref MotionPose p)
        {
            p.NeckRaise += 0.2f * s;
            p.HeadPitch -= 6f * s;
            p.Coil *= 1f - s;
            p.Straight = Math.Max(p.Straight, 0.3f * s);
            p.Sway += MathF.Sin(Clock * 3.2f) * 8f * s * (1f - m);   // đứng yên trên nước: vẫn uốn nhẹ cho khỏi chìm
        }

        protected override void BathePose(float t, float k, ref MotionPose p)   // lắc rũ nước: sóng nhanh khắp thân
        {
            p.Sway += MathF.Sin(t * 50f) * 20f * k;
            p.HeadRoll += MathF.Sin(t * 50f + 1f) * 16f * k;
        }

        protected override void TrickPose(TrickKind kind, float t, ref MotionPose p)
        {
            float hold = Hold(t, 0.2f, 0.8f), bell = Bell(t);
            switch (kind)
            {
                case TrickKind.Sit:   // cuộn tròn, ngẩng cao ngoan ngoãn
                    p.Coil += 0.7f * hold;
                    p.NeckRaise += 0.8f * hold;
                    p.HeadPitch -= 8f * hold;
                    break;
                case TrickKind.Spin:
                    p.Spin += 360f * Smooth(Clamp01((t - 0.08f) / 0.84f));
                    p.Coil += 0.4f * bell;
                    break;
                case TrickKind.Jump:   // bật thẳng người lên
                {
                    float a = Clamp01((t - 0.2f) / 0.6f);
                    float air = t >= 0.2f && t < 0.8f ? 4f * a * (1f - a) : 0f;
                    p.Leap += 2.5f * _bodyR * air;
                    p.Straight += air;
                    p.Coil += t < 0.2f ? 0.5f * Bell(t / 0.4f) : 0f;
                    p.NeckRaise += 0.6f * air;
                    p.Jaw += 20f * air;
                    break;
                }
                case TrickKind.Roll:
                    p.Coil += 0.5f * hold;
                    p.RollSide += 360f * Smooth(Clamp01((t - 0.15f) / 0.7f));
                    break;
                case TrickKind.Bow:
                    p.NeckRaise -= 0.5f * hold;
                    p.HeadPitch += 35f * hold;
                    break;
                default:   // nhảy múa: uốn chữ S lắc lư, đầu gật theo nhịp
                {
                    float env = Hold(t, 0.08f, 0.92f), beat = t * 6f;
                    p.Sway += 26f * MathF.Sin(beat * Pi * 0.5f) * env;
                    p.NeckRaise += (0.5f + 0.3f * MathF.Sin(beat * Pi)) * env;
                    p.HeadRoll += 16f * MathF.Sin(beat * Pi * 0.5f + 1f) * env;
                    p.Jaw += 12f * Math.Max(0f, MathF.Sin(beat * Pi)) * env;
                    break;
                }
            }
        }
    }
}
