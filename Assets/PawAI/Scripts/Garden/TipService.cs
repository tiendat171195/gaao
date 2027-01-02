using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Các mẹo hướng dẫn (vườn không có nút nên người mới cần được chỉ đúng lúc).</summary>
    public enum TipId { Move = 0, Pet = 1, Lead = 2, Feed = 3, Bathe = 4, Sleep = 5, Sick = 6, Shop = 7, Training = 8, Arena = 9, Adventure = 10, Dig = 11, Daily = 12, Camera = 13, Night = 14, Farm = 15, Book = 16, Walk = 17, Wish = 18, Kitchen = 19, Thought = 20 }

    public sealed class TipConfig
    {
        /// <summary>Vào vườn bấy nhiêu giây thì hiện mẹo đầu tiên.</summary>
        public float FirstTipAfterSeconds = 2.5f;

        /// <summary>2 mẹo cách nhau tối thiểu bấy nhiêu giây.</summary>
        public float MinGapSeconds = 25f;

        /// <summary>Chuỗi mở đầu (chạm đất → vuốt ve → dắt): chưa làm theo thì chờ bấy nhiêu giây mới hiện mẹo kế.</summary>
        public float IntroWaitSeconds = 40f;

        /// <summary>Chơi bấy nhiêu giây thì chỉ cách chỉnh camera (zoom / xoay / đổi góc bằng 2 ngón, Phase 9.1).</summary>
        public float CameraAfterSeconds = 70f;

        /// <summary>Đang đêm (Phase 10.1) và đã chơi bấy nhiêu giây thì giới thiệu ban đêm trong vườn.</summary>
        public float NightAfterSeconds = 15f;

        /// <summary>Chơi bấy nhiêu giây thì giới thiệu quầy hàng / sân tập / đấu trường.</summary>
        public float DigAfterSeconds = 100f;

        /// <summary>Chơi bấy nhiêu giây thì giới thiệu vườn rau (Phase 10.2).</summary>
        public float FarmAfterSeconds = 125f;

        /// <summary>Chơi bấy nhiêu giây thì giới thiệu sổ tay của bé / đi dạo cùng bé (Phase 12).</summary>
        public float BookAfterSeconds = 140f;
        public float WalkAfterSeconds = 195f;
        public float ShopAfterSeconds = 150f;
        public float DailyAfterSeconds = 220f;
        public float TrainingAfterSeconds = 300f;
        public float AdventureAfterSeconds = 390f;
        public float ArenaAfterSeconds = 480f;

        /// <summary>
        /// Bé ốm: bong bóng chỉ cách chữa hiện ngay lúc bé ốm (không chờ mẹo khác) và nhắc lại mỗi bấy nhiêu giây chơi tới khi bé bắt đầu
        /// khỏi (Dat 12/12: mẹo dạng bong bóng, cách chữa bệnh trước). Đang khỏi dần thì nhắc thưa hơn (SickRecoveringRepeatSeconds).
        /// </summary>
        public float SickRepeatSeconds = 150f;
        public float SickRecoveringRepeatSeconds = 600f;

        /// <summary>Bong bóng mẹo hiện bấy nhiêu giây (mẹo chữa bệnh dài hơn vì có nhiều bước).</summary>
        public float TipSeconds = 7f;
        public float SickTipSeconds = 12f;

        /// <summary>Vắng từ bấy nhiêu giờ trở lên thì vào game có dòng "trong lúc bạn vắng".</summary>
        public float WelcomeBackHours = 1f;

        /// <summary>Có sổ "lúc bạn vắng" (GDD G107): vắng từ bấy nhiêu phút là kể bé đã làm gì; bé vừa làm xong việc bạn nhờ thì kể sớm hơn.</summary>
        public float AwayStoryMinutes = 5f, AwayJobMinutes = 1f;
    }

    /// <summary>
    /// Mẹo hướng dẫn theo tình huống (C# thuần). Mỗi mẹo hiện đúng 1 lần (lưu ở cài đặt của máy).
    /// Người chơi tự làm trước thì mẹo đó bỏ qua luôn.
    ///  * Mở đầu theo thứ tự: chạm đất → chạm thú (vuốt ve) → kéo thú (dắt).
    ///  * Theo tình huống: đói, bẩn, buồn ngủ, ốm (ốm được ưu tiên).
    ///  * Khám phá theo thời gian chơi: quầy hàng, sân tập, đấu trường.
    /// View gọi <see cref="Update"/> khi đang ở vườn và không có thẻ nào mở; báo việc người chơi đã làm qua <see cref="Done"/>.
    /// </summary>
    public sealed class TipService : IDisposable
    {
        private readonly SettingsService _settings;
        private readonly PetService _pets;
        private readonly HealthService _health;
        private readonly EvolutionService _evo;
        private readonly ExpressionConfig _expr;
        private readonly TipConfig _cfg;
        private readonly HashSet<TipId> _doneNow = new HashSet<TipId>();
        private readonly IDisposable _careSub, _cookSub, _wishSub;
        private float _played, _sinceTip, _sinceSick;
        private bool _wasIll;
        private bool _shownAny;
        private TipId? _lastIntro;

        public TipService(SettingsService settings, PetService pets, HealthService health, EvolutionService evo,
                          ExpressionConfig expr, EventBus bus, TipConfig cfg = null)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _health = health ?? throw new ArgumentNullException(nameof(health));
            _evo = evo ?? throw new ArgumentNullException(nameof(evo));
            _expr = expr ?? new ExpressionConfig();
            _cfg = cfg ?? new TipConfig();
            if (bus == null) throw new ArgumentNullException(nameof(bus));
            _careSub = bus.Subscribe<CareDone>(e =>
            {
                if (e.Result != CareResult.Ok) return;
                if (e.Kind == CareKind.Feed) Done(TipId.Feed);
                else if (e.Kind == CareKind.Bathe) Done(TipId.Bathe);
                else if (e.Kind == CareKind.Pet || e.Kind == CareKind.Wipe) Done(TipId.Pet);
                else if (e.Kind == CareKind.Sleep) Done(TipId.Sleep);
            });
            _cookSub = bus.Subscribe<DishCooked>(e => Done(TipId.Kitchen));   // tự nấu được rồi: khỏi chỉ
            _wishSub = bus.Subscribe<WishFulfilled>(e => Done(TipId.Wish));
        }

        public TipConfig Config => _cfg;

        /// <summary>Người chơi vừa làm việc mà 1 mẹo chỉ (chạm đất, vuốt ve, dắt bé...): hướng dẫn người mới (Phase 18) nghe ở đây.</summary>
        public event Action<TipId> Acted;

        /// <summary>Vườn đang là đêm không (Phase 10.1, App nối vào DayCycle.IsNight). null = không biết (không hiện mẹo đêm).</summary>
        public Func<bool> IsNight { get; set; }

        /// <summary>Bé đang có mong muốn (bong bóng trên đầu, Phase 13.1). null = không có tính năng này.</summary>
        public Func<bool> HasWish { get; set; }

        /// <summary>Giỏ quả đủ quả để nấu 1 món (Phase 13.4). null = không có bếp.</summary>
        public Func<bool> CanCook { get; set; }

        public void Dispose()
        {
            _careSub?.Dispose();
            _cookSub?.Dispose();
            _wishSub?.Dispose();
        }

        public bool Seen(TipId id) => _settings.HasSeenTip(Key(id));

        /// <summary>Người chơi đã làm việc mà mẹo này chỉ (mẹo đó không hiện nữa).</summary>
        public void Done(TipId id)
        {
            _doneNow.Add(id);
            Acted?.Invoke(id);
            _settings.MarkTipSeen(Key(id));
        }

        /// <summary>Hòm thư ▸ Xem lại hướng dẫn: hiện lại từ đầu.</summary>
        public void Restart()
        {
            _settings.ResetTips();
            _doneNow.Clear();
            _played = 0f;
            _sinceTip = 0f;
            _shownAny = false;
            _lastIntro = null;
        }

        /// <summary>Cho thời gian chơi trôi; trả mẹo cần hiện lúc này (đã đánh dấu là đã xem) hoặc null.</summary>
        public TipId? Update(float seconds)
        {
            _played += Math.Max(0f, seconds);
            _sinceTip += Math.Max(0f, seconds);
            _sinceSick += Math.Max(0f, seconds);
            if (!_pets.HasPet) return null;   // đang chờ trứng nở: cảnh trứng đã tự giải thích
            // bé ốm: chỉ cách chữa ngay khi ốm (không chờ khoảng cách giữa 2 mẹo), nhắc lại tới khi bé bắt đầu khỏi
            bool ill = _health.IsIll;
            if (ill)
            {
                float every = _health.IsRecovering ? _cfg.SickRecoveringRepeatSeconds : _cfg.SickRepeatSeconds;
                if (!_wasIll || _sinceSick >= every)
                {
                    _wasIll = true;
                    _sinceSick = 0f;
                    _sinceTip = 0f;
                    _shownAny = true;
                    _settings.MarkTipSeen(Key(TipId.Sick));
                    return TipId.Sick;
                }
            }
            _wasIll = ill;
            if (_shownAny && _sinceTip < _cfg.MinGapSeconds) return null;
            TipId? tip = Pick();
            if (tip == null) return null;
            _settings.MarkTipSeen(Key(tip.Value));
            _shownAny = true;
            _sinceTip = 0f;
            if (tip.Value <= TipId.Lead) _lastIntro = tip;
            return tip;
        }

        private TipId? Pick()
        {
            PetData pet = _pets.Current;
            PetNeeds n = pet.Needs;
            if (_played < _cfg.FirstTipAfterSeconds) return null;
            // chuỗi mở đầu: mẹo sau chỉ hiện khi đã làm theo mẹo trước (hoặc chờ quá lâu)
            if (!Seen(TipId.Move)) return TipId.Move;
            if (!Seen(TipId.Pet) && IntroReady(TipId.Move)) return TipId.Pet;
            if (!Seen(TipId.Lead) && Seen(TipId.Pet) && IntroReady(TipId.Pet)) return TipId.Lead;
            // theo tình huống
            if (!Seen(TipId.Feed) && n.Satiety < _expr.HungryBelowSatiety && !pet.IsSleeping) return TipId.Feed;
            if (!Seen(TipId.Bathe) && n.Hygiene < _expr.DirtyBelowHygiene && !_health.IsIll && !pet.IsSleeping) return TipId.Bathe;
            if (!Seen(TipId.Sleep) && n.Energy < _expr.SleepyBelowEnergy && !pet.IsSleeping) return TipId.Sleep;
            if (!Seen(TipId.Night) && Seen(TipId.Lead) && _played >= _cfg.NightAfterSeconds && IsNight != null && IsNight()) return TipId.Night;
            if (!Seen(TipId.Wish) && Seen(TipId.Lead) && !pet.IsSleeping && HasWish != null && HasWish()) return TipId.Wish;
            if (!Seen(TipId.Kitchen) && Seen(TipId.Farm) && CanCook != null && CanCook()) return TipId.Kitchen;
            // khám phá
            if (!Seen(TipId.Camera) && Seen(TipId.Lead) && _played >= _cfg.CameraAfterSeconds) return TipId.Camera;
            if (!Seen(TipId.Dig) && !pet.IsSleeping && _played >= _cfg.DigAfterSeconds) return TipId.Dig;
            if (!Seen(TipId.Farm) && Seen(TipId.Dig) && _played >= _cfg.FarmAfterSeconds) return TipId.Farm;
            if (!Seen(TipId.Book) && Seen(TipId.Farm) && _played >= _cfg.BookAfterSeconds) return TipId.Book;
            // Phase 1 gác quầy hàng / đi dạo / PvP (Features): không giới thiệu vật đã ẩn khỏi vườn
            if (Features.Shop && !Seen(TipId.Shop) && _played >= _cfg.ShopAfterSeconds) return TipId.Shop;
            if (Features.Walks && !Seen(TipId.Walk) && Seen(TipId.Book) && !_health.IsIll && !pet.IsSleeping && _played >= _cfg.WalkAfterSeconds) return TipId.Walk;
            if (!Seen(TipId.Daily) && _played >= _cfg.DailyAfterSeconds) return TipId.Daily;
            // Phase 1 gác sân tập (Features.TrainingGround): không giới thiệu hình nộm, mẹo Thám hiểm không chờ mẹo sân tập
            bool trained = Seen(TipId.Training) || !Features.TrainingGround;
            if (Features.TrainingGround && !Seen(TipId.Training) && _health.CanTrain && !pet.IsSleeping &&
                (_played >= _cfg.TrainingAfterSeconds || _evo.Stage >= EvolutionStage.Child)) return TipId.Training;
            if (!Seen(TipId.Adventure) && trained && _health.CanTrain && _played >= _cfg.AdventureAfterSeconds) return TipId.Adventure;
            if ((Features.Pvp || Features.Tower) && !Seen(TipId.Arena) && trained && _health.CanTrain && _played >= _cfg.ArenaAfterSeconds) return TipId.Arena;
            return null;
        }

        /// <summary>Mẹo mở đầu `previous` đã được làm theo, hoặc đã hiện quá lâu mà người chơi chưa làm.</summary>
        private bool IntroReady(TipId previous) =>
            _doneNow.Contains(previous) || _lastIntro != previous || _sinceTip >= _cfg.IntroWaitSeconds;

        private static string Key(TipId id) => "tip." + id;

        /// <summary>Bong bóng của mẹo này hiện bấy nhiêu giây.</summary>
        public float Seconds(TipId id) => id == TipId.Sick ? _cfg.SickTipSeconds : _cfg.TipSeconds;

        /// <summary>Lời mẹo lúc này: mẹo chữa bệnh ghi cả việc đã làm / còn thiếu của lượt chăm hiện tại.</summary>
        public string TextNow(TipId id) => id == TipId.Sick ? SickText() : Text(id);

        /// <summary>Cách chữa bé ốm: đủ cháo + đắp chăn + lau người trong 12 giờ là 1 lượt; lượt đầu làm bé bắt đầu khỏi.</summary>
        public string SickText()
        {
            if (!_pets.HasPet || !_health.IsIll) return Text(TipId.Sick);
            string pet = _pets.Current.Name;
            int done = _health.CarefulMarksDone;
            bool critical = _health.Stage == HealthStage.Critical;
            if (_health.IsRecovering && done == 0)
                return pet + " đang khỏi dần (" + (int)Math.Round(_health.RecoveryProgress01 * 100f) + "%). Mỗi nửa ngày nhớ chăm đủ 3 việc: " +
                       "cho ăn (thành cháo), chạm 2 lần vào chòi ngủ để bé vào đắp chăn, chạm lau người, để bé khỏi hẳn.";
            var left = new List<string>();
            if (!_health.CarefulDone(CarefulCareKind.Porridge)) left.Add("chạm khay đồ ăn ở chòi ăn cho bé ăn cháo");
            if (!_health.CarefulDone(CarefulCareKind.Blanket)) left.Add("chạm 2 lần vào chòi ngủ để bé vào đắp chăn");
            if (!_health.CarefulDone(CarefulCareKind.Wipe)) left.Add("chạm hoặc xoa bé để lau người");
            string head = done == 0
                ? pet + (critical ? " ốm nặng rồi! " : " ốm rồi! ") + "Chữa bằng 3 việc: "
                : "Chữa bệnh: xong " + done + "/3 việc. Còn: ";
            string tail = done == 0
                ? (_health.IsRecovering ? " Đủ 3 việc để bé khỏi tiếp." : " Đủ 3 việc là bé bắt đầu khỏi.") +
                  (Features.Shop ? " Hoặc mua thuốc ở quầy hàng." : "")
                : ".";
            return head + string.Join(", ", left) + tail;
        }

        public static string Text(TipId id)
        {
            switch (id)
            {
                case TipId.Move: return "Chạm xuống đất để bé chạy tới chỗ đó. Kéo trên mặt đất để xem chỗ khác trong vườn.";
                case TipId.Farm: return "Vườn rau: chạm luống đất rồi chọn hạt, bé ra gieo. Thấy giọt nước là cây khát, chạm để bé tưới, chín thì chạm để bé hái. Quả để trong giỏ cạnh khay ăn, chạm giỏ hay khay đều cho bé ăn được.";
                case TipId.Night: return "Trời tối rồi! Đom đóm bay quanh vườn, ban đêm bé buồn ngủ sớm hơn và ngủ một mạch tới sáng. Chạm bé là bé dậy chơi tiếp.";
                case TipId.Camera: return "Chụm / mở 2 ngón để phóng to thu nhỏ, xoay 2 ngón để xoay vườn, kéo 2 ngón lên xuống để đổi góc nhìn.";
                case TipId.Pet: return "Xoa qua lại trên người bé để vuốt ve: bé lim dim, gừ gừ, vui lắm. Chạm nhẹ thì bé nhảy lên mừng.";
                case TipId.Lead: return "Chạm 2 lần vào 1 chỗ để gọi bé tới: hồ = tắm, chòi ngủ = vào ngủ, chòi ăn = ra ăn.";
                case TipId.Feed: return "Bé đói rồi! Chạm khay ăn trước nhà gỗ rồi chọn món.";
                case TipId.Bathe: return "Bé bẩn rồi! Chạm 2 lần vào hồ (bên phải) để bé ra tắm.";
                case TipId.Sleep: return "Bé buồn ngủ! Bé sẽ tự nằm ngủ ngoài vườn: trên cỏ, dưới bóng cây, trên ghế gỗ. Muốn bé vào chòi thì chạm 2 lần vào chòi ngủ cạnh nhà gỗ.";
                case TipId.Sick:
                    return "Bé ốm rồi! Cho ăn cháo, chạm 2 lần vào chòi ngủ để bé đắp chăn, chạm để lau người." +
                           (Features.Shop ? " Hoặc mua thuốc ở quầy hàng." : "");
                case TipId.Shop: return "Quầy hàng ở góc trái phía trước vườn: đồ ăn cho khay, thuốc, vitamin, nước tăng lực, pháo hoa và đèn trời.";
                case TipId.Training: return "Sân sau có hình nộm bằng rơm: chạm vào nó, bé sẽ chạy ra cào móng hoặc khoe chiêu, còn được thêm Sức mạnh.";
                case TipId.Arena: return "Cổng thi đấu ở sân sau, có 2 thanh kiếm và chậu lửa. Chạm vào cổng để chọn: " + (Features.Pvp ? "đấu 1vs1 90 giây, thắng được Elo và Coin" : "") +
                                         (Features.Pvp && Features.Tower ? ", hoặc " : "") + (Features.Tower ? "leo tháp 100 tầng" : "") + ".";
                case TipId.Dig: return "Ụ đất có dấu X lấp lánh là kho báu! Chạm vào để bé chạy tới đào. Mỗi ngày có kho báu mới.";
                case TipId.Daily: return (Features.BattlePass ? "Nút chân mèo ▸ Battle pass có 3 nhiệm vụ mỗi ngày và 5 nhiệm vụ tuần, đủ điểm là lên mốc nhận quà. " : "") +
                                         "Hòm thư cạnh cổng vườn báo tin của game, cờ đỏ dựng lên là có thư mới.";
                case TipId.Adventure: return "Cổng vườn ở góc phải phía trước dẫn ra ngoài: " + (Features.Walks ? "dạo cùng bé cho thư giãn, hoặc " : "") +
                                              "Săn quái rừng (Thám hiểm) gom sao, nhận Coin. Bé lớn lên sẽ đi được xa hơn.";
                case TipId.Book:
                    if (!Features.Book)   // Phase 1: sổ chỉ còn Tình thân + Nhật ký
                        return "Cuốn sổ trên gốc cây cạnh chòi ngủ (hoặc chạm tên bé) là Nhật ký của bé: tình thân, và mỗi ngày bé tự viết vài dòng suy nghĩ. Trái tim trên sổ đập rộn ràng là có điều mới.";
                    return "Cuốn sổ trên gốc cây cạnh chòi ngủ là Sổ tay của bé: tình thân, " + (Features.Kitchen ? "món khoái" : "quả khoái") +
                           (Features.Tricks ? ", dạy bé làm trò" : "") + ", sổ kỷ niệm. Trái tim trên sổ đập rộn ràng là có điều mới.";
                case TipId.Walk: return "Muốn thư giãn? Chạm biển ở cổng vườn (góc phải phía trước) ▸ Đi dạo: bé tự dẫn bạn đi một vòng đồi cỏ và suối, gặp bạn thú, mang về kỷ vật và 1 tấm bưu thiếp. Không có quái, không vội.";
                case TipId.Wish: return "Bong bóng trên đầu bé là điều bé đang mong: ăn quả, chơi đồ chơi, được tắm, được vuốt ve... Làm đúng trước khi bong bóng tan thì bé vui hẳn + Coin. Chưa đoán ra thì xem " + (Features.Book ? "Sổ tay" : "Nhật ký của bé") + " ▸ Tình thân.";
                case TipId.Kitchen: return "Giỏ quả có nồi nhỏ: chạm khay ăn ▸ Nấu món, chọn 2 quả là ra 1 món (có 10 món). Món no + vui hơn quả, mỗi bé có 1 món khoái riêng.";
                case TipId.Thought: return "Đám mây trên đầu bé là điều bé đang nghĩ: trước là vì sao, sau là bé muốn gì. Chạm đám mây để nghe bé nghĩ tiếp, có dấu lấp lánh là bé tự nghĩ ra bằng bộ não AI.";
                default: return "";
            }
        }

        /// <summary>Dòng "trong lúc bạn vắng" khi vào game (null nếu vắng chưa lâu / không có thú).</summary>
        /// <param name="log">Sổ của đúng lần vắng này (null = không có): kể bé đã tự làm gì.</param>
        public string WelcomeBack(double hoursAway, AwayLog log = null)
        {
            List<string> did = AwayStory.Did(log, 3);
            bool tell = did.Count > 0 && hoursAway * 60 >= (log.Did.Exists(x => x.Act == AwayAct.Job) ? _cfg.AwayJobMinutes : _cfg.AwayStoryMinutes) - 1e-6;
            if (!_pets.HasPet || (hoursAway < _cfg.WelcomeBackHours && !tell)) return null;
            PetNeeds n = _pets.Current.Needs;
            bool asleep = _pets.Current.IsSleeping;
            var states = new List<string>();
            if (_health.IsIll) states.Add("đang ốm");
            if (n.Satiety < _expr.HungryBelowSatiety) states.Add("đói");
            if (n.Hygiene < _expr.DirtyBelowHygiene) states.Add("bẩn");
            if (!asleep && n.Energy < _expr.SleepyBelowEnergy) states.Add("buồn ngủ");
            string away = AwayStory.Span(hoursAway);
            string pet = _pets.Current.Name;
            if (tell)
                return "Bạn vắng " + away + ". " + pet + " đã " + AwayStory.Join(did) + "." +
                       (asleep ? " Giờ bé đang ngủ " + SleepSpots.Where(_pets.Current.SleepPlace) + (states.Count > 0 ? " (" + string.Join(", ", states) + ")" : "") + "."
                        : states.Count > 0 ? " Giờ bé đang " + string.Join(", ", states) + "." : "");
            if (asleep)   // bé ngủ từ lúc bạn rời đi: nói rõ để bạn không tưởng bé chưa ngủ
                return "Bạn vắng " + away + ". " + pet + " vẫn đang ngủ say " + SleepSpots.Where(_pets.Current.SleepPlace) +
                       (states.Count > 0 ? " (" + string.Join(", ", states) + ")" : "") + ". Chạm 2 lần vào bé để gọi bé dậy.";
            return states.Count == 0
                ? "Bạn vắng " + away + ". " + pet + (_pets.Config.Needs.AwaySleeps && hoursAway >= 3
                      ? " vẫn ổn, vừa ngủ một giấc dài nên khỏe khoắn lắm, và rất nhớ bạn!"   // lúc vắng bé ngủ phần lớn (Dat 12/12)
                      : " vẫn ổn và rất nhớ bạn!")
                : "Bạn vắng " + away + ". " + pet + " đang " + string.Join(", ", states) + ".";
        }
    }
}
