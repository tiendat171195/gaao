using System;
using System.Collections.Generic;
using System.Linq;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Economy;
using PawAI.Online;
using PawAI.Pet;

namespace PawAI.Server
{
    /// <summary>1 đơn Ngọc máy chủ đã kiểm với cửa hàng.</summary>
    public readonly struct PaidOrderRow
    {
        public readonly string Key;
        public readonly int Gems;
        public PaidOrderRow(string key, int gems) { Key = key; Gems = gems; }
    }

    /// <summary>Kết quả kiểm 1 lần gửi: sổ cái mới, phần máy phải sửa (null = khớp hết), các dòng ghi vào bảng audits.</summary>
    public sealed class AuditResult
    {
        public Ledger Next;
        public SaveFix Fix;
        public List<string> Facts = new List<string>();
    }

    /// <summary>
    /// Kiểm file lưu máy gửi lên bằng luật của game (GDD G105). Nguyên tắc: thà lọt gian lận nhỏ còn hơn phạt oan, nên trần nào cũng cao hơn người chơi
    /// chăm nhất, sai chỗ nào chỉ kéo chỗ đó về, không khóa ai. Hàm thuần: cùng đầu vào cùng kết quả, không đọc đồng hồ hay cơ sở dữ liệu.
    /// </summary>
    public sealed class Auditor
    {
        /// <summary>Ngày đầu tiên có thể có bé trong game này.</summary>
        private static readonly DateTime FirstPet = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

        /// <summary>File lưu có từ trước khi có sổ: của cải tối đa = lúc đầu + bấy nhiêu Coin mỗi ngày (người chơi thường thu ~55), xét tối đa bấy nhiêu ngày.</summary>
        public const int OpenPerDay = 250, OpenDays = 90;

        /// <summary>1 viên đá = 50 Ngọc hoặc 1.500 Coin: người đã nạp tiền có túi đáng giá hơn.</summary>
        private const int CoinPerGem = 30;

        /// <summary>Giờ lớn du di: đồng hồ máy chạy lệch vài giờ, múi giờ đặt tay sai.</summary>
        private const double GrowthSlack = 12.0;

        /// <summary>Điểm tập 1 ngày nhiều nhất (chỉ dùng kẹp chỉ số PvP).</summary>
        private const double TrainedPerDay = 90.0;

        /// <summary>Cửa thắng thấp hơn mức này (bé kém từ khoảng 2 giai đoạn) coi như không thể.</summary>
        private const float NoChance = 0.0005f;

        private const int PassPerDay = PassConfig.DailyCount * PassConfig.DailyPoints + PassConfig.AllDonePoints, PassPerWeek = PassConfig.WeeklyCount * PassConfig.WeeklyPoints;
        private const string PassDaily = "pass.day", PassWeekly = "pass.week", NewPets = "pets", Lost = "lost";

        private readonly GameConfig _cfg;
        private readonly Dictionary<string, int> _caps;

        public Auditor(GameConfig cfg)
        {
            _cfg = cfg;
            _caps = CoinLimits.PerDay(cfg);
        }

        // ------------------------------------------------------------------ mở sổ

        /// <summary>Nhận nguyên số máy đang có làm mốc (chế độ chỉ quan sát, bản Dev, người được Dat tin).</summary>
        public Ledger AsClaimed(GameSave g, DateTime now)
        {
            var n = new Ledger { Day = GameDay.Of(now), WinsFromMs = NetProto.ToMs(now) };
            Copy(n, g, now);
            n.Coins = Math.Max(0, g.Wallet?.Coins ?? _cfg.Economy.StartCoins);
            n.Gems = Math.Max(0, g.Gems?.Gems ?? 0);
            foreach (KeyValuePair<int, int> kv in BagOf(g)) n.Bag[kv.Key] = kv.Value;
            n.FreeMedicine = g.FreeMedicineGiven;
            foreach (PassSeason s in SeasonsOf(g)) n.Seasons.Add(new SeasonRow { Id = s.Id, Points = s.Points, Vip = s.Vip, Free = s.Free.ToList(), Paid = s.Paid.ToList() });
            foreach (string k in g.Purchases?.Keys ?? new List<string>()) n.Orders[k] = -1;
            foreach (RefundedOrder r in g.Purchases?.Refunded ?? new List<RefundedOrder>()) n.Orders[r.Key] = Math.Max(0, r.Taken);
            PetMarks m = PetMarks.Of(g, g.Pet);
            if (m != null) n.Pet = Track(g, m, now, 0);
            return n;
        }

        /// <summary>
        /// Lần đầu thấy người chơi này. Sổ ghi từ đồng Coin đầu tiên (người mới): mốc là ví của người mới rồi tính như thường. Sổ mở giữa chừng: nhận số đang có,
        /// chỉ bớt phần vượt mức không thể có.
        /// </summary>
        public AuditResult Open(GameSave g, IReadOnlyList<PaidOrderRow> orders, DateTime now, int wins)
        {
            TradeBook b = g.Book;
            if (b != null && !b.Old)
            {
                DateTime since = b.SinceUtc > now ? now : b.SinceUtc < FirstPet ? FirstPet : b.SinceUtc;
                var zero = new Ledger { AtMs = NetProto.ToMs(since), Day = GameDay.Of(since), Since = b.SinceUtc, Coins = _cfg.Economy.StartCoins };
                zero.Bag = Welcome();
                return Settle(zero, g, orders, now, wins, true);
            }

            var r = new AuditResult { Next = AsClaimed(g, now) };
            Ledger n = r.Next;
            var fix = new SaveFix();
            double days = Math.Max(0, Math.Min(OpenDays, (now - FirstPet).TotalDays));
            double max = _cfg.Economy.StartCoins + OpenPerDay * days + MarkCoins.Between(null, n.Pet?.Marks, _cfg).Values.Sum()
                       + orders.Sum(o => o.Gems) * (double)CoinPerGem;
            TrimWealth(n, max, fix, r.Facts);

            Dictionary<string, int> paid = Paid(orders);
            n.Orders = n.Orders.Where(k => paid.ContainsKey(k.Key)).ToDictionary(k => k.Key, k => k.Value);
            long gems = n.Orders.Where(k => k.Value < 0).Sum(k => (long)paid[k.Key]);
            if (n.Gems > gems)
            {
                r.Facts.Add("Ngọc " + n.Gems + ", đã mua " + gems);
                fix.Gems = (int)(gems - n.Gems);
                n.Gems = (int)gems;
            }
            int vips = n.Seasons.Count(s => s.Vip);
            if (vips > 0 && gems - n.Gems < (long)vips * PassConfig.VipGems) NoVip(n, fix, r.Facts, s => true);
            if (n.Pet != null)
            {
                // file lưu đời đầu có bé ở giai đoạn cao hơn giờ lớn (đổi nhịp lớn giữa chừng): ở đây chỉ xét theo tuổi
                double age = Math.Max(0, (now - n.Pet.Marks.BornUtc).TotalDays), hours = age * 24.0 + _cfg.Evolution.BonusGrowthCapHours * (age + 1) + 24.0;
                fix.PetId = n.Pet.Marks.Id;
                LimitGrowth(n.Pet, hours, StageFor(hours), n.Pet.Marks.UltimateStars, now, fix, r.Facts);
                n.Pet.OpenGrowth = n.Pet.Marks.Growth;
            }
            r.Fix = fix.Any ? fix : null;
            return r;
        }

        // ------------------------------------------------------------------ tính phần chênh

        /// <param name="wins">Số trận thắng 1vs1 máy chủ ghi được từ `was.WinsFromMs`.</param>
        public AuditResult Settle(Ledger was, GameSave g, IReadOnlyList<PaidOrderRow> orders, DateTime now, int wins, bool first = false)
        {
            var r = new AuditResult();
            var fix = new SaveFix();
            TradeBook b = g.Book ?? new TradeBook { Old = true };
            b.Fix();
            int today = Math.Max(was.Day, GameDay.Of(now)), days = today - was.Day;
            int weeks = Math.Max(0, (GameDay.WeekStart(today) - GameDay.WeekStart(was.Day)) / 7);
            var n = new Ledger
            {
                Day = today, WinsFromMs = was.WinsFromMs, PvpPaid = was.PvpPaid, FreeMedicine = was.FreeMedicine, Left = new Dictionary<string, double>(was.Left),
                Closed = was.Closed.ToList(), Orders = new Dictionary<string, int>(was.Orders), Bag = new Dictionary<int, int>(was.Bag),
            };
            Copy(n, g, now);

            // máy mở sổ khác (vừa quay lại từ bản game cũ không có sổ): không còn tính được từng dòng
            bool lost = was.Since != b.SinceUtc || Lower(was, b);

            // ---- bé: giờ lớn, giai đoạn, sao; rồi tới Coin thưởng 1 lần của các mốc mới
            foreach (KeyValuePair<string, int> cap in _caps) Refill(n, was, cap.Key, cap.Value, days * (double)cap.Value);
            Refill(n, was, PassDaily, PassPerDay, days * (double)PassPerDay);
            Refill(n, was, PassWeekly, PassPerWeek, weeks * (double)PassPerWeek);
            Refill(n, was, Lost, OpenPerDay, days * (double)OpenPerDay);
            Refill(n, was, NewPets, 3, days / 5.0);
            var once = new Dictionary<string, int>();
            Pets(was, n, g, now, first, fix, r.Facts, once);

            // ---- battle pass trước Coin và túi, vì quà của nó vào cả hai
            var passGoods = new Dictionary<int, int>();
            int gemsPaid = Gems(was, n, g, b, Paid(orders), fix, r.Facts, lost, out Dictionary<int, int> gemGoods, out HashSet<int> vip);
            int passCoins = Pass(was, n, g, today, days, vip, fix, r.Facts, passGoods);

            // ---- Coin thu vào, từng nguồn 1 trần
            long got = 0;
            foreach (BookLine l in lost ? new List<BookLine>() : b.In)
            {
                if (l?.K == null) continue;
                long d = Math.Max(0, l.Sum - Old(was.In, l.K));
                if (d == 0) continue;
                long ok = l.K == CoinReasons.Pass ? Math.Min(d, passCoins) : Allow(n, l.K, d, once, wins);
                if (ok < d) r.Facts.Add("Coin " + l.K + ": " + d + ", nhận " + ok);
                got += ok;
            }

            // ---- đồ trong túi
            long spent = lost ? 0 : Math.Max(0, b.Out - was.Out);
            var bought = new Dictionary<int, int>();
            double needed = 0;
            foreach (ShopGoodDef d in ShopCatalog.All)
            {
                int i = (int)d.Good;
                long Flow(GoodFlow how) => lost ? 0 : Math.Max(0, (TradeBook.Find(b.Goods, TradeBook.GoodKey(d.Good, how))?.Sum ?? 0) - Old(was.Goods, TradeBook.GoodKey(d.Good, how)));
                int have = Get(n.Bag, i), coin = d.GiftOnly ? 0 : (int)Math.Min(100000, Flow(GoodFlow.Coin)), free = 0;
                if ((d.Good == ShopGood.Medicine || d.Good == ShopGood.StrongMedicine) && !n.FreeMedicine && Flow(GoodFlow.Free) > 0)
                {
                    free = 1;
                    n.FreeMedicine = true;
                }
                int pass = (int)Math.Min(Flow(GoodFlow.Pass), Get(passGoods, i)), gem = (int)Math.Min(Flow(GoodFlow.Gem), Get(gemGoods, i));
                bought[i] = coin;
                needed += Math.Ceiling(coin / (double)Math.Max(1, d.Pack)) * d.Price;
                n.Bag[i] = have + coin + free + pass + gem;
            }
            if (!lost)
            {
                int any = Get(n.Bag, (int)ShopGood.StoneAny);
                foreach (ShopGood s in EvolutionRules.Forms.Select(ElementStones.Of))
                {
                    string key = TradeBook.GoodKey(s, GoodFlow.Swap);
                    int d = (int)Math.Min(any, Math.Max(0, (TradeBook.Find(b.Goods, key)?.Sum ?? 0) - Old(was.Goods, key)));
                    any -= d;
                    n.Bag[(int)s] = Get(n.Bag, (int)s) + d;
                }
                foreach (ShopGoodDef d in ShopCatalog.All)
                {
                    string key = TradeBook.GoodKey(d.Good, GoodFlow.Use);
                    long used = Math.Max(0, (TradeBook.Find(b.Goods, key)?.Sum ?? 0) - Old(was.Goods, key));
                    n.Bag[(int)d.Good] = (int)Math.Max(0, Get(n.Bag, (int)d.Good) - used);
                }
            }

            // ---- chốt Coin
            int claim = Math.Max(0, g.Wallet?.Coins ?? _cfg.Economy.StartCoins);
            Dictionary<int, int> claimBag = BagOf(g);
            if (lost)
            {
                // của cải bây giờ so với lần trước: nhiều hơn tối đa bằng mức 1 người chơi chăm thu được trong từng ấy ngày
                r.Facts.Add("Sổ của máy đã đổi, so bằng tổng của cải");
                n.Coins = claim;
                n.Bag = claimBag;
                double sure = was.Coins + Worth(was.Bag) + once.Values.Sum() + passCoins + Worth(passGoods) + Worth(gemGoods);
                TrimWealth(n, sure + Math.Max(0, n.Left[Lost] + OpenPerDay), fix, r.Facts);
                n.Left[Lost] -= Math.Max(0, n.Coins + Worth(n.Bag) - sure);
            }
            else
            {
                if (spent < needed * 0.5)   // thiếu hẳn nửa giá: túi bị thêm đồ. Lệch ít hơn là do 2 bên khác bảng giá
                {
                    r.Facts.Add("Đồ mua đáng " + needed + " Coin, sổ ghi chi " + spent);
                    spent = (long)needed;
                }
                long coins = was.Coins + got - spent;
                if (coins < 0) TakeBack(n, bought, -coins, r.Facts);   // món đã dùng hết thì thôi, không ghi nợ
                n.Coins = (int)Math.Max(0, Math.Min(_cfg.Economy.MaxCoins, coins));
                if (claim > n.Coins)
                {
                    fix.Coins = n.Coins - claim;
                    if (r.Facts.Count == 0) r.Facts.Add("Ví " + claim + " Coin, sổ tính ra " + n.Coins);
                }
                else n.Coins = claim;
                foreach (ShopGoodDef d in ShopCatalog.All)
                {
                    int i = (int)d.Good, have = Get(claimBag, i), ok = Get(n.Bag, i);
                    if (have > ok)
                    {
                        (fix.Goods ?? (fix.Goods = new List<GoodFix>())).Add(new GoodFix { Good = i, Delta = ok - have });
                        r.Facts.Add(d.Name + " " + have + ", nhận " + ok);
                    }
                    else n.Bag[i] = have;
                }
            }

            // ---- Ngọc: máy chủ tính được đúng từng viên nên lệch chiều nào cũng sửa
            int gemClaim = Math.Max(0, g.Gems?.Gems ?? 0);
            n.Gems = gemsPaid;
            if (gemClaim != n.Gems)
            {
                r.Facts.Add("Ngọc " + gemClaim + ", đúng là " + n.Gems);
                fix.Gems = n.Gems - gemClaim;
            }
            r.Next = n;
            r.Fix = fix.Any ? fix : null;
            return r;
        }

        // ------------------------------------------------------------------ từng phần

        private long Allow(Ledger n, string source, long claimed, Dictionary<string, int> once, int wins)
        {
            long exact = Get(once, source);
            bool known = _caps.TryGetValue(source, out int cap);
            if (!known)
            {
                if (once.ContainsKey(source) || Exact.Contains(source)) return Math.Min(claimed, exact);
                source = CoinReasons.Other;
                cap = _caps[source];
            }
            long room = (long)Math.Max(0, n.Left[source] + cap);   // ứng trước 1 ngày: đồng hồ 2 bên lệch nhau quanh 6 giờ sáng
            if (source == CoinReasons.Pvp) room = Math.Min(room, Math.Max(0, wins * (long)_cfg.Economy.PvpWinCoins - n.PvpPaid));
            long fromCap = Math.Min(Math.Max(0, claimed - exact), room);
            n.Left[source] -= fromCap;
            if (source == CoinReasons.Pvp) n.PvpPaid += fromCap;
            return Math.Min(claimed, exact) + fromCap;
        }

        private static readonly HashSet<string> Exact = new HashSet<string>
        {
            CoinReasons.Bond, CoinReasons.Birthday, CoinReasons.Evolve, CoinReasons.Star, CoinReasons.Monsters, CoinReasons.Tower,
        };

        private static void Refill(Ledger n, Ledger was, string key, double cap, double add) =>
            n.Left[key] = Math.Min(was.Left.TryGetValue(key, out double left) ? left : cap, cap) + add;

        private void Pets(Ledger was, Ledger n, GameSave g, DateTime now, bool first, SaveFix fix, List<string> facts, Dictionary<string, int> once)
        {
            void Earn(PetMarks a, PetMarks b)
            {
                foreach (KeyValuePair<string, int> kv in MarkCoins.Between(a, b, _cfg)) once[kv.Key] = Get(once, kv.Key) + kv.Value;
            }
            bool NewPet()
            {
                if (n.Left[NewPets] < 0) return false;
                n.Left[NewPets]--;
                return true;
            }
            DateTime born = NetProto.FromMs(was.AtMs).AddDays(-3);   // bé chưa từng thấy thì phải nở sau lần gửi trước (du di đồng hồ máy chạy chậm)
            PetRow old = was.Pet;
            foreach (PetMarks m in g.Gone ?? new List<PetMarks>())
            {
                if (m?.Id == null || n.Closed.Contains(m.Id) || m.Id == g.Pet?.Id) continue;
                bool tracked = old != null && old.Marks.Id == m.Id;
                PetRow row = tracked ? Same(old, m, old.Trained, old.Tonic) : new PetRow { Marks = Clean(m, null, born), OpenMs = was.AtMs, Grace = first ? 24 : 0 };
                if (tracked || NewPet())
                {
                    LimitGrowth(row, Bound(row, now), tracked ? old.Marks.Stage : EvolutionStage.Baby, tracked ? old.Marks.UltimateStars : 0, now, null, facts);
                    LimitStars(row.Marks, tracked ? old.Marks : null, null, facts);
                    Earn(tracked ? old.Marks : null, row.Marks);
                }
                else facts.Add("Quá nhiều bé mới trong thời gian ngắn");
                n.Closed.Add(m.Id);
            }
            PetMarks cur = PetMarks.Of(g, g.Pet);
            if (old != null && old.Marks.Id != cur?.Id && !n.Closed.Contains(old.Marks.Id)) n.Closed.Add(old.Marks.Id);
            if (n.Closed.Count > 60) n.Closed.RemoveRange(0, n.Closed.Count - 60);
            if (cur?.Id == null) return;
            fix.PetId = cur.Id;
            float trained = g.Pet.Growth?.Training?.Trained ?? 0f;
            int tonic = Math.Max(0, Math.Min(_cfg.Stats.TonicMax, g.Pet.Growth?.Tonic ?? 0));
            if (float.IsNaN(trained)) trained = 0f;
            bool same = old != null && old.Marks.Id == cur.Id;
            PetRow p = same ? Same(old, cur, trained, tonic)
                            : new PetRow { Marks = Clean(cur, null, born), OpenMs = was.AtMs, Grace = first ? 24 : 0, Trained = trained, Tonic = tonic };
            LimitGrowth(p, Bound(p, now), same ? old.Marks.Stage : EvolutionStage.Baby, same ? old.Marks.UltimateStars : 0, now, fix, facts);
            LimitStars(p.Marks, same ? old.Marks : null, fix, facts);
            p.Trained = Math.Min(p.Trained, p.OpenTrained + TrainedPerDay * ((now - NetProto.FromMs(p.OpenMs)).TotalDays + 1.5));
            if (same || NewPet()) Earn(same ? old.Marks : null, p.Marks);
            else facts.Add("Quá nhiều bé mới trong thời gian ngắn");
            n.Pet = p;
        }

        /// <summary>Giờ lớn nhiều nhất bé có thể có lúc này, theo giờ thật của máy chủ.</summary>
        private double Bound(PetRow p, DateTime now)
        {
            DateTime open = NetProto.FromMs(p.OpenMs);
            int days = Math.Max(0, GameDay.Of(now) - GameDay.Of(open));
            return p.OpenGrowth + Math.Max(0, (now - open).TotalHours) + _cfg.Evolution.BonusGrowthCapHours * (days + 1) + GrowthSlack + p.Grace;
        }

        private static PetRow Same(PetRow old, PetMarks m, double trained, int tonic) => new PetRow
        {
            Marks = Clean(m, old.Marks, FirstPet), OpenMs = old.OpenMs, OpenGrowth = old.OpenGrowth, OpenTrained = old.OpenTrained, Grace = old.Grace, Trained = trained, Tonic = tonic,
        };

        /// <summary>Bản chép đã kẹp về khoảng hợp lệ. Ngày sinh không đổi được sau lần đầu.</summary>
        private static PetMarks Clean(PetMarks m, PetMarks old, DateTime earliest)
        {
            List<int> L(List<int> l, int max, int top) => (l ?? new List<int>()).Take(max).Select(x => Math.Max(0, Math.Min(top, x))).ToList();
            return new PetMarks
            {
                Id = m.Id.Length > 64 ? m.Id.Substring(0, 64) : m.Id, BornUtc = old?.BornUtc ?? Later(m.BornUtc, earliest),
                Stage = (EvolutionStage)Math.Max(0, Math.Min((int)EvolutionStage.Ultimate, (int)m.Stage)),
                Form = (AdultForm)Math.Max(0, Math.Min((int)AdultForm.Shadow, (int)m.Form)),
                Growth = double.IsNaN(m.Growth) ? 0 : Math.Max(0, m.Growth), UltimateStars = Math.Max(0, m.UltimateStars), Bond = Math.Max(0, m.Bond),
                BirthdayDays = Math.Max(0, m.BirthdayDays), Hunt = L(m.Hunt, SkillBook.StagesPerMap * HuntMaps.Count, 3), Monsters = L(m.Monsters, 40, 9),
                Tower = L(m.Tower, TowerConfig.Floors, 3), Trials = L(m.Trials, TowerConfig.Floors, 1), Chests = L(m.Chests, 10, 3),
            };
        }

        private void LimitGrowth(PetRow p, double max, EvolutionStage least, int leastStars, DateTime now, SaveFix fix, List<string> facts)
        {
            PetMarks m = p.Marks;
            EvolutionConfig c = _cfg.Evolution;
            if (m.Growth > max)
            {
                facts.Add("Giờ lớn " + m.Growth.ToString("0") + ", nhiều nhất " + max.ToString("0"));
                if (fix != null) fix.DropHours = m.Growth - max;
                m.Growth = max;
            }
            EvolutionStage stage = StageFor(m.Growth);
            if (stage < least) stage = least;
            if (m.Stage > stage)
            {
                facts.Add("Giai đoạn " + m.Stage + " mà mới " + m.Growth.ToString("0") + " giờ lớn");
                if (fix != null) fix.MaxStage = (int)stage;
                m.Stage = stage;
                if (stage < EvolutionStage.Adult) m.Form = AdultForm.None;
            }
            int stars = m.Stage < EvolutionStage.Ultimate ? 0 : (int)Math.Max(0, Math.Floor((m.Growth - EvolutionRules.HoursFor(EvolutionStage.Ultimate, c) + 0.1) / c.UltimateStarHours));
            m.UltimateStars = Math.Min(m.UltimateStars, Math.Max(stars, leastStars));
            m.BirthdayDays = Math.Min(m.BirthdayDays, (int)Math.Ceiling(Math.Max(0, (now - m.BornUtc).TotalDays) + 1));
        }

        private EvolutionStage StageFor(double hours)
        {
            var stage = EvolutionStage.Baby;
            while (stage < EvolutionStage.Ultimate && hours >= EvolutionRules.HoursFor(stage + 1, _cfg.Evolution) - 0.1) stage++;
            return stage;
        }

        /// <summary>Sao mới (so với `old`) phải đi theo thứ tự và vừa tầm của bé. Sao không thể có thì bỏ, Coin của nó không tính.</summary>
        private void LimitStars(PetMarks m, PetMarks old, SaveFix fix, List<string> facts)
        {
            float top = EvolutionRules.Forms.Max(f => StatsRules.Compute(m.Stage, f, 1f, _cfg.Stats, _cfg.Stats.TonicMax, _cfg.Stats.TrainingFull).Power);   // mạnh nhất bé có thể tới
            int cut = 0;
            for (int i = 0; i < m.Tower.Count; i++)
            {
                int had = MarkCoins.StarAt(old?.Tower, i);
                if (m.Tower[i] <= had) continue;
                float ratio = top / StatsRules.Normal(TowerBook.Get(i + 1).Stage, AdultForm.None, _cfg.Stats).Power;
                if (had > 0 || (i == 0 || m.Tower[i - 1] > 0) && TowerOdds.Chance(i + 1, ratio) >= NoChance) continue;
                m.Tower[i] = had;
                cut++;
                if (fix != null) (fix.Tower ?? (fix.Tower = new List<StarFix>())).Add(new StarFix { At = i, Stars = had });
            }
            for (int i = 0; i < m.Hunt.Count; i++)
            {
                int had = MarkCoins.StarAt(old?.Hunt, i);
                if (m.Hunt[i] <= had) continue;
                bool element = i >= (SkillBook.ElementMap - 1) * SkillBook.StagesPerMap;
                if (had > 0 || (i == 0 || m.Hunt[i - 1] > 0) && (!element || m.Stage >= EvolutionStage.Adult)) continue;
                m.Hunt[i] = had;
                cut++;
                if (fix != null) (fix.Hunt ?? (fix.Hunt = new List<StarFix>())).Add(new StarFix { At = i, Stars = had });
            }
            if (cut > 0) facts.Add(cut + " màn / tầng có sao không thể có");
        }

        /// <summary>Số Ngọc đúng = đã có + đơn mới máy chủ kiểm được - món đã đổi. Món đổi mà không đủ Ngọc thì không công nhận.</summary>
        private static int Gems(Ledger was, Ledger n, GameSave g, TradeBook b, Dictionary<string, int> paid, SaveFix fix, List<string> facts, bool lost,
                                out Dictionary<int, int> goods, out HashSet<int> vip)
        {
            goods = new Dictionary<int, int>();
            vip = new HashSet<int>();
            long left = was.Gems;
            bool fresh = false;
            var refunded = new List<RefundedOrder>();
            foreach (RefundedOrder r in g.Purchases?.Refunded ?? new List<RefundedOrder>())
                if (r?.Key != null) refunded.Add(r);
            foreach (string key in g.Purchases?.Keys ?? new List<string>())
            {
                if (key == null || n.Orders.ContainsKey(key)) continue;
                if (!paid.TryGetValue(key, out int gems))
                {
                    facts.Add("Đơn Ngọc không có trên máy chủ");
                    continue;
                }
                left += gems;
                n.Orders[key] = -1;
                fresh = true;
            }
            long claimed = 0;
            foreach (BookLine l in b.GemFor)
            {
                if (l?.K == null) continue;
                int times = Math.Min(1000, l.N - (was.Since == b.SinceUtc && was.GemFor.TryGetValue(l.K, out int k) ? k : 0));
                int at = l.K.IndexOf(':');
                if (times <= 0 || at < 0 || !int.TryParse(l.K.Substring(at + 1), out int id)) continue;
                bool season = l.K == TradeBook.GemVip(id);
                ShopGoodDef d = !season && l.K == TradeBook.GemGood((ShopGood)id) && ShopCatalog.Sells((ShopGood)id) ? ShopCatalog.Of((ShopGood)id) : null;
                int price = season ? PassConfig.VipGems : d?.GemPrice ?? 0;
                if (price <= 0) continue;
                claimed += (long)price * times;
                for (int i = 0; i < times; i++)
                {
                    if (left < price)
                    {
                        facts.Add("Đổi " + l.K + " mà không đủ Ngọc");
                        break;
                    }
                    left -= price;
                    if (season) vip.Add(id);
                    else goods[id] = Get(goods, id) + d.Pack;
                }
            }
            if (!lost) left = Math.Max(0, left - Math.Max(0, b.GemOut - was.GemOut - claimed));   // tiêu vào thứ máy chủ chưa biết tên
            foreach (RefundedOrder r in refunded)   // máy thu lại Ngọc của đơn hoàn tiền (PaymentService.SettleRefund): ghi theo
            {
                if (!n.Orders.TryGetValue(r.Key, out int state) || state >= 0) continue;
                int take = (int)Math.Min(left, StoreGems(paid, r.Key));
                if (fresh) take = Math.Min(take, Math.Max(0, r.Taken));   // có đơn mới xen vào giữa: theo số máy đã thu
                left -= take;
                n.Orders[r.Key] = take;
            }
            foreach (string key in n.Orders.Where(k => k.Value >= 0 && !refunded.Exists(x => x.Key == k.Key)).Select(k => k.Key).ToList())   // cửa hàng hủy hoàn tiền
            {
                if (!paid.ContainsKey(key)) continue;
                left += n.Orders[key];
                n.Orders[key] = -1;
            }
            return (int)Math.Min(GemMax, Math.Max(0, left));
        }

        private const int GemMax = 999999;

        private static int StoreGems(Dictionary<string, int> paid, string key) => paid.TryGetValue(key, out int g) ? g : 0;

        private static int Pass(Ledger was, Ledger n, GameSave g, int today, int days, HashSet<int> vip, SaveFix fix, List<string> facts, Dictionary<int, int> goods)
        {
            int coins = 0, season = PassConfig.SeasonOf(today);
            foreach (PassSeason s in SeasonsOf(g))
            {
                SeasonRow old = was.Seasons.Find(x => x.Id == s.Id) ?? new SeasonRow { Id = s.Id };
                var row = new SeasonRow { Id = s.Id, Vip = s.Vip && (old.Vip || vip.Contains(s.Id)), Points = Math.Min(s.Points, old.Points) };
                SeasonFix f = null;
                SeasonFix Need() => f ?? (f = new SeasonFix { Id = s.Id });
                int more = s.Id > season + 1 ? 0 : Math.Max(0, s.Points - old.Points), ok = 0;
                foreach (string key in new[] { PassDaily, PassWeekly })
                {
                    int part = (int)Math.Min(more - ok, Math.Max(0, n.Left[key] + (key == PassDaily ? PassPerDay : PassPerWeek)));
                    n.Left[key] -= part;
                    ok += part;
                }
                row.Points += ok;
                if (s.Points > row.Points)
                {
                    Need().Points = s.Points - row.Points;
                    facts.Add("Battle pass mùa " + s.Id + ": " + s.Points + " điểm, nhận " + row.Points);
                }
                if (s.Vip && !row.Vip)
                {
                    Need().NoVip = true;
                    facts.Add("VIP mùa " + s.Id + " chưa mua");
                }
                for (int v = 0; v < 2; v++)
                {
                    List<int> had = v == 1 ? old.Paid : old.Free, keep = v == 1 ? row.Paid : row.Free;
                    foreach (int level in (v == 1 ? s.Paid : s.Free).Distinct())
                    {
                        if (had.Contains(level))
                        {
                            keep.Add(level);
                            continue;
                        }
                        PassReward prize = PassConfig.Reward(level, v == 1);
                        if (!prize.Any || level > PassConfig.LevelOf(row.Points) || v == 1 && !row.Vip)
                        {
                            List<int> drop = v == 1 ? Need().Paid ?? (f.Paid = new List<int>()) : Need().Free ?? (f.Free = new List<int>());
                            drop.Add(level);
                            continue;
                        }
                        keep.Add(level);
                        if (prize.IsCoin) coins += prize.Coins;
                        else goods[(int)prize.Good] = Get(goods, (int)prize.Good) + prize.Count;
                    }
                }
                if (f != null) (fix.Seasons ?? (fix.Seasons = new List<SeasonFix>())).Add(f);
                n.Seasons.Add(row);
            }
            if (days > 150)   // xa mạng quá lâu: game đã bỏ bớt mùa cũ khỏi file, không còn gì để đối chiếu quà của mùa đó
            {
                coins += 1000;
                foreach (ShopGoodDef d in ShopCatalog.All)
                    if (d.Shelf != ShopShelf.Stone) goods[(int)d.Good] = Get(goods, (int)d.Good) + 30;
            }
            return coins;
        }

        private static void NoVip(Ledger n, SaveFix fix, List<string> facts, Func<SeasonRow, bool> which)
        {
            foreach (SeasonRow s in n.Seasons.Where(x => x.Vip && which(x)))
            {
                s.Vip = false;
                facts.Add("VIP mùa " + s.Id + " chưa mua");
                (fix.Seasons ?? (fix.Seasons = new List<SeasonFix>())).Add(new SeasonFix { Id = s.Id, NoVip = true });
            }
        }

        // ------------------------------------------------------------------ của cải

        private static double Worth(Dictionary<int, int> bag) => bag.Sum(x => ShopCatalog.Sells((ShopGood)x.Key) ? x.Value * (double)ShopCatalog.Of((ShopGood)x.Key).UnitPrice : 0);

        /// <summary>Bớt Coin trước, chưa đủ thì bớt đồ từ món đắt nhất, tới khi tổng của cải còn `max`.</summary>
        private static void TrimWealth(Ledger n, double max, SaveFix fix, List<string> facts)
        {
            double over = n.Coins + Worth(n.Bag) - max;
            if (over < 1) return;
            facts.Add("Của cải đáng " + (n.Coins + Worth(n.Bag)).ToString("0") + " Coin, nhiều nhất " + max.ToString("0"));
            int coins = (int)Math.Min(n.Coins, Math.Ceiling(over));
            fix.Coins -= coins;
            n.Coins -= coins;
            over -= coins;
            foreach (ShopGoodDef d in ShopCatalog.All.OrderByDescending(x => x.UnitPrice))
            {
                int i = (int)d.Good, have = Get(n.Bag, i);
                if (over < 1 || have <= 0) continue;
                int drop = (int)Math.Min(have, Math.Ceiling(over / Math.Max(0.1, d.UnitPrice)));
                over -= drop * (double)d.UnitPrice;
                n.Bag[i] = have - drop;
                (fix.Goods ?? (fix.Goods = new List<GoodFix>())).Add(new GoodFix { Good = i, Delta = -drop });
            }
        }

        /// <summary>Chi nhiều hơn số Coin thật có: lấy lại món vừa mua, đắt trước.</summary>
        private static void TakeBack(Ledger n, Dictionary<int, int> bought, long debt, List<string> facts)
        {
            facts.Add("Tiêu quá " + debt + " Coin so với số được công nhận");
            double left = debt;
            foreach (ShopGoodDef d in ShopCatalog.All.OrderByDescending(x => x.UnitPrice))
            {
                int i = (int)d.Good, can = Math.Min(Get(bought, i), Get(n.Bag, i));
                if (left < 1 || can <= 0) continue;
                int drop = (int)Math.Min(can, Math.Ceiling(left / Math.Max(0.1, d.UnitPrice)));
                left -= drop * (double)d.UnitPrice;
                n.Bag[i] -= drop;
            }
        }

        // ------------------------------------------------------------------ đọc file lưu

        private static void Copy(Ledger n, GameSave g, DateTime now)
        {
            n.AtMs = NetProto.ToMs(now);
            TradeBook b = g.Book;
            if (b == null) return;
            b.Fix();
            n.Since = b.SinceUtc;
            foreach (BookLine l in b.In) if (l?.K != null && n.In.Count < 60) n.In[l.K] = l.Sum;
            foreach (BookLine l in b.Goods) if (l?.K != null && n.Goods.Count < 400) n.Goods[l.K] = l.Sum;
            foreach (BookLine l in b.GemFor) if (l?.K != null && n.GemFor.Count < 200) n.GemFor[l.K] = l.N;
            n.Out = b.Out;
            n.GemOut = b.GemOut;
        }

        /// <summary>Số cộng dồn đi lùi: không phải sổ cũ nữa.</summary>
        private static bool Lower(Ledger was, TradeBook b) =>
            b.Out < was.Out || b.GemOut < was.GemOut || was.In.Any(k => (TradeBook.Find(b.In, k.Key)?.Sum ?? 0) < k.Value) ||
            was.Goods.Any(k => (TradeBook.Find(b.Goods, k.Key)?.Sum ?? 0) < k.Value) || was.GemFor.Any(k => (TradeBook.Find(b.GemFor, k.Key)?.N ?? 0) < k.Value);

        private PetRow Track(GameSave g, PetMarks m, DateTime now, double grace)
        {
            float trained = g.Pet.Growth?.Training?.Trained ?? 0f;
            if (float.IsNaN(trained)) trained = 0f;
            PetMarks c = Clean(m, null, FirstPet);
            return new PetRow
            {
                Marks = c, OpenMs = NetProto.ToMs(now), OpenGrowth = c.Growth, OpenTrained = trained, Trained = trained, Grace = grace,
                Tonic = Math.Max(0, Math.Min(_cfg.Stats.TonicMax, g.Pet.Growth?.Tonic ?? 0)),
            };
        }

        /// <summary>Ví và túi chỉ được tạo lúc dùng lần đầu: chưa có trong file = vẫn còn nguyên số của người mới.</summary>
        private Dictionary<int, int> BagOf(GameSave g)
        {
            if (g.Bag == null) return Welcome();
            var d = new Dictionary<int, int>();
            List<int> c = g.Bag.Counts;
            foreach (ShopGoodDef x in ShopCatalog.All)
                if (c != null && (int)x.Good < c.Count) d[(int)x.Good] = Math.Max(0, c[(int)x.Good]);
            return d;
        }

        private Dictionary<int, int> Welcome()
        {
            var d = new Dictionary<int, int>();
            int[] bag = _cfg.Economy.WelcomeBag;
            for (int i = 0; i + 1 < bag.Length; i += 2) d[bag[i]] = bag[i + 1];
            return d;
        }

        private static IEnumerable<PassSeason> SeasonsOf(GameSave g)
        {
            var seen = new HashSet<int>();
            foreach (PassSeason s in g.Pass?.Seasons ?? new List<PassSeason>())
            {
                if (s == null || !seen.Add(s.Id) || seen.Count > 12) continue;
                s.Free = s.Free ?? new List<int>();
                s.Paid = s.Paid ?? new List<int>();
                yield return s;
            }
        }

        private static Dictionary<string, int> Paid(IReadOnlyList<PaidOrderRow> orders)
        {
            var d = new Dictionary<string, int>();
            foreach (PaidOrderRow o in orders) d[o.Key] = o.Gems;
            return d;
        }

        private static DateTime Later(DateTime a, DateTime b) => a > b ? a : b;
        private static long Old(Dictionary<string, long> d, string k) => d.TryGetValue(k, out long v) ? v : 0;
        private static int Get<T>(Dictionary<T, int> d, T k) => d.TryGetValue(k, out int v) ? v : 0;
    }
}
