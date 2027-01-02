using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>G113 · Cờ ca-rô trên đất: luật, bé khôn bé khờ, học từ ván thua, chơi trọn ván trong buổi thăm, nhờ bộ não AI chọn ô.</summary>
    public class BoardPlayTests
    {
        // Energy, Close, Timid, Lazy, Curious, Groomer, Bold, Rival, Trust
        private static Manner Nature(float energy = 0.5f, float timid = 0.4f, float lazy = 0.5f, float curious = 0.5f, float groomer = 0.5f, float bold = 0.5f, float rival = 0.5f) =>
            MannerRules.From(new[] { energy, 0.5f, timid, lazy, curious, groomer, bold, rival, 0.5f });

        private static int Play(BoardMind a, BoardMind b, int first, IRandom rng, out BoardGame g)
        {
            g = new BoardGame();
            for (int who = first; !g.Over; who = 1 - who) g.Place(who, BoardRules.Think(who == 0 ? a : b, g.Cells, who + 1, who == 0 ? 0 : 2, 0.2f, rng).Cell);
            return g.Winner;
        }

        private static void Score(BoardMind a, BoardMind b, int n, out float win, out float lose)
        {
            var rng = new SeededRandom(11);
            int w = 0, l = 0;
            for (int i = 0; i < n; i++)
            {
                int r = Play(a, b, i & 1, rng, out _);
                if (r == 0) w++;
                else if (r == 1) l++;
            }
            win = w / (float)n;
            lose = l / (float)n;
        }

        // ---------------------------------------------------------------- luật

        [Test]
        public void Rules_KnowWins_Threats_Forks_AndPerfectPlayDraws()
        {
            int[] c = { 1, 1, 0, 2, 2, 0, 0, 0, 0 };
            CollectionAssert.AreEquivalent(new[] { 2 }, TicTacToe.Finishing(c, 1));
            CollectionAssert.AreEquivalent(new[] { 5 }, TicTacToe.Finishing(c, 2));
            Assert.AreEqual(-1, TicTacToe.WonLine(c));
            Assert.AreEqual(1, TicTacToe.Value(c, 1));
            Assert.AreEqual(0, TicTacToe.Value(new int[9], 1), "2 bên đánh đúng thì hòa");
            int[] trap = { 1, 0, 0, 0, 2, 0, 0, 0, 1 };   // X 2 góc chéo, O giữ giữa: góc còn lại là bẫy
            CollectionAssert.AreEquivalent(new[] { 2, 6 }, TicTacToe.Forks(trap, 1));
            CollectionAssert.AreEquivalent(new[] { 1, 3, 5, 7 }, TicTacToe.Best(trap, 2), "chỉ đi cạnh mới không thua");
            Assert.AreEqual(1, trap[0] + trap[4] - 2, "xét thế cờ xong bàn cờ giữ nguyên");

            var g = new BoardGame();
            foreach (int cell in new[] { 0, 3, 1, 4 }) g.Place(g.Moves & 1, cell);
            Assert.Throws<ArgumentException>(() => g.Place(0, 4), "ô đã vạch");
            g.Place(0, 8);
            Assert.AreEqual(1, g.MissedWin[0], "bỏ lỡ ô 2");
            g.Place(1, 5);
            Assert.AreEqual(1, g.Winner);
            CollectionAssert.AreEqual(new[] { 3, 4, 5 }, TicTacToe.Lines[g.Line]);
            Assert.Throws<InvalidOperationException>(() => g.Place(0, 6));
        }

        [Test]
        public void EveryMove_IsLegal_ForAnyPet()
        {
            var rng = new SeededRandom(3);
            for (int i = 0; i < 600; i++)
            {
                BoardMind a = BoardMind.Neighbour("PF-" + i, PetWays.Neighbour("PF-" + i, i % 5).Manner, i % 5), b = BoardMind.Make((i % 11) / 10f);
                Play(a, b, i & 1, rng, out BoardGame g);
                Assert.IsTrue(g.Over);
            }
            for (int i = 0; i < 300; i++)
            {
                BoardThought t = BoardRules.Think(BoardMind.Make((i % 11) / 10f), new int[9], 1, 0, 1f, rng);
                Assert.That(t.Seconds, Is.InRange(0.4f, 3.7f));
                Assert.AreEqual(t.Cell, t.Looked.Last());
                Assert.That(t.Options.Count, Is.Not.EqualTo(1).And.LessThanOrEqualTo(3));
                if (t.Options.Count > 0) Assert.IsTrue(t.Options.Any(o => o.Cell == t.Cell));
            }
        }

        // ---------------------------------------------------------------- khôn khờ

        [Test]
        public void CleverPet_BeatsNaivePet_AndClevererIsNeverWorse()
        {
            Score(BoardMind.Make(0.85f), BoardMind.Make(0.1f), 1500, out float win, out float lose);
            Assert.Greater(win, 0.7f, "khôn gặp khờ");
            Assert.Less(lose, 0.1f);
            Score(BoardMind.Make(0.2f), BoardMind.Make(0.2f), 1500, out win, out lose);
            Assert.Less(1f - win - lose, 0.25f, "2 bé khờ hiếm khi hòa: bé nào cũng sơ hở");
            Score(BoardMind.Make(0.95f), BoardMind.Make(0.95f), 1500, out win, out lose);
            Assert.Greater(1f - win - lose, 0.6f, "2 bé khôn phần lớn hòa");
            float before = -1f;
            foreach (float wit in new[] { 0.1f, 0.3f, 0.5f, 0.7f, 0.9f })
            {
                Score(BoardMind.Make(wit), BoardMind.Make(0.5f), 1500, out win, out lose);
                Assert.Greater(win - lose, before, "khôn hơn thì kết quả tốt hơn, mức " + wit);
                before = win - lose;
            }
        }

        [Test]
        public void SameWit_DifferentNature_MakesDifferentMistakes()
        {
            BoardMind rival = BoardMind.Make(0.5f, Nature(timid: 0.1f, bold: 0.95f, rival: 0.95f)), shy = BoardMind.Make(0.5f, Nature(timid: 0.95f, bold: 0.1f, rival: 0.1f));
            var rng = new SeededRandom(8);
            int[] block = new int[2], win = new int[2];
            for (int i = 0; i < 2000; i++)
            {
                Play(rival, shy, i & 1, rng, out BoardGame g);
                for (int k = 0; k < 2; k++)
                {
                    block[k] += g.MissedBlock[k];
                    win[k] += g.MissedWin[k];
                }
            }
            Assert.Greater(block[0], block[1] * 1.4f, "bé hiếu thắng lo ăn, hay quên chặn");
            Assert.Greater(win[1], win[0] * 1.3f, "bé nhát lo thủ, hay bỏ lỡ lúc thắng");
        }

        [Test]
        public void Wit_ComesFromTheBrain_NotOnlyFromAge()
        {
            BrainData Brain(uint seed, float curious, float lazy, int plays)
            {
                BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = seed, Personality = Personality.Calm });
                b.Traits[(int)TraitKind.Curious] = curious;
                b.Traits[(int)TraitKind.Lazy] = lazy;
                b.Activities[(int)ActivityKind.Play] = plays;
                b.Activities[(int)ActivityKind.Walk] = plays / 3;
                return b;
            }
            uint seed = Enumerable.Range(1, 500).Select(i => (uint)i).First(s => Math.Abs(BoardMind.Born(s) - 0.5f) < 0.02f);
            float cared = BoardMind.WitOf(Brain(seed, 0.85f, 0.2f, 90), seed, 2), left = BoardMind.WitOf(Brain(seed, 0.3f, 0.85f, 2), seed, 2);
            Assert.Greater(cared, left + 0.3f, "cùng gene, cùng tuổi: bé được dạy, tò mò khôn hơn hẳn");
            uint bright = Enumerable.Range(1, 500).Select(i => (uint)i).First(s => BoardMind.Born(s) > 0.95f), dull = Enumerable.Range(1, 500).Select(i => (uint)i).First(s => BoardMind.Born(s) < 0.05f);
            Assert.Greater(BoardMind.WitOf(Brain(bright, 0.6f, 0.4f, 30), bright, 1), BoardMind.WitOf(Brain(dull, 0.3f, 0.8f, 5), dull, 4), "bé nhỏ sáng dạ hơn bé lớn khờ");
            Assert.Less(BoardMind.WitOf(Brain(bright, 0.9f, 0.2f, 60), bright, 0), BoardMind.WitOf(Brain(bright, 0.9f, 0.2f, 60), bright, 4), "cùng 1 bé, lớn lên thì khôn ra");
            float[] near = Enumerable.Range(0, 400).Select(i => BoardMind.Neighbour("PF-" + i, null, 2).Wit).ToArray();
            Assert.Greater(near.Count(w => w < 0.25f), 60, "hàng xóm có bé khờ");
            Assert.Greater(near.Count(w => w > 0.6f), 60, "và có bé khôn");
        }

        // ---------------------------------------------------------------- học

        [Test]
        public void LosingByForgettingToBlock_TeachesBlocking_WithDailyLimit()
        {
            var g = new BoardGame();
            foreach (int cell in new[] { 0, 3, 8, 4, 1, 5 }) g.Place(g.Moves & 1, cell);   // bé 0 không chặn ô 5
            Assert.AreEqual(1, g.Winner);
            BoardRules.Study(g, 0, out int main);
            Assert.AreEqual((int)BoardSkill.Block, main);
            StringAssert.Contains("quên chặn", BoardRules.EndFacts(g, 0, "Bơ"));

            BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = 5, Personality = Personality.Calm });
            BoardMind before = BoardMind.Of(b, 5, 2);
            for (int i = 0; i < 40; i++) BoardRules.Keep(b, g, 0, before.Wit, "2027-01-02");
            Assert.LessOrEqual(b.Board.Lessons.Sum(), BoardRules.LearnPerDay + 1e-4f, "chơi liền 40 ván: 1 ngày chỉ học được bấy nhiêu");
            Assert.AreEqual(40, b.Board.Losses);
            BoardMind after = BoardMind.Of(b, 5, 2);
            Assert.Greater(after[BoardSkill.Block], before[BoardSkill.Block] + 0.1f);
            Assert.AreEqual((int)BoardSkill.Block, after.Fresh);
            BoardRules.Keep(b, g, 0, before.Wit, "2027-01-03");
            Assert.Greater(b.Board.Lessons.Sum(), BoardRules.LearnPerDay, "ngủ dậy học tiếp");
            for (int s = 0; s < 5; s++) Assert.LessOrEqual(BoardMind.Cap((BoardSkill)s, 0.2f), BoardMind.Cap((BoardSkill)s, 0.8f));

            BoardMind naive = BoardMind.Make(0.15f);
            for (int i = 0; i < 200; i++) naive.Learn(BoardSkill.Foresee, 0.2f);
            Assert.Less(naive[BoardSkill.Foresee], 0.35f, "bé khờ học mãi cũng không thành cao thủ");
        }

        [Test]
        public void Practice_MakesTheSamePetPlayBetter()
        {
            BoardMind fresh = BoardMind.Make(0.45f), drilled = BoardMind.Make(0.45f);
            var rng = new SeededRandom(21);
            for (int i = 0; i < 25; i++)
            {
                Play(drilled, BoardMind.Make(0.7f), i & 1, rng, out BoardGame g);
                BoardRules.Learn(drilled, g, 0);
            }
            Score(fresh, BoardMind.Make(0.6f), 1500, out float w0, out float l0);
            Score(drilled, BoardMind.Make(0.6f), 1500, out float w1, out float l1);
            Assert.Greater(w1 - l1, w0 - l0 + 0.08f);
        }

        [Test]
        public void Code_CarriesTheMind_AndBadCodesAreDropped()
        {
            BoardMind m = BoardMind.Neighbour("PF-AAAA", null, 3);
            string code = m.Write();
            Assert.AreEqual(BoardMind.CodeLength, code.Length);
            BoardMind r = BoardMind.Read(code, null);
            Assert.AreEqual(m.Wit, r.Wit, 0.026f);
            for (int s = 0; s < 5; s++) Assert.AreEqual(m[(BoardSkill)s], r[(BoardSkill)s], 0.026f);
            Assert.AreEqual(m.Fav, r.Fav);
            Assert.AreEqual(code, BoardMind.Clean(code));
            foreach (string bad in new[] { null, "", "1", code + "x", "2" + code.Substring(1), code.Substring(0, 7) + "9", "1zzzzzz0", "1AAAAA<0" })
                Assert.IsNull(BoardMind.Clean(bad), bad ?? "null");
        }

        [Test]
        public void OldSave_WithoutBoardMemory_IsFilledIn()
        {
            BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = 9 });
            b.Board = null;
            BrainRules.Fix(b);
            Assert.AreEqual(5, b.Board.Lessons.Count);
            Assert.AreEqual(-1, b.Board.LastLesson);
            b.Board.Lessons[1] = float.NaN;
            b.Board.LastLesson = 99;
            BrainRules.Fix(b);
            Assert.AreEqual(0f, b.Board.Lessons[1]);
            Assert.AreEqual(-1, b.Board.LastLesson);
            Assert.NotNull(BoardMind.Of(b, 9, 0));
        }

        // ---------------------------------------------------------------- chơi trong buổi thăm

        private sealed class Stage
        {
            public readonly MeetPet A, B;
            public readonly PlayDate Date;
            public readonly List<MeetBeat> Beats = new List<MeetBeat>();
            public readonly List<BoardGame> Games = new List<BoardGame>();
            public readonly List<string> Said = new List<string>();
            public float Time, Nearest = 99f, Farthest;
            public int Boards;

            public Stage(BoardMind a, BoardMind b, ulong seed, float reachB = 0.4f, PetWays waysA = null, PetWays waysB = null)
            {
                A = new MeetPet { Pos = PlayDate.Field + new Vector2(-2.4f, 0.4f), Walk = 0.9f, Run = 2.2f, Mind = a, Ways = waysA };
                B = new MeetPet { Pos = PlayDate.Field + new Vector2(2.2f, -0.3f), Walk = 0.9f, Run = 2.2f, Reach = reachB, Half = reachB * 0.4f, Mind = b, Ways = waysB };
                Date = new PlayDate(A, B, "Kem", "Bơ", 1, new SeededRandom(seed));
                Date.BoardPlayed += Games.Add;
                Date.Finished += x => { if (x == MeetAct.Board) Boards++; };
            }

            public void Tick(float dt = 1f / 30f)
            {
                Date.Update(dt);
                while (Date.TryBeat(out MeetBeat b)) Beats.Add(b);
                foreach (MeetPet p in new[] { A, B })
                {
                    if (!p.Moving) continue;
                    Vector2 d = p.Goal - p.Pos;
                    float step = p.Speed * dt, len = d.Length();
                    p.Pos = len <= step ? p.Goal : p.Pos + d / len * step;
                }
                Vector2 apart = Date.Apart();
                A.Pos += apart;
                B.Pos -= apart;
                Nearest = Math.Min(Nearest, Vector2.Distance(A.Pos, B.Pos));
                Farthest = Math.Max(Farthest, Math.Max(Vector2.Distance(A.Pos, PlayDate.Field), Vector2.Distance(B.Pos, PlayDate.Field)));
                if (Said.Count == 0 || Said[Said.Count - 1] != Date.Say) Said.Add(Date.Say);
                Time += dt;
            }

            public bool Until(Func<bool> ok, float seconds)
            {
                for (float end = Time + seconds; Time < end;)
                {
                    Tick();
                    if (ok()) return true;
                }
                return false;
            }
        }

        [Test]
        public void Visit_PlaysAWholeGame_OnTheGround()
        {
            for (ulong seed = 1; seed <= 14; seed++)
            {
                var s = new Stage(BoardMind.Make(0.2f + 0.05f * seed), BoardMind.Make(0.9f - 0.05f * seed), seed, seed % 3 == 0 ? 0.8f : 0.4f);
                Assert.IsTrue(s.Until(() => s.Date.Act != MeetAct.Greet, 20f));
                s.Date.Ask(MeetAct.Board);
                Assert.IsTrue(s.Until(() => s.Date.Board != null && s.Date.Board.Clear >= 1f, 12f), "cào ra khoảng đất, seed " + seed);
                Assert.IsTrue(s.Until(() => s.Date.Board.Lines.All(l => l >= 1f), 16f), "kẻ đủ 4 đường, seed " + seed);
                Assert.AreEqual(0, s.Date.Board.Marks.Sum(), "kẻ xong mới đi");
                float from = s.Time;
                Assert.IsTrue(s.Until(() => s.Games.Count > 0, 90f), "xong 1 ván, seed " + seed);
                Assert.Less(s.Time - from, 60f, "ván không lê thê, seed " + seed);
                CollectionAssert.AreEqual(s.Games[0].Cells, s.Date.Board.Marks, "dấu trên đất đúng như ván cờ");
                Assert.IsTrue(s.Until(() => s.Boards > 0, 200f), "chơi xong trò, seed " + seed);
                Assert.That(s.Games.Count, Is.InRange(1, PlayDate.MaxRounds));
                Assert.AreEqual(s.Games.Count(g => g.Winner == 0), s.Date.BoardWins(0));
                Assert.AreEqual(s.Games.Count, s.Date.BoardWins(0) + s.Date.BoardWins(1) + s.Date.BoardDraws);
                Assert.IsNull(s.Date.Idea, "xong ván thì hết mây suy nghĩ");
                Assert.IsTrue(s.Until(() => s.Date.Board == null, 20f), "cỏ mọc lại, seed " + seed);
                Assert.Greater(s.Nearest, 0.18f, "2 bé không đè lên nhau");
                Assert.Less(s.Farthest, PlayDate.FieldRadius + 0.6f);
                Assert.IsTrue(s.Beats.Any(b => b.Cue == MeetCue.Scratch && b.Who == 0) && s.Beats.Any(b => b.Cue == MeetCue.Scratch && b.Who == 1));
                foreach (string line in s.Said) Assert.Less(line.Length, 76, line);
            }
        }

        [Test]
        public void AnotherButton_StopsTheGame_AndAskingAgainKeepsTheBoard()
        {
            var s = new Stage(BoardMind.Make(0.5f), BoardMind.Make(0.5f), 4);
            s.Until(() => s.Date.Act != MeetAct.Greet, 20f);
            s.Date.Ask(MeetAct.Board);
            Assert.IsTrue(s.Until(() => s.Date.Board != null && s.Date.Board.Marks.Count(m => m != 0) >= 2, 60f));
            s.Date.Ask(MeetAct.Board);   // bấm lại: chơi ván mới trên bàn cũ, không cào lại từ đầu
            s.Tick();
            s.Tick();
            Assert.IsTrue(s.Until(() => s.Date.Board.Marks.All(m => m == 0), 12f));
            Assert.IsTrue(s.Date.Board.Lines.All(l => l >= 1f));
            Assert.IsTrue(s.Until(() => s.Date.Board.Marks.Any(m => m != 0), 12f));
            s.Date.Ask(MeetAct.Chase);
            s.Tick();
            s.Tick();
            Assert.AreEqual(MeetAct.Chase, s.Date.Act);
            Assert.IsNull(s.Date.Idea);
            Assert.IsTrue(s.Until(() => s.Date.Board == null, 4f), "sang trò khác thì cỏ khép lại");
            Assert.AreEqual(0, s.Games.Count, "ván bỏ dở không tính");
            Assert.AreEqual(0, s.Boards);
        }

        [Test]
        public void OnDeviceMind_PicksAmongCells_AndLateOrBrokenAnswersDontStallTheGame()
        {
            foreach (string mode in new[] { "now", "slow", "broken", "silent", "busy" })
            {
                var s = new Stage(BoardMind.Make(0.5f), BoardMind.Make(0.4f), 6);
                int asked = 0, obeyed = 0;
                string want = null;
                var late = new List<KeyValuePair<float, Action>>();
                s.Date.AskMind = (options, facts, done) =>
                {
                    Assert.That(options.Count, Is.InRange(2, 3));
                    foreach (string o in options) Assert.LessOrEqual(o.Length, MindRules.MaxDecideChars);
                    StringAssert.Contains("Bơ", facts);
                    Assert.LessOrEqual(facts.Length, MindPrompts.ThinkFactsChars);
                    if (mode == "busy") return false;
                    asked++;
                    want = options[options.Count - 1];
                    if (mode == "now") done(options.Count - 1, "Mình thích ô này");
                    else if (mode == "slow") late.Add(new KeyValuePair<float, Action>(s.Time + 3f, () => done(options.Count - 1, "Mình nghĩ kỹ rồi")));
                    else if (mode == "broken") done(-1, null);
                    else late.Add(new KeyValuePair<float, Action>(s.Time + 30f, () => done(0, "muộn rồi")));
                    return true;
                };
                s.Until(() => s.Date.Act != MeetAct.Greet, 20f);
                s.Date.Ask(MeetAct.Board);
                bool words = false, dots = false;
                Assert.IsTrue(s.Until(() =>
                {
                    for (int i = late.Count - 1; i >= 0; i--)
                        if (late[i].Key <= s.Time)
                        {
                            Action a = late[i].Value;
                            late.RemoveAt(i);
                            a();
                        }
                    MeetIdea idea = s.Date.Idea;
                    if (idea != null && idea.Who == 0)
                    {
                        dots |= idea.Busy;
                        words |= idea.Words != null;
                        if (idea.Chosen && want != null && idea.Words != null && want.Contains(BoardRules.CellName(idea.Looking))) obeyed++;
                    }
                    else if (idea != null) Assert.IsNull(idea.Words, "bé bạn không có bộ não AI ở máy này");
                    return s.Games.Count > 0;
                }, 150f), mode);
                if (mode == "busy") Assert.AreEqual(0, asked);
                else Assert.Greater(asked, 0, mode);
                Assert.AreEqual(mode == "now" || mode == "slow", words, mode);
                Assert.AreEqual(mode == "now" || mode == "slow", obeyed > 0, mode + ": bé vạch đúng ô AI chọn");
                Assert.AreEqual(mode == "slow" || mode == "silent", dots, mode + ": 3 chấm chỉ hiện khi AI đang chạy");
            }
        }

        [Test]
        public void LeftAlone_SomePairsChooseTheBoard_ByNature()
        {
            PetWays curious = PetWays.Read("1FKGKTKKRM"), restless = PetWays.Read("1TKDBFBRFM");
            int Boards(PetWays w)
            {
                int n = 0;
                for (ulong seed = 1; seed <= 6; seed++)
                {
                    var s = new Stage(null, null, seed, 0.4f, w, w);
                    while (s.Time < 420f) s.Tick();
                    n += s.Boards;
                }
                return n;
            }
            int a = Boards(curious), b = Boards(restless);
            TestContext.WriteLine("tò mò " + a + " · nhấp nhổm " + b);
            Assert.Greater(a, 3);
            Assert.Greater(a, b);
        }

        // ------------------------------------------------------------------ nền đất + nét vạch

        [Test]
        public void Ground_TheBiggestBoard_LiesOnOpenGrass()
        {
            var terrain = new GardenTerrain(GardenLayout.CreateDefault());
            Vector2 c = PlayDate.Field + PlayDate.BoardSpot;
            float half = 0.74f * 1.5f + BoardBed.Apron;
            for (float x = -half; x <= half + 0.01f; x += half / 6f)
                for (float z = -half; z <= half + 0.01f; z += half / 6f)
                {
                    var p = new Vector2(c.X + x, c.Y + z);
                    if (Math.Abs(x) > half * 0.8f && Math.Abs(z) > half * 0.8f) continue;   // 4 góc bo tròn
                    Assert.Greater(terrain.MixAt(p).Grass, 0.55f, "không phải cỏ ở " + p);
                    Assert.AreEqual(ZoneType.None, terrain.Layout.ZoneAt(p));
                }
            foreach (SceneryItem i in SceneryPlan.Build(terrain).Items)
            {
                float out_ = Math.Max(Math.Abs(i.Pos.X - c.X), Math.Abs(i.Pos.Z - c.Y));
                if (i.Kind == PropKind.SteppingStone) Assert.Greater(out_, half + i.Scale * 0.25f, "đá lát nằm trên bàn cờ: " + i.Pos);
            }
            Assert.IsFalse(ParkPlan.IsPlay((int)MeetAct.Board), "công viên không có đất vườn để vẽ ô");
            for (int k = 0; k < 2; k++)   // chỗ bé ngồi 2 bên bàn vẫn trong bãi chơi
                Assert.Less(Vector2.Distance(c + new Vector2((k == 0 ? -1f : 1f) * (half + 0.8f), 0f), PlayDate.Field), PlayDate.FieldRadius);
        }

        [Test]
        public void Ground_LinesAndMarks_AreRealGrooves_AndNothingElseIsDrawn()
        {
            var b = new MeetBoard(PlayDate.Field + PlayDate.BoardSpot, 0.62f) { Clear = 1f };
            var bed = new BoardBed(b, new GardenTerrain(GardenLayout.CreateDefault()));
            bool Cut(Vector2 p) => bed.Relief(p) < BoardBed.Rise - BoardBed.Depth * 0.5f;
            bool CutNear(Vector2 p)   // nét vẽ tay hơi run: dò quanh 3 cm
            {
                for (int i = 0; i < 25; i++)
                    if (Cut(p + new Vector2(i % 5 - 2, i / 5 - 2) * 0.015f)) return true;
                return false;
            }
            void Draw()
            {
                b.Touch();
                Assert.IsTrue(bed.Refresh());
                Assert.IsFalse(bed.Refresh(), "không đổi gì thì khỏi vẽ lại");
                for (int k = 0; k < bed.Pos.Length; k++) Assert.IsFalse(float.IsNaN(bed.Pos[k].Y) || float.IsNaN(bed.Nrm[k].Y));
            }
            Draw();
            for (int i = 0; i < 9; i++) Assert.IsFalse(CutNear(b.CellAt(i) - b.Center), "đất trơ chưa có nét nào");
            b.LineEnds(0, out Vector2 from, out Vector2 to);
            b.Lines[0] = 0.5f;
            Draw();
            Assert.IsTrue(CutNear(Vector2.Lerp(from, to, 0.25f) - b.Center));
            Assert.IsFalse(CutNear(Vector2.Lerp(from, to, 0.75f) - b.Center), "chân kéo tới đâu nét hiện tới đó");
            for (int k = 0; k < 4; k++) b.Lines[k] = 1f;
            b.Marks[4] = 1;
            b.Drawn[4] = 1f;
            b.Marks[2] = 2;
            b.Drawn[2] = 1f;
            Draw();
            Vector2 x = b.CellAt(4) - b.Center, o = b.CellAt(2) - b.Center;
            Assert.IsTrue(CutNear(x), "X cắt nhau ở giữa ô");
            Assert.IsFalse(CutNear(o), "giữa chữ O trống");
            for (int k = 0; k < 8; k++) Assert.IsTrue(CutNear(o + new Vector2((float)Math.Cos(k * 0.785), (float)Math.Sin(k * 0.785)) * b.Cell * 0.307f), "vòng O kín, góc " + k * 45);
            for (int i = 0; i < 9; i++)
                if (i != 4 && i != 2) Assert.IsFalse(CutNear(b.CellAt(i) - b.Center), "ô " + i + " còn trống");
            for (int k = 0; k < bed.Pos.Length; k++)   // rãnh sâu nhất vẫn nằm trên mặt vườn: không lòi cỏ trong nét
                if (bed.Dirt[k] > 0.95f) Assert.Greater(bed.Relief(new Vector2(bed.Pos[k].X, bed.Pos[k].Z)), 0.001f);

            Array.Clear(b.Marks, 0, 9);   // chơi ván mới: mất dấu, còn 4 đường kẻ
            Array.Clear(b.Drawn, 0, 9);
            Draw();
            Assert.IsFalse(CutNear(x));
            Assert.IsTrue(CutNear(Vector2.Lerp(from, to, 0.75f) - b.Center));
            b.Clear = 0f;
            Draw();
            for (int k = 0; k < bed.Pos.Length; k++)
                Assert.Less(bed.Relief(new Vector2(bed.Pos[k].X, bed.Pos[k].Z)), 0f, "tàn cuộc: đất chìm hẳn dưới cỏ, không còn vết");
        }

        [Test]
        public void Ground_FeetStandOnTheLooseSoil()
        {
            var b = new MeetBoard(Vector2.Zero, 0.62f) { Clear = 1f };
            var bed = new BoardBed(b, null);
            Assert.AreEqual(BoardBed.Rise, bed.Stand(Vector2.Zero), 1e-4f);
            Assert.AreEqual(0f, bed.Stand(new Vector2(bed.HalfSoil + 0.1f, 0f)), 1e-4f);
            b.Clear = 0f;
            Assert.AreEqual(0f, bed.Stand(Vector2.Zero), 1e-4f);
        }
    }
}
