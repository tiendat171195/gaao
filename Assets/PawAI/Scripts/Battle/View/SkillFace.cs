using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>Kiểu ô chiêu dưới đáy màn đánh.</summary>
    public enum SkillFaceLook { Talisman, Medal }

    /// <summary>
    /// Mặt 1 ô chiêu (săn quái, 1vs1, tháp dùng chung): lá bùa giấy vẽ mực màu hệ, hoặc ấn gỗ tròn ruột màu hệ. Chỉ dựng hình; sáng / tối / hồi chiêu do HUD ghi.
    /// </summary>
    public sealed class SkillFace
    {
        public static SkillFaceLook Look = SkillFaceLook.Talisman;

        public Image Glow, Back, Tint, Glyph, Rim, Plate, Cooldown, Flash;
        public Text Name, Left;
        private Color _tone;

        public static bool Paper => Look == SkillFaceLook.Talisman;

        public SkillFace(RectTransform root, Vector2 size, Color tone, int nameSize)
        {
            Glow = Ui.Img(root, UiSprites.SoftGlow(), Color.clear, "Glow");
            Ui.Stretch(Glow.rectTransform, -58f, -58f, -58f, -58f);
            if (Paper)
            {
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
            }
            else
            {
                float d = Mathf.Min(size.x, size.y - 26f);
                RectTransform disc = Ui.Node(root, "Medal");
                Ui.Place(disc, new Vector2(0.5f, 1f), new Vector2(0f, -d * 0.5f), new Vector2(d, d));
                Image shade = Ui.Img(disc, UiSprites.SoftGlow(), new Color(0.14f, 0.07f, 0.03f, 0.55f), "Shade");
                Ui.Stretch(shade.rectTransform, -14f, -24f, -14f, -4f);
                Back = Ui.Img(disc, UiSprites.Dot(), Color.white, "Core");
                Ui.Stretch(Back.rectTransform, 6f, 6f, 6f, 6f);
                Tint = Ui.Img(disc, UiSprites.SoftGlow(), Color.clear, "Tint");
                Ui.Stretch(Tint.rectTransform, 4f, 4f, 4f, 4f);
                Glyph = Ui.Img(disc, null, Color.white, "Glyph");
                Ui.Place(Glyph.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(d * 0.6f, d * 0.6f));
                Cooldown = Ui.Img(disc, UiSprites.Dot(), new Color(0.13f, 0.07f, 0.03f, 0.74f), "Cooldown");
                Ui.Stretch(Cooldown.rectTransform, 8f, 8f, 8f, 8f);
                Cooldown.type = Image.Type.Filled;
                Cooldown.fillMethod = Image.FillMethod.Radial360;
                Cooldown.fillOrigin = 2;
                Cooldown.fillClockwise = false;
                Image hoop = Ui.Img(disc, UiSprites.Hoop(), Color.white, "Hoop");
                Ui.Stretch(hoop.rectTransform);
                Rim = Ui.Img(disc, UiSprites.Ring(12), Color.clear, "Rim");
                Ui.Stretch(Rim.rectTransform, -5f, -5f, -5f, -5f);
                Flash = Ui.Img(disc, UiSprites.Dot(), Color.clear, "Flash");
                Ui.Stretch(Flash.rectTransform);
                Left = BattleUi.Outlined(disc, "", 70, UiTheme.OnWood, TextAnchor.MiddleCenter, 4f);
                Ui.Stretch(Left.rectTransform, 0f, 6f);
                RectTransform plate = Ui.Node(root, "Plate");
                Ui.Place(plate, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(size.x, 46f));
                Plate = Ui.Board(plate, 13f);
            }
            Name = Ui.Shadowed(Ui.Fit(Ui.Label(root, "", nameSize, Color.white, TextAnchor.MiddleCenter, true), 14), new Color(0.2f, 0.1f, 0.03f, 0.75f), -2f);
            Ui.Place(Name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, Paper ? 42f : 25f), new Vector2(size.x - 14f, 42f));
            Cooldown.fillAmount = 0f;
            SetTone(tone);
        }

        public void SetTone(Color tone)
        {
            _tone = tone;
            Color ink = ShapeLook.Ink(tone);
            if (Paper) Plate.color = Color.Lerp(tone, new Color(0.4f, 0.12f, 0.03f), 0.3f);
            else Back.color = Color.Lerp(tone, new Color(0.28f, 0.08f, 0.03f), 0.36f);
            Glyph.color = Paper ? ink : Color.white;
        }

        public void SetShape(Shape s)
        {
            Glyph.sprite = ShapeLook.Stroke(s);
            Glyph.enabled = s != Shape.None;
        }

        /// <summary>on = độ sáng của nét (1 = ra đòn được), warm = quầng màu sau nét.</summary>
        public void Light(float on, float warm)
        {
            Color c = Paper ? ShapeLook.Ink(_tone) : Color.white;
            Glyph.color = new Color(c.r, c.g, c.b, on);
            Tint.color = new Color(_tone.r, _tone.g, _tone.b, warm * (Paper ? 0.45f : 0.9f));
        }
    }
}
