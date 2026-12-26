using System;
using System.Collections.Generic;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Tập tính vườn theo loài + bé tự khoe kỹ năng (Phase 20.5) — chỉ là hình, luật chọn ở HabitService (C# thuần):
    ///  * Mèo đuổi bướm: bướm bay lượn gần bé, bé chạy theo, khom người lắc mông rồi vồ, bướm vụt đi; đôi khi bướm đậu lên mũi bé.
    ///  * Hổ rình mồi: chiếc lá rơi, hổ hạ thấp người bò rình chậm rãi, nằm im rồi bật vồ trúng lá.
    ///  * Mèo / hổ cào cây: tới gốc cây, chồm lên mài vuốt, vụn gỗ bay.
    ///  * Chim bay quanh cây 2 vòng / bay lên đậu cành hót líu lo.
    ///  * Rắn ra chỗ nắng duỗi mình phơi nắng / cuộn tròn nghỉ dưới bóng cây. Rồng phơi nắng dang cánh.
    ///  * Rồng bay một vòng thật cao trên vườn, phả khói.
    ///  * Khoe kỹ năng: bé nói tên chiêu, tung đúng dáng chiêu của dạng Loài × Hệ (cào lửa vào chiếc lá, phun lửa lên trời, nhìn hóa đá viên sỏi...),
    ///    hiệu ứng theo kiểu chiêu + màu theo hệ; lần đầu khoe ghi vào sổ kỷ niệm.
    /// Bạn chạm / gọi / cho ăn / dắt bé lúc đang làm thì bé thôi ngay (bộ não đổi việc), bướm / lá tự bay đi.
    /// </summary>
    public sealed partial class GardenHabits : MonoBehaviour
    {
        // ------------------------------------------------------------------ màu theo hệ (giống bảng màu chiêu trong trận)

        private readonly struct Pal
        {
            public readonly Color Core, Main, Edge;
            public readonly float Body;

            public Pal(Color core, Color main, Color edge, float body)
            {
                Core = core;
                Main = main;
                Edge = edge;
                Body = body;
            }
        }

        private static Pal PalOf(BattleElement e)
        {
            switch (e)
            {
                case BattleElement.Fire: return new Pal(new Color(3f, 2.05f, 0.8f), new Color(2.4f, 0.72f, 0.1f), new Color(1.1f, 0.16f, 0.03f), 0.45f);
                case BattleElement.Water: return new Pal(new Color(1.3f, 2.3f, 2.8f), new Color(0.18f, 0.8f, 2.1f), new Color(0.05f, 0.28f, 1.05f), 0.5f);
                case BattleElement.Light: return new Pal(new Color(3.2f, 3f, 2f), new Color(2.6f, 1.8f, 0.45f), new Color(1.2f, 0.7f, 0.12f), 0.18f);
                case BattleElement.Steel: return new Pal(new Color(2.4f, 2.6f, 3f), new Color(1.05f, 1.25f, 1.7f), new Color(2.8f, 1.25f, 0.35f), 0.25f);
                case BattleElement.Shadow: return new Pal(new Color(1.5f, 0.7f, 2.8f), new Color(0.5f, 0.09f, 1.15f), new Color(1.5f, 0.18f, 1.05f), 0.65f);
                default: return new Pal(new Color(2.2f, 2.2f, 2.2f), new Color(0.5f, 1.1f, 2f), new Color(2.2f, 1.5f, 0.4f), 0.25f);
            }
        }

        private enum FxKind { Slash, Bite, Impact, Projectile, Stream, Beam, Wave, Area }

        private static FxKind KindOf(SkillLook look)
        {
            switch (look)
            {
                case SkillLook.ClawSlash:
                case SkillLook.Claw:
                case SkillLook.Spin:
                case SkillLook.TailSweep:
                case SkillLook.Clones:
                    return FxKind.Slash;
                case SkillLook.Bite:
                case SkillLook.VenomFang:
                case SkillLook.Constrict:
                    return FxKind.Bite;
                case SkillLook.PounceImpact:
                case SkillLook.Headbutt:
                case SkillLook.Dive:
                case SkillLook.DiveStrike:
                case SkillLook.Hammer:
                case SkillLook.Spikes:
                    return FxKind.Impact;
                case SkillLook.Fireball:
                case SkillLook.Bubble:
                case SkillLook.Meteor:
                    return FxKind.Projectile;
                case SkillLook.FireBreath:
                case SkillLook.WaterJet:
                case SkillLook.BreathStream:
                    return FxKind.Stream;
                case SkillLook.Ray:
                case SkillLook.Gaze:
                case SkillLook.Pillar:
                case SkillLook.Prism:
                case SkillLook.Judgement:
                    return FxKind.Beam;
                case SkillLook.Roar:
                case SkillLook.FeatherVolley:
                case SkillLook.WingGust:
                case SkillLook.FireTornado:
                case SkillLook.WaterVortex:
                case SkillLook.ShadowTornado:
                case SkillLook.SpinShield:
                    return FxKind.Wave;
                default:
                    return FxKind.Area;
            }
        }

        // ------------------------------------------------------------------ vật mục tiêu: bướm / chiếc lá / viên sỏi

        private sealed class Prop
        {
            public Transform Root, WingL, WingR;
            public Renderer Body;
            public Color BaseColor;
            public Vector3 Pos, Vel;
            public bool Flying;
            public float Life = -1f, Flap;
        }

        private Func<PetController> _pet;
        private Func<PetTalkView> _talk;
        private HabitService _habits;
        private PetService _pets;
        private EventBus _bus;
        private ITimeProvider _time;
        private GardenLayout _layout;
        private GlowFx _g;
        private PetController _bound;
        private HabitPlan _plan;
        private Prop _fly, _leaf;
        private float _t, _phaseT, _angle, _swept, _acc, _fxClock, _dir = 1f;
        private int _phase, _count;
        private Vector3 _goal, _anchor, _tree;
        private float _treeScale = 1f, _treeHeight = 4f;
        private Vector3? _perch;

        /// <summary>Phase 21: cây thật của cảnh vườn 3D (gốc theo độ cao địa hình, chỗ chim đậu trên cành). null = cây vườn khối cũ.</summary>
        public Func<IReadOnlyList<PawAI.Garden.Scenery.TreeSpot>> TreeSpots { get; set; }

        /// <summary>16/12: chỗ bé ra vọc nước (bờ suối + bờ ao sen). null / rỗng = vườn không có nước, bé đi khám phá thay.</summary>
        public Func<IReadOnlyList<PawAI.Garden.Scenery.WaterSpot>> WaterSpots { get; set; }

        /// <summary>16/12: chân bé khều trúng mặt nước ở (điểm, độ mạnh 0..1): mặt nước gợn vòng (GardenScenery.Splash).</summary>
        public Action<Vector3, float> WaterSplash { get; set; }

        private PawAI.Garden.Scenery.WaterSpot _spot;
        private bool _paused, _impactDone;

        /// <summary>Hình nộm ở sân sau (null = tắt): bé cào móng / khoe chiêu vào đó.</summary>
        public Func<TrainingDummyView> Dummy { get; set; }

        private TrainingDummyView _dummy;   // hình nộm của tập tính đang làm (null = gốc cây / chiếc lá như thường)

        /// <summary>16/12: bụi cây bé trốn được (null = vườn không có, bé đi khám phá thay).</summary>
        public Func<GardenBushes> Bushes { get; set; }

        /// <summary>Vườn rau (16/12): bé ngậm lá sen ra ao múc nước tưới luống khô, vồ sâu gặm rau.</summary>
        public Func<FarmView> Farm { get; set; }

        private FarmService _farmSvc;
        private ToiletService _toilet;
        private bool _toSand;

        /// <summary>Bé đang tỏ ý muốn đi vệ sinh (ngửi đất, đi vòng): GardenToilet nhấp nháy góc cát gợi ý bạn chạm.</summary>
        public bool ToiletSignal => _plan != null && _plan.Kind == HabitKind.Toilet && _phase == 0;

        /// <summary>Bé đi vệ sinh xong trên cỏ: bãi mới (GardenToilet dựng hình).</summary>
        public event Action<ToiletMess> MessMade;
        private int _plot = -1, _wantPlot = -1;
        private Transform _lotus, _lotusWater;
        private bool _lotusHeld;
        private bool _dodged;   // con sâu này đã né 1 lần
        private float _lotusTilt, _lotusDrop = -1f;
        private Vector3 _lotusVel;

        private GardenBushes _boundBushes;
        private int _bush = -1;
        private bool _found;

        public bool Paused
        {
            get => _paused;
            set
            {
                _paused = value;
                if (value) Abort();
            }
        }

        public static GardenHabits Create(Transform parent, ServiceLocator s, Func<PetController> pet, Func<PetTalkView> talk, GardenLayout layout)
        {
            var go = new GameObject("GardenHabits");
            go.transform.SetParent(parent, false);
            var h = go.AddComponent<GardenHabits>();
            h._pet = pet;
            h._talk = talk;
            h._habits = s.TryGet(out HabitService habits) ? habits : null;
            h._pets = s.Get<PetService>();
            h._bus = s.Get<EventBus>();
            h._time = s.Get<ITimeProvider>();
            h._layout = layout;
            h._farmSvc = s.TryGet(out FarmService farm) ? farm : null;
            h._toilet = s.TryGet(out ToiletService toilet) ? toilet : null;
            h._meals = s.TryGet(out MealService meals) ? meals : null;   // Dat 16/12: khát thì ra hồ uống nước (GardenHabits.Drink.cs)
            h._g = GlowFx.Create(go.transform, 700);
            return h;
        }

        /// <summary>
        /// Bạn chạm luống khô: bé ngậm lá sen ra ao múc nước về tưới luống `plot`. false = bé đang ngủ / bận / vườn không có ao (bạn tự tưới).
        /// </summary>
        public bool WaterPlot(int plot)
        {
            PetController pc = _pet?.Invoke();
            if (pc == null || pc.IsSleeping || !pc.IsFree || _farmSvc == null || PondSpot(plot) == null) return false;
            _wantPlot = plot;
            if (Force(HabitKind.WaterCrops))
            {
                _habits?.Chores?.Did(HabitKind.WaterCrops);
                return true;
            }
            _wantPlot = -1;
            return false;
        }

        /// <summary>
        /// Bạn chỉ con sâu ở luống `plot` (24/12, Dat: "bắt sâu (bằng bé thú)"): bé chạy tới rình rồi vồ. Bé ngủ / đang bận thì hẹn; không có bé hoặc bé ốm
        /// thì bạn tự nhặt.
        /// </summary>
        public PetHelp CatchPest(int plot)
        {
            PetController pc = _pet?.Invoke();
            if (pc == null || _farmSvc == null || _pets == null || !_pets.HasPet || HealthRules.IsIll(_pets.Current.Health.Stage)) return PetHelp.Nobody;
            if (pc.IsSleeping) return PetHelp.Asleep;
            HabitPlan now = pc.Habit;
            if (now != null && now.Kind == HabitKind.CatchBug) return PetHelp.Going;
            _wantPlot = plot;
            if (pc.IsFree && Force(HabitKind.CatchBug))
            {
                _habits?.Chores?.Did(HabitKind.CatchBug);
                return PetHelp.Going;
            }
            _wantPlot = -1;
            _habits?.Chores?.AskBug();
            return PetHelp.Later;
        }

        /// <summary>Bảng DEV: bắt bé làm tập tính / khoe kỹ năng ngay.</summary>
        public bool Force(HabitKind kind)
        {
            PetController pc = _pet?.Invoke();
            if (pc == null || _pets == null || !_pets.HasPet) return false;
            HabitPlan plan;
            if (kind == HabitKind.SkillShow)
            {
                BattleKit kit = _habits?.Kit?.Invoke() ?? BattleKit.For(0, 0);
                plan = HabitService.SkillShow(kit, Random.value);
                if (plan == null) return false;
            }
            else
            {
                plan = new HabitPlan { Kind = kind, Seconds = HabitService.SecondsOf(kind), Voice = HabitService.VoiceOf(kind) };
            }
            return pc.BeginHabit(plan);
        }

        // ================================================================== mỗi frame

        private void Update()
        {
            if (_paused) return;
            float dt = Time.deltaTime;
            _fxClock += dt;
            _habits?.Tick(dt);
            PetController pc = _pet?.Invoke();
            if (pc != _bound)
            {
                Abort();
                _bound = pc;
                if (pc != null && _habits != null) pc.SetWantsHabit(roll => _habits.Pick(roll, Random.value, Random.value));
                if (pc != null) pc.SetDummyPlay(() => HabitService.DummyPlay(_habits?.Kit?.Invoke() ?? BattleKit.For(0, 0), Random.value, Random.value));
            }
            GardenBushes gb = Bushes?.Invoke();
            if (gb != _boundBushes)
            {
                if (_boundBushes != null) _boundBushes.Tapped -= OnBushTapped;
                _boundBushes = gb;
                if (gb != null) gb.Tapped += OnBushTapped;
            }
            TickProp(_fly, dt, true);
            TickProp(_leaf, dt, false);
            TickLotus(pc, dt);
            if (pc == null) return;
            HabitPlan plan = pc.Habit;
            if (plan != _plan)
            {
                if (_plan != null) Finish(pc, false);
                if (plan != null) Begin(pc, plan);
            }
            if (_plan == null) return;
            _t += dt;
            _phaseT += dt;
            Step(pc, dt);
        }

        private SpeciesAvatar Sa(PetController pc) => pc != null ? pc.Avatar as SpeciesAvatar : null;

        /// <summary>Tập tính của loài trên thân theo loài; thú tạm / model cũ không có thì nhún 1 cái.</summary>
        private static void Idle(PetController pc, IdleAct act, float seconds)
        {
            if (pc.Avatar is SpeciesAvatar sa) sa.PlayIdle(act, seconds);
            else pc.Avatar.PlayHop();
        }

        /// <summary>Bé kêu (chỉ tiếng kêu + dấu nhỏ trên đầu: tập tính không có câu viết sẵn).</summary>
        private void Voice(VoiceMood mood) => _talk?.Invoke()?.Voice(PetLine.Sound(mood));

        private void Phase(int p)
        {
            _phase = p;
            _phaseT = 0f;
        }

        private void Begin(PetController pc, HabitPlan plan)
        {
            _plan = plan;
            _t = 0f;
            _count = 0;
            _impactDone = false;
            _swept = 0f;
            Phase(0);
            Vector3 pos = pc.transform.position;
            _dummy = plan.Dummy ? Dummy?.Invoke() : null;
            Voice(plan.Voice);
            if (_dummy != null)
            {
                BeginDummy(plan, pos);
                return;
            }
            switch (plan.Kind)
            {
                case HabitKind.ChaseButterfly:
                    _anchor = PointNear(pos, 2.5f, 3.6f) + Vector3.up * 0.6f;
                    _fly = Butterfly(_anchor);
                    Sfx.PlayVaried(SoundId.Swish, 0.25f);
                    break;
                case HabitKind.Prowl:
                    _goal = PointNear(pos, 3.5f, 4.8f);
                    _leaf = Leaf(_goal + Vector3.up * 1.6f, new Color(0.85f, 0.62f, 0.25f));   // lá khô rơi từ trên xuống
                    _leaf.Flying = true;
                    _leaf.Vel = new Vector3(0f, -0.35f, 0f);
                    break;
                case HabitKind.ClawTree:
                case HabitKind.CircleTree:
                case HabitKind.PerchTree:
                case HabitKind.CoilShade:
                    PickTree(pos);
                    _goal = TreeStand(pos, plan.Kind == HabitKind.CoilShade ? 1.7f : plan.Kind == HabitKind.ClawTree ? 0.95f : 1.1f);
                    _angle = Mathf.Atan2(pos.z - _tree.z, pos.x - _tree.x);
                    break;
                case HabitKind.Sunbathe:
                    _goal = SunnySpot(pos);
                    break;
                case HabitKind.SkyLoop:
                    _anchor = Center();
                    _angle = Mathf.Atan2(pos.z - _anchor.z, pos.x - _anchor.x);
                    break;
                case HabitKind.Zoomies:
                    _goal = PointNear(pos, 2.5f, 4f);
                    break;
                case HabitKind.RollGrass:
                case HabitKind.BellyUp:
                    _goal = PointNear(pos, 1f, 2.2f);
                    break;
                case HabitKind.ChaseTail:
                    _dir = Random.value < 0.5f ? 1f : -1f;   // +1: đuôi bên trái, đuổi vòng ngược chiều kim đồng hồ
                    _anchor = TailCircleCenter(pc);
                    break;
                case HabitKind.PounceLeaf:
                    _goal = PointNear(pos, 2.2f, 3.2f);
                    _leaf = Leaf(_goal + Vector3.up * 1.5f, new Color(0.9f, 0.55f, 0.2f));   // lá vàng rơi chao liệng
                    _leaf.Flying = true;
                    _leaf.Vel = new Vector3(0f, -0.3f, 0f);
                    break;
                case HabitKind.PawWater:
                    _spot = PawAI.Garden.Scenery.WaterPlay.Pick(WaterSpots?.Invoke(), new System.Numerics.Vector2(pos.x, pos.z), Random.value, Random.value);
                    if (_spot == null)
                    {
                        plan.Kind = HabitKind.Explore;   // vườn không có chỗ vọc nước: đi đánh hơi khám phá
                        _goal = PointNear(pos, 2f, 4f);
                    }
                    else
                    {
                        _goal = new Vector3(_spot.Stand.X, 0f, _spot.Stand.Y);
                        _anchor = new Vector3(_spot.Water.X, _spot.Surface, _spot.Water.Y);
                        if (_spot.CanWade) plan.Seconds = Mathf.Max(plan.Seconds, 34f);   // bờ suối lội được: khều vài cái rồi bước xuống lội
                    }
                    _wadeHits = 0;
                    break;
                case HabitKind.HideBush:
                {
                    GardenBushes bushes = Bushes?.Invoke();
                    _bush = bushes != null ? bushes.Nearest(pos, 11f) : -1;
                    _found = false;
                    if (_bush < 0)
                    {
                        plan.Kind = HabitKind.Explore;   // không có bụi gần: đi đánh hơi khám phá
                        _goal = PointNear(pos, 2f, 4f);
                        break;
                    }
                    var spot = bushes.Spots[_bush];
                    _goal = new Vector3(spot.Front.X, 0f, spot.Front.Y);
                    _anchor = new Vector3(spot.Pos.X, spot.Pos.Y, spot.Pos.Z);
                    break;
                }
                case HabitKind.BushDry:   // tắm xong: tới bụi sạch gần nhất chui vào cọ người cho khô (17/12)
                {
                    GardenBushes bushes = Bushes?.Invoke();
                    _bush = bushes != null ? bushes.Nearest(pos, 14f) : -1;
                    _found = false;
                    if (_bush < 0)
                    {
                        plan.Kind = HabitKind.RollGrass;   // không có bụi gần: lăn cỏ cho khô
                        _goal = PointNear(pos, 1f, 2.2f);
                        break;
                    }
                    var spot = bushes.Spots[_bush];
                    _goal = new Vector3(spot.Front.X, 0f, spot.Front.Y);
                    _anchor = new Vector3(spot.Pos.X, spot.Pos.Y, spot.Pos.Z);
                    break;
                }
                case HabitKind.WaterCrops:
                {
                    FarmView fv = Farm?.Invoke();
                    _plot = _wantPlot >= 0 ? _wantPlot : _farmSvc != null ? _farmSvc.DryPlot() : -1;
                    _wantPlot = -1;
                    _spot = _plot >= 0 && fv != null ? PondSpot(_plot) : null;
                    if (_spot == null || _farmSvc == null)
                    {
                        plan.Kind = HabitKind.Explore;
                        _goal = PointNear(pos, 2f, 4f);
                        break;
                    }
                    _goal = new Vector3(_spot.Stand.X, 0f, _spot.Stand.Y);
                    _anchor = new Vector3(_spot.Water.X, _spot.Surface, _spot.Water.Y);
                    break;
                }
                case HabitKind.CatchBug:
                {
                    FarmView fv = Farm?.Invoke();
                    _plot = _wantPlot >= 0 && _farmSvc != null && _farmSvc.HasPest(_wantPlot) ? _wantPlot : _farmSvc != null ? _farmSvc.PestPlot : -1;
                    _wantPlot = -1;
                    _dodged = false;
                    if (_plot < 0 || fv == null || !fv.PestAt(_plot).HasValue)
                    {
                        plan.Kind = HabitKind.Explore;
                        _goal = PointNear(pos, 2f, 4f);
                        break;
                    }
                    _goal = fv.PestAt(_plot).Value;
                    break;
                }
                case HabitKind.Drink:
                    BeginDrink(plan, pos);
                    break;
                case HabitKind.ShowWatch:
                case HabitKind.ShowPeekTree:
                case HabitKind.ShowHideBush:
                case HabitKind.ShowHideCorner:   // pháo hoa / đèn trời mua ở quầy (GardenHabits.Show.cs)
                    BeginShow(plan, pos);
                    break;
                case HabitKind.Toilet:
                    if (_toilet == null) { plan.Kind = HabitKind.Explore; _goal = PointNear(pos, 2f, 4f); break; }
                    _toSand = false;
                    _goal = pos;
                    break;
                case HabitKind.SandPlay:   // GardenHabits.Sand.cs
                    BeginSand();
                    break;
                case HabitKind.SkillShow:
                    _goal = pos + Flat(pc.transform.forward) * 1.1f;
                    if (!plan.Upward) _leaf = Leaf(_goal + Vector3.up * 0.06f, new Color(0.45f, 0.72f, 0.3f));
                    break;
                default:
                    _goal = PointNear(pos, 2f, 4f);
                    break;
            }
        }

        /// <summary>Hết tập tính (xong / bị gọi giữa chừng): dọn vật, thôi bay / rình / đậu.</summary>
        private void Finish(PetController pc, bool done)
        {
            SpeciesAvatar sa = Sa(pc);
            if (sa != null)
            {
                sa.SetFlyWish(false);
                sa.SetProwl(0f);
            }
            if (pc != null)
            {
                pc.HabitPerch = null;
                pc.HabitBend = 0f;
                pc.HabitBelly = 0f;
            }
            if (_fly != null) _fly.Flying = false;   // bay đi
            if (_fly != null) _fly.Life = 2.5f;
            if (_leaf != null) _leaf.Life = Mathf.Min(_leaf.Life < 0f ? 2f : _leaf.Life, 2f);
            DropLotus();
            _plan = null;
        }

        private void Abort()
        {
            PetController pc = _bound;
            if (_plan != null) Finish(pc, false);
            if (pc != null && pc.Habit != null) pc.EndHabit();
        }

        private void Done(PetController pc)
        {
            Finish(pc, true);
            pc.EndHabit();
        }

        // ================================================================== từng tập tính

        private void Step(PetController pc, float dt)
        {
            SpeciesAvatar sa = Sa(pc);
            Vector3 pos = pc.transform.position;
            bool late = _t > _plan.Seconds - 0.4f;
            switch (_plan.Kind)
            {
                case HabitKind.ChaseButterfly: ChaseButterfly(pc, sa, pos, dt); break;
                case HabitKind.Prowl: Prowl(pc, sa, pos, dt); break;
                case HabitKind.ClawTree: ClawTree(pc, sa, pos, dt); break;
                case HabitKind.CircleTree: CircleTree(pc, sa, pos, dt); break;
                case HabitKind.PerchTree: PerchTree(pc, sa, pos, dt); break;
                case HabitKind.Sunbathe:
                case HabitKind.CoilShade: Rest(pc, sa, pos, dt); break;
                case HabitKind.SkyLoop: SkyLoop(pc, sa, pos, dt); break;
                case HabitKind.SkillShow: SkillShow(pc, sa, pos, dt); break;
                case HabitKind.Zoomies: Zoomies(pc, pos); break;
                case HabitKind.RollGrass: RollGrass(pc, pos, dt); break;
                case HabitKind.ChaseTail: ChaseTail(pc, pos, dt); break;
                case HabitKind.BellyUp: BellyUp(pc, pos, dt); break;
                case HabitKind.PounceLeaf: PounceLeaf(pc, pos); break;
                case HabitKind.PawWater: PawWater(pc, pos, dt); break;
                case HabitKind.HideBush: HideBush(pc, sa, pos, dt); break;
                case HabitKind.BushDry: BushDry(pc, sa, pos, dt); break;
                case HabitKind.WaterCrops: WaterCrops(pc, pos, dt); break;
                case HabitKind.CatchBug: CatchBug(pc, sa, pos, dt); break;
                case HabitKind.Toilet: Toilet(pc, sa, pos, dt); break;
                case HabitKind.Drink: Drink(pc, pos, dt); break;
                case HabitKind.SandPlay: SandPlay(pc, pos, dt); break;
                case HabitKind.ShowWatch:
                case HabitKind.ShowPeekTree:
                case HabitKind.ShowHideBush:
                case HabitKind.ShowHideCorner: ShowReact(pc, sa, pos, dt); break;
                default: Explore(pc, sa, pos, dt); break;
            }
            if (late && _plan != null) Done(pc);
        }

        /// <summary>Mèo đuổi bướm: chạy theo → khom lắc mông → vồ → bướm vụt đi; 3 lần; đôi khi bướm đậu lên đầu bé.</summary>
        private void ChaseButterfly(PetController pc, SpeciesAvatar sa, Vector3 pos, float dt)
        {
            if (_fly == null) return;
            if (_phase != 3) _fly.Pos = _anchor + new Vector3(Mathf.Sin(_t * 1.7f) * 0.45f, Mathf.Sin(_t * 3.1f) * 0.18f, Mathf.Cos(_t * 1.3f) * 0.4f);
            Vector3 flyGround = new Vector3(_fly.Pos.x, 0f, _fly.Pos.z);
            switch (_phase)
            {
                case 0:   // chạy theo bướm
                    pc.HabitMove(flyGround - Flat(flyGround - pos).normalized * 0.7f, true);
                    if (pc.GroundDistance(flyGround) < 1.25f || _phaseT > 5f) Phase(1);
                    break;
                case 1:   // khom người rình, lắc mông
                    pc.HabitHold(flyGround);
                    sa?.SetProwl(0.9f);
                    if (_phaseT > 0.45f)
                    {
                        sa?.SetProwl(0f);
                        if (sa != null) sa.PlayAttack(AttackMotion.Pounce, 0.42f);
                        else pc.Pounce();
                        Sfx.PlayVaried(SoundId.Pounce, 0.4f);
                        Phase(2);
                    }
                    break;
                case 2:   // vồ: bướm vụt bay chỗ khác
                    if (_phaseT > 0.38f && _count == _swept)
                    {
                        _swept++;
                        _count++;
                        _g.Burst(_fly.Pos, new Color(2f, 1.8f, 1.2f), 6, 1.6f, 0.05f, 0.35f, null, 0f, 3f);
                        _anchor = PointNear(_anchor, 1.6f, 2.6f) + Vector3.up * 0.6f;
                    }
                    if (_phaseT > 0.95f) Phase(_count >= 3 || _t > _plan.Seconds - 3f ? 3 : 0);
                    break;
                case 3:   // kết: bướm đậu lên đầu bé 1 lúc (35%) hoặc bay mất
                    pc.HabitHold();
                    if (_phaseT < dt * 1.5f)
                    {
                        bool caught = Random.value < 0.35f;
                        _count = caught ? 100 : -100;
                        Voice(caught ? VoiceMood.Happy : VoiceMood.Grumble);
                        if (caught) pc.Cheer(2);
                    }
                    if (_count == 100) _fly.Pos = Vector3.Lerp(_fly.Pos, pc.Avatar.HeadTop + Vector3.up * 0.05f, 1f - Mathf.Exp(-dt * 6f));
                    else _fly.Pos += new Vector3(0.6f, 0.9f, 0.3f) * dt;
                    if (_phaseT > 2f) Done(pc);
                    break;
            }
        }

        /// <summary>Hổ rình mồi: lá khô rơi, hổ hạ thấp người bò rình chậm rãi, nằm im rồi bật vồ.</summary>
        private void Prowl(PetController pc, SpeciesAvatar sa, Vector3 pos, float dt)
        {
            if (_leaf == null) return;
            switch (_phase)
            {
                case 0:   // bò rình
                    sa?.SetProwl(1f);
                    pc.HabitMove(_goal - Flat(_goal - pos).normalized * 1.5f, false, 0.45f);
                    if (pc.GroundDistance(_goal) < 1.8f || _phaseT > 7f) Phase(1);
                    break;
                case 1:   // nằm im nhìn mồi
                    pc.HabitHold(_goal);
                    sa?.SetProwl(1f);
                    if (_phaseT > 0.7f)
                    {
                        sa?.SetProwl(0f);
                        if (sa != null) sa.PlayAttack(AttackMotion.Stalk, 0.55f);
                        else pc.Pounce();
                        Phase(2);
                    }
                    break;
                case 2:   // vồ trúng: lá bật lên
                    if (_phaseT > 0.5f && !_impactDone)
                    {
                        _impactDone = true;
                        _leaf.Flying = true;
                        _leaf.Vel = new Vector3(Random.Range(-0.5f, 0.5f), 2.2f, Random.Range(-0.5f, 0.5f));
                        _leaf.Life = 1.6f;
                        _g.Burst(_leaf.Pos + Vector3.up * 0.1f, new Color(1.6f, 1.3f, 0.6f), 10, 2.2f, 0.06f, 0.4f, null, 2f, 3f);
                        Sfx.Play(SoundId.Pounce, 0.45f); Sfx.Play(SoundId.BushRustle, 0.2f, 1.2f);
                        Voice(VoiceMood.Happy);
                    }
                    if (_phaseT > 1.4f)
                    {
                        sa?.PlayIdle(IdleAct.Sit, 2.5f);
                        Phase(3);
                    }
                    break;
                default:
                    if (_phaseT > 2.4f) Done(pc);
                    break;
            }
        }

        /// <summary>Cào cây: tới gốc, chồm lên mài vuốt, vụn gỗ bay.</summary>
        private void ClawTree(PetController pc, SpeciesAvatar sa, Vector3 pos, float dt)
        {
            if (_phase == 0)
            {
                pc.HabitMove(_goal, _dummy != null);
                if (pc.GroundDistance(_goal) < (_dummy != null ? 0.18f : 0.35f) || _phaseT > (_dummy != null ? 2.5f : 6f))
                {
                    Phase(1);
                    _count = 0;
                }
                return;
            }
            pc.HabitHold(_tree);
            if (_count == 0)   // 26/12: chờ bé đứng yên hẳn rồi mới chồm lên (đang bước mà bắt đầu thì động tác bị hủy, bé chỉ đứng nhìn)
            {
                if (_phaseT < ClawSettle) return;
                _count = 1;
                if (sa != null) sa.PlayIdle(IdleAct.ClawTree, ClawSeconds);
                else pc.Avatar.PlayTrain(3f);
            }
            if (_dummy != null) ClawDummy(pos);
            else if (Rate(ref _acc, 7f, dt) > 0 && _phaseT < 3.4f)   // vụn gỗ bay
            {
                Vector3 bark = _tree + Flat(pos - _tree).normalized * 0.3f * _treeScale + Vector3.up * Random.Range(0.4f, 0.8f);
                _g.Emit(new Glow
                {
                    Pos = bark, Vel = Flat(pos - _tree).normalized * Random.Range(0.4f, 0.9f) + Vector3.up * Random.Range(0.3f, 0.9f), Color = new Color(0.55f, 0.36f, 0.2f),
                    EndColor = new Color(0.45f, 0.3f, 0.18f), Size = 0.05f, EndSize = 0.03f, Life = 0.6f, Gravity = 4f, Opacity = 0.9f,
                });
                if (Random.value < 0.3f) Sfx.Play(SoundId.Scratch, 0.4f);
            }
            if (_phaseT > ClawSettle + ClawSeconds + 0.2f)
            {
                Voice(VoiceMood.Content);
                Done(pc);
            }
        }

        /// <summary>Chim bay quanh tán cây 2 vòng rồi đáp.</summary>
        private void CircleTree(PetController pc, SpeciesAvatar sa, Vector3 pos, float dt)
        {
            float r = 2f * _treeScale;
            switch (_phase)
            {
                case 0:   // cất cánh
                    sa?.SetFlyWish(true, Mathf.Clamp(_treeHeight * 0.7f, 1.3f, 4f));   // bay quanh ngang tán cây
                    pc.HabitMove(_tree + new Vector3(Mathf.Cos(_angle), 0f, Mathf.Sin(_angle)) * r, true);
                    if ((sa == null || sa.Airborne > 0.6f) && _phaseT > 0.6f || _phaseT > 2.5f) Phase(1);
                    break;
                case 1:   // bay vòng
                {
                    float w = 1.15f;
                    _angle += dt * w;
                    _swept += dt * w;
                    pc.HabitMove(_tree + new Vector3(Mathf.Cos(_angle + 0.5f), 0f, Mathf.Sin(_angle + 0.5f)) * r, true);
                    if (_swept >= Mathf.PI * 4f) Phase(2);
                    break;
                }
                default:   // đáp
                    sa?.SetFlyWish(false);
                    pc.HabitHold();
                    if (_phaseT > 1.6f)
                    {
                        Voice(VoiceMood.Happy);
                        Done(pc);
                    }
                    break;
            }
        }

        /// <summary>Chim bay lên đậu cành, hót líu lo, rồi bay xuống.</summary>
        private void PerchTree(PetController pc, SpeciesAvatar sa, Vector3 pos, float dt)
        {
            switch (_phase)
            {
                case 0:   // bay tới gốc cây
                    sa?.SetFlyWish(true, 1.2f);
                    pc.HabitMove(_goal, true);
                    if (pc.GroundDistance(_goal) < 0.4f || _phaseT > 6f) Phase(1);
                    break;
                case 1:   // đậu cành
                {
                    Vector3 side = Flat(_goal - _tree).normalized;
                    // vườn 3D: đậu đúng trên cành (điểm đậu của bộ dựng cây); vườn cũ: ước chừng
                    pc.HabitPerch = _perch ?? _tree + side * (0.85f * _treeScale) + Vector3.up * (1.95f * _treeScale);
                    sa?.SetFlyWish(false);
                    pc.HabitHold(pos + side * 3f);
                    if (_phaseT > 0.8f && Rate(ref _acc, 0.38f, dt) > 0)
                    {
                        Idle(pc, IdleAct.Sing, 2.4f);
                        Sfx.PlayVaried(Random.value < 0.5f ? SoundId.BirdA : SoundId.BirdB, 0.35f, 0.12f);
                    }
                    if (_phaseT > 1.2f && _count == 0)
                    {
                        _count = 1;
                        Voice(VoiceMood.Happy);
                    }
                    if (_phaseT > _plan.Seconds - 3f) Phase(2);
                    break;
                }
                default:   // bay xuống
                    pc.HabitPerch = null;
                    sa?.SetFlyWish(_phaseT < 0.9f, 0.8f);
                    pc.HabitHold();
                    if (_phaseT > 1.8f) Done(pc);
                    break;
            }
        }

        /// <summary>Phơi nắng (rắn duỗi mình, rồng dang cánh, rùa) / cuộn nghỉ dưới bóng cây (rắn).</summary>
        private void Rest(PetController pc, SpeciesAvatar sa, Vector3 pos, float dt)
        {
            bool sun = _plan.Kind == HabitKind.Sunbathe;
            if (_phase == 0)
            {
                pc.HabitMove(_goal, false);
                if (pc.GroundDistance(_goal) < 0.4f || _phaseT > 7f) Phase(1);
                return;
            }
            pc.HabitHold(sun ? (Vector3?)null : _tree);
            float left = _plan.Seconds - _t - 0.6f;
            if (_count == 0 && left > 1f)
            {
                _count = 1;
                Idle(pc, sun ? IdleAct.Sunbathe : IdleAct.CoilRest, left);
            }
            if (sun && Rate(ref _acc, 5f, dt) > 0)   // nắng ấm: hạt vàng lấp lánh bay quanh
                _g.Emit(new Glow
                {
                    Pos = pos + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.2f, 0.7f), Random.Range(-0.5f, 0.5f)), Vel = new Vector3(0f, 0.2f, 0f),
                    Color = new Color(2.2f, 1.8f, 0.8f), EndColor = new Color(1.2f, 0.8f, 0.3f), Size = 0.07f, EndSize = 0f, Life = 1.1f, FadeIn = 0.3f,
                });
        }

        /// <summary>Rồng / đại bàng bay một vòng thật cao trên vườn, phả khói, rồi đáp.</summary>
        private void SkyLoop(PetController pc, SpeciesAvatar sa, Vector3 pos, float dt)
        {
            const float r = 4.6f;
            switch (_phase)
            {
                case 0:
                    sa?.SetFlyWish(true, 2.6f);
                    pc.HabitMove(_anchor + new Vector3(Mathf.Cos(_angle), 0f, Mathf.Sin(_angle)) * r, true);
                    if ((sa == null || sa.Airborne > 0.5f) && _phaseT > 0.8f || _phaseT > 3f) Phase(1);
                    break;
                case 1:
                {
                    const float w = 0.6f;
                    _angle += dt * w;
                    _swept += dt * w;
                    pc.HabitMove(_anchor + new Vector3(Mathf.Cos(_angle + 0.6f), 0f, Mathf.Sin(_angle + 0.6f)) * r, true);
                    if (Rate(ref _acc, 1.2f, dt) > 0) Smoke(pc.MouthPosition);
                    if (_swept >= Mathf.PI * 2f) Phase(2);
                    break;
                }
                default:
                    sa?.SetFlyWish(false);
                    pc.HabitHold();
                    if (_phaseT > 2.6f || sa != null && sa.Airborne < 0.05f && _phaseT > 0.8f)
                    {
                        Voice(VoiceMood.Content);
                        Done(pc);
                    }
                    break;
            }
        }

        /// <summary>Đi đánh hơi khám phá 3 chỗ.</summary>
        private void Explore(PetController pc, SpeciesAvatar sa, Vector3 pos, float dt)
        {
            if (_phase == 0)
            {
                pc.HabitMove(_goal, false);
                if (pc.GroundDistance(_goal) < 0.4f || _phaseT > 6f)
                {
                    Phase(1);
                    Idle(pc, IdleAct.Sniff, 1.6f);
                }
                return;
            }
            pc.HabitHold();
            if (_phaseT > 1.8f)
            {
                _count++;
                if (_count >= 3) Done(pc);
                else
                {
                    _goal = PointNear(pos, 1.5f, 3f);
                    Phase(0);
                }
            }
        }

        // ================================================================== trò tự chơi lúc vui (Phase 24)

        /// <summary>Vui quá phi vòng vòng: chạy hết tốc qua 5 điểm quanh vườn (bụi tung theo chân), phanh gấp rồi ngồi thở.</summary>
        private void Zoomies(PetController pc, Vector3 pos)
        {
            if (_phase == 0)
            {
                pc.HabitMove(_goal, true, 1.45f);
                if (pc.GroundDistance(_goal) > 0.6f && _phaseT < 3.5f) return;
                _count++;
                if (_count < 5)
                {
                    Vector3 ahead = pos + Flat(pc.transform.forward) * 2.5f;   // chạy tiếp hướng gần phía trước: thành vòng lượn, không quay ngoắt
                    _goal = PointNear(ahead, 0.5f, 2f);
                    Phase(0);
                    if (Random.value < 0.4f) pc.Avatar.PlayHop();
                    return;
                }
                Phase(1);
                Idle(pc, IdleAct.Sit, 2f);
                PetVoicePlayer.Play(VoiceMood.Happy, 0.4f, 0.1f);
                return;
            }
            pc.HabitHold();
            if (_phaseT > 2.3f) Done(pc);
        }

        /// <summary>Lăn lộn trên cỏ: tới bãi cỏ gần, nằm ngửa lăn qua lại, cỏ vụn bay.</summary>
        private void RollGrass(PetController pc, Vector3 pos, float dt)
        {
            if (_phase == 0)
            {
                pc.HabitMove(_goal, false);
                if (pc.GroundDistance(_goal) > 0.4f && _phaseT < 5f) return;
                Phase(1);
                Idle(pc, IdleAct.RollOver, 3.4f);
                return;
            }
            pc.HabitHold();
            if (Rate(ref _acc, 9f, dt) > 0 && _phaseT < 3.2f)   // cỏ vụn
                _g.Emit(new Glow
                {
                    Pos = pos + new Vector3(Random.Range(-0.25f, 0.25f), 0.08f, Random.Range(-0.25f, 0.25f)),
                    Vel = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.6f, 1.2f), Random.Range(-0.5f, 0.5f)),
                    Color = new Color(0.45f, 0.75f, 0.3f), EndColor = new Color(0.4f, 0.65f, 0.25f), Size = 0.05f, EndSize = 0.035f, Life = 0.7f, Gravity = 4f, Opacity = 0.9f,
                });
            if (_phaseT > 3.8f)
            {
                Voice(VoiceMood.Content);
                Done(pc);
            }
        }

        /// <summary>
        /// Nằm ngửa phơi bụng (13/12): ra bãi cỏ, đứng nghiêng người cho người chơi thấy, ngả phịch xuống rồi lăn ngửa hẳn ra,
        /// 4 chân co lên, uốn éo cọ lưng xuống cỏ, ngoái đầu nhìn người chơi đòi gãi bụng; xong lăn sấp lại đứng dậy.
        /// </summary>
        private void BellyUp(PetController pc, Vector3 pos, float dt)
        {
            switch (_phase)
            {
                case 0:   // ra chỗ cỏ
                    pc.HabitMove(_goal, false);
                    if (pc.GroundDistance(_goal) > 0.4f && _phaseT < 5f) return;
                    Phase(1);
                    break;
                case 1:   // quay ngang người với camera (bụng hướng về người chơi khi lăn ngửa)
                {
                    Camera cam = Camera.main;
                    Vector3 toCam = cam != null ? Flat(cam.transform.position - pos) : Vector3.back;
                    pc.HabitHold(pos + Vector3.Cross(Vector3.up, toCam.normalized) * 2f);
                    if (_phaseT > 0.6f)
                    {
                        Phase(2);
                        PetVoicePlayer.Play(VoiceMood.Happy, 0.3f, 0.1f);
                    }
                    break;
                }
                case 2:   // lăn ngửa, uốn éo cọ lưng
                    pc.HabitHold();
                    pc.HabitBelly = 1f;
                    if (_phaseT > 0.5f && _phaseT < 2.5f && Rate(ref _acc, 6f, dt) > 0)   // cỏ vụn lúc cọ lưng
                        _g.Emit(new Glow
                        {
                            Pos = pos + new Vector3(Random.Range(-0.3f, 0.3f), 0.06f, Random.Range(-0.3f, 0.3f)),
                            Vel = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.5f, 1f), Random.Range(-0.4f, 0.4f)),
                            Color = new Color(0.45f, 0.75f, 0.3f), EndColor = new Color(0.4f, 0.65f, 0.25f), Size = 0.045f, EndSize = 0.03f, Life = 0.6f, Gravity = 4f, Opacity = 0.9f,
                        });
                    if (_t > _plan.Seconds - 2.3f)
                    {
                        Phase(3);
                        pc.HabitBelly = 0f;
                    }
                    break;
                default:   // lăn sấp lại, đứng dậy
                    pc.HabitHold();
                    if (_phaseT > 1.6f)
                    {
                        Voice(VoiceMood.Content);
                        Done(pc);
                    }
                    break;
            }
        }

        private const float TailCircle = 0.3f;   // bán kính vòng chạy quanh khi đuổi đuôi (m): hông gần như tại chỗ, 4 chân bước thật

        /// <summary>Tâm vòng đuổi đuôi: lệch sang phía đuôi đang cong về (_dir = +1 bên trái).</summary>
        private Vector3 TailCircleCenter(PetController pc) =>
            pc.transform.position - Flat(pc.transform.right).normalized * (_dir * TailCircle);

        /// <summary>Chạy vòng nhỏ quanh tâm: đích luôn đi trước ~70° trên vòng, NavMeshAgent bước theo nên chân chạy thật (không xoay cả model tại chỗ).</summary>
        private void CircleAfterTail(PetController pc, Vector3 pos)
        {
            Vector3 radial = Flat(pos - _anchor);
            if (radial.sqrMagnitude < 0.0004f) radial = Flat(pc.transform.right) * _dir;
            radial.Normalize();
            Vector3 tangent = _dir * Vector3.Cross(radial, Vector3.up);   // tâm nằm phía bên cong của người
            const float lead = 1.2f;
            pc.HabitMove(_anchor + (radial * Mathf.Cos(lead) + tangent * Mathf.Sin(lead)) * TailCircle, false, 0.95f);
        }

        /// <summary>
        /// Đuổi đuôi (13/12, như mèo thật): ngoái đầu thấy chóp đuôi ngoe nguẩy, khom lắc mông; rồi uốn cong người hình chữ C (đầu vòng về
        /// phía đuôi), 4 chân chạy vòng nhỏ đuổi theo; khựng lại khều đuôi 1 cái, quay ngoắt đổi chiều đuổi tiếp; xong chóng mặt lảo đảo (sao vàng).
        /// </summary>
        private void ChaseTail(PetController pc, Vector3 pos, float dt)
        {
            switch (_phase)
            {
                case 0:   // ngoái đầu nhìn đuôi, lắc mông
                    pc.HabitBend = 40f * _dir;
                    pc.HabitHold(pos + Flat(pc.transform.forward) * 2f);
                    if (_phaseT < dt * 1.5f) pc.Avatar.PlayEmote(PetEmote.ButtWiggle);
                    if (_phaseT > 1.2f)
                    {
                        _anchor = TailCircleCenter(pc);
                        Phase(1);
                    }
                    break;
                case 1:   // cong người đuổi vòng
                case 3:   // đổi chiều đuổi tiếp
                    pc.HabitBend = 60f * _dir;
                    CircleAfterTail(pc, pos);
                    if (Rate(ref _acc, 2.2f, dt) > 0) Sfx.PlayVaried(SoundId.Swish, 0.2f, 0.15f);
                    if (_phase == 1 && _phaseT > 2.4f) Phase(2);
                    else if (_phase == 3 && _phaseT > 2f)
                    {
                        Phase(4);
                        pc.Avatar.PlayEmote(PetEmote.Dizzy);
                    }
                    break;
                case 2:   // khựng lại, khều chóp đuôi, rồi quay ngoắt đổi chiều
                    pc.HabitBend = 70f * _dir;
                    pc.HabitHold();
                    if (_phaseT < dt * 1.5f) pc.Avatar.PlayEmote(PetEmote.PawBat);
                    if (_phaseT > 0.75f)
                    {
                        _dir = -_dir;
                        _anchor = TailCircleCenter(pc);
                        Phase(3);
                    }
                    break;
                default:   // chóng mặt
                    pc.HabitBend = 15f * _dir * Mathf.Sin(_phaseT * 5f);   // người còn lắc lư
                    pc.HabitHold();
                    if (Rate(ref _acc, 6f, dt) > 0 && _phaseT < 1.5f)
                    {
                        float a = _fxClock * 6f + Random.Range(0f, 6.3f);
                        _g.Emit(new Glow
                        {
                            Pos = pos + Vector3.up * 0.75f + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.22f,
                            Vel = new Vector3(-Mathf.Sin(a), 0.1f, Mathf.Cos(a)) * 0.6f, Color = new Color(2.2f, 1.9f, 0.5f),
                            EndColor = new Color(1.6f, 1.2f, 0.3f), Size = 0.06f, EndSize = 0.02f, Life = 0.6f, Opacity = 1f,
                        });
                    }
                    if (_phaseT > 1.9f)
                    {
                        Voice(VoiceMood.Surprise);
                        Done(pc);
                    }
                    break;
            }
        }

        /// <summary>Vồ lá: lá vàng rơi, bé lại gần, khom lắc mông rình, vồ + khều chân, lá bay đi chỗ khác; 3 lần.</summary>
        private void PounceLeaf(PetController pc, Vector3 pos)
        {
            if (_leaf == null) return;
            Vector3 leaf = Flat(_leaf.Pos);
            switch (_phase)
            {
                case 0:   // lại gần chỗ lá rơi
                {
                    Vector3 to = leaf - Flat(pos);
                    pc.HabitMove(to.sqrMagnitude > 0.01f ? leaf - to.normalized * 0.75f : leaf, false, 0.85f);
                    if ((pc.GroundDistance(leaf) < 1.05f && !_leaf.Flying) || _phaseT > 6f)
                    {
                        Phase(1);
                        pc.HabitHold(leaf);
                        pc.Stalk(leaf);
                    }
                    break;
                }
                case 1:   // rình
                    pc.HabitHold(leaf);
                    if (_phaseT > PetEmotes.Seconds(PetEmote.ButtWiggle))
                    {
                        Phase(2);
                        pc.Pounce();
                        pc.PawBat(leaf);
                    }
                    break;
                case 2:   // vồ trúng: lá bật đi
                    pc.HabitHold(leaf);
                    if (_phaseT > PetEmotes.Seconds(PetEmote.PawBat) * PetEmotes.PawBatContact && !_impactDone)   // đúng lúc chân vỗ xuống
                    {
                        _impactDone = true;
                        _count++;
                        Vector3 away = Flat(leaf - pos);
                        away = away.sqrMagnitude > 0.01f ? away.normalized : Flat(pc.transform.forward);
                        away = Quaternion.Euler(0f, Random.Range(-60f, 60f), 0f) * away;
                        _leaf.Flying = true;
                        _leaf.Vel = away * Random.Range(1.1f, 1.6f) + Vector3.up * 1.7f;
                        _g.Burst(_leaf.Pos + Vector3.up * 0.05f, new Color(1.6f, 1.2f, 0.5f), 6, 1.6f, 0.04f, 0.35f, null, 2f, 3f);
                    }
                    if (_phaseT > 0.6f)
                    {
                        _impactDone = false;
                        if (_count >= 3 || _t > _plan.Seconds - 3f)
                        {
                            Phase(3);
                            Idle(pc, IdleAct.Sit, 2f);
                            Voice(VoiceMood.Happy);
                        }
                        else Phase(0);
                    }
                    break;
                default:
                    pc.HabitHold();
                    if (_phaseT > 2.1f) Done(pc);
                    break;
            }
        }

        /// <summary>
        /// Vọc nước (Dat 16/12): ra bờ suối / bờ ao sen, khom người nhìn mặt nước, thò chân khều nước 3-4 lần (nước bắn tung tóe, mặt nước
        /// gợn vòng, tiếng tõm), giữa chừng có lúc rụt chân lắc lắc vì ướt, xong ngồi xuống liếm chân.
        /// Bờ suối nông (16/12 tối, Dat: "suối bé chưa đi lên chơi được"): khều vài cái rồi bước hẳn xuống giữa dòng, lội chầm chậm dọc suối
        /// (mỗi bước nước gợn + lách tách), đứng rình rồi vồ nước 3 lần, lên bờ rũ mình nước văng tứ phía, ngồi liếm chân.
        /// </summary>
        private void PawWater(PetController pc, Vector3 pos, float dt)
        {
            if (_spot == null) return;
            Vector3 water = _anchor;
            switch (_phase)
            {
                case 0:   // ra bờ
                    pc.HabitMove(_goal, false, 0.9f);
                    if (pc.GroundDistance(_goal) < 0.22f || _phaseT > 8f)
                    {
                        Phase(1);
                        pc.HabitHold(water);
                        pc.Stalk(water);
                    }
                    break;
                case 1:   // khom nhìn mặt nước (lần sau nhìn ngắn hơn)
                    pc.HabitHold(water);
                    if (Rate(ref _acc, 0.9f, dt) > 0) WaterSplash?.Invoke(water + new Vector3(Random.Range(-0.15f, 0.15f), 0f, Random.Range(-0.15f, 0.15f)), 0.25f);   // gợn nhẹ mặt nước bé đang nhìn
                    if (_phaseT > (_count == 0 ? PetEmotes.Seconds(PetEmote.ButtWiggle) : 0.7f))
                    {
                        Phase(2);
                        pc.PawBat(water);
                    }
                    break;
                case 2:   // khều trúng nước
                    pc.HabitHold(water);
                    if (_phaseT > PetEmotes.Seconds(PetEmote.PawBat) * PetEmotes.PawBatContact && !_impactDone)
                    {
                        _impactDone = true;
                        _count++;
                        Splash(water, Flat(water - pos));
                    }
                    if (_phaseT > 0.75f)
                    {
                        _impactDone = false;
                        if (_spot.CanWade && _count >= 3 && _wadeHits == 0 && _t < _plan.Seconds - 16f)
                        {
                            Phase(10);   // bờ suối nông: khều chán thì bước hẳn xuống lội (16/12 tối)
                            Voice(VoiceMood.Happy);
                        }
                        else if (_count >= 4 || _t > _plan.Seconds - 3f)
                        {
                            Phase(3);
                            Idle(pc, IdleAct.Sit, 2.4f);
                            Voice(VoiceMood.Happy);
                        }
                        else if (_count == 2)
                        {
                            Phase(1);   // rụt chân, nhìn lại mặt nước
                            Voice(VoiceMood.Surprise);
                        }
                        else
                        {
                            Phase(2);
                            pc.PawBat(water);
                        }
                    }
                    break;
                case 10:   // bước xuống suối, giữa dòng
                    pc.HabitMove(Ground(_spot.WadeIn), false, 0.7f);
                    FootSplash(pos, dt, 0.32f);
                    if (pc.GroundDistance(Ground(_spot.WadeIn)) < 0.25f || _phaseT > 6f)
                    {
                        Phase(11);
                        if (StreamSurface(pos, out Vector3 at)) { WaterSplash?.Invoke(at, 0.8f); Sfx.Play(SoundId.SplashSmall, 0.35f); }
                    }
                    break;
                case 11:   // lội chầm chậm dọc suối, mỗi bước nước gợn + lách tách
                    pc.HabitMove(Ground(_spot.WadeTo), false, 0.42f);
                    FootSplash(pos, dt, 0.4f);
                    if (pc.GroundDistance(Ground(_spot.WadeTo)) < 0.25f || _phaseT > 9f)
                    {
                        Phase(12);
                        Vector3 ahead = WadeAhead();
                        pc.HabitHold(ahead);
                        pc.Stalk(ahead);
                    }
                    break;
                case 12:   // đứng giữa dòng rình bóng nước / lá trôi
                {
                    Vector3 ahead = WadeAhead();
                    pc.HabitHold(ahead);
                    if (Rate(ref _acc, 1.2f, dt) > 0) WaterSplash?.Invoke(ahead + new Vector3(Random.Range(-0.12f, 0.12f), 0f, Random.Range(-0.12f, 0.12f)), 0.3f);
                    if (_phaseT > PetEmotes.Seconds(PetEmote.ButtWiggle))
                    {
                        Phase(13);
                        pc.PawBat(ahead);
                    }
                    break;
                }
                case 13:   // vồ nước giữa dòng, nước bắn tung tóe
                {
                    Vector3 ahead = WadeAhead();
                    pc.HabitHold(ahead);
                    if (_phaseT > PetEmotes.Seconds(PetEmote.PawBat) * PetEmotes.PawBatContact && !_impactDone)
                    {
                        _impactDone = true;
                        _wadeHits++;
                        Splash(ahead, Flat(ahead - pos));
                    }
                    if (_phaseT > 0.8f)
                    {
                        _impactDone = false;
                        if (_wadeHits >= 3 || _t > _plan.Seconds - 7f)
                        {
                            Phase(14);
                            Voice(VoiceMood.Happy);
                        }
                        else
                        {
                            Phase(13);
                            pc.PawBat(ahead);
                        }
                    }
                    break;
                }
                case 14:   // lên bờ
                    pc.HabitMove(Ground(_spot.WadeOut), false, 0.85f);
                    FootSplash(pos, dt, 0.3f);
                    if (pc.GroundDistance(Ground(_spot.WadeOut)) < 0.25f || _phaseT > 5f)
                    {
                        Phase(15);
                        pc.HabitHold();
                        pc.Avatar.PlayEmote(PetEmote.ShakeOff);
                        ShakeSpray(pos);
                    }
                    break;
                case 15:   // rũ nước xong ngồi liếm chân
                    pc.HabitHold();
                    if (_phaseT > PetEmotes.Seconds(PetEmote.ShakeOff) + 0.2f)
                    {
                        Phase(3);
                        Idle(pc, IdleAct.Groom, 2.4f);
                    }
                    break;
                default:
                    pc.HabitHold();
                    if (_phaseT > 2.5f) Done(pc);
                    break;
            }
        }

        // ------------------------------------------------------------------ vườn rau (16/12)

        /// <summary>Bờ ao sen gần luống nhất (bé múc nước ao, không múc suối); vườn không có bờ ao thì lấy bờ suối gần nhất.</summary>
        private PawAI.Garden.Scenery.WaterSpot PondSpot(int plot)
        {
            IReadOnlyList<PawAI.Garden.Scenery.WaterSpot> spots = WaterSpots?.Invoke();
            FarmView fv = Farm?.Invoke();
            if (spots == null || spots.Count == 0 || fv == null) return null;
            Vector3 row = fv.RowPoint(plot, 0.5f);
            PawAI.Garden.Scenery.WaterSpot best = null;
            float bestD = float.MaxValue;
            for (int pass = 0; pass < 2 && best == null; pass++)
                foreach (PawAI.Garden.Scenery.WaterSpot w in spots)
                {
                    if (pass == 0 && w.Stream) continue;
                    float d = (new Vector3(w.Stand.X, 0f, w.Stand.Y) - Flat(row)).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = w; }
                }
            return best;
        }

        /// <summary>
        /// Bé tưới rau: chạy ra bờ ao sen → cúi ngậm 1 lá sen, múc đầy nước → đi chậm về (lá nước sóng sánh) → đứng sau luống nghiêng lá đổ nước dọc luống
        /// (đất sẫm lại) → còn luống khô thì quay lại ao múc tiếp, hết thì đặt lá xuống, vẫy đuôi.
        /// </summary>
        private void WaterCrops(PetController pc, Vector3 pos, float dt)
        {
            FarmView fv = Farm?.Invoke();
            if (fv == null || _farmSvc == null || _spot == null || _plot < 0) { Done(pc); return; }
            Vector3 water = _anchor;
            switch (_phase)
            {
                case 0:   // chạy ra bờ ao
                    pc.HabitMove(_goal, true);
                    if (pc.GroundDistance(_goal) < 0.25f || _phaseT > 14f)
                    {
                        Phase(1);
                        pc.HabitHold(water);
                        pc.Avatar.PlayEat();   // cúi xuống mặt ao
                    }
                    break;
                case 1:   // ngậm lá sen, múc nước
                    pc.HabitHold(water);
                    if (_phaseT > 0.5f && !_lotusHeld) HoldLotus(true, false);
                    if (_phaseT > 0.9f && _count == 0)
                    {
                        _count = 1;
                        Splash(water, Flat(water - pos));
                        HoldLotus(true, true);
                    }
                    if (_phaseT > 1.6f)
                    {
                        Phase(2);
                        _goal = fv.RowStand(_plot);
                    }
                    break;
                case 2:   // đi về luống (đi nhẹ cho khỏi đổ nước)
                    _goal = fv.RowStand(_plot);
                    pc.HabitMove(_goal, false, 1.05f);
                    if (pc.GroundDistance(_goal) < 0.3f || _phaseT > 16f)
                    {
                        Phase(3);
                        _count = 0;
                        pc.HabitHold(fv.RowPoint(_plot, 0.5f));
                        Sfx.PlayVaried(SoundId.WaterPour, 0.45f);
                    }
                    break;
                case 3:   // nghiêng lá đổ nước dọc luống
                    pc.HabitHold(fv.RowPoint(_plot, 0.5f));
                    _lotusTilt = Mathf.MoveTowards(_lotusTilt, 1f, dt * 2.5f);
                    if (_phaseT > 0.35f && _count == 0)
                    {
                        _count = 1;
                        fv.PourFx(_plot, _lotus != null ? _lotus.position : pc.MouthPosition);
                    }
                    if (_phaseT > 1.5f)
                    {
                        HoldLotus(true, false);
                        _lotusTilt = 0f;
                        if (_farmSvc.Water(_plot, byPet: true) == FarmResult.Ok) _bus?.Publish(new PetDeed(DeedKind.WaterCrops));
                        fv.RefreshNow();
                        int next = _farmSvc.DryPlot((_plot + 1) % Mathf.Max(1, _farmSvc.PlotCount));
                        if (next >= 0 && _t < _plan.Seconds - 14f)
                        {
                            _plot = next;   // còn luống khô: quay lại ao múc tiếp
                            _spot = PondSpot(_plot) ?? _spot;
                            _goal = new Vector3(_spot.Stand.X, 0f, _spot.Stand.Y);
                            _anchor = new Vector3(_spot.Water.X, _spot.Surface, _spot.Water.Y);
                            _count = 0;
                            Phase(0);
                        }
                        else
                        {
                            Phase(4);
                            Voice(VoiceMood.Happy);
                            Idle(pc, IdleAct.TailFlick, 1.6f);
                        }
                    }
                    break;
                default:   // đặt lá xuống, vẫy đuôi
                    pc.HabitHold();
                    if (_phaseT > 0.4f && _lotusHeld) DropLotus();
                    if (_phaseT > 2.2f) Done(pc);
                    break;
            }
        }

        /// <summary>Bé bắt sâu: chạy tới luống có sâu → khom rình lắc mông → vồ chân trúng sâu (sâu bẹp, lá bay) → ngồi vẫy đuôi.</summary>
        private void CatchBug(PetController pc, SpeciesAvatar sa, Vector3 pos, float dt)
        {
            FarmView fv = Farm?.Invoke();
            Vector3? at = fv != null && _plot >= 0 ? fv.PestAt(_plot) : null;
            if (_phase < 3 && !at.HasValue)   // bạn nhặt sâu trước: bé ngó quanh rồi thôi
            {
                Phase(3);
                sa?.SetProwl(0f);
                Idle(pc, IdleAct.ScanAround, 1.4f);
                return;
            }
            Vector3 bug = at ?? _goal;
            Vector3 stand = bug + new Vector3(0f, 0f, 0.55f);
            switch (_phase)
            {
                case 0:   // chạy tới
                    pc.HabitMove(stand, true);
                    if (pc.GroundDistance(stand) < 0.3f || _phaseT > 10f)
                    {
                        Phase(1);
                        pc.HabitHold(bug);
                        pc.Stalk(bug);
                    }
                    break;
                case 1:   // khom rình
                    pc.HabitHold(bug);
                    sa?.SetProwl(0.8f);
                    if (_phaseT > PetEmotes.Seconds(PetEmote.ButtWiggle))
                    {
                        Phase(2);
                        sa?.SetProwl(0f);
                        pc.PawBat(bug);
                    }
                    break;
                case 2:   // vồ trúng
                    pc.HabitHold(bug);
                    if (_phaseT > PetEmotes.Seconds(PetEmote.PawBat) * PetEmotes.PawBatContact && !_impactDone)
                    {
                        _impactDone = true;
                        if (!_dodged && Random.value < 0.4f)   // vồ hụt: sâu búng mình sang chỗ khác trên luống, bé rình lại
                        {
                            _dodged = true;
                            fv.PestDodge(_plot);
                            Sfx.PlayVaried(SoundId.Swish, 0.3f);
                            break;
                        }
                        fv.PestCaughtFx(_plot);
                        if (_farmSvc.CatchPest(_plot) == FarmResult.Ok) _bus?.Publish(new PetDeed(DeedKind.CatchBug));
                        fv.RefreshNow();
                        _g.Burst(new Vector3(pos.x, pos.y + 0.5f, pos.z), new Color(2.2f, 1.9f, 1.1f), 6, 1.2f, 0.05f, 0.35f, null, 0f, 2f);
                        Voice(VoiceMood.Happy);
                    }
                    if (_phaseT > 0.9f)
                    {
                        _impactDone = false;
                        int more = _farmSvc.HasPest(_plot) ? _plot : _farmSvc.PestPlot;   // còn sâu (vồ hụt / luống khác): rình tiếp
                        if (more >= 0 && fv.PestAt(more).HasValue && _t < _plan.Seconds - 8f)
                        {
                            if (more != _plot) _dodged = false;
                            _plot = more;
                            Phase(0);
                            break;
                        }
                        Phase(3);
                        Idle(pc, IdleAct.TailFlick, 1.6f);
                    }
                    break;
                default:
                    pc.HabitHold();
                    if (_phaseT > 2.2f) Done(pc);
                    break;
            }
        }

        /// <summary>
        /// Bé đi vệ sinh: ngửi đất, đi vòng tỏ ý muốn đi (bạn chạm góc cát thì bé ra góc cát; bé quen rồi thì tự ra) → tới chỗ → đào 1 cái hố, ngồi khom →
        /// mèo / hổ / cáo quay lại cào cát lấp (ra cỏ thì cào vài cái cho có) → ghi lại (bãi trên cỏ chờ bạn dọn).
        /// </summary>
        private void Toilet(PetController pc, SpeciesAvatar sa, Vector3 pos, float dt)
        {
            if (_toilet == null) { Done(pc); return; }
            Vector3 sand = new Vector3(GardenSpots.LitterBox.X, 0f, GardenSpots.LitterBox.Y);
            bool covers = ToiletService.Covers(SpeciesCatalog.Of(_pets.Current.Dna).Id);   // mèo / hổ / cáo: đào hố trước, xong thì lấp lại
            switch (_phase)
            {
                case 0:   // tỏ ý muốn đi: ngửi đất, đi vòng nhỏ
                    if (_phaseT < dt * 1.5f) Idle(pc, IdleAct.Sniff, 2f);
                    if (_phaseT > 2.2f) pc.HabitMove(_goal + new Vector3(Mathf.Cos(_t * 1.6f), 0f, Mathf.Sin(_t * 1.6f)) * 0.5f, false, 0.6f);
                    else pc.HabitHold();
                    if (Rate(ref _acc, 0.25f, dt) > 0) Voice(VoiceMood.Ask);
                    float wait = _toilet.Learned >= 1f ? 1.5f : 8f;   // quen rồi thì đi luôn; chưa quen thì chờ bạn chỉ góc cát
                    if (_toilet.Guided || _phaseT > wait)
                    {
                        _toSand = _toilet.ChooseSand(Random.value);
                        Phase(1);
                        if (_toSand)
                        {
                            SandView bed = Sand?.Invoke();   // ra đúng chỗ ụ cát sẽ mọc lên lần này
                            AimHole(bed != null ? bed.World(PawAI.Garden.Scenery.SandBed.LumpSpot(Mathf.Min(_toilet.Data?.Dirt ?? 0, PawAI.Garden.Scenery.SandBed.MaxLumps - 1))) : sand);
                            if (!covers) _goal = Flat(_hole);
                        }
                        else _goal = AwayFromHome(pos);
                    }
                    break;
                case 1:   // tới chỗ
                    pc.HabitMove(_goal, _toSand, 0.9f);
                    if (pc.GroundDistance(_goal) < 0.2f || _phaseT > 14f)
                    {
                        if (_toSand && covers)
                        {
                            Phase(5);   // cào sẵn 1 cái hố
                            StartStrokes();
                            break;
                        }
                        Phase(2);
                        pc.HabitHold();
                        Idle(pc, IdleAct.Sit, 3f);
                    }
                    break;
                case 5:   // đào hố trước khi ngồi (góc cát)
                    if (!Strokes(pc, pos, dt, 4, false, 0f)) break;
                    Phase(6);
                    break;
                case 6:   // bước lên hố, quay lưng ngồi
                    pc.HabitMove(new Vector3(_hole.x, 0f, _hole.z + 0.06f), false, 0.7f);
                    if (pc.GroundDistance(_hole) > 0.14f && _phaseT < 1.5f) break;
                    Phase(2);
                    pc.HabitHold();
                    Idle(pc, IdleAct.Sit, 3f);
                    break;
                case 2:   // ngồi khom
                    pc.HabitHold();
                    sa?.SetProwl(0.5f);
                    if (_phaseT > 2.8f)
                    {
                        sa?.SetProwl(0f);
                        Phase(_toSand && covers ? 7 : 3);
                        if (covers && !_toSand)
                        {
                            pc.HabitHold(pos - Flat(pc.transform.forward));   // trên cỏ: quay lưng lại, cào vài cái cho có
                            Idle(pc, IdleAct.Dig, 1.2f);
                        }
                    }
                    break;
                case 7:   // bước lùi ra sau hố, quay lại nhìn
                    pc.HabitMove(_goal, false, 0.7f);
                    if (pc.GroundDistance(_goal) > 0.14f && _phaseT < 1.6f) break;
                    Phase(3);
                    StartStrokes();
                    break;
                case 3:   // cào cát lấp
                    if (_toSand && covers)
                    {
                        if (!Strokes(pc, pos, dt, CoverStrokes + 2, true, 0.035f)) break;
                    }
                    else
                    {
                        pc.HabitHold();
                        if (covers && Rate(ref _acc, 2.2f, dt) > 0)
                        {
                            Sfx.PlayVaried(SoundId.Rake, 0.2f);
                            var c = new Color(0.45f, 0.62f, 0.3f, 0.9f);
                            for (int i = 0; i < 4; i++)
                                _g.Emit(new Glow
                                {
                                    Pos = pos - Flat(pc.transform.forward) * 0.25f + Vector3.up * 0.05f,
                                    Vel = -Flat(pc.transform.forward) * Random.Range(0.4f, 0.9f) + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.8f, 1.4f), Random.Range(-0.3f, 0.3f)),
                                    Color = c, EndColor = c, Size = 0.03f, EndSize = 0.02f, Life = 0.5f, Gravity = 7f, Drag = 0.2f,
                                    Shape = GlowShape.Dot, Facing = GlowFacing.Camera, Opacity = 0.7f,
                                });
                        }
                        if (_phaseT <= (covers ? 1.2f : 0.2f)) break;
                    }
                    ToiletMess m = _toilet.Went(_toSand, new System.Numerics.Vector2(pos.x, pos.z));
                    if (m != null) MessMade?.Invoke(m);
                    Phase(4);
                    Voice(_toSand ? VoiceMood.Content : VoiceMood.Talk);
                    break;
                default:   // nhẹ người, chạy đi
                    pc.HabitMove(pos + Flat(pc.transform.forward) * 1.2f, true, 1.1f);
                    if (_phaseT > 1.4f) Done(pc);
                    break;
            }
        }

        /// <summary>Chỗ bé đi bậy trên cỏ: cách xa chỗ ăn, chỗ ngủ, vườn rau, ao (mèo không bậy chỗ mình ăn ngủ).</summary>
        private Vector3 AwayFromHome(Vector3 pos)
        {
            Vector3 best = PointNear(pos, 1.5f, 3f);
            float bestScore = -1f;
            for (int k = 0; k < 6; k++)
            {
                Vector3 c = PointNear(pos, 1.5f, 3.2f);
                float score = float.MaxValue;
                foreach (GardenZone z in _layout.Zones)
                {
                    if (z.Type == ZoneType.Litter || z.Type == ZoneType.Adventure) continue;
                    float d = Vector2.Distance(new Vector2(c.x, c.z), new Vector2(z.Center.X, z.Center.Y)) - z.Radius;
                    score = Mathf.Min(score, d);
                }
                if (score > bestScore) { bestScore = score; best = c; }
            }
            return best;
        }

        /// <summary>Lá sen bé ngậm (dựng 1 lần): lá tròn xanh hơi khum, gân toả ra, lớp nước trong lòng lá khi đã múc.</summary>
        private void EnsureLotus()
        {
            if (_lotus != null) return;
            _lotus = new GameObject("LotusLeaf").transform;
            _lotus.SetParent(transform, false);
            SceneryUnity.Spawn(TrinketGen.HeldLeaf(0.16f), _lotus, "Leaf");   // 23/12: lá sen thật như lá trên hồ (lõm lòng, mép gợn) thay 2 đĩa xanh
            GameObject water = SceneryUnity.Spawn(TrinketGen.LeafWater(0.1f), _lotus, "Water", UnityEngine.Rendering.ShadowCastingMode.Off);
            water.GetComponent<MeshRenderer>().sharedMaterial = SceneryUnity.PuddleMat;
            _lotusWater = water.transform;
            _lotusWater.localPosition = new Vector3(0f, -0.008f, 0f);
            _lotus.gameObject.SetActive(false);
        }

        private void HoldLotus(bool held, bool full)
        {
            EnsureLotus();
            _lotusHeld = held;
            _lotusDrop = -1f;
            _lotus.gameObject.SetActive(held);
            _lotusWater.gameObject.SetActive(full);
            _lotus.localScale = Vector3.one;
        }

        /// <summary>Bé nhả lá: lá rơi xuống đất, nằm một chút rồi biến mất.</summary>
        private void DropLotus()
        {
            if (_lotus == null || !_lotusHeld) return;
            _lotusHeld = false;
            _lotusTilt = 0f;
            _lotusDrop = 0f;
            _lotusVel = new Vector3(Random.Range(-0.3f, 0.3f), 0.6f, Random.Range(-0.3f, 0.3f));
            _lotusWater.gameObject.SetActive(false);
        }

        private void TickLotus(PetController pc, float dt)
        {
            if (_lotus == null || !_lotus.gameObject.activeSelf) return;
            if (_lotusHeld && pc != null)
            {
                Transform t = pc.transform;
                Vector3 mouth = pc.MouthPosition;
                float bob = Mathf.Sin(Time.time * 9f) * 0.008f;   // lá nước sóng sánh theo bước chân
                _lotus.position = mouth + t.forward * 0.12f + Vector3.up * (bob - 0.03f);
                _lotus.rotation = t.rotation * Quaternion.Euler(-8f + 55f * _lotusTilt, 0f, 6f * Mathf.Sin(Time.time * 4.5f));
                if (_lotusWater.gameObject.activeSelf && _lotusTilt > 0.5f && Rate(ref _acc, 14f, dt) > 0)
                    _g.Emit(new Glow
                    {
                        Pos = _lotus.position + t.forward * 0.13f, Vel = t.forward * 0.4f + Vector3.down * 0.3f, Color = new Color(0.82f, 0.93f, 1f, 0.8f),
                        EndColor = new Color(0.82f, 0.93f, 1f, 0.3f), Size = 0.03f, EndSize = 0.015f, Life = 0.5f, Gravity = 9f, Drag = 0.2f,
                        Shape = GlowShape.Dot, Facing = GlowFacing.Camera, Opacity = 0.55f,
                    });
                return;
            }
            if (_lotusDrop < 0f) return;
            _lotusDrop += dt;
            Vector3 p = _lotus.position;
            if (p.y > 0.02f)
            {
                _lotusVel.y -= 9f * dt;
                p += _lotusVel * dt;
                p.y = Mathf.Max(0.02f, p.y);
                _lotus.position = p;
                _lotus.rotation = Quaternion.Slerp(_lotus.rotation, Quaternion.Euler(0f, _lotus.eulerAngles.y, 0f), dt * 6f);
            }
            if (_lotusDrop > 2.5f) _lotus.localScale = Vector3.one * Mathf.Max(0f, 1f - (_lotusDrop - 2.5f) * 2f);
            if (_lotusDrop > 3f)
            {
                _lotus.gameObject.SetActive(false);
                _lotusDrop = -1f;
            }
        }

        /// <summary>Bạn chạm vào bụi bé đang trốn: bé bị tìm thấy (trốn tìm với bạn).</summary>
        private void OnBushTapped(int i)
        {
            if (_plan == null || _plan.Kind != HabitKind.HideBush || i != _bush || _found) return;
            if (_phase == 2 || _phase == 1) _found = true;
        }

        /// <summary>
        /// Trốn bụi (Dat 16/12): rón rén tới trước bụi, khom người lách vào giữa bụi (lá xô, bật lá, sột soạt), nằm im trốn — thỉnh thoảng bụi khẽ rung
        /// vì bé cựa quậy, có lúc ló đầu ngó ra. Bạn chạm vào bụi: bé nhảy vọt ra kêu vui (bị tìm thấy). Không ai tìm thì lát sau bé tự chui ra.
        /// </summary>
        private void HideBush(PetController pc, SpeciesAvatar sa, Vector3 pos, float dt)
        {
            GardenBushes bushes = _boundBushes;
            if (bushes == null || _bush < 0) { Done(pc); return; }
            var spot = bushes.Spots[_bush];
            Vector3 center = new Vector3(_anchor.x, 0f, _anchor.z);
            switch (_phase)
            {
                case 0:   // tới trước bụi (ngó quanh xem bạn có nhìn không)
                    pc.HabitMove(_goal, true);
                    if (pc.GroundDistance(_goal) < 0.3f || _phaseT > 8f)
                    {
                        Phase(1);
                        pc.HabitHold(center);
                        Idle(pc, IdleAct.ScanAround, 1.1f);
                    }
                    break;
                case 1:   // khom người lách vào giữa bụi
                    if (_phaseT < 1.1f) { pc.HabitHold(center); break; }
                    sa?.SetProwl(0.95f);
                    pc.HabitMove(center + Flat(_goal - center).normalized * 0.12f, false, 0.55f);
                    if (pc.GroundDistance(center) < spot.Radius * 0.35f || _phaseT > 5f)
                    {
                        Phase(2);
                        _count = 0;
                        pc.HabitHold(_goal);
                    }
                    break;
                case 2:   // nằm im trốn; bụi khẽ rung; bị tìm thấy thì nhảy ra
                    pc.HabitHold(_goal);
                    sa?.SetProwl(1f);
                    if (Rate(ref _acc, 0.35f, dt) > 0) bushes.Rustle(_bush, 0.35f, Random.value < 0.4f ? 1 : 0, Random.value < 0.6f);   // cựa quậy
                    if (_found || _t > _plan.Seconds - 3.2f)
                    {
                        Phase(3);
                        sa?.SetProwl(0f);
                        bushes.Rustle(_bush, 1f, 5);
                        pc.HabitMove(_goal + Flat(_goal - center).normalized * 0.6f, true, 1.3f);
                        pc.Avatar.PlayHop();
                        Voice(_found ? VoiceMood.Happy : VoiceMood.Content);
                        if (_found)
                        {
                            _g.Burst(new Vector3(pos.x, pos.y + 0.5f, pos.z), new Color(2.2f, 1.9f, 1.1f), 8, 1.4f, 0.05f, 0.4f, null, 0f, 2f);   // lấp lánh vui
                            _bus?.Publish(new PetDeed(DeedKind.FoundInBush));
                        }
                        else _bus?.Publish(new PetDeed(DeedKind.HideBush));
                    }
                    break;
                default:   // nhảy ra, vẫy đuôi
                    if (_phaseT > 0.9f) pc.HabitHold();
                    if (_phaseT > 1f && _phaseT < 1f + dt * 1.5f) Idle(pc, _found ? IdleAct.TailFlick : IdleAct.Groom, 1.6f);
                    if (_phaseT > 2.4f) Done(pc);
                    break;
            }
        }

        /// <summary>
        /// Chui bụi cọ người cho khô (Dat 17/12: "bé tự lắc người như hiện tại, sau đó chui vào 1 bụi cây sạch nào đó để lau người trong đó,
        /// thỉnh thoảng thôi"): lông còn ướt nhỏ giọt, lon ton tới trước bụi, lách vào giữa bụi rồi cọ qua cọ lại — cả bụi lắc mạnh, lá bật ra,
        /// nước văng ra khỏi bụi; lông khô dần. Chui ra lông xù bông, lắc mình 1 cái cho mượt, kêu khoan khoái.
        /// </summary>
        private void BushDry(PetController pc, SpeciesAvatar sa, Vector3 pos, float dt)
        {
            GardenBushes bushes = _boundBushes;
            if (bushes == null || _bush < 0) { Done(pc); return; }
            var spot = bushes.Spots[_bush];
            Vector3 center = new Vector3(_anchor.x, 0f, _anchor.z);
            switch (_phase)
            {
                case 0:   // lon ton tới trước bụi
                    pc.HabitMove(_goal, false);
                    if (pc.GroundDistance(_goal) < 0.3f || _phaseT > 9f)
                    {
                        Phase(1);
                        pc.HabitHold(center);
                    }
                    break;
                case 1:   // cúi đầu lách vào giữa bụi
                    if (_phaseT < 0.4f) { pc.HabitHold(center); break; }
                    sa?.SetProwl(0.7f);
                    pc.HabitMove(center + Flat(_goal - center).normalized * 0.1f, false, 0.6f);
                    if (pc.GroundDistance(center) < spot.Radius * 0.4f || _phaseT > 5f)
                    {
                        Phase(2);
                        _count = 0;
                        pc.HabitHold(_goal);
                        bushes.Rustle(_bush, 1f, 4);
                    }
                    break;
                case 2:   // cọ qua cọ lại trong bụi: bụi lắc mạnh, lá bật ra, nước văng ra ngoài
                {
                    sa?.SetProwl(0.35f + 0.25f * Mathf.Sin(_phaseT * 9f));
                    float side = Mathf.Sin(_phaseT * 5.5f) * spot.Radius * 0.18f;
                    Vector3 across = Vector3.Cross(Vector3.up, Flat(_goal - center).normalized);
                    pc.HabitMove(center + across * side, false, 0.7f);
                    if (Rate(ref _acc, 4.5f, dt) > 0)
                    {
                        bushes.Rustle(_bush, Random.Range(0.75f, 1f), Random.value < 0.35f ? 1 : 0, Random.value < 0.45f);
                        BushDrops(spot.Pos, spot.Radius);
                    }
                    pc.Bath?.RubDry(dt * 0.3f);
                    if (_phaseT > 3.4f)
                    {
                        Phase(3);
                        sa?.SetProwl(0f);
                        bushes.Rustle(_bush, 1f, 5);
                        pc.Bath?.RubDry(1f);   // chui ra: khô hẳn
                        pc.HabitMove(_goal + Flat(_goal - center).normalized * 0.7f, true, 1.2f);
                        pc.Avatar.PlayHop();
                        Fluff(pos + Vector3.up * 0.45f);
                    }
                    break;
                }
                default:   // chui ra lông xù bông, lắc mình cho mượt rồi đi
                    if (_phaseT > 0.9f) pc.HabitHold();
                    if (_phaseT > 1f && _phaseT < 1f + dt * 1.5f)
                    {
                        pc.Avatar.PlayEmote(PetEmote.ShakeOff);
                        Voice(VoiceMood.Content);
                    }
                    if (_phaseT > 2.6f) Done(pc);
                    break;
            }
        }

        /// <summary>Nước văng ra từ bụi đang lắc (bé cọ lông ướt trong đó).</summary>
        private void BushDrops(System.Numerics.Vector3 c, float r)
        {
            for (int i = 0; i < 3; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                _g.Emit(new Glow
                {
                    Pos = new Vector3(c.X, c.Y + r * Random.Range(0.3f, 0.8f), c.Z) + dir * r * 0.7f,
                    Vel = dir * Random.Range(0.8f, 1.6f) + Vector3.up * Random.Range(0.6f, 1.4f),
                    Color = new Color(0.8f, 0.9f, 1f, 0.7f), EndColor = new Color(0.8f, 0.9f, 1f, 0.3f),
                    Size = Random.Range(0.02f, 0.035f), EndSize = 0.012f, Life = Random.Range(0.4f, 0.6f), Gravity = 9f, Drag = 0.5f,
                    Shape = GlowShape.Dot, Facing = GlowFacing.Camera, Opacity = 0.4f,
                });
            }
        }

        /// <summary>Lông vừa khô xù bông: vài cụm bông mịn tỏa ra quanh bé rồi tan.</summary>
        private void Fluff(Vector3 at)
        {
            for (int i = 0; i < 10; i++)
            {
                Vector3 d = Random.insideUnitSphere;
                d.y = Mathf.Abs(d.y) * 0.6f;
                _g.Emit(new Glow
                {
                    Pos = at + d * 0.25f, Vel = d * Random.Range(0.3f, 0.7f) + Vector3.up * 0.25f,
                    Color = new Color(1f, 0.98f, 0.94f, 0.55f), EndColor = new Color(1f, 0.98f, 0.94f, 0f),
                    Size = Random.Range(0.06f, 0.1f), EndSize = 0.14f, Life = Random.Range(0.6f, 0.9f), Gravity = -0.2f, Drag = 2f,
                    Shape = GlowShape.Smoke, Facing = GlowFacing.Camera, Opacity = 0.35f,
                });
            }
        }

        /// <summary>Nước bắn: giọt văng lên rơi xuống + vòng bọt trên mặt nước + gợn vòng ở shader nước + tiếng tõm.</summary>
        private void Splash(Vector3 water, Vector3 away)
        {
            Vector3 surf = water + Vector3.up * 0.01f;
            away = away.sqrMagnitude > 1e-4f ? away.normalized : Vector3.forward;
            WaterSplash?.Invoke(surf, 1f);
            _g.Ring(surf, new Color(0.85f, 0.95f, 1f, 0.55f), 0.04f, 0.32f, 0.7f, true);
            int n = _spot != null && _spot.Stream ? 9 : 11;
            for (int i = 0; i < n; i++)
            {
                Vector2 d = Random.insideUnitCircle;
                Vector3 v = new Vector3(d.x, 0f, d.y) * Random.Range(0.25f, 0.7f) + away * Random.Range(0.3f, 0.9f) + Vector3.up * Random.Range(1.2f, 2.1f);
                _g.Emit(new Glow
                {
                    Pos = surf + new Vector3(d.x, 0f, d.y) * 0.05f, Vel = v, Color = new Color(0.82f, 0.93f, 1f, 0.75f), EndColor = new Color(0.82f, 0.93f, 1f, 0.3f),
                    Size = Random.Range(0.022f, 0.038f), EndSize = 0.014f, Life = Random.Range(0.45f, 0.7f), Gravity = 9f, Drag = 0.3f,
                    Shape = GlowShape.Dot, Facing = GlowFacing.Camera, Opacity = 0.5f,
                });
            }
            Sfx.Play(SoundId.SplashSmall, 0.4f);
        }

        private int _wadeHits;
        private float _stepAcc;

        private static Vector3 Ground(System.Numerics.Vector2 p) => new Vector3(p.X, 0f, p.Y);

        /// <summary>Mặt nước suối ngay dưới chân bé (false = chân đang trên cạn).</summary>
        private static bool StreamSurface(Vector3 pos, out Vector3 at)
        {
            at = pos;
            GardenTerrain t = GardenGround.Terrain;
            if (t == null || !t.InStream(new System.Numerics.Vector2(pos.x, pos.z), out float surface)) return false;
            at = new Vector3(pos.x, surface + 0.01f, pos.z);
            return true;
        }

        /// <summary>Chỗ trước mặt bé giữa dòng (xuôi theo hướng vừa lội) để rình / vồ nước.</summary>
        private Vector3 WadeAhead()
        {
            System.Numerics.Vector2 d = _spot.WadeTo - _spot.WadeIn;
            if (d.LengthSquared() > 1e-4f) d = System.Numerics.Vector2.Normalize(d);
            System.Numerics.Vector2 p = _spot.WadeTo + d * 0.4f;
            GardenTerrain t = GardenGround.Terrain;
            float y = t != null && t.InStream(p, out float surface) ? surface : _spot.Surface;
            if (t != null && !t.InStream(p, out _)) p = _spot.WadeTo;
            return new Vector3(p.X, y, p.Y);
        }

        /// <summary>Lội nước: mỗi bước chân dưới suối nước gợn vòng + lách tách nhỏ.</summary>
        private void FootSplash(Vector3 pos, float dt, float every)
        {
            _stepAcc += dt;
            if (_stepAcc < every) return;
            _stepAcc = 0f;
            if (!StreamSurface(pos, out Vector3 at)) return;
            WaterSplash?.Invoke(at + new Vector3(Random.Range(-0.06f, 0.06f), 0f, Random.Range(-0.06f, 0.06f)), 0.45f);
            for (int i = 0; i < 3; i++)
            {
                Vector2 r = Random.insideUnitCircle * 0.5f;
                _g.Emit(new Glow
                {
                    Pos = at, Vel = new Vector3(r.x, Random.Range(0.6f, 1.1f), r.y), Color = new Color(0.82f, 0.93f, 1f, 0.7f), EndColor = new Color(0.82f, 0.93f, 1f, 0.25f),
                    Size = Random.Range(0.016f, 0.026f), EndSize = 0.01f, Life = Random.Range(0.3f, 0.45f), Gravity = 9f, Drag = 0.3f,
                    Shape = GlowShape.Dot, Facing = GlowFacing.Camera, Opacity = 0.45f,
                });
            }
            Sfx.Play(SoundId.WaterDrop, 0.25f);
        }

        /// <summary>Lên bờ rũ mình: nước văng tỏa ra quanh thân.</summary>
        private void ShakeSpray(Vector3 pos)
        {
            Vector3 body = pos + Vector3.up * 0.22f;
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                var v = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(1.1f, 1.8f) + Vector3.up * Random.Range(0.4f, 1.1f);
                _g.Emit(new Glow
                {
                    Pos = body + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.1f, Vel = v, Color = new Color(0.82f, 0.93f, 1f, 0.7f), EndColor = new Color(0.82f, 0.93f, 1f, 0.2f),
                    Size = Random.Range(0.018f, 0.03f), EndSize = 0.01f, Life = Random.Range(0.35f, 0.55f), Gravity = 9f, Drag = 0.4f,
                    Shape = GlowShape.Dot, Facing = GlowFacing.Camera, Opacity = 0.45f,
                });
            }
            Sfx.Play(SoundId.SplashSmall, 0.22f, 1.25f);
        }

        // ================================================================== khoe kỹ năng

        private void SkillShow(PetController pc, SpeciesAvatar sa, Vector3 pos, float dt)
        {
            HabitPlan p = _plan;
            Pal pal = PalOf(p.Element);
            if (_dummy != null && !_atSpot)   // khoe vào hình nộm: lùi ra chỗ đứng khoe trước
            {
                pc.HabitMove(_anchor, true);
                if (pc.GroundDistance(_anchor) >= 0.25f && _phaseT < 3f) return;
                _atSpot = true;
                Phase(0);
            }
            Vector3 face = p.Upward ? pos + Flat(pc.transform.forward) * 3f : _goal;
            pc.HabitHold(face);
            switch (_phase)
            {
                case 0:   // nói tên chiêu, quay về mục tiêu
                    if (_phaseT > 0.8f)
                    {
                        float hold = Mathf.Max(0f, (p.Hits - 1) * 0.12f);
                        if (sa != null) sa.PlayAttack(p.Motion, p.Windup, hold);
                        else pc.Avatar.PlayCry();
                        Sfx.Play(SoundId.WhooshSpecial, 0.3f);
                        Phase(1);
                    }
                    break;
                case 1:   // lấy đà: tụ sáng ở miệng / móng
                {
                    Vector3 at = KindOf(p.Look) == FxKind.Slash || KindOf(p.Look) == FxKind.Impact ? pos + Flat(pc.transform.forward) * 0.35f + Vector3.up * 0.25f : pc.MouthPosition;
                    if (Rate(ref _acc, 40f, dt) > 0)
                    {
                        Vector3 dir = GlowFx.RandomDirection();
                        _g.Emit(new Glow { Pos = at + dir * 0.4f, Vel = dir * -1.8f, Color = GlowFx.Hdr(pal.Main, 0.8f), EndColor = pal.Core, Size = 0.05f, EndSize = 0.1f, Life = 0.22f, FadeIn = 0.3f });
                    }
                    if (_phaseT >= p.Windup)
                    {
                        Impact(pc, p, pal, pos);
                        Phase(2);
                    }
                    break;
                }
                case 2:   // giữ dáng (luồng phun / đòn nhiều nhát) rồi mừng
                    Sustain(pc, p, pal, pos, dt);
                    if (_phaseT > 1.1f && _count == 0)
                    {
                        _count = 1;
                        pc.Cheer(2);
                        Voice(VoiceMood.Happy);
                        if (_pets != null && _time != null) MemoryLog.Record(_pets, _bus, _time.UtcNow, MemoryKind.FirstSkillShow, 0, p.SkillName, true);
                    }
                    if (_phaseT > 2.6f) Done(pc);
                    break;
            }
        }

        /// <summary>Lúc chiêu bung ra: hiệu ứng theo kiểu chiêu (màu theo hệ), mục tiêu (chiếc lá) phản ứng theo hệ / kiểu choáng.</summary>
        private void Impact(PetController pc, HabitPlan p, Pal pal, Vector3 pos)
        {
            Vector3 fwd = Flat(pc.transform.forward);
            Vector3 target = _dummy != null ? _dummy.Belly : p.Upward ? pc.MouthPosition + (fwd * 1.2f + Vector3.up * 1.6f) : _goal + Vector3.up * 0.15f;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            switch (KindOf(p.Look))
            {
                case FxKind.Slash:   // 3 vệt móng chéo
                    for (int k = -1; k <= 1; k++)
                    {
                        Vector3 o = right * (0.1f * k);
                        _g.Beam(target + Vector3.up * 0.35f - right * 0.3f + o, target - Vector3.up * 0.2f + right * 0.3f + o, pal.Main, 0.09f, 0.3f);
                        _g.Beam(target + Vector3.up * 0.35f - right * 0.3f + o, target - Vector3.up * 0.2f + right * 0.3f + o, pal.Core, 0.03f, 0.25f);
                    }
                    _g.Burst(target, pal.Core, 10, 3f, 0.05f, 0.35f, pal.Edge, 3f, 1.5f, true);
                    break;
                case FxKind.Bite:   // 2 hàm răng khép / vòng siết
                    _g.Beam(target + Vector3.up * 0.2f - right * 0.2f, target + Vector3.up * 0.08f + right * 0.2f, pal.Core, 0.07f, 0.2f);
                    _g.Beam(target - Vector3.up * 0.16f - right * 0.2f, target - Vector3.up * 0.05f + right * 0.2f, pal.Core, 0.07f, 0.2f);
                    _g.Ring(target, pal.Main, 0.6f, 0.2f, 0.4f, true);
                    _g.Burst(target, pal.Main, 9, 2.2f, 0.07f, 0.45f, pal.Edge, 4f, 2f, false, GlowShape.Dot, pal.Body * 0.6f);
                    break;
                case FxKind.Impact:   // nổ + sóng đất + bụi
                    _g.Flash(target, pal.Core, 0.7f, 0.12f);
                    _g.Ring(new Vector3(target.x, 0.04f, target.z), GlowFx.Hdr(pal.Main, 0.8f), 0.2f, 1.8f, 0.45f, true);
                    _g.Burst(target, pal.Main, 14, 2.8f, 0.18f, 0.5f, GlowFx.Hdr(pal.Edge, 0.5f), -1f, 3f, false, GlowShape.Dot, pal.Body);
                    break;
                case FxKind.Projectile:   // cầu năng lượng bay lên trời nổ bung
                case FxKind.Area:
                {
                    Vector3 sky = p.Upward ? pc.MouthPosition + fwd * 1f + Vector3.up * 2.4f : target;
                    for (int i = 0; i < 14; i++)
                    {
                        float a = i / 14f;
                        _g.Emit(new Glow
                        {
                            Pos = Vector3.Lerp(pc.MouthPosition, sky, a * 0.15f), Vel = (sky - pc.MouthPosition) * Random.Range(1.4f, 1.9f), Color = pal.Main, EndColor = pal.Core,
                            Size = 0.16f, EndSize = 0.06f, Life = 0.5f, Opacity = pal.Body * 0.6f,
                        });
                    }
                    _g.Flash(sky, pal.Core, KindOf(p.Look) == FxKind.Area ? 1.6f : 0.9f, 0.25f);
                    _g.Ring(sky, pal.Main, 0.3f, KindOf(p.Look) == FxKind.Area ? 2.6f : 1.4f, 0.45f);
                    _g.Burst(sky, pal.Core, 18, 3.5f, 0.06f, 0.6f, pal.Edge, 2f, 1.5f, true);
                    if (KindOf(p.Look) == FxKind.Area) _g.Ring(new Vector3(pos.x, 0.04f, pos.z), GlowFx.Hdr(pal.Main, 0.7f), 0.4f, 2.4f, 0.6f, true);
                    break;
                }
                case FxKind.Beam:   // luồng sáng từ mắt / miệng tới mục tiêu
                    _g.Beam(pc.MouthPosition + Vector3.up * 0.08f, target, pal.Main, 0.18f, 0.35f, 0.04f);
                    _g.Beam(pc.MouthPosition + Vector3.up * 0.08f, target, pal.Core, 0.06f, 0.3f);
                    _g.Twinkle(target, pal.Core, 0.9f, 0.4f);
                    break;
                case FxKind.Wave:   // sóng âm / gió cánh / lông vũ
                    for (int i = 0; i < 3; i++) _g.Ring(pc.MouthPosition + fwd * (0.2f + 0.3f * i), GlowFx.Hdr(pal.Main, 0.9f - 0.2f * i), 0.2f, 1.2f + 0.4f * i, 0.4f + 0.1f * i);
                    for (int k = 0; k < 6; k++)
                        _g.Emit(new Glow
                        {
                            Pos = pc.MouthPosition, Vel = (fwd * 2.4f + right * Random.Range(-1.2f, 1.2f) + Vector3.up * Random.Range(0.2f, 1.2f)), Color = pal.Main, EndColor = pal.Core,
                            Size = 0.1f, EndSize = 0.06f, Life = 0.6f, Stretch = 3f, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity, Drag = 1f,
                        });
                    break;
                default:   // luồng phun: Sustain vẽ suốt lúc giữ
                    break;
            }
            if (_leaf != null) HitLeaf(p, pal);
            if (_dummy != null) HitDummy(p, pal, fwd);
            Sfx.PlayVaried(p.Element == BattleElement.Fire ? SoundId.FireRoar : p.Element == BattleElement.Water ? SoundId.WaterHit : p.Element == BattleElement.Light ? SoundId.LightHit
                           : p.Element == BattleElement.Steel ? SoundId.Anvil : SoundId.DarkWhoosh, 0.35f, 0.08f);
        }

        /// <summary>Đang giữ dáng: luồng phun liên tục (hơi thở), hạt bay quanh.</summary>
        private void Sustain(PetController pc, HabitPlan p, Pal pal, Vector3 pos, float dt)
        {
            if (_dummy != null) MoreHits(p, pal, Flat(pc.transform.forward));
            if (KindOf(p.Look) != FxKind.Stream || _phaseT > 0.9f) return;
            Vector3 fwd = Flat(pc.transform.forward);
            Vector3 dir = (p.Upward ? fwd * 0.7f + Vector3.up * 0.7f : fwd).normalized;
            for (int n = Rate(ref _acc, 90f, dt); n > 0; n--)
                _g.Emit(new Glow
                {
                    Pos = pc.MouthPosition, Vel = dir * Random.Range(3f, 4.2f) + GlowFx.RandomDirection() * 0.4f, Color = pal.Main, EndColor = GlowFx.Hdr(pal.Edge, 0.5f),
                    Size = Random.Range(0.1f, 0.18f), EndSize = 0.35f, Life = 0.55f, Drag = 1.2f, Opacity = pal.Body,
                });
        }

        /// <summary>Chiếc lá / viên sỏi dính chiêu: cháy sém, ướt, lóe sáng, ánh kim, khói tím; hóa đá / đóng băng thì đổi màu hẳn.</summary>
        private void HitLeaf(HabitPlan p, Pal pal)
        {
            Prop l = _leaf;
            Color c = l.BaseColor;
            if (p.Stuns && p.StunAs == StunLook.Petrify) c = new Color(0.6f, 0.58f, 0.56f);
            else if (p.Stuns && p.StunAs == StunLook.Freeze) c = new Color(0.72f, 0.9f, 1f);
            else if (p.Element == BattleElement.Fire) c = new Color(0.25f, 0.16f, 0.1f);
            else if (p.Element == BattleElement.Steel) c = new Color(0.75f, 0.78f, 0.82f);
            else if (p.Element == BattleElement.Shadow) c = new Color(0.35f, 0.25f, 0.45f);
            if (l.Body != null && l.Body.sharedMaterial != null) MatColor.Set(l.Body.sharedMaterial, c);   // mỗi vật có vật liệu riêng (Prim.Make)
            if (p.Stuns && p.StunAs == StunLook.Petrify) _g.Burst(l.Pos, new Color(0.66f, 0.63f, 0.6f), 10, 1.2f, 0.06f, 0.6f, null, 3f, 3f, false, GlowShape.Dot, 0.7f);
            if (!(p.Stuns && (p.StunAs == StunLook.Petrify || p.StunAs == StunLook.Freeze)) && KindOf(p.Look) != FxKind.Beam)   // bị đánh bay lên
            {
                l.Flying = true;
                l.Vel = new Vector3(Random.Range(-0.6f, 0.6f), 2.4f, Random.Range(-0.6f, 0.6f));
            }
            l.Life = 2.2f;
        }

        // ================================================================== vật mục tiêu

        /// <summary>Bướm cho mèo đuổi: cùng kiểu cánh vẽ với đàn bướm vườn (Dat 13/12 ẩn mẫu bướm khối cũ), to hơn chút cho dễ thấy.</summary>
        private Prop Butterfly(Vector3 at)
        {
            Transform root = ButterflyModel.Build(transform, "HabitButterfly", Random.Range(0, 4), 1.35f, out Transform wl, out Transform wr);
            Prop p;
            if (root != null)
            {
                root.position = at;
                p = new Prop { Root = root, WingL = wl, WingR = wr, Pos = at, Flying = true };
            }
            else   // không có shader cảnh vật (máy lạ): tạm hình khối
            {
                root = Prim.Group(transform, "HabitButterfly", at);
                Color wing = Color.HSVToRGB(Random.value, 0.45f, 1f);
                Prim.Make(PrimitiveType.Sphere, root, Vector3.zero, new Vector3(0.025f, 0.025f, 0.09f), Prim.Hex("#3A3A3A"));
                p = new Prop { Root = root, WingL = Prim.Group(root, "WingL"), WingR = Prim.Group(root, "WingR"), Pos = at, Flying = true };
                Prim.Make(PrimitiveType.Cube, p.WingL, new Vector3(-0.055f, 0f, 0f), new Vector3(0.1f, 0.004f, 0.085f), wing, smoothness: 0.4f);
                Prim.Make(PrimitiveType.Cube, p.WingR, new Vector3(0.055f, 0f, 0f), new Vector3(0.1f, 0.004f, 0.085f), wing, smoothness: 0.4f);
            }
            if (_fly != null) Destroy(_fly.Root.gameObject);
            return p;
        }

        private Prop Leaf(Vector3 at, Color color)
        {
            Transform root = Prim.Group(transform, "HabitLeaf", at);
            GameObject leaf = Prim.Make(PrimitiveType.Sphere, root, Vector3.zero, new Vector3(0.16f, 0.025f, 0.1f), color, smoothness: 0.3f);
            if (_leaf != null) Destroy(_leaf.Root.gameObject);
            return new Prop { Root = root, Body = leaf.GetComponent<Renderer>(), BaseColor = color, Pos = at };
        }

        private void TickProp(Prop p, float dt, bool butterfly)
        {
            if (p == null || p.Root == null) return;
            if (p.Life >= 0f)
            {
                p.Life -= dt;
                if (butterfly && !p.Flying) p.Pos += new Vector3(0.5f, 1.1f, 0.2f) * dt;   // bay đi mất
                if (p.Life <= 0f)
                {
                    Destroy(p.Root.gameObject);
                    if (p == _fly) _fly = null;
                    if (p == _leaf) _leaf = null;
                    return;
                }
            }
            if (!butterfly && p.Flying)   // lá bay / rơi
            {
                p.Vel += Vector3.down * (p.Vel.y > -0.4f ? 4f : 0f) * dt;
                p.Pos += p.Vel * dt + new Vector3(Mathf.Sin(_fxClock * 5f), 0f, Mathf.Cos(_fxClock * 4f)) * 0.3f * dt;
                if (p.Pos.y <= 0.05f && p.Vel.y < 0f)
                {
                    p.Pos.y = 0.05f;
                    p.Flying = false;
                }
                p.Root.rotation = Quaternion.Euler(Mathf.Sin(_fxClock * 6f) * 25f, _fxClock * 90f, Mathf.Cos(_fxClock * 5f) * 25f);
            }
            if (butterfly)
            {
                p.Flap += dt * 22f;
                float a = 22f + Mathf.Sin(p.Flap) * 48f;   // vỗ từ hơi chúc xuống tới gần khép dựng, như đàn bướm vườn
                p.WingL.localRotation = Quaternion.Euler(0f, 0f, -a);
                p.WingR.localRotation = Quaternion.Euler(0f, 0f, a);
                Vector3 v = p.Pos - p.Root.position;   // đầu bướm hướng theo đường bay
                v.y = 0f;
                if (v.sqrMagnitude > 1e-6f) p.Root.rotation = Quaternion.Slerp(p.Root.rotation, Quaternion.LookRotation(v), 1f - Mathf.Exp(-dt * 8f));
            }
            p.Root.position = p.Pos;
        }

        private void Smoke(Vector3 at)
        {
            for (int i = 0; i < 5; i++)
                _g.Emit(new Glow
                {
                    Pos = at + GlowFx.RandomDirection() * 0.05f, Vel = new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.4f, 0.8f), Random.Range(-0.2f, 0.2f)),
                    Color = new Color(0.75f, 0.72f, 0.7f), EndColor = new Color(0.6f, 0.6f, 0.6f), Size = 0.12f, EndSize = 0.4f, Life = 1.2f, Opacity = 0.35f, Drag = 0.6f,
                });
        }

        // ================================================================== điểm trong vườn

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private Vector3 Center() => _layout != null ? new Vector3((_layout.Min.X + _layout.Max.X) * 0.5f, 0f, (_layout.Min.Y + _layout.Max.Y) * 0.5f) : Vector3.zero;

        /// <summary>Điểm ngẫu nhiên cách `from` trong khoảng [a, b] m, nằm trong vườn và không rơi vào khu nào.</summary>
        private Vector3 PointNear(Vector3 from, float a, float b)
        {
            for (int i = 0; i < 12; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f), d = Random.Range(a, b);
                var p = new System.Numerics.Vector2(from.x + Mathf.Cos(ang) * d, from.z + Mathf.Sin(ang) * d);
                if (_layout != null)
                {
                    p = _layout.Clamp(p, 1f);
                    if (_layout.ZoneAt(p) != ZoneType.None) continue;
                }
                return new Vector3(p.X, 0f, p.Y);
            }
            return from;
        }

        /// <summary>Chỗ nắng: xa mọi gốc cây ít nhất 3 m.</summary>
        private Vector3 SunnySpot(Vector3 from)
        {
            Vector3 best = from;
            float bestScore = -1f;
            for (int i = 0; i < 16; i++)
            {
                Vector3 p = PointNear(from, 1.5f, 5f);
                float near = float.MaxValue;
                IReadOnlyList<PawAI.Garden.Scenery.TreeSpot> spots = TreeSpots?.Invoke();
                if (spots != null && spots.Count > 0)
                    foreach (PawAI.Garden.Scenery.TreeSpot t in spots) near = Mathf.Min(near, Vector3.Distance(Flat(p), new Vector3(t.Base.X, 0f, t.Base.Z)) - t.CanopyRadius * 0.5f);
                else
                    foreach (Vector3 t in GardenBuilder.Trees) near = Mathf.Min(near, Vector3.Distance(Flat(p), new Vector3(t.x, 0f, t.z)));
                float score = Mathf.Min(near, 6f) - Vector3.Distance(p, from) * 0.15f;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = p;
                }
            }
            return best;
        }

        private void PickTree(Vector3 from)
        {
            float best = float.MaxValue;
            _perch = null;
            IReadOnlyList<PawAI.Garden.Scenery.TreeSpot> spots = TreeSpots?.Invoke();
            if (spots != null && spots.Count > 0)   // vườn 3D: cây thật, chọn cây gần nhất + cành đậu quay về phía bé
            {
                PawAI.Garden.Scenery.TreeSpot pick = null;
                foreach (PawAI.Garden.Scenery.TreeSpot t in spots)
                {
                    float d = Vector3.Distance(Flat(from), new Vector3(t.Base.X, 0f, t.Base.Z));
                    if (d < best) { best = d; pick = t; }
                }
                _tree = new Vector3(pick.Base.X, pick.Base.Y, pick.Base.Z);
                _treeHeight = pick.Height;
                _treeScale = Mathf.Clamp(pick.CanopyRadius / 2f, 0.7f, 1.5f);
                float bestP = float.MaxValue;
                foreach (System.Numerics.Vector3 q in pick.Perches)
                {
                    var w = new Vector3(q.X, q.Y, q.Z);
                    if (w.y - _tree.y < 1.0f || w.y - _tree.y > 3.6f) continue;   // cành quá thấp / quá cao
                    float d = Vector3.Distance(Flat(w), Flat(from));
                    if (d < bestP) { bestP = d; _perch = w; }
                }
                return;
            }
            foreach (Vector3 t in GardenBuilder.Trees)
            {
                float d = Vector3.Distance(Flat(from), new Vector3(t.x, 0f, t.z));
                if (d < best)
                {
                    best = d;
                    _tree = new Vector3(t.x, 0f, t.z);
                    _treeScale = t.y;
                    _treeHeight = 3f * t.y;
                }
            }
        }

        /// <summary>Chỗ đứng cạnh gốc cây (phía bé đang tới), cách tâm thân cây `dist` m.</summary>
        private Vector3 TreeStand(Vector3 from, float dist)
        {
            Vector3 d = Flat(from - _tree);
            if (d.sqrMagnitude < 0.01f) d = Vector3.forward;
            Vector3 p = _tree + d.normalized * dist * _treeScale;
            if (_layout != null)
            {
                System.Numerics.Vector2 c = _layout.Clamp(new System.Numerics.Vector2(p.x, p.z), 0.6f);
                p = new Vector3(c.X, 0f, c.Y);
            }
            return p;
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
