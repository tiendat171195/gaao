using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;
using NVec3 = System.Numerics.Vector3;
using Random = UnityEngine.Random;

namespace PawAI.Walk.View
{
    // 8 việc nhỏ ở 8 chốn nhỏ. Luật chung: chạm đâu cũng có gì đó đáp lại, không có cách làm sai; để yên thì cảnh tự đung đưa.

    /// <summary>Xích đu gốc sồi: bé nhảy lên ván, người chơi chạm để đẩy. Đẩy lúc xích đu vừa quay về thì đu cao hơn; gió, tiếng dây kẽo kẹt, lá sồi rơi.</summary>
    internal sealed class SwingPlay : NookPlay
    {
        private SwingMotion _m;
        private Transform _pivot;
        private Quaternion _face;
        private Vector3 _out;
        private float _rope, _was, _ahead, _half, _deep;
        private bool _joy, _off;

        public override string Invite => "Chạm để đẩy xích đu cho " + H.Name;
        public override bool Settled => Touched && Since > 16f;

        protected override void Build()
        {
            SeatFit.Swing(H.PetSit(), out _deep, out _half, out _ahead);   // ván, dây đo theo khổ người của đúng bé này
            Vector3 at = V(WalkNookProps.SwingPivot(H.Map, out NVec2 along, out _rope, _half));
            _out = new Vector3(-along.Y, 0f, along.X);
            if (Vector3.Dot(_out, Fwd) < 0f) _out = -_out;
            _face = Quaternion.LookRotation(_out);
            _pivot = Piece(WalkNookProps.Swing(_rope, _half, _deep), Root, at);
            _pivot.localRotation = _face;
            _m = new SwingMotion(_rope);
        }

        protected override void Enter()
        {
            _joy = _off = false;
        }

        protected override void Step(float dt, float distance)
        {
            if (Here && !_off && Since > 1.7f)   // bé ngồi yên trên ván rồi xích đu mới bắt đầu đưa
            {
                _off = true;
                _m.Push();
            }
            _was = _m.Velocity;
            _m.Step(dt, Here ? 0.6f : 3f);   // bé vừa nhảy xuống: ván dừng nhanh, không quật vào bé
            _pivot.localRotation = _face * Quaternion.Euler(-_m.Angle * Mathf.Rad2Deg, 0f, 0f);
            if (!Here) return;
            float amp = _m.Amplitude;
            if (_was * _m.Velocity < 0f && amp > 0.1f)   // tới điểm cao nhất: dây kẽo kẹt, vài chiếc lá rung rơi
            {
                Sfx.Play(SoundId.Creak, 0.1f + 0.25f * amp, Random.Range(0.85f, 1.1f));
                if (amp > 0.3f) H.Leaves?.Burst(_pivot.localPosition + Vector3.up * 0.9f, 1.4f, Random.Range(1, 4), WalkLeaves.ColorOf(TreeKind.GreatOak), new Color(0.92f, 0.72f, 0.3f), 0.2f, 0.07f);
            }
            if (Mathf.Sign(_m.Angle) != Mathf.Sign(_m.Angle - _m.Velocity * dt) && amp > 0.2f)   // vút qua điểm thấp nhất
            {
                Sfx.Play(SoundId.Breeze, 0.1f + 0.3f * amp, 1.5f);
                Rise(World(SeatAt(0.4f)), 0.7f, 4, new Color(1f, 0.97f, 0.85f, 0.5f), 0.035f, 0.5f);
            }
            if (!_joy && amp > 0.42f)
            {
                _joy = true;
                H.Cheer();
            }
        }

        protected override bool OnTap(Vector2 screen)
        {
            float fit = _m.Push();
            Sfx.PlayVaried(SoundId.Swish, 0.12f + 0.1f * fit, 0.1f);
            if (fit > 0.75f) H.Fx.Ring(World(_pivot.localPosition - Vector3.up * _rope), new Color(1f, 0.9f, 0.6f, 0.35f), 0.4f, 1.3f, 0.7f, true);
            return true;
        }

        public override Vector3? Plank => new Vector3(_half + 0.09f, 0.5f * _deep, -_ahead);

        public override bool Seat(out Vector3 at, out Quaternion facing)
        {
            Quaternion q = _pivot.localRotation;
            at = _pivot.localPosition + q * new Vector3(0f, -_rope, _ahead);
            facing = q;   // nghiêng đúng theo ván: chân không lún, không hở
            return Here && Since > 0.2f;
        }
    }

    /// <summary>
    /// Thác thì thầm: đóa sáng nở khép theo nhịp hít vào — thở ra, người chơi thở cùng bé. Đủ vài nhịp thì cầu vồng hiện trong hơi nước.
    /// Không phải trò canh nhịp: không chạm gì cũng được, chạm thì mặt nước gợn sáng.
    /// </summary>
    internal sealed class BreathePlay : NookPlay
    {
        private BreathGuide _g = new BreathGuide();
        private Vector3 _at, _water;
        private float _show, _bow, _dust;
        private bool _started;

        public override string Invite => "Ngồi xuống thở cùng " + H.Name + " một chút nhé";
        public override float InviteAfter => 1.2f;   // mời xong mới bắt nhịp thở
        public override bool Settled => _g.Breaths >= BreathGuide.Enough && Since > 12f;
        public override Vector3? Gaze => World(_at);
        public override float Floor => _water.y;

        protected override void Build()
        {
            Vector3 p = SeatAt(2.2f, -0.05f);
            float y = H.Map.Water(p.x, p.z, out float s) ? s : p.y;
            _water = new Vector3(p.x, y + 0.03f, p.z);
            _at = new Vector3(p.x, y + 0.85f, p.z);
        }

        protected override void Enter()
        {
            _g = new BreathGuide();
            _started = false;
        }

        protected override void Step(float dt, float distance)
        {
            float night = H.Night();
            _bow = Mathf.MoveTowards(_bow, Here && _g.Breaths >= BreathGuide.Enough ? 1f : 0f, dt / 6f);
            if (_bow > 0.01f) Rainbow(_bow * (1f - 0.65f * night) * (1f - 0.5f * H.Rain()));
            _show = Mathf.MoveTowards(_show, Here && Since > 5f ? 1f : 0f, dt / 1.5f);
            if (_show <= 0.01f) return;
            if (!_started)
            {
                _started = true;
                Say(BreathStep.In);
            }
            else if (_g.Tick(dt) && Here) Say(_g.Step);
            H.Soothe(Here ? 0.75f * _show : 0f);
            Bloom(_g.Open, night, dt);
        }

        private void Say(BreathStep s)
        {
            bool teach = _g.Breaths < 3;   // vài nhịp đầu nhắc bằng chữ, sau đó chỉ còn đóa sáng
            switch (s)
            {
                case BreathStep.In:
                    if (teach) H.Hint("Hít vào thật chậm", BreathGuide.InTime - 0.3f);
                    Sfx.Play(SoundId.Bowl, 0.13f, 1.12f);
                    break;
                case BreathStep.Hold:
                    if (teach) H.Hint("Giữ nhẹ", BreathGuide.HoldTime);
                    break;
                case BreathStep.Out:
                    if (teach) H.Hint("Thở ra từ từ", BreathGuide.OutTime - 0.5f);
                    Sfx.Play(SoundId.Bowl, 0.11f, 0.84f);
                    H.Fx.Ring(World(_water), new Color(0.75f, 0.95f, 0.95f, 0.35f), 0.5f, 3.2f, 5f, true);
                    H.Splash(World(_water), 0.3f);
                    break;
            }
        }

        /// <summary>Đóa sáng 8 cánh trước màn nước: nở ra khi hít vào, khép lại khi thở ra.</summary>
        private void Bloom(float open, float night, float dt)
        {
            Vector3 c = World(_at);
            Transform cam = H.Cam.transform;
            float turn = Time.time * 5f + open * 46f, reach = 0.05f + 0.36f * open, size = 0.42f + 0.44f * open, a = _show * (0.13f + 0.05f * night);
            Color cool = Color.Lerp(new Color(0.72f, 0.66f, 1f), new Color(0.42f, 0.95f, 0.88f), open);
            for (int i = 0; i < 8; i++)
            {
                float r = (turn + i * 45f) * Mathf.Deg2Rad;
                Vector3 p = c + (cam.right * Mathf.Cos(r) + cam.up * Mathf.Sin(r)) * reach;
                Color k = Color.Lerp(cool, new Color(1f, 0.93f, 0.8f), i % 2 * 0.35f);
                H.Fx.Draw(new Glow { Pos = p, Size = size, Color = new Color(k.r, k.g, k.b, a), Shape = GlowShape.Dot });
                H.Fx.Draw(new Glow { Pos = p, Size = size * 1.02f, Color = new Color(k.r, k.g, k.b, a * 1.5f), Shape = GlowShape.Ring });
            }
            H.Fx.Draw(new Glow { Pos = c, Size = 0.25f + 0.2f * open, Color = new Color(1f, 0.98f, 0.9f, 0.5f * _show), Shape = GlowShape.Dot });
            H.Fx.Draw(new Glow { Pos = World(_water), Size = 1f + 1.3f * open, Color = new Color(cool.r, cool.g, cool.b, 0.2f * _show), Shape = GlowShape.Dot, Facing = GlowFacing.Ground });
            // bụi sáng theo hơi thở: hút vào khi hít, toả ra khi thở
            _dust += dt * 9f * _show;
            while (_dust >= 1f)
            {
                _dust -= 1f;
                bool inward = _g.Step == BreathStep.In;
                if (!inward && _g.Step != BreathStep.Out) continue;
                Vector3 d = (cam.right * Random.Range(-1f, 1f) + cam.up * Random.Range(-1f, 1f) + cam.forward * Random.Range(-0.4f, 0.4f)).normalized;
                H.Fx.Emit(new Glow
                {
                    Pos = c + d * (inward ? Random.Range(0.9f, 1.3f) : 0.35f), Vel = d * (inward ? -0.34f : 0.3f), Color = new Color(0.9f, 1f, 0.95f, 0.55f), EndColor = new Color(0.9f, 1f, 0.95f, 0f),
                    Size = 0.04f, EndSize = 0.015f, Life = 2.6f, FadeIn = 0.3f, Shape = GlowShape.Dot,
                });
            }
        }

        private static readonly Color[] Bow = { new Color(1f, 0.35f, 0.3f), new Color(1f, 0.62f, 0.25f), new Color(1f, 0.92f, 0.35f), new Color(0.4f, 0.92f, 0.45f), new Color(0.35f, 0.7f, 1f), new Color(0.6f, 0.45f, 1f) };

        /// <summary>Cầu vồng nhỏ bắc trong hơi nước trước thác.</summary>
        private void Rainbow(float alpha)
        {
            NVec2 f = H.Map.FallsFoot + H.Map.FallsOut * 0.9f;
            Vector3 c = World(new Vector3(f.X, _water.y - 0.25f, f.Y)), u = Side, up = Vector3.up;
            for (int i = 0; i < Bow.Length; i++)
                H.Fx.DrawArc(new ArcGlow
                {
                    Center = c, U = u, V = up, Radius = 2.15f - i * 0.085f, From = 14f, To = 166f, Width = 0.17f, Color = new Color(Bow[i].r, Bow[i].g, Bow[i].b, 0.26f * alpha), Shape = GlowShape.Streak,
                });
        }

        protected override bool OnTap(Vector2 screen)
        {
            if (!OnPlane(screen, _water.y, out Vector3 at) || !H.Map.Water(at.x, at.z, out _)) return true;
            Sfx.PlayVaried(SoundId.WaterDrop, 0.3f, 0.12f);
            H.Splash(World(at), 0.45f);
            H.Fx.Ring(World(at), new Color(0.8f, 1f, 0.98f, 0.5f), 0.08f, 1f, 1.4f, true);
            Rise(World(at), 0.2f, 5, new Color(0.7f, 1f, 0.95f, 0.8f), 0.05f, 0.4f);
            return true;
        }

        protected override void Leave() => H.Soothe(0f);
    }

    /// <summary>
    /// Cây cô đơn: 7 ống chuông gió treo ngay trước mặt bé. Chạm 1 ống nghe 1 nốt, vuốt tay ngang qua là cả dãy ngân; thang ngũ cung nên chạm bừa cũng hay.
    /// Đi ngoài đường mòn đã nghe leng keng rất khẽ: gợi ý gần đây có gì đó.
    /// </summary>
    internal sealed class ChimesPlay : NookPlay
    {
        private const int N = WalkNookProps.Chimes;

        private readonly Transform[] _tube = new Transform[N];
        private readonly Vector2[] _ang = new Vector2[N], _vel = new Vector2[N];
        private readonly float[] _rest = new float[N], _glow = new float[N];
        private readonly List<KeyValuePair<float, int>> _later = new List<KeyValuePair<float, int>>();
        private Transform _bar;
        private float _wind = 2f;
        private int _last = N / 2;

        public override string Invite => "Vuốt tay qua chuông gió thử xem";
        public override bool Settled => Touched && Since > 14f;
        public override Vector3? Gaze => _tube[_last] != null ? Mid(_last) : (Vector3?)null;

        protected override void Build()
        {
            Vector3 at = V(WalkNookProps.ChimesBar(H.Map, out _, out float drop));
            _bar = Piece(WalkNookProps.ChimeBar(drop), Root, at);
            _bar.localRotation = Quaternion.LookRotation(Fwd);
            for (int i = 0; i < N; i++) _tube[i] = Piece(WalkNookProps.Chime(i), _bar, new Vector3(WalkNookProps.ChimeX(i), 0f, 0f));
        }

        private Vector3 Mid(int i) => _tube[i].TransformPoint(new Vector3(0f, -0.13f - WalkNookProps.ChimeLength(i) * 0.5f, 0f));

        protected override void Step(float dt, float distance)
        {
            float t = Time.time;
            if ((_wind -= dt) <= 0f)   // gió thỉnh thoảng khẽ chạm 1–2 ống
            {
                _wind = Here ? Random.Range(4f, 8f) : Random.Range(1.8f, 5f);
                int i = Random.Range(0, N);
                Strike(i, Random.Range(0.18f, 0.34f), Random.value < 0.5f ? -1f : 1f, Hear(distance, 24f) * 0.8f);
                if (Random.value < 0.5f) _later.Add(new KeyValuePair<float, int>(t + Random.Range(0.25f, 0.6f), Mathf.Clamp(i + (Random.value < 0.5f ? -2 : 2), 0, N - 1)));
            }
            for (int k = _later.Count - 1; k >= 0; k--)
                if (t >= _later[k].Key)
                {
                    Strike(_later[k].Value, Here ? 0.45f : 0.2f, 1f, Hear(distance, 24f));
                    _later.RemoveAt(k);
                }
            for (int i = 0; i < N; i++)
            {
                _rest[i] -= dt;
                _glow[i] = Mathf.MoveTowards(_glow[i], 0f, dt / 1.6f);
                float w = 5.6f - 0.12f * i;
                Vector2 breeze = new Vector2(Mathf.Sin(t * 1.1f + i * 0.7f), Mathf.Sin(t * 0.8f + i * 1.3f)) * 0.35f;
                _vel[i] += (-_ang[i] * (w * w) - _vel[i] * 0.75f + breeze) * Mathf.Min(dt, 0.05f);
                _ang[i] += _vel[i] * Mathf.Min(dt, 0.05f);
                _tube[i].localRotation = Quaternion.Euler(_ang[i].x * Mathf.Rad2Deg, 0f, _ang[i].y * Mathf.Rad2Deg);
                if (_glow[i] > 0.02f) H.Fx.Draw(new Glow { Pos = Mid(i), Size = 0.4f, Color = new Color(1f, 0.88f, 0.6f, 0.38f * _glow[i]), Shape = GlowShape.Dot });
            }
        }

        private void Strike(int i, float power, float dir, float loud)
        {
            _vel[i] += new Vector2(-1.5f, 1.1f * dir) * power;
            if (i > 0) _vel[i - 1] += new Vector2(-0.3f, -0.2f) * power;
            if (i < N - 1) _vel[i + 1] += new Vector2(-0.3f, 0.2f) * power;
            _glow[i] = Mathf.Max(_glow[i], power);
            if (loud * power > 0.02f) Sfx.Play(SoundId.ChimeTube, 0.5f * power * loud, NookTunes.Chime(i), Pan(Mid(i)));
        }

        private void Play(int i, float power, float dir)
        {
            if (_rest[i] > 0f) return;
            _rest[i] = 0.16f;
            _last = i;
            Strike(i, power, dir, 1f);
            Vector3 p = Mid(i);
            H.Fx.Ring(p, new Color(1f, 0.82f, 0.5f, 0.16f), 0.12f, 0.6f, 0.9f);
            H.Fx.Twinkle(p - Vector3.up * WalkNookProps.ChimeLength(i) * 0.4f, new Color(1f, 0.95f, 0.75f, 0.9f), 0.16f, 0.7f);
            Rise(p, 0.05f, 2, new Color(1f, 0.93f, 0.7f, 0.8f), 0.035f, 0.25f);
        }

        /// <summary>Ống gần điểm chạm nhất (pixel), −1 = không trúng ống nào.</summary>
        private int At(Vector2 screen)
        {
            int best = -1;
            float bd = Finger * 1.1f;
            for (int i = 0; i < N; i++)
            {
                if (!Screen(_tube[i].position, out Vector2 a) || !Screen(_tube[i].TransformPoint(new Vector3(0f, -0.13f - WalkNookProps.ChimeLength(i), 0f)), out Vector2 b)) continue;
                float d = ToSegment(screen, a, b);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        protected override bool OnTap(Vector2 screen)
        {
            int i = At(screen);
            if (i >= 0) Play(i, 1f, 1f);
            else   // chạm chỗ khác: gọi 1 đợt gió, cỏ hồng dạt sóng, vài ống tự ngân
            {
                H.Gust(1f);
                Sfx.Play(SoundId.Breeze, 0.3f);
                int from = Random.Range(0, 3);
                for (int k = 0; k < 4; k++) _later.Add(new KeyValuePair<float, int>(Time.time + 0.5f + k * 0.28f, Mathf.Min(N - 1, from + k + Random.Range(0, 2))));
            }
            return true;
        }

        public override bool Grabs(Vector2 screen)
        {
            for (int i = 0; i < N; i++)
                if (Screen(_tube[i].position, out Vector2 a) && Screen(_tube[i].TransformPoint(new Vector3(0f, -0.13f - WalkNookProps.ChimeLength(i), 0f)), out Vector2 b) &&
                    ToSegment(screen, a, b) < Finger * 3f) return true;
            return false;
        }

        protected override bool OnDrag(Vector2 from, Vector2 to)
        {
            bool any = false;
            for (int i = 0; i < N; i++)
            {
                if (!Screen(_tube[i].position, out Vector2 a) || !Screen(_tube[i].TransformPoint(new Vector3(0f, -0.13f - WalkNookProps.ChimeLength(i), 0f)), out Vector2 b)) continue;
                float x = (a.x + b.x) * 0.5f, lo = Mathf.Min(a.y, b.y) - Finger * 1.5f, hi = Mathf.Max(a.y, b.y) + Finger * 1.5f, y = (from.y + to.y) * 0.5f;
                if ((from.x - x) * (to.x - x) > 0f || Mathf.Abs(to.x - from.x) < 0.5f || y < lo || y > hi) continue;
                float speed = Mathf.Abs(to.x - from.x) / Mathf.Max(1f, UnityEngine.Screen.width) / Mathf.Max(0.004f, Time.deltaTime);
                Play(i, Mathf.Clamp(0.4f + speed * 0.35f, 0.45f, 1f), Mathf.Sign(to.x - from.x));
                any = true;
            }
            return any;
        }
    }

    /// <summary>
    /// Miếu mèo đá: mỗi lần ghé thắp thêm 1 ngọn đèn đất rồi bé nhắm mắt ước. Những ngọn thắp lần trước vẫn còn cháy, đi ngoài đường buổi tối thấy đốm lửa trong rừng.
    /// </summary>
    internal sealed class LampsPlay : NookPlay
    {
        private const int N = WalkNookProps.Lamps;

        private readonly Vector3[] _wick = new Vector3[N];
        private readonly float[] _burn = new float[N], _kick = new float[N];
        private int _lit;
        private float _calm = -1f, _ring = -1f, _spark;
        private bool _done;

        public override string Invite => Before >= N ? "7 ngọn đèn vẫn còn sáng. Chạm vào nghe chuông miếu" : "Chạm để thắp một ngọn đèn cùng " + H.Name;
        public override bool Settled => _done && Since > 9f;
        public override Vector3? Gaze => World(new Vector3(Nook.Look.X, H.Map.Height(Nook.Look.X, Nook.Look.Y) + 0.55f, Nook.Look.Y));

        protected override void Build()
        {
            for (int i = 0; i < N; i++) _wick[i] = V(WalkNookProps.LampAt(H.Map, i)) + Vector3.up * 0.062f;
            _lit = Mathf.Min(N, Before);
            for (int i = 0; i < _lit; i++) _burn[i] = 1f;
            _done = _lit >= N;
        }

        protected override void Enter()
        {
            for (int i = 0; i < _lit; i++) _kick[i] = 1f + 0.15f * i;   // bé tới gần, mấy ngọn cũ bừng lên chào
            if (_lit > 0) Sfx.Play(SoundId.LampLight, 0.2f);
        }

        protected override void Step(float dt, float distance)
        {
            float t = Time.time, night = H.Night(), wet = H.Rain();
            for (int i = 0; i < N; i++)
            {
                if (i < _lit) _burn[i] = Mathf.MoveTowards(_burn[i], 1f, dt / 0.8f);
                _kick[i] = Mathf.MoveTowards(_kick[i], 0f, dt / 1.1f);
                if (_burn[i] <= 0.01f) continue;
                float f = _burn[i] * (1f + 0.55f * Mathf.Min(1f, _kick[i])) * (1f + 0.09f * Mathf.Sin(t * 11f + i * 2.1f) + 0.07f * Mathf.Sin(t * 17.3f + i)) * (1f - 0.2f * wet);
                Vector3 p = World(_wick[i]), lean = new Vector3(Mathf.Sin(t * 2.3f + i) * 0.008f, 0f, Mathf.Cos(t * 1.9f + i * 1.7f) * 0.006f);
                H.Fx.Draw(new Glow { Pos = p + Vector3.up * (0.045f * f) + lean, Size = 0.12f * f, Color = new Color(2.1f, 1.05f, 0.32f, 0.95f), Shape = GlowShape.Flame, Opacity = 0.35f });
                H.Fx.Draw(new Glow { Pos = p + Vector3.up * (0.028f * f) + lean * 0.5f, Size = 0.055f * f, Color = new Color(2.6f, 2.1f, 1.2f, 1f), Shape = GlowShape.Dot });
                H.Fx.Draw(new Glow { Pos = p + Vector3.up * 0.05f, Size = 0.75f * f, Color = new Color(1f, 0.55f, 0.2f, 0.16f + 0.2f * night), Shape = GlowShape.Dot });
                H.Fx.Draw(new Glow { Pos = p - Vector3.up * 0.045f, Size = 1.25f * f, Color = new Color(0.85f, 0.46f, 0.16f, 0.22f + 0.3f * night), Shape = GlowShape.Dot, Facing = GlowFacing.Ground });
            }
            if (_calm > 0f && (_calm -= dt) <= 0f) H.Soothe(0f);
            if (_ring > 0f && (_ring -= dt) <= 0f) Sfx.Play(SoundId.Bowl, 0.4f);
            if (!Here || _done) return;
            if ((_spark -= dt) <= 0f)   // ngọn sắp thắp lấp lánh mời chạm
            {
                _spark = 1.3f;
                H.Fx.Twinkle(World(_wick[_lit]) + Vector3.up * 0.05f, new Color(1f, 0.85f, 0.45f, 0.9f), 0.24f, 0.9f);
            }
            if (Since > 13f) Light();   // người chơi chỉ ngồi ngắm: bé tự thắp
        }

        private void Light()
        {
            Vector3 p = World(_wick[_lit]);
            _kick[_lit] = 1.6f;
            for (int i = 0; i < _lit; i++) _kick[i] = 0.7f + 0.1f * (_lit - i);
            _lit++;
            _done = true;
            Sfx.Play(SoundId.LampLight, 0.5f);
            _ring = 0.7f;
            _calm = 4.5f;
            H.Soothe(1f);
            Rise(p, 0.12f, 16, new Color(1.4f, 0.95f, 0.4f, 0.95f), 0.05f, 0.55f, 3f);
            H.Fx.Ring(p - Vector3.up * 0.04f, new Color(1f, 0.75f, 0.35f, 0.5f), 0.15f, 1.5f, 1.6f, true);
            H.Hint(H.Name + " nhắm mắt ước một điều", 4f);
            if (_lit < N) return;
            for (int i = 0; i < N; i++) Rise(World(_wick[i]), 0.1f, 9, new Color(1.5f, 1.05f, 0.45f, 0.95f), 0.055f, 0.8f, 4f);
            H.Hint("Cả 7 ngọn đèn đều sáng rồi", 4.5f);
            H.Cheer();
        }

        protected override bool OnTap(Vector2 screen)
        {
            if (!_done)
            {
                Light();
                return true;
            }
            int near = 0;
            float bd = float.MaxValue;
            for (int i = 0; i < _lit; i++)
                if (Screen(World(_wick[i]), out Vector2 s) && (s - screen).sqrMagnitude < bd)
                {
                    bd = (s - screen).sqrMagnitude;
                    near = i;
                }
            for (int i = 0; i < _lit; i++) _kick[i] = Mathf.Max(_kick[i], 1f - 0.12f * Mathf.Abs(i - near));   // lửa nhảy múa quanh ngọn vừa chạm
            Rise(World(_wick[near]), 0.05f, 5, new Color(1.4f, 0.95f, 0.4f, 0.9f), 0.04f, 0.5f);
            Sfx.Play(SoundId.Bowl, 0.3f, NookTunes.Chime(near), Pan(World(_wick[near])));
            return true;
        }

        protected override void Leave() => H.Soothe(0f);
    }

    /// <summary>Gốc cây rỗng: 11 cây nấm sáng, chạm cây nào cây đó nhún xuống, rung ra 1 nốt và nhả bào tử lấp lánh. Để yên thì bé cuộn tròn nghỉ, đom đóm bay ra.</summary>
    internal sealed class GlowPlay : NookPlay
    {
        private Transform[] _cap;
        private float[] _size, _bob, _bobV, _pulse, _rest;
        private int[] _rank;
        private float _swarm, _nap = 11f, _gazeT, _wave = -1f;
        private int _notes;
        private Vector3 _gaze;

        public override string Invite => "Chạm mấy cây nấm nghe thử";
        public override bool Settled => Touched && Since > 14f;
        public override Vector3? Gaze => _gazeT > 0f ? _gaze : (Vector3?)null;

        protected override void Build()
        {
            int n = WalkNookProps.GlowCaps;
            _cap = new Transform[n];
            _size = new float[n];
            _bob = new float[n];
            _bobV = new float[n];
            _pulse = new float[n];
            _rest = new float[n];
            _rank = new int[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 top = V(WalkNookProps.GlowCap(H.Map, i, out _size[i]));
                _cap[i] = Piece(WalkNookProps.GlowMushroom(i, _size[i]), Root, top - Vector3.up * (_size[i] * 1.05f), false);
                _cap[i].localRotation = Quaternion.Euler(0f, i * 97f, 0f);
            }
            for (int i = 0; i < n; i++)   // cây to trầm, cây nhỏ bổng
                for (int k = 0; k < n; k++)
                    if (_size[k] > _size[i] || (_size[k] == _size[i] && k < i)) _rank[i]++;
        }

        private Vector3 Top(int i) => _cap[i].TransformPoint(new Vector3(0f, _size[i] * 0.95f, 0f));

        protected override void Enter() => _notes = 0;

        protected override void Step(float dt, float distance)
        {
            float t = Time.time, night = H.Night();
            _gazeT -= dt;
            if (_wave >= 0f) _wave += dt * 2.2f;
            for (int i = 0; i < _cap.Length; i++)
            {
                _rest[i] -= dt;
                _pulse[i] = Mathf.MoveTowards(_pulse[i], 0f, dt / 1.2f);
                _bobV[i] += (-_bob[i] * 210f - _bobV[i] * 9f) * Mathf.Min(dt, 0.033f);
                _bob[i] += _bobV[i] * Mathf.Min(dt, 0.033f);
                float sq = Mathf.Clamp(_bob[i], -0.4f, 0.4f);
                _cap[i].localScale = new Vector3(1f - sq * 0.5f, 1f + sq, 1f - sq * 0.5f);
                if (_wave >= 0f && Mathf.Abs(_wave - (_cap[i].localPosition - SeatAt(1.2f)).magnitude) < 0.12f) _pulse[i] = Mathf.Max(_pulse[i], 0.6f);
                float breath = 0.8f + 0.2f * Mathf.Sin(t * 0.9f + i * 1.9f), a = (0.1f + 0.3f * night) * breath + 0.55f * _pulse[i];
                H.Fx.Draw(new Glow { Pos = Top(i) - Vector3.up * _size[i] * 0.2f, Size = _size[i] * (3.4f + 2.2f * _pulse[i]), Color = new Color(0.35f, 1f, 0.82f, a), Shape = GlowShape.Dot });
            }
            if (_wave > 5f) _wave = -1f;
            _swarm = Mathf.MoveTowards(_swarm, Here && (_notes >= 7 || (night > 0.4f && Since > 4f)) ? 1f : 0f, dt / 3f);
            if (_swarm > 0.02f) Fireflies(t);
            if (!Here || Quiet < _nap) return;   // để yên: bé nằm nghỉ trước hốc cây
            _nap = Quiet + 14f;
            H.Emote(PetEmote.Flop);
        }

        private void Fireflies(float t)
        {
            Vector3 c = SeatAt(0.9f, 0f, 0.7f);
            for (int i = 0; i < 14; i++)
            {
                float a = t * (0.35f + 0.04f * (i % 5)) * (i % 2 == 0 ? 1f : -1f) + i * 2.4f, r = 0.6f + 0.09f * i;
                Vector3 p = c + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(t * 0.7f + i * 1.3f) * 0.35f + 0.03f * i, Mathf.Sin(a) * r);
                float k = _swarm * (0.35f + 0.65f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 1.7f + i * 0.9f)), 2f));
                H.Fx.Draw(new Glow { Pos = World(p), Size = 0.26f, Color = new Color(0.75f, 0.95f, 0.25f, 0.3f * k), Shape = GlowShape.Dot });
                H.Fx.Draw(new Glow { Pos = World(p), Size = 0.055f, Color = new Color(1.6f, 1.8f, 0.6f, k), Shape = GlowShape.Dot });
            }
        }

        private void Play(int i)
        {
            if (_rest[i] > 0f) return;
            _rest[i] = 0.18f;
            _bobV[i] -= 5.2f;
            _pulse[i] = 1f;
            _notes++;
            Vector3 p = Top(i);
            _gaze = p;
            _gazeT = 2.5f;
            Sfx.Play(SoundId.GlowNote, 0.55f, NookTunes.Glow(_rank[i]), Pan(p));
            H.Fx.Ring(p - Vector3.up * (_size[i] * 0.9f), new Color(0.45f, 1f, 0.85f, 0.45f), _size[i], _size[i] * 7f, 1.2f, true);
            Rise(p, _size[i] * 0.4f, 7, new Color(0.6f, 1.2f, 0.95f, 0.9f), 0.032f, 0.3f, 2.6f);
        }

        private int At(Vector2 screen)
        {
            int best = -1;
            float bd = Finger * 1.35f;
            for (int i = 0; i < _cap.Length; i++)
                if (Screen(Top(i) - Vector3.up * (_size[i] * 0.3f), out Vector2 s) && (s - screen).magnitude < bd)
                {
                    bd = (s - screen).magnitude;
                    best = i;
                }
            return best;
        }

        protected override bool OnTap(Vector2 screen)
        {
            int i = At(screen);
            if (i >= 0) Play(i);
            else   // chạm ra ngoài: cả đám sáng lên thành làn sóng từ chỗ bé
            {
                _wave = 0f;
                Sfx.Play(SoundId.GlowNote, 0.18f, 0.5f);
            }
            _nap = 11f;
            return true;
        }

        public override bool Grabs(Vector2 screen) => At(screen) >= 0;

        protected override bool OnDrag(Vector2 from, Vector2 to)
        {
            int i = At(to);
            if (i < 0) return false;
            Play(i);
            _nap = 11f;
            return true;
        }
    }

    /// <summary>
    /// Mỏm đá mây: mỗi lần ghé đặt thêm 1 viên lên chồng đá, chồng đá cao dần theo số lần cùng nhau tới đây. Đặt xong ngồi ngắm thung lũng,
    /// chạm vào bé thì bé gọi 1 tiếng và thung lũng vọng lại.
    /// </summary>
    internal sealed class CairnPlay : NookPlay
    {
        private const float Lift = 1.25f;

        private readonly List<Transform> _stones = new List<Transform>();
        private Transform _pile, _next;
        private Vector3 _from, _to;
        private Quaternion _turn;
        private float _fly = -1f, _wobble, _echo = -1f, _spark;
        private int _echoes;
        private bool _done, _told;

        public override string Invite => _next != null ? "Chạm để đặt viên đá của hôm nay" : "Chồng đá đã đủ 7 viên. Chạm vào " + H.Name + " để gọi thung lũng";
        public override bool Settled => _done && Since > 12f;
        public override Vector3? Gaze => _fly >= 0f && _next != null ? _next.position : (Vector3?)null;

        protected override void Build()
        {
            Vector3 b = V(WalkNookProps.CairnBase(H.Map));
            _pile = new GameObject("Cairn").transform;
            _pile.SetParent(Root, false);
            _pile.localPosition = b;
            int n = Mathf.Min(WalkNookProps.Stones, Before);
            for (int i = 0; i < n; i++) _stones.Add(Stone(i));
            _done = n >= WalkNookProps.Stones;
            if (_done) return;
            _next = Stone(n);
            _to = _next.localPosition;
            _turn = _next.localRotation;
            _from = Ground(b + Side * 0.62f - Fwd * 0.12f, 0.005f) - b;
            _next.localPosition = _from;
        }

        private Transform Stone(int i)
        {
            Transform s = Piece(WalkNookProps.Stone(i), _pile, V(WalkNookProps.StoneAt(H.Map, i) - WalkNookProps.CairnBase(H.Map)));
            s.localRotation = Quaternion.Euler(0f, i * 73f, 0f);
            return s;
        }

        protected override void Step(float dt, float distance)
        {
            _wobble = Mathf.MoveTowards(_wobble, 0f, dt / 0.8f);
            _pile.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 21f) * 1.3f * _wobble, 0f, Mathf.Cos(Time.time * 18f) * 1.1f * _wobble);
            if (_fly >= 0f && _next != null) Fly(dt);
            if (_echo > 0f && (_echo -= dt) <= 0f) Echo();
            if (!Here || _done || _next == null || _fly >= 0f) return;
            if ((_spark -= dt) <= 0f)
            {
                _spark = 1.4f;
                H.Fx.Twinkle(_next.position + Vector3.up * 0.12f, new Color(1f, 0.92f, 0.7f, 0.9f), 0.26f, 0.9f);
            }
            if (Since > 13f) _fly = 0f;   // người chơi chỉ ngắm: bé tự đẩy viên đá lên
        }

        private void Fly(float dt)
        {
            _fly += dt / Lift;
            float k = Smooth(0f, 1f, _fly), drop = Mathf.Clamp01((_fly - 0.86f) / 0.14f);
            Vector3 p = Vector3.Lerp(_from, _to, k);
            p.y = Mathf.Lerp(_from.y, _to.y, k) + 0.32f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, k * 0.97f)) * (1f - drop * drop) + 0.03f * (1f - drop);
            _next.localPosition = p;
            _next.localRotation = Quaternion.Euler(0f, 70f * (1f - k), 14f * Mathf.Sin(Mathf.PI * k)) * _turn;
            if (_fly < 1f) return;
            _next.localPosition = _to;
            _next.localRotation = _turn;
            Vector3 at = _next.position;
            _stones.Add(_next);
            _next = null;
            _fly = -1f;
            _wobble = 1f;
            _done = true;
            Sfx.Play(SoundId.StoneSet, 0.6f, 1f + 0.05f * _stones.Count);
            H.Fx.Ring(at, new Color(1f, 0.96f, 0.85f, 0.4f), 0.12f, 0.8f, 0.9f, true);
            Rise(at, 0.14f, 9, new Color(1f, 0.95f, 0.8f, 0.7f), 0.045f, 0.4f);
            H.Hint(_stones.Count >= WalkNookProps.Stones ? "Đủ 7 viên rồi, chồng đá của hai đứa mình" : "Viên thứ " + _stones.Count + ". Lần sau ghé lại xếp tiếp nhé", 3.6f);
            H.Gust(0.8f);
            H.Birds();
        }

        protected override bool OnTap(Vector2 screen)
        {
            if (_next != null)
            {
                if (_fly < 0f)
                {
                    _fly = 0f;
                    Sfx.PlayVaried(SoundId.Swish, 0.12f, 0.1f);
                }
                return true;
            }
            if (!_told)
            {
                _told = true;
                H.Hint("Chạm vào " + H.Name + " để gọi thung lũng", 3f);
            }
            H.Gust(0.8f);
            Sfx.Play(SoundId.Breeze, 0.28f);
            return true;
        }

        public override bool TapPet()
        {
            if (_echo > 0f) return true;
            _told = true;
            _echoes = 0;
            _echo = 0.75f;
            PetVoicePlayer.Play(VoiceMood.Talk, 0.6f);
            Vector3 p = H.PetFeet() + Vector3.up * 0.5f + Fwd * 0.4f;
            H.Fx.Ring(p, new Color(1f, 0.97f, 0.88f, 0.4f), 0.2f, 1.6f, 1f);
            return true;
        }

        /// <summary>Thung lũng vọng lại 3 lần, mỗi lần nhỏ và xa hơn.</summary>
        private void Echo()
        {
            _echoes++;
            PetVoicePlayer.Echo(0.3f / _echoes, _echoes % 2 == 0 ? 0.5f : -0.5f);
            Vector3 p = H.PetFeet() + Vector3.up * (0.8f + 0.5f * _echoes) + Fwd * (3f + 5f * _echoes) + Side * (_echoes % 2 == 0 ? 2f : -2f);
            H.Fx.Ring(p, new Color(1f, 0.97f, 0.88f, 0.3f), 0.5f, 2.6f + _echoes, 1.4f);
            if (_echoes == 1) H.Birds();
            if (_echoes < 3) _echo = 0.8f + 0.12f * _echoes;
        }
    }

    /// <summary>
    /// Cầu ao sen: thả 1 chiếc thuyền lá, chạm mặt nước cho gợn sóng đẩy thuyền đi. Thuyền tới đóa sen nào đóa đó nở bừng, tỏa phấn vàng. Tối thì trên thuyền có mẩu nến.
    /// </summary>
    internal sealed class BoatPlay : NookPlay
    {
        private LeafBoat _boat;
        private Transform _hull;
        private readonly List<NVec2> _lotus = new List<NVec2>();
        private readonly List<float> _bloom = new List<float>();
        private float _level, _drip, _wake, _waveAt = -1f;
        private int _wave;

        public override string Invite => "Chạm mặt nước để đẩy thuyền lá";
        public override bool Settled => Touched && Since > 18f;
        public override Vector3? Gaze => _hull != null && Here ? _hull.position : (Vector3?)null;
        public override float Floor => _level;

        protected override void Build()
        {
            _level = H.Map.PondLevel;
            for (int i = 0; i < WalkNookProps.LotusCount; i++)
            {
                _lotus.Add(WalkNookProps.LotusAt(H.Map, i));
                _bloom.Add(0f);
            }
            _hull = Piece(WalkNookProps.Boat(), Root, V(WalkNookProps.BoatAt(H.Map)));
            Moor();
        }

        private void Moor()
        {
            NVec3 at = WalkNookProps.BoatAt(H.Map);
            _boat = new LeafBoat(H.Map, new NVec2(at.X, at.Z), Mathf.Atan2(Fwd.x, Fwd.z), _lotus);
        }

        protected override void Enter()
        {
            _boat.Ripple(new NVec2(Nook.At.X, Nook.At.Y), 0.8f);   // bé khều nhẹ, thuyền rời cầu
            Sfx.PlayVaried(SoundId.WaterDrop, 0.3f, 0.1f);
        }

        protected override void Leave() => Moor();

        protected override void Step(float dt, float distance)
        {
            float t = Time.time, night = H.Night();
            if (Here)
            {
                int found = _boat.Step(dt, new NVec2(Mathf.Sin(t * 0.13f), Mathf.Cos(t * 0.17f)));
                if (found >= 0) Blossom(found);
                float v = _boat.Vel.Length();
                if ((_wake -= dt * (0.5f + v * 6f)) <= 0f && v > 0.08f)
                {
                    _wake = 0.7f;
                    H.Fx.Ring(World(new Vector3(_boat.Pos.X, _level + 0.015f, _boat.Pos.Y)), new Color(0.85f, 1f, 1f, 0.2f), 0.2f, 0.75f, 1.6f, true);
                }
            }
            var p = new Vector3(_boat.Pos.X, _level + 0.008f * Mathf.Sin(t * 1.5f), _boat.Pos.Y);
            _hull.localPosition = p;
            _hull.localRotation = Quaternion.Euler(3f * Mathf.Sin(t * 1.2f), _boat.Heading * Mathf.Rad2Deg, 4f * Mathf.Sin(t * 0.9f + 1f));
            if (night > 0.15f)
            {
                float k = Smooth(0.15f, 0.5f, night), f = 1f + 0.12f * Mathf.Sin(t * 12f) * Mathf.Sin(t * 5.3f);
                Vector3 w = _hull.TransformPoint(V(WalkNookProps.BoatCandle));
                H.Fx.Draw(new Glow { Pos = w + Vector3.up * 0.02f, Size = 0.055f * f, Color = new Color(2.4f, 1.5f, 0.55f, k), Shape = GlowShape.Flame, Opacity = 0.3f });
                H.Fx.Draw(new Glow { Pos = w + Vector3.up * 0.02f, Size = 0.6f * f, Color = new Color(1f, 0.6f, 0.25f, 0.32f * k), Shape = GlowShape.Dot });
                H.Fx.Draw(new Glow { Pos = World(new Vector3(p.x, _level + 0.02f, p.z)), Size = 1.7f, Color = new Color(0.9f, 0.52f, 0.2f, 0.3f * k), Shape = GlowShape.Dot, Facing = GlowFacing.Ground });
            }
            if (_waveAt >= 0f)
            {
                float was = _waveAt;
                _waveAt += dt * 2.4f;
                for (int i = 0; i < _lotus.Count; i++)
                {
                    float d = NVec2.Distance(_lotus[i], _lotus[_wave]);
                    if (d <= was || d > _waveAt) continue;
                    _bloom[i] = 1f;
                    Rise(World(new Vector3(_lotus[i].X, _level + 0.3f, _lotus[i].Y)), 0.35f, 12, new Color(1.4f, 1.05f, 0.5f, 0.95f), 0.05f, 0.5f, 3.4f);
                    Sfx.Play(SoundId.GlowNote, 0.22f, NookTunes.Lotus(i), Pan(World(new Vector3(_lotus[i].X, _level, _lotus[i].Y))));
                }
                if (_waveAt > 14f) _waveAt = -1f;
            }
            for (int i = 0; i < _bloom.Count; i++)   // đóa sen đã nở: quầng hồng vàng dịu còn lại một lúc
            {
                _bloom[i] = Mathf.MoveTowards(_bloom[i], 0f, dt / 24f);
                if (_bloom[i] <= 0.01f) continue;
                Vector3 c = World(new Vector3(_lotus[i].X, _level + 0.35f, _lotus[i].Y));
                H.Fx.Draw(new Glow { Pos = c, Size = 1.5f, Color = new Color(1f, 0.72f, 0.7f, 0.3f * _bloom[i]), Shape = GlowShape.Dot });
                if (Random.value < dt * 5f * _bloom[i]) Rise(c, 0.35f, 1, new Color(1.3f, 1f, 0.5f, 0.9f), 0.04f, 0.25f, 3.5f);
            }
        }

        private void Blossom(int i)
        {
            _bloom[i] = 1f;
            Vector3 c = World(new Vector3(_lotus[i].X, _level + 0.3f, _lotus[i].Y));
            Rise(c, 0.35f, 22, new Color(1.4f, 1.05f, 0.5f, 0.95f), 0.05f, 0.5f, 3.4f);
            H.Fx.Ring(c - Vector3.up * 0.27f, new Color(1f, 0.8f, 0.75f, 0.5f), 0.4f, 2.6f, 2f, true);
            for (int k = 0; k < 3; k++) Sfx.Play(SoundId.GlowNote, 0.32f, NookTunes.Lotus(k));
            Sfx.Play(SoundId.Bowl, 0.22f, NookTunes.Lotus(i));
            if (_boat.Visited < WalkNookProps.LotusGoal) H.Hint(_boat.Visited == 1 ? "Thuyền tới đâu, sen nở tới đó" : "Thêm một khóm nữa thôi", 3f);
            else if (_boat.Visited == WalkNookProps.LotusGoal)   // cả ao cùng nở theo làn sóng từ khóm này
            {
                H.Hint("Cả ao sen thơm lừng", 3.5f);
                H.Cheer();
                _wave = i;
                _waveAt = 0f;
            }
        }

        private bool OnPond(Vector2 screen, out Vector3 at) =>
            OnPlane(screen, _level, out at) && new Vector2(at.x - H.Map.PondCenter.X, at.z - H.Map.PondCenter.Y).magnitude <= H.Map.PondRadius;

        public override bool Grabs(Vector2 screen) => OnPond(screen, out _);

        private bool Touch(Vector2 screen, float power, bool loud)
        {
            if (!OnPond(screen, out Vector3 at)) return false;
            _boat.Ripple(new NVec2(at.x, at.z), power);
            Vector3 w = World(at);
            H.Splash(w, 0.25f + 0.35f * power);
            H.Fx.Ring(w + Vector3.up * 0.015f, new Color(0.88f, 1f, 1f, 0.16f * power), 0.06f, 1.1f, 1.5f, true);
            if (loud) Sfx.Play(SoundId.WaterDrop, 0.4f * power, Random.Range(0.85f, 1.25f), Pan(w));
            return true;
        }

        protected override bool OnTap(Vector2 screen) => Touch(screen, 1f, true);

        protected override bool OnDrag(Vector2 from, Vector2 to)
        {
            _drip -= Time.deltaTime;
            if (_drip > 0f || (to - from).sqrMagnitude < 1f) return false;
            _drip = 0.2f;
            return Touch(to, 0.4f, true);
        }
    }

    /// <summary>Giàn hoa tím: kéo ngón tay thì cánh tử đằng cuộn theo thành dòng xoáy, chạm vào chùm hoa thì cánh rơi lả tả. Bé dõi mắt nhìn theo, thỉnh thoảng khều.</summary>
    internal sealed class PetalsPlay : NookPlay
    {
        private static readonly Color Violet = new Color(0.66f, 0.52f, 0.92f), Pale = new Color(0.93f, 0.86f, 1f);

        private float _fall, _power, _goal, _bat = 3f, _hum, _depth = 3.5f;
        private Vector3 _hand;

        public override string Invite => "Kéo tay cho cánh hoa bay theo";
        public override bool Settled => Touched && Since > 14f;
        public override bool Grabs(Vector2 screen) => true;
        public override Vector3? Gaze => _power > 0.1f ? World(_hand) : (Vector3?)null;

        protected override void Build() { }

        protected override void Step(float dt, float distance)
        {
            _fall += dt * (Here ? 2.6f : 0.9f) * (distance < 26f ? 1f : 0f);
            while (_fall >= 1f)
            {
                _fall -= 1f;
                Vector3 c = Ground(new Vector3(WalkNookProps.PergolaAt(H.Map).X, 0f, WalkNookProps.PergolaAt(H.Map).Y), Random.Range(1.6f, 2.3f));
                H.Leaves?.Burst(c + Side * Random.Range(-1.3f, 1.3f) + Fwd * Random.Range(-1.6f, 1.6f), 0.05f, 1, Violet, Pale, 0.05f, 0.038f);
            }
            if (!Here && _power <= 0f) return;
            _power = Mathf.MoveTowards(_power, Here ? _goal : 0f, dt / (_goal > _power ? 0.25f : 1.2f));
            if (H.Leaves != null)
            {
                H.Leaves.Pull = _hand;
                H.Leaves.PullPower = _power;
            }
            if (_goal <= 0f) return;
            if ((_bat -= dt) <= 0f)
            {
                _bat = Random.Range(5f, 8f);
                H.Emote(PetEmote.PawBat);
            }
        }

        protected override bool OnTap(Vector2 screen)
        {
            Vector3 at = InAir(screen, _depth);
            at.y = Mathf.Max(at.y, H.Map.Height(at.x, at.z) + 0.2f);
            H.Leaves?.Burst(at, 0.35f, 16, Violet, Pale, 0.7f, 0.042f);
            Rise(World(at), 0.3f, 5, new Color(0.95f, 0.88f, 1.1f, 0.6f), 0.04f, 0.2f);
            Sfx.PlayVaried(SoundId.BushRustle, 0.2f, 0.15f);
            H.Gust(0.5f);
            return true;
        }

        protected override bool OnDrag(Vector2 from, Vector2 to)
        {
            _hand = InAir(to, _depth);
            _hand.y = Mathf.Max(_hand.y, H.Map.Height(_hand.x, _hand.z) + 0.25f);
            _goal = 1f;
            float move = (to - from).magnitude / Mathf.Max(1f, UnityEngine.Screen.height);
            _hum -= move;
            if (_hum <= 0f && move > 0f)
            {
                _hum = 0.22f;
                H.Leaves?.Burst(_hand, 0.3f, 3, Violet, Pale, 0.35f, 0.04f);
                Sfx.Play(SoundId.Breeze, 0.12f, Random.Range(1.2f, 1.6f));
            }
            return true;
        }

        public override void Release() => _goal = 0f;

        protected override void Leave()
        {
            _goal = 0f;
            _power = 0f;
            if (H.Leaves != null) H.Leaves.PullPower = 0f;
        }
    }
}
