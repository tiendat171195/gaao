using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Công tắc DEV của vườn 3D (Phase 21.6): dùng model ngoài cho cảnh vật, quay về vườn khối cũ. Vườn chỉ dựng 1 lần lúc vào game
    /// nên công tắc được lưu (PlayerPrefs) và áp dụng ở lần mở app sau. Bản phát hành không đọc (luôn vườn 3D + model ngoài nếu có).
    /// </summary>
    public static class GardenDevPrefs
    {
        private const string LegacyKey = "PawAI.Dev.LegacyGarden";
        private const string ModelsKey = "PawAI.Dev.SceneryModels";
        private const string DeferredKey = "PawAI.Dev.DeferredFeatures";

        /// <summary>
        /// Bảng DEV ▸ bật 5 tính năng gác lại của Phase 1 (đi dạo, PvP, dạy trò, bếp, quầy hàng) để test. Lưu lại, áp dụng ở lần mở app
        /// sau (vườn chỉ dựng 1 lần). Bản phát hành không đọc nên luôn đúng bản Phase 1.
        /// </summary>
        public static bool DeferredFeatures;

        /// <summary>Gọi trước khi vào vườn (GameBootstrap, chỉ bản dev).</summary>
        public static void Load()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            GardenBuilder.Legacy = PlayerPrefs.GetInt(LegacyKey, 0) == 1;
            SceneryModels.Enabled = PlayerPrefs.GetInt(ModelsKey, 1) == 1;
            DeferredFeatures = PlayerPrefs.GetInt(DeferredKey, 0) == 1;
            if (DeferredFeatures) PawAI.Core.Features.EnableAll();
            else PawAI.Core.Features.Reset();
#endif
        }

        /// <summary>Lưu công tắc hiện tại (bảng DEV vừa đổi).</summary>
        public static void Save()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            PlayerPrefs.SetInt(LegacyKey, GardenBuilder.Legacy ? 1 : 0);
            PlayerPrefs.SetInt(ModelsKey, SceneryModels.Enabled ? 1 : 0);
            PlayerPrefs.SetInt(DeferredKey, DeferredFeatures ? 1 : 0);
            PlayerPrefs.Save();
#endif
        }
    }
}
