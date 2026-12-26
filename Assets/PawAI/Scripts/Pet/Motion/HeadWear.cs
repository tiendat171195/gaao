using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Pet.MotionMath;

namespace PawAI.Pet
{
    /// <summary>
    /// Chỗ đội mũ, cài nơ, ngậm đồ đo trên DA ĐẦU THẬT của đúng bé này (26/12, Dat: "mũi bé lỗi khi đi dạo", vương miện lún vào đầu): trước đây đặt theo
    /// bán kính đầu ước từ xương nên có bé vương miện chìm trong lông, đồ ngậm đè lên mũi. Mọi số nằm trong khung đầu: gốc = HeadAnchor,
    /// đơn vị = bán kính đầu, +Y lên, +Z đúng hướng mặt (có model gen sẵn đầu ngoái lệch 27°, HeadAnchor đã xoay bù).
    /// </summary>
    public sealed class HeadWear
    {
        /// <summary>Vòng vương miện: tâm nằm trên da, hướng vuông góc với chỏm đầu, bán kính vòng.</summary>
        public Vector3 CrownAt, CrownUp;
        public float CrownRing;

        /// <summary>Nơ cài lệch phải đỉnh đầu: điểm trên da + hướng ra ngoài.</summary>
        public Vector3 BowAt, BowUp;

        /// <summary>Nửa bề ngang sọ (không kể tai) ở ngang trán: mũ len phải rộng hơn mức này.</summary>
        public float Skull;

        /// <summary>Chóp mũi và khoé miệng ngay dưới mũi (trên da).</summary>
        public Vector3 Nose, Mouth;

        /// <summary>`p` = các đỉnh da đầu (không tai) trong khung đầu nói trên. null = quá ít đỉnh.</summary>
        public static HeadWear Measure(IReadOnlyList<Vector3> p)
        {
            if (p == null || p.Count < 60) return null;
            var w = new HeadWear { CrownRing = 0.46f };
            // chỏm đầu: độ cao da ở 12 hướng quanh vòng, bỏ sừng / vây mọc giữa đầu (lấy số giữa), rồi đặt vòng nghiêng theo mặt phẳng khớp nhất
            const int N = 12;
            var h = new float[N];
            Ring(p, w.CrownRing, h);
            var sorted = (float[])h.Clone();
            Array.Sort(sorted);
            float mid = 0.5f * (sorted[N / 2] + sorted[N / 2 - 1]), sum = 0f, sx = 0f, sz = 0f;
            for (int i = 0; i < N; i++)
            {
                float a = i * Tau / N, y = Clamp(h[i], mid - 0.18f, mid + 0.12f);
                sum += y;
                sx += y * MathF.Sin(a);
                sz += y * MathF.Cos(a);
            }
            float gx = 2f * sx / N / w.CrownRing, gz = 2f * sz / N / w.CrownRing;   // độ dốc của chỏm đầu
            w.CrownUp = Vector3.Normalize(new Vector3(-0.6f * gx, 1f, -0.6f * gz));
            w.CrownAt = new Vector3(0f, sum / N, 0f);
            Vector3 bow = Vector3.Normalize(new Vector3(0.52f, 0.86f, 0.1f));
            w.BowAt = bow * Reach(p, bow, 0.28f);
            w.BowUp = Vector3.Normalize(bow + 0.4f * Vector3.UnitY);
            var side = new List<float>();
            foreach (Vector3 v in p)
                if (v.Y > 0.25f && v.Y < 0.55f) side.Add(Math.Abs(v.X));
            side.Sort();
            w.Skull = side.Count > 20 ? side[(int)(0.96f * (side.Count - 1))] : 1f;
            // mũi: chỗ nhô ra trước nhất gần giữa mặt, dưới tầm mắt
            Vector3 nose = new Vector3(0f, -0.2f, -9f);
            foreach (Vector3 v in p)
                if (Math.Abs(v.X) < 0.16f && v.Y < 0.35f && v.Y > -0.75f && v.Z > nose.Z) nose = v;
            w.Nose = new Vector3(0f, nose.Y, nose.Z);
            float my = nose.Y - 0.2f, mz = -9f;
            foreach (Vector3 v in p)
                if (Math.Abs(v.X) < 0.16f && Math.Abs(v.Y - my) < 0.07f) mz = Math.Max(mz, v.Z);
            w.Mouth = new Vector3(0f, my, mz > -9f ? mz : nose.Z - 0.1f);
            return w;
        }

        /// <summary>Độ cao da ở từng hướng quanh trục đầu, cách trục `ring`.</summary>
        private static void Ring(IReadOnlyList<Vector3> p, float ring, float[] h)
        {
            for (int i = 0; i < h.Length; i++) h[i] = float.MinValue;
            foreach (Vector3 v in p)
            {
                float d = MathF.Sqrt(v.X * v.X + v.Z * v.Z);
                if (v.Y < 0f || Math.Abs(d - ring) > 0.07f) continue;
                float a = MathF.Atan2(v.X, v.Z) / Tau * h.Length;
                int i = ((int)MathF.Round(a) % h.Length + h.Length) % h.Length;
                h[i] = Math.Max(h[i], v.Y);
            }
            float any = 0f;
            int n = 0;
            foreach (float y in h)
                if (y > float.MinValue)
                {
                    any += y;
                    n++;
                }
            for (int i = 0; i < h.Length; i++)
                if (h[i] <= float.MinValue) h[i] = n > 0 ? any / n : 0.9f;   // lưới thưa: hướng không có đỉnh nào lấy mức chung
        }

        /// <summary>Da cách tâm đầu bao xa theo hướng `dir` (nhìn trong hình nón `cone` rad).</summary>
        private static float Reach(IReadOnlyList<Vector3> p, Vector3 dir, float cone)
        {
            float best = 0f, c = MathF.Cos(cone);
            foreach (Vector3 v in p)
            {
                float l = v.Length(), along = Vector3.Dot(v, dir);
                if (l > 1e-4f && along > c * l) best = Math.Max(best, along);
            }
            return best > 0f ? best : 1f;
        }
    }
}
