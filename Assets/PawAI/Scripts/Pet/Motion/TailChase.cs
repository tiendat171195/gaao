using System;
using static PawAI.Pet.MotionMath;

namespace PawAI.Pet
{
    /// <summary>
    /// Đuổi đuôi (26/12, Dat: "động tác dí đuôi xoay vòng cũng chưa mượt"): cả lượt là 1 đường cong liền — ngoái nhìn đuôi, bắt đầu xoay từ từ rồi nhanh dần,
    /// chậm lại, khều hụt 1 cái, quay ngoắt đuổi chiều kia, lơi dần rồi lảo đảo. Trước đây bé đi theo 1 điểm chạy trước mặt trên NavMesh: vòng bị gãy khúc,
    /// thân chạy theo hướng trễ cả 60° nên trông như bị kéo ngang. Giờ cảnh dời và xoay bé đúng theo <see cref="Turn"/>, <see cref="Speed"/> của khung hình,
    /// bàn chân tự bước theo vòng đó. C# thuần, không cấp phát.
    /// </summary>
    public sealed class TailChase
    {
        public enum Beat { Notice, Chase, Catch, Back, Dizzy, Done }

        private const float NoticeFor = 1.25f, ChaseFor = 3.5f, CatchFor = 0.95f, BackFor = 3.7f, DizzyFor = 2.1f;
        private const float TurnIn = 1.1f, TurnOut = 1f, Flip = 0.9f;   // giây để tăng tới nhanh nhất, để dừng hẳn, để đổi bên cong người

        /// <summary>Cả lượt dài bấy nhiêu giây.</summary>
        public const float Seconds = NoticeFor + ChaseFor + CatchFor + BackFor + DizzyFor;

        private float _dir = 1f, _top = 200f, _radius = 0.16f;

        public Beat Now { get; private set; } = Beat.Done;

        /// <summary>Giây trong nhịp hiện tại; <see cref="Entered"/> = khung hình này vừa sang nhịp mới.</summary>
        public float T { get; private set; }
        public bool Entered { get; private set; }

        /// <summary>Cong người (độ, + = sang trái): đầu và đuôi vòng về cùng 1 phía.</summary>
        public float Bend { get; private set; }

        /// <summary>Tốc độ xoay (độ/giây, + = sang phải) và tốc độ đi tới theo hướng mặt (m/giây): hợp lại thành vòng tròn nhỏ.</summary>
        public float Turn { get; private set; }
        public float Speed { get; private set; }

        /// <summary>`dir` +1 = đuôi bên trái (xoay ngược chiều kim đồng hồ nhìn từ trên). Bé càng nhỏ xoay càng thong thả, vòng càng hẹp.</summary>
        public void Start(float dir, EvolutionStage stage)
        {
            _dir = dir < 0f ? -1f : 1f;
            _top = stage == EvolutionStage.Baby ? 165f : stage == EvolutionStage.Child ? 185f : stage == EvolutionStage.Teen ? 215f : 225f;
            _radius = stage == EvolutionStage.Baby ? 0.13f : stage == EvolutionStage.Child ? 0.16f : stage == EvolutionStage.Teen ? 0.2f : 0.24f;
            Bend = Turn = Speed = 0f;
            Go(Beat.Notice);
        }

        private void Go(Beat b)
        {
            Now = b;
            T = 0f;
            Entered = true;
        }

        public void Step(float dt)
        {
            if (Now == Beat.Done) return;
            bool fresh = Entered && T <= 0f;
            T += dt;
            Entered = fresh;
            float len = Now == Beat.Notice ? NoticeFor : Now == Beat.Chase ? ChaseFor : Now == Beat.Catch ? CatchFor : Now == Beat.Back ? BackFor : DizzyFor;
            if (T >= len)
            {
                float over = T - len;
                Go(Now + 1);
                T = over;
                if (Now == Beat.Done)
                {
                    Bend = Turn = Speed = 0f;
                    return;
                }
            }
            float rate = 0f, bend;
            switch (Now)
            {
                case Beat.Notice:   // ngoái lại, thấy chóp đuôi ngoe nguẩy
                    bend = 46f * Ease(T / 0.9f);
                    break;
                case Beat.Chase:   // đuổi: gần tới thì rướn thêm, đuôi lại tuột mất
                    rate = _top * Swell(T, ChaseFor);
                    bend = 46f + 16f * Ease(T / TurnIn) + 5f * MathF.Sin(T * 3.6f) * Swell(T, ChaseFor);
                    break;
                case Beat.Catch:   // với tay khều chóp đuôi
                    bend = 62f + 12f * Ease(T / 0.4f) - 6f * Ease((T - 0.55f) / 0.4f);
                    break;
                case Beat.Back:   // quay ngoắt sang bên kia rồi đuổi tiếp
                {
                    float turned = Ease(T / Flip), go = T - 0.4f, last = BackFor - 0.4f;
                    rate = -_top * 1.06f * Swell(go, last);
                    bend = Lerp(68f, -60f, turned) - 5f * MathF.Sin(go * 3.6f) * Swell(go, last);
                    break;
                }
                default:   // chóng mặt: người thẳng lại, còn lắc lư thêm vài nhịp nhỏ dần
                    bend = -60f * (1f - Ease(T / 1.2f)) + 13f * MathF.Sin(T * 5f) * Ease(T / 0.6f) * (1f - Ease(T / DizzyFor));
                    break;
            }
            Bend = bend * _dir;
            Turn = -rate * _dir;
            Speed = MathF.Abs(rate) * Deg * _radius;
        }

        /// <summary>Tăng dần, giữ, lơi dần (0..1).</summary>
        private static float Swell(float t, float len) => t <= 0f || t >= len ? 0f : Ease(t / TurnIn) * Ease((len - t) / TurnOut);

        /// <summary>0→1, đầu và cuối đều êm cả về gia tốc.</summary>
        private static float Ease(float x)
        {
            x = Clamp01(x);
            return x * x * x * (x * (x * 6f - 15f) + 10f);
        }
    }
}
