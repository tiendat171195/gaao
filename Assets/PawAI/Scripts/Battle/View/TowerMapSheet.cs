using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Tờ giấy khung gỗ dưới đáy bản đồ tháp: tầng đang chọn gặp ai, hệ gì (lợi / bất lợi), luật bãi, mục tiêu 3 sao + thử thách, thưởng (đã nhận thì mờ),
    /// lực chiến so với bé và nút đánh. Đổi tầng chỉ thay ruột thẻ, không che bản đồ. Viên "Về tầng N" hiện khi đã cuộn ra xa tầng đang tới lượt.
    /// </summary>
    public sealed partial class TowerMap
    {
        private static readonly string[] DifficultyNames = { "Dễ", "Vừa sức", "Khó", "Rất khó" };

        private RectTransform _sheet, _body, _back;
        private Image _backArrow;
        private CanvasGroup _sheetGroup;
        private Text _backText;

        private void BuildSheet()
        {
            _sheet = Ui.Node(_safe, "Sheet");
            _sheetGroup = _sheet.gameObject.AddComponent<CanvasGroup>();
            Ui.Place(_sheet, new Vector2(0.5f, 0f), new Vector2(0f, Edge + SheetH * 0.5f), new Vector2(PanelW, SheetH));
            Ui.Sheet(_sheet, 42f).raycastTarget = true;

            _back = Ui.Node(_safe, "BackToNext");
            Ui.Place(_back, new Vector2(0.5f, 0f), new Vector2(ViewW * (FocusU - 0.5f), Edge + SheetH + 50f), new Vector2(270f, 64f));
            Ui.ShadowFor(_back, 34f, 0.35f, 8f);
            Image pill = Ui.Rounded(_back, UiTheme.Accent, 34f, "Pill");
            Ui.Stretch(pill.rectTransform);
            pill.raycastTarget = true;
            _backArrow = Ui.Icon(_back, UiIcon.Up, UiTheme.InkDark, 34f);
            Ui.Place(_backArrow.rectTransform, new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(34f, 34f));
            _backText = Ui.Fit(Ui.Label(_back, "", 28, UiTheme.InkDark, TextAnchor.MiddleLeft, true), 16);
            Ui.Stretch(_backText.rectTransform, 68f, 2f, 16f, 2f);
            var b = _back.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() =>
            {
                if (_enterT >= 0f || _warpTo > 0) return;
                Sfx.Play(SoundId.UiTap, 0.3f);
                Select(_tower.NextFloor, true);
            });
            _back.gameObject.SetActive(false);
        }

        /// <summary>Viên "Về tầng N": hiện khi tầng đang tới lượt đã trôi khỏi khoảng nhìn giữa 2 thẻ kính.</summary>
        private void TickBack()
        {
            int next = _tower.NextFloor;
            bool above = next > _at, show = Mathf.Abs(next - _at) > 3.4f && float.IsNaN(_goal) && _warpTo == 0 && _climb == 0;
            if (_back.gameObject.activeSelf != show) _back.gameObject.SetActive(show);
            if (!show) return;
            _backArrow.sprite = UiIcons.Get(above ? UiIcon.Up : UiIcon.Down);
            string text = "Về tầng " + next;
            if (_backText.text != text) _backText.text = text;
        }

        private void Select(int floor, bool glide)
        {
            floor = Mathf.Clamp(floor, 1, TowerConfig.Floors);
            bool same = floor == _selected;
            if (_world != null) _world.Pick(floor, _selected == 0 || same);
            _selected = floor;
            if (glide) GlideTo(floor);
            if (!same) FillSheet(TowerMapModel.Node(_tower, floor, _mine));
        }

        // ------------------------------------------------------------------ ruột thẻ

        /// <summary>Ô nổi trong thẻ, đặt theo mép trái + mép trên của thẻ.</summary>
        private RectTransform Cell(float x, float top, float w, float h, Color color, string name)
        {
            Image img = Ui.Rounded(_body, color, 26f, name);
            Ui.Place(img.rectTransform, new Vector2(0f, 1f), new Vector2(x + w * 0.5f, -top - h * 0.5f), new Vector2(w, h));
            return img.rectTransform;
        }

        private static Text Put(RectTransform cell, string text, int size, Color color, float left, float right, float bottom, float top, bool title, int min,
                                TextAnchor align = TextAnchor.MiddleLeft)
        {
            Text t = Ui.Fit(Ui.Label(cell, text, size, color, align, title), min);
            Ui.Stretch(t.rectTransform, left, bottom, right, top);
            return t;
        }

        private static void PutIcon(RectTransform cell, UiIcon icon, Color color, float x, float size)
        {
            Image i = Ui.Art(cell, icon, new Color(color.r, color.g, color.b), size, color.a);
            Ui.Place(i.rectTransform, new Vector2(0f, 0.5f), new Vector2(x, 0f), i.rectTransform.sizeDelta);
        }

        private void FillSheet(TowerNodeInfo n)
        {
            if (_body != null) Destroy(_body.gameObject);
            _body = Ui.Node(_sheet, "Body");
            Ui.Stretch(_body);
            var pop = _body.gameObject.AddComponent<UiPop>();
            pop.From = 0.975f;
            pop.Duration = 0.18f;

            TowerFloor f = n.Floor;
            const float pad = 32f;
            float w = PanelW - pad * 2f;

            // hàng đầu: huy hiệu, tên, nhãn, sao
            RectTransform portrait = Ui.Node(_body, "Foe");
            Ui.Place(portrait, new Vector2(0f, 1f), new Vector2(pad + 55f, -76f), new Vector2(110f, 110f));
            Portrait(portrait, n);
            float tx = pad + 128f, tw = w - 128f - 180f;
            Text name = Ui.Fit(Ui.Label(_body, TowerFights.FoeNameFor(f, _allSpecies) ?? "?", 46, UiTheme.Ink, TextAnchor.MiddleLeft, true), 24);
            Ui.Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(tx + tw * 0.5f, -48f), new Vector2(tw, 56f));
            float x = tx;
            SheetTag("Tầng " + f.Number, n.Current ? UiTheme.Accent : UiTheme.PaperDeep, UiTheme.InkDark, 124f, ref x);
            if (f.Boss) SheetTag("TRÙM", Prim.Hex("#B02A46"), Color.white, 104f, ref x);
            else if (f.Elite) SheetTag("TINH ANH", Tone(EliteColor, 0.55f), Color.white, 146f, ref x);
            else if (f.Kind == TowerFloorKind.Trial) SheetTag("THỬ THÁCH", Tone(TrialColor, 0.5f), Color.white, 162f, ref x);
            string kind = f.Monster ? "Quái · " + f.Theme.Name : "Bé nhiễm bóng · " + ElementSkills.StageName((int)f.Stage);
            string who = (f.Boss || f.Elite) && !string.IsNullOrEmpty(f.FoeTitle) ? f.FoeTitle : kind;
            Text sub = Ui.Fit(Ui.Label(_body, who, 27, UiTheme.InkSoft, TextAnchor.MiddleLeft), 17);
            float sw = PanelW - pad - x;
            Ui.Place(sub.rectTransform, new Vector2(0f, 1f), new Vector2(x + 4f + sw * 0.5f, -104f), new Vector2(sw - 8f, 38f));
            SheetStars(n);

            // hệ (lợi / bất lợi) + luật bãi
            const float rowB = 142f, hB = 102f;
            float half = (w - 14f) * 0.44f;
            ElementCell(Cell(pad, rowB, half, hB, UiTheme.PaperCell, "Element"), n);
            RectTransform haz = Cell(pad + half + 14f, rowB, w - half - 14f, hB, UiTheme.PaperCell, "Hazard");
            Color glow = Prim.Hex(TowerLooks.Of(f.Block).Glow);
            Image dark = Ui.Img(haz, UiSprites.Dot(), Tone(Prim.Hex(TowerLooks.Of(f.Block).Near), 1.15f), "Disc");   // biểu tượng phát sáng cần nền tối
            Ui.Place(dark.rectTransform, new Vector2(0f, 0.5f), new Vector2(50f, 0f), new Vector2(74f, 74f));
            Image motif = Ui.Img(dark.rectTransform, TowerArt.Emblem(f.Block), glow, "Motif");
            Ui.Place(motif.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48f, 48f));
            Put(haz, "Luật bãi: " + f.Theme.HazardName, 27, UiTheme.Ink, 94f, 14f, 63f, 5f, true, 17);
            Text hint = Put(haz, f.Theme.HazardHint, 23, UiTheme.InkSoft, 94f, 10f, 5f, 37f, false, 16);   // câu dài xuống 2 dòng, khỏi co chữ quá nhỏ
            hint.lineSpacing = 0.86f;

            // mục tiêu
            Goals(f, n, pad, 254f, w, 56f);
            Prizes(f, pad, 320f, w, 82f);
            FightRow(n, pad, 414f, w, 118f);
        }

        /// <summary>Ảnh đối thủ trên thẻ: đĩa màu hệ + vành; trùm có vành đỏ + sọ, quái có dấu chân.</summary>
        private static void Portrait(RectTransform at, TowerNodeInfo n)
        {
            bool el = n.Element != BattleElement.None;
            Color main = el ? UiTheme.Main(BattleUi.StyleOf(n.Element)) : Prim.Hex(n.Floor.Monster ? "#7A4A86" : "#6A6484");
            Color rim = n.Floor.Boss ? Prim.Hex("#FF5C73") : n.Floor.Elite ? EliteColor : n.Floor.Kind == TowerFloorKind.Trial ? TrialColor : UiTheme.WoodRim;
            Image halo = Ui.Img(at, UiSprites.SoftGlow(), Alpha(n.Floor.Boss ? rim : main, 0.55f), "Halo");
            Ui.Stretch(halo.rectTransform, -40f, -40f, -40f, -40f);
            Ui.Stretch(Ui.Img(at, UiSprites.Dot(), rim, "Rim").rectTransform);
            Ui.Stretch(Ui.Img(at, UiSprites.Dot(), Tone(main, 0.62f), "Disc").rectTransform, 7f, 7f, 7f, 7f);
            Image light = Ui.Img(at, UiSprites.SoftGlow(), Alpha(Color.Lerp(main, Color.white, 0.35f), 0.9f), "Light");
            Ui.Stretch(light.rectTransform, 8f, 26f, 8f, -8f);
            Image ic = Ui.Icon(at, n.Floor.Boss ? UiIcon.Skull : el ? BattleUi.IconOf(n.Element) : UiIcon.Paw, Color.white, 70f);
            Ui.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70f, 70f));
            if (!n.Floor.Boss || !el) return;
            Image small = Ui.Img(at, UiSprites.Dot(), UiTheme.Wood, "ElRim");   // trùm có hệ: chấm hệ ở góc
            Ui.Place(small.rectTransform, new Vector2(1f, 0f), new Vector2(-14f, 16f), new Vector2(54f, 54f));
            Ui.Stretch(Ui.Img(small.rectTransform, UiSprites.Dot(), main, "El").rectTransform, 5f, 5f, 5f, 5f);
            Image e = Ui.Icon(small.rectTransform, BattleUi.IconOf(n.Element), Color.white, 28f);
            Ui.Place(e.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f));
        }

        private void SheetTag(string text, Color back, Color ink, float w, ref float x)
        {
            Image p = Ui.Rounded(_body, back, 20f, "Tag");
            Ui.Place(p.rectTransform, new Vector2(0f, 1f), new Vector2(x + w * 0.5f, -104f), new Vector2(w, 40f));
            Text t = Ui.Fit(Ui.Label(p.rectTransform, text, 25, ink, TextAnchor.MiddleCenter, true), 14);
            Ui.Stretch(t.rectTransform, 10f, 1f, 10f, 1f);
            x += w + 10f;
        }

        private void SheetStars(TowerNodeInfo n)
        {
            if (n.Locked)
            {
                Image lk = Ui.Icon(_body, UiIcon.Lock, UiTheme.InkSoft, 54f);
                Ui.Place(lk.rectTransform, Vector2.one, new Vector2(-64f, -50f), new Vector2(50f, 50f));
                return;
            }
            for (int i = 0; i < 3; i++)
            {
                Image s = Ui.Icon(_body, UiIcon.Star, i < n.Stars ? UiTheme.Accent : new Color(0.55f, 0.37f, 0.2f, 0.24f), 56f);
                Ui.Place(s.rectTransform, Vector2.one, new Vector2(-60f - (2 - i) * 53f, -48f + (i == 1 ? 4f : 0f)), new Vector2(53f, 53f));
            }
        }

        private void ElementCell(RectTransform cell, TowerNodeInfo n)
        {
            TowerFloor f = n.Floor;
            string head, tail;
            UiIcon icon = UiIcon.Paw;
            Color c = UiTheme.InkOff;
            if (f.Monster)
            {
                bool weak = n.Weak != BattleElement.None;
                head = weak ? "Sợ hệ " + ElementSkills.ElementName(n.Weak) : "Quái không hệ";
                tail = n.Resist != BattleElement.None ? "Kháng hệ " + ElementSkills.ElementName(n.Resist) : "Không kháng hệ nào";
                if (weak)
                {
                    icon = BattleUi.IconOf(n.Weak);
                    c = UiTheme.Main(BattleUi.StyleOf(n.Weak));
                }
            }
            else if (n.Element == BattleElement.None)
            {
                head = "Chưa có hệ";
                tail = "Đối thủ còn nhỏ, chỉ cắn và lướt";
            }
            else
            {
                head = "Hệ " + ElementSkills.ElementName(n.Element);
                icon = BattleUi.IconOf(n.Element);
                c = UiTheme.Main(BattleUi.StyleOf(n.Element));
                tail = _mine == BattleElement.None ? "Bé mình chưa có hệ" : "Ngang sức với bé hệ " + ElementSkills.ElementName(_mine);
            }
            Color tc = UiTheme.InkSoft;
            if (n.Match > 0)
            {
                tail = "Có lợi: đòn hệ của bé đau hơn";
                tc = UiTheme.LeafDeep;
            }
            else if (n.Match < 0)
            {
                tail = f.Monster ? "Bất lợi: quái kháng hệ của bé" : "Bất lợi: đối thủ khắc hệ của bé";
                tc = UiTheme.InkBad;
            }
            Image disc = Ui.Img(cell, UiSprites.Dot(), Alpha(c, 0.95f), "Disc");
            Ui.Place(disc.rectTransform, new Vector2(0f, 0.5f), new Vector2(48f, 0f), new Vector2(62f, 62f));
            Image ic = Ui.Icon(disc.rectTransform, icon, icon == UiIcon.Paw ? UiTheme.InkDark : Color.white, 38f);   // không hệ = đĩa xám nhạt, dấu chân tối
            Ui.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(38f, 38f));
            Put(cell, head, 27, UiTheme.Ink, 90f, 12f, 63f, 5f, true, 17);
            Text t = Put(cell, tail, 24, tc, 90f, 10f, 5f, 37f, false, 16);
            t.lineSpacing = 0.86f;
        }

        /// <summary>3 mục tiêu sao + thử thách (nếu có), mỗi mục 1 ô.</summary>
        private void Goals(TowerFloor f, TowerNodeInfo n, float x, float top, float w, float h)
        {
            bool trial = f.Trial != TowerTrial.None;
            var text = new List<string> { "Thắng trong " + Mathf.RoundToInt(_tower.Config.TimeLimit) + " giây", "Còn từ " + Mathf.RoundToInt(_tower.Config.TwoStarHp * 100f) + "% máu", "Trong " + Mathf.RoundToInt(f.TimeTarget) + " giây" };
            if (trial) text.Add(TowerBook.TrialText(f.Trial));
            float[] share = trial ? new[] { 0.225f, 0.235f, 0.205f, 0.335f } : new[] { 0.36f, 0.33f, 0.31f };
            const float gap = 12f;
            float usable = w - gap * (text.Count - 1);
            for (int i = 0; i < text.Count; i++)
            {
                bool isTrial = i == 3;
                float cw = usable * share[i];
                RectTransform cell = Cell(x, top, cw, h, isTrial ? Alpha(TrialColor, 0.3f) : UiTheme.PaperCell, "Goal" + i);
                PutIcon(cell, isTrial ? UiIcon.Bolt : UiIcon.Star, isTrial ? TrialInk : UiTheme.GoldDeep, 32f, 34f);
                Text t = Put(cell, text[i] + (isTrial && n.TrialDone ? " ✓" : ""), 25, UiTheme.Ink, 56f, 10f, 2f, 2f, true, 15);
                t.lineSpacing = 0.85f;
                x += cw + gap;
            }
        }

        private void Prizes(TowerFloor f, float x, float top, float w, float h)
        {
            List<TowerPrize> list = TowerMapModel.Prizes(_tower, f.Number);
            const float gap = 12f;
            float cw = (w - gap * (list.Count - 1)) / list.Count;
            foreach (TowerPrize p in list)
            {
                RectTransform cell = Cell(x, top, cw, h, p.Taken ? Alpha(UiTheme.PaperCell, 0.07f) : Alpha(UiTheme.Honey, 0.55f), "Prize" + p.Kind);
                float a = p.Taken ? 0.42f : 1f;
                UiIcon icon = p.Kind == TowerPrizeKind.BossChest ? UiIcon.Chest : p.Kind == TowerPrizeKind.Title ? UiIcon.Crown : p.Kind == TowerPrizeKind.NewStar ? UiIcon.Star
                            : p.Kind == TowerPrizeKind.Trial ? UiIcon.Bolt : UiIcon.Coin;
                PutIcon(cell, icon, Alpha(p.Kind == TowerPrizeKind.Trial ? TrialInk : UiTheme.GoldDeep, a), 44f, 48f);
                string label = p.Kind == TowerPrizeKind.FirstClear ? "Qua lần đầu" : p.Kind == TowerPrizeKind.NewStar ? "Đủ 3 sao" : p.Kind == TowerPrizeKind.Trial ? "Thử thách"
                             : p.Kind == TowerPrizeKind.BossChest ? "Rương trùm" : "Đánh lại · còn " + _tower.RepeatsLeftToday + " lượt";
                if (p.Kind == TowerPrizeKind.Title)   // danh hiệu: tên dài, dùng cả ô
                {
                    Text name = Put(cell, TowerService.TitleName(f.Block), 24, Alpha(UiTheme.Ink, a), 76f, 6f, 4f, 4f, true, 15);
                    name.lineSpacing = 0.8f;
                    x += cw + gap;
                    continue;
                }
                string value = p.Taken ? (p.Kind == TowerPrizeKind.Repeat ? "hết lượt" : "đã nhận") : "+" + p.Coins + " Coin";
                Put(cell, label, 22, Alpha(UiTheme.InkSoft, a), 78f, 10f, h * 0.52f, 8f, false, 13);
                Put(cell, value, 31, Alpha(UiTheme.Ink, a), 78f, 10f, 8f, h * 0.42f, true, 14);
                x += cw + gap;
            }
        }

        private void FightRow(TowerNodeInfo n, float x, float top, float w, float h)
        {
            TowerFloor f = n.Floor;
            float left = w * 0.44f;
            RectTransform cell = Cell(x, top, left, h, UiTheme.PaperCell, "Power");
            int rec = Mathf.RoundToInt(_tower.RecommendedPower(f.Number)), mine = Mathf.RoundToInt(_myPower);
            int diff = (int)_tower.DifficultyOf(f.Number);
            Color dc = diff == 0 ? UiTheme.LeafDeep : diff == 1 ? UiTheme.InkAccent : diff == 2 ? Prim.Hex("#C4551E") : UiTheme.InkBad;
            Image tag = Ui.Rounded(cell, Alpha(dc, 0.2f), 20f, "Difficulty");
            Ui.Place(tag.rectTransform, Vector2.one, new Vector2(-80f, -27f), new Vector2(130f, 38f));
            Text dt = Ui.Fit(Ui.Label(tag.rectTransform, DifficultyNames[diff], 25, dc, TextAnchor.MiddleCenter, true), 15);
            Ui.Stretch(dt.rectTransform, 8f, 1f, 8f, 1f);
            Text cap = Ui.Fit(Ui.Label(cell, "Lực chiến", 26, UiTheme.InkSoft, TextAnchor.MiddleLeft), 16);
            Ui.Place(cap.rectTransform, new Vector2(0f, 1f), new Vector2(24f + 110f, -27f), new Vector2(220f, 38f));
            // 2 thanh so sánh cùng thang: bé (màu độ khó) và mức đề nghị (trắng mờ)
            float max = Mathf.Max(1f, Mathf.Max(rec, mine));
            PowerBar(cell, "Bé", mine, mine / max, dc, -64f, left);
            PowerBar(cell, "Đề nghị", rec, rec / max, new Color(0.6f, 0.47f, 0.34f, 0.8f), -95f, left);

            bool can = _tower.CanStart(f.Number, out string why);
            float bw = w - left - 14f;
            string label = can ? (f.Boss ? (n.Cleared ? "Đánh lại trùm" : "Khiêu chiến trùm") : n.Cleared ? "Đánh lại" : "Vào trận")
                         : n.Locked ? "Qua tầng " + (f.Number - 1) + " để mở" : char.ToUpperInvariant(why[0]) + why.Substring(1);
            Button fight = Ui.Button(_body, label, can ? UiStyle.Gold : UiStyle.Stone, new Vector2(bw, h - 6f), can ? UiIcon.Sword : UiIcon.Lock, can ? 46 : 32, 36f, "Fight");
            Ui.Place((RectTransform)fight.transform, new Vector2(0f, 1f), new Vector2(x + left + 14f + bw * 0.5f, -top - h * 0.5f), new Vector2(bw, h - 6f));
            Ui.Restyle(fight, can ? UiStyle.Gold : UiStyle.Stone, can);
            if (can) fight.onClick.AddListener(() => Fight(f.Number));
        }

        private static void PowerBar(RectTransform cell, string label, int value, float share, Color color, float y, float w)
        {
            Text t = Ui.Fit(Ui.Label(cell, label, 23, UiTheme.Ink, TextAnchor.MiddleLeft), 14);
            Ui.Place(t.rectTransform, new Vector2(0f, 1f), new Vector2(24f + 46f, y), new Vector2(92f, 32f));
            float bw = w - 24f - 100f - 98f;
            UiBar bar = Ui.Bar(cell, new Vector2(bw, 17f), color, new Color(0.35f, 0.2f, 0.1f, 0.25f), false, "Bar");
            Ui.Place((RectTransform)bar.transform, new Vector2(0f, 1f), new Vector2(24f + 98f + bw * 0.5f, y), new Vector2(bw, 17f));
            bar.Set(share, true);
            Text v = Ui.Fit(Ui.Label(cell, Ui.Number(value), 26, UiTheme.Ink, TextAnchor.MiddleRight, true), 15);
            Ui.Place(v.rectTransform, Vector2.one, new Vector2(-18f - 40f, y), new Vector2(80f, 32f));
        }
    }
}
