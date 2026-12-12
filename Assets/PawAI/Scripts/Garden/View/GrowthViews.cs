using System;
using PawAI.Pet;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Chữ nhỏ bay lên trên đầu bé (Phase 23): "+5 phút lớn" mỗi lần làm việc tốt. Luôn quay về camera, mờ dần rồi tự xóa.
    /// </summary>
    public sealed class FloatingText : MonoBehaviour
    {
        private TextMesh _text;
        private Vector3 _start;
        private float _t;
        private Camera _cam;
        private Color _color;

        public const float Seconds = 1.6f;

        public static FloatingText Show(Vector3 worldPos, string text, Color color)
        {
            var go = new GameObject("FloatingText");
            go.transform.position = worldPos;
            var f = go.AddComponent<FloatingText>();
            f._start = worldPos;
            f._color = color;
            f._text = MemorialView.Text3D(go.transform, Vector3.zero, text, 0.16f, color, FontStyle.Bold);
            f._cam = Camera.main;
            return f;
        }

        private void Update()
        {
            _t += Time.deltaTime / Seconds;
            transform.position = _start + Vector3.up * (0.5f * Mathf.Sqrt(Mathf.Clamp01(_t)));
            if (_cam != null) transform.rotation = Quaternion.LookRotation(transform.position - _cam.transform.position);
            float a = _t < 0.7f ? 1f : Mathf.Clamp01((1f - _t) / 0.3f);
            if (_text != null) _text.color = new Color(_color.r, _color.g, _color.b, a);
            if (_t >= 1f) Destroy(gameObject);
        }
    }

    /// <summary>Chữ cho người chơi về giờ lớn (Phase 23, chỉ đọc EvolutionService).</summary>
    public static class GrowthText
    {
        /// <summary>"+5 phút lớn", "+1 giờ lớn".</summary>
        public static string Gained(double minutes)
        {
            if (minutes >= 60 - 1e-6 && Math.Abs(minutes % 60) < 1e-6) return "+" + (int)Math.Round(minutes / 60) + " giờ lớn";
            return "+" + Math.Max(1, (int)Math.Round(minutes)) + " phút lớn";
        }

        /// <summary>Thời gian còn lại tới lần lớn sau (giờ lớn ≈ giờ thật khi bé khỏe): "~18 giờ", "~3 ngày", "dưới 1 giờ".</summary>
        public static string Left(double hours)
        {
            if (hours < 1) return "dưới 1 giờ";
            if (hours < 48) return "~" + (int)Math.Ceiling(hours) + " giờ";
            return "~" + (int)Math.Round(hours / 24) + " ngày";
        }

        /// <summary>Dòng phụ trên chip tên: giai đoạn + lúc lớn tiếp (hoặc "chạm bé để lớn!").</summary>
        public static string Chip(EvolutionService evo, string stageName)
        {
            if (evo == null) return stageName;
            if (evo.IsEvolutionPending) return stageName + " · chạm bé để lớn!";
            if (evo.NextStage == null) return stageName;
            if (evo.NextStage == EvolutionStage.Ultimate && evo.HoursToNext <= 0)
            {
                var need = evo.UltimateNeeds;
                return stageName + (need.Count > 0 ? " · Ultimate cần " + need[0] : " · sắp lên Ultimate");
            }
            return stageName + " · lớn sau " + Left(evo.HoursToNext);
        }
    }
}
