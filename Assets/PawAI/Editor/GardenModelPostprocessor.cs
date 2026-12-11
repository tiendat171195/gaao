using UnityEditor;

namespace PawAI.EditorTools
{
    /// <summary>
    /// Model vườn AI (mọi FBX/GLB trong .../Resources/Garden/Models/): bật Read/Write để code nướng trọng số gió
    /// vào UV3 (cây/hoa/cỏ đung đưa đúng — gốc đứng yên, ngọn lay). Không bật thì vẫn lay, chỉ kém mượt hơn.
    /// </summary>
    public sealed class GardenModelPostprocessor : AssetPostprocessor
    {
        public override uint GetVersion() => 1;

        private void OnPreprocessModel()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.Contains("/Resources/Garden/Models/")) return;
            var mi = (ModelImporter)assetImporter;
            mi.isReadable = true;
        }
    }
}
