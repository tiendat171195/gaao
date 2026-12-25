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
    /// 25/12 (Dat: "làm lại toàn bộ giao diện menu, ô, chữ... chưa match style game"): bỏ kính tím, theo đúng chất liệu trong vườn (gỗ, giấy, lá, mật ong).
    ///  * Thẻ / menu = GIẤY kem trong khung gỗ, chữ nâu (<see cref="Ink"/>, <see cref="InkSoft"/>); đầu đề = tấm biển gỗ, chữ kem.
    ///  * Thứ nằm thẳng trên cảnh 3D (chip, thanh máu, dòng báo) = GỖ, chữ kem (<see cref="OnWood"/>, <see cref="OnWoodSoft"/>).
    ///  * Nút: lá xanh = việc chính (Mint, Coral); mật ong = đang chọn / nổi bật / Coin (Sun, Gold); gỗ nhạt = việc thường (Sky, Grape, Teal);
    ///    giấy = việc phụ (Light); đỏ ngói = bỏ, nguy hiểm (Rose); xám giấy = khóa (Stone).
    /// <see cref="Main"/> vẫn trả màu gốc của từng kiểu (thanh máu, vòng, hệ...), còn mặt nút / chip dùng <see cref="Face"/>.
    /// Font: PawAI-Body cho chữ thường, PawAI-Title cho tiêu đề / nút / con số — đủ dấu tiếng Việt (nguồn + giấy phép: Docs/FONT_LICENSES.md).
    /// Thiếu file font (chưa pull đủ) thì dùng font có sẵn của Unity.
    /// </summary>
    public static class UiTheme
    {
        /// <summary>Nền thẻ / bong bóng: giấy kem.</summary>
        public static readonly Color Paper = Prim.Hex("#FCF2DD");
        /// <summary>Ô chìm trong thẻ (hộp số, hàng lựa chọn, dòng sổ tay).</summary>
        public static readonly Color PaperDeep = Prim.Hex("#F3E2C0");
        /// <summary>Ô bị khóa / mờ trong thẻ.</summary>
        public static readonly Color PaperOff = Prim.Hex("#F4E9D2");
        public static readonly Color Card = Prim.Hex("#FFF8E9");
        /// <summary>Chữ chính trên giấy (nâu gỗ sẫm).</summary>
        public static readonly Color Ink = Prim.Hex("#4A2F1C");
        public static readonly Color InkSoft = Prim.Hex("#80603F");
        /// <summary>Chữ / icon trên giấy của thứ đang khóa.</summary>
        public static readonly Color InkOff = Prim.Hex("#B5A081");
        /// <summary>Chữ nhấn trên giấy (nâu cam, đọc rõ hơn mật ong).</summary>
        public static readonly Color InkAccent = Prim.Hex("#B4601A");
        /// <summary>Chữ đặt trên nền mật ong.</summary>
        public static readonly Color InkDark = Prim.Hex("#4A2C12");
        /// <summary>Chữ trên gỗ / trên cảnh 3D.</summary>
        public static readonly Color OnWood = Prim.Hex("#FFF5E1");
        public static readonly Color OnWoodSoft = Prim.Hex("#EBD5B3");
        /// <summary>Nền gỗ sẫm hơi trong: thanh máu, viên chữ nằm trên cảnh (thấy cảnh mờ phía sau).</summary>
        public static readonly Color WoodGlass = new Color(0.235f, 0.145f, 0.085f, 0.84f);
        public static readonly Color WoodDark = Prim.Hex("#4F301C");
        /// <summary>Tấm gỗ sẫm đặc (bảng tháp, thẻ kết quả tháp) và ô chìm sáng hơn 1 chút trong đó.</summary>
        public static readonly Color Wood = Prim.Hex("#3E2617");
        public static readonly Color WoodCell = new Color(1f, 0.87f, 0.68f, 0.12f);
        /// <summary>Ô chìm nhẹ trên giấy (số liệu, mục tiêu, phần thưởng).</summary>
        public static readonly Color PaperCell = new Color(0.6f, 0.4f, 0.2f, 0.13f);

        /// <summary>Đỏ gạch cho chữ cảnh báo trên giấy.</summary>
        public static readonly Color InkBad = Prim.Hex("#B8412C");

        public static readonly Color WoodRim = Prim.Hex("#B5804E");
        public static readonly Color Line = new Color(0.55f, 0.37f, 0.2f, 0.28f);
        /// <summary>Màu nhấn: mật ong (vòng lớn, icon Coin, mục đang chọn).</summary>
        public static readonly Color Accent = Prim.Hex("#F9B943");
        public static readonly Color AccentDeep = Prim.Hex("#B9741F");
        /// <summary>Đĩa icon trên giấy (mật ong nhạt), icon nâu.</summary>
        public static readonly Color Honey = Prim.Hex("#FAD792");
        /// <summary>Lá xanh: nút việc chính.</summary>
        public static readonly Color Leaf = Prim.Hex("#7FB645");
        public static readonly Color LeafDeep = Prim.Hex("#456E22");
        /// <summary>Ô gõ chữ.</summary>
        public static readonly Color Field = Prim.Hex("#FFFDF6");
        public static readonly Color Gold = Prim.Hex("#FFD15C");
        public static readonly Color GoldDeep = Prim.Hex("#C27A1C");
        public static readonly Color HeartPink = Prim.Hex("#EE6A66");
        public static readonly Color Shade = new Color(0.2f, 0.11f, 0.05f, 1f);
        public static readonly Color DimBack = new Color(0.14f, 0.08f, 0.04f, 0.55f);

        /// <summary>Danh sách lựa chọn: mọi nút cùng 1 mặt gỗ nhạt (hết cầu vồng); nút cuối (Thôi) = nút phụ màu giấy.</summary>
        public static readonly UiStyle[] Cycle = { UiStyle.Sky };

        /// <summary>Nút việc chính (lá xanh).</summary>
        public static bool IsLeaf(UiStyle s) => s == UiStyle.Mint || s == UiStyle.Coral;
        /// <summary>Nút mật ong (đang chọn, nổi bật, Coin).</summary>
        public static bool IsHoney(UiStyle s) => s == UiStyle.Sun || s == UiStyle.Gold;
        /// <summary>Kiểu nút chính (lá / mật ong) hay thường.</summary>
        public static bool IsPrimary(UiStyle s) => IsLeaf(s) || IsHoney(s);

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
                case UiStyle.Coral: return Prim.Hex("#F0764F");
                case UiStyle.Sky: return Prim.Hex("#54AEDD");
                case UiStyle.Mint: return Prim.Hex("#6DB84F");
                case UiStyle.Sun: return Prim.Hex("#FBBE45");
                case UiStyle.Grape: return Prim.Hex("#9C82D8");
                case UiStyle.Teal: return Prim.Hex("#6FA5AE");
                case UiStyle.Rose: return Prim.Hex("#E2614F");
                case UiStyle.Stone: return Prim.Hex("#C4B49C");
                case UiStyle.Light: return Prim.Hex("#FFFFFF");
                case UiStyle.Gold: return Prim.Hex("#FFD15C");
                default: return WoodGlass;   // Glass
            }
        }

        /// <summary>Mặt nút / nền chip theo kiểu.</summary>
        public static Color Face(UiStyle s)
        {
            if (IsLeaf(s)) return Leaf;
            if (IsHoney(s)) return Accent;
            switch (s)
            {
                case UiStyle.Light: return Prim.Hex("#FFF6E2");
                case UiStyle.Stone: return Prim.Hex("#DDD0B8");
                case UiStyle.Rose: return Prim.Hex("#DD6A4E");
                case UiStyle.Glass: return WoodGlass;
                default: return Prim.Hex("#EBCB94");   // gỗ nhạt
            }
        }

        /// <summary>Viền + bề dày dưới của nút (đậm hơn mặt nút).</summary>
        public static Color Side(UiStyle s)
        {
            if (IsLeaf(s)) return LeafDeep;
            if (IsHoney(s)) return AccentDeep;
            switch (s)
            {
                case UiStyle.Light: return Prim.Hex("#A97C4E");
                case UiStyle.Stone: return Prim.Hex("#B3A186");
                case UiStyle.Rose: return Prim.Hex("#8E3322");
                case UiStyle.Glass: return WoodDark;
                default: return Prim.Hex("#97683A");
            }
        }

        /// <summary>Màu chữ trên nút / chip.</summary>
        public static Color TextOn(UiStyle s)
        {
            if (IsLeaf(s) || s == UiStyle.Rose) return Prim.Hex("#FFFCF0");
            if (IsHoney(s)) return InkDark;
            return s == UiStyle.Glass ? OnWood : s == UiStyle.Stone ? Prim.Hex("#978467") : Ink;
        }
    }

    // ====================================================================== thành phần nhỏ

    /// <summary>Nút kẹo lún xuống khi đè ngón tay, nảy lên khi thả (mặt nút trượt xuống che mặt bên).</summary>
    public sealed class UiPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public RectTransform Face;
        public float Depth = 8f;
        /// <summary>Viền chừa quanh mặt nút (thấy màu mặt bên).</summary>
        public float Inset;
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
            Face.offsetMin = new Vector2(Inset, Inset + Depth * (1f - 0.8f * k));
            Face.offsetMax = new Vector2(-Inset, -Inset - Depth * 0.8f * k);
        }
    }

    /// <summary>Bay từ chỗ `From` (lệch so với chỗ đứng) về đúng chỗ, vừa bay vừa lớn lên: nút menu bung ra, kệ trượt lên.</summary>
    public sealed class UiSlide : MonoBehaviour
    {
        public Vector2 From;
        public float Delay, Duration = 0.3f, Small = 1f;
        private Vector2 _home;
        private float _t;

        /// <summary>Gọi sau khi đã đặt chỗ đứng + các số ở trên.</summary>
        public void Begin()
        {
            _home = ((RectTransform)transform).anchoredPosition;
            _t = 0f;
            Apply(0f);
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01((_t - Delay) / Mathf.Max(0.01f, Duration));
            Apply(k);
            if (k >= 1f) enabled = false;
        }

        private void Apply(float k)
        {
            float e = UiPop.EaseOutBack(k);
            ((RectTransform)transform).anchoredPosition = _home + From * (1f - e);
            transform.localScale = Vector3.one * (k <= 0f && Small < 1f ? 0f : Small + (1f - Small) * e);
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
        public Image Base, Face, Icon;
        public Text Label;
        public UiStyle Style;

        public void Apply(UiStyle style, bool enabled = true)
        {
            Style = style;
            UiStyle s = enabled ? style : UiStyle.Stone;
            if (Base != null) Base.color = UiTheme.Side(s);
            if (Face != null) Face.color = UiTheme.Face(s);
            Color text = UiTheme.TextOn(s);
            bool lightText = text.r > 0.9f && text.g > 0.9f && text.b > 0.9f;
            if (Label != null) Label.color = text;
            if (Icon != null) Icon.color = text;
            var shadow = Label != null ? Label.GetComponent<Shadow>() : null;
            if (shadow != null)
            {
                Color side = UiTheme.Side(s);
                shadow.effectColor = new Color(side.r, side.g, side.b, lightText ? 0.75f : 0f);   // chữ kem trên lá / ngói: bóng cùng màu viền nút
            }
        }
    }

    // ====================================================================== hàm dựng

    /// <summary>
    /// Dựng UI bằng code (uGUI, không cần prefab) theo cùng 1 kiểu "giấy + gỗ": canvas có vùng an toàn, thẻ giấy trong khung gỗ + nảy khi hiện,
    /// biển gỗ làm đầu đề, nút có viền + bề dày (lún khi bấm), nút tròn có icon, thanh trượt mượt, chip ván gỗ (icon + chữ), chấm đỏ báo, lớp tối.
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
            Image img = Img(parent, UiSprites.Shadow(), new Color(0.16f, 0.08f, 0.02f, alpha), name);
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

        /// <summary>Hình màu của biểu tượng (UiArt) to hơn khung một chút; biểu tượng chưa có hình màu thì nét 1 màu `flat`. alpha &lt; 1 = mờ (đã nhận, chưa mở).</summary>
        public static Image Art(Transform parent, UiIcon icon, Color flat, float size, float alpha = 1f, string name = "Icon")
        {
            Sprite art = UiArt.Get(icon);
            Image img = Icon(parent, icon, art != null ? new Color(1f, 1f, 1f, alpha) : new Color(flat.r, flat.g, flat.b, flat.a * alpha), art != null ? size * 1.24f : size, name);
            if (art != null) img.sprite = art;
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

        /// <summary>
        /// Mặt giấy trong khung gỗ cho 1 khung có sẵn (bóng đổ + giấy + khung), đặt dưới mọi thứ thêm sau. Trả mặt giấy (nhận chạm để không lọt xuống dưới).
        /// frame = false: tờ giấy trơn không khung.
        /// </summary>
        public static Image Sheet(RectTransform root, float radius = 46f, Color? paper = null, bool frame = true)
        {
            ShadowFor(root, radius, 0.36f, 12f);
            Image body = Rounded(root, paper ?? UiTheme.Paper, radius, "Body");
            body.sprite = UiSprites.Paper();
            float edge = frame ? 3f : 0f;   // giấy chui dưới khung, mép khung che mép giấy
            Stretch(body.rectTransform, edge, edge, edge, edge);
            body.raycastTarget = true;
            if (!frame) return body;
            Image rim = Rounded(root, Color.white, radius, "Frame");
            rim.sprite = UiSprites.Frame();
            Stretch(rim.rectTransform);
            return body;
        }

        /// <summary>Thẻ giấy trong khung gỗ, có bóng đổ, nảy khi hiện. Trả về thân thẻ (đặt nội dung vào đây).</summary>
        public static RectTransform Card(Transform parent, Vector2 size, Color? color = null, float radius = 46f, bool pop = true, string name = "Card")
        {
            RectTransform root = Node(parent, name);
            root.sizeDelta = size;
            Sheet(root, radius, color);
            if (pop) root.gameObject.AddComponent<UiPop>();
            return root;
        }

        /// <summary>Tấm ván gỗ có vân, phủ kín cha (nền chip, dòng báo, đầu đề). corner = bán kính góc.</summary>
        public static Image Board(Transform parent, float corner = 26f, string name = "Board")
        {
            Image img = Img(parent, UiSprites.Board(), Color.white, name);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = UiSprites.BoardBorder / Mathf.Max(8f, corner * 1.3f);
            Stretch(img.rectTransform);
            return img;
        }

        /// <summary>Nền gỗ sẫm hơi trong, viền gỗ sáng mảnh, phủ kín cha: đặt trên cảnh 3D (thanh máu, viên chữ, thẻ chiêu). Trả nền (đổi màu được).</summary>
        public static Image Panel(Transform parent, float radius, Color? color = null, string name = "Back")
        {
            Image back = Rounded(parent, color ?? UiTheme.WoodGlass, radius, name);
            Stretch(back.rectTransform);
            Edge(back.rectTransform, radius);
            return back;
        }

        /// <summary>Viền gỗ sáng mảnh sát mép trong của cha.</summary>
        public static Image Edge(Transform parent, float radius, Color? color = null)
        {
            Image rim = Rounded(parent, color ?? new Color(UiTheme.WoodRim.r, UiTheme.WoodRim.g, UiTheme.WoodRim.b, 0.95f), radius, "Edge");
            rim.sprite = UiSprites.Outline();
            Stretch(rim.rectTransform);
            return rim;
        }

        /// <summary>
        /// Đầu đề thẻ: tấm biển gỗ treo ngang mép trên (nhô ra 2 bên), 2 đầu đinh, nhánh lá ở góc, đĩa icon mật ong + tên canh trái
        /// (không icon thì tên canh giữa). y = tâm biển tính từ mép trên thẻ; right = chỗ chừa bên phải (nút X). Trả chữ tên.
        /// </summary>
        public static Text Sign(RectTransform card, string title, UiIcon? icon, float y = -46f, float height = 116f, float right = 0f, int size = 48)
        {
            RectTransform sign = Node(card, "Sign");
            sign.anchorMin = new Vector2(0f, 1f);
            sign.anchorMax = new Vector2(1f, 1f);
            sign.pivot = new Vector2(0.5f, 0.5f);
            sign.anchoredPosition = new Vector2(0f, y);
            sign.sizeDelta = new Vector2(28f, height);
            Image shade = ShadowFor(sign, 26f, 0.3f, 9f);
            shade.name = "SignShadow";
            Board(sign, 26f);
            for (int i = 0; i < 2; i++)
            {
                Image nail = Img(sign, UiSprites.Dot(), Prim.Hex("#4A2D1A"), "Nail");
                Place(nail.rectTransform, new Vector2(i, 0.5f), new Vector2(i == 0 ? 24f : -24f, 0f), new Vector2(15f, 15f));
                Image shine = Img(nail.rectTransform, UiSprites.Dot(), Prim.Hex("#C9A27A"), "Shine");
                Place(shine.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-2f, 2f), new Vector2(6f, 6f));
            }
            float left = 52f;
            if (icon.HasValue)
            {
                float d = height - 34f;
                Disc(sign, icon.Value, d, new Vector2(0f, 0.5f), new Vector2(50f + d * 0.5f, 1f), true);
                left = 50f + d + 22f;
            }
            Text t = Shadowed(Fit(Label(sign, title, size, UiTheme.OnWood, icon.HasValue ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, true), 26),
                              new Color(0.24f, 0.13f, 0.06f, 0.85f), -3f);
            Stretch(t.rectTransform, left, 8f, Mathf.Max(right, 46f), 6f);
            Image sprig = Img(sign, UiSprites.Sprig(), Color.white, "Sprig");
            Place(sprig.rectTransform, new Vector2(0f, 1f), new Vector2(12f, 2f), new Vector2(112f, 90f));
            return t;
        }

        /// <summary>Hình màu to hơn đĩa cùng chỗ bao nhiêu lần.</summary>
        public const float ArtScale = 1.32f;

        /// <summary>Đĩa icon: strong = mật ong đậm có viền (đầu đề, chip gỗ), không thì mật ong nhạt (hàng trong thẻ giấy). Icon nâu.</summary>
        public static Image Disc(Transform parent, UiIcon icon, float size, Vector2 anchor, Vector2 pos, bool strong = false, bool on = true)
        {
            Sprite art = UiArt.Get(icon);
            if (art != null)   // có hình màu: miếng dán to, không cần đĩa
            {
                Image pic = Img(parent, art, on ? Color.white : new Color(1f, 1f, 1f, 0.45f), "Art");
                Place(pic.rectTransform, anchor, pos, new Vector2(size * ArtScale, size * ArtScale));
                return pic;
            }
            Image rim = Img(parent, UiSprites.Dot(), !on ? UiTheme.PaperDeep : strong ? UiTheme.AccentDeep : Prim.Hex("#E8B867"), "Disc");
            Place(rim.rectTransform, anchor, pos, new Vector2(size, size));
            Image face = Img(rim.rectTransform, UiSprites.Dot(), !on ? UiTheme.PaperOff : strong ? UiTheme.Accent : UiTheme.Honey, "Face");
            float edge = strong ? 4f : 2.5f;
            Stretch(face.rectTransform, edge, edge, edge, edge);
            Image ic = Icon(rim.rectTransform, icon, !on ? UiTheme.InkOff : strong ? UiTheme.InkDark : Prim.Hex("#8A4B16"), size * 0.6f);
            Place(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.6f, size * 0.6f));
            return ic;
        }

        /// <summary>Đầu đề thẻ kết quả / cách chơi: biển gỗ canh giữa, chữ to. style chỉ đổi màu chữ (thắng = vàng, thua = hồng nhạt).</summary>
        public static Text Ribbon(RectTransform card, string title, UiStyle style, float height = 120f, int size = 52)
        {
            Text t = Sign(card, title, null, -height * 0.5f + 14f, height, 0f, size);
            t.color = UiTheme.IsHoney(style) || style == UiStyle.Mint ? Prim.Hex("#FFE9A8") : style == UiStyle.Rose ? Prim.Hex("#FFD8C8") : UiTheme.OnWood;
            return t;
        }

        /// <summary>
        /// Nút: bóng đổ + mặt bên (viền + bề dày dưới) + mặt nút có gờ sáng + (icon) + chữ. Bấm lún xuống, có tiếng "tách".
        /// Chữ tự thu nhỏ cho vừa. fontSize 0 = theo chiều cao nút.
        /// </summary>
        public static Button Button(Transform parent, string label, UiStyle style, Vector2 size, UiIcon? icon = null, int fontSize = 0,
                                    float radius = -1f, string name = "Button")
        {
            RectTransform root = Node(parent, name);
            root.sizeDelta = size;
            float r = radius > 0f ? radius : Mathf.Min(size.y * 0.5f, 36f);
            float depth = Mathf.Clamp(size.y * 0.07f, 4f, 9f), inset = Mathf.Clamp(size.y * 0.035f, 3f, 4.5f);
            ShadowFor(root, r, 0.3f, 6f);
            Image side = Rounded(root, UiTheme.Side(style), r, "Side");
            Stretch(side.rectTransform);
            side.raycastTarget = true;
            Image face = Rounded(root, UiTheme.Face(style), Mathf.Max(4f, r - inset), "Face");
            face.sprite = UiSprites.Bevel();
            Stretch(face.rectTransform, inset, inset + depth, inset, inset);

            var look = root.gameObject.AddComponent<UiButtonLook>();
            look.Base = side;
            look.Face = face;
            int fs = fontSize > 0 ? fontSize : Mathf.RoundToInt(Mathf.Clamp((size.y - depth) * 0.42f, 22f, 52f));
            float iconSize = (size.y - depth) * 0.52f;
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
            press.Inset = inset;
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
            Image back = Rounded(root, track ?? new Color(0.36f, 0.22f, 0.1f, 0.34f), r, "Track");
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

        /// <summary>Chip: tấm ván gỗ nhỏ (Glass) hoặc viên màu, có đĩa icon bên trái + chữ (Coin, tên bé, tiến độ tải AI). Trả gốc chip.</summary>
        public static RectTransform Chip(Transform parent, UiIcon icon, string text, Vector2 size, out Text label,
                                         UiStyle style = UiStyle.Glass, string name = "Chip")
        {
            RectTransform root = Node(parent, name);
            root.sizeDelta = size;
            ShadowFor(root, size.y * 0.3f, 0.32f, 6f);
            Image back;
            if (style == UiStyle.Glass) back = Board(root, size.y * 0.28f, "Back");
            else
            {
                Stretch(Rounded(root, UiTheme.Side(style), size.y * 0.5f, "Side").rectTransform);
                back = Rounded(root, UiTheme.Face(style), size.y * 0.5f - 3f, "Back");
                back.sprite = UiSprites.Bevel();
                Stretch(back.rectTransform, 3f, 6f, 3f, 3f);
            }
            back.raycastTarget = true;
            float d = size.y - 22f;
            Disc(root, icon, d, new Vector2(0f, 0.5f), new Vector2(14f + d * 0.5f, 1f), true);
            label = Fit(Label(root, text, Mathf.RoundToInt(size.y * 0.44f), UiTheme.TextOn(style), TextAnchor.MiddleLeft, true), 16);
            Stretch(label.rectTransform, d + 28f, 2f, 22f, 0f);
            if (!UiTheme.IsHoney(style)) Shadowed(label, new Color(0.22f, 0.12f, 0.05f, 0.8f), -2.5f);
            return root;
        }

        /// <summary>Chấm đỏ báo có số (hòm thư có quà...). Trả gốc để ẩn / hiện.</summary>
        public static RectTransform Badge(Transform parent, string text, Vector2 anchor, Vector2 pos, float size = 44f)
        {
            Image dot = Rounded(parent, UiTheme.Main(UiStyle.Rose), size * 0.5f, "Badge");
            Place(dot.rectTransform, anchor, pos, new Vector2(size, size));
            var ring = Img(dot.rectTransform, UiSprites.Ring(12), UiTheme.OnWood, "Ring");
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
