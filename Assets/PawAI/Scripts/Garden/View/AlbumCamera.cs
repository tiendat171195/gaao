using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Cất ảnh vào album (GDD G83), sống suốt game nên đang đổi màn vẫn ghi xong ảnh:
    ///  * Người chơi chụp màn hình (<see cref="ScreenshotSignal"/>): chụp lại nguyên khung hình đang hiện, kể cả nút và chữ. Android 14 trở lên + iOS: cất luôn.
    ///    Android 13 trở xuống: không chắc là ảnh chụp màn hình nên hỏi bằng 1 dải nhỏ; đang đánh nhau thì đợi xong mới hỏi.
    ///  * Nút máy ảnh lúc đi dạo: màn đi dạo đưa điểm ảnh sang <see cref="Keep"/>.
    /// Thu nhỏ + nén + ghi file đều ở luồng phụ. Ảnh album: JPG, cạnh ngắn tối đa 1080 (khoảng 0,3 đến 0,8 MB); ảnh nhỏ cho trang album cạnh ngắn 360.
    /// </summary>
    public sealed class AlbumCamera : MonoBehaviour
    {
        public const int ShortSide = 1080, LongSide = 2400, Quality = 86;
        private const int ThumbShort = 360, ThumbLong = 800, ThumbQuality = 80, GalleryQuality = 92;

        /// <summary>Chờ hỏi tối đa bấy nhiêu tấm (thư viện ảnh của máy đời cũ báo dồn dập thì không ghi mãi).</summary>
        private const int MaxPending = 5;

        public static AlbumCamera Instance { get; private set; }

        private AlbumService _album;
        private Func<bool> _canAsk;
        private bool _shooting, _asking;
        private readonly List<AlbumPhoto> _pending = new List<AlbumPhoto>();

        /// <summary>canAsk = lúc này hiện được dải hỏi (không ở giữa trận).</summary>
        public static AlbumCamera Create(GameObject host, AlbumService album, Func<bool> canAsk)
        {
            var c = host.AddComponent<AlbumCamera>();
            c._album = album;
            c._canAsk = canAsk;
            Instance = c;
            ScreenshotSignal.Start();
            return c;
        }

        /// <summary>
        /// Ghi 1 tấm từ điểm ảnh RGB24 thô (dòng dưới trước, như Texture2D). commit = vào album ngay; false = chỉ ghi file tạm.
        /// gallery = nén thêm bản nét nguyên cỡ để lưu ra ngoài. done(đã cất, bản nét hoặc null) gọi ở luồng chính.
        /// </summary>
        public void Keep(byte[] rgb, int w, int h, AlbumPhoto draft, bool commit, bool gallery, Action<bool, byte[]> done) =>
            StartCoroutine(Write(rgb, w, h, draft, commit, gallery, done));

        private IEnumerator Write(byte[] rgb, int w, int h, AlbumPhoto draft, bool commit, bool gallery, Action<bool, byte[]> done)
        {
            string file = _album.TempOf(draft), small = _album.TempThumbOf(draft);
            byte[] full = null;
            Task job = Task.Run(() =>
            {
                if (gallery) full = Jpg(rgb, w, h, GalleryQuality);   // nén trước: album hỏng vì máy hết chỗ thì vẫn còn bản này
                PixelShrink.Fit(w, h, ShortSide, LongSide, out int aw, out int ah);
                byte[] mid = PixelShrink.Rgb(rgb, w, h, aw, ah);
                File.WriteAllBytes(file, Jpg(mid, aw, ah, Quality));
                PixelShrink.Fit(aw, ah, ThumbShort, ThumbLong, out int tw, out int th);
                File.WriteAllBytes(small, Jpg(PixelShrink.Rgb(mid, aw, ah, tw, th), tw, th, ThumbQuality));
            });
            while (!job.IsCompleted) yield return null;
            bool ok = !job.IsFaulted;
            if (!ok)
            {
                Debug.LogWarning("[PawAI] Ghi ảnh album lỗi: " + job.Exception?.GetBaseException().Message);
                _album.Discard(draft);
            }
            else if (commit) ok = _album.Commit(draft);
            done?.Invoke(ok, full);
        }

        private static byte[] Jpg(byte[] rgb, int w, int h, int quality) =>
            ImageConversion.EncodeArrayToJPG(rgb, GraphicsFormat.R8G8B8_SRGB, (uint)w, (uint)h, 0u, quality);

        // ------------------------------------------------------------------ chụp màn hình

        private void Update()
        {
            ShotSignal s = ScreenshotSignal.Take();
            if (s != ShotSignal.None && !_shooting) StartCoroutine(Shoot(s == ShotSignal.Sure));
            if (_pending.Count > 0 && !_asking && (_canAsk == null || _canAsk())) Ask();
        }

        private IEnumerator Shoot(bool sure)
        {
            _shooting = true;
            AlbumPhoto draft = null;
            byte[] rgb = null;
            int w = 0, h = 0;
            yield return new WaitForEndOfFrame();   // khung hình đã vẽ xong cả giao diện
            try
            {
                w = Screen.width;
                h = Screen.height;
                draft = _album.Draft(AlbumSource.Screenshot);
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                rgb = tex.GetRawTextureData();
                Destroy(tex);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawAI] Chụp khung hình cho album lỗi: " + e.Message);
            }
            _shooting = false;
            if (rgb == null || rgb.Length == 0)
            {
                GardenUi.Toast("Chưa cất được ảnh vào album");
                yield break;
            }
            Keep(rgb, w, h, draft, sure, false, (ok, _) =>
            {
                if (!ok) GardenUi.Toast("Chưa cất được ảnh, máy còn chỗ trống không?", 3f);
                else if (sure) GardenUi.Toast("Đã cất ảnh vào album");
                else
                {
                    _pending.Add(draft);
                    while (_pending.Count > MaxPending)
                    {
                        _album.Discard(_pending[0]);
                        _pending.RemoveAt(0);
                    }
                }
            });
        }

        private void Ask()
        {
            _asking = true;
            var shots = new List<AlbumPhoto>(_pending);
            _pending.Clear();
            GardenUi.AskKeepShot(shots.Count, keep =>
            {
                _asking = false;
                int kept = 0;
                foreach (AlbumPhoto p in shots)
                    if (!keep) _album.Discard(p);
                    else if (_album.Commit(p)) kept++;
                if (keep) GardenUi.Toast(kept > 0 ? "Đã cất ảnh vào album" : "Chưa cất được ảnh, máy còn chỗ trống không?");
            });
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) ScreenshotSignal.Stop();
            else ScreenshotSignal.Start();
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            ScreenshotSignal.Stop();
        }

        // ------------------------------------------------------------------ đọc ảnh

        /// <summary>Đọc file ảnh thành texture cho giao diện album (người gọi tự Destroy). null nếu thiếu / hỏng.</summary>
        public static Texture2D Load(string file)
        {
            if (file == null || !File.Exists(file)) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (tex.LoadImage(File.ReadAllBytes(file), true))   // true: thả bản trong RAM, chỉ giữ ở GPU
            {
                tex.wrapMode = TextureWrapMode.Clamp;
                return tex;
            }
            Destroy(tex);
            return null;
        }
    }
}
