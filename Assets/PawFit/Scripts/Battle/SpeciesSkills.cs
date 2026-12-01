using System;
using System.Collections.Generic;
using PawFit.Pet;

namespace PawFit.Battle
{
    /// <summary>
    /// Phase 19: chữ mô tả đòn / thế thủ theo loài (C# thuần) cho sổ chiêu, sân tập, thẻ thú, HUD trận.
    /// Số liệu thật nằm ở <see cref="SpeciesCatalog"/> (đặc trưng đánh) + BattleSimulation (cách tính).
    /// </summary>
    public static class SpeciesSkills
    {
        public static string DotName(DotKind k)
        {
            switch (k)
            {
                case DotKind.Poison: return "trúng độc";
                case DotKind.Frost: return "đóng băng";
                case DotKind.Fire: return "bỏng lửa";
                default: return "chảy máu";
            }
        }

        public static string DefenseName(DefenseStyle d)
        {
            switch (d)
            {
                case DefenseStyle.FeatherShield: return "Khiên lông vũ";
                case DefenseStyle.WingWrap: return "Cánh che thân";
                case DefenseStyle.ShellGuard: return "Rụt vào mai";
                case DefenseStyle.ScaleHarden: return "Vảy hóa đá";
                case DefenseStyle.HideArmor: return "Da dày như giáp";
                default: return "Dựng lông giáp";
            }
        }

        /// <summary>Đặc trưng đánh của bộ chiêu (null = không theo loài).</summary>
        public static CombatTraits Traits(BattleKit k) => k.HasSpecies ? SpeciesCatalog.CombatOf((Species)k.Species, k.Variant) : null;

        public static string QuickName(BattleKit k) => k.SpeciesDef?.QuickName ?? "Cắn";
        public static string HeavyName(BattleKit k) => k.SpeciesDef?.HeavyName ?? "Húc";
        public static string DiveName(BattleKit k) => k.SpeciesDef?.DiveName ?? "Bổ xuống";

        /// <summary>Phần thêm của đòn nhanh theo loài: "3 nhát liền, 35% trúng độc". Trống = không có gì riêng.</summary>
        public static string QuickExtra(BattleKit k)
        {
            CombatTraits t = Traits(k);
            if (t == null) return "";
            var parts = new List<string>();
            if (t.QuickHits > 1) parts.Add(t.QuickHits + " nhát liền");
            if (t.QuickDotChance > 0f) parts.Add(Pct(t.QuickDotChance) + " " + DotName(t.Dot));
            return string.Join(", ", parts);
        }

        /// <summary>Phần thêm của đòn mạnh theo loài: "mạnh ×1.15, 15% làm choáng".</summary>
        public static string HeavyExtra(BattleKit k)
        {
            CombatTraits t = Traits(k);
            if (t == null) return "";
            var parts = new List<string>();
            if (t.HeavyMul > 1.001f) parts.Add("mạnh ×" + t.HeavyMul.ToString("0.##"));
            if (t.HeavyStunChance > 0f) parts.Add(Pct(t.HeavyStunChance) + " làm choáng");
            if (t.HeavyDotChance > 0f) parts.Add(Pct(t.HeavyDotChance) + " " + DotName(t.Dot));
            return string.Join(", ", parts);
        }

        public static string DiveExtra(BattleKit k)
        {
            CombatTraits t = Traits(k);
            return t != null && t.DiveMul > 1.001f ? "mạnh ×" + t.DiveMul.ToString("0.##") : "";
        }

        /// <summary>Thế thủ theo loài: tên + tác dụng ("Rụt vào mai: chặn thêm 40%, dội lại 25% đòn").</summary>
        public static string DefenseText(BattleKit k)
        {
            SpeciesDef d = k.SpeciesDef;
            CombatTraits t = Traits(k);
            if (d == null || t == null) return "";
            var parts = new List<string>();
            if (t.GuardTaken < 0.999f) parts.Add("chặn thêm " + Pct(1f - t.GuardTaken));
            if (t.GuardReflect > 0f) parts.Add("dội lại " + Pct(t.GuardReflect) + " đòn");
            if (t.FlyEvade > 0f) parts.Add(Pct(t.FlyEvade) + " bay vút né đòn nhanh");
            if (t.AirTime > 1.001f) parts.Add("nhảy lâu hơn");
            if (t.DodgeCooldown < 0.999f) parts.Add("né lại nhanh");
            else if (t.DodgeCooldown > 1.001f) parts.Add("né lại chậm");
            return DefenseName(d.Defense) + (parts.Count > 0 ? ": " + string.Join(", ", parts) : "");
        }

        /// <summary>1 dòng tóm tắt lối đánh của loài cho thẻ thú / màn VS: "Hổ · Cào đôi (2 nhát liền, 20% chảy máu) · Vồ mồi (mạnh ×1.08)".</summary>
        public static string StyleLine(BattleKit k)
        {
            SpeciesDef d = k.SpeciesDef;
            if (d == null) return "";
            string q = QuickExtra(k), h = HeavyExtra(k);
            return d.Name + " · " + d.QuickName + (q.Length > 0 ? " (" + q + ")" : "") + " · " + d.HeavyName + (h.Length > 0 ? " (" + h + ")" : "");
        }

        private static string Pct(float v) => Math.Round(v * 100f) + "%";
    }
}
