#!/usr/bin/env python3
"""Màu trung bình của 2 bảng ảnh lá (FoliageAtlas, FoliageWild) chia lưới 16 x 16 -> Assets/PawAI/Scripts/Garden/Scenery/LeafTints.cs.

Dùng khi C# thuần cần biết một thẻ lá trông màu gì mà không đọc được ảnh (ảnh soi bóng quanh ao: WaterMirror).
Chạy lại sau mỗi lần nung lại bảng ảnh lá:  python3 Tools/Blender/leaf_tints.py
Mỗi ô: RGB trung bình theo ánh sáng tuyến tính, có trọng số theo độ đục, cất dạng sRGB; A = phần ô có lá.
"""
import base64, os
import numpy as np
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
TEX = os.path.join(ROOT, "Assets/PawAI/Resources/Garden/Textures")
OUT = os.path.join(ROOT, "Assets/PawAI/Scripts/Garden/Scenery/LeafTints.cs")
N = 16


def grid(name):
    a = np.asarray(Image.open(os.path.join(TEX, name + ".png")).convert("RGBA"), dtype=np.float64) / 255.0
    rgb = np.where(a[..., :3] <= 0.04045, a[..., :3] / 12.92, ((a[..., :3] + 0.055) / 1.055) ** 2.4)
    alpha = a[..., 3:4]
    s = a.shape[0] // N
    out = bytearray()
    for row in range(N):              # hàng 0 = đáy ảnh (v = 0) như Unity
        y = a.shape[0] - (row + 1) * s
        for col in range(N):
            c, w = rgb[y:y + s, col * s:(col + 1) * s], alpha[y:y + s, col * s:(col + 1) * s]
            total = w.sum()
            m = (c * w).sum((0, 1)) / total if total > 1e-3 else np.zeros(3)
            m = np.where(m <= 0.0031308, m * 12.92, 1.055 * np.maximum(m, 1e-9) ** (1 / 2.4) - 0.055)
            out += bytes(int(round(float(v) * 255)) for v in m) + bytes([int(round(float((w > 0.45).mean()) * 255))])
    return base64.b64encode(bytes(out)).decode()


def text(b, pad):
    return ("\n" + pad).join('"' + b[i:i + 150] + '"' + ("" if i + 150 >= len(b) else " +") for i in range(0, len(b), 150))


def main():
    pad = " " * 12
    s = """using System;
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
            %s;

        private const string WildData =
            %s;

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
""" % (text(grid("FoliageAtlas"), pad), text(grid("FoliageWild"), pad))
    open(OUT, "w", encoding="utf-8").write(s)
    print("ghi", os.path.relpath(OUT, ROOT))


if __name__ == "__main__":
    main()
