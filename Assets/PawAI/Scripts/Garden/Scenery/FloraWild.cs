using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    public static partial class FloraGen
    {
        /// <summary>
        /// Khóm cây cỏ hoang của tuyến đi dạo (23/12), ảnh ở bảng <see cref="WildCell"/>. `tone` 0..3 = tông màu của cả đám.
        /// Cỡ 1: cỏ hồng cao ~0,7 m, cỏ lau ~1,3 m, cánh bướm ~0,75 m, lupin ~0,65 m, dã quỳ ~1,35 m, anh túc / diên vĩ ~0,55 m, bồ công anh ~0,28 m.
        /// </summary>
        private static void Wild(MeshData m, ClumpKind kind, SceneryRng rnd, int tone, float scale, Vector4 t, bool low)
        {
            if (kind == ClumpKind.Bracken)   // dương xỉ rừng: tàu lá vươn cao rồi uốn cong ra, ngang ngực bé
            {
                Leafage.Fern(m, Vector3.Zero, rnd, 0.66f * scale, low ? 7 : 9, new Vector4(t.X * 1.32f, t.Y * 1.26f, t.Z * 1.05f, 0f), low, 1.75f);
                return;
            }
            m.LeafMat = SceneryMat.Wild;
            Vector4 Mul(float r, float g, float b) => new Vector4(t.X * r, t.Y * g, t.Z * b, 0f);
            switch (kind)
            {
                case ClumpKind.Muhly:
                {
                    // mây cỏ hồng: khóm thấp xòe rộng phía ngoài + khóm cao ở giữa → đỉnh mờ như sương
                    Vector4 c = tone == 0 ? Mul(1.06f, 1.1f, 1.08f) : tone == 1 ? Mul(1.1f, 0.96f, 1.02f) : tone == 2 ? Mul(1.0f, 0.9f, 1.02f) : Mul(1.12f, 1.02f, 1.0f);
                    Leafage.Fan(m, Vector3.Zero, rnd, WildCell.Muhly, 0.92f * scale, 0.62f * scale, 4, 0.52f, Pal.Mul(c, 0.94f), 1f, 0.12f * scale);
                    Leafage.Fan(m, Vector3.Zero, rnd, WildCell.Muhly, 0.8f * scale, 0.76f * scale, 2, 0.16f, Pal.Mul(c, 1.05f), 1f, 0.05f * scale);
                    break;
                }
                case ClumpKind.Silver:
                    Leafage.Fan(m, Vector3.Zero, rnd, WildCell.Silver, 0.82f * scale, 1.36f * scale, 5, 0.3f, tone % 2 == 0 ? Mul(1.06f, 1.03f, 0.98f) : Mul(1.0f, 0.95f, 0.9f), 1f, 0.09f * scale);
                    Leafage.Fan(m, Vector3.Zero, rnd, WildCell.Blades, 0.8f * scale, 0.62f * scale, 3, 0.6f, Mul(0.92f, 0.98f, 0.8f), 0.7f, 0.1f * scale);
                    break;
                case ClumpKind.Cosmos:
                    Leafage.Fan(m, Vector3.Zero, rnd, WildCell.Cosmos, 0.66f * scale, 0.76f * scale, 5, 0.3f, tone == 0 ? Mul(1.1f, 1.12f, 1.1f) : tone == 1 ? Mul(1.05f, 0.86f, 0.98f) : t, 1f, 0.08f * scale);
                    break;
                case ClumpKind.Lupine:
                    Leafage.Fan(m, Vector3.Zero, rnd, WildCell.Lupine, 0.56f * scale, 0.68f * scale, 5, 0.24f, tone == 0 ? Mul(1.22f, 0.94f, 0.98f) : tone == 1 ? Mul(0.86f, 0.96f, 1.12f) : t, 0.75f, 0.08f * scale);
                    break;
                case ClumpKind.DaQuy:
                    Leafage.Fan(m, Vector3.Zero, rnd, WildCell.DaQuy, 1.02f * scale, 1.38f * scale, 5, 0.34f, t, 0.7f, 0.16f * scale);
                    Leafage.Fan(m, Vector3.Zero, rnd, WildCell.DaQuy, 0.9f * scale, 0.86f * scale, 3, 0.62f, Mul(0.88f, 0.9f, 0.86f), 0.6f, 0.26f * scale);
                    break;
                case ClumpKind.Mix:
                    Leafage.Fan(m, Vector3.Zero, rnd, WildCell.Mix, 0.62f * scale, 0.42f * scale, 5, 0.42f, t, 0.9f, 0.09f * scale);
                    break;
                case ClumpKind.Poppy:
                    Leafage.Fan(m, Vector3.Zero, rnd, WildCell.Poppy, 0.6f * scale, 0.54f * scale, 5, 0.34f, tone == 0 ? Mul(1.08f, 1.12f, 1f) : t, 1f, 0.08f * scale);
                    break;
                case ClumpKind.Iris:
                    Leafage.Fan(m, Vector3.Zero, rnd, WildCell.Iris, 0.52f * scale, 0.62f * scale, 5, 0.22f, tone % 2 == 0 ? t : Mul(1.12f, 1.04f, 1.05f), 0.6f, 0.07f * scale);
                    break;
                case ClumpKind.Dandelion:
                    Leafage.Fan(m, Vector3.Zero, rnd, WildCell.Dandelion, 0.44f * scale, 0.29f * scale, 5, 0.36f, t, 0.9f, 0.07f * scale);
                    break;
                case ClumpKind.Clover: Litter(m, rnd, WildCell.Clover, 0.5f * scale, Pal.Mul(t, 0.95f)); break;
                case ClumpKind.Needles: Litter(m, rnd, WildCell.Needles, 0.75f * scale, Pal.Mul(t, 0.86f)); break;
                case ClumpKind.MapleLeaves: Litter(m, rnd, WildCell.MapleFallen, 0.55f * scale, Pal.Mul(t, 0.92f)); break;
                case ClumpKind.Moss: Litter(m, rnd, WildCell.Moss, 0.3f * scale, Mul(0.74f, 0.7f, 0.72f)); break;
                case ClumpKind.Duckweed: Litter(m, rnd, WildCell.Duckweed, 0.5f * scale, t); break;
                default: Litter(m, rnd, WildCell.VioletPetals, 0.5f * scale, t); break;
            }
        }
    }
}
