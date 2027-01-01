using System.Linq;
using NUnit.Framework;
using PawAI.Garden.View;
using PawAI.Pet;
using UnityEngine;

namespace UiPreview.Tests
{
    /// <summary>G104: chạm thật vào đám mây suy nghĩ trên đầu bé (3 cỡ màn): đúng mây mới nhận, đang nghĩ dở thì chạm lọt xuống vườn.</summary>
    [NonParallelizable]
    public sealed class ThoughtTapTests
    {
        [SetUp]
        public void Clean()
        {
            GardenUi.Close();
            foreach (GameObject g in GameObject.Roots.ToArray())
                if (g.name != "Main Camera" && g.name != "Sun") Object.Destroy(g);
            if (Camera.main == null)
            {
                var cam = new GameObject("Main Camera").AddComponent<Camera>();
                Camera.main = cam;
            }
            UiDump.DryRun = true;
            UiDump.Faults.Clear();
        }

        private static PetThought Thought(string words) => new PetThought { Key = "drive:VisitPond", Pics = { ThoughtPic.Bath, ThoughtPic.Night, ThoughtPic.Pond }, Words = words };

        [TestCase(1080, 1920)]
        [TestCase(1080, 2400)]
        [TestCase(1536, 2048)]
        public void Cloud_takes_the_tap_only_when_there_is_something_to_hear(int w, int h)
        {
            Screen.Set(w, h, 0, 0);
            int taps = 0;
            PetTalkView v = Program.Talk(new Vector2(540f, 900f));
            v.ThoughtTapped = () => taps++;
            PetThought t = Thought(null);
            v.Think(t, true);
            UiDump.Run(0.6f);
            RectTransform cloud = Find("Cloud");
            Assert.That(UiTap.Top(UiTap.Centre(cloud)), Is.Null, "AI đang nghĩ: mây không chặn chạm vườn");

            t.Words = "Tối nào mình cũng ra hồ chơi";
            v.Think(t, false);
            UiDump.Run(0.6f);
            cloud = Find("Cloud");
            Assert.That(UiTap.Tap(UiTap.Centre(cloud)));
            Assert.That(taps, Is.EqualTo(1));
            Assert.That(UiTap.Top(new Vector2(w * 0.5f, h * 0.1f)), Is.Null, "ngoài mây vẫn là vườn");
            Assert.That(UiTap.Faults(), Is.Empty);

            PetThought gone = null;
            v.ThoughtFaded = x => gone = x;
            UiDump.Run(12f);
            Assert.That(gone, Is.SameAs(t), "hết giờ thì mây tan, không đứng mãi");
            Assert.That(v.Cloud.Visible, Is.False);
        }

        [Test]
        public void Cloud_never_leaves_the_screen_even_with_pet_at_the_edge()
        {
            Screen.Set(1080, 1920, 0, 0);
            foreach (float x in new[] { 20f, 540f, 1060f })
            {
                PetTalkView v = Program.Talk(new Vector2(x, 900f));
                v.Think(Thought("Nắng đẹp quá, mình nằm đây cả ngày cũng được, bạn ngồi cạnh mình nha"), false);
                UiDump.Run(0.8f);
                RectTransform c = Find("Cloud");
                float half = c.rect.width * c.parent.localScale.x * 0.5f, left = UiTap.Centre(c).x - half, right = UiTap.Centre(c).x + half;
                Assert.That(left, Is.GreaterThan(0f), "bé ở x = " + x);
                Assert.That(right, Is.LessThan(1080f), "bé ở x = " + x);
                Object.Destroy(v.gameObject);
            }
        }

        private static RectTransform Find(string name) =>
            (RectTransform)Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).Last(r => r.name == name && r.gameObject.activeInHierarchy);
    }
}
