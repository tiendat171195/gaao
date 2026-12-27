using System;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Bé bơi rẽ nước (thêm vào phần tắm hồ của PondBathView, không sửa nó): khi bé nổi bơi dưới hồ
    ///  * sóng mũi: đốm bọt mềm tản ra 2 bên ngực rồi tan ngay (27/12: hết vệt kẻ dài);
    ///  * chân khua nước: giọt nước nhỏ bắn lên luân phiên trái / phải trước ngực;
    ///  * vòng bọt sát thân (chỗ mặt nước chạm lông), loang ra sau lưng;
    ///  * lúc nổi yên: vòng gợn nhỏ lan ra chậm;
    ///  * vừa chuyển từ lội sang bơi (nước ngập thân): ùm 1 cái, nước bắn tung + vòng sóng to.
    /// Gợn tròn loang sau lưng do shader nước vẽ (GardenScenery → _PawAIWake*).
    /// </summary>
    public sealed class GardenSwimFx : MonoBehaviour
    {
        private static readonly Color Foam = new Color(0.9f, 0.95f, 0.98f, 0.6f);
        private static readonly Color Drop = new Color(0.78f, 0.87f, 0.96f, 0.75f);

        private GardenScenery _scenery;
        private Func<PetController> _pet;
        private GlowFx _fx;
        private bool _swimming;
        private float _bowIn, _paddleIn, _ringIn, _radius = 0.18f;
        private int _side = 1;
        private PetController _sized;

        /// <summary>Đang bơi (nước ngập thân) — bảng DEV / test xem.</summary>
        public bool Swimming => _swimming;

        public static GardenSwimFx Create(Transform parent, GardenScenery scenery, Func<PetController> pet)
        {
            var go = new GameObject("SwimFx");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<GardenSwimFx>();
            s._scenery = scenery;
            s._pet = pet;
            s._fx = GlowFx.Create(go.transform, 360);
            return s;
        }

        public void Step(float dt)
        {
            PetController pc = _pet != null ? _pet() : null;
            PondBathView bath = pc != null ? pc.Bath : null;
            GardenTerrain terrain = _scenery != null ? _scenery.Terrain : null;
            if (bath == null || terrain == null || !bath.InWater)
            {
                _swimming = false;
                return;
            }
            if (_sized != pc) Measure(pc);
            Transform t = pc.transform;
            Vector3 pos = t.position;
            float depth = terrain.WaterDepth(new System.Numerics.Vector2(pos.x, pos.z));
            float level = terrain.WaterLevel;
            bool swim = depth > Mathf.Max(0.12f, _radius * 0.9f);
            float speed = bath.Speed;
            Vector3 fwd = t.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd.Normalize();
            var right = new Vector3(fwd.z, 0f, -fwd.x);
            var surf = new Vector3(pos.x, level + 0.012f, pos.z);

            if (swim && !_swimming) Plunge(surf);
            _swimming = swim;
            if (!swim) return;

            if (speed > 0.12f)
            {
                // bọt mềm 2 bên ngực
                if ((_bowIn -= dt) <= 0f)
                {
                    _bowIn = Mathf.Lerp(0.16f, 0.07f, Mathf.Clamp01(speed / 1.2f));
                    var soft = new Color(Foam.r, Foam.g, Foam.b, 0.32f);
                    Vector3 chest = surf + fwd * (_radius * 0.9f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 out_ = (right * s * 0.75f - fwd * 0.65f).normalized;
                        _fx.Emit(new Glow
                        {
                            Pos = chest + right * (s * _radius * 0.35f), Vel = out_ * (0.2f + speed * 0.2f),
                            Color = soft, EndColor = new Color(Foam.r, Foam.g, Foam.b, 0f),
                            Size = 0.05f * _radius / 0.18f, EndSize = 0.17f * _radius / 0.18f, Life = 0.6f, Drag = 1.8f,
                            Shape = GlowShape.Dot, Facing = GlowFacing.Ground, Opacity = 0.3f, FadeIn = 0.1f,
                        });
                    }
                }
                // chân khua: giọt nước bắn luân phiên 2 bên trước ngực
                if ((_paddleIn -= dt) <= 0f)
                {
                    _paddleIn = Mathf.Lerp(0.3f, 0.16f, Mathf.Clamp01(speed / 1.2f));
                    _side = -_side;
                    Vector3 paw = surf + fwd * (_radius * 0.7f) + right * (_side * _radius * 0.45f);
                    for (int i = 0; i < 3; i++)
                        _fx.Emit(new Glow
                        {
                            Pos = paw, Vel = new Vector3(UnityEngine.Random.Range(-0.25f, 0.25f), UnityEngine.Random.Range(0.6f, 1.1f), UnityEngine.Random.Range(-0.25f, 0.25f)) - fwd * 0.2f,
                            Color = Drop, EndColor = Drop, Size = 0.022f, EndSize = 0.012f, Life = 0.4f, Gravity = 9f, Drag = 0.3f,
                            Shape = GlowShape.Dot, Facing = GlowFacing.Camera, Opacity = 0.45f,
                        });
                    _fx.Ring(paw, Foam, 0.03f, 0.16f, 0.5f, true);
                }
            }
            // vòng bọt sát thân, loang ra (bơi nhanh thì dày hơn)
            if ((_ringIn -= dt) <= 0f)
            {
                _ringIn = speed > 0.12f ? 0.45f : 1.3f;
                _fx.Ring(surf - fwd * (speed > 0.12f ? _radius * 0.3f : 0f), Foam, _radius * 0.9f, _radius * (speed > 0.12f ? 2.4f : 3f), speed > 0.12f ? 1.1f : 1.8f, true);
            }
        }

        /// <summary>Ùm: nước ngập thân lần đầu — bắn nước tung tóe + vòng sóng to.</summary>
        private void Plunge(Vector3 surf)
        {
            _fx.Ring(surf, Foam, _radius * 0.5f, _radius * 4.5f, 1.4f, true);
            _fx.Ring(surf, Foam, _radius * 0.3f, _radius * 3f, 1.0f, true);
            for (int i = 0; i < 14; i++)
            {
                Vector2 d = UnityEngine.Random.insideUnitCircle.normalized;
                _fx.Emit(new Glow
                {
                    Pos = surf + new Vector3(d.x, 0f, d.y) * (_radius * 0.6f),
                    Vel = new Vector3(d.x * UnityEngine.Random.Range(0.4f, 0.9f), UnityEngine.Random.Range(1.1f, 2f), d.y * UnityEngine.Random.Range(0.4f, 0.9f)),
                    Color = Drop, EndColor = Drop, Size = 0.03f, EndSize = 0.015f, Life = 0.6f, Gravity = 9f, Drag = 0.25f,
                    Shape = GlowShape.Dot, Facing = GlowFacing.Camera, Opacity = 0.5f,
                });
            }
        }

        /// <summary>Cỡ thân bé (bán kính ngang) để hiệu ứng vừa người: mèo con nhỏ, rồng lớn.</summary>
        private void Measure(PetController pc)
        {
            _sized = pc;
            bool any = false;
            Bounds b = default;
            foreach (Renderer r in pc.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            _radius = any ? Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z) * 0.8f, 0.1f, 0.6f) : 0.18f;
        }
    }
}
