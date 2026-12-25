#if UNITY_ANDROID
using System;
using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace PawAI.EditorTools
{
    /// <summary>
    /// Lúc build Android, thêm 2 quyền cho album ảnh:
    ///  - WRITE_EXTERNAL_STORAGE, CHỈ cho Android 9 trở xuống (maxSdkVersion 28), để nút chụp ảnh lưu được vào thư viện (PhotoGallery). Android 10 trở lên không cần.
    ///  - DETECT_SCREEN_CAPTURE (Android 14 trở lên) để biết người chơi vừa chụp màn hình (ScreenshotSignal). Quyền tự có lúc cài, máy không hỏi người chơi.
    /// Lỗi ở đây chỉ cảnh báo, không làm hỏng bản build.
    /// </summary>
    public sealed class GalleryManifest : IPostGenerateGradleAndroidProject
    {
        private const string Ns = "http://schemas.android.com/apk/res/android", Write = "android.permission.WRITE_EXTERNAL_STORAGE", Detect = "android.permission.DETECT_SCREEN_CAPTURE";

        public int callbackOrder => 50;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            try
            {
                string file = Path.Combine(path, "src", "main", "AndroidManifest.xml");
                if (!File.Exists(file))
                {
                    Debug.LogWarning("[PawAI] Không thấy AndroidManifest.xml để thêm quyền cho album ảnh");
                    return;
                }
                string before = File.ReadAllText(file), after = Add(before);
                if (after != before) File.WriteAllText(file, after);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawAI] Thêm quyền cho album ảnh lỗi (sẽ không bắt được chụp màn hình trên Android 14 trở lên): " + e.Message);
            }
        }

        /// <summary>Thêm dòng quyền vào nội dung manifest (đã có sẵn thì giữ nguyên).</summary>
        public static string Add(string manifest)
        {
            var doc = new XmlDocument { PreserveWhitespace = true };
            doc.LoadXml(manifest);
            bool added = Add(doc, Write, "28");
            added |= Add(doc, Detect, null);
            return added ? doc.OuterXml : manifest;
        }

        private static bool Add(XmlDocument doc, string permission, string maxSdk)
        {
            XmlElement root = doc.DocumentElement;
            foreach (XmlNode n in root.ChildNodes)
                if (n is XmlElement e && e.Name == "uses-permission" && e.GetAttribute("name", Ns) == permission) return false;
            XmlElement add = doc.CreateElement("uses-permission");
            add.SetAttribute("name", Ns, permission);
            if (maxSdk != null) add.SetAttribute("maxSdkVersion", Ns, maxSdk);
            root.AppendChild(add);
            return true;
        }
    }
}
#endif
