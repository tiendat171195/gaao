using System;
using System.Globalization;
using System.Linq;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.View;
using PawAI.Pet;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace GardenShot
{
    /// <summary>
    /// Bàn cờ ca-rô 2 bé vẽ trên đất (G113), dựng bằng đúng BoardView + BoardBed của game, trong vườn thật:
    ///   -board=clear,line,X..O..X..[,strike,at]   cỏ tróc 0..1, 4 đường kẻ tới 0..4, 9 ô (X / O / x / o = mới vạch nửa / .)
    ///   -cats=dáng,ô hoặc L / R,hướng,màu;...     bé nào đứng đâu (model dáng sẵn Posed/&lt;dáng&gt;, không có thì Cat_Teen đứng thẳng)
    /// </summary>
    internal static class BoardPreview
    {
        private static readonly Color[] Coats = { new Color(1f, 0.97f, 0.92f), new Color(1f, 0.74f, 0.46f), new Color(0.66f, 0.7f, 0.78f), new Color(0.95f, 0.85f, 0.7f) };

        internal static void Build(Transform parent, string[] args)
        {
            string a = args.FirstOrDefault(q => q.StartsWith("-board="));
            if (a == null) return;
            string[] p = a.Substring(7).Split(',');
            float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
            var b = new MeetBoard(PlayDate.Field + PlayDate.BoardSpot, 0.62f) { Clear = F(p[0]) };
            float lines = F(p[1]);
            for (int i = 0; i < 4; i++) b.Lines[i] = Mathf.Clamp01(lines - i);
            for (int i = 0; i < 9; i++)
            {
                char c = p[2][i];
                b.Marks[i] = char.ToUpperInvariant(c) == 'X' ? 1 : char.ToUpperInvariant(c) == 'O' ? 2 : 0;
                b.Drawn[i] = b.Marks[i] == 0 ? 0f : char.IsLower(c) ? 0.55f : 1f;
            }
            if (p.Length > 3)
            {
                b.Strike = int.Parse(p[3]);
                b.StrikeAt = F(p[4]);
            }
            b.Touch();
            BoardView view = BoardView.Create(parent);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            view.Show(b, 0.1f, true);
            Console.WriteLine("bàn cờ: dựng " + clock.ElapsedMilliseconds + " ms, tâm " + b.Center + " nửa cạnh " + b.Half);
            clock.Restart();
            for (int i = 0; i < 20; i++)
            {
                b.Touch();
                view.Show(b, 0.1f);
            }
            Console.WriteLine("vẽ lại: " + (clock.ElapsedMilliseconds / 20f).ToString("0.0") + " ms / lần");

            string cats = args.FirstOrDefault(q => q.StartsWith("-cats="));
            foreach (string c in cats == null ? new string[0] : cats.Substring(6).Split(';'))
            {
                string[] q = c.Split(',');
                float yaw = F(q[2]);
                Vector3 facing = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                NVec2 at = q[1] == "L" ? b.Center + new NVec2(-b.Half - 0.56f, 0f) : q[1] == "R" ? b.Center + new NVec2(b.Half + 0.56f, 0f)
                         : b.CellAt(int.Parse(q[1])) - new NVec2(facing.x, facing.z) * 0.3f;
                GameObject prefab = Resources.Load<GameObject>("Posed/" + q[0]);
                bool posed = prefab != null;
                GameObject cat = UnityEngine.Object.Instantiate(prefab ?? Resources.Load<GameObject>("Pets/Species/Cat_Teen"));
                cat.transform.SetParent(parent, false);
                cat.transform.position = at.ToGarden() + Vector3.up * view.Lift(at);
                cat.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                cat.transform.localScale = Vector3.one * (posed ? 0.9f : 0.62f);
                var fur = new Material(Shader.Find("PawAI/Model")) { color = Coats[int.Parse(q[3])] };
                fur.SetTexture("_BaseMap", Resources.Load<Texture2D>("ModelTextures/Cat_Teen_Albedo"));
                foreach (MeshRenderer r in cat.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = fur;
            }
        }

        /// <summary>
        /// -visit=khôn mình,khôn bạn,mầm[,ai]: chạy đúng VisitView + PlayDate + BoardView của game từ lúc gặp tới hết buổi chơi cờ, in câu kể + mây suy nghĩ, chụp dọc đường.
        /// "ai" = bộ não AI giả trả lời sau 1,5 giây (không có LLM ở đây).
        /// </summary>
        internal static int Visit(Transform parent, Camera cam, string outDir, string[] args)
        {
            string[] q = args.First(a => a.StartsWith("-visit=")).Substring(7).Split(',');
            float F(int k) => float.Parse(q[k], CultureInfo.InvariantCulture);
            bool ai = q.Length > 3;
            UnityEngine.Random.InitState(int.Parse(q[2]));
            PetWays mine = PetWays.Neighbour("mochi" + q[2], 3), theirs = PetWays.Neighbour("bơ" + q[2], 3);
            var dna = DnaGenerator.Random(new PawAI.Core.SeededRandom(3));
            VisitGuest G(string name, PetWays w, float wit) => new VisitGuest { Name = name, Dna = dna, Stage = EvolutionStage.Teen, Ways = w, Mind = BoardMind.Make(wit, w.Manner) };
            bool left = false, closing = false;
            VisitView v = VisitView.Create(parent, cam, null, new GardenConfig(), new VisitPlan { Mine = G("Mochi", mine, F(0)), Theirs = G("Bơ", theirs, F(1)), Title = "", Sub = "", Bond = 2 }, () => left = true);
            v.Closing += () => closing = true;
            VisitHud hud = VisitHud.Last;
            int games = 0, frame = 0, shot = 0;
            float answer = -1f;
            Action<int, string> reply = null;
            if (ai)
            {
                v.Date.AskMind = (options, facts, done) =>
                {
                    Console.WriteLine("  hỏi AI: " + string.Join(" | ", options) + " || " + facts);
                    reply = done;
                    answer = 1.5f;
                    return true;
                };
                v.Date.BoardPlayed += g => v.Speak("Ván này vui ghê");
            }
            v.Date.BoardPlayed += g => games++;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            double worst = 0;
            void Frame()
            {
                const float dt = 1f / 30f;
                Time.deltaTime = Time.unscaledDeltaTime = dt;
                Time.time += dt;
                if (answer > 0f && (answer -= dt) <= 0f) reply(0, "Con thích ô này");
                double t = clock.Elapsed.TotalMilliseconds;
                v.Tick();
                worst = Math.Max(worst, clock.Elapsed.TotalMilliseconds - t);
                foreach (MonoBehaviour m in v.GetComponentsInChildren<MonoBehaviour>(false)) if (m.enabled && m != v) m.Tick();
                foreach (string l in hud.Log) Console.WriteLine((frame / 30f).ToString("000.0") + " " + l);
                hud.Log.Clear();
                frame++;
                System.Threading.Thread.Sleep(1);   // nền bàn cờ tính ở luồng phụ: ở đây 1 khung chạy nhanh hơn đời thật nhiều lần
            }
            void Shoot(string name)
            {
                cam.transform.rotation = Quaternion.Euler(50f, 0f, 0f);
                cam.transform.position = v.Focus.position + Vector3.up * 0.5f - cam.transform.forward * 7f;
                Raster.ShadowAt = v.Focus.position;
                Raster.TexDir = args.First(a => a.StartsWith("-tex=")).Substring(5);
                var r = new Raster(600, 520);
                r.Draw(cam);
                System.IO.Directory.CreateDirectory(outDir);
                using var f = System.IO.File.Create(System.IO.Path.Combine(outDir, (shot++).ToString("00") + "_" + name + ".ppm"));
                f.Write(System.Text.Encoding.ASCII.GetBytes("P6\n600 520\n255\n"));
                f.Write(r.Finish(0.35f, 8f));
            }
            bool Until(Func<bool> when, float seconds)
            {
                for (int i = 0; i < seconds * 30f; i++)
                {
                    if (when()) return true;
                    Frame();
                }
                return false;
            }
            PlayDate d = v.Date;
            Until(() => d.Act != MeetAct.Greet, 30f);
            hud.Press(MeetAct.Board);
            if (!Until(() => d.Board != null && d.Board.Clear > 0.5f, 40f)) throw new Exception("không bắt đầu được ván cờ");
            Shoot("cao");
            Until(() => d.Board.Lines[0] > 0.5f, 20f);
            Shoot("ke");
            Until(() => d.Board.Marks.Count(m => m != 0) == 1 && d.Board.Drawn.Max() > 0.6f, 40f);
            Shoot("dau1");
            Until(() => d.Board.Marks.Count(m => m != 0) == 4 && d.Idea != null && d.Idea.Looking >= 0, 60f);
            Shoot("giua");
            if (!Until(() => games > 0, 90f)) throw new Exception("ván cờ không kết thúc");
            Until(() => d.Board.StrikeAt > 0.95f || d.Board.Strike < 0, 10f);
            Shoot("het");
            if (!Until(() => d.Act != MeetAct.Board, 240f)) throw new Exception("buổi cờ không dứt");
            if (!Until(() => d.Board == null, 20f)) throw new Exception("cỏ không mọc lại");
            Shoot("co_moc");
            float[] g = Shader.Globals["_PawAIBoard"];
            if (g[3] != 0f) throw new Exception("cỏ còn rạp sau khi dẹp bàn cờ");
            hud.GoHome();
            v.Close();
            v.Close();
            Console.WriteLine("xong " + (frame / 30) + " giây, " + games + " ván, khung nặng nhất " + worst.ToString("0.0") + " ms, về nhà " + left + ", báo đóng " + closing);
            return left && closing ? 0 : 1;
        }
    }
}
