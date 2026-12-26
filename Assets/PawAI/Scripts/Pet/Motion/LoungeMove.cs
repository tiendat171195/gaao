using System;
using static PawAI.Pet.MotionMath;

namespace PawAI.Pet
{
    /// <summary>
    /// Nằm chơi lúc còn thức (26/12, Dat: "động tác nằm xoay chân lên trời chưa mượt, lâu lâu vừa nằm vừa làm hành động khác"): hạ người xuống,
    /// lăn ngửa / đổ nghiêng, nằm chơi, lăn sấp lại rồi mới đứng dậy. Trước đây dáng nằm chạy theo % thời gian của 1 tập tính, bị việc khác chen vào là
    /// mất ngang nên bé bật dậy. Giờ là 2 lò xo nối đuôi nhau: chưa nằm thì chưa lăn, chưa lăn sấp lại thì chưa đứng; bị gọi giữa chừng cũng đi hết
    /// đường về, chỉ nhanh hơn. C# thuần, không cấp phát.
    /// </summary>
    public sealed class LoungeMove
    {
        /// <summary>Từ lúc thôi nằm tới lúc đứng hẳn (giây), không bị giục.</summary>
        public const float UpSeconds = 1.5f;

        /// <summary>Ngắn hơn chừng này thì vừa lăn ngửa đã phải lăn về.</summary>
        public const float Shortest = 4f;

        /// <summary>Mệt thì đổ người, bò dậy chậm hơn bấy nhiêu lần.</summary>
        private const float Heavy = 0.78f;

        private float _down, _over, _downV, _overV, _downLag, _overLag, _left, _wait, _hurry = 1f;

        /// <summary>0 = đứng, 1 = nằm hẳn xuống đất.</summary>
        public float Down => Clamp01(_down);

        /// <summary>0 = nằm sấp, 1 = ngửa hẳn (hoặc đổ nghiêng hẳn).</summary>
        public float Over => Clamp01(_over);

        /// <summary>Phần đi trước phần theo sau (− lúc quay về, 0 lúc yên): ngực hạ / lăn trước, hông theo sau một nhịp.</summary>
        public float Sink => _down - _downLag;
        public float Lead => _over - _overLag;

        /// <summary>Còn dáng nằm trên người (kể cả chút đà cuối lúc vừa đứng thẳng).</summary>
        public bool Live => _down > 0f || Math.Abs(_downLag) > 1e-4f || Math.Abs(_overLag) > 1e-4f;

        /// <summary>Đổ nghiêng (nằm vật ra vì mệt) thay cho lăn ngửa.</summary>
        public bool OnSide { get; private set; }

        /// <summary>Đang muốn nằm (hết giờ hoặc bị gọi thì thôi).</summary>
        public bool Wanted => _left > 0f;

        /// <summary>Đồng hồ khua chân: chỉ chạy lúc đã ngửa, nên chân bắt đầu khua từ từ.</summary>
        public float Play { get; private set; }

        /// <summary>`seconds` = cả lượt từ lúc hạ người tới lúc đứng lại. Đang nằm sẵn thì chỉ nằm thêm, không làm lại từ đầu.</summary>
        public void Start(bool onSide, float seconds)
        {
            if (_down < 0.05f) OnSide = onSide;
            _left = Math.Max(Shortest, seconds) - UpSeconds / (OnSide ? Heavy : 1f);
            _wait = 3f;
            _hurry = 1f;
        }

        /// <summary>Thôi nằm: lăn sấp lại rồi đứng dậy, nhanh gấp `hurry` lần.</summary>
        public void End(float hurry = 1f)
        {
            _left = 0f;
            if (_down > 0.001f) _hurry = Math.Max(_hurry, hurry);
        }

        /// <summary>`held` = cảnh bắt nằm tiếp (vườn giữ dáng phơi bụng); `blocked` = đang dở việc khác: chờ xong mới hạ người xuống.</summary>
        public void Step(float dt, bool held, bool blocked)
        {
            if (held && _down < 0.05f) OnSide = false;
            if (blocked && _down < 0.15f)
            {
                held = false;
                if (_left > 0f && (_wait -= dt) <= 0f) _left = 0f;   // chờ lâu quá thì thôi
            }
            bool want = held || (_left > 0f && !(blocked && _down < 0.15f));
            if (want && !held) _left -= dt;
            if (want) _hurry = 1f;
            float heavy = OnSide ? Heavy : 1f;   // mệt: đổ người, bò dậy đều nặng nề hơn
            bool down = want || _over > 0.2f, over = want && _down > 0.6f;
            Spring(ref _down, ref _downV, down ? 1.03f : -0.03f, (down ? 6.5f : 5.6f) * heavy * _hurry, dt);
            Spring(ref _over, ref _overV, over ? 1.03f : -0.03f, (over ? 4.6f : 5.2f) * heavy * _hurry, dt);
            _downLag = Damp(_downLag, _down, 6f, dt);
            _overLag = Damp(_overLag, _over, 6f, dt);
            Play += dt * Over;
            if (_down <= 0f && !want)
            {
                _over = _downV = _overV = 0f;
                _hurry = 1f;
                Play = 0f;
            }
        }

        /// <summary>Lò xo tắt dần tới hạn: bắt đầu từ đứng yên, không vọt lố, đổi ý giữa chừng vẫn liền mạch.</summary>
        private static void Spring(ref float x, ref float v, float goal, float w, float dt)
        {
            float a = x - goal, b = v + w * a, e = MathF.Exp(-w * dt);
            x = goal + (a + b * dt) * e;
            v = (v - w * b * dt) * e;
            if (x <= 0f && goal <= 0f) { x = 0f; v = 0f; }
            if (x >= 1f && goal >= 1f) { x = 1f; v = 0f; }
        }
    }
}
