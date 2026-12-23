using System;
using System.Collections.Generic;
using PawAI.Garden.Scenery;
using UnityEngine;
using NVec3 = System.Numerics.Vector3;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Chuồn chuồn lượn trên mặt ao sen (Dat 16/12: "có chuồn chuồn bay trên mặt hồ"): ban ngày trời không mưa có 2-3 con (ớt đỏ, kim xanh,
    /// ngô vàng), đứng khựng giữa không cánh rung, vụt thẳng sang chỗ khác, sà xuống chấm đuôi xuống nước (mặt ao gợn vòng), đậu lên bông sen
    /// / ngọn cỏ nến xòe 4 cánh phẳng. Bé tới gần thì vụt đi. Đường bay = <see cref="DragonflyFlight"/> (C# thuần, có test); đây chỉ dựng hình,
    /// cả đàn 1 lô vẽ (mỗi con 5 tấm: thân + 4 cánh).
    /// </summary>
    public sealed class GardenDragonflies : MonoBehaviour
    {
        private const float BodyLen = 0.085f, BodyWidth = 0.022f, WingLen = 0.05f, WingChord = 0.012f;

        private sealed class Fly
        {
            public DragonflyFlight Flight;
            public int Kind;
            public float Size;
        }

        private readonly List<Fly> _flies = new List<Fly>();
        private readonly List<NVec3> _perches = new List<NVec3>();
        private QuadBatch _mesh;
        private Action<Vector3, float> _splash;
        private GardenLotusBloom _lotus;
        private Func<Vector3?> _pet;
        private int _staticPerches;

        public int Active
        {
            get
            {
                int n = 0;
                foreach (Fly f in _flies) if (f.Flight.State != DragonflyFlight.Mode.Gone) n++;
                return n;
            }
        }

        public static GardenDragonflies Create(Transform parent, GardenScenery scenery, Func<Vector3?> pet, GardenLotusBloom lotus, int max)
        {
            if (scenery == null || scenery.Terrain == null) return null;
            GardenTerrain t = scenery.Terrain;
            GardenDragonflies d = Create(parent, t.Pond.Center, t.Pond.Radius0 * 0.85f, t.WaterLevel, pet, scenery.Splash, max);
            if (d == null) return null;
            d.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            d._lotus = lotus;
            // chỗ đậu: ngọn cỏ nến / lau quanh ao (bông sen lấy từ GardenLotusBloom mỗi lần bước: bông nở / khép)
            if (scenery.Plan != null)
                foreach (SceneryItem it in scenery.Plan.Items)
                {
                    if (it.Kind != PropKind.Reeds) continue;
                    var p = new System.Numerics.Vector2(it.Pos.X, it.Pos.Z);
                    if (System.Numerics.Vector2.Distance(p, t.Pond.Center) > t.Pond.Radius0 + 1.2f) continue;
                    d._perches.Add(it.Pos + new NVec3(0f, 0.72f * it.Scale, 0f));
                }
            d._staticPerches = d._perches.Count;
            return d;
        }

        /// <summary>Đàn chuồn chuồn trên 1 mặt nước bất kỳ; mọi toạ độ tính trong khung `parent`.</summary>
        public static GardenDragonflies Create(Transform parent, System.Numerics.Vector2 center, float radius, float level, Func<Vector3?> pet, Action<Vector3, float> splash, int max)
        {
            if (max <= 0) return null;
            Material mat = AtmosphereTex.Card("Garden_Dragonflies", AtmosphereTex.Dragonfly, 0.4f);
            if (mat == null) return null;
            var go = new GameObject("Dragonflies");
            go.transform.SetParent(parent, false);
            var d = go.AddComponent<GardenDragonflies>();
            d._splash = splash;
            d._pet = pet;
            for (int i = 0; i < max; i++)
                d._flies.Add(new Fly
                {
                    Flight = new DragonflyFlight(2000 + i * 53, center, radius, level),
                    Kind = i % 3,
                    Size = 0.9f + 0.25f * Mathf.Repeat(i * 0.618f, 1f),
                });
            d._mesh = QuadBatch.Create(go.transform, "DragonflyMesh", mat, max * 5).Local();
            return d;
        }

        /// <summary>Thêm chỗ đậu (ngọn cỏ nến, đài sen).</summary>
        public void AddPerch(NVec3 at)
        {
            _perches.Insert(_staticPerches, at);
            _staticPerches++;
        }

        /// <param name="wanted">Số chuồn chuồn nên có lúc này (0 = tối / mưa: bay đi hết).</param>
        public void Step(float dt, int wanted)
        {
            if (_mesh == null) return;
            if (_perches.Count > _staticPerches) _perches.RemoveRange(_staticPerches, _perches.Count - _staticPerches);
            if (_lotus != null) _perches.AddRange(_lotus.Perches);
            Vector3? pet = _pet != null ? _pet() : null;
            NVec3? petN = pet.HasValue ? new NVec3(pet.Value.x, pet.Value.y, pet.Value.z) : (NVec3?)null;
            _mesh.Begin();
            for (int i = 0; i < _flies.Count; i++)
            {
                Fly f = _flies[i];
                f.Flight.Step(dt, _perches, petN, i < wanted);
                if (f.Flight.Dipped) _splash?.Invoke(new Vector3(f.Flight.Pos.X, f.Flight.Pos.Y, f.Flight.Pos.Z), 0.35f);
                if (f.Flight.State == DragonflyFlight.Mode.Gone) continue;
                Draw(f);
            }
            _mesh.End();
            _mesh.Visible = _mesh.Count > 0;
        }

        private static Rect Uv(System.Numerics.Vector4 c) => new Rect(c.X, c.Y, c.Z - c.X, c.W - c.Y);

        private void Draw(Fly f)
        {
            DragonflyFlight b = f.Flight;
            var pos = new Vector3(b.Pos.X, b.Pos.Y, b.Pos.Z);
            Quaternion rot = Quaternion.Euler(b.Pitch * Mathf.Rad2Deg, b.Heading * Mathf.Rad2Deg, 0f);
            float s = f.Size, len = BodyLen * s, bw = BodyWidth * s * 0.5f;
            Vector3 up = rot * Vector3.up;
            System.Numerics.Vector3 bc = AtmosphereTextures.DragonflyColor(f.Kind);
            var body = new Color(bc.X, bc.Y, bc.Z, 0f);   // A = 0: không lay theo gió
            // thân: đầu ở +Z, đuôi ở -Z (v 0 = chóp đuôi → 1 = đầu)
            _mesh.Add(pos + rot * new Vector3(-bw, 0f, -len * 0.62f), pos + rot * new Vector3(bw, 0f, -len * 0.62f),
                      pos + rot * new Vector3(bw, 0f, len * 0.38f), pos + rot * new Vector3(-bw, 0f, len * 0.38f),
                      Uv(AtmosphereTextures.DragonflyBodyCell), body, up);
            // 4 cánh: cặp trước gốc ở ngực, cặp sau sát sau; bay = cánh rung (góc nâng theo nhịp), đậu = xòe phẳng hơi chúc
            Rect wuv = Uv(AtmosphereTextures.DragonflyWingCell);
            var white = new Color(1f, 1f, 1f, 0f);
            bool perched = b.State == DragonflyFlight.Mode.Perched;
            float wl = WingLen * s, wc = WingChord * s;
            for (int pair = 0; pair < 2; pair++)
            {
                float rootZ = len * (pair == 0 ? 0.2f : 0.1f);
                float sweep = pair == 0 ? 8f : -6f;   // cánh trước hơi chếch về trước, cánh sau hơi chếch về sau
                float flap = perched ? -4f : (pair == 0 ? b.Wing : -b.Wing) * 38f + 6f;   // 2 cặp cánh đập lệch nhịp
                for (int side = -1; side <= 1; side += 2)
                {
                    Quaternion wr = rot * Quaternion.Euler(0f, -side * sweep, side * flap);
                    Vector3 root = pos + rot * new Vector3(side * bw * 0.4f, 0.002f, rootZ);
                    Vector3 span = wr * new Vector3(side * wl, 0f, 0f);
                    Vector3 chord = wr * new Vector3(0f, 0f, wc);
                    Vector3 n = wr * Vector3.up;
                    // ô ảnh: u 0 = gốc → 1 = chóp, v 0..1 ngang cánh (mép trước = phía đầu)
                    _mesh.Add(root - chord * 0.6f, root + span - chord * 0.6f, root + span + chord * 0.4f, root + chord * 0.4f, wuv, white, n);
                }
            }
        }
    }
}
