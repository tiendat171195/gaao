using System;
using System.Collections.Generic;

namespace PawAI.Core
{
    /// <summary>1 thông báo trong hòm thư. Chữ thuần, không link, không định dạng.</summary>
    public sealed class Notice
    {
        /// <summary>Thư máy chủ: "s:" + mã trên máy chủ. Thư của game: "g:" + việc (mỗi việc 1 thư).</summary>
        public string Id;
        public string Title;
        public string Body;
        public DateTime AtUtc;
        public bool Read;
    }

    /// <summary>Hòm thư trong file lưu (GDD G93). Của người chơi: bé mất vẫn còn.</summary>
    public sealed class NoticeData
    {
        public List<Notice> Items = new List<Notice>();

        /// <summary>Mã thư người chơi đã xóa / đã cũ: máy chủ gửi lại thì bỏ qua.</summary>
        public List<string> Gone = new List<string>();
    }

    /// <summary>Hòm thư vừa đổi. Fresh = số thư mới tới.</summary>
    public readonly struct NoticesChanged
    {
        public readonly int Fresh;
        public NoticesChanged(int fresh) { Fresh = fresh; }
    }
}
