using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Cột tháp: chân tháp, 10 khối (chỉ dựng khối lọt vào khung nhìn, ra khỏi khung thì tắt), chóp tháp, dấu "Bé ở đây" leo lên khi qua tầng.
    /// Tường tháp theo màu đá của khối; tầng đã qua sáng đèn, tầng chưa tới chìm trong bóng tối.
    /// </summary>
    public sealed partial class TowerMap
    {
        private const float Wall = 620f, HalfWall = Wall * 0.5f;

        /// <summary>Mép ngoài của 2 trụ bên.</summary>
        private const float Outer = HalfWall + 48f;
        private const string StageBaby = "bé nhỏ";

        /// <summary>Tâm cột chữ bên phải cửa (giữa cửa và thang).</summary>
        private const float InfoX = 180f;

        private sealed class BlockView
        {
            public RectTransform Root;
            public bool Shown;
        }

        private BlockView[] _blockViews;
        private RectTransform _sel, _marker;
        private Image _selRing;
        private Text _markerText;
        private float _climbT = 1f, _markFrom, _markTo;

        private static Vector2 Mid => new Vector2(0.5f, 0.5f);
        private static RectTransform At(Graphic g, float x, float y, float w, float h) => At(g.rectTransform, x, y, w, h);

        /// <summary>Đặt tâm ở (x tính từ tim tháp, y tính từ đáy cha).</summary>
        private static RectTransform At(RectTransform rt, float x, float y, float w, float h) => Ui.Place(rt, new Vector2(0.5f, 0f), new Vector2(x, y), new Vector2(w, h));

        private void BuildTower()
        {
            Color stone = Prim.Hex(TowerLooks.Of(0).Stone), near = Prim.Hex(TowerLooks.Of(0).Near);
            // chân tháp: gò đất + bậc thềm
            RectTransform foot = Ui.Node(_content, "Foot");
            At(foot, TowerX, TowerMapLayout.BaseH * 0.5f, 900f, TowerMapLayout.BaseH);
            At(Ui.Img(foot, UiSprites.Dot(), Tone(near, 0.85f), "Mound"), 0f, 200f, 2300f, 1120f);
            At(Ui.Rounded(foot, Tone(stone, 0.55f), 20f, "Step3"), 0f, 640f, 900f, 120f);
            At(Ui.Rounded(foot, Tone(stone, 0.72f), 20f, "Step2"), 0f, 690f, 810f, 90f);
            At(Ui.Rounded(foot, Tone(stone, 0.9f), 20f, "Step1"), 0f, 734f, 730f, 60f);

            _blockViews = new BlockView[_layout.Blocks];
            for (int b = 0; b < _blockViews.Length; b++) _blockViews[b] = new BlockView();
            BuildRoof();

            _sel = Ui.Node(_content, "Selected");
            _selRing = Ui.Img(_sel, TowerArt.Outline(), new Color(1f, 1f, 1f, 0.9f), "Ring");
            _selRing.type = Image.Type.Sliced;
            _selRing.pixelsPerUnitMultiplier = TowerArt.OutlineRadius / 30f;
            Ui.Stretch(_selRing.rectTransform);
            BuildMarker();
        }

        /// <summary>Dựng khối vừa lọt vào khung nhìn, tắt khối đã trôi ra xa.</summary>
        private void RefreshBlocks()
        {
            float s = Scroll, h = ViewH;
            for (int b = 0; b < _blockViews.Length; b++)
            {
                BlockView v = _blockViews[b];
                bool show = _layout.Visible(b, s, h, v.Shown ? 420f : 160f);
                if (show == v.Shown) continue;
                v.Shown = show;
                if (show && v.Root == null)
                {
                    v.Root = Ui.Node(_content, "Block" + b);
                    At(v.Root, TowerX, _layout.BlockY(b) + _layout.BlockH(b) * 0.5f, Wall, _layout.BlockH(b));
                    v.Root.SetSiblingIndex(1);   // sau chân tháp, trước khung chọn + dấu bé
                    if (_layout.Open(b)) BuildBlock(v.Root, b);
                    else BuildSealed(v.Root, b);
                }
                v.Root.gameObject.SetActive(show);
            }
        }

        // ------------------------------------------------------------------ tường

        /// <summary>Tường 1 khối: 2 trụ bên, thân gạch, sáng trái tối phải.</summary>
        private static void BuildWall(RectTransform root, Color stone, float h)
        {
            Color side = Tone(stone, 0.6f);
            for (int s = -1; s <= 1; s += 2) At(Ui.Img(root, null, side, "Buttress"), s * (Outer - 36f), h * 0.5f, 72f, h);
            At(Ui.Img(root, null, Tone(stone, 0.86f), "Wall"), 0f, h * 0.5f, Wall, h);
            Image brick = Ui.Img(root, TowerArt.Brick(), new Color(0f, 0f, 0f, 0.3f), "Brick");
            At(brick, 0f, h * 0.5f, Wall + 96f, h);
            brick.type = Image.Type.Tiled;
            At(Ui.Img(root, TowerArt.FadeRight(), new Color(1f, 1f, 1f, 0.15f), "Light"), -Outer + 150f, h * 0.5f, 300f, h);
            Image shade = Ui.Img(root, TowerArt.FadeRight(), new Color(0f, 0f, 0f, 0.45f), "Shade");
            At(shade, Outer - 190f, h * 0.5f, 380f, h);
            shade.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        }

        /// <summary>Gờ đá chìa ra ở chân mỗi tầng: mặt sáng + bóng đổ xuống tường dưới.</summary>
        private static void Ledge(RectTransform root, Color stone, float y, float w, float h)
        {
            Image shadow = Ui.Img(root, TowerArt.FadeDown(), new Color(0f, 0f, 0f, 0.42f), "LedgeShadow");
            At(shadow, 0f, y - h * 0.5f - 20f, Outer * 2f, 44f);
            At(Ui.Rounded(root, Tone(stone, 0.78f), 8f, "Ledge"), 0f, y, w, h);
            At(Ui.Rounded(root, Tone(stone, 1.28f), 6f, "LedgeTop"), 0f, y + h * 0.26f, w - 4f, h * 0.46f);
        }

        private void BuildBlock(RectTransform root, int b)
        {
            TowerTheme th = TowerBook.Themes[b];
            TowerLook look = TowerLooks.Of(b);
            Color stone = Prim.Hex(look.Stone), glow = Prim.Hex(look.Glow);
            float h = _layout.BlockH(b);
            BuildWall(root, stone, h);
            for (int k = 1; k <= TowerConfig.BlockSize; k++)
            {
                TowerNodeInfo n = TowerMapModel.Node(_tower, b * TowerConfig.BlockSize + k, _mine);
                if (n.Floor.Boss) BossFloor(root, n, stone);
                else Floor(root, n, k, stone, glow);
            }
            Plate(root, th, b, stone, glow);
            // lỗ châu mai trên nóc khối
            Image crenel = Ui.Img(root, TowerArt.Crenel(), Tone(stone, 0.78f), "Crenel");
            At(crenel, 0f, h + 10f, 720f, 48f);
            crenel.type = Image.Type.Tiled;
            Ledge(root, stone, h - 12f, 748f, 30f);
        }

        /// <summary>Bảng tên khối ở cửa vào khối (dưới tầng 1 của khối).</summary>
        private void Plate(RectTransform root, TowerTheme th, int b, Color stone, Color glow)
        {
            const float h = TowerMapLayout.PlateH;
            At(Ui.Img(root, null, new Color(0f, 0f, 0f, 0.34f), "PlateShade"), 0f, h * 0.5f, Wall + 96f, h);
            Ledge(root, stone, 12f, 768f, 34f);
            RectTransform plate = Ui.Node(root, "Plate");
            At(plate, 0f, h * 0.5f + 14f, 588f, 112f);
            Ui.Stretch(Ui.Rounded(plate, Tone(glow, 0.8f, 0.85f), 34f, "Rim").rectTransform);
            Ui.Stretch(Ui.Rounded(plate, new Color(0.13f, 0.1f, 0.18f, 1f), 31f, "Face").rectTransform, 4f, 4f, 4f, 4f);
            Image tint = Ui.Img(plate, UiSprites.SoftGlow(), Alpha(glow, 0.28f), "Tint");
            Ui.Place(tint.rectTransform, new Vector2(0f, 0.5f), new Vector2(70f, 0f), new Vector2(230f, 150f));
            Image motif = Ui.Img(plate, TowerArt.Emblem(b), glow, "Motif");
            Ui.Place(motif.rectTransform, new Vector2(0f, 0.5f), new Vector2(72f, 0f), new Vector2(82f, 82f));
            Text name = Ui.Fit(Ui.Label(plate, th.Name, 42, Color.white, TextAnchor.MiddleLeft, true), 24);
            Ui.Place(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(142f + 215f, 20f), new Vector2(430f, 52f));
            Text sub = Ui.Fit(Ui.Label(plate, "Khối " + (b + 1) + " · luật bãi: " + th.HazardName, 25, Soft, TextAnchor.MiddleLeft), 16);
            Ui.Place(sub.rectTransform, new Vector2(0f, 0.5f), new Vector2(142f + 215f, -26f), new Vector2(430f, 34f));
        }

        // ------------------------------------------------------------------ 1 tầng thường / tinh nhuệ / thử thách

        private void Floor(RectTransform root, TowerNodeInfo n, int k, Color stone, Color glow)
        {
            const float h = TowerMapLayout.FloorH;
            int floor = n.Floor.Number;
            RectTransform row = Ui.Node(root, "Floor" + floor);
            At(row, 0f, TowerMapLayout.FloorInBlock(k) + h * 0.5f, Wall + 96f, h);
            Hit(row, floor);
            float fade = n.Locked ? 0.5f : 1f;
            if (n.Locked) At(Ui.Img(row, null, new Color(0.02f, 0.01f, 0.06f, 0.42f), "Dark"), 0f, h * 0.5f, Wall + 96f, h);
            if (n.Current)
            {
                Image band = Ui.Img(row, UiSprites.SoftGlow(), Alpha(UiTheme.Accent, 0.42f), "Band");
                At(band, 0f, h * 0.5f + 6f, Wall + 260f, h + 190f);
            }

            // thang dựa trụ bên, so le trái phải: đã leo qua thì sáng, tầng khóa thì tối
            int side = k % 2 == 0 ? -1 : 1;
            Color wood = n.Cleared ? Prim.Hex("#E8B25A") : n.Current ? Prim.Hex("#B98A4E") : Tone(stone, 0.5f);
            Image ladder = Ui.Img(row, TowerArt.Ladder(), wood, "Ladder");
            At(ladder, side * (Outer - 36f), h * 0.5f + 12f, 56f, h - 24f);
            ladder.type = Image.Type.Tiled;
            ladder.pixelsPerUnitMultiplier = 64f / 56f;
            // vật nhỏ theo chủ đề ở đầu gờ bên kia
            bool hang = n.Floor.Block == 5 || n.Floor.Block == 6;
            if (k != 1 || !hang)
            {
                Image decor = Ui.Img(row, TowerArt.Decor(n.Floor.Block), n.Locked ? Tone(stone, 0.75f) : Alpha(glow, 0.95f), "Decor");
                At(decor, -side * (Outer - 50f), hang ? h - 40f : 56f, 96f, 72f);
            }
            Ledge(row, n.Locked ? Tone(stone, 0.62f) : stone, 10f, 716f, 26f);

            // cửa vòm giữa tường
            Color frame = n.Current ? UiTheme.Accent : n.Floor.Elite ? EliteColor : n.Floor.Kind == TowerFloorKind.Trial ? TrialColor : Tone(stone, 1.45f);
            Door(row, n, frame, 0f, 26f + 74f, 118f, 148f);

            // trái: số tầng + nhãn loại tầng
            Color ink = n.Current ? UiTheme.Accent : new Color(1f, 1f, 1f, n.Locked ? 0.55f : 1f);
            Text num = Ui.Shadowed(Ui.Fit(Ui.Label(row, floor.ToString(), 74, ink, TextAnchor.MiddleCenter, true), 40), new Color(0f, 0f, 0f, 0.5f), -4f);
            At(num, -188f, n.Floor.Kind == TowerFloorKind.Normal ? 104f : 122f, 190f, 90f);
            if (n.Floor.Elite) Tag(row, "TINH NHUỆ", EliteColor, -188f, 56f, 186f, fade);
            else if (n.Floor.Kind == TowerFloorKind.Trial) Tag(row, "THỬ THÁCH", TrialColor, -188f, 56f, 186f, fade);

            // phải: đối thủ, hệ, sao hoặc thưởng
            Text foe = Ui.Shadowed(Ui.Fit(Ui.Label(row, TowerFights.FoeNameFor(n.Floor, _allSpecies), 29, new Color(1f, 1f, 1f, n.Locked ? 0.62f : 1f), TextAnchor.LowerCenter, true), 19), new Color(0f, 0f, 0f, 0.45f), -2.5f);
            At(foe, InfoX, 136f, 206f, 66f);
            foe.lineSpacing = 0.86f;
            ElementLine(row, n, InfoX, 88f, fade);
            if (n.Cleared) StarRow(row, n.Stars, InfoX, 50f, 38f);
            else PrizeLine(row, n, InfoX, 50f, fade);
        }

        /// <summary>Vùng chạm cả tầng (chọn tầng).</summary>
        private void Hit(RectTransform row, int floor)
        {
            Image hit = Ui.Img(row, null, new Color(1f, 1f, 1f, 0f), "Hit");
            Ui.Stretch(hit.rectTransform);
            hit.raycastTarget = true;
            var b = hit.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() =>
            {
                if (_enterT >= 0f) return;
                Sfx.Play(SoundId.UiTap, 0.3f);
                Select(floor, true);
            });
        }

        /// <summary>Cửa vòm: đã qua = sáng đèn, đang tới lượt = rực vàng có tia sáng quay, khóa = tối + song sắt + ổ khóa. Giữa cửa là hệ đối thủ.</summary>
        private void Door(RectTransform row, TowerNodeInfo n, Color frame, float x, float y, float w, float h)
        {
            if (n.Current)
            {
                Image rays = Ui.Img(row, TowerArt.Rays(), Alpha(UiTheme.Accent, 0.75f), "Rays");
                At(rays, x, y, w * 3.1f, w * 3.1f);
                rays.gameObject.AddComponent<UiSpin>().Speed = 16f;
            }
            else if (n.Cleared) At(Ui.Img(row, UiSprites.SoftGlow(), new Color(1f, 0.74f, 0.36f, 0.4f), "Lamp"), x, y, w * 2.5f, h * 2f);
            At(Ui.Img(row, TowerArt.Arch(), new Color(0f, 0f, 0f, 0.45f), "DoorShadow"), x + 5f, y - 4f, w + 16f, h + 14f);
            At(Ui.Img(row, TowerArt.Arch(), n.Current ? Prim.Hex("#FFE9AE") : n.Cleared ? Prim.Hex("#E9A24F") : new Color(0.07f, 0.05f, 0.12f, 1f), "Door"), x, y, w, h);
            if (n.Cleared) At(Ui.Img(row, UiSprites.SoftGlow(), new Color(1f, 0.95f, 0.75f, 0.75f), "Light"), x, y - h * 0.1f, w * 1.15f, h * 0.95f);
            if (n.Locked) At(Ui.Img(row, TowerArt.ArchBars(), new Color(1f, 1f, 1f, 0.16f), "Bars"), x, y, w, h);
            At(Ui.Img(row, TowerArt.ArchFrame(), n.Locked ? Tone(frame, 0.62f) : frame, "Frame"), x, y, w + 14f, h + 14f);
            FoeBadge(row, n, x, y + h * 0.04f, w * (n.Current ? 0.64f : 0.58f), n.Locked ? 0.5f : 1f);
            if (n.Locked) At(Ui.Icon(row, UiIcon.Lock, new Color(1f, 1f, 1f, 0.8f), 34f), x, y - h * 0.5f + 18f, 34f, 34f);
        }

        /// <summary>Huy hiệu đối thủ: đĩa màu hệ + biểu tượng hệ (bé nhiễm bóng); quái = đĩa tối có dấu chân + chấm nhỏ hệ nó sợ. Mũi tên = lợi / bất lợi.</summary>
        private static void FoeBadge(RectTransform row, TowerNodeInfo n, float x, float y, float size, float fade)
        {
            bool hasEl = n.Element != BattleElement.None;
            Color main = hasEl ? UiTheme.Main(BattleUi.StyleOf(n.Element)) : Prim.Hex(n.Floor.Monster ? "#5B3F63" : "#5A5470");
            At(Ui.Img(row, UiSprites.Dot(), new Color(0.1f, 0.07f, 0.15f, 0.55f + 0.3f * fade), "BadgeRim"), x, y, size + 8f, size + 8f);
            At(Ui.Img(row, UiSprites.Dot(), Color.Lerp(new Color(0.16f, 0.13f, 0.22f), main, 0.35f + 0.65f * fade), "Badge"), x, y, size, size);
            At(Ui.Icon(row, hasEl ? BattleUi.IconOf(n.Element) : UiIcon.Paw, new Color(1f, 1f, 1f, 0.35f + 0.65f * fade), size * 0.6f), x, y, size * 0.6f, size * 0.6f);
            if (n.Match == 0) return;
            float s = size * 0.42f, ax = x + size * 0.42f, ay = y - size * 0.36f;
            At(Ui.Img(row, UiSprites.Dot(), new Color(0.1f, 0.07f, 0.15f, 1f), "MatchRim"), ax, ay, s + 6f, s + 6f);
            At(Ui.Img(row, UiSprites.Dot(), Tone(n.Match > 0 ? Prim.Hex("#2FA866") : Prim.Hex("#D8435A"), 0.6f + 0.4f * fade), "Match"), ax, ay, s, s);
            At(Ui.Icon(row, n.Match > 0 ? UiIcon.Up : UiIcon.Down, Color.white, s * 0.62f), ax, ay, s * 0.62f, s * 0.62f);
        }

        /// <summary>1 dòng chữ hệ dưới tên: "hệ Nước", quái thì "sợ Lửa".</summary>
        private static void ElementLine(RectTransform row, TowerNodeInfo n, float x, float y, float fade)
        {
            BattleElement e = n.Floor.Monster ? n.Weak : n.Element;
            string text = e == BattleElement.None ? (n.Floor.Monster ? "quái" : StageBaby) : (n.Floor.Monster ? "sợ " : "hệ ") + ElementSkills.ElementName(e);
            Color c = e == BattleElement.None ? Soft : Color.Lerp(UiTheme.Main(BattleUi.StyleOf(e)), Color.white, 0.35f);
            Text t = Ui.Shadowed(Ui.Fit(Ui.Label(row, text, 25, Alpha(c, 0.45f + 0.55f * fade), TextAnchor.MiddleCenter, true), 16), new Color(0f, 0f, 0f, 0.4f), -2f);
            At(t, x, y, 214f, 34f);
        }

        private static void StarRow(RectTransform row, int stars, float x, float y, float size)
        {
            for (int i = 0; i < 3; i++)
            {
                bool on = i < stars;
                Image s = Ui.Icon(row, UiIcon.Star, on ? UiTheme.Accent : new Color(0f, 0f, 0f, 0.42f), size);
                At(s, x + (i - 1) * size * 1.06f, y + (i == 1 ? 3f : 0f), size, size);
            }
        }

        /// <summary>Thưởng khi qua tầng: Coin (+ sét nếu là tầng thử thách còn thưởng).</summary>
        private static void PrizeLine(RectTransform row, TowerNodeInfo n, float x, float y, float fade)
        {
            bool trial = n.Floor.Trial != TowerTrial.None && !n.TrialDone;
            float w = trial ? 186f : 128f;
            At(Ui.Rounded(row, new Color(0.08f, 0.06f, 0.13f, 0.7f), 23f, "Prize"), x, y, w, 46f);
            float ix = x - w * 0.5f + 28f;
            At(Ui.Icon(row, UiIcon.Coin, Alpha(UiTheme.Accent, 0.45f + 0.55f * fade), 34f), ix, y, 34f, 34f);
            Text t = Ui.Fit(Ui.Label(row, "+" + n.Coins, 28, new Color(1f, 1f, 1f, 0.5f + 0.5f * fade), TextAnchor.MiddleLeft, true), 16);
            At(t, ix + 56f, y, 72f, 42f);
            if (trial) At(Ui.Icon(row, UiIcon.Bolt, Alpha(TrialColor, 0.45f + 0.55f * fade), 32f), x + w * 0.5f - 30f, y, 32f, 32f);
        }

        private static void Tag(RectTransform row, string text, Color c, float x, float y, float w, float fade)
        {
            At(Ui.Rounded(row, Tone(c, 0.42f, 0.95f), 20f, "Tag"), x, y, w, 40f);
            Text t = Ui.Fit(Ui.Label(row, text, 23, Alpha(Color.Lerp(c, Color.white, 0.35f), 0.5f + 0.5f * fade), TextAnchor.MiddleCenter, true), 13);
            At(t, x, y, w - 18f, 38f);
        }

        // ------------------------------------------------------------------ tầng trùm

        private void BossFloor(RectTransform root, TowerNodeInfo n, Color stone)
        {
            const float h = TowerMapLayout.BossH;
            int floor = n.Floor.Number;
            RectTransform row = Ui.Node(root, "Floor" + floor);
            At(row, 0f, TowerMapLayout.FloorInBlock(TowerConfig.BlockSize) + h * 0.5f, Wall + 96f, h);
            Hit(row, floor);
            Color red = Prim.Hex("#FF4D63"), wine = Prim.Hex("#7A1F35");
            float fade = n.Locked ? 0.55f : 1f;
            At(Ui.Img(row, null, n.Cleared ? new Color(0.3f, 0.16f, 0.02f, 0.25f) : new Color(0.16f, 0f, 0.05f, 0.45f), "Shade"), 0f, h * 0.5f, Wall + 96f, h);
            Image aura = Ui.Img(row, UiSprites.SoftGlow(), n.Cleared ? new Color(1f, 0.75f, 0.35f, 0.5f) : Alpha(red, n.Current ? 0.75f : 0.45f), "Aura");
            At(aura, 0f, 150f, 760f, 560f);
            if (n.Current)
            {
                Image rays = Ui.Img(row, TowerArt.Rays(), Alpha(UiTheme.Accent, 0.6f), "Rays");
                At(rays, 0f, 160f, 640f, 640f);
                rays.gameObject.AddComponent<UiSpin>().Speed = 12f;
            }
            Ledge(row, n.Locked ? Tone(stone, 0.7f) : stone, 12f, 760f, 34f);
            // 2 cờ: trái = số tầng, phải = rương trùm
            for (int s = -1; s <= 1; s += 2)
            {
                At(Ui.Img(row, TowerArt.Banner(), new Color(0f, 0f, 0f, 0.4f), "FlagShadow"), s * 228f + 5f, 146f, 136f, 224f);
                At(Ui.Img(row, TowerArt.Banner(), n.Cleared ? Prim.Hex("#B8792A") : Tone(wine, 0.7f + 0.3f * fade), "Flag"), s * 228f, 150f, 136f, 224f);
                At(Ui.Rounded(row, Tone(stone, 1.3f), 6f, "Rod"), s * 228f, 262f, 156f, 14f);
            }
            Text num = Ui.Shadowed(Ui.Label(row, floor.ToString(), floor >= 100 ? 56 : 70, Color.white, TextAnchor.MiddleCenter, true), new Color(0f, 0f, 0f, 0.5f), -4f);
            At(num, -228f, 200f, 130f, 90f);
            Text cap = Ui.Label(row, "TRÙM", 25, Prim.Hex("#FFD0D6"), TextAnchor.MiddleCenter, true);
            At(cap, -228f, 144f, 130f, 36f);
            At(Ui.Icon(row, UiIcon.Chest, n.ChestCoins > 0 ? UiTheme.Accent : new Color(1f, 1f, 1f, 0.45f), 74f), 228f, 206f, 74f, 74f);
            Text chest = Ui.Fit(Ui.Label(row, n.ChestCoins > 0 ? "+" + (n.ChestCoins + n.Coins) : "đã mở", n.ChestCoins > 0 ? 36 : 24, Color.white, TextAnchor.MiddleCenter, true), 14);
            At(chest, 228f, 148f, 112f, 44f);

            // cổng lớn
            const float gw = 236f, gh = 236f, gy = 30f + gh * 0.5f;
            Color frame = n.Current ? UiTheme.Accent : n.Cleared ? Prim.Hex("#FFD98A") : Tone(red, 0.75f);
            At(Ui.Img(row, TowerArt.Arch(), new Color(0f, 0f, 0f, 0.5f), "GateShadow"), 6f, gy - 5f, gw + 34f, gh + 26f);
            At(Ui.Img(row, TowerArt.Arch(), n.Cleared ? Prim.Hex("#F0B45E") : Prim.Hex("#2A0E18"), "Gate"), 0f, gy, gw, gh);
            if (n.Cleared) At(Ui.Img(row, UiSprites.SoftGlow(), new Color(1f, 0.96f, 0.8f, 0.9f), "Light"), 0f, gy - 20f, gw * 1.1f, gh);
            else At(Ui.Img(row, TowerArt.GateDoor(), Alpha(red, 0.4f), "Doors"), 0f, gy, gw * 0.94f, gh * 0.94f);
            At(Ui.Img(row, TowerArt.ArchFrame(), frame, "Frame"), 0f, gy, gw + 30f, gh + 24f);
            At(Ui.Img(row, UiSprites.SoftGlow(), n.Cleared ? new Color(1f, 1f, 1f, 0f) : Alpha(red, 0.6f), "SkullGlow"), 0f, gy + 8f, 250f, 250f);
            Image skull = Ui.Icon(row, n.Cleared ? UiIcon.Crown : UiIcon.Skull, n.Cleared ? Prim.Hex("#8A4B12") : Color.white, 128f, "Skull");
            At(skull, 0f, gy + 26f, 128f, 128f);
            if (n.Locked) At(Ui.Icon(row, UiIcon.Lock, new Color(1f, 1f, 1f, 0.85f), 44f), 0f, h - 42f, 44f, 44f);
            else if (n.Cleared) StarRow(row, n.Stars, 0f, h - 44f, 50f);
            if (n.Element != BattleElement.None || n.Match != 0) FoeBadge(row, n, gw * 0.5f - 6f, gy + gh * 0.5f - 34f, 66f, fade);

            // dải ruy băng tên trùm chạy ngang chân cổng
            Color band = n.Cleared ? Prim.Hex("#9A651F") : Color.Lerp(Tone(wine, 0.55f), Prim.Hex("#B5304A"), fade);
            for (int s = -1; s <= 1; s += 2) At(Ui.Rounded(row, Tone(band, 0.55f), 8f, "RibbonTail"), s * 232f, 50f, 88f, 46f);
            At(Ui.Img(row, TowerArt.FadeDown(), new Color(0f, 0f, 0f, 0.35f), "RibbonShadow"), 0f, 24f, 436f, 22f);
            At(Ui.Rounded(row, band, 14f, "Ribbon"), 0f, 60f, 452f, 58f);
            At(Ui.Rounded(row, new Color(1f, 1f, 1f, 0.16f), 10f, "RibbonShine"), 0f, 78f, 436f, 16f);
            Text name = Ui.Shadowed(Ui.Fit(Ui.Label(row, TowerFights.FoeNameFor(n.Floor, _allSpecies), 35, Color.white, TextAnchor.MiddleCenter, true), 18), new Color(0f, 0f, 0f, 0.4f), -2.5f);
            At(name, 0f, 60f, 424f, 50f);
        }

        // ------------------------------------------------------------------ khối còn niêm phong + chóp tháp

        private void BuildSealed(RectTransform root, int b)
        {
            const float h = TowerMapLayout.SealedH;
            TowerTheme th = TowerBook.Themes[b];
            TowerLook look = TowerLooks.Of(b);
            Color stone = Prim.Hex(look.Stone), glow = Prim.Hex(look.Glow);
            BuildWall(root, Tone(stone, 0.62f), h);
            At(Ui.Img(root, null, new Color(0.02f, 0.01f, 0.06f, 0.4f), "Dark"), 0f, h * 0.5f, Wall + 96f, h);
            Ledge(root, Tone(stone, 0.6f), h - 12f, 748f, 30f);
            for (int s = -1; s <= 1; s += 2)   // 2 dây xích bắt chéo
            {
                Image chain = Ui.Img(root, TowerArt.Chain(), Tone(stone, 1.05f), "Chain");
                At(chain, 0f, 268f, 704f, 44f);
                chain.type = Image.Type.Tiled;
                chain.pixelsPerUnitMultiplier = 32f / 44f;
                chain.rectTransform.localRotation = Quaternion.Euler(0f, 0f, s * 17f);
            }
            At(Ui.Img(root, UiSprites.SoftGlow(), Alpha(glow, 0.3f), "Aura"), 0f, 268f, 520f, 420f);
            At(Ui.Img(root, UiSprites.Dot(), Tone(stone, 0.95f), "LockRim"), 0f, 268f, 142f, 142f);
            At(Ui.Img(root, UiSprites.Dot(), new Color(0.12f, 0.09f, 0.17f, 1f), "LockDisc"), 0f, 268f, 122f, 122f);
            At(Ui.Icon(root, UiIcon.Lock, Color.Lerp(glow, Color.white, 0.3f), 62f), 0f, 270f, 62f, 62f);
            Image mist = Ui.Img(root, TowerArt.Cloud(), Alpha(Prim.Hex(look.SkyLow), 0.55f), "Mist");
            At(mist, -40f, 10f, 900f, 190f);
            RectTransform box = Ui.Node(root, "Info");
            At(box, 0f, 116f, 600f, 124f);
            Ui.Stretch(Ui.Rounded(box, new Color(0.1f, 0.08f, 0.15f, 0.86f), 34f, "Back").rectTransform);
            Image motif = Ui.Img(box, TowerArt.Emblem(b), Alpha(glow, 0.8f), "Motif");
            Ui.Place(motif.rectTransform, new Vector2(0f, 0.5f), new Vector2(68f, 0f), new Vector2(78f, 78f));
            Text name = Ui.Fit(Ui.Label(box, th.Name + " · tầng " + (b * TowerConfig.BlockSize + 1) + "–" + (b + 1) * TowerConfig.BlockSize, 33, Color.white, TextAnchor.MiddleLeft, true), 20);
            Ui.Place(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(130f + 226f, 24f), new Vector2(452f, 46f));
            string boss = TowerFights.FoeNameFor(TowerBook.Get(b * TowerConfig.BlockSize), _allSpecies);
            Text why = Ui.Fit(Ui.Label(box, "Hạ " + boss + " (tầng " + b * TowerConfig.BlockSize + ") để mở", 25, Soft, TextAnchor.MiddleLeft), 15);
            Ui.Place(why.rectTransform, new Vector2(0f, 0.5f), new Vector2(130f + 226f, -26f), new Vector2(452f, 38f));
            int gate = b * TowerConfig.BlockSize;
            Image hit = Ui.Img(root, null, new Color(1f, 1f, 1f, 0f), "Hit");
            Ui.Stretch(hit.rectTransform);
            hit.raycastTarget = true;
            var btn = hit.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                if (_enterT >= 0f) return;
                Sfx.Play(SoundId.UiTap, 0.3f);
                Select(gate, true);   // chạm khối khóa: chỉ tới con trùm đang giữ cửa
            });
        }

        private void BuildRoof()
        {
            int top = _layout.Blocks - 1;
            Color stone = Prim.Hex(TowerLooks.Of(top).Stone), glow = Prim.Hex(TowerLooks.Of(top).Glow);
            float y = _layout.BlockY(top) + _layout.BlockH(top);
            RectTransform roof = Ui.Node(_content, "Roof");
            At(roof, TowerX, y + 300f, 760f, 600f);
            At(Ui.Img(roof, UiSprites.SoftGlow(), Alpha(glow, 0.4f), "Aura"), 0f, 260f, 1100f, 900f);
            At(Ui.Rounded(roof, Tone(stone, 0.6f), 14f, "Drum"), 0f, 70f, 520f, 170f);
            At(Ui.Img(roof, TowerArt.Roof(), Tone(Prim.Hex("#4B3A86"), 1f), "Cone"), 0f, 330f, 700f, 460f);
            At(Ui.Img(roof, TowerArt.RoofShade(), new Color(0.05f, 0.02f, 0.16f, 0.6f), "ConeShade"), 0f, 330f, 700f, 460f);
            At(Ui.Img(roof, UiSprites.SoftGlow(), Alpha(UiTheme.Accent, 0.7f), "TipGlow"), 0f, 566f, 260f, 260f);
            At(Ui.Icon(roof, UiIcon.Moon, UiTheme.Accent, 92f), 0f, 584f, 92f, 92f);
        }

        // ------------------------------------------------------------------ khung chọn + dấu "Bé ở đây"

        private void MarkSelected(int floor)
        {
            TowerFloor f = TowerBook.Get(floor);
            bool open = _layout.Open(f.Block);
            _sel.gameObject.SetActive(open);
            if (!open) return;
            At(_sel, TowerX, _layout.FloorY(floor) + 4f, Wall + 84f, TowerMapLayout.HeightOf(f.InBlock) - 10f);
            _selRing.color = floor == _tower.NextFloor ? UiTheme.Accent : new Color(1f, 1f, 1f, 0.85f);
        }

        private void BuildMarker()
        {
            _marker = Ui.Node(_content, "Marker");
            _marker.gameObject.AddComponent<Canvas>();   // canvas con: nhún mỗi frame không bắt cả cột tháp ghép lại lưới
            At(_marker, 0f, 0f, 220f, 60f);
            RectTransform bob = Ui.Node(_marker, "Bob");
            Ui.Stretch(bob);
            Ui.ShadowFor(bob, 28f, 0.4f, 8f);
            Ui.Stretch(Ui.Rounded(bob, UiTheme.Accent, 28f, "Pill").rectTransform);
            Image tail = Ui.Img(bob, null, UiTheme.Accent, "Tail");
            Ui.Place(tail.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(22f, 22f));
            tail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image paw = Ui.Icon(bob, UiIcon.Paw, UiTheme.InkDark, 36f);
            Ui.Place(paw.rectTransform, new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(36f, 36f));
            _markerText = Ui.Fit(Ui.Label(bob, "Bé ở đây", 28, UiTheme.InkDark, TextAnchor.MiddleLeft, true), 16);
            Ui.Stretch(_markerText.rectTransform, 58f, 2f, 12f, 2f);
            var b = bob.gameObject.AddComponent<UiBob>();
            b.Move = new Vector2(0f, 6f);
            b.Speed = 3.6f;
        }

        private static float MarkerY(TowerMapLayout l, int floor) => l.FloorY(floor) + TowerMapLayout.HeightOf((floor - 1) % TowerConfig.BlockSize + 1) * 0.5f - 6f;

        /// <summary>Đặt dấu bé ở tầng đang tới lượt; from &gt; 0 = leo từ tầng đó lên.</summary>
        private void PlaceMarker(int from)
        {
            int next = _tower.NextFloor;
            bool done = _tower.Cleared(next);   // qua hết 100 tầng
            _marker.gameObject.SetActive(!done);
            _markTo = MarkerY(_layout, next);
            _markFrom = from > 0 ? MarkerY(_layout, from) : _markTo;
            _climbT = from > 0 ? 0f : 1f;
            _marker.anchoredPosition = new Vector2(TowerX - 188f, _markFrom);
            if (from > 0) _markerText.text = "Lên tầng " + next + "!";
        }

        private void TickMarker(float dt)
        {
            if (_climbT >= 1f) return;
            bool wait = _climbT <= 0f;
            _climbT = Mathf.Min(1f, _climbT + dt / 1.1f);
            if (wait) Sfx.Play(SoundId.Boing, 0.5f);
            float k = Mathf.SmoothStep(0f, 1f, _climbT);
            _marker.anchoredPosition = new Vector2(TowerX - 188f - 150f * Mathf.Sin(k * Mathf.PI), Mathf.Lerp(_markFrom, _markTo, k) + 26f * Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3f)));
            if (_climbT < 1f) return;
            _markerText.text = "Bé ở đây";
            Sfx.Play(SoundId.Chime, 0.6f);
            Burst(new Vector2(TowerX, _layout.FloorY(_tower.NextFloor)));
        }

        /// <summary>Sao bung ra quanh cửa tầng vừa mở.</summary>
        private void Burst(Vector2 at)
        {
            RectTransform root = Ui.Node(_content, "Burst");
            Ui.Place(root, new Vector2(0.5f, 0f), at, new Vector2(10f, 10f));
            var fx = root.gameObject.AddComponent<UiBurst>();
            fx.Color = UiTheme.Accent;
        }
    }

    /// <summary>1 chùm sao bay tỏa ra rồi tắt (UI), tự hủy.</summary>
    public sealed class UiBurst : MonoBehaviour
    {
        public Color Color = Color.white;
        public int Count = 14;
        public float Radius = 330f, Life = 0.8f;
        private Image[] _p;
        private Image _ring;
        private float _t;

        private void Start()
        {
            _ring = Ui.Img(transform, UiSprites.Ring(6), Color, "Ring");
            _p = new Image[Count];
            for (int i = 0; i < Count; i++) _p[i] = Ui.Icon(transform, i % 3 == 0 ? UiIcon.Sparkle : UiIcon.Star, Color, 40f);
            Paint();
        }

        private void Update()
        {
            _t += Mathf.Min(0.05f, Time.unscaledDeltaTime);
            if (_t >= Life)
            {
                Destroy(gameObject);
                return;
            }
            if (_p != null) Paint();
        }

        private void Paint()
        {
            float k = Mathf.Clamp01(_t / Life), go = 1f - (1f - k) * (1f - k) * (1f - k), a = 1f - k * k;
            _ring.rectTransform.sizeDelta = Vector2.one * (Radius * 2f * go);
            _ring.color = new Color(Color.r, Color.g, Color.b, a * 0.7f);
            for (int i = 0; i < _p.Length; i++)
            {
                float ang = Mathf.PI * 2f * i / _p.Length + 0.3f * Mathf.Sin(i * 2.7f), r = Radius * go * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(i * 1.9f)));
                _p[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r - 90f * k * k);
                _p[i].rectTransform.localScale = Vector3.one * (1.1f - 0.7f * k);
                _p[i].color = new Color(Color.r, Color.g, Color.b, a);
            }
        }
    }
}
