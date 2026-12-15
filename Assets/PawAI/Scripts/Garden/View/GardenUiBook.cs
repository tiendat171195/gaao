using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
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

        /// <summary>Mốc 6: dòng tranh vẽ (trang nhật ký bé chưa viết chữ). Text có thể rỗng.</summary>
        public List<DiaryStamp> Stamps;
        public int Mood = -1;

        public static BookRow Head(string text) => new BookRow { Text = text, Header = true };

        public static BookRow Picture(List<DiaryStamp> stamps, int mood) => new BookRow { Text = "", Stamps = stamps, Mood = mood };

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
        /// 1 trang nhật ký (Phase 13.2): bong bóng BÁO trên giấy kem, tiêu đề + dòng phụ (ngày, trời) + đoạn văn. Tự tắt khi đủ thời gian đọc
        /// (tối đa ~22 giây), chạm để tắt sớm; đọc lại trong sổ tay ▸ Nhật ký.
        /// </summary>
        public static void ShowPage(string title, string subtitle, string body) =>
            Notice(new NoticeReq
            {
                Title = title, Sub = subtitle, Body = body, Icon = UiIcon.Book, Style = UiStyle.Grape,
                Paper = new Color(1f, 0.985f, 0.95f), MaxBody = 820f,
            });

        /// <summary>
        /// Mốc 6: trang nhật ký tranh vẽ (bé chưa có bộ não LLM nên chưa biết viết chữ): mỗi việc trong ngày 1 hình, mặt bé hôm đó
        /// + dấu chân ký tên ở góc. Không có chữ do game viết sẵn.
        /// </summary>
        public static void ShowPicturePage(string title, string subtitle, List<DiaryStamp> stamps, int mood) =>
            Notice(new NoticeReq
            {
                Title = title, Sub = subtitle, Icon = UiIcon.Book, Style = UiStyle.Grape, Paper = new Color(1f, 0.985f, 0.95f), MaxBody = 820f,
                Stamps = stamps, Mood = mood,
            });

        /// <summary>
        /// Sổ tay của bé (Phase 12): tiêu đề + dòng phụ + thanh tim, hàng thẻ (viên thuốc, thẻ đang chọn màu cam),
        /// danh sách cuộn được của thẻ đang chọn (mỗi dòng bo góc, có thể có 1 nút), nút Đóng. Chạm thẻ khác = `tabChosen` (bên gọi dựng lại sổ).
        /// </summary>
        public static void ShowBook(string title, string subtitle, float hearts01, string[] tabs, int tab, List<BookRow> rows,
                                    Action<int> tabChosen, Action closed = null)
        {
            RectTransform area = Bubble("Book");   // bong bóng chờ dưới màn (thấp hơn bản cũ 1760 để vẫn thấy bé ở trên)
            if (area == null) return;
            RectTransform card = BubbleCard(area, new Vector2(1010f, 1220f));
            Badge(card, UiIcon.Book, UiStyle.Coral);
            Box(Ui.Fit(Ui.Label(card, title, 52, UiTheme.Ink, TextAnchor.MiddleCenter, true), 28), new Vector2(0f, 530f), new Vector2(920f, 84f));
            Box(Ui.Fit(Ui.Label(card, subtitle, 32, UiTheme.InkSoft), 20), new Vector2(0f, 468f), new Vector2(920f, 52f));
            if (hearts01 >= 0f)
            {
                Image heart = Ui.Icon(card, UiIcon.Heart, UiTheme.HeartPink, 46f);
                Ui.Place(heart.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-418f, 418f), new Vector2(46f, 46f));
                UiBar bar = Ui.Bar(card, new Vector2(800f, 30f), UiTheme.HeartPink);
                Ui.Place((RectTransform)bar.transform, new Vector2(0.5f, 0.5f), new Vector2(26f, 418f), new Vector2(800f, 30f));
                bar.Set(hearts01, true);
            }

            // hàng thẻ: viên thuốc nằm trong rãnh chung
            int n = Mathf.Max(1, tabs.Length);
            Image track = Ui.Rounded(card, UiTheme.PaperDeep, 46f, "Tabs");
            Ui.Place(track.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 340f), new Vector2(960f, 104f));
            float w = 948f / n;
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                bool on = i == tab;
                Button b = Btn(card, tabs[i], on ? UiStyle.Coral : UiStyle.Light, new Vector2(-474f + w * (i + 0.5f), 344f), new Vector2(w - 10f, 88f),
                               n > 6 ? 24 : n > 4 ? 28 : 32);
                if (on) continue;
                b.onClick.AddListener(() => tabChosen?.Invoke(index));
            }

            // danh sách cuộn được (kéo lên / xuống)
            float viewH = 740f;
            RectTransform content = ScrollBox(card, new Vector2(0f, -100f), new Vector2(960f, viewH), 0f);
            float y = 8f;
            for (int i = 0; i < rows.Count; i++) y += Row(content, rows[i], y, i);
            content.sizeDelta = new Vector2(0f, Mathf.Max(y + 24f, viewH));

            Button close = Btn(card, "Đóng", UiStyle.Light, new Vector2(0f, -540f), new Vector2(460f, 104f), 40);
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
            float h = Mathf.Max(button ? 124f : r.Stamps != null ? 124f : 76f, lines * size * 1.25f + 36f) + (r.Fill >= 0f ? 30f : 0f);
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
            if (r.Stamps != null)   // tranh vẽ: hàng hình nhỏ thay cho chữ
            {
                int n = Mathf.Min(r.Stamps.Count, 7);
                for (int i = 0; i < n; i++) DiaryArt.Stamp(row, r.Stamps[i], new Vector2(-370f + i * 112f, 0f), i, 0.78f, true);
                if (r.Mood >= 0) DiaryArt.Sign(row, (VoiceMood)r.Mood, new Vector2(-60f, 0f), 0.7f, true);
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
            var view = new LessonView();
            RectTransform safe = Mode("Lesson", 0f);   // trong suốt: thấy bé ở giữa; tự đọc vuốt khắp màn nên vườn bỏ qua chạm
            if (safe == null) return view;
            RectTransform layer = (RectTransform)safe.parent;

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

    /// <summary>Mốc 6: cách vẽ từng hình trong trang nhật ký tranh (icon + màu bút chì), mặt bé và dấu chân ký tên.</summary>
    internal static class DiaryArt
    {
        public static UiIcon Icon(DiaryMark m)
        {
            switch (m)
            {
                case DiaryMark.Fed: return UiIcon.Bag;
                case DiaryMark.Fruit: return UiIcon.Apple;
                case DiaryMark.Dish: return UiIcon.Flame;
                case DiaryMark.Bath:
                case DiaryMark.Rain: return UiIcon.Drop;
                case DiaryMark.Cuddle:
                case DiaryMark.LevelUp: return UiIcon.Heart;
                case DiaryMark.Sleep: return UiIcon.Moon;
                case DiaryMark.Play: return UiIcon.Ball;
                case DiaryMark.Walk: return UiIcon.Compass;
                case DiaryMark.Trick: return UiIcon.Star;
                case DiaryMark.Learned: return UiIcon.Book;
                case DiaryMark.Wish:
                case DiaryMark.Rainbow:
                case DiaryMark.Birthday: return UiIcon.Sparkle;
                case DiaryMark.Gift: return UiIcon.Gift;
                case DiaryMark.Treasure: return UiIcon.Coin;
                case DiaryMark.Win: return UiIcon.Trophy;
                case DiaryMark.Sun: return UiIcon.Sun;
                case DiaryMark.Greeted: return UiIcon.Home;
                case DiaryMark.Talk: return UiIcon.Chat;
                case DiaryMark.Hunt: return UiIcon.Sword;
                case DiaryMark.Waited: return UiIcon.Clock;
                default: return UiIcon.Paw;
            }
        }

        public static Color Tint(DiaryMark m)
        {
            switch (m)
            {
                case DiaryMark.Fed: return Prim.Hex("#E0A15A");
                case DiaryMark.Fruit: return Prim.Hex("#F0605D");
                case DiaryMark.Dish: return Prim.Hex("#FF8A5B");
                case DiaryMark.Bath: return Prim.Hex("#5DB8E8");
                case DiaryMark.Rain: return Prim.Hex("#7F98B5");
                case DiaryMark.Cuddle: return Prim.Hex("#FF6F91");
                case DiaryMark.LevelUp: return Prim.Hex("#F5B83D");
                case DiaryMark.Sleep: return Prim.Hex("#8E7CC3");
                case DiaryMark.Play: return Prim.Hex("#F28C38");
                case DiaryMark.Walk: return Prim.Hex("#6BBF59");
                case DiaryMark.Trick:
                case DiaryMark.Treasure:
                case DiaryMark.Win:
                case DiaryMark.Sun: return Prim.Hex("#F5B83D");
                case DiaryMark.Rainbow: return Prim.Hex("#B57BE8");
                case DiaryMark.Birthday: return Prim.Hex("#FF8FB8");
                case DiaryMark.Talk: return Prim.Hex("#4FB3A9");
                case DiaryMark.Hunt: return Prim.Hex("#9A6B4F");
                case DiaryMark.Waited: return Prim.Hex("#9AA3AE");
                default: return Prim.Hex("#8C7B6B");
            }
        }

        /// <summary>1 hình: icon màu bút chì, vẽ chồng Count lần (lệch nhẹ), nghiêng như bé dán tay.</summary>
        public static void Stamp(RectTransform parent, DiaryStamp s, Vector2 pos, int seed, float scale = 1f, bool middleLeft = false)
        {
            var m = (DiaryMark)s.Mark;
            RectTransform cell = Ui.Node(parent, "Stamp");
            Vector2 anchor = middleLeft ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 1f);
            Ui.Place(cell, anchor, pos, new Vector2(120f, 120f) * scale);
            cell.localRotation = Quaternion.Euler(0f, 0f, (seed * 37 % 11 - 5) * 1.4f);
            Image back = Ui.Rounded(cell, new Color(1f, 1f, 1f, 0.75f), 30f * scale, "Paper");
            Ui.Stretch(back.rectTransform);
            int n = Mathf.Clamp(s.Count, 1, 3);
            Color c = Tint(m);
            for (int k = n - 1; k >= 0; k--)
            {
                Image ic = Ui.Icon(cell, Icon(m), new Color(c.r, c.g, c.b, k == 0 ? 1f : 0.55f), 74f * scale);
                Ui.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(k * 14f, -k * 10f) * scale, new Vector2(74f, 74f) * scale);
            }
        }

        /// <summary>Mặt bé hôm đó (dấu cảm xúc) + dấu chân ký tên.</summary>
        public static void Sign(RectTransform parent, VoiceMood mood, Vector2 pos, float scale = 1f, bool middleRight = false)
        {
            Vector2 anchor = middleRight ? new Vector2(1f, 0.5f) : new Vector2(1f, 0f);
            Image paw = Ui.Icon(parent, UiIcon.Paw, Prim.Hex("#8C7B6B"), 62f * scale);
            Ui.Place(paw.rectTransform, anchor, pos, new Vector2(62f, 62f) * scale);
            paw.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -14f);
            Text face = Ui.Label(parent, PetVoices.Glyph(mood), (int)(40 * scale), Prim.Hex("#8C7B6B"), TextAnchor.MiddleCenter, true);
            Ui.Place(face.rectTransform, anchor, pos + new Vector2(-70f, 0f) * scale, new Vector2(110f, 62f) * scale);
        }
    }
}
