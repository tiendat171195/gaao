using PawAI.Core.Unity;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Đánh thường CẬN CHIẾN theo hệ (Dat 13/12: mèo không bắn xa khi đánh thường, tiến hóa thì đòn mang hiệu ứng / cách đánh của hệ):
    ///  * <see cref="ElementClaw"/>: 3 vệt móng đậm màu hệ + hạt riêng của hệ (lửa tàn, giọt nước, sao chữ thập, tia lửa thép + mảnh vỡ, vòng bọt tím);
    ///  * <see cref="DashStart"/> / <see cref="DashTrail"/>: cách áp sát theo hệ (lửa cháy dưới chân, lướt nước, vệt sáng, húc tóe lửa, nhập bóng).
    /// Dùng chung cho Săn quái; FxRender dựng ảnh xem trước từ đúng code này.
    /// </summary>
    public sealed partial class MoveFx
    {
        private float _accDash, _accDash2;

        /// <summary>Lõi nóng của vệt móng: đậm màu hệ (không trắng bệch).</summary>
        public static Color ClawHot(BattleElement e)
        {
            switch (e)
            {
                case BattleElement.Fire: return new Color(3.2f, 1.35f, 0.3f);
                case BattleElement.Water: return new Color(0.55f, 1.9f, 3.3f);
                case BattleElement.Light: return new Color(3.3f, 2.7f, 0.7f);
                case BattleElement.Steel: return new Color(2.3f, 2.7f, 3.3f);
                case BattleElement.Shadow: return new Color(1.8f, 0.45f, 3.2f);
                default: return Fur.Core;
            }
        }

        /// <summary>Nhát cào thường trúng quái: vệt 3 móng màu hệ + hạt của hệ.</summary>
        public void ElementClaw(Vector3 at, bool leftToRight, bool crit)
        {
            ClawSlash(at, Pal, crit ? Gold : ClawHot(Element), leftToRight, crit ? 1.18f : 1f);
            ClawAccent(at, leftToRight, crit ? 1.4f : 1f);
            if (crit) _g.Twinkle(at + Vector3.up * 0.15f, Gold, 0.9f, 0.3f);
        }

        /// <summary>Hạt riêng của hệ rắc quanh vết cào (theo ảnh mẫu cat_swipe_by_element của Dat).</summary>
        public void ClawAccent(Vector3 at, bool leftToRight, float k = 1f)
        {
            CamAxes(out Vector3 right, out Vector3 up, out Vector3 fwd);
            Vector3 front = at - fwd * 0.6f;
            Vector3 sweep = ((leftToRight ? right : -right) * 0.707f - up * 0.707f).normalized;
            ElementPalette pal = Pal;
            int n = Mathf.RoundToInt(10 * k);
            switch (Element)
            {
                case BattleElement.Fire:   // lửa tàn vàng cam bốc lên + 3 lưỡi lửa liếm dọc vết cào
                    for (int i = 0; i < n + 4; i++)
                        _g.Emit(new Glow
                        {
                            Pos = front + Jitter(0.45f) + up * 0.15f, Vel = up * Random.Range(0.8f, 2.2f) + Jitter(0.9f),
                            Color = Random.value < 0.5f ? new Color(3.2f, 2.4f, 0.5f) : new Color(3f, 1.3f, 0.2f), EndColor = GlowFx.Hdr(pal.Edge, 0.5f),
                            Size = Random.Range(0.06f, 0.12f), EndSize = 0.01f, Life = Random.Range(0.45f, 0.8f), Drag = 2f, Gravity = -1.6f,
                        });
                    for (int i = -1; i <= 1; i++)
                        _g.Emit(new Glow
                        {
                            Pos = front + sweep * (i * 0.32f) + right * 0.12f * i, Vel = up * 1.3f, Color = new Color(3f, 1.5f, 0.3f), EndColor = GlowFx.Hdr(pal.Edge, 0.6f),
                            Size = 0.32f * k, EndSize = 0.08f, Life = 0.42f, FadeIn = 0.1f, Gravity = -1f, Shape = GlowShape.Flame, Angle = Random.Range(-10f, 10f), Opacity = pal.Body,
                        });
                    break;
                case BattleElement.Water:   // giọt nước xanh ngọc văng ra rồi rơi + vũng tóe
                    for (int i = 0; i < n + 4; i++)
                    {
                        Vector3 v = sweep * Random.Range(0.5f, 1.5f) + Jitter(1.4f) + Vector3.up * Random.Range(1.5f, 3f);
                        _g.Emit(new Glow
                        {
                            Pos = front + Jitter(0.35f), Vel = v, Color = new Color(0.9f, 2.4f, 3f), EndColor = GlowFx.Hdr(pal.Main, 0.7f),
                            Size = Random.Range(0.06f, 0.09f), EndSize = 0.04f, Stretch = 1.4f, Life = Random.Range(0.45f, 0.7f), Drag = 1f, Gravity = 7f,
                            Shape = GlowShape.Streak, Facing = GlowFacing.Velocity, Opacity = 0.35f,
                        });
                    }
                    for (int i = 0; i < n; i++)   // giọt tròn lơ lửng quanh vết cào
                        _g.Emit(new Glow
                        {
                            Pos = front + right * Random.Range(-0.6f, 0.6f) + up * Random.Range(-0.5f, 0.5f), Vel = Vector3.down * Random.Range(0.2f, 0.8f),
                            Color = new Color(0.8f, 2.5f, 3f), EndColor = GlowFx.Hdr(pal.Main, 0.6f), Size = Random.Range(0.06f, 0.1f) * k, EndSize = 0.04f,
                            Life = Random.Range(0.4f, 0.65f), FadeIn = 0.1f, Gravity = 2f, Opacity = 0.3f,
                        });
                    break;
                case BattleElement.Light:   // sao chữ thập lấp lánh rải khắp vết cào
                    for (int i = 0; i < n - 2; i++)
                        _g.Emit(new Glow
                        {
                            Pos = front + right * Random.Range(-0.55f, 0.55f) + up * Random.Range(-0.45f, 0.5f), Vel = up * 0.25f,
                            Color = new Color(3.4f, 3.1f, 1.6f), EndColor = GlowFx.Hdr(pal.Main, 0.5f), Size = Random.Range(0.14f, 0.24f) * k, EndSize = 0.02f,
                            Life = Random.Range(0.35f, 0.6f), FadeIn = 0.15f, Shape = GlowShape.Star, Angle = 45f, Spin = Random.Range(-60f, 60f),
                        });
                    _g.Flash(front, GlowFx.Hdr(pal.Main, 0.7f), 0.8f * k, 0.1f);
                    break;
                case BattleElement.Steel:   // tia lửa cam tóe như mài thép + mảnh thép vỡ văng
                    for (int i = 0; i < n + 6; i++)
                        _g.Emit(new Glow
                        {
                            Pos = front + Jitter(0.3f), Vel = sweep * Random.Range(2f, 5f) + Jitter(4f) + up * 1f,
                            Color = new Color(3.2f, 1.6f, 0.35f), EndColor = new Color(1.4f, 0.35f, 0.05f), Size = 0.06f, EndSize = 0.015f, Stretch = 3.2f,
                            Life = Random.Range(0.25f, 0.45f), Drag = 2.5f, Gravity = 6f, Shape = GlowShape.Spark, Facing = GlowFacing.Velocity,
                        });
                    for (int i = 0; i < 5; i++)
                        _g.Emit(new Glow
                        {
                            Pos = front + Jitter(0.25f), Vel = Jitter(3f) + up * 2.2f, Color = new Color(2f, 2.3f, 2.8f), EndColor = GlowFx.Hdr(pal.Main, 0.6f),
                            Size = Random.Range(0.09f, 0.15f) * k, EndSize = 0.05f, Life = 0.55f, Gravity = 8f, Drag = 1f, Shape = GlowShape.Shard,
                            Angle = Random.Range(0f, 360f), Spin = Random.Range(-500f, 500f), Opacity = 0.4f,
                        });
                    break;
                case BattleElement.Shadow:   // vòng bọt tím nổi lên + khói đêm
                    for (int i = 0; i < n - 4; i++)
                        _g.Emit(new Glow
                        {
                            Pos = front + right * Random.Range(-0.5f, 0.5f) + up * Random.Range(-0.35f, 0.4f), Vel = up * Random.Range(0.3f, 0.9f) + Jitter(0.4f),
                            Color = new Color(1.6f, 0.35f, 3f), EndColor = GlowFx.Hdr(pal.Main, 0.5f), Size = Random.Range(0.08f, 0.18f) * k, EndSize = 0.2f * k,
                            Life = Random.Range(0.45f, 0.75f), FadeIn = 0.12f, Drag = 1.5f, Shape = GlowShape.Ring,
                        });
                    _g.Burst(front, GlowFx.Hdr(pal.Main, 0.8f), 5, 0.8f, 0.3f, 0.55f, GlowFx.Hdr(pal.Edge, 0.15f), -0.4f, 2.5f, shape: GlowShape.Smoke, opacity: pal.Body);
                    break;
                default:   // bụi lông trắng
                    _g.Burst(front, Fur.Core, n, 2.2f, 0.05f, 0.3f, Fur.Main, 4f, 1.5f);
                    break;
            }
        }

        /// <summary>Lúc bắt đầu áp sát (dash = HuntDash): lửa bùng dưới chân / nước tóe / chớp sáng / bụi + tia lửa / nhập bóng (khói ở chỗ cũ, khói ở chỗ mới).</summary>
        public void DashStart(int dash, Vector3 fromFeet, Vector3 toFeet, Vector3 fwd)
        {
            ElementPalette pal = Pal;
            Vector3 g = OnFloor(fromFeet, 0.05f);
            switch (dash)
            {
                case 1:   // Ember: lửa bùng dưới chân
                    _g.Ring(g, pal.Main, 0.2f, 1f, 0.25f, true);
                    _g.Burst(g + Vector3.up * 0.15f, new Color(3f, 1.6f, 0.3f), 8, 1.5f, 0.09f, 0.4f, GlowFx.Hdr(pal.Edge, 0.5f), -2f, 2f);
                    break;
                case 2:   // Glide: nước tóe hai bên
                    _g.Ring(g, pal.Core, 0.2f, 1.1f, 0.3f, true);
                    _g.Burst(g + Vector3.up * 0.1f, new Color(0.9f, 2.4f, 3f), 10, 2.5f, 0.07f, 0.45f, pal.Main, 8f, 0.8f, opacity: 0.3f);
                    break;
                case 3:   // Streak: chớp sáng nơi xuất phát
                    _g.Flash(g + Vector3.up * 0.35f, GlowFx.Hdr(pal.Core, 0.9f), 1f, 0.1f);
                    _g.Twinkle(g + Vector3.up * 0.35f, pal.Core, 0.6f, 0.2f, 200f);
                    break;
                case 4:   // Charge: đạp đất, bụi + tia lửa
                    _g.Burst(g, Dust, 8, 2.2f, 0.12f, 0.4f, Dust * 0.6f, 6f, 1.5f, opacity: 0.4f);
                    _g.Burst(g + Vector3.up * 0.1f, new Color(3f, 1.5f, 0.3f), 8, 4f, 0.05f, 0.3f, new Color(1.4f, 0.35f, 0.05f), 8f, 1.5f, true);
                    break;
                case 5:   // Blink: tan thành khói ở chỗ cũ, hiện ra từ khói ở chỗ mới
                {
                    Vector3 a = fromFeet + Vector3.up * 0.35f, b = toFeet + Vector3.up * 0.35f;
                    Smoke(a, pal, 7, 0.9f);
                    _g.Ring(a, pal.Core, 0.2f, 1.1f, 0.25f);
                    Smoke(b, pal, 6, 0.8f);
                    _g.Ring(b, GlowFx.Hdr(pal.Edge, 1.2f), 1f, 0.2f, 0.2f);
                    for (int i = 0; i < 2; i++)   // 2 mắt tím đọng lại ở chỗ cũ
                        _g.Emit(new Glow { Pos = a + Vector3.up * 0.15f + Vector3.Cross(Vector3.up, fwd).normalized * (i == 0 ? -0.08f : 0.08f), Color = new Color(2.6f, 0.4f, 1.6f), Size = 0.07f, EndSize = 0.02f, Life = 0.45f, FadeIn = 0.1f });
                    break;
                }
                default:
                    _g.Burst(g, Dust, 5, 1.6f, 0.1f, 0.3f, Dust * 0.6f, 5f, 1.5f, opacity: 0.35f);
                    break;
            }
        }

        /// <summary>Mỗi frame khi đang áp sát: vệt theo hệ sau lưng bé.</summary>
        public void DashTrail(int dash, Vector3 center, Vector3 feet, Vector3 fwd, float dt)
        {
            ElementPalette pal = Pal;
            Vector3 g = OnFloor(feet, 0.05f);
            Vector3 side = Vector3.Cross(Vector3.up, fwd).normalized;
            switch (dash)
            {
                case 1:   // lửa cháy theo bước chân
                    for (int n = Rate(ref _accDash, 70f, dt); n > 0; n--)
                        _g.Emit(new Glow
                        {
                            Pos = g + side * Random.Range(-0.2f, 0.2f) + Vector3.up * 0.1f, Vel = Vector3.up * Random.Range(0.6f, 1.4f) - fwd * 0.4f,
                            Color = new Color(3f, 1.5f, 0.3f), EndColor = GlowFx.Hdr(pal.Edge, 0.5f), Size = Random.Range(0.3f, 0.45f), EndSize = 0.06f,
                            Life = Random.Range(0.35f, 0.55f), Gravity = -1.2f, Shape = GlowShape.Flame, Opacity = pal.Body,
                        });
                    break;
                case 2:   // lướt nước: tia nước tóe 2 bên + gợn dưới chân
                    for (int n = Rate(ref _accDash, 50f, dt); n > 0; n--)
                    {
                        float s = Random.value < 0.5f ? -1f : 1f;
                        _g.Emit(new Glow
                        {
                            Pos = g + side * (0.2f * s), Vel = side * (s * Random.Range(1.2f, 2.2f)) + Vector3.up * Random.Range(1.2f, 2.2f) - fwd * 0.6f,
                            Color = new Color(0.9f, 2.4f, 3f), EndColor = GlowFx.Hdr(pal.Main, 0.6f), Size = 0.08f, EndSize = 0.03f, Stretch = 1.8f,
                            Life = 0.4f, Gravity = 8f, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity, Opacity = 0.3f,
                        });
                    }
                    for (int n = Rate(ref _accDash2, 10f, dt); n > 0; n--) _g.Ring(g, GlowFx.Hdr(pal.Core, 0.8f), 0.2f, 0.8f, 0.35f, true);
                    break;
                case 3:   // vệt sáng + bóng mờ kéo dài sau lưng
                    for (int n = Rate(ref _accDash, 90f, dt); n > 0; n--)
                        _g.Emit(new Glow
                        {
                            Pos = center + Jitter(0.12f), Vel = -fwd * 0.5f, Color = GlowFx.Hdr(pal.Core, 0.9f), EndColor = GlowFx.Hdr(pal.Main, 0.2f),
                            Size = 0.5f, EndSize = 0.08f, Life = 0.28f, Opacity = pal.Body,
                        });
                    for (int n = Rate(ref _accDash2, 14f, dt); n > 0; n--)
                        _g.Emit(new Glow { Pos = center + Jitter(0.35f), Color = new Color(3.4f, 3.1f, 1.6f), Size = 0.24f, EndSize = 0f, Life = 0.4f, Shape = GlowShape.Star, Angle = 45f });
                    break;
                case 4:   // húc: tia lửa cào đất + bụi
                    for (int n = Rate(ref _accDash, 70f, dt); n > 0; n--)
                        _g.Emit(new Glow
                        {
                            Pos = g, Vel = -fwd * Random.Range(1.5f, 3.5f) + side * Random.Range(-1.5f, 1.5f) + Vector3.up * Random.Range(0.8f, 1.8f),
                            Color = new Color(3.2f, 1.6f, 0.35f), EndColor = new Color(1.4f, 0.35f, 0.05f), Size = 0.075f, EndSize = 0.015f, Stretch = 3.2f,
                            Life = 0.35f, Gravity = 7f, Shape = GlowShape.Spark, Facing = GlowFacing.Velocity,
                        });
                    for (int n = Rate(ref _accDash2, 12f, dt); n > 0; n--)
                        _g.Emit(new Glow { Pos = g + Jitter(0.15f), Vel = -fwd * 0.5f + Vector3.up * 0.3f, Color = Dust, Size = 0.35f, EndSize = 0.6f, Life = 0.5f, Shape = GlowShape.Smoke, Opacity = 0.35f });
                    break;
                default:
                    for (int n = Rate(ref _accDash, 14f, dt); n > 0; n--)
                        _g.Emit(new Glow { Pos = g + Jitter(0.1f), Vel = Vector3.up * 0.3f, Color = Dust, Size = 0.18f, EndSize = 0.3f, Life = 0.35f, Shape = GlowShape.Smoke, Opacity = 0.3f });
                    break;
            }
        }
    }
}
