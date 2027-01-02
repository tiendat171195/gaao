using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>1 món thêm trên thẻ cho ăn (quả vườn, món đã nấu): tên + tác dụng + icon, chọn thì gọi Pick.</summary>
    public sealed class FeedOption
    {
        public string Name, Sub;
        public UiIcon Icon;
        public Action Pick;
    }

    /// <summary>
    /// Đổi chạm / kéo thành lệnh (không có nút nào):
    ///   chạm đất = thú chạy tới · chạm 2 lần = thú tới đó và làm việc ở đó (hồ = tắm, chòi = vào ngủ...) · kéo đất = kéo camera · chạm thú = bé mừng
    ///   kéo / xoa trên người thú = vuốt ve (Phase 8.2; 12/12 thôi dắt bằng kéo)
    ///   chạm hình nộm = bé ra cào móng / khoe chiêu · chạm quầy hàng = mở quầy · chạm hòm thư (cạnh cổng đấu trường) = cài đặt
    ///   chạm khay đồ ăn / giỏ quả cạnh khay = chọn món, bé ra ăn (17/12: bỏ kéo thả; 25/12: gộp 1 chỗ)
    ///   chạm biển Thám hiểm (góc sau bên trái) = bản đồ Thám hiểm · chạm ụ đất kho báu = bé chạy tới đào
    ///   đồ chơi (Phase 8.3): vuốt bóng = ném (chạm = đá nhẹ) · kéo cần lông vũ = bé đuổi · chạm máy bong bóng = thổi, chạm bong bóng = vỡ
    ///   đồ trang trí (Phase 8.4): chạm ghế = bé ra ngồi · chạm đèn lồng = lấp lánh · chạm cối xay gió = bé ra ăn bánh · chạm vòm hoa = gọi bướm
    ///   camera (Phase 9.1): 2 ngón chụm / mở = zoom · 2 ngón xoay = xoay vườn · 2 ngón kéo lên / xuống = đổi góc nghiêng ·
    ///   máy tính: lăn chuột = zoom, giữ chuột phải kéo = xoay + nghiêng.
    /// Phân loại cử chỉ nằm ở PointerGestureClassifier (C# thuần); lớp này chỉ raycast + chuyển lệnh.
    /// </summary>
    public sealed class GardenInputRouter : MonoBehaviour
    {
        /// <summary>
        /// Công cụ test (Debug overlay) đặt hàm này: chạm lên vùng overlay thì vườn bỏ qua.
        /// Nhận tọa độ màn hình của Input (gốc ở góc dưới trái).
        /// </summary>
        public static Func<Vector2, bool> PointerBlocker { get; set; }

        /// <summary>Chạm trúng quả trứng / bia mộ (GardenScene xử lý).</summary>
        public Action<EggView> EggTapped { get; set; }
        public Action<MemorialStone> StoneTapped { get; set; }

        /// <summary>Chạm hình nộm: bé chạy ra cào móng / khoe chiêu (bộ này tự bảo bé đi); App chỉ cần biết để tắt mẹo.</summary>
        public Action DummyTapped { get; set; }

        /// <summary>Chạm trúng quầy hàng.</summary>
        public Action ShopTapped { get; set; }

        /// <summary>Chạm trúng hòm thư (mở cài đặt).</summary>
        public Action MailboxTapped { get; set; }

        /// <summary>Chạm trúng cổng đấu trường (PvP / rank).</summary>
        public Action ArenaTapped { get; set; }

        /// <summary>Chạm trúng biển chỉ đường Thám hiểm.</summary>
        public Action AdventureTapped { get; set; }

        /// <summary>Chạm trúng ụ đất kho báu (tham số = chỉ số điểm đào hôm nay).</summary>
        public Action<int> TreasureTapped { get; set; }

        /// <summary>Đồ chơi trong vườn (GardenScene gắn). null = chưa có đồ chơi.</summary>
        public ToyPlayground Toys { get; set; }

        /// <summary>Chạm trúng 1 đồ trang trí (Phase 8.4).</summary>
        public Action<DecorKind> DecorTapped { get; set; }

        /// <summary>Món ăn thêm ở chỗ cho ăn (25/12): quả trong giỏ, món đã nấu, nồi. FarmView đưa; null = không có vườn rau.</summary>
        public Func<List<FeedOption>> MoreFood { get; set; }

        /// <summary>Chạm vườn rau (Phase 10.2): số luống 0...</summary>
        public Action<int> FarmTapped { get; set; }

        /// <summary>Luống rau ở điểm mặt đất này (FarmView.PlotAt). Chạm trúng đất ở rãnh / mép luống vẫn tính là chạm luống (17/12: "khó click").</summary>
        public Func<Vector3, FarmHandle> FarmAt { get; set; }

        /// <summary>Mẹo hướng dẫn: báo người chơi đã chạm đất / dắt thú (mẹo đó không hiện nữa). Có thể null.</summary>
        public TipService Tips { get; set; }

        /// <summary>Trò bé đã thuộc (Phase 15.2): chạm giữ bé = bé chờ lệnh, vuốt mũi tên = bảo bé làm trò. null = không có.</summary>
        public TrickService Tricks { get; set; }

        /// <summary>Lệnh trò khớp: App bảo bé làm trò (TrickService + hoạt cảnh).</summary>
        public Action<TrickKind> TrickCommanded { get; set; }

        /// <summary>Bong bóng trên đầu bé lúc chờ lệnh ("?", mũi tên bạn vừa vuốt, "bé chưa thuộc trò này").</summary>
        public Action<string> CommandSay { get; set; }

        /// <summary>Giữ ngón trên người bé bấy nhiêu giây (không kéo) thì bé chờ lệnh.</summary>
        public const float CommandHoldSeconds = 0.45f;

        /// <summary>Chờ lệnh: bấy nhiêu giây không vuốt thì bé thôi chờ.</summary>
        public const float CommandIdleSeconds = 3.5f;

        /// <summary>Đang chờ lệnh trò (camera không chạy, chạm 1 ngón ở đâu cũng là nét vuốt lệnh).</summary>
        public bool Commanding => _command != null;

        private TrickCommand _command;
        private float _downAt, _commandIdle;
        private bool _cmdStroking;
        private Vector2 _cmdFrom;
        private bool _commandTipShown;

        private Camera _cam;
        private IPointerInput _input;
        private EggView _downEgg;
        private MemorialStone _downStone;
        private TrainingDummyView _downDummy;
        private ShopStallView _downShop;
        private MailboxView _downMailbox;
        private ArenaGateView _downArena;
        private AdventureSignView _downAdventure;
        private TreasureSpotView _downTreasure;
        private ToyHandle _downToy;
        private DecorHandle _downDecor;
        private FarmHandle _downFarm;
        private TapHandle _downHandle;
        private PointerGestureClassifier _gestures;
        private DoubleTapDetector _doubleTap = new DoubleTapDetector();
        private Vector3 _firstTapAt;   // chỗ trong vườn của lần chạm đầu (camera theo bé nên lần 2 cùng điểm màn hình đã là chỗ khác)
        private Vector3? _downPoint;   // điểm ngón tay trúng vật (mái chòi, thành ghế...)
        private float _zoneHintAt = -99f;
        private readonly StrokeTracker _stroke = new StrokeTracker(new StrokeConfig { AllowLead = false });   // kéo trên người bé = vuốt ve (Dat 12/12)
        private bool _leading, _strokingPet;
        private bool _twoFinger, _orbitHeld;
        private float _wheelIdle;
        private GardenCamera _camCtl;
        private PetController _pet;
        private GardenConfig _cfg;
        private ILog _log;
        private FoodItemView _food;
        private FoodKind _picked = FoodKind.Kibble;

        /// <summary>Chỗ đặt tô trên đất trước khay chòi ăn (chọn món trong bong bóng thì bé ra đây ăn). null = trước mặt bé.</summary>
        public Vector3? FoodDish { get; set; }

        public void Init(Camera cam, IPointerInput input, GardenCamera camCtl, PetController pet, GardenConfig cfg, ILog log)
        {
            _cam = cam;
            _input = input;
            _camCtl = camCtl;
            _pet = pet;
            _cfg = cfg;
            _log = log;
            float dpiScale = Screen.dpi > 0 ? Screen.dpi / 160f : 1f;   // ngưỡng kéo tính theo mật độ điểm ảnh thật
            _gestures = new PointerGestureClassifier(cfg.TapMaxSeconds, cfg.DragThresholdPx * Mathf.Max(1f, dpiScale));
            _doubleTap = DoubleTapDetector.ForScreen(dpiScale);
        }

        /// <summary>Đổi thú đang điều khiển (null khi thú đã mất, chờ trứng nở).</summary>
        public void SetPet(PetController pet)
        {
            _pet = pet;
            if (_food != null)
            {
                _food.Drop();
                _food = null;
            }
        }

        private void Update()
        {
            if (_gestures == null) return;
            PointerSample s = _input.Read();
            if (GardenUi.CapturesInput)   // bảng luyện vẽ / dạy trò tự đọc chạm khắp màn
            {
                if (s.Phase == PointerPhase.Began) _gestures.Cancel();
                if (_command != null) EndCommand(null);
                return;
            }
            // Bong bóng (lựa chọn, đặt tên, thông báo) KHÔNG chặn vườn nữa (Dat, Dec 13): chạm ngoài bong bóng vẫn vuốt / chơi với bé,
            // chạm lên bong bóng bị Ui.OverUi bên dưới bỏ qua. Riêng lúc bé đang chờ lệnh trò (mọi nét vuốt là lệnh) thì thôi chờ khi có bong bóng.
            if (_command != null && GardenUi.IsOpen) EndCommand(null);
            if (_command != null)   // bé đang chờ lệnh trò: mọi nét vuốt 1 ngón là lệnh, camera đứng yên
            {
                UpdateCommand(s);
                return;
            }
            if (Show?.Invoke() is ShowDirector show)
            {
                ShowTouch(s, show);
                return;
            }
            _showFinger = false;
            CameraMouse(s);
            if (TwoFinger(s)) return;
            if (HoldForCommand(s)) return;
            switch (s.Phase)
            {
                case PointerPhase.Began:
                    if (PointerBlocker != null && PointerBlocker(s.Position)) break;   // chạm lên Debug overlay
                    if (Ui.OverUi(s.Position)) break;   // chạm lên nút / chip / thẻ hướng dẫn (Phase 18): không phải chạm vườn
                    _gestures.Down(s.Position.ToNumerics(), s.Time, Pick(s.Position));
                    _downAt = Time.unscaledTime;
                    break;
                case PointerPhase.Moved:
                    Handle(_gestures.Move(s.Position.ToNumerics(), s.Time));
                    break;
                case PointerPhase.Ended:
                    Handle(_gestures.Up(s.Position.ToNumerics(), s.Time));
                    break;
            }
        }

        // ------------------------------------------------------------------ màn pháo hoa / đèn trời đang chạy (2/1)

        /// <summary>Đạo diễn của màn pháo hoa / đèn trời đang chạy (null = không có): lúc đó chạm = đổi góc nhìn, kéo = xoay nhìn quanh, không lệnh nào tới bé.</summary>
        public Func<ShowDirector> Show { get; set; }

        private bool _showFinger, _showDrag;
        private Vector2 _showAt, _showLast;

        private void ShowTouch(PointerSample s, ShowDirector show)
        {
            if (_gestures.IsDown || _gestures.IsDragging)   // ngón tay đặt xuống từ trước khi màn mở: bỏ cử chỉ cũ
            {
                if (_gestures.IsDragging) _camCtl.EndPan();
                _gestures.Cancel();
            }
            switch (s.Phase)
            {
                case PointerPhase.Began:
                    _showFinger = !(PointerBlocker != null && PointerBlocker(s.Position)) && !Ui.OverUi(s.Position);
                    _showDrag = false;
                    _showAt = _showLast = s.Position;
                    break;
                case PointerPhase.Moved:
                    if (!_showFinger) break;
                    if (!_showDrag && (s.Position - _showAt).magnitude < Mathf.Max(18f, Screen.height * 0.018f)) break;   // run tay: vẫn là chạm
                    _showDrag = true;
                    show.Drag((s.Position.x - _showLast.x) / Mathf.Max(1, Screen.width), (s.Position.y - _showLast.y) / Mathf.Max(1, Screen.height));
                    _showLast = s.Position;
                    break;
                case PointerPhase.Ended:
                    if (_showFinger && !_showDrag) GardenUi.Toast("Góc nhìn: " + show.Tap(), 1.3f);
                    _showFinger = false;
                    break;
            }
        }

        /// <summary>Máy tính: lăn chuột = zoom, giữ chuột phải kéo = xoay + đổi góc. Thôi chỉnh thì lưu góc.</summary>
        private void CameraMouse(PointerSample s)
        {
            bool blocked = (PointerBlocker != null && PointerBlocker(s.Position)) || Ui.OverUi(s.Position);   // đang lăn / kéo trên bảng DEV / giao diện
            if (Mathf.Abs(s.Scroll) > 0.01f && !blocked)
            {
                _camCtl.Wheel(s.Scroll);
                _wheelIdle = 0.4f;
            }
            else if (_wheelIdle > 0f)
            {
                _wheelIdle -= Time.unscaledDeltaTime;
                if (_wheelIdle <= 0f) CameraDone();
            }
            if (s.OrbitHeld && !blocked)
            {
                _camCtl.OrbitDrag(s.OrbitDelta);
                _orbitHeld = true;
            }
            else if (_orbitHeld && !s.OrbitHeld)
            {
                _orbitHeld = false;
                CameraDone();
            }
        }

        /// <summary>
        /// 2 ngón trên màn hình = chỉnh camera. Trả true khi đang ở chế độ 2 ngón: bỏ qua chạm 1 ngón cho tới khi nhấc hết tay
        /// (nhấc 1 ngón trước thì ngón còn lại không bị coi là kéo / chạm). Đang dắt bé / cầm đồ ăn / đồ chơi thì ngón 2 không tính.
        /// </summary>
        private bool TwoFinger(PointerSample s)
        {
            if (!_twoFinger)
            {
                if (s.Count < 2) return false;
                PointerTarget t = _gestures.Target;
                if (_gestures.IsDragging && (t == PointerTarget.Pet || t == PointerTarget.FoodSource || t == PointerTarget.Toy)) return false;
                if (PointerBlocker != null && (PointerBlocker(s.Position) || PointerBlocker(s.Second))) return false;
                if (Ui.OverUi(s.Position) || Ui.OverUi(s.Second)) return false;
                if (_gestures.IsDragging) _camCtl.EndPan();
                _gestures.Cancel();
                _twoFinger = true;
                _camCtl.BeginTwoFinger(s.Position, s.Second);
                return true;
            }
            if (s.Count >= 2)
            {
                _camCtl.MoveTwoFinger(s.Position, s.Second);
                return true;
            }
            if (_camCtl.Orbit.TwoFingerActive)
            {
                _camCtl.EndTwoFinger();
                Tips?.Done(TipId.Camera);
            }
            if (s.Count == 0) _twoFinger = false;
            return true;
        }

        private void CameraDone()
        {
            _camCtl.CommitView();
            Tips?.Done(TipId.Camera);
        }

        // ------------------------------------------------------------------ ra lệnh trò bằng vuốt (Phase 15.2)

        /// <summary>Giữ ngón trên người bé đủ lâu mà không kéo (bé thức, đã thuộc ít nhất 1 trò): bé chờ lệnh. true = vừa vào chế độ chờ lệnh.</summary>
        private bool HoldForCommand(PointerSample s)
        {
            if (Tricks == null || _pet == null || s.Phase == PointerPhase.Began || s.Phase == PointerPhase.Ended) return false;
            if (!_gestures.IsDown || _gestures.IsDragging || _gestures.Target != PointerTarget.Pet || s.Count != 1) return false;
            if (Time.unscaledTime - _downAt < CommandHoldSeconds || Tricks.LearnedCount == 0 || !_pet.Attend(CommandIdleSeconds + 1f)) return false;
            _gestures.Cancel();   // ngón đang giữ không còn là chạm / vuốt ve / dắt bé
            _command = new TrickCommand(Tricks.Known);
            _commandIdle = 0f;
            _cmdStroking = true;   // giữ rồi vuốt luôn không nhấc tay: nét đó là mũi tên đầu tiên
            _cmdFrom = s.Position;
            CommandSay?.Invoke("?");
            if (!_commandTipShown)
            {
                _commandTipShown = true;
                GardenUi.Toast("Bé đang chờ lệnh · vuốt mũi tên của trò (ở đâu cũng được)", 2.6f);
            }
            return true;
        }

        private void UpdateCommand(PointerSample s)
        {
            if (s.Count >= 2)   // 2 ngón: thôi chờ lệnh, để chỉnh camera
            {
                EndCommand(null);
                return;
            }
            switch (s.Phase)
            {
                case PointerPhase.Began:
                    _cmdStroking = true;
                    _cmdFrom = s.Position;
                    _commandIdle = 0f;
                    return;
                case PointerPhase.Moved:
                    if (_cmdStroking) _commandIdle = 0f;
                    return;
                case PointerPhase.Ended:
                    if (!_cmdStroking) break;
                    _cmdStroking = false;
                    float dpi = Screen.dpi > 0 ? Mathf.Max(1f, Screen.dpi / 160f) : 1f;
                    Vector2 d = s.Position - _cmdFrom;
                    TrickArrow? arrow = TrickGestures.Classify(d.x, d.y, 45f * dpi);
                    if (!arrow.HasValue) break;   // chạm nhẹ / vuốt chéo: không tính
                    _commandIdle = 0f;
                    CommandStep step = _command.Feed(arrow.Value);
                    switch (step)
                    {
                        case CommandStep.Match:
                            EndCommand(_command.Matched);
                            return;
                        case CommandStep.NotLearned:
                            CommandSay?.Invoke("?");   // bé chưa thuộc trò này: nghiêng đầu (không có câu viết sẵn)
                            _pet.Refuse();
                            EndCommand(null);
                            return;
                        case CommandStep.Unknown:
                            CommandSay?.Invoke(_command.Text() + " ?");
                            _pet.Refuse();   // ngơ ngác lắc đầu
                            EndCommand(null);
                            return;
                        default:
                            CommandSay?.Invoke(_command.Text());   // mũi tên bạn vừa vuốt hiện trên đầu bé
                            _pet.Attend(CommandIdleSeconds + 1f);
                            break;
                    }
                    break;
            }
            _commandIdle += Time.unscaledDeltaTime;
            if (!_cmdStroking && _commandIdle >= CommandIdleSeconds) EndCommand(null);   // lâu không vuốt: bé thôi chờ
        }

        private void EndCommand(TrickKind? trick)
        {
            _command = null;
            _cmdStroking = false;
            if (trick.HasValue) TrickCommanded?.Invoke(trick.Value);
        }

        private static readonly RaycastHit[] _hits = new RaycastHit[16];

        /// <summary>
        /// Ngón tay có chạm trúng bé không (Dat 17/12: "đánh thức cũng khó vì toàn chạm vào chòi chứ không chạm vào bé").
        /// Tia xuyên qua mọi vật (vách chòi, khối chặn NavMesh...), trúng vùng chạm của bé ở bất kỳ lớp nào là tính bé.
        /// Bé đang ngủ thì nới thêm: chạm gần hình bé trên màn hình (~5% chiều cao màn) cũng tính.
        /// Riêng chòi ngủ khi bé KHÔNG ở trong đó (25/12): chòi đứng chắn trước bé, hoặc chạm trúng chòi mà chỉ gần bé, thì là chạm chòi.
        /// </summary>
        private bool PetUnderFinger(Vector2 screen)
        {
            if (_pet == null || _cam == null) return false;
            int n = Physics.RaycastNonAlloc(_cam.ScreenPointToRay(screen), _hits, 200f);
            float pet = float.MaxValue, hut = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                Collider c = _hits[i].collider;
                if (c == null) continue;
                if (c.GetComponentInParent<PetController>() == _pet) pet = Mathf.Min(pet, _hits[i].distance);
                else if (c.GetComponent<HutTapView>() != null) hut = Mathf.Min(hut, _hits[i].distance);
            }
            bool inHut = _pet.SleepingAt == SleepPlace.Hut;
            if (pet < float.MaxValue) return inHut || pet < hut;
            if (!_pet.IsSleeping || (!inHut && hut < float.MaxValue)) return false;
            Vector3 sp = _cam.WorldToScreenPoint(_pet.BodyCenter - Vector3.up * 0.25f);
            if (sp.z <= 0f) return false;
            float r = Mathf.Max(60f, Screen.height * 0.05f);
            return (new Vector2(sp.x, sp.y) - screen).sqrMagnitude < r * r;
        }

        private PointerTarget Pick(Vector2 screen)
        {
            _downEgg = null;
            _downStone = null;
            _downDummy = null;
            _downShop = null;
            _downMailbox = null;
            _downArena = null;
            _downAdventure = null;
            _downTreasure = null;
            _downToy = null;
            _downDecor = null;
            _downFarm = null;
            _downHandle = null;
            _downPoint = null;
            if (PetUnderFinger(screen)) return PointerTarget.Pet;   // 17/12: bé luôn được ưu tiên, kể cả khi nằm trong chòi sau vách
            if (Physics.Raycast(_cam.ScreenPointToRay(screen), out RaycastHit hit, 200f))
            {
                _downPoint = hit.point;
                if (hit.collider.GetComponent<HutTapView>() != null)   // chòi ngủ: góc mái nằm ngoài vòng tròn khu ngủ vẫn tính là chòi
                {
                    _downPoint = GardenSpots.BedCenter.ToGarden();
                    return PointerTarget.Ground;
                }
                if (_pet != null && hit.collider.GetComponentInParent<PetController>() != null) return PointerTarget.Pet;
                if (hit.collider.GetComponentInParent<FoodSourceView>() != null) return PointerTarget.FoodSource;
                _downEgg = hit.collider.GetComponentInParent<EggView>();
                if (_downEgg != null) return PointerTarget.Egg;
                _downStone = hit.collider.GetComponentInParent<MemorialStone>();
                if (_downStone != null) return PointerTarget.Memorial;
                _downDummy = hit.collider.GetComponentInParent<TrainingDummyView>();
                if (_downDummy != null) return PointerTarget.Dummy;
                _downShop = hit.collider.GetComponentInParent<ShopStallView>();
                if (_downShop != null) return PointerTarget.Shop;
                _downMailbox = hit.collider.GetComponentInParent<MailboxView>();
                if (_downMailbox != null) return PointerTarget.Mailbox;
                _downArena = hit.collider.GetComponentInParent<ArenaGateView>();
                if (_downArena != null) return PointerTarget.Arena;
                _downAdventure = hit.collider.GetComponentInParent<AdventureSignView>();
                if (_downAdventure != null) return PointerTarget.Adventure;
                _downTreasure = hit.collider.GetComponentInParent<TreasureSpotView>();
                if (_downTreasure != null) return PointerTarget.Treasure;
                _downToy = hit.collider.GetComponentInParent<ToyHandle>();
                if (_downToy != null && Toys != null) return PointerTarget.Toy;
                _downDecor = hit.collider.GetComponentInParent<DecorHandle>();
                if (_downDecor != null && DecorTapped != null) return PointerTarget.Decor;
                _downFarm = hit.collider.GetComponentInParent<FarmHandle>();
                if (_downFarm != null && FarmTapped != null) return PointerTarget.Farm;
                _downHandle = hit.collider.GetComponentInParent<TapHandle>();
                if (_downHandle != null && _downHandle.Tapped != null) return PointerTarget.Handle;
            }
            if (FarmTapped != null && FarmAt != null && _camCtl.GroundPoint(screen, out Vector3 ground))
            {
                _downFarm = FarmAt(ground);
                if (_downFarm != null) return PointerTarget.Farm;
            }
            return PointerTarget.Ground;
        }

        private void Handle(GestureEvent? ge)
        {
            if (!ge.HasValue) return;
            GestureEvent e = ge.Value;
            Vector2 screen = e.Position.ToUnity();
            bool onGround = _camCtl.GroundPoint(screen, out Vector3 g);
            if (e.Kind == GestureKind.Tap && e.Target != PointerTarget.Ground && _doubleTap.WouldDouble(e.Position, Time.unscaledTimeAsDouble))
            {
                HandleGround(e, screen, onGround, g);   // lần chạm thứ 2 trúng bé / vật vừa trôi tới dưới ngón tay: vẫn là chạm 2 lần
                return;
            }
            switch (e.Target)
            {
                case PointerTarget.Pet: HandlePet(e, onGround, g); break;
                case PointerTarget.FoodSource: HandleFood(e, screen, onGround, g); break;
                case PointerTarget.Egg:
                    if (e.Kind == GestureKind.Tap && _downEgg != null) EggTapped?.Invoke(_downEgg);
                    else HandleGround(e, screen, onGround, g);   // kéo từ trứng = kéo camera
                    break;
                case PointerTarget.Memorial:
                    if (e.Kind == GestureKind.Tap && _downStone != null) StoneTapped?.Invoke(_downStone);
                    else HandleGround(e, screen, onGround, g);
                    break;
                case PointerTarget.Dummy:
                    if (e.Kind == GestureKind.Tap && _downDummy != null)
                    {
                        _downDummy.Hit(_cam.transform.forward, 0.35f);
                        DummyTapped?.Invoke();
                        if (_pet != null)
                        {
                            if (_pet.GoToZone(ZoneType.TrainingGround)) GardenUi.Toast(ZoneVerb(ZoneType.TrainingGround), 1.6f);
                            else SleepHint();
                            _camCtl.ResumeFollow();
                        }
                    }
                    else HandleGround(e, screen, onGround, g);
                    break;
                case PointerTarget.Shop:
                    if (e.Kind == GestureKind.Tap)
                    {
                        TapBounce.Play(_downShop);
                        ShopTapped?.Invoke();
                    }
                    else HandleGround(e, screen, onGround, g);   // kéo từ quầy = kéo camera
                    break;
                case PointerTarget.Mailbox:
                    if (e.Kind == GestureKind.Tap)
                    {
                        TapBounce.Play(_downMailbox);
                        MailboxTapped?.Invoke();
                    }
                    else HandleGround(e, screen, onGround, g);
                    break;
                case PointerTarget.Arena:
                    if (e.Kind == GestureKind.Tap)
                    {
                        TapBounce.Play(_downArena);
                        ArenaTapped?.Invoke();
                    }
                    else HandleGround(e, screen, onGround, g);
                    break;
                case PointerTarget.Adventure:
                    if (e.Kind == GestureKind.Tap)
                    {
                        TapBounce.Play(_downAdventure);
                        AdventureTapped?.Invoke();
                    }
                    else HandleGround(e, screen, onGround, g);
                    break;
                case PointerTarget.Treasure:
                    if (e.Kind == GestureKind.Tap && _downTreasure != null) TreasureTapped?.Invoke(_downTreasure.Index);
                    else HandleGround(e, screen, onGround, g);
                    break;
                case PointerTarget.Toy:
                    HandleToy(e, screen, onGround, g);
                    break;
                case PointerTarget.Decor:   // chạm = dùng đồ trang trí; kéo = kéo camera như trên đất
                    if (e.Kind == GestureKind.Tap && _downDecor != null) DecorTapped?.Invoke(_downDecor.Kind);
                    else HandleGround(e, screen, onGround, g);
                    break;
                case PointerTarget.Farm:   // chạm luống (cây tự rung, FarmView); kéo = kéo camera
                    if (e.Kind == GestureKind.Tap && _downFarm != null) FarmTapped?.Invoke(_downFarm.Plot);
                    else HandleGround(e, screen, onGround, g);
                    break;
                case PointerTarget.Handle:   // sổ tay của bé, hộp quà bé tặng... (Phase 12); kéo = kéo camera
                    if (e.Kind == GestureKind.Tap && _downHandle != null)
                    {
                        if (!_downHandle.Still) TapBounce.Play(_downHandle);
                        _downHandle.Tapped?.Invoke();
                    }
                    else HandleGround(e, screen, onGround, g);
                    break;
                default: HandleGround(e, screen, onGround, g); break;
            }
        }

        private float _sleepHintAt = -99f;

        /// <summary>Chạm đất / khay đồ ăn lúc bé ngủ: bé không dậy (chạm nhầm không phá giấc ngủ), chỉ nhắc cách gọi bé dậy.</summary>
        private void SleepHint(ZoneType zone = ZoneType.None)
        {
            if (Time.unscaledTime - _sleepHintAt < 6f) return;
            _sleepHintAt = Time.unscaledTime;
            GardenUi.Toast(zone == ZoneType.Bed && _pet.SleepingAt != SleepPlace.Hut
                ? "Bé đang ngủ ngoài vườn · chạm 2 lần vào chòi để bé vào trong ngủ"
                : "Bé đang ngủ · chạm 2 lần vào bé để gọi bé dậy", 2.5f);
        }

        private static string ZoneVerb(ZoneType zone)
        {
            switch (zone)
            {
                case ZoneType.Pond: return "Bé ra hồ tắm";
                case ZoneType.Bed: return "Bé vào chòi ngủ";
                case ZoneType.FoodHut: return "Bé ra chòi ăn";
                case ZoneType.TrainingGround: return "Bé ra chơi với hình nộm";
                case ZoneType.Bench: return "Bé ra ghế ngồi nghỉ";
                default: return null;
            }
        }

        /// <summary>Chạm 1 lần vào hồ / chòi ngủ / chòi ăn: nhắc chạm 2 lần để bé làm việc ở đó (thưa thôi, không lặp mỗi lần chạm).</summary>
        private void ZoneHint(ZoneType zone)
        {
            if (zone == ZoneType.None || Time.unscaledTime - _zoneHintAt < 20f) return;
            _zoneHintAt = Time.unscaledTime;
            string verb = zone == ZoneType.Pond ? "tắm" : zone == ZoneType.Bed ? "vào chòi ngủ" : zone == ZoneType.FoodHut ? "ăn" : zone == ZoneType.TrainingGround ? "chơi với hình nộm" : "ngồi nghỉ";
            GardenUi.Toast("Chạm 2 lần vào đây để bé " + verb, 2f);
        }

        private void HandleGround(GestureEvent e, Vector2 screen, bool onGround, Vector3 g)
        {
            switch (e.Kind)
            {
                case GestureKind.Tap:
                    if (_pet == null) break;
                    // chạm trúng thân / mái chòi, ghế: điểm đất phía sau vật có thể thuộc khu khác (mái chòi ngủ → khu chòi ăn), lấy khu của vật
                    if (_downPoint.HasValue && _pet.ZoneAt(_downPoint.Value) != ZoneType.None)
                    {
                        g = _downPoint.Value;
                        onGround = true;
                    }
                    if (_doubleTap.Tap(e.Position, Time.unscaledTimeAsDouble))
                    {
                        // chạm 2 lần (Dat 12/12, thay cho kéo bé thả vào hồ / ổ): bé tới đó và làm việc của chỗ đó
                        if (_pet.GoTo(_firstTapAt, out ZoneType zone))
                        {
                            Tips?.Done(TipId.Move);
                            if (zone != ZoneType.None) Tips?.Done(TipId.Lead);
                            string what = ZoneVerb(zone);
                            if (what != null) GardenUi.Toast(what, 1.6f);
                        }
                        else SleepHint();
                    }
                    else if (!onGround) _doubleTap.Cancel();   // chạm lên trời
                    else if (_pet.MoveTo(_firstTapAt = g))   // chạm 1 lần: bé chạy tới đó như cũ (lần 2 tới liền thì đổi thành đi làm việc)
                    {
                        Tips?.Done(TipId.Move);
                        ZoneHint(_pet.ZoneAt(g));
                    }
                    else SleepHint(_pet.ZoneAt(g));   // bé đang ngủ: chạm đất không gọi bé dậy
                    _camCtl.ResumeFollow();
                    break;
                case GestureKind.DragStart:
                    _camCtl.BeginPan(e.StartPosition.ToUnity());
                    _camCtl.PanTo(screen);
                    break;
                case GestureKind.DragMove:
                    _camCtl.PanTo(screen);
                    break;
                case GestureKind.DragEnd:
                    _camCtl.PanTo(screen);
                    _camCtl.EndPan();
                    break;
            }
        }

        /// <summary>
        /// Chạm = bé mừng. Kéo bắt đầu trên người bé = vuốt ve (Dat 12/12: không còn dắt bằng kéo — gọi bé đi bằng chạm / chạm 2 lần).
        /// Kéo ngắn chưa rõ ý mà nhấc tay = coi như chạm.
        /// </summary>
        private void HandlePet(GestureEvent e, bool onGround, Vector3 g)
        {
            if (_pet == null) return;
            switch (e.Kind)
            {
                case GestureKind.Tap:
                    _pet.Tap();
                    break;
                case GestureKind.DragStart:
                    _leading = _strokingPet = false;
                    _stroke.Begin(e.StartPosition);
                    TrackPetDrag(e, onGround, g);
                    break;
                case GestureKind.DragMove:
                    TrackPetDrag(e, onGround, g);
                    break;
                case GestureKind.DragEnd:
                    if (_leading)
                    {
                        if (onGround) _pet.EndLead(g);
                        Tips?.Done(TipId.Lead);
                    }
                    else if (_strokingPet)
                    {
                        _pet.EndStroke();
                        Tips?.Done(TipId.Pet);
                    }
                    else _pet.Tap();
                    _leading = _strokingPet = false;
                    break;
            }
        }

        /// <summary>Đồ chơi: bóng (kéo = cầm, thả = ném, chạm = đá), lông vũ (kéo = bé đuổi), máy bong bóng (chạm = thổi), bong bóng (chạm = vỡ).</summary>
        private void HandleToy(GestureEvent e, Vector2 screen, bool onGround, Vector3 g)
        {
            ToyHandle h = _downToy;
            if (h == null || Toys == null) return;
            if (h.Bubble != null)   // bong bóng đang bay: chạm = vỡ, kéo = kéo camera
            {
                if (e.Kind == GestureKind.Tap) Toys.BubbleTap(h.Bubble);
                else HandleGround(e, screen, onGround, g);
                return;
            }
            switch (h.Kind)
            {
                case ToyKind.Ball:
                    if (e.Kind == GestureKind.Tap) Toys.BallTap();
                    else if (e.Kind == GestureKind.DragStart) Toys.BallGrab();
                    else if (e.Kind == GestureKind.DragMove && onGround) Toys.BallHold(g);
                    else if (e.Kind == GestureKind.DragEnd) Toys.BallThrow();
                    break;
                case ToyKind.Feather:
                    if (e.Kind == GestureKind.Tap) GardenUi.Toast("Giữ cần lông vũ rồi kéo đi, bé sẽ đuổi theo vồ");
                    else if (e.Kind == GestureKind.DragStart && onGround) Toys.FeatherGrab(g);
                    else if (e.Kind == GestureKind.DragMove && onGround) Toys.FeatherHold(g);
                    else if (e.Kind == GestureKind.DragEnd) Toys.FeatherRelease();
                    break;
                default:
                    if (e.Kind == GestureKind.Tap) Toys.MachineTap();
                    else HandleGround(e, screen, onGround, g);
                    break;
            }
        }

        private void TrackPetDrag(GestureEvent e, bool onGround, Vector3 g)
        {
            Vector2 screen = e.Position.ToUnity();
            Vector3 center = _pet.BodyCenter;   // bé ngồi ghế: tâm ở trên mặt ghế
            Vector3 sc = _cam.WorldToScreenPoint(center);
            Vector3 se = _cam.WorldToScreenPoint(center + _cam.transform.right * 0.6f);   // bán kính thú trên màn hình
            float radius = Mathf.Max(40f, Vector2.Distance(sc, se));
            DragIntent intent = _stroke.Move(e.Position, new System.Numerics.Vector2(sc.x, sc.y), radius);
            if (intent == DragIntent.Stroke)
            {
                if (!_strokingPet)
                {
                    _strokingPet = true;
                    _pet.BeginStroke();
                }
                Vector3 hand = Physics.Raycast(_cam.ScreenPointToRay(screen), out RaycastHit hit, 200f) &&
                               hit.collider.GetComponentInParent<PetController>() != null ? hit.point : center;
                _pet.StrokeAt(hand, _stroke.TakePasses());
                return;
            }
            if (intent != DragIntent.Lead) return;
            if (_strokingPet)   // đang vuốt mà kéo hẳn ra xa: chuyển sang dắt
            {
                _strokingPet = false;
                _pet.EndStroke();
            }
            if (!onGround) return;
            if (!_leading)
            {
                _leading = true;
                _pet.BeginLead(g);
                _camCtl.ResumeFollow();
            }
            else _pet.LeadTo(g);
        }

        private void HandleFood(GestureEvent e, Vector2 screen, bool onGround, Vector3 g)
        {
            if (_pet == null) return;   // thú đã mất: khay đồ ăn không dùng được
            // Dat 17/12: "khay thức ăn bấm vào chọn fill món gì, chứ không kéo thả nữa, khó chọn": chạm khay = thẻ chọn món,
            // bé ra trước khay ăn từ từ. Kéo từ khay giờ chỉ là kéo camera như kéo trên cỏ.
            if (e.Kind == GestureKind.Tap) OpenFoodMenu();
            else HandleGround(e, screen, onGround, g);
        }


        /// <summary>Cho ăn: được thì true; không thì dòng nhắc vì sao (ngủ / no / đang ăn dở).</summary>
        private bool Serve(FoodKind kind, Vector3 at)
        {
            MealService meals = _pet.Meals;
            string why = _pet.InMeal ? null : meals?.WhyNot(kind);
            if (why == "đang ngủ")
            {
                SleepHint();
                return false;
            }
            if (why != null && why.StartsWith("hết ", StringComparison.Ordinal))   // 18/12: túi hết món này → gợi ý ra quầy mua
            {
                OutOfFood(why);
                return false;
            }
            if (_pet.TryServe(kind, at))
            {
                if (meals != null && meals.LastWasRation)
                    GardenUi.Toast("Túi hết đồ ăn: khay cho bé 1 bát cứu đói. Có Coin thì ra quầy mua đồ ăn cho bé nhé", 3.5f);
                return true;
            }
            if (why != null) GardenUi.Toast(why == "bé no rồi" ? "Bé no căng bụng rồi, lát nữa hẵng ăn nhé" : "Bé chưa ăn được: " + why, 2.2f);
            return false;
        }

        /// <summary>Món chọn đã hết trong túi: báo + nút ra quầy mua (quầy tắt thì chỉ báo).</summary>
        private void OutOfFood(string why)
        {
            string text = "Khay " + why + ".";
            if (ShopTapped == null)
            {
                GardenUi.Toast(text, 2.4f);
                return;
            }
            GardenUi.ShowChoice("Hết đồ ăn", text + " Mua thêm ở quầy hàng (kệ Thức ăn) nhé.", new[] { "Ra quầy mua", "Để sau" },
                                i => { if (i == 0) ShopTapped?.Invoke(); }, null, new[] { UiIcon.Coin, UiIcon.Close });
        }

        /// <summary>
        /// Bong bóng chọn món (không chặn màn). 25/12 (Dat: "gộp thành 1 chỗ cho ăn thôi"): chạm khay hay chạm giỏ quả đều mở đúng thẻ này,
        /// món trong túi ở trên, quả trong giỏ ở dưới, chọn món nào cũng bày vào khay.
        /// </summary>
        public void OpenFoodMenu()
        {
            MealService meals = _pet.Meals;
            Sfx.Play(SoundId.UiTap, 0.35f);
            if (meals == null)
            {
                if (!_pet.GoToZone(ZoneType.FoodHut)) SleepHint();
                return;
            }
            string body = MealRules.StyleText(meals.Style) + ".";
            float thirst = meals.Thirst;
            bool thirsty = thirst >= meals.Config.ThirstyAt;
            if (thirsty) body += " Bé đang khát: cho uống sữa, hoặc để bé tự ra hồ uống nước.";
            else if (thirst >= 0.45f) body += " Bé hơi khát rồi.";
            bool counted = meals.Pantry != null;   // 18/12: món khay lấy từ túi đồ (mua ở quầy)
            if (counted && meals.RationReady) body += " Túi hết đồ ăn: khay còn bát cứu đói cho bé.";
            if (_pet.IsIll)
            {
                FoodDef p = FoodBook.Of(FoodKind.Porridge);
                GardenUi.ShowTiles("Cho bé ăn", body + " Bé đang ốm nên khay chỉ có cháo.", new[] { p.Name + StockTag(meals, FoodKind.Porridge) },
                                   new[] { Capital(p.Effect) }, new[] { UiIcon.Porridge },
                                   i => { if (i == 0) ServeAtHut(FoodKind.Porridge); });
                return;
            }
            FoodKind[] tray = FoodBook.Tray;
            List<FeedOption> more = MoreFood?.Invoke();
            int extra = more?.Count ?? 0;
            if (more != null && extra == 0) body += " Giỏ quả đang trống, hái quả ở vườn rau để bé có thêm món.";
            var names = new string[tray.Length + extra];
            var subs = new string[tray.Length + extra];
            var icons = new UiIcon[tray.Length + extra];
            int hot = -1;
            for (int i = 0; i < tray.Length; i++)
            {
                FoodDef d = FoodBook.Of(tray[i]);
                names[i] = d.Name + StockTag(meals, tray[i]);
                subs[i] = Capital(d.Effect);
                icons[i] = FoodIcon(tray[i]);
                if (thirsty && tray[i] == FoodKind.Milk && meals.InStock(FoodKind.Milk)) hot = i;
            }
            for (int i = 0; i < extra; i++)
            {
                names[tray.Length + i] = more[i].Name;
                subs[tray.Length + i] = more[i].Sub;
                icons[tray.Length + i] = more[i].Icon;
            }
            GardenUi.ShowTiles("Cho bé ăn", body, names, subs, icons, i =>
            {
                if (i < 0 || i >= names.Length) return;
                if (i >= tray.Length)
                {
                    more[i - tray.Length].Pick?.Invoke();
                    return;
                }
                _picked = tray[i];
                ServeAtHut(tray[i]);
            }, hot, hot >= 0 ? "Bé đang khát" : null, extra > 0 ? tray.Length : -1, "Trong giỏ quả");
        }

        /// <summary>" · còn 3" / " · hết" (khay miễn phí: rỗng).</summary>
        private static string StockTag(MealService meals, FoodKind kind)
        {
            int n = meals.Stock(kind);
            return n < 0 ? "" : n == 0 ? " · hết" : " · còn " + n;
        }

        /// <summary>Icon món trên thẻ chọn món ở khay.</summary>
        public static UiIcon FoodIcon(FoodKind kind)
        {
            switch (kind)
            {
                case FoodKind.Fish: return UiIcon.Fish;
                case FoodKind.Milk: return UiIcon.Milk;
                case FoodKind.Apple: case FoodKind.Fruit: return UiIcon.Apple;
                case FoodKind.Kibble: return UiIcon.Kibble;
                case FoodKind.Pate: return UiIcon.Pate;
                case FoodKind.Porridge: return UiIcon.Porridge;
                default: return UiIcon.Bowl;
            }
        }

        private static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

        private void ServeAtHut(FoodKind kind)
        {
            if (_pet == null) return;
            Vector3 at = FoodDish ?? _pet.transform.position + _pet.transform.forward * 0.7f;
            Serve(_pet.Meals != null ? _pet.Meals.TrayFood(kind) : kind, at);
        }
    }

    /// <summary>Tô / đĩa / chén đồ ăn đang cầm trên tay: thả gần bé thì đặt xuống (bé tới ăn), thả xa thì rơi xuống biến mất.</summary>
    public sealed class FoodItemView : MonoBehaviour
    {
        public const float HoldHeight = 0.55f;

        private enum State { Held, Placed, Dropped }

        private State _state;
        private Vector3 _from;
        private float _t;

        public FoodKind Kind { get; private set; }

        /// <summary>Tạo đồ đựng + món đang cầm (bé ốm: tô cháo, 1 việc của lượt chăm kỹ).</summary>
        public static FoodItemView Spawn(Transform parent, Vector3 ground, FoodKind kind)
        {
            var go = new GameObject("Food_" + kind);
            go.transform.SetParent(parent, false);
            go.transform.position = ground + Vector3.up * HoldHeight;
            MealView look = MealView.Create(go.transform, kind, go.transform.position);   // cùng hình với tô đặt xuống đất
            look.enabled = false;
            look.transform.localScale = Vector3.one * 0.9f;
            FoodItemView v = go.AddComponent<FoodItemView>();
            v.Kind = kind;
            return v;
        }

        public void Hold(Vector3 ground)
        {
            if (_state == State.Held) transform.position = Vector3.Lerp(transform.position, ground + Vector3.up * HoldHeight, 0.6f);
        }

        /// <summary>Đã đặt xuống (tô thật trên đất do PetController dựng): tô trên tay tan ngay.</summary>
        public void Place()
        {
            _state = State.Placed;
            Destroy(gameObject);
        }

        public void Drop()
        {
            _state = State.Dropped;
            _from = transform.position;
            _t = 0f;
        }

        private void Update()
        {
            if (_state != State.Dropped) return;
            _t += Time.deltaTime / 0.7f;
            Vector3 p = _from;
            p.y = Mathf.Lerp(_from.y, _from.y - HoldHeight + 0.1f, Mathf.Clamp01(_t * 1.6f));
            transform.position = p;
            transform.localScale = Vector3.one * Mathf.Clamp01(1f - (_t - 0.6f) / 0.4f);
            if (_t >= 1f) Destroy(gameObject);
        }
    }
}
