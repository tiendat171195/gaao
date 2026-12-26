using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace PawAI.Core
{
    /// <summary>1 món bán bằng tiền thật ở Google Play / App Store. Giá thật do cửa hàng quyết định, game chỉ hiện lại.</summary>
    public sealed class StoreProduct
    {
        /// <summary>Mã sản phẩm, phải trùng từng chữ với mã tạo ở Play Console và App Store Connect.</summary>
        public string Id;

        public ShopGood Good;
        public int Count = 1;

        /// <summary>Giá gợi ý lúc tạo sản phẩm (đồng). Bản thử hiện giá này.</summary>
        public int SuggestedVnd;
    }

    /// <summary>
    /// Danh mục món bán bằng tiền thật (26/12, GDD G90). Máy chủ dùng chung danh mục này: mã lạ là từ chối.
    /// Bán thẳng món, không bán gói Coin: Coin mua được mọi thứ trong quầy nên bán Coin là đổi hết cân bằng của game.
    /// </summary>
    public static class StoreProducts
    {
        public const string Stone = "com.tiedee.pawai.elementstone";

        public static readonly IReadOnlyList<StoreProduct> All = new[]
        {
            new StoreProduct { Id = Stone, Good = ShopGood.ElementStone, Count = 1, SuggestedVnd = 49000 },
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

    /// <summary>
    /// Sổ giao dịch đã giao hàng (GameSave.Purchases, của người chơi nên bé mất vẫn còn). Ghi cùng 1 lần lưu với món vừa giao:
    /// cửa hàng báo lại giao dịch cũ (app bị tắt giữa chừng) thì không giao lần 2.
    /// </summary>
    public sealed class PurchaseLedger
    {
        public List<string> Keys = new List<string>();

        public bool Has(string key) => key != null && Keys.Contains(key);

        public void Add(string key)
        {
            if (key != null && !Keys.Contains(key)) Keys.Add(key);
        }
    }
}
