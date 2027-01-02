using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    public static partial class GardenUi
    {
        /// <summary>1 ô vuông của <see cref="ShowGrid"/>.</summary>
        public sealed class GridTile
        {
            public string Name, Sub;
            public UiIcon Icon;

            /// <summary>Hình mặt ô (Resources/UI/Tiles, đã bo góc sẵn) thay cho icon; null = dùng icon.</summary>
            public string Picture;

            /// <summary>Icon nằm trong tủ nhung viền vàng (đá chọn hệ). Các ô ngang hàng trong 1 thẻ thì bật cho cả thẻ.</summary>
            public bool Case;

            /// <summary>Món bán ở quầy: chữ trên viên giá có đồng Coin ("40"); null = không phải món bán.</summary>
            public string Price;

            /// <summary>Giá là tiền thật (chữ do cửa hàng ứng dụng đưa): không vẽ hình tiền cạnh giá.</summary>
            public bool Money;

            /// <summary>Hình cạnh số trên viên giá: Coin (mặc định) hoặc Gem khi giá tính bằng Ngọc.</summary>
            public UiIcon PriceIcon;

            /// <summary>Lý do chưa chọn được ("Thiếu 12 Coin", "Túi đầy"): ô mờ đi + nhãn xám; chạm vào vẫn báo lý do ở bên gọi. null = chọn được.</summary>
            public string Locked;
        }

        /// <summary>Cỡ ô: Picture = 2 ô vuông to có hình (Ra ngoài) · Icon = ô vuông có icon lớn (quầy, túi) · Goods = ô món hàng có giá.</summary>
        public enum GridKind { Picture = 0, Icon = 1, Goods = 2 }

        /// <summary>
        /// Thẻ chọn dạng ô vuông 2 cột (Dat 25/12: "có vài chỗ tô màu khác options còn lại gây khó hiểu... làm lại UI chỗ này thành 2 ô vuông to").
        /// Luật chung của mọi thẻ chọn: các lựa chọn ngang hàng thì CÙNG 1 màu giấy; màu khác chỉ để nói trạng thái (đang chọn, đang bật, khóa) hoặc
        /// cho 1 nút đồng ý duy nhất; cần nhắc gì thì gắn nhãn nhỏ, không tô cả ô. Bấm X: chosen(-1).
        /// </summary>
        public static void ShowGrid(string title, string body, IList<GridTile> tiles, GridKind kind, Action<int> chosen, UiIcon? icon = null, AdultForm hero = AdultForm.None)
        {
            const float W = 960f, Pad = 44f, Gap = 22f, MaxGrid = 1064f;
            int n = tiles.Count, lines = (n + 1) / 2;
            float tileH = kind == GridKind.Picture ? 520f : kind == GridKind.Icon ? n > 0 && tiles[0].Case ? 338f : 330f : 318f;
            float bodyW = W - Pad * 2f, tileW = (bodyW - Gap) * 0.5f;
            float bodyH = string.IsNullOrEmpty(body) ? 0f : Mathf.Clamp(Lines(body, 32, bodyW) * 32f * 1.36f + 10f, 44f, 300f);
            float stage = hero != AdultForm.None ? StageH + 16f : 0f;
            float head = HeadH + stage + (bodyH > 0f ? bodyH + 18f : 0f), gridH = lines * tileH + (lines - 1) * Gap, shown = Mathf.Min(gridH, MaxGrid);
            float h = head + shown + Pad, top = h * 0.5f;
            RectTransform area = Bubble("Grid");
            if (area == null) return;
            RectTransform card = BubbleCard(area, new Vector2(W, h));
            void Pick(int i)
            {
                Close();
                chosen?.Invoke(i);
            }
            Head(card, title, () => Pick(-1), icon);
            if (stage > 0f) JewelStage(card, hero, new Vector2(0f, top - HeadH - StageH * 0.5f), bodyW);
            if (bodyH > 0f)
            {
                Text b = Ui.Label(card, body, 32, UiTheme.InkSoft, TextAnchor.UpperLeft);
                b.lineSpacing = 1f;
                Box(b, new Vector2(0f, top - HeadH - stage - bodyH * 0.5f), new Vector2(bodyW, bodyH));
            }
            bool scroll = gridH > MaxGrid;
            Transform list = scroll ? ScrollBox(card, new Vector2(0f, top - head - shown * 0.5f), new Vector2(bodyW + 16f, shown), gridH) : (Transform)card;
            float y0 = scroll ? -tileH * 0.5f : top - head - tileH * 0.5f;
            for (int i = 0; i < n; i++)
            {
                int index = i;
                float x = n % 2 == 1 && i == n - 1 ? 0f : (i % 2 == 0 ? -1f : 1f) * (tileW + Gap) * 0.5f;   // ô lẻ cuối nằm giữa
                Button b = TileButton(list, tiles[i], kind, new Vector2(x, y0 - i / 2 * (tileH + Gap)), new Vector2(tileW, tileH));
                if (scroll) Anchor(b.transform, new Vector2(0.5f, 1f));
                b.onClick.AddListener(() => Pick(index));
            }
        }

        private static Button TileButton(Transform parent, GridTile d, GridKind kind, Vector2 pos, Vector2 size)
        {
            bool on = d.Locked == null;
            RectTransform root = Ui.Node(parent, "Tile");
            Ui.Place(root, new Vector2(0.5f, 0.5f), pos, size);
            const float r = 38f;
            Ui.ShadowFor(root, r, 0.2f, 6f);
            Image edge = Ui.Rounded(root, Prim.Hex("#CDA36C"), r, "Edge");   // viền + bề dày dưới, là chỗ nhận chạm
            Ui.Stretch(edge.rectTransform);
            edge.raycastTarget = true;
            Image face = Ui.Rounded(root, UiTheme.Card, r - 4f, "Face");
            face.sprite = UiSprites.Bevel();
            Ui.Stretch(face.rectTransform, 4f, 10f, 4f, 4f);
            RectTransform f = face.rectTransform;
            Color ink = on ? UiTheme.Ink : UiTheme.InkOff, soft = on ? UiTheme.InkSoft : UiTheme.InkOff;
            float w = size.x - 8f;
            if (kind == GridKind.Goods) Goods(f, d, on, on ? ink : UiTheme.InkSoft, soft, w);
            else
            {
                float picH;
                if (kind == GridKind.Picture)
                {
                    picH = (w - 24f) * 680f / 768f;
                    Image pic = Ui.Img(f, TilePicture(d.Picture), Color.white, "Picture");
                    Ui.Place(pic.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -12f - picH * 0.5f), new Vector2(w - 24f, picH));
                }
                else
                {
                    picH = d.Case ? 168f : 158f;
                    var at = new Vector2(0f, -12f - picH * 0.5f);
                    if (d.Case)
                    {
                        RectTransform box = JewelCase(f, new Vector2(0.5f, 1f), at, new Vector2(w - 24f, picH));
                        Jewel(box, d.Icon, IsStone(d.Icon, out _) ? 120f : 104f, new Vector2(0.5f, 0.5f), Vector2.zero, true, on);
                    }
                    else
                    {
                        ItemShelf(f, new Vector2(0.5f, 1f), at, new Vector2(w - 24f, picH));
                        Jewel(f, d.Icon, IsStone(d.Icon, out _) ? 112f : 122f, new Vector2(0.5f, 1f), at, false, on);
                    }
                }
                Text name = Ui.Fit(Ui.Label(f, d.Name, kind == GridKind.Picture ? 48 : 40, ink, TextAnchor.MiddleCenter, true), 24);
                Ui.Place(name.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -picH - 12f - 36f), new Vector2(w - 36f, 62f));
                float subTop = picH + 12f + 68f;
                Text sub = Ui.Fit(Ui.Label(f, on ? d.Sub ?? "" : d.Locked, 27, soft, TextAnchor.UpperCenter), 18);
                sub.lineSpacing = 1f;
                Ui.Stretch(sub.rectTransform, 22f, 8f, 22f, subTop);
            }
            var b = root.gameObject.AddComponent<Button>();
            b.targetGraphic = face;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => Sfx.Play(SoundId.UiTap, 0.3f));
            var press = root.gameObject.AddComponent<UiPress>();
            press.Face = f;
            press.Depth = 6f;
            press.Inset = 4f;
            return b;
        }

        /// <summary>Ô món hàng: icon + tên + gói ở trên, tác dụng ở giữa, viên giá dưới cùng (mọi món cùng màu; chưa mua được thì viên xám ghi lý do).</summary>
        private static void Goods(RectTransform f, GridTile d, bool on, Color ink, Color soft, float w)
        {
            const float Left = 156f;
            ItemShelf(f, new Vector2(0f, 1f), new Vector2(80f, -78f), new Vector2(134f, 134f));
            Jewel(f, d.Icon, 98f, new Vector2(0f, 1f), new Vector2(80f, -78f), false, on);
            Text name = Ui.Fit(Ui.Label(f, d.Name, 40, ink, TextAnchor.LowerLeft, true), 22);
            Ui.Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(Left + (w - Left - 16f) * 0.5f, -48f), new Vector2(w - Left - 16f, 60f));
            string pack = d.Sub ?? "", note = "";
            int cut = pack.IndexOf('\n');
            if (cut >= 0)
            {
                note = pack.Substring(cut + 1);
                pack = pack.Substring(0, cut);
            }
            Text p = Ui.Fit(Ui.Label(f, pack, 27, on ? UiTheme.InkAccent : soft, TextAnchor.UpperLeft, true), 18);
            Ui.Place(p.rectTransform, new Vector2(0f, 1f), new Vector2(Left + (w - Left - 16f) * 0.5f, -102f), new Vector2(w - Left - 16f, 44f));
            Text t = Ui.Fit(Ui.Label(f, note, 26, soft, TextAnchor.UpperLeft), 18);
            t.lineSpacing = 1f;
            Ui.Stretch(t.rectTransform, 24f, 82f, 20f, 146f);
            Image pill = Ui.Rounded(f, on ? UiTheme.AccentDeep : UiTheme.Side(UiStyle.Stone), 29f, "Price");
            Ui.Place(pill.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 45f), new Vector2(w - 36f, 62f));
            Image mask = Ui.Rounded(pill.rectTransform, on ? UiTheme.Accent : UiTheme.Face(UiStyle.Stone), 27f, "PriceFace");
            Ui.Stretch(mask.rectTransform, 2.5f, 5f, 2.5f, 2.5f);
            string label = on ? d.Price : d.Locked;
            Text money = Ui.Fit(Ui.Label(mask.rectTransform, label, on ? 36 : 30, on ? UiTheme.InkDark : UiTheme.TextOn(UiStyle.Stone), TextAnchor.MiddleCenter, true), 18);
            bool coin = on && !d.Money && label != null && label.Length > 0 && char.IsDigit(label[0]);
            Ui.Stretch(money.rectTransform, coin ? 52f : 14f, 0f, 14f, 0f);
            if (coin) Ui.Disc(mask.rectTransform, d.PriceIcon, 40f, new Vector2(0.5f, 0.5f), new Vector2(-label.Length * 11f - 14f, 1f));
        }

        private static readonly Dictionary<string, Sprite> Pictures = new Dictionary<string, Sprite>();

        private static Sprite TilePicture(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (Pictures.TryGetValue(name, out Sprite s) && s != null) return s;
            Texture2D t = Resources.Load<Texture2D>("UI/Tiles/" + name);
            return Pictures[name] = t == null ? null : Sprite.Create(t, new Rect(0f, 0f, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.zero);
        }
    }
}
