using System;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace PawAI.Core.Unity
{
    public enum ShotSignal
    {
        None = 0,
        /// <summary>Chắc chắn người chơi vừa chụp màn hình (Android 14 trở lên, iOS).</summary>
        Sure = 1,
        /// <summary>Máy vừa có thêm 1 ảnh lúc đang mở game, nhiều khả năng là ảnh chụp màn hình nhưng không chắc (Android 13 trở xuống).</summary>
        Maybe = 2,
    }

    /// <summary>
    /// Biết người chơi vừa chụp màn hình (Dat 25/12: "Bắt thao tác chụp màn hình trong app"). Hệ máy chỉ báo, không đưa tấm ảnh, nên bên gọi tự chụp khung hình của game.
    ///  - iOS: UIApplicationUserDidTakeScreenshotNotification (Plugins/iOS/PawPhotos.mm). Không cần quyền.
    ///  - Android 14 trở lên: Activity.ScreenCaptureCallback (Plugins/Android/PawScreenshots.java), quyền DETECT_SCREEN_CAPTURE tự có lúc cài. Theo tài liệu Android,
    ///    chỉ báo khi chụp bằng tổ hợp phím cứng; máy tự hiện 1 dòng "PawAI đã phát hiện ảnh chụp màn hình này".
    ///  - Android 13 trở xuống: nghe thư viện ảnh có tấm mới, không xin quyền đọc ảnh → <see cref="ShotSignal.Maybe"/>.
    ///  - Trong Editor: phím F12 (giữ Shift = giả lập máy đời cũ).
    /// </summary>
    public static class ScreenshotSignal
    {
#if !UNITY_IOS || UNITY_EDITOR
        private static volatile int _signal;   // Java ghi từ luồng UI của Android, Take() đọc ở luồng game
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaRunnable _sure, _maybe;   // giữ tham chiếu để không bị dọn khi Java còn gọi
#endif
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void PawPhotos_Watch();
        [DllImport("__Internal")] private static extern int PawPhotos_Shots();
#endif

        /// <summary>Bắt đầu nghe (lúc mở game và mỗi lần quay lại game).</summary>
        public static void Start()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                _sure ??= () => _signal = (int)ShotSignal.Sure;
                _maybe ??= () => _signal = (int)ShotSignal.Maybe;
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var shots = new AndroidJavaClass("com.tiedee.pawai.PawScreenshots"))
                    shots.CallStatic("start", activity, _sure, _maybe);
            }
            catch (Exception e)   // máy không cho nghe: chỉ mất phần này, nút chụp lúc đi dạo và album vẫn chạy
            {
                Debug.LogWarning("[PawAI] Không nghe được thao tác chụp màn hình trên máy này: " + e.Message);
            }
#elif UNITY_IOS && !UNITY_EDITOR
            PawPhotos_Watch();
#endif
        }

        /// <summary>Thôi nghe (ẩn game): ảnh chụp lúc ở app khác không tính.</summary>
        public static void Stop()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var shots = new AndroidJavaClass("com.tiedee.pawai.PawScreenshots")) shots.CallStatic("stop");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawAI] Thôi nghe chụp màn hình lỗi: " + e.Message);
            }
#endif
            Take();   // bỏ tín hiệu còn treo
        }

        /// <summary>Hỏi mỗi khung hình: từ lần hỏi trước có chụp màn hình không.</summary>
        public static ShotSignal Take()
        {
#if UNITY_IOS && !UNITY_EDITOR
            return PawPhotos_Shots() > 0 ? ShotSignal.Sure : ShotSignal.None;
#else
#if UNITY_EDITOR
            if (Input.GetKeyDown(KeyCode.F12)) return Input.GetKey(KeyCode.LeftShift) ? ShotSignal.Maybe : ShotSignal.Sure;
#endif
            int s = _signal;
            if (s != 0) _signal = 0;
            return (ShotSignal)s;
#endif
        }
    }
}
