using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>G118 · Bảng mùa: cây nào, model nào thuộc mùa nào, và chỗ bày trong vườn, ven đường dạo.</summary>
    public class SeasonAssetsTests
    {
        private static IEnumerable<YearSeason> Seasons()
        {
            for (int i = 0; i < SeasonCalendar.Count; i++) yield return (YearSeason)i;
        }

        [Test]
        public void EverySeason_HasItsOwnProp_AtEverySpot()
        {
            Assert.AreEqual(SeasonCalendar.Count, Enum.GetValues(typeof(YearSeason)).Length, "thêm mùa nhớ tăng SeasonCalendar.Count");
            var seen = new HashSet<string>();
            foreach (YearSeason s in Seasons())
                for (int i = 0; i < SeasonAssets.Spots; i++)
                {
                    string id = SeasonAssets.PropAt(s, i);
                    Assert.IsNotNull(id, SeasonCalendar.Name(s) + " thiếu món ở chỗ " + i);
                    Assert.IsTrue(seen.Add(id), id + " dùng 2 lần");
                    Assert.IsNotNull(PropCatalog.Get(id), id + " chưa có ô model");
                    foreach (YearSeason o in Seasons()) Assert.AreEqual(o == s, SeasonAssets.In(id, o), id + " ở " + o);
                }
            Assert.IsNull(SeasonAssets.PropAt(null, 0), "chưa biết mùa thì không bày");
        }

        [Test]
        public void EveryTreeAndFlower_IsMarked()
        {
            foreach (TreeKind k in Enum.GetValues(typeof(TreeKind))) Assert.IsNotNull(SeasonAssets.Get("Tree_" + k), "cây " + k + " chưa ghi mùa");
            foreach (FlowerKind k in Enum.GetValues(typeof(FlowerKind))) Assert.IsNotNull(SeasonAssets.Get("Flower_" + k), "hoa " + k + " chưa ghi mùa");
            foreach (ClumpKind k in Enum.GetValues(typeof(ClumpKind))) Assert.IsNotNull(SeasonAssets.Get("Clump_" + k), "khóm " + k + " chưa ghi mùa");
            Assert.IsTrue(SeasonAssets.Get("Tree_Cherry").IsMain(YearSeason.Spring));
            Assert.IsTrue(SeasonAssets.Get("Tree_Maple").IsMain(YearSeason.Autumn));
        }

        [Test]
        public void Unlisted_IsAllYear()
        {
            foreach (YearSeason s in Seasons())
            {
                Assert.IsTrue(SeasonAssets.In("Garden_Barrel", s));
                Assert.IsTrue(SeasonAssets.In("Tree_Oak", s));
            }
            Assert.AreEqual(-1, SeasonAssets.SpotOf("Garden_Barrel"));
            Assert.AreEqual(2, SeasonAssets.SpotOf("Season_2"));
        }

        [Test]
        public void Garden_HasASpot_ForEachOfThem()
        {
            var spots = new HashSet<int>();
            foreach (DressingSpot d in GardenSpots.Dressing)
            {
                if (!(SeasonAssets.SpotOf(d.Slot) is int i) || i < 0) continue;
                spots.Add(i);
                foreach (Vector2 g in YardPlan.Grounds) Assert.Greater(Vector2.Distance(g, d.At), YardPlan.QuietRadius + d.Reach, d.Slot + " chiếm bãi chơi lúc có khách");
            }
            Assert.AreEqual(SeasonAssets.Spots, spots.Count);
        }

        [Test]
        public void Walk_SetsThemBesideThePath_NeverOnIt()
        {
            var map = WalkMap.For(WalkRoute.HillsAndStream);
            WalkScene s = WalkScenery.Build(map);
            Assert.GreaterOrEqual(s.SeasonSpots.Count, 6);
            var kinds = new HashSet<int>();
            foreach (WalkPlacement p in s.SeasonSpots)
            {
                var q = new Vector2(p.Pos.X, p.Pos.Z);
                kinds.Add(p.Seed);
                float d = map.PathDistance(q.X, q.Y, 30f, out int edge, out float along);
                Assert.Greater(d - map.PathHalf(edge, along), 1.1f, "chắn lối ở " + q);
                Assert.Less(d, 5f, "xa lối quá, khó thấy ở " + q);
                Assert.IsFalse(map.Water(q.X, q.Y, out _), "dưới nước ở " + q);
                foreach (SceneryItem it in s.Items)
                    if (it.Block > 0.3f) Assert.Greater(Vector2.Distance(q, new Vector2(it.Pos.X, it.Pos.Z)), 0.8f, "đụng " + it.Slot);
            }
            Assert.AreEqual(SeasonAssets.Spots, kinds.Count, "một chuyến đủ mặt cả 4 món");
        }

        [Test]
        public void Doc_IsPrintedFromTheTable()
        {
            string root = Directory.GetCurrentDirectory();
            while (root != null && !File.Exists(Path.Combine(root, "Docs/SEASON_ASSETS.md"))) root = Path.GetDirectoryName(root);
            if (root == null) Assert.Ignore("không có thư mục Docs cạnh game");
            string garden = Path.Combine(root, "Assets/PawAI/Resources/Garden");
            string want = SeasonAssets.Markdown(p => File.Exists(Path.Combine(garden, p + ".fbx")));
            Assert.AreEqual(want, File.ReadAllText(Path.Combine(root, "Docs/SEASON_ASSETS.md")).Replace("\r\n", "\n"), "chạy lại: dotnet run --project Tools/GardenPreview -- --seasons");
            foreach (YearSeason s in Seasons())
                for (int i = 0; i < SeasonAssets.Spots; i++)
                    Assert.IsTrue(File.Exists(Path.Combine(garden, "Props", SeasonAssets.PropAt(s, i) + ".fbx")), SeasonAssets.PropAt(s, i) + " thiếu file");
        }
    }
}
