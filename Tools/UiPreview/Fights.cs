using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PawAI.Battle;
using PawAI.Battle.View;
using PawAI.Core;
using PawAI.Pet;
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
            public float After, At = -1f, Due = -1f;
            public bool Done;
        }

        private static Shot At(string tag, float t) => new Shot { Tag = tag, At = t };
        private static Shot On(string tag, HuntEventKind kind, float after, bool? mine = true, Func<DuelEvent, bool> when = null) => new Shot { Tag = tag, On = kind, After = after, Mine = mine, If = when };

        /// <summary>Người chơi giả: bot giỏi, thêm đỡ đòn lúc loé vàng / lướt né sát giờ (xen kẽ) để có đủ thứ mà chụp. `Lose` = đứng yên chịu đòn.</summary>
        private sealed class Player : IDuelController
        {
            private readonly BotController _bot;
            private int _n;
            private bool _was;
            public bool Lose;

            public Player(ulong seed, float skill = 0.85f) => _bot = new BotController(skill, seed);

            public DuelCommand Think(DuelSimulation sim, int side)
            {
                DuelCommand c = _bot.Think(sim, side);
                if (Lose) return DuelCommand.Move(0f, 0f);
                bool now = sim.Parryable(side);
                if (now && !_was) _n++;
                _was = now;
                if (!now) return c;
                if (_n % 2 == 1) return DuelCommand.Move(0f, 0f, DuelAction.Pounce);
                DuelFighter me = sim.Fighters[side], foe = sim.Fighters[1 - side];
                float x = me.X - foe.X, y = me.Y - foe.Y, m = MathF.Max(0.1f, MathF.Sqrt(x * x + y * y));
                return sim.RollReady(side) ? DuelCommand.Roll(-y / m, x / m) : c;
            }
        }

        private const BindingFlags Inside = BindingFlags.Instance | BindingFlags.NonPublic;

        private static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, Inside).GetValue(o);

        /// <summary>Bé vừa ra chiêu: hiện nét ấn như người chơi vừa vẽ xong (bot ra lệnh thẳng nên không có nét).</summary>
        private static void Draw(DuelScene scene, DuelFighter me, bool ult)
        {
            var g = Field<DuelGestures>(scene, "_gestures");
            Shape rune = ult ? g.UltimateRune : g.SkillRune;
            Field<GestureLayer>(scene, "_layer").RuneHit(new Vector2(Screen.width * 0.5f, Screen.height * 0.42f), Screen.height * 0.17f, rune, 2, (ult ? me.UltimateDef : me.SkillDef)?.Name ?? "", true);
            Field<RuneCoach>(scene, "_coach").Cast(rune);
        }

        /// <summary>FX_PLAIN=1: tắt lớp hiệu ứng riêng của sân tháp khi đánh (xem lớp nào che bé).</summary>
        private static readonly bool _plain = Environment.GetEnvironmentVariable("FX_PLAIN") == "1";

        private static void Fights()
        {
            Fight("introA", 8, BattleElement.Fire, 3, 5f, At("a_dap", 0.3f), At("b_dap", 0.5f), At("c_khoi", 0.86f), At("d_hien", 1.06f), At("e_vs", 1.75f), At("f_dem3", 2.5f), At("g_dem1", 3.95f), At("h_danh", 4.62f));
            Fight("introB", 30, BattleElement.Water, 3, 5f, At("a_dap", 0.4f), At("c_khoi", 0.86f), At("d_hien", 1.06f), At("e_vs", 1.75f), At("f_dem2", 3.2f), At("h_danh", 4.62f));
            Fight("tranA", 58, BattleElement.Fire, 11, 60f, Hits());
            Fight("tranB", 63, BattleElement.Water, 5, 60f, Hits());
            Fight("tranC", 34, BattleElement.Light, 7, 60f, Hits());
            Fight("introC", 90, BattleElement.Light, 4, 5f, At("b_dap", 0.5f), At("d_hien", 1.06f), At("e_vs", 1.75f), At("g_dem1", 3.95f), At("h_danh", 4.62f));
            Fight("trumA", 50, BattleElement.Water, 9, 90f, Boss());
            Fight("trumB", 90, BattleElement.Light, 4, 90f, Boss());
            foreach (int n in new[] { 23, 30, 35, 40 }) Fight("quai" + n, n, BattleElement.Water, 9, 12f, At("a", 1.9f), At("b", 6f), On("c", HuntEventKind.Hit, 0.1f, true));
            Fight("thangA", 12, BattleElement.Light, 6, 60f, false, null, End(true));
            Fight("thangB", 33, BattleElement.Light, 6, 60f, false, null, End(true));
            Fight("thangC", 83, BattleElement.Water, 6, 60f, false, null, End(true));
            Fight("thuaA", 66, BattleElement.Shadow, 8, 95f, true, null, End(false));
            Fight("thuaB", 40, BattleElement.Fire, 8, 95f, true, null, End(false));
            Fight("len", 8, BattleElement.Fire, 3, 60f, false, (scene, session) =>
            {
                Run(0.6f);
                foreach (Button b in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
                    if (b.gameObject.name == "Go1") b.onClick.Invoke();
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

        private static Shot[] Boss() => new[]
        {
            On("lao", HuntEventKind.Telegraph, 0.3f, false), On("dap", HuntEventKind.Slam, 0.08f, null), On("pha2", HuntEventKind.BossPhase, 0.25f, null), On("pha2b", HuntEventKind.BossPhase, 0.8f, null),
            On("goi", HuntEventKind.Summon, 0.5f, null), On("gian", HuntEventKind.Enrage, 0.3f, null), On("bidanh", HuntEventKind.PetHurt, 0.08f, true, e => e.Value == 1), On("luat", HuntEventKind.Hazard, 0.1f, null),
            On("nechuan", HuntEventKind.PerfectDodge, 0.18f), On("phathe", HuntEventKind.Staggered, 0.15f, null), On("doihe", HuntEventKind.Shift, 0.3f, null), On("danhgian", HuntEventKind.Hit, 0.5f, true, e => e.Crit),
        };

        private static Shot[] Hits() => new[]
        {
            On("trung", HuntEventKind.Hit, 0.06f, true, e => !e.Crit), On("chimang", HuntEventKind.Hit, 0.1f, true, e => e.Crit), On("bidanh", HuntEventKind.PetHurt, 0.08f, true, e => e.Value == 1),
            On("luot", HuntEventKind.Roll, 0.16f), On("nechuan", HuntEventKind.PerfectDodge, 0.18f), On("do", HuntEventKind.Parry, 0.12f), On("chieu", HuntEventKind.Skill, 0.2f), On("chieu2", HuntEventKind.Skill, 0.75f),
            On("khien", HuntEventKind.Defend, 0.35f), On("tuyet1", HuntEventKind.Ultimate, 0.25f), On("tuyet2", HuntEventKind.Ultimate, 0.9f), On("tuyet3", HuntEventKind.Ultimate, 1.4f), On("hagu", HuntEventKind.Kill, 0.2f, null),
        };

        /// <summary>Vào tầng `floor` với bé hệ `mine` cùng tuổi đối thủ, chạy tới khi chụp đủ / hết `limit` giây.</summary>
        private static DuelScene Fight(string name, int floor, BattleElement mine, ulong seed, float limit, params Shot[] shots) => Fight(name, floor, mine, seed, limit, false, null, shots);

        private static DuelScene Fight(string name, int floor, BattleElement mine, ulong seed, float limit, bool lose, Action<DuelScene, DuelSession> after, params Shot[] shots)
        {
            if (!Want(name)) return null;
            if (Screen.width != 1080 || Screen.height != 1920) Screen.Set(1080, 1920);
            foreach (GameObject g in GameObject.Roots.ToArray())
                if (g.name != "Main Camera" && g.name != "Sun") UnityEngine.Object.Destroy(g);
            GameConfig cfg = GameConfig.CreateDefault();
            TowerService tower = Tower(floor - 1, out EvolutionService evo);
            TowerFloor f = TowerBook.Get(floor);
            EvolutionStage stage = f.Stage;
            BattleElement el = stage == EvolutionStage.Baby ? BattleElement.None : mine;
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
            var session = new DuelSession(fight.Sim, new Player(seed + 1) { Lose = lose }, fight.Foe);
            var opt = new DuelOptions
            {
                Session = session, Local = local, FoeName = TowerFights.FoeNameFor(f, false), FoePlayer = f.Code + " · " + f.Theme.Name, FoeTitle = f.Boss && !f.Monster ? f.FoeTitle : null,
                FoeDna = FoeDna(f), FoeLook = Look(f.Stage, f.Stage >= EvolutionStage.Adult ? (AdultForm)(int)fight.FoeElement : AdultForm.None), Tower = f, Free = true, BackLabel = "Bản đồ tháp", Back = () => { },
            };
            opt.Reward = x =>
            {
                DuelFighter me = x.Sim.Fighters[x.MySide];
                TowerResult r = tower.Complete(floor, x.Won, me.Hp01, x.Sim.Time, me.UsedGuard);
                opt.Again = () => { };
                opt.AgainLabel = x.Won ? "Tầng " + (floor + 1) : "Đánh lại";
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
                if (r.BossChest > 0) d.Notes.Add("Rương trùm: +" + r.BossChest + " Coin · danh hiệu \"" + r.Title + "\"");
                if (r.UnlockedBlock >= 0 && r.UnlockedBlock < TowerBook.Themes.Count) d.Notes.Add("Mở chủ đề mới: " + TowerBook.Themes[r.UnlockedBlock].Name + "!");
                if (r.Stars < 3) d.Notes.Add("Thêm 1 sao nữa để đủ 3 sao");
                return d;
            };
            UnityEngine.Random.InitState((int)seed);
            TowerArena.Prepare(f, fight.Sim);
            DuelScene scene = DuelScene.Enter(s, opt, () => { });
            var seen = new Dictionary<string, int>();
            float t = 0f;
            const float dt = 1f / 60f;
            while (t < limit && shots.Any(x => !x.Done))
            {
                UiDump.Run(dt, dt);
                t += dt;
                if (_plain && t > 4.5f) typeof(DuelFx).GetField("_arena", Inside).SetValue(Field<DuelFx>(scene, "_fx"), fight.Sim.Fighters[1].Hp01 > 0.25f ? null : Field<TowerArena>(scene, "_arena"));   // so với bộ hiệu ứng cũ
                foreach (DuelEvent e in Field<List<DuelEvent>>(scene, "_events"))
                {
                    if (e.Side == session.MySide && (e.Kind == HuntEventKind.Skill || e.Kind == HuntEventKind.Ultimate)) Draw(scene, fight.Sim.Fighters[session.MySide], e.Kind == HuntEventKind.Ultimate);
                    string key = e.Side + ":" + e.Kind;
                    seen[key] = seen.TryGetValue(key, out int n) ? n + 1 : 1;
                    foreach (Shot x in shots)
                        if (!x.Done && x.Due < 0f && x.On == e.Kind && (x.Mine == null || x.Mine == (e.Side == session.MySide)) && (x.If == null || x.If(e))) x.Due = t + x.After;
                }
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
            SceneDump.Write(Path.Combine(_out, "3d"), name, new Vector3(300f, 0f, 0f), 17f);
            UiDump.Write(_out, name, "3d/" + name + "_main.png");
        }
    }
}
