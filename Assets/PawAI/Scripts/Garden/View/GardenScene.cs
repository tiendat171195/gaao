using System;
using System.Collections;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Màn vườn (màn dọc): dựng vườn bằng code, ánh sáng mềm + hậu kỳ URP, NavMesh lúc chạy,
    /// thả thú, camera, input. Lấy service qua ServiceLocator (do App đăng ký).
    /// Phase 2.1: thú mất -> cảnh chia tay -> bia mộ mới -> trứng trong ổ -> chạm trứng nở -> đặt tên -> thú mới.
    /// Phase 5.2: đồ trang trí đã mua đứng sẵn trong vườn; mua món mới thì camera lia tới, món đó bật lên, NavMesh nướng lại.
    /// Phase 10.1: ngày / đêm theo giờ máy (DayNightView): nắng đổi theo giờ, đêm có đom đóm, sao trên hồ, đèn tự sáng, dế kêu.
    /// </summary>
    public sealed partial class GardenScene : MonoBehaviour
    {
        private NavMeshDataInstance _navMesh;
        private NavMeshData _navData;
        private NavMeshBuildSettings _navSettings;
        private Bounds _navBounds;
        private GardenBuildResult _built;
        private GardenScenery _scenery;

        /// <summary>Cảnh vật 3D (Phase 21) — null nếu đang dùng vườn khối cũ.</summary>
        public GardenScenery Scenery => _scenery;
        private DailyService _daily;
        private NoticeService _mail;
        private readonly List<TreasureSpotView> _treasures = new List<TreasureSpotView>();
        private string _treasureDay;
        private int _pendingDig = -1;
        private float _pendingDigLeft, _dayCheck;
        private bool _digging;
        private bool _paused;
        private Vector3 _pondPos;
        private ToyPlayground _toys;
        private PlayService _play;
        private DecorLife _decor;
        private GardenHabits _habits;
        private GardenBushes _bushes;
        private GardenToilet _toiletView;
        private DayNightView _dayNight;
        private Bloom _bloom;
        private BondService _bond;
        private TrickService _tricks;
        private PetBookStand _book;
        private GiftBoxView _gift;
        private float _bondCheck = 1.5f, _spontT = 30f, _spontToastAt = -999f;
        private bool _greeting;
        private GardenLife _life;

        /// <summary>Độ Bloom thường ở vườn / lúc đang đấu (Phase 11.2: hiệu ứng chiêu tỏa sáng rõ hơn).</summary>
        private const float GardenBloom = 0.35f, FightBloom = 0.6f;
        private FarmView _farm;
        private SettingsService _settings;
        private ServiceLocator _s;
        private GardenLayout _layout;
        private PetService _pets;
        private ILog _log;
        private GardenCamera _camCtl;
        private GardenInputRouter _router;
        private MemorialView _memorial;
        private PetPhotoBooth _photos;
        private EggView _egg;
        private EggView _opening;   // cảnh mở đầu (Phase 23): trứng của bé đầu tiên
        private Func<bool> _openingTap;
        private Action _openingHatched;
        private int _openingTaps;
        private Transform _focus;
        private readonly List<IDisposable> _subs = new List<IDisposable>();

        public PetController Pet { get; private set; }

        /// <summary>Camera của vườn (lớp hướng dẫn đổi điểm trong vườn ra tọa độ màn hình).</summary>
        public Camera Camera { get; private set; }

        /// <summary>Đời sống của bé (Phase 13): thời tiết, mong muốn, bé nói chuyện. null nếu App không đăng ký các service đó.</summary>
        public GardenLife Life => _life;

        /// <summary>Tập tính vườn theo loài + bé tự khoe kỹ năng (Phase 20.5) — bảng DEV gọi thử được.</summary>
        public GardenHabits Habits => _habits;

        /// <summary>Vừa chạm hình nộm ở sân sau (bé đã tự chạy ra): App tắt mẹo giới thiệu.</summary>
        public Action DummyTapped { get; set; }

        /// <summary>Chạm quầy hàng (App mở thẻ quầy hàng, Phase 5.1).</summary>
        public Action ShopTapped { get; set; }

        /// <summary>Có lời xin qua chơi đang chờ trong hòm thư (G116): cờ cũng dựng lên.</summary>
        public Func<bool> MailAsks { get; set; }

        /// <summary>Chạm hòm thư cạnh cổng đấu trường (App mở cài đặt).</summary>
        public Action MailboxTapped { get; set; }

        /// <summary>Bạn vuốt đúng lệnh 1 trò bé đã thuộc (chạm giữ bé rồi vuốt, Phase 15.2): App bảo bé làm trò.</summary>
        public Action<TrickKind> TrickCommanded { get; set; }

        /// <summary>Chạm cổng đấu trường (App mở thẻ rank / PvP).</summary>
        public Action ArenaTapped { get; set; }

        /// <summary>Chạm biển chỉ đường Thám hiểm (App mở bản đồ Thám hiểm, Phase 7.2).</summary>
        public Action AdventureTapped { get; set; }

        /// <summary>Vườn rau cần mở quầy hạt giống (hết hạt / "Mua thêm hạt", Phase 10.2).</summary>
        public Action SeedShopTapped { get; set; }

        /// <summary>Bong bóng chọn món ở khay chòi ăn (như chạm khay). Trứng / không có bé thì thôi.</summary>
        public void OpenFoodMenu()
        {
            if (_router != null && Pet != null) _router.OpenFoodMenu();
        }

        /// <summary>Chạm sổ tay của bé cạnh ổ ngủ (App mở sổ tay, Phase 12).</summary>
        public Action PetBookTapped { get; set; }

        /// <summary>Sổ tay có điều mới để xem không (trái tim trên sổ đập rộn ràng). App gắn.</summary>
        public Func<bool> BookHasNews { get; set; }

        /// <summary>Cổng vườn (G116): chạm = App hỏi đóng / mở.</summary>
        public GardenGateView Gate { get; private set; }

        /// <summary>Gọi mỗi giây khi vườn đang chạy (App hiện dần các tin tình thân / kỷ niệm đang chờ).</summary>
        public Action EverySecond { get; set; }

        /// <summary>Tạm dừng vườn khi đang ở màn đấu: không nhận chạm, camera đứng, thú đứng yên, tắt nền gió / nước.</summary>
        public void SetPaused(bool paused)
        {
            _paused = paused;
            if (_toys != null) _toys.Paused = paused;
            if (_decor != null) _decor.Paused = paused;
            if (_dayNight != null) _dayNight.Paused = paused;   // màn đấu dùng chung đèn: luôn sáng như buổi trưa
            if (_bloom != null) _bloom.intensity.value = paused ? FightBloom : GardenBloom;   // màn đấu / săn quái dùng chung hậu kỳ
            if (_farm != null) _farm.Paused = paused;
            if (_life != null) _life.Paused = paused;   // mưa / cầu vồng / bong bóng không theo vào màn đấu
            if (_habits != null) _habits.Paused = paused;   // vào màn đấu: thôi tập tính đang dở
            if (paused) EndSkyShow();
            if (_bushes != null) _bushes.Paused = paused;
            if (_toiletView != null) _toiletView.Paused = paused;
            if (_photos != null) _photos.Paused = paused;
            Sfx.Ambience(!paused);
            if (!paused) Sfx.Music(MusicId.Garden);
            else
            {
                Sfx.Loop(LoopId.Pond, false);
                Sfx.Loop(LoopId.Stream, false);
                Sfx.Loop(LoopId.Leaves, false);
            }
            if (_router != null) _router.enabled = !paused;
            if (_camCtl != null) _camCtl.enabled = !paused;
            if (Pet != null) Pet.SetPaused(paused);
            if (!paused && _camCtl != null) _camCtl.ResumeFollow();
        }

        // ------------------------------------------------------------------ bạn quay lại sau khi vắng (2/1, GDD G107)

        /// <summary>Dựng lại cảnh theo việc bé đang làm lúc này (không phải cảnh đứng hình từ lúc bạn rời đi).</summary>
        public void Restage(AwayScene away)
        {
            if (away == null || Pet == null || _paused) return;
            if (_habits != null) _habits.Drop();
            EndSkyShow();
            _pendingDig = -1;
            if (!Pet.Restage(_layout.Clamp(away.At, 0.6f).ToGarden())) return;
            Resume(away);
            if (_camCtl != null) _camCtl.ResumeFollow();
        }

        private void Resume(AwayScene away)
        {
            if (away == null || Pet == null) return;
            if (away.Rouse) _s.Get<PetBrain>().Rouse();
            if (away.Habit != HabitKind.None && _habits != null) _habits.Force(away.Habit);
        }

        // ------------------------------------------------------------------ pháo hoa, đèn trời (26/12)

        /// <summary>
        /// Đốt pháo hoa / thả đèn trời: chọn 1 kịch bản của món đó (<see cref="ShowScripts"/>), bé diễn, trời ban ngày tạm sẩm xuống, máy quay tự cắt góc theo
        /// kịch bản tới hết rồi mọi thứ về như cũ. Trong lúc đó chạm = đổi góc nhìn, kéo = xoay nhìn quanh; không thao tác nào tắt màn diễn.
        /// wish = điều ước ghi trên đèn. Trả kịch bản đang diễn (null = không có bé).
        /// </summary>
        public ShowScript PlaySkyShow(ShopGood good, int rockets, HabitKind reaction, string wish = "")
        {
            ShowScript script = _habits != null ? _habits.PlayShow(good, rockets, reaction, wish) : null;
            if (script == null) return null;
            _dayNight.Dusk = true;
            _showOn = true;
            _camCtl.PlayShot(t => _habits.ShowShot(t, Camera.aspect), float.MaxValue, true);
            return script;
        }

        private bool _showOn;

        private void TickSkyShow()
        {
            if (_dayNight.Dusk && _habits.Show == null) _dayNight.Dusk = false;   // hết pháo / đèn bay khuất: trời sáng lại
            if (!_showOn || _habits.InShow) return;
            _showOn = false;
            _camCtl.FinishShot();
            _camCtl.ResumeFollow();
        }

        private void EndSkyShow()
        {
            if (_habits != null) _habits.StopShow();
            if (_dayNight != null) _dayNight.Dusk = false;
            if (_showOn && _camCtl != null) _camCtl.EndShot(true);
            _showOn = false;
        }

        public static GardenScene Enter(ServiceLocator services)
        {
            var scene = new GameObject("PawAI_Garden").AddComponent<GardenScene>();
            scene.Build(services);
            return scene;
        }

        private void Build(ServiceLocator s)
        {
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.Portrait;   // vườn: màn dọc
            _s = s;
            _layout = s.Get<GardenLayout>();
            _pets = s.Get<PetService>();
            _log = s.Get<ILog>();
            var cfg = s.Get<GardenConfig>();
            var bus = s.Get<EventBus>();

            Light sun = SetupLighting();
            Camera cam = SetupCamera();
            Camera = cam;
            Sfx.Music(MusicId.Garden);   // nhạc nền vườn + gió, lá, chim (Phase 8.1)
            Sfx.Ambience(true);
            GardenZone pond = _layout.Get(ZoneType.Pond);
            _pondPos = pond != null ? pond.Center.ToGarden() : new Vector3(999f, 0f, 999f);
            ColorAdjustments color = SetupPostFx(cam);
            GardenBuildResult built = GardenBuilder.Build(_layout, transform);
            _built = built;
            _scenery = built.Scenery;
            if (_scenery != null)   // Phase 21: vườn 3D — nhìn xa tới núi, sương mỏng dần ra chân trời, cỏ rạp theo bé
            {
                _scenery.PetFeet = () => Visit != null ? Visit.MyFeet : Pet != null ? Pet.transform.position : (Vector3?)null;
                RenderSettings.fogStartDistance = 32f;
                RenderSettings.fogEndDistance = 210f;
                cam.farClipPlane = 420f;
                _pondPos = pond != null ? pond.Center.ToWorld(GardenGround.WaterLevel) : _pondPos;
            }
            // ngày / đêm theo giờ máy (Phase 10.1): App đăng ký DayCycle (theo giờ của game, bảng DEV tua / ép giờ được)
            DayCycle cycle = s.TryGet(out DayCycle registered) ? registered : new DayCycle(() => DateTime.Now);
            _dayNight = gameObject.AddComponent<DayNightView>();
            _dayNight.Init(cycle, sun, cam, color, _layout, built, () => Pet);
            CosmeticsData owned = _pets.Cosmetics;   // đồ trang trí đã mua: dựng trước khi nướng NavMesh để thú đi vòng qua
            var startDecor = new List<KeyValuePair<DecorKind, Transform>>();
            if (owned != null)
                foreach (DecorKind d in owned.Decor)
                    if (d != DecorKind.FlowerArch || Features.FlowerArch) startDecor.Add(new KeyValuePair<DecorKind, Transform>(d, DecorBuilder.Build(d, built.Obstacles)));
            if (owned == null || !owned.Decor.Contains(DecorKind.Bench))   // 16/12: vườn nào cũng có ghế gỗ trước ao, quay ra ngắm ao sen
                startDecor.Add(new KeyValuePair<DecorKind, Transform>(DecorKind.Bench, DecorBuilder.Build(DecorKind.Bench, built.Obstacles)));
            if (Features.FlowerArch && (owned == null || !owned.Decor.Contains(DecorKind.FlowerArch)))   // 23/12: vườn nào cũng có vòm hồng ở đầu lối dạo ven hồ
                startDecor.Add(new KeyValuePair<DecorKind, Transform>(DecorKind.FlowerArch, DecorBuilder.Build(DecorKind.FlowerArch, built.Obstacles)));
            if (s.TryGet(out FarmService farm))   // vườn rau (Phase 10.2): luống + giỏ có collider nên dựng trước khi nướng NavMesh
            {
                _farm = FarmView.Build(transform, built.Obstacles, _layout, farm, () => Pet);
                _farm.OpenSeedShop = () => SeedShopTapped?.Invoke();
            }
            _bond = s.TryGet(out BondService bond) ? bond : null;   // tình thân + trò (Phase 12)
            _tricks = Features.Tricks && s.TryGet(out TrickService tricks) ? tricks : null;   // Phase 1 gác dạy trò: bé không tự làm trò
            if (_farm != null)   // bếp nhỏ cạnh giỏ quả (Phase 13.4): nấu 2 quả thành 1 món
            {
                _farm.Kitchen = Features.Kitchen && s.TryGet(out KitchenService kitchen) ? kitchen : null;   // Phase 1 gác bếp: không nồi, không nấu
                if (_bond != null) _farm.FavoriteDish = () => _bond.DishKnown ? _bond.FavoriteDish : (DishKind?)null;
            }
            if (_bond != null)   // sổ tay của bé: gốc cây cạnh ổ ngủ, có collider nên dựng trước khi nướng NavMesh
            {
                _book = PetBookStand.Build(built.Obstacles, () => PetBookTapped?.Invoke());
                _book.HasNews = () => BookHasNews != null && BookHasNews();
            }
            BakeNavMesh(built, _layout);
            Gate = GardenGateView.Create(transform);   // sau khi nướng NavMesh: cánh cổng không chặn lối bé đi
            _memorial = MemorialView.Create(transform, _layout, _pets.Memorials);
            if (s.TryGet(out PhotoMoments photoMoments))   // thợ chụp ảnh bé ở các mốc lớn (Phase 15.4)
                _photos = PetPhotoBooth.Create(transform, _pets, photoMoments, () => Pet, _memorial, _pets.Config.Evolution, s.TryGet(out AlbumService album) ? album : null);
            _focus = new GameObject("CameraFocus").transform;
            _focus.SetParent(transform, false);

            AwayScene away = null;
            if (_pets.HasPet)
            {
                PetData cur = _pets.Current;   // đang ngủ: bé nằm đúng chỗ lúc bạn rời đi (25/12: có thể là bãi cỏ, ghế gỗ), trong chòi thì ở cửa chòi
                if (s.TryGet(out AwayLife alone)) away = alone.Scene;   // GDD G107: thức thì ở chỗ hợp với việc bé đang làm
                NVec2 spawn = !cur.IsSleeping ? (away != null ? _layout.Clamp(away.At, 0.6f) : _layout.PetSpawn)
                            : cur.SleepPlace == SleepPlace.Hut || cur.SleepPlace == SleepPlace.None ? _layout.Get(ZoneType.Bed).UsePoint
                            : _layout.Clamp(new NVec2(cur.SleepX, cur.SleepZ), 0.6f);
                SpawnPet(spawn.ToGarden());
            }
            else if (_pets.Egg != null) ShowEgg();

            _camCtl = cam.GetComponent<GardenCamera>();
            if (_camCtl == null) _camCtl = cam.gameObject.AddComponent<GardenCamera>();
            var orbit = new CameraOrbit();   // góc camera bạn đã chỉnh lần trước (Phase 9.1)
            _settings = s.TryGet(out SettingsService settings) ? settings : null;
            if (_settings != null && _settings.HasCameraView)
                orbit.Set(_settings.Current.CameraYaw.Value, _settings.Current.CameraPitch.Value, _settings.Current.CameraDistance.Value);
            _camCtl.Init(cam, Pet != null ? Pet.transform : (_egg != null ? _egg.transform : null), _layout, orbit);
            _camCtl.ViewChanged = SaveCameraView;
            PlayOpeningView(cam, orbit);
            _router = gameObject.AddComponent<GardenInputRouter>();
            _router.Init(cam, new LegacyPointerInput(), _camCtl, Pet, cfg, _log);
            _router.EggTapped = OnEggTapped;
            _router.StoneTapped = stone => ShowMemorial(stone.Entry);   // bia mộ: thẻ + album ảnh của bé (Phase 15.4)
            _router.DummyTapped = () => DummyTapped?.Invoke();
            _router.ShopTapped = () => ShopTapped?.Invoke();
            _router.MailboxTapped = () => MailboxTapped?.Invoke();
            _router.Show = () => _showOn ? _habits.Director : null;
            _router.ArenaTapped = () => ArenaTapped?.Invoke();
            _router.AdventureTapped = () => AdventureTapped?.Invoke();
            GardenZone hutZone = _layout.Get(ZoneType.FoodHut);   // Dat 17/12: chọn món ở khay thì món hiện ngay trong lòng khay
            if (GardenBuilder.TrayFloor.HasValue) _router.FoodDish = GardenBuilder.TrayFloor.Value;
            else if (hutZone != null)
            {
                NVec2 dir = hutZone.Center - hutZone.UsePoint;
                _router.FoodDish = (hutZone.UsePoint + (dir.LengthSquared() > 1e-4f ? NVec2.Normalize(dir) * 0.6f : NVec2.Zero)).ToGarden();
            }
            if (s.TryGet(out _play))   // đồ chơi trong vườn (Phase 8.3)
            {
                _toys = new GameObject("Toys").AddComponent<ToyPlayground>();
                _toys.transform.SetParent(transform, false);
                _toys.Init(_play, () => Pet, _pets.Cosmetics);
                _router.Toys = _toys;
                HookSelfPlay();
                _subs.Add(bus.Subscribe<ToyAdded>(e => StartCoroutine(ShowNewToy(e.Kind))));
            }
            s.TryGet(out _mail);
            if (s.TryGet(out _daily))   // việc mỗi ngày (Phase 7.3): điểm đào kho báu + cờ hòm thư (dựng khi có thư chưa đọc)
            {
                _router.TreasureTapped = OnTreasureTapped;
                MailboxView box = built.Obstacles.GetComponentInChildren<MailboxView>();
                Transform flag = box != null ? PropModels.FindPart(box.transform, "Flag") : null;   // cờ code hoặc phần "Flag" của model ngoài
                if (flag != null) box.gameObject.AddComponent<MailboxFlag>().Init(flag, () => _mail != null && _mail.Unread > 0 || MailAsks != null && MailAsks());
                RebuildTreasures();
                _subs.Add(bus.Subscribe<DailyChanged>(_ => RebuildTreasures()));
            }
            // đồ trang trí có tác dụng + bé dùng được (Phase 8.4): ghế ngồi, đèn lồng, túi bánh cối xay gió, bướm ở vòm hoa
            _decor = new GameObject("DecorLife").AddComponent<DecorLife>();
            _decor.transform.SetParent(transform, false);
            _decor.Init(s.Get<PetBrain>(), _play, _daily, () => Pet);
            _decor.NightLevel = () => _dayNight.Night;   // đèn lồng sáng, bướm đi ngủ theo ngày / đêm của vườn
            foreach (KeyValuePair<DecorKind, Transform> d in startDecor) _decor.Add(d.Key, d.Value);
            _router.DecorTapped = k => _decor.Tap(k);
            if (_farm != null)
            {
                _router.FarmTapped = i => _farm.Tap(i);
                _router.FarmAt = _farm.PlotAt;
                _router.MoreFood = _farm.FeedOptions;   // 25/12: khay + giỏ quả là 1 chỗ cho ăn
            }
            _router.Tips = s.TryGet(out TipService tips) ? tips : null;
            _router.Tricks = Features.Tricks && s.TryGet(out TrickService trickSvc) ? trickSvc : null;   // chạm giữ bé + vuốt mũi tên = bảo bé làm trò (Phase 15.2)
            _router.TrickCommanded = k => TrickCommanded?.Invoke(k);
            _router.CommandSay = text => _life?.Talk?.Say(text, 2.6f);

            // đời sống của bé (Phase 13): thời tiết, mong muốn, bé nói chuyện, lội vũng nước
            _life = GardenLife.Create(transform, s, () => Pet, _dayNight);
            GardenAtmosphere atmo = GardenAtmosphere.Create(transform, _scenery, _life != null ? _life.Weather : null, _dayNight, () => Pet);   // vườn sống động: gió, mây, nắng, mưa, bướm, lá rơi, bé bơi
            if (atmo != null) atmo.FogPush = () => _camCtl != null ? _camCtl.IntroPush : 0f;   // cảnh mở đầu: sương lùi ra theo camera, toàn cảnh khỏi mờ
            if (_scenery != null) _bushes = GardenBushes.Create(transform, _scenery, () => Pet, () => atmo != null ? atmo.Leaves : null);   // 16/12: bụi bé trốn được
            // tập tính vườn theo loài + bé tự khoe kỹ năng (Phase 20.5): mèo đuổi bướm, chim bay quanh cây, rắn phơi nắng, rồng bay lượn...
            _habits = GardenHabits.Create(transform, s, () => Pet, () => _life != null ? _life.Talk : null, _layout);
            _habits.Dummy = () => _built?.Dummy;   // 26/12: bé cào móng / khoe chiêu vào hình nộm ở sân sau
            if (_scenery != null) _habits.TreeSpots = () => _scenery.Trees;   // Phase 21: cây thật (chim đậu đúng cành)
            if (_scenery != null)
            {
                _habits.WaterSpots = () => _scenery.WaterSpots;   // 16/12: bé vọc nước ở bờ suối / bờ ao sen
                _habits.WaterSplash = _scenery.Splash;
                _habits.Bushes = () => _bushes;   // 16/12: bé chui bụi trốn, bạn chạm bụi là tìm thấy
            }
            _toiletView = GardenToilet.Create(transform, s.TryGet(out ToiletService toiletSvc) ? toiletSvc : null, _habits);   // 16/12: góc cát + bãi bậy
            if (_farm != null)   // 16/12: bé ngậm lá sen ra ao múc nước tưới rau, vồ sâu; cây rau lắc lư theo gió
            {
                _habits.Farm = () => _farm;
                _farm.AskPet = (plot, job, crop) => _habits != null ? _habits.AskFarm(plot, job, crop) : PetHelp.Nobody;   // 28/12: chạm luống = nhờ bé làm
                if (_scenery != null) _farm.Wind = () => _scenery.Wind;
            }
            GardenInstinct.Create(transform, s, () => Pet);   // Phase 22: dáng khi bé tự tới chỗ quen (ngồi chờ ăn, liếm lông...)
            if (s.TryGet(out InstinctService instinct))
            {
                // mưa tìm chỗ trú (nhà ngủ / tán cây) hay ra chơi mưa, nắng tìm bóng râm hay nằm phơi: cần cây thật + bé ướt tới đâu
                instinct.Trees = () => _scenery != null ? _scenery.Trees : null;
                instinct.Ground = _scenery != null && _scenery.Plan != null   // buồn ngủ: tìm cỏ phẳng, trống, khô để nằm (25/12)
                    ? new SleepGround(_layout, _scenery.Terrain, _scenery.Plan.Trees, _scenery.Plan.Footprints) : null;
                instinct.FurWet = () => Pet != null && Pet.Bath != null ? Pet.Bath.WetAny : 0f;
            }

            Resume(away);

            _subs.Add(bus.Subscribe<PetDied>(e => StartCoroutine(Farewell(e))));
            _subs.Add(bus.Subscribe<PetCreated>(OnPetCreated));
            _subs.Add(bus.Subscribe<EggReady>(e =>
            {
                if (_egg != null) _egg.SetReady(true);
            }));
            _subs.Add(bus.Subscribe<AccessoryChanged>(e =>
            {
                if (Pet != null) Pet.SetAccessory(e.Equipped, true);
            }));
            _subs.Add(bus.Subscribe<DecorAdded>(e => StartCoroutine(ShowNewDecor(e.Kind))));
            // tình thân (Phase 12): bé mừng rỡ khi lên cấp / được ăn món khoái / sinh nhật (chữ do App hiện)
            _subs.Add(bus.Subscribe<BondLevelUp>(e => Pet?.Celebrate(4)));
            _subs.Add(bus.Subscribe<FavoriteFound>(e => Pet?.Celebrate(3)));
            _subs.Add(bus.Subscribe<PetBirthday>(e => Pet?.Celebrate(5)));

            _log.Info("[PawAI] Vườn sẵn sàng · chạm đất = thú chạy tới · chạm 2 lần = thú tới đó làm việc (hồ = tắm, chòi = vào ngủ) · kéo đất = kéo camera · chạm thú = bé mừng · " +
                      "kéo trên người thú = vuốt ve · chạm khay trước nhà gỗ = chọn món (hạt / cá / táo / sữa), bé ra ăn · " +
                      "chạm quầy hàng (trước bên trái) = mua đồ ăn, thuốc, pháo hoa · chạm hòm thư (cạnh cổng vườn) = tin của game · " +
                      "vuốt bóng = ném cho bé nhặt · kéo cần lông vũ = bé vồ · chạm máy bong bóng = thổi · " +
                      "chạm ghế = bé ra ngồi · chạm đèn lồng = lấp lánh · chạm cối xay gió = bé ăn bánh · chạm vòm hoa = gọi bướm · " +
                      "chạm luống rau = gieo / tưới / hái · chạm khay ăn hoặc giỏ quả cạnh khay = cho bé ăn · " +
                      "trời sáng / tối theo giờ máy (" + cycle.Phase + ", " + cycle.Hour.ToString("0.0") + " giờ)");
        }

        // ------------------------------------------------------------------ điểm đào kho báu (Phase 7.3)

        /// <summary>Dựng ụ đất cho các điểm đào hôm nay chưa đào (sang ngày mới thì đổi chỗ).</summary>
        private void RebuildTreasures()
        {
            if (_daily == null || _digging) return;   // đang đào: DoDig tự bỏ ụ đất vừa đào (để kịp chạy hiệu ứng bung)
            string day = _daily.Today;
            int alive = 0;
            foreach (TreasureSpotView t in _treasures)
                if (t != null) alive++;
            if (day == _treasureDay && alive == _daily.DigsLeft) return;
            foreach (TreasureSpotView t in _treasures)
                if (t != null) Destroy(t.gameObject);
            _treasures.Clear();
            _treasureDay = day;
            _pendingDig = -1;
            for (int i = 0; i < _daily.DigSpots.Count; i++)
                if (!_daily.IsDug(i)) _treasures.Add(TreasureSpotView.Create(transform, _daily.DigSpots[i].ToGarden(), i));
        }

        /// <summary>Chạm ụ đất: bé đứng gần thì đào luôn, xa thì chạy tới rồi tự đào.</summary>
        private void OnTreasureTapped(int index)
        {
            if (_daily == null || Pet == null) return;
            if (_pets.HasPet && _pets.Current.IsSleeping)
            {
                GardenUi.Toast("Bé đang ngủ, dậy rồi hãy đi đào kho báu nhé");
                return;
            }
            NVec2 spot = _daily.DigSpots[index];
            if (NVec2.Distance(Pet.transform.position.ToGround(), spot) <= _daily.Config.DigReach)
            {
                DoDig(index);
                return;
            }
            Pet.MoveTo(spot.ToGarden());
            _pendingDig = index;
            _pendingDigLeft = 12f;   // chạy tới không được (bị chắn / bị dắt đi chỗ khác) thì thôi
        }

        private void DoDig(int index)
        {
            _pendingDig = -1;
            NVec2 pos = Pet.transform.position.ToGround();
            _digging = true;
            DigResult r = _daily.Dig(index, pos);
            _digging = false;
            if (!r.Ok)
            {
                GardenUi.Toast("Chưa đào được: " + r.Reason);
                return;
            }
            TreasureSpotView spot = null;
            for (int i = _treasures.Count - 1; i >= 0; i--)
            {
                if (_treasures[i] == null || _treasures[i].Index != index) continue;
                spot = _treasures[i];
                spot.Pop();   // đất văng, rương trồi lên mở nắp, rồi tự hủy
                _treasures.RemoveAt(i);
            }
            string prize = r.Prize == DigPrize.Treat ? "bánh thưởng (bé no + vui hơn) và " + r.Coins + " Coin"
                         : r.Prize == DigPrize.Energy ? "nước tăng lực (bé khỏe hơn) và " + r.Coins + " Coin"
                         : r.Coins + " Coin";
            string toast = "Bé đào được " + prize + "!" + (_daily.DigsLeft > 0 ? " Còn " + _daily.DigsLeft + " kho báu hôm nay" : "");
            if (spot == null)
            {
                Pet.Avatar?.PlayEat();
                Sfx.Play(SoundId.Dig, 0.6f);
                Sfx.Play(SoundId.Treasure, 0.5f);
                GardenUi.Toast(toast, 3f);
                return;
            }
            StartCoroutine(DigScene(spot, toast));
        }

        /// <summary>
        /// 17/12: bé bới bằng 2 chân trước thay phiên (mỗi nhát 0,38 giây, quay mặt vào chỗ đào), rương bật nắp thì bé ngó vào mừng rỡ,
        /// lúc đó mới báo quà (khớp lúc thấy vàng).
        /// </summary>
        private System.Collections.IEnumerator DigScene(TreasureSpotView spot, string toast)
        {
            Vector3 at = spot.transform.position;
            float t = 0f;
            int scoops = 0;
            while (t < 1.6f && spot != null && Pet != null)
            {
                Vector3 d = at - Pet.transform.position;
                d.y = 0f;
                if (d.sqrMagnitude > 0.01f && t < 1.2f)
                    Pet.transform.rotation = Quaternion.Slerp(Pet.transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 8f);
                if (scoops < 3 && t >= scoops * 0.38f)
                {
                    Pet.Avatar?.PlayEmote(PetEmote.PawBat, 0.38f);   // khều đất, đổi chân mỗi nhát
                    scoops++;
                }
                t += Time.deltaTime;
                yield return null;
            }
            if (spot != null && Pet != null) Pet.Admire(spot.ChestTop);   // ngó vào rương, nhảy lên mừng
            GardenUi.Toast(toast, 3f);
        }

        private void Update()
        {
            UpdatePondSound();
            TickSkyShow();
            UpdateBond(Time.deltaTime);
            if (_daily == null || Visit != null) return;
            if ((_dayCheck -= Time.deltaTime) <= 0f)   // để qua đêm: sang ngày mới thì đổi chỗ kho báu
            {
                _dayCheck = 5f;
                if (_daily.Today != _treasureDay) RebuildTreasures();
            }
            if (_pendingDig < 0 || Pet == null) return;
            _pendingDigLeft -= Time.deltaTime;
            if (_pendingDigLeft <= 0f)
            {
                _pendingDig = -1;
                return;
            }
            NVec2 spot = _daily.DigSpots[_pendingDig];
            if (NVec2.Distance(Pet.transform.position.ToGround(), spot) <= _daily.Config.DigReach * 0.8f) DoDig(_pendingDig);
        }

        // ------------------------------------------------------------------ tình thân (Phase 12)

        /// <summary>Mỗi giây: hộp quà của bé hiện / ẩn, bé ra chào bạn (lần đầu trong ngày), bé tự làm trò khi vui (Thương lắm).</summary>
        private void UpdateBond(float dt)
        {
            if (_bond == null || _paused) return;
            if ((_bondCheck -= dt) > 0f) return;
            _bondCheck = 1f;
            EverySecond?.Invoke();
            bool want = Pet != null && _bond.GiftReady;
            if (want && _gift == null) _gift = GiftBoxView.Create(transform, OpenGift);
            else if (!want && _gift != null && !_gift.Opening)
            {
                Destroy(_gift.gameObject);
                _gift = null;
            }
            if (!_greeting && Pet != null && Pet.IsFree && !GardenUi.IsOpen && _bond.GreetingPending) StartCoroutine(Greet());
            if (_tricks == null || Pet == null || (_spontT -= 1f) > 0f) return;
            _spontT = UnityEngine.Random.Range(25f, 45f);
            if (!Pet.IsFree || GardenUi.IsOpen || _greeting) return;
            TrickKind? trick = _tricks.Spontaneous(UnityEngine.Random.value);
            if (!trick.HasValue || !Pet.PerformTrick(trick.Value, 1)) return;
            if (Time.unscaledTime - _spontToastAt < 120f) return;
            _spontToastAt = Time.unscaledTime;
            GardenUi.Toast(_pets.Current.Name + " vui quá, tự làm trò " + TrickBook.Name(trick.Value) + " cho bạn xem!", 2.6f);
        }

        /// <summary>Bé chạy về phía bạn (phía camera) rồi nhảy cẫng lên mừng: mỗi ngày 1 lần, từ cấp Quen thuộc.</summary>
        private IEnumerator Greet()
        {
            _greeting = true;
            yield return new WaitForSeconds(0.8f);
            Camera cam = Camera.main;
            if (Pet == null || cam == null || !_bond.GreetingPending)
            {
                _greeting = false;
                yield break;
            }
            NVec2 pet = Pet.transform.position.ToGround(), eye = cam.transform.position.ToGround();
            NVec2 dir = eye - pet;
            float len = dir.Length();
            NVec2 goal = _layout.Clamp(len > 0.1f ? pet + dir / len * Mathf.Min(2.2f, len * 0.5f) : pet, 1f);
            Pet.MoveTo(goal.ToGarden());
            float t = 0f;
            while (t < 3.5f && Pet != null && NVec2.Distance(Pet.transform.position.ToGround(), goal) > 0.45f)
            {
                t += Time.deltaTime;
                yield return null;
            }
            int missed = _bond.MissedDays;
            if (Pet != null && _bond.Greet())
            {
                Pet.Celebrate(3);
                string name = _pets.Current != null ? _pets.Current.Name : "Bé";
                GardenUi.Toast(missed > 0 ? name + " nhớ bạn lắm! Chạy ù ra chào bạn nè ♥" : name + " chạy ra chào bạn ♥", 3f);
            }
            _greeting = false;
        }

        /// <summary>Mở quà bé tặng hôm nay (chạm hộp quà, hoặc nút trong sổ tay).</summary>
        public void OpenGift()
        {
            if (_bond == null || !_bond.GiftReady) return;
            BondGift g = _bond.OpenGift();
            if (_gift != null)
            {
                _gift.Open();
                _gift = null;
            }
            Pet?.Celebrate(3);
            Sfx.Play(SoundId.Treasure, 0.5f);
            string name = _pets.Current != null ? _pets.Current.Name : "Bé";
            GardenUi.Toast("Quà " + name + " tặng bạn: " + g.Text + "!", 3.5f);
        }

        // ------------------------------------------------------------------ hướng dẫn người mới (Phase 18)

        /// <summary>Điểm trong vườn mà lớp hướng dẫn chỉ tay vào (null = không có trong vườn, vd nút trên HUD).</summary>
        public Vector3? AnchorOf(TutorialTarget t)
        {
            switch (t)
            {
                case TutorialTarget.Pet: return Pet != null && Pet.gameObject.activeSelf ? Pet.transform.position + Vector3.up * 0.3f : (Vector3?)null;
                case TutorialTarget.Egg: return _opening != null ? _opening.transform.position + Vector3.up * 0.4f : GardenSpots.EggNest.ToGarden(0.4f);
                case TutorialTarget.Ground: return GroundSpot();
                case TutorialTarget.FoodTray:
                    if (_built != null && _built.FoodSource != null) return _built.FoodSource.transform.position + Vector3.up * 0.25f;
                    return ZonePoint(ZoneType.FoodHut, 0.4f);
                case TutorialTarget.Pond: return ZonePoint(ZoneType.Pond, 0.1f);
                case TutorialTarget.Bed: return ZonePoint(ZoneType.Bed, 0.3f);
                case TutorialTarget.Shop: return ZonePoint(ZoneType.Shop, 1.1f);
                case TutorialTarget.Farm: return _layout.FarmPlots.Count > 0 ? _layout.FarmPlots[_layout.FarmPlots.Count / 2].ToGarden() + Vector3.up * 0.2f : ZonePoint(ZoneType.Farm, 0.2f);
                case TutorialTarget.Dummy: return _built?.Dummy != null ? _built.Dummy.Belly : (Vector3?)null;
                case TutorialTarget.Signpost: return ZonePoint(ZoneType.Adventure, 1.1f);
                case TutorialTarget.BookStand: return _book != null ? _book.transform.position + Vector3.up * 0.6f : ZonePoint(ZoneType.Bed, 0.5f);
                case TutorialTarget.Mailbox:
                {
                    GardenZone z = _layout.Get(ZoneType.TrainingGround);
                    return z != null ? (z.Center + new NVec2(-2.4f, 3f)).ToGarden() + Vector3.up * 1f : (Vector3?)null;
                }
                default: return null;
            }
        }

        /// <summary>Chỗ cỏ trống cạnh bé (bên phải theo hướng camera, cách ~2,2 m, trong vườn) để chỉ "chạm xuống đất".</summary>
        private Vector3? GroundSpot()
        {
            if (Pet == null || Camera == null) return null;
            Vector3 right = Camera.transform.right;
            right.y = 0f;
            if (right.sqrMagnitude < 0.01f) right = Vector3.right;
            Vector3 p = Pet.transform.position + right.normalized * 2.2f;
            NVec2 c = _layout.Clamp(new NVec2(p.x, p.z), 1.2f);
            if (_layout.ZoneAt(c) == ZoneType.Pond || _layout.ZoneAt(c) == ZoneType.Bed)   // không chỉ xuống hồ / ổ: sang bên kia
            {
                p = Pet.transform.position - right.normalized * 2.2f;
                c = _layout.Clamp(new NVec2(p.x, p.z), 1.2f);
            }
            return c.ToGarden();
        }

        private Vector3? ZonePoint(ZoneType type, float up)
        {
            GardenZone z = _layout.Get(type);
            return z != null ? z.Center.ToGarden() + Vector3.up * up : (Vector3?)null;
        }

        /// <summary>
        /// Cảnh mở đầu khi vừa mở game (17/12, Dat: "hiện tổng quan khu vườn với layout và bé đúng thực tế, sau đó zoom từ từ về bé để trở lại
        /// góc camera quen thuộc"): camera đặt cao trên giữa vườn, lùi vừa đủ thấy cả vườn trên màn hình đang dùng — vườn, đồ đạc, bé đều là
        /// cảnh thật đang chạy (bé ở đúng chỗ, ngủ thì nằm đúng chỗ bé ngủ) — rồi lướt chậm về bé, dừng đúng góc bạn đã chỉnh. Chạm màn hình: lướt nốt nhanh.
        /// </summary>
        private void PlayOpeningView(Camera cam, CameraOrbit orbit)
        {
            if (_layout == null || cam == null) return;
            NVec2 center = (_layout.Min + _layout.Max) * 0.5f;
            float pitch = Mathf.Max(CameraIntro.Pitch, orbit.Pitch);
            float yaw = orbit.Yaw - CameraIntro.DriftDegrees;
            float distance = CameraIntro.FrameDistance(_layout.Min, _layout.Max, cam.fieldOfView, cam.aspect, yaw, pitch);
            _camCtl.PlayIntro(center.ToGarden(), yaw, pitch, distance);
        }

        /// <summary>Đang chạy cảnh mở đầu (toàn cảnh lướt về bé): hướng dẫn chờ camera dừng rồi mới nói.</summary>
        public bool InIntro => _camCtl != null && _camCtl.InIntro;

        /// <summary>Camera lia tới 1 điểm (lớp hướng dẫn). null = về theo bé như thường.</summary>
        public void FocusOn(Vector3? world)
        {
            if (_camCtl == null) return;
            if (!world.HasValue)
            {
                _camCtl.SetFollow(Pet != null ? Pet.transform : (_egg != null ? _egg.transform : null));
                return;
            }
            _focus.position = GardenGround.Snap(world.Value);   // Phase 21: camera nhìn đúng độ cao địa hình (sân sau, đồi)
            _camCtl.SetFollow(_focus);
        }

        // ------------------------------------------------------------------ góc camera (Phase 9.1)

        /// <summary>Camera đang ở góc mặc định không (hòm thư hiện nút "về góc mặc định" khi đã chỉnh).</summary>
        public bool CameraIsDefault => _camCtl == null || _camCtl.Orbit.IsDefault;

        /// <summary>Về góc camera mặc định (hòm thư).</summary>
        public void ResetCameraView()
        {
            if (_camCtl != null) _camCtl.ResetView();
        }

        private void SaveCameraView(CameraOrbit o)
        {
            if (_settings == null) return;
            if (o.IsDefault) _settings.ClearCameraView();
            else _settings.SetCameraView(o.Yaw, o.Pitch, o.Distance);
        }

        /// <summary>Bé (mới) biết tự tới chơi bóng khi rảnh.</summary>
        private void HookSelfPlay()
        {
            if (Pet != null && _toys != null && _play != null) Pet.SetSelfPlay(() => _toys.BallRest, roll => _play.WantsSelfPlay(roll));
        }

        /// <summary>Vừa mua đồ chơi: camera lia tới, món đó bật lên, bé chạy tới xem, rồi camera về lại bé.</summary>
        private IEnumerator ShowNewToy(ToyKind kind)
        {
            Transform toy = _toys != null ? _toys.Build(kind) : null;
            if (toy == null) yield break;
            toy.gameObject.AddComponent<PopIn>();
            GardenUi.Close();
            _focus.position = toy.position;
            _camCtl.SetFollow(_focus);
            if (Pet != null) Pet.MoveTo(toy.position + new Vector3(0.8f, 0f, -0.8f));
            yield return new WaitForSeconds(2.2f);
            Transform back = Pet != null ? Pet.transform : (_egg != null ? _egg.transform : null);
            if (back != null) _camCtl.SetFollow(back);
            GardenUi.Toast(kind == ToyKind.Ball ? "Vuốt quả bóng để ném, bé sẽ chạy nhặt mang về cho bạn!"
                         : kind == ToyKind.Feather ? "Giữ cần lông vũ rồi kéo đi khắp vườn, bé sẽ đuổi theo vồ!"
                         : "Chạm máy để thổi bong bóng, bé sẽ nhảy lên đớp!", 4f);
        }

        /// <summary>Tiếng nước hồ to dần khi bé (camera bám theo bé) tới gần hồ.</summary>
        private void UpdatePondSound()
        {
            if (_paused) return;
            Vector3 ear = Pet != null ? Pet.transform.position : (_egg != null ? _egg.transform.position : _pondPos + Vector3.one * 50f);
            float d = Vector3.Distance(new Vector3(ear.x, 0f, ear.z), _pondPos);
            float v = Mathf.Clamp01(1f - (d - 2f) / 7f) * 0.35f;
            Sfx.Loop(LoopId.Pond, v > 0.01f, v);
            // suối róc rách (16/12): to dần khi bé tới gần dòng suối, gần thác thì to hơn chút
            GardenTerrain t = _scenery != null ? _scenery.Terrain : null;
            if (t == null) return;
            var e2 = new System.Numerics.Vector2(ear.x, ear.z);
            float ds = TerrainMath.PolylineDistance(t.Stream, e2, out _);
            float df = System.Numerics.Vector2.Distance(e2, t.PoolAt);
            float sv = Mathf.Clamp01(1f - (ds - 0.8f) / 6f) * 0.22f + Mathf.Clamp01(1f - (df - 1f) / 6f) * 0.16f;
            Sfx.Loop(LoopId.Stream, sv > 0.01f, sv);
        }

        private void SpawnPet(Vector3 at)
        {
            Pet = PetController.Spawn(at, _pets.Current.Dna, _s.Get<PetBrain>(), _s.Get<CareActionService>(),
                                      _s.Get<PetExpressionService>(), _s.Get<EvolutionService>(), _layout, _s.Get<GardenConfig>(),
                                      _s.Get<EventBus>(), transform);
            Pet.SetAccessory(_pets.Cosmetics?.Equipped ?? AccessoryKind.None);   // phụ kiện là của người chơi: thú mới vẫn đeo
            Pet.Meals = _s.TryGet(out MealService meals) ? meals : null;   // bữa ăn từ từ + khát nước (Dat 16/12)
            Pet.SetBathFx(_scenery, line => _life?.Talk?.Voice(line));   // tắm hồ (Phase 21.5): gợn sóng + bé kêu lúc tắm
            if (_s.TryGet(out InstinctService instinct))   // 17/12: bộ não chọn tắm kiểu gì, chạm nước thấy sao, lên bờ làm khô kiểu gì
            {
                PetController pc = Pet;
                pc.MannerOf = () => instinct.Manner;   // G109: dáng điệu riêng theo bộ não
                pc.SetChooseBath(commanded =>
                {
                    BathMind m = instinct.BathMindNow(commanded);
                    m.HasBush = _bushes != null && _bushes.Spots.Count > 0;
                    if (pc.HasBathed)   // lần trước tắm kiểu nào: lần này ngại lặp
                    {
                        m.HasLast = true;
                        m.LastStyle = pc.LastBath.Style;
                        m.LastFeel = pc.LastBath.Feel;
                        m.LastDry = pc.LastBath.Dry;
                    }
                    return BathMood.Choose(m, UnityEngine.Random.value, UnityEngine.Random.value, UnityEngine.Random.value);
                });
            }
            if (_s.TryGet(out WeatherService weather))   // mưa ướt lông (dưới tán cây / trong nhà ngủ thì không), nắng gắt khô nhanh
            {
                GardenZone bed = _layout.Get(ZoneType.Bed);
                NVec2? house = bed != null ? bed.UsePoint : (NVec2?)null;
                Pet.SetWeather(p =>
                {
                    WeatherNow now = weather.Now;
                    float cover = WeatherComfort.Cover(p.ToGround(), _scenery != null ? _scenery.Trees : null, house);
                    return new BathWeather(now.Rain01, cover, weather.SunHeatNow, now.Raining);
                });
            }
        }

        /// <summary>Vừa mua đồ trang trí: camera lia tới, món đó bật lên, nướng lại NavMesh, rồi camera về lại thú.</summary>
        private IEnumerator ShowNewDecor(DecorKind kind)
        {
            if (_decor != null && _decor.ContainsKey(kind)) yield break;   // ghế (16/12) + vòm hồng (23/12) có sẵn từ đầu: mua / được tặng không dựng thêm cái nữa
            if (kind == DecorKind.FlowerArch && !Features.FlowerArch) yield break;
            Transform decor = DecorBuilder.Build(kind, _built.Obstacles, pop: true);
            if (decor == null) yield break;
            if (_decor != null) _decor.Add(kind, decor);
            GardenUi.Close();
            _focus.position = decor.position;
            _camCtl.SetFollow(_focus);
            yield return new WaitForSeconds(PopIn.Seconds + 0.1f);
            RebakeNavMesh();   // món đã đủ cỡ: thú sẽ đi vòng qua
            yield return new WaitForSeconds(1.8f);
            Transform back = Pet != null ? Pet.transform : (_egg != null ? _egg.transform : null);
            if (back != null) _camCtl.SetFollow(back);
            GardenUi.Toast(DecorHowTo(kind), 4.5f);
        }

        /// <summary>Vừa mua đồ trang trí: chỉ cách bé dùng món đó (Phase 8.4).</summary>
        private static string DecorHowTo(DecorKind kind)
        {
            switch (kind)
            {
                case DecorKind.Lanterns: return "Tối đèn lồng sẽ sáng, bé ngủ ngon hơn · chạm đèn lồng cho đèn lấp lánh";
                case DecorKind.Bench: return "Bé mệt sẽ tự ra ghế ngồi nghỉ · chạm ghế (hoặc chạm 2 lần cạnh ghế) để bé ra ngồi";
                case DecorKind.Windmill: return "Mỗi ngày cối xay gió xay 1 túi bánh · chạm cối xay gió để bé ra ăn";
                case DecorKind.FlowerArch: return "Bướm sẽ bay ra rủ bé đuổi, bé vui lâu hơn · chạm vòm hoa để gọi bướm";
                default: return "";
            }
        }

        /// <summary>Trứng nằm trong ổ rơm trước chòi ngủ (ngoài mái chòi, camera thấy rõ).</summary>
        private void ShowEgg()
        {
            if (_egg != null || _pets.Egg == null) return;
            _egg = EggView.Create(transform, GardenSpots.EggNest.ToGarden(0f), _pets.Egg, _pets.IsEggReady);
        }

        /// <summary>Cảnh chia tay: thú nằm xuống, hồn bay lên -> camera sang khu tưởng niệm, bia mới nhô lên -> trứng trong ổ.</summary>
        /// <summary>Thẻ bia mộ: chữ khắc + tối đa 4 ảnh của bé (ảnh đầu tiên + 3 ảnh gần nhất).</summary>
        private static void ShowMemorial(MemorialEntry e)
        {
            List<string> files = PhotoStore.Files(e.PetId);
            var pick = new List<string>();
            if (files.Count > 0) pick.Add(files[0]);
            for (int i = Mathf.Max(1, files.Count - 3); i < files.Count; i++) pick.Add(files[i]);
            var photos = new List<Texture2D>();
            var captions = new List<string>();
            foreach (string f in pick)
            {
                Texture2D t = PhotoStore.Load(f);
                if (t == null) continue;
                photos.Add(t);
                captions.Add(PhotoMoments.Caption(PhotoStore.TagOf(f)));
            }
            GardenUi.ShowAlbum(e.Name, MemorialView.CardText(e), photos, captions);
        }

        private IEnumerator Farewell(PetDied e)
        {
            EndVisit();   // đang ở nhà bạn: về ngay
            PetController dying = Pet;
            Pet = null;
            _router.SetPet(null);
            GardenUi.Close();
            if (dying != null)
            {
                bool done = false;
                dying.PlayDeath(() => done = true);
                while (!done) yield return null;
            }
            if (Features.Memorial)   // Phase 1 gác khu tưởng niệm: không lia camera sang bia, sang thẳng quả trứng
            {
                _focus.position = _memorial.Focus;
                _camCtl.SetFollow(_focus);
                yield return new WaitForSeconds(1.2f);
                _memorial.Add(e.Memorial);
            }
            _photos?.AddMemorial(e.Memorial);   // bé chưa có ảnh nào: chụp chân dung theo DNA
            yield return new WaitForSeconds(Features.Memorial ? 3.2f : 1.2f);
            ShowEgg();
            if (_egg != null) _camCtl.SetFollow(_egg.transform);
        }

        /// <summary>
        /// Cảnh mở đầu cho người chơi mới (Phase 23): bé đầu tiên nằm trong quả trứng giữa ổ. Mỗi lần chạm trứng gọi `tap`
        /// (true = lần này đủ để nở); đủ thì trứng nứt, bé nhảy ra, rồi gọi `hatched`. Bé đã có trong file lưu: chỉ ẩn đi tới lúc nở.
        /// Trả false nếu không dựng được (chưa có bé / đang có cảnh này).
        /// </summary>
        public bool BeginOpeningHatch(Func<bool> tap, Action hatched)
        {
            if (Pet == null || _opening != null || !_pets.HasPet) return false;
            _openingTap = tap;
            _openingHatched = hatched;
            _openingTaps = 0;
            Vector3 at = GardenSpots.EggNest.ToGarden(0f);
            _opening = EggView.CreateOpening(transform, at, _pets.Current.Dna);
            Pet.gameObject.SetActive(false);
            _router.SetPet(null);
            _camCtl.SetFollow(_opening.transform);
            return true;
        }

        /// <summary>Đang ở cảnh trứng mở đầu (bé chưa ra).</summary>
        public bool InOpeningHatch => _opening != null;

        /// <summary>Bỏ cảnh trứng (bỏ qua hướng dẫn / chờ lâu bấm Tiếp): bé ra luôn, không có cảnh nở.</summary>
        public void EndOpeningHatch()
        {
            if (_opening == null) return;
            if (!_opening.IsHatching) Destroy(_opening.gameObject);
            Vector3 at = _opening.transform.position;
            _opening = null;
            _openingTap = null;
            _openingHatched = null;
            if (Pet == null) return;
            Pet.transform.position = at;
            Pet.gameObject.SetActive(true);
            _router.SetPet(Pet);
            _camCtl.SetFollow(Pet.transform);
        }

        private void OnOpeningTapped()
        {
            if (_opening == null || _opening.IsHatching) return;
            _openingTaps++;
            if (_openingTap != null && !_openingTap())
            {
                _opening.Nudge(_openingTaps);
                Sfx.Play(SoundId.Place, 0.6f, 1.2f);
                return;
            }
            Action done = _openingHatched;
            _opening.Hatch(() =>
            {
                EndOpeningHatch();
                Pet?.Avatar.PlayHop();
                Sfx.Play(SoundId.LevelUp, 0.6f);
                done?.Invoke();
            });
        }

        // ------------------------------------------------------------------ chọn mẫu mèo (26/12)

        private CatPickBooth _booth;

        /// <summary>
        /// Mở màn chọn 1 trong 4 mẫu mèo: người mới lúc vào game, hoặc trứng sắp nở. Vườn tạm dừng (đèn trưa cho rõ màu lông, máy chính thôi vẽ vườn vì bị che kín).
        /// `chosen` chạy sau khi đã lưu mẫu và vườn chạy lại. false = không có gì phải chọn.
        /// </summary>
        public bool PickCat(string title, string lead, Action chosen)
        {
            LitterData litter = _pets.OpenLitter();
            if (_booth != null || litter?.Options == null || litter.Options.Count < CatLitter.Count) return false;
            SetPaused(true);
            int mask = Camera.cullingMask;
            Camera.cullingMask = 0;
            CatPickBooth booth = _booth = CatPickBooth.Create(litter.Options, _pets.Config.Evolution);
            GardenUi.ShowCatPick(new GardenUi.CatPick
            {
                Title = title, Lead = lead, Options = litter.Options, Tile = booth.Tile, Big = () => booth.Big,
                Framed = booth.SetAspect, Focus = booth.Focus, Turn = booth.Turn,
                Chosen = i =>
                {
                    bool starter = _pets.IsChoosing;
                    _pets.ChooseFromLitter(i);
                    if (starter) _s.Get<PetBrain>().Reset();   // bé khác hẳn: bỏ việc bé tạm đang làm
                    Destroy(booth.gameObject);
                    _booth = null;
                    Camera.cullingMask = mask;
                    SetPaused(false);
                    chosen?.Invoke();
                },
            });
            return true;
        }

        /// <summary>Lời dẫn màn chọn cho trứng: nhắc nét thừa hưởng từ bé cũ (gene chưa hiện trên model thì chỉ nhắc tên bé).</summary>
        private static string EggLead(EggData egg)
        {
            string trait = CatWords.Trait(egg.Trait), parent = string.IsNullOrEmpty(egg.ParentName) ? "bé trước" : egg.ParentName;
            return trait != null ? "Trong trứng là bé nào?\nCả 4 bé đều mang gene " + trait + " của " + parent + "." : "Trong trứng là bé nào?\nBạn chọn bé hợp ý mình nhé.";
        }

        /// <summary>Chạm trứng: chưa tới lúc thì trứng chỉ nhúc nhích; tới lúc thì chọn 1 trong 4 mẫu, rồi nở + hỏi tên.</summary>
        private void OnEggTapped(EggView egg)
        {
            if (egg != null && egg == _opening)
            {
                OnOpeningTapped();
                return;
            }
            if (egg != _egg || egg.IsHatching) return;
            if (_pets.EggNeedsChoice && PickCat("Chọn bé mèo mới", EggLead(_pets.Egg), () =>
                {
                    if (_egg != null) Destroy(_egg.gameObject);   // vỏ trứng đổi sang màu lông của bé vừa chọn
                    _egg = null;
                    ShowEgg();
                    if (_egg == null) return;
                    _camCtl.SetFollow(_egg.transform);
                    OnEggTapped(_egg);
                })) return;
            egg.Tap(() => GardenUi.AskName("Trứng nở rồi! Đặt tên cho bé nhé", name =>
            {
                if (_pets.HatchEgg(name) == null) _log.Warn("[PawAI] Trứng chưa nở được (chưa tới lúc?)");
            }));
        }

        /// <summary>Có thú mới: nếu vườn đang không có thú (vừa nở từ trứng) thì thả thú ra ở chỗ quả trứng.</summary>
        private void OnPetCreated(PetCreated e)
        {
            if (Pet != null) return;   // đã có thú: PetController tự dựng lại hình (công cụ test "Thú mới")
            Vector3 at = _egg != null ? _egg.transform.position : _layout.Get(ZoneType.Bed).Center.ToGarden();
            if (_egg != null && !_egg.IsHatching) Destroy(_egg.gameObject);
            _egg = null;
            _s.Get<PetBrain>().Reset();
            SpawnPet(at);
            HookSelfPlay();
            _router.SetPet(Pet);
            _camCtl.SetFollow(Pet.transform);
            Pet.Avatar.PlayHop();
        }

        /// <summary>Đèn mặt trời + ánh sáng môi trường + sương (giá trị buổi trưa; DayNightView đổi theo giờ ngay sau đó).</summary>
        private static Light SetupLighting()
        {
            Light sun = null;
            foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null)
            {
                sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            DayLight noon = DayCycle.Sample(12f, new DayCycleConfig());   // DayNightView chỉnh lại theo giờ ngay sau đó
            Color C(Rgb c) => new Color(c.R, c.G, c.B);
            sun.transform.rotation = Quaternion.Euler(noon.SunPitch, noon.SunYaw, 0f);
            sun.color = C(noon.SunColor);
            sun.intensity = noon.SunIntensity;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = noon.ShadowStrength;

            // ánh sáng môi trường 3 tầng (trời / chân trời / đất) cho bóng mềm
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = C(noon.AmbientSky);
            RenderSettings.ambientEquatorColor = C(noon.AmbientEquator);
            RenderSettings.ambientGroundColor = C(noon.AmbientGround);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = C(noon.Fog);
            RenderSettings.fogStartDistance = 28f;
            RenderSettings.fogEndDistance = 70f;
            return sun;
        }

        private static Camera SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
            }
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 120f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.78f, 0.88f, 0.94f);
            if (FindAnyObjectByType<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();   // nghe tiếng thú kêu
            return cam;
        }

        private ColorAdjustments SetupPostFx(Camera cam)
        {
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var vol = gameObject.AddComponent<Volume>();
            vol.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            Bloom bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(GardenBloom);
            _bloom = bloom;
            bloom.threshold.Override(1.05f);
            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(8f);
            color.postExposure.Override(0.1f);
            Tonemapping tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.18f);
            vol.sharedProfile = profile;
            return color;
        }

        /// <summary>Nướng NavMesh lúc chạy từ collider: mặt đất đi được, nhóm Obstacles không đi được.</summary>
        private void BakeNavMesh(GardenBuildResult built, GardenLayout layout)
        {
            _navSettings = NavMesh.GetSettingsByID(0);
            _navSettings.agentRadius = 0.3f;
            _navSettings.agentHeight = 1f;
            _navSettings.agentClimb = 0.25f;
            _navSettings.agentSlope = 35f;
            NVec2 size = layout.Max - layout.Min, c = (layout.Min + layout.Max) * 0.5f;
            _navBounds = new Bounds(new Vector3(c.X, 0.6f, c.Y), new Vector3(size.X + 2f, 4.4f, size.Y + 2f));   // đáy hồ −1,5 m … đồi tưởng niệm +1,1 m
            _navData = NavMeshBuilder.BuildNavMeshData(_navSettings, NavSources(built), _navBounds, Vector3.zero, Quaternion.identity);
            _navMesh = NavMesh.AddNavMeshData(_navData);
        }

        /// <summary>Có vật cản mới (đồ trang trí vừa mua): nướng lại ngay trên dữ liệu cũ, thú không bị rơi khỏi NavMesh.</summary>
        private void RebakeNavMesh()
        {
            if (_navData == null || _built == null) return;
            if (!NavMeshBuilder.UpdateNavMeshData(_navData, _navSettings, NavSources(_built), _navBounds))
                _log.Warn("[PawAI] Nướng lại NavMesh không được — thú có thể đi xuyên đồ trang trí mới");
        }

        private static List<NavMeshBuildSource> NavSources(GardenBuildResult built)
        {
            var sources = new List<NavMeshBuildSource>();
            var markups = new List<NavMeshBuildMarkup>
            {
                new NavMeshBuildMarkup { root = built.Obstacles, overrideArea = true, area = 1 },   // 1 = Not Walkable
            };
            NavMeshBuilder.CollectSources(built.Root, ~(1 << GardenBuilder.TapOnlyLayer), NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);
            if (built.Scenery != null && built.Scenery.PondPlug != null)   // Phase 21: lòng hồ không đi được — bé chỉ xuống nước khi tắm (kịch bản tắm dẫn đi)
                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Mesh, sourceObject = built.Scenery.PondPlug, transform = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one), area = 1,
                });
            return sources;
        }

        private void OnDestroy()
        {
            foreach (IDisposable d in _subs) d.Dispose();
            _subs.Clear();
            if (_navMesh.valid) _navMesh.Remove();
        }
    }
}
