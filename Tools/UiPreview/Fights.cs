using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PawAI.Battle;
using PawAI.Battle.View;
using PawAI.Core;
using PawAI.Pet;
using PawAI.Tests;
using UnityEngine;
using UnityEngine.UI;

namespace UiPreview
{
    /// <summary>
    /// Trận Leo tháp thật (DuelScene + sân 3D + hiệu ứng + HUD), bé do <see cref="Player"/> điều khiển. Chạy từng khung hình 1/60 giây, chụp ở giây đã hẹn
    /// hoặc sau 1 sự kiện (trúng chí mạng, đỡ đòn, né chuẩn, chiêu...) bấy nhiêu giây.
    /// </summary>
    public static partial class Program
    {
        /// <summary>1 lần chụp: sau sự kiện `On` của bên `Mine` (null = bên nào cũng được) `After` giây, hoặc ở giây `At` tính từ lúc vào trận.</summary>
        private sealed class Shot
        {
            public string Tag;
            public HuntEventKind? On;
            public bool? Mine;
            public Func<DuelEvent, bool> If;
            public Func<DuelSimulation, bool> State;   // khác null: không chờ sự kiện mà chờ trận ở vào thế này
            public float After, At = -1f, Due = -1f;
            public bool Done;
        }

        private static Shot At(string tag, float t) => new Shot { Tag = tag, At = t };
        private static Shot On(string tag, HuntEventKind kind, float after, bool? mine = true, Func<DuelEvent, bool> when = null) => new Shot { Tag = tag, On = kind, After = after, Mine = mine, If = when };

        private static Shot Once(string tag, float after, Func<DuelSimulation, bool> state) => new Shot { Tag = tag, State = state, After = after };

        /// <summary>Người chơi giả: bot giỏi vẽ hình, thêm vuốt né đúng lúc (xen kẽ) để có đủ thứ mà chụp. `Lose` = buông tay.</summary>
        private sealed class Player : IDuelController
        {
            private readonly BotController _bot;
            private int _n;
            private bool _was;
            public bool Lose;

            public Player(ulong seed, float skill = 0.85f) => _bot = new BotController(skill, seed);

            public DuelCommand Think(DuelSimulation sim, int side)
            {
                if (Lose) return default;   // không vuốt, không vẽ: bé vẫn tự cào
                DuelCommand c = _bot.Think(sim, side);
                bool now = sim.SwipeNow(side);
                if (now && !_was) _n++;
                _was = now;
                if (!now || _n % 2 == 1) return c;   // xen kẽ: lần này né chuẩn, lần sau để bot tự xử
                DuelFighter me = sim.Fighters[side], foe = sim.Fighters[1 - side];
                float x = me.X - foe.X, y = me.Y - foe.Y, m = MathF.Max(0.1f, MathF.Sqrt(x * x + y * y));
                return DuelCommand.Roll(-y / m, x / m);
            }
        }

        private const BindingFlags Inside = BindingFlags.Instance | BindingFlags.NonPublic;

        private static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, Inside).GetValue(o);

        /// <summary>Bé vừa ra chiêu: hiện nét ấn như người chơi vừa vẽ xong (bot ra lệnh thẳng nên không có nét).</summary>
        private static void Draw(DuelScene scene, DuelFighter me, HuntEventKind kind)
        {
            var g = Field<DuelGestures>(scene, "_gestures");
            Shape rune = g.ShapeOf(kind == HuntEventKind.Ultimate ? DuelAction.Ultimate : kind == HuntEventKind.Skill ? DuelAction.Skill : kind == HuntEventKind.Defend ? DuelAction.Defend : DuelAction.Pounce);
            string name = kind == HuntEventKind.Ultimate ? me.UltimateDef?.Name : kind == HuntEventKind.Skill ? me.SkillDef?.Name : kind == HuntEventKind.Defend ? me.DefenseDef?.Name : me.PounceDef.Name;
            Field<GestureLayer>(scene, "_layer").RuneHit(new Vector2(Screen.width * 0.5f, Screen.height * 0.36f), Screen.height * 0.14f, rune, 2, name ?? "", true);
            Field<RuneCoach>(scene, "_coach").Learn(rune);
        }

        private static bool IsDrawn(HuntEventKind k) => k == HuntEventKind.Skill || k == HuntEventKind.Ultimate || k == HuntEventKind.Pounce || k == HuntEventKind.Defend;

        /// <summary>FX_PLAIN=1: tắt lớp hiệu ứng riêng của sân tháp khi đánh (xem lớp nào che bé).</summary>
        private static readonly bool _plain = Environment.GetEnvironmentVariable("FX_PLAIN") == "1";

        private static float Env(string key, float otherwise) => float.TryParse(Environment.GetEnvironmentVariable(key), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : otherwise;

        /// <summary>Quay phim 1 đoạn trận: FILM_FROM (giây từ lúc vào trận), FILM_FRAMES, FILM_FPS.</summary>
        private static float FilmFrom => Env("FILM_FROM", 5f);
        private static int FilmFrames => (int)Env("FILM_FRAMES", 40f);
        private static float FilmFps => Env("FILM_FPS", 20f);

        /// <summary>Cỡ màn của cảnh đánh: UI_SIZE=1080x2340 (mặc định 1080 × 1920).</summary>
        private static void FightScreen()
        {
            if (_tapping) return;
            string[] s = (Environment.GetEnvironmentVariable("UI_SIZE") ?? "1080x1920").Split('x');
            int w = int.Parse(s[0]), h = int.Parse(s[1]);
            if (Screen.width != w || Screen.height != h) Screen.Set(w, h);
        }

        private static bool _tapping;

        /// <summary>Đã rời trận đi đâu: "rời" (App mở lại vườn), "bản đồ", "tiếp".</summary>
        private static readonly List<string> _went = new List<string>();

        /// <summary>
        /// Cho Tools/UiTapTests: đánh hết tầng `floor` (thua = bé đứng yên), chờ thẻ kết quả rồi chạm giữa nút `button`. Trả về lần lượt nơi đã tới, số sao của tầng đọc lại từ file lưu,
        /// các nút trên thẻ không nhận chạm, và mép trên thẻ cách đáy màn bao nhiêu phần chiều cao.
        /// </summary>
        internal static (string[] Went, int SavedStars, string[] Faults, float Top) TapResult(int floor, bool lose, string button)
        {
            Resources.Loader = UiDump.LoadImage;
            Stage();
            _only = new string[0];
            _tapping = true;
            _went.Clear();
            string[] faults = null;
            float top = 0f;
            try
            {
                Fight("cham", floor, BattleElement.Water, 6, 95f, lose, (scene, session) =>
                {
                    faults = UiTap.Faults().ToArray();
                    RectTransform sheet = Field<RectTransform>(Field<DuelHud>(scene, "_hud"), "_sheet");
                    top = (UiTap.Centre(sheet).y + sheet.rect.height * 0.5f * Screen.height / Screen.CanvasH) / Screen.height;
                    if (session.Won == lose) throw new InvalidOperationException("Trận không ra kết quả cần thử");
                    if (!UiTap.TapText(button)) return;
                    Run(3f);
                }, On("the", HuntEventKind.Won, 4.4f, null));
            }
            finally
            {
                _tapping = false;
            }
            var time = new ManualTimeProvider(new DateTime(2026, 12, 22, 9, 0, 0, DateTimeKind.Utc));
            var bus = new EventBus();
            GameConfig cfg = GameConfig.CreateDefault();
            var again = new PetService(time, new SeededRandom(31), _save, bus, cfg);   // mở lại game
            again.LoadOrCreate("Khác");
            var health = new HealthService(again, time, cfg);
            return (_went.ToArray(), new TowerService(again, new EvolutionService(again, health, time, bus, cfg), health, new Wallet(), time, bus, utc => utc).StarsOf(floor), faults, top);
        }

        private static void Fights()
        {
            Fight("introA", 8, BattleElement.Fire, 3, 5f, At("a_dap", 0.3f), At("b_dap", 0.5f), At("c_khoi", 0.86f), At("d_hien", 1.06f), At("e_vs", 1.75f), At("f_dem3", 2.5f), At("g_dem1", 3.95f), At("h_danh", 4.62f));
            Fight("introB", 30, BattleElement.Water, 3, 5f, At("a_dap", 0.4f), At("c_khoi", 0.86f), At("d_hien", 1.06f), At("e_vs", 1.75f), At("f_dem2", 3.2f), At("h_danh", 4.62f));
            Fight("tranA", 58, BattleElement.Fire, 11, 60f, Hits());
            Fight("tranB", 63, BattleElement.Water, 5, 60f, Hits());
            Fight("tranC", 34, BattleElement.Light, 7, 60f, Hits());
            Fight("quayT", 63, BattleElement.Fire, 11, 40f, Film(FilmFrom, FilmFrames, FilmFps));
            Fight("introC", 90, BattleElement.Light, 4, 5f, At("b_dap", 0.5f), At("d_hien", 1.06f), At("e_vs", 1.75f), At("g_dem1", 3.95f), At("h_danh", 4.62f));
            Fight("trumA", 50, BattleElement.Water, 9, 90f, Boss());
            Fight("trumB", 90, BattleElement.Light, 4, 90f, Boss());
            Fight("trumC", 30, BattleElement.Water, 6, 60f, Boss());
            Fight("trumD", 40, BattleElement.Shadow, 6, 60f, Boss());
            foreach (int n in new[] { 23, 28, 30, 35, 40, 64 }) Fight("quai" + n, n, BattleElement.Water, 9, 12f, At("a", 1.9f), At("b", 6f), On("c", HuntEventKind.Hit, 0.1f, true));
            foreach (int n in new[] { 60, 70, 90 }) Fight("vay" + n, n, BattleElement.Light, 5, 90f, true, null, Break());
            foreach (int n in new[] { 10, 20, 30, 40, 50 }) Fight("vay" + n, n, BattleElement.Water, 5, 90f, true, null, Break());
            foreach (int n in new[] { 28, 25, 40, 30 }) Fight("om" + n, n, BattleElement.Water, 5, 60f, true, null, Once("lui1", 0.06f, s => s.Fighters[1].HopLeft > 0f), Once("lui2", 0.2f, s => s.Fighters[1].HopLeft > 0f), Once("lui3", 0.36f, s => s.Fighters[1].HopLeft > 0f));
            foreach (int n in new[] { 10, 30, 50, 60, 100 }) Fight("noi" + n, n, BattleElement.Light, 5, 90f, At("vao1", 1.75f), At("vao2", 2.5f), At("vao3", 3.4f), On("pha2", HuntEventKind.BossPhase, 0.7f, null), On("gian", HuntEventKind.Enrage, 0.7f, null), On("guc", HuntEventKind.Won, 0.9f, true), On("guc2", HuntEventKind.Won, 1.7f, true));
            foreach (int n in new[] { 3, 8, 13, 18, 23, 28, 33, 53, 58 }) Fight("san" + n, n, BattleElement.Water, 5, 7f, At("a", 2.5f), At("b", 5.4f));   // soi sân: cây, sậy, sen dùng chung với vườn
            foreach (int n in new[] { 10, 60 }) Fight("noithua" + n, n, BattleElement.Light, 5, 95f, true, null, On("thua1", HuntEventKind.Won, 1.4f, false), On("thua2", HuntEventKind.Won, 3f, false));
            foreach (int n in new[] { 27, 40 }) Fight("gio" + n, n, BattleElement.Water, 5, 105f, true, null, Once("con10", 0.35f, s => s.TimeLeft <= 10f), Once("con3", 0.1f, s => s.TimeLeft <= 3f), On("het", HuntEventKind.Won, 0.6f, null), On("the", HuntEventKind.Won, 3.2f, null));
            foreach (int n in new[] { 10, 50, 70, 80, 100 }) Fight("phim" + n, n, BattleElement.Light, 7, 60f, Enumerable.Range(0, 18).Select(i => At("s" + i.ToString("00"), 5.2f + i * (Environment.GetEnvironmentVariable("PHIM") is string st ? float.Parse(st, System.Globalization.CultureInfo.InvariantCulture) : 0.55f))).ToArray());   // cuộn phim: 10 giây đánh liền, xem nhịp trận
            Fight("dieu20", 20, BattleElement.Water, 5, 60f, true, null, Chase());
            Fight("dieu40", 40, BattleElement.Water, 5, 60f, true, null, Chase());
            Fight("dieu33", 33, BattleElement.Water, 5, 60f, true, null, Chase());
            Fight("thangA", 12, BattleElement.Light, 6, 60f, false, null, End(true));
            Fight("thangB", 33, BattleElement.Light, 6, 60f, false, null, End(true));
            Fight("thangC", 83, BattleElement.Water, 6, 60f, false, null, End(true));
            Fight("thangD", 30, BattleElement.Water, 6, 90f, false, null, End(true));   // hạ trùm: nhiều dòng thưởng nhất
            Fight("thuaA", 66, BattleElement.Shadow, 8, 95f, true, null, End(false));
            Fight("thuaB", 40, BattleElement.Fire, 8, 95f, true, null, End(false));
            Fight("len", 8, BattleElement.Fire, 3, 60f, false, (scene, session) =>
            {
                Run(0.6f);
                foreach (Button b in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
                    if (b.gameObject.name == "Go2") b.onClick.Invoke();
                Run(0.3f);
                Snap("len_a");
                Run(0.2f);
                Snap("len_b");
                Run(0.18f);
                Snap("len_c");
            }, On("ketqua", HuntEventKind.Won, 4.2f));
        }

        private static void Run(float seconds)
        {
            for (float t = 0f; t < seconds; t += 1f / 60f) UiDump.Run(1f / 60f, 1f / 60f);
        }

        private static Shot[] End(bool won) => new[]   // sự kiện Won ghi bên thắng
        {
            On("a_ko", HuntEventKind.Kill, 0.12f, null), On("b_ko", HuntEventKind.Kill, 0.6f, null), On("c_canh", HuntEventKind.Won, 0.98f, won), On("d_canh", HuntEventKind.Won, 1.62f, won), On("e_the", HuntEventKind.Won, 2.75f, won), On("f_the", HuntEventKind.Won, 4.4f, won),
        };

        private static bool IsBurst(DuelEvent e) => e.Value == (int)MonsterMove.Burst;

        /// <summary>Người chơi dí đối thủ ra viền tới lúc nó phá vây.</summary>
        private static Shot[] Break() => new[]
        {
            Once("ep", 0.1f, s => s.Cornered(1)), On("gong1", HuntEventKind.Telegraph, 0.14f, false, IsBurst), On("gong2", HuntEventKind.Telegraph, 0.42f, false, IsBurst), On("gong3", HuntEventKind.Telegraph, 0.68f, false, IsBurst),
            On("no1", HuntEventKind.Slam, 0.05f, false, IsBurst), On("no2", HuntEventKind.Slam, 0.16f, false, IsBurst), On("no3", HuntEventKind.Slam, 0.4f, false, IsBurst), On("no4", HuntEventKind.Slam, 0.8f, false, IsBurst),
            On("tat1", HuntEventKind.Attack, 0.04f, false, e => e.Value == (int)MonsterMove.Melee), On("tat2", HuntEventKind.Attack, 0.12f, false, e => e.Value == (int)MonsterMove.Melee),
        };

        /// <summary>Người chơi thả diều: quái chồm tới / nhảy lùi / vòng canh đỡ.</summary>
        private static Shot[] Chase() => new[]
        {
            On("chom1", HuntEventKind.Telegraph, 0.3f, false, e => e.Value == (int)MonsterMove.Leap), On("chom2", HuntEventKind.Attack, 0.2f, false, e => e.Value == (int)MonsterMove.Leap), On("chom3", HuntEventKind.Slam, 0.06f, false, e => e.Value == (int)MonsterMove.Leap),
            Once("lui1", 0.12f, s => s.Fighters[1].HopLeft > 0f), Once("vong1", 0f, s => s.Incoming(0, out float l, out float t) && l < t * 0.8f), Once("vong2", 0f, s => s.SwipeNow(0)),
        };

        private static Shot[] Boss() => new[]
        {
            On("lao", HuntEventKind.Telegraph, 0.3f, false), On("dap", HuntEventKind.Slam, 0.08f, null), On("pha2", HuntEventKind.BossPhase, 0.25f, null), On("pha2b", HuntEventKind.BossPhase, 0.8f, null),
            On("goi", HuntEventKind.Summon, 0.5f, null), On("gian", HuntEventKind.Enrage, 0.3f, null), On("bidanh", HuntEventKind.PetHurt, 0.08f, true, e => e.Value == 1), On("luat", HuntEventKind.Hazard, 0.1f, null),
            On("nechuan", HuntEventKind.PerfectDodge, 0.18f), On("phathe", HuntEventKind.Staggered, 0.15f, null), On("doihe", HuntEventKind.Shift, 0.3f, null), On("danhgian", HuntEventKind.Hit, 0.5f, true, e => e.Crit),
        };

        /// <summary>Phim: 1 khung mỗi 1/20 giây từ giây `from` kể từ lúc vào trận.</summary>
        private static Shot[] Film(float from, int frames, float fps = 20f) => Enumerable.Range(0, frames).Select(i => At("f" + i.ToString("000"), from + i / fps)).ToArray();

        private static Shot[] Hits() => new[]
        {
            On("cao1", HuntEventKind.Bite, 0.1f, true, e => e.Amount < 0.5f), On("cao3", HuntEventKind.Bite, 0.12f, true, e => e.Amount > 1.5f), On("gong", HuntEventKind.Skill, 0.35f), On("dichtuyet", HuntEventKind.Ultimate, 0.3f, false),
            On("trung", HuntEventKind.Hit, 0.06f, true, e => !e.Crit), On("chimang", HuntEventKind.Hit, 0.1f, true, e => e.Crit), On("bidanh", HuntEventKind.PetHurt, 0.08f, true, e => e.Value == 1),
            On("luot", HuntEventKind.Roll, 0.16f), On("nechuan", HuntEventKind.PerfectDodge, 0.18f), On("lien", HuntEventKind.Chain, 0.14f, true, e => e.Value >= 3), On("ket", HuntEventKind.Hit, 0.06f, true, e => (e.Tag & HuntHitTag.Finisher) != 0), On("vo", HuntEventKind.Pounce, 0.2f), Once("vuot", 0.05f, s => s.SwipeNow(0)), Once("sap", 0f, s => s.Incoming(0, out float l, out float n) && l < n * 0.75f && !s.SwipeNow(0)), On("chieu", HuntEventKind.Skill, 0.2f), On("chieu2", HuntEventKind.Skill, 0.75f),
            On("khien", HuntEventKind.Defend, 0.35f), On("tuyet1", HuntEventKind.Ultimate, 0.25f), On("tuyet2", HuntEventKind.Ultimate, 0.9f), On("tuyet3", HuntEventKind.Ultimate, 1.4f), On("hagu", HuntEventKind.Kill, 0.2f, null),
        };

        /// <summary>Vào tầng `floor` với bé hệ `mine` cùng tuổi đối thủ, chạy tới khi chụp đủ / hết `limit` giây.</summary>
        private static DuelScene Fight(string name, int floor, BattleElement mine, ulong seed, float limit, params Shot[] shots) => Fight(name, floor, mine, seed, limit, false, null, shots);

        private static DuelScene Fight(string name, int floor, BattleElement mine, ulong seed, float limit, bool lose, Action<DuelScene, DuelSession> after, params Shot[] shots)
        {
            if (!Want(name)) return null;
            bool pin = name.StartsWith("vay"), hug = name.StartsWith("om"), kite = name.StartsWith("dieu"), slow = name.StartsWith("gio");   // `lose` lúc này = máu dày, đánh hoài không gục để đủ thì giờ chụp
            FightScreen();
            foreach (GameObject g in GameObject.Roots.ToArray())
                if (g.name != "Main Camera" && g.name != "Sun") UnityEngine.Object.Destroy(g);
            GameConfig cfg = GameConfig.CreateDefault();
            TowerService tower = Tower(floor - 1, out EvolutionService evo);
            TowerFloor f = TowerBook.Get(floor);
            EvolutionStage stage = f.Stage;
            BattleElement el = stage >= EvolutionStage.Adult ? mine : BattleElement.None;   // bé người chơi chỉ có hệ từ Adult (G58)
            AdultForm form = stage >= EvolutionStage.Adult ? (AdultForm)(int)el : AdultForm.None;
            PetStats stats = StatsRules.Compute(stage, form, 1f, cfg.Stats);
            TowerFight fight = TowerFights.Build(f, HunterStats.From(stats), new BattleKit(el, (int)stage, (int)Species.Cat, 0), TowerService.FoeStatsFor(f, cfg.Stats), seed);
            PetService pets = _pets;
            PawAI.Pet.View.SpeciesAvatar.MineDna = pets.Current.Dna;
            PawAI.Pet.View.SpeciesAvatar.MineLook = Look(stage, form);
            var s = new ServiceLocator();
            s.Register(pets);
            s.Register(evo);
            s.Register<ILog>(new NullLog());
            var local = new LocalController();
            IDuelController player = pin || kite || hug ? new PressingPlayer(seed + 1, kite ? 0.9f : 0.3f) : new Player(seed + 1) { Lose = lose };
            var session = new DuelSession(fight.Sim, player, fight.Foe);
            var opt = new DuelOptions
            {
                Session = session, Local = local, FoeName = TowerFights.FoeNameFor(f, false), FoePlayer = f.Code + " · " + f.Theme.Name, FoeTitle = f.Boss && !f.Monster ? f.FoeTitle : null,
                FoeDna = FoeDna(f), FoeLook = Look(f.Stage, f.Stage >= EvolutionStage.Adult ? (AdultForm)(int)fight.FoeElement : AdultForm.None), Tower = f, Free = true, BackLabel = "Bản đồ tháp", Back = () => _went.Add("bản đồ"),
            };
            opt.Reward = x =>
            {
                DuelFighter me = x.Sim.Fighters[x.MySide];
                TowerResult r = tower.Complete(floor, x.Won, me.Hp01, x.Sim.Time, me.UsedGuard);
                opt.Again = () => _went.Add("tiếp");
                opt.AgainLabel = x.Won ? "Tầng " + (floor + 1) + (floor < TowerBook.Floors.Count && TowerBook.Get(floor + 1).Boss ? " · TRÙM" : "") : "Đánh lại";
                opt.AgainClimbs = x.Won;
                var d = new DuelReward { Stars = r.Won ? r.Stars : 0, NewStars = r.NewStars, Coins = r.Coins };
                if (!r.Won)
                {
                    d.Notes.Add("Thua không mất gì — đánh lại miễn phí!");
                    d.Notes.Add("Mẹo: " + f.Theme.HazardHint);
                    return d;
                }
                if (r.FirstClear) d.Notes.Add("Lần đầu qua " + f.Code + ": +" + r.FloorCoins + " Coin");
                if (r.TrialNew) d.Notes.Add("Đạt thử thách (" + TowerBook.TrialText(f.Trial) + "): +" + r.TrialCoins + " Coin");
                if (r.BossChest > 0)   // 2 dòng: 1 dòng dài quá thì chữ phải co nhỏ
                {
                    d.Notes.Add("Rương trùm: +" + r.BossChest + " Coin");
                    d.Notes.Add("Danh hiệu \"" + r.Title + "\"");
                }
                if (r.UnlockedBlock >= 0 && r.UnlockedBlock < TowerBook.Themes.Count) d.Notes.Add("Mở chủ đề mới: " + TowerBook.Themes[r.UnlockedBlock].Name + "!");
                return d;
            };
            UnityEngine.Random.InitState((int)seed);
            if (pin || kite || hug || slow)   // máu dày cho đủ thì giờ chụp
                foreach (DuelFighter x in fight.Sim.Fighters) x.Body.Hp = x.Body.MaxHp *= slow ? 14f : pin ? 3f : 2f;
            bool pushed = !pin;
            TowerArena.Prepare(f, fight.Sim);
            DuelScene scene = DuelScene.Enter(s, opt, () => _went.Add("rời"));
            var seen = new Dictionary<string, int>();
            float t = 0f;
            const float dt = 1f / 60f;
            while (t < limit && shots.Any(x => !x.Done))
            {
                if (!pushed && fight.Sim.Time > 0.6f)   // đặt sẵn đối thủ sát viền (bên phải màn), người chơi chặn phía trong
                {
                    pushed = true;
                    DuelFighter a = fight.Sim.Fighters[0], b = fight.Sim.Fighters[1];
                    float x = 0.94f, y = 0.34f, far = fight.Sim.Arena.EdgeAt(x, y) - b.Size - 0.15f, near = far - a.Size - b.Size - 0.3f;
                    b.Body.X = x * far;
                    b.Body.Y = y * far;
                    a.Body.X = x * near;
                    a.Body.Y = y * near;
                    b.CornerT = 10f;   // coi như đã bị ép đủ lâu
                }
                UiDump.Run(dt, dt);
                t += dt;
                if (_plain && t > 4.5f) typeof(DuelFx).GetField("_arena", Inside).SetValue(Field<DuelFx>(scene, "_fx"), fight.Sim.Fighters[1].Hp01 > 0.25f ? null : Field<TowerArena>(scene, "_arena"));   // so với bộ hiệu ứng cũ
                foreach (DuelEvent e in Field<List<DuelEvent>>(scene, "_events"))
                {
                    if (e.Side == session.MySide && IsDrawn(e.Kind)) Draw(scene, fight.Sim.Fighters[session.MySide], e.Kind);
                    string key = e.Side + ":" + e.Kind;
                    seen[key] = seen.TryGetValue(key, out int n) ? n + 1 : 1;
                    foreach (Shot x in shots)
                        if (!x.Done && x.Due < 0f && x.On != null && x.On == e.Kind && (x.Mine == null || x.Mine == (e.Side == session.MySide)) && (x.If == null || x.If(e))) x.Due = t + x.After;
                }
                foreach (Shot x in shots)
                    if (!x.Done && x.Due < 0f && x.State != null && fight.Sim.Time > 0.2f && x.State(fight.Sim)) x.Due = t + x.After;
                foreach (Shot x in shots)
                {
                    if (x.Done || !(x.At >= 0f && t >= x.At || x.Due >= 0f && t >= x.Due)) continue;
                    x.Done = true;
                    Snap(name + "_" + x.Tag);
                }
            }
            after?.Invoke(scene, session);
            Console.WriteLine(name + ": " + t.ToString("0.0") + " s, trận " + fight.Sim.Time.ToString("0.0") + " s, " + (session.Finished ? session.Won ? "thắng" : "thua" : "chưa xong") + ", máu " + fight.Sim.Fighters[0].Hp01.ToString("0.00") + " / " + fight.Sim.Fighters[1].Hp01.ToString("0.00")
                              + (shots.Any(x => !x.Done) ? ", KHÔNG chụp được: " + string.Join(" ", shots.Where(x => !x.Done).Select(x => x.Tag)) : "") + " | " + string.Join(" ", seen.Select(kv => kv.Key + "×" + kv.Value)));
            return scene;
        }

        private static void Snap(string name)
        {
            if (_tapping) return;
            SceneDump.Write(Path.Combine(_out, "3d"), name, new Vector3(300f, 0f, 0f), 17f);
            UiDump.Write(_out, name, "3d/" + name + "_main.png");
        }
    }
}
