using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Chọn 6 chiêu mang đi 1vs1 và Leo tháp (G96, màn DỌC): hàng trên là 6 lá bùa đang mang, dưới là mọi chiêu trong sách (chiêu chung, chiêu hệ).
    /// Chạm 1 chiêu để mang / bỏ lại, dòng giữa nói chiêu đó làm gì + hồi mấy giây. Chưa học thì mờ, ghi màn dạy. Ô trống thì bé tự chọn thêm lúc đấu.
    /// Bé chưa có hệ: phần chiêu hệ chỉ ghi phải chờ, không lộ hệ sắp tới. Lưu ngay mỗi lần chạm (onChange), không có hộp thoại xác nhận.
    /// </summary>
    public sealed class SkillPickView : MonoBehaviour
    {
        private const float CellW = 198f, CellH = 214f;
        private static readonly Color Back = new Color(0.137f, 0.079f, 0.045f, 0.9f);

        private RectTransform _safe, _slots, _grid;
        private Text _name, _deed;
        private BattleKit _kit;
        private int _learned, _moves;
        private SkillId _look;
        private Action<int> _onChange;
        private Action _onDone;

        /// <summary>learned = chiêu đã học, moves = 6 chiêu đang mang, kit = bộ chiêu của bé (hệ, chỉ số riêng). onChange(moves) mỗi lần đổi.</summary>
        public static SkillPickView Open(int learned, int moves, BattleKit kit, Action<int> onChange, Action onDone)
        {
            var go = new GameObject("PawAI_SkillPick");
            var v = go.AddComponent<SkillPickView>();
            v._learned = SkillBook.Allowed(learned, kit);
            v._moves = moves & v._learned;
            v._kit = kit;
            v._onChange = onChange;
            v._onDone = onDone;
            v._safe = Ui.Canvas("SkillPickCanvas", 48, out Canvas canvas, go.transform);
            Image dim = Ui.Img(canvas.transform, null, Back, "Back");
            Ui.Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            dim.transform.SetAsFirstSibling();
            v.Head();
            foreach (SkillInfo k in SkillBook.All)
                if (SkillBook.Has(v._moves, k.Id)) { v._look = k.Id; break; }
            v.Redraw(null);
            return v;
        }

        public void Close()
        {
            if (this != null && gameObject != null) Destroy(gameObject);
        }

        private void Head()
        {
            RectTransform sign = Ui.Node(_safe, "Sign");
            Ui.Place(sign, new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(720f, 108f));
            Ui.ShadowFor(sign, 40f, 0.3f, 6f);
            Ui.Board(sign, 34f, "Back");
            Text t = Ui.Fit(BattleUi.Outlined(sign, "6 CHIÊU MANG ĐI ĐẤU", 48, UiTheme.OnWood), 28);
            Ui.Stretch(t.rectTransform, 34f, 8f, 34f, 8f);

            RectTransform info = Ui.Node(_safe, "Info");
            Ui.Place(info, new Vector2(0.5f, 1f), new Vector2(0f, -442f), new Vector2(1010f, 116f));
            Ui.Sheet(info, 30f);
            _name = Ui.Fit(Ui.Label(info, "", 33, UiTheme.Ink, TextAnchor.MiddleCenter, true), 20);
            Ui.Place(_name.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 24f), new Vector2(950f, 46f));
            _deed = Ui.Fit(Ui.Label(info, "", 27, UiTheme.InkSoft, TextAnchor.MiddleCenter), 18);
            Ui.Place(_deed.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -22f), new Vector2(950f, 42f));

            Button done = Ui.Button(_safe, "Xong", UiStyle.Gold, new Vector2(620f, 128f), UiIcon.Check, 50, -1f, "Done");
            Ui.Place((RectTransform)done.transform, new Vector2(0.5f, 0f), new Vector2(0f, 88f), new Vector2(620f, 128f));
            done.onClick.AddListener(() => _onDone?.Invoke());
        }

        /// <summary>Chạm 1 chiêu: đang mang thì bỏ lại, chưa mang thì thêm vào (đủ 6 thì nhắc bỏ bớt).</summary>
        private void Tap(SkillInfo k)
        {
            Sfx.Play(SoundId.UiTap, 0.3f);
            _look = k.Id;
            string note = null;
            if (!SkillBook.Has(_learned, k.Id)) note = "Chưa học. Thắng màn " + k.LessonCode + " là bé biết chiêu này";
            else if (SkillBook.Has(_moves, k.Id)) _moves &= ~k.Bit;
            else if (SkillBook.CountOf(_moves) >= SkillBook.LoadoutSize) note = "Đủ 6 chiêu rồi, chạm một lá ở trên để bỏ bớt đã nhé";
            else _moves |= k.Bit;
            if (note == null) _onChange?.Invoke(_moves);
            Redraw(note);
        }

        private void Redraw(string note)
        {
            SkillInfo at = SkillBook.Get(_look);
            _name.text = at == null ? "Chọn chiêu cho bé" : SkillBook.NameOf(at.Id, _kit) + " · " + SkillBook.TypeName(at.Type) + " · " + Wait(at);
            _deed.text = note ?? at?.Deed ?? "Dùng cho 1vs1 và Leo tháp. Đi săn thì mang được hết";
            _deed.color = note != null ? Prim.Hex("#B3402E") : UiTheme.InkSoft;

            if (_slots != null) Destroy(_slots.gameObject);
            _slots = Ui.Node(_safe, "Slots");
            Ui.Place(_slots, new Vector2(0.5f, 1f), new Vector2(0f, -262f), new Vector2(1020f, 210f));
            var mine = new List<SkillInfo>();
            foreach (SkillInfo k in SkillBook.All)
                if (SkillBook.Has(_moves, k.Id)) mine.Add(k);
            for (int i = 0; i < SkillBook.LoadoutSize; i++)
            {
                RectTransform c = Ui.Node(_slots, "Slot" + (i + 1));
                Ui.Place(c, new Vector2(0.5f, 0.5f), new Vector2((i - 2.5f) * 168f, 0f), new Vector2(150f, 196f));
                if (i < mine.Count) Paper(c, mine[i], 34f);
                else
                {
                    Image hole = Ui.Rounded(c, new Color(1f, 0.93f, 0.8f, 0.1f), 24f, "Hole");
                    Ui.Stretch(hole.rectTransform);
                    Ui.Edge(c, 24f, new Color(1f, 0.93f, 0.8f, 0.35f));
                    Text free = Ui.Fit(Ui.Label(c, "Tự chọn", 25, UiTheme.OnWoodSoft, TextAnchor.MiddleCenter, true), 16);
                    Ui.Stretch(free.rectTransform, 8f, 8f, 8f, 8f);
                }
            }

            if (_grid != null) Destroy(_grid.gameObject);
            _grid = Ui.Node(_safe, "Grid");
            Ui.Place(_grid, new Vector2(0.5f, 1f), new Vector2(0f, -1080f), new Vector2(1020f, 1100f));
            Rows("Chiêu chung", false, -24f);
            if (_kit.HasElement) Rows("Chiêu hệ", true, -24f - 60f - 2f * CellH);
            else Waiting(-24f - 60f - 2f * CellH);
        }

        private void Rows(string title, bool elemental, float top)
        {
            Caption(title, top);
            int i = 0;
            foreach (SkillInfo k in SkillBook.All)
            {
                if (k.Elemental != elemental) continue;
                RectTransform c = Ui.Node(_grid, k.Id.ToString());
                Ui.Place(c, new Vector2(0.5f, 1f), new Vector2((i % 5 - 2f) * (CellW + 6f), top - 34f - CellH * 0.5f - (i / 5) * CellH), new Vector2(CellW - 6f, CellH - 12f));
                Cell(c, k);
                i++;
            }
        }

        private void Caption(string title, float top)
        {
            Text t = Ui.Label(_grid, title, 32, UiTheme.OnWood, TextAnchor.MiddleLeft, true);
            Ui.Place(t.rectTransform, new Vector2(0f, 1f), new Vector2(320f, top), new Vector2(620f, 44f));
        }

        private void Waiting(float top)
        {
            Caption("Chiêu hệ", top);
            RectTransform c = Ui.Node(_grid, "Wait");
            Ui.Place(c, new Vector2(0.5f, 1f), new Vector2(0f, top - 34f - 130f), new Vector2(1000f, 250f));
            Ui.Sheet(c, 36f, UiTheme.PaperOff);
            Image icon = Ui.Icon(c, UiIcon.Lock, UiTheme.InkOff, 84f);
            Ui.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 56f), new Vector2(84f, 84f));
            Text t = Ui.Fit(Ui.Label(c, "Chờ bé tiến hóa rồi học ở map 4 trở đi", 34, UiTheme.InkSoft, TextAnchor.MiddleCenter, true), 20);
            Ui.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -44f), new Vector2(920f, 60f));
        }

        private void Cell(RectTransform c, SkillInfo k)
        {
            bool known = SkillBook.Has(_learned, k.Id), on = SkillBook.Has(_moves, k.Id);
            Ui.Sheet(c, 28f, known ? UiTheme.Card : UiTheme.PaperOff);
            if (_look == k.Id) Ui.Edge(c, 28f, UiTheme.AccentDeep);
            Image b = Ui.Img(c, ShapeLook.Badge(k.Shape), known ? Color.white : new Color(1f, 1f, 1f, 0.38f), "Shape");
            Ui.Place(b.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(108f, 108f));
            b.raycastTarget = false;
            Text n = Ui.Fit(Ui.Label(c, SkillBook.NameOf(k.Id, _kit), 27, known ? UiTheme.Ink : UiTheme.InkOff, TextAnchor.MiddleCenter, true), 13);
            Ui.Place(n.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(CellW - 42f, 38f));
            Text d = Ui.Fit(Ui.Label(c, known ? Wait(k) : "Màn " + k.LessonCode, 23, known ? UiTheme.InkAccent : UiTheme.InkOff, TextAnchor.MiddleCenter, true), 14);
            Ui.Place(d.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(CellW - 26f, 32f));
            if (on)
            {
                Image m = Ui.Img(c, UiSprites.Dot(), UiTheme.WoodDark, "On");
                Ui.Place(m.rectTransform, new Vector2(1f, 1f), new Vector2(-27f, -27f), new Vector2(46f, 46f));
                Image tick = Ui.Icon(m.rectTransform, UiIcon.Check, UiTheme.OnWood, 30f);
                Ui.Place(tick.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f));
            }
            Press(c, k);
        }

        /// <summary>Lá bùa giấy của 1 chiêu đang mang.</summary>
        private void Paper(RectTransform c, SkillInfo k, float pad)
        {
            Ui.ShadowFor(c, 20f, 0.32f, 6f);
            Image body = Ui.Img(c, UiSprites.Talisman(), Color.white, "Paper");
            Ui.Stretch(body.rectTransform);
            body.raycastTarget = true;
            Image ink = Ui.Img(c, ShapeLook.Stroke(k.Shape), ShapeLook.Ink(ShapeLook.Of(k.Shape)), "Ink");
            Ui.Place(ink.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(150f - pad, 150f - pad));
            ink.raycastTarget = false;
            Text n = Ui.Fit(Ui.Label(c, SkillBook.NameOf(k.Id, _kit), 22, UiTheme.Ink, TextAnchor.MiddleCenter, true), 11);
            Ui.Place(n.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(110f, 32f));
            Press(c, k);
        }

        private void Press(RectTransform c, SkillInfo k)
        {
            var b = c.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => Tap(k));
        }

        private string Wait(SkillInfo k) =>
            k.Id == SkillId.Ultimate ? "Đầy Nộ" : "Hồi " + DuelMoves.Wait(k.Id, _kit).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " giây";
    }
}
