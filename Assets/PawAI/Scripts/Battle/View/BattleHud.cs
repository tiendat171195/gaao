using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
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
    /// Giao diện màn đấu MÀN DỌC (Phase 16.2; Phase 18 làm lại theo bộ giao diện chung). Trên cùng: thẻ kính mờ của đối thủ (icon hệ, tên,
    /// máu có vệt hụt chạy chậm, Nộ), đồng hồ tròn, nút Bỏ cuộc. Dưới cùng: thẻ của bé (máu, Nộ + nhắc Tuyệt chiêu, vạch hồi chiêu), nút
    /// Bé tự đánh. Giữa: màn VS lúc vào trận, chữ to, băng đòn có tên, combo, gợi ý. Vòng gồng lực chạy liền quanh ngón tay, vết ngón tay
    /// đổi màu báo nhận / sai. Sân tập: bài đang học + 10 chấm + bóng mờ cách làm. Thẻ kết quả có dải màu thắng / thua.
    /// </summary>
    public sealed class BattleHud : MonoBehaviour
    {
        private static readonly Color RageColor = Prim.Hex("#FF9F43");
        private static readonly Color MyHp = Prim.Hex("#5BE08F");
        private static readonly Color FoeHp = Prim.Hex("#FF6B6B");
        private const int GhostDots = 26;

        private Canvas _canvas;
        private RectTransform _safe;
        private UiBar _hp0, _hp1, _rage0, _rage1, _ready;
        private Text _timer, _lessonText, _hint, _big, _banner;
        private RectTransform _hintBox, _bannerBox, _timerBox;
        private Image _timerRing;
        private float _timeLeft = -1f, _roundTime = 90f;
        private Image[] _dots;
        private float _hintT, _bigT, _bannerT;
        private readonly List<(RectTransform rt, float t)> _trail = new List<(RectTransform, float)>();
        private RectTransform _button;
        private GameObject _result;
        private Text _rageText0, _rageText1;
        private readonly float[] _rageFlash = new float[2];
        private readonly bool[] _rageFull = new bool[2];
        private Text _combo0, _combo1;
        private float _comboT0, _comboT1;
        private Image _dim;
        private float _dimT;
        private bool _ultReady;
        private Button _autoButton;
        private Text _tactic;
        private Image _el0, _el1, _elIcon0, _elIcon1;
        private GameObject _vs;
        private float _vsT;

        // vòng gồng lực quanh ngón tay (giữ rồi thả = húc)
        private RectTransform _chargeRoot;
        private Image _chargeFill, _chargeGlow;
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
            _safe = Ui.Canvas("BattleCanvas", 40, out _canvas, transform);
            Transform full = _canvas.transform;

            // màn tối mờ khi tung Tuyệt chiêu (dưới mọi chữ / vạch)
            _dim = Ui.Img(full, null, new Color(0.105f, 0.061f, 0.035f, 0f), "UltDim");
            Ui.Stretch(_dim.rectTransform);
            _dim.transform.SetAsFirstSibling();

            // ---- trên cùng: đối thủ + đồng hồ + nút Bỏ cuộc / Xong
            RectTransform top = BattleUi.Glass(_safe, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -16f), training ? 150f : 196f);
            _el1 = BattleUi.Element(top, out _elIcon1, new Vector2(0f, 0.5f), new Vector2(88f, training ? 0f : 6f), BattleElement.None);
            float hpW = training ? 620f : 700f;
            Text fn = Ui.Outlined(Ui.Fit(Ui.Label(top, foeName, 34, UiTheme.OnWood, TextAnchor.MiddleLeft, true), 20), new Color(0f, 0f, 0f, 0.45f), 2f);
            Ui.Place(fn.rectTransform, new Vector2(0f, 1f), new Vector2(160f + hpW * 0.5f, -38f), new Vector2(hpW, 46f));
            _hp1 = Ui.Bar(top, new Vector2(hpW, 34f), FoeHp, new Color(0f, 0f, 0f, 0.4f), true, "FoeHp");
            Ui.Place((RectTransform)_hp1.transform, new Vector2(0f, 1f), new Vector2(160f + hpW * 0.5f, -86f), new Vector2(hpW, 34f));
            // sân tập: nút "Xong" trong thẻ bên phải; đấu thật: nút "Bỏ cuộc" nhỏ ngay dưới thẻ (bên phải là đồng hồ)
            Button quit = Ui.Button(training ? (Transform)top : _safe, training ? "Xong" : "Bỏ cuộc", UiStyle.Light,
                                    training ? new Vector2(196f, 84f) : new Vector2(200f, 70f), training ? UiIcon.Check : UiIcon.Close, training ? 32 : 27);
            _button = (RectTransform)quit.transform;
            if (training) Ui.Place(_button, new Vector2(1f, 0.5f), new Vector2(-118f, 0f), new Vector2(196f, 84f));
            else Ui.Place(_button, new Vector2(1f, 1f), new Vector2(-120f, -16f - 196f - 52f), new Vector2(200f, 70f));
            quit.onClick.AddListener(() => onButton?.Invoke());
            if (!training)
            {
                _rage1 = Ui.Bar(top, new Vector2(460f, 18f), RageColor, new Color(0f, 0f, 0f, 0.4f), false, "FoeRage");
                Ui.Place((RectTransform)_rage1.transform, new Vector2(0f, 1f), new Vector2(160f + 230f, -128f), new Vector2(460f, 18f));
                _rageText1 = Ui.Outlined(Ui.Label(top, "", 25, RageColor, TextAnchor.MiddleLeft, true), new Color(0f, 0f, 0f, 0.5f), 2f);
                Ui.Place(_rageText1.rectTransform, new Vector2(0f, 1f), new Vector2(160f + 460f + 120f, -128f), new Vector2(220f, 32f));
                _timerBox = Ui.Node(top, "Timer");
                Ui.Place(_timerBox, new Vector2(1f, 0.5f), new Vector2(-92f, 0f), new Vector2(140f, 140f));
                Image disc = Ui.Rounded(_timerBox, new Color(0.147f, 0.085f, 0.049f, 0.6f), 70f, "Disc");
                Ui.Stretch(disc.rectTransform);
                _timerRing = Ui.Img(_timerBox, UiSprites.Ring(12), UiTheme.Gold, "Ring");
                Ui.Stretch(_timerRing.rectTransform, 4f, 4f, 4f, 4f);
                _timerRing.type = Image.Type.Filled;
                _timerRing.fillMethod = Image.FillMethod.Radial360;
                _timerRing.fillOrigin = 2;   // bắt đầu ở đỉnh
                _timerRing.fillClockwise = false;
                _timer = Ui.Label(_timerBox, "", 54, UiTheme.OnWood, TextAnchor.MiddleCenter, true);
                Ui.Stretch(_timer.rectTransform);
            }
            _combo1 = Ui.Outlined(Ui.Label(_safe, "", 56, Prim.Hex("#FF8E7A"), TextAnchor.MiddleLeft, true), new Color(0.2f, 0f, 0f, 0.6f), 3f);
            Ui.Place(_combo1.rectTransform, new Vector2(0f, 1f), new Vector2(360f, training ? -220f : -270f), new Vector2(640f, 80f));

            // ---- dưới cùng: bé của bạn
            RectTransform bottom = BattleUi.Glass(_safe, "Bottom", Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, 16f), training ? 150f : 206f);
            _el0 = BattleUi.Element(bottom, out _elIcon0, new Vector2(0f, 0.5f), new Vector2(88f, 0f), BattleElement.None);
            Text mn = Ui.Outlined(Ui.Fit(Ui.Label(bottom, myName, 34, UiTheme.OnWood, TextAnchor.MiddleLeft, true), 20), new Color(0f, 0f, 0f, 0.45f), 2f);
            Ui.Place(mn.rectTransform, new Vector2(0f, 1f), new Vector2(160f + 300f, -36f), new Vector2(600f, 46f));
            _hp0 = Ui.Bar(bottom, new Vector2(840f, 36f), MyHp, new Color(0f, 0f, 0f, 0.4f), true, "MyHp");
            Ui.Place((RectTransform)_hp0.transform, new Vector2(0f, 1f), new Vector2(160f + 420f, -84f), new Vector2(840f, 36f));
            if (!training)
            {
                _rage0 = Ui.Bar(bottom, new Vector2(560f, 18f), RageColor, new Color(0f, 0f, 0f, 0.4f), false, "MyRage");
                Ui.Place((RectTransform)_rage0.transform, new Vector2(0f, 1f), new Vector2(160f + 280f, -126f), new Vector2(560f, 18f));
                _rageText0 = Ui.Outlined(Ui.Fit(Ui.Label(bottom, "", 25, RageColor, TextAnchor.MiddleLeft, true), 16), new Color(0f, 0f, 0f, 0.55f), 2f);
                Ui.Place(_rageText0.rectTransform, new Vector2(0f, 1f), new Vector2(160f + 560f + 150f, -126f), new Vector2(290f, 34f));
                _ready = Ui.Bar(bottom, new Vector2(560f, 10f), new Color(1f, 1f, 1f, 0.85f), new Color(0f, 0f, 0f, 0.35f), false, "Ready");
                Ui.Place((RectTransform)_ready.transform, new Vector2(0f, 1f), new Vector2(160f + 280f, -156f), new Vector2(560f, 10f));
                SetRage(0f, 0f);
            }
            _combo0 = Ui.Outlined(Ui.Label(_safe, "", 62, UiTheme.Gold, TextAnchor.MiddleRight, true), new Color(0.25f, 0.12f, 0f, 0.65f), 3f);
            Ui.Place(_combo0.rectTransform, new Vector2(1f, 0f), new Vector2(-360f, 410f), new Vector2(640f, 90f));

            // ---- giữa màn
            _big = Ui.Outlined(Ui.Fit(Ui.Label(_safe, "", 76, Prim.Hex("#FFE27A"), TextAnchor.MiddleCenter, true), 34), new Color(0.2f, 0.08f, 0f, 0.7f), 3.5f);
            Ui.Place(_big.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(1040f, 130f));
            _bannerBox = Ui.Node(_safe, "Banner");
            Ui.Place(_bannerBox, new Vector2(0.5f, 0.5f), new Vector2(0f, 480f), new Vector2(860f, 120f));
            Image bb = Ui.Rounded(_bannerBox, new Color(0.168f, 0.097f, 0.055f, 0.78f), 60f, "Back");
            Ui.Stretch(bb.rectTransform);
            _banner = Ui.Outlined(Ui.Fit(Ui.Label(_bannerBox, "", 64, UiTheme.Gold, TextAnchor.MiddleCenter, true), 30), new Color(0f, 0f, 0f, 0.5f), 2.5f);
            Ui.Stretch(_banner.rectTransform, 30f, 4f, 30f, 4f);
            _bannerBox.gameObject.SetActive(false);
            _hintBox = Ui.Node(_safe, "Hint");
            Ui.Place(_hintBox, new Vector2(0.5f, 0.5f), new Vector2(0f, training ? -430f : -380f), new Vector2(1000f, 130f));
            Image hb = Ui.Rounded(_hintBox, new Color(0.168f, 0.097f, 0.055f, 0.66f), 40f, "Back");
            Ui.Stretch(hb.rectTransform);
            _hint = Ui.Fit(Ui.Label(_hintBox, "", 34, UiTheme.OnWood, TextAnchor.MiddleCenter), 20);
            Ui.Stretch(_hint.rectTransform, 30f, 8f, 30f, 8f);
            _hintBox.gameObject.SetActive(false);

            if (training)
            {
                RectTransform lesson = Ui.Node(_safe, "Lesson");
                Ui.Place(lesson, new Vector2(0.5f, 0f), new Vector2(0f, 280f), new Vector2(1010f, 160f));
                Image lb = Ui.Rounded(lesson, new Color(0.168f, 0.097f, 0.055f, 0.62f), 40f, "Back");
                Ui.Stretch(lb.rectTransform);
                _lessonText = Ui.Fit(Ui.Label(lesson, "", 33, UiTheme.OnWood, TextAnchor.MiddleCenter, true), 20);
                Ui.Stretch(_lessonText.rectTransform, 30f, 56f, 30f, 8f);
                _dots = new Image[10];
                for (int i = 0; i < _dots.Length; i++)
                {
                    _dots[i] = Ui.Img(lesson, UiSprites.Dot(), new Color(1f, 1f, 1f, 0.25f), "Dot");
                    Ui.Place(_dots[i].rectTransform, new Vector2(0.5f, 0f), new Vector2(-252f + i * 56f, 34f), new Vector2(30f, 30f));
                }
                _ghostRoot = Ui.Node(_safe, "Ghost");
                Ui.Place(_ghostRoot, new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(440f, 440f));
            }

            // vòng gồng lực quanh ngón tay (theo pixel màn hình nên nằm ở canvas, không trong vùng an toàn)
            _chargeRoot = Ui.Node(full, "Charge");
            _chargeRoot.anchorMin = _chargeRoot.anchorMax = Vector2.zero;
            _chargeRoot.sizeDelta = new Vector2(250f, 250f);
            Image track = Ui.Img(_chargeRoot, UiSprites.Ring(14), new Color(1f, 1f, 1f, 0.22f), "Track");
            Ui.Stretch(track.rectTransform);
            _chargeFill = Ui.Img(_chargeRoot, UiSprites.Ring(14), UiTheme.Gold, "Fill");
            Ui.Stretch(_chargeFill.rectTransform);
            _chargeFill.type = Image.Type.Filled;
            _chargeFill.fillMethod = Image.FillMethod.Radial360;
            _chargeFill.fillOrigin = 2;
            _chargeFill.fillClockwise = true;
            _chargeGlow = Ui.Img(_chargeRoot, UiSprites.SoftGlow(), new Color(1f, 0.6f, 0.2f, 0f), "Glow");
            Ui.Stretch(_chargeGlow.rectTransform, -60f, -60f, -60f, -60f);
            _chargeRoot.gameObject.SetActive(false);
        }

        /// <summary>Hệ 2 bên (icon + màu huy hiệu). Hình nộm / sinh vật hoang không hệ = dấu chân.</summary>
        public void SetElements(BattleElement mine, BattleElement foe)
        {
            BattleUi.Paint(_el0, _elIcon0, mine);
            BattleUi.Paint(_el1, _elIcon1, foe);
        }

        /// <summary>Màn VS lúc vào trận: 2 thẻ trượt vào từ 2 bên (icon hệ, tên, dòng phụ), chữ VS vàng to ở giữa, tự ẩn sau ~2 giây.</summary>
        public void ShowVs(string mine, BattleElement myEl, string foe, BattleElement foeEl, string mySub, string foeSub)
        {
            if (_vs != null) Destroy(_vs);
            RectTransform root = Ui.Node(_safe, "Vs");
            Ui.Stretch(root);
            _vs = root.gameObject;
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            VsCard(root, foe, foeEl, foeSub, true);
            VsCard(root, mine, myEl, mySub, false);
            Text vs = Ui.Outlined(Ui.Label(root, "VS", 150, UiTheme.Gold, TextAnchor.MiddleCenter, true), new Color(0.3f, 0.12f, 0f, 0.8f), 5f);
            Ui.Place(vs.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(400f, 200f));
            vs.gameObject.AddComponent<UiPop>().From = 2.2f;
            _vsT = 2.3f;
        }

        private static void VsCard(RectTransform root, string name, BattleElement el, string sub, bool foe)
        {
            RectTransform card = Ui.Node(root, foe ? "FoeCard" : "MyCard");
            Ui.Place(card, new Vector2(0.5f, 0.5f), new Vector2(foe ? 90f : -90f, foe ? 330f : -90f), new Vector2(860f, 200f));
            Ui.ShadowFor(card, 50f, 0.3f, 10f);
            Image back = Ui.Rounded(card, UiTheme.Main(BattleUi.StyleOf(el)), 50f, "Back");
            Ui.Stretch(back.rectTransform);
            Image side = Ui.Rounded(card, UiTheme.Side(BattleUi.StyleOf(el)), 50f, "Edge");
            Ui.Stretch(side.rectTransform, 0f, -8f, 0f, 8f);
            side.transform.SetAsFirstSibling();
            Color tc = UiTheme.TextOn(BattleUi.StyleOf(el));   // thẻ vàng (Ánh Sáng): chữ tối cho dễ đọc
            Image ic = Ui.Icon(card, BattleUi.IconOf(el), tc, 120f);
            Ui.Place(ic.rectTransform, new Vector2(foe ? 1f : 0f, 0.5f), new Vector2(foe ? -100f : 100f, 0f), new Vector2(120f, 120f));
            Text n = Ui.Shadowed(Ui.Fit(Ui.Label(card, name, 60, tc, foe ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, true), 28),
                                 new Color(0f, 0f, 0f, tc.r > 0.9f ? 0.25f : 0f), -3f);
            Ui.Stretch(n.rectTransform, foe ? 40f : 200f, 64f, foe ? 200f : 40f, 18f);
            Text s = Ui.Fit(Ui.Label(card, sub ?? "", 30, new Color(tc.r, tc.g, tc.b, 0.9f), foe ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft), 18);
            Ui.Stretch(s.rectTransform, foe ? 40f : 200f, 22f, foe ? 200f : 40f, 126f);
            var slide = card.gameObject.AddComponent<UiSlide>();
            slide.From = new Vector2(foe ? 900f : -900f, 0f);
        }

        // ------------------------------------------------------------------ thẻ cách chơi (lần đầu)

        private GameObject _howTo;

        /// <summary>Đang mở thẻ "cách chơi" (màn tạm dừng).</summary>
        public bool HowToOpen => _howTo != null;

        public void ShowHowTo(string title, IList<BattleUi.HowToRow> rows)
        {
            if (_howTo != null) return;
            _howTo = BattleUi.HowTo(_canvas.transform, title, rows, () => _howTo = null);
        }

        /// <summary>Chạm này rơi vào nút (để không tính là thao tác đánh).</summary>
        public bool IsOverButton(Vector2 screen) =>
            (_button != null && RectTransformUtility.RectangleContainsScreenPoint(_button, screen, null)) ||
            (_autoButton != null && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_autoButton.transform, screen, null)) || _result != null ||
            _howTo != null;

        /// <summary>Nút "Bé tự đánh" (Phase 14.2, góc dưới phải trên vạch máu) + dòng chiến thuật của bé trên tên bé.</summary>
        public void ShowAuto(Action onToggle)
        {
            if (_autoButton != null) return;
            _autoButton = Ui.Button(_safe, "Bé tự đánh", UiStyle.Light, new Vector2(300f, 92f), UiIcon.Sparkle, 30);
            Ui.Place((RectTransform)_autoButton.transform, new Vector2(1f, 0f), new Vector2(-182f, 282f), new Vector2(300f, 92f));
            _autoButton.onClick.AddListener(() => onToggle?.Invoke());
            _tactic = Ui.Outlined(Ui.Fit(Ui.Label(_safe, "", 26, UiTheme.Gold, TextAnchor.MiddleLeft, true), 16), new Color(0f, 0f, 0f, 0.5f), 2f);
            Ui.Place(_tactic.rectTransform, new Vector2(0f, 0f), new Vector2(380f, 248f), new Vector2(680f, 40f));
            SetAuto(false, null);
        }

        /// <summary>Bé đang tự đánh không + đang theo chiến thuật nào (null = giữ dòng cũ).</summary>
        public void SetAuto(bool on, string tactic)
        {
            if (_autoButton == null) return;
            Ui.SetLabel(_autoButton, on ? "Bé đang tự đánh" : "Bé tự đánh");
            Ui.Restyle(_autoButton, on ? UiStyle.Sun : UiStyle.Light);
            if (tactic != null) _tactic.text = "Bé tính: " + tactic;
            _tactic.enabled = on;
        }

        /// <summary>Máu của bé (dưới) / đối thủ (trên), 0..1.</summary>
        public void SetHp(float mine01, float foe01)
        {
            _hp0.Set(mine01);
            _hp1.Set(foe01);
        }

        /// <summary>Còn bao nhiêu giây (đồng hồ tròn góc trên phải; dưới 10 giây thì đỏ + nảy).</summary>
        public void SetTime(float secondsLeft)
        {
            if (_timer == null) return;
            if (_timeLeft < 0f) _roundTime = Mathf.Max(1f, secondsLeft);
            _timerRing.fillAmount = Mathf.Clamp01(secondsLeft / _roundTime);
            int s = Mathf.Max(0, Mathf.CeilToInt(secondsLeft - 0.001f));
            if (Mathf.Approximately(_timeLeft, s)) return;
            _timeLeft = s;
            _timer.text = s.ToString();
            bool hurry = s <= 10;
            _timer.color = hurry ? Prim.Hex("#FF7A6B") : Color.white;
            _timerRing.color = hurry ? Prim.Hex("#FF6B6B") : UiTheme.Gold;
            if (hurry) _timerBox.localScale = Vector3.one * 1.18f;
        }

        /// <summary>Vạch Nộ 2 bên (0..1). Đầy thì vạch sáng nhấp nháy + chữ "NỘ ĐẦY".</summary>
        public void SetRage(float mine01, float foe01)
        {
            if (_rage0 == null) return;
            _rage0.Set(mine01);
            _rage1.Set(foe01);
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
            if (_ready == null) return;
            _ready.Set(ready01, true);
            _ready.SetColor(ready01 >= 0.999f ? new Color(1f, 1f, 1f, 0.9f) : new Color(1f, 1f, 1f, 0.35f));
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

        /// <summary>Băng chữ to cho đòn có tên (SAO BĂNG!, PHẢN CÔNG!...): viên thuốc tối nảy to rồi thu lại.</summary>
        public void Banner(string text, Color color, float seconds = 1.1f)
        {
            _banner.text = text;
            _banner.color = color;
            _bannerBox.gameObject.SetActive(true);
            _bannerBox.localScale = Vector3.one * 1.5f;
            _bannerT = seconds;
        }

        public void Hint(string text, float seconds = 1.6f)
        {
            _hint.text = text;
            _hintT = seconds;
            _hintBox.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        public void Big(string text, float seconds = 1.4f)
        {
            _big.text = text;
            _big.transform.localScale = Vector3.one * 1.3f;
            _bigT = seconds;
        }

        public void Dim(float seconds) => _dimT = Mathf.Max(_dimT, seconds);

        /// <summary>Vòng gồng lực quanh ngón tay (pixel màn hình): chạy dần theo k (0..1), full = gồng đủ lực (cam, nhịp, tỏa sáng).</summary>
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
                _dots[i].color = text != null && i < progress ? UiTheme.Gold : new Color(1f, 1f, 1f, 0.25f);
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
            Image dot = Ui.Img(_canvas.transform, UiSprites.Dot(), new Color(1f, 1f, 1f, 0.9f), "Trail");
            var rt = dot.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.sizeDelta = new Vector2(26f, 26f);
            float k = _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f;
            rt.anchoredPosition = screen * k;
            _trail.Add((rt, 0.45f));
        }

        /// <summary>Thẻ kết quả (dải màu theo thắng / thua / hòa): nút "Về vườn"; có `secondLabel` thì thêm nút thứ 2 (vd "Đánh lại").</summary>
        public void ShowResult(string title, string body, Action onClose, string secondLabel = null, Action onSecond = null)
        {
            if (_result != null) return;
            SetCharge(false, Vector2.zero, 0f, false);
            if (_vs != null) Destroy(_vs);
            var buttons = new List<KeyValuePair<string, Action>> { new KeyValuePair<string, Action>("Về vườn", onClose) };
            if (!string.IsNullOrEmpty(secondLabel)) buttons.Add(new KeyValuePair<string, Action>(secondLabel, onSecond));
            _result = BattleUi.ResultCard(_canvas.transform, title, body, buttons);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _dimT = Mathf.Max(0f, _dimT - dt);
            Color dc = _dim.color;
            dc.a = Mathf.MoveTowards(dc.a, _dimT > 0f ? 0.45f : 0f, dt * (_dimT > 0f ? 2.5f : 1.5f));
            _dim.color = dc;
            if (_hintT > 0f && (_hintT -= dt) <= 0f) _hintBox.gameObject.SetActive(false);
            if (_bigT > 0f && (_bigT -= dt) <= 0f) _big.text = "";
            if (_bannerT > 0f && (_bannerT -= dt) <= 0f) _bannerBox.gameObject.SetActive(false);
            if (_comboT0 > 0f && (_comboT0 -= dt) <= 0f) _combo0.text = "";
            if (_comboT1 > 0f && (_comboT1 -= dt) <= 0f) _combo1.text = "";
            _combo0.transform.localScale = Vector3.MoveTowards(_combo0.transform.localScale, Vector3.one, dt * 4f);
            _combo1.transform.localScale = Vector3.MoveTowards(_combo1.transform.localScale, Vector3.one, dt * 4f);
            _big.transform.localScale = Vector3.MoveTowards(_big.transform.localScale, Vector3.one, dt * 2.5f);
            _bannerBox.localScale = Vector3.MoveTowards(_bannerBox.localScale, Vector3.one, dt * 3.5f);
            if (_timerBox != null) _timerBox.localScale = Vector3.MoveTowards(_timerBox.localScale, Vector3.one, dt * 1.5f);
            if (_vs != null && (_vsT -= dt) <= 0f)
            {
                var g = _vs.GetComponent<CanvasGroup>();
                g.alpha = Mathf.MoveTowards(g.alpha, 0f, dt * 3f);
                if (g.alpha <= 0f)
                {
                    Destroy(_vs);
                    _vs = null;
                }
            }
            if (_rage0 != null)
            {
                float glow = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 9f);   // đầy Nộ: nhấp nháy
                UiBar[] bars = { _rage0, _rage1 };
                for (int i = 0; i < 2; i++)
                {
                    _rageFlash[i] = Mathf.Max(0f, _rageFlash[i] - dt);
                    bars[i].SetColor(_rageFlash[i] > 0f ? Prim.Hex("#FF3B30") : _rageFull[i] ? new Color(1f, 0.75f + 0.2f * glow, 0.3f, 1f) : RageColor);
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
                _chargeFill.fillAmount = _chargeK;
                _chargeFill.color = _chargeFull ? new Color(1f, 0.6f, 0.2f, pulse) : UiTheme.Gold;
                _chargeGlow.color = new Color(1f, 0.6f, 0.2f, _chargeFull ? 0.35f * pulse : 0f);
                _chargeRoot.localScale = Vector3.one * (_chargeFull ? 1.06f : 1f);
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
                int n = g.Kind == GhostKind.Hold ? 20 : 14;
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
                for (int i = 0; i <= GhostDots; i++)   // chấm đầu tiên to + xanh lá = chỗ bắt đầu vẽ
                    _ghostDots.Add((RectTransform)Box(_ghostRoot, new Vector2(0.5f, 0.5f), Local(PointOnPath(stroke, i / (float)GhostDots)),
                                                      i == 0 ? new Vector2(34f, 34f) : new Vector2(16f, 16f),
                                                      i == 0 ? new Color(0.45f, 1f, 0.55f, 0.95f) : c).transform);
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

        private static Image Box(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color c)
        {
            Image img = Ui.Img(parent, UiSprites.Dot(), c, "Dot");
            Ui.Place(img.rectTransform, anchor, pos, size);
            return img;
        }
    }

    /// <summary>Trượt vào chỗ từ `From` (lệch so với chỗ đứng) với đà chậm dần (thẻ VS).</summary>
    public sealed class UiSlide : MonoBehaviour
    {
        public Vector2 From;
        public float Duration = 0.42f;
        private Vector2 _home;
        private float _t;

        private void Start()
        {
            _home = ((RectTransform)transform).anchoredPosition;
            ((RectTransform)transform).anchoredPosition = _home + From;
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(_t / Duration), e = 1f - (1f - k) * (1f - k) * (1f - k);
            ((RectTransform)transform).anchoredPosition = _home + From * (1f - e);
            if (k >= 1f) enabled = false;
        }
    }
}
