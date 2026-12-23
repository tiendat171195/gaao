using System;
using System.Collections.Generic;
using System.Numerics;
using Noise3 = PawAI.Pet.Noise;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Cây của tuyến đi dạo (23/12): thông ba lá cao kiểu Đà Lạt, sồi già, phong lá đỏ.</summary>
    public static partial class TreeGen
    {
        private static Spec MapleSpec() => new Spec
        {
            TrunkH = 1.9f, TrunkR = 0.13f, Lean = 6f, Main = 6, BranchLen = 1.35f, Elev = 36f, UpCurve = 0.3f, Sub = 2, SubLen = 0.75f,
            ClumpR = 0.64f, ClumpFlat = 0.76f, Cards = 11, CardSize = 0.78f, Cell = WildCell.Maple, Wild = true,
            Leaf = new[] { LeafCell.Tint(0.95f, 0.88f, 0.9f), LeafCell.Tint(1.1f, 1.1f, 1.0f), LeafCell.Tint(1.18f, 1.5f, 1.1f) },
            Bark0 = Pal.Hex("#4A3F37"), Bark1 = Pal.Hex("#77695B"),
        };

        // ------------------------------------------------------------------ thông ba lá

        /// <summary>
        /// Thông ba lá: thân thẳng cao, vỏ nâu đỏ nứt mảng, nửa dưới trơ (vài gốc cành khô), tán thưa ở ngọn gồm các cành vươn ngang mang túm lá xòe như pháo hoa.
        /// Đứng dưới rừng chỉ thấy cột thân + nắng lọt; cỡ 1 cao ~10,5 m.
        /// </summary>
        private static TreeModel BuildTallPine(int seed, float scale, bool low)
        {
            var tm = new TreeModel { Kind = TreeKind.TallPine, Mesh = new MeshData("Tree_TallPine") };
            MeshData m = tm.Mesh;
            m.LeafMat = SceneryMat.Wild;
            var rnd = new SceneryRng(seed * 5081 + 19);
            float H = 10.5f * scale * rnd.Range(0.9f, 1.1f), R0 = 0.2f * scale;
            tm.TrunkRadius = R0;
            Vector4 foot = Pal.Hex("#43352A"), low0 = Pal.Hex("#5E4738"), high0 = Pal.Hex("#8E5F44"), plate = Pal.Hex("#A47A5E");
            PaintFn bark = (p, n) =>
            {
                float k = Noise3.Value(new Vector3((float)Math.Cos(p.X * 6.283f) * 1.8f, p.Y * 42f, seed + (float)Math.Sin(p.X * 6.283f) * 1.8f));
                Vector4 c = Pal.Lerp(Pal.Lerp(foot, low0, Smooth(0f, 0.06f, p.Y)), high0, Smooth(0.25f, 0.8f, p.Y));
                return Pal.WithA(Pal.Lerp(c, plate, Smooth(0.52f, 0.78f, k) * 0.5f), 0f);
            };
            var barkExtra = new Vector4(0.03f, 0f, 0.9f, 0.05f);
            float a0 = rnd.Range(0f, 6.283f), lean = rnd.Range(0.01f, 0.045f), root0 = rnd.Range(0f, 6.28f);
            var leanDir = new Vector3((float)Math.Cos(a0), 0f, (float)Math.Sin(a0));
            var trunk = new List<Vector3>();
            var tr = new List<float>();
            int tn = low ? 5 : 10;
            for (int i = 0; i <= tn; i++)
            {
                float t = (float)Math.Pow(i / (float)tn, 1.3), y = t * H * 0.97f;
                trunk.Add(leanDir * (lean * y) + new Vector3(Wob(seed, t, 3) * 0.16f * scale * t, i == 0 ? -0.06f : y, Wob(seed, t, 4) * 0.16f * scale * t));
                tr.Add(R0 * (1f - 0.86f * t) * (1f + 0.6f * (float)Math.Exp(-y / (0.3f * scale))));
            }
            Shapes.Tube(m, SceneryMat.Solid, trunk, tr, low ? 6 : 9, bark, capEnd: false, extra: barkExtra,
                        shape: (u, v) => 1f + 0.22f * (float)Math.Cos(u * 5f * 2f * Pi + root0) * (float)Math.Exp(-v * H / (0.26f * scale)));
            Vector3 On(float y) => PointOn(trunk, (float)Math.Pow(Clamp01(y / (H * 0.97f)), 1.0 / 1.3));

            // gốc cành khô trên thân trơ
            for (int k = 0; !low && k < 4; k++)
            {
                float y = H * rnd.Range(0.2f, 0.48f), a = rnd.Range(0f, 6.283f), l = rnd.Range(0.25f, 0.6f) * scale;
                Vector3 at = On(y), o = new Vector3((float)Math.Cos(a), rnd.Range(-0.1f, 0.35f), (float)Math.Sin(a));
                Shapes.Tube(m, SceneryMat.Solid, new[] { at, at + o * l }, new[] { 0.03f * scale, 0.01f * scale }, 4, Shapes.Flat(Pal.Hex("#6B5D50")), capEnd: false, extra: barkExtra);
            }

            int n = low ? 9 : 15;
            void Tuft(Vector3 p, Vector3 dir, float size, float light, int cards)
            {
                for (int c = 0; c < cards; c++)
                {
                    Vector3 off = rnd.InSphere() * (size * 0.5f);
                    Vector3 face = Vector3.Normalize(dir * 0.55f + new Vector3(0f, 0.85f, 0f) + rnd.InSphere() * 0.6f);
                    Frame(face, rnd.Range(0f, 6.283f), out Vector3 right, out Vector3 up);
                    float h = size * rnd.Range(0.82f, 1.14f), k = light * rnd.Range(0.86f, 1.12f);
                    Leafage.Puff(m, p + off, right * h, up * h, WildCell.PineTuft, LeafCell.Tint(k * 1.02f, k, k * 0.92f), p - dir * size - new Vector3(0f, size * 0.7f, 0f), 0.55f, 0.36f);
                }
            }
            for (int b = 0; b < n; b++)
            {
                float u = (b + 0.5f) / n, y = Lerp(H * 0.52f, H * 0.955f, (float)Math.Pow(u, 0.92)), az = a0 + b * Golden + rnd.Range(-0.35f, 0.35f);
                float el = (Lerp(-4f, 50f, u) + rnd.Range(-9f, 9f)) * Pi / 180f, L = scale * (1.9f * (float)Math.Sqrt(1f - u * 0.94f) + 0.35f) * rnd.Range(0.72f, 1.16f);
                var dir = new Vector3((float)(Math.Cos(el) * Math.Cos(az)), (float)Math.Sin(el), (float)(Math.Cos(el) * Math.Sin(az)));
                Vector3 start = On(y);
                List<Vector3> path = Curve(start, dir, L, 0.22f, low ? 2 : 3, seed + b * 17, 0.18f * scale);
                var radii = new List<float>();
                for (int i = 0; i < path.Count; i++) radii.Add(Lerp(0.055f * (1f - 0.45f * u), 0.014f, i / (float)(path.Count - 1)) * scale);
                Shapes.Tube(m, SceneryMat.Solid, path, radii, low ? 3 : 4, bark, capEnd: false, windBase: 0.02f, windTip: 0.12f, extra: barkExtra);
                float light = Lerp(0.8f, 1.22f, u), size = (low ? 0.62f : 0.46f) * scale;
                Tuft(path[path.Count - 1], dir, size, light * 1.08f, low ? 2 : 3);
                if (L > 0.9f * scale) Tuft(PointOn(path, 0.7f) + new Vector3(0f, 0.12f * scale, 0f), dir, size * 0.92f, light * 0.9f, low ? 1 : 3);
                if (!low && L > 1.5f * scale) Tuft(PointOn(path, 0.42f) + new Vector3(0f, 0.12f * scale, 0f), dir, size * 0.8f, light * 0.74f, 2);
            }
            Tuft(trunk[tn], Vector3.UnitY, 0.52f * scale, 1.3f, low ? 2 : 4);
            tm.Height = H + 0.3f * scale;
            tm.CanopyCenter = new Vector3(0f, H * 0.74f, 0f);
            tm.CanopyRadius = 2.3f * scale;
            return tm;
        }

        // ------------------------------------------------------------------ sồi già

        private static readonly Vector3[] LimbPath =
        {
            new Vector3(0.15f, 2.1f, 0f), new Vector3(1.0f, 2.62f, 0.05f), new Vector3(2.0f, 2.9f, -0.06f), new Vector3(3.0f, 3.0f, 0.04f),
            new Vector3(4.0f, 3.12f, 0.1f), new Vector3(4.9f, 3.42f, -0.05f), new Vector3(5.6f, 3.9f, 0.05f),
        };
        private static readonly float[] LimbRadius = { 0.25f, 0.2f, 0.165f, 0.135f, 0.1f, 0.065f, 0.03f };

        /// <summary>Mặt dưới cành ngang của sồi già ở cách thân `along` (m, cỡ 1), trong khung cây (cành chạy theo +X): chỗ buộc dây xích đu, chuông gió.</summary>
        public static Vector3 GreatLimb(float along, float scale)
        {
            for (int i = 0; i + 1 < LimbPath.Length; i++)
            {
                Vector3 a = LimbPath[i], b = LimbPath[i + 1];
                if (along > b.X && i + 2 < LimbPath.Length) continue;
                float t = Clamp01((along - a.X) / (b.X - a.X));
                return (Vector3.Lerp(a, b, t) - new Vector3(0f, Lerp(LimbRadius[i], LimbRadius[i + 1], t), 0f)) * scale;
            }
            return LimbPath[0] * scale;
        }

        /// <summary>Sồi già đứng một mình: gốc to nổi rễ, 8 cành lớn xòe rộng, cành số 0 luôn nằm ngang theo +X. Cỡ 1 cao ~7,5 m, tán rộng ~11 m. Chỉ trồng vài cây.</summary>
        private static TreeModel BuildGreatOak(int seed, float scale)
        {
            Spec s = SpecOf(TreeKind.Oak);
            s.ClumpR = 1.02f;
            s.Cards = 13;
            s.CardSize = 1.22f;
            s.Leaf = new[] { LeafCell.Tint(1.02f, 1.02f, 0.95f), LeafCell.Tint(1.22f, 1.18f, 1.0f), LeafCell.Tint(1.42f, 1.32f, 1.05f) };
            var tm = new TreeModel { Kind = TreeKind.GreatOak, Mesh = new MeshData("Tree_GreatOak"), TrunkRadius = 0.5f * scale };
            MeshData m = tm.Mesh;
            var rnd = new SceneryRng(seed * 6151 + 5);
            var barkExtra = new Vector4(0.03f, 0f, 0.95f, Shapes.Grain);
            PaintFn oak = BarkPaint(TreeKind.Oak, s, seed);
            Vector4 moss = Pal.Hex("#5F7A35");
            PaintFn trunkPaint = (p, n) =>   // rêu bám nửa dưới thân, mặt trên rễ
            {
                Vector4 c = oak(p, n);
                float k = Smooth(0.45f, 0.75f, Noise3.Value(new Vector3((float)Math.Cos(p.X * 6.283f) * 2f, p.Y * 4f, (float)Math.Sin(p.X * 6.283f) * 2f + seed))) * Smooth(0.75f, 0.1f, p.Y);
                return Pal.WithA(Pal.Lerp(c, moss, 0.7f * k), 0f);
            };
            var trunk = new List<Vector3>();
            var tr = new List<float>();
            for (int i = 0; i <= 10; i++)
            {
                float t = (float)Math.Pow(i / 10f, 1.4), y = t * 2.75f * scale - (i == 0 ? 0.08f : 0f);
                trunk.Add(new Vector3(-0.12f * scale * t + 0.06f * scale * Wob(seed, t, 1), y, 0.06f * scale * Wob(seed, t, 2)));
                tr.Add(0.47f * scale * (1f - 0.22f * t) * (1f + 0.95f * (float)Math.Exp(-y / (0.28f * scale))));
            }
            float root0 = rnd.Range(0f, 6.28f);
            Shapes.Tube(m, SceneryMat.Solid, trunk, tr, 14, trunkPaint, extra: barkExtra,
                        shape: (u, v) => 1f + 0.4f * (float)Math.Cos(u * 6f * 2f * Pi + root0) * (float)Math.Exp(-v * 2.75f / 0.32f) + 0.07f * (float)Math.Cos(u * 4f * 2f * Pi + v * 6f + root0));

            var clumps = new List<KeyValuePair<Vector3, float>>();
            void Branch(IReadOnlyList<Vector3> path, float r0, float subLen, int subs, int id, bool high)
            {
                var pts = new List<Vector3>(path);
                Vector3 dir = Vector3.Normalize(pts[pts.Count - 1] - pts[0]);
                clumps.Add(new KeyValuePair<Vector3, float>(pts[pts.Count - 1] + new Vector3(0f, 0.15f * scale, 0f), s.ClumpR * scale * rnd.Range(0.92f, 1.12f)));
                for (int k = 0; k < subs; k++)
                {
                    float st = Lerp(high ? 0.62f : 0.4f, 0.9f, (k + rnd.Range(0.1f, 0.6f)) / subs);
                    Vector3 sp = PointOn(pts, st);
                    float turn = ((k + id) % 2 == 0 ? 1f : -1f) * rnd.Range(0.55f, 0.95f);
                    Vector3 sd = Vector3.Normalize(Vector3.Transform(dir, Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn)) + new Vector3(0f, high ? 0.75f : 0.4f, 0f));
                    List<Vector3> sub = Curve(sp, sd, subLen * scale * rnd.Range(0.75f, 1.1f), 0.25f, 3, seed + id * 11 + k * 5, 0.16f * scale);
                    float sr = Lerp(r0, 0.03f * scale, st) * 0.6f;
                    Shapes.Tube(m, SceneryMat.Solid, sub, new[] { sr, sr * 0.72f, sr * 0.45f, sr * 0.22f }, 5, oak, capEnd: false, windBase: 0.03f, windTip: 0.14f, extra: barkExtra);
                    clumps.Add(new KeyValuePair<Vector3, float>(sub[sub.Count - 1] + new Vector3(0f, 0.1f * scale, 0f), s.ClumpR * scale * rnd.Range(0.76f, 0.98f)));
                }
            }
            // cành ngang treo xích đu: lá chỉ mọc phía trên và đầu cành, dưới cành trống
            var limb = new List<Vector3>();
            var limbR = new List<float>();
            for (int i = 0; i < LimbPath.Length; i++)
            {
                limb.Add(LimbPath[i] * scale);
                limbR.Add(LimbRadius[i] * scale);
            }
            Shapes.Tube(m, SceneryMat.Solid, limb, limbR, 8, oak, capEnd: false, windTip: 0.06f, extra: barkExtra);
            Branch(limb, limbR[0], 1.5f, 4, 0, true);
            for (int b = 1; b < 8; b++)
            {
                bool high = b % 2 == 0;
                float az = b * 2f * Pi / 8f + rnd.Range(-0.18f, 0.18f), el = (high ? rnd.Range(44f, 58f) : rnd.Range(14f, 26f)) * Pi / 180f, len = (high ? rnd.Range(3.2f, 3.9f) : rnd.Range(3.9f, 4.7f)) * scale;
                var dir = new Vector3((float)(Math.Cos(el) * Math.Cos(az)), (float)Math.Sin(el), (float)(Math.Cos(el) * Math.Sin(az)));
                Vector3 start = PointOn(trunk, rnd.Range(0.82f, 0.98f));
                List<Vector3> path = Curve(start, dir, len, high ? 0.1f : 0.2f, 6, seed + b * 13, 0.45f * scale);
                float r0 = rnd.Range(0.19f, 0.25f) * scale;
                var radii = new List<float>();
                for (int i = 0; i < path.Count; i++) radii.Add(Lerp(r0, 0.035f * scale, (float)Math.Pow(i / (float)(path.Count - 1), 0.75)));
                Shapes.Tube(m, SceneryMat.Solid, path, radii, 7, oak, capEnd: false, windTip: 0.08f, extra: barkExtra);
                Branch(path, r0, 1.6f, 3, b, high);
            }
            Vector3 top = trunk[trunk.Count - 1];
            for (int k = 0; k < 4; k++)   // giữa tán
                clumps.Add(new KeyValuePair<Vector3, float>(top + new Vector3((float)Math.Cos(k * 1.57f + 0.6f) * 1.2f, 2.4f + 0.7f * (k % 2), (float)Math.Sin(k * 1.57f + 0.6f) * 1.2f) * scale, s.ClumpR * scale * 1.15f));

            Vector3 canopy = Vector3.Zero;
            foreach (var cl in clumps) canopy += cl.Key;
            canopy /= clumps.Count;
            float cr = 0f, height = 0f, low = float.MaxValue;
            foreach (var cl in clumps)
            {
                cr = Math.Max(cr, new Vector2(cl.Key.X - canopy.X, cl.Key.Z - canopy.Z).Length() + cl.Value);
                height = Math.Max(height, cl.Key.Y + cl.Value * s.ClumpFlat);
                low = Math.Min(low, cl.Key.Y - cl.Value * s.ClumpFlat);
            }
            tm.CanopyCenter = canopy;
            tm.CanopyRadius = cr;
            tm.Height = height;
            var crown = new Vector4(canopy, cr);
            int ci = 0;
            foreach (var cl in clumps) Clump(m, cl.Key, cl.Value, crown, (height - low) * 0.5f, s, seed * 37 + ci++, scale, null);
            return tm;
        }
    }
}
