using System;
using System.Numerics;

namespace PawFit.Garden.Scenery
{
    /// <summary>
    /// Số ngẫu nhiên tất định nhỏ gọn cho cảnh vật (xorshift): cùng hạt giống luôn ra cùng dãy trên mọi máy / mọi bản .NET
    /// (System.Random không hứa điều này) — nên vườn dựng lại lần nào cũng y hệt, ảnh xem trước khớp game.
    /// </summary>
    public sealed class SceneryRng
    {
        private uint _s;

        public SceneryRng(int seed)
        {
            _s = unchecked((uint)seed * 2654435761u + 0x9E3779B9u);
            if (_s == 0) _s = 1;
        }

        /// <summary>0..1 (không gồm 1).</summary>
        public float Next()
        {
            _s ^= _s << 13;
            _s ^= _s >> 17;
            _s ^= _s << 5;
            return (_s & 0xFFFFFF) / (float)0x1000000;
        }

        public float Range(float a, float b) => a + (b - a) * Next();
        public int Int(int n) => Math.Min(n - 1, (int)(Next() * n));
        public bool Chance(float p) => Next() < p;

        public Vector3 InSphere()
        {
            for (int i = 0; i < 8; i++)
            {
                var v = new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f));
                if (v.LengthSquared() <= 1f) return v;
            }
            return Vector3.Zero;
        }

        public Vector2 InDisc()
        {
            for (int i = 0; i < 8; i++)
            {
                var v = new Vector2(Range(-1f, 1f), Range(-1f, 1f));
                if (v.LengthSquared() <= 1f) return v;
            }
            return Vector2.Zero;
        }
    }
}
