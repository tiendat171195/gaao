using PawAI.Core.Unity;
using PawAI.Garden;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;
using Random = UnityEngine.Random;

namespace PawAI.Walk.View
{
    /// <summary>Hương từ chốn nhỏ bay ra lối cỏ rạp (23/12): 3 dải mờ uốn lượn trôi chậm vào trong + bụi sáng li ti, mỗi chốn 1 màu. Bé đánh hơi thấy thì hiện rõ, chốn đã biết thì chỉ phảng phất.</summary>
    public sealed class WalkScent
    {
        private readonly Transform _stage;
        private readonly WalkMap _map;
        private readonly GlowFx _fx;
        private float _acc;

        public WalkScent(Transform stage, WalkMap map, GlowFx fx)
        {
            _stage = stage;
            _map = map;
            _fx = fx;
        }

        private static Color ColorOf(NookAct act)
        {
            switch (act)
            {
                case NookAct.Swing: return new Color(1f, 0.86f, 0.5f);
                case NookAct.Breathe: return new Color(0.65f, 0.95f, 1f);
                case NookAct.Chimes: return new Color(1f, 0.75f, 0.85f);
                case NookAct.Lamps: return new Color(1f, 0.7f, 0.35f);
                case NookAct.Glow: return new Color(0.5f, 1f, 0.8f);
                case NookAct.Cairn: return new Color(0.95f, 0.95f, 1f);
                case NookAct.LeafBoat: return new Color(1f, 0.8f, 0.85f);
                default: return new Color(0.82f, 0.7f, 1f);
            }
        }

        private Vector3 At(WalkNook k, float s, float side, float high, out Vector3 along)
        {
            NVec2 p = k.Point(s, out NVec2 d);
            along = new Vector3(d.X, 0f, d.Y);
            return _stage.TransformPoint(new Vector3(p.X - d.Y * side, _map.Height(p.X, p.Y) + high, p.Y + d.X * side));
        }

        /// <summary>Gọi mỗi khung hình lúc bé ở đầu lối; `power` 0..1.</summary>
        public void Draw(WalkNook k, float dt, float power)
        {
            if (_fx == null || k == null) return;
            Color c = ColorOf(k.Act);
            float reach = Mathf.Min(7f, k.Length * 0.8f), t = Time.time;
            for (int i = 0; i < 3; i++)
            {
                float u = Mathf.Repeat(t * 0.17f + i / 3f, 1f), fade = Mathf.Sin(Mathf.PI * u);
                Vector3 last = default;
                for (int j = 0; j < 9; j++)   // 1 dải = các đoạn nối đuôi, uốn lượn, đuôi nhạt dần
                {
                    float s = u * reach - j * 0.17f;
                    if (s < 0f) break;
                    Vector3 at = At(k, s, 0.2f * Mathf.Sin(s * 1.7f + t * 1.1f + i * 2.1f), 0.36f + 0.13f * Mathf.Sin(s * 1.3f + t * 0.7f + i), out _);
                    float tail = 1f - j / 9f;
                    var col = new Color(c.r, c.g, c.b, 0.34f * power * fade * tail);
                    if (j == 0) _fx.Draw(new Glow { Pos = at, Size = 0.22f, Color = col, Shape = GlowShape.Dot });
                    else _fx.Draw(new Glow { Pos = (at + last) * 0.5f, Axis = (last - at) * 1.7f, Size = 0.1f + 0.13f * tail, Color = col, Shape = GlowShape.Streak, Facing = GlowFacing.Axis });
                    last = at;
                }
            }
            _acc += dt * 11f * power;
            while (_acc >= 1f)
            {
                _acc -= 1f;
                Vector3 at = At(k, Random.Range(0.2f, reach), Random.Range(-0.35f, 0.35f), Random.Range(0.12f, 0.65f), out Vector3 along);
                _fx.Emit(new Glow
                {
                    Pos = at, Vel = along * Random.Range(0.25f, 0.6f) + Vector3.up * Random.Range(0.02f, 0.12f), Color = new Color(c.r * 1.2f, c.g * 1.2f, c.b * 1.2f, 0.85f),
                    EndColor = new Color(c.r, c.g, c.b, 0f), Size = 0.05f, EndSize = 0.02f, Life = Random.Range(1.6f, 2.6f), FadeIn = 0.35f, Shape = GlowShape.Dot,
                });
            }
        }
    }
}
