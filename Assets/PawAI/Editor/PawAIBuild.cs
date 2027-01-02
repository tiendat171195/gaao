using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace PawAI.EditorTools
{
    /// <summary>
    /// Menu PawAI ▸ Build Android / Build iOS (Phase 5.3): đặt Player Settings rồi build vào thư mục Builds/.
    ///  * Dev: có bảng DEV + quảng cáo giả lập (để test trên điện thoại).
    ///  * Release: không có bảng DEV, không có quảng cáo (chưa có SDK quảng cáo thật).
    /// Android:
    ///  * APK (Dev / Release): cài thẳng vào máy. Chưa đặt khóa ký riêng thì Unity ký bằng debug keystore.
    ///  * AAB (Google Play): bắt buộc khóa ký riêng (upload key) — tạo 1 lần ở Publishing Settings, xem Docs/BUILD.md mục 15.
    /// iOS ra project Xcode: mở bằng Xcode, chọn Team (Apple ID) rồi bấm Run để cài vào iPhone (xem Docs/BUILD.md).
    /// </summary>
    public static class PawAIBuild
    {
        /// <summary>
        /// Tên gói (Android) / Bundle ID (iOS) bạn chốt: CỐ ĐỊNH VĨNH VIỄN sau lần đầu tải lên Google Play / App Store.
        /// Đổi tên gói = điện thoại coi là app khác (phải gỡ bản cũ, dữ liệu bản cũ không sang).
        /// </summary>
        public const string PackageName = "com.tiedee.pawai";
        public const string Version = "0.6.0";

        /// <summary>
        /// Số bản build (Android versionCode / iOS build number) = số phút từ 01/01/2026 (UTC): lần build sau luôn lớn hơn
        /// lần trước. Google Play / TestFlight bắt buộc số này tăng mỗi lần tải lên, cài đè bản cũ cũng không bị lỗi hạ phiên bản.
        /// </summary>
        public static int BuildNumber() => (int)Math.Floor((DateTime.UtcNow - new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMinutes);

        private const string ScenePath = "Assets/PawAI/Scenes/Main.unity";
        private const string LitBasePath = "Assets/PawAI/Resources/PawAI/LitBase.mat";
        private const string IconPath = "Assets/PawAI/Art/Icon/PawAI_Icon.png";   // thú Gen 1 đeo nơ, render bằng Blender

        // ------------------------------------------------------------------
        // Android
        // ------------------------------------------------------------------

        [MenuItem("PawAI/Build Android/Dev (APK)")]
        public static void BuildAndroidDev() => BuildAndroid(true, false);

        [MenuItem("PawAI/Build Android/Dev + chạy trên điện thoại (USB)")]
        public static void BuildAndroidDevAndRun() => BuildAndroid(true, true);

        [MenuItem("PawAI/Build Android/Release (APK)")]
        public static void BuildAndroidRelease() => BuildAndroid(false, false);

        [MenuItem("PawAI/Build Android/Release (AAB, Google Play)")]
        public static void BuildAndroidStore() => BuildAndroid(false, false, true);

        private static void BuildAndroid(bool dev, bool run, bool appBundle = false)
        {
            if (appBundle && !CheckUploadKey()) return;
            if (!Prepare(BuildTargetGroup.Android, BuildTarget.Android, "Android Build Support (kèm OpenJDK + Android SDK & NDK Tools)"))
                return;
            if (!LlmLibraryCheck.BeforeBuild(BuildTarget.Android)) return;   // đã cài plugin AI mà thiếu thư viện Android: hỏi trước (Phase 15.1)
            if (!ModelTextureCheck.BeforeBuild()) return;   // model thiếu ảnh màu riêng → xám trơn trên máy (17/12): tự chép ảnh nhúng, còn thiếu thì hỏi
            NamedBuildTarget android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, PackageName);
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);   // máy Android đời mới chỉ chạy app 64-bit
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            int build = BuildNumber();
            PlayerSettings.Android.bundleVersionCode = build;
            EditorUserBuildSettings.buildAppBundle = appBundle;   // APK để cài thẳng vào máy, AAB để lên Google Play
            if (!dev && !appBundle && !PlayerSettings.Android.useCustomKeystore)
                Debug.Log("[PawAI] Release APK ký bằng debug keystore: cài thử được, chưa lên Google Play được (dùng menu Release (AAB))");
            BuildOptions options = dev ? BuildOptions.Development : BuildOptions.None;
            if (run) options |= BuildOptions.AutoRunPlayer;
            string file = appBundle ? "PawAI-" + Version + "-" + build + ".aab" : dev ? "PawAI-dev.apk" : "PawAI.apk";
            Run(BuildTarget.Android, BuildTargetGroup.Android, Path.Combine("Builds/Android", file), options, !run);
        }

        /// <summary>
        /// Google Play cần bản ký bằng khóa riêng (upload key), không nhận debug keystore. Unity không lưu mật khẩu khóa:
        /// mỗi lần mở Unity phải nhập lại ở Player ▸ Publishing Settings. Thiếu gì thì báo + mở đúng chỗ đó.
        /// </summary>
        private static bool CheckUploadKey()
        {
            string keystore = PlayerSettings.Android.keystoreName;
            string problem = null;
            if (!PlayerSettings.Android.useCustomKeystore || string.IsNullOrEmpty(keystore))
                problem = "Chưa chọn khóa ký riêng (upload key). Lần đầu: tạo khóa bằng Keystore Manager (Docs/BUILD.md mục 15).";
            else if (!File.Exists(Path.GetFullPath(keystore)))
                problem = "Không thấy file khóa ký: " + keystore + "\nChọn lại file ở Publishing Settings ▸ Custom Keystore.";
            else if (string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName))
                problem = "Chưa chọn Alias (tên khóa) ở Publishing Settings ▸ Custom Keystore.";
            else if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
                problem = "Chưa nhập mật khẩu khóa ký (Unity không lưu mật khẩu, mỗi lần mở Unity nhập lại 1 lần).";
            if (problem == null) return true;
            EditorUtility.DisplayDialog("PawAI · chưa build AAB được",
                                        problem + "\n\nĐang mở Project Settings ▸ Player: chọn tab Android ▸ Publishing Settings.", "OK");
            UnityEditor.SettingsService.OpenProjectSettings("Project/Player");
            return false;
        }

        // ------------------------------------------------------------------
        // iOS (cần Mac + Xcode)
        // ------------------------------------------------------------------

        [MenuItem("PawAI/Build iOS/Dev (project Xcode)")]
        public static void BuildIosDev() => BuildIos(true);

        [MenuItem("PawAI/Build iOS/Release (project Xcode)")]
        public static void BuildIosRelease() => BuildIos(false);

        private static void BuildIos(bool dev)
        {
            if (!Prepare(BuildTargetGroup.iOS, BuildTarget.iOS, "iOS Build Support", !dev))
                return;
            if (!ModelTextureCheck.BeforeBuild()) return;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, PackageName);
            PlayerSettings.iOS.buildNumber = BuildNumber().ToString();   // TestFlight cũng bắt buộc số này tăng
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;   // Xcode tự lo chứng chỉ khi bạn chọn Team (Apple ID)
            Run(BuildTarget.iOS, BuildTargetGroup.iOS, dev ? "Builds/iOS/PawAI-dev" : "Builds/iOS/PawAI",
                dev ? BuildOptions.Development : BuildOptions.None, true);
        }

        // ------------------------------------------------------------------
        // Dùng chung
        // ------------------------------------------------------------------

        /// <summary>Kiểm tra đã cài module + đã chạy Setup, đặt phần cài đặt chung, chuyển nền tảng. false = không build.</summary>
        private static bool Prepare(BuildTargetGroup group, BuildTarget target, string module, bool release = false)
        {
            string problem = null;
            if (!BuildPipeline.IsBuildTargetSupported(group, target))
                problem = "Unity này chưa cài " + module + ".\nUnity Hub ▸ Installs ▸ bản 6.3 ▸ ⚙ ▸ Add modules ▸ tick module đó rồi mở lại project.";
            else
            {
                // tạo material gốc còn thiếu (GlowBase cho đèn / đom đóm tự sáng, Phase 10.1) — không cần chạy lại Setup
                if (GraphicsSettings.defaultRenderPipeline != null) PawAISetup.SetupMaterials();
                if (!File.Exists(ScenePath) || !File.Exists(LitBasePath) || GraphicsSettings.defaultRenderPipeline == null)
                    problem = "Chưa chạy menu PawAI ▸ Setup Project (cần scene Main, material LitBase, URP Asset). Chạy xong thì build lại.";
            }
            if (problem != null)
            {
                EditorUtility.DisplayDialog("PawAI · chưa build được", problem, "OK");
                return false;
            }
            PlayerSettings.bundleVersion = Version;
            PawAIQuality.ApplyUrp(false);
            PawAIQuality.UseLinearColor();
            // Máy chủ riêng: bản Dev được nối http:// (máy Mac trong nhà, vd http://192.168.1.10:5080);
            // bản Release bắt buộc https:// (máy chủ thật sau Caddy). Android / iOS mặc định chặn http.
            PlayerSettings.insecureHttpOption = InsecureHttpOption.DevelopmentOnly;
            NotificationSetup.Apply(release);   // thông báo nhắc chăm thú: icon Android + cài đặt package
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);   // icon mặc định mọi nền tảng
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            if (EditorUserBuildSettings.activeBuildTarget != target && !EditorUserBuildSettings.SwitchActiveBuildTarget(group, target))
            {
                EditorUtility.DisplayDialog("PawAI", "Không chuyển được nền tảng. Mở File ▸ Build Profiles, chọn nền tảng ▸ Switch Platform rồi thử lại.", "OK");
                return false;
            }
            return true;
        }

        private static void Run(BuildTarget target, BuildTargetGroup group, string path, BuildOptions options, bool reveal)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var buildOptions = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = target,
                targetGroup = group,
                options = options,
            };
            bool dev = (options & BuildOptions.Development) != 0;
            Debug.Log("[PawAI] Bắt đầu build " + target + " " + (dev ? "Dev" : "Release") + " → " + path + " (lần đầu IL2CPP mất 5–20 phút)");
            BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
            BuildSummary s = report.summary;
            if (s.result == BuildResult.Succeeded)
            {
                Debug.Log($"[PawAI] Build xong: {s.outputPath} · {s.totalSize / (1024.0 * 1024.0):0.0} MB · {s.totalTime.TotalMinutes:0.0} phút");
                LlmLibraryCheck.AfterBuild(target, s.outputPath);   // bản build có thư viện chạy AI không
                if (reveal) EditorUtility.RevealInFinder(s.outputPath);
            }
            else
            {
                Debug.LogError("[PawAI] Build " + target + " lỗi (" + s.result + ", " + s.totalErrors + " lỗi). Gửi tôi các dòng đỏ phía trên trong Console.");
            }
        }
    }
}
