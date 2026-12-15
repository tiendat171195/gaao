using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Phase 20.5: tập tính vườn theo loài + bé tự khoe kỹ năng — mỗi loài trưng bày có tập tính riêng (mèo đuổi bướm, hổ rình mồi, chim bay
    /// quanh cây, rắn phơi nắng, rồng bay lượn), chọn theo tính nết / giờ / trời, không làm khi ngủ / ốm / mệt / đói / chưa tới giờ, giãn cách
    /// giữa các lần; khoe kỹ năng = 1 chiêu đã mở của đúng bộ chiêu Loài × Hệ; PetBrain chuyển sang hoạt động tập tính và tự thôi khi hết giờ.
    /// </summary>
    public class HabitTests
    {
        private static GardenFixture Fixture(Species s, int variant = 0)
        {
            var f = new GardenFixture(3);
            PetData pet = f.Pets.Current;
            pet.Dna = DnaGenerator.Random(new SeededRandom(5), 1, s, variant);
            pet.Needs.Energy = 90f;
            pet.Needs.Satiety = 90f;
            return f;
        }

        private static BrainData Traits(float playful = 0.5f, float brave = 0.5f, float clingy = 0.5f, float greedy = 0.5f, float competitive = 0.5f, float curious = 0.5f, float lazy = 0.5f) =>
            new BrainData { Traits = new List<float> { playful, brave, clingy, greedy, competitive, curious, lazy } };

        [Test]
        public void ShowcaseSpecies_HaveTheirOwnHabits()
        {
            CollectionAssert.Contains(HabitService.HabitsOf(Species.Cat), HabitKind.ChaseButterfly);
            CollectionAssert.Contains(HabitService.HabitsOf(Species.Tiger), HabitKind.Prowl);
            CollectionAssert.Contains(HabitService.HabitsOf(Species.Sparrow), HabitKind.CircleTree);
            CollectionAssert.Contains(HabitService.HabitsOf(Species.Snake), HabitKind.Sunbathe);
            CollectionAssert.Contains(HabitService.HabitsOf(Species.Dragon), HabitKind.SkyLoop);
            CollectionAssert.DoesNotContain(HabitService.HabitsOf(Species.Snake), HabitKind.ChaseButterfly, "rắn không đuổi bướm");
            CollectionAssert.DoesNotContain(HabitService.HabitsOf(Species.Cat), HabitKind.SkyLoop, "mèo không bay");
            foreach (Species s in Enum.GetValues(typeof(Species)))
            {
                HabitKind[] h = HabitService.HabitsOf(s);
                Assert.Greater(h.Length, 0, s + " có ít nhất 1 tập tính");
                foreach (HabitKind k in h) Assert.IsFalse(string.IsNullOrEmpty(PetVoices.Glyph(HabitService.VoiceOf(k))), k + " có tiếng kêu");
            }
        }

        [Test]
        public void PlayHabits_OnlyWhenHappyAndRested()
        {
            CollectionAssert.Contains(HabitService.HabitsOf(Species.Cat), HabitKind.Zoomies);
            CollectionAssert.Contains(HabitService.HabitsOf(Species.Cat), HabitKind.PounceLeaf);
            CollectionAssert.Contains(HabitService.HabitsOf(Species.Cat), HabitKind.BellyUp, "mèo nằm ngửa phơi bụng");
            CollectionAssert.Contains(HabitService.WithoutPlay(HabitService.HabitsOf(Species.Cat)), HabitKind.BellyUp, "buồn / mệt vẫn nằm ngửa nghỉ được");
            Assert.Greater(HabitService.SecondsOf(HabitKind.BellyUp), 6f);
            CollectionAssert.DoesNotContain(HabitService.HabitsOf(Species.Snake), HabitKind.ChaseTail, "rắn không đuổi đuôi");
            CollectionAssert.DoesNotContain(HabitService.WithoutPlay(HabitService.HabitsOf(Species.Cat)), HabitKind.RollGrass);
            Assert.Greater(HabitService.Weight(HabitKind.Zoomies, Traits(playful: 0.95f), 12f, false), HabitService.Weight(HabitKind.Zoomies, Traits(playful: 0.1f), 12f, false));

            foreach (bool happy in new[] { true, false })
            {
                GardenFixture f = Fixture(Species.Cat);
                f.Pets.Current.Needs.Mood = happy ? 90f : 20f;
                var h = new HabitService(f.Pets) { Hour = () => 10f, Rainy = () => false };
                var seen = new HashSet<HabitKind>();
                for (int i = 0; i < 40; i++)
                {
                    h.Tick(h.Config.HabitGapSeconds + h.Config.FirstDelaySeconds + 1f);
                    HabitPlan p = h.Pick(0.0, 0.99, i / 40.0);
                    if (p != null) seen.Add(p.Kind);
                }
                bool played = false;
                foreach (HabitKind k in seen) played |= HabitService.IsPlay(k);
                Assert.AreEqual(happy, played, happy ? "bé vui: có lúc tự chơi" : "bé buồn: không nghịch");
            }
        }

        [Test]
        public void Weights_FollowTimeWeatherAndTraits()
        {
            BrainData b = Traits();
            Assert.AreEqual(0f, HabitService.Weight(HabitKind.Sunbathe, b, 22f, false), "đêm không phơi nắng");
            Assert.AreEqual(0f, HabitService.Weight(HabitKind.Sunbathe, b, 12f, true), "mưa không phơi nắng");
            Assert.Greater(HabitService.Weight(HabitKind.Sunbathe, b, 12f, false), 0f);
            Assert.AreEqual(0f, HabitService.Weight(HabitKind.ChaseButterfly, b, 21f, false), "đêm không có bướm");
            Assert.Less(HabitService.Weight(HabitKind.SkyLoop, b, 12f, true), HabitService.Weight(HabitKind.SkyLoop, b, 12f, false), "mưa ít bay");
            Assert.Greater(HabitService.Weight(HabitKind.Sunbathe, Traits(lazy: 0.95f), 12f, false), HabitService.Weight(HabitKind.Sunbathe, Traits(lazy: 0.1f), 12f, false), "bé lười thích phơi nắng hơn");
            Assert.Greater(HabitService.Weight(HabitKind.ChaseButterfly, Traits(playful: 0.95f), 12f, false), HabitService.Weight(HabitKind.ChaseButterfly, Traits(playful: 0.1f), 12f, false), "bé ham chơi thích đuổi bướm hơn");
            Assert.AreEqual(HabitKind.None, HabitService.Choose(new[] { HabitKind.Sunbathe }, b, 23f, false, HabitKind.None, 0.5), "chỉ có tập tính không làm được lúc này: thôi");
        }

        [Test]
        public void Pick_RespectsSleepIllnessHungerAndCooldowns()
        {
            GardenFixture f = Fixture(Species.Cat);
            var h = new HabitService(f.Pets) { Hour = () => 10f, Rainy = () => false };
            Assert.IsNull(h.Pick(0.0, 0.9, 0.1), "mới mở vườn: chờ chút");
            h.Tick(h.Config.FirstDelaySeconds + 1f);
            HabitPlan p = h.Pick(0.0, 0.99, 0.1);
            Assert.IsNotNull(p);
            CollectionAssert.Contains(HabitService.HabitsOf(Species.Cat), p.Kind);
            Assert.Greater(p.Seconds, 3f);
            Assert.IsNull(h.Pick(0.0, 0.99, 0.1), "vừa làm xong: giãn cách");
            h.Tick(h.Config.HabitGapSeconds + 1f);
            Assert.IsNotNull(h.Pick(0.0, 0.99, 0.5));
            Assert.IsNull(h.Pick(0.99, 0.99, 0.5), "roll cao: lần này bé không làm");

            h.Tick(h.Config.HabitGapSeconds + 1f);
            f.Pets.Current.IsSleeping = true;
            Assert.IsNull(h.Pick(0.0, 0.99, 0.5), "đang ngủ");
            f.Pets.Current.IsSleeping = false;
            f.Pets.Current.Needs.Satiety = 5f;
            Assert.IsNull(h.Pick(0.0, 0.99, 0.5), "đói");
            f.Pets.Current.Needs.Satiety = 90f;
            f.Pets.Current.Needs.Energy = 10f;
            Assert.IsNull(h.Pick(0.0, 0.99, 0.5), "mệt");
            f.Pets.Current.Needs.Energy = 90f;
            f.Pets.Current.Health.Stage = HealthStage.Sick;
            Assert.IsNull(h.Pick(0.0, 0.99, 0.5), "ốm");
        }

        [Test]
        public void SkillShow_UsesAnUnlockedSkillOfTheFormsOwnSet()
        {
            var kit = new BattleKit(BattleElement.Fire, (int)EvolutionStage.Adult, (int)Species.Cat, 0);
            var names = new HashSet<string>();
            for (int slot = 0; slot < 4; slot++)
            {
                SkillSpec s = FormSkills.SlotSpec(kit, slot);
                if (s != null) names.Add(s.Name);
            }
            for (int i = 0; i < 20; i++)
            {
                HabitPlan p = HabitService.SkillShow(kit, i / 20.0);
                Assert.IsNotNull(p);
                Assert.AreEqual(HabitKind.SkillShow, p.Kind);
                CollectionAssert.Contains(names, p.SkillName, "chiêu khoe phải là chiêu của Mèo Hỏa Ngục");
                Assert.AreEqual(BattleElement.Fire, p.Element);
                Assert.AreEqual(VoiceMood.Happy, p.Voice, "khoe chiêu: kêu vui (không có câu viết sẵn)");
            }
            Assert.IsNull(HabitService.SkillShow(new BattleKit(BattleElement.Fire, (int)EvolutionStage.Baby, (int)Species.Cat, 0), 0.5), "Baby chưa có chiêu");
            Assert.IsNull(HabitService.SkillShow(new BattleKit(BattleElement.None, (int)EvolutionStage.Adult, (int)Species.Cat, 0), 0.5), "chưa có hệ");

            HabitPlan dragon = HabitService.SkillShow(new BattleKit(BattleElement.Fire, (int)EvolutionStage.Adult, (int)Species.Dragon, 0), 0.0);
            Assert.IsTrue(dragon.Upward, "rồng phun lửa lên trời");
            HabitPlan claw = HabitService.SkillShow(new BattleKit(BattleElement.Fire, (int)EvolutionStage.Child, (int)Species.Cat, 0), 0.0);
            Assert.IsFalse(claw.Upward, "vuốt lửa: cào vào mục tiêu trước mặt");
        }

        [Test]
        public void Pick_ShowsSkillWhenTheBrainWantsAndRespectsSkillGap()
        {
            GardenFixture f = Fixture(Species.Snake);
            f.Pets.Current.Brain = Traits(playful: 0.9f, brave: 0.9f, competitive: 0.9f);
            var kit = new BattleKit(BattleElement.Steel, (int)EvolutionStage.Adult, (int)Species.Snake, 0);
            var h = new HabitService(f.Pets) { Kit = () => kit, Hour = () => 11f, Rainy = () => false };
            h.ClearCooldowns();
            HabitPlan p = h.Pick(0.0, 0.0, 0.3);
            Assert.AreEqual(HabitKind.SkillShow, p.Kind, "bé hiếu thắng, gan dạ: khoe kỹ năng");
            h.Tick(h.Config.HabitGapSeconds + 1f);
            HabitPlan q = h.Pick(0.0, 0.0, 0.3);
            Assert.AreNotEqual(HabitKind.SkillShow, q.Kind, "vừa khoe: lần sau làm tập tính thường");
        }

        [Test]
        public void Brain_EntersHabit_MovesOnRequest_AndEndsOnTime()
        {
            GardenFixture f = Fixture(Species.Sparrow);
            var plan = new HabitPlan { Kind = HabitKind.CircleTree, Seconds = 60f, Voice = VoiceMood.Happy };
            bool asked = false;
            f.Brain.WantsHabit = roll =>
            {
                asked = true;
                return plan;
            };
            for (int i = 0; i < 300 && f.Brain.Activity != PetActivity.Habit; i++) f.Simulate(0.1f);
            Assert.IsTrue(asked, "bé rảnh tự quyết việc thì hỏi luật tập tính");
            Assert.AreEqual(PetActivity.Habit, f.Brain.Activity);
            Assert.AreSame(plan, f.Brain.Habit);
            Assert.IsFalse(f.Brain.IsMoving);
            f.Brain.HabitMove(f.Pos + new Vector2(2f, 0f), true);
            Assert.IsTrue(f.Brain.IsMoving);
            Assert.IsTrue(f.Brain.Run);
            f.Brain.HabitHold();
            Assert.IsFalse(f.Brain.IsMoving);
            f.Brain.WantsHabit = null;
            f.Brain.EndHabit();
            Assert.AreEqual(PetActivity.Idle, f.Brain.Activity, "View báo xong: thôi tập tính");
            Assert.IsNull(f.Brain.Habit);

            Assert.IsTrue(f.Brain.BeginHabit(new HabitPlan { Kind = HabitKind.PerchTree, Seconds = 2f }, f.Pos));
            f.Simulate(2.5f);
            Assert.AreNotEqual(PetActivity.Habit, f.Brain.Activity, "hết giờ: tự thôi");
            Assert.IsNull(f.Brain.Habit);
        }

        [Test]
        public void Brain_PlayerCommandInterruptsHabit()
        {
            GardenFixture f = Fixture(Species.Cat);
            Assert.IsTrue(f.Brain.BeginHabit(new HabitPlan { Kind = HabitKind.ChaseButterfly, Seconds = 10f }, f.Pos));
            Assert.IsTrue(f.Brain.CommandMoveTo(f.Pos + new Vector2(3f, 0f), f.Pos));
            f.Simulate(0.2f);
            Assert.AreEqual(PetActivity.MoveTo, f.Brain.Activity);
            Assert.IsNull(f.Brain.Habit, "bạn gọi bé đi chỗ khác: thôi tập tính");
        }
    }
}
