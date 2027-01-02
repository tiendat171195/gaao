using System;
using System.Collections.Generic;

namespace PawAI.Garden
{
    /// <summary>"Điều lạ hôm nay": thứ bay ngang trời / trôi quanh đường, mỗi chuyến 2 thứ khác nhau (2/1, Dat: "tránh đi 1 lần là chán"). Chỉ thêm vào cuối, file lưu nhớ theo số.</summary>
    public enum WalkWonder
    {
        /// <summary>Khinh khí cầu sọc màu bay thong thả trên đồi.</summary>
        Balloons = 0,
        /// <summary>Diều giấy đuôi dài.</summary>
        Kites = 1,
        /// <summary>Bong bóng xà phòng trôi ngang đường.</summary>
        Bubbles = 2,
        /// <summary>Đèn trời thả lên trong đêm.</summary>
        Lanterns = 3,
        /// <summary>Bông bồ công anh khổng lồ trôi như dù.</summary>
        Seeds = 4,
        /// <summary>Máy bay giấy lượn vòng.</summary>
        Planes = 5,
        /// <summary>Mưa sao băng.</summary>
        Meteors = 6,
        /// <summary>Ô giấy nhỏ nhảy múa trong mưa.</summary>
        Umbrellas = 7,
        /// <summary>Sứa ánh sáng bơi giữa không trung (mở khi có 1 tem).</summary>
        Jellies = 8,
        /// <summary>Cá voi mây bơi ngang trời (mở khi có 3 tem).</summary>
        Whale = 9,
        /// <summary>Cơn lốc nhỏ toàn cánh hoa đào (G112: ngày xuân).</summary>
        PetalDance = 10,
        /// <summary>Cờ cá chép bơi trong gió (ngày xuân).</summary>
        Carps = 11,
        /// <summary>Hoa đêm phát sáng trôi lơ lửng, chạm thì nở bung (đêm xuân).</summary>
        GlowBlooms = 12,
        /// <summary>Giọt mưa to lơ lửng, mỗi giọt 1 nốt nhạc (lúc mưa).</summary>
        RainNotes = 13,
        /// <summary>Bông tuyết pha lê khổng lồ xoay chầm chậm (lúc có tuyết).</summary>
        Crystals = 14,
    }

    /// <summary>Các "bạn tí hon" nấp sau gốc cây, tảng đá dọc đường: tìm ra thì nhảy ra chào rồi lon ton đi theo bé. Chỉ thêm vào cuối.</summary>
    public enum WalkPeek
    {
        Sprout = 0, Mushroom = 1, Pebble = 2, Fluff = 3, Acorn = 4, Dew = 5, Daisy = 6, Cloud = 7, Rain = 8, Ember = 9, Moon = 10, Star = 11,
        /// <summary>G112: nụ hoa (ban ngày mùa xuân), ếch con đội lá (mưa, sau mưa), người tuyết (có tuyết), hoa quỳnh (đêm xuân).</summary>
        Bud = 12, Frog = 13, Snowman = 14, Moonflower = 15,
    }

    /// <summary>"Điều muốn ngắm" của chuyến: 3 việc nhỏ, làm cũng được mà không cũng được. Đủ 3 thì được 1 con tem trong sổ.</summary>
    public enum WalkWish
    {
        /// <summary>Tìm ra 2 bạn tí hon.</summary>
        Peeks = 0,
        /// <summary>Chạm vào điều lạ 3 lần.</summary>
        Wonder = 1,
        /// <summary>Rung 3 cái cây.</summary>
        Trees = 2,
        /// <summary>Chạm 3 khóm hoa.</summary>
        Flowers = 3,
        /// <summary>Chụp 1 tấm ảnh.</summary>
        Photo = 4,
        /// <summary>Ném que cho bé 2 lần.</summary>
        Fetch = 5,
        /// <summary>Cho bé ghé 2 chỗ lấp lánh.</summary>
        Spots = 6,
        /// <summary>Vuốt ve bé giữa đường.</summary>
        Cuddle = 7,
        /// <summary>Ngồi nghỉ ngắm cảnh 1 lần.</summary>
        Rest = 8,
        /// <summary>Chạm đất cho nước bắn 3 lần (lúc mưa).</summary>
        Puddle = 9,
        /// <summary>Chạm tung tuyết 3 lần (lúc có tuyết).</summary>
        SnowPlay = 10,
        /// <summary>Nối 3 ngôi sao (đêm quang).</summary>
        Stars = 11,
    }

    /// <summary>1 bạn tí hon đang nấp: ở đoạn nào, mét nào, sau vật cản nào (x, z, bán kính).</summary>
    public struct WalkHider
    {
        public int Kind, Edge;
        public float S;
        public System.Numerics.Vector3 Cover;
    }

    /// <summary>Kế hoạch những thứ làm chuyến này khác chuyến trước.</summary>
    public sealed class WalkExtrasPlan
    {
        /// <summary>2 điều lạ, theo thứ tự xuất hiện (ít lựa chọn thì có thể chỉ 1).</summary>
        public readonly List<int> Wonders = new List<int>();
        public readonly List<WalkHider> Hiders = new List<WalkHider>();
        public readonly List<int> Wishes = new List<int>();
    }

    /// <summary>Tên + luật chọn điều lạ, bạn tí hon, điều muốn ngắm (C# thuần, tất định theo Random truyền vào).</summary>
    public static class WalkExtras
    {
        public const int WonderCount = 15, PeekCount = 16, WishCount = 12, WishesPerTrip = 3;

        /// <summary>Không lặp lại điều lạ của từng này lần gần nhất (còn đủ thứ khác để chọn).</summary>
        public const int Remember = 4;

        /// <summary>Điều lạ thứ nhất hiện sau từng này giây, mỗi điều ở lại bấy lâu, điều thứ hai tới sau bấy lâu nữa.</summary>
        public const float FirstAt = 14f, Stay = 75f, Between = 30f;

        /// <summary>2 bạn tí hon nấp cách nhau (dọc đường) ít nhất từng này mét.</summary>
        public const float HiderGap = 15f;

        public static bool IsWonder(int k) => k >= 0 && k < WonderCount;
        public static bool IsPeek(int k) => k >= 0 && k < PeekCount;

        public static string WonderName(int k)
        {
            switch ((WalkWonder)k)
            {
                case WalkWonder.Balloons: return "Khinh khí cầu";
                case WalkWonder.Kites: return "Diều giấy";
                case WalkWonder.Bubbles: return "Bong bóng trôi";
                case WalkWonder.Lanterns: return "Đèn trời";
                case WalkWonder.Seeds: return "Dù bồ công anh";
                case WalkWonder.Planes: return "Máy bay giấy";
                case WalkWonder.Meteors: return "Mưa sao băng";
                case WalkWonder.Umbrellas: return "Ô giấy nhảy múa";
                case WalkWonder.Jellies: return "Sứa ánh sáng";
                case WalkWonder.Whale: return "Cá voi mây";
                case WalkWonder.PetalDance: return "Lốc hoa đào";
                case WalkWonder.Carps: return "Cờ cá chép";
                case WalkWonder.GlowBlooms: return "Hoa đêm phát sáng";
                case WalkWonder.RainNotes: return "Giọt mưa biết hát";
                case WalkWonder.Crystals: return "Bông tuyết khổng lồ";
                default: return null;
            }
        }

        /// <summary>Dòng báo lúc điều lạ vừa tới (rủ người chơi ngước nhìn).</summary>
        public static string WonderLine(int k)
        {
            switch ((WalkWonder)k)
            {
                case WalkWonder.Balloons: return "Nhìn lên kìa, khinh khí cầu! Chạm vào để vẫy chào";
                case WalkWonder.Kites: return "Ai thả diều thế nhỉ? Chạm cho diều nhào lộn";
                case WalkWonder.Bubbles: return "Bong bóng ở đâu trôi tới nhiều quá! Chạm cho nổ lách tách";
                case WalkWonder.Lanterns: return "Đèn trời bay lên rồi. Chạm vào một chiếc để gửi điều ước";
                case WalkWonder.Seeds: return "Bồ công anh bay đầy trời. Chạm để thổi tung";
                case WalkWonder.Planes: return "Máy bay giấy! Chạm cho nó lượn một vòng";
                case WalkWonder.Meteors: return "Sao băng! Chạm trời đêm chỗ sao vừa vụt qua mà ước nhé";
                case WalkWonder.Umbrellas: return "Mấy chiếc ô giấy đang nhảy múa trong mưa. Chạm thử xem";
                case WalkWonder.Jellies: return "Sứa... bơi giữa không trung? Chạm nhẹ thôi";
                case WalkWonder.Whale: return "Suỵt... cá voi mây đang bơi ngang trời";
                case WalkWonder.PetalDance: return "Hoa đào cuộn thành lốc nhỏ kìa! Chạm cho hoa tung khắp trời";
                case WalkWonder.Carps: return "Đàn cá chép đang bơi trong gió xuân. Chạm cho cá quẫy đuôi";
                case WalkWonder.GlowBlooms: return "Hoa đêm đang trôi... Chạm vào một bông để nó nở";
                case WalkWonder.RainNotes: return "Mấy giọt mưa này không chịu rơi. Chạm thử, mỗi giọt một nốt nhạc";
                case WalkWonder.Crystals: return "Bông tuyết to chưa kìa! Chạm vào nghe tiếng ngân";
                default: return null;
            }
        }

        public static string PeekName(int k)
        {
            switch ((WalkPeek)k)
            {
                case WalkPeek.Sprout: return "Mầm Lá";
                case WalkPeek.Mushroom: return "Nấm Đỏ";
                case WalkPeek.Pebble: return "Sỏi Rêu";
                case WalkPeek.Fluff: return "Bông Gòn";
                case WalkPeek.Acorn: return "Hạt Dẻ";
                case WalkPeek.Dew: return "Giọt Sương";
                case WalkPeek.Daisy: return "Cúc Nhỏ";
                case WalkPeek.Cloud: return "Mây Con";
                case WalkPeek.Rain: return "Giọt Mưa";
                case WalkPeek.Ember: return "Đốm Đèn";
                case WalkPeek.Moon: return "Trăng Non";
                case WalkPeek.Star: return "Sao Rơi";
                case WalkPeek.Bud: return "Nụ Đào";
                case WalkPeek.Frog: return "Ếch Lá";
                case WalkPeek.Snowman: return "Tuyết Tròn";
                case WalkPeek.Moonflower: return "Hoa Quỳnh";
                default: return null;
            }
        }

        /// <summary>Gợi ý chỗ hay gặp, in trong sổ khi chưa tìm ra.</summary>
        public static string PeekClue(int k)
        {
            switch ((WalkPeek)k)
            {
                case WalkPeek.Sprout: return "Đâu có cây là có bạn ấy";
                case WalkPeek.Mushroom: return "Thích bóng râm trong rừng";
                case WalkPeek.Pebble: return "Hay nấp quanh tảng đá, bờ nước";
                case WalkPeek.Fluff: return "Ở chỗ đồng hoa nhiều nắng";
                case WalkPeek.Acorn: return "Quanh gốc sồi, gốc phong";
                case WalkPeek.Dew: return "Chỉ ra chơi lúc sáng sớm";
                case WalkPeek.Daisy: return "Mê mùi oải hương và anh túc";
                case WalkPeek.Cloud: return "Ở chỗ cao, lộng gió";
                case WalkPeek.Rain: return "Trời mưa mới gặp";
                case WalkPeek.Ember: return "Trời tối mới gặp";
                case WalkPeek.Moon: return "Đêm nào đó, khi sổ có 2 con tem";
                case WalkPeek.Star: return "Rất hiếm. Nghe nói phải có 4 con tem";
                case WalkPeek.Bud: return "Ban ngày mùa xuân mới ra ngoài";
                case WalkPeek.Frog: return "Mưa xong vẫn còn ngồi chơi";
                case WalkPeek.Snowman: return "Phải có tuyết mới gặp";
                case WalkPeek.Moonflower: return "Chỉ thức vào đêm xuân";
                default: return null;
            }
        }

        /// <summary>Số lần phải làm của 1 điều muốn ngắm.</summary>
        public static int WishNeed(int w)
        {
            switch ((WalkWish)w)
            {
                case WalkWish.Peeks: case WalkWish.Fetch: case WalkWish.Spots: return 2;
                case WalkWish.Wonder: case WalkWish.Trees: case WalkWish.Flowers: case WalkWish.Puddle: case WalkWish.SnowPlay: case WalkWish.Stars: return 3;
                default: return 1;
            }
        }

        public static string WishText(int w)
        {
            switch ((WalkWish)w)
            {
                case WalkWish.Peeks: return "Tìm 2 bạn tí hon đang nấp";
                case WalkWish.Wonder: return "Chạm vào điều lạ trên trời";
                case WalkWish.Trees: return "Rung 3 cái cây cho lá rơi";
                case WalkWish.Flowers: return "Chạm 3 khóm hoa";
                case WalkWish.Photo: return "Chụp một tấm thật đẹp";
                case WalkWish.Fetch: return "Ném que cho bé nhặt 2 lần";
                case WalkWish.Spots: return "Cho bé ghé 2 chỗ lấp lánh";
                case WalkWish.Cuddle: return "Giữ tay vuốt ve bé";
                case WalkWish.Rest: return "Ngồi nghỉ ngắm cảnh một lát";
                case WalkWish.Puddle: return "Chạm đất cho nước mưa bắn lên";
                case WalkWish.SnowPlay: return "Chạm cho tuyết tung lên";
                case WalkWish.Stars: return "Nối 3 ngôi sao trên trời";
                default: return null;
            }
        }

        // ------------------------------------------------------------------ chọn cho chuyến sắp đi

        /// <summary>Điều lạ này có hợp giờ, trời lúc này và số tem đang có không.</summary>
        public static bool Possible(WalkWonder k, WalkConditions c, int stamps)
        {
            bool night = c.Time == WalkTime.Night, dark = c.Dark;
            switch (k)
            {
                case WalkWonder.Balloons: return !dark && !c.Rain && !c.Snowing;
                case WalkWonder.Kites: case WalkWonder.Bubbles: case WalkWonder.Seeds: case WalkWonder.Planes: return !dark && !c.Rain && !c.Snow;
                case WalkWonder.Lanterns: return dark && !c.Rain;
                case WalkWonder.Meteors: return night && !c.Rain && c.Clear;
                case WalkWonder.Umbrellas: return c.Rain;
                case WalkWonder.Jellies: return (dark || c.Rain) && stamps >= 1;
                case WalkWonder.Whale: return stamps >= 3;
                case WalkWonder.PetalDance: return c.Spring && !dark && !c.Rain;
                case WalkWonder.Carps: return c.Spring && !dark && !c.Rain && !c.Snow;
                case WalkWonder.GlowBlooms: return c.Spring && dark;
                case WalkWonder.RainNotes: return c.Rain;
                case WalkWonder.Crystals: return c.Snow;
                default: return false;
            }
        }

        private static double Weight(WalkWonder k, WalkConditions c, int seen)
        {
            double w = seen == 0 ? 2.5 : 1.0;   // thứ chưa từng thấy thì dễ gặp hơn
            if (k == WalkWonder.Kites && c.Windy) w *= 2;
            if (k == WalkWonder.Whale) w *= 0.6;
            if (Seasonal(k)) w *= 2.5;   // thứ chỉ mùa này, trời này mới có thì ưu tiên
            return w;
        }

        /// <summary>Chỉ gặp đúng mùa / đúng lúc có tuyết.</summary>
        public static bool Seasonal(WalkWonder k) => k == WalkWonder.PetalDance || k == WalkWonder.Carps || k == WalkWonder.GlowBlooms || k == WalkWonder.Crystals;

        /// <summary>Bạn tí hon kiểu này có ra chơi ở cảnh này, lúc này không (0 = không; số lớn = dễ gặp).</summary>
        public static float PeekWeight(WalkPeek k, WalkZone z, WalkConditions c, int stamps, bool rock)
        {
            bool dark = c.Dark;
            switch (k)
            {
                case WalkPeek.Sprout: return 0.8f;
                case WalkPeek.Mushroom: return z == WalkZone.Pine || z == WalkZone.Fern || z == WalkZone.Birch ? 2f : 0f;
                case WalkPeek.Pebble: return rock || z == WalkZone.Stream || z == WalkZone.Falls || z == WalkZone.Pond ? 1.6f : 0f;
                case WalkPeek.Fluff: return !dark && (z == WalkZone.Meadow || z == WalkZone.HillMeadow || z == WalkZone.Cherry || z == WalkZone.DaQuy) ? 1.8f : 0f;
                case WalkPeek.Acorn: return z == WalkZone.Oak || z == WalkZone.Maple ? 2.2f : 0f;
                case WalkPeek.Dew: return c.Time == WalkTime.Dawn ? 2.5f : 0f;
                case WalkPeek.Daisy: return z == WalkZone.Lavender || z == WalkZone.Poppy || z == WalkZone.Hydrangea ? 2f : 0f;
                case WalkPeek.Cloud: return z == WalkZone.Hilltop || z == WalkZone.Silver || z == WalkZone.Pink || z == WalkZone.Clearing ? 2f : 0f;
                case WalkPeek.Rain: return c.Rain ? 3f : 0f;
                case WalkPeek.Ember: return dark ? 2.5f : 0f;
                case WalkPeek.Moon: return dark && stamps >= 2 ? 0.9f : 0f;
                case WalkPeek.Star: return stamps >= 4 ? 0.35f : 0f;
                case WalkPeek.Bud: return c.Spring && !dark ? z == WalkZone.Cherry ? 3f : 1.5f : 0f;
                case WalkPeek.Frog: return c.Rain || c.AfterRain ? 2f : 0f;
                case WalkPeek.Snowman: return c.Snow ? 3.5f : 0f;
                case WalkPeek.Moonflower: return c.Spring && dark ? 1.8f : 0f;
                default: return 0f;
            }
        }

        public static WalkExtrasPlan Plan(WalkMap map, IReadOnlyList<System.Numerics.Vector3> covers, WalkConditions c, PawAI.Core.WalkData data, Random rng)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            rng = rng ?? new Random(1);
            int stamps = Math.Max(0, data?.Stamps ?? 0);
            var plan = new WalkExtrasPlan();
            PickWonders(plan, c, data, stamps, rng);
            if (covers != null) Hide(plan, map, covers, c, data, stamps, rng);
            PickWishes(plan, c, data, rng);
            return plan;
        }

        private static void PickWonders(WalkExtrasPlan plan, WalkConditions c, PawAI.Core.WalkData data, int stamps, Random rng)
        {
            var all = new List<int>();
            for (int k = 0; k < WonderCount; k++)
                if (Possible((WalkWonder)k, c, stamps)) all.Add(k);
            // bỏ những thứ vừa thấy, cũ nhất được quay lại trước nếu không đủ 2
            var pool = new List<int>(all);
            List<int> last = data?.LastWonders;
            if (last != null)
                for (int i = last.Count - 1; i >= Math.Max(0, last.Count - Remember) && pool.Count > 2; i--) pool.Remove(last[i]);
            while (plan.Wonders.Count < 2 && pool.Count > 0)
            {
                int k = Draw(pool, x => Weight((WalkWonder)x, c, At(data?.Wonders, x)), rng);
                pool.Remove(k);
                plan.Wonders.Add(k);
            }
        }

        private static void Hide(WalkExtrasPlan plan, WalkMap map, IReadOnlyList<System.Numerics.Vector3> covers, WalkConditions c, PawAI.Core.WalkData data, int stamps, Random rng)
        {
            var used = new int[PeekCount];
            foreach (WalkEdge e in map.Edges)
            {
                // gốc cây, tảng đá đủ to để nấp, cách mép đường vừa tầm mắt
                var spots = new List<(float S, System.Numerics.Vector3 Cover)>();
                foreach (System.Numerics.Vector3 b in covers)
                {
                    if (b.Z < 0.12f || b.Z > 1.6f) continue;
                    var p = new System.Numerics.Vector2(b.X, b.Y);
                    float d = TerrainMath.PolylineDistance(e.Points, p, out float s) - b.Z;
                    if (d < 1f || d > 5f || s < 8f || s > e.Length - 5f || map.Water(p.X, p.Y, out _) || !InView(e, s, b, covers)) continue;
                    spots.Add((s, b));
                }
                for (int i = spots.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (spots[i], spots[j]) = (spots[j], spots[i]);
                }
                var taken = new List<float>();
                int most = Math.Max(1, (int)(e.Length / 22f));
                foreach ((float s, System.Numerics.Vector3 cover) in spots)
                {
                    if (taken.Count >= most) break;
                    if (taken.Exists(t => Math.Abs(t - s) < HiderGap)) continue;
                    WalkZone z = WalkZones.At(e.Id, s);
                    var kinds = new List<int>();
                    for (int k = 0; k < PeekCount; k++)
                        if (PeekWeight((WalkPeek)k, z, c, stamps, cover.Z > 0.45f) > 0f) kinds.Add(k);
                    int kind = Draw(kinds, k => PeekWeight((WalkPeek)k, z, c, stamps, cover.Z > 0.45f) * (At(data?.Peeks, k) == 0 ? 1.8 : 1.0) / (1 + 2 * used[k]), rng);
                    used[kind]++;
                    taken.Add(s);
                    plan.Hiders.Add(new WalkHider { Kind = kind, Edge = e.Id, S = s, Cover = cover });
                }
            }
        }

        /// <summary>Đi tới gần thì nhìn thấy được không: chỗ nấp không lệch ngang quá, không bị thân cây / tảng đá khác đứng chắn.</summary>
        private static bool InView(WalkEdge e, float s, System.Numerics.Vector3 cover, IReadOnlyList<System.Numerics.Vector3> covers)
        {
            var c = new System.Numerics.Vector2(cover.X, cover.Y);
            System.Numerics.Vector2 path = e.Point(s);
            foreach (float back in new[] { 6f, 10f })
            {
                System.Numerics.Vector2 from = e.Point(Math.Max(0f, s - back), out System.Numerics.Vector2 dir), view = c - from;
                if (Math.Abs(WalkScenic.Turn(dir, view)) > 42f) return false;
                var side = new System.Numerics.Vector2(view.Y, -view.X) / Math.Max(0.01f, view.Length());
                if (System.Numerics.Vector2.Dot(path - c, side) < 0f) side = -side;   // bạn ấy thò ra phía gần đường
                System.Numerics.Vector2 to = c + side * (cover.Z + 0.12f), line = to - from;
                float len = line.Length();
                line /= Math.Max(0.01f, len);
                foreach (System.Numerics.Vector3 o in covers)
                {
                    if (o == cover) continue;
                    System.Numerics.Vector2 rel = new System.Numerics.Vector2(o.X, o.Y) - from;
                    float along = System.Numerics.Vector2.Dot(rel, line);
                    if (along > 0f && along < len + 0.2f && (rel - line * along).Length() < o.Z + 0.1f) return false;
                }
            }
            return true;
        }

        private static void PickWishes(WalkExtrasPlan plan, WalkConditions c, PawAI.Core.WalkData data, Random rng)
        {
            List<int> last = data?.LastWishes;
            int From(params WalkWish[] group)
            {
                var pool = new List<int>();
                foreach (WalkWish w in group)
                    if (last == null || !last.Contains((int)w)) pool.Add((int)w);
                if (pool.Count == 0)
                    foreach (WalkWish w in group) pool.Add((int)w);
                return pool[rng.Next(pool.Count)];
            }
            // 1 việc phải để mắt tìm, 1 việc chạm vào cảnh, 1 việc làm cùng bé
            bool sky = plan.Wonders.Count > 0, hide = plan.Hiders.Count >= 2;
            plan.Wishes.Add(hide && sky ? From(WalkWish.Peeks, WalkWish.Wonder) : hide ? (int)WalkWish.Peeks : sky ? (int)WalkWish.Wonder : (int)WalkWish.Photo);
            // trời đang có gì thì hay rủ chơi với thứ đó: mưa, tuyết, sao
            WalkWish? sky2 = c.Snow ? WalkWish.SnowPlay : c.Rain ? WalkWish.Puddle : c.Time == WalkTime.Night && c.Clear ? WalkWish.Stars : (WalkWish?)null;
            if (sky2.HasValue && (last == null || !last.Contains((int)sky2.Value)) && rng.NextDouble() < 0.75) plan.Wishes.Add((int)sky2.Value);
            else plan.Wishes.Add(c.Snow ? From(WalkWish.Trees, WalkWish.Spots) : From(WalkWish.Trees, WalkWish.Flowers, WalkWish.Spots));
            plan.Wishes.Add(plan.Wishes[0] == (int)WalkWish.Photo ? From(WalkWish.Fetch, WalkWish.Cuddle, WalkWish.Rest) : From(WalkWish.Photo, WalkWish.Fetch, WalkWish.Cuddle, WalkWish.Rest));
        }

        /// <summary>1 dòng tả trời lúc ra cổng: mùa, giờ và nắng mưa tuyết ghép lại nên mỗi lúc 1 câu.</summary>
        public static string SkyLine(WalkConditions c, string pet)
        {
            if (c.Snowing) return c.Dark ? "Đêm tuyết lặng lẽ, đèn lồng hắt vàng trên nền trắng" : c.Spring ? "Tuyết muộn giữa mùa xuân! Hoa vẫn nở dưới lớp tuyết mỏng" : "Tuyết đang rơi, " + pet + " để lại dấu chân suốt đường";
            if (c.Snow) return "Tuyết ngừng rồi, đường còn trắng. Chạm xuống đất cho tuyết tung lên nhé";
            if (c.Rain) return c.Dark ? "Mưa đêm rì rào, " + pet + " ngậm lá sen đi dưới ánh đèn" : c.Spring ? "Mưa xuân lất phất, " + pet + " ngậm lá sen che đầu" : "Trời mưa lất phất, " + pet + " ngậm lá sen che mưa";
            if (c.AfterRain) return "Mưa vừa tạnh, cảnh vật còn đọng nước. Tìm cầu vồng đi";
            switch (c.Time)
            {
                case WalkTime.Dawn: return c.Spring ? "Sớm xuân, sương còn giăng và chim đã hót" : "Sáng sớm, sương còn giăng mỏng trên đồi";
                case WalkTime.Sunset: return c.Spring ? "Chiều xuân, nắng vàng rót qua cánh hoa" : "Nắng chiều vàng ươm trên đồi cỏ";
                case WalkTime.Evening: return "Trời vừa tối, đèn lồng dọc đường lần lượt sáng";
                case WalkTime.Night: return c.Spring ? "Đêm xuân, đom đóm dậy từ trong cỏ. Chạm vào cỏ thử xem" : "Trời tối rồi, đom đóm bay quanh " + pet;
                default: return c.Spring ? "Xuân rồi! Hoa nở dọc đường, én lượn trên đầu" : null;
            }
        }

        private static int Draw(List<int> pool, Func<int, double> weight, Random rng)
        {
            double sum = 0;
            foreach (int k in pool) sum += weight(k);
            double pick = rng.NextDouble() * sum;
            foreach (int k in pool)
                if ((pick -= weight(k)) <= 0) return k;
            return pool[pool.Count - 1];
        }

        private static int At(List<int> list, int i) => list != null && i >= 0 && i < list.Count ? list[i] : 0;
    }

    /// <summary>Đếm việc đã làm cho các điều muốn ngắm của chuyến.</summary>
    public sealed class WalkWishes
    {
        public readonly IReadOnlyList<int> Kinds;
        private readonly int[] _count = new int[WalkExtras.WishCount];

        public WalkWishes(IReadOnlyList<int> kinds)
        {
            Kinds = kinds ?? new List<int>();
        }

        public int Count(int wish) => wish >= 0 && wish < _count.Length ? Math.Min(_count[wish], WalkExtras.WishNeed(wish)) : 0;
        public bool Done(int wish) => Count(wish) >= WalkExtras.WishNeed(wish);

        public int DoneCount
        {
            get
            {
                int n = 0;
                foreach (int w in Kinds)
                    if (Done(w)) n++;
                return n;
            }
        }

        /// <summary>Xong hết (được tem).</summary>
        public bool AllDone => Kinds.Count > 0 && DoneCount == Kinds.Count;

        /// <summary>Ghi 1 lần làm. Trả true nếu vừa xong 1 điều có trong danh sách của chuyến.</summary>
        public bool Add(WalkWish wish)
        {
            int w = (int)wish;
            bool was = Done(w), mine = false;
            _count[w]++;
            foreach (int k in Kinds) mine |= k == w;
            return mine && !was && Done(w);
        }

        /// <summary>Dòng chữ trong bảng nhỏ: "Rung 3 cái cây cho lá rơi · 1/3".</summary>
        public string Line(int wish)
        {
            int need = WalkExtras.WishNeed(wish);
            return WalkExtras.WishText(wish) + (need > 1 && !Done(wish) ? " · " + Count(wish) + "/" + need : "");
        }
    }
}
