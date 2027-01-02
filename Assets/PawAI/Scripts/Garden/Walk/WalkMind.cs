using System;
using System.Text;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Con số của phần Brain trong "Dạo cùng bé" (mốc 5).</summary>
    public sealed class WalkMindConfig
    {
        /// <summary>Tối đa câu LLM mỗi chuyến (dùng chung lượt nói chuyện của bé trong ngày).</summary>
        public int MaxLines = 3;

        /// <summary>Bé thích 1 góc nhỏ: mỗi lần dừng / có khoảnh khắc / bạn chạm cho bé ghé. Các góc khác phai dần mỗi chuyến.</summary>
        public float LikeStop = 0.15f, LikeMoment = 0.35f, LikeInspect = 0.1f, LikeDecay = 0.97f, MaxLike = 3f;

        /// <summary>Thích tới mức này thì thành "chỗ bé thích nhất" trên tuyến.</summary>
        public float FavouriteAt = 1f;

        /// <summary>Ở chỗ thích nhất bé nán lại lâu gấp từng này.</summary>
        public float FavouriteLinger = 1.6f;

        /// <summary>Gặp 1 bạn thú từng này lần thì thành bạn quen (gặp lại là chạy tới chào).</summary>
        public int FriendAt = 3;

        /// <summary>Mỗi lần gặp tiếng ếch / vịt / quả thông rơi bé quen thêm chừng này (tối đa MaxCourage).</summary>
        public float CourageStep = 0.35f, MaxCourage = 5f;
    }

    /// <summary>Vì sao bé nói 1 câu trong chuyến đi (thứ tự = độ ưu tiên khi đã gần hết lượt).</summary>
    public enum WalkTalk { Rare = 0, FirstMoment = 1, Friend = 2, Favourite = 3, Braved = 4, Startled = 5, Rest = 6, Nook = 7 }

    /// <summary>
    /// Brain của "Dạo cùng bé" (C# thuần, không trạng thái ngoài WalkData): code quyết định bé dừng đâu, rẽ lối nào, thích chỗ nào,
    /// quen bạn thú nào, dạn dần ra sao; LLM chỉ viết lời, dựa trên đúng những chuyện này (<see cref="Facts"/>).
    /// </summary>
    public static class WalkMind
    {
        // ------------------------------------------------------------------ bé thích góc nhỏ nào

        /// <summary>Tính nết hợp với từng kiểu góc nhỏ (tính nết, trọng số).</summary>
        private static (TraitKind, float)[] Fit(WalkSpotKind k)
        {
            switch (k)
            {
                case WalkSpotKind.Flowers:
                case WalkSpotKind.Wildflowers: return new[] { (TraitKind.Curious, 0.6f), (TraitKind.Playful, 0.3f) };
                case WalkSpotKind.Butterflies:
                case WalkSpotKind.Dandelions: return new[] { (TraitKind.Playful, 0.8f), (TraitKind.Curious, 0.2f) };
                case WalkSpotKind.Meadow:
                case WalkSpotKind.Clearing:
                case WalkSpotKind.TallGrass: return new[] { (TraitKind.Lazy, 0.6f), (TraitKind.Playful, 0.3f) };
                case WalkSpotKind.StreamBank:
                case WalkSpotKind.StreamDrink:
                case WalkSpotKind.Reeds:
                case WalkSpotKind.Pond:
                case WalkSpotKind.SteppingStones:
                case WalkSpotKind.Bridge: return new[] { (TraitKind.Curious, 0.7f), (TraitKind.Brave, 0.2f) };
                case WalkSpotKind.BigRock: return new[] { (TraitKind.Brave, 0.6f), (TraitKind.Competitive, 0.3f) };
                case WalkSpotKind.PineTrunk: return new[] { (TraitKind.Competitive, 0.8f), (TraitKind.Brave, 0.2f) };
                case WalkSpotKind.Mushrooms:
                case WalkSpotKind.Pinecones: return new[] { (TraitKind.Curious, 0.6f), (TraitKind.Playful, 0.3f) };
                case WalkSpotKind.Willow: return new[] { (TraitKind.Clingy, 0.5f), (TraitKind.Lazy, 0.4f) };
                case WalkSpotKind.Bench: return new[] { (TraitKind.Lazy, 0.8f), (TraitKind.Clingy, 0.4f) };
                default: return new[] { (TraitKind.Curious, 1f) };
            }
        }

        /// <summary>Góc nhỏ ngoài trời trống (mưa thì bé ít dừng), góc có tán che (mưa thì bé thích ghé).</summary>
        private static bool Open(WalkSpotKind k) =>
            k == WalkSpotKind.Meadow || k == WalkSpotKind.Clearing || k == WalkSpotKind.TallGrass || k == WalkSpotKind.Butterflies ||
            k == WalkSpotKind.Dandelions || k == WalkSpotKind.Flowers || k == WalkSpotKind.Wildflowers || k == WalkSpotKind.BigRock || k == WalkSpotKind.Bench;

        private static bool Sheltered(WalkSpotKind k) => k == WalkSpotKind.Willow || k == WalkSpotKind.PineTrunk || k == WalkSpotKind.Mushrooms;

        public static float Like(WalkData d, int spot) => d?.SpotLikes != null && spot >= 0 && spot < d.SpotLikes.Count ? d.SpotLikes[spot] : 0f;

        /// <summary>
        /// Bé muốn dừng ở góc nhỏ này cỡ nào (1 = bình thường, 0,4..2,4): hợp tính nết, chỗ đã thích lần trước, chỗ chưa tới (bé tò mò),
        /// trời mưa thì ngại chỗ trống mà thích chỗ có tán. Ghế: bé lười / bám bạn mới tự ngồi.
        /// </summary>
        public static float Interest(WalkSpot spot, Func<TraitKind, float> trait, WalkData d, WalkConditions c, WalkMindConfig cfg = null)
        {
            if (spot == null) return 1f;
            cfg = cfg ?? new WalkMindConfig();
            float T(TraitKind k) => trait != null ? Clamp01(trait(k)) : 0.5f;
            float sum = 0f, wsum = 0f;
            foreach ((TraitKind k, float w) in Fit(spot.Kind))
            {
                sum += w * T(k);
                wsum += w;
            }
            float fit = wsum > 0f ? sum / wsum : 0.5f;
            float v = 0.55f + 0.9f * fit;
            float like = Like(d, spot.Id);
            v += Math.Min(0.8f, like * 0.3f);
            if (like <= 0f) v += 0.35f * T(TraitKind.Curious);   // chỗ chưa tới bao giờ: bé tò mò muốn ghé
            else v += 0.175f;   // (bằng mức của bé tò mò trung bình: chỗ quen không bị thiệt so với chỗ lạ)
            if (c.Rain)
            {
                if (Open(spot.Kind)) v *= 0.75f;
                if (Sheltered(spot.Kind)) v *= 1.3f;
            }
            if (spot.Rest) v *= 0.25f + 0.9f * T(TraitKind.Lazy) + 0.3f * T(TraitKind.Clingy) + (like >= cfg.FavouriteAt ? 0.3f : 0f);
            return Clamp(v, 0.4f, 2.4f);
        }

        /// <summary>Chỗ bé thích nhất trên tuyến (thích ≥ FavouriteAt), -1 = chưa có.</summary>
        public static int Favourite(WalkData d, WalkMindConfig cfg = null)
        {
            cfg = cfg ?? new WalkMindConfig();
            int best = -1;
            float top = cfg.FavouriteAt - 1e-4f;
            if (d?.SpotLikes == null) return -1;
            for (int i = 0; i < d.SpotLikes.Count; i++)
                if (d.SpotLikes[i] > top)
                {
                    top = d.SpotLikes[i];
                    best = i;
                }
            return best;
        }

        /// <summary>Bé nán lại lâu gấp mấy (chỗ thích nhất lâu hơn, chỗ thích vừa vừa lâu hơn chút).</summary>
        public static float LingerScale(WalkSpot spot, WalkData d, WalkMindConfig cfg = null)
        {
            cfg = cfg ?? new WalkMindConfig();
            if (spot == null) return 1f;
            if (spot.Id == Favourite(d, cfg)) return cfg.FavouriteLinger;
            return 1f + Math.Min(0.3f, Like(d, spot.Id) * 0.15f);
        }

        // ------------------------------------------------------------------ ngã rẽ

        /// <summary>Góc nhỏ trên lối bắt đầu bằng đoạn `edge` (tới chỗ các lối nhập lại / ngã rẽ kế / cổng vườn).</summary>
        public static List<WalkSpot> BranchSpots(WalkMap map, int edge, out float length)
        {
            var list = new List<WalkSpot>();
            length = 0f;
            int guard = 0;
            while (edge >= 0 && edge < map.Edges.Count && guard++ < 16)
            {
                length += map.Edges[edge].Length;
                foreach (WalkSpot p in map.Spots)
                    if (p.Edge == edge) list.Add(p);
                int node = map.Edges[edge].To;
                if (node == map.Gate || map.ForkAt(node) != null || Incoming(map, node) > 1) break;
                edge = map.NextEdge(node);
            }
            return list;
        }

        private static int Incoming(WalkMap map, int node)
        {
            int n = 0;
            foreach (WalkEdge e in map.Edges)
                if (e.To == node) n++;
            return n;
        }

        public static int Picked(WalkData d, int fork, int branch)
        {
            int i = fork * 2 + branch;
            return d?.ForkPicks != null && i >= 0 && i < d.ForkPicks.Count ? d.ForkPicks[i] : 0;
        }

        /// <summary>
        /// Bé tự chọn lối (bạn không chọn): lối có nhiều góc bé thích + chỗ thích nhất, lối có chuyện hay đang chờ (planned = số khoảnh khắc
        /// trong kế hoạch ở lối đó), bé tò mò thích lối ít đi, bé khác quen lối cũ, bé lười / đã mỏi thì chọn lối ngắn. Có chút ngẫu nhiên.
        /// </summary>
        public static int DecideFork(WalkMap map, WalkFork fork, Func<TraitKind, float> trait, WalkData d, WalkConditions c, bool tired,
                                     Func<int, int> planned, Random rng, WalkMindConfig cfg = null)
        {
            if (map == null || fork?.Edges == null || fork.Edges.Length == 0) return -1;
            cfg = cfg ?? new WalkMindConfig();
            float T(TraitKind k) => trait != null ? Clamp01(trait(k)) : 0.5f;
            int fav = Favourite(d, cfg);
            int n = fork.Edges.Length;
            var len = new float[n];
            var score = new float[n];
            float maxLen = 1f;
            for (int i = 0; i < n; i++)
            {
                List<WalkSpot> spots = BranchSpots(map, fork.Edges[i], out len[i]);
                maxLen = Math.Max(maxLen, len[i]);
                float s = 0f;
                foreach (WalkSpot p in spots)
                {
                    s += Interest(p, trait, d, c, cfg);
                    if (p.Id == fav) s += 0.6f;
                }
                score[i] = spots.Count > 0 ? s / spots.Count : 1f;
                if (spots.Count > 0 && fav >= 0 && spots.Exists(p => p.Id == fav)) score[i] += 0.3f;
                if (planned != null) score[i] += 0.45f * Math.Min(2, Math.Max(0, planned(fork.Edges[i])));
            }
            int total = 0;
            for (int i = 0; i < n; i++) total += Picked(d, fork.Id, i);
            for (int i = 0; i < n; i++)
            {
                int k = Picked(d, fork.Id, i);
                float share = total > 0 ? (float)k / total : 0.5f;
                score[i] += 0.6f * T(TraitKind.Curious) * (0.5f - share);   // tò mò: lối ít đi hơn hấp dẫn hơn
                score[i] += 0.4f * (1f - T(TraitKind.Curious)) * (share - 0.5f);   // ít tò mò: quen lối cũ
                float shortness = 1f - len[i] / maxLen;
                score[i] += shortness * (0.5f * T(TraitKind.Lazy) + (tired ? 0.8f : 0f));
                score[i] += (float)((rng?.NextDouble() ?? 0.5) - 0.5) * 0.3f;
            }
            int best = 0;
            for (int i = 1; i < n; i++)
                if (score[i] > score[best]) best = i;
            return best;
        }

        // ------------------------------------------------------------------ bạn thú, dạn dĩ

        /// <summary>Bạn thú quen (đã gặp ≥ FriendAt lần trước chuyến này): gặp lại thì bé chạy tới chào.</summary>
        public static bool IsFriend(int metBefore, WalkMindConfig cfg = null) => metBefore >= (cfg ?? new WalkMindConfig()).FriendAt;

        /// <summary>Khoảnh khắc có tiếng / động bất ngờ làm bé nhút nhát giật mình (ếch kêu, vịt mẹ kêu, quả thông rơi).</summary>
        public static bool Startling(int moment) =>
            moment == (int)WalkMoment.FrogJump || moment == (int)WalkMoment.DuckParade || moment == (int)WalkMoment.SquirrelPinecone;

        /// <summary>
        /// Khả năng bé giật mình (0..0,8): bé dạn dĩ hầu như không giật mình; bé nhút nhát lúc đầu hay giật mình, gặp nhiều lần thì quen dần.
        /// </summary>
        public static double StartleChance(float brave, float courage) =>
            Math.Max(0.0, Math.Min(0.8, 0.85 - 1.3 * Clamp01(brave) - 0.15 * Math.Max(0f, courage)));

        // ------------------------------------------------------------------ học sau chuyến đi

        /// <summary>
        /// Về nhà: bé thích thêm góc nhỏ đã dừng / có khoảnh khắc / bạn chạm cho ghé (góc khác phai nhẹ), nhớ lối đã đi, quen dần tiếng
        /// động bất ngờ, nhớ giờ hay đi dạo. Trả true nếu chuyến này có chỗ vừa thành "chỗ thích nhất".
        /// </summary>
        public static bool Learn(WalkData d, WalkTrip trip, int hour, WalkMindConfig cfg = null)
        {
            if (d == null || trip == null) return false;
            cfg = cfg ?? new WalkMindConfig();
            if (d.SpotLikes == null) d.SpotLikes = new List<float>();
            if (d.ForkPicks == null) d.ForkPicks = new List<int>();
            if (d.Hours == null) d.Hours = new List<int>();
            int favBefore = Favourite(d, cfg);
            for (int i = 0; i < d.SpotLikes.Count; i++) d.SpotLikes[i] *= cfg.LikeDecay;
            var touched = new HashSet<int>();
            void Add(int spot, float amount)
            {
                if (spot < 0 || spot > 255) return;
                while (d.SpotLikes.Count <= spot) d.SpotLikes.Add(0f);
                d.SpotLikes[spot] = Math.Min(cfg.MaxLike, d.SpotLikes[spot] + amount);
                touched.Add(spot);
            }
            foreach (int s in trip.Spots) Add(s, cfg.LikeStop);
            foreach (int s in trip.MomentSpots) Add(s, cfg.LikeMoment);
            foreach (int s in trip.Inspected) Add(s, cfg.LikeInspect);
            foreach (int f in trip.ForkPicks)
            {
                if (f < 0 || f > 63) continue;
                while (d.ForkPicks.Count <= f) d.ForkPicks.Add(0);
                d.ForkPicks[f]++;
            }
            int heard = 0;
            foreach (int m in trip.Moments)
                if (Startling(m)) heard++;
            d.Courage = Math.Min(cfg.MaxCourage, Math.Max(0f, d.Courage) + heard * cfg.CourageStep);
            if (hour >= 0 && hour < 24 && trip.Minutes >= 1f)
            {
                while (d.Hours.Count < 24) d.Hours.Add(0);
                d.Hours[hour]++;
            }
            int favAfter = Favourite(d, cfg);
            return favAfter >= 0 && favAfter != favBefore;
        }

        // ------------------------------------------------------------------ lời nói (LLM chỉ viết, não chọn chuyện)

        /// <summary>Tên góc nhỏ trong lời kể ("bờ suối", "ghế gỗ trên đỉnh đồi").</summary>
        public static string SpotName(WalkSpotKind k)
        {
            switch (k)
            {
                case WalkSpotKind.Flowers: return "khóm hoa ven đường";
                case WalkSpotKind.Butterflies: return "bãi cỏ có bướm";
                case WalkSpotKind.Dandelions: return "bãi bồ công anh";
                case WalkSpotKind.Meadow: return "đồng cỏ";
                case WalkSpotKind.StreamBank: return "bờ suối";
                case WalkSpotKind.StreamDrink: return "chỗ nước suối trong";
                case WalkSpotKind.Reeds: return "bụi lau ven suối";
                case WalkSpotKind.SteppingStones: return "hàng đá bước qua suối";
                case WalkSpotKind.TallGrass: return "bãi cỏ cao";
                case WalkSpotKind.BigRock: return "tảng đá lớn";
                case WalkSpotKind.Bridge: return "cầu gỗ";
                case WalkSpotKind.PineTrunk: return "gốc thông già";
                case WalkSpotKind.Mushrooms: return "khóm nấm";
                case WalkSpotKind.Pinecones: return "gốc cây đầy quả thông";
                case WalkSpotKind.Clearing: return "khoảng trống trong rừng";
                case WalkSpotKind.Bench: return "ghế gỗ";
                case WalkSpotKind.Willow: return "gốc liễu lớn trên đỉnh đồi";
                case WalkSpotKind.Wildflowers: return "đồi hoa dại";
                case WalkSpotKind.Pond: return "ao nhỏ";
                default: return "góc nhỏ";
            }
        }

        public static string TimeName(WalkTime t)
        {
            switch (t)
            {
                case WalkTime.Dawn: return "sáng sớm";
                case WalkTime.Sunset: return "chiều tà";
                case WalkTime.Evening: return "buổi tối";
                case WalkTime.Night: return "đêm khuya";
                default: return "ban ngày";
            }
        }

        /// <summary>
        /// Chuyện lúc này đưa cho LLM viết 1 câu (chỉ có chuyện trong game): đang đi dạo đâu, lúc nào, trời ra sao + chuyện não đã chọn.
        /// `value` = khoảnh khắc (Rare, FirstMoment, Startled, Braved), bạn thú (Friend), kiểu góc nhỏ (Favourite, Rest). `count` = lần gặp thứ mấy.
        /// </summary>
        public static string Facts(WalkTalk why, int value, int count, WalkConditions c, string route = null)
        {
            string where = "Đang đi dạo cùng bạn ở " + (route ?? WalkCatalog.RouteName(0)) + ", " + TimeName(c.Time) +
                           (c.Rain ? ", trời mưa lất phất, bé ngậm lá sen che đầu" : c.Snow ? ", tuyết phủ trắng đường" : c.Sunny ? ", nắng đẹp" : "") + ". ";
            switch (why)
            {
                case WalkTalk.Rare: return where + "Đang " + WalkCatalog.MomentName(value) + ", hiếm lắm mới gặp, bé thấy kỳ diệu và muốn khoe với bạn.";
                case WalkTalk.FirstMoment: return where + "Lần đầu tiên bé được " + WalkCatalog.MomentName(value) + ", bé thích thú lắm.";
                case WalkTalk.Friend:
                    return where + "Gặp lại bạn " + WalkCatalog.CritterName(value) + " quen (lần thứ " + Math.Max(2, count) +
                           "), bé chạy tới chào, mừng lắm.";
                case WalkTalk.Favourite: return where + "Bé vừa tới " + SpotName((WalkSpotKind)value) + ", chỗ bé thích nhất trên đường đi dạo.";
                case WalkTalk.Startled:
                    return where + "Bé đang " + WalkCatalog.MomentName(value) + " thì giật mình vì " + StartleCause(value) + ", hơi sợ nhưng có bạn ở đây.";
                case WalkTalk.Braved:
                    return where + "Bé đang " + WalkCatalog.MomentName(value) + ", lần này " + StartleCause(value) +
                           " mà bé không giật mình nữa, bé thấy mình dạn hơn rồi.";
                case WalkTalk.Nook:
                    return where + (count <= 1 ? "Bé vừa đánh hơi tìm ra " + NookBook.Scene((NookAct)value) + ", lần đầu tới đây, bé thấy yên bình và muốn ở lại một lát với bạn."
                                               : "Bé cùng bạn trở lại " + NookBook.Scene((NookAct)value) + " (lần thứ " + count + "), chốn quen của hai bạn.");
                case WalkTalk.Rest: return where + "Bé đang ngồi nghỉ ở " + SpotName((WalkSpotKind)value) + " cạnh bạn, ngắm cảnh, muốn hỏi thăm bạn một câu nhẹ nhàng.";
            }
            return where;
        }

        // ------------------------------------------------------------------ bưu thiếp (mốc 6)

        /// <summary>
        /// Ảnh nào đáng lên bưu thiếp: khoảnh khắc hiếm 5, khoảnh khắc lớn lần đầu 4, lớn 3, lần đầu gặp 2, chỗ bé thích nhất 2, khoảnh khắc
        /// thường 1. Bạn tự bấm Chụp ảnh thì <see cref="ManualPhoto"/> (luôn hơn ảnh tự chụp).
        /// </summary>
        public static int PhotoScore(int moment, bool fresh, bool favourite = false)
        {
            if (moment < 0 || moment >= WalkCatalog.MomentCount) return favourite ? 2 : 0;
            WalkMomentDef d = WalkCatalog.Moment(moment);
            int s = d.Rare ? 5 : d.Big ? (fresh ? 4 : 3) : fresh ? 2 : 1;
            return favourite ? Math.Max(s, 2) : s;
        }

        /// <summary>Điểm ảnh bạn tự chụp: hơn mọi ảnh tự chụp.</summary>
        public const int ManualPhoto = 10;

        /// <summary>Câu bé viết lên bưu thiếp tối đa bấy nhiêu ký tự (LLM viết dưới 18 chữ).</summary>
        public const int CaptionChars = 110;

        /// <summary>
        /// Chuyện đưa LLM viết câu trên bưu thiếp: đi đâu, lúc nào, trời ra sao, gặp gì (khoảnh khắc đẹp nhất trước), bạn thú, kỷ vật,
        /// đã ngồi nghỉ chưa. Chỉ có chuyện trong game.
        /// </summary>
        public static string PostcardFacts(WalkPostcard card, IList<int> moments, IList<int> critters, bool rested = false, IList<int> nooks = null)
        {
            if (card == null) return null;
            var sb = new System.Text.StringBuilder();
            sb.Append("Bé viết lên bưu thiếp gửi bạn điều bé thích nhất của chuyến đi dạo vừa xong ở ").Append(WalkCatalog.RouteName(card.Route))
              .Append(", ").Append(TimeName(WalkCatalog.TimeOf(card.Hour + 0.5f)));
            if (card.Rain) sb.Append(", trời mưa lất phất");
            sb.Append(". ");
            var seen = new List<string>();
            if (card.Moment >= 0) seen.Add(WalkCatalog.MomentName(card.Moment));
            if (moments != null)
                foreach (int m in moments)
                {
                    string n = WalkCatalog.MomentName(m);
                    if (m >= 0 && m < WalkCatalog.MomentCount && !seen.Contains(n) && seen.Count < 3) seen.Add(n);
                }
            if (seen.Count > 0) sb.Append("Trên đường bé được ").Append(string.Join(", ", seen)).Append(". ");
            if (nooks != null)
                foreach (int k in nooks)
                    if (k == card.Nook && k >= 0 && k < NookBook.Count) sb.Append("Hai bạn ghé ").Append(NookBook.Scene((NookAct)k)).Append(". ");
            if (critters != null && critters.Count > 0)
            {
                var names = new List<string>();
                foreach (int c in critters)
                    if (names.Count < 2 && c >= 0 && c < WalkCatalog.CritterCount) names.Add(WalkCatalog.CritterName(c));
                if (names.Count > 0) sb.Append("Gặp bạn ").Append(string.Join(", bạn ", names)).Append(". ");
            }
            if (rested) sb.Append("Hai bạn ngồi nghỉ ngắm cảnh cùng nhau. ");
            string keep = WalkCatalog.KeepsakeName(card.Keepsake);
            if (keep != null) sb.Append("Bé ngậm về ").Append(keep).Append(". ");
            return sb.ToString().Trim();
        }

        /// <summary>Câu bé viết (LLM) đã làm sạch cho bưu thiếp. null = rỗng.</summary>
        /// <summary>Dòng tem trên bưu thiếp: "15/12 · chiều tà · Đồi Cỏ và Suối · mưa lất phất".</summary>
        public static string PostcardStamp(WalkPostcard card)
        {
            if (card == null) return "";
            var b = new StringBuilder();
            string day = card.Day ?? "";
            if (day.Length == 10) b.Append(day.Substring(8, 2)).Append('/').Append(day.Substring(5, 2)).Append(" · ");
            string place = card.Nook >= 0 ? NookBook.Name(card.Nook) : null;   // ghé chốn nhỏ thì ghi tên chốn đó cho đáng nhớ
            b.Append(TimeName(WalkCatalog.TimeOf(card.Hour + 0.5f))).Append(" · ").Append(place ?? WalkCatalog.RouteName(card.Route));
            string sky = card.Rain ? "mưa lất phất"
                       : card.Weather == (int)WeatherKind.Sunny ? "trời nắng"
                       : card.Weather == (int)WeatherKind.Cloudy ? "trời mây"
                       : card.Weather == (int)WeatherKind.Snow ? "trời tuyết" : "trời ẩm";
            return b.Append(" · ").Append(sky).ToString();
        }

        public static string CleanCaption(string text) => BrainRules.Clean(text, CaptionChars);

        private static string StartleCause(int moment)
        {
            switch ((WalkMoment)moment)
            {
                case WalkMoment.FrogJump: return "tiếng ếch kêu ộp oạp";
                case WalkMoment.DuckParade: return "vịt mẹ kêu cạc cạc";
                case WalkMoment.SquirrelPinecone: return "quả thông rơi bộp xuống";
                default: return "tiếng động lạ";
            }
        }

        /// <summary>Cảm xúc của câu (tiếng kêu kèm câu / kêu thay câu khi không có LLM).</summary>
        public static VoiceMood MoodOf(WalkTalk why)
        {
            switch (why)
            {
                case WalkTalk.Rare: return VoiceMood.Surprise;
                case WalkTalk.Friend: return VoiceMood.Hello;
                case WalkTalk.Startled: return VoiceMood.Surprise;
                case WalkTalk.Rest: return VoiceMood.Content;
                default: return VoiceMood.Happy;
            }
        }

        // ------------------------------------------------------------------ giờ quen

        /// <summary>Giờ bé hay được dắt đi dạo (≥ 3 chuyến cùng giờ ±1), -1 = chưa có thói quen.</summary>
        public static int UsualHour(WalkData d)
        {
            if (d?.Hours == null || d.Hours.Count < 24) return -1;
            int best = -1, top = 2;
            for (int h = 0; h < 24; h++)
            {
                int n = d.Hours[h] * 2 + d.Hours[(h + 1) % 24] + d.Hours[(h + 23) % 24];
                if (n > top * 2 && d.Hours[h] >= 1)
                {
                    top = n / 2;
                    best = h;
                }
            }
            return best;
        }

        private static float Clamp01(float v) => float.IsNaN(v) ? 0.5f : v < 0f ? 0f : v > 1f ? 1f : v;
        private static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
    }

    /// <summary>Lượt nói của bé trong 1 chuyến (tối đa MaxLines câu LLM, mỗi chuyện nói 1 lần).</summary>
    public sealed class WalkVoice
    {
        private readonly int _max;
        private readonly HashSet<string> _said = new HashSet<string>();

        public WalkVoice(int max) { _max = Math.Max(0, max); }

        public int Used { get; private set; }
        public int Left => Math.Max(0, _max - Used);

        /// <summary>Chuyện này chưa nói + còn lượt: true và trừ lượt. Còn 1 lượt thì chỉ dành cho chuyện quan trọng (hiếm, lần đầu, bạn quen, chốn nhỏ).</summary>
        public bool Take(WalkTalk why, int value)
        {
            string key = (int)why + ":" + value;
            if (Left <= 0 || _said.Contains(key)) return false;
            if (Left == 1 && why > WalkTalk.Friend && why != WalkTalk.Nook) return false;
            _said.Add(key);
            Used++;
            return true;
        }

        /// <summary>LLM không viết được (máy không có LLM / bận): trả lượt, bé chỉ kêu.</summary>
        public void Refund() => Used = Math.Max(0, Used - 1);
    }
}
