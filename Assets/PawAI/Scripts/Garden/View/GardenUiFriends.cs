using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    /// <summary>1 hàng trong danh sách bạn (App soạn từ SocialService; giao diện không biết gì về mạng).</summary>
    public sealed class FriendRow
    {
        public string Id, Name;

        /// <summary>Dòng phụ ("Bé Bơ · Bạn thân", tin nhắn cuối...).</summary>
        public string Sub;
        public bool Online;
        public int Unread;

        /// <summary>Đang xin kết bạn với mình: hàng có nút Nhận + X.</summary>
        public bool Asking;
    }

    public sealed class FriendsPage
    {
        /// <summary>Đổi số này thì danh sách dựng lại.</summary>
        public int Version;
        public List<FriendRow> Asking = new List<FriendRow>(), Friends = new List<FriendRow>(), Sent = new List<FriendRow>();

        /// <summary>Hàng xóm của game (G114): đã là bạn / đang chơi quanh đây mà chưa quen. Nhóm riêng, không lẫn với bạn thật.</summary>
        public List<FriendRow> Near = new List<FriendRow>(), Around = new List<FriendRow>();

        /// <summary>Mã của mình, có gạch ("ABCD-EFGH"); null = chưa có (không mạng).</summary>
        public string Code;

        /// <summary>G116: "Cổng vườn đang mở"; null = không có hàng này.</summary>
        public string Gate;

        /// <summary>1 dòng dưới tiêu đề: đang chơi không mạng, lỗi máy chủ... null = không có.</summary>
        public string Note;
    }

    public sealed class FriendsActs
    {
        public Action<string> Open, Accept, Refuse;
        public Action Add, CopyCode, Gate;
    }

    /// <summary>1 tin trong khung nhắn tin.</summary>
    public sealed class FriendTalkLine
    {
        public bool Mine;

        /// <summary>Dòng ghi chuyện (qua thăm, kết quả đấu): nằm giữa, không có khung.</summary>
        public bool Event;
        public string Text;
        public string When;
    }

    public static partial class GardenUi
    {
        private const float FriendW = 960f, FriendH = 1240f;

        /// <summary>Danh sách bạn (G103): mã của mình + nút thêm bạn, lời mời đang chờ, rồi tới bạn. Chạm 1 bạn để xem / rủ chơi.</summary>
        public static void ShowFriends(Func<FriendsPage> page, FriendsActs acts)
        {
            RectTransform area = Bubble("Friends");
            if (area == null) return;
            RectTransform card = BubbleCard(area, new Vector2(FriendW, FriendH));
            Head(card, "Bạn bè", Close, UiIcon.Heart);
            RectTransform body = null;
            int shown = int.MinValue;
            void Fill()
            {
                FriendsPage p = page();
                if (p.Version == shown && body != null) return;
                shown = p.Version;
                if (body != null) UnityEngine.Object.Destroy(body.gameObject);
                body = Ui.Node(card, "Body");
                Ui.Stretch(body);
                FriendsBody(body, p, acts);
            }
            Fill();
            card.gameObject.AddComponent<UiTicker>().Tick = Fill;
        }

        private static void FriendsBody(RectTransform body, FriendsPage p, FriendsActs acts)
        {
            float top = FriendH * 0.5f - HeadH, left = -434f;
            if (p.Code != null)
            {
                Text label = Ui.Label(body, "Mã kết bạn của bạn", 27, UiTheme.InkSoft, TextAnchor.MiddleLeft);
                Box(label, new Vector2(left + 200f, top - 22f), new Vector2(400f, 36f));
                Text code = Ui.Label(body, p.Code, 52, UiTheme.Ink, TextAnchor.MiddleLeft, true);
                Box(code, new Vector2(left + 200f, top - 72f), new Vector2(400f, 62f));
                Btn(body, "Chép mã", UiStyle.Light, new Vector2(80f, top - 54f), new Vector2(210f, 96f), 32).onClick.AddListener(() => acts.CopyCode?.Invoke());
                Btn(body, "Thêm bạn", UiStyle.Mint, new Vector2(314f, top - 54f), new Vector2(240f, 96f), 34, UiIcon.Plus).onClick.AddListener(() => acts.Add?.Invoke());
                top -= 124f;
            }
            if (!string.IsNullOrEmpty(p.Gate))   // G116: đóng / mở cổng ngay từ đây, khỏi ra tận góc vườn
            {
                Button gate = Ui.Button(body, p.Gate, UiStyle.Light, new Vector2(868f, 84f), UiIcon.Home, 32, -1f, "Gate");
                Ui.Place((RectTransform)gate.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, top - 42f), new Vector2(868f, 84f));
                gate.onClick.AddListener(() => acts.Gate?.Invoke());
                top -= 100f;
            }
            if (!string.IsNullOrEmpty(p.Note))
            {
                float h = Lines(p.Note, 28, 868f) * 38f + 8f;
                Text note = Ui.Label(body, p.Note, 28, UiTheme.InkSoft, TextAnchor.MiddleLeft);
                Box(note, new Vector2(0f, top - h * 0.5f), new Vector2(868f, h));
                top -= h + 14f;
            }
            float bottom = -FriendH * 0.5f + 36f;
            int count = p.Asking.Count + p.Friends.Count + p.Near.Count + p.Sent.Count + p.Around.Count;
            if (count == 0)
            {
                float mid = (top + bottom) * 0.5f;
                Ui.Disc(body, UiIcon.Heart, 150f, new Vector2(0.5f, 0.5f), new Vector2(0f, mid + 70f), false, false);
                Text none = Ui.Label(body, "Chưa có bạn nào", 42, UiTheme.Ink, TextAnchor.MiddleCenter, true);
                Box(none, new Vector2(0f, mid - 70f), new Vector2(800f, 60f));
                Text why = Ui.Label(body, "Gửi mã của bạn cho bạn bè, hoặc bấm Thêm bạn rồi nhập mã của họ. Kết bạn xong là dẫn bé qua nhà nhau chơi được.", 30, UiTheme.InkSoft);
                Box(why, new Vector2(0f, mid - 172f), new Vector2(760f, 120f));
                return;
            }
            const float RowH = 142f, TitleH = 58f;
            bool alone = count == p.Friends.Count;
            int titles = (p.Asking.Count > 0 ? 1 : 0) + (p.Friends.Count > 0 && !alone ? 1 : 0) + (p.Near.Count > 0 ? 1 : 0) + (p.Sent.Count > 0 ? 1 : 0) + (p.Around.Count > 0 ? 1 : 0);
            RectTransform list = ScrollBox(body, new Vector2(0f, (top + bottom) * 0.5f), new Vector2(FriendW - 48f, top - bottom), count * RowH + titles * TitleH);
            float y = 0f;
            void Title(string t)
            {
                Text s = Ui.Label(list, t, 29, UiTheme.InkSoft, TextAnchor.MiddleLeft, true);
                Ui.Place(s.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y - TitleH * 0.5f), new Vector2(850f, 40f));
                y -= TitleH;
            }
            void Rows(List<FriendRow> rows)
            {
                foreach (FriendRow r in rows)
                {
                    FriendRowView(list, r, acts, y - RowH * 0.5f, RowH - 14f);
                    y -= RowH;
                }
            }
            if (p.Asking.Count > 0) Title("Muốn kết bạn với bạn");
            Rows(p.Asking);
            if (p.Friends.Count > 0 && !alone) Title("Bạn của bạn");
            Rows(p.Friends);
            if (p.Near.Count > 0) Title("Hàng xóm của game");
            Rows(p.Near);
            if (p.Sent.Count > 0) Title("Đã mời, chờ trả lời");
            Rows(p.Sent);
            if (p.Around.Count > 0) Title("Hàng xóm đang chơi quanh đây");
            Rows(p.Around);
        }

        private static void FriendRowView(RectTransform list, FriendRow r, FriendsActs acts, float y, float h)
        {
            const float W = 868f;
            RectTransform row = Ui.Node(list, "Friend");
            Ui.Place(row, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(W, h));
            Image edge = Ui.Rounded(row, Prim.Hex("#DCC092"), 30f, "Edge");
            Ui.Stretch(edge.rectTransform);
            edge.raycastTarget = true;
            Image face = Ui.Rounded(row, UiTheme.Card, 27f, "Face");
            Ui.Stretch(face.rectTransform, 3f, 7f, 3f, 3f);
            Ui.Disc(row, UiIcon.Paw, 76f, new Vector2(0f, 0.5f), new Vector2(66f, 2f));
            if (r.Online)   // chấm xanh: đang mở game
            {
                Image ring = Ui.Img(row, UiSprites.Dot(), UiTheme.Card, "OnlineRing");
                Ui.Place(ring.rectTransform, new Vector2(0f, 0.5f), new Vector2(96f, -28f), new Vector2(34f, 34f));
                Image dot = Ui.Img(row, UiSprites.Dot(), UiTheme.Main(UiStyle.Mint), "Online");
                Ui.Place(dot.rectTransform, new Vector2(0f, 0.5f), new Vector2(96f, -28f), new Vector2(24f, 24f));
            }
            const float Left = 128f;
            float right = r.Asking ? 300f : r.Unread > 0 ? 96f : 40f, tw = W - Left - right;
            Text name = Ui.Fit(Ui.Label(row, r.Name, 36, UiTheme.Ink, TextAnchor.MiddleLeft, true), 24);
            name.supportRichText = false;
            Ui.Place(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(Left + tw * 0.5f, 24f), new Vector2(tw, 48f));
            Text sub = Ui.Fit(Ui.Label(row, r.Sub, 27, UiTheme.InkSoft, TextAnchor.MiddleLeft), 20);
            sub.supportRichText = false;
            Ui.Place(sub.rectTransform, new Vector2(0f, 0.5f), new Vector2(Left + tw * 0.5f, -24f), new Vector2(tw, 42f));
            if (r.Asking)
            {
                Button yes = Ui.Button(row, "Nhận", UiStyle.Mint, new Vector2(170f, 84f), null, 32, -1f, "Accept");
                Ui.Place((RectTransform)yes.transform, new Vector2(1f, 0.5f), new Vector2(-200f, 2f), new Vector2(170f, 84f));
                yes.onClick.AddListener(() => acts.Accept?.Invoke(r.Id));
                Button no = Ui.IconButton(row, UiIcon.Close, UiStyle.Light, 80f, "Refuse");
                Ui.Place((RectTransform)no.transform, new Vector2(1f, 0.5f), new Vector2(-60f, 2f), new Vector2(80f, 84f));
                no.onClick.AddListener(() => acts.Refuse?.Invoke(r.Id));
                return;
            }
            if (r.Unread > 0) Ui.Badge(row, r.Unread > 9 ? "9+" : r.Unread.ToString(), new Vector2(1f, 0.5f), new Vector2(-54f, 2f), 50f);
            var b = row.gameObject.AddComponent<Button>();
            b.targetGraphic = edge;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() =>
            {
                Sfx.Play(SoundId.UiTap, 0.3f);
                acts.Open?.Invoke(r.Id);
            });
        }

        /// <summary>Chạm 1 bé khách trong vườn nhà mình (G116): 7 trò ngang hàng, cùng cỡ, cùng màu giấy. Chạm ra ngoài / X = thôi.</summary>
        public static void ShowGuest(string title, string sub, Action<MeetAct> ask)
        {
            RectTransform area = Bubble("Guest");
            if (area == null) return;
            const float W = 960f, H = 470f;
            RectTransform card = BubbleCard(area, new Vector2(W, H));
            Head(card, title, Close, UiIcon.Paw);
            float top = H * 0.5f - HeadH;
            Text s = Ui.Fit(Ui.Label(card, sub, 29, UiTheme.InkSoft, TextAnchor.MiddleCenter), 20);
            s.supportRichText = false;
            Box(s, new Vector2(0f, top - 16f), new Vector2(W - 90f, 42f));
            MeetAct[] acts = VisitHud.GardenActs;
            for (int i = 0; i < acts.Length; i++)
            {
                MeetAct act = acts[i];
                var size = new Vector2(214f, 108f);
                Button b = Ui.Button(card, VisitHud.NameOf(act), UiStyle.Light, size, VisitHud.IconOf(act), 26, -1f, "Act" + act);
                Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 0.5f), new Vector2((i < 4 ? i - 1.5f : i - 5f) * 222f, top - (i < 4 ? 100f : 220f)), size);
                b.onClick.AddListener(() =>
                {
                    Close();
                    ask?.Invoke(act);
                });
            }
        }

        /// <summary>Nhập mã kết bạn. `submit` nhận chữ vừa gõ + hàm trả lời (lỗi, null = xong thì thẻ tự đóng): sai mã thì chữ còn nguyên để sửa.</summary>
        public static void AskFriendCode(Action<string, Action<string>> submit, Action back)
        {
            RectTransform area = Bubble("FriendCode", top: true);
            if (area == null) return;
            RectTransform card = BubbleCard(area, new Vector2(900f, 590f), top: true);
            Head(card, "Thêm bạn", back ?? Close, UiIcon.Plus);
            InputField input = Input(card, "Mã 8 chữ / số", new Vector2(0f, 62f), new Vector2(740f, 124f));
            input.characterLimit = 12;
            Text say = Ui.Label(card, "Bạn của bạn xem mã ở mục Bạn bè trên máy họ", 29, UiTheme.InkSoft, TextAnchor.MiddleCenter);
            Box(say, new Vector2(0f, -52f), new Vector2(800f, 84f));
            Button ok = Btn(card, "Gửi lời mời", UiStyle.Mint, new Vector2(0f, -184f), new Vector2(460f, 120f), 44);
            GameObject self = _open;
            ok.onClick.AddListener(() =>
            {
                if (string.IsNullOrWhiteSpace(input.text)) return;
                Ui.Restyle(ok, UiStyle.Mint, false);
                say.text = "Đang gửi...";
                say.color = UiTheme.InkSoft;
                submit(input.text, err =>
                {
                    if (_open != self || self == null) return;   // đã đóng thẻ trong lúc chờ
                    if (err == null)
                    {
                        (back ?? Close)();
                        return;
                    }
                    say.text = err;
                    say.color = UiTheme.HeartPink;
                    Ui.Restyle(ok, UiStyle.Mint);
                });
            });
            input.ActivateInputField();
        }

        /// <summary>Khung nhắn tin với bạn đang mở không (App đánh dấu đã đọc, không báo tin mới của chính bạn đó).</summary>
        public static bool FriendTalkOpen => _open != null && _open.name == "FriendTalk";

        /// <summary>
        /// Khung nhắn tin (G103): tin của mình bên phải, của bạn bên trái, chuyện 2 bé (qua thăm, đấu) ở giữa. Thẻ nằm trên vì bàn phím che nửa dưới.
        /// `send` trả false = chưa gửi được (rỗng), chữ giữ nguyên.
        /// </summary>
        public static void ShowFriendTalk(string name, string note, Func<int> version, Func<IList<FriendTalkLine>> lines, Func<string, bool> send, int max, Action back)
        {
            RectTransform area = Bubble("FriendTalk", top: true);
            if (area == null) return;
            const float W = 960f, H = 1060f, ListH = 560f;
            RectTransform card = BubbleCard(area, new Vector2(W, H), top: true);
            Head(card, name, back ?? Close, UiIcon.Chat);
            float top = H * 0.5f - HeadH;
            if (!string.IsNullOrEmpty(note))
            {
                Text n = Ui.Fit(Ui.Label(card, note, 26, UiTheme.InkSoft, TextAnchor.MiddleCenter), 18);
                Box(n, new Vector2(0f, top - 14f), new Vector2(860f, 38f));
            }
            var at = new Vector2(0f, top - 44f - ListH * 0.5f);
            RectTransform list = null;
            int shown = int.MinValue;
            void Fill()
            {
                int v = version();
                if (v == shown) return;
                shown = v;
                if (list != null) UnityEngine.Object.Destroy(list.parent.gameObject);
                list = TalkList(card, lines(), at, new Vector2(W - 72f, ListH));
            }
            Fill();
            card.gameObject.AddComponent<UiTicker>().Tick = Fill;

            void Send(string t)
            {
                if (send(t)) Fill();
            }
            ChipRow(card, new[] { "Chào bạn!", "Qua nhà mình chơi đi", "Đấu một trận không?", "Bé khỏe không?", "Ngủ ngon nha" }, new Vector2(0f, -H * 0.5f + 218f), new Vector2(880f, 92f), Send);
            InputField input = Input(card, "Nhắn gì đó...", new Vector2(-122f, -H * 0.5f + 100f), new Vector2(636f, 112f));
            input.characterLimit = max;
            input.textComponent.alignment = TextAnchor.MiddleLeft;
            input.textComponent.fontSize = 36;
            input.textComponent.fontStyle = FontStyle.Normal;
            if (input.placeholder is Text hint)
            {
                hint.alignment = TextAnchor.MiddleLeft;
                hint.fontSize = 34;
            }
            void SendTyped()
            {
                string t = input.text;
                if (string.IsNullOrWhiteSpace(t)) return;
                input.text = "";
                Send(t);
            }
            Btn(card, "Gửi", UiStyle.Mint, new Vector2(326f, -H * 0.5f + 100f), new Vector2(220f, 112f), 42).onClick.AddListener(SendTyped);
            input.onEndEdit.AddListener(_ =>
            {
                bool enter = UnityEngine.Input.GetKeyDown(KeyCode.Return) || UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter);
                bool done = input.touchScreenKeyboard != null && input.touchScreenKeyboard.status == TouchScreenKeyboard.Status.Done;
                if (enter || done) SendTyped();
            });
        }

        private static RectTransform TalkList(RectTransform card, IList<FriendTalkLine> lines, Vector2 at, Vector2 size)
        {
            const int Font = 31;
            const float MaxText = 560f, Pad = 24f, Gap = 14f;
            int n = lines?.Count ?? 0;
            var heights = new float[n];
            float total = 0f;
            for (int i = 0; i < n; i++)
            {
                FriendTalkLine l = lines[i];
                heights[i] = l.Event ? Lines(l.Text, 26, size.x - 60f) * 35f + 10f : Lines(l.Text, Font, MaxText * 0.88f) * Font * 1.36f + 30f + 30f;   // +30: giờ gửi dưới khung
                total += heights[i] + Gap;
            }
            float room = Mathf.Max(total, size.y - 20f), y = -(room - total);   // ít tin thì nằm sát ô gõ
            RectTransform list = ScrollBox(card, at, size, total);
            if (n == 0)
            {
                Text none = Ui.Label(list, "Nhắn câu đầu tiên đi nào!", 30, UiTheme.InkSoft);
                Ui.Place(none.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.x - 60f, 60f));
                return list;
            }
            for (int i = 0; i < n; i++)
            {
                FriendTalkLine l = lines[i];
                float h = heights[i];
                if (l.Event)
                {
                    Text e = Ui.Label(list, l.Text, 26, UiTheme.InkSoft);
                    e.supportRichText = false;
                    Ui.Place(e.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y - h * 0.5f), new Vector2(size.x - 60f, h));
                }
                else
                {
                    float bh = h - 30f, w = Mathf.Clamp(l.Text.Length * Font * 0.56f, 50f, MaxText) + Pad * 2f, side = l.Mine ? 1f : 0f, x = (l.Mine ? -1f : 1f) * (w * 0.5f + 8f);
                    Image box = Ui.Rounded(list, l.Mine ? Prim.Hex("#CFE7B4") : UiTheme.Card, 26f, l.Mine ? "MyLine" : "FriendLine");
                    Ui.Place(box.rectTransform, new Vector2(side, 1f), new Vector2(x, y - bh * 0.5f), new Vector2(w, bh));
                    Text t = Ui.Label(box.rectTransform, l.Text, Font, UiTheme.Ink, TextAnchor.MiddleLeft);
                    t.supportRichText = false;
                    Ui.Stretch(t.rectTransform, Pad, 4f, Pad - 6f, 4f);
                    Text when = Ui.Label(list, l.When ?? "", 22, UiTheme.InkSoft, l.Mine ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
                    Ui.Place(when.rectTransform, new Vector2(side, 1f), new Vector2((l.Mine ? -1f : 1f) * 166f, y - bh - 14f), new Vector2(300f, 28f));
                }
                y -= h + Gap;
            }
            list.anchoredPosition = new Vector2(0f, Mathf.Max(0f, list.sizeDelta.y - size.y));   // mở ra là thấy tin mới nhất
            return list;
        }

        /// <summary>
        /// Khiêu chiến: thẻ có thanh giờ chạy. Nhận lời mời: 2 nút; đang chờ bạn trả lời: 1 nút Thôi (yes = null). Hết giờ hoặc bấm X = `no`.
        /// </summary>
        public static void ShowDuelAsk(string title, string body, float seconds, string yesLabel, Action yes, string noLabel, Action no)
        {
            RectTransform area = Bubble("DuelAsk");
            if (area == null)
            {
                no?.Invoke();   // đang có thẻ bắt buộc bấm: coi như không nhận được
                return;
            }
            const float W = 900f, H = 500f;
            RectTransform card = BubbleCard(area, new Vector2(W, H));
            GameObject self = _open;
            void Done(Action what)
            {
                if (_open != self || self == null) return;
                Close();
                what?.Invoke();
            }
            Head(card, title, () => Done(no), UiIcon.Sword);
            Text t = Ui.Label(card, body, 33, UiTheme.Ink, TextAnchor.MiddleCenter);
            t.supportRichText = false;
            Box(t, new Vector2(0f, 50f), new Vector2(W - 90f, 110f));
            UiBar bar = Ui.Bar(card, new Vector2(W - 110f, 20f), UiTheme.Main(UiStyle.Sun));
            Ui.Place((RectTransform)bar.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -34f), new Vector2(W - 110f, 20f));
            if (yes != null)
            {
                Btn(card, yesLabel, UiStyle.Mint, new Vector2(-205f, -142f), new Vector2(390f, 120f), 42, UiIcon.Sword).onClick.AddListener(() => Done(yes));
                Btn(card, noLabel, UiStyle.Light, new Vector2(205f, -142f), new Vector2(390f, 120f), 40).onClick.AddListener(() => Done(no));
            }
            else Btn(card, noLabel, UiStyle.Light, new Vector2(0f, -142f), new Vector2(420f, 120f), 42).onClick.AddListener(() => Done(no));
            float left = seconds;
            card.gameObject.AddComponent<UiTicker>().Tick = () =>
            {
                left -= Time.unscaledDeltaTime;
                bar.Set(Mathf.Clamp01(left / seconds), true);
                if (left <= 0f) Done(no);
            };
        }

        /// <summary>Thẻ khiêu chiến đang mở (App đóng khi bên kia rút lời / trả lời).</summary>
        public static bool DuelAskOpen => _open != null && _open.name == "DuelAsk";
    }
}
