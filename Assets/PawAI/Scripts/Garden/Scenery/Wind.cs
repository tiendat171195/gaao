using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Cách 1 ô cảnh vật lay theo gió (vườn sống động, C# thuần). Dùng cho model ngoài (tool AI: Hunyuan3D, Meshy...) — model có ảnh riêng
    /// không có màu đỉnh "độ lay" như bản dựng bằng code, nên game tự tính độ lay từng đỉnh theo dáng model (<see cref="WindBake"/>).
    /// </summary>
    public readonly struct WindProfile
    {
        /// <summary>Sức lay (0 = đứng yên: đá, rào, nhà; 1 = hoa / cỏ mềm).</summary>
        public readonly float Sway;

        /// <summary>Phần dưới cùng không lay (tỉ lệ bề cao): thân cây cứng, chỉ tán lay.</summary>
        public readonly float Trunk;

        /// <summary>Lá rung lăn tăn ở mép tán (0..1).</summary>
        public readonly float Flutter;

        /// <summary>Cỏ / hoa thấp rạp ra quanh bé (0..1).</summary>
        public readonly float PetPush;

        /// <summary>Mép ngoài tán lay mạnh hơn lõi (0 = đều, 1 = chỉ mép ngoài).</summary>
        public readonly float Edge;

        /// <summary>Xuyên sáng khi nhìn ngược nắng (lá mỏng 0,5; đá 0).</summary>
        public readonly float Translucency;

        /// <summary>Độ bóng khi khô (đá ướt, lá bóng...). Trời mưa thì shader tự bóng thêm.</summary>
        public readonly float Gloss;

        public WindProfile(float sway, float trunk, float flutter, float petPush, float edge, float translucency, float gloss)
        {
            Sway = sway;
            Trunk = trunk;
            Flutter = flutter;
            PetPush = petPush;
            Edge = edge;
            Translucency = translucency;
            Gloss = gloss;
        }

        public bool Moves => Sway > 0.001f;

        public static readonly WindProfile Still = new WindProfile(0f, 0f, 0f, 0f, 0f, 0f, 0.06f);
    }

    /// <summary>Độ lay theo loại món / ô (bản dựng bằng code đã có màu đỉnh riêng; bảng này cho model ngoài).</summary>
    public static class WindProfiles
    {
        public static WindProfile For(PropKind kind, string slot = null)
        {
            switch (kind)
            {
                case PropKind.Tree:
                    // liễu rủ: sợi lá dài lay nhiều; thông: cành cứng
                    if (slot != null && slot.StartsWith("Tree_Willow", StringComparison.Ordinal)) return new WindProfile(0.85f, 0.3f, 0.6f, 0f, 0.4f, 0.55f, 0.05f);
                    if (slot != null && slot.StartsWith("Tree_Pine", StringComparison.Ordinal)) return new WindProfile(0.35f, 0.25f, 0.25f, 0f, 0.6f, 0.3f, 0.04f);
                    return new WindProfile(0.5f, 0.32f, 0.8f, 0f, 0.6f, 0.5f, 0.06f);
                case PropKind.FarTree: return new WindProfile(0.25f, 0.3f, 0f, 0f, 0.4f, 0.3f, 0.02f);
                case PropKind.Bush: return new WindProfile(0.45f, 0.08f, 0.7f, 0.35f, 0.7f, 0.45f, 0.06f);
                case PropKind.Flower: return new WindProfile(1f, 0.04f, 0.5f, 1f, 0f, 0.45f, 0.04f);
                case PropKind.Reeds: return new WindProfile(1f, 0.06f, 0.3f, 0.6f, 0f, 0.35f, 0.05f);
                case PropKind.Clump: return new WindProfile(1f, 0.04f, 0.4f, 0.9f, 0f, 0.4f, 0.04f);
                case PropKind.LilyPad: return new WindProfile(0.15f, 0f, 0.2f, 0f, 1f, 0.2f, 0.35f);
                case PropKind.Lotus: return new WindProfile(0.7f, 0.1f, 0.3f, 0.6f, 0f, 0.3f, 0.05f);
                case PropKind.Mushroom: return new WindProfile(0f, 0f, 0f, 0f, 0f, 0.15f, 0.12f);
                case PropKind.Rock: return new WindProfile(0f, 0f, 0f, 0f, 0f, 0f, 0.1f);
                case PropKind.SteppingStone: return new WindProfile(0f, 0f, 0f, 0f, 0f, 0f, 0.12f);
                default: return WindProfile.Still;   // rào, cổng, nhà
            }
        }
    }

    /// <summary>
    /// Tính độ lay từng đỉnh của 1 model (C# thuần, tất định): gốc 0 → ngọn 1, thân cây cứng (dưới <see cref="WindProfile.Trunk"/>),
    /// mép ngoài tán lay hơn lõi, + pha riêng mỗi cụm lá (cụm lá không lay cùng nhịp). Unity ghi vào UV3 (x = độ lay, y = pha),
    /// shader PawAI/Model đọc ra; gộp lô vẽ vẫn giữ.
    /// </summary>
    public static class WindBake
    {
        /// <summary>Độ lay 0..1 của 1 điểm (khung model: gốc ở chân, +Y lên) trong khung bao [min, max].</summary>
        public static float Weight(Vector3 p, Vector3 min, Vector3 max, WindProfile prof)
        {
            if (!prof.Moves) return 0f;
            float h = Math.Max(1e-4f, max.Y - Math.Min(0f, min.Y));
            float y = Clamp01((p.Y - Math.Max(0f, min.Y)) / h);
            float trunk = Clamp(prof.Trunk, 0f, 0.95f);
            float up = Clamp01((y - trunk) / (1f - trunk));
            up = (float)Math.Pow(up, 1.4);
            // khoảng cách ngang tới trục đứng qua gốc, so với nửa bề ngang khung bao
            float halfW = Math.Max(1e-4f, Math.Max(Math.Max(Math.Abs(min.X), Math.Abs(max.X)), Math.Max(Math.Abs(min.Z), Math.Abs(max.Z))));
            float r = Clamp01((float)Math.Sqrt(p.X * p.X + p.Z * p.Z) / halfW);
            float edge = Lerp(1f, 0.45f + 0.75f * r, Clamp01(prof.Edge));
            return Clamp01(up * edge);
        }

        /// <summary>Pha lay 0..1 theo cụm (ô 0,35 m): các cụm lá lệch nhịp nhau.</summary>
        public static float Phase(Vector3 p)
        {
            int x = (int)Math.Floor(p.X / 0.35f), y = (int)Math.Floor(p.Y / 0.35f), z = (int)Math.Floor(p.Z / 0.35f);
            return Rand(x * 7 + z * 131, y, 917);
        }

        /// <summary>Độ lay + pha cho mọi đỉnh (UV3 của lưới). `min`/`max` = khung bao cả model (mọi lưới con, khung model).</summary>
        public static Vector2[] Bake(IReadOnlyList<Vector3> positions, Vector3 min, Vector3 max, WindProfile prof)
        {
            var w = new Vector2[positions.Count];
            for (int i = 0; i < w.Length; i++) w[i] = new Vector2(Weight(positions[i], min, max, prof), Phase(positions[i]));
            return w;
        }
    }
}

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Đợt gió (16/12, Dat: "cây đung đưa theo gió, lá cây xào xạc"), C# thuần, có test: nền gió đều đều, thỉnh thoảng 1 đợt gió lùa qua vườn
    /// (lên dần ~1,2 giây, giữ ~1,6 giây, lặng dần ~2,6 giây). Trong đợt gió: cây ngả mạnh hơn, lá rơi nhiều, tiếng lá xào xạc to lên.
    /// Trời gió / mưa bão thì đợt gió tới dày hơn. <see cref="Swell"/> 0..1 = đợt gió đang mạnh tới đâu.
    /// </summary>
    public sealed class WindGusts
    {
        public const float Rise = 1.2f, Hold = 1.6f, Fall = 2.6f;
        public const float Length = Rise + Hold + Fall;

        private float _wait, _t = -1f, _peak;

        public WindGusts(float firstWait = 6f) => _wait = Math.Max(0f, firstWait);

        /// <summary>Đợt gió đang mạnh tới đâu 0..1 (0 = gió nền).</summary>
        public float Swell { get; private set; }

        /// <summary>Vừa có 1 đợt gió bắt đầu ở bước Step này (cho lá rơi ào, tiếng lá to).</summary>
        public bool Started { get; private set; }

        /// <summary>Giây chờ tới đợt kế (trời lặng 22–44 giây, gió to / bão 8–16 giây).</summary>
        public static float Gap(float wind, float gust, double roll)
        {
            float storm = Math.Min(1f, Math.Max(0f, wind * 0.9f + gust * 0.9f));
            float lo = 22f - 14f * storm, hi = 44f - 28f * storm;
            return lo + (float)(Math.Max(0.0, Math.Min(1.0, roll)) * (hi - lo));
        }

        /// <summary>Độ mạnh đợt gió theo thời gian đã qua trong đợt (0..Length).</summary>
        public static float Envelope(float t)
        {
            if (t < 0f || t >= Length) return 0f;
            if (t < Rise) { float u = t / Rise; return u * u * (3f - 2f * u); }
            if (t < Rise + Hold) return 1f;
            float v = 1f - (t - Rise - Hold) / Fall;
            return v * v * (3f - 2f * v);
        }

        /// <param name="roll">Số ngẫu nhiên 0..1 (test truyền số cố định): khoảng chờ + độ mạnh đợt kế.</param>
        public void Step(float dt, float wind, float gust, double roll)
        {
            Started = false;
            if (dt <= 0f) return;
            if (_t >= 0f)
            {
                _t += dt;
                if (_t >= Length)
                {
                    _t = -1f;
                    _wait = Gap(wind, gust, roll);
                }
            }
            else
            {
                _wait -= dt;
                if (_wait <= 0f)
                {
                    _t = 0f;
                    _peak = 0.65f + 0.35f * (float)Math.Max(0.0, Math.Min(1.0, roll));
                    Started = true;
                }
            }
            Swell = _t >= 0f ? Envelope(_t) * _peak : 0f;
        }

        /// <summary>DEV / test: cho 1 đợt gió tới ngay.</summary>
        public void Trigger()
        {
            _wait = 0f;
        }

        /// <summary>Sức gió đưa cho shader (nền + đợt gió).</summary>
        public static float WindWith(float wind, float swell) => Math.Min(1f, wind + 0.22f * swell);

        /// <summary>Gió giật đưa cho shader (nền + đợt gió): đợt gió làm cây ngả hẳn theo hướng gió.</summary>
        public static float GustWith(float gust, float swell) => Math.Min(1f, gust + 0.6f * swell);

        /// <summary>Tiếng lá xào xạc to bao nhiêu (0..1): gió nền nhẹ chỉ lăn tăn, đợt gió thì rõ.</summary>
        public static float RustleVolume(float wind, float swell, float nearTrees01) =>
            Math.Min(1f, (0.08f + 0.3f * wind + 0.55f * swell) * (0.35f + 0.65f * Math.Max(0f, Math.Min(1f, nearTrees01))));
    }
}
