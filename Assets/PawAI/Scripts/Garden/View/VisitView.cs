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
        /// <summary>1 bé: luật (<see cref="MeetPet"/>) + hình (<see cref="PlayActor"/>).</summary>
        private sealed class Actor
        {
            public MeetPet Model;
            public PlayActor View;
            public Vector3 Vel;
            public float Enjoy, Crouch;
            public Transform Root => View.Root;
        }

        private readonly Actor[] _a = new Actor[2];
        private PlayDate _date;
        private VisitHud _hud;
        private Camera _cam;
        private GardenCamera _camCtl;
        private BoardView _board;
        private MeetIdea _idea;
        private PetThought _thought;
        private string _ideaWords, _speech;
        private bool _ideaBusy;
        private float _chosenT;
        private IPointerInput _input;
        private bool _two, _orbit, _down;
        private float _wheelIdle;
        private Vector2 _downAt;
        private double _downTime;

        /// <summary>Sắp về nhà (gọi đúng 1 lần, trước khi dọn).</summary>
        public event Action Closing;

        /// <summary>Điểm camera nhìn theo: giữa 2 bé, lúc chơi cờ thì giữa bàn cờ.</summary>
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
            v._board = BoardView.Create(go.transform);
            v.Nature(0, plan.Mine);
            v.Nature(1, plan.Theirs);
            return v;
        }

        private Actor Spawn(VisitGuest g, NVec2 at, NVec2 look, GardenConfig cfg, string name)
        {
            var a = new Actor
            {
                Model = new MeetPet { Pos = at, Goal = at, Face = look, Walk = PlayActor.Pace(cfg, g.Stage, false, g.Ways), Run = PlayActor.Pace(cfg, g.Stage, true, g.Ways), Ways = g.Ways, Mind = g.Mind },
                View = PlayActor.Create(transform, name, g, _cam, p => StepGrounds.Garden(GardenGround.Terrain, p.ToGround(), false), 0.7f),
            };
            NVec2 d = look - at;
            a.Root.SetPositionAndRotation(at.ToGarden(), Quaternion.LookRotation(new Vector3(d.X, 0f, d.Y)));
            Measure(a, 1f);
            return a;
        }

        private void Nature(int who, VisitGuest g)
        {
            _hud.Nature(who, g.Dna != null ? DnaVisuals.Eye(g.Dna) : UiTheme.InkAccent, ThoughtRules.Leaning(g.Ways?.Manner));
        }

        /// <summary>Về nhà: báo cho nơi gọi biết buổi chơi đã xong.</summary>
        public void Close()
        {
            Action done = Closing;
            Closing = null;
            done?.Invoke();
        }

        /// <summary>Bé nhà mình nói 1 câu (bộ não AI viết): hiện trong mây trên đầu bé, đợi bé nghĩ xong nước cờ nếu đang dở.</summary>
        public void Speak(string words)
        {
            if (!string.IsNullOrEmpty(words)) _speech = words;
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
            while (_date.TryBeat(out MeetBeat b))
            {
                _a[b.Who].View.Play(b);
                if (b.Cue == MeetCue.Dig || b.Cue == MeetCue.Scratch) Scratch(_a[b.Who], b.Cue == MeetCue.Dig, b.Arg);
            }
            NVec2 apart = _date.Apart() * Mathf.Min(1f, dt * 10f);
            for (int i = 0; i < 2; i++) 
            {
                Move(_a[i], i == 0 ? apart : -apart, dt);
                _a[i].Root.position += Vector3.up * _board.Lift(_a[i].Model.Pos);
            }
            bool board = _date.Act == MeetAct.Board && _date.Board != null;
            for (int i = 0; i < 2; i++) Pose(_a[i], _a[1 - i], board ? Watch(_a[i], _a[1 - i]) : null, dt);
            _board.Show(_date.Board, dt);
            Think(dt);
            Vector3 mid = board ? _date.Board.Center.ToGarden() : (_a[0].Root.position + _a[1].Root.position) * 0.5f;
            Focus.position = Vector3.Lerp(Focus.position, mid, 1f - Mathf.Exp(-3.5f * dt));
            _hud.Say(_date.Say);
        }

        // ------------------------------------------------------------------ đi đứng

        private static void Move(Actor a, NVec2 push, float dt)
        {
            MeetPet m = a.Model;
            NVec2 d = m.Goal - m.Pos;
            float left = d.Length();
            bool floored = a.View.Floored;
            if (floored && m.Moving) a.View.Full.GetUp();   // đang nằm lăn: đứng dậy xong mới đi
            Vector3 want = Vector3.zero;
            if (m.Moving && !floored && left > 0.02f) want = new Vector3(d.X, 0f, d.Y) / left * Mathf.Min(m.Speed, left * 7f);   // gần tới thì chậm lại
            a.Vel = Vector3.MoveTowards(a.Vel, want, dt * (want.sqrMagnitude > 0.01f ? 12f : 18f));
            m.Pos += new NVec2(a.Vel.x, a.Vel.z) * dt + push;
            a.Root.position = m.Pos.ToGarden();

            float speed = a.Vel.magnitude;
            NVec2 f = m.Face - m.Pos;
            bool ahead = speed > 0.15f && left > 0.55f;   // bước ngắn (lùi, vòng quanh nhau) thì mặt vẫn nhìn bé kia
            Vector3 look = ahead ? a.Vel : new Vector3(f.X, 0f, f.Y) * (a.View.Turned ? -1f : 1f);
            if (!floored && look.sqrMagnitude > 0.0025f)
                a.Root.rotation = Quaternion.Slerp(a.Root.rotation, Quaternion.LookRotation(look), 1f - Mathf.Exp(-(ahead ? 11f : 6f) * dt));
            a.View.Avatar.SetMoveSpeed(speed);
        }

        private static void Pose(Actor a, Actor other, Vector3? see, float dt)
        {
            MeetPet m = a.Model;
            float speed = a.Vel.magnitude;
            bool lie = m.Pose == MeetPose.Lie && speed < 0.1f;
            a.View.Avatar.SetPose(lie ? AvatarPose.Sleep : speed < 0.06f ? AvatarPose.Idle : speed > Mathf.Lerp(m.Walk, m.Run, 0.4f) ? AvatarPose.Run : AvatarPose.Walk);
            a.View.Tick(dt);
            a.Enjoy = Mathf.MoveTowards(a.Enjoy, m.Enjoy, dt * 3f);
            a.Crouch = Mathf.MoveTowards(a.Crouch, m.Pose == MeetPose.Crouch ? 0.75f : 0f, dt * 3f);
            if (speed > 0.3f) a.View.Hush();
            a.View.Avatar.SetPetted(Mathf.Max(a.Enjoy, a.View.Glad));
            a.View.Avatar.SetLook(a.View.Look(a.Enjoy, lie, speed > 0.06f));
            a.View.Avatar.LookAt(lie || a.Enjoy > 0.3f || a.View.Turned ? (Vector3?)null : see ?? other.View.Avatar.HeadTop);
            if (a.View.Full != null)
            {
                a.View.Full.SetProwl(a.Crouch);
                a.View.Full.SetHeld(sit: m.Pose == MeetPose.Sit ? 1f : 0f, belly: m.Pose == MeetPose.Belly ? 1f : 0f);
            }
            if (speed < 0.05f && m.Pose == MeetPose.Stand && !a.View.Busy) Measure(a, 1f - Mathf.Exp(-3f * dt));
        }

        private static void Measure(Actor a, float k)
        {
            a.View.Measure(k);
            a.Model.Reach = a.View.Reach;
            a.Model.Half = a.Model.Reach * 0.4f;
        }

        // ------------------------------------------------------------------ cờ ca-rô (G113)

        /// <summary>Lúc chơi cờ mắt bé nhìn đúng ô đang ngó; lơ đãng thì nhìn lên trời; quay sang bé kia thì nhìn mặt bé kia.</summary>
        private Vector3? Watch(Actor a, Actor other)
        {
            NVec2 f = a.Model.Face;
            if ((f - other.Model.Pos).Length() < 0.3f) return null;
            bool away = _date.Idea != null && _date.Idea.Dream != ThoughtPic.None && !_date.Idea.Chosen && (_date.Idea.Who == 0 ? _date.Mine : _date.Theirs) == a.Model;
            return f.ToGarden(away ? 1.5f : 0.03f);
        }

        /// <summary>1 nhát cào: đất văng ra ở chân trước, hất về phía bụng bé.</summary>
        private void Scratch(Actor a, bool dig, int side)
        {
            void Throw()
            {
                Vector3 f = a.Root.forward, paw = a.Root.position + f * (a.Model.Reach * 0.62f) + a.Root.right * (side == 0 ? -0.05f : 0.05f);
                _board.Dust(GardenGround.Snap(paw, 0.02f), dig ? -f : -f * 0.6f, dig);
            }
            if (a.Model.Moving) Throw();
            else a.View.Later(dig ? 0.38f : 0.2f, Throw);
        }

        /// <summary>Mây suy nghĩ của bé đang tới lượt: bàn cờ nhỏ với ô đang ngó (hoặc chuyện đang mơ), 3 chấm + chữ chỉ khi bộ não AI chạy thật.</summary>
        private void Think(float dt)
        {
            MeetIdea now = _date.Idea;
            if (now != _idea)
            {
                if (_idea != null) _hud.Think(_idea.Who, null, false);
                _idea = now;
                _chosenT = 0f;
                _thought = null;
            }
            if (now != null)
            {
                bool fresh = _thought == null;
                if (fresh)
                {
                    _thought = new PetThought { Key = "board" };
                    if (now.Dream != ThoughtPic.None) _thought.Pics.Add(now.Dream);
                    else _thought.Board = new ThoughtBoard { Cells = now.Cells, Mark = now.Who + 1 };
                }
                if (_thought.Board != null)
                {
                    _thought.Board.Look = now.Looking;
                    _thought.Board.Chosen = now.Chosen;
                }
                if (now.Chosen) _chosenT += dt;
                if (_chosenT > (now.Words != null ? 3.8f : 1.3f)) _hud.Think(now.Who, null, false);   // quyết rồi thì mây tan, bé đi vạch
                else if (fresh || _ideaBusy != now.Busy || _ideaWords != now.Words)
                {
                    _ideaBusy = now.Busy;
                    _thought.Words = _ideaWords = now.Words;
                    _hud.Think(now.Who, _thought, now.Busy);
                    if (now.Words != null) _a[now.Who].View.Voice(VoiceMood.Talk, 0.28f);
                }
            }
            if (_speech != null && (now == null || now.Who != 0))
            {
                _hud.Think(0, new PetThought { Key = "say", Words = _speech }, false);
                _a[0].View.Voice(VoiceMood.Talk, 0.32f);
                _speech = null;
            }
            for (int i = 0; i < 2; i++) _hud.TickCloud(i, _cam, _a[i].View.Avatar.HeadTop, dt);
        }

        // ------------------------------------------------------------------ chạm

        /// <summary>Chạm bé = bé đáp theo nết của mình (G111); 2 ngón / chuột phải / lăn chuột = chỉnh camera như ở nhà.</summary>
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
                float d = a.View.Touch(at, radius);
                if (d >= near) continue;
                near = d;
                best = a;
            }
            if (best == null) return;
            if (best.Model.Pose == MeetPose.Stand && !best.Model.Moving && !best.View.Busy)   // đang rảnh: đáp theo nết của bé đó
            {
                best.View.React();
                return;
            }
            best.View.Fx.Hearts(1);
            best.View.Voice(VoiceMood.Happy, 0.35f);
        }
    }
}
