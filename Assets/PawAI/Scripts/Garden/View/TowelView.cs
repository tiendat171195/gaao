using PawAI.Garden.Scenery;
using UnityEngine;
using UnityEngine.Rendering;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Chiếc khăn lau khô bé sau tắm (17/12, Dat: "thêm việc lau cho bé sau tắm"): bạn xoa lên người bé đang ướt thì khăn hiện ra vắt trên lưng,
    /// trượt theo tay xoa, xoa qua lại thì khăn chà nghiêng nghiêng như đang lau thật. Thôi xoa: khăn nhấc lên thu nhỏ biến đi.
    /// Bé ngồi chờ lau: khăn gấp gọn nằm trên cỏ cạnh bé (gợi ý bạn lấy khăn lau). Hình theo <see cref="TowelGen"/>.
    /// </summary>
    public sealed class TowelView : MonoBehaviour
    {
        private Transform _pet;
        private Vector3 _pos, _vel, _lastHand, _lastRaw;
        private float _pop, _scrub, _scrubVel, _body = 0.55f;
        private bool _on, _folded;

        public static TowelView Create(Transform parent)
        {
            GameObject go = SceneryUnity.Spawn(TowelGen.Towel(Random.Range(0, 1000)), parent, "Towel", ShadowCastingMode.Off);
            var t = go.AddComponent<TowelView>();
            go.transform.localScale = Vector3.zero;
            return t;
        }

        /// <summary>Đang hiện (vắt trên lưng hoặc gấp cạnh bé).</summary>
        public bool Showing => _on || _pop > 0.01f;

        /// <summary>
        /// Đang xoa: khăn vắt trên lưng bé `pet` ở điểm `at`, chà theo tay `hand` (xoa ngang: khăn nghiêng qua lại). `body` = cỡ khăn (0,55 = chuẩn).
        /// </summary>
        public void Rub(Transform pet, Vector3 at, Vector3 hand, float body)
        {
            if (!_on || _folded) _lastRaw = hand;
            if (_folded) _pos = transform.position;   // nhấc khăn đang gấp lên lưng
            _pet = pet;
            _body = Mathf.Clamp(body, 0.2f, 1.8f);
            _on = true;
            _folded = false;
            _lastHand = at;
            Vector3 d = hand - _lastRaw;
            _lastRaw = hand;
            _scrubVel += Vector3.Dot(d, pet.right) * 28f + Vector3.Dot(d, pet.forward) * 14f;
        }

        /// <summary>Bé ngồi chờ lau: khăn gấp gọn nằm trên cỏ cạnh bé.</summary>
        public void Offer(Transform pet, float body)
        {
            _pet = pet;
            _body = Mathf.Clamp(body, 0.2f, 1.8f);
            _on = true;
            _folded = true;
        }

        public void Hide() => _on = false;

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            _pop = Mathf.MoveTowards(_pop, _on ? 1f : 0f, dt * (_on ? 5f : 3.5f));
            if (_pop <= 0f || _pet == null)
            {
                transform.localScale = Vector3.zero;
                return;
            }
            float k = _body / 0.55f;
            Vector3 up = Vector3.up;
            Quaternion face = Quaternion.LookRotation(Flat(_pet.forward), up);
            Vector3 want;
            Quaternion rot;
            Vector3 scale;
            if (_folded)   // gấp làm 4 nằm trên cỏ, cạnh chân trước bé
            {
                want = _pet.position + _pet.right * (0.28f * k) + _pet.forward * (0.12f * k) + up * (0.035f * k);
                rot = face * Quaternion.Euler(0f, 18f, 0f);
                scale = new Vector3(0.42f, 0.25f, 0.85f) * k;
            }
            else   // vắt trên lưng ở chỗ tay xoa, chà qua lại
            {
                want = _lastHand + up * (0.015f * k);   // _lastHand = đỉnh lông ở chỗ xoa (PetController đo từ hình thật)
                _scrubVel += (-_scrub * 60f - _scrubVel * 9f) * dt;   // lò xo: chà rồi trả về giữa
                _scrub += _scrubVel * dt;
                _scrub = Mathf.Clamp(_scrub, -18f, 18f);
                rot = face * Quaternion.Euler(0f, _scrub * 0.6f, _scrub);
                scale = Vector3.one * k;
            }
            _pos = Vector3.SmoothDamp(_pos == Vector3.zero ? want : _pos, want, ref _vel, _folded ? 0.12f : 0.05f);
            float pop = Ease(_pop);
            transform.SetPositionAndRotation(_pos + up * ((1f - pop) * 0.08f * k), rot);
            transform.localScale = scale * Mathf.Lerp(0.6f, 1f, pop) * (pop > 0.02f ? 1f : 0f);
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }

        private static float Ease(float x) => x * x * (3f - 2f * x);
    }
}
