using UnityEditor;
using UnityEngine;
#if PAWAI_NOTIFICATIONS
using Unity.Notifications;
#endif

namespace PawAI.EditorTools
{
    /// <summary>
    /// Cài đặt package Mobile Notifications cho PawAI (gọi ở PawAI ▸ Setup Project và trước mỗi lần build):
    ///  * Icon nhỏ Android "pawai_small" = dấu chân trắng nền trong (Android chỉ dùng kênh alpha; thiếu icon thì hiện ô vuông trắng).
    ///  * Khởi động lại điện thoại vẫn giữ lịch thông báo.
    ///  * iOS không tự xin quyền lúc mở app: game tự hỏi đúng lúc (sau khi chơi một lúc, có thẻ giải thích trước).
    /// </summary>
    public static class NotificationSetup
    {
        public const string SmallIconPath = "Assets/PawAI/Art/Icon/PawAI_NotifySmall.png";
        public const string SmallIconId = "pawai_small";   // trùng MobileNotificationScheduler.SmallIconId

        private const string IosPushMenu = "PawAI/Thông báo đẩy iPhone", IosPushPref = "PawAI.IosPush";

        /// <summary>
        /// Thêm quyền Push Notifications vào project Xcode (GDD G117: báo khi có bạn xin qua chơi). Mặc định tắt: Apple ID miễn phí không ký được app có quyền này,
        /// bật lên là Xcode báo lỗi. Có tài khoản Apple Developer trả phí thì bật rồi build lại (Docs/BUILD.md mục 48).
        /// </summary>
        public static bool IosPush
        {
            get => EditorPrefs.GetBool(IosPushPref, false);
            set => EditorPrefs.SetBool(IosPushPref, value);
        }

        [MenuItem(IosPushMenu)]
        private static void ToggleIosPush()
        {
            IosPush = !IosPush;
            Debug.Log("[PawAI] Thông báo đẩy iPhone: " + (IosPush ? "bật, build iOS lại để có hiệu lực (cần tài khoản Apple Developer trả phí)" : "tắt"));
        }

        [MenuItem(IosPushMenu, true)]
        private static bool ShowIosPush()
        {
            Menu.SetChecked(IosPushMenu, IosPush);
            return true;
        }

        private const string AndroidPushMenu = "PawAI/Thông báo đẩy Android", AndroidPushPref = "PawAI.AndroidPush";

        /// <summary>
        /// Thêm thư viện firebase-messaging vào bản Android (<see cref="PushGradle"/>). Mặc định bật. Bỏ tick khi Gradle không tải được thư viện của Google
        /// (mạng chặn) hoặc muốn bản build gọn: game vẫn chạy, chỉ không báo về máy khi có bạn xin qua chơi.
        /// </summary>
        public static bool AndroidPush
        {
            get => EditorPrefs.GetBool(AndroidPushPref, true);
            set => EditorPrefs.SetBool(AndroidPushPref, value);
        }

        [MenuItem(AndroidPushMenu)]
        private static void ToggleAndroidPush()
        {
            AndroidPush = !AndroidPush;
            Debug.Log("[PawAI] Thông báo đẩy Android: " + (AndroidPush ? "bật" : "tắt") + ", build Android lại để có hiệu lực");
        }

        [MenuItem(AndroidPushMenu, true)]
        private static bool ShowAndroidPush()
        {
            Menu.SetChecked(AndroidPushMenu, AndroidPush);
            return true;
        }

        public static void Apply(bool release = false)
        {
#if PAWAI_NOTIFICATIONS
            var importer = AssetImporter.GetAtPath(SmallIconPath) as TextureImporter;
            if (importer != null && (!importer.isReadable || !importer.alphaIsTransparency || importer.textureType != TextureImporterType.Default))
            {
                importer.textureType = TextureImporterType.Default;
                importer.isReadable = true;   // package đọc điểm ảnh để tạo icon Android
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(SmallIconPath);
            NotificationSettings.AndroidSettings.ClearDrawableResources();
            if (icon != null) NotificationSettings.AndroidSettings.AddDrawableResource(SmallIconId, icon, NotificationIconType.Small);
            else Debug.LogWarning("[PawAI] Không thấy icon thông báo " + SmallIconPath + " (Android sẽ dùng icon app)");
            NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart = true;
            NotificationSettings.iOSSettings.RequestAuthorizationOnAppLaunch = false;
            NotificationSettings.iOSSettings.AddRemoteNotificationCapability = IosPush;
            NotificationSettings.iOSSettings.UseAPSReleaseEnvironment = IosPush && release;
#else
            Debug.LogWarning("[PawAI] Chưa có package com.unity.mobile.notifications 2.5.0 (Window ▸ Package Manager): game chạy được nhưng không có thông báo");
#endif
        }
    }
}
