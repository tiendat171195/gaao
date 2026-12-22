using System;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Bản đồ Tháp Bóng Đêm (GDD G53, G63; màn DỌC): 1 cột tháp đá cuộn dọc từ chân tháp lên chóp, trời + dãy bóng cảnh nền đổi theo khối 10 tầng.
    ///  * Mỗi tầng là 1 cửa vòm trên tường tháp: đã qua = cửa sáng đèn + sao, tầng đang tới lượt = khung vàng + "Bé ở đây", khóa = song sắt + ổ khóa;
    ///    tinh nhuệ / thử thách có nhãn riêng, tầng trùm là cổng lớn có cờ và rương. Cửa nào cũng hiện hệ đối thủ + thưởng.
    ///  * Thanh kính trên: tầng cao nhất, tổng sao, danh hiệu, tiến độ rương của khối đang xem. Thanh dọc bên phải: nhảy nhanh 10 khối.
    ///  * Thẻ kính dưới: chi tiết tầng đang chọn + nút đánh. Không có hộp thoại nào chặn màn.
    /// File này: mở / đóng, cuộn, thanh trên, thanh nhảy khối. Cột tháp ở TowerMapTower, thẻ tầng ở TowerMapSheet, trời ở TowerMapSky.
    /// </summary>
    public sealed partial class TowerMap : MonoBehaviour
    {
        private const float HeadH = 312f, SheetH = 632f, Edge = 16f;

        /// <summary>Tâm cột tháp lệch trái 1 chút, chừa chỗ cho thanh nhảy khối bên phải.</summary>
        private const float TowerX = -52f;

        private static readonly Color Soft = UiTheme.InkSoft;
        private static readonly Color Danger = Prim.Hex("#FF6B7D"), Good = Prim.Hex("#7CE39A"), EliteColor = Prim.Hex("#B79BFF"), TrialColor = Prim.Hex("#6FE0D2");

        private Canvas _canvas;
        private RectTransform _safe, _view, _content;
        private ScrollRect _scroll;
        private TowerService _tower;
        private TowerMapLayout _layout;
        private float _myPower;
        private BattleElement _mine;
        private bool _allSpecies;
        private Action<int> _onFight;
        private Action _onClose;
        private int _selected, _seenBlock = -1;
        private float _goal = float.NaN;   // đang tự cuộn tới đây (NaN = không)

        // vào trận: phóng vào cửa rồi mới gọi onFight
        private float _enterT = -1f;
        private int _enterFloor;
        private Image _flash;

        /// <summary>Tầng kế của lần mở trước (cùng phiên chơi): lần này cao hơn thì cho bé leo lên tầng mới.</summary>
        private static int _lastNext;

        /// <summary>Mở bản đồ. onFight(tầng) = bấm Đánh, onClose = đóng (X). focus = tầng chọn sẵn.</summary>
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
            map._layout = new TowerMapLayout(b => TowerMapModel.BlockOpen(tower, b), TowerBook.Themes.Count);
            map._safe = Ui.Canvas("TowerCanvas", 47, out map._canvas, go.transform);
            int next = tower.NextFloor;
            int climbFrom = _lastNext > 0 && next == _lastNext + 1 ? _lastNext : 0;   // vừa thắng tầng mới: bé leo từ tầng cũ lên
            _lastNext = next;
            if (climbFrom > 0 && (focus < 1 || focus == climbFrom)) focus = next;
            map.Build(Mathf.Clamp(focus >= 1 ? focus : next, 1, TowerConfig.Floors), climbFrom);
            return map;
        }

        public void Close()
        {
            _onFight = null;
            if (this != null && gameObject != null) Destroy(gameObject);
        }

        private void Build(int focus, int climbFrom)
        {
            BuildSky();
            BuildScroll();
            BuildHead();
            BuildRail();
            BuildSheet();
            _flash = Ui.Img(_canvas.transform, null, new Color(1f, 0.93f, 0.72f, 0f), "Flash");
            Ui.Stretch(_flash.rectTransform);
            SetScroll(ScrollOf(climbFrom > 0 ? climbFrom : focus));
            RefreshBlocks();
            PlaceMarker(climbFrom);
            SeeBlock(_layout.BlockAt(Scroll + FocusFromBottom), true);
            Select(focus, climbFrom > 0);
        }

        // ------------------------------------------------------------------ cuộn

        /// <summary>Cỡ canvas theo khung 1080 × 1920 (cùng luật UiAspect) — tính thẳng từ màn hình, không đợi canvas cập nhật.</summary>
        private static float UnitScale
        {
            get
            {
                float w = Mathf.Max(1f, Screen.width), h = Mathf.Max(1f, Screen.height);
                return w / h > 0.6f ? h / 1920f : w / 1080f;
            }
        }

        private static float ViewH => Screen.height / UnitScale;
        private static float ViewW => Screen.width / UnitScale;

        /// <summary>Bề ngang thanh trên + thẻ dưới: gần hết màn điện thoại, máy tính bảng thì không kéo dài thêm.</summary>
        private static float PanelW => Mathf.Min(1048f, ViewW - Edge * 2f);
        private static float SafeBottom => Mathf.Max(0f, Screen.safeArea.y) / UnitScale;
        private static float SafeTop => Mathf.Max(0f, Screen.height - Screen.safeArea.yMax) / UnitScale;

        /// <summary>Tầng đang xem nằm cao bao nhiêu tính từ đáy màn: hơi thấp hơn giữa khoảng trống giữa thẻ dưới và thanh trên, để thấy tầng phía trên.</summary>
        private static float FocusFromBottom
        {
            get
            {
                float lo = SafeBottom + Edge + SheetH, hi = ViewH - SafeTop - Edge - HeadH;
                return Mathf.Lerp(lo, hi, 0.4f);
            }
        }

        private float ScrollOf(int floor) => _layout.ScrollTo(_layout.FloorY(floor), ViewH, FocusFromBottom);

        private float Scroll => -_content.anchoredPosition.y;

        private void SetScroll(float s) => _content.anchoredPosition = new Vector2(0f, -Mathf.Clamp(s, 0f, Mathf.Max(0f, _layout.Total - ViewH)));

        private void BuildScroll()
        {
            Image view = Ui.Img(_canvas.transform, null, new Color(1f, 1f, 1f, 0f), "View");
            view.raycastTarget = true;
            _view = view.rectTransform;
            Ui.Stretch(_view);
            _view.SetSiblingIndex(1);   // sau trời, trước mọi thẻ kính
            _content = Ui.Node(_view, "Tower");
            _content.anchorMin = Vector2.zero;
            _content.anchorMax = new Vector2(1f, 0f);
            _content.pivot = new Vector2(0.5f, 0f);
            _content.sizeDelta = new Vector2(0f, _layout.Total);
            _scroll = view.gameObject.AddComponent<ScrollRect>();
            _scroll.content = _content;
            _scroll.viewport = _view;
            _scroll.horizontal = false;
            _scroll.vertical = true;
            _scroll.movementType = ScrollRect.MovementType.Elastic;
            _scroll.scrollSensitivity = 40f;
            BuildTower();
        }

        private void GlideTo(int floor) => _goal = ScrollOf(floor);

        private void Update()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            if (_enterT >= 0f)
            {
                Enter(dt);
                return;
            }
            if (!float.IsNaN(_goal))
            {
                if (Input.touchCount > 0 || Input.GetMouseButton(0)) _goal = float.NaN;   // người chơi tự kéo: thôi tự cuộn
                else
                {
                    _scroll.velocity = Vector2.zero;
                    float s = Mathf.Lerp(Scroll, _goal, 1f - Mathf.Exp(-dt * 8f));
                    if (Mathf.Abs(s - _goal) < 1f)
                    {
                        s = _goal;
                        _goal = float.NaN;
                    }
                    SetScroll(s);
                }
            }
            RefreshBlocks();
            SeeBlock(_layout.BlockAt(Scroll + FocusFromBottom), false);
            TickMarker(dt);
            TickBack();
            TickSky(dt);
        }

        // ------------------------------------------------------------------ vào trận

        private void Fight(int floor)
        {
            if (_enterT >= 0f || !_tower.CanStart(floor, out _)) return;
            _enterFloor = floor;
            _enterT = 0f;
            _goal = float.NaN;
            float y = Mathf.Clamp01((_layout.FloorY(floor) - Scroll) / Mathf.Max(1f, ViewH));
            _view.pivot = new Vector2(0.5f + TowerX / 1080f, y);   // phóng to quanh cửa tầng đang đánh
            Sfx.Play(SoundId.WhooshHeavy, 0.6f);
        }

        /// <summary>0,4 giây: phóng vào cửa tầng + chớp vàng, rồi vào trận.</summary>
        private void Enter(float dt)
        {
            _enterT += dt;
            float k = Mathf.Clamp01(_enterT / 0.4f);
            _view.localScale = Vector3.one * (1f + 1.1f * k * k);
            _flash.color = new Color(1f, 0.93f, 0.72f, k * k * k);
            if (k < 1f) return;
            _enterT = -1f;
            Action<int> go = _onFight;
            _onFight = null;
            go?.Invoke(_enterFloor);
        }

        // ------------------------------------------------------------------ thanh trên

        private Image _headIcon, _headIconBack;
        private Text _headName, _headRule, _headStars, _starChestText, _bossChestText;
        private Image _starChest, _bossChest;
        private UiBar _headBar;

        /// <summary>Kính tối bo góc của mọi thẻ trong bản đồ (HUD kiểu B): gần đặc để chữ trên tháp phía sau không lộ qua, mép trên có vạch sáng.</summary>
        private static Image Glass(RectTransform parent, string name)
        {
            Ui.ShadowFor(parent, 40f, 0.4f, 8f);
            Ui.Stretch(Ui.Rounded(parent, new Color(1f, 1f, 1f, 0.13f), 40f, "Rim").rectTransform);
            Color c = UiTheme.Paper;
            Image back = Ui.Rounded(parent, new Color(c.r * 0.92f, c.g * 0.92f, c.b * 0.95f, 0.985f), 38f, name);
            Ui.Stretch(back.rectTransform, 2f, 2f, 2f, 2f);
            back.raycastTarget = true;
            return back;
        }

        private void BuildHead()
        {
            RectTransform head = Ui.Node(_safe, "Head");
            Ui.Place(head, new Vector2(0.5f, 1f), new Vector2(0f, -Edge - HeadH * 0.5f), new Vector2(PanelW, HeadH));
            Glass(head, "Back");
            var tl = new Vector2(0f, 1f);
            Text title = Ui.Fit(Ui.Label(head, "THÁP BÓNG ĐÊM", 50, Color.white, TextAnchor.MiddleLeft, true), 26);
            Ui.Place(title.rectTransform, tl, new Vector2(36f + 330f, -52f), new Vector2(660f, 64f));
            Button x = Ui.IconButton(head, UiIcon.Close, UiStyle.Light, 88f, "Close");
            Ui.Place((RectTransform)x.transform, Vector2.one, new Vector2(-66f, -62f), new Vector2(88f, 94f));
            x.onClick.AddListener(() => _onClose?.Invoke());

            float cx = 36f;
            HeadChip(head, UiIcon.Tower, "Cao nhất: " + (_tower.Highest > 0 ? "tầng " + _tower.Highest : "chưa leo"), 292f, ref cx);
            HeadChip(head, UiIcon.Star, _tower.TotalStars + "/" + TowerConfig.Floors * 3, 184f, ref cx);
            string worn = _tower.Title;
            HeadChip(head, UiIcon.Crown, string.IsNullOrEmpty(worn) ? "Chưa có danh hiệu" : worn, 384f, ref cx);

            Image line = Ui.Rounded(head, UiTheme.Line, 2f, "Line");
            Ui.Place(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -178f), new Vector2(PanelW - 72f, 3f));

            // khối đang xem: biểu tượng chủ đề, tên, luật bãi, sao + 2 rương
            _headIconBack = Ui.Rounded(head, Color.white, 30f, "ThemeBack");
            Ui.Place(_headIconBack.rectTransform, tl, new Vector2(36f + 48f, -246f), new Vector2(96f, 96f));
            _headIcon = Ui.Img(_headIconBack.rectTransform, null, Color.white, "Theme");
            Ui.Stretch(_headIcon.rectTransform, 12f, 12f, 12f, 12f);
            float nw = PanelW - 152f - 36f - 158f - 238f - 12f - 16f;
            _headName = Ui.Fit(Ui.Label(head, "", 38, Color.white, TextAnchor.MiddleLeft, true), 22);
            Ui.Place(_headName.rectTransform, tl, new Vector2(152f + nw * 0.5f, -224f), new Vector2(nw, 48f));
            _headRule = Ui.Fit(Ui.Label(head, "", 25, Soft, TextAnchor.MiddleLeft), 16);
            Ui.Place(_headRule.rectTransform, tl, new Vector2(152f + nw * 0.5f, -268f), new Vector2(nw, 38f));

            // 2 ô rương: rương sao (đủ 24 sao của khối, có thanh tiến độ) + rương trùm
            RectTransform star = HeadCell(head, -36f - 158f - 12f - 238f * 0.5f, 238f, UiIcon.Star, out _starChest, out _starChestText);
            _headStars = Ui.Fit(Ui.Label(star, "", 25, Color.white, TextAnchor.MiddleLeft, true), 15);
            Ui.Place(_headStars.rectTransform, new Vector2(0f, 1f), new Vector2(82f + 40f, -30f), new Vector2(80f, 36f));
            Ui.Place(_starChestText.rectTransform, Vector2.one, new Vector2(-14f - 36f, -30f), new Vector2(72f, 36f));
            _headBar = Ui.Bar(star, new Vector2(140f, 18f), UiTheme.Accent, new Color(0f, 0f, 0f, 0.4f), false, "Stars");
            Ui.Place((RectTransform)_headBar.transform, new Vector2(0f, 0f), new Vector2(82f + 70f, 26f), new Vector2(140f, 18f));
            RectTransform boss = HeadCell(head, -36f - 158f * 0.5f, 158f, UiIcon.Skull, out _bossChest, out _bossChestText);
            Text cap = Ui.Label(boss, "Trùm", 23, Soft, TextAnchor.MiddleLeft);
            Ui.Place(cap.rectTransform, new Vector2(0f, 1f), new Vector2(82f + 36f, -28f), new Vector2(72f, 34f));
            Ui.Place(_bossChestText.rectTransform, new Vector2(0f, 0f), new Vector2(82f + 36f, 28f), new Vector2(72f, 38f));
            _bossChestText.alignment = TextAnchor.MiddleLeft;
        }

        private static RectTransform HeadCell(RectTransform head, float x, float w, UiIcon mark, out Image chest, out Text coins)
        {
            Image cell = Ui.Rounded(head, UiTheme.PaperDeep, 26f, "Chest" + mark);
            Ui.Place(cell.rectTransform, Vector2.one, new Vector2(x, -246f), new Vector2(w, 96f));
            chest = Ui.Icon(cell.rectTransform, UiIcon.Chest, UiTheme.Accent, 54f, "Chest");
            Ui.Place(chest.rectTransform, new Vector2(0f, 0.5f), new Vector2(42f, -9f), new Vector2(54f, 54f));
            Image m = Ui.Icon(cell.rectTransform, mark, Color.white, 26f, "Mark");
            Ui.Place(m.rectTransform, new Vector2(0f, 1f), new Vector2(42f, -19f), new Vector2(26f, 26f));
            coins = Ui.Fit(Ui.Label(cell.rectTransform, "", 28, Color.white, TextAnchor.MiddleRight, true), 15);
            return cell.rectTransform;
        }

        private static void HeadChip(RectTransform head, UiIcon icon, string text, float w, ref float x)
        {
            Image back = Ui.Rounded(head, UiTheme.PaperDeep, 28f, "Chip");
            Ui.Place(back.rectTransform, new Vector2(0f, 1f), new Vector2(x + w * 0.5f, -130f), new Vector2(w, 56f));
            Image ic = Ui.Icon(back.rectTransform, icon, UiTheme.Accent, 36f);
            Ui.Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(34f, 0f), new Vector2(36f, 36f));
            Text t = Ui.Fit(Ui.Label(back.rectTransform, text, 26, Color.white, TextAnchor.MiddleLeft, true), 15);
            Ui.Stretch(t.rectTransform, 60f, 2f, 14f, 2f);
            x += w + 14f;
        }

        /// <summary>Khối đang ở giữa màn đổi: cập nhật thanh trên, thanh nhảy khối, màu trời.</summary>
        private void SeeBlock(int block, bool instant)
        {
            if (block == _seenBlock) return;
            _seenBlock = block;
            TowerTheme th = TowerBook.Themes[block];
            TowerLook look = TowerLooks.Of(block);
            bool open = _layout.Open(block);
            Color glow = Prim.Hex(look.Glow);
            _headIconBack.color = Tone(Prim.Hex(look.Near), 1.15f);
            _headIcon.sprite = TowerArt.Emblem(block);
            _headIcon.color = open ? glow : new Color(1f, 1f, 1f, 0.35f);
            _headName.text = th.Name;
            _headRule.text = "Tầng " + (block * TowerConfig.BlockSize + 1) + "–" + (block + 1) * TowerConfig.BlockSize + " · " + th.HazardName;
            int stars = _tower.BlockStars(block), need = _tower.Config.StarChestNeed;
            _headStars.text = stars + "/" + need;
            _headBar.Set(stars / (float)need, instant);
            Chest(_starChest, _starChestText, _tower.StarChestTaken(block), _tower.StarChestCoins(block));
            Chest(_bossChest, _bossChestText, _tower.BossChestTaken(block), _tower.BossChestCoins(block));
            PaintRail();
            PaintSky(block, instant);
        }

        private static void Chest(Image icon, Text text, bool taken, int coins)
        {
            icon.color = taken ? new Color(1f, 1f, 1f, 0.3f) : UiTheme.Accent;
            text.text = taken ? "đã mở" : "+" + coins;
            text.color = taken ? new Color(1f, 1f, 1f, 0.5f) : Color.white;
        }

        // ------------------------------------------------------------------ thanh nhảy khối

        private sealed class RailNode
        {
            public RectTransform Root;
            public Image Disc, Ring;
            public Text Label;
        }

        private RailNode[] _rail;

        private void BuildRail()
        {
            int n = _layout.Blocks;
            _rail = new RailNode[n];
            float h = ViewH - SafeTop - SafeBottom - HeadH - SheetH - Edge * 2f - 48f, step = Mathf.Min(100f, h / n);
            RectTransform rail = Ui.Node(_safe, "Rail");
            Ui.Place(rail, new Vector2(1f, 0f), new Vector2(-Edge - 44f, Edge + SheetH + 24f + h * 0.5f), new Vector2(88f, step * n + 16f));
            Image back = Ui.Rounded(rail, new Color(UiTheme.Paper.r, UiTheme.Paper.g, UiTheme.Paper.b, 0.72f), 44f, "Back");
            Ui.Stretch(back.rectTransform);
            back.raycastTarget = true;
            for (int b = 0; b < n; b++)
            {
                var r = new RailNode { Root = Ui.Node(rail, "Block" + b) };
                Ui.Place(r.Root, new Vector2(0.5f, 0f), new Vector2(0f, 8f + step * (b + 0.5f)), new Vector2(88f, step));
                Image hit = Ui.Img(r.Root, null, new Color(1f, 1f, 1f, 0f), "Hit");
                Ui.Stretch(hit.rectTransform);
                hit.raycastTarget = true;
                r.Disc = Ui.Img(r.Root, UiSprites.Dot(), Color.white, "Disc");
                Ui.Place(r.Disc.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f));
                Image track = Ui.Img(r.Root, UiSprites.Ring(12), new Color(0f, 0f, 0f, 0.35f), "Track");
                Ui.Place(track.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(68f, 68f));
                r.Ring = Ui.Img(r.Root, UiSprites.Ring(12), UiTheme.Accent, "Stars");   // vòng vàng đầy dần theo số sao của khối
                Ui.Place(r.Ring.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(68f, 68f));
                r.Ring.type = Image.Type.Filled;
                r.Ring.fillMethod = Image.FillMethod.Radial360;
                r.Ring.fillOrigin = 2;
                r.Ring.fillAmount = _tower.BlockStars(b) / (float)(TowerConfig.BlockSize * 3);
                if (_layout.Open(b))
                {
                    r.Label = Ui.Label(r.Root, (b + 1).ToString(), 30, Color.white, TextAnchor.MiddleCenter, true);
                    Ui.Place(r.Label.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 50f));
                }
                else
                {
                    Image lk = Ui.Icon(r.Root, UiIcon.Lock, new Color(1f, 1f, 1f, 0.55f), 28f);
                    Ui.Place(lk.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f));
                }
                int block = b;
                var btn = r.Root.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => JumpTo(block));
                _rail[b] = r;
            }
        }

        private void PaintRail()
        {
            for (int b = 0; b < _rail.Length; b++)
            {
                RailNode r = _rail[b];
                bool here = b == _seenBlock, open = _layout.Open(b);
                Color c = Prim.Hex(TowerLooks.Of(b).Near);
                r.Disc.color = here ? UiTheme.Accent : open ? Tone(c, 1.5f) : new Color(1f, 1f, 1f, 0.1f);
                if (r.Label != null) r.Label.color = here ? UiTheme.InkDark : Color.white;
                r.Root.localScale = Vector3.one * (here ? 1.12f : 1f);
            }
        }

        /// <summary>Nhảy tới 1 khối: khối có tầng đang tới lượt thì tới tầng đó, khối khác tới tầng đầu khối.</summary>
        private void JumpTo(int block)
        {
            if (_enterT >= 0f) return;
            Sfx.Play(SoundId.UiTap, 0.3f);
            int next = _tower.NextFloor, first = block * TowerConfig.BlockSize + 1;
            GlideTo((next - 1) / TowerConfig.BlockSize == block ? next : first);
        }

        // ------------------------------------------------------------------

        /// <summary>Sáng / tối 1 màu (nhân), giữ độ đục.</summary>
        private static Color Tone(Color c, float k, float a = 1f) => new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), a);

        private static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
