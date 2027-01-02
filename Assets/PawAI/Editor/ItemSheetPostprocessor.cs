using UnityEditor;
using UnityEngine;

namespace PawAI.EditorTools
{
    /// <summary>Ảnh xoay của vật phẩm (Resources/UI/Items, Tools/Icons/item_sheets.py dựng): giữ nguyên 880 × 880 (ô nào cũng phải đúng chỗ), không mip, nén ASTC: mỗi món khoảng 0,35 MB.</summary>
    public sealed class ItemSheetPostprocessor : AssetPostprocessor
    {
        public override uint GetVersion() => 1;

        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/UI/Items/") || !(assetImporter is TextureImporter t)) return;
            t.textureType = TextureImporterType.Default;
            t.sRGBTexture = true;
            t.alphaIsTransparency = true;
            t.npotScale = TextureImporterNPOTScale.None;
            t.mipmapEnabled = false;
            t.isReadable = false;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            t.maxTextureSize = 1024;
            foreach (string platform in new[] { "Android", "iPhone" })
                t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = platform, overridden = true, maxTextureSize = 1024, format = TextureImporterFormat.ASTC_6x6 });
        }
    }
}
