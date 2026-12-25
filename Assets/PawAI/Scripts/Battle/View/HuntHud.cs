using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Giao diện màn Săn quái (màn DỌC; từ G75 chỉ còn cách chơi vẽ): thẻ kính trên cùng (huy hiệu hệ của bé, tên, máu có vệt hụt, đợt quái),
    /// nút Bỏ cuộc + Tự đánh, dòng mục tiêu màn (hái quả x/N, máu tổ chim...), thanh máu + thế đứng của trùm / đầu đàn, số chuỗi đòn,
    /// chữ lớn / gợi ý giữa màn, thẻ kết quả tới 3 nút. Đáy màn (thẻ hình, Bão nét, mực) ở HuntHudPath + HuntHudSeals. Chỉ hiển thị, không có luật.
    /// </summary>
    public sealed partial class HuntHud : MonoBehaviour
    {
        private static readonly Color RageColor = Prim.Hex("#FF9F43");
        private static readonly Color MyHp = Prim.Hex("#5BE08F");
        private static readonly Color BossHp = Prim.Hex("#FF6B6B");
        private static readonly Color PoiseColor = Prim.Hex("#FFD36B");
        private static readonly Color WardColor = Prim.Hex("#8FD3FF");

        private Canvas _canvas;
        private RectTransform _safe, _quit, _bossRoot;
        private UiBar _hp, _boss, _poise, _goalBar;
        private Text _wave, _bossName, _hint, _big, _combo, _goal;
        private Image _goalBox;
        private RectTransform _comboRoot;
        private float _comboPop, _comboFade, _poiseFlash;
        private Image _hintBox, _el, _elIcon;
        private GameObject _result;
        private float _hintT, _bigT;

        // Phase 27 mốc 3: nút Tự đánh (bé đánh theo cách bạn dạy). Chưa dạy đủ thì xám + khóa + tiến độ x/N.
        private Button _auto;
        private RectTransform _autoRoot;
        private UiBar _autoBar;
        private int _autoState = -1, _autoTaught = -1;

        public bool ResultShown => _result != null;

        private CanvasGroup _group;

        /// <summary>Mờ cả HUD khi quay cận mặt (G72); 1 = hiện đủ. Đang mờ thì các nút không nhận chạm.</summary>
        public void Fade(float alpha)
        {
            if (_group == null) _group = _canvas.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = alpha;
            _group.blocksRaycasts = _group.interactable = alpha > 0.6f;
        }

        // bong bóng "Mẹo" hướng dẫn lần đầu (HuntTutorial): không chặn chạm, trận vẫn chạy
        private RectTransform _tipRoot;
        private Text _tip;
        private float _tipPop;

        /// <summary>line = màu nét vẽ của bé; onAuto: bấm nút Tự đánh.</summary>
        public static HuntHud Create(Transform parent, string petName, Color line, Action onQuit, Action onAuto)
        {
            var go = new GameObject("HuntUI");
            go.transform.SetParent(parent, false);
            var hud = go.AddComponent<HuntHud>();
            hud.Build(petName, onQuit);
            hud.BuildPath(line);
            hud.BuildAuto(onAuto);
            return hud;
        }

        /// <summary>Nút Tự đánh ngay dưới nút Bỏ cuộc (đáy màn chừa cho thẻ hình + mực), thanh tiến độ dạy bé ở mép dưới nút.</summary>
        private void BuildAuto(Action onAuto)
        {
            _auto = Ui.Button(_safe, "Tự đánh", UiStyle.Stone, new Vector2(216f, 70f), UiIcon.Lock, 25, -1f, "Auto");
            _autoRoot = (RectTransform)_auto.transform;
            Ui.Place(_autoRoot, new Vector2(1f, 1f), new Vector2(-128f, -16f - 150f - 52f - 86f), new Vector2(216f, 70f));
            _auto.onClick.AddListener(() => onAuto?.Invoke());
            _autoBar = Ui.Bar(_autoRoot, new Vector2(180f, 10f), UiTheme.Gold, new Color(0f, 0f, 0f, 0.35f), false, "Taught");
            Ui.Place((RectTransform)_autoBar.transform, new Vector2(0.5f, 0f), new Vector2(0f, -10f), new Vector2(180f, 10f));
        }

        /// <summary>
        /// Trạng thái nút Tự đánh: chưa dạy đủ = xám + ổ khóa + "taught/need" + thanh tiến độ; đủ = nút xanh "Tự đánh";
        /// đang tự đánh = nút vàng "Bé tự đánh".
        /// </summary>
        public void SetAuto(bool canAuto, bool on, int taught, int need)
        {
            if (_auto == null) return;
            int state = !canAuto ? 0 : on ? 2 : 1;
            if (state == _autoState && taught == _autoTaught) return;
            _autoState = state;
            _autoTaught = taught;
            UiButtonLook look = _auto.GetComponent<UiButtonLook>();
            Ui.Restyle(_auto, state == 0 ? UiStyle.Stone : state == 1 ? UiStyle.Mint : UiStyle.Gold);
            if (look != null && look.Icon != null) look.Icon.sprite = UiIcons.Get(state == 0 ? UiIcon.Lock : state == 1 ? UiIcon.Play : UiIcon.Pause);
            Ui.SetLabel(_auto, state == 0 ? "Tự đánh " + Mathf.Min(taught, need) + "/" + need : state == 1 ? "Tự đánh" : "Bé tự đánh");
            _autoBar.gameObject.SetActive(state == 0);
            _autoBar.Set(need > 0 ? Mathf.Clamp01(taught / (float)need) : 1f);
        }

        private void Build(string petName, Action onQuit)
        {
            _safe = Ui.Canvas("HuntCanvas", 40, out _canvas, transform);

            // ---- trên cùng: bé + máu + đợt quái
            RectTransform top = BattleUi.Glass(_safe, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -16f), 150f);
            _el = BattleUi.Element(top, out _elIcon, new Vector2(0f, 0.5f), new Vector2(88f, 0f), BattleElement.None);
            Text name = BattleUi.Outlined(top, petName, 34, Color.white, TextAnchor.MiddleLeft, 2f);
            Ui.Fit(name, 20);
            Ui.Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(160f + 290f, -40f), new Vector2(580f, 46f));
            _hp = Ui.Bar(top, new Vector2(580f, 36f), MyHp, new Color(0f, 0f, 0f, 0.4f), true, "Hp");
            Ui.Place((RectTransform)_hp.transform, new Vector2(0f, 1f), new Vector2(160f + 290f, -92f), new Vector2(580f, 36f));
            Image wave = Ui.Rounded(top, new Color(1f, 1f, 1f, 0.14f), 34f, "Wave");
            Ui.Place(wave.rectTransform, new Vector2(1f, 0.5f), new Vector2(-150f, 0f), new Vector2(260f, 76f));
            Image wi = Ui.Icon(wave.rectTransform, UiIcon.Sword, UiTheme.Gold, 40f);
            Ui.Place(wi.rectTransform, new Vector2(0f, 0.5f), new Vector2(38f, 0f), new Vector2(40f, 40f));
            _wave = BattleUi.Outlined(wave.rectTransform, "", 30, Color.white, TextAnchor.MiddleCenter, 2f);
            Ui.Fit(_wave, 18);
            Ui.Stretch(_wave.rectTransform, 64f, 4f, 14f, 4f);

            Button quit = Ui.Button(_safe, "Bỏ cuộc", UiStyle.Light, new Vector2(200f, 70f), UiIcon.Close, 27);
            _quit = (RectTransform)quit.transform;
            Ui.Place(_quit, new Vector2(1f, 1f), new Vector2(-120f, -16f - 150f - 52f), new Vector2(200f, 70f));
            quit.onClick.AddListener(() => onQuit?.Invoke());

            // ---- mục tiêu màn (dưới thẻ trên cùng, bên trái nút Bỏ cuộc)
            _goalBox = BattleUi.Pill(_safe, new Vector2(0f, 1f), new Vector2(330f, -16f - 150f - 52f), new Vector2(620f, 70f), "Goal");
            _goal = Ui.Fit(BattleUi.Outlined(_goalBox.rectTransform, "", 28, Color.white, TextAnchor.MiddleLeft, 2f), 18);
            Ui.Stretch(_goal.rectTransform, 26f, 4f, 26f, 4f);
            _goalBar = Ui.Bar(_goalBox.rectTransform, new Vector2(220f, 22f), WardColor, new Color(0f, 0f, 0f, 0.4f), true, "GoalBar");
            Ui.Place((RectTransform)_goalBar.transform, new Vector2(1f, 0.5f), new Vector2(-136f, 0f), new Vector2(220f, 22f));
            _goalBar.gameObject.SetActive(false);
            _goalBox.gameObject.SetActive(false);

            // ---- chuỗi đòn (giữa phải, ngang tầm mắt)
            _comboRoot = Ui.Node(_safe, "Combo");
            Ui.Place(_comboRoot, new Vector2(1f, 0.5f), new Vector2(-150f, 220f), new Vector2(260f, 140f));
            _combo = Ui.Fit(BattleUi.Outlined(_comboRoot, "", 64, Prim.Hex("#FFE27A"), TextAnchor.MiddleCenter, 3f), 28);
            Ui.Stretch(_combo.rectTransform);

            // ---- thanh máu trùm (dưới thẻ trên cùng)
            _bossRoot = Ui.Node(_safe, "Boss");
            Ui.Place(_bossRoot, new Vector2(0.5f, 1f), new Vector2(-130f, -320f), new Vector2(760f, 110f));   // chừa bên phải cho nút Tự đánh
            Image bb = Ui.Rounded(_bossRoot, BattleUi.PillColor, 40f, "Back");
            Ui.Stretch(bb.rectTransform);
            _bossName = BattleUi.Outlined(_bossRoot, "", 32, Prim.Hex("#FFB4A8"), TextAnchor.MiddleCenter, 2f);
            Ui.Fit(_bossName, 20);
            Ui.Stretch(_bossName.rectTransform, 30f, 52f, 30f, 6f);
            _boss = Ui.Bar(_bossRoot, new Vector2(700f, 30f), BossHp, new Color(0f, 0f, 0f, 0.45f), true, "BossHp");
            Ui.Place((RectTransform)_boss.transform, new Vector2(0.5f, 0f), new Vector2(0f, 38f), new Vector2(700f, 30f));
            _poise = Ui.Bar(_bossRoot, new Vector2(700f, 12f), PoiseColor, new Color(0f, 0f, 0f, 0.4f), false, "Poise");   // thế đứng: đầy = phá thế
            Ui.Place((RectTransform)_poise.transform, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(700f, 12f));
            _bossRoot.gameObject.SetActive(false);

            // ---- giữa màn
            _big = BattleUi.Outlined(_safe, "", 74, Prim.Hex("#FFE27A"), TextAnchor.MiddleCenter, 3.5f);
            Ui.Fit(_big, 32);
            Ui.Place(_big.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 360f), new Vector2(1040f, 130f));
            _hintBox = BattleUi.Pill(_safe, new Vector2(0.5f, 0f), new Vector2(0f, 352f), new Vector2(980f, 92f), "Hint");
            _hint = Ui.Fit(Ui.Label(_hintBox.rectTransform, "", 34, Color.white), 20);
            Ui.Stretch(_hint.rectTransform, 30f, 8f, 30f, 8f);
            _hintBox.gameObject.SetActive(false);
            BuildTip();
        }

        /// <summary>Chuỗi đòn hiện tại (dưới 3 thì ẩn); pop = vừa tăng.</summary>
        public void SetCombo(int combo)
        {
            string want = combo >= 3 ? "x" + combo : "";
            if (want == _combo.text) return;
            if (combo >= 3)
            {
                _comboPop = combo % 10 == 0 ? 0.5f : 0.18f;
                _comboFade = 1f;
                _combo.color = combo >= 20 ? Prim.Hex("#FF8A5B") : combo >= 10 ? Prim.Hex("#FFC14D") : Prim.Hex("#FFE27A");
                _combo.text = want;
            }
            else if (!string.IsNullOrEmpty(_combo.text)) _comboFade = Mathf.Min(_comboFade, 0.99f);   // hết chuỗi: mờ dần
        }

        /// <summary>Dòng mục tiêu màn; bar01 &lt; 0 = không có thanh (thanh = máu tổ chim ở màn giữ tổ).</summary>
        public void SetGoal(string text, float bar01 = -1f)
        {
            bool on = !string.IsNullOrEmpty(text);
            if (_goalBox.gameObject.activeSelf != on) _goalBox.gameObject.SetActive(on);
            if (!on) return;
            _goal.text = text;
            bool bar = bar01 >= 0f;
            if (_goalBar.gameObject.activeSelf != bar) _goalBar.gameObject.SetActive(bar);
            if (bar)
            {
                _goalBar.Set(bar01);
                _goal.rectTransform.offsetMax = new Vector2(-260f, _goal.rectTransform.offsetMax.y);
            }
        }

        /// <summary>Hệ của bé: huy hiệu trên cùng.</summary>
        public void SetElement(BattleElement e) => BattleUi.Paint(_el, _elIcon, e);

        /// <summary>Bong bóng vàng "Mẹo" có đuôi chỉ xuống, phía trên dòng nhắc: chỉ là chữ, không bắt chạm (raycast tắt).</summary>
        private void BuildTip()
        {
            _tipRoot = Ui.Node(_safe, "Tip");
            Ui.Place(_tipRoot, new Vector2(0.5f, 0f), new Vector2(0f, 480f), new Vector2(940f, 132f));
            Ui.ShadowFor(_tipRoot, 44f, 0.25f, 10f);
            Image back = Ui.Rounded(_tipRoot, UiTheme.Paper, 44f, "Back");
            Ui.Stretch(back.rectTransform);
            Image tail = Ui.Img(_tipRoot, null, UiTheme.Paper, "Tail");   // đuôi bong bóng: ô vuông xoay 45°
            Ui.Place(tail.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(36f, 36f));
            tail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            tail.transform.SetAsFirstSibling();
            Text tag = Ui.Label(_tipRoot, "Mẹo", 26, UiTheme.Accent, TextAnchor.UpperLeft, true);
            Ui.Stretch(tag.rectTransform, 34f, 94f, 34f, 6f);
            _tip = Ui.Fit(Ui.Label(_tipRoot, "", 34, UiTheme.Ink), 20);
            Ui.Stretch(_tip.rectTransform, 34f, 14f, 34f, 34f);
            _tipRoot.gameObject.SetActive(false);
        }

        /// <summary>Hiện / đổi câu trong bong bóng Mẹo (null hoặc rỗng = ẩn). Bật lên nhẹ khi đổi câu.</summary>
        public void Tip(string text)
        {
            bool on = !string.IsNullOrEmpty(text);
            _tipRoot.gameObject.SetActive(on);
            if (!on) return;
            _tip.text = text;
            _tipPop = 1f;
        }

        /// <summary>Chạm này rơi vào nút (để không tính là vẽ).</summary>
        public bool IsOverButton(Vector2 screen)
        {
            if (_result != null) return true;
            if (_quit != null && RectTransformUtility.RectangleContainsScreenPoint(_quit, screen, null)) return true;
            if (_autoRoot != null && RectTransformUtility.RectangleContainsScreenPoint(_autoRoot, screen, null)) return true;
            return IsOverStorm(screen);
        }

        public void SetHp(float hp01) => _hp.Set(hp01);

        public void SetWave(int wave, int count, bool boss) =>
            _wave.text = wave < 0 ? "Chuẩn bị..." : "Đợt " + (wave + 1) + "/" + count + (boss && wave == count - 1 ? " · TRÙM" : "");

        public void SetBoss(string name, float hp01, float poise01, bool staggered)
        {
            if (_poise != null)
            {
                _poise.Set(staggered ? 1f : Mathf.Clamp01(poise01));
                if (staggered) _poiseFlash = 0.3f;
            }
            bool on = !string.IsNullOrEmpty(name);
            if (_bossRoot.gameObject.activeSelf != on)
            {
                _bossRoot.gameObject.SetActive(on);
                if (on) _boss.Set(hp01, true);
            }
            if (!on) return;
            _bossName.text = name;
            _boss.Set(hp01);
        }

        public void Hint(string text, float seconds = 1.8f)
        {
            _hint.text = text;
            _hintT = seconds;
            _hintBox.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        public void Big(string text, float seconds = 1.4f)
        {
            _big.text = text;
            _bigT = seconds;
            _big.transform.localScale = Vector3.one * 1.25f;
        }

        /// <summary>Số đếm ngược đầu trận (3, 2, 1): chữ lớn giữa màn, nảy to rồi co lại.</summary>
        public void Count(int n, float seconds)
        {
            Big(n.ToString(), seconds);
            _big.transform.localScale = Vector3.one * 2.2f;
        }

        public void ShowResult(string title, string body, IList<KeyValuePair<string, Action>> buttons)
        {
            if (_result != null) return;
            _result = BattleUi.ResultCard(_canvas.transform, title, body, buttons);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            TickPath(dt);
            if (_hintT > 0f && (_hintT -= dt) <= 0f) _hintBox.gameObject.SetActive(false);
            if (_tipPop > 0f)
            {
                _tipPop = Mathf.Max(0f, _tipPop - dt * 4f);
                _tipRoot.localScale = Vector3.one * (1f + 0.12f * _tipPop * _tipPop);
            }
            if (_comboPop > 0f) _comboPop = Mathf.Max(0f, _comboPop - dt);
            _comboRoot.localScale = Vector3.one * (1f + _comboPop * 1.6f);
            if (_comboFade < 1f)
            {
                _comboFade -= dt * 2.5f;
                if (_comboFade <= 0f)
                {
                    _comboFade = 1f;
                    _combo.text = "";
                }
            }
            Color cc = _combo.color;
            _combo.color = new Color(cc.r, cc.g, cc.b, _comboFade < 1f ? Mathf.Max(0f, _comboFade) : 1f);
            if (_poiseFlash > 0f) _poiseFlash -= dt;
            if (_bigT > 0f && (_bigT -= dt) <= 0f) _big.text = "";
            _big.transform.localScale = Vector3.MoveTowards(_big.transform.localScale, Vector3.one, dt * (_big.transform.localScale.x > 1.3f ? 5f : 2f));
        }
    }
}
