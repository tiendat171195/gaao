using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Leo tháp: đối thủ luôn đánh trả (22/12/2026, Dat: "thỉnh thoảng boss cứ chạy mà k đánh trả khiến qua màn khá dễ ... nhất là khi tôi dí
    /// boss tới gần viền"). Người chơi giả ở đây chỉ biết dí: đứng phía giữa sân, bám sát, hồi chiêu là đánh, không bao giờ lùi.
    /// </summary>
    public class TowerFightBackTests
    {
        private static readonly BattleElement[] Elements = { BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Steel, BattleElement.Shadow };

        [SetUp]
        public void SetUp() => TowerBook.Rebuild();

        /// <summary>Dí sát + đẩy ra viền; né vùng đỏ nửa số lần.</summary>
        private sealed class Chaser : IDuelController
        {
            private readonly SeededRandom _r;
            private readonly Dictionary<int, bool> _dodge = new Dictionary<int, bool>();
            private readonly bool _acts;
            private float _next;

            public Chaser(ulong seed, bool acts = true)
            {
                _r = new SeededRandom(seed, 3UL);
                _acts = acts;
            }

            public DuelCommand Think(DuelSimulation sim, int side)
            {
                DuelFighter me = sim.Fighters[side], foe = sim.Opponent(side);
                if (sim.IsOver || !me.Alive) return default;
                foreach (DuelStrike s in sim.Strikes)
                {
                    if (s.Owner == side || s.Done || s.Delay > 0.45f || s.Zone.Distance(me.X, me.Y) > 0.4f) continue;
                    if (!_dodge.TryGetValue(s.Id, out bool d)) _dodge[s.Id] = d = _r.NextDouble() < 0.5;
                    if (d && _acts) return DuelCommand.Move(me.X - s.Zone.X + 0.01f, me.Y - s.Zone.Y);
                }
                if (_acts && sim.Time >= _next)
                {
                    _next = sim.Time + 0.35f;
                    if (sim.SkillReady(side) && sim.Gap < 2.5f) return DuelCommand.Do(DuelAction.Skill);
                    if (sim.PounceReady(side)) return DuelCommand.Do(DuelAction.Pounce);
                }
                if (sim.Gap < 0.35f) return default;
                float r = Math.Max(0.1f, (float)Math.Sqrt(foe.X * foe.X + foe.Y * foe.Y));
                return DuelCommand.Move(foe.X - foe.X / r * 0.7f - me.X, foe.Y - foe.Y / r * 0.7f - me.Y);
            }
        }

        private static TowerFight Reference(int floor, int i)
        {
            var stats = new StatsConfig();
            TowerFloor f = TowerBook.Get(floor);
            BattleElement e = f.Stage == EvolutionStage.Baby ? BattleElement.None : Elements[i % 5];
            AdultForm form = f.Stage >= EvolutionStage.Adult ? (AdultForm)(int)e : AdultForm.None;
            return TowerFights.Build(f, HunterStats.From(StatsRules.Compute(f.Stage, form, 1f, stats)), new BattleKit(e, (int)f.Stage, (int)Species.Cat, 0),
                                     TowerService.FoeStatsFor(f, stats), (ulong)(floor * 100 + i + 1));
        }

        private static bool Struck(DuelSimulation s)
        {
            foreach (DuelEvent e in s.Events)
                if (e.Side == 1 && (e.Kind == HuntEventKind.Bite || e.Kind == HuntEventKind.Lunge || e.Kind == HuntEventKind.Pounce || e.Kind == HuntEventKind.Skill ||
                                    e.Kind == HuntEventKind.Ultimate || e.Kind == HuntEventKind.Telegraph || e.Kind == HuntEventKind.Attack || e.Kind == HuntEventKind.Defend))
                    return true;
            return false;
        }

        /// <summary>Đối thủ lúc này không tự ra đòn được (choáng, gầm, đang ra đòn dở, bé ẩn mình) — không tính là đứng không.</summary>
        private static bool Busy(DuelSimulation s)
        {
            DuelFighter f = s.Fighters[1];
            return !f.Alive || f.StunLeft > 0f || f.RoarLeft > 0f || f.BurstLeft > 0f || s.Fighters[0].Body.Invisible ||
                   (f.IsMonster && f.Monster.Phase != MonsterPhase.Approach);
        }

        private static float FromEdge(DuelSimulation s, DuelFighter f) => s.Arena.EdgeAt(f.X, f.Y) - f.Size - (float)Math.Sqrt(f.X * f.X + f.Y * f.Y);

        [Test]
        public void EveryFloor_ChasedToTheEdge_FoeKeepsFightingBack()
        {
            foreach (TowerFloor f in TowerBook.Floors)
            {
                for (int i = 0; i < 2; i++)
                {
                    TowerFight t = Reference(f.Number, i);
                    DuelSimulation s = t.Sim;
                    var me = new Chaser((ulong)(f.Number * 7 + i));
                    float dt = s.Config.TickSeconds, since = 0f, longest = 0f, idle = 0f, free = 0f, stuck = 0f, px = 0f, py = 0f;
                    while (!s.IsOver)
                    {
                        s.Apply(0, me.Think(s, 0));
                        s.Apply(1, t.Foe.Think(s, 1));
                        s.Step();
                        DuelFighter o = s.Fighters[1];
                        if (Struck(s) || Busy(s)) since = 0f;
                        else
                        {
                            since += dt;
                            if (since > 1f) idle += dt;
                        }
                        free += dt;
                        longest = Math.Max(longest, since);
                        // chạy tại chỗ: muốn chạy ra xa bé mà viền chặn
                        float ax = o.X - s.Fighters[0].X, ay = o.Y - s.Fighters[0].Y, moved = Math.Abs(o.X - px) + Math.Abs(o.Y - py);
                        if (!o.IsMonster && !Busy(s) && o.Body.MoveX * ax + o.Body.MoveY * ay > 0.3f && FromEdge(s, o) < 0.15f && moved < 1.2f * dt) stuck += dt;
                        px = o.X;
                        py = o.Y;
                    }
                    Assert.Less(longest, 4f, $"{f.Code} ({f.FoeName}): {longest:0.0} giây liền không ra đòn nào");
                    Assert.Less(idle / Math.Max(1f, free), 0.2f, $"{f.Code} ({f.FoeName}): đứng không quá nhiều");
                    Assert.Less(stuck, 0.8f, $"{f.Code} ({f.FoeName}): chạy tại chỗ ở viền");
                }
            }
        }

        [Test]
        public void LowHpVillain_StepsBackBriefly_ThenHitsBack()
        {
            foreach (int floor in new[] { 1, 9, 26, 47, 60, 91 })
            {
                TowerFight t = Reference(floor, 1);
                DuelSimulation s = t.Sim;
                DuelFighter o = s.Fighters[1], me = s.Fighters[0];
                me.Body.Atk = 1f;   // cào không đau: xem đối thủ máu thấp làm gì
                var p = new Chaser(5UL, acts: false);
                int strikes = 0;
                float away = 0f, secs = 0f, dt = s.Config.TickSeconds;
                for (int k = 0; k < 30 * 15 && !s.IsOver; k++)
                {
                    o.Body.Hp = o.Body.MaxHp * 0.2f;
                    me.Body.Hp = me.Body.MaxHp;
                    s.Apply(0, p.Think(s, 0));
                    s.Apply(1, t.Foe.Think(s, 1));
                    s.Step();
                    if (Struck(s)) strikes++;
                    float dx = o.X - me.X, dy = o.Y - me.Y, d = Math.Max(0.01f, (float)Math.Sqrt(dx * dx + dy * dy));
                    if ((o.Body.MoveX * dx + o.Body.MoveY * dy) / d > 0.4f) away += dt;
                    secs += dt;
                }
                Assert.GreaterOrEqual(strikes, 12, $"tầng {floor}: máu thấp vẫn phải đánh trả");
                Assert.Less(away / secs, 0.4f, $"tầng {floor}: máu thấp mà cứ chạy hoài");
            }
        }

        [Test]
        public void VillainPinnedAtTheEdge_HitsBack_AndGetsOut()
        {
            foreach (int floor in new[] { 3, 13, 29, 49, 71, 93 })
            {
                int attacks = 0, escapes = 0;
                for (int i = 0; i < 4; i++)
                {
                    TowerFight t = Reference(floor, i);
                    DuelSimulation s = t.Sim;
                    DuelFighter o = s.Fighters[1], me = s.Fighters[0];
                    float edge = s.Config.ArenaRadius - o.Size;
                    o.Body.X = edge - 0.05f;
                    o.Body.Y = 0f;
                    me.Body.X = edge - 0.05f - o.Size - me.Size - 0.2f;
                    me.Body.Y = 0f;
                    me.Body.Atk = 1f;
                    var p = new Chaser((ulong)i + 9UL, acts: false);
                    for (int k = 0; k < 30 * 5; k++)
                    {
                        me.Body.Hp = me.Body.MaxHp;
                        s.Apply(0, p.Think(s, 0));
                        s.Apply(1, t.Foe.Think(s, 1));
                        s.Step();
                        if (Struck(s)) attacks++;
                        if (FromEdge(s, o) < 1f) continue;
                        escapes++;
                        break;
                    }
                }
                Assert.Greater(attacks, 3, $"tầng {floor}: bị dồn góc phải đánh trả");
                Assert.GreaterOrEqual(escapes, 2, $"tầng {floor}: bị dồn góc phải biết đường thoát ra");
            }
        }

        // ------------------------------------------------------------------ phá vây

        private static readonly HunterStats Tough = new HunterStats { Hp = 4000, Atk = 1, Def = 20, Spd = 20, Crit = 0 };
        private static readonly HunterStats Plain = new HunterStats { Hp = 900, Atk = 14, Def = 15, Spd = 20, Crit = 0 };
        private static readonly BattleKit Teen = new BattleKit(BattleElement.Water, (int)EvolutionStage.Teen, (int)Species.Cat, 0);

        private static DuelSimulation MonsterFight(MonsterKind kind, bool elite = false, ulong seed = 3) =>
            new DuelSimulation(Tough, Teen, new DuelMonsterSpec { Kind = kind, Stats = Plain, Elite = elite }, seed);

        private static DuelSimulation VillainFight(bool burst, ulong seed = 3)
        {
            var s = new DuelSimulation(Tough, Plain, Teen, Teen, seed);
            if (burst) s.SetCornerBreak(1);
            return s;
        }

        /// <summary>Ghim đối thủ sát viền, bé đứng phía trong ôm sát.</summary>
        private static void Pin(DuelSimulation s, bool foe = true, bool me = true)
        {
            DuelFighter a = s.Fighters[0], b = s.Fighters[1];
            if (foe)
            {
                b.Body.X = s.Config.ArenaRadius - b.Size - 0.1f;
                b.Body.Y = 0f;
            }
            if (!me) return;
            a.Body.X = b.Body.X - a.Size - b.Size - 0.2f;
            a.Body.Y = 0f;
        }

        private static bool Has(DuelSimulation s, HuntEventKind kind, int side, int value = -99)
        {
            foreach (DuelEvent e in s.Events)
                if (e.Kind == kind && e.Side == side && (value == -99 || e.Value == value)) return true;
            return false;
        }

        /// <summary>Giữ thế dồn góc tới lúc đối thủ bắt đầu gồng phá vây. false = quá `seconds` giây không có.</summary>
        private static bool RunToBurst(DuelSimulation s, float seconds)
        {
            for (int k = 0; k < seconds * 30f; k++)
            {
                Pin(s);
                s.Apply(0, default);
                s.Apply(1, default);
                s.Step();
                if (Has(s, HuntEventKind.Telegraph, 1, (int)MonsterMove.Burst)) return true;
            }
            return false;
        }

        [Test]
        public void PinnedBoss_BracesThenShovesThePlayerBackToTheMiddle()
        {
            foreach (DuelSimulation s in new[] { MonsterFight(MonsterKind.StoneGolem), MonsterFight(MonsterKind.Boar, elite: true), VillainFight(true) })
            {
                Assert.IsTrue(RunToBurst(s, 12f), "bị ghim sát viền mãi thì phải phá vây");
                bool warned = false;
                foreach (DuelStrike w in s.Strikes) warned |= w.Owner == 1 && w.WarnOnly && !w.Done && w.Zone.Radius > 1.5f;
                Assert.IsTrue(warned, "phá vây có vòng đỏ báo trước");
                float x = s.Fighters[0].X, hp = s.Fighters[0].Body.Hp;
                bool boom = false;
                for (int k = 0; k < 60 && !boom; k++)
                {
                    s.Apply(0, default);
                    s.Step();
                    boom = Has(s, HuntEventKind.Slam, 1, (int)MonsterMove.Burst);
                }
                Assert.IsTrue(boom, "gồng xong thì nổ sóng");
                Assert.Less(s.Fighters[0].Body.Hp, hp, "đứng yên trong vòng đỏ thì trúng");
                for (int k = 0; k < 12; k++) s.Step();
                Assert.Less(s.Fighters[0].X, x - 1.5f, "bị đẩy trượt về phía giữa sân");
            }
        }

        [Test]
        public void Burst_ParriedInTheGoldenFlash_IsCancelled_AndFoeIsStunned()
        {
            foreach (DuelSimulation s in new[] { MonsterFight(MonsterKind.StoneGolem), VillainFight(true) })
            {
                Assert.IsTrue(RunToBurst(s, 12f));
                bool parried = false, boom = false;
                float hp = s.Fighters[0].Body.Hp;
                for (int k = 0; k < 45; k++)
                {
                    bool now = s.Parryable(0) && !parried;
                    s.Apply(0, now ? DuelCommand.Do(DuelAction.Pounce) : default);
                    s.Step();
                    if (now && Has(s, HuntEventKind.Parry, 0))
                    {
                        parried = true;
                        Assert.Less(hp - s.Fighters[0].Body.Hp, 5f, "đỡ được: không ăn đòn");
                        Assert.Greater(s.Fighters[1].StunLeft, 0f, "đối thủ choáng");
                        Assert.LessOrEqual(s.Fighters[1].BurstLeft, 0f, "mất đòn phá vây");
                    }
                    boom |= Has(s, HuntEventKind.Slam, 1, (int)MonsterMove.Burst);
                }
                Assert.IsTrue(parried, "đỡ đúng lúc lóe vàng");
                Assert.IsFalse(boom, "đỡ được thì sóng không nổ");
            }
        }

        [Test]
        public void Burst_RollingOut_IsSafe()
        {
            DuelSimulation s = VillainFight(true);
            Assert.IsTrue(RunToBurst(s, 12f));
            float hp = s.Fighters[0].Body.Hp;
            bool boom = false;
            for (int k = 0; k < 45 && !boom; k++)
            {
                s.Apply(0, s.Fighters[1].BurstLeft < 0.5f && s.RollReady(0) ? DuelCommand.Roll(-1f, 0f) : DuelCommand.Move(-1f, 0f));
                s.Step();
                boom = Has(s, HuntEventKind.Slam, 1, (int)MonsterMove.Burst);
            }
            Assert.IsTrue(boom);
            Assert.Less(hp - s.Fighters[0].Body.Hp, 5f, "chạy / lướt ra khỏi vòng đỏ thì không sao");
        }

        [Test]
        public void OneVsOne_NeverBursts()
        {
            DuelSimulation s = VillainFight(false);
            Assert.AreEqual(DuelCorner.None, s.Fighters[0].Corner);
            Assert.AreEqual(DuelCorner.None, s.Fighters[1].Corner);
            Assert.IsFalse(RunToBurst(s, 10f), "luật phá vây chỉ có ở Leo tháp");
        }

        [Test]
        public void TowerFloors_BossAndEliteCanBurst_OthersCannot()
        {
            foreach (TowerFloor f in TowerBook.Floors)
            {
                DuelCorner c = Reference(f.Number, 0).Sim.Fighters[1].Corner;
                Assert.AreEqual(f.Boss || f.Elite ? DuelCorner.Burst : f.Monster ? DuelCorner.Slip : DuelCorner.None, c, f.Code);
            }
        }

        // ------------------------------------------------------------------ quái

        [Test]
        public void SmallMonster_PinnedAtTheEdge_SlipsAlongTheWall()
        {
            DuelSimulation s = MonsterFight(MonsterKind.Slime);
            Pin(s);
            float y = 0f;
            for (int k = 0; k < 30 * 6; k++)
            {
                Pin(s, foe: false);
                s.Apply(0, default);
                s.Step();
                y = Math.Max(y, Math.Abs(s.Fighters[1].Y));
            }
            Assert.Greater(y, 0.6f, "quái nhỏ bị ép vào viền thì lách sang bên");
        }

        [Test]
        public void HuggedBoss_SwipesBetweenBigAttacks()
        {
            DuelSimulation s = MonsterFight(MonsterKind.StoneGolem);   // bộ đòn gốc không có đòn cắn / tát
            int swipes = 0, slams = 0;
            for (int k = 0; k < 30 * 20 && !s.IsOver; k++)
            {
                s.Fighters[0].Body.X = s.Fighters[1].X - s.Fighters[0].Size - s.Fighters[1].Size - 0.2f;
                s.Fighters[0].Body.Y = s.Fighters[1].Y;
                s.Apply(0, default);
                s.Step();
                if (Has(s, HuntEventKind.Telegraph, 1, (int)MonsterMove.Melee)) swipes++;
                if (Has(s, HuntEventKind.Telegraph, 1, (int)MonsterMove.Smash)) slams++;
            }
            Assert.Greater(swipes, 2, "bị ôm sát: tát trả giữa 2 đòn lớn");
            Assert.Greater(slams, 2, "tát trả không làm mất đòn lớn");
        }

        [Test]
        public void HuggedMushroom_StepsInAndBites()
        {
            DuelSimulation s = MonsterFight(MonsterKind.Mushroom);
            int bites = 0;
            for (int k = 0; k < 30 * 15 && !s.IsOver; k++)
            {
                DuelFighter a = s.Fighters[0], b = s.Fighters[1];
                if (k % 60 == 0)   // bé đứng vừa tầm vuốt (0,5 m) — ngoài miệng nấm (0,4 m)
                {
                    b.Body.X = 1f;
                    b.Body.Y = 0f;
                    a.Body.X = 1f - a.Size - b.Size - 0.5f;
                    a.Body.Y = 0f;
                }
                s.Apply(0, default);
                s.Step();
                if (Has(s, HuntEventKind.Telegraph, 1, (int)MonsterMove.Melee)) bites++;
            }
            Assert.Greater(bites, 2, "nấm bị áp sát phải nhích vào cắn, không đứng im chịu cào");
        }

        [Test]
        public void MeleeMonster_LeapsAtARunner()
        {
            foreach (MonsterKind kind in new[] { MonsterKind.Slime, MonsterKind.Bat, MonsterKind.Golem, MonsterKind.KingSlime })
            {
                DuelSimulation s = MonsterFight(kind);
                bool leap = false;
                for (int k = 0; k < 30 * 12 && !leap; k++)
                {
                    DuelFighter a = s.Fighters[0], b = s.Fighters[1];
                    a.Body.X = b.X > 0f ? -4.5f : 4.5f;   // luôn đứng tít phía bên kia sân
                    a.Body.Y = 0f;
                    s.Apply(0, default);
                    s.Step();
                    leap = Has(s, HuntEventKind.Telegraph, 1, (int)MonsterMove.Leap);
                }
                Assert.IsTrue(leap, kind + ": bé đứng xa mãi thì chồm tới");
            }
        }

        [Test]
        public void BossSpecialMove_DoesNotSilenceNormalAttacks()
        {
            // giai đoạn 2: xong chiêu riêng (nhảy đè / mưa đá, hồi 7 giây) thì đòn thường vẫn tới đúng nhịp, không đứng không 7 giây
            foreach (MonsterKind kind in new[] { MonsterKind.KingSlime, MonsterKind.StoneGolem, MonsterKind.CrystalGolem, MonsterKind.BoarChief })
            {
                var s = new DuelSimulation(Tough, new BattleKit(BattleElement.None, 0), new DuelMonsterSpec { Kind = kind, Stats = Plain }, 3);
                HuntMonster m = s.Fighters[1].Monster;
                MonsterAttackDef special = m.Def.Special;
                var p = new Chaser(6UL, acts: false);
                float from = -1f, worst = -1f;
                for (int k = 0; k < 30 * 60 && !s.IsOver; k++)
                {
                    s.Fighters[1].Body.Hp = Math.Min(s.Fighters[1].Body.Hp, s.Fighters[1].Body.MaxHp * 0.45f);
                    s.Fighters[0].Body.Hp = s.Fighters[0].Body.MaxHp;
                    m.Poise = 0f;
                    s.Apply(0, p.Think(s, 0));
                    s.Step();
                    if (m.Attack == special && Has(s, HuntEventKind.Attack, 1)) from = s.Time;
                    else if (from >= 0f && Has(s, HuntEventKind.Telegraph, 1) && (m.Attack == m.Def.Primary || m.Attack == m.Def.Secondary || m.Attack == special))
                    {
                        worst = Math.Max(worst, s.Time - from);
                        from = -1f;
                    }
                }
                Assert.Greater(worst, 0f, kind + ": phải có ra chiêu riêng ở giai đoạn 2");
                Assert.Less(worst, 5f, kind + ": xong chiêu riêng mà đứng không quá lâu");
            }
        }

        [Test]
        public void MashingPounce_DoesNotParryEverything()
        {
            // bấm Vồ mỗi bước: chạm sớm là hụt luôn đòn đó, không khóa cứng được trùm
            DuelSimulation s = MonsterFight(MonsterKind.StoneGolem);
            int attacks = 0, parries = 0, slams = 0;
            for (int k = 0; k < 30 * 30 && !s.IsOver; k++)
            {
                s.Fighters[1].Body.Hp = s.Fighters[1].Body.MaxHp;
                s.Apply(0, DuelCommand.Do(DuelAction.Pounce));
                s.Step();
                if (Has(s, HuntEventKind.Telegraph, 1)) attacks++;
                if (Has(s, HuntEventKind.Parry, 0)) parries++;
                if (Has(s, HuntEventKind.Slam, 1)) slams++;
            }
            Assert.Greater(attacks, 6);
            Assert.Less(parries, attacks * 0.3f, "bấm bừa không được đỡ hết");
            Assert.Greater(slams, 3, "trùm vẫn ra được đòn lớn");
        }

        [Test]
        public void MonsterBoss_CannotBeStunLocked()
        {
            var steel = new BattleKit(BattleElement.Steel, (int)EvolutionStage.Adult, (int)Species.Cat, 0);
            foreach (MonsterKind kind in new[] { MonsterKind.StoneGolem, MonsterKind.BoarChief })
            {
                var s = new DuelSimulation(Tough, steel, new DuelMonsterSpec { Kind = kind, Stats = Plain }, 5);
                var p = new Chaser(4UL);
                float stunned = 0f, secs = 0f;
                for (int k = 0; k < 30 * 40 && !s.IsOver; k++)
                {
                    s.Fighters[1].Body.Hp = s.Fighters[1].Body.MaxHp;
                    s.Fighters[0].Body.Hp = s.Fighters[0].Body.MaxHp;
                    s.Apply(0, p.Think(s, 0));
                    s.Step();
                    secs += s.Config.TickSeconds;
                    if (s.Fighters[1].Monster.Phase == MonsterPhase.Stunned) stunned += s.Config.TickSeconds;
                }
                Assert.Less(stunned / secs, 0.35f, kind + ": cứ vồ liên tục là trùm đứng khựng cả trận");
            }
        }
    }
}
