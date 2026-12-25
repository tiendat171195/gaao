using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    public static partial class GardenUi
    {
        private const float AlbumW = 984f, AlbumH = 1540f, AlbumTop = AlbumH * 0.5f;
        private const int PerPage = 4;

        /// <summary>Lần mở album đang xem: của bé nào, trang nào, tấm vừa xoá còn hoàn tác được.</summary>
        private sealed class AlbumView
        {
            public AlbumService Album;
            public Func<string, Texture2D> Load;
            /// <summary>Chỉ xem ảnh của 1 bé ("" = lúc ấp trứng); null = tất cả.</summary>
            public string Pet;
            public int Page;
            public string Undo;
            public float UndoEnds;
        }

        /// <summary>Số giây hoàn tác được sau khi xoá 1 tấm.</summary>
        private const float UndoSeconds = 10f;

        /// <summary>
        /// Album ảnh nuôi bé (Dat 25/12: "cho người chơi xem hình dạng album, có ghi lại ngày giờ và tuổi bé. Cho phép thêm note hoặc xóa hình"): cuốn album giấy dán ảnh,
        /// mỗi trang 4 tấm có băng dính + ngày giờ + tuổi bé, lật trang bằng mũi tên. Nhiều bé thì có hàng nhãn lọc theo bé. Chạm 1 tấm: xem to, ghi chú, xoá.
        /// Ảnh nạp khi lật tới, thả khi lật đi (giữ RAM thấp). `open` = mở thẳng tấm này; `load(đường dẫn)` trả texture (null nếu ảnh hỏng).
        /// </summary>
        public static void ShowAlbumBook(AlbumService album, Func<string, Texture2D> load, string open = null)
        {
            if (album == null) return;
            album.Purge();   // lần xem trước còn tấm chờ hoàn tác: xoá hẳn
            var v = new AlbumView { Album = album, Load = load };
            int at = open != null ? album.Photos().FindIndex(p => p.Id == open) : -1;
            if (at >= 0) AlbumPhotoCard(v, at);
            else AlbumPages(v);
        }

        // ------------------------------------------------------------------ các trang

        private static void AlbumPages(AlbumView v)
        {
            RectTransform area = Bubble("Album");
            if (area == null) return;
            RectTransform card = BubbleCard(area, new Vector2(AlbumW, AlbumH));
            List<KeyValuePair<string, string>> pets = v.Album.Pets();
            if (v.Pet != null && !pets.Exists(p => p.Key == v.Pet)) v.Pet = null;
            Head(card, pets.Count == 1 && pets[0].Key != "" ? "Album của " + pets[0].Value : "Album ảnh", () =>
            {
                Close();
                v.Album.Purge();
            }, UiIcon.Camera);
            float top = AlbumTop - HeadH;
            if (pets.Count > 1)   // nhiều bé (bé đã mất vẫn còn ảnh ở đây): lọc theo bé
            {
                AlbumFilter(card, v, pets, top - 40f);
                top -= 92f;
            }

            // cuốn album: tờ bìa cứng màu giấy sẫm, gáy khoen bên trái
            const float Bottom = -AlbumTop + 156f;
            RectTransform sheet = Ui.Node(card, "Sheet");
            Ui.Place(sheet, new Vector2(0.5f, 0.5f), new Vector2(0f, (top + Bottom) * 0.5f), new Vector2(AlbumW - 56f, top - Bottom));
            Image under = Ui.Rounded(sheet, Prim.Hex("#D9BE93"), 26f, "Under");   // mấy trang bên dưới lộ mép
            Ui.Stretch(under.rectTransform, 4f, -7f, -5f, 6f);
            Image page = Ui.Rounded(sheet, Prim.Hex("#EBD6B0"), 24f, "PageBack");
            Ui.Stretch(page.rectTransform);
            Image fold = Ui.Rounded(sheet, new Color(0.45f, 0.29f, 0.14f, 0.13f), 20f, "Fold");
            fold.rectTransform.anchorMin = Vector2.zero;
            fold.rectTransform.anchorMax = new Vector2(0f, 1f);
            fold.rectTransform.offsetMin = Vector2.zero;
            fold.rectTransform.offsetMax = new Vector2(52f, 0f);
            for (int i = 0; i < 6; i++)
            {
                float y = 1f - (i + 0.5f) / 6f;
                Image hole = Ui.Img(sheet, UiSprites.Dot(), Prim.Hex("#7A5232"), "Hole");
                Ui.Place(hole.rectTransform, new Vector2(0f, y), new Vector2(27f, 0f), new Vector2(24f, 24f));
                Image ring = Ui.Rounded(sheet, Prim.Hex("#B98B52"), 7f, "Ring");
                Ui.Place(ring.rectTransform, new Vector2(0f, y), new Vector2(5f, 0f), new Vector2(46f, 14f));
                Image shine = Ui.Rounded(sheet, Prim.Hex("#F3D9A8"), 3f, "Shine");
                Ui.Place(shine.rectTransform, new Vector2(0f, y), new Vector2(4f, 2f), new Vector2(36f, 4f));
            }

            Button prev = Ui.IconButton(card, UiIcon.Back, UiStyle.Light, 100f, "Prev");
            Ui.Place((RectTransform)prev.transform, new Vector2(0.5f, 0f), new Vector2(-390f, 88f), new Vector2(100f, 106f));
            Button next = Ui.IconButton(card, UiIcon.Next, UiStyle.Light, 100f, "Next");
            Ui.Place((RectTransform)next.transform, new Vector2(0.5f, 0f), new Vector2(390f, 88f), new Vector2(100f, 106f));
            Text number = Ui.Label(card, "", 34, UiTheme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Place(number.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 108f), new Vector2(560f, 46f));
            Text total = Ui.Fit(Ui.Label(card, "", 26, UiTheme.InkSoft), 18);
            Ui.Place(total.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 66f), new Vector2(620f, 40f));

            GameObject shown = null, bar = null;

            void Turn(int to)
            {
                List<AlbumPhoto> photos = v.Album.Photos(v.Pet);
                int pages = Mathf.Max(1, (photos.Count + PerPage - 1) / PerPage);
                v.Page = Mathf.Clamp(to, 0, pages - 1);
                if (shown != null) UnityEngine.Object.Destroy(shown);   // ảnh trang trước thả theo (UiOwnedTextures)
                RectTransform root = Ui.Node(sheet, "Photos");
                Ui.Stretch(root, 52f, 0f, 0f, 0f);
                shown = root.gameObject;
                var owned = shown.AddComponent<UiOwnedTextures>();
                if (photos.Count == 0) AlbumEmpty(root);
                float w = AlbumW - 56f - 52f, h = top - Bottom, cw = w * 0.5f, ch = h * 0.5f;
                for (int i = v.Page * PerPage; i < Mathf.Min(photos.Count, (v.Page + 1) * PerPage); i++)
                {
                    int index = i, slot = i % PerPage;
                    var pos = new Vector2((slot % 2 - 0.5f) * cw, (0.5f - slot / 2) * ch);
                    Button b = AlbumPrint(root, v, photos[i], pos, new Vector2(cw - 40f, ch - 36f), new[] { -1.6f, 1.2f, 1.5f, -1.1f }[slot], pets.Count > 1 && v.Pet == null, owned);
                    b.onClick.AddListener(() => AlbumPhotoCard(v, index));
                }
                number.text = "Trang " + (v.Page + 1) + " / " + pages;
                total.text = photos.Count == 0 ? "" : photos.Count + " ảnh · album chiếm " + AlbumText.Size(v.Album.TotalBytes) + " trên máy";
                Ui.Restyle(prev, UiStyle.Light, v.Page > 0);
                Ui.Restyle(next, UiStyle.Light, v.Page < pages - 1);
            }

            void Flip(int step)
            {
                Sfx.Play(SoundId.PageTurn, 0.45f);
                Turn(v.Page + step);
            }

            prev.onClick.AddListener(() => Flip(-1));
            next.onClick.AddListener(() => Flip(1));
            Turn(v.Page);
            if (v.Undo != null)
                bar = AlbumUndo(card, v, () => Turn(v.Page));
            card.gameObject.AddComponent<UiTicker>().Tick = () =>
            {
                if (bar == null || v.Undo == null || Time.unscaledTime < v.UndoEnds) return;
                UnityEngine.Object.Destroy(bar);   // hết giờ hoàn tác: xoá hẳn file
                bar = null;
                v.Undo = null;
                v.Album.Purge();
                Turn(v.Page);
            };
        }

        /// <summary>Hàng nhãn lọc: Tất cả + từng bé. Các nhãn cùng màu giấy, nhãn đang chọn màu mật ong.</summary>
        private static void AlbumFilter(RectTransform card, AlbumView v, List<KeyValuePair<string, string>> pets, float y)
        {
            Image view = Ui.Img(card, null, new Color(1f, 1f, 1f, 0.01f), "Pets");
            view.raycastTarget = true;
            Ui.Place(view.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(AlbumW - 72f, 86f));
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Ui.Node(view.rectTransform, "Content");
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0f, 0.5f);
            content.anchoredPosition = Vector2.zero;
            float x = 0f;
            for (int i = -1; i < pets.Count; i++)
            {
                string id = i < 0 ? null : pets[i].Key, label = i < 0 ? "Tất cả" : pets[i].Value;
                float w = Mathf.Clamp(label.Length * 19f + 64f, 130f, 320f);
                Button b = Ui.Button(content, label, id == v.Pet ? UiStyle.Sun : UiStyle.Light, new Vector2(w, 74f), null, 32);
                var rt = (RectTransform)b.transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(x, 0f);
                b.onClick.AddListener(() =>
                {
                    v.Pet = id;
                    v.Page = 0;
                    AlbumPages(v);
                });
                x += w + 14f;
            }
            content.sizeDelta = new Vector2(Mathf.Max(AlbumW - 72f, x), 80f);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view.rectTransform;
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
        }

        private static void AlbumEmpty(RectTransform root)
        {
            Ui.Disc(root, UiIcon.Camera, 150f, new Vector2(0.5f, 0.5f), new Vector2(0f, 130f));
            Text t = Ui.Label(root, "Chưa có tấm nào", 44, UiTheme.Ink, TextAnchor.MiddleCenter, true);
            Box(t, new Vector2(0f, -20f), new Vector2(720f, 60f));
            Text how = Ui.Label(root, "Chụp màn hình lúc đang chơi, hoặc bấm nút máy ảnh khi dắt bé đi dạo, ảnh sẽ tự vào đây.", 32, UiTheme.InkSoft);
            how.lineSpacing = 1.05f;
            Box(how, new Vector2(0f, -112f), new Vector2(700f, 110f));
        }

        /// <summary>1 tấm ảnh in dán lên trang: viền trắng, băng dính, ngày giờ + tuổi bé viết ở chân ảnh.</summary>
        private static Button AlbumPrint(RectTransform root, AlbumView v, AlbumPhoto p, Vector2 pos, Vector2 size, float tilt, bool named, UiOwnedTextures owned)
        {
            RectTransform print = Ui.Node(root, "Print");
            Ui.Place(print, new Vector2(0.5f, 0.5f), pos, size);
            print.localRotation = Quaternion.Euler(0f, 0f, tilt);
            Ui.ShadowFor(print, 10f, 0.3f, 7f);
            Image white = Ui.Rounded(print, Prim.Hex("#FFFDF7"), 10f, "White");
            Ui.Stretch(white.rectTransform);
            white.raycastTarget = true;
            const float Edge = 14f, Foot = 104f;
            AlbumPicture(print, v, v.Album.ThumbOf(p), new Vector2(size.x - Edge * 2f, size.y - Edge - Foot), new Vector2(0f, (Foot - Edge) * 0.5f), true, owned);
            Text when = Ui.Fit(Ui.Label(print, AlbumText.Day(p.AtUtc) + " · " + AlbumText.Clock(p.AtUtc), 30, UiTheme.Ink, TextAnchor.MiddleCenter, true), 20);
            Ui.Place(when.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 74f), new Vector2(size.x - 30f, 40f));
            Text age = Ui.Fit(Ui.Label(print, (named && p.PetName != null ? p.PetName + " · " : "") + AlbumText.Age(p), 27, UiTheme.InkSoft), 18);
            Ui.Place(age.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(size.x - 30f, 38f));
            Image tape = Ui.Img(print, null, new Color(0.98f, 0.84f, 0.53f, 0.78f), "Tape");
            Ui.Place(tape.rectTransform, new Vector2(0.5f, 1f), new Vector2(tilt * 14f, 1f), new Vector2(118f, 34f));
            tape.rectTransform.localRotation = Quaternion.Euler(0f, 0f, tilt * 2.2f);
            if (p.Note != null)   // có ghi chú: mẩu giấy nhỏ ló ra ở góc ảnh
            {
                Image slip = Ui.Rounded(print, Prim.Hex("#FFF0B8"), 8f, "NoteSlip");
                Ui.Place(slip.rectTransform, new Vector2(1f, 0f), new Vector2(-58f, Foot + 22f), new Vector2(82f, 52f));
                slip.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 4f);
                for (int i = 0; i < 3; i++)
                {
                    Image line = Ui.Rounded(slip.rectTransform, new Color(0.5f, 0.35f, 0.18f, 0.6f), 2f, "Line");
                    Ui.Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(i == 2 ? -10f : 0f, 13f - i * 13f), new Vector2(i == 2 ? 38f : 58f, 4f));
                }
            }
            var b = print.gameObject.AddComponent<Button>();
            b.targetGraphic = white;
            b.transition = Selectable.Transition.None;
            return b;
        }

        /// <summary>Hình trong khung: cover = cắt giữa cho đầy khung (trang album); không thì hiện trọn tấm, khung ôm theo ảnh. Ảnh thiếu / hỏng: dấu chân mờ. Trả cỡ hình thật.</summary>
        private static Vector2 AlbumPicture(RectTransform parent, AlbumView v, string file, Vector2 box, Vector2 pos, bool cover, UiOwnedTextures owned)
        {
            Texture2D tex = null;
            if (file != null && v.Load != null)
            {
                try { tex = v.Load(file); }
                catch (Exception e) { Debug.LogWarning("[PawAI] Đọc ảnh album lỗi: " + e.Message); }
            }
            if (tex == null)
            {
                Image back = Ui.Rounded(parent, UiTheme.PaperDeep, 6f, "NoPhoto");
                Ui.Place(back.rectTransform, new Vector2(0.5f, 0.5f), pos, box);
                Image paw = Ui.Icon(back.rectTransform, UiIcon.Paw, new Color(UiTheme.InkSoft.r, UiTheme.InkSoft.g, UiTheme.InkSoft.b, 0.35f), 130f);
                Ui.Place(paw.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130f, 130f));
                return box;
            }
            owned.Textures.Add(tex);
            var go = new GameObject("Photo", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<RawImage>();
            img.texture = tex;
            img.raycastTarget = false;
            float want = box.x / box.y, has = (float)tex.width / Mathf.Max(1, tex.height);
            Vector2 size = box;
            if (cover) img.uvRect = has > want ? new Rect(0.5f - want / has * 0.5f, 0f, want / has, 1f) : new Rect(0f, 0.5f - has / want * 0.5f, 1f, has / want);
            else size = has > want ? new Vector2(box.x, box.x / has) : new Vector2(box.y * has, box.y);
            Ui.Place((RectTransform)go.transform, new Vector2(0.5f, 0.5f), pos, size);
            return size;
        }

        /// <summary>Dòng "Đã xóa 1 ảnh" + nút Hoàn tác, tạm nằm chỗ số trang giữa 2 mũi tên (không che ảnh, không chặn gì).</summary>
        private static GameObject AlbumUndo(RectTransform card, AlbumView v, Action restored)
        {
            RectTransform bar = Ui.Node(card, "Undo");
            Ui.Place(bar, new Vector2(0.5f, 0f), new Vector2(0f, 88f), new Vector2(640f, 112f));
            Ui.ShadowFor(bar, 28f, 0.34f, 8f);
            Ui.Board(bar, 26f).raycastTarget = true;
            Text t = Ui.Shadowed(Ui.Label(bar, "Đã xóa 1 ảnh", 36, UiTheme.OnWood, TextAnchor.MiddleLeft, true), new Color(0.22f, 0.12f, 0.05f, 0.8f), -2.5f);
            Ui.Stretch(t.rectTransform, 36f, 6f, 280f, 6f);
            Button b = Ui.Button(bar, "Hoàn tác", UiStyle.Light, new Vector2(240f, 84f), null, 36, name: "UndoButton");
            Ui.Place((RectTransform)b.transform, new Vector2(1f, 0.5f), new Vector2(-150f, 1f), new Vector2(240f, 84f));
            b.onClick.AddListener(() =>
            {
                v.Album.Restore(v.Undo);
                v.Undo = null;
                UnityEngine.Object.Destroy(bar.gameObject);
                restored();
            });
            return bar.gameObject;
        }

        // ------------------------------------------------------------------ xem 1 tấm

        /// <summary>Xem to 1 tấm: ngày giờ, tuổi bé, câu bé viết, ghi chú; nút Ghi chú, Xóa (hỏi lại ngay tại chỗ), mũi tên tấm trước / sau. X = về trang album.</summary>
        private static void AlbumPhotoCard(AlbumView v, int index)
        {
            List<AlbumPhoto> photos = v.Album.Photos(v.Pet);
            if (photos.Count == 0)
            {
                AlbumPages(v);
                return;
            }
            if (v.Undo != null)   // xem tiếp tấm khác: thôi hoàn tác
            {
                v.Undo = null;
                v.Album.Purge();
            }
            index = Mathf.Clamp(index, 0, photos.Count - 1);
            AlbumPhoto p = photos[index];
            v.Page = index / PerPage;
            RectTransform area = Bubble("AlbumPhoto");
            if (area == null) return;
            RectTransform card = BubbleCard(area, new Vector2(AlbumW, AlbumH));
            Head(card, AlbumText.Day(p.AtUtc) + " · " + AlbumText.Clock(p.AtUtc), () => AlbumPages(v), UiIcon.Camera);
            Text who = Ui.Fit(Ui.Label(card, (p.PetName != null ? p.PetName + " · " : "") + AlbumText.Age(p) + (p.Title != null ? "\n" + p.Title : ""), 33, UiTheme.Ink), 22);
            who.lineSpacing = 1.05f;
            Ui.Place(who.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -HeadH - 36f), new Vector2(AlbumW - 90f, 84f));

            bool words = !string.IsNullOrEmpty(p.PetWords), note = p.Note != null;
            const float Buttons = 150f;
            float noteH = note ? Mathf.Clamp(Lines(p.Note, 32, 760f) * 42f + 52f, 96f, 230f) : 0f, wordsH = words ? 88f : 0f;
            float top = AlbumTop - HeadH - 106f, bottom = -AlbumTop + Buttons + (note ? noteH + 22f : 0f) + (words ? wordsH + 6f : 0f) + 14f;

            // ảnh in viền trắng ôm theo tấm ảnh
            RectTransform frame = Ui.Node(card, "Frame");
            var mid = new Vector2(0f, (top + bottom) * 0.5f);
            Ui.Place(frame, new Vector2(0.5f, 0.5f), mid, new Vector2(100f, 100f));
            Ui.ShadowFor(frame, 14f, 0.28f, 8f);
            Image white = Ui.Rounded(frame, Prim.Hex("#FFFDF7"), 14f, "White");
            Ui.Stretch(white.rectTransform);
            var owned = card.gameObject.AddComponent<UiOwnedTextures>();
            Vector2 size = AlbumPicture(frame, v, v.Album.PathOf(p), new Vector2(p.File == null ? 520f : 740f, Mathf.Min(top - bottom - 32f, p.File == null ? 420f : 9999f)), Vector2.zero, false, owned);
            frame.sizeDelta = size + new Vector2(32f, 32f);
            for (int i = 0; i < 2; i++)
            {
                Image tape = Ui.Img(frame, null, new Color(0.98f, 0.84f, 0.53f, 0.8f), "Tape");
                Ui.Place(tape.rectTransform, new Vector2(i, 1f), new Vector2(i == 0 ? 14f : -14f, -14f), new Vector2(88f, 30f));
                tape.rectTransform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 42f : -42f);
            }

            float y = -AlbumTop + Buttons;
            if (note)
            {
                RectTransform slip = Ui.Node(card, "Note");
                Ui.Place(slip, new Vector2(0.5f, 0.5f), new Vector2(0f, y + noteH * 0.5f + 8f), new Vector2(840f, noteH));
                Ui.ShadowFor(slip, 14f, 0.2f, 5f);
                Image back = Ui.Rounded(slip, Prim.Hex("#FFF0B8"), 14f, "NoteBack");
                Ui.Stretch(back.rectTransform);
                Text t = Ui.Fit(Ui.Label(slip, p.Note, 32, UiTheme.Ink, TextAnchor.MiddleCenter), 20);
                t.supportRichText = false;   // chữ người chơi gõ
                t.lineSpacing = 1.05f;
                Ui.Stretch(t.rectTransform, 40f, 14f, 40f, 14f);
                y += noteH + 22f;
            }
            if (words)
            {
                Text t = Ui.Fit(Ui.Label(card, "“" + p.PetWords + "”", 31, UiTheme.InkAccent), 20);
                t.supportRichText = false;
                t.fontStyle = FontStyle.Italic;
                Box(t, new Vector2(0f, y + wordsH * 0.5f + 6f), new Vector2(840f, wordsH));
            }

            void Go(int to)
            {
                Sfx.Play(SoundId.PageTurn, 0.45f);
                AlbumPhotoCard(v, to);
            }

            Button prev = Ui.IconButton(card, UiIcon.Back, UiStyle.Light, 100f, "Prev");
            Ui.Place((RectTransform)prev.transform, new Vector2(0.5f, 0f), new Vector2(-404f, 80f), new Vector2(100f, 106f));
            Ui.Restyle(prev, UiStyle.Light, index > 0);
            prev.onClick.AddListener(() => Go(index - 1));
            Button next = Ui.IconButton(card, UiIcon.Next, UiStyle.Light, 100f, "Next");
            Ui.Place((RectTransform)next.transform, new Vector2(0.5f, 0f), new Vector2(404f, 80f), new Vector2(100f, 106f));
            Ui.Restyle(next, UiStyle.Light, index < photos.Count - 1);
            next.onClick.AddListener(() => Go(index + 1));

            // 2 việc ngang hàng cùng màu giấy; bấm Xóa thì chính chỗ này đổi thành câu hỏi, chạm nhầm 1 cái chưa mất ảnh
            RectTransform acts = Ui.Node(card, "Acts"), sure = Ui.Node(card, "Sure");
            Ui.Place(acts, new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(660f, 110f));
            Ui.Place(sure, new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(660f, 110f));
            Btn(acts, note ? "Sửa ghi chú" : "Ghi chú", UiStyle.Light, new Vector2(-165f, 0f), new Vector2(312f, 104f), 38).onClick.AddListener(() => AlbumNote(v, index, p));
            Btn(acts, "Xóa ảnh", UiStyle.Light, new Vector2(165f, 0f), new Vector2(312f, 104f), 38).onClick.AddListener(() =>
            {
                acts.gameObject.SetActive(false);
                sure.gameObject.SetActive(true);
            });
            Btn(sure, "Giữ lại", UiStyle.Light, new Vector2(165f, 0f), new Vector2(312f, 104f), 38).onClick.AddListener(() =>   // nằm đúng chỗ vừa chạm: lỡ chạm nhanh 2 cái thì ảnh vẫn còn
            {
                sure.gameObject.SetActive(false);
                acts.gameObject.SetActive(true);
            });
            Btn(sure, "Xóa thật", UiStyle.Rose, new Vector2(-165f, 0f), new Vector2(312f, 104f), 38).onClick.AddListener(() =>
            {
                if (!v.Album.Remove(p.Id)) return;
                v.Undo = p.Id;
                v.UndoEnds = Time.unscaledTime + UndoSeconds;
                AlbumPages(v);
            });
            sure.gameObject.SetActive(false);
        }

        /// <summary>Ô gõ ghi chú: nằm trên màn vì bàn phím che nửa dưới. Xong (hoặc nút Xong của bàn phím) = lưu, để trống = bỏ ghi chú.</summary>
        private static void AlbumNote(AlbumView v, int index, AlbumPhoto p)
        {
            RectTransform area = Bubble("AlbumNote", top: true);
            if (area == null) return;
            RectTransform card = BubbleCard(area, new Vector2(940f, 640f), top: true);
            Head(card, "Ghi chú cho tấm " + AlbumText.Day(p.AtUtc), () => AlbumPhotoCard(v, index), UiIcon.Tag);
            InputField input = Input(card, "Hôm ấy có gì vui?", new Vector2(0f, 32f), new Vector2(840f, 270f));
            input.characterLimit = AlbumService.NoteChars;
            input.lineType = InputField.LineType.MultiLineSubmit;   // chữ dài tự xuống dòng
            input.textComponent.fontSize = 38;
            input.textComponent.alignment = TextAnchor.UpperLeft;
            input.textComponent.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (input.placeholder is Text hint)
            {
                hint.fontSize = 38;
                hint.alignment = TextAnchor.UpperLeft;
            }
            input.text = p.Note ?? "";
            bool saved = false;
            void Keep()
            {
                if (saved) return;
                saved = true;
                v.Album.SetNote(p.Id, input.text);
                AlbumPhotoCard(v, index);
            }
            Btn(card, "Thôi", UiStyle.Light, new Vector2(-220f, -204f), new Vector2(380f, 116f), 44).onClick.AddListener(() => AlbumPhotoCard(v, index));
            Btn(card, "Lưu", UiStyle.Mint, new Vector2(220f, -204f), new Vector2(380f, 116f), 44, UiIcon.Check).onClick.AddListener(Keep);
            input.onEndEdit.AddListener(_ =>
            {
                if (input.touchScreenKeyboard != null && input.touchScreenKeyboard.status == TouchScreenKeyboard.Status.Done) Keep();
            });
            input.ActivateInputField();
        }

        // ------------------------------------------------------------------ hỏi cất ảnh (máy đời cũ)

        private static GameObject _keepAsk;

        /// <summary>
        /// Android 13 trở xuống chỉ biết "vừa có ảnh mới", không chắc là ảnh chụp màn hình: dải gỗ nhỏ trên màn hỏi có cất vào album không. Không chặn gì ngoài chính nó,
        /// không bấm thì vài giây sau tự đi (= không cất).
        /// </summary>
        public static void AskKeepShot(int count, Action<bool> answer, float seconds = 7f)
        {
            if (_keepAsk != null) UnityEngine.Object.Destroy(_keepAsk);
            RectTransform root = Ui.Node(Safe, "KeepShot");
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
            root.pivot = new Vector2(0.5f, 1f);
            root.sizeDelta = new Vector2(980f, 132f);
            Ui.ShadowFor(root, 30f, 0.34f, 8f);
            Ui.Board(root, 28f).raycastTarget = true;
            Ui.Disc(root, UiIcon.Camera, 78f, new Vector2(0f, 0.5f), new Vector2(68f, 1f), true);
            Text t = Ui.Shadowed(Ui.Fit(Ui.Label(root, count > 1 ? "Vừa chụp " + count + " tấm màn hình?" : "Vừa chụp màn hình?", 35, UiTheme.OnWood, TextAnchor.MiddleLeft, true), 22), new Color(0.22f, 0.12f, 0.05f, 0.8f), -2.5f);
            Ui.Stretch(t.rectTransform, 130f, 8f, 420f, 8f);
            GameObject go = root.gameObject;
            bool done = false;
            void Answer(bool keep)
            {
                if (done) return;
                done = true;
                UnityEngine.Object.Destroy(go);
                answer?.Invoke(keep);
            }
            Button yes = Ui.Button(root, "Cất vào album", UiStyle.Light, new Vector2(290f, 92f), null, 34, name: "Keep");
            Ui.Place((RectTransform)yes.transform, new Vector2(1f, 0.5f), new Vector2(-262f, 1f), new Vector2(290f, 92f));
            yes.onClick.AddListener(() => Answer(true));
            Button no = Ui.IconButton(root, UiIcon.Close, UiStyle.Light, 78f, "Skip");
            Ui.Place((RectTransform)no.transform, new Vector2(1f, 0.5f), new Vector2(-62f, 1f), new Vector2(78f, 82f));
            no.onClick.AddListener(() => Answer(false));
            float start = Time.unscaledTime;
            go.AddComponent<UiTicker>().Tick = () =>
            {
                float k = Time.unscaledTime - start, inK = Mathf.Clamp01(k / 0.22f);
                root.anchoredPosition = new Vector2(0f, -150f + 70f * (1f - inK) * (1f - inK));
                root.SetAsLastSibling();
                if (k >= seconds) Answer(false);
            };
            _keepAsk = go;
        }
    }
}
