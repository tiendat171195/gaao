namespace PawAI.Core
{
    /// <summary>Tên thư mục trong persistentDataPath mà nút xóa hết của bảng DEV giữ lại.</summary>
    public static class SaveLayout
    {
        /// <summary>File bộ não AI tải về (hơn 500 MB): không phải dữ liệu chơi.</summary>
        public const string Models = "models";
    }
}

#if UNITY_EDITOR || DEVELOPMENT_BUILD || PAWAI_TEST
namespace PawAI.Core
{
    using System;
    using System.Collections.Generic;
    using System.IO;

    /// <summary>
    /// Xóa hết để chơi lại từ đầu như mới cài (Dat 26/12: "nút reset all trong dev tool", "xóa coin và mọi thứ"). Không có trong bản phát hành.
    ///
    /// Xóa theo kiểu "xóa hết trừ danh sách giữ": file lưu mới của tính năng nào thêm sau cũng tự bị xóa, không phải khai báo ở đây.
    /// Làm 2 bước để service đang chạy không ghi đè lại sau khi xóa: <see cref="Request"/> chỉ để lại 1 file đánh dấu rồi App mở lại game,
    /// <see cref="Run"/> xóa lúc game vừa khởi động, trước khi có service nào.
    /// </summary>
    public static class FreshStart
    {
        public const string Marker = "xoa_het.flag";

        /// <summary>
        /// Thứ KHÔNG phải của lần chơi: bộ não AI đã tải; thư mục của chính Unity (Unity: nhật ký đơn của gói In-App Purchasing; il2cpp: file chạy game); log.
        /// </summary>
        public static readonly string[] Keep = { SaveLayout.Models, "Unity", "il2cpp", "Player.log", "Player-prev.log" };

        /// <summary>Hẹn xóa ở lần khởi động tới. carry = 1 dòng chữ trả lại sau khi xóa (địa chỉ máy chủ gõ ở bảng DEV).</summary>
        public static void Request(string root, string carry = null)
        {
            Directory.CreateDirectory(root);
            File.WriteAllText(Path.Combine(root, Marker), carry ?? "");
        }

        public static bool Pending(string root) => File.Exists(Path.Combine(root, Marker));

        /// <summary>
        /// Có hẹn thì xóa rồi trả true. clearPrefs = xóa PlayerPrefs. left = thứ không xóa được (rỗng = sạch). File đánh dấu xóa sau cùng: đang xóa mà máy tắt
        /// thì lần sau xóa tiếp; có file kẹt thì vẫn bỏ dấu, kẻo lần mở nào cũng xóa.
        /// </summary>
        public static bool Run(string root, Action clearPrefs, out string carry, out List<string> left)
        {
            carry = null;
            left = new List<string>();
            string marker = Path.Combine(root, Marker);
            if (!File.Exists(marker)) return false;
            string text = File.ReadAllText(marker).Trim();
            carry = text.Length > 0 ? text : null;
            foreach (string path in Directory.GetFileSystemEntries(root))
            {
                string name = Path.GetFileName(path);
                if (name == Marker || Array.IndexOf(Keep, name) >= 0) continue;
                try
                {
                    if (Directory.Exists(path)) Directory.Delete(path, true);
                    else File.Delete(path);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    left.Add(name + ": " + e.Message);
                }
            }
            clearPrefs?.Invoke();
            File.Delete(marker);
            return true;
        }
    }
}
#endif
