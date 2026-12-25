using System;
using System.Collections.Generic;

namespace PawAI.Pet
{
    // =====================================================================================================================
    // Phase 22 (GDD G40): bộ não 2 lớp như thú thật.
    //  * Lớp phản ứng (chạy ngay, không bao giờ chờ LLM): trí nhớ tạm thời = vài chục sự kiện vừa xảy ra, phai dần theo phút.
    //    Bé phản ứng theo bản năng + cảm xúc lúc đó (bị đánh thức thì cáu, vuốt quá tay thì bỏ đi, bạn vừa tới thì ra đón).
    //  * Trí nhớ dài hạn: bé gắn mỗi thứ (bạn, món ăn, việc tắm, chỗ trong vườn...) với cảm giác tốt / xấu; nhắc lại nhiều thì nhớ lâu,
    //    lâu không gặp thì phai. Thói quen riêng: việc lặp lại đúng lúc (giờ, sau bữa ăn, khi bạn tới...) thành nếp.
    //  * Mỗi bé khác nhau từ đầu (nét riêng gieo từ DNA + tính cách) nên thói quen hình thành cũng khác nhau.
    // Lớp LLM (BrainService, MindKind.Ponder) chỉ chọn "tâm trạng lúc này" trong vài lựa chọn luật đưa ra + nói vì sao.
    // Tất cả là C# thuần, lưu trong BrainData.Recall (vài KB).
    // =====================================================================================================================

    /// <summary>Điều vừa xảy ra với bé (vào trí nhớ tạm thời). Giữ nguyên số khi thêm loại mới (file lưu dùng số).</summary>
    public enum Stimulus
    {
        PlayerArrived = 0, Fed = 1, FedFavorite = 2, Bathed = 3, Petted = 4, Played = 5, SelfPlayed = 6, WokenByPlayer = 7,
        Nudged = 8, Carried = 9, Called = 10, Ignored = 11, RainStarted = 12, RainStopped = 13, Won = 14, Lost = 15,
        WishMet = 16, Trick = 17, Napped = 18, Ate = 19,
    }

    /// <summary>Việc bé tự muốn làm (lớp phản ứng chọn). None = để bộ não vườn làm như thường (đi dạo, tập tính loài, tự chơi bóng).</summary>
    public enum PetDrive
    {
        None = 0, GreetPlayer = 1, WatchPlayer = 2, Nap = 3, WaitFood = 4, VisitPond = 5, VisitFarm = 6, Sulk = 7, Shelter = 8, Groom = 9,

        // Phase 26: việc theo hệ bé muốn (điều bé muốn nghiêng hệ nào thì bé hay tự làm việc đó)
        Prowl = 10,      // Bóng tối: tối / đêm lặng lẽ đi rình trong góc vườn
        Sunbathe = 11,   // Ánh sáng: ban ngày nằm phơi nắng
        Spar = 12,       // Lửa: ra sân tập cào cọc, vờn tập
        Patrol = 13,     // Thép: đi một vòng kiểm tra các chỗ quen, ngồi canh

        // Mưa / nắng (bé chọn theo bộ não, xem WeatherComfort)
        RainPlay = 14,   // chạy nhảy, lăn lộn dưới mưa (lông ướt sũng) — sống theo Nước
        Shade = 15,      // nắng gắt: tìm bóng cây nằm — nghiêng Bóng tối chút
        SunPlay = 16,    // nắng đẹp mà ham chơi: chạy nhảy ngoài nắng

        // Brain thêm 3
        FavSpot = 17,    // tự ra chỗ yêu thích (nơi bé hay được vui)

        // Dạo cùng bé mốc 5
        WaitWalk = 18,   // gần giờ bạn hay dẫn đi dạo: ra cổng đi dạo ngồi chờ (bạn chạm bé là đi luôn)

        // Vườn 16/12: việc bé tự làm (tập tính vườn) — chỉ làm khoá nếp quen (giờ nào hay làm), không phải việc lớp phản ứng chọn
        HideBush = 19,   // chui bụi trốn (trốn tìm với bạn)
        TendFarm = 20,   // tưới rau, bắt sâu
        Toilet = 21,     // ra góc cát đi vệ sinh
    }

    /// <summary>Lúc mà một thói quen gắn vào: theo giờ trong ngày hoặc theo việc vừa xảy ra.</summary>
    public enum HabitCue
    {
        Dawn = 0, Midday = 1, Afternoon = 2, Evening = 3, Night = 4, AfterMeal = 5, AfterBath = 6, AfterPlay = 7, PlayerHere = 8, Rain = 9,
    }

    /// <summary>Tâm trạng lúc này (kéo dài 20–40 phút): nghiêng việc bé muốn làm. LLM chọn (nếu có) hoặc luật chọn.</summary>
    public enum MindsetKind { Cozy = 0, Cuddly = 1, Curious = 2, Sleepy = 3, Playful = 4, Watchful = 5, Grumpy = 6, Hungry = 7 }

    /// <summary>1 sự kiện trong trí nhớ tạm thời.</summary>
    public sealed class RecallEvent
    {
        public Stimulus Kind;
        public int Value = -1;          // vd loại quả vừa ăn
        public float Valence;           // -1 khó chịu .. +1 dễ chịu (đã tính theo nét riêng của bé)
        public float Intensity = 1f;    // gộp sự kiện giống nhau liền nhau
        public DateTime Utc;
    }

    /// <summary>Bé gắn 1 thứ với cảm giác tốt / xấu (trí nhớ dài hạn). Strength tăng theo số lần gặp: nhớ càng chắc càng lâu phai.</summary>
    public sealed class Association
    {
        public string Key;              // "player", "act:bath", "food:1", "spot:2"...
        public float Affinity;          // -1 ghét .. +1 thích
        public int Count;
        public float Strength;          // 0..1 = 1 - e^(-Count/4)
        public string LastDay;
        public bool Noted;              // đã thành 1 dòng ký ức (BrainData.Memories) cho LLM đọc
    }

    /// <summary>1 thói quen riêng: lúc Cue thì hay làm Drive. Strength 0..1, mạnh dần khi lặp lại, phai khi bỏ lâu.</summary>
    public sealed class OwnHabit
    {
        public HabitCue Cue;
        public PetDrive Drive;
        public float Strength;
        public int Reps;
        public string LastDay;
        public DateTime LastUtc;
        public bool Noted;
    }

    /// <summary>Nét riêng bẩm sinh (gieo từ DNA + tính cách, không đổi): 2 bé cùng loài cũng sống khác nhau.</summary>
    public sealed class Quirks
    {
        public bool Set;
        public float Chronotype;   // 0 dậy sớm .. 1 cú đêm
        public float Social;       // thích ở gần bạn
        public float Wary;         // dè dặt, dễ giật mình
        public float Groomer;      // hay liếm lông
        public float Routine;      // thích nếp quen (thói quen thành nhanh, phai chậm)
        public float Restless;     // hiếu động
        public float WaterLove;    // thích nước
        public float Napper;       // mê ngủ trưa
        public int NapSpot;        // chỗ ngủ ưa bẩm sinh: 0 bãi cỏ, 1 ghế gỗ (trước 25/12: 0 là ổ trong chòi)
    }

    /// <summary>Tâm trạng lúc này + câu bé nói về nó.</summary>
    public sealed class Mindset
    {
        public MindsetKind Kind = MindsetKind.Cozy;
        public DateTime UntilUtc;
        public string Line;
        public bool FromMind;
    }

    /// <summary>Toàn bộ trí nhớ của lớp phản ứng (lưu cùng bé).</summary>
    public sealed class RecallData
    {
        public List<RecallEvent> Recent = new List<RecallEvent>();
        public List<Association> Bonds = new List<Association>();
        public List<OwnHabit> Habits = new List<OwnHabit>();
        public Quirks Quirks = new Quirks();
        public Mindset Mindset = new Mindset();
        public string ConsolidatedDay;
        public string PonderDay;
        public int PondersToday;
        public DateTime LastPonderUtc;
        public DateTime LastAttentionUtc;
        public DateTime LastMealUtc, LastBathUtc, LastPlayUtc;

        /// <summary>Cảm xúc đáng nhớ trong ngày (bé tự ghi, xưng "mình"): nhật ký kể lại để bạn hiểu bé thấy thế nào. Giữ hôm nay + hôm trước.</summary>
        public string FeelDay;
        public List<string> Feelings = new List<string>();
        public string PrevFeelDay;
        public List<string> PrevFeelings = new List<string>();

        /// <summary>Brain thêm 3: những chỗ bé từng vui (chỗ điểm cao nhất = chỗ yêu thích), trò bé mê nhất đã nhận ra, hôm nào đã kể chỗ yêu thích.</summary>
        public List<PlaceMemory> Places = new List<PlaceMemory>();
        public int FavToy = -1;
        public string FavSpotToldDay;

        /// <summary>
        /// Điều bé muốn (Phase 26): 5 số tổng 1 theo thứ tự Lửa, Nước, Ánh sáng, Thép, Bóng tối (<see cref="ElementDesire"/>).
        /// Góp 25% vào hệ bé thành lúc lên Adult. Null = chưa gieo (file cũ), gieo từ DNA khi cần.
        /// </summary>
        public List<float> Desire;
    }

    /// <summary>Một việc ứng viên + điểm (lớp phản ứng chấm rồi chọn ngẫu nhiên theo điểm).</summary>
    public struct DriveScore
    {
        public PetDrive Drive;
        public float Score;
        public DriveScore(PetDrive d, float s) { Drive = d; Score = s; }
    }

    /// <summary>Tình hình lúc bé chọn việc (InstinctService gom lại).</summary>
    public struct DriveContext
    {
        public float Satiety, Energy, Hygiene, Mood;
        public int Hour;
        public bool Raining;
        public bool HasBench;
        public float SinceMealMin, SinceBathMin, SincePlayMin;
    }

    /// <summary>Luật của trí nhớ tạm thời / dài hạn / thói quen (thuần, test được).</summary>
    public static class RecallRules
    {
        public const int MaxRecent = 24;
        public const int MaxBonds = 32;
        public const int MaxHabits = 24;
        public const double KeepRecentHours = 6.0;

        /// <summary>Thói quen: mỗi cặp (lúc, việc) mỗi bấy nhiêu phút chỉ tính 1 lần lặp (dỗ liên tục không thành nếp ngay).</summary>
        public const double RepGapMinutes = 10.0;

        /// <summary>Ngưỡng thói quen đủ mạnh để nói ra / ghi thành ký ức.</summary>
        public const float HabitNoteAt = 0.45f;
        public const float BondNoteAt = 0.35f;
        /// <summary>Cảm giác nhạt dưới mức này thì quên hẳn (trừ cảm giác về bạn).</summary>
        public const float ForgetBelow = 0.05f;

        /// <summary>Thời gian bán rã (phút) của từng loại sự kiện trong trí nhớ tạm thời.</summary>
        public static float HalfLifeMinutes(Stimulus k)
        {
            switch (k)
            {
                case Stimulus.Nudged: case Stimulus.Called: return 2f;
                case Stimulus.Petted: case Stimulus.Carried: return 4f;
                case Stimulus.PlayerArrived: case Stimulus.Played: case Stimulus.SelfPlayed: case Stimulus.Trick: return 8f;
                case Stimulus.WokenByPlayer: case Stimulus.Ignored: return 10f;
                case Stimulus.RainStarted: case Stimulus.RainStopped: return 12f;
                case Stimulus.Won: case Stimulus.Lost: return 20f;
                default: return 15f;   // ăn, tắm, ngủ dậy, được chiều
            }
        }

        // ------------------------------------------------------------------ nét riêng

        /// <summary>Gieo nét riêng từ DNA (seed) + tính cách. Cùng seed → cùng nét (máy khác vẫn ra như nhau).</summary>
        public static Quirks Seed(uint seed, Personality p)
        {
            uint s = seed ^ 0x9E3779B9u;
            if (s == 0) s = 0xA5A5A5A5u;
            float R()
            {
                s ^= s << 13; s ^= s >> 17; s ^= s << 5;
                return (s & 0xFFFFFF) / (float)0x1000000;
            }
            var q = new Quirks
            {
                Set = true,
                Chronotype = R(), Social = 0.3f + 0.5f * R(), Wary = 0.15f + 0.5f * R(), Groomer = 0.2f + 0.6f * R(),
                Routine = 0.25f + 0.5f * R(), Restless = 0.25f + 0.5f * R(), WaterLove = 0.1f + 0.6f * R(), Napper = 0.2f + 0.6f * R(),
            };
            q.NapSpot = R() < 0.35f ? 1 : 0;
            switch (p)
            {
                case Personality.Calm: q.Routine += 0.2f; q.Restless -= 0.15f; break;
                case Personality.Fiery: q.Restless += 0.25f; q.Wary -= 0.1f; break;
                case Personality.Playful: q.Restless += 0.2f; q.Social += 0.1f; break;
                case Personality.Shy: q.Wary += 0.3f; q.Social -= 0.15f; break;
                case Personality.Proud: q.Social -= 0.15f; q.Groomer += 0.2f; break;
                case Personality.Lazy: q.Napper += 0.3f; q.Restless -= 0.2f; break;
                case Personality.Curious: q.Restless += 0.15f; q.WaterLove += 0.1f; break;
                case Personality.Moody: q.Routine -= 0.15f; q.Wary += 0.1f; break;
            }
            q.Social = Unit(q.Social); q.Wary = Unit(q.Wary); q.Groomer = Unit(q.Groomer); q.Routine = Unit(q.Routine);
            q.Restless = Unit(q.Restless); q.WaterLove = Unit(q.WaterLove); q.Napper = Unit(q.Napper);
            return q;
        }

        /// <summary>Vị bẩm sinh với 1 món (-0,4..+0,8): mỗi bé có món mê, món chê riêng. Cùng seed + món → cùng vị.</summary>
        public static float Taste(uint seed, string food)
        {
            uint h = seed * 2654435761u;
            if (food != null) foreach (char c in food) h = (h ^ c) * 16777619u;
            h ^= h >> 15;
            return -0.4f + 1.2f * ((h & 0xFFFF) / 65535f);
        }

        // ------------------------------------------------------------------ trí nhớ tạm thời

        /// <summary>Ghi 1 sự kiện (gộp với sự kiện cùng loại trong 20 giây: dồn cường độ). Trả sự kiện đã ghi.</summary>
        public static RecallEvent Perceive(RecallData r, Stimulus k, float valence, DateTime now, int value = -1)
        {
            if (r == null) return null;
            valence = Clamp(valence);
            RecallEvent last = r.Recent.Count > 0 ? r.Recent[r.Recent.Count - 1] : null;
            if (last != null && last.Kind == k && last.Value == value && (now - last.Utc).TotalSeconds < 20.0)
            {
                last.Intensity = Math.Min(4f, last.Intensity + 0.5f);
                last.Valence = (last.Valence + valence) * 0.5f;
                last.Utc = now;
                return last;
            }
            var e = new RecallEvent { Kind = k, Value = value, Valence = valence, Utc = now };
            r.Recent.Add(e);
            while (r.Recent.Count > MaxRecent) r.Recent.RemoveAt(0);
            return e;
        }

        /// <summary>Độ "còn nóng" của 1 sự kiện (1 ngay lúc xảy ra, phai nửa sau mỗi chu kỳ bán rã).</summary>
        public static float Fresh(RecallEvent e, DateTime now)
        {
            double min = Math.Max(0.0, (now - e.Utc).TotalMinutes);
            return (float)(e.Intensity * Math.Pow(0.5, min / HalfLifeMinutes(e.Kind)));
        }

        /// <summary>Tổng độ nóng của loại sự kiện `k` trong trí nhớ tạm thời.</summary>
        public static float Activation(RecallData r, Stimulus k, DateTime now)
        {
            float a = 0f;
            if (r == null) return a;
            foreach (RecallEvent e in r.Recent)
                if (e.Kind == k) a += Fresh(e, now);
            return a;
        }

        /// <summary>Lúc này bé thấy dễ chịu (+) hay khó chịu (-), và kích động bao nhiêu (0 = yên).</summary>
        public static void Affect(RecallData r, DateTime now, out float valence, out float arousal)
        {
            float sum = 0f, w = 0f;
            if (r != null)
                foreach (RecallEvent e in r.Recent)
                {
                    float f = Fresh(e, now);
                    sum += e.Valence * f;
                    w += f;
                }
            valence = w > 0f ? sum / (w + 0.5f) : 0f;
            arousal = Math.Min(3f, w);
        }

        /// <summary>Lần gần nhất sự kiện `k` xảy ra (null = chưa có trong trí nhớ tạm thời).</summary>
        public static DateTime? Last(RecallData r, Stimulus k)
        {
            if (r == null) return null;
            for (int i = r.Recent.Count - 1; i >= 0; i--)
                if (r.Recent[i].Kind == k) return r.Recent[i].Utc;
            return null;
        }

        // ------------------------------------------------------------------ trí nhớ dài hạn

        public static Association Bond(RecallData r, string key)
        {
            if (r == null || key == null) return null;
            foreach (Association a in r.Bonds)
                if (a.Key == key) return a;
            return null;
        }

        /// <summary>Cảm giác của bé với `key` (-1..1, 0 = chưa biết).</summary>
        public static float Affinity(RecallData r, string key) => Bond(r, key)?.Affinity ?? 0f;

        /// <summary>
        /// Học từ 1 trải nghiệm: cảm giác với `key` nghiêng dần về `valence`. Lần đầu học nhanh, càng quen càng khó đổi
        /// (1 lần xấu không xóa được 10 lần tốt). Trả liên kết đã cập nhật.
        /// </summary>
        public static Association Learn(RecallData r, string key, float valence, string day)
        {
            if (r == null || string.IsNullOrEmpty(key)) return null;
            Association a = Bond(r, key);
            if (a == null)
            {
                if (r.Bonds.Count >= MaxBonds) DropWeakestBond(r);
                a = new Association { Key = key };
                r.Bonds.Add(a);
            }
            float rate = 0.5f / (1f + 0.35f * a.Count);
            rate = Math.Max(0.06f, rate);
            a.Affinity = Clamp(a.Affinity + (Clamp(valence) - a.Affinity) * rate);
            a.Count++;
            a.Strength = (float)(1.0 - Math.Exp(-a.Count / 4.0));
            a.LastDay = day;
            return a;
        }

        private static void DropWeakestBond(RecallData r)
        {
            int worst = -1;
            float w = float.MaxValue;
            for (int i = 0; i < r.Bonds.Count; i++)
            {
                if (r.Bonds[i].Key == "player") continue;
                float v = r.Bonds[i].Strength * (0.2f + Math.Abs(r.Bonds[i].Affinity));
                if (v < w) { w = v; worst = i; }
            }
            if (worst >= 0) r.Bonds.RemoveAt(worst);
        }

        // ------------------------------------------------------------------ thói quen

        public static OwnHabit HabitOf(RecallData r, HabitCue cue, PetDrive drive)
        {
            if (r == null) return null;
            foreach (OwnHabit h in r.Habits)
                if (h.Cue == cue && h.Drive == drive) return h;
            return null;
        }

        /// <summary>Độ mạnh thói quen (lúc `cue` thì làm `drive`), 0 = chưa có.</summary>
        public static float HabitStrength(RecallData r, HabitCue cue, PetDrive drive) => HabitOf(r, cue, drive)?.Strength ?? 0f;

        /// <summary>
        /// Bé vừa làm `drive` lúc `cue` (hoặc bạn làm cùng bé đúng lúc đó): nếp mạnh thêm. Bé thích nếp quen (Routine cao) thì thành nếp nhanh.
        /// `weight` 0..1 (bạn chủ động làm = 1, bé tự làm = 0,5). Mỗi cặp chỉ tính 1 lần mỗi RepGapMinutes. Trả true nếu có tính.
        /// </summary>
        public static bool Practice(RecallData r, HabitCue cue, PetDrive drive, DateTime now, string day, float weight = 1f)
        {
            if (r == null || drive == PetDrive.None || weight <= 0f) return false;
            OwnHabit h = HabitOf(r, cue, drive);
            if (h == null)
            {
                if (r.Habits.Count >= MaxHabits) DropWeakestHabit(r);
                h = new OwnHabit { Cue = cue, Drive = drive };
                r.Habits.Add(h);
            }
            else if ((now - h.LastUtc).TotalMinutes < RepGapMinutes) return false;
            float routine = r.Quirks != null && r.Quirks.Set ? r.Quirks.Routine : 0.5f;
            h.Strength = Unit(h.Strength + 0.12f * (0.6f + 0.8f * routine) * Math.Min(1f, weight) * (1f - h.Strength));
            h.Reps++;
            h.LastDay = day;
            h.LastUtc = now;
            return true;
        }

        private static void DropWeakestHabit(RecallData r)
        {
            int worst = 0;
            for (int i = 1; i < r.Habits.Count; i++)
                if (r.Habits[i].Strength < r.Habits[worst].Strength) worst = i;
            if (r.Habits.Count > 0) r.Habits.RemoveAt(worst);
        }

        /// <summary>Lúc trong ngày theo giờ địa phương.</summary>
        public static HabitCue CueOfHour(int hour)
        {
            if (hour >= 5 && hour < 9) return HabitCue.Dawn;
            if (hour >= 9 && hour < 14) return HabitCue.Midday;
            if (hour >= 14 && hour < 18) return HabitCue.Afternoon;
            if (hour >= 18 && hour < 22) return HabitCue.Evening;
            return HabitCue.Night;
        }

        // ------------------------------------------------------------------ ngủ một đêm: củng cố + quên

        /// <summary>
        /// Qua mỗi ngày (gọi khi sang ngày mới, bù cả những ngày tắt app): cảm giác yếu phai nhanh, cảm giác đã chắc phai chậm;
        /// thói quen không làm thì nhạt dần (bé thích nếp quen thì nhạt chậm). Bỏ thứ đã quên hẳn + sự kiện quá cũ.
        /// Trả số ngày đã củng cố.
        /// </summary>
        public static int Consolidate(RecallData r, string today, DateTime now)
        {
            if (r == null || string.IsNullOrEmpty(today)) return 0;
            r.Recent.RemoveAll(e => (now - e.Utc).TotalHours > KeepRecentHours);
            if (r.ConsolidatedDay == null)
            {
                r.ConsolidatedDay = today;
                return 0;
            }
            if (string.CompareOrdinal(r.ConsolidatedDay, today) >= 0) return 0;
            int days = Math.Max(1, Math.Min(60, DaysBetween(r.ConsolidatedDay, today)));
            r.ConsolidatedDay = today;
            float routine = r.Quirks != null && r.Quirks.Set ? r.Quirks.Routine : 0.5f;
            for (int i = r.Bonds.Count - 1; i >= 0; i--)
            {
                Association a = r.Bonds[i];
                double keep = Math.Pow(1.0 - 0.08 * (1.0 - 0.8 * a.Strength), days);
                a.Affinity = (float)(a.Affinity * keep);
                if (Math.Abs(a.Affinity) < ForgetBelow && a.Key != "player") r.Bonds.RemoveAt(i);
            }
            for (int i = r.Habits.Count - 1; i >= 0; i--)
            {
                OwnHabit h = r.Habits[i];
                int idle = h.LastDay == null ? days : Math.Min(days, Math.Max(0, DaysBetween(h.LastDay, today) - 1));
                if (idle > 0) h.Strength = Unit(h.Strength - 0.06f * (1.3f - routine) * idle);
                if (h.Strength < 0.03f) r.Habits.RemoveAt(i);
            }
            return days;
        }

        private static int DaysBetween(string from, string to)
        {
            if (DateTime.TryParse(from, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime a) &&
                DateTime.TryParse(to, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime b))
                return (int)Math.Round((b - a).TotalDays);
            return 1;
        }

        // ------------------------------------------------------------------ chọn việc

        /// <summary>Lúc hiện tại khớp những "lúc" nào (giờ trong ngày + việc vừa xảy ra trong 25 phút).</summary>
        public static List<HabitCue> CuesNow(DriveContext c, RecallData r, DateTime now)
        {
            var cues = new List<HabitCue> { CueOfHour(c.Hour) };
            if (c.SinceMealMin >= 0 && c.SinceMealMin < 25) cues.Add(HabitCue.AfterMeal);
            if (c.SinceBathMin >= 0 && c.SinceBathMin < 25) cues.Add(HabitCue.AfterBath);
            if (c.SincePlayMin >= 0 && c.SincePlayMin < 25) cues.Add(HabitCue.AfterPlay);
            if (Activation(r, Stimulus.PlayerArrived, now) > 0.25f) cues.Add(HabitCue.PlayerHere);
            if (c.Raining) cues.Add(HabitCue.Rain);
            return cues;
        }

        /// <summary>
        /// Chấm điểm các việc bé có thể muốn làm lúc này. None (để vườn tự lo: đi dạo, tập tính, chơi) luôn có điểm nền 1.
        /// Thói quen đúng lúc + tâm trạng + nét riêng + trí nhớ dài hạn cộng điểm.
        /// </summary>
        public static List<DriveScore> Score(RecallData r, DriveContext c, float[] traits, DateTime now)
        {
            var list = new List<DriveScore>();
            Quirks q = r?.Quirks ?? new Quirks();
            MindsetKind mind = r?.Mindset != null && now < r.Mindset.UntilUtc ? r.Mindset.Kind : MindsetKind.Cozy;
            float T(TraitKind k) => traits != null && (int)k < traits.Length ? traits[(int)k] : 0.5f;
            List<HabitCue> cues = CuesNow(c, r, now);
            float player = Affinity(r, "player");
            Affect(r, now, out float val, out float arousal);

            float playful = mind == MindsetKind.Playful ? 1.5f : 1f;
            Add(list, PetDrive.None, 1f * playful * (0.8f + 0.4f * q.Restless));

            // ngủ trưa: chỉ khi chưa đủ năng lượng (đủ quá thì không chịu ngủ)
            if (c.Energy < 85f)
            {
                float sleepyHour = Math.Abs(SleepyHourBias(c.Hour, q.Chronotype));
                float nap = 0.05f + 0.25f * (1f - c.Energy / 85f) + 0.1f * q.Napper * sleepyHour + 0.05f * T(TraitKind.Lazy);
                Add(list, PetDrive.Nap, nap);
            }
            if (c.Satiety < 75f) Add(list, PetDrive.WaitFood, 0.02f + 0.3f * (1f - c.Satiety / 75f) * (0.6f + T(TraitKind.Greedy)));
            float pond = Affinity(r, "spot:" + (int)PetSpot.Pond);
            float[] want = r?.Desire != null && r.Desire.Count == 5 ? r.Desire.ToArray() : null;
            float Pull(AdultForm f) => ElementDesire.Pull(want, ElementScale.Index(f));
            if (!c.Raining) Add(list, PetDrive.VisitPond, 0.15f * Math.Max(0f, pond) * (0.5f + q.WaterLove) + 0.2f * Pull(AdultForm.Water));
            // Phase 26: điều bé muốn kéo bé tự làm việc theo hệ đó (chưa rõ muốn gì thì hiếm khi làm)
            bool night = c.Hour >= 19 || c.Hour < 5;
            if (night) Add(list, PetDrive.Prowl, 0.02f + 0.25f * Pull(AdultForm.Shadow) + 0.08f * q.Chronotype);
            if (!c.Raining && c.Hour >= 7 && c.Hour < 17)
                Add(list, PetDrive.Sunbathe, 0.02f + 0.25f * Pull(AdultForm.Light) + 0.05f * (1f - q.Chronotype));
            if (c.Energy > 40f) Add(list, PetDrive.Spar, 0.02f + 0.25f * Pull(AdultForm.Fire) + 0.05f * q.Restless);
            Add(list, PetDrive.Patrol, 0.02f + 0.25f * Pull(AdultForm.Steel) + 0.05f * q.Routine);
            PlaceMemory fav = FavoriteRules.Favorite(r);   // Brain thêm 3: hay quay lại chỗ yêu thích
            if (fav != null) Add(list, PetDrive.FavSpot, 0.04f + 0.14f * Math.Min(1f, fav.Score / 6f) + (c.Raining ? -0.04f : 0f));
            float farm = Affinity(r, "spot:" + (int)PetSpot.Farm);
            Add(list, PetDrive.VisitFarm, 0.03f + 0.08f * T(TraitKind.Curious) + 0.12f * Math.Max(0f, farm));
            Add(list, PetDrive.Groom, 0.03f + 0.12f * q.Groomer + (c.SinceMealMin >= 0 && c.SinceMealMin < 15 ? 0.15f * q.Groomer : 0f));
            Add(list, PetDrive.WatchPlayer, Math.Max(0f, 0.04f + 0.15f * q.Social * (0.5f + T(TraitKind.Clingy)) + 0.12f * player));
            if (val < -0.2f) Add(list, PetDrive.Sulk, 0.3f * -val * (0.5f + q.Wary));

            // tâm trạng nghiêng việc
            for (int i = 0; i < list.Count; i++)
            {
                DriveScore d = list[i];
                d.Score *= MindsetBias(mind, d.Drive);
                // thói quen đúng lúc: cộng thẳng + nhân (thói quen mạnh át cả ý thích nhất thời)
                float habit = 0f;
                foreach (HabitCue cue in cues) habit = Math.Max(habit, HabitStrength(r, cue, d.Drive));
                if (habit > 0f && d.Drive != PetDrive.None)
                {
                    bool fits = d.Drive != PetDrive.Nap || c.Energy < 85f;
                    if (d.Drive == PetDrive.WaitFood && c.Satiety >= 90f) fits = false;   // vừa no căng thì thôi ngóng
                    if (fits) d.Score = d.Score * (1f + 1.6f * habit) + 0.7f * habit;
                }
                list[i] = d;
            }
            return list;
        }

        private static void Add(List<DriveScore> list, PetDrive d, float s)
        {
            if (s > 0f) list.Add(new DriveScore(d, s));
        }

        /// <summary>Giờ buồn ngủ của bé (+1 rất buồn ngủ) theo nhịp sinh học riêng: dậy sớm thì buồn ngủ trưa + tối sớm, cú đêm thì sáng muộn.</summary>
        public static float SleepyHourBias(int hour, float chronotype)
        {
            float early = (hour >= 12 && hour < 15) || (hour >= 20) ? 1f : hour < 7 ? -0.5f : 0f;
            float owl = (hour >= 6 && hour < 11) || (hour >= 13 && hour < 16) ? 1f : hour >= 21 ? -0.5f : 0f;
            return early * (1f - chronotype) + owl * chronotype;
        }

        public static float MindsetBias(MindsetKind m, PetDrive d)
        {
            switch (m)
            {
                case MindsetKind.Cuddly: return d == PetDrive.WatchPlayer || d == PetDrive.GreetPlayer ? 2.5f : d == PetDrive.Sulk || d == PetDrive.Prowl ? 0.3f : 1f;
                case MindsetKind.Sleepy:
                    return d == PetDrive.Nap ? 3f : d == PetDrive.VisitFarm || d == PetDrive.VisitPond || d == PetDrive.Patrol ? 0.5f :
                           d == PetDrive.Spar ? 0.3f : d == PetDrive.Sunbathe ? 1.5f : 1f;
                case MindsetKind.Hungry: return d == PetDrive.WaitFood ? 3f : 1f;
                case MindsetKind.Grumpy: return d == PetDrive.Sulk ? 3f : d == PetDrive.WatchPlayer ? 0.3f : d == PetDrive.Groom || d == PetDrive.Prowl ? 1.5f : 1f;
                case MindsetKind.Curious: return d == PetDrive.VisitFarm || d == PetDrive.VisitPond ? 2f : d == PetDrive.Prowl || d == PetDrive.Patrol ? 1.5f : 1f;
                case MindsetKind.Watchful: return d == PetDrive.WatchPlayer ? 1.5f : d == PetDrive.Patrol ? 2f : d == PetDrive.Nap ? 0.6f : d == PetDrive.Prowl ? 1.3f : 1f;
                case MindsetKind.Cozy: return d == PetDrive.Groom || d == PetDrive.Nap || d == PetDrive.Sunbathe ? 1.5f : 1f;
                case MindsetKind.Playful: return d == PetDrive.Spar ? 2f : 1f;
                default: return 1f;
            }
        }

        /// <summary>Chọn theo điểm (roll 0..1, test truyền số cố định). Không có gì: None.</summary>
        public static PetDrive Pick(List<DriveScore> scores, double roll)
        {
            if (scores == null || scores.Count == 0) return PetDrive.None;
            float total = 0f;
            foreach (DriveScore s in scores) total += s.Score;
            if (total <= 0f) return PetDrive.None;
            double t = Math.Max(0.0, Math.Min(0.999999, roll)) * total;
            foreach (DriveScore s in scores)
            {
                t -= s.Score;
                if (t < 0) return s.Drive;
            }
            return scores[scores.Count - 1].Drive;
        }

        // ------------------------------------------------------------------ tâm trạng

        /// <summary>Xếp các tâm trạng hợp lúc này (cao nhất trước). LLM chọn trong vài cái đầu; không có LLM thì luật lấy cái đầu.</summary>
        public static List<MindsetKind> RankMindsets(RecallData r, DriveContext c, float[] traits, DateTime now, double roll)
        {
            Quirks q = r?.Quirks ?? new Quirks();
            float T(TraitKind k) => traits != null && (int)k < traits.Length ? traits[(int)k] : 0.5f;
            Affect(r, now, out float val, out float arousal);
            float player = Affinity(r, "player");
            float sleepyHour = SleepyHourBias(c.Hour, q.Chronotype);
            var s = new float[8];
            s[(int)MindsetKind.Cozy] = 0.4f + Math.Max(0f, val) * 0.5f - arousal * 0.1f;
            s[(int)MindsetKind.Cuddly] = 0.2f + 0.5f * player * q.Social + 0.3f * T(TraitKind.Clingy) + 0.3f * Activation(r, Stimulus.Petted, now) * Math.Max(0f, val);
            s[(int)MindsetKind.Curious] = 0.15f + 0.4f * T(TraitKind.Curious) + 0.25f * q.Restless;
            s[(int)MindsetKind.Sleepy] = 0.1f + 0.6f * (1f - c.Energy / 100f) + 0.25f * q.Napper * Math.Max(0f, sleepyHour);
            s[(int)MindsetKind.Playful] = c.Energy < 40f ? 0f : 0.15f + 0.4f * T(TraitKind.Playful) + 0.2f * q.Restless + 0.1f * arousal;
            s[(int)MindsetKind.Watchful] = 0.05f + 0.3f * q.Wary * (Activation(r, Stimulus.Carried, now) + Activation(r, Stimulus.RainStarted, now) + 0.3f);
            s[(int)MindsetKind.Grumpy] = val < -0.15f ? 0.4f * -val * 3f : 0f;
            s[(int)MindsetKind.Hungry] = c.Satiety < 50f ? 0.3f + 0.8f * (1f - c.Satiety / 50f) : 0f;
            // chút ngẫu nhiên để không lúc nào cũng y hệt
            uint h = (uint)(roll * 1000003);
            for (int i = 0; i < s.Length; i++)
            {
                h = h * 1103515245u + 12345u;
                s[i] *= 0.85f + 0.3f * ((h >> 8 & 0xFFFF) / 65535f);
            }
            var order = new List<MindsetKind>();
            for (int i = 0; i < s.Length; i++)
                if (s[i] > 0.05f) order.Add((MindsetKind)i);
            order.Sort((a, b) => s[(int)b].CompareTo(s[(int)a]));
            if (order.Count == 0) order.Add(MindsetKind.Cozy);
            return order;
        }

        /// <summary>Lựa chọn tâm trạng đưa cho LLM (lời ngắn, xưng theo bé).</summary>
        public static string MindsetOption(MindsetKind k)
        {
            switch (k)
            {
                case MindsetKind.Cuddly: return "muốn được ở cạnh bạn, được vuốt ve";
                case MindsetKind.Curious: return "tò mò, muốn đi khám phá vườn";
                case MindsetKind.Sleepy: return "buồn ngủ, muốn nằm nghỉ";
                case MindsetKind.Playful: return "muốn chạy nhảy, chơi đùa";
                case MindsetKind.Watchful: return "cảnh giác, muốn ngồi quan sát";
                case MindsetKind.Grumpy: return "hơi cáu, muốn ở một mình";
                case MindsetKind.Hungry: return "đói bụng, ngóng bữa ăn";
                default: return "thư thả, thấy dễ chịu";
            }
        }

        // ------------------------------------------------------------------ lưu file

        public const int MaxFeelings = 6;

        /// <summary>Ghi 1 cảm xúc đáng nhớ của ngày `day` (không trùng, tối đa MaxFeelings / ngày). Sang ngày thì ngày cũ thành "hôm trước".</summary>
        public static bool Jot(RecallData r, string day, string text)
        {
            text = BrainRules.Clean(text, 90);
            if (r == null || text == null || string.IsNullOrEmpty(day)) return false;
            if (r.FeelDay != day)
            {
                if (r.FeelDay != null && r.Feelings.Count > 0)
                {
                    r.PrevFeelDay = r.FeelDay;
                    r.PrevFeelings = new List<string>(r.Feelings);
                }
                r.FeelDay = day;
                r.Feelings.Clear();
            }
            if (r.Feelings.Count >= MaxFeelings || r.Feelings.Contains(text)) return false;
            r.Feelings.Add(text);
            return true;
        }

        /// <summary>Cảm xúc đã ghi của ngày `day` (rỗng nếu không có).</summary>
        public static List<string> FeelingsOf(RecallData r, string day)
        {
            if (r == null || day == null) return new List<string>();
            if (r.FeelDay == day) return new List<string>(r.Feelings);
            if (r.PrevFeelDay == day) return new List<string>(r.PrevFeelings);
            return new List<string>();
        }

        /// <summary>File cũ / hỏng: điền chỗ trống, kẹp số. Gọi trong BrainRules.Fix.</summary>
        public static void Fix(RecallData r)
        {
            if (r == null) return;
            if (r.Recent == null) r.Recent = new List<RecallEvent>();
            if (r.Bonds == null) r.Bonds = new List<Association>();
            if (r.Habits == null) r.Habits = new List<OwnHabit>();
            if (r.Quirks == null) r.Quirks = new Quirks();
            if (r.Mindset == null) r.Mindset = new Mindset();
            if (r.Feelings == null) r.Feelings = new List<string>();
            if (r.Places == null) r.Places = new List<PlaceMemory>();
            if (r.PrevFeelings == null) r.PrevFeelings = new List<string>();
            r.Feelings.RemoveAll(string.IsNullOrEmpty);
            r.PrevFeelings.RemoveAll(string.IsNullOrEmpty);
            r.Recent.RemoveAll(e => e == null);
            r.Bonds.RemoveAll(a => a == null || string.IsNullOrEmpty(a.Key));
            r.Habits.RemoveAll(h => h == null || h.Drive == PetDrive.None || !Enum.IsDefined(typeof(PetDrive), h.Drive));
            foreach (RecallEvent e in r.Recent) e.Valence = Clamp(e.Valence);
            foreach (Association a in r.Bonds)
            {
                a.Affinity = Clamp(a.Affinity);
                a.Strength = Unit(a.Strength);
                if (a.Count < 0) a.Count = 0;
            }
            foreach (OwnHabit h in r.Habits) h.Strength = Unit(h.Strength);
            if (r.Desire != null && r.Desire.Count != 5) r.Desire = null;
            if (r.Desire != null)
                for (int i = 0; i < 5; i++) r.Desire[i] = float.IsNaN(r.Desire[i]) || float.IsInfinity(r.Desire[i]) ? 0.2f : Unit(r.Desire[i]);
            while (r.Recent.Count > MaxRecent) r.Recent.RemoveAt(0);
            while (r.Bonds.Count > MaxBonds) r.Bonds.RemoveAt(0);
            while (r.Habits.Count > MaxHabits) r.Habits.RemoveAt(0);
            r.Mindset.Line = BrainRules.Clean(r.Mindset.Line, MindRules.MaxReasonChars);
        }

        private static float Clamp(float v) => float.IsNaN(v) ? 0f : Math.Max(-1f, Math.Min(1f, v));

        private static float Unit(float v) => float.IsNaN(v) ? 0f : Math.Max(0f, Math.Min(1f, v));
    }

    /// <summary>Chỗ trong vườn mà bé gắn cảm giác (khóa "spot:n").</summary>
    public enum PetSpot { None = 0, Bed = 1, FoodHut = 2, Pond = 3, Bench = 4, Farm = 5 }
}
