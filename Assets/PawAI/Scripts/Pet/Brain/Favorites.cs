using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Pet
{
    /// <summary>Brain thêm 3: 1 chỗ trong vườn bé từng vui (vị trí trên mặt đất, điểm vui cộng dồn, phai dần mỗi ngày).</summary>
    public sealed class PlaceMemory
    {
        public float X, Y;
        public float Score;
        public string Day;

        /// <summary>Chuyện vui gần nhất ở đây (vd "được bạn vuốt ve") để bé kể vì sao thích chỗ này.</summary>
        public string Moment;

        /// <summary>Đã thành chỗ yêu thích (bé đã "chọn" rồi).</summary>
        public bool Chosen;
    }

    /// <summary>
    /// Brain thêm 3: bé tự chọn chỗ yêu thích trong vườn và trò / đồ chơi ưa thích từ những lần vui, rồi hay quay lại đó.
    /// Không cố định theo DNA: chỗ bạn hay vuốt ve, chơi với bé sẽ thành chỗ của bé; bé hay vui với trò nào thì mê trò đó.
    /// </summary>
    public static class FavoriteRules
    {
        public const float MergeRadius = 1.8f;
        public const int MaxPlaces = 6;

        /// <summary>Điểm vui cộng dồn tới bấy nhiêu thì chỗ đó thành chỗ yêu thích (vài lần vui ở cùng 1 chỗ).</summary>
        public const float FavoriteAt = 2.2f;

        /// <summary>Mỗi ngày điểm vui còn lại bấy nhiêu phần (lâu không vui ở đó thì bé quên dần).</summary>
        public const float DailyKeep = 0.85f;
        public const float ForgetBelow = 0.08f;

        /// <summary>Trò chơi: chơi ít nhất bấy nhiêu lần và thích ít nhất bấy nhiêu thì mới thành trò mê nhất.</summary>
        public const int ToyMinCount = 3;
        public const float ToyMinAffinity = 0.35f;
        public const int ToyKinds = 5;

        public static string ToyKey(int playKind) => "toy:" + playKind;

        /// <summary>Bé vừa vui ở `pos` (joy 0..1): cộng vào chỗ gần nhất hoặc ghi chỗ mới. Trả chỗ vừa thành chỗ yêu thích (lần đầu), không thì null.</summary>
        public static PlaceMemory Learn(RecallData r, Vector2 pos, float joy, string moment, string today)
        {
            if (r == null || joy <= 0f) return null;
            if (r.Places == null) r.Places = new List<PlaceMemory>();
            PlaceMemory near = null;
            float best = MergeRadius;
            foreach (PlaceMemory p in r.Places)
            {
                float d = Vector2.Distance(new Vector2(p.X, p.Y), pos);
                if (d <= best) { best = d; near = p; }
            }
            if (near == null)
            {
                near = new PlaceMemory { X = pos.X, Y = pos.Y };
                r.Places.Add(near);
            }
            else
            {
                float w = joy / (near.Score + joy);   // tâm chỗ dời dần về nơi hay vui
                near.X += (pos.X - near.X) * w;
                near.Y += (pos.Y - near.Y) * w;
            }
            near.Score = Math.Min(12f, near.Score + joy);
            near.Day = today;
            if (!string.IsNullOrEmpty(moment)) near.Moment = moment;
            while (r.Places.Count > MaxPlaces)
            {
                int drop = 0;
                for (int i = 1; i < r.Places.Count; i++)
                    if (r.Places[i].Score < r.Places[drop].Score) drop = i;
                r.Places.RemoveAt(drop);
            }
            if (!r.Places.Contains(near) || near.Chosen || near.Score < FavoriteAt || Favorite(r) != near) return null;
            near.Chosen = true;
            return near;
        }

        /// <summary>Sang ngày mới: điểm vui phai dần; quá nhạt thì quên chỗ đó.</summary>
        public static void Decay(RecallData r, int days)
        {
            if (r?.Places == null || days <= 0) return;
            float keep = (float)Math.Pow(DailyKeep, Math.Min(days, 30));
            foreach (PlaceMemory p in r.Places)
            {
                p.Score *= keep;
                if (p.Score < FavoriteAt * 0.5f) p.Chosen = false;
            }
            r.Places.RemoveAll(p => p.Score < ForgetBelow);
        }

        /// <summary>Chỗ yêu thích lúc này (điểm cao nhất, đủ ngưỡng), null = chưa có.</summary>
        public static PlaceMemory Favorite(RecallData r)
        {
            if (r?.Places == null) return null;
            PlaceMemory top = null;
            foreach (PlaceMemory p in r.Places)
                if (top == null || p.Score > top.Score) top = p;
            return top != null && top.Score >= FavoriteAt ? top : null;
        }

        /// <summary>Trò bé mê nhất (PlayKind), -1 = chưa có trò nào nổi bật.</summary>
        public static int FavoriteToy(RecallData r)
        {
            if (r?.Bonds == null) return -1;
            int best = -1;
            float top = ToyMinAffinity;
            for (int k = 0; k < ToyKinds; k++)
            {
                Association a = RecallRules.Bond(r, ToyKey(k));
                if (a == null || a.Count < ToyMinCount || a.Affinity < top) continue;
                top = a.Affinity;
                best = k;
            }
            return best;
        }

        /// <summary>Tên trò (thứ tự PlayKind: nhặt bóng, vồ lông vũ, đớp bong bóng, tự chơi bóng, đuổi bướm).</summary>
        public static string ToyName(int playKind)
        {
            switch (playKind)
            {
                case 0: return "chơi bóng bạn ném";
                case 1: return "vồ cọng lông vũ";
                case 2: return "đớp bong bóng xà phòng";
                case 3: return "tự lăn bóng chơi";
                case 4: return "đuổi bướm";
                default: return null;
            }
        }

        /// <summary>Trò có trái bóng (bé mê thì rảnh là tự lăn bóng chơi).</summary>
        public static bool IsBall(int playKind) => playKind == 0 || playKind == 3;

        /// <summary>Gọi tên chỗ cho dễ hiểu (theo khu gần nhất, không thì gốc cây, không thì bãi cỏ).</summary>
        public static string PlaceName(int zone, bool underTree)
        {
            switch (zone)
            {
                case 1: return "góc gần chòi ăn";
                case 2: return "bờ hồ nước";
                case 4: return "chỗ cạnh ổ ngủ";
                case 8: return "chỗ ghế đá";
                case 9: return "góc vườn rau";
                case 3: return "góc hình nộm";
            }
            return underTree ? "gốc cây quen" : "một góc bãi cỏ";
        }

        /// <summary>"Chuyện lúc này" cho LLM: bé tự ra chỗ yêu thích.</summary>
        public static string SpotFacts(string place, string moment) =>
            "Bé tự chạy ra " + place + ", chỗ yêu thích của bé trong vườn" +
            (string.IsNullOrEmpty(moment) ? "" : " (ở đây bé từng " + moment + ")") + ". Bé nói với bạn vì sao thích chỗ này.";

        /// <summary>"Chuyện lúc này": bé vừa nhận ra mình mê trò này nhất.</summary>
        public static string ToyFacts(int playKind) =>
            ToyName(playKind) == null ? null : "Bé vừa " + ToyName(playKind) + " xong và nhận ra đây là trò bé mê nhất. Bé hào hứng nói với bạn.";
    }
}
