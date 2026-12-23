using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Chỗ treo, chỗ đặt đồ ở các chốn nhỏ (cảnh và phần nghịch cùng dùng 1 số liệu nên luôn khớp).</summary>
    public static class WalkNookProps
    {
        /// <summary>Cỡ cây lớn: sồi già treo xích đu, cây cô đơn treo chuông gió.</summary>
        public static float OakScale(NookAct act) => act == NookAct.Swing ? 1f : 0.8f;

        /// <summary>Chuông gió treo dưới cành ngang của cây cô đơn, ngay trước chỗ bé ngồi.</summary>
        public static Vector2 ChimesAt(WalkMap m)
        {
            WalkNook k = m.Nooks[(int)NookAct.Chimes];
            return k.At + Vector2.Normalize(k.Look - k.At) * 1.0f;
        }
    }

    public static partial class WalkScenery
    {
        private sealed partial class Builder
        {
            /// <summary>Cầu ao: sàn ván thô bắc từ bờ ra mặt nước, 3 đôi cọc, đầu cầu để trống cho bé ngồi thả thuyền lá.</summary>
            private void Pier(WalkDeck d)
            {
                Begin("WalkPier");
                Vector2 v = d.B - d.A;
                float len = v.Length();
                Vector2 dir = v / len, side = new Vector2(-dir.Y, dir.X);
                float yaw = (float)Math.Atan2(-dir.Y, dir.X);
                int planks = (int)(len / 0.2f);
                for (int i = 0; i < planks; i++)
                {
                    float u = (i + 0.5f) * len / planks;
                    Vector2 q = d.A + dir * u + side * _rnd.Range(-0.03f, 0.03f);
                    Matrix4x4 xf = Matrix4x4.CreateRotationY(yaw + _rnd.Range(-0.025f, 0.025f)) * Matrix4x4.CreateTranslation(new Vector3(q.X, d.Y - 0.025f + _rnd.Range(-0.006f, 0.006f), q.Y));
                    Shapes.RoundedBox(_st, SceneryMat.Solid, xf, new Vector3(0.18f, 0.05f, d.Width * _rnd.Range(0.95f, 1.06f)), Wood(Pal.Vary(StructureGen.WoodRail, _rnd.Range(-0.6f, 0.6f), 0.03f, 0.14f), _seed++), 0.01f, WoodExtra);
                }
                foreach (float sg in new[] { -1f, 1f })
                {
                    Vector2 a = d.A + side * (sg * d.Width * 0.36f), b = d.B + side * (sg * d.Width * 0.36f);
                    Shapes.Tube(_st, SceneryMat.Solid, new[] { new Vector3(a.X, d.Y - 0.1f, a.Y), new Vector3(b.X, d.Y - 0.1f, b.Y) }, new[] { 0.06f, 0.055f }, 7, Wood(StructureGen.WoodPost, _seed++), true, true, 0f, 0f, WoodExtra);
                    for (int i = 0; i < 3; i++)
                    {
                        Vector2 q = d.A + dir * (len * (0.18f + 0.38f * i)) + side * (sg * (d.Width * 0.5f + 0.03f));
                        float top = d.Y + (i == 2 ? 0.34f : 0.12f) + _rnd.Range(-0.03f, 0.03f);
                        Shapes.Tube(_st, SceneryMat.Solid, new[] { new Vector3(q.X, Math.Min(H(q), d.Y) - 0.25f, q.Y), new Vector3(q.X + _rnd.Range(-0.02f, 0.02f), top, q.Y) }, new[] { 0.068f, 0.058f }, 8, Wood(StructureGen.WoodPost, _seed++), true, true, 0f, 0f, WoodExtra);
                    }
                }
            }
        }
    }
}
