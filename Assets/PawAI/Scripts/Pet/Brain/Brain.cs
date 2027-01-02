using System;
using System.Collections.Generic;
using System.Globalization;

namespace PawAI.Pet
{
    /// <summary>
    /// 7 tính nết của bé (Phase 14.1), mỗi tính 0..1. Khởi đầu theo tính cách bẩm sinh (gene), rồi đổi chậm theo cách bạn nuôi:
    /// hay chơi thì ham chơi hơn, hay đi dạo thì tò mò + dạn dĩ hơn, hay vuốt ve thì bám bạn hơn, thắng trận thì hiếu thắng hơn...
    /// </summary>
    public enum TraitKind { Playful = 0, Brave = 1, Clingy = 2, Greedy = 3, Competitive = 4, Curious = 5, Lazy = 6 }

    /// <summary>Việc bạn làm với bé (bé đếm để biết thói quen của bạn).</summary>
    public enum ActivityKind { Feed = 0, Bath = 1, Cuddle = 2, Play = 3, Walk = 4, Train = 5, Fight = 6, Cook = 7, Trick = 8, Wish = 9 }

    /// <summary>1 điều bé nhớ (luật ghi hoặc bộ não LLM rút ra khi ngẫm lại cuối ngày).</summary>
    public sealed class BrainMemory
    {
        public string Day;
        public string Text;

        /// <summary>Quan trọng cỡ nào (đầy sổ thì quên điều nhẹ nhất trước).</summary>
        public int Weight = 1;
    }

    /// <summary>Brain thêm 2: chuyện cũ bé đã kể (để khỏi kể lại liền).</summary>
    public sealed class ToldStory
    {
        public string Day;
        public string Text;
    }

    /// <summary>1 câu bé nghĩ sẵn (bộ não LLM viết theo lúc: rảnh, được cho ăn, trời mưa...). Cue = <see cref="MindCue"/>.</summary>
    public sealed class BrainThought
    {
        public int Cue;
        public string Text;
    }

    /// <summary>1 trận bé nhớ (trận gần nhất cuối danh sách).</summary>
    public sealed class FightLog
    {
        public string Day;
        public int Mode;
        public string Foe;
        public int FoeElement;
        public bool Won;

        /// <summary>Bé tự đánh (chế độ Tự đánh) hay bạn điều khiển.</summary>
        public bool Auto;

        /// <summary>Máu còn lại khi hết trận (0..1).</summary>
        public float HpLeft;

        public int Hits, Taken, Guards, Parries, Ultimates;

        /// <summary>Phase 16.4: số đòn né / nhảy qua được, số lần né đẹp, số đòn có tên ra được.</summary>
        public int Dodges, PerfectDodges, Named;
    }

    /// <summary>Tình huống trong trận (để học bạn làm gì lúc nào).</summary>
    public enum CombatSituation { Neutral = 0, FoeWindup = 1, LowHp = 2, FoeLowHp = 3, RageFull = 4, AfterGuard = 5 }

    /// <summary>Việc bạn làm trong 1 tình huống: chờ, cắn / húc / chiêu hệ / tuyệt chiêu, đỡ; Phase 16.4 thêm né sang bên, nhảy.</summary>
    public enum CombatAction { Wait = 0, Quick = 1, Heavy = 2, Special = 3, Ultimate = 4, Guard = 5, Dodge = 6, Jump = 7 }

    /// <summary>
    /// Trí nhớ trận đấu của bé (Phase 14.2): bé quan sát bạn điều khiển rồi đếm "lúc nào bạn làm gì" (trận gần đây đếm nặng hơn),
    /// nhịp ra đòn, phản xạ đỡ, độ vuốt đẹp. Chế độ Tự đánh dùng trí nhớ này để đánh giống bạn.
    /// </summary>
    public sealed class CombatMemory
    {
        public const int Situations = 6;

        /// <summary>8 việc (Phase 16.4 thêm né, nhảy). File cũ có OldActions việc: BrainRules.Fix chuyển sang bố cục mới.</summary>
        public const int Actions = 8;
        public const int OldActions = 6;

        /// <summary>Số lần [tình huống × Actions + việc]. Mỗi trận mới, số cũ nhân DecayPerFight (trận gần quan trọng hơn).</summary>
        public List<float> Counts = new List<float>();

        /// <summary>Nhịp chờ: rảnh tay bao lâu thì bạn ra đòn kế (giây, trung bình). 0 = vuốt dồn sẵn, rảnh là đánh.</summary>
        public float Gap = 0.3f;

        /// <summary>Phản xạ đỡ: giây từ lúc đối thủ bắt đầu vung đòn tới lúc bạn vuốt đỡ.</summary>
        public float React = 0.35f;

        /// <summary>Hệ số vuốt trung bình (0,7..1,3) — bé tự đánh vuốt kém bạn một chút.</summary>
        public float Quality = 1f;

        /// <summary>0..1: bạn hay canh đỡ sát đòn (để phản đòn) không.</summary>
        public float ParryAim;

        /// <summary>Phase 16.4 — 0..1: bạn hay né sát lúc đòn tới (né đẹp) không.</summary>
        public float DodgeAim;

        /// <summary>Phase 16.4 — 0..1: nhảy xong bạn hay bổ xuống không.</summary>
        public float JumpDive = 0.6f;

        /// <summary>Số quyết định bé đã học được (ít quá thì bé đánh theo bản năng là chính).</summary>
        public int Samples;

        public int Fights, Wins, AutoFights, AutoWins;

        /// <summary>Các trận gần nhất (tối đa BrainRules.MaxFights).</summary>
        public List<FightLog> Recent = new List<FightLog>();
    }

    /// <summary>
    /// Chiến thuật cho 1 trận (bộ não LLM lập trước trận, hoặc luật tự tính khi không có mạng). Chế độ Tự đánh làm theo.
    /// </summary>
    public sealed class BattlePlan
    {
        /// <summary>0..1: 0 = đánh thưa, chắc chắn; 1 = lao vào đánh dồn.</summary>
        public float Aggression = 0.5f;

        /// <summary>0..1: hay đỡ cỡ nào khi thấy đối thủ vung đòn.</summary>
        public float Guard = 0.5f;

        /// <summary>0..1: thích dùng chiêu riêng (vuốt V) cỡ nào.</summary>
        public float Special = 0.3f;

        /// <summary>Giữ Tuyệt chiêu tới lúc đối thủ yếu máu (thay vì đầy Nộ là xả).</summary>
        public bool HoldUltimate;

        /// <summary>Canh đỡ sát đòn để phản đòn (khó hơn nhưng lời hơn).</summary>
        public bool Parry;

        /// <summary>Chiến thuật bằng lời của bé (hiện ở màn đấu), vd "Đỡ đòn mạnh của nó rồi phản đòn!".</summary>
        public string Tactic;

        /// <summary>Câu hô trước trận.</summary>
        public string Shout;

        /// <summary>Do bộ não LLM lập (false = luật tự tính).</summary>
        public bool FromMind;

        public BattlePlan Clone() => (BattlePlan)MemberwiseClone();
    }

    /// <summary>
    /// Hồ sơ bộ não riêng của 1 bé (Phase 14): tính nết, thói quen của bạn mà bé nhận ra, điều bé nhớ, bé tự giới thiệu,
    /// câu nghĩ sẵn, trí nhớ trận đấu, chiến thuật gần nhất. Nằm trong PetData (file lưu bản 11) — mỗi bé 1 bộ não,
    /// bé mất thì bộ não mất theo (bia mộ giữ lời tự giới thiệu cuối cùng).
    /// </summary>
    /// <summary>
    /// Điều bé mong nhất trong ngày (Phase 14.5): mỗi sáng bé tự chọn 1 việc trong danh sách việc làm được hôm nay
    /// (luật chọn theo tính nết + thói quen + trời; có bộ não AI thì AI chọn + nói vì sao). Luật thực hiện: điều bé đòi đầu tiên
    /// trong ngày là nó, sau đó bé hay đòi nó hơn tới khi bạn chiều bé (qua bong bóng mong muốn hoặc làm luôn).
    /// </summary>
    public sealed class DayIntent
    {
        public string Day;

        /// <summary>Loại mong muốn (WishKind 0..8). -1 = hôm nay không có gì để mong.</summary>
        public int Kind = -1;

        /// <summary>Quả / đồ chơi / món / trò cụ thể (-1 = loại nào cũng được).</summary>
        public int Value = -1;

        /// <summary>"đi dạo", "ăn dâu tây"... (câu "Hôm nay mình muốn ...!").</summary>
        public string Label;

        /// <summary>Vì sao bé mong điều này (bộ não AI viết, hoặc luật ghi cho bảng DEV; bé chỉ nói câu của bộ não AI).</summary>
        public string Reason;

        /// <summary>Bộ não AI chọn (false = luật chọn).</summary>
        public bool FromMind;

        /// <summary>Đang chờ bộ não AI chọn (chưa dùng).</summary>
        public bool Pending;

        /// <summary>Bạn đã chiều bé điều này hôm nay.</summary>
        public bool Done;

        /// <summary>Hôm qua bé mong gì, có được chiều không (để hôm nay đổi món / nhắc lại).</summary>
        public int PrevKind = -1;
        public string PrevLabel;
        public bool PrevDone;
    }

    public sealed class BrainData
    {
        /// <summary>7 tính nết theo thứ tự TraitKind.</summary>
        public List<float> Traits = new List<float>();

        /// <summary>Tính nết đã đổi bao nhiêu hôm nay (mỗi tính có trần mỗi ngày: bé không đổi tính chóng mặt).</summary>
        public string DriftDay;
        public List<float> DriftToday = new List<float>();

        /// <summary>Bạn hay ghé vườn giờ nào / hay cho ăn giờ nào (24 ô theo giờ trên máy).</summary>
        public List<int> VisitHours = new List<int>();
        public List<int> FeedHours = new List<int>();

        /// <summary>Số lần mỗi việc bạn làm với bé (thứ tự ActivityKind).</summary>
        public List<int> Activities = new List<int>();

        public DateTime LastVisitUtc;

        /// <summary>Lần cuối bạn rời vườn (thoát / ẩn app). Brain thêm 1: bạn vắng bao lâu thì bé đón kiểu gì.</summary>
        public DateTime LastSeenUtc;
        public string LastVisitDay;
        public int VisitDays;

        // ---- Brain thêm 2 · bé kể chuyện cũ + giấc mơ ----

        /// <summary>Chuyện cũ đã kể gần đây.</summary>
        public List<ToldStory> Retold = new List<ToldStory>();
        public string StoryDay;
        public int StoriesToday;
        public DateTime LastStoryUtc;

        /// <summary>Giấc mơ đêm qua chưa kể (-1 = không có), mơ lúc nào.</summary>
        public int DreamPending = -1;
        public DateTime DreamUtc;

        /// <summary>Brain thêm 4: tính nết vừa đổi hẳn theo cách bạn đối xử, bé chưa kịp nói ra ("chuyện lúc này" cho LLM).</summary>
        public string PendingGrowth;

        /// <summary>Bé tự giới thiệu mình (bộ não LLM viết lại mỗi lần ngẫm; chưa có thì luật viết).</summary>
        public string SelfSummary;

        public List<BrainMemory> Memories = new List<BrainMemory>();

        /// <summary>Câu bé nghĩ sẵn + lúc nghĩ (cũ quá thì nghĩ lại).</summary>
        public List<BrainThought> Thoughts = new List<BrainThought>();
        public DateTime ThoughtsUtc;

        /// <summary>Ngày (yyyy-MM-dd) bé đã ngẫm lại gần nhất (trang nhật ký đã viết lại bằng bộ não LLM).</summary>
        public string ReflectDay;

        /// <summary>Trang nhật ký đang nhờ AI viết lại + số lần đã thử (app bị tắt giữa chừng thì lần mở sau thử tiếp, tối đa 2 lần).</summary>
        public string ReflectTryDay;
        public int ReflectTries;

        public CombatMemory Combat = new CombatMemory();

        /// <summary>Chiến thuật trận gần nhất (null = chưa có).</summary>
        public BattlePlan Plan;

        /// <summary>Điều bé mong nhất hôm nay (Phase 14.5, null = chưa chọn).</summary>
        public DayIntent Intent;

        /// <summary>Đếm lượt nhờ bộ não LLM hôm nay (giới hạn mỗi ngày cho đỡ tốn pin).</summary>
        public string MindDay;
        public int MindCallsToday;
        public int MindCallsTotal;

        /// <summary>Phase 22 (G40): trí nhớ tạm thời + cảm giác thích / ghét + thói quen riêng + nét bẩm sinh (lớp phản ứng).</summary>
        public RecallData Recall = new RecallData();

        // ---- Phase 27 · Brain v2 (mốc 1) ----

        /// <summary>Bản não (0 = trước Phase 27, đọc vào thì nâng lên BrainRules.CurrentVersion).</summary>
        public int Version;

        /// <summary>Loài của bộ não sơ sinh (mã enum Species): mỗi loài 1 cách học riêng (SpeciesMind).</summary>
        public int Species;

        /// <summary>Bé tự học lịch của chủ (48 ô nửa giờ × 8 việc, phai dần).</summary>
        public OwnerModel Owner = new OwnerModel();

        /// <summary>7 ngày gần nhất bé nhớ rõ (cũ nhất trước).</summary>
        public List<DayLog> Days = new List<DayLog>();

        /// <summary>Cách chủ dạy bé đánh khi săn quái (mốc 3).</summary>
        public HuntStyle Hunt = new HuntStyle();

        /// <summary>Bé tin chủ bao nhiêu (0..1): chủ đến đúng giờ bé chờ thì tăng, để bé chờ hụt thì giảm.</summary>
        public float Trust;

        /// <summary>Bé quen tự lo bao nhiêu (0..1): chủ bỏ bê lâu thì tăng, chăm đều lại thì giảm dần.</summary>
        public float SelfReliance;

        // ---- mốc 5 · chủ trò chuyện với bé ----

        /// <summary>Đoạn chat gần nhất (ChatRules.MaxChat dòng, chỉ lưu trên máy).</summary>
        public List<ChatLine> Chat = new List<ChatLine>();

        /// <summary>Bé đã nghe tên mình, lời khen, mỗi lệnh bao nhiêu lần (đủ thì hiểu).</summary>
        public List<HeardWord> Heard = new List<HeardWord>();

        /// <summary>Tên chủ (chủ tự giới thiệu khi chat; null = bé chưa biết).</summary>
        public string OwnerName;

        /// <summary>G106: bé gọi người chơi là gì (null = chưa chọn, xem <see cref="Kinship"/>) + đã hỏi người chơi chưa.</summary>
        public string OwnerCall;
        public bool CallAsked;

        /// <summary>Số câu LLM trả lời chat hôm nay (lượt riêng, không ăn vào lượt nghĩ ngầm).</summary>
        public string ChatDay;
        public int ChatsToday;

        // ---- mốc 6 · mong muốn từ não ----

        /// <summary>Mỗi loại mong muốn (theo WishKind): chủ chiều bé / để bé chờ hụt bao nhiêu lần (phai dần, gần đây nặng hơn).</summary>
        public List<float> WishDone = new List<float>();
        public List<float> WishMissed = new List<float>();

        // ---- G104 · mây suy nghĩ ----

        /// <summary>Câu nói đầu tiên ở mỗi giai đoạn lớn (bộ não AI viết).</summary>
        public List<PetSaying> Sayings = new List<PetSaying>();

        /// <summary>Hôm nay bé đã tự nghĩ thành chữ / tự cân nhắc bằng bộ não AI bao nhiêu lần (lượt riêng), lần gần nhất lúc nào.</summary>
        public string ThinkDay;
        public int ThinksToday, DecidesToday;
        public DateTime LastThinkUtc, LastDecideUtc;

        // ---- G109 · não ảnh hưởng dáng điệu ----

        /// <summary>Tính nết lúc này dễ đổi tới đâu so với bé trưởng thành hẳn (PetService đặt theo giai đoạn, <see cref="BrainRules.PliantOf"/>).</summary>
        public float Pliant = 1f;

        /// <summary>Nết riêng của bé (<see cref="RitualRules"/>), mỗi lúc đã gặp bao nhiêu lần, từ nết trước đã sống bao nhiêu lúc, ngày có nết gần nhất.</summary>
        public List<Ritual> Rituals = new List<Ritual>();
        public List<int> RitualSeen = new List<int>();
        public int RitualLived;
        public string RitualDay;

        // ---- G113 · cờ ca-rô ----

        /// <summary>Bài học + thành tích chơi cờ (<see cref="BoardRules"/>).</summary>
        public BoardMemory Board = new BoardMemory();
    }

    /// <summary>Luật bộ não (C# thuần, không ngẫu nhiên ngoài seed của bé): khởi tạo, đổi tính nết, thói quen, lời tả.</summary>
    public static class BrainRules
    {
        /// <summary>2 = Phase 27 (lịch của chủ, nhật ký 7 ngày, cách dạy đánh, não sơ sinh theo loài).</summary>
        public const int CurrentVersion = 2;

        /// <summary>Trần dung lượng 1 bộ não khi lưu (JSON): file lưu không phình theo năm tháng.</summary>
        public const int MaxBytes = 64 * 1024;

        public const int TraitCount = 7;
        public const int ActivityCount = 10;
        public const int MaxMemories = 16;
        public const int MaxThoughts = 40;
        public const int MaxFights = 6;
        public const int MaxSummaryChars = 400;
        public const int MaxMemoryChars = 120;
        public const int MaxThoughtChars = 60;

        /// <summary>Câu nói trong bong bóng: tối đa bấy nhiêu chữ (model nhỏ hay viết thành đoạn kể chuyện).</summary>
        public const int MaxThoughtWords = 10;

        /// <summary>Mỗi tính nết đổi tối đa bấy nhiêu 1 ngày.</summary>
        public const float MaxDriftPerDay = 0.04f;

        public const float TraitMin = 0.03f;
        public const float TraitMax = 0.97f;

        private static readonly string[] High = { "ham chơi", "dạn dĩ", "bám bạn", "ham ăn", "hiếu thắng", "tò mò", "lười" };
        private static readonly string[] Low = { "điềm đạm", "rụt rè", "thích tự do", "ăn ít", "hiền lành", "thích sự quen thuộc", "chăm chỉ" };
        private static readonly string[] ActivityNames =
            { "cho ăn", "tắm", "vuốt ve", "chơi đồ chơi", "đi dạo", "tập luyện", "đấu trận", "nấu món", "dạy trò", "đoán ý bé" };

        /// <summary>Tính nết khởi đầu theo tính cách bẩm sinh (thứ tự Personality; Thất thường thì ngẫu nhiên theo seed).</summary>
        private static readonly float[][] Base =
        {
            new[] { 0.4f, 0.5f, 0.5f, 0.4f, 0.3f, 0.5f, 0.5f },   // Điềm tĩnh
            new[] { 0.6f, 0.8f, 0.3f, 0.55f, 0.8f, 0.5f, 0.3f },  // Nóng nảy
            new[] { 0.9f, 0.6f, 0.6f, 0.5f, 0.5f, 0.7f, 0.2f },   // Hiếu động
            new[] { 0.4f, 0.2f, 0.8f, 0.4f, 0.3f, 0.4f, 0.5f },   // Nhút nhát
            new[] { 0.4f, 0.7f, 0.3f, 0.4f, 0.8f, 0.4f, 0.4f },   // Kiêu hãnh
            new[] { 0.3f, 0.4f, 0.5f, 0.8f, 0.3f, 0.3f, 0.9f },   // Lười biếng
            new[] { 0.6f, 0.6f, 0.4f, 0.5f, 0.4f, 0.9f, 0.3f },   // Tò mò
        };

        public static string TraitName(TraitKind k) => High[(int)k];

        public static string ActivityName(ActivityKind k) => ActivityNames[(int)k];

        /// <summary>
        /// Bộ não sơ sinh cho bé: bản năng của loài (SpeciesMind) + tính nết theo gene + chút khác biệt riêng theo seed.
        /// Bé mới (nở lần đầu, nở lại sau khi bé cũ mất) luôn bắt đầu từ đây, không mang gì từ bé trước.
        /// </summary>
        public static BrainData NewBrain(HiddenGenes h, Species species = PawAI.Pet.Species.Cat)
        {
            SpeciesMind sm = SpeciesMind.For(species);
            var b = new BrainData { Version = CurrentVersion, Species = (int)species, Trust = sm.StartTrust, SelfReliance = sm.StartSelfReliance };
            Fix(b);
            uint seed = h?.Seed ?? 1U;
            int p = (int)(h?.Personality ?? Personality.Calm);
            for (int i = 0; i < TraitCount; i++)
            {
                uint r = Mix(seed, (uint)i);
                float jitter = ((r % 2001U) / 1000f - 1f) * 0.1f;   // ±0,1
                float v = p >= 0 && p < Base.Length ? Base[p][i] + jitter : 0.2f + (r % 601U) / 1000f;   // Thất thường: 0,2..0,8
                if (sm.TraitBias != null && i < sm.TraitBias.Length) v += sm.TraitBias[i];   // bản năng của loài
                b.Traits[i] = Clamp(v, TraitMin, TraitMax);
            }
            b.Recall.Quirks = RecallRules.Seed(seed, h?.Personality ?? Personality.Calm);   // nét riêng bẩm sinh (Phase 22)
            return b;
        }

        /// <summary>File sửa tay / file cũ: không để danh sách nào null hay thiếu ô.</summary>
        public static void Fix(BrainData b)
        {
            if (b == null) return;
            if (b.Recall == null) b.Recall = new RecallData();   // file cũ (trước Phase 22)
            RecallRules.Fix(b.Recall);
            b.Traits = Size(b.Traits, TraitCount, 0.5f);
            b.DriftToday = Size(b.DriftToday, TraitCount, 0f);
            b.VisitHours = Size(b.VisitHours, 24, 0);
            b.FeedHours = Size(b.FeedHours, 24, 0);
            b.Activities = Size(b.Activities, ActivityCount, 0);
            if (b.Memories == null) b.Memories = new List<BrainMemory>();
            if (b.Thoughts == null) b.Thoughts = new List<BrainThought>();
            if (b.Retold == null) b.Retold = new List<ToldStory>();
            if (b.Combat == null) b.Combat = new CombatMemory();
            if (b.Combat.Counts != null && b.Combat.Counts.Count == CombatMemory.Situations * CombatMemory.OldActions)   // file trước Phase 16.4
                b.Combat.Counts = Relayout(b.Combat.Counts, CombatMemory.OldActions, CombatMemory.Actions);
            b.Combat.Counts = Size(b.Combat.Counts, CombatMemory.Situations * CombatMemory.Actions, 0f);
            if (b.Combat.Recent == null) b.Combat.Recent = new List<FightLog>();
            if (b.Owner == null) b.Owner = new OwnerModel();
            OwnerRules.Fix(b.Owner);
            if (b.Days == null) b.Days = new List<DayLog>();
            OwnerRules.Fix(b.Days);
            if (b.Hunt == null) b.Hunt = new HuntStyle();
            OwnerRules.Fix(b.Hunt);
            ChatRules.Fix(b);
            b.WishDone = Size(b.WishDone, WishMind.Kinds, 0f);
            b.WishMissed = Size(b.WishMissed, WishMind.Kinds, 0f);
            ThoughtRules.Fix(b);
            RitualRules.Fix(b);
            BoardRules.Fix(b);
            if (float.IsNaN(b.Pliant) || b.Pliant <= 0f) b.Pliant = 1f;
            if (b.Version < 2) Upgrade(b);
            b.Trust = Clamp(b.Trust, 0f, 1f);
            b.SelfReliance = Clamp(b.SelfReliance, 0f, 1f);
        }

        /// <summary>
        /// Não trước Phase 27: giữ nguyên tính nết, trí nhớ; lịch của chủ lấy từ bảng 24 giờ cũ (giờ ghé, giờ cho ăn) để bé không
        /// "quên" chủ sau khi cập nhật; độ tin theo số ngày đã gặp chủ.
        /// </summary>
        private static void Upgrade(BrainData b)
        {
            SpeciesMind sm = SpeciesMind.For((Species)b.Species);
            int maxVisit = 0, maxFeed = 0;
            for (int h = 0; h < 24; h++)
            {
                maxVisit = Math.Max(maxVisit, b.VisitHours[h]);
                maxFeed = Math.Max(maxFeed, b.FeedHours[h]);
            }
            for (int h = 0; h < 24; h++)   // giờ đậm nhất ≈ thói quen chắc chắn (SureAt), giờ khác theo tỉ lệ; đặt vào ô :00
            {
                if (maxVisit > 0) b.Owner.Bins[(int)OwnerAct.Visit * OwnerRules.Bins + h * 2] = 2f * b.VisitHours[h] / maxVisit;
                if (maxFeed > 0) b.Owner.Bins[(int)OwnerAct.Feed * OwnerRules.Bins + h * 2] = 2f * b.FeedHours[h] / maxFeed;
            }
            if (b.Version == 0 && b.Trust <= 0f) b.Trust = Clamp(sm.StartTrust + 0.03f * b.VisitDays, 0f, 0.8f);
            if (b.Version == 0 && b.SelfReliance <= 0f) b.SelfReliance = sm.StartSelfReliance;
            b.Version = CurrentVersion;
        }

        /// <summary>Danh sách đúng n ô (thiếu thì thêm `fill`, thừa thì cắt). Dùng chung cho các khối của não.</summary>
        public static List<T> Sized<T>(List<T> list, int n, T fill) => Size(list, n, fill);

        /// <summary>
        /// Giữ bộ não dưới trần MaxBytes: cắt dần thứ ít quan trọng nhất (câu nghĩ sẵn, ký ức nhẹ, trận cũ, ngày cũ).
        /// `measure` đo số byte khi lưu (dùng đúng bộ đổi JSON của game). Trả số byte sau khi cắt.
        /// </summary>
        public static int Trim(BrainData b, Func<BrainData, int> measure)
        {
            if (b == null || measure == null) return 0;
            Fix(b);
            int size = measure(b);
            for (int guard = 0; size > MaxBytes && guard < 200; guard++)
            {
                if (b.Thoughts.Count > 8) b.Thoughts.RemoveRange(0, b.Thoughts.Count / 2);
                else if (b.Recall.Recent.Count > 6) b.Recall.Recent.RemoveRange(0, b.Recall.Recent.Count / 2);
                else if (b.Combat.Recent.Count > 2) b.Combat.Recent.RemoveAt(0);
                else if (b.Days.Count > 3) b.Days.RemoveAt(0);
                else if (b.Memories.Count > 4) DropWeakestMemory(b);
                else if (b.Recall.Bonds.Count > 8) b.Recall.Bonds.RemoveAt(b.Recall.Bonds.Count - 1);
                else
                {
                    CutTexts(b);
                    size = measure(b);
                    break;
                }
                size = measure(b);
            }
            return size;
        }

        private static void DropWeakestMemory(BrainData b)
        {
            int weakest = 0;
            for (int i = 1; i < b.Memories.Count; i++)
                if (b.Memories[i] != null && (b.Memories[weakest] == null || b.Memories[i].Weight < b.Memories[weakest].Weight)) weakest = i;
            b.Memories.RemoveAt(weakest);
        }

        /// <summary>Phòng file sửa tay: chữ quá dài thì cắt về trần.</summary>
        private static void CutTexts(BrainData b)
        {
            if (b.SelfSummary != null && b.SelfSummary.Length > MaxSummaryChars) b.SelfSummary = b.SelfSummary.Substring(0, MaxSummaryChars);
            foreach (BrainMemory m in b.Memories)
                if (m?.Text != null && m.Text.Length > MaxMemoryChars) m.Text = m.Text.Substring(0, MaxMemoryChars);
            foreach (BrainThought t in b.Thoughts)
                if (t?.Text != null && t.Text.Length > MaxThoughtChars) t.Text = t.Text.Substring(0, MaxThoughtChars);
        }

        /// <summary>Đổi bố cục bảng đếm [tình huống × việc] khi thêm việc mới: số cũ giữ đúng ô, việc mới bắt đầu từ 0.</summary>
        public static List<float> Relayout(List<float> old, int oldActions, int newActions)
        {
            var res = new List<float>(CombatMemory.Situations * newActions);
            for (int s = 0; s < CombatMemory.Situations; s++)
                for (int a = 0; a < newActions; a++)
                {
                    int i = s * oldActions + a;
                    res.Add(a < oldActions && old != null && i < old.Count ? old[i] : 0f);
                }
            return res;
        }

        public static float Trait(BrainData b, TraitKind k) => b?.Traits != null && (int)k < b.Traits.Count ? b.Traits[(int)k] : 0.5f;

        /// <summary>
        /// Đổi 1 tính nết (dương = nhiều thêm). Càng gần 2 đầu càng khó đổi thêm; mỗi tính đổi tối đa MaxDriftPerDay × Pliant 1 ngày.
        /// Trả lượng đã đổi thật.
        /// </summary>
        public static float Nudge(BrainData b, TraitKind k, float delta, string day)
        {
            if (b == null || delta == 0f || float.IsNaN(delta)) return 0f;
            Fix(b);
            if (b.DriftDay != day)
            {
                b.DriftDay = day;
                for (int i = 0; i < TraitCount; i++) b.DriftToday[i] = 0f;
            }
            int t = (int)k;
            float v = b.Traits[t];
            float room = MaxDriftPerDay * b.Pliant - Math.Abs(b.DriftToday[t]);
            if (room <= 0f) return 0f;
            delta *= b.Pliant;
            float d = delta > 0f ? delta * (1f - v) * 2f : delta * v * 2f;   // giữa thang (0,5) đổi đúng delta, sát 2 đầu đổi chậm hẳn
            d = Clamp(d, -room, room);
            float nv = Clamp(v + d, TraitMin, TraitMax);
            b.DriftToday[t] += Math.Abs(nv - v);
            b.Traits[t] = nv;
            return nv - v;
        }

        private static readonly float[] PliantBy = { 2.6f, 2.4f, 2f, 1.3f, 1f };

        /// <summary>G109: tuổi nhỏ tính nết còn mềm, nuôi kiểu nào thành kiểu đó; lớn rồi thì nết đã định, đổi chậm.</summary>
        public static float PliantOf(int stage) => PliantBy[Math.Max(0, Math.Min(PliantBy.Length - 1, stage))];

        /// <summary>Lời tả 1 tính nết: "rất ham chơi", "khá dạn dĩ", "hơi lười", "chăm chỉ"...</summary>
        public static string Word(TraitKind k, float v)
        {
            int i = (int)k;
            if (v >= 0.8f) return "rất " + High[i];
            if (v >= 0.62f) return "khá " + High[i];
            if (v >= 0.45f) return "hơi " + High[i];
            if (v >= 0.25f) return Low[i];
            return "rất " + Low[i];
        }

        /// <summary>3 tính nết nổi bật nhất (xa mức 0,5 nhất): "rất ham chơi, khá tò mò, rụt rè".</summary>
        public static string Describe(BrainData b, int count = 3)
        {
            if (b?.Traits == null || b.Traits.Count < TraitCount) return "";
            var order = new List<int>();
            for (int i = 0; i < TraitCount; i++) order.Add(i);
            order.Sort((x, y) =>
            {
                int c = Math.Abs(b.Traits[y] - 0.5f).CompareTo(Math.Abs(b.Traits[x] - 0.5f));
                return c != 0 ? c : x.CompareTo(y);
            });
            var words = new List<string>();
            for (int i = 0; i < Math.Min(count, order.Count); i++) words.Add(Word((TraitKind)order[i], b.Traits[order[i]]));
            return string.Join(", ", words);
        }

        // ------------------------------------------------------------------ thói quen của bạn

        /// <summary>Bạn vừa mở vườn: đếm giờ ghé (cách lần trước dưới 90 phút thì coi là cùng 1 lần ghé). Trả số giờ đã vắng.</summary>
        public static double RecordVisit(BrainData b, DateTime nowUtc, DateTime localNow)
        {
            if (b == null) return 0;
            Fix(b);
            double away = b.LastVisitUtc == default ? 0 : (nowUtc - b.LastVisitUtc).TotalHours;
            if (b.LastVisitUtc == default || away >= 1.5) b.VisitHours[localNow.Hour]++;
            string day = DayKey(localNow);
            if (b.LastVisitDay != day)
            {
                b.LastVisitDay = day;
                b.VisitDays++;
            }
            b.LastVisitUtc = nowUtc;
            return away;
        }

        /// <summary>Bé vừa làm 1 việc cùng bạn.</summary>
        public static void Count(BrainData b, ActivityKind k)
        {
            if (b == null) return;
            Fix(b);
            b.Activities[(int)k]++;
        }

        /// <summary>
        /// Giờ bạn hay làm 1 việc (theo bảng 24 giờ): -1 nếu chưa đủ 5 lần hoặc không có giờ nào hẳn (dưới 35% số lần rơi vào
        /// khoảng ±1 giờ quanh giờ đó). `share` = tỉ lệ đó.
        /// </summary>
        public static int UsualHour(List<int> hours, out float share)
        {
            share = 0f;
            if (hours == null || hours.Count < 24) return -1;
            int total = 0;
            foreach (int c in hours) total += c;
            if (total < 5) return -1;
            int best = -1, bestSum = -1;
            for (int h = 0; h < 24; h++)
            {
                int s = hours[(h + 23) % 24] + hours[h] + hours[(h + 1) % 24];
                if (s > bestSum || (s == bestSum && hours[h] > hours[best]))
                {
                    bestSum = s;
                    best = h;
                }
            }
            share = bestSum / (float)total;
            return share >= 0.35f ? best : -1;
        }

        /// <summary>Việc bạn làm với bé nhiều nhất (null nếu chưa làm gì).</summary>
        public static ActivityKind? TopActivity(BrainData b)
        {
            if (b?.Activities == null) return null;
            int best = -1, bestN = 0;
            for (int i = 0; i < b.Activities.Count && i < ActivityCount; i++)
                if (b.Activities[i] > bestN)
                {
                    bestN = b.Activities[i];
                    best = i;
                }
            return best >= 0 ? (ActivityKind?)best : null;
        }

        /// <summary>Những thói quen của bạn mà bé đã nhận ra (để bé nhắc tới, sổ tay hiện, bộ não LLM đọc).</summary>
        public static List<string> HabitLines(BrainData b)
        {
            var lines = new List<string>();
            if (b == null) return lines;
            List<string> owner = OwnerRules.HabitLines(b.Owner);   // Phase 27: lịch của chủ theo nửa giờ (đã chắc mới nói)
            bool ownVisit = owner.Exists(l => l.StartsWith(OwnerRules.LineStart(OwnerAct.Visit), StringComparison.Ordinal));
            bool ownFeed = owner.Exists(l => l.StartsWith(OwnerRules.LineStart(OwnerAct.Feed), StringComparison.Ordinal));
            int visit = ownVisit ? -1 : UsualHour(b.VisitHours, out _);
            if (visit >= 0) lines.Add("Bạn hay ghé vườn khoảng " + visit + " giờ");
            int feed = ownFeed ? -1 : UsualHour(b.FeedHours, out _);
            if (feed >= 0) lines.Add("Bạn hay cho bé ăn khoảng " + feed + " giờ");
            lines.AddRange(owner);
            string trust = OwnerRules.TrustLine(b);
            if (trust != null) lines.Add(trust);
            string hunt = HuntLearn.StyleLine(b.Hunt, (Species)b.Species);   // mốc 3: lối săn học từ bạn
            if (hunt != null) lines.Add(hunt);
            ActivityKind? top = TopActivity(b);
            if (top.HasValue && b.Activities[(int)top.Value] >= 5) lines.Add("Việc bạn hay làm với bé nhất: " + ActivityName(top.Value));
            if (b.VisitDays >= 2) lines.Add("Bạn đã ghé bé " + b.VisitDays + " ngày");
            return lines;
        }

        // ------------------------------------------------------------------ điều bé nhớ

        /// <summary>Ghi 1 điều bé nhớ (trùng thì tăng độ quan trọng). Đầy sổ thì quên điều nhẹ nhất, cũ nhất.</summary>
        public static void Remember(BrainData b, string text, string day, int weight = 1)
        {
            if (b == null) return;
            text = Clean(text, MaxMemoryChars);
            if (string.IsNullOrEmpty(text)) return;
            Fix(b);
            foreach (BrainMemory m in b.Memories)
                if (string.Equals(m.Text, text, StringComparison.OrdinalIgnoreCase))
                {
                    m.Weight = Math.Min(9, m.Weight + weight);
                    m.Day = day;
                    return;
                }
            b.Memories.Add(new BrainMemory { Day = day, Text = text, Weight = Math.Max(1, Math.Min(9, weight)) });
            while (b.Memories.Count > MaxMemories)
            {
                int drop = 0;
                for (int i = 1; i < b.Memories.Count; i++)
                    if (b.Memories[i].Weight < b.Memories[drop].Weight) drop = i;   // cùng nhẹ: điều cũ hơn (đứng trước) quên trước
                b.Memories.RemoveAt(drop);
            }
        }

        /// <summary>Lời bé tự giới thiệu khi chưa có bộ não LLM (luật viết từ tính nết + thói quen).</summary>
        public static string LocalSummary(string name, BrainData b)
        {
            string n = string.IsNullOrEmpty(name) ? "Bé" : name;
            string s = "Mình là " + n + ", " + Describe(b) + ".";
            ActivityKind? top = TopActivity(b);
            if (top.HasValue && b.Activities[(int)top.Value] >= 3) s += " Mình thích nhất lúc bạn " + ActivityName(top.Value) + " cho mình.";
            int visit = UsualHour(b.VisitHours, out _);
            if (visit >= 0) s += " Khoảng " + visit + " giờ là mình ngóng bạn.";
            return s;
        }

        /// <summary>Lời tự giới thiệu đang dùng (của bộ não LLM nếu có, không thì luật viết).</summary>
        public static string Summary(string name, BrainData b) =>
            !string.IsNullOrEmpty(b?.SelfSummary) ? b.SelfSummary : LocalSummary(name, b);

        // ------------------------------------------------------------------ trận đấu (dùng chung ở vườn + màn đấu)

        private static readonly string[] ActionNames = { "chờ thời", "đòn nhanh", "đòn mạnh", "chiêu riêng", "tuyệt chiêu", "đỡ", "né", "nhảy" };

        public static string ActionName(CombatAction a) => ActionNames[(int)a];

        /// <summary>Bạn đã ra bao nhiêu quyết định trong tình huống `s` (đã giảm dần theo trận).</summary>
        public static float Total(CombatMemory m, CombatSituation s)
        {
            if (m?.Counts == null || m.Counts.Count < CombatMemory.Situations * CombatMemory.Actions) return 0f;
            float t = 0f;
            for (int a = 0; a < CombatMemory.Actions; a++) t += m.Counts[(int)s * CombatMemory.Actions + a];
            return t;
        }

        /// <summary>
        /// Phần (0..1) bạn chọn `a` trong tình huống `s`. Ít dữ liệu thì nghiêng về mức nền `prior` (như thêm `k` lần chọn theo mức nền):
        /// bé mới quan sát vài lần thì chưa bắt chước ngay.
        /// </summary>
        public static float Share(CombatMemory m, CombatSituation s, CombatAction a, float prior, float k = 3f)
        {
            float total = Total(m, s);
            if (total + k <= 1e-6f) return prior;
            float n = total > 0f ? m.Counts[(int)s * CombatMemory.Actions + (int)a] : 0f;
            return (n + prior * k) / (total + k);
        }

        /// <summary>Lối đánh bé đã học từ bạn (1 dòng, cho sổ tay + bộ não LLM).</summary>
        public static string StyleLine(CombatMemory m)
        {
            if (m == null || m.Samples < 15) return "Bé mới quan sát bạn đánh " + (m?.Samples ?? 0) + " lần, còn đánh theo bản năng là chính.";
            int guard = (int)Math.Round(Share(m, CombatSituation.FoeWindup, CombatAction.Guard, 0.4f) * 100f);
            int dodge = (int)Math.Round(Share(m, CombatSituation.FoeWindup, CombatAction.Dodge, 0f) * 100f);
            int jump = (int)Math.Round(Share(m, CombatSituation.FoeWindup, CombatAction.Jump, 0f) * 100f);
            CombatAction top = CombatAction.Quick;
            float best = -1f;
            for (int a = (int)CombatAction.Quick; a <= (int)CombatAction.Special; a++)
            {
                float v = Share(m, CombatSituation.Neutral, (CombatAction)a, 0f, 0f);
                if (v > best)
                {
                    best = v;
                    top = (CombatAction)a;
                }
            }
            float ult = Share(m, CombatSituation.RageFull, CombatAction.Ultimate, 0.5f);
            return "Thấy đối thủ vung đòn thì đỡ " + guard + "%" + (dodge > 0 ? ", né " + dodge + "%" : "") + (jump > 0 ? ", nhảy " + jump + "%" : "") +
                   (m.DodgeAim >= 0.35f ? " (hay né sát để né đẹp)" : "") + (jump > 0 && m.JumpDive >= 0.6f ? " · nhảy xong hay bổ xuống" : "") +
                   " · lúc rảnh hay ra " + ActionName(top) + " · khoảng " +
                   (m.Gap < 0.15f ? "rảnh tay là đánh ngay" : "rảnh tay khoảng " + m.Gap.ToString("0.0", CultureInfo.InvariantCulture) + " giây mới ra đòn") + (m.ParryAim >= 0.35f ? " · hay canh đỡ sát để phản đòn" : "") +
                   (ult >= 0.6f ? " · đầy Nộ là xả tuyệt chiêu" : " · hay giữ tuyệt chiêu");
        }

        /// <summary>1 trận bé nhớ, 1 dòng: "2026-11-28 · Thắng Thỏ Lửa · bé tự đánh · còn 40% máu · trúng 12, dính 8, đỡ 5 (phản 2)".</summary>
        public static string FightLine(FightLog f)
        {
            if (f == null) return "";
            return f.Day + " · " + (f.Won ? "Thắng " : "Thua ") + (string.IsNullOrEmpty(f.Foe) ? "đối thủ" : f.Foe) + " · " +
                   (f.Auto ? "bé tự đánh" : "bạn điều khiển") + " · còn " + (int)Math.Round(f.HpLeft * 100f) + "% máu · trúng " + f.Hits +
                   ", dính " + f.Taken + ", đỡ " + f.Guards + (f.Parries > 0 ? " (phản " + f.Parries + ")" : "") +
                   (f.Dodges > 0 ? ", né " + f.Dodges + (f.PerfectDodges > 0 ? " (né đẹp " + f.PerfectDodges + ")" : "") : "") +
                   (f.Ultimates > 0 ? " · tuyệt chiêu " + f.Ultimates : "") + (f.Named > 0 ? " · đòn có tên " + f.Named : "");
        }

        /// <summary>
        /// Chiến thuật luật tính (không cần mạng): theo tính nết (hiếu thắng / dạn dĩ thì đánh dồn, lười thì đánh thưa),
        /// lối đánh đã học (bạn hay đỡ thì bé hay đỡ) và đối thủ (mạnh hơn thì thận trọng hơn).
        /// </summary>
        public static BattlePlan LocalPlan(BrainData b, MindFoe foe)
        {
            CombatMemory m = b?.Combat;
            float brave = Trait(b, TraitKind.Brave), comp = Trait(b, TraitKind.Competitive), lazy = Trait(b, TraitKind.Lazy);
            float playful = Trait(b, TraitKind.Playful);
            int level = foe?.Level ?? 1;
            float learnedDodge = Share(m, CombatSituation.FoeWindup, CombatAction.Dodge, 0.08f);
            float learnedGuard = Math.Min(0.95f, Share(m, CombatSituation.FoeWindup, CombatAction.Guard, 0.37f) + learnedDodge +
                                                 Share(m, CombatSituation.FoeWindup, CombatAction.Jump, 0.03f));   // mọi cách thủ
            float learnedSpecial = Share(m, CombatSituation.Neutral, CombatAction.Special, 0.15f);
            var p = new BattlePlan
            {
                Aggression = Clamp(0.3f + 0.35f * comp + 0.2f * brave - 0.2f * lazy + (level == 0 ? 0.1f : level >= 2 ? -0.1f : 0f), 0.05f, 0.95f),
                Guard = Clamp(0.5f * learnedGuard + 0.5f * (0.7f - 0.4f * brave) + (level >= 2 ? 0.1f : 0f), 0.05f, 0.95f),
                Special = Clamp(0.15f + 0.25f * playful + 0.6f * learnedSpecial, 0.05f, 0.9f),
                HoldUltimate = comp >= 0.55f && level >= 1,
                Parry = (m?.ParryAim ?? 0f) >= 0.35f,
                FromMind = false,
            };
            bool dodger = learnedDodge > Share(m, CombatSituation.FoeWindup, CombatAction.Guard, 0.37f);
            p.Tactic = p.Guard >= 0.6f ? (dodger ? "Né sát đòn rồi đánh trả!" : p.Parry ? "Canh đỡ sát rồi phản đòn!" : "Đỡ đòn trước rồi phản công!")
                     : p.Aggression >= 0.65f ? "Lao vào đánh dồn!"
                     : p.HoldUltimate ? "Giữ tuyệt chiêu cho đòn kết liễu!"
                     : "Đánh chắc từng đòn!";
            p.Shout = null;   // mốc 8: bé chỉ hô câu LLM viết (Dat: không câu mẫu); chưa có LLM thì không hô
            return p;
        }

        // ------------------------------------------------------------------ tiện ích

        /// <summary>
        /// Làm sạch chữ (từ bộ não LLM / file lưu): bỏ ký tự điều khiển + dấu định dạng, gộp khoảng trắng, cắt tối đa `max` ký tự
        /// (cắt ở khoảng trắng gần nhất). null nếu rỗng.
        /// </summary>
        /// <summary>
        /// Câu bé nói trong bong bóng phải ngắn và giống lời thú cưng: bỏ câu dài quá MaxThoughtWords chữ,
        /// câu kể chuyện / hội thoại (có dấu hai chấm, ngoặc kép, "...") và câu xưng "tôi". Hỏng → null (bé chỉ kêu).
        /// </summary>
        public static string CleanThought(string text)
        {
            string s = Clean(text, MaxThoughtChars * 2);
            if (s == null) return null;
            if (s.IndexOf(':') >= 0 || s.IndexOf(';') >= 0 || s.IndexOf('"') >= 0 || s.IndexOf('\u201C') >= 0 || s.IndexOf('\u201D') >= 0
                || s.Contains("...") || s.IndexOf('\u2026') >= 0) return null;
            string low = " " + s.ToLowerInvariant() + " ";
            foreach (char p in ",.!?") low = low.Replace(p, ' ');
            if (low.Contains(" tôi ") || low.Contains(" ta nói ") || low.Contains(" nói rằng ")) return null;
            int words = s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length;
            if (words > MaxThoughtWords || s.Length > MaxThoughtChars) return null;
            return s;
        }

        public static string Clean(string text, int max)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            var sb = new System.Text.StringBuilder(text.Length);
            bool space = false;
            foreach (char c in text)
            {
                if (char.IsControl(c) || char.IsWhiteSpace(c))
                {
                    if (!space && sb.Length > 0) sb.Append(' ');
                    space = true;
                    continue;
                }
                if (c == '*' || c == '#' || c == '`' || c == '<' || c == '>' || c == '[' || c == ']' || c == '{' || c == '}' || c == '|' || c == '\\') continue;
                sb.Append(c);
                space = false;
            }
            string s = sb.ToString().Trim();
            if (s.Length == 0) return null;
            if (s.Length <= max) return s;
            int cut = s.LastIndexOf(' ', Math.Max(0, max - 1));
            return (cut > max / 2 ? s.Substring(0, cut) : s.Substring(0, max)).TrimEnd(',', ';', ' ') + "…";
        }

        public static string DayKey(DateTime local) => local.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        internal static List<T> Size<T>(List<T> list, int n, T fill)
        {
            if (list == null) list = new List<T>(n);
            while (list.Count < n) list.Add(fill);
            if (list.Count > n) list.RemoveRange(n, list.Count - n);
            return list;
        }

        private static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;

        /// <summary>Trộn bit (cố định trên mọi máy).</summary>
        private static uint Mix(uint seed, uint salt)
        {
            uint x = seed * 2654435761U ^ (salt + 0x9E3779B9U) * 2246822519U;
            x ^= x >> 15;
            x *= 2246822519U;
            x ^= x >> 13;
            x *= 3266489917U;
            x ^= x >> 16;
            return x;
        }
    }
}
