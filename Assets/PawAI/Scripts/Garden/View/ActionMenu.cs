using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Menu việc với bé: chạm nút chân mèo góc dưới phải thì các nút tròn vành gỗ bung ra 2 vòng cung quanh nút (Dat 25/12: "vòng tròn quanh
    /// chân mèo ok, icon vẽ nhỏ lại", "Thêm phần setting"): vòng trong 3 việc hay làm, vòng ngoài phần còn lại + Hòm thư + Cài đặt.
    /// Chạm bé vẫn là vuốt ve / chọc bé như cũ. Bấm 1 nút, chạm lại nút chân mèo, hoặc chạm chỗ khác thì menu đóng.
    /// 17/12: menu bám theo vị trí thật của nút chân mèo mỗi frame (canvas phủ màn: tọa độ thế giới = điểm ảnh màn hình).
    /// </summary>
    public sealed class ActionMenu : MonoBehaviour
    {
        public readonly struct Item
        {
            public readonly string Label;
            public readonly UiIcon Icon;
            /// <summary>Lý do nên làm việc này lúc này ("Đang đói"), hiện thành nhãn nhỏ; null = không có.</summary>
            public readonly string Note;
            public readonly bool Badge;
            public readonly Action Act;

            public Item(string label, UiIcon icon, Action act, string note = null, bool badge = false)
            {
                Label = label;
                Icon = icon;
                Act = act;
                Note = note;
                Badge = badge;
            }
        }

        /// <summary>Nút tròn, vòng trong, vòng ngoài (đơn vị canvas).</summary>
        private const float DiscSize = 124f, Near = 285f, Far = 545f, FarWide = 660f, FarWidest = 775f;
        private const int NearCount = 3;

        private static ActionMenu _instance;
        private RectTransform _root, _anchor;
        private Canvas _canvas;
        private bool _armed;
        private CanvasGroup _group;
        private float _opened;

        public static bool IsOpen => _instance != null && _instance._root != null;

        /// <summary>Đang mở thì đóng, đang đóng thì bung menu quanh `anchor` (nút chân mèo).</summary>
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
            _instance._anchor = null;
        }

        private void Build(RectTransform anchor, IList<Item> items)
        {
            if (_root != null) Destroy(_root.gameObject);
            _armed = false;
            _anchor = anchor;
            // gốc = tâm nút chân mèo (đặt lại mỗi frame trong LateUpdate); các nút xếp quanh gốc
            _root = Ui.Node(_canvas.transform, "Menu");
            _root.anchorMin = _root.anchorMax = new Vector2(0.5f, 0.5f);
            _root.sizeDelta = Vector2.zero;
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;   // các nút còn chồng lên nhau ở nút chân mèo: chạm nhanh lần 2 không được trúng nhầm mục nào
            _opened = Time.unscaledTime;
            BuildFan(items);
            Follow();
        }

        /// <summary>Nút tròn vành gỗ bung ra 2 vòng cung quanh nút chân mèo: 3 việc hay làm ở vòng trong, còn lại vòng ngoài.</summary>
        private void BuildFan(IList<Item> items)
        {
            Image shade = Ui.Img(_root, UiSprites.SoftGlow(), new Color(0.12f, 0.07f, 0.03f, 0.62f), "Shade");   // cảnh sau tối nhẹ quanh góc cho dễ đọc
            Ui.Place(shade.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-120f, 160f), new Vector2(2100f, 2100f));
            shade.gameObject.AddComponent<UiFade>().Speed = 6f;
            int inner = Mathf.Min(NearCount, items.Count), outer = items.Count - inner;
            for (int i = 0; i < items.Count; i++)
            {
                bool near = i < inner;
                int n = near ? inner : outer, at = near ? (inner == 3 ? new[] { 1, 0, 2 }[i] : i) : i - inner;   // việc đầu danh sách ở giữa vòng trong, gần ngón cái
                float a = Mathf.Lerp(174f, 94f, n > 1 ? at / (n - 1f) : 0.5f) * Mathf.Deg2Rad, r = near ? Near : outer > 6 ? FarWidest : outer > 5 ? FarWide : Far;   // 6, 7 việc: vòng ngoài rộng ra cho nhãn khỏi đè nhau
                RectTransform cell = Ui.Node(_root, "Item" + i);
                Ui.Place(cell, new Vector2(0.5f, 0.5f), new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r), new Vector2(180f, 178f));
                Image rim = Ui.Img(cell, UiSprites.SoftGlow(), new Color(0.12f, 0.06f, 0.02f, 0.7f), "Shadow");
                Ui.Place(rim.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -DiscSize * 0.5f - 14f), new Vector2(DiscSize * 1.36f, DiscSize * 1.36f));
                Image face = Ui.Img(cell, UiSprites.Dot(), UiTheme.Paper, "Face");
                Ui.Place(face.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -DiscSize * 0.5f - 6f), new Vector2(DiscSize, DiscSize));
                Image hoop = Ui.Img(face.rectTransform, UiSprites.Hoop(), Color.white, "Hoop");
                Ui.Stretch(hoop.rectTransform, -6f, -6f, -6f, -6f);
                Ui.Disc(face.rectTransform, items[i].Icon, DiscSize * 0.52f, new Vector2(0.5f, 0.5f), new Vector2(0f, 3f));
                Tag(cell, items[i], new Vector2(0f, 23f), Mathf.Clamp(items[i].Label.Length * 17f + 40f, 112f, 200f));
                if (items[i].Note != null) Note(cell, items[i].Note);
                if (items[i].Badge) Ui.Badge(cell, "!", new Vector2(1f, 1f), new Vector2(-40f, -22f), 42f);
                Press(cell, face, items[i]);
                var fly = cell.gameObject.AddComponent<UiSlide>();
                fly.From = -cell.anchoredPosition;
                fly.Delay = Mathf.Min(0.025f, 0.2f / Mathf.Max(1, items.Count - 1)) * i;   // nhiều mục thì bung dồn hơn: kịp yên chỗ lúc menu bắt đầu nhận chạm
                fly.Small = 0.3f;
                fly.Begin();
            }
        }

        /// <summary>Nhãn nhỏ trên góc nút: vì sao nên làm việc này lúc này ("Đang đói"). Nút vẫn cùng màu với các nút khác.</summary>
        private static void Note(RectTransform cell, string text)
        {
            float w = Mathf.Clamp(text.Length * 14f + 34f, 90f, 190f);
            Image back = Ui.Rounded(cell, Prim.Hex("#FFF6E2"), 22f, "NoteEdge");
            Ui.Place(back.rectTransform, new Vector2(0.5f, 1f), new Vector2(30f, -6f), new Vector2(w, 44f));
            Image pill = Ui.Rounded(back.rectTransform, UiTheme.Main(UiStyle.Rose), 19f, "Note");
            Ui.Stretch(pill.rectTransform, 3f, 3f, 3f, 3f);
            Text t = Ui.Fit(Ui.Label(pill.rectTransform, text, 24, Color.white, TextAnchor.MiddleCenter, true), 16);
            Ui.Stretch(t.rectTransform, 10f, 0f, 10f, 0f);
        }

        /// <summary>Bảng tên nhỏ: ván gỗ.</summary>
        private static void Tag(RectTransform cell, Item it, Vector2 pos, float w)
        {
            RectTransform tag = Ui.Node(cell, "Tag");
            Ui.Place(tag, new Vector2(0.5f, 0f), pos, new Vector2(w, 46f));
            Ui.Board(tag, 15f);
            Text t = Ui.Shadowed(Ui.Fit(Ui.Label(tag, it.Label, 29, UiTheme.OnWood, TextAnchor.MiddleCenter, true), 18), new Color(0.2f, 0.12f, 0.03f, 0.8f), -2.5f);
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

        /// <summary>Đặt gốc menu đúng tâm nút chân mèo.</summary>
        private void Follow()
        {
            if (_root == null || _anchor == null) return;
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
            if (!_group.blocksRaycasts && Time.unscaledTime - _opened > 0.22f) _group.blocksRaycasts = true;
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
