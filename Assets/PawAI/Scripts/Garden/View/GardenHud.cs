using System;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Thanh nhỏ trên cùng của vườn (Phase 18): chip tên bé (chạm = sổ tay), chip Coin đếm chạy (chạm = quầy hàng), nút hòm thư có chấm đỏ
    /// khi có quà / nhiệm vụ xong, chip "Bộ não AI" khi đang tự tải model (chạm = xem chi tiết). Không có thanh chỉ số: bé tự cho biết bằng hình.
    /// Nằm dưới mọi thẻ (canvas thứ tự 45). Ẩn khi đang ở màn khác (đấu, săn quái, đi dạo).
    /// </summary>
    public sealed class GardenHud : MonoBehaviour
    {
        private CanvasGroup _group;
        private Text _name, _sub, _coins, _ai;
        private UiCount _count;
        private RectTransform _badge, _aiChip, _chat;
        private UiBar _aiBar, _growBar;
        private bool _visible = true;

        public event Action PetPressed, CoinsPressed, MailPressed, AiPressed, ChatPressed;

        /// <summary>Gốc vùng an toàn của HUD (lớp hướng dẫn tìm vị trí nút ở đây).</summary>
        public RectTransform PetChip { get; private set; }
        public RectTransform CoinChip { get; private set; }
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

            // chip tên bé (trái)
            PetChip = Ui.Chip(safe, UiIcon.Paw, Color.white, "", new Vector2(440f, 118f), out _name, UiStyle.Light, "PetChip");
            Ui.Place(PetChip, new Vector2(0f, 1f), new Vector2(262f, -108f), new Vector2(440f, 118f));
            Image disc = PetChip.Find("Disc")?.GetComponent<Image>();
            if (disc != null) disc.color = UiTheme.Main(UiStyle.Coral);
            Ui.Stretch(_name.rectTransform, 122f, 46f, 24f, 8f);
            _name.fontSize = 40;
            _name.alignment = TextAnchor.LowerLeft;
            _sub = Ui.Fit(Ui.Label(PetChip, "", 26, UiTheme.InkSoft, TextAnchor.UpperLeft), 18);
            Ui.Stretch(_sub.rectTransform, 122f, 22f, 24f, 60f);
            // Phase 23: vòng lớn (giờ lớn tới giai đoạn sau), mảnh dưới dòng phụ
            _growBar = Ui.Bar(PetChip, new Vector2(290f, 10f), UiTheme.Main(UiStyle.Sun), new Color(0f, 0f, 0f, 0.08f), name: "GrowBar");
            var gr = (RectTransform)_growBar.transform;
            gr.anchorMin = gr.anchorMax = new Vector2(0f, 0f);
            gr.pivot = new Vector2(0f, 0f);
            gr.anchoredPosition = new Vector2(122f, 12f);
            _growBar.gameObject.SetActive(false);
            Press(PetChip, () => PetPressed?.Invoke());

            // chip Coin + nút hòm thư (phải)
            CoinChip = Ui.Chip(safe, UiIcon.Coin, Color.white, "0", new Vector2(300f, 96f), out _coins, UiStyle.Light, "CoinChip");
            Ui.Place(CoinChip, new Vector2(1f, 1f), new Vector2(-306f, -104f), new Vector2(300f, 96f));
            Image cdisc = CoinChip.Find("Disc")?.GetComponent<Image>();
            if (cdisc != null) cdisc.color = UiTheme.Main(UiStyle.Sun);
            _coins.fontSize = 42;
            _count = _coins.gameObject.AddComponent<UiCount>();
            _count.Label = _coins;
            Press(CoinChip, () => CoinsPressed?.Invoke());

            Button mail = Ui.IconButton(safe, UiIcon.Mail, UiStyle.Light, 104f, "Mail");
            MailButton = (RectTransform)mail.transform;
            Ui.Place(MailButton, new Vector2(1f, 1f), new Vector2(-84f, -104f), new Vector2(104f, 110f));
            Ui.Restyle(mail, UiStyle.Light);
            mail.onClick.AddListener(() => MailPressed?.Invoke());
            _badge = Ui.Badge(MailButton, "!", new Vector2(1f, 1f), new Vector2(-10f, -8f), 44f);
            _badge.gameObject.SetActive(false);

            // mốc 5: nút trò chuyện với bé (dưới hòm thư)
            Button chat = Ui.IconButton(safe, UiIcon.Chat, UiStyle.Light, 104f, "Chat");
            _chat = (RectTransform)chat.transform;
            Ui.Place(_chat, new Vector2(1f, 1f), new Vector2(-84f, -232f), new Vector2(104f, 110f));
            Ui.Restyle(chat, UiStyle.Light);
            chat.onClick.AddListener(() => ChatPressed?.Invoke());

            // chip tải bộ não AI (dưới chip tên, chỉ hiện khi đang tải)
            _aiChip = Ui.Chip(safe, UiIcon.Sparkle, Color.white, "", new Vector2(440f, 86f), out _ai, UiStyle.Glass, "AiChip");
            Ui.Place(_aiChip, new Vector2(0f, 1f), new Vector2(262f, -226f), new Vector2(440f, 86f));
            _ai.fontSize = 30;
            Ui.Stretch(_ai.rectTransform, 92f, 26f, 22f, 4f);
            _aiBar = Ui.Bar(_aiChip, new Vector2(300f, 14f), UiTheme.Main(UiStyle.Teal), new Color(1f, 1f, 1f, 0.18f));
            var br = (RectTransform)_aiBar.transform;
            br.anchorMin = br.anchorMax = new Vector2(0f, 0f);
            br.pivot = new Vector2(0f, 0f);
            br.anchoredPosition = new Vector2(92f, 12f);
            Press(_aiChip, () => AiPressed?.Invoke());
            _aiChip.gameObject.SetActive(false);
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

        /// <summary>Nút trò chuyện: chỉ hiện khi có bé (trứng thì ẩn).</summary>
        public void SetChat(bool on)
        {
            if (_chat.gameObject.activeSelf != on) _chat.gameObject.SetActive(on);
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
