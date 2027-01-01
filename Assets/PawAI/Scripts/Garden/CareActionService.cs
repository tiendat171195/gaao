using System;
using System.Numerics;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Wipe = chạm vào thú đang ốm (lau người). Workout = tập sức mạnh ở sân tập. Towel = tắm xong bạn lấy khăn lau khô lông (17/12).
    /// LieDown = bé còn tỉnh mà bạn bắt vào chòi nằm (25/12): vẫn vào, nhưng không tính là 1 giấc ngủ (không điểm chăm, giờ lớn, tình thân).</summary>
    public enum CareKind { Feed, Bathe, Pet, Sleep, Wake, Wipe, Workout, Rest, Towel, LieDown }

    public enum CareResult { Ok, Refused }

    /// <summary>Sự kiện: vừa chăm sóc xong (View dùng để chạy hiệu ứng, log).</summary>
    public readonly struct CareDone
    {
        public readonly CareKind Kind;
        public readonly CareResult Result;
        public readonly string Reason;

        public CareDone(CareKind kind, CareResult result, string reason)
        {
            Kind = kind;
            Result = result;
            Reason = reason;
        }
    }

    /// <summary>
    /// Luật chăm sóc trong vườn: cho ăn, tắm, vuốt ve, ngủ / dậy. Thú ốm (Phase 2.1): cho ăn = cháo, ngủ ổ = đắp chăn,
    /// chạm = lau người (3 việc của 1 lượt chăm kỹ), không chịu xuống hồ tắm.
    /// Quyết định được hay không (vd no rồi thì từ chối) nằm ở đây, View chỉ chạy hiệu ứng theo kết quả.
    /// </summary>
    public sealed class CareActionService
    {
        private readonly PetService _pets;
        private readonly HealthService _health;
        private readonly EvolutionService _evo;
        private readonly GardenConfig _cfg;
        private readonly ITimeProvider _time;
        private readonly EventBus _bus;
        private readonly ILog _log;
        /// <summary>CareDone.Reason của 1 lượt xoa trên người bé (chạm 1 cái thì Reason = null).</summary>
        public const string StrokeReason = "vuốt ve";

        private DateTime _lastPetMoodUtc = DateTime.MinValue;
        private DateTime _lastStrokeUtc = DateTime.MinValue;
        private DateTime _lastWipeUtc = DateTime.MinValue;

        public CareActionService(PetService pets, HealthService health, EvolutionService evo, GardenConfig cfg, ITimeProvider time,
                                 EventBus bus, ILog log = null)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _health = health ?? throw new ArgumentNullException(nameof(health));
            _evo = evo ?? throw new ArgumentNullException(nameof(evo));
            _cfg = cfg ?? throw new ArgumentNullException(nameof(cfg));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _log = log ?? NullLog.Instance;
        }

        private PetNeeds Needs
        {
            get
            {
                _pets.Tick();
                return _pets.Current.Needs;
            }
        }

        /// <summary>No từ mức này trở lên thì bé từ chối ăn (lắc đầu).</summary>
        public float FullSatiety => _cfg.FullSatiety;

        /// <summary>
        /// Bé ăn 1 quả hái ở vườn rau (Phase 10.2): cộng no / vui / năng lượng theo loại quả, có loại còn cho điểm tập
        /// (bé ốm thì không tập, nhưng quả tươi tính là ăn uống cẩn thận như bát cháo). Tính là 1 lần cho ăn (CareDone Feed).
        /// Đang ngủ hoặc đã no thì từ chối.
        /// </summary>
        public CareResult FeedFruit(float satiety, float mood, float energy, TrainingAxis? train, float trainPoints, string name)
        {
            if (!_pets.HasPet) return Done(CareKind.Feed, CareResult.Refused, "không có thú");
            if (_pets.Current.IsSleeping) return Done(CareKind.Feed, CareResult.Refused, "đang ngủ");
            if (Needs.Satiety >= _cfg.FullSatiety) return Done(CareKind.Feed, CareResult.Refused, "no rồi");
            bool ill = _health.IsIll;
            if (satiety > 0f) _pets.Care(NeedType.Satiety, satiety);
            if (mood > 0f) _pets.Care(NeedType.Mood, mood);
            if (energy > 0f) _pets.Care(NeedType.Energy, energy);
            if (ill) _health.MarkCarefulCare(CarefulCareKind.Porridge);
            _evo.AddTraining(TrainingAxis.Care, _pets.Config.Evolution.CareFeed);
            _evo.Live(LifeActivity.Food, 1f);
            if (train.HasValue && trainPoints > 0f && !ill) _evo.AddTraining(train.Value, trainPoints);
            return Done(CareKind.Feed, CareResult.Ok, name);
        }

        /// <summary>
        /// Món trên khay chòi ăn (Dat 16/12: cá, táo, sữa — hạt dùng Feed): no / vui / sức theo món. Tính là 1 lần cho ăn như Feed
        /// (điểm Chăm sóc, nhiệm vụ). Đang ngủ hoặc đã no thì từ chối. Bé ốm thì khay chỉ đưa cháo (MealService), không vào đây.
        /// </summary>
        public CareResult FeedMenu(float satiety, float mood, float energy, string name)
        {
            if (!_pets.HasPet) return Done(CareKind.Feed, CareResult.Refused, "không có thú");
            if (_pets.Current.IsSleeping) return Done(CareKind.Feed, CareResult.Refused, "đang ngủ");
            if (Needs.Satiety >= _cfg.FullSatiety) return Done(CareKind.Feed, CareResult.Refused, "no rồi");
            if (satiety > 0f) _pets.Care(NeedType.Satiety, satiety);
            if (mood > 0f) _pets.Care(NeedType.Mood, mood);
            if (energy > 0f) _pets.Care(NeedType.Energy, energy);
            _evo.AddTraining(TrainingAxis.Care, _pets.Config.Evolution.CareFeed);
            _evo.Live(LifeActivity.Food, 1f);
            return Done(CareKind.Feed, CareResult.Ok, name);
        }

        /// <summary>Thả đồ ăn trúng thú. Đang ngủ hoặc đã no thì từ chối. Thú ốm: đồ ăn là bát cháo (1 việc chăm kỹ).</summary>
        public CareResult Feed()
        {
            if (!_pets.HasPet) return Done(CareKind.Feed, CareResult.Refused, "không có thú");
            if (_pets.Current.IsSleeping) return Done(CareKind.Feed, CareResult.Refused, "đang ngủ");
            if (Needs.Satiety >= _cfg.FullSatiety) return Done(CareKind.Feed, CareResult.Refused, "no rồi");
            bool ill = _health.IsIll;
            _pets.Care(NeedType.Satiety, _cfg.FeedSatiety);
            _pets.Care(NeedType.Mood, _cfg.FeedMood);
            if (ill) _health.MarkCarefulCare(CarefulCareKind.Porridge);
            _evo.AddTraining(TrainingAxis.Care, _pets.Config.Evolution.CareFeed);
            _evo.Live(LifeActivity.Food, 1f);
            return Done(CareKind.Feed, CareResult.Ok, ill ? "cháo" : null);
        }

        /// <summary>Thú xuống hồ tắm. Thú ốm thì không chịu xuống nước (GDD G4).</summary>
        public CareResult Bathe()
        {
            if (!_pets.HasPet) return Done(CareKind.Bathe, CareResult.Refused, "không có thú");
            if (_health.IsIll) return Done(CareKind.Bathe, CareResult.Refused, "đang ốm, không chịu xuống nước");
            if (_pets.Current.IsSleeping) _pets.SetSleeping(false);
            _pets.Care(NeedType.Hygiene, _cfg.BatheHygiene);
            _pets.Care(NeedType.Mood, _cfg.BatheMood);
            _evo.AddTraining(TrainingAxis.Care, _pets.Config.Evolution.CareBathe);
            return Done(CareKind.Bathe, CareResult.Ok, null);
        }

        /// <summary>
        /// Tắm xong (hoặc dầm mưa) bạn lấy khăn lau khô lông cho bé (17/12): bé vui, ấm, là 1 việc chăm sóc (tập Chăm sóc). Mỗi lần lau khô
        /// chỉ tính 1 lần (View gọi khi lông vừa khô hẳn dưới khăn).
        /// </summary>
        public CareResult TowelDry()
        {
            if (!_pets.HasPet) return Done(CareKind.Towel, CareResult.Refused, "không có thú");
            _pets.Care(NeedType.Mood, _cfg.TowelMood);
            _evo.AddTraining(TrainingAxis.Care, _pets.Config.Evolution.CarePet);
            return Done(CareKind.Towel, CareResult.Ok, null);
        }

        /// <summary>
        /// Chạm vào thú = vuốt ve (chỉ cộng vui sau mỗi khoảng hồi). Thú ốm: chạm = lau người bằng khăn ấm
        /// (cộng sạch, là 1 việc chăm kỹ), không đánh thức thú.
        /// </summary>
        public CareResult Pet()
        {
            if (!_pets.HasPet) return Done(CareKind.Pet, CareResult.Refused, "không có thú");
            DateTime now = _time.UtcNow;
            if (_health.IsIll)
            {
                if ((now - _lastWipeUtc).TotalSeconds >= _cfg.WipeCooldownSeconds)
                {
                    _lastWipeUtc = now;
                    _pets.Care(NeedType.Hygiene, _cfg.WipeHygiene);
                    _pets.Care(NeedType.Mood, _cfg.WipeMood);
                    _health.MarkCarefulCare(CarefulCareKind.Wipe);
                    _evo.AddTraining(TrainingAxis.Care, _pets.Config.Evolution.CareWipe);
                }
                return Done(CareKind.Wipe, CareResult.Ok, null);
            }
            if ((now - _lastPetMoodUtc).TotalSeconds >= _cfg.PetMoodCooldownSeconds)
            {
                _lastPetMoodUtc = now;
                _pets.Care(NeedType.Mood, _cfg.PetMood);
                _evo.AddTraining(TrainingAxis.Care, _pets.Config.Evolution.CarePet);
            }
            return Done(CareKind.Pet, CareResult.Ok, null);
        }

        /// <summary>
        /// 1 lượt vuốt ve (xoa trên người thú, Phase 8.2): vui lên chút + điểm Chăm sóc, cộng nhiều nhất mỗi StrokeCooldownSeconds.
        /// Đang ngủ vẫn được vuốt (không bị đánh thức). Thú ốm: = lau người. Trả Ok cả lúc đang chờ (để View vẫn chạy hiệu ứng).
        /// </summary>
        public CareResult Stroke()
        {
            if (!_pets.HasPet) return CareResult.Refused;
            if (_health.IsIll) return Pet();   // ốm: xoa = lau người (có thời gian chờ riêng)
            DateTime now = _time.UtcNow;
            if ((now - _lastStrokeUtc).TotalSeconds < _cfg.StrokeCooldownSeconds) return CareResult.Ok;
            _lastStrokeUtc = now;
            _pets.Care(NeedType.Mood, _cfg.StrokeMood);
            _evo.AddTraining(TrainingAxis.Care, _pets.Config.Evolution.CarePet * _cfg.StrokeCareFactor);
            _bus.Publish(new CareDone(CareKind.Pet, CareResult.Ok, StrokeReason));   // không ghi log từng lượt (xoa liên tục)
            return CareResult.Ok;
        }

        /// <summary>
        /// Ngồi nghỉ trên ghế gỗ (Phase 8.4): hồi chút năng lượng + vui, cộng nhiều nhất mỗi BenchRestCooldownMinutes phút.
        /// Trả Ok cả lúc đang chờ (bé vẫn ngồi, chỉ không cộng thêm). Không có thú: Refused.
        /// </summary>
        public CareResult RestOnBench()
        {
            if (!_pets.HasPet) return CareResult.Refused;
            DateTime now = _time.UtcNow;
            DateTime? last = _pets.Current.LastBenchUtc;
            if (last <= now && (now - last.Value).TotalMinutes < _cfg.BenchRestCooldownMinutes) return CareResult.Ok;
            _pets.Current.LastBenchUtc = now;   // lưu cùng bé
            _pets.Care(NeedType.Energy, _cfg.BenchRestEnergy);
            if (_pets.HasPet) _pets.Care(NeedType.Mood, _cfg.BenchRestMood);
            _bus.Publish(new CareDone(CareKind.Rest, CareResult.Ok, "ngồi ghế nghỉ"));
            return CareResult.Ok;
        }

        /// <summary>
        /// Bé nằm xuống ngủ ở `place` (25/12: chỗ nào cũng được, mọi chỗ hồi sức và tính điểm như nhau). Còn tỉnh táo (năng lượng cao) thì
        /// không chịu ngủ, trừ khi `forced` = người chơi chạm 2 lần vào chòi: vẫn vào nằm, nhưng không được tính là 1 giấc (LieDown).
        /// Thú ốm nằm nghỉ lúc nào cũng được và được đắp chăn (1 việc chăm kỹ). `resume` = ngủ tiếp giấc đang dở sau khi đổi chỗ
        /// (<see cref="Stir"/>): không tính thêm lần nào.
        /// </summary>
        public CareResult Sleep(SleepPlace place = SleepPlace.None, Vector2 at = default, bool forced = false, bool resume = false)
        {
            if (!_pets.HasPet) return Done(CareKind.Sleep, CareResult.Refused, "không có thú");
            bool ill = _health.IsIll;
            bool sleepy = ill || resume || Needs.Energy < _cfg.NotSleepyAboveEnergy;
            if (!sleepy && !forced) return Done(CareKind.Sleep, CareResult.Refused, "chưa buồn ngủ");
            _pets.SetSleeping(true, place, at.X, at.Y);
            if (ill) _health.MarkCarefulCare(CarefulCareKind.Blanket);
            if (resume) return CareResult.Ok;
            if (!sleepy) return Done(CareKind.LieDown, CareResult.Ok, "chưa buồn ngủ, bạn bảo vào nằm");
            _evo.AddTraining(TrainingAxis.Care, _pets.Config.Evolution.CareSleep);
            return Done(CareKind.Sleep, CareResult.Ok, ill ? "đắp chăn" : null);
        }

        /// <summary>Đang ngủ thì lồm cồm dậy đi chỗ khác ngủ tiếp (mưa ướt, bạn bảo vào chòi): không phải thức giấc nên không báo Wake.</summary>
        public void Stir()
        {
            if (_pets.HasPet && _pets.Current.IsSleeping) _pets.SetSleeping(false);
        }

        /// <summary>Bé chơi với hình nộm ở sân sau (cào móng / khoe chiêu): cộng Sức mạnh. Ốm / quá mệt thì từ chối. Đủ điểm hôm nay rồi thì
        /// vẫn chơi cho vui, không thêm điểm, không tốn sức, không tính tình thân / nhiệm vụ (26/12: hình nộm là đồ trang trí, chạm lúc nào bé cũng ra).</summary>
        public CareResult Workout()
        {
            WorkoutResult r = _evo.TryWorkout();
            switch (r)
            {
                case WorkoutResult.Ok: return Done(CareKind.Workout, CareResult.Ok, null);
                case WorkoutResult.Sick: return Done(CareKind.Workout, CareResult.Refused, "đang ốm, không chơi được");
                case WorkoutResult.TooTired: return Done(CareKind.Workout, CareResult.Refused, "mệt quá");
                case WorkoutResult.DailyLimit: return CareResult.Ok;
                default: return Done(CareKind.Workout, CareResult.Refused, "không có thú");
            }
        }

        /// <summary>Thú chạy theo ngón tay được `meters` mét: cộng điểm Tốc độ (không bắn sự kiện, gọi thường xuyên).</summary>
        public void Run(float meters)
        {
            if (!_pets.HasPet || meters <= 0f || _health.IsIll) return;
            _evo.AddTraining(TrainingAxis.Speed, meters * _pets.Config.Evolution.SpeedPerMeterLed);
            _evo.Live(LifeActivity.Move, meters / 100f);
        }

        public void Wake()
        {
            if (!_pets.HasPet || !_pets.Current.IsSleeping) return;
            _pets.SetSleeping(false);
            Done(CareKind.Wake, CareResult.Ok, null);
        }

        private CareResult Done(CareKind kind, CareResult result, string reason)
        {
            string needs = "";
            if (_pets.HasPet)
            {
                PetNeeds n = _pets.Current.Needs;
                needs = " · no " + n.Satiety.ToString("0") + " / sạch " + n.Hygiene.ToString("0") +
                        " / năng lượng " + n.Energy.ToString("0") + " / vui " + n.Mood.ToString("0");
            }
            _log.Info("[PawAI] " + kind + (result == CareResult.Ok ? (reason != null ? " (" + reason + ")" : "") : " bị từ chối (" + reason + ")") +
                      needs);
            _bus.Publish(new CareDone(kind, result, reason));
            return result;
        }
    }
}
