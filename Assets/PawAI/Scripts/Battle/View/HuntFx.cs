using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Hiệu ứng màn Săn quái kiểu mới (Phase 11.4), vẽ bằng GlowFx theo trạng thái HuntSimulation (C# thuần) + sự kiện:
    ///  * vùng đỏ báo đòn của quái nằm trên đất (vòng / vệt), đậm dần tới lúc quái ra đòn;
    ///  * vùng báo trước chiêu của bé theo hệ (thiên thạch rơi từ trời, cột sáng giáng xuống, búa thép bổ xuống, hố đen hút...);
    ///  * đạn hệ của bé + đạn của quái, nổ / tóe nước / tóe lửa kim loại khi chạm;
    ///  * thế thủ hệ quanh bé (vòng lửa, màn nước, lá chắn sáng, giáp thép trên thân, khói ẩn mình), vầng Nộ;
    ///  * trạng thái trên quái: đang cháy, bị chậm, bị choáng, bị hố đen hút.
    /// Phase 24 (HuntFxMoves.cs): đòn cận chiến + Vồ theo LOÀI (cào, mổ, húc, quét đuôi, giậm, lao móng, quạt cánh, siết) nhuộm màu HỆ,
    /// độc / chảy máu theo loài, nhiều vòng đỏ cùng lúc (mưa đòn), trùm nhảy đè, quả sáng, tổ chim, dấu quái hở / quái phá tổ.
    /// Chỉ là hình: không đổi luật.
    /// </summary>
    public sealed partial class HuntFx : MonoBehaviour
    {
        private static readonly Color Danger = new Color(2.2f, 0.22f, 0.12f);
        private static readonly Color DangerEdge = new Color(2.8f, 0.6f, 0.3f);
        private static readonly Color ParryGold = new Color(2.8f, 2.1f, 0.5f);
        private static readonly Color Gold = new Color(3f, 2.3f, 0.7f);
        private static readonly Color SteelPlate = new Color(0.72f, 0.78f, 0.86f);

        private GlowFx _g;
        private HuntSession _session;
        private Transform _root;
        private HunterView _hunter;
        private Func<int, MonsterView> _view;
        private BattleElement _el;
        private ElementPalette _pal;
        private ArmorPlates _plates;
        private MoveFx _moves;
        private readonly Dictionary<HuntStrike, Tracked> _strikes = new Dictionary<HuntStrike, Tracked>();
        private readonly List<HuntStrike> _gone = new List<HuntStrike>();
        private readonly List<Prop> _props = new List<Prop>();
        private float _clock, _acc1, _acc2, _acc3, _acc4, _acc5, _acc6;

        /// <summary>Chiêu / đòn mạnh: màn săn rung camera bấy nhiêu.</summary>
        public Action<float> Shake;

        /// <summary>Đang quay cận mặt (G72): hiệu ứng trên bãi đứng yên cùng trận.</summary>
        public bool Paused;

        private sealed class Tracked
        {
            public float Delay0;
            public Prop Prop;
        }

        public static HuntFx Create(Transform root, GlowFx glow, HuntSession session, HunterView hunter, Func<int, MonsterView> view)
        {
            var go = new GameObject("HuntFx");
            go.transform.SetParent(root, false);
            var fx = go.AddComponent<HuntFx>();
            fx._g = glow;
            fx._session = session;
            fx._root = root;
            fx._hunter = hunter;
            fx._view = view;
            fx._el = session.Sim.Kit.Element;
            fx._pal = ElementPalette.Of(fx._el);
            if (fx._el == BattleElement.Steel && session.Sim.Kit.ElementGuard) fx._plates = ArmorPlates.Attach(hunter.Body, 0.5f);
            BattleKit kit = session.Sim.Kit;
            fx._moves = new MoveFx(glow, kit.HasSpecies ? kit.Species : -1, fx._el) { FloorY = root.position.y };
            fx._moves.Shake = s => fx.Shake?.Invoke(s);
            return fx;
        }

        private HuntSimulation Sim => _session.Sim;

        /// <summary>Tọa độ bãi (m) → thế giới; h = cao bao nhiêu so với mặt đất.</summary>
        private Vector3 W(float x, float y, float h = 0f) => _root.position + new Vector3(x, h, y);

        private Vector3 Ground(float x, float y) => W(x, y, 0.03f);

        // ================================================================== mỗi frame

        private void Update()
        {
            if (_g == null || _session == null || Paused) return;
            float dt = Time.deltaTime;
            _clock += dt;
            _moves.FloorY = _root.position.y;
            _moves.Tick(dt);
            DrawTelegraphs();
            DrawStrikes(dt);
            DrawShots(dt);
            DrawMonsterStatus(dt);
            DrawHunter(dt);
            DrawWave(dt);
            DrawPhase24(dt);
            DrawPath(dt);
            for (int i = _props.Count - 1; i >= 0; i--)
                if (!_props[i].Tick(dt))
                {
                    _props[i].Dispose();
                    _props.RemoveAt(i);
                }
        }

        private void OnDestroy()
        {
            foreach (Prop p in _props) p.Dispose();
            _props.Clear();
            if (_nest != null) Destroy(_nest);
        }

        /// <summary>Vùng đỏ dưới đất: nền mờ + phần đậm lớn dần theo lúc lấy đà (đầy = quái ra đòn) + viền.</summary>
        private void DrawTelegraphs()
        {
            foreach (HuntMonster m in Sim.Monsters)
            {
                if (!m.IsAlive || !m.HasTelegraph) continue;
                float p = m.Phase == MonsterPhase.Windup ? 1f - Mathf.Clamp01(m.WindupLeft01) : 1f;
                HuntZone z = m.Telegraph;
                float pulse = 0.85f + 0.15f * Mathf.Sin(_clock * 18f);
                bool parry = Sim.Parryable(m);   // G60: lóe vàng = chạm lúc này là đỡ được
                Color Danger = parry ? ParryGold : HuntFx.Danger, DangerEdge = parry ? ParryGold : HuntFx.DangerEdge;
                if (parry) pulse = 1.2f + 0.3f * Mathf.Sin(_clock * 40f);
                foreach (HuntZone extra in m.ExtraZones) DangerCircle(extra, p, pulse, parry);   // mưa đòn: nhiều vòng cùng lúc
                if (z.Shape == ZoneShape.Circle) DangerCircle(z, p, pulse, parry);
                else
                {
                    Vector3 dir = new Vector3(z.DirX, 0f, z.DirY);
                    Vector3 o = Ground(z.X, z.Y);
                    GroundLine(o, dir, z.Length, z.Width, GlowFx.Hdr(Danger, 0.35f), 0.35f);
                    GroundLine(o, dir, Mathf.Max(0.05f, z.Length * p), z.Width * 0.85f, GlowFx.Hdr(Danger, 0.6f * pulse), 0.4f);
                    GroundLine(o + dir * z.Length, dir, 0.25f, z.Width * 1.2f, GlowFx.Hdr(DangerEdge, 0.7f), 0.2f);   // vạch cuối vệt
                }
            }
        }

        /// <summary>Vệt nằm trên đất từ `from` theo hướng `dir` (mặt đất, đơn vị) dài `length`, rộng `width`.</summary>
        private void GroundLine(Vector3 from, Vector3 dir, float length, float width, Color c, float opacity)
        {
            if (length <= 0.01f || width <= 0.01f) return;
            float ang = Mathf.Atan2(dir.z, dir.x) * Mathf.Rad2Deg;
            _g.Draw(new Glow
            {
                Pos = from + dir * (length * 0.5f), Size = width, Stretch = length / width, Angle = ang, Color = c, Opacity = opacity,
                Shape = GlowShape.Streak, Facing = GlowFacing.Ground,
            });
        }

        /// <summary>Chiêu của bé đang chờ rơi: vùng báo trước theo hệ + hình rơi / tụ; vừa nổ xong thì chạy hiệu ứng nổ.</summary>
        private void DrawStrikes(float dt)
        {
            IReadOnlyList<HuntStrike> live = Sim.Strikes;
            foreach (HuntStrike s in live)
            {
                if (!_strikes.TryGetValue(s, out Tracked t))
                {
                    t = new Tracked { Delay0 = Mathf.Max(0.01f, s.Delay) };
                    _strikes[s] = t;
                    t.Prop = MakeProp(s);
                    if (t.Prop != null) _props.Add(t.Prop);
                }
                if (s.Done) continue;
                float q = 1f - Mathf.Clamp01(s.Delay / t.Delay0);
                Pending(s, q, t, dt);
            }
            _gone.Clear();
            foreach (KeyValuePair<HuntStrike, Tracked> kv in _strikes)
            {
                bool still = false;
                foreach (HuntStrike s in live)
                    if (ReferenceEquals(s, kv.Key) && !s.Done) still = true;
                if (!still) _gone.Add(kv.Key);
            }
            foreach (HuntStrike s in _gone)
            {
                Tracked t = _strikes[s];
                _strikes.Remove(s);
                Resolve(s, t);
            }
        }

        private static MoveStyle StyleOf(HuntStrike s) => s.Skill != null ? s.Skill.Style : MoveStyle.None;

        /// <summary>Phase 25: vùng của 1 nhịp chiêu → toạ độ thế giới cho bộ hiệu ứng chung.</summary>
        private MoveZone ZoneOf(HuntStrike s)
        {
            HuntZone z = s.Zone;
            return new MoveZone
            {
                Ground = Ground(z.X, z.Y), Dir = new Vector3(z.DirX, 0f, z.DirY), Radius = z.Radius, Length = z.Length, Width = z.Width, HalfAngle = z.HalfAngle,
                Index = s.Index, Count = s.Skill != null ? s.Skill.Count : 1, Caster = _hunter.Center, CasterFeet = _hunter.transform.position, Mouth = _hunter.Mouth,
                Big = Sim.Kit.UltimateLevel >= 2,
            };
        }

        /// <summary>Kiểu vẽ của đạn bé đang bay (đạn của chiêu hệ nút V) — đạn tự bắn thường không có kiểu.</summary>
        private MoveStyle ShotStyle(HuntLook look) => Sim.SkillDef != null && Sim.SkillDef.Look == look ? Sim.SkillDef.Style : MoveStyle.None;

        private Prop MakeProp(HuntStrike s)
        {
            MoveStyle st = StyleOf(s);
            if (st == MoveStyle.CatSteelPounce || st == MoveStyle.CatShadowMoonless) return null;   // móng thép / nhật thực vẽ bằng hiệu ứng, không dùng búa / hố đen
            switch (s.Look)
            {
                case HuntLook.Hammer: return new HammerProp(this, Ground(s.Zone.X, s.Zone.Y));
                case HuntLook.BlackHole: return new HoleProp(this, W(s.Zone.X, s.Zone.Y, 1.1f), s.Zone.Radius);
                default: return null;
            }
        }

        private void Pending(HuntStrike s, float q, Tracked t, float dt)
        {
            MoveStyle st = StyleOf(s);
            if (st != MoveStyle.None && _moves.Pending(st, ZoneOf(s), q, dt)) return;
            HuntZone z = s.Zone;
            Vector3 c = Ground(z.X, z.Y);
            ElementPalette pal = _pal;
            switch (s.Look)
            {
                case HuntLook.Meteor:   // thiên thạch rơi chéo từ trời xuống vùng báo trước
                {
                    ZoneRing(c, z.Radius, pal, q);
                    Vector3 sky = c + new Vector3(-2.5f, 7f, 2.5f);
                    Vector3 at = Vector3.Lerp(sky, c + Vector3.up * 0.3f, Mathf.Pow(q, 1.4f));
                    Vector3 tail = Vector3.Lerp(sky, c, Mathf.Pow(Mathf.Max(0f, q - 0.25f), 1.4f));
                    _g.Draw(new Glow { Pos = (tail + at) * 0.5f, Axis = at - tail, Size = 0.5f, Color = pal.Main, Shape = GlowShape.Streak, Facing = GlowFacing.Axis, Opacity = pal.Body * 0.8f });
                    Orb(at, 0.32f, pal, 0.12f);
                    for (int n = Rate(ref _acc1, 70f, dt); n > 0; n--)
                        _g.Emit(new Glow { Pos = at + Jitter(0.15f), Vel = (sky - c).normalized * 2f + Jitter(0.5f), Color = pal.Main, EndColor = GlowFx.Hdr(pal.Edge, 0.4f), Size = 0.4f, Life = 0.35f, Opacity = pal.Body });
                    break;
                }
                case HuntLook.Pillar:
                case HuntLook.Judgement:   // vòng vàng dưới chân quái, cuối cùng cột sáng giáng xuống
                {
                    ZoneRing(c, z.Radius, pal, q);
                    if (q > 0.65f)
                    {
                        float w = z.Radius * 1.3f * ((q - 0.65f) / 0.35f);
                        Vector3 top = c + Vector3.up * 6f;
                        _g.Draw(new Glow { Pos = (top + c) * 0.5f, Axis = c - top, Size = w, Color = GlowFx.Hdr(pal.Main, 0.8f), Shape = GlowShape.Streak, Facing = GlowFacing.Axis, Opacity = 0.3f });
                        _g.Draw(new Glow { Pos = (top + c) * 0.5f, Axis = c - top, Size = w * 0.35f, Color = pal.Core, Shape = GlowShape.Streak, Facing = GlowFacing.Axis });
                    }
                    break;
                }
                case HuntLook.Clones:   // khói tím tụ lại thành bóng sắp chém
                    _g.Draw(new Glow { Pos = W(z.X - 0.5f, z.Y, 0.55f), Size = 0.6f * q, Color = GlowFx.Hdr(pal.Main, 0.6f), Opacity = pal.Body * 0.7f });
                    break;
                case HuntLook.Ray:
                case HuntLook.WaterJet:   // tụ ở miệng + vệt mờ chỉ hướng
                {
                    Vector3 dir = new Vector3(z.DirX, 0f, z.DirY);
                    GroundLine(Ground(z.X, z.Y), dir, z.Length * q, z.Width, GlowFx.Hdr(pal.Main, 0.35f), 0.2f);
                    Orb(_hunter.Mouth, 0.05f + 0.1f * q, pal, 0.15f);
                    break;
                }
                case HuntLook.FireBreath:   // dòng lửa phun theo hình quạt
                {
                    if (s.Index != 0 && FirstPending(HuntLook.FireBreath) != s) break;
                    Vector3 from = _hunter.Mouth, dir = new Vector3(z.DirX, 0f, z.DirY);
                    Orb(from, 0.1f, pal, 0.25f);
                    for (int n = Rate(ref _acc2, 120f, dt); n > 0; n--)
                    {
                        float a = Random.Range(-z.HalfAngle, z.HalfAngle);
                        Vector3 d = Quaternion.AngleAxis(-a * Mathf.Rad2Deg, Vector3.up) * dir;
                        _g.Emit(new Glow
                        {
                            Pos = from, Vel = (d + Vector3.up * Random.Range(-0.05f, 0.1f)) * Random.Range(5f, 6.5f), Color = pal.Main, EndColor = GlowFx.Hdr(pal.Edge, 0.35f),
                            Size = 0.12f, EndSize = Random.Range(0.5f, 0.75f), Life = z.Radius / 5.8f, Gravity = -0.8f, Drag = 0.3f, Opacity = pal.Body,
                        });
                    }
                    break;
                }
                case HuntLook.Tsunami:   // nước dâng thành vòng sóng loang dần ra
                {
                    float r = z.Radius * q;
                    _g.Draw(new Glow { Pos = c, Size = r * 2f / 0.74f, Color = pal.Main, Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.45f });
                    for (int n = Rate(ref _acc3, 90f, dt); n > 0; n--)
                    {
                        float a = Random.Range(0f, Mathf.PI * 2f);
                        _g.Emit(new Glow
                        {
                            Pos = c + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), Vel = new Vector3(Mathf.Cos(a), Random.Range(2f, 3.5f), Mathf.Sin(a)),
                            Color = pal.Core, EndColor = pal.Main, Size = 0.25f, EndSize = 0.08f, Life = 0.45f, Gravity = 7f, Opacity = 0.35f,
                        });
                    }
                    break;
                }
                case HuntLook.Fortress:   // vòng thép loang ra quanh bé
                    _g.Draw(new Glow { Pos = c, Size = z.Radius * 2f * q / 0.74f, Color = pal.Main, Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.3f });
                    if (Random.value < 0.5f) _g.Twinkle(c + new Vector3(Random.Range(-z.Radius, z.Radius), 0.2f, Random.Range(-z.Radius, z.Radius)) * q, pal.Core, 0.3f, 0.25f);
                    break;
                case HuntLook.Hammer:
                    ZoneRing(c, z.Radius, ElementPalette.Steel, q);
                    if (_strikes.TryGetValue(s, out Tracked tr) && tr.Prop is HammerProp hp) hp.Progress = q;
                    break;
                case HuntLook.BlackHole:
                    if (_strikes.TryGetValue(s, out Tracked th) && th.Prop is HoleProp hole) hole.Progress = q;
                    break;
                default:
                    ZoneRing(c, z.Shape == ZoneShape.Circle ? z.Radius : 1f, pal, q);
                    break;
            }
        }

        private HuntStrike FirstPending(HuntLook look)
        {
            foreach (HuntStrike s in Sim.Strikes)
                if (!s.Done && s.Look == look) return s;
            return null;
        }

        /// <summary>Vùng báo trước của chiêu bé (màu hệ): viền + nền mờ đậm dần.</summary>
        private void ZoneRing(Vector3 c, float r, ElementPalette pal, float q)
        {
            _g.Draw(new Glow { Pos = c, Size = r * 2f / 0.74f, Color = GlowFx.Hdr(pal.Main, 0.8f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.2f, Angle = _clock * 60f });
            _g.Draw(new Glow { Pos = c, Size = r * 2f * Mathf.Max(0.1f, q), Color = GlowFx.Hdr(pal.Main, 0.3f), Shape = GlowShape.Dot, Facing = GlowFacing.Ground, Opacity = 0.2f });
        }

        /// <summary>Chiêu của bé vừa rơi xuống / nổ: hiệu ứng theo hệ + tiếng + rung.</summary>
        private void Resolve(HuntStrike s, Tracked t)
        {
            HuntZone z = s.Zone;
            Vector3 c = Ground(z.X, z.Y);
            ElementPalette pal = _pal;
            MoveStyle st = StyleOf(s);
            if (st != MoveStyle.None && _moves.Resolve(st, ZoneOf(s)))
            {
                if (s.Look == HuntLook.Fortress) SteelSpikes(c, z.Radius, Sim.Kit.UltimateLevel >= 2 ? 16 : 10);
                SoundId? ss = StrikeSound(s.Look);
                if (ss.HasValue && (s.Index == 0 || st == MoveStyle.CatFirePounce)) Sfx.PlayVaried(ss.Value, 0.5f, 0.08f);
                return;
            }
            switch (s.Look)
            {
                case HuntLook.Meteor:
                    Explode(c + Vector3.up * 0.3f, pal, 1.3f, true);
                    Shake?.Invoke(0.08f);
                    break;
                case HuntLook.Pillar:
                case HuntLook.Judgement:
                {
                    Vector3 top = c + Vector3.up * 6f;
                    _g.Beam(top, c, GlowFx.Hdr(pal.Main, 0.9f), z.Radius * 1.6f, 0.35f);
                    _g.Beam(top, c, pal.Core, z.Radius * 0.6f, 0.28f);
                    _g.Ring(c, pal.Main, 0.3f, z.Radius * 2.6f, 0.4f, true);
                    for (int i = 0; i < 6; i++) _g.Twinkle(c + Vector3.up * 0.5f + Jitter(z.Radius), pal.Core, Random.Range(0.3f, 0.6f), 0.45f);
                    break;
                }
                case HuntLook.Ray:
                case HuntLook.WaterJet:
                {
                    Vector3 dir = new Vector3(z.DirX, 0f, z.DirY), from = _hunter.Mouth, to = W(z.X, z.Y, 0.5f) + dir * z.Length;
                    _g.Beam(from, to, pal.Main, z.Width * 0.9f, 0.3f);
                    _g.Beam(from, to, pal.Core, z.Width * 0.35f, 0.24f);
                    if (s.Look == HuntLook.Ray)   // tia sáng: sét nhỏ lóe dọc tia
                        for (int i = 0; i < 4; i++)
                        {
                            Vector3 p0 = Vector3.Lerp(from, to, (i + Random.value) / 4f);
                            _g.Emit(new Glow { Pos = p0, Axis = dir + Vector3.up * Random.Range(-0.4f, 0.4f), Size = z.Width * 0.9f, Stretch = 3f, Life = 0.16f, Color = pal.Core, Shape = GlowShape.Bolt, Facing = GlowFacing.Axis });
                        }
                    else
                        _g.Emit(new Glow { Pos = to, Size = z.Width * 1.5f, EndSize = z.Width * 3.5f, Life = 0.4f, Color = pal.Core, EndColor = GlowFx.Hdr(pal.Main, 0.4f), Shape = GlowShape.Splash, Opacity = 0.3f });
                    for (int i = 0; i < 16; i++)
                    {
                        Vector3 p = Vector3.Lerp(from, to, Random.value);
                        _g.Emit(new Glow
                        {
                            Pos = p, Vel = dir * 2f + new Vector3(Random.Range(-1f, 1f), Random.Range(1f, 2.5f), Random.Range(-1f, 1f)),
                            Color = pal.Core, EndColor = pal.Main, Size = 0.12f, EndSize = 0.03f, Life = 0.45f, Gravity = s.Look == HuntLook.WaterJet ? 8f : 0f,
                            Shape = s.Look == HuntLook.Ray ? GlowShape.Star : GlowShape.Dot, Opacity = s.Look == HuntLook.WaterJet ? 0.35f : 0f,
                        });
                    }
                    break;
                }
                case HuntLook.FireBreath:
                    _g.Flash(W(z.X, z.Y, 0.4f), GlowFx.Hdr(pal.Main, 0.7f), 0.8f, 0.12f);
                    break;
                case HuntLook.Tsunami:
                    _g.Ring(c, pal.Core, 1f, z.Radius * 2.4f, 0.5f, true);
                    _g.Burst(W(z.X, z.Y, 0.4f), pal.Core, 30, 5f, 0.12f, 0.7f, pal.Main, 9f, 0.5f, opacity: 0.4f);
                    Shake?.Invoke(0.08f);
                    break;
                case HuntLook.Fortress:
                    Explode(c + Vector3.up * 0.2f, ElementPalette.Steel, 1.2f, true, 7f);
                    SteelSpikes(c, z.Radius, 10);
                    Shake?.Invoke(0.1f);
                    break;
                case HuntLook.Hammer:
                    Explode(c + Vector3.up * 0.3f, ElementPalette.Steel, 1f, true, 7f);
                    _g.Burst(c + Vector3.up * 0.2f, ElementPalette.Steel.Edge, 16, 6f, 0.05f, 0.45f, GlowFx.Hdr(ElementPalette.Steel.Edge, 0.4f), 9f, 0.8f, true);
                    if (t.Prop is HammerProp hp) hp.Slam();
                    Shake?.Invoke(0.08f);
                    break;
                case HuntLook.Clones:
                {
                    Vector3 at = W(z.X - 0.55f, z.Y + 0.1f, 0.55f), mid = W(z.X, z.Y, 0.55f);
                    Afterimage(at, pal);
                    _g.Beam(at, mid + (mid - at) * 0.7f, pal.Main, 0.14f, 0.2f);
                    _g.Beam(at, mid + (mid - at) * 0.7f, pal.Core, 0.05f, 0.16f);
                    break;
                }
                case HuntLook.BlackHole:
                {
                    Vector3 at = W(z.X, z.Y, 1.1f);
                    _g.Flash(at, pal.Core, 1.6f, 0.14f);
                    _g.Ring(at, pal.Main, 0.2f, z.Radius * 2.8f, 0.35f);
                    _g.Burst(at, pal.Core, 26, 6f, 0.05f, 0.42f, pal.Edge, 2f, 1.2f, true);
                    if (t.Prop is HoleProp hole) hole.Collapse();
                    Shake?.Invoke(0.1f);
                    break;
                }
                default:
                    _g.Ring(c, pal.Main, 0.3f, z.Radius * 2.4f, 0.35f, true);
                    _g.Burst(c + Vector3.up * 0.3f, pal.Core, 12, 4f, 0.05f, 0.35f, pal.Main, 6f, 1.5f, true);
                    break;
            }
            SoundId? snd = StrikeSound(s.Look);
            if (snd.HasValue && s.Index == 0) Sfx.PlayVaried(snd.Value, 0.5f, 0.08f);
        }

        private static SoundId? StrikeSound(HuntLook look)
        {
            switch (look)
            {
                case HuntLook.Meteor:
                case HuntLook.Tsunami:
                case HuntLook.Judgement:
                case HuntLook.BlackHole:
                case HuntLook.Fireball:
                    return SoundId.Boom;
                case HuntLook.Pillar:
                case HuntLook.Ray:
                    return SoundId.LightHit;
                case HuntLook.Hammer:
                case HuntLook.Fortress:
                    return SoundId.Anvil;
                case HuntLook.WaterJet:
                case HuntLook.Bubble:
                    return SoundId.WaterHit;
                default:
                    return null;
            }
        }

        /// <summary>Đạn bay: đạn hệ / cầu lửa / bóng nước / đinh thép của bé; bào tử / sóng đất / mảnh pha lê của quái.</summary>
        private void DrawShots(float dt)
        {
            foreach (HuntProjectile p in Sim.Projectiles)
            {
                if (!p.Alive) continue;
                Vector3 at = W(p.X, p.Y, p.Low ? 0.2f : 0.55f);
                Vector3 v = new Vector3(p.VX, 0f, p.VY);
                if (p.FromHunter)
                {
                    MoveStyle st = ShotStyle(p.Look);
                    if (st != MoveStyle.None && _moves.Shot(st, at, v, dt)) continue;
                    switch (p.Look)
                    {
                        case HuntLook.Bubble:
                            _g.Draw(new Glow { Pos = at, Size = 0.5f, Color = GlowFx.Hdr(_pal.Main, 0.95f), Shape = GlowShape.Ring, Opacity = 0.45f });
                            _g.Draw(new Glow { Pos = at + new Vector3(-0.08f, 0.08f, 0f), Size = 0.2f, Color = _pal.Core, Shape = GlowShape.Star });
                            break;
                        case HuntLook.Spikes:
                            _g.Draw(new Glow { Pos = at, Vel = v, Size = 0.11f, Stretch = 6f, Color = _pal.Core, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity });
                            break;
                        case HuntLook.Fireball:
                            Orb(at, 0.16f, _pal, 0.15f);
                            _g.Draw(new Glow { Pos = at - v.normalized * 0.12f, Size = 0.55f, Color = GlowFx.Hdr(_pal.Main, 0.95f), Shape = GlowShape.Flame, Angle = Mathf.Sin(_clock * 31f) * 8f, Opacity = _pal.Body * 0.8f });
                            for (int n = Rate(ref _acc4, 90f, dt); n > 0; n--)
                                _g.Emit(new Glow { Pos = at + Jitter(0.06f), Vel = Vector3.up * Random.Range(0.2f, 0.8f) - v * 0.12f, Color = _pal.Main, EndColor = GlowFx.Hdr(_pal.Edge, 0.5f), Size = 0.34f, EndSize = 0.1f, Life = 0.32f, Gravity = -1f, Shape = GlowShape.Flame, Angle = Random.Range(-15f, 15f), Opacity = _pal.Body });
                            break;
                        default:   // đạn không kiểu (đánh thường không còn bắn xa)
                            Orb(at, 0.08f, _pal, 0.2f);
                            ElementTrail(at, v, dt);
                            _g.Draw(new Glow { Pos = at - v.normalized * 0.25f, Vel = v, Size = 0.1f, Stretch = 4f, Color = GlowFx.Hdr(_pal.Main, 0.8f), Shape = GlowShape.Streak, Facing = GlowFacing.Velocity, Opacity = _pal.Body * 0.5f });
                            break;
                    }
                    continue;
                }
                ElementPalette mp = MonsterShotPalette(p);
                if (p.Low)   // sóng đất: bụi đá cuộn sát đất
                {
                    _g.Draw(new Glow { Pos = W(p.X, p.Y, 0.04f), Size = 1.1f, Color = GlowFx.Hdr(mp.Main, 0.7f), Shape = GlowShape.Dot, Facing = GlowFacing.Ground, Opacity = 0.5f });
                    if (Random.value < 0.6f) _g.Emit(new Glow { Pos = at + Jitter(0.25f), Vel = Vector3.up * 1.5f, Color = mp.Main, Size = 0.25f, Life = 0.35f, Gravity = 4f, Opacity = 0.5f });
                    continue;
                }
                Orb(at, 0.12f, mp, 0.2f);
                _g.Draw(new Glow { Pos = W(p.X, p.Y, 0.03f), Size = 0.45f, Color = GlowFx.Hdr(Danger, 0.4f), Shape = GlowShape.Dot, Facing = GlowFacing.Ground, Opacity = 0.3f });   // bóng đỏ dưới đạn
            }
        }

        private static ElementPalette MonsterShotPalette(HuntProjectile p)
        {
            switch (p.OwnerKind)
            {
                case MonsterKind.CrystalGolem: return ElementPalette.Water;
                case MonsterKind.MushroomKing: return ElementPalette.Shadow;
                case MonsterKind.StoneGolem: return new ElementPalette(new Color(1.2f, 1f, 0.8f), new Color(0.55f, 0.45f, 0.32f), new Color(0.4f, 0.3f, 0.2f), 0.6f);
                default: return new ElementPalette(new Color(1.8f, 2.6f, 0.9f), new Color(0.7f, 1.6f, 0.3f), new Color(0.3f, 0.8f, 0.1f), 0.4f);
            }
        }

        /// <summary>Trên người quái: đang cháy, bị chậm, bị choáng.</summary>
        private void DrawMonsterStatus(float dt)
        {
            foreach (HuntMonster m in Sim.Monsters)
            {
                if (!m.IsAlive) continue;
                MonsterView v = _view(m.Id);
                if (v == null) continue;
                Vector3 c = v.Center;
                float s = m.Size;
                if (m.BurnLeft > 0f && Random.value < dt * 30f) DotParticle(m, c, s);
                if (m.SlowLeft > 0f)
                    _g.Draw(new Glow { Pos = Ground(m.X, m.Y), Size = (s + 0.3f) * 2.4f, Color = GlowFx.Hdr(ElementPalette.Water.Main, 0.7f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Angle = _clock * 50f, Opacity = 0.3f });
                if (m.Phase == MonsterPhase.Stunned || m.Dizzy)
                {
                    Vector3 head = v.transform.position + Vector3.up * (v.Height + 0.25f + m.Def.Flying);
                    for (int k = 0; k < 3; k++)
                    {
                        float a = _clock * 6f + k * 2.094f;
                        _g.Draw(new Glow { Pos = head + new Vector3(Mathf.Cos(a) * 0.3f, 0f, Mathf.Sin(a) * 0.3f), Size = 0.2f, Color = Gold, Shape = GlowShape.Star, Angle = _clock * 200f });
                    }
                }
            }
        }

        /// <summary>Quanh bé: thế thủ hệ đang bật, giáp, khiên nước, vầng Nộ, vệt lướt chém, hạt của hệ (Adult+).</summary>
        private void DrawHunter(float dt)
        {
            Hunter h = Sim.Hunter;
            if (h.Action == HunterAction.Dead) return;
            Vector3 c = _hunter.Center, feet = Ground(h.X, h.Y);
            HuntDefenseDef d = h.Buff;
            bool buff = d != null && h.BuffLeft > 0f;
            float k = buff ? Mathf.Clamp01(h.BuffLeft / 0.3f) : 0f;
            if (buff) _moves.DrawGuard(c, feet, k, d.AuraRadius, dt);   // Phase 25: khiên riêng theo loài × hệ
            if (h.Shield > 0f && !buff)
                _g.Draw(new Glow { Pos = c, Size = 1.4f, Color = GlowFx.Hdr(ElementPalette.Water.Main, 0.7f), Shape = GlowShape.Ring, Opacity = 0.3f });
            if (_plates != null) _plates.SetTarget(h.ArmorLeft > 0f || (buff && _el == BattleElement.Steel) ? 1f : 0f);
            if (h.Action == HunterAction.Lunge) _moves.DashTrail((int)Sim.Melee.Dash, c, feet, _hunter.Forward, dt);   // vệt áp sát theo hệ
            if (h.Dashing)   // lướt chém: vệt tím
                for (int n = Rate(ref _acc5, 70f, dt); n > 0; n--)
                    _g.Emit(new Glow { Pos = c + Jitter(0.15f), Color = GlowFx.Hdr(_pal.Main, 0.6f), EndColor = GlowFx.Hdr(_pal.Edge, 0.2f), Size = 0.4f, EndSize = 0f, Life = 0.25f, Opacity = _pal.Body * 0.8f });
            if (Sim.UltimateDef != null && Sim.RageFull)   // đầy Nộ: vầng sáng dưới chân
            {
                ElementPalette rp = _el == BattleElement.None ? ElementPalette.Rage : _pal;
                _g.Draw(new Glow { Pos = feet, Size = 1.8f * (1f + 0.06f * Mathf.Sin(_clock * 7f)), Color = GlowFx.Hdr(rp.Main, 0.8f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Angle = -_clock * 30f, Opacity = 0.25f });
            }
            if (Sim.Kit.Stage >= 3 && _el != BattleElement.None && Random.value < dt * 5f)   // hạt của hệ lơ lửng (đã trưởng thành)
                _g.Emit(new Glow { Pos = c + Jitter(0.5f), Vel = Vector3.up * 0.5f, Color = GlowFx.Hdr(_pal.Core, 0.6f), Size = 0.07f, EndSize = 0f, Life = 0.9f, FadeIn = 0.2f, Shape = _el == BattleElement.Light ? GlowShape.Star : GlowShape.Dot });
        }

        // ================================================================== sự kiện

        /// <summary>Việc vừa xảy ra trong trận → chớp sáng / tia lửa / bụi (tiếng + HUD do HuntScene lo).</summary>
        public void OnEvent(HuntEvent e)
        {
            Hunter h = Sim.Hunter;
            MonsterView mv = e.Monster >= 0 ? _view(e.Monster) : null;
            Vector3 at = mv != null ? mv.Center : W(e.X, e.Y, 0.5f);
            switch (e.Kind)
            {
                case HuntEventKind.Hit:
                    if ((e.Tag & HuntHitTag.Finisher) != 0) FinisherFx(at, e.Crit, (e.Tag & HuntHitTag.Storm) != 0);
                    else HitFx(at, (HuntLook)e.Value, e.Crit);
                    break;
                case HuntEventKind.Kill when Sim.PathMode:   // cả đám nổ cùng lúc: khói mỏng + sao, không che nhát kết
                    _g.Burst(at, MovePal.Core, 8, 3.2f, 0.09f, 0.5f, GlowFx.Hdr(MovePal.Main, 0.6f), 3f, 2f, opacity: 0.2f);
                    Smoke(at, new ElementPalette(new Color(1.5f, 1.4f, 1.45f), new Color(1.1f, 1f, 1.05f), new Color(1.3f, 1.2f, 1.25f), 0.22f), 3, 0.7f);
                    _g.Twinkle(at + Vector3.up * 0.3f, Gold, 1f, 0.45f);
                    break;
                case HuntEventKind.Kill:
                    _g.Burst(at, new Color(1.6f, 1.6f, 1.5f), 10, 2.5f, 0.25f, 0.5f, new Color(0.6f, 0.6f, 0.6f), -0.5f, 3f, opacity: 0.4f);
                    Smoke(at, new ElementPalette(new Color(1.5f, 1.5f, 1.4f), new Color(1.1f, 1.1f, 1f), new Color(1.3f, 1.25f, 1.15f), 0.4f), 6, 0.9f);
                    _g.Twinkle(at + Vector3.up * 0.3f, Gold, 0.7f, 0.4f);
                    break;
                case HuntEventKind.Strike when (HuntLook)e.Value == HuntLook.Fireball || (HuntLook)e.Value == HuntLook.Bubble:   // đạn nổ (không có vùng chờ)
                {
                    Vector3 c = W(e.X, e.Y, 0.5f);
                    if (_moves.ShotBurst(ShotStyle((HuntLook)e.Value), c, e.Amount))
                        Sfx.PlayVaried((HuntLook)e.Value == HuntLook.Bubble ? SoundId.SplashBig : SoundId.Boom, 0.45f, 0.1f);
                    else if ((HuntLook)e.Value == HuntLook.Bubble)
                    {
                        _g.Ring(c, _pal.Core, 0.5f, e.Amount * 2f, 0.2f);
                        _g.Emit(new Glow { Pos = c, Size = 0.8f, EndSize = e.Amount * 2.4f, Life = 0.4f, Color = _pal.Core, EndColor = GlowFx.Hdr(_pal.Main, 0.4f), Shape = GlowShape.Splash, Angle = Random.Range(0f, 360f), Opacity = 0.3f });
                        _g.Burst(c, _pal.Core, 20, 3f, 0.09f, 0.6f, _pal.Main, 9f, 0.6f, opacity: 0.35f);
                        Sfx.Play(SoundId.Bubble, 0.6f, 0.8f);
                    }
                    else
                    {
                        Explode(c, _pal, Mathf.Max(0.8f, e.Amount * 0.7f), true);
                        Sfx.PlayVaried(SoundId.Boom, 0.4f, 0.1f);
                    }
                    break;
                }
                case HuntEventKind.Lunge:   // áp sát theo hệ (Value = HuntDash, X/Y = chỗ xuất phát)
                    _moves.DashStart(e.Value, Ground(e.X, e.Y), Ground(h.X, h.Y), _hunter.Forward);
                    break;
                case HuntEventKind.Shot when e.Monster < 0:   // bé bắn: chớp ở miệng
                    _g.Flash(_hunter.Mouth, GlowFx.Hdr(_pal.Core, 0.6f), 0.3f, 0.08f);
                    break;
                case HuntEventKind.Skill:
                case HuntEventKind.Ultimate:
                    _g.Flash(_hunter.Center, GlowFx.Hdr(_pal.Core, 0.7f), e.Kind == HuntEventKind.Ultimate ? 1.6f : 0.8f, 0.15f);
                    _g.Ring(_hunter.Center, _pal.Main, 0.3f, e.Kind == HuntEventKind.Ultimate ? 2.4f : 1.4f, 0.3f);
                    CastCircle(e.Kind == HuntEventKind.Ultimate);
                    if (e.Kind == HuntEventKind.Ultimate) StartWave(_hunter.transform.position);
                    {
                        HuntSkillDef def = e.Kind == HuntEventKind.Ultimate ? Sim.UltimateDef : Sim.SkillDef;
                        MoveStyle st = def != null ? def.Style : MoveStyle.None;
                        if (st != MoveStyle.None && _moves.Cast(st, _hunter.Center, _hunter.transform.position, _hunter.Forward, Sim.Kit.UltimateLevel >= 2)) break;
                    }
                    if ((HuntLook)e.Value == HuntLook.Claw) _g.Burst(_hunter.Center, GlowFx.Hdr(_pal.Main, 0.6f), 12, 1.2f, 0.35f, 0.4f, null, -0.4f, 2.5f, opacity: _pal.Body);
                    break;
                case HuntEventKind.Defend:   // Phase 25: khiên bung ra theo loài × hệ
                    _moves.GuardBurst(_hunter.Center);
                    _plates?.Pop();
                    break;
                case HuntEventKind.PetHurt:
                    _g.Flash(_hunter.Center, new Color(2.4f, 0.3f, 0.2f), 0.9f, 0.12f);
                    _g.Burst(_hunter.Center, new Color(2.6f, 0.5f, 0.3f), 10, 3.5f, 0.05f, 0.3f, new Color(1f, 0.2f, 0.1f), 6f, 1.5f, true);
                    break;
                case HuntEventKind.Shielded:
                    if (e.Value == -1) _g.Twinkle(W(e.X, e.Y, 0.55f), ElementPalette.Light.Core, 0.8f, 0.3f);   // chặn đạn
                    if (h.Buff != null && h.BuffLeft > 0f) _moves.GuardImpact(_hunter.Center);
                    else if (e.Value != -1) _g.Ring(_hunter.Center, _pal.Main, 0.8f, 1.6f, 0.22f);
                    break;
                case HuntEventKind.Roll:   // G60: bụi tung chỗ bé lướt đi
                    _g.Burst(W(e.X, e.Y, 0.1f), new Color(1.6f, 1.6f, 1.7f), 5, 1.5f, 0.06f, 0.3f, null, 0f, 1f, true);
                    break;
                case HuntEventKind.PerfectDodge:   // né chuẩn: vòng xanh lạnh lan rộng (thời gian chậm lại)
                    _g.Ring(_hunter.transform.position, new Color(1.2f, 2.4f, 3f), 0.6f, 4f, 0.6f, true);
                    _g.Burst(_hunter.Center, new Color(1.6f, 2.6f, 3f), 14, 3.5f, 0.05f, 0.4f, null, 0f, 2f, true);
                    break;
                case HuntEventKind.Parry:   // đỡ đòn: tia vàng tóe giữa bé và quái
                {
                    Vector3 mid = (_hunter.Center + at) * 0.5f;
                    _g.Flash(mid, ParryGold, 1.4f, 0.12f);
                    _g.Ring(mid, ParryGold, 0.5f, 2.2f, 0.3f);
                    _g.Burst(mid, ParryGold, 16, 5f, 0.05f, 0.35f, new Color(1f, 0.8f, 0.3f), 6f, 1.5f, true);
                    break;
                }
                case HuntEventKind.Dodged:   // né sát: vòng trắng "vụt"
                    _g.Ring(_hunter.Center, new Color(2.2f, 2.4f, 2.6f), 0.6f, 1.5f, 0.25f);
                    _g.Burst(_hunter.Center, new Color(2.4f, 2.6f, 2.8f), 6, 2.5f, 0.04f, 0.25f, null, 0f, 3f, true);
                    break;
                case HuntEventKind.Healed:
                    for (int i = 0; i < 12; i++)
                        _g.Emit(new Glow
                        {
                            Pos = _hunter.transform.position + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0f, 0.3f), Random.Range(-0.4f, 0.4f)),
                            Vel = Vector3.up * Random.Range(1f, 2.2f), Color = ElementPalette.Heal.Main, EndColor = ElementPalette.Heal.Core, Size = 0.1f, EndSize = 0f, Life = 0.7f, FadeIn = 0.15f,
                        });
                    break;
                case HuntEventKind.Burn:
                    _g.Flash(at, GlowFx.Hdr(DotPalette((DotKind)e.Value).Main, 0.7f), 0.5f, 0.1f);
                    break;
                case HuntEventKind.Stunned:
                    _g.Twinkle(at + Vector3.up * 0.4f, Gold, 0.9f, 0.35f);
                    break;
                case HuntEventKind.Telegraph:
                    _g.Flash(at + Vector3.up * 0.3f, GlowFx.Hdr(Danger, 0.8f), 0.5f, 0.1f);
                    break;
                case HuntEventKind.Charge:
                    _g.Burst(W(e.X, e.Y, 0.1f), new Color(0.8f, 0.65f, 0.45f), 10, 2f, 0.3f, 0.5f, null, -0.3f, 3f, opacity: 0.5f);
                    break;
                case HuntEventKind.Interrupted:
                    _g.Burst(at, new Color(2.4f, 2.4f, 2.4f), 8, 3f, 0.04f, 0.25f, null, 0f, 3f, true);
                    break;
                case HuntEventKind.Enrage:
                    _g.Ring(at, new Color(2.6f, 0.4f, 0.2f), 0.5f, 3f, 0.4f);
                    break;
                case HuntEventKind.Summon:
                    _g.Burst(at, GlowFx.Hdr(ElementPalette.Shadow.Main, 0.7f), 16, 2f, 0.3f, 0.5f, null, -0.5f, 2.5f, opacity: 0.5f);
                    break;
                case HuntEventKind.RageFull:
                    _g.Burst(_hunter.Center, ElementPalette.Rage.Main, 14, 2f, 0.12f, 0.5f, ElementPalette.Rage.Edge, -1f, 2f);
                    break;
                default:
                    OnPhase24Event(e, at);
                    break;
            }
        }

        /// <summary>Đòn trúng quái theo kiểu: cắn = 2 vệt răng, đạn hệ = nổ nhỏ màu hệ, vuốt bóng = 3 vệt móng tím, còn lại tia lửa màu hệ.</summary>
        private void HitFx(Vector3 at, HuntLook look, bool crit)
        {
            Color tint = crit ? Gold : _pal.Core;
            MoveStyle st = ShotStyle(look);
            if (st != MoveStyle.None && look == HuntLook.Claw && _moves.Hit(st, at, crit)) return;
            if (st != MoveStyle.None && look == HuntLook.Spikes && _moves.ShotBurst(st, at, 0.5f)) return;
            if (SpeciesHit(at, look, crit)) return;
            switch (look)
            {
                case HuntLook.Bite:
                {
                    Vector3 right = Camera.main != null ? Camera.main.transform.right : Vector3.right;
                    _g.Beam(at - right * 0.28f + Vector3.up * 0.18f, at + right * 0.28f + Vector3.up * 0.08f, GlowFx.Hdr(crit ? Gold : new Color(2.4f, 2.4f, 2.4f), 0.9f), 0.08f, 0.14f);
                    _g.Beam(at - right * 0.28f - Vector3.up * 0.15f, at + right * 0.28f - Vector3.up * 0.06f, GlowFx.Hdr(crit ? Gold : new Color(2.4f, 2.4f, 2.4f), 0.9f), 0.08f, 0.14f);
                    _g.Burst(at, tint, crit ? 12 : 6, 3.5f, 0.045f, 0.28f, null, 6f, 1.5f, true);
                    break;
                }
                case HuntLook.Bolt:
                    _g.Flash(at, GlowFx.Hdr(_pal.Main, 0.8f), 0.45f, 0.1f);
                    _g.Burst(at, _pal.Core, 5, 2.5f, 0.05f, 0.25f, _pal.Edge, 2f, 2f, true);
                    break;
                case HuntLook.Claw:   // vuốt bóng: 3 vệt cào tím lớn + khói tím xì ra
                    _moves.ClawSlash(at, ElementPalette.Shadow, crit ? Gold : ElementPalette.Shadow.Core, Random.value < 0.5f, 1.3f);
                    Smoke(at, ElementPalette.Shadow, 5, 0.9f);
                    break;
                default:
                    _g.Burst(at, tint, crit ? 12 : 7, 3.5f, 0.05f, 0.3f, _pal.Main, 4f, 1.5f, true);
                    break;
            }
            if (crit) _g.Twinkle(at + Vector3.up * 0.15f, Gold, 0.9f, 0.3f);
        }

        // ================================================================== dụng cụ vẽ

        private void Orb(Vector3 at, float radius, ElementPalette pal, float flicker = 0f) => _moves.Orb(at, radius, pal, flicker);

        private void Explode(Vector3 at, ElementPalette pal, float scale, bool ground, float gravity = -1.2f) => _moves.Explode(at, pal, scale, ground, gravity);

        private void Afterimage(Vector3 at, ElementPalette pal)
        {
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f;
                Vector3 p = at + new Vector3(Mathf.Cos(a) * 0.3f, Mathf.Sin(a) * 0.22f, 0f);
                _g.Emit(new Glow { Pos = p, Vel = (p - at) * 0.8f, Color = GlowFx.Hdr(pal.Main, 0.8f), EndColor = GlowFx.Hdr(pal.Edge, 0.3f), Size = 0.26f, EndSize = 0.08f, Life = 0.38f, Drag = 2f, Opacity = pal.Body * 0.8f });
            }
            _g.Emit(new Glow { Pos = at + new Vector3(0.12f, 0.1f, -0.1f), Color = pal.Core, Size = 0.09f, EndSize = 0.05f, Life = 0.35f });
            _g.Emit(new Glow { Pos = at + new Vector3(0.22f, 0.1f, -0.1f), Color = pal.Core, Size = 0.09f, EndSize = 0.05f, Life = 0.35f });
        }

        /// <summary>Khói cuộn (ô Smoke): bông khói xoay chậm, phồng to, mờ dần — màu tối theo viền hệ.</summary>
        private void Smoke(Vector3 at, ElementPalette pal, int count, float scale) => _moves.Smoke(at, pal, count, scale);

        /// <summary>
        /// Vòng phép dưới chân lúc tung Kỹ năng / Tuyệt kỹ (Phase 25): vòng hoa văn màu hệ xoay + vòng nhỏ xoay ngược,
        /// kèm hạt riêng của hệ bốc lên (lưỡi lửa / bọt nước / sao + tia sét / mảnh thép / khói tím).
        /// </summary>
        private void CastCircle(bool ultimate)
        {
            ElementPalette pal = _el == BattleElement.None ? ElementPalette.Plain : _pal;
            Vector3 feet = _hunter.transform.position + Vector3.up * 0.03f;
            float r = ultimate ? 3.2f : 2.1f, life = ultimate ? 0.9f : 0.6f;
            _g.Emit(new Glow { Pos = feet, Size = r * 0.7f, EndSize = r, Life = life, FadeIn = 0.15f, Color = GlowFx.Hdr(pal.Main, 1f), EndColor = GlowFx.Hdr(pal.Core, 0.6f), Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Spin = 140f, Opacity = 0.25f, Follow = null });
            _g.Emit(new Glow { Pos = feet + Vector3.up * 0.01f, Size = r * 0.45f, EndSize = r * 0.55f, Life = life * 0.9f, FadeIn = 0.2f, Color = pal.Core, Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Angle = 30f, Spin = -220f });
            int n = ultimate ? 16 : 9;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                Vector3 p = feet + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (r * 0.42f);
                switch (_el)
                {
                    case BattleElement.Fire:
                        _g.Emit(new Glow { Pos = p, Vel = Vector3.up * Random.Range(1.5f, 2.6f), Size = 0.5f, EndSize = 0.12f, Life = 0.5f, Color = pal.Core, EndColor = GlowFx.Hdr(pal.Edge, 0.4f), Shape = GlowShape.Flame, Opacity = pal.Body });
                        break;
                    case BattleElement.Water:
                        _g.Emit(new Glow { Pos = p, Vel = Vector3.up * Random.Range(2f, 3.5f), Size = 0.16f, EndSize = 0.06f, Life = 0.55f, Gravity = 6f, Color = pal.Core, EndColor = pal.Main, Shape = GlowShape.Dot, Opacity = 0.4f });
                        break;
                    case BattleElement.Light:
                        _g.Emit(new Glow { Pos = p + Vector3.up * Random.Range(0f, 0.8f), Size = 0.4f, EndSize = 0f, Life = 0.45f, Color = pal.Core, Shape = GlowShape.Star, Spin = 120f });
                        if (i % 3 == 0) _g.Emit(new Glow { Pos = p + Vector3.up * 0.8f, Axis = Vector3.up, Size = 0.35f, Life = 0.18f, Color = pal.Core, Shape = GlowShape.Bolt, Facing = GlowFacing.Axis, Stretch = 4f });
                        break;
                    case BattleElement.Steel:
                        _g.Emit(new Glow { Pos = p, Vel = Vector3.up * Random.Range(1.5f, 2.5f), Size = 0.22f, EndSize = 0.1f, Life = 0.5f, Color = pal.Core, EndColor = pal.Edge, Shape = GlowShape.Shard, Spin = Random.Range(-300f, 300f) });
                        break;
                    case BattleElement.Shadow:
                        _g.Emit(new Glow { Pos = p, Vel = Vector3.up * Random.Range(0.6f, 1.2f), Size = 0.45f, EndSize = 0.9f, Life = 0.7f, Color = GlowFx.Hdr(pal.Main, 0.7f), EndColor = GlowFx.Hdr(pal.Edge, 0.2f), Shape = GlowShape.Smoke, Spin = 40f, Opacity = pal.Body });
                        break;
                    default:
                        _g.Emit(new Glow { Pos = p, Vel = Vector3.up * 1.6f, Size = 0.12f, EndSize = 0f, Life = 0.45f, Color = pal.Core, Shape = GlowShape.Star });
                        break;
                }
            }
        }

        /// <summary>Đạn hệ của bé (Phase 25): quả cầu + vệt đuôi theo hệ (lưỡi lửa, bọt nước, sao, mảnh thép, khói tím).</summary>
        private void ElementTrail(Vector3 at, Vector3 vel, float dt)
        {
            int n = Rate(ref _acc6, 45f, dt);
            for (; n > 0; n--)
                switch (_el)
                {
                    case BattleElement.Fire:
                        _g.Emit(new Glow { Pos = at + Jitter(0.05f), Vel = Vector3.up * 0.8f - vel * 0.1f, Size = 0.32f, EndSize = 0.08f, Life = 0.28f, Color = _pal.Core, EndColor = GlowFx.Hdr(_pal.Edge, 0.4f), Shape = GlowShape.Flame, Opacity = _pal.Body });
                        break;
                    case BattleElement.Water:
                        _g.Emit(new Glow { Pos = at + Jitter(0.06f), Vel = Jitter(0.6f), Size = 0.09f, EndSize = 0.03f, Life = 0.35f, Gravity = 5f, Color = _pal.Core, EndColor = _pal.Main, Opacity = 0.35f });
                        break;
                    case BattleElement.Light:
                        _g.Emit(new Glow { Pos = at + Jitter(0.08f), Size = 0.22f, EndSize = 0f, Life = 0.3f, Color = _pal.Core, Shape = GlowShape.Star, Spin = 200f });
                        break;
                    case BattleElement.Steel:
                        _g.Emit(new Glow { Pos = at + Jitter(0.05f), Vel = Jitter(0.8f), Size = 0.12f, EndSize = 0.04f, Life = 0.3f, Color = _pal.Core, EndColor = _pal.Edge, Shape = GlowShape.Shard, Spin = Random.Range(-400f, 400f) });
                        break;
                    case BattleElement.Shadow:
                        _g.Emit(new Glow { Pos = at + Jitter(0.06f), Vel = -vel * 0.08f, Size = 0.22f, EndSize = 0.5f, Life = 0.45f, Color = GlowFx.Hdr(_pal.Main, 0.7f), EndColor = GlowFx.Hdr(_pal.Edge, 0.2f), Shape = GlowShape.Smoke, Spin = 60f, Opacity = _pal.Body });
                        break;
                }
        }

        private static BattleElement ElementOf(ElementPalette pal) => MoveFx.ElementOf(pal);

        private void SteelSpikes(Vector3 center, float radius, int count)
        {
            Material m = MaterialFactory.Lit(SteelPlate, 0.85f, 0.9f);
            for (int i = 0; i < count; i++)
            {
                float a = (i + Random.Range(-0.25f, 0.25f)) / count * Mathf.PI * 2f, r = radius * Random.Range(0.55f, 0.95f);
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "SteelSpike";
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(transform, true);
                go.GetComponent<Renderer>().sharedMaterial = m;
                go.transform.position = new Vector3(center.x + Mathf.Cos(a) * r, _root.position.y, center.z + Mathf.Sin(a) * r);
                go.transform.rotation = Quaternion.Euler(Mathf.Sin(a) * 18f, a * Mathf.Rad2Deg, -Mathf.Cos(a) * 18f);
                _props.Add(new SpikeProp(go.transform, Random.Range(0.5f, 0.9f), Random.Range(0f, 0.1f)));
            }
        }

        private static Vector3 Jitter(float r) => GlowFx.RandomDirection() * (r * Random.Range(0.2f, 1f));

        private static float Smooth(float t) => t * t * (3f - 2f * t);

        private static int Rate(ref float acc, float perSecond, float dt)
        {
            acc += perSecond * dt;
            int n = (int)acc;
            acc -= n;
            return n > 12 ? 12 : n;
        }

        // ================================================================== vật thể (búa thép, hố đen, cọc thép)

        private abstract class Prop
        {
            public abstract bool Tick(float dt);

            public abstract void Dispose();
        }

        /// <summary>Búa thép khổng lồ: hiện trên cao, giơ lên rồi bổ xuống đúng lúc chiêu rơi (Progress 0 → 1).</summary>
        private sealed class HammerProp : Prop
        {
            private readonly Transform _pivot;
            private float _after = -1f;
            public float Progress;

            public HammerProp(HuntFx fx, Vector3 ground)
            {
                _pivot = new GameObject("SteelHammer").transform;
                _pivot.SetParent(fx.transform, true);
                _pivot.position = ground + new Vector3(-0.2f, 1.6f, 0f);
                Material head = MaterialFactory.Lit(SteelPlate, 0.85f, 0.9f), grip = MaterialFactory.Lit(new Color(0.32f, 0.33f, 0.38f), 0.6f, 0.7f);
                Part(PrimitiveType.Cylinder, new Vector3(0f, -0.4f, 0f), new Vector3(0.09f, 0.4f, 0.09f), grip);
                Part(PrimitiveType.Cube, new Vector3(0f, -0.9f, 0f), new Vector3(0.7f, 0.36f, 0.38f), head);
                Part(PrimitiveType.Cube, new Vector3(0f, -0.9f, 0f), new Vector3(0.76f, 0.12f, 0.42f), grip);
                _pivot.localScale = Vector3.zero;
            }

            private void Part(PrimitiveType type, Vector3 pos, Vector3 scale, Material m)
            {
                GameObject go = GameObject.CreatePrimitive(type);
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(_pivot, false);
                go.transform.localPosition = pos;
                go.transform.localScale = scale;
                go.GetComponent<Renderer>().sharedMaterial = m;
            }

            public void Slam() => _after = 0f;

            public override bool Tick(float dt)
            {
                if (_pivot == null) return false;
                float scale, angle;
                if (_after >= 0f)
                {
                    _after += dt;
                    scale = Mathf.Max(0f, 1f - Mathf.Clamp01((_after - 0.15f) / 0.25f));
                    angle = 0f;
                    if (scale <= 0f) return false;
                }
                else
                {
                    float p = Progress;
                    scale = p < 0.25f ? Mathf.Sin(p / 0.25f * Mathf.PI * 0.75f) / 0.92f : 1f;
                    angle = p < 0.6f ? 110f : 110f * (1f - Mathf.Pow((p - 0.6f) / 0.4f, 2f));
                }
                _pivot.localScale = Vector3.one * scale;
                _pivot.rotation = Quaternion.Euler(0f, 0f, angle);
                return true;
            }

            public override void Dispose()
            {
                if (_pivot != null) Destroy(_pivot.gameObject);
            }
        }

        /// <summary>Hố đen: quả cầu đen lớn dần trên chỗ quái đông, xoáy tím hút vào, sụp mất khi nổ.</summary>
        private sealed class HoleProp : Prop
        {
            private readonly HuntFx _fx;
            private readonly Transform _core;
            private readonly float _radius;
            private float _collapse = -1f, _acc;
            public float Progress;

            public HoleProp(HuntFx fx, Vector3 at, float radius)
            {
                _fx = fx;
                _radius = radius * 0.3f;
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "BlackHole";
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(fx.transform, true);
                go.transform.position = at;
                go.GetComponent<Renderer>().sharedMaterial = MaterialFactory.Glow(new Color(0.02f, 0f, 0.05f));
                go.transform.localScale = Vector3.zero;
                _core = go.transform;
            }

            public void Collapse() => _collapse = 0f;

            public override bool Tick(float dt)
            {
                if (_core == null) return false;
                float r;
                if (_collapse >= 0f)
                {
                    _collapse += dt;
                    r = _radius * Mathf.Max(0f, 1f - _collapse / 0.2f);
                    if (r <= 0f) return false;
                }
                else r = _radius * Smooth(Mathf.Clamp01(Progress));
                _core.localScale = Vector3.one * (r * 2f);
                ElementPalette pal = ElementPalette.Shadow;
                Vector3 c = _core.position;
                _fx._g.Draw(new Glow { Pos = c, Size = r * 6f, Color = new Color(0.04f, 0f, 0.08f), Opacity = 0.55f });
                _fx._g.Draw(new Glow { Pos = c, Size = r * 3.3f, Color = pal.Main, Shape = GlowShape.Ring, Angle = _fx._clock * 200f, Opacity = 0.4f });
                for (int n = Rate(ref _acc, 90f, dt); n > 0 && r > 0.02f; n--)
                {
                    float a = Random.Range(0f, Mathf.PI * 2f), rr = r * Random.Range(2.2f, 3.4f);
                    Vector3 radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.5f, Mathf.Sin(a));
                    _fx._g.Emit(new Glow
                    {
                        Pos = c + radial * rr, Vel = new Vector3(-radial.z, 0f, radial.x) * 3.4f - radial * (rr / 0.32f), Color = pal.Main, EndColor = pal.Core,
                        Size = 0.1f, EndSize = 0.02f, Life = 0.32f, Opacity = 0.4f,
                    });
                }
                return true;
            }

            public override void Dispose()
            {
                if (_core != null) Destroy(_core.gameObject);
            }
        }

        private sealed class SpikeProp : Prop
        {
            private readonly Transform _t;
            private readonly float _height, _delay;
            private float _age;

            public SpikeProp(Transform t, float height, float delay)
            {
                _t = t;
                _height = height;
                _delay = delay;
                _t.localScale = Vector3.zero;
            }

            public override bool Tick(float dt)
            {
                if (_t == null) return false;
                _age += dt;
                float k = _age < _delay ? 0f : _age < _delay + 0.1f ? (_age - _delay) / 0.1f : _age < 0.8f ? 1f : Mathf.Max(0f, 1f - (_age - 0.8f) / 0.35f);
                _t.localScale = new Vector3(0.14f, _height * k, 0.14f);
                return _age < 1.2f;
            }

            public override void Dispose()
            {
                if (_t != null) Destroy(_t.gameObject);
            }
        }
    }

}
