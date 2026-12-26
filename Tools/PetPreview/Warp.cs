using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using PawAI.Pet;

namespace PetPreview
{
    /// <summary>
    /// "warp": true trong 1 cảnh "film": đo bé có bị méo hình không (26/12, Dat: "hình dạng biến đổi khi ngủ"). Mỗi mặt lưới so với lúc đứng yên:
    /// bị kéo dài / ép dẹp mấy lần. Báo riêng vùng đầu + cổ và vùng thân, cùng góc cổ - đầu vặn so với ngực.
    /// </summary>
    internal static class Warp
    {
        internal static void Measure(string name, Film.Actor a, List<Film.Shot> shots)
        {
            Vector3[] rest = a.D.Pos;
            int[] tris = a.M.Tris;
            int n = a.M.Order.Length;
            var zone = new int[n];   // 0 = bỏ qua, 1 = đầu + cổ, 2 = thân
            for (int i = 0; i < n; i++)
            {
                string b = a.M.Order[i];
                zone[i] = b == "head" || b == "neck" || b.StartsWith("soft_cheek") ? 1 : b == "chest" || b == "waist" || b == "body" || b.StartsWith("soft_") ? 2 : 0;
            }
            foreach (Film.Shot s in shots)
            {
                var bad = new float[3];
                var all = new float[3];
                var long99 = new[] { new List<(float, float)>(), new List<(float, float)>(), new List<(float, float)>() };
                for (int t = 0; t < tris.Length; t += 3)
                {
                    int i = tris[t], j = tris[t + 1], k = tris[t + 2];
                    int z = zone[Main(a, i)];
                    if (z == 0) continue;
                    if (!Stretch(rest[i], rest[j], rest[k], s.P[i], s.P[j], s.P[k], out float max, out float min, out float area)) continue;
                    all[z] += area;
                    if (max > 1.45f || min < 0.6f) bad[z] += area;
                    long99[z].Add((max, area));
                }
                string at(int z)
                {
                    long99[z].Sort((x, y) => x.Item1.CompareTo(y.Item1));
                    float sum = 0f;
                    foreach ((float m, float ar) in long99[z])
                    {
                        sum += ar;
                        if (sum > 0.98f * all[z]) return m.ToString("0.00");
                    }
                    return "-";
                }
                CreatureRig r = a.Cm.Rig;
                int chest = r["chest"], neck = r["neck"], head = r["head"];
                float Turn(int p, int q) => 2f * MathF.Acos(MotionMath.Clamp(MathF.Abs(Quaternion.Normalize(MotionMath.Inv(r.WorldRot[p]) * r.WorldRot[q]).W), 0f, 1f)) / MotionMath.Deg;
                Console.WriteLine($"{name,-24} t {s.T:0.00}  đầu+cổ méo {100f * bad[1] / all[1],5:0.0}% (kéo {at(1)})  thân méo {100f * bad[2] / all[2],5:0.0}% (kéo {at(2)})   " +
                                  (s == shots[shots.Count - 1] ? $"ngực→cổ {Turn(chest, neck):0}° ngực→đầu {Turn(chest, head):0}° cổ dời {1000f * r.Offset[neck].Length():0} mm cằm cách đất {1000f * Chin(a, s):0} mm" : ""));
            }
        }

        /// <summary>"size": true: khổ người ở dáng cuối (m cỡ gốc) — thân + chân, đuôi tách riêng. Để đặt ghế, xích đu vừa với bé.</summary>
        internal static void Size(string name, Film.Actor a, Film.Shot s)
        {
            Vector3 lo = new Vector3(9f), hi = new Vector3(-9f), tlo = lo, thi = hi, llo = lo, lhi = hi;
            for (int v = 0; v < s.P.Length; v++)
            {
                string b = a.M.Order[Main(a, v)];
                Vector3 p = s.P[v];
                if (b.StartsWith("tail_")) { tlo = Vector3.Min(tlo, p); thi = Vector3.Max(thi, p); continue; }
                lo = Vector3.Min(lo, p);
                hi = Vector3.Max(hi, p);
                if (p.Y < 0.12f) { llo = Vector3.Min(llo, p); lhi = Vector3.Max(lhi, p); }
            }
            Console.WriteLine($"{name,-24} thân X {lo.X:0.00}..{hi.X:0.00}  Z {lo.Z:0.00}..{hi.Z:0.00}  cao {hi.Y:0.00}   sát đất X {llo.X:0.00}..{lhi.X:0.00} Z {llo.Z:0.00}..{lhi.Z:0.00}   đuôi X {tlo.X:0.00}..{thi.X:0.00} Z {tlo.Z:0.00}..{thi.Z:0.00}");
        }

        private static float Chin(Film.Actor a, Film.Shot s)
        {
            float low = 9f;
            for (int v = 0; v < s.P.Length; v++)
                if (a.M.Order[Main(a, v)] == "head") low = MathF.Min(low, s.Pos.Y + s.P[v].Y);
            return low;
        }

        private static int Main(Film.Actor a, int v)
        {
            int best = 0;
            for (int k = 1; k < 4; k++)
                if (a.M.Weight[4 * v + k] > a.M.Weight[4 * v + best]) best = k;
            return a.M.Bone[4 * v + best];
        }

        private static bool Stretch(Vector3 a, Vector3 b, Vector3 c, Vector3 p, Vector3 q, Vector3 r, out float max, out float min, out float area)
        {
            max = min = 1f;
            Vector3 u = b - a, v = c - a;
            float l = u.Length();
            area = Vector3.Cross(u, v).Length() * 0.5f;
            if (l < 1e-6f || area < 1e-9f) return false;
            float vx = Vector3.Dot(v, u) / l, vy = 2f * area / l;
            Vector3 fx = (q - p) / l, fy = ((r - p) - fx * vx) / vy;
            float e = fx.LengthSquared(), g = fy.LengthSquared(), f = Vector3.Dot(fx, fy);
            float mid = 0.5f * (e + g), d = MathF.Sqrt(MathF.Max(0f, 0.25f * (e - g) * (e - g) + f * f));
            max = MathF.Sqrt(mid + d);
            min = MathF.Sqrt(MathF.Max(0f, mid - d));
            return true;
        }
    }
}
