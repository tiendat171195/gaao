using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Menu việc với bé (HUD kiểu B, Dat 16/12): chạm nút chân mèo góc dưới phải thì 1 tấm giấy khung gỗ bung lên ngay trên nút, canh mép phải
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

        /// <summary>Cách menu hiện ra: nút tròn bung quanh nút chân mèo, hoặc kệ gỗ trượt lên từ đáy màn.</summary>
        public enum MenuLook { Fan, Shelf }

        public static MenuLook Look = MenuLook.Shelf;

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
            if (Look == MenuLook.Fan) BuildFan(items);
            else BuildShelf(items);
            Follow();
        }

        /// <summary>Nút tròn vành gỗ bung ra 2 vòng cung quanh nút chân mèo: 3 việc hay làm ở vòng trong, còn lại vòng ngoài.</summary>
        private void BuildFan(IList<Item> items)
        {
            Image shade = Ui.Img(_root, UiSprites.SoftGlow(), new Color(0.12f, 0.07f, 0.03f, 0.62f), "Shade");   // cảnh sau tối nhẹ quanh góc cho dễ đọc
            Ui.Place(shade.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-120f, 160f), new Vector2(2100f, 2100f));
            shade.gameObject.AddComponent<UiFade>().Speed = 6f;
            int inner = Mathf.Min(3, items.Count), outer = items.Count - inner;
            for (int i = 0; i < items.Count; i++)
            {
                bool near = i < inner;
                int n = near ? inner : outer, at = near ? new[] { 1, 0, 2 }[i] : i - inner;
                float a = Mathf.Lerp(174f, 94f, n > 1 ? at / (n - 1f) : 0.5f) * Mathf.Deg2Rad, r = near ? 330f : 615f;
                RectTransform cell = Ui.Node(_root, "Item" + i);
                Ui.Place(cell, new Vector2(0.5f, 0.5f), new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r), new Vector2(200f, 220f));
                Image rim = Ui.Img(cell, UiSprites.SoftGlow(), new Color(0.12f, 0.06f, 0.02f, 0.7f), "Shadow");
                Ui.Place(rim.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(210f, 210f));
                Image face = Ui.Img(cell, UiSprites.Dot(), items[i].Highlight ? Prim.Hex("#D9EDB4") : UiTheme.Paper, "Face");
                Ui.Place(face.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(156f, 156f));
                Image hoop = Ui.Img(face.rectTransform, UiSprites.Hoop(), Color.white, "Hoop");
                Ui.Stretch(hoop.rectTransform, -8f, -8f, -8f, -8f);
                Ui.Disc(face.rectTransform, items[i].Icon, 104f, new Vector2(0.5f, 0.5f), new Vector2(0f, 8f));
                Tag(cell, items[i], new Vector2(0f, 26f), Mathf.Clamp(items[i].Label.Length * 19f + 44f, 120f, 210f));
                if (items[i].Badge) Ui.Badge(cell, "!", new Vector2(1f, 1f), new Vector2(-34f, -30f), 46f);
                Press(cell, face, items[i]);
                var fly = cell.gameObject.AddComponent<UiSlide>();
                fly.From = -cell.anchoredPosition;
                fly.Delay = 0.03f * i;
                fly.Small = 0.3f;
                fly.Begin();
            }
        }

        /// <summary>Kệ gỗ 2 tầng trượt lên từ đáy: đồ vật đứng trên ván, tên khắc ở mặt ván. Ô cuối là nút chân mèo để cất kệ.</summary>
        private void BuildShelf(IList<Item> items)
        {
            const int Cols = 4;
            const float W = 1052f, Row = 268f, Side = 34f, Plank = 66f;
            int rows = (items.Count + Cols) / Cols;   // thêm 1 ô cất kệ
            float h = rows * Row + 62f;
            _root.anchorMin = _root.anchorMax = new Vector2(0.5f, 0f);
            _root.anchoredPosition = Vector2.zero;
            _panel = Ui.Node(_root, "Panel");
            _panel.anchorMin = _panel.anchorMax = new Vector2(0.5f, 0f);
            _panel.pivot = new Vector2(0.5f, 0f);
            _panel.anchoredPosition = new Vector2(0f, 16f);
            _panel.sizeDelta = new Vector2(W, h);
            Ui.Sheet(_panel, 48f, UiTheme.PaperDeep);
            Image sprig = Ui.Img(_panel, UiSprites.Sprig(), Color.white, "Sprig");
            Ui.Place(sprig.rectTransform, new Vector2(0f, 1f), new Vector2(44f, -14f), new Vector2(150f, 120f));
            for (int r = 0; r < rows; r++)
            {
                RectTransform plank = Ui.Node(_panel, "Plank" + r);
                Ui.Place(plank, new Vector2(0.5f, 0f), new Vector2(0f, 26f + Plank * 0.5f + (rows - 1 - r) * Row), new Vector2(W - 12f, Plank));
                Ui.ShadowFor(plank, 16f, 0.4f, 12f);
                Ui.Board(plank, 16f);
            }
            float cell = (W - Side * 2f) / Cols;
            for (int i = 0; i <= items.Count; i++)
            {
                bool back = i == items.Count;
                Item it = back ? new Item("Cất kệ", UiIcon.Paw, null) : items[i];
                int r = i / Cols, c = back ? Cols - 1 : i % Cols;
                RectTransform box = Ui.Node(_panel, "Item" + i);
                Ui.Place(box, new Vector2(0f, 0f), new Vector2(Side + cell * (c + 0.5f), 26f + (rows - 1 - r) * Row + Row * 0.5f - 8f), new Vector2(cell - 8f, Row - 10f));
                Image foot = Ui.Img(box, UiSprites.SoftGlow(), new Color(0.24f, 0.12f, 0.04f, 0.6f), "Foot");
                Ui.Place(foot.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 72f), new Vector2(210f, 50f));
                Image pic;
                if (back) pic = Ui.Disc(box, it.Icon, 124f, new Vector2(0.5f, 0f), new Vector2(0f, 132f), true);
                else pic = Ui.Disc(box, it.Icon, 138f, new Vector2(0.5f, 0f), new Vector2(0f, 158f));
                if (it.Highlight || back) Tag(box, it, new Vector2(0f, 29f), cell - 26f);
                else
                {
                    Text t = Ui.Shadowed(Ui.Fit(Ui.Label(box, it.Label, 35, UiTheme.OnWood, TextAnchor.MiddleCenter, true), 20), new Color(0.22f, 0.11f, 0.04f, 0.9f), -3f);
                    Ui.Place(t.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 31f), new Vector2(cell - 14f, 50f));
                }
                if (it.Badge) Ui.Badge(box, "!", new Vector2(1f, 1f), new Vector2(-48f, -34f), 48f);
                Press(box, pic, it);
                if (back) continue;
                var hop = pic.gameObject.AddComponent<UiSlide>();   // đồ vật rơi xuống ván sau khi kệ lên
                hop.From = new Vector2(0f, 70f);
                hop.Delay = 0.12f + 0.03f * i;
                hop.Small = 0.7f;
                hop.Begin();
            }
            var up = _panel.gameObject.AddComponent<UiSlide>();
            up.From = new Vector2(0f, -h - 40f);
            up.Duration = 0.34f;
            up.Begin();
        }

        /// <summary>Bảng tên nhỏ: ván gỗ, việc nên làm lúc này thì màu lá.</summary>
        private static void Tag(RectTransform cell, Item it, Vector2 pos, float w)
        {
            RectTransform tag = Ui.Node(cell, "Tag");
            Ui.Place(tag, new Vector2(0.5f, 0f), pos, new Vector2(w, 52f));
            if (it.Highlight)
            {
                Ui.Stretch(Ui.Rounded(tag, UiTheme.LeafDeep, 20f, "Edge").rectTransform);
                Image f = Ui.Rounded(tag, UiTheme.Leaf, 18f, "Leaf");
                f.sprite = UiSprites.Bevel();
                Ui.Stretch(f.rectTransform, 3f, 6f, 3f, 3f);
            }
            else Ui.Board(tag, 15f);
            Text t = Ui.Shadowed(Ui.Fit(Ui.Label(tag, it.Label, 32, UiTheme.OnWood, TextAnchor.MiddleCenter, true), 18), new Color(0.2f, 0.12f, 0.03f, 0.8f), -2.5f);
            Ui.Stretch(t.rectTransform, 10f, 3f, 10f, 0f);
        }

        private void Press(RectTransform cell, Image face, Item it)
        {
            Image hit = Ui.Img(cell, null, Color.clear, "Hit");
            Ui.Stretch(hit.rectTransform);
            hit.raycastTarget = true;
            var b = cell.gameObject.AddComponent<Button>();
            b.targetGraphic = face;
            b.transition = Selectable.Transition.None;
            Action act = it.Act;
            b.onClick.AddListener(() =>
            {
                PawAI.Core.Unity.Sfx.Play(PawAI.Core.Audio.SoundId.UiTap, 0.3f);
                Close();
                act?.Invoke();
            });
        }

        /// <summary>Đặt gốc menu đúng tâm nút chân mèo; dịch tấm menu cho nằm gọn trong màn (chừa lề an toàn).</summary>
        private void Follow()
        {
            if (_root == null || _anchor == null || Look == MenuLook.Shelf) return;
            _root.position = _anchor.position;   // canvas phủ màn (Overlay): tọa độ thế giới = điểm ảnh màn hình, cùng tỉ lệ với HUD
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
