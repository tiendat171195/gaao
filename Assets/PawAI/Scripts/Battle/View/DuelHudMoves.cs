using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// HUD thao tác của trận 1vs1 / Leo tháp (G69, Dat 24/12: "Chỉ giữ cách vuốt để né thôi. Và vẽ hình để ra đòn"). Chỉ đọc, không nhận chạm:
    ///  * <b>4 thẻ ấn</b> to dưới đáy: hình phải vẽ + tên đòn, tối đi khi đang hồi, bừng lên khi vẽ được; đang liên chiêu thì thẻ nào nối được sẽ viền vàng;
    ///  * <b>viên né</b>: còn mấy lượt vuốt, lượt kế hồi tới đâu;
    ///  * <b>liên chiêu</b>: số lần nối + phần lực cộng thêm + vạch thời gian còn lại để nối tiếp;
    ///  * <b>"VUỐT!"</b> bật lên cạnh bé đúng lúc vuốt là né chuẩn;
    ///  * <b>dải Tuyệt chiêu</b> chạy ngang màn + <b>vạch tốc độ</b> chụm vào giữa lúc né chuẩn, liên chiêu cao, tung Tuyệt chiêu.
    /// </summary>
    public sealed partial class DuelHud
    {
        private const float CardW = 246f, CardH = 224f, CardGap = 12f, CardY = 16f + 150f + 20f + CardH * 0.5f;
        private const float DodgeH = 58f, DodgeY = CardY + CardH * 0.5f + 44f, HintH = 60f;
        private const float HintY = DodgeY + DodgeH * 0.5f * 1.12f + 8f + HintH * 0.5f;   // dòng nhắc nằm trên viên né (kể cả lúc viên né nảy to 1,12 lần)
        private const int Lines = 30;
        private static readonly Color SwipeGold = Prim.Hex("#FFE27A"), DodgeBlue = Prim.Hex("#9BE7FF"), CardDark = new Color(0.179f, 0.104f, 0.059f, 0.82f);
        private static readonly Color[] ChainTone = { Color.white, Prim.Hex("#9BE7FF"), Prim.Hex("#7DE8A6"), Prim.Hex("#FFE27A"), Prim.Hex("#FF9F43"), Prim.Hex("#FF6BD6") };

        /// <summary>1 thẻ ấn: 0 Vồ, 1 chiêu hệ, 2 khiên hệ, 3 Tuyệt chiêu.</summary>
        private sealed class Chip
        {
            public RectTransform Root;
            public SkillFace Face;
            public Image Icon, Cooldown, Glow, Rim, Flash;
            public Text Name, Lock;
            public Color Tone;
            public bool Locked = true, Ready;
            public float Pop, Hit;
            public CardMotion Move;
        }

        public const int Chips = 4;

        private readonly Chip[] _chips = new Chip[Chips];
        private readonly Image[] _pips = new Image[3], _pipFill = new Image[3];
        private RectTransform _dodge, _chainRoot, _swipe, _cut;
        private Text _dodgeText, _chainNo, _chainWord, _swipeText, _cutName, _cutWho;
        private Image _chainFill, _dodgeBack, _cutBand;
        private readonly Image[] _cutEdge = new Image[2], _cutStreak = new Image[9], _rays = new Image[Lines];
        private readonly float[] _rayA = new float[Lines];
        private int _chain, _chainLast = -1;
        private float _chainLeft, _chainPunch, _chainA, _swipeA, _cutT = -1f, _rush, _dodgePunch;
        private bool _swipeOn;
        private Color _rushTone = Color.white;
        private string _dodgeLabel = "";

        private void BuildMoves()
        {
            RectTransform rays = Ui.Node(_canvas.transform, "SpeedLines");
            Ui.Stretch(rays);
            rays.SetAsFirstSibling();
            for (int i = 0; i < Lines; i++)
            {
                _rays[i] = Ui.Rounded(rays, Color.clear, 3f, "Ray");
                _rays[i].raycastTarget = false;
                _rays[i].gameObject.SetActive(false);
            }

            _chips[0] = MakeChip(0, UiIcon.Paw, UiTheme.Main(UiStyle.Coral));
            _chips[1] = MakeChip(1, UiIcon.Up, UiTheme.Main(UiStyle.Mint));
            _chips[2] = MakeChip(2, UiIcon.Shield, UiTheme.Main(UiStyle.Teal));
            _chips[3] = MakeChip(3, UiIcon.Star, UiTheme.Main(UiStyle.Gold));

            _dodge = Ui.Node(_safe, "Dodge");
            Ui.Place(_dodge, new Vector2(0.5f, 0f), new Vector2(0f, DodgeY), new Vector2(330f, DodgeH));
            _dodgeBack = Ui.Rounded(_dodge, CardDark, 29f, "Back");
            Ui.Stretch(_dodgeBack.rectTransform);
            _dodgeText = Ui.Fit(BattleUi.Outlined(_dodge, "Vuốt để né", 28, UiTheme.OnWood, TextAnchor.MiddleLeft, 1.5f), 16);
            Ui.Place(_dodgeText.rectTransform, new Vector2(0f, 0.5f), new Vector2(26f + 90f, 0f), new Vector2(180f, 44f));
            for (int i = 0; i < _pips.Length; i++)
            {
                _pips[i] = Ui.Img(_dodge, UiSprites.Dot(), new Color(1f, 1f, 1f, 0.2f), "Pip");
                _pipFill[i] = Ui.Img(_dodge, UiSprites.Dot(), DodgeBlue, "PipFill");
                foreach (Image p in new[] { _pips[i], _pipFill[i] }) Ui.Place(p.rectTransform, new Vector2(1f, 0.5f), new Vector2(-34f - i * 38f, 0f), new Vector2(30f, 30f));
                _pipFill[i].type = Image.Type.Filled;
                _pipFill[i].fillMethod = Image.FillMethod.Radial360;
                _pipFill[i].fillOrigin = 2;
                _pipFill[i].fillClockwise = true;
            }

            _chainRoot = Ui.Node(_safe, "Chain");
            Ui.Place(_chainRoot, new Vector2(0f, 0.5f), new Vector2(170f, 96f), new Vector2(300f, 190f));
            _chainWord = Ui.Fit(BattleUi.Outlined(_chainRoot, "LIÊN CHIÊU", 30, UiTheme.OnWood, TextAnchor.MiddleCenter, 2f), 16);
            Ui.Place(_chainWord.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(300f, 40f));
            _chainNo = Ui.Fit(BattleUi.Outlined(_chainRoot, "x2", 104, UiTheme.OnWood, TextAnchor.MiddleCenter, 4.5f), 40);
            Ui.Place(_chainNo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -8f), new Vector2(300f, 116f));
            Image track = Ui.Rounded(_chainRoot, new Color(0f, 0f, 0f, 0.5f), 6f, "Track");
            Ui.Place(track.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(220f, 12f));
            _chainFill = Ui.Rounded(track.rectTransform, Color.white, 6f, "Fill");
            Ui.Stretch(_chainFill.rectTransform);
            _chainFill.type = Image.Type.Filled;
            _chainFill.fillMethod = Image.FillMethod.Horizontal;
            _chainRoot.gameObject.SetActive(false);

            _swipe = Ui.Node(_canvas.transform, "SwipeNow");
            _swipe.anchorMin = _swipe.anchorMax = Vector2.zero;
            _swipe.sizeDelta = new Vector2(360f, 90f);
            _swipeText = Ui.Fit(BattleUi.Outlined(_swipe, "VUỐT!", 64, SwipeGold, TextAnchor.MiddleCenter, 3.5f), 30);
            Ui.Stretch(_swipeText.rectTransform);
            _swipe.gameObject.SetActive(false);

            _cut = Ui.Node(_canvas.transform, "UltimateCut");
            _cut.anchorMin = new Vector2(0f, 0.5f);
            _cut.anchorMax = new Vector2(1f, 0.5f);
            _cut.pivot = new Vector2(0.5f, 0.5f);
            _cut.anchoredPosition = new Vector2(0f, 420f);
            _cut.sizeDelta = new Vector2(300f, 210f);
            _cut.localRotation = Quaternion.Euler(0f, 0f, 5f);
            _cutBand = Ui.Img(_cut, null, new Color(0.105f, 0.061f, 0.035f, 0.84f), "Band");
            Ui.Stretch(_cutBand.rectTransform);
            for (int i = 0; i < _cutStreak.Length; i++)
            {
                _cutStreak[i] = Ui.Rounded(_cut, Color.white, 3f, "Streak");
                _cutStreak[i].rectTransform.anchorMin = _cutStreak[i].rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            }
            for (int i = 0; i < 2; i++)
            {
                _cutEdge[i] = Ui.Img(_cut, null, Color.white, "Edge");
                RectTransform rt = _cutEdge[i].rectTransform;
                rt.anchorMin = new Vector2(0f, i);
                rt.anchorMax = new Vector2(1f, i);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(0f, 9f);
            }
            _cutWho = Ui.Fit(BattleUi.Outlined(_cut, "", 32, UiTheme.OnWood, TextAnchor.MiddleCenter, 2f), 18);
            Ui.Place(_cutWho.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(900f, 44f));
            _cutName = Ui.Fit(BattleUi.Outlined(_cut, "", 92, UiTheme.OnWood, TextAnchor.MiddleCenter, 5f), 44);
            Ui.Place(_cutName.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(1020f, 120f));
            foreach (Graphic g in _cut.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            foreach (Graphic g in _chainRoot.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            foreach (Graphic g in _dodge.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            _cut.gameObject.SetActive(false);
        }

        private Chip MakeChip(int i, UiIcon icon, Color tone)
        {
            var c = new Chip { Tone = tone, Root = Ui.Node(_safe, "Chip" + i) };
            Ui.Place(c.Root, new Vector2(0.5f, 0f), new Vector2((i - 1.5f) * (CardW + CardGap), CardY), new Vector2(CardW, CardH));
            c.Face = new SkillFace(c.Root, new Vector2(CardW - 26f, CardH), tone, 28);
            c.Glow = c.Face.Glow;
            c.Rim = c.Face.Rim;
            c.Cooldown = c.Face.Cooldown;
            c.Flash = c.Face.Flash;
            c.Name = c.Face.Name;
            c.Icon = Ui.Icon(c.Root, UiIcon.Lock, new Color(1f, 1f, 1f, 0.75f), 62f);
            Ui.Place(c.Icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 24f), new Vector2(62f, 62f));
            c.Lock = Ui.Fit(Ui.Label(c.Root, "", 24, UiTheme.OnWood, TextAnchor.MiddleCenter, true), 11);
            Ui.Place(c.Lock.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 42f), new Vector2(CardW - 40f, 34f));
            c.Move = new CardMotion(c.Root, (1.5f - i) * 2.2f, tone);
            foreach (Graphic g in c.Root.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            return c;
        }

        // ------------------------------------------------------------------ trận ghi vào mỗi khung hình

        /// <summary>Ấn + màu của thẻ (chiêu hệ theo màu hệ).</summary>
        public void SetChipRune(int slot, Shape s, Color tone)
        {
            Chip c = _chips[slot];
            c.Tone = c.Move.Tone = tone;
            c.Face.SetTone(tone);
            c.Face.SetShape(s);
        }

        /// <summary>Thẻ `slot`: tên đòn, chưa mở (+ mở khi nào), phần hồi còn lại, ra được ngay.</summary>
        public void SetChip(int slot, string name, bool locked, string unlock, float cooldown01, bool ready)
        {
            Chip c = _chips[slot];
            if (!locked && ready && !c.Ready) c.Pop = 1f;
            c.Locked = locked;
            c.Ready = ready;
            c.Name.text = locked ? "" : name;
            c.Lock.text = locked ? unlock : "";
            c.Icon.enabled = locked;
            c.Face.Glyph.gameObject.SetActive(!locked);
            c.Cooldown.fillAmount = locked ? 1f : Mathf.Clamp01(cooldown01);
        }

        /// <summary>Vừa vẽ ra đòn này: thẻ chớp trắng, nảy lên.</summary>
        public void HitChip(int slot)
        {
            if (slot < 0 || slot >= Chips) return;
            _chips[slot].Hit = 1f;
            _chips[slot].Pop = 1f;
        }

        /// <summary>Nét vừa vẽ đúng chiêu này: lá bùa phóng to để biết vừa ra chiêu nào.</summary>
        public void MatchChip(int slot)
        {
            if (slot >= 0 && slot < Chips) _chips[slot].Move.Cheer();
        }

        /// <summary>Chọn / vẽ trúng chiêu còn đang hồi: lá bùa lắc.</summary>
        public void ShakeChip(int slot)
        {
            if (slot >= 0 && slot < Chips) _chips[slot].Move.Shake();
        }

        /// <summary>Lá bùa đang được chọn (-1 = không có).</summary>
        public void PickChip(int slot)
        {
            for (int i = 0; i < Chips; i++) _chips[i].Move.Picked = i == slot;
        }

        /// <summary>Kéo lá bùa theo ngón tay, `by` tính bằng điểm ảnh.</summary>
        public void DragChip(int slot, Vector2 by)
        {
            if (slot >= 0 && slot < Chips) _chips[slot].Move.Drag(by * CanvasScale);
        }

        public void DropChip()
        {
            foreach (Chip c in _chips) c.Move.Drop();
        }

        /// <summary>Lá bùa dưới ngón tay (-1 = không có).</summary>
        public int ChipAt(Vector2 screen)
        {
            for (int i = 0; i < Chips; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(_chips[i].Move.Slot, screen, null)) return i;
            return -1;
        }

        public bool ChipLocked(int slot) => _chips[slot].Locked;

        /// <summary>Khi nào mở ("Mở lúc Trưởng thành").</summary>
        public string ChipUnlock(int slot) => _chips[slot].Lock.text;

        /// <summary>Giữa lá bùa (điểm ảnh): nét sáng bay ra từ đây.</summary>
        public Vector2 ChipCenter(int slot) => RectTransformUtility.WorldToScreenPoint(null, _chips[slot].Move.Slot.position);

        /// <summary>Lượt vuốt né: còn mấy lượt, lượt kế hồi tới đâu.</summary>
        public void SetRolls(int left, int max, float recharge01)
        {
            for (int i = 0; i < _pips.Length; i++)
            {
                bool on = i < max;
                if (_pips[i].gameObject.activeSelf != on)
                {
                    _pips[i].gameObject.SetActive(on);
                    _pipFill[i].gameObject.SetActive(on);
                }
                _pipFill[i].fillAmount = i < left ? 1f : i == left ? recharge01 : 0f;
                _pipFill[i].color = i < left ? DodgeBlue : new Color(DodgeBlue.r, DodgeBlue.g, DodgeBlue.b, 0.45f);
            }
            string want = left > 0 ? "Vuốt để né" : "Đang lấy hơi";
            if (want == _dodgeLabel) return;
            _dodgeLabel = want;
            _dodgeText.text = want;
        }

        /// <summary>Liên chiêu: đang nối mấy hình, còn bao nhiêu phần thời gian, hình cuối ở thẻ nào (thẻ khác mới nối được).</summary>
        public void SetChain(int count, float left01, int lastSlot)
        {
            if (count > _chain && count >= 2) _chainPunch = 1f;
            _chain = count;
            _chainLeft = left01;
            _chainLast = lastSlot;
            if (count < 2) return;
            _chainNo.text = "x" + count;
        }

        /// <summary>Đúng lúc vuốt là né chuẩn: chữ "VUỐT!" bật lên ở `screen` (điểm ảnh).</summary>
        public void SwipeNow(bool on, Vector2 screen)
        {
            if (on && !_swipeOn) _swipeA = 1.6f;
            _swipeOn = on;
            if (on) _swipe.anchoredPosition = screen * CanvasScale;
        }

        /// <summary>Vạch tốc độ chụm vào giữa màn, mờ dần (k 0..1).</summary>
        public void Rush(Color tone, float k)
        {
            if (k < _rush) return;
            _rush = k;
            _rushTone = tone;
        }

        /// <summary>Dải Tuyệt chiêu quét ngang màn: ai tung + tên chiêu. foe = đối thủ (viền đỏ, trượt từ phía kia vào).</summary>
        public void CutIn(string who, string name, Color tone, bool foe)
        {
            _cutT = 0f;
            _cutFoe = foe;
            _cutTone = tone;
            _cutWho.text = who;
            _cutName.text = name;
            _cutName.color = Color.Lerp(tone, Color.white, 0.45f);
            foreach (Image e in _cutEdge) e.color = tone;
            _cut.localRotation = Quaternion.Euler(0f, 0f, foe ? -5f : 5f);
            _cut.gameObject.SetActive(true);
            TickCut(0f);
        }

        private bool _cutFoe;
        private Color _cutTone = Color.white;
        private const float CutSeconds = 0.95f;

        // ------------------------------------------------------------------ mỗi khung hình

        private void TickMoves(float dt)
        {
            float now = Time.unscaledTime, glow = 0.65f + 0.35f * Mathf.Sin(now * 9f);
            bool chaining = _chain >= 1 && _chainLeft > 0f;
            for (int i = 0; i < _chips.Length; i++)
            {
                Chip c = _chips[i];
                c.Pop = Mathf.MoveTowards(c.Pop, 0f, dt * 3.6f);
                c.Hit = Mathf.MoveTowards(c.Hit, 0f, dt * 3.2f);
                bool ult = i == 3 && _rageFull && !c.Locked, link = chaining && c.Ready && !c.Locked && i != _chainLast, live = c.Ready && !c.Locked;
                float hot = ult ? 1f : link ? 0.75f : live ? 0.35f : 0f;
                float cheer = c.Move.Cheer01;
                bool picked = c.Move.Picked;
                c.Move.Tick(dt, 1f + (cheer > 0f ? 0f : 0.14f * c.Pop * c.Pop) + (ult ? 0.045f * glow : 0f));
                if (picked) hot = 1f;
                Color rim = ult || link || picked ? SwipeGold : c.Tone;
                c.Rim.color = hot > 0f ? new Color(rim.r, rim.g, rim.b, ult || link || picked ? 0.35f + 0.65f * glow : 0f) : Color.clear;
                c.Glow.color = new Color(rim.r, rim.g, rim.b, Mathf.Clamp01(cheer + (ult || picked ? 0.6f * glow : link ? 0.34f * glow : 0.55f * c.Pop)));
                c.Face.Show(cheer > 0f);
                live |= cheer > 0f;
                c.Face.Light(live ? 1f : 0.5f, c.Locked ? 0f : live ? 0.8f : 0.1f);
                c.Name.color = new Color(1f, 1f, 1f, live ? 1f : 0.75f);
                c.Flash.color = new Color(1f, 1f, 1f, 0.75f * Mathf.Max(c.Hit * c.Hit * (cheer > 0f ? 0.4f : 1f), Mathf.Clamp01((cheer - 0.72f) / 0.28f)));
            }

            bool cheering = false;
            foreach (Chip c in _chips) cheering |= c.Move.Cheer01 > 0f;
            if (_hintT > 0f && _hintBox.gameObject.activeSelf == cheering) _hintBox.gameObject.SetActive(!cheering);   // lá bùa đang phóng to: dòng nhắc nhường chỗ

            _dodgePunch = Mathf.MoveTowards(_dodgePunch, _swipeOn ? 1f : 0f, dt * 7f);
            _dodge.localScale = Vector3.one * (1f + 0.12f * _dodgePunch);
            _dodgeBack.color = Color.Lerp(CardDark, new Color(0.72f, 0.5f, 0.08f, 0.95f), _dodgePunch * glow);

            _chainPunch = Mathf.MoveTowards(_chainPunch, 0f, dt * 4.5f);
            _chainA = Mathf.MoveTowards(_chainA, _chain >= 2 && _chainLeft > 0f ? 1f : 0f, dt * (_chain >= 2 ? 12f : 5f));
            if (_chainRoot.gameObject.activeSelf != _chainA > 0f) _chainRoot.gameObject.SetActive(_chainA > 0f);
            if (_chainA > 0f)
            {
                Color t = ChainTone[Mathf.Clamp(_chain, 0, ChainTone.Length - 1)];
                _chainNo.color = new Color(t.r, t.g, t.b, _chainA);
                _chainWord.color = new Color(1f, 1f, 1f, 0.95f * _chainA);
                _chainFill.color = new Color(t.r, t.g, t.b, _chainA);
                _chainFill.fillAmount = _chainLeft;
                _chainNo.transform.localScale = Vector3.one * (1f + 0.75f * _chainPunch * _chainPunch);
                _chainRoot.localRotation = Quaternion.Euler(0f, 0f, 7f + 5f * _chainPunch * Mathf.Sin(now * 60f));
            }

            _swipeA = Mathf.MoveTowards(_swipeA, _swipeOn ? 1f : 0f, dt * 7f);
            bool showSwipe = _swipeA > 0.01f && _result == null;
            if (_swipe.gameObject.activeSelf != showSwipe) _swipe.gameObject.SetActive(showSwipe);
            if (showSwipe)
            {
                _swipe.localScale = Vector3.one * (0.9f + 0.35f * Mathf.Max(0f, _swipeA - 1f) + 0.06f * glow);
                _swipeText.color = new Color(SwipeGold.r, SwipeGold.g, SwipeGold.b, Mathf.Clamp01(_swipeA));
            }
            TickCut(dt);
            TickRays(dt);
        }

        private void TickCut(float dt)
        {
            if (_cutT < 0f) return;
            _cutT += dt;
            float k = _cutT / CutSeconds, side = _cutFoe ? 1f : -1f;
            if (k >= 1f)
            {
                _cutT = -1f;
                _cut.gameObject.SetActive(false);
                return;
            }
            float open = Mathf.Clamp01(k / 0.12f), close = Mathf.Clamp01((k - 0.84f) / 0.16f), h = open * open * (3f - 2f * open) * (1f - close);
            _cut.localScale = new Vector3(1f, Mathf.Max(0.001f, h), 1f);
            // chữ lao vào, trôi chậm qua giữa, rồi vọt đi
            float x = k < 0.2f ? Mathf.Lerp(900f, 40f, 1f - Mathf.Pow(1f - k / 0.2f, 3f)) : k < 0.8f ? Mathf.Lerp(40f, -40f, (k - 0.2f) / 0.6f) : Mathf.Lerp(-40f, -1100f, Mathf.Pow((k - 0.8f) / 0.2f, 2f));
            _cutName.rectTransform.anchoredPosition = new Vector2(x * side, -20f);
            _cutWho.rectTransform.anchoredPosition = new Vector2(x * side * 0.6f, -40f);
            for (int i = 0; i < _cutStreak.Length; i++)
            {
                float speed = 2600f + 420f * (i * 7 % 5), len = 220f + 60f * (i * 3 % 4), span = 1700f;
                float at = Mathf.Repeat(i * 377f + _cutT * speed, span) - span * 0.5f;
                RectTransform rt = _cutStreak[i].rectTransform;
                rt.anchoredPosition = new Vector2(at * -side, -84f + 168f * ((i * 5 % 9) / 8f));
                rt.sizeDelta = new Vector2(len, i % 3 == 0 ? 7f : 4f);
                _cutStreak[i].color = new Color(_cutTone.r, _cutTone.g, _cutTone.b, 0.5f);
            }
        }

        private void TickRays(float dt)
        {
            if (_rush <= 0f)
            {
                if (_rays[0].gameObject.activeSelf)
                    foreach (Image r in _rays) r.gameObject.SetActive(false);
                return;
            }
            Rect all = ((RectTransform)_canvas.transform).rect;
            float far = Mathf.Sqrt(all.width * all.width + all.height * all.height) * 0.5f;
            bool fresh = !_rays[0].gameObject.activeSelf;
            for (int i = 0; i < Lines; i++)
            {
                if (fresh) _rays[i].gameObject.SetActive(true);
                if (fresh || Random.value < dt * 18f) _rayA[i] = (i + Random.value) * 360f / Lines;   // nhảy chỗ liên tục như phim hoạt hình
                float a = _rayA[i] * Mathf.Deg2Rad, near = far * (0.5f + 0.2f * ((i * 7) % 5) / 4f) * (1.25f - 0.25f * _rush), len = far - near + 160f;
                RectTransform rt = _rays[i].rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (near + len * 0.5f);
                rt.sizeDelta = new Vector2(len, i % 3 == 0 ? 13f : 7f);
                rt.localRotation = Quaternion.Euler(0f, 0f, _rayA[i]);
                _rays[i].color = new Color(_rushTone.r, _rushTone.g, _rushTone.b, 0.5f * _rush);
            }
            _rush = Mathf.MoveTowards(_rush, 0f, dt * 2.2f);
        }

        /// <summary>Hết trận: cất hết chữ thao tác.</summary>
        private void EndMoves()
        {
            _chain = 0;
            _swipeOn = false;
            _rush = 0f;
            _rageFull = false;
        }
    }
}
