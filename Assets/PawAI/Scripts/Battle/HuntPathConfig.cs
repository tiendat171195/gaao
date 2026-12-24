using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>
    /// G70 "Vẽ đường săn" (bản thử, chương 1): số liệu riêng của kiểu săn vẽ đường. <see cref="HuntConfig.Path"/> = null là kiểu cũ (kéo chạy).
    /// Vẽ 1 đường = bé lao theo, chém mọi con trên đường, xong đường thì nhát kết nổ cùng lúc; khoanh kín = gom đàn rồi tung chiêu;
    /// vuốt nhanh vào chỗ trống = lướt né. Không vẽ thì bé tự cào con gần nhất.
    /// </summary>
    public sealed class HuntPathConfig
    {
        // ---- mực (đường vẽ được dài bao nhiêu)

        /// <summary>Mực đầy (m) / mỗi giây đầy lại bao nhiêu (lúc không vẽ, không chạy) / 1 nét tốn ít nhất bao nhiêu / quái gục trả lại bao nhiêu.</summary>
        public float InkMax = 12f;
        public float InkRegen = 5.5f;
        public float InkMinCost = 1.4f;

        /// <summary>
        /// Nét dài rẻ dần: InkFull mét đầu tốn 1 mực mỗi mét, phần sau chỉ tốn InkCheap. Nhờ vậy khoanh 1 vòng quanh đàn (≈ 10 m) không bị cạn
        /// mực giữa chừng, và 1 nét dài qua cả đàn lợi hơn nhiều nét vụn. StrokeMax = dài nhất 1 nét.
        /// </summary>
        public float InkFull = 4f;
        public float InkCheap = 0.5f;
        public float StrokeMax = 14f;
        public float InkOnKill = 0.5f;
        public float InkOnPerfect = 4f;

        /// <summary>Khoanh trúng từ LoopInkFrom con: mỗi con trong vòng trả lại bấy nhiêu mực (vòng to tốn nhiều mực nên phải bõ).</summary>
        public int LoopInkFrom = 3;
        public float InkPerRoped = 1f;

        // ---- lúc đang vẽ: quái chậm lại cho kịp ngắm

        public float DrawScale = 0.25f;

        /// <summary>Chậm trọn bấy nhiêu giây đầu của nét, rồi trong DrawFade giây sau quái nhanh dần về như thường (không vẽ mãi để ngưng giờ được).</summary>
        public float DrawSeconds = 1.1f;
        public float DrawFade = 0.7f;

        // ---- chạy theo đường

        public float RunSpeed = 17f;

        /// <summary>Chém trúng khi thân quái cách đường chạy ≤ bấy nhiêu (m, ngoài bề ngang thân bé).</summary>
        public float SlashReach = 0.28f;
        public float SlashPower = 1.3f;

        /// <summary>Nhát thứ n trong cùng nét mạnh thêm ChainStep mỗi nhát, tối đa ChainMax lần.</summary>
        public float ChainStep = 0.12f;
        public float ChainMax = 1.8f;

        /// <summary>Cùng con quái, đường vòng lại phải đi thêm bấy nhiêu mét (+ bề ngang con quái) mới chém được nhát nữa.</summary>
        public float RehitDistance = 1.2f;

        /// <summary>Quái bị chém khựng lại chờ nhát kết. Đứng yên thêm bấy nhiêu giây sau khi chạy xong thì nhát kết nổ (từ FinishFrom con trở lên).</summary>
        public float CutFreeze = 0.45f;
        public float FinishDelay = 0.16f;
        public int FinishFrom = 2;
        public float FinishPower = 0.7f;
        public float FinishStep = 0.18f;
        public float FinishMax = 2.2f;
        public float RageOnSweep = 2f;

        /// <summary>Chạy xong còn bấy nhiêu giây chưa bị trúng đòn.</summary>
        public float SafeAfter = 0.12f;

        /// <summary>Không vẽ: bé tự lao tới cào con trong bấy nhiêu mét (xa hơn kiểu cũ, để lúc người chơi ngắm trận vẫn có đòn).</summary>
        public float AutoRange = 4.5f;

        /// <summary>Chỉnh nhát chém theo hệ (None, Fire, Water, Light, Steel, Shadow): Nước cào nhẹ tay lại gặp chất nhờn kháng nước ở chương 1.</summary>
        public float[] ElementMul = { 1f, 1f, 1.4f, 1f, 1f, 1.1f };

        // ---- vuốt né

        /// <summary>Nét vẽ xong trong FlickSeconds giây, gần thẳng, không trúng con nào = lướt né theo hướng vuốt (dài FlickMin..FlickMax mét).</summary>
        public float FlickSeconds = 0.26f;
        public float FlickStraight = 0.85f;
        public float FlickMin = 2f;
        public float FlickMax = 3.2f;

        /// <summary>Né chuẩn: đòn tới trong PerfectRun giây đầu của cú chạy, hoặc đang đứng trong vùng đỏ mà chạy ra khi đòn còn ≤ PerfectLeave giây.</summary>
        public float PerfectRun = 0.25f;
        public float PerfectLeave = 0.55f;
        public float WitchSeconds = 1.1f;

        // ---- khoanh tròn

        public float LoopMinLength = 3f;
        public float LoopMinArea = 0.75f;

        /// <summary>2 đầu vòng cách nhau ≤ LoopClose mét (hoặc ≤ LoopCloseShare chiều dài) là coi như kín; tròn ≥ LoopRound mới tính (1 = tròn đều).</summary>
        public float LoopClose = 0.7f;
        public float LoopCloseShare = 0.16f;
        public float LoopRound = 0.42f;

        /// <summary>Gom đàn vào tâm vòng trong PullSeconds giây rồi mới tung chiêu. Trùm / đầu đàn chỉ bị kéo nhẹ.</summary>
        public float PullSeconds = 0.26f;

        /// <summary>Chưa có chiêu hệ / đang hồi: bé xoáy cào cả đàn.</summary>
        public float WhirlPower = 1.9f;
        public float WhirlStep = 0.1f;
        public float WhirlMax = 1.7f;
        public float WhirlStun = 0.7f;

        // ---- đàn quái (đông, mỏng, ập tới nhanh)

        public float SwarmHp = 1.1f;
        public float SwarmAtk = 0.9f;
        public float BossHp = 1.6f;
        public float EliteHp = 1.5f;
        public float BossAtk = 1.05f;
        public float MonsterSpeed = 1.7f;

        /// <summary>Cùng lúc tối đa mấy con lấy đà (đông mà không loạn; trùm không tính).</summary>
        public int MaxWindups = 3;

        /// <summary>Còn ≤ bấy nhiêu con thì đợt sau kéo tới luôn, nghỉ WaveBreak giây.</summary>
        public int NextWaveAt = 4;
        public float WaveBreak = 0.2f;
        public float StartDelay = 0.3f;

        // ---- màn hái quả: quả mọc theo dãy

        public int TrailCount = 4;
        public float TrailGap = 1.15f;
        public float TrailEvery = 0.5f;
        public float FruitHeal = 0.015f;
        public int CollectRefill = 2;

        // ---- điểm tập (vẫn trong trần mỗi lần săn của HuntConfig)

        /// <summary>Quét ≥ SweepFrom con trong 1 nét: thêm bấy nhiêu điểm Sức mạnh mỗi nét.</summary>
        public int SweepFrom = 4;
        public float SweepStrength = 0.3f;

        // ---- đòn với xa của quái đàn (chỉ kiểu vẽ đường): bé lướt đi nhanh nên quái cắn sát người thì không bao giờ trúng

        /// <summary>Chất nhờn: nhảy đè vào chỗ bé đang đứng. Dơi: bổ nhào theo đường thẳng. Sát quá thì vẫn cắn như thường.</summary>
        public MonsterAttackDef SlimeLeap = new MonsterAttackDef
            { Move = MonsterMove.Leap, Range = 2.8f, Radius = 0.85f, Windup = 0.62f, Recover = 0.6f, Cooldown = 1.7f, Power = 3f };
        public MonsterAttackDef BatDive = new MonsterAttackDef
            { Move = MonsterMove.Charge, Range = 3.8f, Windup = 0.6f, Recover = 0.55f, Cooldown = 1.9f, Power = 2.4f, ChargeSpeed = 9f };

        private readonly Dictionary<MonsterKind, MonsterDef> _defs = new Dictionary<MonsterKind, MonsterDef>();

        /// <summary>Thông số loài khi săn kiểu này (sách quái gốc giữ nguyên).</summary>
        public MonsterDef DefOf(MonsterDef d)
        {
            MonsterAttackDef reach = d.Kind == MonsterKind.Slime ? SlimeLeap : d.Kind == MonsterKind.Bat ? BatDive : null;
            if (reach == null) return d;
            if (!_defs.TryGetValue(d.Kind, out MonsterDef mine)) _defs[d.Kind] = mine = d.WithReach(reach);
            return mine;
        }

        /// <summary>Nét dài `length` mét tốn bao nhiêu mực.</summary>
        public float InkCost(float length) => length <= InkFull ? length : InkFull + (length - InkFull) * InkCheap;

        /// <summary>`ink` mực vẽ được nét dài nhất bao nhiêu mét (ngược của <see cref="InkCost"/>, tối đa StrokeMax).</summary>
        public float InkReach(float ink) =>
            Math.Min(StrokeMax, ink <= InkFull || InkCheap <= 0f ? ink : InkFull + (ink - InkFull) / InkCheap);

        /// <summary>Bộ số cho 1 lần săn vẽ đường.</summary>
        public static HuntConfig Create() => new HuntConfig { Path = new HuntPathConfig() };

        /// <summary>Chương nào có kiểu vẽ đường (bản thử: chỉ chương 1).</summary>
        public static bool Has(int region) => region == 0;
    }

    /// <summary>
    /// Kịch bản quái cho kiểu vẽ đường: cùng màn, cùng mục tiêu, cùng loài với <see cref="HuntPlan.Create"/> nhưng quái kéo tới theo ĐỘI HÌNH
    /// (hàng dọc, cánh cung, vòng vây) để có hình mà vẽ. Con nào dư ra so với bản cũ là quái phụ (<see cref="HuntSpawn.Extra"/>):
    /// không tính sổ tay, hạt giống, nhiệm vụ, nên phần thưởng 2 kiểu bằng nhau.
    /// </summary>
    public static class HuntPathPlans
    {
        private const float Right = 0f, Left = (float)Math.PI;

        public static HuntPlan Create(int region, int number, bool boss, PawAI.Pet.PetStats reference)
        {
            HuntPlan old = HuntPlan.Create(region, number, boss, reference);
            if (!HuntPathConfig.Has(region)) return old;
            var budget = new Dictionary<MonsterKind, int>();
            foreach (HuntWave w in old.Waves)
                foreach (HuntSpawn s in w.Spawns)
                    budget[s.Kind] = (budget.TryGetValue(s.Kind, out int n) ? n : 0) + 1;
            old.Waves.Clear();
            Build(old);
            foreach (HuntWave w in old.Waves)
                for (int i = 0; i < w.Spawns.Count; i++)
                {
                    HuntSpawn s = w.Spawns[i];
                    int left = budget.TryGetValue(s.Kind, out int b) ? b : 0;
                    s.Extra = left <= 0;
                    budget[s.Kind] = left - 1;
                    w.Spawns[i] = s;
                }
            return old;
        }

        private static void Build(HuntPlan p)
        {
            const MonsterKind Slime = MonsterKind.Slime, Bat = MonsterKind.Bat;
            switch (p.Number)
            {
                case 1:   // dạy vẽ thẳng: hàng dọc → cánh cung → 2 hàng 2 bên
                    p.Waves.Add(Wave(Column(Slime, 4, Right, 0f)));
                    p.Waves.Add(Wave(Bow(Slime, 5, Left, 1.5f, 0f)));
                    p.Waves.Add(Wave(Column(Slime, 4, Right + 0.35f, 0f), Column(Slime, 4, Left - 0.35f, 0.8f)));
                    p.Waves.Add(Wave(Bow(Slime, 4, Right, 1.2f, 0f), Bow(Slime, 4, Left, 1.2f, 0.5f)));
                    break;
                case 2:   // dơi lượn nhanh: đường cong; đợt cuối bị vây = khoanh tròn
                    p.Waves.Add(Wave(Bow(Bat, 5, Right, 1.4f, 0f)));
                    p.Waves.Add(Wave(Column(Slime, 4, Left, 0f), Bow(Bat, 4, Right + 0.5f, 1f, 1f)));
                    p.Waves.Add(Wave(Ring(Slime, Bat, 9, 0f)));
                    p.Waves.Add(Wave(Column(Bat, 5, Left + 0.4f, 0f), Bow(Slime, 4, Right, 1.2f, 0.6f)));
                    break;
                case 3:   // hái quả: từng tốp nhỏ kéo tới mãi
                    p.GoalCount = 24;
                    p.Waves.Add(Wave(Column(Slime, 4, Right, 0f)));
                    p.Waves.Add(Wave(Bow(Bat, 4, Left, 1.2f, 0f)));
                    p.Waves.Add(Wave(Bow(Slime, 5, Right - 0.4f, 1.3f, 0f)));
                    break;
                case 4:   // đầu đàn + vệ sĩ vây quanh
                    p.Waves.Add(Wave(Column(Slime, 4, Right, 0f), Column(Bat, 4, Left, 0.7f)));
                    p.Waves.Add(Wave(Ring(Bat, Slime, 9, 0f)));
                    p.Waves.Add(Wave(Column(Bat, 4, Right - 0.5f, 0f), Column(Slime, 5, Left + 0.3f, 0.6f)));
                    p.Waves.Add(Wave(Elite(Slime, Right), Bow(Slime, 5, Right, 1.1f, 0.4f), Bow(Bat, 4, Left, 1.2f, 3f)));
                    break;
                case 5:   // giữ tổ: quái cướp tổ đi thẳng hàng tới tổ
                    p.Waves.Add(Wave(Raid(Column(Slime, 4, Right, 0f), 1)));
                    p.Waves.Add(Wave(Raid(Column(Slime, 4, Left, 0f), 1), Raid(Bow(Bat, 4, Right, 1.2f, 1f), 2)));
                    p.Waves.Add(Wave(Raid(Ring(Slime, Bat, 9, 0f), 2)));
                    p.Waves.Add(Wave(Raid(Column(Slime, 5, Right - 0.4f, 0f), 1), Bow(Bat, 5, Left, 1.3f, 0.6f)));
                    break;
                default:   // trùm: đàn trước, trùm + 2 cánh sau
                    p.Waves.Add(Wave(Bow(Slime, 4, Right, 1.3f, 0f), Bow(Bat, 4, Left, 1.3f, 0.8f)));
                    p.Waves.Add(Wave(One(MonsterKind.KingSlime, Right, 0f), Bow(Slime, 4, Left, 1.2f, 1.2f), Column(Bat, 3, Left + 0.9f, 1.5f)));
                    break;
            }
        }

        private static HuntWave Wave(params List<HuntSpawn>[] groups)
        {
            var w = new HuntWave();
            foreach (List<HuntSpawn> g in groups) w.Spawns.AddRange(g);
            return w;
        }

        private static List<HuntSpawn> One(MonsterKind kind, float angle, float delay) =>
            new List<HuntSpawn> { new HuntSpawn { Kind = kind, Placed = true, Angle = angle, Side = Math.Cos(angle) >= 0 ? 1 : -1, Delay = delay } };

        private static List<HuntSpawn> Elite(MonsterKind kind, float angle)
        {
            List<HuntSpawn> one = One(kind, angle, 0f);
            HuntSpawn s = one[0];
            s.Elite = true;
            one[0] = s;
            return one;
        }

        /// <summary>Hàng dọc: con sau nối đuôi con trước.</summary>
        private static List<HuntSpawn> Column(MonsterKind kind, int n, float angle, float delay)
        {
            var g = new List<HuntSpawn>();
            for (int i = 0; i < n; i++)
                g.Add(new HuntSpawn { Kind = kind, Placed = true, Angle = angle, Back = i * 0.85f, Side = Math.Cos(angle) >= 0 ? 1 : -1, Delay = i == 0 ? delay : 0f });
            return g;
        }

        /// <summary>Cánh cung: dàn ngang trong góc `spread` (rad) quanh hướng `angle`.</summary>
        private static List<HuntSpawn> Bow(MonsterKind kind, int n, float angle, float spread, float delay)
        {
            var g = new List<HuntSpawn>();
            for (int i = 0; i < n; i++)
            {
                float a = angle + (n > 1 ? (i / (float)(n - 1) - 0.5f) * spread : 0f);
                g.Add(new HuntSpawn { Kind = kind, Placed = true, Angle = a, Side = Math.Cos(angle) >= 0 ? 1 : -1, Delay = i == 0 ? delay : 0f });
            }
            return g;
        }

        /// <summary>Vòng vây: 2 loài xen kẽ khắp vòng (chừa phía trước mặt camera và lưng đồi).</summary>
        private static List<HuntSpawn> Ring(MonsterKind a, MonsterKind b, int n, float delay)
        {
            var g = new List<HuntSpawn>();
            int right = (n + 1) / 2;
            for (int i = 0; i < n; i++)
            {
                bool r = i < right;
                int k = r ? i : i - right, m = r ? right : n - right;
                float t = m > 1 ? k / (float)(m - 1) * 2f - 1f : 0f;
                g.Add(new HuntSpawn { Kind = i % 2 == 0 ? a : b, Placed = true, Angle = (r ? Right : Left) + t * 1.2f, Side = r ? 1 : -1, Delay = i == 0 ? delay : 0f });
            }
            return g;
        }

        /// <summary>Mỗi `every` con thì 1 con là quái cướp tổ.</summary>
        private static List<HuntSpawn> Raid(List<HuntSpawn> g, int every)
        {
            for (int i = 0; i < g.Count; i += every)
            {
                HuntSpawn s = g[i];
                s.Raider = true;
                g[i] = s;
            }
            return g;
        }
    }
}
