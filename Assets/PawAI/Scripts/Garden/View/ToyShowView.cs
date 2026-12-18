using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Đồ chơi 1 lần ở quầy hàng (Dat 18/12): hộp pháo hoa đặt trên cỏ, châm ngòi xèo xèo rồi bắn từng quả (vệt sáng vút lên, nổ bung
    /// thành chùm sao nhiều màu, tàn lửa rơi lấp lánh, tiếng nổ đùng), hoặc đèn trời phồng lên rồi bay chầm chậm lên trời lắc lư.
    /// Model: <c>Resources/Garden/Props/Shop_FireworksSmall|Shop_FireworksBig|Shop_SkyLantern</c> (.glb / .fbx). Chưa có file thì dựng
    /// hộp / đèn bằng khối đơn giản. Mỗi tiếng nổ tăng <see cref="Bangs"/> để tập tính của bé (GardenHabits.Show) giật mình / reo theo.
    /// </summary>
    public sealed class ToyShowView : MonoBehaviour
    {
        private const float Fuse = 1.6f, Tail = 2.6f, LanternLife = 15f;

        private static readonly Color[] Palette =
        {
            new Color(3.2f, 0.9f, 0.6f), new Color(3.0f, 2.4f, 0.6f), new Color(0.7f, 2.6f, 1.2f),
            new Color(0.8f, 1.6f, 3.4f), new Color(2.6f, 0.9f, 3.0f), new Color(3.0f, 3.0f, 3.0f),
        };

        private struct Rocket
        {
            public Vector3 Pos, Vel;
            public float Age;
            public bool Live;
            public Color Color;
        }

        private GlowFx _fx;
        private ShopGood _good;
        private Transform _box, _fuse, _lantern, _flame;
        private Rocket[] _rockets;
        private int _launched;
        private float _t, _interval, _trailAcc, _endAt = -1f;
        private bool _big, _lanternShow;
        private Vector3 _drift;

        /// <summary>Chỗ đặt hộp pháo hoa / đèn trời (trên mặt đất).</summary>
        public Vector3 At { get; private set; }

        /// <summary>Số tiếng nổ đã có (bé nghe từng tiếng).</summary>
        public int Bangs { get; private set; }

        /// <summary>Tiếng nổ vừa rồi to cỡ nào (0..1): pháo lớn to hơn.</summary>
        public float LastBang { get; private set; }

        /// <summary>Màn diễn dài bao lâu (giây, tính cả lúc châm ngòi và tàn lửa rơi).</summary>
        public float Seconds { get; private set; }

        /// <summary>Đã bắn hết / đèn đã bay khuất.</summary>
        public bool Finished => _t >= Seconds;

        /// <summary>Đặt hộp pháo / đèn trời ở `at` rồi diễn. rockets = số quả bắn lên (đèn trời: 1).</summary>
        public static ToyShowView Play(Transform parent, ShopGood good, Vector3 at, int rockets)
        {
            var go = new GameObject("ToyShow_" + good);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            ToyShowView v = go.AddComponent<ToyShowView>();
            v.Setup(good, at, Mathf.Max(1, rockets));
            return v;
        }

        private void Setup(ShopGood good, Vector3 at, int rockets)
        {
            _good = good;
            At = at;
            _fx = GlowFx.Create(transform, 1600);
            _lanternShow = good == ShopGood.SkyLantern;
            if (_lanternShow)
            {
                BuildLantern();
                Seconds = LanternLife;
                _drift = new Vector3(Random.Range(-0.25f, 0.25f), 0f, Random.Range(-0.15f, 0.1f));
                Sfx.PlayVaried(SoundId.Chime, 0.4f);
                return;
            }
            _big = good == ShopGood.FireworksBig;
            _rockets = new Rocket[rockets];
            _interval = _big ? 0.72f : 1.1f;
            Seconds = Fuse + (rockets - 1) * _interval + 1.2f + Tail;
            BuildBox();
            Sfx.PlayVaried(SoundId.Scratch, 0.35f);   // quẹt diêm châm ngòi
        }

        // ------------------------------------------------------------------ dựng hình

        private void BuildBox()
        {
            _box = Prim.Group(transform, "Box");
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

        private void BuildLantern()
        {
            _lantern = Prim.Group(transform, "Lantern", new Vector3(0f, 0.25f, 0f));
            _lantern.localScale = new Vector3(1f, 0.25f, 1f);   // giấy còn xẹp, phồng dần lên
            if (PropModels.Mount(ShopCatalog.Of(_good).Slot, _lantern) is PropMount m)
            {
                _flame = m.Part("Flame");
                if (_flame == null)
                {
                    _flame = Prim.Group(_lantern, "Flame");
                    _flame.localPosition = new Vector3(0f, m.Min.y + m.Height * 0.15f, 0f);
                }
                return;
            }
            // chưa có model: lồng giấy cam (thân trụ, đỉnh tròn), vành tre dưới đáy, ngọn lửa sáng bên trong
            Prim.Make(PrimitiveType.Cylinder, _lantern, new Vector3(0f, 0.02f, 0f), new Vector3(0.34f, 0.2f, 0.34f), Prim.Hex("#F4A04A"), smoothness: 0.1f);
            Prim.Make(PrimitiveType.Sphere, _lantern, new Vector3(0f, 0.2f, 0f), new Vector3(0.34f, 0.2f, 0.34f), Prim.Hex("#F6B160"), smoothness: 0.1f);
            Prim.Make(PrimitiveType.Cylinder, _lantern, new Vector3(0f, -0.18f, 0f), new Vector3(0.3f, 0.008f, 0.3f), Prim.Hex("#8A6A3E"));
            _flame = Prim.Group(_lantern, "Flame", new Vector3(0f, -0.12f, 0f));
            GameObject core = Prim.Make(PrimitiveType.Sphere, _flame, Vector3.zero, Vector3.one * 0.07f, Color.white);
            core.GetComponent<Renderer>().sharedMaterial = MaterialFactory.Glow(new Color(3.2f, 1.8f, 0.6f));
        }

        // ------------------------------------------------------------------ mỗi frame

        private void Update()
        {
            float dt = Time.deltaTime;
            _t += dt;
            if (_lanternShow) TickLantern(dt);
            else TickFireworks(dt);
            if (_endAt < 0f && Finished) _endAt = _t;
            if (_endAt >= 0f && _t - _endAt > 2.5f) Destroy(gameObject);   // đợi tàn lửa / hạt sáng tắt hết rồi mới dọn
        }

        private void TickFireworks(float dt)
        {
            if (_fuse != null && _launched < _rockets.Length && Rate(ref _trailAcc, 26f, dt) > 0)   // ngòi xèo xèo tóe lửa
                _fx.Burst(_fuse.position, new Color(3f, 2f, 0.7f), 2, 1.1f, 0.035f, 0.28f, new Color(1.2f, 0.4f, 0.1f), 2f, 1f, true);
            float first = Fuse;
            while (_launched < _rockets.Length && _t >= first + _launched * _interval) Launch(_launched++);
            for (int i = 0; i < _rockets.Length; i++)
            {
                if (!_rockets[i].Live) continue;
                ref Rocket r = ref _rockets[i];
                r.Age += dt;
                r.Vel += Vector3.down * 7.5f * dt;
                r.Pos += r.Vel * dt;
                _fx.Emit(new Glow   // vệt đuôi vút lên
                {
                    Pos = r.Pos, Vel = -r.Vel * 0.06f + Random.insideUnitSphere * 0.15f,
                    Color = new Color(3f, 2.2f, 1f), EndColor = new Color(1f, 0.35f, 0.1f),
                    Size = 0.06f, EndSize = 0f, Life = 0.4f, Gravity = 0.6f, Drag = 1f, Shape = GlowShape.Dot,
                });
                if (r.Vel.y < 1.2f || r.Age > 1.25f) Explode(ref r);
            }
            if (_box != null && Finished)   // bắn xong: hộp xì khói rồi thu nhỏ dần
            {
                float k = Mathf.Clamp01(1f - (_t - Seconds) / 1.2f);
                _box.localScale = Vector3.one * k;
            }
            else if (_box != null && _launched >= _rockets.Length && Rate(ref _trailAcc, 3f, dt) > 0)
                _fx.Emit(new Glow
                {
                    Pos = _box.position + Vector3.up * 0.35f, Vel = new Vector3(0f, 0.5f, 0f) + Random.insideUnitSphere * 0.1f,
                    Color = new Color(0.55f, 0.55f, 0.58f, 1f), EndColor = new Color(0.4f, 0.4f, 0.42f, 0f),
                    Size = 0.18f, EndSize = 0.55f, Life = 1.6f, Shape = GlowShape.Smoke, Opacity = 0.5f, Drag = 0.6f,
                });
        }

        private void Launch(int i)
        {
            Vector3 from = _fuse != null ? _fuse.position : At + Vector3.up * 0.3f;
            float spread = _big ? 1.3f : 0.8f;
            _rockets[i] = new Rocket
            {
                Pos = from,
                Vel = new Vector3(Random.Range(-spread, spread), Random.Range(8.8f, 10.4f), Random.Range(-spread * 0.6f, spread * 0.3f)),
                Live = true,
                Color = Palette[Random.Range(0, Palette.Length)],
            };
            _fx.Flash(from, new Color(3f, 2.2f, 1f), 0.35f, 0.12f);
            Sfx.PlayVaried(SoundId.WhooshQuick, 0.32f);   // vút
        }

        private void Explode(ref Rocket r)
        {
            r.Live = false;
            Color c = r.Color, second = Palette[Random.Range(0, Palette.Length)];
            int n = _big ? 110 : 70;
            float speed = _big ? 5.2f : 4.2f;
            _fx.Flash(r.Pos, c * 1.3f, _big ? 2.4f : 1.7f, 0.18f);
            _fx.Burst(r.Pos, c, n, speed, 0.11f, 1.5f, c * 0.25f, 1.4f, 1.1f, true);   // chùm tia bung tròn
            _fx.Burst(r.Pos, second, n / 3, speed * 0.55f, 0.08f, 1.1f, second * 0.3f, 1f, 1.4f);   // lõi màu khác
            _fx.Burst(r.Pos, new Color(3f, 2.8f, 2f), n / 4, speed * 0.8f, 0.04f, 2.2f, new Color(0.9f, 0.4f, 0.1f), 2.4f, 0.9f, false, GlowShape.Spark);   // tàn lửa rơi lấp lánh
            _fx.Ring(r.Pos, c * 0.8f, 0.3f, _big ? 5.5f : 4f, 0.45f);
            LastBang = _big ? 1f : 0.7f;
            Bangs++;
            Sfx.Play(SoundId.Boom, _big ? 0.5f : 0.38f, Random.Range(0.85f, 1.15f));
            Sfx.PlayVaried(SoundId.Pop, 0.22f, 0.2f);   // lách tách
        }

        private void TickLantern(float dt)
        {
            if (_lantern == null) return;
            const float inflate = 1.8f;
            float k = Mathf.Clamp01(_t / inflate);
            float fade = Mathf.Clamp01((Seconds - _t) / 2.2f);
            _lantern.localScale = new Vector3(1f, Mathf.Lerp(0.25f, 1f, Mathf.SmoothStep(0f, 1f, k)), 1f) * fade;
            if (_t > inflate)
            {
                if (Bangs == 0)   // rời tay bay lên: bé ngước nhìn theo
                {
                    Bangs = 1;
                    LastBang = 0f;
                    Sfx.PlayVaried(SoundId.Chime, 0.3f);
                }
                float up = Mathf.Min(0.75f, (_t - inflate) * 0.5f);
                float sway = Mathf.Sin(_t * 1.3f) * 0.25f;
                _lantern.position += (Vector3.up * up + _drift + new Vector3(sway, 0f, 0f) * 0.3f) * dt;
                _lantern.localRotation = Quaternion.Euler(Mathf.Sin(_t * 1.7f) * 6f, 0f, Mathf.Cos(_t * 1.4f) * 6f);
            }
            if (_flame != null && Rate(ref _trailAcc, 9f, dt) > 0)   // ánh lửa ấm hắt ra lớp giấy
                _fx.Emit(new Glow
                {
                    Pos = _flame.position + Random.insideUnitSphere * 0.06f, Vel = Vector3.up * 0.1f,
                    Color = new Color(2.6f, 1.3f, 0.4f) * fade, EndColor = new Color(1.2f, 0.4f, 0.1f, 0f),
                    Size = 0.5f, EndSize = 0.7f, Life = 0.5f, Shape = GlowShape.Dot,
                });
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
