using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PawAI.EditorTools
{
    /// <summary>
    /// Chất lượng hình của URP Asset do menu Setup tạo (Assets/PawAI/Settings/PawAI_URP.asset) + không gian màu Linear.
    /// Vườn làm lại 22/12 cần: bóng mềm (nắng lọt qua tán lá), khử răng cưa 4× (mép lá, ngọn cỏ mịn), màu trộn trong Linear như ánh sáng thật.
    /// URP Asset cũ của bạn được chỉnh 1 lần khi mở Unity (ghi dấu trong userData của file); sau đó bạn tự chỉnh tay thì game không đè lại.
    /// </summary>
    public static class PawAIQuality
    {
        private const string UrpPath = "Assets/PawAI/Settings/PawAI_URP.asset";
        private const string Stamp = "PawAI quality 2";

        [InitializeOnLoadMethod]
        private static void OnEditorLoad() => EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlaying) return;
            AssetImporter file = AssetImporter.GetAtPath(UrpPath);
            if (file != null && file.userData != Stamp) ApplyUrp(false);
            if (PlayerSettings.colorSpace != ColorSpace.Linear)
                Debug.LogWarning("[PawAI] Project đang ở không gian màu Gamma: vườn sẽ gắt và tối hơn ảnh xem thử. Bấm menu PawAI ▸ Setup Project để chuyển sang Linear (Unity nhập lại ảnh, mất vài phút).");
        };

        /// <summary>Chỉnh URP Asset của game. `force` = false: chỉ khi chưa chỉnh lần nào ở bản này.</summary>
        public static void ApplyUrp(bool force)
        {
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpPath);
            AssetImporter file = AssetImporter.GetAtPath(UrpPath);
            if (urp == null || file == null || (!force && file.userData == Stamp)) return;
            var so = new SerializedObject(urp);
            // Bóng đổ 1 tầng: game tự co tầm bóng vừa khung nhìn (ShadowRange) nên 1 tầng 2048 đã nét ~1,3 cm / điểm, rẻ hơn 2 tầng
            Int(so, "m_MainLightShadowmapResolution", 2048);
            Int(so, "m_ShadowCascadeCount", 1);
            Num(so, "m_ShadowDistance", 40f);
            Num(so, "m_ShadowDepthBias", 1f);
            Num(so, "m_ShadowNormalBias", 0.6f);
            Bool(so, "m_SoftShadowsSupported", true);
            Int(so, "m_SoftShadowQuality", 2);   // Medium: mép bóng lá mềm, điện thoại tầm trung chạy được
            Int(so, "m_MSAA", 4);
            Bool(so, "m_SupportsHDR", true);     // Bloom của đèn, đom đóm, hiệu ứng chiêu
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(urp);
            AssetDatabase.SaveAssets();
            file.userData = Stamp;
            file.SaveAndReimport();
            Debug.Log("[PawAI] Đã chỉnh chất lượng hình trong " + UrpPath + ": bóng mềm, khử răng cưa 4×.");
        }

        /// <summary>Không gian màu Linear (màu trộn như ánh sáng thật). Đang Gamma thì Unity nhập lại ảnh, mất vài phút.</summary>
        public static void UseLinearColor()
        {
            if (PlayerSettings.colorSpace == ColorSpace.Linear) return;
            Debug.Log("[PawAI] Chuyển project sang không gian màu Linear — Unity nhập lại ảnh, chờ vài phút.");
            PlayerSettings.colorSpace = ColorSpace.Linear;
        }

        private static void Int(SerializedObject so, string field, int v)
        {
            SerializedProperty p = Find(so, field);
            if (p != null) p.intValue = v;
        }

        private static void Num(SerializedObject so, string field, float v)
        {
            SerializedProperty p = Find(so, field);
            if (p != null) p.floatValue = v;
        }

        private static void Bool(SerializedObject so, string field, bool v)
        {
            SerializedProperty p = Find(so, field);
            if (p != null) p.boolValue = v;
        }

        /// <summary>Trường của URP Asset; bản URP khác đổi tên trường thì bỏ qua + báo, không hỏng gì.</summary>
        private static SerializedProperty Find(SerializedObject so, string field)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null) Debug.LogWarning("[PawAI] URP Asset không có trường " + field + " (bản URP khác?) — giữ giá trị mặc định.");
            return p;
        }
    }
}
