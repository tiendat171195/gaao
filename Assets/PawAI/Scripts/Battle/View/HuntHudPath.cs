using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// HUD của kiểu "Vẽ đường săn" (G70): không có nút chiêu. Đáy màn là 5 thẻ hình (HuntHudSeals), thanh Bão nét và thanh mực;
    /// cạnh ngón tay là số quái sắp trúng. Chỉ hiển thị.
    /// </summary>
    public sealed partial class HuntHud
    {
        private static readonly Color InkEmpty = Prim.Hex("#FF6B6B");

        private bool _pathOn, _loopReady, _loopUlt;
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
            BuildShapes();

            _inkColor = tone;
            _inkRoot = Ui.Node(_safe, "Ink");
            Ui.Place(_inkRoot, new Vector2(0.5f, 0f), new Vector2(0f, 74f), new Vector2(980f, 52f));
            Text label = BattleUi.Outlined(_inkRoot, "MỰC", 28, Color.white, TextAnchor.MiddleLeft, 2f);
            Ui.Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(60f, 0f), new Vector2(100f, 44f));
            _ink = Ui.Bar(_inkRoot, new Vector2(860f, 38f), tone, new Color(0f, 0f, 0f, 0.45f), true, "InkBar");
            Ui.Place((RectTransform)_ink.transform, new Vector2(0f, 0.5f), new Vector2(120f + 430f, 0f), new Vector2(860f, 38f));

            _drawTag = Ui.Node(_canvas.transform, "DrawTag");
            _drawTag.anchorMin = _drawTag.anchorMax = Vector2.zero;
            _drawTag.sizeDelta = new Vector2(760f, 110f);
            _drawText = BattleUi.Outlined(_drawTag, "", 76, Prim.Hex("#FFE27A"), TextAnchor.MiddleCenter, 3.5f);
            Ui.Stretch(_drawText.rectTransform);
            _drawTag.gameObject.SetActive(false);

            // dòng nhắc / Mẹo hạ xuống sát thẻ: chừa bãi cho ngón tay vẽ
            Ui.Place(_hintBox.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 352f), new Vector2(980f, 92f));
            Ui.Place(_tipRoot, new Vector2(0.5f, 0f), new Vector2(0f, 480f), new Vector2(940f, 132f));
        }

        /// <summary>Mực còn sau nét đang vẽ (0..1); low = không đủ vẽ nét kế.</summary>
        public void SetInk(float ink01, bool low)
        {
            _ink.Set(ink01);
            _ink.FillImage.color = low ? InkEmpty : _inkColor;
        }

        /// <summary>Chạm vẽ lúc hết mực: thanh mực lắc.</summary>
        public void InkDry() => _inkShake = 0.35f;

        /// <summary>Khoanh lúc này ra gì: thanh (0..1) đang đầy tới đâu, ready = kèm chiêu hệ, ult = Tuyệt chiêu; skillLeft = chiêu hệ còn hồi mấy giây.</summary>
        public void SetLoop(float fill01, bool ready, bool ult, float skillLeft)
        {
            Chip c = _chips[Shape.Circle];
            if (ready && !_loopReady || ult && !_loopUlt) c.Flash = 0.35f;
            _loopReady = ready;
            _loopUlt = ult;
            int left = ult || ready ? 0 : Mathf.CeilToInt(skillLeft);
            if (c.Name.text.Length == 0 || c.State != (ult ? -2 : ready ? -1 : left))
            {
                c.State = ult ? -2 : ready ? -1 : left;
                c.Name.text = ult ? "TUYỆT CHIÊU!" : ready ? "GOM + CHIÊU" : left > 0 ? "CHIÊU " + left + "s" : "GOM";
            }
            c.Bar.Set(Mathf.Clamp01(fill01));
            c.Bar.FillImage.color = ult ? RageColor : ready ? UiTheme.Gold : ShapeLook.Of(Shape.Circle);
        }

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
            float half = Mathf.Clamp(24f * text.Length + 20f, 110f, w * 0.5f);   // chữ dài thì lùi vào, không bị mép màn cắt
            p.x = Mathf.Clamp(p.x, half, w - half);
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
            TickShapes(dt);
        }
    }
}
