using System;
using System.Collections.Generic;
using System.Linq;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.View;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace GardenShot
{
    /// <summary>
    /// Chạm thử chỗ cho ăn + luống rau (25/12): bắn tia thật từ máy quay của game qua mọi collider đang có trong vườn đã dựng, vật gần nhất ăn chạm,
    /// rồi suy ra đích như GardenInputRouter.Pick. Nhìn đúng mà vật khác chắn thì ở đây lòi ra.
    ///   dotnet run -c Release --project Tools/GardenShot -- &lt;thư mục model&gt; &lt;thư mục ra&gt; tap@10 -tap
    /// </summary>
    public static class TapCheck
    {
        private sealed class Hit { public float T; public Collider C; }

        public static int Run(Camera cam, GardenLayout layout, FarmView farm)
        {
            Collider[] all = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c.gameObject.activeInHierarchy).ToArray();
            Console.WriteLine("collider trong vườn: " + all.Length + " (" + string.Join(", ", all.GroupBy(c => c.GetType().Name).Select(g => g.Key + " " + g.Count())) + ")");
            Vector3 tray = GardenBuilder.TrayFloor.Value, basket = layout.FarmBasket.ToGarden();
            var want = new List<(string name, Vector3 at, string target)>();
            for (int i = 0; i < 9; i++)
            {
                float a = i * Mathf.PI / 4f, r = i == 8 ? 0f : 0.5f;
                want.Add(("khay " + i, tray + new Vector3(Mathf.Cos(a) * r, 0.05f, Mathf.Sin(a) * r), "ăn"));
            }
            foreach (float y in new[] { 0.1f, 0.3f, 0.5f })
                foreach (float x in new[] { -0.22f, 0f, 0.22f }) want.Add(("giỏ " + x + " cao " + y, basket + new Vector3(x, y, -0.05f), "ăn"));
            for (int i = 0; i < farm.RowCount; i++)
                for (int k = 0; k < 6; k++)
                    foreach (float y in new[] { 0f, 0.15f, 0.3f }) want.Add(("luống " + (i + 1) + " cây " + k + " cao " + y, farm.RowPoint(i, (k + 0.5f) / 6f) + Vector3.up * (0.14f + y), "luống " + i));
            // máy quay theo bé: bé ở giữa vườn, trước khay, cạnh luống, bãi cỏ; góc mặc định + góc người chơi hay chỉnh
            var pets = new[] { new NVec2(-2.5f, 0f), layout.Get(ZoneType.FoodHut).UsePoint, new NVec2(-4f, 4.8f), new NVec2(-3f, 1.5f) };
            var views = new[] { (0f, 50f, 12.5f), (0f, 40f, 9f), (25f, 50f, 12.5f), (-25f, 50f, 12.5f) };
            int bad = 0, n = 0;
            foreach (NVec2 p in pets)
                foreach ((float yaw, float pitch, float dist) in views)
                {
                    Quaternion q = Quaternion.Euler(pitch, yaw, 0f);
                    Vector3 eye = p.ToGarden() + Vector3.up * 0.5f - q * Vector3.forward * dist;
                    foreach ((string name, Vector3 at, string target) in want)
                    {
                        n++;
                        string got = Pick(all, farm, eye, (at - eye).normalized, out string by);
                        if (got == target) continue;
                        bad++;
                        if (bad <= 25) Console.WriteLine("TRƯỢT " + name + " (bé ở " + p.X + ", " + p.Y + ", xoay " + yaw + ", nghiêng " + pitch + "): trúng " + got + " · " + by);
                    }
                }
            Console.WriteLine("chạm thử " + n + " điểm, trượt " + bad);
            return bad;
        }

        private static string Pick(Collider[] all, FarmView farm, Vector3 eye, Vector3 dir, out string by)
        {
            float ground = Ground(eye, dir, out Vector3 g);
            Hit best = null;
            foreach (Collider c in all)
            {
                float t = Cast(c, eye, dir);
                if (t > 0f && (best == null || t < best.T)) best = new Hit { T = t, C = c };
            }
            by = best != null ? best.C.name : "đất";
            if (best != null && best.T < ground)
            {
                for (Transform t = best.C.transform; t != null; t = t.parent)
                {
                    if (t.GetComponent<FoodSourceView>() != null) return "ăn";
                    if (t.GetComponent<ShopStallView>() != null || t.GetComponent<MailboxView>() != null || t.GetComponent<ArenaGateView>() != null || t.GetComponent<AdventureSignView>() != null ||
                        t.GetComponent<TreasureSpotView>() != null || t.GetComponent<TapHandle>() != null || t.GetComponent<TrainingDummyView>() != null) return t.name;
                }
            }
            FarmHandle h = farm.PlotAt(g);
            return h != null ? "luống " + h.Plot : "đất";
        }

        private static float Ground(Vector3 eye, Vector3 dir, out Vector3 at)
        {
            float prev = 0f;
            for (float t = 0.4f; t < 140f; t += 0.4f)
            {
                Vector3 p = eye + dir * t;
                if (p.y > GardenGround.Height(p.x, p.z)) { prev = t; continue; }
                float lo = prev, hi = t;
                for (int i = 0; i < 16; i++)
                {
                    float mid = (lo + hi) * 0.5f;
                    Vector3 q = eye + dir * mid;
                    if (q.y > GardenGround.Height(q.x, q.z)) lo = mid; else hi = mid;
                }
                at = eye + dir * hi;
                return hi;
            }
            at = eye;
            return float.PositiveInfinity;
        }

        /// <summary>Khoảng cách tới collider theo tia, -1 = trượt. Lưới (nền đất, mặt cầu) bỏ qua: đất tính bằng địa hình ở trên.</summary>
        private static float Cast(Collider c, Vector3 eye, Vector3 dir)
        {
            Transform t = c.transform;
            Vector3 o = t.InverseTransformPoint(eye), d = t.InverseTransformPoint(eye + dir) - o;   // cùng tham số t với tia thật
            switch (c)
            {
                case BoxCollider b: return Box(o - b.center, d, b.size * 0.5f);
                case SphereCollider s:
                {
                    Vector3 sc = t.lossyScale;
                    Vector3 w = eye - t.TransformPoint(s.center);
                    return Ball(w, dir, s.radius * Mathf.Max(Mathf.Abs(sc.x), Mathf.Max(Mathf.Abs(sc.y), Mathf.Abs(sc.z))));
                }
                case CapsuleCollider k: return Box(o - k.center, d, new Vector3(k.radius, k.height * 0.5f, k.radius));
                default: return -1f;
            }
        }

        private static float Ball(Vector3 w, Vector3 d, float r)
        {
            float b = Vector3.Dot(w, d), c = w.sqrMagnitude - r * r, q = b * b - c;
            return q < 0f ? -1f : -b - Mathf.Sqrt(q);
        }

        private static float Box(Vector3 o, Vector3 d, Vector3 h)
        {
            float a = float.NegativeInfinity, b = float.PositiveInfinity;
            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(d[i]) < 1e-9f) { if (Mathf.Abs(o[i]) > h[i]) return -1f; continue; }
                float u = (-h[i] - o[i]) / d[i], v = (h[i] - o[i]) / d[i];
                a = Mathf.Max(a, Mathf.Min(u, v));
                b = Mathf.Min(b, Mathf.Max(u, v));
            }
            return a > b ? -1f : a;
        }
    }
}
