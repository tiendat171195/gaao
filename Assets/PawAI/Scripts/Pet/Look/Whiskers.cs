using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Pet
{
    /// <summary>Râu của 1 bé: dài, dày, xệ tới đâu, có râu mày không. Đơn vị = khoảng cách 2 mắt.</summary>
    public struct WhiskerLook
    {
        public float Length, Width, Droop;
        public bool Brow;

        /// <summary>Bé sơ sinh râu ngắn mảnh, càng lớn càng dài; dễ thương thì cong mềm, ngầu thì dài và thẳng hơn.</summary>
        public static WhiskerLook For(EvolutionStage stage, AdultForm form, PetStyle style)
        {
            var l = new WhiskerLook { Length = 1.02f, Width = 0.0125f, Droop = 1f, Brow = true };
            if (stage <= EvolutionStage.Baby) { l.Length = 0.7f; l.Width = 0.0095f; }
            else if (stage == EvolutionStage.Child) { l.Length = 0.82f; l.Width = 0.0105f; }
            else if (stage == EvolutionStage.Teen) l.Length = 0.94f;
            else if (stage == EvolutionStage.Ultimate) { l.Length = 1.16f; l.Width = 0.0135f; }
            if (form == AdultForm.Steel || stage == EvolutionStage.Ultimate) l.Brow = false;   // trán có giáp / vương miện
            l.Length *= 1f + 0.1f * style.Cool;
            l.Droop *= 1f + 0.3f * style.Cute - 0.35f * style.Cool;
            return l;
        }
    }

    /// <summary>
    /// Râu mèo dựng bằng code (02/01/2027, Dat: "model mèo đang lỗi phần râu"): râu model gen là que lưới dày, cụt, dính chùm vào mõm và bị tô theo màu lông,
    /// nên đã cắt khỏi FBX (Tools/Blender/trim_whiskers.py). Ở đây mọc lại 10 sợi mảnh mỗi bên (3 hàng so le như mèo thật) + 2 sợi trên mỗi mắt:
    ///  * gốc dò trên mặt da ĐÃ NẮN theo DNA, cắm sâu vào da một chút nên mõm ngắn / dài cỡ nào cũng dính;
    ///  * mỗi sợi được dò với lưới đầu: chạm má, bờm, giáp má thì chĩa ra trước thêm cho tới khi thoáng, không thoáng được thì ngắn lại;
    ///  * vẽ bằng PawAI/ModelWhisker (dải luôn quay về máy, xa thì mờ dần chứ không răng cưa). C# thuần: Tools/PetPreview dùng chung.
    /// </summary>
    public sealed class Whiskers
    {
        public const int Segments = 8;

        /// <summary>Trên 1 sợi: điểm giữa, hướng sợi; U = (−1 / +1 hai mép dải, 0 gốc .. 1 ngọn); Width = bề ngang (m); Tag = (bên −1 trái mặt / +1 phải, pha, dài sợi (m), 1 = râu mày).</summary>
        public Vector3[] Pos, Dir;
        public Vector2[] U;
        public float[] Width;
        public Vector4[] Tag;
        public int[] Tris;

        /// <summary>Hệ trục mặt lúc nghỉ, chỗ ngọn râu trung bình mỗi bên và chiều dài râu (m) — cho <see cref="WhiskerSway"/>.</summary>
        public Vector3 Right, Up, Fwd, TipL, TipR;
        public float Reach;

        /// <summary>Đường từng sợi (để kiểm tra).</summary>
        public readonly List<Vector3[]> Strands = new List<Vector3[]>();

        // (ngang, dọc) gốc râu so với chóp mũi; chĩa trước; ngóc lên; dài. Hàng trên ngắn, hàng giữa dài nhất
        private static readonly float[] Plan =
        {
            0.27f, -0.085f, 0.62f, 0.26f, 0.8f,
            0.375f, -0.075f, 0.34f, 0.3f, 0.86f,
            0.475f, -0.085f, 0.1f, 0.3f, 0.78f,
            0.25f, -0.155f, 0.66f, 0.03f, 0.92f,
            0.345f, -0.15f, 0.44f, 0.05f, 1.02f,
            0.44f, -0.15f, 0.24f, 0.07f, 1f,
            0.53f, -0.155f, 0.06f, 0.06f, 0.84f,
            0.29f, -0.225f, 0.56f, -0.2f, 0.84f,
            0.385f, -0.22f, 0.34f, -0.18f, 0.92f,
            0.475f, -0.22f, 0.14f, -0.16f, 0.82f,
        };

        /// <summary>Mọc râu trên lưới đã nắn. `nose` = chóp mũi sau khi nắn. null = không dò được da mõm.</summary>
        public static Whiskers Grow(IReadOnlyList<Vector3> pos, IReadOnlyList<int> tris, MorphAnchors a, Vector3 nose, WhiskerLook look)
        {
            if (pos == null || tris == null || a?.Eyes == null || a.Eyes.Length != 2 || look.Length <= 0f) return null;
            float d = a.EyeGap;
            Vector3 right = a.Eyes[1].Center - a.Eyes[0].Center, up = Vector3.UnitY;
            right.Y = 0f;
            if (d < 1e-4f || right.LengthSquared() < 1e-10f) return null;
            right = Vector3.Normalize(right);
            Vector3 fwd = Vector3.Cross(right, up);
            if (Vector3.Dot(fwd, a.Eyes[0].Normal + a.Eyes[1].Normal) < 0f) fwd = -fwd;
            var skin = new Skin(pos, tris, nose, 2.3f * d);
            var w = new Whiskers { Right = right, Up = up, Fwd = fwd, Reach = look.Length * d };
            var wide = new List<float>();
            var tag = new List<Vector4>();
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 tips = Vector3.Zero;
                int grown = 0;
                for (int i = 0; i < Plan.Length / 5; i++)
                {
                    int o = 5 * i;
                    float j = Jitter(i, side), j2 = Jitter(i + 31, side), j3 = Jitter(i + 67, side);
                    Vector3 from = nose + right * (side * d * (Plan[o] + 0.012f * j)) + up * (d * (Plan[o + 1] + 0.01f * j2));
                    Vector3[] s = Strand(skin, from, side, right, up, fwd, d, Plan[o + 2] + 0.07f * j2, Plan[o + 3] + 0.06f * j, look.Length * d * Plan[o + 4] * (1f + 0.07f * j3), look.Droop * (1f + 0.25f * j));
                    if (s == null) continue;
                    w.Strands.Add(s);
                    wide.Add(look.Width * d * (0.9f + 0.18f * Plan[o + 4] + 0.1f * j3));
                    tag.Add(new Vector4(side, i * 1.7f + 0.6f * j, Vector3.Distance(s[0], s[Segments]), 0f));
                    tips += s[Segments];
                    grown++;
                }
                if (grown == 0) return null;
                if (side < 0) w.TipL = tips / grown;
                else w.TipR = tips / grown;
                for (int i = 0; look.Brow && i < 2; i++)
                {
                    MorphAnchors.Eye e = a.Eyes[side < 0 ? 0 : 1];
                    Vector3 from = e.Center + right * (side * d * (0.03f + 0.09f * i)) + up * (d * 0.27f - 0.02f * d * i);
                    from += fwd * Vector3.Dot(nose - from, fwd);
                    Vector3[] s = Strand(skin, from, side, right * 0.55f, up, fwd, d, 0.55f, 0.95f - 0.25f * i, look.Length * d * (0.44f - 0.08f * i), look.Droop * 1.5f);
                    if (s == null) continue;
                    w.Strands.Add(s);
                    wide.Add(look.Width * d * 0.72f);
                    tag.Add(new Vector4(side, 20f + i * 2.3f, Vector3.Distance(s[0], s[Segments]), 1f));
                }
            }
            w.Mesh(wide, tag);
            return w;
        }

        private static Vector3[] Strand(Skin skin, Vector3 from, int side, Vector3 right, Vector3 up, Vector3 fwd, float d, float ahead, float lift, float len, float droop)
        {
            if (!skin.Hit(from + fwd * (0.5f * d), -fwd, 1.6f * d, out float h, out Vector3 n)) return null;
            Vector3 root = from + fwd * (0.5f * d - h);
            if (Vector3.Dot(n, fwd) < 0f) n = -n;
            root -= n * (0.014f * d);
            var p = new Vector3[Segments + 1];
            float open = 0f;
            for (int tries = 0; ; tries++)
            {
                Vector3 dir = Vector3.Normalize(right * side + fwd * (ahead + 0.2f * tries) + up * lift);
                float face = Vector3.Dot(dir, n);
                if (face < 0.3f) dir = Vector3.Normalize(dir + n * (0.3f - face));   // luôn chĩa khỏi da
                Vector3 sag = (up * -0.17f - fwd * (0.2f * Math.Max(0f, 1f - 0.3f * tries))) * droop;
                for (int k = 0; k <= Segments; k++)
                {
                    float t = k / (float)Segments;
                    p[k] = root + (dir * t + sag * (t * t)) * len;
                }
                open = skin.Clear(p);
                if (open >= 1f) return p;
                if (tries < 5) continue;
                if (open < 0.4f) return null;
                // chĩa hết cỡ vẫn vướng: cắt ngắn ngay trước chỗ vướng
                for (int k = 0; k <= Segments; k++)
                {
                    float t = k / (float)Segments * open * 0.92f;
                    p[k] = root + (dir * t + sag * (t * t)) * len;
                }
                return p;
            }
        }

        private void Mesh(List<float> wide, List<Vector4> tag)
        {
            int n = Strands.Count, row = 2 * (Segments + 1);
            Pos = new Vector3[n * row];
            Dir = new Vector3[n * row];
            U = new Vector2[n * row];
            Width = new float[n * row];
            Tag = new Vector4[n * row];
            Tris = new int[n * Segments * 6];
            for (int s = 0, v = 0, t = 0; s < n; s++)
            {
                Vector3[] p = Strands[s];
                for (int k = 0; k <= Segments; k++)
                {
                    Vector3 dir = Vector3.Normalize(p[Math.Min(Segments, k + 1)] - p[Math.Max(0, k - 1)]);
                    float f = k / (float)Segments;
                    for (int e = -1; e <= 1; e += 2, v++)
                    {
                        Pos[v] = p[k];
                        Dir[v] = dir;
                        U[v] = new Vector2(e, f);
                        Width[v] = wide[s] * (1f - 0.86f * f);
                        Tag[v] = tag[s];
                    }
                    if (k == Segments) continue;
                    int b = v - 2;
                    Tris[t++] = b;
                    Tris[t++] = b + 2;
                    Tris[t++] = b + 1;
                    Tris[t++] = b + 1;
                    Tris[t++] = b + 2;
                    Tris[t++] = b + 3;
                }
            }
        }

        /// <summary>Lệch nhẹ cố định theo số sợi (−1..1): 2 bên không đối xứng như soi gương.</summary>
        private static float Jitter(int i, int side)
        {
            uint h = (uint)(i * 2 + (side > 0 ? 1 : 0)) * 2654435761u;
            h ^= h >> 15;
            h *= 2246822519u;
            h ^= h >> 13;
            return (h & 0xFFFF) / 32767.5f - 1f;
        }

        /// <summary>Các mặt lưới quanh mõm, dò tia.</summary>
        private sealed class Skin
        {
            private readonly List<Vector3> _a = new List<Vector3>(), _ab = new List<Vector3>(), _ac = new List<Vector3>();

            public Skin(IReadOnlyList<Vector3> pos, IReadOnlyList<int> tris, Vector3 at, float radius)
            {
                float r2 = radius * radius;
                for (int t = 0; t + 2 < tris.Count; t += 3)
                {
                    Vector3 a = pos[tris[t]];
                    if (Vector3.DistanceSquared(a, at) > r2) continue;
                    _a.Add(a);
                    _ab.Add(pos[tris[t + 1]] - a);
                    _ac.Add(pos[tris[t + 2]] - a);
                }
            }

            /// <summary>Mặt gần nhất trên tia (cả 2 chiều mặt).</summary>
            public bool Hit(Vector3 o, Vector3 dir, float most, out float at, out Vector3 normal)
            {
                at = most;
                int best = -1;
                for (int i = 0; i < _a.Count; i++)
                {
                    Vector3 h = Vector3.Cross(dir, _ac[i]);
                    float det = Vector3.Dot(_ab[i], h);
                    if (det > -1e-14f && det < 1e-14f) continue;
                    float inv = 1f / det;
                    Vector3 s = o - _a[i];
                    float u = inv * Vector3.Dot(s, h);
                    if (u < 0f || u > 1f) continue;
                    Vector3 q = Vector3.Cross(s, _ab[i]);
                    float v = inv * Vector3.Dot(dir, q);
                    if (v < 0f || u + v > 1f) continue;
                    float t = inv * Vector3.Dot(_ac[i], q);
                    if (t <= 1e-6f || t >= at) continue;
                    at = t;
                    best = i;
                }
                normal = best >= 0 ? Vector3.Normalize(Vector3.Cross(_ab[best], _ac[best])) : Vector3.UnitY;
                return best >= 0;
            }

            /// <summary>Sợi râu thoáng tới đâu (0..1): 1 = không chạm gì ngoài chỗ gốc cắm vào da.</summary>
            public float Clear(Vector3[] p)
            {
                bool outside = false;
                for (int k = 0; k + 1 < p.Length; k++)
                {
                    Vector3 d = p[k + 1] - p[k];
                    float len = d.Length();
                    if (len < 1e-6f) continue;
                    d /= len;
                    float from = 0f;
                    if (!outside)   // đoạn đầu: chui từ trong da ra, bỏ qua lần cắt đó
                    {
                        outside = true;
                        if (Hit(p[k], d, len, out float skin, out _)) from = skin + 1e-4f;
                    }
                    if (from < len && Hit(p[k] + d * from, d, len - from, out float at, out _)) return (k + (from + at) / len) / (p.Length - 1);
                }
                return 1f;
            }
        }
    }
}
