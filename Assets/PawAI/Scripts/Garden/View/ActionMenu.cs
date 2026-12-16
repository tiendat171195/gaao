using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Menu việc với bé (HUD kiểu B, Dat 16/12): chạm nút chân mèo góc dưới phải thì một cột nút tròn kính tối bung lên phía trên nút,
    /// chữ nằm bên trái từng nút (Cho ăn, Chơi bóng, Trò chuyện, Ra ngoài, Tập &amp; đấu, Nhật ký, Hòm thư). Chạm bé vẫn là vuốt ve / chọc bé như cũ.
    /// Bấm 1 nút, chạm lại nút chân mèo, hoặc chạm chỗ khác thì menu đóng. Không chặn màn (chỉ các nút nhận chạm).
    /// </summary>
    public sealed class ActionMenu : MonoBehaviour
    {
        public readonly struct Item
        {
            public readonly string Label;
            public readonly UiIcon Icon;
            public readonly bool Highlight, Badge;
            public readonly Action Act;

            public Item(string label, UiIcon icon, Action act, bool highlight = false, bool badge = false)
            {
                Label = label;
                Icon = icon;
                Act = act;
                Highlight = highlight;
                Badge = badge;
            }
        }

        private const float ButtonSize = 116f;
        private const float Step = 136f;

        private static ActionMenu _instance;
        private RectTransform _root;
        private Canvas _canvas;
        private bool _armed;

        public static bool IsOpen => _instance != null && _instance._root != null;

        /// <summary>Đang mở thì đóng, đang đóng thì mở cột nút phía trên `anchor` (nút chân mèo).</summary>
        public static void Toggle(RectTransform anchor, IList<Item> items)
        {
            if (IsOpen) Close();
            else Open(anchor, items);
        }

        public static void Open(RectTransform anchor, IList<Item> items)
        {
            if (anchor == null || items == null || items.Count == 0) return;
            if (_instance == null)
            {
                Ui.Canvas("PawAI_ActionMenu", 48, out Canvas canvas);
                _instance = canvas.gameObject.AddComponent<ActionMenu>();
                _instance._canvas = canvas;
            }
            _instance.Build(anchor, items);
        }

        public static void Close()
        {
            if (_instance == null || _instance._root == null) return;
            Destroy(_instance._root.gameObject);
            _instance._root = null;
        }

        private void Build(RectTransform anchor, IList<Item> items)
        {
            if (_root != null) Destroy(_root.gameObject);
            _armed = false;
            // gốc = tâm nút chân mèo, tính theo điểm ảnh màn hình (canvas phủ màn, gốc dưới trái)
            float k = _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f;
            Vector2 at = RectTransformUtility.WorldToScreenPoint(null, anchor.position) * k;
            _root = Ui.Node(_canvas.transform, "Menu");
            _root.anchorMin = _root.anchorMax = Vector2.zero;
            _root.sizeDelta = Vector2.zero;
            _root.anchoredPosition = at;
            for (int i = 0; i < items.Count; i++)
            {
                Item it = items[i];
                RectTransform slot = Ui.Node(_root, "Item" + i);
                slot.anchorMin = slot.anchorMax = new Vector2(0.5f, 0.5f);
                slot.sizeDelta = new Vector2(ButtonSize, ButtonSize + 6f);
                slot.anchoredPosition = new Vector2(0f, Step * (i + 1) + 6f);
                Button b = Ui.IconButton(slot, it.Icon, it.Highlight ? UiStyle.Sun : UiStyle.Sky, ButtonSize, "Button");
                Ui.Stretch((RectTransform)b.transform);
                if (it.Badge) Ui.Badge((RectTransform)b.transform, "!", new Vector2(1f, 1f), new Vector2(-8f, -8f), 36f);
                // nhãn chữ bên trái nút, trên viên kính tối cho dễ đọc giữa cảnh vườn
                Image tag = Ui.Pill(slot, new Vector2(250f, 60f), UiTheme.GlassBack, "Tag");
                Ui.Place(tag.rectTransform, new Vector2(0f, 0.5f), new Vector2(-142f, 0f), new Vector2(250f, 60f));
                tag.raycastTarget = false;
                Text label = Ui.Label(tag.rectTransform, it.Label, 30, Color.white, TextAnchor.MiddleRight, true);
                Ui.Stretch(label.rectTransform, 16f, 0f, 22f, 0f);
                label.raycastTarget = false;
                Action act = it.Act;
                b.onClick.AddListener(() =>
                {
                    Close();
                    act?.Invoke();
                });
                slot.gameObject.AddComponent<UiPop>();
            }
        }

        private void LateUpdate()
        {
            if (_root == null) return;
            // chạm chỗ khác (không phải nút của menu / HUD) = đóng; bỏ qua lần nhấc tay đã mở menu
            if (!_armed)
            {
                if (!Input.GetMouseButton(0)) _armed = true;
                return;
            }
            if (Input.GetMouseButtonDown(0) && !Ui.OverUi(Input.mousePosition)) Close();
        }
    }
}
