using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Online
{
    /// <summary>
    /// Vườn nhà chạy ngay trong máy (G116): qua nhà hàng xóm của game, qua nhà bạn lúc máy chủ không mở được vườn, hoặc ngồi nhà chờ hàng xóm khi chơi không mạng.
    /// Cùng bộ luật <see cref="ParkHall"/> với máy chủ nên bé cư xử y như nhau.
    /// </summary>
    public sealed class LocalYard : IParkSource
    {
        private const string Mine = "me";

        private readonly ParkHall _hall;
        private readonly Queue<ParkMsg> _in = new Queue<ParkMsg>();
        private readonly Func<int> _company;
        private readonly IRandom _rng;
        private string _at;
        private double _now, _companyAt;

        /// <param name="host">Bé của nhà mình sắp qua (null = đang ngồi nhà mình, hoặc nhà đó chưa có bé).</param>
        /// <param name="bond">Bậc thân của bé mình với bé nhà này.</param>
        /// <param name="company">Hàng xóm khác cũng ghé nhà này (số hiệu, -1 = không có ai); null = không có khách nào khác.</param>
        public LocalYard(IRandom rng, GameConfig cfg, Func<DateTime> utc, ParkPet host = null, int bond = 0, Func<int> company = null)
        {
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            _company = company;
            _hall = new ParkHall(rng, null, null)
            {
                HostCard = _ => host?.Copy(),
                BondOf = (a, b) => a == Mine && b == _at || b == Mine && a == _at ? bond : 0,
                NearCard = who => Town.Known(who, utc()) ? ParkCards.OfTown(who, utc(), cfg) : null,
            };
        }

        public bool Live => false;
        public bool Ready => true;
        public event Action<ParkMsg> Got;

        public void Send(ParkMsg m)
        {
            switch (m.T)
            {
                case ParkMsg.Visit:
                    _at = m.Home;
                    _hall.Visit(Mine, _at, ParkCards.OfYard(m.Ticket, "Bạn"), _in.Enqueue, _now);
                    _companyAt = _now + 20.0 + 70.0 * _rng.NextDouble();
                    if (_company != null && _rng.NextDouble() < 0.35) Company();
                    break;
                case ParkMsg.AtHome:
                    _at = null;
                    _hall.AtHome(Mine, ParkCards.OfYard(m.Ticket, "Bạn"), m.X, m.Z, _in.Enqueue, _now);
                    break;
                default:
                    _hall.On(Mine, m, _now);
                    break;
            }
        }

        /// <summary>Ở nhà mình: cổng vừa đóng, khách chơi nốt rồi về.</summary>
        public void SendHome() => _hall.SendHome(Mine, _now);

        public int Guests => _hall.GuestsOf(_at ?? Mine);

        private void Company()
        {
            int who = _company();
            if (who >= 0) _hall.Bring(_at, who, _now);
        }

        public void Update(float dt)
        {
            _now += dt;
            if (_company != null && _at != null && _now >= _companyAt)
            {
                _companyAt = _now + 60.0 + 120.0 * _rng.NextDouble();
                if (_hall.GuestsOf(_at) < 3) Company();
            }
            _hall.Tick(_now);
            while (_in.Count > 0) Got?.Invoke(_in.Dequeue());
        }
    }
}
