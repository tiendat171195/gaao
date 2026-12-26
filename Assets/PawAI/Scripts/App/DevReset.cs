#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.IO;
using PawAI.Core;
using PawAI.Online;
using UnityEngine;

namespace PawAI.App
{
    /// <summary>
    /// Nút "Xóa hết, chơi lại từ đầu" của bảng DEV (bản phát hành không có). Bấm = để dấu rồi mở lại game; game vừa khởi động thì xóa (<see cref="FreshStart"/>).
    /// Mở lại cả tiến trình chứ không dựng lại cảnh: mọi biến static (màn đang mở, cờ đã nối sự kiện, bộ não AI trong RAM...) cũng về như mới cài.
    /// </summary>
    internal static class DevReset
    {
        private static string Root => Application.persistentDataPath;

        /// <summary>Sớm nhất có thể: trước cả gói ngoài (LLMUnity, In-App Purchasing) lẫn GameBootstrap.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void OnBoot() => RunIfAsked();

        /// <summary>GameBootstrap gọi lại trước khi tạo service, phòng khi lượt sớm chưa đọc được thư mục.</summary>
        public static void RunIfAsked()
        {
            try
            {
                if (!FreshStart.Run(Root, ClearPrefs, out string server, out List<string> left)) return;
                if (server != null)   // địa chỉ máy chủ gõ tay là cấu hình để test, không phải dữ liệu chơi; tài khoản thì tạo mới
                    OnlineService.SetServerUrlOverride(new JsonFileSaveService(Path.Combine(Root, "save"), new NewtonsoftSerializer()), server);
                if (left.Count > 0) Debug.LogError("[PawAI] Xóa hết: còn sót " + string.Join("; ", left));
                else Debug.Log("[PawAI] Đã xóa hết dữ liệu, chơi lại từ đầu");
            }
            catch (Exception e)
            {
                Debug.LogError("[PawAI] Xóa hết chưa được: " + e.Message);
            }
        }

        private static void ClearPrefs()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }

        /// <summary>Bạn đã xác nhận. Trả lỗi (chưa xóa gì) hoặc null.</summary>
        public static string EraseAndRestart(string serverUrl)
        {
            try
            {
                FreshStart.Request(Root, serverUrl);
            }
            catch (Exception e)
            {
                return e.Message;
            }
            Restart();
            return null;
        }

        private static void Restart()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.playModeStateChanged += PlayAgain;
            UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_ANDROID
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var packages = activity.Call<AndroidJavaObject>("getPackageManager"))
                using (var intent = packages.Call<AndroidJavaObject>("getLaunchIntentForPackage", activity.Call<string>("getPackageName")))
                {
                    const int NewTask = 0x10000000, ClearTask = 0x00008000;
                    using (intent.Call<AndroidJavaObject>("addFlags", NewTask | ClearTask)) activity.Call("startActivity", intent);
                }
                using (var process = new AndroidJavaClass("android.os.Process")) process.CallStatic("killProcess", process.CallStatic<int>("myPid"));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawAI] Không tự mở lại được, bạn mở lại app: " + e.Message);
                Application.Quit();
            }
#else
            Application.Quit();   // iOS không cho app tự mở lại: bạn mở lại app, dữ liệu xóa lúc đó
#endif
        }

#if UNITY_EDITOR
        private static void PlayAgain(UnityEditor.PlayModeStateChange s)
        {
            if (s != UnityEditor.PlayModeStateChange.EnteredEditMode) return;
            UnityEditor.EditorApplication.playModeStateChanged -= PlayAgain;
            UnityEditor.EditorApplication.isPlaying = true;
        }
#endif
    }
}
#endif
