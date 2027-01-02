using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;
using NVec3 = System.Numerics.Vector3;
using Random = UnityEngine.Random;

namespace PawAI.Walk.View
{
    /// <summary>
    /// Sự sống trên đường đi dạo (23/12, Dat: "thật hơn"): đàn chim nhỏ mổ hạt giữa đường, bé tới gần thì vụt bay; bướm quanh mấy khóm hoa phía trước; ao sen có
    /// cá koi, nhà vịt, chuồn chuồn; suối có chuồn chuồn; đàn cò trắng lượn trên hồ thung lũng; tối và mưa thì ếch kêu ngoài ao. Chỉ là cảnh, không phải khoảnh
    /// khắc, không ghi sổ. Đường bay, đường bơi đều là C# thuần (WalkFlock, KoiPond, DuckFamily, ButterflyFlight, DragonflyFlight). Toạ độ trong cảnh đi dạo.
    /// </summary>
    public sealed class WalkLife : MonoBehaviour
    {
        public const int MaxButterflies = 6;

        private const float PondReach = 36f, BirdReach = 30f;

        private sealed class Band
        {
            public WalkFlock Flock;
            public BirdBody[] Bodies;
            public float Since;
        }

        private sealed class Flutter
        {
            public ButterflyFlight Flight;
            public Vector2 Home;
            public List<NVec3> Flowers;
            public int Kind;
            public float Size;
        }

        private Transform _stage;
        private WalkMap _map;
        private WalkSkyView _sky;
        private WalkRipples _ripples;
        private bool _low;

        private readonly List<Band> _bands = new List<Band>();
        private readonly List<float> _places = new List<float>();
        private readonly List<BirdBody> _free = new List<BirdBody>();
        private Material _feather;
        private SceneryRng _rnd;
        private int _edge = -1, _seed;

        private readonly List<Flutter> _flutters = new List<Flutter>();
        private readonly List<NVec3> _blooms = new List<NVec3>();
        private QuadBatch _wings, _egrets;

        private GardenKoi _koi;
        private GardenDucks _ducks;
        private GardenDragonflies _pondFlies, _streamFlies;
        private Vector2 _streamAt;
        private Vector3 _pet;
        private float _frogIn = 3f, _time;

        /// <summary>Thứ bé nên ngoái nhìn lúc này (thế giới): đàn chim phía trước, đàn chim vừa bay lên. null = không có gì.</summary>
        public Vector3? Glance { get; private set; }

        public static WalkLife Create(Transform stage, WalkScene scene, WalkSkyView sky, WalkRipples ripples)
        {
            var go = new GameObject("WalkLife");
            go.transform.SetParent(stage, false);
            var v = go.AddComponent<WalkLife>();
            v._stage = stage;
            v._map = scene.Map;
            v._sky = sky;
            v._ripples = ripples;
            v._low = WalkWorld.LowEnd;
            v._seed = Random.Range(1, 100000);
            v._rnd = new SceneryRng(v._seed);
            v.Build(scene);
            return v;
        }

        private void Build(WalkScene scene)
        {
            // hoa cho bướm đậu
            foreach (SceneryItem it in scene.Items)
            {
                if (!Bloom(it)) continue;
                SlotInfo info = SceneryCatalog.Get(it.Slot);
                float h = info != null ? info.Max.Y * SceneryCatalog.ModelScale(it) : 0.3f;
                _blooms.Add(it.Pos + new NVec3(0f, Mathf.Clamp(h * 0.92f, 0.12f, 1.4f), 0f));
            }
            Material card = AtmosphereTex.Card("Walk_Butterflies", AtmosphereTex.Butterflies, 0.35f);
            int flies = _low ? 3 : MaxButterflies * 3 / 2;   // mùa xuân đông gấp rưỡi (Atmosphere)
            if (card != null && _blooms.Count > 0)
            {
                _wings = QuadBatch.Create(transform, "WalkButterflies", card, flies * GardenButterflies.Quads).Local();
                for (int i = 0; i < flies; i++) _flutters.Add(new Flutter { Kind = i % AtmosphereTextures.ButterflyKinds, Size = 0.85f + 0.3f * Mathf.Repeat(i * 0.618f, 1f), Home = new Vector2(1e5f, 0f) });
            }
            _egrets = QuadBatch.Create(transform, "WalkEgrets", BirdBody.Feather(), WalkEgrets.Count * EgretQuads).Local();
            _egrets.Visible = false;

            // ao sen: cá, vịt, chuồn chuồn (toạ độ trong cảnh)
            var water = new WalkPondWater(_map);
            Func<Vector3?> pet = () => _pet;
            _koi = GardenKoi.Create(transform, water, water.Things(scene.Items, false), pet, Splash, _low ? 4 : 7);
            _ducks = GardenDucks.Create(transform, water, water.Things(scene.Items, true), pet, Splash, _low ? 2 : 3);
            _pondFlies = GardenDragonflies.Create(transform, _map.PondCenter, _map.PondRadius * 0.8f, _map.PondLevel, pet, Splash, _low ? 2 : 3);
            if (_pondFlies != null)
                for (int i = 0; i < WalkNookProps.LotusCount; i += 2)
                {
                    NVec2 q = WalkNookProps.LotusAt(_map, i);
                    _pondFlies.AddPerch(new NVec3(q.X, _map.PondLevel + 0.42f, q.Y));
                }
            // khúc suối thoáng ngay chỗ bé hay dừng
            NVec2 bank = _map.Spots.Find(p => p.Kind == WalkSpotKind.StreamBank)?.Look ?? _map.Stream[_map.Stream.Count / 4];
            _streamAt = new Vector2(bank.X, bank.Y);
            if (_map.Water(bank.X, bank.Y, out float level)) _streamFlies = GardenDragonflies.Create(transform, bank, 1.5f, level, pet, Splash, 2);
            Pond(false);
        }

        /// <summary>Món có hoa nở phía trên để bướm đậu.</summary>
        private static bool Bloom(SceneryItem it)
        {
            if (it.Kind == PropKind.Flower) return true;
            if (it.Kind != PropKind.Clump) return false;
            switch (it.Clump)
            {
                case ClumpKind.Lavender:
                case ClumpKind.Meadow:
                case ClumpKind.Cosmos:
                case ClumpKind.Lupine:
                case ClumpKind.DaQuy:
                case ClumpKind.Mix:
                case ClumpKind.Poppy:
                case ClumpKind.Iris:
                    return true;
                default: return false;
            }
        }

        private void Splash(Vector3 at, float strength) => _ripples?.Splash(_stage.TransformPoint(at), strength);

        // ------------------------------------------------------------------ mỗi khung hình

        /// <param name="edge">Đoạn đường bé đang đi, `s` = quãng đường trên đoạn đó.</param>
        /// <param name="pet">Chân bé, `facing` = hướng bé đi (trong cảnh).</param>
        public void Step(float dt, int edge, float s, Vector3 pet, Vector2 facing)
        {
            _pet = pet;
            _time += dt;
            var at = new Vector2(pet.x, pet.z);
            bool birds = _sky.Birds > 0;
            if (edge != _edge)
            {
                _edge = edge;
                _places.Clear();
                if (edge >= 0) _places.AddRange(WalkFlock.PlacesOn(_map, edge, s, _rnd));
            }
            for (int i = _places.Count - 1; i >= 0; i--)
            {
                if (_places[i] - s > BirdReach) continue;   // còn xa: chưa cần dựng
                if (birds && _places[i] - s > 9f) Settle(edge, _places[i]);
                _places.RemoveAt(i);
            }
            StepBands(dt, at);
            StepFlutters(dt, at, facing);

            bool pond = (at - new Vector2(_map.PondCenter.X, _map.PondCenter.Y)).magnitude < PondReach;
            bool dry = _map.OnCrossing(new NVec2(at.x, at.y));
            _koi?.Step(dt, _sky.Night, _sky.Rain, !pond, dry);
            _ducks?.Step(dt, _sky.Night, !pond, dry);
            if (_pondFlies != null) StepFlies(_pondFlies, dt, pond);
            if (_streamFlies != null) StepFlies(_streamFlies, dt, (at - _streamAt).magnitude < 26f);
            StepEgrets(at);
            if (pond) Frogs(dt, at);
        }

        private void StepFlies(GardenDragonflies d, float dt, bool near)
        {
            if (d.gameObject.activeSelf != near) d.gameObject.SetActive(near);
            if (near) d.Step(dt, _sky.Dragonflies);
        }

        private void Pond(bool on)
        {
            _koi?.Step(0f, 0f, 0f, !on);
            _ducks?.Step(0f, 0f, !on);
        }

        private void LateUpdate()
        {
            // vườn đang dừng vẫn đẩy mực nước hồ của nó: ở đây là ao sen (đất ướt quanh mép ao, cá đọc độ sâu)
            Vector3 c = _stage.TransformPoint(new Vector3(_map.PondCenter.X, _map.PondLevel, _map.PondCenter.Y));
            Shader.SetGlobalVector("_PawAIWater", new Vector4(c.y, c.x, c.z, _map.PondRadius));
        }

        // ------------------------------------------------------------------ chim nhỏ giữa đường

        private void Settle(int edge, float s)
        {
            WalkEdge e = _map.Edges[edge];
            NVec2 at = e.Point(s), way = e.Point(Mathf.Min(e.Length, s + 0.6f)) - e.Point(Mathf.Max(0f, s - 0.6f));
            Add(new WalkFlock(_map.FootY, at, way, _low ? 3 : _rnd.Int(3) + 3, _seed++));
        }

        /// <summary>Đàn chim vút lên từ `from` rồi bay về hướng `way` (chốn nhỏ gọi khi có tiếng vọng, tiếng chuông).</summary>
        public void Release(Vector3 from, Vector2 way, int count)
        {
            if (_sky.Birds <= 0) return;
            Add(WalkFlock.Release(_map.FootY, new NVec3(from.x, from.y, from.z), new NVec2(way.x, way.y), _low ? Mathf.Min(3, count) : count, _seed++));
            Sfx.PlayVaried(SoundId.Flutter, 0.3f, 0.1f);
        }

        private void Add(WalkFlock flock)
        {
            if (_feather == null) _feather = BirdBody.Feather();
            var b = new Band { Flock = flock, Bodies = new BirdBody[flock.Birds.Count], Since = 99f };
            for (int i = 0; i < b.Bodies.Length; i++) b.Bodies[i] = Take(flock.Birds[i].Kind);
            _bands.Add(b);
        }

        private BirdBody Take(BirdKind kind)
        {
            for (int i = 0; i < _free.Count; i++)
                if (_free[i].Kind == kind)
                {
                    BirdBody b = _free[i];
                    _free.RemoveAt(i);
                    return b;
                }
            return new BirdBody(kind, transform, _feather);
        }

        private void StepBands(float dt, Vector2 pet)
        {
            Glance = null;
            float best = 7.5f;
            for (int n = _bands.Count - 1; n >= 0; n--)
            {
                Band b = _bands[n];
                b.Since += dt;
                if (b.Flock.Step(dt, new NVec2(pet.x, pet.y)))
                {
                    b.Since = 0f;
                    Sfx.PlayVaried(SoundId.Flutter, 0.36f, 0.12f);
                    Sfx.PlayVaried(SoundId.BirdB, 0.14f, 0.15f);
                }
                Vector3 sum = Vector3.zero;
                int left = 0;
                for (int i = 0; i < b.Bodies.Length; i++)
                {
                    RoadBird r = b.Flock.Birds[i];
                    if (r.Gone)
                    {
                        b.Bodies[i].Hide();
                        continue;
                    }
                    var at = new Vector3(r.Pos.X, r.Pos.Y, r.Pos.Z);
                    b.Bodies[i].Show(at, r.Heading, r.Pitch, !r.Flying, r.Flap, r.Fold);
                    sum += at;
                    left++;
                }
                float far = (new Vector2(b.Flock.Center.X, b.Flock.Center.Y) - pet).magnitude;
                if (left > 0 && (b.Since < 1.6f || (!b.Flock.Flushed && far < best)))   // bé để ý đàn chim phía trước, rồi ngước nhìn theo lúc chúng bay lên
                {
                    best = b.Since < 1.6f ? 0f : far;
                    Glance = _stage.TransformPoint(sum / left);
                }
                if (!b.Flock.Done && !(far > 45f && !b.Flock.Flushed)) continue;   // đã bay đi hết / bé rẽ lối khác, bỏ lại sau lưng
                foreach (BirdBody o in b.Bodies)
                {
                    o.Hide();
                    _free.Add(o);
                }
                _bands.RemoveAt(n);
            }
        }

        // ------------------------------------------------------------------ bướm

        /// <summary>Bướm ở quanh mấy khóm hoa bé sắp đi qua; bé đi xa rồi thì con đó hiện ra ở khóm hoa phía trước.</summary>
        private void StepFlutters(float dt, Vector2 pet, Vector2 facing)
        {
            if (_wings == null) return;
            int wanted = _sky.Butterflies;
            var side = new Vector2(facing.y, -facing.x);
            _wings.Begin();
            for (int i = 0; i < _flutters.Count; i++)
            {
                Flutter f = _flutters[i];
                Vector2 d = f.Home - pet;
                bool gone = f.Flight == null || f.Flight.State == ButterflyFlight.Mode.Gone;
                if (d.magnitude > 24f || (d.magnitude > 9f && Vector2.Dot(d, facing) < -6f))
                {
                    Vector2 home = pet + facing * Random.Range(6f, 15f) + side * Random.Range(-4.5f, 4.5f);
                    if (wanted <= i || !Move(f, home)) continue;
                }
                else if (gone && wanted <= i) continue;
                f.Flight.Step(dt, f.Flowers, new NVec3(_pet.x, _pet.y, _pet.z), i < wanted);
                if (f.Flight.State != ButterflyFlight.Mode.Gone) GardenButterflies.Draw(_wings, f.Flight, f.Kind, f.Size);
            }
            _wings.End();
            _wings.Visible = _wings.Count > 0;
        }

        /// <summary>Có con bướm đang đậu ngay khóm hoa vừa chạm: giật mình chập chờn bay lên.</summary>
        public void Stir(Vector3 bloom)
        {
            if (_wings == null || _sky.Butterflies <= 0 || Random.value < 0.35f) return;
            var pet = new Vector2(_pet.x, _pet.z);
            Flutter far = null;
            float best = 7f;   // con đang ở gần thì cứ để nó bay chỗ nó
            for (int i = 0; i < Mathf.Min(_flutters.Count, _sky.Butterflies); i++)
            {
                float d = _flutters[i].Flight == null ? 1e6f : (new Vector2(_flutters[i].Flight.Pos.X, _flutters[i].Flight.Pos.Z) - pet).magnitude;
                if (d <= best) continue;
                best = d;
                far = _flutters[i];
            }
            if (far == null || !Move(far, new Vector2(bloom.x, bloom.z))) return;
            far.Flight.State = ButterflyFlight.Mode.Flying;
            far.Flight.Pos = new NVec3(bloom.x, bloom.y, bloom.z);
            far.Flight.Vel = new NVec3(Random.Range(-0.3f, 0.3f), 1.1f, Random.Range(-0.3f, 0.3f));
        }

        private bool Move(Flutter f, Vector2 home)
        {
            var near = new List<NVec3>();
            foreach (NVec3 b in _blooms)
                if (Mathf.Abs(b.X - home.x) < 5f && Mathf.Abs(b.Z - home.y) < 5f) near.Add(b);
            if (near.Count < 3) return false;   // chỗ đó không có hoa: khung hình sau thử chỗ khác
            f.Home = home;
            f.Flowers = near;
            f.Flight = new ButterflyFlight(_seed++, new NVec2(home.x - 5.5f, home.y - 5.5f), new NVec2(home.x + 5.5f, home.y + 5.5f), _map.Height(home.x, home.y));
            return true;
        }

        // ------------------------------------------------------------------ đàn cò trên thung lũng

        private const int EgretQuads = 40;

        private void StepEgrets(Vector2 eye)
        {
            var seat = new Vector2(WalkValley.Seat.X, WalkValley.Seat.Y);
            bool show = _sky.Night < 0.45f && _sky.Rain < 0.5f && (eye - seat).magnitude < 34f;
            _egrets.Visible = show;
            if (!show) return;
            _egrets.Begin();
            for (int i = 0; i < WalkEgrets.Count; i++)
            {
                NVec3 p = WalkEgrets.At(i, _time + 40f, out float heading, out float roll, out float flap);
                Egret(new Vector3(p.X, p.Y, p.Z), Quaternion.Euler(0f, heading * Mathf.Rad2Deg, 0f) * Quaternion.Euler(0f, 0f, roll * Mathf.Rad2Deg), flap);
            }
            _egrets.End();
        }

        private static readonly Color EgretWhite = Tone("#F4F3EC"), EgretShade = Tone("#CCD4DB"), EgretBeak = Tone("#DB9E33"), EgretLeg = Tone("#333331");

        /// <summary>Màu đỉnh theo đúng không gian màu của dự án, A = 0 (không bị làm râm).</summary>
        private static Color Tone(string hex)
        {
            System.Numerics.Vector4 v = Pal.Hex(hex);
            return new Color(v.X, v.Y, v.Z, v.W);
        }

        // thân: vị trí dọc, nửa bề ngang, nửa bề cao, độ cao tim thân (cổ rụt thành bướu trước ngực)
        private static readonly Vector4[] EgretBody =
        {
            new Vector4(-0.36f, 0.012f, 0.01f, 0.012f), new Vector4(-0.14f, 0.052f, 0.05f, 0.006f), new Vector4(0.1f, 0.066f, 0.068f, 0f), new Vector4(0.27f, 0.044f, 0.06f, -0.004f),
            new Vector4(0.38f, 0.026f, 0.032f, 0.026f), new Vector4(0.46f, 0.01f, 0.01f, 0.026f),
        };

        // cánh từ gốc ra ngọn: phần sải, mép trước, mép sau (m)
        private static readonly Vector3[] EgretWing =
        {
            new Vector3(0f, 0.14f, -0.15f), new Vector3(0.24f, 0.19f, -0.15f), new Vector3(0.5f, 0.22f, -0.11f), new Vector3(0.78f, 0.12f, -0.1f), new Vector3(1f, -0.03f, -0.09f),
        };

        /// <summary>1 con cò dang cánh: thân thon, cổ rụt, mỏ vàng, 2 chân duỗi sau; cánh cong 2 khúc (khúc ngoài đập trễ hơn khúc trong), đầu cánh thon.</summary>
        private void Egret(Vector3 at, Quaternion rot, float flap)
        {
            Vector3 P(float x, float y, float z) => at + rot * new Vector3(x, y, z);
            for (int i = 0; i + 1 < EgretBody.Length; i++)
            {
                Vector4 u = EgretBody[i], v = EgretBody[i + 1];
                Vector3 au = P(0f, u.w + u.z, u.x), ar = P(u.y, u.w, u.x), ad = P(0f, u.w - u.z, u.x), al = P(-u.y, u.w, u.x);
                Vector3 bu = P(0f, v.w + v.z, v.x), br = P(v.y, v.w, v.x), bd = P(0f, v.w - v.z, v.x), bl = P(-v.y, v.w, v.x);
                Vector3 mid = P(0f, (u.w + v.w) * 0.5f, (u.x + v.x) * 0.5f);
                Side(au, bu, br, ar, mid, EgretWhite);
                Side(al, bl, bu, au, mid, EgretWhite);
                Side(ar, br, bd, ad, mid, EgretShade);
                Side(ad, bd, bl, al, mid, EgretShade);
            }
            Both(P(-0.011f, 0.03f, 0.45f), P(0.011f, 0.03f, 0.45f), P(0.002f, 0.018f, 0.59f), P(-0.002f, 0.018f, 0.59f), EgretBeak, EgretBeak);
            Both(P(-0.018f, 0f, -0.32f), P(0.018f, 0f, -0.32f), P(0.009f, -0.015f, -0.62f), P(-0.009f, -0.015f, -0.62f), EgretLeg, EgretLeg);
            float a = flap, b = flap * 0.5f - 0.16f;
            const float arm = 0.4f, hand = 0.42f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 front = Vector3.zero, back = Vector3.zero;
                for (int i = 0; i < EgretWing.Length; i++)
                {
                    Vector3 w = EgretWing[i];
                    float inner = Mathf.Min(1f, w.x * 2f) * arm, outer = Mathf.Max(0f, w.x * 2f - 1f) * hand;
                    float x = 0.04f + inner * Mathf.Cos(a) + outer * Mathf.Cos(b), y = 0.045f + inner * Mathf.Sin(a) + outer * Mathf.Sin(b);
                    Vector3 f = P(x * s, y, w.y), k = P(x * s, y - 0.012f, w.z);
                    if (i > 0) Both(back, front, f, k, EgretWhite, EgretShade);
                    front = f;
                    back = k;
                }
            }
        }

        private static readonly Rect NoUv = new Rect(0f, 0f, 1f, 1f);

        /// <summary>1 mặt thân nhìn từ ngoài (a, b, c, d theo chiều bất kỳ): pháp tuyến hướng ra xa `mid`.</summary>
        private void Side(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 mid, Color col)
        {
            Vector3 n = Vector3.Cross(c - a, d - b).normalized;
            if (Vector3.Dot(n, (a + c) * 0.5f - mid) < 0f) n = -n;
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0f) _egrets.Add(a, b, c, d, NoUv, col, n);   // chiều quay mặt của QuadBatch: tích có hướng ngược pháp tuyến
            else _egrets.Add(a, d, c, b, NoUv, col, n);
        }

        /// <summary>Tấm mỏng 2 mặt: mặt trên màu `top`, mặt dưới màu `under`.</summary>
        private void Both(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color top, Color under)
        {
            Vector3 n = Vector3.Cross(c - a, b - a).normalized;
            bool up = n.y >= 0f;
            _egrets.Add(a, b, c, d, NoUv, up ? top : under, n);
            _egrets.Add(a, d, c, b, NoUv, up ? under : top, -n);
        }

        // ------------------------------------------------------------------ ếch

        private void Frogs(float dt, Vector2 pet)
        {
            float mood = Mathf.Max(_sky.Night, _sky.Rain * 0.8f);
            if (mood < 0.3f || (_frogIn -= dt) > 0f) return;
            _frogIn = Random.Range(2.2f, 6.5f) / Mathf.Max(0.4f, mood);
            float far = (pet - new Vector2(_map.PondCenter.X, _map.PondCenter.Y)).magnitude;
            float vol = 0.2f * mood * (1f - Mathf.Clamp01((far - 5f) / 18f));
            if (vol > 0.02f) Sfx.Play(SoundId.Frog, vol, Random.Range(0.82f, 1.15f), Random.Range(-0.7f, 0.7f));
        }
    }
}
