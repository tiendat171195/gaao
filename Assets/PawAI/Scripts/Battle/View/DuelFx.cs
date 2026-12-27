using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Hiệu ứng trận 1vs1: dùng lại đúng bộ hiệu ứng chiêu của Săn quái (<see cref="MoveFx"/>: cách tung / vùng chờ / nổ / đạn / trúng /
    /// khiên / áp sát theo Loài × Hệ), mỗi bé 1 bộ theo loài + hệ của bé đó. Vùng chiêu chờ rơi vẽ màu hệ của bên tung (đối thủ thì
    /// thêm viền đỏ cảnh báo để mình biết mà chạy). Chỉ đọc trận, không có luật.
    /// </summary>
    public sealed partial class DuelFx : MonoBehaviour
    {
        private static readonly Color Gold = new Color(3f, 2.3f, 0.7f);
        private static readonly Color Danger = new Color(2.6f, 0.35f, 0.2f);
        internal static readonly Color ParryGold = new Color(2.8f, 2.1f, 0.5f);

        private sealed class Side
        {
            /// <summary>Bé (null nếu bên này là quái: <see cref="Mon"/>).</summary>
            public HunterView View;
            public MonsterView Mon;
            public bool Villain, Boss;
            public VillainSpikes Thorns;   // gai bóng trên lưng bé nhiễm bóng (null = không có)
            public float SmokeAcc;
            public MoveFx Moves;
            public ElementPalette Pal;
            public ArmorPlates Plates;
            public float Acc;
        }

        private sealed class Tracked
        {
            public float Delay0;
        }

        private GlowFx _g;
        private DuelSession _session;
        private Transform _root;
        private int _me;
        private readonly Side[] _sides = new Side[2];
        private readonly Dictionary<int, Tracked> _strikes = new Dictionary<int, Tracked>();
        private readonly Dictionary<int, DuelStrike> _last = new Dictionary<int, DuelStrike>();
        private readonly List<int> _gone = new List<int>();
        private float _clock;
        private float _still;   // hết trận được mấy giây: luật đứng yên nên khiên, đạn, vùng báo đang dở phải tự tan

        public System.Action<float> Shake;

        /// <param name="monster">Leo tháp: hình quái của bên là quái (bên đó không có HunterView).</param>
        /// <param name="villain">Leo tháp: đối thủ là bé nhiễm bóng (mắt đỏ, khói tím); `boss` = to hơn + quầng đỏ.</param>
        public static DuelFx Create(Transform root, GlowFx glow, DuelSession session, HunterView side0, HunterView side1,
                                    MonsterView monster = null, bool villain = false, bool boss = false)
        {
            var go = new GameObject("DuelFx");
            go.transform.SetParent(root, false);
            var fx = go.AddComponent<DuelFx>();
            fx._g = glow;
            fx._session = session;
            fx._root = root;
            fx._me = session.MySide;
            fx._sides[0] = fx.MakeSide(session.Sim.Fighters[0], side0);
            fx._sides[1] = fx.MakeSide(session.Sim.Fighters[1], side1);
            int foe = 1 - session.MySide;
            fx._sides[foe].Mon = monster;
            fx._sides[foe].Villain = villain && monster == null;
            fx._sides[foe].Boss = boss;
            if (fx._sides[foe].Villain && fx._sides[foe].View != null) fx._sides[foe].Thorns = fx._sides[foe].View.GetComponentInChildren<VillainSpikes>(true);
            return fx;
        }

        private Side MakeSide(DuelFighter f, HunterView view)
        {
            BattleKit kit = f.Kit;
            var s = new Side
            {
                View = view,
                Pal = ElementPalette.Of(kit.Element),
                Moves = new MoveFx(_g, kit.HasSpecies ? kit.Species : -1, kit.Element) { FloorY = _root.position.y },
            };
            s.Moves.Shake = a => Shake?.Invoke(a);
            if (view != null && kit.Element == BattleElement.Steel && kit.ElementGuard) s.Plates = ArmorPlates.Attach(view.Body, 0.5f);
            return s;
        }

        // bên là quái thì lấy chỗ đứng / hướng từ MonsterView
        private static Vector3 CenterOf(Side s) => s.View != null ? s.View.Center : s.Mon != null ? s.Mon.Center : Vector3.zero;
        private static Vector3 MouthOf(Side s) => s.View != null ? s.View.Mouth : CenterOf(s);
        private static Vector3 FeetOf(Side s) => s.View != null ? s.View.transform.position : s.Mon != null ? s.Mon.transform.position : Vector3.zero;
        private static Vector3 ForwardOf(Side s) => s.View != null ? s.View.Forward : s.Mon != null ? s.Mon.transform.forward : Vector3.forward;

        private DuelSimulation Sim => _session.Sim;

        private Vector3 W(float x, float y, float h = 0f) => _root.position + new Vector3(x, h, y);

        private Vector3 Ground(float x, float y) => W(x, y, 0.03f);

        // ================================================================== mỗi frame

        private void Update()
        {
            if (_g == null || _session == null) return;
            float dt = Time.deltaTime;
            _clock += dt;
            if (_session.Finished) _still += dt;
            foreach (Side s in _sides)
            {
                s.Moves.FloorY = _root.position.y;
                s.Moves.Tick(dt);
            }
            if (_arena != null)
            {
                ArenaTick(dt);
                Vector3 a = CenterOf(_sides[0]), b = CenterOf(_sides[1]);
                _g.Protect(Hidden[0] ? b : a, Hidden[1] ? a : b, _arena.GlowRoom);
            }
            DrawHazards(dt);
            DrawStrikes(dt);
            DrawShots(dt);
            DrawTraps();
            for (int i = 0; i < 2; i++)
            {
                DrawFighter(i, dt);
                DrawSkills(i, dt);
            }
            CombatTick(dt);
        }

        private static MoveStyle StyleOf(HuntSkillDef def) => def != null ? def.Style : MoveStyle.None;

        /// <summary>Vùng này là của Tuyệt chiêu (so theo loại đòn: bản đang bay đã nhân lực nét vẽ + liên chiêu nên không còn là cùng 1 đối tượng).</summary>
        private bool IsUltimate(DuelStrike s)
        {
            HuntSkillDef u = Sim.Fighters[s.Owner].UltimateDef;
            return s.Skill != null && u != null && s.Skill.Look == u.Look;
        }

        private MoveZone ZoneOf(DuelStrike s)
        {
            HuntZone z = s.Zone;
            Side caster = _sides[s.Owner];
            return new MoveZone
            {
                Ground = Ground(z.X, z.Y), Dir = new Vector3(z.DirX, 0f, z.DirY), Radius = z.Radius, Length = z.Length, Width = z.Width, HalfAngle = z.HalfAngle,
                Index = s.Index, Count = s.Skill != null ? s.Skill.Count : 1, Caster = CenterOf(caster), CasterFeet = FeetOf(caster), Mouth = MouthOf(caster),
                Big = Sim.Fighters[s.Owner].Kit.UltimateLevel >= 2 && IsUltimate(s),
            };
        }

        /// <summary>Chiêu chờ rơi: hình riêng theo Loài × Hệ (MoveFx); vùng của đối thủ thêm vòng đỏ cảnh báo.</summary>
        private void DrawStrikes(float dt)
        {
            foreach (DuelStrike s in Sim.Strikes)
            {
                if (!_strikes.TryGetValue(s.Id, out Tracked t))
                {
                    t = new Tracked { Delay0 = Mathf.Max(0.01f, s.Delay) };
                    _strikes[s.Id] = t;
                }
                _last[s.Id] = s;
                if (s.Done || _still > 0.2f) continue;
                float q = 1f - Mathf.Clamp01(s.Delay / t.Delay0);
                if (s.Kind == DuelStrikeKind.Hazard)   // luật bãi (sét / dung nham): vòng báo màu luật bãi + viền đỏ
                {
                    HazardWarn(s, q);
                    continue;
                }
                if (s.Kind == DuelStrikeKind.Monster)   // đòn quái đang lấy đà: vùng đỏ (quái tự ra đòn, hình đòn theo sự kiện)
                {
                    if (!s.Cancelled) MonsterWarn(s.Zone, q);
                    continue;
                }
                Side side = _sides[s.Owner];
                MoveStyle st = StyleOf(s.Skill);
                if (s.Owner != _me) Warning(s.Zone, q);
                if (st != MoveStyle.None && side.Moves.Pending(st, ZoneOf(s), q, dt)) continue;
                Zone(s.Zone, side.Pal, q);
            }
            _gone.Clear();
            foreach (KeyValuePair<int, Tracked> kv in _strikes)
            {
                bool still = false;
                foreach (DuelStrike s in Sim.Strikes)
                    if (s.Id == kv.Key && !s.Done) still = true;
                if (!still) _gone.Add(kv.Key);
            }
            foreach (int id in _gone)
            {
                _strikes.Remove(id);
                if (!_last.TryGetValue(id, out DuelStrike s)) continue;
                _last.Remove(id);
                if (s.Kind != DuelStrikeKind.Skill || s.Owner < 0) continue;   // quái / luật bãi: hình nổ theo sự kiện Slam / Hazard
                if (_arena != null) ArenaBlast(s);
                Side side = _sides[s.Owner];
                MoveStyle st = StyleOf(s.Skill);
                if (st != MoveStyle.None && side.Moves.Resolve(st, ZoneOf(s))) continue;
                HuntZone z = s.Zone;
                side.Moves.Explode(Ground(z.X, z.Y) + Vector3.up * 0.2f, side.Pal, Mathf.Max(0.8f, z.Radius * 0.7f), true);
            }
        }

        /// <summary>Vùng chiêu màu hệ: nền mờ + phần đậm lớn dần tới lúc rơi.</summary>
        private void Zone(HuntZone z, ElementPalette pal, float q)
        {
            Vector3 c = Ground(z.X, z.Y);
            if (z.Shape == ZoneShape.Line)
            {
                Vector3 dir = new Vector3(z.DirX, 0f, z.DirY);
                Line(c, dir, z.Length, z.Width, GlowFx.Hdr(pal.Main, 0.35f), 0.3f);
                Line(c, dir, Mathf.Max(0.05f, z.Length * q), z.Width * 0.8f, GlowFx.Hdr(pal.Main, 0.7f), 0.35f);
                return;
            }
            float r = z.Shape == ZoneShape.Circle ? z.Radius : Mathf.Max(1f, z.Radius * 0.6f);
            _g.Draw(new Glow { Pos = c, Size = r * 2f / 0.74f, Color = GlowFx.Hdr(pal.Main, 0.7f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.35f });
            _g.Draw(new Glow { Pos = c, Size = r * 2f * Mathf.Max(0.1f, q), Color = GlowFx.Hdr(pal.Main, 0.5f), Facing = GlowFacing.Ground, Opacity = 0.18f + 0.2f * q });
        }

        /// <summary>Chiêu của đối thủ sắp rơi vào chỗ mình đứng: vòng đỏ nhấp nháy (chạy ra là né được).</summary>
        private void Warning(HuntZone z, float q)
        {
            float pulse = 0.8f + 0.2f * Mathf.Sin(_clock * 20f);
            Vector3 c = Ground(z.X, z.Y);
            if (z.Shape == ZoneShape.Line)
            {
                Line(c, new Vector3(z.DirX, 0f, z.DirY), z.Length, z.Width * 1.1f, GlowFx.Hdr(Danger, 0.5f * pulse), 0.25f);
                return;
            }
            float r = z.Shape == ZoneShape.Circle ? z.Radius : Mathf.Max(1f, z.Radius * 0.6f);
            _g.Draw(new Glow { Pos = c, Size = r * 2.08f / 0.74f, Color = GlowFx.Hdr(Danger, 0.8f * pulse), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.25f + 0.35f * q });
        }

        private void Line(Vector3 from, Vector3 dir, float length, float width, Color c, float opacity)
        {
            if (length <= 0.01f || width <= 0.01f) return;
            float ang = Mathf.Atan2(dir.z, dir.x) * Mathf.Rad2Deg;
            _g.Draw(new Glow
            {
                Pos = from + dir * (length * 0.5f), Size = width, Stretch = length / width, Angle = ang, Color = c, Opacity = opacity,
                Shape = GlowShape.Streak, Facing = GlowFacing.Ground,
            });
        }

        private void DrawShots(float dt)
        {
            foreach (DuelShot p in Sim.Shots)
            {
                if (!p.Alive || _still > 0.5f) continue;
                Side s = _sides[p.Owner];
                Vector3 at = W(p.X + p.VX * _still, p.Y + p.VY * _still, 0.55f);
                Vector3 v = new Vector3(p.VX, 0f, p.VY);
                MoveStyle st = StyleOf(p.Skill);
                if (st != MoveStyle.None && s.Moves.Shot(st, at, v, dt)) continue;
                s.Moves.Orb(at, 0.14f, s.Pal, 0.15f);
                for (int n = MoveFx.Rate(ref s.Acc, 60f, dt); n > 0; n--)
                    _g.Emit(new Glow { Pos = at + MoveFx.Jitter(0.06f), Vel = -v * 0.15f, Color = s.Pal.Main, EndColor = GlowFx.Hdr(s.Pal.Edge, 0.4f), Size = 0.25f, EndSize = 0.05f, Life = 0.3f, Opacity = s.Pal.Body });
            }
        }

        /// <summary>Quanh mỗi bé: khiên hệ đang bật, giáp thép, khiên nước, vệt áp sát, vầng Nộ đầy, ẩn mình.</summary>
        private void DrawFighter(int i, float dt)
        {
            DuelFighter f = Sim.Fighters[i];
            Side s = _sides[i];
            Hunter h = f.Body;
            if (!f.Alive || Hidden[i]) return;
            if (f.IsMonster)
            {
                DrawMonster(f, s, dt);
                return;
            }
            Vector3 c = CenterOf(s), feet = _still > 0f ? FeetOf(s) + Vector3.up * 0.03f : Ground(h.X, h.Y);   // cảnh kết: hình có thể đã đi khỏi chỗ đứng cũ
            bool hidden = _still <= 0f && (h.Invisible || (i != _me && Sim.FogHides(_me)));
            if (s.Villain && !hidden)
            {
                VillainLook.Draw(_g, s.View, s.Boss, _clock, dt, ref s.SmokeAcc);
                Thorns(s, f, dt);
            }
            if (f.Boss != DuelBossKind.None && f.RoarLeft > 0f && _still <= 0f)   // boss gầm sang giai đoạn 2: sóng đỏ
                _g.Draw(new Glow { Pos = feet, Size = 3f * (1f - f.RoarLeft / Sim.Config.BossRoarSeconds) + 0.5f, Color = new Color(2.6f, 0.3f, 0.3f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.4f });
            if (f.Enraged && Random.value < dt * 10f) _g.Emit(new Glow { Pos = c + MoveFx.Jitter(0.3f), Vel = Vector3.up * 1.2f, Color = new Color(2.6f, 0.4f, 0.25f), Size = 0.12f, EndSize = 0f, Life = 0.5f });
            float guard = h.BuffLeft - _still;
            bool buff = h.Buff != null && guard > 0f;
            if (buff) s.Moves.DrawGuard(c, feet, Mathf.Clamp01(guard / 0.3f), h.Buff.AuraRadius, dt);
            if (h.Shield > 0f && !buff && _still <= 0f)
                _g.Draw(new Glow { Pos = c, Size = 1.4f, Color = GlowFx.Hdr(ElementPalette.Water.Main, 0.7f), Shape = GlowShape.Ring, Opacity = 0.3f });
            if (s.Plates != null) s.Plates.SetTarget(h.ArmorLeft - _still > 0f || (buff && f.Kit.Element == BattleElement.Steel) ? 1f : 0f);
            if (h.Action == HunterAction.Lunge && _still <= 0f) s.Moves.DashTrail((int)f.Melee.Dash, c, feet, ForwardOf(s), dt);
            if (f.UltimateDef != null && Sim.RageFull(i))
            {
                ElementPalette rp = f.Kit.Element == BattleElement.None ? ElementPalette.Rage : s.Pal;
                _g.Draw(new Glow { Pos = feet, Size = 1.8f * (1f + 0.06f * Mathf.Sin(_clock * 7f)), Color = GlowFx.Hdr(rp.Main, 0.8f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Angle = -_clock * 30f, Opacity = 0.25f });
            }
            if (h.Invisible && _still <= 0f && Random.value < dt * 12f) s.Moves.Smoke(c, ElementPalette.Shadow, 1, 0.6f);
            if (f.Stunned && _still <= 0f && Random.value < dt * 6f) _g.Twinkle(c + Vector3.up * 0.5f + MoveFx.Jitter(0.2f), Gold, 0.4f, 0.3f);
        }

        // ================================================================== sự kiện

        public void OnEvent(DuelEvent e)
        {
            CombatEvent(e);   // vệt vuốt, nhát kết, liên chiêu (DuelFxCombat.cs)
            if (_arena != null) ArenaEvent(e);   // Leo tháp: lớp hiệu ứng thêm (DuelFxArena.cs)
            if (e.Side < 0)   // luật bãi (cả 2 bên)
            {
                HazardEvent(e);
                return;
            }
            int side = e.Side == 1 ? 1 : 0;
            Side s = _sides[side];
            DuelFighter f = Sim.Fighters[side];
            if (e.Kind == HuntEventKind.Kill && e.Target >= 0 && _sides[e.Target == 1 ? 1 : 0].Thorns != null) _sides[e.Target == 1 ? 1 : 0].Thorns.Gone = true;   // bóng tối rời bé: gai rụng
            if (BossEvent(e, s, f)) return;
            if (f.IsMonster && MonsterEvent(e, s, f)) return;
            SkillEvent(e, s, f);   // chiêu thêm (DuelFxSkills.cs)
            switch (e.Kind)
            {
                case HuntEventKind.Hit:
                    HitFx(s, f, W(e.X, e.Y, 0.55f), (HuntLook)e.Value, e.Crit);
                    break;
                case HuntEventKind.Strike:   // đạn nổ (không có vùng chờ)
                {
                    Vector3 c = W(e.X, e.Y, 0.5f);
                    MoveStyle st = StyleOf(f.SkillDef != null && f.SkillDef.Look == (HuntLook)e.Value ? f.SkillDef : f.UltimateDef);
                    if (st == MoveStyle.None || !s.Moves.ShotBurst(st, c, e.Amount)) s.Moves.Explode(c, s.Pal, Mathf.Max(0.7f, e.Amount * 0.7f), true);
                    break;
                }
                case HuntEventKind.Lunge:
                    s.Moves.DashStart(e.Value, Ground(e.X, e.Y), Ground(f.Body.X, f.Body.Y), ForwardOf(s));
                    break;
                case HuntEventKind.Shot:
                    _g.Flash(MouthOf(s), GlowFx.Hdr(s.Pal.Core, 0.6f), 0.3f, 0.08f);
                    break;
                case HuntEventKind.Skill:
                case HuntEventKind.Ultimate:
                {
                    bool ult = e.Kind == HuntEventKind.Ultimate;
                    _g.Flash(CenterOf(s), GlowFx.Hdr(s.Pal.Core, 0.7f), ult ? 1.6f : 0.8f, 0.15f);
                    _g.Ring(CenterOf(s), s.Pal.Main, 0.3f, ult ? 2.4f : 1.4f, 0.3f);
                    CastCircle(s, f, ult);
                    HuntSkillDef def = ult ? f.UltimateDef : DuelMoves.IsExtra(DuelMoves.ActionOf(f.LastMove)) ? null : f.SkillDef;
                    MoveStyle st = StyleOf(def);
                    if (st != MoveStyle.None) s.Moves.Cast(st, CenterOf(s), FeetOf(s), ForwardOf(s), ult && f.Kit.UltimateLevel >= 2);
                    if (ult) Shake?.Invoke(0.08f);
                    break;
                }
                case HuntEventKind.Defend:
                    s.Moves.GuardBurst(CenterOf(s));
                    s.Plates?.Pop();
                    break;
                case HuntEventKind.Shielded:
                    if (e.Value == -1) _g.Twinkle(W(e.X, e.Y, 0.55f), ElementPalette.Light.Core, 0.8f, 0.3f);   // chặn đạn
                    if (f.Body.Buff != null && f.Body.BuffLeft > 0f) s.Moves.GuardImpact(CenterOf(s));
                    else if (e.Value != -1) _g.Ring(CenterOf(s), s.Pal.Main, 0.8f, 1.6f, 0.22f);
                    break;
                case HuntEventKind.PetHurt:
                    _g.Flash(CenterOf(s), new Color(2.4f, 0.3f, 0.2f), e.Value == 1 ? 1.1f : 0.6f, 0.12f);
                    if (e.Value == 1) _g.Burst(CenterOf(s), new Color(2.6f, 0.5f, 0.3f), 10, 3.5f, 0.05f, 0.3f, new Color(1f, 0.2f, 0.1f), 6f, 1.5f, true);
                    break;
                case HuntEventKind.PerfectDodge:   // G60: vòng xanh lạnh lan rộng + bụi sáng (thời gian như chậm lại)
                    _g.Ring(FeetOf(s), new Color(1.2f, 2.4f, 3f), 0.6f, 3.2f, 0.5f, true);
                    _g.Burst(CenterOf(s), new Color(1.6f, 2.6f, 3f), 14, 3.5f, 0.05f, 0.4f, null, 0f, 2f, true);
                    break;
                case HuntEventKind.Roll:
                    _g.Burst(FeetOf(s), new Color(1.6f, 1.6f, 1.7f), 5, 1.5f, 0.06f, 0.3f, null, 0f, 1f, true);
                    break;
                case HuntEventKind.Dodged:
                    _g.Ring(CenterOf(s), new Color(2.2f, 2.4f, 2.6f), 0.6f, 1.5f, 0.25f);
                    _g.Burst(CenterOf(s), new Color(2.4f, 2.6f, 2.8f), 6, 2.5f, 0.04f, 0.25f, null, 0f, 3f, true);
                    break;
                case HuntEventKind.Healed:
                    for (int i = 0; i < 12; i++)
                        _g.Emit(new Glow
                        {
                            Pos = FeetOf(s) + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0f, 0.3f), Random.Range(-0.4f, 0.4f)),
                            Vel = Vector3.up * Random.Range(1f, 2.2f), Color = ElementPalette.Heal.Main, EndColor = ElementPalette.Heal.Core, Size = 0.1f, EndSize = 0f, Life = 0.7f, FadeIn = 0.15f,
                        });
                    break;
                case HuntEventKind.Burn:
                    _g.Flash(CenterOf(s), GlowFx.Hdr(ElementPalette.Fire.Main, 0.6f), 0.5f, 0.1f);
                    break;
                case HuntEventKind.Stunned:
                    _g.Twinkle(CenterOf(s) + Vector3.up * 0.4f, Gold, 0.9f, 0.35f);
                    break;
                case HuntEventKind.RageFull:
                    _g.Burst(CenterOf(s), ElementPalette.Rage.Main, 14, 2f, 0.12f, 0.5f, ElementPalette.Rage.Edge, -1f, 2f);
                    break;
                case HuntEventKind.Pounce:
                    _g.Burst(FeetOf(s) + Vector3.up * 0.1f, new Color(0.8f, 0.65f, 0.45f), 8, 2f, 0.25f, 0.4f, null, -0.3f, 3f, opacity: 0.5f);
                    break;
                case HuntEventKind.Kill:
                {
                    if (e.Target < 0) break;   // quái con bị hạ
                    int loser = e.Target == 1 ? 1 : 0;
                    Vector3 at = CenterOf(_sides[loser]);
                    _g.Burst(at, new Color(1.6f, 1.6f, 1.5f), 14, 2.5f, 0.25f, 0.6f, new Color(0.6f, 0.6f, 0.6f), -0.5f, 3f, opacity: 0.4f);
                    _g.Twinkle(at + Vector3.up * 0.3f, Gold, 1f, 0.5f);
                    Shake?.Invoke(0.15f);
                    break;
                }
            }
        }

        /// <summary>Đòn trúng: đòn thường theo loài (cào có vệt móng màu hệ), chiêu theo bộ hiệu ứng Loài × Hệ, còn lại tia lửa màu hệ.</summary>
        private void HitFx(Side s, DuelFighter f, Vector3 at, HuntLook look, bool crit)
        {
            HuntSkillDef def = f.SkillDef != null && f.SkillDef.Look == look ? f.SkillDef : f.UltimateDef != null && f.UltimateDef.Look == look ? f.UltimateDef : null;
            MoveStyle st = StyleOf(def);
            if (st != MoveStyle.None && s.Moves.Hit(st, at, crit)) return;
            if (look == f.Melee.Look && look == HuntLook.Swipe)
            {
                s.Moves.ElementClaw(at, s.View == null || !s.View.PawLeft, crit);
                if (crit) _g.Twinkle(at + Vector3.up * 0.15f, Gold, 0.9f, 0.3f);
                return;
            }
            Color tint = crit ? Gold : s.Pal.Core;
            _g.Burst(at, tint, crit ? 12 : 7, 3.5f, 0.05f, 0.3f, s.Pal.Main, 4f, 1.5f, true);
            if (crit) _g.Twinkle(at + Vector3.up * 0.15f, Gold, 0.9f, 0.3f);
        }

        /// <summary>Vòng phép dưới chân lúc tung chiêu hệ / Tuyệt chiêu (như Săn quái).</summary>
        private void CastCircle(Side s, DuelFighter f, bool ultimate)
        {
            ElementPalette pal = f.Kit.Element == BattleElement.None ? ElementPalette.Plain : s.Pal;
            Vector3 feet = FeetOf(s) + Vector3.up * 0.03f;
            float r = ultimate ? 3.2f : 2.1f, life = ultimate ? 0.9f : 0.6f;
            _g.Emit(new Glow { Pos = feet, Size = r * 0.7f, EndSize = r, Life = life, FadeIn = 0.15f, Color = GlowFx.Hdr(pal.Main, 1f), EndColor = GlowFx.Hdr(pal.Core, 0.6f), Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Spin = 140f, Opacity = 0.25f });
        }

        /// <summary>Tiếng tung chiêu theo hệ (giống Săn quái).</summary>
        public static void PlayCast(HuntLook look)
        {
            SoundId id;
            switch (look)
            {
                case HuntLook.Fireball:
                case HuntLook.FireBreath:
                case HuntLook.Meteor:
                    id = SoundId.FireRoar;
                    break;
                case HuntLook.Bubble:
                case HuntLook.WaterJet:
                case HuntLook.Tsunami:
                    id = SoundId.WaterHit;
                    break;
                case HuntLook.Ray:
                case HuntLook.Pillar:
                case HuntLook.Judgement:
                    id = SoundId.LightHit;
                    break;
                case HuntLook.Claw:
                case HuntLook.Clones:
                case HuntLook.BlackHole:
                    id = SoundId.DarkWhoosh;
                    break;
                default:
                    id = SoundId.WhooshHeavy;
                    break;
            }
            Sfx.PlayVaried(id, 0.5f, 0.06f);
        }
    }
}
