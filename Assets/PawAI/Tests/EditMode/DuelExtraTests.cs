using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Chiêu thêm khi đấu 1vs1 / Leo tháp (GDD G96): chỉ dùng được chiêu mang theo, mỗi chiêu hồi riêng, bẫy sập khi đối thủ bước vào.</summary>
    public class DuelExtraTests
    {
        private static BattleKit With(BattleElement e, params SkillId[] ids) => DuelSimulationTests.Cat(e, 3).WithMoves(ids.Aggregate(0, (m, id) => m | SkillBook.Bit(id)));

        private static DuelSimulation Sim(BattleKit a, BattleKit b)
        {
            var s = new DuelSimulation(DuelSimulationTests.Pet, DuelSimulationTests.Pet, a, b, 7UL);
            for (int i = 0; i < 150; i++) s.Step();   // qua đếm ngược / vào tầm
            return s;
        }

        private static bool Use(DuelSimulation s, SkillId id)
        {
            for (int i = 0; i < 200; i++)
            {
                if (s.Apply(0, DuelCommand.Do(DuelMoves.ActionOf(id)))) return true;
                s.Step();
            }
            return false;
        }

        [Test]
        public void ActionCodes_RoundTrip_AndNothingElseIsValid()
        {
            var valid = new HashSet<int>();
            foreach (SkillInfo k in SkillBook.All)
            {
                DuelAction a = DuelMoves.ActionOf(k.Id);
                Assert.AreEqual(k.Id, DuelMoves.SkillOf(a));
                Assert.IsTrue(DuelMoves.Valid((int)a), k.Name);
                valid.Add((int)a);
                DuelCommand c = DuelCommand.Drawn(a, 1);
                Assert.AreEqual(c, DuelCommand.Unpack(c.Pack()), "qua mạng không đổi: " + k.Name);
            }
            Assert.AreEqual(SkillBook.All.Count, valid.Count, "mỗi chiêu 1 mã");
            Assert.IsFalse(DuelMoves.Valid(99));
            Assert.IsFalse(DuelMoves.Valid(-1));
        }

        [Test]
        public void OnlyCarriedSkills_CanBeUsed()
        {
            DuelSimulation s = Sim(With(BattleElement.Fire, SkillId.Bolt, SkillId.Mend), With(BattleElement.Water, SkillId.Slam));
            Assert.IsNotNull(s.Extra(0, DuelMoves.ActionOf(SkillId.Bolt)));
            foreach (SkillId id in new[] { SkillId.Slam, SkillId.Element, SkillId.Guard, SkillId.Ultimate, SkillId.Roar, SkillId.Spirit })
                Assert.IsFalse(s.Apply(0, DuelCommand.Do(DuelMoves.ActionOf(id))), "không mang: " + id);
            Assert.IsTrue(Use(s, SkillId.Bolt));
            Assert.IsFalse(s.ExtraReady(0, DuelMoves.ActionOf(SkillId.Bolt)), "vừa dùng: đang hồi");
            Assert.Greater(s.Cooldown01(0, DuelMoves.ActionOf(SkillId.Bolt)), 0.9f);
            Assert.AreEqual(0f, s.Cooldown01(0, DuelMoves.ActionOf(SkillId.Mend)), "chiêu khác không bị kéo theo");
        }

        [Test]
        public void Mend_Heals()
        {
            DuelSimulation s = Sim(With(BattleElement.None, SkillId.Mend), With(BattleElement.None, SkillId.Slam));
            Hunter h = s.Fighters[0].Body;
            h.Hp = h.MaxHp * 0.4f;
            float hp = h.Hp;
            Assert.IsTrue(Use(s, SkillId.Mend));
            for (int i = 0; i < 2; i++) s.Step();
            Assert.Greater(h.Hp, hp);
        }

        [Test]
        public void Traps_ArmThenSnap_OneOfEachKind()
        {
            foreach (SkillId id in new[] { SkillId.Thorns, SkillId.Net, SkillId.Mine })
            {
                DuelSimulation s = Sim(With(BattleElement.Fire, id), With(BattleElement.Water, SkillId.Slam));
                Assert.IsTrue(Use(s, id), id.ToString());
                Assert.AreEqual(1, s.Traps.Count);
                DuelTrap t = s.Traps[0];
                Hunter foe = s.Fighters[1].Body;
                float hp = foe.Hp;
                for (int i = 0; i < 400 && s.Traps.Contains(t); i++)
                {
                    if (t.Arm <= 0f)
                    {
                        foe.X = t.X;
                        foe.Y = t.Y;
                    }
                    s.Step();
                }
                Assert.IsFalse(s.Traps.Contains(t), id + " sập rồi thì mất");
                Assert.Less(foe.Hp, hp, id + " làm đau");
            }
        }

        /// <summary>Đủ loại chiêu, 2 máy tính riêng: cùng bộ + cùng thao tác thì máu giống nhau từng bit.</summary>
        [Test]
        public void SameInputs_SameFight_BitForBit()
        {
            int all = SkillBook.Everything;
            foreach (SkillId want in SkillBook.All.Select(k => k.Id))
            {
                int moves = SkillBook.Loadout(SkillBook.Bit(want), all, DuelSimulationTests.Cat(BattleElement.Steel, 4));
                float[] Run()
                {
                    var s = new DuelSimulation(DuelSimulationTests.Pet, DuelSimulationTests.Pet, DuelSimulationTests.Cat(BattleElement.Steel, 4).WithMoves(moves),
                                               DuelSimulationTests.Cat(BattleElement.Shadow, 4).WithMoves(moves), 11UL);
                    var acts = SkillBook.All.Where(k => SkillBook.Has(moves, k.Id)).Select(k => DuelMoves.ActionOf(k.Id)).ToArray();
                    for (int i = 0; i < 900; i++)
                    {
                        if (i % 23 == 0) s.Apply(0, DuelCommand.Drawn(acts[i / 23 % acts.Length], 1));
                        if (i % 31 == 0) s.Apply(1, DuelCommand.Drawn(acts[i / 31 % acts.Length], 2));
                        s.Step();
                    }
                    return new[] { s.Fighters[0].Body.Hp, s.Fighters[1].Body.Hp, s.Fighters[0].Body.X, s.Fighters[1].Body.Y };
                }
                CollectionAssert.AreEqual(Run(), Run(), want.ToString());
            }
        }
    }
}
