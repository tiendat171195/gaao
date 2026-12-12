using UnityEngine;

namespace PawAI.Pet.View
{
    /// <summary>
    /// Phase 24: dáng của 1 cử chỉ nói nhu cầu cho model xương (Gen 1) / thú tạm: thân dùng chung kiểu <see cref="TrickPose"/>
    /// (ngồi, nằm, nghiêng), cộng thêm đầu / tai / đuôi / mắt / miệng / chân sau gãi.
    /// </summary>
    public struct EmoteShape
    {
        public TrickPose Body;
        /// <summary>Đầu: cúi (+) / quay phải (+) / nghiêng (độ).</summary>
        public float HeadPitch, HeadYaw, HeadRoll;
        /// <summary>Tai cụp thêm 0..1.</summary>
        public float Ears;
        /// <summary>Đuôi: hạ (+, độ) / độ vẫy nhân thêm (1 = như cũ).</summary>
        public float TailDrop, TailWag;
        /// <summary>Nhắm mắt 0..1 / há miệng 0..1.</summary>
        public float Closed, Mouth;
        /// <summary>Chân sau phải vung gãi (độ) / 2 chân sau nhịp lắc mông (độ).</summary>
        public float ScratchLeg, ButtStep;
        /// <summary>Chân trước phải giơ ra trước (âm = ra trước, độ) — vờn bóng.</summary>
        public float PawLeg;
        /// <summary>Phase 25 cào: chân trước TRÁI giơ (âm = ra trước, độ).</summary>
        public float PawLegL;
        /// <summary>Phase 25 cào: chân đang cào quét vào trong thân (+, độ quanh trục đứng) / bẻ ra ngoài (+, độ quanh trục dọc thân).</summary>
        public float PawIn, PawOut;
        /// <summary>PawIn / PawOut dành cho chân trái (false = phải).</summary>
        public bool PawLeft;
        /// <summary>Lắc cả thân quanh trục đứng (độ) — rũ bụi, lắc mông.</summary>
        public float Wiggle;
    }

    public static class EmoteMotion
    {
        /// <summary>Dáng cử chỉ ở t = 0..1 (t ngoài khoảng = không có gì).</summary>
        public static EmoteShape At(PetEmote e, float t)
        {
            var s = new EmoteShape { TailWag = 1f };
            if (t <= 0f || t >= 1f) return s;
            float bell = Mathf.Sin(t * Mathf.PI), hold = Hold(t, 0.15f, 0.85f);
            switch (e)
            {
                case PetEmote.Rumble:   // bụng sôi: cúi ngoái nhìn bụng, thân rung rung
                    s.HeadPitch = 30f * bell;
                    s.HeadYaw = 25f * bell;
                    s.Body.Squash = Mathf.Sin(t * 70f) * 0.03f * bell;
                    s.Body.Roll = Mathf.Sin(t * 52f) * 3f * bell;
                    s.Ears = 0.35f * bell;
                    break;
                case PetEmote.LickLips:   // liếm mép 2 lần, nghiêng đầu
                    s.Mouth = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 4f)) * 0.5f * bell;
                    s.HeadRoll = 12f * bell;
                    s.HeadPitch = -6f * bell;
                    break;
                case PetEmote.Sigh:   // hít vào (phồng, ngẩng) rồi thở dài (xẹp, gục đầu, tai cụp)
                {
                    float inhale = Mathf.Sin(Mathf.Clamp01(t / 0.45f) * Mathf.PI);
                    float exhale = SmoothRange(0.4f, 0.65f, t) * (1f - SmoothRange(0.85f, 1f, t));
                    s.Body.Squash = 0.05f * inhale - 0.05f * exhale;
                    s.Body.Lift = -0.02f * exhale;
                    s.HeadPitch = -10f * inhale + 28f * exhale;
                    s.Ears = 0.9f * exhale;
                    s.TailDrop = 14f * exhale;
                    s.Mouth = 0.3f * exhale;
                    s.Closed = 0.5f * exhale;
                    break;
                }
                case PetEmote.SadSit:   // ngồi bệt, đầu cúi gằm, tai cụp, đuôi buông
                    s.Body = TrickMotion.At(TrickKind.Sit, t);
                    s.Body.HeadPitch = 0f;
                    s.HeadPitch = 30f * hold;
                    s.Ears = 0.9f * hold;
                    s.TailDrop = 18f * hold;
                    s.TailWag = 1f - 0.8f * hold;
                    s.Closed = 0.35f * hold;
                    break;
                case PetEmote.Scratch:   // ngồi, ngoái đầu, chân sau gãi lia lịa, nheo mắt
                    s.Body = TrickMotion.At(TrickKind.Sit, t);
                    s.Body.HeadPitch = 0f;
                    s.Body.Roll = 6f * hold;
                    s.HeadYaw = 35f * hold;
                    s.HeadPitch = 12f * hold;
                    s.HeadRoll = 18f * hold + Mathf.Sin(t * 60f) * 4f * hold;
                    s.ScratchLeg = (-55f + Mathf.Sin(t * 60f) * 22f) * hold;
                    s.Closed = 0.6f * hold;
                    break;
                case PetEmote.ShakeOff:   // lắc mình rũ bụi
                {
                    float k = 1f - t;
                    s.Wiggle = Mathf.Sin(t * 52f) * 16f * k;
                    s.HeadRoll = Mathf.Sin(t * 52f + 0.6f) * 22f * k;
                    s.Body.Roll = Mathf.Sin(t * 52f) * 8f * k;
                    s.Ears = 0.3f * bell;
                    s.Closed = 0.5f * bell;
                    break;
                }
                case PetEmote.NodOff:   // gà gật: đầu gục dần, mắt díp, giật mình ngẩng lên
                {
                    float drop = SmoothRange(0f, 0.7f, t) * (1f - SmoothRange(0.72f, 0.8f, t));
                    float jerk = Mathf.Sin(Mathf.Clamp01((t - 0.72f) / 0.22f) * Mathf.PI);
                    s.HeadPitch = 42f * drop - 14f * jerk;
                    s.Ears = 0.6f * drop;
                    s.Body.Lift = -0.03f * drop;
                    s.Body.FrontFold = s.Body.BackFold = 10f * drop;
                    s.Closed = drop;
                    break;
                }
                case PetEmote.Flop:   // nằm phịch xuống nghiêng 1 bên, mắt lim dim
                {
                    float lie = Hold(t, 0.1f, 0.88f);
                    s.Body.Lift = -0.1f * lie;
                    s.Body.Roll = 24f * lie;
                    s.Body.FrontFold = s.Body.BackFold = 50f * lie;
                    s.HeadPitch = 14f * lie;
                    s.Ears = 0.5f * lie;
                    s.TailDrop = 10f * lie;
                    s.TailWag = 1f - 0.7f * lie;
                    s.Closed = 0.7f * lie;
                    break;
                }
                case PetEmote.ButtWiggle:   // khom, ngực sát đất, lắc mông, mắt dán vào mục tiêu
                {
                    float c = Hold(t, 0.15f, 0.9f);
                    s.Body.PivotZ = 0.16f;
                    s.Body.Pitch = 10f * c;
                    s.Body.FrontFold = 40f * c;
                    s.Body.Lift = -0.03f * c;
                    s.Wiggle = Mathf.Sin(t * 36f) * 10f * c;
                    s.ButtStep = Mathf.Sin(t * 36f) * 12f * c;
                    s.HeadPitch = -14f * c;
                    s.TailWag = 1f + 1.5f * c;
                    s.Ears = -0.2f * c;
                    break;
                }
                case PetEmote.Content:   // no nê: ngồi, mắt híp, đuôi vẫy nhẹ
                    s.Body = TrickMotion.At(TrickKind.Sit, t);
                    s.Body.Squash += 0.03f * hold;
                    s.HeadRoll = 8f * hold;
                    s.Closed = 0.75f * hold;
                    s.TailWag = 1f - 0.4f * hold;
                    break;
                case PetEmote.PawBat:   // vờn bóng: hạ ngực, chân trước phải giơ lên khều xuống, mắt nhìn chân
                {
                    float contact = PetEmotes.PawBatContact;   // mềm như mèo vờn: giơ êm, vỗ cong xuống chạm bóng, thu về êm
                    float raise = SmoothRange(0f, 0.3f, t) * (1f - SmoothRange(contact + 0.1f, 1f, t));
                    float strike = SmoothRange(contact - 0.24f, contact, t) * (1f - SmoothRange(contact, contact + 0.36f, t));
                    s.Body.Pitch = 5f * bell;
                    s.Body.Lift = -0.02f * bell;
                    s.PawLeg = -60f * raise - 25f * strike;
                    s.HeadPitch = 14f * bell;
                    s.Ears = -0.25f * bell;
                    s.TailWag = 1f + 0.8f * bell;
                    break;
                }
                case PetEmote.Dizzy:   // chóng mặt: đầu + thân lảo đảo
                {
                    float k = 1f - t;
                    s.HeadRoll = Mathf.Sin(t * 14f) * 22f * k;
                    s.HeadYaw = Mathf.Sin(t * 9f) * 18f * k;
                    s.Body.Roll = Mathf.Sin(t * 14f + 1f) * 8f * k;
                    s.Closed = 0.4f * k;
                    break;
                }
                case PetEmote.SwipeRight:
                case PetEmote.SwipeLeft:
                    Swipe(ref s, t, SwipeMotion.Left(e));
                    break;
            }
            return s;
        }

        /// <summary>
        /// Phase 25 cào thật: nhổm ngực, chân trước giơ cao ra trước + bẻ ra ngoài (móng xòe), rồi chém chéo xuống quét vào trong,
        /// thân xoay theo, ngực lao tới, đầu đẩy về trước, tai cụp ra sau, há miệng gầm, mắt nheo.
        /// </summary>
        private static void Swipe(ref EmoteShape s, float t, bool left)
        {
            SwipeMotion.At(t, out float raise, out float strike, out float settle);
            float k = 1f - settle, side = left ? -1f : 1f;
            float pitch = (-105f * raise + 125f * strike) * k;   // −105° = vung lên cao ra trước, rồi +20° = cào quá xuống dưới
            if (left) s.PawLegL = pitch;
            else s.PawLeg = pitch;
            s.PawLeft = left;
            s.PawIn = (-12f * raise + 46f * strike) * k;
            s.PawOut = (28f * raise - 38f * strike) * k;
            s.Body.Pitch = (-8f * raise + 16f * strike) * k;
            s.Body.Lift = (0.035f * raise - 0.045f * strike) * k;
            s.Body.Yaw = side * (-7f * raise + 16f * strike) * k;
            s.Body.Roll = side * (7f * raise - 5f * strike) * k;
            s.HeadPitch = (-10f * raise + 16f * strike) * k;
            s.HeadYaw = side * -6f * strike * k;
            s.Ears = 0.55f * Mathf.Max(raise, strike) * k;
            s.Mouth = 0.45f * raise * k;
            s.Closed = 0.25f * strike * k;
            s.TailWag = 1f + 1.2f * raise * k;
            s.TailDrop = -10f * raise * k;
        }

        /// <summary>Cộng tư thế thân của cử chỉ vào tư thế trò đang diễn (2 cái hiếm khi chồng nhau).</summary>
        public static TrickPose Add(TrickPose a, TrickPose b)
        {
            a.Lift += b.Lift;
            a.Pitch += b.Pitch;
            a.Yaw += b.Yaw;
            a.Roll += b.Roll;
            if (Mathf.Abs(b.PivotZ) > Mathf.Abs(a.PivotZ)) a.PivotZ = b.PivotZ;
            a.FrontFold += b.FrontFold;
            a.BackFold += b.BackFold;
            a.HeadPitch += b.HeadPitch;
            a.Squash += b.Squash;
            a.Mouth = Mathf.Max(a.Mouth, b.Mouth);
            return a;
        }

        private static float Hold(float t, float inEnd, float outStart) =>
            t < inEnd ? Smooth(t / inEnd) : t > outStart ? Smooth((1f - t) / (1f - outStart)) : 1f;

        private static float SmoothRange(float a, float b, float x) => Smooth((x - a) / (b - a));

        private static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }
    }
}
