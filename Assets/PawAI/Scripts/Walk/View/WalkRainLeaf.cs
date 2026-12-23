using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using UnityEngine;

namespace PawAI.Walk.View
{
    /// <summary>
    /// Trời mưa lúc đi dạo (23/12): bé ngậm cọng 1 lá sen che trên đầu. Lá theo miệng bé nhưng giữ gần thẳng đứng, đung đưa theo bước;
    /// giọt mưa nảy trên mặt lá rồi lăn xuống rơi quanh mép. Tạnh thì lá thu lại. Chỉ là hình, không đổi điểm số gì.
    /// </summary>
    public sealed class WalkRainLeaf : MonoBehaviour
    {
        private Transform _head, _leaf;
        private System.Func<Vector3> _mouth;
        private Vector3 _grip;   // đầu cọng (chỗ ngậm) trong toạ độ của lá
        private float _radius, _k, _drip, _splash, _sway, _swayV;
        private Vector3 _last;
        private GlowFx _glow;
        private bool _on;

        /// <summary>Lá đang che trên đầu bé.</summary>
        public bool Up => _on;

        /// <summary>
        /// `head` = tâm đầu bé (+Z hướng mặt), `radius` = bán kính đầu theo đơn vị của `head`, `mouth` = miệng (thế giới, cọng lá ngậm ở đây).
        /// Chưa có đầu (thú chưa dựng xong) thì trả null.
        /// </summary>
        public static WalkRainLeaf Create(Transform parent, Transform head, float radius, System.Func<Vector3> mouth, GlowFx glow)
        {
            if (head == null || mouth == null) return null;
            var go = new GameObject("RainLeaf");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<WalkRainLeaf>();
            v._head = head;
            v._radius = Mathf.Max(0.01f, radius);
            v._mouth = mouth;
            v._glow = glow;
            return v;
        }

        /// <summary>`rain` 0..1. Lá mở ra khi mưa rõ, thu lại lúc gần tạnh (2 ngưỡng khác nhau: mưa lất phất khỏi bật tắt liên tục).</summary>
        public void Tick(float rain, float dt)
        {
            _on = _on ? rain > 0.1f : rain > 0.25f;
            _k = Mathf.MoveTowards(_k, _on ? 1f : 0f, dt / (_on ? 0.55f : 0.35f));
            if (_k <= 0f)
            {
                if (_leaf != null && _leaf.gameObject.activeSelf) _leaf.gameObject.SetActive(false);
                return;
            }
            if (_leaf == null)
            {
                Vector3 m = _head.InverseTransformPoint(_mouth()) / _radius;
                float my = Mathf.Clamp(m.y, -1.4f, 0.4f), mz = Mathf.Clamp(m.z, 0.5f, 2.6f);
                GameObject go = SceneryUnity.Spawn(TrinketGen.RainLeaf(my, mz), transform, "Leaf");
                if (go == null) return;
                _leaf = go.transform;
                System.Numerics.Vector3 g = TrinketGen.RainLeafMouth(my, mz);
                _grip = new Vector3(g.X, g.Y, g.Z);
                _last = _mouth();
            }
            if (!_leaf.gameObject.activeSelf) _leaf.gameObject.SetActive(true);
            if (_k > 0.95f && _glow != null) Drops(rain, dt);
        }

        private void LateUpdate()
        {
            if (_leaf == null || !_leaf.gameObject.activeSelf || _head == null) return;
            float size = _radius * _head.lossyScale.x, dt = Mathf.Max(1e-4f, Time.deltaTime);
            Vector3 at = _mouth(), face = _head.forward;
            face.y = 0f;
            Quaternion level = Quaternion.LookRotation(face.sqrMagnitude > 1e-5f ? face.normalized : Vector3.forward, Vector3.up);
            // lá nhẹ: trễ theo nhịp bước lên xuống, rung thêm 1 chút rồi tắt
            float bump = Mathf.Clamp((at.y - _last.y) / dt, -1.2f, 1.2f);
            _last = at;
            _swayV += (-bump * 26f - _sway * 90f - _swayV * 9f) * Mathf.Min(dt, 0.03f);
            _sway = Mathf.Clamp(_sway + _swayV * Mathf.Min(dt, 0.03f), -9f, 9f);
            float pop = _k >= 1f ? 1f : _k * (1.9f - 0.9f * _k);
            _leaf.rotation = Quaternion.Slerp(level, _head.rotation, 0.3f) * Quaternion.Euler(-5f + _sway, 0f, 1.6f * Mathf.Sin(Time.time * 1.7f));
            _leaf.localScale = Vector3.one * (size * Mathf.Max(0.02f, pop));
            _leaf.position = at - _leaf.rotation * (_grip * _leaf.localScale.x);   // xoay quanh miệng: bé cúi ngửi đất cọng lá vẫn nằm trong miệng
        }

        private void Drops(float rain, float dt)
        {
            _drip -= dt * (0.4f + rain);
            if (_drip <= 0f)   // giọt nặng dần ở mép lá rồi rơi
            {
                _drip = Random.Range(0.14f, 0.4f);
                float a = Random.value * Mathf.PI * 2f;
                Vector3 rim = _leaf.TransformPoint(new Vector3(Mathf.Sin(a) * 2.2f, 0.8f, Mathf.Cos(a) * 2.2f));
                _glow.Emit(new Glow
                {
                    Pos = rim, Vel = new Vector3(0f, -0.35f, 0f), Gravity = 5f, Life = 0.42f, Size = 0.016f, EndSize = 0.012f, Stretch = 2.6f,
                    Color = new Color(0.8f, 0.92f, 1f, 0.85f), EndColor = new Color(0.8f, 0.92f, 1f, 0.5f), Opacity = 0.7f, Shape = GlowShape.Dot, Facing = GlowFacing.Velocity,
                });
            }
            _splash -= dt * (0.3f + rain);
            if (_splash <= 0f)   // hạt mưa nảy trên mặt lá
            {
                _splash = Random.Range(0.05f, 0.14f);
                float a = Random.value * Mathf.PI * 2f, r = Mathf.Sqrt(Random.value) * 1.8f;
                Vector3 top = _leaf.TransformPoint(new Vector3(Mathf.Sin(a) * r, 1.45f - 0.1f * r * r, Mathf.Cos(a) * r));
                for (int i = 0; i < 2; i++)
                    _glow.Emit(new Glow
                    {
                        Pos = top, Vel = new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0.35f, 0.7f), Random.Range(-0.35f, 0.35f)), Gravity = 5f, Life = 0.22f,
                        Size = 0.012f, EndSize = 0.006f, Color = new Color(0.85f, 0.95f, 1f, 0.8f), EndColor = new Color(0.85f, 0.95f, 1f, 0f), Opacity = 0.5f, Shape = GlowShape.Dot,
                    });
            }
        }
    }
}
