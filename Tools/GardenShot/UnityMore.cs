using System.Collections.Generic;

// Phần Unity vườn cần mà giao diện không cần: khối chạm, nhóm chi tiết theo khoảng cách, gộp lưới tĩnh. Chỉ giữ số, không tính vật lý.
namespace UnityEngine
{
    public sealed class BoxCollider : Collider
    {
        public Vector3 center { get; set; }
        public Vector3 size { get; set; } = Vector3.one;
    }

    public sealed class SphereCollider : Collider
    {
        public Vector3 center { get; set; }
        public float radius { get; set; } = 0.5f;
    }

    public sealed class CapsuleCollider : Collider
    {
        public Vector3 center { get; set; }
        public float radius { get; set; } = 0.5f;
        public float height { get; set; } = 2f;
        public int direction { get; set; } = 1;
    }

    public sealed class MeshCollider : Collider { public Mesh sharedMesh { get; set; } public bool convex { get; set; } }

    public struct LOD
    {
        public float screenRelativeTransitionHeight;
        public Renderer[] renderers;
        public LOD(float h, Renderer[] r) { screenRelativeTransitionHeight = h; renderers = r; }
    }

    public sealed class LODGroup : Component
    {
        internal LOD[] Lods;
        public LODFadeMode fadeMode { get; set; }
        public Vector3 localReferencePoint { get; set; }
        public float size { get; set; } = 1f;
        public bool enabled { get; set; } = true;
        public bool animateCrossFading { get; set; }
        public void SetLODs(LOD[] l) => Lods = l;
        public LOD[] GetLODs() => Lods;
        public void RecalculateBounds() { }
    }

    public enum LODFadeMode { None, CrossFade, SpeedTree }

    public static class StaticBatchingUtility { public static void Combine(GameObject root) { } public static void Combine(GameObject[] all, GameObject root) { } }

    public static partial class Physics { public static void SyncTransforms() { } }
}
