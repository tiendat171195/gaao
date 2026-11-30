using System;
using System.Collections.Generic;
using PawFit.Core;
using PawFit.Pet;

namespace PawFit.Battle
{
    /// <summary>Loại vật trên bản đồ đi dạo (View dựng hình theo loại + nơi). Core = lõi va chạm vô hình của điểm mốc (không vẽ).</summary>
    public enum WalkPropKind
    {
        Core = 0, Tree = 1, Pine = 2, Bush = 3, Rock = 4, Boulder = 5, Mushroom = 6, Log = 7, Crystal = 8, Stalagmite = 9,
        Bamboo = 10, Reed = 11, Stump = 12, Flowers = 13,
    }

    /// <summary>1 vật trên bản đồ. R = bán kính va chạm (0 = đi xuyên qua được, chỉ để trang trí). Size = độ to hình, Yaw = độ.</summary>
    public struct WalkProp
    {
        public WalkPropKind Kind;
        public float X, Y, R, Size, Yaw;

        /// <summary>Lõi va chạm của điểm mốc nào (-1 = vật thường).</summary>
        public int Landmark;

        public bool Solid => R > 0f;
    }

    public enum WalkWaterKind { Pond = 0, Lake = 1, HotPool = 2, GlowPool = 3 }

    /// <summary>1 vũng nước tròn (hồ lớn = nhiều vòng chồng nhau). Bé không lội xuống nước, trừ khi đi trên cầu / bến gỗ.</summary>
    public struct WalkWater
    {
        public WalkWaterKind Kind;
        public float X, Y, R;
    }

    /// <summary>Lối gỗ bắc qua nước (cầu / bến thuyền): đoạn (X0,Y0)→(X1,Y1), rộng 2 × Half. Đi trên đó thì không bị nước chặn.</summary>
    public struct WalkBridge
    {
        public float X0, Y0, X1, Y1, Half;
        public int Landmark;
    }

    /// <summary>30 điểm mốc (6 mỗi nơi). View dựng hình riêng cho từng loại.</summary>
    public enum WalkLandmarkKind
    {
        Windmill = 0, OldOak = 1, RabbitBurrow = 2, CatRock = 3, DandelionHill = 4, Swing = 5,
        GiantMushroom = 6, FairyRing = 7, HollowTree = 8, MossLog = 9, StoneWell = 10, StoneLantern = 11,
        Bridge = 12, Pier = 13, DuckNest = 14, LotusPond = 15, Willow = 16, WaterWheel = 17,
        BigSpring = 18, Geyser = 19, MonkeyBath = 20, RedGate = 21, Cairn = 22, BambooGrove = 23,
        GiantCrystal = 24, GlowLake = 25, FireflyNest = 26, Stalagmites = 27, CrystalArch = 28, CaveMural = 29,
    }

    /// <summary>Cách đặt điểm mốc: chỗ trống / bờ hồ / cầu bắc ngang hồ / bến gỗ chìa ra hồ / vũng nước riêng (suối, hồ ngầm).</summary>
    public enum LandmarkSpot { Free = 0, Shore = 1, Across = 2, Pier = 3, Pool = 4 }

    public sealed class WalkLandmarkDef
    {
        public WalkLandmarkKind Kind;
        public string Name;
        public string Blurb;
        public LandmarkSpot Spot;

        /// <summary>Cỡ điểm mốc (mét): chừa chỗ trống quanh nó; tới gần R + DiscoverExtra là "tìm thấy". Pool: bán kính vũng nước.</summary>
        public float R;

        /// <summary>Nhà của bạn nhỏ sống ở nơi này.</summary>
        public bool FriendHome;
    }

    /// <summary>1 điểm mốc đã đặt lên bản đồ.</summary>
    public sealed class WalkLandmark
    {
        public int Index;
        public WalkLandmarkDef Def;
        public float X, Y;

        /// <summary>Hướng điểm mốc quay mặt (độ, như WalkProp.Yaw).</summary>
        public float Yaw;

        /// <summary>Tới gần bấy nhiêu mét (tính từ tâm) là tìm thấy.</summary>
        public float Reach;

        public string Name => Def.Name;
        public bool FriendHome => Def.FriendHome;
        public WalkLandmarkKind Kind => Def.Kind;
    }

    /// <summary>Tên + mô tả 30 điểm mốc (dữ liệu cố định, thứ tự = chỉ số lưu trong file, không đổi thứ tự).</summary>
    public static class WalkLandmarks
    {
        public const int PerPlace = 6;

        private static WalkLandmarkDef D(WalkLandmarkKind k, string name, string blurb, LandmarkSpot spot, float r, bool home = false) =>
            new WalkLandmarkDef { Kind = k, Name = name, Blurb = blurb, Spot = spot, R = r, FriendHome = home };

        public static readonly WalkLandmarkDef[][] ByPlace =
        {
            new[]   // Đồi Cỏ Gió
            {
                D(WalkLandmarkKind.Windmill, "Cối xay gió", "cánh quạt gỗ quay chầm chậm trong gió", LandmarkSpot.Free, 2.2f),
                D(WalkLandmarkKind.OldOak, "Cây sồi già", "tán lá rộng che mát cả một góc đồi", LandmarkSpot.Free, 2.4f),
                D(WalkLandmarkKind.RabbitBurrow, "Hang Thỏ Bông", "nhà của Thỏ Bông, cửa tròn xinh xắn", LandmarkSpot.Free, 1.6f, true),
                D(WalkLandmarkKind.CatRock, "Tảng đá hình mèo", "nhìn kỹ giống hệt một chú mèo đang ngủ", LandmarkSpot.Free, 1.8f),
                D(WalkLandmarkKind.DandelionHill, "Đồi bồ công anh", "gió thổi là bông bay trắng trời", LandmarkSpot.Free, 3f),
                D(WalkLandmarkKind.Swing, "Xích đu gỗ", "ai đó treo xích đu ở đây từ lâu lắm rồi", LandmarkSpot.Free, 1.8f),
            },
            new[]   // Rừng Nấm
            {
                D(WalkLandmarkKind.GiantMushroom, "Nấm khổng lồ", "cây nấm to hơn cả một ngôi nhà", LandmarkSpot.Free, 2.4f),
                D(WalkLandmarkKind.FairyRing, "Vòng nấm tiên", "nấm nhỏ mọc thành vòng tròn bí ẩn", LandmarkSpot.Free, 2.4f),
                D(WalkLandmarkKind.HollowTree, "Hốc cây của Sóc Nâu", "Sóc Nâu cất hạt dẻ trong hốc cây này", LandmarkSpot.Free, 2f, true),
                D(WalkLandmarkKind.MossLog, "Thân cây phủ rêu", "cây đổ lâu năm, rêu xanh mọc kín", LandmarkSpot.Free, 2.4f),
                D(WalkLandmarkKind.StoneWell, "Giếng đá cổ", "thả hòn sỏi xuống nghe vọng lại", LandmarkSpot.Free, 1.6f),
                D(WalkLandmarkKind.StoneLantern, "Đèn đá rêu phong", "ngọn đèn đá ai thắp giữa rừng sâu", LandmarkSpot.Free, 1.4f),
            },
            new[]   // Hồ Sương
            {
                D(WalkLandmarkKind.Bridge, "Cầu gỗ qua hồ", "đứng giữa cầu ngắm sương trên mặt hồ", LandmarkSpot.Across, 1.2f),
                D(WalkLandmarkKind.Pier, "Bến thuyền gỗ", "chiếc thuyền nhỏ buộc bên bến", LandmarkSpot.Pier, 1f),
                D(WalkLandmarkKind.DuckNest, "Tổ của Vịt Con", "tổ rơm ấm áp giữa đám lau", LandmarkSpot.Shore, 1.5f, true),
                D(WalkLandmarkKind.LotusPond, "Đầm sen", "sen hồng nở kín một góc hồ", LandmarkSpot.Shore, 1.6f),
                D(WalkLandmarkKind.Willow, "Cây liễu rủ", "cành liễu rủ chạm xuống mặt nước", LandmarkSpot.Shore, 2f),
                D(WalkLandmarkKind.WaterWheel, "Guồng nước", "guồng nước quay kẽo kẹt bên hồ", LandmarkSpot.Shore, 1.8f),
            },
            new[]   // Suối Nước Nóng
            {
                D(WalkLandmarkKind.BigSpring, "Suối lớn bốc hơi", "hơi nước ấm bốc lên mù mịt", LandmarkSpot.Pool, 3.2f),
                D(WalkLandmarkKind.Geyser, "Mạch nước phun", "chốc chốc lại phun vọt lên thật cao", LandmarkSpot.Free, 1.6f),
                D(WalkLandmarkKind.MonkeyBath, "Bồn tắm của Khỉ Tuyết", "Khỉ Tuyết hay ngâm mình ở đây", LandmarkSpot.Pool, 2f, true),
                D(WalkLandmarkKind.RedGate, "Cổng gỗ đỏ", "cổng gỗ sơn đỏ đứng giữa lối đi", LandmarkSpot.Free, 2f),
                D(WalkLandmarkKind.Cairn, "Tháp đá xếp", "những hòn đá ấm xếp chồng cao vút", LandmarkSpot.Free, 1.4f),
                D(WalkLandmarkKind.BambooGrove, "Rừng trúc", "gió lùa qua trúc nghe xào xạc", LandmarkSpot.Free, 2.6f),
            },
            new[]   // Hang Pha Lê
            {
                D(WalkLandmarkKind.GiantCrystal, "Pha lê khổng lồ", "khối pha lê to sáng rực cả hang", LandmarkSpot.Free, 2.2f),
                D(WalkLandmarkKind.GlowLake, "Hồ ngầm phát sáng", "mặt nước xanh lấp lánh trong bóng tối", LandmarkSpot.Pool, 3.6f),
                D(WalkLandmarkKind.FireflyNest, "Tổ Đom Đóm Pha Lê", "nơi các bạn đom đóm pha lê nghỉ ngơi", LandmarkSpot.Free, 1.6f, true),
                D(WalkLandmarkKind.Stalagmites, "Cột đá nhũ", "những cột đá nhũ mọc lên từ nền hang", LandmarkSpot.Free, 2.2f),
                D(WalkLandmarkKind.CrystalArch, "Vòm pha lê", "chui qua vòm thấy lấp lánh như trời sao", LandmarkSpot.Free, 2.2f),
                D(WalkLandmarkKind.CaveMural, "Vách đá có tranh", "ai đó vẽ hình các bé thú lên vách đá", LandmarkSpot.Free, 1.8f),
            },
        };

        public static WalkLandmarkDef Def(int place, int index)
        {
            WalkLandmarkDef[] list = ByPlace[Math.Max(0, Math.Min(ByPlace.Length - 1, place))];
            return list[Math.Max(0, Math.Min(list.Length - 1, index))];
        }

        /// <summary>Điểm mốc là nhà của bạn nhỏ ở nơi này (chỉ số).</summary>
        public static int FriendHome(int place)
        {
            WalkLandmarkDef[] list = ByPlace[Math.Max(0, Math.Min(ByPlace.Length - 1, place))];
            for (int i = 0; i < list.Length; i++)
                if (list[i].FriendHome) return i;
            return 0;
        }
    }

    /// <summary>
    /// Bản đồ khám phá của 1 nơi đi dạo (Phase 17, C# thuần): khu đất vuông 2 × Half mét, CỐ ĐỊNH theo nơi (lần sau tới vẫn đúng chỗ cũ,
    /// sương mù đã xua lưu theo đó). Có nước (ao, hồ lớn + cầu gỗ, suối nóng, hồ ngầm), 6 điểm mốc, đường mòn nối các điểm mốc với chỗ
    /// xuất phát (cây không mọc trên đường mòn nên luôn đi tới được), cây / đá / bụi rải theo kiểu từng nơi.
    /// Lưới ô 0,5 m dùng cho đi lại + tìm đường (A*), ô sương mù 2 m.
    /// </summary>
    public sealed class WalkMap
    {
        /// <summary>Cạnh ô lưới đi lại (mét).</summary>
        public const float Cell = 0.5f;

        /// <summary>Cạnh ô sương mù (mét).</summary>
        public const float FogCell = 2f;

        /// <summary>Bé coi như hình tròn bán kính bấy nhiêu khi va chạm.</summary>
        public const float PetRadius = 0.35f;

        /// <summary>Bé đi tới đâu thì sương mù tan quanh đó bấy nhiêu mét.</summary>
        public const float RevealRadius = 5f;

        /// <summary>Tới cách mép điểm mốc bấy nhiêu mét là tìm thấy.</summary>
        public const float DiscoverExtra = 2.5f;

        private const float BucketSize = 4f;

        private static readonly Dictionary<int, WalkMap> Cache = new Dictionary<int, WalkMap>();

        private readonly bool[] _blocked;
        private readonly bool[] _explorable;
        private readonly List<int>[] _buckets;
        private readonly int _bn;

        // ô nháp cho A* (dùng lại giữa các lần tìm đường)
        private readonly float[] _g;
        private readonly int[] _from;
        private readonly int[] _stamp;
        private readonly int[] _closed;
        private int _search;
        private readonly IntHeap _open = new IntHeap();

        public int Place { get; }

        /// <summary>Nửa cạnh khu đất (mét): X, Y chạy từ -Half tới +Half.</summary>
        public float Half { get; }

        /// <summary>Số ô lưới đi lại mỗi cạnh.</summary>
        public int N { get; }

        /// <summary>Số ô sương mù mỗi cạnh.</summary>
        public int FogN { get; }

        public float StartX { get; }
        public float StartY { get; }

        /// <summary>Hướng nhìn lúc xuất phát (radian, 0 = +Y "Bắc", quay theo chiều kim đồng hồ sang +X "Đông").</summary>
        public float StartYaw { get; }

        public readonly List<WalkProp> Props = new List<WalkProp>();
        public readonly List<WalkWater> Waters = new List<WalkWater>();
        public readonly List<WalkBridge> Bridges = new List<WalkBridge>();
        public readonly List<WalkLandmark> Landmarks = new List<WalkLandmark>();

        /// <summary>Đường mòn: mỗi đường là dãy x0, y0, x1, y1, ... (View vẽ lối đất, bản đồ nhỏ vẽ nét).</summary>
        public readonly List<float[]> Trails = new List<float[]>();

        /// <summary>Số ô sương mù khám phá được (bé đi tới gần được) — mẫu số của % khám phá.</summary>
        public int ExplorableCount { get; }

        /// <summary>Dựng mới (không dùng bản đã lưu sẵn) — test kiểm tra bản đồ luôn ra giống hệt nhau.</summary>
        public static WalkMap Generate(int place) => new WalkMap(Math.Max(0, Math.Min(WalkPlaces.Count - 1, place)));

        public static WalkMap For(int place)
        {
            place = Math.Max(0, Math.Min(WalkPlaces.Count - 1, place));
            lock (Cache)
            {
                if (!Cache.TryGetValue(place, out WalkMap m))
                {
                    m = new WalkMap(place);
                    Cache[place] = m;
                }
                return m;
            }
        }

        private WalkMap(int place)
        {
            Place = place;
            Half = 32f;
            N = (int)Math.Ceiling(2f * Half / Cell);
            FogN = (int)Math.Ceiling(2f * Half / FogCell);
            StartX = 0f;
            StartY = -Half + 4f;
            StartYaw = 0f;
            int cells = N * N;
            _g = new float[cells];
            _from = new int[cells];
            _stamp = new int[cells];
            _closed = new int[cells];
            _bn = (int)Math.Ceiling(2f * Half / BucketSize);
            _buckets = new List<int>[_bn * _bn];

            var rng = new SeededRandom(1000UL + (ulong)place * 7919UL, 17UL);
            BuildWaters(rng);
            PlaceLandmarks(rng);
            BuildTrails(rng);
            ScatterProps(rng);
            _blocked = BuildGrid(true);
            BuildBuckets();
            _explorable = new bool[FogN * FogN];
            ExplorableCount = ComputeExplorable();
        }

        // ================================================================== tra cứu

        public int CellOf(float x, float y)
        {
            int ix = (int)Math.Floor((x + Half) / Cell), iy = (int)Math.Floor((y + Half) / Cell);
            if (ix < 0 || iy < 0 || ix >= N || iy >= N) return -1;
            return iy * N + ix;
        }

        public float CellX(int c) => -Half + (c % N + 0.5f) * Cell;
        public float CellY(int c) => -Half + (c / N + 0.5f) * Cell;

        /// <summary>Bé đứng được ở đây (không vướng cây / đá / nước, trong khu đất). Đã tính sẵn bề ngang của bé.</summary>
        public bool Walkable(float x, float y)
        {
            int c = CellOf(x, y);
            return c >= 0 && !_blocked[c];
        }

        public bool InWater(float x, float y, float margin = 0f)
        {
            foreach (WalkWater w in Waters)
            {
                float dx = x - w.X, dy = y - w.Y, r = w.R + margin;
                if (dx * dx + dy * dy < r * r) return true;
            }
            return false;
        }

        /// <summary>Đang đứng trên cầu / bến gỗ nào (-1 = không).</summary>
        public int BridgeAt(float x, float y, float shrink = 0f)
        {
            for (int i = 0; i < Bridges.Count; i++)
            {
                WalkBridge b = Bridges[i];
                float dx = b.X1 - b.X0, dy = b.Y1 - b.Y0, len2 = dx * dx + dy * dy;
                if (len2 < 1e-6f) continue;
                float t = ((x - b.X0) * dx + (y - b.Y0) * dy) / len2;
                if (t < 0f || t > 1f) continue;
                float px = b.X0 + dx * t, py = b.Y0 + dy * t, lx = x - px, ly = y - py;
                float h = b.Half - shrink;
                if (lx * lx + ly * ly <= h * h) return i;
            }
            return -1;
        }

        public int FogIndex(float x, float y)
        {
            int ix = (int)Math.Floor((x + Half) / FogCell), iy = (int)Math.Floor((y + Half) / FogCell);
            if (ix < 0 || iy < 0 || ix >= FogN || iy >= FogN) return -1;
            return iy * FogN + ix;
        }

        public float FogX(int i) => -Half + (i % FogN + 0.5f) * FogCell;
        public float FogY(int i) => -Half + (i / FogN + 0.5f) * FogCell;

        /// <summary>Ô sương mù này có tính vào % khám phá không (bé tới gần được).</summary>
        public bool Explorable(int fog) => fog >= 0 && fog < _explorable.Length && _explorable[fog];

        // ================================================================== va chạm

        /// <summary>
        /// Đẩy bé (tròn bán kính r) ra khỏi cây / đá / lõi điểm mốc, khỏi nước (trừ lúc đang trên cầu gỗ), giữ trong khu đất.
        /// wasOnBridge: lúc trước bước này bé đang ở trên cầu — bước ra mép cầu mà dưới là nước thì bị giữ lại trên cầu.
        /// </summary>
        public void Collide(ref float x, ref float y, float r, bool wasOnBridge)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                int b = Bucket(x, y);
                if (b < 0) break;
                List<int> list = _buckets[b];
                if (list == null) break;
                foreach (int i in list)
                {
                    WalkProp p = Props[i];
                    float dx = x - p.X, dy = y - p.Y, min = p.R + r, d2 = dx * dx + dy * dy;
                    if (d2 >= min * min) continue;
                    float d = (float)Math.Sqrt(d2);
                    if (d < 1e-4f)
                    {
                        dx = 1f;
                        dy = 0f;
                        d = 1f;
                    }
                    x = p.X + dx / d * min;
                    y = p.Y + dy / d * min;
                }
            }

            if (BridgeAt(x, y) < 0)
            {
                float edge = r * 0.6f;
                if (wasOnBridge && InWater(x, y, edge))
                    KeepOnBridge(ref x, ref y, r);
                else
                    for (int pass = 0; pass < 3; pass++)
                    {
                        bool moved = false;
                        foreach (WalkWater w in Waters)
                        {
                            float dx = x - w.X, dy = y - w.Y, min = w.R + edge, d2 = dx * dx + dy * dy;
                            if (d2 >= min * min) continue;
                            float d = (float)Math.Sqrt(d2);
                            if (d < 1e-4f)
                            {
                                dx = 0f;
                                dy = -1f;
                                d = 1f;
                            }
                            x = w.X + dx / d * min;
                            y = w.Y + dy / d * min;
                            moved = true;
                        }
                        if (!moved) break;
                    }
            }

            float lim = Half - r;
            x = Math.Max(-lim, Math.Min(lim, x));
            y = Math.Max(-lim, Math.Min(lim, y));
        }

        /// <summary>Kéo bé về cây cầu gần nhất (bước ra mép cầu mà dưới là nước).</summary>
        private void KeepOnBridge(ref float x, ref float y, float r)
        {
            float best = float.MaxValue, bx = x, by = y;
            foreach (WalkBridge b in Bridges)
            {
                float dx = b.X1 - b.X0, dy = b.Y1 - b.Y0, len2 = dx * dx + dy * dy;
                if (len2 < 1e-6f) continue;
                float t = Math.Max(0f, Math.Min(1f, ((x - b.X0) * dx + (y - b.Y0) * dy) / len2));
                float px = b.X0 + dx * t, py = b.Y0 + dy * t, lx = x - px, ly = y - py;
                float l = (float)Math.Sqrt(lx * lx + ly * ly), h = Math.Max(0.05f, b.Half - 0.05f);
                if (l > h)
                {
                    lx = lx / l * h;
                    ly = ly / l * h;
                }
                float cx = px + lx, cy = py + ly, d = (cx - x) * (cx - x) + (cy - y) * (cy - y);
                if (d < best)
                {
                    best = d;
                    bx = cx;
                    by = cy;
                }
            }
            x = bx;
            y = by;
        }

        private int Bucket(float x, float y)
        {
            int ix = (int)Math.Floor((x + Half) / BucketSize), iy = (int)Math.Floor((y + Half) / BucketSize);
            if (ix < 0 || iy < 0 || ix >= _bn || iy >= _bn) return -1;
            return iy * _bn + ix;
        }

        private void BuildBuckets()
        {
            for (int i = 0; i < Props.Count; i++)
            {
                WalkProp p = Props[i];
                if (!p.Solid) continue;
                float reach = p.R + PetRadius + 1f;   // bé bước 1 nhịp không đi quá 1 m
                int x0 = (int)Math.Floor((p.X - reach + Half) / BucketSize), x1 = (int)Math.Floor((p.X + reach + Half) / BucketSize);
                int y0 = (int)Math.Floor((p.Y - reach + Half) / BucketSize), y1 = (int)Math.Floor((p.Y + reach + Half) / BucketSize);
                for (int by = Math.Max(0, y0); by <= Math.Min(_bn - 1, y1); by++)
                    for (int bx = Math.Max(0, x0); bx <= Math.Min(_bn - 1, x1); bx++)
                    {
                        int k = by * _bn + bx;
                        if (_buckets[k] == null) _buckets[k] = new List<int>();
                        _buckets[k].Add(i);
                    }
            }
        }

        // ================================================================== tìm đường (A*)

        /// <summary>
        /// Đường đi cho bé từ (sx, sy) tới (tx, ty): danh sách điểm (x, y) nối tiếp (không gồm chỗ đang đứng). Đích vướng cây / nước
        /// thì tới chỗ đứng được gần đích nhất (trong 4 m). Không tới được thì null.
        /// </summary>
        public List<float> FindPath(float sx, float sy, float tx, float ty) => FindPath(_blocked, sx, sy, tx, ty, true);

        /// <summary>Đoạn thẳng từ a tới b đi được (không vướng gì).</summary>
        public bool Clear(float ax, float ay, float bx, float by) => LineClear(_blocked, ax, ay, bx, by);

        private List<float> FindPath(bool[] blocked, float sx, float sy, float tx, float ty, bool smooth)
        {
            int s = CellOf(sx, sy), t = CellOf(tx, ty);
            if (s < 0) s = CellOf(Math.Max(-Half + 0.01f, Math.Min(Half - 0.01f, sx)), Math.Max(-Half + 0.01f, Math.Min(Half - 0.01f, sy)));
            if (s < 0) return null;
            if (blocked[s]) s = NearestFree(blocked, s, sx, sy, 3f);
            if (t < 0 || blocked[t]) t = NearestFree(blocked, t < 0 ? CellOf(Math.Max(-Half + 0.01f, Math.Min(Half - 0.01f, tx)),
                                                                                 Math.Max(-Half + 0.01f, Math.Min(Half - 0.01f, ty))) : t, tx, ty, 4f);
            if (s < 0 || t < 0) return null;
            bool exact = t == CellOf(tx, ty) && !blocked[t] && (!InWater(tx, ty) || BridgeAt(tx, ty) >= 0);   // sát mép nước: dừng giữa ô cho chắc trên bờ
            var cells = AStar(blocked, s, t);
            if (cells == null) return null;
            var pts = new List<float>();
            if (cells.Count == 0)
            {
                pts.Add(exact ? tx : CellX(t));
                pts.Add(exact ? ty : CellY(t));
                return pts;
            }
            // đổi ô thành điểm, điểm cuối = đúng chỗ đích nếu đích đứng được
            var raw = new List<float>();
            for (int i = 0; i < cells.Count; i++)
            {
                raw.Add(CellX(cells[i]));
                raw.Add(CellY(cells[i]));
            }
            if (exact)
            {
                raw[raw.Count - 2] = tx;
                raw[raw.Count - 1] = ty;
            }
            if (!smooth) return raw;
            // kéo thẳng đường: từ điểm đang đứng, nhảy tới điểm xa nhất còn nhìn thẳng được
            float cx = sx, cy = sy;
            int k = 0, n = raw.Count / 2;
            while (k < n)
            {
                int far = k;
                for (int j = n - 1; j > k; j--)
                    if (LineClear(blocked, cx, cy, raw[j * 2], raw[j * 2 + 1]))
                    {
                        far = j;
                        break;
                    }
                cx = raw[far * 2];
                cy = raw[far * 2 + 1];
                pts.Add(cx);
                pts.Add(cy);
                k = far + 1;
            }
            return pts;
        }

        private List<int> AStar(bool[] blocked, int s, int t)
        {
            if (s == t) return new List<int>();
            _search++;
            if (_search == int.MaxValue)
            {
                Array.Clear(_stamp, 0, _stamp.Length);
                Array.Clear(_closed, 0, _closed.Length);
                _search = 1;
            }
            int tx = t % N, ty = t / N;
            _open.Clear();
            _stamp[s] = _search;
            _g[s] = 0f;
            _from[s] = -1;
            _open.Push(s, Heuristic(s % N, s / N, tx, ty));
            const float Diag = 1.41421356f;
            while (_open.Count > 0)
            {
                int c = _open.Pop();
                if (_closed[c] == _search) continue;
                _closed[c] = _search;
                if (c == t)
                {
                    var path = new List<int>();
                    for (int p = t; p != s && p >= 0; p = _from[p]) path.Add(p);
                    path.Reverse();
                    return path;
                }
                int cx = c % N, cy = c / N;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = cx + dx, ny = cy + dy;
                        if (nx < 0 || ny < 0 || nx >= N || ny >= N) continue;
                        int nc = ny * N + nx;
                        if (blocked[nc] || _closed[nc] == _search) continue;
                        if (dx != 0 && dy != 0 && (blocked[cy * N + nx] || blocked[ny * N + cx])) continue;   // không lách góc
                        float g = _g[c] + (dx != 0 && dy != 0 ? Diag : 1f);
                        if (_stamp[nc] == _search && g >= _g[nc]) continue;
                        _stamp[nc] = _search;
                        _g[nc] = g;
                        _from[nc] = c;
                        _open.Push(nc, g + Heuristic(nx, ny, tx, ty));
                    }
            }
            return null;
        }

        private static float Heuristic(int ax, int ay, int bx, int by)
        {
            int dx = Math.Abs(ax - bx), dy = Math.Abs(ay - by);
            return Math.Max(dx, dy) + 0.41421356f * Math.Min(dx, dy);
        }

        /// <summary>Ô đứng được gần điểm (x, y) nhất, trong vòng `radius` mét quanh ô c (-1 = không có).</summary>
        private int NearestFree(bool[] blocked, int c, float x, float y, float radius)
        {
            if (c < 0) return -1;
            int cx = c % N, cy = c / N, k = (int)Math.Ceiling(radius / Cell), best = -1;
            float bestD = float.MaxValue;
            for (int dy = -k; dy <= k; dy++)
                for (int dx = -k; dx <= k; dx++)
                {
                    int nx = cx + dx, ny = cy + dy;
                    if (nx < 0 || ny < 0 || nx >= N || ny >= N) continue;
                    int nc = ny * N + nx;
                    if (blocked[nc]) continue;
                    float ex = CellX(nc) - x, ey = CellY(nc) - y, d = ex * ex + ey * ey;
                    if (d < bestD && d <= radius * radius)
                    {
                        bestD = d;
                        best = nc;
                    }
                }
            return best;
        }

        private bool LineClear(bool[] blocked, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay, len = (float)Math.Sqrt(dx * dx + dy * dy);
            int steps = Math.Max(1, (int)Math.Ceiling(len / (Cell * 0.5f)));
            for (int i = 0; i <= steps; i++)
            {
                float f = i / (float)steps;
                int c = CellOf(ax + dx * f, ay + dy * f);
                if (c < 0 || blocked[c]) return false;
            }
            return true;
        }

        // ================================================================== dựng bản đồ

        private void BuildWaters(SeededRandom rng)
        {
            switch (Place)
            {
                case 0: AddPond(rng, WalkWaterKind.Pond, 2.4f, 3.1f); break;
                case 1: AddPond(rng, WalkWaterKind.Pond, 1.8f, 2.4f); break;
                case 2:   // hồ lớn giữa bản đồ: 1 vòng chính + 3 vòng lồi ra cho bờ hồ cong tự nhiên
                {
                    float cx = Range(rng, -3f, 3f), cy = Range(rng, -1f, 4f);
                    Waters.Add(new WalkWater { Kind = WalkWaterKind.Lake, X = cx, Y = cy, R = 8.5f });
                    float a0 = Range(rng, 0f, 6.28f);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = a0 + i * 2.1f + Range(rng, -0.35f, 0.35f), d = Range(rng, 4.8f, 6.2f);
                        Waters.Add(new WalkWater { Kind = WalkWaterKind.Lake, X = cx + (float)Math.Cos(a) * d, Y = cy + (float)Math.Sin(a) * d, R = Range(rng, 4.4f, 5.8f) });
                    }
                    break;
                }
                case 3:
                    for (int i = 0; i < 3; i++) AddPond(rng, WalkWaterKind.HotPool, 1.3f, 2.1f);
                    break;
                default: AddPond(rng, WalkWaterKind.GlowPool, 1.5f, 2f); break;
            }
        }

        private void AddPond(SeededRandom rng, WalkWaterKind kind, float rMin, float rMax)
        {
            float r = Range(rng, rMin, rMax);
            for (int tries = 0; tries < 200; tries++)
            {
                float x = Range(rng, -Half + 6f, Half - 6f), y = Range(rng, -Half + 12f, Half - 6f);
                if (Dist(x, y, StartX, StartY) < 11f) continue;
                bool clash = false;
                foreach (WalkWater w in Waters)
                    if (Dist(x, y, w.X, w.Y) < w.R + r + 5f) clash = true;
                if (clash) continue;
                Waters.Add(new WalkWater { Kind = kind, X = x, Y = y, R = r });
                return;
            }
        }

        private void PlaceLandmarks(SeededRandom rng)
        {
            WalkLandmarkDef[] defs = WalkLandmarks.ByPlace[Place];
            for (int i = 0; i < defs.Length; i++)
            {
                WalkLandmarkDef d = defs[i];
                var lm = new WalkLandmark { Index = i, Def = d, Yaw = Range(rng, 0f, 360f), Reach = d.R + DiscoverExtra };
                switch (d.Spot)
                {
                    case LandmarkSpot.Across: PlaceBridge(rng, lm); break;
                    case LandmarkSpot.Pier: PlacePier(rng, lm); break;
                    case LandmarkSpot.Shore: PlaceShore(rng, lm); break;
                    case LandmarkSpot.Pool:
                    {
                        FindFree(rng, d.R + 1.5f, 13f, out lm.X, out lm.Y);
                        Waters.Add(new WalkWater
                        {
                            Kind = Place == 4 ? WalkWaterKind.GlowPool : WalkWaterKind.HotPool, X = lm.X, Y = lm.Y, R = d.R,
                        });
                        break;
                    }
                    default: FindFree(rng, d.R + 1.5f, 13f, out lm.X, out lm.Y); break;
                }
                Landmarks.Add(lm);
                AddCores(lm);
            }
        }

        /// <summary>Chỗ trống cho điểm mốc: xa chỗ xuất phát, xa nước + cầu, cách các điểm mốc khác ít nhất `gap` mét (khó quá thì nới dần).</summary>
        private void FindFree(SeededRandom rng, float clear, float gap, out float px, out float py)
        {
            px = 0f;
            py = 0f;
            float m = Half - 5f - clear * 0.5f;
            for (int tries = 0; tries < 400; tries++)
            {
                if (tries > 0 && tries % 40 == 0) gap *= 0.9f;
                float x = Range(rng, -m, m), y = Range(rng, -Half + 9f, m);
                if (Dist(x, y, StartX, StartY) < 10f + clear) continue;
                if (InWater(x, y, clear + 1f) || NearBridge(x, y, clear + 1f)) continue;
                bool ok = true;
                foreach (WalkLandmark o in Landmarks)
                    if (Dist(x, y, o.X, o.Y) < gap) ok = false;
                if (!ok) continue;
                px = x;
                py = y;
                return;
            }
            px = Range(rng, -m, m);
            py = Range(rng, 0f, m);
        }

        private bool NearBridge(float x, float y, float margin)
        {
            foreach (WalkBridge b in Bridges)
                if (SegDist(x, y, b.X0, b.Y0, b.X1, b.Y1) < b.Half + margin) return true;
            return false;
        }

        /// <summary>Từ tâm hồ đi theo hướng (dx, dy) tới khi ra khỏi mọi vòng nước + `extra` mét: điểm trên bờ.</summary>
        private void ShorePoint(float cx, float cy, float dx, float dy, float extra, out float x, out float y)
        {
            float t = 0f;
            x = cx;
            y = cy;
            for (int i = 0; i < 400; i++)
            {
                t += 0.1f;
                x = cx + dx * t;
                y = cy + dy * t;
                if (!InWater(x, y, extra)) return;
            }
        }

        private WalkWater MainLake()
        {
            foreach (WalkWater w in Waters)
                if (w.Kind == WalkWaterKind.Lake) return w;
            return Waters.Count > 0 ? Waters[0] : new WalkWater { X = 0f, Y = 0f, R = 1f };
        }

        /// <summary>Cầu gỗ bắc ngang hồ theo hướng gần Nam–Bắc (đi tắt qua hồ). Điểm mốc ở giữa cầu.</summary>
        private void PlaceBridge(SeededRandom rng, WalkLandmark lm)
        {
            WalkWater lake = MainLake();
            float a = Range(rng, 1.15f, 2f);   // ~66°..115°: chĩa lên phía Bắc
            float dx = (float)Math.Cos(a), dy = (float)Math.Sin(a);
            ShorePoint(lake.X, lake.Y, dx, dy, 0f, out float ex1, out float ey1);
            ShorePoint(lake.X, lake.Y, -dx, -dy, 0f, out float ex0, out float ey0);
            const float Over = 1.6f;   // chân cầu gác lên bờ
            Bridges.Add(new WalkBridge
            {
                X0 = ex0 - dx * Over, Y0 = ey0 - dy * Over, X1 = ex1 + dx * Over, Y1 = ey1 + dy * Over, Half = 0.85f, Landmark = lm.Index,
            });
            lm.X = (ex0 + ex1) * 0.5f;
            lm.Y = (ey0 + ey1) * 0.5f;
            lm.Yaw = (float)(Math.Atan2(dx, dy) * 180.0 / Math.PI);
            lm.Reach = lm.Def.R + DiscoverExtra;
        }

        /// <summary>Bến thuyền: lối gỗ từ bờ chìa ra hồ 4,5 m (đầu bến là điểm mốc). Tránh xa chân cầu.</summary>
        private void PlacePier(SeededRandom rng, WalkLandmark lm)
        {
            WalkWater lake = MainLake();
            for (int tries = 0; tries < 60; tries++)
            {
                float a = Range(rng, 0f, 6.28f), dx = (float)Math.Cos(a), dy = (float)Math.Sin(a);
                ShorePoint(lake.X, lake.Y, dx, dy, 0f, out float sx, out float sy);
                if (Math.Abs(sx) > Half - 6f || Math.Abs(sy) > Half - 6f || NearBridge(sx, sy, 5f)) continue;
                if (Dist(sx, sy, StartX, StartY) < 8f) continue;
                Bridges.Add(new WalkBridge { X0 = sx + dx * 1.6f, Y0 = sy + dy * 1.6f, X1 = sx - dx * 4.5f, Y1 = sy - dy * 4.5f, Half = 0.7f, Landmark = lm.Index });
                lm.X = sx - dx * 3.6f;
                lm.Y = sy - dy * 3.6f;
                lm.Yaw = (float)(Math.Atan2(-dx, -dy) * 180.0 / Math.PI);
                return;
            }
            PlaceShore(rng, lm);
        }

        /// <summary>Điểm mốc ven hồ: trên bờ, quay mặt ra hồ, cách các điểm mốc khác ≥ 9 m.</summary>
        private void PlaceShore(SeededRandom rng, WalkLandmark lm)
        {
            WalkWater lake = MainLake();
            float gap = 10f;
            for (int tries = 0; tries < 300; tries++)
            {
                if (tries > 0 && tries % 30 == 0) gap *= 0.9f;
                float a = Range(rng, 0f, 6.28f), dx = (float)Math.Cos(a), dy = (float)Math.Sin(a);
                ShorePoint(lake.X, lake.Y, dx, dy, lm.Def.R + 0.6f, out float x, out float y);
                if (Math.Abs(x) > Half - 4f || Math.Abs(y) > Half - 4f || Dist(x, y, StartX, StartY) < 8f) continue;
                if (NearBridge(x, y, lm.Def.R + 1.2f)) continue;
                bool ok = true;
                foreach (WalkLandmark o in Landmarks)
                    if (Dist(x, y, o.X, o.Y) < gap) ok = false;
                if (!ok) continue;
                lm.X = x;
                lm.Y = y;
                lm.Yaw = (float)(Math.Atan2(-dx, -dy) * 180.0 / Math.PI);   // quay mặt ra hồ
                return;
            }
            FindFree(rng, lm.Def.R + 1.5f, 8f, out lm.X, out lm.Y);
        }

        /// <summary>Lõi va chạm vô hình của điểm mốc (cối xay, gốc cây, tảng đá...). Điểm mốc đi xuyên được (vòng nấm, đồi hoa) thì không có.</summary>
        private void AddCores(WalkLandmark lm)
        {
            float yaw = lm.Yaw * (float)Math.PI / 180f, fx = (float)Math.Sin(yaw), fy = (float)Math.Cos(yaw);   // hướng mặt
            float rx = fy, ry = -fx;   // hướng ngang (bên phải)
            void Core(float side, float forward, float r) =>
                Props.Add(new WalkProp { Kind = WalkPropKind.Core, X = lm.X + rx * side + fx * forward, Y = lm.Y + ry * side + fy * forward, R = r, Size = 1f, Landmark = lm.Index });
            switch (lm.Kind)
            {
                case WalkLandmarkKind.Windmill: Core(0f, 0f, 1.5f); break;
                case WalkLandmarkKind.OldOak: Core(0f, 0f, 0.9f); break;
                case WalkLandmarkKind.RabbitBurrow: Core(0f, -0.3f, 0.8f); break;
                case WalkLandmarkKind.CatRock: Core(0f, 0f, 1.25f); break;
                case WalkLandmarkKind.Swing:
                    Core(-1.05f, 0f, 0.15f);
                    Core(1.05f, 0f, 0.15f);
                    break;
                case WalkLandmarkKind.GiantMushroom: Core(0f, 0f, 0.85f); break;
                case WalkLandmarkKind.HollowTree: Core(0f, -0.2f, 1.25f); break;
                case WalkLandmarkKind.MossLog:
                    Core(-1.4f, 0f, 0.55f);
                    Core(0f, 0f, 0.6f);
                    Core(1.4f, 0f, 0.55f);
                    break;
                case WalkLandmarkKind.StoneWell: Core(0f, 0f, 0.9f); break;
                case WalkLandmarkKind.StoneLantern: Core(0f, 0f, 0.45f); break;
                case WalkLandmarkKind.DuckNest: Core(0f, 0f, 0.55f); break;
                case WalkLandmarkKind.Willow: Core(0f, 0f, 0.7f); break;
                case WalkLandmarkKind.WaterWheel: Core(0f, 0.3f, 0.9f); break;
                case WalkLandmarkKind.Geyser: Core(0f, 0f, 0.6f); break;
                case WalkLandmarkKind.RedGate:
                    Core(-1.3f, 0f, 0.22f);
                    Core(1.3f, 0f, 0.22f);
                    break;
                case WalkLandmarkKind.Cairn: Core(0f, 0f, 0.6f); break;
                case WalkLandmarkKind.BambooGrove:   // bụi trúc vòng quanh, chừa khoảng trống ở giữa + 1 lối vào phía trước
                    for (int k = 0; k < 9; k++)
                    {
                        float a = (k + 0.5f) / 9f * (float)Math.PI * 2f;
                        if (Math.Abs(Math.Sin(a * 0.5f)) < 0.2f) continue;   // lối vào
                        float s = (float)Math.Sin(a) * 2.2f, f = (float)Math.Cos(a) * 2.2f;
                        Core(s, f, 0.35f);
                    }
                    break;
                case WalkLandmarkKind.GiantCrystal: Core(0f, 0f, 1.05f); break;
                case WalkLandmarkKind.FireflyNest: Core(0f, 0f, 0.5f); break;
                case WalkLandmarkKind.Stalagmites:
                    Core(-0.9f, 0.2f, 0.45f);
                    Core(0.8f, -0.3f, 0.5f);
                    Core(0.1f, 0.9f, 0.4f);
                    break;
                case WalkLandmarkKind.CrystalArch:
                    Core(-1.6f, 0f, 0.5f);
                    Core(1.6f, 0f, 0.5f);
                    break;
                case WalkLandmarkKind.CaveMural: Core(0f, 0.6f, 1f); break;
            }
        }

        /// <summary>
        /// Đường mòn: nối chỗ xuất phát + các điểm mốc bằng cây khung ngắn nhất (thêm 1 đường vòng cho có lối khác), mỗi đoạn tìm bằng A*
        /// trên lưới chỉ có nước + lõi điểm mốc (cây chưa mọc), rồi uốn nhẹ cho tự nhiên.
        /// </summary>
        private void BuildTrails(SeededRandom rng)
        {
            bool[] grid = BuildGrid(false);
            int n = Landmarks.Count + 1;
            var nx = new float[n];
            var ny = new float[n];
            nx[0] = StartX;
            ny[0] = StartY;
            for (int i = 0; i < Landmarks.Count; i++)
            {
                nx[i + 1] = Landmarks[i].X;
                ny[i + 1] = Landmarks[i].Y;
            }
            // cây khung ngắn nhất (Prim)
            var inTree = new bool[n];
            var edges = new List<(int a, int b)>();
            inTree[0] = true;
            for (int added = 1; added < n; added++)
            {
                float best = float.MaxValue;
                int ba = -1, bb = -1;
                for (int a = 0; a < n; a++)
                {
                    if (!inTree[a]) continue;
                    for (int b = 0; b < n; b++)
                    {
                        if (inTree[b]) continue;
                        float d = Dist(nx[a], ny[a], nx[b], ny[b]);
                        if (d < best)
                        {
                            best = d;
                            ba = a;
                            bb = b;
                        }
                    }
                }
                if (bb < 0) break;
                inTree[bb] = true;
                edges.Add((ba, bb));
            }
            // thêm 1 đường vòng: cặp gần nhất chưa nối
            float loop = float.MaxValue;
            int la = -1, lb = -1;
            for (int a = 1; a < n; a++)
                for (int b = a + 1; b < n; b++)
                {
                    if (edges.Exists(e => (e.a == a && e.b == b) || (e.a == b && e.b == a))) continue;
                    float d = Dist(nx[a], ny[a], nx[b], ny[b]);
                    if (d < loop)
                    {
                        loop = d;
                        la = a;
                        lb = b;
                    }
                }
            if (la > 0) edges.Add((la, lb));

            foreach ((int a, int b) in edges)
            {
                List<float> path = FindPath(grid, nx[a], ny[a], nx[b], ny[b], true);
                if (path == null) continue;
                var pts = new List<float> { nx[a], ny[a] };
                pts.AddRange(path);
                // đầu đường nằm trong lõi điểm mốc (cối xay, giữa vũng nước...): bỏ đi, đường mòn dừng ở mép
                while (pts.Count > 4 && Blocked(grid, pts[0], pts[1])) pts.RemoveRange(0, 2);
                while (pts.Count > 4 && Blocked(grid, pts[pts.Count - 2], pts[pts.Count - 1])) pts.RemoveRange(pts.Count - 2, 2);
                if (pts.Count < 4) continue;
                Trails.Add(Wobble(grid, rng, pts));
            }
        }

        private bool Blocked(bool[] grid, float x, float y)
        {
            int c = CellOf(x, y);
            return c < 0 || grid[c];
        }

        /// <summary>Chia đường thành đoạn ~2,5 m, đẩy lệch nhẹ sang ngang (vẫn đi được) cho đường mòn cong tự nhiên.</summary>
        private float[] Wobble(bool[] grid, SeededRandom rng, List<float> pts)
        {
            var res = new List<float> { pts[0], pts[1] };
            for (int i = 2; i + 1 < pts.Count; i += 2)
            {
                float ax = pts[i - 2], ay = pts[i - 1], bx = pts[i], by = pts[i + 1];
                float len = Dist(ax, ay, bx, by);
                int pieces = Math.Max(1, (int)Math.Round(len / 2.5f));
                float px = -(by - ay) / Math.Max(1e-3f, len), py = (bx - ax) / Math.Max(1e-3f, len);
                for (int k = 1; k <= pieces; k++)
                {
                    float f = k / (float)pieces, x = ax + (bx - ax) * f, y = ay + (by - ay) * f;
                    if (k < pieces)
                    {
                        float off = Range(rng, -0.8f, 0.8f), wx = x + px * off, wy = y + py * off;
                        int c = CellOf(wx, wy);
                        if (c >= 0 && !grid[c])
                        {
                            x = wx;
                            y = wy;
                        }
                    }
                    res.Add(x);
                    res.Add(y);
                }
            }
            return res.ToArray();
        }

        private struct Scatter
        {
            public WalkPropKind Kind;
            public int Count;
            public float RMin, RMax, SizeMin, SizeMax;

            /// <summary>Tỉ lệ mọc thành cụm cạnh cây cùng loại (rừng, bụi trúc, cụm pha lê).</summary>
            public float Cluster;

            public bool NearWater;
        }

        private static Scatter S(WalkPropKind k, int count, float rMin, float rMax, float sMin, float sMax, float cluster = 0f, bool nearWater = false) =>
            new Scatter { Kind = k, Count = count, RMin = rMin, RMax = rMax, SizeMin = sMin, SizeMax = sMax, Cluster = cluster, NearWater = nearWater };

        private static readonly Scatter[][] ScatterByPlace =
        {
            new[]   // Đồi Cỏ Gió: đồi thoáng, cây lác đác
            {
                S(WalkPropKind.Tree, 30, 0.45f, 0.6f, 0.9f, 1.35f, 0.35f), S(WalkPropKind.Bush, 38, 0.4f, 0.55f, 0.8f, 1.25f, 0.3f),
                S(WalkPropKind.Rock, 25, 0.3f, 0.6f, 0.7f, 1.3f), S(WalkPropKind.Stump, 7, 0.32f, 0.38f, 0.9f, 1.1f),
                S(WalkPropKind.Flowers, 52, 0f, 0f, 0.7f, 1.3f, 0.3f),
            },
            new[]   // Rừng Nấm: rừng rậm, nấm khắp gốc cây
            {
                S(WalkPropKind.Tree, 70, 0.5f, 0.7f, 1f, 1.5f, 0.6f), S(WalkPropKind.Pine, 30, 0.45f, 0.6f, 1f, 1.5f, 0.5f),
                S(WalkPropKind.Mushroom, 50, 0f, 0f, 0.6f, 1.5f, 0.5f), S(WalkPropKind.Log, 9, 0.5f, 0.55f, 0.9f, 1.2f),
                S(WalkPropKind.Bush, 27, 0.4f, 0.55f, 0.8f, 1.2f, 0.4f), S(WalkPropKind.Stump, 11, 0.32f, 0.4f, 0.9f, 1.2f),
            },
            new[]   // Hồ Sương: cây ven hồ, lau sậy sát mép nước
            {
                S(WalkPropKind.Tree, 32, 0.45f, 0.6f, 0.9f, 1.35f, 0.4f), S(WalkPropKind.Reed, 60, 0f, 0f, 0.7f, 1.3f, 0.5f, true),
                S(WalkPropKind.Rock, 21, 0.3f, 0.55f, 0.7f, 1.2f), S(WalkPropKind.Bush, 27, 0.4f, 0.55f, 0.8f, 1.2f, 0.3f),
                S(WalkPropKind.Flowers, 34, 0f, 0f, 0.7f, 1.2f, 0.3f),
            },
            new[]   // Suối Nước Nóng: đá tảng, trúc, thông
            {
                S(WalkPropKind.Boulder, 30, 0.8f, 1.4f, 0.9f, 1.4f, 0.3f), S(WalkPropKind.Rock, 34, 0.3f, 0.6f, 0.7f, 1.3f, 0.3f),
                S(WalkPropKind.Bamboo, 46, 0.28f, 0.32f, 1f, 1.45f, 0.75f), S(WalkPropKind.Pine, 21, 0.45f, 0.6f, 1f, 1.4f, 0.4f),
                S(WalkPropKind.Flowers, 23, 0f, 0f, 0.7f, 1.2f, 0.3f),
            },
            new[]   // Hang Pha Lê: vách đá, pha lê, măng đá, nấm phát sáng
            {
                S(WalkPropKind.Boulder, 48, 0.9f, 1.6f, 1f, 1.6f, 0.45f), S(WalkPropKind.Crystal, 44, 0.35f, 0.6f, 0.8f, 1.6f, 0.7f),
                S(WalkPropKind.Stalagmite, 34, 0.35f, 0.5f, 0.8f, 1.5f, 0.4f), S(WalkPropKind.Mushroom, 32, 0f, 0f, 0.6f, 1.3f, 0.5f),
                S(WalkPropKind.Rock, 23, 0.3f, 0.55f, 0.7f, 1.2f),
            },
        };

        private void ScatterProps(SeededRandom rng)
        {
            foreach (Scatter s in ScatterByPlace[Place])
            {
                int first = Props.Count;
                for (int k = 0; k < s.Count; k++)
                {
                    float r = Range(rng, s.RMin, s.RMax), size = Range(rng, s.SizeMin, s.SizeMax);
                    for (int tries = 0; tries < 40; tries++)
                    {
                        float x, y;
                        if (Props.Count > first && rng.NextDouble() < s.Cluster)   // mọc thành cụm
                        {
                            WalkProp near = Props[first + rng.Next(Props.Count - first)];
                            float a = Range(rng, 0f, 6.28f), d = near.R + r + Range(rng, 0.6f, 2.4f);
                            x = near.X + (float)Math.Cos(a) * d;
                            y = near.Y + (float)Math.Sin(a) * d;
                        }
                        else
                        {
                            x = Range(rng, -Half + 0.8f, Half - 0.8f);
                            y = Range(rng, -Half + 0.8f, Half - 0.8f);
                        }
                        if (!PropFits(s, x, y, r)) continue;
                        Props.Add(new WalkProp { Kind = s.Kind, X = x, Y = y, R = r, Size = size, Yaw = Range(rng, 0f, 360f), Landmark = -1 });
                        break;
                    }
                }
            }
        }

        private bool PropFits(Scatter s, float x, float y, float r)
        {
            bool solid = r > 0f;
            float body = solid ? r : 0.25f;
            if (Math.Abs(x) > Half - 0.8f || Math.Abs(y) > Half - 0.8f) return false;
            if (Dist(x, y, StartX, StartY) < 4.5f + body) return false;
            if (s.NearWater)
            {
                bool shore = false;
                foreach (WalkWater w in Waters)
                {
                    float d = Dist(x, y, w.X, w.Y);
                    if (d < w.R - 0.5f) return false;
                    if (d < w.R + 1.1f) shore = true;
                }
                if (!shore) return false;
            }
            else if (InWater(x, y, body + 0.4f)) return false;
            if (NearBridge(x, y, body + 0.6f)) return false;
            float trailGap = solid ? r + 1.3f : 0.75f;
            foreach (float[] t in Trails)
                for (int i = 2; i + 1 < t.Length; i += 2)
                    if (SegDist(x, y, t[i - 2], t[i - 1], t[i], t[i + 1]) < trailGap) return false;
            foreach (WalkLandmark lm in Landmarks)
            {
                float keep = lm.Def.Spot == LandmarkSpot.Pool ? lm.Def.R + 1.2f : lm.Def.R + 1f;
                if (Dist(x, y, lm.X, lm.Y) < keep + body + (solid ? 1.2f : 0.4f)) return false;
            }
            foreach (WalkProp p in Props)
            {
                float min = solid && p.Solid ? r + p.R + 0.5f : Math.Max(body, 0.25f) + Math.Max(p.R, 0.25f) + 0.15f;
                if (Dist(x, y, p.X, p.Y) < min) return false;
            }
            return true;
        }

        /// <summary>Lưới chặn: nước (trừ cầu gỗ), vật rắn (đã cộng bề ngang của bé), mép khu đất. withProps = false: chỉ nước + lõi điểm mốc (lúc vẽ đường mòn).</summary>
        private bool[] BuildGrid(bool withProps)
        {
            var g = new bool[N * N];
            float edge = PetRadius * 0.6f, margin = Half - PetRadius - 0.05f;
            for (int c = 0; c < g.Length; c++)
            {
                float x = CellX(c), y = CellY(c);
                if (Math.Abs(x) > margin || Math.Abs(y) > margin)
                {
                    g[c] = true;
                    continue;
                }
                if (InWater(x, y, edge) && BridgeAt(x, y, 0.05f) < 0) g[c] = true;
            }
            foreach (WalkProp p in Props)
            {
                if (!p.Solid || (!withProps && p.Kind != WalkPropKind.Core)) continue;
                float reach = p.R + PetRadius;
                int x0 = Math.Max(0, (int)Math.Floor((p.X - reach + Half) / Cell)), x1 = Math.Min(N - 1, (int)Math.Floor((p.X + reach + Half) / Cell));
                int y0 = Math.Max(0, (int)Math.Floor((p.Y - reach + Half) / Cell)), y1 = Math.Min(N - 1, (int)Math.Floor((p.Y + reach + Half) / Cell));
                for (int iy = y0; iy <= y1; iy++)
                    for (int ix = x0; ix <= x1; ix++)
                    {
                        int c = iy * N + ix;
                        if (Dist(CellX(c), CellY(c), p.X, p.Y) < reach) g[c] = true;
                    }
            }
            return g;
        }

        /// <summary>Ô sương mù nào khám phá được: trong tầm RevealRadius (trừ 0,75 m cho chắc) của 1 ô bé đi tới được từ chỗ xuất phát.</summary>
        private int ComputeExplorable()
        {
            var seen = new bool[N * N];
            var queue = new Queue<int>();
            int s = CellOf(StartX, StartY);
            if (s < 0) return 0;
            if (_blocked[s]) s = NearestFree(_blocked, s, StartX, StartY, 3f);
            if (s < 0) return 0;
            seen[s] = true;
            queue.Enqueue(s);
            float reach = RevealRadius - 0.75f;
            int k = (int)Math.Ceiling(reach / FogCell) + 1;
            while (queue.Count > 0)
            {
                int c = queue.Dequeue();
                float x = CellX(c), y = CellY(c);
                int fc = FogIndex(x, y);
                if (fc >= 0)
                {
                    int fx = fc % FogN, fy = fc / FogN;
                    for (int dy = -k; dy <= k; dy++)
                        for (int dx = -k; dx <= k; dx++)
                        {
                            int ax = fx + dx, ay = fy + dy;
                            if (ax < 0 || ay < 0 || ax >= FogN || ay >= FogN) continue;
                            int f = ay * FogN + ax;
                            if (_explorable[f]) continue;
                            if (Dist(FogX(f), FogY(f), x, y) <= reach) _explorable[f] = true;
                        }
                }
                int cx = c % N, cy = c / N;
                if (cx > 0) Visit(c - 1);
                if (cx < N - 1) Visit(c + 1);
                if (cy > 0) Visit(c - N);
                if (cy < N - 1) Visit(c + N);
            }
            int count = 0;
            foreach (bool e in _explorable)
                if (e) count++;
            return count;

            void Visit(int n)
            {
                if (seen[n] || _blocked[n]) return;
                seen[n] = true;
                queue.Enqueue(n);
            }
        }

        /// <summary>Có đi bộ tới được điểm này từ chỗ xuất phát không (tìm đường) — dùng cho test + kiểm tra bản đồ.</summary>
        public bool Reachable(float x, float y) => FindPath(StartX, StartY, x, y) != null;

        // ================================================================== tiện ích

        private static float Range(SeededRandom rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);

        public static float Dist(float ax, float ay, float bx, float by)
        {
            float dx = ax - bx, dy = ay - by;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        public static float SegDist(float x, float y, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay, len2 = dx * dx + dy * dy;
            float t = len2 > 1e-6f ? Math.Max(0f, Math.Min(1f, ((x - ax) * dx + (y - ay) * dy) / len2)) : 0f;
            return Dist(x, y, ax + dx * t, ay + dy * t);
        }

        /// <summary>Hàng đợi ưu tiên (min-heap) số nguyên theo khóa float — cho A*.</summary>
        private sealed class IntHeap
        {
            private int[] _items = new int[256];
            private float[] _keys = new float[256];

            public int Count { get; private set; }

            public void Clear() => Count = 0;

            public void Push(int item, float key)
            {
                if (Count == _items.Length)
                {
                    Array.Resize(ref _items, Count * 2);
                    Array.Resize(ref _keys, Count * 2);
                }
                int i = Count++;
                while (i > 0)
                {
                    int p = (i - 1) >> 1;
                    if (_keys[p] <= key) break;
                    _items[i] = _items[p];
                    _keys[i] = _keys[p];
                    i = p;
                }
                _items[i] = item;
                _keys[i] = key;
            }

            public int Pop()
            {
                int top = _items[0];
                int last = _items[--Count];
                float key = _keys[Count];
                int i = 0;
                while (true)
                {
                    int l = i * 2 + 1;
                    if (l >= Count) break;
                    int r = l + 1, m = r < Count && _keys[r] < _keys[l] ? r : l;
                    if (_keys[m] >= key) break;
                    _items[i] = _items[m];
                    _keys[i] = _keys[m];
                    i = m;
                }
                if (Count > 0)
                {
                    _items[i] = last;
                    _keys[i] = key;
                }
                return top;
            }
        }
    }

    /// <summary>
    /// Sương mù đã xua của 1 nơi (mỗi ô sương mù 1 bit). Lưu trong file dưới dạng chuỗi base64; đếm ô khám phá được để ra % khám phá.
    /// </summary>
    public sealed class WalkFog
    {
        private readonly WalkMap _map;
        private readonly byte[] _bits;

        public WalkFog(WalkMap map, string saved = null)
        {
            _map = map ?? throw new ArgumentNullException(nameof(map));
            _bits = new byte[(map.FogN * map.FogN + 7) / 8];
            if (!string.IsNullOrEmpty(saved))
            {
                try
                {
                    byte[] b = Convert.FromBase64String(saved);
                    Array.Copy(b, _bits, Math.Min(b.Length, _bits.Length));
                }
                catch (FormatException)
                {
                    // chuỗi hỏng: coi như chưa khám phá gì
                }
            }
            for (int i = 0; i < map.FogN * map.FogN; i++)
                if (Has(i) && map.Explorable(i)) Revealed++;
        }

        public WalkMap Map => _map;

        /// <summary>Số ô khám phá được đã xua sương.</summary>
        public int Revealed { get; private set; }

        /// <summary>Tăng mỗi lần có ô mới tan sương (bản đồ nhỏ vẽ lại khi số này đổi).</summary>
        public int Version { get; private set; }

        public float Explored01 => _map.ExplorableCount > 0 ? Math.Min(1f, Revealed / (float)_map.ExplorableCount) : 0f;

        public bool Has(int fog) => fog >= 0 && fog < _map.FogN * _map.FogN && (_bits[fog >> 3] & (1 << (fog & 7))) != 0;

        /// <summary>Xua sương quanh (x, y) trong bán kính r. Trả về số ô khám phá được vừa tan sương.</summary>
        public int Reveal(float x, float y, float r)
        {
            int n = _map.FogN, gained = 0;
            float cell = WalkMap.FogCell;
            int x0 = Math.Max(0, (int)Math.Floor((x - r + _map.Half) / cell)), x1 = Math.Min(n - 1, (int)Math.Floor((x + r + _map.Half) / cell));
            int y0 = Math.Max(0, (int)Math.Floor((y - r + _map.Half) / cell)), y1 = Math.Min(n - 1, (int)Math.Floor((y + r + _map.Half) / cell));
            bool any = false;
            for (int iy = y0; iy <= y1; iy++)
                for (int ix = x0; ix <= x1; ix++)
                {
                    int f = iy * n + ix;
                    if (Has(f) || WalkMap.Dist(_map.FogX(f), _map.FogY(f), x, y) > r) continue;
                    _bits[f >> 3] |= (byte)(1 << (f & 7));
                    any = true;
                    if (!_map.Explorable(f)) continue;
                    Revealed++;
                    gained++;
                }
            if (any) Version++;
            return gained;
        }

        /// <summary>Gộp sương đã xua của lượt dạo vào bản lưu (bit nào có ở 1 trong 2 là có).</summary>
        public void Merge(WalkFog other)
        {
            if (other == null || other._map != _map) return;
            bool any = false;
            for (int i = 0; i < _bits.Length; i++)
            {
                byte b = (byte)(_bits[i] | other._bits[i]);
                if (b == _bits[i]) continue;
                _bits[i] = b;
                any = true;
            }
            if (!any) return;
            Revealed = 0;
            for (int i = 0; i < _map.FogN * _map.FogN; i++)
                if (Has(i) && _map.Explorable(i)) Revealed++;
            Version++;
        }

        public WalkFog Clone() => new WalkFog(_map, Save());

        public string Save() => Convert.ToBase64String(_bits);
    }
}
