using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Nước trên tuyến đi dạo: suối, thác ở nguồn suối, ao sen.</summary>
    public static partial class WalkScenery
    {
        private static MeshData StreamMesh(WalkMap m)
        {
            var mesh = new MeshData("WalkStream");
            float len = m.StreamCum[m.StreamCum.Length - 1];
            const float step = 0.45f;
            // cột dày ở 2 mép: độ sâu sát bờ phải đúng thì nước mới tan dần vào sỏi (cột thưa thì mép cắt ngang như tấm kính)
            float[] at = { -1f, -0.92f, -0.76f, -0.45f, 0f, 0.45f, 0.76f, 0.92f, 1f };
            int cols = at.Length, rows = 0;
            for (float a = 0f; a <= len; a += step)
            {
                Vector2 p = PolylinePoint(m.Stream, a, out Vector2 dir);
                if (p.X > InX1 - 1f) break;
                var side = new Vector2(-dir.Y, dir.X);
                float y = m.StreamLevelAt(a), hw = m.StreamHalfAt(a) + 0.32f;
                float yNext = m.StreamLevelAt(Math.Min(len, a + 2f));
                float rush = Clamp01((y - yNext) / 0.25f), speed = 0.4f + rush * 0.7f;   // dưới 1,15: shader coi từ đó trở lên là màn nước đổ, phủ trắng đục cả khúc suối dốc
                for (int c = 0; c < cols; c++)
                {
                    float k = at[c], u = 0.5f + 0.5f * k;
                    Vector2 q = p + side * (k * hw);
                    float ground = m.Height(q.X, q.Y);
                    float depth = Clamp01((y - ground) / 0.45f);
                    float foam = 0.75f * Smooth(2.4f, 0f, a) * (1f - 0.5f * Math.Abs(u - 0.5f)) + 0.28f * rush * Smooth(0.02f, 0.2f, y - ground);
                    foreach (WalkCrossing cr in m.Crossings)
                        if (!cr.Bridge) foam += 0.45f * Smooth(1.6f, 0.3f, SegmentDistance(q, cr.A, cr.B, out _));
                    mesh.AddVertex(new Vector3(q.X, y, q.Y), Vector3.UnitY, new Vector4(depth, Clamp01(foam), speed, 1f), new Vector2(a, u), new Vector4(dir.X, dir.Y, 1f, 0f));   // Extra.xy = hướng chảy, z = suối lớn (shader nước)
                }
                rows++;
            }
            for (int r = 0; r + 1 < rows; r++)
                for (int c = 0; c + 1 < cols; c++)
                {
                    int a = r * cols + c, b = a + 1, d = a + cols, e = d + 1;
                    mesh.AddTri(SceneryMat.Water, a, e, d);
                    mesh.AddTri(SceneryMat.Water, a, b, e);
                }
            return mesh;
        }

        /// <summary>Thác ở nguồn suối (23/12): lạch nước trên mặt vách → tràn qua gờ đá → 3 dải nước đổ xuống vũng (dải giữa rộng, 2 dải bên mảnh).</summary>
        private static MeshData FallsMesh(WalkMap m)
        {
            var mesh = new MeshData("WalkFalls");
            Vector2 o = m.FallsOut, side = new Vector2(-o.Y, o.X);
            float top = m.FallsTop, low = m.StreamLevel[0] + 0.01f, drop = top - low;
            foreach ((float at, float w, float reach, float lag) in new[] { (0f, 0.62f, 1.05f, 0f), (-0.98f, 0.17f, 0.72f, 0.12f), (0.92f, 0.24f, 0.8f, 0.06f) })
            {
                const int cols = 5, fall = 14;
                int first = mesh.VertexCount, rows = 0;
                float dist = lag * 3f;
                Vector3 prev = default;
                void Row(float u, float y, float half, float foam, float speed, float alpha)
                {
                    var here = new Vector3(u, y, 0f);
                    if (rows > 0) dist += Vector3.Distance(here, prev);
                    prev = here;
                    for (int c = 0; c < cols; c++)
                    {
                        float v = c / (float)(cols - 1), e = Math.Abs(v - 0.5f) * 2f;
                        float ragged = rows > 3 ? 0.05f * (Rand(rows, c, 7441) - 0.5f) : 0f;
                        Vector2 q = m.FallsFoot + o * (u - 0.06f * e * e + ragged) + side * (at + (v - 0.5f) * 2f * half);
                        mesh.AddVertex(new Vector3(q.X, y - 0.012f * e * e, q.Y), Vector3.UnitY, new Vector4(0.3f, Clamp01(foam + 0.18f * e * e), speed, alpha), new Vector2(dist, v), new Vector4(o.X, o.Y, w > 0.4f ? 1.6f : 0.9f, 0f));
                    }
                    rows++;
                }
                float lip = -0.42f;
                if (at == 0f)
                    for (float u = -3.6f; u < lip - 0.05f; u += 0.35f) Row(u, top + 0.012f, Lerp(0.5f, 0.66f, Smooth(-3.6f, lip, u)), 0.15f, 0.7f, Smooth(-3.6f, -2.8f, u));
                else Row(lip - 0.5f, top + 0.004f, w * 0.7f, 0.3f, 0.8f, 0.3f);
                for (int i = 0; i <= fall; i++)
                {
                    float t = i / (float)fall;
                    Row(lip + (reach + 0.42f) * (float)Math.Pow(t, 0.8), top - drop * (float)Math.Pow(t, 1.75), w * (1f + 0.28f * t), 0.45f + 0.5f * t, 1.6f + 0.9f * t, 1f);
                }
                Row(lip + reach + 0.9f, low + 0.012f, w * 1.75f, 1f, 0.9f, 0.55f);
                Row(lip + reach + 1.6f, low + 0.014f, w * 2.1f, 0.7f, 0.7f, 0f);
                for (int r = 0; r + 1 < rows; r++)
                    for (int c = 0; c + 1 < cols; c++)
                    {
                        int a = first + r * cols + c, b = a + 1, d = a + cols, e = d + 1;
                        mesh.AddTri(SceneryMat.Water, a, e, d);
                        mesh.AddTri(SceneryMat.Water, a, b, e);
                    }
            }
            mesh.RecalculateNormals(false);
            return mesh;
        }

        private static MeshData PondMesh(WalkMap m)
        {
            var mesh = new MeshData("WalkPond");
            const int segs = 72;
            float[] at = { 0.2f, 0.4f, 0.58f, 0.74f, 0.86f, 0.94f, 0.985f, 1.03f, 1.09f };   // theo mép nước thật; dày sát bờ để nước nông tan dần
            int rings = at.Length;
            Vector4 Col(Vector2 q)
            {
                float d = m.PondLevel - m.Height(q.X, q.Y);
                return new Vector4(Clamp01(d / 0.8f), Smooth(0.05f, 0f, d) * 0.6f, 0f, 1f);
            }
            var open = new Vector4(0f, 0f, 1f, 0f);   // ao thoáng giữa đồng: soi trời nhiều, chỉ sát bờ mới soi hàng cây
            int center = mesh.AddVertex(new Vector3(m.PondCenter.X, m.PondLevel, m.PondCenter.Y), Vector3.UnitY, Col(m.PondCenter), m.PondCenter, open);
            for (int r = 1; r <= rings; r++)
                for (int k = 0; k < segs; k++)
                {
                    float a = k / (float)segs * 2f * Pi;
                    Vector2 d = new Vector2((float)Math.Cos(a), (float)Math.Sin(a)), q = m.PondCenter + d;
                    q = m.PondCenter + d * (m.PondEdge(q.X, q.Y) * at[r - 1]);
                    mesh.AddVertex(new Vector3(q.X, m.PondLevel, q.Y), Vector3.UnitY, Col(q), q, open);
                }
            for (int k = 0; k < segs; k++) mesh.AddTri(SceneryMat.Water, center, 1 + (k + 1) % segs, 1 + k);
            for (int r = 1; r < rings; r++)
                for (int k = 0; k < segs; k++)
                {
                    int a = 1 + (r - 1) * segs + k, b = 1 + (r - 1) * segs + (k + 1) % segs, c = a + segs, d = b + segs;
                    mesh.AddTri(SceneryMat.Water, a, b, d);
                    mesh.AddTri(SceneryMat.Water, a, d, c);
                }
            return mesh;
        }
    }
}
