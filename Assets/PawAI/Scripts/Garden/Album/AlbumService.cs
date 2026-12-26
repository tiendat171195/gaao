using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Ảnh trong album từ đâu ra.</summary>
    public enum AlbumSource
    {
        /// <summary>Người chơi chụp màn hình máy lúc đang chơi.</summary>
        Screenshot = 0,
        /// <summary>Bấm nút máy ảnh lúc đi dạo.</summary>
        Walk = 1,
        /// <summary>Bưu thiếp bé gửi khi đi dạo về (chuyến không bấm chụp: ảnh game tự chụp).</summary>
        Postcard = 2,
        /// <summary>Game tự chụp ở mốc lớn: chào đời, lên giai đoạn, sinh nhật, thân hơn.</summary>
        Milestone = 3,
    }

    /// <summary>1 tấm trong album.</summary>
    public sealed class AlbumPhoto
    {
        public string Id;

        /// <summary>File ảnh, đường dẫn tính từ thư mục dữ liệu của game ("album/x.jpg"). null = bưu thiếp cũ không có ảnh.</summary>
        public string File;

        /// <summary>Của bé nào (null = lúc đang ấp trứng). Tên ghi lại lúc chụp vì bé mất thì không tra được nữa.</summary>
        public string PetId, PetName;
        public DateTime AtUtc;

        /// <summary>Tuổi bé lúc chụp (ngày, có phần lẻ); -1 = chưa có bé / không rõ.</summary>
        public double AgeDays = -1.0;
        public int Source;

        /// <summary>Ghi chú của người chơi.</summary>
        public string Note;

        /// <summary>Tấm này là gì ("Ngày chào đời", "Ngậm về lông vũ"); null = ảnh thường.</summary>
        public string Title;

        /// <summary>Câu bé viết lên bưu thiếp (LLM).</summary>
        public string PetWords;

        /// <summary>Chốn nhỏ trong ảnh đi dạo (Id trong WalkMap.Nooks), -1 = không.</summary>
        public int Nook = -1;
        public long Bytes;

        /// <summary>Đã bấm xoá nhưng còn hoàn tác được; file bị xoá thật ở <see cref="AlbumService.Purge"/>.</summary>
        public bool Removed;
    }

    /// <summary>File lưu "album": tách khỏi file game nên bé mất, chơi lại từ đầu, sao lưu máy chủ đều không đụng tới.</summary>
    public sealed class AlbumData
    {
        /// <summary>Đã gom bưu thiếp + ảnh mốc lớn có từ trước bản album (chỉ làm 1 lần).</summary>
        public bool Imported;
        public List<AlbumPhoto> Photos = new List<AlbumPhoto>();
    }

    /// <summary>
    /// Album ảnh trong quá trình nuôi bé (Dat 25/12, GDD G83; C# thuần). Gom mọi ảnh về 1 chỗ: ảnh chụp màn hình, nút chụp lúc đi dạo, bưu thiếp, mốc lớn.
    /// Ảnh nằm trên máy (thư mục album), không giới hạn số tấm và KHÔNG BAO GIỜ tự xoá: chỉ người chơi xoá. Bé mất thì ảnh của bé vẫn còn.
    /// Ghi ảnh: <see cref="Draft"/> (luồng chính, chốt giờ + tuổi) → luồng phụ ghi file tạm ở <see cref="TempOf"/> → <see cref="Commit"/>.
    /// </summary>
    public sealed class AlbumService
    {
        public const string SaveKey = "album", Folder = "album", ThumbFolder = "album/nho";
        public const int NoteChars = 160;

        private readonly string _root;
        private readonly ISaveService _save;
        private readonly PetService _pets;
        private readonly ITimeProvider _time;
        private readonly ILog _log;
        private readonly AlbumData _data;
        private int _serial;

        public AlbumService(string root, ISaveService save, PetService pets, ITimeProvider time, ILog log = null)
        {
            _root = root ?? throw new ArgumentNullException(nameof(root));
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _log = log;
            _data = _save.TryLoad(SaveKey, out AlbumData loaded) && loaded != null ? loaded : new AlbumData();
            if (_data.Photos == null) _data.Photos = new List<AlbumPhoto>();
            _data.Photos.RemoveAll(p => p == null || string.IsNullOrEmpty(p.Id));
            Purge();
            Adopt();
        }

        // ------------------------------------------------------------------ đường dẫn

        /// <summary>Đường dẫn đầy đủ của file ảnh; null = tấm không có ảnh.</summary>
        public string PathOf(AlbumPhoto p) => p == null || !Plain(p.File) ? null : Path.Combine(_root, p.File);

        /// <summary>Ảnh thu nhỏ cho trang album (không có thì dùng ảnh gốc).</summary>
        public string ThumbOf(AlbumPhoto p)
        {
            if (p == null) return null;
            string small = SmallPath(p);
            return File.Exists(small) ? small : PathOf(p);
        }

        /// <summary>Chỗ luồng phụ ghi ảnh / ảnh nhỏ trước khi <see cref="Commit"/>.</summary>
        public string TempOf(AlbumPhoto p) => PathOf(p) + ".tmp";
        public string TempThumbOf(AlbumPhoto p) => SmallPath(p) + ".tmp";

        private string SmallPath(AlbumPhoto p) => Path.Combine(_root, ThumbFolder, p.Id + ".jpg");

        /// <summary>File lưu chỉ được trỏ vào trong thư mục dữ liệu của game.</summary>
        private static bool Plain(string file) => !string.IsNullOrEmpty(file) && !file.Contains("..") && file.IndexOf('\\') < 0 && file.IndexOf(':') < 0 && file[0] != '/';

        // ------------------------------------------------------------------ thêm ảnh

        /// <summary>Chuẩn bị 1 tấm mới: chốt ngày giờ, bé nào, tuổi bé ngay lúc này. Chưa vào album cho tới khi <see cref="Commit"/>.</summary>
        public AlbumPhoto Draft(AlbumSource source, string title = null)
        {
            Directory.CreateDirectory(Path.Combine(_root, ThumbFolder));
            AlbumPhoto p = New(source, title);
            p.File = Folder + "/" + p.Id + ".jpg";
            return p;
        }

        /// <summary>Luồng phụ đã ghi xong file tạm: đưa tấm này vào album. false = không có file (máy hết chỗ...).</summary>
        public bool Commit(AlbumPhoto p)
        {
            try
            {
                string temp = TempOf(p), file = PathOf(p);
                if (!File.Exists(temp)) return false;
                if (File.Exists(file)) File.Delete(file);
                File.Move(temp, file);
                p.Bytes = new FileInfo(file).Length;
                if (File.Exists(TempThumbOf(p)))
                {
                    if (File.Exists(SmallPath(p))) File.Delete(SmallPath(p));
                    File.Move(TempThumbOf(p), SmallPath(p));
                    p.Bytes += new FileInfo(SmallPath(p)).Length;
                }
            }
            catch (Exception e)
            {
                _log?.Warn("[PawAI] Không cất được ảnh vào album: " + e.Message);
                return false;
            }
            _data.Photos.Add(p);
            Save();
            Kept?.Invoke(p);
            return true;
        }

        /// <summary>Bỏ 1 tấm chưa vào album (người chơi không cất).</summary>
        public void Discard(AlbumPhoto p)
        {
            if (p == null || _data.Photos.Contains(p)) return;
            Delete(TempOf(p));
            Delete(TempThumbOf(p));
        }

        /// <summary>Vừa cất 1 tấm người chơi tự chụp (nhiệm vụ battle pass đếm).</summary>
        public Action<AlbumPhoto> Kept { get; set; }

        /// <summary>Thêm tấm có file sẵn trong thư mục dữ liệu của game (ảnh mốc lớn vừa lưu), không chép lại.</summary>
        public AlbumPhoto AddFile(AlbumSource source, string file, string title)
        {
            if (!Plain(file)) return null;
            AlbumPhoto p = New(source, title);
            p.File = file;
            p.Bytes = SizeOf(p);
            _data.Photos.Add(p);
            Save();
            return p;
        }

        private AlbumPhoto New(AlbumSource source, string title)
        {
            DateTime now = _time.UtcNow;
            var p = new AlbumPhoto { Id = NewId(now), AtUtc = now, Source = (int)source, Title = title };
            PetData pet = _pets.Current;
            if (pet == null) return p;
            p.PetId = pet.Id;
            p.PetName = pet.Name;
            p.AgeDays = Math.Max(0.0, pet.AgeDays(now));
            return p;
        }

        private string NewId(DateTime at)
        {
            string id;
            do id = at.ToString("yyyyMMddHHmmssfff", CultureInfo.InvariantCulture) + "-" + (++_serial).ToString(CultureInfo.InvariantCulture);
            while (_data.Photos.Exists(p => p.Id == id) || File.Exists(Path.Combine(_root, Folder, id + ".jpg")));
            return id;
        }

        // ------------------------------------------------------------------ bưu thiếp đi dạo

        /// <summary>
        /// Bưu thiếp của chuyến vừa về. Có bấm chụp (`shot` = tấm cuối cùng bạn chụp trong chuyến) thì kỷ vật + chốn ghé ghi luôn lên tấm đó, không thêm tấm trùng;
        /// không bấm thì ảnh game tự chụp thành 1 tấm. Trả tấm mang bưu thiếp này (null = chuyến không có ảnh lẫn kỷ vật).
        /// </summary>
        public AlbumPhoto AddPostcard(WalkPostcard card, string folder, string shot)
        {
            if (card == null) return null;
            AlbumPhoto p = shot != null ? Find(shot) : null;
            if (p == null)
            {
                p = New(AlbumSource.Postcard, null);
                p.File = card.Photo != null ? folder + "/" + card.Photo : null;
                if (p.File == null && card.Caption == null && card.Keepsake < 0) return null;
                p.Bytes = SizeOf(p);
                _data.Photos.Add(p);
            }
            Tell(p, card);
            Save();
            return p;
        }

        private static void Tell(AlbumPhoto p, WalkPostcard card)
        {
            string kept = card.Keepsake >= 0 ? WalkCatalog.KeepsakeName(card.Keepsake) : null, place = NookBook.Name(card.Nook);
            string moment = card.Moment >= 0 ? WalkCatalog.MomentName(card.Moment) : null;
            p.Nook = card.Nook;
            p.PetWords = card.Caption;
            p.Title = place != null ? "Đi dạo, ghé " + place : moment != null ? "Đi dạo, được " + moment : "Đi dạo " + WalkCatalog.RouteName(card.Route);
            if (kept != null) p.Title += ", ngậm về " + kept;
        }

        /// <summary>Câu bé viết tới sau vài giây.</summary>
        public void SetPetWords(AlbumPhoto p, string text)
        {
            if (p == null || string.IsNullOrEmpty(text) || !_data.Photos.Contains(p)) return;
            p.PetWords = text;
            Save();
        }

        /// <summary>Tên các file trong `folder` mà album đang dùng (dọn ảnh bưu thiếp thì chừa ra).</summary>
        public void KeepIn(string folder, HashSet<string> keep)
        {
            foreach (AlbumPhoto p in _data.Photos)
                if (p.File != null && p.File.StartsWith(folder + "/", StringComparison.Ordinal)) keep.Add(p.File.Substring(folder.Length + 1));
        }

        /// <summary>Tấm mới nhất chụp ở 1 chốn nhỏ của bé này.</summary>
        public AlbumPhoto AtNook(string petId, int nook) => Photos(petId).Find(p => p.Nook == nook);

        // ------------------------------------------------------------------ xem

        /// <summary>Các tấm đang có, mới nhất trước. petId = chỉ của bé đó; null = tất cả.</summary>
        public List<AlbumPhoto> Photos(string petId = null)
        {
            List<AlbumPhoto> list = _data.Photos.FindAll(p => !p.Removed && (petId == null || (p.PetId ?? "") == petId));
            list.Sort((a, b) => a.AtUtc != b.AtUtc ? b.AtUtc.CompareTo(a.AtUtc) : string.CompareOrdinal(b.Id, a.Id));
            return list;
        }

        public AlbumPhoto Find(string id) => _data.Photos.Find(p => p.Id == id && !p.Removed);

        /// <summary>Các bé có ảnh (mã, tên), bé gần đây trước. Ảnh lúc ấp trứng: mã "", tên "Trứng".</summary>
        public List<KeyValuePair<string, string>> Pets()
        {
            var list = new List<KeyValuePair<string, string>>();
            foreach (AlbumPhoto p in Photos())
            {
                string id = p.PetId ?? "";
                if (!list.Exists(x => x.Key == id)) list.Add(new KeyValuePair<string, string>(id, p.PetName ?? "Trứng"));
            }
            return list;
        }

        public long TotalBytes
        {
            get
            {
                long n = 0;
                foreach (AlbumPhoto p in _data.Photos) n += p.Bytes;
                return n;
            }
        }

        // ------------------------------------------------------------------ ghi chú, xoá

        public void SetNote(string id, string text)
        {
            AlbumPhoto p = Find(id);
            if (p == null) return;
            p.Note = AlbumText.CleanNote(text);
            Save();
        }

        /// <summary>Bỏ tấm khỏi album; còn <see cref="Restore"/> được cho tới <see cref="Purge"/>.</summary>
        public bool Remove(string id)
        {
            AlbumPhoto p = Find(id);
            if (p == null) return false;
            p.Removed = true;
            Save();
            return true;
        }

        public void Restore(string id)
        {
            AlbumPhoto p = _data.Photos.Find(x => x.Id == id && x.Removed);
            if (p == null) return;
            p.Removed = false;
            Save();
        }

        /// <summary>Xoá hẳn file của các tấm đã bỏ (hết hạn hoàn tác, đóng album, hoặc lần mở app sau).</summary>
        public void Purge()
        {
            List<AlbumPhoto> gone = _data.Photos.FindAll(p => p.Removed);
            if (gone.Count == 0) return;
            foreach (AlbumPhoto p in gone)
                if ((p.File == null || Delete(PathOf(p))) && Delete(SmallPath(p))) _data.Photos.Remove(p);   // file chưa xoá được thì giữ dấu, lần sau xoá tiếp
            Save();
        }

        // ------------------------------------------------------------------ gom ảnh cũ

        /// <summary>
        /// Lần đầu có album: gom bưu thiếp đang giữ + ảnh mốc lớn (chào đời, lên giai đoạn...) đã lưu từ trước, giữ nguyên file ở chỗ cũ.
        /// `walks` = thư mục ảnh đi dạo của bé hiện tại, `milestones` = thư mục ảnh mốc lớn (mỗi bé 1 thư mục con).
        /// </summary>
        public int ImportOld(IList<WalkPostcard> cards, string walks, string milestones)
        {
            if (_data.Imported) return 0;
            int was = _data.Photos.Count;
            PetData pet = _pets.Current;
            if (cards != null && pet != null)
                foreach (WalkPostcard c in cards)
                {
                    if (c == null || !DateTime.TryParseExact(c.Day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime day)) continue;
                    AddOld(AlbumSource.Postcard, c.Photo != null ? walks + "/" + c.Photo : null, day.AddHours(c.Hour).ToUniversalTime(), pet.Id, pet.Name, pet.BornAtUtc, p => Tell(p, c));
                }
            string root = Path.Combine(_root, milestones);
            try
            {
                if (Directory.Exists(root))
                    foreach (string dir in Directory.GetDirectories(root))
                    {
                        string id = Path.GetFileName(dir), name = null;
                        DateTime? born = null;
                        if (pet != null && pet.Id == id)
                        {
                            name = pet.Name;
                            born = pet.BornAtUtc;
                        }
                        foreach (MemorialEntry m in _pets.Memorials)
                            if (m != null && m.PetId == id)
                            {
                                name = m.Name;
                                born = m.BornAtUtc;
                            }
                        if (name == null) continue;   // không biết của bé nào
                        foreach (string f in Directory.GetFiles(dir, "*.png"))
                        {
                            string file = Path.GetFileNameWithoutExtension(f);
                            int cut = file.IndexOf('_');
                            if (cut < 0 || !DateTime.TryParseExact(file.Substring(0, cut), "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTime at)) continue;
                            string tag = file.Substring(cut + 1);
                            if (tag == "chan-dung") continue;   // chân dung dựng lại cho bia mộ, không phải ảnh chụp lúc nuôi
                            AddOld(AlbumSource.Milestone, milestones + "/" + id + "/" + Path.GetFileName(f), at, id, name, born, p => p.Title = PhotoMoments.Caption(tag));
                        }
                    }
            }
            catch (Exception e)
            {
                _log?.Warn("[PawAI] Gom ảnh cũ vào album lỗi: " + e.Message);
            }
            _data.Imported = true;
            Save();
            return _data.Photos.Count - was;
        }

        private void AddOld(AlbumSource source, string file, DateTime at, string petId, string petName, DateTime? born, Action<AlbumPhoto> tell)
        {
            var p = new AlbumPhoto { Id = NewId(at), File = file, AtUtc = at, Source = (int)source, PetId = petId, PetName = petName };
            if (born.HasValue) p.AgeDays = Math.Max(0.0, (at - born.Value).TotalDays);
            tell(p);
            if (file != null && !File.Exists(PathOf(p))) p.File = null;
            if (p.File == null && p.PetWords == null && source != AlbumSource.Postcard) return;
            p.Bytes = SizeOf(p);
            _data.Photos.Add(p);
        }

        /// <summary>Ảnh có trong thư mục album mà sổ không ghi (file sổ hỏng, app tắt giữa chừng): nhận lại, đừng để người chơi mất ảnh. File tạm bỏ dở thì dọn.</summary>
        private void Adopt()
        {
            try
            {
                string dir = Path.Combine(_root, Folder);
                if (!Directory.Exists(dir)) return;
                foreach (string f in Directory.GetFiles(dir, "*.tmp", SearchOption.AllDirectories)) Delete(f);
                bool any = false;
                foreach (string f in Directory.GetFiles(dir, "*.jpg"))
                {
                    string id = Path.GetFileNameWithoutExtension(f);
                    if (_data.Photos.Exists(p => p.Id == id)) continue;
                    if (id.Length < 17 || !DateTime.TryParseExact(id.Substring(0, 17), "yyyyMMddHHmmssfff", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTime at)) continue;
                    var found = new AlbumPhoto { Id = id, File = Folder + "/" + id + ".jpg", AtUtc = at };
                    PetData pet = _pets.Current;
                    if (pet != null && at >= pet.BornAtUtc)
                    {
                        found.PetId = pet.Id;
                        found.PetName = pet.Name;
                        found.AgeDays = pet.AgeDays(at);
                    }
                    found.Bytes = SizeOf(found);
                    _data.Photos.Add(found);
                    any = true;
                }
                if (any) Save();
            }
            catch (Exception e)
            {
                _log?.Warn("[PawAI] Soát thư mục album lỗi: " + e.Message);
            }
        }

        private long SizeOf(AlbumPhoto p)
        {
            try
            {
                string f = PathOf(p);
                return f != null && File.Exists(f) ? new FileInfo(f).Length : 0L;
            }
            catch (Exception)
            {
                return 0L;
            }
        }

        private bool Delete(string file)
        {
            try
            {
                if (File.Exists(file)) File.Delete(file);
                return true;
            }
            catch (Exception e)
            {
                _log?.Warn("[PawAI] Không xoá được ảnh album: " + e.Message);
                return false;
            }
        }

        private void Save()
        {
            try { _save.Save(SaveKey, _data); }
            catch (Exception e) { _log?.Warn("[PawAI] Không ghi được sổ album: " + e.Message); }   // máy hết chỗ: game vẫn chạy, ảnh đã ghi thì lần sau Adopt nhận lại
        }
    }

    /// <summary>Chữ trong album: ngày giờ, tuổi bé, ghi chú.</summary>
    public static class AlbumText
    {
        public static string Day(DateTime utc) => utc.ToLocalTime().ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        public static string Clock(DateTime utc) => utc.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);

        /// <summary>"3 ngày tuổi", "5 giờ tuổi" (ngày đầu), "mới chào đời" (giờ đầu); chưa có bé thì "đang ấp trứng".</summary>
        public static string Age(AlbumPhoto p)
        {
            if (p.PetId == null) return "đang ấp trứng";
            if (p.AgeDays < 0.0) return "không rõ tuổi";
            if (p.AgeDays >= 1.0) return ((int)Math.Floor(p.AgeDays)).ToString(CultureInfo.InvariantCulture) + " ngày tuổi";
            int hours = (int)Math.Floor(p.AgeDays * 24.0 + 1e-6);
            return hours < 1 ? "mới chào đời" : hours + " giờ tuổi";
        }

        /// <summary>Dung lượng ("61 MB", "0,4 MB").</summary>
        public static string Size(long bytes)
        {
            double mb = bytes / 1048576.0;
            return (mb >= 10.0 ? mb.ToString("0", CultureInfo.InvariantCulture) : mb.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',')) + " MB";
        }

        /// <summary>Ghi chú: gộp khoảng trắng + xuống dòng, cắt vừa <see cref="AlbumService.NoteChars"/>; rỗng = null (bỏ ghi chú).</summary>
        public static string CleanNote(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            string s = string.Join(" ", text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
            if (s.Length <= AlbumService.NoteChars) return s;
            int cut = AlbumService.NoteChars;
            if (char.IsHighSurrogate(s[cut - 1])) cut--;   // đừng cắt đôi 1 emoji
            return s.Substring(0, cut).TrimEnd();
        }
    }
}
