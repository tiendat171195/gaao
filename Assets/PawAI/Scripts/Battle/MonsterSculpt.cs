using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using PawAI.Pet;

namespace PawAI.Battle
{
    /// <summary>
    /// Quái chưa có model ngoài (Heo Rừng, Thủ Lĩnh Heo Rừng, Người Đá Pha Lê) dựng bằng code thành 1 lưới da liền bám xương (22/12/2026, Dat:
    /// "cảnh trong trận leo tháp cũng phải đẹp"), thay các khối hộp / cầu ghép rời. C# thuần: heo = đất nặn hòa mềm (<see cref="Sculptor"/>, như
    /// thân thú) + ngà, tai, bờm vẽ sắc nét; người đá = khối pha lê cắt mặt (<see cref="MonsterCrystal"/>). Đơn vị = cỡ quái (Size 1): MonsterView
    /// phóng theo cỡ thật, mặt nhìn về +X, chân chạm y = 0. Mỗi loại + vùng dựng 1 lần ở luồng nền rồi giữ lại (gọi `Warm` trước lúc cần).
    /// </summary>
    public static class MonsterSculpt
    {
        public const string Body = "body", Tail = "tail", Orbit = "orbit";

        /// <summary>Xương chân heo: 0, 1 = trước; 2, 3 = sau; chẵn = bên −Z. Người đá: chân / tay 0 = bên −Z, 1 = bên +Z.</summary>
        public static string Leg(int i) => "leg" + i;

        public static string Arm(int i) => "arm" + i;

        private static readonly Dictionary<int, Task<SculptMesh>> Jobs = new Dictionary<int, Task<SculptMesh>>();

        public static bool Has(MonsterKind kind) => kind == MonsterKind.Boar || kind == MonsterKind.BoarChief || kind == MonsterKind.CrystalGolem;

        /// <summary>Lưới của 1 loại (null = loại đã có model ngoài). `region` chỉ đổi màu lông Heo Rừng thường. Chưa dựng xong thì đợi.</summary>
        public static SculptMesh MeshFor(MonsterKind kind, int region) => Has(kind) ? Job(kind, region).Result : null;

        /// <summary>Dựng trước ở luồng nền (mở bản đồ tháp / vào ải), lúc cần thì đã có sẵn.</summary>
        public static void Warm(MonsterKind kind, int region)
        {
            if (Has(kind)) Job(kind, region);
        }

        /// <summary>Dựng trước quái của 1 tầng tháp, kể cả quái con mà trùm gọi ra.</summary>
        public static void Warm(TowerFloor f)
        {
            if (f == null || !f.Monster) return;
            Warm(f.MonsterKind, f.Theme.Arena);
            MonsterDef d = MonsterBook.Get(f.MonsterKind);
            if (d.SummonCount > 0) Warm(d.Summon, f.Theme.Arena);
        }

        /// <summary>Lấy ra là có ngay (loại dùng model ngoài thì luôn sẵn). Chưa ai dựng thì bắt đầu dựng.</summary>
        public static bool Ready(MonsterKind kind, int region) => !Has(kind) || Job(kind, region).IsCompleted;

        private static Task<SculptMesh> Job(MonsterKind kind, int region)
        {
            region = kind == MonsterKind.Boar ? Math.Max(0, Math.Min(BoarFur.Length - 1, region)) : 0;
            int key = (int)kind * 16 + region;
            lock (Jobs)
            {
                if (!Jobs.TryGetValue(key, out Task<SculptMesh> job))
                    Jobs[key] = job = Task.Run(() => kind == MonsterKind.CrystalGolem ? MonsterCrystal.Golem() : Boar(kind == MonsterKind.BoarChief, BoarFur[region]));
                return job;
            }
        }

        /// <summary>Màu lông Heo Rừng theo vùng (đồng cỏ, rừng, hồ, núi lửa, hang pha lê).</summary>
        private static readonly string[] BoarFur = { "#8F5B3A", "#7C5136", "#736C88", "#94503E", "#63548C" };

        // ------------------------------------------------------------------ heo

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        private static Vector3 C(string hex) => SculptCtx.C(hex);

        private static float S(float a, float b, float x) => SculptCtx.Smooth(a, b, x);

        /// <summary>Heo rừng tròn ủng: mõm hồng, ngà trắng, sọc dưa, bờm dựng dọc lưng. Đầu đàn: vai u, ngà cong dài, bờm lửa, vằn than hồng, khoen mũi vàng.</summary>
        private static SculptMesh Boar(bool chief, string furHex)
        {
            var sp = new SculptSpec { Name = chief ? "BoarChief" : "Boar", Cell = 0.086f, WeightWidth = 0.16f, ColorWidth = 0.05f, HeadTopY = 1.7f, HeadRadius = 0.48f };
            Vector3 fur = chief ? C("#54271F") : C(furHex), dark = fur * 0.5f, light = Vector3.Lerp(fur, C("#F6DDB8"), chief ? 0.25f : 0.62f);
            Vector3 pink = chief ? C("#C4736C") : C("#F29E9C"), hoof = C("#2B2120");
            const string head = SpeciesBones.Head;

            sp.AddBone(Body, null, V(0f, 0.9f, 0f));
            sp.AddBone(head, Body, V(0.62f, 1.02f, 0f));
            sp.AddBone(SpeciesBones.EarL, head, V(0.8f, 1.42f, -0.3f));
            sp.AddBone(SpeciesBones.EarR, head, V(0.8f, 1.42f, 0.3f));
            sp.AddBone(Tail, Body, V(-1.02f, 1.08f, 0f));
            for (int i = 0; i < 4; i++) sp.AddBone(Leg(i), Body, V(i < 2 ? 0.44f : -0.56f, 0.64f, i % 2 == 0 ? -0.36f : 0.36f));

            // ---- vùng màu của thân
            int coat = sp.AddRegion((p, n) =>
            {
                float streak = Noise.Fbm(V(p.X * 2.6f, p.Y * 7f, p.Z * 7f), 2) - 0.5f;
                Vector3 c = Vector3.Lerp(fur, light, S(0.8f, 0.45f, p.Y) * 0.7f);
                float around = (float)(Math.Atan2(p.Y - 0.95f, Math.Abs(p.Z) + 1e-4f) * 180.0 / Math.PI);   // 90 = sống lưng, 0 = giữa hông
                c = Vector3.Lerp(c, dark, S(58f, 82f, around) * 0.6f);
                c *= 1f + streak * 0.5f;
                if (!chief)
                {
                    float band = (float)Math.Cos((around - 38f) / 27f * 2.0 * Math.PI), rough = Noise.Value(V(p.X * 3.4f, around * 0.04f, 2f));   // sọc dưa đứt quãng
                    c = Vector3.Lerp(c, light, S(0.1f, 0.75f, band) * S(-2f, 14f, around) * S(72f, 60f, around) * S(0.42f, 0.2f, p.X) * S(-1.02f, -0.78f, p.X) * S(0.24f, 0.45f, rough) * 0.8f);
                    return new Surf(SculptCtx.Clamp(c), 0.02f, 1f);
                }
                float w = (float)Math.Sin(p.X * 7.4f + p.Y * 2.4f + (Noise.Fbm(p * 2.2f, 2) - 0.5f) * 5.5f);   // vằn than hồng nứt chéo
                float crack = S(0.72f, 0.98f, w) * S(0.55f, 0.85f, p.Y) * S(72f, 48f, around) * S(0.72f, 0.5f, p.X);
                c = Vector3.Lerp(c, C("#FF5A14"), crack);
                return new Surf(SculptCtx.Clamp(c), 0.04f, 0.9f * (1f - crack), 0f, crack * 0.8f);
            });
            int face = sp.AddRegion((p, n) => new Surf(Vector3.Lerp(fur, light, S(1f, 1.42f, p.X) * 0.85f) * (1f + (Noise.Fbm(p * 7f, 2) - 0.5f) * 0.25f), 0.08f, 0.9f));
            int leg = sp.AddRegion((p, n) => new Surf(Vector3.Lerp(fur * 0.55f, fur * 0.92f, S(0.18f, 0.6f, p.Y)), 0.06f, 0.8f));

            // ---- thân tròn ủng, vai gù, đầu to
            float bulk = chief ? 1.12f : 1f;
            sp.Ellipsoid(Body, coat, V(-0.12f, 0.93f, 0f), V(0.82f, 0.55f, 0.6f), 0.2f);
            sp.Ellipsoid(Body, coat, V(0.24f, chief ? 1.14f : 1.05f, 0f), V(0.58f * bulk, 0.55f * bulk, 0.58f * bulk), 0.3f);
            sp.Ellipsoid(Body, coat, V(-0.58f, 0.95f, 0f), V(0.52f, 0.53f, 0.56f), 0.3f);
            sp.HeadCenter = V(0.9f, 1.06f, 0f);
            sp.Ellipsoid(head, coat, V(0.9f, 1.06f, 0f), V(0.48f, 0.46f, 0.5f), 0.18f);
            sp.Cone(head, face, V(1.08f, 0.95f, 0f), V(1.48f, 0.86f, 0f), 0.32f, 0.22f, 0.14f);
            sp.Cone(head, face, V(1f, 0.76f, 0f), V(1.36f, 0.7f, 0f), 0.2f, 0.14f, 0.08f);
            for (int s = -1; s <= 1; s += 2) sp.Ellipsoid(head, face, V(0.92f, 0.86f, 0.36f * s), V(0.26f, 0.26f, 0.18f), 0.14f);   // má phúng phính
            for (int i = 0; i < 4; i++)
            {
                Vector3 hip = sp.Bones[sp.BoneIndex(Leg(i))].Pos;
                float k = (i < 2 ? 1.06f : 1f) * bulk;
                sp.Cone(Leg(i), leg, hip, V(hip.X + 0.02f, 0.2f, hip.Z), 0.25f * k, 0.15f * k, 0.13f);
            }
            var m = new MonsterMesh();
            m.Append(Sculptor.Build(sp));

            // ---- chi tiết sắc nét
            int hb = sp.BoneIndex(head), bb = sp.BoneIndex(Body), tb = sp.BoneIndex(Tail);
            for (int i = 0; i < 4; i++)
            {
                Vector3 hip = sp.Bones[sp.BoneIndex(Leg(i))].Pos;
                float k = (i < 2 ? 1.06f : 1f) * bulk;
                m.Ball(sp.BoneIndex(Leg(i)), V(hip.X + 0.045f, 0.12f, hip.Z), V(0.175f * k, 0.12f, 0.16f * k), 10, 6, (t, p, n) => new Surf(hoof * (0.8f + 0.5f * S(0.04f, 0.2f, p.Y)), 0.6f, 0.1f));
            }
            m.Ball(hb, V(1.62f, 0.87f, 0f), V(0.085f, 0.21f, 0.245f), 14, 8, (t, p, n) => new Surf(pink * (0.9f + 0.16f * S(0.7f, 1.04f, p.Y)), 0.55f, 0.3f), SculptCtx.Rot(Vector3.UnitZ, 8f));
            for (int s = -1; s <= 1; s += 2)
            {
                m.Ball(hb, V(1.695f, 0.895f, 0.092f * s), V(0.022f, 0.062f, 0.04f), 8, 6, (t, p, n) => new Surf(pink * 0.28f, 0.2f, 0f), SculptCtx.Rot(Vector3.UnitZ, 8f));
                Tusk(m, hb, s, chief);
                Ear(m, sp.BoneIndex(s < 0 ? SpeciesBones.EarL : SpeciesBones.EarR), s, fur, dark, pink);
                // lông mày rậm xếch: phía trong thấp, phía ngoài cao
                m.Tube(hb, new[] { V(1.33f, 1.225f, 0.07f * s), V(1.31f, 1.295f, 0.2f * s), V(1.2f, 1.37f, 0.36f * s) }, new[] { 0.05f, 0.06f, 0.012f }, 7, 3,
                       (t, p, n) => new Surf(dark * 0.62f, 0.05f, 0.8f));
            }
            if (chief) m.Ring(hb, V(1.67f, 0.69f, 0f), V(1f, 0.25f, 0f), 0.13f, 0.026f, new Surf(C("#FFC23C"), 0.9f, 0.1f, 0.75f));

            // đuôi xoắn + chùm lông (đầu đàn: đốm lửa)
            m.Tube(tb, new[] { V(-1f, 1.06f, 0f), V(-1.2f, 1.2f, 0.03f), V(-1.34f, 1.12f, 0.1f), V(-1.3f, 0.98f, 0.08f) }, new[] { 0.07f, 0.055f, 0.045f, 0.04f }, 7, 3, (t, p, n) => new Surf(fur * 0.85f, 0.06f, 0.8f));
            m.Tube(tb, new[] { V(-1.31f, 1.02f, 0.085f), V(-1.33f, 0.88f, 0.08f), V(-1.4f, 0.7f, 0.06f) }, new[] { 0.05f, 0.09f, 0.012f }, 7, 3,
                   (t, p, n) => chief ? Flame(0.25f + 0.7f * t) : new Surf(Vector3.Lerp(dark, fur, t), 0.05f, 1f));

            Mane(m, bb, hb, chief, fur, dark);
            for (int s = -1; s <= 1; s += 2) Eye(sp, V(0.86f, 0.27f, 0.5f * s), chief ? 0.105f : 0.115f, s, chief ? C("#FF7A1E") : C("#FFC044"), chief ? 0.9f : 0f);
            return m.ToMesh(sp);
        }

        /// <summary>Lửa: gốc đỏ sẫm → cam → ngọn vàng sáng.</summary>
        private static Surf Flame(float t) => new Surf(Vector3.Lerp(Vector3.Lerp(C("#8E1206"), C("#FF5310"), S(0f, 0.45f, t)), C("#FFC93E"), S(0.5f, 1f, t)), 0.2f, 0.1f, 0f, 0.25f + 0.6f * t);

        /// <summary>Bờm dọc sống lưng từ trán tới hông: lông cứng dựng đứng; đầu đàn là 3 hàng lưỡi lửa.</summary>
        private static void Mane(MonsterMesh m, int body, int head, bool chief, Vector3 fur, Vector3 dark)
        {
            int n = chief ? 10 : 11;
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f), x = 0.92f - 1.5f * t, alt = i % 2 == 0 ? 1f : -1f;
                // sống lưng: trán → gáy → vai gù → hông
                float back = x > 0.6f ? 1.46f : (chief ? 1.6f : 1.5f) - 0.17f * S(0.1f, -0.7f, x) - 0.06f * S(0.3f, 0.62f, x);
                float tall = (chief ? 0.6f : 0.34f) * (0.5f + 0.5f * (float)Math.Sin(Math.PI * (0.12f + 0.78f * (1f - t)))) * (alt > 0f ? 1f : 0.82f);
                int bone = x > 0.56f ? head : body;
                float r = chief ? 0.15f : 0.12f, z = 0.055f * alt;
                m.Tube(bone, new[] { V(x + 0.03f, back - 0.12f, z), V(x - 0.05f, back + tall * 0.45f, z * 1.3f), V(x - 0.12f - tall * 0.5f, back + tall, z * 0.4f) },
                       new[] { r, r * 0.78f, 0.012f }, 7, 3, (k, p, q) => chief ? Flame(k) : new Surf(Vector3.Lerp(dark * 0.55f, fur * 0.95f, k * k), 0.06f, 1f), Vector3.UnitZ, 0.62f);
                if (!chief) continue;
                for (int s = -1; s <= 1; s += 2)
                    m.Tube(bone, new[] { V(x - 0.02f, back - 0.2f, 0.2f * s), V(x - 0.12f, back + tall * 0.12f, 0.32f * s), V(x - 0.3f, back + tall * 0.42f, 0.34f * s) },
                           new[] { 0.12f, 0.085f, 0.01f }, 6, 2, (k, p, q) => Flame(k * 0.75f), V(0f, 0.4f, 1f * s), 0.55f);
            }
        }

        /// <summary>Tai lá: lưng tai cùng màu lông, lòng tai hồng quay ra trước.</summary>
        private static void Ear(MonsterMesh m, int bone, int s, Vector3 fur, Vector3 dark, Vector3 pink)
        {
            Vector3 front = Vector3.Normalize(V(1f, 0.3f, 0.35f * s));
            m.Tube(bone, new[] { V(0.8f, 1.36f, 0.28f * s), V(0.76f, 1.58f, 0.42f * s), V(0.62f, 1.78f, 0.56f * s) }, new[] { 0.13f, 0.17f, 0.014f }, 10, 5, (t, p, n) =>
            {
                float inside = S(0.45f, 0.85f, Vector3.Dot(n, front)) * S(0.98f, 0.7f, t);
                return new Surf(Vector3.Lerp(Vector3.Lerp(fur, dark, S(0.6f, 1f, t)), pink * 0.95f, inside), 0.1f, 1f - 0.5f * inside);
            }, front, 0.34f);
        }

        /// <summary>Ngà cong từ khóe miệng vểnh lên; đầu đàn dài gấp đôi, có vòng vàng.</summary>
        private static void Tusk(MonsterMesh m, int bone, int s, bool chief)
        {
            Vector3 ivory = C("#FFF6E0"), root = C("#D8B884");
            MonsterMesh.Paint paint = (t, p, n) => new Surf(Vector3.Lerp(root, ivory, S(0.05f, 0.45f, t)), 0.7f, 0.15f);
            if (!chief)
            {
                m.Tube(bone, new[] { V(1.24f, 0.72f, 0.17f * s), V(1.4f, 0.73f, 0.31f * s), V(1.5f, 0.88f, 0.36f * s), V(1.47f, 1.06f, 0.33f * s) }, new[] { 0.085f, 0.08f, 0.055f, 0.012f }, 8, 4, paint);
                return;
            }
            m.Tube(bone, new[] { V(1.2f, 0.74f, 0.2f * s), V(1.42f, 0.7f, 0.4f * s), V(1.68f, 0.84f, 0.52f * s), V(1.8f, 1.12f, 0.5f * s), V(1.7f, 1.42f, 0.4f * s) }, new[] { 0.12f, 0.115f, 0.092f, 0.062f, 0.012f }, 9, 4, paint);
            m.Ring(bone, V(1.46f, 0.71f, 0.42f * s), V(1f, 0.2f, 0.62f * s), 0.115f, 0.028f, new Surf(C("#FFC23C"), 0.9f, 0.1f, 0.75f));
        }

        /// <summary>Đặt mắt sát mặt da theo hướng `dir` từ tâm đầu, lún vào hốc.</summary>
        private static void Eye(SculptSpec sp, Vector3 dir, float radius, int side, Vector3 iris, float glow)
        {
            dir = Vector3.Normalize(dir);
            Vector3 at = Sculptor.SurfacePoint(sp, sp.HeadCenter, dir, 1f) - dir * (radius * 0.4f);
            sp.Eyes.Add(new SculptEye
            {
                Bone = sp.BoneIndex(SpeciesBones.Head), Center = at, Forward = Vector3.Normalize(dir + V(0.3f, 0.1f, 0f)), Radius = radius, Side = side,
                Iris = new PetColor(iris.X, iris.Y, iris.Z), PupilX = 0.22f, PupilY = 0.32f, Glow = glow,
            });
        }
    }
}
