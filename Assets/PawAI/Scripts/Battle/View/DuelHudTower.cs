using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace PawAI.Battle.View
{
    /// <summary>
    /// HUD của trận có sân 3D (Leo tháp GDD G63, sân 1vs1 G52), kính tối kiểu B, không hộp thoại chặn màn. Chỗ nào nhận `f` = tầng tháp thì null = sân 1vs1:
    ///  * lúc giới thiệu: tên tầng / kiểu đấu + luật ở trên, 2 thẻ VS ở dưới đáy, giữa màn để trống cho cảnh 3D (HUD đánh ẩn, tới 3 · 2 · 1 mới hiện);
    ///  * 5 thẻ thao tác bằng kính tối, vạch đáy = hồi chiêu (đầy = vàng, dùng được); đếm chuỗi đòn bên phải; viền đỏ chớp khi bị đánh mạnh;
    ///  * kết quả: tấm kính trượt lên từ đáy (tháp: sao rơi vào từng cái; 1vs1: huy chương + Elo chạy số), nửa trên vẫn thấy bé và cổng.
    /// </summary>
    public sealed partial class DuelHud
    {
        private const float IntroOut = 0.32f, SheetIn = 0.42f, SheetGap = 18f;
        private const float TopHud = 316f, IntroHud = 412f;   // từ mép trên tới hết nhãn tầng dưới đồng hồ (DuelHud.Tag) / hết dòng luật bãi lúc giới thiệu
        private static readonly Color BossRed = Prim.Hex("#FF5C73"), LoseBlue = Prim.Hex("#A9B8FF"), Good = Prim.Hex("#7DE8A6"), Bad = Prim.Hex("#FF8E98"), LanternGlow = Prim.Hex("#FF9D5C");

        private struct Spark
        {
            public Image Img;
            public Vector2 Pos, Vel;
            public float Age, Life, Size;
        }

        private bool _tower;

        /// <summary>Số sát thương + chữ nổi (null = trận thường, dùng chữ 3D).</summary>
        public DuelNumbers Numbers { get; private set; }

        /// <summary>Bong bóng lời thoại của trùm (null = tầng không có trùm).</summary>
        public DuelBubble Speech { get; private set; }

        /// <summary>Lời thoại không được cao hơn mức này: dưới tên tầng lúc giới thiệu, dưới cụm đồng hồ lúc đánh (đơn vị canvas, từ đáy màn).</summary>
        public float SpeechTop => ((RectTransform)_canvas.transform).rect.height * _safe.anchorMax.y - (_introT >= 0f ? IntroHud : _fightTo > 0f ? TopHud : 40f);

        /// <summary>Chỗ chữ lớn giữa màn đang chiếm (tâm x, tâm y, nửa ngang, nửa cao; đơn vị canvas từ góc trái dưới); nửa ngang 0 = không có chữ.</summary>
        public Vector4 BigAt
        {
            get
            {
                if (_bigT <= 0f || string.IsNullOrEmpty(_big.text)) return Vector4.zero;
                Rect all = ((RectTransform)_canvas.transform).rect;
                float y = (_safe.anchorMin.y + _safe.anchorMax.y) * 0.5f * all.height + _big.rectTransform.anchoredPosition.y;
                return new Vector4(all.width * 0.5f, y, Mathf.Min(520f, _big.preferredWidth * 0.5f) + 16f, 46f);
            }
        }

        /// <summary>1 điểm ảnh màn hình = bao nhiêu đơn vị canvas.</summary>
        public float CanvasScale => _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f;

        private float _chipAlpha = 1f;
        private CanvasGroup _fight, _intro, _introBack, _sheetGroup;
        private float _fightTo = 1f, _introT = -1f, _sheetT = -1f, _hurt, _comboT, _comboPunch;
        private RectTransform _vsLeft, _vsRight, _sheet;
        private Image _fade, _tagPill, _alarm;
        private Text _tagText, _combo;
        private float _sheetH;
        private bool _sheetOut;
        private readonly List<Vector3> _starAt = new List<Vector3>();   // x, y trong thẻ; z = giây chờ còn lại
        private readonly List<Spark> _sparks = new List<Spark>();
        private int _starNo;

        // ------------------------------------------------------------------ kiểu kính tối

        /// <summary>Đổi HUD trận sang bản kính tối (`f` = tầng tháp, null = sân 1vs1): gom vào 1 nhóm để hiện / ẩn cùng lúc, thẻ thao tác thành kính tối, thêm phần đọc trận (DuelHudFoe.cs).</summary>
        public void UseGlass(TowerFloor f, bool poise, float[] marks)
        {
            bool boss = f != null && f.Boss;
            _tower = true;
            _chipAlpha = 0.76f;
            Numbers = new DuelNumbers(_canvas);
            _big.rectTransform.anchoredPosition = new Vector2(0f, 500f);   // cao hơn đầu 2 bé: khỏi đè số sát thương + nhãn
            var parts = new List<Transform>();
            for (int i = 0; i < _safe.childCount; i++)
            {
                Transform c = _safe.GetChild(i);
                if (c != _big.transform && c != _hintBox.transform) parts.Add(c);
            }
            RectTransform all = Ui.Node(_safe, "Fight");
            Ui.Stretch(all);
            all.SetAsFirstSibling();
            foreach (Transform p in parts) p.SetParent(all, false);
            _fight = all.gameObject.AddComponent<CanvasGroup>();
            _fight.alpha = 0f;
            _fightTo = 0f;

            var glass = new Color(0.1f, 0.07f, 0.17f, _chipAlpha);
            for (int i = 0; i < _chips.Length; i++)
            {
                Chip c = _chips[i];
                c.Rim = Ui.Rounded(c.Root, RimColor, 37f, "Rim");
                Ui.Stretch(c.Rim.rectTransform, -3f, -3f, -3f, -3f);
                c.Rim.transform.SetSiblingIndex(c.Back.transform.GetSiblingIndex());
                c.Back.color = glass;
                c.How.color = c.HowColor = UiTheme.InkSoft;
                c.Lock.color = UiTheme.InkSoft;
                Image track = Ui.Rounded(c.Back.rectTransform, new Color(1f, 1f, 1f, 0.13f), 4f, "Track");
                Ui.Place(track.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(132f, 7f));
                c.Line = Ui.Rounded(track.rectTransform, UiTheme.Accent, 4f, "Fill");
                Ui.Stretch(c.Line.rectTransform);
                c.Line.type = Image.Type.Filled;
                c.Line.fillMethod = Image.FillMethod.Horizontal;
                c.Line.raycastTarget = false;
                c.Name.rectTransform.anchoredPosition += new Vector2(0f, 5f);
                c.Lock.rectTransform.anchoredPosition += new Vector2(0f, 5f);
                c.Cooldown.color = new Color(0.03f, 0.02f, 0.07f, 0.5f);
            }
            if (_tagPill != null && f == null)
            {
                _tagPill.color = BattleUi.PillColor;
                _tagText.color = UiTheme.Accent;
            }
            else if (_tagPill != null)   // nhãn tầng dưới đồng hồ: biểu tượng chủ đề + chữ vàng (trùm: đỏ)
            {
                _tagPill.color = f.Boss ? new Color(0.42f, 0.07f, 0.14f, 0.86f) : BattleUi.PillColor;
                _tagPill.rectTransform.sizeDelta = new Vector2(f.Boss || f.Elite || f.Kind == TowerFloorKind.Trial ? 330f : 214f, 50f);
                _tagText.color = f.Boss ? Prim.Hex("#FFD3D9") : UiTheme.Accent;
                Ui.Stretch(_tagText.rectTransform, 48f, 0f, 14f, 0f);
                Image e = Ui.Img(_tagPill.rectTransform, TowerArt.Emblem(f.Block), Prim.Hex(TowerLooks.Of(f.Block).Glow), "Emblem");
                Ui.Place(e.rectTransform, new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(32f, 32f));
            }
            if (f != null && (f.Monster || boss))   // quái không có hệ: đĩa tím, trùm có sọ
            {
                if (f.Monster) _foeEl.color = Prim.Hex("#7A4A86");
                if (f.Boss && f.Monster) _foeElIcon.sprite = UiIcons.Get(UiIcon.Skull);
            }
            _combo = Ui.Fit(BattleUi.Outlined(all, "", 60, UiTheme.Accent, TextAnchor.MiddleRight, 3f), 30);
            Ui.Place(_combo.rectTransform, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(340f, 90f));
            _combo.rectTransform.pivot = new Vector2(1f, 0.5f);   // nảy to ra phía trái, không tràn mép màn
            _combo.rectTransform.anchoredPosition = new Vector2(-40f, 70f);
            BuildRead(all, f, poise, marks);
            if (boss) Speech = new DuelBubble(_canvas.transform, Color.Lerp(BossRed, Color.white, 0.12f));
        }

        // ------------------------------------------------------------------ màn giới thiệu

        /// <summary>
        /// Tên tầng ở trên + 2 thẻ VS ở dưới, giữa màn trống để xem 2 bên ra sân. Tự mờ đi sau <see cref="VsSeconds"/> giây.
        /// Sân 1vs1 (`f` null): `mode` = kiểu đấu ("ĐẤU TẬP"...) thay tên tầng, dòng luật nói cách phân thắng thua khi hết giờ.
        /// </summary>
        public void ShowIntro(TowerFloor f, string mode, string me, BattleElement myEl, string mySub, string foe, BattleElement foeEl, string foeSub, int match)
        {
            bool boss = f != null && f.Boss, monster = f != null && f.Monster;
            Color glow = f != null ? Prim.Hex(TowerLooks.Of(f.Block).Glow) : LanternGlow;
            RectTransform back = Ui.Node(_canvas.transform, "IntroBack");
            Ui.Stretch(back);
            back.SetAsFirstSibling();
            _introBack = back.gameObject.AddComponent<CanvasGroup>();
            Image shade = Ui.Img(back, TowerArt.FadeDown(), new Color(0.03f, 0.02f, 0.06f, f != null ? 0.78f : 0.5f), "Shade");
            RectTransform sr = shade.rectTransform;
            sr.anchorMin = new Vector2(0f, 1f);
            sr.anchorMax = new Vector2(1f, 1f);
            sr.pivot = new Vector2(0.5f, 1f);
            sr.anchoredPosition = Vector2.zero;
            sr.sizeDelta = new Vector2(0f, 760f);
            if (boss)
            {
                _alarm = Ui.Img(back, UiSprites.Hole(), new Color(0.9f, 0.08f, 0.16f, 0f), "Alarm");
                Ui.Stretch(_alarm.rectTransform, -240f, -240f, -240f, -240f);
            }

            RectTransform layer = Ui.Node(_safe, "Intro");
            Ui.Stretch(layer);
            _intro = layer.gameObject.AddComponent<CanvasGroup>();
            var top = new Vector2(0.5f, 1f);
            Color main = boss ? BossRed : UiTheme.Accent;
            Text cap = Ui.Fit(BattleUi.Outlined(layer, f != null ? "THÁP BÓNG ĐÊM" : "SỚI HỘI LÀNG", 27, Color.Lerp(glow, Color.white, 0.45f), TextAnchor.MiddleCenter, 1.5f), 16);
            Ui.Place(cap.rectTransform, top, new Vector2(0f, -92f), new Vector2(300f, 38f));
            for (int k = -1; k <= 1; k += 2)
            {
                Image line = Ui.Rounded(layer, new Color(glow.r, glow.g, glow.b, 0.75f), 2f, "Line");
                Ui.Place(line.rectTransform, top, new Vector2(k * 275f, -92f), new Vector2(200f, 3f));
                Image tip = Ui.Rounded(layer, new Color(glow.r, glow.g, glow.b, 0.95f), 3f, "Tip");
                Ui.Place(tip.rectTransform, top, new Vector2(k * 168f, -92f), new Vector2(12f, 12f));
                tip.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            Text no = Ui.Fit(BattleUi.Outlined(layer, f != null ? "TẦNG " + f.Number : mode, 132, main, TextAnchor.MiddleCenter, 5f), 60);
            Ui.Place(no.rectTransform, top, new Vector2(0f, -186f), new Vector2(980f, 160f));
            PopIn(no.gameObject, 0.22f, 0.34f, 1.9f);
            string kind = f == null ? "Dứt ba hồi trống là đánh!" : f.Boss ? "TRÙM · " + (f.FoeTitle ?? f.Theme.Name) : f.Elite ? "TINH ANH · " + f.Theme.Name : f.Kind == TowerFloorKind.Trial ? "THỬ THÁCH · " + f.Theme.Name : f.Theme.Name;
            Text name = Ui.Fit(BattleUi.Outlined(layer, kind, 46, Color.white, TextAnchor.MiddleCenter, 2.5f), 26);
            Ui.Place(name.rectTransform, top, new Vector2(0f, -290f), new Vector2(980f, 62f));
            PopIn(name.gameObject, 0.36f, 0.26f, 0.8f);
            Image rule = BattleUi.Pill(layer, top, new Vector2(0f, -364f), new Vector2(560f, 66f), "Rule");
            Image em = Ui.Img(rule.rectTransform, f != null ? TowerArt.Emblem(f.Block) : UiIcons.Get(UiIcon.Clock), glow, "Emblem");
            Ui.Place(em.rectTransform, new Vector2(0f, 0.5f), new Vector2(46f, 0f), new Vector2(44f, 44f));
            Text rt = Ui.Fit(Ui.Label(rule.rectTransform, f != null ? "Luật bãi: " + f.Theme.HazardName : "Hết giờ: còn nhiều máu hơn là thắng", 30, Color.white, TextAnchor.MiddleCenter, true), 18);
            Ui.Stretch(rt.rectTransform, 78f, 2f, 30f, 2f);
            PopIn(rule.gameObject, 0.5f, 0.26f, 0.8f);

            _vsLeft = IntroCard(layer, true, me, mySub, UiTheme.Main(BattleUi.StyleOf(myEl)), BattleUi.IconOf(myEl));
            Color fc = foeEl != BattleElement.None ? UiTheme.Main(BattleUi.StyleOf(foeEl)) : Prim.Hex(monster ? "#7A4A86" : "#6A6484");
            _vsRight = IntroCard(layer, false, foe, foeSub, boss ? Color.Lerp(fc, BossRed, 0.55f) : fc, boss ? UiIcon.Skull : BattleUi.IconOf(foeEl));
            RectTransform vs = Ui.Node(layer, "Vs");
            Ui.Place(vs, new Vector2(0.5f, 0f), new Vector2(0f, 122f), new Vector2(150f, 150f));
            Image halo = Ui.Img(vs, UiSprites.SoftGlow(), new Color(main.r, main.g, main.b, 0.7f), "Halo");
            Ui.Stretch(halo.rectTransform, -60f, -60f, -60f, -60f);
            Ui.Stretch(Ui.Img(vs, UiSprites.Dot(), main, "Rim").rectTransform, 12f, 12f, 12f, 12f);
            Ui.Stretch(Ui.Img(vs, UiSprites.Dot(), Prim.Hex("#1C1428"), "Disc").rectTransform, 19f, 19f, 19f, 19f);
            Text vt = BattleUi.Outlined(vs, "VS", 58, main, TextAnchor.MiddleCenter, 2.5f);
            Ui.Stretch(vt.rectTransform);
            PopIn(vs.gameObject, 1.12f, 0.3f, 2.6f);
            if (match != 0)
            {
                Image pill = BattleUi.Pill(layer, new Vector2(0.5f, 0f), new Vector2(0f, 262f), new Vector2(600f, 62f), "Match");
                Text m = Ui.Fit(Ui.Label(pill.rectTransform, match > 0 ? "Bé khắc hệ: đòn hệ đau hơn" : monster ? "Quái kháng hệ của bé: đòn hệ nhẹ đi" : "Bị khắc hệ: nhớ né đòn hệ", 29, match > 0 ? Good : Bad, TextAnchor.MiddleCenter, true), 16);
                Ui.Stretch(m.rectTransform, 24f, 2f, 24f, 2f);
                PopIn(pill.gameObject, 1.3f, 0.26f, 0.8f);
            }
            foreach (Graphic g in layer.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            foreach (Graphic g in back.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            _introT = 0f;
            TickIntro(0f);
        }

        private static void PopIn(GameObject go, float delay, float duration, float from)
        {
            var p = go.AddComponent<UiPop>();
            p.Delay = delay;
            p.Duration = duration;
            p.From = from;
        }

        /// <summary>Thẻ 1 bên ở màn giới thiệu: huy hiệu phía mép ngoài, tên + dòng phụ quay vào giữa.</summary>
        private static RectTransform IntroCard(RectTransform layer, bool mine, string name, string sub, Color tone, UiIcon icon)
        {
            float s = mine ? -1f : 1f;
            RectTransform root = Ui.Node(layer, mine ? "VsMe" : "VsFoe");
            Ui.Place(root, new Vector2(0.5f, 0f), new Vector2(s * 264f, 122f), new Vector2(516f, 168f));
            Ui.ShadowFor(root, 44f, 0.4f, 8f);
            Ui.Stretch(Ui.Rounded(root, new Color(tone.r, tone.g, tone.b, 0.95f), 46f, "Edge").rectTransform);
            Image back = Ui.Rounded(root, new Color(0.11f, 0.08f, 0.17f, 0.97f), 43f, "Back");
            Ui.Stretch(back.rectTransform, 3f, 3f, 3f, 3f);
            var side = new Vector2(mine ? 0f : 1f, 0.5f);
            Image light = Ui.Img(root, UiSprites.SoftGlow(), new Color(tone.r, tone.g, tone.b, 0.5f), "Light");
            Ui.Place(light.rectTransform, side, new Vector2(-s * 84f, 0f), new Vector2(250f, 160f));
            RectTransform b = Ui.Node(root, "Badge");
            Ui.Place(b, side, new Vector2(-s * 84f, 0f), new Vector2(116f, 116f));
            Ui.Stretch(Ui.Img(b, UiSprites.Dot(), Color.white, "Rim").rectTransform);
            Ui.Stretch(Ui.Img(b, UiSprites.Dot(), tone, "Disc").rectTransform, 7f, 7f, 7f, 7f);
            Image ic = Ui.Icon(b, icon, Color.white, 66f);
            Ui.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(66f, 66f));
            TextAnchor al = mine ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            float w = 516f - 154f - 72f, x = -s * (154f + w * 0.5f);
            Text n = Ui.Fit(Ui.Label(root, name, 42, Color.white, al, true), 22);
            Ui.Place(n.rectTransform, side, new Vector2(x, 22f), new Vector2(w, 58f));
            Text t = Ui.Fit(Ui.Label(root, sub ?? "", 25, UiTheme.InkSoft, al), 15);
            t.lineSpacing = 0.86f;
            Ui.Place(t.rectTransform, side, new Vector2(x, -32f), new Vector2(w, 56f));
            return root;
        }

        private void TickIntro(float dt)
        {
            if (_introT < 0f) return;
            _introT += dt;
            float left = UiPop.EaseOutBack(Mathf.Clamp01((_introT - 0.3f) / 0.36f)), right = UiPop.EaseOutBack(Mathf.Clamp01((_introT - 0.86f) / 0.36f));
            _vsLeft.anchoredPosition = new Vector2(-264f - 700f * (1f - left), 122f);
            _vsRight.anchoredPosition = new Vector2(264f + 700f * (1f - right), 122f);
            float a = 1f - Mathf.Clamp01((_introT - (VsSeconds - IntroOut)) / IntroOut);
            _intro.alpha = a;
            _introBack.alpha = a;
            if (_alarm != null) _alarm.color = new Color(0.9f, 0.08f, 0.16f, 0.5f * Mathf.Pow(Mathf.Abs(Mathf.Sin(_introT * 4.4f)), 1.5f));
            if (_introT < VsSeconds - IntroOut * 0.5f) return;
            _fightTo = 1f;
            if (a > 0f) return;
            Destroy(_intro.gameObject);
            Destroy(_introBack.gameObject);
            _introT = -1f;
        }

        // ------------------------------------------------------------------ lúc đánh

        /// <summary>Che cả màn bằng 1 màu (chớp vàng nối bản đồ → trận → tầng kế, tối màn khi rời sân).</summary>
        public void Fade(Color c, float a)
        {
            a = Mathf.Clamp01(a);
            if (_fade == null)
            {
                if (a <= 0f) return;
                _fade = Ui.Img(_canvas.transform, null, c, "Fade");
                Ui.Stretch(_fade.rectTransform, -20f, -20f, -20f, -20f);
                _fade.raycastTarget = false;
            }
            if (a > 0f) _fade.transform.SetAsLastSibling();
            _fade.color = new Color(c.r, c.g, c.b, a);
            _fade.enabled = a > 0f;
        }

        /// <summary>Bị đánh mạnh: viền đỏ quanh màn chớp lên.</summary>
        public void HurtFlash(float k) => _hurt = Mathf.Max(_hurt, k);

        /// <summary>Đếm chuỗi đòn trúng liên tiếp ("x12"), nảy mỗi đòn, tự mờ khi ngừng đánh.</summary>
        public void Combo(int n)
        {
            if (_combo == null) return;
            if (n < 3)
            {
                _comboT = Mathf.Min(_comboT, 0.2f);
                return;
            }
            _combo.text = "x" + n + "  chuỗi";
            _comboT = 1.7f;
            _comboPunch = 1f;
        }

        /// <summary>Hết trận: cất HUD đánh, để trống màn cho cảnh kết.</summary>
        public void EndFight()
        {
            _fightTo = 0f;
            _parry = false;
            _hintT = 0f;
            _hintBox.gameObject.SetActive(false);
            ClearInputLook();
            if (_fight != null) _fight.blocksRaycasts = false;
            if (_introT < 0f) return;
            Destroy(_intro.gameObject);
            Destroy(_introBack.gameObject);
            _introT = -1f;
        }

        // ------------------------------------------------------------------ kết quả

        /// <summary>
        /// Kết quả: tấm kính trượt lên từ đáy (không phủ tối, không chặn cảnh). Tháp: 3 sao trên mép, dòng từng mục tiêu được / hụt (`goals`), thưởng, 4 số liệu, 2 nút.
        /// 1vs1: huy chương thay sao, thêm hàng Elo (số chạy tới Elo mới, tăng / giảm, bậc). Thua thì có thanh máu còn lại của đối thủ (biết mình còn thiếu bao nhiêu).
        /// </summary>
        public void ShowSheet(string title, string how, DuelReward reward, IList<Stat> stats, IList<KeyValuePair<string, Action>> buttons, bool won, bool climbs, float foeLeft01,
                              IList<KeyValuePair<string, bool>> goals = null, bool draw = false)
        {
            if (_result != null) return;
            ClearInputLook();
            const float w = 1044f, pad = 30f, gap = 12f, inner = w - pad * 2f;
            int notes = reward != null && reward.Notes != null ? reward.Notes.Count : 0, coins = reward != null ? reward.Coins : 0;
            const float line = 42f, statH = 104f, buttonH = 114f, eloH = 108f;
            bool ranked = reward != null && reward.EloBefore >= 0 && reward.EloAfter >= 0, stars = won && reward != null && reward.Stars >= 0;
            float headH = won ? goals != null && goals.Count > 0 ? 194f : 178f : draw ? 178f : 186f;
            int coinsLow = ranked ? 0 : coins;   // có hàng Elo thì Coin nằm chung hàng đó
            float giftH = notes > 0 || coinsLow > 0 ? Mathf.Max(coinsLow > 0 ? 92f : 0f, 26f + notes * line) : 0f;
            _sheetH = headH + (ranked ? eloH + gap : 0f) + giftH + (giftH > 0f ? gap : 0f) + statH + gap + 4f + buttonH + 24f;

            _sheet = Ui.Node(_safe, "Sheet");
            Ui.Place(_sheet, new Vector2(0.5f, 0f), new Vector2(0f, -_sheetH), new Vector2(w, _sheetH));
            _sheetGroup = _sheet.gameObject.AddComponent<CanvasGroup>();
            Color tone = won ? UiTheme.Accent : draw ? Prim.Hex("#9BD8FF") : LoseBlue;
            Image aura = Ui.Img(_sheet, UiSprites.SoftGlow(), new Color(tone.r, tone.g, tone.b, won ? 0.42f : 0.2f), "Aura");
            Ui.Place(aura.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(1100f, 420f));
            Ui.ShadowFor(_sheet, 46f, 0.45f, 8f);
            Ui.Stretch(Ui.Rounded(_sheet, new Color(tone.r, tone.g, tone.b, 0.5f), 46f, "Rim").rectTransform);
            Image back = Ui.Rounded(_sheet, new Color(UiTheme.Paper.r * 0.92f, UiTheme.Paper.g * 0.92f, UiTheme.Paper.b * 0.95f, 0.97f), 43f, "Back");
            Ui.Stretch(back.rectTransform, 3f, 3f, 3f, 3f);
            back.raycastTarget = true;
            var top = new Vector2(0.5f, 1f);

            if (!stars && (won || draw))   // 1vs1: huy chương trên mép
            {
                BattleUi.ResultLook(title, out _, out UiIcon icon, out UiStyle medal);
                Image shine = Ui.Img(_sheet, UiSprites.SoftGlow(), new Color(tone.r, tone.g, tone.b, 0.6f), "Shine");
                Ui.Place(shine.rectTransform, top, new Vector2(0f, 26f), new Vector2(330f, 330f));
                RectTransform node = Ui.Node(_sheet, "Medal");
                Ui.Place(node, top, new Vector2(0f, 26f), new Vector2(150f, 150f));
                BattleUi.Badge(node, out _, new Vector2(0.5f, 0.5f), Vector2.zero, 150f, icon, medal);
                PopIn(node.gameObject, SheetIn + 0.05f, 0.26f, 2.4f);
                if (won) _starAt.Add(new Vector3(0f, 26f, SheetIn + 0.23f));
            }
            if (stars)
            {
                int have = Mathf.Clamp(reward.Stars, 0, 3);
                for (int i = 0; i < 3; i++)
                {
                    float size = i == 1 ? 156f : 122f;
                    var at = new Vector2((i - 1) * 148f, i == 1 ? 26f : 4f);
                    float turn = (1 - i) * 12f;
                    Image hole = Ui.Icon(_sheet, UiIcon.Star, new Color(0.09f, 0.06f, 0.14f, 1f), size + 16f, "StarHole");
                    Ui.Place(hole.rectTransform, top, at, new Vector2(size + 16f, size + 16f));
                    hole.rectTransform.localRotation = Quaternion.Euler(0f, 0f, turn);
                    Image dim = Ui.Icon(_sheet, UiIcon.Star, new Color(1f, 1f, 1f, 0.13f), size, "StarOff");
                    Ui.Place(dim.rectTransform, top, at, new Vector2(size, size));
                    dim.rectTransform.localRotation = Quaternion.Euler(0f, 0f, turn);
                    if (i >= have) continue;
                    RectTransform node = Ui.Node(_sheet, "Star" + i);
                    Ui.Place(node, top, at, new Vector2(size, size));
                    node.localRotation = Quaternion.Euler(0f, 0f, turn);
                    Image glow = Ui.Img(node, UiSprites.SoftGlow(), new Color(1f, 0.78f, 0.3f, 0.65f), "Glow");
                    Ui.Stretch(glow.rectTransform, -46f, -46f, -46f, -46f);
                    Image st = Ui.Icon(node, UiIcon.Star, UiTheme.Gold, size, "Star");
                    Ui.Stretch(st.rectTransform);
                    float delay = SheetIn + 0.05f + 0.24f * i;
                    PopIn(node.gameObject, delay, 0.24f, 2.6f);
                    _starAt.Add(new Vector3(at.x, at.y, delay + 0.16f));
                }
            }
            Text head = Ui.Fit(Ui.Label(_sheet, title.ToUpperInvariant(), 64, tone, TextAnchor.MiddleCenter, true), 34);
            bool crowned = won || draw;   // sao / huy chương chiếm mép trên: chữ lùi xuống
            Ui.Place(head.rectTransform, top, new Vector2(0f, crowned ? -98f : -52f), new Vector2(inner, 76f));
            if (won && goals != null && goals.Count > 0) GoalChips(goals, pad, inner, -156f);
            else
            {
                Text sub = Ui.Fit(Ui.Label(_sheet, how ?? "", 28, UiTheme.InkSoft, TextAnchor.MiddleCenter), 18);
                Ui.Place(sub.rectTransform, top, new Vector2(0f, crowned ? -150f : -104f), new Vector2(inner, 40f));
            }
            if (!crowned)
            {
                foeLeft01 = Mathf.Clamp01(foeLeft01);
                Text lt = Ui.Fit(Ui.Label(_sheet, "Đối thủ còn " + Percent(foeLeft01) + "% máu", 26, Color.white, TextAnchor.MiddleLeft, true), 16);
                Ui.Place(lt.rectTransform, new Vector2(0f, 1f), new Vector2(pad + 150f, -150f), new Vector2(300f, 38f));
                float bw = inner - 320f;
                UiBar bar = Ui.Bar(_sheet, new Vector2(bw, 24f), FoeHp, new Color(0f, 0f, 0f, 0.4f), false, "FoeLeft");
                Ui.Place((RectTransform)bar.transform, new Vector2(0f, 1f), new Vector2(pad + 320f + bw * 0.5f, -150f), new Vector2(bw, 24f));
                bar.Set(1f, true);
                bar.Set(foeLeft01);
            }

            float y = headH;
            if (ranked)
            {
                const float side = 270f;
                float ew = coins > 0 ? inner - side - gap : inner;
                EloCell(SheetCell(pad, y, ew, eloH, UiTheme.PaperDeep, "Elo"), ew, reward);
                if (coins > 0) CoinCell(pad + ew + gap, y, side, eloH, coins, tone);
                y += eloH + gap;
            }
            if (giftH > 0f)
            {
                float x = pad;
                if (coinsLow > 0)
                {
                    float cw = notes > 0 ? 300f : inner;
                    CoinCell(x, y, cw, giftH, coinsLow, tone);
                    x += cw + gap;
                }
                if (notes > 0)
                {
                    float nw = w - pad - x;
                    RectTransform cell = SheetCell(x, y, nw, giftH, UiTheme.PaperDeep, "Notes");
                    for (int i = 0; i < notes; i++)
                    {
                        float ny = giftH * 0.5f + ((notes - 1) * 0.5f - i) * line;
                        Image dot = Ui.Icon(cell, won ? UiIcon.Check : UiIcon.Info, won ? UiTheme.Accent : LoseBlue, 28f);
                        Ui.Place(dot.rectTransform, Vector2.zero, new Vector2(32f, ny), new Vector2(28f, 28f));
                        Text t = Ui.Fit(Ui.Label(cell, reward.Notes[i], 27, Color.white, TextAnchor.MiddleLeft), 15);
                        Ui.Place(t.rectTransform, Vector2.zero, new Vector2(58f + (nw - 74f) * 0.5f, ny), new Vector2(nw - 74f, line));
                    }
                }
                y += giftH + gap;
            }

            int n = stats != null ? stats.Count : 0;
            for (int i = 0; i < n; i++)
            {
                float sw = (inner - gap * (n - 1)) / n;
                RectTransform cell = SheetCell(pad + i * (sw + gap), y, sw, statH, UiTheme.PaperDeep, "Stat" + i);
                Image ic = Ui.Icon(cell, stats[i].Icon, UiTheme.InkSoft, 28f);
                Ui.Place(ic.rectTransform, new Vector2(0f, 1f), new Vector2(30f, -29f), new Vector2(28f, 28f));
                Text nm = Ui.Fit(Ui.Label(cell, stats[i].Name, 24, UiTheme.InkSoft, TextAnchor.MiddleLeft), 15);
                Ui.Place(nm.rectTransform, new Vector2(0f, 1f), new Vector2(54f + (sw - 64f) * 0.5f, -29f), new Vector2(sw - 64f, 36f));
                Text mine = Ui.Fit(Ui.Label(cell, stats[i].Mine, 40, Color.white, TextAnchor.MiddleLeft, true), 22);
                Ui.Place(mine.rectTransform, Vector2.zero, new Vector2(18f + sw * 0.27f, 34f), new Vector2(sw * 0.54f, 52f));
                Text foe = Ui.Fit(Ui.Label(cell, "địch " + stats[i].Foe, 23, UiTheme.InkSoft, TextAnchor.MiddleRight), 13);
                Ui.Place(foe.rectTransform, new Vector2(1f, 0f), new Vector2(-14f - sw * 0.2f, 31f), new Vector2(sw * 0.4f, 40f));
            }
            y += statH + gap + 4f;

            int nb = buttons != null ? Mathf.Min(buttons.Count, 2) : 0;
            for (int i = 0; i < nb; i++)
            {
                bool main = i == nb - 1;
                float bw = nb == 1 ? inner : main ? inner * 0.58f - gap * 0.5f : inner * 0.42f - gap * 0.5f, bx = i == 0 ? pad : pad + inner * 0.42f + gap * 0.5f;
                Button b = Ui.Button(_sheet, buttons[i].Key, main ? UiStyle.Gold : UiStyle.Light, new Vector2(bw, buttonH), nb == 1 || !main ? _floor != null ? UiIcon.Map : UiIcon.Home : climbs ? UiIcon.Up : UiIcon.Sword, main ? 48 : 34, 36f, "Go" + i);
                Ui.Place((RectTransform)b.transform, new Vector2(0f, 1f), new Vector2(bx + bw * 0.5f, -y - buttonH * 0.5f), new Vector2(bw, buttonH));
                Action act = buttons[i].Value;
                b.onClick.AddListener(() => act?.Invoke());
            }
            _sheetT = 0f;
            _result = _sheet.gameObject;
            Sfx.Play(SoundId.UiOpen, 0.4f);
        }

        private void CoinCell(float x, float y, float w, float h, int coins, Color tone)
        {
            RectTransform cell = SheetCell(x, y, w, h, new Color(tone.r, tone.g, tone.b, 0.16f), "Coins");
            RectTransform row = Ui.Node(cell, "Row");
            Ui.Place(row, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Mathf.Min(270f, w - 20f), 80f));
            Image icon = Ui.Icon(row, UiIcon.Coin, UiTheme.Gold, 62f);
            Ui.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(44f, 0f), new Vector2(62f, 62f));
            Text t = Ui.Fit(Ui.Label(row, "", 50, Color.white, TextAnchor.MiddleLeft, true), 24);
            Ui.Stretch(t.rectTransform, 88f, 2f, 4f, 2f);
            var count = t.gameObject.AddComponent<UiCount>();
            count.Label = t;
            count.Prefix = "+";
            count.Set(0, true);
            count.Set(coins);
        }

        /// <summary>Hàng Elo của trận xếp hạng: số chạy từ Elo cũ tới Elo mới, thẻ tăng (xanh) / giảm (đỏ), bậc hiện tại — lên bậc thì chữ vàng nảy to.</summary>
        private static void EloCell(RectTransform cell, float w, DuelReward reward)
        {
            int delta = reward.EloAfter - reward.EloBefore;
            var left = new Vector2(0f, 0.5f);
            Image icon = Ui.Icon(cell, UiIcon.Trophy, UiTheme.Gold, 50f);
            Ui.Place(icon.rectTransform, left, new Vector2(50f, 0f), new Vector2(50f, 50f));
            Text cap = Ui.Label(cell, "ELO", 23, UiTheme.InkSoft, TextAnchor.MiddleLeft, true);
            Ui.Place(cap.rectTransform, left, new Vector2(88f + 70f, 32f), new Vector2(140f, 30f));
            Text num = Ui.Fit(Ui.Label(cell, "", 54, Color.white, TextAnchor.MiddleLeft, true), 30);
            Ui.Place(num.rectTransform, left, new Vector2(88f + 80f, -12f), new Vector2(160f, 62f));
            var count = num.gameObject.AddComponent<UiCount>();
            count.Label = num;
            count.Set(reward.EloBefore, true);
            count.Set(reward.EloAfter);
            Image pill = Ui.Rounded(cell, delta > 0 ? Prim.Hex("#2FA866") : delta < 0 ? Prim.Hex("#C9434F") : Prim.Hex("#5B5470"), 28f, "Delta");
            Ui.Place(pill.rectTransform, left, new Vector2(330f, 0f), new Vector2(136f, 56f));
            Ui.Stretch(Ui.Label(pill.rectTransform, (delta > 0 ? "+" : "") + delta, 36, Color.white, TextAnchor.MiddleCenter, true).rectTransform);
            PopIn(pill.gameObject, SheetIn + 0.35f, 0.24f, 2f);
            bool up = reward.Promoted, down = reward.Demoted;
            Text tier = Ui.Fit(Ui.Label(cell, up ? "Lên bậc " + reward.Tier + "!" : down ? "Xuống bậc " + reward.Tier : "Bậc " + reward.Tier, up ? 36 : 30, up ? UiTheme.Accent : Color.white, TextAnchor.MiddleRight, true), 18);
            Ui.Place(tier.rectTransform, new Vector2(1f, 0.5f), new Vector2(-26f - (w - 440f) * 0.5f, 0f), new Vector2(w - 440f, 56f));
            if (up) PopIn(tier.gameObject, SheetIn + 0.6f, 0.3f, 1.8f);
        }

        /// <summary>1 hàng thẻ nhỏ dưới tên kết quả: mục tiêu nào được (vàng, dấu tích), mục tiêu nào hụt (xám, dấu chéo) — nhìn là biết lần sau cần gì để đủ sao.</summary>
        private void GoalChips(IList<KeyValuePair<string, bool>> goals, float pad, float inner, float y)
        {
            const float gap = 10f, h = 50f;
            float w = Mathf.Min(320f, (inner - gap * (goals.Count - 1)) / goals.Count), x = pad + (inner - w * goals.Count - gap * (goals.Count - 1)) * 0.5f;
            for (int i = 0; i < goals.Count; i++, x += w + gap)
            {
                bool ok = goals[i].Value;
                Image box = Ui.Rounded(_sheet, ok ? new Color(1f, 0.78f, 0.34f, 0.2f) : new Color(1f, 1f, 1f, 0.07f), 25f, "Goal" + i);
                Ui.Place(box.rectTransform, new Vector2(0f, 1f), new Vector2(x + w * 0.5f, y), new Vector2(w, h));
                Image ic = Ui.Icon(box.rectTransform, ok ? UiIcon.Check : UiIcon.Close, ok ? UiTheme.Accent : Bad, 26f);
                Ui.Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(26f, 26f));
                Text t = Ui.Fit(Ui.Label(box.rectTransform, goals[i].Key, 25, ok ? Color.white : UiTheme.InkSoft, TextAnchor.MiddleLeft, ok), 14);
                Ui.Stretch(t.rectTransform, 50f, 2f, 12f, 2f);
                PopIn(box.gameObject, SheetIn + 0.05f + 0.24f * Mathf.Min(i, 3), 0.24f, 0.6f);
            }
        }

        /// <summary>Ô nổi trong tấm kết quả, đặt theo mép trái + mép trên.</summary>
        private RectTransform SheetCell(float x, float top, float w, float h, Color color, string name)
        {
            Image img = Ui.Rounded(_sheet, color, 26f, name);
            Ui.Place(img.rectTransform, new Vector2(0f, 1f), new Vector2(x + w * 0.5f, -top - h * 0.5f), new Vector2(w, h));
            return img.rectTransform;
        }

        /// <summary>Đã bấm nút: tấm kết quả trượt xuống nhanh, hết nhận chạm.</summary>
        public void CloseResult()
        {
            if (_sheet == null || _sheetOut) return;
            _sheetOut = true;
            _sheetT = 0f;
            _sheetGroup.interactable = false;
            _sheetGroup.blocksRaycasts = false;
        }

        // ------------------------------------------------------------------ mỗi khung hình

        /// <summary>Báo cho nhãn nổi biết cụm đồng hồ và chữ lớn giữa màn đang chiếm chỗ nào để né ra.</summary>
        private void KeepClear()
        {
            Numbers.Ceiling = (1f - _safe.anchorMax.y) * ((RectTransform)_canvas.transform).rect.height + TopHud;
            Numbers.Keep.Clear();
            Vector4 big = BigAt;
            if (big.z > 0f) Numbers.Keep.Add(big);
        }

        private void TickTower(float dt)
        {
            TickIntro(dt);
            TickRead(dt);
            KeepClear();
            _fight.alpha = Mathf.MoveTowards(_fight.alpha, _fightTo, dt * 5f);
            _hurt = Mathf.MoveTowards(_hurt, 0f, dt * 2.8f);
            foreach (Chip c in _chips)
            {
                if (c.Line == null) continue;
                c.Line.fillAmount = c.Locked ? 0f : 1f - c.Cooldown.fillAmount;
                c.Line.color = c.Ready ? UiTheme.Accent : new Color(1f, 1f, 1f, 0.5f);
                c.Icon.color = new Color(1f, 1f, 1f, c.Locked ? 0.5f : 1f);
            }
            if (_combo != null)
            {
                _comboT -= dt;
                _comboPunch = Mathf.MoveTowards(_comboPunch, 0f, dt * 5f);
                float a = Mathf.Clamp01(_comboT * 4f);
                _combo.color = new Color(UiTheme.Accent.r, UiTheme.Accent.g, UiTheme.Accent.b, a);
                _combo.transform.localScale = Vector3.one * (1f + 0.35f * _comboPunch * _comboPunch);
                if (_combo.gameObject.activeSelf != a > 0f) _combo.gameObject.SetActive(a > 0f);
            }
            TickSheet(dt);
            for (int i = _sparks.Count - 1; i >= 0; i--)
            {
                Spark s = _sparks[i];
                s.Age += dt;
                if (s.Age >= s.Life)
                {
                    if (s.Img != null) Destroy(s.Img.gameObject);
                    _sparks.RemoveAt(i);
                    continue;
                }
                s.Vel *= Mathf.Exp(-3.2f * dt);
                s.Pos += s.Vel * dt;
                s.Vel.y -= 300f * dt;
                float k = s.Age / s.Life;
                s.Img.rectTransform.anchoredPosition = s.Pos;
                s.Img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 260f * s.Age);
                s.Img.rectTransform.localScale = Vector3.one * (1f - k * k);
                _sparks[i] = s;
            }
        }

        private void TickSheet(float dt)
        {
            if (_sheet == null || _sheetT < 0f) return;
            _sheetT += dt;
            float k = Mathf.Clamp01(_sheetT / (_sheetOut ? 0.2f : SheetIn)), low = -_sheetH * 0.5f - 90f, high = SheetGap + _sheetH * 0.5f;
            float e = _sheetOut ? 1f - k * k : 1f - (1f - k) * (1f - k) * (1f - k);
            _sheet.anchoredPosition = new Vector2(0f, Mathf.Lerp(low, high, e));
            _sheetGroup.alpha = _sheetOut ? 1f - k : Mathf.Clamp01(k * 3f);
            if (_sheetOut) return;
            for (int i = 0; i < _starAt.Count; i++)   // từng sao chạm chỗ: tia toé + tiếng cao dần
            {
                Vector3 s = _starAt[i];
                if (s.z <= 0f) continue;
                s.z -= dt;
                _starAt[i] = s;
                if (s.z > 0f) continue;
                Sfx.Play(SoundId.Chime, 0.4f, 1f + 0.18f * _starNo++);
                for (int n = 0; n < 11; n++)
                {
                    float a = (n + Random.value * 0.6f) / 11f * 2f * Mathf.PI, size = Random.Range(18f, 40f);
                    Image img = Ui.Icon(_sheet, n % 3 == 0 ? UiIcon.Star : UiIcon.Sparkle, n % 2 == 0 ? UiTheme.Gold : Color.white, size, "Spark");
                    img.raycastTarget = false;
                    Ui.Place(img.rectTransform, new Vector2(0.5f, 1f), new Vector2(s.x, s.y), new Vector2(size, size));
                    _sparks.Add(new Spark { Img = img, Pos = new Vector2(s.x, s.y), Vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(420f, 860f), Life = Random.Range(0.45f, 0.8f), Size = size });
                }
            }
        }
    }
}
