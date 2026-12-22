using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PawAI.Core.Unity
{
    /// <summary>Kiểu màu nút / chip (Phase 18).</summary>
    public enum UiStyle { Coral = 0, Sky = 1, Mint = 2, Sun = 3, Grape = 4, Teal = 5, Rose = 6, Stone = 7, Light = 8, Glass = 9, Gold = 10 }

    /// <summary>
    /// Bảng màu + font chung của mọi giao diện PawAI.
    /// Dec 16 (Dat chọn phương án B "chạm bé, vòng chọn"): kính tối mờ + chữ trắng + đúng 1 màu nhấn vàng. Mọi nút màu cũ (Coral, Sky, Mint,
    /// Grape, Teal, Rose) giờ chung 1 mặt kính sáng hơn nền thẻ; Mint / Sun / Gold = nút chính (vàng, chữ tối); Light = nút phụ trong suốt.
    /// <see cref="Main"/> vẫn trả màu gốc của từng kiểu (thanh máu, vòng, hệ...), còn mặt nút / chip dùng <see cref="Face"/>.
    /// Font: PawAI-Body (Nunito đậm) cho chữ thường, PawAI-Title (Baloo 2 đậm) cho tiêu đề / nút / con số — đủ dấu tiếng Việt.
    /// Thiếu file font (chưa pull đủ) thì dùng font có sẵn của Unity.
    /// </summary>
    public static class UiTheme
    {
        /// <summary>Nền thẻ / bong bóng: kính tối gần đặc.</summary>
        public static readonly Color Paper = new Color(0.165f, 0.133f, 0.2f, 0.94f);   // #2A2233
        /// <summary>Ô nổi trong thẻ (hộp số, hàng sổ tay).</summary>
        public static readonly Color PaperDeep = new Color(1f, 1f, 1f, 0.09f);
        public static readonly Color Card = new Color(0.208f, 0.173f, 0.251f, 0.96f);   // #352C40
        /// <summary>Chữ chính (trắng, đặt trên kính tối).</summary>
        public static readonly Color Ink = Color.white;
        public static readonly Color InkSoft = Prim.Hex("#CFC6D9");
        /// <summary>Chữ đặt trên nền sáng (nút vàng, ô sáng).</summary>
        public static readonly Color InkDark = Prim.Hex("#2A2233");
        public static readonly Color Line = new Color(1f, 1f, 1f, 0.14f);
        /// <summary>Màu nhấn duy nhất: nút chính, vòng lớn, icon Coin, mục đang chọn.</summary>
        public static readonly Color Accent = Prim.Hex("#FFC857");
        public static readonly Color AccentDeep = Prim.Hex("#E0A93A");
        /// <summary>Mặt nút kính (mọi nút thường).</summary>
        public static readonly Color GlassButton = Prim.Hex("#463B52");
        public static readonly Color Gold = Prim.Hex("#FFD15C");
        public static readonly Color GoldDeep = Prim.Hex("#E9A93A");
        public static readonly Color HeartPink = Prim.Hex("#F2637A");
        public static readonly Color Shade = new Color(0.16f, 0.1f, 0.18f, 1f);
        public static readonly Color GlassBack = new Color(0.165f, 0.133f, 0.2f, 0.72f);
        public static readonly Color DimBack = new Color(0.08f, 0.06f, 0.12f, 0.55f);

        /// <summary>Danh sách lựa chọn: mọi nút cùng 1 mặt kính (hết cầu vồng); nút cuối (Thôi) = nút phụ trong suốt.</summary>
        public static readonly UiStyle[] Cycle = { UiStyle.Sky };

        /// <summary>Kiểu nút chính (vàng) / thường (kính).</summary>
        public static bool IsPrimary(UiStyle s) => s == UiStyle.Mint || s == UiStyle.Sun || s == UiStyle.Gold;

        private static Font _body, _title;

        public static Font Body => _body != null ? _body : (_body = Load("Fonts/PawAI-Body"));
        public static Font Title => _title != null ? _title : (_title = Load("Fonts/PawAI-Title"));

        private static Font Load(string path)
        {
            Font f = Resources.Load<Font>(path);
            if (f != null) return f;
            Debug.LogWarning("[PawAI] Chưa có font " + path + " — dùng font có sẵn của Unity");
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        public static Color Main(UiStyle s)
        {
            switch (s)
            {
                case UiStyle.Coral: return Prim.Hex("#FF7E67");
                case UiStyle.Sky: return Prim.Hex("#55B4F2");
                case UiStyle.Mint: return Prim.Hex("#47C48A");
                case UiStyle.Sun: return Prim.Hex("#FFC34D");
                case UiStyle.Grape: return Prim.Hex("#A98BF0");
                case UiStyle.Teal: return Prim.Hex("#3FC2C0");
                case UiStyle.Rose: return Prim.Hex("#F2637A");
                case UiStyle.Stone: return Prim.Hex("#C9BFC5");
                case UiStyle.Light: return Prim.Hex("#FFFFFF");
                case UiStyle.Gold: return Prim.Hex("#FFD15C");
                default: return new Color(0.16f, 0.13f, 0.24f, 0.72f);   // Glass
            }
        }

        /// <summary>Mặt nút / nền chip theo kiểu (phương án B): vàng cho nút chính, kính cho nút thường, trong suốt cho nút phụ.</summary>
        public static Color Face(UiStyle s)
        {
            if (IsPrimary(s)) return Accent;
            switch (s)
            {
                case UiStyle.Light: return new Color(1f, 1f, 1f, 0.12f);
                case UiStyle.Stone: return new Color(1f, 1f, 1f, 0.07f);
                case UiStyle.Glass: return GlassBack;
                default: return GlassButton;
            }
        }

        /// <summary>Mép dưới của nút (mỏng, đậm hơn mặt nút 1 chút).</summary>
        public static Color Side(UiStyle s)
        {
            if (IsPrimary(s)) return AccentDeep;
            switch (s)
            {
                case UiStyle.Light: return new Color(1f, 1f, 1f, 0.05f);
                case UiStyle.Stone: return new Color(0f, 0f, 0f, 0.12f);
                case UiStyle.Glass: return new Color(0.06f, 0.05f, 0.1f, 0.5f);
                default: return Prim.Hex("#30283A");
            }
        }

        /// <summary>Màu chữ trên nút: chữ tối trên nút vàng, chữ trắng trên kính (xám mờ khi khóa).</summary>
        public static Color TextOn(UiStyle s) => IsPrimary(s) ? InkDark : s == UiStyle.Stone ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
    }

    // ====================================================================== thành phần nhỏ

    /// <summary>Nút kẹo lún xuống khi đè ngón tay, nảy lên khi thả (mặt nút trượt xuống che mặt bên).</summary>
    public sealed class UiPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public RectTransform Face;
        public float Depth = 8f;
        private Selectable _sel;
        private bool _down;
        private float _k = -1f;

        private void Awake() => _sel = GetComponent<Selectable>();

        public void OnPointerDown(PointerEventData e)
        {
            if (_sel != null && !_sel.interactable) return;
            _down = true;
        }

        public void OnPointerUp(PointerEventData e) => _down = false;
        public void OnPointerExit(PointerEventData e) => _down = false;

        private void OnDisable()
        {
            _down = false;
            _k = 0f;
            Apply();
        }

        private void Update()
        {
            float goal = _down ? 1f : 0f;
            if (Mathf.Approximately(_k, goal)) return;
            _k = _k < 0f ? goal : Mathf.MoveTowards(_k, goal, Time.unscaledDeltaTime * (_down ? 18f : 9f));
            Apply();
        }

        private void Apply()
        {
            if (Face == null) return;
            float k = Mathf.Max(0f, _k);
            Face.offsetMin = new Vector2(0f, Depth * (1f - 0.8f * k));
            Face.offsetMax = new Vector2(0f, -Depth * 0.8f * k);
        }
    }

    /// <summary>Hiện nảy: phóng từ `From` lên 1 (vượt nhẹ rồi về) + hiện dần. Dùng cho thẻ, nút, chữ thưởng.</summary>
    public sealed class UiPop : MonoBehaviour
    {
        public float Delay, Duration = 0.26f, From = 0.86f;
        private CanvasGroup _g;
        private float _t;

        private void OnEnable()
        {
            _t = 0f;
            _g = GetComponent<CanvasGroup>();
            if (_g == null) _g = gameObject.AddComponent<CanvasGroup>();
            Apply(0f);
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01((_t - Delay) / Mathf.Max(0.01f, Duration));   // Delay thường được đặt sau AddComponent (OnEnable đã chạy rồi)
            Apply(k);
            if (k >= 1f) enabled = false;
        }

        private void Apply(float k)
        {
            float e = EaseOutBack(k);
            transform.localScale = Vector3.one * (From + (1f - From) * e);
            if (_g != null) _g.alpha = Mathf.Clamp01(k * 2.2f);
        }

        public static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }

    /// <summary>Hiện dần / mờ dần cả nhóm (CanvasGroup). Hide() xong thì tự hủy nếu DestroyWhenHidden.</summary>
    public sealed class UiFade : MonoBehaviour
    {
        public float Speed = 5f;
        public bool DestroyWhenHidden;
        private CanvasGroup _g;
        private float _goal = 1f;

        private void Awake()
        {
            _g = GetComponent<CanvasGroup>();
            if (_g == null) _g = gameObject.AddComponent<CanvasGroup>();
            _g.alpha = 0f;
        }

        public void Hide()
        {
            _goal = 0f;
            if (_g != null) _g.blocksRaycasts = false;
        }

        private void Update()
        {
            _g.alpha = Mathf.MoveTowards(_g.alpha, _goal, Time.unscaledDeltaTime * Speed);
            if (_goal <= 0f && _g.alpha <= 0f && DestroyWhenHidden) Destroy(gameObject);
        }
    }

    /// <summary>Giữ phần UI trong vùng an toàn của màn (tránh tai thỏ, thanh vuốt dưới đáy).</summary>
    public sealed class UiSafeArea : MonoBehaviour
    {
        private float _x = -1f, _y, _w, _h;
        private int _sw, _sh;

        private void Update()
        {
            Rect r = Screen.safeArea;
            if (Mathf.Approximately(r.x, _x) && Mathf.Approximately(r.y, _y) && Mathf.Approximately(r.width, _w) && Mathf.Approximately(r.height, _h) &&
                Screen.width == _sw && Screen.height == _sh) return;
            _x = r.x;
            _y = r.y;
            _w = r.width;
            _h = r.height;
            _sw = Screen.width;
            _sh = Screen.height;
            var rt = (RectTransform)transform;
            float w = Mathf.Max(1f, _sw), h = Mathf.Max(1f, _sh);
            if (_w <= 0f || _h <= 0f)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
            }
            else
            {
                rt.anchorMin = new Vector2(_x / w, _y / h);
                rt.anchorMax = new Vector2((_x + _w) / w, (_y + _h) / h);
            }
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }

    /// <summary>
    /// Màn dọc khung 1080 × 1920: điện thoại dài (20:9) thì giữ đúng chiều ngang 1080 (không bị cắt 2 mép), máy tính bảng (gần vuông)
    /// thì giữ chiều cao 1920 (không tràn xuống dưới).
    /// </summary>
    public sealed class UiAspect : MonoBehaviour
    {
        private CanvasScaler _scaler;
        private float _last = -1f;

        private void Awake() => _scaler = GetComponent<CanvasScaler>();

        private void Update()
        {
            if (_scaler == null) return;
            float aspect = Screen.height > 0 ? Screen.width / (float)Screen.height : 0.5625f;
            float match = aspect > 0.6f ? 1f : 0f;
            if (Mathf.Approximately(match, _last)) return;
            _last = match;
            _scaler.matchWidthOrHeight = match;
        }
    }

    /// <summary>Thanh (máu / Nộ / tiến độ): phần đầy trượt mượt tới giá trị mới; bị trừ thì vệt sáng phía sau tụt chậm theo (thấy rõ vừa mất bao nhiêu).</summary>
    public sealed class UiBar : MonoBehaviour
    {
        public RectTransform Fill, Ghost;
        public Image FillImage;
        public float Speed = 2.6f;
        private float _value = 1f, _shown = 1f, _ghost = 1f, _wait;

        public float Value => _value;

        public void Set(float v, bool instant = false)
        {
            v = Mathf.Clamp01(v);
            if (v < _value - 0.002f) _wait = 0.4f;
            _value = v;
            if (instant)
            {
                _shown = v;
                _ghost = v;
            }
            Apply();
        }

        public void SetColor(Color c)
        {
            if (FillImage != null) FillImage.color = c;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _shown = Mathf.MoveTowards(_shown, _value, dt * Speed);
            if (_wait > 0f) _wait -= dt;
            else _ghost = Mathf.MoveTowards(_ghost, _shown, dt * 0.8f);
            if (_ghost < _shown) _ghost = _shown;
            Apply();
        }

        private void Apply()
        {
            Size(Fill, _shown);
            if (Ghost != null) Size(Ghost, _ghost);
        }

        private static void Size(RectTransform rt, float v)
        {
            if (rt == null) return;
            rt.anchorMax = new Vector2(Mathf.Max(0.0001f, v), 1f);
            bool show = v > 0.012f;
            if (rt.gameObject.activeSelf != show) rt.gameObject.SetActive(show);
        }
    }

    /// <summary>Xoay tròn đều (vòng chờ tải).</summary>
    public sealed class UiSpin : MonoBehaviour
    {
        public float Speed = -240f;

        private void Update() => transform.localRotation = Quaternion.Euler(0f, 0f, transform.localEulerAngles.z + Speed * Time.unscaledDeltaTime);
    }

    /// <summary>Nhấp nhô / phập phồng nhẹ (bàn tay chỉ, chấm đỏ báo, nút đang gọi).</summary>
    public sealed class UiBob : MonoBehaviour
    {
        public Vector2 Move = new Vector2(0f, 14f);
        public float Scale, Speed = 3.2f;
        private Vector2 _home;
        private float _t;
        private bool _ready;

        private void OnEnable()
        {
            _home = ((RectTransform)transform).anchoredPosition;
            _ready = true;
        }

        /// <summary>Đổi chỗ gốc (khi bên ngoài dời nó đi).</summary>
        public void SetHome(Vector2 home) => _home = home;

        private void Update()
        {
            if (!_ready) return;
            _t += Time.unscaledDeltaTime * Speed;
            float s = Mathf.Sin(_t);
            ((RectTransform)transform).anchoredPosition = _home + Move * s;
            if (Scale > 0f) transform.localScale = Vector3.one * (1f + Scale * (0.5f + 0.5f * s));
        }
    }

    /// <summary>Số đếm chạy (Coin): hiện dần tới số mới, kiểu 1.250. Nảy nhẹ khi số tăng.</summary>
    public sealed class UiCount : MonoBehaviour
    {
        public Text Label;
        public string Prefix = "", Suffix = "";
        private float _shown = -1f;
        private int _target;
        private float _bump;

        public void Set(int value, bool instant = false)
        {
            if (value > _target && _shown >= 0f) _bump = 1f;
            _target = value;
            if (instant || _shown < 0f) _shown = value;
            Show();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (!Mathf.Approximately(_shown, _target))
            {
                float step = Mathf.Max(1f, Mathf.Abs(_target - _shown) * 6f * dt);
                _shown = Mathf.MoveTowards(_shown, _target, step);
                Show();
            }
            if (_bump > 0f)
            {
                _bump = Mathf.Max(0f, _bump - dt * 3f);
                transform.localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(_bump * Mathf.PI));
            }
        }

        private void Show()
        {
            if (Label != null) Label.text = Prefix + Ui.Number(Mathf.RoundToInt(_shown)) + Suffix;
        }
    }

    /// <summary>Phần của 1 nút kẹo (để đổi kiểu màu sau khi dựng: thẻ đang chọn, nút tắt / bật).</summary>
    public sealed class UiButtonLook : MonoBehaviour
    {
        public Image Base, Face, Gloss, Icon;
        public Text Label;
        public UiStyle Style;

        public void Apply(UiStyle style, bool enabled = true)
        {
            Style = style;
            UiStyle s = enabled ? style : UiStyle.Stone;
            if (Base != null) Base.color = UiTheme.Side(s);
            if (Face != null) Face.color = UiTheme.Face(s);
            if (Gloss != null) Gloss.color = new Color(1f, 1f, 1f, UiTheme.IsPrimary(s) ? 0.18f : 0.05f);   // B: phẳng, chỉ ánh nhẹ
            Color text = UiTheme.TextOn(s);
            bool lightText = text.r > 0.9f && text.g > 0.9f && text.b > 0.9f;
            if (!enabled) text = new Color(text.r, text.g, text.b, 0.65f);
            if (Label != null) Label.color = text;
            if (Icon != null) Icon.color = text;
            var shadow = Label != null ? Label.GetComponent<Shadow>() : null;
            if (shadow != null) shadow.effectColor = new Color(0f, 0f, 0f, lightText && enabled ? 0.22f : 0f);
        }
    }

    // ====================================================================== hàm dựng

    /// <summary>
    /// Dựng UI bằng code (uGUI, không cần prefab) theo cùng 1 kiểu: canvas có vùng an toàn, thẻ giấy bo góc có bóng đổ + nảy khi hiện,
    /// nút kẹo (mặt bên đậm, lớp bóng, lún khi bấm), nút tròn có icon, thanh trượt mượt, chip (icon + chữ), chấm đỏ báo, lớp tối.
    /// </summary>
    public static class Ui
    {
        public const float ShadowPad = UiSprites.ShadowBlur;

        /// <summary>Canvas phủ màn hình (khung 1080 × 1920). Trả về gốc trong vùng an toàn (đặt nút / chữ vào đây); nền phủ kín thì đặt vào canvas.</summary>
        public static RectTransform Canvas(string name, int order, out Canvas canvas, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0f;
            go.AddComponent<UiAspect>();
            go.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
            RectTransform safe = Node(go.transform, "Safe");
            Stretch(safe);
            safe.gameObject.AddComponent<UiSafeArea>();
            return safe;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null || UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        private static readonly List<RaycastResult> Hits = new List<RaycastResult>();
        private static PointerEventData _probe;

        /// <summary>
        /// Điểm màn hình này đang nằm trên 1 phần giao diện nhận chạm (nút, chip, thẻ) không — cảnh 3D (vườn) bỏ qua chạm đó
        /// (vd bấm chip Coin / nút Tiếp của hướng dẫn thì bé không chạy tới chỗ đó). Lớp tối không nhận chạm nên chạm xuyên qua được.
        /// </summary>
        public static bool OverUi(Vector2 screen)
        {
            EventSystem es = EventSystem.current;
            if (es == null) return false;
            if (_probe == null) _probe = new PointerEventData(es);
            _probe.position = screen;
            Hits.Clear();
            es.RaycastAll(_probe, Hits);
            return Hits.Count > 0;
        }

        public static RectTransform Node(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Đặt theo 1 điểm neo (pivot ở giữa).</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Phủ kín cha, chừa lề trái / dưới / phải / trên.</summary>
        public static RectTransform Stretch(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static Image Img(Transform parent, Sprite sprite, Color color, string name = "Image")
        {
            RectTransform rt = Node(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Khung bo góc (9 mảnh) bán kính `radius` đơn vị UI.</summary>
        public static Image Rounded(Transform parent, Color color, float radius, string name = "Round")
        {
            Image img = Img(parent, UiSprites.Round(), color, name);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = UiSprites.RoundBase / Mathf.Max(2f, radius);
            return img;
        }

        /// <summary>Bóng đổ mềm cho 1 khung bo góc cỡ `size` (đặt làm anh em, trước khung).</summary>
        public static Image ShadowFor(Transform parent, float radius, float alpha = 0.22f, float drop = 12f, string name = "Shadow")
        {
            Image img = Img(parent, UiSprites.Shadow(), new Color(0.12f, 0.06f, 0.14f, alpha), name);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = UiSprites.ShadowRadius / Mathf.Max(2f, radius);
            float pad = ShadowPad / img.pixelsPerUnitMultiplier;
            Stretch(img.rectTransform, -pad, -pad - drop, -pad, -pad + drop);
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, bool title = false,
                                 string name = "Text")
        {
            RectTransform rt = Node(parent, name);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = title ? UiTheme.Title : UiTheme.Body;
            t.fontStyle = FontStyle.Normal;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Chữ tự thu nhỏ cho vừa khung (nhãn nút, tên dài).</summary>
        public static Text Fit(Text t, int min = 18)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Min(min, t.fontSize);
            t.resizeTextMaxSize = t.fontSize;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        /// <summary>Đổ bóng dưới chữ (chữ trắng trên nền sáng / cảnh 3D đọc rõ hơn).</summary>
        public static Text Shadowed(Text t, Color color, float y = -3f)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = color;
            s.effectDistance = new Vector2(0f, y);
            return t;
        }

        /// <summary>Viền chữ (chữ trên cảnh 3D: HUD trận, săn quái, đi dạo).</summary>
        public static Text Outlined(Text t, Color color, float px = 2.5f)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(px, -px);
            return t;
        }

        public static Image Icon(Transform parent, UiIcon icon, Color color, float size, string name = "Icon")
        {
            Image img = Img(parent, UiIcons.Get(icon), color, name);
            img.preserveAspect = true;
            img.rectTransform.sizeDelta = new Vector2(size, size);
            return img;
        }

        /// <summary>Lớp tối phủ kín (hiện dần). blocks = chặn chạm xuống dưới.</summary>
        public static Image Dim(Transform parent, Color color, bool blocks = true, string name = "Dim")
        {
            Image img = Img(parent, null, color, name);
            img.raycastTarget = blocks;
            Stretch(img.rectTransform);
            var f = img.gameObject.AddComponent<UiFade>();
            f.Speed = 6f;
            return img;
        }

        /// <summary>Thẻ giấy bo góc có bóng đổ, nảy khi hiện. Trả về thân thẻ (đặt nội dung vào đây).</summary>
        public static RectTransform Card(Transform parent, Vector2 size, Color? color = null, float radius = 46f, bool pop = true, string name = "Card")
        {
            RectTransform root = Node(parent, name);
            root.sizeDelta = size;
            ShadowFor(root, radius, 0.26f, 16f);
            Image body = Rounded(root, color ?? UiTheme.Paper, radius, "Body");
            Stretch(body.rectTransform);
            body.raycastTarget = true;   // chạm vào thẻ không lọt xuống lớp tối (lớp tối bấm = đóng)
            if (pop) root.gameObject.AddComponent<UiPop>();
            return root;
        }

        /// <summary>Dải tiêu đề màu ở đầu thẻ (bo góc trên), chữ trắng to.</summary>
        public static Text Ribbon(RectTransform card, string title, UiStyle style, float height = 120f, int size = 52)
        {
            Image band = Rounded(card, UiTheme.Face(style), 46f, "Ribbon");
            RectTransform rt = band.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, height);
            Image lower = Img(band.rectTransform, null, UiTheme.Face(style), "Square");   // nửa dưới vuông (khớp thân thẻ)
            lower.rectTransform.anchorMin = Vector2.zero;
            lower.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            lower.rectTransform.offsetMin = lower.rectTransform.offsetMax = Vector2.zero;
            Image edge = Img(band.rectTransform, null, UiTheme.Side(style), "Edge");
            edge.rectTransform.anchorMin = Vector2.zero;
            edge.rectTransform.anchorMax = new Vector2(1f, 0f);
            edge.rectTransform.pivot = new Vector2(0.5f, 1f);
            edge.rectTransform.sizeDelta = new Vector2(0f, 8f);
            edge.rectTransform.anchoredPosition = Vector2.zero;
            Text t = Shadowed(Fit(Label(band.rectTransform, title, size, UiTheme.TextOn(style), TextAnchor.MiddleCenter, true), 26), new Color(0f, 0f, 0f, UiTheme.IsPrimary(style) ? 0f : 0.22f));
            Stretch(t.rectTransform, 40f, 8f, 40f, 0f);
            return t;
        }

        /// <summary>
        /// Nút kẹo: bóng đổ + mặt bên đậm + mặt nút + lớp bóng phía trên + (icon) + chữ. Bấm lún xuống, có tiếng "tách".
        /// Chữ tự thu nhỏ cho vừa. fontSize 0 = theo chiều cao nút.
        /// </summary>
        public static Button Button(Transform parent, string label, UiStyle style, Vector2 size, UiIcon? icon = null, int fontSize = 0,
                                    float radius = -1f, string name = "Button")
        {
            RectTransform root = Node(parent, name);
            root.sizeDelta = size;
            float r = radius > 0f ? radius : Mathf.Min(size.y * 0.5f, 40f);
            float depth = Mathf.Clamp(size.y * 0.05f, 3f, 6f);   // B: nút gần phẳng
            ShadowFor(root, r, 0.2f, 6f);
            Image side = Rounded(root, UiTheme.Side(style), r, "Side");
            Stretch(side.rectTransform);
            side.raycastTarget = true;
            Image face = Rounded(root, UiTheme.Face(style), r, "Face");
            Stretch(face.rectTransform, 0f, depth, 0f, 0f);
            Image gloss = Rounded(face.rectTransform, new Color(1f, 1f, 1f, 0.24f), Mathf.Max(4f, r - 8f), "Gloss");
            RectTransform g = gloss.rectTransform;
            g.anchorMin = new Vector2(0f, 1f);
            g.anchorMax = new Vector2(1f, 1f);
            g.pivot = new Vector2(0.5f, 1f);
            g.sizeDelta = new Vector2(-Mathf.Min(28f, r), (size.y - depth) * 0.38f);
            g.anchoredPosition = new Vector2(0f, -6f);

            var look = root.gameObject.AddComponent<UiButtonLook>();
            look.Base = side;
            look.Face = face;
            look.Gloss = gloss;
            int fs = fontSize > 0 ? fontSize : Mathf.RoundToInt(Mathf.Clamp((size.y - depth) * 0.42f, 22f, 52f));
            float iconSize = (size.y - depth) * 0.56f;
            bool hasLabel = !string.IsNullOrEmpty(label);
            if (icon.HasValue)
            {
                look.Icon = Icon(face.rectTransform, icon.Value, Color.white, iconSize);
                RectTransform ir = look.Icon.rectTransform;
                ir.anchorMin = ir.anchorMax = new Vector2(hasLabel ? 0f : 0.5f, 0.5f);
                ir.anchoredPosition = new Vector2(hasLabel ? iconSize * 0.5f + Mathf.Max(18f, r * 0.6f) : 0f, 0f);
            }
            if (hasLabel)
            {
                look.Label = Shadowed(Fit(Label(face.rectTransform, label, fs, Color.white, TextAnchor.MiddleCenter, true), 16), new Color(0f, 0f, 0f, 0.22f), -2.5f);
                float left = icon.HasValue ? iconSize + Mathf.Max(18f, r * 0.6f) + 6f : 16f;
                Stretch(look.Label.rectTransform, left, 2f, 16f, 2f);
            }
            look.Apply(style);

            var b = root.gameObject.AddComponent<Button>();
            b.targetGraphic = face;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => Sfx.Play(SoundId.UiTap, 0.3f));   // mọi nút có tiếng "tách"
            var press = root.gameObject.AddComponent<UiPress>();
            press.Face = face.rectTransform;
            press.Depth = depth;
            return b;
        }

        /// <summary>Nút tròn chỉ có icon (đóng, quay lại, bản đồ...).</summary>
        public static Button IconButton(Transform parent, UiIcon icon, UiStyle style, float size, string name = "IconButton") =>
            Button(parent, null, style, new Vector2(size, size + 6f), icon, 0, size * 0.5f, name);

        /// <summary>Đổi kiểu màu 1 nút đã dựng (bật / tắt được bấm).</summary>
        public static void Restyle(UnityEngine.UI.Button b, UiStyle style, bool enabled = true)
        {
            if (b == null) return;
            b.interactable = enabled;
            UiButtonLook look = b.GetComponent<UiButtonLook>();
            if (look != null) look.Apply(style, enabled);
        }

        public static void SetLabel(UnityEngine.UI.Button b, string text)
        {
            UiButtonLook look = b != null ? b.GetComponent<UiButtonLook>() : null;
            if (look != null && look.Label != null) look.Label.text = text;
        }

        /// <summary>Viên thuốc (bo tròn 2 đầu) cỡ `size`.</summary>
        public static Image Pill(Transform parent, Vector2 size, Color color, string name = "Pill")
        {
            Image img = Rounded(parent, color, size.y * 0.5f, name);
            img.rectTransform.sizeDelta = size;
            return img;
        }

        /// <summary>
        /// Thanh: rãnh tối + phần đầy (bo tròn) + lớp bóng; ghost = vệt sáng tụt chậm phía sau khi bị trừ (máu).
        /// Trả UiBar để Set(0..1).
        /// </summary>
        public static UiBar Bar(Transform parent, Vector2 size, Color fill, Color? track = null, bool ghost = false, string name = "Bar")
        {
            RectTransform root = Node(parent, name);
            root.sizeDelta = size;
            float r = size.y * 0.5f;
            Image back = Rounded(root, track ?? new Color(0f, 0f, 0f, 0.28f), r, "Track");
            Stretch(back.rectTransform);
            float inset = Mathf.Clamp(size.y * 0.14f, 2f, 5f);
            RectTransform area = Stretch(Node(root, "Area"), inset, inset, inset, inset);
            var bar = root.gameObject.AddComponent<UiBar>();
            if (ghost)
            {
                Image g = Rounded(area, new Color(1f, 0.95f, 0.85f, 0.85f), r - inset, "Ghost");
                bar.Ghost = g.rectTransform;
                AnchorLeft(bar.Ghost);
            }
            bar.FillImage = Rounded(area, fill, r - inset, "Fill");
            bar.Fill = bar.FillImage.rectTransform;
            AnchorLeft(bar.Fill);
            Image gloss = Rounded(bar.Fill, new Color(1f, 1f, 1f, 0.28f), Mathf.Max(2f, (r - inset) * 0.6f), "Gloss");
            RectTransform gr = gloss.rectTransform;
            gr.anchorMin = new Vector2(0f, 0.55f);
            gr.anchorMax = new Vector2(1f, 0.92f);
            gr.offsetMin = new Vector2(Mathf.Min(10f, r), 0f);
            gr.offsetMax = new Vector2(-Mathf.Min(10f, r), 0f);
            bar.Set(1f, true);
            return bar;
        }

        private static void AnchorLeft(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0f, 0.5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>Chip: viên thuốc có icon tròn bên trái + chữ (Coin, tên bé, tiến độ tải AI). Trả gốc chip.</summary>
        public static RectTransform Chip(Transform parent, UiIcon icon, Color iconColor, string text, Vector2 size, out Text label,
                                         UiStyle style = UiStyle.Glass, string name = "Chip")
        {
            RectTransform root = Node(parent, name);
            root.sizeDelta = size;
            if (style != UiStyle.Glass) ShadowFor(root, size.y * 0.5f, 0.18f, 5f);
            Image back = Rounded(root, UiTheme.Face(style), size.y * 0.5f, "Back");
            Stretch(back.rectTransform);
            back.raycastTarget = true;
            float d = size.y - 10f;
            Image disc = Rounded(root, UiTheme.IsPrimary(style) ? UiTheme.Side(style) : new Color(1f, 1f, 1f, 0.14f), d * 0.5f, "Disc");
            Place(disc.rectTransform, new Vector2(0f, 0.5f), new Vector2(5f + d * 0.5f, 0f), new Vector2(d, d));
            Image ic = Icon(disc.rectTransform, icon, iconColor, d * 0.7f);
            Place(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(d * 0.7f, d * 0.7f));
            Color tc = UiTheme.TextOn(style);
            label = Fit(Label(root, text, Mathf.RoundToInt(size.y * 0.44f), tc, TextAnchor.MiddleLeft, true), 16);
            Stretch(label.rectTransform, d + 18f, 0f, 18f, 0f);
            if (!UiTheme.IsPrimary(style)) Shadowed(label, new Color(0f, 0f, 0f, 0.35f), -2f);
            return root;
        }

        /// <summary>Chấm đỏ báo có số (hòm thư có quà...). Trả gốc để ẩn / hiện.</summary>
        public static RectTransform Badge(Transform parent, string text, Vector2 anchor, Vector2 pos, float size = 44f)
        {
            Image dot = Rounded(parent, UiTheme.Main(UiStyle.Rose), size * 0.5f, "Badge");
            Place(dot.rectTransform, anchor, pos, new Vector2(size, size));
            var ring = Img(dot.rectTransform, UiSprites.Ring(12), Color.white, "Ring");
            Stretch(ring.rectTransform, -3f, -3f, -3f, -3f);
            Text t = Label(dot.rectTransform, text, Mathf.RoundToInt(size * 0.56f), Color.white, TextAnchor.MiddleCenter, true);
            Stretch(t.rectTransform);
            var bob = dot.gameObject.AddComponent<UiBob>();
            bob.Move = Vector2.zero;
            bob.Scale = 0.12f;
            bob.Speed = 5f;
            return dot.rectTransform;
        }

        /// <summary>Đường kẻ ngang mảnh (chia mục trong thẻ).</summary>
        public static Image Divider(Transform parent, float y, float width, Color? color = null)
        {
            Image line = Rounded(parent, color ?? UiTheme.Line, 2f, "Divider");
            Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(width, 4f));
            return line;
        }

        /// <summary>Số kiểu Việt: 1.250 (dấu chấm ngăn hàng nghìn).</summary>
        public static string Number(int v)
        {
            string s = Math.Abs(v).ToString(System.Globalization.CultureInfo.InvariantCulture);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (i > 0 && (s.Length - i) % 3 == 0) sb.Append('.');
                sb.Append(s[i]);
            }
            return (v < 0 ? "-" : "") + sb;
        }
    }
}
