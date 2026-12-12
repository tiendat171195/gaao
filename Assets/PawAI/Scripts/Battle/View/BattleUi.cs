using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Phần giao diện dùng chung cho màn đấu, săn quái, đi dạo (Phase 18): thẻ kính mờ chạy ngang màn, huy hiệu hệ (icon + màu),
    /// cần điều khiển hiện ở chỗ ngón tay, viên thuốc gợi ý, chữ to có viền, thẻ kết quả có dải màu + huy chương + tới 3 nút.
    /// Chỉ dựng hình — không có luật.
    /// </summary>
    public static class BattleUi
    {
        public static readonly Color GlassColor = new Color(0.1f, 0.07f, 0.17f, 0.6f);
        public static readonly Color PillColor = new Color(0.1f, 0.07f, 0.16f, 0.68f);

        /// <summary>Thẻ kính mờ bo góc chạy ngang màn (trên: a0 = (0, 1), a1 = (1, 1); dưới: a0 = (0, 0), a1 = (1, 0)), cách 2 mép 16.</summary>
        public static RectTransform Glass(Transform parent, string name, Vector2 a0, Vector2 a1, Vector2 pos, float height)
        {
            RectTransform rt = Ui.Node(parent, name);
            rt.anchorMin = a0;
            rt.anchorMax = a1;
            rt.pivot = new Vector2(0.5f, a0.y);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(-32f, height);
            Image back = Ui.Rounded(rt, GlassColor, 44f, "Back");
            Ui.Stretch(back.rectTransform);
            Image line = Ui.Rounded(back.rectTransform, new Color(1f, 1f, 1f, 0.08f), 40f, "Shine");   // nửa trên sáng hơn chút = mặt kính
            Ui.Stretch(line.rectTransform, 6f, height * 0.5f, 6f, 6f);
            return rt;
        }

        /// <summary>Viên thuốc kính mờ (gợi ý, đợt quái, la bàn...).</summary>
        public static Image Pill(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string name = "Pill")
        {
            Image img = Ui.Rounded(parent, PillColor, Mathf.Min(size.y * 0.5f, 44f), name);
            Ui.Place(img.rectTransform, anchor, pos, size);
            return img;
        }

        /// <summary>Chữ trắng có viền tối (đọc rõ trên cảnh 3D).</summary>
        public static Text Outlined(Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, float px = 2.5f)
        {
            Text t = Ui.Label(parent, text, size, color, align, true);
            return Ui.Outlined(t, new Color(0.12f, 0.05f, 0.08f, 0.62f), px);
        }

        public static UiIcon IconOf(BattleElement e) =>
            e == BattleElement.Fire ? UiIcon.Flame : e == BattleElement.Water ? UiIcon.Drop : e == BattleElement.Light ? UiIcon.Sun
          : e == BattleElement.Steel ? UiIcon.Shield : e == BattleElement.Shadow ? UiIcon.Moon : UiIcon.Paw;

        public static UiStyle StyleOf(BattleElement e) =>
            e == BattleElement.Fire ? UiStyle.Coral : e == BattleElement.Water ? UiStyle.Sky : e == BattleElement.Light ? UiStyle.Sun
          : e == BattleElement.Steel ? UiStyle.Teal : e == BattleElement.Shadow ? UiStyle.Grape : UiStyle.Mint;

        /// <summary>Huy hiệu tròn (vòng trắng + đĩa màu + icon). Trả đĩa màu (đổi màu sau bằng Paint).</summary>
        public static Image Badge(RectTransform parent, out Image icon, Vector2 anchor, Vector2 pos, float size, UiIcon ic, UiStyle style)
        {
            RectTransform b = Ui.Node(parent, "Badge");
            Ui.Place(b, anchor, pos, new Vector2(size, size));
            Image ring = Ui.Rounded(b, Color.white, size * 0.5f, "Ring");
            Ui.Stretch(ring.rectTransform);
            float inset = Mathf.Round(size * 0.07f);
            Image disc = Ui.Rounded(b, UiTheme.Main(style), size * 0.5f - inset, "Disc");
            Ui.Stretch(disc.rectTransform, inset, inset, inset, inset);
            icon = Ui.Icon(disc.rectTransform, ic, Color.white, size * 0.54f);
            Ui.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.54f, size * 0.54f));
            return disc;
        }

        /// <summary>Huy hiệu hệ: màu + icon theo hệ (không hệ = dấu chân xanh lá).</summary>
        public static Image Element(RectTransform parent, out Image icon, Vector2 anchor, Vector2 pos, BattleElement e, float size = 116f) =>
            Badge(parent, out icon, anchor, pos, size, IconOf(e), StyleOf(e));

        public static void Paint(Image disc, Image icon, BattleElement e)
        {
            if (disc == null) return;
            disc.color = UiTheme.Main(StyleOf(e));
            if (icon != null) icon.sprite = UiIcons.Get(IconOf(e));
        }

        // ------------------------------------------------------------------ cần điều khiển

        /// <summary>Cần điều khiển ảo: vòng mờ ở chỗ đặt ngón tay + núm tròn theo ngón tay (pixel màn hình).</summary>
        public sealed class Stick
        {
            private readonly Canvas _canvas;
            private readonly RectTransform _base, _knob;

            public Stick(Canvas canvas)
            {
                _canvas = canvas;
                Transform full = canvas.transform;
                _base = Ui.Node(full, "StickBase");
                _base.anchorMin = _base.anchorMax = Vector2.zero;
                _base.sizeDelta = new Vector2(300f, 300f);
                Image glow = Ui.Img(_base, UiSprites.SoftGlow(), new Color(0f, 0f, 0f, 0.22f), "Glow");
                Ui.Stretch(glow.rectTransform, -40f, -40f, -40f, -40f);
                Image fill = Ui.Img(_base, UiSprites.Dot(), new Color(1f, 1f, 1f, 0.12f), "Fill");
                Ui.Stretch(fill.rectTransform);
                Image ring = Ui.Img(_base, UiSprites.Ring(6), new Color(1f, 1f, 1f, 0.55f), "Ring");
                Ui.Stretch(ring.rectTransform);
                _knob = Ui.Node(full, "StickKnob");
                _knob.anchorMin = _knob.anchorMax = Vector2.zero;
                _knob.sizeDelta = new Vector2(150f, 150f);
                Image ks = Ui.Img(_knob, UiSprites.SoftGlow(), new Color(0f, 0f, 0f, 0.25f), "Shadow");
                Ui.Stretch(ks.rectTransform, -22f, -30f, -22f, -14f);
                Image kd = Ui.Img(_knob, UiSprites.Dot(), new Color(1f, 1f, 1f, 0.88f), "Disc");
                Ui.Stretch(kd.rectTransform);
                Image kg = Ui.Img(_knob, UiSprites.Dot(), new Color(1f, 1f, 1f, 0.55f), "Gloss");
                Ui.Stretch(kg.rectTransform, 30f, 70f, 30f, 14f);
                Show(false);
            }

            public void Set(bool active, Vector2 basePos, Vector2 knobPos)
            {
                Show(active);
                if (!active) return;
                float k = _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f;
                _base.anchoredPosition = basePos * k;
                _knob.anchoredPosition = knobPos * k;
            }

            private void Show(bool on)
            {
                if (_base.gameObject.activeSelf != on) _base.gameObject.SetActive(on);
                if (_knob.gameObject.activeSelf != on) _knob.gameObject.SetActive(on);
            }
        }

        // ------------------------------------------------------------------ thẻ "cách chơi" (lần đầu vào 1 màn)

        /// <summary>1 dòng của thẻ cách chơi: icon + thao tác (chữ đậm) + tác dụng.</summary>
        public readonly struct HowToRow
        {
            public readonly UiIcon Icon;
            public readonly string Head, Text;

            public HowToRow(UiIcon icon, string head, string text)
            {
                Icon = icon;
                Head = head;
                Text = text;
            }
        }

        /// <summary>
        /// Thẻ "cách chơi" giữa màn (lần đầu vào sân tập / đấu / săn quái / đi dạo; màn tạm dừng tới khi bấm): dải tiêu đề tím,
        /// mỗi dòng 1 đĩa màu có icon + thao tác + tác dụng, nút "Vào thôi!". Trả lớp phủ (tự hủy khi bấm).
        /// </summary>
        public static GameObject HowTo(Transform canvas, string title, IList<HowToRow> rows, Action onClose)
        {
            RectTransform layer = Ui.Node(canvas, "HowTo");
            Ui.Stretch(layer);
            Ui.Dim(layer, new Color(0.06f, 0.04f, 0.1f, 0.62f));
            int n = rows != null ? rows.Count : 0;
            const float rowH = 124f;
            float h = 190f + n * rowH + 170f;
            RectTransform card = Ui.Card(layer, new Vector2(960f, h), UiTheme.Paper, 46f);
            Ui.Place(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, h));
            Ui.Ribbon(card, title, UiStyle.Grape, 130f, 56);
            for (int i = 0; i < n; i++)
            {
                HowToRow r = rows[i];
                float y = -170f - i * rowH - rowH * 0.5f;
                if (i > 0) Ui.Divider(card, h * 0.5f + y + rowH * 0.5f, 840f);
                UiStyle st = UiTheme.Cycle[i % UiTheme.Cycle.Length];
                Image disc = Ui.Rounded(card, UiTheme.Main(st), 44f, "Disc");
                Ui.Place(disc.rectTransform, new Vector2(0f, 1f), new Vector2(100f, y), new Vector2(88f, 88f));
                Image ic = Ui.Icon(disc.rectTransform, r.Icon, UiTheme.TextOn(st), 50f);
                Ui.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(50f, 50f));
                Text head = Ui.Fit(Ui.Label(card, r.Head, 36, UiTheme.Ink, TextAnchor.LowerLeft, true), 22);
                Ui.Place(head.rectTransform, new Vector2(0f, 1f), new Vector2(170f + 360f, y + 22f), new Vector2(720f, 48f));
                Text body = Ui.Fit(Ui.Label(card, r.Text, 29, UiTheme.InkSoft, TextAnchor.UpperLeft), 18);
                Ui.Place(body.rectTransform, new Vector2(0f, 1f), new Vector2(170f + 360f, y - 26f), new Vector2(720f, 50f));
            }
            Button go = Ui.Button(card, "Vào thôi!", UiStyle.Coral, new Vector2(460f, 112f), UiIcon.Play, 40);
            Ui.Place((RectTransform)go.transform, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(460f, 112f));
            go.onClick.AddListener(() =>
            {
                UnityEngine.Object.Destroy(layer.gameObject);
                onClose?.Invoke();
            });
            return layer.gameObject;
        }

        /// <summary>Cách đánh (đấu tập / thám hiểm): 6 thao tác.</summary>
        public static HowToRow[] FightRows() => new[]
        {
            new HowToRow(UiIcon.Paw, "Chạm", "cắn nhanh — chạm liên tục thành combo"),
            new HowToRow(UiIcon.Bolt, "Giữ rồi thả", "gồng lực húc mạnh, phá được thế đỡ"),
            new HowToRow(UiIcon.Up, "Vuốt lên", "nhảy lên rồi bổ từ trên xuống"),
            new HowToRow(UiIcon.Shield, "Vuốt xuống", "đỡ đòn — đỡ đúng lúc là phản công"),
            new HowToRow(UiIcon.Next, "Vuốt ngang", "né sang bên — né đẹp rồi đánh trả là chí mạng"),
            new HowToRow(UiIcon.Sparkle, "Vẽ hình", "ra chiêu hệ; đầy Nộ thì vẽ Tuyệt chiêu"),
        };

        /// <summary>Sân tập: học chiêu theo bóng mờ.</summary>
        public static HowToRow[] TrainingRows() => new[]
        {
            new HowToRow(UiIcon.Eye, "Làm theo bóng mờ", "bóng mờ giữa màn chỉ cách ra chiêu đang học"),
            new HowToRow(UiIcon.Star, "10 chấm vàng", "làm đúng 10 lần là bé thuộc chiêu đó"),
            new HowToRow(UiIcon.Shield, "Hình nộm vung tay", "vuốt XUỐNG để đỡ đòn"),
            new HowToRow(UiIcon.Check, "Xong", "bấm Xong ở góc trên để về vườn"),
        };

        /// <summary>Săn quái: chạy né + bé tự đánh + 3 nút chiêu.</summary>
        public static HowToRow[] HuntRows() => new[]
        {
            new HowToRow(UiIcon.Paw, "Kéo ngón tay", "bé chạy theo hướng kéo — né vùng đỏ dưới chân"),
            new HowToRow(UiIcon.Sword, "Thả tay ra", "bé tự đánh con quái gần nhất"),
            new HowToRow(UiIcon.Paw, "Nút Vồ", "đòn nặng riêng của loài — nút sáng vàng là có quái đang hở, vồ đau gần gấp đôi"),
            new HowToRow(UiIcon.Bolt, "Né sát vùng đỏ", "đòn kế tiếp là PHẢN ĐÒN chí mạng · đánh liên tục để lên chuỗi"),
            new HowToRow(UiIcon.Flame, "3 nút chiêu", "chiêu hệ (khắc hệ quái thì đau hơn), thủ hệ, Tuyệt chiêu khi đầy Nộ"),
            new HowToRow(UiIcon.Trophy, "Xem mục tiêu màn", "hạ quái, hái quả, giữ tổ chim... còn nhiều máu thì nhiều sao"),
        };

        /// <summary>Đi dạo: nhìn bằng mắt bé.</summary>
        public static HowToRow[] WalkRows() => new[]
        {
            new HowToRow(UiIcon.Up, "Kéo lên / xuống", "bé đi tới / lùi lại"),
            new HowToRow(UiIcon.Next, "Kéo ngang", "xoay đầu nhìn quanh"),
            new HowToRow(UiIcon.Pin, "Chạm món đồ, mặt đất", "bé tự đi tới đó nhặt hoa, hạt giống, Coin"),
            new HowToRow(UiIcon.Compass, "La bàn", "dấu ? là điểm mốc lạ gần đây — đi tìm nhé"),
            new HowToRow(UiIcon.Map, "Bản đồ nhỏ", "chạm để mở bản đồ to, chọn nơi bé tự đi tới"),
        };

        // ------------------------------------------------------------------ thẻ kết quả

        /// <summary>Kiểu màu + icon huy chương theo tiêu đề: thắng = xanh lá + cúp vàng, thua = hồng + tim, hòa = xanh trời, còn lại = tím + sao.</summary>
        public static void ResultLook(string title, out UiStyle style, out UiIcon icon, out UiStyle medal)
        {
            string lower = (title ?? "").ToLowerInvariant();
            if (lower.Contains("thắng"))
            {
                style = UiStyle.Mint;
                icon = UiIcon.Trophy;
                medal = UiStyle.Gold;
            }
            else if (lower.Contains("thua") || lower.Contains("kiệt sức"))
            {
                style = UiStyle.Rose;
                icon = UiIcon.Heart;
                medal = UiStyle.Rose;
            }
            else if (lower.Contains("hòa"))
            {
                style = UiStyle.Sky;
                icon = UiIcon.Star;
                medal = UiStyle.Sky;
            }
            else
            {
                style = UiStyle.Grape;
                icon = UiIcon.Star;
                medal = UiStyle.Sun;
            }
        }

        /// <summary>Icon cho nút kết quả theo chữ trên nút.</summary>
        private static UiIcon? ButtonIcon(string label)
        {
            string l = (label ?? "").ToLowerInvariant();
            if (l.Contains("vườn") || l.Contains("về nhà")) return UiIcon.Home;
            if (l.Contains("lại")) return UiIcon.Play;
            if (l.Contains("tiếp")) return UiIcon.Next;
            return null;
        }

        /// <summary>
        /// Thẻ kết quả giữa màn (phủ cả canvas, chặn chạm): dải màu tiêu đề + huy chương nhô lên trên mép thẻ, nội dung, tới 3 nút.
        /// 1 nút = nút cam giữa; 2 nút = "Về vườn" trắng + nút cam; 3 nút = nút cuối (đi tiếp) cam cả hàng trên, 2 nút còn lại hàng dưới.
        /// </summary>
        public static GameObject ResultCard(Transform canvas, string title, string body, IList<KeyValuePair<string, Action>> buttons)
        {
            RectTransform layer = Ui.Node(canvas, "Result");
            Ui.Stretch(layer);
            Ui.Dim(layer, new Color(0.06f, 0.04f, 0.1f, 0.6f));
            ResultLook(title, out UiStyle style, out UiIcon icon, out UiStyle medalStyle);
            int n = Mathf.Clamp(buttons != null ? buttons.Count : 0, 0, 3);
            int lines = string.IsNullOrEmpty(body) ? 1 : body.Split('\n').Length;
            float bodyH = Mathf.Clamp((lines + 1) * 46f + 40f, 220f, 820f), rowsH = n == 3 ? 286f : n > 0 ? 150f : 40f;
            float h = 230f + bodyH + rowsH;
            RectTransform card = Ui.Card(layer, new Vector2(940f, h), UiTheme.Paper, 46f);
            Ui.Place(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940f, h));
            Text head = Ui.Ribbon(card, title, style, 160f, 66);
            Ui.Stretch(head.rectTransform, 40f, 10f, 40f, 62f);
            RectTransform medal = Ui.Node(card, "Medal");
            Ui.Place(medal, new Vector2(0.5f, 1f), new Vector2(0f, 34f), new Vector2(150f, 150f));
            Ui.ShadowFor(medal, 75f, 0.25f, 8f);
            Badge(medal, out _, new Vector2(0.5f, 0.5f), Vector2.zero, 150f, icon, medalStyle);
            medal.gameObject.AddComponent<UiPop>().From = 0.3f;
            Text b = Ui.Label(card, body, 36, UiTheme.Ink);
            b.lineSpacing = 1.15f;
            Ui.Place(b.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -190f - bodyH * 0.5f), new Vector2(860f, bodyH));
            b.resizeTextForBestFit = true;
            b.resizeTextMinSize = 24;
            b.resizeTextMaxSize = 36;
            b.verticalOverflow = VerticalWrapMode.Truncate;
            float bottom = -h * 0.5f;
            if (n == 1) Btn(card, buttons[0], UiStyle.Coral, new Vector2(0f, bottom + 92f), new Vector2(520f, 118f));
            else if (n == 2)
            {
                Btn(card, buttons[0], UiStyle.Light, new Vector2(-218f, bottom + 92f), new Vector2(404f, 118f));
                Btn(card, buttons[1], UiStyle.Coral, new Vector2(218f, bottom + 92f), new Vector2(404f, 118f));
            }
            else if (n == 3)
            {
                Btn(card, buttons[2], UiStyle.Coral, new Vector2(0f, bottom + 228f), new Vector2(840f, 118f));
                Btn(card, buttons[0], UiStyle.Light, new Vector2(-218f, bottom + 92f), new Vector2(404f, 112f));
                Btn(card, buttons[1], UiStyle.Sky, new Vector2(218f, bottom + 92f), new Vector2(404f, 112f));
            }
            return layer.gameObject;
        }

        private static void Btn(RectTransform card, KeyValuePair<string, Action> kv, UiStyle style, Vector2 pos, Vector2 size)
        {
            Button b = Ui.Button(card, kv.Key, style, size, ButtonIcon(kv.Key), 40);
            Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 0.5f), pos, size);
            Action act = kv.Value;
            b.onClick.AddListener(() => act?.Invoke());
        }
    }
}
