using UnityEditor;
using UnityEngine;

namespace PawAI.EditorTools
{
    /// <summary>
    /// Tranh bản đồ săn quái (Resources/UI/Maps, Tools/Icons/hunt_maps.py dựng): giữ nguyên cỡ 1024 × 1320 (không ép về lũy thừa 2, đường trong tranh phải khớp nút màn),
    /// không mip vì luôn hiện gần đúng cỡ, nén ASTC để mỗi tranh chỉ chiếm khoảng 0,6 MB.
    /// </summary>
    public sealed class HuntMapPostprocessor : AssetPostprocessor
    {
        public override uint GetVersion() => 1;

        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/UI/Maps/") || !(assetImporter is TextureImporter t)) return;
            t.textureType = TextureImporterType.Default;
            t.sRGBTexture = true;
            t.alphaIsTransparency = assetPath.EndsWith(".png");
            t.npotScale = TextureImporterNPOTScale.None;
            t.mipmapEnabled = false;
            t.isReadable = false;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            t.maxTextureSize = 2048;
            foreach (string platform in new[] { "Android", "iPhone" })
                t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = platform, overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.ASTC_6x6 });
        }
    }
}
