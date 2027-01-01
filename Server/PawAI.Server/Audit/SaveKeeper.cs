using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Extensions.Logging;
using PawAI.Core;
using PawAI.Online;
using PawAI.Pet;

namespace PawAI.Server
{
    public enum VerifyMode { Enforce = 0, Observe = 1, Off = 2 }

    /// <summary>Nhận file game máy gửi lên: đọc, kiểm, cất, trả phần phải sửa.</summary>
    public sealed class SaveKeeper
    {
        private readonly GameStore _store;
        private readonly ServerOptions _opt;
        private readonly Auditor _auditor;
        private readonly ILogger<SaveKeeper> _log;
        private readonly NewtonsoftSerializer _json = new NewtonsoftSerializer();   // đúng bộ đọc file lưu của game
        private DateTime _swept;

        public SaveKeeper(GameStore store, ServerOptions opt, GameConfig cfg, ILogger<SaveKeeper> log)
        {
            _store = store;
            _opt = opt;
            _auditor = new Auditor(cfg);
            _log = log;
        }

        public PutResult Put(string playerId, SavePut put, DateTime now, out SaveReply reply)
        {
            if (put.Id != null && put.Id.Length > 64) put.Id = put.Id.Substring(0, 64);
            bool checks = put.Id != null && _opt.Verify != VerifyMode.Off;
            bool free = _opt.Verify == VerifyMode.Observe || put.Dev && _opt.AllowDev;
            var orders = new List<PaidOrderRow>();
            if (checks)
                foreach (PurchaseItem p in _store.PurchasesOf(playerId))
                    orders.Add(new PaidOrderRow(p.Key, StoreProducts.Of(p.ProductId)?.Gems ?? 0));
            PutResult r = _store.PutSave(playerId, put, now, !checks ? null : (Func<string, Func<long, int>, AuditResult>)((was, wins) => Check(playerId, was, put.Data, orders, now, wins, free)),
                                         out long revision, out AuditResult a);
            reply = new SaveReply { Revision = revision, UpdatedUtcMs = NetProto.ToMs(now), Id = put.Id, Checked = a?.Next != null, Fix = a?.Fix };
            if (r == PutResult.Ok && a?.Fix != null) _log.LogInformation("Chỉnh dữ liệu của {Id}: {Facts}", playerId, string.Join(" · ", a.Facts));
            if ((now - _swept).TotalHours > 12)
            {
                _swept = now;
                _store.SweepAudits(now);
            }
            return r;
        }

        private AuditResult Check(string playerId, string was, string data, List<PaidOrderRow> orders, DateTime now, Func<long, int> wins, bool free)
        {
            try
            {
                var g = _json.Deserialize<GameSave>(data);
                if (was == GameStore.Trust) return new AuditResult { Next = _auditor.AsClaimed(g, now), Facts = { "Nhận nguyên số của máy (được tin)" } };
                Ledger l = Ledger.Read(was);
                AuditResult a = l == null ? _auditor.Open(g, orders, now, wins(0)) : _auditor.Settle(l, g, orders, now, wins(l.WinsFromMs));
                if (!free) return a;
                return new AuditResult { Next = _auditor.AsClaimed(g, now), Facts = a.Facts };
            }
            catch (Exception e)   // không đọc được thì vẫn cất: thà không kiểm còn hơn người chơi mất bản lưu
            {
                _log.LogError(e, "Không kiểm được dữ liệu của {Id}", playerId);
                return new AuditResult { Facts = { "Không kiểm được: " + e.GetType().Name } };
            }
        }
    }

    /// <summary>Lệnh xem / xử lý của Dat: "audit", "audit &lt;mã người chơi&gt;", "audit trust &lt;mã người chơi&gt;" (README mục 8).</summary>
    public static class AuditTool
    {
        public static int Run(string[] args, string dbPath, TextWriter w)
        {
            if (!File.Exists(dbPath))
            {
                w.WriteLine("Chưa có file dữ liệu: " + dbPath);
                return 1;
            }
            var store = new GameStore(dbPath, GameConfig.CreateDefault().Rank);
            if (args.Length == 3 && args[1] == "trust")
            {
                bool ok = store.TrustNext(args[2], DateTime.UtcNow);
                w.WriteLine(ok ? "Lần gửi sau của " + args[2] + " được nhận nguyên số máy đang có." : "Không có người chơi " + args[2]);
                return ok ? 0 : 1;
            }
            if (args.Length > 2)
            {
                w.WriteLine("audit                      20 lần chỉnh gần nhất\naudit <mã người chơi>      của 1 người + số đã công nhận\naudit trust <mã người chơi>  lần gửi sau nhận nguyên số máy đang có");
                return 1;
            }
            string id = args.Length == 2 ? args[1] : null;
            foreach (AuditRow r in store.Audits(id, id == null ? 20 : 60))
                w.WriteLine(NetProto.FromMs(r.AtMs).ToString("yyyy-MM-dd HH:mm") + " UTC  " + r.PlayerId + "  " + (r.Fixed ? "[đã chỉnh] " : "") + r.Fact);
            Ledger l = id == null ? null : store.GetLedger(id);
            if (l != null)
                w.WriteLine("Đang công nhận: " + l.Coins + " Coin, " + l.Gems + " Ngọc" + (l.Pet == null ? "" : ", bé " + l.Pet.Marks.Stage + " " + l.Pet.Marks.Growth.ToString("0") + " giờ lớn"));
            return 0;
        }
    }
}
