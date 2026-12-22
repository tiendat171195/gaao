using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;

namespace PawAI.Tests
{
    /// <summary>Bảng mục tiêu trong trận tháp phải nói đúng thứ lúc hết trận sẽ tính: sao, thử thách, hạn giờ của từng tầng.</summary>
    public class TowerGoalsTests
    {
        [SetUp]
        public void SetUp() => TowerBook.Rebuild();

        [Test]
        public void EveryFloor_ShowsTwoStars_AndItsTrial()
        {
            foreach (TowerFloor f in TowerBook.Floors)
            {
                List<TowerGoal> l = TowerGoals.Of(f);
                Assert.AreEqual(f.Trial == TowerTrial.None ? 2 : 3, l.Count, f.Code);
                Assert.AreEqual(TowerGoalKind.KeepHp, l[0].Kind);
                Assert.AreEqual(0f, l[0].Seconds);
                StringAssert.Contains(((int)System.Math.Round(TowerBook.Config.TwoStarHp * 100f)).ToString(), l[0].Text);
                Assert.AreEqual(TowerGoalKind.Fast, l[1].Kind);
                Assert.AreEqual(f.TimeTarget, l[1].Seconds, f.Code + ": đếm ngược đúng hạn sao thứ 3");
                StringAssert.Contains(((int)f.TimeTarget).ToString(), l[1].Text);
                foreach (TowerGoal g in l) Assert.IsNotEmpty(g.Text);
                if (f.Trial == TowerTrial.None) continue;
                Assert.AreEqual(TowerGoalKind.Trial, l[2].Kind);
                Assert.AreEqual(f.Trial == TowerTrial.Fast ? TowerBook.Config.TrialFastSeconds : 0f, l[2].Seconds, f.Code);
            }
        }

        [Test]
        public void WhatTheHudShows_IsWhatTheResultPays()
        {
            foreach (TowerFloor f in TowerBook.Floors)
                foreach (float hp in new[] { 0.05f, 0.49f, 0.5f, 0.69f, 0.7f, 0.8f, 1f })
                    foreach (float secs in new[] { 5f, 20f, 29.9f, 30.1f, 44.9f, 45f, 45.1f, 60f, 75f, 89f })
                        foreach (bool guard in new[] { false, true })
                        {
                            int kept = 0;
                            bool trial = false;
                            foreach (TowerGoal g in TowerGoals.Of(f))
                            {
                                bool met = TowerGoals.Met(f, g.Kind, hp, secs, guard);
                                if (g.Kind == TowerGoalKind.Trial) trial = met;
                                else if (met) kept++;
                                if (g.Seconds > 0f && met) Assert.LessOrEqual(secs, g.Seconds + 0.01f, "quá hạn giờ thì dòng phải xám");
                            }
                            string label = $"{f.Code} hp {hp} giây {secs} khiên {guard}";
                            Assert.AreEqual(1 + kept, TowerService.StarsFor(f, true, hp, secs), label);
                            Assert.AreEqual(trial, TowerService.TrialMet(f, true, hp, secs, guard), label);
                        }
        }
    }
}
