using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Pet
{
    /// <summary>
    /// Bộ lông bay của model thú (24/12, Dat: "lông da bay trong gió không lỗi"): mỗi đỉnh lưới 1 chiều chải (Comb) + 1 độ dài sợi (Length, mét),
    /// shader PawAI/ModelFur mọc các lớp vỏ theo đó. Chiều chải xuôi như mèo thật: từ mũi toả ra sau, dọc lưng về đuôi, xuôi chân xuống bàn, theo ống đuôi
    /// tới chóp. Độ dài theo vùng (mặt, bàn chân ngắn; ngực, bụng, đuôi dài) × độ xù của bé (<see cref="FluffOf"/>: giống, tuổi, phong cách).
    /// C# thuần, tính 1 lần lúc dựng bé; Tools/PetPreview dùng chung.
    /// </summary>
    public sealed class FurCoat
    {
        public Vector3[] Comb;
        public float[] Length;

        /// <summary>Số lần lặp ảnh sợi trên 1 đơn vị UV để sợi lông cỡ như nhau ở mọi model.</summary>
        public float Tile = 6f;

        /// <summary>Bề ngang 1 mảnh ảnh sợi trên thân bé (m); ảnh có 46 sợi mỗi chiều nên sợi cách nhau ~5 mm trên bé cao 85 cm.</summary>
        private const float Patch = 0.25f;

        /// <summary>Độ xù 0,5 (Xiêm sát da) … 1,45 (Tuyết, Linh Miêu lông dài). Bé con bông hơn; dễ thương bông hơn chút, ngầu gọn hơn chút.</summary>
        public static float FluffOf(PetDna dna, EvolutionStage stage, PetStyle style)
        {
            dna = dna ?? new PetDna();
            float k = 1f;
            if ((Species)dna.Species == Species.Cat)
                switch (dna.Variant)
                {
                    case 1: k = 1.1f; break;    // Tam Thể
                    case 2: k = 0.6f; break;    // Xiêm
                    case 3: k = 0.85f; break;   // Mun: nhung ngắn
                    case 4: k = 1.3f; break;    // Tuyết: lông dài
                    case 5: k = 1.25f; break;   // Linh Miêu
                }
            if (stage <= EvolutionStage.Child) k *= 1.12f;
            return Math.Max(0.5f, Math.Min(1.45f, k * (1f + 0.15f * style.Cute - 0.08f * style.Cool)));
        }

        /// <summary>
        /// `pos` / `nrm` = lưới lúc nghỉ (m, +Y lên, +Z trước mặt); `bones` / `weights` 4 mỗi đỉnh; `names` tên xương theo chỉ số.
        /// </summary>
        public static FurCoat Grow(IReadOnlyList<Vector3> pos, IReadOnlyList<Vector3> nrm, IReadOnlyList<Vector2> uv, IReadOnlyList<int> tris,
                                   IReadOnlyList<int> bones, IReadOnlyList<float> weights, IReadOnlyList<string> names, MorphAnchors a, MorphLook morph, float fluff)
        {
            int n = pos.Count;
            var f = new FurCoat { Comb = new Vector3[n], Length = new float[n] };
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (Vector3 p in pos)
            {
                lo = Math.Min(lo, p.Y);
                hi = Math.Max(hi, p.Y);
            }
            float tall = Math.Max(0.05f, hi - lo), u = tall / 0.85f;   // số đo dưới đây ghi cho bé cao 85 cm
            Vector3 nose = a.Nose;
            float eyeGap = Math.Max(0.02f, (a.Eyes[1].Center - a.Eyes[0].Center).Length());

            var kind = new Zone[names.Count];
            for (int i = 0; i < kind.Length; i++) kind[i] = ZoneOf(names[i], a, morph);

            for (int v = 0; v < n; v++)
            {
                Vector3 p = pos[v], up = v < nrm.Count ? nrm[v] : Vector3.UnitY, flow = Vector3.Zero;
                float len = 0f, sum = 0f, headW = 0f;
                for (int k = 0; k < 4; k++)
                {
                    float w = weights[4 * v + k];
                    if (w <= 0f) continue;
                    Zone z = kind[bones[4 * v + k]];
                    Vector3 d = z.Flow;
                    if (z.Head)   // mặt: toả từ mũi ra sau
                    {
                        Vector3 away = p - nose;
                        d = Vector3.Normalize(away / Math.Max(0.02f, away.Length()) + new Vector3(0f, -0.25f, -0.35f));
                        headW += w;
                    }
                    flow += d * w;
                    len += z.Length * w;
                    sum += w;
                }
                if (sum <= 1e-5f) continue;
                len /= sum;
                headW /= sum;
                if (headW > 0f)   // mặt: sát mũi nhẵn, má và gáy dài dần; quanh mắt không mọc
                {
                    float from = (p - nose).Length(), back = MotionMath.Smooth(0.5f * eyeGap, 2.6f * eyeGap, from);
                    float eye = MotionMath.Smooth(0.2f * eyeGap, 0.5f * eyeGap, from);   // mũi trần
                    foreach (MorphAnchors.Eye e in a.Eyes) eye = Math.Min(eye, MotionMath.Smooth(1.3f, 2.1f, (p - e.Center).Length() / Math.Max(0.005f, e.A)));
                    len *= MotionMath.Lerp(1f, (0.15f + 0.95f * back) * eye, headW);
                }
                // ngực trước, bụng dài hơn lưng
                float front = MotionMath.Smooth(0.25f, 0.85f, up.Z) * (1f - headW), under = MotionMath.Smooth(0.2f, 0.8f, -up.Y) * (1f - headW);
                len *= 1f + (0.4f + 0.5f * morph.Ruff) * front + 0.25f * under;
                f.Length[v] = Math.Max(0f, len) * fluff * u;

                flow -= up * Vector3.Dot(flow, up);
                float m = flow.Length();
                f.Comb[v] = m > 0.12f ? flow / m : flow / 0.12f;   // chỗ chiều chải vuông góc với da (chóp mông, chóp mũi): lông dựng thẳng
            }
            Smooth(f, tris, 3);
            for (int v = 0; v < n; v++)
            {
                Vector3 up = v < nrm.Count ? nrm[v] : Vector3.UnitY, c = f.Comb[v] - up * Vector3.Dot(f.Comb[v], up);
                float m = c.Length();
                f.Comb[v] = m > 1f ? c / m : c;
            }
            f.Tile = Tiling(pos, uv, tris, u);
            return f;
        }

        private struct Zone
        {
            public Vector3 Flow;
            public float Length;   // m, bé cao 85 cm, độ xù 1
            public bool Head;
        }

        private static Zone ZoneOf(string bone, MorphAnchors a, MorphLook morph)
        {
            string b = SoftFlesh.HostOf(bone) ?? bone;
            if (b.StartsWith("ear_l", StringComparison.Ordinal)) return new Zone { Flow = Dir(a.Ear0Tip - a.Ear0), Length = 0.008f + 0.006f * morph.EarTuft };
            if (b.StartsWith("ear_r", StringComparison.Ordinal)) return new Zone { Flow = Dir(a.Ear1Tip - a.Ear1), Length = 0.008f + 0.006f * morph.EarTuft };
            if (b == "head" || b == "jaw") return new Zone { Head = true, Length = 0.02f + 0.006f * Math.Max(0f, morph.Cheek) };
            if (b.StartsWith("tail_", StringComparison.Ordinal) && a.Tail != null && a.Tail.Length > 1 && int.TryParse(b.Substring(5), out int t))
            {
                int i = Math.Min(t, a.Tail.Length - 2);
                float s = t / (float)Math.Max(1, a.Tail.Length - 2), fat = s < 0.5f ? morph.TailRoot + (morph.TailMid - morph.TailRoot) * 2f * s : morph.TailMid + (morph.TailTip - morph.TailMid) * (2f * s - 1f);
                return new Zone { Flow = Dir(a.Tail[i + 1] - a.Tail[i]), Length = 0.026f * Math.Max(0.7f, Math.Min(1.6f, fat)) };
            }
            if (b.StartsWith("leg_", StringComparison.Ordinal))
            {
                float l = b.EndsWith("_foot", StringComparison.Ordinal) ? 0.007f : b.EndsWith("_hock", StringComparison.Ordinal) ? 0.01f : b.EndsWith("_lower", StringComparison.Ordinal) ? 0.013f : 0.021f;
                return new Zone { Flow = Dir(new Vector3(0f, -1f, -0.25f)), Length = l };
            }
            switch (b)
            {
                case "neck": return new Zone { Flow = Dir(new Vector3(0f, -0.5f, -1f)), Length = 0.029f + 0.012f * morph.Ruff };
                case "chest": return new Zone { Flow = Dir(new Vector3(0f, -0.4f, -1f)), Length = 0.027f + 0.008f * morph.Ruff };
                case "body": case "waist": return new Zone { Flow = Dir(new Vector3(0f, -0.3f, -1f)), Length = 0.024f };
                default: return new Zone { Flow = Dir(new Vector3(0f, -0.3f, -1f)), Length = 0.018f };
            }
        }

        private static Vector3 Dir(Vector3 v) => v.LengthSquared() > 1e-10f ? Vector3.Normalize(v) : new Vector3(0f, 0f, -1f);

        /// <summary>Loang nhẹ theo cạnh lưới: ranh giới 2 vùng (cổ - đầu, thân - chân) không có bậc thang.</summary>
        private static void Smooth(FurCoat f, IReadOnlyList<int> tris, int rounds)
        {
            int n = f.Length.Length;
            var sum = new Vector4[n];
            var count = new int[n];
            for (int r = 0; r < rounds; r++)
            {
                Array.Clear(sum, 0, n);
                Array.Clear(count, 0, n);
                for (int t = 0; t + 2 < tris.Count; t += 3)
                {
                    int i = tris[t], j = tris[t + 1], k = tris[t + 2];
                    Vector4 vi = Of(f, i), vj = Of(f, j), vk = Of(f, k);
                    sum[i] += vj + vk; count[i] += 2;
                    sum[j] += vi + vk; count[j] += 2;
                    sum[k] += vi + vj; count[k] += 2;
                }
                for (int i = 0; i < n; i++)
                {
                    if (count[i] == 0) continue;
                    Vector4 m = Vector4.Lerp(Of(f, i), sum[i] / count[i], 0.6f);
                    f.Comb[i] = new Vector3(m.X, m.Y, m.Z);
                    f.Length[i] = Math.Min(m.W, f.Length[i] * 1.35f + 0.0008f);   // chỗ nhẵn (quanh mắt, mũi) không bị lông dài tràn vào
                }
            }
        }

        private static Vector4 Of(FurCoat f, int i) => new Vector4(f.Comb[i], f.Length[i]);

        private static float Tiling(IReadOnlyList<Vector3> pos, IReadOnlyList<Vector2> uv, IReadOnlyList<int> tris, float unit)
        {
            if (uv == null || uv.Count < pos.Count) return 6f;
            double area = 0, flat = 0;
            for (int t = 0; t + 2 < tris.Count; t += 3)
            {
                int i = tris[t], j = tris[t + 1], k = tris[t + 2];
                area += Vector3.Cross(pos[j] - pos[i], pos[k] - pos[i]).Length();
                Vector2 p = uv[j] - uv[i], q = uv[k] - uv[i];
                flat += Math.Abs(p.X * q.Y - p.Y * q.X);
            }
            if (area <= 0 || flat <= 1e-9) return 6f;
            float metres = (float)Math.Sqrt(area / flat);   // 1 đơn vị UV trải bao nhiêu mét da
            return Math.Max(2f, Math.Min(16f, metres / (Patch * unit)));
        }

        // ------------------------------------------------------------------ ảnh sợi lông

        /// <summary>
        /// Ảnh sợi lông lặp liền mép (RGBA, `size` × `size`): R = chiều cao sợi (rải đều 0..1, mỗi chấm 1 sợi), G = chòm lông (mảng mềm), B = sắc riêng từng sợi.
        /// Dựng bằng code nên không cần file ảnh; xa thì mip tự trộn thành lớp nhung mịn.
        /// </summary>
        public static byte[] Strands(int size = 256, int across = 46, int seed = 7)
        {
            var rnd = new Random(seed);
            var px = new Vector2[across * across];
            var tone = new float[across * across];
            var top = new float[across * across];
            for (int i = 0; i < px.Length; i++)
            {
                px[i] = new Vector2((float)rnd.NextDouble() * 0.8f + 0.1f, (float)rnd.NextDouble() * 0.8f + 0.1f);
                tone[i] = (float)rnd.NextDouble();
                top[i] = 0.25f + 0.75f * (float)rnd.NextDouble();
            }
            const int clumps = 12;
            var clump = new float[clumps * clumps];
            for (int i = 0; i < clump.Length; i++) clump[i] = (float)rnd.NextDouble();
            var data = new byte[size * size * 4];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float gx = (x + 0.5f) / size * across, gy = (y + 0.5f) / size * across, best = 0f, b = 0.5f;
                    int cx = (int)gx, cy = (int)gy;
                    for (int j = -1; j <= 1; j++)
                        for (int i = -1; i <= 1; i++)
                        {
                            int q = (cy + j + across) % across * across + (cx + i + across) % across;
                            float dx = cx + i + px[q].X - gx, dy = cy + j + px[q].Y - gy;
                            float d = (float)Math.Sqrt(dx * dx + dy * dy), h = top[q] * Math.Max(0f, 1f - d * 1.05f);   // hình nón: gốc to, ngọn nhọn
                            if (h > best)
                            {
                                best = h;
                                b = tone[q];
                            }
                        }
                    float ux = (x + 0.5f) / size * clumps, uy = (y + 0.5f) / size * clumps;
                    int ix = (int)ux, iy = (int)uy;
                    float fx = ux - ix, fy = uy - iy;
                    fx = fx * fx * (3f - 2f * fx);
                    fy = fy * fy * (3f - 2f * fy);
                    float C(int i, int j) => clump[j % clumps * clumps + i % clumps];
                    float g = (C(ix, iy) * (1f - fx) + C(ix + 1, iy) * fx) * (1f - fy) + (C(ix, iy + 1) * (1f - fx) + C(ix + 1, iy + 1) * fx) * fy;
                    int o = 4 * (y * size + x);
                    data[o] = B(best * 1.15f);
                    data[o + 1] = B(g);
                    data[o + 2] = B(b);
                    data[o + 3] = 255;
                }
            return data;
        }

        private static byte B(float v) => (byte)Math.Max(0, Math.Min(255, (int)(v * 255f + 0.5f)));
    }
}
