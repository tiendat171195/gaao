using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Pet;

namespace PawAI.Battle
{
    /// <summary>
    /// Gom 1 con quái dựng bằng code thành 1 lưới bám xương: thân đất nặn (<see cref="Sculptor"/>, ô lưới thô cho nhẹ) + chi tiết sắc nét vẽ thẳng
    /// (ngà, tai, lông bờm, lưỡi lửa, móng = ống cong thuôn nhọn; mũi, cúc = khối bầu dục; pha lê = mặt phẳng có viền sáng).
    /// </summary>
    internal sealed class MonsterMesh
    {
        private readonly List<Vector3> _p = new List<Vector3>(), _n = new List<Vector3>();
        private readonly List<Vector4> _col = new List<Vector4>(), _surf = new List<Vector4>(), _weight = new List<Vector4>();
        private readonly List<int> _t = new List<int>(), _bone = new List<int>();

        /// <summary>Màu 1 điểm của chi tiết: `t` = 0 ở gốc → 1 ở ngọn, `p` = vị trí, `n` = pháp tuyến.</summary>
        public delegate Surf Paint(float t, Vector3 p, Vector3 n);

        private int Add(Vector3 p, Vector3 n, in Surf s, int bone)
        {
            _p.Add(p);
            _n.Add(n);
            _col.Add(new Vector4(SculptCtx.Clamp(s.Color), Clamp01(s.Glow)));
            _surf.Add(new Vector4(Clamp01(s.Gloss), Clamp01(s.Metal), Clamp01(s.Fuzz), Noise.Value(p * 9f)));
            _bone.Add(bone);
            _bone.Add(0);
            _bone.Add(0);
            _bone.Add(0);
            _weight.Add(new Vector4(1f, 0f, 0f, 0f));
            return _p.Count - 1;
        }

        /// <summary>Tam giác tự quay mặt trước ra ngoài theo pháp tuyến 3 đỉnh (Unity: (b−a)×(c−a) cùng chiều pháp tuyến).</summary>
        private void Tri(int a, int b, int c)
        {
            Vector3 face = Vector3.Cross(_p[b] - _p[a], _p[c] - _p[a]);
            if (face.LengthSquared() < 1e-14f) return;
            bool flip = Vector3.Dot(face, _n[a] + _n[b] + _n[c]) < 0f;
            _t.Add(a);
            _t.Add(flip ? c : b);
            _t.Add(flip ? b : c);
        }

        /// <summary>Thân đất nặn đã dựng: giữ nguyên trọng số nhiều xương.</summary>
        public void Append(SculptMesh m)
        {
            int at = _p.Count;
            _p.AddRange(m.Positions);
            _n.AddRange(m.Normals);
            _col.AddRange(m.Colors);
            _surf.AddRange(m.Surface);
            _bone.AddRange(m.BoneIndex);
            for (int i = 0; i < m.VertexCount; i++) _weight.Add(new Vector4(m.BoneWeight[i * 4], m.BoneWeight[i * 4 + 1], m.BoneWeight[i * 4 + 2], m.BoneWeight[i * 4 + 3]));
            foreach (int t in m.Triangles) _t.Add(at + t);
        }

        /// <summary>
        /// Ống cong mượt qua các điểm `pts`, bán kính `r`, ngọn khép nhọn. `flat`: ép dẹt theo hướng này còn `squash` lần bề dày (tai, lông, lưỡi lửa).
        /// </summary>
        public void Tube(int bone, Vector3[] pts, float[] r, int sides, int steps, Paint paint, Vector3? flat = null, float squash = 1f)
        {
            int rows = (pts.Length - 1) * steps + 1, at = _p.Count;
            var c = new Vector3[rows];
            var rad = new float[rows];
            for (int i = 0; i < rows; i++)
            {
                int k = Math.Min(pts.Length - 2, i / steps);
                float u = (i - k * steps) / (float)steps;
                c[i] = Curve(pts, k, u);
                rad[i] = r[k] + (r[k + 1] - r[k]) * u;
            }
            var pos = new Vector3[rows, sides];
            Vector3 side = flat ?? (Math.Abs(Vector3.Normalize(c[1] - c[0]).Y) < 0.8f ? Vector3.UnitY : Vector3.UnitX);
            for (int i = 0; i < rows; i++)
            {
                Vector3 along = Vector3.Normalize(c[Math.Min(rows - 1, i + 1)] - c[Math.Max(0, i - 1)]);
                Vector3 w = side - along * Vector3.Dot(side, along);
                w = w.LengthSquared() > 1e-8f ? Vector3.Normalize(w) : Vector3.Normalize(Vector3.Cross(along, Math.Abs(along.Z) < 0.9f ? Vector3.UnitZ : Vector3.UnitX));
                Vector3 v = Vector3.Cross(along, w);
                if (flat == null) side = w;   // ống tròn: khung chạy dọc ống, không xoắn
                for (int j = 0; j < sides; j++)
                {
                    float a = j / (float)sides * 2f * (float)Math.PI;
                    pos[i, j] = c[i] + (w * ((float)Math.Cos(a) * squash) + v * (float)Math.Sin(a)) * rad[i];
                }
            }
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < sides; j++)
                {
                    Vector3 du = pos[i, (j + 1) % sides] - pos[i, (j + sides - 1) % sides], dv = pos[Math.Min(rows - 1, i + 1), j] - pos[Math.Max(0, i - 1), j];
                    Vector3 n = Vector3.Cross(du, dv), o = pos[i, j] - c[i];
                    n = n.LengthSquared() > 1e-12f ? Vector3.Normalize(n) : Vector3.Normalize(o + new Vector3(0f, 1e-6f, 0f));
                    if (Vector3.Dot(n, o) < 0f) n = -n;
                    Add(pos[i, j], n, paint(i / (float)rows, pos[i, j], n), bone);
                }
            for (int i = 0; i + 1 < rows; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a = at + i * sides + j, b = at + i * sides + (j + 1) % sides, d = a + sides, e = b + sides;
                    Tri(a, b, d);
                    Tri(b, e, d);
                }
            Vector3 dir = Vector3.Normalize(c[rows - 1] - c[rows - 2]), top = c[rows - 1] + dir * (rad[rows - 1] * 1.4f);
            int tip = Add(top, dir, paint(1f, top, dir), bone);
            for (int j = 0; j < sides; j++) Tri(at + (rows - 1) * sides + j, at + (rows - 1) * sides + (j + 1) % sides, tip);
        }

        /// <summary>Đường cong mềm qua mọi điểm (Catmull-Rom).</summary>
        private static Vector3 Curve(Vector3[] p, int k, float u)
        {
            Vector3 b = p[k], c = p[k + 1], a = k > 0 ? p[k - 1] : b + (b - c), d = k + 2 < p.Length ? p[k + 2] : c + (c - b);
            return 0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * (u * u) + (3f * b - a - 3f * c + d) * (u * u * u));
        }

        /// <summary>Khối bầu dục.</summary>
        public void Ball(int bone, Vector3 center, Vector3 radii, int cols, int rows, Paint paint, Quaternion? rot = null)
        {
            Quaternion q = rot ?? Quaternion.Identity;
            int at = _p.Count;
            for (int j = 0; j <= rows; j++)
                for (int i = 0; i < cols; i++)
                {
                    float a = i / (float)cols * 2f * (float)Math.PI, b = j / (float)rows * (float)Math.PI, s = (float)Math.Sin(b);
                    var u = new Vector3((float)Math.Cos(b), s * (float)Math.Cos(a), s * (float)Math.Sin(a));
                    Vector3 p = center + Vector3.Transform(u * radii, q), n = Vector3.Normalize(Vector3.Transform(u / radii, q));
                    Add(p, n, paint(1f - j / (float)rows, p, n), bone);
                }
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < cols; i++)
                {
                    int a = at + j * cols + i, b = at + j * cols + (i + 1) % cols;
                    Tri(a, b, a + cols);
                    Tri(b, b + cols, a + cols);
                }
        }

        /// <summary>Vòng tròn kim loại (khoen mũi, vòng ngà): tâm, trục, bán kính vòng, bán kính dây.</summary>
        public void Ring(int bone, Vector3 center, Vector3 axis, float radius, float wire, Surf surf)
        {
            axis = Vector3.Normalize(axis);
            Vector3 u = Vector3.Normalize(Vector3.Cross(axis, Math.Abs(axis.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX)), v = Vector3.Cross(axis, u);
            const int around = 16, side = 6;
            int at = _p.Count;
            for (int i = 0; i < around; i++)
                for (int j = 0; j < side; j++)
                {
                    float a = i / (float)around * 2f * (float)Math.PI, b = j / (float)side * 2f * (float)Math.PI;
                    Vector3 o = u * (float)Math.Cos(a) + v * (float)Math.Sin(a), n = o * (float)Math.Cos(b) + axis * (float)Math.Sin(b);
                    Add(center + o * radius + n * wire, n, surf, bone);
                }
            for (int i = 0; i < around; i++)
                for (int j = 0; j < side; j++)
                {
                    int a = at + i * side + j, b = at + i * side + (j + 1) % side, d = at + (i + 1) % around * side + j, e = at + (i + 1) % around * side + (j + 1) % side;
                    Tri(a, b, d);
                    Tri(b, e, d);
                }
        }

        /// <summary>1 mặt phẳng lồi (đỉnh theo vòng), quay ra xa `inside`; `edge` &gt; 0 = viền sáng `rim` rộng chừng đó quanh mặt (cạnh đá quý bắt sáng).</summary>
        public void Face(int bone, Vector3 inside, Paint paint, float edge, Vector3 rim, params Vector3[] v)
        {
            Vector3 mid = Vector3.Zero, n = Vector3.Zero;
            foreach (Vector3 p in v) mid += p / v.Length;
            float reach = 0f;
            for (int i = 0; i < v.Length; i++)
            {
                n += Vector3.Cross(v[i] - mid, v[(i + 1) % v.Length] - mid);
                reach = Math.Max(reach, Vector3.Distance(v[i], mid));
            }
            if (n.LengthSquared() < 1e-12f) return;
            n = Vector3.Normalize(n);
            if (Vector3.Dot(n, mid - inside) < 0f) n = -n;
            float k = edge > 0f && reach > edge * 3f ? 1f - edge * 1.5f / reach : 1f;
            var inner = new int[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 p = mid + (v[i] - mid) * k;
                inner[i] = Add(p, n, paint(0f, p, n), bone);
            }
            for (int i = 1; i + 1 < v.Length; i++) Tri(inner[0], inner[i], inner[i + 1]);
            if (k >= 1f) return;
            for (int i = 0; i < v.Length; i++)
            {
                int j = (i + 1) % v.Length;
                int a = Rim(v[i]), b = Rim(v[j]), c = Rim(mid + (v[j] - mid) * k), d = Rim(mid + (v[i] - mid) * k);
                Tri(a, b, c);
                Tri(a, c, d);
            }

            int Rim(Vector3 p)
            {
                Surf s = paint(0f, p, n);
                s.Color = Vector3.Lerp(s.Color, rim, 0.3f);
                s.Glow += 0.06f;
                return Add(p, n, s, bone);
            }
        }

        /// <summary>Lưới xong: màu đỉnh đổi từ mã sRGB sang tuyến tính (Unity không tự đổi màu đỉnh như màu vật liệu).</summary>
        public SculptMesh ToMesh(SculptSpec spec)
        {
            var m = new SculptMesh
            {
                Spec = spec, Positions = _p.ToArray(), Normals = _n.ToArray(), Colors = new Vector4[_p.Count], Surface = _surf.ToArray(), Triangles = _t.ToArray(),
                BoneIndex = _bone.ToArray(), BoneWeight = new float[_p.Count * 4],
            };
            for (int i = 0; i < _p.Count; i++)
            {
                Vector4 c = _col[i], w = _weight[i];
                m.Colors[i] = new Vector4(Linear(c.X), Linear(c.Y), Linear(c.Z), c.W);
                m.BoneWeight[i * 4] = w.X;
                m.BoneWeight[i * 4 + 1] = w.Y;
                m.BoneWeight[i * 4 + 2] = w.Z;
                m.BoneWeight[i * 4 + 3] = w.W;
            }
            return m;
        }

        private static float Linear(float v) => v <= 0.04045f ? v / 12.92f : (float)Math.Pow((v + 0.055) / 1.055, 2.4);

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
