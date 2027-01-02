using System;
using System.Collections.Generic;

namespace PawAI.Core
{
    /// <summary>Loại cây trồng ở vườn rau (Phase 10.2). Số = chỉ số trong Seeds / Basket của FarmData (không đổi số cũ).</summary>
    public enum CropKind { Strawberry = 0, Carrot = 1, Blueberry = 2, Pumpkin = 3 }

    /// <summary>1 luống đất. Cây lớn theo giờ thật (kể cả lúc tắt app); đất khô thì gần như đứng lại.</summary>
    public sealed class PlotState
    {
        public bool Planted;
        public CropKind Crop;

        /// <summary>Cây đã lớn được bấy nhiêu "giờ lớn" (giờ đất khô chỉ tính một phần). Đủ thời gian của loại cây = chín.</summary>
        public double GrownHours;

        /// <summary>Lần cuối tính lớn (UTC). Tính lại từ mốc này nên không cần lưu mỗi giây.</summary>
        public DateTime UpdatedUtc;

        /// <summary>Đất còn ẩm tới lúc này (UTC). Quá mốc = đất khô, tưới được.</summary>
        public DateTime WetUntilUtc;

        /// <summary>Có sâu đang gặm lá (16/12): cây lớn chậm một nửa tới khi bé / bạn bắt sâu.</summary>
        public bool Pest;

        /// <summary>Vụ này sâu đã bò tới mấy lần (24/12: mỗi loại cây có số lần định sẵn, rải dọc lúc cây lớn) + hạt giống để mỗi vụ sâu tới 1 lúc khác.</summary>
        public int PestsCome;
        public int PestSeed;

        public PlotState Clone() => (PlotState)MemberwiseClone();
    }

    /// <summary>Tên tiếng Việt của loại cây (dùng chung: vườn rau, thẻ kết quả săn quái, HUD).</summary>
    public static class CropNames
    {
        private static readonly string[] Names = { "Dâu tây", "Cà rốt", "Việt quất", "Bí ngô" };

        public static string Of(CropKind kind) => (int)kind >= 0 && (int)kind < Names.Length ? Names[(int)kind] : kind.ToString();
    }

    /// <summary>Món nấu từ 2 quả trong giỏ (Phase 13.4): 4 loại quả → 10 cặp = 10 món. Lưu file theo số.</summary>
    public enum DishKind
    {
        Smoothie = 0, CarrotStew = 1, BlueberryJam = 2, PumpkinPie = 3, BerrySalad = 4, BerryTart = 5, PumpkinSweet = 6, CarrotJuice = 7,
        PumpkinSoup = 8, PumpkinTart = 9,
    }

    /// <summary>Tên + công thức (2 quả) của 10 món (dùng chung: bếp, sổ tay, kỷ niệm, nhật ký).</summary>
    public static class DishBook
    {
        public const int Count = 10;

        private static readonly string[] Names =
        {
            "Sinh tố dâu", "Cà rốt hầm", "Mứt việt quất", "Bánh bí ngô", "Salad dâu cà rốt", "Bánh tart dâu việt quất",
            "Chè bí dâu", "Nước ép cà rốt việt quất", "Súp bí ngô cà rốt", "Bánh bí việt quất",
        };

        private static readonly CropKind[] FirstOf =
        {
            CropKind.Strawberry, CropKind.Carrot, CropKind.Blueberry, CropKind.Pumpkin, CropKind.Strawberry, CropKind.Strawberry,
            CropKind.Strawberry, CropKind.Carrot, CropKind.Carrot, CropKind.Blueberry,
        };

        private static readonly CropKind[] SecondOf =
        {
            CropKind.Strawberry, CropKind.Carrot, CropKind.Blueberry, CropKind.Pumpkin, CropKind.Carrot, CropKind.Blueberry,
            CropKind.Pumpkin, CropKind.Blueberry, CropKind.Pumpkin, CropKind.Pumpkin,
        };

        public static string Name(DishKind d) => (int)d >= 0 && (int)d < Count ? Names[(int)d] : d.ToString();

        public static CropKind First(DishKind d) => FirstOf[Math.Max(0, Math.Min(Count - 1, (int)d))];

        public static CropKind Second(DishKind d) => SecondOf[Math.Max(0, Math.Min(Count - 1, (int)d))];

        /// <summary>Công thức đọc cho dễ: "Dâu tây + Cà rốt".</summary>
        public static string Recipe(DishKind d) => CropNames.Of(First(d)) + " + " + CropNames.Of(Second(d));

        /// <summary>2 quả này nấu ra món gì (không kể thứ tự).</summary>
        public static DishKind Of(CropKind a, CropKind b)
        {
            for (int i = 0; i < Count; i++)
                if ((FirstOf[i] == a && SecondOf[i] == b) || (FirstOf[i] == b && SecondOf[i] == a)) return (DishKind)i;
            return DishKind.Smoothie;
        }
    }

    /// <summary>Nơi cất hạt giống (FarmService). Săn quái (Battle) nhặt được hạt thì bỏ vào đây, không cần biết vườn rau.</summary>
    public interface ISeedBag
    {
        void AddSeeds(CropKind kind, int count);
    }

    /// <summary>Việc bé làm ở vườn rau theo lời bạn (28/12, Dat: "mọi thao tác nên để bé làm").</summary>
    public enum FarmJob { Sow = 0, Bug = 1, Water = 2, Harvest = 3 }

    /// <summary>1 việc bạn đã nhờ bé, chờ bé rảnh / dậy / khỏe thì làm. Lưu trong file để tắt game lúc bé ngủ vẫn còn.</summary>
    public sealed class FarmOrder
    {
        public int Plot;
        public FarmJob Job;

        /// <summary>Gieo hạt gì (chỉ dùng cho Sow).</summary>
        public CropKind Crop;

        /// <summary>Bé tự làm tiếp (gieo xong đi tưới), không phải bạn chạm: không tính vào nhiệm vụ.</summary>
        public bool Auto;

        /// <summary>Bé bắt tay vào việc này lúc nào (2/1): bạn thoát game giữa chừng thì chỉ phải làm nốt phần còn lại. null = chưa bắt đầu.</summary>
        public DateTime? StartedUtc;

        public FarmOrder Clone() => (FarmOrder)MemberwiseClone();
    }

    /// <summary>Vườn rau (Phase 10.2, trong file lưu game; bé mất thì luống + sổ công thức về 0, hạt / quả / món nấu giữ): luống đất, hạt giống, giỏ quả đã hái.</summary>
    public sealed class FarmData
    {
        public List<PlotState> Plots = new List<PlotState>();

        /// <summary>Hạt giống đang có, theo loại (chỉ số = CropKind).</summary>
        public List<int> Seeds = new List<int>();

        /// <summary>Quả trong giỏ cạnh chòi ăn, theo loại (chỉ số = CropKind).</summary>
        public List<int> Basket = new List<int>();

        /// <summary>Tổng số lần thu hoạch (thống kê).</summary>
        public int Harvests;

        /// <summary>Đã tặng gói hạt khởi đầu chưa (mở vườn rau lần đầu được tặng ít hạt để gieo thử).</summary>
        public bool StarterGiven;

        /// <summary>Luật lớn của các luống đang lưu: 0 = trước 24/12 (cây lớn 1,5–10 giờ), 1 = 24/12 (8–36 giờ), 2 = 25/12 (1 / 3 / 5 / 7 ngày). FarmService đổi 1 lần khi nạp file cũ.</summary>
        public int GrowRules;

        /// <summary>Hộp món đã nấu (Phase 13.4, chỉ số = DishKind) + số lần đã nấu từng món (&gt; 0 = có trong sổ công thức).</summary>
        public List<int> Dishes = new List<int>();
        public List<int> Cooked = new List<int>();

        /// <summary>Việc bạn nhờ mà bé chưa làm xong (28/12), theo thứ tự nhờ.</summary>
        public List<FarmOrder> Orders = new List<FarmOrder>();
    }
}
