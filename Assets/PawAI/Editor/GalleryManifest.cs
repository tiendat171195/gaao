#if UNITY_ANDROID
using System;
using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace PawAI.EditorTools
{
    /// <summary>
    /// Lúc build Android: thêm quyền ghi bộ nhớ CHỈ cho Android 9 trở xuống (maxSdkVersion 28) để nút chụp ảnh lưu được vào thư viện
    /// (PhotoGallery). Android 10 trở lên không cần quyền nào nên người chơi không bị hỏi. Lỗi ở đây chỉ cảnh báo, không làm hỏng bản build.
    /// </summary>
    public sealed class GalleryManifest : IPostGenerateGradleAndroidProject
    {
        private const string Ns = "http://schemas.android.com/apk/res/android", Permission = "android.permission.WRITE_EXTERNAL_STORAGE";

        public int callbackOrder => 50;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            try
            {
                string file = Path.Combine(path, "src", "main", "AndroidManifest.xml");
                if (!File.Exists(file))
                {
                    Debug.LogWarning("[PawAI] Không thấy AndroidManifest.xml để thêm quyền lưu ảnh cho máy Android 9 trở xuống");
                    return;
                }
                string before = File.ReadAllText(file), after = Add(before);
                if (after != before) File.WriteAllText(file, after);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawAI] Thêm quyền lưu ảnh lỗi (Android 10 trở lên không cần): " + e.Message);
            }
        }

        /// <summary>Thêm dòng quyền vào nội dung manifest (đã có sẵn thì giữ nguyên).</summary>
        public static string Add(string manifest)
        {
            var doc = new XmlDocument { PreserveWhitespace = true };
            doc.LoadXml(manifest);
            XmlElement root = doc.DocumentElement;
            foreach (XmlNode n in root.ChildNodes)
                if (n is XmlElement e && e.Name == "uses-permission" && e.GetAttribute("name", Ns) == Permission) return manifest;
            XmlElement add = doc.CreateElement("uses-permission");
            add.SetAttribute("name", Ns, Permission);
            add.SetAttribute("maxSdkVersion", Ns, "28");
            root.AppendChild(add);
            return doc.OuterXml;
        }
    }
}
#endif
