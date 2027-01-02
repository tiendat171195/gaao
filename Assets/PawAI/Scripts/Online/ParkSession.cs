using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Online
{
    /// <summary>Nơi công viên chạy: máy chủ (gặp người thật) hoặc ngay trong máy (chơi không mạng, chỉ có hàng xóm).</summary>
    public interface IParkSource
    {
        /// <summary>Công viên thật trên máy chủ (gặp được người chơi khác).</summary>
        bool Live { get; }

        /// <summary>Đang nối, gửi được ngay.</summary>
        bool Ready { get; }

        void Send(ParkMsg m);

        /// <summary>Gọi mỗi khung hình khi đang ở công viên.</summary>
        void Update(float dt);
        event Action<ParkMsg> Got;
    }

    /// <summary>
    /// 1 lần ghé công viên, qua vườn nhà bạn, hoặc ngồi nhà chờ khách (G108, G116) nhìn từ máy mình (C# thuần): danh sách bé đang có mặt, lời rủ đang chờ, ai đang chơi với ai.
    /// Rớt mạng thì báo <see cref="Online"/> = false rồi tự vào lại khi nối được. Màn hình nghe các sự kiện, không tự sửa trạng thái.
    /// </summary>
    public sealed class ParkSession
    {
        private const float RetryEvery = 6f;   // máy chủ cũ / lạc tin: gửi lại lời xin vào

        private readonly IParkSource _source;
        private readonly Func<NetTicket> _ticket;
        private readonly SortedDictionary<int, ParkPet> _pets = new SortedDictionary<int, ParkPet>();
        private readonly List<ParkPlayInfo> _plays = new List<ParkPlayInfo>();
        private float _retryIn, _askLeft, _inviteLeft, _triedFor;
        private bool _left;

        /// <param name="visit">Qua vườn nhà người này (null = công viên).</param>
        public ParkSession(IParkSource source, Func<NetTicket> ticket, string visit = null) : this(source, ticket, visit, null) { }

        private ParkSession(IParkSource source, Func<NetTicket> ticket, string visit, Func<Vector2> home)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
            _ticket = ticket ?? throw new ArgumentNullException(nameof(ticket));
            _visit = visit;
            _home = home;
            Place = visit != null || home != null ? MeetPlace.Yard : MeetPlace.Park;
            _source.Got += Hear;
        }

        /// <summary>Ở vườn nhà mình chờ khách. `where` = bé đang đứng đâu.</summary>
        public static ParkSession AtHome(IParkSource source, Func<NetTicket> ticket, Func<Vector2> where) => new ParkSession(source, ticket, null, where ?? throw new ArgumentNullException(nameof(where)));

        private readonly string _visit;
        private readonly Func<Vector2> _home;

        public MeetPlace Place { get; }

        /// <summary>Mình là chủ vườn.</summary>
        public bool Hosting => _home != null;

        /// <summary>Không vào được / bị mời về vì sao (ParkMsg.Closed, Full, NoPet, NotFriends). null = ổn.</summary>
        public string Refused { get; private set; }

        /// <summary>Bé chủ vườn (null = đang ở công viên / chưa vào).</summary>
        public ParkPet HostPet
        {
            get
            {
                foreach (ParkPet p in _pets.Values)
                    if (p.Host) return p;
                return null;
            }
        }

        public bool Live => _source.Live;

        /// <summary>Đã vào được và đang nối.</summary>
        public bool Online { get; private set; }

        /// <summary>Xin vào đã bấy nhiêu giây mà chưa được (0 = đã vào).</summary>
        public float Waiting => Online ? 0f : _triedFor;

        /// <summary>Bị mời về vì đứng im quá lâu: không tự vào lại.</summary>
        public bool SentHome { get; private set; }

        public int Me { get; private set; } = -1;
        public IReadOnlyCollection<ParkPet> Pets => _pets.Values;
        public IReadOnlyList<ParkPlayInfo> Plays => _plays;
        public ParkPet Find(int n) => _pets.TryGetValue(n, out ParkPet p) ? p : null;
        public ParkPet Mine => Find(Me);

        /// <summary>Số người chơi thật đang ở đây (kể cả mình).</summary>
        public int People
        {
            get
            {
                int n = 0;
                foreach (ParkPet p in _pets.Values)
                    if (!p.Bot) n++;
                return n;
            }
        }

        /// <summary>Bé đang rủ bé mình (số chỗ, -1 = không) + trò + còn mấy giây; bé mình đang chờ trả lời.</summary>
        public int Inviter { get; private set; } = -1;
        public int InviteAct { get; private set; }
        public float InviteLeft => Inviter >= 0 ? Math.Max(0f, _inviteLeft) : 0f;
        public int Asked { get; private set; } = -1;

        /// <summary>Lượt chơi có bé `n` (null = không).</summary>
        public ParkPlayInfo PlayOf(int n) => _plays.Find(p => p.A == n || p.B == n);

        /// <summary>Vừa vào / vào lại: dựng lại hết các bé.</summary>
        public event Action Entered;
        public event Action<ParkPet> Came, Moved, TookSpot;
        public event Action<int> Went;
        public event Action<int, int> Said;
        public event Action<ParkPlayInfo> PlayBegan, PlayEnded;

        /// <summary>1 dòng báo cho người chơi.</summary>
        public event Action<string> Note;

        /// <summary>Ván cờ của lượt chơi này vừa có nước mới từ máy khác.</summary>
        public event Action<ParkPlayInfo, string> BoardMoved;

        public void Update(float dt)
        {
            if (_left) return;
            _source.Update(dt);
            if (!_source.Ready)
            {
                if (Online) Lost();
                _retryIn = 0f;
            }
            else if (!Online && !SentHome && Refused == null && (_retryIn -= dt) <= 0f)
            {
                _retryIn = Hosting ? RetryEvery * 10f : RetryEvery;   // ở nhà thì không vội: máy chủ bản cũ không bao giờ trả lời
                _source.Send(Enter());
            }
            if (!Online) _triedFor += dt;
            if (Inviter >= 0 && (_inviteLeft -= dt) <= 0f) Inviter = -1;
            if (Asked >= 0 && (_askLeft -= dt) <= 0f) Asked = -1;
        }

        private ParkMsg Enter()
        {
            if (_visit != null) return new ParkMsg { T = ParkMsg.Visit, Home = _visit, Ticket = _ticket() };
            if (_home == null) return new ParkMsg { T = ParkMsg.Join, Ticket = _ticket() };
            Vector2 at = _home();
            return new ParkMsg { T = ParkMsg.AtHome, Ticket = _ticket(), X = R(at.X), Z = R(at.Y) };
        }

        private void Lost()
        {
            Online = false;
            _triedFor = 0f;
            Inviter = Asked = -1;
        }

        public void Leave()
        {
            if (_left) return;
            _left = true;
            _source.Got -= Hear;
            if (_source.Ready) _source.Send(new ParkMsg { T = ParkMsg.Leave });
        }

        // ------------------------------------------------------------------ việc của mình

        private static float R(float v) => (float)Math.Round(v, 2);

        public void Go(Vector2 from, Vector2 to, bool run)
        {
            if (!Online) return;
            ParkPet me = Mine;
            if (me == null) return;
            to = Place.Clamp(to.X, to.Y);
            me.X = from.X;
            me.Z = from.Y;
            me.Gx = to.X;
            me.Gz = to.Y;
            me.Run = run;
            me.Spot = -1;
            _source.Send(new ParkMsg { T = ParkMsg.Move, X = R(from.X), Z = R(from.Y), Gx = R(to.X), Gz = R(to.Y), Run = run });
        }

        public void Use(int spot)
        {
            if (Online && ParkPlan.IsSpot(spot)) _source.Send(new ParkMsg { T = ParkMsg.Use, Spot = spot });
        }

        public void Say(int phrase)
        {
            if (Online) _source.Send(new ParkMsg { T = ParkMsg.Talk, Say = phrase });
        }

        /// <summary>Rủ bé `n` chơi trò `act` (số của MeetAct).</summary>
        public void Ask(int n, int act)
        {
            ParkPet p = Find(n);
            if (!Online || p == null || n == Me || !Place.IsPlay(act)) return;
            Asked = n;
            _askLeft = (float)ParkPlan.AskSeconds + 2f;
            _source.Send(new ParkMsg { T = ParkMsg.Ask, To = n, Act = act });
        }

        /// <param name="why">Không chơi được vì sao (ParkMsg.Asleep); null = chưa muốn.</param>
        public void Answer(bool yes, string why = null)
        {
            if (Inviter < 0) return;
            _source.Send(new ParkMsg { T = yes ? ParkMsg.Yes : ParkMsg.No, To = Inviter, Why = yes ? null : why });
            Inviter = -1;
        }

        /// <summary>Bé mình đã diễn xong lượt chơi, đang đứng ở `at`.</summary>
        public void Finished(ParkPlayInfo play, Vector2 at)
        {
            if (Online && play != null) _source.Send(new ParkMsg { T = ParkMsg.Done, Act = play.Seed, X = R(at.X), Z = R(at.Y) });
        }

        /// <summary>Nước cờ bé mình vừa quyết (cả ván từ đầu): gửi cho các máy đang xem.</summary>
        public void Decided(ParkPlayInfo play, string moves)
        {
            if (!Online || play == null) return;
            play.Moves = moves;
            _source.Send(new ParkMsg { T = ParkMsg.Cell, Act = play.Seed, Text = moves });
        }

        /// <summary>Chủ vườn: hàng xóm số `who` ghé chơi.</summary>
        public void NearCame(int who)
        {
            if (Online && Hosting) _source.Send(new ParkMsg { T = ParkMsg.Near, Act = who });
        }

        public void Befriend(int n)
        {
            if (Online && Find(n) != null) _source.Send(new ParkMsg { T = ParkMsg.Befriend, To = n });
        }

        // ------------------------------------------------------------------ tin tới

        private void Hear(ParkMsg m)
        {
            if (_left || m?.T == null) return;
            if (m.T == ParkMsg.RoomNow)
            {
                _pets.Clear();
                _plays.Clear();
                if (m.Pets != null)
                    foreach (ParkPet p in m.Pets) _pets[p.N] = p;
                if (m.Plays != null) _plays.AddRange(m.Plays);
                Me = m.N ?? -1;
                Inviter = Asked = -1;
                Online = true;
                Refused = null;
                Entered?.Invoke();
                return;
            }
            if (m.T == ParkMsg.Shut)
            {
                if (m.Home == _visit && !Online) Refused = m.Why ?? ParkMsg.Closed;
                return;
            }
            if (!Online) return;
            int n = m.N ?? -1;
            ParkPet who = Find(n);
            switch (m.T)
            {
                case ParkMsg.In:
                    if (m.Pet == null) break;
                    _pets[m.Pet.N] = m.Pet;
                    Came?.Invoke(m.Pet);
                    Note?.Invoke(Place == MeetPlace.Park ? m.Pet.Name + " dắt bé " + m.Pet.PetName + " tới công viên"
                        : m.Pet.Host ? (m.Pet.Away ? m.Pet.Name + " đi vắng, bé " + m.Pet.PetName + " ở lại chơi" : m.Pet.Name + " về tới nhà rồi")
                        : (m.Pet.Bot ? "Hàng xóm " : "") + m.Pet.Name + " dắt bé " + m.Pet.PetName + " qua chơi");
                    break;
                case ParkMsg.Out:
                    if (n == Me)
                    {
                        Lost();
                        SentHome = true;
                        if (m.Why == ParkMsg.Closed)
                        {
                            Refused = m.Why;
                            break;
                        }
                        Note?.Invoke("Bé đứng chơi lâu quá rồi, mình về nhà nghỉ nhé");
                        break;
                    }
                    if (!_pets.Remove(n)) break;
                    _plays.RemoveAll(p => p.A == n || p.B == n);
                    if (Inviter == n) Inviter = -1;
                    if (Asked == n) Asked = -1;
                    Went?.Invoke(n);
                    break;
                case ParkMsg.Move:
                    if (who == null || n == Me) break;
                    who.X = m.X ?? who.X;
                    who.Z = m.Z ?? who.Z;
                    who.Gx = m.Gx ?? who.X;
                    who.Gz = m.Gz ?? who.Z;
                    who.Run = m.Run ?? false;
                    who.Spot = -1;
                    Moved?.Invoke(who);
                    break;
                case ParkMsg.Use:
                    if (who == null || !ParkPlan.IsSpot(m.Spot ?? -1)) break;
                    if ((m.Seat ?? -1) < 0)
                    {
                        Note?.Invoke(ParkPlan.SpotNames[m.Spot.Value] + " đang đông rồi, chờ chút nhé");
                        break;
                    }
                    who.Spot = m.Spot.Value;
                    who.Seat = m.Seat.Value;
                    TookSpot?.Invoke(who);
                    break;
                case ParkMsg.Talk:
                    if (who != null && m.Say >= 0 && m.Say < ParkPlan.Phrases.Length) Said?.Invoke(n, m.Say.Value);
                    break;
                case ParkMsg.Ask:
                    if (who == null || !Place.IsPlay(m.Act ?? -1)) break;
                    Inviter = n;
                    InviteAct = m.Act.Value;
                    _inviteLeft = (float)ParkPlan.AskSeconds;
                    break;
                case ParkMsg.No:
                    if (Asked == n) Asked = -1;
                    Note?.Invoke(Why(who, m.Why));
                    break;
                case ParkMsg.Cell:
                    ParkPlayInfo game = _plays.Find(p => p.Seed == m.Act);
                    if (game == null || string.IsNullOrEmpty(m.Text)) break;
                    game.Moves = m.Text;
                    BoardMoved?.Invoke(game, m.Text);
                    break;
                case ParkMsg.Play:
                    if (m.Now == null || Find(m.Now.A) == null || Find(m.Now.B) == null) break;
                    if (m.Now.A == Me || m.Now.B == Me) Inviter = Asked = -1;
                    Find(m.Now.A).Spot = Find(m.Now.B).Spot = -1;
                    _plays.Add(m.Now);
                    PlayBegan?.Invoke(m.Now);
                    break;
                case ParkMsg.Stop:
                    if (m.To == null)   // lời rủ đã rút
                    {
                        if (Inviter == n) Inviter = -1;
                        break;
                    }
                    ParkPlayInfo old = _plays.Find(p => p.A == n && p.B == m.To);
                    if (old == null) break;
                    _plays.Remove(old);
                    PlayEnded?.Invoke(old);
                    break;
                case ParkMsg.Befriend:
                    if (!string.IsNullOrEmpty(m.Text)) Note?.Invoke(m.Text);
                    break;
            }
        }

        /// <summary>Cặp khác đang chơi trận: lúc này chỉ rủ được trò hiền.</summary>
        public bool MatchBusy => _plays.Exists(x => Place.IsMatch(x.Act) && x.A != Me && x.B != Me);

        /// <summary>Cặp đang chơi trận duy nhất của vườn: "Kem và Bơ". null = không có trận nào.</summary>
        public string MatchPair()
        {
            ParkPlayInfo p = _plays.Find(x => Place.IsMatch(x.Act) && x.A != Me && x.B != Me);
            return p == null ? null : Find(p.A)?.PetName + " và " + Find(p.B)?.PetName;
        }

        private string Why(ParkPet who, string why)
        {
            string pet = who != null ? "Bé " + who.PetName : "Bé kia";
            switch (why)
            {
                case ParkMsg.Refused: return pet + " chưa muốn chơi lúc này";
                case ParkMsg.Busy: return pet + " đang chơi với bé khác";
                case ParkMsg.Wait: return pet + " vừa từ chối, lát nữa hãy rủ lại nhé";
                case ParkMsg.NoRoom: return "Bãi cỏ kín chỗ rồi, chờ các bé kia chơi xong nhé";
                case ParkMsg.Match: return (MatchPair() ?? "2 bé khác") + " đang chơi dở, xong trận đó rồi tới lượt mình nhé";
                case ParkMsg.Gone: return pet + " về nhà rồi";
                case ParkMsg.Asleep: return pet + " đang ngủ, để bé ngủ đã nhé";
                default: return pet + " chưa trả lời";
            }
        }
    }

    /// <summary>Kiểu dáng đã kiểm của 1 bé trong công viên, để màn hình dựng hình (số lạ thì về giá trị an toàn).</summary>
    public readonly struct ParkLook
    {
        public readonly PetDna Dna;
        public readonly EvolutionStage Stage;
        public readonly AdultForm Form;
        public readonly AccessoryKind Accessory;

        public ParkLook(ParkPet p)
        {
            if (!DnaCodec.TryDecode(p.Dna, out Dna)) Dna = DnaGenerator.Random(new SeededRandom((ulong)(p.Name + p.PetName).GetHashCode() ^ 0x5bd1e995UL));
            Stage = (EvolutionStage)FeedSides.Clamp(p.Stage, 0, (int)EvolutionStage.Ultimate);
            Form = (AdultForm)FeedSides.Clamp(p.Form, 0, (int)AdultForm.Shadow);
            Accessory = (AccessoryKind)FeedSides.Clamp(p.Acc, 0, (int)AccessoryKind.Crown);
        }
    }

    /// <summary>
    /// Chơi không mạng: công viên chạy ngay trong máy, chỉ có mình và vài bé hàng xóm của game (giao diện ghi rõ, không giả làm người thật).
    /// </summary>
    public sealed class LocalPark : IParkSource
    {
        private const string Mine = "me";

        private readonly ParkHall _hall;
        private readonly Func<NetTicket, ParkPet> _card;
        private readonly Queue<ParkMsg> _in = new Queue<ParkMsg>();
        private double _now;

        /// <summary>Lúc vắng / lúc đông công viên có chừng bấy nhiêu bé, kể cả bé mình. Máy chủ cũng theo số này (ServerOptions.ParkNeighbours).</summary>
        public const int Quiet = 4, Busy = 6;

        public LocalPark(IRandom rng, GameConfig cfg, Func<DateTime> utc, Func<IEnumerable<int>> friends = null)
        {
            _hall = new ParkHall(rng, null, new TownCrowd(utc, rng, cfg, Quiet, Busy, friends));
            _card = t => ParkCards.Of(t, "Bạn");
        }

        public bool Live => false;
        public bool Ready => true;
        public event Action<ParkMsg> Got;

        public void Send(ParkMsg m)
        {
            if (m.T != ParkMsg.Join)
            {
                _hall.On(Mine, m, _now);
                return;
            }
            _hall.Join(Mine, _card(m.Ticket), _in.Enqueue, _now);
        }

        public void Update(float dt)
        {
            _now += dt;
            _hall.Tick(_now);
            while (_in.Count > 0) Got?.Invoke(_in.Dequeue());
        }
    }

    /// <summary>Thẻ bé ở công viên: lấy từ vé trận (bé mình) hoặc bé hàng xóm của game.</summary>
    public static class ParkCards
    {
        public static ParkPet Of(NetTicket t, string owner) => new ParkPet
        {
            Name = owner, PetName = NetProto.CleanName(t?.PetName) ?? "Bé", Dna = t?.DnaCode, Stage = t?.Stage ?? 0, Form = t?.Form ?? 0, Acc = t?.Accessory ?? 0,
            Ways = PetWays.Clean(t?.Ways),
        };

        /// <summary>Thẻ bé lúc ở vườn nhà (G116): thêm đầu óc chơi cờ.</summary>
        public static ParkPet OfYard(NetTicket t, string owner)
        {
            ParkPet p = Of(t, owner);
            p.Mind = BoardMind.Clean(t?.Board);
            return p;
        }

        /// <summary>Bé tính nết này muốn rủ trò gì: hiếu động thì rượt đuổi, kỹ tính thì liếm lông... `match` = nơi này đang có trận, chỉ chọn trò hiền.</summary>
        public static int Favorite(Manner m, MeetPlace place, bool match, IRandom rng)
        {
            double Like(int a) => !place.IsPlay(a) || match && place.IsMatch(a) ? 0 : PetWays.Like(m, a);
            double sum = 0;
            for (int a = 1; a <= YardPlan.Board; a++) sum += Like(a);
            double at = rng.NextDouble() * sum;
            for (int a = 1; a <= YardPlan.Board; a++)
            {
                double w = Like(a);
                if (w > 0 && (at -= w) < 0) return a;
            }
            return 6;
        }

        /// <summary>Đầu óc chơi cờ của bé này, máy nào cũng đọc ra như nhau.</summary>
        public static BoardMind MindOf(ParkPet p)
        {
            Manner m = WaysOf(p)?.Manner;
            return p.Bot ? BoardMind.Neighbour(p.Dna, m, p.Stage) : BoardMind.Read(p.Mind, m) ?? BoardMind.Guess(m, p.Stage);
        }

        /// <summary>Người này trong xóm dắt bé ra, bé đúng giai đoạn lúc này.</summary>
        public static ParkPet OfTown(int who, DateTime utc, GameConfig cfg)
        {
            TownPerson p = Town.Of(who);
            EvolutionStage stage = Town.StageAt(p.Life, utc);
            return new ParkPet
            {
                Name = p.Name, PetName = p.PetName, Dna = p.DnaCode, Stage = (int)stage, Form = (int)(stage >= EvolutionStage.Child ? p.Lean : AdultForm.None), Acc = (int)p.Accessory, Bot = true, Who = who,
            };
        }

        public static ParkPet Neighbour(int seed, int elo, int stage, GameConfig cfg)
        {
            OpponentInfo o = BotPlayers.Create(seed, elo, 100f, (EvolutionStage)Math.Max((int)EvolutionStage.Baby, Math.Min((int)EvolutionStage.Ultimate, stage)), cfg);
            return new ParkPet { Name = o.Name, PetName = o.PetName, Dna = o.DnaCode, Stage = (int)o.Stage, Form = (int)o.Form, Acc = (int)o.Accessory, Bot = true };
        }

        /// <summary>Nét của bé này, máy nào cũng đọc ra như nhau: hàng xóm của game theo mã DNA (khỏi cần máy chủ mới), bé người thật theo mã họ gửi.</summary>
        public static PetWays WaysOf(ParkPet p) => p == null ? null : p.Bot ? PetWays.Neighbour(p.Dna, p.Stage) : PetWays.Read(p.Ways);
    }
}
