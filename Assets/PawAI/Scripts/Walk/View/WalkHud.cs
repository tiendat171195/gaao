using System;
using PawAI.Battle.View;
using PawAI.Core.Unity;
using PawAI.Garden;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Walk.View
{
    /// <summary>
    /// Giao diện đi dạo: thật ít để nhìn cảnh. Viên tên tuyến trên cùng, nút Về nhà góc phải, dòng gợi ý mờ dần ở dưới,
    /// 2 nút chọn lối khi sắp tới ngã rẽ (chữ theo biển chỉ đường), màn mờ chuyển cảnh lúc ra / về. Không thẻ chặn màn hình.
    /// 23/12: ô nút giữa màn hiện "Ngồi nghỉ" hoặc "Theo bé" (không bao giờ cả hai), tới chốn nhỏ thì tên chốn hiện lên vài giây rồi tan, còn 1 nút Đi tiếp.
    /// 25/12: thêm nút Góc máy (bảng 6 góc sẵn) trên nút Chụp ảnh và nút Giục bé bên trái; mỗi nút tròn có 1 chữ nhỏ bên dưới.
    /// 2/1 (G110, Dat: "điều chỉnh các nút xuống góc dưới nhiều hơn để ngắm cảnh"): mọi nút nằm thành 1 hàng sát đáy, 3 nút góc trái + 2 nút góc phải, nhỏ lại;
    /// nút theo ngữ cảnh và câu gợi ý xếp ngay trên hàng đó; không chạm <see cref="IdleAfter"/> giây thì hàng nút mờ đi, chạm là sáng lại. Tên cảnh chỉ hiện lúc mới tới.
    /// Chỉ hiển thị, không có luật.
    /// </summary>
    public sealed class WalkHud : MonoBehaviour
    {
        private Canvas _canvas;
        private RectTransform _safe, _forkRoot, _chrome, _snap, _place, _placeLine;
        private Text _title, _hint, _fadeText, _placeName, _placeNote;
        private CanvasGroup _hintGroup, _forkGroup, _chromeGroup, _restGroup, _replyGroup, _snapGroup, _joinGroup, _onwardGroup, _placeGroup, _titleGroup;
        private Image _fade, _flash;
        private RawImage _snapPhoto;
        private Button _home, _photo, _rest, _reply, _join, _onward, _view, _urge, _throw;
        private Action _onJoin, _onOnward;
        private string _titleNext, _joinLabel;
        private readonly Button[] _fork = new Button[2];
        private readonly GameObject[] _forkFresh = new GameObject[2];
        private readonly Action<int>[] _forkPick = new Action<int>[2];
        private float _hintT, _hintA, _forkA, _fadeA, _fadeTarget, _fadeSpeed = 2f;
        private float _chromeA = 1f, _restA, _replyA, _flashA, _snapT, _joinA, _onwardA, _placeT = -1f, _titleA = 1f;
        private bool _forkOn, _calm, _restOn, _replyOn, _joinOn, _onwardOn;

        /// <summary>Màn mờ đang phủ kín (đang chuyển cảnh).</summary>
        public bool Covered => _fadeA > 0.98f;

        /// <summary>Màn mờ đã tan hết.</summary>
        public bool Clear => _fadeA < 0.02f;

        public static WalkHud Create(Transform parent, string title, Action onHome, Action onPhoto = null, Action onRest = null, Action onReply = null,
                                     Action onUrge = null, Action onThrow = null)
        {
            var go = new GameObject("WalkUI");
            go.transform.SetParent(parent, false);
            var hud = go.AddComponent<WalkHud>();
            hud.Build(title, onHome, onPhoto, onRest, onReply, onUrge, onThrow);
            return hud;
        }

        private void Build(string title, Action onHome, Action onPhoto, Action onRest, Action onReply, Action onUrge, Action onThrow)
        {
            _safe = Ui.Canvas("WalkCanvas", 40, out _canvas, transform);

            // các nút + tên tuyến nằm chung 1 lớp: ngồi nghỉ thì cả lớp mờ đi, chỉ còn cảnh, bé và nhạc
            _chrome = Ui.Node(_safe, "Chrome");
            Ui.Stretch(_chrome);
            _chromeGroup = _chrome.gameObject.AddComponent<CanvasGroup>();

            // trên cùng: tên cảnh, chỉ chữ có viền, hiện vài giây rồi tan
            RectTransform pill = Ui.Node(_safe, "Title");
            Ui.Place(pill, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(760f, 84f));
            _title = Ui.Fit(BattleUi.Outlined(pill, title, 42, UiTheme.OnWood, TextAnchor.MiddleCenter, 2f), 22);
            Ui.Stretch(_title.rectTransform, 20f, 4f, 20f, 4f);
            _titleGroup = pill.gameObject.AddComponent<CanvasGroup>();
            _titleGroup.blocksRaycasts = false;

            // hàng nút sát đáy: góc trái = việc với bé, góc phải = ngắm và chụp. Giữa để trống cho bé
            _home = Dock(UiIcon.Home, 0f, 78f, "Home", "Về nhà", onHome);
            _urge = Dock(UiIcon.Bolt, 0f, 206f, "Urge", "Giục bé", onUrge);
            _throw = Dock(UiIcon.Ball, 0f, 334f, "Throw", "Ném que", onThrow);
            _photo = Dock(UiIcon.Camera, 1f, -78f, "Photo", "Chụp ảnh", onPhoto);
            _view = Dock(UiIcon.Eye, 1f, -206f, "View", "Góc máy", () => OpenViews(!_viewsOn));
            BuildViews();
            BuildWishes();

            // ngồi nghỉ: chỉ hiện khi gần ghế / chỗ ngắm cảnh (không bao giờ cùng lúc với ngã rẽ nên dùng chung khoảng dưới chân bé, không che bé)
            _rest = Ui.Button(_chrome, "Ngồi nghỉ", UiStyle.Mint, new Vector2(380f, 104f), UiIcon.Pause, 32, -1f, "Rest");
            Ui.Place((RectTransform)_rest.transform, new Vector2(0.5f, 0f), new Vector2(0f, Lane), new Vector2(380f, 104f));
            _restGroup = _rest.gameObject.AddComponent<CanvasGroup>();
            _restGroup.alpha = 0f;
            _rest.onClick.AddListener(() => onRest?.Invoke());
            _rest.gameObject.SetActive(false);

            // bé đánh hơi ra lối cỏ rạp: rủ bạn đi theo (cùng ô với Ngồi nghỉ)
            _join = Ui.Button(_chrome, "Theo bé", UiStyle.Mint, new Vector2(480f, 104f), UiIcon.Paw, 32, -1f, "Join");
            Ui.Place((RectTransform)_join.transform, new Vector2(0.5f, 0f), new Vector2(0f, Lane), new Vector2(480f, 104f));
            _joinGroup = _join.gameObject.AddComponent<CanvasGroup>();
            _joinGroup.alpha = 0f;
            _join.onClick.AddListener(() => _onJoin?.Invoke());
            _join.gameObject.SetActive(false);

            // ở chốn nhỏ: 1 nút nhỏ sát mép dưới để đi tiếp, không che cảnh và chỗ chạm
            _onward = Ui.Button(_safe, "Đi tiếp", UiStyle.Light, new Vector2(300f, 96f), UiIcon.Next, 30, -1f, "Onward");
            Ui.Place((RectTransform)_onward.transform, new Vector2(0.5f, 0f), new Vector2(0f, Lane), new Vector2(300f, 96f));
            _onwardGroup = _onward.gameObject.AddComponent<CanvasGroup>();
            _onwardGroup.alpha = 0f;
            _onward.onClick.AddListener(() => _onOnward?.Invoke());
            _onward.gameObject.SetActive(false);

            BuildPlace();

            // trả lời bé (lúc ngồi nghỉ bé hỏi thăm bạn): nằm ngoài lớp nút nên vẫn hiện khi mọi thứ mờ đi
            _reply = Ui.Button(_safe, "Trả lời bé", UiStyle.Coral, new Vector2(400f, 116f), UiIcon.Chat, 32, -1f, "Reply");
            Ui.Place((RectTransform)_reply.transform, new Vector2(0.5f, 0f), new Vector2(0f, Lane), new Vector2(400f, 116f));
            _replyGroup = _reply.gameObject.AddComponent<CanvasGroup>();
            _replyGroup.alpha = 0f;
            _reply.onClick.AddListener(() => onReply?.Invoke());
            _reply.gameObject.SetActive(false);

            // gợi ý: viên thuốc mờ phía dưới, tự tan
            Image hintBox = BattleUi.Pill(_safe, new Vector2(0.5f, 0f), new Vector2(0f, Lane), new Vector2(880f, 92f), "Hint");
            _hintAt = hintBox.rectTransform;
            _hintGroup = hintBox.gameObject.AddComponent<CanvasGroup>();
            _hintGroup.blocksRaycasts = false;
            _hintGroup.alpha = 0f;
            _hint = Ui.Fit(Ui.Label(hintBox.rectTransform, "", 30, UiTheme.OnWood), 20);
            Ui.Stretch(_hint.rectTransform, 30f, 8f, 30f, 8f);

            // ngã rẽ: 2 nút trái / phải
            _forkRoot = Ui.Node(_safe, "Fork");
            Ui.Place(_forkRoot, new Vector2(0.5f, 0f), new Vector2(0f, Lane + 8f), new Vector2(1000f, 120f));
            _forkGroup = _forkRoot.gameObject.AddComponent<CanvasGroup>();
            _forkGroup.alpha = 0f;
            for (int i = 0; i < 2; i++)
            {
                int side = i;
                // chữ tạm phải khác rỗng: Ui.Button không tạo ô chữ cho nút không nhãn (lỗi cũ: 2 nút ngã rẽ chỉ có mũi tên)
                Button b = Ui.Button(_forkRoot, "Lối đi", UiStyle.Sky, new Vector2(440f, 116f), i == 0 ? UiIcon.Back : UiIcon.Next, 32,
                                     -1f, i == 0 ? "Left" : "Right");
                Ui.Place((RectTransform)b.transform, new Vector2(i == 0 ? 0f : 1f, 0.5f), new Vector2(i == 0 ? 236f : -236f, 0f), new Vector2(440f, 116f));
                b.onClick.AddListener(() => _forkPick[side]?.Invoke(side));
                _fork[i] = b;
                var look = b.GetComponent<UiButtonLook>();
                if (i == 1)   // lối phải: mũi tên nằm mép phải
                {
                    RectTransform ir = look.Icon.rectTransform;
                    Vector2 at = ir.anchoredPosition;
                    ir.anchorMin = ir.anchorMax = new Vector2(1f, 0.5f);
                    ir.anchoredPosition = new Vector2(-at.x, at.y);
                }
                // dòng nhỏ dưới tên lối: phía đó còn chốn bé chưa tìm ra
                RectTransform fresh = Ui.Node(look.Face.rectTransform, "Fresh");
                Ui.Place(fresh, new Vector2(0.5f, 0f), new Vector2(i == 0 ? 43f : -43f, 27f), new Vector2(190f, 34f));
                Image spark = Ui.Icon(fresh, UiIcon.Sparkle, UiTheme.Gold, 28f);
                Ui.Place(spark.rectTransform, new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(28f, 28f));
                Text note = Ui.Fit(Ui.Label(fresh, "còn chốn lạ", 26, UiTheme.LeafDeep, TextAnchor.MiddleLeft, true), 18);
                Ui.Stretch(note.rectTransform, 40f, 0f, 0f, 0f);
                _forkFresh[i] = fresh.gameObject;
            }
            _forkRoot.gameObject.SetActive(false);

            // chụp ảnh: chớp trắng nhẹ + ảnh nhỏ như tấm polaroid bay về góc nút chụp
            _flash = Ui.Img(_canvas.transform, null, Color.white, "Flash");
            Ui.Stretch(_flash.rectTransform);
            _flash.raycastTarget = false;
            _flash.gameObject.SetActive(false);
            _snap = Ui.Node(_safe, "Snap");
            Ui.Place(_snap, new Vector2(1f, 0f), new Vector2(-230f, 400f), new Vector2(380f, 308f));
            Ui.ShadowFor(_snap, 16f, 0.25f, 8f);
            Image white = Ui.Rounded(_snap, Color.white, 16f, "Paper");
            Ui.Stretch(white.rectTransform);
            white.raycastTarget = false;
            var photoGo = new GameObject("Photo", typeof(RectTransform));
            photoGo.transform.SetParent(_snap, false);
            Ui.Stretch((RectTransform)photoGo.transform, 14f, 14f, 14f, 30f);
            _snapPhoto = photoGo.AddComponent<RawImage>();
            _snapPhoto.raycastTarget = false;
            _snapGroup = _snap.gameObject.AddComponent<CanvasGroup>();
            _snapGroup.blocksRaycasts = false;
            _snap.gameObject.SetActive(false);

            // màn mờ chuyển cảnh (kem ấm, không đen) + 1 dòng chờ
            _fade = Ui.Img(_canvas.transform, null, UiTheme.Paper, "Fade");
            Ui.Stretch(_fade.rectTransform);
            _fade.raycastTarget = true;
            _fadeText = Ui.Label(_fade.rectTransform, "", 40, UiTheme.InkSoft, TextAnchor.MiddleCenter, true);
            Ui.Place(_fadeText.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 120f));
            SetFade(0f, 0f, null);
        }

        /// <summary>Tâm của nút theo ngữ cảnh (px từ đáy, màn 1080 × 1920): ngay trên hàng nút góc.</summary>
        private const float Lane = 262f;

        /// <summary>Không chạm bấy nhiêu giây thì hàng nút mờ còn <see cref="IdleAlpha"/> (vẫn bấm được).</summary>
        public const float IdleAfter = 6f, IdleAlpha = 0.3f;

        private const float DockSize = 108f, DockY = 112f;

        private Button Dock(UiIcon icon, float side, float x, string name, string tag, Action onClick)
        {
            Button b = Ui.IconButton(_chrome, icon, UiStyle.Light, DockSize, name);
            Ui.Place((RectTransform)b.transform, new Vector2(side, 0f), new Vector2(x, DockY), new Vector2(DockSize, DockSize + 6f));
            b.onClick.AddListener(() => onClick?.Invoke());
            Tag(b, tag);
            return b;
        }

        /// <summary>Chữ nhỏ có viền dưới nút tròn (icon không thì khó đoán).</summary>
        private static void Tag(Button b, string text)
        {
            var at = (RectTransform)b.transform;
            Text t = BattleUi.Outlined(at, text, 24, Color.white, TextAnchor.MiddleCenter, 2f);
            t.raycastTarget = false;
            Ui.Place(t.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -18f), new Vector2(130f, 32f));
        }

        // ------------------------------------------------------------------ bảng góc máy (25/12)

        private RectTransform _views;
        private CanvasGroup _viewsGroup;
        private readonly Button[] _viewPick = new Button[6];
        private Action<WalkView> _onView;
        private bool _viewsOn;
        private float _viewsA, _viewsIdle, _titleT = TitleStay;
        private const float TitleStay = 4.5f;

        private void BuildViews()
        {
            _views = Ui.Node(_chrome, "Views");
            Ui.Place(_views, new Vector2(0.5f, 0f), new Vector2(0f, Lane + 20f), new Vector2(1032f, 176f));   // 1 dải mỏng trên hàng nút: vừa chọn vừa nhìn được bé
            Ui.ShadowFor(_views, 36f, 0.25f, 8f);
            Image paper = Ui.Rounded(_views, new Color(UiTheme.Paper.r, UiTheme.Paper.g, UiTheme.Paper.b, 0.96f), 36f, "Paper");
            Ui.Stretch(paper.rectTransform);
            paper.raycastTarget = true;
            for (int i = 0; i < _viewPick.Length; i++)
            {
                var v = (WalkView)i;
                Button b = Ui.Button(_views, WalkOrbit.Name(v), UiStyle.Light, new Vector2(162f, 88f), null, 24, -1f, "View" + i);
                Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2((i - 2.5f) * 168f, -62f), new Vector2(162f, 88f));
                b.onClick.AddListener(() =>
                {
                    _viewsIdle = 0f;
                    _onView?.Invoke(v);
                });
                _viewPick[i] = b;
            }
            Text how = Ui.Fit(Ui.Label(_views, "Kéo để xoay · chụm, xoè 2 ngón để xa gần", 26, UiTheme.InkSoft), 18);
            Ui.Place(how.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(800f, 40f));
            _viewsGroup = _views.gameObject.AddComponent<CanvasGroup>();
            _viewsGroup.alpha = 0f;
            _views.gameObject.SetActive(false);
        }

        /// <summary>Góc đang dùng + việc khi chọn góc khác.</summary>
        public void Views(WalkView current, Action<WalkView> pick)
        {
            _onView = pick;
            ViewIs(current);
        }

        /// <summary>Tô nút của góc đang dùng.</summary>
        public void ViewIs(WalkView current)
        {
            for (int i = 0; i < _viewPick.Length; i++) Ui.Restyle(_viewPick[i], i == (int)current ? UiStyle.Sun : UiStyle.Light);
        }

        public void OpenViews(bool on)
        {
            _viewsOn = on;
            _viewsIdle = 0f;
            if (on) _views.gameObject.SetActive(true);
        }

        /// <summary>Đóng bảng góc máy; true = đang mở nên vừa đóng (lần chạm đó không tính là chạm cảnh).</summary>
        public bool CloseViews()
        {
            if (!_viewsOn) return false;
            OpenViews(false);
            return true;
        }

        private void TickViews(float dt)
        {
            _viewsIdle += dt;
            if (_viewsOn && _viewsIdle > 9f) _viewsOn = false;
            _viewsA = Mathf.MoveTowards(_viewsA, _viewsOn ? 1f : 0f, dt * 6f);
            _viewsGroup.alpha = _viewsA;
            _viewsGroup.interactable = _viewsGroup.blocksRaycasts = _viewsOn;
            _views.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, _viewsA);
            if (!_viewsOn && _viewsA <= 0f && _views.gameObject.activeSelf) _views.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ điều muốn ngắm (2/1)

        private RectTransform _wishes;
        private CanvasGroup _wishGroup, _wishMini;
        private readonly Text[] _wishText = new Text[3];
        private readonly Image[] _wishTick = new Image[3], _wishDot = new Image[3];
        private float _wishT, _wishA;

        /// <summary>Góc trên trái: 3 chấm nhỏ (xong thì vàng). Chạm vào, lúc ra cổng và lúc vừa xong 1 điều thì mở thành 3 dòng chữ vài giây.</summary>
        private void BuildWishes()
        {
            Button mini = Ui.Button(_chrome, null, UiStyle.Light, new Vector2(150f, 62f), null, 0, -1f, "WishDots");
            Ui.Place((RectTransform)mini.transform, new Vector2(0f, 1f), new Vector2(99f, -58f), new Vector2(150f, 62f));
            mini.onClick.AddListener(() => _wishT = _wishT > 0.3f ? 0.3f : 6f);
            _wishMini = mini.gameObject.AddComponent<CanvasGroup>();
            RectTransform face = mini.GetComponent<UiButtonLook>().Face.rectTransform;
            _wishes = Ui.Node(_safe, "Wishes");
            Ui.Place(_wishes, new Vector2(0f, 1f), new Vector2(314f, -196f), new Vector2(580f, 196f));
            Image back = Ui.Rounded(_wishes, new Color(UiTheme.WoodGlass.r, UiTheme.WoodGlass.g, UiTheme.WoodGlass.b, 0.62f), 30f, "Back");
            Ui.Stretch(back.rectTransform);
            back.raycastTarget = false;
            for (int i = 0; i < 3; i++)
            {
                _wishDot[i] = Ui.Icon(face, UiIcon.Star, UiTheme.InkOff, 34f);
                Ui.Place(_wishDot[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 42f, 0f), new Vector2(34f, 34f));
                _wishTick[i] = Ui.Icon(_wishes, UiIcon.Star, UiTheme.OnWoodSoft, 34f);
                Ui.Place(_wishTick[i].rectTransform, new Vector2(0f, 1f), new Vector2(40f, -42f - i * 56f), new Vector2(34f, 34f));
                _wishText[i] = Ui.Fit(Ui.Label(_wishes, "", 29, UiTheme.OnWood, TextAnchor.MiddleLeft), 18);
                Ui.Place(_wishText[i].rectTransform, new Vector2(0.5f, 1f), new Vector2(34f, -42f - i * 56f), new Vector2(480f, 50f));
            }
            _wishGroup = _wishes.gameObject.AddComponent<CanvasGroup>();
            _wishGroup.alpha = 0f;
            _wishGroup.blocksRaycasts = false;
            _wishes.gameObject.SetActive(false);
            mini.gameObject.SetActive(false);
        }

        /// <summary>Ghi 3 điều muốn ngắm của chuyến; `show` giây mở bảng chữ (0 = chỉ đổi chấm).</summary>
        public void Wishes(System.Collections.Generic.IReadOnlyList<string> lines, System.Collections.Generic.IReadOnlyList<bool> done, float show)
        {
            _wishMini.gameObject.SetActive(lines.Count > 0);
            for (int i = 0; i < 3; i++)
            {
                bool on = i < lines.Count, ok = on && done[i];
                _wishText[i].text = on ? lines[i] : "";
                _wishText[i].color = ok ? UiTheme.Gold : UiTheme.OnWood;
                _wishTick[i].gameObject.SetActive(on);
                _wishTick[i].color = ok ? UiTheme.Gold : new Color(1f, 1f, 1f, 0.35f);
                _wishDot[i].gameObject.SetActive(on);
                _wishDot[i].color = ok ? UiTheme.Accent : UiTheme.InkOff;
            }
            if (show > 0f && lines.Count > 0) _wishT = Mathf.Max(_wishT, show);
        }

        private void TickWishes(float dt)
        {
            if (_wishT > 0f && _fadeA < 0.3f) _wishT -= dt;
            bool on = _wishT > 0f && !_calm;
            _wishA = Mathf.MoveTowards(_wishA, on ? 1f : 0f, dt * 2.5f);
            _wishGroup.alpha = _wishA;
            if (_wishes.gameObject.activeSelf != _wishA > 0f) _wishes.gameObject.SetActive(_wishA > 0f);
        }

        // ------------------------------------------------------------------ mờ đi khi để yên (2/1)

        private float _idle;

        /// <summary>Bạn vừa chạm màn hình: hàng nút sáng lại.</summary>
        public void Wake() => _idle = 0f;

        private RectTransform _hintAt;
        private float _forkY = Lane + 8f, _hintY = Lane;

        /// <summary>Xếp tầng từ dưới lên: hàng nút → dải góc máy → nút theo ngữ cảnh → câu gợi ý. Tầng nào trống thì tầng trên hạ xuống.</summary>
        private void Stack(float dt)
        {
            float k = 1f - Mathf.Exp(-dt * 12f), up = _viewsOn ? 168f : 0f;
            _forkY = Mathf.Lerp(_forkY, Lane + 8f + up, k);
            bool some = _forkOn || _restOn || _joinOn || _onwardOn || _replyOn;
            _hintY = Mathf.Lerp(_hintY, Lane - 8f + (some ? 122f : 0f), k);
            _forkRoot.anchoredPosition = new Vector2(0f, _forkY);
            foreach (Button b in new[] { _rest, _join, _onward, _reply }) ((RectTransform)b.transform).anchoredPosition = new Vector2(0f, _forkY - 8f);
            _hintAt.anchoredPosition = new Vector2(0f, _hintY);
        }

        /// <summary>Tên chốn nhỏ: 1 dải tối mờ mép, tên to, nét mảnh kéo ra 2 bên, 1 dòng nhỏ bên dưới. Chỉ để đọc, không chặn chạm.</summary>
        private void BuildPlace()
        {
            _place = Ui.Node(_safe, "Place");
            Ui.Place(_place, new Vector2(0.5f, 1f), new Vector2(0f, -400f), new Vector2(1000f, 260f));
            _placeGroup = _place.gameObject.AddComponent<CanvasGroup>();
            _placeGroup.alpha = 0f;
            _placeGroup.blocksRaycasts = false;
            _placeGroup.interactable = false;
            Image shade = Ui.Img(_place, UiSprites.SoftGlow(), new Color(0.095f, 0.055f, 0.031f, 0.62f), "Shade");
            Ui.Place(shade.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1320f, 430f));
            shade.raycastTarget = false;
            _placeName = Ui.Fit(BattleUi.Outlined(_place, "", 66, UiTheme.OnWood, TextAnchor.MiddleCenter, 2.5f), 36);
            Ui.Place(_placeName.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(920f, 96f));
            Image line = Ui.Rounded(_place, UiTheme.Gold, 2f, "Line");
            _placeLine = line.rectTransform;
            Ui.Place(_placeLine, new Vector2(0.5f, 0.5f), new Vector2(0f, -22f), new Vector2(300f, 4f));
            line.raycastTarget = false;
            _placeNote = Ui.Fit(BattleUi.Outlined(_place, "", 32, new Color(1f, 0.96f, 0.86f, 1f), TextAnchor.MiddleCenter, 1.5f), 22);
            Ui.Place(_placeNote.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -62f), new Vector2(900f, 52f));
            _place.gameObject.SetActive(false);
        }

        /// <summary>Hiện tên chốn nhỏ vừa tới (tan sau ~5 giây).</summary>
        public void Place(string name, string note)
        {
            _placeName.text = name ?? "";
            _placeNote.text = note ?? "";
            _placeT = 0f;
            _place.gameObject.SetActive(true);
        }

        /// <summary>Tên hiện ở viên trên cùng: mờ đi rồi hiện chữ mới (đi qua cảnh khác thì tên đổi theo).</summary>
        public void SetTitle(string text)
        {
            if (string.IsNullOrEmpty(text) || text == (_titleNext ?? _title.text)) return;
            _titleNext = text;
            _titleT = TitleStay;
        }

        /// <summary>Đang hiện 1 dòng gợi ý (đừng đè dòng khác lên).</summary>
        public bool Hinting => _hintT > 0f;

        /// <summary>Hiện 1 dòng gợi ý (tự mờ đi sau `seconds`).</summary>
        public void Hint(string text, float seconds = 4f)
        {
            if (string.IsNullOrEmpty(text)) return;
            _hint.text = text;
            _hintT = seconds;
        }

        /// <summary>Hiện / ẩn 2 nút chọn lối. Nhãn trái / phải theo hướng lối so với camera; `pick(side)` khi bấm; `freshLeft / freshRight`: phía đó còn chốn nhỏ chưa tìm ra.</summary>
        public void Fork(bool on, string left = null, string right = null, Action<int> pick = null, bool freshLeft = false, bool freshRight = false)
        {
            if (on)
            {
                ForkLabel(0, left, freshLeft);
                ForkLabel(1, right, freshRight);
                _forkPick[0] = pick;
                _forkPick[1] = pick;
                _forkRoot.gameObject.SetActive(true);
            }
            _forkOn = on;
            _forkGroup.interactable = on;
            _forkGroup.blocksRaycasts = on;
        }

        private void ForkLabel(int side, string text, bool fresh)
        {
            Ui.SetLabel(_fork[side], text ?? "");
            _forkFresh[side].SetActive(fresh);
            const float Arrow = 104f, Edge = 18f;   // chừa chỗ cho mũi tên
            Text label = _fork[side].GetComponent<UiButtonLook>().Label;
            Ui.Stretch(label.rectTransform, side == 0 ? Arrow : Edge, fresh ? 38f : 2f, side == 0 ? Edge : Arrow, fresh ? 10f : 2f);
        }

        public void HomeEnabled(bool on)
        {
            _home.interactable = on;
            _photo.interactable = on;
            _throw.interactable = on;
            _view.interactable = on;
            _urge.interactable = on;
            if (!on) _viewsOn = false;
        }

        /// <summary>Ngồi nghỉ: tên tuyến + mọi nút mờ đi (chỉ còn cảnh, bé, nhạc). Tắt thì hiện lại.</summary>
        public void Calm(bool on)
        {
            _calm = on;
            if (on) _viewsOn = false;
        }

        /// <summary>Hiện / ẩn nút Ngồi nghỉ (khi bé đi ngang ghế, chỗ ngắm cảnh).</summary>
        public void RestButton(bool on)
        {
            if (on == _restOn) return;
            _restOn = on;
            if (on) _rest.gameObject.SetActive(true);
        }

        /// <summary>Hiện nút rủ vào chốn nhỏ (chữ + việc khi bấm); label null = ẩn.</summary>
        public void Join(string label, Action onClick = null)
        {
            bool on = !string.IsNullOrEmpty(label);
            if (on)
            {
                if (label != _joinLabel) Ui.SetLabel(_join, _joinLabel = label);
                _onJoin = onClick;
                if (!_join.gameObject.activeSelf) _join.gameObject.SetActive(true);
            }
            _joinOn = on;
        }

        /// <summary>Hiện nút Đi tiếp lúc bé ngồi ở chốn nhỏ; null = ẩn.</summary>
        public void Onward(Action onClick)
        {
            _onwardOn = onClick != null;
            if (!_onwardOn) return;
            _onOnward = onClick;
            _onward.gameObject.SetActive(true);
        }

        /// <summary>Hiện / ẩn nút Trả lời bé (bé vừa hỏi thăm bạn lúc ngồi nghỉ).</summary>
        public void ReplyButton(bool on)
        {
            if (on == _replyOn) return;
            _replyOn = on;
            if (on) _reply.gameObject.SetActive(true);
        }

        /// <summary>Chớp trắng nhẹ lúc bấm chụp.</summary>
        public void Flash()
        {
            _flashA = 0.85f;
            _flash.gameObject.SetActive(true);
        }

        /// <summary>Ảnh vừa chụp hiện như tấm polaroid nhỏ rồi mờ đi. HUD giữ texture và tự huỷ khi có ảnh mới / khi tắt.</summary>
        public void ShowSnap(Texture2D photo)
        {
            if (photo == null) return;
            if (_snapPhoto.texture != null) Destroy(_snapPhoto.texture);
            _snapPhoto.texture = photo;
            _snapT = 2.4f;
            _snap.gameObject.SetActive(true);
        }

        /// <summary>Màn mờ: tới `alpha` trong `seconds` (0 = ngay), chữ chờ ở giữa (null = không chữ).</summary>
        public void SetFade(float alpha, float seconds, string text)
        {
            _fadeTarget = Mathf.Clamp01(alpha);
            _fadeSpeed = seconds > 0f ? 1f / seconds : 1000f;
            if (seconds <= 0f) _fadeA = _fadeTarget;
            if (text != null) _fadeText.text = text;
            Apply();
        }

        public void FadeText(string text) => _fadeText.text = text ?? "";

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_hintT > 0f && !_viewsOn) _hintT -= dt;   // bảng góc máy nằm cùng chỗ: câu gợi ý nhường rồi hiện lại
            _hintA = Mathf.MoveTowards(_hintA, _hintT > 0f && !_viewsOn ? 1f : 0f, dt * (_viewsOn ? 6f : 2.2f));
            _hintGroup.alpha = _hintA;
            _forkA = Mathf.MoveTowards(_forkA, _forkOn ? 1f : 0f, dt * 3f);
            _forkGroup.alpha = _forkA;
            if (!_forkOn && _forkA <= 0f && _forkRoot.gameObject.activeSelf) _forkRoot.gameObject.SetActive(false);
            _fadeA = Mathf.MoveTowards(_fadeA, _fadeTarget, dt * _fadeSpeed);
            Apply();

            _idle += dt;
            bool busy = _viewsOn || _forkOn || _joinOn || _restOn;
            float rest = _calm ? 0f : _idle > IdleAfter && !busy ? IdleAlpha : 1f;
            _chromeA = Mathf.MoveTowards(_chromeA, rest, dt * (rest < _chromeA ? 0.8f : 3.5f));
            _chromeGroup.alpha = _chromeA;
            _chromeGroup.interactable = _chromeGroup.blocksRaycasts = !_calm && _chromeA > 0.25f;
            _restA = Mathf.MoveTowards(_restA, _restOn ? 1f : 0f, dt * 3f);
            _restGroup.alpha = _restA;
            _restGroup.interactable = _restGroup.blocksRaycasts = _restOn;
            if (!_restOn && _restA <= 0f && _rest.gameObject.activeSelf) _rest.gameObject.SetActive(false);
            Fade(_join, _joinGroup, ref _joinA, _joinOn, dt * 3f);
            Fade(_onward, _onwardGroup, ref _onwardA, _onwardOn, dt * 2f);
            if (_titleNext != null)
            {
                _titleA = Mathf.MoveTowards(_titleA, 0f, dt * 2.5f);
                if (_titleA <= 0f)
                {
                    _title.text = _titleNext;
                    _titleNext = null;
                }
            }
            else
            {
                if (_fadeA < 0.3f && _wishA <= 0f) _titleT -= dt;   // bảng điều muốn ngắm đang mở: nhường chỗ rồi mới hiện
                bool on = _titleT > 0f && _wishA <= 0f;
                _titleA = Mathf.MoveTowards(_titleA, on ? 1f : 0f, dt * (_wishA > 0f ? 4f : on ? 1.6f : 0.7f));
            }
            _titleGroup.alpha = _titleA;
            TickViews(dt);
            TickWishes(dt);
            Stack(dt);
            if (_placeT >= 0f) TickPlace(dt);
            _replyA = Mathf.MoveTowards(_replyA, _replyOn ? 1f : 0f, dt * 2.5f);
            _replyGroup.alpha = _replyA;
            _replyGroup.interactable = _replyGroup.blocksRaycasts = _replyOn;
            if (!_replyOn && _replyA <= 0f && _reply.gameObject.activeSelf) _reply.gameObject.SetActive(false);
            if (_flashA > 0f)
            {
                _flashA = Mathf.MoveTowards(_flashA, 0f, dt * 2.6f);
                Color fc = _flash.color;
                fc.a = _flashA;
                _flash.color = fc;
                if (_flashA <= 0f) _flash.gameObject.SetActive(false);
            }
            if (_snapT > 0f)
            {
                _snapT -= dt;
                float k = Mathf.Clamp01(_snapT / 2.4f);
                float pop = Mathf.Clamp01((2.4f - _snapT) / 0.25f);
                _snapGroup.alpha = Mathf.Min(pop, Mathf.Clamp01(_snapT / 0.5f));
                _snap.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, Mathf.SmoothStep(0f, 1f, pop)) * Mathf.Lerp(0.85f, 1f, k);
                _snap.localRotation = Quaternion.Euler(0f, 0f, 4f);
                if (_snapT <= 0f) _snap.gameObject.SetActive(false);
            }
        }

        private static void Fade(Button b, CanvasGroup g, ref float a, bool on, float step)
        {
            a = Mathf.MoveTowards(a, on ? 1f : 0f, step);
            g.alpha = a;
            g.interactable = g.blocksRaycasts = on;
            if (!on && a <= 0f && b.gameObject.activeSelf) b.gameObject.SetActive(false);
        }

        /// <summary>Tên chốn nhỏ: hiện dần + trồi nhẹ lên, nét vàng kéo từ giữa ra, giữ vài giây rồi tan.</summary>
        private void TickPlace(float dt)
        {
            const float In = 1f, Hold = 3.4f, Out = 1.3f;
            _placeT += dt;
            float a = Mathf.SmoothStep(0f, 1f, _placeT / In) * (1f - Mathf.SmoothStep(0f, 1f, (_placeT - In - Hold) / Out));
            _placeGroup.alpha = a;
            float k = Mathf.SmoothStep(0f, 1f, _placeT / 1.4f);
            _placeName.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Lerp(18f, 40f, k));
            _placeLine.sizeDelta = new Vector2(Mathf.Lerp(20f, 340f, k), 4f);
            if (_placeT < In + Hold + Out) return;
            _placeT = -1f;
            _place.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_snapPhoto != null && _snapPhoto.texture != null) Destroy(_snapPhoto.texture);
        }

        private void Apply()
        {
            float a = Mathf.SmoothStep(0f, 1f, _fadeA);
            Color c = _fade.color;
            c.a = a;
            _fade.color = c;
            Color t = _fadeText.color;
            t.a = a;
            _fadeText.color = t;
            bool on = _fadeA > 0.001f;
            if (_fade.gameObject.activeSelf != on) _fade.gameObject.SetActive(on);
        }
    }

    /// <summary>Màn kem phủ kín rồi tan dần (sau khi về vườn), xong tự huỷ.</summary>
    public sealed class WalkFadeOut : MonoBehaviour
    {
        private Image _img;
        private float _t, _len;

        public static void Begin(float seconds)
        {
            var go = new GameObject("WalkFadeOut");
            var f = go.AddComponent<WalkFadeOut>();
            Ui.Canvas("WalkFadeCanvas", 90, out Canvas canvas, go.transform);
            f._img = Ui.Img(canvas.transform, null, UiTheme.Paper, "Fade");
            Ui.Stretch(f._img.rectTransform);
            f._img.raycastTarget = false;
            f._len = Mathf.Max(0.05f, seconds);
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            float a = 1f - Mathf.SmoothStep(0f, 1f, _t / _len);
            Color c = _img.color;
            c.a = a;
            _img.color = c;
            if (_t >= _len) Destroy(gameObject);
        }
    }
}
