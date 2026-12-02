using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Numerics;
using Newtonsoft.Json;
using PawFit.Core;
using PawFit.Garden;
using PawFit.Garden.Scenery;
using PawFit.Pet;

namespace PawFit.Tools.GardenPreview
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
            string outDir = args.Length > 0 ? args[0] : "garden_preview";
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
            List<MeshData> props = SceneryMeshes.Batch(plan.Items, 8f, null, "Props");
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

            foreach (TexData t in new[] { TextureGen.LeafAtlas(), TextureGen.GroundDetail(), TextureGen.SurfaceDetail(), TextureGen.Cloud() })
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
