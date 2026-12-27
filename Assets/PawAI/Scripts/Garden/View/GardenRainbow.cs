using System.Collections.Generic;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Vẽ cầu vồng của vườn bằng hạt sáng: chỗ đứng, cỡ, màu lấy từ <see cref="RainbowArc"/>, không phụ thuộc máy quay. Vẽ trong suốt có so độ sâu nên
    /// cây, vòm hồng, ghế, bé đứng trước thì che nó.
    /// </summary>
    public sealed class GardenRainbow
    {
        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private float _level, _twinkleIn;
        private bool _placed;

        /// <summary>Đỉnh cầu vồng (thế giới).</summary>
        public Vector3 Top
        {
            get
            {
                Place();
                return V(RainbowArc.Top(_level));
            }
        }

        private void Place()
        {
            if (_placed) return;
            _placed = true;
            _level = Mathf.Max(GardenGround.WaterLevel, -2f);   // chân đứng ngang mặt hồ (vườn không có hồ: gần mặt đất)
            for (int y = 0; y < RainbowArc.Across; y++)
                for (int x = 0; x < RainbowArc.Along; x++)
                    _points.Add(V(RainbowArc.At(x / (RainbowArc.Along - 1f), y / (RainbowArc.Across - 1f), _level)));
        }

        /// <param name="shown">Đang hiện bao nhiêu 0..1 (hiện dần, nhạt dần).</param>
        /// <param name="eye">Chỗ máy quay: chỉ để làm mờ phần sát ống kính.</param>
        public void Draw(GlowFx fx, float shown, Vector3 eye, float dt)
        {
            Place();
            float fade = shown * shown * (3f - 2f * shown);
            _colors.Clear();
            for (int y = 0, i = 0; y < RainbowArc.Across; y++)
                for (int x = 0; x < RainbowArc.Along; x++, i++)
                {
                    float t = x / (RainbowArc.Along - 1f), k = y / (RainbowArc.Across - 1f);
                    System.Numerics.Vector3 c = RainbowArc.Hue(k);
                    _colors.Add(new Color(c.X, c.Y, c.Z, 0.5f * fade * RainbowArc.Strength(t, k) * RainbowArc.Near(Vector3.Distance(eye, _points[i]))));
                }
            fx.DrawSheet(_points, _colors, RainbowArc.Along, 0.3f);
            if ((_twinkleIn -= dt) > 0f || fade < 0.6f) return;
            _twinkleIn = Random.Range(0.25f, 0.6f);
            fx.Twinkle(V(RainbowArc.At(Random.Range(0.2f, 0.8f), Random.Range(0.15f, 0.85f), _level)), new Color(1f, 1f, 1f, 0.7f * fade), 0.2f, 0.6f, 60f);
        }

        private static Vector3 V(System.Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);
    }
}
