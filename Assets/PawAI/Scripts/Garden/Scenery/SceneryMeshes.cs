using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Lưới dựng bằng code cho từng món của <see cref="SceneryPlan"/> + gộp món thành lô theo ô đất (Phase 21, C# thuần).
    /// Unity: mỗi lô 1 GameObject (ít lệnh vẽ, Unity tự bỏ lô ngoài camera); món có model ngoài thì đặt riêng, không vào lô.
    /// </summary>
    public static class SceneryMeshes
    {
        /// <summary>Lưới của 1 món trong khung riêng (gốc ở mặt đất, chưa xoay / dời). Cây trong vườn dùng lưới đã dựng sẵn trong bản bố trí.</summary>
        public static MeshData For(SceneryItem it, bool far = false)
        {
            bool fine = it.Inside && !far;   // bản nhìn gần (nhiều cạnh, nhiều lá)
            switch (it.Kind)
            {
                case PropKind.Tree: return it.Model != null ? it.Model.Mesh : Tinted(TreeGen.Build(it.Tree, it.Seed, it.Scale, !fine, far).Mesh, it.Tint);
                case PropKind.FarTree: return Tinted(TreeGen.Distant(it.Tree, it.Seed, it.Scale), it.Tint);
                case PropKind.Bush: return TreeGen.Bush(it.Seed, it.Scale, it.Tint, it.Flag);
                case PropKind.Rock: return RockGen.Rock(it.Seed, it.Size, it.Moss, it.Wet, it.Faceted, RockGen.DetailFor(Math.Max(it.Size.X, it.Size.Z), fine), it.Tint);
                case PropKind.SteppingStone: return RockGen.SteppingStone(it.Seed, it.Scale, it.Outline);
                case PropKind.Flower: return FloraGen.Flower(it.Flower, it.Seed);
                case PropKind.Reeds: return FloraGen.Reeds(it.Seed, 0.9f * it.Scale);
                case PropKind.LilyPad: return FloraGen.LilyPad(it.Seed, it.Scale, it.Flag);
                case PropKind.Lotus: return FloraGen.Lotus(it.Seed, it.Scale, it.Flag);   // Flag = bông dựng riêng, nở theo giờ
                case PropKind.Clump: return FloraGen.Clump(it.Clump, it.Seed, 1f, it.Tint, far || it.Flag);   // Flag = khóm xa đường, ít tam giác
                case PropKind.Mushroom: return it.Scale >= MushroomGen.LargeFrom ? MushroomGen.Cluster(it.Seed, it.Scale) : FloraGen.Mushroom(it.Seed);
                case PropKind.FencePost:
                {
                    var m = new MeshData("Fence_Post");
                    StructureGen.FencePost(m, Vector3.Zero, it.Seed);
                    return m;
                }
                case PropKind.GatePost:
                {
                    var m = new MeshData("Fence_GatePost");
                    StructureGen.GatePost(m, Vector3.Zero, it.Seed);
                    return m;
                }
                case PropKind.FenceRails:
                {
                    var m = new MeshData("Fence_Rails");
                    StructureGen.FenceRails(m, Vector3.Zero, it.End - it.Pos, it.Seed);
                    return m;
                }
                case PropKind.House: return StructureGen.Cottage(it.Seed).Mesh;
                case PropKind.Custom: return it.Mesh;
                default: return new MeshData();
            }
        }

        /// <summary>Nhân cả cây với 1 màu (rừng nấm trầm hơn rừng ngoài vườn).</summary>
        private static MeshData Tinted(MeshData m, Vector4? tint)
        {
            if (!(tint is Vector4 t)) return m;
            for (int i = 0; i < m.VertexCount; i++)
            {
                Vector4 c = m.Col[i];
                m.Col[i] = new Vector4(c.X * t.X, c.Y * t.Y, c.Z * t.Z, c.W);
            }
            return m;
        }

        /// <summary>Đặt món vào thế giới: co giãn (hoa, nấm, đá lát đã tự tính cỡ thì 1) → xoay Yaw → dời tới Pos.</summary>
        public static Matrix4x4 Place(SceneryItem it)
        {
            float s = it.Kind == PropKind.Flower || it.Kind == PropKind.Mushroom || it.Kind == PropKind.Clump ? it.Scale : 1f;
            float yaw = it.Kind == PropKind.FenceRails ? 0f : it.Yaw;
            return Shapes.Place(it.Pos, yaw, s);
        }

        /// <summary>
        /// Gộp các món (lọc bằng `include`) thành lô theo ô `cell` mét. Mỗi lô ≤ 60.000 đỉnh (Unity dùng chỉ số 16 bit).
        /// Món giống hệt nhau (cùng loại + hạt giống + cỡ) dựng lưới 1 lần.
        /// </summary>
        public static List<MeshData> Batch(IEnumerable<SceneryItem> items, float cell, Func<SceneryItem, bool> include, string prefix)
        {
            var o = new List<MeshData>();
            foreach (CellLots c in Gather(items, cell, include, prefix, false)) o.AddRange(c.Near);
            return o;
        }

        /// <summary>1 ô đất: lô nhìn gần + lô nhìn xa (cùng món, ít tam giác hơn).</summary>
        public sealed class CellLots
        {
            public (int X, int Z) Cell;
            public List<MeshData> Near = new List<MeshData>(), Far = new List<MeshData>();
        }

        /// <summary>Như <see cref="Batch"/> nhưng mỗi ô có thêm bản nhìn xa (cây, đá ít tam giác hơn): camera ở xa thì vẽ bản đó, nhẹ khoảng một nửa.</summary>
        public static List<CellLots> BatchLod(IEnumerable<SceneryItem> items, float cell, Func<SceneryItem, bool> include, string prefix)
        {
            List<CellLots> near = Gather(items, cell, include, prefix, false);
            var at = new Dictionary<(int, int), CellLots>();
            foreach (CellLots c in near) at[c.Cell] = c;
            foreach (CellLots c in Gather(items, cell, include, prefix + "Far", true)) at[c.Cell].Far = c.Near;
            return near;
        }

        private static List<CellLots> Gather(IEnumerable<SceneryItem> items, float cell, Func<SceneryItem, bool> include, string prefix, bool far)
        {
            // 23/12: (1) chọn món, (2) dựng lưới từng món khác nhau song song, (3) chia về ô theo đúng thứ tự, (4) gộp từng ô song song với chỗ chứa vừa khít
            // (không nới mảng dần dần: bớt hơn nửa bộ nhớ tạm). Kết quả y như làm tuần tự.
            var picked = new List<KeyValuePair<SceneryItem, int>>();
            var distinct = new List<SceneryItem>();
            var known = new Dictionary<string, int>();
            foreach (SceneryItem it in items)
            {
                if (include != null && !include(it)) continue;
                bool own = it.Kind == PropKind.FenceRails || it.Model != null || it.Mesh != null;
                string key = own ? null : it.Kind + "|" + it.Seed + "|" + (it.Kind == PropKind.Clump ? "1" : it.Scale.ToString("0.###")) + "|" + it.Size + "|" + it.Flag + "|" + it.Inside + "|" + (it.Tint.HasValue ? it.Tint.Value.ToString() : "-");
                if (own || !known.TryGetValue(key, out int at))
                {
                    at = distinct.Count;
                    distinct.Add(it);
                    if (!own) known[key] = at;
                }
                picked.Add(new KeyValuePair<SceneryItem, int>(it, at));
            }
            var src = new MeshData[distinct.Count];
            Parallel.For(0, src.Length, i => src[i] = For(distinct[i], far));

            var cells = new Dictionary<(int, int), List<Lot>>();
            foreach (KeyValuePair<SceneryItem, int> it in picked)
            {
                var c = ((int)Math.Floor(it.Key.Pos.X / cell), (int)Math.Floor(it.Key.Pos.Z / cell));
                if (!cells.TryGetValue(c, out List<Lot> list))
                {
                    list = new List<Lot> { new Lot(prefix + "_" + c.Item1 + "_" + c.Item2) };
                    cells[c] = list;
                }
                Lot dst = list[list.Count - 1];
                MeshData one = src[it.Value];
                if (dst.Verts + one.VertexCount > 60000)
                {
                    dst = new Lot(prefix + "_" + c.Item1 + "_" + c.Item2 + "_" + list.Count);
                    list.Add(dst);
                }
                dst.Add(one, it.Key);
            }
            var lots = new List<Lot>();
            foreach (List<Lot> list in cells.Values) lots.AddRange(list);
            var merged = new MeshData[lots.Count];
            Parallel.For(0, lots.Count, i => merged[i] = lots[i].Merge());
            var o = new List<CellLots>();
            int n = 0;
            foreach (KeyValuePair<(int, int), List<Lot>> c in cells)
            {
                var one = new CellLots { Cell = c.Key };
                for (int i = 0; i < c.Value.Count; i++) one.Near.Add(merged[n++]);
                o.Add(one);
            }
            return o;
        }

        /// <summary>1 lô vẽ đang gom: danh sách món + tổng số đỉnh, tam giác từng vật liệu.</summary>
        private sealed class Lot
        {
            private readonly string _name;
            private readonly List<KeyValuePair<MeshData, SceneryItem>> _parts = new List<KeyValuePair<MeshData, SceneryItem>>();
            public int Verts { get; private set; }

            public Lot(string name) => _name = name;

            public void Add(MeshData mesh, SceneryItem at)
            {
                _parts.Add(new KeyValuePair<MeshData, SceneryItem>(mesh, at));
                Verts += mesh.VertexCount;
            }

            private static void Root(MeshData m, SceneryMat mat, int from, float y)
            {
                List<int> t = m.Tris[(int)mat];
                var root = new Vector4(y, 0f, 0f, 0f);
                for (int i = from; i < t.Count; i++) m.Extra[t[i]] = root;
            }

            public MeshData Merge()
            {
                var m = new MeshData(_name);
                m.Reserve(_parts.ConvertAll(p => p.Key));
                foreach (KeyValuePair<MeshData, SceneryItem> p in _parts)
                {
                    int from = m.Tris[(int)SceneryMat.Foliage].Count, wild = m.Tris[(int)SceneryMat.Wild].Count;
                    m.Append(p.Key, Place(p.Value));
                    // lá: nhớ độ cao gốc cây để shader cho ngả gió theo chiều cao của cây, không theo độ cao quả đồi
                    Root(m, SceneryMat.Foliage, from, p.Value.Pos.Y);
                    Root(m, SceneryMat.Wild, wild, p.Value.Pos.Y);
                }
                return m;
            }
        }
    }
}
