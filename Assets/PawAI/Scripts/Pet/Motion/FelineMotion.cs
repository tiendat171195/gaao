using System;
using System.Numerics;
using static PawAI.Pet.MotionMath;

namespace PawAI.Pet
{
    /// <summary>
    /// Chuyển động họ mèo (Phase 20.4) trên bộ xương thân da liền: Mèo lanh lẹ (đuôi dựng cong dấu hỏi, đầu ngẩng, chạy nảy cong lưng),
    /// Hổ nặng nề (đầu thấp, vai lắc, đuôi buông đung đưa, bước dài chậm).
    /// Đòn: cào (3 kiểu: móc ngang, bổ dọc, móc ngược — cả thân vặn theo), cào liên hoàn 2 tay, vồ (hạ thấp + lắc mông rồi bật bổ nhào, 4 chân duỗi),
    /// rình (hổ: bò sát đất lâu hơn rồi bật lao), gầm (ngửa hít hơi rồi chồm há thật to, tai cụp), nhìn (cúi mắt chằm chằm, mắt lóe sáng),
    /// xoay đuôi (thu mình rồi xoay tròn), húc, cắn. Thủ: hạ thấp, cong lưng xù lông (mèo), tai cụp. Tập tính: ngồi liếm chân rửa mặt,
    /// vươn vai cúi chào, vẫy đuôi, lăn ra đất, ngồi, đi đi lại lại ngó quanh (hổ). Ngủ (24/12): 5 kiểu nằm, ngủ lâu thì trở mình, dậy thì vươn vai.
    /// </summary>
    public sealed class FelineMotion : QuadMotion
    {
        private readonly bool _tiger;

        public FelineMotion(SculptSpec spec, SpeciesDef def, int seed) : base(spec, def, seed)
        {
            _tiger = def.Id == Species.Tiger;
            if (_tiger)
            {
                WalkHz = 1.2f;
                RunHz = 2.3f;
                RunFrom = 1.1f;
                RunTo = 2.6f;
                Stab = 0.68f;
                HeadBase = 7f;
                TailRate = 1.4f;
                TailAmp = 9f;
                TailBaseLift = -6f;
                TailTipCurl = 26f;
                ArchDeg = 8f;
                RearPitch = 34f;
            }
            else
            {
                WalkHz = 1.3f;
                RunHz = 2.5f;
                RunFrom = 1.3f;
                RunTo = 3f;
                Stab = 0.8f;
                HeadBase = -3f;
                TailRate = 2.1f;
                TailAmp = 5f;
                TailBaseLift = 6f;
                TailTipCurl = 8f;
                ArchDeg = 16f;
            }
        }

        protected override float MoveRef => 1.3f;

        // ================================================================ đòn

        protected override void AttackPose(AttackMotion motion, AttackClock c, ref MotionPose p)
        {
            float ant = c.Ant, hit = c.Hit, on = Math.Max(ant, hit);
            float tau = c.T / Math.Max(0.05f, c.Windup);
            switch (motion)
            {
                case AttackMotion.ClawSwipe:   // mỗi nhát 1 kiểu, đổi tay
                    Claw(Claws % 2 == 0 ? -1f : 1f, Claws % 3, Smooth(0f, 0.55f, c.U), Slash(c, 0.64f, 0f), 1f - c.Rec, 1f, ref p);
                    break;
                case AttackMotion.DoubleClaw:   // liên hoàn: tay trái móc trong lúc lấy đà, tay phải bổ xuống đúng lúc chạm
                {
                    float u = c.U;
                    float first = Clamp01(u / 0.56f);
                    Claw(-1f, 0, Smooth(0f, 0.3f, first), first < 0.72f ? 0.62f * Smooth(0.34f, 0.72f, first) : 0.62f + 0.38f * Smooth(0.72f, 1f, first),
                         1f - Smooth(0.5f, 0.78f, u), 0.8f, ref p);
                    Claw(1f, 1, Smooth(0.36f, 0.7f, u), Slash(c, 0.74f, 0f), 1f - c.Rec, 1f, ref p);
                    break;
                }
                case AttackMotion.Pounce:
                    Pounce(c, tau, false, ref p);
                    break;
                case AttackMotion.Stalk:
                    Pounce(c, tau, true, ref p);
                    break;
                case AttackMotion.Roar:
                case AttackMotion.Breath:
                    p.HeadPitch += -24f * ant + 4f * hit;
                    p.NeckRaise += 0.4f * ant - 0.1f * hit;
                    p.NeckReach += -0.3f * ant + 0.6f * hit;
                    p.Jaw += 10f * ant + 40f * hit;
                    p.EarBack += 0.4f * ant + 1f * hit;
                    p.Rear += 0.16f * ant;
                    p.Crouch += 0.22f * hit;
                    p.BodyPitch += 5f * hit;
                    p.PawFL += new Vector3(-0.14f, 0f, 0.12f) * L * hit;   // 2 chân trước dạng ra trụ vững
                    p.PawFR += new Vector3(0.14f, 0f, 0.12f) * L * hit;
                    p.TailLift += 14f * hit;
                    p.TailWag += 0.7f * hit;
                    p.Squash -= 0.03f * hit;
                    p.Puff = Math.Max(p.Puff, 0.5f * hit);
                    break;
                case AttackMotion.Gaze:   // cúi thấp, mắt chằm chằm, lóe sáng
                    p.Crouch += 0.32f * on;
                    p.HeadPitch += 7f * ant + 2f * hit;
                    p.NeckReach += 0.4f * on;
                    p.EarBack -= 0.4f * on;
                    p.Glare = Math.Max(p.Glare, Smooth(0.25f, 0.85f, tau) * (1f - c.Rec));
                    p.TailLift -= 10f * on;
                    p.TailWag += 0.4f * on;
                    break;
                case AttackMotion.Spin:
                case AttackMotion.TailWhip:   // thu mình rồi xoay tròn quét đuôi (đòn nhiều nhát: xoay thêm vòng trong lúc giữ)
                {
                    float spinEnd = 1f + c.Hold / Math.Max(0.05f, c.Windup);
                    int turns = Math.Max(1, (int)MathF.Round(c.Hold / 0.32f) + 1);
                    p.Crouch += 0.4f * ant + 0.2f * hit;
                    p.Spin += -28f * ant + 360f * turns * Smooth(0.72f, spinEnd, tau);
                    p.TailSwing += 60f * on;
                    p.TailLift += 10f * hit;
                    p.Leap += 0.06f * LegH * hit;
                    p.Tuck = Math.Max(p.Tuck, 0.35f * hit);
                    p.EarBack += 0.6f * on;
                    break;
                }
                case AttackMotion.Tackle:
                case AttackMotion.BodySlam:
                    p.Crouch += 0.3f * ant;
                    p.HeadPitch += 22f * ant + 30f * hit;
                    p.NeckReach += 0.25f * hit;
                    p.BodyPitch += 6f * hit;
                    p.EarBack += on;
                    p.PawBL += new Vector3(0f, 0f, -0.18f) * BackLen * hit;   // chân sau đạp đẩy tới
                    p.PawBR += new Vector3(0f, 0f, -0.18f) * BackLen * hit;
                    break;
                default:   // cắn: ngửa đầu há miệng rồi vươn cổ táp
                    p.HeadPitch += -16f * ant + 12f * hit;
                    p.NeckReach += -0.25f * ant + 0.85f * hit;
                    p.Jaw += 34f * ant + 6f * hit;
                    p.Crouch += 0.15f * ant;
                    p.EarBack += 0.5f * on;
                    break;
            }
        }

        /// <summary>Vị trí trên đường cào: bung từ mốc `from` của lúc lấy đà, chạm (0,62) đúng lúc hết lấy đà, quét quá đà trong 0,12 giây sau.</summary>
        private static float Slash(AttackClock c, float from, float delay) =>
            c.Before ? 0.62f * Smooth(from, 1f, c.U) : 0.62f + 0.38f * Smooth(delay, delay + 0.12f, c.After);

        /// <summary>Vồ: hạ thấp người (mèo lắc mông), bật bổ nhào 4 chân duỗi, chạm đích, đáp nhún. Rình (hổ): bò sát đất lâu hơn, đầu vươn thấp.</summary>
        private void Pounce(AttackClock c, float tau, bool stalk, ref MotionPose p)
        {
            float jumpFrom = stalk ? 0.78f : 0.7f;
            float crouch = (stalk ? Smooth(0f, 0.3f, tau) : Smooth(0.05f, 0.5f, tau)) * (1f - Smooth(jumpFrom, jumpFrom + 0.1f, tau));
            float land = c.Arc(1.02f, 1.7f);
            float jump = c.Arc(jumpFrom, 1.3f);
            float reach = Smooth(jumpFrom - 0.02f, jumpFrom + 0.12f, tau) * (1f - Smooth(0.98f, 1.2f, tau));
            p.Crouch += crouch * (stalk ? 1f : 0.9f) + 0.45f * land;
            if (!stalk && !_tiger) p.Wiggle += MathF.Sin(c.T * 38f) * 11f * Smooth(0.12f, 0.35f, tau) * (1f - Smooth(0.6f, jumpFrom, tau));   // lắc mông
            if (stalk)   // bò sát đất: 2 chân trước nhích từng bước nhỏ
            {
                float creep = crouch * (1f - Smooth(0.6f, jumpFrom, tau));
                p.PawFL += new Vector3(0f, 0.12f * Math.Max(0f, MathF.Sin(c.T * 9f)), 0.06f * MathF.Sin(c.T * 9f)) * L * creep;
                p.PawFR += new Vector3(0f, 0.12f * Math.Max(0f, -MathF.Sin(c.T * 9f)), -0.06f * MathF.Sin(c.T * 9f)) * L * creep;
                p.NeckReach += 0.5f * crouch;
            }
            p.HeadPitch += -8f * crouch + 10f * reach;
            p.NeckReach += 0.25f * crouch + 0.3f * reach;
            p.EarBack += 0.5f * crouch + 0.8f * reach;
            p.TailLift += -22f * crouch - 6f * jump;
            p.TailWag += 0.8f * crouch;
            p.Leap += (stalk ? 0.55f : 0.48f) * LegH * jump * (_tiger ? 0.85f : 1f);
            p.Reach = Math.Max(p.Reach, reach);
            p.BodyPitch += -6f * Smooth(jumpFrom, 0.85f, tau) * (1f - reach) * (1f - Smooth(1.02f, 1.5f, tau)) + 12f * reach * Smooth(0.85f, 1f, tau);
            p.Jaw += 26f * c.Arc(0.85f, 1.25f);
            p.Squash += -0.05f * crouch + 0.04f * jump;
        }

        protected override void GuardPose(float g, ref MotionPose p)
        {
            p.Crouch += 0.45f * g;
            p.EarBack += 1f * g;
            p.Arch += (_tiger ? 0.15f : 0.55f) * g;
            p.HeadPitch += 8f * g;
            p.Jaw += 9f * g;   // phì / gầm gừ
            p.TailLift += (_tiger ? -10f : 22f) * g;
            p.Puff = Math.Max(p.Puff, 0.6f * g);
        }

        // ================================================================ tập tính, ăn, ngủ, trò

        protected override void IdlePose(IdleAct act, float t, ref MotionPose p)
        {
            float hold = Hold(t, 0.16f, 0.84f), bell = Bell(t);
            switch (act)
            {
                case IdleAct.Groom:   // ngồi, giơ chân trước lên liếm rồi xoa mặt
                {
                    p.Sit += hold;
                    float lick = Smooth(0.15f, 0.25f, t) * (1f - Smooth(0.55f, 0.65f, t));
                    float wash = Smooth(0.55f, 0.65f, t) * (1f - Smooth(0.82f, 0.9f, t));
                    float rub = MathF.Sin(t * 40f);
                    p.LiftFL = Math.Max(p.LiftFL, Math.Max(lick, wash));
                    p.PawFL += new Vector3(0.2f, 0.62f, 0.42f) * L * lick + new Vector3(0.1f, 1.05f + 0.08f * rub, 0.42f) * L * wash;
                    p.HeadPitch += 26f * lick + 12f * wash + MathF.Abs(MathF.Sin(t * 30f)) * 6f * lick;
                    p.HeadYaw += -14f * lick;
                    p.HeadRoll += 18f * wash + rub * 6f * wash;
                    p.Jaw += MathF.Abs(MathF.Sin(t * 30f)) * 8f * lick;
                    p.TailCurl += 0.7f * hold;
                    break;
                }
                case IdleAct.Stretch:   // vươn vai: 2 chân trước trượt ra trước, ngực sát đất, mông cao, ngáp
                {
                    float bow = Hold(t, 0.25f, 0.75f);
                    p.PawFL += new Vector3(0f, 0f, 0.6f) * L * bow;
                    p.PawFR += new Vector3(0f, 0f, 0.6f) * L * bow;
                    p.BodyPitch += 16f * bow;
                    p.Arch -= 0.6f * bow;
                    p.HeadPitch -= 14f * bow;
                    p.Jaw += 32f * Bell(Clamp01((t - 0.35f) / 0.35f));
                    p.EarBack += 0.3f * bow;
                    p.TailLift += 22f * bow;
                    break;
                }
                case IdleAct.TailFlick:
                case IdleAct.TailSweep:
                    p.TailWag += (act == IdleAct.TailSweep ? 1.2f : 0.8f) * bell;
                    p.TailLift += 10f * bell;
                    p.HeadYaw += MathF.Sin(t * Tau) * 15f;
                    break;
                case IdleAct.RollOver:   // nằm rồi lăn ngửa, 4 chân co lên trời
                {
                    float roll = Hold(t, 0.3f, 0.75f);
                    p.Lie += Hold(t, 0.15f, 0.88f);
                    p.Belly += roll;
                    p.HeadRoll -= 25f * roll;
                    p.TailCurl += 0.5f * roll;
                    p.Jaw += 10f * roll;
                    break;
                }
                case IdleAct.Sit:
                    p.Sit += hold;
                    p.HeadPitch -= 8f * hold;
                    p.TailCurl += 0.8f * hold;
                    p.HeadYaw += MathF.Sin(t * Tau) * 20f * hold;
                    break;
                case IdleAct.Pace:   // hổ: đứng ngó quanh, dồn trọng tâm 2 bên
                case IdleAct.ScanAround:
                    p.HeadYaw += MathF.Sin(t * Tau) * 50f;
                    p.BodyRoll += MathF.Sin(t * Tau * 2f) * 3f;
                    p.TailWag += 0.4f * bell;
                    break;
                case IdleAct.Sniff:
                    p.HeadPitch += 32f * bell + MathF.Sin(t * 50f) * 3f * bell;
                    p.NeckReach += 0.3f * bell;
                    break;
                case IdleAct.ClawTree:   // chồm lên thân cây, duỗi dài người, 2 chân trước cào so le: bám cao rồi kéo mạnh xuống, nhấc lên bám lại
                {
                    float rear = Hold(t, 0.15f, 0.85f);
                    float strokes = t * ActSeconds * 1.8f;   // ~1,8 nhát / giây mỗi chân
                    float yl = ClawStroke(Frac(strokes)), yr = ClawStroke(Frac(strokes + 0.5f));
                    p.Rear += 0.9f * rear;
                    p.Arch -= 0.35f * rear;   // vươn dài lưng như mèo mài móng thật
                    p.LiftFL = Math.Max(p.LiftFL, rear);
                    p.LiftFR = Math.Max(p.LiftFR, rear);
                    p.AimFL = new Vector3(-0.08f, 0.1f + 0.5f * yl, 0.84f - 0.12f * yl) * L;   // bám thẳng trước mặt, kéo dọc thân cây
                    p.AimFR = new Vector3(0.08f, 0.1f + 0.5f * yr, 0.84f - 0.12f * yr) * L;
                    p.PawTurnFL = new Vector3(-58f + 26f * (1f - yl), 0f, 0f);
                    p.PawTurnFR = new Vector3(-58f + 26f * (1f - yr), 0f, 0f);
                    p.AimFLk = Math.Max(p.AimFLk, rear);
                    p.AimFRk = Math.Max(p.AimFRk, rear);
                    p.PawBL += new Vector3(0f, 0f, -0.12f) * L * rear;   // 2 chân sau đạp lùi ra sau
                    p.PawBR += new Vector3(0f, 0f, -0.12f) * L * rear;
                    p.Wiggle += MathF.Sin(strokes * Tau) * 3f * rear;   // hông lắc theo nhịp kéo
                    p.HeadPitch -= 6f * rear;
                    p.HeadRoll += MathF.Sin(strokes * Pi) * 6f * rear;
                    p.EarBack += 0.35f * rear;
                    p.TailLift += 22f * rear;
                    p.TailWag += 0.4f * rear;
                    break;
                }
                case IdleAct.Howl:
                case IdleAct.Crow:
                    CryPose(bell, ref p);
                    break;
                default:
                    p.HeadYaw += MathF.Sin(t * Tau) * 30f;
                    break;
            }
        }

        /// <summary>1 nhát cào: 0..0,7 kéo từ cao xuống (1 → 0), 0,7..1 nhấc lên bám lại (0 → 1).</summary>
        private static float ClawStroke(float f) => f < 0.7f ? 1f - Smooth(f / 0.7f) : Smooth((f - 0.7f) / 0.3f);

        /// <summary>Nhồi đệm: 2 chân trước giẫm so le lên đệm, người hơi hạ, mắt lim dim, đuôi dựng nhẹ.</summary>
        protected override void KneadPose(float k, ref MotionPose p)
        {
            float a = MathF.Sin(Clock * 7f);
            float l = Math.Max(0f, a) * k, r = Math.Max(0f, -a) * k;
            p.Crouch += 0.18f * k;
            p.LiftFL = Math.Max(p.LiftFL, 0.85f * l);
            p.LiftFR = Math.Max(p.LiftFR, 0.85f * r);
            p.PawFL += new Vector3(0f, 0.26f * l, 0.08f * k) * L;
            p.PawFR += new Vector3(0f, 0.26f * r, 0.08f * k) * L;
            p.HeadPitch += 10f * k + MathF.Sin(Clock * 14f) * 1.5f * k;
            p.EarBack -= 0.1f * k;
            p.TailLift += 12f * k;
        }

        protected override void EatPose(float t, ref MotionPose p)
        {
            float bell = Bell(t);
            p.Crouch += 0.3f * bell;
            p.HeadPitch += 40f * bell;
            p.NeckReach += 0.35f * bell;
            if (_tiger)   // xé: cúi rồi giật đầu lên
            {
                float tug = MathF.Sin(t * Pi * 4f);
                p.HeadPitch += (tug * 18f) * bell;
                p.Jaw += MathF.Abs(tug) * 22f * bell;
            }
            else p.Jaw += MathF.Abs(MathF.Sin(t * Pi * 8f)) * 16f * bell;
            p.EarBack += 0.2f * bell;
        }

        // ---------------------------------------------------------------- ngủ: nhiều kiểu nằm

        /// <summary>Kiểu nằm ngủ: nhân sư (gác đầu lên chân), ổ bánh mì (giấu chân), cuộn tròn, nằm nghiêng duỗi chân, ngửa phơi bụng.</summary>
        public enum RestStyle { Sphinx = 0, Loaf = 1, Curl = 2, Side = 3, Belly = 4 }

        /// <summary>Kiểu nằm đang dùng (−1 = chưa nằm). RestWish ≥ 0: bảng DEV / công cụ ép 1 kiểu.</summary>
        public int Rest { get; private set; } = -1;
        public int RestWish = -1;

        private readonly float[] _rest = new float[5];
        private float _restSide = 1f, _restLeft, _slept;

        protected override void Locomotion(float dt, float m, ref MotionPose p)
        {
            base.Locomotion(dt, m, ref p);
            if (SleepBlend <= 0f)
            {
                if (Rest >= 0 && _slept > 5f && m < 0.05f && !Busy) PlayIdle(IdleAct.Stretch, 2.2f);   // ngủ dậy thì vươn vai
                Rest = -1;
                _slept = 0f;
                return;
            }
            if (Sleep) _slept += dt;
            if (Rest < 0)   // vừa nằm xuống: chọn kiểu
            {
                Rest = PickRest(-1);
                _restSide = Lean != 0f ? MathF.Sign(Lean) : Rnd.Next(2) == 0 ? -1f : 1f;
                _restLeft = Rand(24f, 45f);
                for (int i = 0; i < _rest.Length; i++) _rest[i] = i == Rest ? 1f : 0f;
            }
            else if (Sleep && ((_restLeft -= dt) <= 0f || (RestWish >= 0 && RestWish != Rest)))   // ngủ lâu: trở mình đổi kiểu
            {
                Rest = PickRest(Rest);
                _restLeft = Rand(24f, 45f);
            }
            for (int i = 0; i < _rest.Length; i++) _rest[i] = Toward(_rest[i], i == Rest ? 1f : 0f, dt * 0.7f);
        }

        /// <summary>Bé dễ thương hay phơi bụng, nằm vật; bé ngầu hay nằm nhân sư; trên ổ / ghế thì nằm gọn (không thò ra ngoài).</summary>
        private int PickRest(int not)
        {
            if (RestWish >= 0 && RestWish < _rest.Length) return RestWish;
            float[] w = { 0.8f + 1.8f * Cool, 1.4f, 1.5f + 0.4f * Cute, 0.7f + 0.9f * Cute, 0.1f + 0.9f * Cute };
            if (_tiger) w[1] = 0.3f;
            if (HardBack) w[4] = 0f;
            if (Perched) w = new[] { 0.3f, 1.5f, 1.8f, 0f, 0f };
            if (not >= 0) w[not] = 0f;
            float sum = 0f;
            foreach (float x in w) sum += x;
            float r = (float)Rnd.NextDouble() * sum;
            for (int i = 0; i < w.Length; i++)
                if ((r -= w[i]) <= 0f && w[i] > 0f) return i;
            return 1;
        }

        protected override void SleepPose(float k, ref MotionPose p)
        {
            // hạ mông ngồi xuống trước, rồi trườn ngực ra nằm; dậy thì ngược lại
            p.Sit += 0.6f * Bell(Clamp01(k / 0.75f));
            p.Lie += Smooth(0.12f, 0.9f, k);
            float s = Smooth(0.3f, 1f, k);
            float sphinx = Smooth(_rest[0]) * s, loaf = Smooth(_rest[1]) * s, curl = Smooth(_rest[2]) * s, side = Smooth(_rest[3]) * s, belly = Smooth(_rest[4]) * s;
            p.EarBack += 0.2f * k;
            p.NeckRaise -= 0.3f * k;
            p.Chin = Math.Max(p.Chin, Smooth(0.45f, 1f, k) * (1f - 0.35f * loaf - belly));

            p.HeadPitch += 7f * sphinx + 12f * loaf + 8f * curl;
            p.NeckReach += 0.35f * sphinx;
            p.TailCurl += 0.45f * sphinx + 0.95f * loaf + 1.05f * curl + 0.25f * side;
            p.Loaf = Math.Max(p.Loaf, loaf);

            p.Curl += _restSide * curl;   // đầu gối về phía đuôi, mặt vùi vào đùi
            p.HeadYaw += _restSide * 96f * curl;
            p.HeadRoll += -_restSide * 16f * curl;

            p.Side += _restSide * side;
            p.HeadRoll += _restSide * 26f * side;
            p.NeckReach += 0.2f * side;

            p.Belly += belly;
            p.HeadRoll -= 26f * belly;
        }

        protected override void CryPose(float s, ref MotionPose p)
        {
            p.HeadPitch -= s * (_tiger ? 18f : 26f);
            p.Jaw += s * (_tiger ? 34f : 24f);
            if (_tiger) p.EarBack += 0.6f * s;
            p.TailLift += 8f * s;
        }

        protected override void PettedPose(float k, ref MotionPose p)
        {
            base.PettedPose(k, ref p);
            p.Arch += 0.2f * k;           // mèo ưỡn lưng theo tay vuốt
            p.TailLift += 14f * k;
        }

        protected override void TrickPose(TrickKind kind, float t, ref MotionPose p)
        {
            float hold = Hold(t, 0.22f, 0.82f);
            switch (kind)
            {
                case TrickKind.Sit:
                    p.Sit += hold;
                    p.HeadPitch -= 12f * hold;
                    p.TailCurl += 0.5f * hold;
                    break;
                case TrickKind.Spin:
                    p.Spin += 360f * Smooth(Clamp01((t - 0.08f) / 0.84f));
                    p.Leap += 0.15f * LegH * Bell(t);
                    p.Tuck = Math.Max(p.Tuck, 0.3f * Bell(t));
                    p.TailSwing += 40f * Bell(t);
                    break;
                case TrickKind.Jump:
                {
                    float crouch = t < 0.25f ? Bell(t / 0.5f) : 0f;
                    float a = Clamp01((t - 0.25f) / 0.53f);
                    float air = t >= 0.25f && t < 0.78f ? 4f * a * (1f - a) : 0f;
                    p.Crouch += 0.8f * crouch + 0.4f * (t >= 0.78f ? Bell((t - 0.78f) / 0.22f) : 0f);
                    p.Leap += 1.6f * LegH * air;
                    p.Reach = Math.Max(p.Reach, 0.6f * air);
                    p.Jaw += 24f * air;
                    p.BodyPitch -= 12f * air;
                    break;
                }
                case TrickKind.Roll:
                    p.Lie += hold;
                    p.RollSide += 360f * Smooth(Clamp01((t - 0.15f) / 0.7f));
                    p.Tuck = Math.Max(p.Tuck, 0.7f * hold);
                    break;
                case TrickKind.Bow:
                    p.PawFL += new Vector3(0f, 0f, 0.55f) * L * hold;
                    p.PawFR += new Vector3(0f, 0f, 0.55f) * L * hold;
                    p.BodyPitch += 18f * hold;
                    p.HeadPitch += 22f * hold;
                    p.TailLift += 20f * hold;
                    break;
                default:   // nhảy múa: đứng 2 chân sau, lắc lư, 2 tay vẫy so le
                {
                    float env = Hold(t, 0.1f, 0.9f), beat = t * 6f;
                    p.Rear += 0.75f * env;
                    p.BodyRoll += 12f * MathF.Sin(beat * Pi) * env;
                    p.Spin += 22f * MathF.Sin(beat * Pi * 0.5f) * env;
                    p.PawFL += new Vector3(0f, 0.2f * Math.Max(0f, MathF.Sin(beat * Pi)), 0.1f) * L * env;
                    p.PawFR += new Vector3(0f, 0.2f * Math.Max(0f, -MathF.Sin(beat * Pi)), 0.1f) * L * env;
                    p.Jaw += 14f * Math.Max(0f, MathF.Sin(beat * Pi * 0.5f)) * env;
                    p.TailWag += env;
                    break;
                }
            }
        }
    }
}
