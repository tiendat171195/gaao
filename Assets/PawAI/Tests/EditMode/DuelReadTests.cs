using System;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Các số mà màn trận tháp đọc ra để vẽ: vòng canh đỡ khép dần (Incoming / Parryable), thanh THẾ của trùm quái (Poise01) và thời gian choáng (Dazed01).
    /// Vẽ sai là người chơi canh sai nhịp, nên phải khớp đúng luật đỡ đòn của trận.
    /// </summary>
    public class DuelReadTests
    {
        private static readonly HunterStats Tough = new HunterStats { Hp = 4000, Atk = 14, Def = 20, Spd = 20, Crit = 0 };
        private static readonly HunterStats Plain = new HunterStats { Hp = 4000, Atk = 14, Def = 15, Spd = 20, Crit = 0 };
        private static readonly BattleKit Teen = new BattleKit(BattleElement.Water, (int)EvolutionStage.Teen, (int)Species.Cat, 0);

        private static DuelSimulation Monster(MonsterKind kind, ulong seed = 3) => new DuelSimulation(Tough, Teen, new DuelMonsterSpec { Kind = kind, Stats = Plain }, seed);

        private static void Hug(DuelSimulation s, float gap = 0.25f)
        {
            DuelFighter a = s.Fighters[0], b = s.Fighters[1];
            a.Body.X = b.X - a.Size - b.Size - gap;
            a.Body.Y = b.Y;
        }

        [Test]
        public void Incoming_CountsDownToTheHit_AndTheLastBitIsTheGoldenWindow()
        {
            foreach (MonsterKind kind in new[] { MonsterKind.StoneGolem, MonsterKind.Boar, MonsterKind.Slime })
            {
                DuelSimulation s = Monster(kind);
                float dt = s.Config.TickSeconds, last = -1f;
                int windups = 0, golden = 0;
                for (int k = 0; k < 30 * 25 && !s.IsOver; k++)
                {
                    Hug(s);
                    s.Apply(0, default);
                    s.Step();
                    bool on = s.Incoming(0, out float left, out float total);
                    if (!on)
                    {
                        Assert.IsFalse(s.Parryable(0), "không có đòn nào tới thì không lóe vàng");
                        last = -1f;
                        continue;
                    }
                    Assert.That(left, Is.InRange(0f, total + 1e-3f), kind.ToString());
                    Assert.AreEqual(left <= s.Config.Hunt.ParryWindow, s.Parryable(0), "vòng chạm nhau = đúng lúc đỡ được");
                    if (last < 0f) windups++;
                    else if (left < last) Assert.AreEqual(dt, last - left, dt * 0.6f, "vòng khép đều theo giờ thật của đòn");
                    if (s.Parryable(0)) golden++;
                    last = left;
                }
                Assert.Greater(windups, 3, kind + ": ôm sát thì phải thấy nhiều đòn tới");
                Assert.Greater(golden, windups, kind + ": đòn nào cũng có đoạn lóe vàng");
            }
        }

        [Test]
        public void Incoming_OnlyWhenTheHitCanBeParried()
        {
            DuelSimulation s = Monster(MonsterKind.StoneGolem);
            for (int k = 0; k < 30 * 12; k++)
            {
                DuelFighter a = s.Fighters[0], b = s.Fighters[1];
                a.Body.X = b.X > 0f ? -4.6f : 4.6f;   // luôn ở tít bên kia sân
                a.Body.Y = 0f;
                s.Apply(0, default);
                s.Step();
                Assert.IsFalse(s.Incoming(0, out _, out _), "ngoài tầm đỡ thì không vẽ vòng");
            }
        }

        [Test]
        public void Poise_FillsAsTheBossIsHit_ThenItIsDazed_ThenStartsOver()
        {
            DuelSimulation s = Monster(MonsterKind.StoneGolem);
            Assert.AreEqual(0f, s.Poise01(1), 1e-4f);
            Assert.AreEqual(-1f, s.Poise01(0), "bé không có thanh THẾ");
            Assert.AreEqual(0f, s.Dazed01(0));
            float best = 0f, dazed = 0f;
            bool broke = false;
            for (int k = 0; k < 30 * 60 && !s.IsOver && !broke; k++)
            {
                Hug(s);
                s.Fighters[0].Body.Hp = s.Fighters[0].Body.MaxHp;
                s.Apply(0, s.PounceReady(0) ? DuelCommand.Do(DuelAction.Pounce) : default);
                s.Step();
                Assert.That(s.Poise01(1), Is.InRange(0f, 1f));
                best = Math.Max(best, s.Poise01(1));
                foreach (DuelEvent e in s.Events) broke |= e.Kind == HuntEventKind.Staggered && e.Side == 1;
                dazed = s.Dazed01(1);
            }
            Assert.IsTrue(broke, "đánh mãi thì phải phá được thế");
            Assert.Greater(best, 0.6f, "thanh THẾ đầy dần trước lúc vỡ");
            Assert.Greater(dazed, 0.8f, "vừa vỡ thế: choáng gần trọn");
            float before = dazed;
            for (int k = 0; k < 30 * 8 && s.Dazed01(1) > 0f; k++)
            {
                s.Apply(0, default);
                s.Step();
                Assert.LessOrEqual(s.Dazed01(1), before + 1e-3f, "giờ choáng chỉ cạn dần");
                before = s.Dazed01(1);
            }
            Assert.AreEqual(0f, s.Dazed01(1), "hết choáng");
            Assert.Less(s.Poise01(1), 0.5f, "thanh THẾ tính lại từ đầu");
        }

        [Test]
        public void Villain_HasRageInsteadOfPoise()
        {
            var s = new DuelSimulation(Tough, Plain, Teen, Teen, 5UL);
            Assert.AreEqual(-1f, s.Poise01(1));
            Assert.AreEqual(0f, s.Dazed01(1));
        }
    }
}
