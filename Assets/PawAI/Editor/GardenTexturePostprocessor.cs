using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PawAI.EditorTools
{
    /// <summary>
    /// Ảnh cảnh vườn (Resources/Garden/Textures): tự đặt kiểu nhập đúng cho từng ảnh, không phải chỉnh tay trong Inspector.
    ///  * Ground_*, SurfaceDetail, WaterNoise, Caustics, CloudShadow: lặp liền (Repeat).
    ///  * FoliageAtlas, FoliageWild và các ảnh có hình cắt (Cloud, ButterflyAtlas, DriftLeaf...): Clamp để mép ô không lem sang bên kia.
    ///  * SurfaceDetail / WaterNoise / Caustics / CloudShadow là SỐ LIỆU (độ cao, độ gợn), không phải màu → tắt sRGB, bật lên là vân sai độ đậm.
    /// Ảnh lá đã tô tràn màu ra ngoài mép sẵn (garden_leaves.py) và shader tự giữ độ dày tán lá ở xa nên không cần
    /// Alpha Is Transparency / Preserve Coverage.
    /// </summary>
    public sealed class GardenTexturePostprocessor : AssetPostprocessor
    {
        private static readonly string[] Data = { "SurfaceDetail", "WaterNoise", "Caustics", "CloudShadow" };

        public override uint GetVersion() => 2;

        private void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.Contains("/Resources/Garden/Textures/") || !(assetImporter is TextureImporter t)) return;
            string name = Path.GetFileNameWithoutExtension(path);
            bool data = Array.IndexOf(Data, name) >= 0, ground = name.StartsWith("Ground_", StringComparison.Ordinal);
            t.textureType = TextureImporterType.Default;
            t.sRGBTexture = !data;
            t.alphaSource = TextureImporterAlphaSource.FromInput;
            t.alphaIsTransparency = false;
            t.isReadable = false;
            t.mipmapEnabled = true;
            t.wrapMode = data || ground ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            t.filterMode = ground ? FilterMode.Trilinear : FilterMode.Bilinear;   // đất nhìn nghiêng: chuyển mức mip phải mượt, không ra vạch
            bool leaves = name.StartsWith("Foliage", StringComparison.Ordinal);   // FoliageAtlas (vườn), FoliageWild (đi dạo)
            t.anisoLevel = ground || leaves ? 2 : 1;
            t.maxTextureSize = 2048;
            TextureImporterFormat f = leaves ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6;
            foreach (string platform in new[] { "Android", "iPhone" })
                t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = platform, overridden = true, maxTextureSize = 2048, format = f });
        }
    }
}
