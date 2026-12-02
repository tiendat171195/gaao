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
            if (args.Length > 0 && args[0] == "--sculpt")   // Phase 20: lưới da liền (PLY màu đỉnh + JSON mắt / xương) cho Blender dựng ảnh xem trước
            {
                Sculpts(args.Length > 1 ? args[1] : "sculpt_out", args.Length > 2 ? args[2] : "all");
                return 0;
            }
            if (args.Length > 0 && args[0] == "--motion")   // Phase 20.4: tư thế chuyển động theo kịch bản (đi, vồ, cào, bay, trườn, ngủ...)
            {
                MotionPreview.Run(args.Length > 1 ? args[1] : "motion_out", args.Length > 2 ? args[2] : "all");
                return 0;
            }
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

        /// <summary>Xuất thân da liền: bộ test (Adult + Baby) + đủ 5 dạng hệ của mỗi loài đã làm đẹp. `which` = all / test / tên loài (cat, tiger...).</summary>
        private static void Sculpts(string outDir, string which)
        {
            Directory.CreateDirectory(outDir);
            var index = new List<object>();
            var jobs = new List<(string file, PetDna dna, EvolutionStage stage, AdultForm form, string label)>();
            foreach (SpeciesTestSets.Set t in SpeciesTestSets.All)
            {
                if (!SpeciesSculpt.Has(t.Species) || (which != "all" && which != "test" && which != t.Species.ToString().ToLowerInvariant())) continue;
                PetDna d = SpeciesTestSets.Dna(t);
                jobs.Add((t.File, d, EvolutionStage.Adult, t.Element, t.Name));
                jobs.Add((t.File + "_baby", d, EvolutionStage.Baby, AdultForm.None, SpeciesCatalog.NameOf(d) + " (Baby)"));
            }
            if (which != "test")
                foreach (Species sp in SpeciesForms.ShowcaseSpecies)
                {
                    if (!SpeciesSculpt.Has(sp) || (which != "all" && which != sp.ToString().ToLowerInvariant())) continue;
                    PetDna d = DnaGenerator.Random(new SeededRandom(700 + (ulong)sp), 1, sp, 0);
                    foreach (AdultForm f in SpeciesForms.Elements)
                        jobs.Add((sp.ToString().ToLowerInvariant() + "_" + f.ToString().ToLowerInvariant(), d, EvolutionStage.Adult, f, SpeciesForms.Get(sp, f).Name));
                    for (int v = 0; v < SpeciesCatalog.Get(sp).Variants.Length; v++)
                    {
                        PetDna dv = DnaGenerator.Random(new SeededRandom(900 + (ulong)sp * 10 + (ulong)v), 1, sp, v);
                        jobs.Add((sp.ToString().ToLowerInvariant() + "_coat" + v, dv, EvolutionStage.Child, AdultForm.None, SpeciesCatalog.NameOf(dv) + " (Child)"));
                    }
                }
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var j in jobs)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                SculptSpec spec = SpeciesSculpt.For(j.dna, j.stage, j.form);
                SculptMesh m = Sculptor.Build(spec);
                sw.Stop();
                if (Environment.GetEnvironmentVariable("PAWFIT_POSE") == "1") m = TestPose(m);   // kiểm tra da bọc xương: tư thế thử
                var sb = new System.Text.StringBuilder();
                sb.Append("ply\nformat ascii 1.0\nelement vertex ").Append(m.VertexCount)
                  .Append("\nproperty float x\nproperty float y\nproperty float z\nproperty float nx\nproperty float ny\nproperty float nz\n")
                  .Append("property uchar red\nproperty uchar green\nproperty uchar blue\nproperty uchar alpha\nproperty float s\nproperty float t\n")
                  .Append("element face ").Append(m.TriangleCount).Append("\nproperty list uchar int vertex_indices\nend_header\n");
                for (int i = 0; i < m.VertexCount; i++)
                {
                    System.Numerics.Vector3 p = m.Positions[i], n = m.Normals[i];
                    System.Numerics.Vector4 c = m.Colors[i], su = m.Surface[i];
                    sb.Append(p.X.ToString("0.#####", inv)).Append(' ').Append(p.Y.ToString("0.#####", inv)).Append(' ').Append(p.Z.ToString("0.#####", inv)).Append(' ')
                      .Append(n.X.ToString("0.###", inv)).Append(' ').Append(n.Y.ToString("0.###", inv)).Append(' ').Append(n.Z.ToString("0.###", inv)).Append(' ')
                      .Append((int)(c.X * 255f + 0.5f)).Append(' ').Append((int)(c.Y * 255f + 0.5f)).Append(' ').Append((int)(c.Z * 255f + 0.5f)).Append(' ').Append((int)(c.W * 255f + 0.5f)).Append(' ')
                      .Append(su.X.ToString("0.##", inv)).Append(' ').Append(su.Y.ToString("0.##", inv)).Append('\n');
                }
                for (int t = 0; t < m.Triangles.Length; t += 3)
                    sb.Append("3 ").Append(m.Triangles[t]).Append(' ').Append(m.Triangles[t + 1]).Append(' ').Append(m.Triangles[t + 2]).Append('\n');
                File.WriteAllText(Path.Combine(outDir, j.file + ".ply"), sb.ToString());
                var eyes = new List<object>();
                foreach (SculptEye e in spec.Eyes)
                    eyes.Add(new { center = V(e.Center), forward = V(e.Forward), up = V(e.Up), radius = e.Radius, iris = new[] { e.Iris.R, e.Iris.G, e.Iris.B }, pupil = new[] { e.PupilX, e.PupilY }, side = e.Side, glow = e.Glow });
                var bones = new List<object>();
                foreach (SculptBone b in spec.Bones) bones.Add(new { name = b.Name, parent = b.Parent, pos = V(b.Pos) });
                File.WriteAllText(Path.Combine(outDir, j.file + ".json"), JsonConvert.SerializeObject(new { file = j.file, name = j.label, scale = spec.Scale, headTop = spec.HeadTopY, eyes, bones }, Formatting.Indented));
                index.Add(new { file = j.file, name = j.label });
                Console.WriteLine($"{j.file}: {j.label} · {m.VertexCount} đỉnh · {m.TriangleCount} tam giác · {spec.Bones.Count} xương · {spec.Blobs.Count} khối · {sw.ElapsedMilliseconds} ms");
            }
            File.WriteAllText(Path.Combine(outDir, "index.json"), JsonConvert.SerializeObject(index, Formatting.Indented));
        }

        /// <summary>
        /// Tư thế thử để kiểm tra trọng số da (giống hệt cách SkinnedMeshRenderer trộn 4 xương): quay đầu + há miệng, chân trước trái bước tới,
        /// đuôi / thân rắn uốn sang bên, cánh dang ra. Da phải co giãn mượt, không rách, không kéo đỉnh ở chỗ xa.
        /// </summary>
        private static SculptMesh TestPose(SculptMesh m)
        {
            SculptSpec spec = m.Spec;
            int nb = spec.Bones.Count;
            var world = new System.Numerics.Matrix4x4[nb];
            System.Numerics.Quaternion Q(float x, float y, float z) => System.Numerics.Quaternion.CreateFromYawPitchRoll(y * (float)Math.PI / 180f, x * (float)Math.PI / 180f, z * (float)Math.PI / 180f);
            for (int i = 0; i < nb; i++)
            {
                SculptBone b = spec.Bones[i];
                System.Numerics.Quaternion r = System.Numerics.Quaternion.Identity;
                string n = b.Name;
                if (n == SpeciesBones.Head || n == SpeciesBones.HeadN(2)) r = Q(-10f, 28f, 8f);
                else if (n == SpeciesBones.Jaw) r = Q(24f, 0f, 0f);
                else if (n == SpeciesBones.LegFL || n == SpeciesBones.LegL) r = Q(-35f, 0f, 0f);
                else if (n == SpeciesBones.Lower(SpeciesBones.LegFL)) r = Q(30f, 0f, 0f);
                else if (n.StartsWith(SpeciesBones.Tail + "_", StringComparison.Ordinal) || n.StartsWith(SpeciesBones.Spine + "_", StringComparison.Ordinal)) r = Q(0f, 14f, 0f);
                else if (n == SpeciesBones.WingL || n == SpeciesBones.WingR) r = Q(0f, 0f, n == SpeciesBones.WingL ? 55f : -55f);
                else if (n == SpeciesBones.Neck) r = Q(-8f, 10f, 0f);
                System.Numerics.Vector3 parentPos = b.Parent >= 0 ? spec.Bones[b.Parent].Pos : System.Numerics.Vector3.Zero;
                System.Numerics.Matrix4x4 local = System.Numerics.Matrix4x4.CreateFromQuaternion(r) * System.Numerics.Matrix4x4.CreateTranslation(b.Pos - parentPos);
                world[i] = b.Parent >= 0 ? local * world[b.Parent] : local;
            }
            var skin = new System.Numerics.Matrix4x4[nb];
            for (int i = 0; i < nb; i++) skin[i] = System.Numerics.Matrix4x4.CreateTranslation(-spec.Bones[i].Pos) * world[i];
            var p = new System.Numerics.Vector3[m.VertexCount];
            var nn = new System.Numerics.Vector3[m.VertexCount];
            for (int v = 0; v < m.VertexCount; v++)
            {
                System.Numerics.Vector3 acc = System.Numerics.Vector3.Zero, an = System.Numerics.Vector3.Zero;
                for (int k = 0; k < 4; k++)
                {
                    float w = m.BoneWeight[v * 4 + k];
                    if (w <= 0f) continue;
                    acc += System.Numerics.Vector3.Transform(m.Positions[v], skin[m.BoneIndex[v * 4 + k]]) * w;
                    an += System.Numerics.Vector3.TransformNormal(m.Normals[v], skin[m.BoneIndex[v * 4 + k]]) * w;
                }
                p[v] = acc;
                nn[v] = System.Numerics.Vector3.Normalize(an);
            }
            // mắt đi theo xương đầu
            foreach (SculptEye e in spec.Eyes)
                if (e.Bone >= 0)
                {
                    System.Numerics.Matrix4x4 sk = skin[e.Bone];
                    e.Center = System.Numerics.Vector3.Transform(e.Center, sk);
                    e.Forward = System.Numerics.Vector3.Normalize(System.Numerics.Vector3.TransformNormal(e.Forward, sk));
                    e.Up = System.Numerics.Vector3.Normalize(System.Numerics.Vector3.TransformNormal(e.Up, sk));
                }
            return new SculptMesh { Spec = spec, Positions = p, Normals = nn, Colors = m.Colors, Surface = m.Surface, Triangles = m.Triangles, BoneIndex = m.BoneIndex, BoneWeight = m.BoneWeight };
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
