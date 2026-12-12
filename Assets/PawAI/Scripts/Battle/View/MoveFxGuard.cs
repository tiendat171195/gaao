using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Phase 25: khiên đỡ (nút thủ) riêng theo LOÀI × HỆ — mỗi bé 1 kiểu, khớp tên thế thủ trong FormSkills:
    ///  * hình khiên theo loài: lông dựng xù quanh thân (mèo, chó, cáo, thỏ), bờm lớn trên vai + vằn quấn thân (hổ, gấu),
    ///    2 cánh khép trước người (chim), vảy lấp lánh phủ vòm (rắn, rùa), cánh rồng lớn + vảy (rồng);
    ///  * chất liệu theo hệ: lửa = lưỡi lửa bốc từ từng sợi lông / mép cánh, nước = bong bóng + màn sương + gợn sóng,
    ///    sáng = hào quang + vòng phép + chớp gương, thép = mảnh thép ánh kim, bóng = khói tím quấn, thân mờ đi;
    ///  * lúc bật: khiên "bung" ra theo kiểu của loài; lúc đỡ trúng đòn: gợn khiên + hạt hệ văng ra ở chỗ trúng.
    /// Chỉ là hình (luật thủ vẫn ở HuntDefenseDef).
    /// </summary>
    public sealed partial class MoveFx
    {
        private enum GuardCover { Fur, Mane, Wings, Scales, DragonWings }

        private float _guardAge = 99f, _guardHit = 99f;

        private GuardCover Cover
        {
            get
            {
                Species s = SpeciesId >= 0 ? (Species)SpeciesId : Species.Cat;
                switch (s)
                {
                    case Species.Tiger: case Species.Bear: return GuardCover.Mane;
                    case Species.Chicken: case Species.Sparrow: case Species.Eagle: return GuardCover.Wings;
                    case Species.Snake: case Species.Turtle: return GuardCover.Scales;
                    case Species.Dragon: return GuardCover.DragonWings;
                    default: return GuardCover.Fur;
                }
            }
        }

        private ElementPalette GuardPal => Pal;
        private BattleElement _el => Element;

        // ================================================================== bật thủ

        /// <summary>Vừa bấm thủ: khiên bung ra theo loài + hệ. `center` = tâm thân bé.</summary>
        public void GuardBurst(Vector3 center)
        {
            _guardAge = 0f;
            ElementPalette pal = GuardPal;
            CamAxes(out Vector3 right, out Vector3 up, out Vector3 fwd);
            Vector3 c = center - fwd * 0.2f;
            _g.Flash(c, GlowFx.Hdr(pal.Core, 0.6f), 1.1f, 0.14f);
            _g.Emit(new Glow { Pos = c, Size = 0.5f, EndSize = 2.6f, Life = 0.3f, Color = GlowFx.Hdr(pal.Core, 0.9f), EndColor = GlowFx.Hdr(pal.Main, 0.3f), Shape = GlowShape.Shock, Angle = Random.Range(0f, 360f) });
            switch (Cover)
            {
                case GuardCover.Fur:   // lông xù dựng phắt: kim lông bắn tỏa ra rồi co về
                case GuardCover.Mane:
                {
                    int n = Cover == GuardCover.Mane ? 16 : 22;
                    for (int i = 0; i < n; i++)
                    {
                        float a = Mathf.Lerp(-25f, 205f, i / (float)(n - 1)) * Mathf.Deg2Rad;
                        Vector3 d = right * Mathf.Cos(a) + up * Mathf.Sin(a);
                        _g.Emit(new Glow
                        {
                            Pos = c + d * 0.35f, Vel = d * Random.Range(3f, 4.5f), Size = 0.12f, EndSize = 0.03f, Stretch = 3.2f, Life = 0.22f, Drag = 7f,
                            Color = pal.Core, EndColor = GlowFx.Hdr(pal.Main, 0.6f), Shape = GlowShape.Spark, Facing = GlowFacing.Velocity,
                        });
                    }
                    break;
                }
                case GuardCover.Wings:   // 2 cánh vụt khép lại trước người
                case GuardCover.DragonWings:
                {
                    float r = Cover == GuardCover.DragonWings ? 0.95f : 0.72f;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 u = right * side;
                        _g.Arc(new ArcGlow { Center = c, U = u, V = up, Radius = r, From = 150f, To = -40f, Width = 0.34f, Sweep = 0.13f, Life = 0.32f, Color = GlowFx.Hdr(pal.Main, 1f), EndColor = GlowFx.Hdr(pal.Edge, 0.4f), Opacity = pal.Body * 0.5f, Shape = GlowShape.Slash });
                        _g.Arc(new ArcGlow { Center = c, U = u, V = up, Radius = r + 0.06f, From = 150f, To = -40f, Width = 0.1f, Sweep = 0.12f, Life = 0.24f, Color = pal.Core });
                    }
                    for (int i = 0; i < 8; i++)
                        _g.Emit(new Glow
                        {
                            Pos = c + Jitter(0.5f), Vel = Jitter(1.6f) + Vector3.up * 0.4f, Size = 0.2f, EndSize = 0.12f, Life = 0.7f, Drag = 2.5f, Gravity = 0.6f,
                            Color = GlowFx.Hdr(pal.Core, 0.8f), EndColor = GlowFx.Hdr(pal.Main, 0.4f), Shape = GlowShape.Feather, Angle = Random.Range(0f, 360f), Spin = Random.Range(-200f, 200f), Opacity = 0.3f,
                        });
                    break;
                }
                case GuardCover.Scales:   // vảy lật lên lấp lánh từ đuôi tới đầu
                    for (int i = 0; i < 14; i++)
                    {
                        Vector3 d = DomePoint(i, 14, right, up, fwd);
                        _g.Emit(new Glow
                        {
                            Pos = c + d * 0.55f, Vel = d * 1.2f, Size = 0.2f, EndSize = 0.12f, Life = 0.35f, FadeIn = i / 28f,
                            Color = pal.Core, EndColor = GlowFx.Hdr(pal.Main, 0.6f), Shape = GlowShape.Shard, Angle = Random.Range(0f, 360f), Spin = 300f,
                        });
                    }
                    break;
            }
            ElementBurst(c, pal, 1f);
        }

        /// <summary>Hạt của hệ văng ra (bật khiên / đỡ trúng).</summary>
        private void ElementBurst(Vector3 c, ElementPalette pal, float s)
        {
            switch (_el)
            {
                case BattleElement.Fire:
                    for (int i = 0; i < Mathf.RoundToInt(8 * s); i++)
                        _g.Emit(new Glow { Pos = c + Jitter(0.5f * s), Vel = Vector3.up * Random.Range(1.5f, 2.6f) + Jitter(0.6f), Size = 0.42f * s, EndSize = 0.1f, Life = 0.42f, Color = pal.Core, EndColor = GlowFx.Hdr(pal.Edge, 0.4f), Shape = GlowShape.Flame, Angle = Random.Range(-15f, 15f), Opacity = pal.Body });
                    break;
                case BattleElement.Water:
                    _g.Emit(new Glow { Pos = c, Size = 0.6f * s, EndSize = 2.2f * s, Life = 0.4f, Color = pal.Core, EndColor = GlowFx.Hdr(pal.Main, 0.4f), Shape = GlowShape.Splash, Angle = Random.Range(0f, 360f), Opacity = 0.3f });
                    _g.Burst(c, pal.Core, Mathf.RoundToInt(12 * s), 3f, 0.07f, 0.5f, pal.Main, 8f, 0.8f, opacity: 0.35f);
                    break;
                case BattleElement.Light:
                    _g.Emit(new Glow { Pos = c, Size = 1.2f * s, EndSize = 1.8f * s, Life = 0.4f, FadeIn = 0.2f, Color = GlowFx.Hdr(pal.Main, 1f), Shape = GlowShape.Rune, Spin = 200f, Opacity = 0.15f });
                    for (int i = 0; i < 4; i++) _g.Twinkle(c + Jitter(0.6f * s), pal.Core, Random.Range(0.3f, 0.5f) * s, 0.35f);
                    break;
                case BattleElement.Steel:
                    for (int i = 0; i < Mathf.RoundToInt(10 * s); i++)
                        _g.Emit(new Glow { Pos = c + Jitter(0.3f), Vel = Jitter(4f), Size = 0.13f, EndSize = 0.05f, Life = 0.35f, Drag = 3f, Gravity = 6f, Color = pal.Core, EndColor = pal.Edge, Shape = GlowShape.Shard, Spin = Random.Range(-500f, 500f) });
                    _g.Burst(c, pal.Edge, Mathf.RoundToInt(8 * s), 5f, 0.04f, 0.25f, GlowFx.Hdr(pal.Edge, 0.4f), 9f, 0.8f, true);
                    break;
                case BattleElement.Shadow:
                    Smoke(c, pal, Mathf.RoundToInt(7 * s), 0.9f * s);
                    break;
                default:
                    _g.Burst(c, Fur.Core, Mathf.RoundToInt(8 * s), 2.5f, 0.05f, 0.3f, Fur.Main, 3f, 1.5f, true);
                    break;
            }
        }

        /// <summary>Khiên đỡ trúng 1 đòn: gợn sáng trên khiên + hạt hệ.</summary>
        public void GuardImpact(Vector3 center)
        {
            _guardHit = 0f;
            ElementPalette pal = GuardPal;
            CamAxes(out _, out _, out Vector3 fwd);
            Vector3 c = center - fwd * 0.25f;
            _g.Emit(new Glow { Pos = c, Size = 1f, EndSize = 1.9f, Life = 0.22f, Color = GlowFx.Hdr(pal.Core, 0.9f), EndColor = GlowFx.Hdr(pal.Main, 0.3f), Shape = GlowShape.Shock, Angle = Random.Range(0f, 360f) });
            ElementBurst(c, pal, 0.6f);
        }

        // ================================================================== mỗi frame lúc đang thủ

        /// <summary>
        /// Khiên đang bật (k = 0..1 mờ dần lúc sắp hết): hình theo loài, chất theo hệ.
        /// `center` = tâm thân, `feet` = điểm dưới chân, `auraRadius` = tầm vòng lửa đốt (hệ Lửa), `scale` = cỡ thân.
        /// </summary>
        public void DrawGuard(Vector3 center, Vector3 feet, float k, float auraRadius, float dt, float scale = 1f)
        {
            _guardAge += dt;
            _guardHit += dt;
            ElementPalette pal = GuardPal;
            CamAxes(out Vector3 right, out Vector3 up, out Vector3 fwd);
            right *= scale;
            up *= scale;
            Vector3 c = center - fwd * 0.15f;
            feet += Vector3.up * 0.03f;
            float open = Mathf.Clamp01(_guardAge / 0.15f) * k;   // bung ra trong 0,15 s
            float hitPulse = 1f + 0.35f * Mathf.Max(0f, 1f - _guardHit / 0.2f);
            switch (Cover)
            {
                case GuardCover.Fur:
                {
                    const int n = 20;
                    for (int i = 0; i < n; i++)   // lông dựng: vòng kim lông quanh viền thân, phập phồng như thở
                    {
                        float a = Mathf.Lerp(-20f, 200f, i / (float)(n - 1)) * Mathf.Deg2Rad;
                        Vector3 dir = right * Mathf.Cos(a) * 1.15f + up * Mathf.Sin(a) * 0.9f;
                        float len = (0.22f + 0.08f * Mathf.Sin(_clock * 9f + i * 1.7f)) * open * hitPulse;
                        Vector3 root = c + dir * 0.42f;
                        Strand(root, dir.normalized, len, 0.07f, pal, i);
                    }
                    break;
                }
                case GuardCover.Mane:
                {
                    const int n = 14;
                    for (int i = 0; i < n; i++)   // bờm lớn tỏa trên vai/đầu
                    {
                        float a = Mathf.Lerp(20f, 160f, i / (float)(n - 1)) * Mathf.Deg2Rad;
                        Vector3 dir = (right * Mathf.Cos(a) + up * Mathf.Sin(a)).normalized;
                        float len = (0.34f + 0.1f * Mathf.Sin(_clock * 7f + i * 2.1f)) * open * hitPulse;
                        Strand(c + up * 0.12f + dir * 0.38f, dir, len, 0.1f, pal, i);
                    }
                    for (int j = 0; j < 3; j++)   // vằn quấn thân: 3 dải cung ngang chạy vòng
                        _g.DrawArc(new ArcGlow
                        {
                            Center = c + up * ((j - 1) * 0.2f - 0.05f), U = right, V = -fwd, Radius = 0.5f, From = 200f + j * 12f + _clock * 60f, To = 340f + j * 12f + _clock * 60f,
                            Width = 0.09f * open, Color = GlowFx.Hdr(pal.Main, 0.9f * k), Opacity = pal.Body * 0.5f,
                        });
                    break;
                }
                case GuardCover.Wings:
                case GuardCover.DragonWings:
                {
                    bool dragon = Cover == GuardCover.DragonWings;
                    float r = dragon ? 0.9f : 0.68f, beat = 4f * Mathf.Sin(_clock * 6f);
                    for (int side = -1; side <= 1; side += 2)   // 2 cánh khép ôm trước người, mép cánh sáng
                    {
                        Vector3 u = right * side;
                        float from = 150f + beat, to = Mathf.Lerp(150f, -35f, open) + beat;
                        _g.DrawArc(new ArcGlow { Center = c, U = u, V = up, Radius = r, From = from, To = to, Width = (dragon ? 0.4f : 0.3f) * hitPulse, Color = GlowFx.Hdr(pal.Main, 0.95f * k), Opacity = pal.Body * 0.55f });
                        _g.DrawArc(new ArcGlow { Center = c, U = u, V = up, Radius = r + 0.08f, From = from, To = to, Width = 0.09f, Color = GlowFx.Hdr(pal.Core, k) });
                        for (int f = 0; f < (dragon ? 5 : 4); f++)   // lông vũ / gân cánh
                        {
                            float a = Mathf.Lerp(from, to, (f + 0.5f) / (dragon ? 5f : 4f)) * Mathf.Deg2Rad;
                            Vector3 dir = u * Mathf.Cos(a) + up * Mathf.Sin(a);
                            Glyph(c + dir * (r - 0.1f), dir, 0.26f * open, pal, f + side * 7, dragon ? GlowShape.Shard : GlowShape.Feather);
                        }
                    }
                    if (dragon) Scales(c, right, up, fwd, pal, open, 9);
                    break;
                }
                case GuardCover.Scales:
                    Scales(c, right, up, fwd, pal, open * hitPulse, 16);
                    break;
            }
            DrawGuardAura(auraRadius, c, feet, pal, k, dt);
        }

        /// <summary>1 sợi lông / bờm dựng: kim sáng + glyph chất liệu ở ngọn.</summary>
        private void Strand(Vector3 root, Vector3 dir, float len, float width, ElementPalette pal, int i)
        {
            if (len <= 0.01f) return;
            Vector3 tip = root + dir * len;
            _g.Draw(new Glow { Pos = (root + tip) * 0.5f, Axis = tip - root, Size = width, Color = GlowFx.Hdr(_el == BattleElement.Shadow ? pal.Main : pal.Core, 0.85f), Shape = GlowShape.Spark, Facing = GlowFacing.Axis, Opacity = pal.Body * 0.3f });
            if (i % 2 == 0) Glyph(tip, dir, len * 1.3f, pal, i, GlowShape.Dot);
        }

        /// <summary>Vảy lấp lánh phủ vòm quanh thân, chớp lần lượt như sóng chạy.</summary>
        private void Scales(Vector3 c, Vector3 right, Vector3 up, Vector3 fwd, ElementPalette pal, float open, int n)
        {
            for (int i = 0; i < n; i++)
            {
                Vector3 d = DomePoint(i, n, right, up, fwd);
                float wave = 0.55f + 0.45f * Mathf.Sin(_clock * 8f - i * 0.8f);
                Color col = _el == BattleElement.Fire ? GlowFx.Hdr(pal.Main, wave) : GlowFx.Hdr(pal.Core, wave * 0.9f);
                _g.Draw(new Glow { Pos = c + d * 0.6f, Size = 0.24f * open, Color = col, Shape = GlowShape.Shard, Angle = i * 47f, Opacity = pal.Body * 0.5f });
                if (_el == BattleElement.Fire && i % 3 == 0) Glyph(c + d * 0.62f, d, 0.3f * open, pal, i, GlowShape.Dot);   // vảy nứt ra nham thạch
            }
        }

        /// <summary>Điểm rải đều trên nửa vòm (hướng về camera) quanh thân.</summary>
        private static Vector3 fwdOf()
        {
            CamAxes(out _, out _, out Vector3 f);
            return f;
        }

        private static Vector3 DomePoint(int i, int n, Vector3 right, Vector3 up, Vector3 fwd)
        {
            float t = (i + 0.5f) / n, a = i * 2.399963f;   // góc vàng
            float y = Mathf.Lerp(-0.35f, 0.95f, t), r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            return (right * (Mathf.Cos(a) * r * 1.15f) + up * (y * 0.85f) - fwd * (Mathf.Abs(Mathf.Sin(a)) * r * 0.6f)).normalized;
        }

        /// <summary>Chất liệu hệ ở 1 điểm khiên: lưỡi lửa / giọt nước / sao sáng / mảnh thép / khói tím.</summary>
        private void Glyph(Vector3 p, Vector3 dir, float size, ElementPalette pal, int i, GlowShape plain)
        {
            if (size <= 0.01f) return;
            float flick = 0.85f + 0.15f * Mathf.Sin(_clock * 23f + i * 3.1f);
            switch (_el)
            {
                case BattleElement.Fire:
                {
                    float ang = ScreenAngle(dir) - 90f;
                    _g.Draw(new Glow { Pos = p, Size = size * 1.4f * flick, Color = GlowFx.Hdr(pal.Main, 1f), Shape = GlowShape.Flame, Angle = ang * 0.5f, Opacity = pal.Body * 0.7f });
                    break;
                }
                case BattleElement.Water:
                    _g.Draw(new Glow { Pos = p, Size = size * 0.7f, Color = GlowFx.Hdr(pal.Core, 0.9f), Shape = GlowShape.Ring, Opacity = 0.3f });
                    break;
                case BattleElement.Light:
                    _g.Draw(new Glow { Pos = p, Size = size * flick, Color = pal.Core, Shape = GlowShape.Star, Angle = _clock * 90f + i * 20f });
                    break;
                case BattleElement.Steel:
                    _g.Draw(new Glow { Pos = p, Size = size * 0.8f, Color = GlowFx.Hdr(pal.Core, flick), Shape = GlowShape.Shard, Angle = i * 37f, Opacity = 0.35f });
                    break;
                case BattleElement.Shadow:
                    _g.Draw(new Glow { Pos = p, Size = size * 1.6f, Color = GlowFx.Hdr(pal.Main, 0.7f), Shape = GlowShape.Smoke, Angle = _clock * 40f + i * 50f, Opacity = pal.Body * 0.6f });
                    break;
                default:
                    _g.Draw(new Glow { Pos = p, Size = size * 0.6f, Color = GlowFx.Hdr(pal.Core, 0.8f), Shape = plain == GlowShape.Dot ? GlowShape.Dot : plain });
                    break;
            }
        }

        /// <summary>Phần chung của hệ quanh khiên (giữ đúng tầm vòng lửa đốt quái, bong bóng nước, hào quang...).</summary>
        private void DrawGuardAura(float auraRadius, Vector3 c, Vector3 feet, ElementPalette pal, float k, float dt)
        {
            switch (_el)
            {
                case BattleElement.Fire:   // vòng lửa đúng tầm đốt + lưỡi lửa bốc quanh vòng
                    _g.Draw(new Glow { Pos = feet, Size = auraRadius * 2f / 0.74f, Color = GlowFx.Hdr(pal.Main, 0.9f * k), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Angle = _clock * 90f, Opacity = 0.35f * k });
                    for (int n = Rate(ref _accA, 40f, dt); n > 0; n--)
                    {
                        float a = Random.Range(0f, Mathf.PI * 2f);
                        _g.Emit(new Glow
                        {
                            Pos = feet + new Vector3(Mathf.Cos(a), 0.1f, Mathf.Sin(a)) * auraRadius, Vel = Vector3.up * Random.Range(1f, 2f),
                            Color = GlowFx.Hdr(pal.Main, 1.15f), EndColor = GlowFx.Hdr(pal.Edge, 0.4f), Size = 0.45f, EndSize = 0.1f, Life = 0.45f, Gravity = -1f, Shape = GlowShape.Flame, Opacity = pal.Body,
                        });
                    }
                    break;
                case BattleElement.Water:   // bong bóng nước bọc người, ánh sáng lăn trên mặt bóng
                    _g.Draw(new Glow { Pos = c, Size = 1.6f, Color = GlowFx.Hdr(pal.Main, 0.9f * k), Shape = GlowShape.Ring, Opacity = 0.4f * k });
                    _g.Draw(new Glow { Pos = c, Size = 1.45f, Color = GlowFx.Hdr(pal.Edge, 0.25f * k), Opacity = 0.22f * k });
                    _g.Draw(new Glow { Pos = c + new Vector3(-0.32f, 0.34f, -0.1f), Size = 0.3f, Color = GlowFx.Hdr(pal.Core, k), Shape = GlowShape.Star });
                    if (Random.value < dt * 6f) _g.Emit(new Glow { Pos = c + Jitter(0.7f), Vel = Vector3.up * 0.4f, Size = 0.08f, EndSize = 0.14f, Life = 0.7f, Color = pal.Core, Shape = GlowShape.Ring, Opacity = 0.3f });
                    break;
                case BattleElement.Light:   // hào quang + vòng phép xoay sau lưng
                    _g.Draw(new Glow { Pos = c, Size = 1.6f, Color = GlowFx.Hdr(pal.Main, 0.9f * k), Shape = GlowShape.Ring, Opacity = 0.15f });
                    _g.Draw(new Glow { Pos = c + (fwdOf()) * 0.3f, Size = 1.9f, Color = GlowFx.Hdr(pal.Main, 0.7f * k), Shape = GlowShape.Rune, Angle = _clock * 40f, Opacity = 0.12f });
                    break;
                case BattleElement.Steel:
                    _g.Draw(new Glow { Pos = feet, Size = 2f, Color = GlowFx.Hdr(pal.Main, 0.5f * k), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.2f });
                    if (Random.value < dt * 8f) _g.Twinkle(c + Jitter(0.6f), pal.Core, 0.25f, 0.2f);   // ánh kim chạy trên giáp
                    break;
                case BattleElement.Shadow:   // khói tím quấn người khi ẩn mình
                    for (int n = Rate(ref _accA, 30f, dt); n > 0; n--)
                        _g.Emit(new Glow
                        {
                            Pos = c + Jitter(0.45f), Vel = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.3f, 0.9f), Random.Range(-0.4f, 0.4f)),
                            Color = GlowFx.Hdr(pal.Main, 0.6f), EndColor = GlowFx.Hdr(pal.Edge, 0.2f), Size = 0.45f, EndSize = 0.8f, Life = 0.6f, Drag = 1.5f,
                            Shape = GlowShape.Smoke, Angle = Random.Range(0f, 360f), Spin = 40f, Opacity = pal.Body,
                        });
                    break;
            }
        }
    }
}
