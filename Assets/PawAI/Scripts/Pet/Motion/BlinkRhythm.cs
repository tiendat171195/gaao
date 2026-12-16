using System;
using static PawAI.Pet.MotionMath;

namespace PawAI.Pet
{
    /// <summary>Kiểu chớp mắt.</summary>
    public enum BlinkKind
    {
        None,
        /// <summary>Chớp nhanh thường ngày (~0,16 giây).</summary>
        Quick,
        /// <summary>Chớp 2 cái liền.</summary>
        Double,
        /// <summary>Chớp chậm: lúc buồn ngủ hay thư thái, khép từ từ, giữ một chút rồi mở.</summary>
        Slow,
        /// <summary>"Nụ hôn mèo": nhìn chủ, nheo dần rồi nhắm hẳn thật lâu, mở chậm (mèo nói "tớ tin cậu").</summary>
        Love,
    }

    /// <summary>
    /// Nhịp chớp mắt tự nhiên của bé (C# thuần, tất định theo Random truyền vào):
    ///  * thường: chớp nhanh mỗi 2,5–6 giây, thỉnh thoảng chớp đôi;
    ///  * buồn ngủ: chớp dày hơn, phần nhiều là chớp chậm;
    ///  * vui / được vuốt: chớp thưa hơn, hay chớp chậm thư thái;
    ///  * nhìn chủ (ngoái nhìn người chơi, được vuốt) một lúc: chớp chậm "yêu" — không quá 1 lần mỗi 9–14 giây;
    ///  * ngủ / đang nhắm (Paused): không chớp (mắt nhắm sẵn), hết ngủ thì đếm lại từ đầu.
    /// Đầu ra <see cref="Shut"/>: 0 = mở, 1 = nhắm hẳn — nhân vào độ mở mắt.
    /// </summary>
    public sealed class BlinkRhythm
    {
        // ---- đầu vào (gán mỗi frame) ----

        /// <summary>0..1: vui vẻ, thư thái (no đủ, được vuốt).</summary>
        public float Content;

        /// <summary>0..1: buồn ngủ, mệt.</summary>
        public float Sleepy;

        /// <summary>Đang nhìn chủ (ngoái nhìn người chơi / được vuốt ve).</summary>
        public bool AtOwner;

        /// <summary>Đang ngủ hoặc mắt đang nhắm vì việc khác: không chớp.</summary>
        public bool Paused;

        // ---- đầu ra ----

        /// <summary>Mi khép bao nhiêu: 0 = mở, 1 = nhắm hẳn.</summary>
        public float Shut { get; private set; }

        /// <summary>Kiểu chớp đang chạy (None = đang mở mắt chờ).</summary>
        public BlinkKind Kind { get; private set; }

        /// <summary>Đã chớp "yêu" bao nhiêu lần (bảng DEV / test).</summary>
        public int LoveCount { get; private set; }

        // nhìn chủ liền bấy nhiêu giây mới chớp "yêu" (để bé kịp ngước lên nhìn rồi mới nheo mắt)
        public const float LoveAfter = 1.2f;
        public const float LoveCooldownMin = 9f, LoveCooldownMax = 14f;

        private readonly Random _rnd;
        private float _wait, _t = -1f, _len, _ownerFor, _loveCooldown;

        public BlinkRhythm(Random rnd)
        {
            _rnd = rnd ?? new Random(1);
            _wait = 1.5f + Next() * 2f;
        }

        /// <summary>Thời gian 1 lần chớp mỗi kiểu (giây).</summary>
        public static float Length(BlinkKind k)
        {
            switch (k)
            {
                case BlinkKind.Quick: return 0.16f;
                case BlinkKind.Double: return 0.46f;
                case BlinkKind.Slow: return 1.0f;
                case BlinkKind.Love: return 1.9f;
                default: return 0f;
            }
        }

        /// <summary>Độ khép mi theo thời gian của từng kiểu chớp (t = giây kể từ lúc bắt đầu).</summary>
        public static float Curve(BlinkKind k, float t)
        {
            switch (k)
            {
                case BlinkKind.Quick: return Pulse(t, 0.06f, 0.02f, 0.08f);
                case BlinkKind.Double: return Math.Max(Pulse(t, 0.06f, 0.02f, 0.08f), Pulse(t - 0.3f, 0.06f, 0.02f, 0.08f));
                case BlinkKind.Slow: return Pulse(t, 0.3f, 0.25f, 0.45f);
                case BlinkKind.Love:
                    // nheo nửa mắt trước, rồi nhắm hẳn thật lâu, mở chậm
                    float squint = Pulse(t, 0.35f, 1.15f, 0.4f) * 0.45f;
                    return Math.Max(squint, Pulse(t - 0.35f, 0.3f, 0.6f, 0.65f));
                default: return 0f;
            }
        }

        // khép trong `close` giây, giữ `hold`, mở trong `open` (đầu cuối mềm)
        private static float Pulse(float t, float close, float hold, float open)
        {
            if (t <= 0f) return 0f;
            if (t < close) return Smooth(t / close);
            t -= close;
            if (t < hold) return 1f;
            t -= hold;
            if (t < open) return 1f - Smooth(t / open);
            return 0f;
        }

        private static float Smooth(float x)
        {
            x = Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        private float Next() => (float)_rnd.NextDouble();

        public void Update(float dt)
        {
            if (dt <= 0f) return;
            _loveCooldown = Math.Max(0f, _loveCooldown - dt);
            _ownerFor = AtOwner && !Paused ? _ownerFor + dt : 0f;
            if (Paused)
            {
                // ngủ: mắt đã nhắm, khỏi chớp; dậy thì chớp lại sau 1 lúc
                _t = -1f;
                Kind = BlinkKind.None;
                Shut = 0f;
                _wait = Math.Max(_wait, 0.8f);
                return;
            }
            if (_t < 0f)
            {
                // nhìn chủ đủ lâu mà chưa chớp "yêu" gần đây: chớp sớm
                if (_ownerFor >= LoveAfter && _loveCooldown <= 0f) _wait = Math.Min(_wait, 0.25f);
                _wait -= dt;
                if (_wait <= 0f) Start();
            }
            if (_t >= 0f)
            {
                _t += dt;
                Shut = Clamp01(Curve(Kind, _t));
                if (_t >= _len)
                {
                    _t = -1f;
                    Kind = BlinkKind.None;
                    Shut = 0f;
                    _wait = NextWait();
                }
            }
            else Shut = 0f;
        }

        private void Start()
        {
            float sleepy = Clamp01(Sleepy), content = Clamp01(Content);
            BlinkKind k;
            if (_ownerFor >= LoveAfter && _loveCooldown <= 0f)
            {
                k = BlinkKind.Love;
                LoveCount++;
                _loveCooldown = LoveCooldownMin + Next() * (LoveCooldownMax - LoveCooldownMin);
            }
            else
            {
                float r = Next();
                float slow = 0.08f + 0.55f * sleepy + 0.22f * content;
                float dbl = 0.16f * (1f - sleepy);
                k = r < slow ? BlinkKind.Slow : r < slow + dbl ? BlinkKind.Double : BlinkKind.Quick;
            }
            Kind = k;
            _len = Length(k);
            _t = 0f;
        }

        private float NextWait()
        {
            float sleepy = Clamp01(Sleepy), content = Clamp01(Content);
            float lo = 2.5f, hi = 6f;
            // buồn ngủ: chớp dày (mắt nặng); thư thái: chớp thưa
            float k = (1f - 0.5f * sleepy) * (1f + 0.35f * content);
            return (lo + Next() * (hi - lo)) * k;
        }
    }
}
