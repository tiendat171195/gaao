using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace PawAI.Tests
{
    /// <summary>
    /// Ảnh màu riêng của model ngoài (Dat 17/12, bản Android: cây bạch dương, biển Thám hiểm... xám xanh trơn). Unity không phải lúc nào
    /// cũng gắn ảnh nhúng trong FBX vào vật liệu, nên game gắn ảnh riêng Resources/ModelTextures/&lt;TênFile&gt;_Albedo (ModelTextures.Fill).
    /// Gắn model mới mà quên chép ảnh này thì model hiện xám trơn trên máy: test đỏ ngay.
    /// </summary>
    public class ModelTextureTests
    {
        /// <summary>Thư mục có model ngoài game nạp lúc chạy (Resources.Load + ModelTextures.Fill).</summary>
        private static readonly string[] ModelFolders = { "Garden/Models", "Garden/Props", "Battle/Monsters", "Pets/Species" };

        private static string ResourcesFolder()
        {
            foreach (string start in new[] { TestContext.CurrentContext.TestDirectory, Directory.GetCurrentDirectory() })
            {
                var dir = new DirectoryInfo(start);
                while (dir != null)
                {
                    string p = Path.Combine(dir.FullName, "Assets", "PawAI", "Resources");
                    if (Directory.Exists(Path.Combine(p, "ModelTextures"))) return p;
                    dir = dir.Parent;
                }
            }
            return null;
        }

        private static IEnumerable<string> Models(string res)
        {
            foreach (string folder in ModelFolders)
            {
                string d = Path.Combine(res, folder.Replace('/', Path.DirectorySeparatorChar));
                if (!Directory.Exists(d)) continue;
                foreach (string f in Directory.GetFiles(d).OrderBy(x => x, StringComparer.Ordinal))
                {
                    string ext = Path.GetExtension(f).ToLowerInvariant();
                    if (ext == ".fbx" || ext == ".glb" || ext == ".gltf") yield return f;
                }
            }
        }

        private static string AlbedoOf(string res, string model)
        {
            string name = Path.GetFileNameWithoutExtension(model);
            foreach (string ext in new[] { ".jpg", ".jpeg", ".png", ".tga" })
            {
                string p = Path.Combine(res, "ModelTextures", name + "_Albedo" + ext);
                if (File.Exists(p)) return p;
            }
            return null;
        }

        /// <summary>Ảnh nhúng đầu tiên trong FBX nhị phân: thuộc tính Content kiểu 'R' (1 byte 'R' + độ dài uint32 + dữ liệu ảnh).</summary>
        private static byte[] FirstEmbeddedImage(byte[] b, out bool jpeg)
        {
            jpeg = false;
            for (int i = 5; i + 3 < b.Length; i++)
            {
                bool jpg = b[i] == 0xFF && b[i + 1] == 0xD8 && b[i + 2] == 0xFF;
                bool png = b[i] == 0x89 && b[i + 1] == (byte)'P' && b[i + 2] == (byte)'N' && b[i + 3] == (byte)'G';
                if (!jpg && !png) continue;
                if (b[i - 5] != (byte)'R') continue;
                int n = BitConverter.ToInt32(b, i - 4);
                if (n <= 0 || i + n > b.Length) continue;
                jpeg = jpg;
                var img = new byte[n];
                Array.Copy(b, i, img, 0, n);
                return img;
            }
            return null;
        }

        [Test]
        public void EveryShippedModel_HasItsOwnAlbedo_InModelTextures()
        {
            string res = ResourcesFolder();
            Assert.IsNotNull(res, "không thấy Assets/PawAI/Resources/ModelTextures");
            List<string> models = Models(res).ToList();
            Assert.Greater(models.Count, 40, "số model ngoài ít bất thường: sai thư mục?");
            var missing = models.Where(m => AlbedoOf(res, m) == null).Select(Path.GetFileNameWithoutExtension).ToList();
            Assert.IsEmpty(missing, "Model thiếu ảnh màu riêng (sẽ xám trơn trên máy) — chép ảnh nhúng ra Resources/ModelTextures/<Tên>_Albedo.jpg: "
                                    + string.Join(", ", missing));
        }

        [Test]
        public void NewWalkAndGardenModels_17_12_AllHaveAlbedo()
        {
            string res = ResourcesFolder();
            Assert.IsNotNull(res);
            string[] names =
            {
                "Garden/Props/AdventureSign", "Garden/Models/Rock_Grey_Large", "Garden/Models/Rock_Grey_Medium",
                "Garden/Models/Critter_Deer", "Garden/Models/Critter_Duck", "Garden/Models/Critter_Duckling", "Garden/Models/Critter_Fish",
                "Garden/Models/Critter_Frog", "Garden/Models/Critter_Rabbit", "Garden/Models/Critter_Squirrel",
                "Garden/Props/Walk_Bench", "Garden/Props/Walk_Dandelion", "Garden/Props/Walk_Fence", "Garden/Props/Walk_Lantern",
                "Garden/Props/Walk_Lotus", "Garden/Props/Walk_MossStump", "Garden/Props/Walk_Signpost", "Garden/Props/Walk_Wildflowers",
            };
            foreach (string n in names)
            {
                string fbx = Path.Combine(res, n.Replace('/', Path.DirectorySeparatorChar) + ".fbx");
                Assert.IsTrue(File.Exists(fbx), n + ".fbx");
                Assert.IsNotNull(AlbedoOf(res, fbx), n + ": thiếu ảnh màu riêng");
            }
        }

        /// <summary>
        /// 22/12 (Dat: vườn "giống thật hơn"): cây, bụi, lau sậy dựng bằng code với ảnh lá thật thay cho model AI cũ (khối cục, ít lá).
        /// File cũ còn sót lại là game lại đặt nó đè lên cây mới.
        /// </summary>
        [Test]
        public void TreesAndBushes_AreTheNewLeafyOnes_NotOldModels()
        {
            string res = ResourcesFolder();
            Assert.IsNotNull(res);
            foreach (string n in new[] { "Tree_Oak", "Tree_Apple", "Tree_Birch", "Tree_Pine", "Tree_Cherry", "Tree_Willow", "Bush_Round", "Bush_Flower", "Plant_Reeds" })
                Assert.IsFalse(File.Exists(Path.Combine(res, "Garden", "Models", n + ".fbx")), n + ".fbx cũ còn trong Garden/Models");
            foreach (string n in new[] { "FoliageAtlas", "SurfaceDetail", "Ground_Grass", "Ground_Dirt", "Ground_Pebble", "Ground_Rock" })
                Assert.IsTrue(File.Exists(Path.Combine(res, "Garden", "Textures", n + ".png")), "thiếu ảnh Garden/Textures/" + n + ".png");
        }

        [Test]
        public void EmbeddedJpeg_MatchesItsAlbedo_ByteForByte()
        {
            // fit lại FBX (Tools/Blender/garden_slots.py) mà quên cập nhật ảnh riêng → game gắn ảnh cũ lên UV mới (màu loang lổ)
            string res = ResourcesFolder();
            Assert.IsNotNull(res);
            var stale = new List<string>();
            int checkedCount = 0;
            foreach (string m in Models(res))
            {
                if (!m.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) continue;
                string albedo = AlbedoOf(res, m);
                if (albedo == null) continue;   // test trên báo
                byte[] img = FirstEmbeddedImage(File.ReadAllBytes(m), out bool jpeg);
                if (img == null || !jpeg) continue;   // ảnh nhúng PNG (mèo): bản riêng là JPG đã đổi định dạng, không so byte
                checkedCount++;
                if (!img.SequenceEqual(File.ReadAllBytes(albedo))) stale.Add(Path.GetFileNameWithoutExtension(m));
            }
            Assert.Greater(checkedCount, 30);
            Assert.IsEmpty(stale, "Ảnh riêng khác ảnh nhúng trong FBX: " + string.Join(", ", stale));
        }

        /// <summary>
        /// 18/12 (Dat: vườn còn ghế, gốc cây, khay... khối trơn): ô chưa có model riêng mượn model GLB thật của ô cùng kiểu.
        /// Ô mượn phải có file + ảnh màu, ô đích phải là ô có thật — thiếu thì vườn lại về khối trơn.
        /// </summary>
        [Test]
        public void StandIns_PointAtShippedModels_WithAlbedo()
        {
            string res = ResourcesFolder();
            Assert.IsNotNull(res);
            int n = 0;
            foreach (KeyValuePair<string, string> kv in PawAI.Core.PropCatalog.AllStandIns)
            {
                Assert.IsNotNull(PawAI.Core.PropCatalog.Get(kv.Key), "ô " + kv.Key);
                Assert.IsNotNull(PawAI.Core.PropCatalog.Get(kv.Value), "ô mượn " + kv.Value);
                string fbx = Path.Combine(res, "Garden", "Props", kv.Value + ".fbx");
                Assert.IsTrue(File.Exists(fbx), kv.Value + ".fbx");
                Assert.IsNotNull(AlbedoOf(res, fbx), kv.Value + ": thiếu ảnh màu riêng");
                n++;
            }
            Assert.AreEqual("Walk_Bench", PawAI.Core.PropCatalog.StandIn("Decor_Bench"));
            Assert.AreEqual("Walk_MossStump", PawAI.Core.PropCatalog.StandIn("NotebookStump"));
            Assert.IsNull(PawAI.Core.PropCatalog.StandIn("Walk_Bench"), "ô có model riêng không mượn");
            Assert.IsNull(PawAI.Core.PropCatalog.StandIn(null));
            Assert.GreaterOrEqual(n, 2);
        }

        /// <summary>Khay đồ ăn dùng lại model FoodTray (GLB raw-glb #35) đã bỏ táo: còn file, có ảnh màu, khung ô thấp như khay rỗng.</summary>
        [Test]
        public void FoodTray_IsTheEmptiedModel()
        {
            string res = ResourcesFolder();
            Assert.IsNotNull(res);
            string fbx = Path.Combine(res, "Garden", "Props", "FoodTray.fbx");
            Assert.IsTrue(File.Exists(fbx));
            Assert.IsNotNull(AlbedoOf(res, fbx));
            PawAI.Core.PropSlot slot = PawAI.Core.PropCatalog.Get("FoodTray");
            Assert.Less(slot.Size.Y, 0.2f, "khay rỗng: không còn đống táo cao 0,36 m");
            Assert.Less(new FileInfo(fbx).Length, 400000, "18/12: khay gỗ rỗng gen lại (~264 KB), không kèm đống táo");
        }
    }
}
