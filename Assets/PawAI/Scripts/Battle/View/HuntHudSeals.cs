using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// G71: ấn trên đầu quái (huy hiệu hình cần vẽ, lớp sau xếp nhỏ bên cạnh), 5 thẻ hình ở đáy màn (thẻ sáng + số con khi có quái chờ hình đó),
    /// thanh Bão nét và chữ NHỊP. Chỉ hiển thị.
    /// </summary>
    public sealed partial class HuntHud
    {
        private const int Layers = 4;   // trùm nhiều nhất 4 lớp ấn

        private sealed class SealTag
        {
            public RectTransform Root;
            public readonly Image[] Icons = new Image[Layers];
            public int Monster = -1, Shown;
            public float Pop;
            public bool Used;
        }

        private sealed class SealGhost
        {
            public Image Icon;
            public float T = 1f;
        }

        private sealed class Chip
        {
            public RectTransform Root, Badge;
            public SkillFace Face;
            public Image Glow, Cooldown;
            public CardMotion Move;
            public Text Name, Count, Left;
            public UiBar Bar;
            public float Flash;
            public int Waiting = -1, Seconds, State = -9;
        }

        private RectTransform _sealLayer;
        private readonly List<SealTag> _tags = new List<SealTag>();
        private readonly List<SealGhost> _ghosts = new List<SealGhost>();
        private readonly Dictionary<Shape, Chip> _chips = new Dictionary<Shape, Chip>();
        private UiBar _stormBar;
        private RectTransform _stormRoot;
        private Text _stormText, _flowText;
        private RectTransform _stormButton;
        private Image _stormGlow;
        private bool _stormReady, _storming;
        private float _flowPop;
        private int _flow;

        private void BuildShapes()
        {
            _sealLayer = Ui.Node(_canvas.transform, "Seals");
            Ui.Stretch(_sealLayer);
            _sealLayer.SetAsFirstSibling();   // dưới mọi thanh / chữ của HUD

            float Wide = 190f, Gap = 6f, High = 222f;
            for (int i = 0; i < ShapeLook.All.Length; i++)
            {
                Shape s = ShapeLook.All[i];
                Color tone = ShapeLook.Of(s);
                var c = new Chip { Root = Ui.Node(_safe, "Shape" + s) };
                Ui.Place(c.Root, new Vector2(0.5f, 0f), new Vector2((i - 2f) * (Wide + Gap), 218f - (i - 2) * (i - 2) * (3.5f)), new Vector2(Wide, High));
                c.Face = new SkillFace(c.Root, new Vector2(Wide, High), tone, 29);
                c.Face.SetShape(s);
                c.Glow = c.Face.Glow;
                c.Cooldown = c.Face.Cooldown;
                c.Left = c.Face.Left;
                c.Name = c.Face.Name;
                c.Name.text = ShapeLook.Word(s);
                c.Badge = Ui.Node(c.Root, "Count");
                Ui.Place(c.Badge, new Vector2(1f, 1f), new Vector2(-20f, -14f), new Vector2(64f, 48f));
                Ui.Stretch(Ui.Rounded(c.Badge, tone, 23f, "Dot").rectTransform);
                c.Count = Ui.Label(c.Badge, "", 28, new Color(0.21f, 0.122f, 0.069f), TextAnchor.MiddleCenter, true);
                Ui.Stretch(c.Count.rectTransform);
                c.Badge.gameObject.SetActive(false);
                if (s == Shape.Circle)   // khoanh thì ra chiêu: thanh hồi chiêu / Nộ
                {
                    c.Bar = Ui.Bar(c.Root, new Vector2(Wide - 44f, 8f), tone, new Color(0f, 0f, 0f, 0.4f), false, "LoopBar");
                    Ui.Place((RectTransform)c.Bar.transform, new Vector2(0.5f, 0f), new Vector2(0f, 11f), new Vector2(Wide - 44f, 8f));
                }
                c.Move = new CardMotion(c.Root, (2f - i) * 2.4f, tone);   // xòe nhẹ như xấp bùa cầm tay
                _chips[s] = c;
            }

            _stormRoot = Ui.Node(_safe, "Storm");
            Ui.Place(_stormRoot, new Vector2(0.5f, 0f), new Vector2(0f, 364f), new Vector2(980f, 46f));
            _stormText = BattleUi.Outlined(_stormRoot, "BÃO NÉT", 28, UiTheme.OnWood, TextAnchor.MiddleLeft, 2f);
            Ui.Place(_stormText.rectTransform, new Vector2(0f, 0.5f), new Vector2(85f, 0f), new Vector2(160f, 44f));
            _stormBar = Ui.Bar(_stormRoot, new Vector2(600f, 30f), UiTheme.Gold, new Color(0f, 0f, 0f, 0.45f), true, "StormBar");
            Ui.Place((RectTransform)_stormBar.transform, new Vector2(0f, 0.5f), new Vector2(170f + 300f, 0f), new Vector2(600f, 30f));
            _stormBar.Set(0f, true);
            // đầy thanh: thanh đổi thành nút to, chạm đúng nút mới bung (G74: chạm bãi là để chạy, vẽ dở cũng không bị bão cướp nét)
            _stormButton = Ui.Node(_safe, "StormButton");
            Ui.Place(_stormButton, new Vector2(0.5f, 0f), new Vector2(0f, 386f), new Vector2(560f, 100f));
            _stormGlow = Ui.Img(_stormButton, UiSprites.SoftGlow(), new Color(1f, 0.75f, 0.25f, 0.8f), "Glow");
            Ui.Stretch(_stormGlow.rectTransform, -90f, -60f, -90f, -60f);
            Ui.Stretch(Ui.Rounded(_stormButton, UiTheme.Gold, 50f, "Rim").rectTransform);
            Ui.Stretch(Ui.Rounded(_stormButton, Prim.Hex("#A8432B"), 45f, "Face").rectTransform, 6f, 6f, 6f, 6f);
            Text big = BattleUi.Outlined(_stormButton, "BÃO NÉT!", 54, Prim.Hex("#FFE27A"), TextAnchor.MiddleCenter, 3.5f);
            Ui.Stretch(big.rectTransform);
            _stormButton.gameObject.SetActive(false);
            _flowText = BattleUi.Outlined(_stormRoot, "", 42, Prim.Hex("#FFE27A"), TextAnchor.MiddleRight, 3f);
            Ui.Place(_flowText.rectTransform, new Vector2(1f, 0.5f), new Vector2(-95f, 4f), new Vector2(200f, 60f));
        }

        // ------------------------------------------------------------------ ấn trên đầu quái

        /// <summary>Mỗi khung hình: ấn của 1 con ở chỗ `screen` (điểm ảnh). lit = nét đang vẽ đúng hình này. Xong hết thì gọi <see cref="EndSeals"/>.</summary>
        public void SealAt(int monster, IReadOnlyList<Shape> seals, Vector2 screen, float size, bool lit)
        {
            SealTag t = null, free = null;
            foreach (SealTag x in _tags)
            {
                if (x.Monster == monster) t = x;
                else if (x.Monster < 0 && free == null) free = x;
            }
            if (t == null)
            {
                t = free ?? NewTag();
                t.Monster = monster;
                t.Shown = 0;
                t.Pop = 1f;
                t.Root.gameObject.SetActive(true);
            }
            t.Used = true;
            int n = Mathf.Min(Layers, seals.Count);
            if (n != t.Shown)
            {
                t.Shown = n;
                t.Pop = 1f;
                for (int i = 0; i < Layers; i++)
                {
                    bool on = i < n;
                    if (t.Icons[i].gameObject.activeSelf != on) t.Icons[i].gameObject.SetActive(on);
                    if (on) t.Icons[i].sprite = ShapeLook.Badge(seals[i]);
                }
            }
            float k = _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f, w = size;
            for (int i = 0; i < n; i++)   // lớp ngoài to ở giữa, lớp sau nhỏ xếp bên phải
            {
                float s = i == 0 ? size : size * 0.52f;
                t.Icons[i].rectTransform.sizeDelta = new Vector2(s, s);
                t.Icons[i].rectTransform.anchoredPosition = i == 0 ? Vector2.zero : new Vector2(size * 0.5f + size * 0.3f + (i - 1) * size * 0.54f, -size * 0.2f);
                t.Icons[i].color = i == 0 ? Color.white : new Color(1f, 1f, 1f, 0.8f);
            }
            Vector2 p = screen * k;
            p.x = Mathf.Clamp(p.x, w * 0.5f, Screen.width * k - w * 0.5f);
            t.Root.anchoredPosition = p;
            float beat = lit ? 0.28f + 0.07f * Mathf.Sin(Time.unscaledTime * 22f) : 0.03f * Mathf.Sin(Time.unscaledTime * 5f + monster);
            t.Root.localScale = Vector3.one * (1f + beat + 0.6f * t.Pop * t.Pop);
        }

        public void EndSeals()
        {
            foreach (SealTag t in _tags)
            {
                if (!t.Used && t.Monster >= 0)
                {
                    t.Monster = -1;
                    t.Root.gameObject.SetActive(false);
                }
                t.Used = false;
            }
        }

        private SealTag NewTag()
        {
            var t = new SealTag { Root = Ui.Node(_sealLayer, "Seal") };
            t.Root.anchorMin = t.Root.anchorMax = Vector2.zero;
            t.Root.sizeDelta = new Vector2(100f, 100f);
            for (int i = Layers - 1; i >= 0; i--)
            {
                t.Icons[i] = Ui.Img(t.Root, ShapeLook.Badge(Shape.V), Color.white, "Layer" + i);
                t.Icons[i].rectTransform.anchorMin = t.Icons[i].rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                t.Icons[i].gameObject.SetActive(false);
            }
            _tags.Add(t);
            return t;
        }

        /// <summary>1 lớp ấn vừa vỡ ở `screen`: huy hiệu phồng to rồi tan.</summary>
        public void SealPop(Shape s, Vector2 screen, float size)
        {
            SealGhost g = null;
            foreach (SealGhost x in _ghosts)
                if (x.T >= 1f) g = x;
            if (g == null)
            {
                g = new SealGhost { Icon = Ui.Img(_sealLayer, null, Color.white, "Broken") };
                g.Icon.rectTransform.anchorMin = g.Icon.rectTransform.anchorMax = Vector2.zero;
                _ghosts.Add(g);
            }
            g.Icon.sprite = ShapeLook.Badge(s);
            g.Icon.gameObject.SetActive(true);
            g.Icon.transform.SetAsLastSibling();
            g.Icon.rectTransform.anchoredPosition = screen * (_canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f);
            g.Icon.rectTransform.sizeDelta = new Vector2(size, size);
            g.T = 0f;
        }

        // ------------------------------------------------------------------ thẻ hình, Bão nét, nhịp

        /// <summary>Mấy con đang chờ hình này (0 = thẻ tắt).</summary>
        public void SetWaiting(Shape s, int n)
        {
            Chip c = _chips[s];
            if (c.Waiting == n) return;
            if (n > 0 && c.Waiting <= 0) c.Flash = 0.35f;
            c.Waiting = n;
            c.Badge.gameObject.SetActive(n > 0);
            if (n > 0) c.Count.text = "x" + n;
        }

        /// <summary>Vừa vẽ đúng hình: lá bùa phóng to để biết vừa ra chiêu nào.</summary>
        public void ShapeDone(Shape s)
        {
            if (!_chips.TryGetValue(s, out Chip c)) return;
            c.Flash = 0.4f;
            c.Move.Cheer();
        }

        /// <summary>Lá bùa đang được chọn (None = không có).</summary>
        public void Pick(Shape s)
        {
            foreach (KeyValuePair<Shape, Chip> kv in _chips) kv.Value.Move.Picked = kv.Key == s;
        }

        /// <summary>Kéo lá bùa theo ngón tay, `by` tính bằng điểm ảnh.</summary>
        public void DragChip(Shape s, Vector2 by)
        {
            if (_chips.TryGetValue(s, out Chip c)) c.Move.Drag(by * (_canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f));
        }

        public void DropChip()
        {
            foreach (KeyValuePair<Shape, Chip> kv in _chips) kv.Value.Move.Drop();
        }

        /// <summary>Giữa lá bùa (điểm ảnh): nét sáng bay ra từ đây.</summary>
        public Vector2 ChipCenter(Shape s) => _chips.TryGetValue(s, out Chip c) ? RectTransformUtility.WorldToScreenPoint(null, c.Move.Slot.position) : Vector2.zero;

        /// <summary>Hình này còn hồi mấy giây (0 = sẵn sàng) + phần còn lại 0..1.</summary>
        public void SetCooldown(Shape s, float left, float left01)
        {
            Chip c = _chips[s];
            int n = left > 0.02f ? Mathf.CeilToInt(left) : 0;
            c.Cooldown.fillAmount = n > 0 ? Mathf.Clamp01(left01) : 0f;
            if (c.Seconds == n) return;
            if (n == 0) c.Flash = 0.3f;   // vừa hồi xong: thẻ nảy
            c.Seconds = n;
            c.Left.text = n > 0 ? n.ToString() : "";
        }

        /// <summary>Vẽ ra hình đang hồi: thẻ lắc.</summary>
        public void ShapeWait(Shape s)
        {
            if (_chips.TryGetValue(s, out Chip c)) c.Move.Shake();
        }

        /// <summary>Thẻ hình dưới ngón tay (None = không trúng thẻ nào).</summary>
        public Shape ChipAt(Vector2 screen)
        {
            foreach (KeyValuePair<Shape, Chip> kv in _chips)
                if (RectTransformUtility.RectangleContainsScreenPoint(kv.Value.Move.Slot, screen, null)) return kv.Key;
            return Shape.None;
        }

        public bool IsOverStorm(Vector2 screen) => _stormReady && _stormButton != null && RectTransformUtility.RectangleContainsScreenPoint(_stormButton, screen, null);

        public void SetStorm(float v01, bool ready, bool on)
        {
            _stormBar.Set(Mathf.Clamp01(v01));
            if (_stormReady != ready)
            {
                _stormButton.gameObject.SetActive(ready);
                _hintBox.rectTransform.anchoredPosition = new Vector2(0f, ready ? 490f : 432f);   // nhường chỗ cho nút
                _stormBar.gameObject.SetActive(!ready);
                _stormText.gameObject.SetActive(!ready);
            }
            _stormReady = ready;
            if (_storming == on) return;
            _storming = on;
            _stormText.text = on ? "QUẸT ĐI!" : "BÃO NÉT";
        }

        /// <summary>NHỊP xN ở góc phải thanh Bão nét (dưới 2 thì cất).</summary>
        public void SetFlow(int n)
        {
            if (n == _flow) return;
            if (n > _flow) _flowPop = 1f;
            _flow = n;
            _flowText.text = n >= 2 ? "NHỊP x" + n : "";
            _flowText.color = Color.Lerp(Prim.Hex("#FFE27A"), Prim.Hex("#FF6A3D"), Mathf.Clamp01((n - 2) / 8f));
        }

        private void TickShapes(float dt)
        {
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f);
            foreach (KeyValuePair<Shape, Chip> kv in _chips)
            {
                Chip c = kv.Value;
                c.Flash = Mathf.Max(0f, c.Flash - dt);
                float hot = kv.Key == Shape.Circle && _loopUlt ? 1f : c.Waiting > 0 ? 0.75f : 0f;
                c.Move.Tick(dt, 1f + 0.05f * hot * beat + (c.Move.Cheer01 > 0f ? 0f : 0.4f * c.Flash));
                if (c.Move.Picked) hot = 1f;
                float cheer = c.Move.Cheer01;
                c.Face.Show(cheer > 0f);
                c.Face.Flash.color = new Color(1f, 0.97f, 0.8f, 0.75f * Mathf.Clamp01((cheer - 0.72f) / 0.28f));
                Color g = kv.Key == Shape.Circle && _loopUlt ? RageColor : ShapeLook.Of(kv.Key);
                c.Glow.color = new Color(g.r, g.g, g.b, Mathf.Clamp01(c.Flash * 2.2f + cheer + hot * (0.45f + 0.4f * beat)));
                float on = cheer > 0f ? 1f : _storming ? 0.4f : hot > 0f || c.Flash > 0f || cheer > 0f ? 1f : 0.9f;   // không con nào chờ hình này: nét nhạt bớt
                c.Face.Light(on, hot > 0f ? 0.6f + 0.4f * beat : 0.25f);
            }
            foreach (SealTag t in _tags) t.Pop = Mathf.Max(0f, t.Pop - dt * 5f);
            foreach (SealGhost g in _ghosts)
            {
                if (g.T >= 1f) continue;
                g.T += dt * 3.2f;
                if (g.T >= 1f) g.Icon.gameObject.SetActive(false);
                g.Icon.transform.localScale = Vector3.one * (1.2f + 1.3f * Mathf.Sqrt(g.T));
                g.Icon.color = new Color(1f, 1f, 1f, 1f - g.T);
            }
            _flowPop = Mathf.Max(0f, _flowPop - dt * 5f);
            _flowText.transform.localScale = Vector3.one * (1f + 0.5f * _flowPop * _flowPop);
            _stormBar.FillImage.color = _storming ? Color.Lerp(UiTheme.Gold, Color.white, beat * 0.7f) : UiTheme.Gold;
            if (!_stormReady) return;
            _stormButton.localScale = Vector3.one * (1f + 0.06f * beat);
            _stormGlow.color = new Color(1f, 0.75f, 0.25f, 0.45f + 0.5f * beat);
        }
    }
}
