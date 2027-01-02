using System;
using System.Collections.Generic;
using System.Globalization;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Online
{
    public sealed class LocalFriendRow
    {
        public string Id;

        /// <summary>Số hiệu trong <see cref="Town"/>.</summary>
        public int Identity;

        /// <summary>0 = đang xin kết bạn, 1 = bạn, 2 = đã từ chối / hủy (không tự quay lại), 3 = mình mời, chờ họ trả lời.</summary>
        public int State;
        public int Bond, BondToday;
        public string BondDay;
        public int Unread;
        public int Decor;
        public List<FriendLine> Lines = new List<FriendLine>();

        /// <summary>Sắp trả lời: lúc nào (ms, 0 = không), về chuyện gì (-1 = câu <see cref="Said"/> của bạn, còn lại = TalkOpen).</summary>
        public long DueMs;
        public int Due;
        public string Said;

        /// <summary>Giai đoạn của bé họ lần cuối mình biết (-1 = chưa biết): lên giai đoạn thì họ khoe.</summary>
        public int Stage = -1;

        /// <summary>Lần cuối 2 bé chơi với nhau.</summary>
        public long PlayedMs;

        /// <summary>G116: mình xin qua nhà họ (VisitAskState): gửi lúc nào, họ trả lời lúc nào, sắp trả lời lúc nào.</summary>
        public int AskState;
        public long AskedMs, AnsweredMs, ReplyMs;

        /// <summary>G116: họ xin qua nhà mình: gửi lúc nào, mình trả lời lúc nào.</summary>
        public int KnockState;
        public long KnockMs, KnockAnsweredMs;
    }

    public sealed class LocalFriendsData
    {
        public List<LocalFriendRow> Rows = new List<LocalFriendRow>();
        public long NextLine = 1;

        /// <summary>Ngày (yyyy-MM-dd) có hàng xóm mới sang làm quen gần nhất.</summary>
        public string LastDay;

        /// <summary>Hàng xóm nhắn trước: ngày nào, mấy lần, lần cuối lúc nào; rủ đấu ngày nào.</summary>
        public string TalkDay, DuelDay;
        public int Talks;

        /// <summary>Hôm nay đã cộng bao nhiêu điểm thân với cả xóm.</summary>
        public string BondDay;
        public int BondToday;
        public long TalkMs, OpenMs;

        /// <summary>G116: cổng vườn nhà mình đang đóng; đổi mà chưa gửi được lên máy chủ.</summary>
        public bool GateClosed, GateUnsent;

        /// <summary>G116: hôm nay hàng xóm đã ghé chơi / xin qua mấy lần, lần cuối lúc nào.</summary>
        public string VisitDay;
        public int Visits, Knocks;
        public long VisitMs;
    }

    /// <summary>Hàng xóm trả lời lời khiêu chiến: sau mấy giây, nhận lời hay vì sao không.</summary>
    public struct DuelAnswer
    {
        public float Seconds;
        public bool Yes;
        public string Why;
    }

    /// <summary>
    /// Bạn bè là hàng xóm của game (GDD G103, G114): người trong <see cref="Town"/>, có giờ vào game, bé lớn dần, nhắn tin theo giọng riêng. Giao diện ghi rõ là hàng xóm,
    /// không giả làm người thật. Chưa có máy chủ thì họ là toàn bộ danh sách; có máy chủ thì đứng sau bạn thật (<see cref="MixedFriends"/>). Lưu file riêng "friends".
    /// Không cho Coin, giờ lớn hay Elo: chỉ có điểm thân của 2 bé, trần như bạn thật.
    /// </summary>
    public sealed partial class LocalFriends : IFriendSource
    {
        public const string SaveKey = "friends";
        public const int MaxNeighbours = 20, MaxAsking = 4, MaxSent = 6, LinesKept = 60;

        /// <summary>Họ tự nhắn trước tối đa bấy nhiêu lần 1 ngày (cả xóm cộng lại), cách nhau ít nhất bấy nhiêu phút.</summary>
        public const int TalksPerDay = 4, TalkGapMinutes = 9;

        /// <summary>Điểm thân với cả xóm cộng lại 1 ngày: có nhiều hàng xóm hơn cũng không dẫn bé qua lại để bé vui mãi được.</summary>
        public const int BondPerDay = 60;

        private const int Asking = 0, Friend = 1, Gone = 2, Waiting = 3, AnswerSaid = -1;
        private const string Prefix = "home-";

        private readonly ISaveService _save;
        private readonly ITimeProvider _time;
        private readonly IRandom _rng;
        private readonly GameConfig _cfg;
        private readonly Func<FriendPet> _mine;
        private readonly LocalFriendsData _data;
        private readonly Dictionary<string, float> _left = new Dictionary<string, float>();   // đang mở game: đếm giây tới lúc trả lời
        private float _ran, _lookIn = 20f;
        private long _aroundKey = -1;
        private List<FriendInfo> _around = new List<FriendInfo>();

        public LocalFriends(ISaveService save, ITimeProvider time, IRandom rng, GameConfig cfg, Func<FriendPet> mine)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            _cfg = cfg ?? throw new ArgumentNullException(nameof(cfg));
            _mine = mine ?? throw new ArgumentNullException(nameof(mine));
            _data = save.TryLoad(SaveKey, out LocalFriendsData d) && d?.Rows != null ? d : new LocalFriendsData();
            foreach (LocalFriendRow r in _data.Rows)   // bạn từ bản trước: coi như đã biết bé họ tới đâu, không báo "vừa lên" cho cả loạt
                if (r.State == Friend && r.Stage < 0) r.Stage = (int)Town.StageAt(Town.LifeOf(r.Identity), time.UtcNow);
        }

        /// <summary>Mã này là hàng xóm của game, không phải người thật.</summary>
        public static bool IsNear(string id) => id != null && id.StartsWith(Prefix, StringComparison.Ordinal);

        /// <summary>Mã bạn ↔ số trong xóm.</summary>
        public static string IdOf(int who) => Prefix + who.ToString(CultureInfo.InvariantCulture);
        public static int? NumberOf(string id) => IsNear(id) && int.TryParse(id.Substring(Prefix.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : (int?)null;

        public bool Live => false;
        public bool Ready => true;
        public event Action<FriendMsg> News;

        /// <summary>Còn đón hàng xóm mới sang làm quen khi chưa tới bấy nhiêu nhà (có bạn thật rồi thì ít lại).</summary>
        public int Limit { get; set; } = MaxNeighbours;

        /// <summary>Hàng xóm rủ đấu giao hữu; trả true = đã hỏi người chơi (false = đang bận, để lần khác).</summary>
        public Func<FriendInfo, bool> WantsDuel { get; set; }

        private string Today => _time.UtcNow.ToLocalTime().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        private long Now => Ms(_time.UtcNow);
        private static long Ms(DateTime utc) => new DateTimeOffset(utc).ToUnixTimeMilliseconds();

        /// <summary>Số hiệu các hàng xóm đã là bạn (công viên ưu tiên cho họ ra gặp bạn).</summary>
        public IEnumerable<int> Ids()
        {
            foreach (LocalFriendRow r in _data.Rows)
                if (r.State == Friend) yield return r.Identity;
        }

        public bool Knows(int who) => _data.Rows.Exists(r => r.Identity == who && r.State == Friend);

        // ------------------------------------------------------------------ danh sách

        public void List(Action<FriendsReply, string> done)
        {
            Arrive();
            WhileAway();
            done(Reply(0), null);
        }

        public void Add(string code, Action<FriendsReply, string> done) =>
            done(null, "Kết bạn bằng mã cần máy chủ, mà bản này đang chơi không mạng. Bạn làm quen với hàng xóm trước nhé");

        public void Accept(string id, Action<FriendsReply, string> done)
        {
            LocalFriendRow r = Row(id, Asking);
            if (r != null)
            {
                Befriended(r);
                Write(r, false, FriendLineKind.Text, NeighbourTalk.Open(TalkOpen.NewFriend, Scene(r), _rng), Now);
                r.Unread = 1;
                Save();
            }
            done(Reply(0), null);
        }

        private void Befriended(LocalFriendRow r)
        {
            r.State = Friend;
            r.Stage = (int)Town.StageAt(Town.LifeOf(r.Identity), _time.UtcNow);
            r.DueMs = 0;
        }

        public void Remove(string id, bool block, Action<FriendsReply, string> done)
        {
            LocalFriendRow r = Row(id);
            if (r != null)
            {
                r.State = Gone;
                r.Lines.Clear();
                r.Unread = 0;
                r.DueMs = 0;
                r.Said = null;
                r.AskState = r.KnockState = 0;
                Save();
            }
            if (id != null) _left.Remove(id);
            done(Reply(0), null);
        }

        /// <summary>Mời 1 người trong xóm kết bạn (gặp ở công viên, hoặc mục "Quanh đây"). Trả 1 câu báo; họ trả lời sau chốc lát.</summary>
        public string Invite(int who)
        {
            TownPerson p = Town.Of(who);
            LocalFriendRow r = _data.Rows.Find(x => x.Identity == who);
            if (r != null && r.State == Friend) return "Bạn và " + p.Name + " đã là bạn rồi";
            if (r != null && r.State == Waiting) return p.Name + " chưa trả lời lời mời trước";
            if (r != null && r.State == Asking)
            {
                Accept(r.Id, (_, __) => { });
                News?.Invoke(new FriendMsg { What = FriendMsg.List });
                return "Bạn và " + p.Name + " đã là bạn bè!";
            }
            if (Count(Friend) >= FriendRules.MaxFriends) return "Danh sách bạn đã đầy";
            if (Count(Waiting) >= MaxSent) return "Bạn đang chờ nhiều lời mời quá, đợi mọi người trả lời đã nhé";
            if (r == null) _data.Rows.Add(r = NewRow(who));
            r.State = Waiting;
            r.Bond = r.BondToday = 0;
            Promise(r, TalkOpen.Accepted, Town.At(who, _time.UtcNow).Online ? 5.0 + 40.0 * _rng.NextDouble() : Away(who, 300.0));
            Save();
            News?.Invoke(new FriendMsg { What = FriendMsg.List });
            return "Đã gửi lời mời kết bạn tới " + p.Name;
        }

        private int Count(int state) => _data.Rows.FindAll(r => r.State == state).Count;

        private LocalFriendRow NewRow(int who) => new LocalFriendRow { Id = Prefix + who, Identity = who, Decor = Town.DecorAt(Town.LifeOf(who), _time.UtcNow) };

        /// <summary>Vài người trong xóm đang chơi lúc này mà mình chưa quen (mục "Quanh đây"). 5 phút đổi một lượt.</summary>
        public IReadOnlyList<FriendInfo> Around(int count)
        {
            long key = Now / 300000L * 64 + Math.Min(63, _data.Rows.FindAll(r => r.State != Gone).Count);
            if (key == _aroundKey) return _around;
            _aroundKey = key;
            DateTime now = _time.UtcNow;
            List<int> all = Town.Playing(now);
            var rng = new SeededRandom((ulong)(Now / 300000L), 71UL);
            _around = new List<FriendInfo>();
            while (all.Count > 0 && _around.Count < count)
            {
                int i = rng.Next(all.Count), who = all[i];
                all[i] = all[all.Count - 1];
                all.RemoveAt(all.Count - 1);
                if (_data.Rows.Exists(r => r.Identity == who && r.State != Gone)) continue;
                _around.Add(Info(NewRow(who)));
            }
            return _around;
        }

        // ------------------------------------------------------------------ nhắn tin

        public void Chat(string id, Action<FriendChat, string> done)
        {
            LocalFriendRow r = Row(id, Friend);
            if (r == null)
            {
                done(null, "Không còn là bạn nữa");
                return;
            }
            if (r.Unread > 0)
            {
                r.Unread = 0;
                Save();
            }
            done(new FriendChat { Lines = new List<FriendLine>(r.Lines) }, null);
        }

        public void Say(string id, string text, Action<FriendChat, string> done)
        {
            LocalFriendRow r = Row(id, Friend);
            if (r != null)
            {
                bool talking = r.Lines.Count > 0 && !r.Lines[r.Lines.Count - 1].Mine && Now - r.Lines[r.Lines.Count - 1].Ms < 240000L;   // đang nói chuyện dở: họ cầm máy sẵn
                Write(r, true, FriendLineKind.Text, text, Now);
                r.Said = text;   // nhắn liền mấy tin: trả lời 1 lần, theo tin cuối
                double typing = (Town.LifeOf(r.Identity).Voice == TownVoice.Short ? 1.4 : 2.2) + 4.0 * _rng.NextDouble();
                Promise(r, null, talking || Town.At(r.Identity, _time.UtcNow).Online ? typing : Away(r.Identity, 45.0 + typing));
                Save();
            }
            Chat(id, done);
        }

        /// <summary>Không mở game thì lát sau mới thấy tin; đang ngủ thì sáng dậy.</summary>
        private double Away(int who, double atLeast)
        {
            DateTime now = _time.UtcNow, up = Town.AwakeUtc(who, now);
            return up > now ? (up - now).TotalSeconds + 1500.0 * _rng.NextDouble() : atLeast + 240.0 * _rng.NextDouble() * (1.2 - Town.LifeOf(who).Social);
        }

        /// <param name="why">null = trả lời câu bạn vừa nhắn.</param>
        private void Promise(LocalFriendRow r, TalkOpen? why, double seconds)
        {
            r.Due = why == null ? AnswerSaid : (int)why.Value;
            r.DueMs = Now + (long)(seconds * 1000.0);
            _left[r.Id] = (float)seconds;
        }

        public void Visited(string id, VisitReport visit, Action<FriendsReply, string> done)
        {
            LocalFriendRow r = Row(id, Friend);
            if (r == null)
            {
                done(Reply(0), "Không còn là bạn nữa");
                return;
            }
            string day = Today;
            if (r.BondDay != day)
            {
                r.BondDay = day;
                r.BondToday = 0;
            }
            if (_data.BondDay != day)
            {
                _data.BondDay = day;
                _data.BondToday = 0;
            }
            int gain = Math.Min(FriendRules.Gain(visit, r.BondToday), Math.Max(0, BondPerDay - _data.BondToday));
            _data.BondToday += gain;
            r.Bond += gain;
            r.BondToday += gain;
            r.PlayedMs = Now;
            if (gain > 0)
            {
                Write(r, true, FriendLineKind.Visit, "Hai bé vừa chơi với nhau: " + FriendRules.Describe(visit) + ".", Now);
                if (r.DueMs == 0 && _rng.Next(3) > 0) Promise(r, TalkOpen.AfterVisit, 6.0 + 30.0 * _rng.NextDouble());
            }
            Save();
            done(Reply(gain), null);
        }

        public void PutPet(FriendPet pet, Action<bool> done) => done(true);

        // ------------------------------------------------------------------ khiêu chiến

        /// <summary>Khiêu chiến hàng xóm đang chơi: nghĩ vài giây rồi nhận lời, hoặc đang dở việc.</summary>
        public DuelAnswer AskDuel(string id)
        {
            LocalFriendRow r = Row(id, Friend);
            var a = new DuelAnswer { Seconds = 2f + 5f * (float)_rng.NextDouble(), Yes = r != null };
            if (r == null) return a;
            TownDoing doing = Town.At(r.Identity, _time.UtcNow).Doing;
            double no = doing == TownDoing.Hunt || doing == TownDoing.Tower ? 0.35 : doing == TownDoing.Arena ? 0.05 : 0.1;
            if (_rng.NextDouble() >= no) return a;
            a.Yes = false;
            a.Why = doing == TownDoing.Hunt ? "đang săn quái dở" : doing == TownDoing.Tower ? "đang leo tháp dở" : doing == TownDoing.Arena ? "đang đấu trận khác" : "bận chút, lát nữa nhé";
            return a;
        }

        /// <summary>Đấu giao hữu xong: ghi kết quả vào khung nhắn tin, họ nhắn 1 câu. `score`: 1 = mình thắng, 0 = mình thua, 0,5 = hòa.</summary>
        public void Dueled(string id, double score)
        {
            LocalFriendRow r = Row(id, Friend);
            if (r == null) return;
            string name = Town.Of(r.Identity).Name;
            Write(r, true, FriendLineKind.Duel, score > 0.75 ? "Bạn thắng trận giao hữu!" : score < 0.25 ? name + " thắng trận giao hữu!" : "Hai bé vừa đấu một trận, hòa nhau!", Now);
            if (r.DueMs == 0) Promise(r, score > 0.75 ? TalkOpen.AfterTheyLost : score < 0.25 ? TalkOpen.AfterTheyWon : TalkOpen.AfterDraw, 4.0 + 12.0 * _rng.NextDouble());
            Save();
        }

        // ------------------------------------------------------------------ theo giờ

        public void Update(float dt)
        {
            _ran += dt;
            long now = Now;
            foreach (LocalFriendRow r in _data.Rows.ToArray())
            {
                if (r.DueMs == 0) continue;
                if (_left.TryGetValue(r.Id, out float left)) _left[r.Id] = left -= dt;
                else left = 1f;
                if (left <= 0f || now >= r.DueMs) Keep(r, now >= r.DueMs ? r.DueMs : now);
            }
            TickGate();
            if ((_lookIn -= dt) > 0f) return;
            _lookIn = 20f;
            WhileAway();   // app ngủ nền cả buổi rồi mở lại
            if (Now > _data.OpenMs + 180000L)
            {
                _data.OpenMs = Now;
                Save();
            }
            MaybeKnock();
            if (_ran > 60f) Chatter();
        }

        /// <summary>Tới lúc trả lời / nhận lời.</summary>
        private void Keep(LocalFriendRow r, long ms)
        {
            int due = r.Due;
            r.DueMs = 0;
            _left.Remove(r.Id);
            if (r.State == Waiting)
            {
                if (_rng.NextDouble() > 0.82 + 0.18 * Town.LifeOf(r.Identity).Social)   // có người không nhận
                {
                    r.State = Gone;
                    Save();
                    News?.Invoke(new FriendMsg { What = FriendMsg.List });
                    return;
                }
                Befriended(r);
                Save();
                News?.Invoke(new FriendMsg { What = FriendMsg.List });
            }
            if (r.State != Friend) return;
            TalkScene s = Scene(r, FromMs(ms));
            string text = due == AnswerSaid ? NeighbourTalk.Reply(r.Said, s, _rng) : NeighbourTalk.Open((TalkOpen)due, s, _rng);
            r.Said = null;
            Tell(r, text, ms);
        }

        private static DateTime FromMs(long ms) => DateTimeOffset.FromUnixTimeMilliseconds(ms).UtcDateTime;

        private void Tell(LocalFriendRow r, string text, long ms)
        {
            FriendLine line = Write(r, false, FriendLineKind.Text, text, ms);
            r.Unread++;
            Save();
            News?.Invoke(new FriendMsg { What = FriendMsg.Chat, Id = r.Id, Line = line });
        }

        /// <summary>Đang mở game: thỉnh thoảng có hàng xóm đang chơi nhắn trước, hoặc rủ đấu.</summary>
        private void Chatter()
        {
            DateTime now = _time.UtcNow;
            NewTalkDay();
            List<LocalFriendRow> on = _data.Rows.FindAll(r => r.State == Friend && r.DueMs == 0 && Town.At(r.Identity, now).Online);
            if (on.Count == 0) return;
            LocalFriendRow who = on[_rng.Next(on.Count)];
            EvolutionStage stage = Town.StageAt(Town.LifeOf(who.Identity), now);
            TownDoing doing = Town.At(who.Identity, now).Doing;
            if (WantsDuel != null && _ran > 240f && _data.DuelDay != Today && doing == TownDoing.Arena && stage >= EvolutionStage.Teen && (_mine()?.Ticket?.Stage ?? 0) >= (int)EvolutionStage.Teen && _rng.Next(6) == 0)
            {
                if (!WantsDuel(Info(who))) return;
                _data.DuelDay = Today;
                Save();
                return;
            }
            bool news = (int)stage > who.Stage;
            if (_data.Talks >= TalksPerDay || Now < _data.TalkMs + TalkGapMinutes * 60000L || !news && _rng.NextDouble() > 0.05 + 0.1 * Town.LifeOf(who.Identity).Social) return;
            if (who.Lines.Count > 0 && Now - who.Lines[who.Lines.Count - 1].Ms < 1800000L) return;   // mới nói chuyện xong
            Start(who, news ? TalkOpen.StageUp : About(who, doing, stage), Now);
        }

        private void NewTalkDay()
        {
            if (_data.TalkDay == Today) return;
            _data.TalkDay = Today;
            _data.Talks = 0;
        }

        private TalkOpen About(LocalFriendRow r, TownDoing doing, EvolutionStage stage)
        {
            if (doing == TownDoing.Park && _rng.Next(2) == 0) return TalkOpen.AtPark;
            if (doing == TownDoing.Arena && stage >= EvolutionStage.Teen && _rng.Next(2) == 0) return TalkOpen.WantDuel;
            if (r.PlayedMs > 0 && Now - r.PlayedMs > 2L * 86400000L && _rng.Next(2) == 0) return TalkOpen.Missed;
            return _rng.Next(3) == 0 ? TalkOpen.Hello : TalkOpen.Daily;
        }

        private void Start(LocalFriendRow r, TalkOpen why, long ms)
        {
            _data.Talks++;
            _data.TalkMs = Math.Max(_data.TalkMs, ms);
            r.Stage = (int)Town.StageAt(Town.LifeOf(r.Identity), _time.UtcNow);
            Tell(r, NeighbourTalk.Open(why, Scene(r, FromMs(ms)), _rng), ms);
        }

        /// <summary>Mở game lại sau vài giờ: tối đa 2 người đã nhắn lúc họ chơi trong khoảng đó, đúng giờ họ chơi.</summary>
        private void WhileAway()
        {
            long now = Now, last = _data.OpenMs;
            if (last != 0 && now >= last && now - last < 3L * 3600000L) return;
            _data.OpenMs = now;
            Save();
            if (last == 0 || now < last) return;
            NewTalkDay();
            int told = 0;
            foreach (LocalFriendRow r in _data.Rows.ToArray())
            {
                if (told >= 2 || r.State != Friend || r.DueMs != 0) continue;
                TownNow at = Town.At(r.Identity, _time.UtcNow);
                long seen = at.Online ? now - 60000L : Ms(at.FromUtc) - 120000L;
                if (seen <= last || r.Lines.Count > 0 && seen <= r.Lines[r.Lines.Count - 1].Ms) continue;
                bool news = (int)Town.StageAt(Town.LifeOf(r.Identity), _time.UtcNow) > r.Stage;
                if (!news && _rng.NextDouble() > 0.1 + 0.25 * Town.LifeOf(r.Identity).Social) continue;
                Start(r, news ? TalkOpen.StageUp : r.PlayedMs > 0 && now - r.PlayedMs > 2L * 86400000L ? TalkOpen.Missed : _rng.Next(2) == 0 ? TalkOpen.Hello : TalkOpen.Daily, seen);
                told++;
            }
        }

        /// <summary>Hàng xóm sang làm quen: lần đầu 3 nhà có bé sàn sàn tuổi bé mình, sau đó mỗi ngày thêm 1 hoặc 2, không để quá 4 lời mời chờ.</summary>
        private void Arrive()
        {
            string day = Today;
            if (_data.LastDay == day) return;
            int come = _data.LastDay == null ? 3 : 1 + _rng.Next(2), asking = Count(Asking), alive = asking + Count(Friend), mine = _mine()?.Ticket?.Stage ?? (int)EvolutionStage.Child;
            _data.LastDay = day;
            DateTime now = _time.UtcNow;
            List<int> near = Town.Playing(now);
            for (int guard = 0; come > 0 && asking < MaxAsking && alive < Limit && guard < 300; guard++)
            {
                int who = near.Count > 0 && guard < 200 ? near[_rng.Next(near.Count)] : Town.IdAt(_rng.Next(Town.Size), now);
                if (_data.Rows.Exists(r => r.Identity == who)) continue;
                if (guard < 150 && Math.Abs((int)Town.StageAt(Town.LifeOf(who), now) - mine) > 1) continue;
                string pet = Town.Of(who).PetName;
                if (guard < 250 && _data.Rows.Exists(r => r.State != Gone && Town.Of(r.Identity).PetName == pet)) continue;   // 2 nhà cùng tên bé dễ nhầm
                _data.Rows.Add(NewRow(who));
                come--;
                asking++;
                alive++;
            }
            Save();
        }

        /// <summary>Bảng DEV: có ngay 3 lời mời mới / 1 người nhắn trước / 1 người rủ đấu, khỏi chờ.</summary>
        public void DevArrive()
        {
            _data.LastDay = null;
            News?.Invoke(new FriendMsg { What = FriendMsg.List });
        }

        public bool DevTalk()
        {
            List<LocalFriendRow> all = _data.Rows.FindAll(r => r.State == Friend);
            if (all.Count == 0) return false;
            LocalFriendRow r = all[_rng.Next(all.Count)];
            TownNow at = Town.At(r.Identity, _time.UtcNow);
            Start(r, About(r, at.Doing, Town.StageAt(Town.LifeOf(r.Identity), _time.UtcNow)), Now);
            return true;
        }

        public bool DevDuel()
        {
            LocalFriendRow r = _data.Rows.Find(x => x.State == Friend && Town.StageAt(Town.LifeOf(x.Identity), _time.UtcNow) >= EvolutionStage.Teen);
            return r != null && WantsDuel != null && WantsDuel(Info(r));
        }

        // ------------------------------------------------------------------

        private FriendsReply Reply(int gained)
        {
            var all = new FriendsReply { Gained = gained, GateOpen = GateOpen, Visits = Knocking() };
            foreach (LocalFriendRow r in _data.Rows)
                if (r.State != Gone) (r.State == Friend ? all.Friends : r.State == Asking ? all.Requests : all.Sent).Add(Info(r));
            return all;
        }

        private FriendInfo Info(LocalFriendRow r)
        {
            DateTime utc = _time.UtcNow;
            OpponentInfo o = Town.PlayerAt(r.Identity, utc, _cfg);
            TownNow at = Town.At(r.Identity, utc);
            var f = new FriendInfo
            {
                Id = r.Id, Name = o.Name, Elo = o.Elo, Online = at.Online, SeenMs = at.Online ? 0 : Ms(at.FromUtc), Doing = (int)at.Doing,
                Bond = r.Bond, BondToday = r.BondDay == Today ? r.BondToday : 0, Unread = r.Unread, Last = r.Lines.Count > 0 ? r.Lines[r.Lines.Count - 1] : null,
                Pet = new FriendPet
                {
                    Decor = r.Decor | Town.DecorAt(Town.LifeOf(r.Identity), utc),
                    Ticket = new NetTicket
                    {
                        PetName = o.PetName, DnaCode = o.DnaCode, Stage = (int)o.Stage, Form = (int)o.Form, Accessory = (int)o.Accessory,
                        Stats = NetStats.From(o.Stats), LearnedMask = o.LearnedMask, Moves = o.Moves,
                        Ways = PetWays.Neighbour(o.DnaCode, (int)o.Stage).Write(),
                    },
                },
            };
            FillGate(f, r);
            return f;
        }

        private TalkScene Scene(LocalFriendRow r) => Scene(r, _time.UtcNow);

        private TalkScene Scene(LocalFriendRow r, DateTime utc)
        {
            TownPerson p = Town.Of(r.Identity);
            var s = new TalkScene
            {
                Pet = p.PetName, MyPet = _mine()?.Ticket?.PetName, Voice = p.Life.Voice, Doing = Town.At(r.Identity, utc).Doing, Stage = Town.StageAt(p.Life, utc), Bond = FriendRules.Level(r.Bond),
                Elo = Town.EloAt(p.Life, utc, _cfg.Rank), Hour = Town.HourOf(utc),
            };
            for (int i = r.Lines.Count - 1; i >= 0 && s.Recent.Count < 8; i--)
                if (!r.Lines[i].Mine) s.Recent.Add(r.Lines[i].Text);
            return s;
        }

        private LocalFriendRow Row(string id, int state = -1) => _data.Rows.Find(r => r.Id == id && (state < 0 || r.State == state));

        private FriendLine Write(LocalFriendRow r, bool mine, FriendLineKind kind, string text, long ms)
        {
            var line = new FriendLine { Id = _data.NextLine++, Mine = mine, Kind = (int)kind, Text = text, Ms = ms };
            r.Lines.Add(line);
            if (r.Lines.Count > LinesKept) r.Lines.RemoveRange(0, r.Lines.Count - LinesKept);
            return line;
        }

        private void Save() => _save.Save(SaveKey, _data);
    }

    /// <summary>
    /// Có máy chủ (GDD G114): bạn thật đứng trước, hàng xóm của game theo sau trong nhóm riêng. Mất mạng thì bạn thật giữ danh sách cũ, hàng xóm vẫn chơi được.
    /// Càng có nhiều bạn thật thì càng ít hàng xóm sang làm quen, đủ <see cref="EnoughPeople"/> bạn thật là thôi.
    /// </summary>
    public sealed class MixedFriends : IFriendSource
    {
        public const int EnoughPeople = 10;

        private readonly IFriendSource _people;
        private FriendsReply _last = new FriendsReply();
        private bool _wasReady, _heard;

        public MixedFriends(IFriendSource people, LocalFriends near)
        {
            _people = people ?? throw new ArgumentNullException(nameof(people));
            Near = near ?? throw new ArgumentNullException(nameof(near));
            Near.Limit = EnoughPeople;
            _people.News += m => News?.Invoke(m);
            Near.News += m => News?.Invoke(m);
        }

        public LocalFriends Near { get; }
        public bool Live => _people.Live;
        public bool Ready => true;   // hàng xóm lúc nào cũng có
        public event Action<FriendMsg> News;

        private IFriendSource Of(string id) => LocalFriends.IsNear(id) ? Near : _people;

        /// <summary>Gộp: `people` = trả lời mới của máy chủ (null = giữ bản trước).</summary>
        private FriendsReply Merge(FriendsReply people, FriendsReply near)
        {
            if (people != null)
            {
                _last = people;
                _heard = true;
            }
            if (people != null) _age = 0f;
            else Grow();
            Near.Limit = Math.Max(0, EnoughPeople - (_last.Friends?.Count ?? 0));
            var all = new FriendsReply { Code = _last.Code, Gained = (people?.Gained ?? 0) + (near?.Gained ?? 0), Partial = !_heard };
            if (near == null) Near.List((r, _) => near = r);
            foreach (FriendsReply r in new[] { _last, near })
            {
                if (r.Friends != null) all.Friends.AddRange(r.Friends);
                if (r.Requests != null) all.Requests.AddRange(r.Requests);
                if (r.Sent != null) all.Sent.AddRange(r.Sent);
                if (r.Visits != null) (all.Visits ?? (all.Visits = new List<VisitAsk>())).AddRange(r.Visits);
            }
            if (people?.GateOpen != null && !Near.GateUnsent) Near.TakeGate(people.GateOpen.Value);
            all.GateOpen = Near.GateOpen;
            all.OldServer = _heard && _last.GateOpen == null;
            return all;
        }

        private float _age;   // bản trả lời của máy chủ đang giữ đã cũ mấy giây

        /// <summary>Ghép lại bản cũ của máy chủ: các số "còn mấy giây" (G116) trừ đi phần đã trôi qua, không thì lời xin sống lại từ đầu.</summary>
        private void Grow()
        {
            int s = (int)_age;
            if (s <= 0) return;
            _age -= s;
            if (_last.Friends != null)
                foreach (FriendInfo f in _last.Friends)
                    if (f.Ask != 0 && (f.AskLeft = Math.Max(0, f.AskLeft - s)) == 0) f.Ask = 0;
            if (_last.Visits == null) return;
            foreach (VisitAsk v in _last.Visits) v.LeftSeconds -= s;
            _last.Visits.RemoveAll(v => v.LeftSeconds <= 0);
        }

        private Action<FriendsReply, string> FromPeople(Action<FriendsReply, string> done) => (r, err) => done(r == null ? null : Merge(r, null), err);

        private Action<FriendsReply, string> FromNear(Action<FriendsReply, string> done) => (r, err) => done(r == null ? null : Merge(null, r), err);

        public void List(Action<FriendsReply, string> done)
        {
            if (!_people.Ready) done(Merge(null, null), "Đang nối máy chủ, bạn bè thật sẽ hiện khi có mạng");
            else if (Near.GateUnsent && !_sendingGate) SendGate(done);   // đổi cổng lúc mất mạng: gửi lên trước đã
            else _people.List((r, err) => done(Merge(r, null), err));
        }

        public void Add(string code, Action<FriendsReply, string> done)
        {
            if (_people.Ready) _people.Add(code, FromPeople(done));
            else done(null, "Chưa nối được máy chủ, bạn thử lại nhé");
        }

        public void Accept(string id, Action<FriendsReply, string> done) => Of(id).Accept(id, LocalFriends.IsNear(id) ? FromNear(done) : FromPeople(done));
        public void Remove(string id, bool block, Action<FriendsReply, string> done) => Of(id).Remove(id, block, LocalFriends.IsNear(id) ? FromNear(done) : FromPeople(done));
        public void Visited(string id, VisitReport visit, Action<FriendsReply, string> done) => Of(id).Visited(id, visit, LocalFriends.IsNear(id) ? FromNear(done) : FromPeople(done));
        public void Chat(string id, Action<FriendChat, string> done) => Of(id).Chat(id, done);
        public void Say(string id, string text, Action<FriendChat, string> done) => Of(id).Say(id, text, done);
        public void Knock(string id, Action<FriendsReply, string> done) => Of(id).Knock(id, LocalFriends.IsNear(id) ? FromNear(done) : FromPeople(done));
        public void CancelKnock(string id, Action<FriendsReply, string> done) => Of(id).CancelKnock(id, LocalFriends.IsNear(id) ? FromNear(done) : FromPeople(done));
        public void AnswerKnock(string id, bool yes, Action<FriendsReply, string> done) => Of(id).AnswerKnock(id, yes, LocalFriends.IsNear(id) ? FromNear(done) : FromPeople(done));

        private bool _sendingGate;

        /// <summary>Cổng đổi ngay trên máy (hàng xóm theo liền), rồi gửi lên máy chủ cho bạn thật; chưa gửi được thì nhớ lại, nối được là gửi.</summary>
        public void SetGate(bool open, Action<FriendsReply, string> done)
        {
            Near.SetGate(open, (_, __) => { });
            Near.GateUnsent = true;
            if (_people.Ready) SendGate(done);
            else done(Merge(null, null), null);
        }

        private void SendGate(Action<FriendsReply, string> done)
        {
            _sendingGate = true;
            bool open = Near.GateOpen;
            _people.SetGate(open, (r, err) =>
            {
                _sendingGate = false;
                if (err == null && Near.GateOpen == open) Near.GateUnsent = false;
                if (err == null) done(Merge(r, null), null);
                else _people.List((list, why) => done(Merge(list, null), why));   // máy chủ bản cũ không có cổng: danh sách bạn vẫn phải tải được
            });
        }

        public void PutPet(FriendPet pet, Action<bool> done)
        {
            if (_people.Ready) _people.PutPet(pet, done);
            else done(false);
        }

        public void Update(float dt)
        {
            _age += dt;
            _people.Update(dt);
            Near.Update(dt);
            if (_people.Ready == _wasReady) return;
            _wasReady = _people.Ready;
            if (_wasReady) News?.Invoke(new FriendMsg { What = FriendMsg.List });   // vừa đăng nhập xong: tải bạn thật ngay
        }
    }
}
