using System;
using System.Collections.Generic;
using PawAI.Garden.Scenery;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Đàn cá koi trong hồ sen (23/12): đường bơi = <see cref="KoiPond"/> (C# thuần, có test); đây chỉ dựng hình. Mỗi con là 1 dải lưới uốn theo
    /// sống lưng (đầu dẫn, thân lượn sóng dần về đuôi), dán ảnh Koi.png nhìn từ trên xuống, kèm bóng mờ dưới đáy. Cả đàn 1 lô vẽ.
    /// </summary>
    public sealed class GardenKoi : MonoBehaviour
    {
        private const int Segments = 9;

        private readonly Vector3[] _spine = new Vector3[Segments + 1], _side = new Vector3[Segments + 1];
        private readonly List<Koi> _order = new List<Koi>();
        private KoiPond _pond;
        private GardenScenery _scenery;   // null = không phải hồ trong vườn
        private IPondWater _water;
        private Action<Vector3, float> _splash;
        private Func<Vector3?> _pet;
        private QuadBatch _mesh;

        public KoiPond Pond => _pond;

        public static GardenKoi Create(Transform parent, GardenScenery scenery, Func<Vector3?> pet, int count)
        {
            if (scenery == null || scenery.Terrain == null) return null;
            GardenKoi k = Create(parent, scenery.Terrain, scenery.Plan != null ? scenery.Plan.Items : null, pet, scenery.Splash, count);
            if (k == null) return null;
            k.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            k._scenery = scenery;
            scenery.Splashed += k.OnSplash;
            return k;
        }

        /// <summary>Đàn cá trong 1 mặt nước bất kỳ; mọi toạ độ (nước, vật cản, bé, gợn) tính trong khung `parent`.</summary>
        public static GardenKoi Create(Transform parent, IPondWater water, IReadOnlyList<SceneryItem> items, Func<Vector3?> pet, Action<Vector3, float> splash, int count)
        {
            if (count <= 0) return null;
            Shader shader = Shader.Find("PawAI/Koi");
            Texture2D tex = Resources.Load<Texture2D>("Garden/Textures/Koi");
            if (shader == null || !shader.isSupported || tex == null) return null;
            var mat = new Material(shader) { name = "Garden_Koi" };
            mat.SetTexture("_MainTex", tex);
            var go = new GameObject("Koi");
            go.transform.SetParent(parent, false);
            var k = go.AddComponent<GardenKoi>();
            k._water = water;
            k._splash = splash;
            k._pet = pet;
            k._pond = new KoiPond(water, items, count);
            k._order.AddRange(k._pond.Fish);
            k._mesh = QuadBatch.Create(go.transform, "KoiMesh", mat, count * Segments * 4).Local();
            return k;
        }

        private void OnDestroy()
        {
            if (_scenery != null) _scenery.Splashed -= OnSplash;
        }

        /// <summary>Bé khều / té nước mạnh: cá gần đó giật mình (chuồn chuồn chấm đuôi, cá đớp thì không).</summary>
        private void OnSplash(Vector3 at, float strength)
        {
            if (strength > 0.45f) _pond.Startle(new NVec2(at.x, at.z), 0.8f + strength);
        }

        /// <param name="dry">Bé đang ở trên cầu gỗ giữa mặt nước chứ không bơi.</param>
        public void Step(float dt, float night, float rain, bool paused, bool dry = false)
        {
            if (_mesh == null) return;
            _mesh.Visible = !paused;
            if (paused) return;
            Vector3? pet = _pet != null ? _pet() : null;
            _pond.Step(dt, pet.HasValue ? new NVec2(pet.Value.x, pet.Value.z) : (NVec2?)null, night, rain, dry);
            foreach (NVec2 g in _pond.Gulps) _splash?.Invoke(new Vector3(g.X, _water.Level, g.Y), 0.3f);
            _order.Sort((a, b) => b.Depth.CompareTo(a.Depth));   // con lặn sâu vẽ trước
            _mesh.Begin();
            foreach (Koi k in _order) Draw(k, true);
            foreach (Koi k in _order) Draw(k, false);
            _mesh.End();
        }

        private void Draw(Koi k, bool shadow)
        {
            float level = _water.Level, len = k.Length, ds = len / Segments;
            float y = shadow ? level - Mathf.Max(k.Depth + 0.05f, _water.DepthAt(k.Pos) - 0.03f) : level - k.Depth;
            float amp = 0.3f + 0.7f * Mathf.Clamp01(k.Speed / 0.5f);
            var p = new Vector3(k.Pos.X, y, k.Pos.Y) + Dir(k.Heading) * (len * 0.5f);
            if (shadow) p += new Vector3(0.05f, 0f, 0.03f);
            for (int i = 0; i <= Segments; i++)
            {
                float s = i / (float)Segments;
                float a = k.Heading + k.Bend * (0.3f - s) + (0.05f + 0.42f * s * s) * amp * Mathf.Sin(k.Phase - s * 5.2f);
                Vector3 d = Dir(a);
                _spine[i] = p;
                _side[i] = new Vector3(d.z, 0f, -d.x) * (len * 0.25f);
                p -= d * ds;
            }
            var cell = new Rect(0.5f * (k.Kind % 2), k.Kind < 2 ? 0.5f : 0f, 0.5f, 0.5f);
            Color col = shadow ? new Color(0f, 0.03f, 0.03f, 0.34f) : Color.white;
            float drop = shadow ? 0f : len * 0.045f;   // lưng khum: sống lưng cao hơn hai hông
            for (int i = 0; i < Segments; i++)
            {
                float u0 = 1f - (i + 1f) / Segments, u1 = 1f - i / (float)Segments;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 a = _spine[i + 1] + _side[i + 1] * side, b = _spine[i] + _side[i] * side;
                    a.y -= drop;
                    b.y -= drop;
                    Vector3 n = (Vector3.up + _side[i].normalized * (0.45f * side)).normalized;
                    float v0 = side < 0 ? 0f : 1f;
                    var uv = new Rect(cell.x + u0 * cell.width, cell.y + v0 * cell.height, (u1 - u0) * cell.width, (0.5f - v0) * cell.height);
                    _mesh.Add(a, b, _spine[i], _spine[i + 1], uv, col, n);
                }
            }
        }

        private static Vector3 Dir(float a) => new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
    }
}
