using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using PawFit.Core;
using PawFit.Pet;

namespace PawFit.Tools
{
    /// <summary>
    /// Xuất bản vẽ kỹ thuật (Phase 19) ra JSON cho Blender: 5 bộ test (Adult + Baby) + mỗi loài 1 con (biến thể 0, Adult, mỗi loài 1 hệ).
    /// Toạ độ giữ nguyên quy ước Unity (mét, +Y lên, +Z hướng mặt; góc Euler độ, thứ tự Z → X → Y).
    /// </summary>
    public static class Program
    {
        public static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--doc")   // bảng Markdown cho Docs/SPECIES_SPEC.md (lấy thẳng từ danh mục => luôn khớp code)
            {
                Doc(args.Length > 1 ? args[1] : null);
                return 0;
            }
            string outDir = args.Length > 0 ? args[0] : "species_json";
            Directory.CreateDirectory(outDir);
            var cfg = GameConfig.CreateDefault().Stats;
            var index = new List<string>();
            foreach (SpeciesTestSets.Set s in SpeciesTestSets.All)
            {
                Write(outDir, s.File, SpeciesTestSets.Blueprint(s, EvolutionStage.Adult, cfg), index);
                Write(outDir, s.File + "_baby", SpeciesTestSets.Blueprint(s, EvolutionStage.Baby, cfg), index);
            }
            foreach (SpeciesDef d in SpeciesCatalog.All)
            {
                PetDna dna = DnaGenerator.Random(new SeededRandom(500 + (ulong)d.Id), 1, d.Id, 0);
                AdultForm form = SpeciesForms.Elements[(int)d.Id % 5];   // Phase 20: hệ do tiến hóa quyết định — xem trước mỗi loài 1 hệ khác nhau
                SpeciesBlueprint bp = BlueprintBuilder.Build(dna, EvolutionStage.Adult, form, SpeciesTestSets.ShapeFor(dna, EvolutionStage.Adult, form, cfg));
                Write(outDir, "all_" + ((int)d.Id).ToString("00") + "_" + d.Id.ToString().ToLowerInvariant(), bp, index);
            }
            File.WriteAllText(Path.Combine(outDir, "index.json"), JsonConvert.SerializeObject(index, Formatting.Indented));
            Console.WriteLine("Đã xuất " + index.Count + " bản vẽ vào " + outDir);
            return 0;
        }

        private static void Write(string dir, string file, SpeciesBlueprint b, List<string> index)
        {
            var bones = new List<object>();
            foreach (BoneSpec x in b.Bones) bones.Add(new { name = x.Name, parent = x.Parent, pos = V(x.Pos) });
            var parts = new List<object>();
            foreach (PartSpec p in b.Parts)
                parts.Add(new { name = p.Name, bone = p.Bone, shape = p.Shape.ToString(), pos = V(p.Pos), euler = V(p.Euler), size = V(p.Size), color = b.Color(p.Color), slot = p.Color.ToString(), glow = p.Glow, fx = p.Fx });
            var colors = new Dictionary<string, string>();
            foreach (KeyValuePair<ColorSlot, string> kv in b.Colors) colors[kv.Key.ToString()] = kv.Value;
            var json = new
            {
                file,
                name = b.Name,
                species = b.Species.ToString(),
                plan = b.Plan.ToString(),
                stage = b.Stage.ToString(),
                element = b.Element.ToString(),
                heads = b.Heads,
                scale = b.Scale,
                headTop = b.HeadTopY,
                shape = new { muscle = b.Shape.Muscle, bulk = b.Shape.Bulk, slim = b.Shape.Slim },
                features = b.Features.ToString(),
                required = SpeciesBones.Required(b.Plan),
                colors,
                bones,
                parts,
            };
            File.WriteAllText(Path.Combine(dir, file + ".json"), JsonConvert.SerializeObject(json, Formatting.Indented));
            index.Add(file);
            Console.WriteLine(file + ": " + b.Name + " · " + b.Bones.Count + " xương · " + b.Parts.Count + " bộ phận · " + b.Shape);
        }

        private static string F(float v) => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');

        private static void Doc(string path)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("### Bảng loài (tự sinh: `dotnet run --project Tools/SpeciesPreview -- --doc`)");
            sb.AppendLine();
            sb.AppendLine("| Loài | Dáng thân | Di chuyển | Độ hiếm (nở) | Hệ số Máu / Công / Thủ / Tốc | Đòn nhanh · mạnh · bổ xuống | Kiểu đòn (nhanh / mạnh / bổ / chiêu hệ / Tuyệt chiêu) | Thủ | Ăn | Tập tính |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|");
            int total = 0;
            foreach (SpeciesDef d in SpeciesCatalog.All) total += d.Weight;
            foreach (SpeciesDef d in SpeciesCatalog.All)
            {
                StatMul m = d.Stats;
                sb.AppendLine($"| {d.Name} | {d.Plan} | {d.Move} | {SpeciesCatalog.RarityName(d.Rarity)} ({F(100f * d.Weight / total)}%) | {F(m.Hp)} / {F(m.Atk)} / {F(m.Def)} / {F(m.Spd)} | " +
                              $"{d.QuickName} · {d.HeavyName} · {d.DiveName} | {d.Quick} / {d.Heavy} / {d.Dive} / {d.Cast} / {d.Ultimate} | {d.Defense} | {d.Eat} | {string.Join(", ", d.Idles)} |");
            }
            sb.AppendLine();
            sb.AppendLine("### Đặc trưng đánh theo loài (CombatTraits; biến thể có số riêng ghi ở bảng biến thể)");
            sb.AppendLine();
            sb.AppendLine("| Loài | Nhát / đòn nhanh (tổng sức) | Mạnh × / Bổ × | Sát thương theo thời gian | Choáng (đòn mạnh) | Thủ: nhận × / dội lại | Nhảy lâu × / Né lại × / Bay né |");
            sb.AppendLine("|---|---|---|---|---|---|---|");
            foreach (SpeciesDef d in SpeciesCatalog.All) sb.AppendLine(TraitRow(d.Name, d.Combat));
            sb.AppendLine();
            sb.AppendLine("### Biến thể (gene Variant 3 bit)");
            sb.AppendLine();
            sb.AppendLine("| Loài | # | Kiểu lông / dòng | Dòng máu | Độ hiếm (trong loài) | Nét đặc biệt | Màu lúc bé chính / phụ / nhấn | Giới thiệu |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|");
            foreach (SpeciesDef d in SpeciesCatalog.All)
            {
                int w = 0;
                foreach (SpeciesVariant v in d.Variants) w += v.Weight;
                foreach (SpeciesVariant v in d.Variants)
                    sb.AppendLine($"| {d.Name} | {v.Index} | {v.Name} | {v.Bloodline ?? "—"} | " +
                                  $"{SpeciesCatalog.RarityName(v.Rarity)} ({F(100f * v.Weight / w)}%) | {v.Features} | " +
                                  $"{v.Main ?? "bảng màu loài"} / {v.Second ?? "—"} / {v.Accent ?? "—"} | {v.Blurb}{(v.Combat != null ? " **Đánh riêng:** " + TraitText(v.Combat) : "")} |");
            }
            sb.AppendLine();
            sb.AppendLine("### Dạng Loài × Hệ (Phase 20: hệ do tiến hóa quyết định; ★ = loài đã làm đẹp trọn: model da bọc xương + bộ chiêu riêng)");
            sb.AppendLine();
            sb.AppendLine("| Loài | Lửa | Nước | Ánh Sáng | Thép | Bóng Tối |");
            sb.AppendLine("|---|---|---|---|---|---|");
            foreach (SpeciesDef d in SpeciesCatalog.All)
                sb.AppendLine($"| {d.Name}{(SpeciesForms.IsShowcase(d.Id) ? " ★" : "")} | {string.Join(" | ", SpeciesForms.NamesOf(d.Id))} |");
            if (path != null) File.WriteAllText(path, sb.ToString());
            else Console.Write(sb.ToString());
        }

        private static string TraitRow(string name, CombatTraits t) =>
            $"| {name} | {t.QuickHits} ({F(t.QuickTotal)}) | {F(t.HeavyMul)} / {F(t.DiveMul)} | " +
            (t.QuickDotChance > 0f || t.HeavyDotChance > 0f
                ? $"{t.Dot}: nhanh {F(100f * t.QuickDotChance)}%, mạnh {F(100f * t.HeavyDotChance)}% · {F(t.DotPerSecond)}×/giây · {F(t.DotSeconds)} giây"
                : "—") +
            $" | {(t.HeavyStunChance > 0f ? F(100f * t.HeavyStunChance) + "% · " + F(t.StunSeconds) + " giây" : "—")} | {F(t.GuardTaken)} / {F(100f * t.GuardReflect)}% | " +
            $"{F(t.AirTime)} / {F(t.DodgeCooldown)} / {F(100f * t.FlyEvade)}% |";

        private static string TraitText(CombatTraits t) =>
            $"{t.QuickHits} nhát (×{F(t.QuickTotal)}), bổ ×{F(t.DiveMul)}" + (t.QuickDotChance > 0f ? $", {F(100f * t.QuickDotChance)}% {t.Dot}" : "") +
            (t.HeavyStunChance > 0f ? $", {F(100f * t.HeavyStunChance)}% choáng" : "");

        private static float[] V(System.Numerics.Vector3 v) => new[] { Round(v.X), Round(v.Y), Round(v.Z) };

        private static float Round(float f) => (float)Math.Round(f, 4);
    }
}
