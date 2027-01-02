using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Online
{
    /// <summary>1 bé đang ở công viên. Không gửi mã người chơi: trong công viên chỉ gọi nhau bằng số chỗ `N`.</summary>
    public sealed class ParkPet
    {
        public int N;
        public string Name, PetName, Dna;
        public int Stage, Form, Acc;

        /// <summary>G111: nét riêng của bé (<see cref="PawAI.Pet.PetWays"/>). null = máy chủ / game bản cũ.</summary>
        public string Ways;

        /// <summary>Bé hàng xóm của game (không phải người thật): thẻ của bé ghi rõ.</summary>
        public bool Bot;

        /// <summary>G114: hàng xóm này là ai trong <see cref="Town"/> (để kết bạn tại chỗ). null = người thật, hoặc máy chủ bản cũ.</summary>
        public int? Who;

        /// <summary>Đã là bạn của người đang xem.</summary>
        public bool Friend;

        /// <summary>G116, chỉ ở vườn nhà: đây là bé chủ nhà; Away = chủ nhà đang vắng, bé tự chơi theo bản gửi lên lần cuối.</summary>
        public bool Host, Away;

        /// <summary>G116: đầu óc chơi cờ của bé (BoardMind), để máy nào cũng diễn ván cờ giống nhau. null = ở công viên, hoặc game bản cũ.</summary>
        public string Mind;

        /// <summary>Chỗ đứng lúc gửi + đích đang đi tới.</summary>
        public float X, Z, Gx, Gz;
        public bool Run;

        /// <summary>Đang chơi ở chỗ nào (-1 = không), ngồi ghế thứ mấy.</summary>
        public int Spot = -1, Seat;

        public Vector2 At => new Vector2(X, Z);
        public Vector2 Goal => new Vector2(Gx, Gz);

        public ParkPet Copy() => (ParkPet)MemberwiseClone();
    }

    /// <summary>2 bé chơi với nhau: máy nào cũng tự diễn lại từ cùng số này nên ai đứng xem cũng thấy giống nhau.</summary>
    public sealed class ParkPlayInfo
    {
        public int A, B, Act, Ground, Bond;
        public int Seed;
        public float Ax, Az, Bx, Bz;

        /// <summary>G116: ván cờ ca-rô đang dở tới đâu (PlayDate.Hear), cho người vào sau xem tiếp đúng ván.</summary>
        public string Moves;
    }

    /// <summary>
    /// Mọi tin của công viên (loại ở T). Máy → máy chủ: join (Ticket), move, spot, say, ask / yes / no (To), done (Act = Seed của lượt chơi), friend (To), leave.
    /// Máy chủ → máy: room (N = số của mình, Pets, Plays), in (Pet), out (N), move, spot (N, Spot, Seat; Seat = -1: hết chỗ), say, ask (N rủ), no (N, Why), play, stop (N, To), friend (N, Text).
    /// Vườn nhà (G116) dùng chung các tin trên, thêm: máy → máy chủ: visit (Home = chủ vườn, Ticket), home (Ticket: mình đang ở vườn nhà mình), near (Act = số hiệu hàng xóm vừa tới);
    /// 2 chiều: cell (Act = Seed của ván, Text = các nước đã đi); máy chủ → máy: shut (Why: không vào vườn được). Máy chủ bản cũ không biết visit / home nên im lặng.
    /// </summary>
    public sealed class ParkMsg : NetMsg
    {
        public const string Join = "park.join", Move = "park.move", Use = "park.spot", Talk = "park.say", Ask = "park.ask", Yes = "park.yes", No = "park.no", Done = "park.done",
            Befriend = "park.friend", Leave = "park.leave", RoomNow = "park.room", In = "park.in", Out = "park.out", Play = "park.play", Stop = "park.stop",
            Visit = "park.visit", AtHome = "park.home", Near = "park.near", Cell = "park.cell", Shut = "park.shut";

        public const string Refused = "no", Busy = "busy", Timeout = "timeout", Gone = "gone", Wait = "wait", NoRoom = "noroom",
            Closed = "closed", Full = "full", NoPet = "nopet", NotFriends = "notfriends", Match = "match", Asleep = "asleep";

        public static bool Is(string type) => type != null && type.StartsWith("park.", StringComparison.Ordinal);

        public int? N, To, Spot, Seat, Say, Act;
        public float? X, Z, Gx, Gz;
        public bool? Run;
        public string Why, Text, Home;
        public NetTicket Ticket;
        public ParkPet Pet;
        public List<ParkPet> Pets;
        public List<ParkPlayInfo> Plays;
        public ParkPlayInfo Now;
    }

    /// <summary>
    /// Các công viên và vườn nhà đang mở (G108, G116, C# thuần): xếp chỗ, giữ trạng thái từng bé, chuyển tin cho cả phòng, lo lời rủ + lượt chơi chung, thêm bé hàng xóm khi vắng.
    /// Máy chủ chạy 1 cái cho mọi người chơi; chơi không mạng thì máy tự chạy 1 cái chỉ có mình + hàng xóm. Chỉ gọi từ 1 luồng.
    /// </summary>
    public sealed partial class ParkHall
    {
        internal sealed class Member
        {
            public string Id;
            public ParkPet Pet;
            public Action<ParkMsg> Send;
            public Room Room;
            public double SeenAt, AskUntil, SayAt;
            public int AskTo = -1, AskAct;
            public Member With;          // đang chơi chung
            public double PlayUntil;
            public ParkPlayInfo Play;
            public bool Resting;         // vừa xong 1 lượt: máy kia báo "xong" muộn hơn chút, bỏ qua
            public double AskedAt = double.MinValue, QuietUntil = double.MinValue;   // hàng xóm vừa rủ lúc nào / vừa từ chối hàng xóm thì để yên một lúc
            public readonly Dictionary<string, int> Refused = new Dictionary<string, int>();
            public readonly Dictionary<string, double> RefusedAt = new Dictionary<string, double>();
            public readonly Dictionary<string, int> Together = new Dictionary<string, int>();
            public ParkBot Bot;

            /// <summary>Mã người chơi để hỏi bạn bè (bé chủ nhà lúc chủ vắng vẫn là bé của người đó).</summary>
            public string Player;

            /// <summary>Máy điều khiển: hàng xóm, hoặc bé chủ nhà lúc chủ vắng.</summary>
            public bool Auto => Bot != null || Pet.Bot;

            /// <summary>G116: được mời về (cổng vừa đóng), chơi nốt tới lúc này là đi. 0 = không.</summary>
            public double GoAt;

            /// <summary>G116: hàng xóm ghé vườn chơi tới lúc này.</summary>
            public double StayUntil = double.MaxValue;
        }

        internal sealed class Room
        {
            public Room(MeetPlace place, string owner = null)
            {
                Place = place;
                Owner = owner;
                Seats = new Member[place.Seats];
            }

            public readonly MeetPlace Place;

            /// <summary>Vườn nhà ai (null = công viên). Ghế 0 luôn là bé chủ nhà.</summary>
            public readonly string Owner;
            public readonly Member[] Seats;
            public double BotAt;

            /// <param name="bots">false = đếm người thật đang cầm máy.</param>
            public int Count(bool bots)
            {
                int n = 0;
                foreach (Member m in Seats)
                    if (m != null && m.Auto == bots) n++;
                return n;
            }
        }

        private readonly IRandom _rng;
        private readonly Func<string, string, bool> _friends;
        private readonly IParkCrowd _crowd;
        private readonly Dictionary<string, Member> _by = new Dictionary<string, Member>();
        private readonly List<Room> _rooms = new List<Room>();
        private int _nextBot;

        /// <summary>Gửi lời mời kết bạn từ A tới B (mã người chơi); trả câu báo cho A. null = không kết bạn được ở đây.</summary>
        public Func<string, string, string> Befriend { get; set; }

        /// <param name="friends">2 người này có phải bạn bè không.</param>
        /// <param name="crowd">Hàng xóm ra chơi cho vui (null = không có); đông người thật thì hàng xóm về bớt.</param>
        public ParkHall(IRandom rng, Func<string, string, bool> friends, IParkCrowd crowd)
        {
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            _friends = friends ?? ((a, b) => false);
            _crowd = crowd;
        }

        /// <summary>Số người thật đang ở công viên / ở các vườn.</summary>
        public int People { get; private set; }
        public int Rooms => _rooms.Count;
        public bool Has(string id) => id != null && _by.ContainsKey(id);

        /// <summary>Vào công viên: ưu tiên chỗ có bạn mình, rồi chỗ đông người thật nhất còn chỗ.</summary>
        public void Join(string id, ParkPet pet, Action<ParkMsg> send, double now)
        {
            if (id == null || pet == null || send == null) return;
            Leave(id);
            Room best = null;
            int score = -1;
            foreach (Room r in _rooms)
            {
                if (r.Owner != null) continue;
                int people = r.Count(false), s = people;
                if (people >= r.Seats.Length) continue;
                foreach (Member m in r.Seats)
                    if (m != null && !m.Auto && _friends(id, m.Id)) s += 100;
                if (s <= score) continue;
                score = s;
                best = r;
            }
            if (best == null)
            {
                _rooms.Add(best = new Room(MeetPlace.Park) { BotAt = now });
                if (_crowd != null)
                    for (int i = _crowd.Already(_crowd.Want(1)); i > 0; i--) AddBot(best, now, true);   // tới nơi là thấy có bé đang chơi sẵn
            }
            if (Array.IndexOf(best.Seats, null) < 0) DropBot(best);   // hàng xóm nhường chỗ cho người thật
            pet.Bot = false;
            Welcome(Sit(best, id, pet, send, now));
        }

        /// <summary>Vừa vào: gửi cho người mới mọi bé đang có mặt + các cặp đang chơi.</summary>
        private void Welcome(Member me)
        {
            People++;
            var all = new ParkMsg { T = ParkMsg.RoomNow, N = me.Pet.N, Pets = new List<ParkPet>(), Plays = new List<ParkPlayInfo>() };
            foreach (Member m in me.Room.Seats)
            {
                if (m == null) continue;
                all.Pets.Add(For(me, m));
                if (m.Play != null && m.Play.A == m.Pet.N) all.Plays.Add(m.Play);
            }
            me.Send(all);
        }

        private Member Sit(Room r, string id, ParkPet pet, Action<ParkMsg> send, double now, Vector2? stand = null)
        {
            int n = pet.Host ? 0 : Array.IndexOf(r.Seats, null, r.Owner != null ? 1 : 0);
            pet.N = n;
            Vector2 at = stand ?? (r.Owner != null ? r.Place.Gate + new Vector2(-0.12f * n, (n - 2.5f) * 0.4f) : r.Place.Gate + new Vector2((n % 4 - 1.5f) * 0.7f, n / 4 * 0.7f));
            pet.X = pet.Gx = at.X;
            pet.Z = pet.Gz = at.Y;
            pet.Spot = -1;
            var me = new Member { Id = id, Player = id, Pet = pet, Send = send, Room = r, SeenAt = now, SayAt = double.MinValue };
            r.Seats[n] = me;
            _by[id] = me;
            foreach (Member m in r.Seats)
                if (m != null && m != me) m.Send(new ParkMsg { T = ParkMsg.In, Pet = For(m, me) });
            return me;
        }

        /// <summary>Thẻ của `m` cho `viewer` xem.</summary>
        private ParkPet For(Member viewer, Member m)
        {
            ParkPet p = m.Pet.Copy();
            p.Friend = viewer != m && !p.Bot && !viewer.Pet.Bot && _friends(viewer.Player, m.Player);
            return p;
        }

        /// <summary>Kết nối `send` vừa đứt: chỉ rời nếu người này vào bằng đúng kết nối đó (đã nối lại bằng kết nối mới thì thôi).</summary>
        public void Leave(string id, Action<ParkMsg> send)
        {
            if (id != null && _by.TryGetValue(id, out Member me) && Equals(me.Send, send)) Leave(id);
        }

        public void Leave(string id)
        {
            if (id == null || !_by.TryGetValue(id, out Member me)) return;
            EndPlay(me);
            Room r = me.Room;
            if (me.Pet.Host && !me.Auto)
            {
                HostAway(me);
                return;
            }
            r.Seats[me.Pet.N] = null;
            _by.Remove(id);
            if (!me.Auto) People--;
            else if (r.Owner == null) _crowd?.Left(me.Pet);
            foreach (Member m in r.Seats)
            {
                if (m == null) continue;
                if (m.AskTo == me.Pet.N) EndAsk(m, ParkMsg.Gone);
                m.Send(new ParkMsg { T = ParkMsg.Out, N = me.Pet.N });
            }
            if (!me.Auto && r.Count(false) == 0) Shut(r);
        }

        /// <summary>Hết người thật: công viên / vườn đóng, hàng xóm về.</summary>
        private void Shut(Room r)
        {
            foreach (Member m in r.Seats)
            {
                if (m == null) continue;
                _by.Remove(m.Id);
                if (r.Owner == null) _crowd?.Left(m.Pet);
            }
            _rooms.Remove(r);
            if (r.Owner != null) _yards.Remove(r.Owner);
        }

        private void DropBot(Room r)
        {
            Member bot = null;
            foreach (Member m in r.Seats)
                if (m != null && m.Auto && !m.Pet.Host && (bot == null || bot.With != null)) bot = m;   // bé đang rảnh về trước
            if (bot != null) Leave(bot.Id);
        }

        private void Tell(Room r, ParkMsg msg, Member but = null)
        {
            foreach (Member m in r.Seats)
                if (m != null && m != but) m.Send(msg);
        }

        // ------------------------------------------------------------------ tin từ máy

        public void On(string id, ParkMsg m, double now)
        {
            if (m?.T == null || id == null || !_by.TryGetValue(id, out Member me)) return;
            me.SeenAt = now;
            switch (m.T)
            {
                case ParkMsg.Move: Move(me, m); break;
                case ParkMsg.Use: Use(me, m.Spot ?? -1); break;
                case ParkMsg.Talk: Talk(me, m.Say ?? -1, now); break;
                case ParkMsg.Ask: Ask(me, m.To ?? -1, m.Act ?? 0, now); break;
                case ParkMsg.Yes: Yes(me, m.To ?? -1, now); break;
                case ParkMsg.No: No(me, m.To ?? -1, now, m.Why); break;
                case ParkMsg.Done: Done(me, m); break;
                case ParkMsg.Befriend: AskFriend(me, m.To ?? -1); break;
                case ParkMsg.Cell: Cell(me, m); break;
                case ParkMsg.Near: NearCame(me, m.Act ?? -1, now); break;
                case ParkMsg.Leave: Leave(id); break;
            }
        }

        private static void Place(Member me, ParkMsg m)
        {
            MeetPlace place = me.Room.Place;
            Vector2 at = place.Clamp(m.X ?? me.Pet.X, m.Z ?? me.Pet.Z), to = place.Clamp(m.Gx ?? at.X, m.Gz ?? at.Y);
            me.Pet.X = at.X;
            me.Pet.Z = at.Y;
            me.Pet.Gx = to.X;
            me.Pet.Gz = to.Y;
            me.Pet.Run = m.Run ?? false;
        }

        private void Move(Member me, ParkMsg m)
        {
            EndPlay(me);   // chủ gọi bé đi chỗ khác = thôi chơi
            Place(me, m);
            me.Pet.Spot = -1;
            ParkPet p = me.Pet;
            Tell(me.Room, new ParkMsg { T = ParkMsg.Move, N = p.N, X = p.X, Z = p.Z, Gx = p.Gx, Gz = p.Gz, Run = p.Run }, me);
        }

        private void Use(Member me, int spot)
        {
            if (me.Room.Owner != null || !ParkPlan.IsSpot(spot) || me.Pet.Spot == spot) return;
            int taken = 0;
            foreach (Member m in me.Room.Seats)
                if (m != null && m.Pet.Spot == spot) taken |= 1 << m.Pet.Seat;
            int seat = -1;
            for (int i = 0; i < ParkPlan.SpotSeats[spot] && seat < 0; i++)
                if ((taken & (1 << i)) == 0) seat = i;
            var msg = new ParkMsg { T = ParkMsg.Use, N = me.Pet.N, Spot = spot, Seat = seat };
            if (seat < 0)
            {
                me.Send(msg);
                return;
            }
            EndPlay(me);
            me.Pet.Spot = spot;
            me.Pet.Seat = seat;
            me.Pet.X = me.Pet.Gx = ParkPlan.Spots[spot].X;
            me.Pet.Z = me.Pet.Gz = ParkPlan.Spots[spot].Y;
            Tell(me.Room, msg);
        }

        private void Talk(Member me, int say, double now)
        {
            if (say < 0 || say >= ParkPlan.Phrases.Length || now < me.SayAt + 1.0) return;
            me.SayAt = now;
            Tell(me.Room, new ParkMsg { T = ParkMsg.Talk, N = me.Pet.N, Say = say });
        }

        private static Member At(Room r, int n) => n >= 0 && n < r.Seats.Length ? r.Seats[n] : null;

        private static void Refuse(Member me, int n, string why) => me.Send(new ParkMsg { T = ParkMsg.No, N = n, Why = why });

        private void Ask(Member me, int to, int act, double now)
        {
            Member other = At(me.Room, to);
            if (other == null || other == me || !me.Room.Place.IsPlay(act)) return;
            if (me.GoAt > 0 || other.GoAt > 0)
            {
                Refuse(me, to, ParkMsg.Gone);
                return;
            }
            if (MatchOn(me, other, act))   // mỗi lúc 1 trận: đang chơi dở trò khác thì cứ chơi tiếp, không bỏ ngang
            {
                Refuse(me, to, ParkMsg.Match);
                return;
            }
            if (me.With == other)   // đang chơi với nhau sẵn: đổi trò luôn, khỏi hỏi lại
            {
                StartPlay(me, other, act, now);
                return;
            }
            if (me.With != null) EndPlay(me);
            if (other.With != null && other.Auto && other.With.Auto && !me.Auto) EndPlay(other);   // 2 bé hàng xóm chơi với nhau: người thật rủ thì bỏ ra chơi liền
            if (other.With != null)
            {
                Refuse(me, to, ParkMsg.Busy);
                return;
            }
            if (me.Together.ContainsKey(other.Id) && !(other.Pet.Host && !other.Auto))   // đã chơi với nhau rồi thì không hỏi nữa (bé chủ nhà thì hỏi: có khi bé vừa đi ngủ)
            {
                StartPlay(me, other, act, now);
                return;
            }
            if (me.Refused.TryGetValue(other.Id, out int no) && (no >= me.Room.Place.MaxRefusals || now < me.RefusedAt[other.Id] + me.Room.Place.AskAgainSeconds))
            {
                Refuse(me, to, ParkMsg.Wait);
                return;
            }
            if (other.AskTo == me.Pet.N && me.Pet.N >= 0)   // bé kia cũng đang rủ mình: chơi luôn
            {
                StartPlay(me, other, act, now);
                return;
            }
            if (me.AskTo >= 0 && me.AskTo != to) EndAsk(me, null);
            me.AskTo = to;
            me.AskAct = act;
            me.AskUntil = now + ParkPlan.AskSeconds;
            other.Send(new ParkMsg { T = ParkMsg.Ask, N = me.Pet.N, Act = act });
        }

        private void Yes(Member me, int from, double now)
        {
            Member who = At(me.Room, from);
            if (who == null || who.AskTo != me.Pet.N || who.With != null) Refuse(me, from, ParkMsg.Timeout);
            else StartPlay(who, me, who.AskAct, now);
        }

        private void No(Member me, int from, double now, string why = null)
        {
            Member who = At(me.Room, from);
            if (who == null || who.AskTo != me.Pet.N) return;
            who.Refused.TryGetValue(me.Id, out int n);
            who.Refused[me.Id] = n + 1;
            who.RefusedAt[me.Id] = now;
            if (who.Auto) me.QuietUntil = now + Math.Min(90.0, 2.0 * me.Room.Place.AskRest);
            EndAsk(who, why == ParkMsg.Asleep ? why : ParkMsg.Refused);
        }

        /// <summary>Lời rủ của `s` thôi không còn: báo người rủ (why = null thì khỏi), người được rủ gỡ bảng hỏi.</summary>
        private static void EndAsk(Member s, string why)
        {
            int to = s.AskTo;
            s.AskTo = -1;
            if (to < 0) return;
            if (why != null) Refuse(s, to, why);
            if (why != ParkMsg.Refused && why != ParkMsg.Asleep) At(s.Room, to)?.Send(new ParkMsg { T = ParkMsg.Stop, N = s.Pet.N });
        }

        internal static List<int> BusyGrounds(Room r)
        {
            var busy = new List<int>();
            foreach (Member m in r.Seats)
                if (m?.Play != null) busy.Add(m.Play.Ground);
            return busy;
        }

        private static int FreeGround(Member a, Member b, int act)
        {
            var busy = new List<int>();
            int crowd = 0;
            foreach (Member m in a.Room.Seats)
            {
                if (m == null) continue;
                crowd++;
                if (m.Play != null && m != a && m != b) busy.Add(m.Play.Ground);
            }
            return a.Room.Place.Ground(act, (a.Pet.At + b.Pet.At) * 0.5f, busy, crowd);
        }

        /// <summary>Đang có trận của cặp khác nên a và b chưa chơi trò này được. 2 bé máy điều khiển đang chơi với nhau thì nhường người thật.</summary>
        private bool MatchOn(Member a, Member b, int act)
        {
            if (!a.Room.Place.IsMatch(act)) return false;
            foreach (Member m in a.Room.Seats)
            {
                if (m?.Play == null || m == a || m == b || m.With == a || m.With == b || !a.Room.Place.IsMatch(m.Play.Act)) continue;
                if (!(m.Auto && m.With.Auto) || a.Auto && b.Auto) return true;
                EndPlay(m);
            }
            return false;
        }

        private void StartPlay(Member a, Member b, int act, double now)
        {
            a.AskTo = -1;
            b.AskTo = -1;
            if (MatchOn(a, b, act))   // trận kia vừa mở trong lúc chờ trả lời
            {
                Refuse(a, b.Pet.N, ParkMsg.Match);
                return;
            }
            EndPlay(a);
            EndPlay(b);
            int ground = FreeGround(a, b, act);
            if (ground < 0)
            {
                Refuse(a, b.Pet.N, ParkMsg.NoRoom);
                return;
            }
            a.Together.TryGetValue(b.Id, out int times);
            a.Together[b.Id] = b.Together[a.Id] = times + 1;
            var play = new ParkPlayInfo
            {
                A = a.Pet.N, B = b.Pet.N, Act = act, Ground = ground, Seed = (int)(_rng.NextUInt() & 0x7FFFFFFF),
                Bond = a.Room.Owner != null ? YardBond(a, b, times) : Math.Min(3, times + (_friends(a.Player, b.Player) ? 2 : 0)),   // chơi với nhau rồi / đã là bạn thì bạo dạn hơn
                Ax = a.Pet.X, Az = a.Pet.Z, Bx = b.Pet.X, Bz = b.Pet.Z,
            };
            foreach (Member m in new[] { a, b })
            {
                m.Play = play;
                m.With = m == a ? b : a;
                m.PlayUntil = now + a.Room.Place.PlaySeconds(act);
                m.Pet.Spot = -1;
                Vector2 at = a.Room.Place.Grounds[ground] + new Vector2(m == a ? -0.8f : 0.8f, 0f);
                m.Pet.X = m.Pet.Gx = at.X;
                m.Pet.Z = m.Pet.Gz = at.Y;
            }
            Tell(a.Room, new ParkMsg { T = ParkMsg.Play, Now = play });
        }

        private void EndPlay(Member m)
        {
            Member o = m.With;
            if (o == null) return;
            m.With = o.With = null;
            ParkPlayInfo p = m.Play;
            m.Play = o.Play = null;
            m.Resting = o.Resting = true;
            Tell(m.Room, new ParkMsg { T = ParkMsg.Stop, N = p.A, To = p.B });
        }

        /// <summary>Máy báo đã diễn xong lượt chơi, bé đang đứng ở đâu.</summary>
        private void Done(Member me, ParkMsg m)
        {
            if (me.With == null ? !me.Resting : m.Act != me.Play.Seed) return;   // báo muộn của lượt trước thì không cắt lượt đang chơi
            EndPlay(me);
            me.Resting = false;
            m.Gx = m.Gz = null;
            Place(me, m);
        }

        private void AskFriend(Member me, int to)
        {
            Member other = At(me.Room, to);
            if (other == null || other == me) return;
            string text = other.Pet.Bot ? other.Pet.Name + " là hàng xóm của game, kết bạn ở mục Bạn bè nhé"   // máy bản mới tự lo, không hỏi máy chủ
                : Befriend?.Invoke(me.Player, other.Player) ?? "Ở đây chưa kết bạn được";
            me.Send(new ParkMsg { T = ParkMsg.Befriend, N = to, Text = text });
        }

        // ------------------------------------------------------------------ theo giờ

        /// <summary>Gọi vài lần mỗi giây.</summary>
        public void Tick(double now)
        {
            List<string> away = null;
            foreach (Member m in new List<Member>(_by.Values))
            {
                if (m.AskTo >= 0 && now >= m.AskUntil) EndAsk(m, ParkMsg.Timeout);
                if (m.With != null && now >= m.PlayUntil) EndPlay(m);
                if (!m.Auto && !m.Pet.Host && now - m.SeenAt > m.Room.Place.IdleSeconds) (away ?? (away = new List<string>())).Add(m.Id);
            }
            if (away != null)
                foreach (string id in away)
                {
                    Member m = _by[id];
                    Leave(id);
                    m.Send(new ParkMsg { T = ParkMsg.Out, N = m.Pet.N, Why = ParkMsg.Timeout });
                }
            TickYards(now);
            if (_crowd == null) return;
            foreach (Room r in _rooms)
            {
                if (r.Owner != null) continue;
                int want = _crowd.Want(r.Count(false)), bots = 0, all = r.Count(true);
                foreach (Member m in r.Seats)
                    if (m?.Bot != null && !m.Bot.GoingHome) bots++;
                if (bots != want && now >= r.BotAt && (bots > want || all <= want))   // tới, về từng bé một cho tự nhiên; nhiều bé cùng về thì chờ ra khỏi cổng bớt rồi bé khác mới tới (máy yếu khỏi vẽ quá nhiều bé)
                {
                    r.BotAt = now + 1.5 + 3.0 * _rng.NextDouble();
                    if (bots < want) AddBot(r, now);
                    else
                        foreach (Member m in r.Seats)
                            if (m?.Bot != null && !m.Bot.GoingHome && (m.With == null || m.With.Auto))
                            {
                                m.Bot.GoHome();
                                break;
                            }
                }
                for (int i = 0; i < r.Seats.Length; i++)
                {
                    Member m = r.Seats[i];
                    if (m?.Bot == null) continue;
                    if (_crowd.Leaving(m.Pet)) m.Bot.GoHome();
                    m.Bot.Tick(now);
                    if (m.Bot.AtGate) Leave(m.Id);
                }
            }
        }

        internal float Willing(ParkPet p) => p.Host || _crowd == null ? 1f : _crowd.Willing(p);

        private static bool Named(Room r, string pet)
        {
            foreach (Member m in r.Seats)
                if (m != null && m.Pet.PetName == pet) return true;
            return false;
        }

        /// <param name="inside">Đã chơi trong công viên từ trước (không phải vừa qua cổng).</param>
        private void AddBot(Room r, double now, bool inside = false)
        {
            if (Array.IndexOf(r.Seats, null) < 0) return;
            ParkPet pet = null;
            for (int tries = 0; tries < 9; tries++)   // không cho 2 bé cùng tên đứng chung 1 công viên
            {
                if (pet != null) _crowd.Left(pet);
                pet = _crowd.Next();
                if (pet == null) return;
                if (!Named(r, pet.PetName)) break;
            }
            pet.Bot = true;
            ParkBot bot = null;
            Vector2? at = null;
            if (inside) at = ParkPlan.Strolls[_rng.Next(ParkPlan.Strolls.Length)] + new Vector2((float)_rng.NextDouble() - 0.5f, (float)_rng.NextDouble() - 0.5f);
            Member me = Sit(r, "bot:" + _nextBot++, pet, m => bot?.Hear(m), now, at);
            me.Bot = bot = new ParkBot(this, me, _rng, now);
            if (inside && _rng.NextDouble() < 0.6) Use(me, _rng.Next(ParkPlan.Spots.Length));
        }
    }

    /// <summary>
    /// Bé hàng xóm trong công viên, "chủ" của bé cũng xử sự như người chơi: chào lại khi được chào, ra chỗ bạn rủ, nhận lời hay bận tùy người, chơi xong thì cười, tới giờ thì
    /// chào rồi ra cổng về. Chỉ gửi đúng các tin như máy người chơi nên không có quyền gì hơn. Không nói gì ngoài các câu có sẵn của công viên.
    /// </summary>
    internal sealed class ParkBot
    {
        private const int Hi = 0, Play = 1, Cute = 2, Haha = 3, Thanks = 4, ToFountain = 5, ToGrass = 6, Bye = 7;   // số câu trong ParkPlan.Phrases

        private readonly ParkHall _hall;
        private readonly ParkHall.Member _me;
        private readonly IRandom _rng;
        private readonly Manner _manner;   // G111: hàng xóm cũng mỗi bé một nết
        private readonly HashSet<string> _saidNo = new HashSet<string>();
        private double _nextAt, _answerAt = -1, _askAt, _playEnd, _lookAt;
        private double _leftAt, _sayAt = -1, _goAt = -1, _homeAt = -1;
        private Vector2 _from;
        private int _asker = -1, _say = -1, _heard = -1, _heardFrom = -1, _askNow = -1, _askAct = -1;
        private bool _withPerson;
        private MeetPlace Place => _me.Room.Place;

        /// <summary>G116: bé chủ nhà lúc chủ vắng: chạy ra đón khách, chơi xong lát sau lại rủ, không bao giờ "về".</summary>
        private bool Hosting => _me.Pet.Host;

        public ParkBot(ParkHall hall, ParkHall.Member me, IRandom rng, double now)
        {
            _hall = hall;
            _me = me;
            _rng = rng;
            _manner = PetWays.Neighbour(me.Pet.Dna, me.Pet.Stage).Manner;
            _nextAt = now + 0.5 + 3.0 * rng.NextDouble();
            _askAt = now + me.Room.Place.AskRest * (0.36 + 0.43 * rng.NextDouble());
            _leftAt = now;
            _from = me.Pet.At;
        }

        /// <summary>Đang chào ra về.</summary>
        public bool GoingHome { get; private set; }

        /// <summary>Đã ra tới cổng: phòng cho về.</summary>
        public bool AtGate { get; private set; }

        public void GoHome() => GoingHome = true;

        private double Roll(double a, double b) => a + (b - a) * _rng.NextDouble();
        private bool Chance(double p) => _rng.NextDouble() < p;

        public void Hear(ParkMsg m)
        {
            switch (m.T)
            {
                case ParkMsg.Ask: _asker = m.N ?? -1; break;
                case ParkMsg.Stop:
                    if (m.To == null && m.N == _asker) _asker = -1;
                    break;
                case ParkMsg.Talk:
                case ParkMsg.In:
                    int from = m.T == ParkMsg.In ? m.Pet.N : m.N ?? -1;
                    if (from < 0 || _me.Room.Seats[from] is ParkHall.Member who && who.Auto) break;   // chỉ đáp người chơi thật, không tự nói qua nói lại với nhau
                    _heard = m.T == ParkMsg.In ? Hi : m.Say ?? -1;
                    _heardFrom = from;
                    break;
            }
        }

        public void Tick(double now)
        {
            if (_asker >= 0)
            {
                Answer(now);
                return;
            }
            _answerAt = -1;
            if (_heard >= 0) Listen(now);
            if (_say >= 0 && now >= _sayAt)
            {
                Send(new ParkMsg { T = ParkMsg.Talk, Say = _say }, now);
                _say = -1;
            }
            if (_me.With != null)
            {
                _withPerson = !_me.With.Auto;
                if (_playEnd <= 0) _playEnd = _withPerson && _me.Room.Owner != null ? double.MaxValue : now + (_me.Play.Act == YardPlan.Board ? Roll(80, 110) : Roll(34, 42));   // máy người chơi báo xong trước; đây là phòng hờ 2 bé hàng xóm chơi với nhau
                if (now < _playEnd) return;
                Vector2 p = Place.Grounds[_me.Play.Ground];
                Send(new ParkMsg { T = ParkMsg.Done, Act = _me.Play.Seed, X = p.X, Z = p.Y }, now);
            }
            if (_playEnd > 0)
            {
                _playEnd = 0;
                _from = _me.Pet.At;
                _leftAt = now;
                _nextAt = now + Roll(2, 5);
                if (Hosting) _askAt = now + Roll(4, 9);
                if (_withPerson && _me.Room.Owner == null && Chance(0.65)) Later(Chance(0.6) ? Haha : Thanks, now);
                _withPerson = false;
            }
            if (GoingHome)
            {
                WalkOut(now);
                return;
            }
            if (_askNow >= 0 && now >= _goAt)   // bạn rủ "chơi với nhau không?" / "ra bãi cỏ chơi đi!"
            {
                int to = _askNow, act = _askAct;
                _askNow = _askAct = -1;
                if (_me.Room.Seats[to] is ParkHall.Member m && m.With == null) AskPlay(m, now, act);
                return;
            }
            if (_me.Room.Owner != null && now >= _lookAt && _me.AskTo < 0)   // cặp khác vừa ra bãi mình đang đứng: lùi ra mép xem
            {
                _lookAt = now + 1.0;
                if (YardPlan.StepAside(_me.Pet.Goal, ParkHall.BusyGrounds(_me.Room)) is Vector2 aside)
                {
                    Walk(aside, false, now);
                    return;
                }
            }
            if (now < _nextAt || _me.AskTo >= 0) return;
            double what = _rng.NextDouble();
            if (now >= _askAt && TryAsk(now)) return;
            if (what < 0.17 * _manner.Chatty && _say < 0 && Near(5f) != null) Later(Chance(0.5) ? Cute : Chance(0.5) ? Hi : Haha, now);
            if (what < 0.5 && Place.Spots.Length > 0 && GoSpot(_rng.Next(Place.Spots.Length), now)) return;
            Walk(Place.Strolls[_rng.Next(Place.Strolls.Length)] + new Vector2((float)Roll(-0.9, 0.9), (float)Roll(-0.9, 0.9)), _rng.NextDouble() < _manner.RunChance, now);
            _nextAt += Roll(1.5, 6) * _manner.Rest;
        }

        /// <summary>Có bé rủ chơi: nghĩ một chút rồi nhận lời, hoặc bận. Từ chối 1 lần thôi, rủ lại là chơi.</summary>
        private void Answer(double now)
        {
            if (_answerAt < 0) _answerAt = now + Roll(0.6, 1.6) + (_hall.Willing(_me.Pet) < 1f ? Roll(0, 2.2) : 0.0);
            if (now < _answerAt) return;
            int to = _asker;
            _asker = -1;
            _answerAt = -1;
            string id = _me.Room.Seats[to]?.Id;
            bool yes = !GoingHome && (Hosting || id != null && _saidNo.Contains(id) || Chance(_hall.Willing(_me.Pet)));
            if (!yes && id != null) _saidNo.Add(id);
            Send(new ParkMsg { T = yes ? ParkMsg.Yes : ParkMsg.No, To = to }, now);
        }

        /// <summary>Người chơi vừa nói / vừa tới: bé gần nhất đáp, bé gần nhì thỉnh thoảng đáp theo, còn lại thôi.</summary>
        private void Listen(double now)
        {
            int say = _heard, from = _heardFrom;
            _heard = -1;
            if (_me.Room.Owner != null)   // vườn nhà: không nói chuyện, bé chủ nhà chạy ra đón khách mới tới
            {
                if (!Hosting || say != Hi || _me.With != null) return;
                _askNow = from;
                _askAct = YardPlan.Greet;
                _goAt = now + Roll(0.8, 1.6);
                return;
            }
            if (_me.With != null || GoingHome || !(_me.Room.Seats[from] is ParkHall.Member who)) return;
            int closer = 0;
            float mine = Vector2.Distance(Here(now), who.Pet.Goal);
            foreach (ParkHall.Member m in _me.Room.Seats)
                if (m?.Bot != null && m != _me && m.With == null && !m.Bot.GoingHome && Vector2.Distance(m.Bot.Here(now), who.Pet.Goal) < mine) closer++;
            if (closer > 1 || closer == 1 && !Chance(0.4)) return;
            switch (say)
            {
                case Hi: Later(Hi, now); break;
                case Cute: Later(Thanks, now); break;
                case Haha:
                    if (Chance(0.5)) Later(Haha, now);
                    break;
                case Play:
                    if (closer > 0) break;
                    _askNow = from;
                    _goAt = now + Roll(1, 2.5);
                    break;
                case ToFountain:
                    if (_me.Pet.Spot != 0) GoSpot(0, now);
                    break;
                case ToGrass:
                    if (closer > 0) break;
                    Vector2 grass = ParkPlan.Grounds[Math.Max(0, ParkPlan.NearestGround(who.Pet.Goal, null))];
                    Walk(grass + new Vector2(0.9f, 0.4f), true, now);
                    _askNow = from;
                    _goAt = _nextAt + 0.5;
                    break;
            }
        }

        private void Later(int say, double now)
        {
            _say = say;
            _sayAt = now + Roll(0.7, 2.4);
        }

        private void WalkOut(double now)
        {
            if (_homeAt < 0)
            {
                if (_me.Room.Owner == null && (Near(8f) != null || Chance(0.4))) Send(new ParkMsg { T = ParkMsg.Talk, Say = Bye }, now);
                Walk(Place.Gate, false, now);
                _homeAt = _nextAt + 0.4;
            }
            else if (_me.With != null || _me.Pet.Spot >= 0) _homeAt = -1;   // lỡ bị kéo đi đâu: đi lại
            AtGate = _homeAt > 0 && now >= _homeAt;
        }

        private bool GoSpot(int spot, double now)
        {
            Send(new ParkMsg { T = ParkMsg.Use, Spot = spot }, now);
            if (_me.Pet.Spot != spot) return false;
            _from = ParkPlan.Spots[spot];
            _leftAt = now;
            _nextAt = now + Roll(16, 32);
            return true;
        }

        private void Walk(Vector2 to, bool run, double now)
        {
            Vector2 at = Here(now);
            Send(new ParkMsg { T = ParkMsg.Move, X = at.X, Z = at.Y, Gx = to.X, Gz = to.Y, Run = run }, now);
            _from = at;
            _leftAt = now;
            _nextAt = now + Vector2.Distance(at, to) / (run ? 2.2f : 1f) / _manner.Pace;
        }

        /// <summary>Đang đi thì ước chừng đã tới đâu (máy người chơi tự vẽ đường vòng vật cản).</summary>
        private Vector2 Here(double now)
        {
            Vector2 to = _me.Pet.Goal;
            float far = Vector2.Distance(_from, to), gone = (float)(now - _leftAt) * (_me.Pet.Run ? 2.2f : 1f);
            return far <= gone || far < 0.01f ? to : Vector2.Lerp(_from, to, gone / far);
        }

        /// <summary>Bé nào đó đang ở gần.</summary>
        private ParkHall.Member Near(float within)
        {
            foreach (ParkHall.Member m in _me.Room.Seats)
                if (m != null && m != _me && Vector2.Distance(m.Pet.Goal, _me.Pet.Goal) < within) return m;
            return null;
        }

        private bool TryAsk(double now)
        {
            _askAt = now + Place.AskRest * Roll(1, 1.86);
            var free = new List<ParkHall.Member>();
            var people = new List<ParkHall.Member>();
            foreach (ParkHall.Member m in _me.Room.Seats)
            {
                if (m == null || m == _me || m.With != null || m.GoAt > 0 || m.Pet.Spot >= 0 || m.Bot != null && m.Bot.GoingHome) continue;
                if (!m.Auto && (now < m.QuietUntil || !Hosting && now < m.AskedAt + Math.Min(40.0, Place.AskRest))) continue;   // người chơi vừa từ chối / vừa được rủ: để yên
                free.Add(m);
                if (!m.Auto) people.Add(m);
            }
            if (Hosting && people.Count > 0) free = people;   // tiếp khách trước
            if (Hosting) _askAt = now + Roll(5, 10);
            if (free.Count == 0) return false;
            AskPlay(free[_rng.Next(free.Count)], now);
            return true;
        }

        private void AskPlay(ParkHall.Member to, double now, int act = -1)
        {
            Vector2 at = Here(now);
            _me.Pet.X = at.X;
            _me.Pet.Z = at.Y;
            to.AskedAt = now;
            Send(new ParkMsg { T = ParkMsg.Ask, To = to.Pet.N, Act = act >= 0 ? act : Favorite(to) }, now);
            _nextAt = now + 3;
        }

        /// <summary>Rủ trò mình thích: hiếu động thì rượt đuổi, kỹ tính thì liếm lông...</summary>
        private int Favorite(ParkHall.Member to)
        {
            return ParkCards.Favorite(_manner, Place, _me.Room.Owner != null && _hall.MatchBusy(_me, to), _rng);
        }

        private void Send(ParkMsg m, double now) => _hall.On(_me.Id, m, now);
    }
}
