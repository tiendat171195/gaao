using System;
using System.Collections.Generic;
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
    /// <summary>
    /// Các bé đang ở trong 1 vườn có khách (G116): nghe phiên vườn (<see cref="ParkSession"/>: ai tới, ai đi, ai chơi với ai) → thân bé + buổi chơi (<see cref="YardCast"/>, C# thuần)
    /// → hình, tiếng, bàn cờ trên đất, bảng tên, mây suy nghĩ. Dùng chung cho lúc qua nhà bạn (<see cref="YardVisit"/>) và lúc ngồi nhà tiếp khách (<see cref="YardHost"/>).
    /// </summary>
    public sealed class YardCrew
    {
        private const float TagSeen = 30f;

        private sealed class Guest : PetPuppet
        {
            public int N;
            public ParkPet Card;

            /// <summary>Hình dựng riêng cho bé này (bé thật trong vườn nhà thì không: hình mượn của PetController).</summary>
            public bool Own;
            public Color Eye;
        }

        private readonly Transform _root;
        private readonly Camera _cam;
        private readonly GardenConfig _pace;
        private readonly GameConfig _cfg;
        private readonly YardOverlay _over;
        private readonly GardenGateView _gate;
        private readonly BoardView _board;
        private readonly Dictionary<int, Guest> _pets = new Dictionary<int, Guest>();
        private readonly Queue<ParkPet> _arriving = new Queue<ParkPet>();
        private ParkSession _session;

        private MeetIdea _idea;
        private PetThought _thought;
        private string _ideaWords, _speech;
        private bool _ideaBusy;
        private float _chosenT, _speechT;

        public YardCrew(Transform root, GardenScene garden, GardenConfig pace, GameConfig cfg, YardOverlay over) : this(root, garden.Camera, MapOf(garden), garden.Gate, pace, cfg, over) { }

        public YardCrew(Transform root, Camera cam, YardMap map, GardenGateView gate, GardenConfig pace, GameConfig cfg, YardOverlay over)
        {
            _root = root;
            _cam = cam;
            _pace = pace;
            _cfg = cfg;
            _over = over;
            _gate = gate;
            _board = BoardView.Create(root);
            Cast = new YardCast(map.Grid) { Mine = n => _session != null && n == _session.Me, Auto = IsAuto, Decided = (play, moves) => _session?.Decided(InfoOf(play.Seed), moves) };
            Cast.Began += OnBegan;
            Cast.Ended += OnEnded;
            Cast.Beat += OnBeat;
        }

        private static YardMap MapOf(GardenScene g)
        {
            SceneryPlan plan = g.Scenery != null ? g.Scenery.Plan : null;
            return new YardMap(g.Layout, GardenGround.Terrain, plan?.Trees, plan?.HideBushes);
        }

        public YardCast Cast { get; }
        public ParkSession Session => _session;

        /// <summary>Hình bé nhà mình (đủ hơn thẻ gửi lên máy chủ).</summary>
        public Func<VisitGuest> MyLook { get; set; }

        /// <summary>Đang ở vườn nhà mình: mượn bé thật vào chơi (giây tối đa) → hình của bé, null = bé đang bận. Khách qua nhà bạn thì để null, bé mình dựng như mọi bé.</summary>
        public Func<float, PlayActor> Borrow { get; set; }
        public Action GiveBack { get; set; }

        /// <summary>Ở vườn nhà mình: bé thật đang đứng đâu, nhìn đâu.</summary>
        public Func<Transform> RealPet { get; set; }

        /// <summary>Chạm trúng 1 bé khách (chỉ ở vườn nhà mình, tay chạm do vườn lo; ở nhà bạn thì hỏi <see cref="Hit"/>).</summary>
        public Action<int> Tapped { get; set; }

        /// <summary>Bé mình vừa chơi TRỌN 1 trò với bé này.</summary>
        public event Action<MeetAct, ParkPet> Played;

        /// <summary>Bé mình vừa vào 1 ván cờ: (ván, bé mình bên nào, tên bé kia). App nối bộ não AI vào.</summary>
        public event Action<ParkMeet, int, string> BoardBegan;

        public ParkMeet MyMeet => Me?.Body.Meet;

        private Guest Me => _session != null && _pets.TryGetValue(_session.Me, out Guest g) ? g : null;

        public int Count => _pets.Count;

        /// <summary>Chỗ bé mình đang đứng (trong cảnh).</summary>
        public Vector3? MyFeet => Me?.View != null ? Me.View.Root.position : Me != null ? Me.Body.Pos.ToGarden() : (Vector3?)null;
        public NVec2? MySpot => Me?.Body.Pos;
        public bool MoverIdle => Me != null && Me.Body.Meet == null && !Me.Body.Moving;

        private bool IsAuto(int n) => _pets.TryGetValue(n, out Guest g) && (g.Card.Bot || g.Card.Host && g.Card.Away);

        private ParkPlayInfo InfoOf(int seed)
        {
            foreach (ParkPlayInfo p in _session.Plays)
                if (p.Seed == seed) return p;
            return null;
        }

        // ------------------------------------------------------------------ phiên

        public void Open(ParkSession session)
        {
            Shut();
            _session = session;
            session.Entered += OnEntered;
            session.Came += p => _arriving.Enqueue(p);
            session.Went += n => Remove(n, true);
            session.Moved += p =>
            {
                if (!_pets.TryGetValue(p.N, out Guest g)) return;
                var at = new NVec2(p.X, p.Z);
                if (NVec2.Distance(g.Body.Pos, at) > 5f) g.Body.Snap(at);   // mạng trễ lâu: kéo về đúng chỗ
                g.Body.WalkTo(new NVec2(p.Gx, p.Gz), p.Run);
            };
            session.PlayBegan += Begin;
            session.PlayEnded += i => Cast.End(i.A, i.B, i.Seed);
            session.BoardMoved += (i, moves) => Cast.Heard(i.Seed, moves);
        }

        /// <summary>Thôi phiên đang mở (đi chỗ khác, mất kết nối): dọn hết các bé khách.</summary>
        public void Shut()
        {
            if (_session == null) return;
            _session.Leave();
            Wipe();
            _session = null;
        }

        public void Dispose()
        {
            Shut();
            if (_board != null) UnityEngine.Object.Destroy(_board.gameObject);
        }

        private void Wipe()
        {
            _arriving.Clear();
            Cast.Clear();
            foreach (Guest g in _pets.Values)
                if (g.Own && g.View != null) UnityEngine.Object.Destroy(g.View.Root.gameObject);
            _pets.Clear();
            _over.Tags.Clear();
            _over.Think(0, null, false);
            _over.Think(1, null, false);
            _idea = null;
        }

        private void OnEntered()
        {
            Wipe();
            ParkPet me = _session.Mine;
            if (me != null) Spawn(me);
            foreach (ParkPet p in _session.Pets)
                if (p != me) _arriving.Enqueue(p);   // mỗi khung hình dựng 1 bé cho khỏi khựng
        }

        private void Arrive()
        {
            while (_arriving.Count > 0)
            {
                ParkPet p = _arriving.Dequeue();
                if (_session.Find(p.N) != p) continue;   // về mất rồi
                Spawn(p);
                return;
            }
        }

        private void Spawn(ParkPet p)
        {
            Remove(p.N, false);
            bool mine = p.N == _session.Me, real = mine && Borrow != null;
            var look = new ParkLook(p);
            PetWays ways = ParkCards.WaysOf(p);   // theo thẻ máy chủ gửi, mọi máy tính ra cùng 1 cách chơi
            VisitGuest who = mine && MyLook != null ? MyLook() : new VisitGuest
            {
                Name = p.PetName, Dna = look.Dna, Look = BotPlayers.LookFor(look.Stage, look.Form, _cfg.Evolution), Accessory = look.Accessory, Stage = look.Stage, Ways = ways,
            };
            CastPet c = Cast.Add(p.N, p.PetName, new NVec2(p.X, p.Z), PlayActor.Pace(_pace, look.Stage, false, ways), PlayActor.Pace(_pace, look.Stage, true, ways), ways, ParkCards.MindOf(p), p.Host);
            c.Led = real;
            var g = new Guest { N = p.N, Card = p, Body = c.Body, Own = !real, Eye = who.Dna != null ? DnaVisuals.Eye(who.Dna) : UiTheme.InkAccent };
            _pets[p.N] = g;
            if (!real)
            {
                g.View = PlayActor.Create(_root, "YardPet" + p.N, who, _cam, at => StepGrounds.Garden(GardenGround.Terrain, at.ToGround(), false), mine ? 0.7f : 0.5f);
                g.Ready();
                if (Tapped != null && !mine) Touchable(g);
                g.Show(0f, g.Body.Pos.ToGarden(), null);
            }
            if (Math.Abs(p.X - p.Gx) + Math.Abs(p.Z - p.Gz) > 0.1f) g.Body.WalkTo(new NVec2(p.Gx, p.Gz), p.Run);
            _over.Tags.Add(p.N, mine ? null : p.PetName + " · " + p.Name + (p.Bot ? " (hàng xóm)" : ""), false);
            foreach (ParkPlayInfo i in _session.Plays)   // đang chơi dở với bé khác: đủ 2 bé mới diễn
                if (i.A == p.N || i.B == p.N) Begin(i);
        }

        private void Touchable(Guest g)
        {
            var t = new GameObject("Tap") { layer = GardenBuilder.TapOnlyLayer };
            t.transform.SetParent(g.View.Root, false);
            var box = t.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 0.4f, 0f);
            box.size = new Vector3(0.9f, 0.95f, 1.3f);
            var h = t.AddComponent<TapHandle>();
            h.Still = true;
            int n = g.N;
            h.Tapped = () => Tapped?.Invoke(n);
        }

        private void Remove(int n, bool sparkle)
        {
            if (!_pets.TryGetValue(n, out Guest g)) return;
            Cast.Remove(n);
            _pets.Remove(n);
            _over.Tags.Remove(n);
            if (g.Own && g.View != null) UnityEngine.Object.Destroy(g.View.Root.gameObject);
        }

        // ------------------------------------------------------------------ chơi với nhau

        private void Begin(ParkPlayInfo i)
        {
            if (!_pets.TryGetValue(i.A, out Guest a) || !_pets.TryGetValue(i.B, out Guest b)) return;
            Guest real = !a.Own ? a : !b.Own ? b : null;
            if (real != null && real.View == null)
            {
                Follow(real);
                real.View = Borrow((float)MeetPlace.Yard.PlaySeconds(i.Act) + 30f);
                if (real.View == null)   // bé vừa bận việc khác: thôi, báo cho bên kia biết
                {
                    StandStill(real);
                    return;
                }
                real.Ready();
            }
            a.Body.Reach = a.View.Reach;
            b.Body.Reach = b.View.Reach;
            Cast.Begin(new CastPlay { A = i.A, B = i.B, Act = i.Act, Ground = i.Ground, Bond = i.Bond, Seed = i.Seed, From = new NVec2(i.Ax, i.Az), With = new NVec2(i.Bx, i.Bz), Moves = i.Moves });
        }

        /// <summary>Bé mình đứng lại chỗ đang đứng = thôi chơi với bé kia.</summary>
        private void StandStill(Guest me) => _session.Go(me.Body.Pos, me.Body.Pos, false);

        /// <summary>Bạn gọi bé đi việc khác giữa buổi chơi (vườn nhà mình).</summary>
        public void CalledAway()
        {
            Guest me = Me;
            if (me == null || me.Own) return;
            me.View = null;
            StandStill(me);
            me.Body.Meet?.End();
        }

        private void OnBegan(ParkMeet m, CastPlay i)
        {
            if (i.Act != YardPlan.Board) return;
            for (int k = 0; k < 2; k++)
            {
                Guest g = _pets[k == 0 ? i.A : i.B];
                _over.Nature(k, g.Eye, ThoughtRules.Leaning(g.Body.Ways?.Manner));
            }
            int side = i.A == _session.Me ? 0 : i.B == _session.Me ? 1 : -1;
            m.Date.Own = side;
            if (side >= 0) BoardBegan?.Invoke(m, side, _pets[side == 0 ? i.B : i.A].Card.PetName);
        }

        private void OnEnded(ParkMeet m, CastPlay i)
        {
            if (_session == null) return;
            bool mine = i.A == _session.Me || i.B == _session.Me;
            if (!mine) return;
            Guest me = Me;
            if (me != null && !me.Own && me.View != null)
            {
                me.View = null;
                GiveBack?.Invoke();
            }
            ParkPet other = _session.Find(i.A == _session.Me ? i.B : i.A);
            if (m.Played && other != null) Played?.Invoke((MeetAct)i.Act, other);
            ParkPlayInfo info = InfoOf(i.Seed);
            if (info != null && me != null) _session.Finished(info, me.Body.Pos);
        }

        private void OnBeat(int n, MeetBeat b)
        {
            if (!_pets.TryGetValue(n, out Guest g) || g.View == null) return;
            g.View.Play(b);
            if (b.Cue != MeetCue.Dig && b.Cue != MeetCue.Scratch) return;
            bool dig = b.Cue == MeetCue.Dig;
            void Throw()   // 1 nhát cào: đất văng ra ở chân trước, hất về phía bụng bé
            {
                if (g.View == null) return;
                Vector3 f = g.View.Root.forward, paw = g.View.Root.position + f * (g.View.Reach * 0.62f) + g.View.Root.right * (b.Arg == 0 ? -0.05f : 0.05f);
                _board.Dust(GardenGround.Snap(paw, 0.02f), dig ? -f : -f * 0.6f, dig);
            }
            if (g.Body.Anim == ParkAnim.Walk || g.Body.Anim == ParkAnim.Run) Throw();
            else g.View.Later(dig ? 0.38f : 0.2f, Throw);
        }

        // ------------------------------------------------------------------ mỗi khung hình

        public void Tick(float dt)
        {
            if (_session == null) return;
            _session.Update(Time.unscaledDeltaTime);
            if (_session == null) return;   // có người nghe vừa đóng phiên
            Arrive();
            foreach (Guest g in _pets.Values)
                if (!g.Own && g.Body.Meet == null) Follow(g);
            Cast.Tick(dt);
            ParkMeet board = Cast.BoardMeet;
            foreach (Guest g in _pets.Values)
            {
                if (g.View == null) continue;
                Vector3? see = board != null && (board.A == g.Body || board.B == g.Body) && !board.Gathering ? Watch(board, g) : null;
                g.Show(dt, g.Body.Pos.ToGarden() + Vector3.up * _board.Lift(g.Body.Pos), see ?? g.See(_pets.Values, ViewOf, g.N == _session.Me ? _cam : null));
                if (g.Own)
                {
                    g.Hello(_pets, dt);
                    if (_gate != null) _gate.Pass(g.View.Root.position);
                }
            }
            _board.Show(Cast.Board, dt);
            Think(board, dt);
        }

        /// <summary>Sau khi máy quay đã đặt xong: bảng tên bám theo đầu từng bé.</summary>
        public void LateTick()
        {
            foreach (Guest g in _pets.Values)
                if (g.View != null) _over.Tags.Place(g.N, _cam, g.View.Avatar.HeadTop, TagSeen);
        }

        private void Follow(Guest g)
        {
            Transform t = RealPet?.Invoke();
            if (t == null) return;
            NVec2 at = t.position.ToGround();
            g.Body.Follow(at, at + t.forward.ToGround());
        }

        private PlayActor ViewOf(ParkBody b)
        {
            foreach (Guest g in _pets.Values)
                if (g.Body == b) return g.View;
            return null;
        }

        /// <summary>Lúc chơi cờ mắt bé nhìn đúng ô đang ngó; lơ đãng thì nhìn lên trời; quay sang bé kia thì nhìn mặt bé kia.</summary>
        private static Vector3? Watch(ParkMeet m, Guest g)
        {
            NVec2 f = m.PetOf(g.Body).Face;
            if (NVec2.Distance(f, (m.A == g.Body ? m.B : m.A).Pos) < 0.3f) return null;
            MeetIdea idea = m.Date.Idea;
            bool away = idea != null && idea.Dream != ThoughtPic.None && !idea.Chosen && (idea.Who == 0 ? m.A : m.B) == g.Body;
            return f.ToGarden(away ? 1.5f : 0.03f);
        }

        /// <summary>Bé nhà mình nói 1 câu (bộ não AI viết): hiện trong mây trên đầu bé, đợi bé nghĩ xong nước cờ nếu đang dở.</summary>
        public void Speak(string words)
        {
            if (string.IsNullOrEmpty(words)) return;
            _speech = words;
            _speechT = 0f;
        }

        /// <summary>Mây suy nghĩ của bé đang tới lượt: bàn cờ nhỏ với ô đang ngó (hoặc chuyện đang mơ), 3 chấm + chữ chỉ khi bộ não AI chạy thật.</summary>
        private void Think(ParkMeet board, float dt)
        {
            MeetIdea now = board?.Date.Idea;
            if (now != _idea)
            {
                if (_idea != null) _over.Think(_idea.Who, null, false);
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
                if (_chosenT > (now.Words != null ? 3.8f : 1.3f)) _over.Think(now.Who, null, false);   // quyết rồi thì mây tan, bé đi vạch
                else if (fresh || _ideaBusy != now.Busy || _ideaWords != now.Words)
                {
                    _ideaBusy = now.Busy;
                    _thought.Words = _ideaWords = now.Words;
                    _over.Think(now.Who, _thought, now.Busy);
                    if (now.Words != null) ViewOf(now.Who == 0 ? board.A : board.B)?.Voice(VoiceMood.Talk, 0.28f);
                }
            }
            Guest me = Me;
            int mine = board != null && me != null && board.B == me.Body ? 1 : 0;
            if (_speech != null && me?.View != null && (now == null || now.Who != mine))
            {
                _over.Nature(mine, me.Eye, ThoughtRules.Leaning(me.Body.Ways?.Manner));
                _over.Think(mine, new PetThought { Key = "say", Words = _speech }, false);
                me.View.Voice(VoiceMood.Talk, 0.32f);
                _speech = null;
            }
            else if (_speech != null && (_speechT += dt) > 12f) _speech = null;
            for (int i = 0; i < 2; i++)
            {
                PlayActor v = board != null ? ViewOf(i == 0 ? board.A : board.B) : i == 0 ? me?.View : null;
                if (v != null) _over.TickCloud(i, _cam, v.Avatar.HeadTop, dt);
                else _over.Think(i, null, false);
            }
        }

        // ------------------------------------------------------------------ chạm (ở nhà bạn)

        /// <summary>Ngón tay trúng bé nào (-1 = không trúng).</summary>
        public int Hit(Vector2 at, float radius)
        {
            int best = -1;
            float near = float.PositiveInfinity;
            foreach (Guest g in _pets.Values)
            {
                if (g.View == null) continue;
                float d = g.View.Touch(at, radius);
                if (d >= near) continue;
                near = d;
                best = g.N;
            }
            return best;
        }

        /// <summary>Chạm 1 bé: đang rảnh thì đáp theo nết của bé, không thì 1 trái tim.</summary>
        public void React(int n)
        {
            if (!_pets.TryGetValue(n, out Guest g) || g.View == null) return;
            if (g.Body.Anim == ParkAnim.Stand && g.Body.Meet == null && !g.View.Busy)
            {
                g.View.React();
                return;
            }
            g.View.Fx.Hearts(1);
            g.View.Voice(VoiceMood.Happy, 0.35f);
        }

        /// <summary>Dắt bé mình tới đây (khách ở nhà bạn).</summary>
        public void Walk(NVec2 to)
        {
            Guest me = Me;
            if (me == null || !me.Own || !_session.Online) return;
            to = Cast.Grid.Stand(MeetPlace.Yard.Clamp(to.X, to.Y));
            NVec2 from = me.Body.Pos;
            bool run = NVec2.Distance(from, to) > 4.5f;
            me.Body.WalkTo(to, run);
            _session.Go(from, to, run);
        }
    }
}
