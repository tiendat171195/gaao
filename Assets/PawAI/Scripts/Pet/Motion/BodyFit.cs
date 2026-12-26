using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Pet
{
    /// <summary>
    /// Số đo thân thật của lưới model 3D (24/12): các điểm lồi nhất của bụng / ngực / mông / đầu, để bộ chuyển động biết da nằm ở đâu:
    /// nằm thì bụng chạm đúng mặt đất (không lún, không lơ lửng), đầu / thân không chìm xuống đất, đuôi không xuyên vào người.
    /// Đo 1 lần lúc dựng bé, sau khi lưới đã nắn theo DNA + độ mập. Toạ độ model (gốc dưới chân, Y lên, mặt nhìn +Z). C# thuần.
    /// </summary>
    public sealed class BodyFit
    {
        /// <summary>1 điểm da bám cứng theo xương `Bone`.</summary>
        public readonly struct Point
        {
            public readonly string Bone;
            public readonly Vector3 At;

            public Point(string bone, Vector3 at)
            {
                Bone = bone;
                At = at;
            }
        }

        public readonly List<Point> Torso = new List<Point>(), Head = new List<Point>();

        /// <summary>Mông chỗ nối đuôi (da nửa thân nửa đuôi): chỉ để không thò qua tường, không dùng khi đo chỗ chạm đất.</summary>
        public readonly List<Point> Rump = new List<Point>();
        private const string RumpKey = "#rump";

        /// <summary>Chỗ thấp nhất của thân lúc đứng (m): bụng / ngực cách đất bấy nhiêu.</summary>
        public float BellyY;

        /// <summary>Nửa bề ngang thân, bán kính ống đuôi, bán kính đầu (m).</summary>
        public float HalfWidth, TailRadius, HeadRadius;

        /// <summary>Độ dày thật của ống đuôi ở từng khớp (gốc → chóp): đuôi cáo, đuôi bông phình giữa / phình chóp. null = không đo được.</summary>
        public float[] TailRadii;

        /// <summary>Điểm da nhô ra nhất của từng đốt chân (theo tên xương): ngồi, nằm, vắt chân thì cẳng / gót / bàn vừa chạm đất, không lún.</summary>
        public readonly Dictionary<string, List<Point>> Legs = new Dictionary<string, List<Point>>();

        public Vector3 HeadCenter;

        /// <summary>Đỉnh da đầu (không tai): đặt mũ, nơ, đồ ngậm (<see cref="HeadWear"/>).</summary>
        public readonly List<Vector3> HeadSkin = new List<Vector3>();

        /// <summary>Đỉnh da thật kèm trọng số: đo chỗ chạm đất đúng tới từng mm ở dáng đang hiện.</summary>
        public GroundSkin Skin;

        /// <summary>26 hướng đều quanh khối cầu: mỗi xương thân lấy điểm xa nhất theo từng hướng.</summary>
        private static readonly Vector3[] Dirs = MakeDirs();

        private static Vector3[] MakeDirs()
        {
            var d = new List<Vector3>();
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    for (int z = -1; z <= 1; z++)
                        if (x != 0 || y != 0 || z != 0) d.Add(Vector3.Normalize(new Vector3(x, y, z)));
            return d.ToArray();
        }

        private static string Group(string bone)
        {
            if (string.IsNullOrEmpty(bone)) return null;
            string b = SoftFlesh.HostOf(bone) ?? bone;
            switch (b)
            {
                case SpeciesBones.Body:
                case "waist":
                case SpeciesBones.Chest:
                case SpeciesBones.Neck:
                case SpeciesBones.Head:
                    return b;
                case "jaw":
                    return SpeciesBones.Head;
                default:
                    return null;
            }
        }

        /// <summary>
        /// Đo từ lưới: `pos` = đỉnh lúc nghỉ, `bones` / `weights` = 4 mỗi đỉnh (chỉ số trong `names`), `tail` = điểm khớp đuôi gốc → chóp (có thể null).
        /// null = lưới thiếu dữ liệu.
        /// </summary>
        public static BodyFit Measure(IReadOnlyList<Vector3> pos, int[] bones, float[] weights, IReadOnlyList<string> names, IReadOnlyList<Vector3> tail = null)
        {
            int n = pos?.Count ?? 0;
            if (n == 0 || names == null || bones == null || weights == null || bones.Length < 4 * n || weights.Length < 4 * n) return null;
            var kind = new string[names.Count];
            bool[] isTail = new bool[names.Count], isLeg = new bool[names.Count];
            for (int i = 0; i < kind.Length; i++)
            {
                kind[i] = Group(names[i]);
                isLeg[i] = names[i] != null && names[i].StartsWith("leg_", StringComparison.Ordinal);
                isTail[i] = names[i] != null && names[i].StartsWith("tail_", StringComparison.Ordinal);
            }
            var best = new Dictionary<string, (float[] d, Vector3[] p)>();
            var acc = new Dictionary<string, float>();
            var tube = new List<float>();
            var rings = new List<float>[Math.Max(1, tail?.Count ?? 0)];
            for (int i = 0; i < rings.Length; i++) rings[i] = new List<float>();
            Vector3 lo = new Vector3(float.MaxValue), hi = new Vector3(float.MinValue);
            var fit = new BodyFit { BellyY = float.MaxValue };
            for (int v = 0; v < n; v++)
            {
                acc.Clear();
                float tw = 0f;
                for (int k = 0; k < 4; k++)
                {
                    float w = weights[4 * v + k];
                    int b = bones[4 * v + k];
                    if (w <= 0f || b < 0 || b >= kind.Length) continue;
                    if (isTail[b]) tw += w;
                    if (w > 0.6f && isLeg[b]) Far(best, names[b], pos[v]);
                    if (kind[b] == null) continue;
                    acc.TryGetValue(kind[b], out float s);
                    acc[kind[b]] = s + w;
                }
                if (tw > 0.95f && tail != null && tail.Count > 3)
                {
                    float off = TailSkin.Distance(pos[v], tail, out float along);
                    tube.Add(off);
                    rings[Math.Min(rings.Length - 1, (int)(along + 0.5f))].Add(off);
                }
                string top = null;
                float tv = 0f, sum = 0f;
                foreach (KeyValuePair<string, float> kv in acc)
                {
                    sum += kv.Value;
                    if (kv.Value > tv)
                    {
                        tv = kv.Value;
                        top = kv.Key;
                    }
                }
                if (top == SpeciesBones.Body && tw > 0.15f && tv > 0.3f) Far(best, RumpKey, pos[v]);
                if (top == null || sum < 0.7f || (top == SpeciesBones.Head && tv < 0.9f)) continue;   // da chân / tai / đuôi, chỗ nối cổ: không tính
                Vector3 p = pos[v];
                if (top == SpeciesBones.Head)
                {
                    fit.HeadSkin.Add(p);
                    lo = Vector3.Min(lo, p);
                    hi = Vector3.Max(hi, p);
                }
                else
                {
                    fit.BellyY = Math.Min(fit.BellyY, p.Y);
                    if (top == "waist" || top == SpeciesBones.Body) fit.HalfWidth = Math.Max(fit.HalfWidth, Math.Abs(p.X));
                }
                Far(best, top, p);
            }
            foreach (KeyValuePair<string, (float[] d, Vector3[] p)> kv in best)
            {
                List<Point> to = kv.Key == SpeciesBones.Head ? fit.Head : kv.Key == RumpKey ? fit.Rump : fit.Torso;
                if (kv.Key.StartsWith("leg_", StringComparison.Ordinal)) fit.Legs[kv.Key] = to = new List<Point>();
                var seen = new HashSet<Vector3>();
                for (int d = 0; d < Dirs.Length; d++)
                    if (kv.Value.d[d] > float.MinValue && seen.Add(kv.Value.p[d])) to.Add(new Point(kv.Key == RumpKey ? SpeciesBones.Body : kv.Key, kv.Value.p[d]));
            }
            if (fit.Torso.Count == 0) return null;
            fit.Skin = GroundSkin.Build(pos, bones, weights, names);
            if (hi.X > lo.X)
            {
                fit.HeadCenter = (lo + hi) * 0.5f;
                Vector3 s = hi - lo;
                fit.HeadRadius = (s.X + s.Y + s.Z) / 6f;
            }
            if (tube.Count > 8)
            {
                tube.Sort();
                fit.TailRadius = tube[(int)(tube.Count * 0.7f)];
                fit.TailRadii = new float[rings.Length];
                for (int i = 0; i < rings.Length; i++)
                {
                    rings[i].Sort();
                    fit.TailRadii[i] = rings[i].Count > 4 ? rings[i][(int)(rings[i].Count * 0.9f)] : i > 0 ? fit.TailRadii[i - 1] : fit.TailRadius;
                }
            }
            return fit;
        }

        private static void Far(Dictionary<string, (float[] d, Vector3[] p)> best, string group, Vector3 p)
        {
            if (!best.TryGetValue(group, out var e))
            {
                e = (new float[Dirs.Length], new Vector3[Dirs.Length]);
                for (int d = 0; d < Dirs.Length; d++) e.d[d] = float.MinValue;
                best[group] = e;
            }
            for (int d = 0; d < Dirs.Length; d++)
            {
                float x = Vector3.Dot(p, Dirs[d]);
                if (x <= e.d[d]) continue;
                e.d[d] = x;
                e.p[d] = p;
            }
        }
    }
}
