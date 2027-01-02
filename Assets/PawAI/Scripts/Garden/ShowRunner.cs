using System;
using PawAI.Core;

namespace PawAI.Garden
{
    /// <summary>
    /// Chạy 1 kịch bản pháo hoa / đèn trời theo thời gian (C# thuần): nhịp nào tới lượt, bé đã tới chỗ chưa, bao giờ hết. Máy quay và bé cùng đọc ở đây nên bé có bị gọi
    /// đi giữa chừng thì cảnh vẫn tự chạy tới hết.
    /// </summary>
    public sealed class ShowRunner
    {
        /// <summary>Bé chạy quá chừng này giây mà chưa tới chỗ (vướng đường) thì coi như đã tới: kịch bản không bao giờ đứng hình.</summary>
        public const float ArriveLimit = 6f;

        /// <summary>Nhịp cuối giữ bao lâu rồi máy quay về góc quen (giây).</summary>
        public const float Outro = 2.6f;

        public readonly ShowScript Script;

        private readonly float _pace;
        private float _sinceBeat, _sinceMove, _sinceArrive = -1f, _sinceEnd = -1f;

        public ShowRunner(ShowScript script, float pace = 1f)
        {
            Script = script;
            _pace = Math.Max(0.1f, pace);
            Acting = script.Beats[0];
            Cam = Acting.Cam;
        }

        /// <summary>Nhịp bé đang diễn (bỏ qua các nhịp chỉ đổi góc máy).</summary>
        public ShowBeat Acting { get; private set; }

        public int Index { get; private set; }

        /// <summary>Góc máy kịch bản muốn lúc này.</summary>
        public ShowCam Cam { get; private set; }

        /// <summary>Đổi mỗi lần có nhịp bé diễn mới (GardenHabits so số này để biết mà làm động tác mới).</summary>
        public int ActSerial { get; private set; } = 1;

        /// <summary>Đổi mỗi lần kịch bản cắt sang góc mới.</summary>
        public int CamSerial { get; private set; } = 1;

        /// <summary>Bé đã tới chỗ của nhịp đang diễn.</summary>
        public bool Arrived => _sinceArrive >= 0f;

        /// <summary>Bé đã vào chỗ mở màn: châm ngòi được rồi.</summary>
        public bool Ready { get; private set; }

        /// <summary>Diễn xong, trả máy quay.</summary>
        public bool Over { get; private set; }

        /// <summary>
        /// Mỗi khung hình: `bangs` = số tiếng nổ đã có, `finished` = quả cuối đã tắt / đèn đã hóa sao, `atSpot` = bé đang đứng đúng chỗ (không có bé thì true).
        /// </summary>
        public void Step(float dt, int bangs, bool finished, bool atSpot)
        {
            if (Over) return;
            _sinceBeat += dt;
            _sinceMove += dt;
            if (_sinceArrive >= 0f) _sinceArrive += dt;
            else if (atSpot || _sinceMove > ArriveLimit) _sinceArrive = 0f;
            if (Arrived && Index == 0) Ready = true;
            if (finished) _sinceEnd = _sinceEnd < 0f ? 0f : _sinceEnd + dt;
            ShowBeat[] beats = Script.Beats;
            for (int guard = 0; guard < beats.Length; guard++)
            {
                int next = Index + 1;
                if (next >= beats.Length) break;
                if (!Due(beats[next], bangs))
                {
                    next = Jump(bangs);   // bé chạy chưa tới mà đã nổ tới nhịp sau nữa: nhảy thẳng tới đó cho khớp tiếng nổ
                    if (next < 0) break;
                }
                Enter(next);
            }
            if (Index == beats.Length - 1 && _sinceEnd >= 0f && _sinceBeat >= Outro + (Acting.Go != ShowSpot.Stay && !Arrived ? 2f : 0f)) Over = true;
        }

        private bool Due(ShowBeat b, int bangs)
        {
            switch (b.Cue)
            {
                case ShowCue.After: return _sinceBeat >= b.N / _pace;
                case ShowCue.Arrived: return _sinceArrive >= b.N;
                case ShowCue.Bang: return bangs >= b.N || _sinceEnd >= 0f;
                default: return _sinceEnd >= b.N;
            }
        }

        private int Jump(int bangs)
        {
            ShowBeat[] beats = Script.Beats;
            for (int i = beats.Length - 1; i > Index + 1; i--)
            {
                ShowBeat b = beats[i];
                if (!b.CamOnly && (b.Cue == ShowCue.Bang || b.Cue == ShowCue.End) && Due(b, bangs)) return i;
            }
            return -1;
        }

        private void Enter(int i)
        {
            Index = i;
            ShowBeat b = Script.Beats[i];
            _sinceBeat = 0f;
            if (!b.CamOnly)
            {
                Acting = b;
                ActSerial++;
                _sinceMove = 0f;
                _sinceArrive = b.Go == ShowSpot.Stay ? 0f : -1f;
            }
            if (b.Cam == ShowCam.Keep) return;
            Cam = b.Cam;
            CamSerial++;
        }
    }
}
