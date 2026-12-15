using System;
using PawAI.Battle.View;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Walk.View
{
    /// <summary>
    /// Giao diện đi dạo: thật ít để nhìn cảnh. Viên tên tuyến trên cùng, nút Về nhà góc phải, dòng gợi ý mờ dần ở dưới,
    /// 2 nút chọn lối khi sắp tới ngã rẽ (chữ theo biển chỉ đường), màn mờ chuyển cảnh lúc ra / về. Không thẻ chặn màn hình.
    /// Chỉ hiển thị, không có luật.
    /// </summary>
    public sealed class WalkHud : MonoBehaviour
    {
        private Canvas _canvas;
        private RectTransform _safe, _forkRoot;
        private Text _title, _hint, _fadeText;
        private CanvasGroup _hintGroup, _forkGroup;
        private Image _fade;
        private Button _home;
        private readonly Button[] _fork = new Button[2];
        private readonly Action<int>[] _forkPick = new Action<int>[2];
        private float _hintT, _hintA, _forkA, _fadeA, _fadeTarget, _fadeSpeed = 2f;
        private bool _forkOn;

        /// <summary>Màn mờ đang phủ kín (đang chuyển cảnh).</summary>
        public bool Covered => _fadeA > 0.98f;

        /// <summary>Màn mờ đã tan hết.</summary>
        public bool Clear => _fadeA < 0.02f;

        public static WalkHud Create(Transform parent, string title, Action onHome)
        {
            var go = new GameObject("WalkUI");
            go.transform.SetParent(parent, false);
            var hud = go.AddComponent<WalkHud>();
            hud.Build(title, onHome);
            return hud;
        }

        private void Build(string title, Action onHome)
        {
            _safe = Ui.Canvas("WalkCanvas", 40, out _canvas, transform);

            // trên cùng: tên tuyến (viên kính nhỏ, không che trời)
            Image pill = BattleUi.Pill(_safe, new Vector2(0.5f, 1f), new Vector2(-90f, -70f), new Vector2(640f, 84f), "Title");
            Image leaf = Ui.Icon(pill.rectTransform, UiIcon.Leaf, Prim.Hex("#9BE07A"), 40f);
            Ui.Place(leaf.rectTransform, new Vector2(0f, 0.5f), new Vector2(46f, 0f), new Vector2(40f, 40f));
            _title = Ui.Fit(BattleUi.Outlined(pill.rectTransform, title, 32, Color.white, TextAnchor.MiddleLeft, 2f), 18);
            Ui.Stretch(_title.rectTransform, 84f, 4f, 24f, 4f);

            _home = Ui.Button(_safe, "Về nhà", UiStyle.Light, new Vector2(220f, 84f), UiIcon.Home, 28);
            Ui.Place((RectTransform)_home.transform, new Vector2(1f, 1f), new Vector2(-130f, -70f), new Vector2(220f, 84f));
            _home.onClick.AddListener(() => onHome?.Invoke());

            // gợi ý: viên thuốc mờ phía dưới, tự tan
            Image hintBox = BattleUi.Pill(_safe, new Vector2(0.5f, 0f), new Vector2(0f, 250f), new Vector2(980f, 120f), "Hint");
            _hintGroup = hintBox.gameObject.AddComponent<CanvasGroup>();
            _hintGroup.blocksRaycasts = false;
            _hintGroup.alpha = 0f;
            _hint = Ui.Fit(Ui.Label(hintBox.rectTransform, "", 32, Color.white), 20);
            Ui.Stretch(_hint.rectTransform, 30f, 8f, 30f, 8f);

            // ngã rẽ: 2 nút trái / phải
            _forkRoot = Ui.Node(_safe, "Fork");
            Ui.Place(_forkRoot, new Vector2(0.5f, 0f), new Vector2(0f, 470f), new Vector2(1000f, 140f));
            _forkGroup = _forkRoot.gameObject.AddComponent<CanvasGroup>();
            _forkGroup.alpha = 0f;
            for (int i = 0; i < 2; i++)
            {
                int side = i;
                Button b = Ui.Button(_forkRoot, "", i == 0 ? UiStyle.Sky : UiStyle.Mint, new Vector2(460f, 124f), i == 0 ? UiIcon.Back : UiIcon.Next, 30,
                                     -1f, i == 0 ? "Left" : "Right");
                Ui.Place((RectTransform)b.transform, new Vector2(i == 0 ? 0f : 1f, 0.5f), new Vector2(i == 0 ? 240f : -240f, 0f), new Vector2(460f, 124f));
                b.onClick.AddListener(() => _forkPick[side]?.Invoke(side));
                _fork[i] = b;
            }
            _forkRoot.gameObject.SetActive(false);

            // màn mờ chuyển cảnh (kem ấm, không đen) + 1 dòng chờ
            _fade = Ui.Img(_canvas.transform, null, UiTheme.Paper, "Fade");
            Ui.Stretch(_fade.rectTransform);
            _fade.raycastTarget = true;
            _fadeText = Ui.Label(_fade.rectTransform, "", 40, UiTheme.InkSoft, TextAnchor.MiddleCenter, true);
            Ui.Place(_fadeText.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 120f));
            SetFade(0f, 0f, null);
        }

        public void SetTitle(string text) => _title.text = text;

        /// <summary>Hiện 1 dòng gợi ý (tự mờ đi sau `seconds`).</summary>
        public void Hint(string text, float seconds = 4f)
        {
            if (string.IsNullOrEmpty(text)) return;
            _hint.text = text;
            _hintT = seconds;
        }

        /// <summary>Hiện / ẩn 2 nút chọn lối. Nhãn trái / phải theo hướng lối so với camera; `pick(side)` khi bấm.</summary>
        public void Fork(bool on, string left = null, string right = null, Action<int> pick = null)
        {
            if (on)
            {
                Ui.SetLabel(_fork[0], left ?? "");
                Ui.SetLabel(_fork[1], right ?? "");
                _forkPick[0] = pick;
                _forkPick[1] = pick;
                _forkRoot.gameObject.SetActive(true);
            }
            _forkOn = on;
            _forkGroup.interactable = on;
            _forkGroup.blocksRaycasts = on;
        }

        public void HomeEnabled(bool on) => _home.interactable = on;

        /// <summary>Màn mờ: tới `alpha` trong `seconds` (0 = ngay), chữ chờ ở giữa (null = không chữ).</summary>
        public void SetFade(float alpha, float seconds, string text)
        {
            _fadeTarget = Mathf.Clamp01(alpha);
            _fadeSpeed = seconds > 0f ? 1f / seconds : 1000f;
            if (seconds <= 0f) _fadeA = _fadeTarget;
            if (text != null) _fadeText.text = text;
            Apply();
        }

        public void FadeText(string text) => _fadeText.text = text ?? "";

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_hintT > 0f) _hintT -= dt;
            _hintA = Mathf.MoveTowards(_hintA, _hintT > 0f ? 1f : 0f, dt * 2.2f);
            _hintGroup.alpha = _hintA;
            _forkA = Mathf.MoveTowards(_forkA, _forkOn ? 1f : 0f, dt * 3f);
            _forkGroup.alpha = _forkA;
            if (!_forkOn && _forkA <= 0f && _forkRoot.gameObject.activeSelf) _forkRoot.gameObject.SetActive(false);
            _fadeA = Mathf.MoveTowards(_fadeA, _fadeTarget, dt * _fadeSpeed);
            Apply();
        }

        private void Apply()
        {
            float a = Mathf.SmoothStep(0f, 1f, _fadeA);
            Color c = _fade.color;
            c.a = a;
            _fade.color = c;
            Color t = _fadeText.color;
            t.a = a;
            _fadeText.color = t;
            bool on = _fadeA > 0.001f;
            if (_fade.gameObject.activeSelf != on) _fade.gameObject.SetActive(on);
        }
    }

    /// <summary>Màn kem phủ kín rồi tan dần (sau khi về vườn), xong tự huỷ.</summary>
    public sealed class WalkFadeOut : MonoBehaviour
    {
        private Image _img;
        private float _t, _len;

        public static void Begin(float seconds)
        {
            var go = new GameObject("WalkFadeOut");
            var f = go.AddComponent<WalkFadeOut>();
            Ui.Canvas("WalkFadeCanvas", 90, out Canvas canvas, go.transform);
            f._img = Ui.Img(canvas.transform, null, UiTheme.Paper, "Fade");
            Ui.Stretch(f._img.rectTransform);
            f._img.raycastTarget = false;
            f._len = Mathf.Max(0.05f, seconds);
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            float a = 1f - Mathf.SmoothStep(0f, 1f, _t / _len);
            Color c = _img.color;
            c.a = a;
            _img.color = c;
            if (_t >= _len) Destroy(gameObject);
        }
    }
}
