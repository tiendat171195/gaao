using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Economy;
using PawAI.Garden;
using PawAI.Online;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Nút "Xóa hết, chơi lại từ đầu" của bảng DEV (26/12). Tính năng nào thêm chỗ lưu mới mà nút không với tới thì
    /// <see cref="No_code_saves_where_the_reset_cannot_reach"/> báo lỗi: hãy lưu vào persistentDataPath hoặc PlayerPrefs.
    /// </summary>
    public sealed class FreshStartTests
    {
        private static readonly DateTime Start = new DateTime(2026, 12, 26, 3, 0, 0, DateTimeKind.Utc);
        private string _root;

        [SetUp]
        public void MakeRoot() => Directory.CreateDirectory(_root = Path.Combine(Path.GetTempPath(), "pawai_reset_" + Guid.NewGuid().ToString("N")));

        [TearDown]
        public void Drop() => Directory.Delete(_root, true);

        private JsonFileSaveService Saves(string root) => new JsonFileSaveService(Path.Combine(root, "save"), new NewtonsoftSerializer());

        private PetService Boot(string root, out EventBus bus, ulong seed = 7)
        {
            bus = new EventBus();
            var pets = new PetService(new ManualTimeProvider(Start), new SeededRandom(seed), Saves(root), bus, GameConfig.CreateDefault());
            pets.LoadOrCreate("Kem", offerChoice: true);
            return pets;
        }

        private void Put(string path, string text = "x")
        {
            string full = Path.Combine(_root, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllText(full, text);
        }

        [Test]
        public void After_the_reset_the_game_is_exactly_a_new_install()
        {
            // chơi thật một lúc: chọn bé, có Coin, Ngọc, cài đặt, tài khoản, đơn thử, ảnh
            PetService pets = Boot(_root, out EventBus bus, 99);
            pets.ChooseFromLitter(1);
            var cfg = GameConfig.CreateDefault();
            new EconomyService(pets, new NoAdService(), new ManualTimeProvider(Start), bus, cfg).Add(5000, "test");
            pets.Gems.Gems = 320;
            pets.Save();
            JsonFileSaveService save = Saves(_root);
            new SettingsService(save, bus).SetNotifications(false);
            save.Save(OnlineService.AccountKey, new AccountData { PlayerId = "p1", Token = "t1", ServerUrlOverride = "http://192.168.1.10:5080" });
            new TestStore(save).Buy(StoreProducts.All[0].Id, "");
            save.Save("tinh_nang_moi_chua_ai_biet", new AccountData());
            foreach (string p in new[] { "album/a.jpg", "album/nho/a.jpg", "photos/x/1.png", "walks/x/1.jpg", "thu_muc_moi/sau/2.bin", "file_moi.json" }) Put(p);
            foreach (string p in new[] { "models/qwen.gguf", "models/qwen.gguf.part", "Unity/abc/iap.json", "il2cpp/meta.dat" }) Put(p, "giữ");

            FreshStart.Request(_root, "http://192.168.1.10:5080");
            pets.Save();   // app ghi thêm lúc đang tắt: vẫn bị xóa ở lần mở sau
            int prefs = 0;
            Assert.That(FreshStart.Run(_root, () => prefs++, out string server, out List<string> left));
            Assert.That(left, Is.Empty);
            Assert.That(prefs, Is.EqualTo(1), "PlayerPrefs cũng phải xóa");
            Assert.That(server, Is.EqualTo("http://192.168.1.10:5080"));
            Assert.That(Directory.GetFileSystemEntries(_root).Select(Path.GetFileName), Is.EquivalentTo(new[] { "models", "Unity", "il2cpp" }));
            Assert.That(File.ReadAllText(Path.Combine(_root, "models", "qwen.gguf")), Is.EqualTo("giữ"));

            // mở lại: từng chữ trong file game giống hệt máy chưa từng cài
            string other = Path.Combine(_root, "may_moi");
            PetService again = Boot(_root, out _), brandNew = Boot(other, out _);
            Assert.That(again.IsChoosing, "vào lại màn chọn mèo");
            again.Save();
            brandNew.Save();
            string Text(string root) => Regex.Replace(File.ReadAllText(Path.Combine(root, "save", PetService.SaveKey + ".json")), "[0-9a-f]{32}|[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}", "ID");
            Assert.That(Text(_root), Is.EqualTo(Text(other)));
            Assert.That(OnlineService.LoadAccount(Saves(_root)).Token, Is.Null, "tài khoản máy chủ cũng tạo mới");
        }

        [Test]
        public void Nothing_is_erased_unless_asked_and_only_once()
        {
            Put("save/game.json");
            Assert.That(FreshStart.Run(_root, () => Assert.Fail("không được xóa"), out _, out _), Is.False);
            Assert.That(File.Exists(Path.Combine(_root, "save", "game.json")));
            FreshStart.Request(_root);
            Assert.That(FreshStart.Pending(_root));
            Assert.That(FreshStart.Run(_root, null, out string server, out _));
            Assert.That(server, Is.Null);
            Put("save/game.json");
            Assert.That(FreshStart.Run(_root, null, out _, out _), Is.False, "chơi lại rồi thì lần mở sau không xóa nữa");
            Assert.That(File.Exists(Path.Combine(_root, "save", "game.json")));
        }

        /// <summary>Quét mã nguồn: chỗ lưu nằm ngoài persistentDataPath / PlayerPrefs, hoặc nằm trong thư mục được giữ lại, là chỗ nút xóa hết bỏ sót.</summary>
        [Test]
        public void No_code_saves_where_the_reset_cannot_reach()
        {
            string assets = Path.GetFullPath(Path.Combine(AudioTests.ResourcesFolder(), "..", ".."));
            var outside = new Regex(@"temporaryCachePath|Application\.dataPath|consoleLogPath|SpecialFolder|GetTempPath|GetTempFileName|IsolatedStorage|EditorPrefs|KeyStore|Keychain|SecItemAdd|" +
                                    @"NSUserDefaults|SharedPreferences|getFilesDir|getExternalFilesDir|getCacheDir|openFileOutput|getExternalStoragePublicDirectory|SQLiteDatabase|FileSystem\.persistent");
            var root = new Regex("persistentDataPath");
            var kept = new Regex("SaveLayout\\.|\"(" + string.Join("|", FreshStart.Keep.Select(Regex.Escape)) + ")[\"/]");
            // được phép: lưu ảnh ra thư viện của máy (nút xóa hết cố ý không đụng), thư mục bộ não AI
            var allowed = new HashSet<string> { "PhotoGallery.cs|outside", "MindHost.cs|kept" };
            var bad = new List<string>();
            int seen = 0;
            foreach (string dir in new[] { Path.Combine(assets, "PawAI", "Scripts"), Path.Combine(assets, "Plugins") })
                foreach (string f in Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories).Where(p => Regex.IsMatch(p, @"\.(cs|java|kt|mm|m|swift)$")))
                {
                    string name = Path.GetFileName(f);
                    if (name == "FreshStart.cs") continue;
                    int n = 0;
                    foreach (string raw in File.ReadLines(f))
                    {
                        n++;
                        string line = Regex.Replace(raw, @"//.*$", "");
                        bool at = root.IsMatch(line);
                        if (at) seen++;
                        if (outside.IsMatch(line) && !allowed.Contains(name + "|outside")) bad.Add(name + ":" + n + " lưu ngoài thư mục game: " + raw.Trim());
                        if (at && kept.IsMatch(line) && !allowed.Contains(name + "|kept")) bad.Add(name + ":" + n + " lưu vào thư mục được giữ lại: " + raw.Trim());
                    }
                }
            Assert.That(seen, Is.GreaterThan(4), "quét đúng chỗ");
            Assert.That(bad, Is.Empty, string.Join("\n", bad));
        }

        [Test]
        public void Kept_list_stays_short_and_known() =>
            Assert.That(FreshStart.Keep, Is.EquivalentTo(new[] { "models", "Unity", "il2cpp", "Player.log", "Player-prev.log" }), "thêm vào danh sách giữ là dữ liệu đó sống qua nút xóa hết");
    }
}
