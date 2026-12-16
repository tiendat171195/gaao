using System;

namespace PawAI.Battle
{
    /// <summary>
    /// Đếm ngược đầu trận (Dat 16/12: Leo tháp chưa xong giới thiệu đã lao vào đánh): chờ phần giới thiệu (màn VS / tên ải) chạy xong,
    /// rồi 3 · 2 · 1 · "ĐÁNH!". Tới lúc "ĐÁNH!" hai bên đứng yên, trận chưa chạy, chạm / nút chưa nhận.
    /// C# thuần: màn trận gọi <see cref="Tick"/> mỗi frame và hiện số theo nhịp trả về.
    /// </summary>
    public sealed class FightCountdown
    {
        /// <summary>Mỗi số đứng bao lâu (giây).</summary>
        public const float DefaultBeat = 0.75f;

        private readonly float _intro, _beat;
        private float _t;
        private int _shown = -1;   // nhịp đã báo gần nhất: -1 = chưa báo, 3/2/1, 0 = đã "ĐÁNH!"

        public FightCountdown(float introSeconds, float beatSeconds = DefaultBeat)
        {
            _intro = Math.Max(0f, introSeconds);
            _beat = Math.Max(0.05f, beatSeconds);
        }

        public float IntroSeconds => _intro;
        public float BeatSeconds => _beat;
        public float TotalSeconds => _intro + 3f * _beat;
        public float Elapsed => _t;

        /// <summary>Còn đang chiếu phần giới thiệu (chưa tới số 3).</summary>
        public bool InIntro => _t < _intro;

        /// <summary>Đã "ĐÁNH!": trận chạy, nhận lệnh.</summary>
        public bool Done => _t >= TotalSeconds;

        /// <summary>Số đang đếm (3, 2, 1); 0 = đang giới thiệu hoặc đã xong.</summary>
        public int Number
        {
            get
            {
                if (InIntro || Done) return 0;
                int n = 3 - (int)((_t - _intro) / _beat);
                return n < 1 ? 1 : n > 3 ? 3 : n;
            }
        }

        /// <summary>
        /// Tiến <paramref name="dt"/> giây. Trả về nhịp vừa sang: 3 / 2 / 1 = hiện số đó, 0 = hiện "ĐÁNH!" (trận bắt đầu ngay frame này),
        /// -1 = không có gì mới. "ĐÁNH!" chỉ trả về đúng 1 lần.
        /// </summary>
        public int Tick(float dt)
        {
            if (_shown == 0) return -1;
            if (dt > 0f) _t += dt;
            if (InIntro) return -1;
            int beat = Done ? 0 : Number;
            if (beat == _shown) return -1;
            _shown = beat;
            return beat;
        }

        /// <summary>Bỏ qua phần còn lại: lần <see cref="Tick"/> sau trả về 0 ("ĐÁNH!").</summary>
        public void Skip()
        {
            if (_t < TotalSeconds) _t = TotalSeconds;
        }
    }
}
