using System;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Nhu cầu đang được "nói" ra (Phase 24). Vườn không có thanh số nên mỗi nhu cầu thấp có cử chỉ + biểu tượng riêng.</summary>
    public enum NeedKind { None = 0, Hunger = 1, Sad = 2, Tired = 3, Dirty = 4, Happy = 5 }

    /// <summary>Bong bóng nghĩ trên đầu — mỗi nhu cầu 1 hình riêng (đói dùng bong bóng táo sẵn có lúc kêu).</summary>
    public enum NeedBubble { None = 0, BrokenHeart = 1, Moon = 2, Droplet = 3 }

    /// <summary>1 lần bé "nói" nhu cầu: diễn cử chỉ + (nếu có) hiện bong bóng.</summary>
    public struct NeedSignal
    {
        public NeedKind Need;
        public PetEmote Emote;
        public NeedBubble Bubble;

        /// <summary>Mức thiếu 0..1 (0 = vừa chạm ngưỡng, 1 = cạn sạch).</summary>
        public float Level;

        /// <summary>Đã thiếu nặng: bong bóng to + nhấp nháy, cử chỉ mạnh hơn.</summary>
        public bool Urgent;

        public bool IsNone => Need == NeedKind.None;
    }

    /// <summary>Dáng + hiệu ứng liên tục theo nhu cầu (View đọc mỗi frame).</summary>
    public struct NeedBody
    {
        /// <summary>Mức thiếu 0..1 của từng nhu cầu (0 = đủ).</summary>
        public float Hunger, Sad, Tired, Dirty;

        /// <summary>Vui (mọi nhu cầu đầy, tâm trạng cao) 0..1.</summary>
        public float Happy;

        /// <summary>Ủ rũ (buồn / kiệt sức), tung tăng (vui), lảo đảo (buồn ngủ), tai / đuôi cụp — 0..1.</summary>
        public float Slump, Bounce, Sway, Droop;

        /// <summary>Nhân tốc độ đi (buồn / mệt: lê bước; vui: nhanh nhẹn).</summary>
        public float GaitFactor;

        /// <summary>Buồn nặng: rơm rớm nước mắt.</summary>
        public bool Tears;

        /// <summary>Bẩn: vệt mùi hôi bốc lên.</summary>
        public bool Stink;

        /// <summary>Bẩn nặng: đi tới đâu in dấu chân bùn tới đó.</summary>
        public bool MudPrints;

        public static NeedBody Calm => new NeedBody { GaitFactor = 1f };
    }

    /// <summary>Ngưỡng + nhịp (chỉnh số ở đây).</summary>
    public sealed class NeedSignalConfig
    {
        /// <summary>Dưới các ngưỡng này thì bé bắt đầu "nói" (đói / buồn ngủ trùng ngưỡng của biểu cảm cũ).</summary>
        public float HungryBelowSatiety = 35f;
        public float SadBelowMood = 35f;
        public float TiredBelowEnergy = 30f;
        public float DirtyBelowHygiene = 40f;

        /// <summary>Mức thiếu từ đây trở lên là thiếu nặng.</summary>
        public float UrgentLevel = 0.55f;

        /// <summary>Lần đầu nói sau khi chạm ngưỡng.</summary>
        public float FirstDelaySeconds = 4f;

        /// <summary>Nhịp lặp: vừa chạm ngưỡng → thưa; cạn sạch → dày.</summary>
        public float SlowIntervalSeconds = 16f;
        public float FastIntervalSeconds = 6f;

        /// <summary>Giữa 2 lần nói (bất kỳ nhu cầu nào) cách nhau ít nhất bấy nhiêu giây, để không rối.</summary>
        public float MinGapSeconds = 3.5f;

        /// <summary>Đang ốm: nói thưa hơn (dấu hiệu ốm đã chiếm sân khấu).</summary>
        public float IllIntervalScale = 1.5f;

        public float IntervalJitter = 0.25f;

        /// <summary>Vui khi mọi nhu cầu từ đây trở lên...</summary>
        public float HappyAboveNeeds = 65f;

        /// <summary>...và tâm trạng từ đây trở lên.</summary>
        public float HappyAboveMood = 75f;

        /// <summary>Vui thì thỉnh thoảng ngân nga (nốt nhạc).</summary>
        public float HappyIntervalSeconds = 20f;
    }

    /// <summary>
    /// Bé tự "nói" nhu cầu bằng dáng + cử chỉ (C# thuần, Phase 24). Mỗi nhu cầu thấp có bộ dấu hiệu riêng, không lẫn nhau và không lẫn với ốm:
    /// <list type="bullet">
    /// <item>Đói: bụng sôi (cúi ngoái nhìn bụng, vạch sóng ở bụng) / liếm mép — cùng với nhìn chòi ăn + kêu + bong bóng táo sẵn có.</item>
    /// <item>Buồn: thở dài / ngồi bệt cúi gằm + bong bóng tim vỡ; đi lê, tai đuôi cụp; buồn nặng thì rơm rớm nước mắt.</item>
    /// <item>Mệt (năng lượng thấp): gà gật / nằm phịch + bong bóng mặt trăng; đi chậm, lảo đảo (cùng với mắt díp + ngáp sẵn có).</item>
    /// <item>Dơ: gãi sồn sột / lắc mình rũ bụi + bong bóng giọt nước; vệt mùi hôi; dơ nặng in dấu chân bùn (cùng với lông lấm lem + ruồi sẵn có).</item>
    /// </list>
    /// Càng thiếu càng nói dày. Đang ngủ / đang bận (ăn, tắm, được vuốt...) thì không nói. Đủ đầy + vui thì đi tung tăng.
    /// </summary>
    public sealed class PetNeedSignals
    {
        private static readonly PetEmote[] HungerEmotes = { PetEmote.Rumble, PetEmote.LickLips };
        private static readonly PetEmote[] SadEmotes = { PetEmote.Sigh, PetEmote.SadSit };
        private static readonly PetEmote[] TiredEmotes = { PetEmote.NodOff, PetEmote.Flop };
        private static readonly PetEmote[] DirtyEmotes = { PetEmote.Scratch, PetEmote.ShakeOff };

        private readonly NeedSignalConfig _cfg;
        private readonly IRandom _rng;
        private readonly float[] _timer = new float[6];
        private readonly bool[] _active = new bool[6];
        private readonly int[] _next = new int[6];
        private float _gap;

        public PetNeedSignals(NeedSignalConfig cfg, IRandom rng)
        {
            _cfg = cfg ?? throw new ArgumentNullException(nameof(cfg));
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            Body = NeedBody.Calm;
        }

        public NeedBody Body { get; private set; }

        /// <summary>Bộ cử chỉ của 1 nhu cầu (để View / test biết, không trùng giữa các nhu cầu).</summary>
        public static PetEmote[] EmotesOf(NeedKind need)
        {
            switch (need)
            {
                case NeedKind.Hunger: return (PetEmote[])HungerEmotes.Clone();
                case NeedKind.Sad: return (PetEmote[])SadEmotes.Clone();
                case NeedKind.Tired: return (PetEmote[])TiredEmotes.Clone();
                case NeedKind.Dirty: return (PetEmote[])DirtyEmotes.Clone();
                default: return Array.Empty<PetEmote>();
            }
        }

        public static NeedBubble BubbleOf(NeedKind need)
        {
            switch (need)
            {
                case NeedKind.Sad: return NeedBubble.BrokenHeart;
                case NeedKind.Tired: return NeedBubble.Moon;
                case NeedKind.Dirty: return NeedBubble.Droplet;
                default: return NeedBubble.None;
            }
        }

        /// <summary>Mức thiếu 0..1: 0 = từ ngưỡng trở lên, 1 = bằng 0.</summary>
        public static float Lack(float value, float threshold) =>
            threshold <= 0f || value >= threshold ? 0f : Clamp01((threshold - value) / threshold);

        /// <param name="needs">Nhu cầu hiện tại (null = thú đã mất).</param>
        /// <param name="sleeping">Đang ngủ: không nói gì, dáng bình thường (ngủ có dáng riêng).</param>
        /// <param name="free">Đang rảnh (đứng / đi dạo / tự đi tới đâu đó) — bận thì để dành, rảnh nói ngay.</param>
        /// <param name="ill">Đang ốm / nguy kịch: nói thưa hơn, không tung tăng.</param>
        /// <returns>Dấu hiệu cần diễn đúng 1 lần (IsNone = không có).</returns>
        public NeedSignal Update(float dt, PetNeeds needs, bool sleeping, bool free, bool ill)
        {
            if (dt < 0f) dt = 0f;
            if (needs == null)
            {
                Body = NeedBody.Calm;
                return default;
            }

            var b = new NeedBody
            {
                Hunger = Lack(needs.Satiety, _cfg.HungryBelowSatiety),
                Sad = Lack(needs.Mood, _cfg.SadBelowMood),
                Tired = Lack(needs.Energy, _cfg.TiredBelowEnergy),
                Dirty = Lack(needs.Hygiene, _cfg.DirtyBelowHygiene),
                GaitFactor = 1f,
            };
            float lowest = Math.Min(Math.Min(needs.Satiety, needs.Hygiene), needs.Energy);
            if (!ill && b.Sad <= 0f && lowest >= _cfg.HappyAboveNeeds && needs.Mood >= _cfg.HappyAboveMood)
                b.Happy = Clamp01((needs.Mood - _cfg.HappyAboveMood) / Math.Max(1f, PetNeeds.Max - _cfg.HappyAboveMood) * 0.6f + 0.4f);
            b.Stink = b.Dirty >= 0.3f;
            b.MudPrints = b.Dirty >= _cfg.UrgentLevel;

            if (sleeping)
            {
                Body = new NeedBody { GaitFactor = 1f, Hunger = b.Hunger, Sad = b.Sad, Tired = b.Tired, Dirty = b.Dirty, Stink = b.Stink };
                for (int i = 0; i < _active.Length; i++) _active[i] = false;   // dậy rồi mới đếm lại từ đầu
                _gap = 0f;
                return default;
            }

            if (b.Sad > 0f)
            {
                b.Slump = 0.35f + 0.65f * b.Sad;
                b.Droop = Lerp(0.4f, 0.85f, b.Sad);
            }
            b.Slump = Math.Max(b.Slump, 0.6f * b.Tired);
            b.Sway = Clamp01((b.Tired - 0.25f) / 0.75f);
            b.Bounce = b.Happy;
            b.Tears = b.Sad >= _cfg.UrgentLevel;
            float drag = Math.Max(b.Sad, b.Tired);
            float gait = drag > 0f ? Lerp(0.85f, 0.6f, drag) : 1f + 0.15f * b.Happy;
            if (b.Hunger >= _cfg.UrgentLevel) gait = Math.Min(gait, 0.9f);
            b.GaitFactor = Math.Max(0.5f, Math.Min(1.2f, gait));
            Body = b;

            // ---- nhịp nói: mỗi nhu cầu 1 đồng hồ, thiếu càng nhiều đồng hồ càng nhanh ----
            _gap -= dt;
            Tick(NeedKind.Hunger, b.Hunger, dt, ill);
            Tick(NeedKind.Sad, b.Sad, dt, ill);
            Tick(NeedKind.Tired, b.Tired, dt, ill);
            Tick(NeedKind.Dirty, b.Dirty, dt, ill);
            TickHappy(b.Happy, dt);
            if (!free || _gap > 0f) return default;

            // đến lượt: nhu cầu thiếu nặng nhất nói trước
            NeedKind pick = NeedKind.None;
            float best = -1f;
            Consider(NeedKind.Hunger, b.Hunger, ref pick, ref best);
            Consider(NeedKind.Sad, b.Sad, ref pick, ref best);
            Consider(NeedKind.Tired, b.Tired, ref pick, ref best);
            Consider(NeedKind.Dirty, b.Dirty, ref pick, ref best);
            if (pick == NeedKind.None && _active[(int)NeedKind.Happy] && _timer[(int)NeedKind.Happy] <= 0f && b.Happy > 0f)
            {
                _timer[(int)NeedKind.Happy] = Jitter(_cfg.HappyIntervalSeconds);
                _gap = _cfg.MinGapSeconds;
                return new NeedSignal { Need = NeedKind.Happy, Level = b.Happy };
            }
            if (pick == NeedKind.None) return default;

            int k = (int)pick;
            bool urgent = best >= _cfg.UrgentLevel;
            PetEmote[] set = pick == NeedKind.Hunger ? HungerEmotes : pick == NeedKind.Sad ? SadEmotes
                           : pick == NeedKind.Tired ? TiredEmotes : DirtyEmotes;
            PetEmote emote = set[_next[k] % set.Length];
            if (pick == NeedKind.Tired && !urgent) emote = PetEmote.NodOff;   // nằm phịch chỉ khi kiệt sức
            _next[k]++;
            _timer[k] = Interval(best, ill);
            _gap = _cfg.MinGapSeconds;
            return new NeedSignal { Need = pick, Emote = emote, Bubble = BubbleOf(pick), Level = best, Urgent = urgent };
        }

        private void Tick(NeedKind need, float level, float dt, bool ill)
        {
            int k = (int)need;
            if (level <= 0f)
            {
                _active[k] = false;
                return;
            }
            if (!_active[k])
            {
                _active[k] = true;
                _timer[k] = _cfg.FirstDelaySeconds;
                return;
            }
            // vừa thiếu nặng hơn mà đồng hồ còn dài: rút ngắn về nhịp mới
            float cap = Interval(level, ill) * (1f + _cfg.IntervalJitter);
            if (_timer[k] > cap) _timer[k] = cap;
            _timer[k] -= dt;
        }

        private void TickHappy(float happy, float dt)
        {
            int k = (int)NeedKind.Happy;
            if (happy <= 0f)
            {
                _active[k] = false;
                return;
            }
            if (!_active[k])
            {
                _active[k] = true;
                _timer[k] = _cfg.HappyIntervalSeconds * 0.5f;
                return;
            }
            _timer[k] -= dt;
        }

        private void Consider(NeedKind need, float level, ref NeedKind pick, ref float best)
        {
            int k = (int)need;
            if (level <= 0f || !_active[k] || _timer[k] > 0f) return;
            if (level > best)
            {
                best = level;
                pick = need;
            }
        }

        private float Interval(float level, bool ill)
        {
            float s = Lerp(_cfg.SlowIntervalSeconds, _cfg.FastIntervalSeconds, Clamp01(level));
            if (ill) s *= _cfg.IllIntervalScale;
            return Jitter(s);
        }

        private float Jitter(float seconds) =>
            seconds * (1f + (float)(_rng.NextDouble() * 2.0 - 1.0) * _cfg.IntervalJitter);

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
