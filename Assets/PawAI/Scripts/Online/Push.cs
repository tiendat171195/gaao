using System;
using System.Globalization;
using System.Text;

namespace PawAI.Online
{
    /// <summary>
    /// Thông báo đẩy khi có người xin qua chơi lúc chủ vườn không mở game (GDD G117; Dat 2/1: "Làm thông báo"). Game đang tắt thì chỉ máy chủ gọi được điện thoại,
    /// qua Google (Android) hoặc Apple (iPhone). Máy chủ chưa cài khóa của bên nào thì bên đó tắt, mọi thứ khác vẫn chạy.
    /// </summary>
    public static class PushRules
    {
        /// <summary>Đợi bấy nhiêu giây rồi mới gửi: chủ vườn đang ở trong game (máy vẫn nhắn đều) hoặc người xin đổi ý rút lại ngay thì khỏi gửi.</summary>
        public const int HoldSeconds = 10;

        /// <summary>Cùng 1 người bạn xin đi xin lại: báo về máy nhiều nhất 1 lần trong bấy nhiêu phút (lời xin vẫn vào hòm thư như thường).</summary>
        public const int SameFriendMinutes = 60;

        /// <summary>1 khu vườn nhận nhiều nhất bấy nhiêu thông báo mỗi giờ / mỗi ngày, dù bao nhiêu bạn xin.</summary>
        public const int MaxPerHour = 4;
        public const int MaxPerDay = 10;

        /// <summary>Lời xin còn dưới bấy nhiêu giây thì thôi, báo cũng không kịp vào.</summary>
        public const int TooLateSeconds = 60;

        public const string Title = "Có bạn xin qua chơi";

        /// <summary>Tên do người khác đặt nên luôn nằm trong ngoặc kép, không bao giờ lên tiêu đề. `others` = còn mấy người khác cũng đang chờ.</summary>
        public static string Body(string name, int others, DateTime endsLocal) =>
            "“" + SafeName(name) + "”" + (others > 0 ? " và " + others + " bạn nữa" : "") + " xin dắt bé qua vườn. Trả lời trước " + endsLocal.ToString("HH:mm", CultureInfo.InvariantCulture) + " nhé.";

        /// <summary>
        /// Biệt danh cho vào thông báo: chỉ giữ chữ, số, khoảng trắng, hình cảm xúc và vài dấu câu hiền. Bỏ ký tự ẩn / đảo chiều chữ, ngoặc kép (để không giả làm lời của game),
        /// dấu chấm, hai chấm, gạch chéo, a còng (để không thành địa chỉ web).
        /// </summary>
        public static string SafeName(string name)
        {
            var sb = new StringBuilder();
            int marks = 0;
            bool space = false;
            for (int i = 0; i < (name?.Length ?? 0); i++)
            {
                char ch = name[i];
                bool pair = char.IsHighSurrogate(ch) && i + 1 < name.Length && char.IsLowSurrogate(name[i + 1]);
                if (char.IsSurrogate(ch) && !pair) continue;
                int size = pair ? 2 : 1;
                UnicodeCategory c = CharUnicodeInfo.GetUnicodeCategory(name, i);
                string one = name.Substring(i, size);
                if (pair) i++;
                if (c == UnicodeCategory.NonSpacingMark)   // dấu rời của chữ: giữ 2 dấu, chồng cả đống thì tràn ra ngoài khung
                {
                    if (sb.Length == 0 || space || ++marks > 2) continue;
                }
                else
                {
                    marks = 0;
                    if (c == UnicodeCategory.SpaceSeparator || !Keep(c, ch))
                    {
                        space = true;   // dấu bị bỏ thành khoảng trắng: "a.com" ra "a com"
                        continue;
                    }
                }
                if (sb.Length + size + (space ? 1 : 0) > NetProto.NameMax) break;
                if (space && sb.Length > 0) sb.Append(' ');
                space = false;
                sb.Append(one);
            }
            return sb.Length == 0 ? "Một người bạn" : sb.ToString();
        }

        private static bool Keep(UnicodeCategory c, char ch) =>
            c == UnicodeCategory.UppercaseLetter || c == UnicodeCategory.LowercaseLetter || c == UnicodeCategory.TitlecaseLetter || c == UnicodeCategory.OtherLetter ||
            c == UnicodeCategory.SpacingCombiningMark || c == UnicodeCategory.DecimalDigitNumber || c == UnicodeCategory.OtherSymbol && ch != '\uFFFD' || ch == '-' || ch == '_' || ch == '\'' || ch == '!' || ch == '?';
    }

    public static class PushKinds
    {
        public const string Fcm = "fcm", Apns = "apns";
    }

    /// <summary>GET /v1/push: máy chủ này gửi được thông báo đẩy tới loại máy nào. Trống hết = chưa cài, game giấu công tắc.</summary>
    public sealed class PushInfo
    {
        /// <summary>Android: các mã công khai của app trong dự án Firebase (máy cần để xin địa chỉ nhận). null = tắt.</summary>
        public FcmApp Fcm;
        public bool Apns;
    }

    /// <summary>Lấy từ google-services.json. Không phải khóa bí mật (app Android nào dùng Firebase cũng mang các mã này), nhưng vẫn để ở máy chủ cho khỏi nằm trên git.</summary>
    public sealed class FcmApp
    {
        public string ProjectId, AppId, ApiKey, SenderId;
    }

    /// <summary>PUT /v1/me/push: địa chỉ nhận thông báo của máy này. Mỗi tài khoản giữ 1 máy, máy mới thay máy cũ.</summary>
    public sealed class PushTarget
    {
        public string Kind;
        public string Token;

        /// <summary>Giờ trên máy − UTC (phút): để viết giờ trong thông báo và giữ giờ yên tĩnh ban đêm.</summary>
        public int OffsetMinutes;
    }
}
