using System;

namespace PawAI.Core.Fx
{
    /// <summary>
    /// Ô texture của hiệu ứng (Phase 25, thuần C#, không dùng Unity để test + dựng ảnh xem trước ngoài Unity).
    /// Mỗi ô 1 hình: độ đậm (alpha) + vùng "nóng" (lõi trắng sáng, kênh R). Ô 0–3 giữ y công thức cũ của GlowFx (không có vùng nóng).
    /// Ô 4 trở đi có nhiễu (lửa lưỡi, khói bông, sóng xung kích vỡ vụn, vết cào rách...) nên trông thật hơn chấm mờ tròn trơn.
    /// Tọa độ (u, v) ∈ [-1, 1]²: u ngang, v dọc (v = +1 là phía trên ô). Mép ô luôn về 0 để không lem sang ô bên cạnh.
    /// </summary>
    public static class FxTextureMath
    {
        public const int Columns = 8, Rows = 3, Count = Columns * Rows;

        public const int Dot = 0, Ring = 1, Streak = 2, Star = 3, Flame = 4, Smoke = 5, Shock = 6, Spark = 7,
                         Slash = 8, Claw = 9, Crack = 10, Splash = 11, Bolt = 12, Feather = 13, Rune = 14, Shard = 15,
                         Petal = 16, Rim = 17, Ray = 18, Paw = 19, Flare = 20, Halo = 21, Heart = 22, Curtain = 23;

        /// <summary>Độ đậm 0..1 tại (u, v) của ô `cell`; `hot` = 0..1 phần lõi nóng (shader đẩy về trắng).</summary>
        public static float Mask(int cell, float u, float v, out float hot)
        {
            hot = 0f;
            float r = MathF.Sqrt(u * u + v * v);
            float edge = Clamp01((1f - r) * 6f);
            float box = Clamp01((1f - MathF.Abs(u)) * 8f) * Clamp01((1f - MathF.Abs(v)) * 8f);
            switch (cell)
            {
                case Dot:
                    return (MathF.Exp(-r * r * 9f) * 0.7f + MathF.Exp(-r * r * 2.6f) * 0.35f) * edge;
                case Ring:
                {
                    float d = (r - 0.74f) / 0.12f;
                    return (MathF.Exp(-d * d) + MathF.Exp(-r * r * 2.5f) * 0.07f) * edge;
                }
                case Streak:
                {
                    float across = MathF.Exp(-v * v * 7f);
                    float along = Clamp01((1f - MathF.Abs(u)) * 4f);
                    return across * along * Clamp01((1f - MathF.Abs(v)) * 6f);
                }
                case Star:
                {
                    float ax = MathF.Abs(u), ay = MathF.Abs(v);
                    float arms = MathF.Exp(-ax * 16f) * MathF.Exp(-ay * 2.4f) + MathF.Exp(-ay * 16f) * MathF.Exp(-ax * 2.4f);
                    return MathF.Min(1f, arms + MathF.Exp(-r * r * 18f)) * edge;
                }
                case Flame: return FlameMask(u, v, out hot) * box;
                case Smoke: return SmokeMask(u, v) * edge;
                case Shock: return ShockMask(u, v, r, out hot) * edge;
                case Spark: return SparkMask(u, v, out hot) * box;
                case Slash: return SlashMask(u, v, out hot) * box;
                case Claw: return ClawMask(u, v, out hot) * box;
                case Crack: return CrackMask(u, v, r, out hot) * edge;
                case Splash: return SplashMask(u, v, r, out hot) * edge;
                case Bolt: return BoltMask(u, v, out hot) * box;
                case Feather: return FeatherMask(u, v) * box;
                case Rune: return RuneMask(u, v, r, out hot) * edge;
                case Shard: return ShardMask(u, v, out hot) * box;
                case Petal: return PetalMask(u, v, out hot) * box;
                case Rim: return RimMask(u, v, out hot);
                case Ray: return RayMask(u, v) * box;
                case Paw: return PawMask(u, v, out hot) * box;
                case Flare: return FlareMask(u, v, r, out hot) * edge;
                case Halo: return HaloMask(u, v, r, out hot) * edge;
                case Heart: return HeartMask(u, v, out hot) * box;
                case Curtain: return CurtainMask(u, v) * box;
                default: return 0f;
            }
        }

        // ------------------------------------------------------------------ từng ô

        /// <summary>Lưỡi lửa hướng lên: đáy tròn, đỉnh nhọn lượn sóng, mép rách theo nhiễu, lõi trắng vàng ở dưới.</summary>
        private static float FlameMask(float u, float v, out float hot)
        {
            float y = (v + 1f) * 0.5f;                                  // 0 đáy → 1 đỉnh
            float sway = (Fbm(y * 3f + 7.1f, 1.3f) - 0.5f) * 0.35f * y;  // lưỡi lửa uốn
            float x = u - sway;
            float width = 0.62f * MathF.Pow(Clamp01(1f - y), 0.65f) * Clamp01(y * 5f + 0.35f);
            float n = Fbm(x * 3.2f + 3f, y * 4.5f - 1f);
            float d = MathF.Abs(x) / MathF.Max(0.001f, width) + (n - 0.5f) * 0.9f;
            float a = Clamp01((1f - d) * 3f);
            float tongues = Clamp01(1.2f - y * 1.25f + (Fbm(x * 6f, y * 7f + 2f) - 0.5f) * 0.9f);
            a = Clamp01(a * tongues * 1.35f);
            hot = Clamp01((1f - d * 1.4f) * 2.4f) * Clamp01(1.2f - y * 1.4f);
            return a;
        }

        /// <summary>Bông khói: đĩa mềm bị nhiễu gặm mép, có lớp dày mỏng bên trong.</summary>
        private static float SmokeMask(float u, float v)
        {
            float r = MathF.Sqrt(u * u + v * v);
            float n = Fbm(u * 2.2f + 11f, v * 2.2f + 5f);
            float shape = Clamp01((0.78f - r + (n - 0.5f) * 0.6f) * 3.2f);
            float inner = 0.55f + 0.45f * Fbm(u * 4.5f - 3f, v * 4.5f + 9f);
            return shape * inner;
        }

        /// <summary>Sóng xung kích: vành dày vỡ vụn theo nhiễu, mép trong sáng nóng, bên trong mờ nhạt.</summary>
        private static float ShockMask(float u, float v, float r, out float hot)
        {
            float ang = MathF.Atan2(v, u);
            float n = Fbm(MathF.Cos(ang) * 2.5f + 4f, MathF.Sin(ang) * 2.5f + r * 3f);
            float d = (r - 0.72f) / (0.1f + 0.08f * n);
            float band = MathF.Exp(-d * d) * (0.55f + 0.6f * n);
            float inner = Clamp01((r - 0.25f) * 2f) * Clamp01((0.72f - r) * 6f) * 0.12f;
            hot = MathF.Exp(-((r - 0.66f) / 0.05f) * ((r - 0.66f) / 0.05f)) * n;
            return Clamp01(band + inner);
        }

        /// <summary>Tia lửa kim: mảnh dài theo u, nhọn 2 đầu, lõi trắng.</summary>
        private static float SparkMask(float u, float v, out float hot)
        {
            float along = Clamp01(1f - MathF.Abs(u));
            float w = 0.32f * MathF.Pow(along, 0.8f);
            float d = MathF.Abs(v) / MathF.Max(0.001f, w);
            float a = Clamp01(1f - d) + MathF.Exp(-v * v * 30f) * along * 0.35f;
            hot = Clamp01(1f - d * 2.2f) * along;
            return Clamp01(a);
        }

        /// <summary>
        /// Vệt chém (dải cung): u dọc theo vệt, v ngang. Mép trước (v = -1 → -0,5) sắc và nóng trắng, thân vệt mờ dần ra sau
        /// thành sợi tốc độ (nhiễu kéo dài theo u). 2 đầu thon (dải tự thon thêm theo bề rộng).
        /// </summary>
        private static float SlashMask(float u, float v, out float hot)
        {
            float y = (v + 1f) * 0.5f;   // 0 = mép trước, 1 = đuôi vệt
            float along = Clamp01((1f - MathF.Abs(u)) * 3f);
            float streaks = 0.55f + 0.45f * Fbm(u * 1.2f + 2f, y * 14f);
            float edge = MathF.Exp(-MathF.Pow((y - 0.16f) / 0.07f, 2f));
            float body = Clamp01(1f - y) * Clamp01(1f - y) * streaks;
            hot = edge * along;
            return Clamp01((edge * 1.1f + body * 0.75f) * along * Clamp01(y * 12f));
        }

        /// <summary>3 vết móng rách chéo song song: lằn sáng giữa, mép răng cưa, 2 đầu nhọn.</summary>
        private static float ClawMask(float u, float v, out float hot)
        {
            float best = 0f;
            hot = 0f;
            for (int k = -1; k <= 1; k++)
            {
                float cx = k * 0.42f + v * 0.18f + v * v * 0.06f;   // hơi cong
                float along = Clamp01(1f - MathF.Abs(v) * (k == 0 ? 1.02f : 1.15f));
                float jag = (Fbm(v * 9f + k * 5f, 3f + k) - 0.5f) * 0.05f;
                float w = 0.085f * MathF.Pow(along, 0.7f);
                float d = MathF.Abs(u - cx - jag) / MathF.Max(0.001f, w);
                float a = Clamp01((1f - d) * 2f) * along + MathF.Exp(-MathF.Pow((u - cx) / 0.16f, 2f)) * along * 0.25f;
                if (a > best) best = a;
                hot = MathF.Max(hot, Clamp01(1f - d * 2.5f) * along);
            }
            return Clamp01(best);
        }

        /// <summary>Vết nứt đất (nằm trên đất): các đường nứt ngoằn ngoèo tỏa từ tâm + vệt cháy sém giữa.</summary>
        private static float CrackMask(float u, float v, float r, out float hot)
        {
            float ang = MathF.Atan2(v, u);
            float warp = (Fbm(u * 3f + 1f, v * 3f + 8f) - 0.5f) * 1.4f;
            float lines = MathF.Abs(MathF.Sin(ang * 3.5f + warp + r * 2f));
            float crack = Clamp01((0.16f - lines * (0.35f + r)) * 12f) * Clamp01((0.95f - r) * 3f);
            float branch = Clamp01((0.08f - MathF.Abs(MathF.Sin(ang * 9f + warp * 2f + 1.3f)) * (0.5f + r)) * 20f) * Clamp01((r - 0.3f) * 3f) * Clamp01((0.85f - r) * 4f);
            float scorch = MathF.Exp(-r * r * 6f) * (0.5f + 0.5f * Fbm(u * 5f, v * 5f)) * 0.55f;
            hot = (crack + branch) * Clamp01(1.1f - r * 1.2f);
            return Clamp01(crack + branch * 0.8f + scorch);
        }

        /// <summary>Vương miện nước (nhìn từ trên / bên): vành sóng + các giọt tròn văng ra, mỗi giọt có đuôi mảnh nối về vành.</summary>
        private static float SplashMask(float u, float v, float r, out float hot)
        {
            float ang = MathF.Atan2(v, u);
            const float drops = 9f;
            float seg = (ang / (2f * MathF.PI) + 0.5f) * drops;
            float id = MathF.Floor(seg);
            float best = 0f;
            hot = 0f;
            for (int k = -1; k <= 1; k++)
            {
                float j = id + k;
                float a = ((j + 0.5f + (Hash(j, 1.3f) - 0.5f) * 0.5f) / drops - 0.5f) * 2f * MathF.PI;
                float dist = 0.62f + 0.25f * Hash(j, 3.7f), size = 0.07f + 0.05f * Hash(j, 8.1f);
                float px = MathF.Cos(a) * dist, py = MathF.Sin(a) * dist;
                float drop = Clamp01((size - MathF.Sqrt((u - px) * (u - px) + (v - py) * (v - py))) / size * 3f);
                float tail = Clamp01((size * 0.35f - SegDist(u, v, MathF.Cos(a) * 0.46f, MathF.Sin(a) * 0.46f, px, py)) / (size * 0.35f) * 2f) * 0.7f;
                best = MathF.Max(best, MathF.Max(drop, tail));
                hot = MathF.Max(hot, drop * Clamp01(1f - MathF.Sqrt((u - px + size * 0.3f) * (u - px + size * 0.3f) + (v - py - size * 0.3f) * (v - py - size * 0.3f)) / size * 2f));
            }
            float wave = 0.44f + 0.03f * MathF.Sin(ang * 14f);
            float ringA = MathF.Exp(-MathF.Pow((r - wave) / 0.045f, 2f)) + Clamp01((wave - r) * 4f) * 0.12f;
            hot = MathF.Max(hot, ringA * 0.5f);
            return Clamp01(best + ringA);
        }

        /// <summary>Tia sét ngoằn ngoèo dọc theo u: lằn trắng mảnh + quầng, có nhánh phụ.</summary>
        private static float BoltMask(float u, float v, out float hot)
        {
            float x = (u + 1f) * 0.5f;
            float y = (Fbm(x * 5f + 1.7f, 2.3f) - 0.5f) * 0.9f + (Fbm(x * 17f, 9.1f) - 0.5f) * 0.25f;
            float d = MathF.Abs(v - y);
            float along = Clamp01((1f - MathF.Abs(u)) * 5f);
            float core = Clamp01((0.045f - d) * 40f);
            float glow = MathF.Exp(-d * d * 60f) * 0.45f;
            float by = y + (x - 0.55f) * 0.9f;   // nhánh phụ tách ra ở giữa
            float branch = x > 0.55f ? Clamp01((0.025f - MathF.Abs(v - by)) * 60f) * Clamp01((0.95f - x) * 4f) : 0f;
            hot = (core + branch) * along;
            return Clamp01((core + glow + branch * 0.9f) * along);
        }

        /// <summary>Lông vũ / lá: thon dài theo v, có gân giữa và các sợi chéo.</summary>
        private static float FeatherMask(float u, float v, out float hot)
        {
            hot = 0f;
            float y = (v + 1f) * 0.5f;
            float w = 0.5f * MathF.Sin(MathF.PI * MathF.Pow(Clamp01(y), 0.8f));
            float d = MathF.Abs(u) / MathF.Max(0.001f, w);
            float vanes = 0.75f + 0.25f * MathF.Sin((y * 22f - MathF.Abs(u) * 9f));
            float a = Clamp01((1f - d) * 4f) * vanes;
            float rachis = Clamp01((0.03f - MathF.Abs(u)) * 40f) * Clamp01(y * 1.2f);
            return Clamp01(a * 0.8f + rachis);
        }

        private static float FeatherMask(float u, float v) => FeatherMask(u, v, out _);

        /// <summary>Vòng phép (dưới chân khi tung chiêu): 2 vành, vạch chia, chữ chạy quanh, bông 6 cánh bằng 6 vòng tròn nhỏ ở trong.</summary>
        private static float RuneMask(float u, float v, float r, out float hot)
        {
            float ang = MathF.Atan2(v, u);
            float outer = MathF.Exp(-MathF.Pow((r - 0.88f) / 0.025f, 2f));
            float inner = MathF.Exp(-MathF.Pow((r - 0.72f) / 0.018f, 2f));
            float ticks = (r > 0.74f && r < 0.86f) ? Clamp01((MathF.Cos(ang * 24f) - 0.86f) * 9f) : 0f;
            float glyph = (r > 0.75f && r < 0.85f) ? Clamp01((MathF.Sin(ang * 8f) - 0.6f) * 3f) * 0.6f * (0.5f + Fbm(ang * 6f, r * 9f)) : 0f;
            float petals = 0f;
            for (int i = 0; i < 6; i++)   // 6 vòng tròn bán kính 0,3 có tâm trên vòng 0,3 → bông hoa
            {
                float a = i * MathF.PI / 3f;
                float d = MathF.Sqrt((u - MathF.Cos(a) * 0.3f) * (u - MathF.Cos(a) * 0.3f) + (v - MathF.Sin(a) * 0.3f) * (v - MathF.Sin(a) * 0.3f));
                petals = MathF.Max(petals, MathF.Exp(-MathF.Pow((d - 0.3f) / 0.016f, 2f)));
            }
            float core = MathF.Exp(-r * r * 40f) * 0.8f;
            float fill = Clamp01((0.86f - r) * 5f) * 0.08f;
            hot = (outer + core) * 0.6f + petals * 0.3f;
            return Clamp01(outer + inner * 0.9f + ticks * 0.8f + glyph + petals * 0.8f + core + fill);
        }

        /// <summary>Mảnh pha lê / thép: hình thoi dài sắc cạnh, mặt cắt sáng tối 2 nửa, viền sáng.</summary>
        private static float ShardMask(float u, float v, out float hot)
        {
            float y = MathF.Abs(v), x = MathF.Abs(u);
            float d = x / 0.38f + y;   // hình thoi
            float a = Clamp01((1f - d) * 12f);
            float facet = u > 0f ? 1f : 0.55f;
            float rim = Clamp01((1f - d) * 12f) * Clamp01((d - 0.78f) * 10f);
            hot = rim + Clamp01((0.05f - MathF.Abs(u)) * 20f) * a * 0.6f;
            return Clamp01(a * facet * 0.85f + rim * 0.4f);
        }

        // ------------------------------------------------------------------ lễ tiến hóa (26/12)

        /// <summary>Cánh hoa sáng: đáy (v = -1) hẹp, phình ở 60%, đầu nhọn mềm; mép viền sáng, trong mỏng như lụa có gân, đáy đậm hơn.</summary>
        private static float PetalMask(float u, float v, out float hot)
        {
            float y = (v + 1f) * 0.5f;
            float w = 0.86f * MathF.Pow(MathF.Max(0f, MathF.Sin(MathF.PI * MathF.Pow(Clamp01(y * 0.97f + 0.02f), 1.25f))), 0.72f);
            float d = MathF.Abs(u) / MathF.Max(0.02f, w);
            float body = Clamp01((1f - d) * 9f);
            float rim = MathF.Exp(-MathF.Pow((d - 0.9f) / 0.075f, 2f)) * Clamp01(y * 5f) * Clamp01((1f - d) * 14f);
            float vein = MathF.Pow(MathF.Abs(MathF.Cos(d * 5.2f + (1f - y) * 0.6f)), 14f) * (1f - d) * Clamp01(1.05f - y);
            float silk = 0.2f + 0.34f * (1f - y) + 0.22f * d * d;
            hot = rim * 0.5f + MathF.Exp(-u * u * 60f) * Clamp01(1f - y * 1.3f) * 0.35f;
            return Clamp01(body * (silk + vein * 0.3f) + rim * 0.75f);
        }

        /// <summary>
        /// 1 nhịp của viền vòng phép (GlowFx.DrawRim lặp quanh vòng, soi gương từng nhịp nên 2 mép u phải liền nhau): 2 đường viền, dấu chân mèo ở giữa,
        /// thoi sáng ở chỗ nối. v = -1 là mép trong, +1 mép ngoài.
        /// </summary>
        private static float RimMask(float u, float v, out float hot)
        {
            float Line(float at, float w) => MathF.Exp(-MathF.Pow((v - at) / w, 2f));
            float lines = Line(0.84f, 0.045f) + Line(-0.84f, 0.045f) + Line(-0.66f, 0.028f) * 0.55f;
            float paw = PawMask(u / 0.4f, (v - 0.08f) / 0.66f, out _);
            float x = 1f - MathF.Abs(u), gem = x / 0.16f + MathF.Abs(v - 0.08f) / 0.42f;
            float gems = Clamp01((1f - gem) * 5f) * 0.35f + MathF.Exp(-MathF.Pow((gem - 0.92f) / 0.12f, 2f)) * 0.8f;
            float dots = Clamp01((0.13f - MathF.Sqrt(MathF.Pow((MathF.Abs(u) - 0.62f) * 1.77f, 2f) + (v - 0.08f) * (v - 0.08f))) * 14f) * 0.9f;
            float fill = 0.07f * Clamp01((0.84f - MathF.Abs(v)) * 8f);
            hot = Clamp01(lines) * 0.35f + paw * 0.2f;
            return Clamp01(lines + paw * 0.9f + gems + dots + fill) * Clamp01((1f - MathF.Abs(v)) * 9f);
        }

        /// <summary>Tia nắng loe: gốc ở u = -1 hẹp và sáng, xa dần thì loe rộng và tan hẳn.</summary>
        private static float RayMask(float u, float v)
        {
            float x = (u + 1f) * 0.5f, w = 0.1f + 0.62f * x;
            float across = MathF.Exp(-MathF.Pow(v / w, 2f) * 2.6f);
            float grain = 0.75f + 0.25f * Fbm(v / w * 2.4f + 3f, 1.7f);
            return across * grain * MathF.Pow(Clamp01(1f - x), 1.35f) * Clamp01(x * 9f);
        }

        /// <summary>Dấu chân mèo: 1 đệm to 3 múi + 4 ngón, mép mềm.</summary>
        private static float PawMask(float u, float v, out float hot)
        {
            float Pad(float cx, float cy, float rx, float ry, float turn)
            {
                float c = MathF.Cos(turn), s = MathF.Sin(turn), x = ((u - cx) * c + (v - cy) * s) / rx, y = (-(u - cx) * s + (v - cy) * c) / ry;
                return 1f - MathF.Sqrt(x * x + y * y);
            }
            float heel = MathF.Max(Pad(0f, -0.26f, 0.36f, 0.3f, 0f), MathF.Max(Pad(-0.24f, -0.42f, 0.24f, 0.2f, 0.3f), Pad(0.24f, -0.42f, 0.24f, 0.2f, -0.3f)));
            float toes = MathF.Max(MathF.Max(Pad(-0.62f, 0.12f, 0.17f, 0.24f, 0.45f), Pad(0.62f, 0.12f, 0.17f, 0.24f, -0.45f)),
                                   MathF.Max(Pad(-0.24f, 0.46f, 0.18f, 0.26f, 0.12f), Pad(0.24f, 0.46f, 0.18f, 0.26f, -0.12f)));
            float d = MathF.Max(heel, toes);
            hot = Clamp01(d * 1.6f - 0.35f);
            return Clamp01(d * 6f);
        }

        /// <summary>Chớp ống kính: lõi tròn mềm, 4 tia dài mảnh + 4 tia ngắn chéo.</summary>
        private static float FlareMask(float u, float v, float r, out float hot)
        {
            float ax = MathF.Abs(u), ay = MathF.Abs(v), dx = MathF.Abs(u + v) * 0.7071f, dy = MathF.Abs(u - v) * 0.7071f;
            float Arm(float across, float along, float thin, float reach) => MathF.Exp(-across * thin) * MathF.Pow(Clamp01(1f - along / reach), 1.8f);
            float arms = Arm(ay, ax, 42f, 1f) + Arm(ax, ay, 42f, 0.86f) + 0.55f * (Arm(dy, dx, 34f, 0.5f) + Arm(dx, dy, 34f, 0.5f));
            float core = MathF.Exp(-r * r * 60f) + MathF.Exp(-r * r * 9f) * 0.3f;
            hot = Clamp01(MathF.Exp(-r * r * 90f) + arms * 0.4f);
            return Clamp01(arms + core);
        }

        /// <summary>Vành sáng mảnh: mép ngoài sắc, bên trong tỏa mờ vào.</summary>
        private static float HaloMask(float u, float v, float r, out float hot)
        {
            float line = MathF.Exp(-MathF.Pow((r - 0.86f) / 0.018f, 2f));
            float glow = r < 0.86f ? MathF.Exp(-(0.86f - r) * 9f) * 0.42f : MathF.Exp(-(r - 0.86f) * 40f) * 0.42f;
            float ang = MathF.Atan2(v, u);
            float shimmer = 0.7f + 0.3f * Fbm(MathF.Cos(ang) * 3f + 5f, MathF.Sin(ang) * 3f + 2f);
            hot = line * 0.6f;
            return Clamp01((line + glow) * shimmer);
        }

        private static float HeartMask(float u, float v, out float hot)
        {
            float x = MathF.Abs(u) * 1.2f, y = v * 1.15f + 0.12f;
            float k = x * x + (y - 0.62f * MathF.Sqrt(x)) * (y - 0.62f * MathF.Sqrt(x));   // tim: x² + (y - 0,62√|x|)² = r²
            float d = 0.72f - MathF.Sqrt(k);
            hot = MathF.Exp(-((u + 0.3f) * (u + 0.3f) + (v - 0.3f) * (v - 0.3f)) * 14f) * 0.8f;
            return Clamp01(d * 7f);
        }

        /// <summary>Rèm sáng: nhiều sợi dọc dày mỏng khác nhau, chân đậm, lên cao tan dần không đều (như cực quang).</summary>
        private static float CurtainMask(float u, float v)
        {
            float y = (v + 1f) * 0.5f;
            float strands = MathF.Pow(Fbm(u * 5.5f + 2f, 4.3f), 1.6f) * 1.5f + MathF.Pow(Fbm(u * 17f + 7f, 1.1f), 3f) * 1.4f;
            float top = 0.55f + 0.45f * Fbm(u * 3f + 9f, 6.7f);
            float fade = MathF.Pow(Clamp01(1f - y / top), 1.3f) * Clamp01(y * 14f);
            return Clamp01(strands * fade) * MathF.Pow(Clamp01((1f - MathF.Abs(u)) * 1.8f), 1.2f);
        }

        // ------------------------------------------------------------------ dụng cụ

        /// <summary>Độ rộng dải vệt chém tại vị trí s ∈ [0, 1] dọc vệt (nhọn 2 đầu, dày nhất ở ~60% về phía mũi).</summary>
        public static float RibbonWidth(float s)
        {
            s = Clamp01(s);
            return MathF.Pow(MathF.Max(0f, MathF.Sin(MathF.PI * MathF.Pow(s, 1.35f))), 1.4f);   // Max: sin(PI) kiểu float hơi âm → Pow ra NaN, cả vệt bị bỏ (13/12); nhọn hoắt 2 đầu, dày nhất ở ~60% về phía mũi (chỗ móng đang rạch)
        }

        /// <summary>Đầu / đuôi vệt chém lúc `age` (giây): đầu quét hết trong `sweep`, đuôi đuổi theo, gặp đầu ở hết đời `life`.</summary>
        public static void RibbonSpan(float age, float sweep, float life, out float tail, out float head)
        {
            head = EaseOut(Clamp01(age / MathF.Max(0.001f, sweep)));
            float lag = sweep * 0.45f;
            tail = EaseIn(Clamp01((age - lag) / MathF.Max(0.001f, life - lag)));
            if (tail > head) tail = head;
        }

        public static float EaseOut(float t) => 1f - (1f - t) * (1f - t) * (1f - t);

        public static float EaseIn(float t) => t * t;

        public static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;

        private static float SegDist(float px, float py, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float t = Clamp01(((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy));
            float ex = px - ax - dx * t, ey = py - ay - dy * t;
            return MathF.Sqrt(ex * ex + ey * ey);
        }

        /// <summary>Nhiễu giá trị 0..1 (cố định, không ngẫu nhiên theo lần chạy).</summary>
        public static float Hash(float x, float y)
        {
            float h = MathF.Sin(x * 127.1f + y * 311.7f) * 43758.5453f;
            return h - MathF.Floor(h);
        }

        private static float Noise(float x, float y)
        {
            float ix = MathF.Floor(x), iy = MathF.Floor(y);
            float fx = x - ix, fy = y - iy;
            float sx = fx * fx * (3f - 2f * fx), sy = fy * fy * (3f - 2f * fy);
            float a = Hash(ix, iy), b = Hash(ix + 1f, iy), c = Hash(ix, iy + 1f), d = Hash(ix + 1f, iy + 1f);
            return a + (b - a) * sx + (c - a) * sy + (a - b - c + d) * sx * sy;
        }

        /// <summary>Nhiễu nhiều lớp (fBm, 4 lớp) 0..1.</summary>
        public static float Fbm(float x, float y)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int i = 0; i < 4; i++)
            {
                sum += Noise(x, y) * amp;
                norm += amp;
                x = x * 2.03f + 1.7f;
                y = y * 2.03f + 9.2f;
                amp *= 0.5f;
            }
            return sum / norm;
        }
    }
}
