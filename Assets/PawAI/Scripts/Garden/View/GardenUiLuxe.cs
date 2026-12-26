using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Chất liệu sang của thẻ battle pass (Dat 26/12: "Battle pass làm giao diện luxury hơn"): gỗ óc chó nạm vàng, nhung chần theo màu của mùa, biển sơn mài, nút vàng.
    /// Vẫn là gỗ như mọi thẻ khác, chỉ quý hơn. Hình vẽ bằng Tools/Icons/pass_art.py, nằm ở Resources/UI/Pass; thiếu hình nào thì lùi về hình có sẵn của UiSprites.
    /// </summary>
    public static partial class GardenUi
    {
        /// <summary>Màu của 1 mùa: nhung nền, ô quà VIP, ánh sáng sau quà lớn.</summary>
        private readonly struct Velvet
        {
            public readonly Color Cloth, Cell, Glow;

            public Velvet(string cloth, string cell, string glow)
            {
                Cloth = Prim.Hex(cloth);
                Cell = Prim.Hex(cell);
                Glow = Prim.Hex(glow);
            }
        }

        private static readonly Velvet[] Velvets =
        {
            new Velvet("#6B2A70", "#7A3480", "#E58BE0"),   // Vương miện vàng: tím mận
            new Velvet("#2C4396", "#3550A8", "#8FB4FF"),   // Đêm đầy sao: xanh đêm
            new Velvet("#176552", "#1F7A62", "#7BE3B6"),   // Vườn ngọc: xanh ngọc lục bảo
            new Velvet("#8E2F52", "#A03C61", "#FFA9C4"),   // Hoa anh đào: đỏ rượu
        };

        private static readonly Color OnVelvet = Prim.Hex("#FFF0CF"), OnVelvetSoft = Prim.Hex("#E9CFA4"), OnVelvetGold = Prim.Hex("#FFD978");

        private static readonly Dictionary<string, Sprite> LuxeArt = new Dictionary<string, Sprite>();

        private static Sprite Luxe(string name, float border, Func<Sprite> fallback)
        {
            if (LuxeArt.TryGetValue(name, out Sprite s) && s != null) return s;
            Texture2D t = Resources.Load<Texture2D>("UI/Pass/" + name);
            return LuxeArt[name] = t == null ? fallback() : Sprite.Create(t, new Rect(0f, 0f, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        /// <summary>Hình 9 mảnh phủ kín cha, góc vẽ ở cỡ `corner` đơn vị UI.</summary>
        private static Image LuxeSliced(Transform parent, string name, float border, float corner, Func<Sprite> fallback, Color? tint = null)
        {
            Sprite s = Luxe(name, border, fallback);
            Image img = Ui.Img(parent, s, tint ?? Color.white, name);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = border / Mathf.Max(2f, corner);
            Ui.Stretch(img.rectTransform);
            return img;
        }

        /// <summary>Thân thẻ nhung khung vàng, neo dưới màn như <see cref="BubbleCard"/>. Đầu đề = biển sơn mài + nút X.</summary>
        private static RectTransform LuxeCard(RectTransform area, Vector2 size, Velvet v, string title, UiIcon icon, Action close)
        {
            RectTransform card = Ui.Node(area, "Card");
            card.sizeDelta = size;
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0f);
            card.anchoredPosition = new Vector2(0f, 40f);
            Ui.ShadowFor(card, 40f, 0.5f, 14f);
            Image cloth = Ui.Img(card, Luxe("velvet", 0f, UiSprites.Round), v.Cloth, "Velvet");
            cloth.type = Image.Type.Tiled;
            cloth.pixelsPerUnitMultiplier = 1.9f;
            cloth.raycastTarget = true;
            Ui.Stretch(cloth.rectTransform, 14f, 14f, 14f, 14f);
            LuxeSliced(card, "frame", 190f, 118f, UiSprites.Frame);

            RectTransform sign = Ui.Node(card, "Sign");
            sign.anchorMin = new Vector2(0f, 1f);
            sign.anchorMax = new Vector2(1f, 1f);
            sign.anchoredPosition = new Vector2(0f, -46f);
            sign.sizeDelta = new Vector2(30f, 120f);
            Ui.ShadowFor(sign, 26f, 0.45f, 9f);
            LuxeSliced(sign, "sign", 40f, 40f, UiSprites.Board);
            Ui.Disc(sign, icon, 80f, new Vector2(0f, 0.5f), new Vector2(92f, 2f), true);
            Text t = Ui.Shadowed(Ui.Fit(Ui.Label(sign, title, 50, OnVelvetGold, TextAnchor.MiddleLeft, true), 26), new Color(0.08f, 0.02f, 0.02f, 0.9f), -3f);
            Ui.Stretch(t.rectTransform, 156f, 8f, 132f, 6f);
            Button x = Ui.IconButton(card, UiIcon.Close, UiStyle.Light, 82f, "Close");
            Ui.Place((RectTransform)x.transform, new Vector2(1f, 1f), new Vector2(-58f, -47f), new Vector2(82f, 86f));
            x.onClick.AddListener(() => close());
            card.gameObject.AddComponent<UiPop>();
            return card;
        }

        /// <summary>Nút vàng (mua VIP, thẻ đang chọn). shine = vệt sáng quét qua vài giây 1 lần.</summary>
        private static Button GoldBtn(Transform parent, string label, Vector2 pos, Vector2 size, int fontSize, bool shine = false)
        {
            Button b = Btn(parent, label, UiStyle.Sun, pos, size, fontSize);
            UiButtonLook look = b.GetComponent<UiButtonLook>();
            look.Base.color = Prim.Hex("#6E3A0C");
            Sprite s = Luxe("plaque", 40f, UiSprites.Bevel);
            look.Face.sprite = s;
            look.Face.color = Color.white;
            look.Face.pixelsPerUnitMultiplier = 40f / Mathf.Min(size.y * 0.5f, 38f);
            if (!shine) return b;
            RectTransform clip = Ui.Node(look.Face.rectTransform, "Clip");
            Ui.Stretch(clip, 12f, 6f, 12f, 6f);
            clip.gameObject.AddComponent<RectMask2D>();
            clip.SetAsFirstSibling();
            Image beam = Ui.Img(clip, UiSprites.SoftGlow(), new Color(1f, 1f, 1f, 0.75f), "Beam");
            Ui.Place(beam.rectTransform, new Vector2(0f, 0.5f), new Vector2(-120f, 0f), new Vector2(110f, size.y * 2.4f));
            beam.rectTransform.localEulerAngles = new Vector3(0f, 0f, -18f);
            float w = size.x;
            clip.gameObject.AddComponent<UiTicker>().Tick = () =>
            {
                float t = Time.unscaledTime % 3.6f / 0.9f;
                beam.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-120f, w + 120f, Mathf.Clamp01(t)), 0f);
            };
            return b;
        }

        /// <summary>Nút phụ trên nhung: nền sẫm trong, viền vàng, chữ kem.</summary>
        private static Button VelvetBtn(Transform parent, string label, Vector2 pos, Vector2 size, int fontSize)
        {
            Button b = Btn(parent, label, UiStyle.Glass, pos, size, fontSize);
            UiButtonLook look = b.GetComponent<UiButtonLook>();
            look.Base.color = Prim.Hex("#A8691F");
            look.Face.color = Prim.Hex("#3A1A22");
            if (look.Label != null) look.Label.color = OnVelvet;
            return b;
        }
    }
}
