using System;
using PawAI.Core;
using PawAI.Online;
using PawAI.Pet;

namespace PawAI.Server
{
    /// <summary>
    /// Công viên chung (G108): các phòng nằm trong <see cref="ParkHall"/>, chạy trên luồng trận nên không cần khóa. Ở đây chỉ kiểm vé bé,
    /// nối với kết nối thật, và ghi lời mời kết bạn gửi từ công viên.
    /// </summary>
    public sealed partial class MatchService
    {
        private readonly ParkHall _park;

        /// <summary>Đang có mấy người chơi ở công viên.</summary>
        public int AtPark => _parkPeople;
        private volatile int _parkPeople;

        private ParkHall NewPark() => new ParkHall(_rng, _store.AreFriends,
            _opt.ParkNeighbours > 0 ? new TownCrowd(() => _time.UtcNow, _rng, _cfg, (_opt.ParkNeighbours * LocalPark.Quiet + LocalPark.Busy / 2) / LocalPark.Busy, _opt.ParkNeighbours) : null)
        {
            Befriend = Befriend,
            MayVisit = (guest, owner) => _store.MayVisit(guest, owner, _time.UtcNow, out bool friends) ? null : friends ? ParkMsg.Closed : ParkMsg.NotFriends,
            HostCard = owner => _store.PetCard(owner)?.Ticket is NetTicket t ? Checked(ParkCards.OfYard(t, _store.GetPlayer(owner)?.Name ?? "Bạn")) : null,
            BondOf = (a, b) => (int)FriendRules.Level(_store.BondPoints(a, b)),
            NearCard = who => Town.Known(who, _time.UtcNow) ? ParkCards.OfTown(who, _time.UtcNow, _cfg) : null,
        };

        private static ParkPet Checked(ParkPet pet)
        {
            if (!DnaCodec.TryDecode(pet.Dna, out _)) pet.Dna = null;
            return pet;
        }

        internal void SendGuestsHome(string owner) => _park.SendHome(owner, _clock.Elapsed.TotalSeconds);

        private void TickPark(double now)
        {
            _park.Tick(now);
            _parkPeople = _park.People;
        }

        internal void OnPark(PvpConnection conn, ParkMsg m)
        {
            if (!_seats.TryGetValue(conn.Id, out Seat s)) return;
            double now = _clock.Elapsed.TotalSeconds;
            bool visit = m.T == ParkMsg.Visit, home = m.T == ParkMsg.AtHome;
            if (m.T != ParkMsg.Join && !visit && !home)
            {
                _park.On(s.PlayerId, m, now);
                return;
            }
            if (s.Room != null)
            {
                conn.Send(PvpHub.Error("state", "Đang trong trận"));
                return;
            }
            if (!TicketRules.Validate(m.Ticket, _cfg, out _, out _, out string error))
            {
                conn.Send(PvpHub.Error("bad", error));
                return;
            }
            string name = _store.GetPlayer(s.PlayerId)?.Name ?? conn.Player.Name;
            if (visit) _park.Visit(s.PlayerId, m.Home, Checked(ParkCards.OfYard(m.Ticket, name)), conn.Send, now);
            else if (home) _park.AtHome(s.PlayerId, Checked(ParkCards.OfYard(m.Ticket, name)), m.X, m.Z, conn.Send, now);
            else _park.Join(s.PlayerId, Checked(ParkCards.Of(m.Ticket, name)), conn.Send, now);
        }

        private string Befriend(string from, string to)
        {
            AddFriendResult r = _store.AddFriend(from, _store.FriendCode(to), _time.UtcNow, out string other, out bool friends);
            string name = _store.GetPlayer(to)?.Name ?? "Bạn ấy";
            switch (r)
            {
                case AddFriendResult.Ok:
                    if (_byPlayer.TryGetValue(other, out Seat s)) s.Conn.Send(new FriendMsg { T = MsgType.Friend, What = FriendMsg.List });
                    return friends ? "Bạn và " + name + " đã là bạn bè!" : "Đã gửi lời mời kết bạn tới " + name;
                case AddFriendResult.AlreadyFriends: return "Bạn và " + name + " đã là bạn rồi";
                case AddFriendResult.Full: return "Danh sách bạn đã đầy";
                case AddFriendResult.TooManySent: return "Bạn đang chờ nhiều lời mời quá, đợi mọi người trả lời đã nhé";
                default: return "Chưa kết bạn được lúc này";
            }
        }
    }
}
