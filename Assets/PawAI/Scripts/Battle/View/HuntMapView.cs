using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Bản đồ Săn quái (G96, màn DỌC): 10 map, mỗi map 1 bức tranh sa bàn (Resources/UI/Maps, Tools/Icons/hunt_maps.py dựng) có đường mòn uốn qua 10 màn.
    ///  * Tờ bản đồ: mũi tên 2 bên + hàng số 1..10 để đổi map; màn đã qua hiện sao, màn đang tới lượt nhấp nháy, màn khóa mờ. Màn dạy chiêu có hình nét ở góc.
    ///  * Thẻ dưới: màn đang chọn (tên, mục tiêu, chiêu sẽ học, thưởng) + nút "Đi săn!".
    ///  * Map 4 trở đi khi bé chưa có hệ: tranh bị mây phủ + "Chờ bé tiến hóa", không nói gì về hệ sắp tới.
    /// Chỉ đọc AdventureService + gọi lại; không có hộp thoại chặn màn.
    /// </summary>
    public sealed class HuntMapView : MonoBehaviour
    {
        private const float SheetH = 540f;
        private static readonly Color Back = new Color(0.137f, 0.079f, 0.045f, 0.86f);

        /// <summary>Cỡ khung tranh trên máy 1080 × 2340; tranh dựng đúng tỉ lệ này.</summary>
        internal const float PicW = 956f, PicH = 1232f;

        /// <summary>
        /// Chỗ của 10 màn trên tranh (0..1, gốc dưới trái): đường mòn đi qua đi lại từ dưới lên, trùm ở trên cùng.
        /// ĐỔI Ở ĐÂY PHẢI ĐỔI SPOTS trong Tools/Icons/hunt_maps.py rồi dựng lại tranh (đường mòn vẽ liền trong tranh).
        /// </summary>
        internal static readonly Vector2[] Spots =
        {
            new Vector2(0.15f, 0.10f), new Vector2(0.48f, 0.13f), new Vector2(0.83f, 0.10f),
            new Vector2(0.85f, 0.36f), new Vector2(0.52f, 0.375f), new Vector2(0.17f, 0.35f),
            new Vector2(0.14f, 0.60f), new Vector2(0.47f, 0.635f), new Vector2(0.80f, 0.60f),
            new Vector2(0.55f, 0.86f),
        };

        private AdventureService _adv;
        private Action<int> _onHunt;
        private Action _onBook, _onClose;
        private RectTransform _safe, _mapPage, _sheetPage;
        private float _energy;
        private int _map, _stage;

        public static HuntMapView Open(AdventureService adv, float energy, int stage, Action<int> onHunt, Action onBook, Action onClose)
        {
            var go = new GameObject("PawAI_HuntMap");
            var v = go.AddComponent<HuntMapView>();
            v._adv = adv ?? throw new ArgumentNullException(nameof(adv));
            v._energy = energy;
            v._onHunt = onHunt;
            v._onBook = onBook;
            v._onClose = onClose;
            v._safe = Ui.Canvas("HuntMapCanvas", 47, out Canvas canvas, go.transform);   // trên HUD vườn, dưới thẻ báo
            Image dim = Ui.Img(canvas.transform, null, Back, "Back");
            Ui.Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            dim.transform.SetAsFirstSibling();
            v.Head();
            int next = adv.NextStage;
            int at = stage >= 0 ? stage : next >= 0 ? next : adv.Stages.Count - 1;
            v.ShowMap(adv.Stages[at].Region, at);
            return v;
        }

        public void Close()
        {
            if (this != null && gameObject != null) Destroy(gameObject);
        }

        // ------------------------------------------------------------------ thanh trên

        private void Head()
        {
            RectTransform sign = Ui.Node(_safe, "Sign");
            Ui.Place(sign, new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(620f, 112f));
            Ui.ShadowFor(sign, 40f, 0.3f, 6f);
            Ui.Board(sign, 34f, "Back");
            Text t = Ui.Fit(BattleUi.Outlined(sign, "SĂN QUÁI", 54, UiTheme.OnWood), 30);
            Ui.Stretch(t.rectTransform, 34f, 8f, 34f, 8f);
            Button book = Ui.IconButton(_safe, UiIcon.Book, UiStyle.Light, 96f, "Book");
            Ui.Place((RectTransform)book.transform, new Vector2(0f, 1f), new Vector2(84f, -92f), new Vector2(96f, 102f));
            book.onClick.AddListener(() => _onBook?.Invoke());
            Button x = Ui.IconButton(_safe, UiIcon.Close, UiStyle.Light, 96f, "Close");
            Ui.Place((RectTransform)x.transform, new Vector2(1f, 1f), new Vector2(-84f, -92f), new Vector2(96f, 102f));
            x.onClick.AddListener(() => _onClose?.Invoke());
            RectTransform stars = Ui.Chip(_safe, UiIcon.Star, _adv.TotalStars + "/" + _adv.MaxStars, new Vector2(270f, 68f), out _);
            Ui.Place(stars, new Vector2(0.5f, 1f), new Vector2(-150f, -196f), new Vector2(270f, 68f));
            RectTransform en = Ui.Chip(_safe, UiIcon.Bolt, "Sức " + Mathf.RoundToInt(_energy), new Vector2(270f, 68f), out _);
            Ui.Place(en, new Vector2(0.5f, 1f), new Vector2(150f, -196f), new Vector2(270f, 68f));
        }

        // ------------------------------------------------------------------ tờ bản đồ

        /// <summary>Mở map `map`, chọn sẵn màn `stage` (-1: màn đang tới lượt của map, hoặc màn cuối đã qua).</summary>
        public void ShowMap(int map, int stage = -1)
        {
            _map = Mathf.Clamp(map, 0, _adv.Regions.Count - 1);
            AdventureRegion r = _adv.Regions[_map];
            if (stage < 0 || _adv.Stages[stage].Region != _map)
            {
                stage = r.FirstStage;
                for (int i = 0; i < r.StageCount; i++)
                    if (_adv.IsUnlocked(r.FirstStage + i)) stage = r.FirstStage + i;
            }
            _stage = stage;
            BuildMap();
            BuildSheet();
        }

        private void BuildMap()
        {
            if (_mapPage != null) Destroy(_mapPage.gameObject);
            DropPictures("map" + (_map + 1));
            AdventureRegion r = _adv.Regions[_map];
            HuntMap look = HuntMaps.Get(_map);
            RectTransform card = _mapPage = Ui.Node(_safe, "Map");
            Ui.Stretch(card, 36f, SheetH + 34f, 36f, 246f);
            Ui.Sheet(card, 44f);

            Text name = Ui.Fit(Ui.Label(card, "Map " + (_map + 1) + " · " + r.Name, 46, UiTheme.Ink, TextAnchor.MiddleCenter, true), 24);
            Ui.Place(name.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -62f), new Vector2(700f, 62f));
            Text blurb = Ui.Fit(Ui.Label(card, r.Blurb, 27, UiTheme.InkSoft, TextAnchor.MiddleCenter), 18);
            Ui.Place(blurb.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -124f), new Vector2(740f, 70f));
            Arrow(card, UiIcon.Back, 0f, 74f, _map > 0, -1);
            Arrow(card, UiIcon.Next, 1f, -74f, _map < _adv.Regions.Count - 1, 1);

            // tranh của map: sa bàn dựng sẵn, đường mòn trong tranh chạy đúng qua Spots
            RectTransform land = Ui.Node(card, "Land");
            Ui.Stretch(land, 26f, 118f, 26f, 172f);
            land.gameObject.AddComponent<RectMask2D>();
            Sprite art = Picture("map" + (_map + 1));
            Color soil = Color.Lerp(Prim.Hex(look.Ground ?? BaseGround[look.Arena]), UiTheme.Paper, 0.38f);
            Image back = Ui.Img(land, art, art != null ? new Color(0.46f, 0.38f, 0.34f) : soil, "Around");   // máy ngắn: tranh thu nhỏ, 2 bên là chính tranh đó phóng to và tối đi
            Ui.Stretch(back.rectTransform);
            back.raycastTarget = false;
            RectTransform view = Ui.Node(land, "Picture");
            Image edge = Ui.Img(view, null, UiTheme.Paper, "Edge");   // viền giấy, chỉ thấy khi tranh phải thu nhỏ
            Ui.Stretch(edge.rectTransform, -7f, -7f, -7f, -7f);
            edge.raycastTarget = false;
            Image pic = Ui.Img(view, art, art != null ? Color.white : soil, "Art");
            Ui.Stretch(pic.rectTransform);
            pic.raycastTarget = false;
            var fit = land.gameObject.AddComponent<HuntMapFit>();
            Trail(view, r);
            for (int i = 0; i < r.StageCount; i++) fit.Keep.Add(Node(view, r.FirstStage + i, Spots[i]));
            if (_adv.NeedsElement(r.FirstStage)) Mist(land);
            fit.Set(view, back.rectTransform);

            Image mat = Ui.Rounded(card, UiTheme.Paper, 34f, "Mat");
            mat.sprite = UiSprites.Mat();
            Ui.Stretch(mat.rectTransform, 25f, 117f, 25f, 171f);
            mat.raycastTarget = false;
            Image rim = Ui.Rounded(card, Color.white, 34f, "Rim");
            rim.sprite = UiSprites.Frame();
            Ui.Stretch(rim.rectTransform, 23f, 115f, 23f, 169f);
            rim.raycastTarget = false;
            Tabs(card);
        }

        private static readonly string[] BaseGround = { "#9CC862", "#86AE72", "#93BDB6" };

        /// <summary>Tranh đang dùng (1 map + lớp mây): đổi map thì bỏ tranh cũ, không giữ cả 10 trong bộ nhớ.</summary>
        private readonly Dictionary<string, Sprite> _pictures = new Dictionary<string, Sprite>();

        private Sprite Picture(string name)
        {
            if (_pictures.TryGetValue(name, out Sprite s) && s != null) return s;
            Texture2D t = Resources.Load<Texture2D>("UI/Maps/" + name);
            return _pictures[name] = t == null ? null : Sprite.Create(t, new Rect(0f, 0f, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.zero);
        }

        private void DropPictures(string keep)
        {
            foreach (string k in new List<string>(_pictures.Keys))
            {
                if (k == keep || k == "mist" && keep != null) continue;
                Sprite s = _pictures[k];
                _pictures.Remove(k);
                if (s == null) continue;
                Texture2D t = s.texture;
                Destroy(s);
                Resources.UnloadAsset(t);
            }
        }

        private void OnDestroy() => DropPictures(null);

        private void Arrow(RectTransform card, UiIcon icon, float anchor, float x, bool on, int step)
        {
            Button b = Ui.IconButton(card, icon, UiStyle.Light, 92f, step < 0 ? "Prev" : "Next");
            Ui.Place((RectTransform)b.transform, new Vector2(anchor, 1f), new Vector2(x, -84f), new Vector2(92f, 98f));
            Ui.Restyle(b, UiStyle.Light, on);
            if (on) b.onClick.AddListener(() => ShowMap(_map + step));
        }

        /// <summary>Dấu trên đường mòn: đoạn đã đi qua in dấu chân mèo, đoạn chưa tới là chấm sáng nhỏ.</summary>
        private void Trail(RectTransform land, AdventureRegion r)
        {
            for (int i = 0; i + 1 < r.StageCount; i++)
            {
                Vector2 a = Spots[Mathf.Max(0, i - 1)], b = Spots[i], c = Spots[i + 1], d = Spots[Mathf.Min(Spots.Length - 1, i + 2)];
                bool walked = _adv.StarsOf(r.FirstStage + i) > 0;
                const int Steps = 7;
                for (int k = 2; k < Steps - 1; k++)
                {
                    float t = k / (float)Steps, t2 = t * t, t3 = t2 * t;
                    Vector2 p = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3);
                    Vector2 to = 0.5f * ((c - a) + 2f * (2f * a - 5f * b + 4f * c - d) * t + 3f * (3f * b - a - 3f * c + d) * t2);
                    to = new Vector2(to.x * PicW, to.y * PicH).normalized;
                    if (!walked)
                    {
                        Dot(land, p, 20f, new Color(0.2f, 0.11f, 0.05f, 0.42f));
                        Dot(land, p, 13f, new Color(1f, 0.96f, 0.86f, 0.95f));
                        continue;
                    }
                    Vector2 side = new Vector2(-to.y, to.x) * (k % 2 == 0 ? 11f : -11f);   // chân trái, chân phải
                    Image paw = Ui.Icon(land, UiIcon.Paw, new Color(0.3f, 0.16f, 0.07f, 0.92f), 40f, "Step");
                    paw.raycastTarget = false;
                    Ui.Place(paw.rectTransform, p, side, new Vector2(40f, 40f));
                    paw.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg - 90f);
                }
            }
        }

        private static Image Dot(RectTransform land, Vector2 at, float size, Color color)
        {
            Image d = Ui.Img(land, UiSprites.Dot(), color, "Step");
            d.raycastTarget = false;
            Ui.Place(d.rectTransform, at, Vector2.zero, new Vector2(size, size));
            return d;
        }

        /// <summary>1 màn: khoanh gỗ có số. Đã mở = mặt vàng, chưa mở = mặt xám giấy; màn tới lượt có quầng sáng và nhịp nhẹ. Trả khung ngoài (HuntMapFit co giãn).</summary>
        private RectTransform Node(RectTransform land, int stage, Vector2 at)
        {
            AdventureStage s = _adv.Stages[stage];
            bool open = _adv.IsUnlocked(stage), picked = stage == _stage, next = open && _adv.StarsOf(stage) == 0;
            float size = s.Boss ? 168f : 130f;
            RectTransform spot = Ui.Node(land, "Stage" + s.Code), n = Ui.Node(spot, "Medal");
            Ui.Place(spot, at, Vector2.zero, new Vector2(size, size));
            Ui.Stretch(n);
            if (next)
            {
                Image glow = Ui.Img(n, UiSprites.SoftGlow(), new Color(1f, 0.93f, 0.55f, 0.95f), "Glow");
                Ui.Stretch(glow.rectTransform, -74f, -74f, -74f, -74f);
                glow.raycastTarget = false;
            }
            Image drop = Ui.Img(n, UiSprites.SoftGlow(), new Color(0.12f, 0.06f, 0.03f, 0.95f), "Drop");
            Ui.Stretch(drop.rectTransform, -26f, -44f, -26f, -14f);
            drop.raycastTarget = false;
            if (picked)
            {
                Image edge = Ui.Img(n, UiSprites.Dot(), UiTheme.WoodDark, "PickEdge"), halo = Ui.Img(n, UiSprites.Dot(), UiTheme.OnWood, "Pick");
                Ui.Stretch(edge.rectTransform, -15f, -15f, -15f, -15f);
                Ui.Stretch(halo.rectTransform, -11f, -11f, -11f, -11f);
                edge.raycastTarget = halo.raycastTarget = false;
            }
            Image face = Ui.Img(n, UiSprites.Dot(), open ? UiTheme.Honey : new Color(0.86f, 0.81f, 0.73f), "Face");
            Ui.Stretch(face.rectTransform, 4f, 4f, 4f, 4f);
            face.raycastTarget = true;
            if (open)
            {
                Image shine = Ui.Img(n, UiSprites.SoftGlow(), new Color(1f, 1f, 0.9f, 0.85f), "Shine");
                Ui.Stretch(shine.rectTransform, size * 0.08f, size * 0.2f, size * 0.08f, -size * 0.04f);
                shine.raycastTarget = false;
            }
            Image rim = Ui.Img(n, UiSprites.Hoop(), open ? Color.white : new Color(0.8f, 0.77f, 0.76f), "Rim");
            Ui.Stretch(rim.rectTransform);
            rim.raycastTarget = false;
            if (s.Boss)
            {
                Image crown = Ui.Art(n, UiIcon.Crown, open ? UiTheme.InkAccent : UiTheme.InkOff, 84f, open ? 1f : 0.8f);
                Ui.Place(crown.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 4f), new Vector2(104f, 104f));
                crown.raycastTarget = false;
            }
            Text num = Ui.Fit(Ui.Label(n, s.Number.ToString(), s.Boss ? 62 : 56, open ? UiTheme.InkDark : UiTheme.InkSoft, TextAnchor.MiddleCenter, true), 24);
            Ui.Place(num.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, s.Boss ? -4f : 2f), new Vector2(100f, 76f));
            int stars = _adv.StarsOf(stage);
            if (stars > 0)
            {
                Image plaque = Ui.Rounded(n, UiTheme.WoodDark, 21f, "Stars");
                Ui.Place(plaque.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(116f, 42f));
                plaque.raycastTarget = false;
                for (int i = 0; i < 3; i++)
                {
                    Image st = Ui.Icon(plaque.rectTransform, UiIcon.Star, i < stars ? UiTheme.Gold : new Color(1f, 0.9f, 0.72f, 0.26f), 33f, "Star");
                    Ui.Place(st.rectTransform, new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 34f, 0f), new Vector2(33f, 33f));
                    st.raycastTarget = false;
                }
            }
            SkillInfo teach = s.Lesson;
            if (teach != null && !_adv.NeedsElement(stage))   // màn dạy chiêu: hình nét ở góc
            {
                Image b = Ui.Img(n, ShapeLook.Badge(teach.Shape), open ? Color.white : new Color(0.86f, 0.84f, 0.82f), "Teach");
                Ui.Place(b.rectTransform, new Vector2(1f, 1f), new Vector2(s.Boss ? 0f : -2f, s.Boss ? -26f : -2f), new Vector2(72f, 72f));
                b.raycastTarget = false;
            }
            if (next)
            {
                var bob = n.gameObject.AddComponent<UiBob>();
                bob.Move = Vector2.zero;
                bob.Scale = 0.05f;
                bob.Speed = 4f;
            }
            if (_adv.NeedsElement(stage)) return spot;   // dưới mây: không bấm được
            var btn = spot.gameObject.AddComponent<Button>();
            btn.targetGraphic = face;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                Sfx.Play(SoundId.UiTap, 0.3f);
                ShowMap(_map, stage);
            });
            return spot;
        }

        /// <summary>Bé chưa có hệ: mây phủ tranh, tấm giấy ở giữa chỉ nói phải chờ gì.</summary>
        private void Mist(RectTransform land)
        {
            Sprite cloud = Picture("mist");
            Image fog = Ui.Img(land, cloud, cloud != null ? Color.white : new Color(0.96f, 0.94f, 0.9f, 0.82f), "Mist");
            Ui.Stretch(fog.rectTransform, -8f, -8f, -8f, -8f);
            fog.raycastTarget = true;
            RectTransform note = Ui.Node(land, "Note");
            Ui.Place(note, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(760f, 330f));
            Ui.Sheet(note, 40f);
            Image icon = Ui.Art(note, UiIcon.Lock, UiTheme.InkSoft, 92f);
            Ui.Place(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(104f, 104f));
            Text t = Ui.Fit(Ui.Label(note, "Chờ bé tiến hóa", 50, UiTheme.Ink, TextAnchor.MiddleCenter, true), 26);
            Ui.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(680f, 66f));
            Text d = Ui.Fit(Ui.Label(note, "Khi bé lớn và có hệ của mình, mây sẽ tan.\nTừ đây bé học những chiêu mang hệ.", 31, UiTheme.InkSoft, TextAnchor.MiddleCenter), 20);
            Ui.Place(d.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -246f), new Vector2(690f, 100f));
        }

        /// <summary>Hàng 10 số để nhảy thẳng tới map bất kỳ.</summary>
        private void Tabs(RectTransform card)
        {
            int n = _adv.Regions.Count;
            for (int i = 0; i < n; i++)
            {
                bool open = _adv.IsRegionUnlocked(i), on = i == _map;
                RectTransform c = Ui.Node(card, "Tab" + (i + 1));
                Ui.Place(c, new Vector2((i + 0.5f) / n * 0.95f + 0.025f, 0f), new Vector2(0f, 64f), new Vector2(82f, 78f));
                Image back = Ui.Rounded(c, on ? UiTheme.Accent : open ? UiTheme.PaperDeep : UiTheme.PaperOff, 24f, "Back");
                Ui.Stretch(back.rectTransform);
                back.raycastTarget = true;
                Ui.Edge(c, 24f, on ? UiTheme.AccentDeep : UiTheme.Line);
                Text t = Ui.Label(c, (i + 1).ToString(), 34, on ? UiTheme.InkDark : open ? UiTheme.Ink : UiTheme.InkOff, TextAnchor.MiddleCenter, true);
                Ui.Stretch(t.rectTransform);
                var b = c.gameObject.AddComponent<Button>();
                b.targetGraphic = back;
                b.transition = Selectable.Transition.None;
                int map = i;
                b.onClick.AddListener(() =>
                {
                    Sfx.Play(SoundId.UiTap, 0.3f);
                    ShowMap(map);
                });
            }
        }

        // ------------------------------------------------------------------ thẻ màn đang chọn

        private void BuildSheet()
        {
            if (_sheetPage != null) Destroy(_sheetPage.gameObject);
            RectTransform card = _sheetPage = Ui.Node(_safe, "Sheet");
            card.anchorMin = new Vector2(0f, 0f);
            card.anchorMax = new Vector2(1f, 0f);
            card.offsetMin = new Vector2(36f, 18f);
            card.offsetMax = new Vector2(-36f, 18f + SheetH);
            Ui.Sheet(card, 44f);
            AdventureStage s = _adv.Stages[_stage];
            bool hidden = _adv.NeedsElement(_stage);
            Line(card, hidden ? "Map " + (s.Region + 1) + " đang ngủ trong mây" : s.Code + " · " + s.Creature, 44, UiTheme.Ink, -58f, 58f, true);
            if (!hidden)
            {
                HuntPlan plan = _adv.PlanFor(_stage);
                Line(card, plan.GoalText + " · " + plan.TotalMonsters + " con", 31, UiTheme.InkSoft, -112f, 42f, false);
                SkillInfo teach = s.Lesson;
                bool learned = teach != null && SkillBook.Has(_adv.Learned, teach.Id);
                RectTransform row = Ui.Node(card, "Row");
                Ui.Place(row, new Vector2(0.5f, 1f), new Vector2(0f, -212f), new Vector2(900f, 136f));
                Image rb = Ui.Rounded(row, UiTheme.PaperDeep, 30f, "Back");
                Ui.Stretch(rb.rectTransform);
                if (teach != null)
                {
                    Image b = Ui.Img(row, ShapeLook.Badge(teach.Shape), Color.white, "Shape");
                    Ui.Place(b.rectTransform, new Vector2(0f, 0.5f), new Vector2(82f, 0f), new Vector2(116f, 116f));
                    Say(row, (learned ? "Đã học: " : "Thắng thì học: ") + SkillBook.NameOf(teach.Id, _adv.HuntKit), 34, UiTheme.Ink, 24f, true, 156f);
                    Say(row, teach.Deed, 26, UiTheme.InkSoft, -26f, false, 156f);
                }
                else
                {
                    List<Shape> seals = plan.SealShapes;
                    int n = Mathf.Min(7, seals.Count);
                    for (int i = 0; i < n; i++)
                    {
                        Image b = Ui.Img(row, ShapeLook.Badge(seals[seals.Count - n + i]), Color.white, "Seal");   // hình mới nhất cũng là hình khó nhất
                        Ui.Place(b.rectTransform, new Vector2(1f, 0.5f), new Vector2(-62f - (n - 1 - i) * 92f, 0f), new Vector2(86f, 86f));
                    }
                    Say(row, n > 0 ? "Ấn gặp ở đây" : "Không có ấn", 30, UiTheme.Ink, 0f, true, 28f, 230f);
                }
                int stars = _adv.StarsOf(_stage);
                AdventureConfig c = _adv.Config;
                string pay = stars == 0 ? "Thưởng +" + s.Coins + " Coin" : stars < 3 ? "Mỗi sao mới +" + Mathf.Max(1, Mathf.RoundToInt(s.Coins * c.NewStarCoinFactor)) + " Coin"
                           : "Đủ 3 sao rồi, đánh lại cho vui";
                Line(card, stars > 0 ? Stars(stars) + "  " + pay : pay, 30, UiTheme.InkAccent, -314f, 42f, true);
            }
            else Line(card, "Bé cần tiến hóa và có hệ thì mới đi tiếp được. Trong lúc chờ, quay lại 3 map đầu gom đủ sao nhé.", 31, UiTheme.InkSoft, -190f, 130f, false);
            bool ok = _adv.CanStart(_stage, out string why);
            if (!ok && !hidden) Line(card, char.ToUpper(why[0]) + why.Substring(1), 27, Prim.Hex("#B3402E"), -354f, 38f, true);
            Button go = Ui.Button(card, ok ? "Đi săn!" : "Chưa đi được", UiStyle.Gold, new Vector2(700f, 136f), UiIcon.Sword, 52, -1f, "Go");
            Ui.Place((RectTransform)go.transform, new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(700f, 136f));
            Ui.Restyle(go, UiStyle.Gold, ok);
            if (ok) go.onClick.AddListener(() => _onHunt?.Invoke(_stage));
        }

        private static void Line(RectTransform card, string text, int size, Color color, float y, float h, bool title)
        {
            Text t = Ui.Fit(Ui.Label(card, text, size, color, TextAnchor.MiddleCenter, title), 18);
            Ui.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(900f, h));
        }

        private static void Say(RectTransform row, string text, int size, Color color, float y, bool title, float left, float width = 0f)
        {
            Text t = Ui.Fit(Ui.Label(row, text, size, color, TextAnchor.MiddleLeft, title), 16);
            float w = width > 0f ? width : 900f - left - 24f;
            Ui.Place(t.rectTransform, new Vector2(0f, 0.5f), new Vector2(left + w * 0.5f, y), new Vector2(w, title ? 48f : 62f));
        }

        private static string Stars(int n) => new string('★', Mathf.Clamp(n, 0, 3)) + new string('☆', 3 - Mathf.Clamp(n, 0, 3));
    }

    /// <summary>
    /// Đặt tranh vào khung: tranh được ép / kéo tối đa 14% cho kín khung; máy ngắn hơn nữa thì thu cả tranh lại giữa khung (cây cối, đường mòn không bẹp).
    /// Nút màn đi theo tranh, tranh hẹp thì nút nhỏ lại theo.
    /// </summary>
    public sealed class HuntMapFit : MonoBehaviour
    {
        public const float Squash = 0.86f, Stretch = 1.16f;

        public readonly List<RectTransform> Keep = new List<RectTransform>();
        private RectTransform _view, _around;
        private Vector2 _size;

        public void Set(RectTransform view, RectTransform around)
        {
            _view = view;
            _around = around;
            _size = Vector2.zero;
            Refresh();
        }

        /// <summary>Cỡ tranh trong khung w × h.</summary>
        public static Vector2 Size(float w, float h)
        {
            float tall = HuntMapView.PicH / HuntMapView.PicW;
            return new Vector2(Mathf.Min(w, h / (tall * Squash)), Mathf.Min(h, w * tall * Stretch));
        }

        private void LateUpdate() => Refresh();

        private void Refresh()
        {
            if (_view == null) return;
            Vector2 room = ((RectTransform)transform).rect.size;
            if (room.x < 1f || room.y < 1f || (room - _size).sqrMagnitude < 0.25f) return;
            _size = room;
            Vector2 s = Size(room.x, room.y);
            Ui.Place(_view, new Vector2(0.5f, 0.5f), Vector2.zero, s);
            float grow = Mathf.Max(1f, room.x / s.x, room.y / s.y);
            Ui.Place(_around, new Vector2(0.5f, 0.5f), Vector2.zero, s * (grow > 1f ? grow * 1.05f : 1f));
            float k = Mathf.Clamp(s.x / HuntMapView.PicW, 0.72f, 1.5f);
            foreach (RectTransform n in Keep)
                if (n != null) n.localScale = new Vector3(k, k, 1f);
        }
    }
}
