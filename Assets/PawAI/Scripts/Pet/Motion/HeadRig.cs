using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Pet
{
    /// <summary>
    /// Chỉnh lại khớp đầu + trọng số da đầu của model 3D (2/1, Dat: "phần cử động xương ... xương cử động sai thì sửa").
    /// Bộ gắn xương tự động đo cả bờm, giáp, cánh vào "đầu" nên ở 5 bé Ultimate và Adult Ánh Sáng:
    ///  - khớp đầu nằm trong NGỰC (cổ và ngực xếp ngược phía trên nó): bé ngoái đầu là giáp vai, cánh, ngực xoay theo;
    ///  - khớp hàm ăn vào yếm ngực: há miệng thì ngực phập phồng. Các bé khác thì hàm ăn cả mõm trên lẫn mũi;
    ///  - sừng (mèo Lửa, mũ sắt) bị coi là tai: cụp tai là sừng nghiêng theo, còn tai thật đứng yên.
    /// Ở đây đặt lại theo mặt thật (2 mắt đo sẵn trong file mí, mũi dò trên lưới) và chia lại da: đầu / cổ / ngực theo mặt cắt ngang cằm,
    /// hàm = chỉ phần dưới đường miệng, tai = mảng da nối liền với chóp tai. Chạy lúc Unity nhập model (Editor/PetModelPostprocessor)
    /// và trong Tools/PetPreview. C# thuần; cỡ tính theo khoảng cách 2 mắt.
    /// </summary>
    public static class HeadRig
    {
        public const string Jaw = "jaw";

        /// <summary>Xương có thể bị dời (con của chúng giữ nguyên chỗ trừ khi cũng có tên ở đây).</summary>
        public static readonly string[] Joints =
        {
            SpeciesBones.Chest, SpeciesBones.Neck, SpeciesBones.Head, Jaw, SpeciesBones.EarL, SpeciesBones.EarL + "_tip", SpeciesBones.EarR, SpeciesBones.EarR + "_tip",
            SpeciesBones.SocketMouth, SpeciesBones.SocketHeadTop,
        };

        /// <summary>Tiền tố của 3 mốc giữ chỗ cũ (đầu, chóp đầu, mõm) để ghép file mí mắt vào model sau khi khớp đã dời.</summary>
        public const string Mark = "mark_";

        /// <summary>
        /// Sửa `bones` / `weights` tại chỗ (4 mỗi đỉnh) và trả chỗ mới của các khớp cần dời. `eyes` = tâm + hướng nhìn của 2 mắt, cùng hệ toạ độ với `pos`.
        /// Rỗng = thiếu xương / mắt, để nguyên model.
        /// </summary>
        public static Dictionary<string, Vector3> Refit(IReadOnlyList<Vector3> pos, IReadOnlyList<int> tris, int[] bones, float[] weights, IReadOnlyList<string> names,
                                                        Func<string, Vector3?> joint, Vector3 eye0, Vector3 eye1, Vector3 look)
        {
            var moved = new Dictionary<string, Vector3>();
            int n = pos?.Count ?? 0;
            if (n == 0 || tris == null || bones == null || weights == null || names == null || bones.Length < 4 * n || weights.Length < 4 * n) return moved;
            int Index(string b)
            {
                for (int i = 0; i < names.Count; i++)
                    if (names[i] == b) return i;
                return -1;
            }
            int iHead = Index(SpeciesBones.Head), iNeck = Index(SpeciesBones.Neck), iChest = Index(SpeciesBones.Chest), iJaw = Index(Jaw);
            int[] iEar = { Index(SpeciesBones.EarL), Index(SpeciesBones.EarR) }, iTip = { Index(SpeciesBones.EarL + "_tip"), Index(SpeciesBones.EarR + "_tip") };
            Vector3? head = joint(SpeciesBones.Head);
            if (iHead < 0 || iNeck < 0 || iChest < 0 || !head.HasValue) return moved;
            var f = new Face(eye0, eye1, look);
            if (!f.Valid) return moved;
            f.FindNose(pos);

            // khớp đầu thấp hơn mũi nhiều = nằm trong ngực → dựng lại chuỗi ngực – cổ – đầu theo tỉ lệ của các bé gắn đúng (Adult Lửa, Nước, Thép, Bóng Tối)
            bool low = head.Value.Y < f.Nose.Y - 0.35f * f.S;
            if (low)
            {
                float x = head.Value.X;
                Vector3 Put(float fwd, float up)
                {
                    Vector3 p = f.At(0f, up, fwd);
                    return new Vector3(x, p.Y, p.Z);
                }
                moved[SpeciesBones.Head] = Put(-1.1f, -0.4f);
                moved[SpeciesBones.Neck] = Put(-1.2f, -1.12f);
                moved[SpeciesBones.Chest] = Put(-1.28f, -1.7f);
                moved[Jaw] = Put(-0.45f, -0.42f);
                moved[SpeciesBones.SocketHeadTop] = Put(-0.6f, 0.85f);
            }
            moved[SpeciesBones.SocketMouth] = f.Nose - new Vector3(0f, 0.24f * f.S, 0f);

            // tai: dò chóp tai thật (sừng nằm giữa, chóp ở gần trục đầu hơn), lấy mảng da nối liền với nó
            Graph g = Graph.Of(pos, tris);
            var ear = new float[2][];
            var fresh = new bool[2];
            for (int e = 0; e < 2; e++)
            {
                if (iEar[e] < 0) continue;
                int tip = f.EarTip(pos, e == 0 ? -1 : 1);
                if (tip < 0) continue;
                float[] far = g.From(tip);
                Vector3? was = joint(e == 0 ? SpeciesBones.EarL + "_tip" : SpeciesBones.EarR + "_tip");
                fresh[e] = was.HasValue && (was.Value - pos[tip]).Length() > 0.3f * f.S;
                ear[e] = new float[n];
                Vector3 ring = Vector3.Zero;
                int count = 0;
                for (int v = 0; v < n; v++)
                {
                    float d = far[v] / f.S, air = (pos[v] - pos[tip]).Length() / f.S;
                    // đường đi trên da dài hơn đường chim bay nhiều = phải xuống sọ rồi leo lên vật khác (sừng, vương miện, vây)
                    float own = float.IsInfinity(d) ? 0f : 1f - Step(0.3f, 0.6f, d - air);
                    ear[e][v] = fresh[e] ? own * (1f - Step(0.65f, 1.1f, d)) : own;
                    if (own < 0.5f || d < 0.78f || d > 0.98f) continue;
                    ring += pos[v];
                    count++;
                }
                if (!fresh[e] || count < 6) continue;
                moved[e == 0 ? SpeciesBones.EarL : SpeciesBones.EarR] = ring / count;
                moved[e == 0 ? SpeciesBones.EarL + "_tip" : SpeciesBones.EarR + "_tip"] = pos[tip];
            }

            var bb = new int[4 + 7];
            var ww = new float[4 + 7];
            for (int v = 0; v < n; v++)
            {
                float h = 0f, mid = 0f, e0 = 0f, e1 = 0f;
                int c = 0;
                for (int k = 0; k < 4; k++)
                {
                    int b = bones[4 * v + k];
                    float w = weights[4 * v + k];
                    if (w <= 0f) continue;
                    if (b == iHead || b == iJaw) h += w;
                    else if (b == iEar[0] || b == iTip[0] && b >= 0) e0 += w;
                    else if (b == iEar[1] || b == iTip[1] && b >= 0) e1 += w;
                    else if (low && (b == iNeck || b == iChest)) mid += w;
                    else
                    {
                        bb[c] = b;
                        ww[c++] = w;
                    }
                }
                float all = h + e0 + e1 + mid;
                if (all <= 0f) continue;
                Vector3 q = f.Local(pos[v]);
                float top = all;
                if (low)
                {
                    float cut = 0.94f * q.Y + 0.34f * q.Z;   // mặt cắt nghiêng: trước dưới cằm, sau trên gáy
                    top = all * Step(-1.25f, -0.7f, cut);
                    float neck = (all - top) * Step(-1.6f, -1.15f, cut);
                    Put(iNeck, neck);
                    Put(iChest, all - top - neck);
                }
                float jaw = iJaw >= 0 ? top * f.JawShare(pos[v]) : 0f;
                float left = top - jaw, a0 = Ear(0, e0), a1 = Ear(1, e1);
                Put(iJaw, jaw);
                Put(iEar[0], left * a0);
                Put(iEar[1], left * a1);
                Put(iHead, left * Math.Max(0f, 1f - a0 - a1));
                SoftFlesh.Store(bones, weights, v, bb, ww, c);

                void Put(int b, float w)
                {
                    if (b < 0 || w <= 0.002f) return;
                    bb[c] = b;
                    ww[c++] = w;
                }
                float Ear(int e, float old)
                {
                    if (iEar[e] < 0) return 0f;
                    if (ear[e] == null) return old / all;
                    return fresh[e] ? ear[e][v] : ear[e][v] * old / all;
                }
            }
            return moved;
        }

        /// <summary>Cỡ mặt (m) theo khoảng cách 2 mắt: mắt nheo (Ultimate Ánh Sáng) đo ra gần nhau hơn cỡ đầu thật nên chặn 2 đầu.</summary>
        public static float FaceSize(float eyeGap) => Math.Min(0.175f, Math.Max(0.145f, eyeGap));

        private static float Step(float a, float b, float x)
        {
            float t = Math.Min(1f, Math.Max(0f, (x - a) / (b - a)));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Khung của mặt: gốc giữa 2 mắt, X = sang phải của bé, Y lên, Z = hướng nhìn (nằm ngang); đơn vị = khoảng cách 2 mắt (chặn 14,5 – 17,5 cm).</summary>
        private struct Face
        {
            private readonly Vector3 _mid, _right, _fwd;
            public readonly float S;
            public Vector3 Nose;
            public readonly bool Valid;

            public Face(Vector3 a, Vector3 b, Vector3 look)
            {
                if (a.X > b.X) (a, b) = (b, a);
                _mid = 0.5f * (a + b);
                Vector3 r = b - a;
                float d = r.Length();
                r.Y = 0f;
                Valid = d > 1e-4f && r.LengthSquared() > 1e-8f;
                _right = Valid ? Vector3.Normalize(r) : Vector3.UnitX;
                _fwd = Vector3.Cross(_right, Vector3.UnitY);
                if (Vector3.Dot(_fwd, look) < 0f) _fwd = -_fwd;
                S = FaceSize(d);
                Nose = _mid;
            }

            public Vector3 Local(Vector3 p)
            {
                p -= _mid;
                return new Vector3(Vector3.Dot(p, _right), p.Y, Vector3.Dot(p, _fwd)) / S;
            }

            public Vector3 At(float x, float y, float z) => _mid + (_right * x + Vector3.UnitY * y + _fwd * z) * S;

            /// <summary>Chóp mũi: đỉnh nhô ra trước nhất ở giữa mặt, dưới mắt (cùng cách với MorphAnchors.FindNose).</summary>
            public void FindNose(IReadOnlyList<Vector3> pos)
            {
                Nose = At(0f, -0.35f, 0.4f);
                float best = float.MinValue;
                for (int i = 0; i < pos.Count; i++)
                {
                    Vector3 q = Local(pos[i]);
                    if (q.Y > -0.12f || q.Y < -0.7f || Math.Abs(q.X) > 0.22f || q.Z > 1.2f || q.Z <= best) continue;
                    best = q.Z;
                    Nose = pos[i];
                }
            }

            /// <summary>Chóp tai bên `side` (−1 trái, 1 phải): điểm cao nhất ở rìa đầu; −1 = không thấy.</summary>
            public int EarTip(IReadOnlyList<Vector3> pos, int side)
            {
                int tip = -1;
                float best = 0.85f;
                for (int i = 0; i < pos.Count; i++)
                {
                    Vector3 q = Local(pos[i]);
                    float x = q.X * side;
                    if (x < 0.85f || x > 1.6f || q.Z < -1.7f || q.Z > 0f || q.Y <= best) continue;
                    best = q.Y;
                    tip = i;
                }
                return tip;
            }

            /// <summary>
            /// Phần da theo hàm dưới (0..1): dưới đường miệng (giữa cao, 2 mép thấp hơn như miệng mèo), hết dần ở má, dưới cằm và về phía khớp hàm.
            /// Mõm trên, mũi, ria đứng yên lúc há miệng.
            /// </summary>
            public float JawShare(Vector3 p)
            {
                Vector3 q = Local(p), m = Local(Nose);
                float x = Math.Abs(q.X - m.X), y = m.Y - q.Y, z = m.Z - q.Z;
                float line = 0.29f + 0.12f * Step(0f, 0.34f, x);
                return Step(line - 0.02f, line + 0.05f, y) * (1f - Step(0.75f, 1.05f, y)) * (1f - Step(0.34f, 0.62f, x)) * (1f - Step(0.3f, 0.85f, z));
            }
        }

        /// <summary>Lưới gộp đỉnh trùng chỗ, đo đường đi ngắn nhất trên da.</summary>
        private sealed class Graph
        {
            private int[] _id;
            private List<(int, float)>[] _near;

            public static Graph Of(IReadOnlyList<Vector3> pos, IReadOnlyList<int> tris)
            {
                var g = new Graph { _id = new int[pos.Count] };
                var seen = new Dictionary<(int, int, int), int>();
                for (int v = 0; v < pos.Count; v++)
                {
                    var key = ((int)MathF.Round(pos[v].X * 1e4f), (int)MathF.Round(pos[v].Y * 1e4f), (int)MathF.Round(pos[v].Z * 1e4f));
                    if (!seen.TryGetValue(key, out int i)) seen[key] = i = seen.Count;
                    g._id[v] = i;
                }
                g._near = new List<(int, float)>[seen.Count];
                for (int i = 0; i < g._near.Length; i++) g._near[i] = new List<(int, float)>(8);
                for (int t = 0; t + 2 < tris.Count; t += 3)
                    for (int k = 0; k < 3; k++)
                    {
                        int a = tris[t + k], b = tris[t + (k + 1) % 3];
                        if (g._id[a] == g._id[b]) continue;
                        float d = (pos[a] - pos[b]).Length();
                        g._near[g._id[a]].Add((g._id[b], d));
                        g._near[g._id[b]].Add((g._id[a], d));
                    }
                return g;
            }

            public float[] From(int vertex)
            {
                var far = new float[_near.Length];
                for (int i = 0; i < far.Length; i++) far[i] = float.PositiveInfinity;
                far[_id[vertex]] = 0f;
                var open = new SortedSet<(float, int)> { (0f, _id[vertex]) };
                while (open.Count > 0)
                {
                    (float d, int i) = open.Min;
                    open.Remove((d, i));
                    foreach ((int to, float w) in _near[i])
                    {
                        if (d + w >= far[to]) continue;
                        if (!float.IsInfinity(far[to])) open.Remove((far[to], to));
                        far[to] = d + w;
                        open.Add((far[to], to));
                    }
                }
                var r = new float[_id.Length];
                for (int v = 0; v < r.Length; v++) r[v] = far[_id[v]];
                return r;
            }
        }
    }
}
