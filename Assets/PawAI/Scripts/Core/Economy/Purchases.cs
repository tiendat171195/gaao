using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace PawAI.Core
{
    /// <summary>1 gói Ngọc bán bằng tiền thật ở Google Play / App Store. Giá thật do cửa hàng quyết định, game chỉ hiện lại.</summary>
    public sealed class StoreProduct
    {
        /// <summary>Mã sản phẩm, phải trùng từng chữ với mã tạo ở Play Console và App Store Connect.</summary>
        public string Id;

        /// <summary>Số Ngọc Mắt Mèo trong gói.</summary>
        public int Gems;

        /// <summary>Giá gợi ý lúc tạo sản phẩm (đồng). Bản thử hiện giá này.</summary>
        public int SuggestedVnd;
    }

    /// <summary>
    /// Danh mục bán bằng tiền thật (GDD G90). Máy chủ dùng chung danh mục này: mã lạ là từ chối. Dat 26/12: "Nạp tiền cho nạp thành dạng tiền tệ khác rồi
    /// dùng đó, đừng cho thẳng vnđ": tiền thật chỉ mua Ngọc, món trong game có giá bằng Ngọc. Không bán Coin và không đổi Ngọc ra Coin: Coin mua được
    /// thức ăn, thuốc nên bán Coin là phá cân bằng.
    /// </summary>
    public static class StoreProducts
    {
        public const string Gems50 = "com.tiedee.pawai.gems50", Gems110 = "com.tiedee.pawai.gems110", Gems240 = "com.tiedee.pawai.gems240";

        public static readonly IReadOnlyList<StoreProduct> All = new[]
        {
            new StoreProduct { Id = Gems50, Gems = 50, SuggestedVnd = 49000 },     // vừa đúng 1 viên đá: mua lẻ không bị thừa Ngọc
            new StoreProduct { Id = Gems110, Gems = 110, SuggestedVnd = 99000 },
            new StoreProduct { Id = Gems240, Gems = 240, SuggestedVnd = 199000 },
        };

        public static StoreProduct Of(string id)
        {
            foreach (StoreProduct p in All)
                if (p.Id == id) return p;
            return null;
        }
    }

    /// <summary>Khóa của 1 giao dịch: tên cửa hàng + băm mã giao dịch. Máy và máy chủ tính giống nhau nên so được mà không phải lưu mã gốc.</summary>
    public static class PurchaseKeys
    {
        public const string Google = "google", Apple = "apple", Test = "test";

        public static string Of(string store, string transactionId)
        {
            if (string.IsNullOrEmpty(store) || string.IsNullOrEmpty(transactionId)) return null;
            using (SHA256 sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes(transactionId));
                var sb = new StringBuilder(store).Append(':');
                for (int i = 0; i < 16; i++) sb.Append(h[i].ToString("x2"));
                return sb.ToString();
            }
        }
    }

    public sealed class RefundedOrder
    {
        public string Key;
        public int Taken;
    }

    /// <summary>
    /// Sổ giao dịch đã giao hàng (GameSave.Purchases, của người chơi nên bé mất vẫn còn). Ghi cùng 1 lần lưu với món vừa giao:
    /// cửa hàng báo lại giao dịch cũ (app bị tắt giữa chừng) thì không giao lần 2.
    /// </summary>
    public sealed class PurchaseLedger
    {
        public List<string> Keys = new List<string>();

        /// <summary>Đơn đã giao rồi được cửa hàng hoàn tiền, kèm số Ngọc đã thu lại (0 = tiêu hết rồi, không thu). Mỗi đơn chỉ thu 1 lần.</summary>
        public List<RefundedOrder> Refunded = new List<RefundedOrder>();

        public bool Has(string key) => key != null && Keys.Contains(key);

        public void Add(string key)
        {
            if (key != null && !Keys.Contains(key)) Keys.Add(key);
        }
    }
}
