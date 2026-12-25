using System;
using System.Numerics;

namespace PawAI.Pet
{
    /// <summary>
    /// Lông ngả theo quán tính (24/12): bé lao tới thì lông bạt ra sau, phanh gấp thì đổ tới trước rồi rung về, nhảy lên thì rạp, rơi xuống thì dựng.
    /// Lò xo có độ dội; trả hướng ngả trong thế giới (độ dài 0..<see cref="Most"/>) cho shader PawAI/ModelFur (_FurSway). Gió do shader tự tính theo vị trí.
    /// </summary>
    public sealed class FurSway
    {
        public const float Most = 1.2f;

        private const float Stiff = 95f, Damp = 13f;   // ~1,5 nhịp / giây, dội 1 lần rồi đứng

        /// <summary>Lên xuống chậm hơn chừng này (m/s) là nhún theo bước chân, không phải nhảy: lông đứng yên.</summary>
        private const float Bob = 0.45f;

        private Vector3 _at, _v, _last, _speed;
        private bool _started;

        /// <summary>Độ ngả hiện tại.</summary>
        public Vector3 Lean => _at;

        public void Reset() => _started = false;

        /// <summary>`body` = vị trí thân bé (thế giới, m).</summary>
        public Vector3 Step(Vector3 body, float dt)
        {
            if (dt <= 0f) return _at;
            Vector3 d = body - _last;
            _last = body;
            if (!_started || d.LengthSquared() > 0.25f)   // mới dựng / dịch chuyển tức thời: không giật lông
            {
                _started = true;
                _at = _v = _speed = Vector3.Zero;
                return _at;
            }
            // 25/12: đi đều thì lông phải nằm yên một dáng. Lọc vận tốc (khung hình dài ngắn không đều) và bỏ phần nhấp nhô theo bước chân
            _speed += (d / Math.Max(dt, 1e-3f) - _speed) * (1f - MathF.Exp(-16f * dt));
            float up = _speed.Y;
            Vector3 speed = new Vector3(_speed.X, Math.Sign(up) * Math.Max(0f, Math.Abs(up) - Bob), _speed.Z), goal = speed * -0.42f;
            goal = Clamp(goal, Most);
            for (float left = Math.Min(dt, 0.1f); left > 1e-5f; left -= 1f / 90f)
            {
                float h = Math.Min(left, 1f / 90f);
                _v += ((goal - _at) * Stiff - _v * Damp) * h;
                _at += _v * h;
            }
            _at = Clamp(_at, Most);
            return _at;
        }

        private static Vector3 Clamp(Vector3 v, float most)
        {
            float l = v.Length();
            return l > most ? v * (most / l) : v;
        }
    }
}
