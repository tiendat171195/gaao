using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Con sâu gặm rau (28/12, Dat: "làm lại model sâu của vườn cây"; trước đó là 6 quả cầu xếp hàng): 1 thân mềm liền khối có ngấn, bụng vàng nhạt,
    /// sọc và chấm trên lưng, 3 đôi chân ngực nhọn + 4 đôi chân bụng tròn, đầu tròn to có mắt, má hồng, miệng cười, 2 râu chấm vàng.
    /// Lưới dựng 1 lần ở tư thế duỗi thẳng dọc trục X (đầu ở +X, chân chạm y = 0); <see cref="Pose"/> uốn cả lưới theo nhịp bò, C# thuần.
    /// </summary>
    public static class CaterpillarGen
    {
        /// <summary>Dài từ chóp đuôi tới cổ, bán kính thân, bán kính đầu (m). Cỡ này nhìn rõ từ máy quay vườn (12,5 m).</summary>
        public const float Length = 0.31f, Radius = 0.042f, HeadRadius = 0.058f;

        public const int Segments = 8;

        /// <summary>Chân dài bấy nhiêu: thân nhấc khỏi đất.</summary>
        private const float Lift = 0.012f;

        private static readonly Vector4 Shine = new Vector4(0.55f, 0.06f, 0f, 0f);

        /// <summary>Tâm đốt k (0 = sát đầu .. Segments - 1 = chóp đuôi).</summary>
        private static float SegX(int k) => -Length * (k + 0.5f) / Segments;

        /// <summary>Bán kính thân ở x (-Length .. 0): thon về đuôi, thắt lại ở ngấn giữa 2 đốt.</summary>
        public static float RadiusAt(float x)
        {
            float t = Clamp01(-x / Length);                                  // 0 = cổ, 1 = chóp đuôi
            float body = 0.86f + 0.2f * (float)Math.Sin(t * Pi * 0.85f);
            float tail = (float)Math.Sqrt(Clamp01((1f - t) / 0.12f)), neck = 0.72f + 0.28f * Clamp01(t / 0.08f);
            float crease = (float)Math.Pow(Math.Abs(Math.Sin(t * Segments * Pi)), 0.55);
            return Radius * body * tail * neck * (0.8f + 0.2f * crease);
        }

        public static MeshData Build()
        {
            var m = new MeshData("Caterpillar");
            Vector4 back = Pal.Hex("#6DB52C"), side = Pal.Hex("#9AD544"), belly = Pal.Hex("#E6EFA2"), crease = Pal.Hex("#4F8E20"), stripe = Pal.Hex("#3F7A1C");
            const int rings = Segments * 7;
            var path = new List<Vector3>();
            var radii = new List<float>();
            for (int i = 0; i <= rings; i++)
            {
                float x = -Length * (1f - i / (float)rings);
                path.Add(new Vector3(x, Lift + Radius, 0f));
                radii.Add(Math.Max(0.0012f, RadiusAt(x)));
            }
            Shapes.Tube(m, SceneryMat.Solid, path, radii, 16, (p, n) =>
            {
                float t = 1f - p.Y, seam = 1f - (float)Math.Pow(Math.Abs(Math.Sin(t * Segments * Pi)), 0.55);
                Vector4 c = n.Y > 0f ? Pal.Lerp(side, back, n.Y * 1.25f) : Pal.Lerp(side, belly, -n.Y * 2.2f);
                if (n.Y > -0.1f) c = Pal.Lerp(c, crease, seam * 0.75f);
                float line = 1f - Clamp01(Math.Abs(n.Y - 0.42f) / 0.17f);    // 2 sọc sẫm chạy dọc 2 bên lưng
                return Pal.WithA(Pal.Lerp(c, stripe, line * 0.55f), 0f);
            }, capStart: true, capEnd: true, extra: Shine);
            // chấm vàng cam 2 bên mỗi đốt, lông tơ ngắn không cần: nhìn từ xa chỉ thấy chấm
            Vector4 spot = Pal.Hex("#FFC93C"), foot = Pal.Hex("#C9DF7A"), claw = Pal.Hex("#7A4A25");
            for (int k = 0; k < Segments - 1; k++)
            {
                float x = SegX(k), r = RadiusAt(x);
                for (int s = -1; s <= 1; s += 2)
                {
                    var at = new Vector3(x, Lift + Radius + r * 0.66f, s * r * 0.75f);
                    Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(at), new Vector3(0.0085f, 0.006f, 0.0065f), 1, null, Shapes.Flat(spot), extra: Shine);
                    bool front = k < 3;
                    if (k == 3) continue;                                      // giữa chân ngực và chân bụng có 1 đốt không chân
                    var hip = new Vector3(x + (front ? 0.004f : 0f), Lift + Radius * 0.5f, s * r * 0.62f);
                    var toe = new Vector3(hip.X + (front ? 0.008f : 0f), 0.001f, s * (r * 0.62f + (front ? 0.012f : 0.006f)));
                    if (front) Shapes.Tube(m, SceneryMat.Solid, new[] { hip, Vector3.Lerp(hip, toe, 0.55f) + new Vector3(0f, 0.003f, s * 0.004f), toe }, new[] { 0.0075f, 0.0055f, 0.0018f }, 7, Shapes.Flat(claw), extra: Shine);
                    else Shapes.Tube(m, SceneryMat.Solid, new[] { hip, Vector3.Lerp(hip, toe, 0.6f), toe }, new[] { 0.012f, 0.0105f, 0.0115f }, 8, Shapes.Flat(foot), extra: Shine);
                }
            }
            BuildHead(m);
            return m;
        }

        private static void BuildHead(MeshData m)
        {
            Vector4 face = Pal.Hex("#B9E45A"), top = Pal.Hex("#8CCB3A"), chin = Pal.Hex("#EDF5B4"), dark = Pal.Hex("#23160F"), white = Pal.Hex("#FFFFFF"),
                    blush = Pal.Hex("#FF9A8A"), horn = Pal.Hex("#5B3A1E"), tip = Pal.Hex("#FFC93C");
            const float R = HeadRadius;
            var c = new Vector3(R * 0.55f, Lift + Radius + 0.02f, 0f);
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(c), new Vector3(R * 0.94f, R * 0.97f, R * 1.04f), 3, null,
                       (p, n) => Pal.WithA(n.Y > 0f ? Pal.Lerp(face, top, n.Y * n.Y) : Pal.Lerp(face, chin, -n.Y * 1.3f), 0f), extra: Shine);
            Vector3 On(float yaw, float pitch, float out_ = 1f)                // điểm trên mặt: yaw sang bên, pitch lên, độ
            {
                float a = yaw * Pi / 180f, b = pitch * Pi / 180f;
                return c + new Vector3((float)(Math.Cos(a) * Math.Cos(b)) * R * 0.94f, (float)Math.Sin(b) * R * 0.97f, (float)(Math.Sin(a) * Math.Cos(b)) * R * 1.04f) * out_;
            }
            void Bead(Vector3 at, Vector3 size, Vector4 col, float gloss, int sub = 2) =>
                Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(at), size, sub, null, Shapes.Flat(col), extra: new Vector4(gloss, 0.06f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                Bead(On(s * 40f, 16f, 0.93f), new Vector3(0.0125f, 0.0175f, 0.0135f), dark, 0.95f);
                Bead(On(s * 40f, 16f, 0.93f) + new Vector3(0.0095f, 0.0075f, -0.002f), new Vector3(0.0045f, 0.0052f, 0.0045f), white, 0.9f, 1);
                Bead(On(s * 58f, -14f, 0.95f), new Vector3(0.0055f, 0.0065f, 0.0095f), blush, 0.3f, 1);
                Vector3 root = On(s * 62f, 66f, 0.96f), mid = root + new Vector3(0.004f, 0.026f, s * 0.008f), end = root + new Vector3(0.016f, 0.046f, s * 0.02f);
                Shapes.Tube(m, SceneryMat.Solid, new[] { root, mid, end }, new[] { 0.0042f, 0.0032f, 0.0028f }, 7, Shapes.Flat(horn), extra: Shine);
                Bead(end, new Vector3(0.0092f, 0.0092f, 0.0092f), tip, 0.7f);
            }
            var smile = new List<Vector3>();
            for (int i = 0; i <= 6; i++) smile.Add(On(-19f + 38f * i / 6f, -12f - 8f * (float)Math.Sin(Pi * i / 6f), 1.005f));
            Shapes.Tube(m, SceneryMat.Solid, smile, new[] { 0.0008f, 0.0022f, 0.0025f, 0.0026f, 0.0025f, 0.0022f, 0.0008f }, 6, Shapes.Flat(dark), capStart: true, extra: Shine);
        }

        /// <summary>Thân co lại nhiều nhất bấy nhiêu phần lúc cong lưng.</summary>
        public const float Squeeze = 0.2f;

        /// <summary>
        /// Uốn lưới nghỉ theo nhịp bò: `arch` 0..1 = lưng cong lên giữa thân, đuôi kéo sát lại (kiểu sâu đo, nhẹ); `wave` = pha uốn sang 2 bên;
        /// `nod` = gật đầu gặm lá (độ). Đầu luôn giữ nguyên chỗ, chân đứng trên mặt đất.
        /// </summary>
        public static void Pose(IReadOnlyList<Vector3> pos, IReadOnlyList<Vector3> nrm, float arch, float wave, float nod, List<Vector3> outPos, List<Vector3> outNrm)
        {
            outPos.Clear();
            outNrm.Clear();
            const float high = 0.05f;
            float cn = (float)Math.Cos(nod * Pi / 180f), sn = (float)Math.Sin(nod * Pi / 180f);
            for (int i = 0; i < pos.Count; i++)
            {
                Vector3 p = pos[i], n = nrm[i];
                if (p.X > 0f)                                                 // đầu: cứng, chỉ gật quanh cổ
                {
                    float y = p.Y - (Lift + Radius);
                    p = new Vector3(p.X * cn + y * sn, Lift + Radius - p.X * sn + y * cn, p.Z);
                    n = new Vector3(n.X * cn + n.Y * sn, -n.X * sn + n.Y * cn, n.Z);
                    outPos.Add(p);
                    outNrm.Add(n);
                    continue;
                }
                float t = Clamp01(-p.X / Length), bump = (float)Math.Sin(Pi * t);
                float lift = arch * high * bump * bump, slope = -arch * high * (float)Math.Sin(2f * Pi * t) * Pi / Length;   // độ dốc dọc trục X
                float ang = (float)Math.Atan(slope), ca = (float)Math.Cos(ang), sa = (float)Math.Sin(ang);
                float up = p.Y - (Lift + Radius), sway = 0.011f * bump * (float)Math.Sin(wave + t * 5f);
                float x = p.X * (1f - Squeeze * arch);
                outPos.Add(new Vector3(x - up * sa, Lift + Radius + lift + up * ca, p.Z + sway));
                outNrm.Add(new Vector3(n.X * ca - n.Y * sa, n.X * sa + n.Y * ca, n.Z));
            }
        }
    }
}
