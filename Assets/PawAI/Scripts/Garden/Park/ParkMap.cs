using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Core;
using PawAI.Pet;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden
{
    /// <summary>
    /// Mặt bằng công viên (G108, C# thuần): độ cao đất, ao, lối đi, vật cản, tìm đường đi vòng vật cản. Chỗ chơi lấy từ <see cref="ParkPlan"/>.
    /// Cùng đầu vào thì cùng đường đi, nên máy nào cũng thấy các bé đi giống nhau.
    /// </summary>
    public static class ParkMap
    {
        public const float FountainRadius = 1.9f, PondRadius = 3.5f, PondLevel = -0.06f, TrampolineRadius = 1.5f, TrampolineTop = 0.46f, SandRadius = 1.9f, PlazaRadius = 3.5f;

        /// <summary>Hàng rào đứng ở vòng này (bé chỉ đi tới ParkPlan.Radius).</summary>
        public const float FenceRadius = 17.5f;

        /// <summary>Cây bên trong hàng rào (x, z, bán kính gốc).</summary>
        public static readonly Vector3[] Trees = { new Vector3(-13f, 8.4f, 0.45f), new Vector3(4.7f, 14.5f, 0.35f), new Vector3(13.1f, -9.2f, 0.4f), new Vector3(-6.4f, -14.4f, 0.3f) };

        /// <summary>Ghế gỗ: chỗ đặt (x, z) + nhìn về đâu.</summary>
        public static readonly Vector4[] Benches = { new Vector4(-2f, -5.6f, 0f, -5.6f), new Vector4(2f, -5.6f, 0f, -5.6f), new Vector4(5.4f, 7.3f, 0f, 7f), new Vector4(8.3f, -0.2f, 11f, 4.5f) };

        public static readonly Vector2[] Lamps =
        {
            new Vector2(4.4f, 1.2f), new Vector2(-1.7f, 3.9f), new Vector2(-3.6f, -3f), new Vector2(1.4f, -13.2f), new Vector2(-1.4f, -13.2f),
            new Vector2(-9.4f, -1.9f), new Vector2(7.2f, -2.4f), new Vector2(-3.4f, 11.9f), new Vector2(9.8f, 9.4f),
        };

        /// <summary>Lối đi: từng khúc thẳng nối nhau.</summary>
        public static readonly Vector2[][] Paths =
        {
            new[] { new Vector2(0f, -18f), new Vector2(0f, 0f) },
            new[] { new Vector2(0f, 0f), new Vector2(5f, 0.9f), new Vector2(7.6f, 3.4f) },
            new[] { new Vector2(0f, 0f), new Vector2(4.5f, -2.5f), new Vector2(7.9f, -4.2f) },
            new[] { new Vector2(0f, 0f), new Vector2(-5f, -1f), new Vector2(-8.4f, -0.8f), new Vector2(-10.4f, 0.9f) },
            new[] { new Vector2(-8.4f, -0.8f), new Vector2(-9.1f, -3.8f) },
            new[] { new Vector2(0f, 0f), new Vector2(-0.6f, 5f), new Vector2(0.3f, 11.6f) },
            new[] { new Vector2(-0.1f, 9f), new Vector2(-3.4f, 10.4f), new Vector2(-6.6f, 9.9f) },
            new[] { new Vector2(-0.1f, 9f), new Vector2(3.6f, 10.2f), new Vector2(6.6f, 11.4f) },
        };

        public const float PathHalf = 0.62f;

        /// <summary>Trục cầu trượt: thang ở phía tây, máng trượt xuống phía đông (x tính từ tâm chỗ chơi).</summary>
        public const float SlideTop = 1.25f, LadderX = -1.3f, DeckFrom = -0.62f, DeckTo = 0.06f, ChuteEnd = 1.75f;

        private static List<Vector3> _blockers;

        /// <summary>Vật cản tròn (x, z, bán kính).</summary>
        public static IReadOnlyList<Vector3> Blockers => _blockers ?? (_blockers = MakeBlockers());

        private static List<Vector3> MakeBlockers()
        {
            var o = new List<Vector3>(Trees);
            Vector2 S(ParkSpotKind k) => ParkPlan.Spots[(int)k];
            void Add(Vector2 p, float r) => o.Add(new Vector3(p.X, p.Y, r));
            Add(S(ParkSpotKind.Fountain), FountainRadius);
            Add(S(ParkSpotKind.Trampoline), TrampolineRadius + 0.1f);
            Add(S(ParkSpotKind.Pond), PondRadius + 0.05f);
            for (int i = 0; i < 5; i++) Add(S(ParkSpotKind.Slide) + new Vector2(-0.95f + i * 0.58f, 0f), 0.42f);
            for (int i = 0; i < 2; i++) Add(ScratchPost(i), 0.16f);
            Add(S(ParkSpotKind.Bubbles), 0.34f);
            foreach (Vector4 b in Benches)
            {
                Vector2 at = new Vector2(b.X, b.Y), d = Vector2.Normalize(new Vector2(b.Z, b.W) - at), side = new Vector2(-d.Y, d.X);
                for (int i = -1; i <= 1; i++) Add(at + side * (0.5f * i), 0.3f);
            }
            foreach (Vector2 l in Lamps) Add(l, 0.16f);
            return o;
        }

        public static Vector2 ScratchPost(int i) => ParkPlan.Spots[(int)ParkSpotKind.Scratch] + new Vector2(i == 0 ? -0.85f : 0.85f, 0.3f);

        // ------------------------------------------------------------------ mặt đất

        /// <summary>Cách tim lối đi gần nhất (m).</summary>
        public static float PathDistance(Vector2 p)
        {
            float best = float.MaxValue;
            foreach (Vector2[] line in Paths)
                for (int i = 0; i + 1 < line.Length; i++)
                {
                    Vector2 a = line[i], d = line[i + 1] - a;
                    float k = Clamp01(Vector2.Dot(p - a, d) / d.LengthSquared());
                    best = Math.Min(best, Vector2.Distance(p, a + d * k));
                }
            return best;
        }

        /// <summary>Mép nước ao theo hướng nhìn từ tâm: hơi méo cho tự nhiên.</summary>
        public static float PondEdge(float angle) => PondRadius * (1f + 0.035f * (float)Math.Sin(angle * 2f + 0.7f) + 0.03f * (float)Math.Sin(angle * 3f + 2f));

        public static float Height(float x, float z)
        {
            float r = (float)Math.Sqrt(x * x + z * z);
            float lawn = 0.16f * (Fbm(x * 0.13f + 3f, z * 0.13f, 2, 1401) - 0.5f) * Smooth(3.6f, 8f, r);
            float h = lawn;
            if (r > 19f)   // ngoài hàng rào: đất dâng dần thành đồi, che chân trời
            {
                float o = r - 19f, roll = Fbm(x * 0.021f, z * 0.021f, 3, 1403);
                h += Smooth(0f, 30f, o) * (0.7f + 2.6f * roll) + Smooth(20f, 190f, o) * (5f + 20f * roll);
                float gate = Smooth(9f, 3f, Math.Abs(x)) * (z < 0f ? 1f : 0f);   // con đường dẫn vào cổng đi giữa 2 gò
                h = Lerp(h, lawn + 0.02f * o, gate * Smooth(70f, 30f, o));
            }
            foreach (ParkSpotKind k in FlatSpots)
            {
                Vector2 s = ParkPlan.Spots[(int)k];
                float d = Vector2.Distance(new Vector2(x, z), s);
                if (d < 4f) h = Lerp(h, 0f, Smooth(4f, 2.2f, d));
            }
            Vector2 pond = ParkPlan.Spots[(int)ParkSpotKind.Pond];
            float px = x - pond.X, pz = z - pond.Y, dp = (float)Math.Sqrt(px * px + pz * pz);
            if (dp < PondRadius + 3f)
            {
                float edge = PondEdge((float)Math.Atan2(pz, px));
                h = Lerp(h, 0f, Smooth(edge + 3f, edge + 0.7f, dp));
                h -= 0.75f * Smooth(edge + 0.45f, edge - 1.7f, dp);
            }
            return h;
        }

        private static readonly ParkSpotKind[] FlatSpots = { ParkSpotKind.Sand, ParkSpotKind.Trampoline, ParkSpotKind.Slide, ParkSpotKind.Picnic, ParkSpotKind.Scratch, ParkSpotKind.Bubbles };

        public static float Height(Vector2 p) => Height(p.X, p.Y);

        /// <summary>Bé đang giẫm lên gì (tiếng bước chân).</summary>
        public static StepGround Ground(Vector2 p)
        {
            if (Vector2.Distance(p, ParkPlan.Spots[(int)ParkSpotKind.Sand]) < SandRadius) return StepGround.Sand;
            if (p.Length() < PlazaRadius) return StepGround.Stone;
            return PathDistance(p) < PathHalf ? StepGround.Dirt : StepGround.Grass;
        }

        // ------------------------------------------------------------------ đường đi

        /// <summary>Chừa vật cản bấy nhiêu cho thân bé.</summary>
        public const float Pad = WalkGrid.Pad;

        /// <summary>Lưới tìm đường của công viên.</summary>
        public static readonly WalkGrid Grid = new WalkGrid(Blocked, p => ParkPlan.Clamp(p.X, p.Y), Vector2.Zero, 44, 44);

        public static bool Blocked(Vector2 p) => Blocked(p, Pad);

        public static bool Blocked(Vector2 p, float pad)
        {
            foreach (Vector3 b in Blockers)
                if (Vector2.DistanceSquared(p, new Vector2(b.X, b.Y)) < (b.Z + pad) * (b.Z + pad)) return true;
            return p.LengthSquared() > (ParkPlan.Radius + 0.05f) * (ParkPlan.Radius + 0.05f);
        }

        /// <summary>Chỗ đứng được gần `p` nhất.</summary>
        public static Vector2 Stand(Vector2 p) => Grid.Stand(p);

        /// <summary>Các điểm phải đi qua từ `from` tới `to`, vòng qua vật cản.</summary>
        public static List<Vector2> Route(Vector2 from, Vector2 to) => Grid.Route(from, to);
    }
}
