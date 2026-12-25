using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Dáng đi trên đường mòn: thong thả, đi thường, lon ton, chạy vọt.</summary>
    public enum WalkGait { Stroll, Walk, Trot, Dash }

    /// <summary>Vì sao bé đổi nhịp (dòng chữ nhỏ nói cho bạn biết bé đang muốn gì).</summary>
    public enum WalkWhy
    {
        None,
        /// <summary>Hứng lên, muốn chạy.</summary>
        Playful,
        /// <summary>Hiếu thắng: chạy thi.</summary>
        Race,
        /// <summary>Vui vẻ lon ton.</summary>
        Merry,
        /// <summary>Thấy góc nhỏ hay hay phía trước.</summary>
        Curious,
        /// <summary>Sắp tới chỗ bé thích nhất.</summary>
        Favourite,
        /// <summary>Bạn thú quen đang ở phía trước.</summary>
        Friend,
        /// <summary>Đánh hơi thấy chốn nhỏ chưa tìm ra.</summary>
        Nook,
        /// <summary>Mưa: chạy cho đỡ ướt.</summary>
        Rain,
        /// <summary>Mưa mà bé dạn, ham chơi: chạy giỡn mưa.</summary>
        Splash,
        /// <summary>Đói, gần tới nhà rồi.</summary>
        Hungry,
        /// <summary>Thấy cổng vườn.</summary>
        NearHome,
        /// <summary>Buồn ngủ, còn ít sức.</summary>
        Sleepy,
        /// <summary>Đi lâu, mỏi chân.</summary>
        Tired,
        /// <summary>Lười, thong thả ngắm đường.</summary>
        Lazy,
        /// <summary>Quấn bạn, đi chậm lại cho gần.</summary>
        Clingy,
        /// <summary>Đang buồn, đi lững thững.</summary>
        Sad,
        /// <summary>Bạn giục.</summary>
        Urged,
        /// <summary>Bạn giục mà bé không còn sức.</summary>
        NotNow,
    }

    /// <summary>Phía trước bé có gì (WalkRunner tính, dọc đường mòn).</summary>
    public struct WalkAhead
    {
        /// <summary>Góc nhỏ kế tiếp chưa ghé + còn bao xa (m). Hay = có khoảnh khắc chờ ở đó.</summary>
        public WalkSpot Spot;
        public float SpotIn;
        public bool Lively;

        /// <summary>Khoảnh khắc ở đó là 1 bạn thú (-1 = không).</summary>
        public int Critter;

        /// <summary>Bé còn muốn dừng thêm không (chưa đủ số lần dừng của chuyến).</summary>
        public bool WantsStop;

        /// <summary>Có chốn nhỏ chưa tìm ra ở phía trước trong từng này mét (∞ = không).</summary>
        public float NookIn;

        /// <summary>Quãng còn lại tới cổng vườn (m).</summary>
        public float HomeIn;
        public bool Tired;
        public WalkGait Last;
    }

    /// <summary>Trong người bé lúc này (0..1).</summary>
    public struct PaceMood
    {
        public float Energy, Satiety, Mood;
        public bool Rain;

        /// <summary>Khoẻ mạnh bình thường (test, xem trước).</summary>
        public static PaceMood Fine => new PaceMood { Energy = 0.8f, Satiety = 0.7f, Mood = 0.7f };
    }

    /// <summary>Nhịp bé chọn: dáng đi, vì sao, giữ trong bao lâu (giây).</summary>
    public struct PaceWish
    {
        public WalkGait Gait;
        public WalkWhy Why;
        public float Seconds;

        public override string ToString() => $"{Gait} vì {Why} {Seconds:0.0}s";
    }

    /// <summary>
    /// Nhịp đi theo ý bé (25/12, Dat: "tùy vào brain bé đang muốn gì mà có thể đi nhanh hơn"): tính nết + trong người (đói, mệt, buồn) + trời
    /// + thứ đang chờ phía trước, mỗi thứ kéo bé về 1 nhịp; cộng điểm rồi chọn có chút ngẫu nhiên. C# thuần, không trạng thái.
    /// </summary>
    public static class WalkPace
    {
        /// <summary>Tốc độ đi thường theo tuổi (m/s): chân ngắn thì chậm hơn chút, vẫn đủ nhanh để đường không dài lê thê.</summary>
        public static float Speed(EvolutionStage s) =>
            s == EvolutionStage.Baby ? 0.95f : s == EvolutionStage.Child ? 1.05f : s == EvolutionStage.Teen ? 1.2f : s == EvolutionStage.Ultimate ? 1.35f : 1.28f;

        /// <summary>Nhanh gấp mấy lần đi thường.</summary>
        public static float Factor(WalkGait g) => g == WalkGait.Stroll ? 0.78f : g == WalkGait.Trot ? 1.5f : g == WalkGait.Dash ? 2.25f : 1f;

        /// <summary>Lên / xuống tốc (m/s²): đổi nhịp có đà, không giật.</summary>
        public const float SpeedUp = 1.9f, SlowDown = 2.4f;

        public static PaceWish Decide(WalkAhead a, PaceMood m, Func<TraitKind, float> trait, Func<WalkSpot, float> interest, int favourite,
                                      Func<int, bool> friend, Random rng)
        {
            rng = rng ?? new Random(1);
            float T(TraitKind k) => trait != null ? TerrainMath.Clamp01(trait(k)) : 0.5f;
            float R(float from, float to) => from + (to - from) * (float)rng.NextDouble();
            float en = TerrainMath.Clamp01(m.Energy), full = TerrainMath.Clamp01(m.Satiety), glad = TerrainMath.Clamp01(m.Mood);
            var wishes = new List<PaceWish>();
            var score = new List<float>();
            void Add(WalkGait g, WalkWhy why, float s, float from, float to)
            {
                if (s <= 0.05f) return;
                wishes.Add(new PaceWish { Gait = g, Why = why, Seconds = R(from, to) });
                score.Add(s);
            }

            Add(WalkGait.Walk, WalkWhy.None, 0.8f, 9f, 16f);
            // chậm lại
            if (a.Tired) Add(WalkGait.Stroll, WalkWhy.Tired, 1.5f, 14f, 24f);
            if (en < 0.35f) Add(WalkGait.Stroll, WalkWhy.Sleepy, 0.7f + 4f * (0.35f - en), 12f, 22f);
            if (glad < 0.35f) Add(WalkGait.Stroll, WalkWhy.Sad, 0.6f + 4f * (0.35f - glad), 10f, 18f);
            Add(WalkGait.Stroll, WalkWhy.Lazy, 1.5f * T(TraitKind.Lazy) - 0.45f, 9f, 16f);
            Add(WalkGait.Stroll, WalkWhy.Clingy, 0.9f * T(TraitKind.Clingy) - 0.35f, 7f, 12f);
            // nhanh lên
            bool spent = en < 0.2f || a.Tired;
            if (!spent)
            {
                float pep = TerrainMath.Smooth(0.2f, 0.65f, en) * (0.45f + 0.75f * glad) * (1f - 0.45f * T(TraitKind.Lazy));
                bool breath = a.Last == WalkGait.Dash;   // vừa chạy xong: đi thở đã
                float play = T(TraitKind.Playful);
                Add(WalkGait.Trot, WalkWhy.Merry, (0.35f + 0.75f * play) * pep, 8f, 15f);
                if (!breath)
                {
                    Add(WalkGait.Dash, WalkWhy.Playful, (1.7f * play - 0.15f) * pep, 5f, 9f);
                    Add(WalkGait.Dash, WalkWhy.Race, (1.3f * T(TraitKind.Competitive) - 0.4f) * pep, 6f, 10f);
                }
                if (m.Rain)
                {
                    if (play > 0.6f && T(TraitKind.Brave) > 0.5f) Add(breath ? WalkGait.Trot : WalkGait.Dash, WalkWhy.Splash, 1.5f, 6f, 10f);
                    else Add(breath ? WalkGait.Trot : WalkGait.Dash, WalkWhy.Rain, 1.9f - 0.7f * T(TraitKind.Brave), 7f, 13f);
                }
                if (a.Spot != null && a.SpotIn > 5f && a.SpotIn < 28f)
                {
                    float there = a.SpotIn;   // giữ nhịp cho tới tận nơi
                    if (a.Spot.Id == favourite) Add(WalkGait.Dash, WalkWhy.Favourite, 3.2f, there, there);
                    else if (a.Lively && a.Critter >= 0 && friend != null && friend(a.Critter)) Add(WalkGait.Dash, WalkWhy.Friend, 2.8f, there, there);
                    else if (a.WantsStop && !a.Spot.Rest)
                        Add(WalkGait.Trot, WalkWhy.Curious, (interest != null ? interest(a.Spot) : 1f) * (0.25f + 0.9f * T(TraitKind.Curious)) * (a.Lively ? 1.3f : 0.8f), there, there);
                }
                if (a.NookIn > 4f && a.NookIn < 24f) Add(WalkGait.Trot, WalkWhy.Nook, 1.2f + 1.2f * T(TraitKind.Curious), a.NookIn, a.NookIn);
                if (a.HomeIn < 110f && full < 0.4f) Add(WalkGait.Trot, WalkWhy.Hungry, 1.2f + 3f * (0.4f - full), 14f, 22f);
                if (a.HomeIn < 45f) Add(WalkGait.Trot, WalkWhy.NearHome, 1.1f, 12f, 18f);
            }

            float sum = 0f;
            for (int i = 0; i < score.Count; i++) sum += score[i] * score[i];   // bình phương: ý mạnh thì gần như chắc, ý yếu thỉnh thoảng mới lên
            float pick = (float)rng.NextDouble() * sum;
            int best = 0;
            for (int i = 0; i < score.Count; i++)
                if ((pick -= score[i] * score[i]) <= 0f)
                {
                    best = i;
                    break;
                }
            PaceWish w = wishes[best];
            if (Heads(w.Why)) w.Seconds = w.Seconds / 1.6f + 3f;   // mét → giây (rộng tay: tới nơi thì tự dừng)
            return w;
        }

        /// <summary>Đang chạy tới 1 chỗ cụ thể: tới nơi thì chắc chắn dừng lại xem.</summary>
        public static bool Heads(WalkWhy why) => why == WalkWhy.Curious || why == WalkWhy.Favourite || why == WalkWhy.Friend || why == WalkWhy.Nook;

        /// <summary>Bạn giục: còn sức thì bé chạy, mệt / buồn ngủ thì thôi.</summary>
        public static PaceWish Urge(PaceMood m, Func<TraitKind, float> trait, bool tired, Random rng)
        {
            rng = rng ?? new Random(1);
            if (tired || m.Energy < 0.22f) return new PaceWish { Gait = WalkGait.Walk, Why = WalkWhy.NotNow, Seconds = 6f };
            float lazy = trait != null ? TerrainMath.Clamp01(trait(TraitKind.Lazy)) : 0.5f;
            bool run = m.Energy > 0.35f && rng.NextDouble() > 0.9 * lazy - 0.2;
            return new PaceWish { Gait = run ? WalkGait.Dash : WalkGait.Trot, Why = WalkWhy.Urged, Seconds = 10f + 4f * (float)rng.NextDouble() };
        }

        /// <summary>1 câu ngắn cho bạn biết bé đang muốn gì (null = không cần nói).</summary>
        public static string Line(PaceWish w, string name, int pick)
        {
            string[] s;
            switch (w.Why)
            {
                case WalkWhy.Playful: s = new[] { "{0} hứng lên, chạy một đoạn đây!", "{0} co cẳng chạy, vui quá mà" }; break;
                case WalkWhy.Race: s = new[] { "{0} rủ bạn chạy thi kìa", "{0} phóng lên trước, đố bạn đuổi kịp" }; break;
                case WalkWhy.Merry: s = new[] { "{0} vui chân, đi lon ton", "{0} vểnh đuôi lon ton" }; break;
                case WalkWhy.Curious: s = new[] { "{0} thấy gì hay hay phía trước, đi nhanh hẳn", "Có gì đằng kia? {0} rảo bước tới xem" }; break;
                case WalkWhy.Favourite: s = new[] { "Sắp tới chỗ {0} thích nhất, chạy thôi!", "{0} nhận ra đường tới chỗ ruột của mình" }; break;
                case WalkWhy.Friend: s = new[] { "Bạn quen kìa! {0} chạy lên chào", "{0} thấy bạn cũ, phóng tới luôn" }; break;
                case WalkWhy.Nook: s = new[] { "{0} đánh hơi thấy mùi lạ, lon ton lên trước", "Mũi {0} hít hít, có chỗ lạ gần đây" }; break;
                case WalkWhy.Rain: s = new[] { "Mưa rồi, {0} chạy cho đỡ ướt", "{0} không thích ướt lông, chạy mau thôi" }; break;
                case WalkWhy.Splash: s = new[] { "{0} khoái mưa, chạy giỡn nước", "Mưa mà {0} vẫn chạy nhảy tưng tưng" }; break;
                case WalkWhy.Hungry: s = new[] { "{0} đói bụng, rảo bước về nhà", "Bụng {0} kêu rồi, về ăn thôi" }; break;
                case WalkWhy.NearHome: s = new[] { "Thấy cổng vườn rồi, {0} đi nhanh hẳn", "Sắp tới nhà, {0} lon ton lên trước" }; break;
                case WalkWhy.Sleepy: s = new[] { "{0} buồn ngủ, bước chậm lại", "Mắt {0} díp lại, đi từ từ nha" }; break;
                case WalkWhy.Tired: s = new[] { "{0} mỏi chân, đi chậm thôi", "{0} đi xa rồi, bước ngắn lại" }; break;
                case WalkWhy.Lazy: s = new[] { "{0} thong thả ngắm đường", "Vội gì đâu, {0} đi lững thững" }; break;
                case WalkWhy.Clingy: s = new[] { "{0} đi chậm lại cho gần bạn", "{0} nép sát bên bạn mà đi" }; break;
                case WalkWhy.Sad: s = new[] { "{0} hơi buồn, cúi đầu bước chậm", "{0} đi lặng lẽ, xoa đầu bé một cái nhé" }; break;
                case WalkWhy.Urged: s = w.Gait == WalkGait.Dash ? new[] { "{0} nghe bạn giục, chạy luôn!", "Đi nào! {0} phóng lên" } : new[] { "{0} rảo bước theo ý bạn", "{0} lon ton nhanh hơn chút" }; break;
                case WalkWhy.NotNow: s = new[] { "{0} hết sức chạy rồi, đi từ từ thôi", "{0} lắc đầu, mỏi chân lắm" }; break;
                default: return null;
            }
            return string.Format(s[(pick & 0x7fffffff) % s.Length], name);
        }
    }
}
