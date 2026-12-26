// Bảng cân bằng kinh tế (quầy hàng làm lại 18/12): mỗi kiểu người chơi 1 bảng theo ngày + tổng kết.
//   cd Tools/EconomyBalance && dotnet run -c Release -- [số ngày, mặc định 30]
using System;
using PawAI.Economy;

static class Program
{
    static void Main(string[] args)
    {
        int days = args.Length > 0 ? int.Parse(args[0]) : 30;
        foreach (PlayerProfile p in PlayerProfile.All)
        {
            ForecastResult r = EconomyForecast.Run(p, days), hoard = EconomyForecast.Run(p, days, splurge: false);
            Console.WriteLine("== " + p.Name);
            Console.WriteLine(" ngày |  thu  (đều) |  ăn  thuốc  chơi  hạt |  đồ lâu dài | ví");
            foreach (ForecastDay d in r.Days)
                if (d.Day < 8 || d.Day % 5 == 0 || d.Day == days - 1)
                    Console.WriteLine($" D{d.Day,-3} | {d.Income,5:0} ({d.DailyIncome,4:0}) | {d.Food,4:0} {d.Care,5:0} {d.Toys,5:0} {d.Seeds,4:0} | {d.Cosmetics,4:0} ({d.CosmeticsOwned,2}) | {d.Balance,6:0}");
            var (tower, stages, book, growth) = r.OneTimeTotals();
            Console.WriteLine($" → thưởng 1 lần cả kỳ: tháp {tower:0}, màn thám hiểm mới {stages:0}, sổ quái {book:0}, lớn lên + tình thân + sinh nhật {growth:0}");
            Console.WriteLine($" → D3–D{days - 1}: thu đều {r.AvgDailyIncome(3, days - 1):0}/ngày + thưởng 1 lần {r.AvgIncome(3, days - 1) - r.AvgDailyIncome(3, days - 1):0}/ngày, " +
                              $"chi thường {r.AvgSpendNoCosmetics(3, days - 1):0}/ngày (tiền ăn {r.AvgFood(3, days - 1):0}), " +
                              $"ví thấp nhất {r.MinBalance:0}, cuối kỳ còn {r.Days[r.Days.Count - 1].Balance:0} (không mua thêm gì: {hoard.Days[hoard.Days.Count - 1].Balance:0})" +
                              (r.CosmeticsTotal > 0 ? $", sắm đủ {r.CosmeticsTotal} Coin đồ lâu dài: " + (r.AllCosmeticsDay >= 0 ? "D" + r.AllCosmeticsDay : "chưa đủ") : ""));
            Console.WriteLine($" → hạt giống: nhặt {r.AvgSeedsFound(3, days - 1):0.00}/ngày, quả vườn lo {r.AvgFruitShare(3, days - 1) * 100:0}% phần no; " +
                              $"D{days / 2}–D{days - 1} thu đều {r.AvgDailyIncome(days / 2, days - 1):0}, cần chi {hoard.AvgSpendNoCosmetics(days / 2, days - 1):0}");
            int stone = PawAI.Core.ShopCatalog.Of(PawAI.Core.ShopGood.ElementStone).Price, got = hoard.Days.FindIndex(x => x.Balance >= stone);
            Console.WriteLine($" → đá chọn hệ {stone} Coin: lúc bé lên Adult (D{p.EvolveDays[2]}) ví {hoard.Days[p.EvolveDays[2]].Balance:0}, dành dụm thì đủ ở D{got}");
            Console.WriteLine();
        }
    }
}
