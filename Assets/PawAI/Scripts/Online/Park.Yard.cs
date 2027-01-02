using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Online
{
    /// <summary>
    /// G116 · Vườn nhà có khách: mỗi vườn là 1 phòng riêng theo mã chủ nhà, ghế 0 là bé chủ nhà, còn lại là khách. Chủ nhà đang mở game thì bé thật của họ tiếp khách;
    /// vắng thì bé tự chơi theo bản gửi lên lần cuối. Được vào hay không do <see cref="MayVisit"/> quyết (cổng mở, hoặc lời xin còn hiệu lực), hỏi lúc khách bước vào.
    /// Dat 2/1: "Mở cổng thì bạn bè qua dc. Cho nhiều người qua cùng lúc dc. Nhưng các phần game như tic tac toe thì chỉ 1 trận cùng thời điểm thôi".
    /// </summary>
    public sealed partial class ParkHall
    {
        /// <summary>Hàng xóm ghé 1 vườn nhiều nhất bấy nhiêu bé cùng lúc.</summary>
        public const int MaxNear = 2;

        private readonly Dictionary<string, Room> _yards = new Dictionary<string, Room>();

        /// <summary>(khách, chủ vườn) → null = vào được, không thì lý do (ParkMsg.Closed / NotFriends). null = ai cũng vào được.</summary>
        public Func<string, string, string> MayVisit { get; set; }

        /// <summary>Bé của chủ vườn lúc họ vắng (bản gửi lên lần cuối); trả null = chưa có bé.</summary>
        public Func<string, ParkPet> HostCard { get; set; }

        /// <summary>Bậc thân 0..3 của bé 2 nhà.</summary>
        public Func<string, string, int> BondOf { get; set; }

        /// <summary>Thẻ bé của hàng xóm số `who` (null = không có ai số đó).</summary>
        public Func<int, ParkPet> NearCard { get; set; }

        public int Yards => _yards.Count;

        /// <summary>Đang có mấy khách trong vườn này (kể cả hàng xóm).</summary>
        public int GuestsOf(string owner)
        {
            int n = 0;
            if (owner != null && _yards.TryGetValue(owner, out Room r))
                foreach (Member m in r.Seats)
                    if (m != null && !m.Pet.Host) n++;
            return n;
        }

        /// <summary>Người này đang là khách trong vườn của `owner`.</summary>
        public bool IsGuest(string id, string owner) => id != null && _by.TryGetValue(id, out Member m) && m.Room.Owner != null && m.Room.Owner == owner && !m.Pet.Host;

        /// <summary>Dắt bé qua vườn nhà `owner`.</summary>
        public void Visit(string id, string owner, ParkPet pet, Action<ParkMsg> send, double now)
        {
            if (id == null || owner == null || id == owner || pet == null || send == null) return;
            void No(string why) => send(new ParkMsg { T = ParkMsg.Shut, Why = why, Home = owner });
            if (MayVisit?.Invoke(id, owner) is string why)
            {
                No(why);
                return;
            }
            _yards.TryGetValue(owner, out Room r);
            ParkPet host = r == null ? HostCard?.Invoke(owner) : null;
            if (r == null && host == null)
            {
                No(ParkMsg.NoPet);
                return;
            }
            if (!IsGuest(id, owner) && GuestsOf(owner) >= YardPlan.Guests)
            {
                if (!Array.Exists(r.Seats, m => m != null && m.Auto && !m.Pet.Host))
                {
                    No(ParkMsg.Full);
                    return;
                }
                DropBot(r);   // hàng xóm nhường chỗ cho người thật
            }
            Leave(id);
            _yards.TryGetValue(owner, out r);   // mình là khách cuối vừa vào lại: vườn vừa đóng
            if (r == null)
            {
                r = NewYard(owner, now);
                SitHost(r, "home:" + owner, host ?? HostCard?.Invoke(owner) ?? new ParkPet(), null, now, YardPlan.Grounds[0] + new Vector2(1.4f, 1.1f));
            }
            pet.Bot = pet.Host = pet.Away = false;
            Welcome(Sit(r, id, pet, send, now));
        }

        private Room NewYard(string owner, double now)
        {
            var r = new Room(MeetPlace.Yard, owner) { BotAt = now };
            _yards[owner] = r;
            _rooms.Add(r);
            return r;
        }

        /// <param name="send">null = chủ vắng, bé tự chơi.</param>
        private Member SitHost(Room r, string id, ParkPet pet, Action<ParkMsg> send, double now, Vector2 at)
        {
            pet.Host = true;
            pet.Away = send == null;
            ParkBot bot = null;
            Member me = Sit(r, id, pet, send ?? (m => bot?.Hear(m)), now, at);
            me.Player = r.Owner;
            if (send == null) me.Bot = bot = new ParkBot(this, me, _rng, now);
            return me;
        }

        /// <summary>Chủ nhà đang ở vườn mình: mở phòng chờ khách (chưa có khách thì phòng chỉ có mình), hoặc thay bé tự chơi bằng bé thật.</summary>
        public void AtHome(string owner, ParkPet pet, float? x, float? z, Action<ParkMsg> send, double now)
        {
            if (owner == null || pet == null || send == null) return;
            Leave(owner);
            if (!_yards.TryGetValue(owner, out Room r)) r = NewYard(owner, now);
            if (r.Seats[0] is Member puppet)
            {
                EndPlay(puppet);
                _by.Remove(puppet.Id);
                r.Seats[0] = null;
                foreach (Member m in r.Seats)
                    if (m != null && m.AskTo == 0) EndAsk(m, ParkMsg.Gone);
            }
            Welcome(SitHost(r, owner, pet, send, now, r.Place.Clamp(x ?? YardPlan.Grounds[0].X, z ?? YardPlan.Grounds[0].Y)));
        }

        /// <summary>Chủ nhà đi chỗ khác / tắt game: còn khách thì bé ở lại tự chơi tiếp, không thì đóng vườn.</summary>
        private void HostAway(Member me)
        {
            Room r = me.Room;
            _by.Remove(me.Id);
            r.Seats[0] = null;
            People--;
            foreach (Member m in r.Seats)
                if (m != null && m.AskTo == 0) EndAsk(m, ParkMsg.Gone);
            if (r.Count(false) == 0)
            {
                Shut(r);
                return;
            }
            SitHost(r, "home:" + r.Owner, me.Pet.Copy(), null, me.SeenAt, me.Pet.At);
        }

        /// <summary>Cổng vừa đóng (hoặc chủ nhà tiễn khách): ai đang chơi dở thì chơi nốt, lâu nhất nửa phút, rồi về.</summary>
        public void SendHome(string owner, double now)
        {
            if (owner == null || !_yards.TryGetValue(owner, out Room r)) return;
            foreach (Member m in r.Seats)
                if (m != null && !m.Pet.Host && m.GoAt <= 0) m.GoAt = now + 30.0;
            TickYards(now);
        }

        private void NearCame(Member me, int who, double now)
        {
            if (me.Pet.Host && !me.Auto) Bring(me.Id, who, now);
        }

        /// <summary>Hàng xóm số `who` ghé vườn của `owner` vài phút. false = vườn đủ khách rồi / người đó đang ở đây.</summary>
        public bool Bring(string owner, int who, double now)
        {
            if (NearCard == null || owner == null || !_yards.TryGetValue(owner, out Room r)) return false;
            int near = 0;
            foreach (Member m in r.Seats)
            {
                if (m == null) continue;
                if (m.Pet.Who == who) return false;
                if (m.Auto && !m.Pet.Host) near++;
            }
            if (near >= MaxNear || GuestsOf(owner) >= YardPlan.Guests || !(NearCard(who) is ParkPet pet)) return false;
            pet.Bot = true;
            pet.Host = pet.Away = false;
            ParkBot bot = null;
            Member g = Sit(r, "near:" + _nextBot++, pet, m => bot?.Hear(m), now);
            g.Bot = bot = new ParkBot(this, g, _rng, now);
            g.StayUntil = now + 150.0 + 150.0 * _rng.NextDouble();
            return true;
        }

        private void TickYards(double now)
        {
            if (_yards.Count == 0) return;
            foreach (Room r in new List<Room>(_yards.Values))
                for (int i = 0; i < r.Seats.Length; i++)
                {
                    Member m = r.Seats[i];
                    if (m == null) continue;
                    if (m.Bot != null)
                    {
                        if (now >= m.StayUntil || m.GoAt > 0) m.Bot.GoHome();
                        m.Bot.Tick(now);
                        if (m.Bot.AtGate) Leave(m.Id);
                    }
                    else if (m.GoAt > 0 && (m.With == null || now >= m.GoAt))
                    {
                        Leave(m.Id);
                        m.Send(new ParkMsg { T = ParkMsg.Out, N = m.Pet.N, Why = ParkMsg.Closed });
                    }
                }
        }

        /// <summary>Bé này còn phải chờ trận của cặp khác không (chỉ hỏi, không dừng trận nào).</summary>
        internal bool MatchBusy(Member a, Member b)
        {
            foreach (Member m in a.Room.Seats)
                if (m?.Play != null && m != a && m != b && a.Room.Place.IsMatch(m.Play.Act)) return true;
            return false;
        }

        /// <summary>2 bé bạo dạn với nhau tới đâu: theo bậc thân 2 nhà, chơi với nhau vài lượt trong buổi này thì bạo hơn 1 bậc.</summary>
        private int YardBond(Member a, Member b, int times)
        {
            bool friends = _friends(a.Player, b.Player);
            int bond = BondOf != null && a.Player != null && b.Player != null ? BondOf(a.Player, b.Player) : friends ? 2 : 0;
            return Math.Max(0, Math.Min(3, bond + (times >= 2 ? 1 : 0)));
        }

        /// <summary>1 nước cờ vừa quyết: chuyển cho mọi máy đang xem, và giữ lại cho người vào sau.</summary>
        private void Cell(Member me, ParkMsg m)
        {
            if (me.Play == null || me.Play.Act != YardPlan.Board || m.Act != me.Play.Seed || !BoardMoves.Valid(m.Text)) return;
            me.Play.Moves = m.Text;
            Tell(me.Room, new ParkMsg { T = ParkMsg.Cell, N = me.Pet.N, Act = me.Play.Seed, Text = m.Text }, me);
        }
    }
}
