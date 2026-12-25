using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Pet.MotionMath;

namespace PawAI.Pet
{
    /// <summary>
    /// Da thịt mềm rung rinh (24/12, Dat: "lúc đi rung rinh da"): thêm mấy "xương mềm" vào bụng, ngực, mông, 2 má rồi sang bớt trọng số da
    /// quanh đó cho chúng, đậm ở giữa và nhạt dần ra rìa nên da nhún thành gợn, không bao giờ rách. Bộ chuyển động cho mỗi xương mềm
    /// 1 lò xo (<see cref="FleshSprings"/>): bé bước, nhảy, đáp đất, bị đánh thì thịt chạy trễ rồi dội lại; bé mập rung nhiều, bé săn chắc rung ít.
    /// Vì là xương thật nên bóng đổ, mí mắt, lớp lông, bóng mờ đều rung khớp theo da. C# thuần, chạy lúc dựng bé và trong Tools/PetPreview.
    /// </summary>
    public static class SoftFlesh
    {
        /// <summary>1 xương mềm: tên, xương chủ (cha), vị trí lúc nghỉ.</summary>
        public readonly struct Bone
        {
            public readonly string Name, Host;
            public readonly Vector3 At;

            public Bone(string name, string host, Vector3 at)
            {
                Name = name;
                Host = host;
                At = at;
            }
        }

        public const string Prefix = "soft_", Belly = "soft_belly", Bust = "soft_bust", Rump = "soft_rump", CheekL = "soft_cheek_l", CheekR = "soft_cheek_r";

        /// <summary>Thứ tự cố định: chỉ số xương mới = số xương cũ + thứ tự này.</summary>
        public static readonly string[] Names = { Belly, Bust, Rump, CheekL, CheekR };

        /// <summary>Xương chủ của 1 xương mềm (null = không phải xương mềm).</summary>
        public static string HostOf(string bone)
        {
            switch (bone)
            {
                case Belly: return "waist";
                case Bust: return SpeciesBones.Chest;
                case Rump: return SpeciesBones.Body;
                case CheekL:
                case CheekR: return SpeciesBones.Head;
                default: return null;
            }
        }

        public static bool Is(string bone) => bone != null && bone.StartsWith(Prefix, StringComparison.Ordinal);

        /// <summary>Phần trọng số nhiều nhất sang cho xương mềm ở giữa vùng.</summary>
        private const float Peak = 0.85f;

        private struct Zone
        {
            public Vector3 At, Radii;
            public string Host;
        }

        /// <summary>
        /// Thêm xương mềm: sửa `bones` / `weights` tại chỗ (4 mỗi đỉnh, chỉ số trong `names`), trả danh sách xương mềm đã thêm
        /// (chỉ số = names.Count + thứ tự trong danh sách trả về). Rỗng = lưới thiếu xương thân.
        /// </summary>
        public static List<Bone> Add(IReadOnlyList<Vector3> pos, int[] bones, float[] weights, IReadOnlyList<string> names, Func<string, Vector3?> joint)
        {
            var made = new List<Bone>();
            int n = pos?.Count ?? 0;
            if (n == 0 || bones == null || weights == null || bones.Length < 4 * n || weights.Length < 4 * n) return made;
            int Index(string b)
            {
                for (int i = 0; i < names.Count; i++)
                    if (names[i] == b) return i;
                return -1;
            }
            Vector3? body = joint(SpeciesBones.Body), waist = joint("waist"), chest = joint(SpeciesBones.Chest), head = joint(SpeciesBones.Head);
            int iBody = Index(SpeciesBones.Body), iWaist = Index("waist"), iChest = Index(SpeciesBones.Chest), iHead = Index(SpeciesBones.Head), iNeck = Index(SpeciesBones.Neck), iJaw = Index("jaw");
            if (!body.HasValue || !waist.HasValue || !chest.HasValue || !head.HasValue || iBody < 0 || iWaist < 0 || iChest < 0 || iHead < 0) return made;

            // hộp bao của từng khối (chỉ đỉnh thuộc hẳn về khối đó)
            Box torso = Box.Empty, skull = Box.Empty;
            for (int v = 0; v < n; v++)
            {
                float t = 0f, h = 0f;
                for (int k = 0; k < 4; k++)
                {
                    int b = bones[4 * v + k];
                    float w = weights[4 * v + k];
                    if (w <= 0f) continue;
                    if (b == iBody || b == iWaist || b == iChest) t += w;
                    else if (b == iHead || b == iJaw) h += w;
                }
                if (t > 0.8f) torso.Add(pos[v]);
                if (h > 0.9f) skull.Add(pos[v]);
            }
            if (!torso.Valid || !skull.Valid) return made;
            float len = Math.Max(0.05f, chest.Value.Z - body.Value.Z), half = Math.Max(0.02f, 0.5f * (torso.Hi.X - torso.Lo.X)), midX = 0.5f * (torso.Hi.X + torso.Lo.X);
            float under = Underside(pos, bones, weights, iWaist, waist.Value.Z, len, torso.Lo.Y);
            float deep = Math.Max(0.03f, waist.Value.Y - under);
            Vector3 sc = 0.5f * (skull.Lo + skull.Hi), sr = 0.5f * (skull.Hi - skull.Lo);
            var zones = new Dictionary<string, Zone>
            {
                [Belly] = new Zone { Host = "waist", At = new Vector3(midX, under + 0.2f * deep, waist.Value.Z), Radii = new Vector3(1.25f * half, 1.15f * deep, 0.52f * len) },
                [Bust] = new Zone { Host = SpeciesBones.Chest, At = new Vector3(midX, chest.Value.Y - 0.25f * deep, torso.Hi.Z - 0.12f * len), Radii = new Vector3(1.1f * half, 1.25f * deep, 0.36f * len) },
                [Rump] = new Zone { Host = SpeciesBones.Body, At = new Vector3(midX, body.Value.Y + 0.1f * deep, body.Value.Z - 0.12f * len), Radii = new Vector3(1.3f * half, 1.1f * deep, 0.42f * len) },
                [CheekL] = new Zone { Host = SpeciesBones.Head, At = sc + new Vector3(-0.72f * sr.X, -0.35f * sr.Y, 0.25f * sr.Z), Radii = new Vector3(0.55f * sr.X, 0.55f * sr.Y, 0.7f * sr.Z) },
                [CheekR] = new Zone { Host = SpeciesBones.Head, At = sc + new Vector3(0.72f * sr.X, -0.35f * sr.Y, 0.25f * sr.Z), Radii = new Vector3(0.55f * sr.X, 0.55f * sr.Y, 0.7f * sr.Z) },
            };
            foreach (string s in Names) made.Add(new Bone(s, zones[s].Host, zones[s].At));

            var bb = new int[4 + Names.Length];
            var ww = new float[4 + Names.Length];
            for (int v = 0; v < n; v++)
            {
                float t = 0f, h = 0f;
                for (int k = 0; k < 4; k++)
                {
                    int b = bones[4 * v + k];
                    float w = weights[4 * v + k];
                    if (w <= 0f) continue;
                    if (b == iBody || b == iWaist || b == iChest || b == iNeck) t += w;
                    else if (b == iHead || b == iJaw) h += w;
                }
                if (t < 0.02f && h < 0.02f) continue;
                int c = 0;
                float taken = 0f;
                for (int z = 0; z < Names.Length; z++)
                {
                    bool cheek = z >= 3;
                    float share = cheek ? h : t;
                    if (share < 0.02f) continue;
                    Zone q = zones[Names[z]];
                    Vector3 d = (pos[v] - q.At) / q.Radii;
                    float r = d.LengthSquared();
                    if (r >= 1f) continue;
                    float f = (1f - r) * (1f - r) * Peak;   // trơn ở tâm lẫn ở rìa
                    bb[c] = names.Count + z;
                    ww[c++] = f;
                    taken += f;
                }
                if (c == 0) continue;
                float k1 = taken > Peak ? Peak / taken : 1f;
                for (int i = 0; i < c; i++) ww[i] *= k1 * (bb[i] - names.Count >= 3 ? h : t);
                float keepT = 1f, keepH = 1f;
                float softT = 0f, softH = 0f;
                for (int i = 0; i < c; i++)
                    if (bb[i] - names.Count >= 3) softH += ww[i];
                    else softT += ww[i];
                if (t > 0f) keepT = 1f - softT / t;
                if (h > 0f) keepH = 1f - softH / h;
                for (int k = 0; k < 4; k++)
                {
                    int b = bones[4 * v + k];
                    float w = weights[4 * v + k];
                    if (w <= 0f) continue;
                    if (b == iBody || b == iWaist || b == iChest || b == iNeck) w *= keepT;
                    else if (b == iHead || b == iJaw) w *= keepH;
                    bb[c] = b;
                    ww[c++] = w;
                }
                Store(bones, weights, v, bb, ww, c);
            }
            return made;
        }

        /// <summary>Mặt dưới bụng ở giữa thân (không tính da chân).</summary>
        private static float Underside(IReadOnlyList<Vector3> pos, int[] bones, float[] weights, int waist, float z, float len, float or)
        {
            float y = float.MaxValue;
            for (int v = 0; v < pos.Count; v++)
            {
                if (Math.Abs(pos[v].Z - z) > 0.15f * len) continue;
                for (int k = 0; k < 4; k++)
                    if (bones[4 * v + k] == waist && weights[4 * v + k] > 0.4f) y = Math.Min(y, pos[v].Y);
            }
            return y < float.MaxValue ? y : or;
        }

        internal static void Store(int[] bones, float[] weights, int v, int[] b, float[] w, int c)
        {
            float sum = 0f;
            for (int k = 0; k < 4; k++)
            {
                int best = -1;
                for (int i = 0; i < c; i++)
                    if (w[i] > 0f && (best < 0 || w[i] > w[best])) best = i;
                bones[4 * v + k] = best >= 0 ? b[best] : 0;
                weights[4 * v + k] = best >= 0 ? w[best] : 0f;
                if (best < 0) continue;
                sum += w[best];
                w[best] = 0f;
            }
            if (sum <= 1e-6f) return;
            for (int k = 0; k < 4; k++) weights[4 * v + k] /= sum;
        }

        private struct Box
        {
            public Vector3 Lo, Hi;
            public static Box Empty => new Box { Lo = new Vector3(float.MaxValue), Hi = new Vector3(float.MinValue) };
            public bool Valid => Hi.X > Lo.X;

            public void Add(Vector3 p)
            {
                Lo = Vector3.Min(Lo, p);
                Hi = Vector3.Max(Hi, p);
            }
        }
    }

    /// <summary>
    /// Lò xo của da thịt mềm: mỗi xương mềm 1 vật nặng treo vào xương chủ. Xương chủ tăng tốc thì thịt chạy trễ, dội lại, tắt dần.
    /// Tính theo gia tốc nên đi đều không lệch, chỉ rung ở nhịp chân chạm đất / nhảy / đáp / quay. Biên độ có chặn cứng: không bao giờ bung lưới.
    /// </summary>
    public sealed class FleshSprings
    {
        private struct Node
        {
            public int Bone, Host;
            public float Hz, Damp, Limit;
            public Vector3 Off, Vel, Last, LastVel, Acc;
            public bool Ready;
        }

        private readonly Node[] _nodes;
        private readonly CreatureRig _rig;

        public FleshSprings(CreatureRig rig, float size)
        {
            _rig = rig;
            var list = new List<Node>();
            foreach (string s in SoftFlesh.Names)
            {
                int b = rig[s];
                if (b < 0) continue;
                bool cheek = s == SoftFlesh.CheekL || s == SoftFlesh.CheekR;
                list.Add(new Node
                {
                    Bone = b, Host = rig.Parent[b], Hz = s == SoftFlesh.Belly ? 3.1f : s == SoftFlesh.Rump ? 3.9f : cheek ? 5.2f : 4.2f,
                    Damp = cheek ? 0.26f : 0.2f, Limit = (s == SoftFlesh.Belly ? 0.05f : cheek ? 0.022f : 0.036f) * size,
                });
            }
            _nodes = list.ToArray();
        }

        public bool Any => _nodes.Length > 0;

        /// <summary>Độ lệch lớn nhất đang có (m) — test / bảng DEV đọc.</summary>
        public float Largest { get; private set; }

        /// <summary>
        /// `toWorld`(điểm model) = vị trí thế giới; `down`(hướng thế giới) = hướng trong toạ độ model. flab 0..1 = độ mềm (mập nhiều, săn chắc ít).
        /// Gọi sau khi mọi xương đã tính thuận; đặt Rig.Offset cho xương mềm.
        /// </summary>
        public void Step(float dt, float flab, float scale, Func<Vector3, Vector3> toWorld, Func<Vector3, Vector3> toModelDir)
        {
            Largest = 0f;
            if (dt <= 0f) return;
            float amp = 0.35f + 0.9f * Clamp01(flab);
            for (int i = 0; i < _nodes.Length; i++)
            {
                ref Node q = ref _nodes[i];
                Vector3 rest = _rig.WorldPos[q.Host] + Rotate(_rig.WorldRot[q.Host], _rig.Rest[q.Bone] - _rig.Rest[q.Host]);
                Vector3 at = toWorld(rest);
                if (!q.Ready || (at - q.Last).Length() > 0.6f)   // vừa dựng / vừa được dời chỗ: không văng
                {
                    q.Ready = true;
                    q.Last = at;
                    q.LastVel = q.Vel = q.Off = q.Acc = Vector3.Zero;
                }
                Vector3 vel = (at - q.Last) / dt;
                Vector3 acc = (vel - q.LastVel) / dt;
                float al = acc.Length();
                if (al > 60f) acc *= 60f / al;
                q.Acc = acc = Damp(q.Acc, acc, 40f, dt);   // khung hình dài ngắn không đều + số lẻ làm tròn ở xa gốc toạ độ: đừng để thịt giật theo
                q.Last = at;
                q.LastVel = vel;
                float w = Tau * q.Hz * (1f - 0.25f * Clamp01(flab)), c = 2f * q.Damp * w, lim = q.Limit * scale * (0.55f + 0.75f * Clamp01(flab));
                int steps = Math.Max(1, (int)MathF.Ceiling(dt * 120f));
                float h = dt / steps;
                for (int s = 0; s < steps; s++)
                {
                    q.Vel += (-w * w * q.Off - c * q.Vel - acc * amp) * h;
                    q.Off += q.Vel * h;
                }
                float l = q.Off.Length();
                if (l > lim)   // chặn mềm: càng xa càng khó đi tiếp
                {
                    q.Off *= lim / l;
                    q.Vel *= 0.6f;
                    l = lim;
                }
                if (!Finite(q.Off) || !Finite(q.Vel)) q.Off = q.Vel = q.Acc = Vector3.Zero;
                Largest = Math.Max(Largest, l);
                _rig.Offset[q.Bone] = Rotate(Inv(_rig.WorldRot[q.Host]), toModelDir(q.Off));
                _rig.FkBone(q.Bone);
            }
        }

        /// <summary>Đẩy thêm xương mềm (nằm đè xuống đất: bụng bẹp lên), toạ độ model.</summary>
        public void Press(string soft, Vector3 push)
        {
            int b = _rig[soft];
            if (b < 0) return;
            _rig.Offset[b] += Rotate(Inv(_rig.ParentRot(b)), push);
            _rig.FkBone(b);
        }

        public void Reset()
        {
            for (int i = 0; i < _nodes.Length; i++) _nodes[i].Ready = false;
        }
    }
}
