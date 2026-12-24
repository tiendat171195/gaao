using PawAI.Core.Unity;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Hiệu ứng nhịp đánh mới của trận 1vs1 / Leo tháp (G69, Dat 24/12: "nhịp độ phải nhanh và cuốn. Hiệu ứng đánh nhau nhiều và đẹp"):
    ///  * <b>vệt vuốt</b> mỗi nhát cào: nhịp 1 quét ngang, nhịp 2 quét ngược chếch lên, nhịp 3 bổ dọc to gấp rưỡi + chéo chữ X; trượt cũng thấy;
    ///  * <b>gồng chiêu</b>: hạt hệ hút vào, vòng ấn siết lại dưới chân, quầng sáng căng dần rồi bật ra;
    ///  * <b>bước chân</b>: lượn / bật lùi có bóng mờ và bụi;
    ///  * <b>liên chiêu</b>: mỗi lần nối bùng 1 vòng to dần, đổi màu theo số lần, từ x3 mọc cột sáng quanh bé; đang nối thì chân bốc tia;
    ///  * <b>vòng canh né</b> khép dần quanh bé mình, chạm vòng vàng = vuốt là né chuẩn.
    /// Chỉ đọc trận. Mọi nét đều qua GlowFx (gộp 1 lần vẽ), số hạt có trần nên máy yếu vẫn chịu được.
    /// </summary>
    public sealed partial class DuelFx
    {
        /// <summary>Màu liên chiêu theo số lần nối (khớp số trên HUD).</summary>
        private static readonly Color[] ChainGlow =
        {
            new Color(1.6f, 1.6f, 1.7f), new Color(1.6f, 1.6f, 1.7f), new Color(0.6f, 1.9f, 2.8f), new Color(2.8f, 2.2f, 0.6f), new Color(3f, 1.4f, 0.4f), new Color(3f, 0.7f, 2.2f),
        };

        private readonly float[] _cast0 = new float[2], _castAcc = new float[2], _footT = new float[2], _chainAcc = new float[2];
        private readonly bool[] _casting = new bool[2];
        private bool _swipeWas;

        private static Color ChainColor(int n) => ChainGlow[Mathf.Clamp(n, 0, ChainGlow.Length - 1)];

        private bool Drawable(int i) => Sim.Fighters[i].Alive && !Hidden[i] && _still <= 0f && !Sim.Fighters[i].Body.Invisible && (i == _me || !Sim.FogHides(_me));

        // ================================================================== mỗi khung hình

        private void CombatTick(float dt)
        {
            for (int i = 0; i < 2; i++)
            {
                DuelFighter f = Sim.Fighters[i];
                if (f.IsMonster || !Drawable(i))
                {
                    _casting[i] = false;
                    continue;
                }
                Charging(i, f, _sides[i], dt);
                FootTrail(i, f, _sides[i], dt);
                ChainAura(i, f, _sides[i], dt);
            }
            if (_still <= 0f && Drawable(_me)) DodgeRing(_sides[_me]);
        }

        /// <summary>Đang gồng: hạt hút vào người, vòng ấn siết lại, quầng căng dần; hết gồng thì bật ra.</summary>
        private void Charging(int i, DuelFighter f, Side s, float dt)
        {
            bool on = f.CastLeft > 0f;
            Vector3 c = CenterOf(s);
            if (on && !_casting[i]) _cast0[i] = Mathf.Max(0.05f, f.CastLeft);
            if (!on)
            {
                if (_casting[i] && f.Body.Action != HunterAction.Roll) CastOut(s, c, i == _me);
                _casting[i] = false;
                return;
            }
            _casting[i] = true;
            float k = 1f - Mathf.Clamp01(f.CastLeft / _cast0[i]);
            Vector3 feet = FeetOf(s) + Vector3.up * 0.04f;
            Color main = s.Pal.Main, core = s.Pal.Core;
            for (int n = MoveFx.Rate(ref _castAcc[i], 70f, dt); n > 0; n--)
            {
                Vector3 off = GlowFx.RandomDirection() * Random.Range(1.1f, 1.9f);
                off.y = Mathf.Abs(off.y) * 0.8f;
                float life = Random.Range(0.18f, 0.28f);
                _g.Emit(new Glow
                {
                    Pos = c + off, Vel = -off / life, Color = GlowFx.Hdr(main, 0.8f), EndColor = core, Size = 0.09f, EndSize = 0.03f, Life = life, Stretch = 3.4f,
                    Shape = GlowShape.Streak, Facing = GlowFacing.Velocity,
                });
            }
            _g.Draw(new Glow { Pos = feet, Size = 3.4f - 1.5f * k, Color = GlowFx.Hdr(main, 0.5f + 0.9f * k), Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Angle = _clock * 220f, Opacity = 0.3f });
            _g.Draw(new Glow { Pos = c + Vector3.up * 0.1f, Size = 0.7f + 1.1f * k, Color = GlowFx.Hdr(core, 0.16f + 0.34f * k * (0.8f + 0.2f * Mathf.Sin(_clock * 50f))) });
        }

        /// <summary>Chiêu bật khỏi người: vòng + tia toả ra theo hướng nhìn.</summary>
        private void CastOut(Side s, Vector3 c, bool mine)
        {
            Vector3 fwd = ForwardOf(s);
            _g.Ring(c, s.Pal.Core, 0.4f, 2.1f, 0.22f);
            for (int i = 0; i < 12; i++)
                _g.Emit(new Glow
                {
                    Pos = c + fwd * 0.3f, Vel = (fwd * 1.2f + MoveFx.Jitter(0.8f)).normalized * Random.Range(4f, 9f), Color = s.Pal.Core, EndColor = GlowFx.Hdr(s.Pal.Main, 0.4f),
                    Size = 0.08f, EndSize = 0.01f, Life = Random.Range(0.18f, 0.32f), Drag = 3f, Stretch = 3f, Shape = GlowShape.Spark, Facing = GlowFacing.Velocity,
                });
            if (mine) Kick?.Invoke(-1.2f);
        }

        /// <summary>Lượn vòng / bật lùi: bóng mờ màu hệ + bụi, để mắt theo kịp bước chân nhanh.</summary>
        private void FootTrail(int i, DuelFighter f, Side s, float dt)
        {
            if (f.Foot == DuelFoot.None || f.FootLeft <= 0f)
            {
                _footT[i] = 0f;
                return;
            }
            _footT[i] -= dt;
            if (_footT[i] > 0f) return;
            _footT[i] = 0.07f;
            _ghosts?.Stamp(BodyOf(s), GlowFx.Hdr(GlowOf(s), 0.16f), 0.2f);
            _g.Emit(new Glow { Pos = FeetOf(s) + MoveFx.Jitter(0.12f) + Vector3.up * 0.05f, Vel = Vector3.up * 0.4f, Color = new Color(0.8f, 0.7f, 0.55f), Size = 0.2f, EndSize = 0.45f, Life = 0.35f, Shape = GlowShape.Smoke, Opacity = 0.28f });
        }

        /// <summary>Đang giữ chuỗi liên chiêu: tia bốc quanh chân, càng nối nhiều càng dày.</summary>
        private void ChainAura(int i, DuelFighter f, Side s, float dt)
        {
            if (f.Chain < 2 || f.ChainLeft <= 0f) return;
            Color t = ChainColor(f.Chain);
            float left = Mathf.Clamp01(f.ChainLeft / Mathf.Max(0.01f, Sim.Config.ChainWindow));
            Vector3 feet = FeetOf(s);
            for (int n = MoveFx.Rate(ref _chainAcc[i], 9f * f.Chain * (0.4f + 0.6f * left), dt); n > 0; n--)
            {
                float a = Random.value * 2f * Mathf.PI, r = Random.Range(0.35f, 0.75f);
                _g.Emit(new Glow
                {
                    Pos = feet + new Vector3(Mathf.Cos(a) * r, 0.05f, Mathf.Sin(a) * r), Vel = Vector3.up * Random.Range(1.6f, 3.4f), Color = t, EndColor = GlowFx.Hdr(t, 0.3f), Size = 0.07f, EndSize = 0.01f,
                    Life = Random.Range(0.25f, 0.45f), Stretch = 3.5f, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity,
                });
            }
            _g.Draw(new Glow { Pos = feet + Vector3.up * 0.04f, Size = 1.7f, Color = GlowFx.Hdr(t, 0.55f * left), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.25f });
        }

        /// <summary>
        /// Vòng canh né, nằm trên đất quanh bé mình (không che 2 bé): vòng xanh đứng yên, vòng đỏ khép dần vào; chạm nhau thì cả hai hóa vàng
        /// = vuốt lúc này là né chuẩn. Hết lượt vuốt thì vòng xám.
        /// </summary>
        private void DodgeRing(Side s)
        {
            bool now = Sim.SwipeNow(_me);
            if (now && !_swipeWas) SwipeGlint(s);
            _swipeWas = now;
            if (!Sim.Incoming(_me, out float left, out float total)) return;
            float window = Sim.Config.Hunt.PerfectWindow + 0.05f, r = 0.92f;
            Vector3 c = FeetOf(s);
            c.y = _root.position.y + 0.06f;
            bool ready = Sim.RollReady(_me);
            if (left <= window)
            {
                Color hot = ready ? ParryGold : new Color(1f, 1f, 1.1f);
                float beat = 0.85f + 0.15f * Mathf.Sin(_clock * 60f);
                GroundArcs(c, r, 0.2f, GlowFx.Hdr(hot, 1.4f * beat), 2, 90f, 1.1f, 0.6f);
                GroundArcs(c, r * 1.3f, 0.07f, GlowFx.Hdr(hot, 0.9f), 4, -_clock * 300f, 0.6f, 0.4f);
                return;
            }
            float k = Mathf.Clamp01((left - window) / Mathf.Max(0.05f, total - window));
            GroundArcs(c, r, 0.07f, ready ? GlowFx.Hdr(Azure, 0.8f) : new Color(0.7f, 0.7f, 0.8f), 2, 90f, 1.1f, 0.4f);
            GroundArcs(c, r * (1.06f + 1.35f * k), 0.17f - 0.05f * k, Color.Lerp(GlowFx.Hdr(ParryGold, 1.1f), new Color(3f, 0.42f, 0.32f), Mathf.Clamp01(k * 2.5f)), 4, 90f + 120f * k, 0.7f, 0.55f);
        }

        private void GroundArcs(Vector3 c, float r, float width, Color col, int parts, float turn, float fill, float opacity) =>
            Arcs(c, Vector3.right, Vector3.forward, r, width, col, parts, turn, fill, opacity);

        /// <summary>Vừa tới lúc vuốt được: 1 tia vàng loé trên đầu bé + vòng bung ra.</summary>
        private void SwipeGlint(Side s)
        {
            Vector3 c = CenterOf(s);
            _g.Emit(new Glow { Pos = c + Vector3.up * 0.75f, Color = GlowFx.Hdr(ParryGold, 1.4f), EndColor = ParryGold, Size = 0.3f, EndSize = 1.5f, Life = 0.2f, Shape = GlowShape.Star, Spin = 200f });
            _arena?.Light(c, ParryGold, 4.5f, 0.3f, 1f);
        }

        // ================================================================== sự kiện

        private void CombatEvent(DuelEvent e)
        {
            if (e.Side < 0) return;
            int side = e.Side == 1 ? 1 : 0;
            DuelFighter f = Sim.Fighters[side];
            Side s = _sides[side];
            switch (e.Kind)
            {
                case HuntEventKind.Bite:
                    if (!f.IsMonster && Drawable(side)) ClawArc(s, f, Mathf.RoundToInt(e.Amount));
                    break;
                case HuntEventKind.Hit:
                    if ((e.Tag & HuntHitTag.Finisher) != 0) Finish(s, e);
                    break;
                case HuntEventKind.Chain:
                    ChainBurst(s, e.Value, side == _me);
                    break;
                case HuntEventKind.Pounce:
                    Launch(s);
                    break;
            }
        }

        /// <summary>Vệt vuốt trong không khí của nhát thứ `beat`: ngang → ngược chếch → bổ dọc + chéo X.</summary>
        private void ClawArc(Side s, DuelFighter f, int beat)
        {
            Vector3 fwd = ForwardOf(s), up = Vector3.up, side = new Vector3(fwd.z, 0f, -fwd.x), c = CenterOf(s) + fwd * 0.18f + up * 0.08f;
            Color hot = f.Kit.Element == BattleElement.None ? MoveFx.Fur.Core : MoveFx.ClawHot(f.Kit.Element), tail = GlowFx.Hdr(s.Pal.Main, 0.35f);
            switch (beat)
            {
                case 0:
                    Slash(c, fwd, (side + up * 0.18f).normalized, 0.92f, -78f, 82f, 0.46f, hot, tail, 0.2f);
                    break;
                case 1:
                    Slash(c, fwd, (-side + up * 0.55f).normalized, 0.98f, -78f, 86f, 0.5f, hot, tail, 0.2f);
                    break;
                default:   // nhát kết: bổ từ trên xuống, kèm 1 vệt chéo
                    Slash(c, (fwd * 0.92f + side * 0.25f).normalized, up, 1.24f, 112f, -46f, 0.72f, hot, tail, 0.27f);
                    Slash(c, fwd, (side * 0.8f - up * 0.6f).normalized, 1.12f, -84f, 84f, 0.46f, GlowFx.Hdr(hot, 0.8f), tail, 0.25f, 0.05f);
                    break;
            }
        }

        /// <summary>1 vệt lưỡi liềm quét từ `from` tới `to` độ trong mặt phẳng (u, v): lớp màu dày + lõi sáng mảnh.</summary>
        private void Slash(Vector3 c, Vector3 u, Vector3 v, float r, float from, float to, float width, Color hot, Color tail, float life, float delay = 0f)
        {
            if (delay > 0f)
            {
                _sides[0].Moves.After(delay, () => Slash(c, u, v, r, from, to, width, hot, tail, life));
                return;
            }
            _g.Arc(new ArcGlow { Center = c, U = u, V = v, Radius = r, From = from, To = to, Width = width, Sweep = 0.07f, Life = life, Grow = 0.14f, Color = GlowFx.Hdr(hot, 0.75f), EndColor = tail, Opacity = 0.35f, Shape = GlowShape.Slash });
            _g.Arc(new ArcGlow { Center = c, U = u, V = v, Radius = r * 1.03f, From = from, To = to, Width = width * 0.26f, Sweep = 0.06f, Life = life * 0.8f, Grow = 0.14f, Color = GlowFx.Hdr(Color.Lerp(hot, Color.white, 0.45f), 1.25f), EndColor = hot, Opacity = 0.5f, Shape = GlowShape.Streak });
        }

        /// <summary>Nhát kết trúng: nổ chữ X tại chỗ trúng, mặt đất gợn sóng, tia bắn theo hướng đòn.</summary>
        private void Finish(Side s, DuelEvent e)
        {
            int victim = e.Target == 1 ? 1 : 0;
            Vector3 at = e.Target < 0 ? W(e.X, e.Y, 0.5f) : CenterOf(_sides[victim]), dir = at - CenterOf(s);
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : ForwardOf(s);
            Color hot = s.Mon != null ? Crimson : s.Pal.Core;
            MoveFx.CamAxes(out Vector3 right, out Vector3 up, out Vector3 fwd);
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 d = (right * i + up).normalized * 0.85f, m = at - fwd * 0.5f;
                _g.Beam(m - d, m + d, GlowFx.Hdr(hot, 1.1f), 0.2f, 0.17f, 0.02f, GlowFx.Hdr(s.Pal.Main, 0.5f));
            }
            _g.Ring(at, hot, 0.3f, 1.7f, 0.2f);
            for (int i = 0; i < 9; i++)
                _g.Emit(new Glow
                {
                    Pos = at, Vel = (dir + MoveFx.Jitter(0.55f) + Vector3.up * 0.3f).normalized * Random.Range(5f, 11f), Color = i % 3 == 0 ? GlowFx.Hdr(Color.white, 2f) : hot, EndColor = GlowFx.Hdr(s.Pal.Main, 0.4f),
                    Size = 0.08f, EndSize = 0.01f, Life = Random.Range(0.2f, 0.34f), Drag = 3f, Stretch = 4f, Shape = GlowShape.Spark, Facing = GlowFacing.Velocity,
                });
            if (_arena == null) return;
            Vector3 foot = new Vector3(at.x, _root.position.y, at.z);
            _arena.Wave(foot, hot, 3f, 0.36f, 0.8f, 0.4f);
            _arena.Light(at + Vector3.up * 0.3f, hot, 4f, 0.22f, 1.1f);
        }

        /// <summary>Nối được chiêu thứ `n`: vòng bùng dưới chân to dần + màu của mốc; từ x3 thêm cột sáng, x5 cả sân ngả màu.</summary>
        private void ChainBurst(Side s, int n, bool mine)
        {
            Color t = ChainColor(n);
            Vector3 c = CenterOf(s), feet = FeetOf(s) + Vector3.up * 0.04f;
            float big = 1.5f + 0.5f * n;
            _g.Ring(feet, t, 0.4f, big, 0.35f, true);
            _g.Ring(c, GlowFx.Hdr(t, 0.8f), 0.3f, big * 0.8f, 0.28f);
            _g.Emit(new Glow { Pos = c + Vector3.up * 0.2f, Color = GlowFx.Hdr(Color.white, 1.5f), EndColor = t, Size = 0.4f, EndSize = 1f + 0.35f * n, Life = 0.18f, Shape = GlowShape.Star, Angle = 22f * n, Spin = 120f });
            for (int i = 0; i < 5 + 3 * n; i++)
            {
                float a = (i + Random.value * 0.5f) / (5f + 3f * n) * 2f * Mathf.PI;
                _g.Emit(new Glow
                {
                    Pos = feet + new Vector3(Mathf.Cos(a), 0.4f, Mathf.Sin(a)) * 0.4f, Vel = new Vector3(Mathf.Cos(a) * 3.2f, Random.Range(2.5f, 5.5f), Mathf.Sin(a) * 3.2f), Color = t, EndColor = GlowFx.Hdr(t, 0.35f),
                    Size = 0.08f, EndSize = 0.01f, Life = Random.Range(0.3f, 0.5f), Drag = 2.4f, Gravity = 5f, Stretch = 3f, Shape = GlowShape.Spark, Facing = GlowFacing.Velocity,
                });
            }
            if (_arena == null) return;
            _arena.Wave(feet, t, 3f + 1.4f * n, 0.55f, 0.7f + 0.2f * n, 0.5f);
            _arena.Light(c, t, 3.5f + 0.7f * n, 0.4f, 0.8f + 0.25f * n);
            if (n < 3) return;
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.5f) / n * 2f * Mathf.PI;
                _arena.Pillar(feet + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.15f, GlowFx.Hdr(t, 0.7f), 1.6f + 0.4f * n, 0.4f, 0.3f);
            }
            _arena.Cheer(0.4f + 0.12f * n);
            if (mine) Kick?.Invoke(-0.6f * n);
            if (n >= 5) _arena.Mood(t, 0.35f, 0.35f, 0.5f);
        }

        /// <summary>Bật nhảy Vồ: sóng đạp đất + vệt gió phía sau.</summary>
        private void Launch(Side s)
        {
            Vector3 feet = FeetOf(s) + Vector3.up * 0.05f, fwd = ForwardOf(s);
            _g.Ring(feet, GlowFx.Hdr(s.Pal.Core, 0.8f), 0.3f, 1.7f, 0.25f, true);
            for (int i = 0; i < 10; i++)
                _g.Emit(new Glow
                {
                    Pos = feet + MoveFx.Jitter(0.3f) + Vector3.up * 0.2f, Vel = -fwd * Random.Range(3f, 7f) + Vector3.up * Random.Range(0.4f, 2f), Color = GlowFx.Hdr(s.Pal.Main, 0.8f), EndColor = GlowFx.Hdr(s.Pal.Main, 0.2f),
                    Size = 0.07f, EndSize = 0.01f, Life = 0.28f, Drag = 2f, Stretch = 5f, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity,
                });
            _arena?.Dust(feet, 1.1f, 8);
        }
    }
}
