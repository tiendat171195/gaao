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

        private Canvas _canvas;
        private RectTransform _safe, _quit, _circle;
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

            Image tp = BattleUi.Pill(_safe, new Vector2(0.5f, 1f), new Vector2(0f, -16f - 150f - 52f), new Vector2(220f, 76f), "Timer");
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
        }

        public void SetTime(float seconds)
        {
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

        /// <summary>Màn VS lúc vào trận: 2 tên trượt vào + chữ VS vàng, tự tắt sau ~2 giây.</summary>
        public void ShowVs(string me, BattleElement myEl, string mySub, string foe, BattleElement foeEl, string foeSub)
        {
            if (_vs != null) Destroy(_vs);
            RectTransform layer = Ui.Node(_canvas.transform, "Vs");
            Ui.Stretch(layer);
            Ui.Dim(layer, new Color(0.06f, 0.04f, 0.1f, 0.45f), false);
            VsCard(layer, foe, foeSub, foeEl, new Vector2(0.5f, 0.5f), new Vector2(0f, 230f));
            VsCard(layer, me, mySub, myEl, new Vector2(0.5f, 0.5f), new Vector2(0f, -230f));
            Text vs = BattleUi.Outlined(layer, "VS", 140, Prim.Hex("#FFE27A"), TextAnchor.MiddleCenter, 5f);
            Ui.Place(vs.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 200f));
            foreach (Graphic g in layer.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            _vs = layer.gameObject;
            _vsT = 2.2f;
        }

        private static void VsCard(RectTransform layer, string name, string sub, BattleElement e, Vector2 anchor, Vector2 pos)
        {
            Image card = BattleUi.Pill(layer, anchor, pos, new Vector2(860f, 170f), "VsCard");
            BattleUi.Element(card.rectTransform, out _, new Vector2(0f, 0.5f), new Vector2(100f, 0f), e, 124f);
            Text n = Ui.Fit(BattleUi.Outlined(card.rectTransform, name, 46, Color.white, TextAnchor.MiddleLeft, 2.5f), 24);
            Ui.Place(n.rectTransform, new Vector2(0f, 0.5f), new Vector2(190f + 320f, 26f), new Vector2(640f, 60f));
            Text s = Ui.Fit(BattleUi.Outlined(card.rectTransform, sub ?? "", 28, Prim.Hex("#E8DDFF"), TextAnchor.MiddleLeft, 1.5f), 16);
            Ui.Place(s.rectTransform, new Vector2(0f, 0.5f), new Vector2(190f + 320f, -32f), new Vector2(640f, 44f));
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

        public void ShowResult(string title, string body, IList<KeyValuePair<string, Action>> buttons)
        {
            if (_result != null) return;
            _stick.Set(false, Vector2.zero, Vector2.zero);
            SetTrail(null, Color.clear);
            SetCircle(Vector2.zero, 0f, false);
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
            _big.transform.localScale = Vector3.MoveTowards(_big.transform.localScale, Vector3.one, dt * 2f);
            if (_vs != null && (_vsT -= dt) <= 0f)
            {
                Destroy(_vs);
                _vs = null;
            }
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
