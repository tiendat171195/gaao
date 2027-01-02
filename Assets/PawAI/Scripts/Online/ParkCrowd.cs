using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Online
{
    /// <summary>Hàng xóm nào ra công viên, bao giờ về. <see cref="ParkHall"/> lo chỗ đứng, người thật luôn được nhường chỗ trước.</summary>
    public interface IParkCrowd
    {
        /// <summary>Đang có `people` người thật thì nên có mấy bé hàng xóm.</summary>
        int Want(int people);

        /// <summary>Người thật vừa mở cổng công viên: đã có sẵn mấy bé đang chơi trong đó (còn lại lần lượt tới).</summary>
        int Already(int want);

        /// <summary>Bé tới kế tiếp; null = không có ai.</summary>
        ParkPet Next();

        /// <summary>Bé này tới giờ về chưa.</summary>
        bool Leaving(ParkPet p);

        /// <summary>Chịu chơi khi được rủ (0..1).</summary>
        float Willing(ParkPet p);

        void Left(ParkPet p);
    }

    /// <summary>Số bé cố định, không tự về (test luật của phòng).</summary>
    public sealed class FixedCrowd : IParkCrowd
    {
        private readonly Func<int, ParkPet> _make;
        private readonly int _fill;
        private int _next;

        public FixedCrowd(Func<int, ParkPet> make, int fill)
        {
            _make = make ?? throw new ArgumentNullException(nameof(make));
            _fill = Math.Min(fill, ParkPlan.Seats - 1);
        }

        public int Want(int people) => Math.Max(0, _fill - people);
        public int Already(int want) => 0;
        public ParkPet Next() => _make(_next++);
        public bool Leaving(ParkPet p) => false;
        public float Willing(ParkPet p) => 1f;
        public void Left(ParkPet p) { }
    }

    /// <summary>
    /// Người trong xóm (<see cref="Town"/>) đang dắt bé ra công viên đúng giờ này: tối đông, khuya vắng, hết giờ chơi thì chào rồi về, người khác tới.
    /// Bạn hàng xóm của người chơi được ưu tiên, nên bạn nào ghi "đang ở công viên" thì ra là gặp.
    /// </summary>
    public sealed class TownCrowd : IParkCrowd
    {
        private readonly Func<DateTime> _utc;
        private readonly IRandom _rng;
        private readonly GameConfig _cfg;
        private readonly int _quiet, _busy;
        private readonly Func<IEnumerable<int>> _friends;
        private readonly Dictionary<int, DateTime> _until = new Dictionary<int, DateTime>();   // đang ở công viên, ở tới lúc nào
        private readonly Dictionary<int, DateTime> _gone = new Dictionary<int, DateTime>();    // vừa về
        private List<int> _here = new List<int>();
        private DateTime _looked = DateTime.MinValue;

        /// <param name="quiet">Lúc khuya công viên có chừng bấy nhiêu bé (tính cả bé người thật).</param>
        /// <param name="busy">Lúc đông nhất có chừng bấy nhiêu bé.</param>
        /// <param name="friends">Số hiệu những hàng xóm đã là bạn (null = không biết).</param>
        public TownCrowd(Func<DateTime> utc, IRandom rng, GameConfig cfg, int quiet, int busy, Func<IEnumerable<int>> friends = null)
        {
            _utc = utc ?? throw new ArgumentNullException(nameof(utc));
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            _cfg = cfg ?? throw new ArgumentNullException(nameof(cfg));
            _quiet = Math.Min(quiet, ParkPlan.Seats - 1);
            _busy = Math.Max(_quiet, Math.Min(busy, ParkPlan.Seats - 1));   // luôn chừa 1 chỗ trống
            _friends = friends;
        }

        /// <summary>Giờ này công viên đông cỡ nào (0 = khuya vắng, 1 = tối đông nhất), theo giờ Việt Nam.</summary>
        public static float Busy(double hour)
        {
            for (int i = 1; i < Hours.Length; i++)
                if (hour <= Hours[i].Key)
                {
                    float k = (float)((hour - Hours[i - 1].Key) / (Hours[i].Key - Hours[i - 1].Key));
                    return Hours[i - 1].Value + (Hours[i].Value - Hours[i - 1].Value) * k;
                }
            return 0.3f;
        }

        private static readonly KeyValuePair<double, float>[] Hours =
        {
            H(0, 0.3f), H(2, 0f), H(5, 0f), H(6.5, 0.6f), H(9, 0.4f), H(11.5, 0.6f), H(12.5, 0.85f), H(14.5, 0.4f), H(16.5, 0.6f), H(18, 0.8f), H(20, 1f), H(22.3, 1f), H(24, 0.3f),
        };

        private static KeyValuePair<double, float> H(double hour, float busy) => new KeyValuePair<double, float>(hour, busy);

        public int Want(int people) => Math.Max(0, (int)Math.Round(_quiet + (_busy - _quiet) * Busy(Town.HourOf(_utc()))) - people);

        public int Already(int want) => (want * 2 + 2) / 3;

        public ParkPet Next()
        {
            DateTime now = _utc();
            int who = Pick(now);
            TownNow at = Town.At(who, now);
            DateTime until = at.Doing == TownDoing.Park ? at.UntilUtc : now.AddMinutes(3.0 + 5.0 * _rng.NextDouble());
            _until[who] = until < now.AddSeconds(100.0) ? now.AddSeconds(100.0 + 80.0 * _rng.NextDouble()) : until;
            return ParkCards.OfTown(who, now, _cfg);
        }

        private int Pick(DateTime now)
        {
            foreach (int id in new List<int>(_gone.Keys))
                if (now > _gone[id].AddMinutes(12.0)) _gone.Remove(id);
            bool Free(int id) => !_until.ContainsKey(id) && !_gone.ContainsKey(id);
            var known = new HashSet<int>(_friends?.Invoke() ?? Array.Empty<int>());
            foreach (int id in known)
                if (Free(id) && Town.At(id, now).Doing == TownDoing.Park) return id;
            if (now < _looked || now > _looked.AddSeconds(90.0))
            {
                _looked = now;
                _here = Town.Playing(now, TownDoing.Park);
            }
            List<int> free = _here.FindAll(Free);
            if (free.Count == 0) free = Town.Playing(now).FindAll(id => Free(id) && !known.Contains(id));   // khuya: ai còn thức thì ra (bạn thì không: mục Bạn bè đang ghi họ làm việc khác)
            if (free.Count > 0) return free[_rng.Next(free.Count)];
            for (int i = 0; ; i++)
            {
                int id = Town.IdAt(_rng.Next(Town.Size), now);
                if (i > 20 || Free(id) && !known.Contains(id)) return id;
            }
        }

        public bool Leaving(ParkPet p) => p.Who != null && _until.TryGetValue(p.Who.Value, out DateTime t) && _utc() >= t;

        public float Willing(ParkPet p)
        {
            if (p.Who == null) return 1f;
            if (_until.TryGetValue(p.Who.Value, out DateTime t) && _utc() > t.AddSeconds(-40.0)) return 0f;   // sắp về
            return 0.7f + 0.3f * Town.LifeOf(p.Who.Value).Social;
        }

        public void Left(ParkPet p)
        {
            if (p.Who == null || !_until.Remove(p.Who.Value)) return;
            _gone[p.Who.Value] = _utc();
        }
    }
}
