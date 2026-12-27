using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PawAI.Battle;
using PawAI.Battle.View;
using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Garden.View;
using PawAI.Pet;
using UnityEngine;

namespace UiPreview
{
    /// <summary>
    /// Màn Săn quái kiểu "Vẽ đường săn" (G70): chạy nguyên HuntScene, ngón tay giả vẽ theo nét <see cref="HuntPathBot"/> nghĩ ra (có mặt đủ nét sáng, dấu dưới
    /// chân quái, thẻ, mực như lúc chơi thật). Cảnh: duong&lt;màn 1..6&gt; (chụp theo sự kiện), soiduong&lt;màn&gt; (từng nhịp của 1 cú quét + 1 lần khoanh), quayduong&lt;màn&gt; (từng khung để ghép phim: FILM_FROM, FILM_FRAMES, FILM_FPS).
    /// </summary>
    public static partial class Program
    {
        private sealed class HuntShot
        {
            public string Tag;
            public HuntEventKind? On;
            public Func<HuntEvent, HuntSimulation, bool> If;
            public Func<HuntScene, Finger, bool> State;
            public float After, At = -1f, Due = -1f;
            public bool Done;
        }

        /// <summary>Ngón tay giả: đi dọc nét của bot đúng tốc độ tay người.</summary>
        private sealed class Finger : IPointerInput
        {
            private readonly HuntPathBot _bot;
            private readonly List<PathPoint> _path = new List<PathPoint>();
            private float _t = -1f, _time, _wait = 0.4f;
            private Vector2 _last;
            private int _n, _taps;
            private float _tap = -1f, _ready;
            public HuntSimulation Sim;
            public HuntHud Hud;
            public bool Taps = true;    // cứ vài nét lại chạm 1 cái cho bé chạy (G74)
            public Transform Ground;
            public bool Rest;           // bé đang tự đánh: ngón tay nghỉ
            public float Slower = 1f;   // phim xem thử: tay đi chậm hơn bot để thấy nét
            public bool Down => _t >= 0f;
            public float Part => _t < 0f ? 0f : Mathf.Clamp01(_t / _time);
            public int Points => _path.Count;

            public Finger(float skill, ulong seed) => _bot = new HuntPathBot(skill, seed);

            public PointerSample Read()
            {
                if (Rest) return default;
                float dt = Time.unscaledDeltaTime;
                _ready = Sim.StormReady ? _ready + dt : 0f;
                if (_tap >= 0f && (_tap += dt) > 0f)   // đang chạm 1 cái: đặt tay rồi nhấc ngay
                {
                    bool up = _tap > 0.07f;
                    if (up) _tap = -1f;
                    return new PointerSample { Phase = up ? PointerPhase.Ended : PointerPhase.Moved, Position = _last, Count = 1, Time = Time.unscaledTime };
                }
                if (_ready > 0.7f && _t < 0f || Sim.Storming)   // Bão nét: bấm nút rồi lia khắp đàn
                {
                    bool began = !Sim.Storming;
                    if (began)
                    {
                        _wait = 0.25f;
                        return new PointerSample { Phase = PointerPhase.Began, Position = _last = new Vector2(540f, 306f) * (UnityEngine.Screen.width / 1080f), Count = 1, Time = Time.unscaledTime };
                    }
                    _t = -1f;
                    _wait = 0.25f;
                    if (_bot.StormFinger(Sim, dt * 0.8f, out float bx, out float by) || began)
                        _last = Camera.main.WorldToScreenPoint(Ground.position + new Vector3(bx, 0f, by));
                    return new PointerSample { Phase = began ? PointerPhase.Began : PointerPhase.Moved, Position = _last, Count = 1, Time = Time.unscaledTime };
                }
                if (_t < 0f)
                {
                    if ((_wait -= dt) <= 0f && Taps && _n > _taps * 3 && !Sim.Hunter.OnPath && Sim.QueuedStrokes == 0 && Sim.Outcome == HuntOutcome.None && Tap(out _last))
                    {
                        _taps++;
                        _tap = 0f;
                        _wait = 0.45f;
                        return new PointerSample { Phase = PointerPhase.Began, Position = _last, Count = 1, Time = Time.unscaledTime };
                    }
                    if (_wait > 0f || Sim.Outcome != HuntOutcome.None || !_bot.Think(Sim, dt, out float s)) return default;
                    _path.Clear();
                    _path.AddRange(_bot.Plan);
                    _time = s < 0.21f ? s : Mathf.Max(0.3f, s * Slower);
                    if (s >= 0.21f && ++_n % 4 == 0 && Sim.ShapeReady(Shape.Circle) && !Sim.Monsters.Any(m => m.IsAlive && m.Entered && m.Seal != Shape.None)) Circle();
                    _t = 0f;
                    return new PointerSample { Phase = PointerPhase.Began, Position = _last = Screen(0f), Count = 1, Time = Time.unscaledTime };
                }
                _t += dt;
                if (_t < _time) return new PointerSample { Phase = PointerPhase.Moved, Position = _last = Screen(_t / _time), Count = 1, Time = Time.unscaledTime };
                _t = -1f;
                _bot.Rest();
                return new PointerSample { Phase = PointerPhase.Ended, Position = Screen(1f), Count = 1, Time = Time.unscaledTime };
            }

            /// <summary>Chạm xen kẽ: chỗ đất trống phía đối diện, rồi tới 1 con quái ở xa.</summary>
            private bool Tap(out Vector2 at)
            {
                Hunter h = Sim.Hunter;
                at = _last;
                if (_taps % 2 == 1)
                {
                    HuntMonster far = Sim.Monsters.Where(m => m.IsAlive && m.Entered && m.Seal == Shape.None).OrderByDescending(m => HuntMath.Dist(m.X, m.Y, h.X, h.Y)).FirstOrDefault();
                    if (far == null) return false;
                    at = Camera.main.WorldToScreenPoint(Ground.position + new Vector3(far.X, far.Size, far.Y));
                    return true;
                }
                float x = h.X + (h.X > 0f ? -3f : 3f), y = h.Y + (h.Y > 0f ? -1.8f : 1.8f);   // trong khung hình, về phía giữa bãi
                at = Camera.main.WorldToScreenPoint(Ground.position + new Vector3(x, 0f, y));
                return true;
            }

            /// <summary>Cứ 4 nét (lúc không có ấn) lại khoanh 1 lần quanh chỗ đông nhất, cho phim có đủ cả 2 kiểu.</summary>
            private void Circle()
            {
                const float R = 1.6f;
                HuntMonster hub = null;
                int most = 1;
                foreach (HuntMonster a in Sim.Monsters)
                {
                    if (!a.IsAlive || !a.Entered || a.X * a.X + a.Y * a.Y > 20f) continue;
                    int n = Sim.Monsters.Count(b => b.IsAlive && HuntMath.Dist(a.X, a.Y, b.X, b.Y) < R - 0.2f);
                    if (n <= most) continue;
                    most = n;
                    hub = a;
                }
                if (hub == null) return;
                _path.Clear();
                float a0 = MathF.Atan2(Sim.Hunter.Y - hub.Y, Sim.Hunter.X - hub.X);
                for (int i = 0; i <= 24; i++) _path.Add(new PathPoint(hub.X + MathF.Cos(a0 + i / 24f * 6.5f) * R, hub.Y + MathF.Sin(a0 + i / 24f * 6.5f) * R));
                _time = 0.6f * Slower;
            }

            private Vector2 Screen(float k)
            {
                float len = 0f;
                for (int i = 1; i < _path.Count; i++) len += Far(i);
                float go = len * k;
                for (int i = 1; i < _path.Count; i++)
                {
                    float d = Far(i);
                    if (go <= d || i == _path.Count - 1)
                    {
                        float q = d < 1e-4f ? 1f : Mathf.Clamp01(go / d);
                        PathPoint a = _path[i - 1], b = _path[i];
                        return Camera.main.WorldToScreenPoint(Ground.position + new Vector3(a.X + (b.X - a.X) * q, 0f, a.Y + (b.Y - a.Y) * q));
                    }
                    go -= d;
                }
                return _last;
            }

            private float Far(int i) => HuntMath.Dist(_path[i - 1].X, _path[i - 1].Y, _path[i].X, _path[i].Y);
        }

        private static HuntShot HAt(string tag, float t) => new HuntShot { Tag = tag, At = t };
        private static HuntShot HOn(string tag, HuntEventKind kind, float after, Func<HuntEvent, HuntSimulation, bool> when = null) => new HuntShot { Tag = tag, On = kind, After = after, If = when };
        private static HuntShot HWhen(string tag, float after, Func<HuntScene, Finger, bool> state) => new HuntShot { Tag = tag, State = state, After = after };

        private static HuntShot[] Hunting() => new[]
        {
            HAt("vao", 1f), HAt("meo", 5.4f),
            HWhen("ve", 0f, (s, f) => f.Part > 0.75f && f.Points > 3 && Field<HuntFx>(s, "_fx").PlotCut.Count >= 3),
            HWhen("khoanh", 0f, (s, f) => f.Part > 0.9f && Field<HuntFx>(s, "_fx").PlotRoped.Count >= 2),
            HOn("lao", HuntEventKind.PathRun, 0.12f, (e, s) => e.Value == 0),
            HOn("chem", HuntEventKind.Slash, 0.04f, (e, s) => e.Value >= 3),
            HOn("quet", HuntEventKind.Sweep, 0.12f, (e, s) => e.Value >= 3),
            HOn("ket", HuntEventKind.Sweep, 0.42f, (e, s) => e.Value >= 3),
            HOn("gom", HuntEventKind.Loop, 0.2f, (e, s) => s.LastRoped >= 2),
            HOn("gom2", HuntEventKind.Loop, 0.55f, (e, s) => s.LastRoped >= 2),
            HOn("luot", HuntEventKind.PathRun, 0.1f, (e, s) => e.Value == 1),
            HOn("daudan", HuntEventKind.PetHurt, 0.1f),
            HWhen("an", 0f, (s, f) => f.Part > 0.85f && Field<HuntFx>(s, "_fx").Plot is HuntRoute r && r.Shape != Shape.None && f.Sim.Waiting(r.Shape) >= 2),
            HOn("phaan", HuntEventKind.Drawn, 0.1f, (e, s) => e.Amount >= 2),
            HOn("nen", HuntEventKind.ShapeHit, 0.08f, (e, s) => e.Value == (int)Shape.V),
            HOn("hat", HuntEventKind.ShapeHit, 0.25f, (e, s) => e.Value == (int)Shape.Caret),
            HOn("set", HuntEventKind.Zap, 0.08f, (e, s) => e.Value >= 1),
            HOn("loc", HuntEventKind.ShapeHit, 0.9f, (e, s) => e.Value == (int)Shape.Spiral),
            HOn("bao", HuntEventKind.StormCut, 0.05f, (e, s) => e.Value >= 14),
            HOn("hetbao", HuntEventKind.StormEnd, 0.1f),
            HOn("cham", HuntEventKind.MoveTo, 0.2f, (e, s) => e.Monster < 0), HOn("chamquai", HuntEventKind.MoveTo, 0.2f, (e, s) => e.Monster >= 0),
            HOn("nutbao", HuntEventKind.StormReady, 0.6f), HWhen("hoi", 0f, (s, f) => ShapeLook.All.Count(x => SkillBook.OfShape(x) != null && SkillBook.Has(f.Sim.Skills, SkillBook.OfShape(x).Id) && !f.Sim.ShapeReady(x)) >= 3),
        };

        private static void HuntsPath()
        {
            BattleElement el = Enum.TryParse(Environment.GetEnvironmentVariable("HUNT_EL") ?? "Fire", out BattleElement e) ? e : BattleElement.Fire;
            for (int n = 1; n <= 100; n++)   // 1-10 = map 1, 11-20 = map 2...100 = màn 10-10
            {
                HuntPath("duong" + n, n - 1, el, Hunting(), 80f, 1.3f);
                HuntPath("soiduong" + n, n - 1, el, Enumerable.Range(0, 10).Select(i => HOn("q" + i, HuntEventKind.Sweep, i * 0.06f, (x, m) => x.Value >= 4))
                    .Concat(Enumerable.Range(0, 10).Select(i => HOn("k" + i, HuntEventKind.Loop, i * 0.08f, (x, m) => m.LastRoped >= 3))).ToArray(), 60f, 1.3f);
                HuntPath("chamduong" + n, n - 1, el, Enumerable.Range(0, 6).Select(i => HOn("d" + i, HuntEventKind.MoveTo, 0.02f + i * 0.12f, (x, m) => x.Monster < 0))
                    .Concat(Enumerable.Range(0, 6).Select(i => HOn("q" + i, HuntEventKind.MoveTo, 0.02f + i * 0.12f, (x, m) => x.Monster >= 0))).ToArray(), 40f, 1.2f);
                HuntPath("meoduong" + n, n - 1, el, new[] { HAt("a", 5f), HAt("b", 7.5f), HAt("c", 10f), HAt("d", 13f), HAt("e", 17f), HAt("f", 21f) }, 22f, 1.3f);
                HuntPath("duonghet" + n, n - 1, el, new[] { HWhen("the", 1.6f, (s, f) => Field<HuntHud>(s, "_hud").ResultShown) }, 120f, 1f);
                HuntPath("quayduong" + n, n - 1, el, Enumerable.Range(0, FilmFrames).Select(i => HAt("f" + i.ToString("000"), FilmFrom + i / FilmFps)).ToArray(), FilmFrom + FilmFrames / FilmFps + 1f, 1.5f);
            }
        }

        /// <summary>Hoạt cảnh cận mặt G72: dienanh&lt;Hệ&gt; (bé Adult tung Tuyệt chiêu), sieucap&lt;Hệ&gt; (Ultimate), baonet&lt;Hệ|None&gt; (Bão nét); tag = c + phần trăm giây kể từ lúc mở cảnh.</summary>
        private static void HuntsCine()
        {
            int[] at = (Environment.GetEnvironmentVariable("CINE_AT") ?? "5,30,45,70,95,115,130,150,185,200,215,240,280").Split(',').Select(int.Parse).ToArray();
            foreach (BattleElement el in new[] { BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Steel, BattleElement.Shadow, BattleElement.None })
            {
                HuntShot[] Shots()
                {
                    float open = -1f;
                    string film = Environment.GetEnvironmentVariable("CINE_FILM");   // "giây trận bắt đầu quay,số khung,khung/giây" → f000, f001...
                    if (film != null)
                    {
                        float[] f3 = film.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                        return Enumerable.Range(0, (int)f3[1]).Select(i => HWhen("f" + i.ToString("000"), 0f, (s, f) =>
                        {
                            if (open < 0f && Field<HuntSession>(s, "_session").Sim.Time >= f3[0]) open = Time.time;
                            return open >= 0f && Time.time - open >= i / f3[2] - 0.001f;
                        })).ToArray();
                    }
                    return at.Select(c => HWhen("c" + c.ToString("000"), 0f, (s, f) =>
                    {
                        if (open < 0f && Field<HuntCine>(s, "_cine") != null)
                        {
                            open = Time.time;
                            Console.WriteLine("mở cảnh lúc giây trận " + Field<HuntSession>(s, "_session").Sim.Time);
                        }
                        return open >= 0f && Time.time - open >= c * 0.01f - 0.001f;
                    })).ToArray();
                }
                if (el != BattleElement.None)
                {
                    HuntPath("dienanh" + el, 33, el, Shots(), 60f, 1.2f, EvolutionStage.Adult);
                    HuntPath("sieucap" + el, 33, el, Shots(), 60f, 1.2f, EvolutionStage.Ultimate);
                }
                HuntPath("baonet" + el, el == BattleElement.None ? 5 : 33, el, Shots(), 60f, 1.2f);
            }
        }

        private static void HuntPath(string name, int stage, BattleElement mine, HuntShot[] shots, float limit, float slower, EvolutionStage? older = null)
        {
            if (!Want(name)) return;
            FightScreen();
            foreach (GameObject g in GameObject.Roots.ToArray())
                if (g.name != "Main Camera" && g.name != "Sun") UnityEngine.Object.Destroy(g);
            Tower(1, out EvolutionService evo);
            PetService pets = _pets;
            EvolutionStage age = older ?? AdventureConfig.StageFor(stage);
            pets.Current.Growth.Stage = age;
            pets.Current.Growth.Form = age < EvolutionStage.Adult ? AdultForm.None : (AdultForm)(int)mine;
            Shader.SetGlobalFloat("_PawAINight", 0f);
            var s = new ServiceLocator();
            var bus = new EventBus();
            var adv = new AdventureService(pets, evo, new HealthService(pets, new ManualTimeProvider(new DateTime(2026, 12, 24, 8, 0, 0, DateTimeKind.Utc)), GameConfig.CreateDefault()), new Wallet(), bus);
            if (older == null) for (int i = 0; i < stage; i++) adv.Complete(i, true, 1f);   // học đúng những chiêu đã mở tới màn này
            else adv.SetAllForDebug(3);
            s.Register(pets);
            s.Register(evo);
            s.Register(adv);
            s.Register(bus);
            s.Register<ILog>(new NullLog());
            if (name.StartsWith("meoduong")) s.Register(new SettingsService(new InMemorySaveService(new NewtonsoftSerializer()), bus));   // lần đầu chơi: có bong bóng Mẹo
            SpeciesLook(pets, age, pets.Current.Growth.Form);
            AdventureStage st = adv.Stages[stage];
            bool auto = Environment.GetEnvironmentVariable("HUNT_AUTO") == "1";   // HUNT_AUTO=1: bé đã học xong, tự đánh từ giây thứ 3
            if (auto && pets.Brain?.Hunt != null)
            {
                HuntStyle h = pets.Brain.Hunt;
                h.OwnerFights = 20;
                h.OwnerWins = 18;
                h.RedSeen = h.SealSeen = 60;
                h.RedDodged = 50;
                h.SealBroke = 58;
            }
            var opt = new HuntOptions
            {
                Stage = stage, Code = st.Code, Title = st.Creature, RegionName = adv.Regions[st.Region].Name, Seed = 11UL,
                Lines = h => new List<string> { "+12 Coin", "Mở màn kế" }, Again = () => { },
                Next = h => new KeyValuePair<string, Action>("Đánh tiếp", () => { }),
            };
            UnityEngine.Random.InitState(5);
            HuntScene scene = HuntScene.Enter(s, opt, () => { });
            var session = Field<HuntSession>(scene, "_session");
            var finger = new Finger(0.7f, 21UL) { Taps = older == null, Hud = Field<HuntHud>(scene, "_hud"), Sim = session.Sim, Ground = scene.transform, Slower = slower };
            typeof(HuntScene).GetField("_input", Inside).SetValue(scene, finger);
            float t = 0f;
            bool fired = false, acted = false;
            const float dt = 1f / 60f;
            bool log = Environment.GetEnvironmentVariable("HUNT_LOG") == "1";
            var seen = new Dictionary<string, int>();
            while (t < limit && shots.Any(x => !x.Done))
            {
                if (older != null && !fired && session.Sim.Time > 2.2f && session.Sim.UltimateDef != null)   // đầy Nộ sẵn, tung ngay giữa đàn
                {
                    session.Sim.Hunter.Rage = session.Sim.Config.RageMax;
                    HuntMonster hub = session.Sim.Monsters.Where(m => m.IsAlive && m.Entered)
                        .OrderByDescending(m => session.Sim.Monsters.Count(o => o.IsAlive && o.Entered && HuntMath.Dist(m.X, m.Y, o.X, o.Y) < 2f)).FirstOrDefault();
                    if (hub != null && session.Sim.Monsters.Count(m => m.IsAlive && m.Entered) >= 4) fired = session.Sim.Use(SkillId.Ultimate, hub.X, hub.Y);
                }
                if (auto && t > 3f && !session.Auto && !session.Finished && session.SetAuto(true)) finger.Rest = true;
                UiDump.Run(dt, dt);
                t += dt;
                HuntCine cine = Field<HuntCine>(scene, "_cine");   // thử dáng khác cho cú máy "bung": CINE_ACT=BodySlam
                if (cine != null && !acted && !cine.OnEyes && Enum.TryParse(Environment.GetEnvironmentVariable("CINE_ACT"), out AttackMotion act))
                {
                    acted = true;
                    Field<HunterView>(scene, "_hunter").Act(act, cine.BurstAt - cine.Cut, cine.Release - cine.BurstAt);
                }
                foreach (HuntEvent e in Field<List<HuntEvent>>(scene, "_events"))
                {
                    seen[e.Kind.ToString()] = seen.TryGetValue(e.Kind.ToString(), out int n) ? n + 1 : 1;
                    if (log && (e.Kind == HuntEventKind.MoveTo || e.Kind == HuntEventKind.Drawn || e.Kind == HuntEventKind.Loop || e.Kind == HuntEventKind.PathRun || e.Kind == HuntEventKind.StormReady || e.Kind == HuntEventKind.StormStart || e.Kind == HuntEventKind.StormEnd || e.Kind == HuntEventKind.Skill))
                        Console.WriteLine("  " + t.ToString("0.0") + " " + e.Kind);   // HUNT_LOG=1: chọn đoạn để quay phim
                    foreach (HuntShot x in shots)
                        if (!x.Done && x.Due < 0f && x.On == e.Kind && (x.If == null || x.If(e, session.Sim))) x.Due = t + x.After;
                }
                foreach (HuntShot x in shots)
                    if (!x.Done && x.Due < 0f && x.State != null && x.State(scene, finger)) x.Due = t + x.After;
                foreach (HuntShot x in shots)
                {
                    if (x.Done || !(x.At >= 0f && t >= x.At || x.Due >= 0f && t >= x.Due)) continue;
                    x.Done = true;
                    if (!name.StartsWith("*")) Snap(name + "_" + x.Tag);
                }
            }
            Console.WriteLine(name + ": " + t.ToString("0.0") + " s, trận " + session.Sim.Time.ToString("0.0") + " s, " + session.Sim.Outcome + ", máu " + session.Sim.Hunter.Hp01.ToString("0%")
                              + (shots.Any(x => !x.Done) ? ", KHÔNG chụp được: " + string.Join(" ", shots.Where(x => !x.Done).Select(x => x.Tag)) : "") + " | " + string.Join(" ", seen.Select(kv => kv.Key + "×" + kv.Value)));
        }

        private static void SpeciesLook(PetService pets, EvolutionStage age, AdultForm form)
        {
            PawAI.Pet.View.SpeciesAvatar.MineDna = pets.Current.Dna;
            PawAI.Pet.View.SpeciesAvatar.MineLook = Look(age, form);
        }
    }
}
