using System;
using System.Collections.Generic;
using System.Text;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Online
{
    /// <summary>Nơi chứa danh sách bạn: máy chủ (bạn thật) hoặc trên máy (hàng xóm của game, lúc chưa có máy chủ). `done` nhận (kết quả, lỗi); lỗi null = được.</summary>
    public interface IFriendSource
    {
        /// <summary>Bạn là người thật qua máy chủ.</summary>
        bool Live { get; }

        /// <summary>Gọi được ngay (máy chủ: tài khoản đã đăng nhập).</summary>
        bool Ready { get; }

        void List(Action<FriendsReply, string> done);
        void Add(string code, Action<FriendsReply, string> done);
        void Accept(string id, Action<FriendsReply, string> done);
        void Remove(string id, bool block, Action<FriendsReply, string> done);
        void Chat(string id, Action<FriendChat, string> done);
        void Say(string id, string text, Action<FriendChat, string> done);
        void Visited(string id, VisitReport visit, Action<FriendsReply, string> done);
        void PutPet(FriendPet pet, Action<bool> done);

        /// <summary>G116: đóng / mở cổng vườn nhà mình; cổng nhà bạn đóng thì xin qua, rút lời xin; trả lời người xin qua nhà mình.</summary>
        void SetGate(bool open, Action<FriendsReply, string> done);
        void Knock(string id, Action<FriendsReply, string> done);
        void CancelKnock(string id, Action<FriendsReply, string> done);
        void AnswerKnock(string id, bool yes, Action<FriendsReply, string> done);
        void Update(float dt);

        /// <summary>Có tin nhắn mới / danh sách đổi từ phía bên kia.</summary>
        event Action<FriendMsg> News;
    }

    /// <summary>
    /// Bạn bè (GDD G103) phía máy khách: danh sách, lời mời, chưa đọc, khung nhắn tin đang mở, gửi "thẻ bé" của mình lên cho bạn qua thăm.
    /// Giao diện chỉ đọc lớp này; không biết bạn ở máy chủ hay là hàng xóm của game. Gọi <see cref="Update"/> mỗi frame trên luồng chính.
    /// </summary>
    public sealed class SocialService
    {
        /// <summary>Hỏi lại danh sách mỗi bấy nhiêu giây (bạn online / offline); thẻ bé đổi thì gửi lại thưa nhất mỗi bấy nhiêu giây.</summary>
        public const float RefreshSeconds = 90f, CardSeconds = 20f;

        private readonly IFriendSource _src;
        private FriendsReply _all = new FriendsReply();
        private float _refreshIn, _cardIn = 3f;
        private bool _asking, _sending;
        private string _sentCard;

        public SocialService(IFriendSource source)
        {
            _src = source ?? throw new ArgumentNullException(nameof(source));
            Near = source as LocalFriends ?? (source as MixedFriends)?.Near;
            _src.News += OnNews;
        }

        /// <summary>Phần hàng xóm của game trong danh sách (null = không có).</summary>
        public LocalFriends Near { get; }

        public bool Live => _src.Live;
        public bool Ready => _src.Ready;

        /// <summary>Đã có danh sách ít nhất 1 lần.</summary>
        public bool Loaded { get; private set; }

        /// <summary>Lỗi của lần hỏi danh sách gần nhất (null = ổn).</summary>
        public string Error { get; private set; }

        public string Code => _all.Code;
        public IReadOnlyList<FriendInfo> Friends => _all.Friends;
        public IReadOnlyList<FriendInfo> Requests => _all.Requests;
        public IReadOnlyList<FriendInfo> Sent => _all.Sent;

        /// <summary>Có lời mời hoặc tin chưa đọc (chấm đỏ).</summary>
        public int Waiting
        {
            get
            {
                int n = _all.Requests.Count;
                foreach (FriendInfo f in _all.Friends) n += f.Unread;
                return n;
            }
        }

        /// <summary>Thẻ bé hiện tại của mình (App soạn); null = đang không có bé.</summary>
        public Func<FriendPet> MyPet { get; set; }

        /// <summary>Danh sách vừa đổi.</summary>
        public event Action Changed;

        /// <summary>Bạn vừa nhắn (không phải khung chat đang mở) / vừa có lời mời mới: App báo 1 dòng.</summary>
        public event Action<FriendInfo, FriendLine> NewLine;
        public event Action<FriendInfo> NewRequest;

        public FriendInfo Find(string id) => _all.Friends.Find(f => f.Id == id);

        // ---- cổng vườn (G116) ----

        private float _since;   // giây trôi qua từ lần hỏi danh sách gần nhất: các số "còn mấy giây" đếm lùi theo đó, không theo giờ điện thoại

        /// <summary>Cổng vườn nhà mình đang mở.</summary>
        public bool GateOpen => _all.GateOpen ?? Near?.GateOpen ?? true;

        /// <summary>Máy chủ bản cũ: đóng cổng mới chặn được hàng xóm, chưa chặn được bạn thật.</summary>
        public bool GateNeedsNewServer => _all.OldServer;

        /// <summary>Ai đang xin qua nhà mình (hết 15 phút thì tự rời danh sách).</summary>
        public IReadOnlyList<VisitAsk> Visits => _all.Visits ?? (_all.Visits = new List<VisitAsk>());

        /// <summary>Lời xin của người này còn mấy giây / lời xin mình gửi nhà này còn mấy giây.</summary>
        public int LeftOf(VisitAsk a) => Math.Max(0, (int)Math.Ceiling(a.LeftSeconds - _since));
        public int LeftOf(FriendInfo f) => f == null || f.Ask == 0 ? 0 : Math.Max(0, (int)Math.Ceiling(f.AskLeft - _since));

        /// <summary>Lời xin mình gửi nhà này đang ở đâu lúc này.</summary>
        public VisitAskState AskOf(FriendInfo f) => f == null || f.GateOpen != false || LeftOf(f) == 0 ? VisitAskState.None : (VisitAskState)f.Ask;

        /// <summary>Qua nhà này được ngay, khỏi xin.</summary>
        public bool CanWalkIn(FriendInfo f) => f != null && (f.GateOpen != false || AskOf(f) == VisitAskState.Yes);

        /// <summary>Có người vừa xin qua / nhà mình xin qua vừa trả lời (Yes, No) hoặc hết hạn (None).</summary>
        public event Action<VisitAsk> Knocked;
        public event Action<FriendInfo, VisitAskState> KnockAnswered;

        public void SetGate(bool open, Action<string> done = null) => _src.SetGate(open, Then(done));
        public void Knock(string id, Action<string> done = null) => _src.Knock(id, Then(done));
        public void CancelKnock(string id, Action<string> done = null) => _src.CancelKnock(id, Then(done));
        public void AnswerKnock(string id, bool yes, Action<string> done = null)
        {
            _src.AnswerKnock(id, yes, (r, err) =>
            {
                if (r != null) Take(r, null);
                else if (err != null) Refresh();   // thường là lời xin vừa hết hạn: tải lại cho khớp
                done?.Invoke(err);
            });
        }

        private void TickGate(float dt)
        {
            float was = _since;
            _since += dt;
            if (_all.Visits != null && _all.Visits.RemoveAll(a => a.LeftSeconds <= _since) > 0) Changed?.Invoke();
            foreach (FriendInfo f in _all.Friends.ToArray())
            {
                if (f.Ask == 0 || f.AskLeft <= was || f.AskLeft > _since) continue;
                int old = f.Ask;
                f.Ask = 0;
                if (old != (int)VisitAskState.No && f.GateOpen == false) KnockAnswered?.Invoke(f, VisitAskState.None);
                Changed?.Invoke();
            }
        }

        // ---- khung nhắn tin đang mở ----

        public string OpenId { get; private set; }

        /// <summary>Các dòng của khung chat đang mở, cũ trước mới sau.</summary>
        public IReadOnlyList<FriendLine> Lines => _lines;
        private List<FriendLine> _lines = new List<FriendLine>();
        public bool LinesLoaded { get; private set; }
        public string ChatError { get; private set; }

        /// <summary>Tăng mỗi khi khung chat đổi (giao diện biết lúc nào dựng lại).</summary>
        public int ChatVersion { get; private set; }

        public void OpenChat(string id)
        {
            if (OpenId != id)
            {
                OpenId = id;
                _lines = new List<FriendLine>();
                LinesLoaded = false;
                ChatError = null;
                ChatVersion++;
            }
            _src.Chat(id, (c, err) => TakeChat(id, c, err));
        }

        public void CloseChat() => OpenId = null;

        /// <summary>Nhắn cho bạn trong khung chat đang mở. false = tin rỗng. `failed` nhận lý do (chữ còn để gõ lại).</summary>
        public bool Say(string text, Action<string> failed = null)
        {
            string clean = FriendRules.CleanText(text), id = OpenId;
            if (clean == null || id == null) return false;
            _src.Say(id, clean, (c, err) =>
            {
                TakeChat(id, c, err);
                if (err != null) failed?.Invoke(err);
            });
            return true;
        }

        private void TakeChat(string id, FriendChat c, string err)
        {
            FriendInfo f = Find(id);
            if (c != null && f != null)
            {
                bool had = f.Unread > 0;
                if (OpenId == id) f.Unread = 0;
                if (c.Lines.Count > 0) f.Last = c.Lines[c.Lines.Count - 1];
                if (had) Changed?.Invoke();
            }
            if (OpenId != id) return;
            ChatError = err;
            if (c != null)
            {
                _lines = c.Lines;
                LinesLoaded = true;
            }
            ChatVersion++;
        }

        // ---- danh sách ----

        public void Refresh()
        {
            if (_asking || !_src.Ready) return;
            _asking = true;
            _refreshIn = RefreshSeconds;
            _src.List((r, err) =>
            {
                _asking = false;
                Take(r, err);
            });
        }

        /// <summary>Kết bạn bằng mã; `done` nhận lỗi (null = đã gửi lời mời / đã thành bạn).</summary>
        public void Add(string code, Action<string> done)
        {
            string c = FriendRules.NormalizeCode(code);
            if (c == null)
            {
                done?.Invoke("Mã kết bạn có 8 chữ / số, bạn xem lại giúp nhé");
                return;
            }
            if (c == Code)
            {
                done?.Invoke("Đây là mã của chính bạn mà");
                return;
            }
            _src.Add(c, Then(done));
        }

        public void Accept(string id, Action<string> done = null) => _src.Accept(id, Then(done));

        /// <summary>Từ chối lời mời / rút lời mời / hủy bạn; block = chặn luôn.</summary>
        public void Remove(string id, bool block, Action<string> done = null) => _src.Remove(id, block, Then(done));

        /// <summary>2 bé vừa chơi với nhau xong: báo lại, `done` nhận số điểm thân được cộng + lỗi.</summary>
        public void Visited(string id, VisitReport visit, Action<int, string> done)
        {
            _src.Visited(id, visit, (r, err) =>
            {
                int gained = r?.Gained ?? 0;
                Take(r, err);
                done?.Invoke(gained, err);
            });
        }

        private Action<FriendsReply, string> Then(Action<string> done) => (r, err) =>
        {
            if (r != null) Take(r, null);
            done?.Invoke(err);
        };

        private void Take(FriendsReply r, string err)
        {
            Error = err;
            if (r == null)
            {
                Changed?.Invoke();
                return;
            }
            r.Friends = r.Friends ?? new List<FriendInfo>();
            r.Requests = r.Requests ?? new List<FriendInfo>();
            r.Sent = r.Sent ?? new List<FriendInfo>();
            r.Visits = r.Visits ?? new List<VisitAsk>();
            List<VisitAsk> knocks = r.Visits.FindAll(v => _all.Visits == null || !_all.Visits.Exists(x => x.Id == v.Id));
            var answers = new List<FriendInfo>();
            foreach (FriendInfo f in r.Friends)
            {
                FriendInfo old = Find(f.Id);
                if (old != null && old.Ask == (int)VisitAskState.Waiting && (f.Ask == (int)VisitAskState.Yes || f.Ask == (int)VisitAskState.No || f.GateOpen == true)) answers.Add(f);
            }
            _since = 0f;
            var fresh = new List<FriendInfo>();
            foreach (FriendInfo q in r.Requests)
                if (!_all.Requests.Exists(x => x.Id == q.Id)) fresh.Add(q);
            bool first = !Loaded, late = _all.Partial;   // lời mời từ người thật có sẵn từ trước, giờ mới tải được: không phải tin mới
            _all = r;
            Loaded = true;
            FriendInfo open = OpenId != null ? Find(OpenId) : null;
            if (open != null) open.Unread = 0;
            Changed?.Invoke();
            if (!first)
                foreach (FriendInfo q in fresh)
                    if (!late || q.IsNear()) NewRequest?.Invoke(q);
            foreach (VisitAsk v in knocks) Knocked?.Invoke(v);   // kể cả lần đầu mở game: lời xin chỉ sống 15 phút nên lúc nào cũng là tin mới
            foreach (FriendInfo f in answers) KnockAnswered?.Invoke(f, f.Ask == (int)VisitAskState.No ? VisitAskState.No : VisitAskState.Yes);
        }

        private void OnNews(FriendMsg m)
        {
            if (m == null) return;
            FriendInfo f = m.What == FriendMsg.Chat && m.Line != null ? Find(m.Id) : null;
            if (f == null)
            {
                Refresh();
                return;
            }
            f.Last = m.Line;
            if (OpenId == m.Id)
            {
                OpenChat(m.Id);   // đang xem đúng khung này: tải lại (máy chủ ghi là đã đọc)
                return;
            }
            f.Unread++;
            Changed?.Invoke();
            NewLine?.Invoke(f, m.Line);
        }

        public void Update(float dt)
        {
            _src.Update(dt);
            TickGate(dt);
            if (!_src.Ready) return;
            if ((_refreshIn -= dt) <= 0f) Refresh();
            if ((_cardIn -= dt) > 0f || _sending || MyPet == null) return;
            _cardIn = CardSeconds;
            FriendPet pet = MyPet() ?? new FriendPet();
            string card = CardKey(pet);
            if (card == _sentCard) return;
            _sending = true;
            _src.PutPet(pet, ok =>
            {
                _sending = false;
                if (ok) _sentCard = card;
            });
        }

        /// <summary>Thẻ bé có gì khác lần gửi trước không. Chỉ số nhích từng chút theo sức khỏe nên gộp theo nấc, khỏi gửi liên tục.</summary>
        private static string CardKey(FriendPet p)
        {
            NetTicket t = p.Ticket;
            if (t == null) return "-";
            var sb = new StringBuilder();
            sb.Append(t.PetName).Append('|').Append(t.DnaCode).Append('|').Append(t.Stage).Append('|').Append(t.Form).Append('|').Append(t.Accessory).Append('|')
              .Append(t.LearnedMask).Append('|').Append(t.Moves).Append('|').Append(p.Decor).Append('|').Append(t.Ways).Append('|').Append(t.Board);
            if (t.Stats != null)
            {
                FighterStats s = t.Stats.ToStats();
                sb.Append('|').Append(Math.Round(s.Hp / 20f)).Append('|').Append(Math.Round(s.Atk / 5f)).Append('|').Append(Math.Round(s.Def / 5f));
            }
            return sb.ToString();
        }

        /// <summary>Bé của bạn (bản gửi lên lần cuối) → đối thủ do máy điều khiển, lúc bạn vắng. null = bạn chưa có bé.</summary>
        public static OpponentInfo Opponent(FriendInfo f, GameConfig cfg)
        {
            NetTicket t = f?.Pet?.Ticket;
            if (t == null) return null;
            FighterStats st = t.Stats != null ? t.Stats.ToStats() : default;
            OpponentInfo o = ServerNetworkManager.ToOpponent(new NetPlayer
            {
                PlayerId = f.Id, Name = f.Name, PetName = t.PetName, DnaCode = t.DnaCode, Elo = f.Elo, Stage = t.Stage, Form = t.Form, Accessory = t.Accessory,
                Stats = t.Stats, LearnedMask = t.LearnedMask, Moves = t.Moves, Power = PowerOf(st, cfg.Stats),
            });
            var rng = new SeededRandom(Hash(f.Id), 61UL);   // bé này luôn 1 lối đánh
            o.Style = (BotStyle)rng.Next(4);
            o.Skill = Math.Max(0.1f, Math.Min(1f, (f.Elo - 850f) / 900f));
            o.IsGhost = true;
            o.Near = f.IsNear();
            return o;
        }

        public static float PowerOf(FighterStats s, StatsConfig c) => StatsRules.Power(new PetStats { Hp = s.Hp, Atk = s.Atk, Def = s.Def, Spd = s.Spd, Crit = s.Crit }, c);

        internal static ulong Hash(string s)
        {
            ulong h = 14695981039346656037UL;
            foreach (char ch in s ?? "") h = unchecked((h ^ ch) * 1099511628211UL);
            return h;
        }
    }

    /// <summary>Bạn thật qua máy chủ riêng (REST + tin đẩy WebSocket).</summary>
    public sealed class ServerFriends : IFriendSource
    {
        private readonly ServerApi _api;
        private readonly Func<bool> _ready;

        public ServerFriends(ServerApi api, ServerNetworkManager net, Func<bool> ready)
        {
            _api = api ?? throw new ArgumentNullException(nameof(api));
            _ready = ready ?? throw new ArgumentNullException(nameof(ready));
            if (net != null) net.FriendNews += m => News?.Invoke(m);
        }

        public bool Live => true;
        public bool Ready => _ready();
        public event Action<FriendMsg> News;

        public void List(Action<FriendsReply, string> done) => _api.Friends(R(done));
        public void Add(string code, Action<FriendsReply, string> done) => _api.AddFriend(code, R(done));
        public void Accept(string id, Action<FriendsReply, string> done) => _api.AcceptFriend(id, R(done));
        public void Remove(string id, bool block, Action<FriendsReply, string> done) => _api.RemoveFriend(id, block, R(done));
        public void Chat(string id, Action<FriendChat, string> done) => _api.Chat(id, R(done));
        public void Say(string id, string text, Action<FriendChat, string> done) => _api.Say(id, text, R(done));
        public void Visited(string id, VisitReport visit, Action<FriendsReply, string> done) => _api.Visited(id, visit, R(done));
        public void PutPet(FriendPet pet, Action<bool> done) => _api.PutPet(pet, r => done(r.Ok));
        public void SetGate(bool open, Action<FriendsReply, string> done) => _api.SetGate(open, R(done));
        public void Knock(string id, Action<FriendsReply, string> done) => _api.Knock(id, R(done));
        public void CancelKnock(string id, Action<FriendsReply, string> done) => _api.CancelKnock(id, R(done));
        public void AnswerKnock(string id, bool yes, Action<FriendsReply, string> done) => _api.AnswerKnock(id, yes, R(done));
        public void Update(float dt) { }

        private static Action<ApiResult<T>> R<T>(Action<T, string> done) where T : class => r =>
            done(r.Ok ? r.Value : null, r.Ok ? null
                 : r.Status == 404 && string.IsNullOrEmpty(r.ErrorCode) ? "Máy chủ cần cập nhật bản mới để dùng phần này"
                 : string.IsNullOrEmpty(r.Error) ? "Không kết nối được máy chủ" : r.Error);
    }
}
