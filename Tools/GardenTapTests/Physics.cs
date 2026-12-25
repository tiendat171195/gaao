using System;
using System.Collections.Generic;
using System.Linq;

// Dò tia thật (khối hộp + viên thuốc) trên bản Unity thu gọn: đủ để biết ngón tay trúng khối chạm nào trước.
namespace UnityEngine
{
    public struct RaycastHit
    {
        public Collider collider { get; internal set; }
        public Vector3 point { get; internal set; }
        public float distance { get; internal set; }
    }

    public struct Plane
    {
        private readonly Vector3 _n;
        private readonly float _d;
        public Plane(Vector3 normal, Vector3 point) { _n = normal; _d = -Vector3.Dot(normal, point); }

        public bool Raycast(Ray ray, out float t)
        {
            float v = Vector3.Dot(ray.direction, _n);
            t = Math.Abs(v) < 1e-6f ? 0f : -(Vector3.Dot(ray.origin, _n) + _d) / v;
            return t > 0f;
        }
    }

    public static partial class Physics
    {
        private static IEnumerable<RaycastHit> All(Ray ray, float max)
        {
            foreach (GameObject root in GameObject.Roots.Where(g => g.transform.parent is null).ToArray())
                foreach (Collider c in root.GetComponentsInChildren<Collider>(false))
                    if (c.enabled && Hit(c, ray, out float t) && t <= max) yield return new RaycastHit { collider = c, distance = t, point = ray.GetPoint(t) };
        }

        public static bool Raycast(Ray ray, out RaycastHit hit, float max)
        {
            hit = default;
            float best = float.MaxValue;
            foreach (RaycastHit h in All(ray, max))
                if (h.distance < best) { best = h.distance; hit = h; }
            return best < float.MaxValue;
        }

        public static int RaycastNonAlloc(Ray ray, RaycastHit[] results, float max)
        {
            int n = 0;
            foreach (RaycastHit h in All(ray, max))
                if (n < results.Length) results[n++] = h;
            return n;
        }

        private static bool Hit(Collider c, Ray ray, out float t)
        {
            Transform tr = c.transform;
            Vector3 o = tr.InverseTransformPoint(ray.origin), d = tr.InverseTransformPoint(ray.origin + ray.direction) - o;   // cùng tham số t với tia ngoài thế giới
            switch (c)
            {
                case BoxCollider b: return Box(o - b.center, d, b.size * 0.5f, out t);
                case CapsuleCollider cap: return Capsule(o - cap.center, d, cap, out t);
                case SphereCollider s: return Sphere(o - s.center, d, s.radius, out t);
                case MeshCollider _: t = 0f; return false;   // mặt đất: GardenCamera.GroundPoint tự dò theo độ cao địa hình
                default: return Box(o, d, Vector3.one * 0.5f, out t);   // khối dựng sẵn (Cube, Cylinder...) cỡ 1
            }
        }

        private static bool Box(Vector3 o, Vector3 d, Vector3 half, out float t)
        {
            float lo = 0f, hi = float.MaxValue;
            t = 0f;
            foreach ((float p, float v, float h) in new[] { (o.x, d.x, half.x), (o.y, d.y, half.y), (o.z, d.z, half.z) })
            {
                if (Math.Abs(v) < 1e-9f) { if (Math.Abs(p) > h) return false; continue; }
                float a = (-h - p) / v, b = (h - p) / v;
                lo = Math.Max(lo, Math.Min(a, b));
                hi = Math.Min(hi, Math.Max(a, b));
            }
            t = lo;
            return lo <= hi;
        }

        private static bool Sphere(Vector3 o, Vector3 d, float r, out float t)
        {
            float a = Vector3.Dot(d, d), b = Vector3.Dot(o, d), k = b * b - a * (Vector3.Dot(o, o) - r * r);
            t = 0f;
            if (k < 0f) return false;
            t = (-b - (float)Math.Sqrt(k)) / a;
            return t >= 0f;
        }

        private static bool Capsule(Vector3 o, Vector3 d, CapsuleCollider c, out float t)
        {
            Vector3 axis = c.direction == 0 ? Vector3.right : c.direction == 1 ? Vector3.up : Vector3.forward;
            float half = Math.Max(0f, c.height * 0.5f - c.radius);
            bool any = false;
            t = float.MaxValue;
            for (int i = 0; i <= 16; i++)   // chuỗi quả cầu dọc trục: sai số dưới 1 mm với thân bé
                if (Sphere(o - axis * (half * (i / 8f - 1f)), d, c.radius, out float s)) { any = true; t = Math.Min(t, s); }
            return any;
        }
    }
}
