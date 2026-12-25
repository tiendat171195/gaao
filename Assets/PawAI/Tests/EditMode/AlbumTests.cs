using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Album ảnh nuôi bé (GDD G83): file thật trong thư mục tạm, để chắc không tấm nào mất ngoài ý người chơi và tấm đã xoá thì mất thật.</summary>
    public class AlbumTests
    {
        private string _root;
        private GardenFixture _f;
        private ISaveService _save;
        private AlbumService _album;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "pawai_album_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _f = new GardenFixture();
            _save = new JsonFileSaveService(Path.Combine(_root, "save"), new NewtonsoftSerializer());
            _album = Open();
        }

        [TearDown]
        public void TearDown() => Directory.Delete(_root, true);

        private AlbumService Open() => new AlbumService(_root, _save, _f.Pets, _f.Time);

        private AlbumPhoto Shoot(AlbumSource source = AlbumSource.Screenshot)
        {
            AlbumPhoto p = _album.Draft(source);
            File.WriteAllBytes(_album.TempOf(p), new byte[1000]);
            File.WriteAllBytes(_album.TempThumbOf(p), new byte[50]);
            Assert.IsTrue(_album.Commit(p));
            return p;
        }

        private string Touch(string file)
        {
            string path = Path.Combine(_root, file);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, new byte[10]);
            return path;
        }

        [Test]
        public void Shot_KeepsTimeAgeAndPet_SurvivesRestart()
        {
            _f.Time.Advance(TimeSpan.FromDays(3.5));
            AlbumPhoto p = Shoot();
            _album.SetNote(p.Id, "  Lần đầu\nra hồ  ");
            Assert.AreEqual("Lần đầu ra hồ", p.Note);

            _album = Open();
            AlbumPhoto q = _album.Photos().Single();
            Assert.AreEqual(p.Id, q.Id);
            Assert.AreEqual(_f.Time.UtcNow, q.AtUtc);
            Assert.AreEqual(_f.Pets.Current.Name, q.PetName);
            Assert.AreEqual(3.5, q.AgeDays, 0.01);
            Assert.AreEqual("3 ngày tuổi", AlbumText.Age(q));
            Assert.AreEqual("Lần đầu ra hồ", q.Note);
            Assert.IsTrue(File.Exists(_album.PathOf(q)));
            StringAssert.Contains("nho", _album.ThumbOf(q));
            Assert.AreEqual(1050, _album.TotalBytes);
        }

        [Test]
        public void ManyShots_NothingDroppedOnItsOwn_NewestFirst()
        {
            for (int i = 0; i < 150; i++)
            {
                Shoot();
                if (i % 3 == 0) _f.Time.Advance(TimeSpan.FromSeconds(1));   // chụp liền tay cùng 1 giây: không đè lên nhau
            }
            _album = Open();
            List<AlbumPhoto> all = _album.Photos();
            Assert.AreEqual(150, all.Count);
            Assert.AreEqual(150, all.Select(p => p.File).Distinct().Count());
            for (int i = 1; i < all.Count; i++) Assert.LessOrEqual(all[i].AtUtc, all[i - 1].AtUtc);
        }

        [Test]
        public void Remove_CanBeUndone_ThenPurgeDeletesTheFiles()
        {
            AlbumPhoto a = Shoot(), b = Shoot();
            string file = _album.PathOf(a), small = _album.ThumbOf(a);
            Assert.IsTrue(_album.Remove(a.Id));
            Assert.IsFalse(_album.Remove(a.Id), "đã bỏ rồi");
            Assert.AreEqual(b.Id, _album.Photos().Single().Id);
            Assert.IsTrue(File.Exists(file), "còn hoàn tác được thì file còn");
            _album.Restore(a.Id);
            Assert.AreEqual(2, _album.Photos().Count);

            _album.Remove(a.Id);
            _album = Open();   // tắt app lúc chưa hết giờ hoàn tác: lần mở sau xoá hẳn, không sống lại
            Assert.IsFalse(File.Exists(file));
            Assert.IsFalse(File.Exists(small));
            Assert.AreEqual(b.Id, _album.Photos().Single().Id);
            Assert.AreEqual(b.Id, Open().Photos().Single().Id);
        }

        [Test]
        public void PetDies_PhotosStay_NewPetGetsItsOwn()
        {
            AlbumPhoto old = Shoot();
            string first = _f.Pets.Current.Id, name = _f.Pets.Current.Name;
            Lose();
            Assert.IsFalse(_f.Pets.HasPet);
            AlbumPhoto egg = Shoot();
            Assert.AreEqual("đang ấp trứng", AlbumText.Age(egg));
            _f.Time.Advance(TimeSpan.FromHours(30));
            Assert.IsTrue(_f.Pets.HatchEgg("Bơ") != null);
            AlbumPhoto fresh = Shoot();

            _album = Open();
            Assert.AreEqual(3, _album.Photos().Count, "bé mất: ảnh của bé vẫn còn");
            Assert.AreEqual(old.Id, _album.Photos(first).Single().Id);
            Assert.AreEqual(name, _album.Photos(first).Single().PetName);
            Assert.AreEqual(fresh.Id, _album.Photos(_f.Pets.Current.Id).Single().Id);
            Assert.AreEqual(egg.Id, _album.Photos("").Single().Id);
            CollectionAssert.AreEqual(new[] { "Bơ", "Trứng", name }, _album.Pets().Select(p => p.Value).ToArray());
        }

        private void Lose()
        {
            _f.Pets.SetNeglectForDebug(2000);
            _f.Time.Advance(TimeSpan.FromMinutes(1));
            _f.Pets.Tick();
        }

        [Test]
        public void LostIndex_AdoptsTheFiles_DropsHalfWrittenOnes()
        {
            _f.Time.Advance(TimeSpan.FromDays(2));
            AlbumPhoto p = Shoot();
            AlbumPhoto half = _album.Draft(AlbumSource.Walk);
            File.WriteAllBytes(_album.TempOf(half), new byte[5]);
            _save.Delete(AlbumService.SaveKey);
            _album = Open();
            AlbumPhoto q = _album.Photos().Single();
            Assert.AreEqual(p.File, q.File);
            Assert.AreEqual(p.AtUtc, q.AtUtc);
            Assert.AreEqual(2.0, q.AgeDays, 0.01);
            Assert.IsEmpty(Directory.GetFiles(_root, "*.tmp", SearchOption.AllDirectories));
        }

        [Test]
        public void CommitWithoutFile_Refused_DiscardCleansUp()
        {
            Assert.IsFalse(_album.Commit(_album.Draft(AlbumSource.Screenshot)), "máy hết chỗ: không có tấm trống trong album");
            AlbumPhoto p = _album.Draft(AlbumSource.Screenshot);
            File.WriteAllBytes(_album.TempOf(p), new byte[5]);
            _album.Discard(p);
            Assert.IsFalse(File.Exists(_album.TempOf(p)));
            AlbumPhoto kept = Shoot();
            _album.Discard(kept);
            Assert.IsTrue(File.Exists(_album.PathOf(kept)), "tấm đã vào album thì Discard không đụng tới");
        }

        [Test]
        public void Postcard_GoesOnTheShotYouTook_OrBecomesAPage()
        {
            var card = new WalkPostcard { Day = "2026-12-25", Hour = 16, Moment = 0, Keepsake = 0, Nook = -1, Photo = "small.jpg" };
            AlbumPhoto shot = Shoot(AlbumSource.Walk);
            AlbumPhoto page = _album.AddPostcard(card, "walks/abc", shot.Id);
            Assert.AreSame(shot, page, "có bấm chụp: không thêm tấm trùng");
            Assert.AreEqual(1, _album.Photos().Count);
            StringAssert.Contains(WalkCatalog.KeepsakeName(0), page.Title);
            _album.SetPetWords(page, "Suối mát ghê");
            Assert.AreEqual("Suối mát ghê", Open().Photos().Single().PetWords);

            Touch("walks/abc/auto.jpg");
            AlbumPhoto auto = _album.AddPostcard(new WalkPostcard { Day = "2026-12-25", Hour = 17, Photo = "auto.jpg", Nook = 1 }, "walks/abc", null);
            Assert.AreEqual((int)AlbumSource.Postcard, auto.Source);
            Assert.IsTrue(File.Exists(_album.PathOf(auto)));
            Assert.AreEqual(auto.Id, _album.AtNook(_f.Pets.Current.Id, 1).Id);
            var keep = new HashSet<string>();
            _album.KeepIn("walks/abc", keep);
            CollectionAssert.AreEquivalent(new[] { "auto.jpg" }, keep, "dọn ảnh đi dạo phải chừa ảnh album đang dùng");
            Assert.IsNull(_album.AddPostcard(new WalkPostcard(), "walks/abc", null), "chuyến không ảnh, không kỷ vật: không thêm trang trống");
        }

        [Test]
        public void ImportOld_PostcardsAndMilestones_Once()
        {
            string id = _f.Pets.Current.Id;
            string at = _f.Time.UtcNow.AddHours(5).ToString("yyyyMMddHHmmss");
            Touch("photos/" + id + "/" + at + "_len-1.png");
            Touch("photos/" + id + "/" + at + "_chan-dung.png");
            Touch("photos/khong-ro-be-nao/" + at + "_no.png");
            Touch("walks/" + id + "/a.jpg");
            var cards = new List<WalkPostcard>
            {
                new WalkPostcard { Day = _f.Time.UtcNow.ToString("yyyy-MM-dd"), Hour = 9, Photo = "a.jpg", Caption = "Vui ghê" },
                new WalkPostcard { Day = _f.Time.UtcNow.ToString("yyyy-MM-dd"), Hour = 10, Keepsake = 1 }, new WalkPostcard { Day = "hỏng" }, null,
            };
            Assert.AreEqual(3, _album.ImportOld(cards, "walks/" + id, "photos"));
            Assert.AreEqual(0, _album.ImportOld(cards, "walks/" + id, "photos"));
            Assert.AreEqual(0, Open().ImportOld(cards, "walks/" + id, "photos"), "chỉ gom 1 lần");
            AlbumPhoto grown = _album.Photos().Single(p => p.Source == (int)AlbumSource.Milestone);
            Assert.AreEqual("Lên Child", grown.Title);
            Assert.AreEqual("Vui ghê", _album.Photos().Single(p => p.File != null && p.File.EndsWith("a.jpg")).PetWords);
        }

        [Test]
        public void File_CannotPointOutsideTheGameFolder()
        {
            foreach (string bad in new[] { "../x.jpg", "/etc/x.jpg", "C:/x.jpg", "a\\..\\x.jpg", "", null })
            {
                Assert.IsNull(_album.AddFile(AlbumSource.Milestone, bad, "x"), bad);
                Assert.IsNull(_album.PathOf(new AlbumPhoto { File = bad }), bad);
            }
        }

        [Test]
        public void Texts()
        {
            Assert.AreEqual("mới chào đời", AlbumText.Age(new AlbumPhoto { PetId = "a", AgeDays = 0.01 }));
            Assert.AreEqual("5 giờ tuổi", AlbumText.Age(new AlbumPhoto { PetId = "a", AgeDays = 5.0 / 24.0 }));
            Assert.AreEqual("1 ngày tuổi", AlbumText.Age(new AlbumPhoto { PetId = "a", AgeDays = 1.0 }));
            Assert.AreEqual("0,4 MB", AlbumText.Size(400 * 1024));
            Assert.AreEqual("61 MB", AlbumText.Size(61L * 1024 * 1024));
            Assert.IsNull(AlbumText.CleanNote(" \n "));
            Assert.AreEqual(AlbumService.NoteChars, AlbumText.CleanNote(new string('a', 500)).Length);
            string emoji = new string('a', AlbumService.NoteChars - 1) + "😀";
            Assert.IsFalse(char.IsHighSurrogate(AlbumText.CleanNote(emoji).Last()), "không cắt đôi emoji");
        }

        [Test]
        public void Shrink_KeepsRatioAndColours()
        {
            PixelShrink.Fit(1440, 3200, 1080, 2400, out int w, out int h);
            Assert.AreEqual(1080, w);
            Assert.AreEqual(2400, h);
            PixelShrink.Fit(1080, 2640, 1080, 2400, out w, out h);
            Assert.AreEqual(2400, h);
            Assert.AreEqual(982, w);
            PixelShrink.Fit(720, 1600, 1080, 2400, out w, out h);
            Assert.AreEqual(720, w, "không phóng to");

            const int W = 97, H = 61;
            var src = new byte[W * H * 3];
            for (int i = 0; i < W * H; i++)
            {
                src[i * 3] = 255;
                src[i * 3 + 1] = (byte)(i % W * 2);   // chuyển dần theo chiều ngang
                src[i * 3 + 2] = 7;
            }
            byte[] dst = PixelShrink.Rgb(src, W, H, 40, 25);
            Assert.AreEqual(40 * 25 * 3, dst.Length);
            for (int y = 0; y < 25; y++)
                for (int x = 0; x < 40; x++)
                {
                    int at = (y * 40 + x) * 3;
                    Assert.AreEqual(255, dst[at]);
                    Assert.AreEqual(((x + 0.5) * W / 40.0 - 0.5) * 2.0, dst[at + 1], 2.0);
                    Assert.AreEqual(7, dst[at + 2]);
                }
            Assert.AreSame(src, PixelShrink.Rgb(src, W, H, W, H));
        }

        [Test]
        public void GallerySetting_OnByDefault_AlsoForOldSaves_AndRemembered()
        {
            var bus = new EventBus();
            var s = new SettingsService(_save, bus);
            Assert.IsTrue(s.WalkPhotosToGallery);
            int told = 0;
            bus.Subscribe<SettingsChanged>(_ => told++);
            s.SetWalkPhotosToGallery(false);
            s.SetWalkPhotosToGallery(false);
            Assert.AreEqual(1, told);
            Assert.IsFalse(new SettingsService(_save, bus).WalkPhotosToGallery);
            Assert.IsTrue(Newtonsoft.Json.JsonConvert.DeserializeObject<GameSettingsData>("{\"SoundOn\":false}").WalkPhotosToGallery, "file lưu cũ");
        }
    }
}
