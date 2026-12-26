using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Garden.View;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UiPreview.Tests
{
    /// <summary>Màn chọn 1 trong 4 mẫu mèo (26/12), chạm thật từng chỗ trên 3 cỡ màn.</summary>
    [NonParallelizable]
    public sealed class CatPickTapTests
    {
        [SetUp]
        public void Clean()
        {
            GardenUi.Close();
            foreach (GameObject g in GameObject.Roots.ToArray()) Object.Destroy(g);
            UiDump.DryRun = true;
            UiDump.Faults.Clear();
        }

        [TestCase(1080, 1920, 0, 0)]
        [TestCase(1080, 2400, 90, 40)]
        [TestCase(1536, 2048, 0, 0)]
        [TestCase(750, 1334, 0, 0)]
        public void Every_cat_age_reroll_and_choose_take_the_tap(int w, int h, int top, int bottom)
        {
            Screen.Set(w, h, top, bottom);
            var log = new List<string>();
            List<PetDna> four = Program.OpenCatPick(8, log);
            UiDump.Run(0.8f);
            Assert.That(UiTap.Faults(), Is.Empty);
            Assert.That(log, Is.EqualTo(new[] { "xem 0" }), "mở màn: bé đầu tiên đã lên khung to");
            Assert.That(Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b => b.name == "Close"), Is.False, "phải chọn 1 bé mới vào game được");
            Assert.That(UiTap.Top(new Vector2(3f, 3f)), Is.Not.Null, "chạm ngoài thẻ không lọt xuống vườn");

            foreach (int i in new[] { 2, 1, 3, 0 })
            {
                log.Clear();
                Assert.That(UiTap.TapText(CatWords.Short(four[i])), four[i].ToString());
                Assert.That(log, Is.EqualTo(new[] { "xem " + i }));
                Assert.That(UiTap.Sees(SpeciesCatalog.NameOf(four[i])));
                Assert.That(UiTap.Sees(CatWords.Line(four[i])));
                List<Color> faces = Enumerable.Range(0, 4).Select(k => Object.FindObjectsByType<Image>(FindObjectsSortMode.None).Single(g => g.name == "Face" && g.transform.parent.name == "Cat" + k).color).ToList();
                Assert.That(faces.Where((c, k) => k != i).Distinct().Count(), Is.EqualTo(1), "3 bé chưa chọn cùng 1 màu giấy");
                Assert.That(faces[i], Is.Not.EqualTo(faces[(i + 1) % 4]), "bé đang chọn khác màu");
                UiDump.Run(0.2f);
            }

            log.Clear();
            Assert.That(UiTap.TapText("Lúc lớn"));
            Assert.That(UiTap.TapText("Lúc lớn"));
            Assert.That(UiTap.TapText("Lúc nhỏ"));
            Assert.That(log, Is.EqualTo(new[] { "lớn", "nhỏ" }));

            Graphic view = UiTap.Top(UiTap.Centre((RectTransform)Object.FindObjectsByType<RawImage>(FindObjectsSortMode.None).Single(g => g.name == "View").transform));
            Assert.That(view.gameObject.GetComponent<CatPickDrag>(), Is.Not.Null, "kéo giữa khung to là xoay bé, không vướng gì che");

            for (int left = 3; left > 0; left--)
            {
                var before = four.ToList();
                Assert.That(UiTap.TapText("Xem 4 bé khác (" + left + ")"));
                Assert.That(four.Intersect(before), Is.Empty);
                foreach (PetDna d in four) Assert.That(UiTap.Sees(CatWords.Short(d)));
                UiDump.Run(0.2f);
            }
            Assert.That(UiTap.TapText("Hết lượt đổi"), Is.False, "nút đã tắt");
            Assert.That(UiTap.TapText(CatWords.Short(four[2])));
            log.Clear();
            Vector2 take = UiTap.Centre(Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Single(t => t.text == "Chọn bé này").rectTransform);
            Assert.That(UiTap.Tap(take));
            UiTap.Tap(take);   // chạm đúp
            Assert.That(log, Is.EqualTo(new[] { "chọn 2" }));
            Assert.That(GardenUi.IsOpen, Is.False);
        }

        /// <summary>Có gì khác đòi mở thẻ lúc đang chọn mèo: màn chọn không bị thay.</summary>
        [Test]
        public void Other_cards_cannot_replace_the_pick_screen()
        {
            Screen.Set(1080, 1920);
            var log = new List<string>();
            Program.OpenCatPick(8, log);
            GardenUi.ShowChoice("Bật thông báo?", "", new[] { "Có", "Để sau" }, i => { });
            UiDump.Run(0.5f);
            Assert.That(UiTap.Sees("Chọn bé này"));
            Assert.That(UiTap.TapText("Chọn bé này"));
            Assert.That(log.Last(), Is.EqualTo("chọn 0"));
        }
    }
}
