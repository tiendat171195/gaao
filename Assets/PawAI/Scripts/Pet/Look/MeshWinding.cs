using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Pet
{
    /// <summary>
    /// Lưới lộn mặt (24/12/2026): Cat_Ultimate_Water xuất ra với phần lớn mặt quay vào trong, vài mảng thì quay đúng. Shader chỉ vẽ mặt trước nên trong
    /// game bé bị thủng, nhìn xuyên vào ruột. Sửa lúc nhập model (Editor/PetModelPostprocessor):
    ///  * lan từ tam giác này sang tam giác kề qua cạnh chung, lật cho cả mảng liền cùng chiều (đỉnh trùng chỗ ở đường nối UV coi là 1);
    ///  * mảng nào có thể tích âm (mặt quay vào trong) thì lật cả mảng; pháp tuyến ngược với mặt lưới thì đảo theo.
    /// Lưới đã đúng thì không đổi gì.
    /// </summary>
    public static class MeshWinding
    {
        /// <summary>
        /// Lưới đã lành: mặt nào cũng cùng phía với pháp tuyến của nó và cả lưới bọc thể tích dương → không được lật gì nữa. Model rối (cạnh dính 3-4 mặt, mép
        /// hở) đã vá sẵn trong FBX bằng Tools/Blender/mend_mesh.py; lan theo cạnh chung như <see cref="Repair"/> lại làm hỏng mấy lưới đó.
        /// </summary>
        public static bool Sound(IReadOnlyList<Vector3> pos, int[] tris, IReadOnlyList<Vector3> normals)
        {
            if (normals == null || normals.Count != pos.Count) return false;
            double vol = 0;
            for (int i = 0; i + 2 < tris.Length; i += 3)
            {
                int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                Vector3 n = Vector3.Cross(pos[b] - pos[a], pos[c] - pos[a]);
                if (n.LengthSquared() > 1e-16f && Vector3.Dot(n, normals[a] + normals[b] + normals[c]) < 0f) return false;
                vol += Vector3.Dot(pos[a], Vector3.Cross(pos[b], pos[c]));
            }
            return vol > 0;
        }

        /// <summary>Sửa `tris` tại chỗ (đỉnh theo toạ độ Unity). Trả số tam giác đã lật.</summary>
        public static int Repair(IReadOnlyList<Vector3> pos, int[] tris)
        {
            int n = tris.Length / 3;
            int[] weld = Weld(pos);

            // cạnh (không hướng) → các tam giác kề
            var edges = new Dictionary<long, List<int>>(n * 2);
            for (int t = 0; t < n; t++)
                for (int k = 0; k < 3; k++)
                {
                    int a = weld[tris[3 * t + k]], b = weld[tris[3 * t + (k + 1) % 3]];
                    if (a == b) continue;
                    long key = ((long)Math.Min(a, b) << 32) | (uint)Math.Max(a, b);
                    if (!edges.TryGetValue(key, out List<int> l)) edges[key] = l = new List<int>(2);
                    l.Add(a < b ? t : ~t);   // dấu = chiều đi của cạnh trong tam giác
                }

            var state = new sbyte[n];   // 0 chưa xét, 1 giữ, -1 lật
            var queue = new Queue<int>();
            var part = new List<int>();
            int flipped = 0;
            for (int s = 0; s < n; s++)
            {
                if (state[s] != 0) continue;
                state[s] = 1;
                queue.Enqueue(s);
                part.Clear();
                while (queue.Count > 0)
                {
                    int t = queue.Dequeue();
                    part.Add(t);
                    for (int k = 0; k < 3; k++)
                    {
                        int a = weld[tris[3 * t + k]], b = weld[tris[3 * t + (k + 1) % 3]];
                        if (a == b) continue;
                        List<int> l = edges[((long)Math.Min(a, b) << 32) | (uint)Math.Max(a, b)];
                        if (l.Count != 2) continue;   // cạnh hở / nhiều hơn 2 mặt: không suy được chiều
                        int other = l[0] >= 0 ? l[0] : ~l[0], mine = l[0];
                        int theirs = l[1];
                        if (other == t)
                        {
                            other = l[1] >= 0 ? l[1] : ~l[1];
                        }
                        else (mine, theirs) = (theirs, mine);
                        if (other == t || state[other] != 0) continue;
                        bool sameWay = (mine >= 0) == (theirs >= 0);   // 2 mặt kề đúng chiều thì đi cạnh chung ngược nhau
                        state[other] = (sbyte)(sameWay ? -state[t] : state[t]);
                        queue.Enqueue(other);
                    }
                }
                Vector3 mid = Vector3.Zero;
                foreach (int t in part) mid += pos[tris[3 * t]] / part.Count;
                double vol = 0;
                foreach (int t in part)
                    vol += state[t] * Vector3.Dot(pos[tris[3 * t]] - mid, Vector3.Cross(pos[tris[3 * t + 1]] - mid, pos[tris[3 * t + 2]] - mid));
                foreach (int t in part)
                {
                    if (vol < 0) state[t] = (sbyte)-state[t];
                    if (state[t] > 0) continue;
                    (tris[3 * t + 1], tris[3 * t + 2]) = (tris[3 * t + 2], tris[3 * t + 1]);
                    flipped++;
                }
            }
            return flipped;
        }

        /// <summary>Sau khi sửa chiều mặt: đảo pháp tuyến nào đang chỉ ngược với mặt lưới quanh nó.</summary>
        public static void FixNormals(IReadOnlyList<Vector3> pos, int[] tris, Vector3[] normals)
        {
            int[] weld = Weld(pos);
            var sum = new Vector3[pos.Count];
            for (int i = 0; i + 2 < tris.Length; i += 3)
            {
                Vector3 c = Vector3.Cross(pos[tris[i + 1]] - pos[tris[i]], pos[tris[i + 2]] - pos[tris[i]]);
                for (int k = 0; k < 3; k++) sum[weld[tris[i + k]]] += c;
            }
            for (int i = 0; i < normals.Length; i++)
            {
                Vector3 g = sum[weld[i]];
                if (g.LengthSquared() < 1e-20f) continue;
                float d = Vector3.Dot(normals[i], Vector3.Normalize(g));
                if (Math.Abs(d) < 0.2f) normals[i] = Vector3.Normalize(g);   // đỉnh nằm giữa 2 mảng ngược chiều: pháp tuyến cũ triệt tiêu, lấy theo lưới
                else if (d < 0f) normals[i] = -normals[i];
            }
        }

        /// <summary>Mỗi đỉnh → chỉ số đỉnh đầu tiên cùng vị trí.</summary>
        internal static int[] Weld(IReadOnlyList<Vector3> pos)
        {
            var first = new Dictionary<(int, int, int), int>(pos.Count);
            var map = new int[pos.Count];
            for (int i = 0; i < map.Length; i++)
            {
                var key = ((int)Math.Round(pos[i].X * 20000f), (int)Math.Round(pos[i].Y * 20000f), (int)Math.Round(pos[i].Z * 20000f));
                if (!first.TryGetValue(key, out int j)) first[key] = j = i;
                map[i] = j;
            }
            return map;
        }
    }
}
