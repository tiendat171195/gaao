using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Hình + tiếng của lễ tiến hóa ~10 giây (đồng hồ: <see cref="EvolutionCeremony"/>, hình: <see cref="EvolutionBloom"/>, C# thuần).
    /// 26/12 làm lại (Dat: "làm đẹp hơn, không hiện 1 cục bong bóng nữa, hiệu ứng thì tương tự"): vòng phép dấu chân mèo tự vẽ ra dưới chân và ôm theo
    /// mặt đất, dải lụa sáng từ xa lượn về cuốn quanh bé, rèm sáng dâng lên, cánh sen ánh sáng mọc rồi dựng lên quanh bé (mặt bé luôn lộ ra); bé lớn lên giữa đóa sen,
    /// hoa nở bung, tia nắng tỏa sau lưng, cánh hoa + dấu chân sáng rơi lả tả. Bé sáng dần từ viền lông vào trong (_Flash) nên lúc nào cũng còn ra hình bé.
    /// Toàn bộ là hạt sáng (GlowFx, 1 lần vẽ), không có khối cầu / đĩa nào.
    /// </summary>
    public sealed class EvolutionCeremonyFx : MonoBehaviour
    {
        internal static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static readonly int TintId = Shader.PropertyToID("_PawAIEvolve");
        private const int RibbonPoints = 22;

        private GlowFx _fx;
        private GardenCamera _cam;
        private float _unit = 0.45f, _unitGoal = 0.45f;
        private bool _ultimate;
        private CeremonyPhase _lastPhase;
        private float _chimeT, _sparkT, _petalT;
        private readonly List<Material> _flashMats = new List<Material>();
        private readonly List<Vector3> _pts = new List<Vector3>(64);
        private Color _gold, _white, _accent, _deep;

        /// <summary>Bé đang sáng bao nhiêu (0..1) — đặt vào _Flash của shader bé.</summary>
        public float Light { get; private set; }

        public static EvolutionCeremonyFx Attach(GameObject pet) =>
            pet.GetComponent<EvolutionCeremonyFx>() ?? pet.AddComponent<EvolutionCeremonyFx>();

        /// <summary>Màu nhấn của hoa + lụa: theo hệ bé sắp thành (Adult / Ultimate); còn nhỏ thì hồng đào.</summary>
        public static Color Accent(AdultForm form)
        {
            switch (form)
            {
                case AdultForm.Fire: return new Color(1f, 0.26f, 0.08f);
                case AdultForm.Water: return new Color(0.1f, 0.55f, 1f);
                case AdultForm.Light: return new Color(1f, 0.7f, 0.16f);
                case AdultForm.Steel: return new Color(0.4f, 0.62f, 0.95f);
                case AdultForm.Shadow: return new Color(0.5f, 0.2f, 1f);
                default: return new Color(1f, 0.28f, 0.5f);
            }
        }

        /// <summary>Dựng hiệu ứng (kích cỡ theo thân bé hiện tại) + tiếng chuông mở màn.</summary>
        public void Begin(bool ultimate, AdultForm form = AdultForm.None)
        {
            End();
            _ultimate = ultimate;
            _unit = _unitGoal = Measure(gameObject);
            // hạt tính bằng tọa độ thế giới: GlowFx gắn vào vườn, không gắn vào bé
            _fx = GlowFx.Create(transform.parent != null ? transform.parent : transform, 700);
            _fx.GroundHeight = GardenGround.Height;
            float gain = Mathf.Lerp(1f, 0.72f, Mathf.Clamp01(Shader.GetGlobalFloat("_PawAINight")));   // đêm nền tối sẵn: dịu lại cho khỏi chói
            Color a = Accent(form);
            _accent = GlowFx.Hdr(a, 1.5f * gain);
            _deep = GlowFx.Hdr(Color.Lerp(a, new Color(0.35f, 0.3f, 1f), 0.4f), 1.3f * gain);
            _gold = GlowFx.Hdr(ultimate ? new Color(1f, 0.6f, 0.14f) : new Color(1f, 0.7f, 0.28f), 1.8f * gain);
            _white = GlowFx.Hdr(new Color(1f, 0.97f, 0.9f), 2.1f * gain);
            Color tint = Color.Lerp(new Color(1f, 0.88f, 0.68f), a, 0.22f);
            Shader.SetGlobalVector(TintId, new Vector4(tint.r, tint.g, tint.b, gain));
            _lastPhase = CeremonyPhase.Idle;
            _chimeT = _sparkT = _petalT = 0f;
            Camera cam = Camera.main;
            _cam = cam != null ? cam.GetComponent<GardenCamera>() : null;
            Sfx.Play(SoundId.Discover, 0.5f);
        }

        /// <summary>Vẽ 1 khung hình theo đồng hồ lễ.</summary>
        public void Step(EvolutionCeremony c, float dt)
        {
            if (_fx == null || c == null || !c.Running) return;
            CeremonyPhase phase = c.Phase;
            bool entered = phase != _lastPhase;
            float t = c.T;
            if (c.Evolved && entered) _unitGoal = Measure(gameObject);   // bé vừa lớn: hoa, vòng phép nới theo thân mới
            _unit = Mathf.Lerp(_unit, _unitGoal, 1f - Mathf.Exp(-6f * dt));
            float u = _unit;
            Vector3 o = transform.position, heart = o + Vector3.up * u;
            _cam?.Cine(2.75f * u, u);
            Sounds(c, phase, dt);

            _fx.Veil(0.5f * EvolutionBloom.Dusk(t), new Color(0.006f, 0.008f, 0.035f));
            Circle(o, u, t);
            Curtains(o, u, t);
            Ribbons(o, u, t, dt);
            Flower(o, u, t);
            Drift(c, o, u, t, dt);
            if (t > EvolutionCeremony.FlashAt) Dawn(heart, u, t);

            // ---- bé sáng dần từ viền lông vào trong
            Light = c.WhiteAmount;
            SetFlash(Light);

            // ---- đúng lúc bé đổi hình (giây 8, giữa đóa sen): sáng lóa rất ngắn che khung thay model, sóng sáng loang trên đất
            if (phase == CeremonyPhase.Flash)
            {
                float veil = Mathf.Clamp01(1f - Mathf.Abs(t - EvolutionCeremony.EvolveAt - 0.03f) / 0.3f);
                _fx.Veil(0.8f * EvolutionBloom.Smooth(veil), new Color(1.7f, 1.55f, 1.3f));
                if (entered)
                {
                    _fx.Emit(new Glow { Pos = heart, Size = 1.5f * u, EndSize = 7f * u, Color = _white, EndColor = _gold, Life = 1.1f, FadeIn = 0.4f, Shape = GlowShape.Flare, Spin = 14f });
                }
            }
            if (phase == CeremonyPhase.Reveal && entered) Shower(o, heart, u);
            _lastPhase = phase;
        }

        // ------------------------------------------------------------------ từng lớp

        /// <summary>Vòng phép ôm mặt đất: viền dấu chân mèo tự vẽ ra, sao 8 cánh và vành trong quay ngược chiều nhau.</summary>
        private void Circle(Vector3 o, float u, float t)
        {
            float glow = EvolutionBloom.CircleGlow(t);
            if (glow <= 0.01f) return;
            float r = EvolutionBloom.CircleRadius(t) * u, sweep = EvolutionBloom.CircleSweep(t), beat = 0.86f + 0.14f * Mathf.Sin(t * 2.4f);
            Vector3 at = o + Vector3.up * 0.05f;
            _fx.Draw(new Glow { Pos = at, Size = r * 3f, Color = Fade(GlowFx.Hdr(_accent, 0.34f), glow * sweep), Shape = GlowShape.Dot, Facing = GlowFacing.Ground, Opacity = 0.1f });
            _fx.DrawRim(at, r * 0.79f, r, t * 11f, 16, GlowShape.Rim, Fade(_gold, glow * beat), 0.22f, sweep);
            _fx.DrawRim(at, r * 0.55f, r * 0.6f, 0f, 0, GlowShape.Streak, Fade(_accent, glow), 0.15f, sweep);
            float star = EvolutionBloom.Smooth((t - 0.9f) / 1.2f);   // sao 8 cánh: 8 nét nối các điểm trên vành
            if (star <= 0.01f) return;
            Color line = Fade(GlowFx.Hdr(_gold, 0.85f), glow * star);
            for (int k = 0; k < 8; k++)
            {
                float a = (k * 45f - t * 16f) * Mathf.Deg2Rad, b = a + 135f * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (r * 0.77f);
                var q = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * (r * 0.77f);
                _pts.Clear();
                for (int i = 0; i <= 7; i++)
                {
                    Vector3 v = o + Vector3.Lerp(p, q, i / 7f * star);
                    v.y = GardenGround.Height(v.x, v.z) + 0.05f;
                    _pts.Add(v);
                }
                _fx.DrawBand(_pts, 0.05f * u, line, 0.1f);
            }
        }

        /// <summary>Rèm sáng dâng lên quanh bé, nhiều sợi dày mỏng như cực quang, quay rất chậm.</summary>
        private void Curtains(Vector3 o, float u, float t)
        {
            float rise = EvolutionBloom.Smooth((t - 2.6f) / 3f), glow = rise * (1f - EvolutionBloom.Smooth((t - 8.3f) / 1f));
            if (glow <= 0.01f) return;
            for (int k = 0; k < 4; k++)
            {
                float a0 = k * 90f + t * 13f, r = (1.75f + 0.1f * Mathf.Sin(t * 1.3f + k)) * u;
                float h = (2.2f + 1.5f * rise + 0.5f * Mathf.Sin(t * 0.9f + k * 1.7f)) * u;
                _pts.Clear();
                for (int y = 0; y < 3; y++)
                    for (int x = 0; x < 8; x++)
                    {
                        float a = (a0 + x / 7f * 128f) * Mathf.Deg2Rad, wave = 1f + 0.05f * Mathf.Sin(t * 1.8f + x * 1.1f + y);
                        Vector3 v = o + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (r * wave * (1f + 0.08f * y));
                        v.y = (y == 0 ? GardenGround.Height(v.x, v.z) : o.y) + h * y * 0.5f;
                        _pts.Add(v);
                    }
                _fx.DrawPatch(_pts, 8, 3, GlowShape.Curtain, Fade(k % 2 == 0 ? GlowFx.Hdr(_gold, 0.6f) : GlowFx.Hdr(_accent, 0.85f), glow), 0.04f, true);
            }
        }

        /// <summary>5 dải lụa sáng + ngôi sao dẫn đầu mỗi dải, rắc bụi lấp lánh phía sau.</summary>
        private void Ribbons(Vector3 o, float u, float t, float dt)
        {
            float glow = EvolutionBloom.RibbonGlow(t);
            if (glow <= 0.01f) return;
            for (int i = 0; i < EvolutionBloom.Ribbons; i++)
            {
                _pts.Clear();
                for (int k = 0; k < RibbonPoints; k++)
                {
                    float at = t - EvolutionBloom.RibbonTail * (1f - k / (RibbonPoints - 1f));
                    if (at < 0f) continue;
                    _pts.Add(Place(o, u, EvolutionBloom.Ribbon(i, at)));
                }
                if (_pts.Count < 2) continue;
                Color c = i % 2 == 0 ? _gold : _accent;
                _fx.DrawRibbon(_pts, 0.3f * u, Fade(GlowFx.Hdr(c, 0.55f), glow), 0.1f);
                _fx.DrawRibbon(_pts, 0.085f * u, Fade(_white, glow), 0f);
                Vector3 head = _pts[_pts.Count - 1];
                _fx.Draw(new Glow { Pos = head, Size = 0.62f * u, Color = Fade(_white, glow), Shape = GlowShape.Flare, Angle = t * 60f + i * 30f });
                if (Random.value < dt * 26f)
                    _fx.Emit(new Glow { Pos = head + Random.insideUnitSphere * (0.08f * u), Vel = new Vector3(0f, -0.25f * u, 0f), Size = Random.Range(0.06f, 0.13f) * u, EndSize = 0f, Color = c,
                                        EndColor = _white, Life = Random.Range(0.5f, 1f), Shape = Random.value < 0.4f ? GlowShape.Star : GlowShape.Dot, Spin = 100f });
            }
        }

        /// <summary>Bông hoa ánh sáng: 2 tầng cánh mọc xòe, dựng lên quanh bé, rồi nở bung.</summary>
        private void Flower(Vector3 o, float u, float t)
        {
            BloomPose p = EvolutionBloom.At(t);
            if (p.Glow <= 0.01f || p.Grow <= 0.02f) return;
            const int Cols = 5, Rows = 9;
            for (int ring = 0; ring < 2; ring++)
            {
                int n = ring == 0 ? EvolutionBloom.OuterPetals : EvolutionBloom.InnerPetals;
                for (int i = 0; i < n; i++)
                {
                    _pts.Clear();
                    for (int y = 0; y < Rows; y++)
                        for (int x = 0; x < Cols; x++)
                        {
                            Vector3 v = Place(o, u, EvolutionBloom.Petal(p, ring, i, x / (Cols - 1f) * 2f - 1f, y / (Rows - 1f)));
                            v.y = Mathf.Max(v.y, GardenGround.Height(v.x, v.z) + 0.04f);
                            _pts.Add(v);
                        }
                    float shimmer = 0.88f + 0.12f * Mathf.Sin(t * 3.1f + i * 1.9f + ring);
                    Color c = ring == 0 ? Color.Lerp(_accent, _deep, 0.5f + 0.5f * Mathf.Sin(i * 2.4f)) : Color.Lerp(_gold, _accent, 0.35f);
                    _fx.DrawPatch(_pts, Cols, Rows, GlowShape.Petal, Fade(GlowFx.Hdr(c, ring == 0 ? 0.8f : 0.6f), p.Glow * shimmer), ring == 0 ? 0.42f : 0.25f);
                }
            }
        }

        /// <summary>Bụi sáng bay lên từ vòng phép (dày dần), thỉnh thoảng có cánh hoa xoáy lên theo.</summary>
        private void Drift(EvolutionCeremony c, Vector3 o, float u, float t, float dt)
        {
            if (t > EvolutionCeremony.EvolveAt) return;
            float k = t / EvolutionCeremony.EvolveAt, ring = EvolutionBloom.CircleRadius(t);
            _sparkT -= dt;
            while (_sparkT <= 0f)
            {
                _sparkT += 1f / Mathf.Lerp(9f, 44f, k);
                float a = Random.Range(0f, Mathf.PI * 2f), r = Mathf.Sqrt(Random.Range(0.15f, 1f)) * ring * u;
                Vector3 at = o + new Vector3(Mathf.Cos(a) * r, 0.06f, Mathf.Sin(a) * r);
                _fx.Emit(new Glow
                {
                    Pos = at, Vel = new Vector3(-Mathf.Sin(a) * 0.5f, Random.Range(0.7f, 1.9f), Mathf.Cos(a) * 0.5f) * u, Gravity = -0.25f * u, Drag = 0.5f,
                    Size = Random.Range(0.05f, 0.13f) * u, EndSize = 0f, Color = Random.value < 0.35f ? _white : Random.value < 0.5f ? _gold : _accent, EndColor = _gold,
                    Life = Random.Range(0.9f, 1.7f), FadeIn = 0.15f, Shape = Random.value < 0.3f ? GlowShape.Star : GlowShape.Dot, Spin = 90f, Angle = Random.Range(0f, 90f),
                });
            }
            _petalT -= dt;
            if (_petalT > 0f || t < 2f) return;
            _petalT = Mathf.Lerp(0.3f, 0.09f, k);
            float b = Random.Range(0f, Mathf.PI * 2f), far = Random.Range(1.3f, 2.3f) * u;
            LoosePetal(o + new Vector3(Mathf.Cos(b) * far, Random.Range(0.1f, 0.7f) * u, Mathf.Sin(b) * far),
                       new Vector3(-Mathf.Sin(b) * 1.4f, Random.Range(0.7f, 1.5f), Mathf.Cos(b) * 1.4f) * u, -0.2f * u, Random.Range(1f, 1.7f), u);
        }

        /// <summary>Tia nắng tỏa sau lưng bé lúc hoa nở, xoay chậm.</summary>
        private void Dawn(Vector3 heart, float u, float t)
        {
            Camera cam = Camera.main;
            float glow = EvolutionBloom.Smooth((t - 7.7f) / 0.6f) * (1f - EvolutionBloom.Smooth((t - 8.9f) / 1.05f));
            if (cam == null || glow <= 0.01f) return;
            Transform ct = cam.transform;
            Vector3 back = heart + ct.forward * (0.9f * u);
            for (int i = 0; i < 12; i++)
            {
                float a = (i * 30f + t * 9f) * Mathf.Deg2Rad, len = (3.1f + 0.9f * Mathf.Sin(i * 2.7f + t * 1.6f)) * u;
                Vector3 dir = ct.right * Mathf.Cos(a) + ct.up * Mathf.Sin(a);
                _fx.Draw(new Glow { Pos = back + dir * (len * 0.5f), Axis = dir * len, Size = (i % 2 == 0 ? 1.15f : 0.7f) * u,
                                    Color = Fade(GlowFx.Hdr(i % 3 == 0 ? _accent : _gold, 0.42f), glow), Shape = GlowShape.Ray, Facing = GlowFacing.Axis });
            }
            _fx.Draw(new Glow { Pos = back, Size = 4.2f * u, Color = Fade(GlowFx.Hdr(_gold, 0.4f), glow), Shape = GlowShape.Dot });
        }

        /// <summary>Hoa nở: 2 sóng sáng loang trên đất, cánh hoa tung lên rồi rơi lả tả, dấu chân + sao + vài trái tim.</summary>
        private void Shower(Vector3 o, Vector3 heart, float u)
        {
            Vector3 ground = o + Vector3.up * 0.05f;
            _fx.Emit(new Glow { Pos = ground, Size = 1.2f * u, EndSize = 8.5f * u, Color = _gold, EndColor = _accent, Life = 1.3f, Shape = GlowShape.Halo, Facing = GlowFacing.Ground, Opacity = 0.12f });
            _fx.Emit(new Glow { Pos = ground, Size = 0.6f * u, EndSize = 6f * u, Color = _white, EndColor = _gold, Life = 0.9f, Shape = GlowShape.Shock, Facing = GlowFacing.Ground });
            for (int i = 0; i < 30; i++)
            {
                float a = i / 30f * Mathf.PI * 2f + Random.Range(-0.1f, 0.1f), up = Random.Range(1.6f, 3.6f), side = Random.Range(0.8f, 2.6f);
                LoosePetal(heart + new Vector3(Mathf.Cos(a), 0.3f, Mathf.Sin(a)) * (0.5f * u), new Vector3(Mathf.Cos(a) * side, up, Mathf.Sin(a) * side) * u, 1.5f * u, Random.Range(1.6f, 2.8f), u);
            }
            _fx.Burst(heart, _gold, 46, 4.2f * u, 0.2f * u, 1.5f, _accent, gravity: 1.3f * u, drag: 1.7f, shape: GlowShape.Star);
            _fx.Burst(heart, _white, 26, 5.5f * u, 0.075f * u, 0.7f, null, drag: 2.6f, streaks: true);
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f + 0.3f;
                bool paw = i % 3 != 0;
                _fx.Emit(new Glow { Pos = heart, Vel = new Vector3(Mathf.Cos(a) * 1.9f, Random.Range(1.2f, 2.6f), Mathf.Sin(a) * 1.9f) * u, Gravity = 0.7f * u, Drag = 1.3f,
                                    Size = 0.3f * u, EndSize = 0.2f * u, Color = paw ? _gold : _accent, EndColor = _accent, Life = Random.Range(1.3f, 2f), FadeIn = 0.1f,
                                    Shape = paw ? GlowShape.Paw : GlowShape.Heart, Angle = Random.Range(-25f, 25f), Spin = Random.Range(-30f, 30f), Opacity = 0.35f });
            }
        }

        private void LoosePetal(Vector3 at, Vector3 vel, float gravity, float life, float u)
        {
            _fx.Emit(new Glow
            {
                Pos = at, Vel = vel, Gravity = gravity, Drag = 1.1f, Size = Random.Range(0.16f, 0.3f) * u, EndSize = 0.1f * u, Life = life, FadeIn = 0.12f,
                Color = Random.value < 0.6f ? _accent : _gold, EndColor = _accent, Shape = GlowShape.Petal, Angle = Random.Range(0f, 360f), Spin = Random.Range(-160f, 160f), Opacity = 0.35f,
            });
        }

        private static Vector3 Place(Vector3 o, float u, System.Numerics.Vector3 p) => new Vector3(o.x + p.X * u, o.y + p.Y * u, o.z + p.Z * u);

        private static Color Fade(Color c, float a)
        {
            c.a *= Mathf.Clamp01(a);
            return c;
        }

        // ------------------------------------------------------------------ dọn, vật liệu, tiếng

        /// <summary>Gỡ hiệu ứng, bé về màu thường. Hạt còn bay thì để GlowFx tự tắt rồi mới hủy.</summary>
        public void End()
        {
            Light = 0f;
            SetFlash(0f);
            _flashMats.Clear();
            _cam?.EndCine();
            _cam = null;
            if (_fx != null) Destroy(_fx.gameObject, 3f);
            _fx = null;
        }

        private void OnDestroy() => End();

        /// <summary>Đặt độ sáng lên mọi vật liệu của bé có _Flash (tìm lại mỗi khung: lúc đổi giai đoạn bé dựng model mới).</summary>
        private void SetFlash(float amount) => SetFlash(gameObject, amount, _flashMats);

        internal static void SetFlash(GameObject pet, float amount, List<Material> found)
        {
            FindFlash(pet, found);
            for (int i = 0; i < found.Count; i++) found[i].SetFloat(FlashId, amount);
        }

        internal static void FindFlash(GameObject pet, List<Material> found)
        {
            found.Clear();
            foreach (Renderer r in pet.GetComponentsInChildren<Renderer>(true))   // cả phần đang ẩn: tắt lễ mà sót thì bé trắng sáng mãi
                foreach (Material m in r.sharedMaterials)
                    if (m != null && m.HasProperty(FlashId)) found.Add(m);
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

        /// <summary>Nửa thân bé (mét): cỡ của mọi hiệu ứng quanh bé.</summary>
        internal static float Measure(GameObject pet)
        {
            Vector3 foot = pet.transform.position;
            var b = new Bounds(foot + Vector3.up * 0.4f, Vector3.one * 0.6f);
            bool any = false;
            // model thật (Hunyuan) là SkinnedMeshRenderer; không có thì lấy mọi hình (thú tạm), bỏ hiệu ứng (bóng, hạt)
            foreach (SkinnedMeshRenderer r in pet.GetComponentsInChildren<SkinnedMeshRenderer>(false))
            {
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            if (!any)
                foreach (Renderer r in pet.GetComponentsInChildren<Renderer>(false))
                {
                    if (r is ParticleSystemRenderer || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off) continue;
                    if (!any) { b = r.bounds; any = true; }
                    else b.Encapsulate(r.bounds);
                }
            float high = Mathf.Clamp(b.max.y - foot.y, 0.35f, 2.2f), wide = Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z), 0.2f, 1.4f);
            return Mathf.Max(wide * 0.85f, high * 0.5f);
        }
    }
}
