using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Hình + tiếng của lễ tiến hóa ~10 giây (đồng hồ ở EvolutionCeremony, C# thuần). Toàn bộ là hạt sáng mềm (GlowFx, Bloom tỏa sáng)
    /// + shader của bé (_Flash) — không cần model 3D gen:
    /// vòng phép dưới chân xoay + nở ra, đốm sáng kéo vệt xoáy tụ về bé, tia sáng dựng đứng quay quanh, hạt lấp lánh bay lên,
    /// bé nhấp nháy trắng nhanh dần, chớp trắng cả màn hình lúc đổi hình (giây 8), sóng sáng loang ra + sao bung lúc hiện hình mới.
    /// </summary>
    public sealed class EvolutionCeremonyFx : MonoBehaviour
    {
        private const int MoteCount = 18;
        private const int BeamCount = 6;
        private static readonly int FlashId = Shader.PropertyToID("_Flash");

        private GlowFx _fx;
        private float _bodyR = 0.45f, _bodyH = 0.8f;
        private bool _ultimate;
        private CeremonyPhase _lastPhase;
        private float _chimeT, _sparkT;
        private bool _trailFrame;
        private readonly List<Material> _flashMats = new List<Material>();
        private Color _gold, _white, _soft;

        public static EvolutionCeremonyFx Attach(GameObject pet) =>
            pet.GetComponent<EvolutionCeremonyFx>() ?? pet.AddComponent<EvolutionCeremonyFx>();

        /// <summary>Dựng hiệu ứng (kích cỡ theo thân bé hiện tại) + tiếng chuông mở màn.</summary>
        public void Begin(bool ultimate)
        {
            End();
            _ultimate = ultimate;
            MeasureBody();
            // hạt tính bằng tọa độ thế giới: GlowFx gắn vào vườn, không gắn vào bé
            _fx = GlowFx.Create(transform.parent != null ? transform.parent : transform, 900);
            _gold = ultimate ? new Color(2.6f, 1.7f, 0.45f) : new Color(2.2f, 1.9f, 1.0f);
            _white = new Color(2.6f, 2.55f, 2.4f);
            _soft = new Color(1.4f, 1.3f, 0.95f);
            _lastPhase = CeremonyPhase.Idle;
            _chimeT = _sparkT = 0f;
            Sfx.Play(SoundId.Discover, 0.5f);
            _fx.Ring(transform.position + Vector3.up * 0.02f, _gold, 0.2f * Unit, 2.4f * Unit, 0.8f, ground: true);
        }

        /// <summary>Vẽ 1 khung hình theo đồng hồ lễ.</summary>
        public void Step(EvolutionCeremony c, float dt)
        {
            if (_fx == null || c == null || !c.Running) return;
            CeremonyPhase phase = c.Phase;
            float p = c.PhaseProgress;
            float t = c.T;
            float u = Unit;   // mọi kích cỡ theo thân bé (mèo con nhỏ xíu, Ultimate to)
            Vector3 o = transform.position;
            bool entered = phase != _lastPhase;
            Sounds(c, phase, dt);
            _trailFrame = !_trailFrame;

            // ---- vòng phép dưới chân: nở ra lúc tụ, phập phồng + xoay lúc xoáy, bung rộng rồi tắt lúc hiện hình
            float ringR = phase == CeremonyPhase.Gather ? Mathf.Lerp(0.5f, 1.8f, Smooth(p))
                        : phase == CeremonyPhase.Spin ? 1.8f + 0.12f * Mathf.Sin(t * 9f)
                        : phase == CeremonyPhase.Flash ? Mathf.Lerp(1.8f, 2.6f, p)
                        : Mathf.Lerp(2.6f, 0f, Smooth(p));
            Vector3 ground = o + Vector3.up * 0.03f;
            if (ringR > 0.02f)
            {
                _fx.Draw(new Glow { Pos = ground, Size = ringR * 2f * u, Color = _gold, Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.08f });
                _fx.Draw(new Glow { Pos = ground, Size = ringR * 1.7f * u, Color = GlowFx.Hdr(_gold, 0.8f), Shape = GlowShape.Rune, Facing = GlowFacing.Ground,
                                    Angle = t * (25f + 60f * c.Progress) });
                _fx.Draw(new Glow { Pos = ground, Size = ringR * 1.1f * u, Color = GlowFx.Hdr(_soft, 0.5f), Shape = GlowShape.Dot, Facing = GlowFacing.Ground });
            }

            // ---- tia sáng dựng đứng quanh bé: mọc lên lúc xoáy, quay nhanh dần, cao nhất lúc chớp, thu lại lúc hiện hình
            float beamH = phase == CeremonyPhase.Gather ? 0f
                        : phase == CeremonyPhase.Spin ? Mathf.Lerp(0f, 4f, Smooth(p))
                        : phase == CeremonyPhase.Flash ? 5f
                        : Mathf.Lerp(5f, 0f, Smooth(p));
            float beamR = phase == CeremonyPhase.Flash ? Mathf.Lerp(1.3f, 0.4f, p) : phase == CeremonyPhase.Reveal ? Mathf.Lerp(0.4f, 2.5f, p) : 1.3f;
            float beamSpin = t * (1.2f + 2.5f * c.Progress);
            if (beamH > 0.02f)
                for (int i = 0; i < BeamCount; i++)
                {
                    float a = beamSpin + i * Mathf.PI * 2f / BeamCount;
                    float h = beamH * u * (0.75f + 0.25f * Mathf.Sin(t * 5f + i * 2.1f));
                    Vector3 foot = o + new Vector3(Mathf.Cos(a) * beamR * u, 0f, Mathf.Sin(a) * beamR * u);
                    _fx.Draw(new Glow { Pos = foot + Vector3.up * (h * 0.5f), Axis = Vector3.up * h, Size = 0.22f * u, Color = _soft,
                                        Shape = GlowShape.Streak, Facing = GlowFacing.Axis });
                }

            // ---- đốm sáng kéo vệt: từ xa xoáy vào quanh bé, quay nhanh dần; lúc chớp hút vào tim bé; lúc hiện hình bắn tung ra
            if (phase != CeremonyPhase.Reveal)
                for (int i = 0; i < MoteCount; i++)
                {
                    float k = i / (float)MoteCount;
                    float a = k * Mathf.PI * 2f;
                    float r, y, sz;
                    switch (phase)
                    {
                        case CeremonyPhase.Gather:
                            float g = Smooth(Mathf.Clamp01(p * 1.25f - k * 0.25f));
                            r = Mathf.Lerp(4f + k, 1.2f, g);
                            y = Mathf.Lerp(0.2f + 2.5f * k, 0.3f + 1.6f * k, g);
                            a += g * 3f;
                            sz = 0.18f + 0.12f * g;
                            break;
                        case CeremonyPhase.Spin:
                            r = Mathf.Lerp(1.2f, 0.9f, p) + 0.08f * Mathf.Sin(t * 7f + i);
                            y = 0.3f + 1.6f * k + Mathf.Sin(t * 3f + i * 1.7f) * 0.2f + p * 0.8f * k;
                            a += 3f + (t - EvolutionCeremony.SpinAt) * (2.5f + 6f * p);
                            sz = 0.3f;
                            break;
                        default:
                            r = Mathf.Lerp(0.9f, 0.05f, p);
                            y = Mathf.Lerp(0.3f + 1.6f * k, 1.1f, p);
                            a += t * 9f;
                            sz = Mathf.Lerp(0.3f, 0.08f, p);
                            break;
                    }
                    Vector3 pos = o + new Vector3(Mathf.Cos(a) * r * u, y * u, Mathf.Sin(a) * r * u);
                    Color col = i % 3 == 0 ? _white : _gold;
                    _fx.Draw(new Glow { Pos = pos, Size = sz * u, Color = col, Shape = GlowShape.Dot });
                    if (_trailFrame)   // vệt sáng mờ dần sau đốm (cách 1 khung phát 1 hạt cho nhẹ máy)
                        _fx.Emit(new Glow { Pos = pos, Size = sz * 0.7f * u, EndSize = 0f, Color = GlowFx.Hdr(col, 0.7f), EndColor = GlowFx.Hdr(col, 0.2f),
                                            Life = 0.45f, Shape = GlowShape.Dot });
                }

            // ---- hạt lấp lánh bay lên từ vòng phép (dày dần), sao lấp lánh quanh bé
            if (phase == CeremonyPhase.Spin || phase == CeremonyPhase.Gather)
            {
                _sparkT -= dt;
                float rate = phase == CeremonyPhase.Gather ? 10f : 18f + 40f * p;
                while (_sparkT <= 0f)
                {
                    _sparkT += 1f / rate;
                    float a = Random.Range(0f, Mathf.PI * 2f);
                    float r = Random.Range(0.3f, Mathf.Max(0.35f, ringR)) * u;
                    _fx.Emit(new Glow
                    {
                        Pos = o + new Vector3(Mathf.Cos(a) * r, 0.05f, Mathf.Sin(a) * r),
                        Vel = new Vector3(0f, Random.Range(0.8f, 2f) * u, 0f),
                        Size = Random.Range(0.06f, 0.14f) * u, EndSize = 0f,
                        Color = Random.value < 0.3f ? _white : _gold, EndColor = GlowFx.Hdr(_gold, 0.4f),
                        Life = Random.Range(0.8f, 1.5f), FadeIn = 0.15f, Drag = 0.4f,
                        Shape = Random.value < 0.25f ? GlowShape.Star : GlowShape.Dot, Spin = 120f,
                    });
                }
                if (Random.value < dt * (2f + 6f * p))
                    _fx.Twinkle(o + Random.insideUnitSphere * (0.9f * u) + Vector3.up * (u * 1.1f), _white, 0.35f * u, 0.45f);
            }

            // ---- bé trắng sáng: shader của bé (_Flash) + quầng sáng mềm quanh bé
            float w = c.WhiteAmount;
            SetFlash(phase == CeremonyPhase.Gather ? w : Mathf.Clamp01(w * w * 1.1f));
            float halo = phase == CeremonyPhase.Flash ? 1.3f : phase == CeremonyPhase.Reveal ? Mathf.Lerp(1.2f, 0f, Smooth(p)) : 0.4f + 0.8f * w;
            Vector3 heart = o + Vector3.up * (_bodyH * 0.5f);
            _fx.Draw(new Glow { Pos = heart, Size = Mathf.Max(_bodyR, _bodyH * 0.5f) * 3.2f * halo, Color = GlowFx.Hdr(_white, 0.35f + 0.5f * w),
                                Shape = GlowShape.Dot, Opacity = phase == CeremonyPhase.Flash ? 0.55f : 0.15f * w });

            // ---- chớp trắng cả màn hình lúc đổi hình (che đúng lúc thay model), sóng sáng loang ra
            if (phase == CeremonyPhase.Flash)
            {
                float veil = Mathf.Clamp01(1f - Mathf.Abs(t - EvolutionCeremony.EvolveAt) / 0.5f);
                _fx.Veil(0.92f * Smooth(veil), new Color(1f, 0.98f, 0.92f));
                if (entered)
                {
                    _fx.Flash(heart, _white, 3.5f * u, 0.5f);
                    _fx.Ring(ground, _white, 0.5f * u, 7f * u, 1.1f, ground: true);
                }
            }
            if (phase == CeremonyPhase.Reveal && entered)
            {
                _fx.Burst(heart, _gold, 40, 3.2f * u, 0.16f * u, 1.3f, GlowFx.Hdr(_gold, 0.3f), gravity: 1.2f * u, drag: 1.6f, shape: GlowShape.Star);
                _fx.Burst(heart, _white, 24, 4f * u, 0.12f * u, 0.7f, null, drag: 3f, streaks: true);
                _fx.Ring(heart, _gold, 0.4f * u, 4.5f * u, 0.7f);
            }
            if (phase == CeremonyPhase.Reveal && Random.value < dt * 8f)
                _fx.Twinkle(heart + Random.insideUnitSphere * (1.1f * u), _white, 0.3f * u, 0.5f);

            _lastPhase = phase;
        }

        /// <summary>Gỡ hiệu ứng, bé về màu thường. Hạt còn bay thì để GlowFx tự tắt rồi mới hủy.</summary>
        public void End()
        {
            SetFlash(0f);
            _flashMats.Clear();
            if (_fx != null) Destroy(_fx.gameObject, 1.6f);
            _fx = null;
        }

        private void OnDestroy() => End();

        /// <summary>Đặt độ trắng lên mọi vật liệu của bé có _Flash (tìm lại mỗi khung: lúc đổi giai đoạn bé dựng model mới).</summary>
        private void SetFlash(float amount)
        {
            _flashMats.Clear();
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))   // cả phần đang ẩn: tắt lễ mà sót thì bé trắng sáng mãi
                foreach (Material m in r.sharedMaterials)
                    if (m != null && m.HasProperty(FlashId)) _flashMats.Add(m);
            for (int i = 0; i < _flashMats.Count; i++) _flashMats[i].SetFloat(FlashId, amount);
        }

        private int _notes;

        private void Sounds(EvolutionCeremony c, CeremonyPhase phase, float dt)
        {
            if (phase == CeremonyPhase.Spin && _lastPhase != CeremonyPhase.Spin) Sfx.Play(SoundId.UltCharge, 0.45f, _ultimate ? 0.9f : 1.05f);
            if (phase == CeremonyPhase.Flash && _lastPhase != CeremonyPhase.Flash) Sfx.Play(SoundId.Evolve, 0.75f);
            if (phase == CeremonyPhase.Reveal && _lastPhase != CeremonyPhase.Reveal) Sfx.Play(SoundId.Sparkle, 0.4f);
            if (phase != CeremonyPhase.Gather && phase != CeremonyPhase.Spin) return;
            _chimeT -= dt;
            if (_chimeT > 0f) return;
            // chuông lanh canh cao dần, dày dần theo lễ
            float k = Mathf.Clamp01(c.T / EvolutionCeremony.FlashAt);
            Sfx.Note(SoundId.Note, _notes++, 0.25f + 0.2f * k);
            _chimeT = Mathf.Lerp(0.9f, 0.18f, k);
        }

        /// <summary>Đơn vị kích cỡ = nửa thân bé (mét).</summary>
        private float Unit => Mathf.Max(_bodyR, _bodyH * 0.5f);

        private void MeasureBody()
        {
            var b = new Bounds(transform.position + Vector3.up * 0.4f, Vector3.one * 0.6f);
            bool any = false;
            // model thật (Hunyuan) là SkinnedMeshRenderer; không có thì lấy mọi hình (thú tạm), bỏ hiệu ứng (kén, bóng, hạt)
            foreach (SkinnedMeshRenderer r in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            if (!any)
                foreach (Renderer r in GetComponentsInChildren<Renderer>())
                {
                    if (r is ParticleSystemRenderer || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off) continue;
                    if (!any) { b = r.bounds; any = true; }
                    else b.Encapsulate(r.bounds);
                }
            _bodyH = Mathf.Clamp(b.max.y - transform.position.y, 0.35f, 2.2f);
            _bodyR = Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z), 0.25f, 1.4f);
        }

        private static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }
    }
}
