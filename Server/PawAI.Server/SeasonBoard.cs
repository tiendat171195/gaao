using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using PawAI.Core;
using PawAI.Online;

namespace PawAI.Server
{
    /// <summary>
    /// Lịch mùa của game (GDD G112): 1 file JSON cạnh file dữ liệu, đổi bằng lệnh ngay trên máy chủ như hòm thư (Server/README.md mục 10). Máy chủ đang chạy tự thấy file đổi.
    /// Chưa có file = mùa xuân.
    /// </summary>
    public sealed class SeasonBoard
    {
        private static readonly string[] Words = { "spring", "summer", "autumn", "winter" };
        private static readonly TimeSpan Vietnam = TimeSpan.FromHours(7);

        private readonly string _file;
        private readonly object _gate = new object();
        private DateTime _read = DateTime.MinValue;
        private List<SeasonStep> _steps = new List<SeasonStep>();

        public SeasonBoard(string file) { _file = file; }

        public static string FileFor(string dbPath) => Path.Combine(Path.GetDirectoryName(Path.GetFullPath(dbPath)) ?? ".", "seasons.json");

        /// <summary>Cả lịch, cũ trước.</summary>
        public List<SeasonStep> Steps()
        {
            lock (_gate)
            {
                Load();
                return new List<SeasonStep>(_steps);
            }
        }

        public void Set(YearSeason season, DateTime fromUtc)
        {
            lock (_gate)
            {
                Load();
                var next = new List<SeasonStep>(_steps) { new SeasonStep { Season = (int)season, FromMs = SeasonCalendar.Ms(fromUtc) } };
                _steps = SeasonCalendar.Clean(next);
                Store();
            }
        }

        /// <summary>Bỏ dòng bắt đầu đúng ngày này (giờ Việt Nam).</summary>
        public bool Remove(DateTime day)
        {
            lock (_gate)
            {
                Load();
                if (_steps.RemoveAll(s => Local(s).Date == day.Date) == 0) return false;
                Store();
                return true;
            }
        }

        private static DateTime Local(SeasonStep s) => NetProto.FromMs(s.FromMs) + Vietnam;

        private void Load()
        {
            if (!File.Exists(_file))
            {
                _steps = new List<SeasonStep>();
                _read = DateTime.MinValue;
                return;
            }
            DateTime at = File.GetLastWriteTimeUtc(_file);
            if (at == _read) return;
            try
            {
                _steps = SeasonCalendar.Clean(NetProto.Read<List<SeasonStep>>(File.ReadAllText(_file, Encoding.UTF8)));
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
            File.WriteAllText(temp, NetProto.Write(_steps), new UTF8Encoding(false));
            File.Move(temp, _file, true);
            _read = File.GetLastWriteTimeUtc(_file);
        }

        /// <summary>Lệnh "season ...". Trả mã thoát (0 = xong).</summary>
        public static int Run(string[] args, string dbPath, TextWriter say, DateTime? nowUtc = null)
        {
            DateTime now = nowUtc ?? DateTime.UtcNow;
            var board = new SeasonBoard(FileFor(dbPath));
            string first = args.Length > 1 ? args[1].ToLowerInvariant() : "";
            int season = Array.IndexOf(Words, first);
            if (args.Length == 1 || (first == "list" && args.Length == 2))
            {
                List<SeasonStep> steps = board.Steps();
                say.WriteLine("Bây giờ: " + SeasonCalendar.Name(SeasonCalendar.At(steps, now)));
                foreach (SeasonStep s in steps)
                    say.WriteLine("  từ " + Local(s).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + "  " + SeasonCalendar.Name((YearSeason)s.Season));
                return 0;
            }
            DateTime day = default;
            bool dated = args.Length == 3 && DateTime.TryParseExact(args[2], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);
            if (first == "remove" && dated)
            {
                bool gone = board.Remove(day);
                say.WriteLine(gone ? "Đã bỏ mốc ngày " + args[2] : "Không có mốc nào ngày " + args[2]);
                return gone ? 0 : 1;
            }
            if (season >= 0 && (args.Length == 2 || dated))
            {
                var s = (YearSeason)season;
                board.Set(s, dated ? DateTime.SpecifyKind(day - Vietnam, DateTimeKind.Utc) : now);
                say.WriteLine(SeasonCalendar.Name(s) + (dated ? " sẽ bắt đầu từ 0 giờ ngày " + args[2] + " (giờ Việt Nam)" : " bắt đầu từ bây giờ") + ". Máy đang chơi đổi theo trong khoảng 10 phút.");
                if (!SeasonCalendar.Dressed(s)) say.WriteLine("Lưu ý: cảnh riêng của mùa này chưa làm, vườn và đường dạo sẽ về cảnh thường, chỉ trời (nắng, mưa, tuyết) đổi theo mùa.");
                return 0;
            }
            say.WriteLine("Xem:   season");
            say.WriteLine("Đổi:   season spring|summer|autumn|winter");
            say.WriteLine("Hẹn:   season summer 2027-05-01");
            say.WriteLine("Bỏ hẹn: season remove 2027-05-01");
            return 2;
        }
    }
}
