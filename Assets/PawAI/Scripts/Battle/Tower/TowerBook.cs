using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Battle
{
    /// <summary>Loại tầng: thường / tinh anh (tầng 5 mỗi khối) / thử thách (tầng 7) / boss cuối khối (tầng 10).</summary>
    public enum TowerFloorKind { Normal = 0, Elite = 1, Trial = 2, Boss = 3 }

    /// <summary>Điều kiện tầng thử thách: thắng nhanh / thắng còn nhiều máu / thắng không dùng khiên hệ. Đạt thì thêm Coin.</summary>
    public enum TowerTrial { None = 0, Fast = 1, KeepHp = 2, NoGuard = 3 }

    /// <summary>Boss cuối 1 khối 10 tầng: quái trùm (dùng bộ đòn MonsterBook) hoặc bé nhiễm bóng to, có giai đoạn.</summary>
    public sealed class TowerBossDef
    {
        public string Name;
        public string Title;
        public bool Monster;
        public MonsterKind Kind;
        public Species Species;
        public BattleElement Element;

        /// <summary>Đổi hệ theo giai đoạn (Chúa Tể Bóng Đêm, tầng 100): cứ mất 1/5 máu lại sang hệ kế tiếp.</summary>
        public bool Shifter;

        /// <summary>Máu × riêng boss này (bộ chiêu theo hệ mạnh yếu khác nhau — chỉnh bằng Tools/TowerBalance).</summary>
        public float HpMul = 1f;

        /// <summary>Công × riêng boss này (boss quái đánh dồn dập hơn thì từng đòn nhẹ bớt).</summary>
        public float AtkMul = 1f;

        /// <summary>Boss quái mặc áo khác sách quái (đá dung nham): sợ / kháng hệ này thay cho hệ trong MonsterBook. Cả hai None = theo sách.</summary>
        public BattleElement Weak, Resist;
    }

    /// <summary>1 chủ đề = 1 khối 10 tầng: tên, bãi (hình), luật bãi, quái + loài bé nhiễm bóng hay gặp, boss.</summary>
    public sealed class TowerTheme
    {
        public int Index;
        public string Name;
        public string Blurb;

        /// <summary>Số cảnh bãi cho View (ArenaBuilder.BuildClearing): 0–4 bãi Săn quái có sẵn, 5–9 bãi riêng của tháp.</summary>
        public int Arena;

        public DuelHazard Hazard;
        public string HazardName;
        public string HazardHint;

        public MonsterKind[] Monsters;
        public Species[] Villains;
        public BattleElement[] Elements;
        public TowerBossDef Boss;
    }

    /// <summary>1 tầng tháp (cố định: cùng số tầng = cùng đối thủ, cùng luật).</summary>
    public sealed class TowerFloor
    {
        /// <summary>Số tầng 1..100; khối 0..9 (= chủ đề); thứ tự trong khối 1..10.</summary>
        public int Number, Block, InBlock;
        public TowerFloorKind Kind;
        public TowerTheme Theme;

        /// <summary>Đối thủ là quái (bộ đòn MonsterBook) hay bé nhiễm bóng (bộ đòn 1vs1 + BotController).</summary>
        public bool Monster;
        public MonsterKind MonsterKind;

        /// <summary>Tầng quái: hệ nó sợ / kháng (theo sách quái, trừ boss có hệ riêng). Tầng bé nhiễm bóng: None.</summary>
        public BattleElement Weak, Resist;

        public Species Species;
        public BattleElement Element;

        /// <summary>Bé nhiễm bóng chọn hệ khắc hệ của bé mình (tầng 6–9 từ khối 2).</summary>
        public bool CounterPick;

        public BotStyle Style;
        public float BotSkill;

        /// <summary>Chỉ số đối thủ = chỉ số thú chuẩn của giai đoạn Stage × StatFactor (máu thêm × HpFactor).</summary>
        public EvolutionStage Stage;
        public float StatFactor;
        public float HpFactor = 1f;

        /// <summary>Công nhân thêm riêng tầng này (boss).</summary>
        public float AtkFactor = 1f;

        public TowerTrial Trial;

        /// <summary>Sao thứ 3: thắng trong bấy nhiêu giây. Tầng thử thách "thắng nhanh" thì cũng là mốc thử thách.</summary>
        public float TimeTarget;

        public string FoeName;
        public string FoeTitle;
        public bool Shifter;

        /// <summary>Coin thắng lần đầu.</summary>
        public int Coins;

        public bool Boss => Kind == TowerFloorKind.Boss;
        public bool Elite => Kind == TowerFloorKind.Elite;
        public string Code => "Tầng " + Number;
    }

    /// <summary>Số liệu Leo tháp (chỉnh ở đây). Đo bằng Tools/TowerBalance.</summary>
    public sealed class TowerConfig
    {
        public const int Floors = 100;
        public const int BlockSize = 10;

        /// <summary>Tầng đầu của từng giai đoạn chuẩn (Baby 1, Child 6, Teen 21, Adult 46, Ultimate 81): đối thủ theo chỉ số giai đoạn đó.</summary>
        public int[] StageStarts = { 1, 6, 21, 46, 81 };

        /// <summary>Hệ số chỉ số theo thứ tự tầng trong khối (5 = tinh anh, 7 = thử thách, 10 = boss) — tăng dần, tinh anh / boss là bậc nhảy.</summary>
        public float[] BlockFactors = { 0.88f, 0.89f, 0.9f, 0.91f, 0.92f, 0.92f, 0.92f, 0.93f, 0.93f, 0.92f };

        /// <summary>Đi hết 1 giai đoạn (vd Adult tầng 46 → 80) chỉ số tăng thêm bấy nhiêu phần (cùng giai đoạn mà tầng sau vẫn khó hơn).</summary>
        public float StageRamp = 0.07f;

        /// <summary>Chỉ số × thêm theo giai đoạn: bé mình từ Adult có chỉ số dạng hệ (+15 % 1 chỉ số), đối thủ thì không — bù lại cho ngang.</summary>
        public float[] StageBoost = { 1f, 1f, 1.02f, 1.05f, 1.05f };

        /// <summary>Máu thêm: tinh anh / boss bé nhiễm bóng / boss quái (quái trùm đã trâu sẵn theo bộ đòn).</summary>
        public float EliteHp = 1.15f;
        public float VillainBossHp = 1.1f;
        public float MonsterBossHp = 1.1f;

        /// <summary>Quái đầu đàn đánh dồn dập (tát trả, phá vây) nên từng đòn nhẹ bớt, theo giai đoạn.</summary>
        public float[] EliteMonsterAtk = { 0.86f, 0.86f, 0.8f, 0.86f, 0.86f };

        /// <summary>
        /// Bé nhiễm bóng luôn đánh trả (<see cref="VillainBot"/>, 22/12) nên ra đòn dày hơn bot cũ nhiều, càng cuối giai đoạn (tay nghề cao) càng dày.
        /// Sức nặng từng đòn đi từ VillainAtkLow (đầu giai đoạn, hơi mạnh tay cho khỏi quá dễ) tới VillainAtkHigh (cuối, nhẹ bớt);
        /// tầng khắc hệ × CounterAtk (từ Adult, khi bé mới có hệ để mà khắc), tinh anh × EliteVillainAtk.
        /// Child / Teen nhẹ tay hơn hẳn vì đối thủ có đòn hệ (Teen có cả khiên hệ) còn bé người chơi tới Adult mới có: để ngang tay thì tầng 27,
        /// 35–37, 39 thành bức tường (bé chuẩn chỉ thắng 2–8 %). Trùm chỉnh riêng ở <see cref="TowerBossDef.AtkMul"/>.
        /// Chỉ đổi đòn trong trận, không đổi lực chiến gợi ý.
        /// </summary>
        public float[] VillainAtkLow = { 1f, 0.92f, 0.8f, 1.05f, 1.05f };
        public float[] VillainAtkHigh = { 1f, 0.8f, 0.7f, 0.95f, 0.95f };
        public float CounterAtk = 0.95f, EliteVillainAtk = 0.92f;

        /// <summary>
        /// Nhờn thường (từ Child) đòn nhẹ và chậm, đánh tay đôi hiền quá: đau hơn bấy nhiêu, theo giai đoạn. Dơi cắn rất dày (gần 2 giây một phát)
        /// nên chỉ thêm chút: nặng hơn nữa thì bot biết giữ cách vẫn thắng dễ mà người chơi dí sát lại thua (tầng 38 từng chỉ thắng 27 %).
        /// </summary>
        public float[] SlimeAtk = { 1f, 1.35f, 1.35f, 1.4f, 1.4f }, BatAtk = { 1f, 1.1f, 1f, 1.1f, 1.1f };

        /// <summary>
        /// Quái đánh tay đôi: máu × MonsterHpMul, công × MonsterAtkMul theo giai đoạn so với chỉ số chuẩn của tầng — quái ra đòn chậm, báo trước, dễ né hơn
        /// bé nhiễm bóng nên phải trâu + đau hơn mới ngang sức; bé nhỏ chưa có chiêu / khiên nên hệ số thấp hơn (đo bằng Tools/TowerBalance).
        /// MonsterHp / MonsterAtk nhân thêm (chỉnh nhanh).
        /// </summary>
        public float[] MonsterHpMul = { 1.5f, 1.9f, 2.2f, 2.4f, 2.6f };
        public float[] MonsterAtkMul = { 2.1f, 2.6f, 2.65f, 3.4f, 3.7f };
        public float MonsterHp = 1f, MonsterAtk = 1f;

        /// <summary>
        /// Sức đánh của đối thủ từng tầng × bấy nhiêu nữa (tầng 1..100, mỗi dòng 1 khối), nhân sau mọi hệ số trên. Bảng do `Tools/TowerBalance chinh` tự dò để bé chuẩn
        /// thắng đúng <see cref="TargetWin"/>: đổi luật trận hay số chiêu thì chạy lại rồi dán vào đây, không chỉnh tay.
        /// </summary>
        public float[] FloorAtk =
        {
            1.22f, 1.43f, 1.17f, 1.40f, 1.56f, 1.43f, 1.43f, 1.15f, 1.40f, 1.56f,
            1.59f, 0.98f, 1.46f, 0.71f, 1.46f, 1.37f, 1.37f, 0.86f, 1.28f, 1.25f,
            1.56f, 1.12f, 1.40f, 1.05f, 1.15f, 1.31f, 1.34f, 1.05f, 1.31f, 1.82f,
            1.49f, 1.31f, 1.43f, 1.22f, 1.40f, 1.40f, 1.40f, 1.37f, 1.34f, 2.17f,
            1.53f, 1.40f, 1.43f, 1.28f, 2.37f, 1.10f, 1.31f, 1.59f, 1.03f, 2.27f,
            1.12f, 1.34f, 1.20f, 1.20f, 1.17f, 1.12f, 1.00f, 1.07f, 1.10f, 1.28f,
            1.31f, 1.59f, 1.28f, 1.53f, 2.27f, 1.10f, 1.28f, 1.70f, 1.15f, 1.10f,
            1.34f, 1.56f, 1.40f, 1.86f, 1.37f, 1.17f, 1.28f, 1.53f, 1.10f, 1.28f,
            1.17f, 1.46f, 1.15f, 1.46f, 2.27f, 1.12f, 1.07f, 1.63f, 1.07f, 1.34f,
            1.07f, 1.86f, 1.34f, 1.56f, 1.37f, 1.17f, 1.34f, 2.17f, 1.12f, 1.22f,
        };

        /// <summary>Cửa thắng mong muốn của bé chuẩn (bot tay nghề 0,6) ở đầu / cuối từng giai đoạn; quái thường dễ thở hơn, tinh anh / trùm là bậc nhảy.</summary>
        public float[] WinFrom = { 0.97f, 0.92f, 0.9f, 0.88f, 0.86f }, WinTo = { 0.88f, 0.66f, 0.58f, 0.56f, 0.52f };
        public float MonsterEase = 0.1f, EliteStep = 0.06f, BossStep = 0.12f, LastBossWin = 0.3f;

        /// <summary>
        /// Tầng đầu cho người mới (Dat 27/12: "cân đối lại mức khó để người chơi làm quen ở những level đầu và tăng dần"): tới tầng EasyUntil người CÒN VỤNG
        /// (bot tay nghề EasySkill) cũng phải thắng được ít nhất <see cref="EasyWin"/>, máu đối thủ bớt đi còn EarlyHp ở tầng 1 rồi đầy dần tới tầng EarlyHpUntil.
        /// </summary>
        public const int EasyUntil = 31, EarlyHpUntil = 25;
        public const float EasySkill = 0.15f;
        public float EarlyHp = 0.7f;

        /// <summary>Cửa thắng ít nhất của người còn vụng ở tầng `n` (0 = không đòi).</summary>
        public float EasyWin(TowerFloor f)
        {
            if (f.Number > EasyUntil) return 0f;
            float w = 1.02f - 0.032f * f.Number;
            return Math.Max(0f, f.Boss ? w - 0.14f : f.Elite ? w - 0.07f : w);
        }

        /// <summary>Trận tinh anh / trùm: máu CẢ 2 bên × bấy nhiêu (đánh lâu hơn cho ra trận lớn, không đổi cửa thắng).</summary>
        public float EliteLong = 1.1f, BossLong = 1.3f;

        public float TargetWin(TowerFloor f)
        {
            if (f.Number == Floors) return LastBossWin;
            int s = (int)f.Stage;
            float w = WinFrom[s] + (WinTo[s] - WinFrom[s]) * StageProgress(f.Number);
            if (f.Boss) return w - BossStep;
            if (f.Elite) return w - EliteStep;
            return f.Monster ? Math.Min(0.97f, w + MonsterEase) : w;
        }

        /// <summary>Tay nghề bot theo giai đoạn chuẩn của tầng: đầu giai đoạn SkillLow → cuối giai đoạn SkillHigh; tinh anh / boss cộng thêm.</summary>
        public float[] SkillLow = { 0.15f, 0.2f, 0.25f, 0.3f, 0.35f };
        public float[] SkillHigh = { 0.35f, 0.45f, 0.5f, 0.55f, 0.62f };
        public float EliteSkill = 0.04f, BossSkill = 0.05f;

        /// <summary>Phải hạ đối thủ trong bấy nhiêu giây; hết giờ là thua dù bé còn nhiều máu hơn (22/12/2026, Dat chốt: trước đó chạy vòng câu giờ vẫn qua tầng).</summary>
        public float TimeLimit = 80f;

        /// <summary>Sao thứ 2: thắng còn ≥ bấy nhiêu máu. Sao thứ 3: thắng trong TimeTarget giây (thường / tinh anh / boss).</summary>
        public float TwoStarHp = 0.5f;
        public float NormalTime = 38f, EliteTime = 46f, BossTime = 55f;

        /// <summary>Thử thách: thắng trong bấy nhiêu giây / còn ≥ bấy nhiêu máu.</summary>
        public float TrialFastSeconds = 32f;
        public float TrialKeepHp = 0.6f;

        /// <summary>Coin thắng lần đầu = CoinsBase + CoinsPerFloor × tầng; tinh anh / boss × hệ số.</summary>
        public float CoinsBase = 2.5f, CoinsPerFloor = 0.12f, EliteCoins = 1.5f, BossCoins = 2.5f;   // 22/12 giảm: tháp là nguồn Coin lớn nhất (Docs/ECONOMY.md)

        /// <summary>Mỗi sao mới sau sao đầu thêm bấy nhiêu phần Coin lần đầu; đạt thử thách lần đầu thêm bấy nhiêu phần.</summary>
        public float NewStarCoins = 0.3f, TrialCoins = 0.5f;

        /// <summary>Đánh lại tầng đã qua: 1 + tầng / RepeatPer Coin, tối đa RepeatPerDay lần có thưởng mỗi ngày.</summary>
        public int RepeatPer = 12, RepeatPerDay = 15;

        /// <summary>Rương boss (lần đầu hạ boss khối b): BossChest + BossChestPerBlock × b. Rương sao (đủ StarChestNeed sao trong khối): tương tự.</summary>
        public int BossChest = 10, BossChestPerBlock = 4, StarChest = 8, StarChestPerBlock = 3, StarChestNeed = 24;

        public EvolutionStage StageOf(int floor)
        {
            int s = 0;
            for (int i = 0; i < StageStarts.Length; i++)
                if (floor >= StageStarts[i]) s = i;
            return (EvolutionStage)s;
        }

        /// <summary>0..1: tầng này đi được bao xa trong giai đoạn chuẩn của nó.</summary>
        public float StageProgress(int floor)
        {
            int s = (int)StageOf(floor);
            int lo = StageStarts[s], hi = s + 1 < StageStarts.Length ? StageStarts[s + 1] - 1 : Floors;
            return hi > lo ? (floor - lo) / (float)(hi - lo) : 0f;
        }
    }

    /// <summary>
    /// Sách tháp (GDD G53): 10 chủ đề × 10 tầng. Tầng sinh cố định theo số tầng (seed = số tầng), không đọc file lưu.
    /// Mỗi khối: tầng 1–4 thường, 5 tinh anh, 6 + 8–9 thường (từ khối 2 bé nhiễm bóng chọn hệ khắc bé mình), 7 thử thách, 10 boss.
    /// Quái ở tầng 2 / 4 / 8 (+ tinh anh khối chẵn), còn lại bé nhiễm bóng.
    /// </summary>
    public static class TowerBook
    {
        private static TowerTheme[] _themes;
        private static TowerFloor[] _floors;
        private static TowerConfig _cfg;

        public static TowerConfig Config => _cfg ?? (_cfg = new TowerConfig());

        public static IReadOnlyList<TowerTheme> Themes
        {
            get
            {
                Build();
                return _themes;
            }
        }

        public static IReadOnlyList<TowerFloor> Floors
        {
            get
            {
                Build();
                return _floors;
            }
        }

        /// <summary>Tầng số `number` (1..100).</summary>
        public static TowerFloor Get(int number)
        {
            if (number < 1 || number > TowerConfig.Floors) throw new ArgumentOutOfRangeException(nameof(number));
            Build();
            return _floors[number - 1];
        }

        public static TowerTheme ThemeOf(int number) => Get(number).Theme;

        /// <summary>Dựng lại với số liệu khác (test / Tools/TowerBalance). null = mặc định.</summary>
        public static void Rebuild(TowerConfig cfg = null)
        {
            _cfg = cfg ?? new TowerConfig();
            _themes = null;
            _floors = null;
            Build();
        }

        private static void Build()
        {
            if (_floors != null) return;
            TowerConfig c = Config;
            _themes = MakeThemes();
            _floors = new TowerFloor[TowerConfig.Floors];
            for (int n = 1; n <= TowerConfig.Floors; n++) _floors[n - 1] = MakeFloor(n, c);
        }

        private static TowerFloor MakeFloor(int n, TowerConfig c)
        {
            int block = (n - 1) / TowerConfig.BlockSize, k = (n - 1) % TowerConfig.BlockSize + 1;
            TowerTheme t = _themes[block];
            var rng = new SeededRandom((ulong)(n * 7919 + 13), 52UL);
            TowerFloorKind kind = k == 10 ? TowerFloorKind.Boss : k == 5 ? TowerFloorKind.Elite : k == 7 ? TowerFloorKind.Trial : TowerFloorKind.Normal;
            var f = new TowerFloor
            {
                Number = n, Block = block, InBlock = k, Kind = kind, Theme = t,
                Stage = c.StageOf(n),
                Style = (BotStyle)rng.Next(4),
            };
            float growth = 1f + c.StageRamp * c.StageProgress(n);
            f.StatFactor = c.BlockFactors[k - 1] * growth * c.StageBoost[(int)f.Stage];
            int si = (int)f.Stage;
            f.BotSkill = c.SkillLow[si] + (c.SkillHigh[si] - c.SkillLow[si]) * c.StageProgress(n);
            if (kind == TowerFloorKind.Elite) f.BotSkill += c.EliteSkill;
            if (kind == TowerFloorKind.Boss) f.BotSkill += c.BossSkill;
            f.BotSkill = Math.Min(0.97f, f.BotSkill);
            f.TimeTarget = kind == TowerFloorKind.Boss ? c.BossTime : kind == TowerFloorKind.Elite ? c.EliteTime : c.NormalTime;

            if (kind == TowerFloorKind.Boss)
            {
                TowerBossDef b = t.Boss;
                f.Monster = b.Monster;
                f.MonsterKind = b.Kind;
                f.Species = b.Species;
                f.Element = b.Element;
                f.Shifter = b.Shifter;
                f.HpFactor = (b.Monster ? c.MonsterBossHp : c.VillainBossHp) * b.HpMul;
                f.AtkFactor = b.AtkMul;
                f.Style = BotStyle.Aggressive;
                f.FoeName = b.Name;
                f.FoeTitle = b.Title;
            }
            else
            {
                f.Monster = k == 2 || k == 4 || k == 8 || (kind == TowerFloorKind.Elite && block % 2 == 0);
                f.MonsterKind = t.Monsters[rng.Next(t.Monsters.Length)];
                if (kind == TowerFloorKind.Elite && MonsterBook.Get(f.MonsterKind).Flying > 0f)   // đầu đàn bay khó đánh trúng quá: chọn loài đi bộ
                    foreach (MonsterKind mk in t.Monsters)
                        if (MonsterBook.Get(mk).Flying <= 0f)
                        {
                            f.MonsterKind = mk;
                            break;
                        }
                f.Species = t.Villains[rng.Next(t.Villains.Length)];
                f.Element = t.Elements[rng.Next(t.Elements.Length)];
                f.CounterPick = !f.Monster && block >= 1 && (k == 6 || k == 9);
                if (kind == TowerFloorKind.Elite) f.HpFactor = c.EliteHp;
                if (!f.Monster)
                    f.AtkFactor = (c.VillainAtkLow[si] + (c.VillainAtkHigh[si] - c.VillainAtkLow[si]) * c.StageProgress(n))
                                * (f.CounterPick && f.Stage >= EvolutionStage.Adult ? c.CounterAtk : 1f) * (kind == TowerFloorKind.Elite ? c.EliteVillainAtk : 1f);
                else if (kind == TowerFloorKind.Elite) f.AtkFactor = c.EliteMonsterAtk[si];
                else if (f.MonsterKind == MonsterKind.Slime) f.AtkFactor = c.SlimeAtk[si];
                else if (f.MonsterKind == MonsterKind.Bat) f.AtkFactor = c.BatAtk[si];
                if (kind == TowerFloorKind.Trial) f.Trial = TrialFor(block, n);
                f.FoeName = f.Monster ? MonsterBook.Get(f.MonsterKind).Name + (kind == TowerFloorKind.Elite ? " Đầu Đàn" : "")
                                      : VillainName(f.Species, rng) + (kind == TowerFloorKind.Elite ? " Tinh Anh" : "");
                f.FoeTitle = kind == TowerFloorKind.Elite ? "Tinh anh " + t.Name : kind == TowerFloorKind.Trial ? "Thử thách" : t.Name;
            }
            if (n < TowerConfig.EarlyHpUntil) f.HpFactor *= c.EarlyHp + (1f - c.EarlyHp) * (n - 1) / (TowerConfig.EarlyHpUntil - 1f);
            if (n <= c.FloorAtk.Length) f.AtkFactor *= c.FloorAtk[n - 1];
            if (f.Stage < EvolutionStage.Child && !f.Monster) f.Element = BattleElement.None;   // Baby chưa có hệ
            if (f.Monster)
            {
                MonsterDef m = MonsterBook.Get(f.MonsterKind);
                bool own = f.Boss && (t.Boss.Weak != BattleElement.None || t.Boss.Resist != BattleElement.None);
                f.Weak = own ? t.Boss.Weak : m.Weak;
                f.Resist = own ? t.Boss.Resist : m.Resist;
            }
            float coins = c.CoinsBase + c.CoinsPerFloor * n;
            if (kind == TowerFloorKind.Elite) coins *= c.EliteCoins;
            if (kind == TowerFloorKind.Boss) coins *= c.BossCoins;
            f.Coins = (int)Math.Round(coins);
            return f;
        }

        /// <summary>Thử thách xoay vòng theo khối; "không dùng khiên" chỉ khi bé chuẩn đã có khiên (Teen trở lên).</summary>
        private static TowerTrial TrialFor(int block, int floor)
        {
            switch (block % 3)
            {
                case 0: return TowerTrial.Fast;
                case 1: return TowerTrial.KeepHp;
                default: return Config.StageOf(floor) >= EvolutionStage.Adult ? TowerTrial.NoGuard : TowerTrial.Fast;   // khiên hệ mở từ Adult (G58)
            }
        }

        private static readonly string[] Villainy = { "Bóng Đêm", "Mắt Đỏ", "Nanh Độc", "Gai Đen", "Hắc Ám", "Nhiễm Bóng" };

        private static string VillainName(Species s, IRandom rng) => SpeciesCatalog.Get(s).Name + " " + Villainy[rng.Next(Villainy.Length)];

        public static string TrialText(TowerTrial t, TowerConfig c = null)
        {
            c = c ?? Config;
            switch (t)
            {
                case TowerTrial.Fast: return "Thắng trong " + (int)c.TrialFastSeconds + " giây";
                case TowerTrial.KeepHp: return "Thắng còn từ " + (int)Math.Round(c.TrialKeepHp * 100f) + "% máu";
                case TowerTrial.NoGuard: return "Thắng không dùng khiên hệ";
                default: return "";
            }
        }

        private static TowerTheme[] MakeThemes()
        {
            BattleElement Fire = BattleElement.Fire, Water = BattleElement.Water, Light = BattleElement.Light, Steel = BattleElement.Steel, Shadow = BattleElement.Shadow;
            return new[]
            {
                new TowerTheme
                {
                    Index = 0, Name = "Rừng Nấm", Arena = 1, Hazard = DuelHazard.Spores, HazardName = "Nấm độc",
                    Blurb = "Chân tháp chìm trong rừng nấm phát sáng. Bóng Đêm bắt đầu từ đây.",
                    HazardHint = "Nấm độc sắp nổ bào tử: vuốt ra khỏi vòng tím!",
                    Monsters = new[] { MonsterKind.Mushroom, MonsterKind.Slime }, Villains = new[] { Species.Rabbit, Species.Cat, Species.Chicken },
                    Elements = new[] { Fire, Shadow, Light },
                    Boss = new TowerBossDef { Name = "Chúa Nấm Bóng Đêm", Title = "Boss Rừng Nấm", Monster = true, Kind = MonsterKind.MushroomKing, AtkMul = 0.78f },
                },
                new TowerTheme
                {
                    Index = 1, Name = "Hồ Sương Mù", Arena = 2, Hazard = DuelHazard.Fog, HazardName = "Sương mù",
                    Blurb = "Mặt hồ phủ sương dày. Đối thủ khuất trong sương — đứng gần mới thấy nhau.",
                    HazardHint = "Sương dày: đối thủ ở xa bị che khuất — vẽ hình Vồ để lao tới!",
                    Monsters = new[] { MonsterKind.Slime, MonsterKind.Bat }, Villains = new[] { Species.Turtle, Species.Fox, Species.Sparrow },
                    Elements = new[] { Water, Shadow, Light },
                    Boss = new TowerBossDef { Name = "Vua Nhờn Sương", Title = "Boss Hồ Sương Mù", Monster = true, Kind = MonsterKind.KingSlime, AtkMul = 0.92f },
                },
                new TowerTheme
                {
                    Index = 2, Name = "Đồi Cỏ Gió", Arena = 0, Hazard = DuelHazard.Wind, HazardName = "Gió lốc",
                    Blurb = "Đồi cỏ lộng gió giữa tháp. Gió thổi lệch cả 2 bé — tận dụng để né.",
                    HazardHint = "Thấy mũi tên gió là gió sắp đẩy lệch: vuốt ngược chiều gió!",
                    Monsters = new[] { MonsterKind.Boar, MonsterKind.Bat }, Villains = new[] { Species.Dog, Species.Rabbit, Species.Eagle },
                    Elements = new[] { Light, Fire, Steel },
                    Boss = new TowerBossDef { Name = "Thủ Lĩnh Heo Rừng", Title = "Boss Đồi Cỏ Gió", Monster = true, Kind = MonsterKind.BoarChief, AtkMul = 0.72f },
                },
                new TowerTheme
                {
                    Index = 3, Name = "Hang Pha Lê", Arena = 4, Hazard = DuelHazard.Crystals, HazardName = "Cột pha lê",
                    Blurb = "Hang sâu lấp lánh pha lê. Cột pha lê chặn đường và bật đạn lại.",
                    HazardHint = "Vuốt ra sau cột pha lê để tránh đạn — đạn chạm cột sẽ bật lại!",
                    Monsters = new[] { MonsterKind.Golem, MonsterKind.Bat }, Villains = new[] { Species.Fox, Species.Snake, Species.Cat },
                    Elements = new[] { Light, Steel, Shadow },
                    Boss = new TowerBossDef { Name = "Người Đá Pha Lê", Title = "Boss Hang Pha Lê", Monster = true, Kind = MonsterKind.CrystalGolem, AtkMul = 0.67f },
                },
                new TowerTheme
                {
                    Index = 4, Name = "Núi Lửa", Arena = 3, Hazard = DuelHazard.Lava, HazardName = "Dung nham",
                    Blurb = "Miệng núi lửa sôi sùng sục. Dung nham trào lên thành vũng nóng.",
                    HazardHint = "Dung nham sắp trào chỗ vòng cam: vuốt ra ngay!",
                    Monsters = new[] { MonsterKind.Golem, MonsterKind.Boar }, Villains = new[] { Species.Tiger, Species.Dragon, Species.Dog },
                    Elements = new[] { Fire, Steel },
                    Boss = new TowerBossDef { Name = "Người Đá Dung Nham", Title = "Boss Núi Lửa", Monster = true, Kind = MonsterKind.StoneGolem, AtkMul = 1.05f, Weak = Water, Resist = Fire },
                },
                new TowerTheme
                {
                    Index = 5, Name = "Đầm Lầy Độc", Arena = 5, Hazard = DuelHazard.Swamp, HazardName = "Vũng lầy",
                    Blurb = "Đầm lầy sủi bọt độc. Lội qua vũng lầy là chạy chậm hẳn.",
                    HazardHint = "Vũng lầy làm chậm: vuốt ra chỗ khô cho bé đánh nhanh!",
                    Monsters = new[] { MonsterKind.Mushroom, MonsterKind.Slime }, Villains = new[] { Species.Snake, Species.Turtle, Species.Chicken },
                    Elements = new[] { Water, Shadow },
                    Boss = new TowerBossDef { Name = "Rắn Độc Nhiễm Bóng", Title = "Boss Đầm Lầy Độc", Species = Species.Snake, Element = Shadow, AtkMul = 0.86f },
                },
                new TowerTheme
                {
                    Index = 6, Name = "Đồng Tuyết", Arena = 6, Hazard = DuelHazard.Ice, HazardName = "Mặt băng",
                    Blurb = "Cánh đồng băng giá. Chạy trên băng trơn: có đà, khó dừng.",
                    HazardHint = "Băng trơn: vuốt xong bé còn trượt thêm một đoạn!",
                    Monsters = new[] { MonsterKind.Golem, MonsterKind.Boar }, Villains = new[] { Species.Bear, Species.Fox, Species.Rabbit },
                    Elements = new[] { Water, Light, Steel },
                    Boss = new TowerBossDef { Name = "Gấu Băng Nhiễm Bóng", Title = "Boss Đồng Tuyết", Species = Species.Bear, Element = Water, AtkMul = 0.87f },
                },
                new TowerTheme
                {
                    Index = 7, Name = "Sa Mạc Cát", Arena = 7, Hazard = DuelHazard.Quicksand, HazardName = "Cát lún",
                    Blurb = "Sa mạc nắng cháy giữa tháp. Hố cát lún mở ra hút mọi thứ vào giữa.",
                    HazardHint = "Hố cát lún sắp mở chỗ vòng vàng: vuốt ra trước khi bị hút!",
                    Monsters = new[] { MonsterKind.Boar, MonsterKind.Golem }, Villains = new[] { Species.Eagle, Species.Snake, Species.Dog },
                    Elements = new[] { Fire, Light, Steel },
                    Boss = new TowerBossDef { Name = "Đại Bàng Bão Cát", Title = "Boss Sa Mạc Cát", Species = Species.Eagle, Element = Fire },
                },
                new TowerTheme
                {
                    Index = 8, Name = "Thành Cổ Bóng Tối", Arena = 8, Hazard = DuelHazard.Darkness, HazardName = "Bóng tối",
                    Blurb = "Thành cổ chìm trong bóng tối, chỉ còn vài ngọn đèn. Đứng trong ánh đèn để đánh mạnh hơn.",
                    HazardHint = "Vuốt vào vầng đèn vàng: đòn mạnh hơn!",
                    Monsters = new[] { MonsterKind.Bat, MonsterKind.Golem }, Villains = new[] { Species.Cat, Species.Tiger, Species.Fox },
                    Elements = new[] { Shadow, Steel },
                    Boss = new TowerBossDef { Name = "Hiệp Sĩ Bóng", Title = "Boss Thành Cổ", Species = Species.Dragon, Element = Shadow, AtkMul = 0.86f },
                },
                new TowerTheme
                {
                    Index = 9, Name = "Đỉnh Tháp Sấm", Arena = 9, Hazard = DuelHazard.Lightning, HazardName = "Sét",
                    Blurb = "Đỉnh tháp giữa mây giông. Chúa Tể Bóng Đêm chờ ở tầng 100.",
                    HazardHint = "Sét đánh xuống chỗ bé đứng: thấy vòng trắng là vuốt!",
                    Monsters = new[] { MonsterKind.Golem, MonsterKind.Bat, MonsterKind.Boar }, Villains = new[] { Species.Dragon, Species.Tiger, Species.Eagle, Species.Bear },
                    Elements = new[] { Fire, Water, Light, Steel, Shadow },
                    Boss = new TowerBossDef { Name = "Chúa Tể Bóng Đêm", Title = "Boss cuối tháp", Species = Species.Dragon, Element = Shadow, Shifter = true, AtkMul = 0.92f },
                },
            };
        }
    }
}
