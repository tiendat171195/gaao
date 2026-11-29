using System;
using PawFit.Core;
using PawFit.Pet;

namespace PawFit.Garden
{
    /// <summary>Lúc nào bé nói (View gọi): rảnh rỗi, được chạm, vừa được cho ăn / tắm / chơi, ra chào, mong muốn...</summary>
    public enum ChatterCue { Idle = 0, Tapped = 1, Fed = 2, Bathed = 3, Played = 4, Greeted = 5, WishMade = 6, WishDone = 7, WishExpired = 8, Birthday = 9, Cooked = 10, Gift = 11, Trick = 12 }

    /// <summary>
    /// Bé nói chuyện (Phase 13.2, C# thuần): chọn 1 câu ngắn (bong bóng trên đầu bé) theo lúc đó — ốm / đói / buồn ngủ / bẩn / buồn,
    /// đang mong điều gì, trời mưa / cầu vồng, sáng / tối, thân với bạn tới đâu, tính cách. Câu trong ngữ khí của bé (gọi tên mình).
    /// Không lặp lại câu vừa nói. Bé ngủ thì không nói (trả null).
    /// </summary>
    public sealed class ChatterService
    {
        private static readonly string[] Ill = { "{n} hơi mệt...", "Ôm {n} một chút nha", "{n} muốn mau khỏe lại" };
        private static readonly string[] Hungry = { "Bụng {n} kêu ọc ọc...", "Có gì ăn không bạn?", "{n} đói rồi nè" };
        private static readonly string[] Sleepy = { "Oáp... buồn ngủ ghê", "{n} díp mắt rồi...", "Cho {n} đi ngủ nha" };
        private static readonly string[] Dirty = { "Người {n} lấm lem rồi", "{n} muốn tắm quá", "Ngứa ngáy quá đi" };
        private static readonly string[] Sad = { "Chơi với {n} đi mà", "{n} buồn xíu...", "Bạn ơi, {n} ở đây nè" };
        private static readonly string[] RainLove = { "Mưa rồi! Lộp độp vui ghê", "{n} thích nghe tiếng mưa", "Mưa mát quá đi!" };
        private static readonly string[] RainHate = { "Ướt hết lông {n} rồi...", "{n} không thích mưa đâu", "Bao giờ tạnh mưa vậy?" };
        private static readonly string[] RainMeh = { "Trời mưa rồi kìa", "Mưa lâm râm ghê" };
        private static readonly string[] Rainbow = { "Cầu vồng kìa bạn ơi!", "Đẹp quá trời luôn!", "Bảy màu luôn nè!" };
        private static readonly string[] Night = { "Sao sáng ghê", "Đom đóm bay kìa", "Tối rồi, {n} hơi buồn ngủ" };
        private static readonly string[] Morning = { "Chào buổi sáng!", "Sáng nay trời đẹp ghê", "{n} dậy rồi nè" };
        private static readonly string[] Strangers = { "Bạn là ai thế?", "{n} đang làm quen nè", "Bạn chơi với {n} nha?" };
        private static readonly string[] Friends = { "{n} thích bạn ghê", "Hôm nay mình chơi gì?", "Bạn ơi bạn ơi!" };
        private static readonly string[] BestFriends = { "{n} thương bạn nhất!", "Ở bên bạn vui nhất", "Bạn là bạn thân của {n}" };

        /// <summary>Câu theo tính cách (thứ tự Personality, Thất thường mượn câu của tính khác).</summary>
        private static readonly string[][] ByPersonality =
        {
            new[] { "Yên bình ghê...", "Gió mát quá", "{n} ngồi ngắm mây nè" },
            new[] { "{n} mạnh lắm đó!", "Đua với {n} không?", "Chạy một vòng nào!" },
            new[] { "Chơi đi chơi đi!", "Ném bóng cho {n} đi!", "{n} chạy nhanh lắm nha" },
            new[] { "...hì hì", "{n} hơi ngại...", "Bạn đừng nhìn {n} hoài" },
            new[] { "Hừm, {n} xinh nhất vườn", "Khen {n} đi chứ", "{n} giỏi nhất đó" },
            new[] { "Nằm xíu nữa thôi...", "Lười quá à", "{n} muốn ăn rồi ngủ" },
            new[] { "Cái gì kia nhỉ?", "Ngoài kia có gì vậy?", "{n} muốn đi khám phá!" },
        };

        private static readonly string[] Fed = { "Ngon quá!", "Măm măm...", "No căng bụng rồi" };
        private static readonly string[] Bathed = { "Thơm tho rồi nè", "Mát quá đi", "Sạch bong luôn!" };
        private static readonly string[] Played = { "Vui quá đi!", "Nữa đi, nữa đi!", "{n} bắt được rồi!" };
        private static readonly string[] Greeted = { "Bạn tới rồi!", "{n} nhớ bạn quá!", "Chơi với {n} nha!" };
        private static readonly string[] WishDone = { "Bạn hiểu {n} ghê!", "Đúng điều {n} muốn!", "Thương bạn quá!" };
        private static readonly string[] WishExpired = { "Thôi không sao...", "Lần sau nha...", "{n} hơi tiếc xíu" };
        private static readonly string[] Birthday = { "Hôm nay sinh nhật {n} đó!", "{n} lớn thêm rồi nè!" };
        private static readonly string[] Cooked = { "Thơm quá, món gì vậy?", "{n} muốn ăn thử!", "Bạn nấu ngon ghê" };
        private static readonly string[] Gift = { "Quà cho bạn nè!", "{n} tặng bạn đó", "Bạn thích không?" };
        private static readonly string[] Trick = { "{n} giỏi không?", "Ta-da!", "Khen {n} đi!" };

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

        /// <summary>
        /// Câu nghĩ sẵn của bộ não LLM cho lúc này (Phase 14, App gắn BrainService.TakeThought). null = hết câu → dùng câu mẫu.
        /// Bé đang ốm / đói / buồn ngủ / bẩn / buồn thì vẫn nói điều đang cần trước (câu mẫu).
        /// </summary>
        public Func<ChatterCue, string> BrainLine { get; set; }

        /// <summary>Phần trăm lần nói dùng câu của bộ não LLM khi có (còn lại dùng câu mẫu cho đa dạng).</summary>
        public double BrainChance { get; set; } = 0.6;

        /// <summary>1 câu cho lúc này (null nếu không có bé / bé đang ngủ).</summary>
        public string Say(ChatterCue cue)
        {
            PetData p = _pets.Current;
            if (p == null || p.IsSleeping) return null;
            if (BrainLine != null && cue != ChatterCue.WishMade && cue != ChatterCue.WishExpired && cue != ChatterCue.Birthday && !Urgent(cue, p) &&
                _rng.NextDouble() < BrainChance)
            {
                string mind = BrainLine(cue);
                if (!string.IsNullOrEmpty(mind) && mind != _last)
                {
                    _last = mind;
                    return mind;
                }
            }
            string[] pool = Pool(cue, p);
            if (pool == null || pool.Length == 0) return null;
            string line = pool[_rng.Next(pool.Length)];
            if (line == _last && pool.Length > 1) line = pool[(Array.IndexOf(pool, line) + 1) % pool.Length];
            _last = line;
            return Fill(line, p.Name);
        }

        private string[] Pool(ChatterCue cue, PetData p)
        {
            WishState wish = Wish?.Invoke();
            switch (cue)
            {
                case ChatterCue.Fed: return Fed;
                case ChatterCue.Bathed: return Bathed;
                case ChatterCue.Played: return Played;
                case ChatterCue.Greeted: return Greeted;
                case ChatterCue.WishMade: return wish != null ? new[] { WishLine(wish) } : null;
                case ChatterCue.WishDone: return WishDone;
                case ChatterCue.WishExpired: return WishExpired;
                case ChatterCue.Birthday: return Birthday;
                case ChatterCue.Cooked: return Cooked;
                case ChatterCue.Gift: return Gift;
                case ChatterCue.Trick: return Trick;
            }
            // rảnh rỗi / được chạm: điều bé đang cần nhất trước
            PetNeeds n = p.Needs;
            if (_health.IsIll) return Ill;
            if (n.Satiety < 30f) return Hungry;
            if (n.Energy < 25f) return Sleepy;
            if (n.Hygiene < 30f) return Dirty;
            if (n.Mood < 30f) return Sad;
            if (wish != null && _rng.NextDouble() < 0.6) return new[] { WishLine(wish) };
            Personality per = p.Hidden?.Personality ?? Personality.Calm;
            if (Weather != null)
            {
                WeatherNow w = Weather();
                if (w.Rainbow && _rng.NextDouble() < 0.7) return Rainbow;
                if (w.Raining && _rng.NextDouble() < 0.6)
                {
                    int taste = WeatherService.RainTaste(per);
                    return taste > 0 ? RainLove : taste < 0 ? RainHate : RainMeh;
                }
            }
            int hour = Hour?.Invoke() ?? 12;
            double roll = _rng.NextDouble();
            if ((hour >= 20 || hour < 5) && roll < 0.35) return Night;
            if (hour >= 5 && hour < 10 && roll < 0.3) return Morning;
            if (roll < 0.65) return PersonalityPool(per);
            int bond = BondLevel?.Invoke() ?? 0;
            return bond >= 4 ? BestFriends : bond >= 2 ? Friends : Strangers;
        }

        /// <summary>Lúc rảnh / được chạm mà bé đang có nhu cầu gấp (ốm, đói, buồn ngủ, bẩn, buồn): nói điều đó trước.</summary>
        private bool Urgent(ChatterCue cue, PetData p)
        {
            if (cue != ChatterCue.Idle && cue != ChatterCue.Tapped) return false;
            PetNeeds n = p.Needs;
            return _health.IsIll || n.Satiety < 30f || n.Energy < 25f || n.Hygiene < 30f || n.Mood < 30f;
        }

        private string[] PersonalityPool(Personality p)
        {
            int i = (int)p;
            if (i < 0 || i >= ByPersonality.Length) i = _rng.Next(ByPersonality.Length);   // Thất thường: mỗi lúc một kiểu
            return ByPersonality[i];
        }

        /// <summary>"Kem muốn ăn Dâu tây!" từ câu mong muốn.</summary>
        private static string WishLine(WishState w)
        {
            string t = WishService.Text(w);
            if (string.IsNullOrEmpty(t)) return "{n} muốn chơi với bạn!";
            return "{n} " + char.ToLowerInvariant(t[0]) + t.Substring(1) + "!";
        }

        private static string Fill(string line, string name) => line.Replace("{n}", string.IsNullOrEmpty(name) ? "Bé" : name);
    }
}
