using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Phần nhìn cho cách đối thủ Leo tháp đánh trả (22/12, GDD G63 — luật ở DuelSimulation.Corner.cs / VillainBot), chỉ chạy khi có sân 3D:
    ///  * <b>vòng canh đỡ</b>: vòng đỏ khép dần vào vòng vàng quanh đối thủ, chạm nhau = lóe vàng = chạm lúc này là đỡ được;
    ///  * <b>phá vây</b>: gai dựng, bụi và khói bị hút vào, đất nứt sáng, rồi nổ tung 1 vòng ra khắp sân;
    ///  * <b>tường sân</b>: ai áp sát mép thì tường sáng hiện ngay chỗ đó, bị dồn góc càng lâu càng đỏ (sắp phá vây);
    ///  * vết tạt của quái (cái tát, ngà hất, cú đập ngang) — trước đây quái đánh gần không có vệt nào.
    /// </summary>
    public sealed partial class DuelFx
    {
        private readonly float[] _wall = new float[2];
        private float _braceAcc, _thornT, _moltenAcc;
        private bool _clawFlip, _hopping;

        /// <summary>Đang gồng phá vây: đã gồng được mấy phần 0..1, −1 = không gồng.</summary>
        public float Bracing(DuelFighter f)
        {
            if (!f.Alive) return -1f;
            if (!f.IsMonster) return f.BurstLeft > 0f ? 1f - Mathf.Clamp01(f.BurstLeft / Sim.Config.BurstWindup) : -1f;
            HuntMonster m = f.Monster;
            return m.Phase == MonsterPhase.Windup && m.Attack != null && m.Attack.Move == MonsterMove.Burst ? 1f - Mathf.Clamp01(m.WindupLeft01) : -1f;
        }

        private void FoeTick(float dt)
        {
            int i = 1 - _me;
            DuelFighter f = Sim.Fighters[i];
            if (f.Alive && !Hidden[i])
            {
                ParryRing(_sides[i]);
                float k = Bracing(f);
                if (k >= 0f) BraceFx(_sides[i], k, dt);
                if (f.IsMonster)
                {
                    Airborne(_sides[i], f);
                    if (_sides[i].Mon != null && _sides[i].Mon.Molten) Molten(_sides[i], dt);
                }
            }
            for (int n = 0; n < 2; n++)
                if (!Hidden[n]) EdgeWall(n, dt);
        }

        /// <summary>Gai bóng của bé nhiễm bóng: dựng đứng lúc gồng / gầm / vừa hiện hình, nổi giận thì hơi dựng suốt.</summary>
        private void Thorns(Side s, DuelFighter f, float dt)
        {
            _thornT -= dt;
            if (s.Thorns == null) return;
            s.Thorns.Raise = f.BurstLeft > 0f || f.RoarLeft > 0f || _thornT > 0f ? 1f : f.Enraged ? 0.4f : 0f;
            s.Thorns.Draw(_g, s.Boss ? 1.25f : 1f);
        }

        /// <summary>Bán kính vòng canh đỡ ôm vừa thân đối thủ.</summary>
        private static float ReticleOf(Side s) => s.Mon != null ? 0.42f * s.Mon.Height + 0.32f : s.Boss ? 0.95f : 0.78f;

        /// <summary>
        /// Vòng canh đỡ, quay về máy quay và nổi trước thân: vòng vàng mảnh đứng yên, 3 móc đỏ xoay khép dần vào nó. Móc chạm vòng = lóe vàng
        /// = chạm lúc này là đỡ được (vòng liền, sáng rực).
        /// </summary>
        private void ParryRing(Side s)
        {
            if (!Sim.Incoming(_me, out float left, out float total)) return;
            float window = Sim.Config.Hunt.ParryWindow, r = ReticleOf(s);
            MoveFx.CamAxes(out Vector3 u, out Vector3 v, out Vector3 fwd);
            Vector3 c = CenterOf(s) - fwd * (r + 0.25f);
            if (left <= window)
            {
                float t = 1f - Mathf.Clamp01(left / window), beat = 0.85f + 0.15f * Mathf.Sin(_clock * 60f);
                Arcs(c, u, v, r * (1f - 0.12f * t), 0.13f, GlowFx.Hdr(ParryGold, 1.5f * beat), 2, 90f, 1.12f, 0.6f);
                Arcs(c, u, v, r * (1.16f + 0.1f * t), 0.05f, GlowFx.Hdr(ParryGold, 0.9f), 3, -_clock * 240f, 0.7f, 0.3f);
                _g.Draw(new Glow { Pos = c, Size = r * 2.5f, Color = GlowFx.Hdr(ParryGold, 0.16f) });
                return;
            }
            float k = Mathf.Clamp01((left - window) / Mathf.Max(0.05f, total - window));
            Arcs(c, u, v, r, 0.045f, GlowFx.Hdr(ParryGold, 0.75f), 2, 90f, 1.12f, 0.45f);
            Color hook = Color.Lerp(GlowFx.Hdr(ParryGold, 1.2f), new Color(3f, 0.42f, 0.32f), Mathf.Clamp01(k * 2.5f));
            Arcs(c, u, v, r * (1.04f + 0.85f * k), 0.12f - 0.03f * k, hook, 3, 90f + 150f * k, 0.62f, 0.55f);
        }

        /// <summary>Vòng tròn mảnh nét, chia `parts` cung cách đều (mỗi cung phủ `fill` phần của mình), chỉ khung hình này.</summary>
        private void Arcs(Vector3 c, Vector3 u, Vector3 v, float r, float width, Color col, int parts, float turn, float fill, float opacity)
        {
            float step = 360f / parts;
            for (int i = 0; i < parts; i++)
            {
                float mid = turn + step * i, half = step * fill * 0.5f;
                _g.DrawArc(new ArcGlow { Center = c, U = u, V = v, Radius = r, From = mid - half, To = mid + half, Width = width, Color = col, Opacity = opacity, Shape = GlowShape.Streak });
            }
        }

        /// <summary>Vòng sóng nét nằm trên đất, nở từ `from` ra `to` mét.</summary>
        private void GroundWave(Vector3 at, float from, float to, float width, Color col, float life, float opacity)
        {
            for (int i = 0; i < 3; i++)
                _g.Arc(new ArcGlow
                {
                    Center = at, U = Vector3.right, V = Vector3.forward, Radius = from, Grow = to - from, From = i * 120f - 70f, To = i * 120f + 70f, Width = width, Sweep = 0.02f, Life = life,
                    Color = col, EndColor = GlowFx.Hdr(col, 0.35f), Opacity = opacity, Shape = GlowShape.Streak,
                });
        }

        /// <summary>Quái đang ở trên không: chồm tới thì bóng tròn trên đất (biết nó rơi vào đâu), nhảy lùi thì bụi lúc bật + lúc đáp.</summary>
        private void Airborne(Side s, DuelFighter f)
        {
            HuntMonster m = f.Monster;
            Vector3 feet = Ground(f.X, f.Y);
            if (m.Phase == MonsterPhase.Act && m.Attack != null && m.Attack.Move == MonsterMove.Leap)
            {
                float k = Mathf.Sin(Mathf.Clamp01(m.LeapT / 0.42f) * Mathf.PI), size = Mathf.Max(1.1f, f.Size * (3.6f - 1f * k));
                for (int n = 0; n < 3; n++) _g.Draw(new Glow { Pos = feet + Vector3.up * 0.03f, Size = size * (1.7f - 0.35f * n), Color = Color.black, Facing = GlowFacing.Ground, Opacity = 1f - 0.2f * k });
            }
            bool hop = f.HopLeft > 0f;
            if (hop == _hopping) return;
            _hopping = hop;
            _arena.Dust(feet, 0.8f, 9);
            _g.Ring(feet + Vector3.up * 0.04f, Dust, 0.3f, hop ? 1.8f : 1.3f, 0.3f, true);
        }

        /// <summary>Người Đá Dung Nham: tàn lửa rời khỏi thân bay lên, vầng nóng hắt xuống đất quanh chân.</summary>
        private void Molten(Side s, float dt)
        {
            Vector3 c = CenterOf(s), feet = FeetOf(s);
            float h = s.Mon.Height, beat = 0.85f + 0.15f * Mathf.Sin(_clock * 4f);
            _g.Draw(new Glow { Pos = new Vector3(feet.x, _root.position.y + 0.035f, feet.z), Size = h * 1.9f, Color = new Color(1.1f, 0.3f, 0.05f) * (0.42f * beat), Facing = GlowFacing.Ground });
            for (int n = MoveFx.Rate(ref _moltenAcc, 16f, dt); n > 0; n--)
            {
                float a = Random.value * 2f * Mathf.PI, r = Random.Range(0.25f, 0.42f) * h;
                _g.Emit(new Glow
                {
                    Pos = c + new Vector3(Mathf.Cos(a) * r, Random.Range(-0.3f, 0.35f) * h, Mathf.Sin(a) * r), Vel = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.7f, 1.7f), Random.Range(-0.3f, 0.3f)),
                    Color = new Color(3f, 1.35f, 0.35f), EndColor = new Color(0.7f, 0.12f, 0.02f), Size = Random.Range(0.05f, 0.09f), EndSize = 0.012f, Life = Random.Range(0.6f, 1.2f), Drag = 0.6f, Gravity = -0.25f, FadeIn = 0.15f,
                });
            }
        }

        private void BraceFx(Side s, float k, float dt)
        {
            Vector3 c = CenterOf(s), feet = FeetOf(s);
            feet.y = _root.position.y + 0.03f;
            float r = Sim.Config.BurstReach + 0.5f;
            _g.Draw(new Glow { Pos = feet, Size = r * 2.6f * (0.35f + 0.65f * k), Color = GlowFx.Hdr(Crimson, 0.35f + 0.9f * k), Shape = GlowShape.Crack, Facing = GlowFacing.Ground, Angle = 37f, Opacity = 0.25f });
            _g.Draw(new Glow { Pos = c, Size = r * (2.6f - 1.3f * k), Color = GlowFx.Hdr(Crimson, 0.2f + 0.35f * k), Shape = GlowShape.Shock, Opacity = 0.05f });
            _g.Draw(new Glow { Pos = c, Size = (0.7f + 1.1f * k) * (0.92f + 0.08f * Mathf.Sin(_clock * 46f)), Color = GlowFx.Hdr(Crimson, 0.25f + 0.7f * k) });
            for (int n = MoveFx.Rate(ref _braceAcc, 70f, dt); n > 0; n--)   // bụi sáng + khói bóng bị hút vào
            {
                float a = Random.value * 2f * Mathf.PI, far = Random.Range(1.1f, 1.9f) * r, life = Random.Range(0.18f, 0.3f);
                var off = new Vector3(Mathf.Cos(a) * far, Random.Range(-0.3f, 0.9f), Mathf.Sin(a) * far);
                if (n % 3 == 0) _g.Emit(new Glow { Pos = c + off, Vel = -off / (life * 1.6f), Color = new Color(0.32f, 0.08f, 0.5f), EndColor = new Color(0.05f, 0.02f, 0.09f), Size = 0.5f, EndSize = 0.15f, Life = life * 1.6f, Shape = GlowShape.Smoke, Angle = a * 60f, Spin = 200f, Opacity = 0.5f, FadeIn = 0.3f });
                else _g.Emit(new Glow { Pos = c + off, Vel = -off / life, Color = GlowFx.Hdr(Crimson, 0.9f), EndColor = new Color(3f, 1.4f, 1f), Size = 0.07f, EndSize = 0.02f, Life = life, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity, Stretch = 8f, FadeIn = 0.25f });
            }
            Shake?.Invoke(0.02f + 0.03f * k);
        }

        /// <summary>Bắt đầu gồng.</summary>
        private void BraceStart(Vector3 feet, Vector3 c)
        {
            _arena.Runes(Crimson, 1f, 1.4f, Sim.Config.BurstWindup);
            _arena.Light(c, Crimson, 6f, Sim.Config.BurstWindup, 1.3f);
            _arena.Wave(feet, Crimson, 3.6f, 0.4f, 0.8f, 0.4f);
            Rising(feet, Crimson, 10);
            Kick?.Invoke(-2.2f);
        }

        /// <summary>Sóng phá vây nổ ra từ `at`, bán kính trúng `r`.</summary>
        private void BurstFx(Vector3 at, float r)
        {
            Vector3 c = at + Vector3.up * 0.5f;
            _g.Emit(new Glow { Pos = c, Color = GlowFx.Hdr(Color.white, 3f), EndColor = GlowFx.Hdr(Crimson, 0.8f), Size = 1.2f, EndSize = 5f, Life = 0.22f, Shape = GlowShape.Star, Angle = 22f, Spin = 80f });
            _g.Emit(new Glow { Pos = c, Color = new Color(3.4f, 1.5f, 1.2f), EndColor = GlowFx.Hdr(Crimson, 0.2f), Size = 1.4f, EndSize = r * 2.6f, Life = 0.16f });
            _g.Emit(new Glow { Pos = c, Color = GlowFx.Hdr(Crimson, 1.4f), EndColor = GlowFx.Hdr(Crimson, 0.1f), Size = 1f, EndSize = r * 5f, Life = 0.45f, Shape = GlowShape.Shock, Opacity = 0.12f });
            GroundWave(at + Vector3.up * 0.06f, 0.5f, r * 2.3f, 0.5f, new Color(3.2f, 0.5f, 0.55f), 0.42f, 0.6f);
            GroundWave(at + Vector3.up * 0.09f, 0.3f, r * 1.9f, 0.2f, new Color(3.4f, 2.6f, 2.4f), 0.34f, 0.5f);
            for (int i = 0; i < 30; i++)
            {
                float a = (i + Random.value * 0.6f) / 30f * 2f * Mathf.PI;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                _g.Emit(new Glow { Pos = c + d * 0.3f, Vel = d * Random.Range(7f, 14f) + Vector3.up * Random.Range(-0.4f, 2f), Color = i % 3 == 0 ? GlowFx.Hdr(Color.white, 2f) : Crimson, EndColor = GlowFx.Hdr(Crimson, 0.3f), Size = 0.1f, EndSize = 0.01f, Life = Random.Range(0.28f, 0.5f), Drag = 4f, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity, Stretch = 9f });
                if (i % 2 == 0)   // vành bụi + khói bóng lăn sát đất ra ngoài
                    _g.Emit(new Glow { Pos = at + d * 0.5f + Vector3.up * 0.2f, Vel = d * Random.Range(5f, 8.5f), Color = i % 4 == 0 ? new Color(0.36f, 0.1f, 0.52f) : Dust * 0.8f, EndColor = new Color(0.08f, 0.04f, 0.1f), Size = 0.5f, EndSize = 1.6f, Life = Random.Range(0.5f, 0.8f), Drag = 3.2f, Shape = GlowShape.Smoke, Angle = Random.Range(0f, 360f), Spin = 90f, Opacity = 0.5f });
            }
            _arena.Wave(at, Crimson, r * 5f, 0.8f, 2.1f, 1.1f);
            _arena.Wave(at, Crimson, r * 3.4f, 0.7f, 1.2f, 0.6f, 0.14f);
            _arena.Light(c, Crimson, 9f, 0.6f, 2.5f);
            _arena.Crack(at, Crimson, r * 2.6f, 2f);
            _arena.Dust(at, r * 1.2f, 20);
            _arena.Bits(at, Vector3.zero, 22, 1.35f);
            _arena.Flash(0.25f);
            Shake?.Invoke(0.24f);
            Kick?.Invoke(4.5f);
        }

        /// <summary>Vệt đánh gần của quái: dơi / heo cào - hất bằng ngà, đá và pha lê đập ngang, nhờn / nấm quật.</summary>
        private void MonsterSwing(Side s, MonsterKind kind, Vector3 dir)
        {
            float h = Mathf.Clamp(s.Mon.Height, 0.8f, 2.4f);
            bool claws = kind == MonsterKind.Bat || kind == MonsterKind.Boar || kind == MonsterKind.BoarChief;
            _clawFlip = !_clawFlip;
            Vector3 at = CenterOf(s) + dir * (0.35f + 0.3f * h);
            s.Moves.ClawSlash(at, SwingPal, new Color(3f, 1.7f, 1.2f), _clawFlip, 0.75f + 0.35f * h, claws ? kind == MonsterKind.Bat ? 3 : 2 : 1);
            _g.Burst(at - Vector3.up * 0.2f, Dust, 5, 2.4f, 0.2f, 0.4f, Dust * 0.5f, 0f, 2.5f, opacity: 0.4f);
        }

        private static readonly ElementPalette SwingPal =
            new ElementPalette(new Color(3f, 1.6f, 1.2f), new Color(2.4f, 0.5f, 0.35f), new Color(0.9f, 0.1f, 0.1f), 0.4f);

        /// <summary>Tường sân: chỉ hiện đoạn ngay sau lưng ai đang áp sát mép (cao ~1 m, tắt dần 2 bên); đối thủ bị dồn càng lâu càng đỏ.</summary>
        private void EdgeWall(int i, float dt)
        {
            DuelFighter f = Sim.Fighters[i];
            float r = Mathf.Sqrt(f.X * f.X + f.Y * f.Y), gap = r > 0.5f ? Sim.Arena.EdgeAt(f.X, f.Y) - f.Size - r : 9f, near = f.Alive ? Mathf.Clamp01(1.15f - gap / 0.55f) : 0f;
            _wall[i] = Mathf.MoveTowards(_wall[i], near, dt * (near > _wall[i] ? 7f : 2.2f));
            float k = _wall[i];
            if (k < 0.02f || r < 0.5f) return;
            float press = i == _me || f.Corner != DuelCorner.Burst ? 0f : Mathf.Clamp01(f.CornerT / Sim.Config.CornerPatience);
            Color tone = Color.Lerp(_arena.Glow, Crimson, press);
            float a0 = Mathf.Atan2(f.Y, f.X);
            Vector3 last = default;
            const int side = 7;
            for (int j = -side; j <= side; j++)
            {
                float a = a0 + j * 0.075f, x = Mathf.Cos(a), y = Mathf.Sin(a), far = Sim.Arena.EdgeAt(x, y) + 0.06f, fall = 1f - Mathf.Abs(j) / (side + 1f);
                Vector3 foot = W(x * far, y * far, 0.02f);
                float h = (0.95f + 0.22f * Mathf.Sin(_clock * 6f + j * 2.1f) + 0.5f * press) * fall + 0.15f, lit = k * fall * (0.5f + 0.5f * press);
                _g.Draw(new Glow { Pos = foot + Vector3.up * (h * 0.5f), Axis = Vector3.up * h, Facing = GlowFacing.Axis, Size = 0.2f, Color = GlowFx.Hdr(tone, 0.5f * lit), Shape = GlowShape.Streak });
                if (j > -side)
                {
                    Vector3 d = foot - last;
                    _g.Draw(new Glow { Pos = (foot + last) * 0.5f, Axis = d * 1.25f, Facing = GlowFacing.Axis, Size = 0.12f, Color = GlowFx.Hdr(tone, 1.1f * lit), Shape = GlowShape.Streak });
                }
                last = foot;
            }
        }
    }
}
