using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    public static partial class GardenUi
    {
        /// <summary>
        /// Album bưu thiếp đi dạo (mốc 6): 1 tấm to mỗi lần (ảnh + câu bé viết + kỷ vật + tem ngày, giờ, tuyến, trời), mũi tên lật trước / sau.
        /// Đóng bằng nút X hoặc chạm ra ngoài album (25/12). Ảnh nạp khi lật tới, thả khi lật đi hoặc đóng (giữ RAM thấp).
        /// `cards` mới nhất trước; `loadPhoto(tên file)` trả texture (hoặc null nếu ảnh đã mất).
        /// </summary>
        public static void ShowPostcards(string petName, IList<WalkPostcard> cards, int start, Func<string, Texture2D> loadPhoto)
        {
            if (cards == null || cards.Count == 0)
            {
                Toast("Chưa có bưu thiếp nào. Dắt " + petName + " đi dạo nhé", 2.6f);
                return;
            }
            RectTransform area = Bubble("Postcards");
            if (area == null) return;
            Image outside = Ui.Img(area, null, new Color(0f, 0f, 0f, 0f), "Outside");   // chạm ra ngoài album là đóng
            Ui.Stretch(outside.rectTransform);
            outside.raycastTarget = true;
            var off = outside.gameObject.AddComponent<Button>();
            off.transition = Selectable.Transition.None;
            off.onClick.AddListener(Close);
            RectTransform card = BubbleCard(area, new Vector2(960f, 1260f), color: UiTheme.Paper);
            Badge(card, UiIcon.Camera, UiStyle.Sun);
            Button close = Ui.IconButton(card, UiIcon.Close, UiStyle.Light, 88f, "PostcardsClose");
            Ui.Place((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(-70f, -70f), new Vector2(88f, 88f));
            close.onClick.AddListener(Close);

            Text title = Ui.Fit(Ui.Label(card, "Bưu thiếp của " + petName, 42, UiTheme.Ink, TextAnchor.MiddleCenter, true), 24);
            Ui.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(700f, 64f));

            // tấm ảnh: viền trắng như ảnh in, hơi nghiêng
            RectTransform frame = Ui.Node(card, "Frame");
            Ui.Place(frame, new Vector2(0.5f, 1f), new Vector2(0f, -470f), new Vector2(820f, 620f));
            frame.localRotation = Quaternion.Euler(0f, 0f, -1.5f);
            Ui.ShadowFor(frame, 16f, 0.22f, 8f);
            Image white = Ui.Rounded(frame, Color.white, 16f, "White");
            Ui.Stretch(white.rectTransform);
            var photoGo = new GameObject("Photo", typeof(RectTransform));
            photoGo.transform.SetParent(frame, false);
            Ui.Stretch((RectTransform)photoGo.transform, 16f, 16f, 16f, 16f);
            var photo = photoGo.AddComponent<RawImage>();
            photo.raycastTarget = false;
            Image empty = Ui.Icon(frame, UiIcon.Paw, new Color(UiTheme.InkSoft.r, UiTheme.InkSoft.g, UiTheme.InkSoft.b, 0.35f), 150f, "NoPhoto");
            Ui.Place(empty.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 150f));

            Text caption = Ui.Label(card, "", 38, UiTheme.Ink, TextAnchor.MiddleCenter);
            caption.supportRichText = false;
            caption.fontStyle = FontStyle.Italic;
            Ui.Place(Ui.Fit(caption, 24).rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 430f), new Vector2(820f, 150f));
            Text keep = Ui.Fit(Ui.Label(card, "", 32, UiTheme.InkSoft), 22);
            Ui.Place(keep.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 330f), new Vector2(820f, 50f));
            Text stamp = Ui.Fit(Ui.Label(card, "", 28, UiTheme.InkSoft), 20);
            Ui.Place(stamp.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 270f), new Vector2(820f, 44f));
            RectTransform paws = Ui.Node(card, "Paws");   // chưa có bộ não AI: dấu chân thay chữ
            Ui.Place(paws, new Vector2(0.5f, 0f), new Vector2(0f, 430f), new Vector2(400f, 100f));
            for (int i = 0; i < 3; i++)
            {
                Image p = Ui.Icon(paws, UiIcon.Paw, UiTheme.Accent, 64f, "Paw" + i);
                Ui.Place(p.rectTransform, new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 110f, i == 1 ? 14f : -6f), new Vector2(64f, 64f));
                p.rectTransform.localRotation = Quaternion.Euler(0f, 0f, i * 12f - 12f);
            }

            Button prev = Ui.IconButton(card, UiIcon.Back, UiStyle.Light, 120f, "Prev");
            Ui.Place((RectTransform)prev.transform, new Vector2(0.5f, 0f), new Vector2(-300f, 140f), new Vector2(120f, 120f));
            Button next = Ui.IconButton(card, UiIcon.Next, UiStyle.Light, 120f, "Next");
            Ui.Place((RectTransform)next.transform, new Vector2(0.5f, 0f), new Vector2(300f, 140f), new Vector2(120f, 120f));
            Text page = Ui.Label(card, "", 32, UiTheme.InkSoft);
            Ui.Place(page.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 140f), new Vector2(300f, 60f));

            var owned = card.gameObject.AddComponent<UiOwnedTextures>();
            int index = Mathf.Clamp(start, 0, cards.Count - 1);

            void Show(int i)
            {
                index = (i % cards.Count + cards.Count) % cards.Count;
                WalkPostcard c = cards[index];
                foreach (Texture t in owned.Textures)   // ảnh tấm trước: thả
                    if (t != null) UnityEngine.Object.Destroy(t);
                owned.Textures.Clear();
                Texture2D tex = null;
                if (!string.IsNullOrEmpty(c.Photo) && loadPhoto != null)
                {
                    try { tex = loadPhoto(c.Photo); }
                    catch (Exception e) { Debug.LogWarning("[PawAI] Đọc ảnh bưu thiếp lỗi: " + e.Message); }
                }
                if (tex != null) owned.Textures.Add(tex);
                photo.texture = tex;
                photo.enabled = tex != null;
                empty.enabled = tex == null;
                bool written = !string.IsNullOrEmpty(c.Caption);
                caption.text = written ? "“" + c.Caption + "”" : "";
                paws.gameObject.SetActive(!written);
                string moment = c.Moment >= 0 ? WalkCatalog.MomentName(c.Moment) : null;
                string kept = c.Keepsake >= 0 ? WalkCatalog.KeepsakeName(c.Keepsake) : null;
                string place = NookBook.Name(c.Nook);
                keep.text = kept != null ? petName + " ngậm về " + kept + (place != null ? " · " + place : moment != null ? " · " + moment : "")
                          : place != null ? "Hôm ấy hai đứa ghé " + place
                          : moment != null ? "Hôm ấy " + petName + " được " + moment : petName + " đi dạo cùng bạn";
                stamp.text = WalkMind.PostcardStamp(c);
                page.text = (index + 1) + " / " + cards.Count;
                prev.interactable = next.interactable = cards.Count > 1;
            }

            prev.onClick.AddListener(() =>
            {
                Sfx.Play(SoundId.PageTurn, 0.45f);
                Show(index - 1);
            });
            next.onClick.AddListener(() =>
            {
                Sfx.Play(SoundId.PageTurn, 0.45f);
                Show(index + 1);
            });
            Show(index);
        }
    }
}
