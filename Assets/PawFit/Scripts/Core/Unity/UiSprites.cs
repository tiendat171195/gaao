using UnityEngine;

namespace PawFit.Core.Unity
{
    /// <summary>Hình nhỏ cho UI dựng bằng code (không cần file ảnh): chấm tròn mềm cho vết ngón tay, vòng gồng lực, bóng mờ hình vẽ.</summary>
    public static class UiSprites
    {
        private static Sprite _dot;

        /// <summary>Chấm tròn trắng 64 × 64, mép mịn 1 điểm ảnh (tô màu bằng Image.color).</summary>
        public static Sprite Dot()
        {
            if (_dot != null) return _dot;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - n * 0.5f, dy = y + 0.5f - n * 0.5f;
                    float a = Mathf.Clamp01(n * 0.5f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply();
            _dot = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f));
            return _dot;
        }
    }
}
