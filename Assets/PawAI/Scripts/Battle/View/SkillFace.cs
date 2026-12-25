using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Mặt 1 ô chiêu (săn quái, 1vs1, tháp dùng chung): lá bùa giấy vẽ mực màu hệ, dải tên quấn ngang (Dat 25/12: "Chiêu dùng dạng lá bùa"). Chỉ dựng hình; sáng / tối / hồi chiêu do HUD ghi.
    /// </summary>
    public sealed class SkillFace
    {
        public Image Glow, Back, Tint, Glyph, Rim, Plate, Cooldown, Flash;
        public Text Name, Left;
        private Color _tone;

        public SkillFace(RectTransform root, Vector2 size, Color tone, int nameSize)
        {
            Glow = Ui.Img(root, UiSprites.SoftGlow(), Color.clear, "Glow");
            Ui.Stretch(Glow.rectTransform, -58f, -58f, -58f, -58f);
            Ui.ShadowFor(root, 20f, 0.4f, 8f);
            Back = Ui.Img(root, UiSprites.Talisman(), Color.white, "Paper");
            Ui.Stretch(Back.rectTransform);
            Tint = Ui.Img(root, UiSprites.SoftGlow(), Color.clear, "Tint");
            Ui.Place(Tint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 24f), new Vector2(size.x, size.x));
            float g = size.x * 0.6f;
            Glyph = Ui.Img(root, null, Color.white, "Glyph");
            Ui.Place(Glyph.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 27f), new Vector2(g, g));
            Plate = Ui.Rounded(root, Color.white, 14f, "Ribbon");   // dải tên màu hệ, quấn ngang lá bùa
            Plate.sprite = UiSprites.Bevel();
            Ui.Place(Plate.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(size.x - 2f, 46f));
            Cooldown = Ui.Img(root, UiSprites.Talisman(), new Color(0.3f, 0.2f, 0.13f, 0.66f), "Cooldown");
            Ui.Stretch(Cooldown.rectTransform);
            Cooldown.type = Image.Type.Filled;
            Cooldown.fillMethod = Image.FillMethod.Vertical;
            Cooldown.fillOrigin = 1;
            Rim = Ui.Rounded(root, Color.clear, 20f, "Rim");
            Rim.sprite = UiSprites.Outline();
            Ui.Stretch(Rim.rectTransform, -2f, -2f, -2f, -2f);
            Flash = Ui.Img(root, UiSprites.Talisman(), Color.clear, "Flash");
            Ui.Stretch(Flash.rectTransform);
            Left = BattleUi.Outlined(root, "", 74, UiTheme.OnWood, TextAnchor.MiddleCenter, 4f);
            Ui.Place(Left.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 27f), new Vector2(160f, 100f));
            Name = Ui.Shadowed(Ui.Fit(Ui.Label(root, "", nameSize, Color.white, TextAnchor.MiddleCenter, true), 14), new Color(0.2f, 0.1f, 0.03f, 0.75f), -2f);
            Ui.Place(Name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 42f), new Vector2(size.x - 14f, 42f));
            Cooldown.fillAmount = 0f;
            SetTone(tone);
        }

        public void SetTone(Color tone)
        {
            _tone = tone;
            Color ink = ShapeLook.Ink(tone);
            Plate.color = Color.Lerp(tone, new Color(0.4f, 0.12f, 0.03f), 0.3f);
            Glyph.color = ink;
        }

        public void SetShape(Shape s)
        {
            Glyph.sprite = ShapeLook.Stroke(s);
            Glyph.enabled = s != Shape.None;
        }

        /// <summary>Lá bùa đang phóng to báo "đúng chiêu này": tạm cất lớp tối và số giây hồi để thấy rõ hình.</summary>
        public void Show(bool on) => Cooldown.enabled = Left.enabled = !on;

        /// <summary>on = độ sáng của nét (1 = ra đòn được), warm = quầng màu sau nét.</summary>
        public void Light(float on, float warm)
        {
            Color c = ShapeLook.Ink(_tone);
            Glyph.color = new Color(c.r, c.g, c.b, on);
            Tint.color = new Color(_tone.r, _tone.g, _tone.b, warm * 0.45f);
        }
    }
}
