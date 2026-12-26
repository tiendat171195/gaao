using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PawAI.Battle;
using PawAI.Battle.View;
using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using PawAI.Pet;
using UnityEngine;

namespace UiPreview
{
    /// <summary>
    /// Soi riêng sân 1vs1 (chỉ sân + 2 bé đứng, không chạy trận): soi&lt;0 ngày | 1 chiều | 2 tối&gt;_&lt;vao | danh | thang | thua&gt;.
    /// </summary>
    public static partial class Program
    {
        /// <summary>Trận 1vs1 thật (DuelScene trên sới hội làng): ra trận, đánh, thắng / thua / hòa / hết giờ, thẻ kết quả.</summary>
        private static void Bouts()
        {
            Shot[] intro = { At("a_dap", 0.32f), At("b_dap", 0.5f), At("c_doi", 0.8f), At("d_doi", 0.96f), At("e_vs", 1.75f), At("f_dem3", 2.5f), At("g_dem1", 3.95f), At("h_danh", 4.62f) };
            Bout("dauvao0", CourtLight.Day, BattleElement.Fire, BattleElement.Water, 3, 5f, 90f, false, false, intro);
            Bout("dauvao1", CourtLight.Dusk, BattleElement.Light, BattleElement.Shadow, 4, 5f, 90f, false, true, intro);
            Bout("dauvao2", CourtLight.Night, BattleElement.Steel, BattleElement.Light, 5, 5f, 90f, false, false, intro);
            Bout("dautran0", CourtLight.Day, BattleElement.Fire, BattleElement.Water, 11, 60f, 90f, false, false, Hits());
            Bout("quayD", CourtLight.Dusk, BattleElement.Fire, BattleElement.Shadow, 11, 60f, 90f, false, false, Film(FilmFrom, FilmFrames, FilmFps));
            Bout("dautran1", CourtLight.Dusk, BattleElement.Water, BattleElement.Steel, 5, 60f, 90f, false, false, Hits());
            Bout("dautran2", CourtLight.Night, BattleElement.Shadow, BattleElement.Fire, 7, 60f, 90f, false, false, Hits());
            Bout("dauthang0", CourtLight.Day, BattleElement.Light, BattleElement.Fire, 6, 95f, 90f, false, false, End(true));
            Bout("dauthang1", CourtLight.Dusk, BattleElement.Fire, BattleElement.Steel, 9, 95f, 90f, false, false, End(true));
            Bout("dauthang2", CourtLight.Night, BattleElement.Water, BattleElement.Fire, 6, 95f, 90f, false, true, End(true));
            Bout("dauthua0", CourtLight.Day, BattleElement.Shadow, BattleElement.Light, 8, 95f, 90f, true, false, End(false));
            Bout("dauthua2", CourtLight.Night, BattleElement.Fire, BattleElement.Water, 8, 95f, 90f, true, false, End(false));
            Bout("dauhoa", CourtLight.Day, BattleElement.Fire, BattleElement.Water, 8, 40f, 14f, true, false, Once("con10", 0.4f, x => x.TimeLeft <= 10f), Once("het", 1f, x => x.IsOver), Once("the", 3.4f, x => x.IsOver));
            Bout("dauhoa1", CourtLight.Day, BattleElement.Fire, BattleElement.Water, 8, 20f, 0.1f, true, false, Once("the", 3.4f, x => x.IsOver));   // hết giờ khi chưa ai mất máu
            Bout("daugio", CourtLight.Day, BattleElement.Fire, BattleElement.Water, 12, 40f, 13f, false, false, Once("con10", 0.4f, x => x.TimeLeft <= 10f), On("het", HuntEventKind.Won, 1f, null), On("the", HuntEventKind.Won, 3.4f, null));
        }

        /// <summary>1 trận 1vs1. `seconds` = giờ của trận, `idle` = mình đứng yên (trận hòa thì đối thủ cũng đứng yên), `practice` = đấu tập.</summary>
        private static void Bout(string name, CourtLight light, BattleElement mine, BattleElement his, ulong seed, float limit, float seconds, bool idle, bool practice, params Shot[] shots)
        {
            if (!Want(name)) return;
            FightScreen();
            foreach (GameObject g in GameObject.Roots.ToArray())
                if (g.name != "Main Camera" && g.name != "Sun") UnityEngine.Object.Destroy(g);
            GameConfig cfg = GameConfig.CreateDefault();
            Tower(1, out EvolutionService evo);
            Shader.SetGlobalFloat("_PawAINight", light == CourtLight.Night ? 1f : light == CourtLight.Dusk ? 0.3f : 0f);
            UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None)[0].transform.rotation = Quaternion.Euler(50f, 0f, 0f);
            HunterStats Stats(BattleElement e) => HunterStats.From(StatsRules.Compute(EvolutionStage.Adult, (AdultForm)(int)e, 1f, cfg.Stats));
            var sim = new DuelSimulation(Stats(mine), Stats(his), new BattleKit(mine, (int)EvolutionStage.Adult, (int)Species.Cat, 0), new BattleKit(his, (int)EvolutionStage.Adult, (int)Species.Cat, 0), seed, new DuelConfig { DurationSeconds = seconds });
            PetService pets = _pets;
            PawAI.Pet.View.SpeciesAvatar.MineDna = pets.Current.Dna;
            PawAI.Pet.View.SpeciesAvatar.MineLook = Look(EvolutionStage.Adult, (AdultForm)(int)mine);
            var s = new ServiceLocator();
            s.Register(pets);
            s.Register(evo);
            s.Register<ILog>(new NullLog());
            IDuelController foe = name == "dauhoa" ? new Player(seed + 7) { Lose = true } : (IDuelController)new BotController(idle ? 0.8f : 0.35f, seed + 7);
            var session = new DuelSession(sim, new Player(seed + 1) { Lose = idle }, foe);
            var opt = new DuelOptions
            {
                Session = session, Local = new LocalController(), FoeName = "Mun", FoePlayer = practice ? "Bot tập" : "Minh Khang", FoeTitle = practice ? null : "Vàng · Elo 1240",
                FoeDna = DnaGenerator.Random(new SeededRandom(seed * 31UL + 5UL, 23UL), 1, Species.Cat, 0), FoeLook = Look(EvolutionStage.Adult, (AdultForm)(int)his), Practice = practice, Free = true, Again = () => { },
                Reward = x =>
                {
                    if (practice) return new DuelReward { Notes = { "Đấu tập: không tính Elo" } };
                    int up = x.Won ? 18 : x.MyOutcome == BattleOutcome.Draw ? 1 : -14;
                    return new DuelReward { EloBefore = 1192, EloAfter = 1192 + up, Tier = x.Won ? "Vàng" : "Bạc", Promoted = x.Won, Coins = x.Won ? 35 : 10 };
                },
            };
            UnityEngine.Random.InitState((int)seed);
            TowerArena.PrepareCourt();
            DuelScene scene = DuelScene.Enter(s, opt, () => { });
            float t = 0f;
            const float dt = 1f / 60f;
            while (t < limit && shots.Any(x => !x.Done))
            {
                UiDump.Run(dt, dt);
                t += dt;
                foreach (DuelEvent e in Field<List<DuelEvent>>(scene, "_events"))
                {
                    if (e.Side == 0 && IsDrawn(e.Kind)) Draw(scene, sim.Fighters[0], e.Kind);
                    foreach (Shot x in shots)
                        if (!x.Done && x.Due < 0f && x.On == e.Kind && (x.Mine == null || x.Mine == (e.Side == 0)) && (x.If == null || x.If(e))) x.Due = t + x.After;
                }
                foreach (Shot x in shots)
                    if (!x.Done && x.Due < 0f && x.State != null && (sim.Time > 0.2f || sim.IsOver) && x.State(sim)) x.Due = t + x.After;
                foreach (Shot x in shots)
                {
                    if (x.Done || !(x.At >= 0f && t >= x.At || x.Due >= 0f && t >= x.Due)) continue;
                    x.Done = true;
                    Snap(name + "_" + x.Tag);
                }
            }
            Console.WriteLine(name + ": " + t.ToString("0.0") + " s, trận " + sim.Time.ToString("0.0") + " s, " + (session.Finished ? session.MyOutcome + " (" + session.Reason + ")" : "chưa xong") + ", máu " + sim.Fighters[0].Hp01.ToString("0.00") + " / " + sim.Fighters[1].Hp01.ToString("0.00")
                              + (shots.Any(x => !x.Done) ? ", KHÔNG chụp được: " + string.Join(" ", shots.Where(x => !x.Done).Select(x => x.Tag)) : ""));
        }

        private static void Courts()
        {
            foreach (CourtLight light in new[] { CourtLight.Day, CourtLight.Dusk, CourtLight.Night })
            foreach (string view in new[] { "vao", "dem", "danh", "thang", "thua" })
            {
                string name = "soi" + (int)light + "_" + view;
                if (!Want(name)) continue;
                FightScreen();
                foreach (GameObject g in GameObject.Roots.ToArray())
                    if (g.name != "Main Camera" && g.name != "Sun") UnityEngine.Object.Destroy(g);
                HunterStats stats = HunterStats.From(PawAI.Pet.StatsRules.Compute(PawAI.Pet.EvolutionStage.Adult, PawAI.Pet.AdultForm.Fire, 1f, PawAI.Core.GameConfig.CreateDefault().Stats));
                var sim = new DuelSimulation(stats, stats, new BattleKit(BattleElement.Fire, 4, 0, 0), new BattleKit(BattleElement.Water, 4, 0, 0), 5UL);
                Shader.SetGlobalFloat("_PawAINight", light == CourtLight.Night ? 1f : light == CourtLight.Dusk ? 0.3f : 0f);
                UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None)[0].transform.rotation = Quaternion.Euler(50f, 0f, 0f);
                var root = new GameObject("Scene").transform;
                root.position = new Vector3(300f, 0f, 0f);
                GlowFx glow = GlowFx.Create(root);
                TowerArena arena = TowerArena.CreateCourt(root, Camera.main, sim, 0, glow);
                arena.Ignite();
                const float asp = 1080f / 1920f;
                DuelFighter a = sim.Fighters[0], b = sim.Fighters[1];
                var hero = new System.Numerics.Vector2(a.X, a.Y);
                var mid = new System.Numerics.Vector2((a.X + b.X) * 0.5f, (a.Y + b.Y) * 0.5f);
                Vector3 gate = arena.GateAt - root.position;
                var gate2 = new System.Numerics.Vector2(gate.x, gate.z);
                float facing = TowerDuelCam.GateAngle(sim, 0), far = System.Numerics.Vector2.Distance(hero, new System.Numerics.Vector2(b.X, b.Y));
                DuelView fight = TowerDuelCam.Fight(far, asp), v = fight;
                if (view == "vao") v = TowerDuelCam.Intro(1.2f, 2.2f, 4.6f, fight, asp);
                if (view == "dem") v = TowerDuelCam.Intro(3.3f, 2.2f, 4.6f, fight, asp);
                if (view == "thang")
                {
                    TowerDuelCam.Podium(sim, gate2.X, gate2.Y, asp, out float px, out float py);
                    hero = new System.Numerics.Vector2(px, py);
                    v = TowerDuelCam.Win(9f, fight, asp, TowerDuelCam.WinTurn(facing, hero, gate2));
                    arena.OpenGate();
                }
                if (view == "thua")
                {
                    v = TowerDuelCam.Lose(9f, fight, asp, TowerDuelCam.LoseTurn(sim, 0, facing, asp, out float lx, out float ly));
                    b.Body.X = lx;
                    b.Body.Y = ly;
                }
                if (view == "danh" || view == "dem") arena.Battle(true);
                for (int k = 0; k < 2; k++)
                {
                    DuelFighter f = sim.Fighters[k], o = sim.Fighters[1 - k];
                    var at = k == 0 ? hero : new System.Numerics.Vector2(f.X, f.Y);
                    ActorModel cat = ActorModel.Add(root, k == 0 ? "Pets/Species/Cat_Adult_Fire" : "Pets/Species/Cat_Adult_Water", 0.95f);
                    cat.transform.localPosition = new Vector3(at.X, 0f, at.Y);
                    float yaw = view == "thang" && k == 0 ? Mathf.Atan2(-gate.x, -gate.z) * Mathf.Rad2Deg : Mathf.Atan2(o.X - at.X, o.Y - at.Y) * Mathf.Rad2Deg;
                    cat.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                }
                arena.Watch = root.position;
                Transform cam = Camera.main.transform;
                for (int i = 0; i < 150; i++)
                {
                    Time.deltaTime = 1f / 60f;
                    Time.time += Time.deltaTime;
                    TowerDuelCam.Place(v, mid, hero, gate2, facing, out System.Numerics.Vector3 eye, out System.Numerics.Vector3 look);
                    cam.position = root.position + new Vector3(eye.X, eye.Y, eye.Z);
                    cam.rotation = Quaternion.LookRotation(new Vector3(look.X - eye.X, look.Y - eye.Y, look.Z - eye.Z));
                    Camera.main.fieldOfView = v.Fov;
                    arena.Frame(1f / 60f);
                }
                SceneDump.Write(Path.Combine(_out, "3d"), name, root.position, 17f);
                File.WriteAllText(Path.Combine(_out, name + ".json"), "{\"pxW\":1080,\"pxH\":1920,\"nodes\":[]}");
                arena.Release();
            }
        }
    }
}
