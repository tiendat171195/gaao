using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Góc máy ở 1 chốn nhỏ: lùi, cao (m), lệch bên (độ); điểm nhìn nằm giữa bé và cảnh (`Blend` 0 = bé, 1 = cảnh), cao hơn đất `Up` m.</summary>
    public readonly struct NookFrame
    {
        public readonly float Dist, Height, Side, Blend, Up;

        public NookFrame(float dist, float height, float side, float blend, float up)
        {
            Dist = dist;
            Height = height;
            Side = side;
            Blend = blend;
            Up = up;
        }
    }

    /// <summary>
    /// Đồ ở 8 chốn nhỏ (23/12): chỗ treo, chỗ đặt + lưới của những món cử động được (xích đu, ống chuông, thuyền lá, viên đá, đèn đất).
    /// Cảnh tĩnh (<see cref="WalkScenery"/>) và phần nghịch (WalkNookView) cùng lấy số ở đây nên luôn khớp nhau.
    /// </summary>
    public static class WalkNookProps
    {
        /// <summary>Cỡ cây lớn: sồi già treo xích đu, cây cô đơn treo chuông gió.</summary>
        public static float OakScale(NookAct act) => act == NookAct.Swing ? 1f : 0.8f;

        public static WalkNook Nook(WalkMap m, NookAct act) => m.Nooks[(int)act];

        /// <summary>Hướng bé nhìn ở chốn nhỏ, và bên phải của hướng đó.</summary>
        public static Vector2 Dir(WalkNook k) => Vector2.Normalize(k.Look - k.At);
        public static Vector2 Right(Vector2 dir) => new Vector2(dir.Y, -dir.X);

        /// <summary>Góc máy từng chốn: đồ chơi trên cao (xích đu, chuông gió, giàn hoa) nhìn chếch lên, mặt ao nhìn chúi xuống.</summary>
        public static NookFrame Frame(NookAct act)
        {
            switch (act)
            {
                case NookAct.Swing: return new NookFrame(3.9f, 1.05f, 30f, 0.3f, 1.5f);
                case NookAct.Breathe: return new NookFrame(3.2f, 0.95f, 14f, 0.5f, 1f);
                case NookAct.Chimes: return new NookFrame(2.5f, 0.85f, 14f, 0.45f, 1.55f);
                case NookAct.Lamps: return new NookFrame(3f, 0.95f, 18f, 0.55f, 0.75f);
                case NookAct.Glow: return new NookFrame(3f, 0.9f, 18f, 0.55f, 0.8f);
                case NookAct.Cairn: return new NookFrame(3.6f, 2.15f, 20f, 0.7f, 0.55f);   // nhìn chúi xuống thung lũng hồ
                case NookAct.LeafBoat: return new NookFrame(2.7f, 1.5f, 14f, 0.45f, 0.2f);
                default: return new NookFrame(3.2f, 0.85f, 14f, 0.5f, 1.3f);
            }
        }

        /// <summary>Máy quay đứng ở đâu khi bé ngồi ở chốn nhỏ (sau lưng bé, lệch `Side` độ).</summary>
        public static Vector2 CameraAt(WalkNook k)
        {
            NookFrame f = Frame(k.Act);
            Vector2 d = Dir(k);
            float a = (float)Math.Atan2(d.X, d.Y) + f.Side * Pi / 180f;
            return k.At - new Vector2((float)Math.Sin(a), (float)Math.Cos(a)) * f.Dist;
        }

        private static Vector3 On(WalkMap m, Vector2 q, float dy = 0f) => new Vector3(q.X, m.Height(q.X, q.Y) + dy, q.Y);

        /// <summary>Điểm ở mặt dưới cành ngang của cây lớn, cách thân `along` m theo hướng `dir` (toạ độ cảnh).</summary>
        private static Vector3 Limb(WalkMap m, Vector2 tree, Vector2 dir, float scale, float along)
        {
            Vector3 p = TreeGen.GreatLimb(along / scale, scale);
            return new Vector3(tree.X + dir.X * p.X - dir.Y * p.Z, m.Height(tree.X, tree.Y) - 0.05f + p.Y, tree.Y + dir.Y * p.X + dir.X * p.Z);
        }

        // ------------------------------------------------------------------ xích đu

        /// <summary>Dây cách giữa ván (bé chưa đo được), mặt ván cách đất, chỗ dây tách đôi cách mặt ván (m).</summary>
        public const float SwingHalf = 0.33f, SwingSeat = 0.42f, SwingRing = 1.15f;

        /// <summary>Trục xích đu (giữa 2 mối buộc dưới cành), hướng cành, chiều dài dây tới mặt ván. `half` = dây cách giữa ván bao nhiêu.</summary>
        public static Vector3 SwingPivot(WalkMap m, out Vector2 along, out float rope, float half = SwingHalf)
        {
            WalkNook k = Nook(m, NookAct.Swing);
            along = Vector2.Normalize(k.At - m.OldOak);
            Vector3 a = Limb(m, m.OldOak, along, OakScale(NookAct.Swing), 3f - half), b = Limb(m, m.OldOak, along, OakScale(NookAct.Swing), 3f + half), c = (a + b) * 0.5f;
            rope = c.Y - m.Height(c.X, c.Z) - SwingSeat;
            return c;
        }

        /// <summary>
        /// Xích đu, gốc ở trục treo, ván nằm dọc trục X ở y = −rope. 26/12 (Dat: "bé ngồi xích đu ko vừa"): ván ghép nhiều thanh, sâu `deep` m theo khổ người
        /// của bé; mỗi bên 1 dây thừng xuống tới vòng nút rồi tách đôi ra 4 góc ván, nên đầu và thân bé nằm lọt giữa các dây.
        /// </summary>
        public static MeshData Swing(float rope, float half = SwingHalf, float deep = 0.6f)
        {
            var m = new MeshData("Swing");
            var wood = new Vector4(0.1f, 0f, 0.75f, 0f);
            int slats = Math.Max(2, (int)Math.Round(deep / 0.15f));
            float step = deep / slats, wide = 2f * half + 0.18f;
            for (int i = 0; i < slats; i++)
            {
                float z = (i + 0.5f) * step - 0.5f * deep, tone = 0.95f + 0.1f * ((i * 7) % 5) / 4f;
                PaintFn slat = (p, n) => Pal.Mul(Pal.Hex("#A9855A"), tone * (0.84f + 0.28f * Fbm(p.X * 3f + i * 3.7f, p.Y * 9f + p.Z * 14f, 2, 77)) * (n.Y < -0.5f ? 0.7f : 1f));
                Shapes.RoundedBox(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, -rope - 0.02f, z), new Vector3(wide, 0.04f, step - 0.008f), slat, 0.014f, wood);
            }
            PaintFn beam = (p, n) => Pal.Mul(Pal.Hex("#8E6B45"), 0.84f + 0.28f * Fbm(p.X * 9f, p.Y * 9f + p.Z * 4f, 2, 78));
            PaintFn hemp = (p, n) => Pal.Mul(Pal.Hex("#BFA277"), 0.8f + 0.3f * (float)Math.Sin((p.Y * 60f + p.X + p.Z * 20f) * 6.283f) * 0.5f);
            float ring = -rope + Math.Min(SwingRing, rope - 0.4f), foot = 0.5f * deep - 0.05f;
            void Knot(float x, float y, float z, float r) =>
                Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(x, y, z), new Vector3(r, r * 0.8f, r), 1, null, (p, n) => Pal.Mul(Pal.Hex("#B3966B"), 0.85f + 0.15f * n.Y));
            void Rope(Vector3 a, Vector3 b, float r, int seg, float sway)
            {
                var line = new List<Vector3>();
                var rad = new List<float>();
                for (int i = 0; i <= seg; i++)
                {
                    float t = i / (float)seg;
                    line.Add(Vector3.Lerp(a, b, t) + new Vector3(sway * (float)Math.Sin(t * Pi * 3f), 0f, 0f));
                    rad.Add(r);
                }
                Shapes.Tube(m, SceneryMat.Solid, line, rad, 6, hemp, true, true, 0f, 0f, new Vector4(0.02f, 0f, 0.4f, 0f));
            }
            foreach (float sg in new[] { -1f, 1f })
            {
                float x = sg * half;
                Shapes.RoundedBox(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(x, -rope - 0.057f, 0f), new Vector3(0.06f, 0.036f, deep - 0.03f), beam, 0f, wood);
                Rope(new Vector3(x, 0.06f, 0f), new Vector3(x, ring, 0f), 0.0135f, 7, 0.006f * sg);
                foreach (float y in new[] { 0f, 0.05f, ring + 0.012f, ring - 0.02f }) Knot(x, y, 0f, 0.03f);
                foreach (float sz in new[] { -1f, 1f })
                {
                    Rope(new Vector3(x, ring, 0f), new Vector3(x, -rope - 0.075f, sz * foot), 0.0105f, 3, 0f);
                    Knot(x, -rope + 0.012f, sz * foot, 0.022f);
                    Knot(x, -rope - 0.09f, sz * foot, 0.026f);
                }
            }
            return m;
        }

        // ------------------------------------------------------------------ chuông gió

        /// <summary>Số ống chuông + cách nhau (m): bày thành hàng ngang trước mặt bé cho dễ vuốt tay qua.</summary>
        public const int Chimes = 7;
        public const float ChimeGap = 0.165f;

        /// <summary>Chuông gió treo dưới cành ngang của cây cô đơn, ngay trước chỗ bé ngồi.</summary>
        public static Vector2 ChimesAt(WalkMap m)
        {
            WalkNook k = Nook(m, NookAct.Chimes);
            return k.At + Dir(k) * 1.0f;
        }

        /// <summary>Tâm thanh gỗ lũa treo ống chuông, `right` = chiều thanh gỗ (từ ống trầm tới ống bổng), `drop` = dây treo từ cành xuống.</summary>
        public static Vector3 ChimesBar(WalkMap m, out Vector2 right, out float drop)
        {
            Vector2 q = ChimesAt(m), d = q - m.LoneTree;
            Vector3 limb = Limb(m, m.LoneTree, Vector2.Normalize(d), OakScale(NookAct.Chimes), d.Length());
            right = Right(Dir(Nook(m, NookAct.Chimes)));
            float y = Math.Min(limb.Y - 0.3f, m.Height(q.X, q.Y) + 1.42f);
            drop = limb.Y - y;
            return new Vector3(q.X, y, q.Y);
        }

        public static float ChimeX(int i) => (i - (Chimes - 1) * 0.5f) * ChimeGap;
        public static float ChimeLength(int i) => 0.6f - 0.036f * i;

        /// <summary>Thanh gỗ lũa + 2 dây treo lên cành (gốc ở tâm thanh, X = chiều thanh).</summary>
        public static MeshData ChimeBar(float drop)
        {
            var m = new MeshData("ChimeBar");
            float half = (Chimes - 1) * 0.5f * ChimeGap + 0.12f;
            var line = new List<Vector3>();
            var r = new List<float>();
            for (int i = 0; i <= 10; i++)
            {
                float t = i / 5f - 1f;
                line.Add(new Vector3(t * half, 0.035f * (1f - t * t) + 0.012f * (float)Math.Sin(t * 7f), 0.014f * (float)Math.Sin(t * 5f + 1f)));
                r.Add(0.027f - 0.01f * Math.Abs(t) + 0.003f * (float)Math.Sin(i * 2.3f));
            }
            Shapes.Tube(m, SceneryMat.Solid, line, r, 8, (p, n) => Pal.Mul(Pal.Hex("#B4A48C"), 0.78f + 0.34f * Fbm(p.X * 5f, p.Y * 26f, 2, 41)), true, true, 0f, 0f, new Vector4(0.12f, 0f, 0.7f, 0f));
            foreach (float sg in new[] { -1f, 1f })
                Shapes.Tube(m, SceneryMat.Solid, new[] { new Vector3(sg * half * 0.62f, 0.02f, 0f), new Vector3(sg * half * 0.3f, drop * 0.55f, 0f), new Vector3(sg * 0.12f, drop + 0.05f, 0f) }, new[] { 0.006f, 0.006f, 0.006f }, 5,
                    Shapes.Flat(Pal.Hex("#A68B63")), true, true);
            for (int k = 0; k < 5; k++)   // vài chiếc lá khô buộc ở mối dây
                Shapes.Ico(m, SceneryMat.Solid, Shapes.Place(new Vector3((k - 2f) * 0.03f, 0.07f, 0f), k * 70f, 1f, 50f), new Vector3(0.012f, 0.004f, 0.034f), 1, null, Shapes.Flat(Pal.Hex(k % 2 == 0 ? "#8E7B45" : "#A8653A")));
            return m;
        }

        private static readonly string[] Glass = { "#4FA7C8", "#59B7A0", "#8CC26A", "#E2B75A", "#E08E5C", "#CF7A93", "#9A86C9" };

        /// <summary>Ống chuông thứ `i`: dây, hạt thủy tinh màu, ống đồng thau. Gốc ở chỗ buộc trên thanh gỗ, thả xuống −Y.</summary>
        public static MeshData Chime(int i)
        {
            var m = new MeshData("Chime" + i);
            const float line = 0.13f;
            float len = ChimeLength(i);
            Shapes.Tube(m, SceneryMat.Solid, new[] { Vector3.Zero, new Vector3(0f, -line, 0f) }, new[] { 0.003f, 0.003f }, 4, Shapes.Flat(Pal.Hex("#D8CDB6")));
            Vector4 glass = Pal.Hex(Glass[i % Glass.Length]);
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, -line * 0.5f, 0f), new Vector3(0.019f, 0.021f, 0.019f), 2, null, (p, n) => Pal.Mul(glass, 0.8f + 0.5f * Math.Max(0f, n.Y)), extra: new Vector4(0.95f, 0.35f, 0f, 0f));
            Vector4 brass = Pal.Lerp(Pal.Hex("#B98A46"), Pal.Hex("#D9B878"), i / (Chimes - 1f));
            var prof = new[] { new Vector2(0.012f, -line - len), new Vector2(0.0185f, -line - len), new Vector2(0.0185f, -line - len * 0.6f), new Vector2(0.0185f, -line - 0.012f), new Vector2(0.015f, -line - 0.002f), new Vector2(0f, -line) };
            Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.Identity, prof, 10, (p, n) => Pal.Mul(brass, 0.72f + 0.38f * Math.Max(0f, n.X * 0.6f + 0.4f) + 0.1f * (float)Math.Sin(p.Y * 40f)), new Vector4(0.92f, 0.06f, 0f, 0f));
            return m;
        }

        // ------------------------------------------------------------------ miếu mèo đá

        /// <summary>7 đèn đất xếp vòng cung trước miếu: mỗi lần ghé thắp thêm 1 ngọn, từ giữa ra 2 bên.</summary>
        public const int Lamps = 7;

        public static Vector3 LampAt(WalkMap m, int i)
        {
            WalkNook k = Nook(m, NookAct.Lamps);
            Vector2 f = Vector2.Normalize(k.At - k.Look), r = Right(f);
            float a = ((i + 1) / 2) * (i % 2 == 0 ? 1f : -1f) * 21f * Pi / 180f, d = 1.12f + 0.05f * (i % 3);
            return On(m, k.Look + f * ((float)Math.Cos(a) * d) + r * ((float)Math.Sin(a) * d));
        }

        /// <summary>1 đèn đất nung: chén nhỏ đầy dầu, tim bấc (ngọn lửa vẽ riêng).</summary>
        public static MeshData Lamp(int i)
        {
            var m = new MeshData("Lamp");
            Vector4 clay = Pal.Vary(Pal.Hex("#A5623F"), i * 0.35f - 1f, 0.02f, 0.1f);
            var prof = new[] { new Vector2(0f, 0f), new Vector2(0.036f, 0f), new Vector2(0.062f, 0.022f), new Vector2(0.07f, 0.046f), new Vector2(0.063f, 0.052f), new Vector2(0.054f, 0.04f), new Vector2(0f, 0.037f) };
            Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.Identity, prof, 14, (p, n) => p.Y > 0.03f && n.Y > 0.7f && p.X * p.X + p.Z * p.Z < 0.0031f ? Pal.Hex("#7A5424") : Pal.Mul(clay, 0.75f + 0.4f * p.Y / 0.05f), new Vector4(0.3f, 0f, 0f, 0f));
            Shapes.Tube(m, SceneryMat.Solid, new[] { new Vector3(0f, 0.03f, 0f), new Vector3(0.004f, 0.062f, 0f) }, new[] { 0.004f, 0.003f }, 5, Shapes.Flat(Pal.Hex("#3A2C20")));
            return m;
        }

        // ------------------------------------------------------------------ nấm sáng

        /// <summary>Nấm phát sáng quanh gốc cây rỗng: dọc (từ thân cây ra phía bé), ngang, cỡ. Mỗi cây 1 nốt nhạc.</summary>
        private static readonly Vector3[] GlowSpots =
        {
            new Vector3(0.05f, -0.24f, 0.12f), new Vector3(0.12f, 0.2f, 0.15f), new Vector3(0.42f, -0.06f, 0.09f), new Vector3(0.98f, -0.92f, 0.16f), new Vector3(1.2f, -0.68f, 0.1f),
            new Vector3(1.0f, 0.95f, 0.15f), new Vector3(1.26f, 0.74f, 0.11f), new Vector3(1.62f, -1.12f, 0.11f), new Vector3(1.72f, 1.22f, 0.13f), new Vector3(2.0f, -0.82f, 0.09f), new Vector3(2.16f, 0.98f, 0.1f),
        };

        public static int GlowCaps => GlowSpots.Length;

        /// <summary>Đỉnh mũ nấm thứ `i` + cỡ (bề rộng mũ, m).</summary>
        public static Vector3 GlowCap(WalkMap m, int i, out float size)
        {
            WalkNook k = Nook(m, NookAct.Glow);
            Vector2 f = Vector2.Normalize(k.At - k.Look), r = Right(f);
            size = GlowSpots[i].Z;
            return On(m, k.Look + f * GlowSpots[i].X + r * GlowSpots[i].Y, size * 1.05f);
        }

        /// <summary>1 cây nấm sáng (gốc ở chân): cuống trắng ngà, mũ chuông xanh ngọc trong mờ, đốm nhạt.</summary>
        public static MeshData GlowMushroom(int seed, float size)
        {
            var m = new MeshData("GlowMushroom");
            float h = size * 1.05f, r = size * 0.5f, lean = (Rand(seed, 3, 611) - 0.5f) * 0.3f * size;
            Vector4 cap = Pal.Lerp(Pal.Hex("#7FE0CF"), Pal.Hex("#A9E8B4"), Rand(seed, 4, 611)), stem = Pal.Hex("#E9E6D2");
            Shapes.Tube(m, SceneryMat.Solid, new[] { new Vector3(-lean, -0.02f, 0f), new Vector3(-lean * 0.3f, h * 0.45f, 0f), new Vector3(0f, h * 0.82f, 0f) }, new[] { size * 0.13f, size * 0.09f, size * 0.075f }, 8,
                (p, n) => Pal.Mul(stem, 0.7f + 0.35f * p.Y), extra: new Vector4(0.25f, 0.25f, 0f, 0f));
            Matrix4x4 xf = Shapes.Place(new Vector3(0f, h * 0.62f, 0f), seed * 47f, 1f, 6f * (Rand(seed, 5, 611) - 0.5f));
            var prof = new[] { new Vector2(r * 0.18f, h * 0.17f), new Vector2(r * 0.7f, h * 0.06f), new Vector2(r * 0.98f, 0f), new Vector2(r, h * 0.05f), new Vector2(r * 0.86f, h * 0.2f), new Vector2(r * 0.55f, h * 0.33f), new Vector2(r * 0.2f, h * 0.39f), new Vector2(0f, h * 0.395f) };
            Shapes.Lathe(m, SceneryMat.Solid, xf, prof, 14, (p, n) =>
            {
                float a = (float)Math.Atan2(p.Z, p.X), spot = Smooth(0.62f, 0.7f, Fbm(a * 2.2f + seed, p.Y / size * 9f, 2, 613));
                Vector4 c = n.Y < 0f ? Pal.Lerp(cap, Vector4.One, 0.25f + 0.2f * (float)Math.Sin(a * 22f)) : Pal.Lerp(cap, Pal.Hex("#F1FFF4"), spot * 0.7f);
                return Pal.Mul(c, 0.8f + 0.3f * Math.Max(0f, n.Y));
            }, new Vector4(0.5f, 0.95f, 0f, 0f));
            return m;
        }

        // ------------------------------------------------------------------ chồng đá

        /// <summary>Chồng đá ở mỏm đá mây: đá đế có sẵn, mỗi lần ghé bé đặt thêm 1 viên (tối đa 7).</summary>
        public const int Stones = 7;
        private static readonly Vector3[] StoneSize =
        {
            new Vector3(0.5f, 0.17f, 0.42f), new Vector3(0.42f, 0.15f, 0.36f), new Vector3(0.36f, 0.14f, 0.31f), new Vector3(0.3f, 0.12f, 0.27f),
            new Vector3(0.24f, 0.11f, 0.22f), new Vector3(0.19f, 0.09f, 0.17f), new Vector3(0.14f, 0.085f, 0.13f),
        };

        public static Vector2 CairnAt(WalkMap m)
        {
            WalkNook k = Nook(m, NookAct.Cairn);
            Vector2 d = Dir(k);
            return k.At + d * 1.45f - Right(d) * 0.62f;
        }

        /// <summary>Mặt trên đá đế của chồng đá (toạ độ cảnh).</summary>
        public static Vector3 CairnBase(WalkMap m) => On(m, CairnAt(m), 0.17f);

        /// <summary>Đáy viên thứ `i` khi đã đặt lên chồng.</summary>
        public static Vector3 StoneAt(WalkMap m, int i)
        {
            Vector3 p = CairnBase(m);
            for (int k = 0; k < i; k++) p.Y += StoneSize[k].Y * 0.86f;
            return p + new Vector3((Rand(i, 1, 617) - 0.5f) * 0.03f, 0f, (Rand(i, 2, 617) - 0.5f) * 0.03f);
        }

        public static MeshData Stone(int i) => RockGen.Rock(41 + i * 3, StoneSize[i], 0.12f, 0f, false, i < 3 ? 5 : 4);

        // ------------------------------------------------------------------ thuyền lá

        /// <summary>
        /// Khóm sen nở trên ao (góc quanh tâm ao, phần bán kính): cảnh trồng ở đây, thuyền lá tìm tới đây. 3 khóm đầu gần giữa ao, mấy khóm sau thành vạt ở mép xa + hai bên.
        /// </summary>
        private static readonly Vector2[] Lotus =
        {
            new Vector2(0.75f, 0.42f), new Vector2(2.1f, 0.52f), new Vector2(4.5f, 0.5f), new Vector2(5.7f, 0.66f), new Vector2(0.12f, 0.78f), new Vector2(1.35f, 0.8f), new Vector2(5.05f, 0.82f),
            new Vector2(2.6f, 0.8f), new Vector2(3.95f, 0.76f),
        };

        /// <summary>Thuyền ghé đủ chừng này khóm thì cả ao cùng nở.</summary>
        public const int LotusGoal = 3;

        public static int LotusCount => Lotus.Length;

        public static Vector2 LotusAt(WalkMap m, int i) =>
            m.PondCenter + new Vector2((float)Math.Cos(Lotus[i].X), (float)Math.Sin(Lotus[i].X)) * (m.PondRadius * Lotus[i].Y);

        /// <summary>Chỗ thả thuyền: mặt nước ngay đầu cầu ao.</summary>
        public static Vector3 BoatAt(WalkMap m)
        {
            WalkDeck d = m.Decks[0];
            Vector2 q = d.B + Vector2.Normalize(d.B - d.A) * 0.5f;
            return new Vector3(q.X, m.PondLevel, q.Y);
        }

        /// <summary>Thuyền lá: lá sen non gập làm thuyền, cánh hoa hồng làm buồm, mẩu nến nhỏ. Mũi thuyền +Z, đáy ở y = −0,012 (chìm nhẹ).</summary>
        public static MeshData Boat()
        {
            var m = new MeshData("LeafBoat");
            Vector4 leaf = Pal.Hex("#6E9A3C"), rib = Pal.Hex("#B9CF7A"), under = Pal.Hex("#8DAE5E");
            Sheet(m, 10, 8, (u, v) =>
            {
                float a = u * 2f - 1f, b = v * 2f - 1f, w = 0.088f * (float)Math.Pow(1f - Math.Pow(Math.Abs(a), 2.4), 0.6);
                return new Vector3(b * w, -0.012f + 0.062f * (float)Math.Pow(Math.Abs(b), 1.7) * (1f - 0.35f * a * a) + 0.075f * (float)Math.Pow(Math.Abs(a), 3.2), a * 0.2f);
            }, (u, v, top) =>
            {
                float b = Math.Abs(v * 2f - 1f), vein = Smooth(0.05f, 0f, b) + 0.5f * Smooth(0.86f, 1f, (float)Math.Cos((u * 9f - b * 1.4f) * 6.283f));
                return Pal.Lerp(Pal.Mul(top ? leaf : under, 0.86f + 0.2f * b), rib, Clamp01(vein) * 0.7f);
            }, new Vector4(0.35f, 0f, 0f, 0f));
            Vector4 pink = Pal.Hex("#F3A9BF"), pale = Pal.Hex("#FFF3F1");
            Sheet(m, 7, 6, (u, v) =>   // buồm = 1 cánh sen dựng, khum về phía mũi thuyền
            {
                float b = v * 2f - 1f, w = 0.05f * (float)Math.Pow(Math.Sin(Math.PI * Math.Min(0.985, 0.12 + 0.88 * u)), 0.75) * (u > 0.9f ? 0.8f : 1f);
                return new Vector3(b * w, 0.005f + u * 0.17f, 0.045f - 0.05f * (float)Math.Sin(u * 2.4) - 0.028f * b * b);
            }, (u, v, top) => Pal.Lerp(pale, pink, Clamp01(0.15f + 0.85f * u * u + 0.12f * (float)Math.Sin(v * 40f) * u)), new Vector4(0.2f, 0.12f, 0f, 0f));
            Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, -0.006f, -0.055f), new[] { new Vector2(0.016f, 0f), new Vector2(0.016f, 0.032f), new Vector2(0.012f, 0.036f), new Vector2(0f, 0.034f) }, 10, Shapes.Flat(Pal.Hex("#F6EBD2")), new Vector4(0.3f, 0.2f, 0f, 0f));
            return m;
        }

        /// <summary>Đỉnh mẩu nến trên thuyền (trong khung của thuyền).</summary>
        public static readonly Vector3 BoatCandle = new Vector3(0f, 0.045f, -0.055f);

        /// <summary>Tấm mỏng 2 mặt theo hàm điểm (u, v): lá, cánh hoa.</summary>
        private static void Sheet(MeshData m, int nu, int nv, Func<float, float, Vector3> at, Func<float, float, bool, Vector4> color, Vector4 extra)
        {
            foreach (bool top in new[] { true, false })
            {
                int first = m.VertexCount;
                for (int i = 0; i <= nu; i++)
                    for (int j = 0; j <= nv; j++)
                    {
                        float u = i / (float)nu, v = j / (float)nv;
                        const float e = 0.01f;
                        Vector3 p = at(u, v), du = at(Math.Min(1f, u + e), v) - at(Math.Max(0f, u - e), v), dv = at(u, Math.Min(1f, v + e)) - at(u, Math.Max(0f, v - e)), n = Vector3.Cross(du, dv);
                        n = n.LengthSquared() > 1e-14f ? Vector3.Normalize(n) : Vector3.UnitY;
                        m.AddVertex(p + (top ? n : -n) * 0.0012f, top ? n : -n, color(u, v, top), new Vector2(u, v), extra);
                    }
                for (int i = 0; i < nu; i++)
                    for (int j = 0; j < nv; j++)
                    {
                        int a = first + i * (nv + 1) + j, b = a + nv + 1;
                        if (top) m.AddQuad(SceneryMat.Solid, a, b, b + 1, a + 1);
                        else m.AddQuad(SceneryMat.Solid, a, a + 1, b + 1, b);
                    }
            }
        }

        // ------------------------------------------------------------------ giàn hoa tím

        /// <summary>Tâm giàn tử đằng (bé ngồi ngay lối vào, giàn chạy dài về phía trước).</summary>
        public static Vector2 PergolaAt(WalkMap m)
        {
            WalkNook k = Nook(m, NookAct.Petals);
            return k.At + Dir(k) * 1.1f;
        }
    }

    public static partial class WalkScenery
    {
        private sealed partial class Builder
        {
            /// <summary>Đồ tĩnh ở 8 chốn nhỏ (món cử động được do WalkNookView dựng).</summary>
            private void NookStructures()
            {
                foreach (WalkNook k in _m.Nooks)
                {
                    Vector2 d = WalkNookProps.Dir(k), r = WalkNookProps.Right(d);
                    switch (k.Act)
                    {
                        case NookAct.Breathe:
                        case NookAct.Chimes: Slab(k.At, 1.0f); break;   // phiến đá phẳng bé ngồi
                        case NookAct.Lamps: Shrine(k, d, r); break;
                        case NookAct.Glow: HollowTree(k, d); break;
                        case NookAct.Cairn: Ledge(k, d, r); break;
                        case NookAct.Petals: Pergola(d); break;
                    }
                }
            }

            /// <summary>
            /// "Sân khấu" của chốn nhỏ: quanh chỗ bé ngồi, từ máy quay tới bé, từ bé tới món để ngắm. Cây cao (cỏ hồng, lau, dương xỉ) không mọc vào, khỏi che bé.
            /// </summary>
            private bool OnStage(Vector2 q, float tall)
            {
                foreach (WalkNook k in _m.Nooks)
                    if (Vector2.DistanceSquared(q, k.At) < 60f && (Vector2.Distance(q, k.At) < 1f + tall || SegmentDistance(q, k.At, WalkNookProps.CameraAt(k), out _) < 0.7f + tall ||
                                                                   SegmentDistance(q, k.At, k.Look, out _) < 0.4f + tall)) return true;
                return false;
            }

            /// <summary>Hoa cỏ riêng của từng chốn nhỏ: khung hoa 2 bên, khe giữa để trống mà ngắm.</summary>
            private void NookPlants()
            {
                foreach (WalkNook k in _m.Nooks)
                {
                    Vector2 d = WalkNookProps.Dir(k), r = WalkNookProps.Right(d), at = k.At, lk = k.Look;
                    switch (k.Act)
                    {
                        case NookAct.Swing:   // đồng hoa trước xích đu, thấp dần vào giữa
                            Drift(ClumpKind.Mix, at + d * 3.4f, r, 7f, 1.6f, 26);
                            Drift(ClumpKind.Cosmos, at + d * 5.2f + r * 2.7f, d, 7f, 3.2f, 34, 1.15f);
                            Drift(ClumpKind.Poppy, at + d * 6f - r * 2.9f, d, 7f, 3.2f, 34, 1.15f);
                            Drift(ClumpKind.Lavender, at + d * 7.5f, r, 8f, 2f, 30, 1.2f);
                            Patch(ClumpKind.Dandelion, at + d * 2.2f - r * 0.8f, 1.5f, 12);
                            break;
                        case NookAct.Breathe:   // mép vũng thác: đá cuội, diên vĩ, dương xỉ
                            foreach ((float f, float s, float sz) in new[] { (1.1f, -0.5f, 0.34f), (0.5f, -1.0f, 0.26f), (1.9f, 0.6f, 0.44f), (2.3f, 0.95f, 0.3f), (-0.3f, -1.5f, 0.4f), (-1.3f, -2f, 0.5f) })
                                Rock(at + d * f + r * s, sz, 0.8f, 0.6f, 0.35f, false);
                            Patch(ClumpKind.Iris, at + d * 1.9f + r * 1.5f, 0.9f, 8);
                            Patch(ClumpKind.Hosta, at + r * 1.6f, 0.9f, 7);
                            Patch(ClumpKind.Clover, at, 1.5f, 8);
                            break;
                        case NookAct.Chimes:
                            Patch(ClumpKind.Mix, at + d * 0.6f, 1.7f, 12, 0.9f);
                            Patch(ClumpKind.Clover, at, 1.4f, 8);
                            break;
                        case NookAct.Lamps:   // rêu + dương xỉ ôm quanh miếu, lá phong rụng trên sân sỏi
                            for (int sg = -1; sg <= 1; sg += 2)
                            {
                                Drift(ClumpKind.Bracken, lk + r * (sg * 1.75f) + d * 0.3f, d, 3.4f, 1.1f, 12, 1.1f);
                                Drift(ClumpKind.Fern, lk + r * (sg * 1.35f) - d * 0.7f, d, 2f, 0.6f, 7, 0.9f);
                            }
                            Drift(ClumpKind.Bracken, lk + d * 1.4f, r, 3.4f, 1.2f, 14, 1.2f);
                            Patch(ClumpKind.Moss, lk, 1.7f, 9);
                            Patch(ClumpKind.MapleLeaves, lk - d * 0.6f + r * 0.8f, 1.9f, 14, 0.9f);
                            break;
                        case NookAct.Glow:   // hốc tối đầy dương xỉ, rêu
                            for (int sg = -1; sg <= 1; sg += 2)
                            {
                                Drift(ClumpKind.Bracken, lk + r * (sg * 1.9f) - d * 0.2f, d, 3f, 1.2f, 14, 1.15f);
                                Drift(ClumpKind.Hosta, lk + r * (sg * 1.35f) - d * 1f, d, 1.6f, 0.5f, 5, 0.9f);
                            }
                            Drift(ClumpKind.Bracken, lk + d * 1.7f, r, 4f, 1.4f, 14, 1.25f);
                            Patch(ClumpKind.Moss, lk - d * 0.9f, 1.5f, 12);
                            for (int i = 0; i < 7; i++) Mushroom(lk - d * _rnd.Range(-0.6f, 0.4f) + r * ((i % 2 == 0 ? 1f : -1f) * _rnd.Range(1.05f, 1.5f)), _rnd.Range(0.9f, 1.5f));
                            break;
                        case NookAct.Cairn:   // khe đá: cỏ hồng thấp, bồ công anh
                            Patch(ClumpKind.Dandelion, at + d * 1.2f + r * 1.3f, 1.3f, 9);
                            Patch(ClumpKind.Muhly, at + d * 2.4f - r * 2.6f, 1f, 5, 0.85f);
                            Patch(ClumpKind.Muhly, at + d * 2.2f + r * 2.9f, 1f, 5, 0.85f);
                            Patch(ClumpKind.Mix, at - d * 0.4f - r * 1.7f, 1f, 7);
                            break;
                        case NookAct.LeafBoat:
                            Patch(ClumpKind.Iris, k.Point(1.8f, out _) + r * 1f, 0.8f, 5);
                            break;
                        case NookAct.Petals:   // luống hoa tím hồng 2 bên giàn + phía cuối lối
                            Vector2 c = WalkNookProps.PergolaAt(_m);
                            for (int sg = -1; sg <= 1; sg += 2)
                            {
                                Drift(ClumpKind.Lavender, c + r * (sg * 1.75f), d, 4.2f, 0.6f, 16, 1.05f);
                                Drift(sg > 0 ? ClumpKind.Iris : ClumpKind.Lupine, c + r * (sg * 2.45f), d, 4.6f, 0.9f, 18, 1.15f);
                            }
                            Drift(ClumpKind.Mix, c + d * 3.3f, r, 5f, 1.4f, 18);
                            Drift(ClumpKind.Lupine, c + d * 4.9f + r * 1.7f, r, 3.4f, 1.6f, 14, 1.2f);
                            Drift(ClumpKind.Lavender, c + d * 4.9f - r * 1.7f, r, 3.4f, 1.6f, 14, 1.2f);
                            Bush(c + d * 6.6f - r * 2.2f, 0.8f, Pal.Hex("#A99BE2"));
                            Bush(c + d * 7f + r * 0.4f, 0.9f, Pal.Hex("#F2A6C2"));
                            Bush(c + d * 6.5f + r * 2.9f, 0.8f, Pal.Hex("#8EA8E6"));
                            Patch(ClumpKind.VioletPetals, c, 1.9f, 26);
                            break;
                    }
                }
            }

            private void Slab(Vector2 q, float size) =>
                Add(new SceneryItem { Kind = PropKind.SteppingStone, Slot = "Stone_Step", Seed = _seed++, Pos = G(q, -0.008f), Yaw = _rnd.Range(0f, 360f), Scale = size }, 0f);

            private void Shrine(WalkNook k, Vector2 d, Vector2 r)
            {
                Vector2 q = k.Look;
                if (Has("Walk_CatShrine")) Place("Walk_CatShrine", G(q, -0.03f), WalkPlacement.YawFacing(-d));
                else
                {
                    Begin("WalkShrine");
                    float yaw = (float)Math.Atan2(-r.Y, r.X);
                    PaintFn stone = (p, n) => Pal.Lerp(Pal.Mul(Pal.Hex("#98948A"), 0.8f + 0.3f * Fbm(p.X * 6f, p.Y * 6f + p.Z * 5f, 2, 63)), Pal.Hex("#6D8040"), n.Y > 0.6f ? 0.6f : 0.12f);
                    void Box(float x, float y, float z, float sx, float sy, float sz) =>
                        Shapes.RoundedBox(_st, SceneryMat.Solid, Matrix4x4.CreateTranslation(x, y, z) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(G(q)), new Vector3(sx, sy, sz), stone, 0.02f);
                    Box(0f, 0.05f, 0f, 1.1f, 0.14f, 0.95f);
                    Box(0f, 0.17f, 0f, 0.86f, 0.12f, 0.74f);
                    Box(-0.27f, 0.5f, 0.05f, 0.08f, 0.6f, 0.5f);
                    Box(0.27f, 0.5f, 0.05f, 0.08f, 0.6f, 0.5f);
                    Box(0f, 0.5f, 0.28f, 0.6f, 0.6f, 0.08f);
                    Box(0f, 0.86f, 0.05f, 0.98f, 0.12f, 0.88f);
                    Box(0f, 0.98f, 0.05f, 0.6f, 0.14f, 0.54f);
                    Box(0f, 1.1f, 0.05f, 0.26f, 0.12f, 0.24f);
                    Box(0f, 0.38f, 0f, 0.2f, 0.3f, 0.2f);
                    Box(0f, 0.6f, -0.02f, 0.18f, 0.16f, 0.16f);
                }
                Block(q, 0.62f);
                Shade(q, 1.1f, 0.4f);
                Begin("WalkLamps");
                for (int i = 0; i < WalkNookProps.Lamps; i++) _st.Append(WalkNookProps.Lamp(i), Matrix4x4.CreateTranslation(WalkNookProps.LampAt(_m, i)));
                for (int i = 1; i <= 3; i++) Slab(k.At + d * (0.72f * i - 0.35f) + r * _rnd.Range(-0.12f, 0.12f), _rnd.Range(0.5f, 0.62f));   // đá lát dẫn tới miếu
                Tree(q + d * 1.9f + r * 1.5f, TreeKind.Maple, 1.1f);
                Tree(q + d * 2.3f - r * 1.9f, TreeKind.TallPine, 1.3f, 0.45f);
                foreach (float sg in new[] { -1f, 1f }) Rock(q + d * _rnd.Range(0.5f, 0.9f) + r * (sg * _rnd.Range(1.05f, 1.35f)), _rnd.Range(0.5f, 0.8f), 0f, 0.95f, 0.3f, true);
            }

            private void HollowTree(WalkNook k, Vector2 d)
            {
                Vector2 q = k.Look;
                if (Has("Walk_HollowTree")) Place("Walk_HollowTree", G(q, -0.04f), WalkPlacement.YawFacing(-d));
                else
                {
                    Begin("WalkHollowTree");
                    PaintFn bark = (p, n) => Pal.Mul(Pal.Hex("#6B5743"), 0.7f + 0.5f * Fbm(p.X * 40f, p.Y * 5f, 2, 71));
                    Shapes.Tube(_st, SceneryMat.Solid, new[] { G(q, -0.1f), G(q, 0.4f), G(q, 1.2f), G(q, 1.9f) }, new[] { 1.05f, 0.78f, 0.68f, 0.66f }, 16, bark, extra: new Vector4(0.03f, 0f, 0.95f, 0.06f));
                    Vector2 f = q - d * 0.8f;
                    Shapes.Ico(_st, SceneryMat.Solid, Matrix4x4.CreateTranslation(G(f, 0.42f)), new Vector3(0.34f, 0.55f, 0.34f), 2, null, Shapes.Flat(Pal.Hex("#231912")));
                }
                Block(q, 0.85f);
                Shade(q, 1.8f, 0.5f);
            }

            /// <summary>Mỏm đá nhô ra ngắm thung lũng: đá phẳng thấp 2 bên, giữa trống, đá đế của chồng đá.</summary>
            private void Ledge(WalkNook k, Vector2 d, Vector2 r)
            {
                foreach ((float f, float s, float sz, float tall) in new[] { (2.5f, -1.5f, 1.5f, 0.42f), (2.3f, 1.75f, 1.3f, 0.4f), (3.3f, 0.3f, 1.7f, 0.3f), (1.5f, 2.3f, 0.75f, 0.6f), (1.6f, -2.2f, 0.8f, 0.6f), (3.1f, -2.6f, 0.9f, 0.5f), (0.1f, 1.5f, 0.42f, 0.6f) })
                    Rock(k.At + d * f + r * s, sz, 0f, 0.6f, 0.34f, sz > 0.6f, tall);
                Vector2 c = WalkNookProps.CairnAt(_m);
                Begin("WalkCairn");
                _st.Append(RockGen.Rock(37, new Vector3(0.74f, 0.23f, 0.64f), 0.35f, 0f, false, 5), Matrix4x4.CreateTranslation(G(c, -0.06f)));
                foreach ((float x, float z, float sz) in new[] { (0.46f, -0.2f, 0.17f), (0.5f, 0.06f, 0.12f), (-0.44f, -0.28f, 0.14f), (0.36f, -0.42f, 0.1f), (-0.5f, 0.02f, 0.1f), (0.6f, -0.32f, 0.09f) })   // mấy viên cuội chờ xếp
                    _st.Append(RockGen.Rock(60 + (int)(sz * 100f), new Vector3(sz, sz * 0.55f, sz * 0.85f), 0.1f, 0f, false, 3), Shapes.Place(G(c + r * x + d * z, -0.012f), sz * 3000f));
                Block(c, 0.36f);
                Shade(c, 0.6f, 0.35f);
            }

            private void Pergola(Vector2 d)
            {
                Vector2 c = WalkNookProps.PergolaAt(_m), r = WalkNookProps.Right(d);
                Vector3 o = G(c), fx = new Vector3(r.X, 0f, r.Y), fz = new Vector3(d.X, 0f, d.Y), up = Vector3.UnitY;
                const float top = 2.4f;
                if (Has("Walk_Pergola")) Place("Walk_Pergola", o - up * 0.02f, WalkPlacement.YawFacing(-d));
                else
                {
                    Begin("WalkPergola");
                    float yaw = (float)Math.Atan2(-r.Y, r.X);
                    void Beam(float x, float y, float z, float sx, float sy, float sz) =>
                        Shapes.RoundedBox(_st, SceneryMat.Solid, Matrix4x4.CreateTranslation(x, y, z) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(o), new Vector3(sx, sy, sz), Wood(StructureGen.WoodRail, _seed++), 0f, WoodExtra);
                    foreach (float x in new[] { -1.12f, 1.12f })
                    {
                        foreach (float z in new[] { -1.25f, 1.25f }) Beam(x, 1.1f, z, 0.13f, 2.24f, 0.13f);
                        Beam(x, 2.27f, 0f, 0.09f, 0.15f, 3.5f);
                    }
                    for (int i = 0; i < 7; i++) Beam(0f, top, -1.5f + i * 0.5f, 2.9f, 0.12f, 0.065f);
                }
                foreach (float x in new[] { -1.12f, 1.12f })
                    foreach (float z in new[] { -1.25f, 1.25f }) Block(c + r * x + d * z, 0.12f);
                Shade(c, 2.2f, 0.32f);
                // chùm hoa rủ: dày ở mép giàn, ngắn dần vào giữa cho bé đi qua
                var bloom = new MeshData("Wisteria") { LeafMat = SceneryMat.Wild };
                var leaves = new MeshData("WisteriaLeaves");
                for (int iz = 0; iz < 9; iz++)
                    for (int ix = 0; ix < 8; ix++)
                    {
                        float x = -1.33f + ix * 0.38f + _rnd.Range(-0.12f, 0.12f), z = -1.66f + iz * 0.415f + _rnd.Range(-0.13f, 0.13f);
                        float mid = Smooth(1.05f, 0.35f, Math.Abs(x)), len = Lerp(_rnd.Range(0.62f, 0.95f), _rnd.Range(0.34f, 0.5f), mid) * (iz == 0 || iz == 8 ? 0.9f : 1f);
                        if (_rnd.Chance(0.12f)) continue;
                        Vector3 a = fx * x + fz * z + up * (top + 0.02f), sway = fx * _rnd.Range(-0.05f, 0.05f) + fz * _rnd.Range(-0.05f, 0.05f);
                        var path = new[] { a, a - up * (len * 0.34f) + sway * 0.4f, a - up * (len * 0.68f) + sway * 0.8f, a - up * len + sway };
                        Vector4 t = _rnd.Chance(0.2f) ? LeafCell.Tint(1.28f, 1.22f, 1.2f) : LeafCell.Tint(_rnd.Range(1f, 1.16f), _rnd.Range(0.94f, 1.06f), _rnd.Range(1.04f, 1.18f));
                        float ang = _rnd.Range(0f, Pi), w = 0.2f + 0.12f * len;
                        for (int q = 0; q < 2; q++)
                        {
                            float b = ang + q * Pi * 0.5f;
                            Leafage.Ribbon(bloom, path, fx * (float)Math.Cos(b) + fz * (float)Math.Sin(b), w, WildCell.Wisteria, Pal.Mul(t, 0.92f), t, 0.05f, 0.55f, up * 0.5f - fz * 0.5f, hang: true);
                        }
                    }
                for (int i = 0; i < 104; i++)   // tán lá non phủ trên giàn, tràn ra mép
                {
                    float x = _rnd.Range(-1.62f, 1.62f), z = _rnd.Range(-1.9f, 1.9f), rim = Math.Max(Math.Abs(x) / 1.5f, Math.Abs(z) / 1.8f);
                    Vector3 p = fx * x + fz * z + up * (top + 0.2f + _rnd.Range(-0.04f, 0.16f) - 0.2f * Smooth(0.85f, 1.1f, rim));
                    float a = _rnd.Range(0f, 6.283f), sz = _rnd.Range(0.24f, 0.36f), k = _rnd.Range(0.9f, 1.2f);
                    Vector3 u = fx * (float)Math.Cos(a) + fz * (float)Math.Sin(a), v = Vector3.Normalize(Vector3.Cross(u, up)) + up * _rnd.Range(-0.35f, 0.35f);
                    Leafage.Puff(leaves, p, u * sz, v * sz, i % 3 == 0 ? LeafCell.Ivy : LeafCell.Small, LeafCell.Tint(k * 1.12f, k * 1.14f, k * 0.8f), p - up * 0.9f - (fx * x + fz * z) * 0.4f, 0.35f, 0.3f);
                }
                Mesh(bloom, o, false);
                Mesh(leaves, o, false);
            }

            /// <summary>Cầu ao: sàn ván thô bắc từ bờ ra mặt nước, 3 đôi cọc, đầu cầu để trống cho bé ngồi thả thuyền lá.</summary>
            private void Pier(WalkDeck d)
            {
                Begin("WalkPier");
                Vector2 v = d.B - d.A;
                float len = v.Length();
                Vector2 dir = v / len, side = new Vector2(-dir.Y, dir.X);
                float yaw = (float)Math.Atan2(-dir.Y, dir.X);
                int planks = (int)(len / 0.2f);
                for (int i = 0; i < planks; i++)
                {
                    float u = (i + 0.5f) * len / planks;
                    Vector2 q = d.A + dir * u + side * _rnd.Range(-0.03f, 0.03f);
                    Matrix4x4 xf = Matrix4x4.CreateRotationY(yaw + _rnd.Range(-0.025f, 0.025f)) * Matrix4x4.CreateTranslation(new Vector3(q.X, d.Y - 0.025f + _rnd.Range(-0.006f, 0.006f), q.Y));
                    Shapes.RoundedBox(_st, SceneryMat.Solid, xf, new Vector3(0.18f, 0.05f, d.Width * _rnd.Range(0.95f, 1.06f)), Wood(Pal.Vary(StructureGen.WoodRail, _rnd.Range(-0.6f, 0.6f), 0.03f, 0.14f), _seed++), 0.01f, WoodExtra);
                }
                foreach (float sg in new[] { -1f, 1f })
                {
                    Vector2 a = d.A + side * (sg * d.Width * 0.36f), b = d.B + side * (sg * d.Width * 0.36f);
                    Shapes.Tube(_st, SceneryMat.Solid, new[] { new Vector3(a.X, d.Y - 0.1f, a.Y), new Vector3(b.X, d.Y - 0.1f, b.Y) }, new[] { 0.06f, 0.055f }, 7, Wood(StructureGen.WoodPost, _seed++), true, true, 0f, 0f, WoodExtra);
                    for (int i = 0; i < 3; i++)
                    {
                        Vector2 q = d.A + dir * (len * (0.18f + 0.38f * i)) + side * (sg * (d.Width * 0.5f + 0.03f));
                        float top = d.Y + (i == 2 ? 0.34f : 0.12f) + _rnd.Range(-0.03f, 0.03f);
                        Shapes.Tube(_st, SceneryMat.Solid, new[] { new Vector3(q.X, Math.Min(H(q), d.Y) - 0.25f, q.Y), new Vector3(q.X + _rnd.Range(-0.02f, 0.02f), top, q.Y) }, new[] { 0.068f, 0.058f }, 8, Wood(StructureGen.WoodPost, _seed++), true, true, 0f, 0f, WoodExtra);
                    }
                }
            }
        }
    }
}
