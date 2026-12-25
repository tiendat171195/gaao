using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Garden
{
    /// <summary>Kiểu nổ của 1 quả pháo hoa (26/12).</summary>
    public enum ShellKind
    {
        /// <summary>Mẫu đơn: quả cầu chấm sáng tròn đầy, đổi màu giữa chừng.</summary>
        Peony = 0,

        /// <summary>Hoa cúc: tia dài có đuôi, tỏa đều mọi hướng.</summary>
        Chrysanthemum = 1,

        /// <summary>Liễu: tia vàng dài rủ xuống, lấp lánh rất lâu.</summary>
        Willow = 2,

        /// <summary>Cọ: ít tia nhưng to, cong như tàu lá.</summary>
        Palm = 3,

        /// <summary>Sao Thổ: quả cầu nhỏ có vành đai khác màu.</summary>
        Saturn = 4,

        /// <summary>Lách tách: tàn hết rồi mới nổ lốp đốp trắng khắp quả cầu.</summary>
        Crackle = 5,

        /// <summary>Trái tim (luôn quay mặt về người xem).</summary>
        Heart = 6,

        /// <summary>Dấu chân mèo (luôn quay mặt về người xem): quả chốt của mỗi hộp.</summary>
        Paw = 7,
    }

    /// <summary>1 quả pháo trong màn bắn. Vị trí theo khung sân khấu: X = sang phải, Y = lên cao, Z = ra xa người xem (m, tính từ hộp pháo).</summary>
    public readonly struct ShellPlan
    {
        public readonly ShellKind Kind;

        /// <summary>Rời hộp lúc nào (giây kể từ lúc châm ngòi) và bay bao lâu thì nổ.</summary>
        public readonly float LaunchAt, Flight;

        public readonly Vector3 Burst;
        public readonly float Radius;

        /// <summary>Màu HDR (lớn hơn 1 thì Bloom làm tỏa sáng).</summary>
        public readonly Rgb Main, Second;

        public ShellPlan(ShellKind kind, float launchAt, float flight, Vector3 burst, float radius, Rgb main, Rgb second)
        {
            Kind = kind;
            LaunchAt = launchAt;
            Flight = flight;
            Burst = burst;
            Radius = radius;
            Main = main;
            Second = second;
        }

        public float BurstAt => LaunchAt + Flight;
        public float EndAt => BurstAt + FireworkShow.LifeOf(Kind);
    }

    /// <summary>1 tia của quả pháo: bay ra theo `Dir` (độ dài = phần bán kính nó đi tới), chậm dần vì sức cản, rơi dần vì trọng lực.</summary>
    public struct ShellStar
    {
        public Vector3 Dir;
        public Rgb From, To;

        /// <summary>Sống bao lâu, đuôi dài bao nhiêu giây bay, bề rộng tia (m), cỡ đầu tia (m).</summary>
        public float Life, Tail, Width, Head;

        /// <summary>Sức cản (1/giây) và độ rơi (m/giây²).</summary>
        public float Drag, Fall;

        /// <summary>Lấp lánh: đuôi lóe sao nhỏ. Pop &gt; 0: tới giây này thì nổ lách tách tại chỗ.</summary>
        public bool Glitter;
        public float Pop;
    }

    /// <summary>
    /// Màn pháo hoa (26/12, Dat: "làm lại hiệu ứng pháo hoa luôn nhé"), C# thuần: hộp nhỏ 3 quả, hộp lớn 8 quả, mỗi quả một kiểu, quả chốt là
    /// dấu chân mèo. Vị trí nổ tính cho máy quay ngước lên của <see cref="SkyStage"/> nên cả quả luôn lọt khung hình dọc.
    /// </summary>
    public static class FireworkShow
    {
        /// <summary>Châm ngòi tới quả đầu tiên: đủ cho máy quay hạ xuống ngước lên trời và trời ban ngày kịp sẩm.</summary>
        public const float Fuse = 2.1f;

        /// <summary>Sau quả cuối còn chừng này giây cho tàn và khói tan rồi máy quay mới về.</summary>
        public const float Rest = 0.4f;

        public static readonly Rgb Rose = new Rgb(3.1f, 0.62f, 0.95f), Gold = new Rgb(3.1f, 1.95f, 0.5f), Mint = new Rgb(0.55f, 2.7f, 1.35f), Sky = new Rgb(0.55f, 1.55f, 3.4f),
                                   Violet = new Rgb(2f, 0.75f, 3.3f), Orange = new Rgb(3.2f, 1.15f, 0.3f), Cream = new Rgb(3f, 2.6f, 1.9f);

        private static readonly Rgb[] Colors = { Rose, Mint, Sky, Violet, Orange };

        /// <summary>Quả này sáng bao lâu từ lúc nổ (giây).</summary>
        public static float LifeOf(ShellKind k)
        {
            switch (k)
            {
                case ShellKind.Willow: return 3.6f;
                case ShellKind.Palm: return 2.4f;
                case ShellKind.Chrysanthemum: return 2.3f;
                case ShellKind.Crackle: return 2.3f;
                case ShellKind.Heart:
                case ShellKind.Paw: return 2.7f;
                default: return 2f;
            }
        }

        /// <summary>Lịch bắn của 1 hộp. Đúng `rockets` quả (nhỏ 3, lớn 8; số khác thì cắt bớt / lặp mẫu, quả cuối vẫn là dấu chân mèo).</summary>
        public static List<ShellPlan> Plan(bool big, int rockets, Random rng)
        {
            rockets = Math.Max(1, rockets);
            var list = new List<ShellPlan>(rockets);
            int shift = rng.Next(Colors.Length);
            Rgb Pick(int i) => Colors[(i + shift) % Colors.Length];
            float Jit(float a) => ((float)rng.NextDouble() - 0.5f) * 2f * a;
            float flip = rng.Next(2) == 0 ? 1f : -1f;
            void Add(ShellKind k, float at, float x, float y, float r, Rgb a, Rgb b) =>
                list.Add(new ShellPlan(k, Fuse + at, 1.05f + Jit(0.06f), new Vector3(x * flip + Jit(0.15f), y + Jit(0.15f), SkyStage.BurstAway + Jit(0.5f)), r, a, b));
            if (!big)
            {
                Add(ShellKind.Chrysanthemum, 0f, -0.75f, 7.9f, 3.4f, Pick(0), Gold);
                Add(ShellKind.Saturn, 1.55f, 0.8f, 8.5f, 2.9f, Pick(1), Pick(3));
                Add(ShellKind.Paw, 3.2f, 0f, 8.3f, 3.3f, Pick(2), Cream);
            }
            else
            {
                Add(ShellKind.Peony, 0f, -0.8f, 8.0f, 3.5f, Pick(0), Gold);
                Add(ShellKind.Saturn, 1.35f, 0.8f, 8.7f, 3f, Pick(1), Pick(2));
                Add(ShellKind.Palm, 2.7f, -1.1f, 8.2f, 3.8f, Gold, Orange);
                Add(ShellKind.Crackle, 3.15f, 1.1f, 9.0f, 3.3f, Pick(3), Cream);
                Add(ShellKind.Heart, 4.9f, 0f, 8.4f, 3.3f, Rose, Cream);
                Add(ShellKind.Willow, 6.6f, -1.95f, 7.1f, 3.2f, Gold, Orange);   // chốt: 2 cây liễu vàng 2 bên, dấu chân mèo bung ở giữa
                Add(ShellKind.Willow, 6.85f, 1.95f, 7.3f, 3.2f, Gold, Orange);
                Add(ShellKind.Paw, 7.7f, 0f, 8.4f, 3.3f, Pick(4), Cream);
            }
            if (rockets == list.Count) return list;
            ShellPlan last = list[list.Count - 1];
            var fit = new List<ShellPlan>(rockets);
            for (int i = 0; i < rockets - 1; i++)
            {
                ShellPlan p = list[i % (list.Count - 1)];
                fit.Add(new ShellPlan(p.Kind, Fuse + i * 1.2f, p.Flight, p.Burst, p.Radius, p.Main, p.Second));
            }
            fit.Add(new ShellPlan(last.Kind, Fuse + (rockets - 1) * 1.2f, last.Flight, last.Burst, last.Radius, last.Main, last.Second));
            return fit;
        }

        /// <summary>Cả màn dài bao lâu (giây): quả cuối cùng tắt hẳn.</summary>
        public static float SecondsOf(IReadOnlyList<ShellPlan> plan)
        {
            float end = 0f;
            for (int i = 0; i < plan.Count; i++) end = Math.Max(end, plan[i].EndAt);
            return end + Rest;
        }

        /// <summary>Quả pháo đang bay: rời hộp nhanh rồi chậm dần tới điểm nổ (0 = trong hộp, 1 = điểm nổ).</summary>
        public static float Climb(float u)
        {
            u = u < 0f ? 0f : u > 1f ? 1f : u;
            return u * (1.75f - 0.75f * u);
        }

        // ------------------------------------------------------------------ các tia

        /// <summary>Dựng các tia của 1 quả vào `into` (xóa cũ). `right` / `up` = mặt phẳng nhìn về người xem, cho trái tim + dấu chân.</summary>
        public static void Stars(in ShellPlan p, Vector3 right, Vector3 up, Random rng, List<ShellStar> into)
        {
            into.Clear();
            float R() => (float)rng.NextDouble();
            float life = LifeOf(p.Kind);
            Rgb main = p.Main, second = p.Second;
            switch (p.Kind)
            {
                case ShellKind.Peony:
                    Sphere(into, 104, rng, 0.05f, new ShellStar { From = main, To = second, Life = life, Tail = 0.2f, Width = 0.09f, Head = 0.26f, Drag = 2.5f, Fall = 1.3f });
                    Sphere(into, 26, rng, 0.05f, new ShellStar { From = second, To = second, Life = life * 0.8f, Tail = 0.14f, Width = 0.07f, Head = 0.2f, Drag = 2.5f, Fall = 1.1f }, 0.45f);
                    break;
                case ShellKind.Chrysanthemum:
                    Sphere(into, 104, rng, 0.08f, new ShellStar { From = main, To = second, Life = life, Tail = 0.62f, Width = 0.1f, Head = 0.17f, Drag = 1.9f, Fall = 1.4f });
                    break;
                case ShellKind.Willow:
                    Sphere(into, 64, rng, 0.22f, new ShellStar { From = main, To = second, Life = life, Tail = 1.05f, Width = 0.085f, Head = 0.13f, Drag = 1.5f, Fall = 2.3f, Glitter = true });
                    for (int i = 0; i < into.Count; i++)   // hơi hắt lên rồi mới rủ
                    {
                        ShellStar s = into[i];
                        s.Dir = new Vector3(s.Dir.X, s.Dir.Y * 0.8f + 0.22f, s.Dir.Z);
                        into[i] = s;
                    }
                    break;
                case ShellKind.Palm:
                    for (int i = 0; i < 13; i++)
                    {
                        float a = (i + R() * 0.4f) / 13f * (float)Math.PI * 2f, lift = 0.25f + 0.6f * R();
                        Vector3 d = Vector3.Normalize(new Vector3((float)Math.Cos(a), lift, (float)Math.Sin(a))) * (0.85f + 0.2f * R());
                        into.Add(new ShellStar { Dir = d, From = main, To = second, Life = life * (0.9f + 0.1f * R()), Tail = 0.85f, Width = 0.24f, Head = 0.34f, Drag = 1.7f, Fall = 2.6f, Glitter = true });
                    }
                    Sphere(into, 22, rng, 0.1f, new ShellStar { From = Cream, To = main, Life = life * 0.6f, Tail = 0.15f, Width = 0.06f, Head = 0.16f, Drag = 2.6f, Fall = 1.2f }, 0.42f);
                    break;
                case ShellKind.Saturn:
                {
                    Sphere(into, 58, rng, 0.04f, new ShellStar { From = main, To = main, Life = life, Tail = 0.2f, Width = 0.08f, Head = 0.23f, Drag = 2.6f, Fall = 1.1f }, 0.62f);
                    float tilt = 0.35f + 0.25f * R(), roll = R() < 0.5f ? 1f : -1f;
                    Vector3 fwd = Vector3.Cross(right, up), u = right * (float)Math.Cos(tilt) + up * ((float)Math.Sin(tilt) * roll), w = Vector3.Normalize(fwd + up * 0.42f);
                    for (int i = 0; i < 44; i++)
                    {
                        float a = i / 44f * (float)Math.PI * 2f;
                        into.Add(new ShellStar { Dir = (u * (float)Math.Cos(a) + w * (float)Math.Sin(a)) * 1.22f, From = second, To = Cream, Life = life, Tail = 0.22f, Width = 0.09f, Head = 0.24f, Drag = 2.6f, Fall = 1.1f });
                    }
                    break;
                }
                case ShellKind.Crackle:
                    Sphere(into, 66, rng, 0.12f, new ShellStar { From = main, To = main, Life = life * 0.62f, Tail = 0.34f, Width = 0.08f, Head = 0.17f, Drag = 2.2f, Fall = 1.2f });
                    for (int i = 0; i < into.Count; i++)
                    {
                        ShellStar s = into[i];
                        s.Pop = life * (0.5f + 0.42f * R());
                        into[i] = s;
                    }
                    break;
                case ShellKind.Heart:
                    Shape(into, HeartPoints(), right, up, new ShellStar { From = main, To = main, Life = life, Tail = 0.16f, Width = 0.09f, Head = 0.3f, Drag = 3.2f, Fall = 0.32f });
                    Shape(into, HeartPoints(0.52f, 22), right, up, new ShellStar { From = second, To = main, Life = life * 0.9f, Tail = 0.12f, Width = 0.07f, Head = 0.22f, Drag = 3.2f, Fall = 0.32f });
                    break;
                default:
                    Shape(into, PawPoints(), right, up, new ShellStar { From = main, To = main, Life = life, Tail = 0.16f, Width = 0.09f, Head = 0.3f, Drag = 3.2f, Fall = 0.32f });
                    Shape(into, PawPoints(0.45f, 0.5f), right, up, new ShellStar { From = second, To = main, Life = life * 0.9f, Tail = 0.12f, Width = 0.07f, Head = 0.22f, Drag = 3.2f, Fall = 0.32f });
                    break;
            }
        }

        /// <summary>Tia ở đâu so với tâm nổ sau `t` giây (m), quả bán kính `radius`.</summary>
        public static Vector3 At(in ShellStar s, float radius, float t)
        {
            if (t <= 0f) return Vector3.Zero;
            float gone = 1f - (float)Math.Exp(-s.Drag * t);
            return s.Dir * (radius * gone) - Vector3.UnitY * (s.Fall / s.Drag * (t - gone / s.Drag));
        }

        /// <summary>Độ sáng của tia ở phần đời `k` (0..1): bừng lên ngay, giữ, rồi tắt dần ở 1/3 cuối.</summary>
        public static float Glow(float k)
        {
            if (k <= 0f || k >= 1f) return 0f;
            float fall = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
            return fall * fall * (k < 0.06f ? 1.6f : 1f);
        }

        /// <summary>Màu của tia ở phần đời `k`: chớp trắng lúc nổ, màu chính, ngả sang màu thứ hai quanh giữa đời.</summary>
        public static Rgb Tint(in ShellStar s, float k)
        {
            float swap = Smooth((k - 0.4f) / 0.22f);
            Rgb c = Rgb.Lerp(s.From, s.To, swap);
            return k < 0.1f ? Rgb.Lerp(Cream, c, k / 0.1f) : c;
        }

        private static float Smooth(float x)
        {
            x = x < 0f ? 0f : x > 1f ? 1f : x;
            return x * x * (3f - 2f * x);
        }

        /// <summary>Rải đều trên mặt cầu (xoắn ốc Fibonacci), xê dịch bán kính `uneven`.</summary>
        private static void Sphere(List<ShellStar> into, int n, Random rng, float uneven, ShellStar like, float scale = 1f)
        {
            float spin = (float)rng.NextDouble() * 6.283f;
            for (int i = 0; i < n; i++)
            {
                float y = 1f - (i + 0.5f) / n * 2f, r = (float)Math.Sqrt(1f - y * y), a = i * 2.39996f + spin;
                like.Dir = new Vector3(r * (float)Math.Cos(a), y, r * (float)Math.Sin(a)) * (scale * (1f - uneven * (float)rng.NextDouble()));
                into.Add(like);
            }
        }

        private static void Shape(List<ShellStar> into, List<Vector2> pts, Vector3 right, Vector3 up, ShellStar like)
        {
            foreach (Vector2 p in pts)
            {
                like.Dir = right * p.X + up * p.Y;
                into.Add(like);
            }
        }

        /// <summary>Viền trái tim trong khung [-1, 1]².</summary>
        public static List<Vector2> HeartPoints(float scale = 1f, int n = 56)
        {
            var l = new List<Vector2>(n);
            for (int i = 0; i < n; i++)
            {
                double a = i / (double)n * Math.PI * 2.0, s = Math.Sin(a);
                l.Add(new Vector2((float)(16.0 * s * s * s / 17.0), (float)((13.0 * Math.Cos(a) - 5.0 * Math.Cos(2 * a) - 2.0 * Math.Cos(3 * a) - Math.Cos(4 * a) + 2.0) / 17.0)) * scale);
            }
            return l;
        }

        /// <summary>Dấu chân mèo trong khung [-1, 1]²: đệm lớn (đáy lượn 2 múi) + 4 ngón. `fill` &lt; 1 = lớp trong, `density` = thưa bớt.</summary>
        public static List<Vector2> PawPoints(float fill = 1f, float density = 1f)
        {
            var l = new List<Vector2>();
            int n = Math.Max(6, (int)(34 * density));
            for (int i = 0; i < n; i++)   // đệm: bầu dục bẹt, đáy hơi lõm giữa
            {
                double a = i / (double)n * Math.PI * 2.0;
                float x = (float)Math.Cos(a) * 0.52f, y = (float)Math.Sin(a) * 0.4f;
                if (y < 0f) y *= 0.82f - 0.28f * (float)Math.Exp(-x * x / 0.03f);
                l.Add(new Vector2(x * fill, y * fill - 0.38f));
            }
            var toes = new[] { new Vector3(-0.72f, 0.16f, 22f), new Vector3(-0.27f, 0.6f, 7f), new Vector3(0.27f, 0.6f, -7f), new Vector3(0.72f, 0.16f, -22f) };
            int m = Math.Max(4, (int)(14 * density));
            foreach (Vector3 t in toes)
            {
                double tilt = t.Z * Math.PI / 180.0, c = Math.Cos(tilt), s = Math.Sin(tilt);
                for (int i = 0; i < m; i++)
                {
                    double a = i / (double)m * Math.PI * 2.0, x = Math.Cos(a) * 0.17 * fill, y = Math.Sin(a) * 0.25 * fill;
                    l.Add(new Vector2(t.X + (float)(x * c - y * s), t.Y + (float)(x * s + y * c)));
                }
            }
            return l;
        }
    }
}
