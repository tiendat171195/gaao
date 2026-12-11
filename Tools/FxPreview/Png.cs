using System;
using System.IO;
using System.IO.Compression;

namespace FxPreview
{
    /// <summary>Ghi PNG RGB 8 bit (không cần thư viện ảnh).</summary>
    public static class Png
    {
        public static void Write(string path, int w, int h, Func<int, int, (float r, float g, float b)> px)
        {
            var raw = new byte[(w * 3 + 1) * h];
            int i = 0;
            for (int y = 0; y < h; y++)
            {
                raw[i++] = 0;
                for (int x = 0; x < w; x++)
                {
                    var (r, g, b) = px(x, y);
                    raw[i++] = B(r);
                    raw[i++] = B(g);
                    raw[i++] = B(b);
                }
            }
            using var fs = File.Create(path);
            fs.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            var hdr = new byte[13];
            Be(hdr, 0, w);
            Be(hdr, 4, h);
            hdr[8] = 8;
            hdr[9] = 2;
            Chunk(fs, "IHDR", hdr);
            using (var ms = new MemoryStream())
            {
                using (var z = new ZLibStream(ms, CompressionLevel.Optimal, true)) z.Write(raw);
                Chunk(fs, "IDAT", ms.ToArray());
            }
            Chunk(fs, "IEND", Array.Empty<byte>());
        }

        private static byte B(float v) => (byte)Math.Clamp((int)MathF.Round(MathF.Pow(Math.Clamp(v, 0f, 1f), 1f / 2.2f) * 255f), 0, 255);

        private static void Be(byte[] a, int o, int v)
        {
            a[o] = (byte)(v >> 24);
            a[o + 1] = (byte)(v >> 16);
            a[o + 2] = (byte)(v >> 8);
            a[o + 3] = (byte)v;
        }

        private static void Chunk(Stream s, string type, byte[] data)
        {
            var len = new byte[4];
            Be(len, 0, data.Length);
            s.Write(len);
            var td = new byte[4 + data.Length];
            for (int k = 0; k < 4; k++) td[k] = (byte)type[k];
            Array.Copy(data, 0, td, 4, data.Length);
            s.Write(td);
            var crc = new byte[4];
            Be(crc, 0, (int)Crc(td));
            s.Write(crc);
        }

        private static uint[] _table;

        private static uint Crc(byte[] d)
        {
            if (_table == null)
            {
                _table = new uint[256];
                for (uint n = 0; n < 256; n++)
                {
                    uint c = n;
                    for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                    _table[n] = c;
                }
            }
            uint crc = 0xFFFFFFFFu;
            foreach (byte b in d) crc = _table[(crc ^ b) & 0xFF] ^ (crc >> 8);
            return crc ^ 0xFFFFFFFFu;
        }
    }
}
