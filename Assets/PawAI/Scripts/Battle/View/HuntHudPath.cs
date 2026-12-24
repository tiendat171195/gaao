using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// HUD của kiểu "Vẽ đường săn" (G70): không có nút chiêu. Đáy màn là 3 thẻ nhắc cách vẽ (xuyên qua = chém, khoanh = gom + chiêu
    /// đang sẵn, vuốt = né) và thanh mực; cạnh ngón tay là số quái sắp trúng. Chỉ hiển thị.
    /// </summary>
    public sealed partial class HuntHud
    {
        private sealed class PathCard
        {
            public RectTransform Root;
            public Image Glow;
            public Text Name, Sub;
            public RuneGlyph Rune;
            public UiBar Bar;
            public float Flash;
        }

        private const int CardCut = 0, CardLoop = 1, CardDodge = 2;
        private static readonly float[] CardWide = { 326f, 376f, 260f }, CardAt = { -327f, 34f, 362f };   // thẻ khoanh dài hơn: có tên chiêu
        private static readonly Color InkEmpty = Prim.Hex("#FF6B6B");

        private bool _pathOn, _loopReady, _loopUlt;
        private readonly PathCard[] _cards = new PathCard[3];
        private UiBar _ink;
        private RectTransform _inkRoot;
        private Color _inkColor;
        private float _inkShake;
        private RectTransform _drawTag;
        private Text _drawText;
        private string _drawWas = "";
        private float _drawPop;

        /// <summary>Chuyển sang HUD vẽ đường: cất nút chiêu, vạch lướt, cần điều khiển.</summary>
        public void UsePath(BattleElement e, Color line)
        {
            _pathOn = true;
            foreach (SkillButton b in _buttons) b.Root.gameObject.SetActive(false);
            foreach (Image p in _rollPips) p.gameObject.SetActive(false);
            _rollTag.gameObject.SetActive(false);
            Color tone = Color.Lerp(line, Color.white, 0.25f);
            _cards[CardCut] = Card(0, Shape.None, "Vẽ xuyên qua", "lao chém cả đàn", tone);
            _cards[CardLoop] = Card(1, Shape.Circle, "Khoanh tròn", "", tone);
            _cards[CardDodge] = Card(2, Shape.None, "Vuốt nhanh", "lướt né", new Color(0.8f, 0.96f, 1f));
            Slash(_cards[CardCut].Root, tone);
            Image arrow = Ui.Icon(_cards[CardDodge].Root, UiIcon.Next, new Color(0.8f, 0.96f, 1f), 62f);
            Ui.Place(arrow.rectTransform, new Vector2(0f, 0.5f), new Vector2(58f, 0f), new Vector2(62f, 62f));

            _inkColor = tone;
            _inkRoot = Ui.Node(_safe, "Ink");
            Ui.Place(_inkRoot, new Vector2(0.5f, 0f), new Vector2(0f, 74f), new Vector2(980f, 52f));
            Text label = BattleUi.Outlined(_inkRoot, "MỰC", 28, Color.white, TextAnchor.MiddleLeft, 2f);
            Ui.Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(60f, 0f), new Vector2(100f, 44f));
            _ink = Ui.Bar(_inkRoot, new Vector2(860f, 38f), tone, new Color(0f, 0f, 0f, 0.45f), true, "InkBar");
            Ui.Place((RectTransform)_ink.transform, new Vector2(0f, 0.5f), new Vector2(120f + 430f, 0f), new Vector2(860f, 38f));

            _drawTag = Ui.Node(_canvas.transform, "DrawTag");
            _drawTag.anchorMin = _drawTag.anchorMax = Vector2.zero;
            _drawTag.sizeDelta = new Vector2(420f, 110f);
            _drawText = BattleUi.Outlined(_drawTag, "", 76, Prim.Hex("#FFE27A"), TextAnchor.MiddleCenter, 3.5f);
            Ui.Stretch(_drawText.rectTransform);
            _drawTag.gameObject.SetActive(false);

            // dòng nhắc / Mẹo hạ xuống sát thẻ: chừa bãi cho ngón tay vẽ
            Ui.Place(_hintBox.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 352f), new Vector2(980f, 92f));
            Ui.Place(_tipRoot, new Vector2(0.5f, 0f), new Vector2(0f, 480f), new Vector2(940f, 132f));
        }

        /// <summary>1 thẻ nhắc: hình vẽ bên trái, 2 dòng chữ bên phải; thẻ giữa có thêm thanh hồi chiêu / Nộ.</summary>
        private PathCard Card(int slot, Shape rune, string name, string sub, Color tone)
        {
            var c = new PathCard { Root = Ui.Node(_safe, "PathCard") };
            float wide = CardWide[slot], text = wide - 122f;
            Ui.Place(c.Root, new Vector2(0.5f, 0f), new Vector2(CardAt[slot], 184f), new Vector2(wide, 136f));
            c.Glow = Ui.Img(c.Root, UiSprites.SoftGlow(), new Color(tone.r, tone.g, tone.b, 0f), "Glow");
            Ui.Stretch(c.Glow.rectTransform, -60f, -60f, -60f, -60f);
            Image back = Ui.Rounded(c.Root, BattleUi.PillColor, 38f, "Back");
            Ui.Stretch(back.rectTransform);
            if (rune != Shape.None)
            {
                c.Rune = new RuneGlyph(c.Root, 74f, 9f, false, "Glyph");
                Ui.Place(c.Rune.Root, new Vector2(0f, 0.5f), new Vector2(58f, 0f), new Vector2(74f, 74f));
                c.Rune.Set(rune, tone);
            }
            c.Name = Ui.Fit(Ui.Label(c.Root, name, 29, Color.white, TextAnchor.LowerLeft, true), 18);
            Ui.Place(c.Name.rectTransform, new Vector2(0f, 0.5f), new Vector2(108f + text * 0.5f, 22f), new Vector2(text, 40f));
            c.Sub = Ui.Fit(Ui.Label(c.Root, sub, 24, new Color(1f, 1f, 1f, 0.8f), TextAnchor.UpperLeft), 18);
            Ui.Place(c.Sub.rectTransform, new Vector2(0f, 0.5f), new Vector2(108f + text * 0.5f, -20f), new Vector2(text, 40f));
            if (slot != CardLoop) return c;
            c.Bar = Ui.Bar(c.Root, new Vector2(wide - 70f, 10f), tone, new Color(0f, 0f, 0f, 0.4f), false, "LoopBar");
            Ui.Place((RectTransform)c.Bar.transform, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(wide - 70f, 10f));
            return c;
        }

        /// <summary>Hình "vẽ xuyên qua": 1 nét xéo chạy qua 3 chấm (3 con quái).</summary>
        private static void Slash(RectTransform card, Color tone)
        {
            for (int i = -1; i <= 1; i++)
            {
                Image dot = Ui.Img(card, UiSprites.Dot(), new Color(1f, 0.5f, 0.45f, 0.95f), "Prey");
                Ui.Place(dot.rectTransform, new Vector2(0f, 0.5f), new Vector2(58f + i * 24f, i * 17f), new Vector2(20f, 20f));
            }
            Image line = Ui.Rounded(card, tone, 4.5f, "Stroke");
            Ui.Place(line.rectTransform, new Vector2(0f, 0.5f), new Vector2(58f, 0f), new Vector2(92f, 9f));
            line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 35f);
        }

        /// <summary>Mực còn sau nét đang vẽ (0..1); low = không đủ vẽ nét kế.</summary>
        public void SetInk(float ink01, bool low)
        {
            _ink.Set(ink01);
            _ink.FillImage.color = low ? InkEmpty : _inkColor;
        }

        /// <summary>Chạm vẽ lúc hết mực: thanh mực lắc.</summary>
        public void InkDry() => _inkShake = 0.35f;

        /// <summary>Khoanh lúc này ra gì: tên + thanh (0..1) đang đầy tới đâu; ult = Tuyệt chiêu.</summary>
        public void SetLoop(string move, float fill01, bool ready, bool ult)
        {
            PathCard c = _cards[CardLoop];
            if (ready && !_loopReady || ult && !_loopUlt) c.Flash = 0.35f;
            _loopReady = ready;
            _loopUlt = ult;
            if (c.Sub.text != move) c.Sub.text = move;
            c.Name.text = ult ? "KHOANH!" : "Khoanh tròn";
            c.Bar.Set(Mathf.Clamp01(fill01));
            c.Bar.FillImage.color = ult ? RageColor : ready ? UiTheme.Gold : _inkColor;
        }

        /// <summary>Vừa làm đúng việc của thẻ `card` (0 chém, 1 khoanh, 2 né): thẻ nảy.</summary>
        public void PathDone(int card) => _cards[card].Flash = 0.35f;

        /// <summary>Số quái sắp trúng, lơ lửng trên ngón tay (rỗng = cất).</summary>
        public void DrawTag(Vector2 screen, string text, Color color)
        {
            bool on = !string.IsNullOrEmpty(text);
            if (_drawTag.gameObject.activeSelf != on) _drawTag.gameObject.SetActive(on);
            if (!on)
            {
                _drawWas = "";
                return;
            }
            float k = _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f;
            float w = Screen.width * k;
            Vector2 p = screen * k + new Vector2(0f, 150f);
            p.x = Mathf.Clamp(p.x, 210f, w - 210f);
            _drawTag.anchoredPosition = p;
            if (text != _drawWas)
            {
                _drawWas = text;
                _drawText.text = text;
                _drawPop = 1f;
            }
            _drawText.color = color;
        }

        private void TickPath(float dt)
        {
            if (!_pathOn) return;
            _drawPop = Mathf.Max(0f, _drawPop - dt * 6f);
            _drawTag.localScale = Vector3.one * (1f + 0.45f * _drawPop * _drawPop);
            _inkShake = Mathf.Max(0f, _inkShake - dt);
            _inkRoot.anchoredPosition = new Vector2(Mathf.Sin(_inkShake * 70f) * 22f * _inkShake / 0.35f, 74f);
            float beat = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 8f);
            for (int i = 0; i < _cards.Length; i++)
            {
                PathCard c = _cards[i];
                c.Flash = Mathf.Max(0f, c.Flash - dt);
                float hot = i == CardLoop && _loopUlt ? 1f : 0f;
                c.Root.localScale = Vector3.one * (1f + 0.35f * c.Flash + 0.035f * hot * beat);
                Color g = i == CardLoop && _loopUlt ? RageColor : _inkColor;
                c.Glow.color = new Color(g.r, g.g, g.b, Mathf.Clamp01(c.Flash * 2.2f + 0.65f * hot * beat));
            }
        }
    }
}
