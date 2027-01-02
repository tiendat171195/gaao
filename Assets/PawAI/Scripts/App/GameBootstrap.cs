using System;
using System.IO;
using PawAI.Core;
using PawAI.Economy;
using PawAI.Garden;
using PawAI.Garden.View;
using PawAI.Online;
using PawAI.Pet;
using UnityEngine;

namespace PawAI.App
{
    /// <summary>
    /// Composition root: nơi DUY NHẤT tạo và nối các Service.
    /// Tự chạy khi bấm Play ở bất kỳ scene nào (không cần kéo thả gì vào scene).
    /// MonoBehaviour này chỉ nối dây + chuyển vòng đời Unity thành lệnh gọi Service, không chứa luật game.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        /// <summary>Kho service cho View (Phase 1.2+) lấy ra dùng.</summary>
        public static ServiceLocator Services { get; private set; }

        private PetService _pets;
        private INetworkManager _net;
        private OnlineService _online;
        private SocialService _social;   // bạn bè (GDD G103)
        private TipService _tips;
        private TutorialService _tutorial;
        private MobileNotificationScheduler _notifyOs;
        private NotificationService _notifications;
        private MobilePushTokens _pushTokens;
        private VisitPush _visitPush;   // báo về máy khi có bạn xin qua chơi (GDD G117)
        private BrainService _brain;
        private InstinctService _instinct;
        private ThoughtService _thoughts;
        private RitualService _rituals;
        private AwayLife _away;
        private PaymentService _payments;
        private MindHost _mindHost;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private MockAdService _mockAds;   // chỉ bản Dev / Editor có quảng cáo giả lập
        public const string RealStoreKey = "PawAI.Dev.RealStore";   // bản Dev: 1 = dùng cửa hàng thật (sandbox) thay cửa hàng giả
#endif
        private float _tickTimer;
        private SeasonService _seasons;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (FindAnyObjectByType<GameBootstrap>() != null) return;
            new GameObject("PawAI_Game").AddComponent<GameBootstrap>();
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;   // điện thoại mặc định chỉ 30 khung hình / giây: vuốt + hoạt cảnh sẽ giật
            Screen.sleepTimeout = SleepTimeout.NeverSleep;   // Dat 13/12: đang chơi thì màn hình không tự tắt (ẩn app thì trả lại máy)
            var log = new UnityLog();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            DevReset.RunIfAsked();   // vừa bấm "Xóa hết" ở bảng DEV: dọn sạch TRƯỚC khi có service nào đọc file
            // công tắc vườn 3D + "tính năng gác lại" đã đổi trong bảng DEV ở lần chơi trước (Phase 21.6). Đọc TRƯỚC khi tạo
            // service: quà bóng, nhiệm vụ ngày, hướng dẫn... quyết định theo Features lúc tạo.
            GardenDevPrefs.Load();
#endif
            var cfg = GameConfig.CreateDefault();
            cfg.Evolution.UltimateNeedsSkills = false;   // 13/12 bỏ đòi chiêu khi ẩn sân tập; 16/12 sân tập bật lại nhưng luật tiến hóa giữ nguyên
            var serializer = new NewtonsoftSerializer();
            var save = new JsonFileSaveService(Path.Combine(Application.persistentDataPath, "save"), serializer);
            // vừa nhập mã chuyển máy ở lần mở trước: thay file game bằng bản tải về TRƯỚC khi đọc thú
            if (OnlineService.ApplyPendingRestore(save)) Debug.Log("[PawAI] Đã nhận dữ liệu từ mã chuyển máy");
            AccountData account = OnlineService.LoadAccount(save);
            // giờ theo máy chủ (Phase 4.1): chưa nối được thì giờ máy + độ lệch đo lần trước
            var clock = new ServerClock(new SystemTimeProvider(), account.ClockOffsetSeconds);
            var time = new DebugTimeProvider(clock);
            var rng = new SeededRandom((ulong)DateTime.UtcNow.Ticks);
            var bus = new EventBus();
            _pets = new PetService(time, rng, save, bus, cfg, log);

            Services = new ServiceLocator();
            Services.Register<ILog>(log);
            Services.Register<ITimeProvider>(time);
            Services.Register(time);            // DebugTimeProvider: để Debug overlay tua giờ (Phase 1.3)
            Services.Register(clock);
            Services.Register(cfg);
            Services.Register<ISaveService>(save);
            Services.Register<IRandom>(rng);
            Services.Register(bus);
            Services.Register(_pets);

            // Sức khỏe + tiến hóa tạo TRƯỚC khi nạp file lưu: EvolutionService tự gắn stepper vào PetService, nên lần tính bù
            // thời gian tắt app (LoadOrCreate → Simulate) cũng cộng giờ lớn / điểm chăm / Lifestyle. Tạo sau thì khoảng tắt app
            // chỉ tính nhu cầu + sức khỏe, bé không lớn khi app bị tắt hẳn (soát Phase 1, 12/12/2026).
            var health = new HealthService(_pets, time, cfg);
            Services.Register(health);
            // Ngày game đổi lúc 6 giờ sáng GMT+7 (GDD G92): mọi giới hạn thưởng "mỗi ngày" dùng chung lịch này. Nhật ký, trời, thói quen vẫn theo giờ máy.
            // Bản Dev tua giờ rồi mở lại app thì về đúng ngày luôn, bản phát hành phải có giờ máy chủ (hoặc tối đa 3 lần khi không mạng)
            var calendar = new GameCalendar(_pets, time, () => clock.Synced || Debug.isDebugBuild);
            Services.Register(calendar);
            var evo = new EvolutionService(_pets, health, time, bus, cfg) { DayClock = calendar.Clock };   // tự gắn vào PetService (chạy mỗi bước thời gian)
            Services.Register(evo);

            // Nếp sống của bé lúc bạn không mở game (2/1, GDD G107): phải có trước khi nạp file, vì nạp file là tính bù luôn khoảng vắng. Cần biết: việc vườn
            // đã nhờ (vườn rau), trời mưa. Tin báo của các việc bé làm xong thì giữ lại tới khi mọi nơi sẵn sàng (_away.Open ở dưới).
            var gardenCfg = new GardenConfig();
            var layout = GardenLayout.CreateDefault();
            var care = new CareActionService(_pets, health, evo, gardenCfg, time, bus, log);
            var farm = new FarmService(_pets, care, time, bus, null, null, log);   // vườn rau: gieo, tưới, hái, bé ăn quả (Phase 10.2)
            var settings = new SettingsService(save, bus);
            var dayCycle = new DayCycle(() => time.UtcNow.ToLocalTime()) { Enabled = settings.DayNightOn };
            // mùa của trời đất do máy chủ định (G112): lịch nhớ từ lần nối trước, đổi cả vườn lẫn đường dạo
            var seasons = new SeasonService(time, bus);
            seasons.Receive(account.Seasons);
            Services.Register(seasons);
            _seasons = seasons;
            var weather = new WeatherService(time, null, () => _pets.Daily?.Salt ?? 0U, bus, null, _pets, log) { Farm = farm, Season = seasons.At };
            _away = new AwayLife(layout, gardenCfg)
            {
                Farm = farm,
                Raining = utc =>
                {
                    DateTime local = utc.ToLocalTime();
                    return weather.At((float)local.TimeOfDay.TotalHours, weather.DayOf(local.Date)).Raining;
                },
                AtHome = () => !SceneFlow.InFight && settings.TutorialDone,   // đi săn / dạo / đấu thì bé đi cùng bạn; đang hướng dẫn đầu game thì để nguyên từng bước
            };
            _pets.AwayLife = _away;
            Services.Register(_away);

            _pets.LoadOrCreate("Kem", offerChoice: true);   // người mới: chọn 1 trong 4 mẫu mèo (SceneFlow.PickStarter)
            LogPet(time);

            // Vườn (Phase 1.2): luật chăm sóc + "bộ não" thú đều là C# thuần
            var brain = new PetBrain(layout, gardenCfg, new SeededRandom(rng.NextUInt()), _pets, care);
            Services.Register(gardenCfg);
            Services.Register(layout);
            Services.Register(care);
            Services.Register(brain);

            // Biểu cảm (Phase 1.3): đói / bẩn / buồn ngủ / ngủ thể hiện bằng hình, vẫn là C# thuần
            var exprCfg = new ExpressionConfig();
            Services.Register(exprCfg);
            Services.Register(new PetExpressionService(_pets, brain, exprCfg, new SeededRandom(rng.NextUInt())));

            // Kinh tế (Phase 5.1): ví Coin + quảng cáo tự nguyện (5 lần / ngày) + quầy hàng, vẫn là C# thuần.
            // Editor / bản Dev: quảng cáo giả lập. Bản phát hành: chưa có SDK quảng cáo thật thì không có quảng cáo
            // (gắn SDK thật = thay NoAdService bằng 1 lớp IAdService mới, không đổi luật kinh tế).
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _mockAds = new MockAdService(cfg.Economy.MockAdSeconds);
            IAdService ads = _mockAds;
#else
            IAdService ads = new NoAdService();
#endif
            var economy = new EconomyService(_pets, ads, time, bus, cfg, log, calendar.Clock);
            Services.Register(ads);
            Services.Register(economy);
            Services.Register<ICoinWallet>(economy);   // màn đấu cộng Coin khi thắng Bot qua interface này
            var gems = new GemWallet(_pets, bus, log);   // tiền tệ mua bằng tiền thật (GDD G90): đá chọn hệ, thẻ VIP
            Services.Register(gems);
            Services.Register<IGemWallet>(gems);
            var shop = new ShopService(_pets, health, economy, time, bus, cfg, log, calendar.Clock);   // quầy hàng làm lại 18/12: mua vào túi đồ
            Services.Register(shop);
            var cosmetics = new CosmeticsService(_pets, economy, bus, cfg, log);   // phụ kiện + trang trí (Phase 5.2)
            Services.Register(cosmetics);
            cosmetics.GrantStarterToy();   // quầy không bán đồ chơi vườn (Features.DurableGoods tắt) → tặng sẵn trái bóng
            var rank = new RankService(_pets, time, bus, cfg, economy, log) { DayClock = calendar.Clock };   // rank Elo + mùa giải (Phase 4.3)
            Services.Register(rank);
            var adventure = new PawAI.Battle.AdventureService(_pets, evo, health, economy, bus);   // Thám hiểm (Phase 7.2)
            Services.Register(adventure);
            Services.Register(new PawAI.Battle.TowerService(_pets, evo, health, economy, bus) { MyKit = () => adventure.DuelKit });   // Leo tháp (G53): tiến độ 100 tầng
            var play = new PlayService(_pets, health, evo, time, bus);   // đồ chơi + trò chơi trong vườn (Phase 8.3)
            Services.Register(play);
            farm.Wallet = economy;   // mua hạt
            Services.Register(farm);
            adventure.Seeds = farm;   // săn quái rơi hạt giống vào vườn rau (Phase 10.3)
            // Phase 12 — cho người thích chăm bé hơn đánh nhau: tình thân + món khoái, dạy trò, sổ kỷ niệm, đi dạo (đều C# thuần)
            var bond = new BondService(_pets, health, time, bus, economy, farm, calendar.Clock, log);
            Services.Register(bond);
            var tricks = new TrickService(_pets, health, time, bus, new SeededRandom(rng.NextUInt()), null, calendar.Clock, log);
            Services.Register(tricks);
            Services.Register(new MemoryService(_pets, time, bus, economy, null, log));
            Services.Register(new PhotoMoments(_pets, bus));   // lúc đáng chụp ảnh bé (Phase 15.4): bia mộ + album có ảnh của bé
            var walks = new WalkService(_pets, evo, health, time, bus, null, null, log) { DayClock = calendar.Clock };   // dạo cùng bé (làm lại từ đầu): không Coin, không thua
            Services.Register(walks);
            // Album ảnh nuôi bé (GDD G83): ảnh chụp màn hình, nút chụp lúc đi dạo, bưu thiếp, mốc lớn. File riêng nên bé mất vẫn còn ảnh
            var album = new AlbumService(Application.persistentDataPath, save, _pets, time, log);
            int old = album.ImportOld(walks.Data?.Postcards, PawAI.Walk.View.WalkPhotoStore.Folder(_pets.Current?.Id), PhotoStore.Folder);
            if (old > 0) Debug.Log("[PawAI] Đã gom " + old + " ảnh có từ trước vào album");
            Services.Register(album);
            album.Kept = p => bus.Publish(new PhotoKept());
            AlbumCamera.Create(gameObject, album, () => SceneFlow.AtGarden || SceneFlow.Walking);
            var daily = new DailyService(_pets, time, bus, economy, layout, toLocal: calendar.Clock, log: log);   // điểm danh + kho báu (Phase 7.3)
            Services.Register(daily);
            var mail = new NoticeService(_pets, time, bus);   // hòm thư chứa thông báo thật (GDD G93)
            Services.Register(mail);
            bus.Subscribe<RankChanged>(e =>
            {
                if (!e.NewSeason || _pets.Rank == null || _pets.Rank.LastSeasonTier == RankTier.None) return;
                mail.Post("rank" + _pets.Rank.Season, "Mùa đấu 1vs1 mới", "Mùa trước bạn kết thúc ở bậc " + SceneFlow.TierName(_pets.Rank.LastSeasonTier) + ". Elo mùa này bắt đầu từ " + e.EloAfter + ". Chúc bạn và bé leo hạng vui!");
            });
            // Battle pass (GDD G92): mùa theo tháng, nhiệm vụ kiếm điểm, VIP mua bằng Ngọc
            var pass = new PassService(_pets, calendar, time, bus, economy, shop, gems, mail, log)
            {
                CanDo = k =>
                {
                    switch (k)
                    {
                        case QuestKind.Play: return _pets.Cosmetics != null && _pets.Cosmetics.Toys.Contains(ToyKind.Ball);
                        case QuestKind.Workout: return Features.TrainingGround;
                        case QuestKind.Fight: return Features.Pvp || Features.Tower;
                        case QuestKind.Walk: return Features.Walks;
                        case QuestKind.Water:   // có ít nhất 2 luống đang trồng
                        {
                            int planted = 0;
                            for (int i = 0; i < farm.PlotCount; i++)
                                if (farm.Plot(i)?.Planted == true) planted++;
                            return planted >= 2;
                        }
                        default: return true;
                    }
                },
            };
            Services.Register(pass);
            // Phase 23 — nhịp lớn mấy ngày đầu: việc tốt cộng phút lớn (trần 8 giờ / ngày) + quà mỗi lần lớn
            Services.Register(new GrowthService(evo, bus, cfg, economy, farm, cosmetics, log));
            // Phase 13 — đời sống của bé: bếp nhỏ, thời tiết theo ngày, mong muốn, nhật ký, bé nói chuyện (đều C# thuần)
            var kitchen = new KitchenService(_pets, care, evo, bus, null, log);
            Services.Register(kitchen);
            Services.Register(weather);
            walks.Weather = () => weather.Now;   // đi dạo: khoảnh khắc + bưu thiếp theo trời của vườn
            walks.Season = () => weather.SeasonNow;
            walks.DaySalt = () => _pets.Daily?.Salt ?? 0U;
            var wishes = new WishService(_pets, health, time, bus, new SeededRandom(rng.NextUInt()), economy, null, calendar.Clock, log)
            {
                CanWalk = () => Features.Walks && walks.CanStart(out _),   // Phase 1: 3 tính năng dưới đang gác (Features)
                CanTrick = () => Features.Tricks,
                TreasureLeft = () => daily.DigsLeft > 0,
                DishReady = () => Features.Kitchen && (kitchen.BoxTotal > 0 || kitchen.CanCookAny),
            };
            Services.Register(wishes);
            Func<string, string> weatherOf = day => DateTime.TryParseExact(day, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                                                                           System.Globalization.DateTimeStyles.None, out DateTime d)
                                                        ? WeatherService.Name(weather.DayOf(d).Kind) : null;
            var diary = new DiaryService(_pets, time, bus, null, log) { WeatherOf = weatherOf };
            Services.Register(diary);
            var chatter = new ChatterService(_pets, health, new SeededRandom(rng.NextUInt()))
            {
                Hour = () => time.UtcNow.ToLocalTime().Hour,
                BondLevel = () => bond.Level,
                Wish = () => wishes.Current,
                Weather = () => weather.Now,
            };
            Services.Register(chatter);
            // Máy chủ riêng (Phase 4): có địa chỉ máy chủ thì tài khoản khách + giờ + sao lưu + PvP qua máy chủ
            // (máy chủ ghép người thật trước, vắng người thì thả người chơi ảo, tự tính Elo).
            // Không có địa chỉ: mạng giả lập trên máy như trước (người chơi ảo, Elo tính trên máy).
            string url = ServerUrl.Resolve(account);
            if (url != null)
            {
                var api = new ServerApi(url, new UnityHttpTransport());
                _online = new OnlineService(api, save, serializer, _pets, rank, clock, bus, log) { Mail = mail, Seasons = seasons, DevBuild = Debug.isDebugBuild };
                Services.Register(_online);
                gems.Connected = () => _online.Connected;   // Ngọc mua bằng tiền thật: chỉ tiêu lúc máy chủ ghi được ngay (GDD G105)
                bus.Subscribe<GemsChanged>(e => { if (e.Delta < 0) _online.UploadIfChanged(); });
                var serverNet = new ServerNetworkManager(api.PvpUrl, () => _online.Account.Token, time, cfg, null, log, Application.version);
                Services.Register(serverNet);
                _net = serverNet;
                if (Features.Friends)
                {
                    serverNet.KeepOnline = true;   // bạn bè thấy mình đang chơi, tin nhắn + lời khiêu chiến tới ngay
                    // bạn thật đứng trước, hàng xóm của game theo sau cho đỡ vắng (GDD G114)
                    _social = new SocialService(new MixedFriends(new ServerFriends(api, serverNet, () => _online.State == OnlineState.Online),
                                                                 new LocalFriends(save, time, new SeededRandom(rng.NextUInt()), cfg, SceneFlow.MyFriendPet)));
                }
                _online.Start();
                Debug.Log("[PawAI] Máy chủ: " + url);
            }
            else
            {
                _net = new LocalNetworkManager(time, new SeededRandom(rng.NextUInt()), cfg);
                if (Features.Friends) _social = new SocialService(new LocalFriends(save, time, new SeededRandom(rng.NextUInt()), cfg, SceneFlow.MyFriendPet));
                Debug.Log("[PawAI] Chưa cấu hình máy chủ: chơi offline, PvP với người chơi ảo trên máy");
            }
            Services.Register(_net);
            if (_social != null)
            {
                _social.MyPet = SceneFlow.MyFriendPet;
                Services.Register(_social);
            }
            _payments = CreatePayments(save, gems, bus, log);   // mua Ngọc Mắt Mèo bằng tiền thật (GDD G90)
            Services.Register(_payments);
            gameObject.AddComponent<FrameGuard>();       // máy tụt khung hình thì tự giảm độ nét cảnh 3D
            gameObject.AddComponent<UiSounds>().Init(bus);   // tiếng "ting" khi nhận / tiêu Coin

            // Cài đặt ở hòm thư: lưu file riêng của máy này. Tiếng và nhạc nền bật / tắt riêng (Phase 8.1).
            Services.Register(settings);
            PawAI.Core.Unity.Sfx.SoundOn = settings.SoundOn;
            PawAI.Core.Unity.Sfx.MusicOn = settings.MusicOn;
            PawAI.Core.Unity.Sfx.Prewarm();   // tạo sẵn nhạc + tiếng ở luồng nền

            // Ngày / đêm theo giờ máy (Phase 10.1): giờ của game (bảng DEV tua giờ thì trời đổi theo) đổi ra giờ trên máy.
            // Đêm bé buồn ngủ sớm hơn + ngủ một mạch tới sáng; tắt ở hòm thư thì vườn luôn sáng như buổi trưa.
            Services.Register(dayCycle);
            brain.Bedtime = () => dayCycle.IsBedtime;
            walks.Hour = () => dayCycle.Hour;   // đi dạo: trời / khoảnh khắc theo đúng giờ của vườn
            bus.Subscribe<SettingsChanged>(e =>
            {
                PawAI.Core.Unity.Sfx.SoundOn = e.Settings.SoundOn;
                PawAI.Core.Unity.Sfx.MusicOn = e.Settings.MusicOn;
                dayCycle.Enabled = e.Settings.DayNightOn;
            });

            // Bộ não riêng của bé (Phase 14): tính nết đổi theo cách bạn nuôi, nhớ thói quen của bạn, kỷ niệm, học cách bạn đánh
            // (C# thuần). Đã tải LLM nhỏ ở hòm thư thì bé nghĩ bằng AI chạy ngay trên máy (không gửi gì lên mạng): viết lại nhật ký
            // bằng lời của mình, nghĩ sẵn câu nói, nghĩ chiến thuật lúc tự đánh. Chưa có model: bé dùng bộ não cục bộ như thường.
            _mindHost = new MindHost(settings);
            Services.Register(_mindHost);
            _mindHost.DownloadFinished += (ok, error) =>
            {
                string pet = _pets.HasPet ? _pets.Current.Name : "Bé";
                if (SceneFlow.AtGarden && !GardenUi.IsOpen)
                    GardenUi.Toast(ok ? "Tải xong bộ não AI! " + pet + " bắt đầu tự nghĩ" : "Tải bộ não AI chưa xong: " + error, 3.5f);
                Debug.Log("[PawAI] Tải model " + (ok ? "xong" : "lỗi: " + error));
            };
            _brain = new BrainService(_pets, time, bus, null, null, log)
            {
                Mind = _mindHost.Mind,
                Diary = diary,
                Stage = () => (int)evo.Stage,
                Element = () => (int)PawAI.Battle.BattleSession.KitOf(evo).Element,
                BondLevel = () => bond.Level,
                Likes = () =>
                {
                    var likes = Likes(bond);
                    if (_instinct != null) likes.AddRange(_instinct.FavoriteLikes());   // Brain thêm 3: chỗ + trò bé tự chọn
                    return likes;
                },
                WeatherOf = weatherOf,
            };
            Services.Register(_brain);
            Services.Register<IPlanSource>(_brain);   // màn đấu xin chiến thuật bé tự đánh qua interface này
            // Phase 20.5: tập tính vườn theo loài + bé tự khoe kỹ năng của dạng Loài × Hệ (theo tính nết bộ não, giờ, trời)
            var toilet = new ToiletService(_pets, time, bus);   // vườn 16/12: bé đi vệ sinh, tập ra góc cát, bạn dọn / cào cát
            Services.Register(toilet);
            var meals = new MealService(_pets, care, time, bus) { Heat = () => weather.SunHeatNow, Pantry = Features.Shop ? shop : null };   // 18/12: món khay lấy từ túi đồ (quầy tắt: khay miễn phí như cũ)   // Dat 16/12: bữa ăn từ từ, menu, khát nước
            Services.Register(meals);
            Services.Register(new HabitService(_pets)
            {
                Learned = k => _instinct?.HabitPull(k) ?? 0f,   // vườn 16/12: việc vườn bé quen làm giờ này thì hay tự làm
                Chores = new GardenChores(farm, _pets)   // vườn 16/12: bé tự tưới rau (lá sen), bắt sâu, đi vệ sinh
                {
                    Learned = k => _instinct?.HabitPull(k) ?? 0f,
                    Raining = () => weather.Now.Raining,
                    NeedsToilet = () => SceneFlow.AtGarden && toilet.Urgent,
                    NeedsDrink = () => SceneFlow.AtGarden && meals.Thirsty,   // khát: ra bờ hồ uống nước
                },
                Kit = () => PawAI.Battle.BattleSession.KitOf(evo),
                Hour = () =>
                {
                    DateTime local = time.UtcNow.ToLocalTime();
                    return local.Hour + local.Minute / 60f;
                },
                Rainy = () => weather.Now.Raining,
            });
            // Điều bé mong nhất hôm nay (Phase 14.5): mỗi sáng bé tự chọn trong những việc làm được hôm nay (có AI thì AI chọn + nói
            // vì sao), luật thực hiện: mong muốn đầu tiên trong ngày là nó, bé hay đòi nó hơn; mong chơi bóng thì bé hay tự đẩy bóng chơi.
            _brain.IntentOptions = () => wishes.DayOptions();
            _brain.RainyDay = () => weather.Today.Rainy;
            _brain.RainingNow = () => weather.Now.Raining;   // Phase 27: bé nhớ 7 ngày qua trời ra sao
            _brain.SunnyNow = () => weather.SunHeatNow >= 0.55f;
            wishes.Leaning = () => _brain.TodayIntent;
            wishes.BrainTaste = _brain.WishTaste;   // mốc 6: bé đòi gì do não quyết (tính nết, giờ quen của chủ, chủ hay chiều, trời)
            _brain.WishNow = () => wishes.Current;
            play.Favorite = () => _instinct?.FavoriteToy ?? -1;
            play.Eager = () =>
            {
                DayIntent today = _brain.TodayIntent;
                if (today != null && today.Kind == (int)WishKind.Toy && today.Value == (int)ToyKind.Ball) return true;
                if (_instinct != null && FavoriteRules.IsBall(_instinct.FavoriteToy)) return true;   // Brain thêm 3: bé tự mê bóng (từ những lần vui)
                return bond.FavoriteToy == ToyKind.Ball;   // 13/12: bé khoái bóng nhất thì rảnh là tự chơi, không đợi bạn ném
            };
            chatter.BrainLine = cue =>   // câu bé tự nghĩ (LLM nghĩ sẵn); hết câu thì bé chỉ kêu
            {
                MindCue? m = BrainService.CueOf(cue, weather.Now.Raining, time.UtcNow.ToLocalTime().Hour);
                return m.HasValue ? _brain.TakeThought(m.Value) : null;
            };
            _brain.BeginVisit();   // bé đếm giờ bạn hay ghé vườn
            // Phase 22 (G40): lớp phản ứng của bộ não — trí nhớ tạm thời, thích / ghét, thói quen riêng, ra đón bạn, ngóng bữa ăn...
            // Không bao giờ chờ LLM; có LLM thì vài lần / ngày LLM chọn tâm trạng lúc này (nghiêng việc bé làm + bé nói vì sao).
            _instinct = new InstinctService(_pets, time, bus, layout, new SeededRandom(rng.NextUInt()))
            {
                Speak = _brain.Voice,
                Thought = _brain.TakeThought,
                Raining = () => weather.Now.Raining,
                RainAmount = () => weather.Now.Rain01,
                SunHeat = () => weather.SunHeatNow,   // nắng gắt: bé tìm râm / nằm phơi / chạy chơi tùy bộ não
                HasBench = () => brain.BenchStand.HasValue,
                BenchStand = () => brain.BenchStand,
                InGarden = () => SceneFlow.AtGarden,
                MindAvailable = () => _brain.MindReady,
                Expecting = () => _brain.Expecting,   // Phase 27: sắp tới giờ quen của bạn, bé ra chờ sẵn
                CanWalk = () => Features.Walks && walks.CanStart(out _),   // dạo cùng bé: gần giờ hay đi dạo thì ra cổng chờ
                Welcome = () => _brain.Welcome,   // Brain thêm 1: vắng lâu quay lại, bé mừng quýnh / dỗi / rụt rè theo độ tin
                SayMoment = (facts, mood) => _brain.AskSay(facts, mood),
                Lived = evo.AddLived,   // Phase 26: bé sống theo hệ nào (mê nước, rình đêm, phơi nắng...) thì nghiêng hệ đó
            };
            Services.Register(_instinct);
            brain.Instinct = _instinct.Choose;
            brain.Sense = _instinct.Sense;
            brain.ChooseSleep = _instinct.ChooseSleep;   // 25/12 (Dat): bé buồn ngủ thì nằm đâu trong vườn cũng được, bộ não chọn chỗ
            brain.SleepDisturbed = _instinct.SleepDisturbed;
            brain.SleptWell = _instinct.SleptWell;
            _brain.PonderSource = _instinct.PonderRequest;
            _brain.PonderDone = _instinct.PonderDone;
            diary.FeelingsOf = _instinct.FeelingsOf;   // nhật ký kể bé thấy thế nào (LLM viết lại cho dễ thương theo tính cách)
            _instinct.BeginVisit();
            Debug.Log("[PawAI] Bộ não AI của bé: " + _mindHost.Status());

            // G104: mây suy nghĩ — cho bạn thấy bé đang nghĩ gì, vì sao (từ não của chính bé), AI giúp bé phân vân + nói thành lời
            _thoughts = new ThoughtService(_pets, time, bus, _brain, _instinct)
            {
                AtLeisure = () => brain.AtLeisure,
                Hurry = brain.Hurry,
                Hushed = () => !SceneFlow.AtGarden || (_tutorial != null && _tutorial.Active),
            };
            Services.Register(_thoughts);

            // G109: bộ não quyết cả dáng điệu (đi, nhìn bạn, đáp lại khi chạm) + nết riêng bé tự có theo từng giai đoạn (AI chọn)
            brain.Manner = () => _instinct.Manner;
            _rituals = new RitualService(_pets, time, bus, _brain, _instinct, _thoughts)
            {
                AtLeisure = () => brain.AtLeisure,
                Hushed = () => !SceneFlow.AtGarden || (_tutorial != null && _tutorial.Active),
            };
            Services.Register(_rituals);
            _rituals.Arrived();

            // Mẹo hướng dẫn theo tình huống (vườn không có nút nên chỉ cho người mới đúng lúc), mỗi mẹo 1 lần
            _tips = new TipService(settings, _pets, health, evo, exprCfg, bus)
            {
                IsNight = () => dayCycle.IsNight,
                HasWish = () => wishes.Current != null,   // Phase 13: mẹo bong bóng mong muốn + mẹo nấu món
                CanCook = () => Features.Kitchen && kitchen.CanCookAny,
            };
            Services.Register(_tips);

            // Hướng dẫn người mới từng bước (Phase 18): chạy lần đầu vào vườn; trong lúc hướng dẫn thì mẹo lẻ tạm nghỉ
            _tutorial = new TutorialService(settings, _pets, bus, _tips);
            Services.Register(_tutorial);

            // Thông báo nhắc chăm thú (Phase 4.5): ẩn app thì hẹn lịch (đói / buồn ngủ / bẩn / ốm / trứng nở),
            // vào lại app thì xóa. Chơi đủ lâu thì hỏi có bật không, rồi mới xin quyền của máy.
            _notifyOs = new MobileNotificationScheduler();
            _notifications = new NotificationService(settings, _pets, time, cfg, exprCfg, _notifyOs, LocalOffset, null, log)
            {
                CropRipeAt = () => farm.NextRipeUtc,   // "vườn rau có quả chín rồi" (Phase 10.2)
                Life = _away,   // đoán trước đúng nếp bé sẽ sống lúc bạn vắng, kể cả việc vườn bé còn phải làm (GDD G107)
                CropRipeAfter = farm.NextRipeAfter,
                ReadyToAsk = () => _tutorial == null || !_tutorial.Active,   // hỏi sau hướng dẫn, lúc đã thấy bé lớn dần (Phase 23)
            };
            Services.Register(_notifications);
            _notifications.OnForeground();
            if (_online != null && Features.Friends)
            {
                _pushTokens = new MobilePushTokens();
                _visitPush = new VisitPush(_online.Api, _pushTokens)
                {
                    Account = () => _online.Connected ? _online.PlayerId : null,
                    Wanted = () => _notifications.VisitsOn,
                    OffsetMinutes = () => (int)LocalOffset().TotalMinutes,
                };
                Services.Register(_visitPush);
            }
            Debug.Log("[PawAI] Ví: " + economy.Coins + " Coin · quảng cáo còn " + economy.AdsLeftToday + "/" + economy.MaxAdsPerDay + " lượt hôm nay");

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            gameObject.AddComponent<DebugOverlay>();   // công cụ test, không có trong bản phát hành
#endif
            _away.Open();   // mọi nơi đã nghe: báo các việc vườn bé làm xong lúc bạn vắng (nhiệm vụ, kỷ niệm...)
            SettleAway();
            SceneFlow.EnterGarden(Services);
            _payments.Start();   // vào vườn rồi mới nối cửa hàng: đơn cũ chưa giao được báo lại thì có chỗ để báo người chơi
        }

        /// <summary>
        /// Nạp tiền. Bản phát hành: cửa hàng thật + máy chủ riêng kiểm biên lai; thiếu 1 trong 2 thì không bán Ngọc, đá chỉ mua bằng Coin.
        /// Editor / bản Dev: cửa hàng giả (không trừ tiền), bảng DEV đổi sang cửa hàng thật được để thử đơn sandbox. Bản phát hành không có mã của cửa hàng giả.
        /// </summary>
        private PaymentService CreatePayments(ISaveService save, GemWallet gems, EventBus bus, ILog log)
        {
            IStorePlatform store = null;
            IReceiptChecker checker = null;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Application.isEditor || PlayerPrefs.GetInt(RealStoreKey, 0) == 0)
            {
                store = new TestStore(save);
                checker = new TestReceiptChecker();
                Services.Register((TestStore)store);
                Services.Register((TestReceiptChecker)checker);
            }
#endif
            ServerReceiptChecker server = null;
            if (store == null && _online != null && StorePlatforms.Real != null)
            {
                store = StorePlatforms.Real();
                checker = server = new ServerReceiptChecker(_online, bus);
            }
            var pay = new PaymentService(store, checker, _pets, gems, bus, log) { Backup = () => _online?.UploadIfChanged() };
            if (server != null)
                server.Connected = items =>
                {
                    pay.Reconcile(items);
                    pay.RetryNow();
                };
            return pay;
        }

        private void LogPet(ITimeProvider time)
        {
            PetData p = _pets.Current;
            if (p == null)   // thú đã mất (kể cả lúc tắt app), đang chờ trứng nở
            {
                EggData egg = _pets.Egg;
                Debug.Log("[PawAI] Thú đã mất · " + _pets.Memorials.Count + " bia mộ · " +
                          (egg == null ? "không có trứng" : _pets.IsEggReady ? "trứng đã sẵn sàng nở"
                              : "trứng nở sau " + (egg.ReadyAtUtc - time.UtcNow).TotalHours.ToString("0.0") + " giờ"));
                return;
            }
            PetNeeds n = p.Needs;
            Debug.Log($"[PawAI] Thú '{p.Name}' · DNA {_pets.DnaCode} · {p.Dna} · tuổi {p.AgeDays(time.UtcNow):0.00} ngày · " +
                      $"no {n.Satiety:0} / sạch {n.Hygiene:0} / năng lượng {n.Energy:0} / vui {n.Mood:0} · " +
                      $"file lưu: {Application.persistentDataPath}/save");
        }

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _mockAds?.Update(Time.unscaledDeltaTime);   // quảng cáo giả lập chạy theo giờ thật
#endif
            _online?.Update(Time.unscaledDeltaTime);   // tài khoản, giờ máy chủ, sao lưu
            _payments?.Update(Time.unscaledDeltaTime);   // cửa hàng tiền thật: nối lại, hỏi lại đơn đang chờ
            _social?.Update(Time.unscaledDeltaTime);   // bạn bè: danh sách, tin nhắn
            _net?.Update();   // tìm trận / nhịp trận PvP (mạng giả lập: người chơi ảo vào hàng chờ)
            _notifyOs?.Tick();   // chờ người chơi trả lời hộp thoại xin quyền thông báo
            _pushTokens?.Tick();
            _visitPush?.Update(Time.unscaledDeltaTime);
            _mindHost?.Tick(Time.unscaledDeltaTime);   // tải model, nạp model khi bé cần nghĩ, giải phóng khi nghỉ lâu
            SceneFlow.TickHud(Time.unscaledDeltaTime);   // thanh nhỏ trên cùng của vườn (Phase 18)
            if (_notifications != null && SceneFlow.AtGarden && !GardenUi.IsOpen)
            {
                _notifications.Update(Time.unscaledDeltaTime);
                if (_notifications.ShouldAsk) SceneFlow.AskNotifications();   // 1 lần, sau khi chơi một lúc
            }
            if (_tips != null && SceneFlow.AtGarden && !GardenUi.IsOpen && (_tutorial == null || !_tutorial.Active))
            {
                TipId? tip = _tips.Update(Time.unscaledDeltaTime);
                if (tip.HasValue) GardenUi.Tip(_tips.TextNow(tip.Value), _tips.Seconds(tip.Value));
            }
            _tickTimer += Time.unscaledDeltaTime;
            if (_tickTimer < 1f) return;
            _tickTimer = 0f;
            _pets.Tick();
            _seasons?.Update();   // tới ngày máy chủ hẹn thì đổi mùa
            if (SceneFlow.AtGarden) _brain?.Update();   // ở vườn: đến lúc thì nhờ AI ngẫm lại / nghĩ câu nói
        }

        private void OnApplicationPause(bool paused)
        {
            Screen.sleepTimeout = paused ? SleepTimeout.SystemSetting : SleepTimeout.NeverSleep;   // màn hình luôn sáng chỉ lúc đang chơi
            if (_pets == null) return;
            if (paused)
            {
                Left();
                _left = true;
                _online?.OnPause();   // tải file game lên máy chủ (có thể bị tắt hẳn sau đó)
                _notifications?.OnBackground();   // hẹn thông báo nhắc chăm thú
                _pushTokens?.SetPlaying(false);
                _brain?.Interrupt();   // AI đang nghĩ dở: thôi, quay lại thì nghĩ lại
                _mindHost?.OnPause();   // giải phóng model cho nhẹ máy
            }
            else
            {
                _left = false;
                CameBack();
                _online?.OnResume();   // đồng bộ giờ lại / nối lại máy chủ
                if (_social != null && _net is ServerNetworkManager live)
                {
                    live.KeepOnline = true;
                    live.RetryNow();
                    _social.Refresh();
                }
                _payments?.RetryNow();
                _notifications?.OnForeground();   // đang ở trong game: xóa lịch + thông báo đang hiện
                _pushTokens?.SetPlaying(true);
            }
        }

        private void OnApplicationQuit()
        {
            if (_pets == null) return;
            if (!_left) Left();   // đã ẩn app từ trước thì mốc rời đi là lúc đó
            _notifications?.OnBackground();
            _pushTokens?.SetPlaying(false);
        }

        private bool _left;

        /// <summary>Bạn rời app: chốt mốc giờ rời đi. Việc đã nhờ vẫn nằm trong hàng chờ, bé làm dần theo giờ thật (<see cref="AwayLife"/>).</summary>
        private void Left()
        {
            _pets.Tick();
            _brain?.Leave();   // bé nhớ lúc bạn đi (lần sau biết bạn vắng bao lâu)
            _pets.Save();
        }

        /// <summary>Bạn quay lại app (chưa bị tắt hẳn): tính bù khoảng vắng theo nếp sống riêng của bé rồi dựng đúng cảnh lúc này.</summary>
        private void CameBack()
        {
            _pets.TickAway();
            _brain?.BeginVisit();
            _instinct?.BeginVisit();   // bạn quay lại: bé ra đón
            _rituals?.Arrived();
            SceneFlow.CameBack(SettleAway());
        }

        /// <summary>Bé đang ở đâu, làm gì lúc bạn vừa quay lại; nhật ký ghi lại. null = vắng chớp nhoáng, để nguyên cảnh cũ.</summary>
        private AwayScene SettleAway()
        {
            if (_away == null) return null;
            AwayScene scene = _away.Settle(_pets.Current, _instinct != null ? _instinct.ChooseSleep : (Func<System.Numerics.Vector2, SleepSpot>)null, new SeededRandom((ulong)DateTime.UtcNow.Ticks));
            if (scene == null) return null;
            if (_brain != null && _brain.Welcome != WelcomeKind.None) scene.Habit = HabitKind.None;   // vắng lâu: bỏ trò đang chơi, ra đón bạn
            if (Services.TryGet(out DiaryService diary)) diary.CameBack(_away.Story);
            _pets.Save();
            return scene;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Bảng DEV: như thể bạn thoát game `gone` rồi mở lại (không tắt app, không gọi mạng).</summary>
        public void PretendAway(TimeSpan gone)
        {
            if (_pets == null || !_pets.HasPet || _left) return;
            Left();
            Services.Get<DebugTimeProvider>().Advance(gone);
            CameBack();
        }
#endif

        /// <summary>Món khoái / đồ chơi khoái bạn đã phát hiện ra (bé nhắc tới trong câu nói, nhật ký).</summary>
        private static System.Collections.Generic.List<string> Likes(BondService bond)
        {
            var likes = new System.Collections.Generic.List<string>();
            if (bond.FruitKnown) likes.Add("quả " + CropNames.Of(bond.FavoriteFruit));
            if (bond.DishKnown) likes.Add("món " + DishBook.Name(bond.FavoriteDish));
            if (bond.ToyKnown) likes.Add(PawAI.Pet.ToyNames.Of(bond.FavoriteToy));
            return likes;
        }

        /// <summary>Giờ trên máy − UTC (làm tròn phút): tính giờ yên tĩnh 22:00–08:00 của thông báo.</summary>
        private static TimeSpan LocalOffset() => TimeSpan.FromMinutes(Math.Round((DateTime.Now - DateTime.UtcNow).TotalMinutes));
    }

    /// <summary>Ghi log ra Console của Unity.</summary>
    public sealed class UnityLog : ILog
    {
        public void Info(string message) => Debug.Log(message);
        public void Warn(string message) => Debug.LogWarning(message);
        public void Error(string message) => Debug.LogError(message);
    }
}
