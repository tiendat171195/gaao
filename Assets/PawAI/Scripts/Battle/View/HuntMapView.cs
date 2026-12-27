using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Bản đồ Săn quái (G96, màn DỌC): 10 map, mỗi map 1 tờ bản đồ giấy có đường mòn uốn qua 10 màn.
    ///  * Tờ bản đồ: mũi tên 2 bên + hàng số 1..10 để đổi map; màn đã qua hiện sao, màn đang tới lượt nhấp nháy, màn khóa mờ. Màn dạy chiêu có hình nét ở góc.
    ///  * Thẻ dưới: màn đang chọn (tên, mục tiêu, chiêu sẽ học, thưởng) + nút "Đi săn!".
    ///  * Map 4 trở đi khi bé chưa có hệ: tờ bản đồ phủ sương + "Chờ bé tiến hóa", không nói gì về hệ sắp tới.
    /// Chỉ đọc AdventureService + gọi lại; không có hộp thoại chặn màn.
    /// </summary>
    public sealed class HuntMapView : MonoBehaviour
    {
        private const float SheetH = 540f;
        private static readonly Color Back = new Color(0.137f, 0.079f, 0.045f, 0.86f);

        /// <summary>Chỗ của 10 màn trên tờ bản đồ (0..1, gốc dưới trái): đường mòn đi qua đi lại từ dưới lên, trùm ở trên cùng.</summary>
        private static readonly Vector2[] Spots =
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

            // mặt đất của map: màu lấy đúng màu bãi săn
            RectTransform land = Ui.Node(card, "Land");
            Ui.Stretch(land, 26f, 118f, 26f, 172f);
            Color ground = Prim.Hex(look.Ground ?? BaseGround[look.Arena]), leaf = Prim.Hex(look.Leaf ?? BaseLeaf[look.Arena]);
            Image soil = Ui.Rounded(land, Color.Lerp(ground, UiTheme.Paper, 0.38f), 34f, "Soil");
            Ui.Stretch(soil.rectTransform);
            Decorate(land, leaf, ground);
            bool sealed_ = _adv.NeedsElement(r.FirstStage);
            Trail(land, r);
            for (int i = 0; i < r.StageCount; i++) Node(land, r.FirstStage + i, Spots[i], look);
            if (sealed_) Mist(land);
            Tabs(card);
        }

        private static readonly string[] BaseGround = { "#9CC862", "#86AE72", "#93BDB6" }, BaseLeaf = { "#5E9A3C", "#4F8757", "#5C958D" };

        private void Arrow(RectTransform card, UiIcon icon, float anchor, float x, bool on, int step)
        {
            Button b = Ui.IconButton(card, icon, UiStyle.Light, 92f, step < 0 ? "Prev" : "Next");
            Ui.Place((RectTransform)b.transform, new Vector2(anchor, 1f), new Vector2(x, -84f), new Vector2(92f, 98f));
            Ui.Restyle(b, UiStyle.Light, on);
            if (on) b.onClick.AddListener(() => ShowMap(_map + step));
        }

        /// <summary>Vài lùm cây + mô đất vẽ bằng chấm tròn cho tờ bản đồ đỡ trống (vị trí cố định theo map).</summary>
        private void Decorate(RectTransform land, Color leaf, Color ground)
        {
            var rng = new PawAI.Core.SeededRandom((ulong)(_map * 97 + 5), 3UL);
            for (int i = 0; i < 16; i++)
            {
                float u = 0.09f + 0.82f * (float)rng.NextDouble(), v = 0.04f + 0.92f * (float)rng.NextDouble();
                bool near = false;
                foreach (Vector2 s in Spots) near |= Mathf.Abs(s.x - u) < 0.13f && Mathf.Abs(s.y - v) < 0.11f;
                if (near) continue;
                float size = 46f + 34f * (float)rng.NextDouble();
                for (int k = 0; k < 3; k++)
                {
                    Image d = Ui.Img(land, UiSprites.Dot(), Color.Lerp(k == 2 ? Color.Lerp(leaf, Color.white, 0.22f) : leaf, ground, 0.25f), "Bush");
                    d.raycastTarget = false;
                    float w = k == 2 ? size * 0.72f : size;
                    Ui.Place(d.rectTransform, new Vector2(u, v), new Vector2(k == 0 ? -size * 0.34f : k == 1 ? size * 0.34f : 0f, k == 2 ? size * 0.3f : 0f), new Vector2(w, w));
                }
            }
        }

        /// <summary>Đường mòn chấm chấm nối 10 màn; đoạn đã đi qua đậm màu.</summary>
        private void Trail(RectTransform land, AdventureRegion r)
        {
            for (int i = 0; i + 1 < r.StageCount; i++)
            {
                Vector2 a = Spots[Mathf.Max(0, i - 1)], b = Spots[i], c = Spots[i + 1], d = Spots[Mathf.Min(Spots.Length - 1, i + 2)];
                bool walked = _adv.StarsOf(r.FirstStage + i) > 0;
                for (int k = 1; k < 9; k++)
                {
                    float t = k / 9f, t2 = t * t, t3 = t2 * t;
                    Vector2 p = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3);
                    Image dot = Ui.Img(land, UiSprites.Dot(), walked ? new Color(0.55f, 0.32f, 0.14f, 0.9f) : new Color(0.55f, 0.37f, 0.2f, 0.32f), "Step");
                    dot.raycastTarget = false;
                    Ui.Place(dot.rectTransform, p, Vector2.zero, new Vector2(walked ? 17f : 14f, walked ? 17f : 14f));
                }
            }
        }

        private void Node(RectTransform land, int stage, Vector2 at, HuntMap look)
        {
            AdventureStage s = _adv.Stages[stage];
            bool open = _adv.IsUnlocked(stage), picked = stage == _stage, next = open && _adv.StarsOf(stage) == 0;
            float size = s.Boss ? 156f : 122f;
            RectTransform n = Ui.Node(land, "Stage" + s.Code);
            Ui.Place(n, at, Vector2.zero, new Vector2(size, size));
            if (picked)
            {
                Image halo = Ui.Img(n, UiSprites.Dot(), UiTheme.OnWood, "Pick");
                Ui.Stretch(halo.rectTransform, -13f, -13f, -13f, -13f);
                halo.raycastTarget = false;
            }
            Image rim = Ui.Img(n, UiSprites.Dot(), open ? UiTheme.WoodDark : new Color(0.5f, 0.42f, 0.33f, 0.75f), "Rim");
            Ui.Stretch(rim.rectTransform);
            rim.raycastTarget = true;
            Image face = Ui.Img(n, UiSprites.Dot(), open ? UiTheme.Honey : UiTheme.PaperOff, "Face");
            Ui.Stretch(face.rectTransform, 8f, 8f, 8f, 8f);
            face.raycastTarget = false;
            if (s.Boss)
            {
                Image icon = Ui.Icon(n, UiIcon.Crown, open ? UiTheme.InkAccent : UiTheme.InkOff, 66f);
                Ui.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(66f, 66f));
            }
            Text num = Ui.Fit(Ui.Label(n, s.Number.ToString(), s.Boss ? 40 : 52, open ? UiTheme.InkDark : UiTheme.InkOff, TextAnchor.MiddleCenter, true), 24);
            Ui.Place(num.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, s.Boss ? -36f : 2f), new Vector2(90f, 62f));
            if (_adv.StarsOf(stage) > 0)
            {
                Text st = BattleUi.Outlined(n, Stars(_adv.StarsOf(stage)), 34, UiTheme.Gold, TextAnchor.MiddleCenter, 2.5f);
                Ui.Place(st.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -14f), new Vector2(170f, 44f));
            }
            SkillInfo teach = s.Lesson;
            if (teach != null && !_adv.NeedsElement(stage))   // màn dạy chiêu: hình nét ở góc
            {
                Image b = Ui.Img(n, ShapeLook.Badge(teach.Shape), open ? Color.white : new Color(1f, 1f, 1f, 0.55f), "Teach");
                Ui.Place(b.rectTransform, new Vector2(1f, 1f), new Vector2(-4f, -4f), new Vector2(66f, 66f));
                b.raycastTarget = false;
            }
            if (next)
            {
                var bob = n.gameObject.AddComponent<UiBob>();
                bob.Move = Vector2.zero;
                bob.Scale = 0.05f;
                bob.Speed = 4f;
            }
            if (_adv.NeedsElement(stage)) return;   // dưới sương: không bấm được
            var btn = n.gameObject.AddComponent<Button>();
            btn.targetGraphic = rim;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                Sfx.Play(SoundId.UiTap, 0.3f);
                ShowMap(_map, stage);
            });
        }

        /// <summary>Bé chưa có hệ: sương phủ tờ bản đồ, chỉ nói phải chờ gì.</summary>
        private static void Mist(RectTransform land)
        {
            Image fog = Ui.Rounded(land, new Color(0.96f, 0.94f, 0.9f, 0.82f), 34f, "Mist");
            Ui.Stretch(fog.rectTransform);
            fog.raycastTarget = true;
            Image icon = Ui.Icon(fog.rectTransform, UiIcon.Lock, UiTheme.InkSoft, 110f);
            Ui.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(110f, 110f));
            Text t = Ui.Fit(Ui.Label(fog.rectTransform, "Chờ bé tiến hóa", 50, UiTheme.Ink, TextAnchor.MiddleCenter, true), 26);
            Ui.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(860f, 70f));
            Text d = Ui.Fit(Ui.Label(fog.rectTransform, "Khi bé lớn và có hệ của mình, sương sẽ tan.\nTừ đây bé học những chiêu mang hệ.", 31, UiTheme.InkSoft, TextAnchor.MiddleCenter), 20);
            Ui.Place(d.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -80f), new Vector2(860f, 110f));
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
            Line(card, hidden ? "Map " + (s.Region + 1) + " đang ngủ trong sương" : s.Code + " · " + s.Creature, 44, UiTheme.Ink, -58f, 58f, true);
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
}
