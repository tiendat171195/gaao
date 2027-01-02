using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    /// <summary>Chỗ bày đá chọn hệ: ô cửa kính lót nhung viền vàng như tủ trang sức, đá xoay lấp lánh ở trong (GDD G89).</summary>
    public static partial class GardenUi
    {
        /// <summary>Nhung của mọi tủ đá, cùng 1 màu cho cả 5 hệ (lựa chọn ngang hàng thì không tô khác nhau).</summary>
        private static readonly Color JewelCloth = Prim.Hex("#4A2C5E");

        private const float StageH = 268f;

        private static bool IsStone(UiIcon icon, out AdultForm f)
        {
            switch (icon)
            {
                case UiIcon.StoneFire: f = AdultForm.Fire; return true;
                case UiIcon.StoneWater: f = AdultForm.Water; return true;
                case UiIcon.StoneLight: f = AdultForm.Light; return true;
                case UiIcon.StoneSteel: f = AdultForm.Steel; return true;
                case UiIcon.StoneShadow: f = AdultForm.Shadow; return true;
                default: f = AdultForm.None; return icon == UiIcon.Stone;
            }
        }

        /// <summary>Như Ui.Disc, riêng đá chọn hệ thì là đá xoay thật: 1 viên, hoặc cả 5 viên chạy vòng khi chưa nói viên nào.</summary>
        private static void Jewel(Transform parent, UiIcon icon, float size, Vector2 anchor, Vector2 pos, bool dark, bool on = true)
        {
            if (!IsStone(icon, out AdultForm f)) Ui.Disc(parent, icon, size, anchor, pos, false, on);
            else if (f != AdultForm.None) GemSpin.Single(parent, f, size, anchor, pos, dark, on);
            else GemSpin.Ring(parent, size * 0.72f, size * (size > 90f ? 0.80f : 0.46f), anchor, pos, dark, on);
        }

        /// <summary>Tủ nhung viền vàng. Trả về lòng tủ: đá, quầng sáng đặt trong đó thì không tràn ra giấy.</summary>
        private static RectTransform JewelCase(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            RectTransform box = Ui.Node(parent, "Case");
            Ui.Place(box, anchor, pos, size);
            RectTransform clip = Ui.Node(box, "Cloth");
            Ui.Stretch(clip, 7f, 7f, 7f, 7f);   // lọt trong góc bo của viền
            clip.gameObject.AddComponent<RectMask2D>();
            Image cloth = Ui.Img(clip, Luxe("velvet", 0f, UiSprites.Round), JewelCloth, "Velvet");
            cloth.type = Image.Type.Tiled;
            cloth.pixelsPerUnitMultiplier = 2.6f;
            Ui.Stretch(cloth.rectTransform);
            Image lamp = Ui.Img(clip, UiSprites.SoftGlow(), new Color(1f, 0.86f, 0.62f, 0.30f), "Lamp");   // đèn rọi từ trên
            Ui.Place(lamp.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -size.y * 0.25f), new Vector2(size.x * 0.95f, size.y * 1.5f));
            LuxeSliced(box, "rim", 40f, 24f, UiSprites.Frame);
            return clip;
        }

        /// <summary>Sân khấu của 1 viên đá: tia vàng xoay chậm phía sau, viên đá lớn ở giữa.</summary>
        private static void JewelStage(Transform card, AdultForm f, Vector2 pos, float width)
        {
            RectTransform clip = JewelCase(card, new Vector2(0.5f, 0.5f), pos, new Vector2(width, StageH));
            Image rays = Ui.Img(clip, Luxe("rays", 0f, UiSprites.SoftGlow), new Color(1f, 0.86f, 0.5f, 0.5f), "Rays");
            Ui.Place(rays.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 620f));
            rays.gameObject.AddComponent<UiSpin>().Speed = -8f;
            GemSpin.Single(clip, f, 186f, new Vector2(0.5f, 0.5f), new Vector2(0f, -2f), true);
        }
    }
}
