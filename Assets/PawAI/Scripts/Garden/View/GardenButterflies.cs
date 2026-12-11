using System;
using System.Collections.Generic;
using PawAI.Garden.Scenery;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;
using NVec3 = System.Numerics.Vector3;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Bướm bay quanh vườn (ban ngày, không mưa): 4 loài cánh vẽ đẹp (bướm vua cam viền đen chấm trắng, bướm xanh lam, bướm trắng cải,
    /// bướm vàng chanh), vỗ cánh nhanh khi bay, nhấp nhô chập chờn, đậu lên khóm hoa phơi cánh khép mở chậm, bé chạy tới thì giật mình bay vụt.
    /// Tối / mưa bay đi mất, nắng lên bay về. Đường bay = <see cref="ButterflyFlight"/> (C# thuần, có test); đây chỉ dựng hình — cả đàn 1 lô vẽ.
    /// </summary>
    public sealed class GardenButterflies : MonoBehaviour
    {
        private const float WingLen = 0.075f;    // dọc thân (m)
        private const float WingSpan = 0.07f;    // 1 bên cánh (m) → sải cánh ~14 cm (to hơn bướm thật 1 chút cho dễ thấy từ camera vườn)

        private sealed class Fly
        {
            public ButterflyFlight Flight;
            public int Kind;
            public float Size;
        }

        private readonly List<Fly> _flies = new List<Fly>();
        private readonly List<NVec3> _flowers = new List<NVec3>();
        private QuadBatch _mesh;
        private Func<Vector3?> _pet;
        private int _max;

        /// <summary>Số bướm đang ở trong vườn (đang bay hoặc đậu).</summary>
        public int Active
        {
            get
            {
                int n = 0;
                foreach (Fly f in _flies) if (f.Flight.State != ButterflyFlight.Mode.Gone) n++;
                return n;
            }
        }

        public static GardenButterflies Create(Transform parent, GardenScenery scenery, Func<Vector3?> pet, int max)
        {
            var go = new GameObject("Butterflies");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<GardenButterflies>();
            b.Init(scenery, pet, max);
            return b;
        }

        private void Init(GardenScenery scenery, Func<Vector3?> pet, int max)
        {
            _pet = pet;
            _max = Mathf.Max(0, max);
            GardenLayout layout = scenery.Terrain != null ? scenery.Terrain.Layout : GardenLayout.CreateDefault();
            if (scenery.Plan != null)
                foreach (SceneryItem it in scenery.Plan.Items)
                {
                    bool flower = it.Kind == PropKind.Flower || it.Slot == "Bush_Flower";
                    if (!flower || !layout.Contains(new NVec2(it.Pos.X, it.Pos.Z), -1f)) continue;
                    SlotInfo info = SceneryCatalog.Get(it.Slot);
                    float h = info != null ? info.Max.Y * SceneryCatalog.ModelScale(it) : 0.3f;
                    _flowers.Add(it.Pos + new NVec3(0f, Mathf.Max(0.12f, h * 0.92f), 0f));
                }
            var min = new NVec2(layout.Min.X - 1f, layout.Min.Y - 1f);
            var maxB = new NVec2(layout.Max.X + 1f, layout.Max.Y + 1f);
            for (int i = 0; i < _max; i++)
                _flies.Add(new Fly
                {
                    Flight = new ButterflyFlight(1000 + i * 37, min, maxB),
                    Kind = i % AtmosphereTextures.ButterflyKinds,
                    Size = 0.85f + 0.3f * Mathf.Repeat(i * 0.618f, 1f),
                });
            Material mat = AtmosphereTex.Card("Garden_Butterflies", AtmosphereTex.Butterflies, 0.35f);
            if (mat != null) _mesh = QuadBatch.Create(transform, "ButterflyMesh", mat, _max * 4);
        }

        /// <param name="wanted">Số bướm nên có lúc này (0 = tối / mưa: bay đi hết).</param>
        public void Step(float dt, int wanted)
        {
            if (_mesh == null) return;
            Vector3? pet = _pet != null ? _pet() : null;
            NVec3? petN = pet.HasValue ? new NVec3(pet.Value.x, pet.Value.y, pet.Value.z) : (NVec3?)null;
            _mesh.Begin();
            for (int i = 0; i < _flies.Count; i++)
            {
                Fly f = _flies[i];
                f.Flight.Step(dt, _flowers, petN, i < wanted);
                if (f.Flight.State == ButterflyFlight.Mode.Gone) continue;
                Draw(f);
            }
            _mesh.End();
            _mesh.Visible = _mesh.Count > 0;
        }

        private void Draw(Fly f)
        {
            ButterflyFlight b = f.Flight;
            var pos = new Vector3(b.Pos.X, b.Pos.Y, b.Pos.Z);
            float pitch = b.State == ButterflyFlight.Mode.Perched ? 0f : Mathf.Clamp(-b.Vel.Y * 25f, -25f, 25f);
            Quaternion rot = Quaternion.Euler(pitch, b.Heading * Mathf.Rad2Deg, 0f);
            float ang = Mathf.Lerp(6f, 82f, b.Wing) * Mathf.Deg2Rad;   // cánh: xòe phẳng → khép dựng
            float span = WingSpan * f.Size, len = WingLen * f.Size;
            System.Numerics.Vector4 cell = AtmosphereTextures.ButterflyCell(f.Kind);
            var uv = new Rect(cell.X, cell.Y, cell.Z - cell.X, cell.W - cell.Y);
            Color white = new Color(1f, 1f, 1f, 0f);   // A = 0: không lay theo gió
            // cánh phải (+X) và trái (-X, lật hình): gốc dính thân, mép trước hướng đầu (+Z)
            for (int side = -1; side <= 1; side += 2)
            {
                var tip = new Vector3(side * Mathf.Cos(ang) * span, Mathf.Sin(ang) * span, 0f);
                Vector3 r0 = pos + rot * new Vector3(0f, 0f, -len * 0.5f);
                Vector3 r1 = pos + rot * new Vector3(0f, 0f, len * 0.5f);
                Vector3 t0 = pos + rot * (tip + new Vector3(0f, 0f, -len * 0.5f));
                Vector3 t1 = pos + rot * (tip + new Vector3(0f, 0f, len * 0.5f));
                Vector3 n = rot * new Vector3(-side * Mathf.Sin(ang), Mathf.Cos(ang), 0f);
                // ô ảnh: u 0 = gốc cánh → 1 = chóp, v 0 = đuôi → 1 = đầu
                _mesh.Add(r0, t0, t1, r1, uv, white, n);
            }
            // thân: 1 dải mảnh màu thân (lấy ô ảnh chỗ gốc cánh đặc, nhuộm màu thân)
            System.Numerics.Vector3 bc = AtmosphereTextures.ButterflyBody(f.Kind);
            var body = new Color(bc.X * 2.2f, bc.Y * 2.2f, bc.Z * 2.2f, 0f);
            float bw = 0.006f * f.Size;
            var bodyUv = new Rect(cell.X + (cell.Z - cell.X) * 0.12f, cell.Y + (cell.W - cell.Y) * 0.48f, (cell.Z - cell.X) * 0.04f, (cell.W - cell.Y) * 0.04f);
            Vector3 up = rot * Vector3.up;
            _mesh.Add(pos + rot * new Vector3(-bw, 0.004f, -len * 0.45f), pos + rot * new Vector3(bw, 0.004f, -len * 0.45f),
                      pos + rot * new Vector3(bw, 0.004f, len * 0.5f), pos + rot * new Vector3(-bw, 0.004f, len * 0.5f), bodyUv, body, up);
        }
    }
}
