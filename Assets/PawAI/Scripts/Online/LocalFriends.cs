using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Online
{
    public sealed class LocalFriendRow
    {
        public string Id;
        public int Identity;

        /// <summary>0 = đang xin kết bạn, 1 = bạn, 2 = đã từ chối / hủy (không quay lại nữa).</summary>
        public int State;
        public int Bond, BondToday;
        public string BondDay;
        public int Unread;
        public int Decor;
        public List<FriendLine> Lines = new List<FriendLine>();
    }

    public sealed class LocalFriendsData
    {
        public List<LocalFriendRow> Rows = new List<LocalFriendRow>();
        public long NextLine = 1;

        /// <summary>Ngày (yyyy-MM-dd) có hàng xóm mới sang làm quen gần nhất.</summary>
        public string LastDay;
    }

    /// <summary>
    /// Chưa có máy chủ (chơi offline): bạn là "hàng xóm" của game, giao diện ghi rõ như vậy, không giả làm người thật. Mỗi ngày có thêm 1 nhà sang làm quen;
    /// họ trả lời tin nhắn bằng câu có sẵn, bé nhà họ lớn theo bé nhà mình để đấu và chơi đều vui. Lưu file riêng "friends".
    /// </summary>
    public sealed class LocalFriends : IFriendSource
    {
        public const string SaveKey = "friends";
        public const int MaxNeighbours = 8, MaxAsking = 3, LinesKept = 60;

        private readonly ISaveService _save;
        private readonly ITimeProvider _time;
        private readonly IRandom _rng;
        private readonly GameConfig _cfg;
        private readonly Func<FriendPet> _mine;
        private readonly Func<int> _elo;
        private readonly LocalFriendsData _data;
        private readonly List<KeyValuePair<string, float>> _replies = new List<KeyValuePair<string, float>>();
        private readonly Dictionary<string, string> _said = new Dictionary<string, string>();

        public LocalFriends(ISaveService save, ITimeProvider time, IRandom rng, GameConfig cfg, Func<FriendPet> mine, Func<int> elo)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            _cfg = cfg ?? throw new ArgumentNullException(nameof(cfg));
            _mine = mine ?? throw new ArgumentNullException(nameof(mine));
            _elo = elo ?? throw new ArgumentNullException(nameof(elo));
            _data = save.TryLoad(SaveKey, out LocalFriendsData d) && d?.Rows != null ? d : new LocalFriendsData();
        }

        public bool Live => false;
        public bool Ready => true;
        public event Action<FriendMsg> News;

        private string Today => _time.UtcNow.ToLocalTime().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        private long Now => new DateTimeOffset(_time.UtcNow).ToUnixTimeMilliseconds();

        public void List(Action<FriendsReply, string> done)
        {
            Arrive();
            done(Reply(0), null);
        }

        public void Add(string code, Action<FriendsReply, string> done) =>
            done(null, "Kết bạn bằng mã cần máy chủ, mà bản này đang chơi không mạng. Bạn làm quen với hàng xóm trước nhé");

        public void Accept(string id, Action<FriendsReply, string> done)
        {
            LocalFriendRow r = Row(id, 0);
            if (r != null)
            {
                r.State = 1;
                Write(r, false, FriendLineKind.Text, "Chào bạn hàng xóm mới! Rảnh thì dẫn bé qua nhà mình chơi nha.");
                r.Unread = 1;
                Save();
            }
            done(Reply(0), null);
        }

        public void Remove(string id, bool block, Action<FriendsReply, string> done)
        {
            LocalFriendRow r = Row(id);
            if (r != null)
            {
                r.State = 2;
                r.Lines.Clear();
                r.Unread = 0;
                Save();
            }
            _replies.RemoveAll(x => x.Key == id);
            done(Reply(0), null);
        }

        public void Chat(string id, Action<FriendChat, string> done)
        {
            LocalFriendRow r = Row(id, 1);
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
            LocalFriendRow r = Row(id, 1);
            if (r != null)
            {
                Write(r, true, FriendLineKind.Text, text);
                _said[id] = text;
                _replies.RemoveAll(x => x.Key == id);   // nhắn liền mấy tin: trả lời 1 lần
                _replies.Add(new KeyValuePair<string, float>(id, 1.6f + 2.4f * (float)_rng.NextDouble()));
                Save();
            }
            Chat(id, done);
        }

        public void Visited(string id, VisitReport visit, Action<FriendsReply, string> done)
        {
            LocalFriendRow r = Row(id, 1);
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
            int gain = FriendRules.Gain(visit, r.BondToday);
            r.Bond += gain;
            r.BondToday += gain;
            if (gain > 0) Write(r, true, FriendLineKind.Visit, "Hai bé vừa chơi với nhau: " + FriendRules.Describe(visit) + ".");
            Save();
            done(Reply(gain), null);
        }

        public void PutPet(FriendPet pet, Action<bool> done) => done(true);

        public void Update(float dt)
        {
            for (int i = _replies.Count - 1; i >= 0; i--)
            {
                float left = _replies[i].Value - dt;
                string id = _replies[i].Key;
                if (left > 0f)
                {
                    _replies[i] = new KeyValuePair<string, float>(id, left);
                    continue;
                }
                _replies.RemoveAt(i);
                LocalFriendRow r = Row(id, 1);
                if (r == null) continue;
                FriendLine line = Write(r, false, FriendLineKind.Text, NeighbourTalk.Reply(_said.TryGetValue(id, out string s) ? s : "", FriendRules.Level(r.Bond), _rng));
                r.Unread++;
                Save();
                News?.Invoke(new FriendMsg { What = FriendMsg.Chat, Id = id, Line = line });
            }
        }

        // ------------------------------------------------------------------

        /// <summary>Hàng xóm sang làm quen: lần đầu 2 nhà, sau đó mỗi ngày thêm 1, không để quá 3 lời mời chờ.</summary>
        private void Arrive()
        {
            string day = Today;
            if (_data.LastDay == day) return;
            int come = _data.LastDay == null ? 2 : 1, asking = _data.Rows.FindAll(r => r.State == 0).Count, alive = _data.Rows.FindAll(r => r.State != 2).Count;
            _data.LastDay = day;
            for (int guard = 0; come > 0 && asking < MaxAsking && alive < MaxNeighbours && guard < 200; guard++)
            {
                int who = _rng.Next(BotPlayers.IdentityCount);
                if (_data.Rows.Exists(r => r.Identity == who)) continue;
                int decor = 0;
                for (int d = 1; d <= 4; d++)
                    if (_rng.Next(2) == 0) decor |= 1 << d;
                _data.Rows.Add(new LocalFriendRow { Id = "home-" + who, Identity = who, Decor = decor });
                come--;
                asking++;
                alive++;
            }
            Save();
        }

        private FriendsReply Reply(int gained)
        {
            var all = new FriendsReply { Gained = gained };
            NetTicket mine = _mine()?.Ticket;
            foreach (LocalFriendRow r in _data.Rows)
                if (r.State != 2) (r.State == 1 ? all.Friends : all.Requests).Add(Info(r, mine));
            return all;
        }

        private FriendInfo Info(LocalFriendRow r, NetTicket mine)
        {
            // bé hàng xóm cùng tuổi, lực chiến sàn sàn bé mình (mỗi nhà lệch cố định ±10%): chơi đuổi bắt kịp nhau, đấu không quá chênh
            var own = new SeededRandom((ulong)(r.Identity * 31 + 5), 67UL);
            float k = 0.9f + 0.2f * (float)own.NextDouble();
            int elo = _elo() - 80 + own.Next(160);
            var stage = mine != null ? (EvolutionStage)mine.Stage : EvolutionStage.Child;
            float power = (mine?.Stats != null ? SocialService.PowerOf(mine.Stats.ToStats(), _cfg.Stats) : 100f) * k;
            OpponentInfo o = BotPlayers.Create(r.Identity, elo, power, stage, _cfg);
            return new FriendInfo
            {
                Id = r.Id, Name = o.Name, Elo = elo, Online = false, SeenMs = 0, Bond = r.Bond, BondToday = r.BondDay == Today ? r.BondToday : 0, Unread = r.Unread,
                Last = r.Lines.Count > 0 ? r.Lines[r.Lines.Count - 1] : null,
                Pet = new FriendPet
                {
                    Decor = r.Decor,
                    Ticket = new NetTicket
                    {
                        PetName = o.PetName, DnaCode = o.DnaCode, Stage = (int)o.Stage, Form = (int)o.Form, Accessory = (int)o.Accessory,
                        Stats = NetStats.From(o.Stats), LearnedMask = o.LearnedMask, Moves = o.Moves,
                        Ways = PetWays.Neighbour(o.DnaCode, (int)o.Stage).Write(),
                    },
                },
            };
        }

        private LocalFriendRow Row(string id, int state = -1) => _data.Rows.Find(r => r.Id == id && (state < 0 || r.State == state));

        private FriendLine Write(LocalFriendRow r, bool mine, FriendLineKind kind, string text)
        {
            var line = new FriendLine { Id = _data.NextLine++, Mine = mine, Kind = (int)kind, Text = text, Ms = Now };
            r.Lines.Add(line);
            if (r.Lines.Count > LinesKept) r.Lines.RemoveRange(0, r.Lines.Count - LinesKept);
            return line;
        }

        private void Save() => _save.Save(SaveKey, _data);
    }

    /// <summary>Câu trả lời có sẵn của hàng xóm: bắt vài chữ quen trong tin của bạn, không thì nói chuyện thường.</summary>
    public static class NeighbourTalk
    {
        private static readonly KeyValuePair<string[], string[]>[] Topics =
        {
            T(new[] { "đấu", "thách", "khiêu chiến", "pk" }, "Chơi luôn! Bấm Khiêu chiến đi, bé nhà mình khởi động rồi.", "Thua không được dỗi nha!"),
            T(new[] { "qua chơi", "sang chơi", "qua nhà", "thăm", "ghé" }, "Cửa vườn mở sẵn, dẫn bé qua chơi nha!", "Qua đi, bé nhà mình đang ngóng bạn nó kìa."),
            T(new[] { "ngủ", "khuya", "buồn ngủ" }, "Bé nhà mình cũng ngáp ngắn ngáp dài rồi. Ngủ ngon nha!", "Ngủ sớm đi, mai cho 2 bé chơi tiếp."),
            T(new[] { "ăn", "đói", "cá", "hạt" }, "Bé nhà mình vừa xơi hết tô hạt, giờ nằm lăn ra rồi.", "Nghe tới ăn là bé nhà mình chạy tới liền."),
            T(new[] { "ốm", "bệnh", "mệt" }, "Ôi, cho bé nghỉ nhiều rồi uống thuốc nha. Mau khỏe!", "Thương quá. Khỏi rồi lại qua chơi nhé."),
            T(new[] { "cảm ơn", "cám ơn", "thank" }, "Có gì đâu nè!", "Hàng xóm với nhau mà."),
            T(new[] { "chào", "hello", "hi", "alo", "ê" }, "Chào bạn! Hôm nay bé khỏe không?", "Chào hàng xóm! Vườn bên đó hoa nở chưa?"),
        };

        private static readonly string[] Small =
        {
            "Hihi, bé nhà mình nghe tiếng tin nhắn là vểnh tai lên.", "Ừa! Bữa nào cho 2 bé rượt nhau một trận nữa đi.", "Nãy bé nhà mình đuổi bướm té lăn cù, cười quá trời.",
            "Chờ xíu, bé đang nằm đè lên tay mình nè.", "Nghe vui ghê. Kể thêm đi!",
        };

        private static readonly string[] Close = { "Bé nhà mình cứ ra hàng rào ngóng bé nhà bạn hoài đó.", "Hai đứa nó giờ thân như anh em rồi ha." };

        private static KeyValuePair<string[], string[]> T(string[] keys, params string[] says) => new KeyValuePair<string[], string[]>(keys, says);

        public static string Reply(string said, FriendBond bond, IRandom rng)
        {
            var b = new System.Text.StringBuilder(" ");   // dấu câu thành khoảng trắng để so nguyên chữ ("cá" không trúng "các")
            foreach (char ch in (said ?? "").ToLowerInvariant()) b.Append(char.IsLetterOrDigit(ch) ? ch : ' ');
            string s = b.Append(' ').ToString();
            foreach (KeyValuePair<string[], string[]> t in Topics)
                foreach (string k in t.Key)
                    if (s.Contains(" " + k + " ")) return t.Value[rng.Next(t.Value.Length)];
            return bond >= FriendBond.Close && rng.Next(3) == 0 ? Close[rng.Next(Close.Length)] : Small[rng.Next(Small.Length)];
        }
    }
}
