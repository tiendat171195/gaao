using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Menu việc với bé (HUD kiểu B, Dat 16/12): chạm nút chân mèo góc dưới phải thì 1 tấm kính tối bung lên ngay trên nút, canh mép phải
    /// với nút: mỗi việc 1 hàng (icon tròn + chữ): Cho ăn, Chơi bóng, Trò chuyện, Ra ngoài, Tập &amp; đấu, Nhật ký, Hòm thư.
    /// Chạm bé vẫn là vuốt ve / chọc bé như cũ. Bấm 1 hàng, chạm lại nút chân mèo, hoặc chạm chỗ khác thì menu đóng.
    /// 17/12 (Dat: "menu chân mèo đang bị lỗi và hơi xấu"): bản cũ tính chỗ đặt theo tỉ lệ canvas lúc mở (lần đầu tỉ lệ chưa cập nhật)
    /// nên cột nút lệch ra ngoài mép phải, chữ bị cắt. Nay tấm menu bám theo vị trí thật của nút chân mèo mỗi frame (canvas phủ màn:
    /// tọa độ thế giới = điểm ảnh màn hình) và luôn nằm gọn trong màn.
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

        private const float PanelW = 480f, RowH = 104f, RowGap = 8f, Pad = 18f, Lift = 22f;

        private static ActionMenu _instance;
        private RectTransform _root, _panel, _anchor;
        private Canvas _canvas;
        private bool _armed;

        public static bool IsOpen => _instance != null && _instance._root != null;

        /// <summary>Đang mở thì đóng, đang đóng thì mở tấm menu phía trên `anchor` (nút chân mèo).</summary>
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
            _instance._panel = null;
            _instance._anchor = null;
        }

        private void Build(RectTransform anchor, IList<Item> items)
        {
            if (_root != null) Destroy(_root.gameObject);
            _armed = false;
            _anchor = anchor;
            // gốc = tâm nút chân mèo (đặt lại mỗi frame trong LateUpdate); tấm menu neo mép phải-dưới vào mép phải-trên của nút
            _root = Ui.Node(_canvas.transform, "Menu");
            _root.anchorMin = _root.anchorMax = new Vector2(0.5f, 0.5f);
            _root.sizeDelta = Vector2.zero;
            float h = Pad * 2f + items.Count * RowH + (items.Count - 1) * RowGap;
            _panel = Ui.Node(_root, "Panel");
            _panel.anchorMin = _panel.anchorMax = new Vector2(0.5f, 0.5f);
            _panel.pivot = new Vector2(1f, 0f);
            _panel.sizeDelta = new Vector2(PanelW, h);
            Ui.ShadowFor(_panel, 40f, 0.3f, 14f);
            Image back = Ui.Rounded(_panel, UiTheme.Paper, 40f, "Back");
            Ui.Stretch(back.rectTransform);
            back.raycastTarget = true;   // chạm vào khe giữa các hàng không lọt xuống vườn
            Image rim = Ui.Rounded(_panel, new Color(1f, 1f, 1f, 0.06f), 38f, "Rim");
            Ui.Stretch(rim.rectTransform, 2f, 2f, 2f, 2f);
            // đuôi nhọn nhỏ chỉ xuống nút chân mèo
            Image tail = Ui.Rounded(_panel, UiTheme.Paper, 8f, "Tail");
            tail.raycastTarget = false;
            Ui.Place(tail.rectTransform, new Vector2(1f, 0f), new Vector2(-66f, 0f), new Vector2(40f, 40f));
            tail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            tail.transform.SetSiblingIndex(1);
            for (int i = 0; i < items.Count; i++)
            {
                Item it = items[i];
                int fromBottom = items.Count - 1 - i;   // việc đầu danh sách nằm trên cùng (xa ngón cái nhất là việc ít dùng: hòm thư cuối, sát nút)
                RectTransform row = Ui.Node(_panel, "Item" + i);
                row.anchorMin = row.anchorMax = new Vector2(0.5f, 0f);
                row.pivot = new Vector2(0.5f, 0f);
                row.sizeDelta = new Vector2(PanelW - Pad * 2f, RowH);
                row.anchoredPosition = new Vector2(0f, Pad + fromBottom * (RowH + RowGap));
                Image face = Ui.Rounded(row, it.Highlight ? UiTheme.Accent : new Color(1f, 1f, 1f, 0.07f), 30f, "Face");
                Ui.Stretch(face.rectTransform);
                face.raycastTarget = true;
                float d = RowH - 24f;
                Image chip = Ui.Rounded(face.rectTransform, it.Highlight ? new Color(0.16f, 0.13f, 0.2f, 0.16f)
                                                                         : new Color(UiTheme.Accent.r, UiTheme.Accent.g, UiTheme.Accent.b, 0.17f), d * 0.5f, "Chip");
                Ui.Place(chip.rectTransform, new Vector2(0f, 0.5f), new Vector2(12f + d * 0.5f, 0f), new Vector2(d, d));
                Image ic = Ui.Icon(chip.rectTransform, it.Icon, it.Highlight ? UiTheme.InkDark : UiTheme.Accent, d * 0.56f);
                Ui.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(d * 0.56f, d * 0.56f));
                Text label = Ui.Fit(Ui.Label(face.rectTransform, it.Label, 36, it.Highlight ? UiTheme.InkDark : UiTheme.Ink, TextAnchor.MiddleLeft, true), 22);
                Ui.Stretch(label.rectTransform, 12f + d + 22f, 0f, 56f, 0f);
                if (it.Badge) Ui.Badge(face.rectTransform, "!", new Vector2(1f, 0.5f), new Vector2(-38f, 0f), 40f);
                else
                {
                    Image chev = Ui.Icon(face.rectTransform, UiIcon.Chevron, it.Highlight ? UiTheme.InkDark : new Color(1f, 1f, 1f, 0.45f), 28f);
                    Ui.Place(chev.rectTransform, new Vector2(1f, 0.5f), new Vector2(-34f, 0f), new Vector2(28f, 28f));
                }
                var b = row.gameObject.AddComponent<Button>();
                b.targetGraphic = face;
                b.transition = Selectable.Transition.None;
                var press = row.gameObject.AddComponent<UiPress>();
                press.Face = face.rectTransform;
                press.Depth = 2f;
                Action act = it.Act;
                b.onClick.AddListener(() =>
                {
                    PawAI.Core.Unity.Sfx.Play(PawAI.Core.Audio.SoundId.UiTap, 0.3f);
                    Close();
                    act?.Invoke();
                });
            }
            var pop = _panel.gameObject.AddComponent<UiPop>();
            pop.From = 0.9f;
            Follow();
        }

        /// <summary>Đặt gốc menu đúng tâm nút chân mèo; dịch tấm menu cho nằm gọn trong màn (chừa lề an toàn).</summary>
        private void Follow()
        {
            if (_root == null || _anchor == null) return;
            _root.position = _anchor.position;   // canvas phủ màn (Overlay): tọa độ thế giới = điểm ảnh màn hình, cùng tỉ lệ với HUD
            float half = _anchor.rect.height * 0.5f;
            float right = _anchor.rect.width * 0.5f;
            Vector2 pos = new Vector2(right, half + Lift);
            // giữ trong màn: mép trái tấm menu không lọt ra ngoài (tính theo đơn vị canvas)
            float scale = _canvas.scaleFactor > 0f ? _canvas.scaleFactor : 1f;
            float screenW = Screen.width / scale;
            float leftEdge = _root.position.x / scale + pos.x - PanelW;
            if (leftEdge < 24f) pos.x += 24f - leftEdge;
            float rightEdge = _root.position.x / scale + pos.x;
            if (rightEdge > screenW - 16f) pos.x -= rightEdge - (screenW - 16f);
            _panel.anchoredPosition = pos;
        }

        private void LateUpdate()
        {
            if (_root == null) return;
            if (_anchor == null)
            {
                Close();
                return;
            }
            Follow();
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
