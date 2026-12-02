using System;
using System.Numerics;
using static PawFit.Pet.MotionMath;

namespace PawFit.Pet
{
    /// <summary>
    /// Chuyển động Chim (Phase 20.4) trên bộ xương thân da liền: trên đất thì nhảy cóc 2 chân cùng lúc (sẻ không đi bộ), đầu giật từng nhịp
    /// nhìn quanh, đuôi giật lên; chạy nhanh / muốn bay thì cất cánh, vỗ cánh nhanh (đập xuống mạnh, nâng lên nhẹ, đầu cánh trễ nhịp), co chân.
    /// Đòn: mổ liên tiếp, đập cánh tạo gió, phóng lông (2 cánh vung ngược ra sau rồi quét mạnh ra trước), bão cánh (bay vút lên vỗ dữ dội),
    /// lao móng (vút lên, xếp cánh lao xuống, chìa móng), hót vang (Tuyệt chiêu). Thủ: xù lông, 2 cánh khép trước ngực, rụt đầu.
    /// Tập tính: rỉa lông cánh, hót, mổ đất, xòe cánh. Ngủ: ngồi thụp xuống, xù tròn, rụt đầu.
    /// </summary>
    public sealed class BirdMotion : CreatureMotion
    {
        private readonly int _body, _chest, _neck, _head, _jaw, _wingL, _wingR, _tipL, _tipR, _tail;
        private readonly int[] _upper = new int[2], _mid = new int[2], _end = new int[2];
        private readonly Vector3[] _home = new Vector3[2];
        private readonly float _legLen, _legH, _bodyY, _neckLen;
        private static readonly Quaternion SpreadL = FromBasis(new Vector3(0f, -1f, 0f), new Vector3(0f, 0f, -1f), new Vector3(1f, 0f, 0f));
        private static readonly Quaternion SpreadR = FromBasis(new Vector3(0f, 1f, 0f), new Vector3(0f, 0f, -1f), new Vector3(-1f, 0f, 0f));

        // nhảy cóc + đầu giật + đuôi giật
        private float _hopPh, _hopK;
        private float _snapYaw, _snapRoll, _snapPitch, _snapYawGoal, _snapRollGoal, _snapPitchGoal, _snapTimer = 0.6f;
        private float _flickT = -1f, _flickTimer = 3f, _flapPh;

        public BirdMotion(SculptSpec spec, SpeciesDef def, int seed) : base(spec, def, seed)
        {
            _body = Rig[SpeciesBones.Body];
            _chest = Rig[SpeciesBones.Chest];
            _neck = Rig[SpeciesBones.Neck];
            _head = Rig[SpeciesBones.Head];
            _jaw = Rig[SpeciesBones.Jaw];
            _wingL = Rig[SpeciesBones.WingL];
            _wingR = Rig[SpeciesBones.WingR];
            _tipL = Rig[SpeciesBones.Tip(SpeciesBones.WingL)];
            _tipR = Rig[SpeciesBones.Tip(SpeciesBones.WingR)];
            _tail = Rig[SpeciesBones.TailN(0)];
            string[] legs = { SpeciesBones.LegL, SpeciesBones.LegR };
            for (int i = 0; i < 2; i++)
            {
                _upper[i] = Rig[legs[i]];
                _mid[i] = Rig[SpeciesBones.Lower(legs[i])];
                _end[i] = Rig[SpeciesBones.Foot(legs[i])];
                if (_end[i] >= 0) _home[i] = Rig.Rest[_end[i]];
            }
            _legLen = _upper[0] >= 0 ? Rig.Length(_upper[0], _mid[0]) + Rig.Length(_mid[0], _end[0]) : 0.08f;
            _bodyY = _body >= 0 ? Rig.Rest[_body].Y : 0.2f;
            _legH = _upper[0] >= 0 ? Rig.Rest[_upper[0]].Y - _home[0].Y : 0.06f;
            _neckLen = _neck >= 0 && _head >= 0 ? (Rig.Rest[_head] - Rig.Rest[_neck]).Length() : 0.05f;
        }

        /// <summary>Xoay đưa trục X, Y, Z về 3 hướng cho trước (cánh khép dọc thân → cánh xòe ngang, mặt lưng cánh hướng lên).</summary>
        private static Quaternion FromBasis(Vector3 x, Vector3 y, Vector3 z)
        {
            var m = new Matrix4x4(x.X, x.Y, x.Z, 0f, y.X, y.Y, y.Z, 0f, z.X, z.Y, z.Z, 0f, 0f, 0f, 0f, 1f);
            return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(m));
        }

        protected override float MoveRef => 1.2f;
        protected override float HoverHeight => 0.42f;
        protected override float BodyCenter => _bodyY;
        protected override bool HeadSnap => true;

        protected override bool WantsAir() =>
            AtkT >= 0f && (AtkMotion == AttackMotion.WingStorm || AtkMotion == AttackMotion.TalonDive) || ActT >= 0f && Act == IdleAct.SpreadWings && ActT > 0.2f && ActT < 0.75f;

        // ================================================================ di chuyển

        protected override void Locomotion(float dt, float m, ref MotionPose p)
        {
            float air = Air;
            float ground = m * (1f - air);
            // nhảy cóc: thụp → bật → bay ngắn (co chân) → đáp
            _hopK = Toward(_hopK, ground > 0.05f ? 1f : 0f, dt * 5f);
            if (_hopK > 0.01f) _hopPh += dt * (2.6f + 1.2f * m);
            else _hopPh = 0f;
            float s = Frac(_hopPh);
            float crouch = s < 0.22f ? Smooth(s / 0.22f) : s < 0.36f ? 1f - Smooth((s - 0.22f) / 0.14f) : s > 0.86f ? Smooth((s - 0.86f) / 0.14f) * 0.8f : 0f;
            float airHop = s >= 0.34f && s < 0.88f ? Bell((s - 0.34f) / 0.54f) : 0f;
            p.Crouch += 0.55f * crouch * _hopK;
            p.Leap += 0.55f * _legH * airHop * _hopK;
            p.Tuck = Math.Max(p.Tuck, 0.6f * airHop * _hopK);
            p.BodyPitch += 9f * airHop * _hopK;
            p.TailLift += 16f * crouch * _hopK;

            // bay: vỗ cánh (đập xuống nhanh 45% nhịp, nâng lên chậm 55%)
            if (air > 0.01f)
            {
                _flapPh += dt * (8.5f + 2f * m);
                float f = Frac(_flapPh);
                float shape = f < 0.45f ? MathF.Cos(Pi * f / 0.45f) : -MathF.Cos(Pi * (f - 0.45f) / 0.55f);
                p.Wing = Math.Max(p.Wing, air);
                p.Flap += air * (50f * shape + 8f);
                p.Tuck = Math.Max(p.Tuck, air);
                p.TailLift += 8f * air;
                p.BodyPitch += air * (-10f * (1f - m) + 12f * m);
                p.Leap += 0.03f * _bodyY * MathF.Sin(_flapPh * Tau) * air;
                p.NeckReach += 0.2f * air * m;
            }

            // đầu giật nhìn quanh, đuôi giật
            if ((_snapTimer -= dt) <= 0f)
            {
                _snapTimer = Rand(0.35f, 1.3f);
                _snapYawGoal = Rand(-55f, 55f) * (1f - 0.6f * m);
                _snapRollGoal = Rnd.NextDouble() < 0.3 ? Rand(-22f, 22f) : 0f;
                _snapPitchGoal = Rand(-12f, 10f);
            }
            float idle = 1f - SleepBlend;
            _snapYaw = Damp(_snapYaw, _snapYawGoal * idle, 24f, dt);
            _snapRoll = Damp(_snapRoll, _snapRollGoal * idle, 24f, dt);
            _snapPitch = Damp(_snapPitch, _snapPitchGoal * idle, 24f, dt);
            bool looking = LookAt.HasValue;
            p.HeadYaw += _snapYaw * (looking ? 0.35f : 1f);
            p.HeadRoll += _snapRoll;
            p.HeadPitch += _snapPitch * 0.6f;
            if (_flickT < 0f && (_flickTimer -= dt) <= 0f)
            {
                _flickT = 0f;
                _flickTimer = Rand(1.8f, 5f);
            }
            if (_flickT >= 0f)
            {
                _flickT += dt / 0.28f;
                p.TailLift += 26f * Bell(Clamp01(_flickT));
                if (_flickT >= 1f) _flickT = -1f;
            }
        }

        // ================================================================ dựng xương

        protected override void Solve(float dt, float m, ref MotionPose p)
        {
            float crouch = Clamp01(p.Crouch + 0.8f * Clamp01(p.Sit) + Clamp01(p.Lie));
            if (_body >= 0)
            {
                Rig.Offset[_body] = new Vector3(0f, p.Drop - crouch * 0.55f * _legH, 0f);
                Rig.Local[_body] = Euler(p.BodyPitch - p.Rear * 22f, p.BodyYaw + p.Wiggle, p.BodyRoll);
            }
            if (_chest >= 0) Rig.Local[_chest] = Euler(-p.Rear * 10f + p.Arch * 6f, 0f, 0f);
            Rig.Fk();

            // chân: bám đất / co lên khi bay / chìa móng ra trước khi lao
            for (int i = 0; i < 2; i++)
            {
                if (_upper[i] < 0 || _mid[i] < 0 || _end[i] < 0) continue;
                Vector3 paw = i == 0 ? p.PawBL : p.PawBR;
                float lifted = Clamp01(Math.Max(i == 0 ? p.LiftBL : p.LiftBR, Math.Max(p.Tuck, p.Reach)));
                Vector3 ground = _home[i] + paw;
                ground.Y = Math.Max(ground.Y, _home[i].Y * 0.8f);
                int par = Rig.Parent[_upper[i]];
                Quaternion pw = par >= 0 ? Rig.WorldRot[par] : Quaternion.Identity;
                Vector3 local = _home[i] - Rig.Rest[_upper[i]] + paw + new Vector3(0f, 0.55f, -0.15f) * _legLen * p.Tuck + new Vector3(0f, 0.2f, 0.9f) * _legLen * p.Reach;
                Rig.FkBone(_upper[i]);
                Vector3 target = Vector3.Lerp(ground, Rig.WorldPos[_upper[i]] + Rotate(pw, local), lifted);
                Quaternion endRot = Slerp(Quaternion.Identity, pw * Euler(30f * p.Tuck - 40f * p.Reach, 0f, 0f), lifted);
                Rig.Ik2(_upper[i], _mid[i], _end[i], target, Rotate(pw, -Vector3.UnitZ), endRot);
            }

            // cánh
            float spread = Clamp01(p.Wing), tipLag = MathF.Sin(_flapPh * Tau - 1.1f) * 22f * Air;
            for (int k = 0; k < 2; k++)
            {
                int w = k == 0 ? _wingL : _wingR, tip = k == 0 ? _tipL : _tipR;
                if (w < 0) continue;
                float s = k == 0 ? -1f : 1f;
                Quaternion open = Slerp(Quaternion.Identity, k == 0 ? SpreadL : SpreadR, spread);
                Quaternion flap = Axis(Vector3.UnitZ, s * p.Flap * Math.Max(spread, 0.15f));
                Quaternion fwd = Axis(Vector3.UnitY, -s * (p.WingFwd + p.WingSweep * 60f));
                Rig.Local[w] = fwd * flap * open;
                if (tip >= 0) Rig.Local[tip] = Axis(Vector3.UnitZ, s * tipLag * spread);
            }

            // đuôi (chỉ 1 xương: nhấc lên / xuống + lắc ngang)
            if (_tail >= 0)
            {
                float wag = MathF.Sin(Clock * (6f + 6f * Petted)) * (p.TailWag * 12f + 4f * Petted);
                Rig.Local[_tail] = Euler(p.TailLift - Droop * 15f - SleepBlend * 10f, wag + p.TailSwing * 0.4f, 0f);   // xoay + quanh X = đuôi (chĩa ra sau) vểnh lên
            }

            // cổ + đầu: chim giữ đầu rất vững (thân nhún mà đầu như đứng yên)
            if (_head >= 0)
            {
                int top = _neck >= 0 ? Rig.Parent[_neck] : Rig.Parent[_head];
                Quaternion cw = top >= 0 ? Rig.WorldRot[top] : Quaternion.Identity;
                Quaternion want = Slerp(cw, Quaternion.Identity, 0.9f) * Euler(p.HeadPitch, p.HeadYaw, p.HeadRoll);
                Quaternion rel = Inv(cw) * want;
                float reach = Clamp(p.NeckReach, -1f, 1f), raise = Clamp(p.NeckRaise, -1f, 1f);
                if (_neck >= 0)
                {
                    Quaternion n1 = Euler(reach * 22f - raise * 10f, 0f, 0f) * Slerp(Quaternion.Identity, rel, 0.35f);
                    Rig.Local[_neck] = n1;
                    Rig.Offset[_neck] = new Vector3(0f, raise * 0.3f, reach * 0.35f) * _neckLen;
                    Rig.Local[_head] = Inv(n1) * rel;
                }
                else Rig.Local[_head] = rel;
            }
            if (_jaw >= 0) Rig.Local[_jaw] = Euler(Clamp(p.Jaw * 0.7f, 0f, 30f), 0f, 0f);
            float puff = Clamp01(p.Puff + 0.4f * SleepBlend);
            RootScale *= new Vector3(1f + 0.08f * puff, 1f + 0.05f * puff, 1f + 0.08f * puff);
        }

        // ================================================================ đòn

        protected override void AttackPose(AttackMotion motion, AttackClock c, ref MotionPose p)
        {
            float ant = c.Ant, hit = c.Hit, on = Math.Max(ant, hit);
            float tau = c.T / Math.Max(0.05f, c.Windup);
            switch (motion)
            {
                case AttackMotion.WingBuffet:   // xòe cánh giơ cao rồi đập mạnh ra trước
                    p.Wing = Math.Max(p.Wing, on);
                    p.Flap += 60f * ant - 45f * hit;
                    p.WingFwd += 50f * hit;
                    p.Rear += 0.3f * ant;
                    p.BodyPitch += 8f * hit;
                    p.Puff = Math.Max(p.Puff, 0.4f * on);
                    p.Leap += 0.3f * _legH * hit;
                    break;
                case AttackMotion.FeatherVolley:   // 2 cánh vung ngược ra sau rồi quét mạnh ra trước phóng lông
                    p.Wing = Math.Max(p.Wing, on);
                    p.Flap += 35f * ant - 10f * hit;
                    p.WingFwd += -35f * ant + 70f * hit;
                    p.BodyPitch += -10f * ant + 12f * hit;
                    p.HeadPitch += 6f * hit;
                    p.TailLift += 18f * ant;
                    break;
                case AttackMotion.WingStorm:   // bay vút lên, vỗ dữ dội
                {
                    float beat = MathF.Sin(c.T * 26f);
                    p.Wing = Math.Max(p.Wing, 1f);
                    p.Flap += (55f * beat + 10f) * on;
                    p.Rear += 0.35f * on;
                    p.Tuck = Math.Max(p.Tuck, on);
                    p.Puff = Math.Max(p.Puff, 0.3f * on);
                    p.HeadPitch -= 10f * ant;
                    p.Jaw += 18f * hit;
                    break;
                }
                case AttackMotion.TalonDive:   // vút lên, xếp cánh lao xuống, chìa móng, bung cánh lúc chạm
                {
                    float dive = Smooth(0.45f, 0.85f, tau) * (1f - c.Rec);
                    p.Wing = Math.Max(p.Wing, Math.Max(1f - dive, hit));
                    p.Flap += 45f * (1f - dive) * ant + 40f * hit;
                    p.WingFold = Math.Max(p.WingFold, dive * (1f - hit));
                    p.Reach = Math.Max(p.Reach, Smooth(0.6f, 0.95f, tau) * (1f - c.Rec));
                    p.BodyPitch += 25f * dive;
                    p.HeadPitch += 15f * dive;
                    p.Jaw += 20f * hit;
                    break;
                }
                case AttackMotion.Roar:
                case AttackMotion.Breath:
                case AttackMotion.Gaze:   // hót vang: ngẩng cao, mỏ há, cánh nửa xòe, xù lông
                    p.HeadPitch += -28f * ant - 10f * hit;
                    p.Jaw += 18f * ant + 34f * hit;
                    p.Wing = Math.Max(p.Wing, 0.55f * on);
                    p.Flap += 25f * hit * MathF.Sin(c.T * 20f);
                    p.Puff = Math.Max(p.Puff, 0.7f * on);
                    p.NeckRaise += 0.5f * on;
                    p.Glare = Math.Max(p.Glare, motion == AttackMotion.Gaze ? hit : 0f);
                    break;
                default:   // mổ: rụt cổ rồi mổ phập (đòn nhiều nhát: mổ liên tiếp)
                {
                    float rapid = c.Before ? 0f : Math.Max(0f, MathF.Sin(c.After * 34f));
                    p.NeckReach += -0.5f * ant + 0.95f * Math.Max(hit * (c.Before ? 1f : 0.4f), rapid);
                    p.HeadPitch += -22f * ant + 40f * Math.Max(hit, rapid);
                    p.BodyPitch += 6f * ant + 14f * hit;
                    p.Jaw += 20f * ant;
                    p.TailLift += 14f * hit;
                    p.Wing = Math.Max(p.Wing, 0.25f * hit);
                    break;
                }
            }
        }

        protected override void GuardPose(float g, ref MotionPose p)
        {
            p.Wing = Math.Max(p.Wing, 0.55f * g);
            p.WingFwd += 72f * g;
            p.Puff = Math.Max(p.Puff, 0.9f * g);
            p.NeckReach -= 0.7f * g;
            p.HeadPitch += 10f * g;
            p.Crouch += 0.4f * g;
        }

        // ================================================================ tập tính, ăn, ngủ, trò

        protected override void IdlePose(IdleAct act, float t, ref MotionPose p)
        {
            float bell = Bell(t), hold = Hold(t, 0.15f, 0.85f);
            switch (act)
            {
                case IdleAct.Preen:   // rỉa lông cánh: quay đầu ra sau, nhấc nhẹ cánh, mỏ rỉa
                {
                    float side = t < 0.5f ? -1f : 1f;
                    float k = Bell(Clamp01(t < 0.5f ? t / 0.5f : (t - 0.5f) / 0.5f));
                    p.HeadYaw += side * 95f * k;
                    p.HeadPitch += 30f * k + MathF.Sin(t * 60f) * 5f * k;
                    p.Jaw += MathF.Abs(MathF.Sin(t * 45f)) * 10f * k;
                    p.Wing = Math.Max(p.Wing, 0.18f * k);
                    p.Puff = Math.Max(p.Puff, 0.35f * k);
                    break;
                }
                case IdleAct.Sing:   // hót: ngẩng đầu, mỏ khép mở nhanh, nghiêng đầu, đuôi giật
                    p.HeadPitch -= 20f * hold;
                    p.HeadRoll += MathF.Sin(t * Tau * 2f) * 14f * hold;
                    p.Jaw += MathF.Abs(MathF.Sin(t * 36f)) * 22f * hold;
                    p.Puff = Math.Max(p.Puff, 0.4f * hold);
                    p.TailLift += MathF.Abs(MathF.Sin(t * 14f)) * 12f * hold;
                    break;
                case IdleAct.PeckGround:   // mổ đất lia lịa
                {
                    float peck = MathF.Abs(MathF.Sin(t * Pi * 7f));
                    p.BodyPitch += 22f * hold;
                    p.HeadPitch += (30f + 25f * peck) * hold;
                    p.NeckReach += 0.4f * peck * hold;
                    p.TailLift += 14f * hold;
                    break;
                }
                case IdleAct.SpreadWings:   // bay lên tại chỗ, dang hết cánh khoe
                    p.Wing = Math.Max(p.Wing, hold);
                    p.Flap += MathF.Sin(t * 24f) * 30f * hold;
                    p.HeadPitch -= 10f * hold;
                    break;
                default:
                    p.HeadYaw += MathF.Sin(t * Tau) * 40f;
                    break;
            }
        }

        protected override void EatPose(float t, ref MotionPose p)   // mổ lia lịa
        {
            float bell = Bell(t), peck = MathF.Abs(MathF.Sin(t * Pi * 7f));
            p.BodyPitch += 20f * bell;
            p.HeadPitch += (30f + 30f * peck) * bell;
            p.NeckReach += 0.45f * peck * bell;
            p.TailLift += 14f * bell;
        }

        protected override void SleepPose(float k, ref MotionPose p)
        {
            p.Crouch += 0.9f * k;
            p.NeckReach -= 0.9f * k;
            p.HeadPitch += 22f * k;
            p.HeadYaw += 25f * k;
            p.Puff = Math.Max(p.Puff, k);
            p.TailLift -= 6f * k;
        }

        protected override void CryPose(float s, ref MotionPose p)   // líu lo
        {
            p.HeadPitch -= 22f * s;
            p.Jaw += MathF.Abs(MathF.Sin(Clock * 40f)) * 24f * s;
            p.Puff = Math.Max(p.Puff, 0.3f * s);
        }

        protected override void PettedPose(float k, ref MotionPose p)
        {
            base.PettedPose(k, ref p);
            p.Puff = Math.Max(p.Puff, 0.5f * k);
            p.Crouch += 0.2f * k;
        }

        protected override void TrickPose(TrickKind kind, float t, ref MotionPose p)
        {
            float hold = Hold(t, 0.2f, 0.8f), bell = Bell(t);
            switch (kind)
            {
                case TrickKind.Sit:
                    p.Crouch += 0.8f * hold;
                    p.Puff = Math.Max(p.Puff, 0.7f * hold);
                    p.HeadPitch -= 10f * hold;
                    break;
                case TrickKind.Spin:
                    p.Spin += 360f * Smooth(Clamp01((t - 0.08f) / 0.84f));
                    p.Leap += 0.8f * _legH * bell;
                    p.Wing = Math.Max(p.Wing, bell);
                    p.Flap += MathF.Sin(t * 50f) * 30f * bell;
                    break;
                case TrickKind.Jump:
                {
                    float a = Clamp01((t - 0.2f) / 0.6f);
                    float air = t >= 0.2f && t < 0.8f ? 4f * a * (1f - a) : 0f;
                    p.Crouch += t < 0.2f ? Bell(t / 0.4f) : 0f;
                    p.Leap += 3f * _legH * air;
                    p.Wing = Math.Max(p.Wing, air);
                    p.Flap += MathF.Sin(t * 60f) * 45f * air;
                    p.Tuck = Math.Max(p.Tuck, air);
                    break;
                }
                case TrickKind.Roll:   // lộn 1 vòng trên không
                    p.Leap += 1.5f * _legH * bell;
                    p.RollSide += 360f * Smooth(Clamp01((t - 0.12f) / 0.76f));
                    p.Wing = Math.Max(p.Wing, 0.6f * bell);
                    p.Tuck = Math.Max(p.Tuck, bell);
                    break;
                case TrickKind.Bow:
                    p.BodyPitch += 30f * hold;
                    p.HeadPitch += 25f * hold;
                    p.Wing = Math.Max(p.Wing, 0.5f * hold);
                    p.WingFwd -= 20f * hold;
                    break;
                default:   // nhảy múa: nhún nhảy 2 bên, cánh phấp phới, đầu lắc
                {
                    float env = Hold(t, 0.08f, 0.92f), beat = t * 8f;
                    p.Leap += 0.5f * _legH * MathF.Abs(MathF.Sin(beat * Pi)) * env;
                    p.BodyRoll += 14f * MathF.Sin(beat * Pi * 0.5f) * env;
                    p.HeadRoll += 20f * MathF.Sin(beat * Pi * 0.5f + 1f) * env;
                    p.Wing = Math.Max(p.Wing, 0.45f * env);
                    p.Flap += 30f * MathF.Sin(beat * Pi * 2f) * env;
                    p.Jaw += 14f * Math.Max(0f, MathF.Sin(beat * Pi)) * env;
                    break;
                }
            }
        }
    }
}
