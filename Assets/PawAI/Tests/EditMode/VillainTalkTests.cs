using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Lời thoại trùm Leo tháp: đủ câu cho cả 10 trùm, vừa bong bóng 2 dòng, không nhắc loài (bản chỉ có Mèo vẫn đúng), tầng thường im lặng.</summary>
    public class VillainTalkTests
    {
        [SetUp]
        public void SetUp() => TowerBook.Rebuild();

        [Test]
        public void EveryBoss_HasAShortLine_ForEveryMoment()
        {
            var seen = new HashSet<string>();
            foreach (TowerFloor f in TowerBook.Floors)
                foreach (VillainCue cue in (VillainCue[])Enum.GetValues(typeof(VillainCue)))
                {
                    string line = VillainTalk.Line(f, cue);
                    if (!f.Boss)
                    {
                        Assert.IsNull(line, f.Code + ": tầng thường không nói");
                        continue;
                    }
                    Assert.IsNotEmpty(line, f.Code + " " + cue);
                    Assert.LessOrEqual(line.Length, VillainTalk.MaxLength, f.Code + " " + cue + ": quá 2 dòng");
                    Assert.IsTrue(seen.Add(line), f.Code + " " + cue + ": trùng câu của trùm khác");
                    foreach (string word in line.Split(' ', '\n')) Assert.LessOrEqual(word.Length, 14, f.Code + " " + cue);
                    foreach (Species s in (Species[])Enum.GetValues(typeof(Species)))
                        StringAssert.DoesNotContain(" " + SpeciesCatalog.Get(s).Name.ToLowerInvariant() + " ", " " + line.ToLowerInvariant().Replace("\n", " ").Replace("!", " ").Replace(".", " ").Replace(",", " ").Replace("?", " ") + " ", f.Code + " " + cue);
                }
            Assert.AreEqual(50, seen.Count);
            Assert.IsNull(VillainTalk.Line(null, VillainCue.Enter));
        }

        [Test]
        public void EveryLine_HasOneBreak_ForTheTwoLineBubble()
        {
            foreach (TowerFloor f in TowerBook.Floors)
                foreach (VillainCue cue in (VillainCue[])Enum.GetValues(typeof(VillainCue)))
                {
                    string line = VillainTalk.Line(f, cue);
                    if (line == null) continue;
                    string[] part = line.Split('\n');
                    Assert.AreEqual(2, part.Length, f.Code + " " + cue + ": đúng 1 chỗ ngắt");
                    foreach (string p in part)
                    {
                        Assert.AreEqual(p.Trim(), p, f.Code + " " + cue + ": thừa khoảng trắng");
                        Assert.That(p.Length, Is.InRange(3, 24), f.Code + " " + cue);
                    }
                }
        }
    }
}
