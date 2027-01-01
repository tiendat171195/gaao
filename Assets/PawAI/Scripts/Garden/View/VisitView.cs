using System;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Garden.View
{
    /// <summary>1 bé trong buổi thăm: đủ để dựng hình (không cần biết gì về bạn bè / mạng).</summary>
    public sealed class VisitGuest
    {
        public string Name;
        public PetDna Dna;
        public GrowthLook Look;
        public AccessoryKind Accessory;
        public EvolutionStage Stage;
    }

    /// <summary>Thông tin 1 chuyến qua nhà bạn (App soạn).</summary>
    public sealed class VisitPlan
    {
        public VisitGuest Mine, Theirs;

        /// <summary>Chữ trên bảng tên: "Vườn nhà Lan" + "Bơ · bạn thân".</summary>
        public string Title, Sub;

        /// <summary>Bậc thân 0..3.</summary>
        public int Bond;

        /// <summary>Đồ trang trí bạn có: bit thứ (int)DecorKind.</summary>
        public int Decor;

        /// <summary>Vừa chơi trọn 1 trò.</summary>
        public Action<MeetAct> Played;

        /// <summary>Ghế gỗ + vòm hoa: vườn nào cũng có sẵn (16/12, 23/12).</summary>
        public bool HasDecor(DecorKind d) => d == DecorKind.Bench || (d == DecorKind.FlowerArch ? Features.FlowerArch : (Decor & (1 << (int)d)) != 0);
    }

    /// <summary>
    /// 2 bé gặp nhau ở vườn nhà bạn (G103). <see cref="PlayDate"/> quyết ai làm gì; lớp này lo đi đứng, hình, tiếng, camera, nút bấm.
    /// Bãi chơi là bãi cỏ trống (có test giữ), nên 2 bé chạy thẳng theo đích, không cần NavMesh.
    /// </summary>
    public sealed class VisitView : MonoBehaviour
    {
        /// <summary>1 bé: gốc (chỗ đứng) → thân (nhún tới / lùi lúc vồ, trúng đòn) → hình.</summary>
        private sealed class Actor
        {
            public MeetPet Model;
            public Transform Root, Body;
            public IPetAvatar Avatar;
            public SpeciesAvatar Full;   // null = hình tạm
            public PetMoodFx Fx;
            public EvolutionStage Stage;
            public Vector3 Vel;
            public float Lunge, LungeT, LungeFor = 1f, Busy, Enjoy, Crouch;
        }

        private readonly Actor[] _a = new Actor[2];
        private PlayDate _date;
        private VisitHud _hud;
        private Camera _cam;
        private GardenCamera _camCtl;
        private IPointerInput _input;
        private bool _two, _orbit, _down;
        private float _wheelIdle;
        private Vector2 _downAt;
        private double _downTime;

        /// <summary>Điểm camera nhìn theo: giữa 2 bé.</summary>
        public Transform Focus { get; private set; }

        public PlayDate Date => _date;

        public Vector3 MyFeet => _a[0].Root.position;

        public static VisitView Create(Transform parent, Camera cam, GardenCamera camCtl, GardenConfig cfg, VisitPlan plan, Action leave)
        {
            var go = new GameObject("GardenVisit");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<VisitView>();
            v._cam = cam;
            v._camCtl = camCtl;
            v._input = new LegacyPointerInput();
            NVec2 mid = PlayDate.Field;
            v._a[0] = v.Spawn(plan.Mine, mid + new NVec2(-2.5f, -1.1f), mid, cfg, "MyPet");
            v._a[1] = v.Spawn(plan.Theirs, mid + new NVec2(2.2f, 1.3f), mid, cfg, "FriendPet");
            v._date = new PlayDate(v._a[0].Model, v._a[1].Model, plan.Mine.Name, plan.Theirs.Name, plan.Bond, new SeededRandom((ulong)DateTime.Now.Ticks));
            if (plan.Played != null) v._date.Finished += plan.Played;
            v.Focus = new GameObject("VisitFocus").transform;
            v.Focus.SetParent(go.transform, false);
            v.Focus.position = (v._a[0].Root.position + v._a[1].Root.position) * 0.5f;
            v._hud = VisitHud.Create(plan.Title, plan.Sub);
            v._hud.Asked += v._date.Ask;
            v._hud.Leave += leave;
            return v;
        }

        private Actor Spawn(VisitGuest g, NVec2 at, NVec2 look, GardenConfig cfg, string name)
        {
            var a = new Actor { Stage = g.Stage, Model = new MeetPet { Pos = at, Goal = at, Face = look } };
            a.Root = Prim.Group(transform, name);
            NVec2 d = look - at;
            a.Root.SetPositionAndRotation(at.ToGarden(), Quaternion.LookRotation(new Vector3(d.X, 0f, d.Y)));
            a.Body = Prim.Group(a.Root, "Body");
            var host = new GameObject("Pet");
            host.transform.SetParent(a.Body, false);
            a.Avatar = PetAvatarFactory.Create(host, g.Dna, PetController.UsePlaceholder);
            a.Full = a.Avatar as SpeciesAvatar;
            a.Avatar.SetGrowth(g.Look);
            AccessoryView.Attach(a.Avatar, g.Accessory);
            a.Fx = host.AddComponent<PetMoodFx>();
            a.Fx.Init(a.Avatar);
            PetBodyAudio.Attach(host, a.Avatar, p => StepGrounds.Garden(GardenGround.Terrain, p.ToGround(), false), 0.7f);
            float[] by = cfg.AgeSpeed;
            float age = by == null || by.Length == 0 ? 1f : by[Mathf.Min((int)g.Stage, by.Length - 1)];
            a.Model.Walk = cfg.WalkSpeed * age;
            a.Model.Run = cfg.RunSpeed * age;
            Measure(a, 1f);
            return a;
        }

        private void OnDestroy()
        {
            if (_hud != null) Destroy(_hud.gameObject);
        }

        private void Update()
        {
            if (_date == null) return;
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            ReadInput();
            _date.Update(dt);
            while (_date.TryBeat(out MeetBeat b)) Play(b);
            NVec2 apart = _date.Apart() * Mathf.Min(1f, dt * 10f);
            for (int i = 0; i < 2; i++) Move(_a[i], i == 0 ? apart : -apart, dt);
            for (int i = 0; i < 2; i++) Pose(_a[i], _a[1 - i], dt);
            Vector3 mid = (_a[0].Root.position + _a[1].Root.position) * 0.5f;
            Focus.position = Vector3.Lerp(Focus.position, mid, 1f - Mathf.Exp(-3.5f * dt));
            _hud.Say(_date.Say);
        }

        // ------------------------------------------------------------------ đi đứng

        private static void Move(Actor a, NVec2 push, float dt)
        {
            MeetPet m = a.Model;
            NVec2 d = m.Goal - m.Pos;
            float left = d.Length();
            bool floored = a.Full != null && a.Full.Floored;
            if (floored && m.Moving) a.Full.GetUp();   // đang nằm lăn: đứng dậy xong mới đi
            Vector3 want = Vector3.zero;
            if (m.Moving && !floored && left > 0.02f) want = new Vector3(d.X, 0f, d.Y) / left * Mathf.Min(m.Speed, left * 7f);   // gần tới thì chậm lại
            a.Vel = Vector3.MoveTowards(a.Vel, want, dt * (want.sqrMagnitude > 0.01f ? 12f : 18f));
            m.Pos += new NVec2(a.Vel.x, a.Vel.z) * dt + push;
            a.Root.position = m.Pos.ToGarden();

            float speed = a.Vel.magnitude;
            NVec2 f = m.Face - m.Pos;
            bool ahead = speed > 0.15f && left > 0.55f;   // bước ngắn (lùi, vòng quanh nhau) thì mặt vẫn nhìn bé kia
            Vector3 look = ahead ? a.Vel : new Vector3(f.X, 0f, f.Y);
            if (!floored && look.sqrMagnitude > 0.0025f)
                a.Root.rotation = Quaternion.Slerp(a.Root.rotation, Quaternion.LookRotation(look), 1f - Mathf.Exp(-(ahead ? 11f : 6f) * dt));
            a.Avatar.SetMoveSpeed(speed);
        }

        private static void Pose(Actor a, Actor other, float dt)
        {
            MeetPet m = a.Model;
            float speed = a.Vel.magnitude;
            bool lie = m.Pose == MeetPose.Lie && speed < 0.1f;
            a.Avatar.SetPose(lie ? AvatarPose.Sleep : speed < 0.06f ? AvatarPose.Idle : speed > Mathf.Lerp(m.Walk, m.Run, 0.4f) ? AvatarPose.Run : AvatarPose.Walk);
            a.Busy = Mathf.Max(0f, a.Busy - dt);
            a.Enjoy = Mathf.MoveTowards(a.Enjoy, m.Enjoy, dt * 3f);
            a.Crouch = Mathf.MoveTowards(a.Crouch, m.Pose == MeetPose.Crouch ? 0.75f : 0f, dt * 3f);
            a.Avatar.SetPetted(a.Enjoy);
            a.Avatar.SetLook(new AvatarLook { EyeOpen = lie ? 0f : 1f - 0.6f * a.Enjoy, Bounce = lie ? 0f : 0.7f });
            a.Avatar.LookAt(lie || a.Enjoy > 0.3f ? (Vector3?)null : other.Avatar.HeadTop);
            if (a.Full != null)
            {
                a.Full.SetProwl(a.Crouch);
                a.Full.SetHeld(sit: m.Pose == MeetPose.Sit ? 1f : 0f, belly: m.Pose == MeetPose.Belly ? 1f : 0f);
            }
            if (a.LungeT > 0f) a.LungeT = Mathf.Max(0f, a.LungeT - dt / a.LungeFor);
            a.Body.localPosition = new Vector3(0f, 0f, a.Lunge * Mathf.Sin(a.LungeT * Mathf.PI));
            if (speed < 0.05f && m.Pose == MeetPose.Stand && a.Busy <= 0f && a.LungeT <= 0f) Measure(a, 1f - Mathf.Exp(-3f * dt));
        }

        /// <summary>Đo từ tâm bé tới mũi trên hình thật (bé nhỏ, bé lớn, béo gầy khác nhau) để 2 bé chạm mũi đúng chỗ.</summary>
        private static void Measure(Actor a, float k)
        {
            Vector3 d = a.Avatar.MouthPosition - a.Root.position;
            d.y = 0f;
            float reach = Mathf.Clamp(d.magnitude, 0.15f, 0.9f);
            a.Model.Reach = Mathf.Lerp(a.Model.Reach, reach, k);
            a.Model.Half = a.Model.Reach * 0.4f;
        }

        // ------------------------------------------------------------------ cử chỉ + tiếng

        private void Play(MeetBeat b)
        {
            Actor a = _a[b.Who];
            IPetAvatar av = a.Avatar;
            switch (b.Cue)
            {
                case MeetCue.Sniff:
                    Lunge(a, 0.03f, 0.5f);
                    Sfx.PlayVaried(SoundId.Sniff, 0.3f);
                    break;
                case MeetCue.Hop:
                    av.PlayHop();
                    Voice(a, VoiceMood.Happy, 0.28f);
                    break;
                case MeetCue.Wiggle:
                    Emote(a, PetEmote.ButtWiggle, 0.6f);
                    break;
                case MeetCue.Pounce:
                    a.Full?.PlayAttack(AttackMotion.Pounce, 0.2f);
                    Lunge(a, a.Model.Reach * 0.5f, 0.45f);
                    Sfx.PlayVaried(SoundId.Pounce, 0.35f);
                    break;
                case MeetCue.Swipe:
                    Emote(a, b.Arg == 0 ? PetEmote.SwipeLeft : PetEmote.SwipeRight, 0.34f);
                    Lunge(a, a.Model.Reach * 0.18f, 0.3f);
                    Sfx.PlayVaried(SoundId.WhooshQuick, 0.3f);
                    break;
                case MeetCue.Hit:   // đùa thôi: đệm thịt vỗ "bộp", không đau
                    Lunge(a, -a.Model.Reach * 0.2f, 0.28f);
                    Sfx.PlayVaried(SoundId.PatSoft, 0.55f);
                    if (UnityEngine.Random.value < 0.4f) Voice(a, VoiceMood.Surprise, 0.25f);
                    break;
                case MeetCue.Dodge:
                    a.Full?.PlayLeap(0.3f);
                    Sfx.PlayVaried(SoundId.WhooshQuick, 0.22f);
                    break;
                case MeetCue.Tumble:
                    av.PlayTrick(TrickKind.Roll);
                    a.Busy = 1.5f;
                    Sfx.PlayVaried(SoundId.LandSoft, 0.5f);
                    break;
                case MeetCue.Tag:
                    Voice(a, VoiceMood.Happy, 0.35f);
                    break;
                case MeetCue.LickOnce:
                    Emote(a, PetEmote.LickLips, 0.58f);
                    Lunge(a, 0.05f, 0.5f);
                    Sfx.PlayVaried(SoundId.LapOne, 0.28f);
                    break;
                case MeetCue.Hearts:
                    a.Fx.Hearts(Mathf.Max(1, b.Arg));
                    break;
                case MeetCue.Refuse:
                    av.PlayRefuse();
                    Voice(a, VoiceMood.Refuse, 0.35f);
                    break;
                case MeetCue.Call:
                    av.PlayCry();
                    Voice(a, UnityEngine.Random.value < 0.5f ? VoiceMood.Hello : VoiceMood.Talk, 0.42f);
                    break;
                case MeetCue.Trick:
                    av.PlayTrick((TrickKind)b.Arg);
                    a.Busy = 1.5f;
                    break;
                case MeetCue.ShakeOff:
                    Emote(a, PetEmote.ShakeOff, 0.8f);
                    Sfx.PlayVaried(SoundId.ShakeFur, 0.35f);
                    break;
                case MeetCue.Yawn:
                    av.PlayYawn();
                    Voice(a, VoiceMood.Sleepy, 0.35f);
                    break;
                case MeetCue.Pant:
                    Emote(a, PetEmote.LickLips, 1f);
                    Sfx.PlayVaried(SoundId.Sigh, 0.3f);
                    break;
            }
        }

        private static void Emote(Actor a, PetEmote e, float seconds)
        {
            a.Avatar.PlayEmote(e, seconds);
            a.Busy = Mathf.Max(a.Busy, seconds);
        }

        private static void Lunge(Actor a, float by, float seconds)
        {
            a.Lunge = by;
            a.LungeT = 1f;
            a.LungeFor = seconds;
        }

        /// <summary>Bé kêu đúng giọng tuổi của bé đó, nghe lệch về phía bé đứng trên màn hình.</summary>
        private void Voice(Actor a, VoiceMood mood, float volume)
        {
            float pan = _cam != null && Screen.width > 0 ? Mathf.Clamp(_cam.WorldToScreenPoint(a.Root.position).x / Screen.width * 2f - 1f, -1f, 1f) * 0.5f : 0f;
            PetVoicePlayer.PlayFor(a.Stage, mood, volume, pan);
        }

        // ------------------------------------------------------------------ chạm

        /// <summary>Chạm bé = bé nhảy lên mừng; 2 ngón / chuột phải / lăn chuột = chỉnh camera như ở nhà.</summary>
        private void ReadInput()
        {
            PointerSample s = _input.Read();
            bool over = Ui.OverUi(s.Position);
            if (Mathf.Abs(s.Scroll) > 0.01f && !over)
            {
                _camCtl.Wheel(s.Scroll);
                _wheelIdle = 0.4f;
            }
            else if (_wheelIdle > 0f && (_wheelIdle -= Time.unscaledDeltaTime) <= 0f) _camCtl.CommitView();
            if (s.OrbitHeld && !over)
            {
                _camCtl.OrbitDrag(s.OrbitDelta);
                _orbit = true;
            }
            else if (_orbit && !s.OrbitHeld)
            {
                _orbit = false;
                _camCtl.CommitView();
            }
            if (!_two && s.Count >= 2 && !over && !Ui.OverUi(s.Second))
            {
                _two = true;
                _down = false;
                _camCtl.BeginTwoFinger(s.Position, s.Second);
            }
            else if (_two && s.Count >= 2) _camCtl.MoveTwoFinger(s.Position, s.Second);
            else if (_two)
            {
                _camCtl.EndTwoFinger();
                if (s.Count == 0) _two = false;   // nhấc 1 ngón trước: ngón còn lại không bị coi là chạm bé
                return;
            }
            if (s.Phase == PointerPhase.Began && !over)
            {
                _down = true;
                _downAt = s.Position;
                _downTime = s.Time;
            }
            else if (s.Phase == PointerPhase.Ended && _down)
            {
                _down = false;
                float dpi = Screen.dpi > 0 ? Mathf.Max(1f, Screen.dpi / 160f) : 1f;
                if (s.Time - _downTime < 0.4 && (s.Position - _downAt).magnitude < 18f * dpi) Tap(s.Position, 46f * dpi);
            }
        }

        private void Tap(Vector2 at, float radius)
        {
            Actor best = null;
            float near = float.MaxValue;
            foreach (Actor a in _a)
            {
                Vector3 c = (a.Avatar.HeadTop + a.Root.position) * 0.5f, p = _cam.WorldToScreenPoint(c);
                if (p.z <= 0f) continue;
                float size = (_cam.WorldToScreenPoint(c + _cam.transform.right * 0.45f) - p).magnitude, d = Vector2.Distance(at, new Vector2(p.x, p.y));
                if (d > Mathf.Max(radius, size) || d >= near) continue;
                near = d;
                best = a;
            }
            if (best == null) return;
            if (best.Model.Pose == MeetPose.Stand && best.Busy <= 0f) best.Avatar.PlayHop();
            best.Fx.Hearts(1);
            Voice(best, VoiceMood.Happy, 0.35f);
        }
    }
}
