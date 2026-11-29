using System;
using System.Collections.Generic;
using PawFit.Core.Audio;
using PawFit.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawFit.Battle.View
{
    /// <summary>Màu vết ngón tay sau khi nhấc tay: nhận chiêu (vàng) / vuốt sai (đỏ) / không tính (xám).</summary>
    public enum StrokeTint { Ok, Wrong, Ignored }

    /// <summary>Bóng mờ hướng dẫn ở sân tập (Phase 16): chạm, giữ, vuốt lên / xuống / ngang, nhảy rồi bổ xuống, vẽ hình, đỡ.</summary>
    public enum GhostKind { None = 0, Tap, Hold, SwipeUp, SwipeDown, SwipeSide, JumpDive, Shape, Guard }

    public struct LessonGhost
    {
        public GhostKind Kind;
        public Shape Shape;

        public LessonGhost(GhostKind kind, Shape shape = Shape.None)
        {
            Kind = kind;
            Shape = shape;
        }

        public bool Same(LessonGhost o) => o.Kind == Kind && o.Shape == Shape;
    }

    /// <summary>
    /// Giao diện màn đấu MÀN DỌC (Phase 16.2, uGUI dựng bằng code). Trên cùng: tên + máu + Nộ của đối thủ, đồng hồ số, nút Bỏ cuộc.
    /// Dưới cùng: tên + máu + Nộ + vạch hồi chiêu của bé, combo, nút Bé tự đánh. Giữa: chữ to (VS, Tuyệt chiêu), băng chữ đòn có tên,
    /// gợi ý. Vết ngón tay (đổi màu báo nhận / sai), vòng gồng lực quanh ngón tay khi giữ. Sân tập: bài đang học + 10 chấm +
    /// bóng mờ cách làm (chạm, giữ, vuốt, nhảy rồi bổ xuống, vẽ hình). Thẻ kết quả cuối trận.
    /// </summary>
    public sealed class BattleHud : MonoBehaviour
    {
        private static readonly Color RageColor = new Color(1f, 0.62f, 0.2f, 0.85f);
        private static readonly Color BarBack = new Color(0f, 0f, 0f, 0.35f);
        private static readonly Color GoldText = new Color(1f, 0.88f, 0.4f);
        private const int ChargeDots = 24, GhostDots = 26;

        private static Sprite _dot;

        private Canvas _canvas;
        private Font _font;
        private RectTransform _hpFill0, _hpFill1;
        private Text _timer, _lessonText, _hint, _big, _banner;
        private float _timeLeft = -1f;
        private Image[] _dots;
        private float _hintT, _bigT, _bannerT;
        private readonly List<(RectTransform rt, float t)> _trail = new List<(RectTransform, float)>();
        private RectTransform _button;
        private GameObject _result;
        private RectTransform _rageFill0, _rageFill1, _readyFill;
        private readonly Image[] _rageBacks = new Image[2];
        private readonly Image[] _rageImgs = new Image[2];
        private Image _readyImg;
        private Text _rageText0, _rageText1;
        private readonly float[] _rageFlash = new float[2];
        private readonly bool[] _rageFull = new bool[2];
        private Text _combo0, _combo1;
        private float _comboT0, _comboT1;
        private Image _dim;
        private float _dimT;
        private bool _ultReady;
        private RectTransform _autoButton;
        private Image _autoBack;
        private Text _autoLabel, _tactic;

        // vòng gồng lực quanh ngón tay (giữ rồi thả = húc)
        private RectTransform _chargeRoot;
        private readonly Image[] _charge = new Image[ChargeDots];
        private float _chargeK;
        private bool _chargeFull;

        // bóng mờ hướng dẫn ở sân tập
        private RectTransform _ghostRoot, _ghostRunner;
        private readonly List<RectTransform> _ghostDots = new List<RectTransform>();
        private LessonGhost _ghost;
        private List<Vector2[]> _ghostStrokes;

        /// <summary>Chữ nhắc cạnh vạch Nộ khi đầy (vd "vẽ ngôi sao ☆") — màn đấu đặt theo hệ của bé.</summary>
        public string UltimateHint { get; set; } = "vẽ Tuyệt chiêu";

        public bool ResultShown => _result != null;

        public static BattleHud Create(Transform parent, bool training, string myName, string foeName, Action onButton)
        {
            var go = new GameObject("BattleUI");
            go.transform.SetParent(parent, false);
            var hud = go.AddComponent<BattleHud>();
            hud.Build(training, myName, foeName, onButton);
            return hud;
        }

        private void Build(bool training, string myName, string foeName, Action onButton)
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 40;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            Transform root = transform;

            // màn tối mờ khi tung Tuyệt chiêu (dưới mọi chữ / vạch)
            RectTransform dim = Stretch(Panel(root, "Dim", new Color(0f, 0f, 0f, 0f)));
            _dim = dim.GetComponent<Image>();
            _dim.raycastTarget = false;

            // ---- trên cùng: đối thủ + đồng hồ + nút Bỏ cuộc / Xong
            RectTransform top = Panel(root, "Top", new Color(0f, 0f, 0f, 0.26f));
            top.anchorMin = new Vector2(0f, 1f);
            top.anchorMax = new Vector2(1f, 1f);
            top.pivot = new Vector2(0.5f, 1f);
            top.anchoredPosition = Vector2.zero;
            top.sizeDelta = new Vector2(0f, training ? 150f : 235f);
            top.GetComponent<Image>().raycastTarget = false;
            Label(root, foeName, 30, new Vector2(0f, 1f), new Vector2(44f, -42f), new Vector2(780f, 40f), TextAnchor.UpperLeft, new Color(1f, 1f, 1f, 0.9f));
            _hpFill1 = Bar(root, new Vector2(0f, 1f), new Vector2(44f, -70f), new Vector2(800f, 26f), new Color(1f, 0.6f, 0.52f, 0.9f));
            _button = Button(root, training ? "Xong" : "Bỏ cuộc", new Vector2(1f, 1f), new Vector2(-112f, training ? -76f : -186f), new Vector2(184f, 66f),
                             onButton, 28);
            if (!training)
            {
                _timer = Label(root, "", 66, new Vector2(1f, 1f), new Vector2(-112f, -80f), new Vector2(190f, 90f), TextAnchor.MiddleCenter, Color.white);
                _timer.fontStyle = FontStyle.Bold;
                _rageFill1 = Bar(root, new Vector2(0f, 1f), new Vector2(44f, -108f), new Vector2(560f, 13f), RageColor);
                _rageText1 = Label(root, "", 24, new Vector2(0f, 1f), new Vector2(624f, -114f), new Vector2(300f, 30f), TextAnchor.UpperLeft, RageColor);
            }
            _combo1 = Label(root, "", 54, new Vector2(0f, 1f), new Vector2(44f, training ? -190f : -270f), new Vector2(640f, 74f), TextAnchor.UpperLeft,
                            new Color(1f, 0.62f, 0.52f));
            _combo1.fontStyle = FontStyle.Bold;

            // ---- dưới cùng: bé của bạn
            RectTransform bottom = Panel(root, "Bottom", new Color(0f, 0f, 0f, 0.26f));
            bottom.anchorMin = Vector2.zero;
            bottom.anchorMax = new Vector2(1f, 0f);
            bottom.pivot = new Vector2(0.5f, 0f);
            bottom.anchoredPosition = Vector2.zero;
            bottom.sizeDelta = new Vector2(0f, training ? 150f : 205f);
            bottom.GetComponent<Image>().raycastTarget = false;
            Label(root, myName, 30, Vector2.zero, new Vector2(44f, training ? 118f : 178f), new Vector2(700f, 40f), TextAnchor.UpperLeft, new Color(1f, 1f, 1f, 0.9f));
            _hpFill0 = Bar(root, Vector2.zero, new Vector2(44f, training ? 86f : 146f), new Vector2(992f, 28f), new Color(0.55f, 1f, 0.66f, 0.9f));
            if (!training)
            {
                _rageFill0 = Bar(root, Vector2.zero, new Vector2(44f, 104f), new Vector2(620f, 14f), RageColor);
                _rageText0 = Label(root, "", 26, Vector2.zero, new Vector2(684f, 98f), new Vector2(360f, 32f), TextAnchor.UpperLeft, RageColor);
                _readyFill = Bar(root, Vector2.zero, new Vector2(44f, 78f), new Vector2(620f, 7f), new Color(1f, 1f, 1f, 0.35f));
                _readyImg = _readyFill.GetComponent<Image>();
                _rageBacks[0] = _rageFill0.parent.GetComponent<Image>();
                _rageBacks[1] = _rageFill1.parent.GetComponent<Image>();
                _rageImgs[0] = _rageFill0.GetComponent<Image>();
                _rageImgs[1] = _rageFill1.GetComponent<Image>();
                SetRage(0f, 0f);
            }
            _combo0 = Label(root, "", 60, new Vector2(1f, 0f), new Vector2(-44f, training ? 380f : 300f), new Vector2(640f, 80f), TextAnchor.UpperRight, GoldText);
            _combo0.fontStyle = FontStyle.Bold;

            // ---- giữa màn
            _big = Label(root, "", 76, new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(1040f, 120f), TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.45f));
            _big.fontStyle = FontStyle.Bold;
            _banner = Label(root, "", 70, new Vector2(0.5f, 0.5f), new Vector2(0f, 470f), new Vector2(1040f, 110f), TextAnchor.MiddleCenter, GoldText);
            _banner.fontStyle = FontStyle.Bold;
            _hint = Label(root, "", 36, new Vector2(0.5f, 0.5f), new Vector2(0f, training ? -470f : -360f), new Vector2(1000f, 130f), TextAnchor.MiddleCenter,
                          Color.white);

            if (training)
            {
                _lessonText = Label(root, "", 34, new Vector2(0.5f, 0f), new Vector2(0f, 300f), new Vector2(1010f, 100f), TextAnchor.MiddleCenter, Color.white);
                _dots = new Image[10];
                for (int i = 0; i < _dots.Length; i++)
                    _dots[i] = Box(root, new Vector2(0.5f, 0f), new Vector2(-252f + i * 56f, 225f), new Vector2(32f, 32f), new Color(1f, 1f, 1f, 0.25f));
                _ghostRoot = new GameObject("Ghost", typeof(RectTransform)).GetComponent<RectTransform>();
                _ghostRoot.SetParent(root, false);
                Place(_ghostRoot, new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(440f, 440f));
            }

            // vòng gồng lực quanh ngón tay
            _chargeRoot = new GameObject("Charge", typeof(RectTransform)).GetComponent<RectTransform>();
            _chargeRoot.SetParent(root, false);
            Place(_chargeRoot, Vector2.zero, Vector2.zero, new Vector2(10f, 10f));
            for (int i = 0; i < ChargeDots; i++)
            {
                float a = Mathf.PI * 0.5f - i / (float)ChargeDots * Mathf.PI * 2f;   // bắt đầu ở đỉnh, đi theo chiều kim đồng hồ
                _charge[i] = Box(_chargeRoot, new Vector2(0.5f, 0.5f), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 110f, new Vector2(22f, 22f), Color.white);
            }
            _chargeRoot.gameObject.SetActive(false);
        }

        /// <summary>Chạm này rơi vào nút (để không tính là thao tác đánh).</summary>
        public bool IsOverButton(Vector2 screen) =>
            (_button != null && RectTransformUtility.RectangleContainsScreenPoint(_button, screen, null)) ||
            (_autoButton != null && RectTransformUtility.RectangleContainsScreenPoint(_autoButton, screen, null)) || _result != null;

        /// <summary>Nút "Bé tự đánh" (Phase 14.2, góc dưới phải trên vạch máu) + dòng chiến thuật của bé trên tên bé.</summary>
        public void ShowAuto(Action onToggle)
        {
            if (_autoButton != null) return;
            _autoButton = Button(transform, "Bé tự đánh", new Vector2(1f, 0f), new Vector2(-170f, 255f), new Vector2(270f, 78f), onToggle, 30);
            _autoBack = _autoButton.GetComponent<Image>();
            _autoLabel = _autoButton.GetComponentInChildren<Text>();
            _tactic = Label(transform, "", 24, Vector2.zero, new Vector2(44f, 220f), new Vector2(700f, 32f), TextAnchor.UpperLeft, new Color(1f, 0.88f, 0.5f, 0.9f));
            SetAuto(false, null);
        }

        /// <summary>Bé đang tự đánh không + đang theo chiến thuật nào (null = giữ dòng cũ).</summary>
        public void SetAuto(bool on, string tactic)
        {
            if (_autoButton == null) return;
            _autoLabel.text = on ? "Bé đang tự đánh" : "Bé tự đánh";
            _autoBack.color = on ? new Color(1f, 0.86f, 0.45f, 0.95f) : new Color(1f, 1f, 1f, 0.85f);
            if (tactic != null) _tactic.text = "Bé tính: " + tactic;
            _tactic.enabled = on;
        }

        /// <summary>Máu của bé (dưới) / đối thủ (trên), 0..1.</summary>
        public void SetHp(float mine01, float foe01)
        {
            SetFill(_hpFill0, mine01);
            SetFill(_hpFill1, foe01);
        }

        /// <summary>Còn bao nhiêu giây (số to góc trên phải; dưới 10 giây thì đỏ + nhịp).</summary>
        public void SetTime(float secondsLeft)
        {
            if (_timer == null) return;
            int s = Mathf.Max(0, Mathf.CeilToInt(secondsLeft - 0.001f));
            if (Mathf.Approximately(_timeLeft, s)) return;
            _timeLeft = s;
            _timer.text = s.ToString();
            _timer.color = s <= 10 ? new Color(1f, 0.45f, 0.38f) : Color.white;
            if (s <= 10) _timer.transform.localScale = Vector3.one * 1.25f;
        }

        /// <summary>Vạch Nộ 2 bên (0..1). Đầy thì vạch sáng nhấp nháy + chữ "NỘ ĐẦY".</summary>
        public void SetRage(float mine01, float foe01)
        {
            if (_rageFill0 == null) return;
            SetFill(_rageFill0, mine01);
            SetFill(_rageFill1, foe01);
            _rageFull[0] = mine01 >= 0.999f;
            _rageFull[1] = foe01 >= 0.999f;
            _rageText0.text = _rageFull[0] && _ultReady ? "NỘ ĐẦY · " + UltimateHint + "!" : _rageFull[0] ? "NỘ ĐẦY" : "";
            _rageText1.text = _rageFull[1] ? "NỘ ĐẦY" : "";
        }

        /// <summary>Vẽ Tuyệt chiêu lúc chưa đầy Nộ: vạch Nộ của bên đó chớp đỏ.</summary>
        public void FlashRage(int side)
        {
            if (side == 0 || side == 1) _rageFlash[side] = 0.45f;
        }

        /// <summary>Vạch hồi chiêu dưới vạch Nộ của bé: đầy + sáng = đánh được ngay.</summary>
        public void SetReady(float ready01)
        {
            if (_readyFill == null) return;
            SetFill(_readyFill, ready01);
            _readyImg.color = ready01 >= 0.999f ? new Color(1f, 1f, 1f, 0.85f) : new Color(1f, 1f, 1f, 0.3f);
        }

        /// <summary>Tuyệt chiêu dùng được ngay (đầy Nộ + đã mở): chữ nhắc cạnh vạch Nộ.</summary>
        public void SetUltimateReady(bool ready) => _ultReady = ready;

        /// <summary>Chữ combo: bé (dưới phải) / đối thủ (trên trái), nảy to lên mỗi đòn nối.</summary>
        public void Combo(int side, int count)
        {
            if (count < 2) return;
            Text t = side == 0 ? _combo0 : _combo1;
            t.text = "x" + count + " COMBO";
            t.transform.localScale = Vector3.one * 1.45f;
            if (side == 0) _comboT0 = 1.2f;
            else _comboT1 = 1.2f;
        }

        /// <summary>Băng chữ to cho đòn có tên (SAO BĂNG!, PHẢN CÔNG!...): nảy to rồi thu lại.</summary>
        public void Banner(string text, Color color, float seconds = 1.1f)
        {
            _banner.text = text;
            _banner.color = color;
            _banner.transform.localScale = Vector3.one * 1.6f;
            _bannerT = seconds;
        }

        public void Hint(string text, float seconds = 1.6f)
        {
            _hint.text = text;
            _hintT = seconds;
        }

        public void Big(string text, float seconds = 1.4f)
        {
            _big.text = text;
            _bigT = seconds;
        }

        public void Dim(float seconds) => _dimT = Mathf.Max(_dimT, seconds);

        /// <summary>Vòng gồng lực quanh ngón tay (pixel màn hình): sáng dần theo k (0..1), full = gồng đủ lực (vàng, nhịp).</summary>
        public void SetCharge(bool on, Vector2 screen, float k, bool full)
        {
            if (_chargeRoot == null) return;
            _chargeRoot.gameObject.SetActive(on);
            if (!on) return;
            float s = _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f;
            _chargeRoot.anchoredPosition = screen * s;
            _chargeK = Mathf.Clamp01(k);
            _chargeFull = full;
        }

        /// <summary>Sân tập: bài đang học (chữ + 10 chấm tiến độ) + bóng mờ cách làm. text null = đã thuộc hết.</summary>
        public void SetLesson(string text, int progress, int needed, LessonGhost ghost)
        {
            if (_lessonText == null) return;
            _lessonText.text = text ?? "Đã thuộc hết chiêu đã mở — tập tự do";
            for (int i = 0; i < _dots.Length; i++)
                _dots[i].color = text != null && i < progress ? new Color(1f, 0.85f, 0.3f, 0.95f) : new Color(1f, 1f, 1f, 0.25f);
            ShowGhost(text != null ? ghost : new LessonGhost(GhostKind.None));
        }

        /// <summary>Nhấc tay xong: đổi màu cả vết vuốt (và giữ lâu hơn chút) để thấy nét đã được nhận hay chưa.</summary>
        public void TintTrail(StrokeTint tint)
        {
            Color c = tint == StrokeTint.Ok ? new Color(1f, 0.85f, 0.3f, 0.95f)
                    : tint == StrokeTint.Wrong ? new Color(1f, 0.35f, 0.3f, 0.95f) : new Color(0.7f, 0.7f, 0.7f, 0.6f);
            for (int i = 0; i < _trail.Count; i++)
            {
                (RectTransform rt, float t) = _trail[i];
                rt.GetComponent<Image>().color = c;
                _trail[i] = (rt, Mathf.Max(t, 0.35f));
            }
        }

        /// <summary>Vết ngón tay khi đang vuốt / vẽ.</summary>
        public void TrailAt(Vector2 screen)
        {
            if (_canvas == null) return;
            Image dot = Box(transform, Vector2.zero, Vector2.zero, new Vector2(24f, 24f), new Color(1f, 1f, 1f, 0.85f));
            var rt = (RectTransform)dot.transform;
            float k = _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f;
            rt.anchoredPosition = screen * k;
            _trail.Add((rt, 0.45f));
        }

        /// <summary>Thẻ kết quả: nút "Về vườn"; có `secondLabel` thì thêm nút thứ 2 bên cạnh (vd "Đánh lại").</summary>
        public void ShowResult(string title, string body, Action onClose, string secondLabel = null, Action onSecond = null)
        {
            if (_result != null) return;
            SetCharge(false, Vector2.zero, 0f, false);
            RectTransform dim = Stretch(Panel(transform, "Result", new Color(0f, 0f, 0f, 0.5f)));
            RectTransform card = Panel(dim, "Card", new Color(0.98f, 0.97f, 0.94f, 1f));
            Place(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940f, 820f));
            Text t = Label(card, title, 84, new Vector2(0.5f, 0.5f), new Vector2(0f, 290f), new Vector2(900f, 120f), TextAnchor.MiddleCenter,
                           new Color(0.25f, 0.2f, 0.2f));
            t.fontStyle = FontStyle.Bold;
            Label(card, body, 36, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(860f, 380f), TextAnchor.MiddleCenter, new Color(0.3f, 0.28f, 0.3f));
            if (string.IsNullOrEmpty(secondLabel))
                Button(card, "Về vườn", new Vector2(0.5f, 0.5f), new Vector2(0f, -300f), new Vector2(420f, 120f), onClose, 40);
            else
            {
                Button(card, "Về vườn", new Vector2(0.5f, 0.5f), new Vector2(-215f, -300f), new Vector2(400f, 120f), onClose, 40);
                Button(card, secondLabel, new Vector2(0.5f, 0.5f), new Vector2(215f, -300f), new Vector2(400f, 120f), onSecond, 40);
            }
            _result = dim.gameObject;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _dimT = Mathf.Max(0f, _dimT - dt);
            Color dc = _dim.color;
            dc.a = Mathf.MoveTowards(dc.a, _dimT > 0f ? 0.42f : 0f, dt * (_dimT > 0f ? 2.5f : 1.5f));
            _dim.color = dc;
            if (_hintT > 0f && (_hintT -= dt) <= 0f) _hint.text = "";
            if (_bigT > 0f && (_bigT -= dt) <= 0f) _big.text = "";
            if (_bannerT > 0f && (_bannerT -= dt) <= 0f) _banner.text = "";
            if (_comboT0 > 0f && (_comboT0 -= dt) <= 0f) _combo0.text = "";
            if (_comboT1 > 0f && (_comboT1 -= dt) <= 0f) _combo1.text = "";
            _combo0.transform.localScale = Vector3.MoveTowards(_combo0.transform.localScale, Vector3.one, dt * 4f);
            _combo1.transform.localScale = Vector3.MoveTowards(_combo1.transform.localScale, Vector3.one, dt * 4f);
            _banner.transform.localScale = Vector3.MoveTowards(_banner.transform.localScale, Vector3.one, dt * 3.5f);
            if (_timer != null) _timer.transform.localScale = Vector3.MoveTowards(_timer.transform.localScale, Vector3.one, dt * 1.5f);
            if (_rageFill0 != null)
            {
                float glow = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 9f);   // đầy Nộ: nhấp nháy
                for (int i = 0; i < 2; i++)
                {
                    _rageFlash[i] = Mathf.Max(0f, _rageFlash[i] - dt);
                    _rageBacks[i].color = _rageFlash[i] > 0f ? new Color(0.9f, 0.15f, 0.1f, 0.75f) : BarBack;
                    _rageImgs[i].color = _rageFull[i] ? new Color(1f, 0.75f + 0.2f * glow, 0.3f, glow) : RageColor;
                }
            }
            for (int i = _trail.Count - 1; i >= 0; i--)
            {
                (RectTransform rt, float t) = _trail[i];
                t -= dt;
                if (t <= 0f)
                {
                    Destroy(rt.gameObject);
                    _trail.RemoveAt(i);
                    continue;
                }
                rt.localScale = Vector3.one * Mathf.Clamp01(t / 0.45f);
                _trail[i] = (rt, t);
            }
            if (_chargeRoot != null && _chargeRoot.gameObject.activeSelf)
            {
                float pulse = _chargeFull ? 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 16f) : 1f;
                for (int i = 0; i < ChargeDots; i++)
                {
                    bool lit = i < _chargeK * ChargeDots;
                    _charge[i].color = !lit ? new Color(1f, 1f, 1f, 0.2f) : _chargeFull ? new Color(1f, 0.62f, 0.2f, pulse) : new Color(1f, 0.88f, 0.4f, 0.95f);
                    _charge[i].rectTransform.localScale = Vector3.one * (lit && _chargeFull ? 1.25f : 1f);
                }
            }
            UpdateGhost();
        }

        // ------------------------------------------------------------------ bóng mờ hướng dẫn (sân tập)

        private void ShowGhost(LessonGhost g)
        {
            if (_ghostRoot == null || (g.Same(_ghost) && _ghostStrokes != null)) return;
            _ghost = g;
            foreach (RectTransform d in _ghostDots) Destroy(d.gameObject);
            _ghostDots.Clear();
            if (_ghostRunner != null) Destroy(_ghostRunner.gameObject);
            _ghostRunner = null;
            _ghostStrokes = StrokesOf(g);
            if (g.Kind == GhostKind.None) return;
            Color c = g.Kind == GhostKind.Guard ? new Color(0.6f, 0.85f, 1f, 0.45f) : new Color(1f, 1f, 1f, 0.35f);
            if (g.Kind == GhostKind.Tap || g.Kind == GhostKind.Hold)   // vòng tròn quanh chỗ chạm
            {
                int n = g.Kind == GhostKind.Hold ? ChargeDots : 14;
                float r = g.Kind == GhostKind.Hold ? 0.3f : 0.16f;
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.PI * 0.5f - i / (float)n * Mathf.PI * 2f;
                    _ghostDots.Add((RectTransform)Box(_ghostRoot, new Vector2(0.5f, 0.5f), Local(new Vector2(0.5f + Mathf.Cos(a) * r, 0.5f + Mathf.Sin(a) * r)),
                                                      new Vector2(18f, 18f), c).transform);
                }
                _ghostRunner = (RectTransform)Box(_ghostRoot, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 46f), new Color(1f, 0.9f, 0.4f, 0.95f)).transform;
                return;
            }
            foreach (Vector2[] stroke in _ghostStrokes)
                for (int i = 0; i <= GhostDots; i++)
                    _ghostDots.Add((RectTransform)Box(_ghostRoot, new Vector2(0.5f, 0.5f), Local(PointOnPath(stroke, i / (float)GhostDots)),
                                                      new Vector2(16f, 16f), c).transform);
            _ghostRunner = (RectTransform)Box(_ghostRoot, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(32f, 32f),
                                              g.Kind == GhostKind.Guard ? new Color(0.6f, 0.85f, 1f, 0.95f) : new Color(1f, 0.9f, 0.4f, 0.95f)).transform;
        }

        /// <summary>Các nét của bóng mờ (khung 0..1, y hướng lên). Nhảy rồi bổ xuống = 2 nét riêng.</summary>
        private static List<Vector2[]> StrokesOf(LessonGhost g)
        {
            var list = new List<Vector2[]>();
            switch (g.Kind)
            {
                case GhostKind.SwipeUp: list.Add(new[] { new Vector2(0.5f, 0.1f), new Vector2(0.5f, 0.9f) }); break;
                case GhostKind.SwipeDown:
                case GhostKind.Guard: list.Add(new[] { new Vector2(0.5f, 0.9f), new Vector2(0.5f, 0.1f) }); break;
                case GhostKind.SwipeSide: list.Add(new[] { new Vector2(0.1f, 0.5f), new Vector2(0.9f, 0.5f) }); break;
                case GhostKind.JumpDive:
                    list.Add(new[] { new Vector2(0.3f, 0.12f), new Vector2(0.3f, 0.88f) });
                    list.Add(new[] { new Vector2(0.7f, 0.88f), new Vector2(0.7f, 0.12f) });
                    break;
                case GhostKind.Shape:
                {
                    List<GPoint> t = ShapeBook.Template(g.Shape);
                    if (t.Count < 2) break;
                    var p = new Vector2[t.Count];
                    for (int i = 0; i < t.Count; i++) p[i] = new Vector2(0.08f + 0.84f * t[i].X, 0.08f + 0.84f * t[i].Y);
                    list.Add(p);
                    break;
                }
            }
            return list;
        }

        /// <summary>Chấm sáng chạy theo đường bóng mờ (lần lượt từng nét); chạm = nháy, giữ = vòng sáng dần.</summary>
        private void UpdateGhost()
        {
            if (_ghostRunner == null) return;
            float now = Time.unscaledTime;
            if (_ghost.Kind == GhostKind.Tap)
            {
                float k = (now * 1.6f) % 1f;
                _ghostRunner.localScale = Vector3.one * (k < 0.2f ? 0.7f : 1f + 0.15f * Mathf.Sin(now * 6f));
                return;
            }
            if (_ghost.Kind == GhostKind.Hold)
            {
                float k = (now / 1.3f) % 1f;
                int lit = Mathf.FloorToInt(Mathf.Clamp01(k / 0.75f) * _ghostDots.Count);
                for (int i = 0; i < _ghostDots.Count; i++)
                    _ghostDots[i].GetComponent<Image>().color = i < lit ? new Color(1f, 0.85f, 0.35f, 0.95f) : new Color(1f, 1f, 1f, 0.3f);
                _ghostRunner.localScale = Vector3.one * (0.8f + 0.35f * Mathf.Clamp01(k / 0.75f));
                return;
            }
            if (_ghostStrokes == null || _ghostStrokes.Count == 0) return;
            const float per = 1.1f, rest = 0.25f;
            float cycle = (per + rest) * _ghostStrokes.Count;
            float t = now % cycle;
            int s = Mathf.Min(_ghostStrokes.Count - 1, Mathf.FloorToInt(t / (per + rest)));
            float u = Mathf.Clamp01((t - s * (per + rest)) / per);
            _ghostRunner.anchoredPosition = Local(PointOnPath(_ghostStrokes[s], u));
        }

        /// <summary>Điểm trong khung 0..1 → tọa độ trong khung bóng mờ.</summary>
        private Vector2 Local(Vector2 p)
        {
            Vector2 size = _ghostRoot.sizeDelta;
            return new Vector2((p.x - 0.5f) * size.x, (p.y - 0.5f) * size.y);
        }

        /// <summary>Điểm ở vị trí u (0..1) theo chiều dài đường gấp khúc (khung 0..1).</summary>
        private static Vector2 PointOnPath(Vector2[] path, float u)
        {
            float total = 0f;
            for (int i = 1; i < path.Length; i++) total += Vector2.Distance(path[i - 1], path[i]);
            float want = u * total;
            for (int i = 1; i < path.Length; i++)
            {
                float seg = Vector2.Distance(path[i - 1], path[i]);
                if (want <= seg || i == path.Length - 1) return Vector2.Lerp(path[i - 1], path[i], seg > 0f ? Mathf.Clamp01(want / seg) : 0f);
                want -= seg;
            }
            return path.Length > 0 ? path[0] : new Vector2(0.5f, 0.5f);
        }

        // ------------------------------------------------------------------ dựng UI

        /// <summary>Chấm tròn mềm dựng 1 lần bằng code (vết ngón tay, vòng gồng lực, bóng mờ).</summary>
        private static Sprite DotSprite()
        {
            if (_dot != null) return _dot;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - n * 0.5f, dy = y + 0.5f - n * 0.5f;
                    float a = Mathf.Clamp01(n * 0.5f - Mathf.Sqrt(dx * dx + dy * dy));   // mép mịn 1 pixel
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply();
            _dot = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f));
            return _dot;
        }

        private static void SetFill(RectTransform fill, float v)
        {
            if (fill == null) return;
            Vector3 s = fill.localScale;
            s.x = Mathf.Clamp01(v);
            fill.localScale = s;
        }

        /// <summary>Vạch đầy dần từ trái sang; pos = góc trên trái của vạch.</summary>
        private RectTransform Bar(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color fill)
        {
            RectTransform bg = Panel(parent, "Bar", BarBack);
            Place(bg, anchor, pos, size);
            bg.pivot = new Vector2(0f, 1f);
            bg.anchoredPosition = pos;
            bg.GetComponent<Image>().raycastTarget = false;
            RectTransform f = Stretch(Panel(bg, "Fill", fill));
            f.pivot = new Vector2(0f, 0.5f);   // co về đầu vạch
            f.GetComponent<Image>().raycastTarget = false;
            return f;
        }

        private Image Box(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color c)
        {
            RectTransform rt = Panel(parent, "Dot", c);
            Place(rt, anchor, pos, size);
            Image img = rt.GetComponent<Image>();
            img.sprite = DotSprite();
            img.raycastTarget = false;
            return img;
        }

        private RectTransform Button(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Action onClick, int fontSize)
        {
            RectTransform rt = Panel(parent, "Button", new Color(1f, 1f, 1f, 0.85f));
            Place(rt, anchor, pos, size);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = rt.GetComponent<Image>();
            b.onClick.AddListener(() =>
            {
                Sfx.Play(SoundId.UiTap, 0.3f);
                onClick?.Invoke();
            });
            Label(rt, label, fontSize, new Vector2(0.5f, 0.5f), Vector2.zero, size, TextAnchor.MiddleCenter, new Color(0.2f, 0.2f, 0.25f));
            return rt;
        }

        private Text Label(Transform parent, string text, int size, Vector2 anchor, Vector2 pos, Vector2 box, TextAnchor align, Color color)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            Place(rt, anchor, pos, box);
            rt.pivot = new Vector2(align == TextAnchor.UpperLeft ? 0f : align == TextAnchor.UpperRight ? 1f : 0.5f, 0.5f);
            rt.anchoredPosition = pos;
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        private static RectTransform Panel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>().color = color;
            return (RectTransform)go.transform;
        }

        private static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
