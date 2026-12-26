using System;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    /// <summary>
    /// HUD vườn: màn gần như trống (Dat 16/12). 25/12: chip là tấm ván gỗ nhỏ như biển trong vườn, chữ kem, đĩa icon mật ong.
    /// Góc trên trái: chip tên bé + thanh lớn (chạm = sổ tay). Góc trên phải: chip Coin (chạm = quầy / hạt giống).
    /// Góc dưới phải: nút chân mèo bung menu việc với bé + hòm thư (<see cref="ActionMenu"/>), chấm đỏ khi có quà battle pass / điểm danh hoặc thư chưa đọc;
    /// 3 lần đầu có gợi ý "Chạm để chọn việc" cạnh nút. Chạm bé vẫn là vuốt ve / chọc bé. Chip "Bộ não AI" khi đang tự tải model.
    /// Nằm dưới mọi thẻ (canvas thứ tự 45). Ẩn khi đang ở màn khác (đấu, săn quái, đi dạo).
    /// </summary>
    public sealed class GardenHud : MonoBehaviour
    {
        private const string HintKey = "PawAI.MenuHintLeft";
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
        /// <summary>Nút chân mèo góc dưới phải (menu việc + hòm thư). Tên cũ giữ cho lớp hướng dẫn.</summary>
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

            // chip tên bé (trên trái): ván gỗ, đĩa mật ong có dấu chân, thanh lớn mảnh
            PetChip = Ui.Chip(safe, UiIcon.Paw, "", new Vector2(480f, 120f), out _name, UiStyle.Glass, "PetChip");
            Ui.Place(PetChip, new Vector2(0f, 1f), new Vector2(264f, -100f), new Vector2(480f, 120f));
            Ui.Stretch(_name.rectTransform, 128f, 60f, 26f, 6f);
            _name.fontSize = 36;
            _name.alignment = TextAnchor.LowerLeft;
            _sub = Ui.Fit(Ui.Label(PetChip, "", 25, UiTheme.OnWoodSoft, TextAnchor.UpperLeft), 18);
            Ui.Shadowed(_sub, new Color(0.22f, 0.12f, 0.05f, 0.7f), -2f);
            Ui.Stretch(_sub.rectTransform, 128f, 29f, 26f, 56f);
            _growBar = Ui.Bar(PetChip, new Vector2(322f, 12f), UiTheme.Accent, new Color(0.2f, 0.11f, 0.05f, 0.6f), name: "GrowBar");
            var gr = (RectTransform)_growBar.transform;
            gr.anchorMin = gr.anchorMax = new Vector2(0f, 0f);
            gr.pivot = new Vector2(0f, 0f);
            gr.anchoredPosition = new Vector2(128f, 17f);
            _growBar.gameObject.SetActive(false);
            Press(PetChip, () => PetPressed?.Invoke());

            // chip Coin (trên phải)
            CoinChip = Ui.Chip(safe, UiIcon.Coin, "0", new Vector2(270f, 100f), out _coins, UiStyle.Glass, "CoinChip");
            Ui.Place(CoinChip, new Vector2(1f, 1f), new Vector2(-159f, -100f), new Vector2(270f, 100f));
            _coins.fontSize = 40;
            _count = _coins.gameObject.AddComponent<UiCount>();
            _count.Label = _coins;
            Press(CoinChip, () => CoinsPressed?.Invoke());

            // nút chân mèo (dưới phải, màu nhấn): bung menu việc với bé + hòm thư; chấm đỏ khi có quà battle pass / điểm danh hoặc thư chưa đọc
            Button paw = Ui.IconButton(safe, UiIcon.Paw, UiStyle.Sun, 132f, "PawMenu");
            MailButton = (RectTransform)paw.transform;
            Ui.Place(MailButton, new Vector2(1f, 0f), new Vector2(-104f, 124f), new Vector2(132f, 138f));
            paw.onClick.AddListener(() => MailPressed?.Invoke());
            _badge = Ui.Badge(MailButton, "!", new Vector2(1f, 1f), new Vector2(-12f, -10f), 40f);
            _badge.gameObject.SetActive(false);

            // gợi ý mấy lần đầu, cạnh nút chân mèo
            _hint = Ui.Node(safe, "MenuHint");
            Ui.ShadowFor(_hint, 22f, 0.3f, 5f);
            Ui.Board(_hint, 20f);
            Ui.Place(_hint, new Vector2(1f, 0f), new Vector2(-386f, 124f), new Vector2(400f, 68f));
            Text ht = Ui.Label(_hint, "Chạm để chọn việc ›", 30, UiTheme.OnWood, TextAnchor.MiddleCenter, true);
            Ui.Stretch(ht.rectTransform, 18f, 0f, 18f, 0f);
            ht.raycastTarget = false;
            var bob = _hint.gameObject.AddComponent<UiBob>();
            bob.Move = new Vector2(8f, 0f);
            bob.Speed = 3f;
            _hint.gameObject.SetActive(false);

            // chip tải bộ não AI (dưới chip tên, chỉ hiện khi đang tải)
            _aiChip = Ui.Chip(safe, UiIcon.Sparkle, "", new Vector2(480f, 92f), out _ai, UiStyle.Glass, "AiChip");
            Ui.Place(_aiChip, new Vector2(0f, 1f), new Vector2(264f, -222f), new Vector2(480f, 92f));
            _ai.fontSize = 28;
            Ui.Stretch(_ai.rectTransform, 98f, 34f, 24f, 6f);
            _aiBar = Ui.Bar(_aiChip, new Vector2(352f, 12f), UiTheme.Accent, new Color(0.2f, 0.11f, 0.05f, 0.6f));
            var br = (RectTransform)_aiBar.transform;
            br.anchorMin = br.anchorMax = new Vector2(0f, 0f);
            br.pivot = new Vector2(0f, 0f);
            br.anchoredPosition = new Vector2(98f, 17f);
            Press(_aiChip, () => AiPressed?.Invoke());
            _aiChip.gameObject.SetActive(false);
        }

        /// <summary>Đã mở menu chân mèo: bớt 1 lần hiện gợi ý.</summary>
        public void MenuUsed()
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

        /// <summary>Có bé (trứng thì không): gợi ý cạnh nút chân mèo mấy lần đầu chỉ hiện khi có bé.</summary>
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
