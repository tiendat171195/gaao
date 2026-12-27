using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Battle.View;
using PawAI.Garden.View;
using UnityEngine;
using UnityEngine.UI;

namespace UiPreview.Tests
{
    /// <summary>Bản đồ săn quái có tranh (27/12): nút màn chạm trúng trên mọi cỡ màn, đứng đúng trên đường mòn vẽ trong tranh, map bị mây che thì không bấm lọt.</summary>
    [NonParallelizable]
    public sealed class HuntMapTapTests
    {
        private static readonly string Repo = Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../../.."));

        [SetUp]
        public void Clean()
        {
            GardenUi.Close();
            foreach (GameObject g in GameObject.Roots.ToArray()) Object.Destroy(g);
            UiDump.DryRun = true;
            UiDump.Faults.Clear();
        }

        private static RectTransform Named(string name) => (RectTransform)Object.FindObjectsByType<Image>(FindObjectsSortMode.None).First(g => g.name == name).transform;

        private static RectTransform Stage(string code) =>
            (RectTransform)Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b => b.name == "Stage" + code).transform;

        [TestCase(1080, 1920)]
        [TestCase(1080, 2340)]
        [TestCase(1080, 2640)]
        [TestCase(1536, 2048)]
        [TestCase(750, 1334)]
        public void Every_stage_takes_the_tap_and_sits_on_the_picture(int w, int h)
        {
            Screen.Set(w, h, 0, 0);
            AdventureService adv = Program.HuntAt(13);
            int hunt = -1;
            HuntMapView.Open(adv, 80f, -1, s => hunt = s, () => { }, () => { });
            UiDump.Run(0.5f);
            Assert.That(UiTap.Faults(), Is.Empty);
            for (int i = 0; i < 10; i++)
            {
                RectTransform n = Stage(adv.Stages[10 + i].Code);
                Rect pic = Named("Art").rect;
                Vector2 off = UiTap.Centre(n) - UiTap.Centre(Named("Art"));
                float k = (UiTap.Centre(Stage(adv.Stages[12].Code)) - UiTap.Centre(Stage(adv.Stages[10].Code))).x / ((HuntMapView.Spots[2].x - HuntMapView.Spots[0].x) * pic.width);   // đơn vị canvas -> điểm ảnh
                Assert.That(off.x, Is.EqualTo((HuntMapView.Spots[i].x - 0.5f) * pic.width * k).Within(1.5f));
                Assert.That(off.y, Is.EqualTo((HuntMapView.Spots[i].y - 0.5f) * pic.height * k).Within(1.5f));
                Assert.That(UiTap.Tap(UiTap.Centre(n)), adv.Stages[10 + i].Code);
                UiDump.Run(0.05f);
                Assert.That(UiTap.Sees(adv.Stages[10 + i].Code + " · " + adv.Stages[10 + i].Creature), adv.Stages[10 + i].Code);
            }
            Assert.That(UiTap.Sees("Ấn gặp ở đây"), Is.False, "Dat 27/12: bỏ dòng này");
            Assert.That(hunt, Is.EqualTo(-1), "chọn màn chưa phải là vào săn");
        }

        [Test]
        public void Clouds_cover_the_map_until_the_pet_has_an_element()
        {
            Screen.Set(1080, 2340, 0, 0);
            HuntMapView v = HuntMapView.Open(Program.HuntAt(13), 80f, -1, _ => { }, () => { }, () => { });
            v.ShowMap(3);
            UiDump.Run(0.5f);
            Assert.That(UiTap.Sees("Chờ bé tiến hóa"));
            Assert.That(Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b => b.name.StartsWith("Stage4-")), Is.False);
            Assert.That(Object.FindObjectsByType<Image>(FindObjectsSortMode.None).Any(i => i.name == "Teach"), Is.False, "không lộ chiêu hệ");
        }

        /// <summary>Tranh không bao giờ bẹp hay dài quá 1 phần 6, và không tràn khung.</summary>
        [Test]
        public void Picture_keeps_its_shape_in_any_frame()
        {
            for (float h = 500f; h <= 1800f; h += 50f)
            {
                Vector2 s = HuntMapFit.Size(956f, h);
                float tall = s.y / s.x / (HuntMapView.PicH / HuntMapView.PicW);
                Assert.That(tall, Is.InRange(HuntMapFit.Squash - 0.001f, HuntMapFit.Stretch + 0.001f), h.ToString(CultureInfo.InvariantCulture));
                Assert.That(s.x, Is.LessThanOrEqualTo(956.01f));
                Assert.That(s.y, Is.LessThanOrEqualTo(h + 0.01f));
            }
        }

        /// <summary>Đường mòn vẽ liền trong tranh: chỗ nút trong game phải trùng chỗ nút lúc dựng tranh, và đủ 10 tranh + lớp mây.</summary>
        [Test]
        public void Pictures_were_drawn_for_these_stage_spots()
        {
            string line = File.ReadLines(Path.Combine(Repo, "Tools/Icons/hunt_maps.py")).Single(l => l.StartsWith("SPOTS = "));
            List<float> n = Regex.Matches(line, @"\d*\.\d+").Select(m => float.Parse(m.Value, CultureInfo.InvariantCulture)).ToList();
            Assert.That(n.Count, Is.EqualTo(20));
            for (int i = 0; i < 10; i++)
            {
                Assert.That(n[i * 2], Is.EqualTo(HuntMapView.Spots[i].x).Within(1e-4f));
                Assert.That(n[i * 2 + 1], Is.EqualTo(HuntMapView.Spots[i].y).Within(1e-4f));
                Texture2D t = UiDump.LoadImage("UI/Maps/map" + (i + 1), typeof(Texture2D)) as Texture2D;
                Assert.That(t, Is.Not.Null, "map" + (i + 1));
                Assert.That(t.height / (float)t.width, Is.EqualTo(HuntMapView.PicH / HuntMapView.PicW).Within(0.01f));
            }
            Assert.That(UiDump.LoadImage("UI/Maps/mist", typeof(Texture2D)), Is.Not.Null);
        }
    }
}
