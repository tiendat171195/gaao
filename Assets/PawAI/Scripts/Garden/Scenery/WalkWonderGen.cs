using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Garden;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Hình khối của "điều lạ hôm nay", "bạn tí hon" và que ném (2/1, G110), dựng bằng code, chỉ màu đỉnh, không cần ảnh / model ngoài.
    /// Mọi lưới được <see cref="Sleek"/> trước khi trả: vân sần của shader bám theo toạ độ thế giới, món bay mà để vân thì vân "bơi" trên mặt.
    /// Đơn vị mét, +Z = mặt trước, +Y = lên. Cột Extra.y = tự sáng (đèn trời, sứa, sao). C# thuần.
    /// </summary>
    public static class WalkWonderGen
    {
        private static readonly string[] Bright = { "#E8574A", "#F6B93B", "#4FA3D9", "#7CC36A", "#C77DD6", "#F28BB0" };
        private static readonly Vector4 Cream = Pal.Hex("#FFF4DC"), Ink = Pal.Hex("#2B1D18"), Wood = Pal.Hex("#8A5E3A");

        private static Vector4 Tone(int v) => Pal.Hex(Bright[((v % Bright.Length) + Bright.Length) % Bright.Length]);
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static Vector4 Light(float k) => new Vector4(0.2f, k, 0f, 0f);

        /// <summary>1 món của điều lạ `kind`; `variant` đổi màu. Mưa sao băng không có hình khối (trả null).</summary>
        public static MeshData Make(WalkWonder kind, int variant)
        {
            var m = new MeshData("Wonder" + kind);
            switch (kind)
            {
                case WalkWonder.Balloons: Balloon(m, variant); break;
                case WalkWonder.Kites: Kite(m, variant); break;
                case WalkWonder.Bubbles: return null;   // vẽ bằng vòng sáng trong suốt
                case WalkWonder.Lanterns: Lantern(m, variant); break;
                case WalkWonder.Seeds: Seed(m); break;
                case WalkWonder.Planes: Plane(m, variant); break;
                case WalkWonder.Umbrellas: Umbrella(m, variant); break;
                case WalkWonder.Jellies: Jelly(m, variant); break;
                case WalkWonder.Whale: Whale(m); break;
                case WalkWonder.PetalDance: PetalRing(m, variant); break;
                case WalkWonder.Carps: Carp(m, variant); break;
                case WalkWonder.GlowBlooms: NightBloom(m, variant); break;
                case WalkWonder.RainNotes: Drop(m, variant); break;
                case WalkWonder.Crystals: Crystal(m, variant); break;
                default: return null;
            }
            return Sleek(m);
        }

        // ------------------------------------------------------------------ điều lạ

        private static void Balloon(MeshData m, int v)
        {
            Vector4 a = Tone(v), b = v % 2 == 0 ? Cream : Tone(v + 2);
            var prof = new List<Vector2>();
            for (int i = 0; i <= 20; i++)   // nửa trên là bán cầu, nửa dưới thon dần về miệng khí
            {
                float y = 3.1f + 6.4f * i / 20f, q = (y - 6.7f) / (y > 6.7f ? 2.8f : 3.6f);
                float r = y > 6.7f ? 2.8f * (float)Math.Sqrt(Math.Max(0f, 1f - q * q)) : 2.8f * Lerp(0.27f, 1f, (float)Math.Sqrt(Math.Max(0f, 1f - q * q)) * Smooth(-1.5f, 0f, q));
                prof.Add(new Vector2(Math.Max(0.001f, r), y));
            }
            prof.Insert(prof.Count - 1, new Vector2(0.9f, 9.36f));
            Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.Identity, prof, 32, (p, n) =>
            {
                int k = (int)Math.Floor((Math.Atan2(p.Z, p.X) / (2 * Math.PI) + 1.0) * 16) % 4;
                Vector4 c = p.Y > 7.1f && p.Y < 7.9f ? Tone(v + 1) : k < 2 ? a : b;
                return Pal.WithA(c, 0f);
            }, new Vector4(0.25f, 0.14f, 0f, 0f));
            Shapes.RoundedBox(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 0.55f, 0f), V(1.15f, 0.9f, 1.15f), (p, n) => Pal.WithA(Pal.Mul(Wood, 0.85f + 0.3f * ((int)Math.Floor(p.Y * 9f + 20f) % 2)), 0f), 0.08f);
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? 0.5f : -0.5f, z = i < 2 ? 0.5f : -0.5f;
                Shapes.Tube(m, SceneryMat.Solid, new[] { V(x, 1f, z), V(x * 1.7f, 3.3f, z * 1.7f) }, new[] { 0.03f, 0.03f }, 4, Shapes.Flat(Pal.WithA(Wood, 0f)));
            }
        }

        private static void Kite(MeshData m, int v)
        {
            Vector4 a = Tone(v), b = Tone(v + 1), c = Cream;
            Vector3 top = V(0f, 0.75f, 0f), left = V(-0.52f, 0.2f, -0.09f), right = V(0.52f, 0.2f, -0.09f), low = V(0f, -0.75f, 0f), mid = V(0f, 0.2f, 0.06f);
            Both(m, top, left, mid, a, a, c);
            Both(m, top, mid, right, b, c, b);
            Both(m, mid, left, low, c, b, b);
            Both(m, mid, low, right, c, a, a);
            var tail = new List<Vector3>();
            for (int i = 0; i <= 14; i++)
            {
                float t = i / 14f;
                tail.Add(V(0.22f * (float)Math.Sin(t * 9f) * t, -0.75f - 1.9f * t, 0.12f * (float)Math.Cos(t * 7f) * t));
            }
            Shapes.Tube(m, SceneryMat.Solid, tail, Same(tail.Count, 0.012f), 4, Shapes.Flat(Pal.WithA(c, 0f)));
            for (int i = 2; i <= 14; i += 3)   // nơ trên đuôi
            {
                Vector3 p = tail[i];
                Vector4 k = Tone(v + i);
                Both(m, p, p + V(-0.13f, 0.08f, 0f), p + V(-0.13f, -0.08f, 0f), k, k, k);
                Both(m, p, p + V(0.13f, -0.08f, 0f), p + V(0.13f, 0.08f, 0f), k, k, k);
            }
        }

        private static void Lantern(MeshData m, int v)
        {
            Vector4 low = Pal.Hex("#FFD27A"), high = Pal.Hex(v % 3 == 0 ? "#F0803C" : v % 3 == 1 ? "#F2A03F" : "#E8664A");
            var prof = new[] { new Vector2(0.17f, 0f), new Vector2(0.21f, 0.06f), new Vector2(0.27f, 0.3f), new Vector2(0.28f, 0.46f), new Vector2(0.22f, 0.58f), new Vector2(0.1f, 0.64f), new Vector2(0.001f, 0.65f) };
            Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.Identity, prof, 14, (p, n) => Pal.WithA(Pal.Lerp(low, high, Clamp01(p.Y * 1.5f)), 0f), Light(0.95f));
            Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.Identity, new[] { new Vector2(0.18f, -0.03f), new Vector2(0.18f, 0.02f) }, 14, Shapes.Flat(Pal.WithA(Wood, 0f)));
        }

        private static void Seed(MeshData m)
        {
            Vector4 silk = Pal.Hex("#FFFDF6"), brown = Pal.Hex("#8D6E4A");
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, -0.42f, 0f), V(0.03f, 0.08f, 0.03f), 1, null, Shapes.Flat(Pal.WithA(brown, 0f)));
            Shapes.Tube(m, SceneryMat.Solid, new[] { V(0f, -0.36f, 0f), V(0f, 0f, 0f) }, new[] { 0.014f, 0.01f }, 4, Shapes.Flat(Pal.WithA(silk, 0f)), extra: Light(0.3f));
            for (int i = 0; i < 22; i++)
            {
                float a = i * 2.39996f, r = 0.16f + 0.26f * (float)Math.Sqrt((i + 1) / 22f), y = 0.2f - 0.55f * r * r;
                Vector3 e = V(r * (float)Math.Cos(a), y, r * (float)Math.Sin(a));
                Shapes.Tube(m, SceneryMat.Solid, new[] { Vector3.Zero, e }, new[] { 0.009f, 0.006f }, 3, Shapes.Flat(Pal.WithA(silk, 0f)), extra: Light(0.45f));
                for (int k = 0; k < 4; k++)
                {
                    float b = k * 1.5708f + i;
                    Vector3 d = V((float)Math.Cos(b), 0.35f, (float)Math.Sin(b)) * 0.07f;
                    Shapes.Tube(m, SceneryMat.Solid, new[] { e, e + d }, new[] { 0.007f, 0.004f }, 3, Shapes.Flat(Pal.WithA(silk, 0f)), extra: Light(0.45f));
                }
            }
        }

        private static void Plane(MeshData m, int v)
        {
            Vector4 a = Pal.Hex("#FFFDF5"), b = v % 2 == 0 ? Pal.Hex("#DDEBF5") : Pal.Lerp(Tone(v), Cream, 0.6f);
            Vector3 nose = V(0f, 0f, 0.5f), keel = V(0f, -0.14f, -0.42f), back = V(0f, 0.02f, -0.42f);
            Both(m, nose, V(-0.4f, 0.08f, -0.42f), back, a, b, a);
            Both(m, nose, back, V(0.4f, 0.08f, -0.42f), a, a, b);
            Both(m, nose, back, keel, b, a, b);
        }

        private static void Umbrella(MeshData m, int v)
        {
            Vector4 a = Tone(v), b = Pal.Lerp(Tone(v), Cream, 0.55f);
            var prof = new List<Vector2>();
            for (int i = 0; i <= 8; i++)
            {
                float t = i / 8f;
                prof.Add(new Vector2(Math.Max(0.001f, 0.62f * (float)Math.Cos(t * 1.5708f)), 0.34f * (float)Math.Sin(t * 1.5708f)));
            }
            PaintFn paint = (p, n) => Pal.WithA((int)Math.Floor((Math.Atan2(p.Z, p.X) / (2 * Math.PI) + 1.0) * 8) % 2 == 0 ? a : b, 0f);
            Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.Identity, prof, 24, paint, new Vector4(0.4f, 0.05f, 0f, 0f));
            var inside = new List<Vector2>();
            for (int i = prof.Count - 1; i >= 0; i--) inside.Add(prof[i] * 0.985f);
            Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.Identity, inside, 24, (p, n) => Pal.Mul(paint(p, n), 0.75f));
            Shapes.Tube(m, SceneryMat.Solid, new[] { V(0f, 0.42f, 0f), V(0f, -0.5f, 0f), V(0.03f, -0.6f, 0f), V(0.1f, -0.62f, 0f), V(0.14f, -0.55f, 0f) }, Same(5, 0.018f), 6, Shapes.Flat(Pal.WithA(Wood, 0f)));
        }

        private static void Jelly(MeshData m, int v)
        {
            Vector4 a = Pal.Hex(v % 3 == 0 ? "#7FE0F0" : v % 3 == 1 ? "#C79BF5" : "#F7A6CF"), b = Pal.Hex("#F4FBFF");
            var prof = new List<Vector2> { new Vector2(0.3f, -0.03f) };
            for (int i = 0; i <= 9; i++)
            {
                float t = i / 9f;
                prof.Add(new Vector2(Math.Max(0.001f, 0.42f * (float)Math.Cos(t * 1.5708f)), 0.02f + 0.36f * (float)Math.Sin(t * 1.5708f)));
            }
            Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.Identity, prof, 20, (p, n) => Pal.WithA(Pal.Lerp(b, a, Clamp01(p.Y * 2.6f + 0.1f * (float)Math.Sin(Math.Atan2(p.Z, p.X) * 8))), 0f), Light(0.75f));
            for (int i = 0; i < 7; i++)
            {
                float ang = i * 2f * Pi / 7f, r = i == 0 ? 0f : 0.24f;
                var path = new List<Vector3>();
                for (int k = 0; k <= 8; k++)
                {
                    float t = k / 8f, w = 0.06f * (float)Math.Sin(t * 7f + i * 1.7f);
                    path.Add(V((r + w) * (float)Math.Cos(ang) + w * 0.5f, -0.02f - (0.75f + 0.25f * (i % 3)) * t, (r + w) * (float)Math.Sin(ang)));
                }
                var rad = new float[path.Count];
                for (int k = 0; k < rad.Length; k++) rad[k] = Lerp(i == 0 ? 0.05f : 0.022f, 0.004f, k / 8f);
                Shapes.Tube(m, SceneryMat.Solid, path, rad, 5, (p, n) => Pal.WithA(Pal.Lerp(a, b, Clamp01(-p.Y)), 0f), extra: Light(0.8f));
            }
        }

        /// <summary>Thân cá voi dài 14 m, đầu về +Z. Vây đuôi tách riêng (<see cref="WhaleTail"/>) để quẫy được.</summary>
        private static void Whale(MeshData m)
        {
            Vector4 back = Pal.Hex("#7FA6CC"), belly = Pal.Hex("#F3F7FB"), spot = Pal.Hex("#A9C6E2");
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.Identity, V(1f, 1f, 7f), 4, null, Shapes.Flat(back));
            for (int i = 0; i < m.VertexCount; i++)   // nặn khối cầu kéo dài thành thân cá voi
            {
                Vector3 p = m.Pos[i];
                float t = (p.Z + 7f) / 14f, round = (float)Math.Sqrt(Math.Max(1e-4, 1f - (p.Z / 7f) * (p.Z / 7f)));
                float girth = Lerp(0.24f, 2.25f, Smooth(0f, 0.62f, t)) * (float)Math.Pow(Clamp01((1f - t) * 5.5f), 0.42);
                float k = girth / Math.Max(0.02f, round);
                float y = p.Y * k * (p.Y < 0f ? 0.95f : 0.82f) + 0.5f * (1f - t) * (1f - t);
                m.Pos[i] = new Vector3(p.X * k * 0.94f, y, p.Z);
            }
            m.RecalculateNormals(false);
            for (int i = 0; i < m.VertexCount; i++)
            {
                Vector3 p = m.Pos[i];
                float groove = p.Z > -0.5f ? 0.12f * (float)Math.Sin(p.X * 11f) : 0f;
                float low = Smooth(-0.1f, -0.75f, p.Y - 0.12f * p.Z + 0.1f * (float)Math.Sin(p.Z * 1.7f));
                Vector4 c = Pal.Lerp(Pal.Lerp(back, spot, 0.5f * Smooth(0.58f, 0.7f, Fbm(p.X * 1.1f + 9f, p.Z * 1.1f + p.Y, 2, 77))), Pal.Mul(belly, 1f - Math.Max(0f, groove)), low);
                m.Col[i] = Pal.WithA(c, 0f);
                m.Extra[i] = new Vector4(0.35f, 0.34f, 0f, 0f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                // mắt hiền + vây ngực
                Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(s * 1.83f, -0.35f, 4.3f), V(0.12f, 0.16f, 0.17f), 2, null, Shapes.Flat(Pal.WithA(Ink, 0f)), extra: new Vector4(0.9f, 0f, 0f, 0f));
                Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(s * 1.94f, -0.28f, 4.36f), V(0.035f, 0.05f, 0.05f), 1, null, Shapes.Flat(Pal.WithA(Cream, 0f)), extra: Light(0.5f));
                Fin(m, V(s * 1.7f, -0.9f, 2.6f), V(s * 2.9f, -1.3f, -1.7f), 0.75f, back, belly);
            }
            Fin(m, V(0f, 1.25f, -2.6f), V(0f, 0.75f, -0.8f), 0.45f, back, back);
        }

        /// <summary>Lốc hoa cao 2,2 m: cánh hoa xếp xoắn ốc, dưới hẹp trên xoè.</summary>
        private static void PetalRing(MeshData m, int v)
        {
            Vector4 a = Pal.Hex("#FFA9C6"), b = Pal.Hex("#FFE3EC"), c = Pal.Hex("#F0749E");
            var rnd = new SceneryRng(70 + v);
            for (int i = 0; i < 130; i++)
            {
                float t = (i + 0.5f) / 130f, ang = i * 0.62f + (i % 2) * 2.6f, r = Lerp(0.14f, 0.85f, t) * rnd.Range(0.8f, 1.15f);
                Vector3 at = V(r * (float)Math.Cos(ang), 2.2f * t - 1.1f, r * (float)Math.Sin(ang));
                Vector3 d = Vector3.Normalize(rnd.InSphere() + V(-(float)Math.Sin(ang), 0.2f, (float)Math.Cos(ang))), u = Vector3.Normalize(Vector3.Cross(d, V(0.3f, 1f, 0.2f)));
                float s = rnd.Range(0.07f, 0.12f);
                Vector4 k = Pal.Lerp(a, i % 5 == 0 ? c : b, rnd.Next());
                Both(m, at - d * s, at + u * s * 0.7f, at + d * s, k, k, b);
                Both(m, at - d * s, at + d * s, at - u * s * 0.7f, k, b, k);
            }
        }

        /// <summary>Cờ cá chép dài 1,9 m, miệng tròn về +Z, thân là ống vải thon dần, 2 mắt to, vảy sẫm.</summary>
        private static void Carp(MeshData m, int v)
        {
            Vector4 a = Tone(v), belly = Cream;
            var path = new List<Vector3>();
            var rad = new List<float>();
            for (int i = 0; i <= 14; i++)
            {
                float t = i / 14f;
                path.Add(V(0.1f * (float)Math.Sin(t * 5f) * t, 0.05f * (float)Math.Sin(t * 4f), 0.75f - 1.7f * t));
                rad.Add(Lerp(0.2f, 0.245f, Smooth(0f, 0.25f, t)) * (1f - 0.62f * Smooth(0.25f, 1f, t)));
            }
            Shapes.Tube(m, SceneryMat.Solid, path, rad, 16, (p, n) =>
            {
                float scale = Math.Abs((float)Math.Sin(p.Z * 17f + ((int)Math.Floor(Math.Atan2(p.X, p.Y) * 2.6f + 20f) % 2) * 1.57f));
                Vector4 c = n.Y < -0.35f ? belly : p.Z > 0.5f ? Pal.Lerp(a, belly, 0.55f) : Pal.Mul(a, 0.72f + 0.5f * scale);
                return Pal.WithA(c, 0f);
            }, extra: new Vector4(0.2f, 0.18f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(s * 0.2f, 0.07f, 0.56f), V(0.03f, 0.07f, 0.07f), 2, null, Shapes.Flat(Pal.WithA(Vector4.One, 0f)));
                Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(s * 0.222f, 0.07f, 0.57f), V(0.018f, 0.04f, 0.04f), 2, null, Shapes.Flat(Pal.WithA(Ink, 0f)));
                Both(m, V(s * 0.19f, -0.06f, 0.3f), V(s * 0.46f, -0.16f, 0.02f), V(s * 0.17f, -0.08f, 0.02f), a, belly, a);
                Vector3 tail = path[path.Count - 1];
                Both(m, tail + V(0f, 0.07f * s, 0.05f), tail + V(0.05f, 0.3f * s, -0.34f), tail + V(0.02f, 0f, -0.14f), a, belly, a);
            }
            Both(m, V(0f, 0.22f, 0.25f), V(0f, 0.4f, -0.1f), V(0f, 0.17f, -0.2f), a, belly, a);
        }

        /// <summary>Hoa quỳnh phát sáng: 2 lớp cánh nhọn cong lên như bát, nhuỵ vàng.</summary>
        private static void NightBloom(MeshData m, int v)
        {
            Vector4 a = Pal.Hex(v % 3 == 0 ? "#BFD9FF" : v % 3 == 1 ? "#E6C8FF" : "#FFD3E4"), b = Pal.Hex("#FFFFFF");
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < 8; i++)
                {
                    float ang = (i + ring * 0.5f) * Pi / 4f, tilt = ring == 0 ? 0.5f : 1f;
                    var xf = Matrix4x4.CreateTranslation(0f, 0f, 0.15f) * Matrix4x4.CreateRotationX(-tilt) * Matrix4x4.CreateRotationY(ang);
                    Shapes.Ico(m, SceneryMat.Solid, xf, V(0.055f, 0.012f, 0.16f), 2, null, (p, n) => Pal.WithA(Pal.Lerp(b, a, Clamp01(p.Z * 3f + 0.4f)), 0f), extra: Light(0.85f));
                }
            for (int i = 0; i < 6; i++)
            {
                float ang = i * Pi / 3f;
                Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0.035f * (float)Math.Cos(ang), 0.07f, 0.035f * (float)Math.Sin(ang)), V(0.012f, 0.03f, 0.012f), 1, null, Shapes.Flat(Pal.WithA(Pal.Hex("#FFD86B"), 0f)), extra: Light(0.95f));
            }
        }

        /// <summary>Giọt nước to, đỉnh nhọn, trong người có 1 đốm màu.</summary>
        private static void Drop(MeshData m, int v)
        {
            Vector4 low = Pal.Lerp(Tone(v), Pal.Hex("#DDF2FF"), 0.45f), high = Pal.Hex("#E9F8FF");
            var prof = new List<Vector2>();
            for (int i = 0; i <= 14; i++)
            {
                float t = i / 14f;
                prof.Add(new Vector2(Math.Max(0.001f, 0.3f * (float)Math.Sin(Pi * Math.Pow(t, 0.72)) * (1f - 0.55f * t)), -0.26f + 0.72f * t));
            }
            Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.Identity, prof, 20, (p, n) => Pal.WithA(Pal.Lerp(low, high, Clamp01(p.Y * 2f + 0.5f)), 0f), new Vector4(0.95f, 0.3f, 0f, 0f));
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(-0.08f, 0.02f, 0.155f), V(0.028f, 0.05f, 0.02f), 1, null, Shapes.Flat(Pal.WithA(Vector4.One, 0f)), extra: Light(0.9f));
        }

        /// <summary>Bông tuyết 6 cánh rộng 1 m, nhìn được 2 mặt, mỗi kiểu chia nhánh 1 khác.</summary>
        private static void Crystal(MeshData m, int v)
        {
            Vector4 a = Pal.Hex("#CFE8FF"), b = Pal.Hex("#FFFFFF");
            int twigs = 2 + v % 3;
            for (int i = 0; i < 6; i++)
            {
                float ang = i * Pi / 3f;
                Vector3 d = V((float)Math.Cos(ang), (float)Math.Sin(ang), 0f), u = V(-d.Y, d.X, 0f);
                Shapes.Tube(m, SceneryMat.Solid, new[] { Vector3.Zero, d * 0.5f }, new[] { 0.026f, 0.012f }, 4, (p, n) => Pal.WithA(Pal.Lerp(a, b, p.Length() * 2f), 0f), extra: Light(0.5f));
                for (int k = 0; k < twigs; k++)
                {
                    float at = 0.18f + 0.26f * k / twigs, len = 0.2f * (1f - 0.5f * k / twigs);
                    for (int s = -1; s <= 1; s += 2)
                        Shapes.Tube(m, SceneryMat.Solid, new[] { d * at, d * (at + len * 0.5f) + u * (s * len * 0.866f) }, new[] { 0.017f, 0.007f }, 4, Shapes.Flat(Pal.WithA(b, 0f)), extra: Light(0.5f));
                }
                if (v % 2 == 0) Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(d * 0.51f), V(0.032f, 0.032f, 0.02f), 1, null, Shapes.Flat(Pal.WithA(b, 0f)), extra: Light(0.6f));
            }
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.Identity, V(0.07f, 0.07f, 0.03f), 1, null, Shapes.Flat(Pal.WithA(b, 0f)), extra: Light(0.6f));
        }

        /// <summary>Vây đuôi cá voi, gốc ở khớp đuôi (0, 0, 0), xoè ra −Z.</summary>
        public static MeshData WhaleTail()
        {
            var m = new MeshData("WhaleTail");
            Vector4 back = Pal.Hex("#7FA6CC"), pale = Pal.Hex("#D5E4F2");
            Fin(m, V(0f, 0f, 0.15f), V(2.1f, 0.12f, -1.5f), 0.7f, back, pale);
            Fin(m, V(0f, 0f, 0.15f), V(-2.1f, 0.12f, -1.5f), 0.7f, back, pale);
            return Sleek(m);
        }

        public static readonly Vector3 WhaleTailAt = new Vector3(0f, 0.5f, -6.8f), WhaleSpout = new Vector3(0f, 1.9f, 3.4f);

        /// <summary>Vây dẹt từ `root` vươn theo `reach`, bề rộng giữa `wide`.</summary>
        private static void Fin(MeshData m, Vector3 root, Vector3 reach, float wide, Vector4 a, Vector4 b)
        {
            Vector3 way = Vector3.Normalize(reach), side = Vector3.Normalize(Vector3.Cross(way, Math.Abs(way.X) < 0.01f ? Vector3.UnitX : Vector3.UnitY));
            Vector3 up = Vector3.Cross(side, way);
            float len = reach.Length();
            var xf = new Matrix4x4(side.X, side.Y, side.Z, 0f, up.X, up.Y, up.Z, 0f, way.X, way.Y, way.Z, 0f, root.X + reach.X * 0.45f, root.Y + reach.Y * 0.45f, root.Z + reach.Z * 0.45f, 1f);
            Shapes.Ico(m, SceneryMat.Solid, xf, V(wide, 0.13f, len * 0.56f), 2, null, (p, n) => Pal.WithA(Pal.Lerp(a, b, Clamp01(p.Z / len + 0.3f)), 0f), extra: new Vector4(0.35f, 0.34f, 0f, 0f));
        }

        // ------------------------------------------------------------------ bạn tí hon

        /// <summary>Bạn tí hon cao ~0,33 m kể cả mũ: thân tròn, 2 mắt, má hồng, mỗi bạn 1 kiểu mũ.</summary>
        public static MeshData Peek(WalkPeek kind)
        {
            var m = new MeshData("Peek" + kind);
            Vector4 body, hat;
            float glow = 0f;
            switch (kind)
            {
                case WalkPeek.Mushroom: body = Pal.Hex("#FFF1DC"); hat = Pal.Hex("#DD4B3E"); break;
                case WalkPeek.Pebble: body = Pal.Hex("#B3B5AE"); hat = Pal.Hex("#7FA653"); break;
                case WalkPeek.Fluff: body = Pal.Hex("#FFFDF4"); hat = Pal.Hex("#FFFFFF"); break;
                case WalkPeek.Acorn: body = Pal.Hex("#D69C5B"); hat = Pal.Hex("#7B5130"); break;
                case WalkPeek.Dew: body = Pal.Hex("#A9E3E6"); hat = Pal.Hex("#D8F6F4"); glow = 0.25f; break;
                case WalkPeek.Daisy: body = Pal.Hex("#FFE08A"); hat = Pal.Hex("#FFFFFF"); break;
                case WalkPeek.Cloud: body = Pal.Hex("#F6F8FC"); hat = Pal.Hex("#FFFFFF"); glow = 0.1f; break;
                case WalkPeek.Rain: body = Pal.Hex("#7DB6EA"); hat = Pal.Hex("#5B94D2"); glow = 0.12f; break;
                case WalkPeek.Ember: body = Pal.Hex("#FFC46B"); hat = Pal.Hex("#FF8F3C"); glow = 0.8f; break;
                case WalkPeek.Moon: body = Pal.Hex("#FFF0B8"); hat = Pal.Hex("#FFE07A"); glow = 0.75f; break;
                case WalkPeek.Star: body = Pal.Hex("#FFD84F"); hat = Pal.Hex("#FFF0A0"); glow = 0.85f; break;
                case WalkPeek.Bud: body = Pal.Hex("#FFD3DF"); hat = Pal.Hex("#F486AC"); break;
                case WalkPeek.Frog: body = Pal.Hex("#9AD66B"); hat = Pal.Hex("#4F9C4A"); break;
                case WalkPeek.Snowman: body = Pal.Hex("#FBFDFF"); hat = Pal.Hex("#D9483F"); glow = 0.08f; break;
                case WalkPeek.Moonflower: body = Pal.Hex("#E3E8FF"); hat = Pal.Hex("#FFFFFF"); glow = 0.6f; break;
                default: body = Pal.Hex("#A8D67A"); hat = Pal.Hex("#5FA544"); break;
            }
            Vector4 ex = new Vector4(0.15f, glow, 0f, 0f);
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 0.125f, 0f), V(0.108f, 0.112f, 0.1f), 3, d => 1f + 0.08f * Math.Max(0f, -d.Y), (p, n) => Pal.WithA(Pal.Mul(body, 0.9f + 0.12f * n.Y), 0f), extra: ex);
            for (int s = -1; s <= 1; s += 2)
            {
                Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(s * 0.045f, 0.018f, 0.02f), V(0.032f, 0.02f, 0.045f), 1, null, Shapes.Flat(Pal.WithA(Pal.Mul(body, 0.8f), 0f)), extra: ex);
                Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(s * 0.11f, 0.11f, 0.02f), V(0.022f, 0.04f, 0.022f), 1, null, Shapes.Flat(Pal.WithA(Pal.Mul(body, 0.92f), 0f)), extra: ex);
                Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(s * 0.04f, 0.145f, 0.09f), V(0.0155f, 0.022f, 0.012f), 2, null, Shapes.Flat(Pal.WithA(Ink, 0f)), extra: new Vector4(0.9f, 0f, 0f, 0f));
                Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(s * 0.04f + 0.005f, 0.153f, 0.101f), V(0.005f, 0.006f, 0.004f), 1, null, Shapes.Flat(Pal.WithA(Vector4.One, 0f)), extra: Light(0.6f));
                Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(s * 0.066f, 0.113f, 0.075f), V(0.017f, 0.011f, 0.01f), 1, null, Shapes.Flat(Pal.WithA(Pal.Hex("#F59A96"), 0f)), extra: ex);
            }
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 0.117f, 0.097f), V(0.012f, 0.007f, 0.006f), 1, null, Shapes.Flat(Pal.WithA(Pal.Hex("#8A3B36"), 0f)));
            Hat(m, kind, hat, body, ex);
            return Sleek(m);
        }

        private static void Hat(MeshData m, WalkPeek kind, Vector4 hat, Vector4 body, Vector4 ex)
        {
            void Ball(Vector3 at, Vector3 r, Vector4 c, int sub = 2) => Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(at), r, sub, null, (p, n) => Pal.WithA(Pal.Mul(c, 0.9f + 0.12f * n.Y), 0f), extra: ex);
            switch (kind)
            {
                case WalkPeek.Mushroom:
                    Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 0.185f, 0f), new[] { new Vector2(0.07f, 0f), new Vector2(0.155f, 0.005f), new Vector2(0.165f, 0.03f), new Vector2(0.135f, 0.085f), new Vector2(0.075f, 0.125f), new Vector2(0.001f, 0.138f) }, 24, Shapes.Flat(Pal.WithA(hat, 0f)), new Vector4(0.45f, 0f, 0f, 0f));
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * 0.95f + 0.4f, r = i == 0 ? 0f : 0.112f;
                        Ball(V(r * (float)Math.Sin(a), i == 0 ? 0.32f : 0.283f, r * (float)Math.Cos(a)), V(0.024f, 0.014f, 0.024f), Cream);
                    }
                    break;
                case WalkPeek.Pebble:
                    Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 0.205f, -0.005f), V(0.1f, 0.045f, 0.095f), 3, d => 1f + 0.22f * (Fbm(d.X * 4f + 3f, d.Z * 4f, 2, 5) - 0.5f), (p, n) => Pal.WithA(Pal.Mul(hat, 0.8f + 0.4f * Fbm(p.X * 60f, p.Z * 60f, 2, 9)), 0f));
                    Sprig(m, V(0.02f, 0.24f, 0f), 0.075f, hat);
                    break;
                case WalkPeek.Fluff:
                    for (int i = 0; i < 70; i++)
                    {
                        float y = 1f - 1.3f * (i + 0.5f) / 70f, a = i * 2.39996f, q = (float)Math.Sqrt(1f - y * y);
                        Vector3 o = V(q * (float)Math.Cos(a), y, q * (float)Math.Sin(a));
                        if (o.Z > 0.35f && o.Y < 0.25f) continue;   // chừa mặt
                        Vector3 c = V(0f, 0.16f, -0.012f);
                        Shapes.Tube(m, SceneryMat.Solid, new[] { c + o * 0.08f, c + o * 0.16f }, new[] { 0.003f, 0.002f }, 3, Shapes.Flat(Pal.WithA(hat, 0f)), extra: Light(0.15f));
                        Ball(c + o * 0.163f, V(0.011f, 0.011f, 0.011f), hat, 0);
                    }
                    break;
                case WalkPeek.Acorn:
                    Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 0.175f, 0f), new[] { new Vector2(0.09f, -0.01f), new Vector2(0.126f, 0f), new Vector2(0.128f, 0.025f), new Vector2(0.1f, 0.065f), new Vector2(0.05f, 0.088f), new Vector2(0.001f, 0.093f) }, 24,
                                 (p, n) => Pal.WithA(Pal.Mul(hat, 0.85f + 0.35f * (((int)Math.Floor(p.Y * 70f) + (int)Math.Floor(Math.Atan2(p.Z, p.X) * 4f + 50f)) % 2)), 0f));
                    Shapes.Tube(m, SceneryMat.Solid, new[] { V(0f, 0.26f, 0f), V(0.008f, 0.3f, 0f), V(0.026f, 0.325f, 0f) }, new[] { 0.011f, 0.009f, 0.008f }, 6, Shapes.Flat(Pal.WithA(hat, 0f)));
                    break;
                case WalkPeek.Dew:
                case WalkPeek.Rain:
                case WalkPeek.Ember:
                {
                    float bend = kind == WalkPeek.Ember ? 0.035f : 0.012f;
                    var path = new List<Vector3>();
                    var rad = new List<float>();
                    for (int i = 0; i <= 8; i++)
                    {
                        float t = i / 8f;
                        path.Add(V(bend * (float)Math.Sin(t * 4f) * t * 1.6f, 0.19f + 0.15f * t, 0f));
                        rad.Add(Math.Max(0.002f, 0.083f * (float)Math.Pow(1f - t, kind == WalkPeek.Ember ? 0.9 : 1.25)));
                    }
                    Shapes.Tube(m, SceneryMat.Solid, path, rad, 14, (p, n) => Pal.WithA(Pal.Lerp(body, hat, Clamp01((p.Y - 0.2f) * 9f)), 0f), extra: ex);
                    break;
                }
                case WalkPeek.Daisy:
                {
                    Matrix4x4 tilt = Matrix4x4.CreateRotationX(0.62f) * Matrix4x4.CreateTranslation(0f, 0.245f, -0.015f);   // bông nghiêng ra trước cho thấy trọn
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * 2f * Pi / 12f;
                        var xf = Matrix4x4.CreateTranslation(0f, 0f, 0.115f) * Matrix4x4.CreateRotationY(a) * tilt;
                        Shapes.Ico(m, SceneryMat.Solid, xf, V(0.03f, 0.009f, 0.062f), 1, null, Shapes.Flat(Pal.WithA(hat, 0f)), extra: new Vector4(0.1f, 0.05f, 0f, 0f));
                    }
                    Shapes.Ico(m, SceneryMat.Solid, tilt, V(0.062f, 0.032f, 0.062f), 2, null, Shapes.Flat(Pal.WithA(Pal.Hex("#F5B93A"), 0f)), extra: ex);
                    break;
                }
                case WalkPeek.Cloud:
                    foreach (Vector4 b in new[] { new Vector4(0f, 0.245f, -0.01f, 0.07f), new Vector4(-0.075f, 0.215f, 0f, 0.052f), new Vector4(0.078f, 0.218f, -0.01f, 0.055f), new Vector4(0.03f, 0.225f, 0.045f, 0.045f), new Vector4(-0.035f, 0.23f, -0.05f, 0.05f) })
                        Ball(V(b.X, b.Y, b.Z), V(b.W, b.W * 0.85f, b.W), hat);
                    break;
                case WalkPeek.Moon:
                {
                    var path = new List<Vector3>();
                    var rad = new List<float>();
                    for (int i = 0; i <= 12; i++)
                    {
                        float t = i / 12f, a = Lerp(-2.2f, 1.25f, t);
                        path.Add(V(0.062f * (float)Math.Cos(a) - 0.01f, 0.29f + 0.062f * (float)Math.Sin(a), 0f));
                        rad.Add(Math.Max(0.002f, 0.022f * (float)Math.Sin(Pi * t)));
                    }
                    Shapes.Tube(m, SceneryMat.Solid, path, rad, 8, Shapes.Flat(Pal.WithA(hat, 0f)), extra: ex);
                    break;
                }
                case WalkPeek.Star:
                {
                    Vector3 c = V(0f, 0.3f, 0f);
                    for (int i = 0; i < 10; i++)
                    {
                        float a0 = i * Pi / 5f + Pi / 2f, a1 = a0 + Pi / 5f, r0 = i % 2 == 0 ? 0.085f : 0.038f, r1 = i % 2 == 0 ? 0.038f : 0.085f;
                        Vector3 p0 = c + V((float)Math.Cos(a0) * r0, (float)Math.Sin(a0) * r0, 0f), p1 = c + V((float)Math.Cos(a1) * r1, (float)Math.Sin(a1) * r1, 0f);
                        Tri(m, c + V(0f, 0f, 0.028f), p0, p1, hat, body, body, ex);
                        Tri(m, c - V(0f, 0f, 0.028f), p1, p0, hat, body, body, ex);
                    }
                    break;
                }
                case WalkPeek.Bud:
                    for (int i = 0; i < 5; i++)   // bông đào 5 cánh úp trên đầu như mũ
                    {
                        var xf = Matrix4x4.CreateTranslation(0f, 0f, 0.07f) * Matrix4x4.CreateRotationX(0.5f) * Matrix4x4.CreateRotationY(i * 2f * Pi / 5f) * Matrix4x4.CreateTranslation(0f, 0.25f, 0f);
                        Shapes.Ico(m, SceneryMat.Solid, xf, V(0.058f, 0.013f, 0.07f), 2, null, (p, n) => Pal.WithA(Pal.Lerp(hat, body, Clamp01(p.Z * 8f + 0.5f)), 0f), extra: ex);
                    }
                    Ball(V(0f, 0.258f, 0f), V(0.02f, 0.016f, 0.02f), Pal.Hex("#FFD34A"), 1);
                    break;
                case WalkPeek.Frog:
                    for (int s = -1; s <= 1; s += 2) Ball(V(s * 0.05f, 0.215f, 0.045f), V(0.033f, 0.033f, 0.03f), body);   // 2 mắt lồi
                    Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.CreateRotationX(-0.25f) * Matrix4x4.CreateTranslation(0f, 0.25f, -0.03f), new[] { new Vector2(0.15f, -0.02f), new Vector2(0.14f, 0.004f), new Vector2(0.07f, 0.03f), new Vector2(0.001f, 0.036f) }, 14,
                                 (p, n) => Pal.WithA(Pal.Mul(hat, 0.9f + 0.3f * (float)Math.Abs(Math.Sin(Math.Atan2(p.Z, p.X) * 4f))), 0f));
                    Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.CreateRotationX(-0.25f) * Matrix4x4.CreateTranslation(0f, 0.25f, -0.03f), new[] { new Vector2(0.001f, 0.03f), new Vector2(0.15f, -0.021f) }, 14, Shapes.Flat(Pal.WithA(Pal.Mul(hat, 0.7f), 0f)));
                    break;
                case WalkPeek.Snowman:
                    Ball(V(0f, 0.255f, 0f), V(0.05f, 0.05f, 0.05f), body);   // thêm viên tuyết nhỏ + mũ len đỏ có chỏm
                    Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 0.265f, 0f), new[] { new Vector2(0.054f, 0f), new Vector2(0.056f, 0.016f), new Vector2(0.045f, 0.045f), new Vector2(0.001f, 0.072f) }, 14, (p, n) => Pal.WithA(p.Y < 0.016f ? Cream : hat, 0f));
                    Ball(V(0f, 0.345f, 0f), V(0.018f, 0.018f, 0.018f), Cream);
                    Shapes.Tube(m, SceneryMat.Solid, new[] { V(0f, 0.132f, 0.1f), V(0f, 0.127f, 0.148f) }, new[] { 0.012f, 0.002f }, 6, Shapes.Flat(Pal.WithA(Pal.Hex("#F08A2C"), 0f)));
                    break;
                case WalkPeek.Moonflower:
                    for (int ring = 0; ring < 2; ring++)
                        for (int i = 0; i < 7; i++)
                        {
                            var xf = Matrix4x4.CreateTranslation(0f, 0f, 0.06f) * Matrix4x4.CreateRotationX(ring == 0 ? -0.25f : -0.9f) * Matrix4x4.CreateRotationY((i + ring * 0.5f) * 2f * Pi / 7f) * Matrix4x4.CreateTranslation(0f, 0.235f, 0f);
                            Shapes.Ico(m, SceneryMat.Solid, xf, V(0.022f, 0.007f, 0.068f), 1, null, Shapes.Flat(Pal.WithA(hat, 0f)), extra: ex);
                        }
                    Ball(V(0f, 0.255f, 0f), V(0.02f, 0.025f, 0.02f), Pal.Hex("#FFE27A"), 1);
                    break;
                default:
                    Sprig(m, V(0f, 0.225f, 0f), 0.13f, hat);
                    break;
            }
        }

        /// <summary>Cọng mầm 2 lá.</summary>
        private static void Sprig(MeshData m, Vector3 at, float size, Vector4 c)
        {
            Shapes.Tube(m, SceneryMat.Solid, new[] { at, at + V(0f, size * 0.55f, 0f) }, new[] { 0.009f, 0.007f }, 5, Shapes.Flat(Pal.WithA(c, 0f)));
            for (int s = -1; s <= 1; s += 2)
            {
                var xf = Matrix4x4.CreateTranslation(s * size * 0.48f, 0f, 0f) * Matrix4x4.CreateRotationZ(s * 0.5f) * Matrix4x4.CreateTranslation(at + V(0f, size * 0.55f, 0f));
                Shapes.Ico(m, SceneryMat.Solid, xf, V(size * 0.52f, size * 0.08f, size * 0.27f), 2, null, (p, n) => Pal.WithA(Pal.Lerp(Pal.Mul(c, 1.25f), c, Clamp01(Math.Abs(p.Z) * 24f)), 0f));
            }
        }

        // ------------------------------------------------------------------ que ném

        /// <summary>Que gỗ dài 0,5 m nằm ngang trục X, còn dính 1 lá.</summary>
        public static MeshData Stick()
        {
            var m = new MeshData("Stick");
            Vector4 bark = Pal.Hex("#7A5435"), lit = Pal.Hex("#A87C50");
            Shapes.Tube(m, SceneryMat.Solid, new[] { V(-0.25f, 0.01f, 0f), V(-0.08f, -0.006f, 0.006f), V(0.1f, 0.006f, -0.004f), V(0.25f, -0.004f, 0.006f) }, new[] { 0.016f, 0.019f, 0.017f, 0.013f }, 7,
                        (p, n) => Pal.WithA(Pal.Lerp(bark, lit, Clamp01(0.5f + 0.5f * n.Y + 0.4f * (Fbm(p.X * 40f, p.Y * 40f, 2, 3) - 0.5f))), 0f), true, true);
            Shapes.Tube(m, SceneryMat.Solid, new[] { V(0.12f, 0.005f, 0f), V(0.16f, 0.05f, 0.01f) }, new[] { 0.009f, 0.005f }, 5, Shapes.Flat(Pal.WithA(bark, 0f)));
            var leaf = Matrix4x4.CreateRotationZ(0.7f) * Matrix4x4.CreateTranslation(0.19f, 0.085f, 0.01f);
            Shapes.Ico(m, SceneryMat.Solid, leaf, V(0.048f, 0.006f, 0.024f), 2, null, Shapes.Flat(Pal.WithA(Pal.Hex("#6FA845"), 0f)));
            return m;
        }

        /// <summary>Cầu tuyết ném cho bé đuổi (trời có tuyết thì thay que).</summary>
        public static MeshData Snowball()
        {
            var m = new MeshData("Snowball");
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.Identity, V(0.085f, 0.082f, 0.085f), 3, d => 1f + 0.16f * (Fbm(d.X * 5f + 3f, d.Z * 5f + d.Y * 3f, 2, 8) - 0.5f), Shapes.Flat(Pal.Hex("#F4F8FF")));
            return Sleek(m);
        }

        // ------------------------------------------------------------------ nhỏ

        /// <summary>Độ bóng ≥ 0,75 thì shader bỏ vân sần.</summary>
        internal static MeshData Sleek(MeshData m)
        {
            for (int i = 0; i < m.Extra.Count; i++) m.Extra[i] = new Vector4(Math.Max(0.76f, m.Extra[i].X), m.Extra[i].Y, 0f, 0f);
            return m;
        }

        private static float[] Same(int n, float r)
        {
            var a = new float[n];
            for (int i = 0; i < n; i++) a[i] = r;
            return a;
        }

        private static void Tri(MeshData m, Vector3 a, Vector3 b, Vector3 c, Vector4 ca, Vector4 cb, Vector4 cc, Vector4 extra)
        {
            Vector3 n = Vector3.Normalize(Vector3.Cross(b - a, c - a));
            m.AddTri(SceneryMat.Solid, m.AddVertex(a, n, Pal.WithA(ca, 0f), default, extra), m.AddVertex(b, n, Pal.WithA(cb, 0f), default, extra), m.AddVertex(c, n, Pal.WithA(cc, 0f), default, extra));
        }

        /// <summary>Tam giác giấy nhìn được cả 2 mặt.</summary>
        private static void Both(MeshData m, Vector3 a, Vector3 b, Vector3 c, Vector4 ca, Vector4 cb, Vector4 cc)
        {
            var e = new Vector4(0.1f, 0.5f, 0f, 0f);   // giấy mỏng hơi xuyên sáng
            Tri(m, a, b, c, ca, cb, cc, e);
            Tri(m, a, c, b, ca, cc, cb, e);
        }
    }
}
