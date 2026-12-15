using System;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Lúc nào bé nói (View gọi): rảnh rỗi, được chạm, vừa được cho ăn / tắm / chơi, ra chào, mong muốn...</summary>
    public enum ChatterCue { Idle = 0, Tapped = 1, Fed = 2, Bathed = 3, Played = 4, Greeted = 5, WishMade = 6, WishDone = 7, WishExpired = 8, Birthday = 9, Cooked = 10, Gift = 11, Trick = 12 }

    /// <summary>
    /// Bé nói chuyện (Phase 13.2; Phase 27 mốc 4 bỏ hết câu mẫu): chữ chỉ đến từ bộ não LLM của riêng bé (câu nghĩ sẵn cho lúc đó,
    /// viết từ ký ức, thói quen, tính nết của bé nên mỗi bé, mỗi lần nói khác nhau). Không có câu LLM thì bé chỉ kêu đúng loài
    /// theo cảm xúc lúc đó (vui, đòi, buồn, ngáp, cằn nhằn...). Bé đang ốm / đói / buồn ngủ / bẩn / buồn thì kêu điều đang cần
    /// trước. Bé ngủ thì im (null).
    /// </summary>
    public sealed class ChatterService
    {
        private readonly PetService _pets;
        private readonly HealthService _health;
        private readonly IRandom _rng;
        private string _last;

        public ChatterService(PetService pets, HealthService health, IRandom rng)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _health = health ?? throw new ArgumentNullException(nameof(health));
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
        }

        // ---- ngữ cảnh từ các phần khác (App gắn; null = không có) ----

        /// <summary>Giờ trên máy hiện tại (0..23).</summary>
        public Func<int> Hour { get; set; }

        public Func<int> BondLevel { get; set; }

        public Func<WishState> Wish { get; set; }

        public Func<WeatherNow> Weather { get; set; }

        /// <summary>Câu nghĩ sẵn của bộ não LLM cho lúc này (App gắn BrainService.TakeThought). null = hết câu → bé chỉ kêu.</summary>
        public Func<ChatterCue, string> BrainLine { get; set; }

        /// <summary>Bé "nói" gì lúc `cue` (null nếu không có bé / bé đang ngủ).</summary>
        public PetLine? Say(ChatterCue cue)
        {
            PetData p = _pets.Current;
            if (p == null || p.IsSleeping) return null;
            VoiceMood? need = Need(cue, p);
            if (need.HasValue) return PetLine.Sound(need.Value);   // đang cần gấp: kêu điều đó trước, không nói chuyện vu vơ
            VoiceMood mood = MoodOf(cue, p);
            // mong muốn: đám mây hình điều bé mong đã hiện, bé chỉ kêu "meo?" (không che đám mây); câu LLM viết sẵn không biết bé mong gì
            if (cue == ChatterCue.WishMade) return PetLine.Murmur(mood);
            if (BrainLine != null)
            {
                string mind = BrainLine(cue);
                if (!string.IsNullOrEmpty(mind) && mind != _last)
                {
                    _last = mind;
                    return PetLine.Words(mind, mood);
                }
            }
            return PetLine.Sound(mood);
        }

        /// <summary>Lúc rảnh / được chạm mà bé đang cần gấp (ốm, đói, buồn ngủ, bẩn, buồn): kêu điều đó.</summary>
        private VoiceMood? Need(ChatterCue cue, PetData p)
        {
            if (cue != ChatterCue.Idle && cue != ChatterCue.Tapped) return null;
            PetNeeds n = p.Needs;
            if (_health.IsIll || n.Mood < 30f) return VoiceMood.Sad;
            if (n.Satiety < 30f) return VoiceMood.Ask;
            if (n.Energy < 25f) return VoiceMood.Sleepy;
            if (n.Hygiene < 30f) return VoiceMood.Grumble;
            return null;
        }

        /// <summary>Cảm xúc lúc đó (tiếng kêu + dấu trên đầu; có câu LLM thì kêu khẽ kèm câu).</summary>
        private VoiceMood MoodOf(ChatterCue cue, PetData p)
        {
            switch (cue)
            {
                case ChatterCue.Tapped: return _rng.NextDouble() < 0.5 ? VoiceMood.Content : VoiceMood.Happy;
                case ChatterCue.Fed:
                case ChatterCue.Played:
                case ChatterCue.WishDone:
                case ChatterCue.Birthday:
                case ChatterCue.Trick: return VoiceMood.Happy;
                case ChatterCue.Bathed: return VoiceMood.Content;
                case ChatterCue.Greeted:
                case ChatterCue.Gift: return VoiceMood.Hello;
                case ChatterCue.WishMade: return VoiceMood.Ask;
                case ChatterCue.WishExpired: return VoiceMood.Sad;
                case ChatterCue.Cooked: return VoiceMood.Surprise;
            }
            if (Weather != null)
            {
                WeatherNow w = Weather();
                if (w.Rainbow) return VoiceMood.Surprise;
                if (w.Raining)
                {
                    int taste = WeatherService.RainTaste(p.Hidden?.Personality ?? Personality.Calm);
                    return taste > 0 ? VoiceMood.Happy : taste < 0 ? VoiceMood.Grumble : VoiceMood.Talk;
                }
            }
            int hour = Hour?.Invoke() ?? 12;
            if (hour >= 21 || hour < 5) return VoiceMood.Sleepy;
            if (Wish?.Invoke() != null) return VoiceMood.Ask;
            int bond = BondLevel?.Invoke() ?? 0;
            return bond >= 3 && _rng.NextDouble() < 0.5 ? VoiceMood.Hello : VoiceMood.Talk;
        }
    }
}
