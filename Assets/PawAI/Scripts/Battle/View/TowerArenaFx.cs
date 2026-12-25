using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;
using NVec3 = System.Numerics.Vector3;
using NVec4 = System.Numerics.Vector4;
using Random = UnityEngine.Random;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Hạt + tia của sân tháp (GDD G63): tàn lửa từ chậu lửa, bọt dung nham, điện nhảy giữa các cột thu lôi, mảnh văng riêng từng chủ đề
    /// (bào tử, giọt nước, cánh hoa, pha lê, tàn lửa, bùn, tuyết, cát, lửa hồn, tia điện), cột sáng, sét gấp khúc, vết nứt, pháo hoa.
    /// Tất cả đi qua 1 <see cref="GlowFx"/> của trận nên vẫn là 1 lần vẽ.
    /// </summary>
    public sealed partial class TowerArena
    {
        /// <summary>1 loại mảnh văng. Opacity gần 1 = mảnh đặc (lá, bùn, tuyết), 0 = tự sáng.</summary>
        private struct Bit
        {
            public GlowShape Shape;
            public Color Color, End;
            public float Gravity, Drag, Size, Grow, Life, Opacity, Stretch, Spin;
        }

        private static readonly Bit[][] BitsOf =
        {
            new[]   // Rừng Nấm: bào tử sáng, lá
            {
                new Bit { Shape = GlowShape.Dot, Color = new Color(0.5f, 2.4f, 1.6f), End = new Color(0.15f, 0.8f, 0.6f), Gravity = -0.5f, Drag = 2.4f, Size = 0.1f, Grow = 0.4f, Life = 1.2f },
                new Bit { Shape = GlowShape.Feather, Color = new Color(0.14f, 0.34f, 0.13f), End = new Color(0.1f, 0.22f, 0.1f), Gravity = 2.2f, Drag = 2f, Size = 0.24f, Grow = 0.8f, Life = 1.1f, Opacity = 0.95f, Spin = 260f },
            },
            new[]   // Hồ Sương Mù: giọt nước
            {
                new Bit { Shape = GlowShape.Dot, Color = new Color(0.9f, 1.7f, 2f), End = new Color(0.3f, 0.8f, 1.1f), Gravity = 9f, Drag = 0.6f, Size = 0.075f, Grow = 0.5f, Life = 0.75f, Opacity = 0.35f, Stretch = 2.4f },
                new Bit { Shape = GlowShape.Splash, Color = new Color(0.6f, 1.2f, 1.4f), End = new Color(0.3f, 0.7f, 0.9f), Gravity = 6f, Drag = 1.2f, Size = 0.3f, Grow = 1.5f, Life = 0.55f, Opacity = 0.4f },
            },
            new[]   // Đồi Cỏ Gió: cỏ, cánh hoa
            {
                new Bit { Shape = GlowShape.Feather, Color = new Color(0.3f, 0.62f, 0.14f), End = new Color(0.22f, 0.45f, 0.1f), Gravity = 2f, Drag = 2.2f, Size = 0.22f, Grow = 0.8f, Life = 1.2f, Opacity = 0.95f, Spin = 320f },
                new Bit { Shape = GlowShape.Feather, Color = new Color(1.15f, 0.62f, 0.8f), End = new Color(0.9f, 0.5f, 0.65f), Gravity = 1.4f, Drag = 2.6f, Size = 0.17f, Grow = 0.8f, Life = 1.4f, Opacity = 0.95f, Spin = 220f },
            },
            new[]   // Hang Pha Lê: mảnh tím + xanh
            {
                new Bit { Shape = GlowShape.Shard, Color = new Color(2f, 1f, 2.9f), End = new Color(0.8f, 0.3f, 1.4f), Gravity = 6.5f, Drag = 0.9f, Size = 0.19f, Grow = 0.5f, Life = 0.95f, Opacity = 0.3f, Spin = 420f },
                new Bit { Shape = GlowShape.Shard, Color = new Color(0.8f, 2.3f, 2.9f), End = new Color(0.2f, 0.9f, 1.3f), Gravity = 6.5f, Drag = 0.9f, Size = 0.15f, Grow = 0.5f, Life = 0.9f, Opacity = 0.3f, Spin = 420f },
            },
            new[]   // Núi Lửa: tàn lửa, lưỡi lửa
            {
                new Bit { Shape = GlowShape.Spark, Color = new Color(3f, 1.5f, 0.4f), End = new Color(1.4f, 0.25f, 0.05f), Gravity = 5f, Drag = 0.9f, Size = 0.075f, Grow = 0.3f, Life = 0.95f, Stretch = 3.4f },
                new Bit { Shape = GlowShape.Flame, Color = new Color(2.5f, 0.8f, 0.14f), End = new Color(0.6f, 0.08f, 0.02f), Gravity = -1.4f, Drag = 2.6f, Size = 0.28f, Grow = 0.3f, Life = 0.6f, Opacity = 0.3f },
            },
            new[]   // Đầm Lầy Độc: bùn, bong bóng độc
            {
                new Bit { Shape = GlowShape.Dot, Color = new Color(0.1f, 0.13f, 0.04f), End = new Color(0.07f, 0.1f, 0.03f), Gravity = 9.5f, Drag = 0.7f, Size = 0.12f, Grow = 0.6f, Life = 0.8f, Opacity = 0.96f, Stretch = 1.8f },
                new Bit { Shape = GlowShape.Dot, Color = new Color(0.9f, 2f, 0.35f), End = new Color(0.3f, 0.8f, 0.1f), Gravity = -0.7f, Drag = 2.4f, Size = 0.09f, Grow = 0.5f, Life = 1.1f },
            },
            new[]   // Đồng Tuyết: tuyết tung, vụn băng
            {
                new Bit { Shape = GlowShape.Dot, Color = new Color(0.95f, 1.05f, 1.2f), End = new Color(0.75f, 0.88f, 1.05f), Gravity = 4f, Drag = 1.8f, Size = 0.12f, Grow = 0.7f, Life = 0.95f, Opacity = 0.9f },
                new Bit { Shape = GlowShape.Shard, Color = new Color(1.1f, 2f, 2.7f), End = new Color(0.4f, 1f, 1.6f), Gravity = 6f, Drag = 1f, Size = 0.15f, Grow = 0.5f, Life = 0.8f, Opacity = 0.35f, Spin = 380f },
            },
            new[]   // Sa Mạc Cát: cát hắt
            {
                new Bit { Shape = GlowShape.Smoke, Color = new Color(0.82f, 0.56f, 0.28f), End = new Color(0.6f, 0.42f, 0.22f), Gravity = 1.8f, Drag = 2.4f, Size = 0.3f, Grow = 2.2f, Life = 0.75f, Opacity = 0.55f, Spin = 60f },
                new Bit { Shape = GlowShape.Dot, Color = new Color(1.35f, 0.95f, 0.45f), End = new Color(0.8f, 0.55f, 0.28f), Gravity = 7f, Drag = 0.9f, Size = 0.055f, Grow = 0.6f, Life = 0.85f, Opacity = 0.6f, Stretch = 2.6f },
            },
            new[]   // Thành Cổ Bóng Tối: lửa hồn, tro
            {
                new Bit { Shape = GlowShape.Flame, Color = new Color(1.3f, 0.6f, 2.7f), End = new Color(0.3f, 0.08f, 0.9f), Gravity = -2f, Drag = 2.2f, Size = 0.27f, Grow = 0.3f, Life = 0.8f, Opacity = 0.25f },
                new Bit { Shape = GlowShape.Dot, Color = new Color(0.16f, 0.12f, 0.24f), End = new Color(0.1f, 0.08f, 0.16f), Gravity = 2.5f, Drag = 1.6f, Size = 0.09f, Grow = 0.7f, Life = 1f, Opacity = 0.9f },
            },
            new[]   // Đỉnh Tháp Sấm: tia điện, vụn đá
            {
                new Bit { Shape = GlowShape.Bolt, Color = new Color(1.5f, 2.3f, 3.2f), End = new Color(0.5f, 1f, 2.2f), Gravity = 0f, Drag = 3.4f, Size = 0.34f, Grow = 0.7f, Life = 0.28f, Spin = 500f },
                new Bit { Shape = GlowShape.Spark, Color = new Color(2.2f, 2.6f, 3.2f), End = new Color(0.5f, 0.9f, 2f), Gravity = 6f, Drag = 1f, Size = 0.06f, Grow = 0.3f, Life = 0.6f, Stretch = 4f },
            },
            new[]   // Sân 1vs1: đất vụn, cánh đào
            {
                new Bit { Shape = GlowShape.Dot, Color = new Color(0.27f, 0.17f, 0.095f), End = new Color(0.2f, 0.13f, 0.075f), Gravity = 9f, Drag = 0.8f, Size = 0.075f, Grow = 0.6f, Life = 0.8f, Opacity = 0.96f, Stretch = 1.6f },
                new Bit { Shape = GlowShape.Feather, Color = new Color(1.15f, 0.62f, 0.76f), End = new Color(0.95f, 0.55f, 0.68f), Gravity = 1.4f, Drag = 2.6f, Size = 0.16f, Grow = 0.8f, Life = 1.4f, Opacity = 0.95f, Spin = 220f },
            },
        };

        private readonly List<Vector4> _flames = new List<Vector4>();   // xyz = chỗ lửa, w = cỡ
        private readonly List<Vector3> _rods = new List<Vector3>();
        private MoveFx _seq;
        private bool _lava;
        private float _emberAcc, _bubbleAcc, _stormT = 1.6f, _surfaceY;
        private Color _ember = new Color(3f, 1.35f, 0.35f);

        private void BuildFx(TowerArenaScene s)
        {
            _seq = new MoveFx(_g, -1, BattleElement.None) { FloorY = Center.y };
            foreach (NVec4 f in s.Flames) _flames.Add(new Vector4(Center.x + f.X, Center.y + f.Y, Center.z + f.Z, f.W));
            foreach (NVec3 p in s.Sparks) _rods.Add(Center + TowerMats.V(p));
            _surfaceY = Center.y + s.SurfaceY;
            _lava = s.FlowKind == TowerFlowKind.Lava;
            if (_theme == 8) _ember = new Color(1.7f, 0.95f, 3f);
            if (_theme == 0 || _theme == 5) _ember = GlowFx.Hdr(Glow, 1.3f);
        }

        private void TickFx(float dt)
        {
            if (_g == null) return;
            _seq.Tick(dt);
            float few = _low ? 0.5f : 1f;
            if (_flames.Count > 0)   // tàn lửa bay lên từ chậu lửa, đèn; bùng lên khi Flare
                for (int n = MoveFx.Rate(ref _emberAcc, Mathf.Min(8, _flames.Count) * (0.8f + 11f * _flare) * few, dt); n > 0; n--)
                {
                    Vector4 f = _flames[Random.Range(0, _flames.Count)];
                    if (Hidden(f)) continue;
                    _g.Emit(new Glow
                    {
                        Pos = new Vector3(f.x, f.y + 0.1f, f.z) + MoveFx.Jitter(0.12f), Vel = new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0.8f, 1.9f) * (1f + 0.6f * _flare), Random.Range(-0.35f, 0.35f)),
                        Color = _ember, EndColor = GlowFx.Hdr(_ember, 0.25f), Size = 0.06f, EndSize = 0.012f, Life = Random.Range(0.7f, 1.5f), Drag = 0.6f, Gravity = -0.25f,
                    });
                }
            if (_lava)   // bọt dung nham vỡ quanh sân
                for (int n = MoveFx.Rate(ref _bubbleAcc, (2.2f + 6f * _flare) * few, dt); n > 0; n--)
                {
                    Vector3 p = Outside(Random.Range(-1.1f, 1.1f), Random.Range(6.6f, 10f), _surfaceY + 0.06f);
                    _g.Burst(p, new Color(2.8f, 1f, 0.2f), 5, 2.4f, 0.09f, 0.7f, new Color(0.7f, 0.1f, 0.03f), 5f, 0.6f);
                    _g.Flash(p, new Color(2.2f, 0.7f, 0.12f), 0.55f, 0.25f);
                }
            if (_rods.Count > 1 && (_stormT -= dt) <= 0f)   // điện nhảy từ mây xuống cột thu lôi rồi sang cột kế
            {
                _stormT = Random.Range(2.2f, 5f);
                int i = Random.Range(0, _rods.Count);
                Vector3 a = _rods[i], b = _rods[(i + 1) % _rods.Count];
                Bolt(a + new Vector3(Random.Range(-1.5f, 1.5f), 7f, Random.Range(-1.5f, 1.5f)), a, new Color(1.6f, 2.3f, 3.2f), 0.22f, 0.22f);
                Bolt(a, b, new Color(1.1f, 1.8f, 3f), 0.12f, 0.3f);
                Flash(0.45f);
                Sfx.Play(SoundId.Thunder, 0.3f, Random.Range(0.8f, 1.1f));
            }
        }

        /// <summary>1 điểm ngoài sân, lệch `turn` rad so với hướng cổng, cách tâm `r`.</summary>
        private Vector3 Outside(float turn, float r, float y)
        {
            float a = Mathf.Atan2(GateDir.z, GateDir.x) + turn;
            return new Vector3(Center.x + Mathf.Cos(a) * r, y, Center.z + Mathf.Sin(a) * r);
        }

        // ------------------------------------------------------------------ bộ hiệu ứng cho trận

        /// <summary>Làm sau `delay` giây.</summary>
        public void After(float delay, System.Action a) => _seq.After(delay, a);

        /// <summary>Mảnh văng của chủ đề từ `at`: hất lên và theo hướng `dir`.</summary>
        public void Bits(Vector3 at, Vector3 dir, int n, float power = 1f)
        {
            if (_g == null) return;
            if (_low) n = (n + 1) / 2;
            Bit[] kinds = BitsOf[_theme];
            for (int i = 0; i < n; i++)
            {
                Bit b = kinds[i % kinds.Length];
                bool still = b.Gravity < 0f;   // bào tử, lửa: bốc nhẹ chứ không văng xa
                Vector3 v = dir * Random.Range(0.4f, 2.6f) + MoveFx.Jitter(1.7f);
                v.y = Mathf.Abs(v.y) + Random.Range(1.2f, 3.8f);
                float size = b.Size * Random.Range(0.7f, 1.35f);
                _g.Emit(new Glow
                {
                    Pos = at + new Vector3(Random.Range(-0.3f, 0.3f), 0.05f, Random.Range(-0.3f, 0.3f)), Vel = v * (still ? 0.6f * power : power), Color = b.Color, EndColor = b.End, Size = size, EndSize = size * b.Grow,
                    Life = b.Life * Random.Range(0.7f, 1.2f), Gravity = b.Gravity, Drag = b.Drag, Opacity = b.Opacity, Shape = b.Shape, Stretch = b.Stretch > 0f ? b.Stretch : 1f,
                    Facing = b.Stretch > 0f ? GlowFacing.Velocity : GlowFacing.Camera, Angle = Random.Range(0f, 360f), Spin = b.Spin * (Random.value < 0.5f ? -1f : 1f),
                });
            }
        }

        /// <summary>Cột sáng dựng đứng từ mặt sân: tia rộng mờ + lõi mảnh + vòng chân.</summary>
        public void Pillar(Vector3 foot, Color hdr, float height, float life, float width = 0.7f, float delay = 0f)
        {
            if (_g == null) return;
            _seq.After(delay, () =>
            {
                Vector3 top = foot + Vector3.up * height;
                _g.Beam(foot, top, GlowFx.Hdr(hdr, 0.42f), width, life, width * 0.25f);
                _g.Beam(foot, foot + Vector3.up * height * 0.8f, GlowFx.Hdr(hdr, 0.9f), width * 0.26f, life * 0.8f, 0.02f);
                _g.Emit(new Glow { Pos = foot + Vector3.up * 0.04f, Color = hdr, EndColor = GlowFx.Hdr(hdr, 0.4f), Size = width * 1.2f, EndSize = width * 2.8f, Life = life, Shape = GlowShape.Ring, Facing = GlowFacing.Ground });
                for (int i = 0; i < (_low ? 2 : 4); i++)
                    _g.Emit(new Glow { Pos = foot + MoveFx.Jitter(width * 0.4f), Vel = Vector3.up * Random.Range(2f, 5f), Color = hdr, EndColor = GlowFx.Hdr(hdr, 0.4f), Size = 0.08f, EndSize = 0.01f, Life = life, Drag = 0.8f });
            });
        }

        /// <summary>8 cột sáng ở 8 nút của ấn, mọc lần lượt.</summary>
        public void Pillars(Color hdr, float height, float life, float step = 0.05f, int every = 1)
        {
            for (int k = 0; k < 8; k += every) Pillar(Node(k), hdr, height * (k % 2 == 0 ? 1f : 0.72f), life, 0.62f, k * step);
        }

        /// <summary>Sét gấp khúc a → b, loé 2 nhịp.</summary>
        public void Bolt(Vector3 a, Vector3 b, Color hdr, float width, float life)
        {
            if (_g == null) return;
            for (int k = 0; k < 2; k++) _seq.After(k * 0.07f, () => Zigzag(a, b, hdr, width, life));
        }

        private void Zigzag(Vector3 a, Vector3 b, Color hdr, float width, float life)
        {
            float len = (b - a).magnitude;
            int n = Mathf.Clamp(Mathf.RoundToInt(len / 0.8f), 4, 10);
            Vector3 prev = a;
            for (int i = 1; i <= n; i++)
            {
                float t = i / (float)n;
                Vector3 p = Vector3.Lerp(a, b, t) + (i < n ? MoveFx.Jitter(len * 0.075f) : Vector3.zero);
                _g.Beam(prev, p, hdr, width, life, width * 0.2f);
                _g.Beam(prev, p, GlowFx.Hdr(hdr, 0.3f), width * 3.4f, life * 0.8f, width);
                if (i > 1 && i < n && Random.value < 0.35f) _g.Beam(p, p + MoveFx.Jitter(len * 0.16f), GlowFx.Hdr(hdr, 0.6f), width * 0.5f, life * 0.7f, 0f);
                prev = p;
            }
            _g.Flash(b, GlowFx.Hdr(hdr, 0.7f), width * 7f, 0.16f);
        }

        /// <summary>Vết nứt sáng trên mặt sân, nguội dần.</summary>
        public void Crack(Vector3 at, Color hdr, float size, float life = 1.2f)
        {
            if (_g == null) return;
            Vector3 p = new Vector3(at.x, Center.y + 0.035f, at.z);
            _g.Emit(new Glow { Pos = p, Color = new Color(0.03f, 0.02f, 0.03f), Size = size * 1.05f, EndSize = size * 1.1f, Life = life * 1.5f, Shape = GlowShape.Crack, Facing = GlowFacing.Ground, Angle = Random.Range(0f, 360f), Opacity = 0.75f });
            _g.Emit(new Glow { Pos = p, Color = hdr, EndColor = GlowFx.Hdr(hdr, 0.2f), Size = size, EndSize = size * 1.06f, Life = life, Shape = GlowShape.Crack, Facing = GlowFacing.Ground, Angle = Random.Range(0f, 360f), Opacity = 0.2f });
        }

        /// <summary>Vành bụi loang sát đất.</summary>
        public void Dust(Vector3 at, float radius, int n = 12)
        {
            if (_g == null) return;
            Color c = DustOf(_theme);
            for (int i = 0; i < (_low ? n / 2 : n); i++)
            {
                float a = (i + Random.value) / n * 2f * Mathf.PI * (_low ? 2f : 1f);
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                _g.Emit(new Glow
                {
                    Pos = new Vector3(at.x, Center.y + 0.14f, at.z) + d * 0.25f, Vel = d * (radius * Random.Range(1.7f, 2.4f)) + Vector3.up * 0.35f, Color = c, EndColor = GlowFx.Hdr(c, 0.8f), Size = 0.28f, EndSize = 0.85f,
                    Life = Random.Range(0.45f, 0.7f), Drag = 3.6f, Shape = GlowShape.Smoke, Angle = Random.Range(0f, 360f), Spin = Random.Range(-60f, 60f), Opacity = 0.4f, FadeIn = 0.08f,
                });
            }
        }

        private static Color DustOf(int theme)
        {
            switch (theme)
            {
                case 0: return new Color(0.2f, 0.2f, 0.34f);
                case 1: return new Color(0.62f, 0.76f, 0.8f);
                case 3: return new Color(0.42f, 0.3f, 0.62f);
                case 4: return new Color(0.3f, 0.2f, 0.18f);
                case 5: return new Color(0.26f, 0.3f, 0.16f);
                case 6: return new Color(0.86f, 0.94f, 1.05f);
                case 7: return new Color(0.8f, 0.56f, 0.32f);
                case 8: return new Color(0.2f, 0.16f, 0.34f);
                case 9: return new Color(0.34f, 0.4f, 0.54f);
                case DuelCourt.Theme: return new Color(0.5f, 0.37f, 0.24f);
                default: return new Color(0.62f, 0.58f, 0.44f);
            }
        }

        /// <summary>Dòng tia sáng bay theo đường cong từ `from` tới `to` trong `life` giây.</summary>
        public void Stream(Vector3 from, Vector3 to, Color hdr, int n, float life, float delay = 0f)
        {
            if (_g == null) return;
            if (_low) n = (n + 1) / 2;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = from + MoveFx.Jitter(0.45f), mid = Vector3.Lerp(a, to, Random.Range(0.3f, 0.6f)) + Vector3.up * Random.Range(0.8f, 2.6f) + MoveFx.Jitter(1.1f), prev = a;
                _seq.Run(life * Random.Range(0.8f, 1.15f), (r, dt) =>
                {
                    float t = Mathf.Clamp01(r.Age / r.Life);
                    t = t * t * (1.6f - 0.6f * t);
                    Vector3 p = Vector3.Lerp(Vector3.Lerp(a, mid, t), Vector3.Lerp(mid, to, t), t);
                    _g.Draw(new Glow { Pos = p, Size = 0.17f * (1f - 0.5f * t), Color = hdr });
                    _g.Beam(prev, p, GlowFx.Hdr(hdr, 0.55f), 0.075f, 0.24f, 0f);
                    prev = p;
                    return true;
                }, delay + i * 0.035f);
            }
        }

        /// <summary>Pháo hoa quanh cổng (thắng): quả thứ `i`, nổ sau `delay` giây.</summary>
        public void Firework(float delay, int i)
        {
            if (_g == null) return;
            Vector3 side = new Vector3(-GateDir.z, 0f, GateDir.x) * ((i % 2 == 0 ? -1f : 1f) * Random.Range(0.9f, 3.1f));
            Vector3 at = GateAt + side - GateDir * Random.Range(0.6f, 2.4f) + Vector3.up * Random.Range(2.5f, 4.7f);
            Color c = Color.HSVToRGB(Random.value, 0.6f, 1f);
            _seq.After(delay, () => _g.Beam(at - Vector3.up * 2.2f, at, GlowFx.Hdr(c, 0.7f), 0.07f, 0.3f, 0f));
            _seq.After(delay + 0.14f, () =>
            {
                _g.Flash(at, GlowFx.Hdr(c, 1.7f), 1.8f, 0.2f);
                _g.Burst(at, GlowFx.Hdr(c, 2.6f), _low ? 14 : 30, 5f, 0.1f, 1.05f, GlowFx.Hdr(c, 0.7f), 2.2f, 2.5f, true);
                _g.Burst(at, GlowFx.Hdr(Color.white, 2f), 10, 2.6f, 0.14f, 0.9f, GlowFx.Hdr(c, 1.2f), 1.2f, 2f, false, GlowShape.Star);
                Light(new Vector3(at.x, Center.y + 1.6f, at.z), GlowFx.Hdr(c, 1.6f), 5.5f, 0.5f);
                Sfx.Play(SoundId.Firework, 0.35f, Random.Range(0.9f, 1.2f));
            });
        }

        /// <summary>Giấy màu rơi quanh `at` (thắng).</summary>
        public void Confetti(Vector3 at, int n, float radius)
        {
            if (_g == null) return;
            if (_low) n /= 2;
            for (int i = 0; i < n; i++)
            {
                Color c = Color.HSVToRGB(Random.value, 0.55f, 1f);
                _g.Emit(new Glow
                {
                    Pos = at + new Vector3(Random.Range(-radius, radius), Random.Range(-0.3f, 0.9f), Random.Range(-radius, radius)), Vel = new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(-0.4f, 0.9f), Random.Range(-0.7f, 0.7f)),
                    Color = GlowFx.Hdr(c, 1.15f), EndColor = c, Size = Random.Range(0.1f, 0.17f), EndSize = 0.1f, Life = Random.Range(1.6f, 2.8f), Gravity = 1.5f, Drag = 1.7f, Shape = GlowShape.Shard,
                    Angle = Random.Range(0f, 360f), Spin = Random.Range(-420f, 420f), Opacity = 0.9f,
                });
            }
        }
    }
}
