using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Giao diện màn Săn quái kiểu mới (màn DỌC, Phase 11.4; Phase 18 làm lại theo bộ giao diện chung): thẻ kính trên cùng
    /// (huy hiệu hệ của bé, tên, máu có vệt hụt, đợt quái), nút Bỏ cuộc, thanh máu trùm. Cần điều khiển hiện ở chỗ ngón tay chạm.
    /// 3 nút chiêu tròn ở góc phải dưới (chiêu hệ / thủ hệ / Tuyệt chiêu): vòng tối quét dần = đang hồi chiêu, chưa mở thì xám + ổ khóa
    /// + "mở khi lên …", nút Tuyệt chiêu có vòng Nộ quanh nút + nhấp nháy khi đầy. Chữ lớn / gợi ý giữa màn, thẻ kết quả tới 3 nút.
    /// Phase 24: nút Vồ to nhất ở góc dưới (đòn nặng riêng của loài, tỏa vàng khi có quái đang hở), số chuỗi đòn bên phải,
    /// dòng mục tiêu màn dưới thẻ trên cùng (hái quả x/N, máu tổ chim...), thanh thế đứng dưới máu trùm / quái đầu đàn.
    /// Chỉ hiển thị, không có luật.
    /// </summary>
    public sealed partial class HuntHud : MonoBehaviour
    {
        private static readonly Color RageColor = Prim.Hex("#FF9F43");
        private static readonly Color MyHp = Prim.Hex("#5BE08F");
        private static readonly Color BossHp = Prim.Hex("#FF6B6B");
        private static readonly Color PoiseColor = Prim.Hex("#FFD36B");
        private static readonly Color WardColor = Prim.Hex("#8FD3FF");

        private sealed class SkillButton
        {
            public Button Button;
            public RectTransform Root;
            public Image Icon, Cooldown;
            public Text Name, Lock;
            public Image RageFill, RageGlow, OpenGlow;
            public UiStyle Style;
            public UiIcon Glyph, Shown;
            public bool Locked = true, Ready, Styled;
            public float Flash, LastCooldown;
            public RuneGlyph Rune;   // G60: ấn cần vẽ để tung chiêu này (góc trên nút)
        }

        private Canvas _canvas;
        private RectTransform _safe, _quit, _bossRoot;
        private UiBar _hp, _boss, _poise, _goalBar;
        private Text _wave, _bossName, _hint, _big, _combo, _goal;
        private Image _goalBox;
        private RectTransform _comboRoot;
        private float _comboPop, _comboFade, _poiseFlash;
        private bool _open;
        private Image _hintBox, _el, _elIcon;
        private BattleUi.Stick _stick;
        private bool _parry;
        private Image[] _rollPips;
        private Text _rollTag;
        private readonly SkillButton[] _buttons = new SkillButton[4];
        private GameObject _result;
        private float _hintT, _bigT;
        private bool _rageFull;

        // Phase 27 mốc 3: nút Tự đánh (bé đánh theo cách bạn dạy). Chưa dạy đủ thì xám + khóa + tiến độ x/N.
        private Button _auto;
        private RectTransform _autoRoot;
        private UiBar _autoBar;
        private int _autoState = -1, _autoTaught = -1;

        public bool ResultShown => _result != null;

        private CanvasGroup _group;

        /// <summary>Mờ cả HUD khi quay cận mặt (G72); 1 = hiện đủ. Đang mờ thì các nút không nhận chạm.</summary>
        public void Fade(float alpha)
        {
            if (_group == null) _group = _canvas.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = alpha;
            _group.blocksRaycasts = _group.interactable = alpha > 0.6f;
        }

        // bong bóng "Mẹo" hướng dẫn lần đầu (HuntTutorial): không chặn chạm, trận vẫn chạy
        private RectTransform _tipRoot;
        private Text _tip;
        private float _tipPop;

        /// <summary>onSkill / onDefend / onUltimate / onPounce: bấm 4 nút chiêu.</summary>
        /// <summary>onAuto: bấm nút Tự đánh (null = không có nút).</summary>
        public static HuntHud Create(Transform parent, string petName, Action onQuit, Action onSkill, Action onDefend, Action onUltimate, Action onPounce,
                                     Action onAuto = null)
        {
            var go = new GameObject("HuntUI");
            go.transform.SetParent(parent, false);
            var hud = go.AddComponent<HuntHud>();
            hud.Build(petName, onQuit, onSkill, onDefend, onUltimate, onPounce);
            if (onAuto != null) hud.BuildAuto(onAuto);
            return hud;
        }

        /// <summary>Nút Tự đánh ở góc trái dưới, thanh tiến độ dạy bé ngay dưới chữ.</summary>
        private void BuildAuto(Action onAuto)
        {
            _auto = Ui.Button(_safe, "Tự đánh", UiStyle.Stone, new Vector2(300f, 104f), UiIcon.Lock, 30, -1f, "Auto");
            _autoRoot = (RectTransform)_auto.transform;
            Ui.Place(_autoRoot, new Vector2(0f, 0f), new Vector2(190f, 130f), new Vector2(300f, 104f));
            _auto.onClick.AddListener(() => onAuto?.Invoke());
            _autoBar = Ui.Bar(_autoRoot, new Vector2(240f, 14f), UiTheme.Gold, new Color(0f, 0f, 0f, 0.35f), false, "Taught");
            Ui.Place((RectTransform)_autoBar.transform, new Vector2(0.5f, 0f), new Vector2(0f, -14f), new Vector2(240f, 14f));
        }

        /// <summary>
        /// Trạng thái nút Tự đánh: chưa dạy đủ = xám + ổ khóa + "taught/need" + thanh tiến độ; đủ = nút xanh "Tự đánh";
        /// đang tự đánh = nút vàng "Bé tự đánh".
        /// </summary>
        public void SetAuto(bool canAuto, bool on, int taught, int need)
        {
            if (_auto == null) return;
            int state = !canAuto ? 0 : on ? 2 : 1;
            if (state == _autoState && taught == _autoTaught) return;
            _autoState = state;
            _autoTaught = taught;
            UiButtonLook look = _auto.GetComponent<UiButtonLook>();
            Ui.Restyle(_auto, state == 0 ? UiStyle.Stone : state == 1 ? UiStyle.Mint : UiStyle.Gold);
            if (look != null && look.Icon != null) look.Icon.sprite = UiIcons.Get(state == 0 ? UiIcon.Lock : state == 1 ? UiIcon.Play : UiIcon.Pause);
            Ui.SetLabel(_auto, state == 0 ? "Tự đánh " + Mathf.Min(taught, need) + "/" + need : state == 1 ? "Tự đánh" : "Bé tự đánh");
            _autoBar.gameObject.SetActive(state == 0);
            _autoBar.Set(need > 0 ? Mathf.Clamp01(taught / (float)need) : 1f);
        }

        private void Build(string petName, Action onQuit, Action onSkill, Action onDefend, Action onUltimate, Action onPounce)
        {
            _safe = Ui.Canvas("HuntCanvas", 40, out _canvas, transform);
            _stick = new BattleUi.Stick(_canvas);   // dưới mọi thứ khác
            _stick.Set(false, Vector2.zero, Vector2.zero);

            // ---- trên cùng: bé + máu + đợt quái
            RectTransform top = BattleUi.Glass(_safe, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -16f), 150f);
            _el = BattleUi.Element(top, out _elIcon, new Vector2(0f, 0.5f), new Vector2(88f, 0f), BattleElement.None);
            Text name = BattleUi.Outlined(top, petName, 34, Color.white, TextAnchor.MiddleLeft, 2f);
            Ui.Fit(name, 20);
            Ui.Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(160f + 290f, -40f), new Vector2(580f, 46f));
            _hp = Ui.Bar(top, new Vector2(580f, 36f), MyHp, new Color(0f, 0f, 0f, 0.4f), true, "Hp");
            Ui.Place((RectTransform)_hp.transform, new Vector2(0f, 1f), new Vector2(160f + 290f, -92f), new Vector2(580f, 36f));
            Image wave = Ui.Rounded(top, new Color(1f, 1f, 1f, 0.14f), 34f, "Wave");
            Ui.Place(wave.rectTransform, new Vector2(1f, 0.5f), new Vector2(-150f, 0f), new Vector2(260f, 76f));
            Image wi = Ui.Icon(wave.rectTransform, UiIcon.Sword, UiTheme.Gold, 40f);
            Ui.Place(wi.rectTransform, new Vector2(0f, 0.5f), new Vector2(38f, 0f), new Vector2(40f, 40f));
            _wave = BattleUi.Outlined(wave.rectTransform, "", 30, Color.white, TextAnchor.MiddleCenter, 2f);
            Ui.Fit(_wave, 18);
            Ui.Stretch(_wave.rectTransform, 64f, 4f, 14f, 4f);

            Button quit = Ui.Button(_safe, "Bỏ cuộc", UiStyle.Light, new Vector2(200f, 70f), UiIcon.Close, 27);
            _quit = (RectTransform)quit.transform;
            Ui.Place(_quit, new Vector2(1f, 1f), new Vector2(-120f, -16f - 150f - 52f), new Vector2(200f, 70f));
            quit.onClick.AddListener(() => onQuit?.Invoke());

            // ---- mục tiêu màn (dưới thẻ trên cùng, bên trái nút Bỏ cuộc)
            _goalBox = BattleUi.Pill(_safe, new Vector2(0f, 1f), new Vector2(330f, -16f - 150f - 52f), new Vector2(620f, 70f), "Goal");
            _goal = Ui.Fit(BattleUi.Outlined(_goalBox.rectTransform, "", 28, Color.white, TextAnchor.MiddleLeft, 2f), 18);
            Ui.Stretch(_goal.rectTransform, 26f, 4f, 26f, 4f);
            _goalBar = Ui.Bar(_goalBox.rectTransform, new Vector2(220f, 22f), WardColor, new Color(0f, 0f, 0f, 0.4f), true, "GoalBar");
            Ui.Place((RectTransform)_goalBar.transform, new Vector2(1f, 0.5f), new Vector2(-136f, 0f), new Vector2(220f, 22f));
            _goalBar.gameObject.SetActive(false);
            _goalBox.gameObject.SetActive(false);

            // ---- chuỗi đòn (giữa phải, ngang tầm mắt)
            _comboRoot = Ui.Node(_safe, "Combo");
            Ui.Place(_comboRoot, new Vector2(1f, 0.5f), new Vector2(-150f, 220f), new Vector2(260f, 140f));
            _combo = Ui.Fit(BattleUi.Outlined(_comboRoot, "", 64, Prim.Hex("#FFE27A"), TextAnchor.MiddleCenter, 3f), 28);
            Ui.Stretch(_combo.rectTransform);

            // ---- thanh máu trùm (dưới thẻ trên cùng)
            _bossRoot = Ui.Node(_safe, "Boss");
            Ui.Place(_bossRoot, new Vector2(0.5f, 1f), new Vector2(-60f, -320f), new Vector2(820f, 110f));
            Image bb = Ui.Rounded(_bossRoot, BattleUi.PillColor, 40f, "Back");
            Ui.Stretch(bb.rectTransform);
            _bossName = BattleUi.Outlined(_bossRoot, "", 32, Prim.Hex("#FFB4A8"), TextAnchor.MiddleCenter, 2f);
            Ui.Fit(_bossName, 20);
            Ui.Stretch(_bossName.rectTransform, 30f, 52f, 30f, 6f);
            _boss = Ui.Bar(_bossRoot, new Vector2(760f, 30f), BossHp, new Color(0f, 0f, 0f, 0.45f), true, "BossHp");
            Ui.Place((RectTransform)_boss.transform, new Vector2(0.5f, 0f), new Vector2(0f, 38f), new Vector2(760f, 30f));
            _poise = Ui.Bar(_bossRoot, new Vector2(760f, 12f), PoiseColor, new Color(0f, 0f, 0f, 0.4f), false, "Poise");   // thế đứng: đầy = phá thế
            Ui.Place((RectTransform)_poise.transform, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(760f, 12f));
            _bossRoot.gameObject.SetActive(false);

            // ---- giữa màn
            _big = BattleUi.Outlined(_safe, "", 74, Prim.Hex("#FFE27A"), TextAnchor.MiddleCenter, 3.5f);
            Ui.Fit(_big, 32);
            Ui.Place(_big.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 360f), new Vector2(1040f, 130f));
            _hintBox = BattleUi.Pill(_safe, new Vector2(0.5f, 0f), new Vector2(0f, 760f), new Vector2(1000f, 124f), "Hint");
            _hint = Ui.Fit(Ui.Label(_hintBox.rectTransform, "", 34, Color.white), 20);
            Ui.Stretch(_hint.rectTransform, 30f, 8f, 30f, 8f);
            _hintBox.gameObject.SetActive(false);
            BuildTip();

            // ---- 4 nút xếp quanh góc phải dưới (dễ với ngón cái): Vồ to nhất sát góc, chiêu hệ / thủ hệ / Tuyệt chiêu bao quanh
            _buttons[0] = SkillBtn(new Vector2(-420f, 150f), 196f, UiIcon.Paw, UiStyle.Mint, onSkill);
            _buttons[1] = SkillBtn(new Vector2(-150f, 430f), 196f, UiIcon.Shield, UiStyle.Teal, onDefend);
            _buttons[2] = SkillBtn(new Vector2(-385f, 405f), 220f, UiIcon.Star, UiStyle.Gold, onUltimate);
            _buttons[3] = SkillBtn(new Vector2(-160f, 180f), 236f, UiIcon.Paw, UiStyle.Coral, onPounce);
            SkillButton po = _buttons[3];
            po.OpenGlow = Ui.Img(po.Root, UiSprites.SoftGlow(), new Color(1f, 0.85f, 0.3f, 0f), "Open");
            Ui.Stretch(po.OpenGlow.rectTransform, -60f, -60f, -60f, -60f);
            po.OpenGlow.transform.SetAsFirstSibling();
            SkillButton ult = _buttons[2];
            Image track = Ui.Img(ult.Root, UiSprites.Ring(12), new Color(0f, 0f, 0f, 0.35f), "RageTrack");
            Ui.Stretch(track.rectTransform, -22f, -22f, -22f, -22f);
            track.transform.SetAsFirstSibling();
            ult.RageFill = Ui.Img(ult.Root, UiSprites.Ring(12), RageColor, "Rage");
            Ui.Stretch(ult.RageFill.rectTransform, -22f, -22f, -22f, -22f);
            ult.RageFill.type = Image.Type.Filled;
            ult.RageFill.fillMethod = Image.FillMethod.Radial360;
            ult.RageFill.fillOrigin = 2;   // bắt đầu ở đỉnh, chạy theo chiều kim đồng hồ
            ult.RageFill.fillClockwise = true;
            ult.RageFill.fillAmount = 0f;
            // G60: 2 vạch lượt lướt né (vuốt nhanh) ngay trên nút Vồ
            _rollPips = new Image[2];
            for (int i = 0; i < _rollPips.Length; i++)
            {
                _rollPips[i] = Ui.Img(_safe, UiSprites.Dot(), Color.white, "RollPip");
                _rollPips[i].raycastTarget = false;
                Ui.Place(_rollPips[i].rectTransform, new Vector2(1f, 0f), new Vector2(-160f + (i - 0.5f) * 34f, 316f), new Vector2(22f, 22f));
            }
            Text rollTag = _rollTag = Ui.Label(_safe, "Vuốt = lướt", 22, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleCenter);
            rollTag.raycastTarget = false;
            Ui.Place(rollTag.rectTransform, new Vector2(1f, 0f), new Vector2(-160f, 342f), new Vector2(200f, 28f));
            ult.RageGlow = Ui.Img(ult.Root, UiSprites.SoftGlow(), new Color(1f, 0.6f, 0.2f, 0f), "Glow");
            Ui.Stretch(ult.RageGlow.rectTransform, -70f, -70f, -70f, -70f);
            ult.RageGlow.transform.SetAsFirstSibling();
        }

        private SkillButton SkillBtn(Vector2 pos, float size, UiIcon icon, UiStyle style, Action onClick)
        {
            var b = new SkillButton { Style = style, Glyph = icon, Shown = icon };
            b.Button = Ui.Button(_safe, null, style, new Vector2(size, size), null, 0, size * 0.5f, "Skill");
            b.Root = (RectTransform)b.Button.transform;
            Ui.Place(b.Root, new Vector2(1f, 0f), pos, new Vector2(size, size));
            b.Button.onClick.AddListener(() =>
            {
                b.Flash = 0.25f;
                onClick?.Invoke();
            });
            UiButtonLook look = b.Root.GetComponent<UiButtonLook>();
            RectTransform face = look.Face.rectTransform;
            b.Icon = Ui.Icon(face, icon, Color.white, size * 0.36f);
            Ui.Place(b.Icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, size * 0.13f), new Vector2(size * 0.36f, size * 0.36f));
            look.Icon = b.Icon;
            b.Name = Ui.Outlined(Ui.Fit(Ui.Label(face, "", 28, Color.white, TextAnchor.MiddleCenter, true), 16), new Color(0f, 0f, 0f, 0.3f), 1.5f);
            Ui.Place(b.Name.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -size * 0.17f), new Vector2(size * 0.78f, 40f));
            b.Lock = Ui.Fit(Ui.Label(face, "", 21, UiTheme.Ink, TextAnchor.MiddleCenter, true), 14);
            Ui.Place(b.Lock.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -size * 0.32f), new Vector2(size * 0.7f, 30f));
            // vòng tối quét dần theo phần hồi chiêu còn lại
            b.Cooldown = Ui.Img(face, UiSprites.Dot(), new Color(0.05f, 0.03f, 0.1f, 0.5f), "Cooldown");
            Ui.Stretch(b.Cooldown.rectTransform);
            b.Cooldown.type = Image.Type.Filled;
            b.Cooldown.fillMethod = Image.FillMethod.Radial360;
            b.Cooldown.fillOrigin = 2;
            b.Cooldown.fillClockwise = false;
            b.Cooldown.fillAmount = 0f;
            return b;
        }

        /// <summary>Ấn cần vẽ cho nút chiêu (0 chiêu hệ, 2 Tuyệt chiêu), hiện ở góc trên nút (G60).</summary>
        public void SetSkillRune(int slot, Shape s, Color color)
        {
            SkillButton b = _buttons[slot];
            if (b.Rune == null)
            {
                b.Rune = new RuneGlyph(b.Root, 64f, 6f, false, "Rune");
                Ui.Place(b.Rune.Root, new Vector2(0f, 1f), new Vector2(18f, -18f), new Vector2(64f, 64f));
            }
            b.Rune.Set(s, color);
        }

        /// <summary>Số lượt lướt né còn (vạch sáng) và phần đang hồi.</summary>
        public void SetRolls(int left, int max, float recharge01)
        {
            if (_rollPips == null) return;
            for (int i = 0; i < _rollPips.Length; i++)
            {
                _rollPips[i].gameObject.SetActive(i < max);
                _rollPips[i].color = i < left ? new Color(0.75f, 0.95f, 1f, 0.95f) : new Color(1f, 1f, 1f, 0.2f + (i == left ? 0.5f * recharge01 : 0f));
            }
        }

        /// <summary>Đòn quái đang lóe vàng trong tầm: nút Vồ sáng vàng đậm, đổi chữ "ĐỠ!" (chạm đâu cũng đỡ được).</summary>
        public void SetParry(bool on) => _parry = on;

        /// <summary>Có quái đang hở trong tầm vồ: nút Vồ tỏa vàng nhấp nháy.</summary>
        public void SetOpen(bool open) => _open = open;

        /// <summary>Chuỗi đòn hiện tại (dưới 3 thì ẩn); pop = vừa tăng.</summary>
        public void SetCombo(int combo)
        {
            string want = combo >= 3 ? "x" + combo : "";
            if (want == _combo.text) return;
            if (combo >= 3)
            {
                _comboPop = combo % 10 == 0 ? 0.5f : 0.18f;
                _comboFade = 1f;
                _combo.color = combo >= 20 ? Prim.Hex("#FF8A5B") : combo >= 10 ? Prim.Hex("#FFC14D") : Prim.Hex("#FFE27A");
                _combo.text = want;
            }
            else if (!string.IsNullOrEmpty(_combo.text)) _comboFade = Mathf.Min(_comboFade, 0.99f);   // hết chuỗi: mờ dần
        }

        /// <summary>Dòng mục tiêu màn; bar01 &lt; 0 = không có thanh (thanh = máu tổ chim ở màn giữ tổ).</summary>
        public void SetGoal(string text, float bar01 = -1f)
        {
            bool on = !string.IsNullOrEmpty(text);
            if (_goalBox.gameObject.activeSelf != on) _goalBox.gameObject.SetActive(on);
            if (!on) return;
            _goal.text = text;
            bool bar = bar01 >= 0f;
            if (_goalBar.gameObject.activeSelf != bar) _goalBar.gameObject.SetActive(bar);
            if (bar)
            {
                _goalBar.Set(bar01);
                _goal.rectTransform.offsetMax = new Vector2(-260f, _goal.rectTransform.offsetMax.y);
            }
        }

        /// <summary>Hệ của bé: huy hiệu trên cùng + màu / icon nút chiêu hệ (nút thủ hệ đổi màu nếu trùng).</summary>
        public void SetElement(BattleElement e)
        {
            BattleUi.Paint(_el, _elIcon, e);
            UiStyle main = BattleUi.StyleOf(e);
            _buttons[0].Style = main;
            _buttons[0].Glyph = BattleUi.IconOf(e);
            _buttons[1].Style = main == UiStyle.Teal ? UiStyle.Sky : UiStyle.Teal;
            foreach (SkillButton b in _buttons) b.Styled = false;
        }

        // ------------------------------------------------------------------ thẻ cách chơi (lần đầu)

        private GameObject _howTo;

        /// <summary>Đang mở thẻ "cách chơi" (màn tạm dừng).</summary>
        public bool HowToOpen => _howTo != null;

        public void ShowHowTo(string title, IList<BattleUi.HowToRow> rows)
        {
            if (_howTo != null) return;
            _howTo = BattleUi.HowTo(_canvas.transform, title, rows, () => _howTo = null);
        }

        /// <summary>Bong bóng vàng "Mẹo" có đuôi chỉ xuống, phía trên dòng nhắc: chỉ là chữ, không bắt chạm (raycast tắt).</summary>
        private void BuildTip()
        {
            _tipRoot = Ui.Node(_safe, "Tip");
            Ui.Place(_tipRoot, new Vector2(0.5f, 0f), new Vector2(0f, 930f), new Vector2(900f, 132f));
            Ui.ShadowFor(_tipRoot, 44f, 0.25f, 10f);
            Image back = Ui.Rounded(_tipRoot, UiTheme.Paper, 44f, "Back");
            Ui.Stretch(back.rectTransform);
            Image tail = Ui.Img(_tipRoot, null, UiTheme.Paper, "Tail");   // đuôi bong bóng: ô vuông xoay 45°
            Ui.Place(tail.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(36f, 36f));
            tail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            tail.transform.SetAsFirstSibling();
            Text tag = Ui.Label(_tipRoot, "Mẹo", 26, UiTheme.Accent, TextAnchor.UpperLeft, true);
            Ui.Stretch(tag.rectTransform, 34f, 94f, 34f, 6f);
            _tip = Ui.Fit(Ui.Label(_tipRoot, "", 34, UiTheme.Ink), 20);
            Ui.Stretch(_tip.rectTransform, 34f, 14f, 34f, 34f);
            _tipRoot.gameObject.SetActive(false);
        }

        /// <summary>Hiện / đổi câu trong bong bóng Mẹo (null hoặc rỗng = ẩn). Bật lên nhẹ khi đổi câu.</summary>
        public void Tip(string text)
        {
            bool on = !string.IsNullOrEmpty(text);
            _tipRoot.gameObject.SetActive(on);
            if (!on) return;
            _tip.text = text;
            _tipPop = 1f;
        }

        /// <summary>Chạm này rơi vào nút (để không tính là kéo cần điều khiển).</summary>
        public bool IsOverButton(Vector2 screen)
        {
            if (_result != null || _howTo != null) return true;
            if (_quit != null && RectTransformUtility.RectangleContainsScreenPoint(_quit, screen, null)) return true;
            if (_pathOn) return false;   // kiểu vẽ đường không có nút nào khác
            if (_autoRoot != null && RectTransformUtility.RectangleContainsScreenPoint(_autoRoot, screen, null)) return true;
            foreach (SkillButton b in _buttons)
                if (b != null && RectTransformUtility.RectangleContainsScreenPoint(b.Root, screen, null)) return true;
            return false;
        }

        public void SetHp(float hp01) => _hp.Set(hp01);

        public void SetWave(int wave, int count, bool boss) =>
            _wave.text = wave < 0 ? "Chuẩn bị..." : "Đợt " + (wave + 1) + "/" + count + (boss && wave == count - 1 ? " · TRÙM" : "");

        public void SetBoss(string name, float hp01, float poise01, bool staggered)
        {
            if (_poise != null)
            {
                _poise.Set(staggered ? 1f : Mathf.Clamp01(poise01));
                if (staggered) _poiseFlash = 0.3f;
            }
            bool on = !string.IsNullOrEmpty(name);
            if (_bossRoot.gameObject.activeSelf != on)
            {
                _bossRoot.gameObject.SetActive(on);
                if (on) _boss.Set(hp01, true);
            }
            if (!on) return;
            _bossName.text = name;
            _boss.Set(hp01);
        }

        /// <summary>Nút chiêu `slot` (0 chiêu hệ, 1 thủ hệ, 2 Tuyệt chiêu): tên, chưa mở (+ dòng mở khi nào), phần hồi chiêu còn lại, dùng được ngay.</summary>
        public void SetSkill(int slot, string name, bool locked, string unlock, float cooldown01, bool ready)
        {
            SkillButton b = _buttons[slot];
            if (b.Locked != locked || !b.Styled)
            {
                b.Styled = true;
                Ui.Restyle(b.Button, b.Style, !locked);
                b.Button.interactable = true;   // chưa mở vẫn bấm được (màn săn quái nhắc "mở khi lên …")
            }
            if (b.Ready != ready && ready && !locked) b.Flash = 0.2f;   // vừa hồi xong: nảy nhẹ
            b.Locked = locked;
            b.Ready = ready;
            b.Name.text = name;
            b.Lock.text = locked ? unlock : "";
            UiIcon want = locked ? UiIcon.Lock : b.Glyph;   // chưa mở = ổ khóa
            if (b.Shown != want)
            {
                b.Shown = want;
                b.Icon.sprite = UiIcons.Get(want);
            }
            b.Cooldown.fillAmount = locked ? 0f : Mathf.Clamp01(cooldown01);
            b.LastCooldown = cooldown01;
        }

        public void SetRage(float rage01, bool full)
        {
            _rageFull = full;
            if (_buttons[2].RageFill != null) _buttons[2].RageFill.fillAmount = Mathf.Clamp01(rage01);
        }

        /// <summary>Cần điều khiển: hiện ở chỗ chạm (pixel màn hình), núm theo ngón tay.</summary>
        public void SetStick(bool active, Vector2 basePos, Vector2 knobPos) => _stick.Set(active, basePos, knobPos);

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

        public void ShowResult(string title, string body, IList<KeyValuePair<string, Action>> buttons)
        {
            if (_result != null) return;
            _stick.Set(false, Vector2.zero, Vector2.zero);
            _result = BattleUi.ResultCard(_canvas.transform, title, body, buttons);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            TickPath(dt);
            if (_hintT > 0f && (_hintT -= dt) <= 0f) _hintBox.gameObject.SetActive(false);
            if (_tipPop > 0f)
            {
                _tipPop = Mathf.Max(0f, _tipPop - dt * 4f);
                _tipRoot.localScale = Vector3.one * (1f + 0.12f * _tipPop * _tipPop);
            }
            if (_comboPop > 0f) _comboPop = Mathf.Max(0f, _comboPop - dt);
            _comboRoot.localScale = Vector3.one * (1f + _comboPop * 1.6f);
            if (_comboFade < 1f)
            {
                _comboFade -= dt * 2.5f;
                if (_comboFade <= 0f)
                {
                    _comboFade = 1f;
                    _combo.text = "";
                }
            }
            Color cc = _combo.color;
            _combo.color = new Color(cc.r, cc.g, cc.b, _comboFade < 1f ? Mathf.Max(0f, _comboFade) : 1f);
            if (_poiseFlash > 0f) _poiseFlash -= dt;
            if (_bigT > 0f && (_bigT -= dt) <= 0f) _big.text = "";
            _big.transform.localScale = Vector3.MoveTowards(_big.transform.localScale, Vector3.one, dt * (_big.transform.localScale.x > 1.3f ? 5f : 2f));
            if (_pathOn) return;
            float glow = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 9f);
            for (int i = 0; i < _buttons.Length; i++)
            {
                SkillButton b = _buttons[i];
                if (b == null) continue;
                b.Flash = Mathf.Max(0f, b.Flash - dt);
                bool ultFull = i == 2 && _rageFull && !b.Locked;
                b.Root.localScale = Vector3.one * (1f + 0.4f * b.Flash + (ultFull ? 0.04f * glow : 0f));
                if (b.OpenGlow != null)   // nút Vồ: có quái hở trong tầm thì tỏa vàng
                {
                    bool on = (_open && b.Ready && !b.Locked) || _parry;
                    b.OpenGlow.color = _parry ? new Color(1f, 0.8f, 0.2f, 0.9f) : new Color(1f, 0.85f, 0.3f, on ? 0.55f * glow : 0f);
                    if (on) b.Root.localScale = Vector3.one * (1f + 0.4f * b.Flash + 0.06f * glow);
                }
                if (i == 2 && b.RageGlow != null)
                {
                    b.RageGlow.color = new Color(1f, 0.6f, 0.2f, ultFull ? 0.45f * glow : 0f);   // đầy Nộ: nút Tuyệt chiêu tỏa sáng nhấp nháy
                    b.RageFill.color = ultFull ? new Color(1f, 0.78f + 0.2f * glow, 0.3f, 1f) : RageColor;
                }
            }
        }
    }
}
