#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using UnityEngine;

namespace PawAI.EditorTools
{
    /// <summary>
    /// Lúc build iOS: lời giải thích khi máy hỏi quyền THÊM ảnh (thiếu dòng này app bị tắt ngay khi lưu ảnh) + nối Photos.framework cho Plugins/iOS/PawPhotos.mm.
    /// </summary>
    public static class GalleryPlist
    {
        public const string Why = "PawAI lưu ảnh bạn chụp bé lúc đi dạo vào thư viện ảnh của máy.";

        [PostProcessBuild(60)]
        public static void OnPostProcessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string file = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(file);
            plist.root.SetString("NSPhotoLibraryAddUsageDescription", Why);
            plist.WriteToFile(file);

            string project = PBXProject.GetPBXProjectPath(path);
            var pbx = new PBXProject();
            pbx.ReadFromFile(project);
            pbx.AddFrameworkToProject(pbx.GetUnityFrameworkTargetGuid(), "Photos.framework", false);
            pbx.WriteToFile(project);
            Debug.Log("[PawAI] iOS: đã thêm quyền lưu ảnh + Photos.framework");
        }
    }
}
#endif
