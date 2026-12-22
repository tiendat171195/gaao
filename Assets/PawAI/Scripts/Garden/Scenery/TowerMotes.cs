using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Garden.Scenery
{
    /// <summary>Dáng 1 hạt bay (đúng số trong shader PawAI/ArenaMotes).</summary>
    public enum MoteShape : byte { Glow = 0, Petal = 1, Snow = 2, Streak = 3, Puff = 4, Star = 5 }

    /// <summary>1 lớp hạt bay: dáng, tỉ lệ hiện, cỡ, hướng trôi, đung đưa, màu. Màu là mã sRGB + độ mạnh.</summary>
    public sealed class MoteLayer
    {
        public MoteShape Shape;
        /// <summary>Hiện bao nhiêu phần của lưới hạt (0..1).</summary>
        public float Amount = 1f;
        public float SizeMin = 0.03f, SizeMax = 0.09f, Flicker = 0.4f;
        public Vector3 Drift = new Vector3(0.05f, 0.2f, 0f);
        public float Sway = 0.4f, Rate = 0.6f, Spin = 1f, Stretch = 6f;
        public string ColorA = "#FFFFFF", ColorB = "#FFFFFF";
        public float PowerA = 1f, PowerB = 1f;

        public Vector4 LinearA => TowerArenaLook.Linear(ColorA, PowerA);
        public Vector4 LinearB => TowerArenaLook.Linear(ColorB, PowerB);
        public Vector4 SwayVector => new Vector4(Sway, Rate, Spin, Stretch);
        public Vector4 SizeVector(float near) => new Vector4(SizeMin, SizeMax, Flicker, near);
    }

    /// <summary>
    /// Hạt bay theo chủ đề Leo tháp (22/12, C# thuần): sân đấu và bản đồ tháp 3D dùng chung, GPU tự tính chuyển động.
    /// Mỗi chủ đề 2 lớp: lớp chính (nhiều, nhỏ) + lớp điểm xuyết (ít, sáng hoặc to).
    /// </summary>
    public static class TowerMotes
    {
        private static MoteLayer L(MoteShape shape, float amount, float min, float max, Vector3 drift, float sway, string a, float pa, string b, float pb, float flicker = 0.4f, float rate = 0.6f, float spin = 1f, float stretch = 6f) =>
            new MoteLayer { Shape = shape, Amount = amount, SizeMin = min, SizeMax = max, Drift = drift, Sway = sway, ColorA = a, PowerA = pa, ColorB = b, PowerB = pb, Flicker = flicker, Rate = rate, Spin = spin, Stretch = stretch };

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        private static readonly MoteLayer[][] All =
        {
            // 0. Rừng Nấm: bào tử bay lên + đom đóm lượn
            new[] { L(MoteShape.Glow, 0.8f, 0.03f, 0.085f, V(0.06f, 0.24f, 0.03f), 0.35f, "#7DF7D2", 1.9f, "#C79BFF", 1.9f, 0.55f), L(MoteShape.Glow, 0.3f, 0.07f, 0.16f, V(0.05f, 0.04f, 0.05f), 1.1f, "#D8FF8A", 2f, "#9BFFE0", 1.8f, 0.95f, 0.8f) },
            // 1. Hồ Sương Mù: sương trôi ngang + giọt sáng
            new[] { L(MoteShape.Puff, 0.36f, 0.9f, 2.3f, V(0.35f, 0.02f, 0.12f), 0.5f, "#DCEFF2", 0.55f, "#B8D8DE", 0.5f, 0.3f, 0.3f, 0.15f), L(MoteShape.Glow, 0.55f, 0.025f, 0.07f, V(0.1f, 0.12f, 0.02f), 0.5f, "#C8FFFB", 1.5f, "#FFE2A8", 1.5f, 0.7f) },
            // 2. Đồi Cỏ Gió: cánh hoa cuốn gió + phấn hoa
            new[] { L(MoteShape.Petal, 0.75f, 0.05f, 0.11f, V(1.5f, -0.28f, 0.5f), 0.7f, "#FFB3CB", 0.95f, "#FFF3F6", 0.95f, 0f, 1f, 2.6f), L(MoteShape.Glow, 0.6f, 0.02f, 0.055f, V(0.7f, 0.12f, 0.2f), 0.5f, "#FFF6B0", 1.3f, "#E8FFB8", 1.2f, 0.6f) },
            // 3. Hang Pha Lê: sao lấp lánh + bụi tím
            new[] { L(MoteShape.Star, 0.6f, 0.07f, 0.2f, V(0.02f, 0.08f, 0.02f), 0.3f, "#F1D9FF", 1.7f, "#BDF2FF", 1.7f, 0.95f, 0.4f, 0.3f), L(MoteShape.Glow, 0.7f, 0.02f, 0.06f, V(0.03f, 0.16f, 0f), 0.4f, "#D9A6FF", 1.8f, "#7FE6FF", 1.8f, 0.7f) },
            // 4. Núi Lửa: tàn lửa bốc lên + tro
            new[] { L(MoteShape.Glow, 0.95f, 0.025f, 0.075f, V(0.18f, 0.95f, 0.05f), 0.4f, "#FFB04A", 2.6f, "#FF5A1E", 2.6f, 0.8f, 1.3f), L(MoteShape.Petal, 0.35f, 0.03f, 0.07f, V(0.3f, -0.18f, 0.1f), 0.6f, "#4A3A3A", 0.7f, "#7A6660", 0.7f, 0f, 0.8f, 1.8f) },
            // 5. Đầm Lầy Độc: ma trơi + hơi độc
            new[] { L(MoteShape.Glow, 0.5f, 0.05f, 0.14f, V(0.04f, 0.14f, 0.04f), 0.8f, "#D6FF6A", 1.7f, "#79F2C0", 1.7f, 0.9f, 0.7f), L(MoteShape.Puff, 0.32f, 0.8f, 1.9f, V(0.14f, 0.05f, 0.05f), 0.4f, "#A8C95A", 0.5f, "#6FA860", 0.45f, 0.35f, 0.3f, 0.12f) },
            // 6. Đồng Tuyết: tuyết rơi + ánh băng
            new[] { L(MoteShape.Snow, 1f, 0.025f, 0.075f, V(0.35f, -0.85f, 0.12f), 0.5f, "#FFFFFF", 1f, "#E4F2FF", 1f, 0f, 0.9f), L(MoteShape.Star, 0.3f, 0.05f, 0.14f, V(0.1f, -0.2f, 0f), 0.4f, "#FFFFFF", 1.4f, "#BFE9FF", 1.5f, 0.95f, 0.5f, 0.2f) },
            // 7. Sa Mạc: vệt cát + bụi vàng
            new[] { L(MoteShape.Streak, 0.6f, 0.03f, 0.075f, V(3.4f, -0.12f, 0.9f), 0.25f, "#FFE3AE", 0.9f, "#F2C27E", 0.85f, 0.2f, 0.9f, 0f, 7f), L(MoteShape.Glow, 0.6f, 0.02f, 0.06f, V(0.7f, 0.1f, 0.2f), 0.5f, "#FFE08A", 1.5f, "#FFC45C", 1.5f, 0.7f) },
            // 8. Thành Cổ Bóng Tối: đốm hồn tím + tro
            new[] { L(MoteShape.Glow, 0.7f, 0.03f, 0.1f, V(0.03f, 0.32f, 0.03f), 0.6f, "#B78CFF", 2.2f, "#7F9BFF", 2f, 0.7f, 0.8f), L(MoteShape.Petal, 0.4f, 0.025f, 0.06f, V(0.16f, -0.14f, 0.06f), 0.5f, "#5B5380", 0.8f, "#8A80B8", 0.8f, 0f, 0.7f, 1.6f) },
            // 9. Đỉnh Tháp Sấm: mưa xiên + tia điện li ti
            new[] { L(MoteShape.Streak, 1f, 0.03f, 0.05f, V(1.6f, -8.5f, 0.6f), 0.02f, "#BFD8FF", 0.75f, "#E6F2FF", 0.8f, 0f, 1f, 0f, 9f), L(MoteShape.Star, 0.35f, 0.05f, 0.16f, V(0.1f, 0.1f, 0f), 0.6f, "#CFEFFF", 2.2f, "#8FD0FF", 2.2f, 0.98f, 3f, 1f) },
        };

        public static int Count => All.Length;

        public static MoteLayer[] Of(int theme) => All[theme < 0 ? 0 : theme >= All.Length ? All.Length - 1 : theme];

        /// <summary>Bụi vàng bay lên quanh tầng đang tới lượt (mọi chủ đề).</summary>
        public static readonly MoteLayer Gold = L(MoteShape.Star, 1f, 0.05f, 0.13f, V(0f, 0.55f, 0f), 0.12f, "#FFE9A0", 2.2f, "#FFC04A", 2.4f, 0.8f, 1.1f, 0.6f);

        /// <summary>Lưới hạt: vị trí = chỗ ngẫu nhiên 0..1 trong hộp, UV0 = góc thẻ, UV1 = 4 số ngẫu nhiên (shader tự đặt chỗ + quay về camera).</summary>
        public static MeshData Mesh(int count, int seed)
        {
            var m = new MeshData("TowerMotes");
            var rnd = new SceneryRng(seed);
            Vector2[] corner = { new Vector2(-1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(1f, -1f) };
            for (int i = 0; i < count; i++)
            {
                var p = new Vector3(rnd.Next(), rnd.Next(), rnd.Next());
                var e = new Vector4(rnd.Next(), rnd.Next(), rnd.Next(), rnd.Next());
                int q = m.VertexCount;
                foreach (Vector2 c in corner) m.AddVertex(p, Vector3.UnitY, Vector4.One, c, e);
                m.AddQuad(SceneryMat.Glow, q, q + 1, q + 2, q + 3);
            }
            return m;
        }

        /// <summary>Tên biến shader → giá trị của 1 lớp (Unity và công cụ xem trước dùng chung để khỏi lệch).</summary>
        public static IEnumerable<KeyValuePair<string, Vector4>> Values(MoteLayer l, Vector3 center, Vector3 box, float near, float amount = 1f)
        {
            yield return new KeyValuePair<string, Vector4>("_Center", new Vector4(center, 0f));
            yield return new KeyValuePair<string, Vector4>("_Box", new Vector4(box, 0f));
            yield return new KeyValuePair<string, Vector4>("_Drift", new Vector4(l.Drift, 0f));
            yield return new KeyValuePair<string, Vector4>("_Sway", l.SwayVector);
            yield return new KeyValuePair<string, Vector4>("_Size", l.SizeVector(near));
            yield return new KeyValuePair<string, Vector4>("_ColA", l.LinearA);
            yield return new KeyValuePair<string, Vector4>("_ColB", l.LinearB);
            yield return new KeyValuePair<string, Vector4>("_Shape", new Vector4((float)l.Shape, 0f, 0f, 0f));
            yield return new KeyValuePair<string, Vector4>("_Amount", new Vector4(l.Amount * amount, 0f, 0f, 0f));
        }
    }
}
