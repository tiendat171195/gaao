using NUnit.Framework;
using PawAI.Battle;

namespace PawAI.Tests
{
    /// <summary>Model ngoài cho quái (Resources/Battle/Monsters): tên file khớp Docs/MODEL_GEN_PLAN.md, bề cao bằng bản code, chỉ quái thường nhận màu vùng.</summary>
    public class MonsterModelCatalogTests
    {
        [Test]
        public void FileNames_MatchPlan()
        {
            Assert.AreEqual("Mon_Slime", MonsterModelCatalog.FileName(MonsterKind.Slime));
            Assert.AreEqual("Mon_Bat", MonsterModelCatalog.FileName(MonsterKind.Bat));
            Assert.AreEqual("Mon_Mushroom", MonsterModelCatalog.FileName(MonsterKind.Mushroom));
            Assert.AreEqual("Mon_Golem", MonsterModelCatalog.FileName(MonsterKind.Golem));
            Assert.AreEqual("Mon_KingSlime", MonsterModelCatalog.FileName(MonsterKind.KingSlime));
            Assert.AreEqual("Mon_MushroomKing", MonsterModelCatalog.FileName(MonsterKind.MushroomKing));
            Assert.AreEqual("Mon_StoneGolem", MonsterModelCatalog.FileName(MonsterKind.StoneGolem));
            Assert.AreEqual("Battle/Monsters/Mon_Bat", MonsterModelCatalog.Path(MonsterKind.Bat));
            Assert.IsNull(MonsterModelCatalog.FileName(MonsterKind.Boar));
            Assert.IsNull(MonsterModelCatalog.Path(MonsterKind.CrystalGolem));
        }

        [Test]
        public void Height_FollowsSize_AndTintOnlyCommonMonsters()
        {
            Assert.AreEqual(0.32f * 1.7f, MonsterModelCatalog.Height(MonsterKind.Slime, 0.32f), 1e-5f);
            Assert.AreEqual(0.25f * 2f, MonsterModelCatalog.Height(MonsterKind.Bat, 0.25f), 1e-5f);
            Assert.AreEqual(0.9f * 2.6f, MonsterModelCatalog.Height(MonsterKind.StoneGolem, 0.9f), 1e-5f);
            Assert.Greater(MonsterModelCatalog.Height(MonsterKind.KingSlime, 0.85f), MonsterModelCatalog.Height(MonsterKind.Slime, 0.32f));
            Assert.IsTrue(MonsterModelCatalog.Tinted(MonsterKind.Slime));
            Assert.IsTrue(MonsterModelCatalog.Tinted(MonsterKind.Golem));
            Assert.IsFalse(MonsterModelCatalog.Tinted(MonsterKind.KingSlime));
            Assert.IsFalse(MonsterModelCatalog.Tinted(MonsterKind.StoneGolem));
        }
    }
}
