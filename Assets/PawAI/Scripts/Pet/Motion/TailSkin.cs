using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Pet
{
    /// <summary>
    /// Dọn trọng số da quanh gốc đuôi của model 3D (Dat 17/12: "phần đuôi và mông xấu, không liền mạch với thân").
    /// Bộ gắn xương tự động (Tools/Blender/meshy_rig.py) cho xương đuôi ăn loang vào mông: đốt 0–1 kéo cả da cách trục đuôi 10–16 cm
    /// trong khi ống đuôi chỉ dày ~5 cm, nên đuôi vẫy / buông là mông lõm, gập nếp, méo vuông. Ở đây: đo bán kính ống đuôi (từ các đốt giữa),
    /// đỉnh nào nằm ngoài ống thì trả phần trọng số đuôi về xương thân ("body"), chuyển mượt (gốc đuôi được rộng hơn 1 chút cho liền vào mông).
    /// Chạy lúc Unity nhập model (Editor/PetModelPostprocessor). C# thuần, test được.
    /// </summary>
    public static class TailSkin
    {
        /// <summary>Bán kính ống đuôi = phân vị này của khoảng cách tới trục đuôi (đỉnh thuộc các đốt giữa).</summary>
        public const float TubePercentile = 0.85f;

        /// <summary>Gốc đuôi được nới rộng thêm bấy nhiêu phần bán kính (liền vào mông), hết nới sau 1,5 đốt.</summary>
        public const float RootFlare = 0.6f, FlareSegments = 1.5f;

        /// <summary>Ngoài ống, trọng số đuôi giảm dần về 0 trong quãng bấy nhiêu phần bán kính.</summary>
        public const float Fade = 0.6f;

        /// <summary>Da mông chỉ có thể nằm cạnh mấy đốt đầu; qua khỏi đây mà nằm ngoài ống thì là vây, lửa, nơ của đuôi.</summary>
        public const float ButtEnd = 1.6f;

        /// <summary>Cần ít nhất bấy nhiêu đỉnh ở các đốt giữa mới đo được ống đuôi (ít hơn: không đụng tới).</summary>
        public const int MinTubeVerts = 20;

        /// <summary>
        /// Dọn trọng số tại chỗ. `pos` = vị trí đỉnh lúc nghỉ; `bones` / `weights` = 4 xương + 4 trọng số mỗi đỉnh (độ dài 4·n, chỉ số trong bảng xương
        /// của lưới); `tail` = chỉ số các đốt đuôi trong bảng xương (gốc → chóp); `chain` = điểm khớp gốc của từng đốt + chóp đuôi (dài tail.Length + 1,
        /// cùng toạ độ với `pos`); `body` = chỉ số xương thân nhận lại trọng số. Trả về số đỉnh đã đổi (0 = không đổi gì).
        /// </summary>
        public static int Tidy(IReadOnlyList<Vector3> pos, int[] bones, float[] weights, int[] tail, IReadOnlyList<Vector3> chain, int body)
        {
            int n = pos?.Count ?? 0;
            if (n == 0 || tail == null || tail.Length < 3 || chain == null || chain.Count < tail.Length + 1 || body < 0) return 0;
            if (bones == null || weights == null || bones.Length < 4 * n || weights.Length < 4 * n) return 0;
            float radius = TubeRadius(pos, bones, weights, tail, chain);
            if (radius <= 0f) return 0;

            int changed = 0;
            var acc = new Dictionary<int, float>(8);
            for (int v = 0; v < n; v++)
            {
                float tw = 0f;
                for (int k = 0; k < 4; k++)
                    if (IsTail(bones[4 * v + k], tail)) tw += weights[4 * v + k];
                if (tw <= 1e-4f) continue;
                float d = Distance(pos[v], chain, out float along);
                float allow = radius * (1f + RootFlare * Clamp01(1f - along / FlareSegments));
                float f = Smooth(Clamp01((d - allow) / (Fade * radius))) * (1f - Smooth(Clamp01((along - ButtEnd) / 0.7f)));   // xa mông: đó là vây / lửa ở đuôi, vẫn của đuôi
                if (f <= 1e-4f) continue;

                acc.Clear();
                for (int k = 0; k < 4; k++)
                {
                    int b = bones[4 * v + k];
                    float w = weights[4 * v + k];
                    if (w <= 0f) continue;
                    if (IsTail(b, tail)) w *= 1f - f;
                    acc[b] = (acc.TryGetValue(b, out float o) ? o : 0f) + w;
                }
                acc[body] = (acc.TryGetValue(body, out float bw) ? bw : 0f) + tw * f;
                Write(acc, bones, weights, v);
                changed++;
            }
            return changed;
        }

        /// <summary>
        /// Vây đuôi, chóp lửa (mảng da nhô hẳn ra ngoài ống đuôi) đi cứng theo đúng đốt nó mọc ra: bộ gắn xương tự động chia mỗi góc vây cho 1 đốt khác nhau,
        /// đuôi cuộn là vây bị vặn thành sợi mảnh. `tris` = tam giác của lưới. Trả về số đỉnh đã đổi.
        /// </summary>
        public static int Fins(IReadOnlyList<Vector3> pos, IReadOnlyList<int> tris, int[] bones, float[] weights, int[] tail, IReadOnlyList<Vector3> chain)
        {
            int n = pos?.Count ?? 0;
            if (n == 0 || tris == null || tail == null || tail.Length < 3 || chain == null || chain.Count < tail.Length + 1) return 0;
            float radius = Core(pos, bones, weights, tail, chain);
            if (radius <= 0f) return 0;
            // đỉnh trùng chỗ (đường may UV) coi như 1
            var seat = new Dictionary<(int, int, int), int>();
            var up = new int[n];
            for (int v = 0; v < n; v++)
            {
                var key = ((int)MathF.Round(pos[v].X * 5000f), (int)MathF.Round(pos[v].Y * 5000f), (int)MathF.Round(pos[v].Z * 5000f));
                if (seat.TryGetValue(key, out int s)) up[v] = s;
                else seat[key] = up[v] = v;
            }
            var far = new float[n];   // 0 = trong ống, 1 = hẳn ngoài vây
            for (int v = 0; v < n; v++)
            {
                float tw = 0f;
                for (int k = 0; k < 4; k++)
                    if (IsTail(bones[4 * v + k], tail)) tw += weights[4 * v + k];
                if (tw < 0.5f) continue;
                float d = Distance(pos[v], chain, out float along);
                if (along > ButtEnd) far[v] = Smooth(Clamp01((d - 1.35f * radius) / (0.6f * radius)));
            }
            var root = new int[n];
            for (int v = 0; v < n; v++) root[v] = up[v];
            int Find(int a)
            {
                while (root[a] != a) a = root[a] = root[root[a]];
                return a;
            }
            for (int t = 0; t + 2 < tris.Count; t += 3)
                for (int e = 0; e < 3; e++)
                {
                    int a = tris[t + e], b = tris[t + (e + 1) % 3];
                    if (far[a] > 0f && far[b] > 0f) root[Find(a)] = Find(b);
                }
            // chỗ vây nối vào ống: đỉnh vừa ra khỏi ống bỏ phiếu xem vây mọc từ đốt nào
            var votes = new Dictionary<int, float[]>();
            for (int v = 0; v < n; v++)
            {
                if (far[v] <= 0f) continue;
                int c = Find(v);
                if (!votes.TryGetValue(c, out float[] vote)) votes[c] = vote = new float[tail.Length];
                float near = 1.02f - far[v];
                for (int k = 0; k < 4; k++)
                {
                    int s = Array.IndexOf(tail, bones[4 * v + k]);
                    if (s >= 0) vote[s] += weights[4 * v + k] * near * near;
                }
            }
            int changed = 0;
            var acc = new Dictionary<int, float>(8);
            for (int v = 0; v < n; v++)
            {
                if (far[v] <= 0f) continue;
                float[] vote = votes[Find(v)];
                int best = 0;
                for (int s = 1; s < vote.Length; s++)
                    if (vote[s] > vote[best]) best = s;
                acc.Clear();
                for (int k = 0; k < 4; k++)
                {
                    float w = weights[4 * v + k] * (1f - far[v]);
                    if (w > 0f) acc[bones[4 * v + k]] = (acc.TryGetValue(bones[4 * v + k], out float o) ? o : 0f) + w;
                }
                acc[tail[best]] = (acc.TryGetValue(tail[best], out float t0) ? t0 : 0f) + far[v];
                Write(acc, bones, weights, v);
                changed++;
            }
            return changed;
        }

        /// <summary>Bán kính lõi đuôi (trung vị, không để vây kéo lên).</summary>
        private static float Core(IReadOnlyList<Vector3> pos, int[] bones, float[] weights, int[] tail, IReadOnlyList<Vector3> chain)
        {
            var d = new List<float>();
            for (int v = 0; v < pos.Count; v++)
            {
                if (weights[4 * v] < 0.5f || !IsTail(bones[4 * v], tail)) continue;
                float x = Distance(pos[v], chain, out float along);
                if (along > ButtEnd && along < tail.Length - 1) d.Add(x);
            }
            if (d.Count < MinTubeVerts) return 0f;
            d.Sort();
            return d[d.Count / 2];
        }

        /// <summary>Bán kính ống đuôi đo từ đỉnh có xương chính là các đốt giữa (bỏ đốt gốc — chỗ loang — và đốt chóp); 0 = không đo được.</summary>
        public static float TubeRadius(IReadOnlyList<Vector3> pos, int[] bones, float[] weights, int[] tail, IReadOnlyList<Vector3> chain)
        {
            int lo = 2, hi = Math.Max(lo + 1, tail.Length - 1);
            var d = new List<float>();
            for (int v = 0; v < pos.Count; v++)
            {
                int best = -1;
                float bw = 0f;
                for (int k = 0; k < 4; k++)
                    if (weights[4 * v + k] > bw)
                    {
                        bw = weights[4 * v + k];
                        best = bones[4 * v + k];
                    }
                int seg = Array.IndexOf(tail, best);
                if (seg < lo || seg >= hi) continue;
                d.Add(Distance(pos[v], chain, out _));
            }
            if (d.Count < MinTubeVerts) return 0f;
            d.Sort();
            return d[Math.Min(d.Count - 1, (int)(d.Count * TubePercentile))];
        }

        /// <summary>Khoảng cách tới trục đuôi (đường gấp khúc qua các khớp) + vị trí dọc trục tính bằng số đốt (0 = gốc).</summary>
        public static float Distance(Vector3 p, IReadOnlyList<Vector3> chain, out float along)
        {
            float best = float.MaxValue;
            along = 0f;
            for (int i = 0; i + 1 < chain.Count; i++)
            {
                Vector3 a = chain[i], ab = chain[i + 1] - a;
                float l2 = Math.Max(1e-12f, ab.LengthSquared());
                float t = Clamp01(Vector3.Dot(p - a, ab) / l2);
                float dd = Vector3.Distance(p, a + ab * t);
                if (dd < best)
                {
                    best = dd;
                    along = i + t;
                }
            }
            return best;
        }

        /// <summary>Giữ 4 xương nặng nhất, chuẩn hoá tổng = 1, ghi lại vào slot của đỉnh `v` (thứ tự nặng → nhẹ như Unity).</summary>
        private static void Write(Dictionary<int, float> acc, int[] bones, float[] weights, int v)
        {
            var list = new List<KeyValuePair<int, float>>(acc);
            list.Sort((x, y) => y.Value.CompareTo(x.Value));
            float sum = 0f;
            for (int k = 0; k < 4 && k < list.Count; k++) sum += Math.Max(0f, list[k].Value);
            if (sum <= 1e-8f) return;
            for (int k = 0; k < 4; k++)
            {
                bool has = k < list.Count && list[k].Value > 0f;
                bones[4 * v + k] = has ? list[k].Key : 0;
                weights[4 * v + k] = has ? list[k].Value / sum : 0f;
            }
        }

        private static bool IsTail(int bone, int[] tail) => Array.IndexOf(tail, bone) >= 0;

        private static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;

        private static float Smooth(float x) => x * x * (3f - 2f * x);
    }
}
