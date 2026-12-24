using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Pet.MotionMath;

namespace PawAI.Pet
{
    /// <summary>
    /// 1 vật cứng quanh bé (toạ độ thế giới): hộp xoay, cầu, hoặc trụ đứng. Bộ chuyển động đẩy đầu / thân / đuôi / bàn chân ra khỏi đây
    /// nên hình bé không đi xuyên tủ, ghế, cột, thân cây (24/12, Dat: "không đi xuyên vật thể cứng"). C# thuần.
    /// </summary>
    public struct Solid
    {
        public enum Kind { Box, Sphere, Cylinder }

        public Kind Shape;
        public Vector3 Center;

        /// <summary>Hộp: nửa cạnh. Cầu: X = bán kính. Trụ đứng: X = bán kính, Y = nửa chiều cao.</summary>
        public Vector3 Half;
        public Quaternion Rot;

        public static Solid Box(Vector3 center, Vector3 half, Quaternion rot) => new Solid { Shape = Kind.Box, Center = center, Half = half, Rot = rot };
        public static Solid Ball(Vector3 center, float r) => new Solid { Shape = Kind.Sphere, Center = center, Half = new Vector3(r), Rot = Quaternion.Identity };
        public static Solid Post(Vector3 center, float r, float halfHeight) => new Solid { Shape = Kind.Cylinder, Center = center, Half = new Vector3(r, halfHeight, r), Rot = Quaternion.Identity };

        /// <summary>Mặt trên cao nhất (y thế giới).</summary>
        public float Top
        {
            get
            {
                if (Shape != Kind.Box) return Center.Y + Half.Y;
                Vector3 x = Rotate(Rot, Vector3.UnitX), y = Rotate(Rot, Vector3.UnitY), z = Rotate(Rot, Vector3.UnitZ);
                return Center.Y + Math.Abs(x.Y) * Half.X + Math.Abs(y.Y) * Half.Y + Math.Abs(z.Y) * Half.Z;
            }
        }

        /// <summary>Đẩy hình cầu (p, r) ra khỏi vật theo phương NGANG (bé không bị hất lên trời). false = không chạm.</summary>
        public bool PushFlat(Vector3 p, float r, out Vector3 push)
        {
            push = Vector3.Zero;
            switch (Shape)
            {
                case Kind.Sphere:
                case Kind.Cylinder:
                {
                    float rad = Half.X;
                    if (Shape == Kind.Cylinder)
                    {
                        if (Math.Abs(p.Y - Center.Y) > Half.Y + r * 0.7f) return false;
                    }
                    else
                    {
                        float dy = Math.Abs(p.Y - Center.Y);
                        if (dy >= rad + r) return false;
                        rad = MathF.Sqrt(Math.Max(0f, (rad + r) * (rad + r) - dy * dy)) - r;   // lát cắt ở độ cao này
                    }
                    var d = new Vector2(p.X - Center.X, p.Z - Center.Z);
                    float l = d.Length(), need = rad + r - l;
                    if (need <= 0f) return false;
                    d = l > 1e-4f ? d / l : new Vector2(0f, -1f);
                    push = new Vector3(d.X * need, 0f, d.Y * need);
                    return true;
                }
                default:
                {
                    Vector3 q = Rotate(Inv(Rot), p - Center);
                    Vector3 c = Vector3.Clamp(q, -Half, Half);
                    Vector3 off = q - c;
                    float l = off.Length();
                    Vector3 x = Rotate(Rot, Vector3.UnitX), z = Rotate(Rot, Vector3.UnitZ);
                    if (l > 1e-5f)
                    {
                        if (l >= r) return false;
                        Vector3 n = Rotate(Rot, off / l);
                        if (Math.Abs(n.Y) > 0.8f) return false;   // chạm mặt trên / mặt dưới: không đẩy ngang
                        var f = new Vector3(n.X, 0f, n.Z);
                        push = Vector3.Normalize(f) * ((r - l) / Math.Max(0.35f, f.Length()));
                        return true;
                    }
                    // tâm nằm trong hộp: ra theo mặt bên gần nhất
                    float dx = Half.X - Math.Abs(q.X), dz = Half.Z - Math.Abs(q.Z);
                    var fx = new Vector3(x.X, 0f, x.Z);
                    var fz = new Vector3(z.X, 0f, z.Z);
                    push = dx < dz ? fx * (Sign(q.X) * (dx + r)) : fz * (Sign(q.Z) * (dz + r));
                    return true;
                }
            }
        }

        /// <summary>Đẩy hình cầu ra theo phương ngắn nhất bất kỳ (đuôi vắt được lên mặt ghế).</summary>
        public bool Push(Vector3 p, float r, out Vector3 push)
        {
            push = Vector3.Zero;
            if (Shape == Kind.Sphere)
            {
                Vector3 d = p - Center;
                float l = d.Length(), need = Half.X + r - l;
                if (need <= 0f) return false;
                push = (l > 1e-4f ? d / l : Vector3.UnitY) * need;
                return true;
            }
            if (Shape == Kind.Cylinder)
            {
                float up = Center.Y + Half.Y + r - p.Y;
                if (up <= 0f || p.Y + r < Center.Y - Half.Y || !PushFlat(p, r, out push)) return false;
                if (up < push.Length()) push = new Vector3(0f, up, 0f);
                return true;
            }
            Vector3 q = Rotate(Inv(Rot), p - Center);
            Vector3 c = Vector3.Clamp(q, -Half, Half);
            Vector3 off = q - c;
            float m = off.Length();
            if (m > 1e-5f)
            {
                if (m >= r) return false;
                push = Rotate(Rot, off / m) * (r - m);
                return true;
            }
            float ax = Half.X - Math.Abs(q.X), ay = Half.Y - q.Y, az = Half.Z - Math.Abs(q.Z);   // không đẩy xuống dưới
            Vector3 n;
            if (ay <= ax && ay <= az) n = new Vector3(0f, ay + r, 0f);
            else n = ax < az ? new Vector3(Sign(q.X) * (ax + r), 0f, 0f) : new Vector3(0f, 0f, Sign(q.Z) * (az + r));
            push = Rotate(Rot, n);
            return true;
        }

        private static float Sign(float x) => x < 0f ? -1f : 1f;
    }

    /// <summary>
    /// Vật cứng của cảnh không có collider (sân săn, sân đấu, đường đi dạo...): cảnh đăng ký lúc dựng, gỡ lúc đóng.
    /// Vườn không cần: avatar tự hỏi collider quanh bé.
    /// </summary>
    public static class MotionSolids
    {
        private static readonly List<Solid> World = new List<Solid>();

        public static int Count => World.Count;

        /// <summary>Tạm không tránh vật nào: bé đang đứng TRÊN món đồ do cảnh tự đặt chỗ (ván xích đu...), không thì bị đẩy rơi khỏi đó.</summary>
        public static bool Quiet;

        public static void Set(IEnumerable<Solid> solids)
        {
            World.Clear();
            Quiet = false;
            if (solids != null) World.AddRange(solids);
        }

        public static void Clear()
        {
            World.Clear();
            Quiet = false;
        }

        /// <summary>Thêm vào `into` các vật nằm trong bán kính `r` quanh điểm `p` (đo ngang).</summary>
        public static void Near(Vector3 p, float r, List<Solid> into)
        {
            if (Quiet) return;
            for (int i = 0; i < World.Count; i++)
            {
                Solid s = World[i];
                float reach = r + (s.Shape == Solid.Kind.Box ? new Vector2(s.Half.X, s.Half.Z).Length() : s.Half.X);
                float dx = s.Center.X - p.X, dz = s.Center.Z - p.Z;
                if (dx * dx + dz * dz <= reach * reach) into.Add(s);
            }
        }
    }
}
