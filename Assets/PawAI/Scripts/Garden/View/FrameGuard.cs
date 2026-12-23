using PawAI.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Gắn <see cref="FrameGovernor"/> vào URP: máy tụt khung hình kéo dài thì vẽ cảnh 3D ở cỡ nhỏ hơn rồi phóng lên, cỏ dày co gần lại.
    /// HUD vẽ thẳng lên màn (ScreenSpaceOverlay) nên không bị mờ theo. Dùng chung cho vườn, đi dạo, săn quái, tháp, 1vs1.
    /// Trong Editor không tự chạy (khung hình của Editor không nói lên gì về điện thoại), chỉ thử bằng nút ở bảng DEV.
    /// </summary>
    public sealed class FrameGuard : MonoBehaviour
    {
        private static readonly float[] Scale = { 1f, 0.85f, 0.72f }, Grass = { 1f, 0.8f, 0.6f };

        private readonly FrameGovernor _governor = new FrameGovernor();
        private UniversalRenderPipelineAsset _urp;
        private float _scale0;
        private int _msaa0;
        private bool _forced;

        public static FrameGuard Current { get; private set; }

        /// <summary>Nấc đang dùng: 0 nét nhất … 2 nhẹ nhất.</summary>
        public int Level { get; private set; }

        /// <summary>Đang tự chỉnh (chưa bị ép nấc từ bảng DEV).</summary>
        public bool Auto => !_forced;

        private void Awake()
        {
            Current = this;
            GardenScenery.GrassReach = 1f;
        }

        private void Update()
        {
            if (_forced || Application.isEditor || !_governor.Step(Time.unscaledDeltaTime)) return;
            Apply(_governor.Level);
            Debug.Log("[PawAI] Máy chạy " + _governor.Fps.ToString("0") + " hình/giây: độ nét cảnh 3D sang nấc " + Level + " (0 nét nhất, 2 nhẹ nhất)");
        }

        /// <summary>Ép 1 nấc để so bằng mắt (bảng DEV); -1 = trả về tự chỉnh.</summary>
        public void Force(int level)
        {
            _forced = level >= 0;
            Apply(_forced ? Mathf.Min(level, FrameGovernor.MaxLevel) : _governor.Level);
        }

        private void Apply(int level)
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;
            if (_urp == null)   // nhớ cỡ gốc 1 lần để trả lại đúng như cũ
            {
                _urp = urp;
                _scale0 = urp.renderScale;
                _msaa0 = urp.msaaSampleCount;
            }
            Level = level;
            _urp.renderScale = _scale0 * Scale[level];
            _urp.msaaSampleCount = level >= 2 ? Mathf.Min(_msaa0, 2) : _msaa0;
            GardenScenery.GrassReach = Grass[level];
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
            if (_urp != null) Apply(0);   // URP Asset là file của project: trả về như cũ khi dừng Play
        }
    }
}
