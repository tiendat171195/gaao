using System.Collections.Generic;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>Tia và sao nhỏ bay ra từ nét sáng trên giao diện. Chỗ chứa có hạn, đầy thì thôi: máy yếu cũng không dồn.</summary>
    public sealed class Sparks
    {
        private struct Bit
        {
            public Vector2 At, Vel;
            public float Age, Life, Size, Turn, Spin;
            public Color Tint;
            public LightCanvas.Cell Cell;
        }

        private readonly List<Bit> _bits = new List<Bit>();
        private readonly int _room;

        public Sparks(int room) => _room = room;

        public bool Any => _bits.Count > 0;

        public void Clear() => _bits.Clear();

        /// <summary>`n` hạt từ `at`; `push` = hướng đẩy chung, `speed` = tốc độ tản.</summary>
        public void Emit(Vector2 at, int n, Vector2 push, float speed, float size, float life, Color tint, LightCanvas.Cell cell, float jitter = 0f)
        {
            for (int i = 0; i < n && _bits.Count < _room; i++)
            {
                float a = Random.value * Mathf.PI * 2f, s = speed * Random.Range(0.35f, 1f);
                _bits.Add(new Bit
                {
                    At = at + new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * jitter, Vel = push * Random.Range(0.5f, 1f) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s,
                    Life = life * Random.Range(0.6f, 1.15f), Size = size * Random.Range(0.6f, 1.2f), Turn = Random.value * 90f, Spin = Random.Range(-160f, 160f), Tint = tint, Cell = cell,
                });
            }
        }

        public void Tick(float dt)
        {
            for (int i = _bits.Count - 1; i >= 0; i--)
            {
                Bit b = _bits[i];
                b.Age += dt;
                if (b.Age >= b.Life)
                {
                    _bits[i] = _bits[_bits.Count - 1];
                    _bits.RemoveAt(_bits.Count - 1);
                    continue;
                }
                b.Vel *= Mathf.Exp(-3.2f * dt);
                b.Vel.y += 46f * dt;   // tàn sáng nhẹ, bay lên
                b.At += b.Vel * dt;
                b.Turn += b.Spin * dt;
                _bits[i] = b;
            }
        }

        public void Draw(LightCanvas on, float alpha)
        {
            foreach (Bit b in _bits)
            {
                float u = b.Age / b.Life, a = alpha * (1f - u * u), s = b.Size * (1f - 0.7f * u);
                var c = new Color(b.Tint.r, b.Tint.g, b.Tint.b, b.Tint.a * a);
                if (b.Cell == LightCanvas.Cell.Spark)
                    on.Dab(b.At, s * (1.3f + b.Vel.magnitude * 0.006f), s * 0.55f, Mathf.Atan2(b.Vel.y, b.Vel.x) * Mathf.Rad2Deg, c, b.Cell);
                else
                    on.Dab(b.At, s, c, b.Cell, b.Turn);
            }
        }
    }
}
