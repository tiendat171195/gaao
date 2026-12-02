using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawFit.Core;
using PawFit.Pet;

namespace PawFit.Tests
{
    /// <summary>
    /// Bản vẽ kỹ thuật model thú (Phase 19): đủ xương chuẩn theo dáng thân, bộ phận gắn đúng xương, đúng số đầu, dáng theo chỉ số,
    /// bé dễ thương hơn lớn, dựng lại ra y hệt (model ngoài + FBX mẫu + dựng trong game đều dựa vào đây).
    /// </summary>
    public class BlueprintTests
    {
        private static readonly EvolutionStage[] Stages = { EvolutionStage.Baby, EvolutionStage.Teen, EvolutionStage.Adult, EvolutionStage.Ultimate };
        private StatsConfig _cfg;

        [SetUp]
        public void SetUp() => _cfg = GameConfig.CreateDefault().Stats;

        private SpeciesBlueprint Build(Species s, int variant, EvolutionStage stage, ulong seed = 7, AdultForm trained = AdultForm.None)
        {
            PetDna dna = DnaGenerator.Random(new SeededRandom(seed), 1, s, variant);
            AdultForm form = stage >= EvolutionStage.Adult ? trained : AdultForm.None;   // Phase 20: hệ do tiến hóa quyết định
            return BlueprintBuilder.Build(dna, stage, form, SpeciesTestSets.ShapeFor(dna, stage, form, _cfg));
        }

        private static IEnumerable<(SpeciesDef def, SpeciesVariant v)> AllVariants()
        {
            foreach (SpeciesDef d in SpeciesCatalog.All)
                foreach (SpeciesVariant v in d.Variants)
                    yield return (d, v);
        }

        private static bool Finite(Vector3 v) => !(float.IsNaN(v.X) || float.IsNaN(v.Y) || float.IsNaN(v.Z) || float.IsInfinity(v.X) || float.IsInfinity(v.Y) || float.IsInfinity(v.Z));

        [Test]
        public void EveryVariant_EveryStage_HasRequiredBones_AndValidParts()
        {
            int checkedCount = 0;
            foreach ((SpeciesDef def, SpeciesVariant v) in AllVariants())
                foreach (EvolutionStage stage in Stages)
                {
                    SpeciesBlueprint b = Build(def.Id, v.Index, stage, 11 + (ulong)checkedCount, (AdultForm)(1 + checkedCount % 5));
                    string who = v.Name + " / " + stage;
                    var bones = new HashSet<string>();
                    foreach (BoneSpec bone in b.Bones)
                    {
                        Assert.IsTrue(bones.Add(bone.Name), who + ": trùng tên xương " + bone.Name);
                        if (bone.Name == SpeciesBones.Root) Assert.IsNull(bone.Parent, who + ": root không có cha");
                        else Assert.IsTrue(bone.Parent != null && bones.Contains(bone.Parent), who + ": xương " + bone.Name + " phải có cha khai báo trước");
                        Assert.IsTrue(Finite(bone.Pos), who + ": vị trí xương lỗi " + bone.Name);
                        Assert.AreEqual(Vector3.Zero, bone.Euler, who + ": xương đứng yên không xoay (model ngoài dễ khớp)");
                    }
                    foreach (string req in SpeciesBones.Required(b.Plan))
                        Assert.IsTrue(bones.Contains(req), who + ": thiếu xương bắt buộc " + req);
                    var parts = new HashSet<string>();
                    foreach (PartSpec p in b.Parts)
                    {
                        Assert.IsTrue(parts.Add(p.Name), who + ": trùng tên bộ phận " + p.Name);
                        Assert.IsTrue(bones.Contains(p.Bone), who + ": bộ phận " + p.Name + " gắn vào xương không có " + p.Bone);
                        Assert.IsTrue(Finite(p.Pos) && Finite(p.Euler) && Finite(p.Size), who + ": số lỗi ở " + p.Name);
                        Assert.IsTrue(p.Size.X > 0f && p.Size.Y > 0f && p.Size.Z > 0f, who + ": cỡ phải dương ở " + p.Name);
                        Assert.AreNotEqual("#FF00FF", b.Color(p.Color), who + ": thiếu màu ô " + p.Color);
                    }
                    Assert.Greater(b.Parts.Count, 20, who + ": quá ít bộ phận");
                    Assert.Greater(b.HeadTopY, 0.15f, who + ": đỉnh đầu phải cao hơn mặt đất");
                    Assert.Greater(b.Scale, 0.4f);
                    checkedCount++;
                }
            Assert.Greater(checkedCount, 250);
        }

        [Test]
        public void Build_IsDeterministic()
        {
            SpeciesBlueprint a = Build(Species.Dragon, 5, EvolutionStage.Adult, 99), b = Build(Species.Dragon, 5, EvolutionStage.Adult, 99);
            Assert.AreEqual(a.Bones.Count, b.Bones.Count);
            Assert.AreEqual(a.Parts.Count, b.Parts.Count);
            for (int i = 0; i < a.Parts.Count; i++)
            {
                Assert.AreEqual(a.Parts[i].Name, b.Parts[i].Name);
                Assert.AreEqual(a.Parts[i].Pos, b.Parts[i].Pos);
                Assert.AreEqual(a.Parts[i].Euler, b.Parts[i].Euler);
                Assert.AreEqual(a.Parts[i].Size, b.Parts[i].Size);
            }
            foreach (KeyValuePair<ColorSlot, string> kv in a.Colors) Assert.AreEqual(kv.Value, b.Color(kv.Key));
        }

        [Test]
        public void MultiHeadVariants_HaveOneBoneSetPerHead_AndHeadsDoNotOverlap()
        {
            var cases = new[] { (Species.Eagle, 5, 3), (Species.Snake, 5, 2), (Species.Dragon, 5, 2) };
            foreach ((Species s, int variant, int heads) in cases)
                foreach (EvolutionStage stage in new[] { EvolutionStage.Baby, EvolutionStage.Adult })
                {
                    SpeciesBlueprint b = Build(s, variant, stage);
                    Assert.AreEqual(heads, b.Heads, s + ": số đầu");
                    var centers = new List<Vector3>();
                    var radii = new List<float>();
                    for (int n = 1; n <= heads; n++)
                    {
                        string head = SpeciesBones.HeadN(n);
                        Assert.IsNotNull(b.Bone(head), s + " thiếu " + head);
                        Assert.IsNotNull(b.Bone(SpeciesBones.NeckN(n)), s + " thiếu cổ " + n);
                        Assert.IsNotNull(b.Bone(SpeciesBones.JawN(n)), s + " thiếu hàm " + n);
                        PartSpec skull = b.Parts.Find(p => p.Name == head + "_skull");
                        Assert.IsNotNull(skull, s + ": đầu " + n + " thiếu sọ");
                        centers.Add(b.RestPosition(head) + skull.Pos);
                        radii.Add(Math.Min(skull.Size.X, skull.Size.Z) * 0.5f);
                    }
                    for (int i = 0; i < heads; i++)
                        for (int j = i + 1; j < heads; j++)
                            Assert.Greater(Vector3.Distance(centers[i], centers[j]), (radii[i] + radii[j]) * 0.8f, s + " / " + stage + ": các đầu chồng lên nhau");
                }
        }

        private static StatsConfig Even => new StatsConfig { BaseHp = 100f, BaseAtk = 100f, BaseDef = 100f, BaseSpd = 100f };

        [Test]
        public void BodyShape_FollowsStats()
        {
            BodyShape strong = BodyShapeRules.From(100f, 160f, 100f, 100f, Even);
            Assert.Greater(strong.Muscle, 0.5f, "đánh mạnh → cơ bắp");
            Assert.AreEqual(0f, strong.Slim, 1e-4f);
            BodyShape tank = BodyShapeRules.From(150f, 90f, 150f, 80f, Even);
            Assert.Greater(tank.Bulk, 0.5f, "máu + thủ nhiều → mập mạp");
            BodyShape fast = BodyShapeRules.From(90f, 95f, 90f, 150f, Even);
            Assert.Greater(fast.Slim, 0.5f, "nhanh → thon gọn");
            BodyShape even = BodyShapeRules.From(100f, 100f, 100f, 100f, Even);
            Assert.AreEqual(0f, even.Muscle + even.Bulk + even.Slim, 1e-4f, "chỉ số đều → dáng trung tính");
        }

        [Test]
        public void SpeciesLooks_ShowTheirStats()
        {
            SpeciesBlueprint bear = Build(Species.Bear, 0, EvolutionStage.Adult), sparrow = Build(Species.Sparrow, 0, EvolutionStage.Adult);
            SpeciesBlueprint turtle = Build(Species.Turtle, 0, EvolutionStage.Adult), tiger = Build(Species.Tiger, 0, EvolutionStage.Adult, trained: AdultForm.Fire);
            Assert.Greater(bear.Shape.Bulk, 0.3f, "gấu trông mập mạp");
            Assert.Greater(turtle.Shape.Bulk, 0.5f, "rùa trông cứng cáp");
            Assert.Greater(sparrow.Shape.Slim, 0.5f, "chim sẻ thon gọn");
            Assert.Greater(tiger.Shape.Muscle, 0.5f, "hổ lửa trông chiến");
            Assert.IsTrue(tiger.Parts.Exists(p => p.Name.StartsWith("head_brow", StringComparison.Ordinal)), "hổ lửa cau mày");
            Assert.IsTrue(tiger.Parts.Exists(p => p.Name.StartsWith("stripe", StringComparison.Ordinal) && p.Glow), "hổ lửa có vằn than hồng");
            Assert.IsTrue(bear.Parts.Exists(p => p.Name.StartsWith("shoulder_plate", StringComparison.Ordinal)), "gấu lì đòn có mảng giáp vai");
        }

        [Test]
        public void Baby_IsCuter_ThanAdult()
        {
            foreach (Species s in new[] { Species.Tiger, Species.Dog, Species.Dragon })
            {
                SpeciesBlueprint baby = Build(s, 0, EvolutionStage.Baby), adult = Build(s, 0, EvolutionStage.Adult);
                float Ratio(SpeciesBlueprint b) => b.Parts.Find(p => p.Name == "head_skull").Size.X / b.Parts.Find(p => p.Name == "body_rear").Size.Z;
                Assert.Greater(Ratio(baby), Ratio(adult) * 1.15f, s + ": bé đầu to hơn so với thân");
                Assert.Less(baby.Scale, adult.Scale, s + ": bé nhỏ hơn");
                Assert.IsFalse(baby.Parts.Exists(p => p.Name.StartsWith("head_brow", StringComparison.Ordinal)), s + ": bé không cau mày");
            }
        }

        [Test]
        public void VariantFeatures_BecomeParts()
        {
            SpeciesBlueprint fireCat = Build(Species.Cat, 0, EvolutionStage.Adult, trained: AdultForm.Fire);
            Assert.IsTrue(fireCat.Parts.Exists(p => p.Name.EndsWith("_flame", StringComparison.Ordinal) && p.Glow && p.Fx), "Mèo Hỏa Ngục có ngọn lửa ở chóp đuôi");
            Assert.AreEqual("Mèo Hỏa Ngục", fireCat.Name, "Adult: tên dạng loài × hệ");
            Assert.AreEqual("Mèo Mướp", Build(Species.Cat, 0, EvolutionStage.Teen, trained: AdultForm.Fire).Name, "trước Adult: tên kiểu lông");
            SpeciesBlueprint phoenix = Build(Species.Chicken, 2, EvolutionStage.Adult, trained: AdultForm.Light);
            Assert.IsTrue(phoenix.Parts.Exists(p => p.Name.StartsWith("tail_feather", StringComparison.Ordinal) && p.Glow), "gà phượng có đuôi phát sáng");
            SpeciesBlueprint nine = Build(Species.Fox, 5, EvolutionStage.Adult);
            Assert.IsNotNull(nine.Bone(SpeciesBones.TailN(1) + "_8"), "cửu vĩ hồ có 9 đuôi");
            Assert.AreEqual(9, nine.Parts.FindAll(p => p.Name.StartsWith(SpeciesBones.TailN(1) + "_", StringComparison.Ordinal) && p.Name.EndsWith("_seg", StringComparison.Ordinal)).Count);
            SpeciesBlueprint unicorn = Build(Species.Rabbit, 5, EvolutionStage.Adult);
            Assert.IsTrue(unicorn.Parts.Exists(p => p.Name.EndsWith("_unicorn", StringComparison.Ordinal)), "thỏ kỳ lân có sừng");
            SpeciesBlueprint dragon = Build(Species.Dragon, 0, EvolutionStage.Adult);
            Assert.AreEqual(6, dragon.Parts.FindAll(p => p.Name.Contains("_membrane")).Count, "rồng: 3 mảnh màng mỗi cánh");
        }

        [Test]
        public void TestSets_AreFixed_AndCoverShowcaseSpecies_AndAllElements()
        {
            var species = new HashSet<Species>();
            var elements = new HashSet<AdultForm>();
            foreach (SpeciesTestSets.Set s in SpeciesTestSets.All)
            {
                PetDna a = SpeciesTestSets.Dna(s), b = SpeciesTestSets.Dna(s);
                Assert.AreEqual(DnaCodec.Encode(a), DnaCodec.Encode(b), s.Name + ": DNA bộ test cố định");
                Assert.AreEqual(s.Species, (Species)a.Species);
                Assert.AreEqual(s.Name, SpeciesForms.DisplayName(a, EvolutionStage.Adult, s.Element));
                SpeciesBlueprint bp = SpeciesTestSets.Blueprint(s, EvolutionStage.Adult, _cfg);
                Assert.AreEqual(s.Name, bp.Name);
                Assert.IsTrue(SpeciesForms.IsShowcase(s.Species), s.Name + ": bộ test là loài đã làm đẹp");
                species.Add(s.Species);
                elements.Add(bp.Element);
            }
            Assert.AreEqual(5, species.Count, "5 bộ test = 5 loài đã làm đẹp");
            Assert.AreEqual(5, elements.Count, "5 bộ test = đủ 5 hệ");
        }
    }
}
