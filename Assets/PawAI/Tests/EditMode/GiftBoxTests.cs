using System;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Hộp quà bé tặng mỗi ngày (29/12): nắp bật ra không xuyên hộp, không chìm đất, không giật, nằm yên trên cỏ tới lúc thu nhỏ; nút DEV "Ngày mới" có quà lại; múi giờ của máy không đụng tới quà.</summary>
    public class GiftBoxTests
    {
        // cỡ thật của model GiftBox (Tools/Blender/gift_box_open.py): tâm nắp lúc đậy, nửa cao nắp, nửa rộng nắp / cổ hộp, miệng hộp
        private const float Rest = 0.386f, Half = 0.115f, Wide = 0.22f, NeckWide = 0.189f, Mouth = 0.318f;

        [Test]
        public void Lid_StartsWhereItSat_ThenNeverJumps()
        {
            GiftBoxMotion.Pose p = GiftBoxMotion.Lid(GiftBoxMotion.PopAt, Rest, Half);
            Assert.AreEqual(Rest * GiftBoxMotion.Squash(GiftBoxMotion.PopAt).Y, p.At.Y, 1e-4f);
            Assert.AreEqual(0f, p.At.X, 1e-4f);
            Assert.AreEqual(0f, p.Roll, 1e-3f);
            for (float t = GiftBoxMotion.PopAt; t < GiftBoxMotion.Seconds; t += 1f / 240f)
            {
                GiftBoxMotion.Pose q = GiftBoxMotion.Lid(t, Rest, Half);
                Assert.Less(Vector3.Distance(p.At, q.At), 0.02f, "vị trí lúc " + t);
                Assert.Less(Math.Abs(p.Roll + p.Rock - q.Roll - q.Rock), 5f, "góc lúc " + t);
                p = q;
            }
        }

        [Test]
        public void Lid_ClearsTheBox_AndTheGrass()
        {
            for (float t = GiftBoxMotion.PopAt; t < GiftBoxMotion.ShrinkAt; t += 1f / 240f)
            {
                GiftBoxMotion.Pose p = GiftBoxMotion.Lid(t, Rest, Half);
                float a = -(p.Roll + p.Rock) * (float)Math.PI / 180f, c = (float)Math.Cos(a), s = (float)Math.Sin(a), top = Mouth * GiftBoxMotion.Squash(t).Y;
                bool lifting = p.At.X < 0.01f;   // còn trùm quanh cổ hộp thì phải lên thẳng, chưa nghiêng
                for (int i = 0; i <= 20; i++)
                foreach (float v in new[] { -Half, 0f, 0.07f })   // mép dưới, giữa, mặt trên của nắp (nơ mềm, không tính)
                {
                    float u = (i / 10f - 1f) * Wide, x = p.At.X + u * c - v * s, y = p.At.Y + u * s + v * c;
                    Assert.Greater(y, -0.03f, "chìm đất lúc " + t);
                    if (lifting) Assert.Less(Math.Abs(p.Roll), 8f, "nghiêng lúc còn trong hộp " + t);
                    else Assert.IsFalse(Math.Abs(x) < NeckWide - 0.005f && y < top - 0.02f, "nắp cắt vào hộp lúc " + t + " (" + x + ", " + y + ")");
                }
            }
        }

        [Test]
        public void Lid_LandsUpright_NextToTheBox_AndStaysThere()
        {
            float land = GiftBoxMotion.LandAt(Rest, Half);
            Assert.That(land, Is.InRange(0.6f, 1.2f));
            Assert.Greater(GiftBoxMotion.ShrinkAt - land, 1f, "đủ lâu để nhìn");
            Assert.Greater(GiftBoxMotion.Landing.X - Wide, Wide, "không đè lên hộp");
            GiftBoxMotion.Pose p = GiftBoxMotion.Lid(GiftBoxMotion.ShrinkAt, Rest, Half);
            Assert.AreEqual(360f, p.Roll, 1e-3f);
            Assert.AreEqual(0f, p.Rock, 0.2f);
            Assert.AreEqual(Half, p.At.Y, 1e-4f);
            Assert.AreEqual(1f, GiftBoxMotion.Shrink(GiftBoxMotion.ShrinkAt), 1e-4f);
            Assert.AreEqual(0f, GiftBoxMotion.Shrink(GiftBoxMotion.Seconds), 1e-4f);
        }

        /// <summary>Đúng cách game thật tính ngày (GameBootstrap): lịch có chốt chặn đồng hồ.</summary>
        private static (GardenFixture f, BondService bond) Real()
        {
            var f = new GardenFixture();
            var calendar = new GameCalendar(f.Pets, f.Time);
            var bond = new BondService(f.Pets, f.Health, f.Time, f.Bus, new TestWallet(), new TestSeedBag(), calendar.Clock);
            bond.AddForDebug(f.Pets.Config.Bond.LevelAt[f.Pets.Config.Bond.GiftLevel]);
            return (f, bond);
        }

        [Test]
        public void DevNewDay_BringsTheGiftBack_WithTheRealCalendar()
        {
            (GardenFixture _, BondService bond) = Real();
            Assert.IsTrue(bond.GiftReady);
            Assert.Greater(bond.OpenGift().Coins, 0);
            Assert.IsFalse(bond.GiftReady);
            bond.NewDayForDebug();
            Assert.IsTrue(bond.GiftReady, "nút DEV Ngày mới");
            bond.Dispose();
        }

        [Test]
        public void Gift_ComesOncePerGameDay_WhateverTheHour()
        {
            (GardenFixture f, BondService bond) = Real();
            int opened = 0;
            for (int h = 0; h < 72; h++)
            {
                if (f.Pets.Current.IsSleeping) f.Pets.Current.IsSleeping = false;
                if (bond.GiftReady && bond.OpenGift().Coins > 0) opened++;
                f.Time.Advance(TimeSpan.FromHours(1));
            }
            Assert.That(opened, Is.InRange(3, 4), "72 giờ chạm 3 hoặc 4 ngày game");
            bond.Dispose();
        }
    }
}
