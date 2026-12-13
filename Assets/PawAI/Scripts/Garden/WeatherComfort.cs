using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Garden.Scenery;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Trời mưa thì bé làm gì: trú (vào nhà ngủ / gốc cây) hay ra chơi dưới mưa.</summary>
    public enum RainPick { None = 0, Shelter = 1, PlayInRain = 2 }

    /// <summary>Trời nắng gắt thì bé làm gì: tìm chỗ râm nằm, nằm phơi nắng, hay chạy nhảy ngoài nắng.</summary>
    public enum SunPick { None = 0, Shade = 1, Sunbathe = 2, PlayInSun = 3 }

    /// <summary>Những gì bộ não bé biết lúc này để chọn trú mưa / chơi mưa, râm / nắng.</summary>
    public struct WeatherMind
    {
        public Personality Personality;
        public MindsetKind Mindset;

        /// <summary>Nét riêng (Quirks): thích nước, hiếu động, mê ngủ, cú đêm, hay liếm lông (0..1).</summary>
        public float WaterLove, Restless, Napper, Chronotype, Groomer;

        /// <summary>Tính nết (0..1).</summary>
        public float Playful, Lazy, Curious, Brave;

        /// <summary>Cảm giác đã học với mưa (-1 ghét .. 1 mê), lớn dần mỗi lần trời đổ mưa / chơi mưa.</summary>
        public float RainFeeling;

        /// <summary>Điều bé đang muốn kéo về hệ Nước / Ánh sáng / Bóng tối (0..1).</summary>
        public float WaterPull, LightPull, ShadowPull;

        /// <summary>Năng lượng / độ sạch 0..100; ốm thì luôn trú, nằm râm.</summary>
        public float Energy, Hygiene;
        public bool Sick;

        /// <summary>Lông đang ướt 0..1 (ướt sũng rồi thì bé ham chơi mấy cũng muốn vào trú; ướt thì thích ra nắng hong khô).</summary>
        public float FurWet;
    }

    /// <summary>
    /// Bé phản ứng với mưa / nắng (C# thuần, test được) — như thú thật, mỗi bé một kiểu theo bộ não:
    ///  * Mưa: bé thích nước, hiếu động, ham chơi, đang vui, đã quen mê mưa, đang nghiêng hệ Nước thì ra chơi dưới mưa (lông ướt sũng);
    ///    bé lười, ưa sạch, sợ ướt, đang mệt / ốm / buồn ngủ thì chạy vào trú. Chơi tới ướt sũng thì phần lớn bé cũng vào trú.
    ///  * Nắng gắt (giữa trưa trời quang): bé nghiêng hệ Ánh sáng, dậy sớm, đang ướt (hong lông) thì nằm phơi nắng; bé nghiêng Bóng tối,
    ///    cú đêm, mệt, ốm thì tìm bóng cây nằm; bé hiếu động ham chơi (còn sức) thì chạy nhảy ngoài nắng. Nắng càng gắt càng ít bé chịu phơi.
    /// Kết quả = xác suất; InstinctService tung số để chọn (nên cùng một bé lúc này lúc khác, nhưng nghiêng rõ theo tính).
    /// </summary>
    public static class WeatherComfort
    {
        /// <summary>Nắng từ mức này trở lên mới gọi là nắng gắt (bé tìm râm / phơi nắng).</summary>
        public const float HotSun = 0.55f;

        /// <summary>Xác suất bé ra chơi dưới mưa (0..1). `rain01`: mưa phùn ~0,45, mưa rào 1.</summary>
        public static float PlayInRainChance(in WeatherMind m, float rain01)
        {
            if (m.Sick) return 0f;
            float w = 0.2f
                      + 0.75f * (m.WaterLove - 0.4f)
                      + 0.35f * (m.Playful - 0.5f)
                      + 0.3f * (m.Restless - 0.5f)
                      + 0.15f * (m.Curious - 0.5f)
                      + 0.12f * WeatherService.RainTaste(m.Personality)
                      + 0.35f * m.RainFeeling
                      + 0.4f * m.WaterPull
                      - 0.35f * (m.Lazy - 0.5f)
                      - 0.2f * (m.Groomer - 0.5f)
                      - 0.15f * Clamp01((rain01 - 0.45f) / 0.55f);   // mưa rào to: ít bé dám chơi hơn mưa phùn
            switch (m.Mindset)
            {
                case MindsetKind.Playful: w += 0.2f; break;
                case MindsetKind.Curious: w += 0.08f; break;
                case MindsetKind.Sleepy:
                case MindsetKind.Cozy: w -= 0.18f; break;
                case MindsetKind.Grumpy: w -= 0.12f; break;
            }
            if (m.Energy < 35f) w = w * (0.35f + 0.65f * m.Energy / 35f) - 0.1f;   // mệt: muốn vào nằm (cả bé mê mưa)
            if (m.FurWet > 0.85f) w -= 0.3f;   // ướt sũng rồi: chơi đủ, vào trú thôi
            return Clamp(w, 0.02f, 0.95f);
        }

        /// <summary>Trời đang mưa: chọn trú hay chơi (roll 0..1).</summary>
        public static RainPick PickRain(in WeatherMind m, float rain01, double roll) =>
            roll < PlayInRainChance(m, rain01) ? RainPick.PlayInRain : RainPick.Shelter;

        /// <summary>Xác suất bé chịu nằm phơi nắng thay vì tìm râm (heat 0..1: độ gắt của nắng).</summary>
        public static float SunbatheChance(in WeatherMind m, float heat)
        {
            if (m.Sick) return 0f;
            float w = 0.4f
                      + 0.55f * m.LightPull
                      - 0.45f * m.ShadowPull
                      + 0.3f * (0.5f - m.Chronotype)       // dậy sớm ưa nắng, cú đêm ưa râm
                      + 0.1f * (m.Lazy - 0.5f)             // lười: nằm đâu cũng được, miễn ấm
                      + 0.45f * m.FurWet                    // đang ướt: ra nắng hong lông
                      - 0.7f * Clamp01((heat - HotSun) / (1f - HotSun));   // nắng càng gắt càng ít chịu phơi
            if (m.Mindset == MindsetKind.Cozy || m.Mindset == MindsetKind.Sleepy) w += 0.08f;
            if (m.Energy < 30f) w -= 0.2f;
            return Clamp(w, 0.03f, 0.92f);
        }

        /// <summary>Xác suất bé chạy nhảy ngoài nắng (hiếu động, ham chơi, còn sức; nắng càng gắt càng ít).</summary>
        public static float PlayInSunChance(in WeatherMind m, float heat)
        {
            if (m.Sick || m.Energy < 45f) return 0f;
            float w = 0.05f + 0.35f * (m.Playful - 0.3f) + 0.3f * (m.Restless - 0.3f) + 0.1f * (m.Brave - 0.5f)
                      - 0.5f * Clamp01((heat - HotSun) / (1f - HotSun)) - 0.2f * (m.Lazy - 0.5f);
            if (m.Mindset == MindsetKind.Playful) w += 0.15f;
            return Clamp(w, 0f, 0.6f);
        }

        /// <summary>Trời nắng gắt: chọn râm / phơi nắng / chơi ngoài nắng (roll 0..1).</summary>
        public static SunPick PickSun(in WeatherMind m, float heat, double roll)
        {
            float play = PlayInSunChance(m, heat);
            if (roll < play) return SunPick.PlayInSun;
            double rest = (roll - play) / Math.Max(1e-4, 1.0 - play);
            return rest < SunbatheChance(m, heat) ? SunPick.Sunbathe : SunPick.Shade;
        }

        // ------------------------------------------------------------------ chỗ trú / chỗ râm / chỗ trống

        /// <summary>Đứng dưới tán cây này thì được che bao nhiêu (0 ngoài tán .. ~0,75 sát gốc; tán lá không kín như mái nhà).</summary>
        public static float CanopyCover(TreeSpot t, Vector2 p)
        {
            if (t == null || t.CanopyRadius <= 0.1f) return 0f;
            float d = Vector2.Distance(new Vector2(t.Base.X, t.Base.Z), p);
            float r = t.CanopyRadius * 0.85f;
            if (d >= r) return 0f;
            return 0.75f * Clamp01(1.2f - d / r);
        }

        /// <summary>
        /// Chỗ bé đứng được che mưa / nắng bao nhiêu (0 = ngoài trời trống, 1 = trong nhà ngủ): nhà ngủ che kín, tán cây che phần lớn.
        /// </summary>
        public static float Cover(Vector2 p, IReadOnlyList<TreeSpot> trees, Vector2? shelter, float shelterRadius = 1.3f)
        {
            float c = 0f;
            if (shelter.HasValue)
            {
                float d = Vector2.Distance(shelter.Value, p);
                if (d < shelterRadius) c = Clamp01(1.4f - d / shelterRadius);
            }
            if (trees != null)
                foreach (TreeSpot t in trees) c = Math.Max(c, CanopyCover(t, p));
            return Clamp01(c);
        }

        /// <summary>Gốc cây có tán rộng gần `from` nhất (null = vườn không có cây).</summary>
        public static TreeSpot NearestTree(Vector2 from, IReadOnlyList<TreeSpot> trees, float minCanopy = 0.9f)
        {
            TreeSpot best = null;
            float bd = float.MaxValue;
            if (trees == null) return null;
            foreach (TreeSpot t in trees)
            {
                if (t == null || t.CanopyRadius < minCanopy) continue;
                float d = Vector2.Distance(new Vector2(t.Base.X, t.Base.Z), from);
                if (d < bd)
                {
                    bd = d;
                    best = t;
                }
            }
            return best;
        }

        /// <summary>Chỗ nằm dưới tán cây (cách gốc ~45% bán kính tán, về phía bé đang đứng).</summary>
        public static Vector2 UnderTree(TreeSpot t, Vector2 from)
        {
            var b = new Vector2(t.Base.X, t.Base.Z);
            Vector2 dir = from - b;
            dir = dir.LengthSquared() > 1e-4f ? Vector2.Normalize(dir) : new Vector2(0f, -1f);
            float r = Math.Max(t.TrunkRadius + 0.45f, t.CanopyRadius * 0.45f);
            return b + dir * r;
        }

        /// <summary>Chỗ trống giữa trời (xa cây, xa nhà) trong các chỗ thử `candidates` — chơi mưa / phơi nắng / chạy nhảy.</summary>
        public static Vector2 OpenSpot(IReadOnlyList<Vector2> candidates, Vector2 from, IReadOnlyList<TreeSpot> trees, Vector2? shelter)
        {
            Vector2 best = from;
            float bestScore = float.MinValue;
            if (candidates == null) return best;
            foreach (Vector2 p in candidates)
            {
                float open = 6f;
                if (trees != null)
                    foreach (TreeSpot t in trees)
                        open = Math.Min(open, Vector2.Distance(new Vector2(t.Base.X, t.Base.Z), p) - t.CanopyRadius);
                if (shelter.HasValue) open = Math.Min(open, Vector2.Distance(shelter.Value, p) - 1.3f);
                float score = Math.Min(open, 3f) - 0.12f * Vector2.Distance(p, from);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = p;
                }
            }
            return best;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        private static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
