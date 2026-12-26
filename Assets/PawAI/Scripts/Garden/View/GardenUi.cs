using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Giao diện vườn dựng bằng code (uGUI, không cần prefab; Phase 18 làm lại theo bộ giao diện chung <see cref="Ui"/>):
    /// thẻ đặt tên, thẻ chữ, thẻ lựa chọn (nút kẹo), thẻ tự cập nhật (tìm trận, tải AI, quảng cáo), album ảnh, dòng báo nhanh (toast) ở trên,
    /// mẹo dạng bong bóng ở dưới.
    /// Dec 13 (Dat: "Đừng làm dạng dialog nữa. Chặn các tương tác thú, làm dạng bubble thôi. Phần nào cần xác nhận thì giữ chờ, không cần thì
    /// auto dismiss dạng thông báo"): không còn lớp tối phủ màn hình. Mọi thẻ là bong bóng, ngoài bong bóng vẫn chạm vào bé / vườn được.
    ///  - Bong bóng CHỜ (cần bấm: lựa chọn, đặt tên, đang tìm trận, sổ tay): nằm dưới màn (đặt tên nằm trên vì bàn phím), giữ tới khi bấm nút.
    ///    Mở bong bóng chờ khác thì cái cũ đóng (như bấm Thôi); riêng bong bóng "bắt buộc" (đặt tên, đang chuyển dữ liệu) không bị thay.
    ///  - Bong bóng BÁO (không cần xác nhận: thẻ chữ, album bia mộ, trang nhật ký, thẻ 1 nút "Được rồi"): nằm trên màn, tự tắt theo độ dài chữ,
    ///    chạm vào để tắt sớm; nhiều cái thì lần lượt.
    ///  - Riêng bảng luyện vẽ / dạy trò (đọc nét vẽ khắp màn) vẫn là chế độ riêng chặn vườn.
    /// </summary>
    public static partial class GardenUi
    {
        private static Canvas _canvas;
        private static RectTransform _safe;
        private static GameObject _open;
        private static bool _sticky, _capture, _openTop;
        private static GameObject _toast;
        private static GameObject _tip;

        /// <summary>Đang có bong bóng chờ người chơi bấm (vườn VẪN nhận chạm; dùng để khỏi bật thêm mẹo / lời thoại chồng lên).</summary>
        public static bool IsOpen => _open != null;

        /// <summary>Đang ở chế độ tự đọc chạm khắp màn (bảng luyện vẽ, dạy trò): vườn bỏ qua chạm.</summary>
        public static bool CapturesInput => _open != null && _capture;

        /// <summary>
        /// Hỏi tên thú mới (trứng vừa nở) — cũng dùng để gõ biệt danh / mã chuyển máy (đổi `placeholder`).
        /// `done` nhận chữ người chơi gõ (logic tự chuẩn hóa). required = bắt buộc (tên bé): không có nút Thôi, bong bóng khác không thay được;
        /// không bắt buộc (biệt danh, mã chuyển máy): có nút Thôi.
        /// </summary>
        public static void AskName(string title, Action<string> done, string placeholder = "Tên bé...", bool required = true)
        {
            RectTransform area = Bubble("NamePrompt", sticky: required, top: true);   // nằm trên: bàn phím che nửa dưới
            if (area == null) return;
            RectTransform card = BubbleCard(area, new Vector2(900f, 620f), top: true);
            Badge(card, UiIcon.Heart, UiStyle.Coral);
            Text t = Ui.Fit(Ui.Label(card, title, 52, UiTheme.Ink, TextAnchor.MiddleCenter, true), 28);
            Box(t, new Vector2(0f, 150f), new Vector2(800f, 150f));
            InputField input = Input(card, placeholder, new Vector2(0f, -10f), new Vector2(740f, 124f));
            Button ok = Btn(card, "Xong", UiStyle.Mint, new Vector2(required ? 0f : -150f, -190f), new Vector2(required ? 420f : 380f, 124f), 52, UiIcon.Check);
            if (!required) Btn(card, "Thôi", UiStyle.Light, new Vector2(220f, -190f), new Vector2(280f, 124f), 46).onClick.AddListener(Close);
            ok.onClick.AddListener(() =>
            {
                string name = input.text;
                Close();
                done?.Invoke(name);
            });
            input.ActivateInputField();   // điện thoại: bật bàn phím luôn
        }

        /// <summary>
        /// Ghi điều ước trước khi thả đèn trời (26/12, Dat). Thẻ nằm trên vì bàn phím che nửa dưới, không chặn vườn. Để trống cũng thả được (đèn trơn);
        /// nút X = thôi, đèn còn nguyên trong túi. `release` nhận chữ người chơi gõ (WishRules.Clean làm sạch lúc viết lên đèn).
        /// </summary>
        public static void AskWish(Action<string> release)
        {
            RectTransform area = Bubble("WishPrompt", top: true);
            if (area == null) return;
            RectTransform card = BubbleCard(area, new Vector2(900f, 640f), top: true);
            Head(card, "Điều ước của bạn", Close, UiIcon.Lantern);
            InputField input = Input(card, "Mong bé luôn khỏe mạnh...", new Vector2(0f, 62f), new Vector2(780f, 176f));
            input.characterLimit = WishRules.MaxChars;
            input.lineType = InputField.LineType.MultiLineSubmit;   // câu dài tự xuống dòng thứ hai, Enter chỉ đóng bàn phím
            input.textComponent.fontSize = 44;
            if (input.placeholder is Text hint) hint.fontSize = 40;
            Text left = Ui.Label(card, "", 28, UiTheme.InkSoft, TextAnchor.MiddleCenter);
            Box(left, new Vector2(0f, -62f), new Vector2(780f, 44f));
            void Count(string t)
            {
                int n = WishRules.Left(t);
                left.text = string.IsNullOrEmpty(t) ? "Chữ sẽ hiện trên đèn, để trống cũng thả được" : "Còn " + n + " chữ";
                left.color = n <= 8 ? UiTheme.HeartPink : UiTheme.InkSoft;
            }
            Count("");
            input.onValueChanged.AddListener(Count);
            Btn(card, "Thả đèn", UiStyle.Mint, new Vector2(0f, -184f), new Vector2(460f, 124f), 52, UiIcon.Flame).onClick.AddListener(() =>
            {
                string wish = input.text;
                Close();
                release?.Invoke(wish);
            });
            input.ActivateInputField();
        }

        /// <summary>
        /// Mốc 5: ô trò chuyện với bé. Bong bóng nằm trên (bàn phím che nửa dưới), vườn vẫn chạm được, không chặn bé. Gõ rồi Gửi
        /// (hoặc Enter): bé kêu ngay, có LLM thì vài giây sau trả lời. 4 dòng chat gần nhất tự cập nhật; `thinking` = bé đang nghĩ.
        /// </summary>
        public static void OpenChat(string petName, Func<IList<string>> lines, Func<bool> thinking, Action<string> send, IList<string> chips = null)
        {
            RectTransform area = Bubble("Chat", sticky: false, top: true);
            if (area == null) return;
            bool hasChips = chips != null && chips.Count > 0;
            float lift = hasChips ? 60f : 0f;   // hàng gợi ý nằm giữa đoạn chat và ô gõ: thẻ cao thêm
            RectTransform card = BubbleCard(area, new Vector2(940f, 600f + lift * 2f), top: true);
            Head(card, "Nói chuyện với " + petName, Close, UiIcon.Chat);
            Text log = Ui.Label(card, "", 31, UiTheme.InkSoft, TextAnchor.LowerLeft);
            log.lineSpacing = 1f;
            log.supportRichText = false;
            Box(log, new Vector2(0f, 38f + lift), new Vector2(840f, 262f));
            InputField input = Input(card, "Nói gì đó với " + petName + "...", new Vector2(-120f, -200f - lift), new Vector2(620f, 120f));
            input.characterLimit = ChatRules.MaxSaidChars;
            input.textComponent.alignment = TextAnchor.MiddleLeft;
            input.textComponent.fontSize = 38;
            input.textComponent.fontStyle = FontStyle.Normal;
            if (input.placeholder is Text hint)
            {
                hint.alignment = TextAnchor.MiddleLeft;
                hint.fontSize = 34;
            }
            Button go = Btn(card, "Gửi", UiStyle.Mint, new Vector2(320f, -200f - lift), new Vector2(220f, 120f), 44);
            Text left = Ui.Label(card, ChatRules.LeftText(""), 26, UiTheme.InkSoft, TextAnchor.MiddleRight);   // đếm chữ còn gõ được
            Box(left, new Vector2(-120f, -119f - lift), new Vector2(620f, 36f));
            input.onValueChanged.AddListener(t =>
            {
                left.text = ChatRules.LeftText(t);
                left.color = ChatRules.Left(t) <= ChatRules.LeftWarnAt ? UiTheme.HeartPink : UiTheme.InkSoft;
            });
            void Send()
            {
                string t = input.text;
                if (string.IsNullOrWhiteSpace(t)) return;
                input.text = "";
                send?.Invoke(t);
                input.ActivateInputField();
            }
            go.onClick.AddListener(Send);
            if (hasChips) ChipRow(card, chips, new Vector2(0f, -110f), new Vector2(860f, 96f), t => send?.Invoke(t));   // chạm là gửi như gõ
            input.onEndEdit.AddListener(_ =>
            {
                bool enter = UnityEngine.Input.GetKeyDown(KeyCode.Return) || UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter);
                bool done = input.touchScreenKeyboard != null && input.touchScreenKeyboard.status == TouchScreenKeyboard.Status.Done;
                if (enter || done) Send();
            });
            GameObject self = _open;
            card.gameObject.AddComponent<UiTicker>().Tick = () =>
            {
                if (_open != self) return;
                IList<string> l = lines?.Invoke();
                string text = l != null && l.Count > 0 ? string.Join("\n", l) : petName + " đang nghe bạn nói nè.";
                if (thinking != null && thinking()) text += "\n" + petName + ": ...";
                if (log.text != text) log.text = text;
            };
            input.ActivateInputField();
        }

        /// <summary>
        /// Thẻ có vài lựa chọn (vd chạm hình nộm: Huấn luyện / Đấu / Thôi; quầy hàng: các món + quảng cáo + Thôi).
        /// `enabled[i] == false` thì lựa chọn đó xám có ổ khóa, không bấm được (vd thiếu Coin).
        /// Bấm lựa chọn nào thì thẻ đóng rồi `chosen` nhận chỉ số lựa chọn đó. Nhiều quá thì danh sách cuộn được.
        /// `icons` (tùy chọn, cùng độ dài `options`): icon đầu mỗi hàng; không có thì tự đoán theo chữ (đoán không ra thì hàng không icon).
        ///
        /// 17/12 (Dat: "làm lại HUD style của các menu chọn, đẹp hơn"): bố cục kiểu bảng dưới (bottom sheet) của game nuôi thú gần đây —
        /// đầu thẻ = đĩa icon vàng + tiêu đề canh trái + nút X (thay hàng "Thôi / Đóng / Quay lại" ở cuối); mỗi lựa chọn là 1 hàng kính
        /// rộng hết thẻ: icon tròn, tên đậm, dòng phụ mờ (phần sau dấu " · "), mũi tên › bên phải. Các hàng cùng 1 màu giấy
        /// (Dat 25/12: tô màu lệch gây khó hiểu), chỉ hàng khóa mới xám. Đúng 2 lựa chọn (đồng ý / thôi): 2 nút nằm ngang, nút đồng ý màu lá.
        /// </summary>
        public static void ShowChoice(string title, string body, string[] options, Action<int> chosen, bool[] enabled = null, UiIcon[] icons = null)
        {
            int n = options.Length;
            if (n == 1 && chosen == null)   // 1 nút "Được rồi" không làm gì: chỉ là thông báo → bong bóng tự tắt
            {
                ShowCard(title, body);
                return;
            }
            bool On(int i) => enabled == null || i >= enabled.Length || enabled[i];
            int cancel = n > 1 && IsCancel(options[n - 1]) ? n - 1 : -1;
            bool pair = n == 2;                       // 2 nút nằm ngang
            int rows = pair ? 0 : (cancel >= 0 ? n - 1 : n);
            bool many = rows > 4;
            const float W = 960f, Pad = 44f;
            float rowH = many ? 104f : 120f, gap = 14f, step = rowH + gap;
            float bodyW = W - Pad * 2f;
            float bodyH = string.IsNullOrEmpty(body) ? 0f : Mathf.Clamp(Lines(body, 32, bodyW) * 32f * 1.36f + 10f, 44f, 360f);
            float head = HeadH + (bodyH > 0f ? bodyH + 18f : 0f);
            float listH = pair ? 124f : rows * step - gap;
            float maxList = Mathf.Max(2.5f * step, 820f - bodyH);   // bong bóng thấp: chừa chỗ thấy bé ở trên
            bool scroll = !pair && listH > maxList;
            float shownList = scroll ? maxList : listH;
            float h = head + shownList + Pad, top = h * 0.5f;

            RectTransform area = Bubble("Choice", sticky: n == 1);   // 1 nút có việc (vd Đóng game) = bắt buộc bấm
            if (area == null) return;
            RectTransform card = BubbleCard(area, new Vector2(W, h));

            void Pick(int index)
            {
                Close();
                chosen?.Invoke(index);
            }

            Head(card, title, cancel >= 0 ? () => Pick(cancel) : (Action)null);
            if (bodyH > 0f)
            {
                Text b = Ui.Label(card, body, 32, UiTheme.InkSoft, TextAnchor.UpperLeft);
                b.lineSpacing = 1f;
                Box(b, new Vector2(0f, top - HeadH - bodyH * 0.5f), new Vector2(bodyW, bodyH));
            }

            float listTop = top - head;
            if (pair)   // 2 nút ngang: chính (lá) bên trái, phụ (giấy) bên phải
            {
                float bw = (bodyW - 20f) * 0.5f;
                for (int i = 0; i < 2; i++)
                {
                    int index = i;
                    UiStyle style = i == 0 ? UiStyle.Mint : UiStyle.Light;
                    Button btn = Btn(card, options[i], style, new Vector2((i == 0 ? -1f : 1f) * (bw + 20f) * 0.5f, listTop - 62f), new Vector2(bw, 118f), 40,
                                     icons != null && i < icons.Length ? icons[i] : (UiIcon?)null);
                    if (!On(i))
                    {
                        Ui.Restyle(btn, style, false);
                        continue;
                    }
                    btn.onClick.AddListener(() => Pick(index));
                }
                return;
            }

            Transform list = card;
            float y0 = listTop - rowH * 0.5f;
            if (scroll)   // nhiều lựa chọn: danh sách cuộn trong khung
            {
                RectTransform content = ScrollBox(card, new Vector2(0f, listTop - shownList * 0.5f), new Vector2(bodyW + 16f, shownList), listH);
                list = content;
                y0 = -rowH * 0.5f;
            }
            int row = 0;
            for (int i = 0; i < n; i++)
            {
                if (i == cancel) continue;
                int index = i;
                UiIcon? icon = icons != null && i < icons.Length ? icons[i] : RowIcon(options[i]);
                Button btn = ChoiceRow(list, options[i], icon, rows == 1 && n > 1 && On(i), On(i), new Vector2(0f, y0 - row * step), new Vector2(bodyW, rowH));
                if (scroll) Anchor(btn.transform, new Vector2(0.5f, 1f));
                row++;
                if (On(i)) btn.onClick.AddListener(() => Pick(index));
            }
        }

        /// <summary>
        /// Thẻ chọn dạng ô vuông 2 cột (17/12, khay đồ ăn: Dat "bấm vào chọn fill món gì, chứ không kéo thả nữa, khó chọn"):
        /// mỗi ô = icon to trong đĩa + tên đậm + 2 dòng mô tả. Mọi ô cùng 1 màu giấy; ô `highlight` chỉ có thêm nhãn nhỏ `highlightTag` (vd "Bé đang khát").
        /// Đầu thẻ giống <see cref="ShowChoice"/> (đĩa icon + tiêu đề + nút X). Chọn ô thì thẻ đóng rồi `chosen` nhận chỉ số; bấm X: -1.
        /// </summary>
        public static void ShowTiles(string title, string body, string[] names, string[] subs, UiIcon[] icons, Action<int> chosen,
                                     int highlight = -1, string highlightTag = null, int split = -1, string splitTitle = null)
        {
            int n = names.Length;
            int cols = n > 6 ? 3 : 2;   // nhiều món: 3 cột, icon nằm trên chữ
            bool tall = cols == 3;
            const float W = 960f, Pad = 44f, Gap = 22f, SplitH = 62f;
            float TileH = tall ? 256f : 244f;
            bool cut = split > 0 && split < n;   // nhóm thứ 2 (từ ô `split`) nằm dưới 1 dòng tên nhóm
            int first = cut ? split : n;
            float bodyW = W - Pad * 2f;
            float bodyH = string.IsNullOrEmpty(body) ? 0f : Mathf.Clamp(Lines(body, 32, bodyW) * 32f * 1.36f + 10f, 44f, 300f);
            float head = HeadH + (bodyH > 0f ? bodyH + 18f : 0f);
            int upper = (first + cols - 1) / cols, lines = upper + (n - first + cols - 1) / cols;
            float gridH = lines * TileH + (lines - 1) * Gap + (cut ? SplitH : 0f);
            float h = head + gridH + Pad, top = h * 0.5f;
            RectTransform area = Bubble("Tiles");
            if (area == null) return;
            RectTransform card = BubbleCard(area, new Vector2(W, h));
            void Pick(int i)
            {
                Close();
                chosen?.Invoke(i);
            }
            Head(card, title, () => Pick(-1));
            if (bodyH > 0f)
            {
                Text b = Ui.Label(card, body, 32, UiTheme.InkSoft, TextAnchor.UpperLeft);
                b.lineSpacing = 1f;
                Box(b, new Vector2(0f, top - HeadH - bodyH * 0.5f), new Vector2(bodyW, bodyH));
            }
            float tileW = (bodyW - Gap * (cols - 1)) / cols;
            if (cut)
            {
                Text s = Ui.Label(card, splitTitle ?? "", 34, UiTheme.InkAccent, TextAnchor.MiddleLeft, true);
                Box(s, new Vector2(0f, top - head - upper * (TileH + Gap) + Gap * 0.5f - SplitH * 0.5f), new Vector2(bodyW - 12f, SplitH));
            }
            for (int i = 0; i < n; i++)
            {
                bool low = i >= first;
                int index = i, at = low ? i - first : i, count = low ? n - first : first, col = at % cols, rowI = at / cols;
                bool hot = i == highlight;
                int inRow = Mathf.Min(cols, count - rowI * cols);   // hàng cuối thiếu ô: canh giữa
                float cx = (col - (inRow - 1) * 0.5f) * (tileW + Gap);
                float cy = top - head - TileH * 0.5f - (rowI + (low ? upper : 0)) * (TileH + Gap) - (low ? SplitH : 0f);
                RectTransform root = Ui.Node(card, "Tile");
                Ui.Place(root, new Vector2(0.5f, 0.5f), new Vector2(cx, cy), new Vector2(tileW, TileH));
                Image edge = Ui.Rounded(root, Prim.Hex("#CDA36C"), 38f, "Edge");   // món gợi ý chỉ gắn nhãn, không tô khác màu (Dat 25/12)
                Ui.Stretch(edge.rectTransform);
                edge.raycastTarget = true;
                Image face = Ui.Rounded(root, UiTheme.Card, 34f, "Face");
                face.sprite = UiSprites.Bevel();
                Ui.Stretch(face.rectTransform, 4f, 9f, 4f, 4f);
                Ui.Disc(face.rectTransform, icons != null && i < icons.Length ? icons[i] : UiIcon.Paw, tall ? 84f : 100f, new Vector2(tall ? 0.5f : 0f, 1f), new Vector2(tall ? 0f : 26f + 56f, tall ? -62f : -22f - 52f));
                Text name = Ui.Fit(Ui.Label(face.rectTransform, names[i], tall ? 36 : 42, UiTheme.Ink, tall ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, true), 22);
                bool tagged = hot && !string.IsNullOrEmpty(highlightTag);
                if (tall) Ui.Place(name.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -142f), new Vector2(tileW - 28f, 46f));
                else Ui.Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(26f + 112f + 22f + (tileW - 190f) * 0.5f, tagged ? -62f : -82f), new Vector2(tileW - 190f, 70f));
                if (tagged)
                {
                    Image tagBack = Ui.Pill(face.rectTransform, new Vector2(Mathf.Clamp(highlightTag.Length * 15f + 36f, 120f, tileW - (tall ? 24f : 180f)), 40f), UiTheme.Leaf, "Tag");
                    if (tall) Ui.Place(tagBack.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 2f), tagBack.rectTransform.sizeDelta);   // ô dọc: nhãn gắn ở mép trên
                    else Ui.Place(tagBack.rectTransform, new Vector2(0f, 1f), new Vector2(26f + 112f + 22f + tagBack.rectTransform.sizeDelta.x * 0.5f, -26f - 112f + 18f), tagBack.rectTransform.sizeDelta);
                    Text tag = Ui.Fit(Ui.Label(tagBack.rectTransform, highlightTag, 24, UiTheme.TextOn(UiStyle.Mint), TextAnchor.MiddleCenter, true), 16);
                    Ui.Stretch(tag.rectTransform, 12f, 0f, 12f, 0f);
                }
                if (subs != null && i < subs.Length && !string.IsNullOrEmpty(subs[i]))
                {
                    Text sub = Ui.Fit(Ui.Label(face.rectTransform, subs[i], tall ? 25 : 28, UiTheme.InkSoft, tall ? TextAnchor.UpperCenter : TextAnchor.UpperLeft), 18);
                    sub.lineSpacing = 1f;
                    if (tall) Ui.Stretch(sub.rectTransform, 14f, 8f, 14f, 166f);
                    else Ui.Stretch(sub.rectTransform, 30f, 12f, 20f, 26f + 112f + 4f);
                }
                var btn = root.gameObject.AddComponent<Button>();
                btn.targetGraphic = face;
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => Sfx.Play(SoundId.UiTap, 0.3f));
                btn.onClick.AddListener(() => Pick(index));
                var press = root.gameObject.AddComponent<UiPress>();
                press.Face = face.rectTransform;
                press.Depth = 5f;
                press.Inset = 4f;
            }
        }

        /// <summary>
        /// Thẻ tình trạng 1 luống rau (25/12, Dat: "cho thấy rõ quá trình lớn lên của cây"): thanh lớn có 7 mốc (hạt → chín), ngày thứ mấy, còn bao lâu,
        /// thanh nước trong đất. Không chặn vườn, chạm luống khác thì đổi thẻ.
        /// </summary>
        public static void ShowCrop(string title, UiIcon icon, float grown, float[] marks, string[] markNames, string now, string left, float moisture, string soil, string note)
        {
            const float W = 900f, H = 640f, BarW = 780f;
            RectTransform area = Bubble("Crop");
            if (area == null) return;
            RectTransform card = BubbleCard(area, new Vector2(W, H));
            Head(card, title, Close, icon);
            Text big = Ui.Fit(Ui.Label(card, now, 44, UiTheme.Ink, TextAnchor.MiddleLeft, true), 28);
            Box(big, new Vector2(0f, 148f), new Vector2(BarW, 58f));
            Text sub = Ui.Fit(Ui.Label(card, left, 32, UiTheme.InkSoft, TextAnchor.MiddleLeft), 22);
            Box(sub, new Vector2(0f, 100f), new Vector2(BarW, 44f));
            UiBar grow = Ui.Bar(card, new Vector2(BarW, 34f), UiTheme.Leaf);
            Ui.Place((RectTransform)grow.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 44f), new Vector2(BarW, 34f));
            grow.Set(Mathf.Max(0.03f, grown), true);
            for (int i = 0; i < marks.Length; i++)
            {
                bool done = grown >= marks[i] - 1e-4f;
                float x = Mathf.Lerp(-BarW * 0.5f + 17f, BarW * 0.5f - 17f, marks[i]);
                Image dot = Ui.Img(card, UiSprites.Dot(), done ? UiTheme.LeafDeep : UiTheme.WoodRim, "Mark");
                Ui.Place(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, 44f), new Vector2(42f, 42f));
                Image face = Ui.Img(card, UiSprites.Dot(), done ? UiTheme.Leaf : UiTheme.PaperOff, "MarkFace");
                Ui.Place(face.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, 44f), new Vector2(31f, 31f));
                float w = i == 0 || i == marks.Length - 1 ? 96f : 126f;
                Text name = Ui.Fit(Ui.Label(card, markNames[i], 24, done ? UiTheme.Ink : UiTheme.InkOff, i == 0 ? TextAnchor.UpperLeft : i == marks.Length - 1 ? TextAnchor.UpperRight : TextAnchor.UpperCenter, done), 16);
                float nx = i == 0 ? x + w * 0.5f - 21f : i == marks.Length - 1 ? x - w * 0.5f + 21f : x;
                Box(name, new Vector2(nx, i % 2 == 1 ? -32f : 2f), new Vector2(w, 34f));   // so le 2 hàng: tên mốc gần nhau không đè nhau
            }
            Image drop = Ui.Art(card, UiIcon.Drop, UiTheme.InkSoft, 62f);
            Ui.Place(drop.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-BarW * 0.5f + 30f, -104f), new Vector2(66f, 66f));
            UiBar wet = Ui.Bar(card, new Vector2(BarW - 82f, 28f), Prim.Hex("#5AB4E0"));
            Ui.Place((RectTransform)wet.transform, new Vector2(0.5f, 0.5f), new Vector2(41f, -88f), new Vector2(BarW - 82f, 28f));
            wet.Set(moisture, true);
            Text dirt = Ui.Fit(Ui.Label(card, soil, 28, UiTheme.InkSoft, TextAnchor.MiddleLeft), 20);
            Box(dirt, new Vector2(41f, -126f), new Vector2(BarW - 82f, 40f));
            Text foot = Ui.Fit(Ui.Label(card, note, 28, UiTheme.InkAccent, TextAnchor.UpperLeft), 20);
            foot.lineSpacing = 1f;
            Box(foot, new Vector2(0f, -218f), new Vector2(BarW, 96f));
        }

        /// <summary>Từ mép trên thẻ tới dòng nội dung đầu tiên (chỗ của biển gỗ đầu đề).</summary>
        private const float HeadH = 134f;

        /// <summary>Đầu đề thẻ: biển gỗ có icon hợp với tên + nút X tròn (close null = không có X).</summary>
        private static Text Head(RectTransform card, string title, Action close, UiIcon? icon = null)
        {
            Text t = Ui.Sign(card, title, icon ?? IconFor(title), right: close != null ? 128f : 0f);
            if (close == null) return t;
            Button x = Ui.IconButton(card, UiIcon.Close, UiStyle.Light, 82f, "Close");
            Ui.Place((RectTransform)x.transform, new Vector2(1f, 1f), new Vector2(-56f, -47f), new Vector2(82f, 86f));
            x.onClick.AddListener(() => close());
            return t;
        }

        /// <summary>Lựa chọn kiểu "Thôi / Đóng / Quay lại": thành nút X ở đầu thẻ.</summary>
        private static bool IsCancel(string option)
        {
            string s = (option ?? "").Trim().ToLowerInvariant();
            return s == "thôi" || s == "đóng" || s == "quay lại" || s == "để sau" || s == "bỏ qua" || s == "hủy" || s == "huỷ" || s == "không" ||
                   s == "lúc khác" || s == "không cần" || s.StartsWith("thôi,") || s.StartsWith("thôi ");
        }

        /// <summary>
        /// 1 hàng lựa chọn rộng hết thẻ: mặt kính bo góc (hàng chính: vàng), icon tròn bên trái, tên đậm + dòng phụ (phần sau " · "),
        /// mũi tên › bên phải (khóa: ổ khóa). Bấm lún nhẹ, có tiếng "tách".
        /// </summary>
        private static Button ChoiceRow(Transform parent, string text, UiIcon? icon, bool primary, bool on, Vector2 pos, Vector2 size) =>
            ChoiceRow(parent, text, icon, primary, on, pos, size, false, out _);

        /// <summary>bare = không vẽ mũi tên bên phải (chỗ của công tắc); subText = dòng phụ, null nếu hàng chỉ có tên.</summary>
        private static Button ChoiceRow(Transform parent, string text, UiIcon? icon, bool primary, bool on, Vector2 pos, Vector2 size, bool bare, out Text subText)
        {
            RectTransform root = Ui.Node(parent, "Row");
            Ui.Place(root, new Vector2(0.5f, 0.5f), pos, size);
            const float r = 32f;
            if (on) Ui.ShadowFor(root, r, 0.2f, 5f);
            Image hit = Ui.Rounded(root, primary ? UiTheme.LeafDeep : on ? Prim.Hex("#CDA36C") : UiTheme.PaperDeep, r, "Edge");   // viền + bề dày dưới
            Ui.Stretch(hit.rectTransform);
            hit.raycastTarget = true;
            Image face = Ui.Rounded(root, primary ? UiTheme.Leaf : on ? UiTheme.Card : UiTheme.PaperOff, r - 3f, "Face");
            face.sprite = UiSprites.Bevel();
            Ui.Stretch(face.rectTransform, 3f, on ? 8f : 3f, 3f, 3f);
            Color ink = primary ? UiTheme.TextOn(UiStyle.Mint) : on ? UiTheme.Ink : UiTheme.InkOff;
            Color soft = primary ? Prim.Hex("#F1FADB") : on ? UiTheme.InkSoft : UiTheme.InkOff;
            float left = 30f;
            if (icon.HasValue)
            {
                float d = size.y - 34f;
                Ui.Disc(face.rectTransform, icon.Value, d, new Vector2(0f, 0.5f), new Vector2(16f + d * 0.5f, 0f), false, on);
                left = 16f + d + 20f;
            }
            string main = text ?? "", sub = null;
            int dot = main.IndexOf(" · ", StringComparison.Ordinal);
            if (dot > 0)
            {
                sub = main.Substring(dot + 3).Trim();
                main = main.Substring(0, dot).Trim();
            }
            float right = bare ? 150f : 76f;
            subText = null;
            Text name = Ui.Fit(Ui.Label(face.rectTransform, main, sub != null ? 36 : 38, ink, TextAnchor.MiddleLeft, true), 22);
            name.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (sub != null)
            {
                Ui.Stretch(name.rectTransform, left, size.y * 0.41f, right, 2f);
                name.alignment = TextAnchor.LowerLeft;
                subText = Ui.Fit(Ui.Label(face.rectTransform, sub, 27, soft, TextAnchor.UpperLeft), 18);
                Ui.Stretch(subText.rectTransform, left, 5f, right, size.y * 0.46f);
            }
            else Ui.Stretch(name.rectTransform, left, 4f, right, 4f);
            Image tail = Ui.Icon(face.rectTransform, on ? UiIcon.Chevron : UiIcon.Lock, primary ? ink : on ? Prim.Hex("#B98A54") : UiTheme.InkOff, 34f);
            tail.enabled = !bare;
            Ui.Place(tail.rectTransform, new Vector2(1f, 0.5f), new Vector2(-38f, 0f), new Vector2(34f, 34f));

            var b = root.gameObject.AddComponent<Button>();
            b.targetGraphic = face;
            b.transition = Selectable.Transition.None;
            b.interactable = on;
            b.onClick.AddListener(() => Sfx.Play(SoundId.UiTap, 0.3f));
            var press = root.gameObject.AddComponent<UiPress>();
            press.Face = face.rectTransform;
            press.Depth = on ? 5f : 0f;
            press.Inset = 3f;
            return b;
        }

        /// <summary>1 hàng của thẻ Cài đặt: On khác null = công tắc (bấm là đổi, thẻ vẫn mở); null = nút mở việc khác (thẻ đóng rồi mới gọi Act).</summary>
        public sealed class Setting
        {
            public string Label;
            public UiIcon Icon;
            /// <summary>Dòng phụ, đọc lại liên tục (trạng thái đổi thì chữ đổi).</summary>
            public Func<string> Sub;
            public Func<bool> On;
            public bool Enabled = true;
            public Action Act;
        }

        /// <summary>
        /// Thẻ Cài đặt (Dat 25/12: "Thêm phần setting"): danh sách cuộn được, mỗi hàng 1 icon + tên + dòng phụ + công tắc hoặc mũi tên. Không chặn vườn,
        /// gạt công tắc thì thẻ vẫn mở. foot = dòng nhỏ dưới cùng (phiên bản, tài khoản).
        /// </summary>
        public static void ShowSettings(string title, IList<Setting> rows, string foot)
        {
            const float W = 960f, Pad = 44f, RowH = 112f, Gap = 14f;
            int feet = string.IsNullOrEmpty(foot) ? 0 : foot.Split('\n').Length;
            float bodyW = W - Pad * 2f, footH = feet > 0 ? feet * 38f + 14f : 0f, listH = rows.Count * (RowH + Gap) - Gap, shown = Mathf.Min(listH, 7.5f * (RowH + Gap));
            float h = HeadH + shown + footH + Pad, top = h * 0.5f;
            RectTransform area = Bubble("Settings");
            if (area == null) return;
            RectTransform card = BubbleCard(area, new Vector2(W, h));
            Head(card, title, Close, UiIcon.Gear);
            RectTransform list = ScrollBox(card, new Vector2(0f, top - HeadH - shown * 0.5f), new Vector2(bodyW + 16f, shown), listH);
            var tick = new List<Action<float>>();
            for (int i = 0; i < rows.Count; i++)
            {
                Setting s = rows[i];
                Button b = ChoiceRow(list, s.Label + " · " + (s.Sub?.Invoke() ?? " "), s.Icon, false, s.Enabled, new Vector2(0f, -RowH * 0.5f - i * (RowH + Gap)), new Vector2(bodyW, RowH), s.On != null, out Text sub);
                Anchor(b.transform, new Vector2(0.5f, 1f));
                if (s.On != null) tick.Add(Switch((RectTransform)b.targetGraphic.transform, s.On));
                if (s.Sub != null)
                    tick.Add(dt =>
                    {
                        string t = s.Sub();
                        if (sub != null && sub.text != t) sub.text = t;
                    });
                if (!s.Enabled) continue;
                b.onClick.AddListener(() =>
                {
                    if (s.On == null) Close();
                    s.Act?.Invoke();
                });
            }
            if (feet > 0)
            {
                Text f = Ui.Fit(Ui.Label(card, foot, 26, UiTheme.InkSoft, TextAnchor.MiddleCenter), 18);
                Box(f, new Vector2(0f, -top + Pad * 0.5f + footH * 0.5f), new Vector2(bodyW, footH));
            }
            card.gameObject.AddComponent<UiTicker>().Tick = () =>
            {
                foreach (Action<float> t in tick) t(Time.unscaledDeltaTime);
            };
        }

        /// <summary>Công tắc gạt bên phải hàng: rãnh gỗ, bật thì rãnh màu lá, núm giấy trượt qua. Trả hàm cập nhật mỗi frame.</summary>
        private static Action<float> Switch(RectTransform row, Func<bool> on)
        {
            const float W = 108f, H = 58f, Travel = (W - H) * 0.5f;
            Image rim = Ui.Rounded(row, UiTheme.LeafDeep, H * 0.5f, "Switch");
            Ui.Place(rim.rectTransform, new Vector2(1f, 0.5f), new Vector2(-24f - W * 0.5f, 0f), new Vector2(W, H));
            Image track = Ui.Rounded(rim.rectTransform, UiTheme.Leaf, H * 0.5f - 3f, "Track");
            Ui.Stretch(track.rectTransform, 3f, 3f, 3f, 3f);
            RectTransform knob = Ui.Node(rim.rectTransform, "Knob");
            Ui.Place(knob, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(H - 8f, H - 8f));
            Image edge = Ui.Img(knob, UiSprites.Dot(), Prim.Hex("#A9814F"), "Edge");
            Ui.Stretch(edge.rectTransform, 0f, -2f, 0f, 0f);
            Image face = Ui.Img(knob, UiSprites.Dot(), UiTheme.Card, "Face");
            Ui.Stretch(face.rectTransform, 2.5f, 3f, 2.5f, 2.5f);
            float k = on() ? 1f : 0f;
            void Paint()
            {
                knob.anchoredPosition = new Vector2(Mathf.Lerp(-Travel, Travel, k), 1f);
                track.color = Color.Lerp(Prim.Hex("#CDB48F"), UiTheme.Leaf, k);
                rim.color = Color.Lerp(Prim.Hex("#A58658"), UiTheme.LeafDeep, k);
            }
            Paint();
            return dt =>
            {
                float goal = on() ? 1f : 0f;
                if (k == goal) return;
                k = Mathf.MoveTowards(k, goal, dt * 7f);
                Paint();
            };
        }

        /// <summary>Icon đầu hàng đoán theo chữ của lựa chọn; null = hàng không có icon (đỡ rối hơn icon đoán sai).</summary>
        private static UiIcon? RowIcon(string option)
        {
            string s = (option ?? "").ToLowerInvariant();
            int dot = s.IndexOf(" · ", StringComparison.Ordinal);
            string head = dot > 0 ? s.Substring(0, dot) : s;
            if (Has(head, "quảng cáo", "xem video")) return UiIcon.Play;
            if (Has(head, "coin", "mua")) return UiIcon.Coin;
            if (Has(head, "hướng dẫn", "mẹo")) return UiIcon.Info;
            if (Has(head, "cài đặt", "âm thanh", "máy chủ", "chuyển máy", "mã")) return UiIcon.Gear;
            if (Has(head, "thư", "nhiệm vụ")) return UiIcon.Mail;
            if (Has(head, "đi dạo", "dạo")) return UiIcon.Compass;
            if (Has(head, "săn", "đi săn", "quái")) return UiIcon.Sword;
            if (Has(head, "đấu", "leo tháp", "tháp", "1vs1", "huấn luyện", "tập")) return UiIcon.Trophy;
            if (Has(head, "bộ não", "model", " ai")) return UiIcon.Sparkle;
            if (Has(head, "sổ", "nhật ký", "kỷ niệm", "công thức")) return UiIcon.Book;
            if (Has(head, "tưới", "nước")) return UiIcon.Drop;
            if (Has(head, "gieo", "hạt giống", "thu hoạch", "nhổ", "cây")) return UiIcon.Leaf;
            if (head == "cá" || head.StartsWith("cá ")) return UiIcon.Fish;
            if (Has(head, "sữa")) return UiIcon.Milk;
            if (Has(head, "cháo", "tô", "hạt")) return UiIcon.Bowl;
            if (Has(head, "nấu", "món", "quả", "táo", "ăn")) return UiIcon.Apple;
            if (Has(head, "quà", "nhận")) return UiIcon.Gift;
            if (Has(head, "đồ chơi", "bóng")) return UiIcon.Ball;
            if (Has(head, "ảnh", "chụp")) return UiIcon.Camera;
            if (Has(head, "xóa", "tắt")) return UiIcon.Close;
            if (Has(head, "tải", "bật")) return UiIcon.Down;
            return null;
        }

        /// <summary>
        /// Thẻ chữ tự cập nhật mỗi frame (vd tìm trận, tải AI, quảng cáo giả lập đếm ngược) + 1 nút (null = không có nút).
        /// Không tự đóng khi bấm nút: bên gọi tự <see cref="Close"/> khi xong việc.
        /// </summary>
        public static void ShowLive(string title, Func<string> body, string button, Action pressed) =>
            ShowLive(title, body, button != null ? new[] { button } : null, i => pressed?.Invoke());

        /// <summary>Như trên nhưng nhiều nút (xếp dọc, nút cuối là nút sáng). `pressed` nhận chỉ số nút; không tự đóng thẻ.</summary>
        public static void ShowLive(string title, Func<string> body, string[] buttons, Action<int> pressed)
        {
            int n = buttons?.Length ?? 0;
            float h = 640f + n * 136f, top = h * 0.5f;
            RectTransform area = Bubble("Live", sticky: n == 0);   // không có nút (đang chuyển dữ liệu...) = chờ việc xong, không bị thay
            if (area == null) return;
            RectTransform card = BubbleCard(area, new Vector2(940f, h));
            Image spinBack = Ui.Rounded(card, UiTheme.Accent, 60f, "SpinBack");
            Ui.Place(spinBack.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(120f, 120f));
            Image spin = Ui.Img(spinBack.rectTransform, UiSprites.Ring(16), UiTheme.InkDark, "Spin");
            Ui.Stretch(spin.rectTransform, 22f, 22f, 22f, 22f);
            spin.type = Image.Type.Filled;
            spin.fillMethod = Image.FillMethod.Radial360;
            spin.fillAmount = 0.72f;
            spin.gameObject.AddComponent<UiSpin>();
            Text t = Ui.Fit(Ui.Label(card, title, 54, UiTheme.Ink, TextAnchor.MiddleCenter, true), 30);
            Box(t, new Vector2(0f, top - 120f), new Vector2(860f, 90f));
            Text text = Ui.Label(card, body != null ? body() : "", 38, UiTheme.InkSoft);
            text.lineSpacing = 1.1f;
            Box(text, new Vector2(0f, top - 330f), new Vector2(860f, 300f));
            GameObject self = _open;
            if (body != null)
                card.gameObject.AddComponent<UiTicker>().Tick = () =>
                {
                    if (_open == self) text.text = body();   // body() có thể tự mở thẻ khác (vd vừa tìm được trận)
                };
            for (int i = 0; i < n; i++)
            {
                int index = i;
                UiStyle style = i == n - 1 && n > 1 ? UiStyle.Light : n <= 2 ? UiStyle.Mint : UiStyle.Sky;   // nhiều việc ngang hàng: cùng gỗ nhạt
                Button b = Btn(card, buttons[i], style, new Vector2(0f, -top + 90f + (n - 1 - i) * 136f), new Vector2(720f, 116f), 40);
                b.onClick.AddListener(() => pressed?.Invoke(index));
            }
        }

        /// <summary>Mẹo hướng dẫn: bong bóng ở dưới màn (có dấu chân), trượt lên rồi tự tắt sau `seconds`. Không chặn chạm.</summary>
        public static void Tip(string text, float seconds = 7f)
        {
            if (_tip != null) UnityEngine.Object.Destroy(_tip);
            RectTransform root = Ui.Node(Safe, "Tip");
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0f);
            root.pivot = new Vector2(0.5f, 0f);
            root.sizeDelta = new Vector2(980f, 210f);
            Ui.Sheet(root, 40f).raycastTarget = false;
            Ui.Disc(root, UiIcon.Paw, 100f, new Vector2(0f, 0.5f), new Vector2(78f, 0f), true);
            Text head = Ui.Label(root, "Mẹo nhỏ", 30, UiTheme.InkAccent, TextAnchor.UpperLeft, true);
            Ui.Stretch(head.rectTransform, 150f, 0f, 34f, 24f);
            Text body = Ui.Fit(Ui.Label(root, text, 33, UiTheme.Ink, TextAnchor.MiddleLeft), 22);
            Ui.Stretch(body.rectTransform, 150f, 20f, 34f, 58f);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            group.alpha = 0f;
            float start = Time.unscaledTime, life = Mathf.Max(1.5f, seconds);
            GameObject go = root.gameObject;
            go.AddComponent<UiTicker>().Tick = () =>
            {
                float k = Time.unscaledTime - start;
                float a = Mathf.Min(Mathf.Clamp01(k / 0.3f), Mathf.Clamp01((life - k) / 0.5f));
                group.alpha = a;
                root.anchoredPosition = new Vector2(0f, 150f - 60f * (1f - Mathf.Clamp01(k / 0.3f)) * (1f - Mathf.Clamp01(k / 0.3f)));
                if (k >= life) UnityEngine.Object.Destroy(go);
            };
            _tip = go;
        }

        /// <summary>Dòng báo nhanh (vd "-25 Coin"): tấm ván gỗ có icon ở trên màn, trượt xuống rồi mờ dần. Không chặn chạm.</summary>
        public static void Toast(string text, float seconds = 2.4f)
        {
            if (_toast != null) UnityEngine.Object.Destroy(_toast);
            float width = Mathf.Clamp(text.Length * 19f + 170f, 420f, 980f), height = text.Length > 46 ? 150f : 104f;
            RectTransform root = Ui.Node(Safe, "Toast");
            Safe.SetAsLastSibling();   // thẻ cao (battle pass) lên tới chỗ dòng báo: báo phải nằm trên
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
            root.pivot = new Vector2(0.5f, 1f);
            root.sizeDelta = new Vector2(width, height);
            Ui.ShadowFor(root, 30f, 0.34f, 8f);
            Ui.Board(root, 28f);
            Ui.Disc(root, ToastIcon(text), 74f, new Vector2(0f, 0.5f), new Vector2(60f, 1f), true);
            Text t = Ui.Shadowed(Ui.Fit(Ui.Label(root, text, 36, UiTheme.OnWood, TextAnchor.MiddleLeft, true), 22), new Color(0.22f, 0.12f, 0.05f, 0.8f), -2.5f);
            Ui.Stretch(t.rectTransform, 116f, 8f, 34f, 8f);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            float start = Time.unscaledTime, life = Mathf.Max(0.6f, seconds);
            GameObject go = root.gameObject;
            go.AddComponent<UiTicker>().Tick = () =>
            {
                float k = (Time.unscaledTime - start) / life;
                float inK = Mathf.Clamp01((Time.unscaledTime - start) / 0.22f);
                group.alpha = Mathf.Min(inK, k < 0.8f ? 1f : Mathf.Clamp01((1f - k) / 0.2f));
                root.anchoredPosition = new Vector2(0f, -150f + 70f * (1f - inK) * (1f - inK));
                root.SetAsLastSibling();   // luôn nằm trên thẻ mở sau nó
                if (k >= 1f) UnityEngine.Object.Destroy(go);
            };
            _toast = go;
        }

        /// <summary>
        /// Thông báo chữ (vd thông tin bia mộ, lên cấp, chưa vào được màn): bong bóng BÁO ở trên màn, tự tắt theo độ dài chữ
        /// (hoặc sau `seconds` nếu &gt; 0), chạm vào để tắt sớm. Không chặn chạm vườn, không đóng bong bóng chờ đang mở.
        /// </summary>
        public static void ShowCard(string title, string body, float seconds = 0f) =>
            Notice(new NoticeReq { Title = title, Body = body, Icon = IconFor(title), Style = UiStyle.Sky, Seconds = seconds });

        /// <summary>Đóng bong bóng CHỜ đang mở (bong bóng báo vẫn chạy tới hết giờ; xóa hết bằng <see cref="ClearNotices"/>).</summary>
        public static void Close()
        {
            if (_open != null) Sfx.Play(SoundId.UiClose, 0.28f);
            Drop();
        }

        /// <summary>Bỏ lớp đang mở, không kêu (lớp khác mở ngay sau đó).</summary>
        private static void Drop()
        {
            if (_open != null) UnityEngine.Object.Destroy(_open);
            _open = null;
            _sticky = _capture = _openTop = false;
        }

        /// <summary>
        /// Album ảnh (Phase 15.4, chạm bia mộ): bong bóng báo có tối đa 4 ảnh xếp 1 hàng kèm chú thích, chữ bên dưới.
        /// Bong bóng tự giữ ảnh, tắt là thả ra. Không có ảnh thì như ShowCard.
        /// </summary>
        public static void ShowAlbum(string title, string body, List<Texture2D> photos, List<string> captions)
        {
            if (photos == null || photos.Count == 0)
            {
                ShowCard(title, body);
                return;
            }
            int n = Mathf.Min(4, photos.Count);
            for (int i = n; i < photos.Count; i++)   // ảnh thừa (không hiện): thả luôn
                if (photos[i] != null) UnityEngine.Object.Destroy(photos[i]);
            var req = new NoticeReq { Title = title, Body = body, Icon = UiIcon.Heart, Style = UiStyle.Rose, Now = true };
            req.Photos = photos.GetRange(0, n);
            req.Captions = captions;
            Notice(req);
        }

        // ------------------------------------------------------------------ bong bóng báo (tự tắt)

        /// <summary>1 bong bóng báo đang chờ hiện (lần lượt).</summary>
        private sealed class NoticeReq
        {
            public string Title, Sub, Body;
            public UiIcon Icon;
            public UiStyle Style;
            public float Seconds;
            public Color? Paper;
            public float MaxBody = 620f;
            public List<Texture2D> Photos;
            public List<string> Captions;

            /// <summary>Mốc 6: trang nhật ký tranh vẽ (bé chưa biết viết chữ).</summary>
            public List<DiaryStamp> Stamps;
            public int Mood = -1;

            /// <summary>Người chơi vừa tự chạm mở (vd bia mộ): hiện ngay, không xếp hàng.</summary>
            public bool Now;

            public void Drop()   // bỏ không hiện: thả ảnh
            {
                if (Photos == null) return;
                foreach (Texture2D t in Photos)
                    if (t != null) UnityEngine.Object.Destroy(t);
                Photos = null;
            }
        }

        private const float NoticeTopGap = 300f;   // dưới dải HUD trên (thẻ thú, Coin, hòm thư)
        private static readonly List<NoticeReq> _notices = new List<NoticeReq>();
        private static GameObject _notice;
        private static float _noticeEnd;

        /// <summary>Đang hiện / còn bong bóng báo chờ hiện.</summary>
        public static bool NoticeBusy => _notice != null || _notices.Count > 0;

        /// <summary>Tắt hết bong bóng báo (vd vào trận).</summary>
        public static void ClearNotices()
        {
            foreach (NoticeReq r in _notices) r.Drop();
            _notices.Clear();
            if (_notice != null) UnityEngine.Object.Destroy(_notice);   // ảnh đang hiện tự thả (UiOwnedTextures)
            _notice = null;
        }

        /// <summary>Thời gian hiện mặc định: đủ đọc (~18 chữ cái / giây), 4..14 giây; có ảnh thêm 4 giây.</summary>
        internal static float NoticeSeconds(string title, string sub, string body, bool photos, float max = 14f)
        {
            int chars = (title?.Length ?? 0) + (sub?.Length ?? 0) + (body?.Length ?? 0);
            return Mathf.Clamp(3f + chars * 0.055f, 4f, max) + (photos ? 4f : 0f);
        }

        private static void Notice(NoticeReq r)
        {
            if (r.Now && _notice != null)   // tự mở: thay luôn cái đang hiện
            {
                UnityEngine.Object.Destroy(_notice);
                _notice = null;
            }
            if (_notice == null)
            {
                ShowNotice(r);
                return;
            }
            _notices.Add(r);
            while (_notices.Count > 4)   // dồn quá nhiều: bỏ cái cũ nhất đang chờ
            {
                _notices[0].Drop();
                _notices.RemoveAt(0);
            }
            _noticeEnd = Mathf.Min(_noticeEnd, Time.unscaledTime + 2.5f);   // có cái sau: cái đang hiện nhường sớm (vẫn đọc được 2,5 giây)
        }

        private static void NextNotice()
        {
            if (_notice != null || _notices.Count == 0) return;
            NoticeReq r = _notices[0];
            _notices.RemoveAt(0);
            ShowNotice(r);
        }

        private static void ShowNotice(NoticeReq r)
        {
            Sfx.Play(SoundId.Sparkle, 0.22f);
            bool photos = r.Photos != null && r.Photos.Count > 0;
            const float w = 940f;
            float bodyH = string.IsNullOrEmpty(r.Body) ? 0f : Mathf.Clamp(Lines(r.Body, 34, 860f) * 34f * 1.25f + 16f, 56f, r.MaxBody);
            float subH = string.IsNullOrEmpty(r.Sub) ? 0f : 46f;
            float photoH = photos ? 270f : 0f;
            int stampN = r.Stamps?.Count ?? 0;
            const int PerRow = 6;
            float stampH = stampN > 0 ? Mathf.CeilToInt(stampN / (float)PerRow) * 132f + 20f : 0f;
            float h = 40f + 84f + subH + 10f + photoH + stampH + bodyH + 64f;
            bool bottom = _open != null && _openTop;   // bong bóng đặt tên đang ở trên: báo xuống dưới

            RectTransform root = Ui.Node(Safe, "Notice");
            root.anchorMin = root.anchorMax = new Vector2(0.5f, bottom ? 0f : 1f);
            root.pivot = new Vector2(0.5f, bottom ? 0f : 1f);
            root.sizeDelta = new Vector2(w, h);
            Color paper = r.Paper ?? UiTheme.Paper;
            Image back = Ui.Sheet(root, 44f, paper);
            Ui.Disc(root, r.Icon, 96f, new Vector2(0f, 1f), new Vector2(82f, -82f), true);
            float y = -40f;
            Text t = Ui.Fit(Ui.Label(root, r.Title ?? "", 46, UiTheme.Ink, TextAnchor.MiddleLeft, true), 26);
            Ui.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(70f, y - 42f), new Vector2(w - 220f, 84f));
            y -= 84f;
            if (subH > 0f)
            {
                Text sub = Ui.Fit(Ui.Label(root, r.Sub, 28, UiTheme.InkSoft, TextAnchor.MiddleLeft), 18);
                Ui.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(70f, y - subH * 0.5f), new Vector2(w - 220f, subH));
                y -= subH;
            }
            y -= 10f;
            if (photos)
            {
                int n = r.Photos.Count;
                float cell = Mathf.Min(210f, (w - 60f) / n - 16f);
                for (int i = 0; i < n; i++)
                {
                    float x = (i - (n - 1) * 0.5f) * (cell + 18f);
                    RectTransform frame = Ui.Node(root, "Frame");
                    Ui.Place(frame, new Vector2(0.5f, 1f), new Vector2(x, y - cell * 0.5f - 6f), new Vector2(cell, cell));
                    frame.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? -2.5f : 2f);
                    Ui.ShadowFor(frame, 14f, 0.22f, 6f);
                    Image white = Ui.Rounded(frame, Color.white, 14f, "White");
                    Ui.Stretch(white.rectTransform);
                    var go = new GameObject("Photo", typeof(RectTransform));
                    go.transform.SetParent(frame, false);
                    Ui.Stretch((RectTransform)go.transform, 10f, 10f, 10f, 10f);
                    var img = go.AddComponent<RawImage>();
                    img.texture = r.Photos[i];
                    img.raycastTarget = false;
                    string cap = r.Captions != null && i < r.Captions.Count ? r.Captions[i] : null;
                    if (!string.IsNullOrEmpty(cap))
                        Ui.Place(Ui.Fit(Ui.Label(root, cap, 24, UiTheme.InkSoft), 16).rectTransform, new Vector2(0.5f, 1f),
                                 new Vector2(x, y - cell - 36f), new Vector2(cell + 16f, 40f));
                }
                root.gameObject.AddComponent<UiOwnedTextures>().Textures.AddRange(r.Photos);
                r.Photos = null;
                y -= photoH;
            }
            if (stampN > 0)   // tranh vẽ: mỗi việc 1 ô, vẽ chồng 1-3 lần, nghiêng nhẹ như bé dán
            {
                for (int i = 0; i < stampN; i++)
                {
                    int row = i / PerRow, col = i % PerRow;
                    int inRow = Mathf.Min(PerRow, stampN - row * PerRow);
                    float x = (col - (inRow - 1) * 0.5f) * 140f;
                    DiaryArt.Stamp(root, r.Stamps[i], new Vector2(x, y - 66f - row * 132f), i);
                }
                y -= stampH;
            }
            if (r.Mood >= 0)   // mặt bé + dấu chân ký tên ở góc trang
                DiaryArt.Sign(root, (VoiceMood)r.Mood, new Vector2(-70f, 120f));
            if (bodyH > 0f)
            {
                Text b = Ui.Label(root, r.Body, 34, UiTheme.InkSoft, TextAnchor.UpperLeft);
                b.lineSpacing = 1.06f;
                b.resizeTextForBestFit = true;   // chữ dài quá khung: nhỏ lại cho vừa
                b.resizeTextMinSize = 22;
                b.resizeTextMaxSize = 34;
                Ui.Place(b.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y - bodyH * 0.5f), new Vector2(w - 80f, bodyH));
            }
            Text hint = Ui.Label(root, "Chạm để đóng", 24, new Color(UiTheme.InkSoft.r, UiTheme.InkSoft.g, UiTheme.InkSoft.b, 0.7f), TextAnchor.MiddleRight);
            Ui.Place(hint.rectTransform, new Vector2(1f, 0f), new Vector2(-170f, 36f), new Vector2(280f, 40f));
            UiBar bar = Ui.Bar(root, new Vector2(w - 380f, 10f), UiTheme.Accent, UiTheme.PaperDeep);
            Ui.Place((RectTransform)bar.transform, new Vector2(0f, 0f), new Vector2(40f + (w - 380f) * 0.5f, 36f), new Vector2(w - 380f, 10f));

            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            GameObject self = root.gameObject;
            var tap = back.gameObject.AddComponent<Button>();   // chạm vào bong bóng = tắt sớm
            tap.targetGraphic = back;
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() => _noticeEnd = Mathf.Min(_noticeEnd, Time.unscaledTime + 0.25f));

            float start = Time.unscaledTime;
            float life = r.Seconds > 0f ? r.Seconds : NoticeSeconds(r.Title, r.Sub, r.Body, photos, r.MaxBody > 700f ? 22f : 14f) + stampN * 0.6f;
            _noticeEnd = start + life;
            float dir = bottom ? -1f : 1f;
            Vector2 rest = new Vector2(0f, bottom ? 40f : -NoticeTopGap);
            _notice = self;
            self.AddComponent<UiTicker>().Tick = () =>
            {
                float now = Time.unscaledTime, k = now - start;
                float inK = Mathf.Clamp01(k / 0.28f);
                float outK = Mathf.Clamp01((_noticeEnd - now) / 0.3f);
                group.alpha = Mathf.Min(inK, outK);
                root.anchoredPosition = rest + new Vector2(0f, dir * 50f * (1f - inK) * (1f - inK));
                bar.Set(Mathf.Clamp01((_noticeEnd - now) / Mathf.Max(0.01f, _noticeEnd - start)), false);
                if (now < _noticeEnd) return;
                UnityEngine.Object.Destroy(self);
                if (_notice == self) _notice = null;
                NextNotice();
            };
        }

        // ------------------------------------------------------------------ dựng chung

        private static Transform Root
        {
            get
            {
                if (_canvas == null) _safe = Ui.Canvas("PawAI_UI", 50, out _canvas);
                Ui.EnsureEventSystem();
                return _canvas.transform;
            }
        }

        /// <summary>Gốc trong vùng an toàn của canvas vườn (tránh tai thỏ).</summary>
        private static RectTransform Safe
        {
            get
            {
                Transform _ = Root;
                return _safe;
            }
        }

        /// <summary>
        /// Mở 1 bong bóng CHỜ mới (đóng cái cũ): lớp trong suốt không nhận chạm (chạm ngoài bong bóng vẫn tới vườn) + khung vùng an toàn.
        /// sticky = bắt buộc bấm, bong bóng khác không thay được. Đang có bong bóng bắt buộc thì trả null (bên gọi bỏ qua) + nhắc.
        /// </summary>
        private static RectTransform Bubble(string name, bool sticky = false, bool top = false)
        {
            if (_open != null && _sticky)
            {
                Toast("Xong bong bóng đang chờ trước đã nhé");
                return null;
            }
            RectTransform area = Layer(name);
            _sticky = sticky;
            _openTop = top;
            return area;
        }

        /// <summary>Chế độ riêng tự đọc chạm khắp màn (bảng luyện vẽ): lớp tối mờ, vườn bỏ qua chạm.</summary>
        private static RectTransform Mode(string name, float dim)
        {
            if (_open != null && _sticky)
            {
                Toast("Xong bong bóng đang chờ trước đã nhé");
                return null;
            }
            RectTransform area = Layer(name, dim);
            _capture = true;
            return area;
        }

        private static RectTransform Layer(string name, float dim = 0f)
        {
            Drop();
            Sfx.Play(SoundId.UiOpen, 0.3f);
            RectTransform layer = Ui.Node(Root, name);
            Ui.Stretch(layer);
            if (dim > 0f) Ui.Dim(layer, new Color(UiTheme.DimBack.r, UiTheme.DimBack.g, UiTheme.DimBack.b, dim));
            RectTransform area = Ui.Node(layer, "Area");
            Ui.Stretch(area);
            area.gameObject.AddComponent<UiSafeArea>();
            _open = layer.gameObject;
            if (_notice != null || _toast != null) Safe.SetAsLastSibling();   // lớp mới tạo sau: kéo bong bóng báo lên trên
            return area;
        }

        /// <summary>Thân bong bóng chờ: thẻ giấy khung gỗ neo dưới màn (hoặc trên).</summary>
        private static RectTransform BubbleCard(RectTransform area, Vector2 size, bool top = false, Color? color = null)
        {
            RectTransform card = Ui.Card(area, size, color ?? UiTheme.Paper);
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, top ? 1f : 0f);
            card.anchoredPosition = new Vector2(0f, top ? -NoticeTopGap : 40f);
            return card;
        }

        /// <summary>Icon tròn to nhô lên giữa mép trên thẻ.</summary>
        private static void Badge(RectTransform card, UiIcon icon, UiStyle style)
        {
            RectTransform b = Ui.Node(card, "TopBadge");
            Ui.Place(b, new Vector2(0.5f, 1f), new Vector2(0f, 6f), new Vector2(132f, 132f));
            Ui.ShadowFor(b, 66f, 0.3f, 8f);
            Image ring = Ui.Rounded(b, Color.white, 66f, "Ring");   // vòng gỗ, đĩa mật ong, icon nâu
            ring.sprite = UiSprites.Frame();
            Image under = Ui.Img(b, UiSprites.Dot(), UiTheme.Paper, "Under");
            Ui.Stretch(under.rectTransform, 4f, 4f, 4f, 4f);
            under.transform.SetSiblingIndex(1);
            Ui.Stretch(ring.rectTransform);
            Ui.Disc(b, icon, 98f, new Vector2(0.5f, 0.5f), Vector2.zero, true);
        }

        /// <summary>Icon hợp với tiêu đề thẻ (quầy hàng = túi, hòm thư = thư, đi dạo = la bàn...).</summary>
        private static UiIcon IconFor(string title)
        {
            string s = (title ?? "").ToLowerInvariant();
            if (Has(s, "quầy", "mua", "bán", "cửa hàng")) return UiIcon.Bag;
            if (Has(s, "hòm thư", "thư", "nhiệm vụ")) return UiIcon.Mail;
            if (Has(s, "đi dạo", "khám phá", "bản đồ")) return UiIcon.Compass;
            if (Has(s, "săn", "quái", "thám hiểm")) return UiIcon.Sword;
            if (Has(s, "đấu", "hình nộm", "trận", "xếp hạng", "pvp", "sân tập", "huấn luyện")) return UiIcon.Trophy;
            if (Has(s, "bộ não", " ai", "model")) return UiIcon.Sparkle;
            if (Has(s, "cài đặt", "âm thanh", "máy chủ", "chuyển máy")) return UiIcon.Gear;
            if (Has(s, "bếp", "nấu", "món", "quả", "ăn")) return UiIcon.Apple;
            if (Has(s, "vườn rau", "gieo", "hạt", "tưới", "thu hoạch")) return UiIcon.Leaf;
            if (Has(s, "tắm")) return UiIcon.Drop;
            if (Has(s, "ngủ", "đêm")) return UiIcon.Moon;
            if (Has(s, "quà", "thưởng")) return UiIcon.Gift;
            if (Has(s, "sổ", "nhật ký", "kỷ niệm", "chiêu")) return UiIcon.Book;
            if (Has(s, "trò", "chơi", "bóng")) return UiIcon.Ball;
            if (Has(s, "ốm", "khỏe", "thuốc")) return UiIcon.Plus;
            if (Has(s, "bia", "mộ", "tưởng nhớ", "tên", "trứng", "thân")) return UiIcon.Heart;
            if (Has(s, "lỗi", "chưa", "không")) return UiIcon.Info;
            return UiIcon.Paw;
        }

        /// <summary>Icon của dòng báo nhanh theo nội dung (Coin, tim, kỷ niệm, AI...).</summary>
        private static UiIcon ToastIcon(string text)
        {
            string s = (text ?? "").ToLowerInvariant();
            if (Has(s, "coin")) return UiIcon.Coin;
            if (Has(s, "kỷ niệm", "nhật ký", "sổ")) return UiIcon.Book;
            if (Has(s, "♥", "thân", "vui", "thương")) return UiIcon.Heart;
            if (Has(s, "bộ não", " ai ")) return UiIcon.Sparkle;
            if (Has(s, "tưới", "khát nước")) return UiIcon.Drop;
            if (Has(s, "hạt", "gieo", "cây", "quả")) return UiIcon.Leaf;
            if (Has(s, "thắng", "trận", "hạng")) return UiIcon.Trophy;
            if (Has(s, "lỗi", "chưa", "không", "hết", "mạng")) return UiIcon.Info;
            if (Has(s, "album", "ảnh")) return UiIcon.Camera;
            return UiIcon.Paw;
        }

        private static bool Has(string s, params string[] words)
        {
            foreach (string w in words)
                if (s.Contains(w)) return true;
            return false;
        }

        /// <summary>Đặt 1 chữ vào khung (neo giữa cha).</summary>
        private static void Box(Text t, Vector2 pos, Vector2 size) => Ui.Place(t.rectTransform, new Vector2(0.5f, 0.5f), pos, size);

        private static void Anchor(Transform t, Vector2 anchor)
        {
            var rt = (RectTransform)t;
            Vector2 pos = rt.anchoredPosition;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
        }

        /// <summary>Nút kẹo đặt ở `pos` (neo giữa cha).</summary>
        private static Button Btn(Transform parent, string label, UiStyle style, Vector2 pos, Vector2 size, int fontSize = 0, UiIcon? icon = null)
        {
            Button b = Ui.Button(parent, label, style, size, icon, fontSize);
            Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 0.5f), pos, size);
            return b;
        }

        /// <summary>Hàng gợi ý cuộn ngang (chip): chạm 1 chip thì `pick` nhận đúng chữ trên chip.</summary>
        private static void ChipRow(Transform parent, IList<string> chips, Vector2 pos, Vector2 size, Action<string> pick)
        {
            Image view = Ui.Img(parent, null, new Color(1f, 1f, 1f, 0.01f), "Chips");   // gần trong suốt nhưng vẫn nhận kéo
            view.raycastTarget = true;
            Ui.Place(view.rectTransform, new Vector2(0.5f, 0.5f), pos, size);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Ui.Node(view.rectTransform, "Content");
            content.anchorMin = new Vector2(0f, 0.5f);
            content.anchorMax = new Vector2(0f, 0.5f);
            content.pivot = new Vector2(0f, 0.5f);
            content.anchoredPosition = Vector2.zero;
            const int font = 32;
            const float gap = 14f;
            float x = 0f, h = size.y - 8f;
            foreach (string chip in chips)
            {
                if (string.IsNullOrWhiteSpace(chip)) continue;
                string text = chip;
                float w = Mathf.Clamp(chip.Length * font * 0.56f + 64f, 140f, 360f);
                Button b = Ui.Button(content, text, UiStyle.Light, new Vector2(w, h), null, font);
                var rt = (RectTransform)b.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(x, 0f);
                rt.sizeDelta = new Vector2(w, h);
                b.onClick.AddListener(() => pick?.Invoke(text));
                x += w + gap;
            }
            content.sizeDelta = new Vector2(Mathf.Max(size.x, x - gap), h);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view.rectTransform;
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 40f;
        }

        /// <summary>Khung cuộn dọc ở `pos` cỡ `size`; trả về phần nội dung (neo mép trên, cao `contentH`).</summary>
        private static RectTransform ScrollBox(Transform parent, Vector2 pos, Vector2 size, float contentH)
        {
            Image view = Ui.Img(parent, null, new Color(1f, 1f, 1f, 0.01f), "View");   // gần trong suốt nhưng vẫn nhận kéo
            view.raycastTarget = true;
            Ui.Place(view.rectTransform, new Vector2(0.5f, 0.5f), pos, size);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Ui.Node(view.rectTransform, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, Mathf.Max(contentH + 20f, size.y));
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view.rectTransform;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 40f;
            return content;
        }

        /// <summary>Ước số dòng chữ sẽ chiếm (chữ Việt trung bình ~0,5 cỡ chữ mỗi ký tự).</summary>
        private static float Lines(string text, int size, float width)
        {
            if (string.IsNullOrEmpty(text)) return 1f;
            float perLine = Mathf.Max(8f, width / (size * 0.54f));
            float lines = 0f;
            foreach (string part in text.Split('\n')) lines += Mathf.Max(1f, Mathf.Ceil(part.Length / perLine));
            return lines;
        }

        private static InputField Input(Transform parent, string placeholder, Vector2 pos, Vector2 size)
        {
            var root = Ui.Node(parent, "NameInput");
            root.gameObject.SetActive(false);   // gắn đủ thành phần rồi mới bật (InputField cần textComponent lúc bật)
            Ui.Place(root, new Vector2(0.5f, 0.5f), pos, size);
            Image border = Ui.Rounded(root, UiTheme.Side(UiStyle.Light), 34f, "Border");
            Ui.Stretch(border.rectTransform, -4f, -4f, -4f, -4f);
            Image bg = Ui.Rounded(root, UiTheme.Field, 30f, "Field");
            Ui.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            Text text = Ui.Label(root, "", 50, UiTheme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Stretch(text.rectTransform, 30f, 6f, 30f, 6f);
            text.supportRichText = false;
            Text hint = Ui.Label(root, placeholder, 44, new Color(UiTheme.InkSoft.r, UiTheme.InkSoft.g, UiTheme.InkSoft.b, 0.6f));
            Ui.Stretch(hint.rectTransform, 30f, 6f, 30f, 6f);
            var input = root.gameObject.AddComponent<InputField>();
            input.targetGraphic = bg;
            input.textComponent = text;
            input.placeholder = hint;
            input.characterLimit = PetNames.MaxLength;
            input.lineType = InputField.LineType.SingleLine;
            root.gameObject.SetActive(true);
            return input;
        }
    }

    /// <summary>Ảnh (texture đọc từ file) thuộc 1 bong bóng: bong bóng bị hủy thì thả ảnh cho đỡ tốn RAM.</summary>
    public sealed class UiOwnedTextures : MonoBehaviour
    {
        public readonly List<Texture> Textures = new List<Texture>();

        private void OnDestroy()
        {
            foreach (Texture t in Textures)
                if (t != null) Destroy(t);
            Textures.Clear();
        }
    }

    /// <summary>Gọi 1 hàm mỗi frame (chữ tự cập nhật / toast mờ dần của GardenUi). Tự hết khi GameObject bị hủy.</summary>
    public sealed class UiTicker : MonoBehaviour
    {
        public Action Tick;

        private void Update() => Tick?.Invoke();
    }
}
