using System;
using PawAI.Core;
using PawAI.Economy;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Đường mua VIP battle pass (Dat 26/12: "Thêm entry để mua bằng ngọc, nếu ko có ngọc thì nhảy tiếp với entry nạp ngọc bằng tiền"):
    ///  * đủ Ngọc: hỏi lại 1 lần rồi mới trừ;
    ///  * thiếu Ngọc: sang thẳng thẻ nạp, ghi còn thiếu bao nhiêu. Nạp xong quay lại đây, đóng thẻ nạp thì về battle pass.
    /// SceneFlow đưa vào cách mở thẻ nạp + thẻ battle pass, nên đường này chạy thử được ngoài Unity.
    /// </summary>
    public sealed class VipFlow
    {
        public PassService Pass;
        public IGemWallet Gems;

        /// <summary>Bản này có bán Ngọc không.</summary>
        public Func<bool> Sells;

        /// <summary>Mở thẻ nạp: (làm tiếp khi Ngọc tới ví, món đang thiếu).</summary>
        public Action<Action, GemNeed> TopUp;

        /// <summary>Về thẻ battle pass. true = vừa mở VIP xong.</summary>
        public Action<bool> Back;

        public Action Bought;

        public void Open()
        {
            if (Pass.Vip)
            {
                Back(false);
                return;
            }
            if (!Gems.CanAfford(PassConfig.VipGems) && Sells())
            {
                TopUp(Open, new GemNeed
                {
                    Cost = PassConfig.VipGems, What = "mở VIP mùa " + Pass.Number, Cancel = () => Back(false),
                    Note = Pass.DaysLeft <= PassConfig.LateDays ? "Mùa này chỉ còn " + Pass.DaysLeft + " ngày." : null,
                });
                return;
            }
            GardenUi.ShowVipOffer(Pass, Gems.Gems, i =>
            {
                if (i != 0)
                {
                    Back(false);
                    return;
                }
                bool ok = Pass.BuyVip();
                if (ok) Bought?.Invoke();
                GardenUi.Toast(ok ? "Đã mở VIP mùa " + Pass.Number + " · -" + PassConfig.VipGems + " " + GemWallet.Short
                               : Gems.NeedsNetwork ? "Cần có mạng để dùng Ngọc, bạn chưa bị trừ gì" : "Chưa mua được, bạn chưa bị trừ Ngọc. Thử lại nhé", 3.5f);
                Back(ok);
            });
        }
    }
}
