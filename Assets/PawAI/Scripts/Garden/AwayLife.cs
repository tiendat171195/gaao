using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>1 việc vườn bé làm xong lúc bạn vắng, xong lúc nào.</summary>
    public readonly struct AwayJob
    {
        public readonly int Plot;
        public readonly FarmJob Job;
        public readonly DateTime DoneUtc;
        public AwayJob(int plot, FarmJob job, DateTime doneUtc) { Plot = plot; Job = job; DoneUtc = doneUtc; }
    }

    /// <summary>Số liệu nếp sống lúc bạn vắng (GDD G107) — chỉnh ở đây, không phải sửa code.</summary>
    public sealed class AwayConfig
    {
        /// <summary>Vắng ngắn hơn bấy nhiêu giây: quay lại thấy cảnh y như lúc rời đi (bé đứng chỗ cũ, đang dở việc gì vẫn dở việc đó).</summary>
        public double HoldSeconds = 60;

        /// <summary>1 đợt thức (phút), 1 giấc ngủ ban ngày (phút): bé ham chơi thức lâu hơn, bé lười ngủ dài hơn. Phần lớn thời gian vẫn là ngủ.</summary>
        public double AwakeFrom = 25, AwakeTo = 60, NapFrom = 45, NapTo = 130;

        /// <summary>Ngủ đủ chừng này năng lượng và hết giấc mới dậy (như lúc ở vườn).</summary>
        public float RestedEnergy = 95f;

        /// <summary>Ban ngày bạn về đúng lúc bé đang chợp mắt: còn đủ sức từ mức này thì bé tự dậy ra chơi với bạn, khỏi phải đánh thức.</summary>
        public float RouseEnergy = 50f;

        /// <summary>Tối sớm (từ giờ đi ngủ tới giờ này) bé còn thức ngóng bạn nếu chưa buồn ngủ; muộn hơn thì ngủ một mạch tới sáng.</summary>
        public float LateHour = 23f;

        /// <summary>Góc cát bẩn thêm tối đa tới mức này lúc bạn vắng (không bao giờ bẩn tới mức bé chê), và mỗi lần vắng nhiều nhất 1 bãi trên cỏ.</summary>
        public int SandDirtCap = 4;

        /// <summary>Mỗi việc không phải việc vườn kéo dài chừng này phút (từ, tới).</summary>
        public double PlayFrom = 4, PlayTo = 11, RestFrom = 5, RestTo = 12, WaitFrom = 5, WaitTo = 12, HungryFrom = 6, HungryTo = 14;
        public double DrinkMinutes = 1, ToiletMinutes = 1;
    }

    /// <summary>Cảnh cần dựng lúc bạn quay lại: bé ở đâu, đang làm gì.</summary>
    public sealed class AwayScene
    {
        public bool Asleep;

        /// <summary>Giấc ngủ ban ngày bé mới chợp mắt lúc bạn vắng, còn đủ sức: thấy bạn là tự dậy.</summary>
        public bool Rouse;
        public Vector2 At;

        /// <summary>Tập tính đang làm dở (None = không có).</summary>
        public HabitKind Habit;
    }

    /// <summary>
    /// Bé sống riêng lúc bạn không mở game (GDD G107, Dat 2/1: "bé tự hoạt động riêng trong lúc người chơi không vào app: làm việc đã được giao trước đó,
    /// tự chơi, tự ngủ"). C# thuần, không Unity. Khoảng vắng được chạy lại theo đúng giờ thật:
    ///  * việc vườn bạn đã nhờ: làm lần lượt, mỗi việc lâu như trên màn hình; hết giờ thì còn lại bao nhiêu để đó. Bé đang ngủ / ốm thì dậy / khỏi rồi mới làm;
    ///  * xong việc thì theo não và nhu cầu của chính bé: buồn ngủ thì ngủ, khát ra hồ, đói ngồi chờ ở khay, tới giờ bạn hay ghé thì ngóng, còn lại thì chơi
    ///    đúng trò của loài theo tính nết, giờ, trời mưa (<see cref="HabitService.Choose"/>); đêm ngủ tới sáng;
    ///  * không được gì thêm: không Coin, không giờ lớn, không tình thân, không điểm chăm, không vui hơn; bé cũng không tự ý tưới rau / bắt sâu thay bạn.
    /// Cùng 1 bé, cùng lúc rời đi thì luôn ra cùng 1 nếp: thông báo đoán trước khớp với lúc tính thật.
    /// </summary>
    public sealed class AwayLife : IAwayLife
    {
        private readonly GardenLayout _layout;
        private readonly GardenConfig _garden;
        private readonly AwayConfig _cfg;
        private readonly ToiletConfig _toilet;
        private readonly MealConfig _meals;
        private bool _open;
        private AwaySession _settled;

        public AwayLife(GardenLayout layout, GardenConfig garden, AwayConfig cfg = null, ToiletConfig toilet = null, MealConfig meals = null)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _garden = garden ?? throw new ArgumentNullException(nameof(garden));
            _cfg = cfg ?? new AwayConfig();
            _toilet = toilet ?? new ToiletConfig();
            _meals = meals ?? new MealConfig();
        }

        public AwayConfig Config => _cfg;

        /// <summary>Vườn rau thật (việc đã nhờ). null = không có vườn rau.</summary>
        public FarmService Farm { get; set; }

        /// <summary>Giờ địa phương 0..24, có phải giờ đi ngủ, trời có mưa ở 1 lúc đã qua / sắp tới.</summary>
        public Func<DateTime, DateTime> ToLocal { get; set; } = utc => utc.ToLocalTime();
        public Func<DateTime, bool> Bedtime { get; set; }
        public Func<DateTime, bool> Raining { get; set; }

        /// <summary>Bé đang ở nhà (không đi săn / dạo / đấu cùng bạn, đã xong hướng dẫn đầu game). null = có.</summary>
        public Func<bool> AtHome { get; set; }

        /// <summary>Lần vắng vừa tính xong kéo dài bao lâu + các việc vườn bé đã làm xong trong lúc đó. null = chưa có lần nào.</summary>
        public AwaySession Last { get; private set; }

        /// <summary>Cảnh vừa chọn ở <see cref="Settle"/> (vườn dựng lần đầu đọc ở đây). null = như thường.</summary>
        public AwayScene Scene { get; private set; }

        /// <summary>Sổ của lần vắng vừa rồi nếu đủ lâu để kể. null = vắng chớp nhoáng / bé không ở nhà.</summary>
        public AwayLog Story => Last != null && Last.Seconds >= _cfg.HoldSeconds ? Last.Log : null;

        /// <summary>
        /// Mở game từ đầu: việc bé làm lúc vắng đã vào vườn rau nhưng tin báo (nhiệm vụ, kỷ niệm...) phải chờ mọi nơi sẵn sàng nghe. App gọi khi dựng xong.
        /// </summary>
        public void Open()
        {
            _open = true;
            Farm?.Release();
        }

        IAwaySession IAwayLife.Leave(PetData pet, DateTime fromUtc, bool dry) => Leave(pet, fromUtc, dry);

        public AwaySession Leave(PetData pet, DateTime fromUtc, bool dry)
        {
            if (!dry) Last = null;
            if (pet == null || !(AtHome?.Invoke() ?? true)) return null;
            if (!dry) Farm?.Hold();
            return new AwaySession(this, pet, fromUtc, dry);
        }

        // ------------------------------------------------------------------ lúc bạn quay lại

        /// <summary>
        /// Chọn chỗ cho bé hợp với việc đang làm (ngủ: bộ não chọn chỗ như mọi lần), ghi chỗ ngủ vào dữ liệu bé. null = vắng quá ngắn hoặc bé không ở nhà:
        /// để nguyên cảnh cũ.
        /// </summary>
        public AwayScene Settle(PetData pet, Func<Vector2, SleepSpot> chooseSleep, IRandom rng)
        {
            Scene = null;
            AwaySession s = Last;
            if (s == null || s == _settled || pet == null || pet.Id != s.PetId || s.Seconds < _cfg.HoldSeconds) return null;
            _settled = s;   // mỗi lần vắng chỉ dựng cảnh 1 lần
            var scene = new AwayScene { Asleep = pet.IsSleeping, At = PlaceOf(s, rng) };
            if (pet.IsSleeping)
            {
                if (pet.SleepPlace == SleepPlace.None)
                {
                    SleepSpot spot = chooseSleep != null ? chooseSleep(scene.At) : default;
                    if (spot.Place == SleepPlace.None || spot.Place == SleepPlace.Hut) spot = new SleepSpot(SleepPlace.Grass, scene.At);
                    pet.SleepPlace = spot.Place;
                    pet.SleepX = spot.At.X;
                    pet.SleepZ = spot.At.Y;
                }
                scene.At = pet.SleepPlace == SleepPlace.Hut ? Use(ZoneType.Bed) : new Vector2(pet.SleepX, pet.SleepZ);
                scene.Rouse = s.FellAsleepAlone && !(Bedtime?.Invoke(s.BackUtc) ?? false) && !HealthRules.IsIll(pet.Health.Stage) && pet.Needs.Energy >= _cfg.RouseEnergy;
            }
            else if (s.Now == AwayAct.Play) scene.Habit = (HabitKind)s.NowWhat;
            return Scene = scene;
        }

        private Vector2 PlaceOf(AwaySession s, IRandom rng)
        {
            switch (s.Now)
            {
                case AwayAct.Job:
                    return s.NowPlot >= 0 && s.NowPlot < _layout.FarmStands.Count ? _layout.FarmStands[s.NowPlot] : _layout.PetSpawn;
                case AwayAct.Drink: return Use(ZoneType.Pond);
                case AwayAct.Toilet: return Use(ZoneType.Litter);
                case AwayAct.Hungry: return Use(ZoneType.FoodHut);
                case AwayAct.Wait: return _layout.PetSpawn;
                default:
                    if (s.Now == AwayAct.Play && s.NowWhat == (int)HabitKind.PawWater) return Use(ZoneType.Pond);
                    return Lawn(rng);
            }
        }

        private Vector2 Use(ZoneType z) => _layout.Get(z)?.UsePoint ?? _layout.PetSpawn;

        /// <summary>1 chỗ cỏ trống (đã chừa nhà, cây, đồ trang trí, lối đá).</summary>
        private Vector2 Lawn(IRandom rng) => _layout.DigSpots.Count == 0 || rng == null ? _layout.PetSpawn : _layout.DigSpots[rng.Next(_layout.DigSpots.Count)];

        // ------------------------------------------------------------------ 1 việc vườn lâu bao nhiêu giây

        /// <summary>Bé làm việc này mất chừng bao nhiêu giây kể từ chỗ `from` (chạy ra, làm, quay về chỗ cần): theo đúng các nhịp ở GardenHabits.Farm.</summary>
        public double JobSeconds(FarmJob job, int plot, Vector2 from, EvolutionStage stage, out Vector2 end)
        {
            float[] by = _garden.AgeSpeed;
            float age = by == null || by.Length == 0 ? 1f : by[Math.Max(0, Math.Min((int)stage, by.Length - 1))];
            double run = Math.Max(0.3f, _garden.RunSpeed * age), walk = Math.Max(0.2f, _garden.WalkSpeed * age);
            Vector2 stand = plot >= 0 && plot < _layout.FarmStands.Count ? _layout.FarmStands[plot] : _layout.PetSpawn;
            end = stand;
            double Go(Vector2 a, Vector2 b, double speed, double most) => Math.Min(most, 0.4 + Vector2.Distance(a, b) / speed);
            switch (job)
            {
                case FarmJob.Sow: return Go(from, stand, run, 14) + 3 * 3.4 + 2 * 1.3 + 1;
                case FarmJob.Bug: return Go(from, stand, run, 10) + 4.5;
                case FarmJob.Water:
                {
                    Vector2 pond = Use(ZoneType.Pond);
                    return Go(from, pond, run, 14) + 1.6 + Go(pond, stand, walk * 1.05, 16) + 1.5 + 0.6;
                }
                default:
                    end = _layout.FarmBasket;
                    return Go(from, stand, run, 14) + 3 * 1.05 + 2 * 1.3 + Go(stand, _layout.FarmBasket, walk * 1.15, 18) + 1.6;
            }
        }

        // ------------------------------------------------------------------ 1 lần vắng

        public sealed class AwaySession : IAwaySession
        {
            private readonly AwayLife _o;
            private readonly bool _dry;
            private readonly SeededRandom _rng;
            private readonly DateTime _from;
            private readonly List<FarmOrder> _orders;   // chỉ đoán trước: danh sách việc riêng
            private readonly List<AwayJob> _jobs = new List<AwayJob>();
            private readonly AwayLog _log = new AwayLog();
            private DateTime _bodyAt, _start, _until, _stretchEnd, _napEnd, _sleptFrom;
            private AwayAct _act, _before;
            private int _what, _beforeWhat;
            private FarmOrder _job;
            private FarmOrder _begun;   // việc bé đang làm dở đúng lúc bạn rời đi
            private Vector2 _pos;
            private HabitKind _lastPlay;
            private bool _sleeping, _messed;

            internal AwaySession(AwayLife o, PetData pet, DateTime from, bool dry)
            {
                _o = o;
                _dry = dry;
                _from = _bodyAt = _start = _until = _sleptFrom = from;
                PetId = pet.Id;
                _log.LeftUtc = from;
                _rng = new SeededRandom(Hash(pet.Id) ^ (ulong)(from.Ticks / TimeSpan.TicksPerSecond), 77UL);
                _sleeping = pet.IsSleeping;
                _pos = _sleeping ? new Vector2(pet.SleepX, pet.SleepZ) : o._layout.PetSpawn;
                _stretchEnd = from.AddMinutes(Between(20, 50));
                _napEnd = from;
                if (o.Farm != null)
                {
                    IReadOnlyList<FarmOrder> now = o.Farm.Orders;
                    if (dry)
                    {
                        _orders = new List<FarmOrder>(now.Count);
                        foreach (FarmOrder x in now) _orders.Add(x.Clone());
                    }
                    foreach (FarmOrder x in dry ? _orders : now)
                        if (x.StartedUtc.HasValue && x.StartedUtc.Value <= from && (from - x.StartedUtc.Value).TotalMinutes < 3) { _begun = x; break; }
                }
            }

            public string PetId { get; }
            public DateTime FromUtc => _from;
            public DateTime BackUtc { get; private set; }
            public double Seconds => Math.Max(0.0, (BackUtc - _from).TotalSeconds);
            public IReadOnlyList<AwayJob> Jobs => _jobs;
            public AwayLog Log => _log;

            /// <summary>Lúc này bé đang làm gì (sau khi tính xong = lúc bạn mở game).</summary>
            public AwayAct Now => _act;
            public int NowWhat => _what;
            public int NowPlot => _job?.Plot ?? -1;

            /// <summary>Đang ngủ, và giấc này bé tự ngủ lúc bạn vắng (không phải giấc có từ trước khi bạn đi).</summary>
            public bool FellAsleepAlone { get; private set; }

            private double Between(double a, double b) => a + (b - a) * _rng.NextDouble();

            private static ulong Hash(string s)
            {
                ulong h = 14695981039346656037UL;
                if (s != null)
                    foreach (char c in s) h = (h ^ c) * 1099511628211UL;
                return h;
            }

            public bool Asleep(PetData pet, DateTime at, out DateTime until)
            {
                Body(pet, at);
                if (at >= _until.AddMilliseconds(-1))
                {
                    End(pet, at);
                    Begin(pet, at);
                }
                until = _until;
                return _sleeping;
            }

            public void Back(PetData pet, DateTime now)
            {
                BackUtc = now;
                bool alive = pet.Health == null || pet.Health.DiedAtUtc == null;
                if (alive)
                {
                    Body(pet, now);
                    if (now >= _until.AddMilliseconds(-1))
                    {
                        End(pet, now);
                        Begin(pet, now);
                    }
                    else Tally(now);
                    _log.BackUtc = now;
                    _log.Now = _act;
                    _log.NowWhat = _what;
                    _log.NowSinceUtc = _start;
                    pet.IsSleeping = _sleeping;
                    if (!_sleeping || FellAsleepAlone) pet.SleepPlace = SleepPlace.None;   // ngủ chỗ nào: Settle hỏi bộ não
                    OldMess(pet, now);
                }
                if (_dry) return;
                foreach (FarmOrder x in _o.Farm?.Orders ?? Array.Empty<FarmOrder>())   // quay lại nhanh: cảnh chạy tiếp, giờ vắng không tính là giờ làm; lâu thì bé làm lại từ đầu việc đang dở
                    x.StartedUtc = x == _begun && Seconds < _o._cfg.HoldSeconds && x.StartedUtc.HasValue ? now - (_from - x.StartedUtc.Value) : (DateTime?)null;
                _o.Last = alive ? this : null;
                if (alive && Seconds >= _o._cfg.HoldSeconds) pet.Away = _log;
                if (_o._open) _o.Farm?.Release();
            }

            // -------------------------------------------------------------- cơ thể: khát, buồn đi vệ sinh

            private void Body(PetData pet, DateTime now)
            {
                double hours = (now - _bodyAt).TotalHours;
                if (hours <= 0) return;
                _bodyAt = now;
                if (pet.Meals != null)
                {
                    pet.Meals.Thirst = Math.Min(1f, pet.Meals.Thirst + MealRules.ThirstGain(hours, _sleeping, 0f, _o._meals));
                    pet.Meals.UpdatedUtc = now;
                }
                if (pet.Toilet != null)
                {
                    pet.Toilet.Urge = Math.Min(1f, pet.Toilet.Urge + ToiletService.UrgeGain(hours, _sleeping, _o._toilet));
                    pet.Toilet.UpdatedUtc = now;
                }
            }

            /// <summary>Bãi bậy có từ trước lúc bạn đi mà chưa dọn: bé bẩn + kém vui như trước nay (không dồn quá 12 giờ).</summary>
            private void OldMess(PetData pet, DateTime now)
            {
                if (pet.Toilet == null || pet.Needs == null) return;
                ToiletService.DayPassed(pet.Toilet, _o.ToLocal(now));
                ToiletService.Smell(pet.Toilet, pet.Needs, now, Math.Min(12.0, (now - _from).TotalHours), _o._toilet, _from);
            }

            // -------------------------------------------------------------- hết 1 việc

            private void Tally(DateTime at)
            {
                if (_act == AwayAct.None) return;
                bool again = _act != _before || _what != _beforeWhat || _act == AwayAct.Job;
                _log.Add(_act, _what, (at - _start).TotalMinutes, again);
            }

            private void End(PetData pet, DateTime at)
            {
                if (_act == AwayAct.Job)
                {
                    FarmOrder o = _job;
                    _job = null;
                    if (!Finish(o, at)) _act = AwayAct.None;   // tới nơi thì không cần nữa (mưa vừa tưới, giỏ đầy): không kể là đã làm
                }
                else if (_act == AwayAct.Drink && pet.Meals != null)
                {
                    pet.Meals.Thirst = 0f;
                    pet.Meals.LastDrinkUtc = at;
                }
                else if (_act == AwayAct.Toilet) Relieve(pet, at);
                Tally(at);
                if (_act != AwayAct.None)
                {
                    _before = _act;
                    _beforeWhat = _what;
                }
                _act = AwayAct.None;
            }

            private bool Finish(FarmOrder o, DateTime at)
            {
                if (_dry)
                {
                    _orders.Remove(o);
                    if (o.Job == FarmJob.Sow) _orders.Add(new FarmOrder { Plot = o.Plot, Job = FarmJob.Water, Auto = true });
                }
                else if (_o.Farm.At(at, () => _o.Farm.Fits(o) ? _o.Farm.Do(o, out _) : Drop(o)) != FarmResult.Ok) return false;
                _jobs.Add(new AwayJob(o.Plot, o.Job, at));
                return true;
            }

            private FarmResult Drop(FarmOrder o)
            {
                _o.Farm.NextOrder();   // bỏ các việc không còn cần
                return FarmResult.Empty;
            }

            private void Relieve(PetData pet, DateTime at)
            {
                ToiletData d = pet.Toilet;
                if (d == null) return;
                d.Urge = 0f;
                bool sand = d.Dirt < _o._toilet.RefuseDirt && _rng.NextDouble() < ToiletService.LearnedOf(d, _o._toilet);
                if (sand)
                {
                    if (d.Dirt < _o._cfg.SandDirtCap) d.Dirt++;
                    return;
                }
                if (_messed || d.Mess == null || d.Mess.Count >= _o._toilet.MaxMess) return;
                _messed = true;
                Vector2 p = _o.Lawn(_rng);
                d.Mess.Add(new ToiletMess { X = p.X, Y = p.Y, AtUtc = at });
            }

            // -------------------------------------------------------------- chọn việc kế tiếp

            private void Do(AwayAct act, int what, DateTime at, double minutes)
            {
                _act = act;
                _what = what;
                _start = at;
                _until = at.AddMinutes(minutes);
                _sleeping = act == AwayAct.Sleep;
            }

            private void Begin(PetData pet, DateTime at)
            {
                AwayConfig c = _o._cfg;
                PetNeeds n = pet.Needs;
                BrainData b = pet.Brain;
                bool ill = HealthRules.IsIll(pet.Health.Stage);
                DateTime local = _o.ToLocal(at);
                float hour = (float)local.TimeOfDay.TotalHours;
                bool bed = _o.Bedtime?.Invoke(at) ?? false, late = bed && !(hour >= 18f && hour < c.LateHour);
                float T(TraitKind k) => BrainRules.Trait(b, k);

                if (_sleeping)
                {
                    if (late || at < _napEnd || n.Energy < c.RestedEnergy)
                    {
                        Do(AwayAct.Sleep, 0, at, 15);
                        return;
                    }
                    FellAsleepAlone = false;
                    double awake = c.AwakeFrom + (c.AwakeTo - c.AwakeFrom) * Mix(0.5f + 0.5f * (T(TraitKind.Playful) - T(TraitKind.Lazy)), (float)_rng.NextDouble());
                    if ((at - _sleptFrom).TotalHours >= 4) awake *= 2;   // vừa ngủ cả đêm: sáng ra thức lâu hơn
                    _stretchEnd = at.AddMinutes(awake);
                }
                FarmOrder job = ill ? null : NextJob(at);
                if (job != null)
                {
                    double sec = _o.JobSeconds(job.Job, job.Plot, _pos, pet.Growth?.Stage ?? EvolutionStage.Baby, out _pos);
                    if (_begun != null && job == _begun && Math.Abs((at - _from).TotalSeconds) < 1.0) sec = Math.Max(2.0, sec - (_from - job.StartedUtc.Value).TotalSeconds);   // phần đã làm trên màn hình
                    _job = job;
                    Do(AwayAct.Job, (int)job.Job, at, sec / 60.0);
                    return;
                }
                DateTime hold = _from.AddSeconds(c.HoldSeconds);
                if (at < hold)   // bạn vừa chuyển sang app khác: bé vẫn ở đó chờ
                {
                    Do(AwayAct.Rest, 0, at, (hold - at).TotalMinutes);
                    return;
                }
                if (pet.Toilet != null && pet.Toilet.Urge >= 1f)
                {
                    Go(AwayAct.Toilet, ZoneType.Litter, at, c.ToiletMinutes);
                    return;
                }
                float sleepy = bed ? Math.Max(_o._garden.SleepyBelowEnergy, _o._garden.NightSleepyBelowEnergy) : _o._garden.SleepyBelowEnergy;
                bool tired = n.Energy < sleepy;
                if (!tired && pet.Meals != null && pet.Meals.Thirst >= _o._meals.ThirstyAt)
                {
                    Go(AwayAct.Drink, ZoneType.Pond, at, c.DrinkMinutes);
                    return;
                }
                if (!tired && at >= _stretchEnd && bed && !late) _stretchEnd = at.AddMinutes(Between(15, 30));   // tối sớm, chưa buồn ngủ: thức thêm chút
                if (tired || ill || at >= _stretchEnd)
                {
                    _napEnd = at.AddMinutes(c.NapFrom + (c.NapTo - c.NapFrom) * Mix(T(TraitKind.Lazy), (float)_rng.NextDouble()));
                    FellAsleepAlone = true;
                    _sleptFrom = at;
                    Do(AwayAct.Sleep, 0, at, 15);
                    return;
                }
                if (n.Satiety < _o._garden.HungryBelowSatiety && _before != AwayAct.Hungry)
                {
                    Go(AwayAct.Hungry, ZoneType.FoodHut, at, Between(c.HungryFrom, c.HungryTo));
                    return;
                }
                if (_before != AwayAct.Wait && OwnerDue(b, local.Hour) && _rng.NextDouble() < 0.35 + 0.5 * T(TraitKind.Clingy))
                {
                    _pos = _o._layout.PetSpawn;
                    Do(AwayAct.Wait, 0, at, Between(c.WaitFrom, c.WaitTo));
                    return;
                }
                HabitKind play = Play(pet, b, hour, _o.Raining?.Invoke(at) ?? false);
                if (play == HabitKind.None)
                {
                    Do(AwayAct.Rest, 0, at, Between(c.RestFrom, c.RestTo));
                    return;
                }
                _lastPlay = play;
                _pos = play == HabitKind.PawWater ? _o.Use(ZoneType.Pond) : _o.Lawn(_rng);
                Do(AwayAct.Play, (int)play, at, Between(c.PlayFrom, c.PlayTo));
            }

            private static float Mix(float a, float b) => Math.Max(0f, Math.Min(1f, 0.5f * a + 0.5f * b));

            private void Go(AwayAct act, ZoneType zone, DateTime at, double minutes)
            {
                _pos = _o.Use(zone);
                Do(act, 0, at, minutes);
            }

            private FarmOrder NextJob(DateTime at)
            {
                if (_o.Farm == null) return null;
                if (!_dry) return _o.Farm.At(at, () => _o.Farm.NextOrder());
                return _orders.Count > 0 ? _orders[0] : null;
            }

            private static bool OwnerDue(BrainData b, int hour)
            {
                int usual = b == null ? -1 : BrainRules.UsualHour(b.VisitHours, out _);
                int d = Math.Abs(hour - usual);
                return usual >= 0 && Math.Min(d, 24 - d) <= 1;
            }

            /// <summary>Chơi trò gì: đúng bộ tập tính của loài, theo tính nết + giờ + trời + nếp quen, như lúc bé tự chơi ở vườn. None = nghỉ.</summary>
            private HabitKind Play(PetData pet, BrainData b, float hour, bool rainy)
            {
                var h = new HabitConfig();
                PetNeeds n = pet.Needs;
                if (pet.Health.Stage != HealthStage.Healthy || n.Energy < h.MinEnergy || n.Satiety < h.MinSatiety) return HabitKind.None;
                if (_rng.NextDouble() > 0.55 + 0.35 * BrainRules.Trait(b, TraitKind.Playful) - 0.2 * BrainRules.Trait(b, TraitKind.Lazy)) return HabitKind.None;
                HabitKind[] all = HabitService.HabitsOf(SpeciesCatalog.Of(pet.Dna).Id);
                bool playful = n.Mood >= h.PlayMinMood && n.Energy >= h.PlayMinEnergy;
                RecallData r = b?.Recall;
                return HabitService.Choose(playful ? all : HabitService.WithoutPlay(all), b, hour, rainy, _lastPlay, _rng.NextDouble(),
                                           k => r == null || InstinctService.DriveOf(k) == PetDrive.None ? 0f
                                                : RecallRules.HabitStrength(r, RecallRules.CueOfHour((int)hour), InstinctService.DriveOf(k)));
            }
        }
    }
}
