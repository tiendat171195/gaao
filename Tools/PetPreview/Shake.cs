using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Newtonsoft.Json.Linq;
using PawAI.Pet;

namespace PetPreview
{
    /// <summary>
    /// "shake": đo da + lông rung bao nhiêu lúc bé đi đều (25/12, Dat: "lông của bé đang rung rung khá nhiều khi đi dạo").
    /// Giả lập đúng cách màn đi dạo đẩy bé: cảnh nằm xa gốc toạ độ (`at` m), khung hình không đều (`fps`, `jitter`), avatar tính trước hay sau khi được
    /// dời chỗ (`late`), chỗ đứng chạy đuổi theo (`chase`, 0 = đi đúng chỗ). In biên độ rung nhanh (trên ~5 lần / giây) theo từng phần thân, mm.
    /// </summary>
    internal static class Shake
    {
        public static void Measure(string mesh, JObject scene)
        {
            if (scene["shake"] is JArray many)   // nhiều phép đo trên cùng 1 bé
            {
                foreach (JToken one in many) Measure(mesh, new JObject { ["name"] = scene["name"] + " " + (string)one["name"], ["film"] = scene["film"], ["shake"] = one });
                return;
            }
            JObject f = (JObject)scene["film"];
            var s = (JObject)scene["shake"];
            float fps = (float?)s["fps"] ?? 60f, jitter = (float?)s["jitter"] ?? 0f, at = (float?)s["at"] ?? 0f, chase = (float?)s["chase"] ?? 0f, v = (float?)s["speed"] ?? 1.25f;
            float wind = (float?)s["wind"] ?? 0.35f;
            bool late = (bool?)s["late"] ?? false, old = (bool?)s["old"] ?? false;
            Film.Actor a = Film.Cast(mesh, f);
            if ((bool?)s["noflesh"] ?? false)
            {
                var bare = new SculptSpec { Name = "trơ" };
                bare.AddBone("body", null, default);
                typeof(CreatureMotion).GetField("_flesh", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(a.Cm, new FleshSprings(new CreatureRig(bare), 1f));
            }
            var rnd = new Random(3);
            int n = a.D.Pos.Length, step = Math.Max(1, n / 2500);
            int[] pick = Enumerable.Range(0, n / step).Select(i => i * step).ToArray();
            var time = new List<float>();
            var skin = new List<Vector3[]>();
            List<float> hang = new List<float>(), slip = new List<float>();
            var fur = new List<Vector3[]>();
            float want = 0f, shown = 0f, was = 0f, t = -2f;
            const float seconds = 5f;
            float Real(float z) => (float)(at + z) - at;   // số thực 32 bit ở xa gốc toạ độ chỉ còn mịn tới ~0,24 mm
            var dir = Vector3.Normalize(new Vector3(0.83f, 0f, 0.56f));
            while (t < seconds)
            {
                float dt = 1f / fps * (1f + jitter * (float)(rnd.NextDouble() * 2 - 1));
                t += dt;
                want += v * dt;
                shown = chase > 0f ? shown + (want - shown) * (1f - MathF.Exp(-dt * chase)) : want;
                float z = late ? was : shown;
                was = shown;
                a.Pos = new Vector3(0f, 0f, Real(z));
                a.Cm.Speed = v;
                a.Cm.Place(a.Pos, 0f);
                a.Cm.Update(dt);
                Vector3 lean = a.Sway.Step(a.Pos + a.Cm.RootPos, dt);
                if (t < 0f) continue;
                Planted(a, hang, slip);
                Film.Shot shot = Film.Take(a, t);
                time.Add(t);
                skin.Add(pick.Select(i => shot.P[i]).ToArray());
                if (a.D.Fur != null) fur.Add(pick.Select(i => Tip(shot.P[i], shot.N[i], shot.C[i], a.D.Fur.Length[i], a.Pos + new Vector3(at, 0f, 0f), lean, dir, wind, t + 40f, a.D.Pos[i], old)).ToArray());
            }
            string Part(int i)
            {
                string b = a.M.Order[a.M.Bone[4 * pick[i]]];
                return b.StartsWith("leg_") ? "chân" : b.StartsWith("tail_") ? "đuôi" : b.StartsWith("ear_") ? "tai" : b == "head" || b == "jaw" || b.StartsWith("soft_cheek") ? "đầu" : "thân";
            }
            string Axes(string part)   // tâm của 1 phần thân lắc bao nhiêu (mm, cả nhịp bước): ngang, lên xuống, tới lui
            {
                int[] own = Enumerable.Range(0, pick.Length).Where(i => Part(i) == part).ToArray();
                Vector3[] c = skin.Select(f0 => own.Aggregate(Vector3.Zero, (q, i) => q + f0[i]) / own.Length).ToArray();
                Vector3 mean = c.Aggregate(Vector3.Zero, (q, x) => q + x) / c.Length, var = c.Aggregate(Vector3.Zero, (q, x) => q + (x - mean) * (x - mean)) / c.Length;
                return part + " " + (1000 * MathF.Sqrt(var.X)).ToString("0.0") + "/" + (1000 * MathF.Sqrt(var.Y)).ToString("0.0") + "/" + (1000 * MathF.Sqrt(var.Z)).ToString("0.0");
            }
            string Table(List<Vector3[]> p)
            {
                var sum = new Dictionary<string, (double s, int n)>();
                int m = (int)(seconds * 120f) - 2;
                for (int i = 0; i < pick.Length; i++)
                {
                    var x = new Vector3[m];
                    int k = 0;
                    for (int j = 0; j < m; j++)
                    {
                        float at0 = time[0] + j / 120f;
                        while (k + 2 < time.Count && time[k + 1] < at0) k++;
                        x[j] = Vector3.Lerp(p[k][i], p[k + 1][i], MotionMath.Clamp01((at0 - time[k]) / MathF.Max(1e-5f, time[k + 1] - time[k])));
                    }
                    double e = 0;
                    int c = 0;
                    const int half = 9;   // trung bình trượt 0,16 giây: bỏ nhịp bước, giữ rung nhanh
                    for (int j = half; j < m - half; j++, c++)
                    {
                        Vector3 mean = Vector3.Zero;
                        for (int q = -half; q <= half; q++) mean += x[j + q];
                        e += (x[j] - mean / (2 * half + 1)).LengthSquared();
                    }
                    string key = Part(i);
                    sum.TryGetValue(key, out (double s, int n) o);
                    sum[key] = (o.s + e / c, o.n + 1);
                }
                return string.Join("  ", new[] { "thân", "đầu", "tai", "đuôi", "chân" }.Where(sum.ContainsKey).Select(k => k + " " + (1000 * Math.Sqrt(sum[k].s / sum[k].n)).ToString("0.00")));
            }
            var hz = (float)typeof(QuadMotion).GetField("_hz", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(a.Cm);
            var run = (float)typeof(QuadMotion).GetField("Run", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(a.Cm);
            var trot = (float)typeof(QuadMotion).GetField("_trot", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(a.Cm);
            Console.Write("[bước " + hz.ToString("0.0") + " lần/s, chạy " + run.ToString("0.0") + ", lon ton " + trot.ToString("0.0") + ", chân dài " + (a.Cm.Fit.BellyY).ToString("0.00") + ", bàn chân lúc bám đất: hở " + Worst(hang) + " trượt " + Worst(slip) + " mm] ");
            Console.WriteLine(((string)scene["name"]).PadRight(26) + " tâm x/y/z " + Axes("thân") + " " + Axes("đầu") + "  DA " + Table(skin) + (fur.Count > 0 ? "   | NGỌN LÔNG so với da " + Table(fur) : ""));
        }

        private const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;

        /// <summary>Chân đang bám đất mà xương bàn chân không tới được chỗ đã đặt: hở khỏi đất / lệch ngang bao nhiêu mét.</summary>
        private static void Planted(Film.Actor a, List<float> hang, List<float> slip)
        {
            var steps = (PawSteps)typeof(QuadMotion).GetField("_steps", Hidden).GetValue(a.Cm);
            var legs = (Array)typeof(QuadMotion).GetField("Legs", Hidden).GetValue(a.Cm);
            for (int i = 0; i < 4; i++)
            {
                if (steps.Result[i].Swing > 0f) continue;
                object leg = legs.GetValue(i);
                T Of<T>(string name) => (T)leg.GetType().GetField(name, Hidden).GetValue(leg);
                int foot = Of<int>("Foot"), bone = foot >= 0 ? foot : Of<int>("End");
                Vector3 d = a.Cm.ToWorld(a.Cm.Rig.WorldPos[bone]) - steps.Result[i].At;
                hang.Add(d.Y - Of<Vector3>("Home").Y * a.Cm.Scale);
                slip.Add(new Vector2(d.X, d.Z).Length());
            }
        }

        private static string Worst(List<float> x)
        {
            if (x.Count == 0) return "-";
            x.Sort();
            return (1000 * x[x.Count / 2]).ToString("0.0") + "/" + (1000 * x[(int)(x.Count * 0.95f)]).ToString("0.0");
        }

        /// <summary>Ngọn sợi lông lệch khỏi da (m): chép đúng phép tính của Vert trong ModelFur.shader ở lớp ngoài cùng.</summary>
        private static Vector3 Tip(Vector3 p, Vector3 n, Vector3 comb, float length, Vector3 foot, Vector3 sway, Vector3 dir, float power, float t, Vector3 rest, bool old)
        {
            Vector3 c = comb - n * Vector3.Dot(comb, n);
            c *= comb.Length() / MathF.Max(c.Length(), 1e-4f);
            float ripple, wave;
            if (!old)   // theo chỗ trên mình bé
            {
                wave = MathF.Sin(Vector3.Dot(rest, dir) * 9.2f - t * 2.9f);
                ripple = MathF.Sin(Vector3.Dot(rest, new Vector3(16f, 22f, 28f)) - t * 4.3f + wave * 0.6f);
            }
            else        // trước 25/12: theo chỗ trong thế giới
            {
                Vector3 q = p + foot;
                float along = Vector3.Dot(q, dir);
                wave = MathF.Sin(along * 11f - t * 5.4f);
                ripple = MathF.Sin(along * 27f - t * 10.7f + Vector3.Dot(q, new Vector3(9f, 13f, 7f)));
            }
            Vector3 lean = dir * (power * (0.8f + 0.75f * wave + 0.22f * ripple)) + new Vector3(dir.Z, 0f, -dir.X) * (power * 0.3f * ripple) + sway * (1f + 0.12f * ripple);
            lean -= n * Vector3.Dot(lean, n);
            float against = MotionMath.Clamp01(-Vector3.Dot(c, lean)), crest = power * MotionMath.Clamp01(0.55f * wave + 0.45f * ripple);
            Vector3 slide = c * (0.95f - 0.7f * MotionMath.Clamp01(against + 0.6f * crest)) + lean * 2.2f;
            slide *= MathF.Min(1f, (1.35f + 0.35f * MotionMath.Clamp01(power)) / MathF.Max(slide.Length(), 1e-4f));
            return Vector3.Normalize(n + slide) * (length * (1f + 0.42f * MotionMath.Clamp01(crest + 0.7f * against)));
        }
    }
}
