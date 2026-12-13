using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Pet;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden
{
    /// <summary>
    /// Kiểu tắm theo loài (Phase 21.5): Dip = nhúng chân rụt rè rồi lên (mèo, cáo, thỏ — sợ ướt), Splash = đứng chỗ nước nông xòe cánh
    /// té nước (gà, chim sẻ, đại bàng), Wade = lội ngập bụng nhảy té nước (chó, gấu), Swim = bơi 1 vòng chỗ sâu, chỉ ló đầu (hổ, rắn, rùa),
    /// Soak = lội sâu ngâm mình rồi phun nước lên trời (rồng).
    /// </summary>
    public enum BathStyle : byte { Dip = 0, Splash = 1, Wade = 2, Swim = 3, Soak = 4 }

    /// <summary>Đoạn của 1 lần tắm: lội xuống → ngâm / bơi / té nước → lội lên → lắc mình văng nước → xong (đứng chải lông trên bờ).</summary>
    public enum BathStage : byte { WadeIn = 0, Soak = 1, WadeOut = 2, Shake = 3, Done = 4 }

    /// <summary>
    /// Kịch bản 1 lần tắm (C# thuần, tất định): chỗ xuống nước, chỗ ngâm theo độ sâu thật của hồ, vòng bơi, thời gian từng đoạn.
    /// View (PondBathView) chỉ việc đưa thân bé theo <see cref="PositionAt"/> / <see cref="RootHeight"/> và chạy hoạt cảnh + hiệu ứng nước
    /// theo <see cref="StageAt"/>.
    /// </summary>
    public sealed class BathPlan
    {
        /// <summary>Tốc độ bơi (m/giây) — vòng bơi to nhỏ theo thời gian ngâm.</summary>
        public const float SwimSpeed = 0.55f;

        public BathStyle Style;

        /// <summary>Chỗ đứng trên bãi cát trước khi xuống nước (= chỗ đứng tắm của khu hồ).</summary>
        public Vector2 Entry;

        /// <summary>Chỗ ngâm / té nước / đầu vòng bơi.</summary>
        public Vector2 Soak;

        /// <summary>Độ sâu nước ở chỗ ngâm (m) + chiều cao thân bé (m) lúc lập kịch bản.</summary>
        public float SoakDepth, BodyHeight;

        /// <summary>Vòng bơi (kiểu Swim): các điểm trên mặt nước theo thứ tự bơi; đi hết vòng thì về lại Soak.</summary>
        public readonly List<Vector2> Swim = new List<Vector2>();

        public float InSeconds, SoakSeconds, OutSeconds, ShakeSeconds;

        public float Total => InSeconds + SoakSeconds + OutSeconds + ShakeSeconds;

        /// <summary>Đoạn ở thời điểm t (giây từ lúc bắt đầu) + tiến độ trong đoạn (0..1).</summary>
        public BathStage StageAt(float t, out float local)
        {
            local = 0f;
            if (t < 0f) return BathStage.WadeIn;
            if (t < InSeconds) { local = t / Math.Max(1e-4f, InSeconds); return BathStage.WadeIn; }
            t -= InSeconds;
            if (t < SoakSeconds) { local = t / Math.Max(1e-4f, SoakSeconds); return BathStage.Soak; }
            t -= SoakSeconds;
            if (t < OutSeconds) { local = t / Math.Max(1e-4f, OutSeconds); return BathStage.WadeOut; }
            t -= OutSeconds;
            if (t < ShakeSeconds) { local = t / Math.Max(1e-4f, ShakeSeconds); return BathStage.Shake; }
            local = 1f;
            return BathStage.Done;
        }

        /// <summary>Chỗ bé (x, z) ở thời điểm t.</summary>
        public Vector2 PositionAt(float t)
        {
            BathStage s = StageAt(t, out float k);
            switch (s)
            {
                case BathStage.WadeIn: return Vector2.Lerp(Entry, Soak, Ease(k));
                case BathStage.Soak:
                    if (Style == BathStyle.Swim && Swim.Count > 1) return SwimAt(k);
                    // tại chỗ: nhích qua lại khi vùng vẫy / té nước (mèo rụt rè: nhích rất ít)
                    float wob = (float)Math.Sin(k * Pi * 4f) * (Style == BathStyle.Dip ? 0.035f : 0.1f) * Bell(k);
                    Vector2 dir = Forward();
                    return Soak + new Vector2(-dir.Y, dir.X) * wob;
                case BathStage.WadeOut: return Vector2.Lerp(Soak, Entry, Ease(k));
                default: return Entry;
            }
        }

        /// <summary>Hướng bé nhìn: theo hướng đi; lúc ngâm / lắc mình / chải lông quay ra phía bờ (bạn thấy mặt bé).</summary>
        public Vector2 FacingAt(float t)
        {
            const float dt = 0.06f;
            BathStage s = StageAt(t, out _);
            if (s == BathStage.Shake || s == BathStage.Done || (s == BathStage.Soak && Style != BathStyle.Swim)) return -Forward();
            Vector2 d = PositionAt(t + dt) - PositionAt(Math.Max(0f, t - dt));
            if (d.LengthSquared() < 1e-8f) d = s == BathStage.WadeOut ? -Forward() : Forward();
            return Vector2.Normalize(d);
        }

        /// <summary>Hướng từ bờ xuống nước (Entry → Soak).</summary>
        public Vector2 Forward()
        {
            Vector2 d = Soak - Entry;
            return d.LengthSquared() > 1e-6f ? Vector2.Normalize(d) : Vector2.UnitX;
        }

        /// <summary>Bé nổi hẳn (bơi) khi nước sâu hơn 0,9 thân; 0..1 ở giữa (đang lội dần thành bơi).</summary>
        public float FloatAmount(float depth) => Smooth(BodyHeight * 0.6f, BodyHeight * 0.9f, depth);

        /// <summary>
        /// Độ cao chân bé (gốc hình) tại p: chỗ cạn chạm đáy hồ; chỗ sâu nổi lên, 62% thân dưới mặt nước (chỉ ló đầu + lưng).
        /// </summary>
        public float RootHeight(GardenTerrain t, Vector2 p)
        {
            float ground = t.HeightAt(p);
            float floatY = t.WaterLevel - BodyHeight * 0.62f;
            return Math.Max(ground, Lerp(ground, floatY, FloatAmount(t.WaterDepth(p))));
        }

        /// <summary>Phần thân chìm dưới nước (0..1 theo chiều cao thân) tại p.</summary>
        public float Submerged(GardenTerrain t, Vector2 p)
        {
            if (t.WaterDepth(p) <= 0f) return 0f;
            return Clamp01((t.WaterLevel - RootHeight(t, p)) / Math.Max(0.05f, BodyHeight));
        }

        private Vector2 SwimAt(float k)
        {
            // Soak → các điểm vòng bơi → về Soak; đi đều theo quãng đường
            int n = Swim.Count;
            float total = Vector2.Distance(Soak, Swim[0]) + Vector2.Distance(Swim[n - 1], Soak);
            for (int i = 1; i < n; i++) total += Vector2.Distance(Swim[i - 1], Swim[i]);
            float want = Ease(k) * total;
            Vector2 a = Soak;
            for (int i = 0; i <= n; i++)
            {
                Vector2 b = i < n ? Swim[i] : Soak;
                float seg = Vector2.Distance(a, b);
                if (want <= seg || i == n) return seg > 1e-5f ? Vector2.Lerp(a, b, Clamp01(want / seg)) : b;
                want -= seg;
                a = b;
            }
            return Soak;
        }

        private static float Ease(float k) => k * k * (3f - 2f * k);

        private static float Bell(float k) => (float)Math.Sin(Clamp01(k) * Pi);
    }

    /// <summary>Luật tắm theo loài + chọn chỗ tắm theo địa hình hồ (Phase 21.5, C# thuần).</summary>
    public static class BathRules
    {
        public static BathStyle StyleOf(Species s)
        {
            switch (s)
            {
                case Species.Cat:
                case Species.Fox:
                case Species.Rabbit: return BathStyle.Dip;
                case Species.Chicken:
                case Species.Sparrow:
                case Species.Eagle: return BathStyle.Splash;
                case Species.Tiger:
                case Species.Snake:
                case Species.Turtle: return BathStyle.Swim;
                case Species.Dragon: return BathStyle.Soak;
                default: return BathStyle.Wade;   // chó, gấu
            }
        }

        /// <summary>Độ sâu nước bé muốn tới (m) theo kiểu tắm + chiều cao thân.</summary>
        public static float TargetDepth(BathStyle style, float body)
        {
            switch (style)
            {
                case BathStyle.Dip: return 0.07f;
                case BathStyle.Splash: return 0.05f;
                case BathStyle.Wade: return Clamp(0.42f * body, 0.12f, 0.5f);
                case BathStyle.Soak: return Clamp(0.6f * body, 0.25f, 0.85f);
                default: return Math.Max(0.35f, 0.95f * body);   // bơi: nổi hẳn
            }
        }

        /// <summary>Tốc độ lội (m/giây): sợ nước thì rón rén, thích nước thì lội nhanh.</summary>
        public static float WadeSpeed(BathStyle style) =>
            style == BathStyle.Dip ? 0.5f : style == BathStyle.Splash ? 0.55f : style == BathStyle.Soak ? 0.7f : 0.9f;

        /// <summary>Câu bé nói lúc tắm.</summary>
        public static string Line(BathStyle style)
        {
            switch (style)
            {
                case BathStyle.Dip: return "Ư... nước lạnh quá, chỉ nhúng chân thôi!";
                case BathStyle.Splash: return "Tắm mát quá! Rũ lông nè~";
                case BathStyle.Swim: return "Xem bé bơi giỏi chưa!";
                case BathStyle.Soak: return "Ngâm mình sướng ghê~";
                default: return "Té nước nè! Té nước nè!";
            }
        }

        /// <summary>
        /// Kịch bản tắm: lội từ `entry` (bãi cát) thẳng xuống theo hướng bãi tắm tới chỗ đủ sâu cho kiểu tắm của loài; bơi thì thêm 1 vòng
        /// chỗ sâu. `seconds` = thời gian tắm của bộ não (GardenConfig.BatheSeconds) — kịch bản không dài hơn.
        /// </summary>
        public static BathPlan Plan(GardenTerrain t, Vector2 entry, Species species, float bodyHeight, float seconds, int seed = 0)
        {
            BathStyle style = StyleOf(species);
            float body = Clamp(bodyHeight, 0.2f, 1.6f);
            var plan = new BathPlan { Style = style, Entry = entry, BodyHeight = body };
            PondShape pond = t.Pond;
            float target = TargetDepth(style, body);
            // dò từ mép nước vào trong theo hướng bãi tắm (thoai thoải), dừng ở chỗ đủ sâu
            Vector2 soak = pond.BeachPoint(-0.1f);
            float maxIn = pond.ShoreRadius(pond.BeachAngle) * 0.92f;
            for (float d = 0.05f; d <= maxIn; d += 0.05f)
            {
                soak = pond.BeachPoint(-d);
                if (t.WaterDepth(soak) >= target) break;
            }
            plan.Soak = soak;
            plan.SoakDepth = t.WaterDepth(soak);

            // thời gian: lội xuống / lên theo quãng đường, lắc mình cố định, phần còn lại để ngâm / bơi / té nước
            float walk = Vector2.Distance(entry, soak), speed = WadeSpeed(style);
            float inS = Clamp(walk / speed, 0.7f, 2.6f);
            float outS = Clamp(walk / (speed * 1.2f), 0.6f, 2.2f);
            float shake = style == BathStyle.Swim ? 1.0f : 1.2f;
            float want = style == BathStyle.Dip ? 2.6f : style == BathStyle.Splash ? 4.2f : 99f;   // mèo / chim tắm nhanh rồi lên chải lông
            float soakS = Math.Min(want, seconds - inS - outS - shake);
            if (soakS < 1.2f)   // không đủ giờ: thu nhỏ đều các đoạn
            {
                float k = Math.Max(0.1f, seconds) / (inS + outS + shake + 1.2f);
                inS *= k;
                outS *= k;
                shake *= k;
                soakS = 1.2f * k;
            }
            plan.InSeconds = inS;
            plan.SoakSeconds = soakS;
            plan.OutSeconds = outS;
            plan.ShakeSeconds = shake;
            if (style == BathStyle.Swim) BuildSwimLoop(t, plan, seed);
            return plan;
        }

        /// <summary>
        /// Vòng bơi: 1 vòng tròn phía trong chỗ ngâm (to theo thời gian bơi × <see cref="BathPlan.SwimSpeed"/>), thu nhỏ tới khi cả vòng
        /// đều đủ sâu để nổi và không sát bờ. Không vòng nào vừa thì bơi tại chỗ (vòng rỗng).
        /// </summary>
        private static void BuildSwimLoop(GardenTerrain t, BathPlan plan, int seed)
        {
            PondShape pond = t.Pond;
            Vector2 dirIn = pond.Center - plan.Soak;
            float len = dirIn.Length();
            dirIn = len > 1e-4f ? dirIn / len : plan.Forward();
            float need = plan.BodyHeight * 0.75f;
            float side = seed % 2 == 0 ? 1f : -1f;   // bơi vòng trái / phải
            // thú to bơi vòng rộng (không xoay tròn tại chỗ), thú nhỏ vòng theo thời gian bơi
            float r0 = Clamp(Math.Max((plan.SoakSeconds * BathPlan.SwimSpeed - 0.3f) / (2f * Pi), 0.55f * plan.BodyHeight), 0.25f, 0.8f);
            for (float r = r0; r >= 0.25f; r -= 0.05f)
            {
                Vector2 c = plan.Soak + dirIn * (r + 0.15f);
                var pts = new List<Vector2>();
                bool ok = true;
                float a0 = (float)Math.Atan2(-dirIn.Y, -dirIn.X);
                for (int i = 1; i <= 12; i++)
                {
                    float a = a0 + side * i / 12f * 2f * Pi;
                    Vector2 p = c + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * r;
                    Vector2 dc = p - pond.Center;
                    float shore = pond.ShoreRadius((float)Math.Atan2(dc.Y, dc.X)) - dc.Length();
                    if (t.WaterDepth(p) < need || shore < 0.45f)
                    {
                        ok = false;
                        break;
                    }
                    pts.Add(p);
                }
                if (!ok) continue;
                plan.Swim.AddRange(pts);
                return;
            }
        }
    }

    /// <summary>
    /// Độ ướt của lông (Phase 21.5, C# thuần): xuống nước thì ướt tới mực nước (+ chút nước té lên), lắc mình rũ bớt, phơi khô dần.
    /// Kênh mưa (thêm sau): đứng ngoài mưa thì ướt từ trên xuống (lưng, đầu ướt trước), dưới tán cây ướt chậm, trong nhà ngủ không ướt;
    /// nắng to khô nhanh, chỗ râm / trời mưa khô chậm. Chỉ là hình (không lưu file, không đổi chỉ số).
    /// </summary>
    public sealed class PetWetness
    {
        /// <summary>Ướt sũng khô hẳn sau bấy nhiêu giây (trời thường; nắng to nhanh hơn, mưa / râm chậm hơn).</summary>
        public const float DrySeconds = 150f;

        /// <summary>Đứng giữa mưa rào bấy nhiêu giây thì ướt sũng (mưa phùn lâu hơn: nhân theo độ to của mưa).</summary>
        public const float SoakSeconds = 25f;

        /// <summary>0 = khô, 1 = ướt sũng (phần dưới mực nước).</summary>
        public float Wet { get; private set; }

        /// <summary>Mực ướt (m tính từ chân): phần thân thấp hơn mực này ướt, cao hơn vẫn khô.</summary>
        public float Line { get; private set; }

        /// <summary>Ướt vì mưa 0..1: cả người, lưng / đầu ướt nhất (shader bết lông từ trên xuống).</summary>
        public float Rain { get; private set; }

        /// <summary>Ướt nhiều nhất trong 2 kiểu (bé ướt tới đâu).</summary>
        public float Any => Math.Max(Wet, Rain);

        /// <summary>Đang ở trong nước, mặt nước cao `waterHeight` m tính từ chân.</summary>
        public void InWater(float dt, float waterHeight)
        {
            if (waterHeight <= 0.005f) return;
            Line = Math.Max(Line, waterHeight + 0.03f);
            Wet = Math.Min(1f, Wet + dt * 2.5f);
        }

        /// <summary>Bị té nước lên người tới độ cao `height` (m tính từ chân).</summary>
        public void Splash(float height, float amount = 0.7f)
        {
            Line = Math.Max(Line, height);
            Wet = Math.Max(Wet, Clamp01(amount));
        }

        /// <summary>Đứng ngoài trời mưa `rain01` (phùn ~0,45, rào 1); `cover` 0..1 = được che (tán cây ~0,6, trong nhà 1).</summary>
        public void InRain(float dt, float rain01, float cover)
        {
            float r = Clamp01(rain01) * (1f - Clamp01(cover));
            if (r <= 0f) return;
            Rain = Math.Min(1f, Rain + dt / SoakSeconds * r * (0.6f + 0.4f * r));
        }

        /// <summary>Lắc mình rũ nước: bớt ướt hẳn.</summary>
        public void Shake()
        {
            Wet *= 0.6f;
            Rain *= 0.6f;
        }

        /// <summary>Phơi khô dần (`rate` &gt; 1 = nắng to / đứng cạnh lửa, &lt; 1 = râm / trời mưa).</summary>
        public void Dry(float dt, float rate = 1f)
        {
            float k = dt / DrySeconds * Math.Max(0f, rate);
            Wet = Math.Max(0f, Wet - k);
            Rain = Math.Max(0f, Rain - k);
            if (Wet <= 0f) Line = 0f;
        }

        /// <summary>Tốc độ khô theo trời: nắng gắt khô nhanh gấp ~2,5, trời mưa (dù đang trú) khô chậm, chỗ râm chậm hơn chút.</summary>
        public static float DryRate(float sunHeat, bool raining, float cover)
        {
            if (raining) return 0.35f;
            float sun = Clamp01(sunHeat) * (1f - 0.8f * Clamp01(cover));
            return 0.85f + 1.7f * sun;
        }

        public void Clear()
        {
            Wet = 0f;
            Line = 0f;
            Rain = 0f;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
