using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>Hiệu ứng nhỏ trong trận: tia văng, vòng sáng, vệt chém, chữ nổi lên — tự hủy.</summary>
    public sealed class FxBurst : MonoBehaviour
    {
        private readonly List<Transform> _bits = new List<Transform>();
        private readonly List<Vector3> _vel = new List<Vector3>();
        private float _t, _life = 0.6f;
        private Transform _ring;
        private Transform _slash;
        private float _slashLen, _slashWidth;
        private TextMesh _text;
        private Vector3 _textStart;

        /// <summary>Quay mặt về camera (chữ, vòng, vệt chém) — màn đấu dọc nhìn từ sau lưng bé, màn săn nhìn từ trên.</summary>
        private bool _face;
        private float _spin;

        public static void Spark(Transform parent, Vector3 at, Color color, int count, float speed = 2.2f)
        {
            var fx = new GameObject("Spark").AddComponent<FxBurst>();
            fx.transform.SetParent(parent, true);
            fx.transform.position = at;
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count * Mathf.PI * 2f;
                Transform b = Prim.Make(PrimitiveType.Sphere, fx.transform, Vector3.zero, Vector3.one * 0.06f, color, smoothness: 0.9f).transform;
                fx._bits.Add(b);
                fx._vel.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.8f + 0.4f, Mathf.Sin(a * 3f) * 0.4f) * speed);
            }
        }

        public static void Ring(Transform parent, Vector3 at, Color color)
        {
            var fx = new GameObject("Ring").AddComponent<FxBurst>();
            fx.transform.SetParent(parent, true);
            fx.transform.position = at;
            fx._ring = Prim.Make(PrimitiveType.Sphere, fx.transform, Vector3.zero, Vector3.zero, color, smoothness: 0.9f).transform;
            fx._life = 0.4f;
            fx.FaceCamera(0f);
        }

        /// <summary>Vệt chém: vạch sáng vụt dài ra rồi mảnh dần (nghiêng `angleDeg` độ trên mặt màn hình).</summary>
        public static void Slash(Transform parent, Vector3 at, Color color, float angleDeg, float length = 0.9f, float width = 0.07f)
        {
            var fx = new GameObject("Slash").AddComponent<FxBurst>();
            fx.transform.SetParent(parent, true);
            fx.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, angleDeg));
            fx._slash = Prim.Make(PrimitiveType.Cube, fx.transform, Vector3.zero, Vector3.zero, color, smoothness: 0.9f).transform;
            fx._slashLen = length;
            fx._slashWidth = width;
            fx._life = 0.24f;
            fx.FaceCamera(angleDeg);
        }

        public static void Popup(Transform parent, Vector3 at, string text, Color color, float height = 0.22f)
        {
            var fx = new GameObject("Popup").AddComponent<FxBurst>();
            fx.transform.SetParent(parent, true);
            fx.transform.position = at;
            fx._text = Garden.View.MemorialView.Text3D(fx.transform, Vector3.zero, text, height, color, FontStyle.Bold);
            fx._textStart = fx._text.transform.localPosition;
            fx._life = 0.9f;
            fx.FaceCamera(0f);
        }

        private void FaceCamera(float spin)
        {
            _face = true;
            _spin = spin;
            Camera cam = Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, spin);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _t += dt;
            float k = Mathf.Clamp01(_t / _life);
            if (_face)
            {
                Camera cam = Camera.main;
                if (cam != null) transform.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, _spin);
            }
            for (int i = 0; i < _bits.Count; i++)
            {
                _vel[i] += Vector3.up * (-5f * dt);
                _bits[i].localPosition += _vel[i] * dt;
                _bits[i].localScale = Vector3.one * 0.06f * (1f - k);
            }
            if (_ring != null) _ring.localScale = new Vector3(1f, 1f, 0.2f) * (0.3f + 1.2f * k) * (1f - k);
            if (_slash != null)
            {
                float grow = Mathf.Clamp01(k / 0.35f), thin = 1f - Mathf.Clamp01((k - 0.35f) / 0.65f);
                _slash.localScale = new Vector3(_slashLen * grow, _slashWidth * thin, _slashWidth * thin);
            }
            if (_text != null)
            {
                _text.transform.localPosition = _textStart + Vector3.up * (0.4f * k);
                _text.transform.localScale = Vector3.one * (k < 0.15f ? k / 0.15f : 1f);
            }
            if (_t >= _life) Destroy(gameObject);
        }
    }
}
