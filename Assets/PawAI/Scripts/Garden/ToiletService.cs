using System;
using System.Numerics;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    public sealed class ToiletConfig
    {
        /// <summary>Thức thì cứ bấy nhiêu giờ bé buồn đi 1 lần; ngủ thì chậm lại (nhân SleepRate).</summary>
        public float AwakeHours = 5f;
        public float SleepRate = 0.3f;

        /// <summary>Bé quen hẳn góc cát sau bấy nhiêu ngày đi đúng chỗ. Ngày nào có góc cát bé cũng tự học thêm chút (NaturalPerDay ngày).</summary>
        public float LearnDays = 7f;
        public float NaturalPerDay = 0.15f;

        /// <summary>Góc cát bẩn tới mức này thì bé chê, đi ra cỏ (mèo sạch sẽ). Có ruồi từ mức FlyDirt.</summary>
        public int RefuseDirt = 5;
        public int FlyDirt = 3;

        /// <summary>Vệt bậy để lâu hơn bấy nhiêu giờ: có ruồi, bé bẩn dần và kém vui (không ốm: không kéo dưới mức sàn).</summary>
        public float MessFlyHours = 0.25f;
        public float MessHygienePerHour = 3f, MessMoodPerHour = 2f;
        public float FloorHygiene = 35f, FloorMood = 35f;
        public int MaxMess = 6;
    }

    /// <summary>Bé vừa đi vệ sinh xong (view báo về, ToiletService ghi lại).</summary>
    public readonly struct ToiletDone
    {
        public readonly bool Sand, Covered;
        public ToiletDone(bool sand, bool covered) { Sand = sand; Covered = covered; }
    }

    /// <summary>
    /// Bé đi vệ sinh (16/12, Dat): bé buồn đi vài lần mỗi ngày. Lúc đầu mèo con đi bậy trên cỏ, bạn chạm để dọn. Lúc bé tỏ ý muốn đi mà bạn chạm
    /// góc cát thì bé ra góc cát; đi đúng chỗ khoảng 1 tuần là bé tự ra góc cát (mèo / hổ / cáo còn cào cát lấp lại). Góc cát bẩn dần, bạn cào sạch
    /// mỗi ngày; bẩn quá bé chê, đi ra cỏ. Không dọn thì có ruồi, bé bẩn dần + kém vui nhưng KHÔNG ốm. Thuần C#, không Unity.
    /// </summary>
    public sealed class ToiletService
    {
        private readonly PetService _pets;
        private readonly ITimeProvider _time;
        private readonly EventBus _bus;
        private readonly ToiletConfig _cfg;
        private readonly Func<DateTime, DateTime> _toLocal;
        private bool _guided;

        public ToiletService(PetService pets, ITimeProvider time, EventBus bus, ToiletConfig cfg = null, Func<DateTime, DateTime> toLocal = null)
        {
            _pets = pets;
            _time = time;
            _bus = bus;
            _cfg = cfg ?? new ToiletConfig();
            _toLocal = toLocal ?? (utc => utc.ToLocalTime());
        }

        public ToiletConfig Config => _cfg;

        public ToiletData Data
        {
            get
            {
                if (_pets == null || !_pets.HasPet) return null;
                PetData p = _pets.Current;
                if (p.Toilet == null) p.Toilet = new ToiletData { UpdatedUtc = _time.UtcNow, LastRakeUtc = _time.UtcNow };
                if (p.Toilet.Mess == null) p.Toilet.Mess = new System.Collections.Generic.List<ToiletMess>();
                return p.Toilet;
            }
        }

        /// <summary>Loài có cào cát lấp lại không (tuỳ tập tính: mèo, hổ, cáo lấp; chó, chim... không).</summary>
        public static bool Covers(Species s) => s == Species.Cat || s == Species.Tiger || s == Species.Fox;

        /// <summary>0..1: bé quen góc cát tới đâu.</summary>
        public float Learned
        {
            get
            {
                ToiletData d = Data;
                return d == null ? 0f : LearnedOf(d, _cfg);
            }
        }

        // ---- luật dùng chung với lúc bạn vắng (AwayLife, GDD G107) ----

        public static float LearnedOf(ToiletData d, ToiletConfig cfg) => Math.Min(1f, (d.SandDays + d.Days * cfg.NaturalPerDay) / Math.Max(1f, cfg.LearnDays));

        public static float UrgeGain(double hours, bool sleeping, ToiletConfig cfg) => (float)(hours * (sleeping ? cfg.SleepRate : 1f) / Math.Max(0.1f, cfg.AwakeHours));

        /// <summary>Sang ngày mới: thêm 1 ngày có góc cát.</summary>
        public static void DayPassed(ToiletData d, DateTime local)
        {
            string day = local.ToString("yyyy-MM-dd");
            if (d.LastDay == day) return;
            if (d.LastDay != null) d.Days++;
            d.LastDay = day;
        }

        /// <summary>Vệt bậy để lâu làm bé bẩn + kém vui dần. `madeBefore` = chỉ tính các bãi có từ trước lúc này.</summary>
        public static void Smell(ToiletData d, PetNeeds n, DateTime now, double hours, ToiletConfig cfg, DateTime? madeBefore = null)
        {
            int stale = 0;
            foreach (ToiletMess m in d.Mess ?? new System.Collections.Generic.List<ToiletMess>())
                if ((now - m.AtUtc).TotalHours >= cfg.MessFlyHours && (!madeBefore.HasValue || m.AtUtc <= madeBefore.Value)) stale++;
            if (stale == 0) return;
            float k = (float)hours * Math.Min(3, stale);
            if (n.Hygiene > cfg.FloorHygiene) n.Set(NeedType.Hygiene, Math.Max(cfg.FloorHygiene, n.Hygiene - k * cfg.MessHygienePerHour));
            if (n.Mood > cfg.FloorMood) n.Set(NeedType.Mood, Math.Max(cfg.FloorMood, n.Mood - k * cfg.MessMoodPerHour));
        }

        /// <summary>Bé đang buồn đi (GardenChores hỏi).</summary>
        public bool Urgent
        {
            get
            {
                Update();
                ToiletData d = Data;
                return d != null && d.Urge >= 1f && !_pets.Current.IsSleeping;
            }
        }

        public bool SandDirty => (Data?.Dirt ?? 0) >= _cfg.FlyDirt;
        public bool SandRefused => (Data?.Dirt ?? 0) >= _cfg.RefuseDirt;
        public int MessCount => Data?.Mess.Count ?? 0;

        /// <summary>Bạn chạm góc cát lúc bé đang tỏ ý muốn đi: lần này bé ra góc cát.</summary>
        public void Guide() => _guided = true;
        public bool Guided => _guided;

        /// <summary>Lần này bé đi đâu: true = góc cát. Bạn dẫn, hoặc bé đã quen (roll &lt; Learned); góc cát bẩn quá thì bé chê.</summary>
        public bool ChooseSand(double roll)
        {
            if (SandRefused) return false;
            return _guided || roll < Learned;
        }

        /// <summary>Tính buồn đi tới bây giờ (thức tăng nhanh, ngủ tăng chậm; tắt app lâu không dồn quá 1). Vệt bậy để lâu làm bé bẩn + kém vui.</summary>
        public void Update()
        {
            ToiletData d = Data;
            if (d == null) return;
            DateTime now = _time.UtcNow;
            if (now <= d.UpdatedUtc) return;
            double hours = Math.Min(12.0, (now - d.UpdatedUtc).TotalHours);
            d.UpdatedUtc = now;
            PetData p = _pets.Current;
            d.Urge = Math.Min(1f, d.Urge + UrgeGain(hours, p.IsSleeping, _cfg));
            DayPassed(d, _toLocal(now));
            Smell(d, p.Needs, now, hours, _cfg);
        }

        /// <summary>Vệt bậy này đã có ruồi chưa (để lâu).</summary>
        public bool Flies(ToiletMess m) => m != null && (_time.UtcNow - m.AtUtc).TotalHours >= _cfg.MessFlyHours;

        /// <summary>Bé đi xong ở góc cát (sand) hoặc trên cỏ ở `at`. Trả bãi mới trên cỏ (null nếu góc cát hoặc đã đầy).</summary>
        public ToiletMess Went(bool sand, Vector2 at)
        {
            Update();
            ToiletData d = Data;
            if (d == null) return null;
            DateTime now = _time.UtcNow;
            d.Urge = 0f;
            _guided = false;
            ToiletMess mess = null;
            bool covered = false;
            if (sand)
            {
                d.Dirt++;
                string day = _toLocal(now).ToString("yyyy-MM-dd");
                if (d.LastSandDay != day)
                {
                    d.SandDays++;
                    d.LastSandDay = day;
                }
                covered = Covers(SpeciesCatalog.Of(_pets.Current.Dna).Id);
            }
            else if (d.Mess.Count < _cfg.MaxMess)
            {
                mess = new ToiletMess { X = at.X, Y = at.Y, AtUtc = now };
                d.Mess.Add(mess);
            }
            _pets.Save();
            _bus?.Publish(new ToiletDone(sand, covered));
            _bus?.Publish(new PetDeed(sand ? DeedKind.ToiletSand : DeedKind.ToiletGrass));
            return mess;
        }

        /// <summary>DEV: bé buồn đi ngay / đã quen góc cát (learned = số ngày đi đúng chỗ).</summary>
        public void DebugSet(float urge, int sandDays = -1)
        {
            ToiletData d = Data;
            if (d == null) return;
            d.Urge = Math.Max(0f, Math.Min(1f, urge));
            d.UpdatedUtc = _time.UtcNow;
            if (sandDays >= 0) d.SandDays = sandDays;
            if (sandDays == 0) d.Days = 0;
        }

        /// <summary>Bạn dọn bãi bậy thứ i.</summary>
        public bool Clean(int i)
        {
            ToiletData d = Data;
            if (d == null || i < 0 || i >= d.Mess.Count) return false;
            d.Mess.RemoveAt(i);
            _pets.Save();
            return true;
        }

        /// <summary>Bạn cào sạch góc cát. false = góc cát đang sạch.</summary>
        public bool Rake()
        {
            ToiletData d = Data;
            if (d == null || d.Dirt <= 0) return false;
            d.Dirt = 0;
            d.LastRakeUtc = _time.UtcNow;
            _pets.Save();
            return true;
        }
    }
}
