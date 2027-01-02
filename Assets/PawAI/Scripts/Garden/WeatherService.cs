using System;
using System.Globalization;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    public enum WeatherKind { Sunny = 0, Cloudy = 1, Drizzle = 2, Showers = 3, Snow = 4 }

    /// <summary>Thời tiết của 1 ngày: kiểu trời + giờ mưa hoặc tuyết rơi (giờ trên máy, -1 = không có).</summary>
    public struct WeatherDay
    {
        public WeatherKind Kind;
        public float RainFrom, RainTo;

        public bool Rainy => Kind != WeatherKind.Snow && Falling;

        /// <summary>Ngày có tuyết: RainFrom / RainTo là giờ tuyết rơi.</summary>
        public bool Snowy => Kind == WeatherKind.Snow && Falling;

        private bool Falling => RainFrom >= 0f && RainTo > RainFrom;
    }

    /// <summary>Trời lúc này (View vẽ mây / mưa / cầu vồng theo đây).</summary>
    public struct WeatherNow
    {
        public WeatherKind Day;
        public bool Raining;

        /// <summary>Độ to của mưa 0..1 (mưa phùn ~0,45, mưa rào 1) / độ mây che 0..1.</summary>
        public float Rain01, Cloud01;

        /// <summary>Có cầu vồng (ngay sau cơn mưa, ban ngày).</summary>
        public bool Rainbow;

        /// <summary>Tuyết đang rơi (lúc này Raining = false: tuyết không làm bé ướt, không tưới vườn).</summary>
        public bool Snowing;

        /// <summary>Tuyết phủ mặt đất 0..1 (còn phủ vài giờ sau khi ngừng rơi).</summary>
        public float Snow01;
    }

    /// <summary>Số liệu thời tiết — GDD G34 (chỉnh ở đây, không phải sửa code).</summary>
    public sealed class WeatherConfig
    {
        /// <summary>Tỉ lệ từng kiểu ngày: nắng / nhiều mây / mưa phùn / mưa rào.</summary>
        public float[] Weights = { 45f, 25f, 18f, 12f };

        /// <summary>Tỉ lệ theo mùa (YearSeason), thêm cột cuối = tuyết (G112). Xuân: nhiều mưa phùn, thỉnh thoảng 1 đợt tuyết muộn. Chỉ dùng khi có lịch mùa.</summary>
        public float[][] SeasonWeights =
        {
            new[] { 40f, 17f, 26f, 9f, 8f },
            new[] { 50f, 15f, 5f, 30f, 0f },
            new[] { 42f, 36f, 14f, 8f, 0f },
            new[] { 28f, 30f, 8f, 0f, 34f },
        };

        /// <summary>Tuyết bắt đầu rơi trong SnowEarliest..SnowLatest giờ, rơi SnowMin..Max giờ; phủ dày dần trong SnowBuildHours, ngừng rơi thì tan trong SnowMeltHours.</summary>
        public float SnowEarliest = 2f, SnowLatest = 9f, SnowMinHours = 8f, SnowMaxHours = 14f, SnowBuildHours = 1.5f, SnowMeltHours = 4f;

        /// <summary>Mưa phùn dài DrizzleMin..Max giờ, mưa rào ShowersMin..Max giờ; mưa bắt đầu trong khoảng RainEarliest..RainLatest giờ.</summary>
        public float DrizzleMinHours = 2f;
        public float DrizzleMaxHours = 5f;
        public float ShowersMinHours = 1f;
        public float ShowersMaxHours = 3f;
        public float RainEarliest = 7f;
        public float RainLatest = 19f;

        /// <summary>Tạnh mưa ban ngày (DayFrom..DayTo giờ) thì có cầu vồng bấy nhiêu giờ.</summary>
        public float RainbowHours = 1f;
        public float DayFrom = 6.5f;
        public float DayTo = 18f;

        /// <summary>Trời đổ mưa: bé thích mưa vui thêm, bé ghét ướt buồn xíu. Cầu vồng: ai cũng vui.</summary>
        public float RainLoverMood = 6f;
        public float RainHaterMood = 3f;
        public float RainbowMood = 5f;

        /// <summary>Tạnh mưa bấy nhiêu giờ thì mặt vườn, vũng nước khô hẳn.</summary>
        public float RainWaterHours = 2f;

        /// <summary>Mưa ngấm luống rau như 1 lần tưới: tạnh rồi đất luống còn ẩm bấy nhiêu giờ (khớp FarmConfig.WaterHours).</summary>
        public float RainSoilHours = 8f;

        /// <summary>Nắng gắt nhất lúc HeatPeak giờ, gắt dần / dịu dần trong ± HeatHalfWidth giờ (bé tìm râm / phơi nắng).</summary>
        public float HeatPeak = 12.5f;
        public float HeatHalfWidth = 3.5f;
    }

    /// <summary>Trời vừa đổi: bắt đầu / tạnh mưa, có cầu vồng, sang ngày mới (View đổi cảnh; mẹo, nhật ký nghe sự kiện này).</summary>
    public readonly struct WeatherChanged
    {
        public readonly WeatherNow Now;
        public readonly bool RainStarted;
        public readonly bool RainStopped;
        public readonly bool RainbowStarted;
        public readonly bool SnowStarted;

        public WeatherChanged(WeatherNow now, bool rainStarted, bool rainStopped, bool rainbowStarted, bool snowStarted = false)
        {
            Now = now;
            RainStarted = rainStarted;
            RainStopped = rainStopped;
            RainbowStarted = rainbowStarted;
            SnowStarted = snowStarted;
        }
    }

    /// <summary>
    /// Thời tiết theo ngày (Phase 13.3, C# thuần) — mỗi ngày trong vườn mỗi khác: nắng, nhiều mây, mưa phùn, mưa rào; tạnh mưa ban ngày
    /// có cầu vồng. Cố định theo (ngày trên máy, người chơi): mở lại game không đổi được, 2 người chơi khác trời.
    /// Mưa tự tưới vườn rau. Trời đổ mưa thì bé thích mưa (hiếu động, tò mò, điềm tĩnh) vui thêm, bé ghét ướt (kiêu hãnh, nóng nảy,
    /// lười) buồn xíu; cầu vồng ai cũng vui; lần đầu thấy mưa / cầu vồng ghi vào sổ kỷ niệm. Chỉ đổi chuyện vườn, không đổi chỉ số trận.
    /// </summary>
    public sealed class WeatherService
    {
        private readonly ITimeProvider _time;
        private readonly Func<DateTime, DateTime> _toLocal;
        private readonly Func<uint> _salt;
        private readonly EventBus _bus;
        private readonly WeatherConfig _cfg;
        private readonly PetService _pets;
        private readonly ILog _log;
        private bool _hasLast;
        private WeatherNow _last;
        private string _lastDay;
        private string _wateredDay;

        /// <param name="salt">Số riêng của người chơi (DailyData.Salt): mỗi người 1 kiểu trời mỗi ngày. null = 0.</param>
        public WeatherService(ITimeProvider time, Func<DateTime, DateTime> toLocal = null, Func<uint> salt = null, EventBus bus = null,
                              WeatherConfig cfg = null, PetService pets = null, ILog log = null)
        {
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _toLocal = toLocal ?? (utc => utc.ToLocalTime());
            _salt = salt;
            _bus = bus;
            _cfg = cfg ?? new WeatherConfig();
            _pets = pets;
            _log = log;
        }

        public WeatherConfig Config => _cfg;

        /// <summary>Vườn rau để mưa tưới (App gắn). null = không có.</summary>
        public FarmService Farm { get; set; }

        /// <summary>Mùa ở lúc `utc` (GDD G112): mỗi mùa 1 tỉ lệ nắng mưa tuyết. null = không theo mùa (WeatherConfig.Weights).</summary>
        public Func<DateTime, YearSeason> Season { get; set; }

        /// <summary>Mùa lúc này (null = không theo mùa).</summary>
        public YearSeason? SeasonNow => Season?.Invoke(_time.UtcNow);

        /// <summary>Bảng DEV: ép kiểu trời hôm nay (mưa phùn / mưa rào: đang mưa ngay bây giờ). null = theo ngày.</summary>
        public WeatherKind? ForcedForDebug { get; set; }

        /// <summary>Bảng DEV: ép cầu vồng.</summary>
        public bool RainbowForDebug { get; set; }

        public static string Name(WeatherKind k)
        {
            switch (k)
            {
                case WeatherKind.Sunny: return "Nắng đẹp";
                case WeatherKind.Cloudy: return "Nhiều mây";
                case WeatherKind.Drizzle: return "Mưa phùn";
                case WeatherKind.Snow: return "Tuyết rơi";
                default: return "Mưa rào";
            }
        }

        /// <summary>Bé thích mưa (vui khi trời đổ mưa) / ghét ướt / bình thường.</summary>
        public static int RainTaste(Personality p)
        {
            switch (p)
            {
                case Personality.Playful:
                case Personality.Curious:
                case Personality.Calm:
                    return 1;
                case Personality.Proud:
                case Personality.Fiery:
                case Personality.Lazy:
                    return -1;
                default: return 0;
            }
        }

        private DateTime LocalNow => _toLocal(_time.UtcNow);

        /// <summary>Thời tiết của ngày `localDate` (giờ trên máy).</summary>
        public WeatherDay DayOf(DateTime localDate)
        {
            string key = localDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var rng = new SeededRandom(Hash(key) ^ (_salt?.Invoke() ?? 0U), 41UL);
            float total = 0f;
            float[] weights = WeightsOf(localDate);
            foreach (float w in weights) total += Math.Max(0f, w);
            double roll = rng.NextDouble() * total;
            var kind = WeatherKind.Sunny;
            for (int i = 0; i < weights.Length; i++)
            {
                roll -= Math.Max(0f, weights[i]);
                if (roll < 0) { kind = (WeatherKind)i; break; }
            }
            var d = new WeatherDay { Kind = kind, RainFrom = -1f, RainTo = -1f };
            if (kind == WeatherKind.Drizzle || kind == WeatherKind.Showers)
            {
                float min = kind == WeatherKind.Drizzle ? _cfg.DrizzleMinHours : _cfg.ShowersMinHours;
                float max = kind == WeatherKind.Drizzle ? _cfg.DrizzleMaxHours : _cfg.ShowersMaxHours;
                float len = min + (float)rng.NextDouble() * Math.Max(0f, max - min);
                float start = _cfg.RainEarliest + (float)rng.NextDouble() * Math.Max(0f, _cfg.RainLatest - _cfg.RainEarliest);
                d.RainFrom = start;
                d.RainTo = Math.Min(24f, start + len);
            }
            else if (kind == WeatherKind.Snow)
            {
                d.RainFrom = _cfg.SnowEarliest + (float)rng.NextDouble() * Math.Max(0f, _cfg.SnowLatest - _cfg.SnowEarliest);
                d.RainTo = Math.Min(24f, d.RainFrom + _cfg.SnowMinHours + (float)rng.NextDouble() * Math.Max(0f, _cfg.SnowMaxHours - _cfg.SnowMinHours));
            }
            return d;
        }

        private float[] WeightsOf(DateTime localDate)
        {
            if (Season == null || _cfg.SeasonWeights == null) return _cfg.Weights;
            // mùa tính theo giữa trưa ngày đó trên máy
            DateTime noon = localDate.Date.AddHours(12);
            int s = (int)Season(_time.UtcNow + (noon - LocalNow));
            return s >= 0 && s < _cfg.SeasonWeights.Length ? _cfg.SeasonWeights[s] : _cfg.Weights;
        }

        /// <summary>Thời tiết hôm nay (bảng DEV ép thì theo bảng DEV).</summary>
        public WeatherDay Today
        {
            get
            {
                DateTime local = LocalNow;
                if (!ForcedForDebug.HasValue) return DayOf(local.Date);
                WeatherKind k = ForcedForDebug.Value;
                float h = (float)local.TimeOfDay.TotalHours;
                bool rain = k == WeatherKind.Drizzle || k == WeatherKind.Showers;
                if (k == WeatherKind.Snow) return new WeatherDay { Kind = k, RainFrom = Math.Max(0f, h - _cfg.SnowBuildHours), RainTo = Math.Min(24f, h + 6f) };
                return new WeatherDay { Kind = k, RainFrom = rain ? Math.Max(0f, h - 0.5f) : -1f, RainTo = rain ? Math.Min(24f, h + 2f) : -1f };
            }
        }

        public WeatherNow Now => At((float)LocalNow.TimeOfDay.TotalHours, Today);

        /// <summary>Trời ở giờ `hour` của ngày `d`.</summary>
        public WeatherNow At(float hour, WeatherDay d)
        {
            var w = new WeatherNow { Day = d.Kind };
            float baseCloud = d.Kind == WeatherKind.Sunny ? 0.05f : d.Kind == WeatherKind.Cloudy ? 0.55f : d.Kind == WeatherKind.Drizzle ? 0.45f : 0.3f;
            float rainCloud = d.Kind == WeatherKind.Showers ? 1f : 0.85f;
            w.Cloud01 = baseCloud;
            if (d.Rainy)
            {
                w.Raining = hour >= d.RainFrom && hour < d.RainTo;
                if (w.Raining)
                {
                    w.Rain01 = d.Kind == WeatherKind.Showers ? 1f : 0.45f;
                    w.Cloud01 = rainCloud;
                }
                else if (hour < d.RainFrom && hour > d.RainFrom - 1f)   // mây kéo tới trước cơn mưa
                    w.Cloud01 = baseCloud + (rainCloud - baseCloud) * (1f - (d.RainFrom - hour));
                else if (hour >= d.RainTo && hour < d.RainTo + 0.5f)   // tạnh dần
                    w.Cloud01 = rainCloud + (baseCloud - rainCloud) * ((hour - d.RainTo) / 0.5f);
                w.Rainbow = !w.Raining && hour >= d.RainTo && hour < d.RainTo + _cfg.RainbowHours && hour >= _cfg.DayFrom && hour < _cfg.DayTo;
            }
            if (d.Snowy)
            {
                w.Snowing = hour >= d.RainFrom && hour < d.RainTo;
                w.Snow01 = SnowCover(hour, d);
                w.Cloud01 = w.Snowing ? 0.75f : hour >= d.RainTo ? Math.Max(0.15f, 0.75f - 0.6f * (hour - d.RainTo)) : 0.45f;
            }
            if (RainbowForDebug && !w.Raining) w.Rainbow = true;
            return w;
        }

        /// <summary>Tuyết phủ đất 0..1 ở giờ `hour` ngày `d`: dày dần khi rơi, ngừng rơi thì tan dần.</summary>
        public float SnowCover(float hour, WeatherDay d)
        {
            if (!d.Snowy || hour < d.RainFrom) return 0f;
            float build = Math.Max(0.1f, _cfg.SnowBuildHours);
            if (hour < d.RainTo) return Clamp01(0.25f + (hour - d.RainFrom) / build);
            return Clamp01(1f - (hour - d.RainTo) / Math.Max(0.1f, _cfg.SnowMeltHours));
        }

        /// <summary>
        /// Ánh sáng vườn khi có mây / mưa (View gọi trên ánh sáng theo giờ của <see cref="DayCycle"/>): nắng yếu đi + bóng nhạt theo mây,
        /// màu nắng / ánh sáng môi trường / sương ngả xám (giữ gần đủ độ sáng để mặt bé vẫn rõ), mưa thì sương hơi xanh và chim im.
        /// Trả bản sao, không sửa `light`. Không mây không mưa: y nguyên.
        /// </summary>
        public static DayLight Shade(DayLight light, WeatherNow w)
        {
            if (light == null) return null;
            DayLight s = light.Clone();
            float c = Clamp01(w.Cloud01), r = Clamp01(w.Rain01);
            float snow = Clamp01(w.Snow01);
            if (c <= 0f && r <= 0f && snow <= 0f) return s;
            s.SunIntensity = light.SunIntensity * (1f - 0.55f * c);
            s.ShadowStrength = light.ShadowStrength * (1f - 0.75f * c);
            s.SunColor = Grey(light.SunColor, 0.5f * c, 1f, 0f);
            s.AmbientSky = Grey(light.AmbientSky, 0.45f * c, 1f - 0.08f * c, r);
            s.AmbientEquator = Grey(light.AmbientEquator, 0.45f * c, 1f - 0.05f * c, r);
            s.AmbientSky = new Rgb(s.AmbientSky.R * (1f + 0.12f * snow), s.AmbientSky.G * (1f + 0.12f * snow), s.AmbientSky.B * (1f + 0.12f * snow));
            // tuyết hắt sáng ngược lên: mặt dưới của mọi thứ sáng và hơi xanh hơn
            s.AmbientGround = Grey(light.AmbientGround, Math.Max(0.4f * c, 0.7f * snow), 1f + 0.45f * snow, snow);
            s.Fog = Grey(light.Fog, 0.6f * c, 1f - 0.12f * c - 0.08f * r, r);
            s.Birds = light.Birds * Math.Max(0f, 1f - 0.3f * c - 0.7f * r - (w.Snowing ? 0.3f : 0f));
            return s;
        }

        /// <summary>Kéo màu về xám cùng độ sáng (t), nhân độ sáng (k); `blue` 0..1 = ngả xanh lạnh như trời mưa.</summary>
        private static Rgb Grey(Rgb c, float t, float k, float blue)
        {
            float y = c.Luma;
            Rgb g = Rgb.Lerp(c, new Rgb(y * (1f - 0.04f * blue), y, y * (1f + 0.06f * blue)), t);
            return new Rgb(g.R * k, g.G * k, g.B * k);
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        /// <summary>Độ ướt của đất / vũng nước (0..1) ở giờ `hour` ngày `d`: đang mưa = 1, tạnh rồi khô dần trong `RainWaterHours` giờ.</summary>
        public float Wetness(float hour, WeatherDay d)
        {
            if (!d.Rainy || hour < d.RainFrom) return 0f;
            if (hour < d.RainTo) return Clamp01((hour - d.RainFrom) / 0.25f);   // mưa 15 phút là đọng vũng
            float dry = Math.Max(0.1f, _cfg.RainWaterHours);
            return Clamp01(1f - (hour - d.RainTo) / dry);
        }

        /// <summary>
        /// Độ gắt của nắng 0..1 ở giờ `hour` khi trời `w`: gắt nhất giữa trưa, trời quang; nhiều mây thì dịu hẳn, mưa thì 0.
        /// Từ <see cref="WeatherComfort.HotSun"/> trở lên là nắng gắt (bé tìm râm hoặc nằm phơi nắng tùy bộ não).
        /// </summary>
        public float SunHeat(float hour, WeatherNow w)
        {
            if (w.Raining || w.Snowing || w.Snow01 > 0.3f) return 0f;
            float t = (hour - _cfg.HeatPeak) / Math.Max(0.5f, _cfg.HeatHalfWidth);
            float bell = Clamp01(1f - t * t);
            return bell * Clamp01(1f - w.Cloud01 * 1.1f);
        }

        /// <summary>Độ gắt của nắng bây giờ.</summary>
        public float SunHeatNow => SunHeat((float)LocalNow.TimeOfDay.TotalHours, Now);

        /// <summary>Độ ướt bây giờ (theo giờ máy, bảng DEV ép thì theo bảng DEV).</summary>
        public float WetnessNow => Wetness((float)LocalNow.TimeOfDay.TotalHours, Today);

        /// <summary>Dòng dự báo hôm nay (sổ tay / hòm thư): "Mưa phùn từ 14 giờ tới 17 giờ".</summary>
        public string Forecast
        {
            get
            {
                WeatherDay d = Today;
                if (!d.Rainy && !d.Snowy) return Name(d.Kind);
                return Name(d.Kind) + " từ " + Clock(d.RainFrom) + " tới " + Clock(d.RainTo);
            }
        }

        /// <summary>
        /// Gọi đều đặn khi đang ở vườn (mỗi giây): trời đổi thì báo View; đang mưa (hoặc hôm nay đã mưa xong) thì tưới vườn rau;
        /// bé phản ứng khi trời đổ mưa / có cầu vồng. Trả true nếu trời vừa đổi.
        /// </summary>
        public bool Update()
        {
            DateTime local = LocalNow;
            string day = local.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            WeatherDay d = Today;
            WeatherNow now = At((float)local.TimeOfDay.TotalHours, d);
            WaterFarm(d, now, local, day);
            bool newDay = _lastDay != day;
            bool started = now.Raining && (!_hasLast || !_last.Raining || newDay);
            bool stopped = _hasLast && _last.Raining && !now.Raining && !newDay;
            bool bow = now.Rainbow && (!_hasLast || !_last.Rainbow);
            bool snow = now.Snowing && (!_hasLast || !_last.Snowing || newDay);
            bool changed = !_hasLast || newDay || started || stopped || bow || snow || _last.Snowing != now.Snowing || _last.Rainbow != now.Rainbow;
            bool first = !_hasLast;
            _hasLast = true;
            _last = now;
            _lastDay = day;
            if (!changed) return false;
            if (started && !first) React(true);   // vừa mở game giữa cơn mưa: không tính là "trời đổ mưa"
            if (started) Remember(MemoryKind.FirstRain);
            if (snow && !first && _pets != null && _pets.HasPet && !_pets.Current.IsSleeping) _pets.Care(NeedType.Mood, _cfg.RainbowMood);   // tuyết đầu: bé nào cũng thích
            if (bow)
            {
                Remember(MemoryKind.Rainbow);
                if (!first && _pets != null && _pets.HasPet && !_pets.Current.IsSleeping) _pets.Care(NeedType.Mood, _cfg.RainbowMood);
            }
            _log?.Info("[PawAI] Thời tiết: " + Name(now.Day) + (now.Raining ? " · đang mưa" : now.Snowing ? " · tuyết đang rơi" : "") + (now.Rainbow ? " · cầu vồng" : ""));
            _bus?.Publish(new WeatherChanged(now, started, stopped, bow, snow));
            return true;
        }

        /// <summary>Mưa tưới vườn rau: đang mưa thì đất ẩm thêm; mưa đã tạnh hôm nay (lúc tắt game) thì ẩm tới sau giờ tạnh.</summary>
        private void WaterFarm(WeatherDay d, WeatherNow now, DateTime local, string day)
        {
            if (Farm == null || !d.Rainy) return;
            DateTime utcNow = _time.UtcNow;
            if (now.Raining)
            {
                Farm.WaterAllUntil(utcNow.AddHours(_cfg.RainSoilHours), "mưa tưới vườn rau");
                return;
            }
            float h = (float)local.TimeOfDay.TotalHours;
            if (h < d.RainTo || _wateredDay == day) return;
            _wateredDay = day;
            DateTime until = utcNow.AddHours(d.RainTo + _cfg.RainSoilHours - h);
            if (until > utcNow) Farm.WaterAllUntil(until, "đất còn ướt sau mưa");
        }

        /// <summary>Trời đổ mưa: bé thích mưa vui thêm, bé ghét ướt buồn xíu (đang ngủ / ốm thì thôi).</summary>
        private void React(bool rainStarted)
        {
            if (!rainStarted || _pets == null || !_pets.HasPet) return;
            PetData p = _pets.Current;
            if (p.IsSleeping) return;
            int taste = RainTaste(p.Hidden?.Personality ?? Personality.Calm);
            if (taste > 0) _pets.Care(NeedType.Mood, _cfg.RainLoverMood);
            else if (taste < 0) _pets.Spend(NeedType.Mood, _cfg.RainHaterMood);
        }

        private void Remember(MemoryKind kind)
        {
            if (_pets == null || !_pets.HasPet || MemoryLog.Has(_pets.Bond, kind)) return;
            MemoryLog.Record(_pets, _bus, _time.UtcNow, kind);
        }

        private static string Clock(float h)
        {
            int hh = (int)Math.Floor(h), mm = (int)Math.Round((h - hh) * 60f);
            if (mm == 60)
            {
                hh++;
                mm = 0;
            }
            return mm == 0 ? hh + " giờ" : hh + " giờ " + mm.ToString("00", CultureInfo.InvariantCulture);
        }

        /// <summary>FNV-1a 32 bit (cố định trên mọi máy).</summary>
        private static uint Hash(string s)
        {
            uint h = 2166136261U;
            foreach (char c in s)
            {
                h ^= c;
                h *= 16777619U;
            }
            return h;
        }
    }
}
