using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>
    /// Ô model đồ vật (Resources/Garden/Props): tên khớp Docs/MODEL_GEN_PLAN.md, không trùng ô cảnh vật, đủ ô cho mọi loại quả / phụ kiện /
    /// đồ chơi / đồ trang trí, tự khớp model AI (co đều, đặt gốc, quay mặt trước về camera, xoay 90° khi nằm sai trục, nhận ra model nằm / sai đơn vị).
    /// </summary>
    public class PropCatalogTests
    {
        private static readonly string[] PlanNames =
        {
            "Zone_Bed", "FoodTray", "Prop_Apple", "Zone_Shop", "Mailbox", "Dummy_0", "ArenaGate", "Prop_Strawberry", "Prop_Carrot", "Prop_DishBowl",
            "Acc_Bow", "Acc_Beanie", "Toy_Ball",
            // Phase 3 của plan (bộ nạp có sẵn, chưa gen)
            "Prop_Blueberry", "Prop_Pumpkin", "Prop_FruitBasket", "Prop_CookPot", "Prop_Porridge",
            "Toy_FeatherWand", "Toy_BubbleMachine", "Acc_Scarf", "Acc_Crown", "AdventureSign", "NotebookStump", "FarmBed",
            "Decor_Lanterns", "Decor_Bench", "Decor_Windmill", "Decor_FlowerArch", "Prop_EggNest",
            // quầy hàng làm lại 18/12 (Docs/SHOP_MODELS_TODO.md)
            "Shop_Kibble", "Shop_Fish", "Shop_Apple", "Shop_Milk", "Shop_Pate", "Shop_Porridge", "Shop_FireworksSmall", "Shop_FireworksBig",
            "Shop_SkyLantern", "Shop_Medicine", "Shop_StrongMedicine", "Shop_Vitamin", "Shop_EnergyDrink",
            // đồ cảnh cố định trong vườn (22/12, Tools/Blender/garden_build.py)
            "Garden_Bridge", "Garden_StoneLantern", "Garden_NightLamp", "Garden_HutLamp", "Garden_Barrel", "Garden_WoodPile", "Garden_Pots", "Garden_BirdHouse",
            // món nhỏ thay khối ghép (23/12)
            "Garden_SandCorner", "Prop_TreasureChest", "Prop_Pate",
        };

        [Test]
        public void Names_Unique_MatchPlan_AndNotScenery()
        {
            var names = new HashSet<string>();
            foreach (PropSlot s in PropCatalog.Slots)
            {
                Assert.IsTrue(names.Add(s.Name), "trùng tên ô " + s.Name);
                Assert.AreSame(s, PropCatalog.Get(s.Name));
                Assert.IsFalse(string.IsNullOrEmpty(s.Title), s.Name);
                Assert.IsNull(SceneryCatalog.Get(s.Name), s.Name + " trùng ô cảnh vật");
                Assert.Greater(s.Target, 0f, s.Name);
                Assert.Greater(s.TriBudget, 0, s.Name);
            }
            foreach (string n in PlanNames) Assert.IsNotNull(PropCatalog.Get(n), "plan có " + n + " mà game chưa có ô");
            Assert.IsNull(PropCatalog.Get("Không_Có"));
            Assert.IsNull(PropCatalog.Get(null));
        }

        [Test]
        public void EveryKind_HasSlot()
        {
            foreach (CropKind k in Enum.GetValues(typeof(CropKind))) Assert.IsNotNull(PropCatalog.Get(PropCatalog.CropSlot(k)), k.ToString());
            foreach (AccessoryKind k in Enum.GetValues(typeof(AccessoryKind)))
                if (k != AccessoryKind.None) Assert.IsNotNull(PropCatalog.Get(PropCatalog.AccessorySlot(k)), k.ToString());
            foreach (DecorKind k in Enum.GetValues(typeof(DecorKind)))
                if (k != DecorKind.None) Assert.IsNotNull(PropCatalog.Get(PropCatalog.DecorSlot(k)), k.ToString());
            foreach (ToyKind k in Enum.GetValues(typeof(ToyKind)))
                if (PropCatalog.ToySlot(k) is string t) Assert.IsNotNull(PropCatalog.Get(t), k.ToString());
            Assert.IsNull(PropCatalog.AccessorySlot(AccessoryKind.None));
            Assert.IsNull(PropCatalog.DecorSlot(DecorKind.None));
        }

        [Test]
        public void Variants_NamedAndPickedDeterministically()
        {
            Assert.AreEqual("FarmBed", PropCatalog.VariantName("FarmBed", 0));
            Assert.AreEqual("FarmBed_2", PropCatalog.VariantName("FarmBed", 1));
            Assert.AreEqual(0, PropCatalog.PickVariant(7, 1));
            var seen = new HashSet<int>();
            for (int i = 0; i < 40; i++)
            {
                int v = PropCatalog.PickVariant(i, 3);
                Assert.That(v, Is.InRange(0, 2));
                Assert.AreEqual(v, PropCatalog.PickVariant(i, 3));
                seen.Add(v);
            }
            Assert.AreEqual(3, seen.Count, "món liền số phải ra đủ các kiểu");
        }

        [Test]
        public void Fit_GardenProp_ScalesToHeight_BottomOnGround_FacesCamera()
        {
            PropSlot s = PropCatalog.Get("Mailbox");   // khớp theo bề cao 1.3 m
            // file AI: cao 2.6, lệch gốc, đáy ở y = 1
            PropFitResult r = PropCatalog.Fit(s, new Vector3(1f, 1f, 2f), new Vector3(2f, 3.6f, 3.5f), 900);
            Assert.AreEqual(0.5f, r.Scale, 1e-4f);
            Assert.AreEqual(180, r.Yaw, "đồ trong vườn quay mặt trước (+Z của file) về camera (−Z)");
            Assert.IsFalse(r.Turn90);
            Assert.AreEqual(0f, r.Min.Y, 1e-4f, "đáy chạm đất");
            Assert.AreEqual(1.3f, r.Size.Y, 1e-4f);
            Assert.AreEqual(0f, r.Min.X + r.Max.X, 1e-4f, "giữa khối ở X = 0");
            Assert.AreEqual(0f, r.Min.Z + r.Max.Z, 1e-4f, "giữa khối ở Z = 0");
            Assert.AreEqual(0.5f, r.Size.X, 1e-4f);
            Assert.AreEqual(0.75f, r.Size.Z, 1e-4f);
            Assert.IsTrue(r.Ok);
            Assert.IsFalse(r.UnitSuspect);
        }

        [Test]
        public void Fit_ModelBuiltInMeters_KeepsItsOrigin_OtherSizesStillFit()
        {
            // cầu gỗ dựng đúng mét: chân cầu nằm dưới mặt đất, giữ nguyên gốc để mặt ván khớp chỗ bé đi
            PropSlot slot = PropCatalog.Get("Garden_Bridge");
            Assert.IsTrue(slot.Exact);
            Vector3 half = slot.Size * 0.5f, min = new Vector3(-half.X, -0.3f, -half.Z), max = new Vector3(half.X, slot.Size.Y - 0.3f, half.Z);
            PropFitResult f = PropCatalog.Fit(slot, min, max, 2600);
            Assert.AreEqual(1f, f.Scale, 1e-5f);
            Assert.AreEqual(180f, f.Yaw, 1e-3f, "mặt trước quay về camera");
            Assert.Less(f.Offset.Length(), 1e-4f, "gốc của file là chân món, không kê đáy lên mặt đất");
            // model khác cỡ (AI gen): vẫn co theo ô + đặt đáy lên mặt đất như mọi món
            PropFitResult g = PropCatalog.Fit(slot, min * 0.4f, max * 0.4f, 2600);
            Assert.AreEqual(2.5f, g.Scale, 0.02f);
            Assert.Greater(g.Offset.Y, 0.2f);
        }

        [Test]
        public void Fit_Accessory_KeepsFront_AndCentersHandheld()
        {
            PropSlot bow = PropCatalog.Get("Acc_Bow");
            PropFitResult r = PropCatalog.Fit(bow, new Vector3(-2f, 0f, -1f), new Vector3(2f, 2f, 1f), 500);
            Assert.AreEqual(0, r.Yaw, "phụ kiện: +Z của file = hướng mặt bé");
            Assert.AreEqual(1.1f / 4f, r.Scale, 1e-4f);
            Assert.AreEqual(0f, r.Min.Y + r.Max.Y, 1e-4f, "gốc ở tâm khối");

            PropSlot apple = PropCatalog.Get("Prop_Apple");
            r = PropCatalog.Fit(apple, new Vector3(0f, 0f, 0f), new Vector3(30f, 32f, 29f), 400);   // file theo cm
            Assert.AreEqual(0.3f, r.Size.Y, 1e-4f);
            Assert.AreEqual(0f, r.Min.Y + r.Max.Y, 1e-4f);
            Assert.IsTrue(r.UnitSuspect, "co 100 lần: báo lệch đơn vị nhưng vẫn dùng");
            Assert.IsTrue(r.Ok);
        }

        [Test]
        public void Fit_LongAxis_Turns90()
        {
            PropSlot bed = PropCatalog.Get("FarmBed");   // 18/12: luống thẳng dài theo X
            PropFitResult r = PropCatalog.Fit(bed, new Vector3(-0.54f, 0f, -1.32f), new Vector3(0.54f, 0.2f, 1.32f), 800);   // model dài theo Z
            Assert.IsTrue(r.Turn90);
            Assert.Greater(r.Size.X, r.Size.Z, "sau khi xoay: dài theo X");
            Assert.AreEqual(3.3f, Math.Max(r.Size.X, r.Size.Z), 1e-3f);

            PropSlot bench = PropCatalog.Get("Decor_Bench");   // ghế dài theo X, model đã đúng trục
            r = PropCatalog.Fit(bench, new Vector3(-0.8f, 0f, -0.25f), new Vector3(0.8f, 1f, 0.25f), 2000);
            Assert.IsFalse(r.Turn90);
            Assert.AreEqual(1f, r.Scale, 1e-4f);
        }

        [Test]
        public void Fit_FlagsLyingModel_AndTriangleBudget()
        {
            PropSlot dummy = PropCatalog.Get("Dummy_0");   // đứng cao 2.05 m
            // file trục Z lên: nằm dài 2 m theo Z, cao 0.3
            PropFitResult r = PropCatalog.Fit(dummy, new Vector3(-0.3f, 0f, -1f), new Vector3(0.3f, 0.3f, 1f), 1000);
            Assert.IsTrue(r.LyingSuspect);
            Assert.IsFalse(r.Ok);
            StringAssert.Contains("nằm", PropCatalog.Verdict(dummy, r, 1000));

            r = PropCatalog.Fit(dummy, new Vector3(-0.3f, 0f, -0.3f), new Vector3(0.3f, 2f, 0.3f), 20000);
            Assert.IsFalse(r.TrisOk);
            StringAssert.Contains("ngân sách", PropCatalog.Verdict(dummy, r, 20000));
            r = PropCatalog.Fit(dummy, new Vector3(-0.3f, 0f, -0.3f), new Vector3(0.3f, 2f, 0.3f), 3000);
            StringAssert.StartsWith("đạt", PropCatalog.Verdict(dummy, r, 3000));
        }

        [Test]
        public void RotateBox_MatchesUnityYaw()
        {
            // Unity: Euler(0, 90, 0) * (1, 0, 0) = (0, 0, −1); * (0, 0, 1) = (1, 0, 0)
            Vector3 mn = new Vector3(1f, 0f, 0f), mx = new Vector3(1f, 0f, 0f);
            PropCatalog.RotateBox(90, ref mn, ref mx);
            Assert.AreEqual(new Vector3(0f, 0f, -1f), mn);
            mn = mx = new Vector3(0f, 0f, 1f);
            PropCatalog.RotateBox(90, ref mn, ref mx);
            Assert.AreEqual(new Vector3(1f, 0f, 0f), mn);
            mn = new Vector3(1f, 0f, 2f);
            mx = new Vector3(3f, 1f, 5f);
            PropCatalog.RotateBox(180, ref mn, ref mx);
            Assert.AreEqual(new Vector3(-3f, 0f, -5f), mn);
            Assert.AreEqual(new Vector3(-1f, 1f, -2f), mx);
            mn = new Vector3(1f, 0f, 2f);
            mx = new Vector3(3f, 1f, 5f);
            PropCatalog.RotateBox(270, ref mn, ref mx);   // (x, z) → (−z, x)
            Assert.AreEqual(new Vector3(-5f, 0f, 1f), mn);
            Assert.AreEqual(new Vector3(-2f, 1f, 3f), mx);
        }
    }
}
