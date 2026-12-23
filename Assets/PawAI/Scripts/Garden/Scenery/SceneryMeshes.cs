using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Lưới dựng bằng code cho từng món của <see cref="SceneryPlan"/> + gộp món thành lô theo ô đất (Phase 21, C# thuần).
    /// Unity: mỗi lô 1 GameObject (ít lệnh vẽ, Unity tự bỏ lô ngoài camera); món có model ngoài thì đặt riêng, không vào lô.
    /// </summary>
    public static class SceneryMeshes
    {
        /// <summary>Lưới của 1 món trong khung riêng (gốc ở mặt đất, chưa xoay / dời). Cây trong vườn dùng lưới đã dựng sẵn trong bản bố trí.</summary>
        public static MeshData For(SceneryItem it)
        {
            switch (it.Kind)
            {
                case PropKind.Tree: return it.Model != null ? it.Model.Mesh : Tinted(TreeGen.Build(it.Tree, it.Seed, it.Scale, !it.Inside).Mesh, it.Tint);
                case PropKind.FarTree: return Tinted(TreeGen.Distant(it.Tree, it.Seed, it.Scale), it.Tint);
                case PropKind.Bush: return TreeGen.Bush(it.Seed, it.Scale, it.Tint, it.Flag);
                case PropKind.Rock: return RockGen.Rock(it.Seed, it.Size, it.Moss, it.Wet, it.Faceted, RockGen.DetailFor(Math.Max(it.Size.X, it.Size.Z), it.Inside), it.Tint);
                case PropKind.SteppingStone: return RockGen.SteppingStone(it.Seed, it.Scale, it.Outline);
                case PropKind.Flower: return FloraGen.Flower(it.Flower, it.Seed);
                case PropKind.Reeds: return FloraGen.Reeds(it.Seed, 0.9f * it.Scale);
                case PropKind.LilyPad: return FloraGen.LilyPad(it.Seed, it.Scale, it.Flag);
                case PropKind.Lotus: return FloraGen.Lotus(it.Seed, it.Scale, it.Flag);   // Flag = bông dựng riêng, nở theo giờ
                case PropKind.Clump: return FloraGen.Clump(it.Clump, it.Seed, 1f, it.Tint);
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
            var cache = new Dictionary<string, MeshData>();
            var cells = new Dictionary<(int, int), List<MeshData>>();
            foreach (SceneryItem it in items)
            {
                if (include != null && !include(it)) continue;
                string key = it.Kind + "|" + it.Seed + "|" + (it.Kind == PropKind.Clump ? "1" : it.Scale.ToString("0.###")) + "|" + it.Size + "|" + it.Flag + "|" + it.Inside + "|" + (it.Tint.HasValue ? it.Tint.Value.ToString() : "-");
                if (it.Kind == PropKind.FenceRails || it.Model != null || !cache.TryGetValue(key, out MeshData src))
                {
                    src = For(it);
                    if (it.Kind != PropKind.FenceRails && it.Model == null) cache[key] = src;
                }
                var c = ((int)Math.Floor(it.Pos.X / cell), (int)Math.Floor(it.Pos.Z / cell));
                if (!cells.TryGetValue(c, out List<MeshData> list))
                {
                    list = new List<MeshData> { new MeshData(prefix + "_" + c.Item1 + "_" + c.Item2) };
                    cells[c] = list;
                }
                MeshData dst = list[list.Count - 1];
                if (dst.VertexCount + src.VertexCount > 60000)
                {
                    dst = new MeshData(prefix + "_" + c.Item1 + "_" + c.Item2 + "_" + list.Count);
                    list.Add(dst);
                }
                dst.Append(src, Place(it));
            }
            var o = new List<MeshData>();
            foreach (List<MeshData> list in cells.Values) o.AddRange(list);
            return o;
        }
    }
}
