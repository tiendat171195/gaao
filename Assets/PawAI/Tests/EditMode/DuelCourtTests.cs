using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Garden.Scenery;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Sân 1vs1 "sới hội làng" (23/12): lưới 3 buổi hợp lệ + đủ nhẹ, trong vòng đánh phẳng và trống, cờ hội đúng màu + đúng bên, dựng sẵn được khi chưa biết đối thủ,
    /// máy quay lúc thắng / thua không bị vật nào (kể cả đối thủ đang nằm) che bé.
    /// </summary>
    public class DuelCourtTests
    {
        private static readonly float[] Aspects = { 0.42f, 0.4615f, 0.5625f, 0.75f };
        private static readonly CourtLight[] Lights = { CourtLight.Day, CourtLight.Dusk, CourtLight.Night };
        private static readonly HunterStats Stats = new HunterStats { Hp = 300, Atk = 30, Def = 20, Spd = 25, Crit = 5 };

        private static DuelSimulation Fight(ulong seed = 5UL, BattleElement mine = BattleElement.Fire, BattleElement his = BattleElement.Water, EvolutionStage stage = EvolutionStage.Adult) =>
            new DuelSimulation(Stats, Stats, new BattleKit(mine, (int)stage, (int)Species.Cat, 0), new BattleKit(his, (int)stage, (int)Species.Cat, 0), seed);

        private static TowerArenaSpec Spec(CourtLight light, DuelSimulation sim, int me = 0) =>
            new TowerArenaSpec { Theme = DuelCourt.Theme, Floor = (int)light, Radius = sim.Config.ArenaRadius, GateAngle = TowerDuelCam.GateAngle(sim, me) };

        private static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();

        // ------------------------------------------------------------------ lưới

        [Test]
        public void EveryLight_IsValidAndLightEnough()
        {
            foreach (CourtLight light in Lights)
            {
                TowerArenaScene s = TowerArenaScenery.Build(Spec(light, Fight()));
                MeshData sky = TowerArenaScenery.CourtSky(), heaven = TowerArenaScenery.CourtHeaven(light);
                foreach (MeshData m in s.All().Concat(new[] { sky, heaven }))
                    if (!m.IsEmpty) Assert.IsTrue(m.IsValid(out string why), light + " " + m.Name + ": " + why);
                foreach (MeshData m in new[] { s.Ground, s.Gate, s.Runes, s.Drum, s.Far, s.Plants, sky }) Assert.IsFalse(m.IsEmpty, light + " thiếu " + m.Name);
                int all = s.VertexCount + sky.VertexCount + heaven.VertexCount;
                TestContext.WriteLine(light + ": " + all + " đỉnh");
                Assert.LessOrEqual(all, 80000, light + ": nặng hơn bãi Săn quái thì máy tầm trung không kham nổi");
                Assert.IsTrue(s.GateDoor.IsEmpty, "cổng làng, không phải cổng lên tầng");
                Assert.AreEqual(2, s.DrumAt.Count, "2 trống hội");
            }
        }

        [Test]
        public void InsideTheRing_TheGroundIsFlat_AndNothingSticksUp()
        {
            DuelSimulation sim = Fight();
            foreach (CourtLight light in Lights)
            {
                TowerArenaScene s = TowerArenaScenery.Build(Spec(light, sim));
                float radius = sim.Config.ArenaRadius;
                foreach (MeshData m in s.All())
                {
                    if (m == s.Cards || m == s.Spin || m == s.Drum) continue;   // quầng sáng không phải vật; trống có gốc riêng (xem dưới)
                    Vector3 bad = m.Pos.FirstOrDefault(v => Flat(v) < radius && Math.Abs(v.Y) > 0.12f);
                    Assert.AreEqual(default(Vector3), bad, light + ", lưới " + m.Name + " nhô lên trong vòng đánh");
                }
                Assert.IsTrue(s.Ground.Pos.Any(v => Flat(v) < radius), "phải có mặt sới");
                Assert.IsTrue(s.Ground.Pos.Where(v => Flat(v) < radius).All(v => Math.Abs(v.Y) < 0.02f), light + ": mặt sới phẳng ở y = 0, chân bé không lún");
                float drum = s.Drum.Pos.Max(v => Flat(v));
                foreach (Vector4 d in s.DrumAt) Assert.Greater(new Vector2(d.X, d.Z).Length() - drum, radius + 0.2f, "trống không lấn vào sới");
                Assert.Greater(s.Guests.Count, 5);
                foreach (CourtGuest g in s.Guests)
                {
                    Assert.Greater(Flat(g.Pos), radius + 0.3f, "khách ngồi ngoài sới");
                    float a = g.Yaw * (float)Math.PI / 180f;
                    Assert.Greater(Vector2.Dot(new Vector2((float)Math.Sin(a), (float)Math.Cos(a)), -Vector2.Normalize(new Vector2(g.Pos.X, g.Pos.Z))), 0.3f, "khách quay mặt vào sới");
                }
            }
        }

        [Test]
        public void SameSpec_SameCourt_AndTheOtherSideIsTheSameCourtTurnedAround()
        {
            DuelSimulation sim = Fight();
            TowerArenaScene a = TowerArenaScenery.Build(Spec(CourtLight.Day, sim)), b = TowerArenaScenery.Build(Spec(CourtLight.Day, sim)), other = TowerArenaScenery.Build(Spec(CourtLight.Day, sim, 1));
            CollectionAssert.AreEqual(a.Ground.Pos, b.Ground.Pos);
            CollectionAssert.AreEqual(a.Plants.Pos, b.Plants.Pos);
            Assert.AreEqual(0f, Vector3.Distance(a.GatePos, new Vector3(-other.GatePos.X, other.GatePos.Y, -other.GatePos.Z)), 0.02f, "bên kia nhìn thấy cổng ở đúng chỗ như bên này");
        }

        // ------------------------------------------------------------------ cờ hội

        [Test]
        public void Flags_TakeTheElementColours_MineOnTheLeft()
        {
            DuelSimulation sim = Fight();
            for (int me = 0; me < 2; me++)
            {
                TowerArenaScene s = TowerArenaScenery.Build(Spec(CourtLight.Day, sim, me));
                Vector2 gate = Vector2.Normalize(new Vector2(s.GatePos.X, s.GatePos.Z)), right = new Vector2(gate.Y, -gate.X);   // nhìn từ giữa sới về phía cổng
                Assert.AreEqual(3, s.Cloths.Count(c => c.Mine));
                Assert.AreEqual(3, s.Cloths.Count(c => !c.Mine));
                Vector4[] before = s.Cloths[0].Mesh.Col.ToArray();
                s.Dye(new Vector4(1f, 0f, 0f, 1f), new Vector4(0f, 0f, 1f, 1f));
                foreach (CourtCloth c in s.Cloths)
                {
                    float side = c.At.Average(i => Vector2.Dot(new Vector2(c.Mesh.Pos[i].X, c.Mesh.Pos[i].Z), right));
                    Assert.IsTrue(c.Mine ? side < -1f : side > 1f, "cờ bé mình bên trái cổng, cờ đối thủ bên phải");
                    foreach (int i in c.At)
                    {
                        Vector4 v = c.Mesh.Col[i];
                        Assert.IsTrue(c.Mine ? v.X > 0.4f && v.Z == 0f : v.Z > 0.4f && v.X == 0f, "ô giữa cờ đúng màu hệ");
                    }
                }
                CourtCloth first = s.Cloths[0];
                int other = Enumerable.Range(0, before.Length).First(i => !s.Cloths.Any(c => c.Mesh == first.Mesh && c.At.Contains(i)));
                Assert.AreEqual(before[other], first.Mesh.Col[other], "chỉ tô ô giữa cờ");
                Assert.AreEqual(before[first.At[0]].W, first.Mesh.Col[first.At[0]].W, "cờ vẫn bay theo gió như cũ");
            }
        }

        /// <summary>Sới dựng sẵn từ lúc mở sảnh: chỉ dùng được nếu chỗ đứng không đổi theo đối thủ, chỉ số, tuổi, seed.</summary>
        [Test]
        public void PreBuiltCourt_FitsEveryOpponent()
        {
            var one = new HunterStats { Hp = 100f, Atk = 10f, Def = 1f, Spd = 1f };
            var sample = new DuelSimulation(one, one, new BattleKit(), new BattleKit(), 1UL);   // = TowerArena.PrepareCourt
            foreach (EvolutionStage stage in new[] { EvolutionStage.Child, EvolutionStage.Teen, EvolutionStage.Adult })
            foreach (BattleElement foe in new[] { BattleElement.None, BattleElement.Steel, BattleElement.Shadow })
            {
                DuelSimulation real = Fight(987654321UL, BattleElement.Light, foe, stage);
                Assert.AreEqual(sample.Config.ArenaRadius, real.Config.ArenaRadius);
                for (int me = 0; me < 2; me++) Assert.AreEqual(TowerDuelCam.GateAngle(sample, me), TowerDuelCam.GateAngle(real, me), 1e-4f);
            }
        }

        // ------------------------------------------------------------------ ánh sáng

        [Test]
        public void Light_FollowsTheGarden_AndReadsBackTheSameFromItsOwnLook()
        {
            Assert.AreEqual(CourtLight.Day, DuelCourt.LightOf(0f, 0.9f));
            Assert.AreEqual(CourtLight.Dusk, DuelCourt.LightOf(0f, 0.2f), "nắng thấp");
            Assert.AreEqual(CourtLight.Dusk, DuelCourt.LightOf(0.4f, 0.1f), "chạng vạng");
            Assert.AreEqual(CourtLight.Night, DuelCourt.LightOf(1f, 0.7f));
            foreach (CourtLight l in Lights)   // đang xem kết quả thì đèn là của sới: dựng sẵn trận kế phải ra đúng buổi đó
            {
                TowerArenaLook look = DuelCourt.Look(l);
                Assert.AreEqual(l, DuelCourt.LightOf(look.Night, (float)Math.Sin(look.SunPitch * Math.PI / 180.0)));
            }
        }

        // ------------------------------------------------------------------ máy quay

        private static string Blocking(TowerArenaScene s, Vector3 eye, Vector3 pet, float r)
        {
            Vector3 way = pet - eye;
            float len = way.LengthSquared();
            foreach (MeshData m in s.Sectors.Concat(new[] { s.Low, s.Plants, s.Gate, s.Far }))
                foreach (Vector3 v in m.Pos)
                {
                    if (v.Y < 0.2f) continue;
                    float t = Vector3.Dot(v - eye, way) / len;
                    if (t >= 0f && t <= 1f && Vector3.Distance(v, eye + way * t) < r) return m.Name + " tại " + v;
                }
            return null;
        }

        [Test]
        public void Win_ThePetStandsClear_OfTheFoeLyingThere()
        {
            DuelSimulation sim = Fight();
            TowerArenaScene s = TowerArenaScenery.Build(Spec(CourtLight.Day, sim));
            Vector2 gate = new Vector2(s.GatePos.X, s.GatePos.Z);
            DuelFighter foe = sim.Fighters[1];
            int near = 0, all = 0;
            foreach (float aspect in Aspects)
                for (int k = 0; k < 60; k++)
                {
                    float a = k * 2.4f, r = 5f * (float)Math.Sqrt(k / 60f);
                    foe.Body.X = r * (float)Math.Cos(a);
                    foe.Body.Y = r * (float)Math.Sin(a);
                    var down = new Vector2(foe.X, foe.Y);
                    TowerDuelCam.Podium(sim, gate.X, gate.Y, aspect, out float x, out float y, down);
                    var hero = new Vector2(x, y);
                    string where = "màn " + aspect + ", đối thủ nằm ở " + down;
                    Assert.Less(hero.Length(), sim.Config.ArenaRadius, where + ": bé đứng trong sới");
                    Assert.Greater(Vector2.Distance(hero, down), 0.75f, where + ": bé không đứng lên đối thủ");
                    TowerDuelCam.Place(TowerDuelCam.Win(TowerDuelCam.MoveSeconds(180f), TowerDuelCam.Fight(3f, aspect), aspect, 180f), Vector2.Zero, hero, gate, 0f, out Vector3 eye, out _);
                    Assert.Less(Flat(eye), 5.5f, where + ": máy đứng trong vòng rơm");
                    if (k % 12 == 0) Assert.IsNull(Blocking(s, eye, new Vector3(x, 0.45f, y), 0.12f), where + ": có vật che bé");
                    Vector2 cam = new Vector2(eye.X, eye.Z), way = hero - cam;
                    float t = Math.Max(0f, Math.Min(1f, Vector2.Dot(down - cam, way) / way.LengthSquared()));
                    all++;
                    if (Vector2.Distance(down, cam + way * t) < 0.6f) near++;
                }
            Assert.Less(near / (float)all, 0.03f, near + " / " + all + " lần đối thủ nằm chắn giữa máy và bé");
        }

        [Test]
        public void Lose_NothingHidesThePet_WhereverItFell()
        {
            DuelSimulation sim = Fight();
            TowerArenaScene s = TowerArenaScenery.Build(Spec(CourtLight.Day, sim));
            DuelFighter me = sim.Fighters[0], foe = sim.Fighters[1];
            Vector2 gate = new Vector2(s.GatePos.X, s.GatePos.Z);
            var rng = new SeededRandom(77UL);
            float Pick(float lo, float hi) => lo + (hi - lo) * (float)rng.NextDouble();
            for (int k = 0; k < 40; k++)
            {
                float a = Pick(0f, 6.283f), r = 4.9f * (float)Math.Sqrt(Pick(0f, 1f));
                me.Body.X = r * (float)Math.Cos(a);
                me.Body.Y = r * (float)Math.Sin(a);
                foe.Body.X = me.X + Pick(-1f, 1f) * 1.2f;
                foe.Body.Y = me.Y + Pick(-1f, 1f) * 1.2f;
                float aspect = Aspects[k % Aspects.Length], facing = Pick(-3f, 3f), turn = TowerDuelCam.LoseTurn(sim, 0, facing, aspect, out _, out _);
                TowerDuelCam.Place(TowerDuelCam.Lose(TowerDuelCam.MoveSeconds(turn), TowerDuelCam.Fight(2f, aspect), aspect, turn), Vector2.Zero, new Vector2(me.X, me.Y), gate, facing, out Vector3 eye, out _);
                Assert.IsNull(Blocking(s, eye, new Vector3(me.X, 0.35f, me.Y), 0.1f), "bé ở " + me.X + " ; " + me.Y + ", màn " + aspect + ": có vật che bé");
            }
        }

        // ------------------------------------------------------------------ trống

        /// <summary>Loa điện thoại gần như câm dưới 150 Hz: tiếng trống phải còn nghe được khi bỏ hết phần trầm đó.</summary>
        [Test]
        public void Drum_IsStillHeardOnPhoneSpeakers()
        {
            float[] s = SoundSynth.Sound(SoundId.Drum);
            double low = 0.0, all = 0.0, kept = 0.0;
            double k = 1.0 - Math.Exp(-2.0 * Math.PI * 150.0 / SoundSynth.Rate);
            foreach (float v in s)
            {
                low += (v - low) * k;
                all += v * v;
                kept += (v - low) * (v - low);
            }
            Assert.Greater(kept / all, 0.25, "phần còn nghe được trên loa điện thoại");
            float tail = s.Skip(s.Length - 200).Max(v => Math.Abs(v));
            Assert.Less(tail, 0.02f, "cuối tiếng tắt êm, không bị cụt");
        }
    }
}
