using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PawAI.Walk.View
{
    /// <summary>
    /// Ảnh đi dạo (mốc 6) lưu trên máy: persistentDataPath/walks/&lt;mã bé&gt;/&lt;thời gian&gt;.jpg, 640 × 480 (khung bưu thiếp nằm ngang).
    /// Mỗi chuyến giữ 1 ảnh (ảnh lên bưu thiếp). Album giữ 60 bưu thiếp: ảnh của bưu thiếp đã rơi khỏi album thì xoá (<see cref="Prune"/>).
    /// </summary>
    public static class WalkPhotoStore
    {
        public const int Width = 640, Height = 480;

        public static string Root => Path.Combine(Application.persistentDataPath, "walks");

        public static string Dir(string petId) => Path.Combine(Root, Safe(petId));

        /// <summary>Lưu ảnh, trả tên file (chỉ tên, không đường dẫn) để ghi vào bưu thiếp. null nếu lỗi.</summary>
        public static string Save(string petId, byte[] jpg)
        {
            if (string.IsNullOrEmpty(petId) || jpg == null || jpg.Length == 0) return null;
            try
            {
                string dir = Dir(petId);
                Directory.CreateDirectory(dir);
                string name = DateTime.UtcNow.ToString("yyyyMMddHHmmssfff", System.Globalization.CultureInfo.InvariantCulture) + ".jpg";
                File.WriteAllBytes(Path.Combine(dir, name), jpg);
                return name;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawAI] Không lưu được ảnh đi dạo: " + e.Message);
                return null;
            }
        }

        /// <summary>Đọc ảnh thành texture (người gọi tự Destroy). null nếu không có / hỏng.</summary>
        public static Texture2D Load(string petId, string name)
        {
            if (string.IsNullOrEmpty(petId) || !Plain(name)) return null;
            try
            {
                string file = Path.Combine(Dir(petId), name);
                if (!File.Exists(file)) return null;
                var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
                if (tex.LoadImage(File.ReadAllBytes(file)))
                {
                    tex.wrapMode = TextureWrapMode.Clamp;
                    return tex;
                }
                UnityEngine.Object.Destroy(tex);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawAI] Ảnh đi dạo hỏng: " + e.Message);
            }
            return null;
        }

        /// <summary>Xoá 1 ảnh (ảnh chụp trong chuyến bị thay bằng ảnh đẹp hơn / chuyến không ghi).</summary>
        public static void Delete(string petId, string name)
        {
            if (string.IsNullOrEmpty(petId) || !Plain(name)) return;
            try
            {
                string file = Path.Combine(Dir(petId), name);
                if (File.Exists(file)) File.Delete(file);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawAI] Không xoá được ảnh đi dạo: " + e.Message);
            }
        }

        /// <summary>Xoá các ảnh không còn bưu thiếp nào dùng.</summary>
        public static void Prune(string petId, HashSet<string> keep)
        {
            if (string.IsNullOrEmpty(petId) || keep == null) return;
            try
            {
                string dir = Dir(petId);
                if (!Directory.Exists(dir)) return;
                foreach (string f in Directory.GetFiles(dir, "*.jpg"))
                    if (!keep.Contains(Path.GetFileName(f))) File.Delete(f);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawAI] Dọn ảnh đi dạo lỗi: " + e.Message);
            }
        }

        /// <summary>Tên file trần (không có thư mục, không "..") — bưu thiếp chỉ trỏ được tới ảnh trong thư mục của bé.</summary>
        private static bool Plain(string name) =>
            !string.IsNullOrEmpty(name) && name.IndexOfAny(new[] { '/', '\\' }) < 0 && !name.Contains("..");

        private static string Safe(string s)
        {
            if (string.IsNullOrEmpty(s)) return "x";
            char[] chars = s.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
                if (!char.IsLetterOrDigit(chars[i]) && chars[i] != '-') chars[i] = '-';
            return new string(chars);
        }
    }

    /// <summary>
    /// Chụp cảnh đi dạo đúng như camera đang thấy (không có chữ, nút): 1 camera phụ chép thông số camera chính, vẽ vào ảnh 640 × 480
    /// (khung ngang nên thấy rộng hơn màn dọc một chút), đọc ra JPG. Không đụng màn hình.
    /// </summary>
    public static class WalkPhoto
    {
        public static IEnumerator Capture(Camera source, Action<byte[], Texture2D> done)
        {
            if (source == null)
            {
                done(null, null);
                yield break;
            }
            var go = new GameObject("WalkPhotoCamera");
            go.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(source);
            var rt = new RenderTexture(WalkPhotoStore.Width, WalkPhotoStore.Height, 24);
            cam.targetTexture = rt;   // đặt ngay: camera phụ không vẽ ra màn hình
            cam.ResetAspect();        // khung ảnh 4:3, không theo màn dọc
            cam.depth = source.depth - 1f;
            yield return null;
            if (go != null && source != null) go.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            yield return new WaitForEndOfFrame();   // camera phụ đã vẽ xong khung này
            byte[] jpg = null;
            Texture2D tex = null;
            RenderTexture prev = RenderTexture.active;
            try
            {
                RenderTexture.active = rt;
                tex = new Texture2D(WalkPhotoStore.Width, WalkPhotoStore.Height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, WalkPhotoStore.Width, WalkPhotoStore.Height), 0, 0);
                tex.Apply();
                tex.wrapMode = TextureWrapMode.Clamp;
                jpg = tex.EncodeToJPG(86);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawAI] Chụp ảnh đi dạo lỗi: " + e.Message);
                if (tex != null) UnityEngine.Object.Destroy(tex);
                tex = null;
            }
            finally
            {
                RenderTexture.active = prev;
                cam.targetTexture = null;
                rt.Release();
                UnityEngine.Object.Destroy(rt);
                UnityEngine.Object.Destroy(go);
            }
            done(jpg, tex);
        }
    }
}
