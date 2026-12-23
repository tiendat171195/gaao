using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Cảnh ngoài hàng rào (23/12 làm lại, Dat: "vườn cần đẹp hơn và yên bình hơn, giống thật hơn"). Trước đây cây, bụi, hoa rải đều nên nhìn trống;
    /// giờ mọc theo vùng như ngoài đời: lùm cây đặt tay quanh vườn, rừng xa thành mảng, bụi ở chân lùm, dải hoa dại uốn theo đồng, vạt cỏ cao trổ bông,
    /// đá tảng cạnh đường mòn. Vùng nào là rừng, vùng nào cỏ cao do <see cref="GardenTerrain.Woods"/> và <see cref="GardenTerrain.Hay"/> quyết định,
    /// mặt đất tô màu theo đúng 2 hàm đó nên cây cỏ và nền luôn khớp nhau. Chạy sau cùng, hạt giống riêng: không làm xê dịch đồ trong vườn.
    /// </summary>
    public sealed partial class SceneryPlan
    {
        /// <summary>Cây đủ chi tiết đứng ở mặt trước các lùm (phía nhìn từ trong vườn); cây phía sau dùng bản nhẹ.</summary>
        public static readonly IReadOnlyList<(TreeKind kind, float x, float z, float scale)> EdgeTreeLayout = new[]
        {
            (TreeKind.Pine, -11.6f, 17.2f, 1.15f), (TreeKind.Oak, -14.2f, 16.6f, 1.25f),
            (TreeKind.Birch, -4.4f, 17.6f, 1.12f), (TreeKind.Birch, -6.6f, 18.4f, 1.2f),
            (TreeKind.Pine, 5.4f, 18.0f, 1.2f), (TreeKind.Pine, 8.4f, 17.3f, 1.05f),
            (TreeKind.Cherry, 13.4f, 16.0f, 1.12f),
            (TreeKind.Oak, -13.6f, 5.4f, 1.2f), (TreeKind.Oak, -14.0f, 9.0f, 1.05f),
            (TreeKind.Birch, -12.9f, -4.0f, 1.15f), (TreeKind.Birch, -13.2f, -6.4f, 1.0f),
            (TreeKind.Oak, 13.4f, 2.4f, 1.15f), (TreeKind.Pine, 13.9f, 5.8f, 1.1f),
            (TreeKind.Birch, 13.9f, -5.6f, 1.05f),
        };

        /// <summary>Món ở xa rào hơn mức này gộp lô theo ô lớn: camera hiếm khi thấy gần, ít lượt vẽ quan trọng hơn cắt sát khung hình.</summary>
        public const float FarBatchFrom = 7f, FarBatchCell = 22f;

        /// <summary>Món nằm ngoài rào quá <see cref="FarBatchFrom"/> mét.</summary>
        public bool IsFar(SceneryItem it) => !it.Inside && OutsideBy(new Vector2(it.Pos.X, it.Pos.Z)) > FarBatchFrom;

        /// <summary>Cách rào bao nhiêu mét (0 = sát rào / trong vườn).</summary>
        private float OutsideBy(Vector2 q)
        {
            GardenLayout l = Terrain.Layout;
            float dx = Math.Max(Math.Max(l.Min.X - q.X, q.X - l.Max.X), 0f), dz = Math.Max(Math.Max(l.Min.Y - q.Y, q.Y - l.Max.Y), 0f);
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Phía trước vườn: camera hay đứng trên khoảng này nên không trồng cây cao.</summary>
        private bool FrontCorridor(Vector2 q)
        {
            GardenLayout l = Terrain.Layout;
            return q.Y < l.Min.Y && q.Y > l.Min.Y - 30f && Math.Abs(q.X) < 16f;
        }

        private bool FreeOutside(Vector2 q, float r, float trailGap = 0.35f) => Free(q, r, false, pathGap: 0.45f) && Terrain.TrailDistance(q) > trailGap + r;

        private void PlaceOutside(bool models)
        {
            PlaceEdgeTrees(models);
            PlaceGroves();
            PlaceForest();
            PlaceThickets();
            PlaceBoulders();
            PlaceMeadow();
        }

        private void PlaceEdgeTrees(bool models)
        {
            var rnd = new SceneryRng(311);
            for (int i = 0; i < EdgeTreeLayout.Count; i++)
            {
                (TreeKind kind, float x, float z, float scale) = EdgeTreeLayout[i];
                var it = new SceneryItem { Kind = PropKind.Tree, Slot = "Tree_" + kind, Seed = 400 + i, Pos = G(new Vector2(x, z)), Scale = scale, Tree = kind, Yaw = rnd.Range(0f, 360f) };
                if (models) it.Model = TreeGen.Build(kind, it.Seed, scale, lowDetail: true);
                Add(it, 0.9f);
            }
        }

        private static TreeKind GroveTree(GroveKind g, SceneryRng rnd)
        {
            float r = rnd.Next();
            switch (g)
            {
                case GroveKind.Birch: return r < 0.88f ? TreeKind.Birch : TreeKind.Oak;
                case GroveKind.Pine: return r < 0.82f ? TreeKind.Pine : TreeKind.Birch;
                case GroveKind.Cherry: return r < 0.62f ? TreeKind.Cherry : TreeKind.Oak;
                default: return r < 0.72f ? TreeKind.Oak : r < 0.88f ? TreeKind.Birch : TreeKind.Pine;
            }
        }

        private void AddFarTree(TreeKind k, Vector2 q, float scale, int seed, SceneryRng rnd)
        {
            Add(new SceneryItem
            {
                Kind = PropKind.FarTree, Slot = k == TreeKind.Pine ? "FarTree_Pine" : "FarTree_Broadleaf", Seed = seed, Pos = G(q, -0.1f), Scale = scale, Tree = k, Yaw = rnd.Range(0f, 360f),
            }, 1.0f);
        }

        /// <summary>Lùm quanh vườn: cây to ở giữa, nhỏ dần ra rìa, đứng cách nhau ~2 m cho tán chạm nhau.</summary>
        private void PlaceGroves()
        {
            int seed = 700;
            for (int g = 0; g < GardenTerrain.Groves.Count; g++)
            {
                Grove grove = GardenTerrain.Groves[g];
                var rnd = new SceneryRng(907 + g * 31);
                int want = (int)Math.Round(grove.Radius * grove.Radius * 0.46f);
                for (int tries = 0, n = 0; tries < 160 && n < want; tries++)
                {
                    Vector2 q = grove.At + rnd.InDisc() * grove.Radius;
                    if (OutsideBy(q) < 2.8f || FrontCorridor(q) || Terrain.Woods(q.X, q.Y) < 0.15f || !FreeOutside(q, 0.95f, 0.5f)) continue;   // chỉ trên nền rừng
                    float edge = Vector2.Distance(q, grove.At) / grove.Radius;
                    AddFarTree(GroveTree(grove.Kind, rnd), q, Lerp(1.6f, 1.12f, edge) * rnd.Range(0.9f, 1.1f), seed++, rnd);
                    n++;
                }
            }
        }

        /// <summary>Rừng xa: từng mảng liền tán, giữa các mảng là đồi cỏ trống. Mỗi mảng nghiêng về 1 loại cây.</summary>
        private void PlaceForest()
        {
            GardenLayout l = Terrain.Layout;
            var rnd = new SceneryRng(1907);
            Vector2 c = (l.Min + l.Max) * 0.5f;
            for (int tries = 0, n = 0; tries < 9000 && n < 225; tries++)
            {
                float a = rnd.Range(0f, 2f * Pi), d = GardenTerrain.ForestFrom + 65f * rnd.Next() * (0.35f + 0.65f * rnd.Next());   // dày hơn ở gần
                Vector2 q = c + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * d;
                if (FrontCorridor(q) || rnd.Next() > Smooth(0.3f, 0.8f, Terrain.Woods(q.X, q.Y)) || !FreeOutside(q, 1.1f, 0.6f)) continue;
                float mix = Fbm(q.X * 0.05f + 40f, q.Y * 0.05f, 2, 915) + rnd.Range(-0.08f, 0.08f);
                TreeKind k = mix > 0.54f || Terrain.HeightAt(q) > 11f ? TreeKind.Pine : mix < 0.4f ? TreeKind.Birch : rnd.Chance(0.07f) ? TreeKind.Cherry : TreeKind.Oak;
                AddFarTree(k, q, rnd.Range(1.2f, 1.9f), 800 + n % 24, rnd);   // 24 dáng cây luân phiên: khỏi dựng lại lưới từng cây
                n++;
            }
        }

        private void AddOutsideBush(Vector2 q, float r, int seed, bool flower, SceneryRng rnd)
        {
            Add(new SceneryItem
            {
                Kind = PropKind.Bush, Slot = flower ? "Bush_Flower" : "Bush_Round", Seed = seed, Pos = G(q, -0.05f), Scale = r,
                Tint = flower ? Hydrangea[rnd.Int(Hydrangea.Length)] : (Vector4?)null, Yaw = rnd.Range(0f, 360f),
            }, r * 0.7f);
        }

        /// <summary>Bụi rậm: viền chân lùm ở phía nhìn từ vườn, vài khóm 2–4 bụi cạnh đường mòn, bụi lẻ ở bìa rừng xa.</summary>
        private void PlaceThickets()
        {
            GardenLayout l = Terrain.Layout;
            var rnd = new SceneryRng(1821);
            int seed = 3300;
            foreach (Grove g in GardenTerrain.Groves)
            {
                Vector2 toMid = -g.At;
                float a0 = (float)Math.Atan2(toMid.Y, toMid.X);
                int n = 2 + (int)Math.Round(g.Radius * 0.8f);
                for (int k = 0; k < n; k++)
                {
                    float a = a0 + ((k + 0.5f) / n - 0.5f) * 3.4f + rnd.Range(-0.25f, 0.25f), r = rnd.Range(0.42f, 0.85f);
                    Vector2 q = g.At + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (g.Radius * rnd.Range(0.82f, 1.12f));
                    if (OutsideBy(q) < r + 0.5f || !FreeOutside(q, r * 0.7f)) continue;
                    AddOutsideBush(q, r, seed++, r < 0.62f && rnd.Chance(0.35f), rnd);
                }
            }
            foreach ((float x, float z, int n, bool flower) in new[]
            {
                (-11.8f, -14.9f, 3, true), (8.7f, -15.1f, 3, true), (-2.4f, -19.4f, 4, false), (13.0f, -8.0f, 2, true), (15.4f, -11.6f, 3, false),
                (-12.0f, 0.8f, 2, true), (12.4f, 9.6f, 3, false), (2.7f, 16.2f, 2, true), (-9.2f, -21.6f, 3, true), (5.6f, -20.2f, 2, false),
            })
            {
                float a0 = rnd.Range(0f, 2f * Pi);
                for (int k = 0; k < n; k++)
                {
                    float r = k == 0 ? rnd.Range(0.7f, 0.9f) : rnd.Range(0.42f, 0.62f), a = a0 + k * 2.2f;
                    Vector2 q = new Vector2(x, z) + (k == 0 ? Vector2.Zero : new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * rnd.Range(0.95f, 1.25f));
                    if (OutsideBy(q) < r + 0.35f || !FreeOutside(q, r * 0.7f)) continue;
                    AddOutsideBush(q, r, seed++, flower && k > 0, rnd);
                }
            }
            Vector2 c = (l.Min + l.Max) * 0.5f;
            for (int tries = 0, n = 0; tries < 700 && n < 18; tries++)
            {
                float a = rnd.Range(0f, 2f * Pi), d = rnd.Range(GardenTerrain.ForestFrom - 2f, 38f), r = rnd.Range(0.6f, 1.0f);
                Vector2 q = c + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * d;
                float w = Terrain.Woods(q.X, q.Y);
                if (w < 0.12f || w > 0.6f || !FreeOutside(q, r)) continue;   // chỉ ở bìa rừng
                AddOutsideBush(q, r, 3390 + n % 6, false, rnd);
                n++;
            }
        }

        /// <summary>Đá tảng lún nửa trong cỏ: cạnh khúc quanh đường mòn, chân lùm, vài hòn trên đồi.</summary>
        private void PlaceBoulders()
        {
            var rnd = new SceneryRng(1613);
            int seed = 1700;
            foreach ((float x, float z, float big, int small) in new[]
            {
                (12.0f, -13.6f, 0.9f, 2), (2.9f, -18.1f, 1.15f, 3), (-7.9f, -16.6f, 0.75f, 2), (-13.4f, -20.0f, 1.3f, 2), (-2.3f, 17.4f, 0.95f, 2), (2.0f, 20.9f, 1.25f, 3),
                (-12.6f, 2.6f, 0.8f, 2), (12.5f, -1.6f, 0.9f, 2), (10.9f, 16.6f, 0.8f, 1), (16.6f, -8.0f, 1.0f, 2),
            })
            {
                var q = new Vector2(x, z);
                if (OutsideBy(q) < big * 0.5f + 0.3f || !FreeOutside(q, big * 0.5f, 0.2f)) continue;
                RockCluster(rnd, ref seed, q, big, small, 0f, 0.5f, false, 0.34f, true);
            }
            for (int tries = 0, n = 0; tries < 300 && n < 14; tries++)
            {
                float a = rnd.Range(0f, 2f * Pi), d = rnd.Range(24f, 46f);
                var q = new Vector2((float)Math.Cos(a) * d, (float)Math.Sin(a) * d * 1.1f);
                if (!FreeOutside(q, 0.8f)) continue;
                AddRock(q, RockSize(rnd, rnd.Range(0.9f, 1.8f), 0.45f, 0.75f), seed++, 0f, 0.5f, false, 0.34f);
                n++;
            }
        }

        /// <summary>Độ dày dải hoa dại 0..1: các dải cong hẹp 1,5–3 m chạy qua đồng (sống của nhiễu mượt), không có trong rừng.</summary>
        public static float Drift(float x, float z)
        {
            float f = Fbm(x * 0.062f + 17f, z * 0.062f + 3f, 2, 71) + 0.05f * (Fbm(x * 0.5f, z * 0.5f, 2, 73) - 0.5f);
            return Smooth(0.034f, 0.008f, Math.Abs(f - 0.5f)) * Smooth(0.36f, 0.5f, Fbm(x * 0.11f, z * 0.11f + 21f, 2, 75));
        }

        /// <summary>Đồng cỏ quanh rào: dải hoa cùng tông, vạt cỏ cao trổ bông, dương xỉ dưới lùm. Xa rào thì thưa hơn, khóm to hơn.</summary>
        private void PlaceMeadow()
        {
            GardenLayout l = Terrain.Layout;
            var rnd = new SceneryRng(2733);
            int seed = 0, flowers = 4600;
            const float cell = 0.62f, reach = 15f;
            for (float x = l.Min.X - reach; x < l.Max.X + reach; x += cell)
            for (float z = l.Min.Y - reach; z < l.Max.Y + reach; z += cell)
            {
                var q = new Vector2(x + rnd.Next() * cell, z + rnd.Next() * cell);
                float r1 = rnd.Next(), r2 = rnd.Next(), by = OutsideBy(q);
                if (by < 0.3f || by > reach) continue;
                float near = 1f - 0.55f * Smooth(5f, 13f, by), size = Lerp(1.45f, 1.1f, near), woods = Terrain.Woods(q.X, q.Y);
                float drift = Drift(q.X, q.Y) * (1f - woods), hay = GardenTerrain.Hay(q.X, q.Y) * (1f - woods);
                if (r1 < drift * 0.8f * near)
                {
                    bool blue = Fbm(q.X * 0.09f + 60f, q.Y * 0.09f, 2, 77) > 0.53f;
                    AddClump(blue && r2 < 0.75f ? ClumpKind.Lavender : ClumpKind.Meadow, q, size, ref seed, rnd, false, 0.45f);
                }
                else if (r1 < hay * (0.1f + 0.75f * Smooth(0.46f, 0.6f, Fbm(q.X * 0.42f, q.Y * 0.42f + 7f, 2, 79))) * near)   // cỏ cao mọc chụm từng đám, giữa các đám trống
                    AddClump(ClumpKind.Wild, q, size * Lerp(0.8f, 1.15f, r2), ref seed, rnd, false, 0.45f);
                else if (woods > 0.55f && by < 9f && r1 < 0.16f) AddClump(ClumpKind.Fern, q, 1.25f, ref seed, rnd, false, 0.45f);
                else if (by < 9f && r1 > 1f - 0.05f - 0.1f * drift && woods < 0.4f && FreeOutside(q, 0.05f, 0.25f))   // bông lẻ
                {
                    FlowerKind k = r2 < 0.35f ? FlowerKind.Poppy : r2 < 0.65f ? FlowerKind.Daisy : r2 < 0.85f ? FlowerKind.Buttercup : FlowerKind.Bluebell;
                    Add(new SceneryItem { Kind = PropKind.Flower, Slot = "Flower_" + k, Seed = flowers + (int)(r2 * 40f), Pos = G(q, -0.01f), Flower = k, Yaw = rnd.Range(0f, 360f), Scale = rnd.Range(1f, 1.35f) }, 0f);
                }
            }
        }
    }
}
