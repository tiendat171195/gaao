using PawAI.Core.Unity;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PawAI.Battle.View
{
    /// <summary>Vùng 1 nhịp chiêu (do chủ đổi từ luật trận sang toạ độ thế giới).</summary>
    public struct MoveZone
    {
        /// <summary>Tâm vùng trên mặt đất.</summary>
        public Vector3 Ground;

        /// <summary>Hướng chiêu (ngang, đơn vị) — vệt thẳng / hình quạt.</summary>
        public Vector3 Dir;

        public float Radius, Length, Width, HalfAngle;

        /// <summary>Nhịp thứ mấy / tổng số nhịp (phun lửa 5 nhịp, 4 thiên thạch...).</summary>
        public int Index, Count;

        /// <summary>Tâm thân / dưới chân / miệng của bên ra chiêu.</summary>
        public Vector3 Caster, CasterFeet, Mouth;

        /// <summary>Bản mạnh (Tuyệt chiêu cấp 2: Hỏa Ngục Cửu Trùng, Hải Nguyệt Đại Triều...).</summary>
        public bool Big;
    }

    /// <summary>
    /// Phase 25: 15 chiêu riêng của MÈO (5 hệ × 2 kỹ năng + 1 tuyệt kỹ), khớp tên / truyện trong FormSkills:
    ///  * Lửa: Vuốt Lửa (3 vuốt lửa lưỡi liềm bay) · Vồ Hỏa Ngục (đất nổ từng cột lửa theo hướng vồ) ·
    ///    Cửu Mạng Hỏa Miêu (sân tối, mèo lửa khổng lồ hiện sau lưng, linh hồn mèo lửa lao xuống cào nổ).
    ///  * Nước: Vuốt Bọt Nước (2 vuốt nước + bọt) · Mèo Lướt Sóng (ngọn sóng cuộn chạy dọc đường lao) ·
    ///    Thủy Nguyệt Triều (trăng nước mọc sau lưng, triều dâng thành vòng sóng bạc đầu).
    ///  * Sáng: Vuốt Sao Băng (2 sao băng vụt dọc tia, cuối tia cào) · Thánh Quang Trảo (vòng phép + cột sáng + vuốt vàng từ trời) ·
    ///    Thiên Miêu Giáng Thế (chòm sao mặt mèo trên trời, mắt sao bắn phán xử).
    ///  * Thép: Trảo Thép (lưỡi móng thép xoay bay) · Vồ Thiết Trảo (4 móng thép khổng lồ cào rạch đất) ·
    ///    Thiết Miêu Bất Hoại (ánh thép quét qua thân, nện đất, gai thép + kim cương).
    ///  * Bóng: Vuốt Bóng Đêm (tan vào khói, mắt đỏ lóe, 1 vuốt tím) · Cửu Ảnh Miêu (3 bóng mèo mắt sáng vồ từ 3 phía) ·
    ///    Đêm Không Trăng (đêm nuốt sân, nhật thực đen, máu bị hút về bé).
    /// Mỗi hàm trả false khi không phải kiểu của mình → chủ vẽ kiểu chung của hệ.
    /// </summary>
    public sealed partial class MoveFx
    {
        private static readonly Color VeilFire = new Color(0.06f, 0.01f, 0f);
        private static readonly Color VeilWater = new Color(0f, 0.02f, 0.06f);
        private static readonly Color VeilLight = new Color(0.02f, 0.02f, 0.05f);
        private static readonly Color VeilSteel = new Color(0.02f, 0.025f, 0.03f);
        private static readonly Color VeilShadow = new Color(0.02f, 0f, 0.04f);
        private static readonly Color EyeRed = new Color(3f, 0.35f, 0.3f);

        private static bool IsCat(MoveStyle s) => s >= MoveStyle.CatFireClaws && s <= MoveStyle.CatShadowMoonless;

        // ================================================================== lúc tung chiêu

        /// <summary>Vừa tung chiêu: mở màn riêng (tuyệt kỹ: tối sân + hình lớn sau lưng). true = đã vẽ.</summary>
        public bool Cast(MoveStyle s, Vector3 center, Vector3 feet, Vector3 aim, bool big)
        {
            if (!IsCat(s)) return false;
            ElementPalette pal = Pal;
            CamAxes(out Vector3 right, out Vector3 up, out Vector3 fwd);
            switch (s)
            {
                case MoveStyle.CatFireClaws:
                case MoveStyle.CatWaterClaws:
                case MoveStyle.CatSteelClaws:   // móng tụ sáng, vung ra
                    _g.Flash(center + right * 0.3f, GlowFx.Hdr(pal.Main, 1f), 1f, 0.14f);
                    for (int i = 0; i < 3; i++) _g.Twinkle(center + right * 0.3f + up * ((i - 1) * 0.14f), ClawHot(Element), 0.42f, 0.2f, 300f);
                    ClawAccent(center + right * 0.3f, true, 0.6f);
                    return true;
                case MoveStyle.CatLightStarClaws:
                    for (int i = 0; i < 10; i++)
                    {
                        Vector3 from = center + Jitter(1.2f);
                        _g.Emit(new Glow { Pos = from, Vel = (center - from) * 3.2f, Size = 0.22f, EndSize = 0.05f, Life = 0.3f, Color = pal.Core, Shape = GlowShape.Star, Spin = 300f });
                    }
                    return true;
                case MoveStyle.CatFirePounce:   // bé dồn sức: lửa bùng dưới chân, đất đỏ rực
                    _g.Emit(new Glow { Pos = OnFloor(feet), Size = 1.4f, EndSize = 2.4f, Life = 0.5f, Color = GlowFx.Hdr(pal.Main, 0.9f), EndColor = GlowFx.Hdr(pal.Edge, 0.3f), Shape = GlowShape.Crack, Facing = GlowFacing.Ground, Angle = Random.Range(0f, 360f), Opacity = 0.5f });
                    ElementBurst(feet + Vector3.up * 0.2f, pal, 1.2f);
                    return true;
                case MoveStyle.CatWaterSurf:
                    _g.Ring(OnFloor(feet, 0.05f), GlowFx.Hdr(pal.Core, 0.9f), 0.3f, 1.4f, 0.35f, true);   // nước tóe vòng quanh chân (thay hình Splash trông như con vi khuẩn)
                    _g.Burst(feet + Vector3.up * 0.15f, new Color(0.8f, 2.4f, 3f), 14, 2.6f, 0.08f, 0.5f, pal.Main, 8f, 0.8f, opacity: 0.35f);
                    return true;
                case MoveStyle.CatLightHolyPounce:
                    _g.Beam(center + up * 3f, center, GlowFx.Hdr(pal.Main, 0.8f), 0.6f, 0.3f);
                    return true;
                case MoveStyle.CatSteelPounce:
                    for (int i = 0; i < 4; i++) _g.Twinkle(center + right * ((i - 1.5f) * 0.15f) + up * 0.2f, pal.Core, 0.35f, 0.25f, 400f);
                    return true;
                case MoveStyle.CatShadowClaw:   // tan vào khói: bóng mèo vỡ thành khói tím, 2 mắt đỏ còn đọng lại
                    Smoke(center, pal, 9, 1.1f);
                    Eyes(center + up * 0.25f - fwd * 0.3f, 0.09f, EyeRed, 0.45f);
                    return true;
                case MoveStyle.CatShadowClones:
                    Smoke(center, pal, 6, 0.9f);
                    return true;
                case MoveStyle.CatFireNineLives: NineLivesIntro(center, feet, big); return true;
                case MoveStyle.CatWaterMoonTide: MoonRise(center, feet, big); return true;
                case MoveStyle.CatLightDescent: ConstellationIntro(center, feet, big); return true;
                case MoveStyle.CatSteelUnbreakable: SteelSheen(center, feet, big); return true;
                case MoveStyle.CatShadowMoonless: MoonlessIntro(center, feet, big); return true;
            }
            return false;
        }

        // ================================================================== đạn bay

        /// <summary>Vẽ đạn của chiêu kiểu `s` (Vuốt Lửa, Vuốt Bọt Nước, Trảo Thép bay). true = đã vẽ.</summary>
        public bool Shot(MoveStyle s, Vector3 at, Vector3 vel, float dt)
        {
            ElementPalette pal = Pal;
            switch (s)
            {
                case MoveStyle.CatFireClaws:   // 3 vuốt lửa hình lưỡi liềm bay sát nhau, lửa liếm theo
                    FlyingClaws(at, vel, 3, pal, 0.72f);
                    for (int n = Rate(ref _accB, 70f, dt); n > 0; n--)
                        _g.Emit(new Glow { Pos = at + Jitter(0.25f), Vel = Vector3.up * Random.Range(0.4f, 1f) - vel * 0.12f, Color = new Color(3f, 1.4f, 0.3f), EndColor = GlowFx.Hdr(pal.Edge, 0.4f), Size = 0.45f, EndSize = 0.08f, Life = 0.3f, Gravity = -1f, Shape = GlowShape.Flame, Angle = Random.Range(-15f, 15f), Opacity = pal.Body });
                    return true;
                case MoveStyle.CatWaterClaws:   // 2 vuốt nước trong veo, bọt nước rơi rớt phía sau
                    FlyingClaws(at, vel, 2, pal, 0.66f);
                    for (int n = Rate(ref _accB, 30f, dt); n > 0; n--)
                        _g.Emit(new Glow { Pos = at + Jitter(0.2f), Vel = -vel * 0.1f + Vector3.up * 0.3f, Size = Random.Range(0.08f, 0.18f), EndSize = 0.2f, Life = 0.5f, Gravity = 1f, Color = new Color(0.8f, 2.4f, 3f), Shape = GlowShape.Ring, Opacity = 0.3f });
                    return true;
                case MoveStyle.CatSteelClaws:   // lưỡi móng thép xoay tít như đĩa cưa, ánh kim chớp
                {
                    CamAxes(out Vector3 right, out Vector3 up, out _);
                    float spin = _clock * 1400f;
                    for (int b = 0; b < 3; b++)
                        _g.DrawArc(new ArcGlow { Center = at, U = right, V = up, Radius = 0.36f, From = spin + b * 120f + 95f, To = spin + b * 120f, Width = 0.2f, Color = GlowFx.Hdr(pal.Core, 1f), Opacity = 0.35f, Shape = GlowShape.Slash });
                    _g.Draw(new Glow { Pos = at, Size = 0.42f, Color = GlowFx.Hdr(pal.Main, 1.2f), Shape = GlowShape.Ring, Opacity = 0.45f });
                    _g.Draw(new Glow { Pos = at, Size = 0.2f, Color = GlowFx.Hdr(pal.Core, 0.8f) });
                    for (int n = Rate(ref _accB, 40f, dt); n > 0; n--)   // lưỡi cưa văng tia lửa cam
                        _g.Emit(new Glow { Pos = at + Jitter(0.3f), Vel = Jitter(3f) - vel * 0.15f, Color = new Color(3.2f, 1.6f, 0.35f), EndColor = new Color(1.4f, 0.35f, 0.05f), Size = 0.05f, EndSize = 0.01f, Stretch = 3f, Life = 0.25f, Gravity = 5f, Shape = GlowShape.Spark, Facing = GlowFacing.Velocity });
                    if (Random.value < dt * 14f) _g.Twinkle(at + Jitter(0.2f), pal.Core, 0.3f, 0.1f, 400f);
                    return true;
                }
                default:
                    return false;
            }
        }

        /// <summary>Đạn của chiêu `s` nổ / trúng ở `at` (bán kính nổ `radius`). true = đã vẽ.</summary>
        public bool ShotBurst(MoveStyle s, Vector3 at, float radius)
        {
            ElementPalette pal = Pal;
            switch (s)
            {
                case MoveStyle.CatFireClaws:   // dấu 3 móng cháy rực + nổ lửa + đất nứt
                {
                    bool l2r = Random.value < 0.5f;
                    ClawSlash(at, pal, ClawHot(Element), l2r, 1.5f);
                    ClawAccent(at, l2r, 1.3f);
                    Explode(at, pal, Mathf.Max(0.8f, radius * 0.6f), true);
                    return true;
                }
                case MoveStyle.CatWaterClaws:   // 2 vuốt nước xé ra + nước tóe
                {
                    bool l2r = Random.value < 0.5f;
                    ClawSlash(at, pal, ClawHot(Element), l2r, 1.4f, 2);
                    ClawAccent(at, l2r, 1.4f);
                    _g.Ring(at, GlowFx.Hdr(pal.Core, 0.9f), 0.4f, radius * 2.2f, 0.3f);
                    _g.Burst(at, new Color(0.8f, 2.4f, 3f), 22, 3.2f, 0.08f, 0.6f, pal.Main, 9f, 0.6f, opacity: 0.35f);
                }
                    return true;
                case MoveStyle.CatSteelClaws:   // lưỡi thép rạch 2 vết + mảnh kim loại văng
                    ClawSlash(at, pal, ClawHot(Element), Random.value < 0.5f, 1.2f, 2);
                    ClawAccent(at, true, 1.1f);
                    for (int i = 0; i < 8; i++)
                        _g.Emit(new Glow { Pos = at + Jitter(0.2f), Vel = Jitter(4.5f), Size = 0.12f, EndSize = 0.05f, Life = 0.35f, Drag = 3f, Gravity = 7f, Color = pal.Core, EndColor = pal.Edge, Shape = GlowShape.Shard, Spin = Random.Range(-500f, 500f) });
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Đòn lướt / cào của chiêu `s` trúng ở `at` (Vuốt Bóng Đêm). true = đã vẽ.</summary>
        public bool Hit(MoveStyle s, Vector3 at, bool crit)
        {
            if (s != MoveStyle.CatShadowClaw) return false;
            ElementPalette pal = Pal;
            CamAxes(out _, out Vector3 up, out Vector3 fwd);
            Eyes(at + up * 0.45f - fwd * 0.6f, 0.08f, EyeRed, 0.3f);   // mắt đỏ lóe ngay trước nhát cào
            ClawSlash(at, pal, crit ? Gold : ClawHot(Element), Random.value < 0.5f, 1.45f, 1);
            ClawAccent(at, true, 1.2f);
            ClawSlash(at, pal, crit ? Gold : EyeRed, Random.value < 0.5f, 1.05f, 2, 0.04f);
            Smoke(at, pal, 6, 1f);
            return true;
        }

        // ================================================================== vùng chờ (mỗi frame)

        /// <summary>Vùng đang chờ nổ của chiêu `s` (q = 0..1 tới lúc nổ). true = đã vẽ.</summary>
        public bool Pending(MoveStyle s, in MoveZone z, float q, float dt)
        {
            ElementPalette pal = Pal;
            CamAxes(out Vector3 right, out Vector3 up, out Vector3 fwd);
            switch (s)
            {
                case MoveStyle.CatFirePounce:   // đất đỏ rực nứt dần theo hướng vồ
                {
                    if (z.Index != 0) return true;
                    float len = z.Radius * Smooth(q * 1.4f);
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector3 d = Quaternion.AngleAxis(i * z.HalfAngle * Mathf.Rad2Deg * 0.6f, Vector3.up) * z.Dir;
                        Vector3 a = OnFloor(z.Ground, 0.03f), b = a + d * len;
                        _g.Draw(new Glow { Pos = (a + b) * 0.5f, Axis = b - a, Size = 0.22f, Color = GlowFx.Hdr(pal.Main, 0.9f), Shape = GlowShape.Streak, Facing = GlowFacing.Axis, Opacity = 0.5f });
                    }
                    for (int n = Rate(ref _accC, 50f, dt); n > 0; n--)
                    {
                        Vector3 p = OnFloor(z.Ground, 0.05f) + Quaternion.AngleAxis(Random.Range(-1f, 1f) * z.HalfAngle * Mathf.Rad2Deg, Vector3.up) * z.Dir * Random.Range(0.2f, Mathf.Max(0.3f, len));
                        _g.Emit(new Glow { Pos = p, Vel = Vector3.up * Random.Range(0.8f, 1.8f), Size = 0.1f, EndSize = 0f, Life = 0.5f, Color = pal.Core, EndColor = pal.Edge, Gravity = -1f });
                    }
                    return true;
                }
                case MoveStyle.CatFireNineLives:   // sân tối; linh hồn mèo lửa lao chéo từ trời xuống
                {
                    HoldVeil(z.Big ? 0.77f : 0.67f, VeilFire);
                    ZoneRingAt(z.Ground, z.Radius, pal, q);
                    Vector3 sky = z.Ground + new Vector3(-2.2f, 6.5f, 2.2f) + right * ((z.Index % 3 - 1) * 1.2f);
                    Vector3 at = Vector3.Lerp(sky, z.Ground + Vector3.up * 0.4f, Mathf.Pow(q, 1.6f));
                    Vector3 vel = (z.Ground - sky).normalized;
                    CatHead(at, 0.55f + 0.25f * q, pal, vel);
                    for (int n = Rate(ref _accC, 90f, dt); n > 0; n--)
                        _g.Emit(new Glow { Pos = at + Jitter(0.25f), Vel = -vel * 2.5f + Jitter(0.6f), Color = pal.Core, EndColor = GlowFx.Hdr(pal.Edge, 0.4f), Size = 0.45f, EndSize = 0.1f, Life = 0.4f, Shape = GlowShape.Flame, Angle = ScreenAngle(-vel) - 90f, Opacity = pal.Body });
                    return true;
                }
                case MoveStyle.CatWaterSurf:   // nước cuộn tụ dưới chân, vệt mờ chỉ đường lướt
                {
                    Vector3 a = OnFloor(z.Ground, 0.03f), b = a + z.Dir * z.Length * q;
                    _g.Draw(new Glow { Pos = (a + b) * 0.5f, Axis = b - a, Size = z.Width, Color = GlowFx.Hdr(pal.Main, 0.4f), Shape = GlowShape.Streak, Facing = GlowFacing.Axis, Opacity = 0.25f });
                    for (int n = Rate(ref _accC, 40f, dt); n > 0; n--)
                    {
                        float ang = Random.Range(0f, Mathf.PI * 2f);
                        Vector3 p = a + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 0.8f;
                        _g.Emit(new Glow { Pos = p, Vel = (a - p) * 2f + Vector3.up * 1.2f, Size = 0.1f, EndSize = 0.04f, Life = 0.4f, Gravity = 3f, Color = pal.Core, EndColor = pal.Main, Opacity = 0.35f });
                    }
                    return true;
                }
                case MoveStyle.CatWaterMoonTide:   // trăng nước sáng sau lưng, triều dâng thành vòng sóng bạc đầu
                {
                    HoldVeil(z.Big ? 0.72f : 0.62f, VeilWater);
                    Moon(z.Caster + Vector3.up * (2.7f + 0.3f * Smooth(q)) - fwd * 0.4f, 0.8f, pal, 1f);
                    float r = z.Radius * Smooth(q);
                    int crests = z.Big ? 14 : 10;
                    for (int i = 0; i < crests; i++)
                    {
                        float ang = i / (float)crests * Mathf.PI * 2f + _clock * 0.6f;
                        Vector3 outward = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                        Crest(OnFloor(z.CasterFeet) + outward * r, outward, 0.55f + 0.25f * q, pal);
                    }
                    _g.Draw(new Glow { Pos = OnFloor(z.CasterFeet, 0.03f), Size = r * 2f / 0.74f, Color = GlowFx.Hdr(pal.Main, 0.6f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.2f });
                    return true;
                }
                case MoveStyle.CatLightStarClaws:   // sao tụ ở móng
                    if (Random.value < dt * 30f) _g.Twinkle(z.Mouth + Jitter(0.3f), pal.Core, 0.25f, 0.15f, 300f);
                    _g.Draw(new Glow { Pos = z.Mouth, Size = 0.2f + 0.3f * q, Color = pal.Core, Shape = GlowShape.Star, Angle = _clock * 400f });
                    return true;
                case MoveStyle.CatLightHolyPounce:   // vòng phép vàng xoay dưới quái, hạt sáng bay lên, cột sáng mảnh hình thành
                {
                    Vector3 g = OnFloor(z.Ground, 0.03f);
                    _g.Draw(new Glow { Pos = g, Size = z.Radius * 2.6f, Color = GlowFx.Hdr(pal.Main, 0.9f), Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Angle = _clock * 80f, Opacity = 0.2f * q + 0.05f });
                    if (Random.value < dt * 25f) _g.Emit(new Glow { Pos = g + Jitter(z.Radius), Vel = Vector3.up * 2f, Size = 0.18f, EndSize = 0f, Life = 0.5f, Color = pal.Core, Shape = GlowShape.Star, Spin = 200f });
                    if (q > 0.55f) _g.Draw(new Glow { Pos = g + Vector3.up * 3f, Axis = Vector3.up * 6f, Size = 0.15f * (q - 0.55f) / 0.45f, Color = pal.Core, Shape = GlowShape.Streak, Facing = GlowFacing.Axis });
                    return true;
                }
                case MoveStyle.CatLightDescent:   // chòm sao mèo trên trời; tia mắt nhắm xuống từng quái
                {
                    HoldVeil(z.Big ? 0.67f : 0.57f, VeilLight);
                    Vector3 eye = SkyCat(z.CasterFeet, 1f, z.Big);
                    Vector3 g = OnFloor(z.Ground, 0.03f);
                    ZoneRingAt(z.Ground, z.Radius, pal, q);
                    _g.Draw(new Glow { Pos = (eye + g) * 0.5f, Axis = g - eye, Size = 0.05f + 0.1f * q, Color = GlowFx.Hdr(pal.Core, 0.5f + q), Shape = GlowShape.Streak, Facing = GlowFacing.Axis, Opacity = 0.2f });
                    return true;
                }
                case MoveStyle.CatSteelPounce:   // 4 lưỡi móng thép khổng lồ giơ cao trên quái, rung rung chờ cào
                {
                    ZoneRingAt(z.Ground, z.Radius, pal, q);
                    float lift = 1.6f + 0.9f * Smooth(q), jitter = 0.03f * Mathf.Sin(_clock * 60f) * q;
                    Vector3 c = z.Ground + up * lift - fwd * 0.3f + right * jitter;
                    for (int k = 0; k < 4; k++)
                    {
                        float o = k - 1.5f;
                        _g.DrawArc(new ArcGlow { Center = c + right * (o * 0.34f) + up * 0.9f, U = right, V = up, Radius = 0.9f, From = 205f - o * 4f, To = 255f - o * 4f, Width = 0.22f, Color = GlowFx.Hdr(pal.Core, 0.95f), Opacity = 0.35f, Shape = GlowShape.Slash });
                    }
                    if (Random.value < dt * 10f) _g.Twinkle(c + Jitter(0.5f), pal.Core, 0.3f, 0.12f, 400f);
                    return true;
                }
                case MoveStyle.CatSteelUnbreakable:   // thân bé ánh thép, vòng thép loang
                {
                    HoldVeil(z.Big ? 0.62f : 0.52f, VeilSteel);
                    float r = z.Radius * Smooth(q);
                    _g.Draw(new Glow { Pos = OnFloor(z.CasterFeet, 0.03f), Size = r * 2f / 0.74f, Color = GlowFx.Hdr(pal.Main, 0.6f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.2f });
                    _g.Draw(new Glow { Pos = z.Caster, Size = 1.7f, Color = GlowFx.Hdr(pal.Core, 0.5f + 0.5f * q), Shape = GlowShape.Ring, Opacity = 0.3f, Angle = _clock * 50f });
                    if (Random.value < dt * 18f) _g.Twinkle(z.Caster + Jitter(0.5f), z.Big ? new Color(2.6f, 2.9f, 3.2f) : pal.Core, 0.3f, 0.2f, 300f);
                    return true;
                }
                case MoveStyle.CatShadowClones:   // bóng mèo bằng khói tụ ở 1 phía quanh quái, 2 mắt tím sáng dần
                {
                    Vector3 at = CloneSpot(z);
                    float k = Smooth(q * 1.3f);
                    _g.Draw(new Glow { Pos = at, Size = 0.95f * k, Color = GlowFx.Hdr(pal.Edge, 0.35f), Shape = GlowShape.Smoke, Angle = _clock * 40f + z.Index * 90f, Opacity = 0.75f });
                    _g.Draw(new Glow { Pos = at + up * 0.38f * k + right * 0.16f, Size = 0.22f * k, Color = GlowFx.Hdr(pal.Main, 0.8f), Shape = GlowShape.Shard, Angle = 20f, Opacity = 0.6f });
                    _g.Draw(new Glow { Pos = at + up * 0.38f * k - right * 0.16f, Size = 0.22f * k, Color = GlowFx.Hdr(pal.Main, 0.8f), Shape = GlowShape.Shard, Angle = -20f, Opacity = 0.6f });
                    Eyes(at + up * 0.12f - fwd * 0.1f, 0.07f * k + 0.01f, pal.Core, 0f);
                    return true;
                }
                case MoveStyle.CatShadowMoonless:   // đêm nuốt sân, nhật thực đen trên vùng hút, máu xoáy vào tâm
                {
                    HoldVeil(z.Big ? 0.88f : 0.82f, VeilShadow);
                    Vector3 at = z.Ground + Vector3.up * 1.3f;
                    Eclipse(at, z.Radius * 0.9f * (0.4f + 0.6f * Smooth(q)), pal);
                    for (int n = Rate(ref _accC, 40f, dt); n > 0; n--)
                    {
                        float ang = Random.Range(0f, Mathf.PI * 2f), rr = z.Length > 0f ? z.Length : z.Radius * 2f;
                        Vector3 p = at + new Vector3(Mathf.Cos(ang), Random.Range(-0.4f, 0.2f), Mathf.Sin(ang)) * rr;
                        Vector3 sw = Vector3.Cross(Vector3.up, at - p).normalized;
                        _g.Emit(new Glow { Pos = p, Vel = (at - p) * 1.6f + sw * 2f, Size = 0.12f, EndSize = 0.03f, Stretch = 2f, Life = 0.6f, Color = i0(pal), EndColor = pal.Main, Shape = GlowShape.Spark, Facing = GlowFacing.Velocity });
                    }
                    return true;
                }
                default:
                    return false;
            }
        }

        private static Color i0(ElementPalette pal) => Random.value < 0.35f ? EyeRed : pal.Core;

        // ================================================================== nổ

        /// <summary>Nhịp chiêu `s` vừa rơi / nổ. true = đã vẽ (chủ vẫn lo tiếng + đồ vật như gai thép).</summary>
        public bool Resolve(MoveStyle s, MoveZone z)
        {
            ElementPalette pal = Pal;
            CamAxes(out Vector3 right, out Vector3 up, out Vector3 fwd);
            switch (s)
            {
                case MoveStyle.CatFirePounce:   // đất nổ thành cột lửa, từng nhịp xa dần theo hướng vồ
                {
                    int count = Mathf.Max(1, z.Count);
                    float t = (z.Index + 1f) / count;
                    float side = Random.Range(-0.6f, 0.6f) * z.HalfAngle * Mathf.Rad2Deg * t;
                    Vector3 p = OnFloor(z.Ground) + Quaternion.AngleAxis(side, Vector3.up) * z.Dir * (z.Radius * Mathf.Lerp(0.25f, 0.95f, t));
                    Geyser(p, pal, 1f + 0.2f * t);
                    return true;
                }
                case MoveStyle.CatFireNineLives:   // linh hồn mèo lửa đâm xuống: nổ lớn + dấu 3 móng cháy + vòng lửa
                    Explode(z.Ground + Vector3.up * 0.35f, pal, z.Big ? 1.6f : 1.35f, true);
                    ClawSlash(z.Ground + Vector3.up * 0.5f, pal, ClawHot(Element), Random.value < 0.5f, 1.7f);
                    Geyser(OnFloor(z.Ground), pal, 0.8f);
                    if (z.Big) After(0.12f, () => _g.Ring(OnFloor(z.Ground, 0.04f), GlowFx.Hdr(pal.Main, 1f), 0.4f, z.Radius * 3.2f, 0.5f, true));
                    Shake?.Invoke(0.1f);
                    return true;
                case MoveStyle.CatWaterSurf:   // ngọn sóng cuộn chạy dọc đường lướt
                    SurfWave(z, pal);
                    return true;
                case MoveStyle.CatWaterMoonTide:   // triều vỡ: vòng sóng lớn + nước tung khắp sân
                {
                    Vector3 c = OnFloor(z.CasterFeet, 0.03f);
                    _g.Ring(c, pal.Core, 1f, z.Radius * 2.5f, 0.55f, true);
                    _g.Emit(new Glow { Pos = c, Size = z.Radius, EndSize = z.Radius * 3f, Life = 0.6f, Color = pal.Core, EndColor = GlowFx.Hdr(pal.Main, 0.3f), Shape = GlowShape.Splash, Facing = GlowFacing.Ground, Angle = Random.Range(0f, 360f), Opacity = 0.35f });
                    for (int i = 0; i < 16; i++)
                    {
                        float ang = i / 16f * Mathf.PI * 2f;
                        Vector3 o = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                        _g.Emit(new Glow { Pos = c + o * z.Radius * 0.9f + Vector3.up * 0.3f, Vel = o * 2f + Vector3.up * Random.Range(3f, 5f), Size = 0.6f, EndSize = 1.4f, Life = 0.6f, Gravity = 8f, Color = pal.Core, EndColor = GlowFx.Hdr(pal.Main, 0.4f), Shape = GlowShape.Splash, Angle = Random.Range(0f, 360f), Opacity = 0.3f });
                    }
                    if (z.Big) After(0.25f, () => _g.Ring(c, pal.Main, 0.8f, z.Radius * 3.2f, 0.6f, true));
                    Shake?.Invoke(0.1f);
                    return true;
                }
                case MoveStyle.CatLightStarClaws:   // 2 sao băng vụt dọc tia, cuối tia 2 vuốt sáng
                    StarRunners(z, pal);
                    return true;
                case MoveStyle.CatLightHolyPounce:   // cột sáng giáng + vuốt vàng từ trời rạch xuống
                {
                    Vector3 g = OnFloor(z.Ground);
                    _g.Beam(g + Vector3.up * 6f, g, GlowFx.Hdr(pal.Main, 0.9f), z.Radius * 1.4f, 0.35f);
                    _g.Beam(g + Vector3.up * 6f, g, pal.Core, z.Radius * 0.5f, 0.28f);
                    SkyClaw(z.Ground, pal, pal.Core, 1f, 3, 0.05f);
                    for (int i = 0; i < 6; i++) _g.Twinkle(g + Vector3.up * 0.5f + Jitter(z.Radius), pal.Core, Random.Range(0.3f, 0.6f), 0.45f);
                    _g.Ring(OnFloor(z.Ground, 0.04f), pal.Main, 0.3f, z.Radius * 2.6f, 0.4f, true);
                    return true;
                }
                case MoveStyle.CatLightDescent:   // mắt sao bắn phán xử: tia từ trời + vuốt vàng khổng lồ + nổ sáng
                {
                    Vector3 g = OnFloor(z.Ground), eye = SkyCat(z.CasterFeet, 1f, z.Big);
                    _g.Beam(eye, g + Vector3.up * 0.3f, pal.Core, 0.18f, 0.3f);
                    _g.Beam(g + Vector3.up * 7f, g, GlowFx.Hdr(pal.Main, 0.9f), z.Radius * 1.6f, 0.4f);
                    _g.Beam(g + Vector3.up * 7f, g, pal.Core, z.Radius * 0.6f, 0.32f);
                    SkyClaw(z.Ground, pal, Gold, z.Big ? 1.35f : 1.15f, 3, 0.06f);
                    Explode(g + Vector3.up * 0.3f, pal, 1.1f, true);
                    Shake?.Invoke(0.09f);
                    return true;
                }
                case MoveStyle.CatSteelPounce:   // 4 móng thép cào thẳng xuống, đất bị rạch 4 rãnh, mảnh thép văng
                {
                    SkyClaw(z.Ground, pal, pal.Core, 1.1f, 4);
                    Vector3 g = OnFloor(z.Ground, 0.025f);
                    _g.Emit(new Glow { Pos = g, Size = z.Radius * 2.6f, EndSize = z.Radius * 2.8f, Life = 1.6f, Color = GlowFx.Hdr(pal.Main, 0.9f), EndColor = GlowFx.Hdr(pal.Edge, 0.15f), Shape = GlowShape.Claw, Facing = GlowFacing.Ground, Angle = ScreenAngle(right) + 15f, Opacity = 0.55f });
                    _g.Burst(g + Vector3.up * 0.2f, pal.Edge, 18, 6f, 0.05f, 0.45f, GlowFx.Hdr(pal.Edge, 0.4f), 9f, 0.8f, true);
                    for (int i = 0; i < 10; i++)
                        _g.Emit(new Glow { Pos = g + Jitter(0.4f) + Vector3.up * 0.2f, Vel = Jitter(5f) + Vector3.up * 3f, Size = 0.14f, EndSize = 0.06f, Life = 0.5f, Drag = 2f, Gravity = 9f, Color = pal.Core, EndColor = pal.Edge, Shape = GlowShape.Shard, Spin = Random.Range(-600f, 600f) });
                    Crack(g, pal, z.Radius * 2.2f);
                    Shake?.Invoke(0.09f);
                    return true;
                }
                case MoveStyle.CatSteelUnbreakable:   // nện đất: xung kích thép + nứt + (bản Kim Cương) kim cương lấp lánh
                {
                    Vector3 c = OnFloor(z.CasterFeet, 0.03f);
                    Explode(c + Vector3.up * 0.2f, pal, 1.3f, true, 7f);
                    _g.Emit(new Glow { Pos = c, Size = 1f, EndSize = z.Radius * 2.8f, Life = 0.4f, Color = GlowFx.Hdr(pal.Core, 0.9f), EndColor = GlowFx.Hdr(pal.Main, 0.3f), Shape = GlowShape.Shock, Facing = GlowFacing.Ground, Angle = Random.Range(0f, 360f) });
                    if (z.Big)
                        for (int i = 0; i < 14; i++)
                            _g.Emit(new Glow { Pos = z.Caster + Jitter(z.Radius * 0.6f) + Vector3.up * 0.4f, Vel = Vector3.up * 0.8f, Size = 0.35f, EndSize = 0.1f, Life = 0.8f, FadeIn = 0.2f, Color = new Color(2.6f, 2.9f, 3.2f), Shape = GlowShape.Shard, Spin = 200f });
                    Shake?.Invoke(0.12f);
                    return true;
                }
                case MoveStyle.CatShadowClones:   // bóng mèo vồ từ phía của mình vào quái + 1 nhát cào
                {
                    Vector3 from = CloneSpot(z), to = z.Ground + Vector3.up * 0.55f;
                    _g.Beam(from, to, GlowFx.Hdr(pal.Main, 0.9f), 0.3f, 0.2f, 0f, GlowFx.Hdr(pal.Edge, 0.3f));
                    Smoke(from, pal, 4, 0.8f);
                    ClawSlash(to, pal, z.Index % 2 == 0 ? pal.Core : EyeRed, Vector3.Dot(to - from, right) > 0f, 1.2f);
                    return true;
                }
                case MoveStyle.CatShadowMoonless:   // nhật thực nổ tung; dòng máu đỏ tím chảy ngược về bé
                {
                    Vector3 at = z.Ground + Vector3.up * 1.3f;
                    _g.Flash(at, pal.Core, 2f, 0.16f);
                    _g.Emit(new Glow { Pos = at, Size = 0.6f, EndSize = z.Radius * 3.2f, Life = 0.4f, Color = GlowFx.Hdr(pal.Core, 0.9f), EndColor = GlowFx.Hdr(pal.Main, 0.3f), Shape = GlowShape.Shock, Angle = Random.Range(0f, 360f) });
                    _g.Ring(OnFloor(z.Ground, 0.04f), pal.Main, 0.3f, z.Radius * 3f, 0.5f, true);
                    Smoke(at, pal, 12, 1.4f);
                    Drain(at, z.Caster, pal, z.Big ? 9 : 6);
                    Shake?.Invoke(0.12f);
                    return true;
                }
                default:
                    return false;
            }
        }

        // ================================================================== mở màn tuyệt kỹ

        /// <summary>Cửu Mạng Hỏa Miêu: sân tối, lửa dồn về bé, vòng phép lửa lớn, mèo lửa khổng lồ hiện sau lưng rồi tan thành 9 linh hồn.</summary>
        private void NineLivesIntro(Vector3 center, Vector3 feet, bool big)
        {
            ElementPalette pal = Pal;
            UltRunes(feet, pal, big);
            Converge(center, pal, GlowShape.Flame, 24);
            Run(1.1f, (r, dt) =>
            {
                HoldVeil(big ? 0.77f : 0.67f, VeilFire);
                CamAxes(out Vector3 right, out Vector3 up, out Vector3 fwd);
                float a = Smooth(r.Age / 0.35f) * (1f - Smooth((r.Age - 0.8f) / 0.3f));
                Vector3 head = center + Vector3.up * 2.3f - fwd * 0.5f;   // cao trên đầu bé, nghiêng về phía camera: không bị quái che
                CatHead(head, 1.6f * a, pal, -up);
                for (int n = Rate(ref r.Acc, 70f, dt); n > 0; n--)
                    _g.Emit(new Glow { Pos = head + Jitter(0.8f * a), Vel = up * Random.Range(1f, 2.4f), Size = 0.6f, EndSize = 0.12f, Life = 0.45f, Color = pal.Core, EndColor = GlowFx.Hdr(pal.Edge, 0.4f), Shape = GlowShape.Flame, Opacity = pal.Body });
                return true;
            });
            After(0.95f, () =>   // mèo lửa vỡ thành 9 linh hồn lửa bay vút lên trời
            {
                CamAxes(out _, out Vector3 up, out Vector3 fwd);
                Vector3 head = center + Vector3.up * 2.3f - fwd * 0.5f;   // cao trên đầu bé, nghiêng về phía camera: không bị quái che
                for (int i = 0; i < 9; i++)
                {
                    Vector3 d = (Quaternion.AngleAxis(i * 40f, Vector3.up) * Vector3.forward * 0.6f + Vector3.up).normalized;
                    _g.Emit(new Glow { Pos = head, Vel = d * 7f, Size = 0.5f, EndSize = 0.2f, Life = 0.5f, Color = pal.Core, EndColor = pal.Main, Shape = GlowShape.Flame });
                }
                _g.Flash(head, pal.Core, 2.4f, 0.16f);
            });
            Shake?.Invoke(0.06f);
        }

        /// <summary>Thủy Nguyệt Triều: sân chìm xanh thẳm, trăng nước mọc sau lưng bé, ánh trăng rọi xuống mặt nước.</summary>
        private void MoonRise(Vector3 center, Vector3 feet, bool big)
        {
            ElementPalette pal = Pal;
            UltRunes(feet, pal, big);
            Run(1.4f, (r, dt) =>
            {
                HoldVeil(big ? 0.72f : 0.62f, VeilWater);
                CamAxes(out _, out Vector3 up, out Vector3 fwd);
                float a = Smooth(r.Age / 0.5f);
                Vector3 m = center + Vector3.up * (1.8f + 0.9f * a) - fwd * 0.4f;   // trăng mọc trên đầu bé, phía camera: không bị quái che
                Moon(m, 0.8f * a, pal, a);
                _g.Draw(new Glow { Pos = (m + OnFloor(feet)) * 0.5f, Axis = OnFloor(feet) - m, Size = 0.9f * a, Color = GlowFx.Hdr(pal.Core, 0.35f), Shape = GlowShape.Streak, Facing = GlowFacing.Axis, Opacity = 0.1f });
                if (Random.value < dt * 30f) _g.Emit(new Glow { Pos = OnFloor(feet) + Jitter(1.5f), Vel = Vector3.up * 1.5f, Size = 0.12f, EndSize = 0.2f, Life = 0.7f, Color = pal.Core, Shape = GlowShape.Ring, Opacity = 0.3f });
                return true;
            });
        }

        /// <summary>Thiên Miêu Giáng Thế: sân tối, vòng phép trời mở ra, chòm sao mặt mèo hiện dần trên đầu.</summary>
        private void ConstellationIntro(Vector3 center, Vector3 feet, bool big)
        {
            ElementPalette pal = Pal;
            UltRunes(feet, pal, big);
            Converge(center, pal, GlowShape.Star, 20);
            Run(1.6f, (r, dt) =>
            {
                HoldVeil(big ? 0.67f : 0.57f, VeilLight);
                float a = Smooth(r.Age / 0.6f);
                SkyCat(feet, a, big);
                return true;
            });
            _g.Beam(center, center + Vector3.up * 8f, pal.Core, 0.4f, 0.5f, 0.1f);
        }

        /// <summary>Thiết Miêu Bất Hoại: sân xám, dải ánh thép quét từ chân lên đầu bé, thân hóa thép (bản Kim Cương: lấp lánh kim cương).</summary>
        private void SteelSheen(Vector3 center, Vector3 feet, bool big)
        {
            ElementPalette pal = Pal;
            UltRunes(feet, pal, big);
            Run(0.9f, (r, dt) =>
            {
                HoldVeil(big ? 0.62f : 0.52f, VeilSteel);
                CamAxes(out Vector3 right, out Vector3 up, out Vector3 fwd);
                float t = r.T, h = Mathf.Lerp(-0.45f, 0.55f, t);
                _g.DrawArc(new ArcGlow { Center = center + up * h, U = right, V = -fwd, Radius = 0.55f * Mathf.Sqrt(Mathf.Max(0.1f, 1f - h * h)), From = 190f, To = 350f, Width = 0.16f, Color = GlowFx.Hdr(big ? new Color(2.6f, 2.9f, 3.2f) : pal.Core, 1f), Opacity = 0.2f, Shape = GlowShape.Slash });
                if (Random.value < dt * 30f) _g.Twinkle(center + up * h + Jitter(0.4f), pal.Core, 0.35f, 0.15f, 400f);
                return true;
            });
        }

        /// <summary>Đêm Không Trăng: ánh sáng bị nuốt — sân tối đen, khói tím trào từ chân bé, 2 mắt đỏ lớn mở ra trên trời.</summary>
        private void MoonlessIntro(Vector3 center, Vector3 feet, bool big)
        {
            ElementPalette pal = Pal;
            UltRunes(feet, pal, big);
            Smoke(center, pal, 14, 1.4f);
            Run(1.3f, (r, dt) =>
            {
                HoldVeil(big ? 0.88f : 0.82f, VeilShadow);
                CamAxes(out Vector3 right, out Vector3 up, out Vector3 fwd);
                float a = Smooth(r.Age / 0.4f) * (1f - Smooth((r.Age - 1f) / 0.3f));
                Vector3 sky = center + up * 2.2f + fwd * 1.2f;
                Eyes(sky, 0.28f * a, EyeRed, 0f, 1.1f);
                for (int n = Rate(ref r.Acc, 35f, dt); n > 0; n--)
                    _g.Emit(new Glow { Pos = OnFloor(feet, 0.1f) + Jitter(1.2f), Vel = Vector3.up * Random.Range(0.5f, 1.2f), Size = 0.6f, EndSize = 1.4f, Life = 0.9f, Drag = 1f, Color = GlowFx.Hdr(pal.Edge, 0.35f), EndColor = GlowFx.Hdr(pal.Edge, 0.1f), Shape = GlowShape.Smoke, Angle = Random.Range(0f, 360f), Spin = 40f, Opacity = 0.7f });
                return true;
            });
        }

        /// <summary>Vòng phép tuyệt kỹ: 2 vòng hoa văn lớn xoay ngược nhau + cột sáng ngắn dâng lên từ chân (bản mạnh to hơn).</summary>
        private void UltRunes(Vector3 feet, ElementPalette pal, bool big)
        {
            Vector3 g = OnFloor(feet, 0.03f);
            float r = big ? 4.4f : 3.6f;
            _g.Emit(new Glow { Pos = g, Size = r * 0.5f, EndSize = r, Life = 1.2f, FadeIn = 0.12f, Color = GlowFx.Hdr(pal.Main, 1f), EndColor = GlowFx.Hdr(pal.Core, 0.6f), Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Spin = 90f, Opacity = 0.3f });
            _g.Emit(new Glow { Pos = g + Vector3.up * 0.01f, Size = r * 0.35f, EndSize = r * 0.6f, Life = 1.1f, FadeIn = 0.15f, Color = pal.Core, Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Angle = 22f, Spin = -160f });
            _g.Ring(g, GlowFx.Hdr(pal.Main, 0.8f), 0.4f, r * 1.3f, 0.6f, true);
            _g.Beam(g, g + Vector3.up * 3.5f, GlowFx.Hdr(pal.Main, 0.9f), 1.1f, 0.5f, 0.2f);
        }

        /// <summary>Năng lượng hệ dồn từ khắp nơi về thân bé.</summary>
        private void Converge(Vector3 center, ElementPalette pal, GlowShape shape, int n)
        {
            for (int i = 0; i < n; i++)
            {
                Vector3 from = center + GlowFx.RandomDirection() * Random.Range(1.6f, 2.6f);
                _g.Emit(new Glow { Pos = from, Vel = (center - from) * 2.6f, Size = 0.35f, EndSize = 0.08f, Life = 0.38f, Color = pal.Core, EndColor = pal.Main, Shape = shape, Spin = 200f, Opacity = shape == GlowShape.Flame ? pal.Body : 0f });
            }
        }

        // ================================================================== hình dựng sẵn

        /// <summary>`n` vuốt lưỡi liềm bay theo vận tốc (mặt cong hướng về trước), mép trước trắng nóng.</summary>
        private void FlyingClaws(Vector3 at, Vector3 vel, int n, ElementPalette pal, float radius)
        {
            CamAxes(out Vector3 right, out Vector3 up, out Vector3 fwd);
            Vector3 d = right * Vector3.Dot(vel, right) + up * Vector3.Dot(vel, up);
            if (d.sqrMagnitude < 1e-4f) d = right;
            d.Normalize();
            Vector3 side = Vector3.Cross(fwd, d).normalized;
            for (int k = 0; k < n; k++)
            {
                float o = k - (n - 1) * 0.5f;
                Vector3 c = at - d * radius + side * (o * 0.16f) - d * (Mathf.Abs(o) * 0.08f);
                _g.DrawArc(new ArcGlow { Center = c, U = d, V = side, Radius = radius, From = 64f, To = -64f, Width = 0.26f, Color = GlowFx.Hdr(pal.Main, 1.1f), Opacity = pal.Body * 0.7f });
                _g.DrawArc(new ArcGlow { Center = c, U = d, V = side, Radius = radius + 0.05f, From = 60f, To = -60f, Width = 0.09f, Color = ClawHot(Element) });
            }
            _g.Draw(new Glow { Pos = at, Size = radius * 1.8f, Color = GlowFx.Hdr(pal.Main, 0.7f), Opacity = pal.Body * 0.4f });
        }

        /// <summary>Đầu mèo bằng năng lượng hệ: quả cầu + 2 tai nhọn + 2 mắt trắng nóng + đuôi lửa theo hướng bay.</summary>
        private void CatHead(Vector3 at, float size, ElementPalette pal, Vector3 travel)
        {
            if (size <= 0.02f) return;
            CamAxes(out Vector3 right, out Vector3 up, out Vector3 fwd);
            Orb(at, size * 0.32f, pal, 0.1f);
            _g.Draw(new Glow { Pos = at, Size = size * 1.15f, Color = GlowFx.Hdr(pal.Main, 0.9f), Shape = GlowShape.Flame, Angle = Mathf.Sin(_clock * 17f) * 5f, Opacity = pal.Body * 0.6f });
            for (int s = -1; s <= 1; s += 2)   // tai nhọn
                _g.Draw(new Glow { Pos = at + right * (s * size * 0.3f) + up * (size * 0.42f), Size = size * 0.55f, Color = GlowFx.Hdr(pal.Main, 1f), Shape = GlowShape.Flame, Angle = -s * 22f, Opacity = pal.Body * 0.7f });
            Eyes(at - fwd * 0.05f + up * (size * 0.02f), size * 0.1f, pal.Core, 0f, size * 0.42f);
            Vector3 back = at - travel.normalized * size * 1.4f;   // đuôi lửa
            _g.Draw(new Glow { Pos = (at + back) * 0.5f, Axis = at - back, Size = size * 0.5f, Color = GlowFx.Hdr(pal.Main, 0.8f), Shape = GlowShape.Streak, Facing = GlowFacing.Axis, Opacity = pal.Body * 0.6f });
        }

        /// <summary>2 mắt sáng (sao trắng nóng + quầng màu) cách nhau `gap`; life &gt; 0 = để lại 1 lúc rồi tắt.</summary>
        private void Eyes(Vector3 at, float size, Color col, float life, float gap = 0f)
        {
            if (size <= 0.005f) return;
            CamAxes(out Vector3 right, out _, out _);
            float g = gap > 0f ? gap : size * 3.6f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 p = at + right * (s * g * 0.5f);
                if (life > 0f)
                {
                    _g.Emit(new Glow { Pos = p, Size = size * 3f, EndSize = size * 2f, Life = life, Color = GlowFx.Hdr(col, 0.7f), Opacity = 0.2f });
                    _g.Emit(new Glow { Pos = p, Size = size * 1.6f, EndSize = size, Life = life, Color = new Color(3f, 3f, 3f), Shape = GlowShape.Star, Angle = 45f });
                }
                else
                {
                    _g.Draw(new Glow { Pos = p, Size = size * 3f, Color = GlowFx.Hdr(col, 0.7f), Opacity = 0.2f });
                    _g.Draw(new Glow { Pos = p, Size = size * 1.6f, Color = new Color(3f, 3f, 3f), Shape = GlowShape.Star, Angle = 45f + Mathf.Sin(_clock * 9f) * 10f });
                }
            }
        }

        /// <summary>Trăng nước: đĩa sáng + quầng + vòng sóng mặt trăng.</summary>
        private void Moon(Vector3 at, float r, ElementPalette pal, float a)
        {
            if (r <= 0.02f) return;
            _g.Draw(new Glow { Pos = at, Size = r * 3.2f, Color = GlowFx.Hdr(pal.Main, 0.22f * a), Opacity = 0.1f });
            _g.Draw(new Glow { Pos = at, Size = r * 1.5f, Color = GlowFx.Hdr(new Color(1.45f, 1.75f, 2.2f), a), Opacity = 0.55f });
            _g.Draw(new Glow { Pos = at, Size = r * 2.05f, Color = GlowFx.Hdr(pal.Core, 0.7f * a), Shape = GlowShape.Ring, Opacity = 0.2f, Angle = _clock * 20f });
        }

        /// <summary>1 ngọn sóng bạc đầu: dải cong đứng hướng `outward` + bọt trắng ở đỉnh.</summary>
        private void Crest(Vector3 baseAt, Vector3 outward, float h, ElementPalette pal)
        {
            _g.DrawArc(new ArcGlow { Center = baseAt - outward * (h * 0.5f), U = outward, V = Vector3.up, Radius = h, From = 0f, To = 120f, Width = h * 0.45f, Color = GlowFx.Hdr(pal.Main, 1f), Opacity = 0.4f });
            _g.DrawArc(new ArcGlow { Center = baseAt - outward * (h * 0.5f), U = outward, V = Vector3.up, Radius = h * 1.08f, From = 40f, To = 125f, Width = h * 0.14f, Color = pal.Core });
            if (Random.value < 0.15f) _g.Emit(new Glow { Pos = baseAt + Vector3.up * h, Vel = outward * 1.5f + Vector3.up * 1.2f, Size = 0.12f, EndSize = 0.04f, Life = 0.35f, Gravity = 6f, Color = pal.Core, Opacity = 0.4f });
        }

        /// <summary>Cột lửa phun từ đất: lưỡi lửa cao + tia + nứt + vòng xung kích.</summary>
        private void Geyser(Vector3 ground, ElementPalette pal, float s)
        {
            Vector3 g = OnFloor(ground);
            _g.Beam(g, g + Vector3.up * 2.4f * s, GlowFx.Hdr(pal.Main, 0.9f), 0.7f * s, 0.3f, 0.2f, GlowFx.Hdr(pal.Edge, 0.4f));
            for (int i = 0; i < 10; i++)
                _g.Emit(new Glow { Pos = g + new Vector3(Random.Range(-0.25f, 0.25f), 0.1f, Random.Range(-0.25f, 0.25f)) * s, Vel = Vector3.up * Random.Range(3f, 6.5f) * s + Jitter(0.6f), Size = Random.Range(0.6f, 0.9f) * s, EndSize = 0.2f, Life = Random.Range(0.35f, 0.5f), Drag = 1.2f, Color = pal.Core, EndColor = GlowFx.Hdr(pal.Edge, 0.4f), Shape = GlowShape.Flame, Angle = Random.Range(-10f, 10f), Opacity = pal.Body });
            _g.Emit(new Glow { Pos = g + Vector3.up * 0.02f, Size = 0.5f * s, EndSize = 2.4f * s, Life = 0.32f, Color = GlowFx.Hdr(pal.Core, 0.9f), EndColor = GlowFx.Hdr(pal.Main, 0.3f), Shape = GlowShape.Shock, Facing = GlowFacing.Ground, Angle = Random.Range(0f, 360f) });
            Crack(g, pal, 1.6f * s, 1.1f);
            _g.Burst(g + Vector3.up * 0.3f, pal.Core, 8, 5f, 0.05f, 0.35f, pal.Edge, 6f, 1.2f, true);
            Shake?.Invoke(0.04f);
        }

        /// <summary>Vòng báo trước của chiêu: viền + nền mờ đậm dần.</summary>
        private void ZoneRingAt(Vector3 ground, float r, ElementPalette pal, float q)
        {
            Vector3 c = OnFloor(ground, 0.03f);
            _g.Draw(new Glow { Pos = c, Size = r * 2f / 0.74f, Color = GlowFx.Hdr(pal.Main, 0.8f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.2f, Angle = _clock * 60f });
            _g.Draw(new Glow { Pos = c, Size = r * 2f * Mathf.Max(0.1f, q), Color = GlowFx.Hdr(pal.Main, 0.3f), Shape = GlowShape.Dot, Facing = GlowFacing.Ground, Opacity = 0.2f });
        }

        /// <summary>Chòm sao mặt mèo trên trời (trả về điểm giữa 2 mắt): viền đầu 12 sao, 2 tai, 2 mắt rực, râu bằng nét sáng.</summary>
        private Vector3 SkyCat(Vector3 feet, float a, bool big)
        {
            ElementPalette pal = Pal;
            CamAxes(out Vector3 right, out Vector3 up, out Vector3 fwd);
            float s = big ? 2.1f : 1.7f;
            Vector3 c = feet + Vector3.up * 4.2f + fwd * 2f;
            if (a <= 0.01f) return c;
            Vector3 P(float x, float y) => c + right * (x * s) + up * (y * s);
            // viền đầu
            Vector3 prev = P(1f, 0f);
            for (int i = 1; i <= 12; i++)
            {
                float t = i / 12f * Mathf.PI * 2f;
                Vector3 p = P(Mathf.Cos(t) * 1f, Mathf.Sin(t) * 0.82f);
                Line(prev, p, pal, a * 0.6f);
                _g.Draw(new Glow { Pos = p, Size = 0.22f * a, Color = pal.Core, Shape = GlowShape.Star, Angle = _clock * 60f + i * 30f });
                prev = p;
            }
            // 2 tai
            for (int sd = -1; sd <= 1; sd += 2)
            {
                Vector3 b0 = P(sd * 0.85f, 0.42f), tip = P(sd * 0.78f, 1.25f), b1 = P(sd * 0.32f, 0.78f);
                Line(b0, tip, pal, a);
                Line(tip, b1, pal, a);
                _g.Draw(new Glow { Pos = tip, Size = 0.34f * a, Color = pal.Core, Shape = GlowShape.Star, Angle = _clock * 90f });
            }
            // râu
            for (int sd = -1; sd <= 1; sd += 2)
                for (int w = -1; w <= 1; w++)
                    Line(P(sd * 0.25f, -0.25f + w * 0.06f), P(sd * 1.35f, -0.18f + w * 0.2f), pal, a * 0.45f);
            Vector3 eyes = P(0f, 0.12f);
            Eyes(eyes, 0.12f * a * s, pal.Core, 0f, 0.8f * s);
            _g.Draw(new Glow { Pos = c, Size = 3.4f * s * a, Color = GlowFx.Hdr(pal.Main, 0.15f * a), Opacity = 0.06f });
            return eyes;
        }

        private void Line(Vector3 a, Vector3 b, ElementPalette pal, float k)
        {
            if (k <= 0.01f) return;
            _g.Draw(new Glow { Pos = (a + b) * 0.5f, Axis = b - a, Size = 0.05f, Color = GlowFx.Hdr(pal.Core, 0.7f * k), Shape = GlowShape.Streak, Facing = GlowFacing.Axis });
        }

        /// <summary>Nhật thực đen: đĩa tối (che nền) + vầng hào quang tím + tia lóe quanh viền.</summary>
        private void Eclipse(Vector3 at, float r, ElementPalette pal)
        {
            if (r <= 0.02f) return;
            _g.Draw(new Glow { Pos = at, Size = r * 3.4f, Color = GlowFx.Hdr(pal.Main, 0.9f), Opacity = 0.35f });
            _g.Draw(new Glow { Pos = at, Size = r * 2.1f / 0.74f, Color = GlowFx.Hdr(pal.Core, 1f), Shape = GlowShape.Ring, Opacity = 0.3f, Angle = _clock * 30f });
            _g.Draw(new Glow { Pos = at, Size = r * 2.6f, Color = GlowFx.Hdr(pal.Core, 0.6f), Shape = GlowShape.Shock, Angle = -_clock * 25f, Opacity = 0.2f });
            _g.Draw(new Glow { Pos = at, Size = r * 1.9f, Color = new Color(0.01f, 0f, 0.02f), Opacity = 0.95f });   // lõi đen
        }

        /// <summary>Chỗ bóng mèo thứ i đứng quanh quái (3 phía cách nhau 120°).</summary>
        private static Vector3 CloneSpot(in MoveZone z)
        {
            float a = (z.Index * 120f + 30f) * Mathf.Deg2Rad;
            return z.Ground + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.05f + Vector3.up * 0.55f;
        }

        // ================================================================== chạy theo thời gian

        /// <summary>Mèo Lướt Sóng: ngọn sóng cuộn bạc đầu chạy từ chân bé tới cuối đường, bọt tung, mặt đất ướt loang sau sóng.</summary>
        private void SurfWave(MoveZone z, ElementPalette pal)
        {
            Run(0.42f, (r, dt) =>
            {
                float t = Smooth(r.T);
                Vector3 head = OnFloor(z.Ground) + z.Dir * (z.Length * t);
                Vector3 side = Vector3.Cross(Vector3.up, z.Dir).normalized;
                float h = 0.9f * (1f - 0.3f * t);
                for (int k = -1; k <= 1; k++)
                    Crest(head + side * (k * z.Width * 0.35f), z.Dir, h * (k == 0 ? 1f : 0.75f), pal);
                for (int n = Rate(ref r.Acc, 80f, dt); n > 0; n--)
                    _g.Emit(new Glow { Pos = head + side * Random.Range(-z.Width, z.Width) * 0.5f + Vector3.up * h, Vel = z.Dir * 3f + Vector3.up * Random.Range(1f, 2.5f) + Jitter(0.6f), Size = 0.14f, EndSize = 0.04f, Life = 0.45f, Gravity = 8f, Color = pal.Core, EndColor = pal.Main, Opacity = 0.4f });
                if (Random.value < dt * 30f)
                    _g.Emit(new Glow { Pos = OnFloor(head, 0.02f), Size = z.Width * 1.4f, EndSize = z.Width * 2f, Life = 0.6f, Color = GlowFx.Hdr(pal.Main, 0.7f), Shape = GlowShape.Splash, Facing = GlowFacing.Ground, Angle = Random.Range(0f, 360f), Opacity = 0.25f });
                return true;
            });
            After(0.42f, () =>
            {
                Vector3 end = OnFloor(z.Ground) + z.Dir * z.Length;
                _g.Emit(new Glow { Pos = end + Vector3.up * 0.4f, Size = 0.8f, EndSize = 2.6f, Life = 0.45f, Color = pal.Core, EndColor = GlowFx.Hdr(pal.Main, 0.4f), Shape = GlowShape.Splash, Angle = Random.Range(0f, 360f), Opacity = 0.3f });
                _g.Burst(end + Vector3.up * 0.4f, pal.Core, 24, 4f, 0.1f, 0.6f, pal.Main, 9f, 0.6f, opacity: 0.35f);
            });
        }

        /// <summary>Vuốt Sao Băng: 2 sao băng vụt từ móng dọc tia (đường hơi cong, đuôi dài), tới cuối tia nổ thành 2 vuốt sáng.</summary>
        private void StarRunners(MoveZone z, ElementPalette pal)
        {
            Vector3 from = z.Mouth, to = OnFloor(z.Ground, 0.5f) + z.Dir * z.Length;
            Vector3 side = Vector3.Cross(Vector3.up, z.Dir).normalized;
            _g.Beam(from, to, GlowFx.Hdr(pal.Main, 0.9f), z.Width * 0.7f, 0.3f);
            _g.Beam(from, to, ClawHot(Element), z.Width * 0.18f, 0.22f);
            for (int k = 0; k < 2; k++)
            {
                float sgn = k == 0 ? 1f : -1f;
                Run(0.26f, (r, dt) =>
                {
                    float t = Smooth(r.T);
                    Vector3 p = Vector3.Lerp(from, to, t) + side * (sgn * 0.35f * Mathf.Sin(t * Mathf.PI)) + Vector3.up * (0.25f * Mathf.Sin(t * Mathf.PI));
                    Vector3 tail = Vector3.Lerp(from, to, Mathf.Max(0f, t - 0.25f)) + side * (sgn * 0.35f * Mathf.Sin(Mathf.Max(0f, t - 0.25f) * Mathf.PI));
                    _g.Draw(new Glow { Pos = (p + tail) * 0.5f, Axis = p - tail, Size = 0.34f, Color = GlowFx.Hdr(pal.Main, 1.2f), Shape = GlowShape.Streak, Facing = GlowFacing.Axis, Opacity = 0.35f });
                    _g.Draw(new Glow { Pos = p, Size = 0.85f, Color = ClawHot(Element), Shape = GlowShape.Star, Angle = _clock * 500f });
                    _g.Draw(new Glow { Pos = p, Size = 0.5f, Color = GlowFx.Hdr(pal.Main, 0.8f), Opacity = 0.2f });
                    if (Random.value < 0.6f) _g.Emit(new Glow { Pos = p, Vel = Jitter(0.8f), Size = 0.16f, EndSize = 0f, Life = 0.35f, Color = pal.Core, Shape = GlowShape.Star, Spin = 300f });
                    return true;
                }, k * 0.05f);
            }
            After(0.28f, () =>
            {
                ClawSlash(to, pal, ClawHot(Element), Vector3.Dot(z.Dir, MainRight()) > 0f, 1.6f, 2);
                ClawAccent(to, true, 1.4f);
                _g.Flash(to, GlowFx.Hdr(pal.Main, 0.9f), 1.4f, 0.12f);
                for (int i = 0; i < 6; i++) _g.Twinkle(to + Jitter(0.5f), pal.Core, Random.Range(0.3f, 0.55f), 0.35f);
            });
        }

        private static Vector3 MainRight()
        {
            CamAxes(out Vector3 r, out _, out _);
            return r;
        }

        /// <summary>Đêm Không Trăng: các dòng máu đỏ tím uốn cong bay từ tâm nhật thực về thân bé, tới nơi bé lóe hồi máu.</summary>
        private void Drain(Vector3 from, Vector3 to, ElementPalette pal, int n)
        {
            for (int i = 0; i < n; i++)
            {
                Vector3 bend = GlowFx.RandomDirection() * 1.4f + Vector3.up * 1.2f;
                Run(0.6f, (r, dt) =>
                {
                    float t = Smooth(r.T);
                    Vector3 mid = (from + to) * 0.5f + bend;
                    Vector3 p = Vector3.Lerp(Vector3.Lerp(from, mid, t), Vector3.Lerp(mid, to, t), t);
                    _g.Draw(new Glow { Pos = p, Size = 0.28f, Color = i0(pal), Opacity = 0.2f });
                    _g.Emit(new Glow { Pos = p, Size = 0.18f, EndSize = 0f, Life = 0.25f, Color = EyeRed, EndColor = pal.Main });
                    return true;
                }, i * 0.05f);
            }
            After(0.65f + n * 0.05f, () =>
            {
                _g.Flash(to, GlowFx.Hdr(EyeRed, 0.7f), 1.2f, 0.16f);
                _g.Ring(to, pal.Main, 0.3f, 1.6f, 0.3f);
            });
        }
    }
}
