using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Phase 25: bộ hiệu ứng đòn DÙNG CHUNG cho Săn quái (PvE) và Đấu (PvP) — cùng 1 chiêu thì cùng 1 hình, chỉ khác góc camera.
    /// Không biết gì về luật trận: chủ (HuntFx / SkillFx) đưa vị trí (tâm thân, chân, điểm trúng, vùng đòn) rồi gọi:
    ///  * <see cref="ClawSlash"/>: vết cào thật (đòn thường cào, vồ, vuốt);
    ///  * khiên đỡ riêng theo LOÀI × HỆ (MoveFxGuard.cs);
    ///  * 3 chiêu riêng theo LOÀI × HỆ (2 kỹ năng + 1 tuyệt kỹ, MoveFxCat.cs cho mèo) theo <see cref="MoveStyle"/>.
    /// Hiệu ứng chạy theo thời gian (sóng lướt, sao băng, hút máu...) nằm trong danh sách "runner", <see cref="Tick"/> mỗi frame.
    /// </summary>
    public sealed partial class MoveFx
    {
        /// <summary>Màu lông (Baby chưa có hệ): trắng kem.</summary>
        public static readonly ElementPalette Fur = new ElementPalette(new Color(2.6f, 2.5f, 2.3f), new Color(1.5f, 1.35f, 1.1f), new Color(0.9f, 0.7f, 0.5f), 0.3f);
        public static readonly Color Gold = new Color(3f, 2.3f, 0.7f);
        private static readonly Color Dust = new Color(0.78f, 0.66f, 0.5f);

        private readonly GlowFx _g;
        private readonly List<Runner> _runners = new List<Runner>();
        private readonly List<Runner> _adding = new List<Runner>();
        private float _clock, _accA, _accB, _accC, _veil, _veilTarget;
        private Color _veilTint = Color.black;

        public int SpeciesId { get; }
        public BattleElement Element { get; }
        public ElementPalette Pal { get; }

        /// <summary>Độ cao mặt đất (để vẽ dấu nứt, vòng sóng sát đất).</summary>
        public float FloorY { get; set; }

        /// <summary>Rung màn hình (chủ nối vào camera).</summary>
        public Action<float> Shake;

        public MoveFx(GlowFx glow, int species, BattleElement element)
        {
            _g = glow;
            SpeciesId = species;
            Element = element;
            Pal = element == BattleElement.None ? Fur : ElementPalette.Of(element);
        }

        public float Clock => _clock;

        /// <summary>Là loài này (species &lt; 0 = chưa có loài).</summary>
        public bool Is(Species s) => SpeciesId >= 0 && (Species)SpeciesId == s;

        // ================================================================== mỗi frame

        public void Tick(float dt)
        {
            _clock += dt;
            if (_adding.Count > 0)
            {
                _runners.AddRange(_adding);
                _adding.Clear();
            }
            for (int i = _runners.Count - 1; i >= 0; i--)
            {
                Runner r = _runners[i];
                if (r.Delay > 0f)
                {
                    r.Delay -= dt;
                    if (r.Delay > 0f) continue;
                }
                r.Age += dt;
                bool alive = r.Step(r, dt) && r.Age < r.Life;
                if (!alive) _runners.RemoveAt(i);
            }
            if (_adding.Count > 0)
            {
                _runners.AddRange(_adding);
                _adding.Clear();
            }
            // màn tối của tuyệt kỹ: kéo dần về đích rồi nhả
            _veil = Mathf.MoveTowards(_veil, _veilTarget, dt * (_veilTarget > _veil ? 4f : 1.6f));
            _veilTarget = 0f;
            if (_veil > 0.01f) _g.Veil(_veil, _veilTint);
        }

        /// <summary>Tối sân trong lúc tuyệt kỹ (gọi mỗi frame muốn giữ tối; 0..1).</summary>
        public void HoldVeil(float amount, Color tint)
        {
            if (amount > _veilTarget)
            {
                _veilTarget = amount;
                _veilTint = tint;
            }
        }

        public void Clear()
        {
            _runners.Clear();
            _adding.Clear();
            _veil = _veilTarget = 0f;
        }

        // ================================================================== runner: hiệu ứng chạy theo thời gian

        public sealed class Runner
        {
            public float Age, Life, Delay;
            public Vector3 A, B, C;
            public float X, Y, Acc;
            public int I;
            public Func<Runner, float, bool> Step;

            /// <summary>Tiến độ 0..1 theo Life.</summary>
            public float T => Life > 0f ? Mathf.Clamp01(Age / Life) : 1f;
        }

        public Runner Run(float life, Func<Runner, float, bool> step, float delay = 0f)
        {
            var r = new Runner { Life = life, Step = step, Delay = delay };
            _adding.Add(r);
            return r;
        }

        /// <summary>Làm 1 việc sau `delay` giây.</summary>
        public void After(float delay, Action a)
        {
            if (delay <= 0f)
            {
                a();
                return;
            }
            Run(0.01f, (r, dt) =>
            {
                a();
                return false;
            }, delay);
        }

        // ================================================================== camera

        public static void CamAxes(out Vector3 right, out Vector3 up, out Vector3 fwd)
        {
            Camera cam = Camera.main;
            right = cam != null ? cam.transform.right : Vector3.right;
            up = cam != null ? cam.transform.up : Vector3.up;
            fwd = cam != null ? cam.transform.forward : Vector3.forward;
        }

        /// <summary>Góc (độ) trên màn hình của hướng `dir` (0 = sang phải, 90 = lên).</summary>
        public static float ScreenAngle(Vector3 dir)
        {
            CamAxes(out Vector3 r, out Vector3 u, out _);
            return Mathf.Atan2(Vector3.Dot(dir, u), Vector3.Dot(dir, r)) * Mathf.Rad2Deg;
        }

        private Vector3 OnFloor(Vector3 p, float lift = 0.02f) => new Vector3(p.x, FloorY + lift, p.z);

        // ================================================================== dụng cụ vẽ chung

        public static Vector3 Jitter(float r) => GlowFx.RandomDirection() * (r * Random.Range(0.2f, 1f));

        public static int Rate(ref float acc, float perSecond, float dt)
        {
            acc += perSecond * dt;
            int n = (int)acc;
            acc -= n;
            return n > 12 ? 12 : n;
        }

        private static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        public void Orb(Vector3 at, float radius, ElementPalette pal, float flicker = 0f)
        {
            float k = 1f + flicker * Mathf.Sin(_clock * 43f);
            _g.Draw(new Glow { Pos = at, Size = radius * 3f * k, Color = GlowFx.Hdr(pal.Edge, 0.5f), Opacity = pal.Body * 0.7f });
            _g.Draw(new Glow { Pos = at, Size = radius * 1.9f * k, Color = pal.Main, Opacity = pal.Body * 0.6f });
            _g.Draw(new Glow { Pos = at, Size = radius, Color = pal.Core });
        }

        /// <summary>Khói cuộn (ô Smoke): bông khói xoay chậm, phồng to, mờ dần — màu tối theo viền hệ.</summary>
        public void Smoke(Vector3 at, ElementPalette pal, int count, float scale)
        {
            for (int i = 0; i < count; i++)
                _g.Emit(new Glow
                {
                    Pos = at + Jitter(0.25f * scale), Vel = Jitter(1.4f * scale) + Vector3.up * Random.Range(0.4f, 1.1f), Size = 0.45f * scale, EndSize = Random.Range(1f, 1.5f) * scale,
                    Life = Random.Range(0.6f, 0.9f), Drag = 2f, Gravity = -0.4f, Color = GlowFx.Hdr(pal.Edge, 0.45f), EndColor = GlowFx.Hdr(pal.Edge, 0.15f),
                    Shape = GlowShape.Smoke, Angle = Random.Range(0f, 360f), Spin = Random.Range(-50f, 50f), Opacity = Mathf.Min(0.75f, pal.Body + 0.2f),
                });
        }

        /// <summary>Hệ của 1 bảng màu (so màu lõi).</summary>
        public static BattleElement ElementOf(ElementPalette pal)
        {
            if (pal.Core.Equals(ElementPalette.Fire.Core)) return BattleElement.Fire;
            if (pal.Core.Equals(ElementPalette.Water.Core)) return BattleElement.Water;
            if (pal.Core.Equals(ElementPalette.Light.Core)) return BattleElement.Light;
            if (pal.Core.Equals(ElementPalette.Steel.Core)) return BattleElement.Steel;
            if (pal.Core.Equals(ElementPalette.Shadow.Core)) return BattleElement.Shadow;
            return BattleElement.None;
        }

        /// <summary>Vụ nổ theo hệ: sóng xung kích + kim văng + khói + (lửa: lưỡi lửa) + dấu trên đất (nước: loang, sáng: vòng phép, còn lại: nứt).</summary>
        public void Explode(Vector3 at, ElementPalette pal, float scale, bool ground, float gravity = -1.2f)
        {
            BattleElement el = ElementOf(pal);
            _g.Emit(new Glow { Pos = at, Size = 0.4f * scale, EndSize = 3.4f * scale, Life = 0.32f, Color = GlowFx.Hdr(pal.Core, 0.9f), EndColor = GlowFx.Hdr(pal.Main, 0.3f), Shape = GlowShape.Shock, Angle = Random.Range(0f, 360f) });
            int needles = Mathf.RoundToInt(10 * scale);
            for (int i = 0; i < needles; i++)
            {
                Vector3 d = GlowFx.RandomDirection();
                d.y = Mathf.Abs(d.y) * 0.8f + 0.1f;
                _g.Emit(new Glow
                {
                    Pos = at + d * 0.1f, Vel = d * Random.Range(5f, 9f) * scale, Color = pal.Core, EndColor = GlowFx.Hdr(pal.Main, 0.5f), Size = 0.1f * scale, EndSize = 0.02f,
                    Stretch = 3f, Life = Random.Range(0.2f, 0.32f), Drag = 3.5f, Gravity = 5f, Shape = GlowShape.Spark, Facing = GlowFacing.Velocity,
                });
            }
            Smoke(at, el == BattleElement.Water ? new ElementPalette(pal.Core, pal.Core, pal.Main, 0.3f) : pal, Mathf.RoundToInt(6 * scale), scale);
            if (el == BattleElement.Fire)
                for (int i = 0; i < Mathf.RoundToInt(7 * scale); i++)   // lưỡi lửa bốc lên quanh tâm nổ
                    _g.Emit(new Glow
                    {
                        Pos = at + new Vector3(Random.Range(-0.5f, 0.5f), -0.1f, Random.Range(-0.5f, 0.5f)) * scale, Vel = Vector3.up * Random.Range(1.2f, 2.4f),
                        Color = pal.Core, EndColor = GlowFx.Hdr(pal.Edge, 0.4f), Size = Random.Range(0.45f, 0.7f) * scale, EndSize = 0.15f, Life = Random.Range(0.35f, 0.55f),
                        Shape = GlowShape.Flame, Angle = Random.Range(-12f, 12f), Opacity = pal.Body,
                    });
            if (ground)
            {
                Vector3 g = OnFloor(at);
                if (el == BattleElement.Water)
                    _g.Emit(new Glow { Pos = g, Size = 1.2f * scale, EndSize = 2.8f * scale, Life = 0.55f, Color = pal.Core, EndColor = GlowFx.Hdr(pal.Main, 0.4f), Shape = GlowShape.Splash, Facing = GlowFacing.Ground, Angle = Random.Range(0f, 360f), Opacity = 0.3f });
                else if (el != BattleElement.Light)
                    Crack(g, pal, 2.2f * scale);
                else
                    _g.Emit(new Glow { Pos = g, Size = 2f * scale, EndSize = 2.6f * scale, Life = 0.7f, Color = GlowFx.Hdr(pal.Main, 0.9f), Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Spin = 90f, Opacity = 0.2f });
            }
            _g.Flash(at, pal.Core, 0.9f * scale, 0.12f);
            _g.Flash(at, GlowFx.Hdr(pal.Main, 0.7f), 1.7f * scale, 0.2f);
            _g.Ring(at, pal.Main, 0.2f * scale, 1.5f * scale, 0.3f);
            _g.Burst(at, pal.Main, Mathf.RoundToInt(14 * scale), 3.2f * scale, 0.26f * scale, 0.5f, GlowFx.Hdr(pal.Edge, 0.5f), gravity, 3f, opacity: pal.Body);
            _g.Burst(at, pal.Core, Mathf.RoundToInt(10 * scale), 5.5f * scale, 0.05f, 0.35f, pal.Edge, 6f, 1.2f, true);
            if (ground) _g.Ring(OnFloor(at, 0.03f), pal.Main, 0.3f, 2.2f * scale, 0.45f, true);
        }

        /// <summary>Đất nứt toác (ô Crack) nằm trên mặt đất, mờ dần.</summary>
        public void Crack(Vector3 ground, ElementPalette pal, float size, float life = 1.3f)
        {
            _g.Emit(new Glow { Pos = OnFloor(ground, 0.015f), Size = size, EndSize = size * 1.08f, Life = life, Color = GlowFx.Hdr(pal.Main, 0.8f), EndColor = GlowFx.Hdr(pal.Edge, 0.15f), Shape = GlowShape.Crack, Facing = GlowFacing.Ground, Angle = Random.Range(0f, 360f), Opacity = 0.55f });
        }

        // ================================================================== vết cào thật

        /// <summary>
        /// Vết cào thật: `claws` móng cong song song quét chéo từ trên xuống qua điểm trúng (~0,08 s), mỗi móng là 1 dải hình lưỡi liềm
        /// nhọn 2 đầu (móng giữa dài nhất, 2 móng bên ngắn và trễ 1 chút như ngón thật), thân màu hệ + mép trước trắng nóng;
        /// vết rách 3 móng còn đọng lại trên mục tiêu rồi mờ; tia lửa văng theo hướng cào.
        /// </summary>
        public void ClawSlash(Vector3 at, ElementPalette pal, Color hot, bool leftToRight, float scale, int claws = 3, float lag = 0f)
        {
            CamAxes(out Vector3 camRight, out Vector3 camUp, out Vector3 camFwd);
            Vector3 u = leftToRight ? camRight : -camRight, v = camUp;
            float radius = 0.66f * scale, gap = 0.13f * scale;
            const float mid = 45f, span = 62f;   // cung đi từ trên-trái xuống dưới-phải, qua điểm trúng ở giữa
            Vector3 front = at - camFwd * (0.45f + 0.3f * scale);   // nổi hẳn trước thân mục tiêu (kể cả quái to), không bị thân che mất giữa vết
            Vector3 center = front - (u * Mathf.Cos(mid * Mathf.Deg2Rad) + v * Mathf.Sin(mid * Mathf.Deg2Rad)) * radius;
            for (int k = 0; k < claws; k++)
            {
                float o = k - (claws - 1) * 0.5f, edge = Mathf.Abs(o) / Mathf.Max(0.5f, (claws - 1) * 0.5f);
                float r = radius + o * gap, len = span * (1f - 0.22f * edge), skew = o * 6f, late = 0.012f * Mathf.Abs(o);
                float w = (0.2f - 0.045f * edge) * scale;
                float from = mid + len + skew, to = mid - len + skew * 0.4f;
                _g.Arc(new ArcGlow
                {
                    Center = center, U = u, V = v, Radius = r, From = from, To = to, Width = w,
                    Sweep = 0.08f + lag + late, Life = 0.32f + lag + late, Color = GlowFx.Hdr(pal.Main, 1f), EndColor = GlowFx.Hdr(pal.Edge, 0.45f),
                    Opacity = pal.Body * 0.55f, Grow = 0.05f,
                });
                _g.Arc(new ArcGlow
                {
                    Center = center, U = u, V = v, Radius = r + w * 0.2f, From = from, To = to, Width = w * 0.34f,
                    Sweep = 0.075f + lag + late, Life = 0.24f + lag + late, Color = hot, EndColor = GlowFx.Hdr(pal.Main, 0.8f), Grow = 0.05f,
                });
            }
            // vết rách 3 móng đọng lại trên mục tiêu ngay sau nhát quét, xéo theo chiều cào
            _g.Emit(new Glow
            {
                Pos = front + camFwd * 0.05f, Size = 0.95f * scale, EndSize = 1.05f * scale, Life = 0.5f + lag, FadeIn = 0.2f, Angle = leftToRight ? 40f : -40f,
                Color = GlowFx.Hdr(pal.Main, 0.95f), EndColor = GlowFx.Hdr(pal.Edge, 0.35f), Shape = GlowShape.Claw, Opacity = pal.Body * 0.45f,
            });
            Vector3 tangent = (u * 0.707f - v * 0.707f).normalized;   // tia lửa văng theo hướng quét
            int sparks = Mathf.RoundToInt(8 * scale);
            for (int i = 0; i < sparks; i++)
                _g.Emit(new Glow
                {
                    Pos = front + Jitter(0.12f), Vel = tangent * Random.Range(3.5f, 7f) + Jitter(1.6f) + Vector3.up * 0.6f,
                    Color = hot, EndColor = GlowFx.Hdr(pal.Main, 0.6f), Size = 0.085f, EndSize = 0.02f, Stretch = 2.6f, Life = Random.Range(0.16f, 0.26f),
                    Drag = 5f, Gravity = 4f, Shape = GlowShape.Spark, Facing = GlowFacing.Velocity,
                });
            _g.Flash(front, GlowFx.Hdr(pal.Core, 0.55f), 0.55f * scale, 0.08f);
            _g.Twinkle(front, hot, 0.32f * scale, 0.14f, 260f);
        }

        /// <summary>
        /// Dấu móng khổng lồ cào thẳng xuống từ trên (Thánh Quang Trảo, Thiên Miêu, Vồ Thiết Trảo...): `claws` lưỡi cong rạch
        /// từ trên trời xuống mặt đất ở `ground`, để lại `claws` rãnh cào trên đất.
        /// </summary>
        public void SkyClaw(Vector3 ground, ElementPalette pal, Color hot, float scale, int claws = 3, float delay = 0f)
        {
            After(delay, () =>
            {
                CamAxes(out Vector3 right, out Vector3 up, out Vector3 fwd);
                Vector3 front = ground + up * (0.9f * scale) - fwd * 0.3f;
                bool l2r = Random.value < 0.5f;
                ClawSlash(front, pal, hot, l2r, 2.1f * scale, claws);
                Vector3 g = OnFloor(ground, 0.02f);
                _g.Emit(new Glow { Pos = g, Size = 2.4f * scale, EndSize = 2.6f * scale, Life = 1.4f, FadeIn = 0.06f, Angle = l2r ? 30f : -30f, Color = GlowFx.Hdr(pal.Main, 0.9f), EndColor = GlowFx.Hdr(pal.Edge, 0.2f), Shape = GlowShape.Claw, Facing = GlowFacing.Ground, Opacity = 0.5f });
                _g.Flash(g + Vector3.up * 0.3f, GlowFx.Hdr(pal.Core, 0.8f), 1.6f * scale, 0.14f);
                Shake?.Invoke(0.07f);
            });
        }
    }
}
