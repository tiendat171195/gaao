using System;

namespace PawAI.Core.Audio
{
    /// <summary>Tiếng ngắn (phát 1 lần). Thứ tự chỉ để đặt tên, không lưu vào file.</summary>
    public enum SoundId
    {
        // ---- vườn / thú ----
        Step0, Step1, Step2, Splash, Munch, Gulp, Happy, Giggle, Boing, Cry, Yawn, Chime, Dig, Treasure,
        BirdA, BirdB, BirdC, Pop, BallBounce, Throw, Swish, Pounce,

        // ---- giao diện ----
        UiOpen, UiTap, CoinGain, CoinSpend,

        // ---- trận ----
        WhooshQuick, WhooshHeavy, WhooshSpecial, UltCharge, HitLight, HitHeavy, HitCrit, Block, Counter, Guard, Wrong,
        Combo2, Combo3, Combo4, Combo5, RageFull, KO, Win, Lose, Fight,

        // ---- vườn ban đêm (Phase 10.1) ----
        Owl,

        // ---- chiêu theo hệ (Phase 11.2) ----
        FireRoar, Boom, Zap, Anvil, DarkWhoosh,

        // ---- bé nói nhu cầu (Phase 24) ----
        Rumble, Sigh, Scratch,

        // ---- tiếng mèo thật (Phase 27 mốc 4): chưa có câu LLM thì bé chỉ kêu ----
        CatMeow, CatTrill, CatChirp, CatMeowAsk, CatMewSad, CatYawn, CatMrr, CatMew, CatGrumble,

        // ---- đi dạo (mốc 6): chụp ảnh ----
        Shutter,

        // ---- vườn 16/12: bụi cây, vườn rau, góc cát ----
        BushRustle, WaterPour, Rake, Sprout,

        // ---- vườn 23/12: chim nhỏ giật mình bay lên ----
        Flutter,

        // ---- sân 1vs1 23/12: trống hội đếm nhịp ----
        Drum,

        // ---- bữa ăn từ từ (Dat 16/12): nhai hạt rộp rộp, liếm sữa / nước chụt chụt ----
        Crunch, Lap,

        // ---- nhai theo nhịp hàm (Dat 16/12 tối: "âm thanh đang ăn nghe không ăn nhập"): mỗi tiếng = 1 lần hàm khép, phát đúng lúc hàm khép ----
        ChewDry, BiteDry, ChewSoft, BiteCrisp, TearSoft, LapOne, Swallow,

        // ---- đi dạo 23/12: chốn nhỏ (SoundSynth.Walk.cs) ----
        ChimeTube, GlowNote, Bowl, LampLight, StoneSet, Creak, WaterDrop, Sniff, Discover, Frog, Breeze,

        // ---- đi dạo 23/12: tiếng vọng từ xa trong rừng ----
        Dove, Pecker,
    }

    /// <summary>Tiếng lặp: gió + lá (nền vườn), nước hồ, tắm, thở khi ngủ, gừ gừ khi được vuốt ve, dế kêu ban đêm (Phase 10.1), suối róc rách + thác đổ (16/12).</summary>
    public enum LoopId { Wind = 0, Pond = 1, Bath = 2, Sleep = 3, Purr = 4, Crickets = 5, Rain = 6, Stream = 7, Leaves = 8 }

    public enum MusicId { None = 0, Garden = 1, Battle = 2, Walk = 3 }

    /// <summary>
    /// Tạo âm thanh bằng code (C# thuần, không dùng Unity, có test): ra mảng mẫu mono 22.050 Hz, giá trị -1..1.
    /// Nhạc + tiếng lặp nối đầu-cuối liền mạch (nốt ngân quá cuối bài thì vòng lại đầu bài; tiếng nhiễu thì trộn mờ chỗ nối).
    /// Cùng 1 tên luôn ra cùng 1 mảng (nhiễu có seed). Lớp Unity (Sfx) chỉ đổi mảng thành AudioClip rồi phát.
    /// </summary>
    public static partial class SoundSynth
    {
        public const int Rate = 22050;
        private const double TwoPi = Math.PI * 2.0;

        // ------------------------------------------------------------------ tiếng ngắn

        public static float[] Sound(SoundId id) => Sound(id, 0);

        /// <summary>Bản thứ `variant` (0..<see cref="Variants"/>−1) của 1 tiếng ngắn; tiếng chỉ có 1 bản thì bỏ qua `variant`.</summary>
        public static float[] Sound(SoundId id, int variant)
        {
            int v = Variants(id) > 1 ? Math.Max(0, variant) : 0;
            switch (id)
            {
                case SoundId.Step0: return Step(11u, 1f);
                case SoundId.Step1: return Step(23u, 0.9f);
                case SoundId.Step2: return Step(37u, 1.1f);
                case SoundId.Splash: return Splash(41u);
                case SoundId.Munch: return Munch(v);
                case SoundId.Gulp: return Gulp(v);
                case SoundId.Happy: return Happy();
                case SoundId.Giggle: return Giggle();
                case SoundId.Boing: return Boing();
                case SoundId.Cry: return Cry();
                case SoundId.Yawn: return Yawn();
                case SoundId.Chime: return Chime();
                case SoundId.Dig: return Dig();
                case SoundId.Treasure: return Bells(new[] { 84f, 88f, 91f, 96f }, new[] { 0f, 0.08f, 0.16f, 0.27f }, 1.1f, 4.5f, 0.3f);
                case SoundId.BirdA: return BirdTweets();
                case SoundId.BirdB: return BirdTrill();
                case SoundId.BirdC: return BirdTwoTone();
                case SoundId.Pop: return Pop();
                case SoundId.BallBounce: return Bounce();
                case SoundId.Throw: return Whoosh(0.32f, 700f, 2100f, 61u);
                case SoundId.Swish: return Whoosh(0.2f, 1800f, 3600f, 67u);
                case SoundId.Pounce: return Pounce();
                case SoundId.UiOpen: return UiOpen();
                case SoundId.UiTap: return UiTap();
                case SoundId.CoinGain: return CoinGain();
                case SoundId.CoinSpend: return CoinSpend();
                case SoundId.WhooshQuick: return Whoosh(0.18f, 1500f, 3300f, 71u);
                case SoundId.WhooshHeavy: return WhooshHeavy();
                case SoundId.WhooshSpecial: return WhooshSpecial();
                case SoundId.UltCharge: return UltCharge();
                case SoundId.HitLight: return Hit(0.16f, 140f, 80f, 40f, 0.7f, 81u, false);
                case SoundId.HitHeavy: return Hit(0.3f, 95f, 45f, 16f, 1f, 83u, false);
                case SoundId.HitCrit: return Hit(0.55f, 95f, 45f, 16f, 1f, 89u, true);
                case SoundId.Block: return Clang(false);
                case SoundId.Counter: return Clang(true);
                case SoundId.Guard: return Guard();
                case SoundId.Wrong: return Wrong();
                case SoundId.Combo2: return Bells(new[] { 84f }, new[] { 0f }, 0.4f, 6f, 0.45f);
                case SoundId.Combo3: return Bells(new[] { 86f, 93f }, new[] { 0f, 0.05f }, 0.45f, 6f, 0.4f);
                case SoundId.Combo4: return Bells(new[] { 88f, 95f }, new[] { 0f, 0.05f }, 0.45f, 6f, 0.4f);
                case SoundId.Combo5: return Bells(new[] { 91f, 96f, 100f }, new[] { 0f, 0.04f, 0.08f }, 0.55f, 5f, 0.35f);
                case SoundId.RageFull: return RageFull();
                case SoundId.KO: return KnockOut();
                case SoundId.Win: return Win();
                case SoundId.Lose: return Lose();
                case SoundId.Owl: return Owl();
                case SoundId.FireRoar: return FireRoar();
                case SoundId.Boom: return Boom();
                case SoundId.Zap: return Zap();
                case SoundId.Anvil: return Anvil();
                case SoundId.DarkWhoosh: return DarkWhoosh();
                case SoundId.Rumble: return Rumble();
                case SoundId.Sigh: return Sigh();
                case SoundId.Scratch: return ScratchFur();
                case SoundId.CatMeow: return CatMeow(v);
                case SoundId.CatTrill: return CatTrill(v);
                case SoundId.CatChirp: return CatChirp(v);
                case SoundId.CatMeowAsk: return CatMeowAsk(v);
                case SoundId.CatMewSad: return CatMewSad(v);
                case SoundId.CatYawn: return CatYawn(v);
                case SoundId.CatMrr: return CatMrr(v);
                case SoundId.CatMew: return CatMew(v);
                case SoundId.CatGrumble: return CatGrumble(v);
                case SoundId.Shutter: return Shutter();
                case SoundId.BushRustle: return BushRustle();
                case SoundId.Flutter: return Flutter();
                case SoundId.Drum: return Drum();
                case SoundId.WaterPour: return WaterPour();
                case SoundId.Rake: return Rake();
                case SoundId.Sprout: return Sprout();
                case SoundId.Crunch: return CrunchRun(v);
                case SoundId.Lap: return LapRun(v);
                case SoundId.ChewDry: return ChewDry(v);
                case SoundId.BiteDry: return BiteDry(v);
                case SoundId.ChewSoft: return ChewSoft(v);
                case SoundId.BiteCrisp: return BiteCrisp(v);
                case SoundId.TearSoft: return TearSoft(v);
                case SoundId.LapOne: return LapOne(v);
                case SoundId.Swallow: return Swallow(v);
                case SoundId.ChimeTube: return ChimeTube();
                case SoundId.GlowNote: return GlowNote();
                case SoundId.Bowl: return Bowl();
                case SoundId.LampLight: return LampLight();
                case SoundId.StoneSet: return StoneSet();
                case SoundId.Creak: return Creak();
                case SoundId.WaterDrop: return WaterDrop();
                case SoundId.Sniff: return Sniff();
                case SoundId.Discover: return Discover();
                case SoundId.Frog: return Frog();
                case SoundId.Breeze: return Breeze();
                case SoundId.Dove: return Dove();
                case SoundId.Pecker: return Pecker();
                default: return Gong();
            }
        }

        /// <summary>
        /// Bước chân trên cỏ (Phase 9.1: nhẹ + tự nhiên hơn): tiếng "bộp" mềm của đệm chân (dải trầm 180–1.000 Hz, vào chậm 12 ms nên
        /// không có tiếng "tách"), thêm chút cỏ lá sột soạt rất nhỏ. Bản cũ dải 700–3.200 Hz vào 3 ms nghe chói + ồn.
        /// </summary>
        private static float[] Step(uint seed, float pitch)
        {
            float[] b = Buf(0.16f);
            var n = new Noise(seed);
            var hp = new OnePole(180f * pitch);
            var lp = new OnePole(1000f * pitch);
            var lp2 = new OnePole(900f * pitch);
            var leafHp = new OnePole(2400f);
            var leafLp = new OnePole(4500f);
            var thump = new Sine(55f * pitch);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float x = n.Next();
                float pad = lp2.Run(lp.Run(x - hp.Run(x)));
                float env = Attack(t, 0.012f) * Exp(t, 34f);
                float leaf = leafLp.Run(x) - leafHp.Run(x);
                float leafEnv = 0.18f * Attack(t - 0.015f, 0.02f) * Exp(t - 0.015f, 55f);
                b[i] = pad * env + leaf * leafEnv + thump.Next() * Attack(t, 0.01f) * Exp(t, 45f) * 0.22f;
            }
            return Normalize(b, 0.55f);
        }

        /// <summary>Té nước: tiếng ào (nhiễu tắt dần) + giọt nước bắn (nốt cao vút lên rất ngắn).</summary>
        private static float[] Splash(uint seed)
        {
            float[] b = Buf(0.8f);
            var n = new Noise(seed);
            var lp = new OnePole(4000f);
            var hp = new OnePole(1500f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float x = n.Next();
                float body = lp.Run(x) * Attack(t, 0.005f) * Exp(t, 7f);
                float tail = (x - hp.Run(x)) * Exp(t, 12f) * 0.4f;
                b[i] = body + tail;
            }
            for (int k = 0; k < 14; k++)
            {
                float start = 0.05f + n.Unit() * 0.55f;
                Chirp(b, start, 0.03f, 900f + n.Unit() * 1300f, 1.6f, 0.22f, 120f, false);
            }
            return Normalize(b, 0.85f);
        }

        /// <summary>Kêu vui "mi!": vút lên, sáng.</summary>
        private static float[] Happy()
        {
            float[] b = Buf(0.3f);
            double ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i), u = t / 0.3f;
                float f = 900f + 600f * (1f - (1f - u) * (1f - u)) + 18f * (float)Math.Sin(TwoPi * 30.0 * t);
                ph += TwoPi * f / Rate;
                float env = Attack(t, 0.015f) * (float)Math.Sin(Math.PI * Math.Min(1f, u));
                b[i] = env * (float)(Math.Sin(ph) + 0.25 * Math.Sin(2 * ph) + 0.1 * Math.Sin(3 * ph));
            }
            return Normalize(b, 0.75f);
        }

        /// <summary>Cười khúc khích (bị cù): 5 tiếng "mi" ngắn cao dần.</summary>
        private static float[] Giggle()
        {
            float[] b = Buf(0.55f);
            for (int k = 0; k < 5; k++)
            {
                float s = k * 0.095f, f0 = 950f + 90f * k;
                Sweep(b, s, 0.07f, f0, f0 * 1.35f, 0.7f, 0.25f, false);
            }
            return Normalize(b, 0.75f);
        }

        /// <summary>Nhảy "boing": lò xo lên rồi xuống, rung nhỏ dần.</summary>
        private static float[] Boing()
        {
            float[] b = Buf(0.35f);
            double ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i), u = t / 0.35f;
                float f = (u < 0.4f ? 220f + 300f * (u / 0.4f) : 520f - 140f * ((u - 0.4f) / 0.6f)) * (1f + 0.04f * (float)Math.Sin(TwoPi * 22.0 * t) * (1f - u));
                ph += TwoPi * f / Rate;
                b[i] = (float)Math.Sin(ph) * Attack(t, 0.008f) * Exp(t, 6f);
            }
            return Normalize(b, 0.7f);
        }

        /// <summary>Đòi ăn "mi-meo": 2 nốt cao dần (như bản cũ của PetMoodFx).</summary>
        private static float[] Cry()
        {
            float[] b = Buf(0.42f);
            double ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                if (t >= 0.17f && t < 0.2f) continue;
                bool second = t >= 0.2f;
                float note = second ? (t - 0.2f) / 0.22f : t / 0.17f;
                float f0 = second ? 820f : 640f, f1 = second ? 1180f : 900f;
                float f = (f0 + (f1 - f0) * Clamp01(note)) * (1f + 0.02f * (float)Math.Sin(t * 70f));
                ph += TwoPi * f / Rate;
                float env = (float)Math.Sin(Clamp01(note) * Math.PI);
                b[i] = env * 0.5f * (float)(Math.Sin(ph) + 0.25 * Math.Sin(2 * ph));
            }
            return Normalize(b, 0.75f);
        }

        private static float[] Yawn()
        {
            float[] b = Buf(0.85f);
            double ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i), u = t / 0.85f;
                float f = 520f - 280f * u;
                ph += TwoPi * f / Rate;
                float env = (float)Math.Sin(u * Math.PI) * (1f - 0.3f * u);
                b[i] = env * 0.4f * (float)(Math.Sin(ph) + 0.35 * Math.Sin(3 * ph));
            }
            return Normalize(b, 0.7f);
        }

        private static float[] Chime() =>
            Bells(new[] { 72f, 76f, 79f, 84f }, new[] { 0f, 0.12f, 0.24f, 0.36f }, 1.3f, 3.2f, 0.25f);

        /// <summary>Bụng sôi "ọt ọt": tiếng trầm rung rinh lên xuống, 2 đợt.</summary>
        private static float[] Rumble()
        {
            float[] b = Buf(0.9f);
            var n = new Noise(211u);
            var lp = new OnePole(220f);
            double ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float burst = t < 0.38f ? (float)Math.Sin(Math.PI * t / 0.38f) : t > 0.45f ? (float)Math.Sin(Math.PI * Clamp01((t - 0.45f) / 0.45f)) : 0f;
                double f = 95.0 + 40.0 * Math.Sin(TwoPi * 7.0 * t) + 25.0 * Math.Sin(TwoPi * 2.3 * t);
                ph += TwoPi * f / Rate;
                float gurgle = 0.6f + 0.4f * (float)Math.Sin(TwoPi * 23.0 * t);
                b[i] = burst * gurgle * ((float)(Math.Sin(ph) + 0.4 * Math.Sin(2 * ph)) * 0.6f + lp.Run(n.Next()) * 1.4f);
            }
            return Normalize(b, 0.8f);
        }

        /// <summary>Thở dài "haaa...": hơi thở (nhiễu lọc) hạ dần + chút giọng trầm.</summary>
        private static float[] Sigh()
        {
            float[] b = Buf(1.1f);
            var n = new Noise(223u);
            var hp = new OnePole(500f);
            var lp = new OnePole(1800f);
            double ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i), u = t / 1.1f;
                lp.SetCutoff(1800f - 1100f * u);
                float x = n.Next();
                float breath = lp.Run(x - hp.Run(x));
                ph += TwoPi * (300.0 - 120.0 * u) / Rate;
                float env = Attack(t, 0.12f) * (float)Math.Pow(1f - u, 1.3);
                b[i] = env * (breath * 0.9f + (float)Math.Sin(ph) * 0.12f);
            }
            return Normalize(b, 0.55f);
        }

        /// <summary>Gãi lông sồn sột: 6 tiếng cào ngắn liên tục.</summary>
        private static float[] ScratchFur()
        {
            float[] b = Buf(0.6f);
            var n = new Noise(227u);
            for (int k = 0; k < 6; k++)
            {
                var hp = new OnePole(1800f);
                var lp = new OnePole(6000f);
                int i0 = N(k * 0.09f);
                for (int i = 0; i < N(0.07f); i++)
                {
                    float t = T(i);
                    float x = n.Next();
                    Put(b, i0 + i, lp.Run(x - hp.Run(x)) * Attack(t, 0.006f) * Exp(t, 32f), false);
                }
            }
            return Normalize(b, 0.55f);
        }

        /// <summary>Bới đất: 4 tiếng cào sột soạt + "bịch" đất nhỏ.</summary>
        private static float[] Dig()
        {
            float[] b = Buf(0.58f);
            var n = new Noise(131u);
            for (int k = 0; k < 4; k++)
            {
                float s = k * 0.13f;
                var hp = new OnePole(400f);
                var lp = new OnePole(2500f);
                var thud = new OnePole(300f);
                int i0 = N(s);
                for (int i = 0; i < N(0.12f); i++)
                {
                    float t = T(i);
                    float x = n.Next();
                    float scratch = lp.Run(x - hp.Run(x)) * Attack(t, 0.01f) * Exp(t, 25f);
                    Put(b, i0 + i, scratch + thud.Run(x) * Exp(t, 40f) * 0.8f, false);
                }
            }
            return Normalize(b, 0.75f);
        }

        /// <summary>Chim: 3 tiếng "chíp" nhanh.</summary>
        private static float[] BirdTweets()
        {
            float[] b = Buf(0.42f);
            for (int k = 0; k < 3; k++) Sweep(b, k * 0.12f, 0.07f, 2800f, 3600f, 0.6f, 0.05f, false, 40f);
            return Normalize(b, 0.6f);
        }

        /// <summary>Chim: tiếng rúc líu lo rồi 1 nốt đi xuống.</summary>
        private static float[] BirdTrill()
        {
            float[] b = Buf(0.55f);
            for (int k = 0; k < 8; k++) Sweep(b, k * 0.035f, 0.028f, 3200f, 3350f, 0.5f, 0.05f, false);
            Sweep(b, 0.32f, 0.16f, 3000f, 2200f, 0.6f, 0.05f, false, 25f);
            return Normalize(b, 0.6f);
        }

        /// <summary>Chim: 2 nốt "cú-cu" trầm hơn.</summary>
        private static float[] BirdTwoTone()
        {
            float[] b = Buf(0.42f);
            Sweep(b, 0f, 0.12f, 1950f, 1850f, 0.6f, 0.1f, false);
            Sweep(b, 0.17f, 0.18f, 1550f, 1450f, 0.6f, 0.1f, false);
            return Normalize(b, 0.55f);
        }

        /// <summary>Cú mèo xa xa ban đêm (Phase 10.1): "hù… hù-hù" trầm, vào ra chậm, lẫn chút hơi thở khàn.</summary>
        private static float[] Owl()
        {
            float[] b = Buf(1.5f);
            var n = new Noise(269u);
            float[] starts = { 0f, 0.62f, 0.9f };
            float[] lens = { 0.42f, 0.22f, 0.36f };
            for (int k = 0; k < starts.Length; k++)
            {
                int s0 = N(starts[k]), count = N(lens[k]);
                double ph = 0;
                var lp = new OnePole(900f);
                for (int i = 0; i < count; i++)
                {
                    float t = T(i), u = t / lens[k];
                    double f = 390.0 * (1.0 - 0.06 * u) * (k == 1 ? 1.04 : 1.0);
                    ph += TwoPi * f / Rate;
                    float env = (float)Math.Sin(Math.PI * u);
                    env *= env;
                    float voice = (float)(Math.Sin(ph) + 0.22 * Math.Sin(2 * ph));
                    Put(b, s0 + i, (voice + lp.Run(n.Next()) * 0.35f) * env, false);
                }
            }
            return Normalize(b, 0.6f);
        }

        /// <summary>Bong bóng vỡ "póc".</summary>
        private static float[] Pop()
        {
            float[] b = Buf(0.1f);
            Chirp(b, 0f, 0.035f, 500f, 3.2f, 0.9f, 60f, false);
            var n = new Noise(151u);
            for (int i = 0; i < N(0.004f); i++) b[i] += n.Next() * 0.4f;
            return Normalize(b, 0.7f);
        }

        /// <summary>Bóng cao su nảy "bụp".</summary>
        private static float[] Bounce()
        {
            float[] b = Buf(0.2f);
            Sweep(b, 0f, 0.12f, 160f, 90f, 1f, 0.15f, false);
            var n = new Noise(157u);
            var lp = new OnePole(1500f);
            for (int i = 0; i < b.Length; i++) b[i] = b[i] * Exp(T(i), 30f) + lp.Run(n.Next()) * Exp(T(i), 80f) * 0.5f;
            return Normalize(b, 0.8f);
        }

        /// <summary>Vồ: tiếng "vụt" ngắn + "bịch" lúc chạm đất.</summary>
        private static float[] Pounce()
        {
            float[] w = Whoosh(0.16f, 900f, 2200f, 163u);
            float[] b = Buf(0.32f);
            Array.Copy(w, b, Math.Min(w.Length, b.Length));
            for (int i = 0; i < b.Length; i++) b[i] *= 0.6f;
            Sweep(b, 0.15f, 0.12f, 140f, 80f, 0.9f, 0.1f, false);
            return Normalize(b, 0.75f);
        }

        /// <summary>Tiếng gió vút: nhiễu lọc dải, tâm dải trượt từ f0 lên f1, to lên rồi nhỏ dần.</summary>
        private static float[] Whoosh(float seconds, float f0, float f1, uint seed)
        {
            float[] b = Buf(seconds);
            var n = new Noise(seed);
            var hp = new OnePole(f0);
            var lp = new OnePole(f0 * 2f);
            for (int i = 0; i < b.Length; i++)
            {
                float u = i / (float)b.Length;
                float fc = f0 + (f1 - f0) * u;
                hp.SetCutoff(fc * 0.6f);
                lp.SetCutoff(fc * 1.6f);
                float x = n.Next();
                float env = (float)Math.Pow(Math.Sin(Math.PI * u), 1.5);
                b[i] = lp.Run(x - hp.Run(x)) * env;
            }
            return Normalize(b, 0.75f);
        }

        private static float[] WhooshHeavy()
        {
            float[] b = Whoosh(0.32f, 450f, 1300f, 73u);
            var rumble = new Sine(65f);
            for (int i = 0; i < b.Length; i++) b[i] += rumble.Next() * (float)Math.Sin(Math.PI * i / b.Length) * 0.35f;
            return Normalize(b, 0.8f);
        }

        private static float[] WhooshSpecial()
        {
            float[] b = Whoosh(0.36f, 900f, 2600f, 79u);
            double ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i), u = i / (float)b.Length;
                ph += TwoPi * (1800.0 + 120.0 * Math.Sin(TwoPi * 9.0 * t)) / Rate;
                b[i] += (float)Math.Sin(ph) * (float)Math.Sin(Math.PI * u) * 0.25f;
            }
            return Normalize(b, 0.8f);
        }

        /// <summary>Tụ lực Tuyệt chiêu: tiếng ù trầm vút lên cao, rung nhanh dần + nhiễu rít.</summary>
        private static float[] UltCharge()
        {
            float[] b = Buf(0.75f);
            var n = new Noise(173u);
            var hp = new OnePole(2000f);
            double ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i), u = t / 0.75f;
                double f = 180.0 * Math.Pow(5.0, u);
                ph += TwoPi * f / Rate;
                float trem = 0.7f + 0.3f * (float)Math.Sin(TwoPi * (6.0 + 20.0 * u) * t);
                float x = n.Next();
                b[i] = ((float)(Math.Sin(ph) + 0.3 * Math.Sin(2 * ph)) * trem * 0.6f + (x - hp.Run(x)) * u * 0.35f) * Attack(t, 0.05f) * (u < 0.92f ? 1f : (1f - u) / 0.08f);
            }
            return Normalize(b, 0.8f);
        }

        /// <summary>Đòn trúng: "bốp" (nhiễu tắt nhanh) + "thịch" trầm trượt xuống; chí mạng thêm tiếng chuông sáng.</summary>
        private static float[] Hit(float seconds, float f0, float f1, float decay, float gain, uint seed, bool crit)
        {
            float[] b = Buf(seconds);
            var n = new Noise(seed);
            var lp = new OnePole(2200f);
            var hp = new OnePole(2500f);
            Sweep(b, 0f, Math.Min(seconds, 0.18f), f0, f1, 1f, 0.2f, false);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float x = n.Next();
                float smack = lp.Run(x) * Attack(t, 0.001f) * Exp(t, decay);
                float crunch = (x - hp.Run(x)) * Exp(t, 30f) * 0.3f;
                b[i] = b[i] * Exp(t, decay * 0.8f) + smack * 0.9f + crunch;
            }
            if (crit)
            {
                float[] ring = Bells(new[] { 96f, 103f }, new[] { 0.01f, 0.03f }, seconds, 6f, 0.3f);
                for (int i = 0; i < b.Length && i < ring.Length; i++) b[i] += ring[i] * 0.7f;
            }
            return Normalize(b, 0.9f * gain);
        }

        /// <summary>Lửa phụt / cháy phừng phừng: nhiễu lọc thấp to dần rồi tắt + tiếng lách tách (xung ngắn ngẫu nhiên).</summary>
        private static float[] FireRoar()
        {
            const float len = 0.65f;
            float[] b = Buf(len);
            var n = new Noise(211u);
            var lp = new OnePole(900f);
            var lp2 = new OnePole(300f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i), u = t / len;
                float x = n.Next();
                float body = lp.Run(x) * 1.6f + lp2.Run(x) * 1.2f;   // ù ù của lửa
                float env = Attack(t, 0.06f) * (u < 0.55f ? 1f : (1f - u) / 0.45f);
                float crackle = n.Unit() < 0.004f ? n.Next() * 1.4f : 0f;   // lách tách
                b[i] = body * env + crackle * env;
            }
            return Normalize(b, 0.8f);
        }

        /// <summary>Nổ lớn (thiên thạch, sóng thần ập, hố đen sụp): "thịch" rất trầm trượt xuống + nhiễu nổ tắt dần dài.</summary>
        private static float[] Boom()
        {
            const float len = 0.9f;
            float[] b = Buf(len);
            var n = new Noise(223u);
            var lp = new OnePole(1400f);
            Sweep(b, 0f, 0.5f, 85f, 32f, 1.2f, 0.15f, false);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                lp.SetCutoff(1400f * Exp(t, 4f) + 120f);   // tiếng nổ trầm dần như vọng lại
                b[i] = b[i] * Exp(t, 3f) + lp.Run(n.Next()) * Attack(t, 0.002f) * Exp(t, 5f) * 1.3f;
            }
            return Normalize(b, 0.9f);
        }

        /// <summary>Tia sáng "vút" trong trẻo: nốt trượt lên cao + chuông lấp lánh.</summary>
        private static float[] Zap()
        {
            const float len = 0.5f;
            float[] b = Buf(len);
            Sweep(b, 0f, 0.28f, 700f, 2400f, 0.6f, 0.25f, false, 18f);
            float[] ring = Bells(new[] { 96f, 100f, 103f }, new[] { 0.04f, 0.09f, 0.14f }, len, 9f, 0.25f);
            var n = new Noise(227u);
            var hp = new OnePole(5000f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i), x = n.Next();
                b[i] += ring[i] + (x - hp.Run(x)) * Exp(t, 14f) * 0.25f;
            }
            return Normalize(b, 0.75f);
        }

        /// <summary>Búa thép / pháo đài thép giáng xuống: "coong" kim loại trầm, ngân dài + "thịch".</summary>
        private static float[] Anvil()
        {
            const float len = 0.85f;
            float[] b = Buf(len);
            float[] parts = { 210f, 563f, 897f, 1290f, 1764f };
            float[] decays = { 3.5f, 5f, 7f, 9f, 13f };
            float[] amps = { 0.55f, 0.4f, 0.3f, 0.2f, 0.12f };
            for (int p = 0; p < parts.Length; p++)
            {
                var s = new Sine(parts[p]);
                for (int i = 0; i < b.Length; i++) b[i] += s.Next() * Exp(T(i), decays[p]) * amps[p] * Attack(T(i), 0.001f);
            }
            Sweep(b, 0f, 0.2f, 120f, 55f, 0.9f, 0.1f, false);
            var n = new Noise(229u);
            for (int i = 0; i < N(0.01f); i++) b[i] += n.Next() * 0.6f;
            return Normalize(b, 0.85f);
        }

        /// <summary>Bóng tối lướt "vù" trầm: nhiễu lọc dải thấp phồng lên rồi hút lại + tiếng ù rất trầm.</summary>
        private static float[] DarkWhoosh()
        {
            const float len = 0.55f;
            float[] b = Whoosh(len, 220f, 700f, 233u);
            var sub = new Sine(48f);
            for (int i = 0; i < b.Length; i++)
            {
                float u = i / (float)b.Length;
                b[i] = b[i] * (0.6f + 0.4f * u) + sub.Next() * (float)Math.Sin(Math.PI * u) * 0.45f;   // phồng dần về cuối như bị hút vào
            }
            return Normalize(b, 0.8f);
        }

        /// <summary>Đỡ đòn "keng" (các họa âm lệch nhau như kim loại); phản đòn thêm tiếng "xoẹt" vút lên.</summary>
        private static float[] Clang(bool counter)
        {
            float[] b = Buf(counter ? 0.6f : 0.42f);
            float[] parts = { 520f, 1340f, 2080f, 2890f, 3700f };
            float[] decays = { 6f, 9f, 12f, 15f, 20f };
            float[] amps = { 0.5f, 0.35f, 0.25f, 0.18f, 0.1f };
            for (int p = 0; p < parts.Length; p++)
            {
                var s = new Sine(parts[p]);
                for (int i = 0; i < b.Length; i++) b[i] += s.Next() * Exp(T(i), decays[p]) * amps[p] * Attack(T(i), 0.001f);
            }
            var n = new Noise(191u);
            for (int i = 0; i < N(0.006f); i++) b[i] += n.Next() * 0.5f;
            if (counter) Sweep(b, 0.05f, 0.3f, 1200f, 3400f, 0.5f, 0.1f, false, 30f);
            return Normalize(b, 0.85f);
        }

        private static float[] Guard()
        {
            float[] b = Buf(0.18f);
            var n = new Noise(193u);
            var lp = new OnePole(900f);
            for (int i = 0; i < b.Length; i++)
            {
                float u = i / (float)b.Length;
                b[i] = lp.Run(n.Next()) * (float)Math.Sin(Math.PI * u) * 1.2f;
            }
            Sweep(b, 0f, 0.15f, 300f, 200f, 0.3f, 0.1f, false);
            return Normalize(b, 0.6f);
        }

        /// <summary>Vuốt sai "bộp" méo, trầm xuống.</summary>
        private static float[] Wrong()
        {
            float[] b = Buf(0.3f);
            double ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i), u = t / 0.3f;
                double f = 240.0 - 90.0 * u + 8.0 * Math.Sin(TwoPi * 14.0 * t);
                ph += TwoPi * f / Rate;
                b[i] = (float)(Math.Sin(ph) + 0.3 * Math.Sin(3 * ph)) * Attack(t, 0.005f) * Exp(t, 9f);
            }
            return Normalize(b, 0.65f);
        }

        /// <summary>Đầy Nộ: hợp âm A trưởng lấp lánh, to dần rồi tắt.</summary>
        private static float[] RageFull()
        {
            float[] b = Buf(0.9f);
            foreach (float m in new[] { 69f, 73f, 76f, 81f })
            {
                var s = new Sine(Midi(m));
                for (int i = 0; i < b.Length; i++)
                {
                    float t = T(i), u = t / 0.9f;
                    float trem = 0.75f + 0.25f * (float)Math.Sin(TwoPi * 8.0 * t);
                    b[i] += s.Next() * trem * (float)Math.Sin(Math.PI * Math.Pow(u, 0.6)) * 0.25f;
                }
            }
            return Normalize(b, 0.7f);
        }

        /// <summary>Hạ gục: "bùm" trầm + rền + giọng tụt xuống.</summary>
        private static float[] KnockOut()
        {
            float[] b = Buf(1.2f);
            Sweep(b, 0f, 0.6f, 70f, 35f, 1f, 0.1f, false);
            var n = new Noise(197u);
            var lp = new OnePole(400f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                b[i] = b[i] * Exp(t, 3f) + lp.Run(n.Next()) * Exp(t, 4f) * 1.2f;
            }
            Sweep(b, 0.05f, 0.8f, 700f, 180f, 0.35f, 0.2f, false);
            return Normalize(b, 0.95f);
        }

        private static float[] Win()
        {
            float[] b = Bells(new[] { 72f, 76f, 79f, 84f }, new[] { 0f, 0.12f, 0.24f, 0.4f }, 1.5f, 3f, 0.3f);
            Pad(b, 0.4f, new[] { 72f, 76f, 79f }, 0.9f, 0.12f, false, 0.05f, 0.5f);
            return Normalize(b, 0.8f);
        }

        private static float[] Lose()
        {
            float[] b = Bells(new[] { 76f, 74f, 72f, 69f }, new[] { 0f, 0.22f, 0.44f, 0.7f }, 1.5f, 2.4f, 0.3f);
            return Normalize(b, 0.7f);
        }

        /// <summary>Cồng mở trận: họa âm trầm lệch nhau ngân dài + tiếng gõ.</summary>
        private static float[] Gong()
        {
            float[] b = Buf(0.9f);
            float[] parts = { 110f, 172f, 263f, 349f, 451f };
            float[] decays = { 2.5f, 3f, 4f, 5f, 7f };
            for (int p = 0; p < parts.Length; p++)
            {
                var s = new Sine(parts[p]);
                for (int i = 0; i < b.Length; i++) b[i] += s.Next() * Exp(T(i), decays[p]) * (0.5f - p * 0.07f) * Attack(T(i), 0.002f);
            }
            var n = new Noise(199u);
            var lp = new OnePole(1200f);
            for (int i = 0; i < N(0.05f); i++) b[i] += lp.Run(n.Next()) * Exp(T(i), 60f);
            return Normalize(b, 0.85f);
        }

        private static float[] UiOpen()
        {
            float[] b = Buf(0.13f);
            Chirp(b, 0f, 0.04f, 660f, 1.15f, 0.7f, 50f, false);
            Chirp(b, 0.045f, 0.07f, 990f, 1.1f, 0.6f, 40f, false);
            return Normalize(b, 0.6f);
        }

        private static float[] UiTap()
        {
            float[] b = Buf(0.05f);
            var s = new Sine(1400f);
            var n = new Noise(211u);
            for (int i = 0; i < b.Length; i++) b[i] = s.Next() * Exp(T(i), 90f) + n.Next() * Exp(T(i), 300f) * 0.2f;
            return Normalize(b, 0.5f);
        }

        /// <summary>Tiếng máy ảnh "tách-tách" nhẹ (chụp ảnh lúc đi dạo): 2 tiếng lách cách ngắn + chút tiếng lò xo.</summary>
        private static float[] Shutter()
        {
            float[] b = Buf(0.16f);
            var n = new Noise(229u);
            var hp = new OnePole(2200f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i), x = n.Next();
                float click = (x - hp.Run(x)) * (Exp(t, 260f) + (t > 0.075f ? Exp(t - 0.075f, 220f) * 0.8f : 0f));
                b[i] = click + n.Next() * 0.12f * Attack(t, 0.01f) * Exp(t, 40f);
            }
            return Normalize(b, 0.55f);
        }

        /// <summary>"Ting-ting" khi nhận Coin (như bản cũ của UiSounds).</summary>
        private static float[] CoinGain() => Normalize(Bells(new[] { 88f, 95f }, new[] { 0f, 0.09f }, 0.5f, 8.5f, 0.32f), 0.75f);

        /// <summary>"Cạch-ting" khi tiêu Coin.</summary>
        private static float[] CoinSpend()
        {
            float[] b = Bells(new[] { 84f, 96f }, new[] { 0.035f, 0.035f }, 0.45f, 8f, 0.25f);
            var n = new Noise(223u);
            for (int i = 0; i < N(0.02f); i++) b[i] += n.Next() * (1f - i / (float)N(0.02f)) * 0.35f;
            return Normalize(b, 0.7f);
        }

        /// <summary>Bé lách vào bụi cây (0,7 giây): lá xô sột soạt dồn dập rồi lặng dần, vài cành nhỏ gãy tách.</summary>
        private static float[] BushRustle()
        {
            const float len = 0.7f;
            float[] b = Buf(len);
            var n = new Noise(281u);
            var hp = new OnePole(1500f);
            var lp = new OnePole(7000f);
            float gate = 1f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                if (i % 70 == 0) gate = n.Unit() < 0.7f ? 1f : 0.25f;
                float x = n.Next();
                b[i] = lp.Run(x - hp.Run(x)) * gate * Attack(t, 0.02f) * Exp(t, 4.5f) * 0.9f;
            }
            for (int k = 0; k < 3; k++) Chirp(b, 0.05f + n.Unit() * 0.4f, 0.01f, 1800f + n.Unit() * 1200f, 0.7f, 0.35f, 120f, true);
            return Normalize(b, 0.6f);
        }

        /// <summary>Chim nhỏ vỗ cánh bay vụt lên (0,55 giây): chuỗi tiếng gió ngắn "phrr", thưa và nhỏ dần khi bay xa.</summary>
        private static float[] Flutter()
        {
            const float len = 0.55f;
            float[] b = Buf(len);
            var n = new Noise(523u);
            var hp = new OnePole(420f);
            var lp = new OnePole(2600f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i), beat = (t * 24f - 9f * t * t) % 1f;   // nhịp cánh ~24 lần / giây, chậm dần
                float x = n.Next();
                b[i] = lp.Run(x - hp.Run(x)) * Attack(beat, 0.12f) * Exp(beat, 5f) * Attack(t, 0.01f) * Exp(t, 5f);
            }
            return Normalize(b, 0.5f);
        }

        /// <summary>
        /// Trống hội mặt da to, "tùng" (23/12): dùi chạm da nghe "bộp" ngắn, mặt da rung trầm rồi chùng xuống, thân gỗ ngân theo.
        /// Có đủ âm 150–500 Hz vì loa điện thoại không phát nổi tiếng trầm dưới 150 Hz.
        /// </summary>
        private static float[] Drum()
        {
            const float len = 1.1f;
            float[] b = Buf(len);
            var n = new Noise(541u);
            var lp = new OnePole(1500f);
            Sweep(b, 0f, 0.95f, 128f, 84f, 1f, 0.35f, false);
            // các kiểu rung của mặt da tròn (không phải bội số nhau, nên nghe ra trống chứ không ra đàn): tắt càng nhanh khi càng cao
            float[] ratio = { 1.59f, 2.14f, 2.65f, 3.16f, 4.06f }, gain = { 0.62f, 0.42f, 0.3f, 0.2f, 0.12f };
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i), bend = 92f * (1f + 0.3f * Exp(t, 26f)), v = b[i] * Exp(t, 4.4f);
                for (int k = 0; k < ratio.Length; k++) v += gain[k] * (float)Math.Sin(TwoPi * bend * ratio[k] * t) * Exp(t, 6.5f + 3.4f * k);
                v += lp.Run(n.Next()) * Exp(t, 48f) * 1.5f;                                             // dùi gỗ chạm da
                v += 0.16f * (float)Math.Sin(TwoPi * 238f * t) * Exp(t, 9f);                            // thân trống ngân
                b[i] = v * Attack(t, 0.0015f) * Math.Min(1f, (len - t) / 0.12f);
            }
            return Normalize(b, 0.88f);
        }

        /// <summary>Nước rót từ lá sen xuống luống đất (1,4 giây): tiếng nước chảy róc rách nhỏ + lộp độp trên đất.</summary>
        private static float[] WaterPour()
        {
            const float len = 1.4f;
            float[] b = Buf(len);
            var n = new Noise(283u);
            var hp = new OnePole(600f);
            var lp = new OnePole(3200f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float x = n.Next();
                float env = Attack(t, 0.08f) * (t > len - 0.35f ? (len - t) / 0.35f : 1f);
                b[i] = lp.Run(x - hp.Run(x)) * env * 0.6f;
            }
            for (int k = 0; k < 26; k++) Chirp(b, 0.05f + n.Unit() * (len - 0.2f), 0.015f + n.Unit() * 0.02f, 500f + n.Unit() * 900f, 1.6f, 0.15f + n.Unit() * 0.15f, 80f, true);
            return Normalize(b, 0.55f);
        }

        /// <summary>Cào cát / cào đất (0,9 giây): 3 nhát sột sạt.</summary>
        private static float[] Rake()
        {
            const float len = 0.9f;
            float[] b = Buf(len);
            var n = new Noise(293u);
            for (int k = 0; k < 3; k++)
            {
                var hp = new OnePole(900f);
                var lp = new OnePole(5200f);
                float s = k * 0.28f, dur = 0.2f;
                int i0 = N(s);
                for (int i = 0; i < N(dur); i++)
                {
                    float t = T(i), u = t / dur;
                    float x = n.Next();
                    Put(b, i0 + i, lp.Run(x - hp.Run(x)) * (float)Math.Sin(Math.PI * u) * (0.8f + 0.2f * (float)Math.Sin(TwoPi * 60.0 * t)), true);
                }
            }
            return Normalize(b, 0.55f);
        }

        /// <summary>Hạt nảy mầm / cây lớn thêm (0,5 giây): tiếng "bụp" nhỏ trong trẻo cao dần.</summary>
        private static float[] Sprout()
        {
            const float len = 0.5f;
            float[] b = Buf(len);
            Chirp(b, 0f, 0.09f, 520f, 2.1f, 0.6f, 40f, true);
            Chirp(b, 0.12f, 0.12f, 900f, 1.6f, 0.4f, 30f, true);
            return Normalize(b, 0.5f);
        }

        // ------------------------------------------------------------------ tiếng lặp

        public static float[] Loop(LoopId id)
        {
            switch (id)
            {
                case LoopId.Wind: return Wind();
                case LoopId.Pond: return Pond();
                case LoopId.Bath: return Bath();
                case LoopId.Sleep: return SleepBreath();
                case LoopId.Crickets: return Crickets();
                case LoopId.Rain: return Rain();
                case LoopId.Stream: return Stream();
                case LoopId.Leaves: return Leaves();
                default: return Purr();
            }
        }

        /// <summary>
        /// Gió nhẹ + lá cỏ xào xạc (12 giây): nhiễu lọc thấp, độ đục + độ to trôi chậm theo chu kỳ khít 12 giây;
        /// thêm những đợt lá xào xạc (nhiễu cao, có lúc ngắt quãng như lá chạm nhau). Nối vòng bằng trộn mờ 1 giây.
        /// </summary>
        private static float[] Wind()
        {
            const float len = 12f, fade = 1f;
            float[] b = Buf(len + fade);
            var n = new Noise(229u);
            var lp = new OnePole(500f);
            var lp2 = new OnePole(500f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                double lfo1 = Math.Sin(TwoPi * t / len), lfo2 = Math.Sin(TwoPi * 2.0 * t / len + 1.3);
                lp.SetCutoff(420f + 260f * (float)lfo1 + 120f * (float)lfo2);
                lp2.SetCutoff(700f);
                float gust = 0.55f + 0.25f * (float)lfo2 + 0.2f * (float)Math.Sin(TwoPi * 3.0 * t / len);
                b[i] = lp2.Run(lp.Run(n.Next())) * gust * 2.2f;
            }
            var r = new Noise(233u);
            for (int k = 0; k < 14; k++)   // lá xào xạc
            {
                float s = r.Unit() * len, dur = 0.35f + r.Unit() * 0.8f, amp = 0.08f + r.Unit() * 0.12f;
                var hp = new OnePole(2600f);
                var lp3 = new OnePole(7000f);
                int i0 = N(s);
                for (int i = 0; i < N(dur); i++)
                {
                    float t = T(i), u = t / dur;
                    float x = r.Next();
                    float crackle = (r.Unit() < 0.7f) ? 1f : 0.2f;   // ngắt quãng: lá chạm nhau
                    Put(b, i0 + i, lp3.Run(x - hp.Run(x)) * crackle * amp * (float)Math.Sin(Math.PI * u), true);
                }
            }
            return Normalize(SeamFade(b, N(len), N(fade)), 0.55f);
        }

        /// <summary>
        /// Lá cây xào xạc (8 giây, 16/12): rất nhiều tiếng lá chạm nhau lách tách (nhiễu cao, ngắt quãng) chồng lên nhau thành từng đợt
        /// dày thưa trôi chậm, nền rì rào nhẹ. Vườn chỉnh độ to theo gió + đợt gió lùa + gần cây (WindGusts.RustleVolume).
        /// </summary>
        private static float[] Leaves()
        {
            const float len = 8f, fade = 0.8f;
            float[] b = Buf(len + fade);
            var n = new Noise(271u);
            var hp = new OnePole(1800f);
            var lp = new OnePole(6500f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float x = n.Next();
                float swell = 0.55f + 0.3f * (float)Math.Sin(TwoPi * t / len) + 0.15f * (float)Math.Sin(TwoPi * 3.0 * t / len + 0.9);
                b[i] = lp.Run(x - hp.Run(x)) * swell * 0.18f;
            }
            var r = new Noise(277u);
            for (int k = 0; k < 90; k++)   // cụm lá xô nhau
            {
                float s = r.Unit() * len, dur = 0.12f + r.Unit() * 0.45f, amp = 0.1f + r.Unit() * 0.22f;
                var h2 = new OnePole(2200f + r.Unit() * 2200f);
                var l2 = new OnePole(8000f);
                int i0 = N(s);
                float gate = 1f;
                for (int i = 0; i < N(dur); i++)
                {
                    float u = T(i) / dur;
                    if (i % 90 == 0) gate = r.Unit() < 0.65f ? 1f : 0.15f;   // lách tách: lá chạm rồi rời
                    float x = r.Next();
                    Put(b, i0 + i, l2.Run(x - h2.Run(x)) * gate * amp * (float)Math.Sin(Math.PI * u), true);
                }
            }
            return Normalize(SeamFade(b, N(len), N(fade)), 0.5f);
        }

        /// <summary>Mưa (6 giây, Phase 13.3): tiếng rào rào đều + giọt mưa rơi lộp độp lách tách.</summary>
        private static float[] Rain()
        {
            const float len = 6f, fade = 0.8f;
            float[] b = Buf(len + fade);
            var n = new Noise(251u);
            var lp = new OnePole(5200f);
            var low = new OnePole(900f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float x = n.Next();
                float hiss = lp.Run(x - low.Run(x));   // bỏ phần trầm: rào rào trong trẻo
                b[i] = hiss * (0.85f + 0.15f * (float)Math.Sin(TwoPi * t / 3.0)) * 0.9f;
            }
            var r = new Noise(257u);
            for (int k = 0; k < 160; k++)   // giọt mưa rơi trên lá, trên mái chòi
            {
                float s = r.Unit() * len, dur = 0.01f + r.Unit() * 0.025f, amp = 0.15f + r.Unit() * 0.35f;
                var hp = new OnePole(1500f + r.Unit() * 2500f);
                int i0 = N(s);
                for (int i = 0; i < N(dur); i++)
                {
                    float u = T(i) / dur;
                    float y = r.Next();
                    Put(b, i0 + i, (y - hp.Run(y)) * amp * (1f - u) * (1f - u), true);
                }
            }
            return Normalize(SeamFade(b, N(len), N(fade)), 0.5f);
        }

        /// <summary>Nước hồ (6 giây): tiếng óc ách thấp + bọt nước lách tách.</summary>
        private static float[] Pond()
        {
            const float len = 6f, fade = 0.8f;
            float[] b = Buf(len + fade);
            var n = new Noise(239u);
            var lp = new OnePole(300f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                b[i] = lp.Run(n.Next()) * (0.6f + 0.4f * (float)Math.Sin(TwoPi * t / 2.0)) * 1.6f;
            }
            for (int k = 0; k < 40; k++) Chirp(b, n.Unit() * len, 0.025f + n.Unit() * 0.02f, 300f + n.Unit() * 600f, 1.8f, 0.12f + n.Unit() * 0.1f, 90f, true);
            return Normalize(SeamFade(b, N(len), N(fade)), 0.5f);
        }

        /// <summary>
        /// Suối róc rách + thác nhỏ đổ (8 giây, 16/12): tiếng nước đổ xào xạc (nhiễu dải giữa, to nhỏ trôi chậm) + ùng ục trầm
        /// + rất nhiều tiếng "bóc" nhỏ cao dần (bọt nước vỡ, nước vấp đá). Nối vòng bằng trộn mờ.
        /// </summary>
        private static float[] Stream()
        {
            const float len = 8f, fade = 0.8f;
            float[] b = Buf(len + fade);
            var n = new Noise(263u);
            var hp = new OnePole(420f);
            var lp = new OnePole(2600f);
            var low = new OnePole(220f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float x = n.Next();
                float rush = lp.Run(x - hp.Run(x)) * (0.75f + 0.25f * (float)Math.Sin(TwoPi * t / 4.0) * (float)Math.Sin(TwoPi * t / 1.6 + 0.7));
                float gurgle = low.Run(n.Next()) * (0.7f + 0.3f * (float)Math.Sin(TwoPi * t / 2.0 + 1.3));
                b[i] = rush * 0.55f + gurgle * 1.5f;
            }
            for (int k = 0; k < 120; k++)
                Chirp(b, n.Unit() * len, 0.018f + n.Unit() * 0.035f, 520f + n.Unit() * 1300f, 1.4f + n.Unit() * 0.8f, 0.06f + n.Unit() * 0.12f, 70f + n.Unit() * 60f, true);
            return Normalize(SeamFade(b, N(len), N(fade)), 0.5f);
        }

        /// <summary>Đang tắm (2,4 giây): té nước nhỏ + bọt sủi.</summary>
        private static float[] Bath()
        {
            const float len = 2.4f;
            float[] b = Buf(len);
            var n = new Noise(241u);
            for (int k = 0; k < 4; k++)
            {
                float s = k * 0.6f + n.Unit() * 0.2f, dur = 0.15f + n.Unit() * 0.15f;
                var hp = new OnePole(500f);
                var lp = new OnePole(2200f);
                int i0 = N(s);
                for (int i = 0; i < N(dur); i++)
                {
                    float t = T(i);
                    float x = n.Next();
                    Put(b, i0 + i, lp.Run(x - hp.Run(x)) * Attack(t, 0.004f) * Exp(t, 14f) * 0.9f, true);
                }
            }
            for (int k = 0; k < 12; k++) Chirp(b, n.Unit() * len, 0.03f, 400f + n.Unit() * 800f, 1.7f, 0.25f, 70f, true);
            return Normalize(b, 0.65f);
        }

        /// <summary>Thở khi ngủ (4 giây): hít vào sột nhẹ, thở ra dài kèm tiếng "khò" rất trầm.</summary>
        private static float[] SleepBreath()
        {
            const float len = 4f;
            float[] b = Buf(len);
            var n = new Noise(251u);
            var lpIn = new OnePole(550f);
            var lpOut = new OnePole(380f);
            var snore = new Sine(105f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float x = n.Next();
                float inhale = t < 1.5f ? (float)Math.Sin(Math.PI * t / 1.5f) : 0f;
                float exhale = t >= 1.7f && t < 3.9f ? (float)Math.Sin(Math.PI * (t - 1.7f) / 2.2f) : 0f;
                float zz = snore.Next() * (0.6f + 0.4f * (float)Math.Sin(TwoPi * 30.0 * t));
                b[i] = lpIn.Run(x) * inhale * 1.3f + (lpOut.Run(x) * 1.1f + zz * 0.12f) * exhale;
            }
            return Normalize(b, 0.5f);
        }

        /// <summary>
        /// Dế kêu ban đêm (6 giây, Phase 10.1): 3 chú dế xa gần khác nhau, mỗi tiếng "rích" = 3–4 nhịp rung rất nhanh ở 4–5 kHz,
        /// lặp đều (0,5 / 0,6 / 0,75 giây — chia hết 6 giây), thỉnh thoảng nghỉ 1 nhịp cho tự nhiên; thêm nền dế xa rỉ rả rất nhỏ.
        /// Nhịp nào tràn qua cuối thì quấn về đầu, nền là sóng tuần hoàn khít 6 giây => nối vòng liền mạch.
        /// </summary>
        private static float[] Crickets()
        {
            const float len = 6f;
            float[] b = Buf(len);
            var n = new Noise(263u);
            float[] freq = { 4300f, 4750f, 5150f };
            float[] gain = { 0.55f, 0.35f, 0.22f };
            float[] period = { 0.5f, 0.6f, 0.75f };
            for (int c = 0; c < freq.Length; c++)
            {
                int count = (int)Math.Round(len / period[c]);
                float offset = n.Unit() * period[c];
                for (int k = 0; k < count; k++)
                {
                    if (n.Unit() < 0.12f) continue;   // nghỉ 1 nhịp
                    float start = offset + k * period[c] + (n.Unit() - 0.5f) * 0.04f;
                    int pulses = n.Unit() < 0.3f ? 4 : 3;
                    float f = freq[c] * (1f + (n.Unit() - 0.5f) * 0.01f);
                    for (int p = 0; p < pulses; p++) Pulse(b, start + p * 0.032f, 0.02f, f, gain[c]);
                }
            }
            var bedA = new Sine(3600f);   // 3.600 Hz × 6 giây = 21.600 chu kỳ: khít vòng
            var bedB = new Sine(3900f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float am = 0.5f + 0.5f * (float)Math.Sin(TwoPi * 40.0 * t);   // rỉ rả 40 nhịp / giây
                float swell = 0.6f + 0.4f * (float)Math.Sin(TwoPi * t / len);
                b[i] += (bedA.Next() + bedB.Next()) * 0.5f * am * am * swell * 0.05f;
            }
            return Normalize(b, 0.5f);
        }

        /// <summary>1 nhịp rung ngắn (bao sin²), quấn vòng khi tràn mảng.</summary>
        private static void Pulse(float[] b, float start, float seconds, float freq, float gain)
        {
            int s = N(start), count = N(seconds);
            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float env = (float)Math.Sin(Math.PI * u);
                Put(b, s + i, (float)Math.Sin(TwoPi * freq * T(i)) * env * env * gain, true);
            }
        }

        // ------------------------------------------------------------------ tiếng mèo (Phase 27 mốc 4)

        /// <summary>"Meo": mở miệng dần ("m" → "e" → "a"), cao lên rồi trầm xuống, khép tròn môi lúc cuối ("ao").</summary>
        private static float[] CatMeow(int v) => Cat(0.56f, new[] { 560f, 690f, 730f, 650f, 520f }, new[] { 0f, 0.7f, 1f, 0.8f, 0.2f },
                                                 new[] { 0f, 0f, 0.1f, 0.5f, 0.9f }, 0.12f, 0f, 0f, 301u, variant: v);

        /// <summary>"Meo?" đòi / nhắc: cuối câu vút lên, miệng vẫn mở.</summary>
        private static float[] CatMeowAsk(int v) => Cat(0.6f, new[] { 520f, 600f, 590f, 720f, 900f }, new[] { 0f, 0.6f, 0.85f, 0.9f, 0.65f },
                                                    new[] { 0f, 0f, 0f, 0.1f, 0.15f }, 0.12f, 0f, 0f, 307u, variant: v);

        /// <summary>"Mrrp!" vui: ngắn, bật lên.</summary>
        private static float[] CatChirp(int v) => Cat(0.22f, new[] { 600f, 880f, 1000f }, new[] { 0f, 0.8f, 0.35f },
                                                  new[] { 0f, 0f, 0.2f }, 0.06f, 0.35f, 30f, 311u, variant: v);

        /// <summary>"Brrrp" chào: rung lưỡi (biên độ phập phồng 28 lần / giây) rồi bật mở cuối tiếng.</summary>
        private static float[] CatTrill(int v) => Cat(0.46f, new[] { 540f, 600f, 700f, 820f }, new[] { 0.05f, 0.2f, 0.55f, 0.85f },
                                                  new[] { 0.2f, 0.1f, 0f, 0f }, 0.08f, 0.85f, 28f, 313u, trillUntil: 0.72f, variant: v);

        /// <summary>Kêu tủi: dài, xuống giọng, run run, nhiều hơi.</summary>
        private static float[] CatMewSad(int v) => Cat(0.78f, new[] { 760f, 820f, 720f, 600f, 500f }, new[] { 0f, 0.55f, 0.7f, 0.55f, 0.15f },
                                                   new[] { 0f, 0f, 0.2f, 0.55f, 0.85f }, 0.22f, 0f, 0f, 317u, vibrato: 0.035f, variant: v);

        /// <summary>Ngáp: há to, hơi thở nhiều, rít khẽ cao lúc đầu rồi tụt trầm.</summary>
        private static float[] CatYawn(int v) => Cat(1.0f, new[] { 520f, 440f, 380f, 320f, 270f }, new[] { 0.3f, 0.9f, 1f, 0.75f, 0.2f },
                                                 new[] { 0f, 0f, 0.2f, 0.6f, 0.85f }, 0.45f, 0f, 0f, 331u, gain: 0.8f, variant: v);

        /// <summary>"Mrr" dễ chịu: trầm, miệng gần khép, rung nhẹ như gừ.</summary>
        private static float[] CatMrr(int v) => Cat(0.36f, new[] { 330f, 380f, 350f }, new[] { 0f, 0.3f, 0.1f },
                                                new[] { 0.3f, 0.2f, 0.4f }, 0.1f, 0.55f, 26f, 337u, variant: v);

        /// <summary>"Mi!" mèo con: ngắn, cao.</summary>
        private static float[] CatMew(int v) => Cat(0.24f, new[] { 820f, 960f, 900f }, new[] { 0f, 0.75f, 0.3f },
                                                new[] { 0f, 0f, 0.2f }, 0.08f, 0f, 0f, 347u, variant: v);

        /// <summary>Gừ cằn nhằn: trầm, miệng khép, rè (phập phồng 32 lần / giây + nhiều hơi).</summary>
        private static float[] CatGrumble(int v) => Cat(0.5f, new[] { 220f, 245f, 210f }, new[] { 0.05f, 0.35f, 0.1f },
                                                    new[] { 0.3f, 0.2f, 0.4f }, 0.3f, 0.7f, 32f, 349u, variant: v);

        /// <summary>
        /// Giọng mèo theo kiểu nguồn + bộ lọc: chuỗi xung thanh quản (họa âm giảm dần, cao độ theo `f0`) đi qua 3 khoang cộng hưởng
        /// (formant) đổi theo độ mở miệng `open` (0 = khép "m", 1 = há "a") và độ tròn môi `round` (1 = "o"), cộng chút hơi thở.
        /// Các mảng là điểm mốc rải đều từ đầu tới cuối tiếng (nội suy mượt). `rough` + `roughHz` = phập phồng (rung lưỡi / gừ).
        /// </summary>
        private static float[] Cat(float len, float[] f0, float[] open, float[] round, float breath, float rough, float roughHz, uint seed,
                                   float vibrato = 0.012f, float gain = 1f, float trillUntil = 1f, int variant = 0)
        {
            VaryVoice(variant, seed, ref len, f0, open);
            float[] b = Buf(len);
            var n = Seeded(seed, variant);
            var jitterLp = new OnePole(40f);
            float jit = 1f, shim = 1f;
            long cycle = 0;
            var drift = new OnePole(6f);
            var f1 = new Resonator();
            var f2 = new Resonator();
            var f3 = new Resonator();
            var f4 = new Resonator();
            var nasal = new Resonator();
            double ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i), u = t / len;
                float o = Keys(open, u), r = Keys(round, u);
                float wobble = 1f + vibrato * (float)Math.Sin(TwoPi * 5.5 * t) + drift.Run(n.Next()) * 0.04f;
                float f = Keys(f0, u) * wobble * jit;
                ph += TwoPi * f / Rate;
                long c = (long)(ph / TwoPi);
                if (c != cycle)   // 17/12: mỗi chu kỳ thanh quản lệch chút cao độ (jitter ~1%) + độ to (shimmer ~7%) như giọng thật
                {
                    cycle = c;
                    jit = 1f + (n.Unit() - 0.5f) * 0.022f;
                    shim = 1f + (n.Unit() - 0.5f) * 0.14f;
                }
                if (ph > TwoPi * 64) { ph -= TwoPi * 64; cycle -= 64; }
                // nguồn: họa âm tới 5 kHz, giảm ~1/k (như dây thanh; mở miệng to thì sáng hơn), cộng hơi thở phả theo nhịp thanh quản
                float tilt = 1.1f - 0.3f * o;
                float src = 0f;
                for (int k = 1; k <= 18 && k * f < 9000f; k++) src += (float)Math.Sin(k * ph) / (float)Math.Pow(k, tilt);
                float puff = 0.35f + 0.65f * (float)Math.Pow(0.5 + 0.5 * Math.Cos(ph), 2);
                float edge = 1f + 1.5f * (1f - Attack(t, 0.06f)) + 1.5f * Math.Max(0f, 1f - (len - t) / 0.08f);   // đầu / cuối tiếng nhiều hơi
                src = src * 0.35f * jitterLp.Run(shim) + n.Next() * breath * puff * edge;
                // khoang miệng: "m" (F1 thấp) → "a" (F1 cao), môi tròn kéo F2 xuống ("ao").
                // 17/12: cỡ khoang miệng mèo (ống ~6 cm, ngắn gần 3 lần người) => formant cao gần gấp đôi bản cũ (bản cũ cỡ người:
                // nghe như người giả tiếng mèo, đục); mỗi khoang đỉnh 0 dB + băng rộng hơn (khoang nhỏ tắt nhanh)
                float F1 = 650f + 850f * o - 200f * r;
                float F2 = 2100f + 500f * o - 650f * r;
                f1.Set(F1, 200f, true);
                f2.Set(F2, 260f, true);
                f3.Set(3700f + 400f * o, 380f, true);
                f4.Set(5000f, 500f, true);
                nasal.Set(420f, 120f, true);
                float mouth = f1.Run(src) + f2.Run(src) * 0.55f + f3.Run(src) * 0.3f + f4.Run(src) * 0.15f;
                float hum = nasal.Run(src) * 0.8f;
                float v = mouth * (0.2f + 0.8f * o) + hum * (1f - o);
                if (rough > 0f && u < trillUntil) v *= 1f - rough * (0.5f + 0.5f * (float)Math.Sin(TwoPi * roughHz * t));
                float env = Attack(t, 0.025f) * Math.Min(1f, (len - t) / 0.06f);
                b[i] = v * env;
            }
            return Normalize(b, 0.8f * gain);
        }

        /// <summary>Nội suy mượt giữa các điểm mốc rải đều trên 0..1.</summary>
        private static float Keys(float[] k, float u)
        {
            if (k.Length == 1) return k[0];
            float x = Clamp01(u) * (k.Length - 1);
            int i = Math.Min(k.Length - 2, (int)x);
            float w = x - i;
            w = w * w * (3f - 2f * w);
            return k[i] + (k[i + 1] - k[i]) * w;
        }

        /// <summary>Khoang cộng hưởng 2 cực (lọc băng hẹp quanh `freq`, rộng `bw` Hz), đổi tần số được từng mẫu.</summary>
        private struct Resonator
        {
            private float _y1, _y2, _b1, _b2, _a0;

            /// <summary>`unity` = đỉnh cộng hưởng to đúng 1 ở mọi tần số (không thì khoang cao tần nhỏ hẳn đi).</summary>
            public void Set(float freq, float bw, bool unity = false)
            {
                double r = Math.Exp(-Math.PI * bw / Rate);
                double w = TwoPi * Math.Min(freq, Rate * 0.45f) / Rate;
                _b1 = (float)(2.0 * r * Math.Cos(w));
                _b2 = (float)(-r * r);
                _a0 = (float)(unity ? (1.0 - r) * Math.Sqrt(1.0 - 2.0 * r * Math.Cos(2.0 * w) + r * r) : 1.0 - r);
            }

            public float Run(float x)
            {
                float y = _a0 * x + _b1 * _y1 + _b2 * _y2;
                _y2 = _y1;
                _y1 = y;
                return y;
            }
        }

        /// <summary>
        /// Gừ gừ khi được vuốt ve (2,6 giây, vòng liền mạch). 17/12: 2 nhịp thở dài ngắn khác nhau (thở ra to ấm ~25 nhịp rung / giây,
        /// hít vào nhỏ hơn, nhiều hơi, ~23 nhịp / giây); từng nhịp rung lệch chút thời điểm + độ to (bản cũ đều như máy, 1,2 giây lặp).
        /// Mỗi nhịp = 1 cú bật thanh quản: nhiễu trầm vào nhanh tắt nhanh + vành rung ngực ~140 Hz + chút khoang mũi ~600 Hz.
        /// </summary>
        private static float[] Purr()
        {
            float[] seg = { 0.78f, 0.52f, 0.72f, 0.58f };   // thở ra, hít vào, thở ra, hít vào = 2,6 giây
            float len = 0f;
            foreach (float x in seg) len += x;
            float[] b = Buf(len);
            var n = new Noise(257u);
            float t = 0.004f;
            while (t < len - 0.002f)
            {
                int k = 0;
                float s0 = 0f;
                while (k < seg.Length - 1 && t >= s0 + seg[k]) s0 += seg[k++];
                bool exhale = k % 2 == 0;
                float half = (t - s0) / seg[k];
                float swell = (float)Math.Pow(Math.Sin(Math.PI * half), 0.7) * (exhale ? 1f : 0.55f);
                float amp = swell * (0.82f + 0.36f * n.Unit());
                PurrPulse(b, n, t, amp, exhale);
                t += 1f / (exhale ? 25.5f : 23.2f) * (0.94f + 0.12f * n.Unit());
            }
            Muffle(b, 900f);   // gừ nghe qua lồng ngực: gần như không có tiếng xì cao
            return Normalize(b, 0.6f);
        }

        private static void PurrPulse(float[] b, Noise n, float start, float amp, bool exhale)
        {
            if (amp < 0.01f) return;
            var lp = new OnePole(exhale ? 380f : 520f);
            var chest = new Resonator();
            chest.Set(130f + 20f * n.Unit(), 60f);
            var nose = new Resonator();
            nose.Set(560f + 120f * n.Unit(), 220f);
            int s = N(start), len = N(0.034f);
            for (int i = 0; i < len; i++)
            {
                float t = T(i);
                float x = n.Next();
                float env = Attack(t, 0.003f) * Exp(t, exhale ? 95f : 120f);
                float v = lp.Run(x) * 2.4f + chest.Run(x) * 9f + nose.Run(x) * (exhale ? 2.5f : 4f);
                Put(b, s + i, v * env * amp, true);
            }
        }

        // ------------------------------------------------------------------ nhạc nền

        public static float[] Music(MusicId id) => id == MusicId.Battle ? BattleMusic() : id == MusicId.Walk ? WalkMusic() : GardenMusic();

        /// <summary>Độ dài 1 vòng nhạc (giây): 8 ô nhịp 4/4.</summary>
        public static float MusicSeconds(MusicId id) => 32f * 60f / (id == MusicId.Battle ? 128f : id == MusicId.Walk ? 72f : 90f);

        /// <summary>
        /// Nhạc vườn: êm, vui, 90 nhịp/phút, Đô trưởng (C – Am – F – G...). Mộc cầm chơi giai điệu, đệm nền mềm,
        /// bè trầm nhẹ, tiếng lắc + gõ gỗ rất nhỏ. 8 ô nhịp, vòng liền mạch.
        /// </summary>
        private static float[] GardenMusic()
        {
            const float bpm = 90f;
            float beat = 60f / bpm;
            float[] b = Buf(MusicSeconds(MusicId.Garden));
            // hợp âm theo ô nhịp: (nhịp bắt đầu, số nhịp, các nốt đệm, nốt trầm)
            var chords = new (float at, float len, float[] pad, float bass)[]
            {
                (0, 4, new[] { 60f, 64f, 67f }, 48f), (4, 4, new[] { 57f, 60f, 64f }, 45f),
                (8, 4, new[] { 57f, 60f, 65f }, 41f), (12, 4, new[] { 59f, 62f, 67f }, 43f),
                (16, 4, new[] { 60f, 64f, 67f }, 48f), (20, 4, new[] { 57f, 60f, 64f }, 45f),
                (24, 2, new[] { 57f, 60f, 65f }, 41f), (26, 2, new[] { 59f, 62f, 67f }, 43f),
                (28, 4, new[] { 60f, 64f, 67f }, 48f),
            };
            foreach (var c in chords)
            {
                Pad(b, c.at * beat, c.pad, c.len * beat, 0.055f, true, 0.35f, 0.7f);
                Bass(b, c.at * beat, Midi(c.bass), beat * 1.6f, 0.2f, 3f, true);
                if (c.len >= 4) Bass(b, (c.at + 2) * beat, Midi(c.bass + 7), beat * 1.6f, 0.15f, 3f, true);
            }
            var melody = new (float at, float midi, float len)[]
            {
                (0, 76, 1), (1, 79, 0.5f), (1.5f, 81, 0.5f), (2, 79, 1), (3, 76, 0.5f), (3.5f, 74, 0.5f),
                (4, 72, 1), (5, 76, 0.5f), (5.5f, 74, 0.5f), (6, 72, 1), (7, 69, 1),
                (8, 69, 0.5f), (8.5f, 72, 0.5f), (9, 74, 1), (10, 77, 1), (11, 76, 0.5f), (11.5f, 74, 0.5f),
                (12, 74, 1.5f), (13.5f, 71, 0.5f), (14, 67, 1),
                (16, 76, 1), (17, 79, 0.5f), (17.5f, 81, 0.5f), (18, 84, 1), (19, 81, 0.5f), (19.5f, 79, 0.5f),
                (20, 76, 1), (21, 74, 0.5f), (21.5f, 72, 0.5f), (22, 74, 1), (23, 76, 1),
                (24, 77, 1), (25, 76, 0.5f), (25.5f, 74, 0.5f), (26, 74, 1), (27, 71, 1),
                (28, 72, 2),
            };
            foreach (var m in melody) Mallet(b, m.at * beat, Midi(m.midi), 0.24f, 3.2f / Math.Max(0.5f, m.len), true);
            for (int k = 0; k < 64; k++)   // tiếng lắc mỗi nửa nhịp + gõ gỗ ở nhịp 2 và 4
            {
                Shaker(b, k * beat * 0.5f, k % 2 == 0 ? 0.05f : 0.03f, (uint)(300 + k), true);
                if (k % 4 == 2) Wood(b, k * beat * 0.5f, 0.07f, true);
            }
            return Normalize(b, 0.7f);
        }

        /// <summary>
        /// Nhạc đi dạo: chậm, thư thả, 72 nhịp/phút, Đô trưởng mềm (Fmaj7 – Em7 – Dm7 – Cmaj7, lặp, kết Dm7/G – C).
        /// Đệm dài vào chậm ra chậm, trầm 1 nốt mỗi ô, giai điệu ngũ cung thưa, lắc rất nhẹ. 8 ô nhịp, vòng liền mạch.
        /// </summary>
        private static float[] WalkMusic()
        {
            const float bpm = 72f;
            float beat = 60f / bpm;
            float[] b = Buf(MusicSeconds(MusicId.Walk));
            var chords = new (float at, float len, float[] pad, float bass)[]
            {
                (0, 4, new[] { 57f, 60f, 64f }, 41f), (4, 4, new[] { 55f, 59f, 62f }, 40f),
                (8, 4, new[] { 57f, 60f, 65f }, 38f), (12, 4, new[] { 55f, 59f, 64f }, 48f),
                (16, 4, new[] { 57f, 60f, 64f }, 41f), (20, 4, new[] { 55f, 59f, 62f }, 40f),
                (24, 2, new[] { 57f, 60f, 65f }, 38f), (26, 2, new[] { 55f, 59f, 62f }, 43f),
                (28, 4, new[] { 55f, 59f, 64f }, 48f),
            };
            foreach (var c in chords)
            {
                Pad(b, c.at * beat, c.pad, c.len * beat, 0.045f, true, 1.2f, 1.5f);
                Bass(b, c.at * beat, Midi(c.bass), beat * 2.5f, 0.14f, 1.2f, true);
            }
            var melody = new (float at, float midi, float len)[]
            {
                (1, 76, 1.5f), (2.5f, 74, 0.5f), (3, 72, 1), (5, 71, 1), (6, 67, 2),
                (9, 69, 1), (10, 72, 1), (11, 74, 1), (12, 76, 3),
                (17, 79, 1), (18, 76, 0.5f), (18.5f, 74, 0.5f), (19, 72, 1), (21, 71, 1), (22, 74, 2),
                (24.5f, 72, 0.5f), (25, 69, 1), (26, 71, 1), (27, 74, 1), (28, 72, 3),
            };
            foreach (var m in melody) Mallet(b, m.at * beat, Midi(m.midi), 0.17f, 2.2f / Math.Max(0.5f, m.len), true);
            for (int k = 0; k < 32; k++)   // lắc rất nhẹ mỗi nhịp, như tiếng lá
                Shaker(b, k * beat, k % 2 == 0 ? 0.022f : 0.014f, (uint)(700 + k), true);
            return Normalize(b, 0.6f);
        }

        /// <summary>
        /// Nhạc trận: dồn dập, 128 nhịp/phút, La thứ (Am – F – C – G – Am – F – E – E). Trống (kick / snare / hi-hat),
        /// bè trầm móc 1/8, rải hợp âm 1/16, dằn hợp âm đầu mỗi ô. 8 ô nhịp, vòng liền mạch.
        /// </summary>
        private static float[] BattleMusic()
        {
            const float bpm = 128f;
            float beat = 60f / bpm;
            float[] b = Buf(MusicSeconds(MusicId.Battle));
            float[] roots = { 45f, 41f, 48f, 43f, 45f, 41f, 40f, 40f };
            float[][] tones =
            {
                new[] { 69f, 72f, 76f, 81f }, new[] { 65f, 69f, 72f, 77f }, new[] { 72f, 76f, 79f, 84f }, new[] { 67f, 71f, 74f, 79f },
                new[] { 69f, 72f, 76f, 81f }, new[] { 65f, 69f, 72f, 77f }, new[] { 68f, 71f, 76f, 80f }, new[] { 68f, 71f, 76f, 83f },
            };
            int[] bassPattern = { 0, 0, 12, 0, 0, 0, 7, 12 };
            for (int bar = 0; bar < 8; bar++)
            {
                float bar0 = bar * 4f * beat;
                for (int e = 0; e < 8; e++)
                    Saw(b, bar0 + e * beat * 0.5f, Midi(roots[bar] + bassPattern[e]), beat * 0.45f, 0.14f, 9f, true);
                for (int s = 0; s < 16; s++)   // rải hợp âm 1/16
                    Square(b, bar0 + s * beat * 0.25f, Midi(tones[bar][s % 4]), beat * 0.22f, s % 4 == 0 ? 0.05f : 0.035f, 14f, true);
                Pad(b, bar0, new[] { tones[bar][0] - 12f, tones[bar][1] - 12f, tones[bar][2] - 12f }, beat * 1.2f, 0.05f, true, 0.01f, 0.25f);
                for (int q = 0; q < 4; q++)
                {
                    float at = bar0 + q * beat;
                    if (q == 0 || q == 2) Kick(b, at, 0.5f, true);
                    if (q == 2) Kick(b, at + beat * 0.5f, 0.35f, true);
                    if (q == 1 || q == 3) Snare(b, at, 0.32f, (uint)(400 + bar * 4 + q), true);
                    Hat(b, at, 0.09f, (uint)(500 + bar * 8 + q * 2), true);
                    Hat(b, at + beat * 0.5f, 0.06f, (uint)(501 + bar * 8 + q * 2), true);
                }
            }
            return Normalize(b, 0.72f);
        }

        // ------------------------------------------------------------------ nhạc cụ (ghi vào mảng, wrap = vòng lại đầu bài)

        /// <summary>Mộc cầm: âm gốc + họa âm ×3,93 / ×9,2 tắt nhanh hơn.</summary>
        private static void Mallet(float[] b, float start, float freq, float gain, float decay, bool wrap)
        {
            int s = N(start), n = N(Math.Min(3f, 6f / decay));
            var p1 = new Sine(freq);
            var p2 = new Sine(freq * 3.93f);
            var p3 = new Sine(freq * 9.2f);
            for (int i = 0; i < n; i++)
            {
                float t = T(i);
                float env = Attack(t, 0.003f);
                float v = p1.Next() * Exp(t, decay) + 0.28f * p2.Next() * Exp(t, decay * 3f) + 0.08f * p3.Next() * Exp(t, decay * 7f);
                Put(b, s + i, v * env * gain, wrap);
            }
        }

        /// <summary>Đệm nền: mỗi nốt 2 giọng lệch nhẹ (dày, ấm), vào chậm `attack` giây, ngân thêm `release` giây.</summary>
        private static void Pad(float[] b, float start, float[] midis, float seconds, float gain, bool wrap, float attack, float release)
        {
            int s = N(start), n = N(seconds + release);
            foreach (float m in midis)
            {
                float f = Midi(m);
                var a = new Sine(f * 0.997f);
                var c = new Sine(f * 1.003f);
                var o = new Sine(f * 2f);
                for (int i = 0; i < n; i++)
                {
                    float t = T(i);
                    float env = Math.Min(1f, t / Math.Max(0.001f, attack)) * (t <= seconds ? 1f : Math.Max(0f, 1f - (t - seconds) / Math.Max(0.001f, release)));
                    Put(b, s + i, (a.Next() + c.Next() + 0.3f * o.Next()) * env * gain, wrap);
                }
            }
        }

        private static void Bass(float[] b, float start, float freq, float seconds, float gain, float decay, bool wrap)
        {
            int s = N(start), n = N(seconds);
            var p1 = new Sine(freq);
            var p2 = new Sine(freq * 2f);
            for (int i = 0; i < n; i++)
            {
                float t = T(i);
                float env = Attack(t, 0.01f) * Exp(t, decay) * Math.Min(1f, (seconds - t) / 0.05f);
                Put(b, s + i, (p1.Next() + 0.2f * p2.Next()) * env * gain, wrap);
            }
        }

        /// <summary>Răng cưa êm (6 họa âm): bè trầm trận đấu.</summary>
        private static void Saw(float[] b, float start, float freq, float seconds, float gain, float decay, bool wrap)
        {
            int s = N(start), n = N(seconds);
            var h = new Sine[6];
            for (int k = 0; k < h.Length; k++) h[k] = new Sine(freq * (k + 1));
            for (int i = 0; i < n; i++)
            {
                float t = T(i);
                float v = 0f;
                for (int k = 0; k < h.Length; k++) v += h[k].Next() / (k + 1);
                Put(b, s + i, v * Attack(t, 0.004f) * Exp(t, decay) * Math.Min(1f, (seconds - t) / 0.02f) * gain, wrap);
            }
        }

        /// <summary>Vuông êm (họa âm lẻ 1 / 3 / 5): rải hợp âm.</summary>
        private static void Square(float[] b, float start, float freq, float seconds, float gain, float decay, bool wrap)
        {
            int s = N(start), n = N(seconds);
            var p1 = new Sine(freq);
            var p3 = new Sine(freq * 3f);
            var p5 = new Sine(freq * 5f);
            for (int i = 0; i < n; i++)
            {
                float t = T(i);
                float v = p1.Next() + p3.Next() / 3f + p5.Next() / 5f;
                Put(b, s + i, v * Attack(t, 0.002f) * Exp(t, decay) * Math.Min(1f, (seconds - t) / 0.01f) * gain, wrap);
            }
        }

        private static void Kick(float[] b, float start, float gain, bool wrap)
        {
            int s = N(start);
            double ph = 0;
            for (int i = 0; i < N(0.25f); i++)
            {
                float t = T(i);
                double f = 45.0 + 75.0 * Math.Exp(-t * 30.0);
                ph += TwoPi * f / Rate;
                Put(b, s + i, (float)Math.Sin(ph) * Exp(t, 12f) * gain, wrap);
            }
        }

        private static void Snare(float[] b, float start, float gain, uint seed, bool wrap)
        {
            int s = N(start);
            var n = new Noise(seed);
            var hp = new OnePole(1200f);
            var tone = new Sine(190f);
            for (int i = 0; i < N(0.2f); i++)
            {
                float t = T(i);
                float x = n.Next();
                Put(b, s + i, ((x - hp.Run(x)) * Exp(t, 18f) + tone.Next() * Exp(t, 25f) * 0.5f) * gain, wrap);
            }
        }

        private static void Hat(float[] b, float start, float gain, uint seed, bool wrap)
        {
            int s = N(start);
            var n = new Noise(seed);
            var hp = new OnePole(6000f);
            for (int i = 0; i < N(0.05f); i++)
            {
                float x = n.Next();
                Put(b, s + i, (x - hp.Run(x)) * Exp(T(i), 60f) * gain, wrap);
            }
        }

        private static void Shaker(float[] b, float start, float gain, uint seed, bool wrap)
        {
            int s = N(start);
            var n = new Noise(seed);
            var hp = new OnePole(3500f);
            var lp = new OnePole(9000f);
            for (int i = 0; i < N(0.08f); i++)
            {
                float t = T(i);
                float x = n.Next();
                Put(b, s + i, lp.Run(x - hp.Run(x)) * Attack(t, 0.012f) * Exp(t, 30f) * gain, wrap);
            }
        }

        private static void Wood(float[] b, float start, float gain, bool wrap)
        {
            int s = N(start);
            var p = new Sine(820f);
            var q = new Sine(1640f * 1.01f);
            for (int i = 0; i < N(0.08f); i++)
            {
                float t = T(i);
                Put(b, s + i, (p.Next() + 0.4f * q.Next()) * Exp(t, 55f) * gain, wrap);
            }
        }

        /// <summary>Các tiếng chuông (âm gốc + họa âm ×2,76 như chuông thật) theo midi + lúc bắt đầu.</summary>
        private static float[] Bells(float[] midis, float[] starts, float seconds, float decay, float gain)
        {
            float[] b = Buf(seconds);
            for (int k = 0; k < midis.Length; k++)
            {
                float f = Midi(midis[k]);
                var p1 = new Sine(f);
                var p2 = new Sine(f * 2.76f);
                int s = N(starts[k]);
                for (int i = 0; s + i < b.Length; i++)
                {
                    float t = T(i);
                    b[s + i] += (p1.Next() * Exp(t, decay) + 0.3f * p2.Next() * Exp(t, decay * 2.2f)) * Attack(t, 0.002f) * gain;
                }
            }
            return b;
        }

        /// <summary>Nốt ngắn trượt cao độ (nhân `ratio` trong `seconds` giây), tắt theo `decay` (giọt nước, póc, bong bóng).</summary>
        private static void Chirp(float[] b, float start, float seconds, float f0, float ratio, float gain, float decay, bool wrap)
        {
            int s = N(start), n = N(seconds);
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = T(i), u = t / seconds;
                ph += TwoPi * f0 * Math.Pow(ratio, u) / Rate;
                Put(b, s + i, (float)Math.Sin(ph) * Attack(t, 0.002f) * Exp(t, decay) * gain, wrap);
            }
        }

        /// <summary>Nốt trượt tuyến tính f0 → f1, bao hình sin (lên rồi xuống); `h2` = độ to họa âm 2; `vibrato` Hz (0 = không).</summary>
        private static void Sweep(float[] b, float start, float seconds, float f0, float f1, float gain, float h2, bool wrap, float vibrato = 0f)
        {
            int s = N(start), n = N(seconds);
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = T(i), u = t / seconds;
                double f = f0 + (f1 - f0) * u;
                if (vibrato > 0f) f *= 1.0 + 0.03 * Math.Sin(TwoPi * vibrato * t);
                ph += TwoPi * f / Rate;
                float env = (float)Math.Sin(Math.PI * u);
                Put(b, s + i, (float)(Math.Sin(ph) + h2 * Math.Sin(2 * ph)) * env * gain, wrap);
            }
        }

        // ------------------------------------------------------------------ cơ bản

        /// <summary>Nhiễu trắng có seed (xorshift): cùng seed ra cùng chuỗi.</summary>
        private sealed class Noise
        {
            private uint _s;

            public Noise(uint seed) => _s = seed * 2654435761U | 1U;

            private uint NextU()
            {
                _s ^= _s << 13;
                _s ^= _s >> 17;
                _s ^= _s << 5;
                return _s;
            }

            /// <summary>-1..1</summary>
            public float Next() => (NextU() & 0xFFFFFF) / 8388608f - 1f;

            /// <summary>0..1</summary>
            public float Unit() => (NextU() & 0xFFFFFF) / 16777216f;
        }

        /// <summary>Bộ lọc thấp 1 cực (cao = x − thấp(x)).</summary>
        private struct OnePole
        {
            private float _y, _a;

            public OnePole(float cutoff)
            {
                _y = 0f;
                _a = Coef(cutoff);
            }

            public void SetCutoff(float cutoff) => _a = Coef(cutoff);

            public float Run(float x)
            {
                _y += _a * (x - _y);
                return _y;
            }

            private static float Coef(float fc) => 1f - (float)Math.Exp(-TwoPi * Math.Max(10f, Math.Min(fc, Rate * 0.45f)) / Rate);
        }

        /// <summary>Dao động sin tần số cố định bằng phép quay (nhanh, không gọi Math.Sin mỗi mẫu).</summary>
        private struct Sine
        {
            private double _c, _s;
            private readonly double _dc, _ds;

            public Sine(double freq)
            {
                double w = TwoPi * freq / Rate;
                _dc = Math.Cos(w);
                _ds = Math.Sin(w);
                _c = 1.0;
                _s = 0.0;
            }

            public float Next()
            {
                double s = _s, c = _c;
                _s = s * _dc + c * _ds;
                _c = c * _dc - s * _ds;
                return (float)s;
            }
        }

        public static float Midi(float m) => 440f * (float)Math.Pow(2.0, (m - 69.0) / 12.0);

        private static int N(float seconds) => Math.Max(0, (int)Math.Round(seconds * Rate));

        private static float T(int i) => i / (float)Rate;

        private static float[] Buf(float seconds) => new float[Math.Max(1, N(seconds))];

        private static float Attack(float t, float seconds) => t <= 0f ? 0f : Math.Min(1f, t / seconds);

        private static float Exp(float t, float decay) => t <= 0f ? (t == 0f ? 1f : 0f) : (float)Math.Exp(-t * decay);

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        private static void Put(float[] b, int index, float v, bool wrap)
        {
            if (wrap) b[((index % b.Length) + b.Length) % b.Length] += v;
            else if (index >= 0 && index < b.Length) b[index] += v;
        }

        /// <summary>Mảng dài len + fade mẫu → vòng dài len mẫu: trộn mờ đoạn thừa cuối vào đầu (nối liền mạch).</summary>
        private static float[] SeamFade(float[] b, int len, int fade)
        {
            var o = new float[len];
            Array.Copy(b, o, len);
            for (int i = 0; i < fade && len + i < b.Length; i++)
            {
                float k = i / (float)fade;
                o[i] = b[i] * k + b[len + i] * (1f - k);
            }
            return o;
        }

        /// <summary>Kéo đỉnh về `peak` (mọi tiếng to ngang nhau trước khi chỉnh âm lượng lúc phát).</summary>
        private static float[] Normalize(float[] b, float peak)
        {
            float max = 0f;
            foreach (float v in b) max = Math.Max(max, Math.Abs(v));
            if (max < 1e-6f) return b;
            float k = peak / max;
            for (int i = 0; i < b.Length; i++) b[i] *= k;
            return b;
        }
    }
}
