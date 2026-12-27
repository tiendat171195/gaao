using System;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using NVec2 = System.Numerics.Vector2;
using NVec3 = System.Numerics.Vector3;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Bản đồ Tháp Bóng Đêm (GDD G53, G63; màn DỌC): tháp đá 3D (<see cref="TowerMapWorld"/>) với 100 bệ tầng xoắn quanh thân, kéo lên thì tháp xoay theo.
    ///  * Tầng đã qua sáng đèn + sao, tầng đang tới lượt có cột sáng vàng, tầng khóa chìm trong tối + ổ khóa; tầng trùm là sân thượng có cổng sừng, cờ, rương.
    ///    Nhãn kính nhỏ dưới mỗi bệ: sao đã đạt, hoặc hệ đối thủ + thưởng (TowerMapLabels).
    ///  * Tầng quay ra trước mặt là tầng đang chọn: thẻ kính dưới hiện chi tiết + nút đánh (TowerMapSheet). Chạm 1 bệ thì tháp xoay tới bệ đó.
    ///  * Thanh kính trên: tầng cao nhất, tổng sao, danh hiệu, rương của khối đang xem. Thanh dọc bên phải: nhảy nhanh 10 khối.
    /// Không có hộp thoại nào chặn màn. Máy không dựng được cảnh 3D thì nền là dải màu trời, nhãn hiện thêm số tầng, mọi nút vẫn dùng được.
    /// </summary>
    public sealed partial class TowerMap : MonoBehaviour
    {
        private const float HeadH = 236f, SheetH = 550f, Edge = 16f;

        /// <summary>Bệ đang chọn nằm hơi lệch trái giữa màn, chừa chỗ cho thanh nhảy khối bên phải.</summary>
        private const float FocusU = 0.46f;

        private const float EnterTime = 0.55f;

        private static readonly Color Soft = UiTheme.OnWoodSoft, HeadCellBack = new Color(0.2f, 0.1f, 0.04f, 0.42f);
        private static readonly Color Danger = Prim.Hex("#FF6B7D"), Good = Prim.Hex("#7CE39A"), EliteColor = Prim.Hex("#B79BFF"), TrialColor = Prim.Hex("#6FE0D2"), TrialInk = Prim.Hex("#1F7F75");

        private Canvas _canvas;
        private RectTransform _safe;
        private TowerService _tower;
        private TowerMapWorld _world;
        private float _myPower;
        private BattleElement _mine;
        private bool _allSpecies;
        private Action<int> _onFight;
        private Action _onClose, _onSkills;
        private int _selected, _seenBlock = -1;

        // vị trí cuộn tính bằng tầng (12,5 = giữa tầng 12 và 13)
        private float _at, _speed, _follow, _goal = float.NaN, _introT, _clock;
        private bool _dragging;
        private int _axis;          // 0 = chưa rõ, 1 = kéo dọc, 2 = kéo ngang
        private Vector2 _dragSum;
        private float _moved;       // tầng đã kéo trong khung hình này
        private int _climb, _praise;   // vừa thắng tầng này: đang chờ bé leo xong / chờ hiện dòng mừng
        private int _warpTo;

        // vào trận: phóng vào cửa rồi mới gọi onFight
        private float _enterT = -1f;
        private int _enterFloor;
        private Image _flash, _veil;
        private float _veilA = 1f;

        /// <summary>Tầng kế của lần mở trước (cùng phiên chơi): lần này cao hơn thì cho bé leo lên tầng mới.</summary>
        private static int _lastNext;

        /// <summary>Mở bản đồ. onFight(tầng) = bấm Đánh, onClose = đóng (X). focus = tầng chọn sẵn. cast = cách dựng bé + đối thủ đứng trên tháp.</summary>
        public static TowerMap Open(TowerService tower, float myPower, BattleElement mine, bool allSpecies, int focus, Action<int> onFight, Action onClose, TowerMapCast cast = null, Action onSkills = null)
        {
            var go = new GameObject("PawAI_TowerMap");
            var map = go.AddComponent<TowerMap>();
            map._tower = tower ?? throw new ArgumentNullException(nameof(tower));
            map._myPower = myPower;
            map._mine = mine;
            map._allSpecies = allSpecies;
            map._onFight = onFight;
            map._onClose = onClose;
            map._onSkills = onSkills;
            map._safe = Ui.Canvas("TowerCanvas", 47, out map._canvas, go.transform);
            int next = tower.NextFloor;
            int climbFrom = _lastNext > 0 && next == _lastNext + 1 ? _lastNext : 0;   // vừa thắng tầng mới: bé leo từ tầng cũ lên
            if (next == TowerConfig.Floors && tower.Cleared(next) && _lastNext == next && !_topped) climbFrom = next;   // vừa lên đỉnh
            _topped = tower.Cleared(TowerConfig.Floors);
            _lastNext = next;
            if (climbFrom > 0 && (focus < 1 || focus == climbFrom)) focus = next;
            map.Build(Mathf.Clamp(focus >= 1 ? focus : next, 1, TowerConfig.Floors), climbFrom, cast);
            return map;
        }

        private static bool _topped;

        /// <summary>Đóng: trả đèn + máy quay ngay trong lệnh này (màn đấu mở liền sau sẽ nhớ trạng thái máy quay).</summary>
        public void Close()
        {
            _onFight = null;
            if (this == null) return;
            if (_world != null) _world.Release();
            _world = null;
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (_world != null) _world.Release();
        }

        private void Build(int focus, int climbFrom, TowerMapCast cast)
        {
            _climb = climbFrom;
            _at = climbFrom > 0 ? climbFrom : focus;
            _world = TowerMapWorld.Create(transform, _tower, _mine, cast, _at);
            if (_world == null) BuildFlatSky();
            int layer = _world == null ? 2 : 0;   // từ dưới lên: (trời phẳng), lớp nhận chạm, nhãn tầng, màn che lúc đang dựng tháp, thẻ kính
            Image touch = Ui.Img(_canvas.transform, null, new Color(1f, 1f, 1f, 0f), "Touch");
            Ui.Stretch(touch.rectTransform);
            touch.rectTransform.SetSiblingIndex(layer);
            touch.raycastTarget = true;
            touch.gameObject.AddComponent<TowerMapTouch>().Map = this;
            BuildLabels(layer + 1, cast?.Name);
            _veil = Ui.Img(_canvas.transform, null, Prim.Hex("#120D22"), "Veil");
            Ui.Stretch(_veil.rectTransform);
            _veil.rectTransform.SetSiblingIndex(layer + 2);
            BuildHead();
            BuildRail();
            BuildSheet();
            if (_onSkills != null)   // đổi 6 chiêu mang vào tháp (G96)
            {
                Button b = Ui.Button(_safe, "6 chiêu", UiStyle.Light, new Vector2(236f, 84f), UiIcon.Paw, 34, -1f, "Skills");
                Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 0f), new Vector2(-PanelW * 0.5f + 118f, Edge + SheetH + 56f), new Vector2(236f, 84f));
                b.onClick.AddListener(() => _onSkills?.Invoke());
            }
            _flash = Ui.Img(_canvas.transform, null, new Color(1f, 0.93f, 0.72f, 0f), "Flash");
            Ui.Stretch(_flash.rectTransform);
            SeeBlock(TowerSpireMath.BlockOf(Mathf.RoundToInt(_at)), true);
            Select(climbFrom > 0 ? _tower.NextFloor : focus, climbFrom == 0);   // vừa thắng: đứng lại xem bé leo, xong mới lướt lên (Move)
            _praise = _climb;
            if (_climb > 0 && _world != null) _world.BeginClimb(_climb);
            Frame(0f);
        }

        /// <summary>Không có cảnh 3D: nền 2 dải màu trời của chủ đề (đổi theo khối ở <see cref="SeeBlock"/>).</summary>
        private void BuildFlatSky()
        {
            _flatLow = Ui.Img(_canvas.transform, null, Color.black, "SkyLow");
            Ui.Stretch(_flatLow.rectTransform);
            _flatLow.rectTransform.SetSiblingIndex(0);
            _flatTop = Ui.Img(_canvas.transform, TowerArt.FadeDown(), Color.black, "SkyTop");
            Ui.Stretch(_flatTop.rectTransform);
            _flatTop.rectTransform.SetSiblingIndex(1);
        }

        private Image _flatLow, _flatTop;

        // ------------------------------------------------------------------ khung nhìn

        /// <summary>Cỡ canvas theo khung 1080 × 1920 (cùng luật UiAspect) — tính thẳng từ màn hình, không đợi canvas cập nhật.</summary>
        private static float UnitScale
        {
            get
            {
                float w = Mathf.Max(1f, Screen.width), h = Mathf.Max(1f, Screen.height);
                return w / h > 0.6f ? h / 1920f : w / 1080f;
            }
        }

        private static float ViewH => Screen.height / UnitScale;
        private static float ViewW => Screen.width / UnitScale;

        /// <summary>Bề ngang thanh trên + thẻ dưới: gần hết màn điện thoại, máy tính bảng thì không kéo dài thêm.</summary>
        private static float PanelW => Mathf.Min(1048f, ViewW - Edge * 2f);
        private static float SafeBottom => Mathf.Max(0f, Screen.safeArea.y) / UnitScale;
        private static float SafeTop => Mathf.Max(0f, Screen.height - Screen.safeArea.yMax) / UnitScale;

        /// <summary>Mặt bệ đang chọn cao bao nhiêu tính từ đáy màn: hơi thấp hơn giữa khoảng trống giữa thẻ dưới và thanh trên, để thấy tầng phía trên.</summary>
        private static float FocusFromBottom
        {
            get
            {
                float lo = SafeBottom + Edge + SheetH, hi = ViewH - SafeTop - Edge - HeadH;
                return Mathf.Lerp(lo, hi, 0.36f);
            }
        }

        /// <summary>Máy quay của khung hình này: bay vào lúc mở, đong đưa nhẹ, phóng vào cửa lúc bấm Đánh.</summary>
        private TowerCam Camera()
        {
            float aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            float intro = 1f - Mathf.Clamp01(_introT / 0.9f);
            intro *= intro * intro;
            float k = _enterT < 0f ? 0f : Mathf.Clamp01(_enterT / EnterTime);
            k *= k;
            float turn = 0.02f * Mathf.Sin(_clock * 0.42f) + 0.55f * intro;
            return TowerSpireMath.Camera(_at, aspect, Mathf.Lerp(FocusU, 0.5f, k), Mathf.Lerp(FocusFromBottom / ViewH, 0.4f, k), Mathf.Lerp(1f + 0.3f * intro, 0.14f, k),
                                         Mathf.Lerp(0.3f + 0.012f * Mathf.Sin(_clock * 0.31f), 0.13f, k), turn * (1f - k));
        }

        // ------------------------------------------------------------------ mỗi khung hình

        private void Update()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            if (_enterT >= 0f) Enter(dt);
            else Move(dt);
        }

        private void LateUpdate() => Frame(Mathf.Min(0.05f, Time.unscaledDeltaTime));

        private void Frame(float dt)
        {
            _clock += dt;
            bool ready = _world == null || _world.Loaded;
            if (ready) _introT += dt;
            TowerCam cam = Camera();
            if (_world != null) _world.Frame(cam, _at, _follow, dt);
            _veilA = Mathf.MoveTowards(_veilA, ready && _warpTo == 0 ? 0f : 1f, dt * (_warpTo > 0 ? 7f : 3.2f));
            _veil.color = Alpha(_veil.color, _veilA);
            if (_veil.gameObject.activeSelf != _veilA > 0.004f) _veil.gameObject.SetActive(_veilA > 0.004f);
            PlaceLabels(cam, dt);
        }

        /// <summary>Cuộn: đang kéo → theo tay; thả ra → trôi theo đà rồi hít vào tầng gần nhất; bấm chọn → lướt tới.</summary>
        private void Move(float dt)
        {
            float before = _at;
            if (_warpTo > 0)   // nhảy xa: tối màn, dời tới gần đích, sáng lại rồi lướt nốt
            {
                if (_veilA > 0.995f)
                {
                    _at = Mathf.Clamp(_warpTo - 3f * Mathf.Sign(_warpTo - _at), 1f, TowerConfig.Floors);
                    _goal = _warpTo;
                    _warpTo = 0;
                    before = _at;
                }
            }
            else if (_dragging)
            {
                _at = Mathf.Clamp(_at + _moved, 0.55f, TowerConfig.Floors + 0.45f);
                if (dt > 0f) _speed = Mathf.Lerp(_speed, Mathf.Clamp(_moved / dt, -30f, 30f), 0.4f);
                _moved = 0f;
            }
            else if (!float.IsNaN(_goal))
            {
                _at = Mathf.SmoothDamp(_at, _goal, ref _speed, 0.2f, 26f, Mathf.Max(0.0001f, dt));
                if (Mathf.Abs(_at - _goal) < 0.004f && Mathf.Abs(_speed) < 0.05f)
                {
                    _at = _goal;
                    _speed = 0f;
                    _goal = float.NaN;
                }
            }
            else
            {
                _at += _speed * dt;
                _speed *= Mathf.Exp(-dt * 3f);
                bool outside = _at < 1f || _at > TowerConfig.Floors;
                if (outside || Mathf.Abs(_speed) < 1.8f && Mathf.Abs(_at - Mathf.Round(_at)) > 0.004f) _goal = Mathf.Clamp(Mathf.Round(_at + _speed * 0.2f), 1, TowerConfig.Floors);
            }
            if (dt > 0f) _follow = Mathf.Lerp(_follow, (_at - before) / dt, 1f - Mathf.Exp(-dt * 10f));

            if (_praise > 0 && (_world == null || _world.Landed))
            {
                Praise(_praise);
                _praise = 0;
            }
            if (_climb > 0 && (_world == null || _world.WaveUp))
            {
                _climb = 0;
                GlideTo(_tower.NextFloor);
            }
            int front = Mathf.Clamp(Mathf.RoundToInt(_at), 1, TowerConfig.Floors);
            SeeBlock(TowerSpireMath.BlockOf(front), false);
            if (_climb == 0 && _warpTo == 0 && front != _selected && Mathf.Abs(_speed) < 5f && (float.IsNaN(_goal) || Mathf.RoundToInt(_goal) == front)) Select(front, false);
            TickBack();
        }

        // ------------------------------------------------------------------ kéo, chạm

        internal void DragStart()
        {
            if (_enterT >= 0f || _warpTo > 0) return;
            _dragging = true;
            _axis = 0;
            _dragSum = Vector2.zero;
            _goal = float.NaN;
            _speed = 0f;
            _moved = 0f;
        }

        /// <summary>Kéo `px` điểm ảnh: khoá 1 trục rồi tháp chạy đúng theo ngón tay (dọc = 1 nấc tầng, ngang = 1 bệ sang bên).</summary>
        internal void Drag(Vector2 px)
        {
            if (!_dragging) return;
            Vector2 d = px / UnitScale;
            _dragSum += d;
            if (_axis == 0 && _dragSum.magnitude > 14f) _axis = Mathf.Abs(_dragSum.y) >= Mathf.Abs(_dragSum.x) * 0.8f ? 1 : 2;
            TowerCam cam = Camera();
            NVec3 spot = TowerSpireMath.Dir(TowerSpireMath.Angle(_at)) * TowerSpireMath.LedgeR + new NVec3(0f, TowerSpireMath.Height(_at), 0f);
            cam.Basis(out NVec3 right, out NVec3 _);
            if (!cam.Project(spot, out NVec2 a, out _) || !cam.Project(spot + new NVec3(0f, TowerSpireMath.Rise, 0f) + right * 1.7f, out NVec2 b, out _)) return;
            float step = _axis == 2 ? d.x / Mathf.Max(40f, (b.X - a.X) * ViewW) : d.y / Mathf.Max(40f, (b.Y - a.Y) * ViewH);
            _moved -= step;
        }

        internal void DragEnd() => _dragging = false;

        /// <summary>Chạm vào bệ (hoặc nhãn, đối thủ trên bệ): tháp xoay tới tầng đó.</summary>
        internal void Tap(Vector2 screen)
        {
            if (_enterT >= 0f || _warpTo > 0) return;
            TowerCam cam = Camera();
            Vector2 at = screen / UnitScale;
            int best = 0;
            float near = 150f;
            int mid = Mathf.RoundToInt(_at);
            for (int f = Mathf.Max(1, mid - 4); f <= Mathf.Min(TowerConfig.Floors, mid + 4); f++)
            {
                if (TowerSpireMath.Facing(f, _at) < 0.25f || !cam.Project(TowerSpireMath.Spot(f) + new NVec3(0f, 0.35f, 0f), out NVec2 uv, out _)) continue;
                float d = Vector2.Distance(at, new Vector2(uv.X * ViewW, uv.Y * ViewH));
                if (d >= near) continue;
                near = d;
                best = f;
            }
            if (best == 0) return;
            Sfx.Play(SoundId.UiTap, 0.3f);
            Select(best, true);
        }

        /// <summary>Tháp xoay tới tầng này; xa hơn 14 tầng thì tối màn nhảy thẳng tới gần rồi lướt nốt.</summary>
        private void GlideTo(int floor)
        {
            floor = Mathf.Clamp(floor, 1, TowerConfig.Floors);
            _dragging = false;
            if (Mathf.Abs(floor - _at) > 14f) _warpTo = floor;
            else
            {
                _warpTo = 0;
                _goal = floor;
            }
        }

        // ------------------------------------------------------------------ vào trận

        private void Fight(int floor)
        {
            if (_enterT >= 0f || _warpTo > 0 || !_tower.CanStart(floor, out _)) return;
            TowerArena.Prepare(TowerBook.Get(floor), _tower.BuildFight(floor, 1UL).Sim);   // dựng sân ở luồng nền trong lúc phóng vào cửa
            _enterFloor = floor;
            _enterT = 0f;
            _goal = float.NaN;
            _dragging = false;
            Sfx.Play(TowerSpireMath.IsBoss(floor) ? SoundId.MonsterRoar : SoundId.WhooshHeavy, 0.6f);
        }

        /// <summary>Phóng vào cửa tầng, hạt sáng hút theo, chớp vàng rồi vào trận.</summary>
        private void Enter(float dt)
        {
            _enterT += dt;
            float k = Mathf.Clamp01(_enterT / EnterTime);
            _at = Mathf.Lerp(_at, _enterFloor, 1f - Mathf.Exp(-dt * 14f));
            if (_world != null) _world.Enter(_enterFloor, k, dt);
            float hide = 1f - Mathf.Clamp01(k * 2.4f);
            _headGroup.alpha = hide;
            _sheetGroup.alpha = hide;
            _railGroup.alpha = hide;
            _flash.color = new Color(1f, 0.93f, 0.72f, Mathf.Clamp01((k - 0.45f) / 0.55f));
            if (k < 1f) return;
            _enterT = EnterTime;
            Action<int> go = _onFight;
            _onFight = null;
            go?.Invoke(_enterFloor);
        }

        // ------------------------------------------------------------------ thanh trên

        private Image _headIcon, _headIconBack;
        private Text _headName, _headRule, _headStars, _starChestText, _bossChestText;
        private Image _starChest, _bossChest;
        private UiBar _headBar;

        /// <summary>Tấm ván gỗ của thanh đầu bản đồ, chặn chạm xuống tháp.</summary>
        private static void Plank(RectTransform parent)
        {
            Ui.ShadowFor(parent, 40f, 0.4f, 8f);
            Ui.Board(parent, 30f, "Back").raycastTarget = true;
        }

        private CanvasGroup _headGroup, _railGroup;

        private void BuildHead()
        {
            RectTransform head = Ui.Node(_safe, "Head");
            Ui.Place(head, new Vector2(0.5f, 1f), new Vector2(0f, -Edge - HeadH * 0.5f), new Vector2(PanelW, HeadH));
            _headGroup = head.gameObject.AddComponent<CanvasGroup>();
            Plank(head);
            var tl = new Vector2(0f, 1f);
            Text title = Ui.Fit(Ui.Label(head, "THÁP BÓNG ĐÊM", 42, UiTheme.OnWood, TextAnchor.MiddleLeft, true), 24);
            Ui.Place(title.rectTransform, tl, new Vector2(34f + 280f, -42f), new Vector2(560f, 54f));
            Button x = Ui.IconButton(head, UiIcon.Close, UiStyle.Light, 82f, "Close");
            Ui.Place((RectTransform)x.transform, Vector2.one, new Vector2(-60f, -58f), new Vector2(82f, 88f));
            x.onClick.AddListener(() => _onClose?.Invoke());

            float cx = 34f;
            HeadChip(head, UiIcon.Tower, "Cao nhất: " + (_tower.Highest > 0 ? "tầng " + _tower.Highest : "chưa leo"), 286f, ref cx);
            HeadChip(head, UiIcon.Star, _tower.TotalStars + "/" + TowerConfig.Floors * 3, 176f, ref cx);
            string worn = _tower.Title;
            HeadChip(head, UiIcon.Crown, string.IsNullOrEmpty(worn) ? "Chưa có danh hiệu" : worn, 372f, ref cx);

            // khối đang xem: biểu tượng chủ đề, tên, luật bãi, sao + 2 rương
            const float row = -178f;
            _headIconBack = Ui.Rounded(head, Color.white, 26f, "ThemeBack");
            Ui.Place(_headIconBack.rectTransform, tl, new Vector2(34f + 42f, row), new Vector2(84f, 84f));
            _headIcon = Ui.Img(_headIconBack.rectTransform, null, Color.white, "Theme");
            Ui.Stretch(_headIcon.rectTransform, 10f, 10f, 10f, 10f);
            float nw = PanelW - 138f - 34f - 150f - 230f - 12f - 16f;
            _headName = Ui.Fit(Ui.Label(head, "", 36, UiTheme.OnWood, TextAnchor.MiddleLeft, true), 21);
            Ui.Place(_headName.rectTransform, tl, new Vector2(138f + nw * 0.5f, row + 20f), new Vector2(nw, 46f));
            _headRule = Ui.Fit(Ui.Label(head, "", 24, Soft, TextAnchor.MiddleLeft), 15);
            Ui.Place(_headRule.rectTransform, tl, new Vector2(138f + nw * 0.5f, row - 21f), new Vector2(nw, 36f));

            // 2 ô rương: rương sao (đủ 24 sao của khối, có thanh tiến độ) + rương trùm
            RectTransform star = HeadCell(head, -34f - 150f - 12f - 230f * 0.5f, 230f, UiIcon.Star, out _starChest, out _starChestText);
            _headStars = Ui.Fit(Ui.Label(star, "", 24, UiTheme.OnWood, TextAnchor.MiddleLeft, true), 15);
            Ui.Place(_headStars.rectTransform, new Vector2(0f, 1f), new Vector2(78f + 40f, -27f), new Vector2(80f, 34f));
            Ui.Place(_starChestText.rectTransform, Vector2.one, new Vector2(-14f - 34f, -27f), new Vector2(68f, 34f));
            _headBar = Ui.Bar(star, new Vector2(136f, 16f), UiTheme.Accent, new Color(0f, 0f, 0f, 0.4f), false, "Stars");
            Ui.Place((RectTransform)_headBar.transform, new Vector2(0f, 0f), new Vector2(78f + 68f, 23f), new Vector2(136f, 16f));
            RectTransform boss = HeadCell(head, -34f - 150f * 0.5f, 150f, UiIcon.Skull, out _bossChest, out _bossChestText);
            Text cap = Ui.Label(boss, "Trùm", 22, Soft, TextAnchor.MiddleLeft);
            Ui.Place(cap.rectTransform, new Vector2(0f, 1f), new Vector2(78f + 34f, -25f), new Vector2(68f, 32f));
            Ui.Place(_bossChestText.rectTransform, new Vector2(0f, 0f), new Vector2(78f + 34f, 25f), new Vector2(68f, 36f));
            _bossChestText.alignment = TextAnchor.MiddleLeft;
        }

        private static RectTransform HeadCell(RectTransform head, float x, float w, UiIcon mark, out Image chest, out Text coins)
        {
            Image cell = Ui.Rounded(head, HeadCellBack, 24f, "Chest" + mark);
            Ui.Place(cell.rectTransform, Vector2.one, new Vector2(x, -178f), new Vector2(w, 86f));
            chest = Ui.Art(cell.rectTransform, UiIcon.Chest, UiTheme.Accent, 52f, 1f, "Chest");
            Ui.Place(chest.rectTransform, new Vector2(0f, 0.5f), new Vector2(40f, -6f), chest.rectTransform.sizeDelta);
            Image m = Ui.Icon(cell.rectTransform, mark, Color.white, 24f, "Mark");
            Ui.Place(m.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -17f), new Vector2(24f, 24f));
            coins = Ui.Fit(Ui.Label(cell.rectTransform, "", 27, UiTheme.OnWood, TextAnchor.MiddleRight, true), 15);
            return cell.rectTransform;
        }

        private static void HeadChip(RectTransform head, UiIcon icon, string text, float w, ref float x)
        {
            Image back = Ui.Rounded(head, HeadCellBack, 24f, "Chip");
            Ui.Place(back.rectTransform, new Vector2(0f, 1f), new Vector2(x + w * 0.5f, -99f), new Vector2(w, 48f));
            Image ic = Ui.Art(back.rectTransform, icon, UiTheme.Accent, 36f);
            Ui.Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(30f, 0f), ic.rectTransform.sizeDelta);
            Text t = Ui.Fit(Ui.Label(back.rectTransform, text, 25, UiTheme.OnWood, TextAnchor.MiddleLeft, true), 15);
            Ui.Stretch(t.rectTransform, 54f, 1f, 12f, 1f);
            x += w + 12f;
        }

        /// <summary>Khối đang ở giữa màn đổi: cập nhật thanh trên, thanh nhảy khối, màu trời.</summary>
        private void SeeBlock(int block, bool instant)
        {
            if (block == _seenBlock) return;
            _seenBlock = block;
            TowerTheme th = TowerBook.Themes[block];
            TowerLook look = TowerLooks.Of(block);
            bool open = TowerMapModel.BlockOpen(_tower, block);
            Color glow = Prim.Hex(look.Glow);
            _headIconBack.color = Tone(Prim.Hex(look.Near), 1.15f);
            _headIcon.sprite = TowerArt.Emblem(block);
            _headIcon.color = open ? glow : new Color(1f, 1f, 1f, 0.35f);
            _headName.text = th.Name;
            _headRule.text = "Tầng " + (block * TowerConfig.BlockSize + 1) + "–" + (block + 1) * TowerConfig.BlockSize + " · " + th.HazardName;
            int stars = _tower.BlockStars(block), need = _tower.Config.StarChestNeed;
            _headStars.text = stars + "/" + need;
            _headBar.Set(stars / (float)need, instant);
            Chest(_starChest, _starChestText, _tower.StarChestTaken(block), _tower.StarChestCoins(block));
            Chest(_bossChest, _bossChestText, _tower.BossChestTaken(block), _tower.BossChestCoins(block));
            PaintRail();
            if (_flatLow == null) return;
            _flatLow.color = Prim.Hex(look.SkyLow);
            _flatTop.color = Prim.Hex(look.SkyTop);
        }

        private static void Chest(Image icon, Text text, bool taken, int coins)
        {
            icon.color = taken ? new Color(1f, 1f, 1f, 0.4f) : UiArt.Get(UiIcon.Chest) != null ? Color.white : UiTheme.Accent;
            text.text = taken ? "đã mở" : "+" + coins;
            text.color = taken ? new Color(1f, 1f, 1f, 0.5f) : Color.white;
        }

        // ------------------------------------------------------------------ thanh nhảy khối

        private sealed class RailNode
        {
            public RectTransform Root;
            public Image Disc, Ring, Theme;
        }

        private RailNode[] _rail;

        private void BuildRail()
        {
            int n = TowerBook.Themes.Count;
            _rail = new RailNode[n];
            float h = ViewH - SafeTop - SafeBottom - HeadH - SheetH - Edge * 2f - 48f, step = Mathf.Min(100f, h / n);
            RectTransform rail = Ui.Node(_safe, "Rail");
            _railGroup = rail.gameObject.AddComponent<CanvasGroup>();
            Ui.Place(rail, new Vector2(1f, 0f), new Vector2(-Edge - 44f, Edge + SheetH + 24f + h * 0.5f), new Vector2(88f, step * n + 16f));
            Image glass = Ui.Rounded(rail, new Color(UiTheme.Wood.r, UiTheme.Wood.g, UiTheme.Wood.b, 0.72f), 44f, "Back");
            Ui.Stretch(glass.rectTransform);
            glass.raycastTarget = true;
            for (int b = 0; b < n; b++)
            {
                var r = new RailNode { Root = Ui.Node(rail, "Block" + b) };
                Ui.Place(r.Root, new Vector2(0.5f, 0f), new Vector2(0f, 8f + step * (b + 0.5f)), new Vector2(88f, step));
                Image hit = Ui.Img(r.Root, null, new Color(1f, 1f, 1f, 0f), "Hit");
                Ui.Stretch(hit.rectTransform);
                hit.raycastTarget = true;
                r.Disc = Ui.Img(r.Root, UiSprites.Dot(), Color.white, "Disc");
                Ui.Place(r.Disc.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f));
                Image track = Ui.Img(r.Root, UiSprites.Ring(12), new Color(0f, 0f, 0f, 0.35f), "Track");
                Ui.Place(track.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(68f, 68f));
                r.Ring = Ui.Img(r.Root, UiSprites.Ring(12), UiTheme.Accent, "Stars");   // vòng vàng đầy dần theo số sao của khối
                Ui.Place(r.Ring.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(68f, 68f));
                r.Ring.type = Image.Type.Filled;
                r.Ring.fillMethod = Image.FillMethod.Radial360;
                r.Ring.fillOrigin = 2;
                r.Ring.fillAmount = _tower.BlockStars(b) / (float)(TowerConfig.BlockSize * 3);
                r.Theme = Ui.Img(r.Root, TowerArt.Emblem(b), Color.white, "Theme");   // biểu tượng chủ đề của khối
                Ui.Place(r.Theme.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40f, 40f));
                if (!TowerMapModel.BlockOpen(_tower, b))
                {
                    Image back = Ui.Img(r.Root, UiSprites.Dot(), UiTheme.Wood, "LockBack");
                    Ui.Place(back.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(22f, -22f), new Vector2(30f, 30f));
                    Image lk = Ui.Icon(r.Root, UiIcon.Lock, new Color(1f, 1f, 1f, 0.75f), 19f);
                    Ui.Place(lk.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(22f, -21f), new Vector2(19f, 19f));
                }
                int block = b;
                var btn = r.Root.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => JumpTo(block));
                _rail[b] = r;
            }
        }

        private void PaintRail()
        {
            for (int b = 0; b < _rail.Length; b++)
            {
                RailNode r = _rail[b];
                bool here = b == _seenBlock, open = TowerMapModel.BlockOpen(_tower, b);
                TowerLook look = TowerLooks.Of(b);
                r.Disc.color = here ? UiTheme.Accent : Alpha(Tone(Prim.Hex(look.Near), 1.5f), open ? 1f : 0.5f);
                r.Theme.color = here ? UiTheme.InkDark : Alpha(Prim.Hex(look.Glow), open ? 1f : 0.4f);
                r.Root.localScale = Vector3.one * (here ? 1.12f : 1f);
            }
        }

        /// <summary>Nhảy tới 1 khối: khối có tầng đang tới lượt thì tới tầng đó, khối khác tới tầng đầu khối.</summary>
        private void JumpTo(int block)
        {
            if (_enterT >= 0f || _warpTo > 0) return;
            Sfx.Play(SoundId.UiTap, 0.3f);
            int next = _tower.NextFloor, first = block * TowerConfig.BlockSize + 1;
            Select((next - 1) / TowerConfig.BlockSize == block ? next : first, true);
        }

        // ------------------------------------------------------------------

        /// <summary>Sáng / tối 1 màu (nhân), giữ độ đục.</summary>
        private static Color Tone(Color c, float k, float a = 1f) => new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), a);

        private static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }

    /// <summary>Lớp trong suốt dưới mọi thẻ kính: kéo để xoay tháp, chạm để chọn bệ. Chỉ nghe 1 ngón (ngón thứ 2 chạm vào không làm tháp giật).</summary>
    public sealed class TowerMapTouch : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        internal TowerMap Map;
        private Vector2 _last;
        private float _far, _time;
        private bool _held;
        private int _finger;

        public void OnPointerDown(PointerEventData e)
        {
            if (_held) return;
            _held = true;
            _finger = e.pointerId;
            _last = e.position;
            _far = 0f;
            _time = Time.unscaledTime;
            Map.DragStart();
        }

        public void OnDrag(PointerEventData e)
        {
            if (!_held || e.pointerId != _finger) return;
            Vector2 d = e.position - _last;
            _last = e.position;
            _far += d.magnitude;
            Map.Drag(d);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!_held || e.pointerId != _finger) return;
            _held = false;
            Map.DragEnd();
            if (_far < Screen.width * 0.022f && Time.unscaledTime - _time < 0.6f) Map.Tap(e.position);
        }
    }
}
