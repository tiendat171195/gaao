using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.View;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;
using Random = UnityEngine.Random;

namespace PawAI.Walk.View
{
    /// <summary>
    /// Diễn 1 khoảnh khắc trên đường (mốc 3): bướm bay quanh, bồ công anh tung, cá lượn dưới suối, vịt mẹ dẫn đàn vịt con qua đường,
    /// thỏ nhảy ra chào, sóc thả quả thông, ếch nhảy tõm, lá rơi, đom đóm, sao băng, cầu vồng, nai ở bìa rừng... Bé phản ứng theo nhịp
    /// (vỗ, vồ, nhảy, ngồi ngắm), đầu nhìn theo bạn thú. Hết khoảnh khắc thì bạn thú tự rời đi nhẹ nhàng, không biến mất cái rụp.
    /// Kỷ vật: bé cúi nhặt rồi ngậm ở miệng tới cuối chuyến. Chỉ là hình, luật nằm ở <see cref="WalkRunner"/> (C# thuần).
    /// Toạ độ "local" = toạ độ trong cảnh đi dạo (con của màn đi dạo); GlowFx dùng toạ độ thế giới.
    /// </summary>
    public sealed class WalkMomentView : MonoBehaviour
    {
        private sealed class Actor
        {
            public Transform T, Body, WingL, WingR;
            public Vector3 A, B, Vel, Exit;
            public float Phase, Out = -1f, Radius, Speed, Scale0 = 1f;
            public bool Swim, Landed;
        }

        private Transform _stage;
        private GlowFx _glow;
        private WalkPetView _pet;
        private WalkMap _map;

        private int _m = -1;
        private WalkSpot _spot;
        private float _t, _prev, _dur;
        private Vector3 _at, _look, _fwd, _side, _water;
        private bool _hasWater;
        private readonly List<Actor> _actors = new List<Actor>();
        private readonly List<Actor> _leaving = new List<Actor>();

        // đom đóm / cầu vồng / sao băng: chỉ là hạt sáng
        private Vector3[] _flies;
        private float[] _flyPhase;
        private float _fade, _fadeOut = -1f, _fadeAlpha;
        private int _fadeKind;   // 1 = đom đóm, 2 = cầu vồng
        private Vector3 _starFrom, _starTo;
        private float _starT = -1f, _starLen;

        // kỷ vật
        private int _pendingKeep = -1;
        private float _pickAt = -1f, _attachAt = -1f;
        private Transform _carry;
        private bool _carryGlow;

        /// <summary>Bé vừa ngậm kỷ vật lên (WalkKeepsake): màn đi dạo hiện dòng nhắc.</summary>
        public Action<int> Picked;

        public bool Active => _m >= 0;

        public int Moment => _m;

        public static WalkMomentView Create(Transform stage, GlowFx glow, WalkPetView pet, WalkMap map)
        {
            var go = new GameObject("WalkMoments");
            go.transform.SetParent(stage, false);
            var v = go.AddComponent<WalkMomentView>();
            v._stage = stage;
            v._glow = glow;
            v._pet = pet;
            v._map = map;
            return v;
        }

        // ------------------------------------------------------------------ bắt đầu / kết thúc

        /// <summary>Bắt đầu diễn khoảnh khắc `m` ở góc nhỏ `spot`, dài khoảng `duration` giây (bé nán lại chừng đó).</summary>
        public void Begin(int m, WalkSpot spot, float duration)
        {
            if (_m >= 0) End();
            if (spot == null || m < 0 || m >= WalkCatalog.MomentCount) return;
            _m = m;
            _spot = spot;
            _t = 0f;
            _prev = -1f;
            _dur = Mathf.Max(6f, duration);
            _fade = 0f;
            _fadeOut = -1f;
            _fadeKind = 0;
            _starT = -1f;
            _at = G(spot.At);
            _look = G(spot.Look);
            Vector3 f = _look - _at;
            f.y = 0f;
            _fwd = f.sqrMagnitude > 1e-4f ? f.normalized : Vector3.forward;
            _side = Vector3.Cross(Vector3.up, _fwd);
            _hasWater = FindWater(out _water);
            if (WalkCatalog.Moment(m).Big) Sfx.Play(SoundId.Discover, 0.4f);
            try
            {
                Setup((WalkMoment)m);
            }
            catch (Exception e)
            {
                Debug.LogError("[PawAI] Khoảnh khắc đi dạo lỗi: " + e);
                Clear();
            }
        }

        /// <summary>Hết khoảnh khắc (bé đi tiếp / về nhà): bạn thú tự rời đi, hạt sáng mờ dần. Kỷ vật chưa nhặt thì nhặt luôn.</summary>
        public void End()
        {
            if (_m < 0) return;
            foreach (Actor a in _actors)
            {
                a.Out = 0f;
                a.Scale0 = a.T != null ? a.T.localScale.x : 1f;
                _leaving.Add(a);
            }
            _actors.Clear();
            _fadeKind = _flies != null ? 1 : (WalkMoment)_m == WalkMoment.Rainbow ? 2 : 0;
            _fadeAlpha = _fade;
            _fadeOut = _fadeKind != 0 ? 0f : -1f;
            _m = -1;
            _pet.LookOverride = null;
            if (_pendingKeep >= 0) Attach();
        }

        /// <summary>Kỷ vật bé sẽ nhặt (WalkKeepsake): đợi tới nhịp hợp của khoảnh khắc rồi cúi xuống ngậm lên.</summary>
        public void Keepsake(int k)
        {
            if (k < 0 || _carry != null) return;
            _pendingKeep = k;
            float at = 2.8f;
            switch ((WalkMoment)Mathf.Max(0, _m))
            {
                case WalkMoment.SquirrelPinecone: at = 3.9f; break;
                case WalkMoment.DuckParade: at = 7f; break;
                case WalkMoment.WatchFish: at = 6.2f; break;
                case WalkMoment.ShootingStar: at = 5f; break;
                case WalkMoment.PounceLeaf: at = 4.6f; break;
            }
            _pickAt = _m >= 0 ? Mathf.Min(at, _dur - 1.5f) : 0.3f;
        }

        private void Clear()
        {
            foreach (Actor a in _actors) if (a.T != null) Destroy(a.T.gameObject);
            _actors.Clear();
            _flies = null;
            _m = -1;
            _pet.LookOverride = null;
        }

        // ------------------------------------------------------------------ dựng từng khoảnh khắc

        private void Setup(WalkMoment m)
        {
            switch (m)
            {
                case WalkMoment.ChaseButterfly:
                    for (int i = 0; i < 2; i++)
                    {
                        Transform t = ButterflyModel.Build(transform, "Butterfly" + i, Random.Range(0, 8), 1.3f, out Transform wl, out Transform wr);
                        var a = new Actor { T = t, WingL = wl, WingR = wr, Phase = i * 2.3f + Random.value, A = _look + Vector3.up * 0.6f };
                        a.B = a.A + _side * (i == 0 ? 4f : -3.5f) + Vector3.up * 2f;   // bay tới từ xa
                        a.Exit = (Vector3.up * 1.2f + _side * (i == 0 ? 1.5f : -1.5f));
                        _actors.Add(a);
                    }
                    break;
                case WalkMoment.WatchFish:
                    if (!_hasWater) break;
                    for (int i = 0; i < 2; i++)
                    {
                        Transform t = WalkCritters.Make(CritterLook.Fish, transform, "Fish" + i);
                        _actors.Add(new Actor { T = t, Body = t.Find("Body"), A = _water, Radius = i == 0 ? 0.55f : 0.35f, Phase = i * 3.1f,
                                                Speed = i == 0 ? 0.8f : -1.1f, Swim = true, Exit = Vector3.down * 0.3f });
                    }
                    break;
                case WalkMoment.DuckParade:
                {
                    Vector3 c = _at + _fwd * 1.7f;
                    float span = 2.7f;
                    for (int i = 0; i < 4; i++)
                    {
                        Transform t = WalkCritters.Make(i == 0 ? CritterLook.Duck : CritterLook.Duckling, transform, i == 0 ? "Duck" : "Duckling" + i);
                        var a = new Actor { T = t, Body = t.Find("Body"), A = c + _side * span, B = c - _side * span, Phase = i == 0 ? 0f : 0.25f + i * 0.33f };
                        a.Speed = span * 2f / Mathf.Max(6f, _dur - 2.5f);
                        a.Exit = (a.B - a.A).normalized * a.Speed;
                        Place(a, a.A);
                        t.gameObject.SetActive(false);
                        _actors.Add(a);
                    }
                    break;
                }
                case WalkMoment.RabbitFollow:
                {
                    Transform t = WalkCritters.Make(CritterLook.Rabbit, transform, "Rabbit");
                    var a = new Actor { T = t, Body = t.Find("Body"), A = _look + _side * 1.4f + _fwd * 0.6f, B = _at + _fwd * 0.95f };
                    a.Exit = (_fwd * 1.6f - _side * 0.6f).normalized * 1.3f;
                    Place(a, a.A);
                    t.localScale = Vector3.zero;
                    _actors.Add(a);
                    break;
                }
                case WalkMoment.SquirrelPinecone:
                {
                    // mặt thân thông phía bé (WalkScenery đặt cây sau chỗ bé nhìn 0,5 m / 1,2 m)
                    Vector3 tree = _look + _fwd * (_spot.Kind == WalkSpotKind.PineTrunk ? 0.1f : 0.8f);
                    Transform t = WalkCritters.Make(CritterLook.Squirrel, transform, "Squirrel");
                    var sq = new Actor { T = t, Body = t.Find("Body"), A = tree + Vector3.up * 2.4f, B = tree + Vector3.up * 1.4f };
                    sq.Exit = Vector3.up * 1.4f;
                    t.localPosition = sq.A;
                    t.localRotation = Quaternion.LookRotation(Flat(_at - tree));
                    _actors.Add(sq);
                    Transform cone = WalkCritters.Keepsake((int)WalkKeepsake.Pinecone, transform, false);
                    cone.localScale = Vector3.one * 0.2f;
                    cone.gameObject.SetActive(false);
                    _actors.Add(new Actor { T = cone, A = sq.B, B = G(_at + _fwd * 0.6f + _side * 0.15f) });
                    break;
                }
                case WalkMoment.FrogJump:
                {
                    Vector3 start = _hasWater ? G(Vector3.Lerp(_at, _water, 0.55f)) : _look;
                    if (_map.Water(start.x, start.z, out _)) start = G(_at + _fwd * 0.7f);
                    Transform t = WalkCritters.Make(CritterLook.Frog, transform, "Frog");
                    var a = new Actor { T = t, Body = t.Find("Body"), A = start, B = _hasWater ? _water : G(start + _fwd * 1.3f + _side * 0.5f) };
                    t.localPosition = start;
                    t.localRotation = Quaternion.LookRotation(Flat(a.B - a.A));
                    a.Exit = Flat(a.B - a.A).normalized * 0.6f;
                    _actors.Add(a);
                    break;
                }
                case WalkMoment.PounceLeaf:
                {
                    Color[] cols = { Prim.Hex("#D9502E"), Prim.Hex("#E88A2E"), Prim.Hex("#E8C23A"), Prim.Hex("#C8402A"), Prim.Hex("#E0A040") };
                    for (int i = 0; i < 5; i++)
                    {
                        Transform t = Prim.Group(transform, "Leaf" + i);
                        Prim.Make(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(0.09f, 0.008f, 0.075f), cols[i], false, 0.2f);
                        var a = new Actor
                        {
                            T = t, Phase = Random.value * 6f,
                            A = _look + new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(2.3f, 3.6f), Random.Range(-0.6f, 0.9f)) - _fwd * 0.5f,
                            Speed = Random.Range(0.38f, 0.55f),
                        };
                        t.localPosition = a.A;
                        _actors.Add(a);
                    }
                    break;
                }
                case WalkMoment.PounceFirefly:
                    _flies = new Vector3[14];
                    _flyPhase = new float[_flies.Length];
                    for (int i = 0; i < _flies.Length; i++)
                    {
                        _flies[i] = _look + new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.3f, 1.4f), Random.Range(-1.2f, 1.6f));
                        _flyPhase[i] = Random.value * 10f;
                    }
                    break;
                case WalkMoment.Deer:
                {
                    Vector3 stand = G(_look + _fwd * 4.5f);
                    Transform t = WalkCritters.Make(CritterLook.Deer, transform, "Deer");
                    var a = new Actor { T = t, Body = t.Find("Body"), A = G(stand + _fwd * 1.8f + _side * 0.4f), B = stand };
                    a.Exit = Flat(a.A - a.B).normalized * 0.9f;
                    Place(a, a.A);
                    t.localRotation = Quaternion.LookRotation(Flat(a.B - a.A));
                    _actors.Add(a);
                    break;
                }
                case WalkMoment.ShootingStar:
                    _starLen = 1.3f;
                    break;
            }
        }

        // ------------------------------------------------------------------ mỗi khung hình

        private void Update()
        {
            float dt = Time.deltaTime;
            TickLeaving(dt);
            TickCarry(dt);
            if (_fadeOut >= 0f) TickFadeOut(dt);
            if (_m < 0) return;
            _prev = _t;
            _t += dt;
            try
            {
                Tick((WalkMoment)_m, dt);
            }
            catch (Exception e)
            {
                Debug.LogError("[PawAI] Khoảnh khắc đi dạo lỗi: " + e);
                Clear();
            }
        }

        private void LateUpdate()
        {
            if (_carry == null) return;
            if (_carryGlow && _glow != null)
            {
                float p = 0.75f + 0.25f * Mathf.Sin(Time.time * 3f);
                _glow.Draw(new Glow { Pos = _carry.position, Color = GlowFx.Hdr(new Color(0.6f, 0.85f, 1f, 0.35f), 1.2f), Size = 0.1f * p, Shape = GlowShape.Dot });
            }
        }

        /// <summary>Giấu / hiện kỷ vật đang ngậm (bé ngậm que lúc chơi ném que).</summary>
        public void ShowCarry(bool on)
        {
            if (_carry != null) _carry.gameObject.SetActive(on);
        }

        /// <summary>Đúng lúc vừa qua mốc `time` (giây kể từ đầu khoảnh khắc).</summary>
        private bool At(float time) => _prev < time && _t >= time;

        private IPetAvatar Av => _pet.Avatar;

        private void Tick(WalkMoment m, float dt)
        {
            if (_pendingKeep >= 0 && _pickAt >= 0f && _t >= _pickAt)
            {
                _pickAt = -1f;
                Av.PlayEat();
                _attachAt = Time.time + 0.5f;
            }
            switch (m)
            {
                case WalkMoment.SniffFlower:
                    if (At(0.3f)) Av.PlayEat();
                    if (At(2.2f)) Pollen(10);
                    if (At(3.3f))
                    {
                        Av.PlayEmote(PetEmote.ShakeOff);   // hắt xì vì phấn hoa
                        PetVoicePlayer.Play(VoiceMood.Refuse, 0.3f);
                    }
                    if (At(5.5f)) Av.PlayEmote(PetEmote.Content);
                    if (Random.value < dt * 2.5f) Pollen(1);
                    break;

                case WalkMoment.ChaseButterfly:
                    TickButterflies(dt);
                    if (At(1.4f)) Av.PlayEmote(PetEmote.PawBat);
                    if (At(3.5f)) Av.PlayEmote(PetEmote.SwipeRight);
                    if (At(5.5f)) Pounce();
                    if (At(7.5f)) Av.PlayEmote(PetEmote.PawBat);
                    if (At(9.8f)) Av.PlayEmote(PetEmote.Content);
                    break;

                case WalkMoment.Dandelion:
                    if (At(0.8f)) { Av.PlayEmote(PetEmote.PawBat); Puff(26); }
                    if (At(3.2f)) { Pounce(); Puff(32); }
                    if (At(6f)) { Av.PlayEmote(PetEmote.PawBat); Puff(18); }
                    if (At(8.5f)) Av.PlayEmote(PetEmote.Content);
                    if (Random.value < dt * 1.5f) Puff(1);
                    break;

                case WalkMoment.WatchFish:
                    TickFish(dt);
                    if (At(7f)) { Av.PlayEmote(PetEmote.PawBat); Ripple(_water, 0.5f); }
                    if (At(9.5f)) Av.PlayEmote(PetEmote.Content);
                    break;

                case WalkMoment.DrinkStream:
                {
                    Vector3 w = _hasWater ? _water : _look;
                    for (int i = 0; i < 3; i++)
                    {
                        if (At(0.4f + i * 2.2f)) Av.PlayEat();
                        if (At(0.8f + i * 2.2f))
                        {
                            Ripple(w, 0.35f);
                            Sfx.Play(SoundId.LapOne, 0.4f);
                        }
                    }
                    if (At(7.2f)) Av.PlayEmote(PetEmote.LickLips);
                    if (At(9.2f)) Av.PlayEmote(PetEmote.Content);
                    break;
                }

                case WalkMoment.RollInGrass:
                    if (At(0.4f))
                    {
                        if (Av is SpeciesAvatar own) own.PlayIdle(IdleAct.RollOver, 5.4f);
                        else Av.PlayEmote(PetEmote.Flop);
                    }
                    if (At(1.4f) || At(2.6f) || At(3.8f)) Bits(_at, new Color(0.55f, 0.8f, 0.35f, 1f), 10);
                    if (At(3f)) PetVoicePlayer.Play(VoiceMood.Content, 0.35f);
                    if (At(6f)) Av.PlayEmote(PetEmote.Content);
                    break;

                case WalkMoment.ClawTree:
                    for (int i = 0; i < 4; i++)
                        if (At(0.5f + i * 0.7f))
                        {
                            Av.PlayEmote(i % 2 == 0 ? PetEmote.SwipeLeft : PetEmote.SwipeRight);
                            Sfx.Play(SoundId.Scratch, 0.35f);
                            Bits(_look + Vector3.up * 0.45f - _fwd * 0.1f, new Color(0.55f, 0.38f, 0.22f, 1f), 6, 3f);
                        }
                    if (At(4.6f)) Av.PlayEmote(PetEmote.ShakeOff);
                    if (At(6.6f)) Av.PlayEmote(PetEmote.Content);
                    break;

                case WalkMoment.DuckParade:
                    TickDucks(dt);
                    if (At(0.6f)) Av.PlayEmote(PetEmote.Content);
                    if (At(4.5f)) PetVoicePlayer.Play(VoiceMood.Surprise, 0.25f);
                    break;

                case WalkMoment.RabbitFollow:
                    TickRabbit(dt);
                    break;

                case WalkMoment.SquirrelPinecone:
                    TickSquirrel(dt);
                    break;

                case WalkMoment.FrogJump:
                    TickFrog(dt);
                    break;

                case WalkMoment.PounceLeaf:
                    TickLeaves(dt);
                    if (At(2.4f)) Av.PlayEmote(PetEmote.PawBat);
                    if (At(4f)) Pounce();
                    if (At(6f)) Av.PlayEmote(PetEmote.ButtWiggle);
                    if (At(7.2f)) Pounce();
                    if (At(9.5f)) Av.PlayEmote(PetEmote.Content);
                    break;

                case WalkMoment.PounceFirefly:
                    _fade = Mathf.MoveTowards(_fade, 1f, dt * 0.6f);
                    DrawFlies(_fade, dt);
                    if (At(1.5f)) Av.PlayEmote(PetEmote.PawBat);
                    if (At(3.6f)) { Pounce(); Scatter(); }
                    if (At(6f)) Av.PlayEmote(PetEmote.SwipeRight);
                    if (At(8.5f)) Av.PlayEmote(PetEmote.Content);
                    if (_flies != null) _pet.LookOverride = W(_flies[0]);
                    break;

                case WalkMoment.RainShelter:
                    if (At(0.4f))
                    {
                        Av.PlayEmote(PetEmote.ShakeOff);
                        _glow.Burst(_pet.Center, new Color(0.7f, 0.85f, 1f, 0.6f), 14, 1.6f, 0.06f, 0.6f, null, 4f, 1f, false, GlowShape.Dot, 0.3f);
                    }
                    if (At(2.6f)) Av.PlayEmote(PetEmote.Sigh);
                    if (At(4.2f)) Av.PlayEmote(PetEmote.Content);
                    if (At(7.5f)) Av.PlayEmote(PetEmote.NodOff);
                    if (Random.value < dt * 4f) Drip();
                    break;

                case WalkMoment.ShootingStar:
                    if (At(1f)) Star(1f);
                    if (At(5.5f)) Star(0.7f);
                    if (At(9.5f)) Star(0.55f);
                    if (At(1.6f)) PetVoicePlayer.Play(VoiceMood.Surprise, 0.3f);
                    if (At(3.5f)) Av.PlayEmote(PetEmote.Content);
                    TickStar(dt);
                    break;

                case WalkMoment.Rainbow:
                    _fade = Mathf.MoveTowards(_fade, 1f, dt / 3f);
                    _pet.LookOverride = DrawRainbow(_fade);
                    if (At(2f)) Av.PlayEmote(PetEmote.Content);
                    if (At(3.5f)) PetVoicePlayer.Play(VoiceMood.Happy, 0.35f);
                    break;

                case WalkMoment.Deer:
                    TickDeer(dt);
                    break;
            }
        }

        // ------------------------------------------------------------------ bướm, cá, vịt, thỏ, sóc, ếch, lá, nai

        private void TickButterflies(float dt)
        {
            for (int i = 0; i < _actors.Count; i++)
            {
                Actor a = _actors[i];
                Vector3 orbit = a.A + _side * (Mathf.Sin(_t * 0.9f + a.Phase) * 0.75f) + _fwd * (Mathf.Cos(_t * 0.7f + a.Phase) * 0.6f)
                                + Vector3.up * (Mathf.Sin(_t * 1.7f + a.Phase) * 0.25f);
                Vector3 p = Vector3.Lerp(a.B, orbit, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_t / 1.6f)));
                Fly(a, p, dt);
                if (i == 0 && a.T != null) _pet.LookOverride = a.T.position;
            }
        }

        /// <summary>Bướm bay tới `p`: quay đầu theo hướng bay, vỗ cánh (không có hình bướm thì vẽ đốm sáng thay).</summary>
        private void Fly(Actor a, Vector3 p, float dt)
        {
            if (a.T == null)
            {
                _glow.Draw(new Glow { Pos = W(p), Color = GlowFx.Hdr(new Color(1f, 0.8f, 0.5f, 0.8f), 1.3f), Size = 0.09f, Shape = GlowShape.Dot });
                return;
            }
            Vector3 v = p - a.T.localPosition;
            a.T.localPosition = p;
            if (v.sqrMagnitude > 1e-7f)
                a.T.localRotation = Quaternion.Slerp(a.T.localRotation, Quaternion.LookRotation(Flat(v).sqrMagnitude > 1e-7f ? Flat(v) : _fwd), 1f - Mathf.Exp(-dt * 8f));
            float ang = Mathf.Lerp(8f, 78f, 0.5f + 0.5f * Mathf.Sin(Time.time * 19f + a.Phase));
            if (a.WingR != null) a.WingR.localRotation = Quaternion.Euler(0f, 0f, ang);
            if (a.WingL != null) a.WingL.localRotation = Quaternion.Euler(0f, 0f, -ang);
        }

        private void TickFish(float dt)
        {
            for (int i = 0; i < _actors.Count; i++)
            {
                Actor a = _actors[i];
                float ang = a.Phase + _t * a.Speed;
                Vector3 p = a.A + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * a.Radius;
                p.y = _water.y - 0.07f;
                Vector3 tangent = new Vector3(-Mathf.Sin(ang), 0f, Mathf.Cos(ang)) * Mathf.Sign(a.Speed);
                // cá thứ 2 nhảy vọt khỏi mặt nước 1 lần
                if (i == 1 && _t > 4f && _t < 4.8f)
                {
                    float u = (_t - 4f) / 0.8f;
                    p.y = _water.y - 0.07f + Mathf.Sin(u * Mathf.PI) * 0.4f;
                    tangent += Vector3.up * Mathf.Cos(u * Mathf.PI) * 1.2f;
                }
                if (i == 1 && (At(4f) || At(4.8f)))
                {
                    Splash(new Vector3(p.x, _water.y, p.z), 0.6f);
                    if (At(4f)) PetVoicePlayer.Play(VoiceMood.Surprise, 0.3f);
                }
                if (i == 1 && At(4.25f)) Av.PlayHop();
                a.T.localPosition = p;
                a.T.localRotation = Quaternion.LookRotation(tangent);
                if (a.Body != null) a.Body.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 10f + a.Phase) * 14f, 0f);
                if (Random.value < dt * 0.7f) Ripple(new Vector3(p.x, _water.y, p.z), 0.3f);
                if (i == 0) _pet.LookOverride = a.T.position;
            }
        }

        private void TickDucks(float dt)
        {
            for (int i = 0; i < _actors.Count; i++)
            {
                Actor a = _actors[i];
                float span = (a.B - a.A).magnitude;
                float d = (_t - 0.8f - a.Phase * 1.15f) * a.Speed;
                bool show = d >= 0f && d <= span + 0.5f;
                if (a.T.gameObject.activeSelf != show) a.T.gameObject.SetActive(show);
                if (!show) continue;
                Vector3 p = Vector3.LerpUnclamped(a.A, a.B, d / Mathf.Max(0.01f, span));
                Place(a, p);
                a.T.localRotation = Quaternion.LookRotation(Flat(a.B - a.A));
                Waddle(a, i, a.Swim ? 0.3f : 1f);
                if (i == 0) _pet.LookOverride = a.T.position + Vector3.up * 0.2f;
                if (i > 0 && Random.value < dt * 0.25f) Sfx.Play(SoundId.BirdC, 0.12f, 1.35f);   // vịt con kêu chiêm chiếp
            }
        }

        private void Waddle(Actor a, int i, float amount)
        {
            if (a.Body == null) return;
            float w = Time.time * 9f + i;
            a.Body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(w) * 8f * amount);
            a.Body.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(w)) * 0.012f * amount);
        }

        private void TickRabbit(float dt)
        {
            if (_actors.Count == 0) return;
            Actor a = _actors[0];
            Vector3 pet = _at;
            if (_t < 1.2f)
            {
                a.T.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_t / 0.45f));   // ló ra khỏi bụi cỏ
                a.T.localRotation = Quaternion.LookRotation(Flat(pet - a.A));
            }
            else if (_t < 3.2f) HopAlong(a, a.A, a.B, 1.2f, 3.2f, 3);
            else if (_t < 6.2f)
            {
                Place(a, a.B);
                a.T.localRotation = Quaternion.Slerp(a.T.localRotation, Quaternion.LookRotation(Flat(pet - a.B)), 1f - Mathf.Exp(-dt * 6f));
                if (a.Body != null) a.Body.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 14f) * (_t % 1.6f < 0.25f ? 6f : 0f), 0f, 0f);   // khịt mũi
            }
            else
            {
                Vector3 away = a.B + a.Exit.normalized * 3.2f;
                HopAlong(a, a.B, away, 6.2f, 6.2f + 2.4f, 4);
                if (_t > 8.6f) Place(a, away);
            }
            if (At(1.3f)) PetVoicePlayer.Play(VoiceMood.Surprise, 0.3f);
            if (At(4f)) { Av.PlayHop(); _pet.Fx.Hearts(1); PetVoicePlayer.Play(VoiceMood.Happy, 0.35f); }
            if (At(6.4f)) Av.PlayEmote(PetEmote.ButtWiggle);
            _pet.LookOverride = a.T.position + Vector3.up * 0.15f;
        }

        /// <summary>Nhảy từng cú từ `from` tới `to` trong khoảng thời gian [t0, t1].</summary>
        private void HopAlong(Actor a, Vector3 from, Vector3 to, float t0, float t1, int hops)
        {
            float u = Mathf.Clamp01((_t - t0) / Mathf.Max(0.01f, t1 - t0));
            Vector3 p = G(Vector3.Lerp(from, to, u));
            p.y += Mathf.Abs(Mathf.Sin(u * hops * Mathf.PI)) * 0.14f;
            a.T.localPosition = p;
            Vector3 dir = Flat(to - from);
            if (dir.sqrMagnitude > 1e-5f) a.T.localRotation = Quaternion.LookRotation(dir);
        }

        private void TickSquirrel(float dt)
        {
            if (_actors.Count < 2) return;
            Actor sq = _actors[0], cone = _actors[1];
            if (_t < 1.1f) sq.T.localPosition = Vector3.Lerp(sq.A, sq.B, Mathf.SmoothStep(0f, 1f, _t / 1.1f));   // chạy xuống thân cây
            if (sq.Body != null)
            {
                float chatter = _t > 5f && _t < 6.2f ? 1f + 0.06f * Mathf.Sin(Time.time * 40f) : 1f;
                sq.Body.localScale = new Vector3(1f, chatter, 1f);
                sq.Body.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 5f) * 3f, 0f, 0f);
            }
            if (At(2.5f))
            {
                cone.T.gameObject.SetActive(true);
                cone.T.localPosition = sq.B + Vector3.up * 0.12f + _fwd * 0.08f;
                Vector3 toLand = cone.B - cone.T.localPosition;
                cone.Vel = new Vector3(toLand.x, 0f, toLand.z) / 0.62f;   // rơi khoảng 0,6 giây
                Sfx.Play(SoundId.PlantPop, 0.25f, 1.1f);
            }
            if (cone.T.gameObject.activeSelf && !cone.Landed)
            {
                cone.Vel.y -= 9.8f * dt;
                cone.T.localPosition += cone.Vel * dt;
                cone.T.localRotation *= Quaternion.Euler(400f * dt, 0f, 150f * dt);
                float ground = _map.FootY(cone.T.localPosition.x, cone.T.localPosition.z) + 0.03f;
                if (cone.T.localPosition.y <= ground)
                {
                    Vector3 p = cone.T.localPosition;
                    p.y = ground;
                    cone.T.localPosition = p;
                    if (cone.Vel.y < -2.5f) cone.Vel = new Vector3(cone.Vel.x * 0.3f, -cone.Vel.y * 0.3f, cone.Vel.z * 0.3f);   // nảy 1 cái
                    else cone.Landed = true;
                    Sfx.Play(SoundId.Place, 0.25f, 1.25f);
                }
            }
            if (At(3.15f)) Pounce();
            if (At(5f)) PetVoicePlayer.Play(VoiceMood.Happy, 0.3f);
            if (At(7.2f)) Av.PlayEmote(PetEmote.Content);
            if (At(8f)) sq.Out = 0f;   // sóc leo lên ngọn
            if (sq.Out >= 0f) sq.T.localPosition += Vector3.up * dt * 1.2f;
            _pet.LookOverride = cone.T.gameObject.activeSelf && _t < 6f ? cone.T.position : sq.T.position;
            // bé ngậm quả thông: quả dưới đất biến mất đúng lúc bé ngậm lên
            if (_carry != null && _pendingKeep < 0 && cone.T.gameObject.activeSelf && _carryKeep == (int)WalkKeepsake.Pinecone) cone.T.gameObject.SetActive(false);
        }

        private int _carryKeep = -1;

        private void TickFrog(float dt)
        {
            if (_actors.Count == 0) return;
            Actor a = _actors[0];
            if (_t < 3.4f)
            {
                // phập phồng cổ họng
                if (a.Body != null) a.Body.localScale = new Vector3(1f, 1f + 0.07f * Mathf.Max(0f, Mathf.Sin(Time.time * 11f)), 1f);
            }
            else if (_t < 4.1f && !a.Landed)
            {
                float u = (_t - 3.4f) / 0.7f;
                Vector3 p = Vector3.Lerp(a.A, a.B, u);
                p.y = Mathf.Lerp(a.A.y, a.B.y, u) + Mathf.Sin(u * Mathf.PI) * 0.45f;
                a.T.localPosition = p;
                if (a.Body != null) a.Body.localScale = new Vector3(0.9f, 1.15f, 1.1f);
            }
            else if (!a.Landed)
            {
                a.Landed = true;
                a.T.localPosition = a.B;
                if (a.Body != null) a.Body.localScale = Vector3.one;
                if (_hasWater)
                {
                    Splash(a.B, 0.8f);
                    a.T.gameObject.SetActive(false);   // tõm xuống nước
                }
            }
            if (At(1.5f)) PetVoicePlayer.Play(VoiceMood.Ask, 0.25f);
            if (At(3.6f)) PetVoicePlayer.Play(VoiceMood.Surprise, 0.3f);
            if (At(4.2f)) Av.PlayHop();
            if (At(6f)) Av.PlayEmote(PetEmote.Content);
            if (At(5f) && _hasWater) Ripple(a.B, 0.6f);
            _pet.LookOverride = a.T.position + Vector3.up * 0.05f;
        }

        private void TickLeaves(float dt)
        {
            Transform lowest = null;
            float low = float.MaxValue;
            foreach (Actor a in _actors)
            {
                if (a.Landed) continue;
                Vector3 p = a.T.localPosition;
                p.y -= a.Speed * dt;
                p += (_side * Mathf.Cos(Time.time * 1.6f + a.Phase) * 0.55f + _fwd * Mathf.Sin(Time.time * 1.1f + a.Phase) * 0.2f) * dt;
                float ground = _map.FootY(p.x, p.z) + 0.01f;
                if (p.y <= ground)
                {
                    p.y = ground;
                    a.Landed = true;
                    a.T.localRotation = Quaternion.Euler(0f, a.Phase * 57f, 0f);
                }
                else a.T.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 2.3f + a.Phase) * 35f, a.Phase * 57f + Time.time * 40f, Mathf.Cos(Time.time * 1.9f + a.Phase) * 30f);
                a.T.localPosition = p;
                if (p.y < low)
                {
                    low = p.y;
                    lowest = a.T;
                }
            }
            _pet.LookOverride = lowest != null ? lowest.position : (Vector3?)null;
        }

        private void TickDeer(float dt)
        {
            if (_actors.Count == 0) return;
            Actor a = _actors[0];
            float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_t / 2.4f));   // bước ra khỏi bìa rừng
            Place(a, Vector3.Lerp(a.A, a.B, u));
            if (_t > 2.4f) a.T.localRotation = Quaternion.Slerp(a.T.localRotation, Quaternion.LookRotation(Flat(_at - a.B)), 1f - Mathf.Exp(-dt * 2f));
            if (a.Body != null)
            {
                float graze = _t > 2.4f && _t < 5.2f ? 1f : 0f;   // cúi gặm cỏ rồi ngẩng lên nhìn bé
                float pitch = Mathf.Lerp(a.Body.localEulerAngles.x > 180f ? a.Body.localEulerAngles.x - 360f : a.Body.localEulerAngles.x, graze * 9f, 1f - Mathf.Exp(-dt * 3f));
                a.Body.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                a.Body.localPosition = Vector3.up * (u < 1f ? Mathf.Abs(Mathf.Sin(_t * 5f)) * 0.02f : 0f);
            }
            if (At(5.4f)) PetVoicePlayer.Play(VoiceMood.Content, 0.2f);
            _pet.LookOverride = a.T.position + Vector3.up * 1f;
        }

        // ------------------------------------------------------------------ hạt sáng: phấn hoa, bồ công anh, gợn nước, đom đóm, sao băng, cầu vồng

        private void Pollen(int n)
        {
            for (int i = 0; i < n; i++)
                _glow.Emit(new Glow
                {
                    Pos = W(_look + Vector3.up * Random.Range(0.12f, 0.3f) + Random.insideUnitSphere * 0.12f),
                    Vel = Vector3.up * Random.Range(0.08f, 0.22f) + Random.insideUnitSphere * 0.08f,
                    Color = GlowFx.Hdr(new Color(1f, 0.9f, 0.45f, 0.8f), 1.2f), EndColor = new Color(1f, 0.9f, 0.5f, 0f),
                    Size = 0.035f, EndSize = 0.02f, Life = Random.Range(1.2f, 2.2f), Drag = 0.6f, FadeIn = 0.2f, Shape = GlowShape.Dot,
                });
        }

        /// <summary>Hạt bồ công anh bay theo gió.</summary>
        private void Puff(int n)
        {
            Vector3 wind = (_side * 0.85f + _fwd * 0.3f).normalized;
            if (n > 3) Sfx.Play(SoundId.Breeze, 0.25f, 1.3f);
            for (int i = 0; i < n; i++)
                _glow.Emit(new Glow
                {
                    Pos = W(_look + Vector3.up * Random.Range(0.2f, 0.38f) + Random.insideUnitSphere * 0.1f),
                    Vel = wind * Random.Range(0.45f, 1.1f) + Vector3.up * Random.Range(0.15f, 0.45f) + Random.insideUnitSphere * 0.12f,
                    Color = GlowFx.Hdr(new Color(1f, 1f, 0.97f, 0.9f), 1.15f), EndColor = new Color(1f, 1f, 1f, 0f),
                    Size = 0.075f, EndSize = 0.06f, Life = Random.Range(4f, 6.5f), Drag = 0.25f, Gravity = -0.03f, FadeIn = 0.05f,
                    Shape = i % 3 == 0 ? GlowShape.Feather : GlowShape.Dot, Angle = Random.Range(0f, 360f), Spin = Random.Range(-40f, 40f), Opacity = 0.35f,
                });
        }

        private void Ripple(Vector3 local, float size)
        {
            Vector3 p = local;
            if (_map.Water(p.x, p.z, out float s)) p.y = s;
            _glow.Ring(W(p + Vector3.up * 0.02f), new Color(0.85f, 0.95f, 1f, 0.5f), size * 0.2f, size, 1.4f, true);
        }

        private void Splash(Vector3 local, float size)
        {
            Ripple(local, size);
            _glow.Burst(W(local + Vector3.up * 0.03f), new Color(0.8f, 0.92f, 1f, 0.7f), 12, 1.8f * size, 0.05f, 0.7f, null, 6f, 0.8f, false, GlowShape.Dot, 0.35f);
            Sfx.Play(SoundId.SplashSmall, 0.4f);
        }

        private void Bits(Vector3 local, Color c, int n, float gravity = 1.5f)
        {
            _glow.Burst(W(local + Vector3.up * 0.08f), c, n, 0.9f, 0.04f, 0.8f, null, gravity, 2f, false, GlowShape.Dot, 0.6f);
        }

        private void Drip()
        {
            Vector3 p = _look + new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(1.8f, 2.6f), Random.Range(-1.2f, 1.2f));
            _glow.Emit(new Glow
            {
                Pos = W(p), Vel = Vector3.down * 2.2f, Color = new Color(0.75f, 0.88f, 1f, 0.5f), EndColor = new Color(0.75f, 0.88f, 1f, 0.2f),
                Size = 0.025f, EndSize = 0.025f, Life = 0.9f, Gravity = 4f, Stretch = 4f, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity, Opacity = 0.3f,
            });
        }

        private void DrawFlies(float alpha, float dt)
        {
            if (_flies == null) return;
            for (int i = 0; i < _flies.Length; i++)
            {
                float ph = _flyPhase[i];
                Vector3 drift = new Vector3(Mathf.Sin(Time.time * 0.7f + ph) * 0.35f, Mathf.Sin(Time.time * 1.1f + ph * 1.3f) * 0.2f, Mathf.Cos(Time.time * 0.6f + ph) * 0.35f);
                Vector3 p = W(_flies[i] + drift);
                float blink = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Time.time * 2.6f + ph * 2f), 2f) * alpha;
                if (blink < 0.02f) continue;
                _glow.Draw(new Glow { Pos = p, Color = GlowFx.Hdr(new Color(0.85f, 1f, 0.45f, blink), 2.4f), Size = 0.07f, Shape = GlowShape.Dot });
                _glow.Draw(new Glow { Pos = p, Color = new Color(0.8f, 1f, 0.4f, 0.22f * blink), Size = 0.32f, Shape = GlowShape.Dot });
            }
        }

        /// <summary>Bé vồ trượt: đom đóm gần bé bay tản ra chỗ khác.</summary>
        private void Scatter()
        {
            if (_flies == null) return;
            for (int i = 0; i < _flies.Length; i++)
            {
                Vector3 off = _flies[i] - _at;
                off.y = 0f;
                if (off.magnitude < 1.4f) _flies[i] += (off.sqrMagnitude > 1e-4f ? off.normalized : _side) * 0.9f + Vector3.up * 0.4f;
            }
        }

        private void Star(float size)
        {
            float s = Random.value < 0.5f ? 1f : -1f;
            _starFrom = _at + _fwd * 90f + _side * (35f * s) + Vector3.up * Random.Range(46f, 56f);
            _starTo = _starFrom - _side * (55f * s) - Vector3.up * Random.Range(12f, 18f);
            _starT = 0f;
            _starLen = 1.2f;
            _fade = size;
        }

        private void TickStar(float dt)
        {
            _pet.LookOverride = W(_at + _fwd * 90f + Vector3.up * 45f);
            if (_starT < 0f) return;
            _starT += dt;
            float u = _starT / _starLen;
            if (u >= 1f)
            {
                _glow.Twinkle(W(_starTo), GlowFx.Hdr(new Color(0.85f, 0.92f, 1f, 1f), 2f), 3.5f * _fade, 0.6f);
                _starT = -1f;
                return;
            }
            Vector3 head = W(Vector3.Lerp(_starFrom, _starTo, u));
            Vector3 vel = (W(_starTo) - W(_starFrom)) / _starLen;
            float a = Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI);
            _glow.Draw(new Glow { Pos = head, Color = GlowFx.Hdr(new Color(0.9f, 0.95f, 1f, a), 3f), Size = 2.2f * _fade, Shape = GlowShape.Star, Angle = _starT * 200f });
            _glow.Emit(new Glow
            {
                Pos = head, Vel = vel * 0.08f, Color = GlowFx.Hdr(new Color(0.75f, 0.85f, 1f, 0.8f * a), 2f), EndColor = new Color(0.6f, 0.7f, 1f, 0f),
                Size = 1.4f * _fade, EndSize = 0.2f, Life = 0.8f, Shape = GlowShape.Dot,
            });
        }

        private static readonly Color[] Bands =
        {
            new Color(1f, 0.42f, 0.42f), new Color(1f, 0.68f, 0.35f), new Color(1f, 0.93f, 0.45f),
            new Color(0.5f, 0.9f, 0.5f), new Color(0.45f, 0.7f, 1f), new Color(0.68f, 0.52f, 1f),
        };

        /// <summary>Vẽ cầu vồng xa phía trước (6 dải màu nhạt). Trả về chỗ đỉnh cầu vồng để bé ngẩng nhìn.</summary>
        private Vector3 DrawRainbow(float alpha)
        {
            Vector3 c = W(_at + _fwd * 150f - Vector3.up * 25f);
            Vector3 u = _stage.TransformDirection(_side), v = _stage.TransformDirection(Vector3.up);
            for (int i = 0; i < Bands.Length; i++)
            {
                Color col = Bands[i];
                col.a = 0.28f * alpha;
                _glow.DrawArc(new ArcGlow
                {
                    Center = c, U = u, V = v, Radius = 82f - i * 2.6f, From = 18f, To = 162f, Width = 3f,
                    Color = col, EndColor = col, Shape = GlowShape.Streak, Opacity = 0f,
                });
            }
            return c + v * 55f;
        }

        private void TickFadeOut(float dt)
        {
            _fadeOut += dt;
            float a = 1f - Mathf.Clamp01(_fadeOut / 2f);
            if (_fadeKind == 1) DrawFlies(a, dt);
            else if (_fadeKind == 2) DrawRainbow(a * _fadeAlpha);
            if (a > 0f) return;
            _fadeOut = -1f;
            _fadeKind = 0;
            _flies = null;
        }

        // ------------------------------------------------------------------ bé vồ, bạn thú rời đi, kỷ vật

        private void Pounce()
        {
            Av.PlayHop();
            Sfx.Play(SoundId.Pounce, 0.3f);
        }

        private void TickLeaving(float dt)
        {
            for (int i = _leaving.Count - 1; i >= 0; i--)
            {
                Actor a = _leaving[i];
                if (a.T == null)
                {
                    _leaving.RemoveAt(i);
                    continue;
                }
                a.Out += dt;
                Vector3 next = a.T.localPosition + a.Exit * dt;
                if (a.WingL != null) Fly(a, next, dt);
                else a.T.localPosition = next;
                if (a.Out > 0.9f) a.T.localScale = Vector3.one * (a.Scale0 * Mathf.Max(0f, 1f - (a.Out - 0.9f) / 0.6f));
                if (a.Out > 1.5f)
                {
                    Destroy(a.T.gameObject);
                    _leaving.RemoveAt(i);
                }
            }
        }

        private void TickCarry(float dt)
        {
            if (_attachAt >= 0f && Time.time >= _attachAt) Attach();
        }

        /// <summary>Bé ngậm kỷ vật lên: món nhỏ hiện ở miệng, lấp lánh, kêu "ting".</summary>
        private void Attach()
        {
            _attachAt = -1f;
            _pickAt = -1f;
            int k = _pendingKeep;
            _pendingKeep = -1;
            if (k < 0 || _carry != null || _pet == null || _pet.Avatar == null) return;
            Transform head = _pet.Avatar.HeadAnchor;
            if (head == null) return;
            Vector3 at = _pet.Avatar.MouthPosition;
            _carry = WalkCritters.Keepsake(k, head);   // gắn hẳn vào đầu: bé cúi, ngoái, chạy thì món vẫn nằm đúng trong miệng
            _carry.localPosition = head.InverseTransformPoint(at);
            _carry.localRotation = Quaternion.identity;
            _carry.localScale = Vector3.one * _pet.Avatar.HeadRadius;
            _carryKeep = k;
            _carryGlow = WalkCatalog.RareKeepsake(k);
            _glow.Twinkle(at + Vector3.up * 0.08f, GlowFx.Hdr(new Color(1f, 0.95f, 0.7f, 1f), 1.8f), 0.35f, 0.7f);
            Sfx.Play(SoundId.Treasure, 0.35f);
            Picked?.Invoke(k);
        }

        // ------------------------------------------------------------------ toạ độ

        private Vector3 W(Vector3 local) => _stage.TransformPoint(local);

        private Vector3 G(NVec2 p) => new Vector3(p.X, _map.FootY(p.X, p.Y), p.Y);

        private Vector3 G(Vector3 p) => new Vector3(p.x, _map.FootY(p.x, p.z), p.z);

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v : Vector3.forward;
        }

        /// <summary>Đặt bạn thú lên đất / mặt nước (đang bơi thì chìm nửa thân).</summary>
        private void Place(Actor a, Vector3 p)
        {
            if (_map.Water(p.x, p.z, out float s))
            {
                a.Swim = true;
                p.y = s - 0.04f;
            }
            else
            {
                a.Swim = false;
                p.y = _map.FootY(p.x, p.z);
            }
            a.T.localPosition = p;
        }

        /// <summary>Chỗ mặt nước gần góc nhỏ (suối / hồ): dò dọc hướng bé nhìn rồi dò vòng quanh.</summary>
        private bool FindWater(out Vector3 at)
        {
            at = default;
            if (_map.Water(_look.x, _look.z, out float s0))
            {
                at = new Vector3(_look.x, s0, _look.z);
                return true;
            }
            for (float d = 0.5f; d <= 5f; d += 0.25f)
            {
                Vector3 q = _at + _fwd * d;
                if (_map.Water(q.x, q.z, out float s))
                {
                    at = new Vector3(q.x, s, q.z) + _fwd * 0.4f;
                    if (_map.Water(at.x, at.z, out float s2)) at.y = s2;
                    else at = new Vector3(q.x, s, q.z);
                    return true;
                }
            }
            for (int i = 0; i < 12; i++)
            {
                float ang = i * 30f * Mathf.Deg2Rad;
                for (float r = 0.8f; r <= 2.5f; r += 0.4f)
                {
                    Vector3 q = _look + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * r;
                    if (_map.Water(q.x, q.z, out float s))
                    {
                        at = new Vector3(q.x, s, q.z);
                        return true;
                    }
                }
            }
            return false;
        }

        private void OnDestroy()
        {
            foreach (Actor a in _leaving) if (a.T != null) Destroy(a.T.gameObject);
            _leaving.Clear();
        }
    }
}
