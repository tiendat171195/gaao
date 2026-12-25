using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Ánh sáng của cổng thi đấu (26/12): màn sáng vàng trong lòng cổng, đốm sáng bay lên, lửa ở 2 chậu, vòng sáng lan trên thảm mỗi 3 giây.
    /// 1 lượt vẽ (GlowFx), tối đa ~150 hạt; cổng ngoài màn hình thì nghỉ hẳn cho nhẹ máy.
    /// </summary>
    public sealed class ArenaGateFx : MonoBehaviour
    {
        private const float PulseSeconds = 3f;
        private static readonly Color Warm = new Color(1f, 0.72f, 0.28f), Cream = new Color(1f, 0.93f, 0.7f), Fire = new Color(1f, 0.46f, 0.1f), Ember = new Color(0.75f, 0.12f, 0.03f);
        private GlowFx _g;
        private float _half, _tall, _t, _mote, _flame, _pulse;

        /// <summary>`scale` = cổng to gấp mấy lần cỡ gốc (lòng cổng gốc rộng 1,7 m, cao 2,1 m).</summary>
        public static ArenaGateFx Create(Transform front, float scale)
        {
            var go = new GameObject("GateFx");
            go.transform.SetParent(front, false);
            var fx = go.AddComponent<ArenaGateFx>();
            fx._half = 0.82f * scale;
            fx._tall = 2.05f * scale;
            fx._g = GlowFx.Create(go.transform, 220);
            return fx;
        }

        private void Update()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 v = cam.WorldToScreenPoint(transform.position + Vector3.up * 1.5f);
            float w = Screen.width, h = Screen.height;
            if (v.z > 0f && v.x > -0.4f * w && v.x < 1.4f * w && v.y > -0.5f * h && v.y < 1.4f * h) Step(Time.deltaTime);
        }

        public void Step(float dt)
        {
            if (_g == null || !_g.Ready || dt <= 0f) return;
            _t += dt;
            Vector3 o = transform.position;
            float breath = 0.5f + 0.5f * Mathf.Sin(_t * 1.6f);
            // màn sáng: 1 quầng lớn + các dải đứng lay động như rèm
            _g.Draw(new Glow { Pos = o + new Vector3(0f, _tall * 0.45f, 0.05f), Size = _tall * 1.25f, Color = GlowFx.Hdr(Warm, 0.42f + 0.14f * breath), Opacity = 0.2f, Shape = GlowShape.Dot });
            const int strips = 7;
            for (int i = 0; i < strips; i++)
            {
                float k = (i + 0.5f) / strips * 2f - 1f, w = 0.5f + 0.5f * Mathf.Sin(_t * (0.9f + 0.17f * i) + i * 2.1f);
                float x = k * _half * 0.92f + 0.07f * Mathf.Sin(_t * 0.7f + i), h = _tall * (0.72f + 0.22f * w) * (1f - 0.18f * k * k);
                _g.Draw(new Glow
                {
                    Pos = o + new Vector3(x, h * 0.5f, 0f), Axis = Vector3.up * h, Facing = GlowFacing.Axis, Shape = GlowShape.Streak, Size = _half * 0.42f,
                    Color = GlowFx.Hdr(Color.Lerp(Warm, Cream, w), 0.32f + 0.5f * w), Opacity = 0.12f,
                });
            }
            _g.Draw(new Glow { Pos = o + new Vector3(0f, 0.06f, -0.75f), Size = 2.7f, Color = GlowFx.Hdr(Warm, 0.3f + 0.1f * breath), Shape = GlowShape.Dot, Facing = GlowFacing.Ground });
            _mote += dt * 7f;
            for (; _mote >= 1f; _mote -= 1f)   // đốm sáng bay lên
                _g.Emit(new Glow
                {
                    Pos = o + new Vector3(Random.Range(-_half, _half), Random.Range(0.05f, _tall * 0.5f), Random.Range(-0.5f, 0.1f)), Vel = new Vector3(Random.Range(-0.08f, 0.08f), Random.Range(0.35f, 0.75f), -0.05f),
                    Color = GlowFx.Hdr(Cream, 1.7f), EndColor = Warm, Size = Random.Range(0.05f, 0.1f), EndSize = 0.02f, Life = Random.Range(1.4f, 2.4f), FadeIn = 0.25f, Shape = GlowShape.Star, Spin = 40f,
                });
            _pulse += dt;
            if (_pulse >= PulseSeconds)   // gợn sáng trên thảm: mời bước vào
            {
                _pulse -= PulseSeconds;
                _g.Ring(o + new Vector3(0f, 0.07f, -1.1f), GlowFx.Hdr(Warm, 1.1f), 0.3f, 2.6f, 1.3f, true);
            }
            _flame += dt * 15f;
            bool lick = _flame >= 1f;
            if (lick) _flame -= 1f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 bowl = o + new Vector3(s * GateGen.BowlX, 0f, GateGen.BowlZ);
                bowl.y = GardenGround.Height(bowl) + GateGen.FlameY;
                float flick = 0.85f + 0.15f * Mathf.Sin(_t * 13f + s) * Mathf.Sin(_t * 7.3f + s * 2f);
                _g.Draw(new Glow { Pos = bowl + Vector3.up * 0.2f, Size = 1.5f * flick, Color = GlowFx.Hdr(Fire, 0.55f), Shape = GlowShape.Dot });
                if (!lick) continue;
                _g.Emit(new Glow
                {
                    Pos = bowl + new Vector3(Random.Range(-0.1f, 0.1f), 0.06f, Random.Range(-0.08f, 0.08f)), Vel = new Vector3(Random.Range(-0.08f, 0.08f), Random.Range(0.45f, 0.75f), 0f),
                    Color = GlowFx.Hdr(Color.Lerp(Fire, Warm, Random.value), 2f), EndColor = Ember, Size = Random.Range(0.3f, 0.42f), EndSize = 0.1f, Life = Random.Range(0.4f, 0.62f),
                    Opacity = 0.55f, FadeIn = 0.12f, Shape = GlowShape.Flame, Angle = Random.Range(-12f, 12f),
                });
                if (Random.value < 0.18f)
                    _g.Emit(new Glow { Pos = bowl + Vector3.up * 0.15f, Vel = new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(0.8f, 1.4f), 0f), Color = GlowFx.Hdr(Warm, 2.2f), EndColor = Fire, Size = 0.04f, EndSize = 0.015f, Life = 0.9f });
            }
        }
    }
}
