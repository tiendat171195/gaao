using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using PawAI.Core;
using PawAI.Economy;
using PawAI.Online;

namespace PawAI.App
{
    /// <summary>
    /// Nhờ máy chủ riêng kiểm biên lai nạp tiền (GDD G90). Mỗi lần nối được máy chủ thì hỏi: máy chủ kiểm được cửa hàng nào, tài khoản này có những
    /// đơn nào đã trả tiền (để giao bù). Chưa có câu trả lời thì coi như chưa kiểm được: không mở nút trả tiền.
    /// </summary>
    public sealed class ServerReceiptChecker : IReceiptChecker
    {
        private readonly OnlineService _online;
        private readonly HashSet<string> _stores = new HashSet<string>();
        private string _tagFor, _tag;

        public ServerReceiptChecker(OnlineService online, EventBus bus)
        {
            _online = online ?? throw new ArgumentNullException(nameof(online));
            bus.Subscribe<OnlineChanged>(e =>
            {
                if (e.State == OnlineState.Online) Refresh();
                else _stores.Clear();
            });
        }

        /// <summary>Đã nối và biết mọi đơn của tài khoản: PaymentService giao bù + hỏi lại đơn đang chờ.</summary>
        public Action<List<KeyValuePair<string, string>>> Connected { get; set; }

        private void Refresh()
        {
            _online.Api.Purchases(r =>
            {
                _stores.Clear();
                if (!r.Ok || r.Value == null) return;   // máy chủ bản cũ chưa có phần nạp tiền
                foreach (string s in r.Value.Stores) _stores.Add(s);
                var items = new List<KeyValuePair<string, string>>();
                foreach (PurchaseItem i in r.Value.Items) items.Add(new KeyValuePair<string, string>(i.Key, i.ProductId));
                Connected?.Invoke(items);
            });
        }

        public bool Ready(string store) => _online.State == OnlineState.Online && !_online.RestartPending && _stores.Contains(store);

        /// <summary>UUID băm từ mã người chơi: Apple bắt buộc dạng UUID, Google cấm gửi thông tin cá nhân dạng đọc được.</summary>
        public string AccountTag
        {
            get
            {
                string id = _online.PlayerId;
                if (string.IsNullOrEmpty(id)) return null;
                if (_tagFor == id) return _tag;
                using (SHA256 sha = SHA256.Create())
                {
                    var b = new byte[16];
                    Array.Copy(sha.ComputeHash(Encoding.UTF8.GetBytes("pawai:" + id)), b, 16);
                    _tag = new Guid(b).ToString("D");
                }
                _tagFor = id;
                return _tag;
            }
        }

        public void Check(StorePurchase purchase, Action<ReceiptState, string> done)
        {
            if (_online.State != OnlineState.Online)
            {
                done(ReceiptState.Unknown, null);
                return;
            }
            _online.Api.CheckPurchase(new PurchaseRequest { Store = purchase.Store, ProductId = purchase.ProductId, Proof = purchase.Proof }, r =>
            {
                string state = r.Ok ? r.Value?.State : null;
                done(state == PurchaseStates.Valid ? ReceiptState.Valid : state == PurchaseStates.Invalid ? ReceiptState.Invalid : ReceiptState.Unknown, r.Value?.Key);
            });
        }
    }
}
