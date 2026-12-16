using System;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Bản đồ Tháp Bóng Đêm (GDD G53, màn DỌC): cuộn dọc từ tầng 1 (dưới) lên tầng 100 (trên), mỗi 10 tầng 1 dải chủ đề (tên, luật bãi,
    /// sao của khối, rương). Tầng là các nút tròn xếp zigzag: đã qua = màu chủ đề + sao, tầng kế = vàng nhún nhảy, chưa mở = khóa.
    /// Chạm 1 tầng → thẻ dưới đáy (đối thủ, hệ, luật bãi, lực chiến gợi ý so với bé, thử thách, thưởng) + nút Đánh.
    /// Tầng trùm: bấm Đánh thì có màn giới thiệu trùm ~1,8 giây rồi mới vào trận.
    /// </summary>
    public sealed class TowerMap : MonoBehaviour
    {
        private static readonly Color Back = new Color(0.05f, 0.03f, 0.1f, 0.96f);
        private static readonly Color Soft = Prim.Hex("#E8DDFF");
        private const float RowH = 128f, BannerH = 190f, LockedH = 170f;

        private Canvas _canvas;
        private RectTransform _safe, _page, _content, _card;
        private TowerService _tower;
        private float _myPower;
        private BattleElement _mine;
        private bool _allSpecies;
        private Action<int> _onFight;
        private Action _onClose;
        private int _selected;
        private RectTransform _selRing;

        // giới thiệu trùm
        private RectTransform _intro;
        private float _introT = -1f;
        private Action _introDone;

        /// <summary>Mở bản đồ. onFight(tầng) = bấm Đánh (đã qua màn giới thiệu trùm nếu là tầng trùm), onClose = đóng (X).</summary>
        public static TowerMap Open(TowerService tower, float myPower, BattleElement mine, bool allSpecies, int focus, Action<int> onFight, Action onClose)
        {
            var go = new GameObject("PawAI_TowerMap");
            var map = go.AddComponent<TowerMap>();
            map._tower = tower ?? throw new ArgumentNullException(nameof(tower));
            map._myPower = myPower;
            map._mine = mine;
            map._allSpecies = allSpecies;
            map._onFight = onFight;
            map._onClose = onClose;
            map._safe = Ui.Canvas("TowerCanvas", 47, out map._canvas, go.transform);
            Image dim = Ui.Img(map._canvas.transform, null, Back, "Back");
            Ui.Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            dim.transform.SetAsFirstSibling();
            Image glow = Ui.Img(map._canvas.transform, UiSprites.SoftGlow(), new Color(0.6f, 0.25f, 1f, 0.2f), "Glow");
            Ui.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 500f), new Vector2(1600f, 1600f));
            glow.raycastTarget = false;
            glow.transform.SetSiblingIndex(1);
            map.Build(focus >= 1 ? focus : tower.NextFloor);
            return map;
        }

        public void Close()
        {
            _introDone = null;
            if (this != null && gameObject != null) Destroy(gameObject);
        }

        private void Build(int focus)
        {
            _page = Ui.Node(_safe, "Page");
            Ui.Stretch(_page);
            Text title = Ui.Fit(BattleUi.Outlined(_page, "THÁP BÓNG ĐÊM", 66, Color.white, TextAnchor.MiddleCenter, 3f), 30);
            Ui.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(820f, 96f));
            Image pill = BattleUi.Pill(_page, new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(640f, 58f), "Progress");
            string pTxt = "Cao nhất: " + (_tower.Highest > 0 ? "Tầng " + _tower.Highest : "chưa leo") + "  ·  ★ " + _tower.TotalStars + "/" + TowerConfig.Floors * 3;
            Text p = Ui.Fit(Ui.Label(pill.rectTransform, pTxt, 28, Soft, TextAnchor.MiddleCenter, true), 16);
            Ui.Stretch(p.rectTransform, 16f, 0f, 16f, 0f);
            string worn = _tower.Title;
            if (!string.IsNullOrEmpty(worn))
            {
                Text t = Ui.Fit(Ui.Label(_page, "Danh hiệu: " + worn, 26, UiTheme.Gold, TextAnchor.MiddleCenter, true), 16);
                Ui.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -245f), new Vector2(900f, 40f));
            }
            Button x = Ui.IconButton(_page, UiIcon.Close, UiStyle.Light, 96f, "Close");
            Ui.Place((RectTransform)x.transform, new Vector2(1f, 1f), new Vector2(-80f, -110f), new Vector2(96f, 102f));
            x.onClick.AddListener(() => _onClose?.Invoke());

            BuildScroll(focus);
            Select(Mathf.Clamp(focus, 1, TowerConfig.Floors));
        }

        // ------------------------------------------------------------------ cột tháp

        /// <summary>Khối nào hiện đủ: đã mở (khối trước đã hạ trùm) — khối chưa mở chỉ là 1 dải khóa.</summary>
        private bool BlockOpen(int block) => block == 0 || _tower.Cleared(block * TowerConfig.BlockSize);

        private void BuildScroll(int focus)
        {
            int blocks = TowerBook.Themes.Count;
            float h = 0f;
            for (int b = 0; b < blocks; b++) h += BlockOpen(b) ? BannerH + TowerConfig.BlockSize * RowH : LockedH;
            h += 80f;
            Image view = Ui.Img(_page, null, new Color(1f, 1f, 1f, 0.01f), "View");
            view.raycastTarget = true;
            Ui.Place(view.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1040f, 1080f));
            view.gameObject.AddComponent<RectMask2D>();
            _content = Ui.Node(view.rectTransform, "Content");
            _content.anchorMin = new Vector2(0f, 1f);
            _content.anchorMax = new Vector2(1f, 1f);
            _content.pivot = new Vector2(0.5f, 1f);
            _content.sizeDelta = new Vector2(0f, Mathf.Max(h, 1080f));
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = _content;
            scroll.viewport = view.rectTransform;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 40f;

            // tầng cao ở trên: duyệt khối từ 9 xuống 0, trong khối tầng 10 xuống 1
            float y = -40f, focusY = 0f;
            for (int b = blocks - 1; b >= 0; b--)
            {
                TowerTheme th = TowerBook.Themes[b];
                if (!BlockOpen(b))
                {
                    LockedBanner(th, b, y);
                    y -= LockedH;
                    continue;
                }
                for (int k = TowerConfig.BlockSize; k >= 1; k--)
                {
                    int n = b * TowerConfig.BlockSize + k;
                    FloorNode(TowerBook.Get(n), y - RowH * 0.5f, k);
                    if (n == focus) focusY = y - RowH * 0.5f;
                    y -= RowH;
                }
                Banner(th, b, y);
                y -= BannerH;
            }
            _content.anchoredPosition = new Vector2(0f, Mathf.Clamp(-focusY - 540f, 0f, Mathf.Max(0f, _content.sizeDelta.y - 1080f)));
        }

        private static Color ThemeColor(TowerTheme th)
        {
            int t = Mathf.Clamp(th.Arena, 0, ArenaBuilder.ThemeColors.Length - 1);
            Color c = Prim.Hex(ArenaBuilder.ThemeColors[t][0]);
            return Color.Lerp(c, new Color(0.55f, 0.3f, 0.9f), 0.25f);
        }

        /// <summary>Dải chủ đề (dưới cùng khối = cửa vào khối): tên, luật bãi, sao khối, rương trùm / rương sao.</summary>
        private void Banner(TowerTheme th, int block, float y)
        {
            Color tc = ThemeColor(th);
            Image back = Ui.Rounded(_content, new Color(tc.r * 0.45f, tc.g * 0.4f, tc.b * 0.5f, 0.95f), 40f, "Banner" + block);
            Ui.Place(back.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y - BannerH * 0.5f), new Vector2(980f, BannerH - 22f));
            Image edge = Ui.Rounded(back.rectTransform, new Color(tc.r, tc.g, tc.b, 0.9f), 40f, "Edge");
            Ui.Stretch(edge.rectTransform, 0f, BannerH - 30f, 0f, 0f);
            Text name = Ui.Fit(BattleUi.Outlined(back.rectTransform, (block + 1) + ". " + th.Name, 46, Color.white, TextAnchor.MiddleLeft, 2.5f), 22);
            Ui.Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(330f, -48f), new Vector2(600f, 60f));
            Text haz = Ui.Fit(Ui.Label(back.rectTransform, "Luật bãi: " + th.HazardName + "  ·  Tầng " + (block * 10 + 1) + "–" + (block * 10 + 10), 26, Soft, TextAnchor.MiddleLeft, true), 16);
            Ui.Place(haz.rectTransform, new Vector2(0f, 1f), new Vector2(330f, -100f), new Vector2(600f, 40f));
            int stars = _tower.BlockStars(block);
            RectTransform sc = Ui.Chip(back.rectTransform, UiIcon.Star, UiTheme.Gold, stars + "/30", new Vector2(190f, 60f), out _);
            Ui.Place(sc, new Vector2(1f, 1f), new Vector2(-120f, -54f), new Vector2(190f, 60f));
            bool boss = _tower.BossChestTaken(block), starChest = _tower.StarChestTaken(block);
            Image g1 = Ui.Icon(back.rectTransform, UiIcon.Gift, boss ? UiTheme.Gold : new Color(1f, 1f, 1f, 0.3f), 44f);
            Ui.Place(g1.rectTransform, new Vector2(1f, 1f), new Vector2(-180f, -118f), new Vector2(44f, 44f));
            Image g2 = Ui.Icon(back.rectTransform, UiIcon.Star, starChest ? UiTheme.Gold : new Color(1f, 1f, 1f, 0.3f), 44f);
            Ui.Place(g2.rectTransform, new Vector2(1f, 1f), new Vector2(-70f, -118f), new Vector2(44f, 44f));
        }

        private void LockedBanner(TowerTheme th, int block, float y)
        {
            Image back = Ui.Rounded(_content, new Color(0.12f, 0.1f, 0.18f, 0.92f), 40f, "Locked" + block);
            Ui.Place(back.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y - LockedH * 0.5f), new Vector2(980f, LockedH - 22f));
            Image lk = Ui.Icon(back.rectTransform, UiIcon.Lock, new Color(1f, 1f, 1f, 0.45f), 64f);
            Ui.Place(lk.rectTransform, new Vector2(0f, 0.5f), new Vector2(80f, 0f), new Vector2(64f, 64f));
            Text name = Ui.Fit(Ui.Label(back.rectTransform, (block + 1) + ". " + th.Name, 40, new Color(1f, 1f, 1f, 0.55f), TextAnchor.MiddleLeft, true), 20);
            Ui.Place(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(480f, 22f), new Vector2(760f, 56f));
            TowerTheme prev = block > 0 ? TowerBook.Themes[block - 1] : null;
            string why = prev != null && prev.Boss != null ? "Hạ " + prev.Boss.Name + " (tầng " + block * 10 + ") để mở" : "Chưa mở";
            Text w = Ui.Fit(Ui.Label(back.rectTransform, why, 26, new Color(1f, 1f, 1f, 0.4f), TextAnchor.MiddleLeft), 14);
            Ui.Place(w.rectTransform, new Vector2(0f, 0.5f), new Vector2(480f, -26f), new Vector2(760f, 40f));
        }

        /// <summary>1 tầng: nút tròn (zigzag), tên đối thủ cạnh bên, sao dưới nút.</summary>
        private void FloorNode(TowerFloor f, float y, int k)
        {
            bool cleared = _tower.Cleared(f.Number), open = _tower.IsUnlocked(f.Number), next = open && !cleared;
            float x = (k % 2 == 0 ? -1f : 1f) * (f.Boss ? 0f : 150f);
            float size = f.Boss ? 128f : f.Elite ? 108f : 96f;
            Color tc = ThemeColor(f.Theme);
            Color fill = f.Boss ? (cleared ? Prim.Hex("#B8365A") : Prim.Hex("#6B1F33")) : cleared ? tc : next ? UiTheme.Gold : new Color(0.2f, 0.18f, 0.26f);
            RectTransform node = Ui.Node(_content, "Floor" + f.Number);
            Ui.Place(node, new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(size, size));
            if (next)
            {
                Image halo = Ui.Img(node, UiSprites.SoftGlow(), new Color(1f, 0.85f, 0.3f, 0.6f), "Halo");
                Ui.Stretch(halo.rectTransform, -50f, -50f, -50f, -50f);
                var bob = node.gameObject.AddComponent<UiBob>();
                bob.Move = Vector2.zero;
                bob.Scale = 0.06f;
                bob.Speed = 4f;
            }
            Image ring = Ui.Img(node, UiSprites.Ring(8), f.Boss ? Prim.Hex("#FF5A7A") : new Color(1f, 1f, 1f, open ? 0.85f : 0.3f), "Ring");
            Ui.Stretch(ring.rectTransform, -6f, -6f, -6f, -6f);
            Image disc = Ui.Img(node, UiSprites.Dot(), fill, "Disc");
            Ui.Stretch(disc.rectTransform);
            disc.raycastTarget = true;
            var btn = disc.gameObject.AddComponent<Button>();
            int n = f.Number;
            btn.onClick.AddListener(() => Select(n));
            if (!open && !f.Boss)
            {
                Image lk = Ui.Icon(node, UiIcon.Lock, new Color(1f, 1f, 1f, 0.5f), size * 0.42f);
                Ui.Place(lk.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.42f, size * 0.42f));
            }
            else
            {
                Text num = Ui.Fit(BattleUi.Outlined(node, f.Number.ToString(), f.Boss ? 50 : 40, next ? UiTheme.InkDark : Color.white, TextAnchor.MiddleCenter, next ? 0f : 2f), 18);
                Ui.Stretch(num.rectTransform);
            }
            if (f.Boss)
            {
                Image skull = Ui.Icon(node, UiIcon.Flame, Prim.Hex("#FF8A5A"), 46f);
                Ui.Place(skull.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 20f), new Vector2(46f, 46f));
            }
            else if (f.Kind == TowerFloorKind.Trial)
            {
                Image tr = Ui.Icon(node, UiIcon.Bolt, _tower.TrialDone(f.Number) ? UiTheme.Gold : new Color(1f, 1f, 1f, 0.6f), 36f);
                Ui.Place(tr.rectTransform, new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(36f, 36f));
            }
            int stars = _tower.StarsOf(f.Number);
            if (cleared)
                for (int i = 0; i < 3; i++)
                {
                    Image s = Ui.Icon(node, UiIcon.Star, i < stars ? UiTheme.Gold : new Color(1f, 1f, 1f, 0.2f), 30f);
                    Ui.Place(s.rectTransform, new Vector2(0.5f, 0f), new Vector2((i - 1) * 30f, -14f + (i == 1 ? -4f : 0f)), new Vector2(30f, 30f));
                }
            // tên đối thủ ở phía trống bên cạnh
            float side = x <= 0f ? 1f : -1f;
            string label = open || f.Boss ? TowerFights.FoeNameFor(f, _allSpecies) : "";
            if (string.IsNullOrEmpty(label)) return;
            Text nm = Ui.Fit(Ui.Label(_content, label, f.Boss ? 32 : 26, f.Boss ? Prim.Hex("#FFB0C0") : open ? Soft : new Color(1f, 1f, 1f, 0.35f),
                                      side > 0f ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, f.Boss), 14);
            Ui.Place(nm.rectTransform, new Vector2(0.5f, 1f), new Vector2(x + side * (size * 0.5f + 30f + 190f), y), new Vector2(380f, 44f));
        }

        private void MarkSelected(RectTransform node, float size)
        {
            if (_selRing != null) Destroy(_selRing.gameObject);
            _selRing = Ui.Node(node, "Sel");
            Ui.Stretch(_selRing, -22f, -22f, -22f, -22f);
            Image r = Ui.Img(_selRing, UiSprites.Ring(6), new Color(1f, 1f, 1f, 0.95f), "SelRing");
            Ui.Stretch(r.rectTransform);
            _selRing.gameObject.AddComponent<UiSpin>().Speed = 40f;
        }

        // ------------------------------------------------------------------ thẻ tầng

        private void Select(int floor)
        {
            _selected = floor;
            Transform node = _content != null ? _content.Find("Floor" + floor) : null;
            if (node != null)
            {
                TowerFloor tf = TowerBook.Get(floor);
                MarkSelected((RectTransform)node, tf.Boss ? 128f : tf.Elite ? 108f : 96f);
            }
            if (_card != null) Destroy(_card.gameObject);
            TowerFloor f = TowerBook.Get(floor);
            bool open = _tower.IsUnlocked(floor);
            const float w = 1000f, h = 560f;
            _card = Ui.Card(_page, new Vector2(w, h), new Color(0.12f, 0.08f, 0.2f, 0.97f), 46f, true, "FloorCard");
            Ui.Place(_card, new Vector2(0.5f, 0f), new Vector2(0f, h * 0.5f + 30f), new Vector2(w, h));
            Color tc = f.Boss ? Prim.Hex("#E0476A") : ThemeColor(f.Theme);
            Image edge = Ui.Rounded(_card, new Color(tc.r, tc.g, tc.b, 0.9f), 46f, "Top");
            Ui.Stretch(edge.rectTransform, 0f, h - 16f, 0f, 0f);

            string kind = f.Boss ? "TRÙM" : f.Elite ? "TINH NHUỆ" : f.Kind == TowerFloorKind.Trial ? "THỬ THÁCH" : f.Monster ? "QUÁI" : "BÉ NHIỄM BÓNG";
            Text code = Ui.Fit(BattleUi.Outlined(_card, f.Code.ToUpperInvariant() + "  ·  " + kind, 40, f.Boss ? Prim.Hex("#FF9AB0") : UiTheme.Gold, TextAnchor.MiddleLeft, 2f), 20);
            Ui.Place(code.rectTransform, new Vector2(0f, 1f), new Vector2(40f + 430f, -60f), new Vector2(860f, 56f));

            // đối thủ: huy hiệu hệ (bé) / dấu quái + tên + dòng phụ
            if (f.Monster)
                BattleUi.Badge(_card, out _, new Vector2(0f, 1f), new Vector2(110f, -175f), 140f, UiIcon.Paw, UiStyle.Rose);
            else
                BattleUi.Element(_card, out _, new Vector2(0f, 1f), new Vector2(110f, -175f), TowerFights.FoeElementFor(f, _mine), 140f);
            Text foe = Ui.Fit(BattleUi.Outlined(_card, TowerFights.FoeNameFor(f, _allSpecies) ?? "?", 48, Color.white, TextAnchor.MiddleLeft, 2.5f), 22);
            Ui.Place(foe.rectTransform, new Vector2(0f, 1f), new Vector2(220f + 380f, -140f), new Vector2(760f, 62f));
            BattleElement fe = TowerFights.FoeElementFor(f, _mine);
            string sub = f.Monster ? (f.FoeTitle ?? "Quái rừng")
                       : (fe == BattleElement.None ? "Chưa có hệ" : ElementSkills.ElementName(fe) + (f.CounterPick && _mine != BattleElement.None ? " (khắc bé)" : ""))
                         + " · " + ElementSkills.StageName((int)f.Stage);
            if (!string.IsNullOrEmpty(f.FoeTitle) && !f.Monster) sub = f.FoeTitle + " · " + sub;
            Text subT = Ui.Fit(Ui.Label(_card, sub, 28, Soft, TextAnchor.MiddleLeft, true), 16);
            Ui.Place(subT.rectTransform, new Vector2(0f, 1f), new Vector2(220f + 380f, -195f), new Vector2(760f, 42f));
            Text haz = Ui.Fit(Ui.Label(_card, f.Theme.Name + " — " + f.Theme.HazardName + ": " + f.Theme.HazardHint, 24, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleLeft), 14);
            Ui.Place(haz.rectTransform, new Vector2(0f, 1f), new Vector2(220f + 380f, -240f), new Vector2(760f, 40f));

            // lực chiến gợi ý / sao / thử thách / thưởng
            int rec = Mathf.RoundToInt(_tower.RecommendedPower(floor)), mine = Mathf.RoundToInt(_myPower);
            Color pc = mine >= rec ? Prim.Hex("#7CE39A") : mine >= rec * 0.9f ? UiTheme.Gold : Prim.Hex("#FF8A8A");
            RectTransform pw = Ui.Chip(_card, UiIcon.Sword, pc, "Gợi ý " + rec + " · bé " + mine, new Vector2(440f, 64f), out _);
            Ui.Place(pw, new Vector2(0f, 1f), new Vector2(40f + 220f, -310f), new Vector2(440f, 64f));
            int stars = _tower.StarsOf(floor);
            RectTransform st = Ui.Chip(_card, UiIcon.Star, UiTheme.Gold, stars + "/3 sao", new Vector2(220f, 64f), out _);
            Ui.Place(st, new Vector2(0f, 1f), new Vector2(40f + 440f + 30f + 110f, -310f), new Vector2(220f, 64f));
            RectTransform coin = Ui.Chip(_card, UiIcon.Coin, UiTheme.Gold, (stars > 0 ? "~" : "+") + (stars > 0 ? 1 + floor / Mathf.Max(1, _tower.Config.RepeatPer) : f.Coins),
                                         new Vector2(200f, 64f), out _);
            Ui.Place(coin, new Vector2(1f, 1f), new Vector2(-40f - 100f, -310f), new Vector2(200f, 64f));
            string goal = "★ thắng · ★ còn ≥ " + Mathf.RoundToInt(_tower.Config.TwoStarHp * 100f) + "% máu · ★ thắng trong " + Mathf.RoundToInt(f.TimeTarget) + " giây";
            if (f.Trial != TowerTrial.None) goal = "Thử thách: " + TowerBook.TrialText(f.Trial) + (_tower.TrialDone(floor) ? " ✓" : "") + "\n" + goal;
            Text g = Ui.Fit(Ui.Label(_card, goal, 24, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleCenter), 14);
            Ui.Place(g.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -390f), new Vector2(w - 80f, 70f));

            bool can = _tower.CanStart(floor, out string why);
            Button fight = Ui.Button(_card, can ? (f.Boss ? "Khiêu chiến trùm" : stars > 0 ? "Đánh lại" : "Đánh") : open ? "Chưa đánh được" : "Chưa mở",
                                     can ? (f.Boss ? UiStyle.Coral : UiStyle.Gold) : UiStyle.Stone, new Vector2(620f, 112f), UiIcon.Sword, 44);
            Ui.Place((RectTransform)fight.transform, new Vector2(0.5f, 0f), new Vector2(0f, 76f), new Vector2(620f, 112f));
            Ui.Restyle(fight, can ? (f.Boss ? UiStyle.Coral : UiStyle.Gold) : UiStyle.Stone, can);
            if (can) fight.onClick.AddListener(() => Fight(floor));
            else
            {
                Text wt = Ui.Fit(Ui.Label(_card, "Tầng " + why, 24, Prim.Hex("#FFB4B4"), TextAnchor.MiddleCenter, true), 14);
                Ui.Place(wt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 148f), new Vector2(w - 80f, 36f));
            }
        }

        private void Fight(int floor)
        {
            if (_introT >= 0f) return;
            TowerFloor f = TowerBook.Get(floor);
            if (!f.Boss)
            {
                _onFight?.Invoke(floor);
                return;
            }
            ShowBossIntro(f, () => _onFight?.Invoke(floor));
        }

        // ------------------------------------------------------------------ giới thiệu trùm

        private void ShowBossIntro(TowerFloor f, Action done)
        {
            _introDone = done;
            _introT = 0f;
            _intro = Ui.Node(_canvas.transform, "BossIntro");
            Ui.Stretch(_intro);
            Image dim = Ui.Img(_intro, null, new Color(0.02f, 0f, 0.04f, 0.95f), "Dim");
            Ui.Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            Image red = Ui.Img(_intro, UiSprites.SoftGlow(), new Color(1f, 0.15f, 0.25f, 0.55f), "Glow");
            Ui.Place(red.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(1500f, 1500f));
            RectTransform rays = Ui.Node(_intro, "Rays");
            Ui.Place(rays, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(10f, 10f));
            for (int i = 0; i < 16; i++)
            {
                RectTransform arm = Ui.Node(rays, "Ray");
                Ui.Place(arm, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14f, 1400f));
                arm.localRotation = Quaternion.Euler(0f, 0f, i * 22.5f);
                Image r = Ui.Rounded(arm, new Color(1f, 0.3f, 0.4f, i % 2 == 0 ? 0.28f : 0.12f), 7f, "Beam");
                Ui.Stretch(r.rectTransform);
            }
            rays.gameObject.AddComponent<UiSpin>().Speed = 20f;
            Text floor = Ui.Fit(BattleUi.Outlined(_intro, f.Code.ToUpperInvariant() + " · TRÙM", 40, Prim.Hex("#FF9AB0"), TextAnchor.MiddleCenter, 2f), 20);
            Ui.Place(floor.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 260f), new Vector2(900f, 60f));
            Text name = Ui.Fit(BattleUi.Outlined(_intro, (TowerFights.FoeNameFor(f, _allSpecies) ?? "Trùm").ToUpperInvariant(), 96, Color.white, TextAnchor.MiddleCenter, 4f), 40);
            Ui.Place(name.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1000f, 150f));
            var pop = name.gameObject.AddComponent<UiPop>();
            pop.From = 2.4f;
            pop.Duration = 0.4f;
            pop.Delay = 0.15f;
            string title = f.Theme.Boss != null && !string.IsNullOrEmpty(f.Theme.Boss.Title) ? f.Theme.Boss.Title : f.FoeTitle;
            if (!string.IsNullOrEmpty(title))
            {
                Text t = Ui.Fit(Ui.Label(_intro, title, 38, Soft, TextAnchor.MiddleCenter, true), 18);
                Ui.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(1000f, 60f));
                t.gameObject.AddComponent<UiPop>().Delay = 0.5f;
            }
            Text haz = Ui.Fit(Ui.Label(_intro, f.Theme.HazardName + ": " + f.Theme.HazardHint, 28, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleCenter), 16);
            Ui.Place(haz.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -80f), new Vector2(960f, 80f));
            Sfx.Play(SoundId.RageFull, 0.5f, 0.6f);
        }

        private void Update()
        {
            if (_introT < 0f) return;
            _introT += Time.unscaledDeltaTime;
            if (_introT < 1.9f) return;
            _introT = -1f;
            Action done = _introDone;
            _introDone = null;
            if (_intro != null) Destroy(_intro.gameObject);
            done?.Invoke();
        }
    }
}
