using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PawAI.EditorTools
{
    /// <summary>
    /// Soát model ngoài trước khi build (Dat 17/12: bản Android có cây bạch dương, biển Thám hiểm... xám xanh trơn).
    /// Unity không phải lúc nào cũng gắn ảnh nhúng trong FBX vào vật liệu, nên game gắn ảnh riêng
    /// Resources/ModelTextures/&lt;TênFile&gt;_Albedo (ModelTextures.Fill). Thiếu ảnh đó = model xám trơn trên máy.
    ///  * Model thiếu ảnh riêng mà FBX có ảnh nhúng: tự chép ảnh nhúng ra (đúng từng byte, như Tools/Blender/garden_slots.py).
    ///  * Còn thiếu (FBX không có ảnh) hoặc vật liệu không phải shader URP / PawAI: báo, hỏi có build tiếp không.
    /// Menu: PawAI ▸ Kiểm model ngoài (ảnh màu + vật liệu URP).
    /// </summary>
    public static class ModelTextureCheck
    {
        private const string Res = "Assets/PawAI/Resources/";
        private const string TexFolder = Res + "ModelTextures/";
        private static readonly string[] ModelFolders = { "Garden/Models", "Garden/Props", "Battle/Monsters", "Pets/Species" };
        private static readonly string[] TexExts = { ".jpg", ".jpeg", ".png", ".tga" };

        [MenuItem("PawAI/Kiểm model ngoài (ảnh màu + vật liệu URP)")]
        public static void CheckMenu()
        {
            int fixedCount = FixMissingAlbedo();
            List<string> problems = Problems();
            string head = fixedCount > 0 ? "Đã chép ảnh màu cho " + fixedCount + " model (xem Console).\n\n" : "";
            if (problems.Count == 0)
            {
                Debug.Log("[PawAI] Model ngoài: đủ ảnh màu, vật liệu URP");
                EditorUtility.DisplayDialog("PawAI · model ngoài", head + "Mọi model đều có ảnh màu riêng, vật liệu dùng shader URP.", "OK");
                return;
            }
            foreach (string p in problems) Debug.LogError("[PawAI] " + p);
            EditorUtility.DisplayDialog("PawAI · model ngoài", head + Summary(problems), "OK");
        }

        /// <summary>Gọi trước khi build: tự chép ảnh thiếu, còn lỗi thì hỏi. false = không build.</summary>
        public static bool BeforeBuild()
        {
            FixMissingAlbedo();
            List<string> problems = Problems();
            if (problems.Count == 0) return true;
            foreach (string p in problems) Debug.LogError("[PawAI] " + p);
            return EditorUtility.DisplayDialog("PawAI · model sẽ xám trơn", Summary(problems), "Vẫn build", "Thôi");
        }

        private static string Summary(List<string> problems)
        {
            string list = string.Join("\n", problems.Take(12));
            if (problems.Count > 12) list += "\n... và " + (problems.Count - 12) + " lỗi nữa (xem Console)";
            return problems.Count + " model có thể hiện xám trơn / sai màu trên máy:\n\n" + list;
        }

        private static IEnumerable<string> Models()
        {
            foreach (string folder in ModelFolders)
            {
                string d = Res + folder;
                if (!Directory.Exists(d)) continue;
                foreach (string f in Directory.GetFiles(d).OrderBy(x => x, StringComparer.Ordinal))
                {
                    string ext = Path.GetExtension(f).ToLowerInvariant();
                    if (ext == ".fbx" || ext == ".glb" || ext == ".gltf") yield return f.Replace('\\', '/');
                }
            }
        }

        private static bool HasAlbedo(string name) => TexExts.Any(e => File.Exists(TexFolder + name + "_Albedo" + e));

        /// <summary>Các vấn đề còn lại: thiếu ảnh riêng, vật liệu nhập không phải shader URP / PawAI.</summary>
        public static List<string> Problems()
        {
            var list = new List<string>();
            foreach (string path in Models())
            {
                string name = Path.GetFileNameWithoutExtension(path);
                if (!HasAlbedo(name)) list.Add(name + ": thiếu ModelTextures/" + name + "_Albedo.jpg");
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (!(o is Material m)) continue;
                    string sh = m.shader != null ? m.shader.name : "(không có shader)";
                    if (!IsUrp(sh)) list.Add(name + ": vật liệu " + m.name + " dùng shader " + sh + " (không phải URP)");
                }
            }
            return list;
        }

        private static bool IsUrp(string shader) =>
            shader.StartsWith("Universal Render Pipeline/", StringComparison.Ordinal) || shader.StartsWith("PawAI/", StringComparison.Ordinal) ||
            shader.StartsWith("Shader Graphs/", StringComparison.Ordinal);

        /// <summary>Model FBX thiếu ảnh riêng mà có ảnh nhúng: chép ảnh nhúng ra ModelTextures. Trả số model đã chép.</summary>
        public static int FixMissingAlbedo()
        {
            int n = 0;
            foreach (string path in Models())
            {
                string name = Path.GetFileNameWithoutExtension(path);
                if (HasAlbedo(name) || !path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) continue;
                byte[] img = FirstEmbeddedImage(File.ReadAllBytes(path), out bool jpeg);
                if (img == null) continue;
                Directory.CreateDirectory(TexFolder);
                string dst = TexFolder + name + "_Albedo" + (jpeg ? ".jpg" : ".png");
                File.WriteAllBytes(dst, img);
                Debug.LogWarning("[PawAI] " + name + " thiếu ảnh màu riêng: đã chép ảnh nhúng trong FBX ra " + dst + " — nhớ commit file này");
                n++;
            }
            if (n > 0) AssetDatabase.Refresh();
            return n;
        }

        /// <summary>Ảnh nhúng đầu tiên trong FBX nhị phân: thuộc tính Content kiểu 'R' (1 byte 'R' + độ dài int32 + dữ liệu ảnh).</summary>
        public static byte[] FirstEmbeddedImage(byte[] b, out bool jpeg)
        {
            jpeg = false;
            for (int i = 5; i + 3 < b.Length; i++)
            {
                bool jpg = b[i] == 0xFF && b[i + 1] == 0xD8 && b[i + 2] == 0xFF;
                bool png = b[i] == 0x89 && b[i + 1] == (byte)'P' && b[i + 2] == (byte)'N' && b[i + 3] == (byte)'G';
                if ((!jpg && !png) || b[i - 5] != (byte)'R') continue;
                int len = BitConverter.ToInt32(b, i - 4);
                if (len <= 0 || i + len > b.Length) continue;
                jpeg = jpg;
                var img = new byte[len];
                Array.Copy(b, i, img, 0, len);
                return img;
            }
            return null;
        }
    }
}
