using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    /// <summary>Kéo ngang trên khung xem to để xoay bé.</summary>
    public sealed class CatPickDrag : MonoBehaviour, IDragHandler
    {
        public Action<float> Turn;

        public void OnDrag(PointerEventData e) => Turn?.Invoke(e.delta.x);
    }

    public static partial class GardenUi
    {
        /// <summary>Màu phông sau lưng 4 bé: máy quay tô, màn chọn lót sẵn (lúc hình chưa kịp quay).</summary>
        public static readonly Color CatPickBack = Prim.Hex("#A9C9B0");

        /// <summary>Dữ liệu + việc của màn chọn mèo. Hình bé do <see cref="CatPickBooth"/> quay trực tiếp; màn này chỉ bày.</summary>
        public sealed class CatPick
        {
            public string Title, Lead;
            public Func<IList<PetDna>> Options;

            /// <summary>Hình ô nhỏ thứ i / hình to của bé đang chọn.</summary>
            public Func<int, Texture> Tile;
            public Func<Texture> Big;

            /// <summary>Khung xem to vừa đổi tỉ lệ (rộng / cao).</summary>
            public Action<float> Framed;
            public Action<int> Focus;
            public Action<bool> Grown;
            public Action<float> Turn;

            public Func<int> RerollsLeft;
            public Action Reroll;
            public Action<int> Chosen;
        }

        /// <summary>
        /// Màn chọn 1 trong 4 mẫu mèo (Dat 26/12), phủ kín màn: khung xem to của bé đang chọn (kéo để xoay, xem lúc nhỏ / lúc lớn), tên giống + nét nhìn thấy được,
        /// 4 ô cùng màu giấy (ô đang chọn màu mật ong), "Xem 4 bé khác" và "Chọn bé này". Bắt buộc chọn nên không có nút X.
        /// </summary>
        public static void ShowCatPick(CatPick p)
        {
            RectTransform area = Layer("CatPick");
            _sticky = _capture = true;
            var layer = (RectTransform)area.parent;
            Image wall = Ui.Board(layer, 60f, "Wall");   // vách gỗ che kín vườn
            wall.color = new Color(0.78f, 0.72f, 0.66f, 1f);
            wall.raycastTarget = true;
            wall.transform.SetAsFirstSibling();
            Image under = Ui.Img(layer, null, UiTheme.WoodDark, "Under");   // góc bo của vách
            Ui.Stretch(under.rectTransform);
            under.transform.SetAsFirstSibling();

            RectTransform card = Ui.Node(area, "Card");
            card.anchorMin = new Vector2(0.5f, 0f);
            card.anchorMax = new Vector2(0.5f, 1f);
            card.sizeDelta = new Vector2(1016f, -108f);
            card.anchoredPosition = new Vector2(0f, -18f);
            Ui.Sheet(card);
            Head(card, p.Title, null, UiIcon.Paw);
            const float W = 940f;
            Text lead = Ui.Fit(Ui.Label(card, p.Lead, 32, UiTheme.InkSoft), 22);
            lead.lineSpacing = 1f;
            Ui.Place(lead.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -HeadH - 42f), new Vector2(W, 88f));

            // khung xem to
            const float BigTop = HeadH + 96f, BigBottom = 640f;
            RectTransform big = Ui.Node(card, "Big");
            big.anchorMin = new Vector2(0.5f, 0f);
            big.anchorMax = new Vector2(0.5f, 1f);
            big.offsetMin = new Vector2(-W * 0.5f, BigBottom);
            big.offsetMax = new Vector2(W * 0.5f, -BigTop);
            Image back = Ui.Img(big, null, CatPickBack, "Back");
            Ui.Stretch(back.rectTransform, 9f, 9f, 9f, 9f);
            RawImage view = Photo(big, "View");
            Ui.Stretch((RectTransform)view.transform, 9f, 9f, 9f, 9f);
            view.raycastTarget = true;
            view.gameObject.AddComponent<CatPickDrag>().Turn = dx => p.Turn?.Invoke(dx);
            Image rim = Ui.Rounded(big, Color.white, 34f, "Frame");
            rim.sprite = UiSprites.Frame();
            Ui.Stretch(rim.rectTransform);

            // lúc nhỏ / lúc lớn: 2 nhãn ngang hàng, nhãn đang xem màu mật ong
            bool grown = false;
            Button small = Ui.Button(big, "Lúc nhỏ", UiStyle.Sun, new Vector2(190f, 76f), null, 30);
            Ui.Place((RectTransform)small.transform, new Vector2(0.5f, 0f), new Vector2(-102f, 66f), new Vector2(190f, 76f));
            Button tall = Ui.Button(big, "Lúc lớn", UiStyle.Light, new Vector2(190f, 76f), null, 30);
            Ui.Place((RectTransform)tall.transform, new Vector2(0.5f, 0f), new Vector2(102f, 66f), new Vector2(190f, 76f));
            void Age(bool g)
            {
                if (g == grown) return;
                grown = g;
                Ui.Restyle(small, g ? UiStyle.Light : UiStyle.Sun);
                Ui.Restyle(tall, g ? UiStyle.Sun : UiStyle.Light);
                p.Grown?.Invoke(g);
            }
            small.onClick.AddListener(() => Age(false));
            tall.onClick.AddListener(() => Age(true));

            Text name = Ui.Fit(Ui.Label(card, "", 50, UiTheme.Ink, TextAnchor.MiddleCenter, true), 30);
            Ui.Place(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 594f), new Vector2(W, 66f));
            Text line = Ui.Fit(Ui.Label(card, "", 31, UiTheme.InkSoft), 22);
            Ui.Place(line.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 540f), new Vector2(W, 48f));

            // 4 ô
            const float Gap = 18f, TileH = 306f;
            float tileW = (W - Gap * 3f) / 4f;
            var edges = new Image[CatLitter.Count];
            var faces = new Image[CatLitter.Count];
            var checks = new GameObject[CatLitter.Count];
            var views = new RawImage[CatLitter.Count];
            var names = new Text[CatLitter.Count];
            int at = 0;
            for (int i = 0; i < CatLitter.Count; i++)
            {
                int index = i;
                RectTransform root = Ui.Node(card, "Cat" + i);
                Ui.Place(root, new Vector2(0.5f, 0f), new Vector2((i - 1.5f) * (tileW + Gap), 184f + TileH * 0.5f), new Vector2(tileW, TileH));
                Ui.ShadowFor(root, 34f, 0.2f, 6f);
                edges[i] = Ui.Rounded(root, UiTheme.Side(UiStyle.Light), 34f, "Edge");
                Ui.Stretch(edges[i].rectTransform);
                edges[i].raycastTarget = true;
                faces[i] = Ui.Rounded(root, UiTheme.Card, 30f, "Face");
                faces[i].sprite = UiSprites.Bevel();
                Ui.Stretch(faces[i].rectTransform, 4f, 10f, 4f, 4f);
                float pic = tileW - 28f;
                Image mat = Ui.Img(faces[i].rectTransform, null, CatPickBack, "Back");
                Ui.Place(mat.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -10f - pic * 0.5f), new Vector2(pic, pic));
                views[i] = Photo(faces[i].rectTransform, "Photo");
                Ui.Place((RectTransform)views[i].transform, new Vector2(0.5f, 1f), new Vector2(0f, -10f - pic * 0.5f), new Vector2(pic, pic));
                names[i] = Ui.Fit(Ui.Label(faces[i].rectTransform, "", 34, UiTheme.Ink, TextAnchor.MiddleCenter, true), 20);
                Ui.Place(names[i].rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 38f), new Vector2(tileW - 24f, 56f));
                RectTransform check = Ui.Node(faces[i].rectTransform, "Check");
                Ui.Place(check, new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(56f, 56f));
                Image dot = Ui.Img(check, UiSprites.Dot(), UiTheme.LeafDeep, "Dot");
                Ui.Stretch(dot.rectTransform);
                Image tick = Ui.Icon(check, UiIcon.Check, Color.white, 34f);
                Ui.Place(tick.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34f, 34f));
                checks[i] = check.gameObject;
                var b = root.gameObject.AddComponent<Button>();
                b.targetGraphic = faces[i];
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() =>
                {
                    Sfx.Play(SoundId.UiTap, 0.3f);
                    Select(index);
                });
                var press = root.gameObject.AddComponent<UiPress>();
                press.Face = faces[i].rectTransform;
                press.Depth = 6f;
                press.Inset = 4f;
            }

            Button other = Ui.Button(card, "Xem 4 bé khác", UiStyle.Light, new Vector2(440f, 116f), null, 36);
            Ui.Place((RectTransform)other.transform, new Vector2(0.5f, 0f), new Vector2(-250f, 98f), new Vector2(440f, 116f));
            Button take = Ui.Button(card, "Chọn bé này", UiStyle.Mint, new Vector2(480f, 116f), UiIcon.Check, 42);
            Ui.Place((RectTransform)take.transform, new Vector2(0.5f, 0f), new Vector2(230f, 98f), new Vector2(480f, 116f));

            void Select(int i)
            {
                at = i;
                PetDna d = p.Options()[i];
                name.text = SpeciesCatalog.NameOf(d);
                line.text = CatWords.Line(d);
                for (int k = 0; k < CatLitter.Count; k++)
                {
                    edges[k].color = UiTheme.Side(k == i ? UiStyle.Sun : UiStyle.Light);
                    faces[k].color = k == i ? UiTheme.Honey : UiTheme.Card;
                    checks[k].SetActive(k == i);
                }
                p.Focus?.Invoke(i);
                view.texture = p.Big?.Invoke();
            }

            void Fill()
            {
                IList<PetDna> four = p.Options();
                for (int i = 0; i < CatLitter.Count; i++)
                {
                    names[i].text = CatWords.Short(four[i]);
                    views[i].texture = p.Tile?.Invoke(i);
                }
                int left = p.RerollsLeft?.Invoke() ?? 0;
                Ui.SetLabel(other, left > 0 ? "Xem 4 bé khác (" + left + ")" : "Hết lượt đổi");
                Ui.Restyle(other, UiStyle.Light, left > 0);
                Select(0);
            }

            other.onClick.AddListener(() =>
            {
                if ((p.RerollsLeft?.Invoke() ?? 0) <= 0) return;
                p.Reroll?.Invoke();
                Sfx.Play(SoundId.PageTurn, 0.45f);
                Fill();
            });
            bool done = false;
            take.onClick.AddListener(() =>
            {
                if (done) return;   // chạm đúp: chỉ chọn 1 lần
                done = true;
                Close();
                p.Chosen?.Invoke(at);
            });
            Fill();

            float shape = 0f;
            card.gameObject.AddComponent<UiTicker>().Tick = () =>
            {
                Rect r = ((RectTransform)view.transform).rect;
                float now = r.width / Mathf.Max(1f, r.height);
                if (r.height < 1f || Mathf.Abs(now - shape) < 0.005f) return;
                shape = now;
                p.Framed?.Invoke(now);
            };
        }

        /// <summary>1 ô hình động (RenderTexture).</summary>
        private static RawImage Photo(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<RawImage>();
            img.raycastTarget = false;
            return img;
        }
    }
}
