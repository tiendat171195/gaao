using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.View;
using PawAI.Online;
using PawAI.Pet;
using PawAI.Walk.View;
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

        /// <summary>1 máy người chơi trong thử nghiệm: nói chuyện thẳng với <see cref="ParkHall"/> (bộ luật máy chủ dùng), tin đi về qua đúng bản ghi mạng.</summary>
        private sealed class Phone : IParkSource
        {
            private readonly ParkHall _hall;
            private readonly string _id;
            private readonly Queue<ParkMsg> _in = new Queue<ParkMsg>();
            public double Now;

            public Phone(ParkHall hall, string id)
            {
                _hall = hall;
                _id = id;
            }

            public bool Live => true;
            public bool Ready => true;
            public event Action<ParkMsg> Got;

            public void Send(ParkMsg m)
            {
                m = NetProto.Read<ParkMsg>(NetProto.Write(m));
                void Back(ParkMsg x) => _in.Enqueue(NetProto.Read<ParkMsg>(NetProto.Write(x)));
                if (m.T == ParkMsg.Visit) _hall.Visit(_id, m.Home, ParkCards.OfYard(m.Ticket, _id), Back, Now);
                else if (m.T == ParkMsg.AtHome) _hall.AtHome(_id, ParkCards.OfYard(m.Ticket, _id), m.X, m.Z, Back, Now);
                else _hall.On(_id, m, Now);
            }

            public void Update(float dt)
            {
                Now += dt;
                while (_in.Count > 0) Got?.Invoke(_in.Dequeue());
            }
        }

        private static readonly string[] PetNames = { "Bơ", "Kem", "Mochi", "Khoai", "Tí" };

        /// <summary>
        /// -visit=khôn chủ nhà,khôn mình,mầm[,ai][,khách=n]: chạy đúng YardCrew + YardCast + PlayDate + BoardView của game: chủ nhà ở nhà, n bé khách (có mình) ở chung vườn,
        /// bé mình chơi cờ với bé chủ nhà, các bé kia tự chơi (YardUrge). In câu kể + mây suy nghĩ, chụp dọc đường, đo khung hình nặng nhất.
        /// "ai" = bộ não AI giả trả lời sau 1,5 giây (không có LLM ở đây).
        /// </summary>
        internal static int Visit(Transform parent, Camera cam, string outDir, string[] args, YardMap map, GardenGateView gate)
        {
            string[] q = args.First(a => a.StartsWith("-visit=")).Substring(7).Split(',');
            float F(int k) => float.Parse(q[k], CultureInfo.InvariantCulture);
            bool ai = q.Contains("ai");
            int guests = int.Parse(q.FirstOrDefault(x => x.StartsWith("khách="))?.Substring(6) ?? "1"), seed = int.Parse(q[2]);
            UnityEngine.Random.InitState(seed);
            var hall = new ParkHall(new PawAI.Core.SeededRandom((ulong)seed), (a, b) => true, null) { BondOf = (a, b) => 2 };
            var phones = new List<Phone>();
            var sessions = new List<ParkSession>();
            var urges = new List<YardUrge>();
            for (int i = 0; i <= guests; i++)
            {
                int k = i;
                PetWays ways = PetWays.Neighbour("b" + i + "-" + seed, 3);
                NetTicket Ticket() => new NetTicket { PetName = PetNames[k], Stage = 3, DnaCode = DnaCodec.Encode(DnaGenerator.Random(new PawAI.Core.SeededRandom((ulong)(k + 3)))), Ways = ways.Write(), Board = BoardMind.Make(k == 0 ? F(0) : k == 1 ? F(1) : 0.5f, ways.Manner).Write() };
                phones.Add(new Phone(hall, "Chủ " + PetNames[i]));
                sessions.Add(i == 0 ? ParkSession.AtHome(phones[0], Ticket, () => new NVec2(0.5f, -1.5f)) : new ParkSession(phones[i], Ticket, "Chủ Bơ"));
                if (i != 1) urges.Add(new YardUrge(sessions[i], new PawAI.Core.SeededRandom((ulong)(seed + i * 7)), () => ways.Manner));
                else urges.Add(null);
            }
            ParkSession me = sessions[1];
            var over = new YardOverlay();
            var cfg = PawAI.Core.GameConfig.CreateDefault();
            var crew = new YardCrew(parent, cam, map, gate, new GardenConfig(), cfg, over);
            crew.Open(me);
            for (int i = 2; i <= guests; i++)   // các khách kia: đi dạo, lùi ra mép bãi để xem
            {
                ParkSession s = sessions[i];
                urges[i].At = () => crew.Cast.Find(s.Me) is CastPet c && c.Body.Meet == null && !c.Body.Moving ? c.Body.Pos : (NVec2?)null;
                urges[i].Stroll += to => s.Go(crew.Cast.Find(s.Me)?.Body.Pos ?? to, map.Grid.Stand(to), false);
            }
            crew.Cast.Ended += (m, p) =>   // máy của các khách kia không dựng hình ở đây: diễn xong thì báo thay
            {
                foreach (ParkSession x in sessions)
                    if (x != me && (p.A == x.Me || p.B == x.Me)) x.Finished(x.PlayOf(x.Me), (x.Me == p.A ? m.A : m.B).Pos);
            };
            var told = new Dictionary<ParkMeet, string>();
            int games = 0, frame = 0, shot = 0, most = 0;
            float answer = -1f;
            Action<int, string> reply = null;
            crew.BoardBegan += (meet, side, foe) =>
            {
                Console.WriteLine("  vào ván với bé " + foe + ", bé mình bên " + side);
                meet.Date.BoardPlayed += g => games++;
                if (!ai) return;
                meet.Date.AskMind = (options, facts, done) =>
                {
                    Console.WriteLine("  hỏi AI: " + string.Join(" | ", options) + " || " + facts);
                    reply = done;
                    answer = 1.5f;
                    return true;
                };
                meet.Date.BoardPlayed += g => crew.Speak("Ván này vui ghê");
            };
            var clock = System.Diagnostics.Stopwatch.StartNew();
            double worst = 0, sum = 0;
            const float dt = 1f / 30f;
            void Frame()
            {
                Time.deltaTime = Time.unscaledDeltaTime = dt;
                Time.time += dt;
                if (answer > 0f && (answer -= dt) <= 0f) reply(0, "Con thích ô này");
                if (frame % 6 == 0) hall.Tick(phones[0].Now);
                for (int i = 0; i < sessions.Count; i++)
                {
                    if (i == 1) continue;
                    if (i > 1 && frame < i * 60) continue;   // khách tới lần lượt
                    sessions[i].Update(dt);
                    urges[i].Tick(dt);
                }
                double t = clock.Elapsed.TotalMilliseconds;
                crew.Tick(dt);
                crew.LateTick();
                t = clock.Elapsed.TotalMilliseconds - t;
                worst = Math.Max(worst, t);
                sum += t;
                foreach (MonoBehaviour m in parent.GetComponentsInChildren<MonoBehaviour>(false)) if (m.enabled && (m is BoardView || m is GardenGateView)) m.Tick();
                int matches = me.Plays.Count(p => PawAI.Core.YardPlan.IsMatch(p.Act));
                if (matches > 1) throw new Exception("2 trận cùng lúc");
                most = Math.Max(most, me.Plays.Count);
                foreach (ParkMeet m in crew.Cast.Meets)
                {
                    if (m.Say == null || told.TryGetValue(m, out string was) && was == m.Say) continue;
                    told[m] = m.Say;
                    over.Log.Add("kể: " + m.Say);
                }
                foreach (string l in over.Log) Console.WriteLine((frame / 30f).ToString("000.0") + " " + l);
                over.Log.Clear();
                frame++;
                System.Threading.Thread.Sleep(1);   // nền bàn cờ tính ở luồng phụ: ở đây 1 khung chạy nhanh hơn đời thật nhiều lần
            }
            void Shoot(string name, Vector3 focus, float far = 7f)
            {
                cam.transform.rotation = Quaternion.Euler(50f, 0f, 0f);
                cam.transform.position = focus + Vector3.up * 0.5f - cam.transform.forward * far;
                Raster.ShadowAt = focus;
                Raster.TexDir = args.First(a => a.StartsWith("-tex=")).Substring(5);
                int[] wh = (args.FirstOrDefault(x => x.StartsWith("-size="))?.Substring(6) ?? "600x520").Split('x').Select(int.Parse).ToArray();
                var r = new Raster(wh[0], wh[1]);
                r.Draw(cam);
                System.IO.Directory.CreateDirectory(outDir);
                using var f = System.IO.File.Create(System.IO.Path.Combine(outDir, (shot++).ToString("00") + "_" + name + ".ppm"));
                f.Write(System.Text.Encoding.ASCII.GetBytes("P6\n" + wh[0] + " " + wh[1] + "\n255\n"));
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
            if (!Until(() => me.Online && me.Pets.Count == guests + 1, 30f)) throw new Exception("chưa vào đủ: " + me.Pets.Count + " bé");
            Until(() => false, 4f);
            if (guests > 1) Shoot("dong", new Vector3(3.2f, 0f, -4.6f), 15f);
            bool Board() => crew.MyMeet != null && crew.MyMeet.Act == MeetAct.Board;
            int asked = 0;
            for (float t = 0f; t < 240f && !Board(); t += 3f)   // bãi trận có thể đang có cặp khác: hỏi lại tới khi được
            {
                if (me.PlayOf(me.Me) == null && me.Asked < 0)
                {
                    me.Ask(me.HostPet.N, (int)MeetAct.Board);
                    asked++;
                }
                Until(Board, 3f);
            }
            if (!Board()) throw new Exception("không rủ được ván cờ nào");
            Console.WriteLine("rủ " + asked + " lần thì vào ván");
            ParkMeet meet = crew.MyMeet;
            PlayDate d = meet.Date;
            Vector3 field = (PlayDate.Field + PlayDate.BoardSpot).ToGarden();
            Vector3 wide = guests > 1 ? new Vector3(2.2f, 0f, -4.4f) : field;
            float far2 = guests > 1 ? 14f : 7f;
            if (!Until(() => d.Board != null && d.Board.Clear > 0.5f, 60f)) throw new Exception("không bắt đầu được ván cờ");
            Shoot("cao", wide, far2);
            Until(() => d.Board.Lines[0] > 0.5f, 20f);
            Shoot("ke", wide, far2);
            bool Mid() => d.Board != null && d.Board.Marks.Count(m => m != 0) >= 2;
            bool Both()   // bạn của một khách khác bấm nút rủ: cặp thứ 2 chơi trò hiền cùng lúc với ván cờ
            {
                if (frame % 60 == 0 && sessions[2].PlayOf(sessions[2].Me) == null && sessions[2].PlayOf(sessions[3].Me) == null) sessions[2].Ask(sessions[3].Me, (int)MeetAct.Lick);
                return Mid() && crew.Cast.Meets.Any(m => m != meet && !m.Gathering && m.Act != MeetAct.Greet);
            }
            if (guests > 2 && Until(Both, 60f))
            {
                Until(() => false, 1.6f);
                Shoot("cung_luc", new Vector3(0.35f, 0f, -7.7f), 14.5f);
                foreach (ParkMeet m in crew.Cast.Meets) Console.WriteLine("  đang chơi: " + m.Act + " ở " + m.A.Pos + " " + m.B.Pos);
                foreach (ParkPet p in me.Pets) Console.WriteLine("  bé " + p.PetName + " ở " + crew.Cast.Find(p.N).Body.Pos);
            }
            Until(() => d.Board.Marks.Count(m => m != 0) >= 4 && d.Idea != null && d.Idea.Looking >= 0, 90f);
            Shoot("giua", wide, far2);
            if (!Until(() => games > 0, 120f)) throw new Exception("ván cờ không kết thúc");
            Until(() => d.Board.StrikeAt > 0.95f || d.Board.Strike < 0, 10f);
            Shoot("het", wide, far2);
            if (!Until(() => !Board(), 300f)) throw new Exception("buổi cờ không dứt");
            if (!Until(() => crew.Cast.Board == null, 20f)) throw new Exception("cỏ không mọc lại");
            Shoot("co_moc", wide, far2);
            float[] g = Shader.Globals["_PawAIBoard"];
            if (g[3] != 0f) throw new Exception("cỏ còn rạp sau khi dẹp bàn cờ");
            Console.WriteLine("xong " + (frame / 30) + " giây, " + games + " ván, nhiều nhất " + most + " cặp chơi cùng lúc, khung nặng nhất " + worst.ToString("0.0") + " ms, trung bình " + (sum / frame).ToString("0.00") + " ms, " + crew.Count + " bé");
            crew.Dispose();
            return crew.Count == 0 ? 0 : 1;
        }
    }
}
