using System;
using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Giao diện lúc ở nhà bạn (G103, G116): bảng tên vườn bạn (trên trái), nút Về nhà (trên phải), 1 dòng kể các bé đang làm gì, 7 nút rủ chơi ở dưới
    /// (ngang hàng nên cùng cỡ, cùng 1 màu giấy), đang rủ bé nào (khi vườn đông), bảng tên + mây suy nghĩ trên đầu từng bé (<see cref="YardOverlay"/>).
    /// </summary>
    public sealed class VisitHud : MonoBehaviour
    {
        /// <summary>6 trò chơi được ở mọi nơi (công viên dùng đúng bộ này).</summary>
        public static readonly MeetAct[] Acts = { MeetAct.Chase, MeetAct.Spar, MeetAct.Lick, MeetAct.Cuddle, MeetAct.Romp, MeetAct.Sing };

        /// <summary>Trò ở vườn nhà bạn: thêm cờ ca-rô (G113, cần đất vườn để vẽ ô). Hàng trên 4 nút, hàng dưới 3.</summary>
        public static readonly MeetAct[] GardenActs = { MeetAct.Chase, MeetAct.Spar, MeetAct.Romp, MeetAct.Board, MeetAct.Lick, MeetAct.Cuddle, MeetAct.Sing };

        private Text _say, _sub, _who;
        private CanvasGroup _sayGroup;
        private RectTransform _whoPill;
        private string _shown, _told, _note;
        private float _noteT;

        /// <summary>Bảng tên + mây suy nghĩ của các bé.</summary>
        public YardOverlay Over { get; private set; }

        public event Action<MeetAct> Asked;
        public event Action Leave;

        public static string NameOf(MeetAct a)
        {
            switch (a)
            {
                case MeetAct.Chase: return "Rượt đuổi";
                case MeetAct.Spar: return "Đánh nhau";
                case MeetAct.Lick: return "Liếm lông";
                case MeetAct.Cuddle: return "Nằm cạnh";
                case MeetAct.Romp: return "Nhảy nhót";
                case MeetAct.Sing: return "Hát đối";
                case MeetAct.Board: return "Cờ ca-rô";
                default: return "";
            }
        }

        public static UiIcon IconOf(MeetAct a)
        {
            switch (a)
            {
                case MeetAct.Spar: return UiIcon.Sword;
                case MeetAct.Lick: return UiIcon.Heart;
                case MeetAct.Cuddle: return UiIcon.Moon;
                case MeetAct.Romp: return UiIcon.Star;
                case MeetAct.Sing: return UiIcon.Music;
                case MeetAct.Board: return UiIcon.Grid;
                default: return UiIcon.Paw;
            }
        }

        public static VisitHud Create(string title, string sub)
        {
            RectTransform safe = Ui.Canvas("PawAI_VisitHud", 45, out Canvas canvas);
            var hud = canvas.gameObject.AddComponent<VisitHud>();
            hud.Build(safe, title, sub);
            return hud;
        }

        private void Build(RectTransform safe, string title, string sub)
        {
            Over = new YardOverlay(safe);

            RectTransform chip = Ui.Chip(safe, UiIcon.Home, title, new Vector2(600f, 120f), out Text name, UiStyle.Glass, "VisitChip");
            Ui.Place(chip, new Vector2(0f, 1f), new Vector2(324f, -100f), new Vector2(600f, 120f));
            Ui.Stretch(name.rectTransform, 128f, 54f, 26f, 8f);
            name.fontSize = 36;
            name.alignment = TextAnchor.LowerLeft;
            _sub = Ui.Fit(Ui.Label(chip, sub, 27, UiTheme.OnWoodSoft, TextAnchor.UpperLeft), 18);
            Ui.Shadowed(_sub, new Color(0.22f, 0.12f, 0.05f, 0.7f), -2f);
            Ui.Stretch(_sub.rectTransform, 128f, 14f, 26f, 68f);

            Button home = Ui.Button(safe, "Về nhà", UiStyle.Sun, new Vector2(250f, 104f), UiIcon.Back, 38, -1f, "GoHome");
            Ui.Place((RectTransform)home.transform, new Vector2(1f, 1f), new Vector2(-149f, -100f), new Vector2(250f, 104f));
            home.onClick.AddListener(() => Leave?.Invoke());

            RectTransform line = Ui.Node(safe, "Say");
            Ui.ShadowFor(line, 26f, 0.3f, 5f);
            Ui.Board(line, 24f);
            Ui.Place(line, new Vector2(0.5f, 0f), new Vector2(0f, 352f), new Vector2(980f, 92f));
            _sayGroup = line.gameObject.AddComponent<CanvasGroup>();
            _say = Ui.Fit(Ui.Label(line, "", 34, UiTheme.OnWood, TextAnchor.MiddleCenter, true), 22);
            Ui.Stretch(_say.rectTransform, 26f, 4f, 26f, 4f);

            _whoPill = Ui.Node(safe, "Who");   // vườn đông: nói rõ 7 nút dưới đang rủ bé nào
            Ui.Place(_whoPill, new Vector2(0.5f, 0f), new Vector2(0f, 434f), new Vector2(700f, 58f));
            Ui.Stretch(Ui.Rounded(_whoPill, new Color(0.235f, 0.145f, 0.085f, 0.8f), 29f, "Back").rectTransform);
            _who = Ui.Fit(Ui.Label(_whoPill, "", 28, UiTheme.OnWood, TextAnchor.MiddleCenter), 18);
            _who.supportRichText = false;
            Ui.Stretch(_who.rectTransform, 22f, 2f, 22f, 2f);
            _whoPill.gameObject.SetActive(false);

            for (int i = 0; i < GardenActs.Length; i++)
            {
                MeetAct act = GardenActs[i];
                var size = new Vector2(254f, 112f);
                Button b = Ui.Button(safe, NameOf(act), UiStyle.Light, size, IconOf(act), 27, -1f, "Act" + act);
                Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 0f), new Vector2((i < 4 ? i - 1.5f : i - 5f) * 262f, i < 4 ? 226f : 98f), size);
                b.onClick.AddListener(() => Asked?.Invoke(act));
            }
        }

        /// <summary>Dòng nhỏ dưới tên vườn ("Bơ và Kem · bạn thân · 4 bé đang ở đây").</summary>
        public void Sub(string text)
        {
            if (_sub.text != text) _sub.text = text;
        }

        /// <summary>Đang rủ bé nào (null = ẩn: vườn chỉ có 2 bé thì khỏi cần nói).</summary>
        public void Who(string text)
        {
            bool on = !string.IsNullOrEmpty(text);
            if (_whoPill.gameObject.activeSelf != on) _whoPill.gameObject.SetActive(on);
            if (on && _who.text != text) _who.text = text;
        }

        /// <summary>Báo 1 câu vài giây, đè lên dòng kể chuyện.</summary>
        public void Note(string text)
        {
            _note = text;
            _noteT = string.IsNullOrEmpty(text) ? 0f : 2.4f + 0.045f * text.Length;
        }

        /// <summary>1 dòng kể chuyện; đổi câu thì hiện mờ dần lên cho dễ nhận ra.</summary>
        public void Say(string text) => _told = text;

        private void Tell(string text)
        {
            if (text == _shown) return;
            _shown = text;
            _say.text = text ?? "";
            _sayGroup.alpha = string.IsNullOrEmpty(text) ? 0f : 0.35f;
        }

        private void Update()
        {
            _noteT = Mathf.Max(0f, _noteT - Time.unscaledDeltaTime);
            Tell(_noteT > 0f ? _note : _told);
            Over.Tags.Tick(Time.unscaledDeltaTime);
            if (!string.IsNullOrEmpty(_shown)) _sayGroup.alpha = Mathf.MoveTowards(_sayGroup.alpha, 1f, Time.unscaledDeltaTime * 3f);
        }
    }
}
