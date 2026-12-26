using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using PawAI.Core;
using PawAI.Online;
using PawAI.Pet;

namespace PawAI.Server
{
    /// <summary>
    /// Thư đội làm game gửi tới hòm thư của mọi người chơi (GDD G93). Nằm trong 1 file JSON cạnh file dữ liệu; gửi bằng lệnh ngay trên máy chủ nên không có
    /// trang quản trị hay mật khẩu nào để lộ (Server/README.md mục 7). Máy chủ đang chạy tự thấy file đổi, không phải khởi động lại.
    /// </summary>
    public sealed class NoticeBoard
    {
        private readonly string _file;
        private readonly object _gate = new object();
        private DateTime _read = DateTime.MinValue;
        private List<Notice> _items = new List<Notice>();

        public NoticeBoard(string file) { _file = file; }

        public static string FileFor(string dbPath) => Path.Combine(Path.GetDirectoryName(Path.GetFullPath(dbPath)) ?? ".", "notices.json");

        /// <summary>Thư còn hạn (KeepDays ngày), mới nhất trước.</summary>
        public List<Notice> Current(DateTime now)
        {
            lock (_gate)
            {
                Load();
                return _items.FindAll(n => (now - n.AtUtc).TotalDays <= NoticeService.KeepDays);
            }
        }

        public Notice Add(string title, string body, DateTime now)
        {
            title = NoticeService.Clean(title?.Replace("\\n", " "), NoticeService.TitleMax);
            body = NoticeService.Clean(body?.Replace("\\n", "\n"), NoticeService.BodyMax);
            if (title.Length == 0) throw new ArgumentException("Thư cần có tiêu đề");
            lock (_gate)
            {
                Load();
                int id = 0;
                foreach (Notice n in _items) id = Math.Max(id, int.TryParse(n.Id, out int k) ? k : 0);
                id = Math.Max(id + 1, (int)((now - new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMinutes));   // gỡ thư cuối rồi gửi thư mới: không trùng mã cũ
                var added = new Notice { Id = id.ToString(), Title = title, Body = body, AtUtc = now };
                _items.Insert(0, added);
                Store();
                return added;
            }
        }

        public bool Remove(string id)
        {
            lock (_gate)
            {
                Load();
                if (_items.RemoveAll(n => n.Id == id) == 0) return false;
                Store();
                return true;
            }
        }

        private void Load()
        {
            if (!File.Exists(_file))
            {
                _items = new List<Notice>();
                _read = DateTime.MinValue;
                return;
            }
            DateTime at = File.GetLastWriteTimeUtc(_file);
            if (at == _read) return;
            try
            {
                _items = NetProto.Read<List<Notice>>(File.ReadAllText(_file, Encoding.UTF8)) ?? new List<Notice>();
                _read = at;
            }
            catch (Exception)   // đang ghi dở hoặc sửa tay sai: giữ bản đọc được lần trước
            {
            }
        }

        private void Store()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file));
            string temp = _file + ".tmp";
            File.WriteAllText(temp, NetProto.Write(_items), new UTF8Encoding(false));
            File.Move(temp, _file, true);
            _read = File.GetLastWriteTimeUtc(_file);
        }

        /// <summary>Lệnh "notice ...". Trả mã thoát (0 = xong).</summary>
        public static int Run(string[] args, string dbPath, TextWriter say)
        {
            var board = new NoticeBoard(FileFor(dbPath));
            string first = args.Length > 1 ? args[1] : "";
            if (first == "list" && args.Length == 2)
            {
                List<Notice> all = board.Current(DateTime.UtcNow);
                foreach (Notice n in all) say.WriteLine(n.Id + "  " + n.AtUtc.AddHours(7).ToString("dd/MM/yyyy HH:mm") + "  " + n.Title);
                say.WriteLine(all.Count + " thư đang hiện trong game");
                return 0;
            }
            if (first == "remove" && args.Length == 3)
            {
                bool gone = board.Remove(args[2]);
                say.WriteLine(gone ? "Đã gỡ thư " + args[2] + ", máy người chơi gỡ theo ở lần nối sau" : "Không có thư " + args[2]);
                return gone ? 0 : 1;
            }
            if (args.Length == 3 && first.Trim().Length > 0)
            {
                Notice n = board.Add(first, args[2], DateTime.UtcNow);
                say.WriteLine("Đã gửi thư " + n.Id + ": " + n.Title);
                return 0;
            }
            say.WriteLine("Gửi:   notice \"Tiêu đề\" \"Nội dung, xuống dòng bằng \\n\"");
            say.WriteLine("Xem:   notice list");
            say.WriteLine("Gỡ:    notice remove <mã>");
            return 2;
        }
    }
}
