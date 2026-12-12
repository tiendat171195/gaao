using System;
using System.IO;
using PawAI.Core.Fx;

namespace FxPreview
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            string dir = args.Length > 0 ? args[0] : "fx_preview";
            Directory.CreateDirectory(dir);
            Atlas(Path.Combine(dir, "fx_atlas.png"), 160);
            Console.WriteLine("ATLAS_OK " + dir);
            return 0;
        }

        /// <summary>Bảng 16 ô: xám = độ đậm, cam = vùng nóng (lõi trắng trong game).</summary>
        private static void Atlas(string path, int cell)
        {
            int w = cell * FxTextureMath.Columns, h = cell * FxTextureMath.Rows;
            Png.Write(path, w, h, (x, y) =>
            {
                int c = x / cell + (y / cell) * FxTextureMath.Columns;
                float u = ((x % cell) + 0.5f) / cell * 2f - 1f, v = 1f - ((y % cell) + 0.5f) / cell * 2f;
                float a = FxTextureMath.Mask(c, u, v, out float hot);
                float bg = ((x / 8 + y / 8) % 2 == 0) ? 0.03f : 0.05f;
                return (bg + a * (0.75f + 0.25f * hot), bg + a * (0.75f - 0.35f * hot), bg + a * (0.8f - 0.6f * hot));
            });
        }
    }
}
