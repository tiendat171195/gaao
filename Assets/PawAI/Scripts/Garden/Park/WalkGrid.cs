using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Garden
{
    /// <summary>
    /// Tìm đường đi vòng vật cản trên lưới ô vuông (C# thuần), dùng chung cho công viên (<see cref="ParkMap"/>) và vườn nhà (<see cref="YardMap"/>).
    /// Cùng đầu vào thì cùng đường đi, nên máy nào cũng thấy các bé đi giống nhau.
    /// </summary>
    public sealed class WalkGrid
    {
        /// <summary>Chừa vật cản bấy nhiêu cho thân bé.</summary>
        public const float Pad = 0.26f;
        private const float Cell = 0.4f;

        private readonly Func<Vector2, float, bool> _blocked;
        private readonly Func<Vector2, Vector2> _clamp;
        private readonly Vector2 _mid;
        private readonly int _halfX, _halfZ, _w, _h;
        private bool[] _free;

        /// <param name="blocked">(điểm, chừa bao nhiêu) → không đứng được.</param>
        /// <param name="mid">Ô giữa lưới đặt ở đâu; lưới rộng halfX, halfZ ô về mỗi phía.</param>
        public WalkGrid(Func<Vector2, float, bool> blocked, Func<Vector2, Vector2> clamp, Vector2 mid, int halfX, int halfZ)
        {
            _blocked = blocked ?? throw new ArgumentNullException(nameof(blocked));
            _clamp = clamp ?? throw new ArgumentNullException(nameof(clamp));
            _mid = mid;
            _halfX = halfX;
            _halfZ = halfZ;
            _w = halfX * 2 + 1;
            _h = halfZ * 2 + 1;
        }

        private Vector2 At(int cell) => _mid + new Vector2((cell % _w - _halfX) * Cell, (cell / _w - _halfZ) * Cell);

        private bool[] Free
        {
            get
            {
                if (_free != null) return _free;
                var f = new bool[_w * _h];
                for (int i = 0; i < f.Length; i++) f[i] = !_blocked(At(i), Pad);
                return _free = f;
            }
        }

        private int CellOf(Vector2 p)
        {
            p -= _mid;
            int x = (int)Math.Round(p.X / Cell) + _halfX, z = (int)Math.Round(p.Y / Cell) + _halfZ;
            return Math.Max(0, Math.Min(_h - 1, z)) * _w + Math.Max(0, Math.Min(_w - 1, x));
        }

        private int NearestFree(Vector2 p)
        {
            int c = CellOf(p), cx = c % _w, cz = c / _w, best = -1, far = Math.Max(_w, _h);
            float near = float.MaxValue;
            for (int r = 0; r < far && (best < 0 || r * Cell < near + Cell); r++)
                for (int z = cz - r; z <= cz + r; z++)
                    for (int x = cx - r; x <= cx + r; x++)
                    {
                        if (Math.Max(Math.Abs(x - cx), Math.Abs(z - cz)) != r || x < 0 || z < 0 || x >= _w || z >= _h || !Free[z * _w + x]) continue;
                        float d = Vector2.Distance(p, At(z * _w + x));
                        if (d >= near) continue;
                        near = d;
                        best = z * _w + x;
                    }
            return best;
        }

        /// <summary>Chỗ đứng được gần `p` nhất.</summary>
        public Vector2 Stand(Vector2 p)
        {
            p = _clamp(p);
            return _blocked(p, Pad) ? At(NearestFree(p)) : p;
        }

        private bool Clear(Vector2 a, Vector2 b)
        {
            float d = Vector2.Distance(a, b);
            int n = Math.Max(1, (int)Math.Ceiling(d / 0.12f));
            for (int i = 0; i <= n; i++)
                if (_blocked(Vector2.Lerp(a, b, i / (float)n), Pad - 0.03f)) return false;
            return true;
        }

        /// <summary>
        /// Các điểm phải đi qua từ `from` tới `to` (không kể `from`), vòng qua vật cản. `to` nằm trong vật cản thì tới chỗ gần nhất đứng được.
        /// </summary>
        public List<Vector2> Route(Vector2 from, Vector2 to)
        {
            to = Stand(to);
            var path = new List<Vector2>();
            if (Clear(from, to))
            {
                path.Add(to);
                return path;
            }
            bool[] free = Free;
            int start = NearestFree(from), goal = NearestFree(to);
            var cost = new float[_w * _h];
            var prev = new int[_w * _h];
            for (int i = 0; i < cost.Length; i++) cost[i] = float.MaxValue;
            var open = new SortedSet<(float, int)>();
            cost[start] = 0f;
            prev[start] = -1;
            Vector2 end = At(goal);
            open.Add((0f, start));
            while (open.Count > 0)
            {
                (float, int) top = open.Min;
                open.Remove(top);
                int c = top.Item2;
                if (c == goal) break;
                int cx = c % _w, cz = c / _w;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int x = cx + dx, z = cz + dz, k = z * _w + x;
                        if ((dx == 0 && dz == 0) || x < 0 || z < 0 || x >= _w || z >= _h || !free[k]) continue;
                        if (dx != 0 && dz != 0 && (!free[cz * _w + x] || !free[z * _w + cx])) continue;   // không cắt góc
                        float g = cost[c] + (dx != 0 && dz != 0 ? 1.4142f : 1f) * Cell;
                        if (g >= cost[k] - 1e-4f) continue;
                        if (cost[k] < float.MaxValue) open.Remove((cost[k] + Vector2.Distance(At(k), end), k));
                        cost[k] = g;
                        prev[k] = c;
                        open.Add((g + Vector2.Distance(At(k), end), k));
                    }
            }
            if (cost[goal] >= float.MaxValue)
            {
                path.Add(to);
                return path;
            }
            var raw = new List<Vector2> { to };
            for (int c = goal; c >= 0; c = prev[c]) raw.Add(At(c));
            raw.Reverse();
            Vector2 at = from;
            for (int i = 0; i < raw.Count;)   // kéo căng dây: nhìn thẳng được tới đâu thì đi thẳng tới đó
            {
                int far = i;
                for (int j = raw.Count - 1; j > i; j--)
                    if (Clear(at, raw[j]))
                    {
                        far = j;
                        break;
                    }
                at = raw[far];
                path.Add(at);
                i = far + 1;
            }
            return path;
        }
    }
}
