using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Bong bóng lời thoại của trùm (<see cref="VillainTalk"/>): kính tối, đuôi chỉ xuống đầu trùm và đi theo nó, bật ra rồi tự tan.
    /// Không nhận chạm, không dừng trận.
    /// </summary>
    public sealed class DuelBubble
    {
        private const float OneLine = 400f, MaxText = 560f, Line = 42f, PadX = 30f, PadY = 20f, Tail = 26f, PopIn = 0.24f, FadeOut = 0.28f;

        private readonly RectTransform _root, _tail, _tailRim;
        private readonly CanvasGroup _group;
        private readonly Text _text;
        private Vector2 _size;
        private float _t = -1f, _wait, _life;

        public DuelBubble(Transform canvas, Color rim)
        {
            _root = Ui.Node(canvas, "Speech");
            _root.anchorMin = _root.anchorMax = Vector2.zero;
            _root.pivot = new Vector2(0.5f, 0f);
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            var dark = new Color(UiTheme.Paper.r * 0.8f, UiTheme.Paper.g * 0.8f, UiTheme.Paper.b * 0.85f, 1f);
            _tailRim = Diamond(rim, Tail + 7f);
            Ui.Stretch(Ui.Rounded(_root, rim, 28f, "Rim").rectTransform);
            _tail = Diamond(dark, Tail);
            Ui.Stretch(Ui.Rounded(_root, dark, 25f, "Back").rectTransform, 3f, 3f, 3f, 3f);
            _text = Ui.Label(_root, "", 33, Color.white, TextAnchor.MiddleCenter, true);
            Ui.Stretch(_text.rectTransform, PadX - 10f, PadY - 12f, PadX - 10f, PadY - 12f);
            foreach (Graphic g in _root.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            _root.gameObject.SetActive(false);
        }

        private RectTransform Diamond(Color c, float size)
        {
            Image i = Ui.Rounded(_root, c, 5f, "Tail");
            RectTransform r = i.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(size, size);
            r.localRotation = Quaternion.Euler(0f, 0f, 45f);
            return r;
        }

        /// <summary>Nói 1 câu trong `seconds` giây, chờ `wait` giây rồi mới hiện. \n trong câu = chỗ ngắt, chỉ dùng khi câu không vừa 1 dòng. Câu mới thay câu cũ; null = thôi.</summary>
        public void Say(string text, float seconds, float wait = 0f)
        {
            _root.gameObject.SetActive(false);
            _t = -1f;
            if (string.IsNullOrEmpty(text)) return;
            _text.text = text.Replace('\n', ' ');
            float w = _text.preferredWidth;
            int lines = w > OneLine ? 2 : 1;
            if (lines == 2)
            {
                _text.text = text;
                w = Mathf.Min(_text.preferredWidth, MaxText);
            }
            _size = new Vector2(w + PadX * 2f, lines * Line + PadY * 2f);
            _root.sizeDelta = _size;
            _life = seconds;
            _wait = wait;
            _t = 0f;
        }

        /// <summary>
        /// Mỗi khung hình, sau khi đã đặt máy quay. head = đỉnh đầu trùm trên canvas (gốc ở góc trái dưới), visible = đầu còn nằm trước máy quay;
        /// wide = bề ngang canvas, top = không được cao hơn mức này; big = chỗ chữ lớn giữa màn (nửa ngang 0 = không có): chưa nói mà vướng thì chờ chữ lớn tan,
        /// đang nói mà vướng thì nhường. Trả chỗ bong bóng đang chiếm (tâm, nửa ngang, nửa cao); nửa ngang 0 = không hiện.
        /// </summary>
        public Vector4 Tick(float dt, Vector2 head, bool visible, float wide, float top, Vector4 big)
        {
            if (_t < 0f) return Vector4.zero;
            if (_wait > 0f)
            {
                _wait -= dt;
                return Vector4.zero;
            }
            float half = _size.x * 0.5f, want = head.y + Tail * 0.7f + 3f * Mathf.Sin(_t * 3f), y = Mathf.Min(want, top - _size.y);
            float side = Mathf.Clamp01((want - y) / 60f) * (half + 60f) * (head.x > wide * 0.5f ? -1f : 1f);   // hết chỗ phía trên: né sang bên rộng hơn, khỏi che mặt trùm
            float x = Mathf.Clamp(head.x + side, half + 14f, Mathf.Max(half + 14f, wide - half - 14f));
            if (big.z > 0f && Mathf.Abs(x - big.x) < half + big.z && Mathf.Abs(y + _size.y * 0.5f - big.y) < _size.y * 0.5f + big.w)
            {
                if (_t <= 0f) return Vector4.zero;
                _life = Mathf.Min(_life, _t + FadeOut);
            }
            _t += dt;
            if (_t >= _life) _t = -1f;
            bool on = _t >= 0f && visible;
            if (_root.gameObject.activeSelf != on) _root.gameObject.SetActive(on);
            if (!on) return Vector4.zero;
            float tip = Mathf.Clamp(head.x - x, -half + 44f, half - 44f), k = Mathf.Clamp01(_t / PopIn);
            _root.anchoredPosition = new Vector2(x, y);
            _tail.anchoredPosition = _tailRim.anchoredPosition = new Vector2(tip, 5f);
            _root.localScale = Vector3.one * Mathf.LerpUnclamped(0.4f, 1f, UiPop.EaseOutBack(k));
            _group.alpha = Mathf.Min(Mathf.Clamp01(k * 2.5f), Mathf.Clamp01((_life - _t) / FadeOut));
            return new Vector4(x, y + _size.y * 0.5f, half, _size.y * 0.5f);
        }
    }
}
