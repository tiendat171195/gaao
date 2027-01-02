using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Online
{
    /// <summary>1 người hàng xóm đang làm gì trong game.</summary>
    public enum TownDoing { Away = 0, Garden = 1, Park = 2, Hunt = 3, Arena = 4, Tower = 5, Walk = 6 }

    /// <summary>Giọng nhắn tin.</summary>
    public enum TownVoice { Warm = 0, Lively = 1, Short = 2, Joker = 3, Gentle = 4 }

    /// <summary>Nếp vào game: dậy sớm, dân văn phòng, đi học, cú đêm, bận con nhỏ.</summary>
    public enum TownRhythm { Early = 0, Office = 1, School = 2, Night = 3, Parent = 4 }

    /// <summary>Nếp sống của 1 người: đủ để biết giờ nào họ vào game, bé lớn tới đâu, Elo bao nhiêu. Không có DNA nên tính cả xóm rất nhẹ.</summary>
    public sealed class TownLife
    {
        public int Id;
        public TownVoice Voice;
        public TownRhythm Rhythm;

        /// <summary>Chăm vào game 0..1, giỏi đánh -1..1, bắt chuyện 0..1.</summary>
        public float Keen, Talent, Social;

        /// <summary>Bé lớn chậm hơn nhịp chuẩn bấy nhiêu lần (người ít chăm thì chậm), Ultimate còn chậm thêm.</summary>
        public float Slow, UltimateSlow;

        /// <summary>Bắt đầu chơi vào ngày thứ mấy của xóm.</summary>
        public double Joined;

        /// <summary>Hay làm gì khi vào game (số = TownDoing).</summary>
        internal readonly float[] Likes = new float[7];
        internal float Wave;
    }

    /// <summary>1 người hàng xóm: tên, bé, lối đánh. Cùng số hiệu thì máy nào, lúc nào cũng ra đúng người đó.</summary>
    public sealed class TownPerson
    {
        public int Id;
        public string Name, PetName;
        public PetDna Dna;
        public string DnaCode;
        public AccessoryKind Accessory;
        public AdultForm Lean;
        public TownLife Life;
    }

    /// <summary>1 người lúc này: có đang vào game không, làm gì, tới mấy giờ.</summary>
    public struct TownNow
    {
        public TownDoing Doing;

        /// <summary>Đang chơi: làm việc này từ / tới lúc nào. Đang vắng: lần chơi gần nhất xong lúc nào / lần tới vào lúc nào (gần đúng).</summary>
        public DateTime FromUtc, UntilUtc;
        public bool Online => Doing != TownDoing.Away;
    }

    /// <summary>
    /// Xóm người chơi ảo (GDD G114, C# thuần): <see cref="Size"/> người, mỗi người 1 bé và 1 nếp vào game riêng. Mọi thứ tính ra từ số hiệu + giờ thật nên không phải
    /// lưu gì, và bạn bè, công viên, 1vs1, máy chủ đều gặp đúng cùng 1 người đang làm đúng việc đó.
    ///  * Bé của họ lớn theo giờ thật như bé người chơi; người cũ nghỉ chơi, người mới vào (bé từ Baby), nên xóm lúc nào cũng đủ mọi giai đoạn.
    ///  * Giờ giấc theo giờ Việt Nam. Ai cũng có giờ ngủ, ngày nghỉ.
    ///  * Họ là nhân vật của game, không phải người thật: hồ sơ luôn ghi "hàng xóm" (<see cref="Tag"/>), không tính vào số người đang online, không khoe mua sắm.
    /// </summary>
    public static class Town
    {
        /// <summary>Chữ ghi ở hồ sơ, thẻ công viên, màn tìm trận.</summary>
        public const string Tag = "hàng xóm";

        public const int Size = 1200;

        /// <summary>0 giờ ngày 1/12/2026 ở Việt Nam.</summary>
        private static readonly DateTime Zero = new DateTime(2026, 11, 30, 17, 0, 0, DateTimeKind.Utc);

        private const int MaxSessions = 7;
        private static readonly ConcurrentDictionary<int, TownPerson> People = new ConcurrentDictionary<int, TownPerson>();
        private static readonly ConcurrentDictionary<int, TownLife> Lives = new ConcurrentDictionary<int, TownLife>();

        private struct Session
        {
            public double Start, End;
            public int Index;
        }

        public static double DayOf(DateTime utc) => Math.Max(0.0, (utc - Zero).TotalDays);
        private static DateTime UtcOf(double day) => Zero.AddDays(day);

        /// <summary>Mấy giờ ở Việt Nam (0..24).</summary>
        public static double HourOf(DateTime utc)
        {
            double d = (utc - Zero).TotalDays;
            return (d - Math.Floor(d)) * 24.0;
        }

        private static SeededRandom Rng(int id, int salt, ulong stream) => new SeededRandom(unchecked(0x9E3779B97F4A7C15UL * (ulong)(uint)id + (ulong)(uint)salt * 0xD1B54A32D192ED03UL), stream);

        // ------------------------------------------------------------------ ai đang ở trong xóm

        /// <summary>Căn nhà thứ `slot` có người cứ bấy nhiêu ngày lại đổi chủ (người cũ nghỉ chơi, người mới vào).</summary>
        private static void House(int slot, out double stay, out double phase)
        {
            var r = Rng(slot, 11, 5UL);
            stay = r.NextDouble() < 0.4 ? 7.0 + 18.0 * r.NextDouble() : 35.0 + 110.0 * r.NextDouble();   // nhiều người chơi vài tuần rồi thôi, nên lúc nào cũng có bé còn nhỏ
            phase = stay * r.NextDouble();
        }

        /// <summary>Số hiệu người đang ở căn nhà `slot` (0..Size-1) lúc này.</summary>
        public static int IdAt(int slot, DateTime utc)
        {
            House(slot, out double stay, out double phase);
            return slot + Size * (int)Math.Floor((DayOf(utc) + phase) / stay);
        }

        /// <summary>Có người số này (đang ở, hoặc từng ở rồi dọn đi) không.</summary>
        public static bool Known(int id, DateTime utc) => id >= 0 && id <= IdAt(id % Size, utc);

        /// <summary>G116: cổng vườn nhà này lúc này đang mở không. Mỗi 3 giờ xét lại, người hướng nội hay đóng hơn.</summary>
        public static bool GateOpen(int id, DateTime utc)
        {
            long slot = (long)Math.Floor((utc - new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalHours / 3.0);
            return new SeededRandom((ulong)id * 7919UL + 3UL, (ulong)slot).NextDouble() >= 0.34 - 0.22 * LifeOf(id).Social;
        }

        public static TownLife LifeOf(int id)
        {
            id = Math.Max(0, id);
            return Lives.TryGetValue(id, out TownLife l) ? l : Lives.GetOrAdd(id, MakeLife(id));
        }

        private static TownLife MakeLife(int id)
        {
            House(id % Size, out double stay, out double phase);
            var r = Rng(id, 23, 7UL);
            float R() => (float)r.NextDouble();
            var l = new TownLife
            {
                Id = id,
                Voice = (TownVoice)r.Next(5),
                Rhythm = (TownRhythm)r.Next(5),
                Keen = 0.25f + 0.75f * R(),
                Talent = R() + R() - 1f,
                Social = R(),
                Joined = id / Size * stay - phase,
                Wave = R() * 6.2832f,
            };
            if (R() < 0.04f) l.Talent = 1.35f + 0.5f * R();   // vài cao thủ
            l.Slow = 0.8f + 1.5f * (1f - l.Keen) * (0.4f + 0.6f * R());
            l.UltimateSlow = 1f + 0.9f * R();
            float[] w = l.Likes;
            w[(int)TownDoing.Garden] = 1f;
            w[(int)TownDoing.Park] = 0.5f + 1.6f * l.Social;
            w[(int)TownDoing.Hunt] = 0.3f + 1.5f * R();
            w[(int)TownDoing.Arena] = 0.1f + 1.3f * R() + 0.4f * Math.Max(0f, l.Talent);
            w[(int)TownDoing.Tower] = 0.1f + 0.9f * R();
            w[(int)TownDoing.Walk] = 0.1f + 1.1f * R();
            return l;
        }

        public static TownPerson Of(int id)
        {
            id = Math.Max(0, id);
            if (People.TryGetValue(id, out TownPerson p)) return p;
            OpponentInfo o = BotPlayers.Basics(id, out AdultForm lean);
            return People.GetOrAdd(id, new TownPerson { Id = id, Name = o.Name, PetName = o.PetName, Dna = o.Dna, DnaCode = o.DnaCode, Accessory = o.Accessory, Lean = lean, Life = LifeOf(id) });
        }

        // ------------------------------------------------------------------ giờ vào game

        /// <summary>{giờ đầu, giờ cuối, khả năng vào ngày thường, cuối tuần}</summary>
        private static readonly double[][][] Windows =
        {
            new[] { new[] { 5.3, 7.5, 0.85, 0.75 }, new[] { 11.3, 13.0, 0.45, 0.5 }, new[] { 16.5, 18.0, 0.3, 0.45 }, new[] { 19.0, 21.2, 0.9, 0.85 } },
            new[] { new[] { 7.0, 8.4, 0.4, 0.35 }, new[] { 11.8, 13.2, 0.5, 0.45 }, new[] { 17.6, 18.8, 0.35, 0.4 }, new[] { 19.6, 22.6, 0.95, 0.9 }, new[] { 20.8, 23.0, 0.35, 0.4 } },
            new[] { new[] { 6.0, 6.8, 0.25, 0.1 }, new[] { 11.4, 13.0, 0.4, 0.5 }, new[] { 16.3, 18.3, 0.6, 0.6 }, new[] { 19.4, 22.2, 0.9, 0.9 } },
            new[] { new[] { 10.5, 13.5, 0.45, 0.6 }, new[] { 18.0, 20.0, 0.35, 0.4 }, new[] { 20.6, 23.5, 0.9, 0.9 }, new[] { 23.6, 26.3, 0.75, 0.8 } },
            new[] { new[] { 5.8, 7.0, 0.35, 0.3 }, new[] { 12.0, 13.5, 0.45, 0.5 }, new[] { 15.0, 16.5, 0.25, 0.3 }, new[] { 20.2, 22.4, 0.95, 0.9 } },
        };

        /// <summary>Các lượt vào game bắt đầu trong ngày `day`, theo thứ tự giờ. Lượt khuya có thể sang ngày hôm sau.</summary>
        private static int Sessions(TownLife l, int day, Span<Session> into)
        {
            if (day + 1 < l.Joined) return 0;
            SeededRandom r = Rng(l.Id, day, 13UL);
            if (r.NextDouble() > 0.55 + 0.43 * l.Keen) return 0;   // hôm nay bận
            bool weekend = (day + 1) % 7 == 5 || (day + 1) % 7 == 6;   // 1/12/2026 là thứ Ba
            int n = 0;
            foreach (double[] w in Windows[(int)l.Rhythm]) Add(w[0], w[1], w[weekend ? 3 : 2], into);
            Add(8.5, 17.5, weekend ? 0.55 : 0.25, into);   // tranh thủ giữa ngày
            Add(0.2, 5.5, 0.07, into);                       // mất ngủ
            return n;

            void Add(double a, double b, double chance, Span<Session> s)
            {
                double roll = r.NextDouble(), at = a + (b - a) * r.NextDouble(), minutes = (7.0 + 30.0 * r.NextDouble()) * (0.65 + 0.75 * l.Keen);
                if (roll > chance * (0.55 + 0.45 * l.Keen)) return;
                double start = day + at / 24.0;
                if (start < l.Joined) return;
                int i = n++;
                for (; i > 0 && s[i - 1].Start > start; i--) s[i] = s[i - 1];
                s[i] = new Session { Start = start, End = start + minutes / 1440.0, Index = (int)(at * 60.0) };
            }
        }

        /// <summary>Đang chơi không (nhẹ hơn <see cref="At"/>, để đếm cả xóm).</summary>
        private static bool InSession(TownLife l, double now, Span<Session> tmp, out Session s)
        {
            for (int d = (int)now; d >= (int)now - 1; d--)
            {
                int n = Sessions(l, d, tmp);
                for (int i = 0; i < n; i++)
                    if (now >= tmp[i].Start && now < tmp[i].End)
                    {
                        s = tmp[i];
                        return true;
                    }
            }
            s = default;
            return false;
        }

        /// <summary>Trong 1 lượt chơi: về vườn chăm bé trước, rồi lần lượt vài việc.</summary>
        private static TownNow Inside(TownLife l, Session s, double now)
        {
            SeededRandom r = Rng(l.Id, (int)s.Start * 1440 + s.Index, 17UL);
            double at = s.Start, next = Math.Min(s.End, at + (1.5 + 4.5 * r.NextDouble()) / 1440.0);
            var doing = TownDoing.Garden;
            bool grown = StageAt(l, UtcOf(s.Start)) >= EvolutionStage.Teen;
            while (now >= next && next < s.End)
            {
                at = next;
                TownDoing was = doing;
                float sum = 0f;
                for (int k = 1; k < l.Likes.Length; k++) sum += Weight(k);
                double pick = r.NextDouble() * sum;
                doing = TownDoing.Garden;
                for (int k = 1; k < l.Likes.Length; k++)
                {
                    if (Weight(k) <= 0f) continue;
                    doing = (TownDoing)k;
                    if ((pick -= Weight(k)) < 0.0) break;
                }
                next = Math.Min(s.End, at + (4.0 + 9.0 * r.NextDouble()) / 1440.0);

                float Weight(int k) => k == (int)was || !grown && (k == (int)TownDoing.Arena || k == (int)TownDoing.Tower) ? 0f : l.Likes[k];
            }
            return new TownNow { Doing = doing, FromUtc = UtcOf(at), UntilUtc = UtcOf(next) };
        }

        public static TownNow At(int id, DateTime utc)
        {
            TownLife l = LifeOf(id);
            double now = DayOf(utc);
            Span<Session> tmp = stackalloc Session[MaxSessions];
            if (InSession(l, now, tmp, out Session s)) return Inside(l, s, now);
            double seen = Math.Max(0.0, Math.Min(now, l.Joined)), next = now + 1.0;
            bool found = false;
            for (int d = (int)now; d >= (int)now - 20 && !found; d--)
                for (int i = Sessions(l, d, tmp) - 1; i >= 0 && !found; i--)
                    if (tmp[i].End <= now)
                    {
                        seen = tmp[i].End;
                        found = true;
                    }
            found = false;
            for (int d = (int)now; d <= (int)now + 20 && !found; d++)
            {
                int n = Sessions(l, d, tmp);
                for (int i = 0; i < n && !found; i++)
                    if (tmp[i].Start > now)
                    {
                        next = tmp[i].Start;
                        found = true;
                    }
            }
            return new TownNow { Doing = TownDoing.Away, FromUtc = UtcOf(seen), UntilUtc = UtcOf(next) };
        }

        /// <summary>Giờ này họ thường đang ngủ (nhắn tin thì sáng dậy mới thấy).</summary>
        public static bool Asleep(int id, DateTime utc)
        {
            double h = HourOf(utc);
            switch (LifeOf(id).Rhythm)
            {
                case TownRhythm.Early: return h >= 21.8 || h < 5.0;
                case TownRhythm.Night: return h >= 3.0 && h < 9.5;
                case TownRhythm.School: return h >= 22.8 || h < 5.8;
                default: return h >= 23.5 || h < 6.0;
            }
        }

        /// <summary>Lúc họ thức dậy kế tiếp (đang thức thì là bây giờ).</summary>
        public static DateTime AwakeUtc(int id, DateTime utc)
        {
            for (int i = 0; i < 60 && Asleep(id, utc); i++) utc = utc.AddMinutes(12);
            return utc;
        }

        /// <summary>Những người đang làm việc này (null = đang chơi, làm gì cũng được), thứ tự cố định theo số nhà. Quét cả xóm: đừng gọi mỗi khung hình.</summary>
        public static List<int> Playing(DateTime utc, TownDoing? doing = null)
        {
            var list = new List<int>();
            double now = DayOf(utc);
            Span<Session> tmp = stackalloc Session[MaxSessions];
            for (int i = 0; i < Size; i++)
            {
                TownLife l = LifeOf(IdAt(i, utc));
                if (InSession(l, now, tmp, out Session s) && (doing == null || Inside(l, s, now).Doing == doing)) list.Add(l.Id);
            }
            return list;
        }

        // ------------------------------------------------------------------ bé của họ lớn tới đâu

        private static double AgeDays(TownLife l, DateTime utc) => Math.Max(0.0, DayOf(utc) - l.Joined);

        private static readonly EvolutionConfig Growth = new EvolutionConfig();

        public static EvolutionStage StageAt(TownLife l, DateTime utc)
        {
            double grown = AgeDays(l, utc) / l.Slow;
            return grown >= Growth.UltimateAtDays * l.UltimateSlow ? EvolutionStage.Ultimate : EvolutionRules.StageByGrowth(grown, Growth);
        }

        public static int EloAt(TownLife l, DateTime utc, RankConfig c)
        {
            double age = AgeDays(l, utc) - Growth.TeenAtDays * l.Slow;   // từ Teen mới đấu 1vs1
            if (age <= 0.0) return c.StartElo;
            double skill = 260.0 * l.Talent + 70.0 * (l.Keen - 0.4);
            double swing = 32.0 * Math.Sin(age / 3.1 + l.Wave) + 18.0 * Math.Sin(age / 0.7 + 2.0 * l.Wave);
            return Math.Max(700, c.StartElo + (int)Math.Round((skill + swing) * (1.0 - Math.Exp(-age / 6.0))));
        }

        /// <summary>Chỉ số bé của họ lúc này: cùng công thức với bé người chơi (giai đoạn, hệ, tập luyện, bí ngô).</summary>
        public static PetStats StatsAt(TownLife l, AdultForm lean, DateTime utc, StatsConfig c)
        {
            EvolutionStage stage = StageAt(l, utc);
            double age = AgeDays(l, utc);
            float trained = (float)(c.TrainingFull * l.Keen * (1.0 - Math.Exp(-age / 16.0)));
            return StatsRules.Compute(stage, stage >= EvolutionStage.Adult ? lean : AdultForm.None, 1f, c, Math.Min(c.TonicMax, (int)(age * l.Keen / 9.0)), trained);
        }

        /// <summary>Đồ trang trí trong vườn nhà họ (bit theo DecorKind), chơi lâu thì nhiều hơn.</summary>
        public static int DecorAt(TownLife l, DateTime utc)
        {
            SeededRandom r = Rng(l.Id, 31, 19UL);
            int decor = 0;
            for (int d = 1; d <= 4; d++)
                if (AgeDays(l, utc) > 4.0 + 22.0 * r.NextDouble()) decor |= 1 << d;
            return decor;
        }

        /// <summary>Người này lúc này, kèm bé với đúng giai đoạn, Elo, chỉ số của họ.</summary>
        public static OpponentInfo PlayerAt(int id, DateTime utc, GameConfig cfg)
        {
            TownPerson p = Of(id);
            return BotPlayers.Create(id, EloAt(p.Life, utc, cfg.Rank), StatsAt(p.Life, p.Lean, utc, cfg.Stats).Power, StageAt(p.Life, utc), cfg);
        }

        private static readonly string[] DoingText = { "đang vắng", "đang ở vườn", "đang ở công viên", "đang săn quái", "đang đấu 1vs1", "đang leo tháp", "đang đi dạo" };
        public static string Describe(TownDoing d) => DoingText[(int)d];
    }
}
