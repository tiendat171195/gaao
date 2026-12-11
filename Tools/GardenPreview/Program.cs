using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Numerics;
using Newtonsoft.Json;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Pet;

namespace PawAI.Tools.GardenPreview
{
    /// <summary>
    /// Xuất cảnh vật vườn Phase 21 cho Blender (ảnh xem trước = đúng lưới game dựng lúc chạy, chỉ khác shader):
    ///   - &lt;thư mục&gt;/terrain.ply, solid.ply, foliage.ply, grass.ply, water.ply, glow.ply, pet.ply (1 bé mèo làm thước đo)
    ///   - LeafAtlas.png, GroundDetail.png, SurfaceDetail.png
    ///   - scene.json: góc camera giống game (nhìn chéo 50°, cách 12,5 m, góc nhìn dọc 40°, màn dọc) + vài góc toàn cảnh, hướng nắng, sương
    /// Tọa độ giữ kiểu Unity (x phải, y lên, z vào trong); garden_render.py tự đổi sang Blender.
    /// </summary>
    public static class Program
    {
        public static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--slots") return Slots(args.Length > 1 ? args[1] : "garden_slots");
            string outDir = args.Length > 0 ? args[0] : "garden_preview";
            // --models <thư mục>: món có FBX ngoài (<thư mục>/<Ô>.fbx, như Resources/Garden/Models) không dựng bằng code mà ghi vào scene.json
            // (models: ô, file, chỗ, xoay, tỉ lệ) để garden_render.py nạp FBX đặt vào — xem model AI trong vườn như game
            string modelDir = null;
            for (int a = 1; a < args.Length - 1; a++)
                if (args[a] == "--models") modelDir = args[a + 1];
            Directory.CreateDirectory(outDir);
            var sw = Stopwatch.StartNew();
            GardenLayout layout = GardenLayout.CreateDefault();
            var terrain = new GardenTerrain(layout);
            TerrainMeshes tm = TerrainMesher.Build(terrain);
            long tTerrain = sw.ElapsedMilliseconds;
            SceneryPlan plan = SceneryPlan.Build(terrain);
            long tPlan = sw.ElapsedMilliseconds;
            List<GrassField.Chunk> grass = GrassField.Build(plan);
            long tGrass = sw.ElapsedMilliseconds;
            var external = new List<object>();
            bool HasModel(SceneryItem it) => modelDir != null && !string.IsNullOrEmpty(it.Slot) && File.Exists(Path.Combine(modelDir, it.Slot + ".fbx"));
            foreach (SceneryItem it in plan.Items)
                if (HasModel(it))
                    external.Add(new { slot = it.Slot, file = Path.GetFullPath(Path.Combine(modelDir, it.Slot + ".fbx")), pos = V(it.Pos), yaw = it.Yaw, scale = SceneryCatalog.ModelScale(it) });
            List<MeshData> props = SceneryMeshes.Batch(plan.Items, 8f, it => !HasModel(it), "Props");
            long tProps = sw.ElapsedMilliseconds;

            // gộp theo vật liệu
            var byMat = new Dictionary<SceneryMat, MeshData>();
            void Take(MeshData m)
            {
                if (m == null) return;
                foreach (SceneryMat mat in Enum.GetValues(typeof(SceneryMat)))
                {
                    if (!m.Has(mat)) continue;
                    if (!byMat.TryGetValue(mat, out MeshData dst)) byMat[mat] = dst = new MeshData(mat.ToString());
                    AppendSub(dst, m, mat);
                }
            }
            foreach (MeshData c in tm.Chunks) Take(c);
            Take(tm.PondWater);
            Take(tm.StreamWater);
            Take(SkyGen.Mountains(41));
            foreach (MeshData p in props) Take(p);
            var lawn = new MeshData("lawn");   // thảm cỏ riêng 1 tệp: game tắt đổ bóng cho cỏ (nhẹ máy) → Blender cũng tắt
            foreach (GrassField.Chunk g in grass)
                foreach (SceneryMat mat in Enum.GetValues(typeof(SceneryMat)))
                    if (g.Near.Has(mat)) AppendSub(lawn, g.Near, mat);
            WritePly(Path.Combine(outDir, "lawn.ply"), lawn);

            var stats = new Dictionary<string, object>();
            foreach (KeyValuePair<SceneryMat, MeshData> kv in byMat)
            {
                if (!kv.Value.IsValid(out string why)) Console.WriteLine("LỖI lưới " + kv.Key + ": " + why);
                WritePly(Path.Combine(outDir, kv.Key.ToString().ToLowerInvariant() + ".ply"), kv.Value);
                stats[kv.Key.ToString()] = new { verts = kv.Value.VertexCount, tris = kv.Value.TriangleCount };
            }
            var byKind = new Dictionary<string, int[]>();   // số món, tam giác theo loại món (để tối ưu)
            foreach (SceneryItem it in plan.Items)
            {
                MeshData one = SceneryMeshes.For(it);
                string k = it.Kind + (it.Inside ? "" : "_out");
                if (!byKind.TryGetValue(k, out int[] acc)) byKind[k] = acc = new int[2];
                acc[0]++;
                acc[1] += one.TriangleCount;
            }
            foreach (var kv in byKind) Console.WriteLine("  " + kv.Key.PadRight(16) + " x" + kv.Value[0].ToString().PadLeft(4) + "  " + kv.Value[1].ToString().PadLeft(7) + " tam giác");
            int grassTris = 0;
            foreach (GrassField.Chunk g in grass) grassTris += g.Near.TriangleCount;

            // 1 bé mèo Adult ở bãi tắm (thước đo cỡ: bé cao ~0,6 m) + 1 bé ở giữa vườn
            var pets = new List<object>();
            PetDna dna = DnaGenerator.Random(new SeededRandom(700 + (ulong)Species.Cat), 1, Species.Cat, 0);
            SculptSpec spec = SpeciesSculpt.For(dna, EvolutionStage.Adult, AdultForm.Fire);
            SculptMesh sm = Sculptor.Build(spec);
            var pet = new MeshData("pet");
            for (int i = 0; i < sm.VertexCount; i++) pet.AddVertex(sm.Positions[i] * spec.Scale, sm.Normals[i], sm.Colors[i]);
            for (int i = 0; i < sm.Triangles.Length; i += 3) pet.AddTri(SceneryMat.Solid, sm.Triangles[i], sm.Triangles[i + 1], sm.Triangles[i + 2]);
            WritePly(Path.Combine(outDir, "pet.ply"), pet);
            Vector2 beach = terrain.Pond.BeachPoint(-0.55f);
            pets.Add(new { pos = V(new Vector3(beach.X, terrain.HeightAt(beach), beach.Y)), yaw = 210f });
            pets.Add(new { pos = V(new Vector3(layout.PetSpawn.X, terrain.HeightAt(layout.PetSpawn), layout.PetSpawn.Y)), yaw = 180f });

            foreach (TexData t in new[] { TextureGen.LeafAtlas(), TextureGen.GroundDetail(), TextureGen.SurfaceDetail(), TextureGen.Cloud(), AtmosphereTextures.CloudShadow(), AtmosphereTextures.ButterflyAtlas(), AtmosphereTextures.DriftLeaf() })
                WritePng(Path.Combine(outDir, t.Name + ".png"), t);

            // góc camera: giống GardenCamera (focus + 0,5 m, Euler(pitch, yaw, 0) × (0, 0, −dist)), góc nhìn dọc 40°, màn dọc 9:19,5
            var cams = new List<object>
            {
                GameCam("game_spawn", terrain, layout.PetSpawn, 0f, 50f, 12.5f),
                GameCam("game_pond", terrain, terrain.Pond.BeachPoint(0.2f) + new Vector2(0.6f, 0.4f), 0f, 50f, 11f),
                GameCam("game_house", terrain, new Vector2(-5.6f, -0.6f), 0f, 50f, 12.5f),
                GameCam("game_terrace", terrain, new Vector2(0.5f, 5.2f), 0f, 48f, 12.5f),
                GameCam("game_memorial", terrain, new Vector2(7.2f, 9.6f), -15f, 46f, 11.5f),
                GameCam("game_low", terrain, new Vector2(0f, 2f), 0f, 30f, 20f),
                GameCam("game_side", terrain, new Vector2(5.5f, 2f), -70f, 40f, 13f),
                new { name = "overview", pos = V(new Vector3(-16f, 22f, -26f)), target = V(new Vector3(1.5f, 0f, 2f)), fov = 42f, w = 1600, h = 900 },
                new { name = "waterfall", pos = V(new Vector3(4.2f, 2.6f, 2.4f)), target = V(new Vector3(8.1f, 0.25f, 6.6f)), fov = 45f, w = 1200, h = 900 },
            };
            var scene = new
            {
                cameras = cams,
                pets,
                models = external,
                sun = new { pitch = 50f, yaw = -35f },
                fog = new { start = 32f, end = 210f, color = new[] { 0.78f, 0.88f, 0.94f } },
                waterLevel = terrain.WaterLevel,
                stats,
                grassTris,
                items = plan.Items.Count,
                trees = plan.Trees.Count,
                ms = new { terrain = tTerrain, plan = tPlan - tTerrain, grass = tGrass - tPlan, props = tProps - tGrass, total = sw.ElapsedMilliseconds },
            };
            File.WriteAllText(Path.Combine(outDir, "scene.json"), JsonConvert.SerializeObject(scene, Formatting.Indented));
            Console.WriteLine(JsonConvert.SerializeObject(new { scene.stats, grassTris, scene.items, scene.trees, scene.ms }, Formatting.Indented));
            return 0;
        }

        /// <summary>
        /// Phase 21.6 — khuôn ô model cảnh vật: mỗi ô của SceneryCatalog 1 món chuẩn (gốc ở (0,0,0), không xoay, tỉ lệ 1) →
        ///   &lt;ô&gt;.ply (lưới game dựng, tọa độ Unity) + slots.json (cỡ đo, tam giác, số món trong vườn, tỉ lệ, điểm gắn nhà, chỗ chim đậu)
        ///   + slots.md (bảng cho Docs/GARDEN_SPEC.md). Tools/Blender/garden_slots.py đọc để xuất FBX khuôn + ảnh bảng ô.
        /// </summary>
        private static int Slots(string outDir)
        {
            Directory.CreateDirectory(outDir);
            GardenLayout layout = GardenLayout.CreateDefault();
            var terrain = new GardenTerrain(layout);
            SceneryPlan plan = SceneryPlan.Build(terrain);
            var slots = new List<object>();
            var md = new System.Text.StringBuilder();
            md.AppendLine("| Ô (tên file) | Món | Trong vườn | Cỡ chuẩn R × C × S (m) | Game co giãn theo | Tam giác bản code | Ngân sách |");
            md.AppendLine("|---|---|---|---|---|---|---|");
            int bad = 0;
            foreach (SlotInfo info in SceneryCatalog.Slots)
            {
                SceneryItem std = SceneryCatalog.Standard(plan, info.Name);
                if (std == null)
                {
                    Console.WriteLine("THIẾU món chuẩn cho ô " + info.Name);
                    bad++;
                    continue;
                }
                MeshData mesh;
                var anchors = new Dictionary<string, float[]>();
                var perches = new List<float[]>();
                object block = null;
                if (std.Kind == PropKind.Tree)
                {
                    TreeModel tm = TreeGen.Build(std.Tree, std.Seed, 1f);
                    mesh = tm.Mesh;
                    for (int i = 0; i < tm.Perches.Count; i++)
                        if (tm.Perches[i].Y >= 1f && tm.Perches[i].Y <= 3.6f) perches.Add(V(tm.Perches[i]));   // cùng khoảng cao game chọn cành đậu
                }
                else if (std.Kind == PropKind.House)
                {
                    StructureModel sm = StructureGen.Cottage(std.Seed);
                    mesh = sm.Mesh;
                    foreach (KeyValuePair<string, Vector3> a in sm.Anchors) anchors[a.Key] = V(a.Value);
                    block = new { center = V(sm.BlockCenter), size = V(sm.BlockSize) };
                }
                else mesh = SceneryMeshes.For(std);   // hoa / nấm: tỉ lệ 1 = món chuẩn (bản code co giãn lúc đặt, như model ngoài)
                Vector3 mn = new Vector3(float.MaxValue), mx = new Vector3(float.MinValue);
                foreach (Vector3 q in mesh.Pos)
                {
                    mn = Vector3.Min(mn, q);
                    mx = Vector3.Max(mx, q);
                }
                Vector3 size = mx - mn;
                int n = 0, nIn = 0;
                float sMin = float.MaxValue, sMax = 0f;
                foreach (SceneryItem it in plan.Items)
                {
                    if (it.Slot != info.Name) continue;
                    n++;
                    if (it.Inside) nIn++;
                    float k = SceneryCatalog.ModelScale(it);
                    sMin = Math.Min(sMin, k);
                    sMax = Math.Max(sMax, k);
                }
                // cỡ ghi trong danh mục phải khớp bản code (± 6 cm hoặc 8%)
                Vector3 d = Vector3.Abs(size - info.Size);
                bool ok = d.X <= Math.Max(0.06f, 0.08f * info.Size.X) && d.Y <= Math.Max(0.06f, 0.08f * info.Size.Y) && d.Z <= Math.Max(0.06f, 0.08f * info.Size.Z);
                if (!ok) bad++;
                Console.WriteLine($"{info.Name,-18} n={n,4} (trong {nIn,3})  tỉ lệ {sMin:0.00}–{sMax:0.00}  đo {size.X:0.00} × {size.Y:0.00} × {size.Z:0.00}" +
                                  $"  (danh mục {info.Size.X:0.00} × {info.Size.Y:0.00} × {info.Size.Z:0.00}{(ok ? "" : "  ← LỆCH")})  đáy {mn.Y:0.00}  {mesh.TriangleCount} tam giác");
                WritePly(Path.Combine(outDir, info.Name + ".ply"), mesh);
                WriteSlotMesh(Path.Combine(outDir, info.Name + ".json"), info, mesh, anchors, perches);   // khuôn FBX (Tools/Blender/garden_slots.py)
                slots.Add(new
                {
                    name = info.Name, title = info.Title, kind = info.Kind.ToString(), size = V(size), min = V(mn), max = V(mx), catalog = V(info.Size),
                    tris = mesh.TriangleCount, budget = info.TriBudget, count = n, inside = nIn, scaleMin = sMin, scaleMax = sMax, rule = info.ScaleRule,
                    anchors, perches, block,
                });
                string range = sMax - sMin > 0.005f ? " (" + Vn(sMin) + "–" + Vn(sMax) + " lần)" : "";
                md.AppendLine($"| `{info.Name}` | {info.Title} | {n} | {Vn(size.X)} × {Vn(size.Y)} × {Vn(size.Z)} | {info.ScaleRule}{range} | {VnInt(mesh.TriangleCount)} | ≤ {VnInt(info.TriBudget)} |");
            }
            WritePng(Path.Combine(outDir, "LeafAtlas.png"), TextureGen.LeafAtlas());   // ảnh lá cho vật liệu PawAI_Foliage của khuôn (xem trong Blender)
            File.WriteAllText(Path.Combine(outDir, "slots.json"), JsonConvert.SerializeObject(new { slots }, Formatting.Indented));
            File.WriteAllText(Path.Combine(outDir, "slots.md"), md.ToString());
            Console.WriteLine(bad == 0 ? "SLOTS_OK " + slots.Count + " ô" : "SLOTS_FAIL " + bad + " ô lệch / thiếu");
            return bad == 0 ? 0 : 1;
        }

        /// <summary>
        /// Lưới đầy đủ của món chuẩn cho khuôn FBX (tọa độ Unity, tỉ lệ 1): mỗi vật liệu 1 phần (chỉ các đỉnh phần đó dùng) với vị trí, pháp tuyến,
        /// màu đỉnh RGBA (A = độ lay theo gió), UV0 (ô trong ảnh lá), Extra (UV1 4 số: bóng, phát sáng, thớ dọc, lốm đốm) + mốc / chỗ đậu.
        /// </summary>
        private static void WriteSlotMesh(string path, SlotInfo info, MeshData m, Dictionary<string, float[]> anchors, List<float[]> perches)
        {
            var parts = new List<object>();
            for (int k = 0; k < m.Tris.Length; k++)
            {
                List<int> t = m.Tris[k];
                if (t.Count == 0) continue;
                var map = new Dictionary<int, int>();
                var pos = new List<double>();
                var nrm = new List<double>();
                var col = new List<double>();
                var uv = new List<double>();
                var extra = new List<double>();
                var tris = new List<int>(t.Count);
                foreach (int vi in t)
                {
                    if (!map.TryGetValue(vi, out int ni))
                    {
                        ni = map.Count;
                        map[vi] = ni;
                        Vector3 p = m.Pos[vi], q = m.Nrm[vi];
                        Vector4 c = m.Col[vi], e = m.Extra[vi];
                        Vector2 u = m.Uv[vi];
                        pos.AddRange(new[] { R(p.X, 5), R(p.Y, 5), R(p.Z, 5) });
                        nrm.AddRange(new[] { R(q.X, 4), R(q.Y, 4), R(q.Z, 4) });
                        col.AddRange(new[] { R(c.X, 4), R(c.Y, 4), R(c.Z, 4), R(c.W, 4) });
                        uv.AddRange(new[] { R(u.X, 5), R(u.Y, 5) });
                        extra.AddRange(new[] { R(e.X, 4), R(e.Y, 4), R(e.Z, 4), R(e.W, 4) });
                    }
                    tris.Add(ni);
                }
                parts.Add(new { mat = ((SceneryMat)k).ToString(), pos, nrm, col, uv, extra, tris });
            }
            var data = new { slot = info.Name, kind = info.Kind.ToString(), title = info.Title, min = V(info.Min), max = V(info.Max), budget = info.TriBudget, parts, anchors, perches };
            File.WriteAllText(path, JsonConvert.SerializeObject(data));
        }

        private static double R(float v, int digits) => Math.Round(v, digits);

        /// <summary>Số kiểu Việt: 4,24 (dấu phẩy thập phân), 6.229 (dấu chấm hàng nghìn).</summary>
        private static string Vn(float v) => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');

        private static string VnInt(int v) => v.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.');

        private static object GameCam(string name, GardenTerrain t, Vector2 focus, float yaw, float pitch, float dist)
        {
            var f = new Vector3(focus.X, t.HeightAt(focus) + 0.5f, focus.Y);
            // Unity Euler(pitch, yaw, 0) × (0, 0, −dist) = Ry(yaw) · Rx(pitch) · v
            float p = pitch * (float)Math.PI / 180f, y = yaw * (float)Math.PI / 180f;
            var v = new Vector3(0f, (float)Math.Sin(p) * dist, -(float)Math.Cos(p) * dist);
            var r = new Vector3(v.X * (float)Math.Cos(y) + v.Z * (float)Math.Sin(y), v.Y, -v.X * (float)Math.Sin(y) + v.Z * (float)Math.Cos(y));
            return new { name, pos = V(f + r), target = V(f), fov = 40f, w = 540, h = 1170 };
        }

        private static float[] V(Vector3 v) => new[] { v.X, v.Y, v.Z };

        private static void AppendSub(MeshData dst, MeshData src, SceneryMat mat)
        {
            var map = new Dictionary<int, int>();
            List<int> tris = src.Tris[(int)mat];
            for (int i = 0; i < tris.Count; i++)
            {
                int s = tris[i];
                if (!map.TryGetValue(s, out int d))
                {
                    d = dst.AddVertex(src.Pos[s], src.Nrm[s], src.Col[s], src.Uv[s], src.Extra[s]);
                    map[s] = d;
                }
                dst.Tris[(int)mat].Add(d);
            }
        }

        /// <summary>PLY nhị phân: x y z nx ny nz (float), red green blue alpha (uchar), s t (float).</summary>
        private static void WritePly(string path, MeshData m)
        {
            int tris = m.TriangleCount;
            using var fs = File.Create(path);
            using var bw = new BinaryWriter(fs);
            string header = "ply\nformat binary_little_endian 1.0\nelement vertex " + m.VertexCount +
                            "\nproperty float x\nproperty float y\nproperty float z\nproperty float nx\nproperty float ny\nproperty float nz\n" +
                            "property uchar red\nproperty uchar green\nproperty uchar blue\nproperty uchar alpha\nproperty float s\nproperty float t\n" +
                            "element face " + tris + "\nproperty list uchar int vertex_indices\nend_header\n";
            bw.Write(System.Text.Encoding.ASCII.GetBytes(header));
            for (int i = 0; i < m.VertexCount; i++)
            {
                Vector3 p = m.Pos[i], n = m.Nrm[i];
                Vector4 c = m.Col[i];
                Vector2 uv = m.Uv[i];
                bw.Write(p.X); bw.Write(p.Y); bw.Write(p.Z);
                bw.Write(n.X); bw.Write(n.Y); bw.Write(n.Z);
                bw.Write(B(c.X)); bw.Write(B(c.Y)); bw.Write(B(c.Z)); bw.Write(B(c.W));
                bw.Write(uv.X); bw.Write(uv.Y);
            }
            foreach (List<int> t in m.Tris)
                for (int i = 0; i + 2 < t.Count; i += 3)
                {
                    bw.Write((byte)3);
                    bw.Write(t[i]); bw.Write(t[i + 1]); bw.Write(t[i + 2]);
                }
        }

        private static byte B(float v) => (byte)Math.Round(Math.Clamp(v, 0f, 1f) * 255f);

        // ------------------------------------------------------------------ PNG (đủ dùng: RGBA 8 bit, không nén lọc)

        private static void WritePng(string path, TexData t)
        {
            using var fs = File.Create(path);
            fs.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            var ihdr = new byte[13];
            BE(ihdr, 0, t.Width);
            BE(ihdr, 4, t.Height);
            ihdr[8] = 8;   // 8 bit
            ihdr[9] = 6;   // RGBA
            Chunk(fs, "IHDR", ihdr);
            using var raw = new MemoryStream();
            for (int y = t.Height - 1; y >= 0; y--)   // hàng 0 của TexData ở dưới cùng (như Unity) → PNG ghi từ trên xuống
            {
                raw.WriteByte(0);
                raw.Write(t.Rgba, y * t.Width * 4, t.Width * 4);
            }
            using var z = new MemoryStream();
            using (var zs = new ZLibStream(z, CompressionLevel.Optimal, true)) raw.WriteTo(zs);
            Chunk(fs, "IDAT", z.ToArray());
            Chunk(fs, "IEND", Array.Empty<byte>());
        }

        private static void BE(byte[] b, int o, int v)
        {
            b[o] = (byte)(v >> 24);
            b[o + 1] = (byte)(v >> 16);
            b[o + 2] = (byte)(v >> 8);
            b[o + 3] = (byte)v;
        }

        private static void Chunk(Stream s, string type, byte[] data)
        {
            var len = new byte[4];
            BE(len, 0, data.Length);
            s.Write(len);
            byte[] tb = System.Text.Encoding.ASCII.GetBytes(type);
            s.Write(tb);
            s.Write(data);
            uint crc = Crc(Crc(0xFFFFFFFFu, tb), data) ^ 0xFFFFFFFFu;
            var cb = new byte[4];
            BE(cb, 0, (int)crc);
            s.Write(cb);
        }

        private static uint[] _crcTable;

        private static uint Crc(uint crc, byte[] data)
        {
            if (_crcTable == null)
            {
                _crcTable = new uint[256];
                for (uint n = 0; n < 256; n++)
                {
                    uint c = n;
                    for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                    _crcTable[n] = c;
                }
            }
            foreach (byte b in data) crc = _crcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
            return crc;
        }
    }
}
