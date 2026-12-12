namespace PawAI.Pet
{
    /// <summary>
    /// Cử chỉ ngắn để bé tự "nói" nhu cầu / cảm xúc bằng dáng người (vườn không có thanh số). Số = thứ tự khai báo: thêm mới thì thêm ở cuối.
    /// View (Gen 1, thân theo loài, thú tạm) tự diễn theo bộ xương của mình; gameplay chỉ chọn cử chỉ.
    /// </summary>
    public enum PetEmote
    {
        None = 0,
        Rumble = 1,       // đói: bụng sôi ọc ọc — bụng rung, cúi nhìn bụng
        LickLips = 2,     // đói / vừa ăn xong: liếm mép
        Sigh = 3,         // buồn: hít vào rồi thở dài, đầu gục, tai cụp
        SadSit = 4,       // buồn: ngồi bệt quay lưng, đầu cúi, đuôi buông
        Scratch = 5,      // dơ: ngứa, ngồi gãi bằng chân sau
        ShakeOff = 6,     // dơ: lắc mình rũ bụi
        NodOff = 7,       // mệt: gà gật — đầu gục dần rồi giật mình ngẩng lên
        Flop = 8,         // mệt: nằm phịch xuống đất nghỉ 1 lúc
        ButtWiggle = 9,   // chơi: khom người lắc mông trước khi vồ
        Content = 10,     // ăn no / sướng: ngồi xuống, mắt híp, ưỡn bụng
        Dizzy = 11,       // đuổi đuôi xong: chóng mặt lảo đảo
        PawBat = 12,      // chơi bóng: giơ chân trước vờn / khều 1 cái (không gặm bóng)
        SwipeRight = 13,  // săn quái (Phase 25): vung chân trước PHẢI lên cao rồi cào chéo xuống — đòn đánh thường
        SwipeLeft = 14,   // như trên, chân trước TRÁI (đổi chân mỗi nhát)
    }

    /// <summary>Độ dài từng cử chỉ (giây) — dùng chung cho mọi bộ hình.</summary>
    public static class PetEmotes
    {
        /// <summary>Vờn bóng: chân chạm bóng ở phần này của cử chỉ (ToyPlayground hất bóng đúng lúc này).</summary>
        public const float PawBatContact = 0.5f;

        public static float Seconds(PetEmote e)
        {
            switch (e)
            {
                case PetEmote.Rumble: return 1.1f;
                case PetEmote.LickLips: return 1.0f;
                case PetEmote.Sigh: return 1.8f;
                case PetEmote.SadSit: return 4.0f;
                case PetEmote.Scratch: return 1.8f;
                case PetEmote.ShakeOff: return 1.0f;
                case PetEmote.NodOff: return 2.2f;
                case PetEmote.Flop: return 4.5f;
                case PetEmote.ButtWiggle: return 1.2f;
                case PetEmote.Content: return 2.2f;
                case PetEmote.Dizzy: return 1.6f;
                case PetEmote.PawBat: return 0.8f;
                case PetEmote.SwipeRight:
                case PetEmote.SwipeLeft: return SwipeMotion.Seconds;
                default: return 0f;
            }
        }

        /// <summary>Cử chỉ giữ bé đứng yên tại chỗ (ngồi / nằm / gãi): View dừng bước trong lúc diễn.</summary>
        public static bool HoldsStill(PetEmote e) =>
            e == PetEmote.SadSit || e == PetEmote.Scratch || e == PetEmote.Flop || e == PetEmote.Content || e == PetEmote.NodOff;
    }

    /// <summary>
    /// Nhịp 1 nhát cào (Phase 25), dùng chung cho mọi bộ hình: giơ chân lên cao (0 → 0.24), cào chéo xuống (0.22 → 0.4, móng chạm
    /// quái ở <see cref="Contact"/> ≈ 0,1 s = lúc trận săn tính trúng), rồi hạ chân về (0.5 → 1).
    /// </summary>
    public static class SwipeMotion
    {
        public const float Seconds = 0.34f;

        /// <summary>Phần đời (0..1) lúc móng quét qua quái.</summary>
        public const float Contact = 0.31f;

        public static bool Is(PetEmote e) => e == PetEmote.SwipeRight || e == PetEmote.SwipeLeft;

        /// <summary>Chân trái cho nhát này? (false = phải.)</summary>
        public static bool Left(PetEmote e) => e == PetEmote.SwipeLeft;

        /// <summary>raise = giơ chân (0..1), strike = cào xuống (0..1), settle = hạ về (0..1, nhân (1 − settle) vào mọi thứ).</summary>
        public static void At(float t, out float raise, out float strike, out float settle)
        {
            raise = Step(0f, 0.24f, t);
            strike = Step(0.22f, 0.4f, t);
            settle = Step(0.5f, 1f, t);
        }

        private static float Step(float a, float b, float x)
        {
            x = (x - a) / (b - a);
            x = x < 0f ? 0f : x > 1f ? 1f : x;
            return x * x * (3f - 2f * x);
        }
    }

    /// <summary>
    /// Dáng đi / đứng theo cảm xúc (gọi mỗi frame, đổi mượt): ủ rũ (đầu thấp, bước lê), tung tăng (nảy bước, đuôi dựng),
    /// lảo đảo (mệt), nghiêng người vào khúc cua.
    /// </summary>
    public struct BodyMood
    {
        /// <summary>0..1: đầu cúi, thân hạ thấp, bước ngắn (buồn / mệt).</summary>
        public float Slump;

        /// <summary>0..1: nảy bước, đuôi dựng cao, tai vểnh (vui, mọi nhu cầu đủ).</summary>
        public float Bounce;

        /// <summary>0..1: lảo đảo nghiêng qua lại (mệt rã rời).</summary>
        public float Sway;

        /// <summary>-1..1: nghiêng người vào khúc cua (+ = rẽ phải).</summary>
        public float Lean;
    }
}
