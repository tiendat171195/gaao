using System;
using System.Collections.Generic;
using PawAI.Core;

namespace PawAI.Pet
{
    /// <summary>
    /// Hòm thư (GDD G93, C# thuần). Dat 26/12: "hộp thư giờ sẽ chứa thông báo thật". 2 nguồn: thư đội làm game gửi từ máy chủ (OnlineService tải về) và thư của
    /// chính game khi có việc thật (mùa battle pass khép / mở, biên nhận mua VIP...). Không có quà điểm danh ở đây nữa.
    /// </summary>
    public sealed class NoticeService
    {
        public const int Max = 50, KeepDays = 60, TitleMax = 60, BodyMax = 1000;

        private readonly PetService _pets;
        private readonly ITimeProvider _time;
        private readonly EventBus _bus;

        public NoticeService(PetService pets, ITimeProvider time, EventBus bus)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
        }

        private static readonly List<Notice> None = new List<Notice>();

        /// <summary>Mới nhất ở đầu.</summary>
        public IReadOnlyList<Notice> Items => _pets.Notices?.Items ?? None;

        public int Unread
        {
            get
            {
                int n = 0;
                foreach (Notice x in Items)
                    if (!x.Read) n++;
                return n;
            }
        }

        public Notice Find(string id)
        {
            foreach (Notice x in Items)
                if (x.Id == id) return x;
            return null;
        }

        /// <summary>Thư của game. Cùng `key` thì chỉ có 1 thư. Trả false nếu đã có / đã xóa.</summary>
        public bool Post(string key, string title, string body)
        {
            if (!Put("g:" + key, title, body, _time.UtcNow)) return false;
            Finish(1);
            return true;
        }

        /// <summary>
        /// Thư từ máy chủ: thêm thư mới, thư đã có thì cập nhật chữ (giữ đã đọc), thư bị gỡ trên máy chủ thì gỡ theo. Trả số thư mới.
        /// </summary>
        public int Receive(IReadOnlyList<Notice> server)
        {
            NoticeData d = _pets.Notices;
            if (d == null || server == null) return 0;
            int fresh = 0;
            bool changed = false;
            var ids = new HashSet<string>();
            foreach (Notice n in server)
            {
                if (n == null || string.IsNullOrWhiteSpace(n.Id)) continue;
                string id = "s:" + n.Id;
                ids.Add(id);
                Notice old = Find(id);
                if (old == null)
                {
                    if (Put(id, n.Title, n.Body, n.AtUtc)) fresh++;
                    continue;
                }
                string title = Clean(n.Title, TitleMax), body = Clean(n.Body, BodyMax);
                if (old.Title == title && old.Body == body) continue;
                old.Title = title;
                old.Body = body;
                changed = true;
            }
            changed |= d.Items.RemoveAll(x => x.Id.StartsWith("s:", StringComparison.Ordinal) && !ids.Contains(x.Id)) > 0;
            if (fresh > 0 || changed) Finish(fresh);
            return fresh;
        }

        public void MarkRead(string id)
        {
            Notice n = Find(id);
            if (n == null || n.Read) return;
            n.Read = true;
            Finish(0);
        }

        public void Delete(string id)
        {
            NoticeData d = _pets.Notices;
            if (d == null || d.Items.RemoveAll(x => x.Id == id) == 0) return;
            Forget(d, id);
            Finish(0);
        }

        /// <summary>Xóa mọi thư đã đọc. Trả số thư đã xóa.</summary>
        public int DeleteRead()
        {
            NoticeData d = _pets.Notices;
            if (d == null) return 0;
            foreach (Notice x in d.Items)
                if (x.Read) Forget(d, x.Id);
            int n = d.Items.RemoveAll(x => x.Read);
            if (n > 0) Finish(0);
            return n;
        }

        private bool Put(string id, string title, string body, DateTime at)
        {
            NoticeData d = _pets.Notices;
            title = Clean(title, TitleMax);
            if (d == null || title.Length == 0 || Find(id) != null || d.Gone.Contains(id)) return false;
            if (at > _time.UtcNow) at = _time.UtcNow;
            if ((_time.UtcNow - at).TotalDays > KeepDays) return false;
            int i = 0;
            while (i < d.Items.Count && d.Items[i].AtUtc > at) i++;
            d.Items.Insert(i, new Notice { Id = id, Title = title, Body = Clean(body, BodyMax), AtUtc = at });
            return true;
        }

        private void Finish(int fresh)
        {
            NoticeData d = _pets.Notices;
            for (int i = d.Items.Count - 1; i >= 0; i--)
                if (i >= Max || (_time.UtcNow - d.Items[i].AtUtc).TotalDays > KeepDays)
                {
                    Forget(d, d.Items[i].Id);
                    d.Items.RemoveAt(i);
                }
            _pets.Save();
            _bus.Publish(new NoticesChanged(fresh));
        }

        private static void Forget(NoticeData d, string id)
        {
            d.Gone.Remove(id);
            d.Gone.Add(id);
            if (d.Gone.Count > 200) d.Gone.RemoveRange(0, d.Gone.Count - 200);
        }

        /// <summary>Chữ thuần: bỏ ký tự điều khiển (giữ xuống dòng) và dấu &lt; &gt; (khỏi bị hiểu là thẻ định dạng), cắt độ dài.</summary>
        public static string Clean(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var b = new System.Text.StringBuilder(Math.Min(s.Length, max));
            foreach (char c in s.Replace("\r\n", "\n"))
            {
                if (b.Length >= max) break;
                if (c == '<' || c == '>' || char.IsControl(c) && (c != '\n' || max == TitleMax)) continue;
                b.Append(c);
            }
            return b.ToString().Trim();
        }
    }
}
