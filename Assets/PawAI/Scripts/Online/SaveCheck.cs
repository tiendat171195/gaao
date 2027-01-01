using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Online
{
    /// <summary>1 món trong túi lệch bao nhiêu (âm = thừa, phải bớt).</summary>
    public sealed class GoodFix
    {
        public int Good;
        public int Delta;
    }

    /// <summary>1 mùa battle pass phải sửa: điểm đúng, VIP có thật không, quà nào đã nhận mà chưa tới mốc.</summary>
    public sealed class SeasonFix
    {
        public int Id;
        public int Points;
        public bool NoVip;
        public List<int> Free, Paid;
    }

    /// <summary>Sao của 1 màn / 1 tầng (tính từ 0) chỉ được tối đa bấy nhiêu.</summary>
    public sealed class StarFix
    {
        public int At;
        public int Stars;
    }

    /// <summary>
    /// Máy chủ kiểm file lưu thấy chỗ không khớp (GDD G105): chỉ những chỗ đó, dạng CHÊNH LỆCH so với file máy vừa gửi, vì trong lúc chờ trả lời người chơi
    /// vẫn chơi tiếp. null = khớp hết. Không bao giờ có lệnh khóa hay xóa bé.
    /// </summary>
    public sealed class SaveFix
    {
        public int Coins, Gems;
        public List<GoodFix> Goods;
        public List<SeasonFix> Seasons;

        /// <summary>Các mục dưới chỉ áp dụng cho đúng bé này (bé khác thì bỏ qua).</summary>
        public string PetId;

        /// <summary>Giờ lớn phải bớt + giai đoạn cao nhất đúng với giờ lớn đó (-1 = không đổi).</summary>
        public double DropHours;
        public int MaxStage = -1;
        public List<StarFix> Hunt, Tower;

        public bool Any => Coins != 0 || Gems != 0 || Goods != null || Seasons != null || DropHours > 0 || MaxStage >= 0 || Hunt != null || Tower != null;
    }

    /// <summary>Vừa sửa số liệu theo máy chủ. Lines = từng chỗ, bằng lời (App báo + gửi vào hòm thư).</summary>
    public readonly struct SaveFixed
    {
        public readonly IReadOnlyList<string> Lines;
        public SaveFixed(IReadOnlyList<string> lines) { Lines = lines; }
    }

    /// <summary>Máy chủ đang giữ bản chơi mới hơn bản trên máy (vd vừa khôi phục bản sao lưu cũ của điện thoại): đã tải về, mở lại game là chơi tiếp bản đó.</summary>
    public readonly struct NewerSaveFound
    {
    }

    /// <summary>Áp phần sửa của máy chủ vào file lưu đang chạy.</summary>
    public static class SaveFixer
    {
        public static List<string> Apply(PetService pets, SaveFix f, EventBus bus, DateTime now)
        {
            var lines = new List<string>();
            var after = new List<Action>();   // báo sau khi đã sửa và lưu HẾT: có chỗ nghe xong là gửi file lên ngay, gửi bản sửa dở thì máy chủ trừ lần nữa
            if (f == null || pets.Wallet == null) return lines;
            if (f.Coins != 0)
            {
                WalletData w = pets.Wallet;
                int was = w.Coins;
                w.Coins = Math.Max(0, was + f.Coins);
                if (w.Coins != was) lines.Add("Coin: " + Signed(w.Coins - was));
                after.Add(() => bus.Publish(new CoinsChanged(w.Coins, w.Coins - was, "máy chủ chỉnh")));
            }
            if (f.Gems != 0)
            {
                GemData g = pets.Gems;
                int was = g.Gems;
                g.Gems = Math.Max(0, was + f.Gems);
                if (g.Gems != was) lines.Add("Ngọc Mắt Mèo: " + Signed(g.Gems - was));
                after.Add(() => bus.Publish(new GemsChanged(g.Gems, g.Gems - was, "máy chủ chỉnh")));
            }
            if (f.Goods != null)
                foreach (GoodFix x in f.Goods)
                {
                    List<int> c = pets.Bag.Counts;
                    if (x == null || x.Good < 0 || x.Good >= c.Count || !ShopCatalog.Sells((ShopGood)x.Good)) continue;
                    int was = c[x.Good];
                    c[x.Good] = Math.Max(0, was + x.Delta);
                    if (c[x.Good] == was) continue;
                    lines.Add(ShopCatalog.Of((ShopGood)x.Good).Name + ": " + Signed(c[x.Good] - was));
                    int have = c[x.Good];
                    after.Add(() => bus.Publish(new BagChanged((ShopGood)x.Good, have, have - was)));
                }
            if (f.Seasons != null && pets.Pass != null)
            {
                foreach (SeasonFix x in f.Seasons)
                {
                    PassSeason s = x == null ? null : pets.Pass.Seasons.Find(k => k.Id == x.Id);
                    if (s == null) continue;
                    if (x.NoVip && s.Vip)
                    {
                        s.Vip = false;
                        lines.Add("VIP battle pass mùa " + s.Id + ": chưa mua");
                    }
                    if (x.Points > 0)
                    {
                        s.Points = Math.Max(0, s.Points - x.Points);
                        lines.Add("Điểm battle pass mùa " + s.Id + ": -" + x.Points);
                    }
                    if (x.Free != null) s.Free.RemoveAll(x.Free.Contains);
                    if (x.Paid != null) s.Paid.RemoveAll(x.Paid.Contains);
                }
                after.Add(() => bus.Publish(new PassChanged()));
            }
            PetData p = pets.Current;
            if (p?.Growth != null && f.PetId != null && p.Id == f.PetId) ApplyPet(pets, p, f, now, lines, () => bus.Publish(new PetNeedsChanged(p)), after);
            pets.Save();
            foreach (Action a in after) a();
            return lines;
        }

        private static void ApplyPet(PetService pets, PetData p, SaveFix f, DateTime now, List<string> lines, Action changed, List<Action> after)
        {
            PetGrowth g = p.Growth;
            if (f.DropHours > 0)
            {
                g.GrowthHours = Math.Max(0.0, g.GrowthHours - f.DropHours);
                if (p.LastSimulatedUtc > now) p.LastSimulatedUtc = now;   // máy từng chạy sai ngày tới trước: bé lớn tiếp ngay, không đứng yên chờ đồng hồ đuổi kịp
                lines.Add("Giờ lớn của bé: -" + f.DropHours.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture));
            }
            if (f.MaxStage >= 0 && (int)g.Stage > f.MaxStage)
            {
                g.Stage = (EvolutionStage)f.MaxStage;
                if (g.Stage < EvolutionStage.Adult) g.Form = AdultForm.None;
                if (g.Stage < EvolutionStage.Ultimate)
                {
                    g.UltimateAtGrowthHours = -1;
                    g.UltimateStars = 0;
                }
                lines.Add("Bé về lại " + g.Stage);
            }
            if (f.DropHours > 0) g.EvolutionPending = false;   // đủ giờ thật thì lần tính tới bé tự vào kén lại
            if (Cut(f.Hunt, pets.Adventure.Stars)) lines.Add("Sao săn quái: bỏ những màn chưa thể qua");
            if (Cut(f.Tower, pets.Tower.Stars)) lines.Add("Sao leo tháp: bỏ những tầng chưa thể qua");
            after.Add(changed);
        }

        private static bool Cut(List<StarFix> fixes, List<int> stars)
        {
            bool any = false;
            if (fixes != null)
                foreach (StarFix x in fixes)
                    if (x != null && x.At >= 0 && x.At < stars.Count && stars[x.At] > x.Stars)
                    {
                        stars[x.At] = Math.Max(0, x.Stars);
                        any = true;
                    }
            while (any && stars.Count > 0 && stars[stars.Count - 1] == 0) stars.RemoveAt(stars.Count - 1);
            return any;
        }

        private static string Signed(int n) => (n > 0 ? "+" : "") + n;
    }
}
