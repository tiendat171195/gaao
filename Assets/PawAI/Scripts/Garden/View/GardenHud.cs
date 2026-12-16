using System;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    /// <summary>
    /// HUD vườn kiểu B (Dat 16/12, thay Phase 18): màn gần như trống, kính tối chữ trắng, chỉ 1 màu nhấn vàng.
    /// Góc trên trái: chip tên bé + vòng lớn (chạm = sổ tay). Góc trên phải: chip Coin (chạm = quầy / hạt giống).
    /// Góc dưới phải: nút ≡ (hòm thư: quà, nhiệm vụ, cài đặt) có chấm đỏ khi có quà. Việc với bé nằm ở vòng chọn khi chạm bé
    /// (<see cref="PetRing"/>); mấy lần đầu có dòng gợi ý "Chạm bé để chọn việc". Chip "Bộ não AI" khi đang tự tải model.
    /// Nằm dưới mọi thẻ (canvas thứ tự 45). Ẩn khi đang ở màn khác (đấu, săn quái, đi dạo).
    /// </summary>
    public sealed class GardenHud : MonoBehaviour
    {
        private const string HintKey = "PawAI.RingHintLeft";
        private const int HintTimes = 3;

        private CanvasGroup _group;
        private Text _name, _sub, _coins, _ai;
        private UiCount _count;
        private RectTransform _badge, _aiChip, _hint;
        private UiBar _aiBar, _growBar;
        private bool _visible = true, _hasPet;

        public event Action PetPressed, CoinsPressed, MailPressed, AiPressed;

        /// <summary>Gốc vùng an toàn của HUD (lớp hướng dẫn tìm vị trí nút ở đây).</summary>
        public RectTransform PetChip { get; private set; }
        public RectTransform CoinChip { get; private set; }
        /// <summary>Nút ≡ góc dưới phải (mở hòm thư). Tên cũ giữ cho lớp hướng dẫn.</summary>
        public RectTransform MailButton { get; private set; }

        public static GardenHud Create()
        {
            RectTransform safe = Ui.Canvas("PawAI_GardenHud", 45, out Canvas canvas);
            var hud = canvas.gameObject.AddComponent<GardenHud>();
            hud.Build(safe);
            return hud;
        }

        private void Build(RectTransform safe)
        {
            _group = safe.gameObject.AddComponent<CanvasGroup>();

            // chip tên bé (trên trái): kính tối, đĩa vàng có dấu chân, thanh lớn vàng mảnh
            PetChip = Ui.Chip(safe, UiIcon.Paw, UiTheme.InkDark, "", new Vector2(420f, 112f), out _name, UiStyle.Glass, "PetChip");
            Ui.Place(PetChip, new Vector2(0f, 1f), new Vector2(246f, -100f), new Vector2(420f, 112f));
            Accent(PetChip);
            Ui.Stretch(_name.rectTransform, 118f, 44f, 24f, 8f);
            _name.fontSize = 38;
            _name.alignment = TextAnchor.LowerLeft;
            _sub = Ui.Fit(Ui.Label(PetChip, "", 25, UiTheme.InkSoft, TextAnchor.UpperLeft), 18);
            Ui.Stretch(_sub.rectTransform, 118f, 22f, 24f, 58f);
            _growBar = Ui.Bar(PetChip, new Vector2(270f, 8f), UiTheme.Accent, new Color(1f, 1f, 1f, 0.14f), name: "GrowBar");
            var gr = (RectTransform)_growBar.transform;
            gr.anchorMin = gr.anchorMax = new Vector2(0f, 0f);
            gr.pivot = new Vector2(0f, 0f);
            gr.anchoredPosition = new Vector2(118f, 12f);
            _growBar.gameObject.SetActive(false);
            Press(PetChip, () => PetPressed?.Invoke());

            // chip Coin (trên phải)
            CoinChip = Ui.Chip(safe, UiIcon.Coin, UiTheme.InkDark, "0", new Vector2(260f, 92f), out _coins, UiStyle.Glass, "CoinChip");
            Ui.Place(CoinChip, new Vector2(1f, 1f), new Vector2(-166f, -100f), new Vector2(260f, 92f));
            Accent(CoinChip);
            _coins.fontSize = 40;
            _count = _coins.gameObject.AddComponent<UiCount>();
            _count.Label = _coins;
            Press(CoinChip, () => CoinsPressed?.Invoke());

            // nút ≡ (dưới phải): hòm thư = quà mỗi ngày, nhiệm vụ, cài đặt
            Button menu = Ui.IconButton(safe, UiIcon.Menu, UiStyle.Sky, 124f, "Menu");
            MailButton = (RectTransform)menu.transform;
            Ui.Place(MailButton, new Vector2(1f, 0f), new Vector2(-100f, 120f), new Vector2(124f, 130f));
            menu.onClick.AddListener(() => MailPressed?.Invoke());
            _badge = Ui.Badge(MailButton, "!", new Vector2(1f, 1f), new Vector2(-12f, -10f), 40f);
            _badge.gameObject.SetActive(false);

            // gợi ý mấy lần đầu: chạm bé để mở vòng chọn việc
            Image pill = Ui.Pill(safe, new Vector2(470f, 72f), UiTheme.GlassBack, "RingHint");
            _hint = pill.rectTransform;
            Ui.Place(_hint, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(470f, 72f));
            Image hi = Ui.Icon(_hint, UiIcon.Paw, UiTheme.Accent, 38f);
            Ui.Place(hi.rectTransform, new Vector2(0f, 0.5f), new Vector2(48f, 0f), new Vector2(38f, 38f));
            Text ht = Ui.Label(_hint, "Chạm bé để chọn việc", 30, Color.white, TextAnchor.MiddleLeft, true);
            Ui.Stretch(ht.rectTransform, 84f, 0f, 20f, 0f);
            pill.raycastTarget = false;
            ht.raycastTarget = false;
            _hint.gameObject.SetActive(false);

            // chip tải bộ não AI (dưới chip tên, chỉ hiện khi đang tải)
            _aiChip = Ui.Chip(safe, UiIcon.Sparkle, Color.white, "", new Vector2(420f, 84f), out _ai, UiStyle.Glass, "AiChip");
            Ui.Place(_aiChip, new Vector2(0f, 1f), new Vector2(246f, -214f), new Vector2(420f, 84f));
            _ai.fontSize = 28;
            Ui.Stretch(_ai.rectTransform, 92f, 26f, 22f, 4f);
            _aiBar = Ui.Bar(_aiChip, new Vector2(290f, 10f), UiTheme.Accent, new Color(1f, 1f, 1f, 0.14f));
            var br = (RectTransform)_aiBar.transform;
            br.anchorMin = br.anchorMax = new Vector2(0f, 0f);
            br.pivot = new Vector2(0f, 0f);
            br.anchoredPosition = new Vector2(92f, 12f);
            Press(_aiChip, () => AiPressed?.Invoke());
            _aiChip.gameObject.SetActive(false);
        }

        /// <summary>Đĩa icon của chip thành màu nhấn vàng (icon tối).</summary>
        private static void Accent(RectTransform chip)
        {
            Image disc = chip.Find("Disc")?.GetComponent<Image>();
            if (disc != null) disc.color = UiTheme.Accent;
        }

        /// <summary>Đã mở vòng chọn quanh bé: bớt 1 lần hiện gợi ý.</summary>
        public void RingUsed()
        {
            int left = PlayerPrefs.GetInt(HintKey, HintTimes);
            if (left > 0) PlayerPrefs.SetInt(HintKey, left - 1);
            ShowHint();
        }

        private void ShowHint()
        {
            bool on = _hasPet && PlayerPrefs.GetInt(HintKey, HintTimes) > 0;
            if (_hint.gameObject.activeSelf != on) _hint.gameObject.SetActive(on);
        }

        /// <summary>Biến 1 chip thành nút (có tiếng + lún nhẹ).</summary>
        private static void Press(RectTransform chip, Action act)
        {
            Image back = chip.Find("Back")?.GetComponent<Image>();
            var b = chip.gameObject.AddComponent<Button>();
            b.targetGraphic = back;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() =>
            {
                Sfx.Play(Core.Audio.SoundId.UiTap, 0.3f);
                act?.Invoke();
            });
        }

        public void SetPet(string name, string sub)
        {
            _name.text = name ?? "";
            _sub.text = sub ?? "";
        }

        /// <summary>Vòng lớn trên chip tên: 0..1, âm = ẩn (trứng, Ultimate).</summary>
        public void SetGrowth(float progress)
        {
            bool on = progress >= 0f;
            if (_growBar.gameObject.activeSelf != on) _growBar.gameObject.SetActive(on);
            if (on) _growBar.Set(progress);
        }

        public void SetCoins(int coins) => _count.Set(coins);

        /// <summary>Có bé (trứng thì không): gợi ý "Chạm bé để chọn việc" mấy lần đầu chỉ hiện khi có bé.</summary>
        public void SetChat(bool on)
        {
            _hasPet = on;
            ShowHint();
        }

        public void SetMailBadge(bool on)
        {
            if (_badge.gameObject.activeSelf != on) _badge.gameObject.SetActive(on);
        }

        /// <summary>Chip tải AI: text null = ẩn; progress 0..1 (âm = không có thanh).</summary>
        public void SetAi(string text, float progress)
        {
            bool on = !string.IsNullOrEmpty(text);
            if (_aiChip.gameObject.activeSelf != on) _aiChip.gameObject.SetActive(on);
            if (!on) return;
            _ai.text = text;
            _aiBar.gameObject.SetActive(progress >= 0f);
            if (progress >= 0f) _aiBar.Set(progress);
        }

        /// <summary>Ẩn / hiện mượt (ẩn khi đang ở màn đấu / săn quái / đi dạo).</summary>
        public void SetVisible(bool on)
        {
            _visible = on;
            _group.blocksRaycasts = on;
            _group.interactable = on;
        }

        private void Update() => _group.alpha = Mathf.MoveTowards(_group.alpha, _visible ? 1f : 0f, Time.unscaledDeltaTime * 6f);
    }
}
