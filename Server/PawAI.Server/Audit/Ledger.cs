using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Server
{
    public sealed class SeasonRow
    {
        public int Id, Points;
        public bool Vip;
        public List<int> Free = new List<int>(), Paid = new List<int>();
    }

    /// <summary>Bé đang theo dõi: mốc lúc bắt đầu theo dõi + tình trạng đã công nhận gần nhất.</summary>
    public sealed class PetRow
    {
        public PetMarks Marks;

        /// <summary>Bắt đầu theo dõi lúc nào (giờ máy chủ), lúc đó bé có bao nhiêu giờ lớn / điểm tập.</summary>
        public long OpenMs;
        public double OpenGrowth, OpenTrained;

        /// <summary>Giờ lớn du di thêm: người mới chơi không mạng mấy hôm đầu, chưa biết đồng hồ máy họ lệch bao nhiêu.</summary>
        public double Grace;

        public double Trained;
        public int Tonic;
    }

    /// <summary>Bé đã kiểm, cho vé PvP.</summary>
    public sealed class VerifiedPet
    {
        public EvolutionStage Stage;
        public AdultForm Form;
        public double Trained;
        public int Tonic;
    }

    /// <summary>
    /// Sổ cái của 1 người chơi trên máy chủ (GDD G105): số đã công nhận ở lần gửi trước + số cộng dồn trong sổ của máy lúc đó. Lần gửi sau chỉ tính phần chênh.
    /// Chỉ có số, không có chữ nào của người chơi.
    /// </summary>
    public sealed class Ledger
    {
        public long AtMs;
        public int Day;

        /// <summary>Sổ của máy lần trước (TradeBook): khác SinceUtc = máy vừa mở sổ khác.</summary>
        public DateTime Since;
        public Dictionary<string, long> In = new Dictionary<string, long>();
        public Dictionary<string, long> Goods = new Dictionary<string, long>();
        public Dictionary<string, int> GemFor = new Dictionary<string, int>();
        public long Out, GemOut;

        /// <summary>Đã công nhận.</summary>
        public int Coins, Gems;
        public Dictionary<int, int> Bag = new Dictionary<int, int>();
        public bool FreeMedicine;
        public List<SeasonRow> Seasons = new List<SeasonRow>();

        /// <summary>Đơn Ngọc đã tính: -1 = đang có hiệu lực, từ 0 = đã hoàn tiền, thu lại bấy nhiêu.</summary>
        public Dictionary<string, int> Orders = new Dictionary<string, int>();

        /// <summary>Còn được thu bao nhiêu ở từng nguồn có trần (âm = đã ứng trước).</summary>
        public Dictionary<string, double> Left = new Dictionary<string, double>();

        /// <summary>Trận thắng PvP trên máy chủ tính từ lúc này, và số Coin thắng trận đã công nhận.</summary>
        public long WinsFromMs, PvpPaid;

        public PetRow Pet;
        public List<string> Closed = new List<string>();

        private static readonly JsonSerializerSettings Json = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore, DateTimeZoneHandling = DateTimeZoneHandling.Utc, ObjectCreationHandling = ObjectCreationHandling.Replace,
        };

        public string Write() => JsonConvert.SerializeObject(this, Json);
        public static Ledger Read(string json) => string.IsNullOrEmpty(json) ? null : JsonConvert.DeserializeObject<Ledger>(json, Json);

        public VerifiedPet Verified => Pet?.Marks == null ? null : new VerifiedPet { Stage = Pet.Marks.Stage, Form = Pet.Marks.Form, Trained = Pet.Trained, Tonic = Pet.Tonic };
    }
}
