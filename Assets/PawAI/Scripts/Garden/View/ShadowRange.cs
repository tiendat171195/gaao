using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Tầm vẽ bóng đổ của URP vừa khít khung nhìn (22/12): bản đồ bóng có số điểm cố định, tầm càng ngắn thì bóng lá trên cỏ càng nét.
    /// Vườn gọi <see cref="Fit"/> mỗi khung (lại gần, ra xa, hạ máy); rời vườn thì <see cref="Reset"/> về tầm rộng cho màn đấu, đi dạo.
    /// </summary>
    public static class ShadowRange
    {
        /// <summary>Tầm bóng ngoài vườn (m), bằng mặc định của URP.</summary>
        public const float Default = 50f;

        /// <summary>Tầm cần (m) để phủ tới mép trên khung hình: máy cao `height` m so với mặt đất, cúi `pitch` độ, góc nhìn dọc `fov` độ.</summary>
        public static float Needed(float height, float pitch, float fov)
        {
            float top = Mathf.Max(9f, pitch - fov * 0.5f);   // tia ở mép trên màn hình; gần ngang thì chặn lại
            return Mathf.Clamp(Mathf.Max(0f, height) / Mathf.Sin(top * Mathf.Deg2Rad) * 1.12f, 18f, 95f);
        }

        public static void Fit(Camera cam, float groundY)
        {
            if (cam == null) return;
            Transform t = cam.transform;
            float pitch = Mathf.Asin(Mathf.Clamp(-t.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            Set(Mathf.Ceil(Needed(t.position.y - groundY, pitch, cam.fieldOfView) / 2f) * 2f);   // nấc 2 m: kéo máy từ từ thì bóng không rung
        }

        public static void Reset() => Set(Default);

        private static void Set(float range)
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null && Mathf.Abs(urp.shadowDistance - range) > 0.01f) urp.shadowDistance = range;
        }
    }
}
