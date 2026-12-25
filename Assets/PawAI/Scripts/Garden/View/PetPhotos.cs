using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Ảnh mốc lớn của bé lưu trên máy (Phase 15.4): persistentDataPath/photos/&lt;mã bé&gt;/&lt;thời gian&gt;_&lt;nhãn&gt;.png.
    /// 25/12: các ảnh này nằm trong album ảnh (<see cref="AlbumService"/>) nên không tự xoá ảnh cũ nữa. Bé mất: ảnh còn lại cho bia mộ + album.
    /// </summary>
    public static class PhotoStore
    {
        public const int Size = 640;

        /// <summary>Thư mục trong dữ liệu của game (mỗi bé 1 thư mục con).</summary>
        public const string Folder = "photos";

        public static string Root => Path.Combine(Application.persistentDataPath, Folder);

        public static string Dir(string petId) => Path.Combine(Root, Safe(petId));

        /// <summary>Ảnh của 1 bé, cũ trước mới sau.</summary>
        public static List<string> Files(string petId)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(petId)) return list;
            try
            {
                string dir = Dir(petId);
                if (Directory.Exists(dir)) list.AddRange(Directory.GetFiles(dir, "*.png"));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawAI] Không đọc được ảnh của bé: " + e.Message);
            }
            list.Sort(StringComparer.Ordinal);   // tên file bắt đầu bằng thời gian chụp
            return list;
        }

        public static int Count(string petId) => Files(petId).Count;

        /// <summary>Bé này đã từng có ảnh chưa (kể cả người chơi đã xoá hết trong album: không tự chụp lại "ảnh đầu tiên").</summary>
        public static bool Had(string petId) => !string.IsNullOrEmpty(petId) && Directory.Exists(Dir(petId));

        /// <summary>Lưu ảnh, trả đường dẫn tính từ thư mục dữ liệu của game (để ghi vào album); null nếu lỗi.</summary>
        public static string Save(string petId, string tag, byte[] png)
        {
            if (string.IsNullOrEmpty(petId) || png == null || png.Length == 0) return null;
            try
            {
                string dir = Dir(petId);
                Directory.CreateDirectory(dir);
                string name = DateTime.UtcNow.ToString("yyyyMMddHHmmss", System.Globalization.CultureInfo.InvariantCulture) + "_" + Safe(tag) + ".png";
                File.WriteAllBytes(Path.Combine(dir, name), png);
                return Folder + "/" + Safe(petId) + "/" + name;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawAI] Không lưu được ảnh của bé: " + e.Message);
                return null;
            }
        }

        /// <summary>Nhãn trong tên file ("20261129101500_len-3.png" → "len-3").</summary>
        public static string TagOf(string file)
        {
            string name = Path.GetFileNameWithoutExtension(file ?? "");
            int i = name.IndexOf('_');
            return i >= 0 ? name.Substring(i + 1) : "";
        }

        /// <summary>Đọc ảnh thành texture (người gọi tự Destroy khi thôi dùng). null nếu hỏng.</summary>
        public static Texture2D Load(string file)
        {
            try
            {
                var tex = new Texture2D(2, 2);
                if (tex.LoadImage(File.ReadAllBytes(file))) return tex;
                UnityEngine.Object.Destroy(tex);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawAI] Ảnh hỏng: " + e.Message);
            }
            return null;
        }

        private static string Safe(string s)
        {
            if (string.IsNullOrEmpty(s)) return "x";
            var chars = s.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
                if (!char.IsLetterOrDigit(chars[i]) && chars[i] != '-') chars[i] = '-';
            return new string(chars);
        }
    }

    /// <summary>
    /// Thợ chụp ảnh trong vườn (Phase 15.4): tới lúc đáng nhớ (PhotoMoments) mà bé thức + rảnh + bạn đang ở vườn thì bé đứng lại nhìn bạn,
    /// 1 camera phụ chụp chân dung bé vào ảnh vuông (không đụng màn hình). Bia mộ của bé mất từ trước (chưa có ảnh): dựng hình bé
    /// theo DNA ở chỗ khuất rồi chụp 1 ảnh chân dung.
    /// </summary>
    public sealed class PetPhotoBooth : MonoBehaviour
    {
        private static readonly Vector3 Studio = new Vector3(600f, 0f, 600f);   // xa vườn + xa sân đấu (300, 0, 0)
        private static readonly Color Backdrop = new Color(0.86f, 0.93f, 0.97f);

        private PetService _pets;
        private PhotoMoments _moments;
        private Func<PetController> _pet;
        private MemorialView _memorial;
        private EvolutionConfig _evoCfg;
        private AlbumService _album;
        private bool _busy;
        private float _checkIn = 4f;
        private readonly Queue<MemorialEntry> _portraits = new Queue<MemorialEntry>();

        /// <summary>Đang ở màn đấu / săn quái / đi dạo: không chụp.</summary>
        public bool Paused { get; set; }

        public static PetPhotoBooth Create(Transform parent, PetService pets, PhotoMoments moments, Func<PetController> pet, MemorialView memorial,
                                           EvolutionConfig evoCfg, AlbumService album = null)
        {
            var go = new GameObject("PhotoBooth");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<PetPhotoBooth>();
            b._pets = pets;
            b._moments = moments;
            b._pet = pet;
            b._memorial = memorial;
            b._evoCfg = evoCfg;
            b._album = album;
            if (pets.HasPet) moments?.EnsureFirst(PhotoStore.Had(pets.Current.Id) ? 1 : 0);
            foreach (MemorialEntry e in pets.Memorials)
                if (e != null && PhotoStore.Count(e.PetId) == 0) b._portraits.Enqueue(e);
            return b;
        }

        /// <summary>Bia mới (bé vừa mất): chưa có ảnh thì chụp chân dung theo DNA.</summary>
        public void AddMemorial(MemorialEntry e)
        {
            if (e != null && PhotoStore.Count(e.PetId) == 0) _portraits.Enqueue(e);
        }

        private void Update()
        {
            if (_busy || Paused || (_checkIn -= Time.unscaledDeltaTime) > 0f) return;
            _checkIn = 1.5f;
            if (GardenUi.IsOpen) return;
            if (_portraits.Count > 0)
            {
                StartCoroutine(Portrait(_portraits.Dequeue()));
                return;
            }
            PhotoMoment m = _moments?.Peek();
            PetController pet = _pet?.Invoke();
            if (m == null || pet == null || !_pets.HasPet || _pets.Current.IsSleeping || !pet.IsFree) return;
            StartCoroutine(Shoot(m, pet));
        }

        /// <summary>Chụp bé đang sống: bé đứng lại nhìn bạn, camera phụ đứng giữa bé và camera vườn.</summary>
        private IEnumerator Shoot(PhotoMoment m, PetController pet)
        {
            _busy = true;
            if (!pet.Attend(2.5f))
            {
                _busy = false;
                yield break;
            }
            yield return new WaitForSeconds(0.7f);   // chờ bé quay đầu nhìn
            Camera main = Camera.main;
            if (pet == null || main == null || Paused)
            {
                _busy = false;
                yield break;
            }
            Vector3 toCam = main.transform.position - pet.transform.position;
            toCam.y = 0f;
            byte[] png = null;
            yield return Capture(pet.transform, toCam, bytes => png = bytes);
            if (png != null)
            {
                string file = PhotoStore.Save(m.PetId, m.Tag, png);
                if (file != null) _album?.AddFile(AlbumSource.Milestone, file, m.Caption);
                Debug.Log("[PawAI] Đã chụp ảnh bé: " + m.Caption);
            }
            _moments.Done(m);
            _busy = false;
        }

        /// <summary>Chân dung bé đã mất: dựng hình theo DNA + dáng lúc mất ở chỗ khuất, chụp, rồi bỏ.</summary>
        private IEnumerator Portrait(MemorialEntry e)
        {
            _busy = true;
            var host = new GameObject("PortraitPet");
            host.transform.position = Studio;
            IPetAvatar avatar = null;
            try
            {
                avatar = PetAvatarFactory.Create(host, e.Dna, PetController.UsePlaceholder);
                avatar.SetGrowth(EvolutionRules.LookOf(e.Stage, e.Form, _evoCfg));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[PawAI] Không dựng được chân dung " + e.Name + ": " + ex.Message);
            }
            yield return null;   // chờ hình dựng xong 1 khung
            Vector3 dir = new Vector3(0.35f, 0f, 1f);   // nhìn chếch cho rõ dáng
            host.transform.rotation = Quaternion.LookRotation(dir);
            avatar?.LookAt(Studio + dir * 3f + Vector3.up * 0.4f);
            byte[] png = null;
            if (avatar != null) yield return Capture(host.transform, dir, bytes => png = bytes);
            Destroy(host);
            if (png != null)
            {
                PhotoStore.Save(e.PetId, "chan-dung", png);
                _memorial?.Refresh(e.PetId);
            }
            _busy = false;
        }

        /// <summary>1 camera phụ nhìn khung bé (theo khung bao các phần hình của bé), vẽ vào ảnh rồi đọc ra PNG. Không đụng màn hình.</summary>
        private static IEnumerator Capture(Transform subject, Vector3 viewDir, Action<byte[]> done)
        {
            Bounds b = BoundsOf(subject);
            Vector3 dir = viewDir.sqrMagnitude > 0.001f ? viewDir.normalized : Vector3.forward;
            dir = (dir + Vector3.up * 0.3f).normalized;   // hơi cao hơn đầu bé một chút
            const float fov = 30f;
            float radius = Mathf.Max(0.25f, b.extents.magnitude);
            float distance = radius / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * 1.15f;
            var go = new GameObject("PhotoCamera");
            var cam = go.AddComponent<Camera>();
            var rt = new RenderTexture(PhotoStore.Size, PhotoStore.Size, 24);
            cam.targetTexture = rt;   // đặt ngay: camera này không bao giờ vẽ ra màn hình
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Backdrop;
            go.transform.position = b.center + dir * distance;
            go.transform.rotation = Quaternion.LookRotation(b.center - go.transform.position);
            yield return null;
            yield return new WaitForEndOfFrame();   // camera đã vẽ xong khung này
            byte[] png = null;
            RenderTexture prev = RenderTexture.active;
            try
            {
                RenderTexture.active = rt;
                var tex = new Texture2D(PhotoStore.Size, PhotoStore.Size, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, PhotoStore.Size, PhotoStore.Size), 0, 0);
                tex.Apply();
                png = tex.EncodeToPNG();
                Destroy(tex);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawAI] Chụp ảnh bé lỗi: " + e.Message);
            }
            finally
            {
                RenderTexture.active = prev;
                cam.targetTexture = null;
                rt.Release();
                Destroy(rt);
                Destroy(go);
            }
            done(png);
        }

        private static Bounds BoundsOf(Transform t)
        {
            Renderer[] rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(t.position + Vector3.up * 0.4f, Vector3.one * 0.6f);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }
    }
}
