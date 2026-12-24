using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PawAI.EditorTools
{
    /// <summary>
    /// Ảnh vùng lông của thú (Resources/ModelTextures/*_Coat, *_Mark — Tools/Blender/coat_masks.py): là SỐ LIỆU 4 kênh, không phải màu → tắt sRGB,
    /// giữ alpha làm số (không phải độ trong suốt), kẹp mép, có mip. _Coat nén ASTC 5x5 (sợi lông còn nét), _Mark 6x6: ≈ 1,5 MB mỗi model.
    /// </summary>
    public sealed class CoatTexturePostprocessor : AssetPostprocessor
    {
        public override uint GetVersion() => 1;

        private void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/'), name = Path.GetFileNameWithoutExtension(path);
            if (!path.Contains("/Resources/ModelTextures/") || !(assetImporter is TextureImporter t)) return;
            if (!name.EndsWith("_Coat", StringComparison.Ordinal) && !name.EndsWith("_Mark", StringComparison.Ordinal)) return;
            t.textureType = TextureImporterType.Default;
            t.sRGBTexture = false;
            t.alphaSource = TextureImporterAlphaSource.FromInput;
            t.alphaIsTransparency = false;
            t.isReadable = false;
            t.mipmapEnabled = true;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            t.anisoLevel = 2;
            t.maxTextureSize = 1024;
            foreach (string platform in new[] { "Android", "iPhone" })
                t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = platform, overridden = true, maxTextureSize = 1024, format = name.EndsWith("_Coat", StringComparison.Ordinal) ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6 });
        }
    }
}
