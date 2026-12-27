using System;
using System.Collections.Generic;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Online
{
    /// <summary>
    /// Người chơi ảo cho PvP lúc vắng người (C# thuần): trông và đánh như người chơi thật.
    ///  * Mỗi số hiệu (0..IdentityCount-1) luôn ra đúng 1 người: cùng tên, cùng thú (DNA, tên thú), cùng lối đánh, cùng phụ kiện.
    ///  * Elo + lực chiến đặt quanh mức của mình khi ghép trận; thú cùng giai đoạn tiến hóa với thú mình, chỉ số khớp lực chiến.
    ///  * Thú: loài theo DNA ngẫu nhiên (bản chỉ có Mèo thì luôn là Mèo), hệ ngẫu nhiên đều 5 hệ (từ Child), không dính lối đánh.
    ///  * Đánh bằng BotController qua đúng lệnh như người chơi (không ăn gian); tay nghề tăng theo Elo, lối đánh theo tính cách.
    /// </summary>
    public static class BotPlayers
    {
        public const int IdentityCount = 600;

        private static readonly string[] Prefixes = { "Bé", "Anh", "Chị", "Tiểu", "Mèo", "Gấu", "Cún", "Thỏ" };
        private static readonly string[] Bases =
        {
            "Na", "Bin", "Su", "Tít", "Mập", "Bống", "Ken", "Mỡ", "Cốm", "Đậu", "Nhím", "Tôm", "Khoai", "Bắp", "Mít", "Xoài",
            "Bơ", "Sữa", "Gạo", "Kem", "Ty", "Bông", "Rùa", "Vịt", "Heo", "Kiwi", "Lu", "Bo", "Mi", "Sóc",
        };
        private static readonly string[] Suffixes = { "99", "2k9", "_vn", " pro", "123", "xinh", "tv", "07", "2k8", "_gg", "88", "0602" };
        private static readonly string[] PetNames =
        {
            "Mun", "Bông", "Su Su", "Tôm", "Bơ", "Cốm", "Mochi", "Kẹo", "Mít", "Nấm", "Gạo", "Sữa", "Lucky", "Milo", "Đậu Đỏ",
            "Bánh Bao", "Socola", "Lu", "Tiểu Hổ", "Bắp", "Mây", "Xíu", "Tofu", "Pudding",
        };

        /// <summary>
        /// Người chơi ảo số `identity`, đặt ở Elo + lực chiến cho trước, thú cùng giai đoạn `stage`. `like` = 6 chiêu người thật đang mang: người chơi ảo
        /// chỉ biết những chiêu dạy tới cỡ đó (bé mới có hệ không gặp ngay đối thủ đủ bộ chiêu hệ); 0 = cỡ thường của giai đoạn.
        /// </summary>
        public static OpponentInfo Create(int identity, int elo, float power, EvolutionStage stage, GameConfig cfg, int like = 0)
        {
            if (cfg == null) throw new ArgumentNullException(nameof(cfg));
            int id = ((identity % IdentityCount) + IdentityCount) % IdentityCount;
            var rng = new SeededRandom(0x9E3779B97F4A7C15UL ^ (ulong)(id * 2654435761L), 77UL);   // cố định theo số hiệu
            string nick = Nick(rng);
            string petName = PetNames[rng.Next(PetNames.Length)];
            // bản chỉ có Mèo (Features.AllSpecies tắt — Phase 1): người chơi ảo cũng nuôi Mèo, không thì đối thủ mượn model Mèo
            // nhưng đánh bằng chiêu Rắn / Rồng... và sảnh ghi "Rắn · Lửa" (Leo tháp đã làm vậy). Loài bốc bằng bộ bốc riêng nên
            // ép loài không đổi tên, DNA màu lông, lối đánh của số hiệu này.
            PetDna dna = DnaGenerator.Random(rng, 1, Features.AllSpecies ? (Species?)null : Species.Cat);
            var style = (BotStyle)rng.Next(4);
            float skillJitter = (float)(rng.NextDouble() * 0.16 - 0.08);   // có người giỏi / kém hơn Elo của họ 1 chút
            AccessoryKind accessory = rng.NextDouble() < 0.35 ? (AccessoryKind)(1 + rng.Next(4)) : AccessoryKind.None;
            // hệ ngẫu nhiên đều 5 hệ, không theo lối đánh (Dat 15/12: "random người chơi thì random với thú tuỳ hệ luôn");
            // lối đánh vẫn riêng từng người, cách đánh theo hệ do BotController đọc bộ chiêu trong trận
            AdultForm lean = EvolutionRules.Forms[rng.Next(EvolutionRules.Forms.Length)];
            int learned = LearnedFor(stage, rng);
            AdultForm form = stage >= EvolutionStage.Adult ? lean : AdultForm.None;
            PetStats st = StatsRules.Compute(stage, form, 1f, cfg.Stats);
            return new OpponentInfo
            {
                PlayerId = "bot-" + id,
                Name = nick,
                PetName = petName,
                Dna = dna,
                DnaCode = DnaCodec.Encode(dna),
                Elo = elo,
                Power = power,
                Stats = ScaleToPower(st, power, cfg.Stats),
                LearnedMask = BattleSession.LessonMask(learned),
                Moves = MovesFor(id, stage, lean, like),
                Stage = stage,
                Form = stage >= EvolutionStage.Child ? lean : AdultForm.None,   // từ Child đã có chiêu hệ (Phase 11)
                Accessory = accessory,
                Style = style,
                Skill = Clamp01((elo - 850f) / 900f + skillJitter),
                IsGhost = true,
            };
        }

        /// <summary>6 chiêu của người chơi ảo: Vồ + 2 chiêu tủ riêng của người đó, còn lại theo thứ tự nên mang.</summary>
        private static int MovesFor(int id, EvolutionStage stage, AdultForm lean, int like)
        {
            BattleKit kit = BattleKit.For((int)stage, (int)lean);
            int until = 0;
            foreach (SkillInfo k in SkillBook.All)
                if (SkillBook.Has(like, k.Id)) until = Math.Max(until, k.Lesson + 1);
            int pool = SkillBook.Allowed(like == 0 ? SkillBook.Typical((int)stage) : SkillBook.Learned(i => i < Math.Max(8, until)), kit);
            var rng = new SeededRandom((ulong)(id * 7919 + 13), 29UL);
            int chosen = SkillBook.Bit(SkillId.Slam);
            for (int n = 0; n < 2; n++)
            {
                SkillInfo k = SkillBook.All[rng.Next(SkillBook.Count)];
                if ((pool & k.Bit) != 0) chosen |= k.Bit;
            }
            return SkillBook.Loadout(chosen, pool, kit);
        }

        /// <summary>Người chơi ảo đấu 1vs1 (trên máy chủ hoặc trên máy): đúng tay nghề + lối đánh của họ.</summary>
        public static BotController DuelBotFor(OpponentInfo o, ulong seed) => new BotController(o.Skill, seed, o.Style);

        /// <summary>Chiêu đã thuộc từ mặt nạ bit (0..3 = ngang / lên / V / Z).</summary>
        public static bool[] Learned(int mask) => FeedSides.Learned(mask);

        /// <summary>Dáng tiến hóa để dựng hình thú đối thủ (giữa giai đoạn: Child lớn đều, Teen nghiêng về dạng sắp thành).</summary>
        public static GrowthLook LookFor(EvolutionStage stage, AdultForm form, EvolutionConfig c) => EvolutionRules.LookOf(stage, form, c);

        /// <summary>Kéo chỉ số theo đúng lực chiến mong muốn (giữ nguyên tỉ lệ giữa các chỉ số và tỉ lệ chí mạng).</summary>
        public static FighterStats ScaleToPower(PetStats s, float targetPower, StatsConfig c)
        {
            float critPart = c.PowerCrit * s.Crit;
            float rest = Math.Max(1e-3f, s.Power - critPart);
            float k = Math.Max(0.1f, (targetPower - critPart) / rest);
            return new FighterStats(s.Hp * k, s.Atk * k, s.Def * k, s.Spd * k, s.Crit);
        }

        /// <summary>Biệt danh ngẫu nhiên cùng kiểu với người chơi ảo (máy chủ đặt sẵn cho tài khoản mới, người chơi đổi sau).</summary>
        public static string RandomNick(IRandom rng) => Nick(rng ?? throw new ArgumentNullException(nameof(rng)));

        private static string Nick(IRandom rng)
        {
            string b = Bases[rng.Next(Bases.Length)];
            int kind = rng.Next(10);
            if (kind < 4) return Prefixes[rng.Next(Prefixes.Length)] + " " + b;
            if (kind < 8) return b + Suffixes[rng.Next(Suffixes.Length)];
            return b + " " + Bases[rng.Next(Bases.Length)];
        }

        /// <summary>Số chiêu đã thuộc theo giai đoạn (người chơi lớn hơn thường đã tập nhiều hơn). Ultimate cần đủ 4.</summary>
        /// <summary>
        /// Đã học xong mấy bài ở sân tập (theo BattleSession.LessonOrder: cắn, húc, bổ xuống, 3 chiêu hệ, Tuyệt chiêu — Phase 16):
        /// Baby 0–2, Child 2–4, Teen 3–5, Adult 4–6, Ultimate thuộc hết.
        /// </summary>
        private static int LearnedFor(EvolutionStage stage, IRandom rng)
        {
            switch (stage)
            {
                case EvolutionStage.Baby: return rng.Next(3);
                case EvolutionStage.Child: return 2 + rng.Next(3);
                case EvolutionStage.Teen: return 3 + rng.Next(3);
                case EvolutionStage.Adult: return 4 + rng.Next(3);
                default: return BattleSession.LessonOrder.Length;
            }
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }

    /// <summary>
    /// Hàng chờ riêng của 1 người đang tìm trận: người chơi ảo lần lượt tới quanh Elo + lực chiến của người đó
    /// (cách nhau 1,5–6 giây, Elo ±180, lực chiến ±20%) và ghép bằng <see cref="Matchmaker"/> thật
    /// (±100 / ±10%, 30 giây nới). Người chơi ảo cũng ghép với nhau (giống người khác tìm được trận).
    /// Dùng ở mạng giả lập trên máy (<see cref="LocalNetworkManager"/>) và ở máy chủ (khi vắng người thật).
    /// Không gặp lại người chơi ảo trong vài trận gần nhất.
    /// </summary>
    public sealed class GhostSearch
    {
        private readonly IRandom _rng;
        private readonly GameConfig _game;
        private readonly LocalNetworkConfig _net;
        private readonly Matchmaker _matchmaker;
        private readonly Dictionary<string, OpponentInfo> _info = new Dictionary<string, OpponentInfo>();
        private readonly Queue<int> _recent = new Queue<int>();
        private DateTime _nextGhostUtc;
        private int _ghosts;

        public GhostSearch(IRandom rng, GameConfig cfg, LocalNetworkConfig net = null)
        {
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            _game = cfg ?? throw new ArgumentNullException(nameof(cfg));
            _net = net ?? new LocalNetworkConfig();
            _matchmaker = new Matchmaker(cfg.Matchmaking);
        }

        /// <summary>Vé của người đang tìm (null = không tìm).</summary>
        public MatchTicket Mine { get; private set; }

        public bool Active => Mine != null;

        /// <summary>Bắt đầu tìm cho `mine` (vé phải có QueuedUtc). Người chơi ảo đầu tiên tới sau `delaySeconds` + 1 khoảng ngẫu nhiên.</summary>
        public void Start(MatchTicket mine, DateTime now, double delaySeconds = 0.0)
        {
            Stop();
            Mine = mine ?? throw new ArgumentNullException(nameof(mine));
            _ghosts = 0;
            _nextGhostUtc = now.AddSeconds(Math.Max(0.0, delaySeconds) + NextGap());
            _matchmaker.Enqueue(mine);
        }

        /// <summary>Thôi tìm: bỏ cả người chơi ảo còn chờ (lần tìm sau sinh người mới quanh Elo lúc đó).</summary>
        public void Stop()
        {
            _matchmaker.Clear();
            _info.Clear();
            Mine = null;
        }

        /// <summary>Cho thời gian trôi tới `now`. Trả người chơi ảo vừa ghép với mình (đã tự dừng tìm), hoặc null.</summary>
        public OpponentInfo Update(DateTime now)
        {
            if (Mine == null) return null;
            while (_ghosts < _net.MaxGhosts && now >= _nextGhostUtc)
            {
                _matchmaker.Enqueue(MakeGhost(_nextGhostUtc));
                _nextGhostUtc = _nextGhostUtc.AddSeconds(NextGap());
            }
            foreach (MatchPair p in _matchmaker.Tick(now))
            {
                MatchTicket other = p.A == Mine ? p.B : p.B == Mine ? p.A : null;
                if (other == null) continue;   // 2 người chơi ảo ghép với nhau
                OpponentInfo info = Remember(other);
                Stop();
                return info;
            }
            return null;
        }

        private double NextGap() =>
            _net.GhostEverySecondsMin + _rng.NextDouble() * Math.Max(0.0, _net.GhostEverySecondsMax - _net.GhostEverySecondsMin);

        private MatchTicket MakeGhost(DateTime queuedUtc)
        {
            _ghosts++;
            float powerK = 1f + (float)((_rng.NextDouble() * 2.0 - 1.0) * _net.GhostPowerSpread);
            int elo = Math.Max(0, Mine.Elo + _rng.Range(-_net.GhostEloSpread, _net.GhostEloSpread + 1));
            OpponentInfo info = BotPlayers.Create(PickIdentity(), elo, Math.Max(1f, Mine.Power * powerK), Mine.Stage, _game, Mine.Moves);
            var t = new MatchTicket
            {
                PlayerId = info.PlayerId + "#" + _ghosts,   // mỗi lần vào hàng là 1 vé riêng
                Name = info.Name,
                PetName = info.PetName,
                DnaCode = info.DnaCode,
                Elo = info.Elo,
                Power = info.Power,
                Stage = info.Stage,
                Stats = info.Stats,
                LearnedMask = info.LearnedMask,
                Moves = info.Moves,
                QueuedUtc = queuedUtc,
            };
            _info[t.PlayerId] = info;
            return t;
        }

        /// <summary>Chọn người chơi ảo chưa gặp gần đây.</summary>
        private int PickIdentity()
        {
            int id = _rng.Next(BotPlayers.IdentityCount);
            for (int tries = 0; tries < 8 && _recent.Contains(id); tries++) id = _rng.Next(BotPlayers.IdentityCount);
            return id;
        }

        private OpponentInfo Remember(MatchTicket t)
        {
            if (!_info.TryGetValue(t.PlayerId, out OpponentInfo info)) return null;
            int id = int.Parse(info.PlayerId.Substring("bot-".Length));
            _recent.Enqueue(id);
            while (_recent.Count > Math.Max(0, _net.AvoidRecentOpponents)) _recent.Dequeue();
            return info;
        }
    }
}
