using System;
using System.Collections.Generic;
using PawFit.Core.Audio;
using PawFit.Core.Unity;
using PawFit.Pet;
using UnityEngine;
using UnityEngine.UI;

namespace PawFit.Garden.View
{
    /// <summary>1 dòng trong sổ tay của bé: chữ + (tùy chọn) 1 nút bên phải, dòng tiêu đề nhóm, thanh tiến độ, dòng mờ (chưa mở).</summary>
    public sealed class BookRow
    {
        public string Text;

        /// <summary>Chữ trên nút bên phải (null = không có nút).</summary>
        public string Button;
        public Action Pressed;
        public bool Enabled = true;

        /// <summary>Dòng tiêu đề nhóm (chữ đậm, nền đậm hơn).</summary>
        public bool Header;

        /// <summary>Dòng mờ (vd cấp / trò chưa mở).</summary>
        public bool Dim;

        /// <summary>≥ 0: vẽ thanh tiến độ dưới chữ (0..1).</summary>
        public float Fill = -1f;

        public static BookRow Head(string text) => new BookRow { Text = text, Header = true };

        public static BookRow Line(string text, bool dim = false) => new BookRow { Text = text, Dim = dim };
    }

    /// <summary>Lớp phủ dạy trò đang mở: đổi chữ / mũi tên theo lượt vuốt (SceneFlow điều khiển, luật ở TrickService).</summary>
    public sealed class LessonView
    {
        internal RectTransform ArrowRow;
        internal readonly List<Text> Arrows = new List<Text>();
        internal Text Status, Count;
        internal float Shake;

        /// <summary>Người chơi vừa vuốt 1 mũi tên (lên / xuống / trái / phải) trên màn hình.</summary>
        public Action<TrickArrow> Swiped;

        public bool IsOpen => ArrowRow != null;

        /// <summary>Đã vuốt đúng `done` mũi tên đầu (sáng xanh); `wrong` = vừa vuốt sai (lắc + đỏ).</summary>
        public void Progress(int done, bool wrong)
        {
            for (int i = 0; i < Arrows.Count; i++)
                Arrows[i].color = i < done ? new Color(0.45f, 0.95f, 0.55f) : new Color(1f, 1f, 1f, 0.85f);
            if (!wrong) return;
            Shake = 0.35f;
            foreach (Text t in Arrows) t.color = new Color(1f, 0.45f, 0.4f);
        }

        public void SetStatus(string text)
        {
            if (Status != null) Status.text = text;
        }

        public void SetCount(string text)
        {
            if (Count != null) Count.text = text;
        }
    }

    public static partial class GardenUi
    {
        private static readonly Color Paper = new Color(1f, 0.97f, 0.9f, 1f);
        private static readonly Color Ink = new Color(0.27f, 0.22f, 0.2f);
        private static readonly Color HeartPink = new Color(0.93f, 0.42f, 0.55f);

        /// <summary>
        /// 1 trang giấy viết tay (Phase 13.2: nhật ký của bé): tiêu đề + dòng phụ (ngày, trời) + đoạn văn dài canh trái.
        /// Chạm bất kỳ đâu để đóng.
        /// </summary>
        public static void ShowPage(string title, string subtitle, string body)
        {
            Close();
            RectTransform dim = Panel(Root, "Page", new Color(0f, 0f, 0f, 0.4f));
            Sfx.Play(SoundId.UiOpen, 0.3f);
            Stretch(dim);
            Button closer = dim.gameObject.AddComponent<Button>();
            closer.targetGraphic = dim.GetComponent<Image>();
            closer.onClick.AddListener(Close);
            RectTransform card = Panel(dim, "Paper", Paper);
            Place(card, new Vector2(0f, -10f), new Vector2(920f, 1360f));
            RectTransform margin = Panel(card, "Margin", new Color(0.93f, 0.55f, 0.55f, 0.55f));   // gạch lề đỏ như vở học trò
            Place(margin, new Vector2(-370f, -60f), new Vector2(4f, 1120f));
            Label(card, title, 54, FontStyle.Bold, Ink, new Vector2(0f, 600f), new Vector2(860f, 90f));
            Label(card, subtitle, 34, FontStyle.Italic, new Color(0.5f, 0.4f, 0.36f), new Vector2(0f, 530f), new Vector2(860f, 60f));
            Text t = Label(card, body, 40, FontStyle.Normal, Ink, new Vector2(30f, -60f), new Vector2(720f, 1040f));
            t.alignment = TextAnchor.UpperLeft;
            t.lineSpacing = 1.15f;
            t.resizeTextForBestFit = true;   // trang dài: chữ nhỏ lại cho vừa trang
            t.resizeTextMinSize = 28;
            t.resizeTextMaxSize = 40;
            Label(card, "(chạm để gấp sổ · đọc lại trong sổ tay ▸ Nhật ký)", 28, FontStyle.Italic, new Color(0.55f, 0.52f, 0.5f),
                  new Vector2(0f, -630f), new Vector2(860f, 50f));
            _open = dim.gameObject;
        }

        /// <summary>
        /// Sổ tay của bé (Phase 12): tiêu đề + dòng phụ + thanh tim, hàng thẻ (Tình thân / Sở thích / Trò / Kỷ niệm / Đi dạo),
        /// danh sách cuộn được của thẻ đang chọn (mỗi dòng có thể có 1 nút), nút Đóng. Chạm thẻ khác = `tabChosen` (bên gọi dựng lại sổ).
        /// </summary>
        public static void ShowBook(string title, string subtitle, float hearts01, string[] tabs, int tab, List<BookRow> rows,
                                    Action<int> tabChosen, Action closed = null)
        {
            Close();
            RectTransform dim = Panel(Root, "Book", new Color(0f, 0f, 0f, 0.4f));
            Sfx.Play(SoundId.UiOpen, 0.3f);
            Stretch(dim);
            RectTransform card = Panel(dim, "Paper", Paper);
            Place(card, new Vector2(0f, -10f), new Vector2(1000f, 1720f));
            Label(card, title, 52, FontStyle.Bold, Ink, new Vector2(0f, 790f), new Vector2(940f, 90f));
            Label(card, subtitle, 34, FontStyle.Normal, new Color(0.45f, 0.35f, 0.32f), new Vector2(0f, 715f), new Vector2(940f, 60f));
            if (hearts01 >= 0f) Fill(card, new Vector2(0f, 668f), new Vector2(820f, 26f), hearts01, HeartPink);

            int n = Mathf.Max(1, tabs.Length);
            float w = 960f / n;
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                bool on = i == tab;
                Button b = Button(card, tabs[i], on ? new Color(0.86f, 0.5f, 0.42f) : new Color(0.93f, 0.85f, 0.76f),
                                  new Vector2(-480f + w * (i + 0.5f), 592f), new Vector2(w - 12f, 90f), n > 6 ? 26 : 30);   // 7 thẻ: chữ nhỏ lại cho vừa
                if (!on) b.GetComponentInChildren<Text>().color = Ink;
                else continue;
                b.onClick.AddListener(() => tabChosen?.Invoke(index));
            }

            // danh sách cuộn được (kéo lên / xuống)
            RectTransform view = Panel(card, "View", new Color(1f, 1f, 1f, 0.01f));   // gần trong suốt nhưng vẫn nhận kéo
            Place(view, new Vector2(0f, -105f), new Vector2(940f, 1250f));
            view.gameObject.AddComponent<RectMask2D>();
            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(view, false);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            float y = 0f;
            for (int i = 0; i < rows.Count; i++) y += Row(content, rows[i], y, i);
            content.sizeDelta = new Vector2(0f, Mathf.Max(y + 20f, 1250f));
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;

            Button close = Button(card, "Đóng", CancelColor, new Vector2(0f, -795f), new Vector2(480f, 100f), 44);
            close.onClick.AddListener(() =>
            {
                Close();
                closed?.Invoke();
            });
            _open = dim.gameObject;
        }

        /// <summary>Dựng 1 dòng ở độ sâu `top` (tính từ mép trên danh sách). Trả chiều cao dòng.</summary>
        private static float Row(RectTransform content, BookRow r, float top, int index)
        {
            bool button = !string.IsNullOrEmpty(r.Button);
            int size = r.Header ? 36 : 32;
            float textW = button ? 640f : 880f;
            float lines = Lines(r.Text, size, textW);
            float h = Mathf.Max(button ? 112f : 64f, lines * size * 1.22f + 30f) + (r.Fill >= 0f ? 26f : 0f);
            Color bg = r.Header ? new Color(0.95f, 0.86f, 0.76f, 1f) : index % 2 == 0 ? new Color(1f, 1f, 1f, 0.55f) : new Color(1f, 1f, 1f, 0.2f);
            RectTransform row = Panel(content, "Row", bg);
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(0.5f, 1f);
            row.anchoredPosition = new Vector2(0f, -top);
            row.sizeDelta = new Vector2(0f, h - 6f);
            float textY = r.Fill >= 0f ? 12f : 0f;
            Text t = Label(row, r.Text, size, r.Header ? FontStyle.Bold : FontStyle.Normal,
                           r.Dim ? new Color(0.55f, 0.5f, 0.48f) : Ink, new Vector2(-470f + 20f + textW * 0.5f, textY), new Vector2(textW, h - 10f));
            t.alignment = TextAnchor.MiddleLeft;
            RectTransform rt = (RectTransform)t.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            if (r.Fill >= 0f) Fill(row, new Vector2(-470f + 20f + textW * 0.5f, -h * 0.5f + 22f), new Vector2(textW, 14f), r.Fill, HeartPink);
            if (!button) return h;
            Button b = Button(row, r.Button, r.Enabled ? new Color(0.36f, 0.62f, 0.85f) : DisabledColor, new Vector2(345f, 0f), new Vector2(230f, 88f), 32);
            b.interactable = r.Enabled;
            if (!r.Enabled)
            {
                b.GetComponentInChildren<Text>().color = new Color(0.42f, 0.42f, 0.44f);
                return h;
            }
            Action act = r.Pressed;
            b.onClick.AddListener(() => act?.Invoke());
            return h;
        }

        /// <summary>Ước số dòng chữ sẽ chiếm (chữ Việt trung bình ~0,5 cỡ chữ mỗi ký tự).</summary>
        private static float Lines(string text, int size, float width)
        {
            if (string.IsNullOrEmpty(text)) return 1f;
            float perLine = Mathf.Max(8f, width / (size * 0.52f));
            float lines = 0f;
            foreach (string part in text.Split('\n')) lines += Mathf.Max(1f, Mathf.Ceil(part.Length / perLine));
            return lines;
        }

        private static void Fill(Transform parent, Vector2 pos, Vector2 size, float v, Color color)
        {
            RectTransform bg = Panel(parent, "Bar", new Color(0f, 0f, 0f, 0.12f));
            Place(bg, pos, size);
            bg.GetComponent<Image>().raycastTarget = false;
            RectTransform f = Panel(bg, "Fill", color);
            f.anchorMin = Vector2.zero;
            f.anchorMax = Vector2.one;
            f.offsetMin = f.offsetMax = Vector2.zero;
            f.pivot = new Vector2(0f, 0.5f);
            f.localScale = new Vector3(Mathf.Clamp01(v), 1f, 1f);
            f.GetComponent<Image>().raycastTarget = false;
        }

        /// <summary>
        /// Lớp phủ dạy trò (Phase 12.2): dải trên (tên trò + cách dạy), dải dưới (chuỗi mũi tên to, dòng trạng thái, số lần đúng,
        /// các nút). Giữa màn để trống cho thấy bé. Vuốt bất kỳ đâu (ngoài nút) = 1 mũi tên → <see cref="LessonView.Swiped"/>.
        /// Không tự đóng khi bấm nút: bên gọi tự <see cref="Close"/>.
        /// </summary>
        public static LessonView ShowLesson(string title, string help, string[] arrows, string[] buttons, Action<int> pressed)
        {
            Close();
            var view = new LessonView();
            RectTransform root = Panel(Root, "Lesson", new Color(0f, 0f, 0f, 0f));   // trong suốt: thấy bé ở giữa
            Stretch(root);
            Sfx.Play(SoundId.UiOpen, 0.3f);
            RectTransform top = Panel(root, "Top", new Color(0.1f, 0.08f, 0.12f, 0.72f));
            top.anchorMin = new Vector2(0f, 1f);
            top.anchorMax = new Vector2(1f, 1f);
            top.pivot = new Vector2(0.5f, 1f);
            top.anchoredPosition = Vector2.zero;
            top.sizeDelta = new Vector2(0f, 300f);
            Anchor(Label(top, title, 56, FontStyle.Bold, Color.white, Vector2.zero, new Vector2(1000f, 90f)), new Vector2(0.5f, 1f), new Vector2(0f, -70f));
            Anchor(Label(top, help, 34, FontStyle.Normal, new Color(0.9f, 0.88f, 0.92f), Vector2.zero, new Vector2(1000f, 130f)),
                   new Vector2(0.5f, 1f), new Vector2(0f, -195f));

            RectTransform bottom = Panel(root, "Bottom", new Color(0.1f, 0.08f, 0.12f, 0.72f));
            bottom.anchorMin = new Vector2(0f, 0f);
            bottom.anchorMax = new Vector2(1f, 0f);
            bottom.pivot = new Vector2(0.5f, 0f);
            bottom.anchoredPosition = Vector2.zero;
            bottom.sizeDelta = new Vector2(0f, 640f);
            view.ArrowRow = Panel(bottom, "Arrows", new Color(0f, 0f, 0f, 0f));
            view.ArrowRow.anchorMin = view.ArrowRow.anchorMax = new Vector2(0.5f, 1f);
            view.ArrowRow.anchoredPosition = new Vector2(0f, -110f);
            view.ArrowRow.sizeDelta = new Vector2(1000f, 170f);
            view.ArrowRow.GetComponent<Image>().raycastTarget = false;
            float step = Mathf.Min(200f, 900f / Mathf.Max(1, arrows.Length));
            for (int i = 0; i < arrows.Length; i++)
            {
                Text a = Label(view.ArrowRow, arrows[i], 150, FontStyle.Bold, new Color(1f, 1f, 1f, 0.85f),
                               new Vector2((i - (arrows.Length - 1) * 0.5f) * step, 0f), new Vector2(step, 170f));
                view.Arrows.Add(a);
            }
            view.Status = Label(bottom, "", 36, FontStyle.Bold, new Color(1f, 0.92f, 0.55f), Vector2.zero, new Vector2(1000f, 100f));
            Anchor(view.Status, new Vector2(0.5f, 1f), new Vector2(0f, -250f));
            view.Count = Label(bottom, "", 32, FontStyle.Normal, new Color(0.88f, 0.88f, 0.92f), Vector2.zero, new Vector2(1000f, 60f));
            Anchor(view.Count, new Vector2(0.5f, 1f), new Vector2(0f, -330f));
            var buttonRects = new List<RectTransform>();
            int n = buttons?.Length ?? 0;
            float bw = n <= 1 ? 480f : 440f;
            for (int i = 0; i < n; i++)
            {
                int index = i;
                Color c = i == n - 1 ? new Color(0.42f, 0.42f, 0.48f) : ChoiceColors[i % ChoiceColors.Length];
                float x = n <= 1 ? 0f : (i - (n - 1) * 0.5f) * (bw + 30f);
                Button b = Button(bottom, buttons[i], c, Vector2.zero, new Vector2(bw, 110f), 40);
                RectTransform br = (RectTransform)b.transform;
                br.anchorMin = br.anchorMax = new Vector2(0.5f, 0f);
                br.anchoredPosition = new Vector2(x, 110f);
                buttonRects.Add(br);
                b.onClick.AddListener(() => pressed?.Invoke(index));
            }

            // đọc vuốt: chạm xuống ghi điểm đầu, nhấc tay thì xét hướng (bỏ qua chạm trúng nút)
            IPointerInput input = new LegacyPointerInput();
            float dpi = Screen.dpi > 0 ? Mathf.Max(1f, Screen.dpi / 160f) : 1f;
            float minSwipe = 55f * dpi;
            bool tracking = false;
            Vector2 start = Vector2.zero;
            GameObject self = root.gameObject;
            Vector2 rowRest = view.ArrowRow.anchoredPosition;
            self.AddComponent<UiTicker>().Tick = () =>
            {
                if (_open != self) return;
                PointerSample s = input.Read();
                if (s.Phase == PointerPhase.Began)
                {
                    tracking = true;
                    foreach (RectTransform br in buttonRects)
                        if (RectTransformUtility.RectangleContainsScreenPoint(br, s.Position, null)) tracking = false;
                    start = s.Position;
                }
                else if (s.Phase == PointerPhase.Ended && tracking)
                {
                    tracking = false;
                    Vector2 d = s.Position - start;
                    TrickArrow? a = TrickGestures.Classify(d.x, d.y, minSwipe);
                    if (a.HasValue) view.Swiped?.Invoke(a.Value);
                }
                view.Shake = Mathf.Max(0f, view.Shake - Time.unscaledDeltaTime);
                view.ArrowRow.anchoredPosition = rowRest + new Vector2(Mathf.Sin(view.Shake * 60f) * 24f * view.Shake / 0.35f, 0f);
            };
            _open = self;
            return view;
        }

        private static void Anchor(Text t, Vector2 anchor, Vector2 pos)
        {
            var rt = (RectTransform)t.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
        }
    }
}
