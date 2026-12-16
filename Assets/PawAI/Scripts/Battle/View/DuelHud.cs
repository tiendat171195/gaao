using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Giao diện trận 1vs1 (màn DỌC, không có nút chiêu — đánh bằng gesture):
    ///  * thẻ kính trên = đối thủ (huy hiệu hệ, tên, dòng phụ, máu có vệt hụt, Nộ), thẻ kính dưới = bé mình; đồng hồ giữa trên;
    ///  * hàng 4 "thẻ gesture" trên thẻ dưới: chạm = Vồ, vuốt tới = chiêu hệ, vuốt lùi = khiên hệ, vẽ vòng = Tuyệt chiêu — mỗi thẻ có vòng
    ///    hồi chiêu, khóa "mở khi lên …", nảy lên khi vừa hồi xong; thẻ Tuyệt chiêu cháy cam khi đầy Nộ;
    ///  * vệt sáng màu hệ chạy theo ngón tay; gesture nhận đúng thì vệt bung thành biểu tượng + tên chiêu, đang hồi thì vệt xám;
    ///    đang vẽ vòng thì vòng tiến độ quanh ngón tay;
    ///  * màn VS lúc vào trận, chữ lớn / gợi ý, thẻ cách chơi lần đầu, thẻ kết quả.
    /// Chỉ hiển thị, không có luật.
    /// </summary>
    public sealed class DuelHud : MonoBehaviour
    {
        private static readonly Color MyHp = Prim.Hex("#5BE08F");
        private static readonly Color FoeHp = Prim.Hex("#FF6B6B");
        private static readonly Color RageColor = Prim.Hex("#FF9F43");
        private const int TrailDots = 40;

        /// <summary>Thẻ gesture: 0 Vồ (chạm), 1 chiêu hệ (vuốt tới), 2 khiên hệ (vuốt lùi), 3 Tuyệt chiêu (vẽ vòng).</summary>
        private sealed class Chip
        {
            public RectTransform Root;
            public Image Back, Icon, Cooldown, Glow;
            public Text Name, How, Lock;
            public UiIcon Glyph;
            public bool Locked, Ready;
            public float Flash;
        }

        private sealed class Pop
        {
            public RectTransform Root;
            public Text Label;
            public Image Icon, Ring;
            public float T;
        }

        /// <summary>1 dòng thống kê ở thẻ kết quả: icon, tên, số của mình, số của đối thủ.</summary>
        public readonly struct Stat
        {
            public readonly UiIcon Icon;
            public readonly string Name, Mine, Foe;

            public Stat(UiIcon icon, string name, string mine, string foe)
            {
                Icon = icon;
                Name = name;
                Mine = mine;
                Foe = foe;
            }
        }

        private Canvas _canvas;
        private RectTransform _safe, _quit, _circle, _timerPill, _vsFoe, _vsMe;
        private Vector2 _vsFoeTo, _vsMeTo;
        private Image _lowHp, _matchTag;
        private Text _myHpText, _foeHpText, _matchText, _rageTag;
        private float _quitArm, _lowHpLevel, _timeLeft = 99f;
        private Image _circleFill;
        private UiBar _myHp, _foeHp, _myRage, _foeRage;
        private Image _myEl, _myElIcon, _foeEl, _foeElIcon, _hintBox;
        private Text _timer, _hint, _big, _foeSub;
        private BattleUi.Stick _stick;
        private readonly Chip[] _chips = new Chip[4];
        private readonly Image[] _trail = new Image[TrailDots];
        private readonly List<Pop> _pops = new List<Pop>();
        private GameObject _result, _howTo, _vs;
        private float _hintT, _bigT, _vsT;
        private bool _rageFull;

        public bool ResultShown => _result != null;
        public bool HowToOpen => _howTo != null;

        public static DuelHud Create(Transform parent, string myName, string foeName, string foeSub, Action onQuit)
        {
            var go = new GameObject("DuelUI");
            go.transform.SetParent(parent, false);
            var hud = go.AddComponent<DuelHud>();
            hud.Build(myName, foeName, foeSub, onQuit);
            return hud;
        }

        private void Build(string myName, string foeName, string foeSub, Action onQuit)
        {
            _safe = Ui.Canvas("DuelCanvas", 40, out _canvas, transform);
            for (int i = 0; i < TrailDots; i++)   // vệt ngón tay: dưới mọi thứ khác
            {
                Image d = Ui.Img(_canvas.transform, UiSprites.SoftGlow(), Color.clear, "Trail");
                d.rectTransform.anchorMin = d.rectTransform.anchorMax = Vector2.zero;
                d.raycastTarget = false;
                d.gameObject.SetActive(false);
                _trail[i] = d;
            }
            _stick = new BattleUi.Stick(_canvas);
            _stick.Set(false, Vector2.zero, Vector2.zero);
            _circle = Ui.Node(_canvas.transform, "Circle");
            _circle.anchorMin = _circle.anchorMax = Vector2.zero;
            _circle.sizeDelta = new Vector2(260f, 260f);
            Image track = Ui.Img(_circle, UiSprites.Ring(10), new Color(1f, 1f, 1f, 0.18f), "Track");
            Ui.Stretch(track.rectTransform);
            _circleFill = Ui.Img(_circle, UiSprites.Ring(10), RageColor, "Fill");
            Ui.Stretch(_circleFill.rectTransform);
            _circleFill.type = Image.Type.Filled;
            _circleFill.fillMethod = Image.FillMethod.Radial360;
            _circleFill.fillOrigin = 2;
            _circle.gameObject.SetActive(false);

            // ---- trên: đối thủ
            RectTransform top = BattleUi.Glass(_safe, "Foe", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -16f), 150f);
            _foeEl = BattleUi.Element(top, out _foeElIcon, new Vector2(0f, 0.5f), new Vector2(88f, 0f), BattleElement.None);
            Text fn = Ui.Fit(BattleUi.Outlined(top, foeName, 34, Color.white, TextAnchor.MiddleLeft, 2f), 20);
            Ui.Place(fn.rectTransform, new Vector2(0f, 1f), new Vector2(160f + 210f, -34f), new Vector2(420f, 44f));
            _foeSub = Ui.Fit(BattleUi.Outlined(top, foeSub ?? "", 24, Prim.Hex("#E8DDFF"), TextAnchor.MiddleLeft, 1.5f), 16);
            Ui.Place(_foeSub.rectTransform, new Vector2(0f, 1f), new Vector2(160f + 210f + 430f, -34f), new Vector2(420f, 40f));
            _foeHp = Ui.Bar(top, new Vector2(820f, 34f), FoeHp, new Color(0f, 0f, 0f, 0.4f), true, "FoeHp");
            Ui.Place((RectTransform)_foeHp.transform, new Vector2(0f, 1f), new Vector2(160f + 410f, -84f), new Vector2(820f, 34f));
            _foeRage = Ui.Bar(top, new Vector2(820f, 12f), RageColor, new Color(0f, 0f, 0f, 0.35f), false, "FoeRage");
            Ui.Place((RectTransform)_foeRage.transform, new Vector2(0f, 1f), new Vector2(160f + 410f, -118f), new Vector2(820f, 12f));
            _foeHpText = HpText((RectTransform)_foeHp.transform);
            // khắc hệ: thẻ nhỏ dưới huy hiệu đối thủ ("Bạn khắc hệ" xanh / "Bị khắc hệ" đỏ)
            _matchTag = Ui.Rounded(top, new Color(0f, 0f, 0f, 0f), 18f, "Match");
            Ui.Place(_matchTag.rectTransform, new Vector2(0f, 0f), new Vector2(88f, -6f), new Vector2(180f, 40f));
            _matchText = Ui.Fit(Ui.Label(_matchTag.rectTransform, "", 22, Color.white, TextAnchor.MiddleCenter, true), 12);
            Ui.Stretch(_matchText.rectTransform, 8f, 0f, 8f, 0f);
            _matchTag.gameObject.SetActive(false);

            Image tp = BattleUi.Pill(_safe, new Vector2(0.5f, 1f), new Vector2(0f, -16f - 150f - 52f), new Vector2(220f, 76f), "Timer");
            _timerPill = tp.rectTransform;
            Image ti = Ui.Icon(tp.rectTransform, UiIcon.Clock, UiTheme.Gold, 36f);
            Ui.Place(ti.rectTransform, new Vector2(0f, 0.5f), new Vector2(42f, 0f), new Vector2(36f, 36f));
            _timer = Ui.Fit(BattleUi.Outlined(tp.rectTransform, "1:30", 36, Color.white, TextAnchor.MiddleCenter, 2f), 20);
            Ui.Stretch(_timer.rectTransform, 60f, 4f, 14f, 4f);

            Button quit = Ui.Button(_safe, "Bỏ cuộc", UiStyle.Light, new Vector2(200f, 70f), UiIcon.Close, 27);
            _quit = (RectTransform)quit.transform;
            Ui.Place(_quit, new Vector2(1f, 1f), new Vector2(-120f, -16f - 150f - 52f), new Vector2(200f, 70f));
            quit.onClick.AddListener(() => onQuit?.Invoke());

            // ---- dưới: bé mình
            RectTransform bot = BattleUi.Glass(_safe, "Me", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 16f), 150f);
            _myEl = BattleUi.Element(bot, out _myElIcon, new Vector2(0f, 0.5f), new Vector2(88f, 0f), BattleElement.None);
            Text mn = Ui.Fit(BattleUi.Outlined(bot, myName, 34, Color.white, TextAnchor.MiddleLeft, 2f), 20);
            Ui.Place(mn.rectTransform, new Vector2(0f, 1f), new Vector2(160f + 410f, -34f), new Vector2(820f, 44f));
            _myHp = Ui.Bar(bot, new Vector2(820f, 34f), MyHp, new Color(0f, 0f, 0f, 0.4f), true, "MyHp");
            Ui.Place((RectTransform)_myHp.transform, new Vector2(0f, 1f), new Vector2(160f + 410f, -84f), new Vector2(820f, 34f));
            _myRage = Ui.Bar(bot, new Vector2(820f, 12f), RageColor, new Color(0f, 0f, 0f, 0.35f), false, "MyRage");
            Ui.Place((RectTransform)_myRage.transform, new Vector2(0f, 1f), new Vector2(160f + 410f, -118f), new Vector2(820f, 12f));
            _myHpText = HpText((RectTransform)_myHp.transform);
            _rageTag = Ui.Fit(BattleUi.Outlined(bot, "NỘ ĐẦY — VẼ VÒNG!", 22, RageColor, TextAnchor.MiddleRight, 1.5f), 12);
            Ui.Place(_rageTag.rectTransform, new Vector2(1f, 1f), new Vector2(-180f, -34f), new Vector2(320f, 40f));
            _rageTag.gameObject.SetActive(false);

            // máu thấp: viền đỏ quanh màn đập theo nhịp tim
            _lowHp = Ui.Img(_canvas.transform, UiSprites.Hole(), new Color(0.9f, 0.1f, 0.12f, 0f), "LowHp");
            Ui.Stretch(_lowHp.rectTransform, -260f, -260f, -260f, -260f);
            _lowHp.raycastTarget = false;
            _lowHp.transform.SetAsFirstSibling();

            // ---- 4 thẻ gesture ngay trên thẻ dưới
            _chips[0] = MakeChip(0, UiIcon.Paw, "Chạm", UiStyle.Coral);
            _chips[1] = MakeChip(1, UiIcon.Up, "Vuốt tới", UiStyle.Mint);
            _chips[2] = MakeChip(2, UiIcon.Down, "Vuốt lùi", UiStyle.Teal);
            _chips[3] = MakeChip(3, UiIcon.Star, "Vẽ vòng", UiStyle.Gold);

            // ---- giữa màn
            _big = Ui.Fit(BattleUi.Outlined(_safe, "", 74, Prim.Hex("#FFE27A"), TextAnchor.MiddleCenter, 3.5f), 32);
            Ui.Place(_big.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(1040f, 130f));
            _hintBox = BattleUi.Pill(_safe, new Vector2(0.5f, 0f), new Vector2(0f, 470f), new Vector2(1000f, 112f), "Hint");
            _hint = Ui.Fit(Ui.Label(_hintBox.rectTransform, "", 32, Color.white), 20);
            Ui.Stretch(_hint.rectTransform, 30f, 8f, 30f, 8f);
            _hintBox.gameObject.SetActive(false);
        }

        private static Text HpText(RectTransform bar)
        {
            Text t = Ui.Fit(BattleUi.Outlined(bar, "", 22, Color.white, TextAnchor.MiddleRight, 1.5f), 12);
            Ui.Stretch(t.rectTransform, 20f, 0f, 20f, 0f);
            return t;
        }

        private Chip MakeChip(int i, UiIcon icon, string how, UiStyle style)
        {
            const float w = 236f, h = 140f;
            var c = new Chip { Glyph = icon, Locked = true };
            c.Root = Ui.Node(_safe, "Chip" + i);
            Ui.Place(c.Root, new Vector2(0.5f, 0f), new Vector2((i - 1.5f) * (w + 18f), 16f + 150f + 24f + h * 0.5f), new Vector2(w, h));
            c.Glow = Ui.Img(c.Root, UiSprites.SoftGlow(), new Color(1f, 0.7f, 0.25f, 0f), "Glow");
            Ui.Stretch(c.Glow.rectTransform, -40f, -40f, -40f, -40f);
            c.Back = Ui.Rounded(c.Root, UiTheme.Main(style), 34f, "Back");
            Ui.Stretch(c.Back.rectTransform);
            c.Icon = Ui.Icon(c.Back.rectTransform, icon, Color.white, 44f);
            Ui.Place(c.Icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(42f, 16f), new Vector2(44f, 44f));
            c.How = Ui.Fit(Ui.Label(c.Back.rectTransform, how, 22, new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleLeft), 14);
            Ui.Place(c.How.rectTransform, new Vector2(0f, 0.5f), new Vector2(78f + 70f, 16f), new Vector2(140f, 34f));
            c.Name = Ui.Outlined(Ui.Fit(Ui.Label(c.Back.rectTransform, "", 26, Color.white, TextAnchor.MiddleCenter, true), 14), new Color(0f, 0f, 0f, 0.3f), 1.5f);
            Ui.Place(c.Name.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(w - 20f, 40f));
            c.Lock = Ui.Fit(Ui.Label(c.Back.rectTransform, "", 20, UiTheme.Ink, TextAnchor.MiddleCenter, true), 12);
            Ui.Place(c.Lock.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(w - 20f, 34f));
            c.Cooldown = Ui.Rounded(c.Root, new Color(0.05f, 0.03f, 0.1f, 0.55f), 34f, "Cooldown");
            Ui.Stretch(c.Cooldown.rectTransform);
            c.Cooldown.type = Image.Type.Filled;
            c.Cooldown.fillMethod = Image.FillMethod.Horizontal;
            c.Cooldown.fillOrigin = 1;
            c.Cooldown.fillAmount = 0f;
            c.Cooldown.raycastTarget = false;
            return c;
        }

        // ------------------------------------------------------------------ cập nhật

        public void SetElements(BattleElement mine, BattleElement foe)
        {
            BattleUi.Paint(_myEl, _myElIcon, mine);
            BattleUi.Paint(_foeEl, _foeElIcon, foe);
        }

        public void SetHp(float mine01, float foe01)
        {
            _myHp.Set(mine01);
            _foeHp.Set(foe01);
        }

        public void SetRage(float mine01, float foe01, bool full)
        {
            _myRage.Set(mine01);
            _foeRage.Set(foe01);
            _rageFull = full;
            if (_rageTag.gameObject.activeSelf != full) _rageTag.gameObject.SetActive(full);
        }

        /// <summary>Số máu trên 2 thanh ("312 / 480") + viền đỏ khi máu mình dưới 30%.</summary>
        public void SetHpText(int myHp, int myMax, int foeHp, int foeMax)
        {
            _myHpText.text = myHp + " / " + myMax;
            _foeHpText.text = foeHp + " / " + foeMax;
            float k = myMax > 0 ? myHp / (float)myMax : 1f;
            _lowHpLevel = myHp > 0 && k < 0.3f ? 1f - k / 0.3f : 0f;
        }

        /// <summary>Khắc hệ: +1 bé mình khắc đối thủ, -1 bị khắc, 0 không (ẩn).</summary>
        public void SetMatchup(int match)
        {
            _matchTag.gameObject.SetActive(match != 0);
            if (match == 0) return;
            _matchTag.color = match > 0 ? new Color(0.16f, 0.55f, 0.3f, 0.92f) : new Color(0.7f, 0.2f, 0.22f, 0.92f);
            _matchText.text = match > 0 ? "Bạn khắc hệ" : "Bị khắc hệ";
        }

        /// <summary>Nhãn nhỏ dưới đồng hồ (vd "ĐẤU TẬP").</summary>
        public void Tag(string text)
        {
            Image p = BattleUi.Pill(_safe, new Vector2(0.5f, 1f), new Vector2(0f, -16f - 150f - 52f - 64f), new Vector2(200f, 46f), "Tag");
            p.color = new Color(0.2f, 0.45f, 0.75f, 0.85f);
            Text t = Ui.Fit(Ui.Label(p.rectTransform, text, 24, Color.white, TextAnchor.MiddleCenter, true), 12);
            Ui.Stretch(t.rectTransform, 10f, 0f, 10f, 0f);
        }

        /// <summary>Bấm Bỏ cuộc: lần đầu đổi nút thành "Chắc chưa?" (2,5 giây), bấm lần nữa trong lúc đó = true (bỏ cuộc thật).</summary>
        public bool ConfirmQuit()
        {
            if (_quitArm > 0f) return true;
            _quitArm = 2.5f;
            Button b = _quit.GetComponent<Button>();
            Ui.SetLabel(b, "Chắc chưa?");
            Ui.Restyle(b, UiStyle.Rose);
            return false;
        }

        public void SetTime(float seconds)
        {
            _timeLeft = seconds;
            int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
            _timer.text = (s / 60) + ":" + (s % 60).ToString("00");
            _timer.color = s <= 10 ? Prim.Hex("#FF8A80") : Color.white;
        }

        /// <summary>Thẻ gesture `slot`: tên chiêu, chưa mở (+ mở khi nào), phần hồi còn lại, ra được ngay.</summary>
        public void SetChip(int slot, string name, bool locked, string unlock, float cooldown01, bool ready)
        {
            Chip c = _chips[slot];
            if (c.Ready != ready && ready && !locked) c.Flash = 0.25f;
            c.Locked = locked;
            c.Ready = ready;
            c.Name.text = locked ? "" : name;
            c.Lock.text = locked ? unlock : "";
            c.Icon.sprite = UiIcons.Get(locked ? UiIcon.Lock : c.Glyph);
            c.Cooldown.fillAmount = locked ? 1f : Mathf.Clamp01(cooldown01);
        }

        public void SetStick(bool active, Vector2 basePos, Vector2 knobPos) => _stick.Set(active, basePos, knobPos);

        /// <summary>Vệt ngón tay (pixel màn hình, cũ → mới), màu hệ; null / rỗng = tắt.</summary>
        public void SetTrail(IList<Vector2> points, Color color)
        {
            float k = _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f;
            int n = points != null ? Mathf.Min(points.Count, TrailDots) : 0;
            int start = points != null ? points.Count - n : 0;
            for (int i = 0; i < TrailDots; i++)
            {
                Image d = _trail[i];
                bool on = i < n;
                if (d.gameObject.activeSelf != on) d.gameObject.SetActive(on);
                if (!on) continue;
                float t = n > 1 ? i / (float)(n - 1) : 1f;   // đuôi nhỏ + mờ, đầu to + sáng
                d.rectTransform.anchoredPosition = points[start + i] * k;
                float size = Mathf.Lerp(18f, 64f, t);
                d.rectTransform.sizeDelta = new Vector2(size, size);
                d.color = new Color(color.r, color.g, color.b, color.a * Mathf.Lerp(0.08f, 0.85f, t));
            }
        }

        /// <summary>Vòng tiến độ vẽ Tuyệt chiêu quanh ngón tay (0 = tắt).</summary>
        public void SetCircle(Vector2 screen, float progress01, bool rageFull)
        {
            bool on = progress01 > 0.02f;
            if (_circle.gameObject.activeSelf != on) _circle.gameObject.SetActive(on);
            if (!on) return;
            float k = _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f;
            _circle.anchoredPosition = screen * k;
            _circleFill.fillAmount = progress01;
            _circleFill.color = rageFull ? RageColor : new Color(0.75f, 0.75f, 0.8f, 0.8f);
        }

        /// <summary>Gesture vừa nhận: biểu tượng + tên chiêu bung ra ở chỗ nhấc tay (ok = ra chiêu, không ok = xám + lý do).</summary>
        public void PopGesture(Vector2 screen, int slot, string text, bool ok)
        {
            float k = _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f;
            var p = new Pop { Root = Ui.Node(_canvas.transform, "GesturePop") };
            p.Root.anchorMin = p.Root.anchorMax = Vector2.zero;
            p.Root.anchoredPosition = screen * k + new Vector2(0f, 90f);
            p.Root.sizeDelta = new Vector2(420f, 200f);
            Color tint = ok ? (slot == 3 ? RageColor : Color.white) : new Color(0.7f, 0.7f, 0.75f);
            p.Ring = Ui.Img(p.Root, UiSprites.Ring(8), new Color(tint.r, tint.g, tint.b, 0.9f), "Ring");
            Ui.Place(p.Ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(110f, 110f));
            p.Icon = Ui.Icon(p.Root, slot >= 0 ? _chips[slot].Glyph : UiIcon.Close, tint, 64f);
            Ui.Place(p.Icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(64f, 64f));
            p.Label = Ui.Fit(BattleUi.Outlined(p.Root, text, 34, tint, TextAnchor.MiddleCenter, 2.5f), 18);
            Ui.Place(p.Label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -56f), new Vector2(420f, 50f));
            foreach (Graphic g in p.Root.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            _pops.Add(p);
            if (ok && slot >= 0) _chips[slot].Flash = 0.3f;
        }

        public void Hint(string text, float seconds = 1.8f)
        {
            _hint.text = text;
            _hintT = seconds;
            _hintBox.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        public void Big(string text, float seconds = 1.4f)
        {
            _big.text = text;
            _bigT = seconds;
            _big.transform.localScale = Vector3.one * 1.25f;
        }

        /// <summary>Số đếm ngược đầu trận (3, 2, 1): chữ lớn giữa màn, nảy to rồi co lại.</summary>
        public void Count(int n, float seconds)
        {
            Big(n.ToString(), seconds);
            _big.transform.localScale = Vector3.one * 2.2f;
        }

        /// <summary>
        /// Màn VS lúc vào trận, theo đường chéo của camera: thẻ đối thủ trượt vào từ góc phải trên, thẻ bé mình từ góc trái dưới,
        /// dải sáng chéo giữa 2 thẻ + chữ VS nảy, dòng khắc hệ; <see cref="VsSeconds"/> giây rồi màn trận đếm 3 · 2 · 1 · "ĐÁNH!".
        /// </summary>
        /// <summary>Màn VS đứng bao lâu (giây) — màn trận chờ hết rồi mới đếm ngược.</summary>
        public const float VsSeconds = 2.2f;

        public void ShowVs(string me, BattleElement myEl, string mySub, string foe, BattleElement foeEl, string foeSub, string matchLine = null)
        {
            if (_vs != null) Destroy(_vs);
            RectTransform layer = Ui.Node(_canvas.transform, "Vs");
            Ui.Stretch(layer);
            Ui.Dim(layer, new Color(0.06f, 0.04f, 0.1f, 0.55f), false);
            Image band = Ui.Rounded(layer, new Color(1f, 0.95f, 0.8f, 0.14f), 40f, "Slash");
            Ui.Place(band.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2600f, 210f));
            band.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 30f);
            Image core = Ui.Rounded(band.rectTransform, new Color(1f, 1f, 1f, 0.22f), 10f, "Core");
            Ui.Place(core.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2600f, 20f));
            _vsFoeTo = new Vector2(70f, 300f);
            _vsMeTo = new Vector2(-70f, -300f);
            _vsFoe = VsCard(layer, foe, foeSub, foeEl, _vsFoeTo + new Vector2(1400f, 800f));
            _vsMe = VsCard(layer, me, mySub, myEl, _vsMeTo + new Vector2(-1400f, -800f));
            Text vs = BattleUi.Outlined(layer, "VS", 150, Prim.Hex("#FFE27A"), TextAnchor.MiddleCenter, 6f);
            Ui.Place(vs.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 200f));
            var pop = vs.gameObject.AddComponent<UiPop>();
            pop.From = 3f;
            pop.Delay = 0.3f;
            pop.Duration = 0.35f;
            if (!string.IsNullOrEmpty(matchLine))
            {
                Image pill = BattleUi.Pill(layer, new Vector2(0.5f, 0.5f), new Vector2(0f, -520f), new Vector2(760f, 76f), "Match");
                Text m = Ui.Fit(Ui.Label(pill.rectTransform, matchLine, 30, UiTheme.Gold, TextAnchor.MiddleCenter, true), 16);
                Ui.Stretch(m.rectTransform, 20f, 0f, 20f, 0f);
                var mp = pill.gameObject.AddComponent<UiPop>();
                mp.Delay = 0.6f;
            }
            foreach (Graphic g in layer.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            _vs = layer.gameObject;
            _vsT = VsSeconds;
        }

        private static RectTransform VsCard(RectTransform layer, string name, string sub, BattleElement e, Vector2 pos)
        {
            Color el = UiTheme.Main(BattleUi.StyleOf(e));
            RectTransform root = Ui.Node(layer, "VsCard");
            Ui.Place(root, new Vector2(0.5f, 0.5f), pos, new Vector2(880f, 190f));
            Image edge = Ui.Rounded(root, el, 50f, "Edge");
            Ui.Stretch(edge.rectTransform, -6f, -6f, -6f, -6f);
            Image card = Ui.Rounded(root, new Color(0.1f, 0.07f, 0.17f, 0.92f), 46f, "Back");
            Ui.Stretch(card.rectTransform);
            Image tint = Ui.Img(root, UiSprites.SoftGlow(), new Color(el.r, el.g, el.b, 0.35f), "Tint");
            Ui.Place(tint.rectTransform, new Vector2(0f, 0.5f), new Vector2(100f, 0f), new Vector2(380f, 380f));
            BattleUi.Element(root, out _, new Vector2(0f, 0.5f), new Vector2(100f, 0f), e, 134f);
            Text n = Ui.Fit(BattleUi.Outlined(root, name, 50, Color.white, TextAnchor.MiddleLeft, 2.5f), 24);
            Ui.Place(n.rectTransform, new Vector2(0f, 0.5f), new Vector2(190f + 330f, 28f), new Vector2(660f, 64f));
            Text s = Ui.Fit(BattleUi.Outlined(root, sub ?? "", 28, Prim.Hex("#E8DDFF"), TextAnchor.MiddleLeft, 1.5f), 16);
            Ui.Place(s.rectTransform, new Vector2(0f, 0.5f), new Vector2(190f + 330f, -34f), new Vector2(660f, 44f));
            root.localRotation = Quaternion.Euler(0f, 0f, 4f);
            return root;
        }

        public void ShowHowTo(string title, IList<BattleUi.HowToRow> rows)
        {
            if (_howTo != null) return;
            _howTo = BattleUi.HowTo(_canvas.transform, title, rows, () => _howTo = null);
        }

        /// <summary>Chỗ chạm nằm trên nút / thẻ (không tính là gesture).</summary>
        public bool IsOverUi(Vector2 screen)
        {
            if (_result != null || _howTo != null) return true;
            return _quit != null && RectTransformUtility.RectangleContainsScreenPoint(_quit, screen, null);
        }

        private void ClearInputLook()
        {
            _stick.Set(false, Vector2.zero, Vector2.zero);
            SetTrail(null, Color.clear);
            SetCircle(Vector2.zero, 0f, false);
            _lowHpLevel = 0f;
        }

        /// <summary>
        /// Thẻ kết quả 1vs1: dải tiêu đề + huy chương, cách kết thúc, Elo đếm chạy + số tăng / giảm (xanh / đỏ), bậc (lên bậc thì vàng),
        /// Coin, bảng Bạn | Đối thủ (sát thương, đòn trúng, né, máu còn), dòng thêm, nút.
        /// </summary>
        public void ShowDuelResult(string title, string how, DuelReward reward, IList<Stat> stats, IList<KeyValuePair<string, Action>> buttons)
        {
            if (_result != null) return;
            ClearInputLook();
            bool ranked = reward != null && reward.EloBefore >= 0 && reward.EloAfter >= 0;
            int notes = reward?.Notes != null ? reward.Notes.Count : 0;
            int nStats = stats != null ? stats.Count : 0;
            bool stars = reward != null && reward.Stars >= 0;
            float h = 200f + 64f + (stars ? 120f : 0f) + (ranked ? 190f : 0f) + (reward != null && reward.Coins > 0 ? 76f : 0f) + (nStats > 0 ? 64f + nStats * 62f : 0f)
                    + notes * 46f + 40f + 160f;
            RectTransform layer = Ui.Node(_canvas.transform, "Result");
            Ui.Stretch(layer);
            Ui.Dim(layer, new Color(0.06f, 0.04f, 0.1f, 0.62f));
            BattleUi.ResultLook(title, out UiStyle style, out UiIcon icon, out UiStyle medalStyle);
            const float w = 960f;
            RectTransform card = Ui.Card(layer, new Vector2(w, h), UiTheme.Paper, 46f);
            Ui.Place(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
            Text head = Ui.Ribbon(card, title, style, 160f, 66);
            Ui.Stretch(head.rectTransform, 40f, 10f, 40f, 62f);
            RectTransform medal = Ui.Node(card, "Medal");
            Ui.Place(medal, new Vector2(0.5f, 1f), new Vector2(0f, 34f), new Vector2(150f, 150f));
            Ui.ShadowFor(medal, 75f, 0.25f, 8f);
            BattleUi.Badge(medal, out _, new Vector2(0.5f, 0.5f), Vector2.zero, 150f, icon, medalStyle);
            medal.gameObject.AddComponent<UiPop>().From = 0.3f;
            float y = -200f;
            Text howT = Ui.Fit(Ui.Label(card, how ?? "", 34, UiTheme.InkSoft, TextAnchor.MiddleCenter, true), 20);
            Ui.Place(howT.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y - 24f), new Vector2(w - 80f, 48f));
            y -= 64f;
            if (stars)   // Leo tháp: 3 sao (sao mới đạt nảy lên trễ dần)
            {
                int have = Mathf.Clamp(reward.Stars, 0, 3), fresh = Mathf.Clamp(reward.NewStars, 0, have);
                for (int i = 0; i < 3; i++)
                {
                    bool on = i < have;
                    float size = i == 1 ? 104f : 88f;
                    Image star = Ui.Icon(card, UiIcon.Star, on ? UiTheme.Gold : new Color(0f, 0f, 0f, 0.14f), size);
                    Ui.Place(star.rectTransform, new Vector2(0.5f, 1f), new Vector2((i - 1) * 120f, y - 56f + (i == 1 ? 10f : 0f)), new Vector2(size, size));
                    if (on && i >= have - fresh)
                    {
                        var pop = star.gameObject.AddComponent<UiPop>();
                        pop.Delay = 0.35f + 0.25f * i;
                        pop.From = 2f;
                    }
                }
                y -= 120f;
            }
            if (ranked)
            {
                int delta = reward.EloAfter - reward.EloBefore;
                Color dc = delta > 0 ? Prim.Hex("#2FA866") : delta < 0 ? Prim.Hex("#E0525E") : UiTheme.InkSoft;
                Image box = Ui.Rounded(card, UiTheme.PaperDeep, 36f, "Elo");
                Ui.Place(box.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y - 64f), new Vector2(w - 80f, 128f));
                Text cap = Ui.Label(box.rectTransform, "Elo", 34, UiTheme.InkSoft, TextAnchor.MiddleLeft, true);
                Ui.Place(cap.rectTransform, new Vector2(0f, 0.5f), new Vector2(110f, 0f), new Vector2(140f, 60f));
                Text num = Ui.Label(box.rectTransform, "", 70, UiTheme.Ink, TextAnchor.MiddleCenter, true);
                Ui.Place(num.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-30f, 0f), new Vector2(360f, 100f));
                var count = num.gameObject.AddComponent<UiCount>();
                count.Label = num;
                count.Set(reward.EloBefore, true);
                count.Set(reward.EloAfter);
                Image dp = Ui.Rounded(box.rectTransform, dc, 34f, "Delta");
                Ui.Place(dp.rectTransform, new Vector2(1f, 0.5f), new Vector2(-130f, 0f), new Vector2(200f, 72f));
                Text dt = Ui.Label(dp.rectTransform, (delta > 0 ? "+" : "") + delta, 44, Color.white, TextAnchor.MiddleCenter, true);
                Ui.Stretch(dt.rectTransform);
                var dpop = dp.gameObject.AddComponent<UiPop>();
                dpop.Delay = 0.5f;
                dpop.From = 1.8f;
                y -= 140f;
                string tierLine = reward.Promoted ? "Lên bậc " + reward.Tier + "!" : reward.Demoted ? "Xuống bậc " + reward.Tier : "Bậc " + reward.Tier;
                Text tier = Ui.Fit(Ui.Label(card, tierLine, reward.Promoted ? 40 : 32, reward.Promoted ? UiTheme.GoldDeep : UiTheme.Ink, TextAnchor.MiddleCenter, true), 18);
                Ui.Place(tier.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y - 25f), new Vector2(w - 80f, 50f));
                if (reward.Promoted) tier.gameObject.AddComponent<UiPop>().From = 2f;
                y -= 50f;
            }
            if (reward != null && reward.Coins > 0)
            {
                RectTransform chip = Ui.Chip(card, UiIcon.Coin, UiTheme.Gold, "+" + reward.Coins + " Coin", new Vector2(300f, 64f), out _, UiStyle.Sun);
                Ui.Place(chip, new Vector2(0.5f, 1f), new Vector2(0f, y - 38f), new Vector2(300f, 64f));
                y -= 76f;
            }
            if (nStats > 0)
            {
                Text me = Ui.Label(card, "Bạn", 28, UiTheme.InkSoft, TextAnchor.MiddleCenter, true);
                Ui.Place(me.rectTransform, new Vector2(0.5f, 1f), new Vector2(130f, y - 30f), new Vector2(200f, 44f));
                Text them = Ui.Label(card, "Đối thủ", 28, UiTheme.InkSoft, TextAnchor.MiddleCenter, true);
                Ui.Place(them.rectTransform, new Vector2(0.5f, 1f), new Vector2(330f, y - 30f), new Vector2(200f, 44f));
                y -= 64f;
                for (int i = 0; i < nStats; i++)
                {
                    Stat st = stats[i];
                    Image row = Ui.Rounded(card, i % 2 == 0 ? new Color(0f, 0f, 0f, 0.04f) : new Color(0f, 0f, 0f, 0f), 24f, "Row");
                    Ui.Place(row.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y - 31f), new Vector2(w - 80f, 60f));
                    Image ic = Ui.Icon(row.rectTransform, st.Icon, UiTheme.InkSoft, 36f);
                    Ui.Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(50f, 0f), new Vector2(36f, 36f));
                    Text n = Ui.Label(row.rectTransform, st.Name, 30, UiTheme.Ink, TextAnchor.MiddleLeft);
                    Ui.Place(n.rectTransform, new Vector2(0f, 0.5f), new Vector2(90f + 150f, 0f), new Vector2(300f, 50f));
                    Text a = Ui.Label(row.rectTransform, st.Mine, 34, UiTheme.Ink, TextAnchor.MiddleCenter, true);
                    Ui.Place(a.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(130f, 0f), new Vector2(200f, 50f));
                    Text b = Ui.Label(row.rectTransform, st.Foe, 30, UiTheme.InkSoft, TextAnchor.MiddleCenter);
                    Ui.Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(330f, 0f), new Vector2(200f, 50f));
                    y -= 62f;
                }
            }
            for (int i = 0; i < notes; i++)
            {
                Text t = Ui.Fit(Ui.Label(card, reward.Notes[i], 28, UiTheme.InkSoft, TextAnchor.MiddleCenter), 16);
                Ui.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y - 30f), new Vector2(w - 80f, 44f));
                y -= 46f;
            }
            int nb = Mathf.Clamp(buttons != null ? buttons.Count : 0, 0, 2);
            float by = -h * 0.5f + 92f;
            for (int i = 0; i < nb; i++)
            {
                bool main = i == nb - 1 && nb == 2;
                Vector2 size = nb == 1 ? new Vector2(520f, 118f) : new Vector2(414f, 118f);
                Vector2 pos = nb == 1 ? new Vector2(0f, by) : new Vector2(i == 0 ? -222f : 222f, by);
                Button btn = Ui.Button(card, buttons[i].Key, main || nb == 1 ? UiStyle.Coral : UiStyle.Light, size,
                                       i == 0 ? UiIcon.Home : UiIcon.Sword, 38);
                Ui.Place((RectTransform)btn.transform, new Vector2(0.5f, 0.5f), pos, size);
                Action act = buttons[i].Value;
                btn.onClick.AddListener(() => act?.Invoke());
            }
            _result = layer.gameObject;
        }

        public void ShowResult(string title, string body, IList<KeyValuePair<string, Action>> buttons)
        {
            if (_result != null) return;
            ClearInputLook();
            _result = BattleUi.ResultCard(_canvas.transform, title, body, buttons);
        }

        /// <summary>Bộ gesture cho thẻ cách chơi.</summary>
        public static BattleUi.HowToRow[] Rows() => new[]
        {
            new BattleUi.HowToRow(UiIcon.Paw, "Giữ + kéo", "bé chạy theo hướng kéo — chạy ra khỏi vùng đỏ của đối thủ"),
            new BattleUi.HowToRow(UiIcon.Sword, "Thả tay", "bé tự áp sát và cào đối thủ"),
            new BattleUi.HowToRow(UiIcon.Bolt, "Chạm nhanh", "VỒ — đòn mạnh của loài, đối thủ đang hở thì đau gấp đôi"),
            new BattleUi.HowToRow(UiIcon.Up, "Vuốt nhanh về phía đối thủ", "tung chiêu hệ"),
            new BattleUi.HowToRow(UiIcon.Shield, "Vuốt nhanh lùi về", "bật khiên hệ"),
            new BattleUi.HowToRow(UiIcon.Star, "Vẽ 1 vòng tròn", "Tuyệt chiêu — cần đầy Nộ (đánh trúng, né sát để tích)"),
        };

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_hintT > 0f && (_hintT -= dt) <= 0f) _hintBox.gameObject.SetActive(false);
            if (_bigT > 0f && (_bigT -= dt) <= 0f) _big.text = "";
            _big.transform.localScale = Vector3.MoveTowards(_big.transform.localScale, Vector3.one, dt * (_big.transform.localScale.x > 1.3f ? 5f : 2f));
            if (_vs != null)
            {
                _vsT -= dt;
                float k = UiPop.EaseOutBack(Mathf.Clamp01((VsSeconds - _vsT) / 0.4f));
                if (_vsFoe != null) _vsFoe.anchoredPosition = Vector2.LerpUnclamped(_vsFoeTo + new Vector2(1400f, 800f), _vsFoeTo, k);
                if (_vsMe != null) _vsMe.anchoredPosition = Vector2.LerpUnclamped(_vsMeTo + new Vector2(-1400f, -800f), _vsMeTo, k);
                if (_vsT <= 0f)
                {
                    Destroy(_vs);
                    _vs = null;
                }
            }
            if (_quitArm > 0f && (_quitArm -= dt) <= 0f)
            {
                Button b = _quit.GetComponent<Button>();
                Ui.SetLabel(b, "Bỏ cuộc");
                Ui.Restyle(b, UiStyle.Light);
            }
            float beat = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (5f + 4f * _lowHpLevel)), 2f);
            _lowHp.color = new Color(0.9f, 0.1f, 0.12f, _lowHpLevel > 0f ? (0.25f + 0.35f * beat) * Mathf.Clamp01(_lowHpLevel * 2f) : 0f);
            bool hurry = _timeLeft <= 10.5f && _timeLeft > 0f && _result == null;
            _timerPill.localScale = Vector3.one * (hurry ? 1f + 0.08f * Mathf.Pow(1f - Mathf.Repeat(_timeLeft, 1f), 3f) : 1f);
            if (_rageTag.gameObject.activeSelf)
                _rageTag.color = Color.Lerp(RageColor, Prim.Hex("#FFF2B0"), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f));
            _myRage.SetColor(_rageFull ? Color.Lerp(RageColor, Prim.Hex("#FFE27A"), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f)) : RageColor);
            float glow = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 9f);
            for (int i = 0; i < _chips.Length; i++)
            {
                Chip c = _chips[i];
                c.Flash = Mathf.Max(0f, c.Flash - dt);
                bool hot = (i == 3 && _rageFull && !c.Locked) || (c.Ready && !c.Locked && c.Flash > 0f);
                c.Root.localScale = Vector3.one * (1f + 0.35f * c.Flash + (i == 3 && _rageFull && !c.Locked ? 0.04f * glow : 0f));
                c.Glow.color = new Color(1f, 0.7f, 0.25f, hot ? 0.5f * glow : 0f);
                c.Back.color = new Color(c.Back.color.r, c.Back.color.g, c.Back.color.b, c.Locked ? 0.55f : 1f);
            }
            for (int i = _pops.Count - 1; i >= 0; i--)
            {
                Pop p = _pops[i];
                p.T += dt;
                float k = Mathf.Clamp01(p.T / 0.7f);
                p.Root.anchoredPosition += new Vector2(0f, 120f * dt);
                p.Ring.rectTransform.localScale = Vector3.one * (0.6f + 1.4f * k);
                float a = 1f - k * k;
                p.Ring.color = new Color(p.Ring.color.r, p.Ring.color.g, p.Ring.color.b, 0.9f * a * (1f - k));
                p.Icon.transform.localScale = Vector3.one * (k < 0.15f ? 0.6f + k / 0.15f * 0.6f : 1.2f - 0.2f * k);
                p.Icon.color = new Color(p.Icon.color.r, p.Icon.color.g, p.Icon.color.b, a);
                p.Label.color = new Color(p.Label.color.r, p.Label.color.g, p.Label.color.b, a);
                if (k < 1f) continue;
                Destroy(p.Root.gameObject);
                _pops.RemoveAt(i);
            }
        }
    }
}
