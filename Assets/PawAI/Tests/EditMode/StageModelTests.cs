using NUnit.Framework;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Phase 22: model 3D theo tiến hóa (13 file mỗi loài, tìm model gần nhất khi chưa làm đủ) và dáng thân theo cách nuôi
    /// (ăn nhiều thì mập, tập nhiều thì săn chắc, nuôi càng nhiều càng lớn; mức gần đây giảm dần, tổng cả đời không giảm).
    /// </summary>
    public class StageModelTests
    {
        [Test]
        public void Names_FollowStageAndForm()
        {
            Assert.AreEqual("Cat_Baby", ModelCatalog.Name(Species.Cat, EvolutionStage.Baby, AdultForm.None));
            Assert.AreEqual("Cat_Teen", ModelCatalog.Name(Species.Cat, EvolutionStage.Teen, AdultForm.Fire));   // chưa chia hệ: bỏ hệ
            Assert.AreEqual("Cat_Adult_Fire", ModelCatalog.Name(Species.Cat, EvolutionStage.Adult, AdultForm.Fire));
            Assert.AreEqual("Cat_Ultimate_Shadow", ModelCatalog.Name(Species.Cat, EvolutionStage.Ultimate, AdultForm.Shadow));
        }

        [Test]
        public void FullSet_Has12UniqueModels_ChildUsesBaby()
        {
            var set = ModelCatalog.FullSet(Species.Cat);
            Assert.AreEqual(12, set.Count);
            CollectionAssert.AllItemsAreUnique(set);
            CollectionAssert.DoesNotContain(set, "Cat_Child");
            CollectionAssert.Contains(set, "Cat_Baby");
            CollectionAssert.Contains(set, "Cat_Adult_Water");
        }

        [Test]
        public void Candidates_ExactFirst_ThenNearest()
        {
            var u = ModelCatalog.Candidates(Species.Cat, EvolutionStage.Ultimate, AdultForm.Fire);
            Assert.AreEqual("Cat_Ultimate_Fire", u[0]);
            Assert.AreEqual("Cat_Adult_Fire", u[1]);   // chưa có Ultimate thì dùng Adult cùng hệ
            Assert.Less(u.IndexOf("Cat_Teen"), u.IndexOf("Cat_Adult_Water"));   // cùng hệ / chưa chia hệ trước, hệ khác sau cùng

            var c = ModelCatalog.Candidates(Species.Cat, EvolutionStage.Child, AdultForm.None);
            Assert.AreEqual("Cat_Baby", c[0]);   // Child dùng model Baby
            Assert.AreEqual("Cat_Teen", c[1]);
            CollectionAssert.DoesNotContain(c, "Cat_Child");
            CollectionAssert.AllItemsAreUnique(c);
            Assert.AreEqual(14, c.Count);   // 12 model + "Cat_Adult", "Cat_Ultimate" không hệ (dự phòng)

            var a = ModelCatalog.Candidates(Species.Cat, EvolutionStage.Adult, AdultForm.Fire);
            Assert.AreEqual(new[] { "Cat_Adult_Fire", "Cat_Ultimate_Fire", "Cat_Teen" }, a.GetRange(0, 3).ToArray());
        }

        [Test]
        public void ChildOnBabyModel_BiggerAndChubbier()
        {
            Assert.AreEqual(EvolutionStage.Baby, ModelCatalog.StageOf("Cat_Baby", EvolutionStage.Teen));
            Assert.AreEqual(EvolutionStage.Adult, ModelCatalog.StageOf("Tiger_Adult_Fire", EvolutionStage.Baby));
            Assert.AreEqual(EvolutionStage.Teen, ModelCatalog.StageOf("weird", EvolutionStage.Teen));
            Assert.AreEqual(0.84f / 0.72f, ModelCatalog.Rescale(EvolutionStage.Child, EvolutionStage.Baby), 1e-5f);
            Assert.AreEqual(1f, ModelCatalog.Rescale(EvolutionStage.Teen, EvolutionStage.Teen), 1e-6f);
            Assert.Greater(ModelCatalog.ExtraGirth(EvolutionStage.Child, EvolutionStage.Baby), 0f);
            Assert.AreEqual(0f, ModelCatalog.ExtraGirth(EvolutionStage.Baby, EvolutionStage.Baby));
        }

        [Test]
        public void Lifestyle_FoodMakesFat_TrainingMakesFit()
        {
            var lazy = new Lifestyle();
            for (int d = 0; d < 10; d++)
            {
                LifestyleRules.Add(lazy, LifeActivity.Food, 4f);
                LifestyleRules.Decay(lazy, 24);
            }
            var active = new Lifestyle();
            for (int d = 0; d < 10; d++)
            {
                LifestyleRules.Add(active, LifeActivity.Food, 4f);
                LifestyleRules.Add(active, LifeActivity.Move, 6f);
                LifestyleRules.Add(active, LifeActivity.Train, 2f);
                LifestyleRules.Decay(active, 24);
            }
            BodyLook l = LifestyleRules.Body(lazy), a = LifestyleRules.Body(active);
            Assert.Greater(l.Fat, 0.5f);
            Assert.AreEqual(0f, l.Fit, 1e-4f);
            Assert.AreEqual(0f, a.Fat, 1e-4f);
            Assert.Greater(a.Fit, 0.5f);
            Assert.Greater(a.Size, l.Size);   // nuôi nhiều việc hơn thì lớn hơn
        }

        [Test]
        public void Lifestyle_RecentFades_SizeNeverShrinks()
        {
            var x = new Lifestyle();
            LifestyleRules.Add(x, LifeActivity.Food, 30f);
            BodyLook before = LifestyleRules.Body(x);
            LifestyleRules.Decay(x, 24 * LifestyleRules.HalfLifeDays);
            Assert.AreEqual(15f, x.Food, 1e-3f);
            BodyLook after = LifestyleRules.Body(x);
            Assert.Less(after.Fat, before.Fat);   // ăn ít lại thì gầy dần
            Assert.AreEqual(before.Size, after.Size, 1e-6f);

            BodyLook fresh = LifestyleRules.Body(new Lifestyle());
            Assert.AreEqual(LifestyleRules.SizeMin, fresh.Size, 1e-6f);
            Assert.LessOrEqual(LifestyleRules.Body(new Lifestyle { Total = 1e6f }).Size, LifestyleRules.SizeMin + LifestyleRules.SizeGain + 1e-5f);
            Assert.AreEqual(1f, LifestyleRules.Body(null).Size);
        }

        [Test]
        public void Lifestyle_IgnoresBadInput()
        {
            var x = new Lifestyle();
            LifestyleRules.Add(x, LifeActivity.Food, -5f);
            LifestyleRules.Add(x, LifeActivity.Move, float.NaN);
            LifestyleRules.Add(x, LifeActivity.Train, float.PositiveInfinity);
            Assert.AreEqual(0f, x.Total);
        }

        [Test]
        public void GrowthLook_SizeZeroMeansOne()
        {
            var g = new GrowthLook();
            Assert.AreEqual(1f, g.Body.Size);
            g.SetBody(new BodyLook { Fat = 0.4f, Fit = 0.2f, Size = 1.1f });
            Assert.AreEqual(1.1f, g.Body.Size, 1e-6f);
            Assert.AreEqual(0.4f, g.Fat, 1e-6f);
        }
    
        [Test]
        public void ElementFurMix_OnlyAdultAndUltimateWithForm()
        {
            Assert.AreEqual(0f, ModelCatalog.ElementFurMix(EvolutionStage.Teen, AdultForm.Fire));
            Assert.AreEqual(0f, ModelCatalog.ElementFurMix(EvolutionStage.Adult, AdultForm.None));
            Assert.AreEqual(0.3f, ModelCatalog.ElementFurMix(EvolutionStage.Adult, AdultForm.Fire), 1e-6f);
            Assert.Greater(ModelCatalog.ElementFurMix(EvolutionStage.Ultimate, AdultForm.Fire), ModelCatalog.ElementFurMix(EvolutionStage.Adult, AdultForm.Fire));
        }
}
}
