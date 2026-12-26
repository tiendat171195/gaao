using System;
using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    public static partial class GardenUi
    {
        private const float MailW = 960f, MailH = 1240f;

        /// <summary>
        /// Hòm thư (GDD G93, Dat 26/12: "hộp thư giờ sẽ chứa thông báo thật"): danh sách thư mới nhất ở trên, thư chưa đọc có chấm đỏ + chữ đậm. Chạm 1 thư để đọc.
        /// </summary>
        public static void ShowMail(NoticeService mail, string open = null)
        {
            if (mail == null) return;
            if (open != null && mail.Find(open) != null)
            {
                MailLetter(mail, mail.Find(open));
                return;
            }
            RectTransform area = Bubble("Mail");
            if (area == null) return;
            int n = mail.Items.Count;
            const float RowH = 142f;
            bool anyRead = mail.Unread < n;
            float foot = anyRead ? 164f : 40f, h = n == 0 ? 640f : Mathf.Min(MailH, HeadH + n * RowH + 24f + foot), top = h * 0.5f;
            RectTransform card = BubbleCard(area, new Vector2(MailW, h));
            Head(card, "Hòm thư", Close, UiIcon.Mail);
            if (n == 0)
            {
                Ui.Disc(card, UiIcon.Mail, 150f, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), false, false);
                Text none = Ui.Label(card, "Chưa có thư nào", 42, UiTheme.Ink, TextAnchor.MiddleCenter, true);
                Box(none, new Vector2(0f, -90f), new Vector2(800f, 60f));
                Text why = Ui.Label(card, "Tin của game sẽ nằm ở đây: bản cập nhật, bảo trì, mùa battle pass mới.", 30, UiTheme.InkSoft);
                Box(why, new Vector2(0f, -168f), new Vector2(760f, 90f));
                return;
            }
            float listTop = top - HeadH, bottom = -top + foot;
            RectTransform list = ScrollBox(card, new Vector2(0f, (listTop + bottom) * 0.5f), new Vector2(MailW - 48f, listTop - bottom), n * RowH);
            for (int i = 0; i < n; i++) MailRow(mail, list, mail.Items[i], -(i + 0.5f) * RowH, RowH - 14f);
            if (!anyRead) return;
            Button clear = Btn(card, "Xóa thư đã đọc", UiStyle.Light, new Vector2(0f, -top + 90f), new Vector2(868f, 104f), 36);
            clear.onClick.AddListener(() =>
            {
                int gone = mail.DeleteRead();
                ShowMail(mail);
                Toast("Đã xóa " + gone + " thư");
            });
        }

        private static void MailRow(NoticeService mail, RectTransform list, Notice n, float y, float h)
        {
            RectTransform row = Ui.Node(list, "Letter");
            Ui.Place(row, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(868f, h));
            Image edge = Ui.Rounded(row, Prim.Hex("#DCC092"), 30f, "Edge");
            Ui.Stretch(edge.rectTransform);
            edge.raycastTarget = true;
            Image face = Ui.Rounded(row, n.Read ? UiTheme.PaperOff : UiTheme.Card, 27f, "Face");
            Ui.Stretch(face.rectTransform, 3f, 7f, 3f, 3f);
            Ui.Disc(row, MailIcon(n), 72f, new Vector2(0f, 0.5f), new Vector2(66f, 2f), false, !n.Read);
            if (!n.Read)
            {
                Image dot = Ui.Img(row, UiSprites.Dot(), UiTheme.Main(UiStyle.Rose), "Unread");
                Ui.Place(dot.rectTransform, new Vector2(0f, 1f), new Vector2(104f, -28f), new Vector2(26f, 26f));
            }
            const float Left = 128f, When = 150f;
            float tw = 868f - Left - When - 20f;
            Text t = Ui.Fit(Ui.Label(row, n.Title, 34, n.Read ? UiTheme.InkSoft : UiTheme.Ink, TextAnchor.MiddleLeft, !n.Read), 24);
            Ui.Place(t.rectTransform, new Vector2(0f, 0.5f), new Vector2(Left + tw * 0.5f, 24f), new Vector2(tw, 48f));
            Text when = Ui.Label(row, MailWhen(n.AtUtc), 25, UiTheme.InkSoft, TextAnchor.MiddleRight);
            Ui.Place(when.rectTransform, new Vector2(1f, 0.5f), new Vector2(-When * 0.5f - 22f, 24f), new Vector2(When, 40f));
            string line = (n.Body ?? "").Replace('\n', ' ');
            if (line.Length > 52) line = line.Substring(0, line.LastIndexOf(' ', 50) > 20 ? line.LastIndexOf(' ', 50) : 50) + "…";
            Text s = Ui.Fit(Ui.Label(row, line, 27, UiTheme.InkSoft, TextAnchor.MiddleLeft), 20);
            Ui.Place(s.rectTransform, new Vector2(0f, 0.5f), new Vector2(Left + (868f - Left - 24f) * 0.5f, -26f), new Vector2(868f - Left - 24f, 42f));
            var b = row.gameObject.AddComponent<Button>();
            b.targetGraphic = edge;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => MailLetter(mail, n));
        }

        private static UiIcon MailIcon(Notice n) => n.Id.StartsWith("s:", StringComparison.Ordinal) ? UiIcon.Mail : UiIcon.Pass;

        private static string MailWhen(DateTime utc)
        {
            DateTime d = utc.ToLocalTime();
            return d.Day + "/" + d.Month + " " + d.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static void MailLetter(NoticeService mail, Notice n)
        {
            const float W = MailW - 112f;
            float textH = Lines(n.Body, 33, W) * 33f * 1.42f + 16f, shown = Mathf.Clamp(textH, 160f, 760f);
            float h = HeadH + 128f + shown + 176f, top = h * 0.5f;
            RectTransform area = Bubble("Letter");
            if (area == null) return;
            mail.MarkRead(n.Id);
            RectTransform card = BubbleCard(area, new Vector2(MailW, h));
            Head(card, "Hòm thư", Close, UiIcon.Mail);
            Text t = Ui.Fit(Ui.Label(card, n.Title, 42, UiTheme.Ink, TextAnchor.MiddleLeft, true), 26);
            Box(t, new Vector2(0f, top - HeadH - 34f), new Vector2(W, 60f));
            Text when = Ui.Label(card, MailWhen(n.AtUtc), 27, UiTheme.InkSoft, TextAnchor.MiddleLeft);
            Box(when, new Vector2(0f, top - HeadH - 84f), new Vector2(W, 38f));
            RectTransform box = ScrollBox(card, new Vector2(0f, top - HeadH - 120f - shown * 0.5f), new Vector2(W, shown), textH - 20f);
            Text body = Ui.Label(box, n.Body, 33, UiTheme.Ink, TextAnchor.UpperLeft);
            body.supportRichText = false;
            body.lineSpacing = 1.08f;
            Ui.Stretch(body.rectTransform);
            float by = -top + 90f;
            Btn(card, "Quay lại", UiStyle.Light, new Vector2(-222f, by), new Vector2(424f, 104f), 36, UiIcon.Back).onClick.AddListener(() => ShowMail(mail));
            Btn(card, "Xóa thư", UiStyle.Light, new Vector2(222f, by), new Vector2(424f, 104f), 36, UiIcon.Close).onClick.AddListener(() =>
            {
                mail.Delete(n.Id);
                ShowMail(mail);
            });
        }
    }
}
