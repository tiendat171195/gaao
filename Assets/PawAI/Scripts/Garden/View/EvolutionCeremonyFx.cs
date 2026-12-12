using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Hình + tiếng của lễ tiến hóa ~10 giây (đồng hồ ở EvolutionCeremony, C# thuần):
    /// vòng sáng dưới chân nở ra, đốm sáng xoáy tụ về bé, cột sáng mọc lên, bé nhấp nháy trắng nhanh dần,
    /// quả cầu trắng che kín bé lúc đổi hình rồi co lại để lộ hình mới. Chỉ dùng vật liệu tự sáng (không cần shader trong suốt).
    /// </summary>
    public sealed class EvolutionCeremonyFx : MonoBehaviour
    {
        private const int MoteCount = 18;
        private const int BeamCount = 6;

        private Transform _root, _ring, _shell;
        private readonly Transform[] _motes = new Transform[MoteCount];
        private readonly Transform[] _beams = new Transform[BeamCount];
        private float _bodyR = 0.45f, _bodyH = 0.8f;
        private bool _ultimate;
        private CeremonyPhase _lastPhase;
        private float _chimeT;

        public static EvolutionCeremonyFx Attach(GameObject pet) =>
            pet.GetComponent<EvolutionCeremonyFx>() ?? pet.AddComponent<EvolutionCeremonyFx>();

        /// <summary>Dựng hình (kích cỡ theo thân bé hiện tại) + tiếng chuông mở màn.</summary>
        public void Begin(bool ultimate)
        {
            End();
            _ultimate = ultimate;
            MeasureBody();
            _root = new GameObject("EvolutionCeremony").transform;
            _root.SetParent(transform, false);
            Color gold = ultimate ? new Color(2.2f, 1.6f, 0.45f) : new Color(1.9f, 1.75f, 1.0f);
            _ring = Part(PrimitiveType.Cylinder, gold);
            for (int i = 0; i < BeamCount; i++) _beams[i] = Part(PrimitiveType.Cylinder, new Color(1.8f, 1.7f, 1.3f));
            for (int i = 0; i < MoteCount; i++)
                _motes[i] = Part(PrimitiveType.Sphere, i % 3 == 0 ? new Color(2.2f, 2.1f, 1.8f) : gold);
            _shell = Part(PrimitiveType.Sphere, new Color(2.6f, 2.6f, 2.5f));
            _lastPhase = CeremonyPhase.Idle;
            _chimeT = 0f;
            Sfx.Play(SoundId.Chime, 0.55f, 0.8f);
        }

        /// <summary>Vẽ 1 khung hình theo đồng hồ lễ.</summary>
        public void Step(EvolutionCeremony c, float dt)
        {
            if (_root == null || c == null || !c.Running) return;
            CeremonyPhase phase = c.Phase;
            float p = c.PhaseProgress;
            float t = c.T;
            Sounds(c, phase, dt);
            _lastPhase = phase;

            float u = Unit;   // mọi kích cỡ theo thân bé (mèo con nhỏ xíu, Ultimate to)

            // vòng sáng dưới chân: nở ra lúc tụ, phập phồng lúc xoáy, bung rộng rồi tắt lúc hiện hình
            float ringR = phase == CeremonyPhase.Gather ? Mathf.Lerp(0.5f, 1.8f, Smooth(p))
                        : phase == CeremonyPhase.Spin ? 1.8f + 0.12f * Mathf.Sin(t * 9f)
                        : phase == CeremonyPhase.Flash ? Mathf.Lerp(1.8f, 2.6f, p)
                        : Mathf.Lerp(2.6f, 0f, Smooth(p));
            _ring.localPosition = new Vector3(0f, 0.015f, 0f);
            _ring.localScale = new Vector3(ringR * 2f * u, 0.008f, ringR * 2f * u);

            // tia sáng dựng đứng quanh bé: mọc lên trong đoạn xoáy, quay nhanh dần, cao nhất lúc chớp, thu lại lúc hiện hình
            float beamH = phase == CeremonyPhase.Gather ? 0f
                        : phase == CeremonyPhase.Spin ? Mathf.Lerp(0f, 4f, Smooth(p))
                        : phase == CeremonyPhase.Flash ? 5f
                        : Mathf.Lerp(5f, 0f, Smooth(p));
            float beamR = phase == CeremonyPhase.Flash ? Mathf.Lerp(1.3f, 0.4f, p) : phase == CeremonyPhase.Reveal ? Mathf.Lerp(0.4f, 2.5f, p) : 1.3f;
            float beamSpin = t * (1.2f + 2.5f * c.Progress);
            for (int i = 0; i < BeamCount; i++)
            {
                float a = beamSpin + i * Mathf.PI * 2f / BeamCount;
                float h = beamH * u * (0.75f + 0.25f * Mathf.Sin(t * 5f + i * 2.1f));
                _beams[i].localPosition = new Vector3(Mathf.Cos(a) * beamR * u, h * 0.5f, Mathf.Sin(a) * beamR * u);
                _beams[i].localScale = h > 0.01f ? new Vector3(0.07f * u, h * 0.5f, 0.07f * u) : Vector3.zero;
            }

            // đốm sáng: từ xa xoáy vào quanh bé, quay nhanh dần; lúc hiện hình bắn tung ra rồi tắt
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
                        sz = 0.08f + 0.05f * g;
                        break;
                    case CeremonyPhase.Spin:
                        r = Mathf.Lerp(1.2f, 0.9f, p) + 0.08f * Mathf.Sin(t * 7f + i);
                        y = 0.3f + 1.6f * k + Mathf.Sin(t * 3f + i * 1.7f) * 0.2f + p * 0.8f * k;
                        a += 3f + (t - EvolutionCeremony.SpinAt) * (2.5f + 6f * p);
                        sz = 0.13f;
                        break;
                    case CeremonyPhase.Flash:
                        r = Mathf.Lerp(0.9f, 0.1f, p);
                        y = 1.1f;
                        a += t * 9f;
                        sz = Mathf.Lerp(0.13f, 0.03f, p);
                        break;
                    default:
                        r = Mathf.Lerp(0.5f, 4.5f, Smooth(p));
                        y = 1.1f + Mathf.Sin(p * Mathf.PI) * (1f + 1.5f * k);
                        sz = Mathf.Lerp(0.15f, 0f, p);
                        break;
                }
                _motes[i].localPosition = new Vector3(Mathf.Cos(a) * r * u, y * u, Mathf.Sin(a) * r * u);
                _motes[i].localScale = Vector3.one * (sz * u);
            }

            // lớp trắng phủ bé: nhấp nháy nhanh dần, che kín lúc đổi hình (giây 8), co lại để lộ hình mới
            float w = c.WhiteAmount;
            float cover = phase == CeremonyPhase.Flash ? Mathf.Lerp(1.05f, 1.3f, Mathf.Sin(p * Mathf.PI))
                        : phase == CeremonyPhase.Reveal ? Mathf.Lerp(1.05f, 0f, Smooth(p))
                        : Mathf.Lerp(0f, 1.05f, w * w * w);   // nhấp nháy: lúc lộ bé, lúc trắng xóa
            float sx = Mathf.Max(_bodyR, _bodyH * 0.5f) * 2f * cover;
            _shell.localPosition = new Vector3(0f, _bodyH * 0.5f, 0f);
            _shell.localScale = new Vector3(sx, _bodyH * 1.15f * cover, sx);
        }

        /// <summary>Gỡ hết hình của lễ.</summary>
        public void End()
        {
            if (_root != null) Destroy(_root.gameObject);
            _root = null;
        }

        private void OnDestroy() => End();

        private void Sounds(EvolutionCeremony c, CeremonyPhase phase, float dt)
        {
            if (phase == CeremonyPhase.Spin && _lastPhase != CeremonyPhase.Spin) Sfx.Play(SoundId.UltCharge, 0.45f, _ultimate ? 0.9f : 1.05f);
            if (phase == CeremonyPhase.Flash && _lastPhase != CeremonyPhase.Flash) Sfx.Play(SoundId.Boom, 0.35f, 1.4f);
            if (phase == CeremonyPhase.Reveal && _lastPhase != CeremonyPhase.Reveal) Sfx.Play(SoundId.Treasure, 0.55f);
            if (phase != CeremonyPhase.Gather && phase != CeremonyPhase.Spin) return;
            _chimeT -= dt;
            if (_chimeT > 0f) return;
            // chuông lanh canh cao dần, dày dần theo lễ
            float k = Mathf.Clamp01(c.T / EvolutionCeremony.FlashAt);
            Sfx.Play(SoundId.Chime, 0.18f + 0.15f * k, 0.9f + 0.8f * k);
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

        private Transform Part(PrimitiveType type, Color glow)
        {
            Transform t = Prim.Make(type, _root, Vector3.zero, Vector3.zero, Color.white).transform;
            if (t.GetComponent<Renderer>() is Renderer r)
            {
                r.sharedMaterial = MaterialFactory.Glow(glow);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return t;
        }

        private static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }
    }
}
