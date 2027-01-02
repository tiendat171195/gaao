using System;
using System.Numerics;

namespace PawAI.Pet
{
    /// <summary>
    /// Râu đung đưa: đầu quay / lao đi thì ngọn râu trễ lại rồi bật về (chỉ theo GIA TỐC nên đi đều, đứng yên là râu nằm yên, không rung);
    /// để ý thứ gì, săn mồi thì râu chụm ra trước, sợ / mệt / ngủ thì xuôi về sau; lâu lâu giật nhẹ 1 cái như mèo ngửi.
    /// Trả độ lệch ngọn râu mỗi bên trong hệ trục mặt lúc nghỉ (m, bé cỡ gốc).
    /// </summary>
    public sealed class WhiskerSway
    {
        /// <summary>Ngọn râu lệch xa nhất so với chiều dài râu.</summary>
        public const float Most = 0.34f;

        private const float Stiff = 210f, Damp = 17f;

        private readonly Vector3[] _rest = new Vector3[2], _at = new Vector3[2], _v = new Vector3[2], _last = new Vector3[2], _speed = new Vector3[2];
        private readonly Vector3 _up, _fwd;
        private readonly float _reach;
        private bool _started;
        private float _mood, _next = 4f, _flick = -1f;
        private uint _rnd;

        /// <summary>Lệch của râu bên trái mặt (x nhỏ) / bên phải.</summary>
        public Vector3 Left { get; private set; }
        public Vector3 Right { get; private set; }

        /// <summary>1 = chụm ra trước (rình mồi, để ý), −1 = xuôi về sau (ngủ, mệt, sợ).</summary>
        public float Mood;

        public WhiskerSway(Vector3 tipL, Vector3 tipR, Vector3 up, Vector3 fwd, float reach, int seed = 1)
        {
            _rest[0] = tipL;
            _rest[1] = tipR;
            _up = up;
            _fwd = fwd;
            _reach = Math.Max(1e-4f, reach);
            _rnd = (uint)seed * 2654435761u + 12345u;
        }

        /// <summary>Tâm trạng → râu: để ý / vồ thì chụm ra trước, được vuốt thì hơi xoè, mệt và nhắm mắt thì xuôi về sau.</summary>
        public static float MoodOf(float alert, float happy, float tired, float eyeOpen) =>
            Math.Max(-1f, Math.Min(1f, 0.9f * alert + 0.25f * happy - 0.5f * tired - 0.8f * Math.Max(0f, 1f - eyeOpen / 0.5f)));

        public void Reset() => _started = false;

        /// <summary>`rot`, `at`, `scale`: hệ trục mặt lúc nghỉ → thế giới khung này.</summary>
        public void Step(Quaternion rot, Vector3 at, float scale, float dt)
        {
            if (!(dt > 0f) || !(scale > 1e-4f) || float.IsNaN(at.X + at.Y + at.Z + rot.X + rot.W)) return;
            Quaternion inv = Quaternion.Inverse(rot);
            float most = Most * _reach;
            Mind(dt);
            for (int s = 0; s < 2; s++)
            {
                Vector3 tip = at + Vector3.Transform(_rest[s] * scale, rot), d = tip - _last[s];
                _last[s] = tip;
                if (!_started || d.LengthSquared() > 0.36f * scale * scale)   // mới dựng / dịch chuyển tức thời
                {
                    _at[s] = _v[s] = _speed[s] = Vector3.Zero;
                    continue;
                }
                // vận tốc ngọn lọc nhẹ (khung hình dài ngắn không đều), râu trễ theo phần vận tốc ĐỔI
                Vector3 speed = Vector3.Lerp(_speed[s], d / dt, 1f - MathF.Exp(-22f * dt)), kick = (_speed[s] - speed) * 0.85f;
                _speed[s] = speed;
                _v[s] += kick;
                for (float left = Math.Min(dt, 0.1f); left > 1e-5f; left -= 1f / 120f)
                {
                    float h = Math.Min(left, 1f / 120f);
                    _v[s] += (_at[s] * -Stiff - _v[s] * Damp) * h;
                    _at[s] += _v[s] * h;
                }
                float l = _at[s].Length(), cap = most * scale;
                if (l > cap) _at[s] *= cap / l;
            }
            _started = true;
            Left = Out(0, inv, scale, most);
            Right = Out(1, inv, scale, most);
        }

        private Vector3 Out(int s, Quaternion inv, float scale, float most)
        {
            Vector3 o = Vector3.Transform(_at[s], inv) / scale;
            float flick = _flick >= 0f ? MathF.Sin(_flick * 2f * MathF.PI / 0.16f) * (1f - _flick / 0.48f) : 0f;
            o += _fwd * (_reach * (_mood > 0f ? 0.24f : 0.16f) * _mood + _reach * 0.045f * flick) + _up * (_reach * (_mood < 0f ? 0.1f : 0.03f) * _mood);
            float l = o.Length();
            return l > most ? o * (most / l) : o;
        }

        private void Mind(float dt)
        {
            _mood += (Math.Max(-1f, Math.Min(1f, Mood)) - _mood) * (1f - MathF.Exp(-5f * dt));
            if (_flick >= 0f)
            {
                _flick += dt;
                if (_flick > 0.48f) _flick = -1f;
                return;
            }
            _next -= dt * (Mood < -0.5f ? 0.3f : 1f);   // ngủ thì ít giật hơn
            if (_next > 0f) return;
            _rnd = _rnd * 1664525u + 1013904223u;
            _next = 5f + (_rnd >> 16) / 65535f * 9f;
            _flick = 0f;
        }
    }
}
