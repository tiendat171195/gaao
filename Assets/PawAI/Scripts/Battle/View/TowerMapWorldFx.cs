using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;
using NVec3 = System.Numerics.Vector3;
using Random = UnityEngine.Random;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Nhân vật + hiệu ứng của bản đồ tháp 3D (Dat 22/12: "làm thêm hiệu ứng nữa nhé"):
    ///  * đối thủ đứng trên bệ: tầng đang chọn, tầng đang tới lượt, trùm của khối (tầng khóa = bóng đen mắt đỏ); chọn tầng thì đối thủ nhảy ra, vòng ấn xoay dưới chân;
    ///  * vừa thắng: bé nhảy từng bậc lên tầng mới, pháo hoa, sóng sáng leo dọc tháp mở đèn tầng kế;
    ///  * lúc yên: đốm sáng chạy theo bậc đá dẫn tới tầng đang tới lượt, tia điện đỏ quanh cổng trùm, sét đánh ở Đỉnh Tháp Sấm.
    /// </summary>
    public sealed partial class TowerMapWorld
    {
        private sealed class Actor
        {
            public int Floor;
            public Transform Root;
            public HunterView Pet;
            public MonsterView Mon;
            public VillainSpikes Thorns;
            public bool Boss;
            public float Scale = 1f, Dark = -1f, Pop = 1f;
            public readonly List<Material> Mats = new List<Material>();
            public readonly List<Color> Base = new List<Color>();
            public float Smoke;

            public Vector3 Feet => Root.position;
        }

        private static readonly Color Gold = new Color(3f, 2.1f, 0.75f), Warm = new Color(2.6f, 1.5f, 0.5f), Red = new Color(3.2f, 0.45f, 0.6f);
        private static readonly Color Shade = new Color(0.05f, 0.05f, 0.09f);

        /// <summary>Quái đứng ngược sáng trước cửa vàng: nâng sáng thân cho rõ hình.</summary>
        private const float FoeLift = 1.45f;

        private GlowFx _glow;
        private readonly Dictionary<int, Actor> _foes = new Dictionary<int, Actor>();
        private readonly List<int> _leave = new List<int>();
        private Actor _me;
        private int _picked;
        private Vector3 _shakeAt;
        private float _shake, _flash, _trailT, _zapT = 1.2f, _boltT = 3f, _sparkAcc;

        // bé leo lên tầng vừa thắng
        private float _climbT = -1f, _climbLand, _waveT = -1f;
        private int _won;
        private Vector3[] _hops;
        private int _hopAt;

        private const float HopTime = 0.17f, ClimbDelay = 0.45f, WaveTime = 0.95f;

        /// <summary>Đang diễn cảnh lên tầng (bé nhảy, sóng sáng).</summary>
        public bool Climbing => _climbT >= 0f || _waveT >= 0f;

        /// <summary>Bé đã đáp xuống tầng vừa thắng (TowerMap hiện dòng mừng).</summary>
        public bool Landed => _climbT < 0f;

        /// <summary>Sóng sáng đang leo: TowerMap đưa máy quay lên tầng kế.</summary>
        public bool WaveUp => _climbT < 0f && (_waveT < 0f || _waveT > 0.3f);

        private void BuildFx()
        {
            _glow = GlowFx.Create(transform);
            if (_cast.Mine != null)
            {
                _me = Make(_tower.Highest);
                _me.Pet = _cast.Mine(_me.Root);
                Fit(_me, 1.15f);
            }
        }

        private void FreeFx()
        {
            foreach (Actor a in _foes.Values) Drop(a);
            _foes.Clear();
        }

        // ------------------------------------------------------------------ nhân vật

        private static Vector3 Spot(int floor) => Origin + TowerMats.V(TowerSpireMath.Spot(floor));

        private static Vector3 Out(int floor) => TowerMats.V(TowerSpireMath.Dir(TowerSpireMath.Angle(Mathf.Max(0, floor))));

        private Actor Make(int floor)
        {
            var root = new GameObject("Actor" + floor).transform;
            root.SetParent(transform, false);
            root.SetPositionAndRotation(Spot(floor), Quaternion.LookRotation(Out(floor)));
            return new Actor { Floor = floor, Root = root };
        }

        /// <summary>Co giãn cho hợp với bệ tầng (đo từ khung bao của model vừa dựng).</summary>
        private static void Fit(Actor a, float height)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (Renderer r in a.Root.GetComponentsInChildren<Renderer>())
            {
                if (r.GetComponent<VillainSpikes>() != null) continue;   // hàng gai để khung bao rộng cho mọi dáng nhảy, tính vào thì bé bị thu nhỏ
                lo = Mathf.Min(lo, r.bounds.min.y);
                hi = Mathf.Max(hi, r.bounds.max.y);
            }
            float h = hi - lo;
            a.Scale = h > 0.15f && h < 8f ? Mathf.Clamp(height / h, 0.4f, 2.6f) : 1f;
            a.Root.localScale = Vector3.one * a.Scale;
        }

        /// <summary>Đối thủ của 1 tầng; model lỗi thì bệ để trống (bản đồ vẫn dùng được).</summary>
        private Actor MakeFoe(int floor)
        {
            TowerFloor f = TowerBook.Get(floor);
            Actor a = Make(floor);
            a.Boss = f.Boss;
            if (f.Monster)
            {
                MonsterDef d = MonsterBook.Get(f.MonsterKind);
                var m = new HuntMonster { Id = floor, Kind = f.MonsterKind, Def = d, FaceX = 0f, FaceY = 1f, Hp = 1f, MaxHp = 1f, Size = d.Size, Elite = f.Elite };
                a.Mon = MonsterView.Create(a.Root, m, Mathf.Clamp(f.Theme.Arena, 0, 4));
                float h = Mathf.Max(0.2f, a.Mon.Height);
                a.Scale = (f.Boss ? 1.95f : Mathf.Clamp(h * 1.05f, 0.9f, 1.3f)) / h;
                a.Root.localScale = Vector3.one * a.Scale;
            }
            else if (_cast.Foe != null)
            {
                a.Pet = _cast.Foe(a.Root, f);
                a.Thorns = VillainLook.Apply(a.Pet, f.Boss);   // cũng là lúc mỗi con có bản vật liệu riêng → tô bóng đen được
                Fit(a, f.Boss ? 1.95f : 0.85f + 0.1f * (int)f.Stage);
                foreach (Renderer r in a.Pet.GetComponentsInChildren<Renderer>(true))
                    foreach (Material mat in r.sharedMaterials)
                        if (mat != null && MatColor.Has(mat) && !a.Mats.Contains(mat))
                        {
                            a.Mats.Add(mat);
                            a.Base.Add(MatColor.Get(mat));
                        }
            }
            return a;
        }

        private static void Drop(Actor a)
        {
            if (a.Root != null) Destroy(a.Root.gameObject);
            foreach (Material m in a.Mats)
                if (m != null) Destroy(m);
        }

        /// <summary>0 = màu thật, 1 = bóng đen (tầng còn khóa).</summary>
        private static void Darken(Actor a, float k)
        {
            if (Mathf.Abs(k - a.Dark) < 0.004f) return;
            a.Dark = k;
            Color c = Color.Lerp(Color.white, Shade, k);
            if (a.Mon != null) a.Mon.Tint = new Color(c.r * FoeLift, c.g * FoeLift, c.b * FoeLift, 1f);
            for (int i = 0; i < a.Mats.Count; i++)
                if (a.Mats[i] != null) MatColor.Set(a.Mats[i], a.Base[i] * c);
        }

        /// <summary>Ai nên có mặt: tầng đang chọn, tầng đang tới lượt, trùm gần đó. Mỗi khung hình dựng nhiều nhất 1 con; con ở xa thì bỏ.</summary>
        private void TickCast(float dt)
        {
            int next = _tower.NextFloor, boss = Mathf.Min(TowerSpireMath.Floors, ((int)_at / TowerSpireMath.PerBlock + 1) * TowerSpireMath.PerBlock);
            if (_at - (boss - TowerSpireMath.PerBlock) < 1.6f && boss > TowerSpireMath.PerBlock) boss -= TowerSpireMath.PerBlock;   // vừa qua trùm khối dưới: vẫn còn thấy
            bool made = false;
            foreach (int f in new[] { _picked, next, boss })
            {
                if (f < 1 || made || _foes.ContainsKey(f) || Mathf.Abs(f - _at) > 6f || Standing(f) || Mathf.Abs(_speed) > 1.5f) continue;   // tháp gần đứng yên mới dựng model: khỏi giật lúc đang cuộn
                TowerFloor tf = TowerBook.Get(f);
                if (tf.Monster && !MonsterSculpt.Ready(tf.MonsterKind, tf.Theme.Arena)) continue;   // lưới quái đang dựng ở luồng nền: vài khung hình nữa
                Actor a = MakeFoe(f);
                a.Pop = 0f;
                _foes[f] = a;
                made = true;
            }
            _leave.Clear();
            foreach (KeyValuePair<int, Actor> kv in _foes)
            {
                Actor a = kv.Value;
                bool keep = (kv.Key == _picked || kv.Key == next || TowerSpireMath.IsBoss(kv.Key)) && Mathf.Abs(kv.Key - _at) < 7.5f && !Standing(kv.Key);
                a.Pop = Mathf.MoveTowards(a.Pop, keep ? 1f : 0f, dt * (keep ? 3.2f : 5f));
                if (!keep && a.Pop <= 0f) _leave.Add(kv.Key);
                float over = a.Pop < 1f ? Mathf.Sin(a.Pop * Mathf.PI * 0.72f) * 1.3f : 1f;   // bật ra hơi quá đà rồi về cỡ thật
                a.Root.localScale = Vector3.one * (a.Scale * Mathf.Max(0.02f, over));
                Darken(a, _tower.Cleared(kv.Key) ? 0f : Mathf.Clamp01(kv.Key - _litTo));
                if (a.Mon != null) a.Mon.Tick(dt);
                if (a.Pet != null && a.Pop > 0.8f) Villain(a, dt);
            }
            foreach (int f in _leave)
            {
                Drop(_foes[f]);
                _foes.Remove(f);
            }
        }

        /// <summary>Bé nhiễm bóng: 2 mắt đỏ rực (tầng khóa thì chỉ còn đôi mắt trong bóng tối), khói tím dưới chân.</summary>
        private void Villain(Actor a, float dt)
        {
            Transform t = a.Pet.transform;
            float k = a.Scale * (a.Boss ? 1.25f : 1f), flick = 0.85f + 0.15f * Mathf.Sin(_clock * 9f + a.Floor);
            for (int s = -1; s <= 1; s += 2)
                _glow.Draw(new Glow { Pos = t.TransformPoint(new Vector3(0.08f * s, 0.73f, 0.3f)), Size = 0.13f * k, Color = new Color(4f, 0.35f, 0.25f) * flick, Opacity = 0.9f });
            if (a.Dark > 0.5f) return;
            if (a.Thorns != null) a.Thorns.Draw(_glow, k);
            for (int n = MoveFx.Rate(ref a.Smoke, a.Boss ? 12f : 7f, dt); n > 0; n--)
                _glow.Emit(new Glow
                {
                    Pos = a.Feet + MoveFx.Jitter(0.35f * k), Vel = Vector3.up * Random.Range(0.35f, 0.8f), Color = new Color(0.28f, 0.1f, 0.42f), EndColor = new Color(0.1f, 0.05f, 0.15f),
                    Size = 0.24f * k, EndSize = 0.5f * k, Life = 0.9f, FadeIn = 0.2f, Opacity = 0.3f,
                });
        }

        /// <summary>Bé mình đang đứng ở tầng này (khỏi dựng đối thủ đè lên).</summary>
        private bool Standing(int floor) => _me != null && (_climbT >= 0f ? floor == _won || floor == _won - 1 : floor == _tower.Highest);

        /// <summary>Đỉnh đầu bé mình / đối thủ trên bệ tầng, toạ độ của tháp (TowerMap gắn nhãn). false = không có ai.</summary>
        public bool HeadOf(int floor, out NVec3 at)
        {
            Actor a = floor < 0 ? _me : _foes.TryGetValue(floor, out Actor f) ? f : null;
            at = default;
            if (a == null) return false;
            float h = a.Boss ? 2.35f : 1.45f;
            at = TowerMats.N(a.Feet - Origin) + new NVec3(0f, h, 0f);
            return true;
        }

        // ------------------------------------------------------------------ sự kiện từ TowerMap

        /// <summary>Đổi tầng đang chọn: đối thủ nhảy ra, vòng sáng loang trên bệ.</summary>
        public void Pick(int floor, bool quiet)
        {
            _picked = floor;
            if (quiet) return;
            Vector3 at = Spot(floor) + Vector3.up * 0.06f;
            Color c = ElementOf(floor, 1.5f);
            float k = TowerSpireMath.IsBoss(floor) ? 1.7f : 1f;
            _glow.Ring(at, c, 0.5f * k, 2.4f * k, 0.5f, true);
            _glow.Burst(at + Vector3.up * 0.1f, c, 10, 1.9f, 0.07f, 0.6f, null, -0.6f, 1.6f);
            if (_foes.TryGetValue(floor, out Actor a) && a.Dark < 0.5f && a.Pet != null) a.Pet.Avatar?.PlayHop();
        }

        private static Color ElementOf(int floor, float power)
        {
            TowerFloor f = TowerBook.Get(Mathf.Clamp(floor, 1, TowerSpireMath.Floors));
            string hex = f.Boss ? "#FF5A6E" : f.Monster ? null : TowerLooks.ElementHex(f.Element);
            return TowerMats.Hdr(hex ?? TowerLooks.Of(f.Block).Glow, power);
        }

        /// <summary>Vừa thắng tầng `won`: bé nhảy từ tầng dưới lên, xong thì sóng sáng mở tầng kế.</summary>
        public void BeginClimb(int won)
        {
            _won = won;
            _litTo = won;
            _climbT = 0f;
            _hops = Steps(won);
            _hopAt = -1;
            _climbLand = ClimbDelay + (_hops.Length - 1) * HopTime;
            if (_me != null) _me.Root.position = _hops[0];
        }

        /// <summary>Đường đi lên tầng `floor` trong toạ độ cảnh.</summary>
        private static Vector3[] Steps(int floor) => Array.ConvertAll(TowerSpire.Climb(floor), p => Origin + TowerMats.V(p));

        private void TickClimb(float dt)
        {
            if (_climbT >= 0f && !Loaded) return;   // tháp chưa lên hình: chờ, khỏi leo trong bóng tối
            if (_climbT >= 0f)
            {
                _climbT += dt;
                float t = (_climbT - ClimbDelay) / HopTime;
                if (t >= 0f && _me != null)
                {
                    int i = Mathf.Min(_hops.Length - 2, (int)t);
                    float k = Mathf.Clamp01(t - i);
                    if (i != _hopAt)
                    {
                        _hopAt = i;
                        Sfx.Play(SoundId.Pop, 0.35f, 0.9f + 0.09f * i);
                        _glow.Ring(_hops[i] + Vector3.up * 0.04f, Warm, 0.15f, 0.9f, 0.35f, true);
                        _glow.Burst(_hops[i] + Vector3.up * 0.08f, Gold, 6, 1.3f, 0.06f, 0.45f, null, 2f, 1.5f);
                    }
                    Vector3 a = _hops[i], b = _hops[i + 1];
                    _me.Root.position = Vector3.Lerp(a, b, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.42f);
                    Vector3 dir = b - a;
                    dir.y = 0f;
                    if (dir.sqrMagnitude > 1e-4f) _me.Root.rotation = Quaternion.Slerp(_me.Root.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-dt * 18f));
                    _glow.Emit(new Glow { Pos = _me.Root.position + Vector3.up * 0.4f + MoveFx.Jitter(0.12f), Color = Gold, EndColor = Warm, Size = 0.12f, Life = 0.5f, Gravity = 0.8f });
                }
                if (_climbT >= _climbLand)
                {
                    _climbT = -1f;
                    _waveT = 0f;
                    Land();
                }
            }
            if (_waveT < 0f) return;
            _waveT += dt;
            float w = Mathf.Clamp01(_waveT / WaveTime);
            float from = TowerSpireMath.HeightOf(_won) - 2f, to = TowerSpireMath.HeightOf(Mathf.Min(TowerSpireMath.Floors, _won + 1)) + 4.5f;
            TowerRig.Wave(Origin, Mathf.Lerp(from, to, w), 1f - w * w, GlowFx.Hdr(Gold, 0.9f), -1.1f);   // dải vàng leo dọc thân tháp
            float open = Mathf.Clamp01((w - 0.45f) / 0.4f);
            if (_won < TowerSpireMath.Floors && _litTo < _won + 1 && open > 0f)
            {
                if (_litTo <= _won) Unlock(_won + 1);
                _litTo = Mathf.Max(_litTo, _won + open);
            }
            if (w < 1f) return;
            _waveT = -1f;
            _litTo = _tower.NextFloor;
            TowerRig.Wave(Origin, 0f, 0f, Color.black, 1f);
        }

        /// <summary>Bé đáp xuống tầng vừa thắng: reo mừng + pháo hoa quanh tháp.</summary>
        private void Land()
        {
            Vector3 at = Spot(_won);
            if (_me != null)
            {
                _me.Root.SetPositionAndRotation(at, Quaternion.LookRotation(Out(_won)));
                _me.Pet?.OnWin();
            }
            Sfx.Play(TowerSpireMath.IsBoss(_won) ? SoundId.Win : SoundId.Chime, 0.6f);
            _shake = TowerSpireMath.IsBoss(_won) ? 0.1f : 0.04f;
            _glow.Flash(at + Vector3.up * 0.7f, GlowFx.Hdr(Gold, 0.8f), 2.4f, 0.3f);
            _glow.Ring(at + Vector3.up * 0.06f, Gold, 0.4f, 4.2f, 0.7f, true);
            _glow.Beam(at, at + Vector3.up * 9f, GlowFx.Hdr(Gold, 0.45f), 1.1f, 0.9f, 0.1f);
            for (int i = 0; i < 14; i++)
                _glow.Emit(new Glow
                {
                    Pos = at + MoveFx.Jitter(0.6f), Vel = new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(2.2f, 4.6f), Random.Range(-0.7f, 0.7f)), Color = Gold, EndColor = Warm,
                    Size = 0.16f, EndSize = 0.05f, Life = Random.Range(0.8f, 1.4f), Gravity = 3.4f, Shape = GlowShape.Star, Spin = 180f,
                });
            int n = TowerSpireMath.IsBoss(_won) ? 7 : 3;
            for (int i = 0; i < n; i++) Firework(i * 0.16f, i);
        }

        private readonly List<Vector4> _fireworks = new List<Vector4>();   // xyz = chỗ nổ, w = còn bao lâu

        private void Firework(float delay, int i)
        {
            NVec3 fwd = _view.Forward;
            _view.Basis(out NVec3 right, out NVec3 _);
            Vector3 side = TowerMats.V(right) * ((i % 2 == 0 ? -1f : 1f) * Random.Range(2.6f, 3.6f)), front = new Vector3(-fwd.X, 0f, -fwd.Z).normalized * 3.2f;
            Vector3 at = Origin + Vector3.up * (TowerSpireMath.HeightOf(_won) + Random.Range(1.4f, 4.6f)) + side + front;
            _fireworks.Add(new Vector4(at.x, at.y, at.z, delay));
        }

        private void TickFireworks(float dt)
        {
            for (int i = _fireworks.Count - 1; i >= 0; i--)
            {
                Vector4 f = _fireworks[i];
                f.w -= dt;
                _fireworks[i] = f;
                if (f.w > 0f) continue;
                _fireworks.RemoveAt(i);
                Color c = Color.HSVToRGB(Random.value, 0.62f, 1f);
                Vector3 at = f;
                _glow.Flash(at, GlowFx.Hdr(c, 1.6f), 1.5f, 0.2f);
                _glow.Burst(at, GlowFx.Hdr(c, 2.4f), 26, 4.6f, 0.09f, 0.95f, GlowFx.Hdr(c, 0.7f), 2.2f, 2.6f, true);
                _glow.Burst(at, GlowFx.Hdr(Color.white, 1.8f), 10, 2.4f, 0.12f, 0.8f, GlowFx.Hdr(c, 1.2f), 1.2f, 2f, false, GlowShape.Star);
                Sfx.Play(SoundId.Pop, 0.3f, Random.Range(1.2f, 1.5f));
            }
        }

        /// <summary>Đèn tầng kế bừng sáng: vòng vàng + đối thủ hiện màu thật.</summary>
        private void Unlock(int floor)
        {
            Vector3 at = Spot(floor);
            Sfx.Play(SoundId.Treasure, 0.5f);
            _glow.Flash(at + Vector3.up * 0.8f, GlowFx.Hdr(Gold, 0.7f), 2.6f, 0.28f);
            _glow.Ring(at + Vector3.up * 0.06f, Gold, 0.4f, 3.4f, 0.6f, true);
            _glow.Burst(at + Vector3.up * 0.7f, Gold, 22, 3.2f, 0.08f, 0.8f, Warm, 1.6f, 2f, true);
            if (TowerSpireMath.IsBoss(floor))
            {
                Sfx.Play(SoundId.Rumble, 0.6f);
                _shake = 0.14f;
            }
        }

        /// <summary>Bấm Đánh: 0 → 1 trong lúc máy quay phóng vào cửa. Gọi mỗi khung hình.</summary>
        public void Enter(int floor, float k, float dt)
        {
            Vector3 at = Spot(floor), door = at - Out(floor) * (TowerSpireMath.IsBoss(floor) ? 0.9f : 0.62f) + Vector3.up * 0.75f;
            Color c = TowerSpireMath.IsBoss(floor) ? Red : Gold;
            _glow.Draw(new Glow { Pos = door, Size = 1.2f + 2.6f * k * k, Color = GlowFx.Hdr(c, 0.35f + 0.9f * k) });
            for (int n = MoveFx.Rate(ref _sparkAcc, 70f * k, dt); n > 0; n--)   // hạt sáng bị hút vào cửa
            {
                Vector3 p = door + Out(floor) * 0.8f + MoveFx.Jitter(1.6f);
                _glow.Emit(new Glow { Pos = p, Vel = (door - p) * 3.2f, Color = c, EndColor = GlowFx.Hdr(c, 0.6f), Size = 0.07f, Life = 0.3f, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity, Stretch = 5f });
            }
        }

        // ------------------------------------------------------------------ lúc yên

        private void TickFx(float dt)
        {
            _flash = Mathf.MoveTowards(_flash, 0f, dt * 4.5f);
            _shake = Mathf.MoveTowards(_shake, 0f, dt * 0.35f);
            _shakeAt = _shake > 0.001f ? MoveFx.Jitter(_shake) : Vector3.zero;
            TickClimb(dt);
            TickFireworks(dt);
            TickCast(dt);
            Vector3 now = Spot(_tower.NextFloor);
            TowerRig.Spot(now + Vector3.up * 1.2f + Out(_tower.NextFloor) * 0.5f, _litTo >= _tower.NextFloor - 0.01f ? 3.2f : 0f, new Color(1.5f, 0.95f, 0.42f) * (1f + 0.1f * Mathf.Sin(_clock * 2.6f)));
            PickRing();
            Guide(dt);
            BossArcs(dt);
            Storm(dt);
        }

        /// <summary>Vòng ấn xoay dưới chân đối thủ của tầng đang chọn, màu hệ.</summary>
        private void PickRing()
        {
            if (_picked < 1 || Mathf.Abs(_picked - _at) > 5f) return;
            bool boss = TowerSpireMath.IsBoss(_picked);
            Vector3 at = Spot(_picked) + Vector3.up * 0.05f;
            float s = (boss ? 3f : 1.75f) * (1f + 0.03f * Mathf.Sin(_clock * 3f));
            Color c = ElementOf(_picked, 0.95f);
            _glow.Draw(new Glow { Pos = at, Size = s, Color = c, Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Angle = _clock * 26f });
            _glow.Draw(new Glow { Pos = at, Size = s * 1.12f, Color = GlowFx.Hdr(c, 0.7f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Angle = -_clock * 14f });
        }

        private Vector3[] _guide;
        private int _guideTo;

        /// <summary>Đốm sáng chạy theo bậc đá từ chỗ bé tới tầng đang tới lượt: "lên đây tiếp".</summary>
        private void Guide(float dt)
        {
            int next = _tower.NextFloor;
            if (Climbing || _tower.Highest >= TowerSpireMath.Floors || Mathf.Abs(next - _at) > 4.5f) return;
            _trailT += dt / 1.7f;
            if (_trailT > 1.5f) _trailT = 0f;   // nghỉ 1 nhịp giữa 2 lượt
            if (_trailT > 1f) return;
            if (_guideTo != next)
            {
                _guideTo = next;
                _guide = Steps(next);
            }
            float t = _trailT * (_guide.Length - 1);
            int i = Mathf.Min(_guide.Length - 2, (int)t);
            Vector3 a = _guide[i], b = _guide[i + 1];
            float k = t - i;
            Vector3 p = Vector3.Lerp(a, b, k) + Vector3.up * (0.16f + 0.24f * Mathf.Sin(k * Mathf.PI));
            _glow.Draw(new Glow { Pos = p, Size = 0.34f, Color = GlowFx.Hdr(Gold, 0.9f) });
            _glow.Draw(new Glow { Pos = p, Size = 0.5f, Color = GlowFx.Hdr(Gold, 0.6f), Shape = GlowShape.Star, Angle = _clock * 90f });
            _glow.Emit(new Glow { Pos = p + MoveFx.Jitter(0.05f), Color = Gold, EndColor = Warm, Size = 0.1f, EndSize = 0.02f, Life = 0.55f, Gravity = -0.3f });
        }

        /// <summary>Cổng trùm chưa hạ: tia điện đỏ nhảy giữa 2 sừng, tàn đỏ bốc lên.</summary>
        private void BossArcs(float dt)
        {
            int boss = TowerSpireMath.IsBoss(Mathf.RoundToInt(_at)) ? Mathf.RoundToInt(_at) : ((int)_at / TowerSpireMath.PerBlock + 1) * TowerSpireMath.PerBlock;
            if (boss > TowerSpireMath.Floors || _tower.Cleared(boss) || boss - _at > 4f) return;
            bool open = boss <= _litTo + 0.01f;
            Vector3 at = Spot(boss), dir = Out(boss), side = new Vector3(-dir.z, 0f, dir.x), gate = at - dir * 0.95f;
            if (open)
                for (int n = MoveFx.Rate(ref _sparkAcc, 9f, dt); n > 0; n--)
                    _glow.Emit(new Glow
                    {
                        Pos = gate + side * Random.Range(-0.9f, 0.9f) + dir * Random.Range(0.1f, 0.5f), Vel = Vector3.up * Random.Range(0.5f, 1.3f) + MoveFx.Jitter(0.2f), Color = Red,
                        EndColor = new Color(1.2f, 0.2f, 0.1f), Size = 0.08f, Life = 1.1f, FadeIn = 0.15f, Gravity = -0.4f,
                    });
            _zapT -= dt;
            if (_zapT > 0f) return;
            _zapT = open ? Random.Range(0.7f, 1.7f) : Random.Range(2f, 4f);
            Zap(gate + side * 1.05f + Vector3.up * 2.35f, gate - side * 1.05f + Vector3.up * 2.35f, open ? Red : GlowFx.Hdr(Red, 0.5f), 0.09f, 0.2f, 0.34f);
            if (open) Zap(gate + side * 1.05f + Vector3.up * 2.35f, at + side * Random.Range(-1f, 1f) + dir * Random.Range(-0.2f, 0.9f), Red, 0.06f, 0.16f, 0.28f);
        }

        /// <summary>Tia điện gấp khúc a → b.</summary>
        private void Zap(Vector3 a, Vector3 b, Color c, float width, float life, float wild)
        {
            const int n = 6;
            Vector3 p = a;
            for (int i = 1; i <= n; i++)
            {
                Vector3 q = Vector3.Lerp(a, b, i / (float)n) + (i < n ? MoveFx.Jitter(wild) : Vector3.zero);
                _glow.Beam(p, q, c, width, life * Random.Range(0.8f, 1.2f), width * 0.3f);
                p = q;
            }
            _glow.Flash(a, c, 0.5f, life);
            _glow.Flash(b, c, 0.4f, life);
        }

        /// <summary>Đỉnh Tháp Sấm: thỉnh thoảng sét đánh sau lưng tháp, cả cảnh loé sáng.</summary>
        private void Storm(float dt)
        {
            if (TowerBook.Themes[Home].Hazard != DuelHazard.Lightning) return;
            _boltT -= dt;
            if (_boltT > 0f) return;
            _boltT = Random.Range(3.5f, 7f);
            _view.Basis(out NVec3 right, out NVec3 _);
            Vector3 mid = Origin + Vector3.up * TowerSpireMath.Height(_at) + TowerMats.V(right) * (Random.value < 0.5f ? -1f : 1f) * Random.Range(4f, 5.4f)
                          + new Vector3(_view.Forward.X, 0f, _view.Forward.Z) * 3f;
            Zap(mid + Vector3.up * 11f, mid - Vector3.up * 6f, new Color(1.6f, 2.4f, 3.4f), 0.22f, 0.24f, 0.75f);
            _flash = 1f;
            Sfx.Play(SoundId.Rumble, 0.35f, 1.15f);
        }
    }
}
