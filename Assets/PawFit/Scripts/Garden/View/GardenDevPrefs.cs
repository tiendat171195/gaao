using UnityEngine;

namespace PawFit.Garden.View
{
    /// <summary>
    /// Công tắc DEV của vườn 3D (Phase 21.6): dùng model ngoài cho cảnh vật, quay về vườn khối cũ. Vườn chỉ dựng 1 lần lúc vào game
    /// nên công tắc được lưu (PlayerPrefs) và áp dụng ở lần mở app sau. Bản phát hành không đọc (luôn vườn 3D + model ngoài nếu có).
    /// </summary>
    public static class GardenDevPrefs
    {
        private const string LegacyKey = "PawFit.Dev.LegacyGarden";
        private const string ModelsKey = "PawFit.Dev.SceneryModels";

        /// <summary>Gọi trước khi vào vườn (GameBootstrap, chỉ bản dev).</summary>
        public static void Load()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            GardenBuilder.Legacy = PlayerPrefs.GetInt(LegacyKey, 0) == 1;
            SceneryModels.Enabled = PlayerPrefs.GetInt(ModelsKey, 1) == 1;
#endif
        }

        /// <summary>Lưu công tắc hiện tại (bảng DEV vừa đổi).</summary>
        public static void Save()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            PlayerPrefs.SetInt(LegacyKey, GardenBuilder.Legacy ? 1 : 0);
            PlayerPrefs.SetInt(ModelsKey, SceneryModels.Enabled ? 1 : 0);
            PlayerPrefs.Save();
#endif
        }
    }
}
