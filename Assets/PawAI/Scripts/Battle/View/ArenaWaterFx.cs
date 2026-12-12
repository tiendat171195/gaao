using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Lội nước cạn ở bãi Hồ Sương (cùng kiểu hiệu ứng bơi của vườn, GardenSwimFx): bé + quái đứng trong nước ngập chân thì
    ///  * đi / chạy: vòng gợn nước lan ra quanh chân, giọt nước bắn lên luân phiên theo bước, chạy nhanh thì vệt bọt xòe 2 bên;
    ///  * đứng yên: vòng gợn nhỏ lan chậm;
    ///  * nhảy / vồ rồi đáp xuống: ùm, nước bắn tung + vòng sóng;
    ///  * trúng đòn: <see cref="Splash"/> bắn nước tại chỗ.
    /// Chỉ là hình: logic trận không đổi (không chậm đi trong nước).
    /// </summary>
    public sealed class ArenaWaterFx : MonoBehaviour
    {
        private static readonly Color Foam = new Color(0.9f, 0.95f, 0.98f, 0.55f);
        private static readonly Color Drop = new Color(0.78f, 0.87f, 0.96f, 0.75f);

        private sealed class Wader
        {
            public Vector3 Last;
            public bool Seen, InWater;
            public float StepIn, RingIn, BowIn;
            public int Side = 1;
            public int Frame;
        }

        private readonly Dictionary<int, Wader> _waders = new Dictionary<int, Wader>();
        private readonly List<int> _stale = new List<int>();
        private GlowFx _fx;
        private float _waterY;
        private int _frame;

        public static ArenaWaterFx Create(Transform parent, float waterY)
        {
            var go = new GameObject("WaterFx");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<ArenaWaterFx>();
            w._waterY = waterY;
            w._fx = GlowFx.Create(go.transform, 420);
            return w;
        }

        /// <summary>Gọi mỗi khung hình cho mỗi con đang đứng trong bãi (`key` riêng mỗi con, `radius` = bán kính thân ngang).</summary>
        /// <param name="wet">Chỗ đứng có nước (false = trên doi cát khô của Hồ Sương: không gợn sóng, không bắn nước).</param>
        public void Wade(int key, Vector3 feet, float radius, float dt, bool wet = true)
        {
            if (!_waders.TryGetValue(key, out Wader w)) _waders[key] = w = new Wader();
            w.Frame = _frame;
            if (dt <= 0f) return;   // khựng hình khi trúng đòn
            var surf = new Vector3(feet.x, _waterY + 0.01f, feet.z);
            bool inWater = wet && feet.y < _waterY + 0.22f;
            if (!w.Seen)
            {
                w.Seen = true;
                w.Last = feet;
                w.InWater = inWater;
                return;
            }
            Vector3 move = feet - w.Last;
            move.y = 0f;
            w.Last = feet;
            float speed = move.magnitude / dt;
            if (inWater && !w.InWater) Plunge(surf, radius);   // đáp xuống nước sau cú nhảy / vồ
            w.InWater = inWater;
            if (!inWater) return;

            Vector3 fwd = speed > 0.05f ? move / (speed * dt) : Vector3.forward;
            var right = new Vector3(fwd.z, 0f, -fwd.x);
            if (speed > 0.25f)
            {
                if ((w.StepIn -= dt) <= 0f)   // bước chân lội: gợn + giọt bắn luân phiên 2 bên
                {
                    w.StepIn = Mathf.Lerp(0.32f, 0.14f, Mathf.Clamp01(speed / 4f));
                    w.Side = -w.Side;
                    Vector3 paw = surf + fwd * (radius * 0.5f) + right * (w.Side * radius * 0.4f);
                    _fx.Ring(paw, Foam, radius * 0.15f, radius * 1.1f, 0.55f, true);
                    int drops = speed > 2f ? 4 : 2;
                    for (int i = 0; i < drops; i++)
                        _fx.Emit(new Glow
                        {
                            Pos = paw, Vel = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.7f, 1.3f), Random.Range(-0.3f, 0.3f)) + fwd * (0.15f * speed),
                            Color = Drop, EndColor = Drop, Size = 0.02f + radius * 0.06f, EndSize = 0.012f, Life = 0.4f, Gravity = 9f, Drag = 0.3f,
                            Shape = GlowShape.Dot, Facing = GlowFacing.Camera, Opacity = 0.45f,
                        });
                }
                if (speed > 1.6f && (w.BowIn -= dt) <= 0f)   // chạy nhanh: vệt bọt xòe chữ V
                {
                    w.BowIn = 0.09f;
                    Vector3 chest = surf + fwd * (radius * 0.8f);
                    for (int s = -1; s <= 1; s += 2)
                        _fx.Emit(new Glow
                        {
                            Pos = chest + right * (s * radius * 0.3f), Vel = (right * s * 0.75f - fwd * 0.65f).normalized * (0.3f + speed * 0.12f),
                            Color = Foam, EndColor = new Color(Foam.r, Foam.g, Foam.b, 0f), Size = 0.04f + radius * 0.1f, EndSize = 0.1f + radius * 0.4f,
                            Life = 0.7f, Drag = 1.4f, Stretch = 2f, Shape = GlowShape.Streak, Facing = GlowFacing.Ground, Opacity = 0.45f, FadeIn = 0.05f,
                        });
                }
            }
            if ((w.RingIn -= dt) <= 0f)   // vòng gợn quanh chân (đứng yên: chậm, thưa)
            {
                bool moving = speed > 0.25f;
                w.RingIn = moving ? 0.5f : Random.Range(1.2f, 1.8f);
                _fx.Ring(surf, Foam, radius * 0.8f, radius * (moving ? 2f : 2.6f), moving ? 0.9f : 1.6f, true);
            }
        }

        /// <summary>Hết khung hình: bỏ những con không còn gọi Wade (đã chết / rời bãi).</summary>
        public void EndFrame()
        {
            _stale.Clear();
            foreach (KeyValuePair<int, Wader> kv in _waders)
                if (kv.Value.Frame != _frame) _stale.Add(kv.Key);
            foreach (int k in _stale) _waders.Remove(k);
            _frame++;
        }

        /// <summary>Trúng đòn / đập đất trong nước: bắn nước tại `at` (chỉ lấy x, z).</summary>
        public void Splash(Vector3 at, float size)
        {
            var surf = new Vector3(at.x, _waterY + 0.01f, at.z);
            _fx.Ring(surf, Foam, size * 0.4f, size * 3f, 0.9f, true);
            int n = Mathf.Clamp(Mathf.RoundToInt(size * 30f), 5, 14);
            for (int i = 0; i < n; i++)
            {
                Vector2 d = Random.insideUnitCircle.normalized;
                _fx.Emit(new Glow
                {
                    Pos = surf + new Vector3(d.x, 0f, d.y) * (size * 0.5f),
                    Vel = new Vector3(d.x * Random.Range(0.4f, 1f), Random.Range(1.2f, 2.2f), d.y * Random.Range(0.4f, 1f)),
                    Color = Drop, EndColor = Drop, Size = 0.03f, EndSize = 0.015f, Life = 0.6f, Gravity = 9f, Drag = 0.25f,
                    Shape = GlowShape.Dot, Facing = GlowFacing.Camera, Opacity = 0.5f,
                });
            }
        }

        private void Plunge(Vector3 surf, float radius)
        {
            _fx.Ring(surf, Foam, radius * 0.5f, radius * 4f, 1.2f, true);
            _fx.Ring(surf, Foam, radius * 0.3f, radius * 2.6f, 0.9f, true);
            for (int i = 0; i < 12; i++)
            {
                Vector2 d = Random.insideUnitCircle.normalized;
                _fx.Emit(new Glow
                {
                    Pos = surf + new Vector3(d.x, 0f, d.y) * (radius * 0.6f),
                    Vel = new Vector3(d.x * Random.Range(0.4f, 0.9f), Random.Range(1.1f, 2f), d.y * Random.Range(0.4f, 0.9f)),
                    Color = Drop, EndColor = Drop, Size = 0.03f, EndSize = 0.015f, Life = 0.6f, Gravity = 9f, Drag = 0.25f,
                    Shape = GlowShape.Dot, Facing = GlowFacing.Camera, Opacity = 0.5f,
                });
            }
        }
    }
}
