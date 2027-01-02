using System;
using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Giao diện lúc ở nhà bạn (G103): bảng tên vườn bạn (trên trái), nút Về nhà (trên phải), 1 dòng kể 2 bé đang làm gì, 7 nút rủ chơi ở dưới
    /// (ngang hàng nên cùng cỡ, cùng 1 màu giấy), mây suy nghĩ trên đầu mỗi bé lúc nghĩ nước cờ (G113).
    /// </summary>
    public sealed class VisitHud : MonoBehaviour
    {
        /// <summary>6 trò chơi được ở mọi nơi (công viên dùng đúng bộ này).</summary>
        public static readonly MeetAct[] Acts = { MeetAct.Chase, MeetAct.Spar, MeetAct.Lick, MeetAct.Cuddle, MeetAct.Romp, MeetAct.Sing };

        /// <summary>Trò ở vườn nhà bạn: thêm cờ ca-rô (G113, cần đất vườn để vẽ ô). Hàng trên 4 nút, hàng dưới 3.</summary>
        public static readonly MeetAct[] GardenActs = { MeetAct.Chase, MeetAct.Spar, MeetAct.Romp, MeetAct.Board, MeetAct.Lick, MeetAct.Cuddle, MeetAct.Sing };

        private readonly ThoughtCloud[] _clouds = new ThoughtCloud[2];
        private RectTransform _sky;

        private Text _say;
        private CanvasGroup _sayGroup;
        private string _shown;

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
            _sky = Ui.Stretch(Ui.Node(safe, "Thoughts"));
            for (int i = 0; i < 2; i++) _clouds[i] = new ThoughtCloud(Ui.Stretch(Ui.Node(_sky, "Pet" + i)), null);

            RectTransform chip = Ui.Chip(safe, UiIcon.Home, title, new Vector2(600f, 120f), out Text name, UiStyle.Glass, "VisitChip");
            Ui.Place(chip, new Vector2(0f, 1f), new Vector2(324f, -100f), new Vector2(600f, 120f));
            Ui.Stretch(name.rectTransform, 128f, 54f, 26f, 8f);
            name.fontSize = 36;
            name.alignment = TextAnchor.LowerLeft;
            Text s = Ui.Fit(Ui.Label(chip, sub, 27, UiTheme.OnWoodSoft, TextAnchor.UpperLeft), 18);
            Ui.Shadowed(s, new Color(0.22f, 0.12f, 0.05f, 0.7f), -2f);
            Ui.Stretch(s.rectTransform, 128f, 14f, 26f, 68f);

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

            for (int i = 0; i < GardenActs.Length; i++)
            {
                MeetAct act = GardenActs[i];
                var size = new Vector2(254f, 112f);
                Button b = Ui.Button(safe, NameOf(act), UiStyle.Light, size, IconOf(act), 27, -1f, "Act" + act);
                Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 0f), new Vector2((i < 4 ? i - 1.5f : i - 5f) * 262f, i < 4 ? 226f : 98f), size);
                b.onClick.AddListener(() => Asked?.Invoke(act));
            }
        }

        // ------------------------------------------------------------------ mây suy nghĩ (G113)

        /// <summary>Chấm "đang nghĩ" theo màu mắt, nhịp mây theo tính nết của từng bé.</summary>
        public void Nature(int who, Color eye, Personality p)
        {
            _clouds[who].Eye = eye;
            _clouds[who].Nature = p;
        }

        /// <summary>Bé thứ `who` (0 = bé nhà mình) đang nghĩ `t`; null = thôi. `busy` = bộ não AI đang chạy thật.</summary>
        public void Think(int who, PetThought t, bool busy)
        {
            if (t != null || _clouds[who].Visible) _clouds[who].Show(t, busy);
        }

        /// <summary>Mỗi khung hình: mây bám theo đầu bé.</summary>
        public void TickCloud(int who, Camera cam, Vector3 head, float dt)
        {
            bool seen = PetTalkView.OnScreen(cam, _sky, head, out Vector2 at, out float zoom);
            _clouds[who].Tick(dt, at, zoom, seen, false, _sky.rect.width * 0.5f);
        }

        /// <summary>1 dòng kể chuyện; đổi câu thì hiện mờ dần lên cho dễ nhận ra.</summary>
        public void Say(string text)
        {
            if (text == _shown) return;
            _shown = text;
            _say.text = text ?? "";
            _sayGroup.alpha = string.IsNullOrEmpty(text) ? 0f : 0.35f;
        }

        private void Update()
        {
            if (!string.IsNullOrEmpty(_shown)) _sayGroup.alpha = Mathf.MoveTowards(_sayGroup.alpha, 1f, Time.unscaledDeltaTime * 3f);
        }
    }
}
