using System;
using System.Numerics;

namespace PawAI.Pet
{
    /// <summary>
    /// Mùi hôi lúc bé dơ (C# thuần): 3 làn khói mảnh bốc lên từ lưng, lượn chữ S, càng cao càng xòe rồi tan. Mỗi làn nhả theo nhịp (nhả 1,7 giây, nghỉ 0,7 giây)
    /// và lệch nhịp nhau, nên lúc nào cũng có làn đang lên mà không thành cột khói cháy. Khói mang theo đà của bé rồi mất dần: bé đi thì làn khói ngả ra sau lưng.
    /// Không chạm Unity để test được; <see cref="View.PetNeedFx"/> vẽ mỗi làn thành 1 dải mềm.
    /// </summary>
    public sealed class StinkPlume
    {
        public const int Strands = 3;

        /// <summary>Điểm khói sống bao lâu, cách nhau bao lâu (giây).</summary>
        public const float Life = 2.4f, Every = 0.08f;

        private const float On = 1.7f, Off = 0.7f, Rise = 0.36f, Swings = 5f / 6f, Slack = 0.35f, Teleport = 9f;
        private const int Capacity = 36;

        private struct Puff
        {
            public Vector3 At, Drift;
            public float Age, Body, Phase;
        }

        private sealed class Strand
        {
            public readonly Puff[] Puffs = new Puff[Capacity];
            public int Count;
            public float Clock, Due, Seed;
        }

        private readonly Strand[] _strands = new Strand[Strands];
        private float _scale = 1f;
        private Vector3 _was, _pace;
        private bool _on;

        public StinkPlume()
        {
            for (int i = 0; i < Strands; i++) _strands[i] = new Strand { Seed = i * 2.1f };
        }

        /// <summary>Còn khói để vẽ (đang nhả, hoặc vừa thôi mà khói cũ chưa tan).</summary>
        public bool Alive
        {
            get
            {
                foreach (Strand s in _strands) if (s.Count > 0) return true;
                return false;
            }
        }

        /// <summary>Chạy 1 khung hình. back = điểm giữa lưng, right / forward = hướng bé (nằm ngang), scale = cỡ bé (1 = bé cao khoảng 0,8 m).</summary>
        public void Step(float dt, bool on, Vector3 back, Vector3 right, Vector3 forward, float scale)
        {
            if (!(dt > 0f)) return;
            _scale = Math.Clamp(scale, 0.4f, 2f);
            if (on && !_on)   // vừa dơ: nhịp đầu của 3 làn so le
                for (int i = 0; i < Strands; i++)
                {
                    _strands[i].Clock = -i * (On + Off) / Strands;
                    _strands[i].Due = 0f;
                }
            bool cut = _on && !on;
            Vector3 pace = _on ? (back - _was) / dt : Vector3.Zero;
            pace.Y = 0f;
            if (pace.LengthSquared() > Teleport * Teleport) pace = _pace = Vector3.Zero;   // bị đặt sang chỗ khác, không phải chạy
            _pace += (pace - _pace) * (1f - MathF.Exp(-dt * 8f));
            _was = back;
            _on = on;
            float ease = MathF.Exp(-dt * Slack);
            for (int i = 0; i < Strands; i++)
            {
                Strand s = _strands[i];
                int dead = 0;
                for (int k = 0; k < s.Count; k++)
                {
                    s.Puffs[k].Age += dt;
                    s.Puffs[k].At += s.Puffs[k].Drift * dt;
                    s.Puffs[k].At.Y += Rise * _scale * dt;
                    s.Puffs[k].Drift *= ease;
                    if (s.Puffs[k].Age >= Life) dead = k + 1;
                }
                if (dead > 0)
                {
                    Array.Copy(s.Puffs, dead, s.Puffs, 0, s.Count - dead);
                    s.Count -= dead;
                }
                if (cut)   // vừa sạch: chân khói thon lại, không bị cắt ngang
                    for (int k = 0; k < 6 && k < s.Count; k++) s.Puffs[s.Count - 1 - k].Body *= k / 6f;
                Vector3 root = back + (right * ((i - 1) * 0.13f) + forward * (i == 1 ? 0.07f : -0.05f)) * _scale;
                if (!on) continue;
                s.Clock += dt;
                if (s.Clock < 0f) continue;
                float beat = s.Clock % (On + Off);
                s.Due -= dt;
                if (s.Due > 0f) continue;
                float late = Math.Min(-s.Due, Every);
                s.Due = Every - late;
                if (beat >= On) continue;
                if (s.Count == Capacity) continue;
                s.Puffs[s.Count++] = new Puff
                {
                    At = root, Drift = _pace * 0.95f, Body = Smooth((beat - Every) / 0.3f) * Smooth((On - Every - beat) / 0.45f), Phase = s.Clock * Swings * 2f * MathF.PI + s.Seed,
                };
            }
        }

        /// <summary>Số điểm của làn thứ i, xếp từ ngọn (già nhất) xuống chân.</summary>
        public int Count(int strand) => _strands[strand].Count;

        /// <summary>Hướng của cả làn, từ chân lên ngọn (bé đứng yên = thẳng lên, bé đi = ngả ra sau): khúc lượn nằm ngang với hướng này.</summary>
        public Vector3 Lean(int strand)
        {
            Strand s = _strands[strand];
            return s.Count > 1 ? s.Puffs[0].At - s.Puffs[s.Count - 1].At : Vector3.UnitY;
        }

        /// <summary>Số riêng của từng điểm (không đổi suốt đời nó): xoay bông khói cho không giống nhau.</summary>
        public float Twist(int strand, int k) => _strands[strand].Puffs[k].Phase * 97f;

        /// <summary>
        /// 1 điểm của làn khói: at = chỗ đứng, sway = lệch sang ngang làn khói, nhìn từ máy quay (m), width = bề rộng (m), alpha 0..1. Chân làn khói mờ (khói thấm ra từ lông), ngọn tan dần.
        /// </summary>
        public void Sample(int strand, int k, out Vector3 at, out float sway, out float width, out float alpha)
        {
            Strand s = _strands[strand];
            Puff p = s.Puffs[k];
            float t = p.Age / Life;
            at = p.At;
            sway = MathF.Sin(p.Phase) * (0.014f + 0.066f * Smooth(t * 1.5f)) * _scale;
            width = (0.04f + 0.1f * t) * _scale;
            alpha = p.Body * Smooth((p.Age - Every) / 0.3f) * (1f - Smooth((t - 0.3f) / 0.7f));
            // bé chạy / bị dời chỗ: điểm cách xa nhau thì khói loãng đi, không kéo thành dải dài
            float gap = 0f;
            if (k > 0) gap = Flat(p.At - s.Puffs[k - 1].At);
            if (k + 1 < s.Count) gap = Math.Max(gap, Flat(s.Puffs[k + 1].At - p.At));
            const float loose = Every * 1.4f;   // đi dạo (dưới 1,4 m/giây) thì khói còn nguyên
            if (gap > loose) alpha *= loose * loose / (gap * gap);
        }

        private static float Flat(Vector3 d) => MathF.Sqrt(d.X * d.X + d.Z * d.Z);

        private static float Smooth(float x)
        {
            x = Math.Clamp(x, 0f, 1f);
            return x * x * (3f - 2f * x);
        }
    }
}
