using System;
using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.View;
using PawAI.Online;
using PawAI.Pet;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Walk.View
{
    /// <summary>App soạn cho 1 chuyến qua nhà bạn.</summary>
    public sealed class YardVisitIn
    {
        /// <summary>Mã chủ nhà.</summary>
        public string Owner;
        public Func<VisitGuest> Mine;
        public Func<NetTicket> Ticket;

        /// <summary>Vườn chung trên máy chủ (gặp được chủ nhà + bạn khác đang ở đó); null = chơi trong máy.</summary>
        public IParkSource Source;

        /// <summary>Vườn chạy trong máy với bé nhà đó (hàng xóm, không mạng, máy chủ bản cũ); null = không có đường khác.</summary>
        public Func<IParkSource> Offline;

        /// <summary>Chữ trên bảng tên: "Vườn nhà Lan" + "Bơ và Kem · bạn thân".</summary>
        public string Title, Sub;

        /// <summary>Vừa chơi trọn 1 trò với bé chủ nhà.</summary>
        public Action<MeetAct> Played;
        public Action<YardCrew> Ready;
    }

    /// <summary>
    /// Qua nhà bạn (G103, G116): vào cổng, gặp bé chủ nhà (chủ đang chơi thì là bé thật của họ) và các bé khách khác. 7 nút dưới rủ bé đang chọn, chạm bé khác = đổi bé rủ,
    /// chạm bãi cỏ = dắt bé đi, không bấm gì thì bé tự chơi theo ý mình.
    /// </summary>
    public sealed class YardVisit : VisitStage
    {
        private YardVisitIn _plan;
        private YardCrew _crew;
        private YardUrge _urge;
        private VisitHud _hud;
        private Camera _cam;
        private GardenCamera _view;
        private Transform _focus;
        private IPointerInput _input;
        private Action _leave;
        private bool _two, _orbit, _down, _local, _in, _going;
        private float _wheelIdle, _goT, _count;
        private Vector2 _downAt;
        private double _downTime;
        private int _pick = -1;

        public override Transform Focus => _focus;
        public override Vector3 MyFeet => _crew?.MyFeet ?? MeetPlace.Yard.Gate.ToGarden();
        public YardCrew Crew => _crew;

        /// <param name="leave">Người chơi muốn về / phải về.</param>
        public static YardVisit Create(GardenScene garden, GardenConfig pace, GameConfig cfg, YardVisitIn plan, Action leave)
        {
            var go = new GameObject("YardVisit");
            go.transform.SetParent(garden.transform, false);
            var v = go.AddComponent<YardVisit>();
            v._plan = plan;
            v._leave = leave;
            v._cam = garden.Camera;
            v._view = garden.View;
            v._input = new LegacyPointerInput();
            v._focus = new GameObject("VisitFocus").transform;
            v._focus.SetParent(go.transform, false);
            v._focus.position = (MeetPlace.Yard.Gate + new NVec2(-2.2f, 0.4f)).ToGarden();
            v._hud = VisitHud.Create(plan.Title, plan.Sub);
            v._hud.Asked += v.Ask;
            v._hud.Leave += leave;
            v._crew = new YardCrew(go.transform, garden, pace, cfg, v._hud.Over) { MyLook = plan.Mine };
            v._crew.Played += (act, other) =>
            {
                if (other.Host) plan.Played?.Invoke(act);
            };
            plan.Ready?.Invoke(v._crew);
            v.Open(plan.Source ?? plan.Offline());
            v._local = plan.Source == null;
            return v;
        }

        private void Open(IParkSource source)
        {
            var s = new ParkSession(source, _plan.Ticket, _plan.Owner);
            _crew.Open(s);
            _urge = new YardUrge(s, new SeededRandom((ulong)DateTime.Now.Ticks), () => s.Mine != null ? ParkCards.WaysOf(s.Mine)?.Manner : null);
            _urge.Stroll += to => _crew.Walk(to);
            _urge.At = () => _crew.MoverIdle ? _crew.MySpot : null;
            s.Note += t => _hud.Note(t);
            s.Entered += () =>
            {
                _in = true;
                _pick = s.HostPet != null ? s.HostPet.N : -1;
            };
            s.Went += n =>
            {
                if (_pick == n) _pick = -1;
            };
        }

        private void OnDestroy()
        {
            _crew?.Dispose();
            if (_hud != null) Destroy(_hud.gameObject);
        }

        private void Update()
        {
            if (_crew?.Session == null) return;
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            if (_going)
            {
                _crew.Tick(dt);
                if ((_goT -= Time.unscaledDeltaTime) <= 0f)
                {
                    _going = false;
                    _leave?.Invoke();
                }
                return;
            }
            ReadInput();
            _urge.Tick(dt);
            _crew.Tick(dt);
            ParkSession s = _crew.Session;
            if (s.Refused != null)
            {
                Go(Why(s.Refused));
                return;
            }
            if (!s.Online)
            {
                if (_in) _hud.Say("Mất kết nối, đang nối lại...");
                else if (!_local && s.Waiting > YardPlan.EnterSeconds)   // máy chủ bản cũ / rớt mạng: vẫn chơi được với bé nhà đó ngay trong máy
                {
                    if (_plan.Offline == null)
                    {
                        Go("Chưa qua được, bạn thử lại sau nhé");
                        return;
                    }
                    _local = true;
                    Open(_plan.Offline());
                }
                else if (s.Waiting > 1f) _hud.Say("Đang gõ cổng...");
                return;
            }
            Hud(s);
            ParkMeet with = _crew.MyMeet;
            Vector3 mid = with == null || with.Gathering ? MyFeet : with.Date.Board != null ? with.Date.Board.Center.ToGarden() : ((with.A.Pos + with.B.Pos) * 0.5f).ToGarden();
            _focus.position = Vector3.Lerp(_focus.position, mid, 1f - Mathf.Exp(-3.5f * dt));
        }

        private void LateUpdate() => _crew?.LateTick();

        private void Go(string why)
        {
            _going = true;
            _goT = 2.8f;
            _hud.Note(why);
        }

        private static string Why(string why)
        {
            switch (why)
            {
                case ParkMsg.Full: return "Vườn đang đủ khách rồi, lát nữa qua nhé";
                case ParkMsg.NoPet: return "Bạn ấy chưa có bé ở nhà";
                case ParkMsg.NotFriends: return "Hai bạn không còn là bạn";
                default: return "Chủ nhà đóng cổng rồi, mình về nhé";
            }
        }

        private void Hud(ParkSession s)
        {
            ParkMeet with = _crew.MyMeet;
            ParkPet asked = s.Find(s.Asked);
            string say = with?.Say;
            if (say == null && asked != null) say = "Đã rủ bé " + asked.PetName + ", chờ trả lời...";
            if (say == null)   // bé mình đang rảnh: kể chuyện cặp khác đang chơi
                foreach (ParkMeet m in _crew.Cast.Meets)
                    say = say ?? m.Say;
            _hud.Say(say);
            ParkPet pick = s.Find(_pick) ?? s.HostPet;
            bool many = s.Pets.Count > 2;
            _hud.Who(!many || pick == null ? null : "Rủ bé " + pick.PetName + " · chạm bé khác để đổi");
            _hud.Over.Tags.Pick(many && pick != null ? pick.N : -1);
            if ((_count -= Time.unscaledDeltaTime) > 0f) return;
            _count = 0.5f;
            _hud.Sub(_plan.Sub + (many ? " · " + s.Pets.Count + " bé" : ""));
        }

        private void Ask(MeetAct act)
        {
            ParkSession s = _crew.Session;
            if (s == null || !s.Online) return;
            ParkPet who = s.Find(_pick) ?? s.HostPet;
            if (who == null) return;
            _urge.Touch();
            s.Ask(who.N, (int)act);
        }

        // ------------------------------------------------------------------ chạm

        /// <summary>Chạm bé = bé đáp theo nết của mình (G111) + chọn bé đó để rủ; chạm cỏ = dắt bé đi; 2 ngón / chuột phải / lăn chuột = chỉnh góc nhìn như ở nhà.</summary>
        private void ReadInput()
        {
            PointerSample s = _input.Read();
            bool over = Ui.OverUi(s.Position);
            if (Mathf.Abs(s.Scroll) > 0.01f && !over)
            {
                _view.Wheel(s.Scroll);
                _wheelIdle = 0.4f;
            }
            else if (_wheelIdle > 0f && (_wheelIdle -= Time.unscaledDeltaTime) <= 0f) _view.CommitView();
            if (s.OrbitHeld && !over)
            {
                _view.OrbitDrag(s.OrbitDelta);
                _orbit = true;
            }
            else if (_orbit && !s.OrbitHeld)
            {
                _orbit = false;
                _view.CommitView();
            }
            if (!_two && s.Count >= 2 && !over && !Ui.OverUi(s.Second))
            {
                _two = true;
                _down = false;
                _view.BeginTwoFinger(s.Position, s.Second);
            }
            else if (_two && s.Count >= 2) _view.MoveTwoFinger(s.Position, s.Second);
            else if (_two)
            {
                _view.EndTwoFinger();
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
            ParkSession s = _crew.Session;
            int n = _crew.Hit(at, radius);
            if (n >= 0)
            {
                _crew.React(n);
                if (n != s.Me) _pick = n;
                return;
            }
            if (_crew.MyMeet != null || !_view.GroundPoint(at, out Vector3 ground)) return;
            _urge.Touch();
            _crew.Walk(ground.ToGround());
        }
    }
}
