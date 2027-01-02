#if UNITY_ANDROID
using System;
using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace PawAI.EditorTools
{
    /// <summary>
    /// Lúc build Android, thêm phần nhận thông báo đẩy (GDD G117: báo khi có bạn xin qua chơi) vào project Gradle mà Unity vừa tạo:
    ///  1. thư viện firebase-messaging của Google (Gradle tự tải ở lần build đầu, kèm 2 thư viện Play services mà code nhận gọi thẳng tới);
    ///  2. code nhận: Editor/Android~/PawPush.java;
    ///  3. khai báo service trong manifest, tắt việc tự đăng ký với Google khi người chơi chưa bật thông báo.
    /// Ba việc đi cùng nhau, nên bỏ tick menu PawAI ▸ Thông báo đẩy Android là bản build không còn dính gì tới Firebase, game vẫn chạy như thường.
    /// </summary>
    public sealed class PushGradle : IPostGenerateGradleAndroidProject
    {
        private const string Ns = "http://schemas.android.com/apk/res/android", Service = "com.tiedee.pawai.PawPush";
        private const string Begin = "// PawAI push >>>", End = "// <<< PawAI push";
        private const string Source = "PawAI/Editor/Android~/PawPush.java", Target = "src/main/java/com/tiedee/pawai/PawPush.java";

        /// <summary>26 cần Android 7 trở lên, Unity 6.3 vốn đã cần 7.1. Đổi bản thì xem ghi chú phát hành của Firebase Android SDK.</summary>
        private static readonly string[] Libraries =
        {
            "com.google.firebase:firebase-messaging:26.0.3", "com.google.android.gms:play-services-basement:18.9.0", "com.google.android.gms:play-services-tasks:18.4.0",
        };

        private static readonly string[] Off = { "firebase_messaging_auto_init_enabled", "firebase_analytics_collection_enabled" };

        public int callbackOrder => 60;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            bool on = NotificationSetup.AndroidPush;
            string gradle = Path.Combine(path, "build.gradle"), manifest = Path.Combine(path, "src/main/AndroidManifest.xml"), source = Path.Combine(Application.dataPath, Source), target = Path.Combine(path, Target);
            if (on && (!File.Exists(gradle) || !File.Exists(manifest) || !File.Exists(source)))
            {
                Debug.LogWarning("[PawAI] Không thấy file để thêm thông báo đẩy Android, bản build này không có phần báo khi bạn xin qua chơi");
                on = false;
            }
            try
            {
                if (on)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    File.Copy(source, target, true);
                }
                else if (File.Exists(target)) File.Delete(target);   // Unity giữ lại project Gradle giữa các lần build
                Rewrite(gradle, s => EditGradle(s, on));
                Rewrite(manifest, s => EditManifest(s, on));
            }
            catch (Exception e)
            {
                if (File.Exists(target)) File.Delete(target);   // thiếu thư viện mà còn file này thì cả bản build hỏng
                Debug.LogWarning("[PawAI] Thêm thông báo đẩy Android lỗi, bản build này không có phần đó: " + e.Message);
            }
        }

        private static void Rewrite(string file, Func<string, string> edit)
        {
            if (!File.Exists(file)) return;
            string before = File.ReadAllText(file), after = edit(before);
            if (after != before) File.WriteAllText(file, after);
        }

        /// <summary>Gỡ đoạn đã thêm lần trước, cần thì thêm lại đúng 1 đoạn ở cuối.</summary>
        public static string EditGradle(string text, bool on)
        {
            int a = text.IndexOf(Begin, StringComparison.Ordinal), b = a < 0 ? -1 : text.IndexOf(End, a, StringComparison.Ordinal);
            if (b >= 0) text = text.Substring(0, a).TrimEnd('\r', '\n') + "\n" + text.Substring(b + End.Length).TrimStart('\r', '\n');
            if (!on) return text;
            text = text.TrimEnd('\r', '\n') + "\n\n" + Begin + "\ndependencies {\n";
            foreach (string lib in Libraries) text += "    implementation '" + lib + "'\n";
            return text + "}\n" + End + "\n";
        }

        public static string EditManifest(string text, bool on)
        {
            var doc = new XmlDocument { PreserveWhitespace = true };
            doc.LoadXml(text);
            XmlElement root = doc.DocumentElement, app = null;
            foreach (XmlNode n in root.ChildNodes)
                if (n is XmlElement e && e.Name == "application") app = e;
            if (on && app != null && Count(app) == Off.Length + 1) return text;   // đã có đủ từ lần build trước
            bool changed = false;
            if (app != null)
                for (int i = app.ChildNodes.Count - 1; i >= 0; i--)
                    if (app.ChildNodes[i] is XmlElement e && (e.Name == "service" && e.GetAttribute("name", Ns) == Service || e.Name == "meta-data" && Array.IndexOf(Off, e.GetAttribute("name", Ns)) >= 0))
                    {
                        app.RemoveChild(e);
                        changed = true;
                    }
            if (!on) return changed ? doc.OuterXml : text;
            if (app == null) app = (XmlElement)root.AppendChild(doc.CreateElement("application"));
            XmlElement service = Add(app, "service", "name", Service);
            service.SetAttribute("exported", Ns, "false");
            Add((XmlElement)service.AppendChild(doc.CreateElement("intent-filter")), "action", "name", "com.google.firebase.MESSAGING_EVENT");
            foreach (string name in Off) Add(app, "meta-data", "name", name).SetAttribute("value", Ns, "false");
            return doc.OuterXml;
        }

        private static int Count(XmlElement app)
        {
            int n = 0;
            foreach (XmlNode c in app.ChildNodes)
                if (c is XmlElement e && (e.GetAttribute("name", Ns) == Service || Array.IndexOf(Off, e.GetAttribute("name", Ns)) >= 0)) n++;
            return n;
        }

        private static XmlElement Add(XmlElement parent, string tag, string key, string value)
        {
            var e = (XmlElement)parent.AppendChild(parent.OwnerDocument.CreateElement(tag));
            e.SetAttribute(key, Ns, value);
            return e;
        }
    }
}
#endif
