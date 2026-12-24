using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Garden.Scenery;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Sân đấu 3D + máy quay của trận Leo tháp (G63): lưới 10 chủ đề hợp lệ + đủ nhẹ, đồ của luật bãi đúng chỗ luật tính, máy quay vào đúng góc đánh trước "ĐÁNH!",
    /// lúc thắng / thua máy đứng trong vòng sân và không vật nào chắn giữa máy với bé.
    /// </summary>
    public class TowerArenaTests
    {
        private const float Intro = 2.2f;   // = DuelHud.VsSeconds
        private static readonly float[] Aspects = { 0.42f, 0.4615f, 0.5625f, 0.75f };   // 21:9, 19,5:9, 16:9, máy tính bảng 4:3
        private static readonly HunterStats Me = new HunterStats { Hp = 300, Atk = 30, Def = 20, Spd = 25, Crit = 5 };
        private static readonly BattleKit Fire = new BattleKit(BattleElement.Fire, (int)EvolutionStage.Adult, (int)Species.Cat, 0);

        [SetUp]
        public void SetUp() => TowerBook.Rebuild();

        private static DuelSimulation Fight(int floor, ulong seed) =>
            TowerFights.Build(TowerBook.Get(floor), Me, Fire, new PetStats { Hp = 300, Atk = 30, Def = 20, Spd = 25, Crit = 5 }, seed).Sim;

        /// <summary>Giống hệt TowerArena.SpecOf (phần Unity).</summary>
        private static TowerArenaSpec Spec(int floor, DuelSimulation sim)
        {
            TowerFloor f = TowerBook.Get(floor);
            var s = new TowerArenaSpec { Theme = f.Theme.Index, Floor = floor, Boss = f.Boss, Radius = sim.Config.ArenaRadius, GateAngle = TowerDuelCam.GateAngle(sim, 0) };
            foreach (ArenaObstacle o in sim.Pillars) s.Pillars.Add(new Vector3(o.X, o.Y, o.Radius));
            foreach (DuelPatch p in sim.Patches)
                if (p.Fixed) (p.Kind == DuelHazard.Swamp ? s.Pools : s.Lamps).Add(new Vector3(p.X, p.Y, p.Radius));
            return s;
        }

        private static TowerArenaScene Arena(int floor) => TowerArenaScenery.Build(Spec(floor, Fight(floor, 5)));

        private static Vector2 Gate(DuelSimulation sim)
        {
            float a = TowerDuelCam.GateAngle(sim, 0);
            return new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * TowerArenaScenery.GateDistance;
        }

        private static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();

        // ------------------------------------------------------------------ lưới

        [Test]
        public void EveryTheme_IsValidAndLightEnough([Values(0, 1, 2, 3, 4, 5, 6, 7, 8, 9)] int theme)
        {
            foreach (int floor in new[] { theme * 10 + 3, theme * 10 + 10 })
            {
                TowerArenaScene s = Arena(floor);
                MeshData sky = TowerArenaScenery.Sky(theme), heaven = TowerArenaScenery.Heaven(theme);
                foreach (MeshData m in s.All().Concat(new[] { sky, heaven }))
                    if (!m.IsEmpty) Assert.IsTrue(m.IsValid(out string why), "tầng " + floor + " " + m.Name + ": " + why);
                foreach (MeshData m in new[] { s.Ground, s.Low, s.Gate, s.GateDoor, s.Runes, s.Cards, sky, heaven }) Assert.IsFalse(m.IsEmpty, "tầng " + floor + " thiếu " + m.Name);
                int all = s.VertexCount + sky.VertexCount + heaven.VertexCount;
                TestContext.WriteLine("tầng " + floor + ": " + all + " đỉnh");
                Assert.LessOrEqual(all, 50000, "tầng " + floor);
                Assert.AreEqual(TowerArenaScenery.GateDistance, Flat(s.GatePos), 0.3f);
                Assert.IsTrue(s.Runes.Pos.All(v => Flat(v) < TowerArenaScenery.CurbOut + 0.1f), "ấn sáng nằm trên mặt sân");
            }
        }

        [Test]
        public void Boss_DressesTheArenaUp_SameFloor_SameArena()
        {
            for (int t = 0; t < TowerArenaScenery.Themes; t++)
            {
                TowerArenaSpec spec = Spec(t * 10 + 10, Fight(t * 10 + 10, 5));
                TowerArenaScene boss = TowerArenaScenery.Build(spec), again = TowerArenaScenery.Build(spec);
                CollectionAssert.AreEqual(boss.Ground.Pos, again.Ground.Pos);
                CollectionAssert.AreEqual(boss.Low.Pos, again.Low.Pos);
                spec.Boss = false;
                Assert.Greater(boss.VertexCount, TowerArenaScenery.Build(spec).VertexCount, "sân trùm chủ đề " + t + " phải khác sân thường");
            }
        }

        /// <summary>Trong vòng đánh chỉ có mặt sân phẳng + đồ của luật bãi: vật khác cao lên là che bé / lừa mắt người chơi.</summary>
        [Test]
        public void InsideTheRing_OnlyHazardProps([Values(0, 1, 2, 3, 4, 5, 6, 7, 8, 9)] int theme)
        {
            foreach (int floor in new[] { theme * 10 + 4, theme * 10 + 10 })
            {
                TowerArenaScene s = Arena(floor);
                TowerArenaSpec spec = s.Spec;
                bool Prop(Vector3 v) => spec.Pillars.Concat(spec.Lamps.Select(l => new Vector3(l.X, l.Y, 0.35f))).Any(p => Vector2.Distance(new Vector2(v.X, v.Z), new Vector2(p.X, p.Y)) < p.Z * 1.6f + 0.35f)
                                        || spec.Pools.Any(p => Vector2.Distance(new Vector2(v.X, v.Z), new Vector2(p.X, p.Y)) < p.Z * 1.25f && v.Y < 0.2f);
                foreach (MeshData m in s.All())
                {
                    if (m == s.Cards || m == s.Spin) continue;   // quầng sáng không phải vật; cánh quạt có gốc riêng (xem dưới)
                    Vector3 bad = m.Pos.FirstOrDefault(v => Flat(v) < spec.Radius && v.Y > 0.12f && !Prop(v));
                    Assert.AreEqual(default(Vector3), bad, "tầng " + floor + ", lưới " + m.Name + " nhô lên trong vòng đánh");
                }
                if (!s.Spin.IsEmpty) Assert.Greater(Flat(s.SpinPos) - s.Spin.Pos.Max(v => v.Length()), TowerArenaScenery.CurbOut, "cánh cối xay gió quét vào sân");
                foreach (Vector3 p in spec.Pillars)
                    Assert.Greater(s.Low.Pos.Where(v => Vector2.Distance(new Vector2(v.X, v.Z), new Vector2(p.X, p.Y)) < p.Z).Max(v => v.Y), 1.2f, "cột pha lê phải đứng đúng chỗ luật chặn đường");
                foreach (Vector3 p in spec.Lamps)
                    Assert.Greater(s.Low.Pos.Where(v => Vector2.Distance(new Vector2(v.X, v.Z), new Vector2(p.X, p.Y)) < 0.3f).Max(v => v.Y), 1f, "cột đèn phải đứng giữa quầng sáng");
                foreach (Vector3 p in spec.Pools)
                    Assert.IsTrue(s.Water.Pos.Any(v => Vector2.Distance(new Vector2(v.X, v.Z), new Vector2(p.X, p.Y)) < p.Z), "vũng lầy phải thấy được");
            }
        }

        /// <summary>Sân dựng trước ở luồng nền bằng trận mẫu: chỉ dùng được nếu chỗ đứng + đồ luật bãi không đổi theo seed của trận.</summary>
        [Test]
        public void ArenaSpec_DoesNotDependOnTheSeed()
        {
            for (int floor = 1; floor <= TowerBook.Floors.Count; floor++)
            {
                TowerArenaSpec a = Spec(floor, Fight(floor, 1)), b = Spec(floor, Fight(floor, 987654321));
                Assert.AreEqual(a.GateAngle, b.GateAngle, "tầng " + floor);
                CollectionAssert.AreEqual(a.Pillars, b.Pillars);
                CollectionAssert.AreEqual(a.Pools, b.Pools);
                CollectionAssert.AreEqual(a.Lamps, b.Lamps);
            }
        }

        // ------------------------------------------------------------------ máy quay

        private static void AssertSame(in DuelView a, in DuelView b, string why)
        {
            Assert.AreEqual(a.Pitch, b.Pitch, 0.05f, why);
            Assert.AreEqual(a.Dist, b.Dist, 0.01f, why);
            Assert.AreEqual(a.Height, b.Height, 0.01f, why);
            Assert.AreEqual(a.Fov, b.Fov, 0.05f, why);
            Assert.AreEqual(a.Turn, b.Turn, 0.05f, why);
            Assert.AreEqual(a.ToHero, b.ToHero, 0.005f, why);
            Assert.AreEqual(a.ToGate, b.ToGate, 0.005f, why);
        }

        [Test]
        public void Intro_IsInTheFightPose_BeforeControlStarts_AndNeverJumps()
        {
            var count = new FightCountdown(Intro);
            float total = count.TotalSeconds;
            Vector2 hero = new Vector2(-3f, 0f), foe = new Vector2(3f, 0f), gate = new Vector2(0f, 7.9f);
            foreach (float aspect in Aspects)
            {
                DuelView fight = TowerDuelCam.Fight(6f, aspect);
                for (float t = total - TowerDuelCam.Settle; t <= total; t += 0.02f) AssertSame(fight, TowerDuelCam.Intro(t, Intro, total, fight, aspect), "giây " + t);
                TowerDuelCam.Place(TowerDuelCam.Intro(0f, Intro, total, fight, aspect), (hero + foe) / 2f, hero, gate, 0.6f, out Vector3 last, out _);
                for (float t = 1f / 60f; t <= total; t += 1f / 60f)
                {
                    TowerDuelCam.Place(TowerDuelCam.Intro(t, Intro, total, fight, aspect), (hero + foe) / 2f, hero, gate, 0.6f, out Vector3 eye, out _);
                    Assert.Less(Vector3.Distance(eye, last), 0.2f, "máy giật ở giây " + t);
                    Assert.Greater(eye.Y, 0.35f);
                    last = eye;
                }
            }
        }

        [Test]
        public void End_StartsFromTheFightPose_AndNeverJumps()
        {
            DuelSimulation sim = Fight(15, 5);
            Vector2 gate = Gate(sim), hero = new Vector2(-2f, 1f), foe = new Vector2(1f, -1f);
            foreach (float aspect in Aspects)
            foreach (bool won in new[] { true, false })
            {
                DuelView from = TowerDuelCam.Fight(3f, aspect);
                DuelView At(float t) => won ? TowerDuelCam.Win(t, from, aspect, TowerDuelCam.WinTurn(2.8f, hero, gate)) : TowerDuelCam.Lose(t, from, aspect, 120f);
                AssertSame(from, At(0f), won ? "thắng" : "thua");
                TowerDuelCam.Place(At(0f), (hero + foe) / 2f, hero, gate, 2.8f, out Vector3 last, out _);
                for (float t = 1f / 60f; t < 6f; t += 1f / 60f)
                {
                    TowerDuelCam.Place(At(t), (hero + foe) / 2f, hero, gate, 2.8f, out Vector3 eye, out Vector3 look);
                    Assert.Less(Vector3.Distance(eye, last) / Vector3.Distance(eye, look), 0.04f, "máy xoay quá nhanh ở giây " + t);   // rad mỗi khung hình, ~140 độ / giây
                    last = eye;
                }
            }
        }

        /// <summary>Có đỉnh lưới nào nằm trong ống bán kính `r` quanh đoạn máy quay → bé không (bỏ mặt đất).</summary>
        private static string Blocking(TowerArenaScene s, Vector3 eye, Vector3 pet, float r)
        {
            Vector3 way = pet - eye;
            float len = way.LengthSquared();
            foreach (MeshData m in s.Sectors.Concat(new[] { s.Low, s.Plants, s.Gate, s.Far }))
                foreach (Vector3 v in m.Pos)
                {
                    if (v.Y < 0.2f) continue;
                    float t = Vector3.Dot(v - eye, way) / len;
                    if (t < 0f || t > 1f) continue;
                    if (Vector3.Distance(v, eye + way * t) < r) return m.Name + " tại " + v;
                }
            return null;
        }

        [Test]
        public void Win_CameraStandsInTheRing_WithAClearViewOfThePet()
        {
            for (int t = 0; t < TowerArenaScenery.Themes; t++)
                foreach (int floor in new[] { t * 10 + 6, t * 10 + 10 })
                {
                    DuelSimulation sim = Fight(floor, 5);
                    TowerArenaScene arena = TowerArenaScenery.Build(Spec(floor, sim));
                    Vector2 gate = Gate(sim);
                    foreach (float aspect in Aspects)
                    {
                        TowerDuelCam.Podium(sim, gate.X, gate.Y, aspect, out float x, out float y);
                        var hero = new Vector2(x, y);
                        string where = "tầng " + floor + ", màn " + aspect;
                        Assert.Less(hero.Length(), sim.Config.ArenaRadius, where + ": bé đứng trên mặt sân");
                        Assert.Greater(Vector2.Distance(hero, gate), 2f, where + ": bé không chui vào cổng");
                        Assert.Greater(TowerDuelCam.Room(sim, x, y, x, y), 0.25f, where + ": bé không đứng vào cột");
                        for (float s = TowerDuelCam.MoveSeconds(180f); s < 12f; s += 0.5f)
                        {
                            TowerDuelCam.Place(TowerDuelCam.Win(s, TowerDuelCam.Fight(3f, aspect), aspect, 180f), Vector2.Zero, hero, gate, 0f, out Vector3 eye, out _);
                            Assert.Less(Flat(eye), TowerArenaScenery.CurbIn, where + ": máy đứng trong vòng đá");
                            Assert.IsNull(Blocking(arena, eye, new Vector3(x, 0.45f, y), 0.12f), where + ": có vật che bé");
                        }
                    }
                }
        }

        [Test]
        public void Lose_CameraKeepsAClearViewOfThePet_WhereverItFell()
        {
            for (int t = 0; t < TowerArenaScenery.Themes; t++)
            {
                int floor = t * 10 + 6;
                DuelSimulation sim = Fight(floor, 5);
                TowerArenaScene arena = TowerArenaScenery.Build(Spec(floor, sim));
                DuelFighter me = sim.Fighters[0], foe = sim.Fighters[1];
                var rng = new SeededRandom((ulong)(floor * 17));
                float Pick(float lo, float hi) => lo + (hi - lo) * (float)rng.NextDouble();
                for (int k = 0; k < 40; k++)
                {
                    float a = Pick(0f, 6.283f), r = 4.9f * (float)Math.Sqrt(Pick(0f, 1f));
                    me.Body.X = r * (float)Math.Cos(a);
                    me.Body.Y = r * (float)Math.Sin(a);
                    if (TowerDuelCam.Room(sim, me.X, me.Y, me.X, me.Y) < 0.3f) continue;   // luật không cho đứng trong cột
                    foe.Body.X = me.X + Pick(-1f, 1f) * 1.2f;
                    foe.Body.Y = me.Y + Pick(-1f, 1f) * 1.2f;
                    float aspect = Aspects[k % Aspects.Length], facing = Pick(-3f, 3f), loom = k % 3 * 0.5f, turn = TowerDuelCam.LoseTurn(sim, 0, facing, aspect, out _, out _);
                    TowerDuelCam.Place(TowerDuelCam.Lose(TowerDuelCam.MoveSeconds(turn), TowerDuelCam.Fight(2f, aspect), aspect, turn, loom), Vector2.Zero, new Vector2(me.X, me.Y), Gate(sim), facing, out Vector3 eye, out _);
                    string where = "chủ đề " + t + ", bé ở " + me.X + " ; " + me.Y + ", màn " + aspect + ", hạ máy " + loom;
                    Assert.Less(Flat(eye), TowerArenaScenery.CurbOut + 0.2f, where);
                    Assert.IsNull(Blocking(arena, eye, new Vector3(me.X, 0.35f, me.Y), 0.1f), where + ": có vật che bé");
                }
            }
        }

        /// <summary>
        /// Hết giờ cũng là thua nên cảnh này gặp nhiều: đánh thật từ đầu tới lúc thua, đối thủ bước tới đứng cạnh bé phải lọt khung hình (màn dọc nào cũng vậy),
        /// không đứng đè / đi xuyên bé, không ra khỏi sân.
        /// </summary>
        [Test]
        public void Lose_TheFoeWalksBesideThePet_AndFitsTheFrame()
        {
            int lost = 0, cut = 0;
            for (int floor = 2; floor <= TowerBook.Floors.Count; floor += 3)
                for (int k = 0; k < 6; k++)
                {
                    TowerFight t = TowerReference.Build(TowerBook.Get(floor), k, TowerReference.Seed(floor, k));
                    DuelSimulation sim = t.Sim;
                    float facing = TowerDuelCam.GateAngle(sim, 0);
                    var me = new PressingPlayer((ulong)(floor * 31 + k), 0.3f) { Style = k % 3 == 0 ? PressStyle.HandsOff : PressStyle.Press };
                    while (!sim.IsOver)
                    {
                        sim.Apply(0, me.Think(sim, 0));
                        sim.Apply(1, t.Foe.Think(sim, 1));
                        sim.Step();
                    }
                    if (sim.Outcome != BattleOutcome.Win1) continue;
                    DuelFighter hero = sim.Fighters[0], foe = sim.Fighters[1];
                    Vector2 pet = new Vector2(hero.X, hero.Y), from = new Vector2(foe.X, foe.Y);
                    foreach (float aspect in Aspects)
                    {
                        string where = "tầng " + floor + " trận " + k + ", màn " + aspect;
                        float turn = TowerDuelCam.LoseTurn(sim, 0, facing, aspect, out float x, out float y);
                        var spot = new Vector2(x, y);
                        float gap = Vector2.Distance(pet, from), way = Vector2.Distance(from, spot);
                        Assert.Greater(Vector2.Distance(pet, spot), Math.Min(0.75f, gap - 0.01f), where + ": đứng đè lên bé");
                        Assert.LessOrEqual(spot.Length(), Math.Max(sim.Config.ArenaRadius, from.Length()) + 0.05f, where + ": bước ra khỏi sân");
                        if (way > 0.01f)
                        {
                            float at = Math.Max(0f, Math.Min(1f, Vector2.Dot(pet - from, spot - from) / (way * way)));
                            Assert.Greater(Vector2.Distance(pet, Vector2.Lerp(from, spot, at)), Math.Min(0.45f, gap * 0.6f), where + ": đi xuyên qua bé");
                        }
                        DuelView v = TowerDuelCam.Lose(TowerDuelCam.MoveSeconds(turn), TowerDuelCam.Fight(2f, aspect), aspect, turn);
                        TowerDuelCam.Place(v, Vector2.Zero, pet, Gate(sim), facing, out Vector3 eye, out Vector3 look);
                        Vector3 f = Vector3.Normalize(look - eye), r = Vector3.Normalize(Vector3.Cross(f, Vector3.UnitY));
                        float Side(Vector3 p) => Vector3.Dot(p - eye, r) / Math.Max(0.1f, Vector3.Dot(p - eye, f)) / (float)Math.Tan(v.Fov * Math.PI / 360.0) / aspect;   // −1 = mép trái, 1 = mép phải
                        float half = Math.Max(0.55f, foe.Size), lo = Side(new Vector3(x, 0.4f, y) - r * half), hi = Side(new Vector3(x, 0.4f, y) + r * half);
                        lost++;
                        if (Math.Max(0f, Math.Min(1f, hi) - Math.Max(-1f, lo)) / Math.Max(0.01f, hi - lo) < 0.85f) cut++;
                    }
                }
            Assert.Greater(lost, 100, "phải có đủ trận thua để đo");
            Assert.Less(cut / (float)lost, 0.03f, cut + " / " + lost + " cảnh thua mất hơn 15% thân đối thủ");
        }

        /// <summary>Thua trùm to (nấm khổng lồ, người đá): máy phải thấy cả đầu nó phía sau bé, bé vẫn nằm trên tấm kết quả.</summary>
        [Test]
        public void Lose_ShowsTheWholeBigFoe_AboveThePet()
        {
            foreach (int floor in new[] { 10, 40, 50 })
            {
                DuelSimulation sim = Fight(floor, 5);
                DuelFighter me = sim.Fighters[0], foe = sim.Fighters[1];
                float tall = MonsterModelCatalog.Height(foe.Monster.Kind, foe.Monster.Size), loom = TowerDuelCam.Loom(tall);
                Assert.Greater(loom, 0.5f, "tầng " + floor + " trùm cao " + tall);
                me.Body.X = 0f;
                me.Body.Y = 0f;
                for (int k = 0; k < 12; k++)
                {
                    float a = k * 0.52f, gap = 1.6f + foe.Size;
                    foe.Body.X = gap * (float)Math.Cos(a);
                    foe.Body.Y = gap * (float)Math.Sin(a);
                    foreach (float aspect in Aspects)
                    {
                        float facing = a + 0.66f, turn = TowerDuelCam.LoseTurn(sim, 0, facing, aspect, out float x, out float y);
                        DuelView v = TowerDuelCam.Lose(TowerDuelCam.MoveSeconds(turn), TowerDuelCam.Fight(2f, aspect), aspect, turn, loom);
                        TowerDuelCam.Place(v, Vector2.Zero, Vector2.Zero, Gate(sim), facing, out Vector3 eye, out Vector3 look);
                        float Up(Vector3 p)   // −1 = đáy khung, 1 = đỉnh khung
                        {
                            Vector3 f = Vector3.Normalize(look - eye), r = Vector3.Normalize(Vector3.Cross(f, Vector3.UnitY)), u = Vector3.Cross(r, f), d = p - eye;
                            return Vector3.Dot(d, u) / Vector3.Dot(d, f) / (float)Math.Tan(v.Fov * Math.PI / 360.0);
                        }
                        string where = "tầng " + floor + ", hướng " + k + ", màn " + aspect;
                        Assert.Less(Up(new Vector3(x, tall, y)), 0.98f, where + ": thấy cả đầu trùm");
                        Assert.Greater(Up(new Vector3(0f, 0f, 0f)), -0.42f, where + ": bé không chìm sau tấm kết quả");
                    }
                }
            }
        }

        [Test]
        public void Rush_GoesFromTheRingIntoTheGate()
        {
            Assert.AreEqual(0f, TowerDuelCam.Rush(-1f));
            Assert.AreEqual(1f, TowerDuelCam.Rush(2f), 1e-4f);
            for (float t = 0.02f; t <= 1f; t += 0.02f) Assert.Greater(TowerDuelCam.Rush(t), TowerDuelCam.Rush(t - 0.02f));
        }
    }
}
