using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Công tắc DEV của vườn 3D (Phase 21.6) và "tính năng gác lại" của Phase 1, lưu ở PlayerPrefs.
    /// Dat 13/12/2026 gọn bảng DEV về Phase 1: các công tắc này không còn trên bảng, nên lúc mở app luôn về đúng bản Phase 1
    /// (vườn 3D, model ngoài, 8 tính năng gác đều tắt) và xóa giá trị cũ đã lưu, kẻo máy test bị kẹt ở chế độ cũ mà không tắt được.
    /// Phase 2-3 bật lại tính năng = đổi mặc định ở <see cref="PawAI.Core.Features.Reset"/>. Bản phát hành không đọc.
    /// </summary>
    public static class GardenDevPrefs
    {
        private const string LegacyKey = "PawAI.Dev.LegacyGarden";
        private const string ModelsKey = "PawAI.Dev.SceneryModels";
        private const string DeferredKey = "PawAI.Dev.DeferredFeatures";

        /// <summary>Gọi trước khi vào vườn (GameBootstrap, chỉ bản dev).</summary>
        public static void Load()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            GardenBuilder.Legacy = false;
            SceneryModels.Enabled = true;
            PawAI.Core.Features.Reset();
            PlayerPrefs.DeleteKey(LegacyKey);
            PlayerPrefs.DeleteKey(ModelsKey);
            PlayerPrefs.DeleteKey(DeferredKey);
#endif
        }
    }
}
