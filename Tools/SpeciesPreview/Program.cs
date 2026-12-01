using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using PawFit.Core;
using PawFit.Pet;

namespace PawFit.Tools
{
    /// <summary>
    /// Xuất bản vẽ kỹ thuật (Phase 19) ra JSON cho Blender: 5 bộ test (Adult + Baby) + mỗi loài 1 con (biến thể 0, Adult).
    /// Toạ độ giữ nguyên quy ước Unity (mét, +Y lên, +Z hướng mặt; góc Euler độ, thứ tự Z → X → Y).
    /// </summary>
    public static class Program
    {
        public static int Main(string[] args)
        {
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
                AdultForm form = SpeciesCatalog.FormOf(dna);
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

        private static float[] V(System.Numerics.Vector3 v) => new[] { Round(v.X), Round(v.Y), Round(v.Z) };

        private static float Round(float f) => (float)Math.Round(f, 4);
    }
}
