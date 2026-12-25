using System;

namespace PawAI.Garden
{
    /// <summary>
    /// Thu nhỏ ảnh RGB24 thô (C# thuần, chạy ở luồng phụ được): lấy trung bình các điểm nằm trong từng ô, không răng cưa. Làm trên byte sRGB như lúc hiện trên màn nên màu không lệch.
    /// </summary>
    public static class PixelShrink
    {
        /// <summary>Cỡ vừa khung: cạnh ngắn tối đa `shortSide`, cạnh dài tối đa `longSide`, giữ tỉ lệ, không phóng to.</summary>
        public static void Fit(int w, int h, int shortSide, int longSide, out int outW, out int outH)
        {
            w = Math.Max(1, w);
            h = Math.Max(1, h);
            double k = Math.Min(1.0, Math.Min((double)shortSide / Math.Min(w, h), (double)longSide / Math.Max(w, h)));
            outW = Math.Max(1, (int)Math.Round(w * k));
            outH = Math.Max(1, (int)Math.Round(h * k));
        }

        public static byte[] Rgb(byte[] src, int w, int h, int outW, int outH)
        {
            if (src == null || src.Length < w * h * 3) throw new ArgumentException("thiếu điểm ảnh", nameof(src));
            if (outW == w && outH == h) return src;
            // 2 lượt (ngang rồi dọc), trọng số nguyên 8 bit
            int[][] cols = Weights(w, outW, out int[] x0), rows = Weights(h, outH, out int[] y0);
            var mid = new int[outW * 3 * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < outW; x++)
                {
                    int r = 0, g = 0, b = 0, at = (y * w + x0[x]) * 3;
                    foreach (int k in cols[x])
                    {
                        r += src[at++] * k;
                        g += src[at++] * k;
                        b += src[at++] * k;
                    }
                    int to = (y * outW + x) * 3;
                    mid[to] = r;
                    mid[to + 1] = g;
                    mid[to + 2] = b;
                }
            var dst = new byte[outW * outH * 3];
            int line = outW * 3;
            for (int y = 0; y < outH; y++)
            {
                int[] ks = rows[y];
                for (int x = 0; x < line; x++)
                {
                    int sum = 0, at = y0[y] * line + x;
                    foreach (int k in ks)
                    {
                        sum += (mid[at] >> 4) * k;
                        at += line;
                    }
                    dst[y * line + x] = (byte)Math.Min(255, (sum + (1 << 11)) >> 12);
                }
            }
            return dst;
        }

        /// <summary>Mỗi điểm ra gộp các điểm vào nào, trọng số cộng lại đúng 256.</summary>
        private static int[][] Weights(int n, int m, out int[] first)
        {
            var all = new int[m][];
            first = new int[m];
            double step = (double)n / m;
            for (int i = 0; i < m; i++)
            {
                double a = i * step, b = a + step;
                int from = (int)a, to = Math.Min(n, Math.Max(from + 1, (int)Math.Ceiling(b - 1e-9)));
                var k = new int[to - from];
                int sum = 0, big = 0;
                for (int j = from; j < to; j++)
                {
                    k[j - from] = (int)Math.Round((Math.Min(b, j + 1) - Math.Max(a, j)) / step * 256.0);
                    sum += k[j - from];
                    if (k[j - from] > k[big]) big = j - from;
                }
                k[big] += 256 - sum;
                all[i] = k;
                first[i] = from;
            }
            return all;
        }
    }
}
