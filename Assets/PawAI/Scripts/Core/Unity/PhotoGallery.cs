using System;
using System.IO;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace PawAI.Core.Unity
{
    /// <summary>Lưu ảnh vào thư viện ra sao.</summary>
    public enum GalleryResult
    {
        Saved,
        /// <summary>Máy hỏi quyền (Android 9 trở xuống, iPhone) mà bạn không cho.</summary>
        Denied,
        Failed,
        /// <summary>Hệ máy này chưa làm phần lưu.</summary>
        Unsupported,
    }

    /// <summary>
    /// Lưu 1 ảnh JPG vào thư viện ảnh của máy (25/12, Dat: "Nút chụp ảnh lưu thẳng về gallery máy đi"), album "PawAI".
    /// Android 10 trở lên: ghi qua MediaStore, KHÔNG cần xin quyền. Android 9 trở xuống: xin quyền ghi bộ nhớ (chỉ hỏi 1 lần lúc chụp tấm đầu)
    /// rồi ghi vào Pictures/PawAI và báo máy quét. iPhone (iOS 14 trở lên): xin quyền chỉ THÊM ảnh lúc chụp tấm đầu, lưu vào Ảnh (Plugins/iOS/PawPhotos.mm). Trong Editor: thư mục Pictures/PawAI của máy tính. Gọi từ luồng chính.
    /// </summary>
    public static class PhotoGallery
    {
        public const string Album = "PawAI";

        public static string NewName() => "PawAI_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff", System.Globalization.CultureInfo.InvariantCulture) + ".jpg";

        public static void Save(byte[] jpg, string fileName, Action<GalleryResult> done)
        {
            if (jpg == null || jpg.Length == 0)
            {
                done?.Invoke(GalleryResult.Failed);
                return;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            int api;
            using (var version = new AndroidJavaClass("android.os.Build$VERSION")) api = version.GetStatic<int>("SDK_INT");
            if (api >= 29)
            {
                done?.Invoke(Try(() => Insert(jpg, fileName)));
                return;
            }
            void Write() => done?.Invoke(Try(() => WriteOld(jpg, fileName)));
            if (Permission.HasUserAuthorizedPermission(Permission.ExternalStorageWrite))
            {
                Write();
                return;
            }
            var ask = new PermissionCallbacks();
            ask.PermissionGranted += _ => Write();
            ask.PermissionDenied += _ => done?.Invoke(GalleryResult.Denied);
            Permission.RequestUserPermission(Permission.ExternalStorageWrite, ask);
#elif UNITY_EDITOR || UNITY_STANDALONE
            done?.Invoke(Try(() =>
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), Album);
                Directory.CreateDirectory(dir);
                File.WriteAllBytes(Path.Combine(dir, fileName), jpg);
            }));
#elif UNITY_IOS
            _iosDone = done;
            PawPhotos_Save(jpg, jpg.Length, IosSaved);
#else
            done?.Invoke(GalleryResult.Unsupported);
#endif
        }

        private static GalleryResult Try(Action save)
        {
            try
            {
                save();
                return GalleryResult.Saved;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawAI] Lưu ảnh vào thư viện lỗi: " + e.Message);
                return GalleryResult.Failed;
            }
        }

#if UNITY_IOS && !UNITY_EDITOR
        private static Action<GalleryResult> _iosDone;

        private delegate void IosCallback(int result);

        [DllImport("__Internal")] private static extern void PawPhotos_Save(byte[] jpg, int length, IosCallback done);

        [AOT.MonoPInvokeCallback(typeof(IosCallback))]
        private static void IosSaved(int result)
        {
            Action<GalleryResult> done = _iosDone;
            _iosDone = null;
            done?.Invoke(result == 0 ? GalleryResult.Saved : result == 1 ? GalleryResult.Denied : GalleryResult.Failed);
        }
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject Activity()
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) return player.GetStatic<AndroidJavaObject>("currentActivity");
        }

        /// <summary>MediaStore (API 29+): tạo mục ảnh đang chờ, ghi dữ liệu, rồi mở cho thư viện thấy. Ghi hỏng giữa chừng thì xoá mục đó.</summary>
        private static void Insert(byte[] jpg, string fileName)
        {
            using (AndroidJavaObject activity = Activity())
            using (var resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
            using (var images = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
            using (var table = images.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI"))
            using (var values = new AndroidJavaObject("android.content.ContentValues"))
            using (var yes = new AndroidJavaObject("java.lang.Integer", 1))
            using (var no = new AndroidJavaObject("java.lang.Integer", 0))
            {
                values.Call("put", "_display_name", fileName);
                values.Call("put", "mime_type", "image/jpeg");
                values.Call("put", "relative_path", "Pictures/" + Album);
                values.Call("put", "is_pending", yes);
                using (var item = resolver.Call<AndroidJavaObject>("insert", table, values))
                {
                    if (item == null) throw new IOException("MediaStore không tạo được mục ảnh");
                    try
                    {
                        using (var stream = resolver.Call<AndroidJavaObject>("openOutputStream", item))
                        {
                            if (stream == null) throw new IOException("MediaStore không mở được file ảnh");
                            var data = new sbyte[jpg.Length];   // JNI nhận byte có dấu
                            Buffer.BlockCopy(jpg, 0, data, 0, jpg.Length);
                            stream.Call("write", data);
                            stream.Call("flush");
                            stream.Call("close");
                        }
                        values.Call("clear");
                        values.Call("put", "is_pending", no);
                        if (resolver.Call<int>("update", item, values, null, null) < 1) throw new IOException("MediaStore không mở được ảnh cho thư viện");
                    }
                    catch
                    {
                        try { resolver.Call<int>("delete", item, null, null); }
                        catch (Exception e) { Debug.LogWarning("[PawAI] Không xoá được mục ảnh hỏng: " + e.Message); }
                        throw;
                    }
                }
            }
        }

        /// <summary>Android 9 trở xuống: ghi thẳng vào thư mục Pictures chung rồi báo máy quét.</summary>
        private static void WriteOld(byte[] jpg, string fileName)
        {
            string path;
            using (var env = new AndroidJavaClass("android.os.Environment"))
            using (var pictures = env.CallStatic<AndroidJavaObject>("getExternalStoragePublicDirectory", "Pictures"))
            {
                string dir = Path.Combine(pictures.Call<string>("getAbsolutePath"), Album);
                Directory.CreateDirectory(dir);
                path = Path.Combine(dir, fileName);
            }
            File.WriteAllBytes(path, jpg);
            using (AndroidJavaObject activity = Activity())
            using (var scanner = new AndroidJavaClass("android.media.MediaScannerConnection"))
                scanner.CallStatic("scanFile", activity, new[] { path }, new[] { "image/jpeg" }, null);
        }
#endif
    }
}
