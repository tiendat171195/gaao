using System;
using System.Collections.Generic;
using System.Text;
using PawAI.Core;

namespace PawAI.Online
{
    /// <summary>2 bé thân nhau tới đâu (G103). Tăng khi bé này qua nhà bé kia chơi.</summary>
    public enum FriendBond { New = 0, Familiar = 1, Close = 2, Soulmate = 3 }

    /// <summary>1 buổi 2 bé chơi với nhau: mỗi trò chơi trọn mấy lần.</summary>
    public sealed class VisitReport
    {
        public int Chase, Spar, Lick, Cuddle, Romp, Sing;

        /// <summary>G113: cờ ca-rô.</summary>
        public int Board;

        public int Total => Math.Max(0, Chase) + Math.Max(0, Spar) + Math.Max(0, Lick) + Math.Max(0, Cuddle) + Math.Max(0, Romp) + Math.Max(0, Sing) + Math.Max(0, Board);
    }

    /// <summary>Luật bạn bè (G103) — máy chủ và máy dùng chung.</summary>
    public static class FriendRules
    {
        public const int MaxFriends = 50;

        /// <summary>Lời mời chưa trả lời: tối đa bấy nhiêu lời gửi đi cùng lúc (chống rải lời mời).</summary>
        public const int MaxSent = 20;

        public const int TextMax = 160;

        /// <summary>Mỗi người nhắn tối đa bấy nhiêu tin / phút; mỗi cặp bạn máy chủ giữ bấy nhiêu tin gần nhất.</summary>
        public const int LinesPerMinute = 20;
        public const int LinesKept = 200;

        /// <summary>Lời khiêu chiến chờ bấy nhiêu giây.</summary>
        public const double ChallengeSeconds = 30.0;

        /// <summary>Điểm thân: mỗi trò 2 điểm, 1 ngày game tối đa 20 điểm / cặp (chơi tiếp vẫn vui, chỉ không thân nhanh hơn).</summary>
        public const int PointsPerPlay = 2, PointsPerDay = 20;

        private static readonly int[] From = { 0, 10, 60, 160 };
        private static readonly string[] Names = { "Mới quen", "Quen thân", "Bạn thân", "Tri kỷ" };

        public static FriendBond Level(int points)
        {
            int l = 0;
            while (l + 1 < From.Length && points >= From[l + 1]) l++;
            return (FriendBond)l;
        }

        public static string NameOf(FriendBond b) => Names[Math.Max(0, Math.Min(Names.Length - 1, (int)b))];

        /// <summary>Còn bao nhiêu điểm tới bậc sau (0 = đã cao nhất).</summary>
        public static int ToNext(int points)
        {
            int l = (int)Level(points);
            return l + 1 < From.Length ? From[l + 1] - points : 0;
        }

        /// <summary>Cộng điểm thân của 1 buổi chơi; `dayGain` = hôm nay cặp này đã cộng. Trả số điểm được cộng thật.</summary>
        public static int Gain(VisitReport r, int dayGain) =>
            r == null ? 0 : Math.Max(0, Math.Min(Math.Min(r.Total, 50) * PointsPerPlay, PointsPerDay - Math.Max(0, dayGain)));

        /// <summary>"rượt đuổi, liếm lông cho nhau" — các trò đã chơi, để ghi vào khung nhắn tin.</summary>
        public static string Describe(VisitReport r)
        {
            var parts = new List<string>();
            if (r != null)
            {
                if (r.Chase > 0) parts.Add("rượt đuổi");
                if (r.Spar > 0) parts.Add("đánh nhau đùa");
                if (r.Lick > 0) parts.Add("liếm lông cho nhau");
                if (r.Cuddle > 0) parts.Add("nằm ngủ cạnh nhau");
                if (r.Romp > 0) parts.Add("nhảy nhót");
                if (r.Sing > 0) parts.Add("hát đối");
                if (r.Board > 0) parts.Add("chơi cờ ca-rô");
            }
            return parts.Count == 0 ? "ngồi chơi" : string.Join(", ", parts);
        }

        /// <summary>Tin nhắn sạch: bỏ ký tự điều khiển + dấu &lt; &gt; (không cho chèn định dạng chữ), gộp khoảng trắng, tối đa TextMax. null = rỗng.</summary>
        public static string CleanText(string text)
        {
            if (text == null) return null;
            var sb = new StringBuilder();
            bool space = false;
            foreach (char ch in text)
            {
                if (char.IsWhiteSpace(ch))
                {
                    if (!space && sb.Length > 0) sb.Append(' ');
                    space = true;
                    continue;
                }
                if (char.IsControl(ch) || ch == '<' || ch == '>') continue;
                if (sb.Length >= TextMax) break;
                space = false;
                sb.Append(ch);
            }
            if (sb.Length > 0 && char.IsHighSurrogate(sb[sb.Length - 1])) sb.Length--;   // cắt giữa 1 icon: bỏ nửa còn lại
            string s = sb.ToString().Trim();
            return s.Length == 0 ? null : s;
        }

        // ---- mã kết bạn: 8 ký tự cùng bộ chữ với mã chuyển máy, khác độ dài nên không nhập nhầm chỗ được ----

        public const int CodeLength = 8;

        public static string NormalizeCode(string code)
        {
            if (code == null) return null;
            var sb = new StringBuilder();
            foreach (char ch in code.Trim().ToUpperInvariant())
            {
                if (ch == '-' || ch == ' ') continue;
                if (NetProto.CodeAlphabet.IndexOf(ch) < 0) return null;
                sb.Append(ch);
            }
            return sb.Length == CodeLength ? sb.ToString() : null;
        }

        public static string FormatCode(string code) => code != null && code.Length == CodeLength ? code.Substring(0, 4) + "-" + code.Substring(4, 4) : code;
    }

    // =====================================================================
    // Tin REST (/v1/friends...) — mọi lệnh đổi danh sách đều trả danh sách mới
    // =====================================================================

    /// <summary>Bé của 1 người chơi như lần cuối máy họ gửi lên: bạn qua thăm / đấu khi họ vắng thì dùng bản này.</summary>
    public sealed class FriendPet
    {
        public NetTicket Ticket;

        /// <summary>Đồ trang trí đang có trong vườn (bit theo DecorKind): qua nhà bạn thấy vườn của bạn.</summary>
        public int Decor;
    }

    public sealed class FriendInfo
    {
        public string Id;
        public string Name;
        public int Elo;

        /// <summary>Đang mở game (nối máy chủ) ngay lúc này.</summary>
        public bool Online;
        public long SeenMs;

        /// <summary>null = bạn chưa có bé (đang chờ trứng) hoặc dùng bản game cũ.</summary>
        public FriendPet Pet;

        /// <summary>Điểm thân của 2 bé (FriendRules.Level) + hôm nay đã cộng bao nhiêu.</summary>
        public int Bond;
        public int BondToday;

        public int Unread;
        public FriendLine Last;

        /// <summary>G114, chỉ hàng xóm của game: đang làm gì (TownDoing). null = người thật.</summary>
        public int? Doing;

        /// <summary>G116: cổng vườn nhà bạn đang mở không. null = máy chủ bản cũ, qua lúc nào cũng được như trước.</summary>
        public bool? GateOpen;

        /// <summary>G116: lời xin qua chơi mình đã gửi (VisitAskState) + còn hiệu lực mấy giây (bị từ chối: mấy giây nữa mới xin lại được).</summary>
        public int Ask;
        public int AskLeft;

        /// <summary>Bước vào được ngay, khỏi xin.</summary>
        public bool CanWalkIn() => GateOpen != false || Ask == (int)VisitAskState.Yes && AskLeft > 0;

        /// <summary>Hàng xóm của game, không phải người thật.</summary>
        public bool IsNear() => LocalFriends.IsNear(Id);
    }

    public sealed class FriendsReply
    {
        /// <summary>Mã kết bạn của mình (8 ký tự, chưa có gạch).</summary>
        public string Code;
        public List<FriendInfo> Friends = new List<FriendInfo>();

        /// <summary>Người muốn kết bạn với mình / mình đã mời mà họ chưa trả lời.</summary>
        public List<FriendInfo> Requests = new List<FriendInfo>();
        public List<FriendInfo> Sent = new List<FriendInfo>();

        /// <summary>G116: cổng vườn nhà mình đang mở không + ai đang xin qua chơi. null = máy chủ bản cũ.</summary>
        public bool? GateOpen;
        public List<VisitAsk> Visits;

        /// <summary>Điểm thân vừa được cộng (chỉ có ở trả lời của "qua thăm").</summary>
        public int Gained;

        /// <summary>G116: máy chủ bản cũ chưa biết cổng vườn, đóng cổng chưa chặn được bạn thật (không gửi qua mạng).</summary>
        internal bool OldServer;

        /// <summary>Mới có hàng xóm, chưa tải được bạn thật (không gửi qua mạng).</summary>
        internal bool Partial;
    }

    /// <summary>1 người đang xin qua vườn nhà mình chơi (G116), nằm ở đầu hộp thư.</summary>
    public sealed class VisitAsk
    {
        public string Id, Name, PetName;

        /// <summary>Còn hiệu lực mấy giây.</summary>
        public int LeftSeconds;
    }

    public sealed class GateRequest
    {
        public bool Open;
    }

    public sealed class KnockAnswer
    {
        public bool Yes;
    }

    public enum FriendLineKind { Text = 0, Visit = 1, Duel = 2 }

    public sealed class FriendLine
    {
        public long Id;
        public bool Mine;
        public int Kind;
        public string Text;
        public long Ms;
    }

    public sealed class FriendChat
    {
        public List<FriendLine> Lines = new List<FriendLine>();
    }

    public sealed class AddFriendRequest
    {
        public string Code;
    }

    public sealed class SayRequest
    {
        public string Text;
    }

    // =====================================================================
    // Tin WebSocket
    // =====================================================================

    /// <summary>Máy chủ báo có chuyện mới về bạn bè: What = "list" (danh sách đổi) / "chat" (Line là tin vừa tới từ Id).</summary>
    public sealed class FriendMsg : NetMsg
    {
        public const string List = "list", Chat = "chat";

        public string What;
        public string Id;
        public string Name;
        public FriendLine Line;
    }

    /// <summary>
    /// Khiêu chiến. Máy → máy chủ: "duel.ask" (Id = bạn, Ticket = bé mình), "duel.yes" (Id = người mời, Ticket), "duel.no" (Id), "duel.stop" (rút lời mời).
    /// Máy chủ → máy: "duel.ask" (Id / Name / PetName / Elo của người mời), "duel.stop" (Why: no / offline / busy / timeout / stop / pet = máy chủ chưa nhận bé mình lúc này). Nhận lời thì vào thẳng trận ("found").
    /// </summary>
    public sealed class DuelAskMsg : NetMsg
    {
        public const string No = "no", Offline = "offline", Busy = "busy", Timeout = "timeout", Stop = "stop", Unchecked = "pet";

        public string Id;
        public string Name;
        public string PetName;
        public int Elo;
        public string Why;
        public NetTicket Ticket;
    }
}
