using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace PawFit.EditorTools
{
    /// <summary>
    /// Kiểm tra thư viện chạy AI của plugin LLMUnity (Phase 15.1).
    /// LLMUnity tự tải thư viện LlamaLib lúc MỞ Unity (vào Assets/StreamingAssets/LlamaLib-...), lúc build chỉ chuyển file đã có vào
    /// bản build. Chưa tải xong (vừa cài plugin, mạng chậm, tải lỗi) thì bản build thiếu thư viện mà không báo gì: lên điện thoại
    /// bé không nghĩ bằng AI được, Console đỏ "Unable to load DLL 'libllamalib_android'". Lớp này kiểm trước + sau khi build Android.
    /// </summary>
    public static class LlmLibraryCheck
    {
        /// <summary>Tên thư viện Android của LlamaLib (file .so cho ARM64).</summary>
        public const string AndroidLib = "libllamalib_android";

        /// <summary>Đường dẫn trong APK (AAB thêm "base/" phía trước).</summary>
        private const string ApkEntry = "arm64-v8a/" + AndroidLib + ".so";

        /// <summary>File thư viện Android ARM64 có trong project (rỗng = LLMUnity chưa tải xong).</summary>
        public static List<string> AndroidLibraries()
        {
            var found = new List<string>();
            try
            {
                foreach (string f in Directory.GetFiles(Application.dataPath, AndroidLib + "*.so", SearchOption.AllDirectories))
                    if (f.IndexOf("arm64", StringComparison.OrdinalIgnoreCase) >= 0) found.Add(f.Replace('\\', '/'));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawFit] Không tìm được thư viện AI: " + e.Message);
            }
            return found;
        }

        private static string Missing =>
            "Chưa thấy thư viện chạy AI cho Android (" + AndroidLib + "*.so) trong project.\n\n" +
            "Plugin LLMUnity tự tải thư viện này lúc mở Unity (cần mạng, vài trăm MB). Vừa cài plugin thì có thể chưa tải xong.\n" +
            "Cách sửa: đóng Unity, mở lại, chờ vài phút (xem Console có dòng LLMUnity tải LlamaLib), rồi chạy menu " +
            "PawFit ▸ Bộ não AI ▸ Kiểm tra thư viện AI.\n\nBuild không có thư viện thì game vẫn chạy, chỉ là bé không nghĩ bằng AI được.";

        [MenuItem("PawFit/Bộ não AI/Kiểm tra thư viện AI")]
        public static void CheckMenu()
        {
#if PAWFIT_LLM
            List<string> libs = AndroidLibraries();
            if (libs.Count == 0)
            {
                EditorUtility.DisplayDialog("PawFit · thiếu thư viện AI", Missing, "OK");
                return;
            }
            EditorUtility.DisplayDialog("PawFit · thư viện AI", "Đã có thư viện chạy AI cho Android:\n" + string.Join("\n", Short(libs)) +
                                        "\n\nBuild Android bây giờ sẽ có AI.", "OK");
#else
            EditorUtility.DisplayDialog("PawFit · chưa cài plugin", "Chưa cài plugin LLMUnity (gói ai.undream.llm từ bản 3.0.0).\n" +
                                        "Cài theo Docs/BUILD.md mục 16. Không cài thì bé vẫn có bộ não thường.", "OK");
#endif
        }

        /// <summary>Trước khi build Android: đã cài plugin mà thiếu thư viện thì hỏi. false = thôi không build.</summary>
        public static bool BeforeBuild(BuildTarget target)
        {
#if PAWFIT_LLM
            if (target != BuildTarget.Android || AndroidLibraries().Count > 0) return true;
            return EditorUtility.DisplayDialog("PawFit · thiếu thư viện AI", Missing, "Vẫn build (không có AI)", "Thôi");
#else
            return true;
#endif
        }

        /// <summary>Sau khi build Android: mở file APK / AAB xem có thư viện AI không (đọc tên file trong gói zip).</summary>
        public static void AfterBuild(BuildTarget target, string output)
        {
#if PAWFIT_LLM
            if (target != BuildTarget.Android || string.IsNullOrEmpty(output) || !File.Exists(output)) return;
            bool has;
            try
            {
                has = Contains(output, Encoding.ASCII.GetBytes(ApkEntry));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawFit] Không đọc được bản build để kiểm thư viện AI: " + e.Message);
                return;
            }
            if (has)
            {
                Debug.Log("[PawFit] Bản build có thư viện AI (" + AndroidLib + ".so) ✓");
                return;
            }
            Debug.LogError("[PawFit] Bản build KHÔNG có thư viện AI " + AndroidLib + ".so: bé sẽ không nghĩ bằng AI được (game vẫn chạy). " +
                           "Xem Docs/BUILD.md mục 16.");
            EditorUtility.DisplayDialog("PawFit · bản build thiếu thư viện AI", "Bản build không có " + AndroidLib + ".so.\n\n" + Missing, "OK");
#endif
        }

        /// <summary>Tìm 1 dãy byte trong file (tên file trong zip lưu nguyên chữ ở mục lục cuối gói), đọc từng khúc cho đỡ tốn RAM.</summary>
        private static bool Contains(string path, byte[] pattern)
        {
            const int chunk = 1 << 20;
            var buf = new byte[chunk + pattern.Length];
            using (FileStream fs = File.OpenRead(path))
            {
                int keep = 0;
                while (true)
                {
                    int read = fs.Read(buf, keep, chunk);
                    if (read <= 0) return false;
                    int len = keep + read;
                    for (int i = 0; i + pattern.Length <= len; i++)
                    {
                        int j = 0;
                        while (j < pattern.Length && buf[i + j] == pattern[j]) j++;
                        if (j == pattern.Length) return true;
                    }
                    keep = Math.Min(pattern.Length - 1, len);   // giữ đuôi khúc trước: tên nằm vắt qua 2 khúc vẫn thấy
                    Array.Copy(buf, len - keep, buf, 0, keep);
                }
            }
        }

        private static IEnumerable<string> Short(List<string> paths)
        {
            string root = Path.GetDirectoryName(Application.dataPath)?.Replace('\\', '/') + "/";
            foreach (string p in paths) yield return p.StartsWith(root, StringComparison.Ordinal) ? p.Substring(root.Length) : p;
        }
    }
}
