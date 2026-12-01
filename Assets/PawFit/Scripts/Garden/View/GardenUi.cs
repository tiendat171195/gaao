using System;
using System.Collections.Generic;
using PawFit.Core.Audio;
using PawFit.Core.Unity;
using PawFit.Pet;
using UnityEngine;
using UnityEngine.UI;

namespace PawFit.Garden.View
{
    /// <summary>
    /// Giao diện vườn dựng bằng code (uGUI, không cần prefab; Phase 18 làm lại theo bộ giao diện chung <see cref="Ui"/>):
    /// thẻ đặt tên, thẻ chữ, thẻ lựa chọn (nút kẹo), thẻ tự cập nhật (tìm trận, tải AI, quảng cáo), album ảnh, dòng báo nhanh (toast) ở trên,
    /// mẹo dạng bong bóng ở dưới. Thẻ hiện nảy trên lớp tối, có bóng đổ, icon tự chọn theo tiêu đề. Đang mở thẻ thì vườn bỏ qua chạm.
    /// </summary>
    public static partial class GardenUi
    {
        private static Canvas _canvas;
        private static RectTransform _safe;
        private static GameObject _open;
        private static GameObject _toast;
        private static GameObject _tip;

        /// <summary>Đang có bảng mở (vườn không nhận chạm).</summary>
        public static bool IsOpen => _open != null;

        /// <summary>
        /// Hỏi tên thú mới (trứng vừa nở) — cũng dùng để gõ biệt danh / mã chuyển máy (đổi `placeholder`).
        /// `done` nhận chữ người chơi gõ (logic tự chuẩn hóa).
        /// </summary>
        public static void AskName(string title, Action<string> done, string placeholder = "Tên bé...")
        {
            RectTransform area = Modal("NamePrompt", false);
            RectTransform card = Ui.Card(area, new Vector2(900f, 620f));
            Center(card, new Vector2(0f, 180f));
            Badge(card, UiIcon.Heart, UiStyle.Coral);
            Text t = Ui.Fit(Ui.Label(card, title, 52, UiTheme.Ink, TextAnchor.MiddleCenter, true), 28);
            Box(t, new Vector2(0f, 150f), new Vector2(800f, 150f));
            InputField input = Input(card, placeholder, new Vector2(0f, -10f), new Vector2(740f, 124f));
            Button ok = Btn(card, "Xong", UiStyle.Mint, new Vector2(0f, -190f), new Vector2(420f, 124f), 52, UiIcon.Check);
            ok.onClick.AddListener(() =>
            {
                string name = input.text;
                Close();
                done?.Invoke(name);
            });
            input.ActivateInputField();   // điện thoại: bật bàn phím luôn
        }

        /// <summary>
        /// Thẻ có vài lựa chọn (vd chạm hình nộm: Huấn luyện / Đấu / Thôi; quầy hàng: các món + quảng cáo + Thôi).
        /// Nút cuối luôn là nút sáng (Thôi). `enabled[i] == false` thì nút đó xám, không bấm được (vd thiếu Coin).
        /// Bấm nút nào thì thẻ đóng rồi `chosen` nhận chỉ số nút đó. Nhiều nút quá thì danh sách nút cuộn được.
        /// </summary>
        public static void ShowChoice(string title, string body, string[] options, Action<int> chosen, bool[] enabled = null)
        {
            int n = options.Length;
            bool many = n > 4;
            float bh = many ? 104f : 118f, gap = many ? 16f : 20f, step = bh + gap;
            float bodyH = string.IsNullOrEmpty(body) ? 0f : Mathf.Clamp(Lines(body, 34, 800f) * 34f * 1.25f + 24f, 70f, 520f);
            float head = 190f + bodyH;
            float listH = n * step;
            float maxList = 1240f - bodyH;
            bool scroll = listH > maxList;
            float shownList = scroll ? maxList : listH;
            float h = head + shownList + 70f, top = h * 0.5f;

            RectTransform area = Modal("Choice", false);
            RectTransform card = Ui.Card(area, new Vector2(940f, h));
            Center(card, Vector2.zero);
            Badge(card, IconFor(title), UiStyle.Coral);
            Text t = Ui.Fit(Ui.Label(card, title, 54, UiTheme.Ink, TextAnchor.MiddleCenter, true), 30);
            Box(t, new Vector2(0f, top - 118f), new Vector2(840f, 90f));
            if (bodyH > 0f)
            {
                Text b = Ui.Label(card, body, 34, UiTheme.InkSoft);
                b.lineSpacing = 1.05f;
                Box(b, new Vector2(0f, top - 172f - bodyH * 0.5f), new Vector2(820f, bodyH));
            }

            Transform list = card;
            float y0 = top - head - bh * 0.5f + 6f;
            if (scroll)   // nhiều nút: danh sách cuộn trong khung
            {
                RectTransform content = ScrollBox(card, new Vector2(0f, top - head - shownList * 0.5f), new Vector2(880f, shownList), listH);
                list = content;
                y0 = -bh * 0.5f - 6f;
            }
            var size = new Vector2(many ? 800f : 640f, bh);
            for (int i = 0; i < n; i++)
            {
                int index = i;
                bool on = enabled == null || i >= enabled.Length || enabled[i];
                UiStyle style = i == n - 1 && n > 1 ? UiStyle.Light : UiTheme.Cycle[i % UiTheme.Cycle.Length];
                Button btn = Btn(list, options[i], style, new Vector2(0f, y0 - i * step), size, many ? 36 : 42);
                if (scroll) Anchor(btn.transform, new Vector2(0.5f, 1f));
                if (!on)
                {
                    Ui.Restyle(btn, style, false);
                    continue;
                }
                btn.onClick.AddListener(() =>
                {
                    Close();
                    chosen?.Invoke(index);
                });
            }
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
            RectTransform area = Modal("Live", false, 0.72f);
            RectTransform card = Ui.Card(area, new Vector2(940f, h));
            Center(card, Vector2.zero);
            Image spinBack = Ui.Rounded(card, UiTheme.Main(UiStyle.Sky), 60f, "SpinBack");
            Ui.Place(spinBack.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(120f, 120f));
            Image spin = Ui.Img(spinBack.rectTransform, UiSprites.Ring(16), Color.white, "Spin");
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
                UiStyle style = i == n - 1 ? UiStyle.Light : UiTheme.Cycle[i % UiTheme.Cycle.Length];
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
            Ui.ShadowFor(root, 40f, 0.22f, 10f);
            Image back = Ui.Rounded(root, UiTheme.Card, 40f, "Back");
            Ui.Stretch(back.rectTransform);
            Image accent = Ui.Rounded(root, UiTheme.Main(UiStyle.Sun), 40f, "Accent");
            Ui.Place(accent.rectTransform, new Vector2(0f, 0.5f), new Vector2(64f, 0f), new Vector2(104f, 104f));
            Image paw = Ui.Icon(accent.rectTransform, UiIcon.Paw, Color.white, 64f);
            Ui.Place(paw.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 64f));
            Text head = Ui.Label(root, "Mẹo nhỏ", 30, UiTheme.Main(UiStyle.Coral), TextAnchor.UpperLeft, true);
            Ui.Stretch(head.rectTransform, 140f, 0f, 30f, 18f);
            Text body = Ui.Fit(Ui.Label(root, text, 33, UiTheme.Ink, TextAnchor.MiddleLeft), 22);
            Ui.Stretch(body.rectTransform, 140f, 14f, 30f, 56f);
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

        /// <summary>Dòng báo nhanh (vd "-25 Coin"): viên thuốc tối có icon ở trên màn, trượt xuống rồi mờ dần. Không chặn chạm.</summary>
        public static void Toast(string text, float seconds = 2.4f)
        {
            if (_toast != null) UnityEngine.Object.Destroy(_toast);
            float width = Mathf.Clamp(text.Length * 19f + 170f, 420f, 980f), height = text.Length > 46 ? 150f : 104f;
            RectTransform root = Ui.Node(Safe, "Toast");
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
            root.pivot = new Vector2(0.5f, 1f);
            root.sizeDelta = new Vector2(width, height);
            Ui.ShadowFor(root, height * 0.5f, 0.28f, 8f);
            Image back = Ui.Rounded(root, new Color(0.16f, 0.12f, 0.22f, 0.92f), height * 0.5f, "Back");
            Ui.Stretch(back.rectTransform);
            UiIcon icon = ToastIcon(text);
            Image disc = Ui.Rounded(root, UiTheme.Main(icon == UiIcon.Coin ? UiStyle.Sun : icon == UiIcon.Heart ? UiStyle.Rose : UiStyle.Sky), 38f, "Disc");
            Ui.Place(disc.rectTransform, new Vector2(0f, 0.5f), new Vector2(58f, 0f), new Vector2(76f, 76f));
            Image ic = Ui.Icon(disc.rectTransform, icon, Color.white, 48f);
            Ui.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48f, 48f));
            Text t = Ui.Fit(Ui.Label(root, text, 36, Color.white, TextAnchor.MiddleLeft, true), 22);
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

        /// <summary>Thẻ chữ to (vd thông tin bia mộ). Chạm ra ngoài hoặc bấm Đóng để đóng.</summary>
        public static void ShowCard(string title, string body)
        {
            float bodyH = Mathf.Clamp(Lines(body, 38, 800f) * 38f * 1.25f + 30f, 120f, 1100f);
            float h = 360f + bodyH, top = h * 0.5f;
            RectTransform area = Modal("Card", true);
            RectTransform card = Ui.Card(area, new Vector2(920f, h));
            Center(card, Vector2.zero);
            Badge(card, IconFor(title), UiStyle.Sky);
            Text t = Ui.Fit(Ui.Label(card, title, 56, UiTheme.Ink, TextAnchor.MiddleCenter, true), 30);
            Box(t, new Vector2(0f, top - 116f), new Vector2(840f, 100f));
            Text b = Ui.Label(card, body, 38, UiTheme.InkSoft);
            b.lineSpacing = 1.08f;
            Box(b, new Vector2(0f, top - 176f - bodyH * 0.5f), new Vector2(820f, bodyH));
            Btn(card, "Đóng", UiStyle.Light, new Vector2(0f, -top + 86f), new Vector2(420f, 108f), 40).onClick.AddListener(Close);
        }

        public static void Close()
        {
            if (_open != null) UnityEngine.Object.Destroy(_open);
            _open = null;
            foreach (Texture t in _albumTextures)   // ảnh của album (Phase 15.4) đọc từ file: thả ra cho đỡ tốn RAM
                if (t != null) UnityEngine.Object.Destroy(t);
            _albumTextures.Clear();
        }

        private static readonly List<Texture> _albumTextures = new List<Texture>();

        /// <summary>
        /// Thẻ có album ảnh (Phase 15.4, chạm bia mộ): tối đa 4 ảnh xếp 2 × 2 trong khung trắng có bóng, kèm chú thích, chữ bên dưới.
        /// Thẻ tự giữ ảnh, đóng thẻ là thả ra. Không có ảnh thì như ShowCard.
        /// </summary>
        public static void ShowAlbum(string title, string body, List<Texture2D> photos, List<string> captions)
        {
            if (photos == null || photos.Count == 0)
            {
                ShowCard(title, body);
                return;
            }
            int n = Mathf.Min(4, photos.Count);
            float grid = n > 2 ? 780f : 400f, h = 540f + grid, top = h * 0.5f;
            RectTransform area = Modal("Album", true);
            RectTransform card = Ui.Card(area, new Vector2(920f, h));
            Center(card, Vector2.zero);
            Badge(card, UiIcon.Heart, UiStyle.Rose);
            Text t = Ui.Fit(Ui.Label(card, title, 54, UiTheme.Ink, TextAnchor.MiddleCenter, true), 30);
            Box(t, new Vector2(0f, top - 114f), new Vector2(840f, 90f));
            for (int i = 0; i < n; i++)
            {
                int row = i / 2, col = i % 2;
                float x = n == 1 ? 0f : col == 0 ? -200f : 200f;
                float y = top - 180f - 180f - row * 390f;
                RectTransform frame = Ui.Node(card, "Frame");
                Ui.Place(frame, new Vector2(0.5f, 0.5f), new Vector2(x, y + 20f), new Vector2(330f, 330f));
                frame.localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? -2.5f : 2f));
                Ui.ShadowFor(frame, 18f, 0.25f, 8f);
                Image white = Ui.Rounded(frame, Color.white, 18f, "White");
                Ui.Stretch(white.rectTransform);
                var go = new GameObject("Photo", typeof(RectTransform));
                go.transform.SetParent(frame, false);
                Ui.Stretch((RectTransform)go.transform, 14f, 14f, 14f, 14f);
                var img = go.AddComponent<RawImage>();
                img.texture = photos[i];
                img.raycastTarget = false;
                _albumTextures.Add(photos[i]);
                string cap = captions != null && i < captions.Count ? captions[i] : null;
                if (!string.IsNullOrEmpty(cap))
                    Box(Ui.Fit(Ui.Label(card, cap, 28, UiTheme.InkSoft), 18), new Vector2(x, y - 172f), new Vector2(370f, 44f));
            }
            for (int i = n; i < photos.Count; i++)   // ảnh thừa (không hiện): thả luôn
                if (photos[i] != null) UnityEngine.Object.Destroy(photos[i]);
            Box(Ui.Fit(Ui.Label(card, body, 33, UiTheme.InkSoft), 22), new Vector2(0f, -top + 220f), new Vector2(840f, 170f));
            Btn(card, "Đóng", UiStyle.Light, new Vector2(0f, -top + 80f), new Vector2(420f, 104f), 40).onClick.AddListener(Close);
        }

        // ------------------------------------------------------------------ dựng chung

        private static Transform Root
        {
            get
            {
                if (_canvas == null) _safe = Ui.Canvas("PawFit_UI", 50, out _canvas);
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
        /// Mở 1 lớp mới (đóng lớp cũ): lớp tối phủ kín + khung vùng an toàn để đặt thẻ. closeOnDim = chạm ra ngoài thẻ là đóng.
        /// </summary>
        private static RectTransform Modal(string name, bool closeOnDim, float dim = 0.5f)
        {
            Close();
            Sfx.Play(SoundId.UiOpen, 0.3f);
            RectTransform layer = Ui.Node(Root, name);
            Ui.Stretch(layer);
            Image back = Ui.Dim(layer, new Color(UiTheme.DimBack.r, UiTheme.DimBack.g, UiTheme.DimBack.b, dim));
            if (closeOnDim)
            {
                var closer = back.gameObject.AddComponent<Button>();
                closer.targetGraphic = back;
                closer.transition = Selectable.Transition.None;
                closer.onClick.AddListener(Close);
            }
            RectTransform area = Ui.Node(layer, "Area");
            Ui.Stretch(area);
            area.gameObject.AddComponent<UiSafeArea>();
            _open = layer.gameObject;
            return area;
        }

        /// <summary>Đặt thẻ ở giữa vùng (dời `pos`).</summary>
        private static void Center(RectTransform card, Vector2 pos)
        {
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = pos;
        }

        /// <summary>Icon tròn to nhô lên giữa mép trên thẻ.</summary>
        private static void Badge(RectTransform card, UiIcon icon, UiStyle style)
        {
            RectTransform b = Ui.Node(card, "TopBadge");
            Ui.Place(b, new Vector2(0.5f, 1f), new Vector2(0f, 6f), new Vector2(132f, 132f));
            Ui.ShadowFor(b, 66f, 0.22f, 8f);
            Image ring = Ui.Rounded(b, Color.white, 66f, "Ring");
            Ui.Stretch(ring.rectTransform);
            Image disc = Ui.Rounded(b, UiTheme.Main(style), 56f, "Disc");
            Ui.Stretch(disc.rectTransform, 10f, 10f, 10f, 10f);
            Image ic = Ui.Icon(disc.rectTransform, icon, Color.white, 64f);
            Ui.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 64f));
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
            if (Has(s, "hạt", "gieo", "tưới", "cây", "quả")) return UiIcon.Leaf;
            if (Has(s, "thắng", "trận", "hạng")) return UiIcon.Trophy;
            if (Has(s, "lỗi", "chưa", "không", "hết", "mạng")) return UiIcon.Info;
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
            float perLine = Mathf.Max(8f, width / (size * 0.52f));
            float lines = 0f;
            foreach (string part in text.Split('\n')) lines += Mathf.Max(1f, Mathf.Ceil(part.Length / perLine));
            return lines;
        }

        private static InputField Input(Transform parent, string placeholder, Vector2 pos, Vector2 size)
        {
            var root = Ui.Node(parent, "NameInput");
            root.gameObject.SetActive(false);   // gắn đủ thành phần rồi mới bật (InputField cần textComponent lúc bật)
            Ui.Place(root, new Vector2(0.5f, 0.5f), pos, size);
            Image border = Ui.Rounded(root, UiTheme.Line, 34f, "Border");
            Ui.Stretch(border.rectTransform, -5f, -5f, -5f, -5f);
            Image bg = Ui.Rounded(root, Color.white, 30f, "Field");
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

    /// <summary>Gọi 1 hàm mỗi frame (chữ tự cập nhật / toast mờ dần của GardenUi). Tự hết khi GameObject bị hủy.</summary>
    public sealed class UiTicker : MonoBehaviour
    {
        public Action Tick;

        private void Update() => Tick?.Invoke();
    }
}
