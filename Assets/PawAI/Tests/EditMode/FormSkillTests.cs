using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Phase 20: bộ chiêu riêng theo Loài × Hệ — 25 bộ riêng của 5 loài đã làm đẹp (Mèo, Chim, Rắn, Hổ, Rồng), mỗi bộ không trùng tên với bộ nào khác,
    /// mở dần theo tiến hóa, có tác dụng riêng (hóa đá, ngấm độc, đóng băng...), số liệu xoay quanh bộ chung của hệ; 7 loài còn lại dùng tạm bộ chung.
    /// </summary>
    public class FormSkillTests
    {
        private static readonly FighterStats Tough = new FighterStats(100000, 10, 0, 10, 0);

        private static BattleKit Kit(Species s, BattleElement e, int stage = 3) => new BattleKit(e, stage, (int)s, 0);

        private static SwipeResult Draw(int slot) => new SwipeResult { Kind = SwipeKind.Skill, Direction = slot, Quality = 1f };

        private static IEnumerable<FormSkillSet> ShowcaseSets()
        {
            foreach (Species s in SpeciesForms.ShowcaseSpecies)
                foreach (BattleElement e in ElementSkills.Elements)
                    yield return FormSkills.Of(s, e);
        }

        private static IEnumerable<SkillSpec> AllSpecs(BattleKit k)
        {
            for (int slot = 0; slot < 3; slot++) yield return FormSkills.Special(k, slot);
            yield return FormSkills.Ultimate(k, 1);
            yield return FormSkills.Ultimate(k, 2);
        }

        [Test]
        public void Showcase_25Sets_FullAndUnique_WithLookMotionStory()
        {
            var names = new HashSet<string>();
            int sets = 0;
            foreach (FormSkillSet set in ShowcaseSets())
            {
                sets++;
                Assert.IsFalse(set.Temporary, set.FormName + ": loài đã làm đẹp phải có bộ chiêu riêng");
                Assert.AreEqual(SpeciesForms.Get(set.Species, (AdultForm)(int)set.Element).Name, set.FormName);
                BattleKit k = Kit(set.Species, set.Element, 4);
                foreach (SkillSpec s in AllSpecs(k))
                {
                    Assert.IsTrue(names.Add(s.Name), "trùng tên chiêu giữa các dạng: " + s.Name);
                    Assert.IsTrue(s.Look.HasValue, s.Name + ": thiếu kiểu hình");
                    Assert.IsTrue(s.Motion.HasValue, s.Name + ": thiếu dáng ra chiêu");
                    Assert.IsFalse(string.IsNullOrEmpty(s.Story), s.Name + ": thiếu lời kể");
                    Assert.Greater(s.Power, 0f);
                    Assert.Greater(s.Windup, 0f);
                    Assert.IsNotEmpty(ElementSkills.Describe(s));
                }
                GuardSpec g = FormSkills.Guard(k, true);
                Assert.IsTrue(names.Add(g.Name), "trùng tên thế thủ: " + g.Name);
                Assert.IsFalse(string.IsNullOrEmpty(g.Story), g.Name + ": thiếu lời kể");
            }
            Assert.AreEqual(25, sets);
        }

        [Test]
        public void CatFire_IsNotDragonFire_NorCatWater()
        {
            BattleKit catFire = Kit(Species.Cat, BattleElement.Fire), dragonFire = Kit(Species.Dragon, BattleElement.Fire), catWater = Kit(Species.Cat, BattleElement.Water);
            var catFireNames = new HashSet<string>();
            foreach (SkillSpec s in AllSpecs(catFire)) catFireNames.Add(s.Name);
            foreach (SkillSpec s in AllSpecs(dragonFire)) Assert.IsFalse(catFireNames.Contains(s.Name), "Mèo Lửa không có chiêu của Rồng Lửa: " + s.Name);
            foreach (SkillSpec s in AllSpecs(catWater)) Assert.IsFalse(catFireNames.Contains(s.Name), "Mèo Lửa không có chiêu của Mèo Nước: " + s.Name);
            Assert.AreEqual("Vuốt Lửa", FormSkills.Special(catFire, 0).Name);
            Assert.AreEqual("Long Hỏa Cầu", FormSkills.Special(dragonFire, 0).Name);
            Assert.AreEqual("Mèo Hỏa Ngục", FormSkills.FormName(catFire));
            // trong trận: đúng chiêu của dạng mình
            var sim = new BattleSimulation(Tough, Tough, null, 1, null, null, 0, catFire, dragonFire);
            Assert.AreEqual("Vồ Hỏa Ngục", sim.SpecOf(0, MoveKind.Special3).Name);
            Assert.AreEqual("Hơi Thở Rồng Lửa", sim.SpecOf(1, MoveKind.Special3).Name);
            Assert.AreEqual("Lông Lửa Dựng", sim.Fighters[0].Guard.Name);
        }

        [Test]
        public void SpeciesStyle_ShowsInTheMotions()
        {
            foreach (BattleElement e in ElementSkills.Elements)
            {
                Assert.AreEqual(AttackMotion.Pounce, FormSkills.Special(Kit(Species.Cat, e), 2).Motion, "mèo: chiêu Adult là cú vồ");
                Assert.AreEqual(AttackMotion.Stalk, FormSkills.Special(Kit(Species.Tiger, e), 2).Motion, "hổ: rình rồi vồ");
                AttackMotion? tigerTeen = FormSkills.Special(Kit(Species.Tiger, e), 1).Motion;
                Assert.IsTrue(tigerTeen == AttackMotion.Roar || tigerTeen == AttackMotion.Tackle, "hổ: chiêu Teen là tiếng gầm / xung phong");
                Assert.AreEqual(AttackMotion.CoilStrike == FormSkills.Special(Kit(Species.Snake, e), 0).Motion, true, "rắn: táp nanh");
                Assert.IsTrue(FormSkills.Special(Kit(Species.Snake, e), 1).Motion == AttackMotion.Constrict || FormSkills.Special(Kit(Species.Snake, e), 1).Motion == AttackMotion.Spit,
                              "rắn: quấn siết / phun");
                for (int slot = 0; slot < 3; slot++) Assert.IsTrue(FormSkills.Special(Kit(Species.Sparrow, e), slot).HitsAir, "chim: chiêu nào cũng bắt được đối thủ đang nhảy");
            }
        }

        [Test]
        public void Unlocks_FollowEvolution()
        {
            BattleKit baby = Kit(Species.Snake, BattleElement.Steel, 0), child = Kit(Species.Snake, BattleElement.Steel, 1), teen = Kit(Species.Snake, BattleElement.Steel, 2);
            BattleKit adult = Kit(Species.Snake, BattleElement.Steel, 3), ultimate = Kit(Species.Snake, BattleElement.Steel, 4);
            Assert.IsNull(FormSkills.SlotSpec(baby, 0));
            Assert.AreEqual("Nanh Thép", FormSkills.SlotSpec(child, 0).Name);
            Assert.IsNull(FormSkills.SlotSpec(child, 1));
            Assert.AreEqual("Thép Siết", FormSkills.SlotSpec(teen, 1).Name);
            Assert.AreEqual("Hóa Đá", FormSkills.Guard(teen, teen.ElementGuard).Name, "Teen: thế thủ hóa đá");
            Assert.AreEqual("Đỡ", FormSkills.Guard(child, child.ElementGuard).Name);
            Assert.IsNull(FormSkills.SlotSpec(teen, 2));
            Assert.AreEqual("Ánh Mắt Hóa Đá", FormSkills.SlotSpec(adult, 2).Name);
            Assert.AreEqual("Thạch Xà Vạn Niên", FormSkills.SlotSpec(adult, 3).Name);
            Assert.AreEqual("Thạch Hóa Thiên Địa", FormSkills.SlotSpec(ultimate, 3).Name);
            Assert.AreEqual("Ánh Mắt Hóa Đá", FormSkills.PreviewSpec(child, 2).Name, "sổ chiêu xem trước chiêu sẽ mở");
            StringAssert.Contains("Rắn Thạch Nhãn", FormSkills.UnlockText(adult), "lên Adult báo tên dạng");
            StringAssert.Contains("Ánh Mắt Hóa Đá", FormSkills.UnlockText(adult));
            StringAssert.Contains("Nanh Thép", FormSkills.UnlockText(child));
        }

        [Test]
        public void OtherSpecies_UseTheGenericElementSet_ForNow()
        {
            foreach (SpeciesDef d in SpeciesCatalog.All)
            {
                if (SpeciesForms.IsShowcase(d.Id)) continue;
                FormSkillSet set = FormSkills.Of(d.Id, BattleElement.Fire);
                Assert.IsTrue(set.Temporary, d.Name + ": tạm dùng bộ chiêu chung");
                Assert.AreEqual(SpeciesForms.Get(d.Id, AdultForm.Fire).Name, set.FormName, "nhưng vẫn có tên dạng riêng");
                Assert.AreEqual(ElementSkills.Special(BattleElement.Fire, 1).Name, set.SpecialName(0));
            }
            Assert.AreEqual("Cầu lửa", FormSkills.Special(new BattleKit(BattleElement.Fire, 1), 0).Name, "kit không theo loài: bộ chung như trước");
            Assert.IsNull(FormSkills.Of(Kit(Species.Cat, BattleElement.None)), "chưa có hệ: không có bộ chiêu hệ");
        }

        [Test]
        public void ReturnedSpecs_AreCopies()
        {
            BattleKit k = Kit(Species.Cat, BattleElement.Fire);
            SkillSpec a = FormSkills.Special(k, 0);
            a.Power = 999f;
            a.Name = "hỏng";
            Assert.AreEqual("Vuốt Lửa", FormSkills.Special(k, 0).Name);
            Assert.Less(FormSkills.Special(k, 0).Power, 5f, "sửa bản sao không đụng danh mục");
            GuardSpec g = FormSkills.Guard(k, true);
            g.BlockFactor = 1f;
            Assert.Less(FormSkills.Guard(k, true).BlockFactor, 0.5f);
        }

        [Test]
        public void PowerBudget_StaysNearTheElementSet()
        {
            var bad = new List<string>();
            foreach (FormSkillSet set in ShowcaseSets())
            {
                BattleKit k = Kit(set.Species, set.Element, 4);
                BattleKit generic = BattleKit.For(4, (int)set.Element);
                for (int slot = 0; slot < 3; slot++)
                {
                    float r = FormSkills.Special(k, slot).TotalPower / set.PowerScale / FormSkills.Special(generic, slot).TotalPower;   // số gốc (chưa nhân hệ số cân bằng)
                    if (r < 0.8f || r > 1.3f) bad.Add(set.FormName + " ô " + slot + " ×" + r.ToString("0.00"));
                }
                for (int lv = 1; lv <= 2; lv++)
                {
                    float r = FormSkills.Ultimate(k, lv).TotalPower / (lv >= 2 ? set.UltScale2 : set.UltScale1) / FormSkills.Ultimate(generic, lv).TotalPower;
                    if (r < 0.85f || r > 1.2f) bad.Add(set.FormName + " Tuyệt chiêu " + lv + " ×" + r.ToString("0.00"));
                }
            }
            Assert.IsEmpty(bad, "sức chiêu xa bộ chung của hệ quá: " + string.Join("; ", bad));
            foreach (FormSkillSet set in ShowcaseSets())
                foreach (float k in new[] { set.PowerScale, set.UltScale1, set.UltScale2 })
                    Assert.That(k, Is.InRange(0.7f, 1.45f), set.FormName + ": hệ số cân bằng ngoài khoảng cho phép");
        }

        [Test]
        public void PetrifyingGaze_StunsWithStoneLook()
        {
            BattleSimulation sim = new BattleSimulation(Tough, Tough, null, 5, null, null, 0, Kit(Species.Snake, BattleElement.Steel), Kit(Species.Cat, BattleElement.Fire));
            var ev = new List<BattleEvent>();
            sim.Fighters[0].Cooldown = 0f;
            Assert.IsTrue(sim.Submit(0, Draw(2), ev), "Adult vẽ chiêu hệ 3");
            for (int i = 0; i < 60 && !ev.Exists(e => e.Kind == BattleEventKind.Stunned); i++) sim.Tick(ev);
            BattleEvent stun = ev.Find(e => e.Kind == BattleEventKind.Stunned);
            Assert.AreEqual(1, stun.Side, "đối thủ bị hóa đá");
            Assert.AreEqual((int)StunLook.Petrify, stun.Index, "choáng kiểu hóa đá");
            StringAssert.Contains("hóa đá", ElementSkills.Describe(FormSkills.Special(Kit(Species.Snake, BattleElement.Steel), 2)));
        }

        [Test]
        public void VenomAndFrostSkills_Afflict()
        {
            var cases = new (Species s, BattleElement e, int slot, DotKind kind)[]
            {
                (Species.Snake, BattleElement.Shadow, 0, DotKind.Poison),
                (Species.Tiger, BattleElement.Water, 0, DotKind.Frost),
                (Species.Tiger, BattleElement.Steel, 0, DotKind.Bleed),
            };
            foreach (var c in cases)
            {
                var sim = new BattleSimulation(Tough, Tough, null, 9, null, null, 0, Kit(c.s, c.e), Kit(Species.Cat, BattleElement.Light));
                var ev = new List<BattleEvent>();
                Assert.IsTrue(sim.Submit(0, Draw(c.slot), ev));
                for (int i = 0; i < 60 && !ev.Exists(x => x.Kind == BattleEventKind.Afflicted); i++) sim.Tick(ev);
                Assert.IsTrue(ev.Exists(x => x.Kind == BattleEventKind.Afflicted && x.Side == 1 && x.Index == (int)c.kind), c.s + " " + c.e + ": dính " + c.kind);
            }
        }

        [Test]
        public void ServerKit_FromDnaCode_GetsTheFormSkills()
        {
            PetDna dna = DnaGenerator.Random(new SeededRandom(2), 1, Species.Dragon, 0);
            BattleKit k = BattleKit.For(3, (int)AdultForm.Water, DnaCodec.Encode(dna));
            var sim = new BattleSimulation(Tough, Tough, null, 1, null, null, 0, k, null);
            Assert.AreEqual("Thủy Long Ngâm", sim.SpecOf(0, MoveKind.Special3).Name, "máy chủ dựng đúng bộ chiêu từ Stage / Form / DnaCode");
            Assert.AreEqual("Hô Phong Hoán Vũ", sim.SpecOf(0, MoveKind.Ultimate).Name);
        }
    }
}
