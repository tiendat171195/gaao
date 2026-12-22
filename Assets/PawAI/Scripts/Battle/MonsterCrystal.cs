using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Battle
{
    /// <summary>
    /// Người Đá Pha Lê: các khối đá quý cắt mặt lơ lửng quanh lõi sáng, vai + lưng tua tủa tinh thể xanh ngọc và tím nhạt, 2 tay to rời khỏi thân,
    /// mảnh vụn bay vòng quanh. Mỗi mặt phẳng 1 màu + viền sáng ở cạnh (không cần texture). Mỗi khối bám cứng 1 xương nên cả con vẫn chỉ 1 lưới.
    /// </summary>
    internal static class MonsterCrystal
    {
        private const float Edge = 0.013f;

        private static readonly Vector3 Deep = C("#16407A"), Cyan = C("#2FA6DC"), Sky = C("#7FE3F6"), Ice = C("#D4FAFF"), Violet = C("#6C44C4"), Lilac = C("#E3A6F5"), Rock = C("#232F58");

        private static Vector3 C(string hex) => SculptCtx.C(hex);

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        private static float S(float a, float b, float x) => SculptCtx.Smooth(a, b, x);

        private static float Rnd(SeededRandom r, float a, float b) => a + (b - a) * (float)r.NextDouble();

        public static SculptMesh Golem()
        {
            var sp = new SculptSpec { Name = "CrystalGolem", HeadTopY = 2.6f, HeadRadius = 0.42f, HeadCenter = V(0.22f, 2.12f, 0f) };
            sp.AddBone(MonsterSculpt.Body, null, V(0f, 0.8f, 0f));
            sp.AddBone(SpeciesBones.Head, MonsterSculpt.Body, V(0.1f, 1.86f, 0f));
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                sp.AddBone(MonsterSculpt.Arm(i), MonsterSculpt.Body, V(0.05f, 1.72f, 1.06f * s));
                sp.AddBone(MonsterSculpt.Leg(i), MonsterSculpt.Body, V(0f, 0.72f, 0.42f * s));
            }
            sp.AddBone(MonsterSculpt.Orbit, MonsterSculpt.Body, V(0f, 1.25f, 0f));
            int body = sp.BoneIndex(MonsterSculpt.Body), head = sp.BoneIndex(SpeciesBones.Head), orbit = sp.BoneIndex(MonsterSculpt.Orbit);
            var f = new MonsterMesh();
            var r = new SeededRandom(40UL, 9UL);

            // ---- thân: hông, ngực vuông vức vát cạnh, lõi sáng giữa ngực
            Gem(f, r, body, V(0f, 0.88f, 0f), V(0.4f, 0.25f, 0.46f), 6, Rock, Deep, 0f, 1.06f);
            Gem(f, r, body, V(-0.06f, 1.46f, 0f), V(0.56f, 0.54f, 0.78f), 6, Deep, Cyan, 0.06f, 1.16f);
            Shard(f, r, body, V(0.4f, 1.44f, 0f), V(1f, 0.12f, 0f), 0.42f, 0.2f, 6, C("#1FA8E8"), C("#8DF0FF"), 0.6f, 0.95f);
            for (int i = 0; i < 8; i++)   // vòng tinh thể nhỏ ôm lõi
            {
                float a = i / 8f * 2f * (float)Math.PI + 0.3f;
                var at = V(0.46f, 1.44f + (float)Math.Sin(a) * 0.27f, (float)Math.Cos(a) * 0.29f);
                Shard(f, r, body, at, V(0.55f, (float)Math.Sin(a), (float)Math.Cos(a)), i % 2 == 0 ? 0.3f : 0.2f, 0.07f, 5, i % 2 == 0 ? Cyan : Violet, i % 2 == 0 ? Ice : Lilac, 0.05f, 0.4f);
            }

            // ---- đầu: khối nhỏ hơi chúi tới, mắt trắng rực, mào tinh thể
            Gem(f, r, head, V(0.2f, 2.14f, 0f), V(0.35f, 0.29f, 0.35f), 6, Deep, C("#49BFE6"), 0.05f, 1.06f);
            for (int s = -1; s <= 1; s += 2)
            {
                Visor(f, head, s);
                Shard(f, r, head, V(0.02f, 2.34f, 0.17f * s), V(-0.5f, 1f, 0.5f * s), 0.42f, 0.095f, 5, Violet, Lilac, 0.03f, 0.36f);
            }
            Shard(f, r, head, V(0.05f, 2.38f, 0f), V(-0.35f, 1f, 0f), 0.6f, 0.12f, 6, Cyan, Ice, 0.04f, 0.42f);

            // ---- chùm tinh thể trên vai + lưng
            for (int s = -1; s <= 1; s += 2)
            {
                Shard(f, r, body, V(-0.06f, 1.76f, 0.58f * s), V(-0.1f, 1f, 0.42f * s), 0.92f, 0.18f, 6, Cyan, Ice, 0.04f, 0.42f);
                Shard(f, r, body, V(0.14f, 1.72f, 0.66f * s), V(0.35f, 1f, 0.75f * s), 0.6f, 0.13f, 6, Violet, Lilac, 0.03f, 0.36f);
                Shard(f, r, body, V(-0.26f, 1.7f, 0.64f * s), V(-0.55f, 1f, 0.7f * s), 0.7f, 0.14f, 5, Violet, Lilac, 0.03f, 0.36f);
                Shard(f, r, body, V(-0.02f, 1.64f, 0.76f * s), V(0f, 0.55f, 1f * s), 0.46f, 0.11f, 5, Cyan, Ice, 0.03f, 0.36f);
                Shard(f, r, body, V(-0.5f, 1.4f, 0.32f * s), V(-1f, 0.75f, 0.35f * s), 0.74f, 0.14f, 6, s < 0 ? Cyan : Violet, s < 0 ? Ice : Lilac, 0.03f, 0.36f);
            }
            Shard(f, r, body, V(-0.48f, 1.64f, 0f), V(-0.8f, 1f, 0f), 1.04f, 0.19f, 6, Cyan, Ice, 0.04f, 0.42f);
            Shard(f, r, body, V(-0.54f, 1.24f, 0f), V(-1f, 0.4f, 0f), 0.62f, 0.14f, 6, Violet, Lilac, 0.03f, 0.36f);

            // ---- 2 tay to rời khỏi thân: bắp tay, cẳng tay, nắm đấm, giữa các khớp có mảnh sáng
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                int arm = sp.BoneIndex(MonsterSculpt.Arm(i)), leg = sp.BoneIndex(MonsterSculpt.Leg(i));
                Gem(f, r, arm, V(0.05f, 1.52f, 1.17f * s), V(0.25f, 0.27f, 0.24f), 5, Deep, Cyan, 0.05f, 1.12f);
                Splinter(f, r, arm, V(0.08f, 1.2f, 1.2f * s), Vector3.UnitY, 0.11f, 0.08f, C("#39C8F2"), C("#E9FDFF"), 0.8f);
                Gem(f, r, arm, V(0.12f, 0.88f, 1.25f * s), V(0.32f, 0.36f, 0.3f), 5, Deep, C("#3FB4E2"), 0.05f, 0.88f);
                Gem(f, r, arm, V(0.2f, 0.36f, 1.25f * s), V(0.4f, 0.24f, 0.38f), 6, Rock, C("#2F86C4"), 0.02f, 0.95f);
                Shard(f, r, arm, V(0f, 1f, 1.46f * s), V(-0.25f, 0.9f, 1f * s), 0.5f, 0.11f, 5, Violet, Lilac, 0.03f, 0.36f);
                Shard(f, r, arm, V(0.02f, 0.78f, 1.48f * s), V(-0.2f, 0.45f, 1f * s), 0.36f, 0.09f, 5, Cyan, Ice, 0.03f, 0.36f);
                Shard(f, r, arm, V(-0.16f, 1.02f, 1.22f * s), V(-1f, 0.8f, 0.2f * s), 0.4f, 0.095f, 5, Cyan, Ice, 0.03f, 0.36f);
                for (int q = -1; q <= 1; q++)   // đốt ngón nhọn
                    Shard(f, r, arm, V(0.44f, 0.4f + 0.02f * q, (1.24f + 0.17f * q) * s), V(1f, 0.12f, 0.1f * q), 0.24f, 0.08f, 5, Cyan, Ice, 0.05f, 0.36f);

                // chân ngắn, bàn chân choãi
                Gem(f, r, leg, V(0.02f, 0.47f, 0.42f * s), V(0.25f, 0.25f, 0.25f), 5, Rock, Deep, 0f);
                Gem(f, r, leg, V(0.09f, 0.16f, 0.45f * s), V(0.38f, 0.16f, 0.31f), 6, Rock, C("#28699F"), 0f, 0.9f);
                Shard(f, r, leg, V(0.36f, 0.12f, 0.45f * s), V(1f, 0.35f, 0.1f * s), 0.24f, 0.085f, 5, Violet, Lilac, 0.03f, 0.3f);
            }

            // ---- mảnh vụn bay vòng quanh người
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * 2f * (float)Math.PI, away = Rnd(r, 1.5f, 1.85f), y = 1.25f + Rnd(r, -0.55f, 0.75f), len = Rnd(r, 0.12f, 0.2f);
                bool cool = i % 2 == 0;
                Splinter(f, r, orbit, V((float)Math.Cos(a) * away, y, (float)Math.Sin(a) * away), V(Rnd(r, -0.5f, 0.5f), 1f, Rnd(r, -0.5f, 0.5f)), len, len * 0.42f, cool ? Cyan : Violet, cool ? Ice : Lilac, 0.4f);
            }
            return f.ToMesh(sp);
        }

        /// <summary>
        /// Khối đá quý cắt cạnh: 1 mặt lớn quay thẳng về trước (+X), đai mặt đứng rộng ở giữa, 2 đầu vát vào rồi cắt phẳng. Dưới màu `low`, trên màu
        /// `high`; mỗi mặt 1 sắc riêng, vài mặt ngả tím, vài mặt như đang bắt sáng.
        /// </summary>
        private static void Gem(MonsterMesh f, SeededRandom r, int bone, Vector3 center, Vector3 size, int sides, Vector3 low, Vector3 high, float glow, float taper = 1f)
        {
            float[] ys = { -1f, -0.66f, 0.6f, 1f }, ks = { 0.76f / taper, 1.04f / taper, 1.08f * taper, 0.72f * taper };
            var ring = new Vector3[ys.Length][];
            for (int j = 0; j < ys.Length; j++)
            {
                ring[j] = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                {
                    float a = (i + 0.5f) / sides * 2f * (float)Math.PI, k = ks[j] * (1f + Rnd(r, -0.08f, 0.08f)), y = ys[j] + (j == 1 || j == 2 ? Rnd(r, -0.12f, 0.12f) : 0f);
                    ring[j][i] = center + V((float)Math.Cos(a) * size.X * k, y * size.Y, (float)Math.Sin(a) * size.Z * k);
                }
            }
            for (int j = 0; j + 1 < ys.Length; j++)
                for (int i = 0; i < sides; i++)
                {
                    int n = (i + 1) % sides;
                    if (Rnd(r, 0f, 1f) < 0.35f)   // vài mặt cắt chéo thành 2 tam giác cho đỡ đều
                    {
                        f.Face(bone, center, Tone(), Edge, Ice, ring[j][i], ring[j][n], ring[j + 1][n]);
                        f.Face(bone, center, Tone(), Edge, Ice, ring[j][i], ring[j + 1][n], ring[j + 1][i]);
                    }
                    else f.Face(bone, center, Tone(), Edge, Ice, ring[j][i], ring[j][n], ring[j + 1][n], ring[j + 1][i]);
                }
            f.Face(bone, center, Tone(), Edge, Ice, ring[ys.Length - 1]);
            f.Face(bone, center, Tone(), 0f, Ice, ring[0]);

            MonsterMesh.Paint Tone()
            {
                float lift = Rnd(r, -0.22f, 0.16f), pick = Rnd(r, 0f, 1f), purple = pick > 0.8f ? 0.4f : 0f, shine = pick < 0.16f ? 0.38f : 0f;
                return (t, p, n) =>
                {
                    float up = S(center.Y - size.Y, center.Y + size.Y, p.Y);
                    Vector3 c = Vector3.Lerp(Vector3.Lerp(low, high, up), Violet, purple) * (1f + lift);
                    return new Surf(Vector3.Lerp(c, Sky, shine), 0.8f, 0.35f, 0f, glow * (0.6f + up) + shine * 0.15f);
                };
            }
        }

        /// <summary>Tinh thể nhọn: thân lăng trụ hơi phình rồi vát nhọn; gốc màu `low`, đầu nhọn màu `high` và phát sáng.</summary>
        private static void Shard(MonsterMesh f, SeededRandom r, int bone, Vector3 at, Vector3 dir, float len, float radius, int sides, Vector3 low, Vector3 high, float glowLow, float glowHigh)
        {
            dir = Vector3.Normalize(dir);
            Vector3 u = Vector3.Normalize(Vector3.Cross(dir, Math.Abs(dir.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX)), w = Vector3.Cross(dir, u);
            float spin = Rnd(r, 0f, 6.28f), neck = Rnd(r, 0.56f, 0.68f);
            var a = new Vector3[sides];
            var b = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float t = spin + i / (float)sides * 2f * (float)Math.PI;
                Vector3 o = u * (float)Math.Cos(t) + w * (float)Math.Sin(t);
                a[i] = at + o * (radius * 0.78f);
                b[i] = at + dir * (len * (neck + Rnd(r, -0.07f, 0.07f))) + o * radius;
            }
            Vector3 tip = at + dir * len + u * (radius * Rnd(r, -0.25f, 0.25f)) + w * (radius * Rnd(r, -0.25f, 0.25f)), inside = at + dir * (len * 0.45f);
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                float lift = Rnd(r, -0.2f, 0.16f);
                Surf Tone(float k, Vector3 p, Vector3 n)
                {
                    float t = S(0f, 1f, Vector3.Dot(p - at, dir) / len);
                    return new Surf(Vector3.Lerp(low, high, t) * (1f + lift), 0.8f, 0.35f, 0f, glowLow + (glowHigh - glowLow) * t * t);
                }
                f.Face(bone, inside, Tone, 0f, Ice, a[i], a[j], b[j], b[i]);
                f.Face(bone, inside, Tone, 0f, Ice, b[i], b[j], tip);
            }
        }

        /// <summary>Mảnh vụn 2 đầu nhọn (bay lơ lửng).</summary>
        private static void Splinter(MonsterMesh f, SeededRandom r, int bone, Vector3 at, Vector3 dir, float half, float radius, Vector3 low, Vector3 high, float glow)
        {
            const int sides = 5;
            dir = Vector3.Normalize(dir);
            Vector3 u = Vector3.Normalize(Vector3.Cross(dir, Math.Abs(dir.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX)), w = Vector3.Cross(dir, u), top = at + dir * half * 1.25f, foot = at - dir * half;
            var ring = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float t = i / (float)sides * 2f * (float)Math.PI;
                ring[i] = at + (u * (float)Math.Cos(t) + w * (float)Math.Sin(t)) * radius + dir * (half * Rnd(r, -0.12f, 0.2f));
            }
            for (int i = 0; i < sides; i++)
            {
                float lift = Rnd(r, -0.15f, 0.15f);
                Surf Tone(float k, Vector3 p, Vector3 n)
                {
                    float t = S(-1f, 1.25f, Vector3.Dot(p - at, dir) / half);
                    return new Surf(Vector3.Lerp(low, high, t) * (1f + lift), 0.8f, 0.35f, 0f, glow * (0.3f + 0.7f * t));
                }
                f.Face(bone, at, Tone, 0f, Ice, ring[i], ring[(i + 1) % sides], top);
                f.Face(bone, at, Tone, 0f, Ice, ring[i], ring[(i + 1) % sides], foot);
            }
        }

        /// <summary>1 con mắt: khe xếch trắng rực nằm trong hốc tối.</summary>
        private static void Visor(MonsterMesh f, int bone, int s)
        {
            Vector3 o = V(0.575f, 2.15f, 0.155f * s), inside = V(0.2f, 2.12f, 0.1f * s);
            Vector3 along = Vector3.Normalize(V(-0.3f, 0.34f, 1f * s)), up = Vector3.Normalize(V(0.05f, 1f, -0.34f * s));
            f.Face(bone, inside, (t, p, n) => new Surf(C("#081028"), 0.3f, 0f), 0f, Ice, o - along * 0.15f, o - up * 0.08f, o + along * 0.17f, o + up * 0.08f);
            o += V(0.014f, 0f, 0f);
            f.Face(bone, inside, (t, p, n) => new Surf(C("#F2FEFF"), 0.3f, 0f, 0f, 1f), 0f, Ice, o - along * 0.115f, o - up * 0.05f, o + along * 0.13f, o + up * 0.05f);
        }
    }
}
