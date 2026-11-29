using System;
using System.Collections.Generic;
using PawFit.Core.Audio;
using PawFit.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawFit.Battle.View
{
    /// <summary>Màu vết ngón tay sau khi nhấc tay: nhận chiêu (vàng) / vuốt sai (đỏ) / không tính (xám).</summary>
    public enum StrokeTint { Ok, Wrong, Ignored }

    /// <summary>1 ô chiêu ở góc dưới (Phase 11.2): ký hiệu nét vuốt + tên chiêu theo hệ; chưa mở thì mờ + "mở khi lên ...".</summary>
    public struct SkillChip
    {
        public string Glyph, Name, Unlock;
        public bool Locked;
    }

    /// <summary>
    /// Giao diện màn đấu (màn ngang, uGUI dựng bằng code). Trận thật: 2 vạch HP mờ + vạch Nộ + vạch thời gian mảnh,
    /// vạch hồi chiêu dưới vạch của mình, chữ combo 2 bên;
    /// Mode Huấn luyện thêm: tên chiêu đang học + 10 chấm tiến độ, bóng mờ nét vuốt, gợi ý (không có Nộ).
    /// Thêm vết ngón tay khi vuốt (đổi màu báo nhận / sai) và thẻ kết quả cuối trận.
    /// </summary>
    public sealed class BattleHud : MonoBehaviour
    {
        public static readonly string[] SkillNames = { "Nhanh (vuốt ngang)", "Mạnh (vuốt lên)", "Chiêu riêng (vuốt V)", "Tuyệt chiêu (vuốt Z)" };

        private static readonly Color RageColor = new Color(1f, 0.62f, 0.2f, 0.8f);
        private static readonly Color BarBack = new Color(0f, 0f, 0f, 0.3f);

        // đường bóng mờ của từng chiêu trong khung 0..1 (y hướng lên); 4 = đỡ (vuốt xuống)
        private static readonly Vector2[][] Ghosts =
        {
            new[] { new Vector2(0f, 0.5f), new Vector2(1f, 0.5f) },
            new[] { new Vector2(0.5f, 0f), new Vector2(0.5f, 1f) },
            new[] { new Vector2(0f, 1f), new Vector2(0.5f, 0f), new Vector2(1f, 1f) },
            new[] { new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(1f, 0f) },
            new[] { new Vector2(0.5f, 1f), new Vector2(0.5f, 0f) },
        };

        private Canvas _canvas;
        private Font _font;
        private RectTransform _hpFill0, _hpFill1, _timeFill;
        private Text _lessonText, _hint, _big;
        private Image[] _dots;
        private RectTransform _ghostRoot, _ghostRunner;
        private readonly List<RectTransform> _ghostDots = new List<RectTransform>();
        private int _ghostSkill = -1;
        private float _hintT, _bigT;
        private readonly List<(RectTransform rt, float t)> _trail = new List<(RectTransform, float)>();
        private RectTransform _button;
        private GameObject _result;
        private RectTransform _rageFill0, _rageFill1, _readyFill;
        private readonly Image[] _rageBacks = new Image[2];
        private readonly Image[] _rageImgs = new Image[2];
        private Image _readyImg;
        private Text _rageText0, _rageText1;
        private readonly float[] _rageFlash = new float[2];
        private readonly bool[] _rageFull = new bool[2];
        private Text _combo0, _combo1;
        private float _comboT0, _comboT1;
        private Image _dim;
        private float _dimT;
        private readonly List<RectTransform> _chipRects = new List<RectTransform>();
        private readonly List<Image> _chipBacks = new List<Image>();
        private readonly List<bool> _chipLocked = new List<bool>();
        private readonly float[] _chipFlash = new float[5];
        private bool _ultReady;
        private RectTransform _autoButton;
        private Image _autoBack;
        private Text _autoLabel, _tactic;
        private float _nameY;

        public bool ResultShown => _result != null;

        public static BattleHud Create(Transform parent, bool training, string leftName, string rightName, Action onButton)
        {
            var go = new GameObject("BattleUI");
            go.transform.SetParent(parent, false);
            var hud = go.AddComponent<BattleHud>();
            hud.Build(training, leftName, rightName, onButton);
            return hud;
        }

        private void Build(bool training, string leftName, string rightName, Action onButton)
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 40;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            Transform root = transform;

            // màn tối mờ khi tung Tuyệt chiêu (dưới mọi chữ / vạch)
            RectTransform dim = Panel(root, "Dim", new Color(0f, 0f, 0f, 0f));
            dim.anchorMin = Vector2.zero;
            dim.anchorMax = Vector2.one;
            dim.offsetMin = dim.offsetMax = Vector2.zero;
            _dim = dim.GetComponent<Image>();
            _dim.raycastTarget = false;

            // 2 vạch HP mờ trên cùng (trái: thú, phải: đối thủ) + vạch Nộ + vạch thời gian mảnh ở giữa
            _hpFill0 = Bar(root, new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(620f, 18f), new Color(0.6f, 1f, 0.7f, 0.55f), true);
            _hpFill1 = Bar(root, new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(620f, 18f), new Color(1f, 0.7f, 0.6f, 0.55f), false);
            float nameY = -70f;
            if (!training)
            {
                _timeFill = Bar(root, new Vector2(0.5f, 1f), new Vector2(-200f, -20f), new Vector2(400f, 6f), new Color(1f, 1f, 1f, 0.4f), true);
                _rageFill0 = Bar(root, new Vector2(0f, 1f), new Vector2(40f, -64f), new Vector2(420f, 12f), RageColor, true);
                _rageFill1 = Bar(root, new Vector2(1f, 1f), new Vector2(-40f, -64f), new Vector2(420f, 12f), RageColor, false);
                _rageBacks[0] = _rageFill0.parent.GetComponent<Image>();
                _rageBacks[1] = _rageFill1.parent.GetComponent<Image>();
                _rageImgs[0] = _rageFill0.GetComponent<Image>();
                _rageImgs[1] = _rageFill1.GetComponent<Image>();
                _rageText0 = Label(root, "", 24, new Vector2(0f, 1f), new Vector2(475f, -70f), new Vector2(330f, 30f), TextAnchor.UpperLeft, RageColor);
                _rageText1 = Label(root, "", 24, new Vector2(1f, 1f), new Vector2(-475f, -70f), new Vector2(330f, 30f), TextAnchor.UpperRight, RageColor);
                _readyFill = Bar(root, new Vector2(0f, 1f), new Vector2(40f, -82f), new Vector2(420f, 6f), new Color(1f, 1f, 1f, 0.35f), true);
                _readyImg = _readyFill.GetComponent<Image>();
                SetRage(0f, 0f);
                nameY = -110f;
            }
            _nameY = nameY;
            Label(root, leftName, 26, new Vector2(0f, 1f), new Vector2(40f, nameY), new Vector2(620f, 36f), TextAnchor.UpperLeft, new Color(1f, 1f, 1f, 0.7f));
            Label(root, rightName, 26, new Vector2(1f, 1f), new Vector2(-40f, nameY), new Vector2(620f, 36f), TextAnchor.UpperRight, new Color(1f, 1f, 1f, 0.7f));
            _combo0 = Label(root, "", 58, new Vector2(0f, 1f), new Vector2(60f, -190f), new Vector2(560f, 80f), TextAnchor.UpperLeft, new Color(1f, 0.85f, 0.3f));
            _combo1 = Label(root, "", 58, new Vector2(1f, 1f), new Vector2(-60f, -190f), new Vector2(560f, 80f), TextAnchor.UpperRight, new Color(1f, 0.6f, 0.5f));
            _combo0.fontStyle = _combo1.fontStyle = FontStyle.Bold;

            _hint = Label(root, "", 40, new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(1400f, 60f), TextAnchor.MiddleCenter, Color.white);
            _big = Label(root, "", 72, new Vector2(0.5f, 0.5f), new Vector2(0f, 180f), new Vector2(1600f, 110f), TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.45f));
            _big.fontStyle = FontStyle.Bold;

            if (training)
            {
                _lessonText = Label(root, "", 34, new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1400f, 50f), TextAnchor.MiddleCenter, Color.white);
                _dots = new Image[10];
                for (int i = 0; i < _dots.Length; i++)
                    _dots[i] = Box(root, new Vector2(0.5f, 0f), new Vector2(-225f + i * 50f, 95f), new Vector2(30f, 30f), new Color(1f, 1f, 1f, 0.25f));
                _ghostRoot = new GameObject("Ghost", typeof(RectTransform)).GetComponent<RectTransform>();
                _ghostRoot.SetParent(root, false);
                Place(_ghostRoot, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(360f, 260f));
            }
            _button = Button(root, training ? "Xong" : "Bỏ cuộc", new Vector2(1f, 0f), new Vector2(-150f, 70f), new Vector2(220f, 80f), onButton);
        }

        /// <summary>Chạm này rơi vào nút (để không tính là vuốt).</summary>
        public bool IsOverButton(Vector2 screen) =>
            (_button != null && RectTransformUtility.RectangleContainsScreenPoint(_button, screen, null)) ||
            (_autoButton != null && RectTransformUtility.RectangleContainsScreenPoint(_autoButton, screen, null)) || _result != null;

        /// <summary>Nút "Bé tự đánh" (Phase 14.2, trên nút Bỏ cuộc) + dòng chiến thuật của bé dưới tên bé.</summary>
        public void ShowAuto(Action onToggle)
        {
            if (_autoButton != null) return;
            _autoButton = Button(transform, "Bé tự đánh", new Vector2(1f, 0f), new Vector2(-170f, 165f), new Vector2(260f, 80f), onToggle);
            _autoBack = _autoButton.GetComponent<Image>();
            _autoLabel = _autoButton.GetComponentInChildren<Text>();
            _autoLabel.fontSize = 32;
            _tactic = Label(transform, "", 24, new Vector2(0f, 1f), new Vector2(40f, _nameY - 34f), new Vector2(760f, 32f), TextAnchor.UpperLeft,
                            new Color(1f, 0.88f, 0.5f, 0.9f));
            SetAuto(false, null);
        }

        /// <summary>Bé đang tự đánh không + đang theo chiến thuật nào (null = giữ dòng cũ).</summary>
        public void SetAuto(bool on, string tactic)
        {
            if (_autoButton == null) return;
            _autoLabel.text = on ? "Bé đang tự đánh" : "Bé tự đánh";
            _autoBack.color = on ? new Color(1f, 0.86f, 0.45f, 0.95f) : new Color(1f, 1f, 1f, 0.85f);
            if (tactic != null) _tactic.text = "Bé tính: " + tactic;
            _tactic.enabled = on;
        }

        public void SetHp(float left01, float right01)
        {
            SetFill(_hpFill0, left01);
            SetFill(_hpFill1, right01);
        }

        public void SetTime(float left01)
        {
            if (_timeFill != null) SetFill(_timeFill, left01);
        }

        /// <summary>Vạch Nộ 2 bên (0..1). Đầy thì vạch sáng nhấp nháy + chữ "NỘ ĐẦY".</summary>
        public void SetRage(float left01, float right01)
        {
            if (_rageFill0 == null) return;
            SetFill(_rageFill0, left01);
            SetFill(_rageFill1, right01);
            _rageFull[0] = left01 >= 0.999f;
            _rageFull[1] = right01 >= 0.999f;
            _rageText0.text = _rageFull[0] ? "NỘ ĐẦY · vuốt Z!" : "";
            _rageText1.text = _rageFull[1] ? "NỘ ĐẦY" : "";
        }

        /// <summary>Vuốt Z lúc chưa đầy Nộ: vạch Nộ của bên đó chớp đỏ.</summary>
        public void FlashRage(int side)
        {
            if (side == 0 || side == 1) _rageFlash[side] = 0.45f;
        }

        /// <summary>Vạch hồi chiêu dưới vạch Nộ của mình: đầy + sáng = đánh được ngay.</summary>
        public void SetReady(float ready01)
        {
            if (_readyFill == null) return;
            SetFill(_readyFill, ready01);
            _readyImg.color = ready01 >= 0.999f ? new Color(1f, 1f, 1f, 0.85f) : new Color(1f, 1f, 1f, 0.3f);
        }

        /// <summary>Chữ combo bên trái (mình) / phải (đối thủ), nảy to lên mỗi đòn nối.</summary>
        public void Combo(int side, int count)
        {
            if (count < 2) return;
            Text t = side == 0 ? _combo0 : _combo1;
            t.text = "x" + count + " COMBO";
            t.transform.localScale = Vector3.one * 1.45f;
            if (side == 0) _comboT0 = 1.2f;
            else _comboT1 = 1.2f;
        }

        /// <summary>Nhấc tay xong: đổi màu cả vết vuốt (và giữ lâu hơn chút) để thấy nét đã được nhận hay chưa.</summary>
        public void TintTrail(StrokeTint tint)
        {
            Color c = tint == StrokeTint.Ok ? new Color(1f, 0.85f, 0.3f, 0.95f)
                    : tint == StrokeTint.Wrong ? new Color(1f, 0.35f, 0.3f, 0.95f) : new Color(0.7f, 0.7f, 0.7f, 0.6f);
            for (int i = 0; i < _trail.Count; i++)
            {
                (RectTransform rt, float t) = _trail[i];
                rt.GetComponent<Image>().color = c;
                _trail[i] = (rt, Mathf.Max(t, 0.3f));
            }
        }

        /// <summary>Huấn luyện: chiêu đang học + tiến độ. skill = -1: đã thuộc cả 4 (tập tự do).</summary>
        public void SetLesson(int skill, int progress, int needed, bool slowMo)
        {
            if (_lessonText == null) return;
            _lessonText.text = skill >= 0 ? "Đang học: " + SkillNames[skill] + "  " + Mathf.Min(progress, needed) + "/" + needed
                                          : "Đã thuộc cả 4 chiêu — tập tự do";
            for (int i = 0; i < _dots.Length; i++)
                _dots[i].color = skill >= 0 && i < progress ? new Color(1f, 0.85f, 0.3f, 0.95f) : new Color(1f, 1f, 1f, 0.25f);
            ShowGhost(slowMo ? 4 : skill);   // hình nộm đang vung đòn: chỉ cách vuốt xuống để đỡ
        }

        public void Hint(string text, float seconds = 1.6f)
        {
            _hint.text = text;
            _hintT = seconds;
        }

        public void Big(string text, float seconds = 1.6f)
        {
            _big.text = text;
            _bigT = seconds;
        }

        /// <summary>Tối màn trong bấy nhiêu giây (Tuyệt chiêu: làm nổi hiệu ứng sáng).</summary>
        public void Dim(float seconds) => _dimT = Mathf.Max(_dimT, seconds);

        /// <summary>
        /// Hàng ô chiêu ở góc dưới bên trái (trận thật, không có ở Mode Huấn luyện): 0 cắn, 1 húc, 2 chiêu hệ, 3 Tuyệt chiêu, 4 đỡ.
        /// Chiêu chưa mở (bé chưa lớn tới) thì mờ đi + dòng "mở khi lên ...".
        /// </summary>
        public void SetSkills(IReadOnlyList<SkillChip> chips)
        {
            foreach (RectTransform rt in _chipRects) Destroy(rt.gameObject);
            _chipRects.Clear();
            _chipBacks.Clear();
            _chipLocked.Clear();
            const float w = 232f, h = 82f, gap = 10f;
            for (int i = 0; i < chips.Count && i < _chipFlash.Length; i++)
            {
                SkillChip c = chips[i];
                RectTransform rt = Panel(transform, "Chip", c.Locked ? new Color(0f, 0f, 0f, 0.22f) : new Color(0f, 0f, 0f, 0.38f));
                Place(rt, Vector2.zero, new Vector2(30f + w * 0.5f + i * (w + gap), 30f + h * 0.5f), new Vector2(w, h));
                rt.GetComponent<Image>().raycastTarget = false;
                Color ink = c.Locked ? new Color(1f, 1f, 1f, 0.32f) : new Color(1f, 1f, 1f, 0.92f);
                Text glyph = Label(rt, c.Glyph, 38, new Vector2(0f, 0.5f), new Vector2(42f, 0f), new Vector2(70f, 60f), TextAnchor.MiddleCenter, ink);
                glyph.fontStyle = FontStyle.Bold;
                Label(rt, c.Name, 24, new Vector2(0f, 0.5f), new Vector2(150f, c.Locked ? 10f : 0f), new Vector2(150f, 60f), TextAnchor.MiddleCenter, ink);
                if (c.Locked && !string.IsNullOrEmpty(c.Unlock))
                    Label(rt, c.Unlock, 19, new Vector2(0f, 0.5f), new Vector2(150f, -22f), new Vector2(160f, 30f), TextAnchor.MiddleCenter, new Color(1f, 0.78f, 0.45f, 0.85f));
                _chipRects.Add(rt);
                _chipBacks.Add(rt.GetComponent<Image>());
                _chipLocked.Add(c.Locked);
            }
        }

        /// <summary>Vừa dùng chiêu ở ô `index`: ô sáng lên + nảy.</summary>
        public void FlashSkill(int index)
        {
            if (index >= 0 && index < _chipFlash.Length) _chipFlash[index] = 1f;
        }

        /// <summary>Tuyệt chiêu dùng được ngay (đầy Nộ + đã mở): ô Z nhấp nháy cam.</summary>
        public void SetUltimateReady(bool ready) => _ultReady = ready;

        /// <summary>Vết ngón tay khi đang vuốt.</summary>
        public void TrailAt(Vector2 screen)
        {
            if (_canvas == null) return;
            Image dot = Box(transform, Vector2.zero, Vector2.zero, new Vector2(18f, 18f), new Color(1f, 1f, 1f, 0.8f));
            var rt = (RectTransform)dot.transform;
            float k = _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f;
            rt.anchoredPosition = screen * k;
            _trail.Add((rt, 0.35f));
        }

        /// <summary>Thẻ kết quả: nút "Về vườn"; có `secondLabel` thì thêm nút thứ 2 bên cạnh (vd "Đánh lại").</summary>
        public void ShowResult(string title, string body, Action onClose, string secondLabel = null, Action onSecond = null)
        {
            if (_result != null) return;
            RectTransform dim = Panel(transform, "Result", new Color(0f, 0f, 0f, 0.5f));
            dim.anchorMin = Vector2.zero;
            dim.anchorMax = Vector2.one;
            dim.offsetMin = dim.offsetMax = Vector2.zero;
            RectTransform card = Panel(dim, "Card", new Color(0.98f, 0.97f, 0.94f, 1f));
            Place(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 560f));
            Text t = Label(card, title, 72, new Vector2(0.5f, 0.5f), new Vector2(0f, 180f), new Vector2(860f, 110f), TextAnchor.MiddleCenter, new Color(0.25f, 0.2f, 0.2f));
            t.fontStyle = FontStyle.Bold;
            Label(card, body, 36, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(820f, 220f), TextAnchor.MiddleCenter, new Color(0.3f, 0.28f, 0.3f));
            if (string.IsNullOrEmpty(secondLabel))
                Button(card, "Về vườn", new Vector2(0.5f, 0.5f), new Vector2(0f, -190f), new Vector2(380f, 110f), onClose);
            else
            {
                Button(card, "Về vườn", new Vector2(0.5f, 0.5f), new Vector2(-200f, -190f), new Vector2(360f, 110f), onClose);
                Button(card, secondLabel, new Vector2(0.5f, 0.5f), new Vector2(200f, -190f), new Vector2(360f, 110f), onSecond);
            }
            _result = dim.gameObject;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _dimT = Mathf.Max(0f, _dimT - dt);
            Color dc = _dim.color;
            dc.a = Mathf.MoveTowards(dc.a, _dimT > 0f ? 0.42f : 0f, dt * (_dimT > 0f ? 2.5f : 1.5f));
            _dim.color = dc;
            for (int i = 0; i < _chipRects.Count; i++)
            {
                _chipFlash[i] = Mathf.Max(0f, _chipFlash[i] - dt * 2.5f);
                bool ult = i == 3 && _ultReady && !_chipLocked[i];
                float glow = ult ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f) : 0f;
                Color baseC = _chipLocked[i] ? new Color(0f, 0f, 0f, 0.22f) : new Color(0f, 0f, 0f, 0.38f);
                Color hot = ult ? new Color(1f, 0.55f, 0.15f, 0.55f) : new Color(1f, 0.85f, 0.4f, 0.6f);
                _chipBacks[i].color = Color.Lerp(baseC, hot, Mathf.Max(_chipFlash[i], glow * 0.8f));
                _chipRects[i].localScale = Vector3.one * (1f + 0.12f * _chipFlash[i]);
            }
            if (_hintT > 0f && (_hintT -= dt) <= 0f) _hint.text = "";
            if (_bigT > 0f && (_bigT -= dt) <= 0f) _big.text = "";
            if (_comboT0 > 0f && (_comboT0 -= dt) <= 0f) _combo0.text = "";
            if (_comboT1 > 0f && (_comboT1 -= dt) <= 0f) _combo1.text = "";
            _combo0.transform.localScale = Vector3.MoveTowards(_combo0.transform.localScale, Vector3.one, dt * 4f);
            _combo1.transform.localScale = Vector3.MoveTowards(_combo1.transform.localScale, Vector3.one, dt * 4f);
            if (_rageFill0 != null)
            {
                float glow = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 9f);   // đầy Nộ: nhấp nháy
                for (int i = 0; i < 2; i++)
                {
                    _rageFlash[i] = Mathf.Max(0f, _rageFlash[i] - dt);
                    _rageBacks[i].color = _rageFlash[i] > 0f ? new Color(0.9f, 0.15f, 0.1f, 0.75f) : BarBack;
                    _rageImgs[i].color = _rageFull[i] ? new Color(1f, 0.75f + 0.2f * glow, 0.3f, glow) : RageColor;
                }
            }
            for (int i = _trail.Count - 1; i >= 0; i--)
            {
                (RectTransform rt, float t) = _trail[i];
                t -= dt;
                if (t <= 0f)
                {
                    Destroy(rt.gameObject);
                    _trail.RemoveAt(i);
                    continue;
                }
                rt.localScale = Vector3.one * (t / 0.35f);
                _trail[i] = (rt, t);
            }
            if (_ghostRunner != null && _ghostSkill >= 0)   // chấm sáng chạy theo đường bóng mờ
            {
                Vector2[] path = Ghosts[_ghostSkill];
                float u = (Time.unscaledTime * 0.7f) % 1f;
                _ghostRunner.anchoredPosition = PointOnPath(path, u);
            }
        }

        private void ShowGhost(int skill)
        {
            if (_ghostRoot == null || skill == _ghostSkill) return;
            _ghostSkill = skill;
            foreach (RectTransform d in _ghostDots) Destroy(d.gameObject);
            _ghostDots.Clear();
            if (_ghostRunner != null) Destroy(_ghostRunner.gameObject);
            _ghostRunner = null;
            if (skill < 0) return;
            Vector2[] path = Ghosts[skill];
            Color c = skill == 4 ? new Color(0.6f, 0.85f, 1f, 0.45f) : new Color(1f, 1f, 1f, 0.35f);
            for (int i = 0; i <= 24; i++)
            {
                Image dot = Box(_ghostRoot, new Vector2(0.5f, 0.5f), PointOnPath(path, i / 24f), new Vector2(16f, 16f), c);
                _ghostDots.Add((RectTransform)dot.transform);
            }
            _ghostRunner = (RectTransform)Box(_ghostRoot, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f),
                                              skill == 4 ? new Color(0.6f, 0.85f, 1f, 0.95f) : new Color(1f, 0.9f, 0.4f, 0.95f)).transform;
        }

        /// <summary>Điểm ở vị trí u (0..1) theo chiều dài đường gấp khúc, đổi ra tọa độ trong khung bóng mờ.</summary>
        private Vector2 PointOnPath(Vector2[] path, float u)
        {
            float total = 0f;
            for (int i = 1; i < path.Length; i++) total += Vector2.Distance(path[i - 1], path[i]);
            float want = u * total;
            for (int i = 1; i < path.Length; i++)
            {
                float seg = Vector2.Distance(path[i - 1], path[i]);
                if (want <= seg || i == path.Length - 1)
                {
                    Vector2 p = Vector2.Lerp(path[i - 1], path[i], seg > 0f ? Mathf.Clamp01(want / seg) : 0f);
                    Vector2 size = _ghostRoot.sizeDelta;
                    return new Vector2((p.x - 0.5f) * size.x, (p.y - 0.5f) * size.y);
                }
                want -= seg;
            }
            return Vector2.zero;
        }

        // ------------------------------------------------------------------ dựng UI

        private static void SetFill(RectTransform fill, float v)
        {
            if (fill == null) return;
            Vector3 s = fill.localScale;
            s.x = Mathf.Clamp01(v);
            fill.localScale = s;
        }

        private RectTransform Bar(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color fill, bool leftToRight)
        {
            RectTransform bg = Panel(parent, "Bar", new Color(0f, 0f, 0f, 0.3f));
            Place(bg, anchor, pos, size);
            bg.pivot = new Vector2(leftToRight ? 0f : 1f, 1f);
            bg.anchoredPosition = pos;
            RectTransform f = Panel(bg, "Fill", fill);
            f.anchorMin = Vector2.zero;
            f.anchorMax = Vector2.one;
            f.offsetMin = f.offsetMax = Vector2.zero;
            f.pivot = new Vector2(leftToRight ? 0f : 1f, 0.5f);   // co về phía đầu vạch
            return f;
        }

        private Image Box(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color c)
        {
            RectTransform rt = Panel(parent, "Dot", c);
            Place(rt, anchor, pos, size);
            Image img = rt.GetComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        private RectTransform Button(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Action onClick)
        {
            RectTransform rt = Panel(parent, "Button", new Color(1f, 1f, 1f, 0.85f));
            Place(rt, anchor, pos, size);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = rt.GetComponent<Image>();
            b.onClick.AddListener(() =>
            {
                Sfx.Play(SoundId.UiTap, 0.3f);
                onClick?.Invoke();
            });
            Label(rt, label, 38, new Vector2(0.5f, 0.5f), Vector2.zero, size, TextAnchor.MiddleCenter, new Color(0.2f, 0.2f, 0.25f));
            return rt;
        }

        private Text Label(Transform parent, string text, int size, Vector2 anchor, Vector2 pos, Vector2 box, TextAnchor align, Color color)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            Place(rt, anchor, pos, box);
            rt.pivot = new Vector2(align == TextAnchor.UpperLeft ? 0f : align == TextAnchor.UpperRight ? 1f : 0.5f, 0.5f);
            rt.anchoredPosition = pos;
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        private static RectTransform Panel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>().color = color;
            return (RectTransform)go.transform;
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
