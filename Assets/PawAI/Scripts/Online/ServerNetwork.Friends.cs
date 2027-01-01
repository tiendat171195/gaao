using System;

namespace PawAI.Online
{
    /// <summary>
    /// Bạn bè qua WebSocket (G103): giữ nối suốt lúc mở game (bạn thấy mình đang online, tin nhắn + lời khiêu chiến tới ngay),
    /// rớt thì tự nối lại thưa dần (2, 4, 8 ... 60 giây). Khiêu chiến: mời / nhận / từ chối; nhận lời thì vào trận bằng đúng đường của PvP.
    /// </summary>
    public sealed partial class ServerNetworkManager
    {
        private double _retryAt;
        private int _retry;

        /// <summary>Tự nối và tự nối lại khi đã có tài khoản. Tự tắt khi tài khoản được mở ở máy khác hoặc bản game cũ.</summary>
        public bool KeepOnline { get; set; }

        /// <summary>Bạn mình đang mời đấu và chờ trả lời (null = không mời ai) / lời mời mình vừa nhận, đang chờ máy chủ dựng trận.</summary>
        public string Asking { get; private set; }
        public string Answered { get; private set; }

        /// <summary>Có tin nhắn mới / danh sách bạn đổi.</summary>
        public event Action<FriendMsg> FriendNews;

        /// <summary>Bạn mời mình đấu.</summary>
        public event Action<DuelAskMsg> Challenged;

        /// <summary>Lời mời (mình gửi hoặc bạn gửi) kết thúc mà không thành trận: mã bạn + lý do (DuelAskMsg.No / Offline / Busy / Timeout / Stop).</summary>
        public event Action<string, string> ChallengeEnded;

        private void StayOnline()
        {
            if (KeepOnline && State == NetworkState.Offline && _clock.Elapsed.TotalSeconds >= _retryAt && !string.IsNullOrEmpty(_token())) Connect(null, null);
        }

        /// <summary>Game vừa mở lại từ nền: nối lại ngay, không đợi hết nhịp chờ.</summary>
        public void RetryNow()
        {
            _retry = 0;
            _retryAt = 0;
        }

        /// <summary>Mời bạn đấu. false = chưa nối máy chủ / đang tìm trận / đang đấu.</summary>
        public bool Challenge(string friendId, MatchTicket ticket)
        {
            if (State != NetworkState.Online || string.IsNullOrEmpty(friendId) || ticket == null) return false;
            Asking = friendId;
            Send(new DuelAskMsg { T = MsgType.DuelAsk, Id = friendId, Ticket = NetTicket.From(ticket) });
            return true;
        }

        public void StopChallenge()
        {
            if (Asking == null) return;
            Asking = null;
            Send(new DuelAskMsg { T = MsgType.DuelStop });
        }

        /// <summary>Nhận lời (ticket = bé mình mang đi) hoặc từ chối (ticket = null).</summary>
        public bool Answer(string fromId, MatchTicket ticket)
        {
            if (ticket == null)
            {
                Send(new DuelAskMsg { T = MsgType.DuelNo, Id = fromId });
                return true;
            }
            if (State == NetworkState.Searching) CancelFindMatch();
            if (State != NetworkState.Online) return false;
            Answered = fromId;
            Send(new DuelAskMsg { T = MsgType.DuelYes, Id = fromId, Ticket = NetTicket.From(ticket) });
            return true;
        }

        private void OnFriendMessage(string type, string text)
        {
            if (type == MsgType.Friend)
            {
                FriendNews?.Invoke(NetProto.Read<FriendMsg>(text));
                return;
            }
            var m = NetProto.Read<DuelAskMsg>(text);
            if (type == MsgType.DuelAsk)
            {
                if (State == NetworkState.InMatch) Answer(m.Id, null);
                else Challenged?.Invoke(m);
                return;
            }
            if (m.Id == Asking) Asking = null;
            if (m.Id == Answered) Answered = null;
            ChallengeEnded?.Invoke(m.Id, m.Why);
        }
    }
}
