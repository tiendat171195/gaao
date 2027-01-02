using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    /// <summary>
    /// G104 · Đám mây suy nghĩ trên đầu bé (giao diện giấy kem, không đổ bóng):
    ///  * hàng hình "vì sao → muốn gì"; lúc phân vân thì các việc đứng ngang nhau, mắt bé lướt qua từng việc rồi 1 việc nổi lên;
    ///  * 3 chấm "đang nghĩ" màu mắt của bé, chỉ hiện khi bộ não AI đang chạy thật;
    ///  * chữ bộ não AI viết hiện dần từng chữ, kèm dấu lấp lánh (chỉ mây có AI mới có dấu này);
    ///  * nhịp nghĩ, độ nhún, cỡ mây theo tính cách của bé (<see cref="ThoughtRules.StyleOf"/>).
    /// PetTalkView giữ và gọi <see cref="Tick"/> mỗi frame.
    /// </summary>
    public sealed class ThoughtCloud
    {
        private const int TextSize = 32, WrapChars = 23;
        private const float Gap = 12f;

        private readonly RectTransform _root;
        private readonly Action _tapped;
        private RectTransform _body;
        private readonly List<RectTransform> _dots = new List<RectTransform>(), _options = new List<RectTransform>(), _twinkles = new List<RectTransform>();
        private RectTransform _spot;
        private Image _ghost;
        private Text _text;
        private string _full = "", _said;
        private PetThought _shown;
        private bool _busy;
        private ThoughtStyle _style;
        private float _t, _textT, _for, _scale, _w, _h;
        private bool _leaving;

        public ThoughtCloud(RectTransform area, Action tapped)
        {
            _root = Ui.Place(Ui.Node(area, "Thought"), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _root.SetAsFirstSibling();
            _root.gameObject.SetActive(false);
            _tapped = tapped;
            _style = ThoughtRules.StyleOf(Personality.Calm);
        }

        /// <summary>Đang có mây (kể cả lúc đang tan).</summary>
        public bool Visible => _shown != null;

        /// <summary>Điều đang hiện.</summary>
        public PetThought Thought => _shown;

        /// <summary>Màu mắt của bé (chấm "đang nghĩ").</summary>
        public Color Eye { get; set; } = UiTheme.InkAccent;

        public Personality Nature { set => _style = ThoughtRules.StyleOf(value); }

        /// <summary>Mây tan hết giờ.</summary>
        public Action<PetThought> Faded { get; set; }

        public static UiIcon IconOf(ThoughtPic p)
        {
            switch (p)
            {
                case ThoughtPic.Owner: return UiIcon.Hand;
                case ThoughtPic.Food: return UiIcon.Bowl;
                case ThoughtPic.Pond: return UiIcon.Drop;
                case ThoughtPic.Bath: return UiIcon.Bath;
                case ThoughtPic.Farm: return UiIcon.Carrot;
                case ThoughtPic.Sleep: return UiIcon.Snooze;
                case ThoughtPic.Sun: return UiIcon.Sun;
                case ThoughtPic.Rain: return UiIcon.Rain;
                case ThoughtPic.Night: return UiIcon.Moon;
                case ThoughtPic.Ball: return UiIcon.Ball;
                case ThoughtPic.Feather: return UiIcon.Feather;
                case ThoughtPic.Bubbles: return UiIcon.BubbleToy;
                case ThoughtPic.Walk: return UiIcon.Outing;
                case ThoughtPic.Shade: return UiIcon.Leaf;
                case ThoughtPic.Claw: return UiIcon.Train;
                case ThoughtPic.Spot: return UiIcon.Pin;
                case ThoughtPic.Clock: return UiIcon.Clock;
                case ThoughtPic.Memory: return UiIcon.Book;
                case ThoughtPic.Groom: return UiIcon.Comb;
                case ThoughtPic.Watch: return UiIcon.Eye;
                case ThoughtPic.Home: return UiIcon.Home;
                case ThoughtPic.Hurt: return UiIcon.Heartbreak;
                case ThoughtPic.Chat: return UiIcon.Chat;
                case ThoughtPic.Star: return UiIcon.Star;
                case ThoughtPic.Won: return UiIcon.Trophy;
                default: return UiIcon.Heart;
            }
        }

        // ------------------------------------------------------------------ hiện / tan

        /// <summary>Hiện điều bé nghĩ (cùng 1 điều: mây giữ nguyên chỗ, chỉ đổi ruột). null = tan.</summary>
        public void Show(PetThought t, bool busy)
        {
            if (t == null)
            {
                _leaving = true;
                return;
            }
            bool same = _shown == t && !_leaving && _body != null;
            bool words = t.Words != null && (!same || _said != t.Words);
            _shown = t;
            _busy = busy;
            _leaving = false;
            Build(t, busy);
            _t = 0f;
            if (!same) _scale = 0f;
            if (words) _textT = 0f;
            _said = t.Words;
            _for = t.Board != null ? 60f : t.Words != null ? Mathf.Clamp(3.4f + 0.075f * t.Words.Length + t.Words.Split(' ').Length / WordsPerSecond, 5f, 11f) : 5.2f;
            _root.gameObject.SetActive(true);
        }

        /// <summary>Bỏ mây ngay (không còn bé để theo).</summary>
        public void Clear()
        {
            PetThought t = _shown;
            _shown = null;
            _busy = false;
            _leaving = false;
            _root.gameObject.SetActive(false);
            if (t != null) Faded?.Invoke(t);
        }

        private float WordsPerSecond => 5f * _style.Tempo;

        /// <summary>Hiện đủ chữ ngay (ảnh xem thử).</summary>
        public void RevealForPreview(float time)
        {
            _textT = 99f;
            _scale = 1f;
            _t = time;
        }

        /// <summary>Mỗi frame: bám đầu bé (`at`, đơn vị giao diện), nhún theo tính cách, chấm nghĩ, chữ hiện dần. `hide` = đang nói / đang ngủ.</summary>
        public void Tick(float dt, Vector2 at, float zoom, bool seen, bool hide, float halfWidth)
        {
            if (_shown == null || _body == null) return;
            _t += dt;
            _textT += dt;
            if (!_busy && _t > _for) _leaving = true;
            float goal = _leaving || hide ? 0f : 1f;
            _scale = Mathf.MoveTowards(_scale, goal, dt * 4.5f);
            if (_scale <= 0f && (_leaving || hide && !_busy))
            {
                Clear();
                return;
            }
            float pop = goal > 0f ? UiEase(_scale) : _scale;
            float k = pop * zoom * _style.Size;
            _root.localScale = Vector3.one * Mathf.Max(0f, seen ? k : 0f);
            float bob = Mathf.Sin(_t * _style.SwaySpeed) * _style.Sway;
            _root.anchoredPosition = at + new Vector2(0f, 18f * zoom);
            // thân mây không lọt ra ngoài mép màn hình; chấm dẫn vẫn bám đầu bé
            float room = Mathf.Max(0f, halfWidth / Mathf.Max(0.1f, zoom * _style.Size) - _w * 0.5f - 24f), x0 = at.x / Mathf.Max(0.1f, zoom * _style.Size);
            float x = Mathf.Clamp(x0 - 34f, -room, room) - x0;
            _body.anchoredPosition = new Vector2(x, 62f + _h * 0.5f + bob);
            for (int i = 0; i < _dots.Count; i++)
            {
                float p = Mathf.Max(0f, Mathf.Sin(_t * 5.2f * _style.Tempo - i * 0.9f));
                _dots[i].localScale = Vector3.one * (0.72f + 0.42f * p);
                _dots[i].anchoredPosition = new Vector2(_dots[i].anchoredPosition.x, _dotY + 7f * p);
            }
            for (int i = 0; i < _options.Count; i++)   // đang phân vân: lần lượt ngó từng việc; chọn rồi thì việc đó nổi lên
            {
                int look = _shown.Pick >= 0 ? _shown.Pick : (int)(_t * 1.5f * _style.Tempo) % _options.Count;
                float to = i == look ? 1.16f : _shown.Pick >= 0 ? 0.66f : 0.88f;
                float now = Mathf.Lerp(_options[i].localScale.x, to, 1f - Mathf.Exp(-9f * dt));
                _options[i].localScale = Vector3.one * now;
            }
            if (_shown.Board != null) TickBoard(_shown.Board, dt);
            for (int i = 0; i < _twinkles.Count; i++)
            {
                float s = 0.75f + 0.35f * Mathf.Sin(_t * 3.4f + i * 1.9f);
                _twinkles[i].localScale = Vector3.one * s;
                _twinkles[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_t * 1.7f + i) * 14f);
            }
            if (_text != null) _text.text = Upto(_full, _textT * WordsPerSecond);
        }

        private float _dotY;

        /// <summary>Chữ hiện dần theo từ: từ chưa tới lượt vẫn giữ chỗ (trong suốt) để dòng không nhảy.</summary>
        public static string Upto(string wrapped, float words)
        {
            if (string.IsNullOrEmpty(wrapped)) return "";
            int n = Mathf.FloorToInt(words) + 1, seen = 0;
            for (int i = 0; i < wrapped.Length; i++)
            {
                if (wrapped[i] != ' ' && wrapped[i] != '\n') continue;
                if (++seen >= n) return wrapped.Substring(0, i) + "<color=#00000000>" + wrapped.Substring(i) + "</color>";
            }
            return wrapped;
        }

        /// <summary>Xuống dòng cân nhau: cùng số dòng thì chọn bề ngang hẹp nhất (không để 1 chữ mồ côi ở dòng cuối).</summary>
        private static string Balanced(string text, out int lines, out int longest)
        {
            string best = PetTalkView.Wrap(text, WrapChars, out lines, out longest);
            for (int max = WrapChars - 1; max >= 6; max--)
            {
                string s = PetTalkView.Wrap(text, max, out int n, out int w);
                if (n != lines) break;
                best = s;
                longest = w;
            }
            return best;
        }

        private static float UiEase(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = Mathf.Clamp01(t) - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        // ------------------------------------------------------------------ dựng hình

        private static readonly Color Rim = Prim.Hex("#B98A54"), RimFirst = Prim.Hex("#E9A52E");

        private void Build(PetThought t, bool busy)
        {
            if (_body != null) UnityEngine.Object.Destroy(_body.gameObject);
            for (int i = _root.childCount - 1; i >= 0; i--)
            {
                _root.GetChild(i).gameObject.SetActive(false);
                UnityEngine.Object.Destroy(_root.GetChild(i).gameObject);
            }
            _dots.Clear();
            _options.Clear();
            _twinkles.Clear();
            _text = null;
            _spot = null;
            _ghost = null;
            bool choosing = t.Options.Count > 0, board = t.Board != null;
            List<ThoughtPic> pics = board ? NoPics : choosing ? t.Options : t.Pics;
            bool hasWords = !string.IsNullOrEmpty(t.Words);
            string wrapped = null;
            int lines = 0, longest = 0;
            if (hasWords) wrapped = Balanced(t.Words, out lines, out longest);
            float lift = choosing ? 14f : 8f;   // việc đang được ngó tới phồng lên: chừa chỗ
            float pic = choosing ? 72f : hasWords ? 58f : 82f, arrow = choosing ? 0f : hasWords ? 20f : 26f, between = choosing ? 24f : arrow + Gap;
            float top = board ? MiniCell * 3f : pics.Count > 0 ? pic : 0f;
            float rowW = board ? top : pics.Count == 0 ? 0f : pics.Count * pic + (pics.Count - 1) * between;
            float textW = hasWords ? longest * TextSize * 0.53f + 8f : 0f, textH = hasWords ? lines * TextSize * 1.24f : 0f;
            float dotH = busy ? 30f : 0f;
            float inner = top + (hasWords ? textH + (top > 0f ? lift : 0f) : 0f) + (busy ? dotH + (top > 0f || hasWords ? lift : 0f) : 0f);
            _w = Mathf.Max(136f, Mathf.Max(rowW, textW) + 74f);
            _h = Mathf.Max(104f, inner + 50f);

            Color rim = t.First ? RimFirst : Rim;
            float grow = t.First ? 5.5f : 3.5f;
            var tail = new[] { new Vector4(4f, 46f, 27f, 27f), new Vector4(0f, 16f, 16f, 16f) };   // 2 chấm dẫn xuống đầu bé
            foreach (Vector4 p in tail) Blob(_root, p, rim, grow);
            foreach (Vector4 p in tail) Blob(_root, p, UiTheme.Card, 0f);
            _body = Ui.Place(Ui.Node(_root, "Cloud"), new Vector2(0.5f, 0.5f), new Vector2(0f, 62f + _h * 0.5f), new Vector2(_w, _h));
            List<Vector4> puffs = Puffs(_w, _h);
            float r = Mathf.Min(_w, _h) * 0.42f;
            Image under = Ui.Rounded(_body, rim, r + grow, "Rim");
            Ui.Stretch(under.rectTransform, -grow, -grow, -grow, -grow);
            foreach (Vector4 p in puffs) Blob(_body, p, rim, grow);
            Ui.Stretch(Ui.Rounded(_body, UiTheme.Card, r, "Paper").rectTransform);
            foreach (Vector4 p in puffs) Blob(_body, p, UiTheme.Card, 0f);

            float y = inner * 0.5f;
            if (board)
            {
                MiniBoard(t.Board, new Vector2(0f, y - top * 0.5f));
                y -= top + lift;
            }
            if (pics.Count > 0)
            {
                float x = -rowW * 0.5f + pic * 0.5f;
                for (int i = 0; i < pics.Count; i++)
                {
                    Image im = Ui.Art(_body, IconOf(pics[i]), UiTheme.InkAccent, pic, choosing && t.Pick >= 0 && i != t.Pick ? 0.45f : 1f);
                    Ui.Place(im.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, y - pic * 0.5f), im.rectTransform.sizeDelta);
                    if (choosing) _options.Add(im.rectTransform);
                    else if (i < pics.Count - 1)
                    {
                        Image a = Ui.Icon(_body, UiIcon.Chevron, UiTheme.InkOff, arrow);
                        Ui.Place(a.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x + pic * 0.5f + between * 0.5f, y - pic * 0.5f), a.rectTransform.sizeDelta);
                    }
                    x += pic + between;
                }
                y -= pic + lift;
            }
            if (hasWords)
            {
                _full = wrapped;
                _text = Ui.Label(_body, wrapped, TextSize, UiTheme.Ink, TextAnchor.MiddleCenter, true);
                _text.supportRichText = true;
                _text.horizontalOverflow = HorizontalWrapMode.Overflow;
                _text.verticalOverflow = VerticalWrapMode.Overflow;
                Ui.Place(_text.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, y - textH * 0.5f), new Vector2(textW + 30f, textH));
                y -= textH + lift;
            }
            if (busy)
            {
                _dotY = y - dotH * 0.5f;
                for (int i = 0; i < 3; i++) _dots.Add(Blob(_body, new Vector4((i - 1) * 27f, _dotY, 18f, 18f), Eye, 0f));
            }
            if (busy || hasWords)   // dấu lấp lánh = bộ não AI đang nghĩ / đã viết câu này
            {
                Twinkle(new Vector2(-_w * 0.5f + 14f, _h * 0.5f - 6f), 44f);
                if (t.First)
                {
                    Twinkle(new Vector2(_w * 0.5f - 6f, _h * 0.5f - 2f), 34f);
                    Twinkle(new Vector2(_w * 0.5f - 2f, -_h * 0.5f + 22f), 26f);
                }
            }
            if (!busy && !t.Key.StartsWith("work:", StringComparison.Ordinal) && _tapped != null)   // chạm mây: nghe bé nghĩ tiếp
            {
                Image hit = Ui.Stretch(Ui.Rounded(_body, new Color(1f, 1f, 1f, 0f), 30f, "Tap").rectTransform, -10f, -10f, -10f, -10f).GetComponent<Image>();
                hit.raycastTarget = true;
                var b = hit.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => _tapped());
            }
        }

        // ------------------------------------------------------------------ bàn cờ nhỏ (G113)

        private const float MiniCell = 48f;
        private static readonly List<ThoughtPic> NoPics = new List<ThoughtPic>();

        private static Vector2 MiniAt(int i) => new Vector2((i % 3 - 1) * MiniCell, (1 - i / 3) * MiniCell);

        private void MiniBoard(ThoughtBoard b, Vector2 at)
        {
            RectTransform box = Ui.Place(Ui.Node(_body, "Board"), new Vector2(0.5f, 0.5f), at, new Vector2(MiniCell * 3f, MiniCell * 3f));
            _spot = Ui.Place(Ui.Rounded(box, UiTheme.Honey, 10f, "Spot").rectTransform, new Vector2(0.5f, 0.5f), MiniAt(Mathf.Max(0, b.Look)), new Vector2(MiniCell - 6f, MiniCell - 6f));
            _spot.gameObject.SetActive(b.Look >= 0);
            for (int k = 0; k < 4; k++)
            {
                float off = (k % 2 == 0 ? -0.5f : 0.5f) * MiniCell;
                Ui.Place(Ui.Rounded(box, UiTheme.InkOff, 2.5f, "Line").rectTransform, new Vector2(0.5f, 0.5f), k < 2 ? new Vector2(off, 0f) : new Vector2(0f, off),
                         k < 2 ? new Vector2(5f, MiniCell * 3f) : new Vector2(MiniCell * 3f, 5f));
            }
            for (int i = 0; i < b.Cells.Length; i++)
                if (b.Cells[i] != 0) MiniMark(box, b.Cells[i], MiniAt(i));
            _ghost = MiniMark(box, b.Mark, MiniAt(Mathf.Max(0, b.Look)));
            _ghost.gameObject.SetActive(b.Look >= 0);
        }

        /// <summary>X / O trong mây: cùng 2 dấu 2 bé vạch trên đất.</summary>
        private static Image MiniMark(RectTransform box, int who, Vector2 at)
        {
            Image im = who == 1 ? Ui.Icon(box, UiIcon.Close, UiTheme.InkAccent, MiniCell * 0.74f) : Ui.Img(box, UiSprites.Ring(13), UiTheme.Ink, "O");
            float s = MiniCell * (who == 1 ? 0.74f : 0.64f);
            Ui.Place(im.rectTransform, new Vector2(0.5f, 0.5f), at, new Vector2(s, s));
            return im;
        }

        /// <summary>Mắt bé lướt qua từng ô (ô sáng chạy theo, dấu mờ hiện thử); quyết rồi thì dấu rõ lên và nảy nhẹ.</summary>
        private void TickBoard(ThoughtBoard b, float dt)
        {
            if (_spot == null || b.Look < 0) return;
            Vector2 to = MiniAt(b.Look);
            bool fresh = !_spot.gameObject.activeSelf;
            _spot.gameObject.SetActive(true);
            _ghost.gameObject.SetActive(b.Cells[b.Look] == 0);
            _spot.anchoredPosition = fresh ? to : Vector2.Lerp(_spot.anchoredPosition, to, 1f - Mathf.Exp(-16f * dt));
            _ghost.rectTransform.anchoredPosition = to;
            Color c = _ghost.color;
            c.a = Mathf.MoveTowards(c.a, b.Chosen ? 1f : 0.32f, dt * 5f);
            _ghost.color = c;
            float s = Mathf.Lerp(_ghost.rectTransform.localScale.x, b.Chosen ? 1.12f + 0.06f * Mathf.Sin(_t * 9f) : 0.9f, 1f - Mathf.Exp(-12f * dt));
            _ghost.rectTransform.localScale = Vector3.one * s;
        }

        private void Twinkle(Vector2 at, float size)
        {
            Image s = Ui.Art(_body, UiIcon.Sparkle, UiTheme.Accent, size);
            _twinkles.Add(Ui.Place(s.rectTransform, new Vector2(0.5f, 0.5f), at, s.rectTransform.sizeDelta));
        }

        /// <summary>Các cục mây quanh thân (x, y, rộng, cao): thân càng rộng càng nhiều cục, cỡ so le cho tự nhiên.</summary>
        private static List<Vector4> Puffs(float w, float h)
        {
            var list = new List<Vector4>();
            int n = Mathf.Max(2, Mathf.RoundToInt(w / 84f));
            float step = (w - 40f) / n;
            for (int i = 0; i < n; i++)
            {
                float x = -w * 0.5f + 20f + step * (i + 0.5f), a = (i * 37 % 10) / 10f;
                float top = step * (1.12f + 0.24f * a), bottom = step * (1.3f - 0.22f * a);
                list.Add(new Vector4(x + 4f * a, h * 0.5f - top * 0.24f, top, top * 0.86f));
                list.Add(new Vector4(x - 5f * a, -h * 0.5f + bottom * 0.24f, bottom, bottom * 0.8f));
            }
            float side = Mathf.Min(h * 0.72f, 120f);
            list.Add(new Vector4(-w * 0.5f + side * 0.2f, 2f, side, side));
            list.Add(new Vector4(w * 0.5f - side * 0.2f, -4f, side, side));
            return list;
        }

        private static RectTransform Blob(RectTransform parent, Vector4 p, Color color, float grow) =>
            Ui.Place(Ui.Img(parent, UiSprites.Dot(), color, "Puff").rectTransform, new Vector2(0.5f, 0.5f), new Vector2(p.x, p.y), new Vector2(p.z + grow * 2f, p.w + grow * 2f));
    }
}
