using System;
using System.Numerics;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Màu trung bình của 2 bảng ảnh lá, lưới 16 × 16 ô (hàng 0 = v 0). Tệp do Tools/Blender/leaf_tints.py sinh ra từ ảnh: nung lại ảnh lá thì chạy lại, không sửa tay.
    /// Trả màu tuyến tính × 2 (đúng phép nhân trong PawAI/Foliage) và phần ô có lá ở W.
    /// </summary>
    public static class LeafTints
    {
        public const int Grid = 16;

        private const string FoliageData =
            "Q2QqHkRiKINAXidHAAAAAEFiJgBFZShUO1gjEkVnKQXVrrYTz56oRtGdqIPQoaoWQV44AjlOMFM6TTFBAAAAAD1bJWU8WCX1PVsl5ktsK0tUdzFOS2kp7UloKt5PcC2R0p+pls+hqbrNmqS806ewUD" +
            "hRMi43TS+iN00vpDdQMStCZStFPlsl9D1aJOg5WSW4SmcoakprK/NLairTTnAtW9KbqFTMmqTAy5qjzs6dp3o6VDQJNk0vkThOMJc4VDQKP10jLD5YImNGZipzO1olAFF0MRFIaSlPUnUxHQAAAADR" +
            "nKgi0qGrdsmZoo3WpbEJAAAAADZOMEg1TC9UAAAAAHaORx9+lkxDhJhMI4ugTypTYEgXrrCpbaqspm2XnY8IV305OV1+O0ODmFIBhZtTCixIIwBTZDZijWZkPQAAAAB8k0o4epFJaniORj98kkpDrq" +
            "+pbrm7tP+/wbr/pqihcFmBO2lbgTx7W4Y6WWCJPVyQe3Z8mnd1zaFtccWkd3ZifZJIQoGXTYaGl0lvfZNKQLCyrGu7vbb+vb64/7a4smZagzxSXYM8ZVqHOW1ahTlzWF8+SLN7gvefgX3XcGVYXoia" +
            "STaDk0dvfJBFbIWeUzijpJ8DsrOtb52gmHNjclIWXog+IWGIPylfjT4sX48+KyE9HgM2XDAtO1cqSTNNIhRih01jYohNY056UmNOeVJjRF4qEjdTKFwoPx1pMkofC1BtLw9abjDHWWwxjEJZJQFofj" +
            "sbWmgxw1hnML5Xai8WY4lO32OJTuVPe1PmT3pT3y5HIG06WCrrMUsi/zxVJUVYcTEkU2ctwlxvM5xWcTAaVWwwX15qNYRgbTWlUWQsMGSKT6pki0+/UH1UwVB8U6k5UyVwM0wj5S9KJN44UiZTXXg1" +
            "PF1sMXdXWyuQWHIxH3Z9RiGUjV4oiYZWY3d7Sixmi1AxZItOUlF+VVRQfFMvAAAAAENdKDUqQSBrAAAAAFxiLRNnbTQsWW4xKlI+IACpmm8KqZpuFqqbbiSrm3AJAAAAAMCLl3K5fo2LN1goBGV8Xw" +
            "VWZ0rKV2ZH1FBhRhDcpriNzoKgjrdchI7l0dWR2La0E8yvqhamfz0in4Y/JLWBi4K1iJD2q3eA341mZU9rcHYIY3JSV2NxT2JWZUgL4NzTe+Dc02rh3dSG4t7UWMuqnxvaub4Tn3g6E5x4OS+5h5Je" +
            "uH2L5r+IleyygoqJZ1uPKWNdg35iYHtwZVyKLVhsvnZ0gMZil3y9cKyayWxiiVa0YYhVtV+BQKBhgkChwHmNE5Rzcki8go+KuXGFHm9llANoXJElZViPPWhejhDdsTdq3bE3aclAK27YfzKBY4pXtW" +
            "GIVbZjhUG1Y4VBtg==";

        private const string WildData =
            "bo9FA05qMm9aeTpGXnw7Ddh1LwCxTyM1q1cjN7JFHgSHi1sKZ2RCq2pnRbNmdEgRUmY1AXF0Q5ttc0PVZXM/DVFsMmRLZC+uTGYvqlh1ODytTSFDuFwpnqxEIMulOx8njnljIZNnat2NXmPPhnteLn" +
            "yDSyNvckOyd3lPq217RU5Zdjg3R2EsvkpjLrFOaTFYpFkkPMFxLrS/ay2jnT4hRbZvhF+tboDfp2V427h4i0ual30spZ6KvqqikcuUkXUwV3U5BFd0OCtLZjBMAAAAAAAAAACwYyhQskQgN6U6IQK/" +
            "eY4Uv3aNLrhyh4rJhpwWwLinELeunlOwqJY8sKmNAmSAPAFWcDRtWHM2XGeDRABLbTMgTm80uU9uN7ddgD47R2QwC0NbK+s/VSjURGEuDX9qpQqUg7EYkoCwIKiZwgKpZHxMWG08jl1zRHVZczYCdG" +
            "ioAG1UctBlVmvndm6DF4h6L5FVYir4TFwp/2BpLUmZh7YukH+uVY59qnGPfq03wp6oULePmc7HpK3JtoOQW3ptpB2Fb5qNh2WPfp6JtRbDiB5Ji3gru4dvJeS+hyCgmouzppOCr6OJeaPVkoKvqdyx" +
            "vUDJqbFExJymScKFmVadlMEFnJy+CbCSqhmglMAFAAAAAMqNHnfOkB5x4qcmAKSWt9+LhJvfj4Wi8ZaIrs+PloERVG5EtFZrSJ1hdlM0mWU6D5ZkOkmYaT8/jFozEGGJPy5ehz0XW4Q9IFiCOgtUbj" +
            "BWUGQtuVJlLNhmdzUyU2pFhVNtQsNeclDdR2c1lpFiOkaMXjezjmA5r5NkPE5kiUE/XYM5MGOIPXpiiUE3i5R+ZGBwPoJcbEyzkHxQZURkMa9dck/lTWg+4FxuTp+RYjpIkWM6popdOKmUZDs9XYI8" +
            "bmCHPYNcgjuMXoM8bLyhm0urmZWMurOhiIyTnlJGZzMqVGlHn1NsRYxIaTIbvIhTBpRmPUWUZDtBlGQ7Cl+FPXRZfzuwV3s2mmeNQowAAAAAy4yKDo2NsyXa1coPVnRBalpxPMJXbjq2VHA+GGWJRB" +
            "1KbjfITXM4wU52OTk/Yy2qSmkx7VBuMvBIajCDtlcoJrpfKCtadyycWHQqoMFUME2UZTVXhWo3Qp9VNBlrgHg2SGkzoElrNKZLcEtBnoswFZqHNp2vlUFyu6FeYrFhLC+3ZCo1V3QqnFp3K5q7QzJR" +
            "vVIt07dRL4XCSi1geHOQRFZtVYtgcWySb3abYr2hYmq3nFQyzKcyRMupVESCnFZBf5lURbGdzxewnM4YyEMxHMZCNBfIXjhCz3I7PIpwvxB8dqhoenCpUm2XUQAAAAAAzqkwB9mwMgrXrS8LfZlOPY" +
            "+kbDmum80VtaPRGA==";

        private static readonly Vector4[] Foliage = Read(FoliageData), Wild = Read(WildData);

        /// <summary>Màu (tuyến tính, đã × 2) + phần có lá (W) của chỗ `uv` trên bảng ảnh.</summary>
        public static Vector4 At(SceneryMat atlas, Vector2 uv)
        {
            int x = Math.Max(0, Math.Min(Grid - 1, (int)(uv.X * Grid))), y = Math.Max(0, Math.Min(Grid - 1, (int)(uv.Y * Grid)));
            return (atlas == SceneryMat.Wild ? Wild : Foliage)[y * Grid + x];
        }

        private static Vector4[] Read(string text)
        {
            byte[] b = Convert.FromBase64String(text);
            var o = new Vector4[b.Length / 4];
            for (int i = 0; i < o.Length; i++) o[i] = new Vector4(Lin(b[i * 4]) * 2f, Lin(b[i * 4 + 1]) * 2f, Lin(b[i * 4 + 2]) * 2f, b[i * 4 + 3] / 255f);
            return o;
        }

        private static float Lin(byte v)
        {
            float c = v / 255f;
            return c <= 0.04045f ? c / 12.92f : (float)Math.Pow((c + 0.055f) / 1.055f, 2.4);
        }
    }
}
