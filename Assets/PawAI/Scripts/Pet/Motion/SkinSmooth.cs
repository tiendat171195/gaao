using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Pet
{
    /// <summary>
    /// Làm mượt trọng số da của model 3D (24/12): file Hunyuan gắn xương tự động nên ở vai, nách, háng, cổ trọng số đổi đột ngột giữa 2 đỉnh kề nhau;
    /// gập mạnh (giơ tay cào, nằm, cúi đầu) là da gãy thành cạnh, lòi mấy tam giác nhọn. Cho trọng số "loang" theo mặt lưới vài cm: chỗ nối cong đều.
    /// Mặt (mắt, mũi, tai) và bàn chân giữ gần như cứng để không méo nét. Loang dọc theo da nên 2 chân cạnh nhau không dính vào nhau.
    /// C# thuần: chạy lúc Unity nhập model (Editor/PetModelPostprocessor) và trong Tools/PetPreview, lúc chơi không tốn gì.
    /// </summary>
    public static class SkinSmooth
    {
        /// <summary>
        /// Sửa `bones` / `weights` tại chỗ (4 mỗi đỉnh). `radius` = loang xa chừng này (m); trả số đỉnh có đổi.
        /// </summary>
        public static int Relax(IReadOnlyList<Vector3> pos, IReadOnlyList<int> tris, int[] bones, float[] weights, IReadOnlyList<string> names, float radius = 0.04f)
        {
            int n = pos?.Count ?? 0, nb = names?.Count ?? 0;
            if (n == 0 || nb == 0 || tris == null || bones == null || weights == null || bones.Length < 4 * n || weights.Length < 4 * n) return 0;

            // gộp đỉnh trùng chỗ (đường may UV) để loang không bị cắt ở đường may
            var id = new int[n];
            var first = new List<int>();
            var seen = new Dictionary<(int, int, int), int>();
            for (int v = 0; v < n; v++)
            {
                Vector3 p = pos[v];
                var key = ((int)MathF.Round(p.X * 2e4f), (int)MathF.Round(p.Y * 2e4f), (int)MathF.Round(p.Z * 2e4f));
                if (!seen.TryGetValue(key, out int g))
                {
                    seen[key] = g = first.Count;
                    first.Add(v);
                }
                id[v] = g;
            }
            int c = first.Count;
            var near = new HashSet<int>[c];
            for (int i = 0; i < c; i++) near[i] = new HashSet<int>();
            float edge = 0f;
            int edges = 0;
            for (int t = 0; t + 2 < tris.Count; t += 3)
                for (int k = 0; k < 3; k++)
                {
                    int a = id[tris[t + k]], b = id[tris[t + (k + 1) % 3]];
                    if (a == b) continue;
                    near[b].Add(a);
                    if (!near[a].Add(b)) continue;
                    edge += (pos[first[a]] - pos[first[b]]).Length();
                    edges++;
                }
            if (edges == 0) return 0;
            edge /= edges;
            int rounds = Math.Min(60, Math.Max(1, (int)MathF.Ceiling(2f * radius * radius / Math.Max(1e-8f, edge * edge))));

            // 1 hàng / đỉnh gộp, 1 cột / xương
            var w = new float[c * nb];
            for (int i = 0; i < c; i++)
                for (int k = 0; k < 4; k++)
                {
                    int b = bones[4 * first[i] + k];
                    if (b >= 0 && b < nb) w[i * nb + b] += Math.Max(0f, weights[4 * first[i] + k]);
                }
            var soft = new float[c];
            for (int i = 0; i < c; i++)
            {
                float head = 0f, foot = 0f, tail = 0f;
                for (int b = 0; b < nb; b++)
                {
                    float x = w[i * nb + b];
                    if (x <= 0f) continue;
                    if (IsHead(names[b])) head += x;
                    else if (IsFoot(names[b])) foot += x;
                    else if (names[b].StartsWith("tail_", StringComparison.Ordinal)) tail += x;
                }
                float hard = Math.Max(Step(0.9f, 1f, head), Math.Max(Step(0.7f, 1f, foot), 0.7f * Step(0.8f, 1f, tail)));
                soft[i] = 0.6f * (1f - 0.97f * hard);
            }
            var nbr = new int[c][];
            var rate = new float[c][];
            for (int i = 0; i < c; i++)
            {
                nbr[i] = new int[near[i].Count];
                near[i].CopyTo(nbr[i]);
                rate[i] = new float[nbr[i].Length];
                float sum = 0f;
                for (int k = 0; k < nbr[i].Length; k++) sum += rate[i][k] = 1f / Math.Max(1e-5f, (pos[first[nbr[i][k]]] - pos[first[i]]).Length());
                for (int k = 0; k < nbr[i].Length; k++) rate[i][k] /= Math.Max(1e-6f, sum);
            }
            var next = new float[w.Length];
            int[] pair = Pairs(names, out int chest, out int body);
            for (int r = 0; r < rounds + 8; r++)
            {
                if (r == rounds) Crotch(w, c, nb, pair, chest, body, nbr, i => pos[first[i]], 1.75f * radius);   // rồi loang thêm vài lượt cho chỗ nối hết gờ
                for (int i = 0; i < c; i++)
                {
                    int row = i * nb;
                    float s = nbr[i].Length > 0 ? soft[i] : 0f;
                    for (int b = 0; b < nb; b++) next[row + b] = w[row + b] * (1f - s);
                    if (s <= 0f) continue;
                    for (int k = 0; k < nbr[i].Length; k++)
                    {
                        int from = nbr[i][k] * nb;
                        float q = rate[i][k] * s;
                        for (int b = 0; b < nb; b++) next[row + b] += w[from + b] * q;
                    }
                }
                (w, next) = (next, w);
            }

            var bb = new int[nb];
            var ww = new float[nb];
            int changed = 0;
            for (int v = 0; v < n; v++)
            {
                int row = id[v] * nb;
                for (int b = 0; b < nb; b++)
                {
                    bb[b] = b;
                    ww[b] = w[row + b] > 0.004f ? w[row + b] : 0f;
                }
                float was = weights[4 * v];
                int top = bones[4 * v];
                SoftFlesh.Store(bones, weights, v, bb, ww, nb);
                if (top != bones[4 * v] || Math.Abs(was - weights[4 * v]) > 1e-3f) changed++;
            }
            return changed;
        }

        /// <summary>Mỗi xương thuộc chân nào: 1 / 2 = trước trái / phải, 3 / 4 = sau trái / phải, 0 = không phải chân.</summary>
        private static int[] Pairs(IReadOnlyList<string> names, out int chest, out int body)
        {
            var p = new int[names.Count];
            chest = body = -1;
            for (int b = 0; b < p.Length; b++)
            {
                string s = names[b] ?? "";
                if (s == SpeciesBones.Chest) chest = b;
                else if (s == SpeciesBones.Body) body = b;
                p[b] = s.StartsWith("leg_fl", StringComparison.Ordinal) ? 1 : s.StartsWith("leg_fr", StringComparison.Ordinal) ? 2
                     : s.StartsWith("leg_bl", StringComparison.Ordinal) ? 3 : s.StartsWith("leg_br", StringComparison.Ordinal) ? 4 : 0;
            }
            return p;
        }

        /// <summary>
        /// Da ức / háng nằm giữa 2 chân mà ăn theo CẢ 2 chân thì mỗi bước đi bị kéo toạc: chỗ đó trả hẳn về ngực / hông, rồi trọng số chân
        /// lớn dần theo quãng đường trên mặt da (`reach` m) nên không có cạnh lưới nào phải gánh hết độ lệch.
        /// </summary>
        private static void Crotch(float[] w, int c, int nb, int[] pair, int chest, int body, int[][] nbr, Func<int, Vector3> at, float reach)
        {
            var sum = new float[5];
            var far = new float[c];
            for (int side = 1; side <= 3; side += 2)
            {
                int to = side == 1 ? chest : body;
                if (to < 0) continue;
                var open = new SortedSet<(float d, int i)>();
                for (int i = 0; i < c; i++)
                {
                    Array.Clear(sum, 0, 5);
                    for (int b = 0; b < nb; b++) sum[pair[b]] += w[i * nb + b];
                    far[i] = Math.Min(sum[side], sum[side + 1]) > 0.1f ? 0f : float.MaxValue;
                    if (far[i] == 0f) open.Add((0f, i));
                }
                while (open.Count > 0)
                {
                    (float d, int i) = open.Min;
                    open.Remove((d, i));
                    foreach (int j in nbr[i])
                    {
                        float x = d + (at(j) - at(i)).Length();
                        if (x >= far[j] || x >= reach) continue;
                        if (far[j] < float.MaxValue) open.Remove((far[j], j));
                        far[j] = x;
                        open.Add((x, j));
                    }
                }
                for (int i = 0; i < c; i++)
                {
                    if (far[i] >= reach) continue;
                    float k = Math.Min(1f, 1.05f * far[i] / reach), moved = 0f;
                    int row = i * nb;
                    for (int b = 0; b < nb; b++)
                    {
                        if (pair[b] != side && pair[b] != side + 1) continue;
                        moved += w[row + b] * (1f - k);
                        w[row + b] *= k;
                    }
                    w[row + to] += moved;
                }
            }
        }

        private static bool IsHead(string b) => b == SpeciesBones.Head || b == "jaw" || b.StartsWith("ear_", StringComparison.Ordinal) || b.StartsWith("socket_", StringComparison.Ordinal);

        private static bool IsFoot(string b) => b.EndsWith("_foot", StringComparison.Ordinal);

        private static float Step(float a, float b, float x)
        {
            x = (x - a) / (b - a);
            x = x < 0f ? 0f : x > 1f ? 1f : x;
            return x * x * (3f - 2f * x);
        }
    }
}
