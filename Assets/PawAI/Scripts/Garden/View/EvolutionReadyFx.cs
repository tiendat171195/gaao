using System.Collections.Generic;
using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Bé đủ giờ lớn, chờ bạn chạm (Phase 23). 26/12 thay đĩa vàng phẳng + bong bóng cũ: vòng dấu chân mảnh ôm mặt đất thở nhẹ, bụi sáng và vài cánh hoa
    /// lững lờ bay lên, lông bé viền sáng dịu. Đủ thấy từ xa mà vẫn nhìn rõ bé. Cũng lo chùm sáng ngắn khi bé lớn không qua lễ (bảng DEV).
    /// </summary>
    public sealed class EvolutionReadyFx : MonoBehaviour
    {
        private GlowFx _fx;
        private bool _on;
        private float _shown, _emitT, _unit = 0.45f, _measureT;
        private Color _gold, _accent;
        private readonly List<Material> _mats = new List<Material>();

        public bool On => _on;

        public static EvolutionReadyFx Attach(GameObject pet) => pet.GetComponent<EvolutionReadyFx>() ?? pet.AddComponent<EvolutionReadyFx>();

        public void Set(bool on, AdultForm form)
        {
            if (_on && !on) EvolutionCeremonyFx.SetFlash(gameObject, 0f, _mats);   // nhường ngay cho lễ (lễ tự đặt độ sáng của bé)
            _on = on;
            Color a = EvolutionCeremonyFx.Accent(form);
            _accent = GlowFx.Hdr(a, 1.3f);
            _gold = new Color(1.9f, 1.3f, 0.5f);
            if (on) _measureT = 0f;
        }

        /// <summary>Lớn lên không qua lễ: 1 chùm sáng + cánh hoa.</summary>
        public void Pop(AdultForm form)
        {
            if (!Make()) return;
            float u = EvolutionCeremonyFx.Measure(gameObject);
            Vector3 o = transform.position, heart = o + Vector3.up * u;
            Color accent = GlowFx.Hdr(EvolutionCeremonyFx.Accent(form), 1.4f), gold = new Color(1.9f, 1.55f, 0.85f);
            _fx.Emit(new Glow { Pos = o + Vector3.up * 0.05f, Size = u, EndSize = 7f * u, Color = gold, EndColor = accent, Life = 1.1f, Shape = GlowShape.Halo, Facing = GlowFacing.Ground, Opacity = 0.12f });
            _fx.Burst(heart, gold, 30, 3.6f * u, 0.18f * u, 1.4f, accent, gravity: 1.2f * u, drag: 1.6f, shape: GlowShape.Star);
            _fx.Burst(heart, accent, 18, 3f * u, 0.26f * u, 2f, accent, gravity: 1.2f * u, drag: 1.3f, shape: GlowShape.Petal, opacity: 0.35f);
        }

        private bool Make()
        {
            if (_fx == null)
            {
                _fx = GlowFx.Create(transform.parent != null ? transform.parent : transform, 160);
                _fx.GroundHeight = GardenGround.Height;
            }
            return _fx.Ready;
        }

        private void Update()
        {
            float dt = Time.deltaTime, t = Time.time;
            _shown = Mathf.MoveTowards(_shown, _on ? 1f : 0f, dt * 1.6f);
            if (_shown <= 0f || !Make()) return;
            if ((_measureT -= dt) <= 0f)
            {
                _measureT = 2f;
                _unit = EvolutionCeremonyFx.Measure(gameObject);
                if (_on) EvolutionCeremonyFx.FindFlash(gameObject, _mats);   // chờ có khi hàng giờ: 2 giây mới tìm lại vật liệu 1 lần
            }
            float u = _unit, breath = 0.5f + 0.5f * Mathf.Sin(t * 1.9f), k = _shown * _shown;
            Vector3 o = transform.position, at = o + Vector3.up * 0.05f;
            Color ring = _gold, soft = _accent;
            ring.a = k * (0.7f + 0.3f * breath);
            soft.a = k * (0.34f + 0.16f * breath);
            float r = (1.62f + 0.06f * breath) * u;
            _fx.DrawRim(at, r * 0.8f, r, t * 9f, 16, GlowShape.Rim, ring, 0.3f, _on ? EvolutionBloom.Smooth(_shown) : 1f);
            _fx.Draw(new Glow { Pos = at, Size = r * 2.7f, Color = soft, Shape = GlowShape.Dot, Facing = GlowFacing.Ground });
            if (_on)
                foreach (Material m in _mats)
                    if (m != null) m.SetFloat(EvolutionCeremonyFx.FlashId, k * (0.1f + 0.1f * breath));
            if (!_on || (_emitT -= dt) > 0f) return;
            _emitT = 0.11f;
            float a = Random.Range(0f, Mathf.PI * 2f), far = Random.Range(0.7f, 1.35f) * u;
            bool petal = Random.value < 0.22f;
            _fx.Emit(new Glow
            {
                Pos = o + new Vector3(Mathf.Cos(a) * far, 0.05f, Mathf.Sin(a) * far), Vel = new Vector3(-Mathf.Sin(a) * 0.35f, Random.Range(0.55f, 1.1f), Mathf.Cos(a) * 0.35f) * u,
                Size = (petal ? 0.2f : Random.Range(0.06f, 0.13f)) * u, EndSize = petal ? 0.12f * u : 0f, Color = petal || Random.value < 0.35f ? _accent : _gold, EndColor = _gold,
                Life = Random.Range(1.5f, 2.4f), FadeIn = 0.2f, Shape = petal ? GlowShape.Petal : Random.value < 0.35f ? GlowShape.Star : GlowShape.Dot,
                Angle = Random.Range(0f, 360f), Spin = Random.Range(-70f, 70f), Opacity = petal ? 0.3f : 0f,
            });
        }

        private void OnDisable() => EvolutionCeremonyFx.SetFlash(gameObject, 0f, _mats);

        private void OnDestroy()
        {
            if (_fx != null) Destroy(_fx.gameObject);
        }
    }
}
