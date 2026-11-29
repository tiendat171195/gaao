using System;
using System.Collections.Generic;
using PawFit.Core.Audio;
using PawFit.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawFit.Battle.View
{
    /// <summary>
    /// Giao diện màn Đi dạo (màn DỌC, Phase 12.4): tên nơi + thanh thời gian (trên), dòng đồ đã nhặt, nút "Về nhà",
    /// cần điều khiển hiện ở chỗ ngón tay chạm, chữ lớn / gợi ý giữa màn, thẻ kết quả khi về nhà. Không có máu, không có nút chiêu.
    /// Chỉ hiển thị, luật ở WalkSimulation / WalkService.
    /// </summary>
    public sealed class WalkHud : MonoBehaviour
    {
        private static readonly Color Back = new Color(0f, 0f, 0f, 0.28f);

        private Canvas _canvas;
        private Font _font;
        private RectTransform _timeFill, _home, _stickBase, _stickKnob;
        private Text _loot, _hint, _big;
        private GameObject _result;
        private float _hintT, _bigT;

        public bool ResultShown => _result != null;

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

            _stickBase = (RectTransform)Label(root, "◯", 260, Vector2.zero, Vector2.zero, new Vector2(300f, 300f), TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.35f)).transform;
            _stickKnob = (RectTransform)Label(root, "●", 130, Vector2.zero, Vector2.zero, new Vector2(160f, 160f), TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.6f)).transform;
            _stickBase.gameObject.SetActive(false);
            _stickKnob.gameObject.SetActive(false);

            Text t = Label(root, title, 36, new Vector2(0f, 1f), new Vector2(40f, -46f), new Vector2(640f, 50f), TextAnchor.UpperLeft, Color.white);
            t.fontStyle = FontStyle.Bold;
            _timeFill = Bar(root, new Vector2(0f, 1f), new Vector2(40f, -82f), new Vector2(600f, 22f), new Color(1f, 0.85f, 0.45f, 0.9f));
            _loot = Label(root, "", 34, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1000f, 50f), TextAnchor.MiddleCenter, Color.white);
            _home = Button(root, "Về nhà", new Vector2(1f, 1f), new Vector2(-130f, -64f), new Vector2(210f, 80f), onHome);
            _hint = Label(root, "", 34, new Vector2(0.5f, 0f), new Vector2(0f, 320f), new Vector2(1000f, 100f), TextAnchor.MiddleCenter, Color.white);
            _big = Label(root, "", 64, new Vector2(0.5f, 0.5f), new Vector2(0f, 380f), new Vector2(1040f, 120f), TextAnchor.MiddleCenter, new Color(1f, 0.95f, 0.6f));
            _big.fontStyle = FontStyle.Bold;
        }

        /// <summary>Chạm này rơi vào nút (để không tính là kéo cần điều khiển).</summary>
        public bool IsOverButton(Vector2 screen) =>
            _result != null || (_home != null && RectTransformUtility.RectangleContainsScreenPoint(_home, screen, null));

        /// <summary>Phần thời gian còn lại (0..1).</summary>
        public void SetTime(float left01) => SetFill(_timeFill, left01);

        public void SetLoot(string text) => _loot.text = text;

        public void SetStick(bool active, Vector2 basePos, Vector2 knobPos)
        {
            _stickBase.gameObject.SetActive(active);
            _stickKnob.gameObject.SetActive(active);
            if (!active) return;
            float k = _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f;
            _stickBase.anchoredPosition = basePos * k;
            _stickKnob.anchoredPosition = knobPos * k;
        }

        public void Hint(string text, float seconds = 2f)
        {
            _hint.text = text;
            _hintT = seconds;
        }

        public void Big(string text, float seconds = 1.4f)
        {
            _big.text = text;
            _bigT = seconds;
            _big.transform.localScale = Vector3.one * 1.25f;
        }

        public void ShowResult(string title, string body, IList<KeyValuePair<string, Action>> buttons)
        {
            if (_result != null) return;
            RectTransform dim = Panel(transform, "Result", new Color(0f, 0f, 0f, 0.45f));
            dim.anchorMin = Vector2.zero;
            dim.anchorMax = Vector2.one;
            dim.offsetMin = dim.offsetMax = Vector2.zero;
            RectTransform card = Panel(dim, "Card", new Color(0.99f, 0.97f, 0.92f, 1f));
            Place(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 1060f));
            Text t = Label(card, title, 66, new Vector2(0.5f, 0.5f), new Vector2(0f, 420f), new Vector2(900f, 110f), TextAnchor.MiddleCenter, new Color(0.25f, 0.2f, 0.2f));
            t.fontStyle = FontStyle.Bold;
            Label(card, body, 33, new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(880f, 560f), TextAnchor.MiddleCenter, new Color(0.3f, 0.28f, 0.3f));
            int n = Mathf.Clamp(buttons.Count, 1, 3);
            for (int i = 0; i < n; i++)
            {
                Action act = buttons[i].Value;
                Button(card, buttons[i].Key, new Vector2(0.5f, 0.5f), new Vector2(0f, -280f - i * 120f), new Vector2(560f, 100f), act);
            }
            _result = dim.gameObject;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_hintT > 0f && (_hintT -= dt) <= 0f) _hint.text = "";
            if (_bigT > 0f && (_bigT -= dt) <= 0f) _big.text = "";
            _big.transform.localScale = Vector3.MoveTowards(_big.transform.localScale, Vector3.one, dt * 2f);
        }

        // ------------------------------------------------------------------ dựng UI (giống HuntHud)

        private static void SetFill(RectTransform fill, float v)
        {
            if (fill == null) return;
            Vector3 s = fill.localScale;
            s.x = Mathf.Clamp01(v);
            fill.localScale = s;
        }

        private RectTransform Bar(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color fill)
        {
            RectTransform bg = Panel(parent, "Bar", Back);
            Place(bg, anchor, pos, size);
            bg.pivot = new Vector2(anchor.x >= 0.5f && anchor.x < 1f ? 0.5f : anchor.x, 1f);
            bg.anchoredPosition = pos;
            RectTransform f = Panel(bg, "Fill", fill);
            f.anchorMin = Vector2.zero;
            f.anchorMax = Vector2.one;
            f.offsetMin = f.offsetMax = Vector2.zero;
            f.pivot = new Vector2(0f, 0.5f);
            return f;
        }

        private RectTransform Button(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Action onClick)
        {
            RectTransform rt = Panel(parent, "Button", new Color(1f, 1f, 1f, 0.88f));
            Place(rt, anchor, pos, size);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = rt.GetComponent<Image>();
            b.onClick.AddListener(() =>
            {
                Sfx.Play(SoundId.UiTap, 0.3f);
                onClick?.Invoke();
            });
            if (!string.IsNullOrEmpty(label))
                Label(rt, label, 36, new Vector2(0.5f, 0.5f), Vector2.zero, size, TextAnchor.MiddleCenter, new Color(0.2f, 0.2f, 0.25f));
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

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
