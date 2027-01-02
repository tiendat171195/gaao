using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;
using NVec3 = System.Numerics.Vector3;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Đồ chơi 1 lần ở quầy hàng (Dat 18/12; pháo hoa làm lại + điều ước 26/12). Luật + hình học ở <see cref="FireworkShow"/> / <see cref="SkyStage"/>.
    ///  * Pháo hoa: hộp đặt trên vòng lát đá, ngòi xèo xèo, từng quả vút lên có đuôi lửa rồi nổ, mỗi quả một kiểu (cúc, liễu, cọ, sao Thổ, lách tách,
    ///    trái tim), quả chốt là dấu chân mèo. Mỗi tia là 1 dải có đuôi thật (<see cref="GlowFx.DrawComet"/>), khói vương lại, 1 đèn điểm hắt màu
    ///    pháo xuống cỏ, cây, bé.
    ///  * Đèn trời (ToyShowView.Lantern): phồng lên, lơ lửng cho đọc điều ước, bay lên rồi hóa thành ngôi sao.
    /// Model: <c>Resources/Garden/Props/Shop_FireworksSmall|Shop_FireworksBig|Shop_SkyLantern</c>. Chưa có file thì dựng bằng khối đơn giản.
    /// Mỗi tiếng nổ tăng <see cref="Bangs"/> để tập tính của bé (GardenHabits.Show) giật mình / reo theo.
    /// </summary>
    public sealed partial class ToyShowView : MonoBehaviour
    {
        private sealed class Shell
        {
            public ShellPlan Plan;
            public Vector3 From, Burst;
            public readonly List<ShellStar> Stars = new List<ShellStar>();
            public bool Launched, Exploded;
            public float Trail, Wobble, Yaw;
            public int Popped;
        }

        private GlowFx _fx;
        private ShopGood _good;
        private Transform _box, _fuse;
        private readonly List<Shell> _shells = new List<Shell>();
        private System.Random _rng;
        private Light _glow;
        private Color _glowColor;
        private float _glowPower, _t, _fuseAcc, _smokeAcc, _endAt = -1f;
        private bool _big, _lanternShow, _low;
        private Vector3 _right, _away;

        /// <summary>Chỗ đặt hộp pháo hoa / đèn trời (trên mặt đất).</summary>
        public Vector3 At { get; private set; }

        /// <summary>Số tiếng nổ đã có (bé nghe từng tiếng).</summary>
        public int Bangs { get; private set; }

        /// <summary>Tiếng nổ vừa rồi to cỡ nào (0..1): pháo lớn to hơn. Đèn trời: 0.</summary>
        public float LastBang { get; private set; }

        /// <summary>Màn diễn dài bao lâu (giây, tính cả lúc châm ngòi và tàn lửa rơi).</summary>
        public float Seconds { get; private set; }

        /// <summary>Đã bắn hết / đèn đã bay khuất.</summary>
        public bool Finished => _t >= Seconds;

        /// <summary>Đây là thả đèn trời (không có tiếng nổ).</summary>
        public bool IsLantern => _lanternShow;

        /// <summary>Bé nên ngước nhìn chỗ nào lúc này: quả đang bay / đang nổ, hoặc chiếc đèn.</summary>
        public Vector3 LookAt { get; private set; }

        /// <summary>Đặt hộp pháo / đèn trời ở `at` rồi diễn. rockets = số quả bắn lên (đèn trời: 1); wish = điều ước ghi trên đèn (rỗng = đèn trơn).</summary>
        /// waitForPet = hộp đặt sẵn đó, chờ <see cref="Light"/> rồi mới châm ngòi (bé chạy vào chỗ đã); quá WaitLimit giây thì tự châm.
        public static ToyShowView Play(Transform parent, ShopGood good, Vector3 at, int rockets, string wish = "", bool waitForPet = false)
        {
            var go = new GameObject("ToyShow_" + good);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            ToyShowView v = go.AddComponent<ToyShowView>();
            v._waiting = waitForPet;
            v.Setup(good, at, Mathf.Max(1, rockets), wish);
            return v;
        }

        private void Setup(ShopGood good, Vector3 at, int rockets, string wish)
        {
            _good = good;
            At = at;
            LookAt = at + Vector3.up;
            _right = new Vector3(SkyStage.Right.X, 0f, SkyStage.Right.Y);
            _away = new Vector3(SkyStage.Away.X, 0f, SkyStage.Away.Y);
            _low = SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize < 3500;   // máy yếu: bớt nửa số tia
            _rng = new System.Random(Random.Range(0, int.MaxValue));
            _fx = GlowFx.Create(transform, 1600);
            _glow = new GameObject("ShowLight").AddComponent<Light>();
            _glow.transform.SetParent(transform, false);
            _glow.type = LightType.Point;
            _glow.shadows = LightShadows.None;
            _glow.intensity = 0f;
            _glow.enabled = false;
            _lanternShow = good == ShopGood.SkyLantern;
            if (_lanternShow)
            {
                Seconds = SkyStage.LanternSeconds;
                BuildLantern(wish);
                Sfx.Play(SoundId.Sparkle, 0.45f);
                return;
            }
            _big = good == ShopGood.FireworksBig;
            List<ShellPlan> plan = FireworkShow.Plan(_big, rockets, _rng);
            foreach (ShellPlan p in plan) _shells.Add(new Shell { Plan = p, Burst = Stage(p.Burst), Wobble = Random.Range(0f, 6.28f) });
            Seconds = FireworkShow.SecondsOf(plan);
            _glow.range = 34f;
            BuildBox();
            if (!_waiting) Sfx.Play(SoundId.Fuse, 0.55f);   // quẹt diêm châm ngòi
        }

        private const float WaitLimit = 7f;

        private bool _waiting;
        private float _waited;

        /// <summary>Màn diễn đang ở giây nào (0 = vừa châm ngòi).</summary>
        public float T => _t;

        /// <summary>Châm ngòi / thắp đèn (bé đã vào chỗ). Gọi nhiều lần không sao.</summary>
        public void Light()
        {
            if (!_waiting) return;
            _waiting = false;
            if (!_lanternShow) Sfx.Play(SoundId.Fuse, 0.55f);
        }

        /// <summary>Tọa độ sân khấu (sang phải, lên cao, ra xa) → thế giới.</summary>
        private Vector3 Stage(NVec3 p) => At + _right * p.X + Vector3.up * p.Y + _away * p.Z;

        private void BuildBox()
        {
            _box = Prim.Group(transform, "Box");
            _box.localRotation = Quaternion.Euler(0f, SkyStage.Yaw, 0f);
            string slot = ShopCatalog.Of(_good).Slot;
            if (PropModels.Mount(slot, _box) is PropMount m)
            {
                _fuse = m.Part("Fuse");
                if (_fuse == null)
                {
                    _fuse = Prim.Group(_box, "Fuse");
                    _fuse.localPosition = new Vector3(0f, m.Height, 0f);
                }
                return;
            }
            // chưa có model: hộp giấy đỏ viền vàng, nắp lỗ ống pháo, ngòi xoắn trên nắp
            float w = _big ? 0.46f : 0.3f, h = _big ? 0.42f : 0.3f;
            Color red = Prim.Hex("#D8343A"), gold = Prim.Hex("#F2C84B");
            Prim.Make(PrimitiveType.Cube, _box, new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, w * 0.85f), red, smoothness: 0.35f);
            Prim.Make(PrimitiveType.Cube, _box, new Vector3(0f, h * 0.55f, 0f), new Vector3(w * 1.02f, h * 0.14f, w * 0.87f), gold, smoothness: 0.5f);
            int tubes = _big ? 3 : 2;
            for (int x = 0; x < tubes; x++)
            for (int z = 0; z < 2; z++)
            {
                float px = (x - (tubes - 1) * 0.5f) * (w / tubes), pz = (z - 0.5f) * w * 0.4f;
                Prim.Make(PrimitiveType.Cylinder, _box, new Vector3(px, h + 0.005f, pz), new Vector3(w * 0.22f, 0.01f, w * 0.22f), Prim.Hex("#3A2420"));
            }
            _fuse = Prim.Group(_box, "Fuse", new Vector3(w * 0.42f, h + 0.06f, 0f));
            Prim.Make(PrimitiveType.Cylinder, _fuse, new Vector3(0f, -0.03f, 0f), new Vector3(0.018f, 0.06f, 0.018f), Prim.Hex("#5B4636"));
        }

        // ------------------------------------------------------------------ mỗi frame

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_waiting && (_waited += dt) > WaitLimit) Light();
            if (!_waiting) _t += dt;
            if (_lanternShow) TickLantern(dt);
            else TickFireworks(dt);
            TickGlow(dt);
            if (_endAt < 0f && Finished) _endAt = _t;
            if (_endAt >= 0f && _t - _endAt > 2.5f) Destroy(gameObject);   // đợi khói / hạt sáng tắt hết rồi mới dọn
        }

        private void TickFireworks(float dt)
        {
            Vector3 mouth = _fuse != null ? _fuse.position : At + Vector3.up * 0.3f;
            bool more = false;
            foreach (Shell s in _shells)
            {
                if (!s.Launched)
                {
                    more = true;
                    if (_t < s.Plan.LaunchAt) continue;
                    Launch(s, mouth);
                }
                float u = (_t - s.Plan.LaunchAt) / s.Plan.Flight;
                if (u < 1f) Climb(s, u, dt);
                else
                {
                    if (!s.Exploded) Explode(s);
                    DrawStars(s, _t - s.Plan.BurstAt);
                }
            }
            DropEmbers(dt);
            if (more && !_waiting && Rate(ref _fuseAcc, _t < FireworkShow.Fuse ? 34f : 12f, dt) is int n && n > 0)   // ngòi xèo xèo tóe lửa
            {
                _fx.Burst(mouth, new Color(3f, 2f, 0.7f), n * 2, 1.3f, 0.035f, 0.32f, new Color(1.2f, 0.4f, 0.1f), 2.2f, 1f, true);
                _fx.Flash(mouth, new Color(2.6f, 1.5f, 0.5f) * Random.Range(0.4f, 0.9f), 0.32f, 0.08f);
                if (_t < FireworkShow.Fuse) Shine(mouth + Vector3.up * 0.3f, new Color(1f, 0.62f, 0.25f), 0.7f);
            }
            if (_box != null && Finished) _box.localScale = Vector3.one * Mathf.Clamp01(1f - (_t - Seconds) / 1.2f);   // bắn xong: hộp rỗng thu nhỏ dần
            else if (_box != null && !more && Rate(ref _smokeAcc, 3f, dt) > 0) Smoke(mouth, 0.16f, 0.5f, 1.6f, new Vector3(0f, 0.5f, 0f), new Color(0.3f, 0.3f, 0.34f), 0.35f);
        }

        private float _emberFall = 9f, _emberDrop;
        private Vector3 _emberAt;

        /// <summary>Sau mỗi tiếng nổ, một nhúm tàn lửa rơi lả tả xuống cỏ gần hộp pháo: chỗ bé lao tới vồ (ShowPlaces.Ember).</summary>
        private void DropEmbers(float dt)
        {
            if ((_emberFall += dt) > 1.5f) return;
            for (int n = Rate(ref _emberDrop, 16f, dt); n > 0; n--)
                _fx.Emit(new Glow
                {
                    Pos = _emberAt + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(1.6f, 2.6f), Random.Range(-0.5f, 0.5f)), Vel = new Vector3(Random.Range(-0.15f, 0.15f), -0.9f, Random.Range(-0.15f, 0.15f)),
                    Color = new Color(3f, 1.7f, 0.5f), EndColor = new Color(1.3f, 0.35f, 0.08f), Size = 0.07f, EndSize = 0.03f, Life = Random.Range(1.3f, 1.9f), Drag = 0.3f, Gravity = 0.25f, Shape = GlowShape.Dot,
                });
        }

        private void Launch(Shell s, Vector3 mouth)
        {
            s.Launched = true;
            s.From = mouth;
            _fx.Flash(mouth + Vector3.up * 0.2f - _away * 0.4f, new Color(3f, 2.2f, 1f), 0.8f, 0.14f);
            for (int i = 0; i < 4; i++) Smoke(mouth, 0.14f, 0.6f, 0.9f, new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(0.1f, 0.6f), Random.Range(-0.7f, 0.7f)), new Color(0.42f, 0.38f, 0.36f), 0.4f);
            Shine(mouth + Vector3.up * 0.5f, new Color(1f, 0.7f, 0.35f), 2.5f);
            Sfx.Play(SoundId.Throw, 0.4f, 1.2f);   // vút
        }

        private Vector3 PathAt(Shell s, float u)
        {
            float k = FireworkShow.Climb(u);
            Vector3 p = Vector3.LerpUnclamped(s.From, s.Burst, k);
            p.y = Mathf.Lerp(s.From.y, s.Burst.y, Mathf.Pow(Mathf.Clamp01(k), 0.85f));   // lên dốc trước, ngả ra xa sau
            return p + _right * (Mathf.Sin(u * 9f + s.Wobble) * 0.09f * u);
        }

        /// <summary>Quả đang bay: đầu trắng nóng, đuôi vàng dài, tàn đuôi rơi lả tả.</summary>
        private void Climb(Shell s, float u, float dt)
        {
            Vector3 head = PathAt(s, u);
            LookAt = head;
            float fade = 1f - 0.55f * u;
            _fx.DrawComet(head, PathAt(s, Mathf.Max(0f, u - 0.1f)), PathAt(s, Mathf.Max(0f, u - 0.26f)), 0.2f, new Color(3f, 2.3f, 1.2f, fade), new Color(2f, 0.7f, 0.15f, fade * 0.5f));
            _fx.Draw(new Glow { Pos = head, Size = 0.3f, Color = new Color(3f, 2.7f, 2f, fade), Shape = GlowShape.Dot });
            for (int n = Rate(ref s.Trail, 42f, dt); n > 0; n--)
                _fx.Emit(new Glow
                {
                    Pos = head + Random.insideUnitSphere * 0.05f, Vel = Random.insideUnitSphere * 0.35f, Color = new Color(2.8f, 1.7f, 0.6f), EndColor = new Color(1f, 0.3f, 0.06f),
                    Size = 0.055f, EndSize = 0.01f, Life = Random.Range(0.35f, 0.75f), Gravity = 1.1f, Drag = 1.5f, Shape = GlowShape.Dot,
                });
        }

        private void Explode(Shell s)
        {
            s.Exploded = true;
            ShellPlan p = s.Plan;
            Camera cam = Camera.main;
            Vector3 r = cam != null ? cam.transform.right : _right, up = cam != null ? cam.transform.up : Vector3.up;
            s.Yaw = ViewYaw();
            FireworkShow.Stars(p, new NVec3(r.x, r.y, r.z), new NVec3(up.x, up.y, up.z), _rng, s.Stars);
            Color c = C(p.Main);
            LookAt = s.Burst;
            _fx.Flash(s.Burst, new Color(3.2f, 3f, 2.7f), p.Radius * 0.9f, 0.1f);                                                   // chớp trắng
            _fx.Emit(new Glow { Pos = s.Burst, Color = c * 0.3f, EndColor = c * 0.05f, Size = p.Radius * 1.4f, EndSize = p.Radius * 2.7f, Life = 0.75f, Shape = GlowShape.Dot });   // quầng màu loang trong không khí
            for (int i = 0; i < (_low ? 2 : 5); i++)   // khói vương lại, ngả nhẹ màu pháo
                Smoke(s.Burst + Random.insideUnitSphere * (p.Radius * 0.35f), p.Radius * 0.5f, p.Radius * 1.25f, 3.2f, new Vector3(0.35f, 0.08f, 0f) + Random.insideUnitSphere * 0.2f,
                      Color.Lerp(new Color(0.16f, 0.17f, 0.22f), c * 0.12f, 0.5f), 0.26f);
            Shine(s.Burst - Vector3.up * 2f - _away * 3f, Color.Lerp(c, new Color(3f, 3f, 3f), 0.22f), _big ? 50f : 42f);
            LastBang = _big ? 1f : 0.7f;
            Bangs++;
            _emberFall = 0f;
            _emberAt = ShowPlaces.Ember(Bangs).ToGarden();
            Sfx.Play(SoundId.Firework, _big ? 0.6f : 0.45f, Random.Range(0.88f, 1.12f));
        }

        private static float ViewYaw()
        {
            Camera cam = Camera.main;
            if (cam == null) return SkyStage.Yaw;
            Vector3 r = cam.transform.right;
            return Mathf.Atan2(-r.z, r.x) * Mathf.Rad2Deg;
        }

        /// <summary>Vẽ mọi tia của quả đang nở (vị trí tính thẳng từ công thức, không phải mô phỏng từng hạt).</summary>
        private void DrawStars(Shell s, float age)
        {
            ShellPlan p = s.Plan;
            if (age > FireworkShow.LifeOf(p.Kind)) return;
            bool shape = p.Kind == ShellKind.Heart || p.Kind == ShellKind.Paw;
            Quaternion turn = shape ? Quaternion.Euler(0f, ViewYaw() - s.Yaw, 0f) : Quaternion.identity;   // tim, dấu chân luôn quay mặt về máy: máy đổi góc giữa chừng vẫn đọc ra hình
            int step = _low && !shape ? 2 : 1, flick = (int)(_t * 16f), popped = 0;
            for (int i = 0; i < s.Stars.Count; i += step)
            {
                ShellStar q = s.Stars[i];
                float k = age / q.Life, g = FireworkShow.Glow(k);
                if (g > 0.01f)
                {
                    Vector3 head = s.Burst + turn * V(FireworkShow.At(q, p.Radius, age));
                    Color c = C(FireworkShow.Tint(q, k)), cold = c * 0.45f;
                    c.a = g;
                    cold.a = g * 0.8f;
                    float tail = Mathf.Min(age, q.Tail);
                    Vector3 mid = s.Burst + turn * V(FireworkShow.At(q, p.Radius, age - tail * 0.45f)), end = s.Burst + turn * V(FireworkShow.At(q, p.Radius, age - tail));
                    _fx.DrawComet(head, mid, end, q.Width, c, cold);
                    _fx.Draw(new Glow { Pos = head, Size = q.Head, Color = c, Shape = GlowShape.Dot });
                    if (q.Glitter && k > 0.18f && Hash(i, flick) > 0.72f)   // lấp lánh dọc đuôi
                    {
                        Vector3 at = Vector3.Lerp(mid, end, Hash(i, flick + 7));
                        _fx.Draw(new Glow { Pos = at, Size = 0.34f, Color = new Color(3f, 2.5f, 1.5f, Mathf.Min(1f, g * 1.4f)), Shape = GlowShape.Star, Angle = Hash(i, flick + 3) * 90f });
                    }
                }
                if (q.Pop <= 0f || age < q.Pop) continue;
                popped++;
                float since = age - q.Pop;
                if (since > 0.16f) continue;   // lách tách: chớp sao trắng tại chỗ tia vừa tắt
                Vector3 pop = s.Burst + turn * V(FireworkShow.At(q, p.Radius, q.Pop));
                _fx.Draw(new Glow { Pos = pop, Size = 0.75f * (1f - since * 3f), Color = new Color(3.2f, 3f, 2.6f), Shape = GlowShape.Star, Angle = Hash(i, 5) * 90f });
            }
            if (popped / 14 > s.Popped)
            {
                s.Popped = popped / 14;
                Sfx.Play(SoundId.Sparkle, 0.22f, Random.Range(1.3f, 1.7f));
            }
        }

        // ------------------------------------------------------------------ đồ dùng chung

        /// <summary>Đèn điểm hắt màu xuống cỏ, cây, bé: 1 đèn cho cả màn, quả nào nổ sau thì đèn nhảy tới đó rồi tắt dần.</summary>
        private void Shine(Vector3 at, Color color, float power)
        {
            if (power < _glowPower * 0.8f) return;
            _glow.transform.position = at;
            _glowColor = GlowFx.Hdr(color, 1f / Mathf.Max(0.01f, Mathf.Max(color.r, Mathf.Max(color.g, color.b))));
            _glowPower = power;
        }

        private void TickGlow(float dt)
        {
            if (!_lanternShow) _glowPower *= Mathf.Exp(-2.6f * dt);
            bool on = _glowPower > 0.04f;
            if (_glow.enabled != on) _glow.enabled = on;
            if (!on) return;
            _glow.color = _glowColor;
            _glow.intensity = _glowPower;
        }

        private void Smoke(Vector3 at, float from, float to, float life, Vector3 vel, Color color, float opacity)
        {
            Color end = color;
            end.a = 0f;
            _fx.Emit(new Glow { Pos = at, Vel = vel, Color = color, EndColor = end, Size = from, EndSize = to, Life = life, FadeIn = 0.12f, Shape = GlowShape.Smoke, Opacity = opacity, Drag = 0.6f, Angle = Random.Range(0f, 360f), Spin = Random.Range(-8f, 8f) });
        }

        private static Vector3 V(NVec3 v) => new Vector3(v.X, v.Y, v.Z);

        private static Color C(Rgb c) => new Color(c.R, c.G, c.B);

        private static float Hash(int a, int b)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        private static int Rate(ref float acc, float perSecond, float dt)
        {
            acc += perSecond * dt;
            int n = (int)acc;
            acc -= n;
            return n > 12 ? 12 : n;
        }
    }
}
