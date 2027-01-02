using System;
using System.Collections.Generic;

namespace PawAI.Pet
{
    // =====================================================================================================================
    // G104 · Mây suy nghĩ (Dat 2/1/2027: "làm nét lại Brain của bé ... thể hiện việc bé suy nghĩ trong game hay hơn, cá nhân hóa hơn
    // trong suốt quá trình nuôi và phát triển của bé. Cần thể hiện được Model AI là key feature của game").
    //  * Hình: chuỗi "vì sao → muốn gì" lấy thẳng từ não (nếp quen, lịch của chủ, cảm giác đã học, chỗ yêu thích, trời, nét bẩm sinh).
    //  * Bộ não AI: cân nhắc vài việc bé đang muốn rồi chọn 1 (bé đi làm đúng việc đó), và viết điều bé nghĩ thành chữ.
    //  * Lớn dần: Baby chỉ thấy 1 hình + bập bẹ vài chữ, càng lớn nghĩ càng sâu, nói càng trọn câu.
    // Không có câu viết sẵn: chữ trong mây luôn là của bộ não AI; chưa có AI thì mây chỉ có hình.
    // =====================================================================================================================

    /// <summary>1 hình trong mây suy nghĩ (View đổi ra icon).</summary>
    public enum ThoughtPic
    {
        None = 0, Owner, Food, Pond, Bath, Farm, Sleep, Sun, Rain, Night, Ball, Feather, Bubbles, Walk, Shade, Claw, Spot, Clock, Memory,
        Groom, Watch, Home, Love, Hurt, Chat, Star, Won,
    }

    /// <summary>Vì sao bé nghĩ tới việc đó.</summary>
    public enum ThoughtWhy { Mood = 0, Body = 1, Habit = 2, Expect = 3, Owner = 4, Place = 5, Weather = 6, Dream = 7, Born = 8, Event = 9 }

    /// <summary>1 lý do trong đầu bé: hình + lời kể cho bộ não AI + mạnh cỡ nào.</summary>
    public struct ThoughtReason
    {
        public ThoughtWhy Why;
        public ThoughtPic Pic;
        public string Text;
        public float Weight;

        public ThoughtReason(ThoughtWhy why, ThoughtPic pic, string text, float weight)
        {
            Why = why;
            Pic = pic;
            Text = text;
            Weight = weight;
        }
    }

    /// <summary>Tình hình lúc bé nghĩ (InstinctService gom từ não + vườn).</summary>
    public sealed class ThoughtContext
    {
        public RecallData Recall;
        public DriveContext Now;
        public IList<float> Traits;
        public DateTime Utc;

        /// <summary>Việc bé đang chờ chủ làm (quanh giờ quen đã chắc). null = không chờ.</summary>
        public OwnerAct? Expecting;

        /// <summary>Tên + chuyện vui ở chỗ yêu thích (null = chưa có).</summary>
        public string FavPlace, FavMoment;
    }

    /// <summary>G113 · Bé đang nghĩ nước cờ ca-rô: bàn cờ nhỏ trong mây, ô đang ngó tới.</summary>
    public sealed class ThoughtBoard
    {
        public int[] Cells;

        /// <summary>Đang ngó ô nào (-1 = chưa), định vạch dấu gì (1 = X, 2 = O), đã quyết chưa.</summary>
        public int Look = -1, Mark = 1;
        public bool Chosen;
    }

    /// <summary>1 điều bé đang nghĩ: các hình, việc đang phân vân, câu bộ não AI viết.</summary>
    public sealed class PetThought
    {
        /// <summary>Khóa để không nghĩ đi nghĩ lại 1 điều ("drive:5", "felt:bath"...).</summary>
        public string Key;

        /// <summary>Vì sao → muốn gì (hình cuối là điều bé muốn / cảm thấy).</summary>
        public List<ThoughtPic> Pics = new List<ThoughtPic>();

        /// <summary>Đang phân vân giữa mấy việc (rỗng = không phân vân), đã chọn việc thứ mấy (-1 = chưa).</summary>
        public List<ThoughtPic> Options = new List<ThoughtPic>();
        public int Pick = -1;

        /// <summary>G113: đang nghĩ cờ (null = không). Có thì hiện bàn cờ nhỏ thay cho hàng hình.</summary>
        public ThoughtBoard Board;

        /// <summary>Điều bé nghĩ bằng chữ (bộ não AI viết). null = chỉ có hình.</summary>
        public string Words;

        /// <summary>"Chuyện lúc này" đưa cho bộ não AI.</summary>
        public string Facts;

        public VoiceMood Mood = VoiceMood.Talk;

        /// <summary>Câu nói đầu tiên của bé ở giai đoạn này (mây lấp lánh, ghi vào nhật ký).</summary>
        public bool First;

        /// <summary>Đã nghe bé nghĩ tiếp mấy lần (chạm mây).</summary>
        public int Depth;
    }

    /// <summary>Câu nói đầu tiên của bé ở mỗi giai đoạn lớn (bộ não AI viết), giữ làm kỷ niệm trong nhật ký.</summary>
    public sealed class PetSaying
    {
        public int Stage;
        public string Day;
        public float AgeDays;
        public string Text;
    }

    /// <summary>Kiểu mây riêng của từng bé theo tính cách bẩm sinh (nhịp nghĩ, độ nhún, cỡ).</summary>
    public struct ThoughtStyle
    {
        /// <summary>Nhịp chấm "đang nghĩ" + tốc độ hiện chữ (1 = thường).</summary>
        public float Tempo;

        /// <summary>Mây nhún nhảy / run rẩy cỡ nào (đơn vị UI) và nhanh cỡ nào.</summary>
        public float Sway, SwaySpeed;

        public float Size;
    }

    /// <summary>Luật của mây suy nghĩ (C# thuần, test được): lớn tới đâu nghĩ được tới đó, lý do lấy từ não của chính bé.</summary>
    public static class ThoughtRules
    {
        public const int MaxSayingChars = 100;

        /// <summary>Lý do / việc yếu hơn mức này thì coi như không có.</summary>
        public const float MinReason = 0.12f;

        private static int At(int stage) => Math.Max(0, Math.Min(4, stage));

        // ---- lớn dần ----

        private static readonly int[] Words = { 4, 7, 12, 16, 20 };
        private static readonly int[] PicsAt = { 1, 2, 3, 3, 3 };
        private static readonly int[] OptionsAt = { 0, 2, 3, 3, 3 };

        /// <summary>Bé ở giai đoạn này nói được tối đa mấy chữ 1 câu.</summary>
        public static int MaxWords(int stage) => Words[At(stage)];

        /// <summary>Mây có tối đa mấy hình (Baby: chỉ điều bé muốn; lớn hơn mới nối được "vì ... nên ...").</summary>
        public static int PicCount(int stage) => PicsAt[At(stage)];

        /// <summary>Cân nhắc được mấy việc 1 lúc (Baby: chưa biết phân vân).</summary>
        public static int OptionCount(int stage) => OptionsAt[At(stage)];

        private static readonly string[] StageLines =
        {
            "vừa mới nở, đang bập bẹ vài chữ rời, mới biết thích và sợ",
            "còn nhỏ xíu, nói câu rất ngắn, việc gì cũng lạ",
            "đang lớn, nói được trọn ý, biết so sánh mình thích gì hơn",
            "đã lớn, nói rõ ý, hay nhắc chuyện cũ với bạn",
            "trưởng thành nhất, nghĩ sâu, hiểu bạn và hay nghĩ cho bạn",
        };

        /// <summary>Bé lớn khôn cỡ nào (1 dòng trong hồ sơ gửi bộ não AI).</summary>
        public static string StageLine(int stage) => StageLines[At(stage)];

        /// <summary>
        /// Ngữ pháp 1 câu đúng sức của giai đoạn: còn bập bẹ (Baby, Child) thì ép luôn số chữ để model nhỏ không nói như người lớn;
        /// lớn hơn thì viết tự do rồi lọc bằng <see cref="Fit"/>.
        /// </summary>
        public static string LineGrammar(int stage)
        {
            if (At(stage) > (int)EvolutionStage.Child) return "line ::= [^\\n]+";
            int n = MaxWords(stage);
            var sb = new System.Text.StringBuilder("line ::= word");
            for (int i = 1; i < n; i++) sb.Append(" (\" \" word");
            for (int i = 1; i < n; i++) sb.Append(")?");
            return sb.Append("\nword ::= [^ \\n]+").ToString();
        }

        /// <summary>
        /// Câu dài hơn sức của bé: cắt ở chỗ ngắt câu gần nhất còn vừa (ít nhất 2 chữ). Không có chỗ ngắt thì bỏ (null), không cắt giữa câu.
        /// </summary>
        public static string Fit(string text, int stage)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            string[] words = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int max = MaxWords(stage);
            if (words.Length <= max) return string.Join(" ", words);
            for (int n = max; n >= 2; n--)
            {
                char last = words[n - 1][words[n - 1].Length - 1];
                if (last == '.' || last == '!' || last == '?' || last == ',' || last == '…')
                    return string.Join(" ", words, 0, n).TrimEnd(',');
            }
            return null;
        }

        // ---- kiểu riêng ----

        public static ThoughtStyle StyleOf(Personality p)
        {
            switch (p)
            {
                case Personality.Fiery: return new ThoughtStyle { Tempo = 1.5f, Sway = 4f, SwaySpeed = 4.6f, Size = 1.05f };
                case Personality.Playful: return new ThoughtStyle { Tempo = 1.35f, Sway = 7f, SwaySpeed = 3.6f, Size = 1.02f };
                case Personality.Shy: return new ThoughtStyle { Tempo = 0.8f, Sway = 1.6f, SwaySpeed = 9f, Size = 0.9f };
                case Personality.Proud: return new ThoughtStyle { Tempo = 0.95f, Sway = 1.5f, SwaySpeed = 1.4f, Size = 1.06f };
                case Personality.Lazy: return new ThoughtStyle { Tempo = 0.6f, Sway = 5f, SwaySpeed = 1f, Size = 1f };
                case Personality.Curious: return new ThoughtStyle { Tempo = 1.2f, Sway = 4f, SwaySpeed = 2.6f, Size = 1f };
                case Personality.Moody: return new ThoughtStyle { Tempo = 1.1f, Sway = 5f, SwaySpeed = 3.1f, Size = 0.97f };
                default: return new ThoughtStyle { Tempo = 0.9f, Sway = 3f, SwaySpeed = 1.8f, Size = 1f };
            }
        }

        /// <summary>Kiểu mây của bé chỉ biết dáng điệu (bé của bạn, G113): theo nét nổi nhất.</summary>
        public static Personality Leaning(Manner m)
        {
            if (m == null) return Personality.Calm;
            var by = new[] { (m.Energy, Personality.Playful), (m.Rival, Personality.Fiery), (m.Timid, Personality.Shy), (m.Lazy, Personality.Lazy), (m.Curious, Personality.Curious) };
            float best = 0.58f;
            Personality p = Personality.Calm;
            foreach ((float v, Personality kind) in by)
                if (v > best)
                {
                    best = v;
                    p = kind;
                }
            return p;
        }

        // ---- việc bé muốn ----

        /// <summary>Việc bé muốn thành hình.</summary>
        public static ThoughtPic PicOf(PetDrive d)
        {
            switch (d)
            {
                case PetDrive.GreetPlayer:
                case PetDrive.WatchPlayer: return ThoughtPic.Owner;
                case PetDrive.Nap: return ThoughtPic.Sleep;
                case PetDrive.WaitFood: return ThoughtPic.Food;
                case PetDrive.VisitPond: return ThoughtPic.Pond;
                case PetDrive.VisitFarm:
                case PetDrive.TendFarm: return ThoughtPic.Farm;
                case PetDrive.Sulk: return ThoughtPic.Hurt;
                case PetDrive.Shelter: return ThoughtPic.Home;
                case PetDrive.Groom: return ThoughtPic.Groom;
                case PetDrive.Prowl: return ThoughtPic.Watch;
                case PetDrive.Sunbathe:
                case PetDrive.SunPlay: return ThoughtPic.Sun;
                case PetDrive.Spar: return ThoughtPic.Claw;
                case PetDrive.Patrol: return ThoughtPic.Watch;
                case PetDrive.RainPlay: return ThoughtPic.Rain;
                case PetDrive.Shade: return ThoughtPic.Shade;
                case PetDrive.FavSpot: return ThoughtPic.Spot;
                case PetDrive.WaitWalk: return ThoughtPic.Walk;
                case PetDrive.HideBush: return ThoughtPic.Shade;
                default: return ThoughtPic.None;
            }
        }

        /// <summary>Việc bé muốn bằng lời (cho bộ não AI chọn). null = việc không đem ra cân nhắc.</summary>
        public static string LabelOf(PetDrive d, string favPlace = null)
        {
            switch (d)
            {
                case PetDrive.GreetPlayer: return "chạy lại đón bạn";
                case PetDrive.WatchPlayer: return "ra ngồi cạnh bạn";
                case PetDrive.Nap: return "ngủ một giấc";
                case PetDrive.WaitFood: return "ra chòi ăn ngóng cơm";
                case PetDrive.VisitPond: return "ra bờ hồ";
                case PetDrive.VisitFarm: return "ra vườn rau";
                case PetDrive.Sulk: return "ra góc vườn ngồi dỗi";
                case PetDrive.Shelter: return "chạy vào chỗ trú mưa";
                case PetDrive.Groom: return "ngồi chải lông";
                case PetDrive.Prowl: return "đi rình một vòng trong tối";
                case PetDrive.Sunbathe: return "nằm phơi nắng";
                case PetDrive.Spar: return "ra cào móng";
                case PetDrive.Patrol: return "đi một vòng canh vườn";
                case PetDrive.RainPlay: return "chạy ra nghịch mưa";
                case PetDrive.Shade: return "tìm bóng râm nằm";
                case PetDrive.SunPlay: return "chạy nhảy ngoài nắng";
                case PetDrive.FavSpot: return "ra " + (string.IsNullOrEmpty(favPlace) ? "chỗ yêu thích" : favPlace);
                case PetDrive.WaitWalk: return "ra cổng chờ đi dạo";
                default: return null;
            }
        }

        // ---- vì sao ----

        private static string WhenOf(HabitCue c)
        {
            switch (c)
            {
                case HabitCue.Dawn: return "sáng sớm";
                case HabitCue.Midday: return "buổi trưa";
                case HabitCue.Afternoon: return "buổi chiều";
                case HabitCue.Evening: return "buổi tối";
                case HabitCue.Night: return "đêm khuya";
                case HabitCue.AfterMeal: return "ăn xong";
                case HabitCue.AfterBath: return "tắm xong";
                case HabitCue.AfterPlay: return "chơi xong";
                case HabitCue.PlayerHere: return "bạn tới";
                default: return "trời mưa";
            }
        }

        private static ThoughtPic PicOf(HabitCue c)
        {
            switch (c)
            {
                case HabitCue.Dawn: return ThoughtPic.Sun;
                case HabitCue.Evening:
                case HabitCue.Night: return ThoughtPic.Night;
                case HabitCue.AfterMeal: return ThoughtPic.Food;
                case HabitCue.AfterBath: return ThoughtPic.Bath;
                case HabitCue.AfterPlay: return ThoughtPic.Ball;
                case HabitCue.PlayerHere: return ThoughtPic.Owner;
                case HabitCue.Rain: return ThoughtPic.Rain;
                default: return ThoughtPic.Clock;
            }
        }

        private static ThoughtPic PicOfMoment(string moment)
        {
            if (string.IsNullOrEmpty(moment)) return ThoughtPic.Love;
            if (moment.Contains("ăn")) return ThoughtPic.Food;
            if (moment.Contains("chơi")) return ThoughtPic.Ball;
            return ThoughtPic.Love;
        }

        private static string MoodText(MindsetKind k)
        {
            switch (k)
            {
                case MindsetKind.Cuddly: return "bé đang muốn được cưng";
                case MindsetKind.Curious: return "bé đang tò mò";
                case MindsetKind.Sleepy: return "bé đang lơ mơ buồn ngủ";
                case MindsetKind.Playful: return "bé đang ham chơi";
                case MindsetKind.Watchful: return "bé đang cảnh giác";
                case MindsetKind.Grumpy: return "bé đang hơi cáu";
                case MindsetKind.Hungry: return "bé đang thèm ăn";
                default: return "bé đang thấy dễ chịu";
            }
        }

        private static ThoughtPic PicOf(MindsetKind k)
        {
            switch (k)
            {
                case MindsetKind.Sleepy: return ThoughtPic.Sleep;
                case MindsetKind.Hungry: return ThoughtPic.Food;
                case MindsetKind.Grumpy: return ThoughtPic.Hurt;
                case MindsetKind.Playful: return ThoughtPic.Ball;
                case MindsetKind.Watchful: return ThoughtPic.Watch;
                case MindsetKind.Curious: return ThoughtPic.Star;
                default: return ThoughtPic.Love;
            }
        }

        private static PetDrive? DriveOf(OwnerAct a)
        {
            switch (a)
            {
                case OwnerAct.Feed: return PetDrive.WaitFood;
                case OwnerAct.Bath: return PetDrive.VisitPond;
                case OwnerAct.Play: return PetDrive.WatchPlayer;
                case OwnerAct.Walk: return PetDrive.WaitWalk;
                default: return null;
            }
        }

        private static string ExpectText(OwnerAct a)
        {
            switch (a)
            {
                case OwnerAct.Feed: return "sắp tới giờ bạn hay cho bé ăn";
                case OwnerAct.Bath: return "sắp tới giờ bạn hay tắm cho bé";
                case OwnerAct.Play: return "sắp tới giờ bạn hay chơi với bé";
                default: return "sắp tới giờ bạn hay dẫn bé đi dạo";
            }
        }

        /// <summary>
        /// Vì sao bé muốn làm `d` lúc này: mọi lý do tìm thấy trong não của bé, mạnh nhất trước. Cùng 1 việc mà 2 bé nuôi khác nhau thì
        /// lý do khác nhau (bé này vì quen giờ, bé kia vì đói). Luôn có ít nhất 1 lý do (tâm trạng lúc này).
        /// </summary>
        public static List<ThoughtReason> Explain(PetDrive d, ThoughtContext c)
        {
            var list = new List<ThoughtReason>();
            RecallData r = c?.Recall;
            if (r == null)
            {
                list.Add(new ThoughtReason(ThoughtWhy.Mood, ThoughtPic.Love, MoodText(MindsetKind.Cozy), MinReason));
                return list;
            }
            void Add(ThoughtWhy w, ThoughtPic pic, string text, float weight)
            {
                if (weight >= MinReason) list.Add(new ThoughtReason(w, pic, text, weight));
            }
            float T(TraitKind k) => c.Traits != null && (int)k < c.Traits.Count ? c.Traits[(int)k] : 0.5f;
            Quirks q = r.Quirks ?? new Quirks();
            DriveContext n = c.Now;

            if (c.Expecting.HasValue && DriveOf(c.Expecting.Value) == d) Add(ThoughtWhy.Expect, ThoughtPic.Clock, ExpectText(c.Expecting.Value), 1f);

            OwnHabit habit = null;
            foreach (HabitCue cue in RecallRules.CuesNow(n, r, c.Utc))
            {
                OwnHabit h = RecallRules.HabitOf(r, cue, d);
                if (h != null && (habit == null || h.Strength > habit.Strength)) habit = h;
            }
            if (habit != null && habit.Strength >= 0.25f)
                Add(ThoughtWhy.Habit, PicOf(habit.Cue), "cứ " + WhenOf(habit.Cue) + " là bé quen làm vậy" + (habit.Reps >= 5 ? ", đã " + habit.Reps + " lần rồi" : ""),
                    0.3f + 0.75f * habit.Strength);

            float owner = RecallRules.Affinity(r, "player");
            Association bath = RecallRules.Bond(r, "act:bath");
            bool night = n.Hour >= 19 || n.Hour < 5;
            float[] want = r.Desire != null && r.Desire.Count == 5 ? r.Desire.ToArray() : null;
            float Dream(AdultForm f) => ElementDesire.Pull(want, ElementScale.Index(f));
            void Longing(AdultForm f) => Add(ThoughtWhy.Dream, ThoughtPic.Star, "tự trong lòng bé cứ thấy muốn vậy", 0.7f * Dream(f));

            switch (d)
            {
                case PetDrive.Nap:
                    Add(ThoughtWhy.Body, ThoughtPic.Sleep, n.Energy < 40f ? "mắt bé díu lại rồi" : "người bé hơi mệt", 0.9f * (1f - n.Energy / 85f));
                    Add(ThoughtWhy.Born, ThoughtPic.Love, "bé vốn mê ngủ", 0.45f * q.Napper);
                    if (n.SinceMealMin >= 0 && n.SinceMealMin < 25) Add(ThoughtWhy.Event, ThoughtPic.Food, "bé vừa ăn no", 0.4f);
                    break;
                case PetDrive.WaitFood:
                    Add(ThoughtWhy.Body, ThoughtPic.Food, n.Satiety < 35f ? "bụng bé đang sôi" : "bụng bé hơi đói", 0.9f * (1f - n.Satiety / 75f));
                    Add(ThoughtWhy.Born, ThoughtPic.Love, "bé ham ăn", 0.7f * (T(TraitKind.Greedy) - 0.5f) + 0.1f);
                    break;
                case PetDrive.VisitPond:
                    if (bath != null && bath.Affinity > 0.15f) Add(ThoughtWhy.Event, ThoughtPic.Bath, "bé nhớ những lần được bạn tắm mát", 0.25f + 0.6f * bath.Affinity);
                    Add(ThoughtWhy.Born, ThoughtPic.Love, "bé mê nghịch nước", 0.55f * q.WaterLove);
                    Longing(AdultForm.Water);
                    break;
                case PetDrive.VisitFarm:
                    Add(ThoughtWhy.Place, ThoughtPic.Memory, "bé nhớ mấy cây rau ngoài đó", 0.7f * Math.Max(0f, RecallRules.Affinity(r, "spot:" + (int)PetSpot.Farm)));
                    Add(ThoughtWhy.Born, ThoughtPic.Star, "bé tò mò xem cây lớn tới đâu", 0.5f * T(TraitKind.Curious));
                    break;
                case PetDrive.Groom:
                    Add(ThoughtWhy.Born, ThoughtPic.Love, "bé ưa sạch sẽ", 0.5f * q.Groomer);
                    if (n.SinceMealMin >= 0 && n.SinceMealMin < 15) Add(ThoughtWhy.Event, ThoughtPic.Food, "bé vừa ăn xong, mép còn dính", 0.45f);
                    break;
                case PetDrive.GreetPlayer:
                case PetDrive.WatchPlayer:
                    if (owner < 0.05f) Add(ThoughtWhy.Owner, ThoughtPic.Watch, "bé chưa quen bạn, chỉ dám ngó xem bạn làm gì", 0.35f);
                    else Add(ThoughtWhy.Owner, ThoughtPic.Love, owner > 0.5f ? "ở cạnh bạn bé thấy yên tâm nhất" : "bé bắt đầu thích ở gần bạn", 0.2f + 0.55f * owner);
                    Add(ThoughtWhy.Born, ThoughtPic.Love, "bé hay quấn bạn", 1.2f * (T(TraitKind.Clingy) - 0.5f));
                    if (c.Utc > r.LastAttentionUtc && r.LastAttentionUtc != default && (c.Utc - r.LastAttentionUtc).TotalMinutes > 5)
                        Add(ThoughtWhy.Event, ThoughtPic.Clock, "nãy giờ bạn chưa ngó tới bé", 0.5f);
                    break;
                case PetDrive.Sulk:
                    Add(ThoughtWhy.Event, ThoughtPic.Hurt, RecallRules.Activation(r, Stimulus.WokenByPlayer, c.Utc) > 0.2f ? "bé đang ngủ ngon thì bị gọi dậy"
                        : RecallRules.Activation(r, Stimulus.Petted, c.Utc) > 0.5f ? "bạn vuốt hơi nhiều" : "bé đang không vui", 0.6f);
                    break;
                case PetDrive.Shelter:
                    Add(ThoughtWhy.Weather, ThoughtPic.Rain, RecallRules.Affinity(r, "rain") < -0.1f ? "bé sợ mưa" : "trời mưa ướt hết lông", 0.7f);
                    break;
                case PetDrive.RainPlay:
                    Add(ThoughtWhy.Weather, ThoughtPic.Rain, "trời đang mưa, bé mê nước", 0.6f + 0.2f * q.WaterLove);
                    Longing(AdultForm.Water);
                    break;
                case PetDrive.Shade:
                    Add(ThoughtWhy.Weather, ThoughtPic.Sun, "nắng gắt quá", 0.6f);
                    break;
                case PetDrive.Sunbathe:
                case PetDrive.SunPlay:
                    if (!night) Add(ThoughtWhy.Weather, ThoughtPic.Sun, "nắng đang ấm", 0.3f);
                    Add(ThoughtWhy.Born, ThoughtPic.Love, "bé là bé dậy sớm, thích nắng", 0.45f * (1f - q.Chronotype));
                    Longing(AdultForm.Light);
                    break;
                case PetDrive.Prowl:
                    if (night) Add(ThoughtWhy.Born, ThoughtPic.Night, "bé là cú đêm, trời tối là tỉnh táo", 0.65f * q.Chronotype);
                    Longing(AdultForm.Shadow);
                    break;
                case PetDrive.Spar:
                    Add(ThoughtWhy.Born, ThoughtPic.Won, "bé hiếu thắng, muốn móng thật sắc", 0.9f * (T(TraitKind.Competitive) - 0.35f));
                    if (RecallRules.Activation(r, Stimulus.Won, c.Utc) > 0.2f) Add(ThoughtWhy.Event, ThoughtPic.Won, "bé vừa thắng trận, còn hăng", 0.7f);
                    if (RecallRules.Activation(r, Stimulus.Lost, c.Utc) > 0.2f) Add(ThoughtWhy.Event, ThoughtPic.Hurt, "bé vừa thua trận, muốn tập thêm", 0.75f);
                    Add(ThoughtWhy.Born, ThoughtPic.Ball, "chân tay bé ngứa ngáy", 0.35f * q.Restless);
                    Longing(AdultForm.Fire);
                    break;
                case PetDrive.Patrol:
                    Add(ThoughtWhy.Born, ThoughtPic.Home, "bé thích mọi thứ đúng chỗ cũ", 0.45f * q.Routine);
                    Longing(AdultForm.Steel);
                    break;
                case PetDrive.FavSpot:
                    Add(ThoughtWhy.Place, PicOfMoment(c.FavMoment), string.IsNullOrEmpty(c.FavMoment) ? "đó là chỗ ruột của bé" : "ở đó bé từng " + c.FavMoment, 0.8f);
                    break;
                case PetDrive.WaitWalk:
                    Add(ThoughtWhy.Owner, ThoughtPic.Love, "bé mong được đi với bạn", 0.3f + 0.4f * Math.Max(0f, owner));
                    break;
            }
            MindsetKind mood = r.Mindset != null && c.Utc < r.Mindset.UntilUtc ? r.Mindset.Kind : MindsetKind.Cozy;
            list.Add(new ThoughtReason(ThoughtWhy.Mood, PicOf(mood), MoodText(mood), MinReason + (mood == MindsetKind.Cozy ? 0f : 0.1f)));
            list.Sort((a, b) => b.Weight.CompareTo(a.Weight));
            return list;
        }

        /// <summary>
        /// Chuỗi hình của 1 ý muốn, vừa sức giai đoạn: Baby chỉ thấy điều bé muốn; Child thêm lý do mạnh nhất; Teen trở lên thêm lý do thứ hai.
        /// Không lặp 1 hình 2 lần.
        /// </summary>
        public static List<ThoughtPic> Chain(PetDrive d, IList<ThoughtReason> why, int stage)
        {
            ThoughtPic want = PicOf(d);
            var pics = new List<ThoughtPic>();
            if (want == ThoughtPic.None) return pics;
            int room = PicCount(stage) - 1;
            if (why != null)
                foreach (ThoughtReason r in why)
                {
                    if (pics.Count >= room) break;
                    if (r.Pic == ThoughtPic.None || r.Pic == want || pics.Contains(r.Pic)) continue;
                    if (pics.Count > 0 && r.Why == ThoughtWhy.Mood) break;   // đã có lý do thật thì khỏi kể tâm trạng chung chung
                    pics.Add(r.Pic);
                }
            pics.Reverse();   // lý do chính nằm sát điều bé muốn
            pics.Add(want);
            return pics;
        }

        /// <summary>"Chuyện lúc này" của 1 ý muốn, kể cho bộ não AI.</summary>
        public static string Facts(PetDrive d, IList<ThoughtReason> why, string favPlace)
        {
            string label = LabelOf(d, favPlace);
            if (label == null) return null;
            string text = "Bé tự nhiên muốn " + label;
            if (why != null && why.Count > 0)
            {
                text += ", vì " + why[0].Text;
                if (why.Count > 1 && why[1].Why != ThoughtWhy.Mood && why[1].Text != why[0].Text) text += " và " + why[1].Text;
            }
            return text + ".";
        }

        // ---- cảm thấy thế nào với việc vừa xảy ra ----

        /// <summary>Việc vừa xảy ra thành hình. None = không đáng nghĩ.</summary>
        public static ThoughtPic PicOf(Stimulus s)
        {
            switch (s)
            {
                case Stimulus.Fed:
                case Stimulus.FedFavorite:
                case Stimulus.Ate: return ThoughtPic.Food;
                case Stimulus.Bathed: return ThoughtPic.Bath;
                case Stimulus.Petted:
                case Stimulus.Carried:
                case Stimulus.Called:
                case Stimulus.WishMet: return ThoughtPic.Owner;
                case Stimulus.Played: return ThoughtPic.Ball;
                case Stimulus.WokenByPlayer: return ThoughtPic.Sleep;
                case Stimulus.RainStarted: return ThoughtPic.Rain;
                case Stimulus.Ignored: return ThoughtPic.Clock;
                case Stimulus.Won:
                case Stimulus.Lost: return ThoughtPic.Won;
                default: return ThoughtPic.None;
            }
        }

        private static string DidText(Stimulus s, bool good)
        {
            switch (s)
            {
                case Stimulus.Fed: return "Bạn vừa cho bé ăn";
                case Stimulus.FedFavorite: return "Bé vừa được ăn món bé mê";
                case Stimulus.Ate: return good ? "Bé vừa được ăn" : "Bé vừa phải ăn món không hợp khẩu vị";
                case Stimulus.Bathed: return good ? "Bạn vừa tắm cho bé, bé thích nước" : "Bạn vừa tắm cho bé mà bé sợ nước";
                case Stimulus.Petted: return good ? "Bạn đang vuốt ve bé" : "Bạn vuốt bé hơi nhiều";
                case Stimulus.Carried: return good ? "Bạn vừa bế bé lên, bé thích" : "Bạn vừa bế bé lên mà bé không thích";
                case Stimulus.Called: return good ? "Bạn vừa khen bé" : "Bạn vừa mắng bé";
                case Stimulus.WishMet: return "Bạn vừa hiểu ý và chiều bé";
                case Stimulus.Played: return "Bạn vừa chơi với bé";
                case Stimulus.WokenByPlayer: return "Bé đang ngủ ngon thì bị bạn gọi dậy";
                case Stimulus.RainStarted: return good ? "Trời vừa đổ mưa, bé thích mưa" : "Trời vừa đổ mưa, bé ghét bị ướt";
                case Stimulus.Ignored: return "Bạn ở đây mà lâu rồi chưa ngó tới bé";
                case Stimulus.Won: return "Bé vừa thắng trận";
                case Stimulus.Lost: return "Bé vừa thua trận";
                default: return null;
            }
        }

        /// <summary>
        /// Bé nghĩ gì về việc vừa xảy ra: [việc] → [thích / không thích], kèm đã gặp mấy lần. Cùng 1 lần tắm mà bé mê nước thấy tim,
        /// bé sợ nước thấy tim nứt. null = không đáng nghĩ.
        /// </summary>
        public static PetThought Feel(Stimulus s, float valence, Association bond, int stage)
        {
            ThoughtPic what = PicOf(s);
            string did = DidText(s, valence >= 0f);
            if (what == ThoughtPic.None || did == null || Math.Abs(valence) < 0.25f) return null;
            bool good = valence > 0f;
            var t = new PetThought { Key = "felt:" + s, Mood = good ? VoiceMood.Happy : VoiceMood.Grumble };
            if (PicCount(stage) > 1) t.Pics.Add(what);
            t.Pics.Add(good ? ThoughtPic.Love : ThoughtPic.Hurt);
            string more = "";
            if (bond != null && bond.Count >= 4)   // đã gặp nhiều lần: bé so với những lần trước
            {
                more = bond.Affinity > 0.35f ? " Lần nào như vậy bé cũng thích." : bond.Affinity < -0.2f ? " Lần nào như vậy bé cũng không chịu nổi."
                     : good ? " Trước đây bé không thích lắm, giờ thấy cũng hay." : " Bình thường bé vẫn thích mà.";
            }
            t.Facts = did + "." + more + " Bé nghĩ thầm về chuyện đó.";
            return t;
        }

        // ---- câu đầu tiên của mỗi giai đoạn ----

        public static PetSaying SayingOf(BrainData b, int stage)
        {
            if (b?.Sayings == null) return null;
            foreach (PetSaying s in b.Sayings)
                if (s != null && s.Stage == stage) return s;
            return null;
        }

        /// <summary>Bé vừa lên giai đoạn này (hoặc lần đầu có bộ não AI) mà chưa nói câu nào của giai đoạn: kể gì cho bộ não AI.</summary>
        public static string FirstFacts(BrainData b, int stage, BrainMemory memory)
        {
            bool never = b?.Sayings == null || b.Sayings.Count == 0;
            if (At(stage) == 0) return "Đây là lần đầu tiên trong đời bé cất được thành lời. Bé nhìn thấy bạn.";
            string t = never ? "Lâu nay bé chỉ biết kêu, hôm nay lần đầu tiên bé nói được thành lời với bạn."
                             : "Bé vừa lớn thêm một bậc, đây là câu đầu tiên bé nói với bạn từ lúc lớn.";
            string now = BrainRules.Describe(b, 2);
            if (!string.IsNullOrEmpty(now)) t += " Giờ bé " + now + ".";
            if (memory != null && !string.IsNullOrEmpty(memory.Text)) t += " Bé nhớ: " + memory.Text + ".";
            return t;
        }

        /// <summary>Ghi câu đầu tiên của giai đoạn (mỗi giai đoạn 1 câu, giữ câu đã có).</summary>
        public static bool KeepSaying(BrainData b, int stage, string text, string day, float ageDays)
        {
            string s = BrainRules.Clean(text, MaxSayingChars);
            if (b == null || s == null || SayingOf(b, stage) != null) return false;
            if (b.Sayings == null) b.Sayings = new List<PetSaying>();
            b.Sayings.Add(new PetSaying { Stage = At(stage), Day = day, AgeDays = (float)Math.Round(Math.Max(0f, ageDays), 1), Text = s });
            b.Sayings.Sort((x, y) => x.Stage.CompareTo(y.Stage));
            return true;
        }

        /// <summary>Bé lớn đã đủ trí nhớ: nghe bé nghĩ tiếp (chạm mây) thì nối với 1 chuyện cũ. Bé nhỏ thì chỉ nói thêm điều đang thấy.</summary>
        public static string DeeperFacts(PetThought t, BrainMemory memory, int stage)
        {
            string s = t?.Facts ?? "";
            if (!string.IsNullOrEmpty(t?.Words)) s += " Bé vừa nghĩ: " + t.Words.TrimEnd('.', '!', '?', ' ') + ".";
            if (At(stage) >= (int)EvolutionStage.Teen && memory != null && !string.IsNullOrEmpty(memory.Text))
                s += " Bé chợt nhớ: " + memory.Text.TrimEnd('.', ' ') + ".";
            return s + " Bạn ghé tai nghe, bé nghĩ tiếp một điều khác.";
        }

        public static void Fix(BrainData b)
        {
            if (b.Sayings == null) b.Sayings = new List<PetSaying>();
            b.Sayings.RemoveAll(s => s == null || string.IsNullOrEmpty(s.Text) || s.Stage < 0 || s.Stage > 4);
            while (b.Sayings.Count > 5) b.Sayings.RemoveAt(b.Sayings.Count - 1);
        }
    }
}
