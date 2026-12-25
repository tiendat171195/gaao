using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Lớp hình của thao tác tay trong trận 1vs1 / Leo tháp (G60); Săn quái dùng chung nét sáng của lá bùa và đuôi sáng ngắn ở ngón tay (nét chính nằm trên đất). Chỉ hiển thị, không nhận chạm.
    ///  * <b>Vệt ngón tay</b>: 1 dải cọ ánh sáng liền (<see cref="FingerLight"/>), màu chiêu bọc lõi trắng, sao ở đầu ngón tay, tàn rơi dọc đường.
    ///  * <b>Bảng ấn</b> to, mờ, giữa màn (<see cref="RuneGlyph"/>): nét cọ tự viết ra, dấu chân mèo ở chỗ bắt đầu, đốm sáng chạy đúng chiều vẽ, mũi tên chỗ kết thúc,
    ///    tên chiêu bên dưới (kiểu Okami / Magic Touch). Hiện lúc chiêu vừa sẵn sàng mà người chơi chưa vẽ trúng lần nào, hoặc vừa vẽ gần giống.
    ///  * <b>Vẽ trúng</b>: ấn mẫu bừng sáng đúng chỗ vừa vẽ rồi thu lại, chữ "Hoàn hảo!" / "Tạm".
    ///  * <b>Vuốt lướt</b>: vệt gió ngắn theo hướng vuốt.
    /// </summary>
    public sealed class GestureLayer : MonoBehaviour
    {
        private static readonly Color Gold = Prim.Hex("#FFE27A");

        private sealed class Flash
        {
            public RectTransform Root;
            public RuneGlyph Glyph;
            public LightCanvas Wave;
            public readonly Sparks Bits = new Sparks(20);
            public Color Tint;
            public float Size;
            public Text Label;
            public float T, Life;
            public Vector2 Drift;
        }

        private Canvas _canvas;
        private LightCanvas _air;   // vệt ngón tay + gió, nằm trên bảng ấn
        private readonly FingerLight _finger = new FingerLight();
        private Color _color = Color.white, _tone = Color.white;
        private bool _down, _short;
        private RectTransform _guideRoot;
        private float _labelFloor;
        private RuneGlyph _guide;
        private Text _guideLabel, _guideHow;
        private Image _guideBack;
        private float _guideT, _guideA, _guideScale = 1f;
        // nét sáng của lá bùa vừa chọn (Dat 25/12)
        private const float TraceSize = 400f;
        private RectTransform _traceRoot;
        private RuneGlyph _trace;
        private Image _traceBack;
        private Text _traceHow;
        private Vector2 _traceFrom, _traceAt;
        private float _tracePx, _traceA, _traceFly;
        private bool _traceOn;
        private readonly List<Flash> _flashes = new List<Flash>();
        private float _runeUntil;

        /// <summary>Ấn vừa vẽ còn đang bừng sáng giữa màn (đừng hiện bảng mẫu chồng lên).</summary>
        public bool RuneShown => Time.unscaledTime < _runeUntil;

        public static GestureLayer Create(Transform parent, int order = 39)
        {
            var go = new GameObject("GestureLayer");
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<GestureLayer>();
            l.Build(order);
            return l;
        }

        private float K => _canvas != null && _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f;

        private void Build(int order)
        {
            RectTransform safe = Ui.Canvas("GestureCanvas", order, out _canvas, transform);
            Destroy(_canvas.GetComponent<GraphicRaycaster>());   // không bắt chạm
            Transform full = _canvas.transform;

            // bảng ấn: thấp hơn giữa màn một chút (chỗ ngón cái hay vẽ), có quầng tối mềm phía sau cho nổi trên cảnh
            _guideRoot = Ui.Node(safe, "RuneGuide");
            Ui.Place(_guideRoot, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(520f, 620f));
            Image back = _guideBack = Ui.Img(_guideRoot, UiSprites.SoftGlow(), Color.clear, "Back");
            Ui.Place(back.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(720f, 720f));
            _guide = new RuneGlyph(_guideRoot, 340f, 17f, true, "Glyph");
            Ui.Place(_guide.Root, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(340f, 340f));
            _guideHow = Ui.Fit(BattleUi.Outlined(_guideRoot, "", 30, new Color(1f, 1f, 1f, 0.9f), TextAnchor.MiddleCenter, 2f), 18);
            Ui.Place(_guideHow.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(520f, 44f));
            _guideLabel = Ui.Fit(BattleUi.Outlined(_guideRoot, "", 40, Gold, TextAnchor.MiddleCenter, 2.5f), 22);
            Ui.Place(_guideLabel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(520f, 56f));
            _guideRoot.gameObject.SetActive(false);

            _traceRoot = Ui.Node(full, "RuneTrace");
            _traceRoot.anchorMin = _traceRoot.anchorMax = Vector2.zero;
            _traceRoot.sizeDelta = new Vector2(TraceSize, TraceSize);
            _traceBack = Ui.Img(_traceRoot, UiSprites.SoftGlow(), Color.clear, "Back");
            Ui.Stretch(_traceBack.rectTransform, -190f, -190f, -190f, -190f);
            _trace = new RuneGlyph(_traceRoot, TraceSize, 19f, true, "Trace");
            _trace.Lit(0f);
            Ui.Place(_trace.Root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(TraceSize, TraceSize));
            _traceHow = Ui.Fit(BattleUi.Outlined(_traceRoot, "", 38, Gold, TextAnchor.MiddleCenter, 2.5f), 20);
            Ui.Place(_traceHow.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -66f), new Vector2(640f, 56f));
            _traceRoot.gameObject.SetActive(false);

            _air = LightCanvas.Create(full, "Light");
            RectTransform air = _air.rectTransform;
            air.anchorMin = air.anchorMax = air.pivot = Vector2.zero;   // gốc góc dưới trái: toạ độ lưới = toạ độ giao diện
            air.anchoredPosition = Vector2.zero;
            air.sizeDelta = Vector2.zero;
        }

        /// <summary>Màu hệ của bé (vệt tay, quầng ấn).</summary>
        public void SetColor(Color c) => _color = _tone = c;

        private CanvasGroup _group;

        /// <summary>Mờ cả lớp vẽ khi quay cận mặt (G72).</summary>
        public void Fade(float alpha)
        {
            if (_group == null)
            {
                _group = _canvas.gameObject.AddComponent<CanvasGroup>();
                _group.blocksRaycasts = _group.interactable = false;
            }
            _group.alpha = alpha;
        }

        // ------------------------------------------------------------------ vệt ngón tay

        public void Begin(Vector2 screen)
        {
            _down = true;
            Dress();
            _finger.Begin(screen * K, Time.unscaledTime);
        }

        public void Move(Vector2 screen)
        {
            if (!_down) return;
            Dress();
            _finger.Move(screen * K, Time.unscaledTime);
        }

        public void End()
        {
            _down = false;
            _finger.End();
        }

        /// <summary>Màu của nét đang vẽ (đọc ra hình nào thì ngả màu hình đó; null = màu hệ của bé).</summary>
        public void Tone(Color? c) => _tone = c ?? _color;

        /// <summary>Săn quái: nét chính nằm trên mặt đất, ngón tay chỉ kéo 1 đuôi sáng ngắn.</summary>
        public void ShortTail() => _short = true;

        /// <summary>Đang lần theo nét sáng của lá bùa: nét đã hóa vàng dưới tay, ngón tay chỉ cần 1 đuôi vàng ngắn.</summary>
        private void Dress()
        {
            _finger.Full = !_short && !_traceOn;
            _finger.Color = _traceOn ? new Color(1f, 0.74f, 0.2f) : _tone;
        }

        // ------------------------------------------------------------------ bảng ấn

        /// <summary>Hiện bảng ấn giữa màn: nét ấn + "Vẽ ∧" + tên chiêu (null / Shape.None = ẩn dần).</summary>
        public void Guide(Shape s, string how, string label)
        {
            if (s == Shape.None)
            {
                _guideT = 0f;
                return;
            }
            if (_guideT <= 0f && _guideA <= 0.01f) _guide.Write();
            _guide.Set(s, _color);
            _guideHow.text = how ?? "";
            _guideLabel.text = label ?? "";
            _guideT = 1f;
        }

        public bool GuideShown => _guideT > 0f;

        /// <summary>1vs1 / Leo tháp: bảng ấn nhỏ hơn, nằm thấp ngay trên hàng thẻ để không che 2 bé.</summary>
        public void GuideLow()   // 726 / 590: chữ của bảng và chữ hạng nét nằm trên dòng nhắc của DuelHud (mép trên 555)
        {
            _guideScale = 0.62f;
            _guideRoot.anchorMin = _guideRoot.anchorMax = new Vector2(0.5f, 0f);
            _guideRoot.anchoredPosition = new Vector2(0f, 726f);
            _labelFloor = 590f;
        }

        // ------------------------------------------------------------------ nét sáng để vẽ theo

        /// <summary>Mở nét sáng của lá bùa vừa chọn: bay ra từ lá bùa (`from`, điểm ảnh) tới chỗ vẽ.</summary>
        public void OpenTrace(Shape s, Color tone, Vector2 from, string how)
        {
            _trace.Set(s, tone);
            _trace.Lit(0f);
            _trace.Write();
            _traceHow.text = how ?? "";
            _traceFrom = from;
            _traceFly = 0f;
            _traceOn = true;
        }

        /// <summary>Mỗi khung hình khi nét đang mở: tâm + cạnh khung (điểm ảnh), đã lần theo tới đâu.</summary>
        public void SetTrace(Vector2 center, float sizePx, float progress, bool back)
        {
            _traceAt = center;
            _tracePx = sizePx;
            _trace.Lit(progress, back);
        }

        public void CloseTrace() => _traceOn = false;

        public bool TraceOpen => _traceOn;

        private void TickTrace(float dt, float k, float now)
        {
            _traceA = Mathf.MoveTowards(_traceA, _traceOn ? 1f : 0f, dt * (_traceOn ? 6f : 5f));
            bool shown = _traceA > 0.01f;
            if (_traceRoot.gameObject.activeSelf != shown) _traceRoot.gameObject.SetActive(shown);
            if (!shown) return;
            _traceFly = Mathf.Min(1f, _traceFly + dt / 0.26f);
            float f = 1f - (1f - _traceFly) * (1f - _traceFly) * (1f - _traceFly);
            _traceRoot.anchoredPosition = Vector2.Lerp(_traceFrom, _traceAt, f) * k;
            _traceRoot.localScale = Vector3.one * (Mathf.Lerp(0.35f, 1f, f) * _tracePx * k / TraceSize);
            _trace.Alpha = _traceA;
            _trace.Held = _down;   // đang vẽ thì thôi chạy mẫu, chỉ còn phần vàng theo ngón tay
            _trace.Tick(dt);
            _traceBack.color = new Color(0.12f, 0.07f, 0.03f, 0.4f * _traceA);
            _traceHow.color = new Color(Gold.r, Gold.g, Gold.b, (_down ? 0.3f : 1f) * _traceA);
        }

        // ------------------------------------------------------------------ vẽ trúng / vuốt

        /// <summary>Vẽ trúng ấn: ấn mẫu bừng sáng ở chỗ vừa vẽ (tâm + cỡ nét, pixel màn hình) rồi thu lại; chữ hạng nét.</summary>
        public void RuneHit(Vector2 center, float sizePx, Shape s, int grade, string name, bool ok)
        {
            float k = K, size = Mathf.Clamp(sizePx * k, 180f, 520f);
            var f = new Flash { Life = 0.75f, Root = Ui.Node(_canvas.transform, "RuneHit") };
            f.Root.anchorMin = f.Root.anchorMax = Vector2.zero;
            f.Root.anchoredPosition = center * k;
            f.Root.sizeDelta = new Vector2(size, size);
            Color c = !ok ? new Color(0.7f, 0.7f, 0.75f) : grade >= 2 ? Gold : _color;
            f.Tint = RuneGlyph.Vivid(c);
            f.Size = size;
            f.Wave = LightCanvas.Create(f.Root, "Wave");
            Ui.Place(f.Wave.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            f.Glyph = new RuneGlyph(f.Root, size * 0.8f, Mathf.Max(13f, size * 0.056f), false);
            Ui.Place(f.Glyph.Root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.8f, size * 0.8f));
            if (ok)
            {
                for (int i = 0; i < 16; i++)
                {
                    float a = (i + 0.5f) / 16f * Mathf.PI * 2f;
                    var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    f.Bits.Emit(d * size * 0.3f, 1, d * size * 1.7f, 40f, size * (i % 2 == 0 ? 0.13f : 0.09f), 0.6f, Color.Lerp(f.Tint, Color.white, 0.45f), i % 2 == 0 ? LightCanvas.Cell.Star : LightCanvas.Cell.Spark);
                }
                _finger.Burst(Color.Lerp(f.Tint, Color.white, 0.4f));
            }
            f.Glyph.Set(s, c);
            string text = !ok ? name : grade >= 2 ? "Hoàn hảo! " + name : grade == 0 ? name + " · Tạm" : name;
            f.Label = Ui.Fit(BattleUi.Outlined(f.Root, text, 38, c, TextAnchor.MiddleCenter, 2.5f), 20);
            Ui.Place(f.Label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, Mathf.Max(-30f, _labelFloor - (center.y * k - size * 0.5f))), new Vector2(560f, 56f));
            f.Drift = new Vector2(0f, 90f);
            _flashes.Add(f);
            _runeUntil = Time.unscaledTime + f.Life;
            if (!ok) return;
            _traceOn = false;
            _traceA = 0f;
            _guideT = _guideA = 0f;   // ấn vừa vẽ bừng sáng thay chỗ bảng mẫu: 2 dòng chữ khỏi đè nhau
        }

        private sealed class Gust
        {
            public Vector2 At, Dir;
            public Color Tint;
            public float T;
        }

        private const float GustSeconds = 0.38f;
        private readonly List<Gust> _gusts = new List<Gust>();
        private readonly Vector2[] _gustP = new Vector2[12];
        private readonly float[] _gustW = new float[12];
        private readonly Color[] _gustC = new Color[12];

        /// <summary>Vuốt lướt: 3 làn gió cong, thon 2 đầu, vút đi theo hướng vuốt (pixel màn hình). Chưa né được thì gió xám, ngắn.</summary>
        public void Flick(Vector2 at, Vector2 dir, bool ok)
        {
            if (_gusts.Count > 3) _gusts.RemoveAt(0);
            _gusts.Add(new Gust { At = at, Dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : new Vector2(0f, 1f), Tint = ok ? Color.Lerp(RuneGlyph.Vivid(_color), Color.white, 0.55f) : new Color(0.72f, 0.72f, 0.76f) });
        }

        private void DrawGust(Gust g, float k)
        {
            float u = g.T / GustSeconds, go = 1f - (1f - u) * (1f - u) * (1f - u);
            var n = new Vector2(-g.Dir.y, g.Dir.x);
            for (int lane = -1; lane <= 1; lane++)
            {
                float reach = lane == 0 ? 380f : 270f, side = lane * (44f + 26f * go), fade = (1f - u * u) * (lane == 0 ? 0.95f : 0.75f);
                for (int i = 0; i < _gustP.Length; i++)
                {
                    float t = i / (float)(_gustP.Length - 1), s = Mathf.Lerp(-90f, reach, Mathf.Lerp(go * 0.55f, go, t));
                    _gustP[i] = g.At * k + g.Dir * s + n * (side * (1f + 0.35f * t) + lane * 26f * Mathf.Sin(t * Mathf.PI));
                    _gustW[i] = (lane == 0 ? 30f : 19f) * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 1.6f)) * (1f - 0.6f * u) + 1f;
                    _gustC[i] = new Color(g.Tint.r, g.Tint.g, g.Tint.b, fade * t);
                }
                _air.Stroke(_gustP, 0, _gustP.Length - 1, _gustW, _gustC, true);
                for (int i = 0; i < _gustP.Length; i++)
                {
                    _gustW[i] *= 0.36f;
                    _gustC[i] = new Color(1f, 1f, 1f, _gustC[i].a);
                }
                _air.Stroke(_gustP, 0, _gustP.Length - 1, _gustW, _gustC, false);
            }
        }

        /// <summary>Chữ ngắn bay lên ở chỗ nhấc tay (chưa mở, đang hồi, gần giống...).</summary>
        public void Say(Vector2 at, string text, Color c)
        {
            float k = K;
            var f = new Flash { Life = 0.8f, Root = Ui.Node(_canvas.transform, "Say") };
            f.Root.anchorMin = f.Root.anchorMax = Vector2.zero;
            f.Root.anchoredPosition = at * k + new Vector2(0f, 80f);
            f.Root.sizeDelta = new Vector2(560f, 60f);
            f.Label = Ui.Fit(BattleUi.Outlined(f.Root, text, 34, c, TextAnchor.MiddleCenter, 2.5f), 18);
            Ui.Stretch(f.Label.rectTransform);
            f.Drift = new Vector2(0f, 110f);
            _flashes.Add(f);
        }

        // ------------------------------------------------------------------ mỗi frame

        private void Update()
        {
            float dt = Time.unscaledDeltaTime, k = K, now = Time.unscaledTime;
            _air.Begin();
            foreach (Gust g in _gusts) DrawGust(g, k);
            _finger.Tick(_air, dt, now);
            for (int i = _gusts.Count - 1; i >= 0; i--)
                if ((_gusts[i].T += dt) >= GustSeconds) _gusts.RemoveAt(i);
            _air.Commit();

            // bảng ấn: hiện dần / ẩn dần; đang chạm thì mờ hẳn để không che, vẫn đủ thấy để vẽ theo
            float want = _guideT > 0f ? (_down ? 0.35f : 1f) : 0f;
            _guideA = Mathf.MoveTowards(_guideA, want, dt * (want > _guideA ? 4f : 2.5f));
            bool shown = _guideA > 0.01f;
            if (_guideRoot.gameObject.activeSelf != shown) _guideRoot.gameObject.SetActive(shown);
            if (shown)
            {
                _guide.Alpha = _guideA;
                _guide.Held = _down;
                _guide.Tick(dt);
                _guideLabel.color = new Color(Gold.r, Gold.g, Gold.b, _guideA);
                _guideHow.color = new Color(1f, 1f, 1f, 0.9f * _guideA);
                _guideBack.color = new Color(0.12f, 0.07f, 0.03f, 0.42f * _guideA);
                _guideRoot.localScale = Vector3.one * (_guideScale * (0.96f + 0.04f * _guideA));
            }

            TickTrace(dt, k, now);
            for (int i = _flashes.Count - 1; i >= 0; i--)
            {
                Flash f = _flashes[i];
                f.T += dt;
                float u = Mathf.Clamp01(f.T / f.Life), a = 1f - u * u;
                f.Root.anchoredPosition += f.Drift * dt * (1f - u);
                if (f.Glyph != null)
                {
                    f.Glyph.Alpha = a;
                    f.Glyph.Tick(dt);
                    f.Glyph.Root.localScale = Vector3.one * (u < 0.15f ? 0.85f + u / 0.15f * 0.3f : 1.15f - 0.35f * (u - 0.15f));
                }
                if (f.Wave != null)   // vòng phép bung ra + chớp giữa nét + sao văng
                {
                    float open = 1f - (1f - u) * (1f - u) * (1f - u), flash = Mathf.Clamp01(1f - u * 4f);
                    f.Bits.Tick(dt);
                    f.Wave.Begin();
                    f.Wave.Dab(Vector2.zero, f.Size * 1.7f, new Color(f.Tint.r, f.Tint.g, f.Tint.b, 0.45f * (1f - u)));
                    f.Wave.Dab(Vector2.zero, f.Size * 1.2f, new Color(1f, 1f, 1f, 0.7f * flash));
                    f.Wave.Dab(Vector2.zero, f.Size * (0.8f + 0.75f * open), new Color(f.Tint.r, f.Tint.g, f.Tint.b, 0.95f * (1f - u)), LightCanvas.Cell.Seal, 60f * open);
                    f.Wave.Dab(Vector2.zero, f.Size * (0.6f + 1.3f * open), new Color(1f, 1f, 1f, 0.6f * (1f - u) * (1f - u)), LightCanvas.Cell.Ring);
                    f.Bits.Draw(f.Wave, 1f);
                    f.Wave.Commit();
                }
                if (f.Label != null) f.Label.color = new Color(f.Label.color.r, f.Label.color.g, f.Label.color.b, a);
                if (u < 1f) continue;
                Destroy(f.Root.gameObject);
                _flashes.RemoveAt(i);
            }
        }
    }
}
