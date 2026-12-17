using System;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Lúc chạm nước bé thấy sao: lạnh (rụt chân, cằn nhằn), tò mò (khều gợn nước), khoan khoái (đứng uống / ngâm lim dim), vui (nhảy té nước).</summary>
    public enum BathFeel : byte { Cold = 0, Curious = 1, Content = 2, Happy = 3 }

    /// <summary>
    /// Lên bờ làm khô kiểu gì (17/12, Dat): tự liếm lông / rỉa lông; ngồi chờ bạn lấy khăn lau; lắc mình rồi chui vào 1 bụi cây sạch cọ người cho
    /// khô (thỉnh thoảng thôi); ra chỗ nắng nằm phơi.
    /// </summary>
    public enum BathDry : byte { Groom = 0, Towel = 1, Bush = 2, Sun = 3 }

    /// <summary>Những gì bộ não bé biết lúc sắp tắm.</summary>
    public struct BathMind
    {
        public Species Species;
        public MindsetKind Mindset;

        /// <summary>Nét riêng (Quirks): thích nước, hay liếm lông, thích ở gần bạn (0..1).</summary>
        public float WaterLove, Groomer, Social;

        /// <summary>Tính nết (0..1).</summary>
        public float Brave, Playful, Curious, Lazy, Clingy;

        /// <summary>Cảm giác đã học với cái hồ (-1 sợ .. 1 mê): lần nào tắm vui thì lần sau dạn nước hơn.</summary>
        public float PondFeeling;

        /// <summary>Năng lượng / độ sạch 0..100.</summary>
        public float Energy, Hygiene;

        /// <summary>Trời lạnh 0..1 (mưa, đêm, sáng sớm): nước lạnh, bé ngại xuống sâu.</summary>
        public float Chill;

        /// <summary>Nắng gắt 0..1: ngâm nước mát đã đời, lên bờ phơi nắng cho khô.</summary>
        public float SunHeat;

        public bool Raining;

        /// <summary>Bạn bảo bé đi tắm (bạn đang ở đây: bé lên bờ hay ngồi chờ bạn lau).</summary>
        public bool Commanded;

        /// <summary>Vườn có bụi cây chui được.</summary>
        public bool HasBush;

        /// <summary>Lần tắm trước (để lần này đổi kiểu, không lặp y hệt).</summary>
        public bool HasLast;
        public BathStyle LastStyle;
        public BathFeel LastFeel;
        public BathDry LastDry;
    }

    /// <summary>1 lần tắm bộ não chọn: tắm kiểu gì, chạm nước thấy sao, lên bờ làm khô kiểu gì.</summary>
    public readonly struct BathChoice
    {
        public readonly BathStyle Style;
        public readonly BathFeel Feel;
        public readonly BathDry Dry;

        public BathChoice(BathStyle style, BathFeel feel, BathDry dry)
        {
            Style = style;
            Feel = feel;
            Dry = dry;
        }

        /// <summary>Kiểu quen của loài (chưa có bộ não chọn): mèo nhúng chân cằn nhằn, chó lội vui..., lên bờ liếm lông.</summary>
        public static BathChoice Plain(Species s)
        {
            BathStyle st = BathRules.StyleOf(s);
            BathFeel f = st == BathStyle.Dip ? BathFeel.Cold : st == BathStyle.Soak ? BathFeel.Content : BathFeel.Happy;
            return new BathChoice(st, f, BathDry.Groom);
        }

        /// <summary>Tắm cả người (bơi / ngâm / bơi xa): ướt sũng từ đầu tới đuôi.</summary>
        public bool FullBody => Style == BathStyle.Swim || Style == BathStyle.SwimFar || Style == BathStyle.Soak;

        public override string ToString() => Style + "/" + Feel + "/" + Dry;
    }

    /// <summary>
    /// Bộ não chọn kiểu tắm (17/12, Dat: "tắm đang lặp đi lặp lại, việc bé chỉ nhúng chân xong bảo lạnh cũng lặp đi lặp lại, thỉnh thoảng cho bé
    /// bơi ra xa tắm full người luôn ... tuỳ vào brain bé muốn như nào lúc đó"), C# thuần:
    ///  * kiểu tắm: kiểu quen của loài là chính, nhưng bé mê nước / gan dạ / ham chơi / trời nắng gắt / đang bẩn lắm thì dám lội sâu hơn, thỉnh thoảng
    ///    bơi hẳn ra giữa hồ ngụp cả người (mèo cũng có lúc); trời lạnh / mệt / buồn ngủ thì chỉ nhúng chân; lần trước tắm kiểu nào thì lần này ngại lặp;
    ///  * chạm nước thấy sao: "lạnh quá" chỉ khi trời lạnh / bé sợ nước / đang cáu, và hiếm khi 2 lần liền; còn lại tò mò khều nước, đứng uống
    ///    khoan khoái, hay vui nhảy té nước;
    ///  * làm khô: tự liếm lông là chính; bạn bảo đi tắm thì bé quấn người hay ngồi chờ bạn lau khăn; thỉnh thoảng lắc mình rồi chui bụi cọ người;
    ///    nắng gắt thì ra nằm phơi. Kiểu làm khô vừa làm lần trước thì lần này ít làm lại.
    /// Kết quả = trọng số; tung số chọn (cùng 1 bé lúc này lúc khác, nhưng nghiêng rõ theo tính).
    /// </summary>
    public static class BathMood
    {
        /// <summary>Bơi ra xa giữa hồ: thêm bấy nhiêu giây vào giờ tắm của bộ não.</summary>
        public const float SwimFarExtraSeconds = 7f;

        /// <summary>Ngồi trên bờ chờ bạn lau khăn bấy nhiêu giây (bạn không tới thì tự liếm lông).</summary>
        public const float TowelWaitSeconds = 8f;

        /// <summary>Chui bụi cọ người cho khô (tập tính sau khi tắm) bao lâu.</summary>
        public const float BushDrySeconds = 18f;

        /// <summary>Ra nắng nằm phơi cho khô bao lâu.</summary>
        public const float SunDrySeconds = 13f;

        /// <summary>Giờ tắm của bộ não cho lần tắm này (giờ tắm thường `baseSeconds`; bơi xa / chờ lau khăn thì lâu hơn).</summary>
        public static float Seconds(BathChoice c, float baseSeconds)
        {
            float s = baseSeconds;
            if (c.Style == BathStyle.SwimFar) s += SwimFarExtraSeconds;
            if (c.Dry == BathDry.Towel) s += TowelWaitSeconds;
            return s;
        }

        /// <summary>Chọn 1 lần tắm: `r1` cho kiểu tắm, `r2` cho cảm giác, `r3` cho cách làm khô (mỗi số 0..1).</summary>
        public static BathChoice Choose(in BathMind m, double r1, double r2, double r3)
        {
            BathStyle style = BathStyle.Dip;
            {
                float total = 0f;
                for (int i = 0; i < StyleCount; i++) total += StyleWeight(m, (BathStyle)i);
                float pick = (float)r1 * total;
                bool found = false;
                for (int i = 0; i < StyleCount && !found; i++)
                {
                    float w = StyleWeight(m, (BathStyle)i);
                    if (w <= 0f) continue;
                    style = (BathStyle)i;
                    if (pick < w) found = true;
                    pick -= w;
                }
                if (total <= 0f) style = BathRules.StyleOf(m.Species);
            }
            BathFeel feel = BathFeel.Happy;
            {
                float total = 0f;
                for (int i = 0; i < 4; i++) total += FeelWeight(m, style, (BathFeel)i);
                float pick = (float)r2 * total;
                for (int i = 0; i < 4; i++)
                {
                    float w = FeelWeight(m, style, (BathFeel)i);
                    if (w <= 0f) continue;
                    feel = (BathFeel)i;
                    if (pick < w) break;
                    pick -= w;
                }
            }
            BathDry dry = BathDry.Groom;
            {
                float total = 0f;
                for (int i = 0; i < 4; i++) total += DryWeight(m, style, (BathDry)i);
                float pick = (float)r3 * total;
                for (int i = 0; i < 4; i++)
                {
                    float w = DryWeight(m, style, (BathDry)i);
                    if (w <= 0f) continue;
                    dry = (BathDry)i;
                    if (pick < w) break;
                    pick -= w;
                }
            }
            return new BathChoice(style, feel, dry);
        }

        private const int StyleCount = 6;

        /// <summary>Bé muốn tắm kiểu `s` cỡ nào lúc này (0 = không đời nào).</summary>
        public static float StyleWeight(in BathMind m, BathStyle s)
        {
            BathStyle home = BathRules.StyleOf(m.Species);
            float love = Clamp01(m.WaterLove + 0.25f * m.PondFeeling);
            float w;
            switch (home)
            {
                case BathStyle.Dip:   // mèo, cáo, thỏ: sợ nước là chính; bé dạn nước thì lội, thỉnh thoảng bơi hẳn ra xa
                    w = s == BathStyle.Dip ? 1f
                        : s == BathStyle.Wade ? 0.08f + 0.7f * Pos(love - 0.35f) + 0.25f * Pos(m.Brave - 0.5f) + 0.2f * Pos(m.Playful - 0.5f)
                        : s == BathStyle.SwimFar ? (m.Species == Species.Rabbit ? 0.5f : 1f) * (0.06f + 0.5f * Pos(love - 0.4f) + 0.15f * Pos(m.Brave - 0.5f))
                        : 0f;
                    break;
                case BathStyle.Splash:   // chim: tắm chỗ nông, có lúc chỉ nhúng chân uống nước
                    w = s == BathStyle.Splash ? 1f : s == BathStyle.Dip ? 0.25f + 0.3f * m.Lazy : 0f;
                    break;
                case BathStyle.Wade:   // chó, gấu: lội là chính, mê nước thì bơi, bơi xa
                    w = s == BathStyle.Wade ? 1f
                        : s == BathStyle.Swim ? 0.25f + 0.5f * love
                        : s == BathStyle.SwimFar ? 0.12f + 0.6f * love + 0.2f * Pos(m.Playful - 0.5f)
                        : s == BathStyle.Dip ? 0.1f + 0.4f * Pos(0.4f - love)
                        : 0f;
                    break;
                case BathStyle.Swim:   // hổ, rắn, rùa: bơi giỏi; có lúc bơi xa, có lúc nằm ngâm
                    w = s == BathStyle.Swim ? 1f
                        : s == BathStyle.SwimFar ? 0.3f + 0.6f * love
                        : s == BathStyle.Soak ? 0.2f + 0.45f * m.Lazy
                        : s == BathStyle.Wade && m.Species == Species.Tiger ? 0.25f
                        : 0f;
                    break;
                default:   // rồng: ngâm mình phun nước, có lúc bơi
                    w = s == BathStyle.Soak ? 1f : s == BathStyle.SwimFar ? 0.25f + 0.5f * love : s == BathStyle.Swim ? 0.25f : 0f;
                    break;
            }
            if (w <= 0f) return 0f;
            bool deep = s == BathStyle.Wade || s == BathStyle.Swim || s == BathStyle.SwimFar || s == BathStyle.Soak;
            bool full = s == BathStyle.Swim || s == BathStyle.SwimFar || s == BathStyle.Soak;
            float hot = Hot(m);
            if (deep) w *= (1f - 0.55f * Clamp01(m.Chill)) * (1f + 0.8f * hot);   // trời lạnh ngại xuống sâu, nắng gắt mê ngâm mát
            if (s == BathStyle.Dip) w *= (1f + 0.5f * Clamp01(m.Chill)) * (1f - 0.4f * hot);
            if (full && m.Hygiene < 35f) w *= 1.4f;   // bẩn lắm: muốn tắm cả người
            if (s == BathStyle.SwimFar) w *= Clamp01((m.Energy - 20f) / 40f);   // mệt: không bơi xa
            if (s == BathStyle.Swim) w *= 0.4f + 0.6f * Clamp01((m.Energy - 15f) / 35f);
            switch (m.Mindset)
            {
                case MindsetKind.Playful:
                    if (s == BathStyle.Wade || s == BathStyle.Splash || s == BathStyle.SwimFar) w *= 1.35f;
                    break;
                case MindsetKind.Curious:
                    if (s == BathStyle.Wade || s == BathStyle.SwimFar) w *= 1.15f;
                    break;
                case MindsetKind.Sleepy:
                case MindsetKind.Cozy:
                    if (s == BathStyle.SwimFar) w *= 0.5f;
                    if (s == BathStyle.Soak || s == BathStyle.Dip) w *= 1.2f;
                    break;
                case MindsetKind.Grumpy:
                    if (s == BathStyle.Dip) w *= 1.3f;
                    break;
            }
            if (m.HasLast && m.LastStyle == s) w *= 0.45f;   // vừa tắm kiểu này: lần này ngại lặp
            return Math.Max(0f, w);
        }

        /// <summary>Chạm nước thấy `f` cỡ nào (kiểu tắm `style` đã chọn).</summary>
        public static float FeelWeight(in BathMind m, BathStyle style, BathFeel f)
        {
            float love = Clamp01(m.WaterLove + 0.25f * m.PondFeeling);
            float chill = Clamp01(m.Chill), hot = Hot(m);
            float w;
            switch (f)
            {
                case BathFeel.Cold:   // "lạnh quá": trời lạnh, bé sợ nước, đang cáu; nắng gắt thì nước mát dễ chịu
                    w = 0.1f + 0.9f * chill + 0.7f * Pos(0.45f - love) + (style == BathStyle.Dip ? 0.2f : 0f) + (m.Mindset == MindsetKind.Grumpy ? 0.3f : 0f);
                    w *= 1f - 0.8f * hot;
                    if (style == BathStyle.SwimFar) w *= 0.25f;   // đã muốn bơi ra xa: ít kêu lạnh
                    break;
                case BathFeel.Curious:   // tò mò khều gợn nước, ngó cá
                    w = 0.2f + 0.7f * m.Curious + (style == BathStyle.Dip ? 0.25f : 0f) + (m.Mindset == MindsetKind.Curious ? 0.3f : 0f);
                    break;
                case BathFeel.Content:   // khoan khoái: đứng uống, ngâm lim dim
                    w = 0.15f + 0.5f * m.Lazy + (style == BathStyle.Soak ? 0.5f : 0f) + 0.4f * hot
                        + (m.Mindset == MindsetKind.Cozy || m.Mindset == MindsetKind.Sleepy ? 0.3f : 0f);
                    break;
                default:   // vui nhảy té nước
                    w = 0.12f + 0.8f * Pos(love - 0.3f) + 0.4f * m.Playful + (m.Mindset == MindsetKind.Playful ? 0.3f : 0f)
                        + (style == BathStyle.Wade || style == BathStyle.Splash || style == BathStyle.SwimFar ? 0.3f : 0f);
                    w *= 1f - 0.5f * chill;
                    break;
            }
            if (m.HasLast && m.LastFeel == f) w *= f == BathFeel.Cold ? 0.3f : 0.6f;   // "lạnh quá" không lặp lại hoài
            return Math.Max(0f, w);
        }

        /// <summary>Lên bờ muốn làm khô kiểu `d` cỡ nào.</summary>
        public static float DryWeight(in BathMind m, BathStyle style, BathDry d)
        {
            bool scaly = m.Species == Species.Snake || m.Species == Species.Turtle;
            bool bird = m.Species == Species.Chicken || m.Species == Species.Sparrow || m.Species == Species.Eagle;
            bool wetBody = style != BathStyle.Dip;   // nhúng chân: chỉ ướt chân
            float hot = Hot(m);
            float w;
            switch (d)
            {
                case BathDry.Groom:
                    w = scaly ? 0.3f : 0.6f + 0.8f * m.Groomer;
                    break;
                case BathDry.Towel:   // ngồi chờ bạn lau: bạn đang ở đây (bảo bé tắm), bé quấn người
                    if (scaly) return 0f;
                    w = m.Commanded ? 0.55f + 0.6f * m.Social + 0.4f * m.Clingy : 0.06f + 0.25f * m.Clingy;
                    if (!wetBody) w *= 0.5f;
                    w *= 1f + 0.3f * Clamp01(m.Chill);
                    break;
                case BathDry.Bush:   // chui bụi sạch cọ người: thỉnh thoảng thôi (thú có lông, vừa chui lọt bụi)
                    if (!m.HasBush || scaly || bird || m.Species == Species.Dragon || m.Raining) return 0f;
                    w = 0.16f + 0.3f * m.Curious + 0.2f * m.Playful;
                    if (!wetBody) w *= 0.3f;
                    break;
                default:   // ra nắng nằm phơi
                    if (m.Raining) return 0f;
                    w = hot * (0.5f + 0.6f * m.Lazy) + (scaly ? 0.8f * Clamp01(m.SunHeat / 0.4f) : 0f);
                    break;
            }
            if (m.HasLast && m.LastDry == d) w *= d == BathDry.Groom ? 0.7f : 0.35f;   // chui bụi / phơi nắng / chờ lau: không lần nào cũng thế
            return Math.Max(0f, w);
        }

        private static float Hot(in BathMind m) => m.Raining ? 0f : Clamp01((m.SunHeat - 0.35f) / 0.5f);

        private static float Pos(float v) => v > 0f ? v : 0f;

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
