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
            ForecastResult r = EconomyForecast.Run(p, days);
            Console.WriteLine("== " + p.Name);
            Console.WriteLine(" ngày |  thu  (đều) |  ăn  thuốc  chơi  hạt |  đồ lâu dài | ví");
            foreach (ForecastDay d in r.Days)
                if (d.Day < 8 || d.Day % 5 == 0 || d.Day == days - 1)
                    Console.WriteLine($" D{d.Day,-3} | {d.Income,5:0} ({d.DailyIncome,4:0}) | {d.Food,4:0} {d.Care,5:0} {d.Toys,5:0} {d.Seeds,4:0} | {d.Cosmetics,4:0} ({d.CosmeticsOwned,2}) | {d.Balance,6:0}");
            Console.WriteLine($" → D3–D{days - 1}: thu đều {r.AvgDailyIncome(3, days - 1):0}/ngày, chi (không tính đồ lâu dài) {r.AvgSpendNoCosmetics(3, days - 1):0}/ngày " +
                              $"(tiền ăn {r.AvgFood(3, days - 1):0}), ví thấp nhất {r.MinBalance:0}, sắm đủ {r.CosmeticsTotal} Coin đồ lâu dài: " +
                              (r.AllCosmeticsDay >= 0 ? "D" + r.AllCosmeticsDay : "chưa đủ") + $", cuối kỳ còn {r.Days[r.Days.Count - 1].Balance:0}");
            Console.WriteLine();
        }
    }
}
