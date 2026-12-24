using System;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Battle
{
    /// <summary>Trận 1 tầng tháp đã dựng: mô phỏng (bé mình = bên 0) + điều khiển đối thủ + đối thủ trông thế nào.</summary>
    public sealed class TowerFight
    {
        public TowerFloor Floor;
        public DuelSimulation Sim;

        /// <summary>Điều khiển bên 1: VillainBot cho bé nhiễm bóng; quái tự ra đòn (lệnh bị bỏ qua).</summary>
        public IDuelController Foe;

        /// <summary>Bé nhiễm bóng: bộ chiêu (hệ đã chọn — có thể là hệ khắc bé mình) + loài hiện hình. Quái: Kit trống.</summary>
        public BattleKit FoeKit;
        public Species FoeSpecies;
        public BattleElement FoeElement => FoeKit.Element;
        public bool Monster => Floor.Monster;
    }

    /// <summary>
    /// Dựng trận 1 tầng (C# thuần, test được): đối thủ theo sách tháp, chỉ số theo tầng, luật bãi theo chủ đề.
    /// Bé nhiễm bóng tầng "chọn hệ khắc" lấy hệ khắc hệ bé mình; chưa mở nhiều loài thì hiện hình mèo (chỉ có model mèo).
    /// </summary>
    public static class TowerFights
    {
        /// <summary>Hệ khắc được `mine` (Nước khắc Lửa...). Bé mình chưa có hệ thì giữ `fallback`.</summary>
        public static BattleElement CounterOf(BattleElement mine, BattleElement fallback)
        {
            if (mine == BattleElement.None) return fallback;
            for (int e = 1; e <= 5; e++)
                if (DuelElements.Beats((BattleElement)e) == mine) return (BattleElement)e;
            return fallback;
        }

        /// <summary>
        /// Tên đối thủ hiển thị: tầng bé nhiễm bóng ghi tên theo loài ("Cáo Hắc Ám"), nhưng bản chỉ có Mèo (allSpecies tắt) thì đối thủ
        /// là Mèo — đổi chữ loài ở đầu tên cho khớp hình. Tên riêng của trùm / quái giữ nguyên.
        /// </summary>
        public static string FoeNameFor(TowerFloor f, bool allSpecies)
        {
            if (f == null || string.IsNullOrEmpty(f.FoeName) || f.Monster || allSpecies || f.Species == Species.Cat) return f?.FoeName;
            string sp = SpeciesCatalog.Get(f.Species).Name, cat = SpeciesCatalog.Get(Species.Cat).Name;
            return f.FoeName.StartsWith(sp + " ", StringComparison.OrdinalIgnoreCase) ? cat + f.FoeName.Substring(sp.Length) : f.FoeName;
        }

        /// <summary>Hệ đối thủ sẽ mang khi bé mình hệ `mine` (tầng khắc hệ chọn theo bé; Baby chưa có hệ; quái không hệ).</summary>
        public static BattleElement FoeElementFor(TowerFloor f, BattleElement mine)
        {
            if (f.Monster || f.Stage == EvolutionStage.Baby) return BattleElement.None;
            return f.CounterPick ? CounterOf(mine, f.Element) : f.Element;
        }

        public static TowerFight Build(TowerFloor f, HunterStats me, BattleKit myKit, PetStats foe, ulong seed,
                                       DuelConfig cfg = null, TowerConfig tc = null, bool allSpecies = false)
        {
            tc = tc ?? TowerBook.Config;
            if (cfg == null)
            {
                cfg = new DuelConfig { DurationSeconds = tc.TimeLimit };
                cfg.HpScale *= f.Boss ? tc.BossLong : f.Elite ? tc.EliteLong : 1f;   // trận trùm dài hơn cho cả 2 bên
            }
            cfg.TimeoutLoser = 0;
            cfg.Hazard = f.Theme != null ? f.Theme.Hazard : DuelHazard.None;
            HunterStats fs = HunterStats.From(foe);
            fs.Atk *= f.AtkFactor;   // chỉ đổi đòn trong trận, không đổi lực chiến ghi trên bản đồ
            var fight = new TowerFight { Floor = f };
            if (f.Monster)
            {
                int st = Math.Max(0, Math.Min(tc.MonsterHpMul.Length - 1, (int)f.Stage));
                fs.Hp *= tc.MonsterHpMul[st] * tc.MonsterHp;
                fs.Atk *= tc.MonsterAtkMul[st] * tc.MonsterAtk;
                fight.Sim = new DuelSimulation(me, myKit, new DuelMonsterSpec { Kind = f.MonsterKind, Stats = fs, Elite = f.Elite, Weak = f.Weak, Resist = f.Resist }, seed, cfg);
                fight.Foe = new LocalController();
                fight.FoeKit = new BattleKit(BattleElement.None, (int)f.Stage);
                fight.FoeSpecies = Species.Cat;
                return fight;
            }
            BattleElement e = FoeElementFor(f, myKit.Element);   // Baby chưa có hệ
            Species sp = allSpecies ? f.Species : Species.Cat;
            fight.FoeSpecies = sp;
            fight.FoeKit = new BattleKit(e, (int)f.Stage, (int)sp, 0);
            fight.Sim = new DuelSimulation(me, fs, myKit, fight.FoeKit, seed, cfg);
            if (f.Boss) fight.Sim.SetBoss(1, f.Shifter ? DuelBossKind.Shifter : DuelBossKind.Villain);
            if (f.Boss || f.Elite) fight.Sim.SetCornerBreak(1);
            fight.Foe = new VillainBot(f.BotSkill, seed * 7 + 3, f.Style);
            return fight;
        }
    }
}
