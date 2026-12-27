using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PawAI.Battle;
using PawAI.Battle.View;
using PawAI.Core;
using PawAI.Garden.View;
using PawAI.Pet;
using UnityEngine;

namespace UiPreview
{
    /// <summary>
    /// Ra chiêu bằng lá bùa (Dat 25/12), chạy nguyên HuntScene / DuelScene với ngón tay theo kịch bản: raquai_cham, raquai_keo (chạm / kéo lá bùa rồi vẽ theo nét sáng),
    /// raquai_tuve (vẽ tự do), rahoi_* (chạm lá đang hồi) và radau_* cho 1vs1. Mỗi cảnh chụp <see cref="CastFps"/> khung/giây, ghi chỗ ngón tay vào &lt;cảnh&gt;.finger
    /// ("khung x y chạm") để ghép phim.
    /// </summary>
    public static partial class Program
    {
        private const float CastFps = 15f;

        private sealed class Hand : IPointerInput
        {
            public Vector2 At;
            public bool Down;
            private bool _was;

            public PointerSample Read()
            {
                PointerPhase p = Down ? _was ? PointerPhase.Moved : PointerPhase.Began : _was ? PointerPhase.Ended : PointerPhase.None;
                _was = Down;
                return new PointerSample { Phase = p, Position = At, Count = Down ? 1 : 0, Time = Time.unscaledTime };
            }
        }

        /// <summary>Kịch bản: từng bước = (giây, ngón tay ở đâu lúc k 0..1 của bước đó, có chạm không).</summary>
        private sealed class Act
        {
            public float Seconds;
            public Func<float, Vector2> At;
            public bool Down;
        }

        private static List<Act> CastScript(string kind, Func<Vector2> card, Shape shape, Func<(Vector2 c, float size)> guide, Vector2 free)
        {
            List<GPoint> path = RunePath.Fitted(shape);
            Vector2 On(Vector2 c, float size, float k)
            {
                GPoint p = RunePath.At(path, k);
                return c + new Vector2(p.X - 0.5f, p.Y - 0.5f) * size;
            }
            var a = new List<Act> { new Act { Seconds = 0.5f, At = k => free } };
            if (kind == "ne")   // vuốt né: 2 cú, chéo lên phải rồi sang trái
            {
                a.Add(new Act { Seconds = 0.13f, Down = true, At = k => free + new Vector2(260f, 170f) * k });
                a.Add(new Act { Seconds = 0.8f, At = k => free + new Vector2(260f, 170f) });
                a.Add(new Act { Seconds = 0.13f, Down = true, At = k => free + new Vector2(-300f, 20f) * k });
                a.Add(new Act { Seconds = 0.6f, At = k => free + new Vector2(-300f, 20f) });
                return a;
            }
            if (kind == "tuve")
            {
                a.Add(new Act { Seconds = 0.75f, Down = true, At = k => On(free, 330f, k) });
                a.Add(new Act { Seconds = 1.5f, At = k => On(free, 330f, 1f) });
                return a;
            }
            if (kind == "keo") a.Add(new Act { Seconds = 0.45f, Down = true, At = k => card() + new Vector2(20f * k, 330f * k * k * (3f - 2f * k)) });
            else a.Add(new Act { Seconds = 0.12f, Down = true, At = k => card() });
            a.Add(new Act { Seconds = 0.9f, At = k => kind == "keo" ? card() + new Vector2(20f, 330f) : card() });
            if (kind == "hoi") return a;
            a.Add(new Act { Seconds = 1.2f, Down = true, At = k => On(guide().c, guide().size, k) });
            a.Add(new Act { Seconds = 1.5f, At = k => On(guide().c, guide().size, 1f) });
            return a;
        }

        /// <summary>Chạy kịch bản, chụp đều khung, ghi chỗ ngón tay.</summary>
        private static void PlayCast(string name, Hand hand, List<Act> acts, Func<string> state)
        {
            const float dt = 1f / 60f;
            float t = 0f, shot = 0f;
            int n = 0;
            var log = new List<string>();
            foreach (Act a in acts)
                for (float s = 0f; s < a.Seconds; s += dt)
                {
                    hand.Down = a.Down;
                    hand.At = a.At(Mathf.Clamp01(s / Mathf.Max(dt, a.Seconds - dt)));
                    UiDump.Run(dt, dt);
                    if ((t += dt) < shot) continue;
                    shot += 1f / CastFps;
                    log.Add(n + " " + hand.At.x.ToString("0") + " " + hand.At.y.ToString("0") + " " + (hand.Down ? 1 : 0));
                    UiDump.Write(_out, name + "_f" + n++.ToString("000"), "3d/arena.png");
                }
            File.WriteAllLines(Path.Combine(_out, name + ".finger"), log);
            Console.WriteLine(name + ": " + n + " khung, " + state());
        }

        private static (Vector2 c, float size) GuideOf(object scene)
        {
            var t = Field<RuneTrace>(scene, "_trace");
            return (new Vector2(t.CX, t.CY) * Screen.height, t.Size * Screen.height);
        }

        private static void Casts()
        {
            UiDump.Glows = true;
            foreach (string kind in new[] { "cham", "keo", "tuve", "hoi" })
            {
                string k = kind;
                CastIn("raquai_" + k, scene =>
                {
                    var sim = Field<HuntSession>(scene, "_session").Sim;
                    var hud = Field<HuntHud>(scene, "_hud");
                    Shape s = k == "tuve" ? Shape.Z : k == "keo" ? Shape.Spiral : Shape.V;
                    var hand = new Hand();
                    typeof(HuntScene).GetField("_input", Inside).SetValue(scene, hand);
                    if (k == "hoi") Field<float[]>(sim, "_shapeCd")[(int)s] = 5f;
                    typeof(HuntSimulation).GetField("_storm", Inside).SetValue(sim, 0f);
                    hud.Hint(null, 0f);
                    int before = sim.ShapesDrawn;
                    PlayCast("raquai_" + k, hand, CastScript(k, () => hud.ChipCenter(s), s, () => GuideOf(scene), new Vector2(540f, 1000f)), () => "ra chiêu " + (sim.ShapesDrawn - before));
                });
            }
            foreach (string kind in new[] { "cham", "keo", "tuve", "hoi", "ne", "sau" }) CastDuel(kind);   // sau = mang đủ 6 chiêu (G96), chạm lá Lốc
            UiDump.Glows = false;
        }

        /// <summary>1vs1 với tay người thật (LocalController), đối thủ máy đánh lỏng tay; chờ tới lúc lá bùa cần dùng đã sẵn sàng.</summary>
        private static void CastDuel(string kind)
        {
            string name = "radau_" + kind;
            if (!Want(name)) return;
            if (Screen.width != 1080 || Screen.height != 1920) Screen.Set(1080, 1920);
            foreach (GameObject g in GameObject.Roots.ToArray())
                if (g.name != "Main Camera" && g.name != "Sun") UnityEngine.Object.Destroy(g);
            GameConfig cfg = GameConfig.CreateDefault();
            Tower(1, out EvolutionService evo);
            HunterStats Stats(BattleElement e) => HunterStats.From(StatsRules.Compute(EvolutionStage.Adult, (AdultForm)(int)e, 1f, cfg.Stats));
            BattleKit Kit(BattleElement e)
            {
                var k = new BattleKit(e, (int)EvolutionStage.Adult, (int)Species.Cat, 0);
                return kind == "sau" ? k.WithMoves(SkillBook.Loadout(0, SkillBook.Everything, k)) : k;
            }
            var sim = new DuelSimulation(Stats(BattleElement.Fire), Stats(BattleElement.Water), Kit(BattleElement.Fire), Kit(BattleElement.Water), 11UL, new DuelConfig { DurationSeconds = 90f });
            PawAI.Pet.View.SpeciesAvatar.MineDna = _pets.Current.Dna;
            PawAI.Pet.View.SpeciesAvatar.MineLook = Look(EvolutionStage.Adult, AdultForm.Fire);
            var s = new ServiceLocator();
            s.Register(_pets);
            s.Register(evo);
            s.Register<ILog>(new NullLog());
            var me = new LocalController();
            var session = new DuelSession(sim, me, new BotController(0.2f, 18UL));
            var opt = new DuelOptions { Session = session, Local = me, FoeName = "Mun", FoePlayer = "Bot tập", FoeDna = _pets.Current.Dna, FoeLook = Look(EvolutionStage.Adult, AdultForm.Water), Practice = true, Free = true, Again = () => { }, Reward = x => new DuelReward() };
            UnityEngine.Random.InitState(11);
            TowerArena.PrepareCourt();
            DuelScene scene = DuelScene.Enter(s, opt, () => { });
            var hand = new Hand();
            typeof(DuelScene).GetField("_input", Inside).SetValue(scene, hand);
            var coach = Field<RuneCoach>(scene, "_coach");
            foreach (Shape known in Field<Shape[]>(scene, "_runes")) coach.Know(known);
            int slot = kind == "tuve" ? 0 : kind == "hoi" ? 3 : 1;
            if (kind == "sau") slot = Array.IndexOf(Field<Shape[]>(scene, "_runes"), Shape.Spiral);
            DuelAction act = kind == "sau" ? DuelMoves.ActionOf(SkillId.Twister) : slot == 0 ? DuelAction.Pounce : slot == 1 ? DuelAction.Skill : DuelAction.Ultimate;
            for (float t = 0f; t < 30f && !(sim.Time > 2.5f && (kind == "hoi" || sim.ReadyIn(0, act) <= 0f)); t += 1f / 60f) UiDump.Run(1f / 60f, 1f / 60f);
            var hud = Field<DuelHud>(scene, "_hud");
            PlayCast(name, hand, CastScript(kind == "sau" ? "cham" : kind, () => hud.ChipCenter(slot), Field<Shape[]>(scene, "_runes")[slot == 3 ? 2 : slot], () => GuideOf(scene), new Vector2(540f, 900f)),
                     () => "chiêu còn hồi " + sim.ReadyIn(0, act).ToString("0.0") + " giây");
        }

        /// <summary>Vào màn săn 4-3, để bot đánh 9 giây cho quái ra đông rồi trao tay.</summary>
        private static void CastIn(string name, Action<HuntScene> play)
        {
            if (!Want(name)) return;
            HuntScene got = null;
            HuntPath("*" + name, 32, BattleElement.Fire, new[] { HWhen("sansang", 0f, (s, f) =>
            {
                got = s;
                HuntSimulation m = f.Sim;
                return m.Time > 6f && !m.Storming && !m.StormReady && !f.Down && !m.Hunter.OnPath && m.QueuedStrokes == 0 && m.Monsters.Count(x => x.IsAlive && x.Entered) >= 4 && m.ShapeReady(Shape.V) && m.ShapeReady(Shape.Z) && m.ShapeReady(Shape.Spiral);
            }) }, 60f, 1.3f);
            if (got != null) play(got);
        }
    }
}
