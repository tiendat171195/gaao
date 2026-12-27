using System;
using System.Collections.Generic;
using PawAI.Core;

namespace PawAI.Battle
{
    /// <summary>
    /// Kịch bản quái của 100 màn săn (G96). Quái kéo tới theo ĐỘI HÌNH (hàng dọc, cánh cung, vòng vây) để có hình mà vẽ, 1 phần mang ấn trên đầu phải vẽ
    /// đúng hình mới phá. Mỗi màn dựng từ số thứ tự của nó (cùng màn = luôn cùng đội hình), khó dần đều:
    ///  * số con: 9 con ở màn 1-1 tới khoảng 75 con ở map 10; số con trên bãi cùng lúc 4 → 14; đợt sau chỉ tới khi đợt trước gần hết, càng về sau càng gối nhau;
    ///  * ấn: màn đầu không có ấn ở đợt 1, map 1–2 mỗi con 1 lớp, về sau tới 3 lớp; hình lấy trong các hình bé ĐÃ học, hình mới học hay gặp hơn;
    ///  * màn dạy chiêu (<see cref="SkillBook.TaughtAt"/>): đợt đầu chỉ có 2–3 con hiền mang đúng hình mới, để có chỗ mà tập.
    /// Mục tiêu theo số màn: 4 và 9 có đầu đàn, 7 giữ tổ chim, 10 đánh trùm, còn lại hạ hết quái.
    /// </summary>
    public static class HuntScripts
    {
        private const float Right = 0f, Left = (float)Math.PI;

        /// <summary>Hình được phép xuất hiện ở màn `index`: mọi chiêu học trước đó, cũ tới mới, + hình mới của màn này ở cuối (nếu có).</summary>
        public static List<Shape> ShapesAt(int index)
        {
            var s = new List<Shape>();
            foreach (SkillInfo k in SkillBook.All)
                if (k.Lesson <= index) s.Add(k.Shape);
            return s;
        }

        /// <summary>Cong đều từ a tới b theo t (0..1).</summary>
        private static float Mix(float a, float b, float t) => a + (b - a) * Math.Max(0f, Math.Min(1f, t));

        public static void Build(HuntPlan p)
        {
            HuntMap map = HuntMaps.Get(p.Region);
            int index = p.Region * SkillBook.StagesPerMap + p.Number - 1;
            var rng = new SeededRandom((ulong)(9600 + index), 96UL);
            float R() => (float)rng.NextDouble();
            float t = index / 99f, early = index / 14f, mid = (index - 14f) / 40f;
            SkillInfo lesson = SkillBook.TaughtAt(index);
            List<Shape> shapes = ShapesAt(index);
            if (lesson != null) shapes.Remove(lesson.Shape);

            p.MaxAlive = (int)Math.Round(Mix(4f, 9f, early) + Mix(0f, 5f, mid));
            p.NextWaveAt = (int)Math.Round(Mix(0f, 2f, early) + Mix(0f, 3f, mid));
            p.MaxWindups = (int)Math.Round(Mix(1f, 3f, early) + Mix(0f, 3f, mid));

            var pool = new List<MonsterKind>();
            for (int i = 0; i < map.Pool.Length; i++)
                if (map.From[i] <= p.Number) pool.Add(map.Pool[i]);
            MonsterKind Kind(int i) => pool[((i % pool.Count) + pool.Count) % pool.Count];

            // ---- hình cho 1 nhóm: hình mới học gặp nhiều hơn, vẫn lẫn hình cũ; nhiều lớp thì các lớp khác nhau
            Shape last = Shape.None;
            Shape PickShape(Shape not)
            {
                float sum = 0f;
                float W(int i) => shapes[i] == not || shapes[i] == last ? (shapes.Count > 2 ? 0f : 0.2f) : i >= shapes.Count - 3 ? 2.2f : 1f;
                for (int i = 0; i < shapes.Count; i++) sum += W(i);
                float r = R() * sum;
                for (int i = 0; i < shapes.Count; i++)
                    if ((r -= W(i)) < 0f) return shapes[i];
                return shapes[0];
            }
            Shape[] Seals(int layers)
            {
                layers = Math.Max(1, Math.Min(layers, Math.Max(1, shapes.Count)));
                var s = new Shape[layers];
                for (int i = 0; i < layers; i++) s[i] = PickShape(i > 0 ? s[i - 1] : Shape.None);
                last = s[0];
                return s;
            }
            int Layers()   // map 1–2: 1 lớp; rồi 2 lớp, 3 lớp mọc dần
            {
                float two = Mix(0f, 0.65f, (index - 15f) / 40f), three = Mix(0f, 0.35f, (index - 50f) / 45f);
                float r = R();
                return r < three ? 3 : r < two + three ? 2 : 1;
            }

            float side = R() < 0.5f ? Right : Left;
            float Turn() => (R() - 0.5f) * 0.9f;
            List<HuntSpawn> Plain(int n, float at, float delay, int kind)
            {
                float r = R();
                if (n >= 8 && r < 0.55f) return Ring(Kind(kind), Kind(kind + 1), n, delay);
                if (r < 0.45f || n < 3) return Column(Kind(kind), n, at + Turn(), delay);
                return Bow(Kind(kind), n, at, Math.Min(1.8f, 0.5f + n * 0.16f), delay);
            }
            List<HuntSpawn> Sealed(int n, float at, float delay, int kind, params Shape[] seals)
            {
                float r = R();
                if (n >= 5 && r < 0.3f) return Seal(Ring(Kind(kind), Kind(kind + 1), n, delay), seals);
                return Seal(r < 0.6f ? Bow(Kind(kind), n, at, 0.3f + n * 0.16f, delay) : Column(Kind(kind), n, at + Turn(), delay), seals);
            }

            // ---- bao nhiêu đợt, mỗi đợt bao nhiêu con
            int waves = index < 4 ? 3 : index < 14 ? 4 : index < 45 ? 5 : 6;
            float total = Mix(9f, 26f, early) + Mix(0f, 18f, mid) + Mix(0f, 30f, (index - 45f) / 54f);
            float share = index == 0 ? 0.2f : Mix(0.3f, 0.45f, early) + Mix(0f, 0.15f, mid);   // phần quái mang ấn
            if (p.Goal == HuntGoal.Boss)
            {
                waves = index < 20 ? 2 : 3;
                total *= 0.62f;
            }

            if (lesson != null)
            {
                p.Waves.Add(Wave(Seal(Bow(Kind(0), index < 10 ? 2 : 3, side, 0.6f, 0f), lesson.Shape)));
                p.LessonWave = true;
                waves = Math.Max(2, waves - 1);
                side = Left - side;
            }
            for (int w = 0; w < waves; w++)
            {
                float grow = waves > 1 ? 0.72f + 0.56f * w / (waves - 1) : 1f;
                int n = Math.Max(2, (int)Math.Round(total / waves * grow));
                int kind = (int)(R() * 8f);
                bool final = w == waves - 1;
                int marked = index == 0 && w == 0 ? 0 : Math.Max(1, (int)Math.Round(n * share));
                if (final && p.Goal == HuntGoal.Elite) marked = Math.Max(1, marked - 1);
                int plain = Math.Max(0, n - marked);
                var groups = new List<List<HuntSpawn>>();
                if (final && p.Goal == HuntGoal.Elite)
                {
                    int layers = 2 + (index >= 12 ? 1 : 0) + (index >= 45 ? 1 : 0);
                    Shape[] s = Seals(layers);
                    if (lesson != null) s[s.Length - 1] = lesson.Shape;   // lớp cuối của đầu đàn là hình mới học
                    groups.Add(Seal(Elite(Kind(kind), side), s));
                }
                if (marked > 0)
                {
                    // hình mới còn xuất hiện lại lẫn trong đợt sau, để không phải chỉ vẽ 1 lần rồi quên
                    Shape[] a = lesson != null && w % 2 == 0 ? new[] { lesson.Shape } : Seals(Layers());
                    int first = marked >= 5 ? marked - marked / 2 : marked;
                    groups.Add(Sealed(first, side, 0f, kind, a));
                    if (marked > first) groups.Add(Sealed(marked - first, Left - side, 0.4f, kind + 1, Seals(Layers())));
                }
                if (plain > 0)
                {
                    int half = plain >= 9 ? plain / 2 : plain;
                    groups.Add(Plain(half, Left - side, marked > 0 ? 0.7f : 0f, kind + 1));
                    if (plain > half) groups.Add(Plain(plain - half, side, 0.8f, kind + 2));
                }
                if (p.Goal == HuntGoal.Protect)
                    foreach (List<HuntSpawn> g in groups) Raid(g, 3 + index / 40);   // map sau đông hơn: số con cướp tổ mỗi đợt vẫn 3–5
                p.Waves.Add(Wave(groups.ToArray()));
                if (R() < 0.65f) side = Left - side;
            }
            if (p.Goal == HuntGoal.Boss)
            {
                int guards = Math.Max(2, (int)Math.Round(total / 4f));
                p.Waves.Add(Wave(One(p.BossKind, side, 0f), Plain(guards, Left - side, 1.4f, 0), Sealed(Math.Max(1, guards / 2), side + 0.7f, 1.8f, 1, Seals(1))));
                int k = index < 10 ? 1 : index < 40 ? 2 : 3;   // trùm bật ấn 3 lần, lần sau nhiều lớp hơn
                p.BossSeals = new[] { Seals(k), Seals(index < 10 ? 1 : k), Seals(index < 10 ? 2 : k + 1) };
            }
        }

        /// <summary>Cả nhóm mang ấn (nhiều hình = nhiều lớp, vẽ lần lượt).</summary>
        private static List<HuntSpawn> Seal(List<HuntSpawn> g, params Shape[] seals)
        {
            for (int i = 0; i < g.Count; i++)
            {
                HuntSpawn s = g[i];
                s.Seals = seals;
                g[i] = s;
            }
            return g;
        }

        private static HuntWave Wave(params List<HuntSpawn>[] groups)
        {
            var w = new HuntWave();
            foreach (List<HuntSpawn> g in groups) w.Spawns.AddRange(g);
            return w;
        }

        private static List<HuntSpawn> One(MonsterKind kind, float angle, float delay) =>
            new List<HuntSpawn> { new HuntSpawn { Kind = kind, Placed = true, Angle = angle, Side = Math.Cos(angle) >= 0 ? 1 : -1, Delay = delay } };

        private static List<HuntSpawn> Elite(MonsterKind kind, float angle)
        {
            List<HuntSpawn> one = One(kind, angle, 0f);
            HuntSpawn s = one[0];
            s.Elite = true;
            one[0] = s;
            return one;
        }

        /// <summary>Hàng dọc: con sau nối đuôi con trước.</summary>
        private static List<HuntSpawn> Column(MonsterKind kind, int n, float angle, float delay)
        {
            var g = new List<HuntSpawn>();
            for (int i = 0; i < n; i++)
                g.Add(new HuntSpawn { Kind = kind, Placed = true, Angle = angle, Back = i * 0.85f, Side = Math.Cos(angle) >= 0 ? 1 : -1, Delay = i == 0 ? delay : 0f });
            return g;
        }

        /// <summary>Cánh cung: dàn ngang trong góc `spread` (rad) quanh hướng `angle`.</summary>
        private static List<HuntSpawn> Bow(MonsterKind kind, int n, float angle, float spread, float delay)
        {
            var g = new List<HuntSpawn>();
            for (int i = 0; i < n; i++)
            {
                float a = angle + (n > 1 ? (i / (float)(n - 1) - 0.5f) * spread : 0f);
                g.Add(new HuntSpawn { Kind = kind, Placed = true, Angle = a, Side = Math.Cos(angle) >= 0 ? 1 : -1, Delay = i == 0 ? delay : 0f });
            }
            return g;
        }

        /// <summary>Vòng vây: 2 loài xen kẽ khắp vòng (chừa phía trước mặt camera và lưng đồi).</summary>
        private static List<HuntSpawn> Ring(MonsterKind a, MonsterKind b, int n, float delay)
        {
            var g = new List<HuntSpawn>();
            int right = (n + 1) / 2;
            for (int i = 0; i < n; i++)
            {
                bool r = i < right;
                int k = r ? i : i - right, m = r ? right : n - right;
                float t = m > 1 ? k / (float)(m - 1) * 2f - 1f : 0f;
                g.Add(new HuntSpawn { Kind = i % 2 == 0 ? a : b, Placed = true, Angle = (r ? Right : Left) + t * 1.2f, Side = r ? 1 : -1, Delay = i == 0 ? delay : 0f });
            }
            return g;
        }

        /// <summary>Mỗi `every` con thì 1 con là quái cướp tổ.</summary>
        private static List<HuntSpawn> Raid(List<HuntSpawn> g, int every)
        {
            for (int i = 0; i < g.Count; i += every)
            {
                HuntSpawn s = g[i];
                s.Raider = true;
                g[i] = s;
            }
            return g;
        }
    }
}
