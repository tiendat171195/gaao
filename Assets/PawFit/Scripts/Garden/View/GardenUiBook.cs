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
        internal readonly List<Image> Tiles = new List<Image>();
        internal readonly List<Text> Arrows = new List<Text>();
        internal Text Status, Count;
        internal float Shake;

        /// <summary>Người chơi vừa vuốt 1 mũi tên (lên / xuống / trái / phải) trên màn hình.</summary>
        public Action<TrickArrow> Swiped;

        public bool IsOpen => ArrowRow != null;

        /// <summary>Đã vuốt đúng `done` mũi tên đầu (ô xanh lá); `wrong` = vừa vuốt sai (lắc + ô đỏ).</summary>
        public void Progress(int done, bool wrong)
        {
            for (int i = 0; i < Tiles.Count; i++)
                Tiles[i].color = UiTheme.Main(i < done ? UiStyle.Mint : UiStyle.Glass);
            if (!wrong) return;
            Shake = 0.35f;
            foreach (Image t in Tiles) t.color = UiTheme.Main(UiStyle.Rose);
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
        /// <summary>
        /// 1 trang giấy viết tay (Phase 13.2: nhật ký của bé): tiêu đề + dòng phụ (ngày, trời) + đoạn văn dài canh trái trên giấy kẻ dòng,
        /// gạch lề đỏ như vở học trò. Chạm ra ngoài hoặc bấm Gấp sổ để đóng.
        /// </summary>
        public static void ShowPage(string title, string subtitle, string body)
        {
            RectTransform area = Modal("Page", true);
            RectTransform card = Ui.Card(area, new Vector2(940f, 1420f), UiTheme.Paper);
            Center(card, new Vector2(0f, -10f));
            for (int i = 0; i < 18; i++)   // giấy kẻ dòng
            {
                Image line = Ui.Img(card, null, new Color(0.55f, 0.68f, 0.86f, 0.28f), "Rule");
                Ui.Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 430f - i * 56f), new Vector2(860f, 3f));
            }
            Image margin = Ui.Img(card, null, new Color(0.93f, 0.45f, 0.48f, 0.55f), "Margin");
            Ui.Place(margin.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-372f, -40f), new Vector2(4f, 1180f));
            Badge(card, UiIcon.Book, UiStyle.Grape);
            Box(Ui.Fit(Ui.Label(card, title, 52, UiTheme.Ink, TextAnchor.MiddleCenter, true), 28), new Vector2(0f, 590f), new Vector2(860f, 84f));
            Box(Ui.Fit(Ui.Label(card, subtitle, 32, UiTheme.InkSoft), 20), new Vector2(0f, 522f), new Vector2(860f, 50f));
            Text t = Ui.Label(card, body, 38, UiTheme.Ink, TextAnchor.UpperLeft);
            Box(t, new Vector2(30f, -50f), new Vector2(740f, 1060f));
            t.lineSpacing = 1.1f;
            t.resizeTextForBestFit = true;   // trang dài: chữ nhỏ lại cho vừa trang
            t.resizeTextMinSize = 26;
            t.resizeTextMaxSize = 38;
            Btn(card, "Gấp sổ", UiStyle.Grape, new Vector2(0f, -640f), new Vector2(380f, 100f), 38, UiIcon.Book).onClick.AddListener(Close);
        }

        /// <summary>
        /// Sổ tay của bé (Phase 12): tiêu đề + dòng phụ + thanh tim, hàng thẻ (viên thuốc, thẻ đang chọn màu cam),
        /// danh sách cuộn được của thẻ đang chọn (mỗi dòng bo góc, có thể có 1 nút), nút Đóng. Chạm thẻ khác = `tabChosen` (bên gọi dựng lại sổ).
        /// </summary>
        public static void ShowBook(string title, string subtitle, float hearts01, string[] tabs, int tab, List<BookRow> rows,
                                    Action<int> tabChosen, Action closed = null)
        {
            RectTransform area = Modal("Book", false);
            RectTransform card = Ui.Card(area, new Vector2(1010f, 1760f), UiTheme.Paper);
            Center(card, new Vector2(0f, -20f));
            Badge(card, UiIcon.Book, UiStyle.Coral);
            Box(Ui.Fit(Ui.Label(card, title, 52, UiTheme.Ink, TextAnchor.MiddleCenter, true), 28), new Vector2(0f, 770f), new Vector2(920f, 84f));
            Box(Ui.Fit(Ui.Label(card, subtitle, 32, UiTheme.InkSoft), 20), new Vector2(0f, 706f), new Vector2(920f, 52f));
            if (hearts01 >= 0f)
            {
                Image heart = Ui.Icon(card, UiIcon.Heart, UiTheme.HeartPink, 46f);
                Ui.Place(heart.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-418f, 656f), new Vector2(46f, 46f));
                UiBar bar = Ui.Bar(card, new Vector2(800f, 30f), UiTheme.HeartPink);
                Ui.Place((RectTransform)bar.transform, new Vector2(0.5f, 0.5f), new Vector2(26f, 656f), new Vector2(800f, 30f));
                bar.Set(hearts01, true);
            }

            // hàng thẻ: viên thuốc nằm trong rãnh chung
            int n = Mathf.Max(1, tabs.Length);
            Image track = Ui.Rounded(card, UiTheme.PaperDeep, 46f, "Tabs");
            Ui.Place(track.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 576f), new Vector2(960f, 104f));
            float w = 948f / n;
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                bool on = i == tab;
                Button b = Btn(card, tabs[i], on ? UiStyle.Coral : UiStyle.Light, new Vector2(-474f + w * (i + 0.5f), 580f), new Vector2(w - 10f, 88f),
                               n > 6 ? 24 : n > 4 ? 28 : 32);
                if (on) continue;
                b.onClick.AddListener(() => tabChosen?.Invoke(index));
            }

            // danh sách cuộn được (kéo lên / xuống)
            float viewH = 1240f;
            RectTransform content = ScrollBox(card, new Vector2(0f, -110f), new Vector2(960f, viewH), 0f);
            float y = 8f;
            for (int i = 0; i < rows.Count; i++) y += Row(content, rows[i], y, i);
            content.sizeDelta = new Vector2(0f, Mathf.Max(y + 24f, viewH));

            Button close = Btn(card, "Đóng", UiStyle.Light, new Vector2(0f, -810f), new Vector2(460f, 104f), 40);
            close.onClick.AddListener(() =>
            {
                Close();
                closed?.Invoke();
            });
        }

        /// <summary>Dựng 1 dòng ở độ sâu `top` (tính từ mép trên danh sách). Trả chiều cao dòng (kể cả khoảng cách).</summary>
        private static float Row(RectTransform content, BookRow r, float top, int index)
        {
            bool button = !string.IsNullOrEmpty(r.Button);
            int size = r.Header ? 36 : 32;
            float textW = button ? 640f : 870f;
            float lines = Lines(r.Text, size, textW);
            float h = Mathf.Max(button ? 124f : 76f, lines * size * 1.25f + 36f) + (r.Fill >= 0f ? 30f : 0f);
            RectTransform row = Ui.Node(content, "Row");
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(0.5f, 1f);
            row.anchoredPosition = new Vector2(0f, -top);
            row.sizeDelta = new Vector2(-20f, h);
            if (r.Header)
            {
                Image accent = Ui.Rounded(row, UiTheme.Main(UiStyle.Coral), 6f, "Accent");
                accent.rectTransform.anchorMin = new Vector2(0f, 0.2f);
                accent.rectTransform.anchorMax = new Vector2(0f, 0.8f);
                accent.rectTransform.pivot = new Vector2(0f, 0.5f);
                accent.rectTransform.sizeDelta = new Vector2(10f, 0f);
                accent.rectTransform.anchoredPosition = new Vector2(6f, 0f);
            }
            else
            {
                Image back = Ui.Rounded(row, r.Dim ? new Color(1f, 1f, 1f, 0.45f) : Color.white, 26f, "Back");
                Ui.Stretch(back.rectTransform);
                if (!r.Dim)
                {
                    Image edge = Ui.Rounded(row, UiTheme.Line, 26f, "Edge");   // mép dưới đậm nhẹ = thẻ nổi
                    Ui.Stretch(edge.rectTransform, 0f, -4f, 0f, 4f);
                    edge.transform.SetAsFirstSibling();
                }
            }
            float textY = r.Fill >= 0f ? 14f : 0f;
            Text t = Ui.Label(row, r.Text, size, r.Dim ? new Color(UiTheme.InkSoft.r, UiTheme.InkSoft.g, UiTheme.InkSoft.b, 0.8f) : UiTheme.Ink,
                              TextAnchor.MiddleLeft, r.Header);
            t.lineSpacing = 1.05f;
            RectTransform rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(r.Header ? 30f : 28f, textY);
            rt.sizeDelta = new Vector2(textW, h - 14f);
            if (r.Fill >= 0f)
            {
                UiBar bar = Ui.Bar(row, new Vector2(textW, 18f), UiTheme.HeartPink, new Color(0f, 0f, 0f, 0.1f));
                var br = (RectTransform)bar.transform;
                br.anchorMin = br.anchorMax = new Vector2(0f, 0f);
                br.pivot = new Vector2(0f, 0f);
                br.anchoredPosition = new Vector2(28f, 16f);
                bar.Set(r.Fill, true);
            }
            if (button)
            {
                Button b = Ui.Button(row, r.Button, UiStyle.Sky, new Vector2(230f, 92f), null, 30);
                var b2 = (RectTransform)b.transform;
                b2.anchorMin = b2.anchorMax = new Vector2(1f, 0.5f);
                b2.anchoredPosition = new Vector2(-136f, 0f);
                if (!r.Enabled) Ui.Restyle(b, UiStyle.Sky, false);
                else
                {
                    Action act = r.Pressed;
                    b.onClick.AddListener(() => act?.Invoke());
                }
            }
            return h + 14f;
        }

        /// <summary>
        /// Lớp phủ dạy trò (Phase 12.2): dải trên (tên trò + cách dạy), dải dưới (chuỗi ô mũi tên to, dòng trạng thái, số lần đúng,
        /// các nút). Giữa màn để trống cho thấy bé. Vuốt bất kỳ đâu (ngoài nút) = 1 mũi tên → <see cref="LessonView.Swiped"/>.
        /// Không tự đóng khi bấm nút: bên gọi tự <see cref="Close"/>.
        /// </summary>
        public static LessonView ShowLesson(string title, string help, string[] arrows, string[] buttons, Action<int> pressed)
        {
            Close();
            var view = new LessonView();
            Sfx.Play(SoundId.UiOpen, 0.3f);
            RectTransform layer = Ui.Node(Root, "Lesson");   // trong suốt: thấy bé ở giữa
            Ui.Stretch(layer);
            RectTransform safe = Ui.Node(layer, "Area");
            Ui.Stretch(safe);
            safe.gameObject.AddComponent<UiSafeArea>();
            _open = layer.gameObject;

            RectTransform top = Ui.Card(safe, new Vector2(1020f, 270f), new Color(0.13f, 0.1f, 0.2f, 0.82f), 44f, true, "Top");
            top.anchorMin = top.anchorMax = top.pivot = new Vector2(0.5f, 1f);
            top.anchoredPosition = new Vector2(0f, -24f);
            Image badge = Ui.Rounded(top, UiTheme.Main(UiStyle.Sun), 40f, "Badge");
            Ui.Place(badge.rectTransform, new Vector2(0f, 0.5f), new Vector2(84f, 0f), new Vector2(112f, 112f));
            Image star = Ui.Icon(badge.rectTransform, UiIcon.Star, Color.white, 70f);
            Ui.Place(star.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70f, 70f));
            Text tt = Ui.Fit(Ui.Label(top, title, 50, Color.white, TextAnchor.MiddleLeft, true), 28);
            Ui.Stretch(tt.rectTransform, 168f, 140f, 30f, 24f);
            Text th = Ui.Fit(Ui.Label(top, help, 31, new Color(0.9f, 0.88f, 0.96f), TextAnchor.UpperLeft), 20);
            Ui.Stretch(th.rectTransform, 168f, 20f, 30f, 128f);

            RectTransform bottom = Ui.Card(safe, new Vector2(1020f, 600f), new Color(0.13f, 0.1f, 0.2f, 0.82f), 44f, true, "Bottom");
            bottom.anchorMin = bottom.anchorMax = bottom.pivot = new Vector2(0.5f, 0f);
            bottom.anchoredPosition = new Vector2(0f, 24f);
            view.ArrowRow = Ui.Node(bottom, "Arrows");
            Ui.Place(view.ArrowRow, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(960f, 180f));
            float step = Mathf.Min(190f, 920f / Mathf.Max(1, arrows.Length));
            for (int i = 0; i < arrows.Length; i++)
            {
                Image tile = Ui.Rounded(view.ArrowRow, UiTheme.Main(UiStyle.Glass), 34f, "Tile");
                Ui.Place(tile.rectTransform, new Vector2(0.5f, 0.5f), new Vector2((i - (arrows.Length - 1) * 0.5f) * step, 0f), new Vector2(step - 18f, step - 18f));
                Text a = Ui.Label(tile.rectTransform, arrows[i], Mathf.RoundToInt(step * 0.62f), Color.white, TextAnchor.MiddleCenter, true);
                Ui.Stretch(a.rectTransform);
                view.Tiles.Add(tile);
                view.Arrows.Add(a);
            }
            view.Status = Ui.Fit(Ui.Label(bottom, "", 36, UiTheme.Gold, TextAnchor.MiddleCenter, true), 22);
            Ui.Place(view.Status.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -262f), new Vector2(960f, 70f));
            view.Count = Ui.Label(bottom, "", 31, new Color(0.88f, 0.88f, 0.94f));
            Ui.Place(view.Count.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -330f), new Vector2(960f, 50f));
            var buttonRects = new List<RectTransform>();
            int n = buttons?.Length ?? 0;
            float bw = n <= 1 ? 480f : 440f;
            for (int i = 0; i < n; i++)
            {
                int index = i;
                UiStyle style = i == n - 1 ? UiStyle.Light : UiTheme.Cycle[i % UiTheme.Cycle.Length];
                float x = n <= 1 ? 0f : (i - (n - 1) * 0.5f) * (bw + 30f);
                Button b = Ui.Button(bottom, buttons[i], style, new Vector2(bw, 112f), null, 38);
                RectTransform br = (RectTransform)b.transform;
                br.anchorMin = br.anchorMax = new Vector2(0.5f, 0f);
                br.anchoredPosition = new Vector2(x, 100f);
                buttonRects.Add(br);
                b.onClick.AddListener(() => pressed?.Invoke(index));
            }

            // đọc vuốt: chạm xuống ghi điểm đầu, nhấc tay thì xét hướng (bỏ qua chạm trúng nút)
            IPointerInput input = new LegacyPointerInput();
            float dpi = Screen.dpi > 0 ? Mathf.Max(1f, Screen.dpi / 160f) : 1f;
            float minSwipe = 55f * dpi;
            bool tracking = false;
            Vector2 start = Vector2.zero;
            GameObject self = layer.gameObject;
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
            return view;
        }
    }
}
