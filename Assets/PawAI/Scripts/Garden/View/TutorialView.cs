using System;
using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Lớp hướng dẫn người mới (Phase 18), nằm trên HUD vườn, dưới các thẻ: màn tối có 1 vùng sáng tròn soi đúng chỗ cần chạm,
    /// vòng sáng lan ra, bàn tay dấu chân diễn cử chỉ (chạm / xoa qua lại / kéo từ chỗ này thả sang chỗ kia), thẻ lời dẫn
    /// "Bước n/N" + nút Tiếp + Bỏ qua. Bước làm thử: màn gần như không tối và không chặn chạm — bạn làm thật trong vườn;
    /// làm rồi thì cất bàn tay, thẻ thu nhỏ, camera theo bé tới khi bé xong hẳn, nghỉ một nhịp rồi mới qua bước (27/12). Camera lia tới chỗ đang nói. Đang mở thẻ khác / ở màn đấu thì ẩn. Luật ở TutorialService (C# thuần).
    /// </summary>
    public sealed class TutorialView : MonoBehaviour
    {
        private const float HoleSize = 400f;
        private static readonly Color DimColor = new Color(0.105f, 0.061f, 0.035f, 1f);

        private TutorialService _tut;
        private GardenScene _garden;
        private GardenHud _hud;
        private PetService _pets;
        private Func<bool> _canShow;
        private Canvas _canvas;
        private RectTransform _full, _safe;
        private CanvasGroup _group;
        private Image _hole;
        private readonly Image[] _dims = new Image[4];
        private RectTransform _ring, _hand, _card, _pawBadge, _doneBadge;
        private Image _ringImg, _handIcon;
        private Text _title, _body, _stepText, _waitText;
        private Button _next, _skip;
        private UiPop _cardPop;
        private TutorialStep _shown = (TutorialStep)(-1);
        private TutorialCard _data;
        private Vector3? _ground;
        private Vector2 _spot;
        private bool _hasSpot, _askedName, _cardTop, _wasActive, _small;
        private TutorialPhase _shownPhase;
        private TutorialTarget _shownTarget;
        private float _t, _alpha, _dimA;

        public static TutorialView Create(TutorialService tut, GardenScene garden, GardenHud hud, PetService pets, Func<bool> canShow)
        {
            RectTransform safe = Ui.Canvas("PawAI_Tutorial", 48, out Canvas canvas);   // trên HUD (45), dưới các thẻ (50)
            var v = canvas.gameObject.AddComponent<TutorialView>();
            v.Build(tut, garden, hud, pets, canShow, canvas, safe);
            return v;
        }

        private void Build(TutorialService tut, GardenScene garden, GardenHud hud, PetService pets, Func<bool> canShow, Canvas canvas, RectTransform safe)
        {
            _tut = tut;
            _garden = garden;
            _hud = hud;
            _pets = pets;
            _canShow = canShow;
            _canvas = canvas;
            _safe = safe;
            _full = (RectTransform)canvas.transform;
            _group = canvas.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;

            // màn tối có lỗ sáng: lỗ tròn mờ dần ra mép (UiSprites.Hole) + 4 tấm che phần còn lại. Không chặn chạm.
            _hole = Ui.Img(_full, UiSprites.Hole(), DimColor, "Hole");
            Corner(_hole.rectTransform);
            _hole.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < 4; i++)
            {
                _dims[i] = Ui.Img(_full, null, DimColor, "Dim" + i);
                Corner(_dims[i].rectTransform);
            }
            _hole.transform.SetAsFirstSibling();

            // vòng sáng lan ra ở chỗ cần chạm
            _ringImg = Ui.Img(_full, UiSprites.Ring(8), UiTheme.Gold, "Ring");
            _ring = _ringImg.rectTransform;
            Corner(_ring);
            _ring.pivot = new Vector2(0.5f, 0.5f);
            _ring.sizeDelta = new Vector2(150f, 150f);

            // bàn tay: đĩa trắng có dấu chân + bóng
            _hand = Ui.Node(_full, "Hand");
            Corner(_hand);
            _hand.pivot = new Vector2(0.5f, 0.5f);
            _hand.sizeDelta = new Vector2(116f, 116f);
            Image hs = Ui.Img(_hand, UiSprites.SoftGlow(), new Color(0.126f, 0.073f, 0.042f, 0.45f), "Shadow");
            Ui.Stretch(hs.rectTransform, -26f, -40f, -26f, -12f);
            Image disc = Ui.Img(_hand, UiSprites.Dot(), Color.white, "Disc");
            Ui.Stretch(disc.rectTransform);
            Image edge = Ui.Img(_hand, UiSprites.Ring(10), UiTheme.Accent, "Edge");
            Ui.Stretch(edge.rectTransform);
            _handIcon = Ui.Icon(_hand, UiIcon.Paw, UiTheme.InkDark, 62f);
            Ui.Place(_handIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(62f, 62f));

            // thẻ lời dẫn
            _card = Ui.Card(_safe, new Vector2(1000f, 400f), UiTheme.Paper, 46f, true, "TutorialCard");
            _cardPop = _card.GetComponent<UiPop>();
            Ui.Place(_card, new Vector2(0.5f, 0f), new Vector2(0f, 240f), new Vector2(1000f, 400f));
            RectTransform badge = Ui.Node(_card, "Badge");
            Ui.Place(badge, new Vector2(0f, 1f), new Vector2(92f, -84f), new Vector2(112f, 112f));
            _pawBadge = Badge(badge, UiIcon.Paw);
            _doneBadge = Badge(badge, UiIcon.Check);   // bé làm xong: dấu tích
            _doneBadge.gameObject.SetActive(false);
            var bob = badge.gameObject.AddComponent<UiBob>();
            bob.Move = new Vector2(0f, 5f);
            bob.Speed = 2.6f;
            Image pill = Ui.Pill(_card, new Vector2(196f, 54f), UiTheme.PaperDeep, "Step");
            Ui.Place(pill.rectTransform, new Vector2(1f, 1f), new Vector2(-130f, -60f), new Vector2(196f, 54f));
            _stepText = Ui.Label(pill.rectTransform, "", 26, UiTheme.InkSoft, TextAnchor.MiddleCenter, true);
            Ui.Stretch(_stepText.rectTransform);
            _title = Ui.Fit(Ui.Label(_card, "", 46, UiTheme.Ink, TextAnchor.MiddleLeft, true), 28);
            Ui.Place(_title.rectTransform, new Vector2(0f, 1f), new Vector2(170f + 300f, -62f), new Vector2(600f, 64f));
            _body = Ui.Label(_card, "", 32, UiTheme.InkSoft, TextAnchor.UpperLeft);
            _body.lineSpacing = 1f;
            _body.resizeTextForBestFit = true;
            _body.resizeTextMinSize = 22;
            _body.resizeTextMaxSize = 32;
            _body.verticalOverflow = VerticalWrapMode.Truncate;
            Ui.Stretch(_body.rectTransform, 46f, 118f, 46f, 140f);
            _skip = Ui.Button(_card, "Bỏ qua", UiStyle.Light, new Vector2(210f, 84f), null, 28);
            Ui.Place((RectTransform)_skip.transform, new Vector2(0f, 0f), new Vector2(150f, 68f), new Vector2(210f, 84f));
            _skip.onClick.AddListener(AskSkip);
            _next = Ui.Button(_card, "Tiếp", UiStyle.Coral, new Vector2(320f, 96f), UiIcon.Next, 36);
            Ui.Place((RectTransform)_next.transform, new Vector2(1f, 0f), new Vector2(-200f, 72f), new Vector2(320f, 96f));
            _next.onClick.AddListener(() => _tut.Next());
            _waitText = Ui.Fit(Ui.Label(_card, "Làm thử nhé, mình chờ bạn!", 30, UiTheme.InkAccent, TextAnchor.MiddleRight, true), 20);
            Ui.Place(_waitText.rectTransform, new Vector2(1f, 0f), new Vector2(-250f, 72f), new Vector2(420f, 60f));

            _safe.SetAsLastSibling();   // thẻ lời dẫn nằm trên màn tối, vòng sáng, bàn tay
            _tut.Changed += OnChanged;
        }

        private static RectTransform Badge(RectTransform parent, UiIcon icon)
        {
            RectTransform holder = Ui.Node(parent, "Badge" + icon);
            Ui.Stretch(holder);
            Ui.Disc(holder, icon, icon == UiIcon.Check ? 84f : 108f, new Vector2(0.5f, 0.5f), Vector2.zero, true);
            return holder;
        }

        private static void Corner(RectTransform rt)
        {
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
        }

        private void OnDestroy()
        {
            if (_tut != null) _tut.Changed -= OnChanged;
        }

        private void OnChanged()
        {
            if (!_tut.Active || _tut.Step != TutorialStep.Hatch) _garden?.EndOpeningHatch();   // bỏ qua / bấm Tiếp: bé ra luôn
            if (!_tut.Active)
            {
                _garden?.FocusOn(null);
                return;
            }
            if (_tut.Step != _shown) Show();
            else Refresh();
        }

        /// <summary>Bước mới: chữ, chỗ chỉ, camera lia tới, thẻ nảy lại.</summary>
        private void Show()
        {
            _shown = _tut.Step;
            _data = _tut.Card;
            if (_data.Step == TutorialStep.Hatch && _garden != null && !_garden.InOpeningHatch)   // cảnh mở đầu: bé còn trong trứng
                _garden.BeginOpeningHatch(() => _tut.TapEgg(), () => _tut.Signal(TutorialSignal.Hatched));
            _t = 0f;
            _askedName = false;
            _hasSpot = false;
            _ground = _data.Target == TutorialTarget.Ground && _garden != null ? _garden.AnchorOf(TutorialTarget.Ground) : null;
            _title.text = _data.Title;
            _stepText.text = "Bước " + _tut.Index + "/" + _tut.Count;
            Ui.SetLabel(_next, _data.Button);
            Ui.Restyle(_next, _data.Step == TutorialStep.Finish ? UiStyle.Mint : UiStyle.Coral);
            Refresh();
            if (_cardPop != null)
            {
                _cardPop.enabled = false;
                _cardPop.enabled = true;   // thẻ nảy lại mỗi bước
            }
            FocusCamera();
        }

        /// <summary>Đổi nhịp trong 1 bước (bạn làm rồi / bé xong / bé ngủ mất) hoặc vừa có nút Tiếp: đổi lời, chỗ chỉ tay, cỡ thẻ.</summary>
        private void Refresh()
        {
            _data = _tut.Card;
            _body.text = _data.Body;
            bool ask = _tut.Phase == TutorialPhase.Ask, can = _tut.CanContinue;
            _small = !ask && !can;   // đang chờ bé: thẻ thu nhỏ cho bạn ngắm bé
            _next.gameObject.SetActive(can);
            _waitText.gameObject.SetActive(ask && !can);
            _skip.gameObject.SetActive(!_small && _data.Step != TutorialStep.Finish);
            _pawBadge.gameObject.SetActive(_tut.Phase != TutorialPhase.Rest);
            _doneBadge.gameObject.SetActive(_tut.Phase == TutorialPhase.Rest);
            Ui.Stretch(_body.rectTransform, 46f, _small ? 30f : 118f, 46f, 140f);
            PlaceCard();
            if (_tut.Phase == _shownPhase && _data.Target == _shownTarget) return;
            _shownPhase = _tut.Phase;
            _shownTarget = _data.Target;
            _hasSpot = false;
            if (ask || _data.Step != TutorialStep.Plant) FocusCamera();   // gieo hạt xong: cứ nhìn luống rau, bé chạy tới đó
        }

        /// <summary>Thẻ ở nửa màn không có chỗ đang chỉ; thẻ nhỏ giữ đúng mép ngoài của thẻ to.</summary>
        private void PlaceCard()
        {
            float h = _small ? 262f : 400f;
            Ui.Place(_card, new Vector2(0.5f, _cardTop ? 1f : 0f), new Vector2(0f, _cardTop ? -300f - h * 0.5f : 40f + h * 0.5f), new Vector2(1000f, h));
        }

        private void FocusCamera()
        {
            if (_garden == null) return;
            Vector3? a = World(_data.Target), b = _data.DragTo != TutorialTarget.None ? World(_data.DragTo) : null;
            if (a.HasValue && b.HasValue) _garden.FocusOn((a.Value + b.Value) * 0.5f);   // kéo: thấy cả chỗ cầm lẫn chỗ thả
            else if (a.HasValue && _data.Target != TutorialTarget.Pet && _data.Target != TutorialTarget.Ground) _garden.FocusOn(a);
            else _garden.FocusOn(null);
        }

        private Vector3? World(TutorialTarget t)
        {
            if (_garden == null) return null;
            if (t == TutorialTarget.Ground) return _ground;
            return _garden.AnchorOf(t);
        }

        private void AskSkip()
        {
            GardenUi.ShowChoice("Bỏ qua hướng dẫn?", "Bạn xem lại được bất cứ lúc nào ở nút chân mèo ▸ Cài đặt ▸ Xem lại hướng dẫn. Đi hết hướng dẫn có quà chào mừng đó!",
                                new[] { "Học tiếp", "Bỏ qua" }, i =>
                                {
                                    if (i == 1) _tut.Skip();   // thẻ lựa chọn tự đóng trước khi gọi
                                });
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool active = _tut != null && _tut.Active;
            if (active && !_wasActive) Show();
            _wasActive = active;
            bool show = active && (_canShow == null || _canShow()) && !GardenUi.IsOpen;
            if (show && _data != null && _data.Step == TutorialStep.Name && _tut.Phase == TutorialPhase.Ask && !_askedName)
            {
                _askedName = true;   // bước đặt tên: mở thẻ nhập tên (lớp này ẩn trong lúc thẻ mở)
                GardenUi.AskName("Đặt tên cho bé nhé", name =>
                {
                    _pets?.Rename(name);
                    _tut.Signal(TutorialSignal.Named);
                });
                show = false;
            }
            _alpha = Mathf.MoveTowards(_alpha, show ? 1f : 0f, dt * (show ? 4f : 8f));
            _group.alpha = _alpha;
            _group.blocksRaycasts = show;
            _group.interactable = show;
            if (_alpha <= 0f || _data == null) return;
            _t += dt;
            if (show) _tut.Update(dt);   // thẻ đang ẩn (mở thẻ khác) thì chữ chưa ai đọc: chưa tính giờ
            if (!_tut.Active) return;

            Vector2 size = _full.rect.size;
            bool found = Target(_data.Target, out Vector2 target);
            if (found)
            {
                target.x = Mathf.Clamp(target.x, 70f, size.x - 70f);
                target.y = Mathf.Clamp(target.y, 70f, size.y - 70f);
                _spot = _hasSpot ? Vector2.Lerp(_spot, target, 1f - Mathf.Exp(-10f * dt)) : target;
                _hasSpot = true;
            }
            // màn tối: bước giới thiệu tối rõ, bước làm thử chỉ hơi tối (vẫn thấy vườn, chạm xuyên qua được)
            _dimA = Mathf.MoveTowards(_dimA, _data.Dim ? 0.58f : _tut.Phase == TutorialPhase.Ask ? 0.2f : 0f, dt * (_tut.Phase == TutorialPhase.Ask ? 2f : 0.6f));
            LayoutDim(found ? _spot : new Vector2(-9999f, -9999f), size, found ? HoleSize : 0f);
            // thẻ: ở nửa màn không có chỗ đang chỉ; đang chờ bé làm thì để yên chỗ cũ
            bool top = found && _spot.y < size.y * 0.5f;
            if (top != _cardTop && _tut.Phase == TutorialPhase.Ask)
            {
                _cardTop = top;
                PlaceCard();
            }
            Animate(found, size);
        }

        /// <summary>Tọa độ (đơn vị canvas, gốc dưới trái) của chỗ cần chỉ: điểm trong vườn hoặc nút trên HUD.</summary>
        private bool Target(TutorialTarget t, out Vector2 pos)
        {
            pos = Vector2.zero;
            RectTransform hud = t == TutorialTarget.HudPet ? _hud?.PetChip : t == TutorialTarget.HudCoins ? _hud?.CoinChip
                              : t == TutorialTarget.HudMail ? _hud?.MailButton : null;
            float k = _canvas.scaleFactor > 0f ? 1f / _canvas.scaleFactor : 1f;
            if (hud != null)
            {
                pos = RectTransformUtility.WorldToScreenPoint(null, hud.position) * k;   // canvas phủ màn hình: vị trí = điểm ảnh màn hình
                return true;
            }
            Vector3? w = World(t);
            if (!w.HasValue || _garden == null || _garden.Camera == null) return false;
            Vector3 s = _garden.Camera.WorldToScreenPoint(w.Value);
            if (s.z <= 0f) return false;   // sau lưng camera
            pos = new Vector2(s.x, s.y) * k;
            return true;
        }

        private void LayoutDim(Vector2 c, Vector2 size, float hole)
        {
            Color col = new Color(DimColor.r, DimColor.g, DimColor.b, _dimA);
            float h = hole * 0.5f;
            float x0 = Mathf.Clamp(c.x - h, 0f, size.x), x1 = Mathf.Clamp(c.x + h, 0f, size.x);
            float y0 = Mathf.Clamp(c.y - h, 0f, size.y), y1 = Mathf.Clamp(c.y + h, 0f, size.y);
            if (hole <= 0f)
            {
                x0 = x1 = 0f;
                y0 = y1 = 0f;
            }
            Set(_dims[0], new Vector2(0f, 0f), new Vector2(x0, size.y), col);                 // trái
            Set(_dims[1], new Vector2(x1, 0f), new Vector2(size.x - x1, size.y), col);        // phải
            Set(_dims[2], new Vector2(x0, 0f), new Vector2(x1 - x0, y0), col);                // dưới
            Set(_dims[3], new Vector2(x0, y1), new Vector2(x1 - x0, size.y - y1), col);       // trên
            _hole.enabled = hole > 0f;
            _hole.color = col;
            _hole.rectTransform.anchoredPosition = c;
            _hole.rectTransform.sizeDelta = new Vector2(hole, hole);
        }

        private static void Set(Image img, Vector2 pos, Vector2 size, Color c)
        {
            img.rectTransform.anchoredPosition = pos;
            img.rectTransform.sizeDelta = new Vector2(Mathf.Max(0f, size.x), Mathf.Max(0f, size.y));
            img.color = c;
        }

        /// <summary>Vòng sáng lan ra + bàn tay diễn cử chỉ của bước.</summary>
        private void Animate(bool found, Vector2 size)
        {
            float pulse = (_t * 0.9f) % 1f;
            _ring.gameObject.SetActive(found);
            if (found)
            {
                _ring.anchoredPosition = _spot;
                _ring.localScale = Vector3.one * (0.7f + pulse * 1.1f);
                _ringImg.color = new Color(UiTheme.Gold.r, UiTheme.Gold.g, UiTheme.Gold.b, 1f - pulse);
            }
            TutorialGesture g = _data.Gesture;
            bool hand = found && g != TutorialGesture.None && (_tut.Phase != TutorialPhase.Ask || !_tut.PetBusy);   // bé đang chạy đi làm rồi: thôi chỉ
            _hand.gameObject.SetActive(hand);
            if (!hand) return;
            Vector2 tip = new Vector2(46f, -54f);   // đĩa bàn tay lệch xuống phải, "đầu ngón" ở đúng chỗ chỉ
            float press = 1f;
            Vector2 at = _spot;
            if (g == TutorialGesture.Tap)
            {
                float c = (_t % 1.3f) / 1.3f;
                press = c > 0.35f && c < 0.55f ? 0.82f : 1f;   // ấn xuống rồi nhả
            }
            else if (g == TutorialGesture.DoubleTap)
            {
                float c = (_t % 1.6f) / 1.6f;
                press = (c > 0.3f && c < 0.4f) || (c > 0.5f && c < 0.6f) ? 0.82f : 1f;   // ấn 2 cái liền
            }
            else if (g == TutorialGesture.Rub) at += new Vector2(Mathf.Sin(_t * 7f) * 70f, Mathf.Sin(_t * 14f) * 8f);
            else if (g == TutorialGesture.Drag && Target(_data.DragTo, out Vector2 to))
            {
                to.x = Mathf.Clamp(to.x, 70f, size.x - 70f);
                to.y = Mathf.Clamp(to.y, 70f, size.y - 70f);
                float c = (_t % 2.2f) / 2.2f;
                float m = Mathf.Clamp01((c - 0.18f) / 0.55f);
                m = m * m * (3f - 2f * m);   // đi chậm đầu, nhanh giữa, chậm cuối
                at = Vector2.Lerp(_spot, to, m);
                press = c > 0.1f && c < 0.78f ? 0.84f : 1f;   // giữ ngón suốt lúc kéo
                var cg = _hand.GetComponent<CanvasGroup>();
                if (cg == null) cg = _hand.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = c < 0.9f ? 1f : Mathf.Clamp01((1f - c) * 10f);
            }
            _hand.anchoredPosition = at + tip;
            _hand.localScale = Vector3.one * press;
        }
    }
}
