using System;
using System.Collections.Generic;

namespace PawAI.Pet
{
    /// <summary>
    /// Hỏi bộ não LLM việc gì: ngẫm lại cuối ngày (viết nhật ký + tự giới thiệu + điều nhớ), nghĩ sẵn câu nói, lập chiến thuật trận,
    /// chọn điều mong nhất hôm nay (Phase 14.5). G104: nghĩ thầm về chuyện lúc này (Think), phân vân giữa mấy việc rồi chọn 1 (Decide).
    /// </summary>
    public enum MindKind { Reflect = 0, Thoughts = 1, Plan = 2, Intent = 3, Ponder = 4, Chat = 5, Wish = 6, Say = 7, Think = 8, Decide = 9 }

    /// <summary>Lúc bé nói 1 câu nghĩ sẵn (bộ não LLM viết câu cho từng lúc).</summary>
    public enum MindCue
    {
        Idle = 0, Tapped = 1, Fed = 2, Bathed = 3, Played = 4, Greeted = 5, WishDone = 6, Rain = 7, Night = 8, Morning = 9,
        Cooked = 10, Gift = 11, Trick = 12, Win = 13, Lose = 14,

        /// <summary>Phase 27: bé tự nhắc trước giờ quen của chủ (vd 6:30 trước bữa 7:00). Chỉ xin LLM viết khi thói quen đã chắc.</summary>
        RemindFeed = 15, RemindBath = 16, RemindPlay = 17, RemindBed = 18,

        /// <summary>Phase 27 mốc 4: bạn quay lại sau nhiều ngày vắng (bé không còn câu "nhớ bạn" viết sẵn).</summary>
        Missed = 19,

        /// <summary>Dạo cùng bé mốc 5: bé tự nhắc trước giờ bạn hay dẫn đi dạo (rồi ra cổng ngồi chờ).</summary>
        RemindWalk = 20,
    }

    /// <summary>Bé là ai (gửi kèm mọi lần hỏi bộ não LLM). Chỉ có dữ liệu trong game, không có gì về người chơi ngoài đời.</summary>
    public sealed class MindPet
    {
        public string Name;
        public int Personality;
        public int Stage;
        public int Element;
        public float AgeDays;
        public int BondLevel;
        public List<float> Traits = new List<float>();
        public string Summary;
        public List<string> Memories = new List<string>();
        public List<string> Habits = new List<string>();
        public List<string> Likes = new List<string>();

        /// <summary>Mốc 5: tên chủ (chủ tự giới thiệu khi chat; null = bé chưa biết).</summary>
        public string Owner;

        /// <summary>G106: bé gọi người chơi là gì ("mẹ", "anh"...; null = chưa chọn).</summary>
        public string Call;
    }

    /// <summary>Đối thủ sắp đấu (để lập chiến thuật).</summary>
    public sealed class MindFoe
    {
        public string Name;
        public int Element;

        /// <summary>"bot" (hình nộm sân tập), "monster" (sinh vật hoang), "player" (người chơi khác).</summary>
        public string Kind;

        /// <summary>Mạnh cỡ nào so với bé: 0 = yếu hơn, 1 = ngang, 2 = mạnh hơn.</summary>
        public int Level;
    }

    /// <summary>1 lần hỏi bộ não LLM (LLM nhỏ chạy ngay trên máy, xem <see cref="LocalMindLink"/>). Chỉ có dữ liệu trong game.</summary>
    public sealed class MindRequest
    {
        public int Kind;
        public MindPet Pet;

        /// <summary>G109, Decide: các lựa chọn là nết riêng bé sắp có (không phải việc làm ngay).</summary>
        public bool Ritual;

        /// <summary>G113, Decide: các lựa chọn là ô cờ ca-rô bé sắp vạch.</summary>
        public bool Board;

        /// <summary>Reflect: ngày được ngẫm (yyyy-MM-dd), tên ngày ("Thứ năm 26/11"), trời hôm đó, trang nhật ký luật viết (sự kiện trong ngày).</summary>
        public string Day;
        public string DayTitle;
        public string Weather;
        public string DayFacts;

        /// <summary>Thoughts (và Reflect): cần câu nói cho những lúc nào (mỗi phần tử = 1 câu, theo MindCue).</summary>
        public List<int> Cues = new List<int>();

        /// <summary>Plan: đối thủ, lối đánh bé đã học từ bạn, các trận gần đây (1 dòng mỗi trận).</summary>
        public MindFoe Foe;
        public string Style;
        public List<string> Fights = new List<string>();

        /// <summary>Plan: chiến thuật luật tính từ những gì bé đã học (gợi ý cho bộ não; trả lời lỗi thì dùng luôn).</summary>
        public BattlePlan Hint;

        /// <summary>Intent: các việc bé chọn được hôm nay ("đi dạo", "ăn dâu tây"...), luật xếp hợp bé nhất lên đầu. DayFacts = chuyện hôm qua.</summary>
        public List<string> Options = new List<string>();

        /// <summary>Chat (mốc 5): câu chủ vừa gõ + vài dòng chat trước đó ("Bạn: ..." / "Kem: ..."). DayFacts = bé hiểu được gì.</summary>
        public string Said;
        public List<string> Talk = new List<string>();
    }

    /// <summary>Bộ não LLM trả lời (đường nối đã đọc + lọc; BrainService làm sạch thêm 1 lần nữa bằng <see cref="MindRules.Sanitize"/>).</summary>
    public sealed class MindReply
    {
        /// <summary>Reflect: trang nhật ký viết lại bằng lời của bé.</summary>
        public string Diary;

        /// <summary>Reflect: bé tự giới thiệu (viết lại sau khi ngẫm).</summary>
        public string Summary;

        /// <summary>Reflect: tối đa 3 điều mới bé muốn nhớ.</summary>
        public List<string> Memories = new List<string>();

        /// <summary>Reflect: tính nết đổi thêm bao nhiêu (7 số, mỗi số trong ±MindRules.MaxNudge).</summary>
        public List<float> Nudges = new List<float>();

        /// <summary>Phase 26, Reflect (bé chưa lên Adult): đêm nay bé mơ thấy gì, 0..4 = Lửa, Nước, Ánh sáng, Thép, Bóng tối (-1 = không mơ).</summary>
        public int Dream = -1;

        /// <summary>Câu nghĩ sẵn (Thoughts; Reflect cũng gửi kèm cho đỡ 1 lần hỏi).</summary>
        public List<BrainThought> Thoughts = new List<BrainThought>();

        /// <summary>Plan: chiến thuật.</summary>
        public BattlePlan Plan;

        /// <summary>Intent: chọn việc thứ mấy trong Options (-1 = không chọn được) + bé nói vì sao.</summary>
        public int Choice = -1;
        public string Reason;

        /// <summary>Chat: câu bé trả lời chủ.</summary>
        public string Answer;

        /// <summary>Model đã trả lời (bảng DEV xem).</summary>
        public string Model;
    }

    /// <summary>
    /// Đường nối tới bộ não LLM (Phase 14.3): <see cref="LocalMindLink"/> = LLM nhỏ chạy ngay trên máy (không cần mạng, không gửi gì đi);
    /// chưa tải model / tắt ở hòm thư thì <see cref="OfflineMind"/> và bé dùng bộ não cục bộ (chỉ kêu, nhật ký luật viết,
    /// chiến thuật luật tính) — game luôn chơi được như thường.
    /// </summary>
    public interface IMindLink
    {
        /// <summary>Đang hỏi được không (đã tải model, bật ở hòm thư, máy đủ RAM, model không lỗi).</summary>
        bool Available { get; }

        /// <summary>Hỏi 1 lần. `done` chạy trên luồng chính: trả lời, hoặc null + mã lỗi ("offline", "busy", "empty", "error").</summary>
        void Think(MindRequest request, Action<MindReply, string> done);

        /// <summary>Chờ trả lời tối đa bao lâu (giây). LLM nhỏ trên điện thoại viết chậm nên lâu hơn. 0 = theo BrainConfig.</summary>
        float TimeoutSeconds { get; }

        /// <summary>Thôi yêu cầu đang chạy (quá giờ / có thú mới) — LLM trên máy dừng viết cho đỡ tốn pin.</summary>
        void Cancel();
    }

    /// <summary>
    /// Chiến thuật cho trận bé tự đánh (BrainService làm; màn đấu dùng qua interface này nên không phải biết tới vườn).
    /// LLM trên điện thoại nghĩ mất vài chục giây nên trận không chờ: vào trận với chiến thuật luật tính, nghĩ xong thì đổi giữa trận.
    /// </summary>
    public interface IPlanSource
    {
        /// <summary>
        /// Trận bắt đầu: trả chiến thuật dùng ngay (luật tính từ tính nết + điều đã học). Có bộ não LLM thì nhờ nghĩ thêm:
        /// nghĩ xong trước khi hết trận thì gọi `better` đúng 1 lần (bé hô câu mới + đổi cách đánh). Không có thì không gọi.
        /// </summary>
        BattlePlan StartPlan(MindFoe foe, Action<BattlePlan> better);

        /// <summary>Hết trận / rời màn đấu: thôi chờ (LLM đang nghĩ chiến thuật thì dừng cho đỡ tốn pin).</summary>
        void EndPlan();
    }

    /// <summary>Không có bộ não LLM (chưa tải model / tắt ở hòm thư / chưa cài plugin).</summary>
    public sealed class OfflineMind : IMindLink
    {
        public bool Available => false;

        public void Think(MindRequest request, Action<MindReply, string> done) => done?.Invoke(null, "offline");

        public float TimeoutSeconds => 0f;

        public void Cancel()
        {
        }
    }

    /// <summary>Giới hạn + làm sạch dữ liệu hỏi / trả lời bộ não LLM (dùng chung ở game và máy chủ).</summary>
    public static class MindRules
    {
        public const int MaxDiaryChars = 900;
        public const int MaxFactsChars = 1000;   // mốc 7: 1400 làm lời nhắc nhật ký sát trần ngữ cảnh
        public const int MaxNewMemories = 3;
        public const int MaxHabits = 6;
        public const int MaxLikes = 6;
        public const int MaxFightLines = 6;
        public const int MaxFightChars = 160;
        public const int MaxStyleChars = 240;
        public const int MaxNameChars = 20;
        public const int MaxTacticChars = 80;
        public const int MaxShoutChars = 40;
        public const int MaxOptions = 9;
        public const int MaxOptionChars = 40;

        /// <summary>G104: lựa chọn lúc phân vân kèm lý do riêng của bé nên dài hơn; tối đa 3 việc 1 lúc.</summary>
        public const int MaxDecideChars = 110;
        public const int MaxDecideOptions = 3;
        public const int MaxReasonChars = 80;
        public const int MaxTalkLines = 8;
        public const int MaxTalkChars = 150;
        public const int MaxAnswerChars = 100;

        /// <summary>Mỗi lần ngẫm, mỗi tính nết đổi tối đa bấy nhiêu.</summary>
        public const float MaxNudge = 0.03f;

        public static readonly int CueCount = Enum.GetValues(typeof(MindCue)).Length;

        /// <summary>Yêu cầu có hợp lệ không (máy chủ kiểm trước khi hỏi LLM: không ai gửi được yêu cầu quá to / sai kiểu).</summary>
        public static bool Valid(MindRequest r, out string why)
        {
            why = null;
            if (r == null || r.Pet == null) why = "thiếu dữ liệu bé";
            else if (r.Kind < 0 || r.Kind > (int)MindKind.Decide) why = "sai loại yêu cầu";
            else if (Long(r.Pet.Owner, ChatRules.MaxNameChars)) why = "tên chủ quá dài";
            else if ((r.Kind == (int)MindKind.Chat || r.Kind == (int)MindKind.Wish) && (string.IsNullOrWhiteSpace(r.Said) || r.Said.Length > ChatRules.MaxSaidChars)) why = "thiếu câu chủ nói";
            else if ((r.Kind == (int)MindKind.Say || r.Kind == (int)MindKind.Think) && string.IsNullOrWhiteSpace(r.DayFacts)) why = "thiếu chuyện lúc này";
            else if (Many(r.Talk, MaxTalkLines, MaxTalkChars)) why = "đoạn chat quá dài";
            else if (string.IsNullOrWhiteSpace(r.Pet.Name) || r.Pet.Name.Length > MaxNameChars) why = "tên bé không hợp lệ";
            else if (r.Pet.Traits == null || r.Pet.Traits.Count != BrainRules.TraitCount) why = "thiếu tính nết";
            else if (Long(r.Pet.Summary, BrainRules.MaxSummaryChars + 20) || Many(r.Pet.Memories, BrainRules.MaxMemories, BrainRules.MaxMemoryChars + 4) ||
                     Many(r.Pet.Habits, MaxHabits, 120) || Many(r.Pet.Likes, MaxLikes, 60)) why = "hồ sơ bé quá dài";
            else if (Long(r.DayFacts, MaxFactsChars) || Long(r.Weather, 40) || Long(r.DayTitle, 40) || Long(r.Day, 10)) why = "ngày quá dài";
            else if (r.Cues != null && (r.Cues.Count > BrainRules.MaxThoughts || r.Cues.Exists(c => c < 0 || c >= CueCount))) why = "sai lúc nói";
            else if (Many(r.Fights, MaxFightLines, MaxFightChars) || Long(r.Style, MaxStyleChars)) why = "trận quá dài";
            else if (r.Kind == (int)MindKind.Plan && r.Foe == null) why = "thiếu đối thủ";
            else if ((r.Kind == (int)MindKind.Intent || r.Kind == (int)MindKind.Ponder || r.Kind == (int)MindKind.Decide) && (r.Options == null || r.Options.Count < 2)) why = "thiếu lựa chọn";
            else if (r.Kind == (int)MindKind.Decide ? Many(r.Options, MaxDecideOptions, MaxDecideChars) : Many(r.Options, MaxOptions, MaxOptionChars)) why = "lựa chọn quá dài";
            else if (r.Foe != null && Long(r.Foe.Name, 40)) why = "tên đối thủ quá dài";
            else
            {
                foreach (float t in r.Pet.Traits)
                    if (float.IsNaN(t) || t < 0f || t > 1f) why = "tính nết sai";
            }
            return why == null;
        }

        /// <summary>Làm sạch câu trả lời theo loại yêu cầu (cắt độ dài, bỏ dấu định dạng, kẹp số). null nếu không còn gì dùng được.</summary>
        public static MindReply Sanitize(MindReply r, MindKind kind)
        {
            if (r == null) return null;
            var o = new MindReply { Model = BrainRules.Clean(r.Model, 60) };
            if (kind == MindKind.Reflect)
            {
                o.Diary = BrainRules.Clean(r.Diary, MaxDiaryChars);
                o.Summary = BrainRules.Clean(r.Summary, BrainRules.MaxSummaryChars);
                if (r.Memories != null)
                    foreach (string m in r.Memories)
                    {
                        string c = BrainRules.Clean(m, BrainRules.MaxMemoryChars);
                        if (c != null && o.Memories.Count < MaxNewMemories) o.Memories.Add(c);
                    }
                for (int i = 0; i < BrainRules.TraitCount; i++)
                {
                    float v = r.Nudges != null && i < r.Nudges.Count ? r.Nudges[i] : 0f;
                    o.Nudges.Add(float.IsNaN(v) ? 0f : Math.Max(-MaxNudge, Math.Min(MaxNudge, v)));
                }
                o.Dream = r.Dream >= 0 && r.Dream <= 4 ? r.Dream : -1;
            }
            if ((kind == MindKind.Reflect || kind == MindKind.Thoughts) && r.Thoughts != null)
                foreach (BrainThought t in r.Thoughts)
                {
                    if (t == null || t.Cue < 0 || t.Cue >= CueCount) continue;
                    string c = BrainRules.CleanThought(t.Text);
                    if (c != null && o.Thoughts.Count < BrainRules.MaxThoughts) o.Thoughts.Add(new BrainThought { Cue = t.Cue, Text = c });
                }
            if (kind == MindKind.Plan && r.Plan != null)
                o.Plan = new BattlePlan
                {
                    Aggression = Unit(r.Plan.Aggression),
                    Guard = Unit(r.Plan.Guard),
                    Special = Unit(r.Plan.Special),
                    HoldUltimate = r.Plan.HoldUltimate,
                    Parry = r.Plan.Parry,
                    Tactic = BrainRules.Clean(r.Plan.Tactic, MaxTacticChars),
                    Shout = BrainRules.Clean(r.Plan.Shout, MaxShoutChars),
                    FromMind = true,
                };
            if (kind == MindKind.Intent || kind == MindKind.Ponder || kind == MindKind.Decide)
            {
                o.Choice = r.Choice >= 0 && r.Choice < MaxOptions ? r.Choice : -1;
                o.Reason = BrainRules.Clean(r.Reason, MaxReasonChars);
            }
            bool line = kind == MindKind.Chat || kind == MindKind.Wish || kind == MindKind.Say || kind == MindKind.Think;
            if (line) o.Answer = BrainRules.Clean(r.Answer, MaxAnswerChars);
            bool any = line ? o.Answer != null
                     : kind == MindKind.Reflect ? o.Diary != null || o.Summary != null
                     : kind == MindKind.Thoughts ? o.Thoughts.Count > 0
                     : kind == MindKind.Intent || kind == MindKind.Ponder || kind == MindKind.Decide ? o.Choice >= 0
                     : o.Plan != null;
            return any ? o : null;
        }

        private static float Unit(float v) => float.IsNaN(v) ? 0.5f : Math.Max(0f, Math.Min(1f, v));

        private static bool Long(string s, int max) => s != null && s.Length > max;

        private static bool Many(List<string> list, int count, int chars) => list != null && (list.Count > count || list.Exists(s => s != null && s.Length > chars));
    }
}
