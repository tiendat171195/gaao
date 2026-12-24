using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Hiệu ứng Phase 24 của màn Săn quái (cùng lớp HuntFx, chỉ là hình):
    ///  * đòn cận chiến + nút Vồ theo LOÀI: cào 3 vệt móng, mổ chớp nhọn, vồ đè chữ X + vòng bụi, húc sóng xung kích, quét đuôi vệt cung,
    ///    giậm đất nứt vòng + đá văng, lao móng từ trên xuống, quạt cánh lông vũ, siết vòng xoắn;
    ///  * mỗi đòn nhuộm màu HỆ của bé (Baby chưa có hệ: trắng kem) + hạt riêng của hệ (lửa tàn bay lên, giọt nước rơi, sao sáng, tia thép, khói tím);
    ///  * độc (xanh, bọt nổi) / chảy máu (đỏ, nhỏ giọt) / cháy theo loài; mưa đòn nhiều vòng đỏ; bóng trùm nhảy đè;
    ///  * quả sáng (màn hái quả), tổ chim + vòng máu (màn giữ tổ), dấu vàng dưới quái đang hở, dấu đỏ trên quái phá tổ,
    ///    vầng phản đòn sau né đẹp, lửa chuỗi đòn dưới chân.
    /// Tất cả vẽ bằng GlowFx (1 lưới, không tạo vật thể mỗi đòn) cho nhẹ trên điện thoại; tổ chim là vật thể duy nhất, dựng 1 lần.
    /// </summary>
    public sealed partial class HuntFx
    {
        private static readonly ElementPalette Fur = MoveFx.Fur;
        private static readonly ElementPalette Poison = new ElementPalette(new Color(1.6f, 2.8f, 0.8f), new Color(0.55f, 1.6f, 0.2f), new Color(0.3f, 0.7f, 0.1f), 0.5f);
        private static readonly ElementPalette Blood = new ElementPalette(new Color(2.6f, 0.9f, 0.8f), new Color(1.4f, 0.12f, 0.1f), new Color(0.6f, 0.03f, 0.03f), 0.6f);
        private static readonly ElementPalette Frost = new ElementPalette(new Color(2.4f, 2.8f, 3f), new Color(0.9f, 1.8f, 2.6f), new Color(0.4f, 0.9f, 1.6f), 0.35f);
        private static readonly ElementPalette Berry = new ElementPalette(new Color(3f, 2.6f, 1.2f), new Color(2.6f, 1.2f, 0.6f), new Color(1.4f, 0.4f, 0.3f), 0.3f);
        private static readonly Color Dust = new Color(0.78f, 0.66f, 0.5f);
        private static readonly Color CounterCol = new Color(1.6f, 2.6f, 3f);

        private GameObject _nest;
        private float _accP, _accQ, _accR, _nestHurt;

        /// <summary>Màu đòn của bé: theo hệ, Baby (chưa có hệ) trắng kem như lông.</summary>
        private ElementPalette MovePal => _el != BattleElement.None ? _pal : Sim.PathMode ? ElementPalette.Kitten : Fur;

        private static ElementPalette DotPalette(DotKind k)
        {
            switch (k)
            {
                case DotKind.Poison: return Poison;
                case DotKind.Bleed: return Blood;
                case DotKind.Frost: return Frost;
                default: return ElementPalette.Fire;
            }
        }

        private Vector3 CamRight => Camera.main != null ? Camera.main.transform.right : Vector3.right;

        // ================================================================== mỗi frame

        private void DrawPhase24(float dt)
        {
            DrawPickups(dt);
            DrawWard(dt);
            DrawMarkers();
            DrawPounce(dt);
            DrawHunterAura(dt);
        }

        /// <summary>1 vòng đỏ báo đòn tròn (dùng cho cả vòng chính lẫn các vòng mưa đòn).</summary>
        private void DangerCircle(HuntZone z, float p, float pulse, bool parry = false)
        {
            Color Danger = parry ? ParryGold : HuntFx.Danger, DangerEdge = parry ? ParryGold : HuntFx.DangerEdge;
            Vector3 c = Ground(z.X, z.Y);
            _g.Draw(new Glow { Pos = c, Size = z.Radius * 2f, Color = GlowFx.Hdr(Danger, 0.35f), Shape = GlowShape.Dot, Facing = GlowFacing.Ground, Opacity = 0.35f });
            _g.Draw(new Glow { Pos = c, Size = z.Radius * 2f * Mathf.Max(0.05f, p), Color = GlowFx.Hdr(Danger, 0.55f * pulse), Shape = GlowShape.Dot, Facing = GlowFacing.Ground, Opacity = 0.4f });
            _g.Draw(new Glow { Pos = c, Size = z.Radius * 2f / 0.74f, Color = GlowFx.Hdr(DangerEdge, 0.6f * pulse), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.25f });
        }

        /// <summary>Quả sáng: quả vàng hồng lơ lửng nhún nhảy + vòng dưới đất + tia sáng mảnh chỉ chỗ.</summary>
        private void DrawPickups(float dt)
        {
            foreach (HuntPickup p in Sim.Pickups)
            {
                if (!p.Alive) continue;
                float bob = Mathf.Sin(_clock * 3f + p.Id) * 0.08f;
                Vector3 at = W(p.X, p.Y, 0.38f + bob);
                Orb(at, 0.13f, Berry, 0.1f);
                _g.Draw(new Glow { Pos = at + new Vector3(0.05f, 0.18f, 0f), Size = 0.12f, Color = GlowFx.Hdr(ElementPalette.Heal.Main, 0.9f), Shape = GlowShape.Star, Angle = 30f });   // lá non
                _g.Draw(new Glow { Pos = Ground(p.X, p.Y), Size = 0.8f, Color = GlowFx.Hdr(Berry.Main, 0.6f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Angle = _clock * 40f, Opacity = 0.2f });
                _g.Draw(new Glow { Pos = W(p.X, p.Y, 1.2f), Axis = Vector3.up * 1.6f, Size = 0.07f, Color = GlowFx.Hdr(Berry.Core, 0.35f), Shape = GlowShape.Streak, Facing = GlowFacing.Axis });
                if (Random.value < dt * 4f) _g.Twinkle(at + Jitter(0.25f), Berry.Core, 0.18f, 0.4f);
            }
        }

        /// <summary>Tổ chim giữa bãi (dựng 1 lần) + vòng máu dưới đất đổi xanh → đỏ, chớp đỏ khi bị đánh.</summary>
        private void DrawWard(float dt)
        {
            if (!Sim.HasWard) return;
            if (_nest == null) BuildNest();
            Vector3 c = Ground(Sim.WardX, Sim.WardY);
            float hp = Sim.WardHp01;
            Color col = Color.Lerp(new Color(2.4f, 0.4f, 0.3f), new Color(0.5f, 2.2f, 0.9f), hp);
            _g.Draw(new Glow { Pos = c, Size = (Sim.Config.WardSize + 0.35f) * 2f / 0.74f, Color = GlowFx.Hdr(col, 0.7f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.25f });
            _g.Draw(new Glow { Pos = c, Size = (Sim.Config.WardSize + 0.2f) * 2f * Mathf.Max(0.05f, hp), Color = GlowFx.Hdr(col, 0.25f), Shape = GlowShape.Dot, Facing = GlowFacing.Ground, Opacity = 0.2f });
            if (_nestHurt > 0f)
            {
                _nestHurt -= dt;
                _nest.transform.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(_nestHurt * 40f) * _nestHurt / 0.3f);
            }
            if (hp <= 0f && _nest.activeSelf) _nest.SetActive(false);
        }

        private void BuildNest()
        {
            _nest = new GameObject("Nest");
            _nest.transform.SetParent(transform, false);
            _nest.transform.position = W(Sim.WardX, Sim.WardY);
            Material straw = MaterialFactory.Lit(new Color(0.62f, 0.45f, 0.26f), 0.1f), egg = MaterialFactory.Lit(new Color(0.93f, 0.9f, 0.82f), 0.35f),
                     spot = MaterialFactory.Lit(new Color(0.55f, 0.7f, 0.85f), 0.3f);
            float r = Sim.Config.WardSize;
            for (int i = 0; i < 10; i++)   // vành tổ: các que rơm xếp vòng
            {
                float a = i / 10f * Mathf.PI * 2f;
                GameObject twig = NestPart(PrimitiveType.Capsule, straw);
                twig.transform.localPosition = new Vector3(Mathf.Cos(a) * r, 0.12f, Mathf.Sin(a) * r);
                twig.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 90f) * Quaternion.Euler(Random.Range(-15f, 15f), 0f, 0f);
                twig.transform.localScale = new Vector3(0.14f, r * 0.42f, 0.14f);
            }
            GameObject bed = NestPart(PrimitiveType.Cylinder, straw);
            bed.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            bed.transform.localScale = new Vector3(r * 1.9f, 0.04f, r * 1.9f);
            for (int i = 0; i < 3; i++)   // 3 quả trứng
            {
                float a = i * 2.094f + 0.4f;
                GameObject e = NestPart(PrimitiveType.Sphere, i == 1 ? spot : egg);
                e.transform.localPosition = new Vector3(Mathf.Cos(a) * r * 0.35f, 0.13f, Mathf.Sin(a) * r * 0.35f);
                e.transform.localScale = new Vector3(0.16f, 0.21f, 0.16f);
                e.transform.localRotation = Quaternion.Euler(Random.Range(-20f, 20f), 0f, Random.Range(-20f, 20f));
            }
        }

        private GameObject NestPart(PrimitiveType type, Material m)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(_nest.transform, false);
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        /// <summary>Dấu trên quái: vòng vàng xoay dưới quái đang hở (vồ vào đau gấp đôi), mũi đỏ trên đầu quái đang đi phá tổ.</summary>
        private void DrawMarkers()
        {
            bool pounce = Sim.PounceReady;
            foreach (HuntMonster m in Sim.Monsters)
            {
                if (!m.IsAlive || !m.Entered) continue;
                MonsterView v = _view(m.Id);
                if (v == null) continue;
                if (pounce && Sim.IsOpen(m))
                {
                    float pulse = 1f + 0.08f * Mathf.Sin(_clock * 10f);
                    _g.Draw(new Glow { Pos = Ground(m.X, m.Y), Size = (m.Size + 0.35f) * 2.3f * pulse, Color = GlowFx.Hdr(Gold, 0.8f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Angle = _clock * 120f, Opacity = 0.2f });
                }
                if (m.Raider && Sim.HasWard)
                {
                    Vector3 head = v.transform.position + Vector3.up * (v.Height + 0.55f + m.Def.Flying + 0.06f * Mathf.Sin(_clock * 8f));
                    _g.Draw(new Glow { Pos = head, Axis = Vector3.down * 0.3f, Size = 0.14f, Color = GlowFx.Hdr(Danger, 0.9f), Shape = GlowShape.Streak, Facing = GlowFacing.Axis });
                    _g.Draw(new Glow { Pos = head - Vector3.up * 0.2f, Size = 0.14f, Color = DangerEdge, Shape = GlowShape.Dot });
                }
                if (m.Def.Boss && m.BossPhase > 0 && Random.value < 0.25f)   // trùm giai đoạn 2: hơi đỏ bốc lên
                    _g.Emit(new Glow
                    {
                        Pos = v.Center + Jitter(m.Size), Vel = Vector3.up * Random.Range(0.6f, 1.2f), Color = GlowFx.Hdr(Danger, 0.6f), EndColor = GlowFx.Hdr(Danger, 0.1f),
                        Size = 0.3f, EndSize = 0.05f, Life = 0.5f, Gravity = -0.5f, Opacity = 0.4f,
                    });
            }
        }

        /// <summary>Đang bay vồ: vệt màu hệ kéo theo người + bóng dưới đất chạy tới chỗ đáp.</summary>
        private void DrawPounce(float dt)
        {
            Hunter h = Sim.Hunter;
            if (h.Action != HunterAction.Pounce || h.PounceLanded) return;
            ElementPalette pal = MovePal;
            Vector3 c = _hunter.Body != null ? _hunter.Body.position + Vector3.up * 0.4f : _hunter.Center;
            for (int n = Rate(ref _accP, 90f, dt); n > 0; n--)
                _g.Emit(new Glow { Pos = c + Jitter(0.18f), Color = GlowFx.Hdr(pal.Main, 0.7f), EndColor = GlowFx.Hdr(pal.Edge, 0.2f), Size = 0.32f, EndSize = 0f, Life = 0.22f, Opacity = pal.Body * 0.8f });
            _g.Draw(new Glow { Pos = Ground(h.PounceToX, h.PounceToY), Size = 0.9f, Color = GlowFx.Hdr(pal.Main, 0.5f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.25f, Angle = _clock * 200f });
        }

        /// <summary>Vầng phản đòn (né đẹp xong, đòn kế chí mạng) + lửa chuỗi đòn dưới chân từ 10 nhát.</summary>
        private void DrawHunterAura(float dt)
        {
            Hunter h = Sim.Hunter;
            if (h.Action == HunterAction.Dead) return;
            Vector3 feet = Ground(h.X, h.Y);
            if (h.CounterReady)
            {
                float k = Mathf.Clamp01(h.CounterLeft / 0.25f);
                _g.Draw(new Glow { Pos = _hunter.Center, Size = 1.35f + 0.1f * Mathf.Sin(_clock * 20f), Color = GlowFx.Hdr(CounterCol, 0.8f * k), Shape = GlowShape.Ring, Opacity = 0.2f * k });
                for (int n = Rate(ref _accQ, 40f, dt); n > 0; n--)
                    _g.Emit(new Glow { Pos = _hunter.Center + Jitter(0.5f), Vel = Vector3.up * 1.4f, Color = CounterCol, Size = 0.06f, EndSize = 0f, Life = 0.3f, Shape = GlowShape.Star });
            }
            if (h.Combo >= 10)
            {
                ElementPalette pal = h.Combo >= 20 ? ElementPalette.Rage : MovePal;
                float size = h.Combo >= 20 ? 1.5f : 1.15f;
                _g.Draw(new Glow { Pos = feet, Size = size, Color = GlowFx.Hdr(pal.Main, 0.6f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Angle = _clock * 160f, Opacity = 0.2f });
                for (int n = Rate(ref _accR, h.Combo >= 20 ? 40f : 20f, dt); n > 0; n--)
                {
                    float a = Random.Range(0f, Mathf.PI * 2f);
                    _g.Emit(new Glow
                    {
                        Pos = feet + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * size * 0.45f, Vel = Vector3.up * Random.Range(0.8f, 1.6f),
                        Color = pal.Core, EndColor = GlowFx.Hdr(pal.Edge, 0.3f), Size = 0.14f, EndSize = 0f, Life = 0.35f, Opacity = pal.Body,
                    });
                }
            }
        }

        /// <summary>Hạt trên quái đang mất máu theo thời gian: lửa bốc lên, bọt độc xanh nổi lờ đờ, máu nhỏ giọt xuống.</summary>
        private void DotParticle(HuntMonster m, Vector3 c, float s)
        {
            ElementPalette pal = DotPalette(m.DotKind);
            Vector3 pos = c + new Vector3(Random.Range(-s, s), Random.Range(-s * 0.6f, s * 0.4f), Random.Range(-s, s)) * 0.8f;
            switch (m.DotKind)
            {
                case DotKind.Poison:
                    _g.Emit(new Glow { Pos = pos, Vel = Vector3.up * Random.Range(0.3f, 0.6f), Color = pal.Main, EndColor = pal.Core, Size = 0.08f, EndSize = 0.18f, Life = 0.6f, Shape = GlowShape.Ring, Opacity = 0.4f });
                    break;
                case DotKind.Bleed:
                    _g.Emit(new Glow { Pos = pos, Vel = Vector3.down * 0.2f, Color = pal.Main, EndColor = pal.Edge, Size = 0.09f, EndSize = 0.05f, Life = 0.45f, Gravity = 6f, Opacity = 0.7f });
                    break;
                default:
                    _g.Emit(new Glow
                    {
                        Pos = pos, Vel = Vector3.up * Random.Range(0.8f, 1.5f), Color = pal.Core, EndColor = GlowFx.Hdr(pal.Edge, 0.5f), Size = 0.3f + s * 0.3f, EndSize = 0.05f,
                        Life = 0.4f, Gravity = -1f, Shape = GlowShape.Flame, Angle = Random.Range(-12f, 12f), Opacity = pal.Body,
                    });
                    break;
            }
        }

        // ================================================================== đòn theo loài

        /// <summary>Đòn cận chiến / Vồ theo loài trúng quái. false = không phải đòn loài (HitFx vẽ kiểu cũ).</summary>
        private bool SpeciesHit(Vector3 at, HuntLook look, bool crit)
        {
            ElementPalette pal = MovePal;
            Color hot = crit ? Gold : pal.Core;
            Vector3 fwd = _hunter.Forward;
            switch (look)
            {
                case HuntLook.Swipe:   // cào thật: 3 vệt móng đậm màu hệ + hạt riêng của hệ (đánh thường cận chiến, Dat 13/12)
                    _moves.ElementClaw(at, SwipeLeftToRight(), crit);
                    return true;
                case HuntLook.Peck:   // mổ: chớp nhọn + 2 tia ngắn theo hướng mổ
                    _g.Twinkle(at, hot, 0.55f, 0.2f, 180f);
                    _g.Beam(at - fwd * 0.35f + Vector3.up * 0.1f, at + fwd * 0.1f, GlowFx.Hdr(pal.Main, 0.9f), 0.07f, 0.12f);
                    break;
                case HuntLook.PounceSlam:   // vồ đè: 2 nhát cào chéo thành chữ X
                    ClawSlash(at, pal, hot, true, 1.1f, 2);
                    ClawSlash(at, pal, hot, false, 1.1f, 2, 0.05f);
                    break;
                case HuntLook.Tackle:   // húc: sóng xung kích trước đầu
                    _g.Flash(at, GlowFx.Hdr(pal.Main, 0.8f), 0.7f, 0.1f);
                    _g.Ring(at - fwd * 0.2f, pal.Core, 0.2f, 1.3f, 0.2f);
                    break;
                case HuntLook.TailSweep:   // quét đuôi: vệt cung quanh bé
                    TailArc(pal, hot);
                    break;
                case HuntLook.Stomp:   // giậm: đá văng
                    _g.Burst(at - Vector3.up * 0.3f, Dust, 8, 3f, 0.09f, 0.45f, Dust * 0.6f, 9f, 1f);
                    break;
                case HuntLook.TalonDive:   // lao móng từ trên xuống
                    _g.Beam(at + Vector3.up * 2.4f, at, GlowFx.Hdr(pal.Main, 0.8f), 0.24f, 0.18f);
                    _g.Beam(at + Vector3.up * 2.2f, at, hot, 0.08f, 0.15f);
                    ClawSlash(at, pal, hot, SwipeLeftToRight(), 0.9f);
                    break;
                case HuntLook.WingGust:   // quạt cánh: lông vũ + gió bay ra
                    for (int i = 0; i < 8; i++)
                        _g.Emit(new Glow
                        {
                            Pos = at + Jitter(0.25f), Vel = (fwd * Random.Range(2.5f, 4f) + new Vector3(Random.Range(-1f, 1f), Random.Range(0.3f, 1f), Random.Range(-1f, 1f))),
                            Color = Fur.Core, EndColor = GlowFx.Hdr(pal.Main, 0.5f), Size = 0.1f, Stretch = 2.5f, EndSize = 0.05f, Life = 0.5f, Drag = 3f, Gravity = 1.5f,
                            Shape = GlowShape.Streak, Facing = GlowFacing.Velocity, Opacity = 0.5f,
                        });
                    break;
                case HuntLook.Coil:   // siết: vòng xoắn quấn quanh quái
                    for (int i = 0; i < 14; i++)
                    {
                        float a = i / 14f * Mathf.PI * 4f, y = (i / 14f - 0.5f) * 0.7f;
                        Vector3 p = at + new Vector3(Mathf.Cos(a) * 0.4f, y, Mathf.Sin(a) * 0.4f);
                        _g.Emit(new Glow { Pos = p, Vel = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * 1.5f, Color = GlowFx.Hdr(pal.Main, 0.8f), EndColor = pal.Edge, Size = 0.12f, EndSize = 0f, Life = 0.35f, Opacity = pal.Body });
                    }
                    break;
                default:
                    return false;
            }
            ElementSpark(at, crit ? 10 : 5);
            if (crit) _g.Twinkle(at + Vector3.up * 0.15f, Gold, 0.9f, 0.3f);
            return true;
        }

        /// <summary>Nhát cào vừa rồi quét từ trái sang phải trên màn hình? (chân phải quét vào trong = sang trái của bé.)</summary>
        private bool SwipeLeftToRight()
        {
            Vector3 f = _hunter.Forward;
            Vector3 petRight = new Vector3(f.z, 0f, -f.x);   // = Cross(up, forward)
            Vector3 sweep = _hunter.PawLeft ? petRight : -petRight;   // chân trái quét sang phải của bé, chân phải sang trái
            float sx = Vector3.Dot(sweep, CamRight);
            return Mathf.Abs(sx) < 0.15f ? !_hunter.PawLeft : sx > 0f;
        }

        private void ClawSlash(Vector3 at, ElementPalette pal, Color hot, bool leftToRight, float scale, int claws = 3, float lag = 0f) =>
            _moves.ClawSlash(at, pal, hot, leftToRight, scale, claws, lag);

        private void TailArc(ElementPalette pal, Color hot)
        {
            Vector3 c = _hunter.Center - Vector3.up * 0.25f, f = _hunter.Forward;
            float baseA = Mathf.Atan2(f.z, f.x);
            for (int i = 0; i < 16; i++)
            {
                float a = baseA + Mathf.Lerp(-1.6f, 1.6f, i / 15f), r = 1.05f;
                Vector3 p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                _g.Emit(new Glow { Pos = p, Vel = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * 2.5f, Color = i % 3 == 0 ? hot : GlowFx.Hdr(pal.Main, 0.8f), EndColor = pal.Edge, Size = 0.16f, EndSize = 0f, Life = 0.25f, Opacity = pal.Body });
            }
        }

        /// <summary>Hạt riêng của hệ khi đòn loài trúng: lửa tàn bay lên, giọt nước rơi, sao sáng, tia thép, khói tím; Baby: bụi lông trắng.</summary>
        private void ElementSpark(Vector3 at, int count)
        {
            ElementPalette pal = MovePal;
            switch (_el)
            {
                case BattleElement.Fire:
                    _g.Burst(at, pal.Core, count, 2.2f, 0.12f, 0.45f, GlowFx.Hdr(pal.Edge, 0.4f), -2.5f, 2f, opacity: pal.Body);
                    break;
                case BattleElement.Water:
                    _g.Burst(at, pal.Core, count + 2, 3f, 0.08f, 0.5f, pal.Main, 9f, 0.8f, opacity: 0.35f);
                    break;
                case BattleElement.Light:
                    for (int i = 0; i < count / 2 + 1; i++) _g.Twinkle(at + Jitter(0.35f), pal.Core, Random.Range(0.2f, 0.4f), 0.35f);
                    break;
                case BattleElement.Steel:
                    _g.Burst(at, pal.Edge, count + 3, 5f, 0.04f, 0.3f, GlowFx.Hdr(pal.Edge, 0.3f), 9f, 0.8f, true);
                    break;
                case BattleElement.Shadow:
                    _g.Burst(at, GlowFx.Hdr(pal.Main, 0.7f), count, 1.2f, 0.25f, 0.45f, GlowFx.Hdr(pal.Edge, 0.2f), -0.3f, 2.5f, opacity: pal.Body);
                    break;
                default:
                    _g.Burst(at, Fur.Core, count, 2.5f, 0.05f, 0.25f, Fur.Main, 4f, 1.5f, true);
                    break;
            }
        }

        /// <summary>Vồ đáp xuống: vòng bụi + vòng màu hệ loang ra theo bán kính đòn + rung nhẹ.</summary>
        private void PounceLandFx(Vector3 c, HuntLook look, float radius)
        {
            ElementPalette pal = MovePal;
            float r = Mathf.Max(0.8f, radius);
            _g.Ring(c, GlowFx.Hdr(pal.Main, 0.9f), 0.3f, r * 2.4f, 0.32f, true);
            _g.Emit(new Glow { Pos = c + Vector3.up * 0.02f, Size = r * 0.6f, EndSize = r * 2.6f, Life = 0.38f, Color = GlowFx.Hdr(pal.Core, 0.8f), EndColor = GlowFx.Hdr(pal.Main, 0.3f), Shape = GlowShape.Shock, Facing = GlowFacing.Ground, Angle = Random.Range(0f, 360f) });
            if (look == HuntLook.Stomp || look == HuntLook.PounceSlam || look == HuntLook.TalonDive)   // đất nứt toác dưới chỗ đáp, mờ dần
                _g.Emit(new Glow { Pos = c + Vector3.up * 0.015f, Size = r * 1.9f, EndSize = r * 2.05f, Life = 1.1f, Color = GlowFx.Hdr(pal.Main, 0.75f), EndColor = GlowFx.Hdr(pal.Edge, 0.2f), Shape = GlowShape.Crack, Facing = GlowFacing.Ground, Angle = Random.Range(0f, 360f), Opacity = 0.55f });
            for (int i = 0; i < 9; i++)   // bụi khói cuộn ra quanh chỗ đáp
            {
                float a = i / 9f * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                _g.Emit(new Glow
                {
                    Pos = c + d * (r * 0.3f) + Vector3.up * 0.12f, Vel = d * Random.Range(1.6f, 2.6f) + Vector3.up * 0.35f, Size = 0.35f, EndSize = 0.85f, Life = 0.7f, Drag = 2.2f,
                    Color = Dust, EndColor = Dust * 0.55f, Shape = GlowShape.Smoke, Angle = Random.Range(0f, 360f), Spin = Random.Range(-60f, 60f), Opacity = 0.5f,
                });
            }
            switch (look)
            {
                case HuntLook.Stomp:   // giậm: vòng nứt đất thứ 2 + đá văng cao
                    _g.Ring(c, GlowFx.Hdr(DangerEdge, 0.4f), 0.2f, r * 1.6f, 0.4f, true);
                    _g.Burst(c + Vector3.up * 0.1f, Dust, 12, 4.5f, 0.1f, 0.6f, Dust * 0.6f, 10f, 0.6f);
                    break;
                case HuntLook.TailSweep:
                    TailArc(pal, pal.Core);
                    break;
                case HuntLook.WingGust:   // gió xoáy tỏa tròn
                    for (int i = 0; i < 18; i++)
                    {
                        float a = i / 18f * Mathf.PI * 2f;
                        Vector3 d = new Vector3(Mathf.Cos(a), 0.2f, Mathf.Sin(a));
                        _g.Emit(new Glow { Pos = c + d * 0.3f + Vector3.up * 0.3f, Vel = d * 5f, Color = Fur.Core, EndColor = GlowFx.Hdr(pal.Main, 0.4f), Size = 0.12f, Stretch = 3f, EndSize = 0.04f, Life = 0.35f, Drag = 2f, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity, Opacity = 0.4f });
                    }
                    break;
                case HuntLook.Tackle:
                    _g.Flash(c + Vector3.up * 0.4f, GlowFx.Hdr(pal.Core, 0.7f), 1.2f, 0.12f);
                    break;
            }
            ElementSpark(c + Vector3.up * 0.35f, 8);
            Shake?.Invoke(0.05f);
        }

        // ================================================================== sự kiện Phase 24

        private void OnPhase24Event(HuntEvent e, Vector3 at)
        {
            switch (e.Kind)
            {
                case HuntEventKind.Strike when IsMoveLook((HuntLook)e.Value):
                    if (Sim.PathMode) WhirlFx(Ground(e.X, e.Y), e.Amount);
                    PounceLandFx(Ground(e.X, e.Y), (HuntLook)e.Value, e.Amount);
                    break;
                case HuntEventKind.Pounce:   // bật nhảy: chớp + bụi dưới chân
                    _g.Burst(Ground(Sim.Hunter.X, Sim.Hunter.Y) + Vector3.up * 0.1f, Dust, 6, 1.8f, 0.22f, 0.35f, Dust * 0.5f, -0.2f, 3f, opacity: 0.4f);
                    _g.Flash(_hunter.Center, GlowFx.Hdr(MovePal.Core, 0.5f), 0.6f, 0.1f);
                    break;
                case HuntEventKind.CounterReady:
                    _g.Ring(_hunter.Center, CounterCol, 0.4f, 2.2f, 0.3f);
                    _g.Burst(_hunter.Center, CounterCol, 10, 3f, 0.05f, 0.3f, null, 0f, 3f, true);
                    break;
                case HuntEventKind.Combo when e.Value > 0:
                    _g.Ring(Ground(Sim.Hunter.X, Sim.Hunter.Y), GlowFx.Hdr(Gold, 0.9f), 0.3f, 2.6f, 0.4f, true);
                    _g.Burst(_hunter.Center, Gold, 12, 2.5f, 0.06f, 0.4f, MovePal.Main, -1f, 2f, true);
                    break;
                case HuntEventKind.Staggered:   // phá thế: mảnh vàng vỡ tung + vòng
                    _g.Flash(at, GlowFx.Hdr(Gold, 0.8f), 1.4f, 0.14f);
                    _g.Ring(at, Gold, 0.3f, 2.4f, 0.35f);
                    _g.Burst(at, Gold, 18, 5f, 0.06f, 0.5f, GlowFx.Hdr(Gold, 0.3f), 7f, 1f, true);
                    break;
                case HuntEventKind.BossPhase:   // trùm gầm: sóng đỏ dội ra 2 lớp
                    _g.Flash(at, GlowFx.Hdr(Danger, 0.9f), 2.2f, 0.2f);
                    _g.Ring(Ground(e.X, e.Y), GlowFx.Hdr(Danger, 0.9f), 0.5f, 7f, 0.6f, true);
                    _g.Ring(at, GlowFx.Hdr(DangerEdge, 0.7f), 0.5f, 4f, 0.45f);
                    break;
                case HuntEventKind.Slam:   // trùm nhảy đè / mưa đòn rơi: bụi đất + vòng đỏ
                {
                    Vector3 c = Ground(e.X, e.Y);
                    _g.Ring(c, GlowFx.Hdr(DangerEdge, 0.8f), 0.2f, e.Amount * 2.4f, 0.35f, true);
                    _g.Burst(c + Vector3.up * 0.15f, Dust, e.Value == (int)MonsterMove.Leap ? 22 : 10, 3.5f, 0.3f, 0.55f, Dust * 0.5f, -0.1f, 2.5f, opacity: 0.5f);
                    if (e.Value == (int)MonsterMove.Rain) _g.Beam(c + Vector3.up * 4f, c, GlowFx.Hdr(DangerEdge, 0.6f), 0.25f, 0.15f);
                    break;
                }
                case HuntEventKind.PickupSpawn:
                    _g.Beam(W(e.X, e.Y, 3f), Ground(e.X, e.Y), GlowFx.Hdr(Berry.Core, 0.7f), 0.3f, 0.35f);
                    _g.Ring(Ground(e.X, e.Y), Berry.Main, 0.2f, 1.4f, 0.4f, true);
                    break;
                case HuntEventKind.Collected:
                {
                    Vector3 c = W(e.X, e.Y, 0.4f);
                    _g.Flash(c, Berry.Core, 0.9f, 0.14f);
                    _g.Burst(c, Berry.Core, 14, 2.5f, 0.07f, 0.5f, Berry.Main, -1.5f, 2f);
                    _g.Ring(Ground(e.X, e.Y), Berry.Main, 0.3f, 1.8f, 0.35f, true);
                    break;
                }
                case HuntEventKind.WardHurt:
                {
                    Vector3 c = W(Sim.WardX, Sim.WardY, 0.3f);
                    _g.Flash(c, GlowFx.Hdr(Danger, 0.6f), 0.9f, 0.1f);
                    _g.Burst(c, Fur.Core, 5, 2f, 0.08f, 0.6f, Fur.Main, 2f, 2.5f, true);   // lông vũ bay
                    _nestHurt = 0.3f;
                    break;
                }
                case HuntEventKind.WardBroken:
                {
                    Vector3 c = W(Sim.WardX, Sim.WardY, 0.2f);
                    _g.Burst(c, Dust, 20, 3f, 0.25f, 0.6f, Dust * 0.5f, 3f, 2f, opacity: 0.5f);
                    break;
                }
                default:
                    OnPathEvent(e, at);
                    break;
            }
        }

        private static bool IsMoveLook(HuntLook l) => l >= HuntLook.Swipe && l <= HuntLook.Coil;
    }
}
