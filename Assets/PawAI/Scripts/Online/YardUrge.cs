using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Online
{
    /// <summary>
    /// G116 · Ý riêng của bé mình lúc vườn có khách (C# thuần): được rủ thì nhận lời nếu đang rảnh, đứng không một lúc thì tự rủ bé khác hoặc đi dạo quanh. Người chơi vừa bấm gì
    /// thì bé chờ, không chen ngang. Trò nào là theo tính nết của bé.
    /// </summary>
    public sealed class YardUrge
    {
        private readonly ParkSession _s;
        private readonly IRandom _rng;
        private readonly Func<Manner> _manner;
        private float _idle, _next, _answer = -1f, _look;
        private int _greet = -1;

        public YardUrge(ParkSession session, IRandom rng, Func<Manner> manner)
        {
            _s = session ?? throw new ArgumentNullException(nameof(session));
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            _manner = manner;
            _next = Roll(5f, 9f);
            if (session.Hosting) session.Came += p => _greet = p.N;   // có khách tới: ra chào
        }

        /// <summary>Lúc này bé chơi được không: null = được, ParkMsg.Asleep = đang ngủ, "" = đang bận việc khác.</summary>
        public Func<string> Busy { get; set; }

        /// <summary>Bé mình đang đứng đâu (null = đang đi dở): để biết có vướng bãi cặp khác đang chơi không.</summary>
        public Func<Vector2?> At { get; set; }

        /// <summary>Đi dạo tới đây (khách đi dạo trong vườn bạn; ở nhà thì bé tự sống, không cần).</summary>
        public event Action<Vector2> Stroll;

        private float Roll(float a, float b) => a + (b - a) * (float)_rng.NextDouble();

        /// <summary>Người chơi vừa bảo bé làm gì đó: chờ một lúc rồi bé mới tự ý.</summary>
        public void Touch()
        {
            _idle = 0f;
            _next = Roll(14f, 22f);
        }

        public void Tick(float dt)
        {
            if (!_s.Online)
            {
                _answer = -1f;
                _idle = 0f;
                return;
            }
            string busy = Busy?.Invoke();
            if (_s.Inviter >= 0)
            {
                if (_answer < 0f) _answer = Roll(0.6f, 1.5f);
                if ((_answer -= dt) > 0f) return;
                _answer = -1f;
                _s.Answer(busy == null, string.IsNullOrEmpty(busy) ? null : busy);
                _idle = 0f;
                return;
            }
            _answer = -1f;
            if (_s.PlayOf(_s.Me) != null)
            {
                _idle = 0f;
                _next = _s.Hosting ? Roll(18f, 40f) : Roll(4f, 8f);   // chơi xong: nghỉ chút rồi mới rủ tiếp; ở nhà bé còn việc khác
                return;
            }
            if (_s.Asked >= 0 || busy != null) return;
            _idle += dt;
            if (_greet >= 0 && _idle > 1.2f)
            {
                int who = _greet;
                _greet = -1;
                if (_s.Find(who) != null && _s.PlayOf(who) == null) _s.Ask(who, YardPlan.Greet);
                return;
            }
            if (!_s.Hosting && (_look -= dt) <= 0f)   // cặp khác vừa ra bãi mình đang đứng: lùi ra mép ngồi xem
            {
                _look = 0.8f;
                var busyGrounds = new List<int>();
                foreach (ParkPlayInfo p in _s.Plays) busyGrounds.Add(p.Ground);
                if (At?.Invoke() is Vector2 at && YardPlan.StepAside(at, busyGrounds) is Vector2 aside)
                {
                    Stroll?.Invoke(aside);
                    return;
                }
            }
            if (_idle < _next) return;
            _idle = 0f;
            _next = _s.Hosting ? Roll(20f, 45f) : Roll(6f, 12f);
            if (!_s.Hosting && _rng.NextDouble() < 0.35)
            {
                Vector2[] to = _s.Place.Strolls;
                Stroll?.Invoke(to[_rng.Next(to.Length)] + new Vector2(Roll(-0.6f, 0.6f), Roll(-0.6f, 0.6f)));
                return;
            }
            var free = new List<int>();
            foreach (ParkPet p in _s.Pets)
            {
                if (p.N == _s.Me || _s.PlayOf(p.N) != null) continue;
                free.Add(p.N);
                if (p.Host) free.Add(p.N);   // bé chủ nhà được rủ nhiều hơn
            }
            if (free.Count == 0) return;
            _s.Ask(free[_rng.Next(free.Count)], ParkCards.Favorite(_manner?.Invoke(), _s.Place, _s.MatchBusy, _rng));
        }
    }
}
