using System;
using System.Numerics;
using static PawFit.Pet.MotionMath;

namespace PawFit.Pet
{
    /// <summary>
    /// Chuyển động Rồng (Phase 20.4) trên bộ xương thân da liền: đi nặng nề 4 chân (thân lắc, đuôi đung đưa ngược nhịp, cánh xếp sát lưng),
    /// chạy kiệu; chạy nhanh / muốn bay thì bay lượn: cánh màng vỗ chậm mà mạnh (cẳng cánh trễ nhịp, gập lại khi nâng), chân co, đuôi
    /// lượn sóng. Cổ 2 đốt uốn chữ S. Đòn: hít vào (cổ ngửa, ngực ưỡn, cánh nửa xòe) rồi vươn cổ phun, chồm lên xòe rộng cánh gầm,
    /// đập cánh tạo gió, bão cánh (bay vút lên vỗ dữ dội), quất đuôi xoay người, đứng dậy 2 chân rồi đập xuống, cào, cắn, lao móng.
    /// Thủ: 2 cánh ôm kín trước người, cúi đầu. Tập tính: phả khói, xòe cánh, quét đuôi, vươn vai. Ngủ: nằm, cổ vòng sang bên, cánh xếp, đuôi quấn.
    /// </summary>
    public sealed class DragonMotion : QuadMotion
    {
        private readonly int _wingL, _wingR, _foreL, _foreR;
        private float _flapPh;

        public DragonMotion(SculptSpec spec, SpeciesDef def, int seed) : base(spec, def, seed)
        {
            _wingL = Rig[SpeciesBones.WingL];
            _wingR = Rig[SpeciesBones.WingR];
            _foreL = Rig[SpeciesBones.WingL + "_fore"];
            _foreR = Rig[SpeciesBones.WingR + "_fore"];
            WalkHz = 1.05f;
            RunHz = 1.8f;
            RunFrom = 1.0f;
            RunTo = 2.4f;
            RunOff = new[] { 0f, 0.5f, 0.5f, 0f };   // chạy kiệu
            Stab = 0.62f;
            HeadBase = 2f;
            TailRate = 1.3f;
            TailAmp = 9f;
            TailBaseLift = 2f;
            TailSpread = 0.3f;
            TailTipCurl = 6f;
            ArchDeg = 8f;
            RearPitch = 40f;
            NeckShare = 0.3f;
        }

        protected override float MoveRef => 1.4f;
        protected override float HoverHeight => 0.62f;

        protected override bool WantsAir() =>
            AtkT >= 0f && (AtkMotion == AttackMotion.WingStorm || AtkMotion == AttackMotion.TalonDive);

        protected override void Locomotion(float dt, float m, ref MotionPose p)
        {
            base.Locomotion(dt, m * (1f - Air), ref p);
            float air = Air;
            // đi bộ: thân lắc nặng, cánh xếp; bay: vỗ cánh chậm mạnh, co chân, ngóc đầu
            p.WingFold += 0.55f * m * (1f - air);
            p.BodyRoll += MathF.Sin(Gait * Tau) * 3f * m * (1f - air);
            if (air > 0.01f)
            {
                _flapPh += dt * (1.9f + 0.4f * m);
                float f = Frac(_flapPh);
                float shape = f < 0.42f ? MathF.Cos(Pi * f / 0.42f) : -MathF.Cos(Pi * (f - 0.42f) / 0.58f);
                p.Wing = Math.Max(p.Wing, air);
                p.Flap += air * (48f * shape + 6f);
                p.Tuck = Math.Max(p.Tuck, 0.85f * air);
                p.BodyPitch += air * (-8f * (1f - m) + 6f * m);
                p.NeckReach += 0.25f * air;
                p.TailLift += 4f * air;
                p.TailWag += 0.5f * air;
                p.Leap += 0.04f * LegH * MathF.Sin(_flapPh * Tau - 0.5f) * air;
            }
            else
            {
                p.Flap += MathF.Sin(Clock * 1.3f) * 3f;   // cánh "thở" nhè nhẹ
                p.NeckRaise += MathF.Sin(Clock * 0.9f) * 0.06f;
            }
        }

        /// <summary>
        /// Cánh màng: vai quay quanh trục dọc thân (vỗ lên / xuống), quanh trục đứng (ôm ra trước / xếp ra sau), quanh trục ngang (ngả ra sau khi xếp);
        /// cẳng cánh (ngón căng màng) mở ra khi xòe, gập vào khi xếp, trễ nhịp khi vỗ.
        /// </summary>
        protected override void SolveExtra(float dt, float m, ref MotionPose p)
        {
            float spread = Clamp01(p.Wing), fold = Clamp01(p.WingFold) * (1f - spread), lag = MathF.Sin(_flapPh * Tau - 1.2f) * 26f * Air;
            for (int k = 0; k < 2; k++)
            {
                int w = k == 0 ? _wingL : _wingR, fore = k == 0 ? _foreL : _foreR;
                if (w < 0) continue;
                float s = k == 0 ? -1f : 1f;
                float raise = p.Flap - spread * 22f - fold * 18f;
                Quaternion q = Axis(Vector3.UnitY, -s * (p.WingFwd + p.WingSweep * 70f - fold * 28f)) * Axis(Vector3.UnitX, -fold * 38f + spread * 6f) * Axis(Vector3.UnitZ, s * raise);
                Rig.Local[w] = q;
                if (fore >= 0) Rig.Local[fore] = Axis(Vector3.UnitZ, s * (spread * 34f - fold * 30f + lag * 0.6f)) * Axis(Vector3.UnitY, -s * fold * 25f);
            }
        }

        // ================================================================ đòn

        protected override void AttackPose(AttackMotion motion, AttackClock c, ref MotionPose p)
        {
            float ant = c.Ant, hit = c.Hit, on = Math.Max(ant, hit);
            float tau = c.T / Math.Max(0.05f, c.Windup);
            switch (motion)
            {
                case AttackMotion.Breath:   // hít vào: cổ ngửa, ngực ưỡn, cánh nửa xòe → vươn cổ phun
                    p.NeckRaise += 0.6f * ant - 0.25f * hit;
                    p.NeckReach += -0.5f * ant + 0.75f * hit;
                    p.HeadPitch += -24f * ant + 8f * hit;
                    p.Jaw += 6f * ant + 42f * hit;
                    p.Rear += 0.18f * ant;
                    p.Arch -= 0.3f * ant;
                    p.Wing = Math.Max(p.Wing, 0.45f * ant + 0.75f * hit);
                    p.Flap += 18f * hit;
                    p.BodyPitch += 6f * hit;
                    p.Crouch += 0.15f * hit;
                    p.TailLift += 8f * hit;
                    break;
                case AttackMotion.Roar:   // chồm lên, xòe rộng cánh, ngửa đầu rồi gầm xuống
                    p.Rear += 0.45f * ant + 0.15f * hit;
                    p.Wing = Math.Max(p.Wing, on);
                    p.Flap += 30f * ant + 18f * hit;
                    p.HeadPitch += -28f * ant + 4f * hit;
                    p.NeckRaise += 0.5f * ant;
                    p.NeckReach += 0.5f * hit;
                    p.Jaw += 10f * ant + 42f * hit;
                    p.TailLift += 12f * on;
                    p.TailWag += 0.6f * hit;
                    break;
                case AttackMotion.WingBuffet:   // giương cánh cao rồi đập mạnh ra trước
                    p.Wing = Math.Max(p.Wing, on);
                    p.Flap += 50f * ant - 30f * hit;
                    p.WingSweep += hit;
                    p.Rear += 0.3f * ant;
                    p.Crouch += 0.2f * hit;
                    p.HeadPitch += 8f * hit;
                    break;
                case AttackMotion.WingStorm:   // bay vút lên vỗ dữ dội
                {
                    float beat = MathF.Sin(c.T * 13f);
                    p.Wing = Math.Max(p.Wing, 1f);
                    p.Flap += (55f * beat + 8f) * on;
                    p.Tuck = Math.Max(p.Tuck, on);
                    p.NeckRaise += 0.3f * on;
                    p.Jaw += 20f * hit;
                    break;
                }
                case AttackMotion.TailWhip:   // xoay người quất đuôi (nhiều nhát: xoay thêm vòng)
                case AttackMotion.Spin:
                {
                    float spinEnd = 1f + c.Hold / Math.Max(0.05f, c.Windup);
                    int turns = Math.Max(1, (int)MathF.Round(c.Hold / 0.4f) + 1);
                    p.Spin += -30f * ant + 360f * turns * Smooth(0.7f, spinEnd, tau);
                    p.TailSwing += 70f * on;
                    p.TailLift += 10f * hit;
                    p.Wing = Math.Max(p.Wing, 0.6f * on);
                    p.Crouch += 0.25f * on;
                    break;
                }
                case AttackMotion.BodySlam:   // đứng dậy 2 chân sau, giơ vuốt, rồi đổ ập xuống
                {
                    float stand = Smooth(0.05f, 0.65f, tau) * (1f - Smooth(0.8f, 0.98f, tau));
                    float slam = c.Arc(0.9f, 1.5f);
                    p.Rear += 0.85f * stand;
                    p.Wing = Math.Max(p.Wing, 0.8f * stand + 0.5f * slam);
                    p.Flap += 30f * stand;
                    p.HeadPitch += -18f * stand + 12f * slam;
                    p.Jaw += 24f * stand + 20f * slam;
                    p.Crouch += 0.5f * slam;
                    p.PawFL += new Vector3(0f, 0f, 0.3f) * L * slam;
                    p.PawFR += new Vector3(0f, 0f, 0.3f) * L * slam;
                    p.Squash -= 0.06f * slam;
                    break;
                }
                case AttackMotion.ClawSwipe:
                case AttackMotion.DoubleClaw:   // chồm nhẹ, giơ vuốt cào chéo
                {
                    Vector3 up = new Vector3(0.05f, 0.8f, 0.3f) * L, down = new Vector3(-0.4f, 0.12f, 0.85f) * L;
                    p.PawFR += up * ant + down * hit;
                    p.LiftFR = Math.Max(p.LiftFR, on);
                    p.Rear += 0.28f * ant;
                    p.Wing = Math.Max(p.Wing, 0.5f * on);
                    p.BodyRoll += 6f * ant - 8f * hit;
                    p.Jaw += 20f * hit;
                    p.HeadYaw -= 10f * hit;
                    break;
                }
                case AttackMotion.TalonDive:   // vút lên rồi chúi xuống, chìa vuốt
                {
                    float dive = Smooth(0.45f, 0.85f, tau) * (1f - c.Rec);
                    p.Wing = Math.Max(p.Wing, Math.Max(0.4f, 1f - dive));
                    p.Flap += 35f * (1f - dive) * ant + 30f * hit;
                    p.Reach = Math.Max(p.Reach, Smooth(0.55f, 0.95f, tau) * (1f - c.Rec));
                    p.BodyPitch += 20f * dive;
                    p.Jaw += 26f * hit;
                    break;
                }
                default:   // cắn: rụt cổ rồi vươn táp
                    p.NeckReach += -0.5f * ant + 0.9f * hit;
                    p.NeckRaise += 0.25f * ant;
                    p.HeadPitch += -14f * ant + 14f * hit;
                    p.Jaw += 34f * ant + 8f * hit;
                    p.Crouch += 0.15f * ant;
                    break;
            }
        }

        protected override void GuardPose(float g, ref MotionPose p)   // 2 cánh ôm kín trước người
        {
            p.Wing = Math.Max(p.Wing, 0.65f * g);
            p.WingFwd += 75f * g;
            p.Flap -= 10f * g;
            p.Crouch += 0.4f * g;
            p.NeckReach -= 0.45f * g;
            p.HeadPitch += 14f * g;
            p.TailCurl += 0.4f * g;
        }

        // ================================================================ tập tính, ăn, ngủ, trò

        protected override void IdlePose(IdleAct act, float t, ref MotionPose p)
        {
            float hold = Hold(t, 0.18f, 0.82f), bell = Bell(t);
            switch (act)
            {
                case IdleAct.SmokePuff:   // ngóc đầu, hé miệng phả khói
                    p.NeckRaise += 0.4f * hold;
                    p.HeadPitch -= 20f * hold;
                    p.Jaw += (8f + 6f * MathF.Sin(t * 18f)) * hold;
                    p.Arch -= 0.2f * Bell(Clamp01(t / 0.4f));
                    break;
                case IdleAct.SpreadWings:   // dang rộng 2 cánh vươn mình
                    p.Wing = Math.Max(p.Wing, hold);
                    p.Flap += 20f * hold + MathF.Sin(t * 9f) * 8f * hold;
                    p.Rear += 0.2f * hold;
                    p.HeadPitch -= 16f * hold;
                    p.Jaw += 16f * Bell(Clamp01((t - 0.3f) / 0.4f));
                    break;
                case IdleAct.Sunbathe:   // phơi nắng: nằm xuống, dang cánh đón nắng, ngẩng mặt lên trời
                    p.Lie += hold;
                    p.Wing = Math.Max(p.Wing, 0.85f * hold);
                    p.Flap -= 12f * hold;
                    p.HeadPitch -= 18f * hold;
                    p.NeckRaise += 0.2f * hold;
                    p.TailCurl += 0.4f * hold;
                    break;
                case IdleAct.TailSweep:   // quét đuôi rộng sát đất
                    p.TailSwing += MathF.Sin(t * Tau * 1.5f) * 50f * hold;
                    p.TailLift -= 10f * hold;
                    p.HeadYaw += MathF.Sin(t * Tau * 1.5f + Pi) * 20f * hold;
                    break;
                case IdleAct.Stretch:   // vươn vai: chân trước duỗi, ngực hạ, cánh giơ thẳng lên
                    p.PawFL += new Vector3(0f, 0f, 0.5f) * L * hold;
                    p.PawFR += new Vector3(0f, 0f, 0.5f) * L * hold;
                    p.BodyPitch += 14f * hold;
                    p.Wing = Math.Max(p.Wing, 0.6f * hold);
                    p.Flap += 35f * hold;
                    p.Jaw += 30f * Bell(Clamp01((t - 0.35f) / 0.35f));
                    p.HeadPitch -= 12f * hold;
                    break;
                default:
                    p.HeadYaw += MathF.Sin(t * Tau) * 30f;
                    break;
            }
        }

        protected override void EatPose(float t, ref MotionPose p)   // nuốt chửng
        {
            float bell = Bell(t);
            p.NeckReach += 0.5f * bell;
            p.NeckRaise -= 0.3f * bell;
            p.HeadPitch += 30f * bell;
            p.Jaw += (t < 0.5f ? Bell(t * 2f) : 0f) * 38f;
            p.Crouch += 0.2f * bell;
        }

        protected override void SleepPose(float k, ref MotionPose p)
        {
            p.Lie += k;
            p.NeckRaise -= 0.75f * k;
            p.HeadPitch += 20f * k;
            p.HeadYaw += 40f * k;
            p.WingFold += k;
            p.TailCurl += k;
        }

        protected override void CryPose(float s, ref MotionPose p)
        {
            p.HeadPitch -= 26f * s;
            p.Jaw += 32f * s;
            p.NeckRaise += 0.4f * s;
            p.Wing = Math.Max(p.Wing, 0.4f * s);
        }

        protected override void TrickPose(TrickKind kind, float t, ref MotionPose p)
        {
            float hold = Hold(t, 0.22f, 0.82f), bell = Bell(t);
            switch (kind)
            {
                case TrickKind.Sit:
                    p.Sit += hold;
                    p.NeckRaise += 0.3f * hold;
                    p.TailCurl += 0.5f * hold;
                    break;
                case TrickKind.Spin:
                    p.Spin += 360f * Smooth(Clamp01((t - 0.08f) / 0.84f));
                    p.Wing = Math.Max(p.Wing, 0.7f * bell);
                    p.TailSwing += 50f * bell;
                    break;
                case TrickKind.Jump:   // vỗ cánh bật cao
                {
                    float a = Clamp01((t - 0.22f) / 0.56f);
                    float air = t >= 0.22f && t < 0.78f ? 4f * a * (1f - a) : 0f;
                    p.Crouch += t < 0.22f ? Bell(t / 0.44f) * 0.7f : 0f;
                    p.Leap += 1.4f * LegH * air;
                    p.Wing = Math.Max(p.Wing, air);
                    p.Flap += MathF.Sin(t * 30f) * 40f * air;
                    p.Tuck = Math.Max(p.Tuck, air);
                    break;
                }
                case TrickKind.Roll:
                    p.Lie += hold;
                    p.RollSide += 360f * Smooth(Clamp01((t - 0.15f) / 0.7f));
                    p.WingFold += hold;
                    p.Tuck = Math.Max(p.Tuck, 0.7f * hold);
                    break;
                case TrickKind.Bow:
                    p.PawFL += new Vector3(0f, 0f, 0.45f) * L * hold;
                    p.PawFR += new Vector3(0f, 0f, 0.45f) * L * hold;
                    p.BodyPitch += 16f * hold;
                    p.HeadPitch += 26f * hold;
                    p.Wing = Math.Max(p.Wing, 0.5f * hold);
                    p.WingFwd -= 25f * hold;
                    break;
                default:   // nhảy múa: đứng 2 chân sau, cánh phe phẩy, lắc lư
                {
                    float env = Hold(t, 0.1f, 0.9f), beat = t * 5f;
                    p.Rear += 0.7f * env;
                    p.BodyRoll += 10f * MathF.Sin(beat * Pi) * env;
                    p.Spin += 20f * MathF.Sin(beat * Pi * 0.5f) * env;
                    p.Wing = Math.Max(p.Wing, 0.6f * env);
                    p.Flap += 25f * MathF.Sin(beat * Pi * 2f) * env;
                    p.Jaw += 16f * Math.Max(0f, MathF.Sin(beat * Pi)) * env;
                    p.TailWag += env;
                    break;
                }
            }
        }
    }
}
