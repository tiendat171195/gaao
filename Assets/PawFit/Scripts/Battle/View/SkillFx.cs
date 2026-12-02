using System;
using System.Collections.Generic;
using PawFit.Core.Audio;
using PawFit.Core.Unity;
using PawFit.Pet;
using PawFit.Pet.View;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PawFit.Battle.View
{
    // SkillLook (kiểu hình chiêu) nằm ở PawFit.Battle (logic thuần) từ Phase 20: mỗi chiêu Loài × Hệ tự mang kiểu hình riêng.

    /// <summary>Đòn chạm vào đâu: trúng người / trúng khiên / bị phản đòn.</summary>
    public enum FxContact { Hit, Blocked, Parried }

    /// <summary>Chiêu nào trông ra sao, thân thú ra đòn kiểu gì, phóng chiêu ở mốc nào của thời gian lấy đà.</summary>
    public static class SkillLooks
    {
        public static SkillLook Of(BattleKit kit, MoveKind move)
        {
            if (move == MoveKind.Quick) return SkillLook.Bite;
            if (move == MoveKind.Heavy) return SkillLook.Headbutt;
            if (move == MoveKind.Dive) return SkillLook.DiveStrike;
            if (move == MoveKind.Special2)   // Phase 16: chiêu hệ thứ 2 (Teen) — mỗi hệ 1 kiểu xoáy riêng
                switch (kit.Element)
                {
                    case BattleElement.Fire: return SkillLook.FireTornado;
                    case BattleElement.Water: return SkillLook.WaterVortex;
                    case BattleElement.Light: return SkillLook.Prism;
                    case BattleElement.Steel: return SkillLook.SpinShield;
                    case BattleElement.Shadow: return SkillLook.ShadowTornado;
                    default: return SkillLook.Spin;
                }
            bool special = move != MoveKind.Ultimate;   // chiêu hệ 1 (Child) = dáng nhẹ, chiêu hệ 3 (Adult) = dáng mạnh
            bool high = special ? move == MoveKind.Special3 : kit.UltimateLevel >= 2;
            switch (kit.Element)
            {
                case BattleElement.Fire:
                    return special ? (high ? SkillLook.FireBreath : SkillLook.Fireball) : (high ? SkillLook.MeteorRain : SkillLook.Meteor);
                case BattleElement.Water:
                    return special ? (high ? SkillLook.WaterJet : SkillLook.Bubble) : (high ? SkillLook.Deluge : SkillLook.Tsunami);
                case BattleElement.Light:
                    return special ? (high ? SkillLook.Pillar : SkillLook.Ray) : (high ? SkillLook.Heaven : SkillLook.Judgement);
                case BattleElement.Steel:
                    return special ? (high ? SkillLook.Hammer : SkillLook.Spikes) : (high ? SkillLook.Citadel : SkillLook.Fortress);
                case BattleElement.Shadow:
                    return special ? (high ? SkillLook.Clones : SkillLook.Claw) : (high ? SkillLook.Abyss : SkillLook.BlackHole);
                default:
                    return special ? SkillLook.Spin : SkillLook.Dive;
            }
        }

        public static AttackStyle StyleOf(SkillLook look)
        {
            switch (look)
            {
                case SkillLook.Fireball:
                case SkillLook.FireBreath:
                case SkillLook.Bubble:
                case SkillLook.WaterJet:
                case SkillLook.Ray:
                case SkillLook.Pillar:
                case SkillLook.Spikes:
                case SkillLook.Hammer:
                case SkillLook.FireTornado:
                case SkillLook.WaterVortex:
                case SkillLook.Prism:
                case SkillLook.ShadowTornado:
                case SkillLook.BreathStream:   // Phase 20: chiêu theo loài
                case SkillLook.Roar:
                case SkillLook.Gaze:
                case SkillLook.FeatherVolley:
                case SkillLook.WingGust:
                    return AttackStyle.Cast;
                case SkillLook.Aura:
                    return AttackStyle.Rise;
                case SkillLook.Meteor:
                case SkillLook.MeteorRain:
                case SkillLook.Tsunami:
                case SkillLook.Deluge:
                case SkillLook.Judgement:
                case SkillLook.Heaven:
                case SkillLook.BlackHole:
                case SkillLook.Abyss:
                    return AttackStyle.Rise;
                case SkillLook.Clones:
                    return AttackStyle.Blink;
                default:
                    return AttackStyle.Dash;
            }
        }

        /// <summary>Tiếng lúc tung chiêu theo hệ (null = chỉ có tiếng vút chung).</summary>
        public static SoundId? CastSound(SkillLook look)
        {
            switch (look)
            {
                case SkillLook.Fireball:
                case SkillLook.FireBreath:
                case SkillLook.Meteor:
                case SkillLook.MeteorRain:
                case SkillLook.FireTornado:
                    return SoundId.FireRoar;
                case SkillLook.Bubble:
                case SkillLook.WaterJet:
                case SkillLook.Tsunami:
                case SkillLook.Deluge:
                case SkillLook.WaterVortex:
                    return SoundId.Splash;
                case SkillLook.Ray:
                case SkillLook.Pillar:
                case SkillLook.Judgement:
                case SkillLook.Heaven:
                case SkillLook.Prism:
                    return SoundId.Zap;
                case SkillLook.Claw:
                case SkillLook.Clones:
                case SkillLook.BlackHole:
                case SkillLook.Abyss:
                case SkillLook.ShadowTornado:
                    return SoundId.DarkWhoosh;
                case SkillLook.ClawSlash:   // Phase 20: chiêu theo loài
                case SkillLook.FeatherVolley:
                    return SoundId.Swish;
                case SkillLook.PounceImpact:
                    return SoundId.Pounce;
                case SkillLook.Roar:
                case SkillLook.WingGust:
                case SkillLook.BreathStream:
                    return SoundId.WhooshSpecial;
                case SkillLook.TailSweep:
                    return SoundId.WhooshHeavy;
                case SkillLook.Gaze:
                    return SoundId.Zap;
                case SkillLook.Aura:
                    return SoundId.UltCharge;
                default:
                    return null;
            }
        }

        /// <summary>Tiếng thêm lúc chiêu hệ chạm (chồng lên tiếng đòn trúng chung).</summary>
        public static SoundId? ImpactSound(SkillLook look)
        {
            switch (look)
            {
                case SkillLook.Fireball:
                case SkillLook.Meteor:
                case SkillLook.MeteorRain:
                case SkillLook.Tsunami:
                case SkillLook.Deluge:
                case SkillLook.Judgement:
                case SkillLook.Heaven:
                case SkillLook.BlackHole:
                case SkillLook.Abyss:
                case SkillLook.FireTornado:
                case SkillLook.DiveStrike:
                    return SoundId.Boom;
                case SkillLook.WaterVortex:
                    return SoundId.Splash;
                case SkillLook.Prism:
                    return SoundId.Chime;
                case SkillLook.SpinShield:
                    return SoundId.Anvil;
                case SkillLook.Bubble:
                    return SoundId.Pop;
                case SkillLook.WaterJet:
                    return SoundId.Splash;
                case SkillLook.Ray:
                case SkillLook.Pillar:
                    return SoundId.Chime;
                case SkillLook.Spikes:
                    return SoundId.Block;
                case SkillLook.Hammer:
                case SkillLook.Fortress:
                case SkillLook.Citadel:
                    return SoundId.Anvil;
                case SkillLook.PounceImpact:   // Phase 20: chiêu theo loài
                case SkillLook.Roar:
                case SkillLook.Aura:
                    return SoundId.Boom;
                case SkillLook.TailSweep:
                    return SoundId.HitHeavy;
                case SkillLook.Constrict:
                    return SoundId.Block;
                case SkillLook.VenomFang:
                case SkillLook.FeatherVolley:
                    return SoundId.Pop;
                case SkillLook.Gaze:
                    return SoundId.Chime;
                default:
                    return null;
            }
        }

        /// <summary>Chiêu từ xa: mốc (0..1 thời gian lấy đà) chiêu rời miệng — thân hất tới đúng lúc này.</summary>
        public static float ReleaseOf(SkillLook look)
        {
            switch (look)
            {
                case SkillLook.Fireball: return 0.4f;
                case SkillLook.FireBreath: return 0.7f;
                case SkillLook.Bubble: return 0.35f;
                case SkillLook.WaterJet: return 0.6f;
                case SkillLook.Ray: return 0.8f;
                case SkillLook.Pillar: return 0.8f;
                case SkillLook.Spikes: return 0.45f;
                case SkillLook.Hammer: return 0.6f;
                case SkillLook.FireTornado: return 0.45f;
                case SkillLook.WaterVortex: return 0.4f;
                case SkillLook.Prism: return 0.7f;
                case SkillLook.ShadowTornado: return 0.45f;
                case SkillLook.BreathStream: return 0.65f;
                case SkillLook.Roar: return 0.55f;
                case SkillLook.Gaze: return 0.75f;
                case SkillLook.FeatherVolley: return 0.45f;
                case SkillLook.WingGust: return 0.5f;
                default: return 0.5f;
            }
        }
    }

    /// <summary>
    /// Bảng màu HDR theo hệ: lõi (sáng nhất) / thân / viền. Lớn hơn 1 => Bloom tỏa sáng.
    /// Body = độ đục của phần thân (lửa cam, nước xanh, khói tím tối) để vẫn rõ màu trên nền trời sáng; lõi + tia lửa luôn cộng sáng.
    /// </summary>
    public readonly struct ElementPalette
    {
        public readonly Color Core, Main, Edge;
        public readonly float Body;

        public ElementPalette(Color core, Color main, Color edge, float body)
        {
            Core = core;
            Main = main;
            Edge = edge;
            Body = body;
        }

        public static readonly ElementPalette Fire = new ElementPalette(new Color(3f, 2.05f, 0.8f), new Color(2.4f, 0.72f, 0.1f), new Color(1.1f, 0.16f, 0.03f), 0.45f);
        public static readonly ElementPalette Water = new ElementPalette(new Color(1.3f, 2.3f, 2.8f), new Color(0.18f, 0.8f, 2.1f), new Color(0.05f, 0.28f, 1.05f), 0.5f);
        public static readonly ElementPalette Light = new ElementPalette(new Color(3.2f, 3f, 2f), new Color(2.6f, 1.8f, 0.45f), new Color(1.2f, 0.7f, 0.12f), 0.18f);
        public static readonly ElementPalette Steel = new ElementPalette(new Color(2.4f, 2.6f, 3f), new Color(1.05f, 1.25f, 1.7f), new Color(2.8f, 1.25f, 0.35f), 0.25f);
        public static readonly ElementPalette Shadow = new ElementPalette(new Color(1.5f, 0.7f, 2.8f), new Color(0.5f, 0.09f, 1.15f), new Color(1.5f, 0.18f, 1.05f), 0.65f);
        public static readonly ElementPalette Plain = new ElementPalette(new Color(2.2f, 2.2f, 2.2f), new Color(0.5f, 1.1f, 2f), new Color(2.2f, 1.5f, 0.4f), 0.25f);
        public static readonly ElementPalette Rage = new ElementPalette(new Color(3f, 2f, 0.8f), new Color(2.5f, 1.05f, 0.22f), new Color(1.3f, 0.35f, 0.07f), 0.4f);
        public static readonly ElementPalette Heal = new ElementPalette(new Color(1.6f, 2.8f, 1.7f), new Color(0.45f, 2f, 0.9f), new Color(0.2f, 1f, 0.55f), 0.2f);

        public static ElementPalette Of(BattleElement e)
        {
            switch (e)
            {
                case BattleElement.Fire: return Fire;
                case BattleElement.Water: return Water;
                case BattleElement.Light: return Light;
                case BattleElement.Steel: return Steel;
                case BattleElement.Shadow: return Shadow;
                default: return Plain;
            }
        }
    }

    /// <summary>
    /// Hiệu ứng chiêu trong màn đấu PvP (Phase 11.2): mỗi hệ 1 kiểu riêng, lên cấp (Adult / Ultimate) thì đổi chiêu khác hẳn.
    /// Lửa: cầu lửa → phun lửa, thiên thạch → mưa thiên thạch. Nước: bóng nước → vòi rồng, sóng thần → đại hồng thủy.
    /// Ánh Sáng: tia sáng → cột sáng, phán quyết → thiên quang. Thép: đinh thép → búa thép, pháo đài → thành trì (giáp trên thân).
    /// Bóng Tối: vuốt bóng → phân thân, hố đen → vực thẳm. Kèm khiên theo hệ khi đỡ, lửa cháy / chậm / choáng / giáp trên người,
    /// vầng Nộ dưới chân và hạt sáng quanh thú đã trưởng thành. Vẽ bằng GlowFx (hạt sáng + Bloom) + vài khối kim loại (búa, giáp, cọc thép).
    /// Chỉ là hình: đọc sự kiện + trạng thái của BattleSimulation, không đổi luật.
    /// </summary>
    public sealed partial class SkillFx : MonoBehaviour
    {
        private static readonly Color Gold = new Color(3f, 2.3f, 0.7f);
        private static readonly Color SteelPlate = new Color(0.72f, 0.78f, 0.86f);

        private GlowFx _g;
        private BattleSession _session;
        private readonly FighterRig[] _rigs = new FighterRig[2];
        private readonly ArmorPlates[] _plates = new ArmorPlates[2];

        /// <summary>Phase 19.5: giáp bám người theo loài (thay vòng khiên tròn); thú không dựng theo loài: tấm giáp quanh thân tô màu theo hệ.</summary>
        private readonly SpeciesArmor[] _armor = new SpeciesArmor[2];
        private readonly ArmorPlates[] _guardPlates = new ArmorPlates[2];
        private readonly float[] _dotAcc = new float[2];
        private readonly Act[] _current = new Act[2];
        private readonly List<Act> _acts = new List<Act>();
        private readonly List<Prop> _props = new List<Prop>();
        private readonly float[] _burnAcc = new float[2], _slowAcc = new float[2], _rageAcc = new float[2], _idleAcc = new float[2], _guardAcc = new float[2];
        private float _floorY;
        private float _clock;

        // trục của camera (cập nhật mỗi frame): vòng tròn / vệt chém vẽ trên mặt màn hình nên nhìn từ góc nào cũng tròn (Phase 16: camera sau lưng bé)
        private static Vector3 _right = Vector3.right, _up = Vector3.up, _fwd = Vector3.forward;

        /// <summary>Điểm trên vòng (bầu dục rx × ry) nằm trên mặt màn hình, góc a (radian).</summary>
        private static Vector3 Circle(float a, float rx, float ry) => _right * (Mathf.Cos(a) * rx) + _up * (Mathf.Sin(a) * ry);

        /// <summary>Hướng tiếp tuyến (xoay 90° trên mặt màn hình) của 1 hướng trên mặt màn hình.</summary>
        private static Vector3 Tangent(Vector3 v) => Vector3.Cross(_fwd, v);

        /// <summary>Đòn chạm mạnh (thiên thạch, búa thép...): màn đấu rung camera bấy nhiêu.</summary>
        public Action<float> Shake;

        /// <summary>Trận chạy nhanh / chậm (Mode Huấn luyện 0,75×): chiêu chạy theo để chạm đúng lúc luật tính trúng.</summary>
        public float TimeScale { get; set; } = 1f;

        public static SkillFx Create(Transform parent, GlowFx glow, BattleSession session, FighterRig left, FighterRig right, float floorY)
        {
            var go = new GameObject("SkillFx");
            go.transform.SetParent(parent, false);
            var fx = go.AddComponent<SkillFx>();
            fx._g = glow;
            fx._session = session;
            fx._rigs[0] = left;
            fx._rigs[1] = right;
            fx._floorY = floorY;
            for (int side = 0; side < 2; side++)
            {
                BattleKit kit = session.Sim.KitOf(side);
                FighterRig rig = fx._rigs[side];
                if (rig == null) continue;
                fx._armor[side] = SpeciesArmor.Attach(rig.Avatar as SpeciesAvatar, kit);
                if (fx._armor[side] != null) continue;
                if (kit.Element == BattleElement.Steel) fx._plates[side] = ArmorPlates.Attach(rig);   // thép: tấm thép dùng cho cả thế đỡ + giáp
                else fx._guardPlates[side] = ArmorPlates.Attach(rig, GuardTint(kit), 0.25f);
            }
            return fx;
        }

        /// <summary>Màu tấm giáp khi đỡ (thú không dựng theo loài) theo hệ thủ.</summary>
        private static Color GuardTint(BattleKit kit)
        {
            switch (kit.ElementGuard ? kit.Element : BattleElement.None)
            {
                case BattleElement.Fire: return new Color(0.82f, 0.3f, 0.14f);
                case BattleElement.Water: return new Color(0.4f, 0.78f, 0.98f);
                case BattleElement.Light: return new Color(1f, 0.86f, 0.45f);
                case BattleElement.Shadow: return new Color(0.28f, 0.2f, 0.4f);
                default: return new Color(0.93f, 0.86f, 0.72f);
            }
        }

        // các mảnh giáp đang có của 1 bên (để hạt hiệu ứng toả ra từ giáp, không phải từ vòng khiên)
        private int ArmorCount(int side) => _armor[side] != null ? _armor[side].Count : 9;

        private Vector3 ArmorPoint(int side, int i)
        {
            if (_armor[side] != null && _armor[side].Count > 0) return _armor[side].PieceAt(i);
            ArmorPlates plates = _guardPlates[side] ?? _plates[side];
            return plates != null ? plates.PlateAt(i) : ShieldCenter(side);
        }

        private Vector3 ArmorRandom(int side)
        {
            if (_armor[side] != null && _armor[side].Count > 0) return _armor[side].RandomPiece();
            ArmorPlates plates = _guardPlates[side] ?? _plates[side];
            return plates != null ? plates.RandomPlate() : ShieldCenter(side) + Jitter(0.3f);
        }

        private BattleSimulation Sim => _session.Sim;

        private FighterRig Rig(int side) => _rigs[side];

        private BattleKit KitOf(int side) => Sim.KitOf(side);

        private ElementPalette PalOf(int side) => ElementPalette.Of(KitOf(side).Element);

        // ================================================================== sự kiện từ màn đấu

        /// <summary>Bắt đầu ra đòn (AttackStarted): dựng hiệu ứng của chiêu, trả kiểu thân ra đòn để FighterRig chạy theo.</summary>
        public SkillLook Started(int side, MoveKind move, float windup, out AttackStyle style, out float hold, out float release)
        {
            SkillSpec spec = Sim.SpecOf(side, move);
            SkillLook look = spec?.Look ?? SkillLooks.Of(KitOf(side), move);   // Phase 20: chiêu riêng của dạng Loài × Hệ tự mang kiểu hình
            style = SkillLooks.StyleOf(look);
            release = SkillLooks.ReleaseOf(look);
            int hits = spec != null ? Math.Max(1, spec.Hits) : 1;
            float gap = spec != null ? spec.HitGap : 0f;
            hold = hits > 1 ? (hits - 1) * gap + 0.12f : look == SkillLook.WaterJet ? 0.2f : 0f;
            _current[side]?.Cancel();
            Act act = MakeAct(look);
            act.Fx = this;
            act.Side = side;
            act.Look = look;
            act.Move = move;
            act.Windup = Mathf.Max(0.05f, windup);
            act.Hits = hits;
            act.Gap = gap;
            act.Pal = PalOf(side);
            act.Begin();
            _acts.Add(act);
            _current[side] = act;
            SoundId? cast = SkillLooks.CastSound(look);
            if (cast.HasValue) Sfx.PlayVaried(cast.Value, side == BattleSession.PlayerSide ? 0.5f : 0.38f, 0.06f);
            return look;
        }

        /// <summary>Đòn của `attacker` chạm (Hit / Blocked: Side = bên đánh; Countered: bên đánh = 1 - Side).</summary>
        public void Contact(int attacker, FxContact kind, int index, bool crit)
        {
            Act act = _current[attacker];
            if (act != null && !act.Done)
            {
                act.Impact(kind, index, crit);
                SoundId? hit = SkillLooks.ImpactSound(act.Look);   // nổ / keng / bõm theo hệ (mỗi quả thiên thạch 1 tiếng)
                if (hit.HasValue && (index == 0 || act.Look == SkillLook.MeteorRain) && kind != FxContact.Parried)
                    Sfx.PlayVaried(hit.Value, kind == FxContact.Hit ? 0.55f : 0.35f, 0.08f);
            }
            else GenericImpact(attacker, SkillLook.Bite, kind, crit, ElementPalette.Plain);   // đòn không có hiệu ứng đang chạy (vd đòn phản)
        }

        /// <summary>Đòn của bên này bị cắt ngang / bị choáng: chiêu đang tụ tắt phụt.</summary>
        public void Cancel(int side)
        {
            Act act = _current[side];
            if (act == null || act.Done) return;
            if (!act.Landed) _g.Burst(act.Origin(), GlowFx.Hdr(act.Pal.Main, 0.7f), 8, 1.6f, 0.14f, 0.3f, drag: 3f);
            act.Cancel();
        }

        /// <summary>Vừa vuốt xuống đỡ: khiên bật lên (vòng sáng + vài tia theo hệ thủ).</summary>
        public void Guarded(int side)
        {
            ElementPalette pal = GuardPal(side);
            _armor[side]?.Pop();   // Phase 19.5: giáp bám người bật lên (không còn vòng khiên tròn)
            (_guardPlates[side] ?? _plates[side])?.Pop();
            for (int i = 0; i < 4; i++) _g.Burst(ArmorPoint(side, i * 2), pal.Core, 3, 1.4f, 0.05f, 0.26f, pal.Edge, drag: 3f, streaks: true);
        }

        /// <summary>Bóng Tối ẩn mình né hẳn: để lại bóng mờ tím chỗ cũ.</summary>
        // ---------------- Phase 16: nhảy, đáp, né, né đẹp, phá thế đỡ, đòn có tên

        private Vector3 Feet(FighterRig r) => new Vector3(r.transform.position.x, FloorY + 0.03f, r.transform.position.z);

        /// <summary>Bụi đất bốc lên dưới chân.</summary>
        private void Dust(Vector3 feet, int count, float spread)
        {
            for (int i = 0; i < count; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                var radial = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                _g.Emit(new Glow
                {
                    Pos = feet + radial * 0.15f, Vel = radial * Random.Range(0.8f, 1.6f) * spread + Vector3.up * Random.Range(0.3f, 0.8f),
                    Color = new Color(0.9f, 0.82f, 0.68f), EndColor = new Color(0.75f, 0.68f, 0.56f), Size = Random.Range(0.14f, 0.24f), EndSize = 0.32f,
                    Life = 0.45f, Drag = 3f, Opacity = 0.55f,
                });
            }
        }

        /// <summary>Nhảy lên: vòng gió dưới chân + bụi.</summary>
        public void Jumped(int side)
        {
            Vector3 feet = Feet(Rig(side));
            _g.Ring(feet, GlowFx.Hdr(ElementPalette.Plain.Main, 0.7f), 0.2f, 1.1f, 0.3f, true);
            Dust(feet, 7, 1f);
        }

        /// <summary>Chạm đất: hard = bổ xuống tới đất / bị húc kéo xuống — bụi + vòng sóng to hơn.</summary>
        public void Landed(int side, bool hard)
        {
            Vector3 feet = Feet(Rig(side));
            Dust(feet, hard ? 14 : 6, hard ? 1.6f : 1f);
            if (hard) _g.Ring(feet, GlowFx.Hdr(PalOf(side).Main, 0.8f), 0.3f, 1.8f, 0.38f, true);
        }

        /// <summary>Né sang bên: bóng mờ ở chỗ cũ + vệt gió theo hướng lướt.</summary>
        public void Dodged(int side)
        {
            FighterRig r = Rig(side);
            Afterimage(r.Center, r.Facing, ElementPalette.Plain, 0.8f * r.BodyScale);
        }

        /// <summary>Né đẹp: lóe vàng + bóng mờ + vòng sáng (đánh trả ngay được).</summary>
        public void PerfectDodge(int side)
        {
            FighterRig r = Rig(side);
            _g.Twinkle(r.Center + Vector3.up * 0.2f, Gold, 1.4f, 0.45f, 160f);
            _g.Ring(r.Center, Gold, 0.3f, 1.5f, 0.32f);
            Afterimage(r.Center, r.Facing, ElementPalette.Rage, 0.95f * r.BodyScale);
        }

        /// <summary>Thế đỡ bị phá (bổ xuống / Bổ núi): khiên vỡ tung thành mảnh.</summary>
        public void GuardBroken(int attacker)
        {
            int defender = 1 - attacker;
            ElementPalette pal = GuardPal(defender);
            Vector3 at = ShieldCenter(defender);
            _g.Flash(at, GlowFx.Hdr(pal.Core, 0.9f), 0.95f, 0.12f);
            for (int i = 0; i < 5; i++) _g.Burst(ArmorPoint(defender, i), pal.Core, 4, 4.5f, 0.08f, 0.45f, pal.Edge, 7f, 1.2f, true, GlowShape.Star);   // giáp vỡ tung
            _armor[defender]?.SetTarget(0f);
            Shake?.Invoke(0.08f);
        }

        /// <summary>Đòn có tên (Sao băng, Phản công...): vòng vàng + sao quanh bên ra đòn.</summary>
        public void Named(int side)
        {
            FighterRig r = Rig(side);
            _g.Ring(r.Center, Gold, 0.4f, 2f, 0.4f);
            _g.Burst(r.Center, Gold, 14, 3.5f, 0.07f, 0.5f, GlowFx.Hdr(Gold, 0.4f), -0.5f, 2f, false, GlowShape.Star);
        }

        public void Evaded(int defender)
        {
            FighterRig r = Rig(defender);
            Afterimage(r.Center, r.Facing, ElementPalette.Shadow, 0.9f);
            _g.Burst(r.Center, GlowFx.Hdr(ElementPalette.Shadow.Main, 0.5f), 12, 1.2f, 0.32f, 0.5f, drag: 2.5f, gravity: -0.6f, opacity: 0.6f);
        }

        /// <summary>Hồi máu: hạt sáng bay từ chân lên (Nước xanh ngọc, Ánh Sáng vàng, Bóng Tối hút máu tím đỏ).</summary>
        public void Healed(int side)
        {
            FighterRig r = Rig(side);
            BattleElement e = KitOf(side).Element;
            ElementPalette pal = e == BattleElement.Light ? ElementPalette.Light : e == BattleElement.Shadow ? ElementPalette.Shadow : ElementPalette.Heal;
            if (e == BattleElement.Shadow)   // hút máu: hạt bay từ đối thủ về
            {
                Vector3 from = Rig(1 - side).Center, to = r.Center;
                for (int i = 0; i < 12; i++)
                    _g.Emit(new Glow
                    {
                        Pos = from + Jitter(0.25f), Vel = (to - from) * Random.Range(1.6f, 2.1f) + Jitter(0.6f),
                        Color = pal.Edge, EndColor = pal.Core, Size = 0.13f, EndSize = 0.04f, Life = 0.5f, Drag = 0.4f,
                    });
            }
            for (int i = 0; i < 14; i++)
            {
                Vector3 at = r.transform.position + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0f, 0.3f), Random.Range(-0.3f, 0.3f));
                _g.Emit(new Glow
                {
                    Pos = at, Vel = new Vector3(0f, Random.Range(1f, 2.2f), 0f), Color = pal.Main, EndColor = pal.Core,
                    Size = 0.1f, EndSize = 0f, Life = Random.Range(0.5f, 0.8f), Drag = 1f, FadeIn = 0.15f,
                });
            }
            for (int i = 0; i < 3; i++) _g.Twinkle(r.Center + Jitter(0.35f), pal.Core, 0.35f, 0.5f);
        }

        /// <summary>Lá chắn sáng dội sát thương: tia vàng bắn ngược về kẻ tấn công.</summary>
        public void Reflected(int defender)
        {
            Vector3 from = Front(defender), to = Rig(1 - defender).Center;
            _g.Beam(from, to, ElementPalette.Light.Main, 0.16f, 0.2f);
            _g.Beam(from, to, ElementPalette.Light.Core, 0.05f, 0.16f);
            _g.Twinkle(to, ElementPalette.Light.Core, 0.7f, 0.35f);
        }

        /// <summary>Hố đen hút sạch Nộ: các đốm cam bay khỏi người bị hút.</summary>
        public void Drained(int victim)
        {
            Vector3 from = Rig(victim).Center, to = Rig(1 - victim).Center;
            for (int i = 0; i < 12; i++)
                _g.Emit(new Glow
                {
                    Pos = from + Jitter(0.3f), Vel = (to - from) * Random.Range(1.2f, 1.8f) + Jitter(1f),
                    Color = ElementPalette.Rage.Main, EndColor = ElementPalette.Shadow.Main, Size = 0.12f, EndSize = 0.03f, Life = 0.6f, Drag = 0.5f,
                });
        }

        /// <summary>Có giáp (giáp thép sau khi đỡ / pháo đài thép): các tấm thép bật lên + lóe sáng.</summary>
        public void Armored(int side)
        {
            FighterRig r = Rig(side);
            for (int i = 0; i < 4; i++) _g.Twinkle(r.Center + Jitter(0.4f), ElementPalette.Steel.Core, 0.45f, 0.35f);
            _plates[side]?.Pop();
        }

        /// <summary>Bị choáng (cột sáng / phán quyết): lóe sao trên đầu. Phase 20: kiểu choáng riêng (hóa đá, đóng băng...) ở SkillFxSpecies.</summary>
        public void Stunned(int victim) => Stunned(victim, StunLook.Daze);

        /// <summary>Mỗi nhịp cháy: bùng lửa nhỏ trên người.</summary>
        public void BurnTick(int victim)
        {
            FighterRig r = Rig(victim);
            _g.Flash(r.Center + Jitter(0.15f), GlowFx.Hdr(ElementPalette.Fire.Main, 0.8f), 0.45f, 0.12f);
        }

        /// <summary>Bị hạ: tắt chiêu đang dở của bên thua.</summary>
        public void Knockout(int loser)
        {
            _current[loser]?.Cancel();
            _plates[loser]?.SetTarget(0f);
        }

        // ================================================================== mỗi frame

        private void Update()
        {
            if (_g == null || _session == null) return;
            float dt = Time.deltaTime * Mathf.Max(0f, TimeScale);
            _clock += dt;
            Camera cam = Camera.main;
            if (cam != null)
            {
                _right = cam.transform.right;
                _up = cam.transform.up;
                _fwd = cam.transform.forward;
            }
            for (int i = _acts.Count - 1; i >= 0; i--)
            {
                Act a = _acts[i];
                a.T += dt;
                if (!a.Done) a.Tick(dt);
                if (a.EndIn >= 0f && (a.EndIn -= dt) <= 0f) a.Done = true;
                if (a.T > a.MaxLife) a.Done = true;
                if (!a.Done) continue;
                a.Dispose();
                _acts.RemoveAt(i);
                if (_current[a.Side] == a) _current[a.Side] = null;
            }
            for (int i = _props.Count - 1; i >= 0; i--)
                if (!_props[i].Tick(dt))
                {
                    _props[i].Dispose();
                    _props.RemoveAt(i);
                }
            for (int side = 0; side < 2; side++) Statuses(side, dt);
        }

        private void OnDestroy()
        {
            foreach (Act a in _acts) a.Dispose();
            foreach (Prop p in _props) p.Dispose();
            _acts.Clear();
            _props.Clear();
        }

        /// <summary>Trạng thái trên người 1 bên: khiên theo hệ, cháy, chậm, choáng, giáp thép, vầng Nộ, hạt sáng của hệ.</summary>
        private void Statuses(int side, float dt)
        {
            Fighter f = Sim.Fighters[side];
            FighterRig r = Rig(side);
            BattleKit kit = KitOf(side);
            float s = r.BodyScale;
            bool alive = f.Hp > 0f;
            Vector3 feet = new Vector3(r.transform.position.x, _floorY + 0.02f, r.transform.position.z);

            bool guarding = alive && f.GuardLeft > 0f;
            (r.Avatar as SpeciesAvatar)?.SetGuard(guarding ? 1f : 0f);   // Phase 19.5: dáng thủ theo loài (co mình, khép cánh, rụt mai, cuộn mình)
            if (_armor[side] != null)
            {
                bool steelUp = kit.Element == BattleElement.Steel && f.Attacking && f.Active != null && (f.Active.SuperArmor || f.WindupMove == MoveKind.Ultimate);
                _armor[side].SetTarget(alive && (guarding || f.ArmorLeft > 0f || steelUp) ? 1f : 0f);
                if (_armor[side].Shown > 0.5f && kit.Element == BattleElement.Steel && Random.value < dt * 3f)
                    _g.Twinkle(_armor[side].RandomPiece(), ElementPalette.Steel.Core, 0.3f, 0.3f);
            }
            if (_guardPlates[side] != null) _guardPlates[side].SetTarget(guarding ? 1f : 0f);
            if (guarding) DrawGuard(side, f, kit, dt);

            if (alive && f.DotLeft > 0f) Afflictions(side, f, r, dt);

            if (alive && f.BurnLeft > 0f)   // đang cháy: lửa liếm quanh người + tàn lửa bay
            {
                ElementPalette fire = ElementPalette.Fire;
                _g.Draw(new Glow { Pos = r.Center, Size = 0.95f * s, Color = GlowFx.Hdr(fire.Edge, 0.3f) });
                for (int n = Rate(ref _burnAcc[side], 46f, dt); n > 0; n--)
                    _g.Emit(new Glow
                    {
                        Pos = r.Center + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.3f, 0.15f), Random.Range(-0.25f, 0.1f)) * s,
                        Vel = new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.8f, 1.6f), 0f),
                        Color = fire.Core, EndColor = GlowFx.Hdr(fire.Edge, 0.5f), Size = Random.Range(0.12f, 0.22f) * s, EndSize = 0f,
                        Life = Random.Range(0.28f, 0.45f), Gravity = -1f, Drag = 0.5f, Opacity = fire.Body,
                    });
            }

            if (alive && f.SlowLeft > 0f)   // bị chậm: vòng nước dưới chân + giọt nước nhỏ xuống
            {
                _g.Draw(new Glow { Pos = feet, Size = 1.05f * s, Color = GlowFx.Hdr(ElementPalette.Water.Main, 0.7f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Angle = _clock * 50f, Opacity = 0.35f });
                for (int n = Rate(ref _slowAcc[side], 9f, dt); n > 0; n--)
                    _g.Emit(new Glow
                    {
                        Pos = r.Center + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.25f, 0.1f), Random.Range(-0.2f, 0.05f)) * s,
                        Color = ElementPalette.Water.Core, EndColor = ElementPalette.Water.Main, Size = 0.07f, EndSize = 0.03f, Life = 0.5f, Gravity = 5f,
                    });
            }

            StunVisual(side, r, dt, alive && f.Open > 0.25f);   // choáng: sao quay / hóa đá / đóng băng / bị siết / chói mắt (Phase 20)

            if (_plates[side] != null)   // giáp thép trên thân: đỡ (Teen+), sau khi đỡ, búa thép lấy đà, pháo đài thép
            {
                bool steelGuard = f.GuardLeft > 0f && kit.ElementGuard;
                bool superArmor = f.Attacking && f.Active != null && (f.Active.SuperArmor || f.WindupMove == MoveKind.Ultimate);
                _plates[side].SetTarget(alive && (f.ArmorLeft > 0f || steelGuard || superArmor) ? 1f : 0f);
                if (_plates[side].Shown > 0.5f && Random.value < dt * 3f) _g.Twinkle(_plates[side].RandomPlate(), ElementPalette.Steel.Core, 0.3f, 0.3f);
            }

            if (alive && r.RageAura)   // đầy Nộ (đã mở Tuyệt chiêu): vầng sáng dưới chân + đốm sáng bay lên
            {
                ElementPalette pal = kit.Element == BattleElement.None ? ElementPalette.Rage : PalOf(side);
                float pulse = 1f + Mathf.Sin(_clock * 7f) * 0.07f;
                _g.Draw(new Glow { Pos = feet, Size = 1.35f * s * pulse, Color = GlowFx.Hdr(pal.Main, 0.75f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Angle = -_clock * 30f });
                _g.Draw(new Glow { Pos = feet, Size = 1.1f * s, Color = GlowFx.Hdr(pal.Edge, 0.25f), Shape = GlowShape.Dot, Facing = GlowFacing.Ground });
                for (int n = Rate(ref _rageAcc[side], 18f, dt); n > 0; n--)
                {
                    float a = Random.Range(0f, Mathf.PI * 2f);
                    _g.Emit(new Glow
                    {
                        Pos = feet + new Vector3(Mathf.Cos(a) * 0.6f, 0.05f, Mathf.Sin(a) * 0.45f) * s, Vel = new Vector3(0f, Random.Range(1f, 1.8f), 0f),
                        Color = pal.Core, EndColor = pal.Main, Size = 0.08f, EndSize = 0f, Life = 0.55f, FadeIn = 0.2f,
                    });
                }
            }

            if (alive && kit.Stage >= 3 && kit.Element != BattleElement.None) IdleMotes(side, r, kit.Element, dt);
        }

        /// <summary>
        /// Khi đỡ (Phase 19.5): KHÔNG còn vòng khiên tròn bọc người — giáp bám người hiện ra (SpeciesArmor / tấm giáp quanh thân), hạt theo
        /// thế thủ hệ toả ra từ chính các mảnh giáp: lửa bốc lên (vòng lửa), giọt nước chảy (màn nước), sao lấp lánh (lá chắn sáng),
        /// lóe thép (giáp thép), khói tím quấn người (ẩn mình). Khung phản đòn: các mảnh giáp lóe sáng (canh đúng lúc này).
        /// </summary>
        private void DrawGuard(int side, Fighter f, BattleKit kit, float dt)
        {
            FighterRig r = Rig(side);
            float s = r.BodyScale;
            float k = Mathf.Clamp01(f.GuardLeft / 0.1f) * Mathf.Clamp01(f.GuardAge / 0.05f);
            BattleElement e = kit.ElementGuard ? kit.Element : BattleElement.None;
            ElementPalette pal = GuardPal(side);
            if (f.GuardAge <= f.Guard.ParryWindow)   // khung phản đòn
            {
                int n = Mathf.Min(7, ArmorCount(side));
                for (int i = 0; i < n; i++)
                    _g.Draw(new Glow
                    {
                        Pos = ArmorPoint(side, i), Size = 0.3f * s, Color = GlowFx.Hdr(pal.Core, 0.95f * k), Shape = GlowShape.Star, Angle = _clock * 160f + i * 37f,
                    });
            }
            switch (e)
            {
                case BattleElement.Fire:   // vòng lửa: lửa bốc lên từ từng mảnh giáp
                    for (int n = Rate(ref _guardAcc[side], 55f, dt); n > 0; n--)
                        _g.Emit(new Glow
                        {
                            Pos = ArmorRandom(side), Vel = new Vector3(Random.Range(-0.15f, 0.15f), Random.Range(0.6f, 1.3f), 0f),
                            Color = pal.Core, EndColor = GlowFx.Hdr(pal.Edge, 0.4f), Size = 0.16f * s, EndSize = 0f, Life = 0.3f, Gravity = -1f, Opacity = pal.Body,
                        });
                    break;
                case BattleElement.Water:   // màn nước: giọt nước chảy xuống từ giáp + lớp sáng mỏng
                    for (int n = Rate(ref _guardAcc[side], 30f, dt); n > 0; n--)
                        _g.Emit(new Glow
                        {
                            Pos = ArmorRandom(side), Vel = new Vector3(Random.Range(-0.2f, 0.2f), -0.2f, 0f), Color = pal.Core, EndColor = pal.Main,
                            Size = 0.07f * s, EndSize = 0.03f, Life = 0.4f, Gravity = 4f,
                        });
                    _g.Draw(new Glow { Pos = r.Center, Size = 1.05f * s, Color = GlowFx.Hdr(pal.Edge, 0.18f * k), Opacity = 0.14f * k });
                    break;
                case BattleElement.Light:   // lá chắn sáng: sao lấp lánh trên giáp
                    for (int j = 0; j < 4; j++)
                        _g.Draw(new Glow
                        {
                            Pos = ArmorPoint(side, j * 2 + 1), Size = 0.2f * s * (1f + Mathf.Sin(_clock * 9f + j) * 0.25f),
                            Color = GlowFx.Hdr(pal.Core, k), Shape = GlowShape.Star, Angle = _clock * 120f,
                        });
                    break;
                case BattleElement.Steel:   // giáp thép: lóe sáng chạy trên các tấm
                    if (Random.value < dt * 8f) _g.Twinkle(ArmorRandom(side), ElementPalette.Steel.Core, 0.35f, 0.25f);
                    break;
                case BattleElement.Shadow:   // ẩn mình: khói tím quấn quanh người
                    _g.Draw(new Glow { Pos = r.Center, Size = 1.15f * s, Color = GlowFx.Hdr(pal.Main, 0.25f * k), Opacity = 0.3f * k });
                    for (int n = Rate(ref _guardAcc[side], 50f, dt); n > 0; n--)
                        _g.Emit(new Glow
                        {
                            Pos = ArmorRandom(side), Vel = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.3f, 0.9f), 0f),
                            Color = GlowFx.Hdr(pal.Main, 0.55f), EndColor = GlowFx.Hdr(pal.Edge, 0.2f), Size = 0.26f * s, EndSize = 0.1f, Life = 0.4f, Drag = 1.5f,
                            Opacity = pal.Body,
                        });
                    break;
                default:   // thế đỡ thường: vài đốm sáng nhẹ trên giáp
                    if (Random.value < dt * 6f) _g.Twinkle(ArmorRandom(side), pal.Core, 0.25f, 0.25f);
                    break;
            }
        }

        /// <summary>
        /// Phase 19.5: độc / chảy máu / băng giá trên người bên bị dính (cháy vẽ ở trên): độc = bong bóng xanh sủi lên + quầng xanh;
        /// chảy máu = giọt đỏ rơi + vết cào đỏ; băng giá = tinh thể băng lấp lánh quanh người + vòng băng dưới chân.
        /// </summary>
        private void Afflictions(int side, Fighter f, FighterRig r, float dt)
        {
            float s = r.BodyScale;
            Vector3 feet = new Vector3(r.transform.position.x, _floorY + 0.02f, r.transform.position.z);
            switch (f.DotKind)
            {
                case DotKind.Poison:
                {
                    var green = new Color(0.55f, 2.4f, 0.35f);
                    _g.Draw(new Glow { Pos = r.Center, Size = 0.9f * s, Color = GlowFx.Hdr(green, 0.22f), Opacity = 0.25f });
                    for (int n = Rate(ref _dotAcc[side], 16f, dt); n > 0; n--)
                        _g.Emit(new Glow
                        {
                            Pos = r.Center + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.2f, 0.2f), Random.Range(-0.2f, 0.1f)) * s,
                            Vel = new Vector3(Random.Range(-0.1f, 0.1f), Random.Range(0.4f, 0.8f), 0f), Color = green, EndColor = GlowFx.Hdr(green, 0.4f),
                            Size = Random.Range(0.06f, 0.12f) * s, EndSize = 0.14f * s, Shape = GlowShape.Ring, Life = 0.6f, Drag = 1f, Opacity = 0.8f,
                        });
                    break;
                }
                case DotKind.Frost:
                {
                    var ice = new Color(1.6f, 2.4f, 3f);
                    _g.Draw(new Glow { Pos = feet, Size = 1f * s, Color = GlowFx.Hdr(ice, 0.55f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Angle = _clock * 20f, Opacity = 0.4f });
                    for (int j = 0; j < 4; j++)
                    {
                        float a = _clock * 1.5f + j * 1.57f;
                        _g.Draw(new Glow
                        {
                            Pos = r.Center + new Vector3(Mathf.Cos(a) * 0.38f, Mathf.Sin(a * 1.7f) * 0.18f, Mathf.Sin(a) * 0.3f) * s,
                            Size = 0.16f * s, Color = GlowFx.Hdr(ice, 0.9f), Shape = GlowShape.Star, Angle = _clock * 60f + j * 45f,
                        });
                    }
                    for (int n = Rate(ref _dotAcc[side], 10f, dt); n > 0; n--)
                        _g.Emit(new Glow
                        {
                            Pos = r.Center + Jitter(0.35f * s), Vel = new Vector3(0f, -0.15f, 0f), Color = ice, EndColor = GlowFx.Hdr(ice, 0.3f),
                            Size = 0.05f * s, EndSize = 0.02f, Life = 0.7f, Shape = GlowShape.Star,
                        });
                    break;
                }
                default:   // chảy máu
                {
                    var red = new Color(2.2f, 0.15f, 0.15f);
                    for (int n = Rate(ref _dotAcc[side], 12f, dt); n > 0; n--)
                        _g.Emit(new Glow
                        {
                            Pos = r.Center + new Vector3(Random.Range(-0.28f, 0.28f), Random.Range(-0.05f, 0.25f), Random.Range(-0.2f, 0.05f)) * s,
                            Vel = new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.1f, 0.4f), 0f), Color = red, EndColor = new Color(0.6f, 0.02f, 0.02f),
                            Size = 0.06f * s, EndSize = 0.04f, Life = 0.5f, Gravity = 6f,
                        });
                    if (Random.value < dt * 2f)   // vết cào đỏ chéo
                        _g.Emit(new Glow
                        {
                            Pos = r.Center + Jitter(0.2f * s), Color = red, EndColor = GlowFx.Hdr(red, 0.2f), Size = 0.32f * s, EndSize = 0.3f * s,
                            Shape = GlowShape.Streak, Angle = Random.Range(30f, 60f), Life = 0.35f,
                        });
                    break;
                }
            }
        }

        /// <summary>Vừa dính độc / chảy máu / băng giá (Afflicted): bùng hạt theo loại.</summary>
        public void Afflicted(int victim, DotKind kind)
        {
            FighterRig r = Rig(victim);
            Color c = kind == DotKind.Poison ? new Color(0.55f, 2.4f, 0.35f) : kind == DotKind.Frost ? new Color(1.6f, 2.4f, 3f) : new Color(2.2f, 0.15f, 0.15f);
            _g.Burst(r.Center, c, 12, 2.2f, 0.07f, 0.4f, GlowFx.Hdr(c, 0.4f), drag: 3f, shape: kind == DotKind.Frost ? GlowShape.Star : GlowShape.Dot);
        }

        /// <summary>Mất máu vì độc / chảy máu / băng giá (mỗi 0,5 giây): nháy nhẹ.</summary>
        public void DotTick(int victim, DotKind kind)
        {
            FighterRig r = Rig(victim);
            Color c = kind == DotKind.Poison ? new Color(0.55f, 2.4f, 0.35f) : kind == DotKind.Frost ? new Color(1.6f, 2.4f, 3f) : new Color(2.2f, 0.15f, 0.15f);
            _g.Flash(r.Center, GlowFx.Hdr(c, 0.35f), 0.7f * r.BodyScale, 0.1f);
        }

        /// <summary>Thú đã trưởng thành (Adult+): vài hạt của hệ lơ lửng quanh người (lửa, bong bóng, sao, lóe thép, khói tím).</summary>
        private void IdleMotes(int side, FighterRig r, BattleElement e, float dt)
        {
            for (int n = Rate(ref _idleAcc[side], 5f, dt); n > 0; n--)
            {
                ElementPalette pal = ElementPalette.Of(e);
                Vector3 at = r.Center + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.4f, 0.3f), Random.Range(-0.35f, 0.1f)) * r.BodyScale;
                switch (e)
                {
                    case BattleElement.Fire:
                        _g.Emit(new Glow { Pos = at, Vel = new Vector3(0f, 0.6f, 0f), Color = pal.Main, EndColor = pal.Edge, Size = 0.06f, EndSize = 0f, Life = 0.9f, FadeIn = 0.2f });
                        break;
                    case BattleElement.Water:
                        _g.Emit(new Glow { Pos = at, Vel = new Vector3(0f, 0.35f, 0f), Color = GlowFx.Hdr(pal.Core, 0.6f), Size = 0.05f, EndSize = 0.09f, Life = 1f, FadeIn = 0.2f, Shape = GlowShape.Ring });
                        break;
                    case BattleElement.Light:
                        _g.Twinkle(at, GlowFx.Hdr(pal.Core, 0.6f), 0.16f, 0.6f);
                        break;
                    case BattleElement.Steel:
                        _g.Twinkle(at, GlowFx.Hdr(pal.Core, 0.55f), 0.13f, 0.4f, 0f);
                        break;
                    case BattleElement.Shadow:
                        _g.Emit(new Glow { Pos = at, Vel = new Vector3(0f, 0.25f, 0f), Color = GlowFx.Hdr(pal.Main, 0.5f), Size = 0.16f, EndSize = 0.05f, Life = 0.9f, FadeIn = 0.3f, Drag = 0.5f, Opacity = 0.5f });
                        break;
                }
            }
        }

        // ================================================================== dụng cụ vẽ chung

        private ElementPalette GuardPal(int side)
        {
            BattleKit kit = KitOf(side);
            return kit.ElementGuard ? ElementPalette.Of(kit.Element) : ElementPalette.Plain;
        }

        /// <summary>Tâm khiên: trước ngực, lệch về phía đối thủ.</summary>
        private Vector3 ShieldCenter(int side)
        {
            FighterRig r = Rig(side);
            return r.Center + new Vector3(0.12f * r.Facing, 0f, -0.05f) * r.BodyScale;
        }

        /// <summary>Chỗ đòn chạm khiên của `defender`: trước người, về phía kẻ tấn công.</summary>
        private Vector3 Front(int defender)
        {
            FighterRig d = Rig(defender);
            return d.Center + new Vector3(0.45f * d.Facing, 0f, -0.05f) * d.BodyScale;
        }

        private Vector3 ContactPoint(int attacker, FxContact kind) =>
            kind == FxContact.Hit ? Rig(1 - attacker).Center + Jitter(0.06f) : Front(1 - attacker);

        private float FloorY => _floorY;

        private static Vector3 Jitter(float r) => GlowFx.RandomDirection() * (r * Random.Range(0.2f, 1f));

        private static int Rate(ref float acc, float perSecond, float dt)
        {
            acc += perSecond * dt;
            int n = (int)acc;
            acc -= n;
            return n > 12 ? 12 : n;
        }

        private static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float t)
        {
            float u = 1f - t;
            return a * (u * u) + b * (2f * u * t) + c * (t * t);
        }

        private static float Smooth(float t) => t * t * (3f - 2f * t);

        /// <summary>Quả cầu năng lượng: quầng ngoài + thân + lõi sáng (vẽ ngay frame này).</summary>
        private void Orb(Vector3 at, float radius, ElementPalette pal, float flicker = 0f)
        {
            float k = 1f + flicker * Mathf.Sin(_clock * 43f);
            _g.Draw(new Glow { Pos = at, Size = radius * 3f * k, Color = GlowFx.Hdr(pal.Edge, 0.5f), Opacity = pal.Body * 0.7f });
            _g.Draw(new Glow { Pos = at, Size = radius * 1.9f * k, Color = pal.Main, Opacity = pal.Body * 0.6f });
            _g.Draw(new Glow { Pos = at, Size = radius * 1f, Color = pal.Core });
        }

        /// <summary>Nổ: chớp sáng + vòng loang + mảnh văng + tia lửa (+ vòng trên đất).</summary>
        private void Explode(Vector3 at, ElementPalette pal, float scale, bool ground, float gravity = -1.2f)
        {
            _g.Flash(at, pal.Core, 0.9f * scale, 0.12f);
            _g.Flash(at, GlowFx.Hdr(pal.Main, 0.7f), 1.7f * scale, 0.2f);
            _g.Ring(at, pal.Main, 0.2f * scale, 1.5f * scale, 0.3f);
            _g.Burst(at, pal.Main, Mathf.RoundToInt(14 * scale), 3.2f * scale, 0.26f * scale, 0.5f, GlowFx.Hdr(pal.Edge, 0.5f), gravity, 3f, opacity: pal.Body);
            _g.Burst(at, pal.Core, Mathf.RoundToInt(10 * scale), 5.5f * scale, 0.05f, 0.35f, pal.Edge, 6f, 1.2f, true);
            if (ground) _g.Ring(new Vector3(at.x, FloorY + 0.03f, at.z), pal.Main, 0.3f, 2.2f * scale, 0.45f, true);
        }

        /// <summary>Bóng mờ hình con thú (phân thân / né): chùm hạt hình bầu dục + 2 mắt sáng.</summary>
        private void Afterimage(Vector3 at, float facing, ElementPalette pal, float scale)
        {
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2f;
                Vector3 p = at + Circle(a, 0.32f, 0.24f) * scale;
                _g.Emit(new Glow { Pos = p, Vel = (p - at) * 0.8f, Color = GlowFx.Hdr(pal.Main, 0.8f), EndColor = GlowFx.Hdr(pal.Edge, 0.3f), Size = 0.26f * scale, EndSize = 0.08f, Life = 0.38f, Drag = 2f, Opacity = pal.Body * 0.8f });
            }
            _g.Emit(new Glow { Pos = at, Color = GlowFx.Hdr(pal.Main, 0.35f), Size = 0.75f * scale, EndSize = 0.9f * scale, Life = 0.35f, Opacity = pal.Body * 0.5f });
            for (int j = -1; j <= 1; j += 2)
                _g.Emit(new Glow { Pos = at + (new Vector3(0.16f * facing, 0.1f, 0f) + _right * (0.06f * j) - _fwd * 0.1f) * scale, Color = pal.Core, Size = 0.09f * scale, EndSize = 0.05f, Life = 0.35f });
        }

        /// <summary>Hiệu ứng chạm chung: cắn (2 vệt răng), húc (chớp + sóng đất), xoay (2 vệt chéo), bị đỡ (gợn khiên), bị phản (sao vàng).</summary>
        private void GenericImpact(int attacker, SkillLook look, FxContact kind, bool crit, ElementPalette pal)
        {
            FighterRig foe = Rig(1 - attacker);
            Vector3 at = ContactPoint(attacker, kind);
            float f = Rig(attacker).Facing;
            if (kind == FxContact.Parried)
            {
                _g.Twinkle(at, Gold, 1.3f, 0.35f, 140f);
                _g.Ring(at, Gold, 0.3f, 1.4f, 0.3f);
                _g.Burst(at, Gold, 14, 4.5f, 0.06f, 0.4f, GlowFx.Hdr(Gold, 0.4f), 5f, 1.5f, true);
                return;
            }
            if (kind == FxContact.Blocked)
            {
                ElementPalette g = GuardPal(1 - attacker);
                _g.Ring(at, g.Main, 0.55f, 1.15f, 0.22f);
                _g.Flash(at, GlowFx.Hdr(g.Core, 0.7f), 0.35f, 0.1f);
                _g.Burst(at, g.Core, 8, 3.5f, 0.05f, 0.3f, g.Edge, 6f, 1.5f, true);
                return;
            }
            Color tint = crit ? Gold : pal.Core;
            switch (look)
            {
                case SkillLook.Headbutt:
                    _g.Flash(at, GlowFx.Hdr(tint, 0.9f), 0.75f, 0.12f);
                    _g.Ring(at, pal.Main, 0.2f, 1.25f, 0.28f);
                    _g.Ring(new Vector3(foe.transform.position.x, FloorY + 0.03f, foe.transform.position.z), GlowFx.Hdr(pal.Main, 0.7f), 0.3f, 1.7f, 0.4f, true);
                    _g.Burst(at, tint, crit ? 18 : 12, 5f, 0.055f, 0.38f, pal.Edge, 7f, 1.2f, true);
                    break;
                case SkillLook.Spin:
                    _g.Ring(at, pal.Main, 0.3f, 1.4f, 0.3f);
                    _g.Beam(at - _right * 0.42f + _up * 0.3f, at + _right * 0.42f - _up * 0.3f, tint, 0.1f, 0.2f);
                    _g.Beam(at - _right * 0.42f - _up * 0.3f, at + _right * 0.42f + _up * 0.3f, tint, 0.1f, 0.2f);
                    _g.Burst(at, tint, 12, 4.5f, 0.05f, 0.35f, pal.Main, 6f, 1.2f, true);
                    break;
                default:   // cắn: 2 vệt răng trên / dưới khép vào
                {
                    Vector3 across = _right * (0.28f * f);   // 2 hàm răng khép theo chiều ngang màn hình
                    _g.Beam(at - across + new Vector3(0f, 0.2f, 0f), at + across + new Vector3(0f, 0.08f, 0f), GlowFx.Hdr(tint, 0.9f), 0.08f, 0.15f);
                    _g.Beam(at - across + new Vector3(0f, -0.17f, 0f), at + across + new Vector3(0f, -0.06f, 0f), GlowFx.Hdr(tint, 0.9f), 0.08f, 0.15f);
                    _g.Flash(at, GlowFx.Hdr(tint, 0.6f), crit ? 0.6f : 0.38f, 0.1f);
                    _g.Burst(at, tint, crit ? 14 : 7, 4f, 0.045f, 0.3f, pal.Main, 6f, 1.5f, true);
                    break;
                }
            }
            if (crit) _g.Twinkle(at + Vector3.up * 0.1f, Gold, 1f, 0.3f);
        }

        // ================================================================== các chiêu

        private Act MakeAct(SkillLook look)
        {
            Act species = MakeSpeciesAct(look);   // Phase 20.4: chiêu riêng theo loài (vuốt, vồ, gầm, lông vũ, nanh, siết, ánh mắt, quét đuôi, hào quang)
            if (species != null) return species;
            switch (look)
            {
                case SkillLook.Fireball:
                case SkillLook.Bubble:
                    return new ProjectileAct();
                case SkillLook.Spikes:
                    return new SpikesAct();
                case SkillLook.FireBreath:
                case SkillLook.WaterJet:
                case SkillLook.BreathStream:
                    return new StreamAct();
                case SkillLook.Ray:
                    return new RayAct();
                case SkillLook.WingGust:
                    return new TornadoAct();
                case SkillLook.Pillar:
                case SkillLook.Judgement:
                case SkillLook.Heaven:
                    return new PillarAct();
                case SkillLook.Meteor:
                case SkillLook.MeteorRain:
                    return new MeteorAct();
                case SkillLook.Tsunami:
                case SkillLook.Deluge:
                    return new WaveAct();
                case SkillLook.Hammer:
                    return new HammerAct();
                case SkillLook.Clones:
                    return new ClonesAct();
                case SkillLook.BlackHole:
                case SkillLook.Abyss:
                    return new VortexAct();
                case SkillLook.FireTornado:
                case SkillLook.WaterVortex:
                case SkillLook.ShadowTornado:
                    return new TornadoAct();
                case SkillLook.Prism:
                    return new PrismAct();
                case SkillLook.SpinShield:
                    return new SpinShieldAct();
                case SkillLook.DiveStrike:
                    return new DiveAct();
                default:   // cắn, húc, xoay, bổ nhào, vuốt bóng, pháo đài thép
                    return new DashAct();
            }
        }

        /// <summary>1 chiêu đang chạy: tụ lực trong lúc lấy đà, bay / phun / rơi tới đối thủ, nổ khi có sự kiện chạm.</summary>
        private abstract class Act
        {
            public SkillFx Fx;
            public int Side;
            public SkillLook Look;
            public MoveKind Move;
            public float Windup, T, Gap;
            public int Hits = 1;
            public ElementPalette Pal;
            public bool Landed, Done;
            public float EndIn = -1f;
            public float MaxLife = 4f;

            protected GlowFx G => Fx._g;
            protected FighterRig Me => Fx._rigs[Side];
            protected FighterRig Foe => Fx._rigs[1 - Side];
            protected float F => Me.Facing;

            /// <summary>Tiến độ lấy đà 0..1 (1 = đúng lúc luật tính đòn chạm).</summary>
            protected float P => Mathf.Clamp01(T / Windup);

            /// <summary>Chỗ chiêu đang tụ (để tắt phụt khi bị cắt đòn).</summary>
            public virtual Vector3 Origin() => Me.Mouth;

            public virtual void Begin() { }

            public abstract void Tick(float dt);

            public virtual void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                Fx.GenericImpact(Side, Look, kind, crit, Pal);
                Finish(index);
            }

            /// <summary>Đòn cuối (hoặc bị đỡ / phản) => hết chiêu sau 1 chút.</summary>
            protected void Finish(int index, float after = 0.3f)
            {
                if (index >= Hits - 1) StopIn(after);
            }

            protected void StopIn(float after)
            {
                if (EndIn < 0f || after < EndIn) EndIn = after;
            }

            public virtual void Cancel() => StopIn(0f);

            public virtual void Dispose() { }

            /// <summary>Tụ lực ở 1 điểm: hạt sáng từ xung quanh bị hút vào.</summary>
            protected void Gather(Vector3 at, ElementPalette pal, float perSecond, float radius, float dt, ref float acc)
            {
                for (int n = Rate(ref acc, perSecond, dt); n > 0; n--)
                {
                    Vector3 dir = GlowFx.RandomDirection();
                    G.Emit(new Glow
                    {
                        Pos = at + dir * radius, Vel = dir * (-radius / 0.22f), Color = GlowFx.Hdr(pal.Main, 0.8f), EndColor = pal.Core,
                        Size = 0.05f, EndSize = 0.1f, Life = 0.22f, FadeIn = 0.3f,
                    });
                }
            }
        }

        /// <summary>Cắn / húc / xoay / bổ nhào / vuốt bóng / pháo đài thép: lao vào người — vệt lướt theo thân, tụ lực trước khi lao.</summary>
        private sealed class DashAct : Act
        {
            private float _acc, _acc2;

            public override Vector3 Origin() => Me.Center;

            public override void Tick(float dt)
            {
                if (Landed) return;
                float p = P;
                switch (Look)
                {
                    case SkillLook.Claw:   // vuốt bóng: khói tím tụ ở chân trước, lao tới để lại vệt tím
                        if (p < 0.5f) Gather(Me.Center + new Vector3(0.3f * F, -0.12f, -0.1f), ElementPalette.Shadow, 40f, 0.45f, dt, ref _acc);
                        else Trail(ElementPalette.Shadow, 0.32f, dt);
                        break;
                    case SkillLook.Fortress:
                    case SkillLook.Citadel:   // pháo đài / thành trì thép: thân bọc giáp, tụ lực rồi bổ xuống
                    case SkillLook.Dive:
                        if (p < 0.6f) Gather(Me.Center, Look == SkillLook.Dive ? ElementPalette.Rage : Pal, 55f, 0.9f, dt, ref _acc);
                        else Trail(Look == SkillLook.Dive ? ElementPalette.Rage : Pal, 0.4f, dt);
                        break;
                    case SkillLook.Spin:
                        if (p > 0.2f)
                            for (int n = Rate(ref _acc2, 50f, dt); n > 0; n--)
                            {
                                float a = Fx._clock * 18f + n;
                                G.Emit(new Glow
                                {
                                    Pos = Me.Center + Circle(a, 0.42f, 0.3f), Color = Pal.Main, EndColor = GlowFx.Hdr(Pal.Edge, 0.4f),
                                    Size = 0.14f, EndSize = 0f, Life = 0.22f,
                                });
                            }
                        break;
                    default:   // cắn, húc: vệt mờ khi lao
                        if (p > 0.35f) Trail(Pal, Look == SkillLook.Headbutt ? 0.3f : 0.22f, dt);
                        break;
                }
            }

            private void Trail(ElementPalette pal, float size, float dt)
            {
                for (int n = Rate(ref _acc2, 45f, dt); n > 0; n--)
                    G.Emit(new Glow
                    {
                        Pos = Me.Center + Jitter(0.12f), Color = GlowFx.Hdr(pal.Main, 0.55f), EndColor = GlowFx.Hdr(pal.Edge, 0.2f),
                        Size = size, EndSize = 0f, Life = 0.2f, Opacity = pal.Body * 0.6f,
                    });
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                Vector3 at = Fx.ContactPoint(Side, kind);
                if (kind == FxContact.Hit && Look == SkillLook.Claw)   // 3 vệt móng tím song song
                {
                    float w = crit ? 0.15f : 0.11f;
                    Vector3 dir = _right * (0.6f * F) - _up * 0.8f, n = (_right * 0.8f + _up * (0.6f * F)) * 0.14f;
                    for (int k = -1; k <= 1; k++)
                    {
                        Vector3 o = n * k;
                        G.Beam(at - dir * 0.45f + o, at + dir * 0.45f + o, ElementPalette.Shadow.Main, w, 0.24f);
                        G.Beam(at - dir * 0.4f + o, at + dir * 0.4f + o, crit ? Gold : ElementPalette.Shadow.Core, w * 0.35f, 0.18f);
                    }
                    G.Burst(at, ElementPalette.Shadow.Core, 10, 4f, 0.05f, 0.32f, ElementPalette.Shadow.Edge, 5f, 1.5f, true);
                    if (crit) G.Twinkle(at, Gold, 1.1f, 0.3f);
                }
                else if (kind == FxContact.Hit && (Look == SkillLook.Fortress || Look == SkillLook.Citadel || Look == SkillLook.Dive))
                {
                    bool steel = Look != SkillLook.Dive;
                    ElementPalette pal = steel ? ElementPalette.Steel : ElementPalette.Rage;
                    Fx.Explode(at, pal, Look == SkillLook.Citadel ? 1.7f : 1.45f, true, steel ? 6f : -1.2f);
                    if (steel) Fx.SteelSpikes(Foe.transform.position, Look == SkillLook.Citadel ? 9 : 6);
                    Fx.Shake?.Invoke(0.12f);
                }
                else Fx.GenericImpact(Side, Look, kind, crit, Pal);
                Finish(index);
            }
        }

        /// <summary>Cầu lửa / bóng nước: tụ ở miệng, bay vòng cung tới, nổ / vỡ khi chạm.</summary>
        private sealed class ProjectileAct : Act
        {
            private float _release, _acc, _acc2;
            private Vector3 _pos, _prev;

            public override void Begin()
            {
                _release = SkillLooks.ReleaseOf(Look);
                _pos = _prev = Me.Mouth;
            }

            public override Vector3 Origin() => _pos;

            public override void Tick(float dt)
            {
                if (Landed) return;
                Vector3 from = Me.Mouth, to = Foe.Center;
                float p = P;
                bool bubble = Look == SkillLook.Bubble;
                if (p < _release)   // tụ ở miệng
                {
                    float c = p / _release;
                    _pos = from;
                    if (bubble) Bubble(_pos, 0.06f + 0.16f * c);
                    else
                    {
                        Fx.Orb(_pos, 0.04f + 0.1f * c, Pal, 0.1f);
                        Gather(_pos, Pal, 45f, 0.5f, dt, ref _acc);
                    }
                    return;
                }
                float q = Mathf.Clamp01((p - _release) / (1f - _release));
                Vector3 mid = (from + to) * 0.5f + Vector3.up * (bubble ? 0.3f : 0.2f);
                _prev = _pos;
                _pos = Bezier(from, mid, to, q);
                if (bubble)
                {
                    _pos += Vector3.up * (Mathf.Sin(T * 14f) * 0.04f);
                    Bubble(_pos, 0.22f * (1f + Mathf.Sin(T * 22f) * 0.05f));
                    for (int n = Rate(ref _acc2, 16f, dt); n > 0; n--)   // bong bóng nhỏ bay theo
                        G.Emit(new Glow
                        {
                            Pos = Vector3.Lerp(_prev, _pos, Random.value) + Jitter(0.12f), Vel = new Vector3(0f, Random.Range(0.3f, 0.7f), 0f), Color = GlowFx.Hdr(Pal.Core, 0.7f),
                            Size = Random.Range(0.05f, 0.1f), EndSize = 0.03f, Life = 0.5f, Shape = GlowShape.Ring, Opacity = 0.2f,
                        });
                }
                else
                {
                    Vector3 tail = Bezier(from, mid, to, Mathf.Max(0f, q - 0.22f));   // đuôi sao chổi: 1 dải sáng bám theo đường bay
                    G.Draw(new Glow { Pos = (tail + _pos) * 0.5f, Axis = _pos - tail, Size = 0.24f, Color = Pal.Main, Shape = GlowShape.Streak, Facing = GlowFacing.Axis, Opacity = Pal.Body * 0.8f });
                    G.Draw(new Glow { Pos = (tail + _pos) * 0.5f, Axis = _pos - tail, Size = 0.09f, Color = Pal.Core, Shape = GlowShape.Streak, Facing = GlowFacing.Axis });
                    Fx.Orb(_pos, 0.15f, Pal, 0.15f);
                    for (int n = Rate(ref _acc2, 110f, dt); n > 0; n--)   // đuôi lửa liền 1 dải (rải dọc quãng vừa bay)
                        G.Emit(new Glow
                        {
                            Pos = Vector3.Lerp(_prev, _pos, Random.value) + Jitter(0.06f), Vel = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.2f, 0.8f), 0f),
                            Color = Pal.Main, EndColor = GlowFx.Hdr(Pal.Edge, 0.5f), Size = Random.Range(0.16f, 0.26f), EndSize = 0f,
                            Life = Random.Range(0.22f, 0.36f), Gravity = -1.2f, Opacity = Pal.Body,
                        });
                }
            }

            private void Bubble(Vector3 at, float r)
            {
                G.Draw(new Glow { Pos = at, Size = r * 2.2f, Color = GlowFx.Hdr(Pal.Main, 0.95f), Shape = GlowShape.Ring, Opacity = 0.45f });
                G.Draw(new Glow { Pos = at, Size = r * 2f, Color = GlowFx.Hdr(Pal.Edge, 0.3f), Opacity = 0.25f });
                G.Draw(new Glow { Pos = at + new Vector3(-0.35f, 0.38f, -0.05f) * r, Size = r * 0.9f, Color = Pal.Core, Shape = GlowShape.Star });
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                Vector3 at = kind == FxContact.Hit ? Foe.Center : Fx.Front(1 - Side);
                float scale = kind == FxContact.Hit ? 1f : 0.65f;
                if (Look == SkillLook.Bubble)   // bong bóng vỡ: vòng nước + giọt nước rơi
                {
                    G.Ring(at, Pal.Core, 0.45f, 1.1f * scale, 0.18f);
                    G.Burst(at, Pal.Core, Mathf.RoundToInt(18 * scale), 2.8f, 0.08f, 0.6f, Pal.Main, 9f, 0.6f, opacity: 0.35f);
                    G.Burst(at, Pal.Main, 8, 4f, 0.04f, 0.35f, Pal.Edge, 9f, 0.8f, true);
                }
                else Fx.Explode(at, Pal, scale, false);
                if (kind == FxContact.Parried) G.Burst(at, Gold, 8, 3f, 0.05f, 0.3f, null, 4f, 1.5f, true);
                if (crit) G.Twinkle(at, Gold, 1f, 0.3f);
                Finish(index, 0f);
            }
        }

        /// <summary>Đinh thép: 3 mũi thép hiện sau lưng rồi lần lượt phóng tới, tóe lửa khi cắm vào.</summary>
        private sealed class SpikesAct : Act
        {
            private const int Count = 3;
            private readonly bool[] _arrived = new bool[Count];
            private bool _blocked;

            private Vector3 Start(int i) => Me.Center + new Vector3(-0.12f * F, 0.32f + 0.14f * i, 0.12f * (i - 1)) * Me.BodyScale;

            private Vector3 End(int i) => (_blocked ? Fx.Front(1 - Side) : Foe.Center) + new Vector3(0f, 0.08f * (i - 1), 0.06f * (i - 1));

            public override Vector3 Origin() => Start(1);

            public override void Tick(float dt)
            {
                float p = P;
                for (int i = 0; i < Count; i++)
                {
                    float go = 0.45f + 0.12f * i, arrive = 0.82f + 0.09f * i;   // mũi cuối tới đúng lúc luật tính trúng (p = 1)
                    if (_arrived[i]) continue;
                    Vector3 a = Start(i), b = End(i), dir = b - a;
                    if (p < go)   // hiện dần sau lưng, chĩa về đối thủ
                    {
                        float c = Mathf.Clamp01(p / go);
                        G.Draw(new Glow { Pos = a, Vel = dir, Size = 0.09f * c, Stretch = 5f, Color = Pal.Core, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity });
                        continue;
                    }
                    float q = Mathf.Clamp01((p - go) / (arrive - go));
                    Vector3 at = Vector3.Lerp(a, b, q * q);
                    G.Draw(new Glow { Pos = at, Vel = dir, Size = 0.1f, Stretch = 6f, Color = Pal.Core, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity });
                    G.Draw(new Glow { Pos = at, Size = 0.3f, Color = GlowFx.Hdr(Pal.Main, 0.4f) });
                    if (q >= 1f && (i < Count - 1 || Landed)) Arrive(i, at);
                }
                if (Landed && _arrived[Count - 1]) StopIn(0.1f);
            }

            private void Arrive(int i, Vector3 at)
            {
                _arrived[i] = true;
                G.Flash(at, Pal.Core, 0.4f, 0.08f);
                G.Burst(at, Pal.Edge, 9, 4.5f, 0.045f, 0.35f, GlowFx.Hdr(Pal.Edge, 0.4f), 9f, 1f, true);   // tóe lửa kim loại
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                _blocked = kind != FxContact.Hit;
                if (kind == FxContact.Parried) Fx.GenericImpact(Side, Look, kind, crit, Pal);
                if (crit) G.Twinkle(Foe.Center, Gold, 1f, 0.3f);
                if (!_arrived[Count - 1]) Arrive(Count - 1, End(Count - 1));
                StopIn(0.15f);
            }
        }

        /// <summary>Phun lửa (5 luồng) / vòi rồng nước: dòng hạt phun liên tục từ miệng tới đối thủ.</summary>
        private sealed class StreamAct : Act
        {
            private float _start, _stop, _acc, _acc2, _acc3;

            public override void Begin()
            {
                _start = Windup * SkillLooks.ReleaseOf(Look);
                _stop = Windup + (Hits - 1) * Gap + (Look == SkillLook.FireBreath ? 0.12f : 0.22f);
                MaxLife = _stop + 1f;
            }

            public override void Tick(float dt)
            {
                Vector3 from = Me.Mouth, to = Foe.Center;
                bool fire = Look == SkillLook.FireBreath;
                if (T < _start)   // tụ: lửa / nước xoáy vào miệng
                {
                    float c = T / _start;
                    Fx.Orb(from, 0.04f + 0.08f * c, Pal, 0.2f);
                    Gather(from, Pal, 50f, 0.45f, dt, ref _acc);
                    return;
                }
                if (T >= _stop || EndIn >= 0f) return;
                Vector3 d = to - from;
                float dist = d.magnitude;
                Vector3 dir = dist > 1e-4f ? d / dist : new Vector3(F, 0f, 0f);
                Fx.Orb(from, 0.1f, Pal, 0.25f);
                if (fire)
                {
                    for (int n = Rate(ref _acc2, 120f, dt); n > 0; n--)   // luồng lửa nở to dần khi bay xa
                    {
                        Vector3 v = (dir + GlowFx.RandomDirection() * 0.16f) * Random.Range(4.8f, 6f);
                        G.Emit(new Glow
                        {
                            Pos = from + Jitter(0.03f), Vel = v, Color = Pal.Main, EndColor = GlowFx.Hdr(Pal.Edge, 0.35f),
                            Size = 0.1f, EndSize = Random.Range(0.45f, 0.65f), Life = dist / 5.4f * Random.Range(0.85f, 1.2f), Gravity = -0.9f, Drag = 0.35f,
                            Opacity = Pal.Body,
                        });
                    }
                    for (int n = Rate(ref _acc3, 40f, dt); n > 0; n--)   // lõi lửa trắng vàng
                        G.Emit(new Glow
                        {
                            Pos = from, Vel = (dir + GlowFx.RandomDirection() * 0.06f) * 6.5f, Color = Pal.Core, EndColor = Pal.Main,
                            Size = 0.07f, EndSize = 0.22f, Life = dist / 6.5f * 0.8f,
                        });
                    G.Draw(new Glow { Pos = to, Size = 0.7f + 0.1f * Mathf.Sin(T * 40f), Color = GlowFx.Hdr(Pal.Main, 0.45f), Opacity = 0.2f });
                }
                else
                {
                    float w = 0.24f + 0.03f * Mathf.Sin(T * 50f);   // cột nước: vỏ xanh + lõi trắng + bọt chạy dọc
                    G.Draw(new Glow { Pos = (from + to) * 0.5f, Axis = to - from, Size = w, Color = Pal.Main, Shape = GlowShape.Streak, Facing = GlowFacing.Axis, Opacity = 0.5f });
                    G.Draw(new Glow { Pos = (from + to) * 0.5f, Axis = to - from, Size = w * 0.4f, Color = Pal.Core, Shape = GlowShape.Streak, Facing = GlowFacing.Axis });
                    for (int n = Rate(ref _acc2, 60f, dt); n > 0; n--)
                        G.Emit(new Glow
                        {
                            Pos = from + Jitter(0.05f), Vel = dir * 7f, Color = Pal.Core, EndColor = Pal.Main,
                            Size = Random.Range(0.08f, 0.14f), EndSize = 0.05f, Life = dist / 7f,
                        });
                    for (int n = Rate(ref _acc3, 50f, dt); n > 0; n--)   // nước bắn tung tóe ở chỗ chạm
                        G.Emit(new Glow
                        {
                            Pos = to + Jitter(0.1f), Vel = -dir * Random.Range(1f, 2.5f) + new Vector3(0f, Random.Range(1.5f, 3f), Random.Range(-0.8f, 0.8f)),
                            Color = Pal.Core, EndColor = Pal.Main, Size = 0.07f, EndSize = 0.03f, Life = 0.5f, Gravity = 9f, Opacity = 0.3f,
                        });
                }
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                Vector3 at = Fx.ContactPoint(Side, kind);
                if (Look == SkillLook.FireBreath)
                {
                    G.Flash(at, GlowFx.Hdr(Pal.Main, 0.8f), 0.5f, 0.1f);
                    G.Burst(at, Pal.Core, 6, 3f, 0.05f, 0.3f, Pal.Edge, -1f, 2f, true);
                }
                else
                {
                    G.Ring(at, Pal.Core, 0.3f, 1.3f, 0.25f);
                    G.Burst(at, Pal.Core, 22, 3.2f, 0.08f, 0.6f, Pal.Main, 9f, 0.6f, opacity: 0.35f);
                }
                if (kind == FxContact.Parried) Fx.GenericImpact(Side, Look, kind, crit, Pal);
                if (crit) G.Twinkle(at, Gold, 0.9f, 0.3f);
                // bị đỡ thì luật vẫn cho các luồng sau phun tiếp; bị phản đòn mới tắt hẳn
                if (kind == FxContact.Parried) StopIn(0f);
                else if (index >= Hits - 1) StopIn(0.12f);
            }
        }

        /// <summary>Tia sáng: ánh sáng tụ ở miệng rồi 1 tia vàng trắng bắn thẳng (không phản đòn được).</summary>
        private sealed class RayAct : Act
        {
            private float _acc, _acc2;
            private bool _short;

            public override void Tick(float dt)
            {
                Vector3 from = Me.Mouth;
                Vector3 to = _short ? Fx.Front(1 - Side) : Foe.Center;
                float p = P, release = SkillLooks.ReleaseOf(Look);
                if (p < release)
                {
                    float c = p / release;
                    Fx.Orb(from, 0.04f + 0.09f * c, Pal, 0.1f);
                    G.Draw(new Glow { Pos = from, Size = 0.9f * (1f - c) + 0.2f, Color = GlowFx.Hdr(Pal.Main, 0.6f * c), Shape = GlowShape.Ring });
                    for (int n = Rate(ref _acc, 30f, dt); n > 0; n--)
                    {
                        Vector3 dir = GlowFx.RandomDirection();
                        G.Emit(new Glow { Pos = from + dir * 0.45f, Vel = dir * -2f, Color = Pal.Core, Size = 0.12f, EndSize = 0.04f, Life = 0.22f, Shape = GlowShape.Star });
                    }
                    return;
                }
                if (T > Windup + 0.15f) return;
                float w = 0.2f + 0.04f * Mathf.Sin(T * 70f);
                G.Draw(new Glow { Pos = (from + to) * 0.5f, Axis = to - from, Size = w, Color = Pal.Main, Shape = GlowShape.Streak, Facing = GlowFacing.Axis, Opacity = 0.3f });
                G.Draw(new Glow { Pos = (from + to) * 0.5f, Axis = to - from, Size = w * 0.35f, Color = Pal.Core, Shape = GlowShape.Streak, Facing = GlowFacing.Axis });
                Fx.Orb(from, 0.12f, Pal);
                for (int n = Rate(ref _acc2, 50f, dt); n > 0; n--)
                    G.Emit(new Glow { Pos = Vector3.Lerp(from, to, Random.value) + Jitter(0.08f), Color = Pal.Core, Size = 0.1f, EndSize = 0f, Life = 0.2f, Shape = GlowShape.Star, Angle = Random.Range(0f, 90f) });
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                _short = kind != FxContact.Hit;
                Vector3 at = Fx.ContactPoint(Side, kind);
                G.Beam(Me.Mouth, at, Pal.Core, 0.3f, 0.22f);
                G.Twinkle(at, Pal.Core, 1.2f, 0.35f);
                G.Flash(at, Pal.Core, 0.7f, 0.1f);
                G.Burst(at, Pal.Core, 12, 4.5f, 0.05f, 0.35f, Pal.Main, 3f, 1.5f, true);
                if (crit) G.Twinkle(at, Gold, 1f, 0.3f);
                StopIn(0.18f);
            }
        }

        /// <summary>
        /// Cột sáng (vòng vàng báo trước dưới chân đối thủ rồi cột sáng giáng xuống) / Phán quyết + Thiên quang
        /// (vầng hào quang trên đầu, mưa giáo ánh sáng rồi cột sáng khổng lồ).
        /// </summary>
        private sealed class PillarAct : Act
        {
            private float _acc, _acc2;
            private readonly List<float> _spearAt = new List<float>();
            private readonly List<float> _spearX = new List<float>();
            private int _spearNext;

            private bool Ultimate => Look != SkillLook.Pillar;

            public override void Begin()
            {
                if (!Ultimate) return;
                int n = Look == SkillLook.Heaven ? 9 : 5;
                for (int i = 0; i < n; i++)
                {
                    _spearAt.Add(Windup * (0.5f + 0.42f * i / n));   // mỗi cây giáo cắm xuống ở mốc này
                    _spearX.Add(Random.Range(-0.6f, 0.6f));
                }
            }

            public override Vector3 Origin() => Ultimate ? Me.Center + Vector3.up * 0.7f : Ground();

            private Vector3 Ground() => new Vector3(Foe.transform.position.x, Fx.FloorY + 0.03f, Foe.transform.position.z);

            public override void Tick(float dt)
            {
                float p = P;
                Vector3 ground = Ground();
                if (Ultimate && p < 0.6f)   // hào quang trên đầu + ánh sáng tụ vào người
                {
                    Vector3 halo = Me.Center + Vector3.up * (0.7f * Me.BodyScale);
                    G.Draw(new Glow { Pos = halo, Size = 0.75f, Color = GlowFx.Hdr(Pal.Main, 0.9f), Shape = GlowShape.Ring, Angle = T * 90f });
                    G.Draw(new Glow { Pos = halo, Size = 0.55f, Color = GlowFx.Hdr(Pal.Core, 0.5f), Shape = GlowShape.Star, Angle = -T * 60f });
                    Gather(Me.Center, Pal, 50f, 0.9f, dt, ref _acc);
                }
                if (!Landed && p >= (Ultimate ? 0.35f : 0f))   // vòng báo trước dưới chân đối thủ
                {
                    float c = Mathf.Clamp01(p / 0.8f);
                    G.Draw(new Glow { Pos = ground, Size = (Ultimate ? 1.6f : 1.15f) * (1.2f - 0.2f * c), Color = GlowFx.Hdr(Pal.Main, 0.35f + 0.6f * c), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Angle = T * 70f });
                    for (int n = Rate(ref _acc2, 25f, dt); n > 0; n--)
                    {
                        float a = Random.Range(0f, Mathf.PI * 2f);
                        G.Emit(new Glow
                        {
                            Pos = ground + new Vector3(Mathf.Cos(a) * 0.55f, 0.02f, Mathf.Sin(a) * 0.4f), Vel = new Vector3(0f, Random.Range(1.2f, 2.4f), 0f),
                            Color = Pal.Core, EndColor = Pal.Main, Size = 0.08f, EndSize = 0f, Life = 0.45f,
                        });
                    }
                }
                while (_spearNext < _spearAt.Count && T >= _spearAt[_spearNext] - 0.12f)   // giáo ánh sáng rơi (0,12 giây)
                {
                    float x = _spearX[_spearNext];
                    Vector3 top = ground + new Vector3(x - 0.4f * F, 3.6f, -0.1f), hit = ground + new Vector3(x * 0.4f, Random.Range(0.25f, 0.7f), 0f);
                    G.Emit(new Glow { Pos = top, Vel = (hit - top) / 0.12f, Color = Pal.Core, Size = 0.12f, Stretch = 9f, Life = 0.12f, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity });
                    G.Emit(new Glow { Pos = hit, Color = Pal.Core, Size = 0.1f, EndSize = 0.7f, Life = 0.16f, FadeIn = 0.6f, Shape = GlowShape.Star });
                    _spearNext++;
                }
                float beamFrom = Ultimate ? 0.9f : 0.82f;
                if (!Landed && p >= beamFrom)   // cột sáng giáng xuống
                {
                    float c = Mathf.Clamp01((p - beamFrom) / (1f - beamFrom));
                    Vector3 top = ground + Vector3.up * 3.6f;
                    float w = (Ultimate ? 1f : 0.7f) * c;
                    G.Draw(new Glow { Pos = (top + ground) * 0.5f, Axis = ground - top, Size = w, Color = GlowFx.Hdr(Pal.Main, 0.8f), Shape = GlowShape.Streak, Facing = GlowFacing.Axis, Opacity = 0.3f });
                    G.Draw(new Glow { Pos = (top + ground) * 0.5f, Axis = ground - top, Size = w * 0.35f, Color = Pal.Core, Shape = GlowShape.Streak, Facing = GlowFacing.Axis });
                }
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                Vector3 ground = Ground(), top = ground + Vector3.up * 3.6f;
                float big = Ultimate ? (Look == SkillLook.Heaven ? 1.5f : 1.25f) : 0.85f;
                G.Beam(top, ground, GlowFx.Hdr(Pal.Main, 0.9f), 1.1f * big, 0.4f);
                G.Beam(top, ground, Pal.Core, 0.4f * big, 0.32f);
                G.Ring(ground, Pal.Main, 0.4f, 2.4f * big, 0.45f, true);
                Vector3 at = Fx.ContactPoint(Side, kind);
                G.Flash(at, Pal.Core, 0.9f * big, 0.14f);
                for (int i = 0; i < (Ultimate ? 14 : 8); i++) G.Twinkle(at + Jitter(0.7f * big), Pal.Core, Random.Range(0.3f, 0.7f), 0.5f);
                G.Burst(at, Pal.Core, Mathf.RoundToInt(12 * big), 4f, 0.05f, 0.4f, Pal.Main, 2f, 1.5f, true);
                if (Ultimate) Fx.Shake?.Invoke(0.1f);
                if (crit) G.Twinkle(at, Gold, 1.2f, 0.3f);
                StopIn(0.2f);
            }
        }

        /// <summary>Thiên thạch (1 quả to) / mưa thiên thạch (3 quả, mỗi quả 1 đòn): rơi chéo từ trời xuống, nổ tung khi chạm.</summary>
        private sealed class MeteorAct : Act
        {
            private const float Fall = 0.42f;
            private float _acc, _acc2, _acc3;
            private bool[] _done;
            private Vector3[] _last;

            public override void Begin()
            {
                _done = new bool[Hits];
                _last = new Vector3[Hits];
                for (int k = 0; k < Hits; k++) _last[k] = Sky(k);
            }

            private float LandAt(int k) => Windup + k * Gap;

            private Vector3 Sky(int k) => Foe.Center + new Vector3((-1.5f + 0.35f * k) * F, 3.4f, 0.4f - 0.4f * k);

            private Vector3 Target(int k) => Foe.Center + new Vector3((0.15f * k - 0.15f) * (Hits > 1 ? 1f : 0f), -0.05f, 0f);

            public override Vector3 Origin() => Me.Center;

            public override void Tick(float dt)
            {
                if (T < Windup) Gather(Me.Center, Pal, 60f, 1f, dt, ref _acc);   // bay lên tụ lửa
                float radius = Hits > 1 ? 0.22f : 0.3f;
                for (int k = 0; k < Hits; k++)
                {
                    if (_done[k]) continue;
                    float start = LandAt(k) - Fall;
                    if (T < start) continue;
                    float q = Mathf.Clamp01((T - start) / Fall);
                    Vector3 a = Sky(k), b = Target(k);
                    Vector3 at = Vector3.Lerp(a, b, Mathf.Pow(q, 1.3f));
                    Vector3 prev = _last[k];
                    _last[k] = at;
                    Vector3 tail = Vector3.Lerp(a, b, Mathf.Pow(Mathf.Max(0f, q - 0.3f), 1.3f));   // đuôi sao chổi
                    G.Draw(new Glow { Pos = (tail + at) * 0.5f, Axis = at - tail, Size = radius * 1.7f, Color = Pal.Main, Shape = GlowShape.Streak, Facing = GlowFacing.Axis, Opacity = Pal.Body * 0.8f });
                    G.Draw(new Glow { Pos = (tail + at) * 0.5f, Axis = at - tail, Size = radius * 0.6f, Color = Pal.Core, Shape = GlowShape.Streak, Facing = GlowFacing.Axis });
                    Fx.Orb(at, radius, Pal, 0.12f);
                    Vector3 back = (a - b).normalized;
                    for (int n = Rate(ref _acc2, 120f, dt); n > 0; n--)   // đuôi lửa dài, liền 1 dải
                        G.Emit(new Glow
                        {
                            Pos = Vector3.Lerp(prev, at, Random.value) + Jitter(radius * 0.5f), Vel = back * Random.Range(1f, 2.5f) + Jitter(0.4f), Color = Pal.Main,
                            EndColor = GlowFx.Hdr(Pal.Edge, 0.4f), Size = radius * 1.6f, EndSize = 0f, Life = 0.4f, Gravity = -0.5f, Opacity = Pal.Body,
                        });
                    for (int n = Rate(ref _acc3, 20f, dt); n > 0; n--)
                        G.Emit(new Glow { Pos = at, Vel = back * 4f + Jitter(1.5f), Color = Pal.Core, Size = 0.05f, Stretch = 4f, Life = 0.3f, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity });
                    if (q >= 1f && T > LandAt(k) + 0.35f) Land(k, FxContact.Hit, false);   // không có sự kiện chạm (đã hết trận...): tự nổ
                }
            }

            private void Land(int k, FxContact kind, bool crit)
            {
                if (_done[k]) return;
                _done[k] = true;
                Vector3 at = kind == FxContact.Hit ? Target(k) : Fx.Front(1 - Side);
                Fx.Explode(at, Pal, Hits > 1 ? 1.05f : 1.6f, true);
                Fx.Shake?.Invoke(Hits > 1 ? 0.07f : 0.14f);
                if (crit) G.Twinkle(at, Gold, 1.2f, 0.3f);
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                int at = Mathf.Clamp(index, 0, Hits - 1);
                if (kind == FxContact.Parried)   // bị phản đòn: luật dừng các quả sau => nổ hết trên khiên
                {
                    for (int k = at; k < Hits; k++) Land(k, kind, crit);
                    Fx.GenericImpact(Side, Look, kind, crit, Pal);
                }
                else Land(at, kind, crit);   // trúng / bị đỡ: quả này nổ, các quả sau vẫn rơi tiếp
                bool all = true;
                foreach (bool d in _done) all &= d;
                if (all) StopIn(0.2f);
            }
        }

        /// <summary>Sóng thần / đại hồng thủy: nước dâng quanh chân rồi 1 con sóng cuộn dọc mặt đất ập vào đối thủ (+ mưa ở cấp 2).</summary>
        private sealed class WaveAct : Act
        {
            private float _acc, _acc2, _acc3, _ringT;

            private float Height => Look == SkillLook.Deluge ? 1.5f : 1.05f;

            public override Vector3 Origin() => Me.Center;

            public override void Tick(float dt)
            {
                if (Landed) return;
                float p = P;
                Vector3 meFeet = new Vector3(Me.transform.position.x, Fx.FloorY + 0.03f, Me.transform.position.z);
                if (p < 0.45f)   // nước dâng quanh chân
                {
                    if ((_ringT -= dt) <= 0f)
                    {
                        _ringT = 0.12f;
                        G.Ring(meFeet, Pal.Main, 0.4f, 1.6f, 0.4f, true);
                    }
                    for (int n = Rate(ref _acc, 40f, dt); n > 0; n--)
                        G.Emit(new Glow
                        {
                            Pos = meFeet + new Vector3(Random.Range(-0.5f, 0.5f), 0f, Random.Range(-0.4f, 0.4f)), Vel = new Vector3(0f, Random.Range(1.5f, 3f), 0f),
                            Color = Pal.Core, EndColor = Pal.Main, Size = 0.08f, EndSize = 0.03f, Life = 0.5f, Gravity = 6f,
                        });
                }
                if (Look == SkillLook.Deluge && p > 0.3f)   // mưa xối xả
                    for (int n = Rate(ref _acc3, 80f, dt); n > 0; n--)
                    {
                        float x = Mathf.Lerp(Me.transform.position.x, Foe.transform.position.x, Random.value) + Random.Range(-0.6f, 0.6f);
                        G.Emit(new Glow
                        {
                            Pos = new Vector3(x, Fx.FloorY + 3.4f, Foe.transform.position.z + Random.Range(-0.5f, 0.6f)), Vel = new Vector3(0.6f * F, -9f, 0f),
                            Color = GlowFx.Hdr(Pal.Core, 0.7f), Size = 0.035f, Stretch = 8f, Life = 0.4f, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity,
                        });
                    }
                if (p < 0.4f) return;
                float q = Smooth(Mathf.Clamp01((p - 0.4f) / 0.6f));   // ngọn sóng chạy từ chân mình tới đối thủ
                float crestX = Mathf.Lerp(Me.transform.position.x + 0.3f * F, Foe.transform.position.x, q);
                float h = Height * (0.45f + 0.55f * q);
                for (int n = Rate(ref _acc2, 130f, dt); n > 0; n--)
                {
                    float y = Random.Range(0f, h);
                    bool foam = y > h * 0.7f;
                    G.Emit(new Glow
                    {
                        Pos = new Vector3(crestX + Random.Range(-0.14f, 0.14f), Fx.FloorY + y, Foe.transform.position.z + Random.Range(-0.5f, 0.5f)),
                        Vel = new Vector3(2.2f * F, Random.Range(0.8f, 2.4f), 0f), Color = foam ? Pal.Core : Pal.Main, EndColor = Pal.Edge,
                        Size = Random.Range(0.15f, 0.32f), EndSize = 0.05f, Life = 0.45f, Gravity = 6f, Opacity = foam ? 0.25f : Pal.Body,
                    });
                }
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                Vector3 at = Fx.ContactPoint(Side, kind);
                float big = Look == SkillLook.Deluge ? 1.4f : 1.1f;
                G.Flash(at, GlowFx.Hdr(Pal.Core, 0.8f), 1.1f * big, 0.14f);
                G.Burst(at, Pal.Core, Mathf.RoundToInt(32 * big), 3.6f, 0.1f, 0.7f, Pal.Main, 9f, 0.5f, opacity: 0.4f);
                G.Burst(at, Pal.Main, 14, 5f, 0.05f, 0.4f, Pal.Edge, 9f, 0.6f, true);
                G.Ring(new Vector3(at.x, Fx.FloorY + 0.03f, at.z), Pal.Main, 0.4f, 2.4f * big, 0.5f, true);
                if (kind == FxContact.Parried) Fx.GenericImpact(Side, Look, kind, crit, Pal);
                Fx.Shake?.Invoke(0.1f);
                StopIn(0.25f);
            }
        }

        /// <summary>Búa thép: 1 cây búa thép khổng lồ hiện trên đầu đối thủ, giơ cao rồi giáng xuống (thân mình bọc giáp, không bị cắt ngang).</summary>
        private sealed class HammerAct : Act
        {
            private Transform _pivot;
            private Transform _headTip0, _headTip1;
            private float _scale, _afterT = -1f, _angle;

            public override Vector3 Origin() => _pivot != null ? _pivot.position : Foe.Center + Vector3.up;

            public override void Begin()
            {
                _pivot = new GameObject("SteelHammer").transform;
                _pivot.SetParent(Fx.transform, true);
                Material head = MaterialFactory.Lit(SteelPlate, 0.85f, 0.9f), grip = MaterialFactory.Lit(new Color(0.32f, 0.33f, 0.38f), 0.6f, 0.7f);
                Part(PrimitiveType.Cylinder, new Vector3(0f, -0.36f, 0f), new Vector3(0.08f, 0.36f, 0.08f), grip);
                Part(PrimitiveType.Cube, new Vector3(0f, -0.8f, 0f), new Vector3(0.62f, 0.32f, 0.34f), head);
                Part(PrimitiveType.Cube, new Vector3(0f, -0.8f, 0f), new Vector3(0.68f, 0.12f, 0.38f), grip);   // đai thép giữa đầu búa
                _headTip0 = new GameObject("Tip0").transform;
                _headTip0.SetParent(_pivot, false);
                _headTip0.localPosition = new Vector3(-0.34f, -0.8f, -0.18f);
                _headTip1 = new GameObject("Tip1").transform;
                _headTip1.SetParent(_pivot, false);
                _headTip1.localPosition = new Vector3(0.34f, -0.8f, -0.18f);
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

            public override void Tick(float dt)
            {
                if (_pivot == null) return;
                float p = P;
                _pivot.position = Foe.Center + new Vector3(0f, 0.3f + 0.8f, -0.25f);
                if (_afterT >= 0f)   // giáng xong: nảy nhẹ rồi tan thành tia sáng
                {
                    _afterT += dt;
                    _scale = Mathf.Max(0f, 1f - Mathf.Clamp01((_afterT - 0.15f) / 0.25f));
                    _angle = Mathf.Sin(Mathf.Clamp01(_afterT / 0.15f) * Mathf.PI) * -12f * F;
                    if (_scale <= 0f) StopIn(0f);
                }
                else if (p < 0.15f) _scale = 0f;
                else if (p < 0.35f)   // hiện ra, nảy to
                {
                    float c = (p - 0.15f) / 0.2f;
                    _scale = Mathf.Sin(c * Mathf.PI * 0.75f) / 0.92f;
                    _angle = -110f * F;
                    if (Random.value < 0.4f) G.Twinkle(Vector3.Lerp(_headTip0.position, _headTip1.position, Random.value), Pal.Core, 0.4f, 0.3f);
                }
                else if (p < 0.62f)   // giơ cao, rung rung
                {
                    _scale = 1f;
                    _angle = -110f * F + Mathf.Sin(T * 50f) * 2f;
                }
                else   // giáng xuống (nhanh dần)
                {
                    float q = (p - 0.62f) / 0.38f;
                    _scale = 1f;
                    _angle = -110f * F * (1f - q * q);
                    G.Draw(new Glow { Pos = (_headTip0.position + _headTip1.position) * 0.5f, Size = 0.9f, Color = GlowFx.Hdr(Pal.Main, 0.3f * q) });
                }
                _pivot.localScale = Vector3.one * _scale;
                _pivot.rotation = Quaternion.Euler(0f, 0f, _angle);
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                _afterT = 0f;
                Vector3 at = Fx.ContactPoint(Side, kind);
                Fx.Explode(at + Vector3.up * 0.25f, ElementPalette.Steel, kind == FxContact.Hit ? 1.3f : 0.9f, true, 7f);
                G.Burst(at, ElementPalette.Steel.Edge, 16, 6f, 0.05f, 0.45f, GlowFx.Hdr(ElementPalette.Steel.Edge, 0.4f), 9f, 0.8f, true);
                if (kind == FxContact.Parried) Fx.GenericImpact(Side, Look, kind, crit, Pal);
                if (crit) G.Twinkle(at, Gold, 1.2f, 0.3f);
                Fx.Shake?.Invoke(0.1f);
            }

            public override void Cancel()
            {
                base.Cancel();
                if (_pivot != null) G.Burst(_pivot.position + Vector3.down * 0.6f, Pal.Core, 10, 2f, 0.06f, 0.3f);
            }

            public override void Dispose()
            {
                if (_pivot != null) Destroy(_pivot.gameObject);
                _pivot = null;
            }
        }

        /// <summary>Phân thân: tan thành khói, 3 bóng tím hiện quanh đối thủ chém xuyên qua lần lượt (mỗi bóng 1 đòn).</summary>
        private sealed class ClonesAct : Act
        {
            private static readonly Vector2[] Spots = { new Vector2(-0.6f, 0.05f), new Vector2(0.05f, 0.62f), new Vector2(0.58f, 0f) };
            private float _acc;

            public override Vector3 Origin() => Me.Center;

            public override void Begin()
            {
                G.Burst(Me.Center, GlowFx.Hdr(Pal.Main, 0.6f), 14, 1f, 0.34f, 0.5f, GlowFx.Hdr(Pal.Edge, 0.2f), -0.5f, 2.5f, opacity: Pal.Body);
            }

            public override void Tick(float dt)
            {
                if (Landed && EndIn >= 0f) return;
                for (int n = Rate(ref _acc, 55f, dt); n > 0; n--)   // lướt đi để lại khói tím
                    G.Emit(new Glow
                    {
                        Pos = Me.Center + Jitter(0.2f), Color = GlowFx.Hdr(Pal.Main, 0.5f), EndColor = GlowFx.Hdr(Pal.Edge, 0.15f),
                        Size = 0.32f, EndSize = 0.1f, Life = 0.3f, Drag = 2f, Opacity = Pal.Body,
                    });
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                if (kind != FxContact.Hit)   // bị đỡ: bóng này chém vào khiên, các bóng sau vẫn tới; bị phản đòn: tan hết
                {
                    Fx.GenericImpact(Side, Look, kind, crit, Pal);
                    if (kind == FxContact.Parried) StopIn(0f);
                    else Finish(index, 0.15f);
                    return;
                }
                Vector2 o = Spots[Mathf.Clamp(index, 0, Spots.Length - 1)];
                Vector3 c = Foe.Center, at = c + new Vector3(o.x * F, o.y, -0.15f);
                Fx.Afterimage(at, (c - at).x >= 0f ? 1f : -1f, Pal, 0.95f);
                Vector3 through = c + (c - at) * 0.65f;
                G.Beam(at, through, Pal.Main, crit ? 0.16f : 0.12f, 0.2f);
                G.Beam(at, through, crit ? Gold : Pal.Core, 0.045f, 0.16f);
                G.Burst(c, Pal.Core, 6, 3.5f, 0.05f, 0.3f, Pal.Edge, 4f, 1.5f, true);
                if (crit) G.Twinkle(c, Gold, 1f, 0.3f);
                Finish(index, 0.15f);
            }
        }

        /// <summary>Hố đen / vực thẳm: quả cầu đen hiện trên đầu đối thủ, xoáy tím hút ánh sáng + Nộ vào, rồi sụp nổ.</summary>
        /// <summary>
        /// Lốc lửa / xoáy nước / lốc bóng tối (Phase 16): xoáy nhỏ tụ trước mặt, cơn lốc chạy dọc sân tới cuốn lấy đối thủ,
        /// xoay đủ các đòn rồi tan. Vòng xoáy nằm ngang quanh trục đứng nên nhìn từ sau lưng bé vẫn thấy rõ.
        /// </summary>
        private sealed class TornadoAct : Act
        {
            private float _release, _acc;
            private Vector3 _base;

            private float Height => Look == SkillLook.WaterVortex ? 1.2f : 1.55f;

            private Vector3 Ground(Vector3 p) => new Vector3(p.x, Fx.FloorY, p.z);

            public override void Begin()
            {
                _release = SkillLooks.ReleaseOf(Look);
                _base = Ground(Me.transform.position + new Vector3(0.45f * F * Me.BodyScale, 0f, 0f));
                MaxLife = Windup + Hits * Mathf.Max(0.05f, Gap) + 1.5f;
            }

            public override Vector3 Origin() => _base + Vector3.up * 0.5f;

            public override void Tick(float dt)
            {
                float p = P, grow;
                Vector3 start = Ground(Me.transform.position + new Vector3(0.45f * F * Me.BodyScale, 0f, 0f));
                Vector3 end = Ground(Foe.transform.position);
                if (p < _release)   // tụ xoáy nhỏ trước mặt
                {
                    _base = start;
                    grow = 0.25f + 0.45f * (p / _release);
                }
                else if (!Landed)   // chạy tới đối thủ
                {
                    float q = Mathf.Clamp01((p - _release) / (1f - _release));
                    _base = Vector3.Lerp(start, end, Smooth(q));
                    grow = 0.7f + 0.3f * q;
                }
                else   // đang cuốn đối thủ (các đòn sau) rồi tan dần
                {
                    _base = Vector3.Lerp(_base, end, Mathf.Clamp01(dt * 10f));
                    grow = EndIn >= 0f ? Mathf.Clamp01(EndIn / 0.35f) : 1f;
                }
                Funnel(grow, dt);
            }

            /// <summary>Phễu xoáy: các vòng hạt xoay quanh trục đứng, rộng dần lên trên + hạt bị cuốn bay lên.</summary>
            private void Funnel(float grow, float dt)
            {
                float h = Height * grow;
                if (h < 0.05f) return;
                const int rings = 7;
                float spin = Look == SkillLook.ShadowTornado ? -14f : 16f;
                for (int i = 0; i < rings; i++)
                {
                    float k = i / (float)(rings - 1);
                    float y = h * k, r = (0.1f + 0.34f * k) * grow;
                    float a = T * spin + i * 0.9f;
                    for (int j = 0; j < 3; j++)
                    {
                        float b = a + j * 2.094f;
                        Vector3 at = _base + new Vector3(Mathf.Cos(b) * r, y, Mathf.Sin(b) * r);
                        G.Draw(new Glow { Pos = at, Size = 0.15f + 0.07f * i, Color = j == 0 ? Pal.Core : Pal.Main, Opacity = Pal.Body * 0.75f });
                    }
                }
                G.Draw(new Glow
                {
                    Pos = _base + Vector3.up * (h * 0.5f), Axis = Vector3.up * h, Size = 0.6f * grow, Color = GlowFx.Hdr(Pal.Main, 0.45f),
                    Shape = GlowShape.Streak, Facing = GlowFacing.Axis, Opacity = Pal.Body * 0.35f,
                });
                for (int n = Rate(ref _acc, 70f * grow, dt); n > 0; n--)
                {
                    float b = Random.Range(0f, Mathf.PI * 2f), r = Random.Range(0.1f, 0.45f) * grow;
                    var radial = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                    G.Emit(new Glow
                    {
                        Pos = _base + radial * r + Vector3.up * Random.Range(0f, h * 0.4f),
                        Vel = Vector3.Cross(Vector3.up, radial) * (spin > 0f ? 2.6f : -2.6f) + Vector3.up * Random.Range(1.2f, 2.4f),
                        Color = Random.value < 0.3f ? Pal.Core : Pal.Main, EndColor = GlowFx.Hdr(Pal.Edge, 0.4f),
                        Size = Random.Range(0.08f, 0.16f), EndSize = 0f, Life = 0.45f, Drag = 0.5f, Opacity = Pal.Body,
                    });
                }
                G.Draw(new Glow
                {
                    Pos = _base + Vector3.up * 0.03f, Size = 0.95f * grow, Color = GlowFx.Hdr(Pal.Main, 0.6f), Shape = GlowShape.Ring,
                    Facing = GlowFacing.Ground, Angle = T * 200f, Opacity = 0.35f,
                });
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                Vector3 at = kind == FxContact.Hit ? Foe.Center : Fx.Front(1 - Side);
                G.Flash(at, GlowFx.Hdr(Pal.Core, 0.8f), index == 0 ? 0.8f : 0.45f, 0.1f);
                G.Burst(at, Pal.Main, index == 0 ? 14 : 7, 3.5f, 0.06f, 0.35f, Pal.Edge, -1.5f, 2f, true);
                if (crit) G.Twinkle(at, Gold, 1f, 0.3f);
                if (kind == FxContact.Parried) StopIn(0.2f);
                Finish(index, 0.35f);
            }
        }

        /// <summary>Lăng kính (Ánh Sáng, Phase 16): tam giác sáng xoay trước mặt, mỗi đòn 1 tia màu khác bắn tới.</summary>
        private sealed class PrismAct : Act
        {
            private float _release, _acc;

            private Vector3 Prism => Me.Center + new Vector3(0.35f * F * Me.BodyScale, 0.25f, 0f);

            public override void Begin() => _release = SkillLooks.ReleaseOf(Look);

            public override Vector3 Origin() => Prism;

            public override void Tick(float dt)
            {
                float p = P, c = Mathf.Clamp01(p / _release);
                if (EndIn >= 0f) c *= Mathf.Clamp01(EndIn / 0.25f);
                Vector3 at = Prism;
                for (int j = 0; j < 3; j++)
                {
                    float a = T * 6f + j * 2.094f;
                    G.Draw(new Glow { Pos = at + Circle(a, 0.22f * c, 0.22f * c), Size = 0.16f * c + 0.04f, Color = Pal.Core, Shape = GlowShape.Star, Angle = T * 180f });
                }
                G.Draw(new Glow { Pos = at, Size = 0.5f * c, Color = GlowFx.Hdr(Pal.Main, 0.6f), Opacity = 0.4f });
                if (p < _release) Gather(at, Pal, 40f, 0.5f, dt, ref _acc);
                else if (!Landed)   // tia mảnh vươn dần tới đối thủ
                {
                    Vector3 to = Vector3.Lerp(at, Foe.Center, Mathf.Clamp01((p - _release) / (1f - _release)));
                    G.Draw(new Glow { Pos = (at + to) * 0.5f, Axis = to - at, Size = 0.06f, Color = Pal.Core, Shape = GlowShape.Streak, Facing = GlowFacing.Axis });
                }
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                Vector3 to = kind == FxContact.Hit ? Foe.Center + Jitter(0.1f) : Fx.Front(1 - Side);
                Color col = index % 3 == 0 ? Pal.Core : index % 3 == 1 ? Pal.Main : GlowFx.Hdr(Pal.Edge, 1.3f);
                G.Beam(Prism, to, col, 0.16f, 0.22f, 0.02f);
                G.Beam(Prism, to, Pal.Core, 0.05f, 0.18f);
                G.Flash(to, GlowFx.Hdr(col, 0.8f), 0.55f, 0.1f);
                G.Burst(to, col, 8, 3.5f, 0.05f, 0.3f, Pal.Edge, 0f, 3f, true, GlowShape.Star);
                if (crit) G.Twinkle(to, Gold, 1f, 0.3f);
                if (kind == FxContact.Parried) StopIn(0.2f);
                Finish(index, 0.25f);
            }
        }

        /// <summary>Khiên xoay (Thép, Phase 16): 4 tấm khiên quay quanh người khi bé xoay tròn lao tới, chạm thì tóe lửa thép.</summary>
        private sealed class SpinShieldAct : Act
        {
            private float _acc;

            public override Vector3 Origin() => Me.Center;

            public override void Tick(float dt)
            {
                if (Landed) return;
                float r = (0.45f + 0.1f * P) * Me.BodyScale;
                for (int j = 0; j < 4; j++)
                {
                    float a = T * 14f + j * 1.571f;
                    Vector3 at = Me.Center + new Vector3(Mathf.Cos(a) * r, 0.05f * Mathf.Sin(a * 2f), Mathf.Sin(a) * r);
                    G.Draw(new Glow { Pos = at, Size = 0.26f, Color = GlowFx.Hdr(Pal.Main, 0.9f), Shape = GlowShape.Star, Angle = T * 400f + j * 45f });
                    G.Draw(new Glow { Pos = at, Size = 0.12f, Color = Pal.Core });
                }
                for (int n = Rate(ref _acc, 40f, dt); n > 0; n--)
                    G.Emit(new Glow { Pos = Me.Center + Jitter(0.3f), Vel = Jitter(1f), Color = Pal.Core, EndColor = Pal.Edge, Size = 0.05f, EndSize = 0f, Life = 0.2f });
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                Vector3 at = Fx.ContactPoint(Side, kind);
                if (kind == FxContact.Hit)
                {
                    G.Flash(at, GlowFx.Hdr(Pal.Core, 0.9f), 0.8f, 0.12f);
                    G.Ring(at, Pal.Main, 0.3f, 1.5f, 0.3f);
                    G.Burst(at, Pal.Core, 16, 5.5f, 0.05f, 0.4f, Pal.Edge, 6f, 1.2f, true);
                    if (crit) G.Twinkle(at, Gold, 1f, 0.3f);
                    Fx.Shake?.Invoke(0.07f);
                }
                else Fx.GenericImpact(Side, SkillLook.Headbutt, kind, crit, Pal);
                Finish(index);
            }
        }

        /// <summary>Bổ xuống (Phase 16): vệt sáng theo thân lao từ trên cao, chạm thì nổ + sóng đất.</summary>
        private sealed class DiveAct : Act
        {
            private float _acc;

            public override Vector3 Origin() => Me.Center;

            public override void Tick(float dt)
            {
                if (Landed) return;
                for (int n = Rate(ref _acc, 90f, dt); n > 0; n--)
                    G.Emit(new Glow
                    {
                        Pos = Me.Center + Jitter(0.15f), Vel = Vector3.up * 1.5f, Color = GlowFx.Hdr(Pal.Main, 0.7f), EndColor = GlowFx.Hdr(Pal.Edge, 0.2f),
                        Size = 0.3f, EndSize = 0f, Life = 0.22f, Opacity = Pal.Body * 0.7f,
                    });
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                Vector3 at = Fx.ContactPoint(Side, kind);
                if (kind == FxContact.Hit)
                {
                    Fx.Explode(at, Pal, 1.1f, true);
                    Fx.Shake?.Invoke(0.09f);
                    if (crit) G.Twinkle(at, Gold, 1f, 0.3f);
                }
                else Fx.GenericImpact(Side, SkillLook.Headbutt, kind, crit, Pal);
                Finish(index);
            }
        }

        private sealed class VortexAct : Act
        {
            private Transform _core;
            private float _acc, _acc2, _acc3, _afterT = -1f, _radius;

            private float MaxRadius => Look == SkillLook.Abyss ? 0.42f : 0.3f;

            private Vector3 Hole => Foe.Center + new Vector3(0f, 0.55f * Foe.BodyScale, -0.2f);

            public override Vector3 Origin() => Hole;

            public override void Begin()
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "BlackHole";
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(Fx.transform, true);
                go.GetComponent<Renderer>().sharedMaterial = MaterialFactory.Glow(new Color(0.02f, 0f, 0.05f));
                go.transform.localScale = Vector3.zero;
                _core = go.transform;
            }

            public override void Tick(float dt)
            {
                float p = P;
                Vector3 hole = Hole;
                if (T < Windup) Gather(Me.Center, Pal, 50f, 0.9f, dt, ref _acc);   // bay lên, bóng tối tụ vào người
                if (_afterT >= 0f)   // sụp vào trong rồi biến mất
                {
                    _afterT += dt;
                    _radius = MaxRadius * Mathf.Max(0f, 1f - _afterT / 0.2f);
                    if (_radius <= 0f) StopIn(0f);
                }
                else _radius = MaxRadius * Smooth(Mathf.Clamp01((p - 0.2f) / 0.7f));
                if (_core != null)
                {
                    _core.position = hole;
                    _core.localScale = Vector3.one * (_radius * 2f * (1f + Mathf.Sin(T * 20f) * 0.05f));
                }
                if (_radius <= 0.01f) return;
                G.Draw(new Glow { Pos = hole, Size = _radius * 6f, Color = new Color(0.04f, 0f, 0.08f), Opacity = 0.55f });   // vầng tối nuốt ánh sáng xung quanh
                G.Draw(new Glow { Pos = hole, Size = _radius * 3.3f, Color = Pal.Main, Shape = GlowShape.Ring, Angle = T * 200f, Opacity = 0.4f });
                G.Draw(new Glow { Pos = hole, Size = _radius * 4.6f, Color = GlowFx.Hdr(Pal.Edge, 0.45f), Shape = GlowShape.Ring, Angle = -T * 120f, Opacity = 0.3f });
                for (int n = Rate(ref _acc2, 90f, dt); n > 0; n--)   // xoáy hút vào
                {
                    float a = Random.Range(0f, Mathf.PI * 2f), r = _radius * Random.Range(2.2f, 3.4f);
                    Vector3 radial = Circle(a, 1f, 1f);
                    G.Emit(new Glow
                    {
                        Pos = hole + radial * r, Vel = Tangent(radial) * 3.4f - radial * (r / 0.32f),
                        Color = Random.value < 0.3f ? Pal.Edge : Pal.Main, EndColor = Pal.Core, Size = 0.1f, EndSize = 0.02f, Life = 0.32f, Opacity = 0.4f,
                    });
                }
                if (_afterT < 0f)
                    for (int n = Rate(ref _acc3, 30f, dt); n > 0; n--)   // hút sáng khỏi người đối thủ
                    {
                        Vector3 from = Foe.Center + Jitter(0.3f);
                        G.Emit(new Glow { Pos = from, Vel = (hole - from) * 3f, Color = GlowFx.Hdr(Pal.Edge, 0.8f), Size = 0.12f, EndSize = 0f, Life = 0.3f });
                    }
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                _afterT = 0f;
                Vector3 at = kind == FxContact.Hit ? Hole : Fx.Front(1 - Side);
                float big = Look == SkillLook.Abyss ? 1.4f : 1.15f;
                G.Flash(at, Pal.Core, 1.3f * big, 0.14f);
                G.Ring(at, Pal.Main, 0.2f, 2.4f * big, 0.35f);
                G.Burst(at, Pal.Core, Mathf.RoundToInt(24 * big), 6f, 0.05f, 0.42f, Pal.Edge, 2f, 1.2f, true);
                G.Burst(at, Pal.Edge, 14, 2.5f, 0.2f, 0.5f, GlowFx.Hdr(Pal.Main, 0.3f), 0f, 2.5f, opacity: Pal.Body);
                if (kind == FxContact.Parried) Fx.GenericImpact(Side, Look, kind, crit, Pal);
                if (crit) G.Twinkle(at, Gold, 1.2f, 0.3f);
                Fx.Shake?.Invoke(0.12f);
            }

            public override void Cancel()
            {
                base.Cancel();
                if (_radius > 0.01f) G.Burst(Hole, Pal.Main, 10, 2f, 0.1f, 0.3f);
            }

            public override void Dispose()
            {
                if (_core != null) Destroy(_core.gameObject);
                _core = null;
            }
        }

        // ================================================================== vật thể ngắn hạn (cọc thép trồi lên)

        private abstract class Prop
        {
            public abstract bool Tick(float dt);

            public abstract void Dispose();
        }

        /// <summary>Pháo đài / thành trì thép giáng xuống: cọc thép trồi lên khỏi mặt đất quanh đối thủ rồi lún dần.</summary>
        private void SteelSpikes(Vector3 center, int count)
        {
            Material m = MaterialFactory.Lit(SteelPlate, 0.85f, 0.9f);
            for (int i = 0; i < count; i++)
            {
                float a = (i + Random.Range(-0.25f, 0.25f)) / count * Mathf.PI * 2f, r = Random.Range(0.45f, 0.8f);
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "SteelSpike";
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(transform, true);
                go.GetComponent<Renderer>().sharedMaterial = m;
                Vector3 pos = new Vector3(center.x + Mathf.Cos(a) * r, _floorY, center.z + Mathf.Sin(a) * r * 0.7f);
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(Mathf.Sin(a) * 18f, a * Mathf.Rad2Deg, -Mathf.Cos(a) * 18f);
                _props.Add(new SpikeProp(go.transform, Random.Range(0.35f, 0.7f), Random.Range(0f, 0.08f)));
                _g.Burst(pos + Vector3.up * 0.05f, ElementPalette.Steel.Edge, 4, 3f, 0.04f, 0.3f, null, 9f, 1f, true);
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
                float k = _age < _delay ? 0f : _age < _delay + 0.1f ? (_age - _delay) / 0.1f : _age < 0.75f ? 1f : Mathf.Max(0f, 1f - (_age - 0.75f) / 0.35f);
                _t.localScale = new Vector3(0.12f, _height * k, 0.12f);
                return _age < 1.15f;
            }

            public override void Dispose()
            {
                if (_t != null) Destroy(_t.gameObject);
            }
        }
    }

    /// <summary>
    /// Giáp thép trên thân (hệ Thép): các tấm thép bóng ôm quanh người thú, bật ra khi đỡ / có giáp / bổ búa,
    /// thu lại khi hết. Gắn vào thân của FighterRig nên nhún / lao theo thú.
    /// </summary>
    public sealed class ArmorPlates : MonoBehaviour
    {
        // hướng các tấm (trong khung thân, z âm = phía camera): 1 vòng 6 tấm + 1 tấm giữa ngực + 2 tấm trên lưng
        private static readonly Vector3[] Dirs =
        {
            new Vector3(0f, 0.15f, -1f), new Vector3(0.75f, 0.2f, -0.65f), new Vector3(-0.75f, 0.2f, -0.65f),
            new Vector3(0.45f, 0.75f, -0.5f), new Vector3(-0.45f, 0.75f, -0.5f), new Vector3(0.7f, -0.45f, -0.55f),
            new Vector3(-0.7f, -0.45f, -0.55f), new Vector3(0.35f, 0.95f, 0.15f), new Vector3(-0.35f, 0.95f, 0.15f),
        };

        private readonly List<Transform> _plates = new List<Transform>();
        private float _target, _shown, _pop;
        private Color _plateColor = new Color(0.72f, 0.78f, 0.86f), _rimColor = new Color(0.45f, 0.5f, 0.6f);
        private float _metal = 0.9f, _smooth = 0.85f;

        /// <summary>0 = không có giáp, 1 = giáp đủ.</summary>
        public float Shown => _shown;

        public static ArmorPlates Attach(FighterRig rig) => Attach(rig.Body, 0.55f);

        /// <summary>Phase 19.5: tấm giáp tô màu theo hệ (thế đỡ của thú không dựng theo loài, thay vòng khiên tròn).</summary>
        public static ArmorPlates Attach(FighterRig rig, Color plate, float metallic)
        {
            Transform root = Prim.Group(rig.Body, "GuardPlates", new Vector3(0f, 0.55f, 0f));
            var a = root.gameObject.AddComponent<ArmorPlates>();
            a._plateColor = plate;
            a._rimColor = Color.Lerp(plate, Color.black, 0.35f);
            a._metal = metallic;
            a._smooth = 0.7f;
            a.Build();
            return a;
        }

        /// <summary>Gắn vào 1 thân bất kỳ (bé đi săn): tâm giáp cao `height` m so với gốc thân.</summary>
        public static ArmorPlates Attach(Transform body, float height)
        {
            Transform root = Prim.Group(body, "ArmorPlates", new Vector3(0f, height, 0f));
            var a = root.gameObject.AddComponent<ArmorPlates>();
            a.Build();
            return a;
        }

        private void Build()
        {
            Material steel = MaterialFactory.Lit(_plateColor, _smooth, _metal);
            Material rim = MaterialFactory.Lit(_rimColor, 0.7f, _metal);
            foreach (Vector3 d in Dirs)
            {
                Vector3 n = d.normalized;
                Transform plate = Prim.Group(transform, "Plate", n * 0.38f);
                plate.localRotation = Quaternion.LookRotation(n);
                Plate(plate, new Vector3(0.22f, 0.18f, 0.035f), steel, 0f);
                Plate(plate, new Vector3(0.25f, 0.06f, 0.03f), rim, -0.006f);   // gờ thép ngang
                plate.localScale = Vector3.zero;
                _plates.Add(plate);
            }
        }

        private static void Plate(Transform parent, Vector3 size, Material m, float z)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0f, z);
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
        }

        public void SetTarget(float v) => _target = Mathf.Clamp01(v);

        /// <summary>Vừa có giáp: các tấm nảy to lên 1 nhịp.</summary>
        public void Pop() => _pop = 1f;

        public Vector3 RandomPlate() => _plates.Count > 0 ? _plates[Random.Range(0, _plates.Count)].position : transform.position;

        public Vector3 PlateAt(int i) => _plates.Count > 0 ? _plates[((i % _plates.Count) + _plates.Count) % _plates.Count].position : transform.position;

        private void Update()
        {
            float dt = Time.deltaTime;
            _shown = Mathf.MoveTowards(_shown, _target, dt * (_target > _shown ? 7f : 3f));
            _pop = Mathf.MoveTowards(_pop, 0f, dt * 4f);
            for (int i = 0; i < _plates.Count; i++)
            {
                float k = Mathf.Clamp01(_shown * 1.4f - i * 0.045f);   // các tấm mọc lần lượt
                float s = k <= 0f ? 0f : (k < 1f ? Mathf.Sin(k * Mathf.PI * 0.6f) / 0.81f : 1f) * (1f + 0.18f * _pop);
                _plates[i].localScale = Vector3.one * s;
                _plates[i].localPosition = Dirs[i].normalized * (0.38f + 0.05f * (1f - k));
            }
        }
    }
}
