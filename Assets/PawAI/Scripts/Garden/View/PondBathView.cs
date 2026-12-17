using System;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;
using UnityEngine.AI;
using NVec2 = System.Numerics.Vector2;
using Random = UnityEngine.Random;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Tắm thật ở hồ (Phase 21.5). Lúc bộ não cho bé tắm, view này cầm thân bé (NavMeshAgent thôi đẩy thân — lòng hồ không nằm trên NavMesh)
    /// và chạy kịch bản <see cref="BathPlan"/> (C# thuần): lội xuống theo bãi cát, ngâm / bơi / té nước theo loài, lội lên, lắc mình
    /// văng nước, rồi trả thân cho NavMeshAgent để bé đứng chải lông trên bờ. Thân bé chìm theo độ sâu thật của hồ (mặt nước trong nên
    /// thấy thân dưới nước), gợn sóng tròn quanh bé (shader nước), nước té, giọt nước nhỏ từ lông, lông ướt tới mực nước rồi khô dần.
    /// Bị gọi giữa chừng (chạm bé, bảo bé đi chỗ khác...) thì lội nhanh lên bờ rồi mới trả thân.
    /// Vườn phẳng cũ (không có địa hình) hoặc bé chưa tới bãi tắm → không cầm thân (PetController giữ hoạt cảnh tắm cũ tại chỗ).
    /// Chỉ là hình: luật tắm (sạch, vui, thời gian) vẫn ở PetBrain / CareActionService.
    /// </summary>
    /// <summary>Thời tiết ngay chỗ bé đứng (cho lông ướt mưa / khô theo nắng).</summary>
    public readonly struct BathWeather
    {
        public readonly float Rain, Cover, SunHeat;
        public readonly bool Raining;

        public BathWeather(float rain, float cover, float sunHeat, bool raining)
        {
            Rain = rain;
            Cover = cover;
            SunHeat = sunHeat;
            Raining = raining;
        }

        public static BathWeather Calm => new BathWeather(0f, 0f, 0f, false);
    }

    public sealed partial class PondBathView : MonoBehaviour
    {
        private static readonly Color Drop = new Color(0.75f, 0.84f, 0.95f, 0.7f);
        private static readonly Color Foam = new Color(0.86f, 0.93f, 0.98f, 0.55f);

        /// <summary>Bé đứng xa bãi tắm hơn chừng này (kẹt đường, hết giờ đi) thì tắm kiểu cũ tại chỗ.</summary>
        private const float MaxEntryDistance = 1.6f;

        private NavMeshAgent _agent;
        private GlowFx _fx;
        private float _seconds = 9f;
        private GardenTerrain _terrain;
        private BathPlan _plan;
        private readonly PetWetness _wet = new PetWetness();
        private Species _species;

        private bool _controls, _handling, _tried, _exiting, _inWater, _spoken;
        private float _t, _exitT, _exitDur, _beat, _wakeT, _stepT, _dripT, _spoutT = -1f, _ripple, _speed, _yFix;
        private int _beats, _shakeBursts, _dunkState;
        private float _shiverT;
        private NVec2 _exitFrom;
        private BathStage _stage;
        private Vector3 _last, _ripplePos;

        /// <summary>Cảnh vật (gợn sóng quanh bé trên shader nước). null = không gợn.</summary>
        public GardenScenery Scenery { get; set; }

        /// <summary>Bé kêu (dấu nhỏ trên đầu) — GardenScene nối vào PetTalkView.</summary>
        public Action<PetLine> Voice { get; set; }

        /// <summary>View đang cầm thân bé (PetController thôi đẩy NavMeshAgent, thôi tự quay bé).</summary>
        public bool Controls => _controls;

        /// <summary>Lần tắm này do view chạy (kể cả lúc đã lên bờ chải lông, bộ não vẫn đang đếm giờ tắm).</summary>
        public bool Handling => _handling;

        /// <summary>Đang ở dưới nước (bật tiếng sủi nước).</summary>
        public bool InWater => _controls && _inWater;

        /// <summary>Tốc độ thân lúc view cầm thân (m/giây) — cho dáng đi / bơi.</summary>
        public float Speed => _controls ? _speed : 0f;

        /// <summary>Lông ướt 0..1 + mực ướt (m tính từ chân) cho AvatarLook.</summary>
        public float Wet => _wet.Wet;
        public float WetLine => _wet.Line;

        /// <summary>Ướt mưa 0..1 (ướt từ trên xuống) cho AvatarLook.RainWet.</summary>
        public float RainWet => _wet.Rain;

        /// <summary>Ướt nhiều nhất (tắm hay mưa) — bộ não đọc để biết bé đã ướt sũng chưa.</summary>
        public float WetAny => _wet.Any;

        /// <summary>
        /// Thời tiết ngay chỗ bé đứng (GardenScene nối vào): mưa 0..1, độ che (tán cây / nhà ngủ) 0..1, nắng gắt 0..1, đang mưa.
        /// null = không có thời tiết (lông khô theo tốc độ thường).
        /// </summary>
        public Func<Vector3, BathWeather> Weather { get; set; }

        /// <summary>Chỗ bé đứng trên NavMesh (bờ hồ) lúc view cầm thân — bộ não tính đường đi từ đây.</summary>
        public Vector3 Anchor { get; private set; }

        /// <summary>Kiểu tắm của lần tắm gần nhất (bảng DEV).</summary>
        public BathStyle Style => _plan != null ? _plan.Style : BathRules.StyleOf(_species);

        /// <summary>Lần tắm gần nhất bộ não chọn (bảng DEV): kiểu tắm / cảm giác / làm khô.</summary>
        public string ChoiceText => _plan != null ? _plan.Style + " · " + _plan.Feel + " · " + _plan.Dry : "-";

        /// <summary>Bộ não chọn lần tắm này (PetController nối vào PetBrain.Bath). null = kiểu quen của loài.</summary>
        public Func<BathChoice> Choice { get; set; }

        /// <summary>Lắc mình xong bé ngồi trên bờ chờ bạn lấy khăn lau (PetController hiện khăn gấp cạnh bé + nhắc bạn).</summary>
        public event Action TowelAsked;

        /// <summary>Bé đang ngồi chờ bạn lau khăn.</summary>
        public bool WaitingForTowel => _controls && !_exiting && _stage == BathStage.DryWait;

        public static PondBathView Attach(GameObject pet, NavMeshAgent agent, float batheSeconds)
        {
            var v = pet.AddComponent<PondBathView>();
            v._agent = agent;
            v._seconds = Mathf.Max(1f, batheSeconds);
            // hạt nước tính bằng tọa độ thế giới: gắn vào gốc vườn (đứng yên), không gắn vào bé (đang đi)
            Transform root = pet.transform.parent != null ? pet.transform.parent : pet.transform;
            v._fx = GlowFx.Create(root, 420);
            return v;
        }

        private void OnDestroy()
        {
            if (_fx != null) Destroy(_fx.gameObject);
        }

        /// <summary>Lau khăn (CareKind.Wipe): khô lông ngay.</summary>
        public void TowelDry() => _wet.Clear();

        /// <summary>
        /// Bạn xoa khăn lên lông ướt (17/12): bớt ướt `amount`, nước vắt ra nhỏ giọt dưới khăn ở `hand`. true = lông vừa khô hẳn dưới khăn.
        /// </summary>
        public bool TowelRub(float amount, Vector3 hand)
        {
            float before = _wet.Any;
            if (before <= 0f) return false;
            _wet.Rub(amount);
            if (_fx != null)
                for (int i = 0; i < 2; i++)
                {
                    Vector2 r = Random.insideUnitCircle * 0.08f;
                    _fx.Emit(new Glow
                    {
                        Pos = hand + new Vector3(r.x, -0.04f, r.y), Vel = new Vector3(r.x, -0.4f, r.y), Color = Drop, EndColor = Drop,
                        Size = 0.022f, EndSize = 0.012f, Life = 0.4f, Gravity = 9f, Drag = 0.2f, Opacity = 0.35f,
                        Shape = GlowShape.Dot, Facing = GlowFacing.Camera,
                    });
                }
            return before >= 0.03f && _wet.Any < 0.03f;
        }

        /// <summary>Cọ người trong bụi / lăn cỏ cho khô (tập tính sau tắm): bớt ướt `amount`.</summary>
        public void RubDry(float amount) => _wet.Rub(amount);

        /// <summary>Bảng DEV: ướt sũng tới `line` m tính từ chân (xem lông ướt mà không cần tắm).</summary>
        public void WetForDebug(float line) => _wet.Splash(line, 1f);

        /// <summary>
        /// Gọi mỗi frame từ PetController (ngay sau bộ não). true = view đang cầm thân bé frame này.
        /// </summary>
        public bool Step(float dt, PetActivity activity, IPetAvatar avatar, PetDna dna)
        {
            if (avatar == null) return false;
            if (_fs != FetchStage.None) return DriveFetch(dt, activity, avatar);   // đang bơi ra vớt bóng (PondBathView.Fetch.cs)
            bool bathing = activity == PetActivity.Bathing;
            if (!_controls)
            {
                if (!bathing)
                {
                    _tried = false;
                    _handling = false;
                }
                else if (!_tried)
                {
                    _tried = true;   // mỗi lần bộ não cho tắm chỉ thử 1 lần (không được thì PetController tắm kiểu cũ)
                    _handling = Begin(avatar, dna);
                    if (!_handling) _plan = null;
                }
                if (!_controls)
                {
                    Ashore(dt, avatar, activity);
                    return false;
                }
            }
            if (!bathing && !_exiting) StartExit();
            return Drive(dt, avatar);
        }

        /// <summary>Dừng ngay (vào màn đấu, bé mất, dựng lại hình): đặt bé về bờ, trả thân cho NavMeshAgent.</summary>
        public void Abort(IPetAvatar avatar)
        {
            if (!_controls) return;
            AbortFetch();
            Vector3 entry = _plan.Entry.ToGarden();
            transform.position = entry;
            Release(avatar, false);
            _ripple = 0f;
            if (Scenery != null) Scenery.Ripple = Vector4.zero;
        }

        // ------------------------------------------------------------------ bắt đầu / kết thúc

        private bool Begin(IPetAvatar avatar, PetDna dna)
        {
            GardenTerrain t = GardenGround.Terrain;
            if (t == null || _agent == null || !_agent.isOnNavMesh) return false;
            NVec2 here = transform.position.ToGround();
            if (NVec2.Distance(here, t.Pond.BeachPoint(0.35f)) > MaxEntryDistance) return false;
            float body = avatar.HeadTop.y - transform.position.y;
            if (!(body > 0.1f)) body = 0.6f;   // (cả NaN)
            _species = dna != null ? (Species)dna.Species : Species.Cat;
            _terrain = t;
            BathChoice choice = Choice != null ? Choice() : BathChoice.Plain(_species);   // bộ não chọn tắm kiểu gì lần này (17/12)
            _plan = BathRules.Plan(t, here, choice, body, BathMood.Seconds(choice, _seconds), Random.Range(0, 1 << 16));
            _t = 0f;
            _exiting = false;
            _inWater = false;
            _spoken = false;
            _stage = BathStage.WadeIn;
            _beat = 0.35f;
            _beats = 0;
            _wakeT = 0f;
            _stepT = 0.2f;
            _spoutT = -1f;
            _shakeBursts = 0;
            _dunkState = 0;
            _shiverT = 1.2f;
            _speed = 0f;
            _last = transform.position;
            _yFix = transform.position.y - _plan.RootHeight(t, here);   // NavMesh hơi lệch mặt đất: hòa dần, không giật
            Anchor = transform.position;
            _agent.isStopped = true;
            _agent.ResetPath();
            _agent.updatePosition = false;
            _agent.updateRotation = false;
            _controls = true;
            return true;
        }

        /// <summary>Bị gọi giữa chừng: lội nhanh về chỗ xuống nước.</summary>
        private void StartExit()
        {
            BathStage s = _plan.StageAt(_t, out _);
            if (s == BathStage.Shake || s == BathStage.DryWait || s == BathStage.Done)   // đã lên bờ: trả thân luôn (bạn tới lau: bé ngồi yên cho lau)
            {
                _exitFrom = _plan.Entry;
                _exitDur = 0.01f;
            }
            else
            {
                _exitFrom = transform.position.ToGround();
                _exitDur = Mathf.Clamp(NVec2.Distance(_exitFrom, _plan.Entry) / 1.3f, 0.3f, 1.6f);
            }
            _exitT = 0f;
            _exiting = true;
        }

        private void Release(IPetAvatar avatar, bool groom)
        {
            _controls = false;
            _exiting = false;
            _inWater = false;
            avatar?.SetWater(false, 0f, 0f);
            if (_agent != null)
            {
                _agent.Warp(new Vector3(_plan.Entry.X, transform.position.y, _plan.Entry.Y));
                _agent.updatePosition = true;
                _agent.updateRotation = true;
            }
            // đứng chải lông / phơi cánh cho khô; bộ não chọn chui bụi / ra nắng phơi thì đi luôn (tập tính sau tắm)
            bool goesOff = _plan.Dry == BathDry.Bush || _plan.Dry == BathDry.Sun;
            if (groom && !goesOff && avatar is SpeciesAvatar sa) sa.PlayIdle(DryAct(_species), _plan.Dry == BathDry.Towel ? 3.4f : 2.6f);
        }

        /// <summary>Lên bờ xong làm gì cho khô: mèo / hổ / cáo / thỏ liếm lông, chim rỉa lông, đại bàng / rồng xòe cánh phơi, rắn / rùa sưởi nắng.</summary>
        private static IdleAct DryAct(Species s)
        {
            switch (s)
            {
                case Species.Chicken:
                case Species.Sparrow: return IdleAct.Preen;
                case Species.Eagle:
                case Species.Dragon: return IdleAct.SpreadWings;
                case Species.Snake:
                case Species.Turtle: return IdleAct.Sunbathe;
                case Species.Dog:
                case Species.Bear: return IdleAct.Stretch;
                default: return IdleAct.Groom;
            }
        }

        // ------------------------------------------------------------------ mỗi frame lúc cầm thân

        private bool Drive(float dt, IPetAvatar avatar)
        {
            _t += dt;
            NVec2 p, face;
            BathStage s;
            float local = 0f;
            if (_exiting)
            {
                _exitT += dt;
                float k = Mathf.Clamp01(_exitT / Mathf.Max(1e-3f, _exitDur));
                p = NVec2.Lerp(_exitFrom, _plan.Entry, k * k * (3f - 2f * k));
                NVec2 d = _plan.Entry - _exitFrom;
                face = d.LengthSquared() > 1e-6f ? NVec2.Normalize(d) : -_plan.Forward();
                s = BathStage.WadeOut;
                if (k >= 1f)
                {
                    Place(p, face, dt, avatar);
                    Release(avatar, false);
                    return false;
                }
            }
            else
            {
                s = _plan.StageAt(_t, out local);
                if (s != _stage)
                {
                    OnStage(s, avatar);
                    _stage = s;
                }
                p = _plan.PositionAt(_t);
                face = _plan.FacingAt(_t);
                if (s == BathStage.Done)
                {
                    Place(p, face, dt, avatar);
                    Release(avatar, true);
                    return false;
                }
            }
            Place(p, face, dt, avatar);
            if (!_exiting) Choreo(s, local, dt, avatar);
            WaterSteps(dt);
            return true;
        }

        /// <summary>Đặt thân bé (x, z theo kịch bản, y theo đáy hồ / nổi), quay mặt, báo nước cho hình, ướt lông, gợn sóng.</summary>
        private void Place(NVec2 p, NVec2 face, float dt, IPetAvatar avatar)
        {
            float dunk = _exiting ? 0f : _plan.Dunk(_t) * _plan.BodyHeight * 0.55f;   // bơi xa: ngụp cả người
            float root = _plan.RootHeight(_terrain, p) - dunk;
            _yFix = Mathf.MoveTowards(_yFix, 0f, dt * 0.25f);
            var pos = new Vector3(p.X, root + _yFix, p.Y);
            transform.position = pos;
            var f = new Vector3(face.X, 0f, face.Y);
            if (f.sqrMagnitude > 1e-6f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(f), 1f - Mathf.Exp(-dt * 6f));
            float dx = pos.x - _last.x, dz = pos.z - _last.z;
            float v = Mathf.Sqrt(dx * dx + dz * dz) / Mathf.Max(1e-4f, dt);
            _speed = Mathf.Lerp(_speed, v, 1f - Mathf.Exp(-dt * 10f));
            _last = pos;

            float depth = _terrain.WaterDepth(p);
            bool wasIn = _inWater;
            _inWater = depth > 0.015f;
            float submerged = depth > 0f ? Mathf.Clamp01((_terrain.WaterLevel - root) / Mathf.Max(0.05f, _plan.BodyHeight)) : 0f;
            avatar.SetWater(true, submerged, _plan.FloatAmount(depth));
            float level = _terrain.WaterLevel;
            if (_inWater) _wet.InWater(dt, level - root);
            else Weathered(dt);
            if (_inWater && !wasIn)   // bước xuống nước: tõm nhẹ
            {
                Ring(pos, 0.06f, 0.45f, 0.7f);
                Spray(Surface(pos), 5, 0.9f, 0.5f, 0.035f, 0.5f);
                Sfx.Play(SoundId.Splash, 0.18f, Random.Range(1.2f, 1.4f));
            }
            float want = _inWater ? Mathf.Clamp01(0.35f + _speed * 1.1f) : 0f;
            _ripple = Mathf.MoveTowards(_ripple, want, dt * 2f);
            _ripplePos = new Vector3(pos.x, level, pos.z);
            if (Scenery != null) Scenery.Ripple = new Vector4(_ripplePos.x, _ripplePos.y, _ripplePos.z, _ripple);
        }

        /// <summary>Vào đoạn mới của kịch bản.</summary>
        private void OnStage(BathStage s, IPetAvatar avatar)
        {
            if (s == BathStage.Soak)
            {
                _beat = _plan.Style == BathStyle.Dip ? 0.25f : 0.15f;
                _beats = 0;
                if (!_spoken && Random.value < 0.75f) Voice?.Invoke(PetLine.Sound(BathRules.Voice(_plan.Feel)));
                _spoken = true;
                // 17/12: chạm nước thấy sao là do bộ não lần này — không phải lần nào cũng rụt chân kêu lạnh
                switch (_plan.Feel)
                {
                    case BathFeel.Cold:   // rụt rè lắc đầu "lạnh quá"
                        avatar.PlayRefuse();
                        break;
                    case BathFeel.Curious:   // cúi nhìn mặt nước, giơ chân khều gợn
                        avatar.PlayEmote(PetEmote.PawBat, 0.9f);
                        break;
                    case BathFeel.Content:   // thở ra khoan khoái
                        if (_plan.Style != BathStyle.Dip) avatar.PlayYawn();
                        break;
                    default:
                        if (_plan.Style == BathStyle.Wade || _plan.Style == BathStyle.Dip) avatar.PlayHop();
                        break;
                }
            }
            else if (s == BathStage.DryWait)   // lắc mình xong: ngồi trên bờ nhìn bạn, chờ bạn lấy khăn lau
            {
                if (avatar is SpeciesAvatar sa) sa.PlayIdle(IdleAct.Sit, _plan.DrySeconds);
                Voice?.Invoke(PetLine.Sound(VoiceMood.Ask));
                _shiverT = 1.6f;
                TowelAsked?.Invoke();
            }
            else if (s == BathStage.Shake)   // lên bờ: lắc mình văng nước tứ phía
            {
                avatar.PlayBathe();
                Sfx.PlayVaried(SoundId.Splash, 0.4f, 0.1f);
                ShakeDroplets(26);
                _shakeBursts = 1;
                _wet.Shake();
            }
        }

        /// <summary>Hoạt cảnh + hiệu ứng trong lúc ngâm / bơi / té nước, theo kiểu tắm của loài; và lúc lắc mình.</summary>
        private void Choreo(BathStage s, float local, float dt, IPetAvatar avatar)
        {
            Vector3 pos = transform.position;
            float body = _plan.BodyHeight;
            if (s == BathStage.Shake)
            {
                if (_shakeBursts == 1 && local > 0.45f)   // lắc thêm 1 đợt
                {
                    ShakeDroplets(16);
                    _shakeBursts = 2;
                    _wet.Shake();
                }
                return;
            }
            if (s == BathStage.DryWait)   // ngồi chờ lau: thỉnh thoảng run run rũ ít nước, nhìn bạn
            {
                _shiverT -= dt;
                if (_shiverT <= 0f && _wet.Any > 0.15f)
                {
                    _shiverT = Random.Range(1.8f, 2.8f);
                    ShakeDroplets(5);
                    Sfx.Play(SoundId.Splash, 0.08f, Random.Range(1.6f, 1.9f));
                }
                return;
            }
            if (s != BathStage.Soak) return;
            Vector3 fwd = transform.forward;
            _beat -= dt;
            switch (_plan.Style)
            {
                case BathStyle.Dip:   // nhúng chân, tùy cảm giác lần này
                    if (_beat > 0f) break;
                    Vector3 paw = Surface(pos + fwd * (0.12f + 0.1f * body));
                    switch (_plan.Feel)
                    {
                        case BathFeel.Curious:   // tò mò: giơ chân khều gợn nước, nước bắn lên, nghiêng đầu nhìn vòng sóng loang
                            _beat = Random.Range(0.85f, 1.15f);
                            avatar.PlayEmote(PetEmote.PawBat, 0.75f);
                            Ring(paw, 0.05f, 0.42f, 0.8f);
                            Spray(paw, 7, 1.2f, 0.6f, 0.032f, 0.5f);
                            Sfx.Play(SoundId.Splash, 0.14f, Random.Range(1.35f, 1.6f));
                            _wet.Splash(0.16f, 0.7f);
                            if (_beats++ == 2 && Random.value < 0.6f) Voice?.Invoke(PetLine.Sound(VoiceMood.Surprise));
                            break;
                        case BathFeel.Content:   // khoan khoái: cúi uống nước chụt chụt, gợn nhỏ ở mõm
                            _beat = Random.Range(1.1f, 1.4f);
                            avatar.PlayEmote(PetEmote.Lap, 1.1f);
                            Ring(Surface(avatar.MouthPosition), 0.02f, 0.18f, 0.6f);
                            Sfx.Play(SoundId.LapOne, 0.22f, Random.Range(0.95f, 1.1f));
                            _wet.Splash(0.1f, 0.5f);
                            break;
                        case BathFeel.Happy:   // vui: nhảy nhẹ trong nước nông, té lách tách
                            _beat = Random.Range(1.1f, 1.4f);
                            avatar.PlayHop();
                            Ring(paw, 0.06f, 0.5f, 0.8f);
                            Spray(paw, 8, 1.4f, 0.8f, 0.035f, 0.55f);
                            Sfx.Play(SoundId.Splash, 0.2f, Random.Range(1.25f, 1.45f));
                            _wet.Splash(0.25f * body + 0.1f, 0.8f);
                            break;
                        default:   // lạnh: rụt rè chạm chân, nước bắn lách tách
                            _beat = Random.Range(0.7f, 1f);
                            Ring(paw, 0.04f, 0.28f, 0.6f);
                            Spray(paw, 4, 0.9f, 0.45f, 0.03f, 0.45f);
                            Sfx.Play(SoundId.Splash, 0.1f, Random.Range(1.5f, 1.7f));
                            _wet.Splash(0.12f, 0.6f);
                            break;
                    }
                    break;

                case BathStyle.Splash:   // chim: xù lông, đập cánh té nước lên mình
                    if (_beat <= 0f)
                    {
                        _beat = Random.Range(0.65f, 0.85f);
                        avatar.PlayBathe();
                        Vector3 at = Surface(pos);
                        Ring(at, 0.08f, 0.55f, 0.8f);
                        Spray(at + Vector3.up * 0.04f, 14, 1.7f, 1.1f, 0.04f, 0.7f);
                        Sfx.Play(SoundId.Splash, 0.3f, Random.Range(1.2f, 1.45f));
                        _wet.Splash(body * 0.85f, 0.95f);
                    }
                    break;

                case BathStyle.Wade:   // chó / gấu: nhảy chồm té nước tung tóe, xen lắc mình dưới nước
                    if (_beat <= 0f)
                    {
                        _beat = Random.Range(0.9f, 1.15f);
                        Vector3 at = Surface(pos + fwd * 0.15f);
                        if (_beats++ % 2 == 0)
                        {
                            avatar.PlayHop();
                            Ring(at, 0.1f, 0.9f, 1f);
                            Spray(at, 18, 2.4f, 1.4f, 0.05f, 0.85f);
                            Sfx.PlayVaried(SoundId.Splash, 0.5f, 0.1f);
                        }
                        else
                        {
                            avatar.PlayBathe();
                            Ring(at, 0.08f, 0.6f, 0.8f);
                            Spray(at, 10, 1.6f, 1.6f, 0.04f, 0.7f);
                            Sfx.Play(SoundId.Splash, 0.3f, Random.Range(1f, 1.2f));
                        }
                        _wet.Splash(body, 1f);
                    }
                    break;

                case BathStyle.Swim:   // bơi: vệt sóng sau lưng, chân khua nước lách tách ở trước
                case BathStyle.SwimFar:   // bơi ra xa: như bơi, tới chỗ xa nhất thì ngụp cả người rồi trồi lên lắc đầu
                    if (_plan.Style == BathStyle.SwimFar) DunkFx(avatar, pos, body);
                    _wakeT -= dt;
                    if (_wakeT <= 0f)
                    {
                        _wakeT = 0.28f;
                        Ring(Surface(pos - fwd * 0.18f * Mathf.Max(1f, body)), 0.12f, 0.75f, 1.1f);
                    }
                    if (_beat <= 0f)
                    {
                        _beat = Random.Range(0.3f, 0.42f);
                        Spray(Surface(pos + fwd * (0.15f + 0.2f * body)), 3, 0.7f, 0.35f, 0.03f, 0.4f);
                        if (_beats++ % 3 == 0) Sfx.Play(SoundId.Splash, 0.12f, Random.Range(0.85f, 1.05f));
                    }
                    break;

                case BathStyle.Soak:   // rồng: ngâm mình rồi ngửa cổ phun 1 vòi nước lên trời, nước rơi lộp độp xuống hồ; loài khác nằm ngâm lim dim
                    if (_spoutT < 0f && local > 0.4f && _species == Species.Dragon)   // hổ / rùa nằm ngâm (bộ não chọn): chỉ ngâm, không phun
                    {
                        _spoutT = 0f;
                        avatar.PlayCry();
                        Sfx.Play(SoundId.Splash, 0.5f, 0.7f);
                    }
                    if (_spoutT >= 0f && _spoutT < 1.6f)
                    {
                        _spoutT += dt;
                        if (_spoutT < 1.1f) Spout(avatar.MouthPosition, dt);
                        if (_spoutT > 0.7f && Random.value < dt * 9f)   // nước rơi xuống mặt hồ quanh bé
                        {
                            Vector2 r = Random.insideUnitCircle * 1.1f;
                            Vector3 at = new Vector3(pos.x + r.x, 0f, pos.z + r.y);
                            if (GardenGround.InPond(at)) Ring(Surface(at), 0.03f, 0.3f, 0.6f);
                        }
                    }
                    if (_beat <= 0f)   // ngâm: gợn nhẹ quanh mình
                    {
                        _beat = Random.Range(1.2f, 1.6f);
                        Ring(Surface(pos), 0.2f, 1.1f, 1.4f);
                    }
                    break;
            }
        }

        /// <summary>Ngụp cả người (bơi xa): chìm xuống = vòng sóng to + bong bóng sủi; trồi lên = lắc đầu văng nước, kêu vui, ướt sũng từ đầu.</summary>
        private void DunkFx(IPetAvatar avatar, Vector3 pos, float body)
        {
            float d = _plan.Dunk(_t);
            if (_dunkState == 0 && d > 0.05f)
            {
                _dunkState = 1;
                Ring(Surface(pos), 0.12f, 1.1f, 1.2f);
                Spray(Surface(pos), 10, 1.3f, 0.9f, 0.04f, 0.55f);
                Sfx.Play(SoundId.Splash, 0.42f, Random.Range(0.75f, 0.85f));
            }
            else if (_dunkState == 1 && d > 0.6f && Random.value < 0.5f)   // bong bóng sủi lên chỗ bé ngụp
                Ring(Surface(pos + Random.insideUnitSphere * 0.12f * body), 0.01f, 0.12f, 0.5f);
            else if (_dunkState == 1 && _t > _plan.DunkAt + BathPlan.DunkSeconds)
            {
                _dunkState = 2;
                Vector3 head = avatar.HeadTop;
                Ring(Surface(pos), 0.1f, 0.9f, 1.1f);
                ShakeDroplets(18, body);
                Spray(new Vector3(head.x, _terrain.WaterLevel + 0.05f, head.z), 12, 1.8f, 1.2f, 0.04f, 0.6f);
                Sfx.PlayVaried(SoundId.Splash, 0.45f, 0.1f);
                avatar.PlayEmote(PetEmote.ShakeOff, 0.8f);
                if (_plan.Feel != BathFeel.Cold) Voice?.Invoke(PetLine.Sound(VoiceMood.Happy));
                _wet.Splash(body * 1.2f, 1f);
            }
        }

        /// <summary>Lội ở chỗ nước nông (chưa bơi): mỗi bước khua nước, nghe bì bõm.</summary>
        private void WaterSteps(float dt)
        {
            if (!_inWater || _speed < 0.15f) return;
            NVec2 p = transform.position.ToGround();
            if (_plan.FloatAmount(_terrain.WaterDepth(p)) > 0.5f) return;   // đang bơi: đã có vệt sóng
            _stepT -= dt;
            if (_stepT > 0f) return;
            _stepT = Mathf.Clamp(0.5f / Mathf.Max(0.2f, _speed), 0.3f, 0.6f);
            Vector3 at = Surface(transform.position + transform.forward * 0.1f);
            Ring(at, 0.05f, 0.35f, 0.6f);
            Spray(at, 3, 0.7f, 0.5f, 0.03f, 0.4f);
            Sfx.Play(SoundId.Splash, 0.08f, Random.Range(1.1f, 1.5f));
        }

        // ------------------------------------------------------------------ lúc không cầm thân

        /// <summary>
        /// Mưa / nắng lên lông: ngoài mưa thì ướt dần từ trên xuống (dưới tán cây chậm, trong nhà ngủ không ướt);
        /// nắng gắt khô nhanh, râm / trời mưa khô chậm.
        /// </summary>
        private BathWeather Weathered(float dt)
        {
            BathWeather w = Weather != null ? Weather(transform.position) : BathWeather.Calm;
            if (w.Raining) _wet.InRain(dt, w.Rain, w.Cover);
            _wet.Dry(dt, PetWetness.DryRate(w.SunHeat, w.Raining, w.Cover));
            return w;
        }

        /// <summary>Trên bờ: lông khô dần (theo mưa / nắng), còn ướt thì nhỏ giọt, ướt mưa thì thỉnh thoảng lắc mình; gợn sóng tắt dần.</summary>
        private void Ashore(float dt, IPetAvatar avatar, PetActivity activity)
        {
            BathWeather w = Weathered(dt);
            if (_ripple > 0f)
            {
                _ripple = Mathf.MoveTowards(_ripple, 0f, dt * 1.5f);
                if (Scenery != null) Scenery.Ripple = new Vector4(_ripplePos.x, _ripplePos.y, _ripplePos.z, _ripple);
            }
            RainDrip(dt, avatar, activity, w);
            if (_fx == null || _wet.Wet < 0.12f || _wet.Line < 0.05f) return;
            _dripT -= dt * (0.4f + 1.6f * _wet.Wet);
            if (_dripT > 0f) return;
            _dripT = Random.Range(0.15f, 0.35f);
            Vector2 r = Random.insideUnitCircle * 0.16f;
            Vector3 at = transform.position + new Vector3(r.x, Random.Range(0.04f, _wet.Line * 0.8f), r.y);
            _fx.Emit(new Glow
            {
                Pos = at, Vel = new Vector3(0f, -0.25f, 0f), Color = Drop, EndColor = Drop,
                Size = 0.026f, EndSize = 0.014f, Life = 0.45f, Gravity = 9f, Drag = 0.2f, Opacity = 0.4f,
                Shape = GlowShape.Dot, Facing = GlowFacing.Camera,
            });
        }

        private float _rainShakeT = 6f, _rainDripT;

        /// <summary>
        /// Lông ướt mưa: nước nhỏ giọt từ lưng / bụng xuống; ra khỏi mưa (hoặc đứng trú) mà còn ướt thì chốc chốc lắc mình rũ nước.
        /// </summary>
        private void RainDrip(float dt, IPetAvatar avatar, PetActivity activity, BathWeather w)
        {
            float rain = _wet.Rain;
            if (rain < 0.15f || _fx == null) return;
            float body = Mathf.Clamp(avatar.HeadTop.y - transform.position.y - 0.45f, 0.25f, 1.6f);
            _rainDripT -= dt * (0.3f + 1.8f * rain);
            if (_rainDripT <= 0f)
            {
                _rainDripT = Random.Range(0.2f, 0.45f);
                Vector2 r = Random.insideUnitCircle * (0.08f + 0.12f * body);
                Vector3 at = transform.position + new Vector3(r.x, Random.Range(0.2f, 0.75f) * body, r.y);
                _fx.Emit(new Glow
                {
                    Pos = at, Vel = new Vector3(0f, -0.3f, 0f), Color = Drop, EndColor = Drop,
                    Size = 0.024f, EndSize = 0.012f, Life = 0.4f, Gravity = 9f, Drag = 0.2f, Opacity = 0.4f,
                    Shape = GlowShape.Dot, Facing = GlowFacing.Camera,
                });
            }
            // lắc mình: chỉ khi đã thôi bị mưa xối (trú dưới mái / tạnh mưa) và đang rảnh đứng / đi dạo / quanh quẩn chỗ trú
            bool sheltered = !w.Raining || w.Cover >= 0.85f;
            bool free = activity == PetActivity.Idle || activity == PetActivity.Wander || activity == PetActivity.Habit;
            _rainShakeT -= dt;
            if (!sheltered || !free || rain < 0.35f || _rainShakeT > 0f) return;
            _rainShakeT = Random.Range(9f, 16f);
            avatar.PlayEmote(PetEmote.ShakeOff);
            Sfx.PlayVaried(SoundId.Splash, 0.25f, 0.12f);
            ShakeDroplets(14 + (int)(rain * 14f), body);
            _wet.Shake();
        }

        // ------------------------------------------------------------------ hiệu ứng nước

        private Vector3 Surface(Vector3 at) => new Vector3(at.x, _terrain.WaterLevel + 0.012f, at.z);

        /// <summary>Vòng gợn nằm phẳng trên mặt nước.</summary>
        private void Ring(Vector3 at, float from, float to, float life)
        {
            if (_fx == null) return;
            _fx.Ring(new Vector3(at.x, _terrain.WaterLevel + 0.012f, at.z), Foam, from, to, life, ground: true);
        }

        /// <summary>Nước té: hạt bắn lên rồi rơi xuống (side = độ tỏa ngang, up = sức bắn lên).</summary>
        private void Spray(Vector3 at, int count, float up, float side, float size, float life)
        {
            if (_fx == null) return;
            for (int i = 0; i < count; i++)
            {
                Vector2 d = Random.insideUnitCircle * side;
                _fx.Emit(new Glow
                {
                    Pos = at + new Vector3(d.x, 0f, d.y) * 0.1f,
                    Vel = new Vector3(d.x, up * Random.Range(0.55f, 1f), d.y),
                    Color = Drop, EndColor = Drop,
                    Size = size * Random.Range(0.6f, 1.25f), EndSize = size * 0.3f,
                    Life = life * Random.Range(0.7f, 1.1f),
                    Gravity = 9f, Drag = 0.6f, Opacity = 0.35f,
                    Shape = GlowShape.Dot, Facing = GlowFacing.Camera,
                });
            }
        }

        /// <summary>Lắc mình: nước văng ngang tứ phía từ thân.</summary>
        private void ShakeDroplets(int count) => ShakeDroplets(count, _plan.BodyHeight);

        private void ShakeDroplets(int count, float body)
        {
            if (_fx == null) return;
            Vector3 c = transform.position + Vector3.up * (body * 0.45f);
            for (int i = 0; i < count; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                _fx.Emit(new Glow
                {
                    Pos = c + dir * (0.12f + 0.15f * body) + Vector3.up * Random.Range(-0.1f, 0.12f) * body,
                    Vel = dir * Random.Range(1.6f, 2.7f) + Vector3.up * Random.Range(0.5f, 1.3f),
                    Color = Drop, EndColor = Drop,
                    Size = Random.Range(0.025f, 0.05f), EndSize = 0.012f, Life = Random.Range(0.45f, 0.7f),
                    Gravity = 9f, Drag = 0.8f, Opacity = 0.35f, Stretch = 1.8f,
                    Shape = GlowShape.Streak, Facing = GlowFacing.Velocity,
                });
            }
        }

        /// <summary>Vòi nước phun lên từ miệng (rồng ngâm mình).</summary>
        private void Spout(Vector3 mouth, float dt)
        {
            if (_fx == null) return;
            int n = Mathf.Max(1, Mathf.RoundToInt(dt * 55f));
            for (int i = 0; i < n; i++)
            {
                Vector2 d = Random.insideUnitCircle * 0.35f;
                _fx.Emit(new Glow
                {
                    Pos = mouth, Vel = new Vector3(d.x, Random.Range(3.3f, 4.2f), d.y),
                    Color = Drop, EndColor = Drop,
                    Size = Random.Range(0.035f, 0.06f), EndSize = 0.02f, Life = Random.Range(0.8f, 1.05f),
                    Gravity = 9f, Drag = 0.3f, Opacity = 0.35f, Stretch = 1.6f,
                    Shape = GlowShape.Streak, Facing = GlowFacing.Velocity,
                });
            }
        }
    }
}
