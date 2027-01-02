using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using PawAI.Online;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Walk.View
{
    /// <summary>App soạn cho 1 lần ra công viên.</summary>
    public sealed class ParkPlanIn
    {
        public VisitGuest Mine;
        public IParkSource Source;

        /// <summary>Máy chủ không mở được công viên thì chơi với hàng xóm trong máy.</summary>
        public Func<IParkSource> Offline;
        public Func<NetTicket> Ticket;

        /// <summary>G114: hàng xóm của game này đã là bạn chưa / mời kết bạn (trả 1 câu báo). null = mục Bạn bè đang tắt.</summary>
        public Func<int, bool> Knows;
        public Func<int, string> Invite;
    }

    /// <summary>Kết quả 1 lần ra công viên (null = không vào được).</summary>
    public sealed class ParkTrip
    {
        /// <summary>Số lượt chơi trọn với bé khác, số chỗ khác nhau đã chơi.</summary>
        public int Plays, Spots;
    }

    /// <summary>
    /// Màn Công viên (GDD G108): vườn tạm dừng, cảnh công viên dựng ở chỗ xa vườn. Chạm bãi cỏ = bé đi tới, chạm chỗ chơi = bé ra chơi, chạm bé khác = rủ chơi / kết bạn.
    /// Ai đang ở đây, ai chơi với ai do <see cref="ParkSession"/> (máy chủ) báo; từng thân bé chạy theo <see cref="ParkBody"/> (C# thuần); lớp này lo hình, tiếng, camera, tay chạm.
    /// </summary>
    public sealed class ParkStage : MonoBehaviour
    {
        private static readonly Vector3 WorldPos = new Vector3(720f, 0f, 0f);   // cùng chỗ với màn đi dạo (không bao giờ mở cùng lúc)
        private const float TapMove = 22f, TapTime = 0.4f, GiveUp = 7f, SpotSeen = 11f, TagSeen = 24f, StayFor = 5f;
        private const float Hear = 13f, HelloNear = 2.1f, HelloAgain = 30f;

        /// <summary>1 bé đang ở công viên.</summary>
        private sealed class Guest
        {
            public ParkPet Card;
            public ParkBody Body;
            public PlayActor View;
            public float Yaw, Pitch, WasUp, Enjoy, Crouch, Still, Speed;
            public float HelloIn = 2.5f, SitAfter = 9f;   // G111
            public bool Arrived;
            public readonly Dictionary<int, float> Met = new Dictionary<int, float>();   // vừa chào bé nào, lúc nào
            public NVec2 Was;
        }

        private readonly Dictionary<int, Guest> _pets = new Dictionary<int, Guest>();
        private readonly Queue<ParkPet> _arriving = new Queue<ParkPet>();
        private readonly List<ParkMeet> _meets = new List<ParkMeet>();
        private readonly Dictionary<ParkMeet, ParkPlayInfo> _infos = new Dictionary<ParkMeet, ParkPlayInfo>();
        private readonly List<ParkBeat> _beats = new List<ParkBeat>();
        private readonly HashSet<int> _spotsPlayed = new HashSet<int>();
        private ServiceLocator _services;
        private ParkPlanIn _plan;
        private Action<ParkTrip> _onExit;
        private ParkSession _session;
        private WalkWorld _world;
        private WalkSkyView _sky;
        private GlowFx _glow;
        private ParkHud _hud;
        private ParkCamera _rig;
        private Camera _cam;
        private IPointerInput _input;
        private GameConfig _cfg;
        private GardenConfig _pace;
        private bool _ready, _leaving, _down, _dragging, _two, _camSaved, _taught, _wasOnline;
        private Vector2 _downPos, _lastPos;
        private double _downTime;
        private float _dpi = 1f, _pinch, _drops, _bubbles, _count;
        private int _picked = -1, _plays;
        private string _status;

        private Vector3 _camPos0;
        private Quaternion _camRot0;
        private float _fov0, _far0, _near0, _fogStart0, _fogEnd0;
        private bool _fog0;
        private FogMode _fogMode0;
        private Color _fogColor0, _camBg0;

        private Guest Me => _session != null && _pets.TryGetValue(_session.Me, out Guest g) ? g : null;

        public static ParkStage Enter(ServiceLocator services, ParkPlanIn plan, Action<ParkTrip> onExit)
        {
            var go = new GameObject("PawAI_Park");
            go.transform.position = WorldPos;
            var stage = go.AddComponent<ParkStage>();
            stage._services = services;
            stage._plan = plan;
            stage._onExit = onExit;
            stage.StartCoroutine(stage.Begin());
            return stage;
        }

        // ------------------------------------------------------------------ vào / ra

        private IEnumerator Begin()
        {
            _cfg = _services.Get<GameConfig>();
            _pace = _services.TryGet(out GardenConfig g) ? g : new GardenConfig();
            _hud = ParkHud.Create(transform);
            _hud.SetFade(0f, 0f, "");
            _hud.SetFade(1f, 0.45f, "");
            _hud.Home += () => Leave(null);
            HashSet<string> models = WalkWorld.AvailableModels(ParkScenery.ModelSlots);
            Task<WalkWorld.Prepared> job = Task.Run(() => WalkWorld.PreparePark(models));
            float waited = 0f;
            while (!job.IsCompleted || !_hud.Covered)
            {
                waited += Time.unscaledDeltaTime;
                if (waited > 0.7f) _hud.FadeText(_plan.Mine.Name + " đang ra công viên...");
                yield return null;
            }
            _world = job.IsFaulted || job.Result == null ? null : WalkWorld.Spawn(transform, job.Result);
            if (_world == null)
            {
                Debug.LogError("[PawAI] Dựng công viên lỗi: " + job.Exception);
                Leave("Chưa ra công viên được, thử lại sau nhé");
                yield break;
            }
            WalkScene scene = job.Result.Scene;
            RegisterSolids(scene);
            SetupCamera();
            _sky = WalkSkyView.Create(transform, scene, _cam, _services.TryGet(out DayCycle cycle) ? cycle : null, _services.TryGet(out WeatherService weather) ? weather : null, Feet);
            _glow = GlowFx.Create(transform, 700);
            _rig = new ParkCamera();
            _rig.Snap(ToScene(ParkPlan.Gate));
            ApplyCamera();
            _world.Refresh(_cam);
            _input = new LegacyPointerInput();
            _dpi = Screen.dpi > 0 ? Mathf.Max(1f, Screen.dpi / 160f) : 1f;
            HudEvents();
            Open(_plan.Source);
            float since = 0f;
            while (!_leaving && (Me == null || _arriving.Count > 0))
            {
                since += Time.unscaledDeltaTime;
                _session.Update(Time.unscaledDeltaTime);
                Arrive();
                if (since > 1.2f && !_session.Online) _hud.FadeText("Đang tìm xem ai đang ở công viên...");
                if (!_session.Online && _session.Live && since > GiveUp && _plan.Offline != null)
                {
                    Open(_plan.Offline());
                    _hud.Note("Chưa nối được với công viên chung, " + _plan.Mine.Name + " chơi với các bé hàng xóm nhé");
                }
                yield return null;
            }
            if (_leaving) yield break;
            _rig.Snap(ToScene(Me.Body.Pos));
            ApplyCamera();
            Sfx.Music(MusicId.Walk, 0.3f);
            Sfx.Ambience(true);
            yield return null;
            _ready = true;
            _hud.SetFade(0f, 0.9f, null);
            Me.View.Voice(VoiceMood.Happy, 0.45f);
            if (_session.Live || _plan.Source.Live == false) _hud.Note("Chạm bãi cỏ để dắt " + _plan.Mine.Name + " đi, chạm bé khác để rủ chơi");
        }

        private void Open(IParkSource source)
        {
            _session?.Leave();
            _session = new ParkSession(source, _plan.Ticket);
            _session.Entered += OnEntered;
            _session.Came += p => _arriving.Enqueue(p);
            _session.Went += Remove;
            _session.Moved += p =>
            {
                if (!_pets.TryGetValue(p.N, out Guest g)) return;
                var at = new NVec2(p.X, p.Z);
                if (NVec2.Distance(g.Body.Pos, at) > 5f) g.Body.Snap(at);   // mạng trễ lâu: kéo về đúng chỗ
                g.Body.WalkTo(new NVec2(p.Gx, p.Gz), p.Run);
            };
            _session.TookSpot += p =>
            {
                if (_pets.TryGetValue(p.N, out Guest g)) g.Body.TakeSpot(p.Spot, p.Seat);
            };
            _session.Said += (n, say) =>
            {
                _hud.Bubble(n, ParkPlan.Phrases[say]);
                if (_pets.TryGetValue(n, out Guest g)) g.View.Voice(VoiceMood.Talk, 0.35f);
            };
            _session.PlayBegan += BeginMeet;
            _session.PlayEnded += EndMeet;
            _session.Note += t => _hud.Note(t);
        }

        private void HudEvents()
        {
            _hud.Said += k => _session.Say(k);
            _hud.Place += GoSpot;
            _hud.Answered += yes => _session.Answer(yes);
            _hud.Asked += act =>
            {
                ParkPet p = _session.Find(_picked);
                if (p == null) return;
                _session.Ask(_picked, (int)act);
            };
            _hud.Befriend += () =>
            {
                ParkPet p = _session.Find(_picked);
                if (p != null && p.Bot && p.Who != null) _hud.Note(_plan.Invite(p.Who.Value));   // hàng xóm: kết bạn ngay trên máy
                else _session.Befriend(_picked);
            };
            _hud.Stop += () =>
            {
                Guest me = Me;
                if (me != null) Go(me.Body.Pos, false);
            };
        }

        /// <summary>Gốc cây, cột đèn, đài phun: báo cho bộ chuyển động để đầu, đuôi bé không thò qua.</summary>
        private void RegisterSolids(WalkScene scene)
        {
            const float height = 1.4f;
            var list = new List<Solid>(scene.Blockers.Count);
            foreach (System.Numerics.Vector3 b in scene.Blockers)
            {
                if (b.Z > 1.2f) continue;   // đài phun, ao, bạt nhún: thấp, bé chồm qua được
                Vector3 at = transform.TransformPoint(new Vector3(b.X, ParkMap.Height(b.X, b.Y) + 0.5f * height, b.Y));
                list.Add(Solid.Post(new System.Numerics.Vector3(at.x, at.y, at.z), b.Z * 0.8f, 0.5f * height));
            }
            MotionSolids.Set(list);
        }

        private void Leave(string why)
        {
            if (_leaving) return;
            _leaving = true;
            _hud.ClosePanels();
            _hud.Invite(null, 0f);
            _session?.Leave();
            StartCoroutine(Close(why));
        }

        private IEnumerator Close(string why)
        {
            if (why != null && _ready)
            {
                _hud.Note(why);
                yield return new WaitForSecondsRealtime(2.2f);
            }
            _hud.SetFade(1f, 0.7f, _world == null ? why : "Về tới vườn rồi");
            while (!_hud.Covered) yield return null;
            if (_world == null) yield return new WaitForSecondsRealtime(1.4f);
            _sky?.Restore();
            RestoreCamera();
            WalkFadeOut.Begin(0.8f);
            Action<ParkTrip> done = _onExit;
            _onExit = null;
            ParkTrip trip = Trip();
            Destroy(gameObject);
            done?.Invoke(trip);
        }

        /// <summary>Đóng ngay (trận đấu với bạn vừa mở): về vườn liền, khỏi chờ màn mờ.</summary>
        public void CloseNow()
        {
            _leaving = true;
            _session?.Leave();
            _sky?.Restore();
            RestoreCamera();
            Action<ParkTrip> done = _onExit;
            _onExit = null;
            ParkTrip trip = Trip();
            gameObject.SetActive(false);
            Destroy(gameObject);
            done?.Invoke(trip);
        }

        private ParkTrip Trip() => _ready ? new ParkTrip { Plays = _plays, Spots = _spotsPlayed.Count } : null;

        private void OnDestroy()
        {
            MotionSolids.Clear();
            _session?.Leave();
            RestoreCamera();
            Action<ParkTrip> done = _onExit;   // bị huỷ giữa chừng (tắt game...): vẫn trả về vườn
            _onExit = null;
            done?.Invoke(null);
        }

        private void SetupCamera()
        {
            _cam = Camera.main;
            if (_cam == null) return;
            _camSaved = true;
            _camPos0 = _cam.transform.position;
            _camRot0 = _cam.transform.rotation;
            _fov0 = _cam.fieldOfView;
            _far0 = _cam.farClipPlane;
            _near0 = _cam.nearClipPlane;
            _camBg0 = _cam.backgroundColor;
            _fog0 = RenderSettings.fog;
            _fogMode0 = RenderSettings.fogMode;
            _fogStart0 = RenderSettings.fogStartDistance;
            _fogEnd0 = RenderSettings.fogEndDistance;
            _fogColor0 = RenderSettings.fogColor;
            _cam.fieldOfView = ParkCamera.Fov;
            _cam.farClipPlane = 420f;
            _cam.nearClipPlane = 0.1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 300f;
        }

        private void RestoreCamera()
        {
            Shader.SetGlobalVector("_PawAINear", Vector4.zero);
            if (!_camSaved) return;
            _camSaved = false;
            RenderSettings.fog = _fog0;
            RenderSettings.fogMode = _fogMode0;
            RenderSettings.fogStartDistance = _fogStart0;
            RenderSettings.fogEndDistance = _fogEnd0;
            RenderSettings.fogColor = _fogColor0;
            if (_cam == null) return;
            _cam.transform.SetPositionAndRotation(_camPos0, _camRot0);
            _cam.fieldOfView = _fov0;
            _cam.farClipPlane = _far0;
            _cam.nearClipPlane = _near0;
            _cam.backgroundColor = _camBg0;
        }

        // ------------------------------------------------------------------ các bé ra vào

        private void OnEntered()
        {
            foreach (ParkMeet m in _meets.ToArray()) m.End();
            _meets.Clear();
            _infos.Clear();
            _arriving.Clear();
            foreach (Guest g in _pets.Values) Destroy(g.View.Root.gameObject);
            _pets.Clear();
            _hud.ClearPets();
            _picked = -1;
            _wasOnline = true;
            ParkPet me = _session.Mine;
            if (me != null) Spawn(me);
            foreach (ParkPet p in _session.Pets)
                if (p != me) _arriving.Enqueue(p);   // mỗi khung hình dựng 1 bé cho khỏi khựng
        }

        private void Arrive()
        {
            if (_arriving.Count == 0) return;
            ParkPet p = _arriving.Dequeue();
            if (_session.Find(p.N) != p) return;   // về mất rồi
            Spawn(p);
            ParkPlayInfo play = _session.PlayOf(p.N);
            if (play != null) BeginMeet(play);   // đang chơi dở với bé khác (đủ 2 bé mới bắt đầu)
        }

        private void Spawn(ParkPet p)
        {
            Remove(p.N);
            bool mine = p.N == _session.Me;
            var look = new ParkLook(p);
            PetWays ways = ParkCards.WaysOf(p);   // G111: theo thẻ máy chủ gửi, mọi máy tính ra cùng 1 cách chơi
            VisitGuest who = mine ? _plan.Mine : new VisitGuest
            {
                Name = p.PetName, Dna = look.Dna, Look = BotPlayers.LookFor(look.Stage, look.Form, _cfg.Evolution), Accessory = look.Accessory, Stage = look.Stage, Ways = ways,
            };
            var g = new Guest
            {
                Card = p,
                Body = new ParkBody(new NVec2(p.X, p.Z), PlayActor.Pace(_pace, who.Stage, false, ways), PlayActor.Pace(_pace, who.Stage, true, ways)) { Ways = ways },
                View = PlayActor.Create(transform, "ParkPet" + p.N, who, _cam, at => ParkMap.Ground(ToPlan(at)), mine ? 1f : 0.6f),
            };
            _pets[p.N] = g;
            if (g.View.Manner != null) g.SitAfter = 9f / Mathf.Pow(g.View.Manner.Rest, 1.6f);   // bé lười đứng chút là ngồi, bé hiếu động đứng hoài
            if (p.Spot >= 0) g.Body.BeAtSpot(p.Spot, p.Seat, 1f + p.N);
            else if (Math.Abs(p.X - p.Gx) + Math.Abs(p.Z - p.Gz) > 0.1f) g.Body.WalkTo(new NVec2(p.Gx, p.Gz), p.Run);
            g.Was = g.Body.Pos;
            _hud.AddPet(p.N, mine ? null : p.PetName + " · " + p.Name, p.Friend || Knows(p));   // là hàng xóm của game thì thẻ của bé ghi rõ
            Show(g, 0f);
        }

        private bool Knows(ParkPet p) => p.Bot && p.Who != null && _plan.Knows != null && _plan.Knows(p.Who.Value);

        private void Remove(int n)
        {
            if (!_pets.TryGetValue(n, out Guest g)) return;
            g.Body.Meet?.End();
            _pets.Remove(n);
            _hud.RemovePet(n);
            if (_picked == n && _hud.CardOpen) _hud.ClosePanels();
            _glow?.Burst(g.View.Root.position + Vector3.up * 0.4f, GlowFx.Hdr(new Color(1f, 0.93f, 0.7f), 1.1f), 12, 1.1f, 0.07f, 0.6f);
            Destroy(g.View.Root.gameObject);
        }

        private void BeginMeet(ParkPlayInfo i)
        {
            if (!_pets.TryGetValue(i.A, out Guest a) || !_pets.TryGetValue(i.B, out Guest b) || _infos.ContainsValue(i)) return;
            if (NVec2.Distance(a.Body.Pos, new NVec2(i.Ax, i.Az)) > 6f) a.Body.Snap(new NVec2(i.Ax, i.Az));
            if (NVec2.Distance(b.Body.Pos, new NVec2(i.Bx, i.Bz)) > 6f) b.Body.Snap(new NVec2(i.Bx, i.Bz));
            a.Body.Reach = a.View.Reach;
            b.Body.Reach = b.View.Reach;
            var m = new ParkMeet(a.Body, b.Body, a.Card.PetName, b.Card.PetName, (MeetAct)i.Act, i.Ground, i.Bond, i.Seed);
            _meets.Add(m);
            _infos[m] = i;
        }

        private void EndMeet(ParkPlayInfo i)
        {
            foreach (ParkMeet m in _meets)
                if (_infos[m] == i) m.End();
        }

        // ------------------------------------------------------------------ mỗi khung hình

        private void Update()
        {
            if (!_ready) return;
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            if (!_leaving)
            {
                _session.Update(Time.unscaledDeltaTime);
                Arrive();
                if (_session.SentHome) Leave("Bé đứng chơi lâu quá rồi, mình về nhà nghỉ nhé");
                ReadInput();
            }
            Meets(dt);
            foreach (Guest g in _pets.Values)
            {
                _beats.Clear();
                if (g.Body.Meet == null) g.Body.Tick(dt, _beats);
                Show(g, dt);
                foreach (ParkBeat b in _beats) Beat(g, b);
                Hello(g, dt);
            }
            Guest me = Me;
            if (me != null)
            {
                int spot = me.Body.Spot;
                if (spot >= 0 && me.Body.SpotTime > StayFor) _spotsPlayed.Add(spot);
                ParkMeet with = me.Body.Meet;
                _rig.Tick(ToScene(with == null || with.Gathering ? me.Body.Pos : (with.A.Pos + with.B.Pos) * 0.5f), dt);
            }
            ApplyCamera();
            Water(dt);
            if (!_leaving) Hud(me);
        }

        private void Meets(float dt)
        {
            for (int i = _meets.Count - 1; i >= 0; i--)
            {
                ParkMeet m = _meets[i];
                m.Update(dt);
                while (m.TryBeat(out MeetBeat b)) ViewOf(b.Who == 0 ? m.A : m.B)?.Play(b);
                if (!m.Over) continue;
                _meets.RemoveAt(i);
                ParkPlayInfo info = _infos[m];
                _infos.Remove(m);
                Guest me = Me;
                if (me == null || (me.Body != m.A && me.Body != m.B)) continue;
                if (m.Played) _plays++;
                if (_session.PlayOf(_session.Me) == info) _session.Finished(info, me.Body.Pos);
            }
        }

        private PlayActor ViewOf(ParkBody b)
        {
            foreach (Guest g in _pets.Values)
                if (g.Body == b) return g.View;
            return null;
        }

        private void LateUpdate()
        {
            if (!_ready) return;
            // vườn (đang dừng) vẫn đẩy giá trị chung cho shader mỗi khung hình: đè lại theo công viên
            Vector3 f = Feet();
            Shader.SetGlobalVector("_PawAIPet", new Vector4(f.x, f.y, f.z, 0.55f));
            Shader.SetGlobalVector("_PawAISee", new Vector4(f.x, f.y + 0.3f, f.z, GardenScenery.SeeRadius));
            Shader.SetGlobalVector("_PawAIRipple", Vector4.zero);
            if (_cam == null) return;
            Vector3 c = _cam.transform.position;
            Shader.SetGlobalVector("_PawAINear", new Vector4(c.x, c.y, c.z, WalkCamera.Part));
            foreach (KeyValuePair<int, Guest> p in _pets) _hud.PlacePet(p.Key, _cam, p.Value.View.Avatar.HeadTop, TagSeen);
            Guest me = Me;
            for (int i = 0; i < ParkPlan.Spots.Length; i++)
            {
                bool near = me != null && me.Body.Meet == null && me.Card.Spot != i && NVec2.Distance(me.Body.Pos, ParkPlan.Spots[i]) < SpotSeen;
                _hud.PlaceSpot(i, _cam, transform.TransformPoint(ToScene(ParkPlan.Spots[i]) + Vector3.up * SpotTop[i]), near);
            }
        }

        private static readonly float[] SpotTop = { 2.1f, 0.75f, 1f, 2.75f, 0.5f, 1.75f, 0.7f, 1.7f };

        private void Hud(Guest me)
        {
            int inviter = _session.Inviter;
            ParkPet from = _session.Find(inviter);
            _hud.Invite(from == null ? null : "Bé " + from.PetName + " rủ chơi " + VisitHud.NameOf((MeetAct)_session.InviteAct).ToLowerInvariant(), _session.InviteLeft / (float)ParkPlan.AskSeconds);
            ParkMeet with = me?.Body.Meet;
            ParkPet asked = _session.Find(_session.Asked);
            _hud.Tell(with != null ? with.Say : asked != null ? "Đã rủ bé " + asked.PetName + ", chờ trả lời..." : null, with != null);
            if (!_session.Online && _wasOnline) _hud.Note("Mất kết nối, đang nối lại...");
            _wasOnline = _session.Online;
            if ((_count -= Time.unscaledDeltaTime) > 0f) return;
            _count = 0.5f;
            int people = _session.People, bots = _session.Pets.Count - people;
            _status = !_session.Online ? "Đang nối lại..." : !_session.Live ? "Chơi một mình · " + bots + " bé hàng xóm"
                : people > 1 ? people + " người đang ở đây" + (bots > 0 ? " · " + bots + " hàng xóm" : "") : "Chưa có ai tới" + (bots > 0 ? " · " + bots + " bé hàng xóm" : "");
            _hud.Status(_status);
            for (int i = 0; i < ParkPlan.Spots.Length; i++)
            {
                int n = 0;
                foreach (ParkPet p in _session.Pets)
                    if (p.Spot == i) n++;
                _hud.SpotCount(i, n);
            }
        }

        // ------------------------------------------------------------------ hình 1 bé

        private static Vector3 ToScene(NVec2 p) => new Vector3(p.X, ParkMap.Height(p), p.Y);
        private NVec2 ToPlan(Vector3 world)
        {
            Vector3 l = transform.InverseTransformPoint(world);
            return new NVec2(l.x, l.z);
        }

        private Vector3 Feet()
        {
            Guest me = Me;
            return me != null ? me.View.Root.position : transform.TransformPoint(ToScene(ParkPlan.Gate));
        }

        private void Show(Guest g, float dt)
        {
            ParkBody b = g.Body;
            PlayActor v = g.View;
            NVec2 f = b.Face - b.Pos;
            bool now = dt <= 0f;
            if (f.LengthSquared() > 1e-4f)
            {
                float want = Mathf.Atan2(f.X, f.Y) * Mathf.Rad2Deg + (v.Turned ? 180f : 0f);
                g.Yaw = now ? want : Mathf.LerpAngle(g.Yaw, want, 1f - Mathf.Exp(-(b.Anim == ParkAnim.Run ? 12f : 8f) * dt));
            }
            // thang, máng trượt: thân nghiêng theo dốc
            float flat = NVec2.Distance(b.Pos, g.Was), rise = b.Up - g.WasUp, tilt = 0f;
            if (b.Spot == (int)ParkSpotKind.Slide && flat > 1e-4f && b.Up > 0.05f) tilt = Mathf.Clamp(-Mathf.Atan2(rise, flat) * Mathf.Rad2Deg, -42f, 42f);
            g.Pitch = now ? 0f : Mathf.Lerp(g.Pitch, tilt, 1f - Mathf.Exp(-9f * dt));
            g.Was = b.Pos;
            g.WasUp = b.Up;
            v.Root.localPosition = ToScene(b.Pos) + Vector3.up * b.Up;
            v.Root.localRotation = Quaternion.Euler(g.Pitch, g.Yaw, 0f);
            float speed = now ? 0f : flat / dt;
            g.Speed = Mathf.Lerp(g.Speed, speed, now ? 1f : 1f - Mathf.Exp(-14f * dt));

            ParkAnim anim = b.Anim;
            bool walks = anim == ParkAnim.Walk || anim == ParkAnim.Run, moving = walks && g.Speed > 0.06f;
            g.Still = anim == ParkAnim.Stand && b.Meet == null && b.Spot < 0 ? g.Still + dt : 0f;
            v.Avatar.SetPose(anim == ParkAnim.Lie ? AvatarPose.Sleep : !moving ? AvatarPose.Idle : anim == ParkAnim.Run ? AvatarPose.Run : AvatarPose.Walk);
            v.Avatar.SetMoveSpeed(moving ? g.Speed : 0f);
            MeetPet meet = b.Meet != null && !b.Meet.Gathering ? b.Meet.PetOf(b) : null;
            bool lie = anim == ParkAnim.Lie;
            g.Enjoy = Mathf.MoveTowards(g.Enjoy, meet != null ? meet.Enjoy : 0f, dt * 3f);
            g.Crouch = Mathf.MoveTowards(g.Crouch, anim == ParkAnim.Crouch ? 0.75f : 0f, dt * 3f);
            if (moving) v.Hush();
            v.Avatar.SetPetted(Mathf.Max(g.Enjoy, v.Glad));
            v.Avatar.SetLook(v.Look(g.Enjoy, lie, moving));
            v.Avatar.LookAt(lie || g.Enjoy > 0.3f || v.Turned ? (Vector3?)null : LookFrom(g));
            if (v.Full != null)
            {
                if (moving && v.Floored) v.Full.GetUp();
                v.Full.SetProwl(g.Crouch);
                v.Full.SetHeld(sit: anim == ParkAnim.Sit || g.Still > g.SitAfter && !v.Busy ? 1f : 0f, belly: anim == ParkAnim.Belly ? 1f : 0f);
            }
            v.Tick(dt);
            if (_cam != null && g != Me)
            {
                float d = Vector3.Distance(_cam.transform.position, v.Root.position);
                v.Loud = Mathf.Clamp01(1f - (d - 5f) / Hear);
                v.Steps.Volume = 0.6f * v.Loud;
            }
            if (_sky != null) v.Steps.Wet = _sky.Wetness;
            if (!moving && anim == ParkAnim.Stand && !v.Busy) v.Measure(1f - Mathf.Exp(-3f * dt));
        }

        /// <summary>Bé nhìn bé đang chơi cùng, không thì nhìn bé gần nhất đang ở trước mặt.</summary>
        private Vector3? LookFrom(Guest g)
        {
            if (g.Body.Meet != null) return ViewOf(g.Body.Meet.A == g.Body ? g.Body.Meet.B : g.Body.Meet.A)?.Avatar.HeadTop;
            if (g.Body.Spot >= 0 || g.Body.Moving) return null;
            if (g == Me && _cam != null && g.View.Glancing) return _cam.transform.position;   // bé quấn chủ hay ngoái nhìn bạn
            Guest best = null;
            float near = 5f;
            foreach (Guest o in _pets.Values)
            {
                if (o == g) continue;
                float d = NVec2.Distance(o.Body.Pos, g.Body.Pos);
                if (d >= near || d < 0.3f) continue;
                near = d;
                best = o;
            }
            return best?.View.Avatar.HeadTop;
        }

        /// <summary>
        /// G111: mới tới thì làm nết riêng "thấy bạn tới" (nếu có); đang đứng rảnh mà có bé lại gần thì mỗi bé đáp một kiểu: bé dạn nhảy mừng, bé nhát lùi lại,
        /// bé kiêu quay lưng liếm lông. Mỗi cặp nửa phút một lần. Chỉ là cử chỉ nhìn cho vui nên không gửi qua mạng.
        /// </summary>
        private void Hello(Guest g, float dt)
        {
            bool free = g.Body.Meet == null && g.Body.Spot < 0 && !g.Body.Moving && g.Body.Anim == ParkAnim.Stand && !g.View.Busy && !g.View.Floored;
            if (!free) return;
            if ((g.HelloIn -= dt) > 0f) return;
            g.HelloIn = 0.3f;
            if (!g.Arrived)
            {
                g.Arrived = true;
                if (g.View.Quirk(RitualCue.Arrive)) return;
            }
            if (g.View.Manner == null) return;
            foreach (KeyValuePair<int, Guest> p in _pets)
            {
                Guest o = p.Value;
                if (o == g || o.Body.Meet != null || o.Body.Spot >= 0 || NVec2.Distance(o.Body.Pos, g.Body.Pos) > HelloNear) continue;
                if (g.Met.TryGetValue(p.Key, out float at) && Time.time < at + HelloAgain) continue;
                g.Met[p.Key] = Time.time;
                g.Body.TurnTo(o.Body.Pos);
                g.View.React();
                g.HelloIn = 1.5f;
                return;
            }
        }

        /// <summary>Cử chỉ ở các chỗ chơi.</summary>
        private void Beat(Guest g, ParkBeat beat)
        {
            PlayActor v = g.View;
            Vector3 front = v.Root.position + v.Root.forward * (v.Reach + 0.1f);
            switch (beat)
            {
                case ParkBeat.Bat:
                    v.Emote(PetEmote.PawBat, 0.6f);
                    if (g.Body.Spot == (int)ParkSpotKind.Bubbles)
                    {
                        v.Sound(SoundId.Bubble, 0.3f);
                        _glow.Burst(front + Vector3.up * 0.6f, new Color(0.75f, 0.9f, 1f, 1f), 8, 0.7f, 0.035f, 0.35f);
                    }
                    break;
                case ParkBeat.Drink:
                    v.Emote(PetEmote.Lap, 0.6f);
                    v.Sound(SoundId.LapOne, 0.3f);
                    break;
                case ParkBeat.Shake:
                    v.Emote(PetEmote.ShakeOff, 0.8f);
                    v.Sound(SoundId.ShakeWater, 0.3f);
                    Drops(v.Root.position + Vector3.up * 0.45f, 12, 1.5f);
                    break;
                case ParkBeat.Dig:
                    v.Emote(UnityEngine.Random.value < 0.5f ? PetEmote.SwipeLeft : PetEmote.SwipeRight, 0.36f);
                    v.Sound(SoundId.Dig, 0.25f);
                    for (int i = 0; i < 7; i++)
                        _glow.Emit(new Glow
                        {
                            Pos = front + Vector3.up * 0.1f, Vel = -v.Root.forward * UnityEngine.Random.Range(0.3f, 1.2f) + v.Root.right * UnityEngine.Random.Range(-0.7f, 0.7f) + Vector3.up * UnityEngine.Random.Range(1f, 2f),
                            Color = new Color(0.83f, 0.68f, 0.42f, 1f), EndColor = new Color(0.83f, 0.68f, 0.42f, 0f), Size = 0.05f, EndSize = 0.03f, Life = 0.6f, Gravity = 6f, Opacity = 0.95f, Shape = GlowShape.Dot,
                        });
                    break;
                case ParkBeat.Sniff:
                    v.Sound(SoundId.Sniff, 0.3f);
                    break;
                case ParkBeat.Roll:
                    v.Trick(TrickKind.Roll);
                    v.Sound(SoundId.LandSoft, 0.35f);
                    break;
                case ParkBeat.Bounce:
                    v.Full?.PlayLeap(0.85f);
                    v.Sound(SoundId.Boing, 0.16f);
                    break;
                case ParkBeat.Spin:
                    v.Trick(TrickKind.Spin);
                    v.Voice(VoiceMood.Happy, 0.3f);
                    break;
                case ParkBeat.Flip:
                    v.Trick(TrickKind.Jump);
                    v.Voice(VoiceMood.Happy, 0.3f);
                    break;
                case ParkBeat.Look:
                    v.Voice(VoiceMood.Ask, 0.3f);
                    break;
                case ParkBeat.Whoosh:
                    v.Sound(SoundId.WhooshQuick, 0.3f);
                    v.Voice(VoiceMood.Surprise, 0.25f);
                    break;
                case ParkBeat.Hop:
                    v.Avatar.PlayHop();
                    break;
                case ParkBeat.Call:
                    v.Avatar.PlayCry();
                    v.Voice(VoiceMood.Talk, 0.35f);
                    break;
                case ParkBeat.Scratch:
                    v.Emote(UnityEngine.Random.value < 0.5f ? PetEmote.SwipeLeft : PetEmote.SwipeRight, 0.38f);
                    v.Sound(SoundId.Scratch, 0.28f);
                    break;
                case ParkBeat.Yawn:
                    v.Avatar.PlayYawn();
                    v.Voice(VoiceMood.Sleepy, 0.3f);
                    break;
                case ParkBeat.Purr:
                    v.Fx.Hearts(1);
                    break;
                case ParkBeat.Splash:
                    v.Sound(SoundId.SplashSmall, 0.3f);
                    Drops(front + Vector3.up * 0.25f, 9, 1.3f);
                    break;
            }
        }

        // ------------------------------------------------------------------ nước, bong bóng

        private static readonly Color Water0 = new Color(0.72f, 0.88f, 0.95f, 0.9f), Water1 = new Color(0.72f, 0.88f, 0.95f, 0f);

        private void Drops(Vector3 at, int count, float speed)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 d = UnityEngine.Random.insideUnitSphere;
                _glow.Emit(new Glow
                {
                    Pos = at, Vel = new Vector3(d.x, 0.6f + 0.5f * Mathf.Abs(d.y), d.z) * speed, Color = Water0, EndColor = Water1, Size = 0.045f, EndSize = 0.03f, Life = 0.55f, Gravity = 7f, Opacity = 0.7f,
                    Shape = GlowShape.Dot, Facing = GlowFacing.Velocity, Stretch = 1.8f,
                });
            }
        }

        /// <summary>Tia nước đài phun (2 tầng) + bong bóng xà phòng bay lên từ máy thổi.</summary>
        private void Water(float dt)
        {
            _drops += dt * 62f;
            while (_drops >= 1f)
            {
                _drops -= 1f;
                bool top = UnityEngine.Random.value < 0.45f;
                int jet = UnityEngine.Random.Range(0, top ? 6 : 8);
                float a = (jet + (top ? 0f : 0.5f)) / (top ? 6f : 8f) * 2f * Mathf.PI, r = top ? 0.3f : 0.8f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                _glow.Emit(new Glow
                {
                    Pos = transform.position + dir * r + Vector3.up * (top ? 1.55f : 1.09f), Vel = dir * (top ? 0.62f : 0.85f) * UnityEngine.Random.Range(0.94f, 1.06f) + Vector3.up * (top ? 1.25f : 1.05f),
                    Color = Water0, EndColor = new Color(0.8f, 0.93f, 0.98f, 0.35f), Size = 0.05f, EndSize = 0.07f, Life = top ? 0.56f : 0.7f, Gravity = 6.2f, Opacity = 0.6f, Shape = GlowShape.Dot,
                    Facing = GlowFacing.Velocity, Stretch = 2.6f,
                });
            }
            _bubbles += dt * 3.4f;
            while (_bubbles >= 1f)
            {
                _bubbles -= 1f;
                Vector3 at = transform.TransformPoint(ToScene(ParkPlan.Spots[(int)ParkSpotKind.Bubbles]) + Vector3.up * 1.35f);
                float hue = UnityEngine.Random.value, size = UnityEngine.Random.Range(0.1f, 0.24f);
                Color c = Color.Lerp(new Color(0.65f, 0.9f, 1f, 0.75f), new Color(1f, 0.75f, 0.95f, 0.75f), hue);
                _glow.Emit(new Glow
                {
                    Pos = at, Vel = new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), UnityEngine.Random.Range(0.25f, 0.6f), UnityEngine.Random.Range(-0.6f, 0.2f)), Color = c, EndColor = new Color(c.r, c.g, c.b, 0f),
                    Size = size, EndSize = size * 1.15f, Life = UnityEngine.Random.Range(2.5f, 4.5f), Drag = 0.25f, Gravity = -0.06f, FadeIn = 0.08f, Opacity = 0.15f, Shape = GlowShape.Halo,
                });
            }
        }

        private void ApplyCamera()
        {
            if (_cam == null) return;
            Vector3 p = transform.TransformPoint(_rig.Position), l = transform.TransformPoint(_rig.Look);
            _cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(l - p, Vector3.up));
        }

        // ------------------------------------------------------------------ tay chạm

        private void ReadInput()
        {
            PointerSample s = _input.Read();
            bool over = s.Phase == PointerPhase.Began && Ui.OverUi(s.Position);
            if (s.OrbitHeld) _rig.Drag(s.OrbitDelta.x / _dpi, s.OrbitDelta.y / _dpi);
            if (Mathf.Abs(s.Scroll) > 0.01f && !Ui.OverUi(s.Position)) _rig.Pinch(Mathf.Pow(1.12f, Mathf.Clamp(s.Scroll, -4f, 4f)));
            if (s.Count >= 2)
            {
                float d = Mathf.Max(1f, (s.Position - s.Second).magnitude);
                if (_two) _rig.Pinch(d / _pinch);
                _two = true;
                _down = false;
                _pinch = d;
                return;
            }
            if (_two)
            {
                if (s.Count == 0) _two = false;   // nhấc 1 ngón trước: ngón còn lại không bị coi là chạm
                return;
            }
            switch (s.Phase)
            {
                case PointerPhase.Began:
                    if (over) return;
                    _down = true;
                    _dragging = false;
                    _downPos = _lastPos = s.Position;
                    _downTime = s.Time;
                    break;
                case PointerPhase.Moved:
                    if (!_down) return;
                    if (!_dragging && (s.Position - _downPos).magnitude > TapMove * _dpi) _dragging = true;
                    if (_dragging)
                    {
                        Vector2 d = (s.Position - _lastPos) / _dpi;
                        _rig.Drag(d.x, d.y);
                    }
                    _lastPos = s.Position;
                    break;
                case PointerPhase.Ended:
                    if (!_down) return;
                    _down = false;
                    if (!_dragging && s.Time - _downTime < TapTime) Tap(s.Position);
                    break;
            }
        }

        private void Tap(Vector2 screen)
        {
            Guest me = Me;
            if (me == null) return;
            if (_hud.PanelOpen)   // chạm ra ngoài bảng = đóng bảng
            {
                _hud.ClosePanels();
                return;
            }
            Guest hit = null;
            float near = float.PositiveInfinity;
            foreach (Guest g in _pets.Values)
            {
                float d = g.View.Touch(screen, 44f * _dpi);
                if (d >= near) continue;
                near = d;
                hit = g;
            }
            if (hit == me)
            {
                if (me.Body.Anim == ParkAnim.Stand && me.Body.Meet == null && !me.View.Busy)
                {
                    me.View.React();
                    return;
                }
                me.View.Fx.Hearts(1);
                me.View.Voice(VoiceMood.Happy, 0.35f);
                return;
            }
            ParkMeet with = me.Body.Meet;
            if (hit != null)
            {
                if (with != null && with.A != hit.Body && with.B != hit.Body) return;   // đang chơi với bé khác: bấm Nghỉ chơi trước đã
                Pick(hit);
                return;
            }
            if (with != null || _cam == null) return;
            Ray ray = _cam.ScreenPointToRay(screen);
            Vector3 o = transform.InverseTransformPoint(ray.origin), dir = ray.direction;
            if (dir.y > -0.02f) return;
            Vector3 at = o + dir * (o.y / -dir.y);   // bãi cỏ công viên phẳng ở độ cao 0
            var p = new NVec2(at.x, at.z);
            if (p.Length() > ParkPlan.Radius + 2.5f) return;
            for (int i = 0; i < ParkPlan.Spots.Length; i++)
                if (NVec2.Distance(p, ParkPlan.Spots[i]) < SpotTouch[i])
                {
                    GoSpot(i);
                    return;
                }
            p = ParkMap.Stand(ParkPlan.Clamp(p.X, p.Y));
            Go(p, NVec2.Distance(p, me.Body.Pos) > 4.5f);
            Color gold = GlowFx.Hdr(new Color(1f, 0.9f, 0.6f), 0.9f);
            _glow.Ring(transform.TransformPoint(ToScene(p) + Vector3.up * 0.06f), gold, 0.15f, 0.5f, 0.5f, true);
        }

        private static readonly float[] SpotTouch = { 2.3f, 2f, 1.7f, 1.6f, 3.6f, 1.4f, 1.5f, 0.9f };

        private void Pick(Guest g)
        {
            ParkPet p = g.Card;
            _picked = p.N;
            _hud.ShowCard(new ParkCard
            {
                Title = "Rủ bé " + p.PetName + " chơi gì?",
                Sub = p.Bot ? "Bé của " + p.Name + " · hàng xóm của game" + (Knows(p) ? ", đã là bạn" : "") : p.Friend ? "Bé của " + p.Name + " · đã là bạn" : "Bé của " + p.Name,
                Friend = p.Bot ? p.Who != null && _plan.Invite != null && !Knows(p) ? "Kết bạn với " + p.Name : null
                       : !p.Friend && _session.Live ? "Kết bạn với " + p.Name : null,
            });
        }

        private void Go(NVec2 to, bool run)
        {
            Guest me = Me;
            if (me == null || !_session.Online) return;
            NVec2 from = me.Body.Pos;
            me.Body.WalkTo(to, run);
            _session.Go(from, to, run);
        }

        private void GoSpot(int spot)
        {
            Guest me = Me;
            if (me == null || me.Body.Meet != null || me.Card.Spot == spot) return;
            _session.Use(spot);
            if (_taught) return;
            _taught = true;
            _hud.Note(_plan.Mine.Name + " ra " + ParkPlan.SpotNames[spot].ToLowerInvariant() + " chơi. Chạm bãi cỏ khi muốn đi chỗ khác");
        }
    }
}
