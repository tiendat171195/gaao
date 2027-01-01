using System;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Economy
{
    /// <summary>Ví Ngọc Mắt Mèo (GDD G90, C# thuần). Ngọc chỉ vào ví bằng 2 đường: mua ở cửa hàng ứng dụng (<see cref="PaymentService"/>) hoặc được trả lại.</summary>
    public sealed class GemWallet : IGemWallet
    {
        public const string Name = "Ngọc Mắt Mèo", Short = "Ngọc";

        private const int Max = 999999;

        private readonly PetService _pets;
        private readonly EventBus _bus;
        private readonly ILog _log;

        public GemWallet(PetService pets, EventBus bus, ILog log = null)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _log = log ?? NullLog.Instance;
        }

        public int Gems => _pets.Gems?.Gems ?? 0;

        public bool CanAfford(int price) => price >= 0 && Gems >= price;

        /// <summary>App nối khi bản này có máy chủ: lúc này có dùng Ngọc được không. null = bản không có máy chủ, dùng lúc nào cũng được.</summary>
        public Func<bool> Connected { get; set; }

        public bool NeedsNetwork => Connected != null && !Connected();

        public bool TrySpend(int amount, string reason, Action grant = null, Action undo = null)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount), "Số Ngọc tiêu phải >= 0");
            if (_pets.Gems == null || !CanAfford(amount) || NeedsNetwork) return false;
            try
            {
                Change(-amount, reason, grant, true);
                return true;
            }
            catch (Exception e)   // máy đầy bộ nhớ...: ví đã trả về như cũ, món đã giao thì rút lại
            {
                undo?.Invoke();
                _log.Error("[PawAI] Chưa lưu được lần tiêu Ngọc (" + reason + "): " + e.Message);
                return false;
            }
        }

        public void Refund(int amount, string reason, Action takeBack = null)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            Change(amount, reason, takeBack);
        }

        /// <summary>Ngọc vừa mua (PaymentService): `ledger` ghi khóa giao dịch vào cùng lần lưu. Ném lỗi nếu chưa lưu được, ví giữ như cũ.</summary>
        internal void AddPaid(int amount, Action ledger) => Change(amount, "nạp", ledger);

        /// <summary>Đơn đã được cửa hàng hoàn tiền: thu lại phần Ngọc chưa tiêu, không để ví âm và không đụng món đã đổi. Trả số đã thu.</summary>
        internal int TakeRefunded(int amount, Action ledger)
        {
            int n = Math.Min(Gems, Math.Max(0, amount));
            Change(-n, "cửa hàng hoàn tiền", ledger);
            return n;
        }

        private void Change(int delta, string reason, Action also, bool spend = false)
        {
            GemData d = _pets.Gems;
            if (d == null) return;
            int was = d.Gems;
            long got = d.Got, spent = d.Spent;
            d.Gems = (int)Math.Max(0, Math.Min(Max, (long)d.Gems + delta));
            if (delta > 0) d.Got += delta;
            else d.Spent -= delta;
            if (spend) _pets.Book.GemOut -= delta;
            try
            {
                also?.Invoke();
                _pets.Save();
            }
            catch
            {
                d.Gems = was;
                d.Got = got;
                d.Spent = spent;
                if (spend) _pets.Book.GemOut += delta;
                throw;
            }
            _log.Info("[PawAI] Ngọc " + (delta > 0 ? "+" : "") + delta + " (" + reason + ") · còn " + d.Gems);
            if (delta != 0) _bus.Publish(new GemsChanged(d.Gems, delta, reason));
        }
    }
}
