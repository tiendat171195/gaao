using System;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Online;

namespace PawAI.Server
{
    /// <summary>
    /// Khiêu chiến bạn bè (G103): mời → bạn nhận lời → vào thẳng 1 trận như PvP, chỉ không tính Elo / Coin.
    /// Chạy trên luồng trận như mọi tin khác. Mỗi người chỉ có 1 lời mời đang chờ.
    /// </summary>
    public sealed partial class MatchService
    {
        private sealed class Challenge
        {
            public string To;
            public MatchTicket Ticket;
            public double Until;
        }

        internal void OnChallenge(PvpConnection conn, DuelAskMsg m)
        {
            if (!_seats.TryGetValue(conn.Id, out Seat me)) return;
            switch (m.T)
            {
                case MsgType.DuelAsk: Ask(me, m); break;
                case MsgType.DuelYes: Accept(me, m); break;
                case MsgType.DuelNo:
                    if (Waiting(m.Id, me) is Seat who) EndAsk(who, DuelAskMsg.No, tellFriend: false);
                    break;
                case MsgType.DuelStop: EndAsk(me, DuelAskMsg.Stop, tellMe: false); break;
            }
        }

        private void Ask(Seat me, DuelAskMsg m)
        {
            if (me.Room != null || m.Id == null || m.Id == me.PlayerId || !_store.AreFriends(me.PlayerId, m.Id))
            {
                Refuse(me, m.Id, DuelAskMsg.Busy);
                return;
            }
            if (!TicketRules.Validate(m.Ticket, _cfg, out FighterStats stats, out float power, out string error))
            {
                me.Conn.Send(PvpHub.Error("bad", error));
                Refuse(me, m.Id, DuelAskMsg.Stop);
                return;
            }
            if (!CheckedPet(me, m.Ticket, ref stats, ref power, out error))
            {
                me.Conn.Send(PvpHub.Error("verify", error));
                Refuse(me, m.Id, DuelAskMsg.Unchecked);
                return;
            }
            if (!_byPlayer.TryGetValue(m.Id, out Seat friend))
            {
                Refuse(me, m.Id, DuelAskMsg.Offline);
                return;
            }
            if (friend.Room != null)
            {
                Refuse(me, m.Id, DuelAskMsg.Busy);
                return;
            }
            StopSearch(me);
            if (me.Ask != null && me.Ask.To != m.Id) EndAsk(me, DuelAskMsg.Stop, tellMe: false);
            MatchTicket t = TicketOf(me, m.Ticket, stats, power, _time.UtcNow);
            me.Ask = new Challenge { To = m.Id, Ticket = t, Until = _clock.Elapsed.TotalSeconds + _opt.ChallengeSeconds };
            friend.Conn.Send(new DuelAskMsg { T = MsgType.DuelAsk, Id = me.PlayerId, Name = t.Name, PetName = t.PetName, Elo = t.Elo });
        }

        private void Accept(Seat me, DuelAskMsg m)
        {
            if (me.Room != null) return;
            Seat who = Waiting(m.Id, me);
            if (who == null || who.Room != null)
            {
                Refuse(me, m.Id, DuelAskMsg.Timeout);   // người mời đã rút / vào trận khác / rớt mạng
                return;
            }
            if (!TicketRules.Validate(m.Ticket, _cfg, out FighterStats stats, out float power, out string error))
            {
                me.Conn.Send(PvpHub.Error("bad", error));
                EndAsk(who, DuelAskMsg.No);
                return;
            }
            if (!CheckedPet(me, m.Ticket, ref stats, ref power, out error))   // bé đem đấu bạn cũng phải là bé máy chủ đã kiểm (GDD G105), như đấu hạng
            {
                me.Conn.Send(PvpHub.Error("verify", error));
                EndAsk(who, DuelAskMsg.No, tellFriend: false);
                Refuse(me, m.Id, DuelAskMsg.Unchecked);
                return;
            }
            MatchTicket theirs = who.Ask.Ticket, mine = TicketOf(me, m.Ticket, stats, power, _time.UtcNow);
            who.Ask = null;
            EndAsk(me, DuelAskMsg.Busy, tellMe: false);   // mình cũng đang mời người khác: thôi
            StopSearch(who);
            StopSearch(me);
            CreateRoom(who, theirs, me, mine, null, _clock.Elapsed.TotalSeconds, true);
        }

        /// <summary>Người `id` đang chờ đúng `me` trả lời lời mời; null = không có.</summary>
        private Seat Waiting(string id, Seat me) =>
            id != null && _byPlayer.TryGetValue(id, out Seat s) && s.Ask != null && s.Ask.To == me.PlayerId ? s : null;

        private static void Refuse(Seat s, string id, string why) => s.Conn.Send(new DuelAskMsg { T = MsgType.DuelStop, Id = id, Why = why });

        /// <summary>Lời mời của `s` kết thúc mà không thành trận: báo người mời (Id = bạn) và người được mời (Id = người mời).</summary>
        private void EndAsk(Seat s, string why, bool tellMe = true, bool tellFriend = true)
        {
            Challenge c = s.Ask;
            if (c == null) return;
            s.Ask = null;
            if (tellMe) Refuse(s, c.To, why);
            if (tellFriend && _byPlayer.TryGetValue(c.To, out Seat f)) Refuse(f, s.PlayerId, why);
        }

        private void ExpireAsks(double now)
        {
            foreach (Seat s in new List<Seat>(_seats.Values))
                if (s.Ask != null && now >= s.Ask.Until) EndAsk(s, DuelAskMsg.Timeout);
        }

        /// <summary>Hết trận khiêu chiến: ghi kết quả vào khung nhắn tin của 2 người.</summary>
        private void NoteDuel(Room room, BattleOutcome outcome, DateTime utc)
        {
            try
            {
                int winner = outcome == BattleOutcome.Win0 ? 0 : outcome == BattleOutcome.Win1 ? 1 : -1;
                int from = winner < 0 ? 0 : winner;
                string text = winner < 0 ? "Hai bé vừa đấu một trận, hòa nhau!" : (_store.GetPlayer(room.Ids[winner])?.Name ?? "Một bên") + " thắng trận khiêu chiến!";
                _store.AddLine(room.Ids[from], room.Ids[1 - from], FriendLineKind.Duel, text, utc);
            }
            catch (Exception e)
            {
                _log.LogError(e, "Không ghi được tin khiêu chiến {Id}", room.Id);
            }
        }
    }
}
