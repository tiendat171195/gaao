using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;
using Random = UnityEngine.Random;

namespace PawAI.Walk.View
{
    /// <summary>Ngón tay vừa chạm trúng gì trên đường.</summary>
    public enum Touched { None = 0, Water = 1, Tree = 2, Flower = 3, Grass = 4, Star = 5, Puddle = 6, Snow = 7 }

    /// <summary>
    /// Chạm cảnh dọc đường đi dạo (23/12, Dat: "mang tính khám phá chữa lành"): chạm gì thứ đó đáp lại nhẹ nhàng. Nước gợn vòng, cây rung rụng lá đúng loại
    /// (đôi khi có chim vụt ra), hoa bay cánh và có con bướm giật mình, cỏ dậy 1 đợt gió, đêm thì chạm sao nối thành chòm sao riêng. Không điểm, không thưởng.
    /// </summary>
    public sealed class WalkTouch
    {
        private const float Far = 30f, Cell = 4f, Rest = 0.16f;
        private static readonly float[] Scale = { 0.75f, 0.84f, 0.94f, 1.12f, 1.26f, 1.5f };   // ngũ cung: chạm kiểu gì cũng êm tai

        private struct Bloom
        {
            public Vector3 At;
            public Color A, B;
            public bool Fluff;
        }

        private readonly Transform _stage;
        private readonly WalkMap _map;
        private readonly Camera _cam;
        private readonly GlowFx _fx;
        private readonly WalkLeaves _leaves;
        private readonly WalkRipples _ripples;
        private readonly WalkSkyView _sky;
        private readonly WalkLife _life;
        private readonly Dictionary<long, List<Bloom>> _blooms = new Dictionary<long, List<Bloom>>();
        private float _next, _birdAt = 6f;

        public WalkTouch(Transform stage, WalkScene scene, Camera cam, GlowFx fx, WalkLeaves leaves, WalkRipples ripples, WalkSkyView sky, WalkLife life)
        {
            _stage = stage;
            _map = scene.Map;
            _cam = cam;
            _fx = fx;
            _leaves = leaves;
            _ripples = ripples;
            _sky = sky;
            _life = life;
            foreach (SceneryItem it in scene.Items)
            {
                if (!Petals(it, out Bloom b)) continue;
                b.At = new Vector3(it.Pos.X, it.Pos.Y, it.Pos.Z);
                long key = Key(b.At.x, b.At.z);
                if (!_blooms.TryGetValue(key, out List<Bloom> list)) _blooms[key] = list = new List<Bloom>();
                list.Add(b);
            }
        }

        private static long Key(float x, float z) => ((long)Mathf.FloorToInt(x / Cell) << 32) ^ (uint)Mathf.FloorToInt(z / Cell);

        private static bool Petals(SceneryItem it, out Bloom b)
        {
            b = default;
            bool Two(float r0, float g0, float b0, float r1, float g1, float b1, out Bloom o)
            {
                o = new Bloom { A = new Color(r0, g0, b0), B = new Color(r1, g1, b1) };
                return true;
            }
            if (it.Kind == PropKind.Bush) return Two(0.55f, 0.62f, 0.93f, 0.88f, 0.62f, 0.86f, out b);   // cẩm tú cầu
            if (it.Kind == PropKind.Flower)
                switch (it.Flower)
                {
                    case FlowerKind.Poppy: return Two(0.93f, 0.26f, 0.16f, 1f, 0.5f, 0.3f, out b);
                    case FlowerKind.Bluebell: return Two(0.45f, 0.5f, 0.92f, 0.66f, 0.7f, 1f, out b);
                    case FlowerKind.Lavender: return Two(0.62f, 0.5f, 0.86f, 0.8f, 0.7f, 0.96f, out b);
                    case FlowerKind.Buttercup: return Two(1f, 0.84f, 0.2f, 1f, 0.94f, 0.5f, out b);
                    default: return Two(1f, 1f, 0.97f, 1f, 0.95f, 0.8f, out b);
                }
            if (it.Kind != PropKind.Clump) return false;
            switch (it.Clump)
            {
                case ClumpKind.Lavender: return Two(0.62f, 0.5f, 0.86f, 0.8f, 0.7f, 0.96f, out b);
                case ClumpKind.Cosmos: return Two(0.95f, 0.55f, 0.76f, 1f, 0.87f, 0.94f, out b);
                case ClumpKind.Lupine: return Two(0.5f, 0.42f, 0.86f, 0.9f, 0.62f, 0.82f, out b);
                case ClumpKind.DaQuy: return Two(1f, 0.78f, 0.14f, 1f, 0.9f, 0.4f, out b);
                case ClumpKind.Mix: return Two(1f, 0.9f, 0.5f, 0.95f, 0.52f, 0.62f, out b);
                case ClumpKind.Poppy: return Two(0.93f, 0.26f, 0.16f, 1f, 0.5f, 0.3f, out b);
                case ClumpKind.Iris: return Two(0.46f, 0.36f, 0.82f, 0.7f, 0.62f, 0.96f, out b);
                case ClumpKind.Meadow: return Two(1f, 1f, 0.95f, 1f, 0.9f, 0.45f, out b);
                case ClumpKind.Muhly: return Two(0.93f, 0.56f, 0.73f, 1f, 0.82f, 0.9f, out b);
                case ClumpKind.Dandelion:
                    b = new Bloom { A = Color.white, B = Color.white, Fluff = true };
                    return true;
                default: return false;
            }
        }

        /// <summary>Chạm 1 cái ở `screen`. Trả thứ vừa đáp lại + chỗ đó (thế giới, để bé ngoái nhìn).</summary>
        public Touched Poke(Vector2 screen, out Vector3 world)
        {
            world = default;
            if (_cam == null || Time.time < _next) return Touched.None;
            _next = Time.time + Rest;
            Ray ray = _cam.ScreenPointToRay(screen);
            Vector3 from = _stage.InverseTransformPoint(ray.origin), dir = ray.direction;
            float pan = Mathf.Clamp(screen.x / Mathf.Max(1f, Screen.width) * 2f - 1f, -1f, 1f) * 0.7f;
            float down = Ground(from, dir, out Vector3 hit, out bool water);
            if (_leaves != null && _leaves.Hit(from, dir, Mathf.Min(Far, down - 0.4f), out Vector3 crown, out TreeKind kind))
            {
                world = _stage.TransformPoint(crown);
                Shake(crown, kind, dir, pan);
                return Touched.Tree;
            }
            if (down > Far)   // không chạm đất gần: bầu trời
            {
                if (dir.y < 0.02f || !_sky.TouchStar(dir, out world, out float high)) return Touched.None;
                Sfx.Play(SoundId.GlowNote, 0.3f, Scale[Mathf.Clamp((int)(high * Scale.Length), 0, Scale.Length - 1)], pan);
                return Touched.Star;
            }
            world = _stage.TransformPoint(hit);
            if (water)
            {
                Drop(world, pan);
                return Touched.Water;
            }
            if (_sky.Snow > 0.35f)   // đất phủ tuyết: bột tuyết tung lên
            {
                SnowFx.Puff(_fx, world + Vector3.up * 0.05f, 16);
                if (Nearest(hit, 0.75f, out Bloom under)) _leaves?.Burst(under.At + Vector3.up * 0.4f, 0.28f, 5, under.A, under.B, 0.7f, 0.042f);   // rũ tuyết khỏi hoa
                Sfx.Play(SoundId.BushRustle, 0.22f, Random.Range(1.25f, 1.5f), pan);
                return Touched.Snow;
            }
            if (Nearest(hit, 0.75f, out Bloom b))
            {
                Bloomed(b, pan);
                return Touched.Flower;
            }
            if (_sky.Rain > 0.25f)
            {
                Drop(world + Vector3.up * 0.03f, pan);
                return Touched.Puddle;
            }
            if (_sky.Night > 0.6f) Fireflies(world, pan);
            else Sweep(world, pan);
            return Touched.Grass;
        }

        /// <summary>Quãng tới mặt đất / mặt nước dọc tia nhìn (m); quá `Far` = không chạm.</summary>
        private float Ground(Vector3 from, Vector3 dir, out Vector3 hit, out bool water)
        {
            hit = default;
            water = false;
            float prev = 0f;
            for (float t = 0.4f; t < Far; t += 0.25f)
            {
                Vector3 p = from + dir * t;
                if (Under(p, out water))
                {
                    float lo = prev, hi = t;
                    for (int i = 0; i < 7; i++)
                    {
                        float mid = (lo + hi) * 0.5f;
                        if (Under(from + dir * mid, out _)) hi = mid;
                        else lo = mid;
                    }
                    hit = from + dir * hi;
                    return hi;
                }
                prev = t;
            }
            return Far + 1f;
        }

        private bool Under(Vector3 p, out bool water)
        {
            water = _map.Water(p.x, p.z, out float surface) && surface > _map.Height(p.x, p.z);
            return p.y < (water ? surface : _map.Height(p.x, p.z));
        }

        private bool Nearest(Vector3 at, float reach, out Bloom best)
        {
            best = default;
            float d = reach;
            for (int x = -1; x <= 1; x++)
                for (int z = -1; z <= 1; z++)
                {
                    if (!_blooms.TryGetValue(Key(at.x + x * Cell, at.z + z * Cell), out List<Bloom> list)) continue;
                    foreach (Bloom b in list)
                    {
                        float r = new Vector2(b.At.x - at.x, b.At.z - at.z).magnitude;
                        if (r >= d) continue;
                        d = r;
                        best = b;
                    }
                }
            return d < reach;
        }

        // ------------------------------------------------------------------ đáp lại

        private void Drop(Vector3 at, float pan)
        {
            _ripples?.Splash(at, Random.Range(0.45f, 0.65f));
            for (int i = 0; i < 6; i++)
            {
                Vector2 r = Random.insideUnitCircle;
                _fx.Emit(new Glow
                {
                    Pos = at + Vector3.up * 0.02f, Vel = new Vector3(r.x * 0.5f, Random.Range(0.8f, 1.5f), r.y * 0.5f), Gravity = 5f, Color = new Color(0.8f, 0.93f, 1f, 0.75f),
                    EndColor = new Color(0.8f, 0.93f, 1f, 0f), Size = 0.035f, EndSize = 0.02f, Life = 0.5f, Opacity = 0.3f, Shape = GlowShape.Dot,
                });
            }
            Sfx.Play(SoundId.WaterDrop, 0.4f, Random.Range(0.8f, 1.3f), pan);
        }

        private void Shake(Vector3 at, TreeKind kind, Vector3 dir, float pan)
        {
            bool needles = kind == TreeKind.Pine || kind == TreeKind.TallPine;
            Color a = needles ? new Color(0.45f, 0.4f, 0.2f) : WalkLeaves.ColorOf(kind), b = needles ? new Color(0.33f, 0.48f, 0.24f) : WalkLeaves.ColorOf(kind);
            if (_sky.Snow > 0.35f) SnowFx.Puff(_fx, _stage.TransformPoint(at), 22, 0.6f);   // tuyết trên cành đổ ào xuống
            _leaves.Burst(at, 0.55f, needles ? 10 : 15, a, b, 0.45f, kind == TreeKind.Cherry ? 0.05f : kind == TreeKind.Maple ? 0.09f : needles ? 0.04f : 0.07f);
            Sfx.Play(SoundId.BushRustle, 0.3f, Random.Range(0.85f, 1.1f), pan);
            if (_life == null || Time.time < _birdAt || Random.value > 0.3f) return;
            _birdAt = Time.time + 18f;   // có con chim đang đậu trong đó
            var side = new Vector2(dir.z, -dir.x) * (Random.value < 0.5f ? 1f : -1f);
            _life.Release(at, side + new Vector2(dir.x, dir.z) * 0.5f, Random.Range(1, 4));
        }

        private void Bloomed(Bloom b, float pan)
        {
            Vector3 top = b.At + Vector3.up * 0.4f;
            if (b.Fluff) Fluff(_stage.TransformPoint(b.At + Vector3.up * 0.25f), 16);
            else _leaves?.Burst(top, 0.28f, 10, b.A, b.B, 0.7f, 0.042f);
            _life?.Stir(top);
            Sfx.Play(SoundId.GlowNote, 0.16f, Scale[Random.Range(0, Scale.Length)], pan);
            Sfx.Play(SoundId.BushRustle, 0.12f, Random.Range(1.1f, 1.3f), pan);
        }

        /// <summary>Đêm: chạm cỏ thì đom đóm đang ngủ giật mình bay lên.</summary>
        private void Fireflies(Vector3 at, float pan)
        {
            _sky.AddGust(0.35f);
            for (int i = 0; i < 9; i++)
            {
                Vector3 d = Random.insideUnitSphere;
                _fx.Emit(new Glow
                {
                    Pos = at + new Vector3(d.x * 0.4f, 0.1f, d.z * 0.4f), Vel = new Vector3(d.x * 0.5f, Random.Range(0.35f, 0.9f), d.z * 0.5f), Drag = 0.35f, Color = GlowFx.Hdr(new Color(0.85f, 1f, 0.4f, 0.95f), 2f),
                    EndColor = new Color(0.7f, 1f, 0.3f, 0f), Size = Random.Range(0.06f, 0.1f), EndSize = 0.04f, Life = Random.Range(2.2f, 4f), FadeIn = 0.15f, Shape = GlowShape.Dot,
                });
            }
            Sfx.Play(SoundId.GlowNote, 0.18f, Scale[Random.Range(0, Scale.Length)], pan);
            Sfx.Play(SoundId.BushRustle, 0.14f, Random.Range(1f, 1.2f), pan);
        }

        private void Sweep(Vector3 at, float pan)
        {
            _sky.AddGust(0.6f);
            Fluff(at + Vector3.up * 0.2f, 7);
            Sfx.Play(SoundId.Breeze, 0.32f, Random.Range(0.92f, 1.1f), pan);
        }

        /// <summary>Bông cỏ, bông bồ công anh bay lên theo gió.</summary>
        private void Fluff(Vector3 at, int n)
        {
            Vector3 w = _sky.WindDirection;
            for (int i = 0; i < n; i++)
            {
                Vector3 d = Random.insideUnitSphere;
                _fx.Emit(new Glow
                {
                    Pos = at + d * 0.22f, Vel = w * Random.Range(0.35f, 0.9f) + new Vector3(d.x * 0.25f, Random.Range(0.25f, 0.6f), d.z * 0.25f), Drag = 0.25f, Gravity = 0.05f,
                    Color = new Color(1f, 1f, 0.96f, 0.85f), EndColor = new Color(1f, 1f, 0.96f, 0f), Size = Random.Range(0.03f, 0.05f), EndSize = 0.03f, Life = Random.Range(2.4f, 4f),
                    FadeIn = 0.1f, Opacity = 0.35f, Shape = GlowShape.Dot,
                });
            }
        }
    }
}
