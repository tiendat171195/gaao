using System;
using System.Collections.Generic;
using PawFit.Core.Audio;
using PawFit.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawFit.Battle.View
{
    /// <summary>
    /// Giao diện màn Săn quái kiểu mới (màn DỌC, Phase 11.4): máu bé + đợt quái + nút Bỏ cuộc (trên), vạch máu trùm,
    /// cần điều khiển hiện ở chỗ ngón tay chạm (dưới trái), 3 nút chiêu theo hệ ở dưới phải (chiêu hệ / thủ hệ / Tuyệt chiêu):
    /// lớp tối = đang hồi chiêu, chưa mở thì mờ + "mở khi lên …", nút Tuyệt chiêu có vạch Nộ + nhấp nháy khi đầy.
    /// Chữ lớn / gợi ý giữa màn, thẻ kết quả có tới 3 nút (Về vườn / Đánh lại / Đánh tiếp). Chỉ hiển thị, không có luật.
    /// </summary>
    public sealed class HuntHud : MonoBehaviour
    {
        private static readonly Color Back = new Color(0f, 0f, 0f, 0.3f);
        private static readonly Color RageColor = new Color(1f, 0.62f, 0.2f, 0.9f);

        private sealed class SkillButton
        {
            public RectTransform Root, Shade;
            public Image Bg;
            public Text Name, Lock;
            public RectTransform RageFill;
            public bool Locked, Ready;
            public float Flash;
        }

        private Canvas _canvas;
        private Font _font;
        private RectTransform _hpFill, _bossFill, _bossRoot, _quit, _stickBase, _stickKnob;
        private Text _wave, _bossName, _hint, _big;
        private readonly SkillButton[] _buttons = new SkillButton[3];
        private GameObject _result;
        private float _hintT, _bigT;
        private bool _rageFull;

        public bool ResultShown => _result != null;

        /// <summary>onSkill / onDefend / onUltimate: bấm 3 nút chiêu.</summary>
        public static HuntHud Create(Transform parent, string petName, Action onQuit, Action onSkill, Action onDefend, Action onUltimate)
        {
            var go = new GameObject("HuntUI");
            go.transform.SetParent(parent, false);
            var hud = go.AddComponent<HuntHud>();
            hud.Build(petName, onQuit, onSkill, onDefend, onUltimate);
            return hud;
        }

        private void Build(string petName, Action onQuit, Action onSkill, Action onDefend, Action onUltimate)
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

            // cần điều khiển (dưới mọi thứ khác)
            _stickBase = (RectTransform)Label(root, "◯", 260, Vector2.zero, Vector2.zero, new Vector2(300f, 300f), TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.35f)).transform;
            _stickKnob = (RectTransform)Label(root, "●", 130, Vector2.zero, Vector2.zero, new Vector2(160f, 160f), TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.6f)).transform;
            _stickBase.gameObject.SetActive(false);
            _stickKnob.gameObject.SetActive(false);

            Label(root, petName, 32, new Vector2(0f, 1f), new Vector2(40f, -46f), new Vector2(520f, 44f), TextAnchor.UpperLeft, new Color(1f, 1f, 1f, 0.85f));
            _hpFill = Bar(root, new Vector2(0f, 1f), new Vector2(40f, -78f), new Vector2(520f, 28f), new Color(0.5f, 1f, 0.6f, 0.85f));
            _wave = Label(root, "", 34, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(700f, 50f), TextAnchor.MiddleCenter, Color.white);
            _bossRoot = Panel(root, "Boss", new Color(0f, 0f, 0f, 0f));
            Place(_bossRoot, new Vector2(0.5f, 1f), new Vector2(0f, -220f), new Vector2(820f, 70f));
            _bossName = Label(_bossRoot, "", 30, new Vector2(0.5f, 0.5f), new Vector2(0f, 22f), new Vector2(820f, 40f), TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.75f));
            _bossFill = Bar(_bossRoot, new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(800f, 24f), new Color(1f, 0.35f, 0.3f, 0.9f));
            _bossRoot.gameObject.SetActive(false);
            _quit = Button(root, "Bỏ cuộc", new Vector2(1f, 1f), new Vector2(-130f, -64f), new Vector2(210f, 80f), onQuit);

            _hint = Label(root, "", 34, new Vector2(0.5f, 0f), new Vector2(0f, 700f), new Vector2(1000f, 100f), TextAnchor.MiddleCenter, Color.white);
            _big = Label(root, "", 70, new Vector2(0.5f, 0.5f), new Vector2(0f, 380f), new Vector2(1040f, 120f), TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.45f));
            _big.fontStyle = FontStyle.Bold;

            // 3 nút chiêu theo hệ, xếp vòng cung ở góc phải dưới (dễ với ngón cái)
            _buttons[0] = SkillBtn(root, new Vector2(-430f, 210f), 210f, onSkill);
            _buttons[1] = SkillBtn(root, new Vector2(-170f, 260f), 210f, onDefend);
            _buttons[2] = SkillBtn(root, new Vector2(-280f, 520f), 230f, onUltimate);
            RectTransform rage = Panel(_buttons[2].Root, "Rage", Back);
            Place(rage, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(180f, 12f));
            RectTransform fill = Panel(rage, "Fill", RageColor);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            fill.pivot = new Vector2(0f, 0.5f);
            _buttons[2].RageFill = fill;
        }

        private SkillButton SkillBtn(Transform parent, Vector2 pos, float size, Action onClick)
        {
            var b = new SkillButton();
            b.Root = Button(parent, "", new Vector2(1f, 0f), pos, new Vector2(size, size), () =>
            {
                b.Flash = 0.25f;
                onClick?.Invoke();
            });
            b.Bg = b.Root.GetComponent<Image>();
            b.Shade = Panel(b.Root, "Cooldown", new Color(0f, 0f, 0f, 0.45f));   // phần tối co dần = còn hồi chiêu
            b.Shade.anchorMin = new Vector2(0f, 0f);
            b.Shade.anchorMax = new Vector2(1f, 1f);
            b.Shade.offsetMin = b.Shade.offsetMax = Vector2.zero;
            b.Shade.pivot = new Vector2(0.5f, 1f);
            b.Shade.GetComponent<Image>().raycastTarget = false;
            b.Name = Label(b.Root, "", 30, new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(size - 16f, size * 0.6f), TextAnchor.MiddleCenter, new Color(0.2f, 0.2f, 0.25f));
            b.Name.fontStyle = FontStyle.Bold;
            b.Lock = Label(b.Root, "", 22, new Vector2(0.5f, 0.5f), new Vector2(0f, -size * 0.32f), new Vector2(size - 10f, 40f), TextAnchor.MiddleCenter, new Color(0.75f, 0.35f, 0.15f));
            return b;
        }

        /// <summary>Chạm này rơi vào nút (để không tính là kéo cần điều khiển).</summary>
        public bool IsOverButton(Vector2 screen)
        {
            if (_result != null) return true;
            if (_quit != null && RectTransformUtility.RectangleContainsScreenPoint(_quit, screen, null)) return true;
            foreach (SkillButton b in _buttons)
                if (b != null && RectTransformUtility.RectangleContainsScreenPoint(b.Root, screen, null)) return true;
            return false;
        }

        public void SetHp(float hp01) => SetFill(_hpFill, hp01);

        public void SetWave(int wave, int count, bool boss) =>
            _wave.text = wave < 0 ? "Chuẩn bị..." : "Đợt " + (wave + 1) + "/" + count + (boss && wave == count - 1 ? " · TRÙM" : "");

        public void SetBoss(string name, float hp01)
        {
            bool on = !string.IsNullOrEmpty(name);
            _bossRoot.gameObject.SetActive(on);
            if (!on) return;
            _bossName.text = name;
            SetFill(_bossFill, hp01);
        }

        /// <summary>Nút chiêu `slot` (0 chiêu hệ, 1 thủ hệ, 2 Tuyệt chiêu): tên, chưa mở (+ dòng mở khi nào), phần hồi chiêu còn lại, dùng được ngay.</summary>
        public void SetSkill(int slot, string name, bool locked, string unlock, float cooldown01, bool ready)
        {
            SkillButton b = _buttons[slot];
            b.Locked = locked;
            b.Ready = ready;
            b.Name.text = name;
            b.Lock.text = locked ? unlock : "";
            b.Name.color = locked ? new Color(0.2f, 0.2f, 0.25f, 0.4f) : new Color(0.2f, 0.2f, 0.25f, 1f);
            Vector3 s = b.Shade.localScale;
            s.y = locked ? 0f : Mathf.Clamp01(cooldown01);
            b.Shade.localScale = s;
        }

        public void SetRage(float rage01, bool full)
        {
            _rageFull = full;
            if (_buttons[2].RageFill != null) SetFill(_buttons[2].RageFill, rage01);
        }

        /// <summary>Cần điều khiển: hiện ở chỗ chạm (pixel màn hình), núm theo ngón tay.</summary>
        public void SetStick(bool active, Vector2 basePos, Vector2 knobPos)
        {
            _stickBase.gameObject.SetActive(active);
            _stickKnob.gameObject.SetActive(active);
            if (!active) return;
            float k = _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f;
            _stickBase.anchoredPosition = basePos * k;
            _stickKnob.anchoredPosition = knobPos * k;
        }

        public void Hint(string text, float seconds = 1.8f)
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
            RectTransform dim = Panel(transform, "Result", new Color(0f, 0f, 0f, 0.5f));
            dim.anchorMin = Vector2.zero;
            dim.anchorMax = Vector2.one;
            dim.offsetMin = dim.offsetMax = Vector2.zero;
            RectTransform card = Panel(dim, "Card", new Color(0.98f, 0.97f, 0.94f, 1f));
            Place(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 980f));
            Text t = Label(card, title, 76, new Vector2(0.5f, 0.5f), new Vector2(0f, 380f), new Vector2(900f, 110f), TextAnchor.MiddleCenter, new Color(0.25f, 0.2f, 0.2f));
            t.fontStyle = FontStyle.Bold;
            Label(card, body, 34, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(880f, 520f), TextAnchor.MiddleCenter, new Color(0.3f, 0.28f, 0.3f));
            int n = Mathf.Clamp(buttons.Count, 1, 3);
            for (int i = 0; i < n; i++)
            {
                Action act = buttons[i].Value;
                Button(card, buttons[i].Key, new Vector2(0.5f, 0.5f), new Vector2(0f, -250f - i * 120f), new Vector2(560f, 100f), act);
            }
            _result = dim.gameObject;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_hintT > 0f && (_hintT -= dt) <= 0f) _hint.text = "";
            if (_bigT > 0f && (_bigT -= dt) <= 0f) _big.text = "";
            _big.transform.localScale = Vector3.MoveTowards(_big.transform.localScale, Vector3.one, dt * 2f);
            float glow = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 9f);
            for (int i = 0; i < _buttons.Length; i++)
            {
                SkillButton b = _buttons[i];
                if (b == null) continue;
                b.Flash = Mathf.Max(0f, b.Flash - dt);
                Color baseC = b.Locked ? new Color(1f, 1f, 1f, 0.35f) : b.Ready ? new Color(1f, 1f, 1f, 0.92f) : new Color(1f, 1f, 1f, 0.6f);
                if (i == 2 && _rageFull && !b.Locked) baseC = new Color(1f, 0.8f + 0.15f * glow, 0.35f, 0.95f);   // đầy Nộ: nút Tuyệt chiêu nhấp nháy cam
                b.Bg.color = Color.Lerp(baseC, new Color(1f, 0.9f, 0.5f, 1f), b.Flash * 3f);
                b.Root.localScale = Vector3.one * (1f + 0.1f * b.Flash * 4f + (i == 2 && _rageFull && !b.Locked ? 0.04f * glow : 0f));
            }
        }

        // ------------------------------------------------------------------ dựng UI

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
