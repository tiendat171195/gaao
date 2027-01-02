using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace PawAI.Walk.View
{
    /// <summary>
    /// "Điều lạ hôm nay" trên đường dạo (2/1, G110): khinh khí cầu, diều, bong bóng, đèn trời, sứa ánh sáng, cá voi mây... Mỗi lúc 1 loại, trôi trong khung hình phía trước máy quay,
    /// ra khỏi khung lâu thì quay lại từ phía trước. Chạm vào thì mỗi loại đáp 1 kiểu. Luật chọn nằm ở <see cref="WalkExtras"/>.
    /// </summary>
    public sealed class WalkWonderView : MonoBehaviour
    {
        /// <summary>Cách bày 1 loại: bao nhiêu món, cách máy (m), cao trên đường chân trời (độ), cỡ, trôi nhanh (m/s), bay lên (m/s).</summary>
        private readonly struct Look
        {
            public readonly int Count;
            public readonly float Near, Far, Low, High, Size, Drift, Rise;

            public Look(int count, float near, float far, float low, float high, float size, float drift, float rise)
            {
                Count = count;
                Near = near;
                Far = far;
                Low = low;
                High = high;
                Size = size;
                Drift = drift;
                Rise = rise;
            }
        }

        private static Look Of(WalkWonder k)
        {
            switch (k)
            {
                case WalkWonder.Balloons: return new Look(6, 42f, 92f, 5f, 15f, 1f, 0.9f, 0f);
                case WalkWonder.Kites: return new Look(5, 15f, 27f, 9f, 18f, 1.5f, 0.5f, 0f);
                case WalkWonder.Bubbles: return new Look(18, 3.2f, 13f, -6f, 15f, 1f, 0.3f, 0.1f);
                case WalkWonder.Lanterns: return new Look(16, 9f, 46f, 2f, 17f, 1.7f, 0.2f, 0.3f);
                case WalkWonder.Seeds: return new Look(18, 4.5f, 17f, 0f, 16f, 1.1f, 0.5f, -0.06f);
                case WalkWonder.Planes: return new Look(6, 6f, 15f, 4f, 15f, 1f, 0f, 0f);
                case WalkWonder.Umbrellas: return new Look(9, 5f, 15f, 2f, 15f, 0.8f, 0.25f, 0f);
                case WalkWonder.Jellies: return new Look(9, 7f, 26f, 4f, 16f, 1.35f, 0.22f, 0.05f);
                case WalkWonder.Whale: return new Look(2, 58f, 58f, 13f, 13f, 1.2f, 1.7f, 0f);
                case WalkWonder.PetalDance: return new Look(4, 6f, 15f, -4f, 4f, 1.1f, 0.35f, 0f);
                case WalkWonder.Carps: return new Look(7, 9f, 22f, 6f, 17f, 1.15f, 0.25f, 0f);
                case WalkWonder.GlowBlooms: return new Look(13, 5f, 20f, 0f, 15f, 1.5f, 0.15f, 0.05f);
                case WalkWonder.RainNotes: return new Look(12, 4.5f, 13f, -2f, 14f, 0.9f, 0.12f, 0f);
                case WalkWonder.Crystals: return new Look(11, 5f, 18f, 1f, 16f, 1.1f, 0.18f, -0.03f);
                default: return new Look(0, 1f, 1f, 0f, 0f, 1f, 0f, 0f);
            }
        }

        private sealed class Bit
        {
            public Transform T, Tail;
            public Vector3 Pos, Vel, Mid;
            public float Size, Grow, Phase, Act = -1f, Lost, Yaw, Wait;
            public int Variant;
        }

        private const float ActFor = 1.5f;

        private Transform _stage;
        private WalkMap _map;
        private Camera _cam;
        private GlowFx _fx;
        private WalkSkyView _sky;
        private readonly List<Bit> _bits = new List<Bit>();
        private Look _look;
        private float _left, _age, _streakIn, _streakAge = 99f;
        private Vector3 _streakAt;
        private bool _leaving;

        /// <summary>Tung cánh hoa ra quanh 1 chỗ trong cảnh (WalkStage nối vào WalkLeaves).</summary>
        public System.Action<Vector3, int> Scatter;

        /// <summary>Loại đang hiện (-1 = trời thường).</summary>
        public int Kind { get; private set; } = -1;

        /// <summary>Vài giây đầu bé ngước nhìn món gần nhất (thế giới); null = thôi nhìn.</summary>
        public Vector3? Glance { get; private set; }

        public static WalkWonderView Create(Transform stage, WalkMap map, Camera cam, GlowFx fx, WalkSkyView sky)
        {
            var go = new GameObject("WalkWonders");
            go.transform.SetParent(stage, false);
            var v = go.AddComponent<WalkWonderView>();
            v._stage = stage;
            v._map = map;
            v._cam = cam;
            v._fx = fx;
            v._sky = sky;
            return v;
        }

        // ------------------------------------------------------------------ tới / đi

        public void Begin(WalkWonder kind, float seconds)
        {
            Clear();
            Kind = (int)kind;
            _look = Of(kind);
            _left = seconds;
            _age = 0f;
            _leaving = false;
            _streakIn = 1f;
            int count = WalkWorld.LowEnd && _look.Count > 8 ? _look.Count * 2 / 3 : _look.Count;
            for (int i = 0; i < count; i++)
            {
                var b = new Bit { Variant = i, Phase = Random.value * 10f };
                GameObject go = kind == WalkWonder.Bubbles ? null : SceneryUnity.Spawn(WalkWonderGen.Make(kind, i), transform, "Wonder" + i, ShadowCastingMode.Off);
                if (go != null) b.T = go.transform;
                if (kind == WalkWonder.Whale)
                {
                    b.Tail = SceneryUnity.Spawn(WalkWonderGen.WhaleTail(), b.T, "Tail", ShadowCastingMode.Off).transform;
                    System.Numerics.Vector3 at = WalkWonderGen.WhaleTailAt;
                    b.Tail.localPosition = new Vector3(at.X, at.Y, at.Z);
                }
                _bits.Add(b);
                Put(b, true);
            }
        }

        private void Clear()
        {
            foreach (Bit b in _bits) Free(b);
            _bits.Clear();
            Kind = -1;
            Glance = null;
        }

        private static void Free(Bit b)
        {
            if (b.T == null) return;
            foreach (MeshFilter f in b.T.GetComponentsInChildren<MeshFilter>(true)) Destroy(f.sharedMesh);
            Destroy(b.T.gameObject);
        }

        private void OnDestroy() => Clear();

        /// <summary>Đặt 1 món vào khung hình phía trước máy quay (`first` = lúc mới tới: rải đều, không dồn 1 chỗ).</summary>
        private void Put(Bit b, bool first)
        {
            Vector3 eye = Eye(out float yaw);
            int n = Mathf.Max(1, _bits.Count);
            float across = first ? Mathf.Lerp(-15f, 15f, ((b.Variant * 0.618f) % 1f)) : Random.Range(-17f, 17f);
            float dist = Mathf.Lerp(_look.Near, _look.Far, first ? (b.Variant + 0.5f) / n : Random.value), high = Random.Range(_look.Low, _look.High);
            b.Size = _look.Size * Random.Range(0.85f, 1.2f);
            b.Yaw = Random.value * 360f;
            b.Act = -1f;
            b.Lost = 0f;
            b.Grow = 0f;
            Vector3 wind = _sky != null ? _sky.WindDirection : Vector3.right;
            b.Vel = new Vector3(wind.x, 0f, wind.z) * (_look.Drift * Random.Range(0.7f, 1.3f)) + Vector3.up * (_look.Rise * Random.Range(0.6f, 1.4f));
            if (Kind == (int)WalkWonder.Whale)   // mẹ bơi ngang từ mép này sang mép kia, con bơi sát bên
            {
                across = b.Variant == 0 ? -19f : -14f;
                high = b.Variant == 0 ? 13f : 9.5f;
                b.Size = b.Variant == 0 ? 1.25f : 0.45f;
                float side = (yaw + 90f) * Mathf.Deg2Rad;
                b.Vel = new Vector3(Mathf.Sin(side), 0f, Mathf.Cos(side)) * _look.Drift;
                b.Yaw = yaw + 78f;
            }
            if (Kind == (int)WalkWonder.Bubbles) b.Size = Random.Range(0.14f, 0.42f);
            float a = (yaw + across) * Mathf.Deg2Rad;
            b.Pos = b.Mid = eye + new Vector3(Mathf.Sin(a), Mathf.Tan(high * Mathf.Deg2Rad), Mathf.Cos(a)) * dist;
            float floor = _map.Height(b.Pos.x, b.Pos.z) + 0.9f;
            if (b.Pos.y < floor) b.Pos.y = b.Mid.y = floor;
            if (!first) b.Wait = Random.Range(0f, 1.5f);
        }

        /// <summary>Chỗ máy quay (toạ độ trong cảnh) + hướng nhìn ngang (độ).</summary>
        private Vector3 Eye(out float yaw)
        {
            if (_cam == null)
            {
                yaw = 0f;
                return Vector3.zero;
            }
            Vector3 f = _cam.transform.forward;
            yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            return _stage.InverseTransformPoint(_cam.transform.position);
        }

        // ------------------------------------------------------------------ mỗi khung hình

        /// <summary>`walk` = bé đang đi (m/s, trong cảnh): món ở xa trôi theo một phần cho khỏi tụt lại sau.</summary>
        public void Step(float dt, Vector3 walk)
        {
            if (Kind < 0) return;
            _age += dt;
            if ((_left -= dt) <= 0f) _leaving = true;
            Glance = null;
            if (Kind == (int)WalkWonder.Meteors)
            {
                Streaks(dt);
                if (_leaving) Clear();
                return;
            }
            Vector3 eye = Eye(out float yaw);
            float near = float.MaxValue;
            bool any = false;
            foreach (Bit b in _bits)
            {
                if ((b.Wait -= dt) > 0f)
                {
                    if (b.T != null) b.T.localScale = Vector3.zero;
                    any |= !_leaving;
                    continue;
                }
                b.Grow = Mathf.MoveTowards(b.Grow, _leaving ? 0f : 1f, dt * (_leaving ? 0.45f : 0.7f));
                any |= b.Grow > 0f;
                b.Mid += (b.Vel + walk * (Kind == (int)WalkWonder.Whale ? 0.9f : 0.55f)) * dt;
                if (b.Act >= 0f && (b.Act += dt) > ActFor) b.Act = -1f;
                Move(b, Time.time + b.Phase, dt);
                Draw(b, Time.time + b.Phase);
                // ra khỏi khung hình đủ lâu, hoặc trôi lên quá cao: vòng lại từ phía trước
                Vector3 d = b.Pos - eye;
                float flat = new Vector2(d.x, d.z).magnitude, off = Mathf.Abs(Mathf.DeltaAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg));
                bool outside = off > 24f || flat < 1.6f || Mathf.Atan2(d.y, flat) * Mathf.Rad2Deg > 27f;
                b.Lost = outside ? b.Lost + dt : 0f;
                if (b.Lost > (Kind == (int)WalkWonder.Whale ? 9f : 3.5f) && !_leaving) Put(b, false);
                if (!outside && d.sqrMagnitude < near)
                {
                    near = d.sqrMagnitude;
                    if (_age < 4.5f) Glance = _stage.TransformPoint(b.Pos);
                }
            }
            if (_leaving && !any) Clear();
        }

        private void Move(Bit b, float t, float dt)
        {
            float act = b.Act >= 0f ? b.Act / ActFor : 0f, bump = Mathf.Sin(act * Mathf.PI), turn = Mathf.SmoothStep(0f, 360f, act);
            b.Pos = b.Mid;
            Quaternion rot;
            float size = b.Size * Mathf.SmoothStep(0f, 1f, b.Grow);
            switch ((WalkWonder)Kind)
            {
                case WalkWonder.Balloons:
                    b.Pos.y += 0.5f * Mathf.Sin(t * 0.35f) + 2.2f * bump;
                    rot = Quaternion.Euler(2f * Mathf.Sin(t * 0.5f) + 7f * bump * Mathf.Sin(act * 18f), b.Yaw + t * 3f, 2f * Mathf.Cos(t * 0.43f));
                    break;
                case WalkWonder.Kites:
                {
                    b.Pos += new Vector3(Mathf.Sin(t * 0.6f) * 1.1f, Mathf.Sin(t * 0.9f + 1f) * 0.55f, 0f);
                    if (b.Act >= 0f) b.Pos += Loop(turn, 1.3f);
                    rot = Face(b.Pos) * Quaternion.Euler(-18f, 0f, 16f * Mathf.Sin(t * 0.7f) + turn);
                    break;
                }
                case WalkWonder.Lanterns:
                    if (b.Act >= 0f) b.Mid.y += dt * 1.6f;
                    b.Pos += new Vector3(Mathf.Sin(t * 0.5f), 0f, Mathf.Cos(t * 0.4f)) * 0.25f;
                    rot = Quaternion.Euler(4f * Mathf.Sin(t * 0.8f), b.Yaw + t * 8f, 4f * Mathf.Cos(t * 0.7f));
                    break;
                case WalkWonder.Seeds:
                    b.Pos += new Vector3(Mathf.Sin(t * 0.7f) * 0.35f, Mathf.Sin(t * 1.1f) * 0.18f, 0f);
                    if (b.Act >= 0f) b.Mid.y += dt * 1.2f;
                    rot = Quaternion.Euler(12f * Mathf.Sin(t * 0.9f), b.Yaw + t * 20f + turn, 12f * Mathf.Cos(t * 0.8f));
                    break;
                case WalkWonder.Planes:
                {
                    float a = b.Yaw * Mathf.Deg2Rad + t * 0.55f * (b.Variant % 2 == 0 ? 1f : -1f), r = 2f + b.Variant % 3 * 0.7f;
                    b.Pos += new Vector3(Mathf.Cos(a) * r, 0.5f * Mathf.Sin(t * 0.9f), Mathf.Sin(a) * r);
                    float head = (b.Variant % 2 == 0 ? -a : -a + Mathf.PI) * Mathf.Rad2Deg;
                    rot = Quaternion.Euler(-12f * Mathf.Cos(t * 0.9f) - turn, head, b.Variant % 2 == 0 ? 24f : -24f);
                    if (b.Act >= 0f) b.Pos.y += 1.1f * (1f - Mathf.Cos(turn * Mathf.Deg2Rad));
                    break;
                }
                case WalkWonder.Umbrellas:
                    b.Pos += new Vector3(Mathf.Sin(t * 1.1f) * 0.5f, Mathf.Abs(Mathf.Sin(t * 1.6f)) * 0.45f + 0.9f * bump, 0f);
                    rot = Quaternion.Euler(14f * Mathf.Sin(t * 1.6f), t * 60f + turn * 2f, 16f * Mathf.Cos(t * 1.1f));
                    break;
                case WalkWonder.Jellies:
                {
                    float beat = Mathf.Sin(t * 1.9f);
                    b.Pos += new Vector3(Mathf.Sin(t * 0.3f) * 0.6f, 0.22f * Mathf.Sin(t * 1.9f - 0.9f) + 1.2f * bump, 0f);
                    rot = Quaternion.Euler(9f * Mathf.Sin(t * 0.5f), b.Yaw + t * 10f, 9f * Mathf.Cos(t * 0.6f));
                    if (b.T != null) b.T.localScale = new Vector3(1f + 0.1f * beat, 1f - 0.12f * beat, 1f + 0.1f * beat) * size;
                    break;
                }
                case WalkWonder.Whale:
                    b.Pos.y += 1.1f * Mathf.Sin(t * 0.4f) + 2f * bump;
                    rot = Quaternion.Euler(-5f * Mathf.Cos(t * 0.4f) - 12f * Mathf.Sin(act * 2f * Mathf.PI), b.Yaw, 5f * Mathf.Sin(t * 0.3f));
                    if (b.Tail != null) b.Tail.localRotation = Quaternion.Euler(20f * Mathf.Sin(t * 1.3f), 0f, 0f);
                    break;
                case WalkWonder.PetalDance:
                {
                    float floor = _map.Height(b.Mid.x, b.Mid.z) + 1.25f * b.Size;   // lốc chạy sát mặt đất
                    b.Mid.y = Mathf.Lerp(b.Mid.y, floor, 1f - Mathf.Exp(-dt * 2f));
                    b.Pos = b.Mid + new Vector3(Mathf.Sin(t * 0.5f), 0.15f * Mathf.Sin(t * 1.3f) + 0.9f * bump, Mathf.Cos(t * 0.37f));
                    rot = Quaternion.Euler(6f * Mathf.Sin(t * 0.8f), t * 170f + turn * 1.5f, 6f * Mathf.Cos(t * 0.7f));
                    size *= 1f + 0.5f * bump;
                    break;
                }
                case WalkWonder.Carps:
                {
                    Vector3 wind = _sky != null ? _sky.WindDirection : Vector3.right;
                    b.Pos.y += 0.35f * Mathf.Sin(t * 0.8f) + 0.7f * bump;
                    float head = Mathf.Atan2(-wind.x, -wind.z) * Mathf.Rad2Deg;   // miệng cá đón gió
                    rot = Quaternion.Euler(7f * Mathf.Sin(t * 1.1f), head + 11f * Mathf.Sin(t * 2.1f) + 22f * bump * Mathf.Sin(act * 26f), 8f * Mathf.Sin(t * 1.4f));
                    break;
                }
                case WalkWonder.GlowBlooms:
                    b.Pos += new Vector3(Mathf.Sin(t * 0.4f) * 0.3f, Mathf.Sin(t * 0.7f) * 0.2f, 0f);
                    rot = Quaternion.Euler(18f * Mathf.Sin(t * 0.5f), b.Yaw + t * 14f + turn, 18f * Mathf.Cos(t * 0.6f));
                    size *= 0.85f + 0.06f * Mathf.Sin(t * 1.6f) + 0.55f * bump;
                    break;
                case WalkWonder.RainNotes:
                    b.Pos.y += 0.16f * Mathf.Sin(t * 1.1f) - 0.3f * bump * Mathf.Cos(act * 16f);
                    rot = Quaternion.Euler(0f, _cam != null ? _cam.transform.eulerAngles.y + 180f : 0f, 5f * Mathf.Sin(t * 1.3f));
                    size *= 1f + 0.16f * bump * Mathf.Sin(act * 30f);
                    break;
                case WalkWonder.Crystals:
                    b.Pos += new Vector3(Mathf.Sin(t * 0.5f) * 0.35f, 0.15f * Mathf.Sin(t * 0.8f), 0f);
                    rot = Face(b.Pos) * Quaternion.Euler(20f * Mathf.Sin(t * 0.6f), 35f * Mathf.Sin(t * 0.45f) + turn, t * 16f);
                    break;
                default:   // bong bóng
                    b.Pos += new Vector3(Mathf.Sin(t * 0.8f) * 0.25f, Mathf.Sin(t * 0.6f) * 0.2f, 0f);
                    rot = Quaternion.identity;
                    break;
            }
            if (b.T == null) return;
            b.T.localPosition = b.Pos;
            b.T.localRotation = rot;
            if (Kind != (int)WalkWonder.Jellies) b.T.localScale = Vector3.one * size;
        }

        private Quaternion Face(Vector3 at)
        {
            Vector3 d = at - Eye(out _);
            d.y = 0f;
            return Quaternion.LookRotation(d.sqrMagnitude > 1e-4f ? d : Vector3.forward);
        }

        private Vector3 Loop(float turn, float r)
        {
            float a = turn * Mathf.Deg2Rad;
            Vector3 side = _cam != null ? _cam.transform.right : Vector3.right;
            return side * (Mathf.Sin(a) * r) + Vector3.up * ((1f - Mathf.Cos(a)) * r);
        }

        /// <summary>Phần sáng của từng loại.</summary>
        private void Draw(Bit b, float t)
        {
            if (_fx == null || b.Grow <= 0.02f) return;
            Vector3 at = _stage.TransformPoint(b.Pos);
            float g = b.Grow, hot = b.Act >= 0f ? 1f + 1.4f * Mathf.Sin(b.Act / ActFor * Mathf.PI) : 1f, night = _sky != null ? _sky.Night : 0f;
            switch ((WalkWonder)Kind)
            {
                case WalkWonder.Bubbles:
                {
                    float s = b.Size * 2f * Mathf.SmoothStep(0f, 1f, g) * (1f + 0.04f * Mathf.Sin(t * 5f));
                    float h = t * 0.15f % 1f;
                    Color film = Color.HSVToRGB(h, 0.35f, 1f);
                    _fx.Draw(new Glow { Pos = at, Color = new Color(film.r, film.g, film.b, 0.75f), Size = s, Shape = GlowShape.Halo, Opacity = 0.25f });
                    _fx.Draw(new Glow { Pos = at, Color = new Color(0.85f, 0.95f, 1f, 0.1f), Size = s * 0.95f, Shape = GlowShape.Dot });
                    Vector3 up = _cam != null ? _cam.transform.up * 0.26f - _cam.transform.right * 0.24f : Vector3.up * 0.3f;
                    _fx.Draw(new Glow { Pos = at + up * s, Color = new Color(1f, 1f, 1f, 0.9f), Size = s * 0.16f, Shape = GlowShape.Dot, Opacity = 0.3f });
                    break;
                }
                case WalkWonder.Lanterns:
                    _fx.Draw(new Glow { Pos = at + Vector3.up * (0.3f * b.Size), Color = GlowFx.Hdr(new Color(1f, 0.62f, 0.24f, 0.34f * g * (0.9f + 0.1f * Mathf.Sin(t * 7f))), hot), Size = 2.3f * b.Size, Shape = GlowShape.Dot });
                    break;
                case WalkWonder.Jellies:
                {
                    Color c = b.Variant % 3 == 0 ? new Color(0.45f, 0.9f, 1f) : b.Variant % 3 == 1 ? new Color(0.75f, 0.55f, 1f) : new Color(1f, 0.6f, 0.85f);
                    c.a = (0.16f + 0.12f * night) * g;
                    _fx.Draw(new Glow { Pos = at, Color = GlowFx.Hdr(c, hot), Size = 2.6f * b.Size, Shape = GlowShape.Dot });
                    break;
                }
                case WalkWonder.GlowBlooms:
                {
                    Color c = b.Variant % 3 == 0 ? new Color(0.55f, 0.75f, 1f) : b.Variant % 3 == 1 ? new Color(0.8f, 0.6f, 1f) : new Color(1f, 0.65f, 0.8f);
                    c.a = (0.14f + 0.14f * night) * g;
                    _fx.Draw(new Glow { Pos = at, Color = GlowFx.Hdr(c, hot), Size = 1.7f * b.Size, Shape = GlowShape.Dot });
                    break;
                }
                case WalkWonder.Crystals:
                    if (Random.value < 0.03f) _fx.Twinkle(at + Random.insideUnitSphere * (0.45f * b.Size), new Color(0.85f, 0.95f, 1f, 1f), 0.4f, 0.7f);
                    break;
                case WalkWonder.Whale:
                    if (b.Variant == 0 && Random.value < 0.25f)   // bụi sao rơi theo thân
                        _fx.Twinkle(at + Random.insideUnitSphere * 6f, new Color(0.85f, 0.95f, 1f, 1f), 1.1f, 1.4f);
                    break;
            }
        }

        // ------------------------------------------------------------------ sao băng

        private void Streaks(float dt)
        {
            _streakAge += dt;
            if ((_streakIn -= dt) > 0f || _leaving) return;
            _streakIn = Random.Range(1.4f, 4.2f);
            _streakAge = 0f;
            Vector3 eye = Eye(out float yaw);
            float a = (yaw + Random.Range(-12f, 12f)) * Mathf.Deg2Rad, high = Random.Range(11f, 20f);
            Vector3 from = eye + new Vector3(Mathf.Sin(a), Mathf.Tan(high * Mathf.Deg2Rad), Mathf.Cos(a)) * 130f;
            float side = Random.value < 0.5f ? -1f : 1f;
            Vector3 way = new Vector3(Mathf.Cos(a) * side, -0.55f, -Mathf.Sin(a) * side).normalized;
            _streakAt = _stage.TransformPoint(from + way * 16f);
            Vector3 w = _stage.TransformPoint(from);
            for (int i = 0; i < 9; i++)   // 1 vệt dài, đầu sáng đuôi mờ
                _fx.Emit(new Glow
                {
                    Pos = w - way * (i * 1.3f), Vel = way * 42f, Color = GlowFx.Hdr(new Color(0.85f, 0.93f, 1f, 0.9f - i * 0.09f), 2.2f), EndColor = new Color(0.6f, 0.75f, 1f, 0f),
                    Size = 0.9f - i * 0.07f, EndSize = 0.2f, Life = 0.95f, Stretch = 6f, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity,
                });
            if (_age < 8f) Glance = _streakAt;
            Sfx.Play(SoundId.Star, 0.09f, Random.Range(1.3f, 1.7f));
        }

        // ------------------------------------------------------------------ chạm

        /// <summary>Chạm trúng 1 món thì nó đáp lại. `at` = chỗ đó (thế giới). false = không trúng gì.</summary>
        public bool Tap(Vector2 screen, float dpi, out Vector3 at)
        {
            at = default;
            if (Kind < 0 || _cam == null || _leaving) return false;
            if (Kind == (int)WalkWonder.Meteors)
            {
                if (_streakAge > 3f) return false;
                Vector3 p = _cam.WorldToScreenPoint(_streakAt);
                if (p.z <= 0f || (new Vector2(p.x, p.y) - screen).magnitude > 130f * dpi) return false;
                at = _streakAt;
                _streakAge = 99f;
                for (int i = 0; i < 9; i++) _fx.Twinkle(at + GlowFx.RandomDirection() * 9f, GlowFx.Hdr(new Color(1f, 0.95f, 0.75f, 1f), 1.8f), Random.Range(2f, 4f), Random.Range(0.6f, 1.3f));
                Sfx.Play(SoundId.Star, 0.45f);
                return true;
            }
            Bit best = null;
            float bestD = float.MaxValue;
            foreach (Bit b in _bits)
            {
                if (b.Wait > 0f || b.Grow < 0.4f) continue;
                Vector3 w = _stage.TransformPoint(b.Pos + Vector3.up * (Kind == (int)WalkWonder.Balloons ? 5.5f * b.Size : 0f)), p = _cam.WorldToScreenPoint(w);
                if (p.z <= 0f) continue;
                float wide = Radius * b.Size, r = Mathf.Max(44f * dpi, (_cam.WorldToScreenPoint(w + _cam.transform.right * wide) - p).magnitude);
                float d = (new Vector2(p.x, p.y) - screen).magnitude;
                if (d > r || d / r >= bestD) continue;
                bestD = d / r;
                best = b;
                at = w;
            }
            if (best == null) return false;
            Answer(best, at, Mathf.Clamp(screen.x / Mathf.Max(1f, Screen.width) * 2f - 1f, -1f, 1f) * 0.6f);
            return true;
        }

        private float Radius => Kind == (int)WalkWonder.Balloons ? 3.2f : Kind == (int)WalkWonder.Whale ? 6f : Kind == (int)WalkWonder.Bubbles ? 1f : 0.6f;

        private void Answer(Bit b, Vector3 at, float pan)
        {
            if (b.Act < 0f) b.Act = 0f;
            float pitch = 0.8f + 0.12f * (b.Variant % 5);
            switch ((WalkWonder)Kind)
            {
                case WalkWonder.PetalDance:
                    Scatter?.Invoke(_stage.InverseTransformPoint(at), 34);
                    Sfx.Play(SoundId.Breeze, 0.4f, 1.1f, pan);
                    Sfx.Play(SoundId.GlowNote, 0.2f, pitch, pan);
                    return;
                case WalkWonder.Carps:
                    _fx.Burst(at, new Color(0.7f, 0.9f, 1f, 0.8f), 8, 1.5f, 0.12f, 0.8f, null, 0.5f, 1f, false, GlowShape.Halo, 0.3f);
                    Sfx.Play(SoundId.WaterDrop, 0.35f, pitch, pan);
                    Sfx.Play(SoundId.Breeze, 0.25f, 1.2f, pan);
                    return;
                case WalkWonder.GlowBlooms:
                case WalkWonder.Crystals:
                    for (int i = 0; i < 7; i++) _fx.Twinkle(at + Random.insideUnitSphere * 0.7f, GlowFx.Hdr(new Color(0.85f, 0.92f, 1f, 1f), 1.5f), Random.Range(0.25f, 0.6f), Random.Range(0.6f, 1.2f));
                    Sfx.Play(SoundId.GlowNote, 0.38f, pitch * (Kind == (int)WalkWonder.Crystals ? 1.35f : 1f), pan);
                    return;
                case WalkWonder.RainNotes:
                    _fx.Ring(at, new Color(0.75f, 0.9f, 1f, 0.8f), 0.1f, 1.1f, 0.6f);
                    Sfx.Play(SoundId.WaterDrop, 0.3f, pitch, pan);
                    Sfx.Play(SoundId.GlowNote, 0.35f, pitch, pan);
                    return;
                case WalkWonder.Balloons:
                    _fx.Flash(at - Vector3.up * 4f * b.Size, GlowFx.Hdr(new Color(1f, 0.65f, 0.25f, 0.9f), 2f), 3.4f, 0.6f);
                    _fx.Burst(at, new Color(1f, 0.45f, 0.55f, 0.95f), 7, 3.2f, 1f, 1.7f, null, -0.5f, 1.2f, false, GlowShape.Heart, 0.6f);
                    Sfx.Play(SoundId.Breeze, 0.4f, 0.8f, pan);
                    Sfx.Play(SoundId.ChimeTube, 0.25f, pitch, pan);
                    break;
                case WalkWonder.Bubbles:
                    _fx.Ring(at, new Color(0.85f, 0.95f, 1f, 0.8f), b.Size, b.Size * 3f, 0.3f);
                    _fx.Burst(at, new Color(0.9f, 0.97f, 1f, 0.9f), 10, 1.3f, 0.045f, 0.5f, null, 2f, 1.5f, false, GlowShape.Dot, 0.3f);
                    Sfx.Play(SoundId.Bubble, 0.45f, pitch * 1.25f, pan);
                    Put(b, false);
                    b.Wait = Random.Range(1f, 3f);
                    break;
                case WalkWonder.Lanterns:
                    _fx.Burst(at, GlowFx.Hdr(new Color(1f, 0.8f, 0.4f, 1f), 1.6f), 12, 1.2f, 0.12f, 1.4f, null, -0.3f, 1.4f, false, GlowShape.Star);
                    Sfx.Play(SoundId.GlowNote, 0.35f, pitch, pan);
                    break;
                case WalkWonder.Seeds:
                    _fx.Burst(at, new Color(1f, 1f, 0.97f, 0.9f), 18, 0.9f, 0.06f, 2.6f, new Color(1f, 1f, 1f, 0f), 0.06f, 0.8f, false, GlowShape.Dot, 0.4f);
                    Sfx.Play(SoundId.Breeze, 0.35f, 1.15f, pan);
                    break;
                case WalkWonder.Kites:
                case WalkWonder.Planes:
                    Sfx.Play(SoundId.Swish, 0.3f, pitch, pan);
                    _fx.Twinkle(at, new Color(1f, 0.96f, 0.8f, 1f), 0.5f, 0.6f);
                    break;
                case WalkWonder.Umbrellas:
                    _fx.Burst(at, new Color(0.8f, 0.92f, 1f, 0.85f), 16, 2f, 0.05f, 0.8f, null, 3f, 1f, false, GlowShape.Dot, 0.3f);
                    Sfx.Play(SoundId.ChimeTube, 0.3f, pitch, pan);
                    break;
                case WalkWonder.Jellies:
                    _fx.Ring(at, GlowFx.Hdr(new Color(0.65f, 0.92f, 1f, 0.8f), 1.3f), 0.4f, 3f, 0.9f);
                    Sfx.Play(SoundId.GlowNote, 0.35f, pitch * 0.8f, pan);
                    break;
                case WalkWonder.Whale:
                {
                    System.Numerics.Vector3 s = WalkWonderGen.WhaleSpout;
                    Vector3 hole = b.T != null ? b.T.TransformPoint(new Vector3(s.X, s.Y, s.Z)) : at;
                    for (int i = 0; i < 46; i++)
                    {
                        Vector2 r = Random.insideUnitCircle;
                        Color c = Color.HSVToRGB(Random.value, 0.25f, 1f);
                        _fx.Emit(new Glow
                        {
                            Pos = hole, Vel = new Vector3(r.x * 2.6f, Random.Range(6f, 10f), r.y * 2.6f), Gravity = 5.5f, Color = new Color(c.r, c.g, c.b, 0.9f), EndColor = new Color(c.r, c.g, c.b, 0f),
                            Size = 0.55f, EndSize = 0.3f, Life = Random.Range(1.5f, 2.6f), Opacity = 0.4f, Shape = GlowShape.Dot,
                        });
                    }
                    Sfx.Play(SoundId.Bowl, 0.5f, 0.55f, pan);
                    Sfx.Play(SoundId.Sparkle, 0.25f, 0.8f, pan);
                    break;
                }
            }
        }
    }
}
