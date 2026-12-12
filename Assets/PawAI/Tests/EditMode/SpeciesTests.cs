using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Hệ loài thú Gen 1 (Phase 19): danh mục, mã DNA mới / cũ, nở theo độ hiếm, trứng cùng loài, hệ của biến thể.</summary>
    public class SpeciesTests
    {
        private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

        [Test]
        public void Catalog_Has12Species_WithCompleteData()
        {
            Assert.AreEqual(12, SpeciesCatalog.All.Length);
            var names = new HashSet<string>();
            for (int i = 0; i < SpeciesCatalog.All.Length; i++)
            {
                SpeciesDef d = SpeciesCatalog.All[i];
                Assert.AreEqual(i, (int)d.Id, "loài đứng đúng chỗ theo mã");
                Assert.IsTrue(names.Add(d.Name), "tên loài trùng: " + d.Name);
                Assert.Greater(d.Weight, 0);
                Assert.IsNotEmpty(d.Palette, d.Name + " thiếu bảng màu");
                Assert.IsNotEmpty(d.Idles, d.Name + " thiếu tập tính");
                Assert.IsFalse(string.IsNullOrEmpty(d.QuickName) || string.IsNullOrEmpty(d.HeavyName) || string.IsNullOrEmpty(d.DiveName), d.Name + " thiếu tên đòn");
                Assert.IsFalse(string.IsNullOrEmpty(d.Blurb));
                // hệ số chỉ số dò bằng Tools/BattleBalance (species / tune): mỗi loài thắng trung bình ~50% vòng tròn, chỉ cần nằm trong khoảng hợp lý
                foreach (float k in new[] { d.Stats.Hp, d.Stats.Atk, d.Stats.Def, d.Stats.Spd })
                    Assert.That(k, Is.InRange(0.7f, 1.45f), d.Name + ": hệ số chỉ số ngoài khoảng hợp lý");
                Assert.That(d.Variants.Length, Is.InRange(5, 8), d.Name + ": 5..8 biến thể (gene 3 bit)");
                for (int v = 0; v < d.Variants.Length; v++)
                {
                    SpeciesVariant x = d.Variants[v];
                    Assert.AreEqual(v, x.Index, d.Name + ": biến thể đứng đúng chỗ");
                    Assert.IsTrue(names.Add(x.Name), "tên biến thể trùng: " + x.Name);
                    Assert.Greater(x.Weight, 0);
                    Assert.IsFalse(string.IsNullOrEmpty(x.Blurb), x.Name + " thiếu giới thiệu");
                }
            }
            Assert.AreEqual(Rarity.Legendary, SpeciesCatalog.Get(Species.Dragon).Rarity, "rồng là loài hiếm");
            Assert.AreEqual(3, SpeciesCatalog.Get(Species.Eagle).Variant(5).Heads, "đại bàng 3 đầu");
            Assert.IsTrue(SpeciesCatalog.Get(Species.Cat).Variant(1).Has(VariantFeature.Calico), "mèo tam thể");
            foreach (SpeciesDef d in SpeciesCatalog.All)
                foreach (SpeciesVariant x in d.Variants)
                {
                    const VariantFeature elemental = VariantFeature.FireTail | VariantFeature.FlameMane | VariantFeature.FlameWings | VariantFeature.EmberMarks |
                                                     VariantFeature.FrostCoat | VariantFeature.StarGlow | VariantFeature.LightningMarks | VariantFeature.ShadowWisps |
                                                     VariantFeature.GlowEyes | VariantFeature.MetalPlates | VariantFeature.MetalClaws | VariantFeature.LavaShell |
                                                     VariantFeature.CrystalShell;
                    Assert.AreEqual(VariantFeature.None, x.Features & elemental, x.Name + ": kiểu lông không mang nét của hệ (hệ do tiến hóa)");
                }
        }

        [Test]
        public void EverySpeciesAndVariant_RoundTripsThroughCode()
        {
            var rng = new SeededRandom(19);
            foreach (SpeciesDef d in SpeciesCatalog.All)
                for (int v = 0; v < d.Variants.Length; v++)
                {
                    PetDna dna = DnaGenerator.Random(rng, 1, d.Id, v);
                    Assert.AreEqual((int)d.Id, dna.Species);
                    Assert.AreEqual(v, dna.Variant);
                    string code = DnaCodec.Encode(dna);
                    Assert.IsTrue(DnaCodec.TryDecode(code, out PetDna back), code);
                    Assert.AreEqual(dna, back, code);
                    Assert.AreEqual(d.Variants[v].Name, SpeciesCatalog.NameOf(back));
                }
        }

        [Test]
        public void OldThreeGroupCode_StillReads_AsCat()
        {
            PetDna dna = DnaGenerator.Random(new SeededRandom(8), 1, Species.Cat, 0);
            dna.Mouth = dna.Accent = dna.Face = dna.Wing = dna.Size = 0;
            string body = DnaCodec.Encode(dna).Substring(3).Replace("-", "");
            Assert.AreEqual("0000", body.Substring(11, 4), "mèo + gene loài mặc định = 4 ký tự 0");
            char[] old = body.Substring(0, 11).ToCharArray();
            int sum = 0;
            for (int i = 0; i < old.Length; i++) sum += (2 * i + 1) * (Alphabet.IndexOf(old[i]) + 1);
            string legacy = "PF-" + new string(old, 0, 4) + "-" + new string(old, 4, 4) + "-" + new string(old, 8, 3) + Alphabet[sum % 32];
            Assert.IsTrue(DnaCodec.TryDecode(legacy, out PetDna back), "mã 3 nhóm trước Phase 19: " + legacy);
            Assert.AreEqual(dna, back);
            Assert.AreEqual(Species.Cat, (Species)back.Species);
        }

        [Test]
        public void UnknownSpecies_Rejected()
        {
            PetDna dna = DnaGenerator.Random(new SeededRandom(4));
            dna.Species = 25;   // gene còn chỗ (5 bit) nhưng bản game này chưa có loài 25
            Assert.Throws<ArgumentOutOfRangeException>(() => { if (!SpeciesCatalog.IsKnown(dna.Species)) throw new ArgumentOutOfRangeException(); });
            string code = DnaCodec.Encode(dna);
            Assert.IsFalse(DnaCodec.TryDecode(code, out _), "mã của loài chưa có thì không nhận");
        }

        [Test]
        public void Hatching_FollowsRarity_DragonAboutOnePercent()
        {
            var rng = new SeededRandom(2026);
            var count = new int[SpeciesCatalog.All.Length];
            const int n = 20000;
            for (int i = 0; i < n; i++)
            {
                PetDna d = DnaGenerator.Random(rng);
                count[d.Species]++;
                Assert.Less(d.Variant, SpeciesCatalog.Get((Species)d.Species).Variants.Length);
            }
            foreach (SpeciesDef d in SpeciesCatalog.All) Assert.Greater(count[(int)d.Id], 0, "loài nào cũng nở được: " + d.Name);
            float dragon = count[(int)Species.Dragon] / (float)n;
            Assert.That(dragon, Is.InRange(0.004f, 0.02f), "rồng ≈ 1%");
            Assert.Greater(count[(int)Species.Cat], count[(int)Species.Eagle] * 2, "loài thường hay gặp hơn loài hiếm");
        }

        [Test]
        public void SpeciesGenes_DoNotShiftLaterRandomDraws()
        {
            var a = new SeededRandom(77);
            var b = new SeededRandom(77);
            DnaGenerator.Random(a);
            DnaGenerator.Random(b, 1, Species.Dragon, 3);
            Assert.AreEqual(a.NextUInt(), b.NextUInt(), "gene loài không ăn thêm số: gene ẩn bốc sau vẫn như cũ");
        }

        [Test]
        public void Eggs_HalfStayInParentLine()
        {
            Features.AllSpecies = true;   // luật đủ 12 loài (Phase 19); Phase 1 chỉ Mèo, xem Phase1_EggsAndNewPets_AlwaysCat
            try
            {
                var rng = new SeededRandom(5);
                int same = 0;
                const int n = 1000;
                for (int i = 0; i < n; i++)
                {
                    var parent = new PetData { Id = "p" + i, Name = "P", Dna = DnaGenerator.Random(rng, 1, Species.Eagle) };
                    EggData egg = EggFactory.Lay(parent, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), 6, rng);
                    if (egg.Dna.Species == (int)Species.Eagle) same++;
                    Assert.Less(egg.Dna.Variant, SpeciesCatalog.Get((Species)egg.Dna.Species).Variants.Length);
                }
                Assert.That(same / (float)n, Is.InRange(0.45f, 0.6f), "khoảng nửa số trứng cùng loài với bé cũ");
            }
            finally
            {
                Features.Reset();
            }
        }

        [Test]
        public void Phase1_EggsAndNewPets_AlwaysCat()
        {
            Features.Reset();
            var rng = new SeededRandom(11);
            for (int i = 0; i < 300; i++)
            {
                var parent = new PetData { Id = "p" + i, Name = "P", Dna = DnaGenerator.Random(rng, 1, Species.Eagle) };
                EggData egg = EggFactory.Lay(parent, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), 6, rng);
                Assert.AreEqual((int)Species.Cat, egg.Dna.Species, "trứng sau khi bé mất vẫn là Mèo");
                Assert.Less(egg.Dna.Variant, SpeciesCatalog.Get(Species.Cat).Variants.Length);
            }
            var f = new GardenFixture();
            for (int i = 0; i < 50; i++)
                Assert.AreEqual((int)Species.Cat, f.Pets.CreateNewPet("Kem" + i).Dna.Species, "thú mới (lần đầu chơi) là Mèo");
        }

        [Test]
        public void Element_AlwaysFromTraining_NotFromDna()
        {
            var cfg = GameConfig.CreateDefault();
            foreach (SpeciesDef d in SpeciesCatalog.All)
                for (int v = 0; v < d.Variants.Length; v++)
                {
                    var pet = new PetData { Id = "x", Name = "X", Dna = DnaGenerator.Random(new SeededRandom(3), 1, d.Id, v), Growth = new PetGrowth(),
                                            Hidden = new HiddenGenes() };
                    pet.Growth.Training.Strength = 90f;   // tập sức mạnh => Lửa
                    Assert.AreEqual(AdultForm.Fire, EvolutionRules.FormFor(pet, cfg.Evolution), d.Variants[v].Name + ": tập sức mạnh thành hệ Lửa");
                    pet.Growth.Training.Strength = 0f;
                    pet.Growth.Training.Speed = 90f;     // tập tốc độ => Nước
                    Assert.AreEqual(AdultForm.Water, EvolutionRules.FormFor(pet, cfg.Evolution), d.Variants[v].Name + ": tập tốc độ thành hệ Nước");
                }
        }

        [Test]
        public void Forms_60_UniqueNames_PaletteAndBlurb()
        {
            Assert.AreEqual(60, SpeciesForms.All.Count, "12 loài × 5 hệ");
            var names = new HashSet<string>();
            foreach (SpeciesForm f in SpeciesForms.All)
            {
                Assert.IsTrue(names.Add(f.Name), "trùng tên dạng: " + f.Name);
                Assert.AreSame(f, SpeciesForms.Get(f.Species, f.Element));
                StringAssert.StartsWith(SpeciesCatalog.Get(f.Species).Name.Split(' ')[0], f.Name, f.Name + ": tên dạng bắt đầu bằng tên loài");
                StringAssert.EndsWith(f.Epithet, f.Name);
                foreach (string hex in new[] { f.Main, f.Second, f.Accent, f.Glow })
                    StringAssert.IsMatch("^#[0-9A-F]{6}$", hex, f.Name + ": màu #RRGGBB");
                Assert.IsFalse(string.IsNullOrEmpty(f.Blurb), f.Name + " thiếu giới thiệu");
                Assert.AreEqual(SpeciesForms.IsShowcase(f.Species), f.Showcase);
            }
            Assert.AreEqual("Mèo Hỏa Ngục", SpeciesForms.Get(Species.Cat, AdultForm.Fire).Name);
            Assert.IsNull(SpeciesForms.Get(Species.Cat, AdultForm.None), "chưa có hệ = chưa có dạng");
            Assert.AreEqual(5, SpeciesForms.ShowcaseSpecies.Length);
            CollectionAssert.AreEquivalent(new[] { Species.Cat, Species.Sparrow, Species.Snake, Species.Tiger, Species.Dragon }, SpeciesForms.ShowcaseSpecies);
        }

        [Test]
        public void DisplayName_CoatBeforeAdult_FormFromAdult_PlusBloodline()
        {
            PetDna cat = DnaGenerator.Random(new SeededRandom(1), 1, Species.Cat, 2);
            Assert.AreEqual("Mèo Xiêm", SpeciesForms.DisplayName(cat, EvolutionStage.Teen, AdultForm.Water));
            Assert.AreEqual("Mèo Thủy Nguyệt", SpeciesForms.DisplayName(cat, EvolutionStage.Adult, AdultForm.Water));
            Assert.AreEqual("Mèo Thủy Nguyệt", SpeciesForms.DisplayName(cat, EvolutionStage.Ultimate, AdultForm.Water));
            Assert.AreEqual("", SpeciesForms.BloodlineTag(cat));
            PetDna nine = DnaGenerator.Random(new SeededRandom(1), 1, Species.Fox, 5);
            Assert.AreEqual("dòng Cửu Vĩ", SpeciesForms.BloodlineTag(nine));
            Assert.AreEqual(5, SpeciesForms.NamesOf(Species.Dragon).Length);
        }

        [Test]
        public void Rarity_And_Combat_FromVariant()
        {
            PetDna eagle3 = DnaGenerator.Random(new SeededRandom(1), 1, Species.Eagle, 5);
            Assert.AreEqual(Rarity.Legendary, SpeciesCatalog.RarityOf(eagle3));
            Assert.AreEqual("Tam Đầu Ưng", SpeciesCatalog.NameOf(eagle3));
            Assert.AreEqual(3, SpeciesCatalog.CombatOf(Species.Eagle, 5).QuickHits, "3 đầu = mổ 3 nhát");
            Assert.AreEqual(1, SpeciesCatalog.CombatOf(Species.Eagle, 0).QuickHits);
            Assert.AreEqual(Rarity.Common, SpeciesCatalog.RarityOf(DnaGenerator.Random(new SeededRandom(1), 1, Species.Cat, 0)));
            Assert.AreEqual(DotKind.Poison, SpeciesCatalog.CombatOf(Species.Snake, 0).Dot, "rắn cắn có độc");
        }

        [Test]
        public void OldSave_WithoutSpeciesFields_IsPlainCat()
        {
            var ser = new NewtonsoftSerializer();
            PetDna dna = ser.Deserialize<PetDna>("{\"Gen\":1,\"EyeShape\":2,\"FurHue\":10,\"FurSat\":4,\"FurVal\":5}");
            Assert.AreEqual(Species.Cat, (Species)dna.Species);
            Assert.AreEqual("Mèo Mướp", SpeciesCatalog.NameOf(dna));
        }
    }
}
