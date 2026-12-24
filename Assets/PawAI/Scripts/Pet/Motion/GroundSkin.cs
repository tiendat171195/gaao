using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Pet.MotionMath;

namespace PawAI.Pet
{
    /// <summary>
    /// Da chạm đất (24/12, Dat: "sửa nốt chỗ thân lún khi nằm"): mỗi xương giữ vài chục đỉnh lồi nhất của LƯỚI THẬT kèm đủ 4 trọng số, nên hỏi
    /// "chỗ thấp nhất của gót / hông / tai đang cách đất bao nhiêu" là ra đúng da đang hiện, kể cả chỗ da pha nhiều xương (gót, háng, gốc đuôi)
    /// mà cách đo cũ (điểm bám cứng 1 xương) bỏ sót 1 - 3 cm. Chỉ tính độ cao nên mỗi đỉnh tốn 4 phép nhân vô hướng. C# thuần, không cấp phát lúc chạy.
    /// </summary>
    public sealed class GroundSkin
    {
        /// <summary>Các đỉnh lồi thuộc về 1 xương + những xương có góp trọng số.</summary>
        private sealed class Group
        {
            public Vector3[] At;
            public int[] Bone;       // 4 mỗi đỉnh: chỉ số trong Uses
            public float[] Weight;
            public int[] Uses;       // chỉ số trong bảng tên của lưới
            public int[] Rig;        // chỉ số trong bộ xương đang chạy (Bind)
            public float Still;      // chỗ thấp nhất lúc đứng yên (≤ 0)
        }

        private readonly Dictionary<string, Group> _groups = new Dictionary<string, Group>();
        private readonly Vector3[] _n = new Vector3[32];
        private readonly float[] _c = new float[32];
        private readonly string[] _names;
        private CreatureRig _rig;

        private GroundSkin(string[] names) => _names = names;

        public bool Has(string bone) => _groups.ContainsKey(bone);

        /// <summary>Nhóm riêng cho da thân pha với chân (nách, háng): chân gập lại là nếp này thò xuống, nó mềm nên được bẹp chứ không đội cả thân lên.</summary>
        private const string FoldOf = "fold_";

        /// <summary>Tên nhóm nếp của chân `leg` (leg_fl...).</summary>
        public static string Fold(string leg) => FoldOf + leg;

        /// <summary>Số đỉnh giữ lại (test / công cụ đọc).</summary>
        public int Count
        {
            get
            {
                int n = 0;
                foreach (Group g in _groups.Values) n += g.At.Length;
                return n;
            }
        }

        /// <summary>Đo từ lưới lúc nghỉ; `bones` / `weights` = 4 mỗi đỉnh. Lưới phải kiểm rồi (<see cref="BodyFit.Measure"/>).</summary>
        public static GroundSkin Build(IReadOnlyList<Vector3> pos, int[] bones, float[] weights, IReadOnlyList<string> names)
        {
            var own = new string[names.Count];
            for (int i = 0; i < own.Length; i++) own[i] = SoftFlesh.HostOf(names[i]) ?? names[i];
            Vector3[] dirs = Sphere(42);
            var far = new Dictionary<string, (float[] d, int[] v)>();
            var tube = new Dictionary<string, (float lo, float hi, float low, float top)>();   // khối thân: khoảng dài theo trục trước - sau, khoảng cao
            for (int v = 0; v < pos.Count; v++)
            {
                string key = Owner(v, bones, weights, own, out _);
                if (key == null || !Broad(key)) continue;
                if (!tube.TryGetValue(key, out var z)) z = (float.MaxValue, float.MinValue, float.MaxValue, float.MinValue);
                tube[key] = (Math.Min(z.lo, pos[v].Z), Math.Max(z.hi, pos[v].Z), Math.Min(z.low, pos[v].Y), Math.Max(z.top, pos[v].Y));
            }
            for (int v = 0; v < pos.Count; v++)
            {
                string key = Owner(v, bones, weights, own, out float hold);
                if (key == null) continue;
                bool broad = tube.TryGetValue(key, out var z);
                if (!far.TryGetValue(key, out var e))
                {
                    int n = 2 * dirs.Length + (broad ? Slices * Sectors : 0);
                    e = (new float[n], new int[n]);
                    for (int d = 0; d < n; d++)
                    {
                        e.d[d] = float.MinValue;
                        e.v[d] = -1;
                    }
                    far[key] = e;
                }
                Vector3 p = pos[v];
                for (int d = 0; d < dirs.Length; d++)
                {
                    float x = Vector3.Dot(p, dirs[d]);
                    if (x <= e.d[d]) continue;
                    e.d[d] = x;
                    e.v[d] = v;
                }
                for (int d = 0; d < dirs.Length && hold < 0.65f; d++)   // da nách, háng pha nhiều xương: lúc đứng thì lõm, chân gập lại mới lồi ra
                {
                    float x = Vector3.Dot(p, dirs[d]);
                    if (x <= e.d[dirs.Length + d]) continue;
                    e.d[dirs.Length + d] = x;
                    e.v[dirs.Length + d] = v;
                }
                if (!broad) continue;   // thân uốn cong được nên đỉnh lồi lúc đứng chưa đủ: thêm vòng da quanh từng khoanh
                int s = Math.Min(Slices - 1, (int)((p.Z - z.lo) / Math.Max(1e-5f, z.hi - z.lo) * Slices));
                float mid = 0.5f * (z.low + z.top), a = MathF.Atan2(p.X, p.Y - mid);
                int c = 2 * dirs.Length + s * Sectors + Math.Min(Sectors - 1, (int)((a / Tau + 0.5f) * Sectors));
                float r = p.X * p.X + (p.Y - mid) * (p.Y - mid);
                if (r <= e.d[c]) continue;
                e.d[c] = r;
                e.v[c] = v;
            }
            var table = new string[names.Count];
            for (int i = 0; i < table.Length; i++) table[i] = names[i];
            var skin = new GroundSkin(table);
            foreach (KeyValuePair<string, (float[] d, int[] v)> kv in far)
            {
                var pick = new List<int>(new HashSet<int>(kv.Value.v));
                pick.Remove(-1);
                var uses = new List<int>();
                var g = new Group { At = new Vector3[pick.Count], Bone = new int[4 * pick.Count], Weight = new float[4 * pick.Count] };
                for (int i = 0; i < pick.Count; i++)
                {
                    int v = pick[i];
                    g.At[i] = pos[v];
                    g.Still = Math.Min(g.Still, pos[v].Y);
                    float sum = 0f;
                    for (int k = 0; k < 4; k++)
                    {
                        int b = bones[4 * v + k];
                        float w = weights[4 * v + k];
                        if (w <= 0f || b < 0 || b >= own.Length) continue;
                        int u = uses.IndexOf(b);
                        if (u < 0 && uses.Count < 32)
                        {
                            u = uses.Count;
                            uses.Add(b);
                        }
                        if (u < 0) continue;
                        g.Bone[4 * i + k] = u;
                        g.Weight[4 * i + k] = w;
                        sum += w;
                    }
                    for (int k = 0; k < 4; k++) g.Weight[4 * i + k] /= Math.Max(1e-6f, sum);
                }
                g.Uses = uses.ToArray();
                g.Rig = new int[g.Uses.Length];
                skin._groups[kv.Key] = g;
            }
            return skin;
        }

        /// <summary>Khối thân chia bấy nhiêu khoanh dọc thân × bấy nhiêu múi quanh thân, mỗi ô giữ 1 đỉnh ngoài cùng.</summary>
        private const int Slices = 9, Sectors = 14;

        /// <summary>Xương ăn da nhiều nhất ở đỉnh v (xương mềm tính cho xương chủ) và phần của nó, null = không có.</summary>
        private static string Owner(int v, int[] bones, float[] weights, string[] own, out float tw)
        {
            int top = -1;
            tw = 0f;
            for (int k = 0; k < 4; k++)
            {
                int b = bones[4 * v + k];
                if (weights[4 * v + k] <= tw || b < 0 || b >= own.Length) continue;
                tw = weights[4 * v + k];
                top = b;
            }
            if (top < 0 || string.IsNullOrEmpty(own[top])) return null;
            if (own[top] == SpeciesBones.Head) return own[top];
            bool limb = own[top].StartsWith("leg_", StringComparison.Ordinal);
            if (!limb && !Broad(own[top])) return own[top];
            float leg = 0f, torso = 0f;
            string which = limb ? own[top].Substring(0, 6) : null;
            for (int k = 0; k < 4; k++)
            {
                int b = bones[4 * v + k];
                if (b < 0 || b >= own.Length || own[b] == null) continue;
                if (own[b].StartsWith("leg_", StringComparison.Ordinal))
                {
                    leg += weights[4 * v + k];
                    if (which == null && weights[4 * v + k] > 0f) which = own[b].Substring(0, 6);
                }
                else if (Broad(own[b])) torso += weights[4 * v + k];
            }
            return leg > 0.12f && torso > 0.12f ? Fold(which) : own[top];
        }

        private static bool Broad(string bone) => bone == SpeciesBones.Body || bone == "waist" || bone == SpeciesBones.Chest || bone == SpeciesBones.Head;

        /// <summary>n hướng rải đều quanh khối cầu.</summary>
        private static Vector3[] Sphere(int n)
        {
            var d = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / n, r = MathF.Sqrt(Math.Max(0f, 1f - y * y)), a = i * 2.39996323f;
                d[i] = new Vector3(r * MathF.Cos(a), y, r * MathF.Sin(a));
            }
            return d;
        }

        private void Bind(CreatureRig rig)
        {
            _rig = rig;
            foreach (Group g in _groups.Values)
                for (int i = 0; i < g.Uses.Length; i++)
                {
                    string b = _names[g.Uses[i]];
                    int r = rig[b];
                    g.Rig[i] = r >= 0 ? r : rig[SoftFlesh.HostOf(b)];
                }
        }

        /// <summary>
        /// Đỉnh thấp nhất của xương `bone` ở tư thế hiện tại: độ cao = `base0` + dot(điểm model, `up`). `at` = vị trí đỉnh đó (toạ độ model).
        /// Không có đỉnh nào → float.MaxValue.
        /// </summary>
        public float Lowest(CreatureRig rig, string bone, Vector3 up, float base0, out Vector3 at)
        {
            at = Vector3.Zero;
            if (!_groups.TryGetValue(bone, out Group g)) return float.MaxValue;
            if (_rig != rig) Bind(rig);
            for (int i = 0; i < g.Rig.Length; i++)
            {
                int b = g.Rig[i];
                if (b < 0)
                {
                    _n[i] = up;
                    _c[i] = 0f;
                    continue;
                }
                _n[i] = Rotate(Inv(rig.WorldRot[b]), up);
                _c[i] = Vector3.Dot(rig.WorldPos[b], up) - Vector3.Dot(rig.Rest[b], _n[i]);
            }
            float low = float.MaxValue;
            int who = -1;
            for (int v = 0; v < g.At.Length; v++)
            {
                float y = 0f;
                for (int k = 4 * v; k < 4 * v + 4; k++)
                {
                    float w = g.Weight[k];
                    if (w <= 0f) continue;
                    int b = g.Bone[k];
                    y += w * (Vector3.Dot(g.At[v], _n[b]) + _c[b]);
                }
                if (y >= low) continue;
                low = y;
                who = v;
            }
            if (who < 0) return float.MaxValue;
            for (int k = 4 * who; k < 4 * who + 4; k++)
            {
                float w = g.Weight[k];
                if (w <= 0f) continue;
                int b = g.Rig[g.Bone[k]];
                at += w * (b < 0 ? g.At[who] : rig.WorldPos[b] + Rotate(rig.WorldRot[b], g.At[who] - rig.Rest[b]));
            }
            return base0 + low;
        }

        /// <summary>Chỗ thấp nhất của xương lúc đứng yên (≤ 0: lưới gốc hơi thò xuống dưới mốc 0).</summary>
        public float Still(string bone) => _groups.TryGetValue(bone, out Group g) ? g.Still : 0f;
    }
}
