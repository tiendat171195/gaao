using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Pet
{
    /// <summary>
    /// Chỉnh lại khớp chân + trọng số da chân của model 3D (24/12, Dat: "làm nét model và xương").
    /// Bộ gắn xương tự động (Tools/Blender/meshy_rig.py) đặt khuỷu / gối theo độ cao BỤNG nên khớp dồn hết xuống mắt cá:
    /// Cat_Teen có bắp chân trên dài 25 cm mà cẳng chân chỉ 5 cm. Chân vung như que cứng, bàn chân ăn cả 3 xương nên cong quặp lên.
    /// Ở đây đo lại từ lưới: cổ chân = ngay trên bàn chân (chỗ thon nhất phía trên bàn), khuỷu / gối ở giữa vai (hông) và cổ chân,
    /// khuỷu hơi ra sau, gối hơi ra trước, gót chân sau lùi về sau như mèo thật; rồi chia lại trọng số theo độ cao:
    /// bàn chân chỉ theo xương bàn (không còn mềm nhũn), 2 khớp trên chuyển mượt.
    /// Phần da nào thuộc chân nhiều hay ít (so với thân) giữ nguyên. Chạy lúc Unity nhập model (Editor/PetModelPostprocessor)
    /// và trong công cụ Tools/PetPreview. C# thuần, không phụ thuộc đơn vị đo (mọi cỡ tính theo chiều cao model).
    /// </summary>
    public static class LegRig
    {
        /// <summary>Khớp của 4 chân: chỉ số trong bảng xương của lưới (−1 = thiếu) + vị trí lúc nghỉ (Y lên, mặt nhìn +Z).</summary>
        public sealed class Leg
        {
            public bool Front;
            public int Upper = -1, Lower = -1, Hock = -1, Foot = -1;   // chân trước không có Hock
            public Vector3 UpperAt, LowerAt, HockAt, FootAt;

            public bool Complete => Upper >= 0 && Lower >= 0 && Foot >= 0 && (Front || Hock >= 0);
            internal bool Has(int b) => b >= 0 && (b == Upper || b == Lower || b == Hock || b == Foot);
        }

        /// <summary>Đỉnh thuộc hẳn về chân (đo tâm / bề dày của chân) khi tổng trọng số chân trên mức này.</summary>
        private const float Own = 0.6f;

        /// <summary>Số lát cắt ngang theo chiều cao để đo chân.</summary>
        private const int Slices = 44;

        /// <summary>
        /// Đo lại khớp của các chân (sửa LowerAt, HockAt, FootAt tại chỗ) và chia lại trọng số (`bones` / `weights`: 4 mỗi đỉnh).
        /// Trả số chân đã chỉnh; chân thiếu xương hoặc quá ít đỉnh để đo thì để nguyên.
        /// </summary>
        public static int Refit(IReadOnlyList<Vector3> pos, int[] bones, float[] weights, IReadOnlyList<Leg> legs)
        {
            int n = pos?.Count ?? 0, done = 0;
            if (n == 0 || legs == null || bones == null || weights == null || bones.Length < 4 * n || weights.Length < 4 * n) return 0;
            float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                lo = Math.Min(lo, pos[i].Y);
                hi = Math.Max(hi, pos[i].Y);
            }
            float height = hi - lo;
            if (height <= 1e-6f) return 0;
            foreach (Leg l in legs)
                if (l != null && l.Complete && Fit(pos, bones, weights, l, lo, height))
                {
                    Split(pos, bones, weights, l, height);
                    done++;
                }
            return done;
        }

        private struct Slice
        {
            public int N;
            public float X0, X1, Z0, Z1;
            public float X => 0.5f * (X0 + X1);
            public float Z => 0.5f * (Z0 + Z1);
            public float Deep => Z1 - Z0;
        }

        private static bool Fit(IReadOnlyList<Vector3> pos, int[] bones, float[] weights, Leg l, float lo, float height)
        {
            float top = l.UpperAt.Y - lo, legH = top;
            if (legH < 0.05f * height) return false;
            float span = 0.5f * height, step = span / Slices, half = 0.013f * height;
            var s = new Slice[Slices];
            for (int k = 0; k < Slices; k++) s[k] = new Slice { X0 = float.MaxValue, X1 = float.MinValue, Z0 = float.MaxValue, Z1 = float.MinValue };
            int own = 0;
            for (int v = 0; v < pos.Count; v++)
            {
                if (Share(bones, weights, v, l) < Own) continue;
                Vector3 p = pos[v];
                float y = p.Y - lo;
                own++;
                int a = Math.Max(0, (int)MathF.Ceiling((y - half) / step - 0.5f)), b = Math.Min(Slices - 1, (int)MathF.Floor((y + half) / step - 0.5f));
                for (int k = a; k <= b; k++)
                {
                    s[k].N++;
                    s[k].X0 = Math.Min(s[k].X0, p.X);
                    s[k].X1 = Math.Max(s[k].X1, p.X);
                    s[k].Z0 = Math.Min(s[k].Z0, p.Z);
                    s[k].Z1 = Math.Max(s[k].Z1, p.Z);
                }
            }
            if (own < 24) return false;
            Slice At(float y)
            {
                int k = Math.Max(0, Math.Min(Slices - 1, (int)(y / step)));
                for (int d = 0; d < Slices; d++)   // lát gần nhất có đủ đỉnh
                {
                    if (k - d >= 0 && s[k - d].N >= 5) return s[k - d];
                    if (k + d < Slices && s[k + d].N >= 5) return s[k + d];
                }
                return new Slice { X0 = l.UpperAt.X, X1 = l.UpperAt.X, Z0 = l.UpperAt.Z, Z1 = l.UpperAt.Z };
            }

            // cổ chân: phía trên bàn chân, chỗ bề sâu vừa thon lại
            float yMin = 0.05f * height, yMax = Math.Min(0.16f * height, 0.62f * legH);
            float paw = 0f, thin = float.MaxValue;
            for (float y = 0.008f * height; y < 0.05f * height; y += step) paw = Math.Max(paw, At(y).Deep);
            for (float y = yMin; y <= yMax; y += step) thin = Math.Min(thin, At(y).Deep);
            float wrist = yMin;
            if (thin < paw * 0.95f)
                for (float y = yMin; y <= yMax; y += step)
                    if (At(y).Deep <= thin + 0.3f * (paw - thin))
                    {
                        wrist = y;
                        break;
                    }
            wrist = Math.Max(0.045f * height, Math.Min(wrist, Math.Min(0.1f * height, 0.42f * legH)));

            Slice low = At(0.02f * height), w = At(wrist + 0.01f * height);
            if (l.Front)
            {
                float elbow = wrist + 0.52f * (top - wrist);
                Slice e = At(elbow);
                l.FootAt = new Vector3(w.X, lo + wrist, w.Z);
                // khuỷu nằm giữa vai và cổ chân, lùi ra sau 1 chút (gập ra sau)
                l.LowerAt = new Vector3(0.5f * (e.X + 0.5f * (l.UpperAt.X + w.X)), lo + elbow, 0.5f * (l.UpperAt.Z + w.Z) - 0.09f * (top - wrist));
                return true;
            }
            float hock = Math.Max(wrist, Math.Min(wrist + 0.03f * height, 0.45f * legH));
            Slice h = At(hock);
            float knee = hock + 0.5f * (top - hock);
            Slice g = At(knee);
            float back = Math.Max(h.Z0, low.Z0) + 0.3f * Math.Min(h.Deep, low.Deep);   // gót: phía sau, trong lòng chân
            l.HockAt = new Vector3(h.X, lo + hock, Math.Min(back, h.Z));
            l.LowerAt = new Vector3(0.5f * (g.X + 0.5f * (l.UpperAt.X + h.X)), lo + knee, 0.5f * (l.UpperAt.Z + l.HockAt.Z) + 0.24f * (top - hock));
            l.FootAt = new Vector3(low.X, lo + 0.03f * height, low.Z + 0.08f * low.Deep);   // khớp ngón: đạp đất thì chỉ ngón gập
            return true;
        }

        private static float Share(int[] bones, float[] weights, int v, Leg l)
        {
            float t = 0f;
            for (int k = 0; k < 4; k++)
                if (weights[4 * v + k] > 0f && l.Has(bones[4 * v + k])) t += weights[4 * v + k];
            return t;
        }

        /// <summary>Chia phần trọng số chân của từng đỉnh cho các đốt theo độ cao; phần của thân giữ nguyên.</summary>
        private static void Split(IReadOnlyList<Vector3> pos, int[] bones, float[] weights, Leg l, float height)
        {
            float lowTop = l.Front ? l.FootAt.Y : l.HockAt.Y;
            float mid = Math.Min(0.05f * height, 0.45f * Math.Max(1e-5f, l.UpperAt.Y - l.LowerAt.Y));   // khuỷu / gối: chuyển rộng cho khỏi gấp nếp
            float ankle = Math.Min(0.02f * height, 0.3f * Math.Max(1e-5f, l.LowerAt.Y - lowTop));
            float toe = 0.02f * height;
            var b = new int[8];
            var w = new float[8];
            for (int v = 0; v < pos.Count; v++)
            {
                float own = Share(bones, weights, v, l);
                if (own <= 1e-4f) continue;
                Vector3 p = pos[v];
                int c = 0;
                for (int k = 0; k < 4; k++)   // phần không thuộc chân này
                    if (weights[4 * v + k] > 0f && !l.Has(bones[4 * v + k]))
                    {
                        b[c] = bones[4 * v + k];
                        w[c++] = weights[4 * v + k];
                    }
                float up = MotionMath.Smooth(l.LowerAt.Y - mid, l.LowerAt.Y + mid, p.Y);
                float down = 1f - MotionMath.Smooth(lowTop - ankle, lowTop + ankle, p.Y);
                void Add(int bone, float x)
                {
                    if (x * own <= 1e-4f) return;
                    b[c] = bone;
                    w[c++] = x * own;
                }
                Add(l.Upper, up);
                Add(l.Lower, (1f - up) * (1f - down));
                if (l.Front) Add(l.Foot, (1f - up) * down);
                else
                {
                    float tip = MotionMath.Smooth(l.FootAt.Z - toe, l.FootAt.Z + toe, p.Z) * (1f - MotionMath.Smooth(l.FootAt.Y, l.FootAt.Y + 0.035f * height, p.Y));
                    Add(l.Hock, (1f - up) * down * (1f - tip));
                    Add(l.Foot, (1f - up) * down * tip);
                }
                Store(bones, weights, v, b, w, c);
            }
        }

        /// <summary>Giữ 4 trọng số lớn nhất, chuẩn hoá tổng = 1.</summary>
        private static void Store(int[] bones, float[] weights, int v, int[] b, float[] w, int c)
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
    }
}
