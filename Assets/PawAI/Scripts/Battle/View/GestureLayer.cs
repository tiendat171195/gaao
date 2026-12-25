using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Lớp hình của thao tác tay trong trận 1vs1 / Leo tháp (G60); Săn quái chỉ mượn chữ nhỏ cạnh ngón tay. Chỉ hiển thị, không nhận chạm.
    ///  * <b>Vệt ngón tay</b> 2 lớp (quầng màu hệ + lõi trắng) như nét cọ; đang vẽ ấn thì vệt sáng vàng lấp lánh.
    ///  * <b>Bảng ấn</b> to, mờ, giữa màn: nét ấn có sao chổi chạy đúng chiều vẽ, chấm xanh chỗ bắt đầu, mũi tên chỗ kết thúc,
    ///    tên chiêu bên dưới (kiểu Okami / Magic Touch). Hiện lúc chiêu vừa sẵn sàng mà người chơi chưa vẽ trúng lần nào, hoặc vừa vẽ gần giống.
    ///  * <b>Vẽ trúng</b>: ấn mẫu bừng sáng đúng chỗ vừa vẽ rồi thu lại, chữ "Hoàn hảo!" / "Tạm".
    ///  * <b>Vuốt lướt</b>: vệt gió ngắn theo hướng vuốt.
    /// </summary>
    public sealed class GestureLayer : MonoBehaviour
    {
        private const int TrailDots = 44;
        private static readonly Color Gold = Prim.Hex("#FFE27A");

        private sealed class Flash
        {
            public RectTransform Root;
            public RuneGlyph Glyph;
            public Image Ring;
            public Text Label;
            public float T, Life;
            public Vector2 Drift;
        }

        private Canvas _canvas;
        private readonly Image[] _glow = new Image[TrailDots], _core = new Image[TrailDots];
        private readonly List<Vector2> _trail = new List<Vector2>(64);
        private Color _color = Color.white;
        private bool _down, _drawing;
        private RectTransform _guideRoot;
        private float _labelFloor;
        private RuneGlyph _guide;
        private Text _guideLabel, _guideHow;
        private Image _guideBack;
        private float _guideT, _guideA, _guideScale = 1f;
        // nét sáng của lá bùa vừa chọn (Dat 25/12)
        private const float TraceSize = 400f;
        private RectTransform _traceRoot;
        private RuneGlyph _trace;
        private Image _traceBack;
        private Text _traceHow;
        private Vector2 _traceFrom, _traceAt;
        private float _tracePx, _traceA, _traceFly;
        private bool _traceOn;
        private readonly List<Flash> _flashes = new List<Flash>();
        private float _runeUntil;

        /// <summary>Ấn vừa vẽ còn đang bừng sáng giữa màn (đừng hiện bảng mẫu chồng lên).</summary>
        public bool RuneShown => Time.unscaledTime < _runeUntil;

        public static GestureLayer Create(Transform parent, int order = 39)
        {
            var go = new GameObject("GestureLayer");
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<GestureLayer>();
            l.Build(order);
            return l;
        }

        private float K => _canvas != null && _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f;

        private void Build(int order)
        {
            RectTransform safe = Ui.Canvas("GestureCanvas", order, out _canvas, transform);
            Destroy(_canvas.GetComponent<GraphicRaycaster>());   // không bắt chạm
            Transform full = _canvas.transform;
            for (int i = 0; i < TrailDots; i++)
            {
                _glow[i] = Dot(full, UiSprites.SoftGlow(), "TrailGlow");
                _core[i] = Dot(full, UiSprites.Dot(), "TrailCore");
            }

            // bảng ấn: thấp hơn giữa màn một chút (chỗ ngón cái hay vẽ), có quầng tối mềm phía sau cho nổi trên cảnh
            _guideRoot = Ui.Node(safe, "RuneGuide");
            Ui.Place(_guideRoot, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(520f, 620f));
            Image back = _guideBack = Ui.Img(_guideRoot, UiSprites.SoftGlow(), new Color(0.05f, 0.03f, 0.12f, 0.55f), "Back");
            Ui.Place(back.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(720f, 720f));
            _guide = new RuneGlyph(_guideRoot, 340f, 16f, true, "Glyph");
            Ui.Place(_guide.Root, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(340f, 340f));
            _guideHow = Ui.Fit(BattleUi.Outlined(_guideRoot, "", 30, new Color(1f, 1f, 1f, 0.9f), TextAnchor.MiddleCenter, 2f), 18);
            Ui.Place(_guideHow.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(520f, 44f));
            _guideLabel = Ui.Fit(BattleUi.Outlined(_guideRoot, "", 40, Gold, TextAnchor.MiddleCenter, 2.5f), 22);
            Ui.Place(_guideLabel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(520f, 56f));
            _guideRoot.gameObject.SetActive(false);

            _traceRoot = Ui.Node(full, "RuneTrace");
            _traceRoot.anchorMin = _traceRoot.anchorMax = Vector2.zero;
            _traceRoot.sizeDelta = new Vector2(TraceSize, TraceSize);
            _traceBack = Ui.Img(_traceRoot, UiSprites.SoftGlow(), Color.clear, "Back");
            Ui.Stretch(_traceBack.rectTransform, -190f, -190f, -190f, -190f);
            _trace = new RuneGlyph(_traceRoot, TraceSize, 19f, true, "Trace");
            _trace.Lit(0f);
            Ui.Place(_trace.Root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(TraceSize, TraceSize));
            _traceHow = Ui.Fit(BattleUi.Outlined(_traceRoot, "", 38, Gold, TextAnchor.MiddleCenter, 2.5f), 20);
            Ui.Place(_traceHow.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -66f), new Vector2(640f, 56f));
            _traceRoot.gameObject.SetActive(false);
        }

        private static Image Dot(Transform parent, Sprite sprite, string name)
        {
            Image d = Ui.Img(parent, sprite, Color.clear, name);
            d.rectTransform.anchorMin = d.rectTransform.anchorMax = Vector2.zero;
            d.gameObject.SetActive(false);
            return d;
        }

        /// <summary>Màu hệ của bé (vệt tay, quầng ấn).</summary>
        public void SetColor(Color c) => _color = c;

        private CanvasGroup _group;

        /// <summary>Mờ cả lớp vẽ khi quay cận mặt (G72).</summary>
        public void Fade(float alpha)
        {
            if (_group == null)
            {
                _group = _canvas.gameObject.AddComponent<CanvasGroup>();
                _group.blocksRaycasts = _group.interactable = false;
            }
            _group.alpha = alpha;
        }

        // ------------------------------------------------------------------ vệt ngón tay

        public void Begin(Vector2 screen)
        {
            _down = true;
            _trail.Clear();
            _trail.Add(screen);
        }

        public void Move(Vector2 screen, bool drawing)
        {
            if (!_down) return;
            _drawing = drawing;
            if (_trail.Count > 0 && (screen - _trail[_trail.Count - 1]).sqrMagnitude < 25f) return;
            _trail.Add(screen);
            if (_trail.Count > 120) _trail.RemoveAt(0);
        }

        public void End()
        {
            _down = false;
            _drawing = false;
        }

        // ------------------------------------------------------------------ bảng ấn

        /// <summary>Hiện bảng ấn giữa màn: nét ấn + "Vẽ ∧" + tên chiêu (null / Shape.None = ẩn dần).</summary>
        public void Guide(Shape s, string how, string label)
        {
            if (s == Shape.None)
            {
                _guideT = 0f;
                return;
            }
            _guide.Set(s, _color);
            _guideHow.text = how ?? "";
            _guideLabel.text = label ?? "";
            _guideT = 1f;
        }

        public bool GuideShown => _guideT > 0f;

        /// <summary>1vs1 / Leo tháp: bảng ấn nhỏ hơn, nằm thấp ngay trên hàng thẻ để không che 2 bé.</summary>
        public void GuideLow()   // 726 / 590: chữ của bảng và chữ hạng nét nằm trên dòng nhắc của DuelHud (mép trên 555)
        {
            _guideScale = 0.62f;
            _guideRoot.anchorMin = _guideRoot.anchorMax = new Vector2(0.5f, 0f);
            _guideRoot.anchoredPosition = new Vector2(0f, 726f);
            _labelFloor = 590f;
        }

        // ------------------------------------------------------------------ nét sáng để vẽ theo

        /// <summary>Mở nét sáng của lá bùa vừa chọn: bay ra từ lá bùa (`from`, điểm ảnh) tới chỗ vẽ.</summary>
        public void OpenTrace(Shape s, Color tone, Vector2 from, string how)
        {
            _trace.Set(s, tone);
            _trace.Lit(0f);
            _traceHow.text = how ?? "";
            _traceFrom = from;
            _traceFly = 0f;
            _traceOn = true;
        }

        /// <summary>Mỗi khung hình khi nét đang mở: tâm + cạnh khung (điểm ảnh), đã lần theo tới đâu.</summary>
        public void SetTrace(Vector2 center, float sizePx, float progress, bool back)
        {
            _traceAt = center;
            _tracePx = sizePx;
            _trace.Lit(progress, back);
        }

        public void CloseTrace() => _traceOn = false;

        public bool TraceOpen => _traceOn;

        private void TickTrace(float dt, float k, float now)
        {
            _traceA = Mathf.MoveTowards(_traceA, _traceOn ? 1f : 0f, dt * (_traceOn ? 6f : 5f));
            bool shown = _traceA > 0.01f;
            if (_traceRoot.gameObject.activeSelf != shown) _traceRoot.gameObject.SetActive(shown);
            if (!shown) return;
            _traceFly = Mathf.Min(1f, _traceFly + dt / 0.26f);
            float f = 1f - (1f - _traceFly) * (1f - _traceFly) * (1f - _traceFly);
            _traceRoot.anchoredPosition = Vector2.Lerp(_traceFrom, _traceAt, f) * k;
            _traceRoot.localScale = Vector3.one * (Mathf.Lerp(0.35f, 1f, f) * _tracePx * k / TraceSize);
            _trace.Alpha = _traceA;
            if (!_down) _trace.Tick(dt);   // đang vẽ thì thôi chạy mẫu, chỉ còn phần vàng theo ngón tay
            _traceBack.color = new Color(0.12f, 0.07f, 0.03f, (0.5f + 0.05f * Mathf.Sin(now * 3f)) * _traceA);
            _traceHow.color = new Color(Gold.r, Gold.g, Gold.b, (_down ? 0.3f : 1f) * _traceA);
        }

        // ------------------------------------------------------------------ vẽ trúng / vuốt

        /// <summary>Vẽ trúng ấn: ấn mẫu bừng sáng ở chỗ vừa vẽ (tâm + cỡ nét, pixel màn hình) rồi thu lại; chữ hạng nét.</summary>
        public void RuneHit(Vector2 center, float sizePx, Shape s, int grade, string name, bool ok)
        {
            float k = K, size = Mathf.Clamp(sizePx * k, 180f, 520f);
            var f = new Flash { Life = 0.75f, Root = Ui.Node(_canvas.transform, "RuneHit") };
            f.Root.anchorMin = f.Root.anchorMax = Vector2.zero;
            f.Root.anchoredPosition = center * k;
            f.Root.sizeDelta = new Vector2(size, size);
            Color c = !ok ? new Color(0.7f, 0.7f, 0.75f) : grade >= 2 ? Gold : _color;
            f.Ring = Ui.Img(f.Root, UiSprites.Ring(8), c, "Ring");
            Ui.Place(f.Ring.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.9f, size * 0.9f));
            f.Glyph = new RuneGlyph(f.Root, size * 0.7f, Mathf.Max(10f, size * 0.045f), false);
            Ui.Place(f.Glyph.Root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.7f, size * 0.7f));
            f.Glyph.Set(s, c);
            string text = !ok ? name : grade >= 2 ? "Hoàn hảo! " + name : grade == 0 ? name + " · Tạm" : name;
            f.Label = Ui.Fit(BattleUi.Outlined(f.Root, text, 38, c, TextAnchor.MiddleCenter, 2.5f), 20);
            Ui.Place(f.Label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, Mathf.Max(-30f, _labelFloor - (center.y * k - size * 0.5f))), new Vector2(560f, 56f));
            f.Drift = new Vector2(0f, 90f);
            _flashes.Add(f);
            _runeUntil = Time.unscaledTime + f.Life;
            if (!ok) return;
            _traceOn = false;
            _traceA = 0f;
            _guideT = _guideA = 0f;   // ấn vừa vẽ bừng sáng thay chỗ bảng mẫu: 2 dòng chữ khỏi đè nhau
        }

        /// <summary>Vuốt lướt: vài vệt gió ngắn từ chỗ nhấc tay theo hướng vuốt (pixel màn hình).</summary>
        public void Flick(Vector2 at, Vector2 dir, bool ok)
        {
            float k = K;
            dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : new Vector2(0f, 1f);
            var f = new Flash { Life = 0.35f, Root = Ui.Node(_canvas.transform, "Flick") };
            f.Root.anchorMin = f.Root.anchorMax = Vector2.zero;
            f.Root.anchoredPosition = at * k;
            f.Root.sizeDelta = new Vector2(10f, 10f);
            f.Root.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            Color c = ok ? new Color(0.85f, 0.97f, 1f) : new Color(0.7f, 0.7f, 0.75f);
            for (int i = -1; i <= 1; i++)
            {
                Image s = Ui.Rounded(f.Root, new Color(c.r, c.g, c.b, i == 0 ? 0.9f : 0.55f), 7f, "Streak");
                Ui.Place(s.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-60f + 30f * Mathf.Abs(i), i * 34f), new Vector2(i == 0 ? 220f : 150f, 14f));
            }
            f.Drift = dir * 900f;
            _flashes.Add(f);
        }

        /// <summary>Chữ ngắn bay lên ở chỗ nhấc tay (chưa mở, đang hồi, gần giống...).</summary>
        public void Say(Vector2 at, string text, Color c)
        {
            float k = K;
            var f = new Flash { Life = 0.8f, Root = Ui.Node(_canvas.transform, "Say") };
            f.Root.anchorMin = f.Root.anchorMax = Vector2.zero;
            f.Root.anchoredPosition = at * k + new Vector2(0f, 80f);
            f.Root.sizeDelta = new Vector2(560f, 60f);
            f.Label = Ui.Fit(BattleUi.Outlined(f.Root, text, 34, c, TextAnchor.MiddleCenter, 2.5f), 18);
            Ui.Stretch(f.Label.rectTransform);
            f.Drift = new Vector2(0f, 110f);
            _flashes.Add(f);
        }

        // ------------------------------------------------------------------ mỗi frame

        private void Update()
        {
            float dt = Time.unscaledDeltaTime, k = K, now = Time.unscaledTime;
            if (!_down && _trail.Count > 0) _trail.RemoveRange(0, Mathf.Min(_trail.Count, 4));   // nhấc tay: vệt co về đầu
            int n = Mathf.Min(_trail.Count, TrailDots), start = _trail.Count - n;
            Color glow = _drawing ? Color.Lerp(_color, Gold, 0.65f) : _color;
            for (int i = 0; i < TrailDots; i++)
            {
                bool on = i < n;
                if (_glow[i].gameObject.activeSelf != on)
                {
                    _glow[i].gameObject.SetActive(on);
                    _core[i].gameObject.SetActive(on);
                }
                if (!on) continue;
                float t = n > 1 ? i / (float)(n - 1) : 1f;   // đuôi nhỏ + mờ, đầu to + sáng
                Vector2 p = _trail[start + i] * k;
                float size = Mathf.Lerp(20f, _drawing ? 92f : 74f, t);
                if (_drawing) size *= 0.9f + 0.18f * Mathf.Sin(now * 30f + i * 1.7f);   // lấp lánh
                _glow[i].rectTransform.anchoredPosition = p;
                _glow[i].rectTransform.sizeDelta = new Vector2(size, size);
                _glow[i].color = new Color(glow.r, glow.g, glow.b, Mathf.Lerp(0.05f, 0.75f, t));
                _core[i].rectTransform.anchoredPosition = p;
                float cs = Mathf.Lerp(6f, 22f, t);
                _core[i].rectTransform.sizeDelta = new Vector2(cs, cs);
                _core[i].color = new Color(1f, 1f, 1f, Mathf.Lerp(0.1f, 0.95f, t));
            }

            // bảng ấn: hiện dần / ẩn dần; đang chạm thì mờ hẳn để không che, vẫn đủ thấy để vẽ theo
            float want = _guideT > 0f ? (_down ? 0.35f : 1f) : 0f;
            _guideA = Mathf.MoveTowards(_guideA, want, dt * (want > _guideA ? 4f : 2.5f));
            bool shown = _guideA > 0.01f;
            if (_guideRoot.gameObject.activeSelf != shown) _guideRoot.gameObject.SetActive(shown);
            if (shown)
            {
                _guide.Alpha = _guideA;
                _guide.Tick(dt);
                _guideLabel.color = new Color(Gold.r, Gold.g, Gold.b, _guideA);
                _guideHow.color = new Color(1f, 1f, 1f, 0.9f * _guideA);
                _guideBack.color = new Color(0.05f, 0.03f, 0.12f, 0.55f * _guideA);
                _guideRoot.localScale = Vector3.one * (_guideScale * (0.96f + 0.04f * _guideA));
            }

            TickTrace(dt, k, now);
            for (int i = _flashes.Count - 1; i >= 0; i--)
            {
                Flash f = _flashes[i];
                f.T += dt;
                float u = Mathf.Clamp01(f.T / f.Life), a = 1f - u * u;
                f.Root.anchoredPosition += f.Drift * dt * (1f - u);
                if (f.Glyph != null)
                {
                    f.Glyph.Alpha = a;
                    f.Glyph.Root.localScale = Vector3.one * (u < 0.15f ? 0.85f + u / 0.15f * 0.3f : 1.15f - 0.35f * (u - 0.15f));
                }
                if (f.Ring != null)
                {
                    f.Ring.rectTransform.localScale = Vector3.one * (0.7f + 0.9f * u);
                    f.Ring.color = new Color(f.Ring.color.r, f.Ring.color.g, f.Ring.color.b, 0.85f * (1f - u));
                }
                if (f.Label != null) f.Label.color = new Color(f.Label.color.r, f.Label.color.g, f.Label.color.b, a);
                if (f.Glyph == null && f.Label == null)   // vệt gió
                    foreach (Image s in f.Root.GetComponentsInChildren<Image>())
                        s.color = new Color(s.color.r, s.color.g, s.color.b, Mathf.Min(s.color.a, a));
                if (u < 1f) continue;
                Destroy(f.Root.gameObject);
                _flashes.RemoveAt(i);
            }
        }
    }
}
