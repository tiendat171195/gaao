using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Pet.View
{
    /// <summary>Bong bóng nghĩ của nhu cầu (khớp PawAI.Garden.NeedBubble nhưng ở tầng hình để không phụ thuộc vườn).</summary>
    public enum NeedIcon { None = 0, BrokenHeart = 1, Moon = 2, Droplet = 3 }

    /// <summary>
    /// Phase 24 — hiệu ứng "bé nói nhu cầu" (không chữ, không thanh số), đọc được từ camera trên cao trên điện thoại:
    ///   bong bóng tim vỡ (buồn) · mặt trăng (mệt) · giọt nước (dơ) — thiếu nặng thì to hơn, nhấp nháy + dấu "!" đỏ;
    ///   bụng sôi: nét sóng ở bụng + tiếng ọt ọt · thở dài: làn hơi xám · gãi: lông bay + tiếng sột soạt · rũ bụi: đám bụi nâu;
    ///   buồn nặng: nước mắt rơi · dơ: làn khói mùi xanh bốc lên từ lưng (<see cref="StinkPlume"/>) · dơ nặng: dấu chân bùn · ăn: vụn đồ ăn văng · chạy nhanh / phanh: bụi ở chân ·
    ///   vui: nốt nhạc bay.
    /// Dựng bằng khối cơ bản, gốc riêng (không làm con của thú) như <see cref="PetMoodFx"/>. Khói mùi + nét sóng bụng là dải mềm vẽ chung 1 lượt qua
    /// <see cref="GlowFx"/>, không đổ bóng (29/12: trước ghép từ 4 thanh hộp rời nhau, nhìn như lỗi UI).
    /// </summary>
    public sealed class PetNeedFx : MonoBehaviour
    {
        private sealed class Bit
        {
            public Transform T;
            public Vector3 Pos, Vel;
            public float Age, Life, Size;
            public bool Gravity, Face;
        }

        private IPetAvatar _avatar;
        private Transform _root;
        private Camera _cam;
        private readonly List<Bit> _bits = new List<Bit>();
        private readonly Queue<Transform> _prints = new Queue<Transform>();
        private readonly Dictionary<NeedIcon, Transform> _bubbles = new Dictionary<NeedIcon, Transform>();
        private Transform _alert;
        private NeedIcon _icon;
        private float _iconT = -1f, _iconHold;
        private bool _iconUrgent;
        private bool _tears, _stink, _mud;
        private float _tearT, _rumbleT = -1f;
        private readonly StinkPlume _plume = new StinkPlume();
        private GlowFx _soft;
        private readonly List<Vector3> _softPts = new List<Vector3>();
        private readonly List<Color> _softCols = new List<Color>();
        private Vector3 _lastPrint;
        private bool _printLeft;

        private const int MaxBits = 90, MaxPrints = 22;

        public void Init(IPetAvatar avatar)
        {
            _avatar = avatar;
            if (_root == null) _root = new GameObject("PetNeedFx").transform;
            _lastPrint = transform.position;
        }

        /// <summary>Hiện bong bóng nghĩ (`urgent` = thiếu nặng: to hơn, nhấp nháy, có dấu "!").</summary>
        public void Bubble(NeedIcon icon, bool urgent)
        {
            if (_root == null || icon == NeedIcon.None) return;
            if (!_bubbles.TryGetValue(icon, out Transform b))
            {
                b = MakeBubble(icon);
                _bubbles[icon] = b;
            }
            foreach (KeyValuePair<NeedIcon, Transform> kv in _bubbles) kv.Value.localScale = Vector3.zero;
            _icon = icon;
            _iconT = 0f;
            _iconUrgent = urgent;
            _iconHold = urgent ? 2.4f : 1.8f;
        }

        /// <summary>Bụng sôi: nét sóng nháy ở bụng + tiếng ọt ọt.</summary>
        public void Rumble()
        {
            if (_root == null) return;
            _rumbleT = 0f;
            Sfx.PlayVaried(SoundId.Rumble, 0.5f, 0.06f);
        }

        /// <summary>Thở dài: làn hơi xám nhạt bay ra từ mũi + tiếng "haaa".</summary>
        public void Sigh()
        {
            if (_root == null || _avatar == null) return;
            Vector3 m = _avatar.MouthPosition;
            Vector3 fwd = Flat(transform.forward);
            for (int i = 0; i < 5; i++)
                Spawn(PrimitiveType.Sphere, Prim.Hex("#DCE3EA"), m + fwd * 0.05f, fwd * Random.Range(0.25f, 0.45f) + new Vector3(Random.Range(-0.08f, 0.08f), -0.05f, 0f),
                      Random.Range(0.06f, 0.1f), 1.1f, delay: i * 0.08f);
            Sfx.PlayVaried(SoundId.Sigh, 0.45f, 0.05f);
        }

        /// <summary>Gãi: lông + bụi nhỏ bay ra từ mạn sườn + tiếng sột soạt.</summary>
        public void Scratch(Color fur)
        {
            if (_root == null) return;
            Vector3 side = transform.position + Vector3.up * 0.45f + transform.right * 0.28f - Flat(transform.forward) * 0.1f;
            for (int i = 0; i < 10; i++)
            {
                bool dust = i % 3 == 0;
                Vector3 v = transform.right * Random.Range(0.4f, 0.9f) + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.3f, 0.8f), Random.Range(-0.3f, 0.3f));
                Spawn(PrimitiveType.Sphere, dust ? Prim.Hex("#9C8468") : fur, side, v, dust ? 0.05f : 0.035f, 1f, gravity: true, delay: i * 0.12f);
            }
            Sfx.PlayVaried(SoundId.Scratch, 0.4f, 0.08f);
        }

        /// <summary>Rũ bụi: đám bụi nâu tung ra quanh thân.</summary>
        public void ShakeDust()
        {
            if (_root == null) return;
            Vector3 c = transform.position + Vector3.up * 0.45f;
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), Random.Range(0.1f, 0.5f), Mathf.Sin(a));
                Spawn(PrimitiveType.Sphere, Prim.Hex(i % 2 == 0 ? "#A58B6C" : "#7E6A52"), c + dir * 0.2f, dir * Random.Range(0.6f, 1.1f),
                      Random.Range(0.06f, 0.1f), 0.9f, delay: Random.Range(0f, 0.25f));
            }
            Sfx.Play(SoundId.ShakeFur, 0.45f);
        }

        /// <summary>Nhai: vụn đồ ăn văng ra từ miệng.</summary>
        public void Crumbs(bool porridge = false)
        {
            if (_root == null || _avatar == null) return;
            Vector3 m = _avatar.MouthPosition;
            for (int i = 0; i < 6; i++)
            {
                Color c = porridge ? Prim.Hex("#FFF3D6") : Prim.Hex(i % 2 == 0 ? "#E2463F" : "#FFE9B8");
                Vector3 v = new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.6f, 1.2f), Random.Range(-0.6f, 0.6f));
                Spawn(PrimitiveType.Cube, c, m, v, Random.Range(0.025f, 0.04f), 0.8f, gravity: true);
            }
        }

        /// <summary>Bụi ở chân (phi nhanh, phanh gấp, bật nhảy).</summary>
        public void Dust(int count = 5)
        {
            if (_root == null) return;
            Vector3 feet = transform.position + Vector3.up * 0.05f;
            for (int i = 0; i < count; i++)
            {
                Vector3 v = -Flat(transform.forward) * Random.Range(0.2f, 0.6f) + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.2f, 0.5f), Random.Range(-0.3f, 0.3f));
                Spawn(PrimitiveType.Sphere, Prim.Hex("#CDBB98"), feet + Random.insideUnitSphere * 0.12f, v, Random.Range(0.06f, 0.11f), 0.7f);
            }
        }

        /// <summary>Vui: 2 nốt nhạc bay lên + tiếng kêu vui khe khẽ.</summary>
        public void Notes()
        {
            if (_root == null || _avatar == null) return;
            Vector3 h = _avatar.HeadTop;
            for (int i = 0; i < 2; i++)
            {
                Bit b = Spawn(null, default, h + new Vector3(0.12f + i * 0.1f, 0.05f, 0f), new Vector3(0.1f, 0.4f, 0f), 1f, 2f, face: true, delay: i * 0.35f);
                if (b != null) BuildNote(b.T, i == 0 ? Prim.Hex("#7C6CF2") : Prim.Hex("#F27CA8"));
            }
            PetVoicePlayer.Play(VoiceMood.Happy, 0.22f, 0.12f);
        }

        /// <summary>Buồn nặng: nước mắt rơi lã chã · dơ: khói mùi · dơ nặng: dấu chân bùn.</summary>
        public void SetLasting(bool tears, bool stink, bool mud)
        {
            _tears = tears;
            _stink = stink;
            if (mud && !_mud) _lastPrint = transform.position;
            _mud = mud;
        }

        private void Update()
        {
            if (_root == null || _avatar == null) return;
            if (_cam == null) _cam = Camera.main;
            float dt = Time.deltaTime;
            Vector3 head = _avatar.HeadTop;

            // ---- bong bóng nhu cầu ----
            if (_iconT >= 0f && _bubbles.TryGetValue(_icon, out Transform bubble))
            {
                _iconT += dt;
                float s = _iconT < 0.2f ? EaseOutBack(_iconT / 0.2f) : _iconT < _iconHold ? 1f : 1f - Mathf.Clamp01((_iconT - _iconHold) / 0.2f);
                float pulse = _iconUrgent ? 1.25f + Mathf.Sin(_iconT * 10f) * 0.08f : 1f;
                bubble.localScale = Vector3.one * s * pulse;
                bubble.position = head + Vector3.up * (0.3f + Mathf.Sin(_iconT * 5f) * 0.02f) + Vector3.left * 0.2f;
                Billboard(bubble);
                if (_alert == null) _alert = MakeAlert();
                _alert.localScale = _iconUrgent ? Vector3.one * s * (1f + Mathf.Abs(Mathf.Sin(_iconT * 8f)) * 0.25f) : Vector3.zero;
                _alert.position = bubble.position + Vector3.up * 0.28f * pulse + Vector3.right * 0.2f * pulse;
                Billboard(_alert);
                if (_iconT >= _iconHold + 0.2f)
                {
                    _iconT = -1f;
                    bubble.localScale = Vector3.zero;
                    _alert.localScale = Vector3.zero;
                }
            }

            // ---- bụng sôi: 3 nét sóng nháy cạnh bụng ----
            if (_rumbleT >= 0f)
            {
                _rumbleT += dt;
                if (_rumbleT >= RumbleBeats * RumbleBeat + RumbleLife) _rumbleT = -1f;
                else DrawRumble();
            }

            // ---- nước mắt ----
            if (_tears)
            {
                _tearT -= dt;
                if (_tearT <= 0f)
                {
                    _tearT = Random.Range(0.5f, 0.9f);
                    Vector3 eye = Vector3.Lerp(head, _avatar.MouthPosition, 0.55f) + transform.right * (Random.value < 0.5f ? -0.09f : 0.09f) + Flat(transform.forward) * 0.04f;
                    Spawn(PrimitiveType.Sphere, Prim.Hex("#7CC4FF"), eye, new Vector3(0f, -0.1f, 0f) + Flat(transform.forward) * 0.05f, 0.045f, 0.9f, gravity: true, stretch: true);
                }
            }

            // ---- mùi hôi: làn khói xanh lượn lên từ lưng ----
            if (_stink || _plume.Alive)
            {
                float tall = Mathf.Max(0.2f, head.y - transform.position.y);
                Vector3 back = transform.position + Vector3.up * (tall * 0.52f) - Flat(transform.forward) * (tall * 0.18f);
                _plume.Step(dt, _stink, N(back), N(Flat(transform.right)), N(Flat(transform.forward)), tall / 0.8f);
                DrawStink();
            }

            // ---- dấu chân bùn ----
            if (_mud)
            {
                Vector3 p = transform.position;
                if ((p - _lastPrint).sqrMagnitude > 0.3f * 0.3f)
                {
                    _lastPrint = p;
                    _printLeft = !_printLeft;
                    Print(p + transform.right * (_printLeft ? -0.1f : 0.1f), transform.rotation);
                }
            }

            // ---- các mẩu bay ----
            for (int i = _bits.Count - 1; i >= 0; i--)
            {
                Bit b = _bits[i];
                b.Age += dt;
                if (b.Age < 0f)
                {
                    b.T.localScale = Vector3.zero;
                    continue;
                }
                float t = b.Age / b.Life;
                if (t >= 1f)
                {
                    Destroy(b.T.gameObject);
                    _bits.RemoveAt(i);
                    continue;
                }
                if (b.Gravity) b.Vel += Vector3.down * 3.2f * dt;
                b.Vel *= 1f - 1.2f * dt * (b.Gravity ? 0.3f : 1f);
                b.Pos += b.Vel * dt;
                if (b.Pos.y < 0.02f)
                {
                    b.Pos.y = 0.02f;
                    b.Vel = Vector3.zero;
                }
                b.T.position = b.Pos;
                float fade = t > 0.7f ? (1f - t) / 0.3f : 1f;
                float grow = t < 0.12f ? t / 0.12f : 1f;
                b.T.localScale = Vector3.one * b.Size * fade * grow;
                if (b.Face) Billboard(b.T);
            }
        }

        private void Print(Vector3 ground, Quaternion rot)
        {
            Transform p = Prim.Group(_root, "MudPrint");
            p.SetPositionAndRotation(new Vector3(ground.x, 0.012f, ground.z), rot);
            Color mud = Prim.Hex("#5A4632");
            Prim.Make(PrimitiveType.Cylinder, p, Vector3.zero, new Vector3(0.09f, 0.003f, 0.1f), mud);
            for (int k = 0; k < 3; k++)
                Prim.Make(PrimitiveType.Cylinder, p, new Vector3((k - 1) * 0.045f, 0f, 0.075f), new Vector3(0.035f, 0.003f, 0.035f), mud);
            _prints.Enqueue(p);
            while (_prints.Count > MaxPrints)
            {
                Transform old = _prints.Dequeue();   // dấu cũ thường đã tự mờ và bị hủy ở FadePrint
                if (old != null) Destroy(old.gameObject);
            }
            StartCoroutine(FadePrint(p));
        }

        private System.Collections.IEnumerator FadePrint(Transform p)
        {
            yield return new WaitForSeconds(7f);
            float t = 0f;
            while (p != null && t < 1f)
            {
                t += Time.deltaTime / 1.5f;
                p.localScale = Vector3.one * (1f - t);
                yield return null;
            }
            if (p != null) Destroy(p.gameObject);
        }

        private Bit Spawn(PrimitiveType? type, Color c, Vector3 pos, Vector3 vel, float size, float life,
                          bool gravity = false, bool face = false, float delay = 0f, bool stretch = false)
        {
            if (_bits.Count >= MaxBits) return null;
            Transform t;
            if (type.HasValue)
            {
                Vector3 shape = stretch ? new Vector3(0.75f, 1.2f, 0.75f) : Vector3.one;
                t = Prim.Group(_root, "Bit");
                Prim.Make(type.Value, t, Vector3.zero, shape, c, smoothness: 0.5f);
            }
            else t = Prim.Group(_root, "Glyph");
            t.position = pos;
            t.localScale = Vector3.zero;
            var b = new Bit { T = t, Pos = pos, Vel = vel, Life = life, Size = size, Gravity = gravity, Face = face, Age = -delay };
            _bits.Add(b);
            return b;
        }

        // ------------------------------------------------------------------ dựng hình

        private Transform MakeBubble(NeedIcon icon)
        {
            Transform b = Prim.Group(_root, "NeedBubble_" + icon);
            Color white = Prim.Hex("#FFFFFF");
            Prim.Make(PrimitiveType.Sphere, b, Vector3.zero, new Vector3(0.38f, 0.32f, 0.07f), white, smoothness: 0.3f);
            Prim.Make(PrimitiveType.Sphere, b, new Vector3(0.12f, -0.18f, 0f), new Vector3(0.08f, 0.08f, 0.05f), white, smoothness: 0.3f);
            Prim.Make(PrimitiveType.Sphere, b, new Vector3(0.18f, -0.25f, 0f), new Vector3(0.045f, 0.045f, 0.03f), white, smoothness: 0.3f);
            switch (icon)
            {
                case NeedIcon.BrokenHeart:   // tim hồng tách đôi, 2 nửa lệch nhau
                {
                    Color c = Prim.Hex("#E0506E");
                    Transform l = Prim.Group(b, "L", new Vector3(-0.018f, 0f, -0.045f));
                    l.localRotation = Quaternion.Euler(0f, 0f, 12f);
                    Prim.Make(PrimitiveType.Sphere, l, new Vector3(-0.035f, 0.025f, 0f), Vector3.one * 0.08f, c, smoothness: 0.6f);
                    Prim.Make(PrimitiveType.Cube, l, new Vector3(-0.01f, -0.02f, 0f), new Vector3(0.05f, 0.07f, 0.04f), c, rotation: Quaternion.Euler(0f, 0f, 45f));
                    Transform r = Prim.Group(b, "R", new Vector3(0.018f, -0.01f, -0.045f));
                    r.localRotation = Quaternion.Euler(0f, 0f, -12f);
                    Prim.Make(PrimitiveType.Sphere, r, new Vector3(0.035f, 0.025f, 0f), Vector3.one * 0.08f, c, smoothness: 0.6f);
                    Prim.Make(PrimitiveType.Cube, r, new Vector3(0.01f, -0.02f, 0f), new Vector3(0.05f, 0.07f, 0.04f), c, rotation: Quaternion.Euler(0f, 0f, 45f));
                    break;
                }
                case NeedIcon.Moon:   // trăng lưỡi liềm vàng + 1 ngôi sao nhỏ
                {
                    Prim.Make(PrimitiveType.Sphere, b, new Vector3(-0.01f, 0f, -0.04f), new Vector3(0.15f, 0.15f, 0.04f), Prim.Hex("#F6C945"), smoothness: 0.5f);
                    Prim.Make(PrimitiveType.Sphere, b, new Vector3(0.035f, 0.03f, -0.055f), new Vector3(0.13f, 0.13f, 0.04f), white, smoothness: 0.3f);
                    Prim.Make(PrimitiveType.Cube, b, new Vector3(0.08f, -0.05f, -0.05f), new Vector3(0.03f, 0.03f, 0.02f), Prim.Hex("#F6C945"), rotation: Quaternion.Euler(0f, 0f, 45f));
                    break;
                }
                default:   // giọt nước xanh (đòi tắm)
                {
                    Color c = Prim.Hex("#3FA3F0");
                    Prim.Make(PrimitiveType.Sphere, b, new Vector3(0f, -0.025f, -0.045f), new Vector3(0.12f, 0.12f, 0.04f), c, smoothness: 0.8f);
                    Prim.Make(PrimitiveType.Cube, b, new Vector3(0f, 0.035f, -0.045f), new Vector3(0.06f, 0.06f, 0.035f), c, smoothness: 0.8f, rotation: Quaternion.Euler(0f, 0f, 45f));
                    Prim.Make(PrimitiveType.Sphere, b, new Vector3(-0.025f, -0.01f, -0.07f), new Vector3(0.025f, 0.04f, 0.01f), white, smoothness: 0.9f);
                    break;
                }
            }
            b.localScale = Vector3.zero;
            return b;
        }

        private Transform MakeAlert()
        {
            Transform a = Prim.Group(_root, "NeedAlert");
            Color red = Prim.Hex("#E53935");
            Prim.Make(PrimitiveType.Cube, a, new Vector3(0f, 0.03f, 0f), new Vector3(0.035f, 0.1f, 0.02f), red);
            Prim.Make(PrimitiveType.Sphere, a, new Vector3(0f, -0.05f, 0f), Vector3.one * 0.04f, red);
            a.localScale = Vector3.zero;
            return a;
        }

        // ------------------------------------------------------------------ dải mềm (khói mùi, nét sóng bụng)

        private const int SoftCols = 7, RumbleBeats = 3;
        private const float RumbleBeat = 0.3f, RumbleLife = 0.45f;

        /// <summary>Màu tuyến tính. Hạt sáng không nhận nắng nên đêm phải tự dịu, không thì khói phát sáng như ma trơi.</summary>
        private static readonly Color StinkDay = new Color(0.38f, 0.55f, 0.17f), StinkNight = new Color(0.095f, 0.155f, 0.065f),
                                      RumbleDay = new Color(0.9f, 0.46f, 0.05f), RumbleNight = new Color(0.42f, 0.22f, 0.04f);

        private bool SoftReady()
        {
            if (_soft == null) _soft = GlowFx.Create(_root, 128);
            return _soft.Ready && _cam != null;
        }

        /// <summary>0 = đêm, 1 = trưa: theo ánh trời của vườn nên chiều tà, trời mưa cũng dịu đúng.</summary>
        private static float DayNow
        {
            get
            {
                Color sky = RenderSettings.ambientSkyColor.linear, side = RenderSettings.ambientEquatorColor.linear;
                float k = Mathf.Clamp01(((sky.g + side.g) / 0.74f - 0.16f) / 0.84f);
                return Mathf.Pow(k, 1.6f);
            }
        }

        private void DrawStink()
        {
            if (!SoftReady()) return;
            float day = DayNow, thick = Mathf.Lerp(1f, 1.2f, day);   // nền trưa sáng: khói đậm hơn chút mới thấy
            Color c = Color.Lerp(StinkNight, StinkDay, day);
            Vector3 fwd = _cam.transform.forward, eye = _cam.transform.position;
            // máy quay lùi xa thì khói to thêm chút cho còn đọc được
            float far = Mathf.Clamp((transform.position - eye).magnitude / 12.5f, 1f, 1.45f);
            for (int s = 0; s < StinkPlume.Strands; s++)
            {
                int n = _plume.Count(s);
                if (n < 3) continue;
                _softPts.Clear();
                _softCols.Clear();
                System.Numerics.Vector3 lean = _plume.Lean(s);
                Vector3 across = Vector3.Cross(new Vector3(lean.X, lean.Y, lean.Z), fwd);
                across = across.sqrMagnitude > 1e-8f ? across.normalized : _cam.transform.right;
                Vector3 prev = StinkAt(s, 0, across, far, out float width, out float alpha), at = prev;
                for (int k = 0; k < n; k++)
                {
                    float w = 0f, a = 0f;
                    Vector3 next = k + 1 < n ? StinkAt(s, k + 1, across, far, out w, out a) : at;
                    AddSoft(at, next - prev, width * far, c, alpha * 0.42f * thick, eye);   // sợi giữa: mắt đọc ra 1 làn liền
                    if (alpha > 0.02f)   // bông khói xù bọc ngoài sợi
                        _soft.Draw(new Glow { Pos = at, Size = width * far * 1.9f, Color = new Color(c.r, c.g, c.b, alpha * 0.2f * thick), Opacity = 1f, Shape = GlowShape.Smoke, Angle = _plume.Twist(s, k) });
                    prev = at;
                    at = next;
                    width = w;
                    alpha = a;
                }
                _soft.DrawSheet(_softPts, _softCols, SoftCols, 1f);
            }
        }

        private Vector3 StinkAt(int strand, int k, Vector3 across, float far, out float width, out float alpha)
        {
            _plume.Sample(strand, k, out System.Numerics.Vector3 p, out float sway, out width, out alpha);
            return new Vector3(p.X, p.Y, p.Z) + across * (sway * far);
        }

        /// <summary>Bụng sôi: từng nét sóng nằm ngang 1 hơi liền, bên phải rồi bên trái bụng, trôi nhẹ lên và tắt.</summary>
        private void DrawRumble()
        {
            if (!SoftReady()) return;
            Color c = Color.Lerp(RumbleNight, RumbleDay, DayNow);
            Vector3 right = _cam.transform.right, up = _cam.transform.up, eye = _cam.transform.position;
            for (int i = 0; i < RumbleBeats; i++)
            {
                float t = (_rumbleT - i * RumbleBeat) / RumbleLife;
                if (t <= 0f || t >= 1f) continue;
                Vector3 mid = transform.position + Vector3.up * (0.32f + 0.07f * t) + transform.right * (i % 2 == 0 ? 0.32f : -0.32f);
                float show = Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((1f - t) / 0.35f);
                _softPts.Clear();
                _softCols.Clear();
                const int n = 21;
                for (int k = 0; k < n; k++)
                {
                    float u = k / (n - 1f), turn = u * Mathf.PI * 4f + t * 5f, ends = Mathf.Clamp01(Mathf.Min(u, 1f - u) * 5f);
                    Vector3 at = mid + right * ((u - 0.5f) * 0.26f) + up * (Mathf.Sin(turn) * 0.024f);
                    AddSoft(at, right * 0.26f + up * (Mathf.Cos(turn) * 0.024f * Mathf.PI * 4f), 0.034f * (0.5f + 0.5f * ends), c, show * ends, eye);
                }
                _soft.DrawSheet(_softPts, _softCols, SoftCols, 1f);
            }
        }

        /// <summary>1 hàng ngang của dải: giữa đặc, 2 mép tan dần, mặt dải quay về máy quay.</summary>
        private void AddSoft(Vector3 at, Vector3 along, float width, Color c, float alpha, Vector3 eye)
        {
            Vector3 side = Vector3.Cross(at - eye, along);
            side = side.sqrMagnitude > 1e-10f ? side.normalized * (width * 0.5f) : Vector3.zero;
            for (int x = 0; x < SoftCols; x++)
            {
                float v = x / (SoftCols - 1f) * 2f - 1f, soft = 1f - v * v;
                _softPts.Add(at + side * v);
                _softCols.Add(new Color(c.r, c.g, c.b, alpha * soft * soft));
            }
        }

        private static System.Numerics.Vector3 N(Vector3 v) => new System.Numerics.Vector3(v.x, v.y, v.z);

        private static void BuildNote(Transform t, Color c)
        {
            Prim.Make(PrimitiveType.Sphere, t, new Vector3(0f, 0f, 0f), new Vector3(0.07f, 0.055f, 0.02f), c, rotation: Quaternion.Euler(0f, 0f, 20f));
            Prim.Make(PrimitiveType.Cube, t, new Vector3(0.03f, 0.08f, 0f), new Vector3(0.012f, 0.16f, 0.01f), c);
            Prim.Make(PrimitiveType.Cube, t, new Vector3(0.055f, 0.145f, 0f), new Vector3(0.05f, 0.02f, 0.01f), c, rotation: Quaternion.Euler(0f, 0f, -25f));
        }

        private void Billboard(Transform t)
        {
            if (_cam == null) return;
            Vector3 d = t.position - _cam.transform.position;
            if (d.sqrMagnitude > 1e-6f) t.rotation = Quaternion.LookRotation(d);
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }

        private void OnDestroy()
        {
            if (_root != null) Destroy(_root.gameObject);
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
