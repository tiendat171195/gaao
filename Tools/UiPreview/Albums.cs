using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Garden.View;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.UI;

namespace UiPreview
{
    /// <summary>
    /// Album ảnh nuôi bé (GDD G83) dựng bằng AlbumService thật trên thư mục tạm. Ảnh mẫu: biến ALBUM_PHOTOS = thư mục có các file .png (theo thứ tự tên); không có thì hiện dấu chân.
    /// </summary>
    public static partial class Program
    {
        /// <summary>Album mẫu: bé Bơ (đã mất) 2 tấm, bé Mochi `mochi` tấm. Người gọi xoá thư mục `root` khi xong.</summary>
        internal static AlbumService SampleAlbum(string root, int mochi, bool twoPets, out PetService pets)
        {
            string[] samples = Environment.GetEnvironmentVariable("ALBUM_PHOTOS") is string dir && Directory.Exists(dir) ? Directory.GetFiles(dir, "*.png").OrderBy(f => f, StringComparer.Ordinal).ToArray() : Array.Empty<string>();
            var time = new ManualTimeProvider(new DateTime(2026, 12, 4, 1, 12, 0, DateTimeKind.Utc));
            var bus = new EventBus();
            pets = new PetService(time, new SeededRandom(3), new InMemorySaveService(new NewtonsoftSerializer()), bus, GameConfig.CreateDefault());
            pets.LoadOrCreate(twoPets ? "Bơ" : "Mochi");
            var health = new HealthService(pets, time, GameConfig.CreateDefault());
            var album = new AlbumService(root, new InMemorySaveService(new NewtonsoftSerializer()), pets, time);
            int n = 0;
            AlbumPhoto Shoot(AlbumSource source, string title = null)
            {
                AlbumPhoto p = album.Draft(source, title);
                if (samples.Length > 0) File.Copy(samples[n++ % samples.Length], album.TempOf(p));
                else File.WriteAllBytes(album.TempOf(p), new byte[380000]);
                album.Commit(p);
                return p;
            }
            if (twoPets)
            {
                time.Advance(TimeSpan.FromDays(2.2));
                Shoot(AlbumSource.Screenshot);
                Shoot(AlbumSource.Walk);
                pets.SetNeglectForDebug(2000);
                time.Advance(TimeSpan.FromMinutes(1));
                pets.Tick();
                pets.MakeEggReadyForDebug();
                pets.HatchEgg("Mochi");
            }
            string[] notes = { null, "Lần đầu Mochi tự ra hồ, đứng nhìn đàn cá cả buổi không chịu về", null, null, "Trời mưa mà vẫn đòi đi dạo", null };
            for (int i = 0; i < mochi; i++)
            {
                time.Advance(TimeSpan.FromHours(i == 0 ? 3 : 31.4));
                AlbumPhoto p = Shoot(i == 0 ? AlbumSource.Milestone : i % 2 == 0 ? AlbumSource.Screenshot : AlbumSource.Walk, i == 0 ? "Ngày chào đời" : null);
                if (i % 2 == 1) album.AddPostcard(new WalkPostcard { Hour = 16, Moment = 0, Keepsake = i % 3, Caption = i == mochi - 1 || i == 1 ? "Suối hôm nay hát nhỏ xíu, mình nghe hết luôn." : null }, "walks/x", p.Id);
                if (notes[i % notes.Length] != null) album.SetNote(p.Id, notes[i % notes.Length]);
            }
            return album;
        }

        private static void AlbumHuds()
        {
            Album("album_trang", 6, false, (a, h) => GardenUi.ShowAlbumBook(a, UiDump.LoadFile));
            Album("album_nhieube", 6, true, (a, h) => GardenUi.ShowAlbumBook(a, UiDump.LoadFile));
            Album("album_tam", 6, false, (a, h) => GardenUi.ShowAlbumBook(a, UiDump.LoadFile, a.Photos().First(p => p.Note != null && p.PetWords != null).Id));
            Album("album_xoa", 6, false, (a, h) =>
            {
                GardenUi.ShowAlbumBook(a, UiDump.LoadFile, a.Photos()[2].Id);
                UiDump.Run(0.6f);
                UiTap.TapText("Xóa ảnh");
            });
            Album("album_hoantac", 6, false, (a, h) =>
            {
                GardenUi.ShowAlbumBook(a, UiDump.LoadFile, a.Photos()[2].Id);
                UiDump.Run(0.6f);
                UiTap.TapText("Xóa ảnh");
                UiTap.TapText("Xóa thật");
            });
            Album("album_note", 6, false, (a, h) =>
            {
                GardenUi.ShowAlbumBook(a, UiDump.LoadFile, a.Photos().First(p => p.Note != null).Id);
                UiDump.Run(0.6f);
                UiTap.TapText("Sửa ghi chú");
                // Unity tự ẩn dòng gợi ý khi ô đã có chữ, bản giả lập thì không
                foreach (InputField f in UnityEngine.Object.FindObjectsByType<InputField>(FindObjectsSortMode.None))
                    if (!string.IsNullOrEmpty(f.text)) f.placeholder.gameObject.SetActive(false);
            });
            Album("album_trong", 0, false, (a, h) => GardenUi.ShowAlbumBook(a, UiDump.LoadFile));
            Album("album_hoi", 1, false, (a, h) => GardenUi.AskKeepShot(1, k => { }));
            Album("album_toast", 1, false, (a, h) => GardenUi.Toast("Đã cất ảnh vào album", 9f));
        }

        private static void Album(string name, int photos, bool twoPets, Action<AlbumService, GardenHud> act)
        {
            if (!Want(name)) return;
            string root = Path.Combine(Path.GetTempPath(), "album_" + Guid.NewGuid().ToString("N"));
            try
            {
                AlbumService a = SampleAlbum(root, photos, twoPets, out _);
                Garden(name, h => act(a, h));
                GardenUi.Close();
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }
    }
}
