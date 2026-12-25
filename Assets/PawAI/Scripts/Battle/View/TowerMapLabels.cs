using System.Collections.Generic;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;
using UnityEngine.UI;
using NVec2 = System.Numerics.Vector2;
using NVec3 = System.Numerics.Vector3;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Nhãn nhỏ bám theo từng bệ tầng của tháp 3D: tầng đã qua = sao, tầng đang tới lượt = viên vàng, tầng khóa = hệ đối thủ + thưởng (mờ hơn), trùm = viên đỏ + rương.
    /// Kèm mũi tên nhún trên đầu đối thủ của tầng đang tới lượt, tên bé trên đầu bé mình và dòng mừng khi vừa qua tầng (tự tan, không chặn màn).
    /// Nhãn dùng lại (tối đa 8 cái), chỉ đổi ruột khi đổi tầng; nằm trong Canvas con nên di chuyển không bắt cả màn vẽ lại.
    /// </summary>
    public sealed partial class TowerMap
    {
        private sealed class FloorLabel
        {
            public int Floor;
            public bool Used;
            public RectTransform Root;
            public CanvasGroup Group;
            public Image Back, Rim, Disc, DiscIcon, MatchBack, MatchIcon, Skull, Coin, Bolt, Lock;
            public readonly Image[] Stars = new Image[3];
            public Text Number, Coins;
        }

        private RectTransform _labels, _marker, _petTag;
        private CanvasGroup _labelGroup, _markerGroup, _petGroup;
        private readonly List<FloorLabel> _pool = new List<FloorLabel>();

        private void BuildLabels(int order, string petName)
        {
            _labels = Ui.Node(_canvas.transform, "Labels");
            Ui.Stretch(_labels);
            _labels.SetSiblingIndex(order);
            _labels.gameObject.AddComponent<Canvas>();
            _labelGroup = _labels.gameObject.AddComponent<CanvasGroup>();

            _marker = Ui.Node(_labels, "Next");
            Ui.Place(_marker, Vector2.zero, Vector2.zero, new Vector2(60f, 60f));
            _markerGroup = _marker.gameObject.AddComponent<CanvasGroup>();
            Image glow = Ui.Img(_marker, UiSprites.SoftGlow(), Alpha(UiTheme.Accent, 0.55f), "Glow");
            Ui.Stretch(glow.rectTransform, -34f, -34f, -34f, -34f);
            Image rim = Ui.Icon(_marker, UiIcon.Down, new Color(0.16f, 0.09f, 0.05f, 0.85f), 74f, "Rim");
            Ui.Place(rim.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -1f), new Vector2(74f, 74f));
            Image arrow = Ui.Icon(_marker, UiIcon.Down, UiTheme.Accent, 58f, "Arrow");
            Ui.Place(arrow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(58f, 58f));

            if (string.IsNullOrEmpty(petName)) return;
            _petTag = Ui.Node(_labels, "Pet");
            float w = Mathf.Clamp(34f + petName.Length * 17f, 84f, 220f);
            Ui.Place(_petTag, Vector2.zero, Vector2.zero, new Vector2(w, 44f));
            _petGroup = _petTag.gameObject.AddComponent<CanvasGroup>();
            Ui.Stretch(Ui.Rounded(_petTag, Alpha(UiTheme.Wood, 0.78f), 22f, "Back").rectTransform);
            Text t = Ui.Fit(Ui.Label(_petTag, petName, 27, UiTheme.OnWood, TextAnchor.MiddleCenter, true), 15);
            Ui.Stretch(t.rectTransform, 12f, 1f, 12f, 1f);
        }

        private FloorLabel NewLabel()
        {
            var l = new FloorLabel { Root = Ui.Node(_labels, "Floor") };
            Ui.Place(l.Root, Vector2.zero, Vector2.zero, new Vector2(160f, 52f));
            l.Group = l.Root.gameObject.AddComponent<CanvasGroup>();
            l.Rim = Ui.Rounded(l.Root, UiTheme.Accent, 28f, "Rim");
            Ui.Stretch(l.Rim.rectTransform, -3f, -3f, -3f, -3f);
            l.Back = Ui.Rounded(l.Root, UiTheme.Wood, 26f, "Back");
            Ui.Stretch(l.Back.rectTransform);
            l.Number = Ui.Fit(Ui.Label(l.Root, "", 30, UiTheme.OnWood, TextAnchor.MiddleCenter, true), 16);
            for (int i = 0; i < 3; i++) l.Stars[i] = Ui.Icon(l.Root, UiIcon.Star, UiTheme.Accent, 36f, "Star" + i);
            l.Lock = Ui.Icon(l.Root, UiIcon.Lock, new Color(1f, 1f, 1f, 0.75f), 28f, "Lock");
            l.Skull = Ui.Icon(l.Root, UiIcon.Skull, Color.white, 38f, "Skull");
            l.Disc = Ui.Img(l.Root, UiSprites.Dot(), Color.white, "Element");
            l.DiscIcon = Ui.Icon(l.Disc.rectTransform, UiIcon.Paw, Color.white, 28f);
            Ui.Place(l.DiscIcon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f));
            l.MatchBack = Ui.Img(l.Disc.rectTransform, UiSprites.Dot(), Good, "Match");
            Ui.Place(l.MatchBack.rectTransform, new Vector2(1f, 0f), new Vector2(-2f, 3f), new Vector2(23f, 23f));
            l.MatchIcon = Ui.Icon(l.MatchBack.rectTransform, UiIcon.Up, Color.white, 15f);
            Ui.Place(l.MatchIcon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(15f, 15f));
            l.Bolt = Ui.Icon(l.Root, UiIcon.Bolt, TrialColor, 30f, "Trial");
            l.Coin = Ui.Icon(l.Root, UiIcon.Coin, UiTheme.Accent, 32f, "Coin");
            l.Coins = Ui.Fit(Ui.Label(l.Root, "", 28, UiTheme.OnWood, TextAnchor.MiddleLeft, true), 15);
            _pool.Add(l);
            return l;
        }

        /// <summary>Đổ ruột nhãn cho 1 tầng, xếp từ trái qua rồi co viên lại vừa đủ.</summary>
        private void FillLabel(FloorLabel l, int floor)
        {
            l.Floor = floor;
            TowerNodeInfo n = TowerMapModel.Node(_tower, floor, _mine);
            bool boss = n.Floor.Boss, gold = n.Current;
            Color ink = gold ? UiTheme.InkDark : Color.white;
            float x = 14f;
            void Put(Graphic g, bool on, float w, float h, float gap)
            {
                g.gameObject.SetActive(on);
                if (!on) return;
                Ui.Place(g.rectTransform, new Vector2(0f, 0.5f), new Vector2(x + w * 0.5f, 0f), new Vector2(w, h));
                x += w + gap;
            }

            l.Number.text = floor.ToString();   // cảnh 3D đã có khiên số trên bệ; chỉ hiện khi máy không dựng được tháp
            l.Number.color = ink;
            Put(l.Number, _world == null, floor > 99 ? 58f : 42f, 44f, 8f);
            Put(l.Lock, n.Locked && !boss, 27f, 27f, 7f);
            for (int i = 0; i < 3; i++)
            {
                l.Stars[i].color = i < n.Stars ? UiTheme.Accent : new Color(1f, 1f, 1f, 0.2f);
                Put(l.Stars[i], n.Cleared, 35f, 35f, i < 2 ? 1f : 0f);
            }
            l.Skull.color = gold ? Prim.Hex("#8E1D38") : Color.white;
            Put(l.Skull, boss && !n.Cleared, 38f, 38f, 8f);

            BattleElement e = n.Floor.Monster ? n.Weak : n.Element;   // quái: hệ nó sợ
            bool el = e != BattleElement.None;
            Color main = el ? UiTheme.Main(BattleUi.StyleOf(e)) : Prim.Hex("#6A6484");
            l.Disc.color = n.Floor.Monster ? Prim.Hex("#5B3F63") : main;
            l.DiscIcon.sprite = UiIcons.Get(n.Floor.Monster || !el ? UiIcon.Paw : BattleUi.IconOf(e));
            l.MatchBack.gameObject.SetActive(n.Match != 0);
            l.MatchBack.color = n.Match > 0 ? Prim.Hex("#2FA866") : Prim.Hex("#D8435A");
            l.MatchIcon.sprite = UiIcons.Get(n.Match > 0 ? UiIcon.Up : UiIcon.Down);
            Put(l.Disc, !n.Cleared && (el || n.Floor.Monster), 42f, 42f, 11f);
            Put(l.Bolt, !n.Cleared && n.Floor.Trial != TowerTrial.None, 28f, 28f, 7f);
            l.Bolt.color = gold ? Prim.Hex("#1E6F66") : TrialColor;
            l.Coin.sprite = UiIcons.Get(boss ? UiIcon.Chest : UiIcon.Coin);
            l.Coin.color = gold ? UiTheme.InkDark : UiTheme.Accent;
            Put(l.Coin, !n.Cleared, 32f, 32f, 5f);
            l.Coins.text = "+" + (n.Coins + n.ChestCoins);
            l.Coins.color = ink;
            Put(l.Coins, !n.Cleared, 14f + 15.5f * l.Coins.text.Length, 44f, 0f);

            l.Root.sizeDelta = new Vector2(x + 14f, n.Cleared ? 46f : 52f);
            l.Rim.gameObject.SetActive(gold || boss && !n.Cleared);
            l.Rim.color = gold ? new Color(1f, 0.95f, 0.8f, 0.9f) : Danger;
            l.Back.color = gold ? UiTheme.Accent : boss && !n.Cleared ? Prim.Hex("#7A1F38") : Alpha(UiTheme.Wood, n.Cleared ? 0.62f : 0.8f);
        }

        private FloorLabel LabelFor(int floor)
        {
            FloorLabel free = null;
            foreach (FloorLabel l in _pool)
            {
                if (l.Floor == floor) return l;
                if (!l.Used && (free == null || Mathf.Abs(l.Floor - _at) > Mathf.Abs(free.Floor - _at))) free = l;   // lấy nhãn của tầng ở xa nhất
            }
            if (free == null || _pool.Count < 8 && Mathf.Abs(free.Floor - _at) < 5f) free = NewLabel();
            FillLabel(free, floor);
            return free;
        }

        private static Vector2 OnCanvas(NVec2 uv) => new Vector2(uv.X * ViewW, uv.Y * ViewH);

        /// <summary>Đặt mọi nhãn theo máy quay của khung hình này.</summary>
        private void PlaceLabels(in TowerCam cam, float dt)
        {
            foreach (FloorLabel l in _pool) l.Used = false;
            int mid = Mathf.RoundToInt(_at);
            float low = SafeBottom + Edge + SheetH + 30f, high = ViewH - SafeTop - Edge - HeadH - 30f, right = ViewW - Edge - 96f;   // khoảng trống giữa 2 thẻ kính, trái thanh nhảy khối
            for (int f = Mathf.Max(1, mid - 3); f <= Mathf.Min(TowerConfig.Floors, mid + 3); f++)
            {
                float face = TowerSpireMath.Facing(f, _at) * (1f - Mathf.Clamp01((Mathf.Abs(f - _at) - 2f) / 0.5f));
                bool boss = TowerSpireMath.IsBoss(f);
                NVec3 lip = TowerSpireMath.Spot(f) + TowerSpireMath.Dir(TowerSpireMath.Angle(f)) * (boss ? 1.2f : 0.74f) - new NVec3(0f, boss ? 1.12f : 0.94f, 0f);
                if (face < 0.05f || !cam.Project(lip, out NVec2 uv, out _)) continue;
                Vector2 at = OnCanvas(uv);
                face *= Mathf.Clamp01((at.y - low) / 40f) * Mathf.Clamp01((high - at.y) / 40f);
                if (face < 0.05f) continue;
                FloorLabel l = LabelFor(f);
                l.Used = true;
                float near = 1f - Mathf.Clamp01(Mathf.Abs(f - _at)), k = Mathf.Lerp(0.8f, 1.06f, near), half = l.Root.sizeDelta.x * 0.5f * k + 8f;
                at.x = Mathf.Clamp(at.x, half, Mathf.Max(half, right - half));
                l.Root.anchoredPosition = at;
                l.Root.localScale = Vector3.one * k;
                l.Group.alpha = face * (_tower.IsUnlocked(f) ? 1f : Mathf.Lerp(0.78f, 1f, near));
            }
            foreach (FloorLabel l in _pool)
                if (l.Root.gameObject.activeSelf != l.Used) l.Root.gameObject.SetActive(l.Used);

            bool climbing = _climb > 0 || _world != null && _world.Climbing;
            float intro = Mathf.Clamp01(_introT * 2.5f - 0.6f), leave = _enterT < 0f ? 1f : 1f - Mathf.Clamp01(_enterT / EnterTime * 3f);
            _labelGroup.alpha = intro * leave;
            bool all = _tower.Cleared(TowerConfig.Floors);
            Follow(_marker, _markerGroup, cam, all || climbing ? 0 : _tower.NextFloor, 0.42f, 9f * Mathf.Abs(Mathf.Sin(_clock * 3.4f)));
            if (_petTag != null) Follow(_petTag, _petGroup, cam, climbing ? 0 : -1, 0.16f, 0f);
        }

        /// <summary>Gắn 1 nhãn trên đầu nhân vật của tầng `floor` (-1 = bé mình, 0 = ẩn).</summary>
        private void Follow(RectTransform rt, CanvasGroup g, in TowerCam cam, int floor, float above, float bob)
        {
            NVec2 uv = default;
            float show = 0f;
            int at = floor < 0 ? _tower.Highest : floor;
            if (floor != 0 && _world != null && _world.HeadOf(floor, out NVec3 head) && cam.Project(head + new NVec3(0f, above, 0f), out uv, out _))
                show = TowerSpireMath.Facing(at, _at);
            if (rt.gameObject.activeSelf != show > 0.05f) rt.gameObject.SetActive(show > 0.05f);
            if (show <= 0.05f) return;
            rt.anchoredPosition = OnCanvas(uv) + new Vector2(0f, bob);
            g.alpha = show;
        }

        // ------------------------------------------------------------------ mừng lên tầng

        /// <summary>Dòng mừng "QUA TẦNG N" + sao vừa đạt, nảy ra dưới thanh trên rồi tự tan; không nhận chạm.</summary>
        private void Praise(int floor)
        {
            bool top = floor >= TowerConfig.Floors, boss = TowerSpireMath.IsBoss(floor);
            RectTransform box = Ui.Node(_safe, "Praise");
            Ui.Place(box, new Vector2(0.5f, 1f), new Vector2(ViewW * (FocusU - 0.5f), -Edge - HeadH - 118f), new Vector2(620f, 168f));
            box.gameObject.AddComponent<TowerMapPraise>();
            Image glow = Ui.Img(box, UiSprites.SoftGlow(), Alpha(UiTheme.Accent, 0.42f), "Glow");
            Ui.Stretch(glow.rectTransform, -110f, -80f, -110f, -80f);
            Ui.ShadowFor(box, 44f, 0.35f, 10f);
            Ui.Stretch(Ui.Rounded(box, UiTheme.Accent, 46f, "Rim").rectTransform, -3f, -3f, -3f, -3f);
            Ui.Stretch(Ui.Rounded(box, Alpha(UiTheme.Wood, 1f), 43f, "Back").rectTransform);
            string text = top ? "LÊN ĐỈNH THÁP!" : boss ? "HẠ TRÙM TẦNG " + floor + "!" : "QUA TẦNG " + floor + "!";
            Text t = Ui.Fit(Ui.Label(box, text, 60, UiTheme.Accent, TextAnchor.MiddleCenter, true), 30);
            Ui.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(560f, 78f));
            int stars = _tower.StarsOf(floor);
            for (int i = 0; i < 3; i++)
            {
                RectTransform s = Ui.Node(box, "Star" + i);
                Ui.Place(s, new Vector2(0.5f, 0f), new Vector2((i - 1) * 68f, 46f), new Vector2(62f, 62f));
                Ui.Stretch(Ui.Icon(s, UiIcon.Star, i < stars ? UiTheme.Accent : new Color(1f, 1f, 1f, 0.16f), 62f).rectTransform);
                var pop = s.gameObject.AddComponent<UiPop>();
                pop.Delay = 0.35f + 0.16f * i;
                pop.From = i < stars ? 2.2f : 1f;
                pop.Duration = 0.3f;
            }
        }
    }

    /// <summary>Dòng mừng của bản đồ tháp: nảy ra, đứng yên 1 lúc rồi bay lên tan mất.</summary>
    public sealed class TowerMapPraise : MonoBehaviour
    {
        private CanvasGroup _g;
        private float _t;
        private Vector2 _home;

        private void Awake()
        {
            _g = gameObject.AddComponent<CanvasGroup>();
            _g.blocksRaycasts = false;
            _g.interactable = false;
            _g.alpha = 0f;
        }

        private void Start() => _home = ((RectTransform)transform).anchoredPosition;

        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(_t / 0.34f), away = Mathf.Clamp01((_t - 2.5f) / 0.45f);
            transform.localScale = Vector3.one * (0.6f + 0.4f * UiPop.EaseOutBack(k));
            ((RectTransform)transform).anchoredPosition = _home + new Vector2(0f, 70f * away * away);
            _g.alpha = Mathf.Clamp01(k * 2.4f) * (1f - away);
            if (away >= 1f) Destroy(gameObject);
        }
    }
}
