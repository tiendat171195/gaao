using System.Collections.Generic;
using PawFit.Core.Unity;
using UnityEngine;

namespace PawFit.Battle.View
{
    /// <summary>Màu + ánh sáng + sương của 1 nơi đi dạo (Phase 17). Hang Pha Lê tối, có đèn nhỏ đi theo bé.</summary>
    public sealed class WalkLook
    {
        public Color Ground, Ground2, Ground3, Trail, Water, Shore, Trunk, Leaf1, Leaf2, Leaf3, Rock, Rock2, Grass;
        public Color Fog, AmbSky, AmbEq, AmbGround, Sun;
        public float SunIntensity = 1.1f, FogStart = 14f, FogEnd = 42f;
        public bool Cave;

        private static Color H(string hex) => Prim.Hex(hex);

        public static WalkLook Of(int place)
        {
            switch (place)
            {
                case 1:   // Rừng Nấm: rừng rậm, ánh sáng xanh dịu dưới tán lá
                    return new WalkLook
                    {
                        Ground = H("#6E9A52"), Ground2 = H("#5E8A46"), Ground3 = H("#7FAA5C"), Trail = H("#A88B66"), Water = H("#5FA9C9"),
                        Shore = H("#7A6A52"), Trunk = H("#6B4A33"), Leaf1 = H("#3F7F3A"), Leaf2 = H("#4F9445"), Leaf3 = H("#356D33"),
                        Rock = H("#8D8C86"), Rock2 = H("#77766F"), Grass = H("#5E9A4A"),
                        Fog = H("#B6D1BE"), AmbSky = H("#A9C9B4"), AmbEq = H("#88A77A"), AmbGround = H("#4A5A3C"), Sun = H("#FFF2D6"),
                        SunIntensity = 0.85f, FogStart = 9f, FogEnd = 34f,
                    };
                case 2:   // Hồ Sương: sáng, sương mờ trên mặt hồ
                    return new WalkLook
                    {
                        Ground = H("#93C47C"), Ground2 = H("#A8D18D"), Ground3 = H("#85B86F"), Trail = H("#CDB891"), Water = H("#7FC8DA"),
                        Shore = H("#B5A27A"), Trunk = H("#7D5A40"), Leaf1 = H("#6FB061"), Leaf2 = H("#8CC36F"), Leaf3 = H("#5C9F55"),
                        Rock = H("#A6A39B"), Rock2 = H("#8F8C85"), Grass = H("#7DB866"),
                        Fog = H("#DCE9EE"), AmbSky = H("#C8DCE8"), AmbEq = H("#A9C4AE"), AmbGround = H("#5E6A52"), Sun = H("#FFF5E0"),
                        SunIntensity = 1f, FogStart = 10f, FogEnd = 38f,
                    };
                case 3:   // Suối Nước Nóng: đồng đá ấm, hơi nước bốc lên
                    return new WalkLook
                    {
                        Ground = H("#A9B69A"), Ground2 = H("#B9C7A4"), Ground3 = H("#98A68A"), Trail = H("#C2AE8E"), Water = H("#7FD3CF"),
                        Shore = H("#8E8A80"), Trunk = H("#6A4B36"), Leaf1 = H("#4F7D4E"), Leaf2 = H("#5E8F5A"), Leaf3 = H("#8DBB5A"),
                        Rock = H("#9B8F82"), Rock2 = H("#B0A597"), Grass = H("#8FAF74"),
                        Fog = H("#E6E2DA"), AmbSky = H("#D8D6D0"), AmbEq = H("#B4B6A2"), AmbGround = H("#67635A"), Sun = H("#FFEBD0"),
                        SunIntensity = 1.05f, FogStart = 12f, FogEnd = 40f,
                    };
                case 4:   // Hang Pha Lê: tối, pha lê + nấm tự sáng
                    return new WalkLook
                    {
                        Ground = H("#3B3A4A"), Ground2 = H("#34333F"), Ground3 = H("#45445A"), Trail = H("#5B5568"), Water = H("#5EE6F0"),
                        Shore = H("#2C2B36"), Trunk = H("#4A4050"), Leaf1 = H("#6C5A8A"), Leaf2 = H("#58718A"), Leaf3 = H("#7A6A9A"),
                        Rock = H("#4A4858"), Rock2 = H("#3C3A48"), Grass = H("#55506A"),
                        Fog = H("#141320"), AmbSky = H("#2C2A44"), AmbEq = H("#24233A"), AmbGround = H("#121220"), Sun = H("#8FA0FF"),
                        SunIntensity = 0.12f, FogStart = 6f, FogEnd = 26f, Cave = true,
                    };
                default:   // Đồi Cỏ Gió: đồi cỏ lộng gió, trời trong
                    return new WalkLook
                    {
                        Ground = H("#8FC26A"), Ground2 = H("#A5D27A"), Ground3 = H("#7DB35A"), Trail = H("#C9A97A"), Water = H("#6EC1E4"),
                        Shore = H("#9C8A62"), Trunk = H("#8A5A3B"), Leaf1 = H("#5FA84F"), Leaf2 = H("#78BE5A"), Leaf3 = H("#4E9444"),
                        Rock = H("#A8A49C"), Rock2 = H("#8E8A84"), Grass = H("#79B55A"),
                        Fog = H("#CDE6F2"), AmbSky = H("#BFD8EC"), AmbEq = H("#A8C89A"), AmbGround = H("#5C6A48"), Sun = H("#FFF3DC"),
                        SunIntensity = 1.15f, FogStart = 14f, FogEnd = 44f,
                    };
            }
        }
    }

    /// <summary>
    /// Dựng cảnh 3D 1 nơi đi dạo từ <see cref="WalkMap"/> (Phase 17, nhìn bằng mắt bé): mặt đất có mảng cỏ + cỏ lún phún, đường mòn,
    /// ao / hồ / suối nóng / hồ ngầm phát sáng, cầu + bến gỗ có lan can, cây / đá / bụi / nấm / pha lê theo kiểu từng nơi,
    /// rừng / vách đá dày quanh mép (che hết chân trời), 30 điểm mốc mỗi cái 1 hình riêng. Đồ tĩnh gộp thành ít mesh (MeshBatch).
    /// Phần động (cánh cối xay, guồng nước, xích đu, mạch nước phun) chạy trong Update.
    /// </summary>
    public sealed class WalkWorld : MonoBehaviour
    {
        private readonly List<(Transform t, Vector3 axis, float speed)> _spinners = new List<(Transform, Vector3, float)>();
        private Transform _swing, _geyser;
        private Quaternion _swingBase;
        private float _t, _geyserT = 3f, _geyserH;
        private MeshBatch _b;
        private System.Random _r;

        public WalkMap Map { get; private set; }
        public WalkLook Look { get; private set; }

        /// <summary>Mạch nước phun đang phun (scene thả hơi nước + tiếng).</summary>
        public bool GeyserBurst { get; private set; }

        /// <summary>Vừa bắt đầu phun trong frame này.</summary>
        public bool GeyserStarted { get; private set; }

        public Vector3 GeyserTop => _geyser != null ? _geyser.position + Vector3.up * 2.2f : Vector3.zero;

        public static WalkWorld Build(Transform root, WalkMap map)
        {
            var go = new GameObject("WalkWorld");
            go.transform.SetParent(root, false);
            var w = go.AddComponent<WalkWorld>();
            w.Map = map;
            w.Look = WalkLook.Of(map.Place);
            w.BuildAll();
            return w;
        }

        private void BuildAll()
        {
            _b = new MeshBatch(16f);
            _r = new System.Random(4242 + Map.Place * 31);
            Ground();
            Waters();
            Bridges();
            Trails();
            foreach (WalkProp p in Map.Props) Prop(p);
            Border();
            foreach (WalkLandmark lm in Map.Landmarks) Landmark(lm);
            int meshes = _b.Build(transform, "World");
            Debug.Log("[PawFit] Dựng cảnh đi dạo " + Map.Place + ": " + meshes + " mesh");
        }

        /// <summary>Mesh dựng lúc chạy không tự mất khi xóa GameObject: về vườn thì xóa hết cho khỏi đầy bộ nhớ sau nhiều lượt dạo.</summary>
        private void OnDestroy()
        {
            foreach (MeshFilter mf in GetComponentsInChildren<MeshFilter>(true))
                if (mf != null && mf.sharedMesh != null) Destroy(mf.sharedMesh);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _t += dt;
            foreach ((Transform t, Vector3 axis, float speed) in _spinners)
                if (t != null) t.localRotation *= Quaternion.AngleAxis(speed * dt, axis);
            if (_swing != null) _swing.localRotation = _swingBase * Quaternion.Euler(Mathf.Sin(_t * 1.6f) * 18f, 0f, 0f);
            GeyserStarted = false;
            if (_geyser != null)
            {
                _geyserT -= dt;
                if (_geyserT <= 0f)   // phun 2,2 giây, nghỉ 6 giây
                {
                    GeyserBurst = !GeyserBurst;
                    GeyserStarted = GeyserBurst;
                    _geyserT = GeyserBurst ? 2.2f : 6f;
                }
                _geyserH = Mathf.MoveTowards(_geyserH, GeyserBurst ? 1f : 0f, dt * (GeyserBurst ? 3f : 1.5f));   // vọt lên nhanh, hạ xuống chậm
                float h = _geyserH * (0.85f + 0.15f * Mathf.Sin(_t * 20f));
                _geyser.localScale = new Vector3(0.6f + 0.1f * Mathf.Sin(_t * 13f), Mathf.Max(0.01f, h * 3.2f), 0.6f);
                _geyser.gameObject.SetActive(_geyserH > 0.02f);
            }
        }

        // ================================================================== hình khối gộp

        private static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

        private float Rand(float a, float b) => a + (float)_r.NextDouble() * (b - a);

        private Color Pick(params Color[] c) => c[_r.Next(c.Length)];

        private void Sph(Vector3 p, Vector3 s, Color c, float sm = 0.15f, bool sh = true, Quaternion? rot = null) =>
            _b.Add(MeshShapes.Sphere, p, rot ?? Quaternion.identity, s, c, sm, sh);

        private void Low(Vector3 p, Vector3 s, Color c, float sm = 0.15f, bool sh = false, Quaternion? rot = null) =>
            _b.Add(MeshShapes.LowSphere, p, rot ?? Quaternion.identity, s, c, sm, sh);

        /// <summary>Trụ đáy ở `basePos`, bán kính r, cao h (xoay quanh đáy).</summary>
        private void Cyl(Vector3 basePos, float r, float h, Color c, Quaternion? rot = null, float sm = 0.1f, bool sh = true) =>
            _b.Add(MeshShapes.Cylinder, basePos, rot ?? Quaternion.identity, new Vector3(r * 2f, h, r * 2f), c, sm, sh);

        private void Cone(Vector3 basePos, float r, float h, Color c, Quaternion? rot = null, float sm = 0.1f, bool sh = true) =>
            _b.Add(MeshShapes.Cone, basePos, rot ?? Quaternion.identity, new Vector3(r * 2f, h, r * 2f), c, sm, sh);

        private void GlowCone(Vector3 basePos, float r, float h, Color hdr, Quaternion? rot = null) =>
            _b.AddGlow(MeshShapes.Cone, basePos, rot ?? Quaternion.identity, new Vector3(r * 2f, h, r * 2f), hdr);

        private void GlowSph(Vector3 p, Vector3 s, Color hdr) => _b.AddGlow(MeshShapes.LowSphere, p, Quaternion.identity, s, hdr);

        private void Box(Vector3 center, Vector3 size, Color c, Quaternion? rot = null, float sm = 0.1f, bool sh = true) =>
            _b.Add(MeshShapes.Box, center, rot ?? Quaternion.identity, size, c, sm, sh);

        private void Disc(Vector3 center, float r, Color c, float sm = 0.1f, Quaternion? rot = null) =>
            _b.Add(MeshShapes.Disc, center, rot ?? Quaternion.identity, new Vector3(r * 2f, 1f, r * 2f), c, sm, false);

        // ================================================================== mặt đất, nước, cầu, đường mòn

        private void Ground()
        {
            WalkLook k = Look;
            float half = Map.Half, edge = half + 18f;
            Box(P(0f, -0.05f, 0f), P(edge * 2f, 0.1f, edge * 2f), k.Ground, sh: false);
            for (int i = 0; i < 90; i++)   // mảng cỏ đậm / nhạt (gò thấp, không chồng mặt phẳng nên không nhấp nháy)
            {
                float x = Rand(-edge, edge), z = Rand(-edge, edge), d = Rand(3f, 8f);
                Low(P(x, 0f, z), P(d, 0.05f, d * Rand(0.6f, 1f)), i % 2 == 0 ? k.Ground2 : k.Ground3, rot: Quaternion.Euler(0f, Rand(0f, 180f), 0f));
            }
            int tufts = k.Cave ? 160 : 320;
            for (int i = 0; i < tufts; i++)   // cỏ lún phún / sỏi hang (nhìn sát đất mới thấy, cho đất đỡ trơn)
            {
                float x = Rand(-half, half), z = Rand(-half, half);
                if (!Map.Walkable(x, z) || Map.InWater(x, z, 0.3f)) continue;
                if (k.Cave)
                {
                    Low(P(x, 0.02f, z), P(Rand(0.08f, 0.2f), Rand(0.05f, 0.1f), Rand(0.08f, 0.18f)), Pick(k.Rock, k.Rock2));
                    continue;
                }
                for (int j = 0; j < 3; j++)
                    Cone(P(x + Rand(-0.12f, 0.12f), 0f, z + Rand(-0.12f, 0.12f)), Rand(0.03f, 0.05f), Rand(0.16f, 0.3f), Pick(k.Grass, k.Ground3, k.Leaf2),
                         Quaternion.Euler(Rand(-15f, 15f), 0f, Rand(-15f, 15f)), sh: false);
            }
        }

        private void Waters()
        {
            WalkLook k = Look;
            foreach (WalkWater w in Map.Waters)
                Low(P(w.X, 0f, w.Y), P(w.R * 2f + 1f, 0.07f, w.R * 2f + 1f), k.Shore);   // bờ đất ướt quanh nước
            foreach (WalkWater w in Map.Waters)
            {
                Vector3 c = P(w.X, 0.045f, w.Y);
                switch (w.Kind)
                {
                    case WalkWaterKind.GlowPool:
                        _b.AddGlow(MeshShapes.Disc, c, Quaternion.identity, P(w.R * 2f + 0.2f, 1f, w.R * 2f + 0.2f), GlowFx.Hdr(k.Water, 1.25f));
                        break;
                    case WalkWaterKind.HotPool:
                        Disc(c, w.R + 0.1f, H("#7FD3CF"), 0.95f);
                        for (int i = 0; i < 10; i++)   // đá quanh miệng suối
                        {
                            float a = i / 10f * Mathf.PI * 2f + Rand(-0.2f, 0.2f);
                            Sph(P(w.X + Mathf.Cos(a) * (w.R + 0.25f), 0.08f, w.Y + Mathf.Sin(a) * (w.R + 0.25f)), P(Rand(0.4f, 0.7f), Rand(0.25f, 0.4f), Rand(0.35f, 0.6f)),
                                Pick(k.Rock, k.Rock2));
                        }
                        break;
                    default:
                        Disc(c, w.R + 0.1f, k.Water, 0.95f);
                        break;
                }
            }
        }

        private static Color H(string hex) => Prim.Hex(hex);

        private void Bridges()
        {
            Color wood = H("#9C7048"), dark = H("#7A5536"), rail = H("#B08055");
            foreach (WalkBridge br in Map.Bridges)
            {
                float dx = br.X1 - br.X0, dz = br.Y1 - br.Y0, len = Mathf.Sqrt(dx * dx + dz * dz);
                if (len < 0.1f) continue;
                Vector3 dir = P(dx / len, 0f, dz / len), side = P(dir.z, 0f, -dir.x);
                Quaternion rot = Quaternion.LookRotation(dir);
                Vector3 a = P(br.X0, 0f, br.Y0);
                for (float s = 0.15f; s < len; s += 0.32f)   // ván gỗ sát mặt nước (bé đi trên cầu không bị lún chân)
                    Box(a + dir * s + Vector3.up * 0.075f, P(br.Half * 2f, 0.05f, 0.28f), (int)(s * 3f) % 3 == 0 ? dark : wood, rot);
                for (float s = 0f; s <= len + 0.01f; s += 2f)   // cọc + lan can
                    foreach (float sd in new[] { -1f, 1f })
                        Cyl(a + dir * s + side * (br.Half - 0.05f) * sd + Vector3.down * 0.3f, 0.06f, 0.92f, dark);
                foreach (float sd in new[] { -1f, 1f })
                    Box(a + dir * (len * 0.5f) + side * (br.Half - 0.05f) * sd + Vector3.up * 0.56f, P(0.07f, 0.07f, len), rail, rot);
            }
        }

        private void Trails()
        {
            WalkLook k = Look;
            foreach (float[] t in Map.Trails)
                for (int i = 0; i + 1 < t.Length; i += 2)
                {
                    Vector3 p = P(t[i], 0.036f, t[i + 1]);
                    if (!Map.InWater(t[i], t[i + 1])) Disc(p, 0.62f, k.Trail);
                    if (i + 3 >= t.Length) continue;
                    float x1 = t[i + 2], z1 = t[i + 3], mx = (t[i] + x1) * 0.5f, mz = (t[i + 1] + z1) * 0.5f;
                    if (Map.InWater(mx, mz)) continue;   // khúc qua cầu: đã có ván gỗ
                    Vector3 d = P(x1 - t[i], 0f, z1 - t[i + 1]);
                    float len = d.magnitude;
                    if (len < 0.05f) continue;
                    Box(P(mx, 0.02f, mz), P(1.24f, 0.03f, len + 0.2f), k.Trail, Quaternion.LookRotation(d / len), sh: false);
                }
        }

        // ================================================================== cây, đá, bụi...

        private void Prop(WalkProp p)
        {
            Vector3 at = P(p.X, 0f, p.Y);
            float s = p.Size;
            Quaternion yaw = Quaternion.Euler(0f, p.Yaw, 0f);
            WalkLook k = Look;
            switch (p.Kind)
            {
                case WalkPropKind.Tree: Tree(at, s, Map.Place == 2); break;
                case WalkPropKind.Pine: Pine(at, s); break;
                case WalkPropKind.Bush:
                    for (int i = 0; i < 3; i++)
                        Sph(at + yaw * P(Rand(-0.25f, 0.25f), 0.32f * s, Rand(-0.25f, 0.25f)), P(0.95f, 0.8f, 0.9f) * s * Rand(0.75f, 1f), Pick(k.Leaf1, k.Leaf2, k.Leaf3));
                    if (Map.Place == 0 && _r.NextDouble() < 0.5)   // bụi có quả đỏ
                        for (int i = 0; i < 4; i++)
                            Low(at + P(Rand(-0.4f, 0.4f), Rand(0.35f, 0.7f) * s, Rand(-0.4f, 0.4f)), Vector3.one * 0.08f, H("#D93A4A"), 0.6f);
                    break;
                case WalkPropKind.Rock:
                    Sph(at + Vector3.up * p.R * 0.3f, P(p.R * 2.3f, p.R * 1.4f, p.R * 2f), Pick(k.Rock, k.Rock2), 0.25f, rot: yaw);
                    break;
                case WalkPropKind.Boulder:
                    Sph(at + Vector3.up * p.R * 0.45f, P(p.R * 2.2f, p.R * 1.7f, p.R * 2f), Pick(k.Rock, k.Rock2), 0.2f, rot: yaw);
                    Sph(at + yaw * P(p.R * 0.7f, p.R * 0.2f, p.R * 0.5f), P(p.R, p.R * 0.7f, p.R * 0.9f), Pick(k.Rock, k.Rock2), 0.2f, rot: yaw);
                    if (k.Cave && _r.NextDouble() < 0.4)
                        GlowCone(at + yaw * P(-p.R * 0.5f, p.R * 0.8f, 0f), 0.12f, 0.5f, GlowFx.Hdr(Pick(H("#9FF3E8"), H("#C59BFF")), 1.4f),
                                 Quaternion.Euler(Rand(-25f, 25f), 0f, Rand(-25f, 25f)));
                    break;
                case WalkPropKind.Mushroom:
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 m = at + P(Rand(-0.3f, 0.3f), 0f, Rand(-0.3f, 0.3f));
                        float ms = s * Rand(0.6f, 1.1f);
                        Cyl(m, 0.035f * ms, 0.16f * ms, H("#F2EBDD"), sh: false);
                        if (k.Cave) GlowSph(m + Vector3.up * 0.17f * ms, P(0.24f, 0.11f, 0.24f) * ms, GlowFx.Hdr(Pick(H("#9CFF8A"), H("#FF9CE8"), H("#8AD8FF")), 1.3f));
                        else Low(m + Vector3.up * 0.17f * ms, P(0.24f, 0.12f, 0.24f) * ms, Pick(H("#D94B4B"), H("#E58A3C"), H("#C9A26B")), 0.3f);
                    }
                    break;
                case WalkPropKind.Log:
                {
                    Quaternion lay = yaw * Quaternion.Euler(0f, 0f, -90f);
                    Vector3 axis = yaw * Vector3.right;
                    Cyl(at - axis * 0.9f * s + Vector3.up * 0.32f * s, 0.32f * s, 1.8f * s, k.Trunk, lay);
                    Sph(at + Vector3.up * 0.6f * s, P(0.9f, 0.18f, 0.5f) * s, H("#6FA34F"), rot: yaw);
                    break;
                }
                case WalkPropKind.Crystal:
                    for (int i = 0; i < 4; i++)
                        GlowCone(at + P(Rand(-0.2f, 0.2f), 0f, Rand(-0.2f, 0.2f)), Rand(0.1f, 0.22f) * s, Rand(0.6f, 1.3f) * s,
                                 GlowFx.Hdr(Pick(H("#9FF3E8"), H("#C59BFF"), H("#7FD0FF")), 1.5f), Quaternion.Euler(Rand(-25f, 25f), Rand(0f, 360f), Rand(-25f, 25f)));
                    Sph(at + Vector3.up * 0.05f, P(0.7f, 0.25f, 0.6f) * s, k.Rock2);
                    break;
                case WalkPropKind.Stalagmite:
                    Cone(at, p.R * 1.2f, Rand(1.3f, 2.3f) * s, Pick(k.Rock, H("#6A6070")), sm: 0.3f);
                    Cone(at + yaw * P(p.R * 0.9f, 0f, 0f), p.R * 0.6f, Rand(0.5f, 1f) * s, k.Rock2, sm: 0.3f);
                    break;
                case WalkPropKind.Bamboo: Bamboo(at, s, 5); break;
                case WalkPropKind.Reed:
                    for (int i = 0; i < 6; i++)
                    {
                        Vector3 m = at + P(Rand(-0.35f, 0.35f), 0f, Rand(-0.35f, 0.35f));
                        float h = Rand(0.7f, 1.2f) * s;
                        Quaternion tilt = Quaternion.Euler(Rand(-8f, 8f), 0f, Rand(-8f, 8f));
                        Cyl(m, 0.015f, h, H("#7E9C4E"), tilt, sh: false);
                        if (i % 2 == 0) Low(m + tilt * Vector3.up * h, P(0.06f, 0.18f, 0.06f), H("#7A5232"), sh: false);
                    }
                    break;
                case WalkPropKind.Stump:
                    Cyl(at, p.R, 0.34f * s, k.Trunk);
                    Disc(at + Vector3.up * 0.345f * s, p.R * 0.85f, H("#D8B98A"));
                    break;
                case WalkPropKind.Flowers:
                {
                    Color[] f = WalkItemView.FlowerColors;
                    for (int i = 0; i < 7; i++)
                    {
                        Vector3 m = at + P(Rand(-0.5f, 0.5f), 0f, Rand(-0.5f, 0.5f));
                        float h = Rand(0.1f, 0.22f) * s;
                        Cyl(m, 0.008f, h, H("#5E9E4A"), sh: false);
                        Low(m + Vector3.up * h, Vector3.one * Rand(0.06f, 0.1f), i % 3 == 0 ? H("#FFF2A8") : f[(Map.Place * 2 + i) % f.Length], 0.3f);
                    }
                    break;
                }
            }
        }

        /// <summary>Cây tán tròn. far = cây ở viền xa: ít đỉnh hơn, không đổ bóng (đỡ nặng máy).</summary>
        private void Tree(Vector3 at, float s, bool willow, bool far = false)
        {
            WalkLook k = Look;
            float h = Rand(1.3f, 1.8f) * s;
            Cyl(at, 0.17f * s, h + 0.4f * s, k.Trunk, sh: !far);
            MeshShape crown = far ? MeshShapes.LowSphere : MeshShapes.Sphere;
            _b.Add(crown, at + Vector3.up * (h + 0.75f * s), Quaternion.identity, P(2.1f, 1.8f, 2.1f) * s, Pick(k.Leaf1, k.Leaf2, k.Leaf3), 0.15f, !far);
            _b.Add(crown, at + P(0.55f * s, h + 0.35f * s, 0.25f * s), Quaternion.identity, P(1.5f, 1.3f, 1.5f) * s, Pick(k.Leaf1, k.Leaf2, k.Leaf3), 0.15f, !far);
            _b.Add(crown, at + P(-0.45f * s, h + 0.45f * s, -0.35f * s), Quaternion.identity, P(1.4f, 1.25f, 1.4f) * s, Pick(k.Leaf1, k.Leaf2, k.Leaf3), 0.15f, !far);
            if (!willow) return;
            for (int i = 0; i < 6; i++)   // cành rủ (cây ven hồ)
            {
                float a = i / 6f * Mathf.PI * 2f;
                Low(at + P(Mathf.Cos(a) * 0.9f * s, h - 0.1f * s, Mathf.Sin(a) * 0.9f * s), P(0.3f, 1.3f, 0.3f) * s, k.Leaf2);
            }
        }

        private void Pine(Vector3 at, float s)
        {
            WalkLook k = Look;
            Cyl(at, 0.13f * s, 0.9f * s, k.Trunk);
            Color c = Pick(k.Leaf1, k.Leaf3);
            Cone(at + Vector3.up * 0.6f * s, 1.05f * s, 1.3f * s, c);
            Cone(at + Vector3.up * 1.3f * s, 0.82f * s, 1.15f * s, c);
            Cone(at + Vector3.up * 1.95f * s, 0.58f * s, 1f * s, c);
        }

        private void Bamboo(Vector3 at, float s, int stalks)
        {
            Color stem = H("#8DBB5A"), node = H("#6E9A44"), leaf = H("#76B04E");
            for (int i = 0; i < stalks; i++)
            {
                Vector3 m = at + P(Rand(-0.3f, 0.3f), 0f, Rand(-0.3f, 0.3f));
                float h = Rand(2.4f, 3.6f) * s;
                Quaternion tilt = Quaternion.Euler(Rand(-5f, 5f), 0f, Rand(-5f, 5f));
                Cyl(m, 0.055f, h, stem, tilt);
                for (float y = 0.6f; y < h; y += 0.6f) Cyl(m + tilt * Vector3.up * y, 0.062f, 0.04f, node, tilt, sh: false);
                for (int j = 0; j < 3; j++)
                    Low(m + tilt * Vector3.up * (h - j * 0.3f) + P(Rand(-0.3f, 0.3f), 0f, Rand(-0.3f, 0.3f)), P(0.5f, 0.08f, 0.18f), leaf,
                        rot: Quaternion.Euler(Rand(-20f, 20f), Rand(0f, 360f), 0f));
            }
        }

        /// <summary>Rừng / vách đá dày ngoài mép khu đất: che chân trời, bé có cảm giác đang ở giữa 1 vùng đất riêng.</summary>
        private void Border()
        {
            WalkLook k = Look;
            float half = Map.Half;
            for (int side = 0; side < 4; side++)
                for (float u = -half - 8f; u <= half + 8f; u += 2.1f)
                    for (int row = 0; row < 3; row++)
                    {
                        float off = 1.4f + row * 3.2f + Rand(0f, 1.6f), along = u + Rand(-0.8f, 0.8f);
                        Vector3 at = side == 0 ? P(along, 0f, half + off) : side == 1 ? P(along, 0f, -half - off)
                                   : side == 2 ? P(half + off, 0f, along) : P(-half - off, 0f, along);
                        float s = Rand(1.1f, 1.8f);
                        switch (Map.Place)
                        {
                            case 0:
                                if (row == 0 && _r.NextDouble() < 0.6) Low(at + Vector3.up * 0.6f, P(2.4f, 1.6f, 2.2f) * s * 0.8f, Pick(k.Leaf1, k.Leaf3));
                                else Tree(at, s, false, true);
                                break;
                            case 1:
                                if (_r.NextDouble() < 0.4) Pine(at, s * 1.2f);
                                else Tree(at, s * 1.1f, false, true);
                                break;
                            case 2: Tree(at, s, _r.NextDouble() < 0.4, true); break;
                            case 3:
                                if (row == 0) Low(at + Vector3.up * 0.7f, P(3.2f, 2.4f, 2.8f) * s * 0.8f, Pick(k.Rock, k.Rock2), 0.2f);
                                else if (_r.NextDouble() < 0.5) Pine(at, s * 1.2f);
                                else Bamboo(at, s, 3);
                                break;
                            default:   // vách hang: đá to chồng lên nhau
                                Low(at + Vector3.up * (1f + row * 0.8f), P(3.6f, 3f + row * 1.4f, 3.2f) * s * 0.9f, Pick(k.Rock, k.Rock2), 0.25f);
                                if (_r.NextDouble() < 0.25)
                                    GlowCone(at + P(0f, 0.2f, 0f), 0.25f, 1.2f, GlowFx.Hdr(Pick(H("#9FF3E8"), H("#C59BFF")), 1.3f),
                                             Quaternion.Euler(Rand(-20f, 20f), 0f, Rand(-20f, 20f)));
                                break;
                        }
                    }
        }

        // ================================================================== điểm mốc

        /// <summary>Điểm trong khung riêng của điểm mốc: side = sang phải, up = lên, fwd = về phía trước mặt điểm mốc.</summary>
        private static Vector3 L(WalkLandmark lm, float side, float up, float fwd)
        {
            float a = lm.Yaw * Mathf.Deg2Rad, fx = Mathf.Sin(a), fz = Mathf.Cos(a);
            return P(lm.X + fz * side + fx * fwd, up, lm.Y - fx * side + fz * fwd);
        }

        private Transform Pivot(string name, Vector3 at, Quaternion rot)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            t.localPosition = at;
            t.localRotation = rot;
            return t;
        }

        private void Landmark(WalkLandmark lm)
        {
            Quaternion q = Quaternion.Euler(0f, lm.Yaw, 0f);
            WalkLook k = Look;
            Color stone = H("#B9B3A8"), wood = H("#9C7048"), darkWood = H("#6E4B30"), hole = H("#2A1E16");
            switch (lm.Kind)
            {
                case WalkLandmarkKind.Windmill:
                {
                    Cyl(L(lm, 0f, 0f, 0f), 1.55f, 0.4f, stone);
                    Cyl(L(lm, 0f, 0.4f, 0f), 1.25f, 2.2f, H("#F1E6D2"));
                    Cyl(L(lm, 0f, 2.6f, 0f), 1.02f, 2f, H("#EBDDC4"));
                    Cone(L(lm, 0f, 4.6f, 0f), 1.35f, 1.6f, H("#C8513E"));
                    Box(L(lm, 0f, 0.95f, 1.22f), P(0.75f, 1.1f, 0.12f), darkWood, q);
                    Box(L(lm, 0f, 3.3f, 1.0f), P(0.45f, 0.45f, 0.1f), H("#8FC4E0"), q);
                    Transform hub = Pivot("Blades", L(lm, 0f, 4.05f, 1.15f), q);
                    var blades = new MeshBatch(1000f);
                    for (int i = 0; i < 4; i++)
                    {
                        Quaternion r = Quaternion.Euler(0f, 0f, i * 90f);
                        blades.Add(MeshShapes.Box, r * P(0f, 1.35f, 0.05f), r, P(0.5f, 2.3f, 0.05f), H("#F4EEE2"), 0.1f, true);
                        blades.Add(MeshShapes.Box, r * P(0f, 1.35f, 0.0f), r, P(0.08f, 2.5f, 0.09f), darkWood, 0.1f, true);
                    }
                    blades.Add(MeshShapes.Sphere, Vector3.zero, Quaternion.identity, Vector3.one * 0.35f, darkWood, 0.1f, true);
                    blades.Build(hub, "Blades");
                    _spinners.Add((hub, Vector3.forward, 38f));
                    break;
                }
                case WalkLandmarkKind.OldOak:
                {
                    Cyl(L(lm, 0f, 0f, 0f), 0.85f, 3.4f, H("#6E4B33"));
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i / 5f * Mathf.PI * 2f;
                        Sph(L(lm, Mathf.Cos(a) * 0.95f, 0.15f, Mathf.Sin(a) * 0.95f), P(0.9f, 0.45f, 0.6f), H("#6E4B33"), rot: Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f));
                    }
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i / 8f * Mathf.PI * 2f, d = i % 2 == 0 ? 1.9f : 1.1f;
                        Sph(L(lm, Mathf.Cos(a) * d, 4.6f + (i % 3) * 0.45f, Mathf.Sin(a) * d), Vector3.one * Rand(2.6f, 3.4f), Pick(k.Leaf1, k.Leaf2, k.Leaf3));
                    }
                    Sph(L(lm, 0f, 5.8f, 0f), Vector3.one * 3.4f, k.Leaf2);
                    break;
                }
                case WalkLandmarkKind.RabbitBurrow:
                    Sph(L(lm, 0f, 0f, -0.3f), P(3.2f, 1.5f, 2.8f), k.Ground3, rot: q);
                    Sph(L(lm, 0f, 0.42f, 0.95f), P(0.95f, 0.85f, 0.4f), hole, rot: q);
                    Cyl(L(lm, 1.1f, 0f, 1.1f), 0.05f, 0.9f, darkWood);
                    Box(L(lm, 1.1f, 0.85f, 1.12f), P(0.55f, 0.3f, 0.05f), wood, q);
                    for (int i = 0; i < 3; i++)
                        Cone(L(lm, -0.9f - i * 0.2f, 0.08f, 1.2f + i * 0.15f), 0.07f, 0.35f, H("#F08A2C"), q * Quaternion.Euler(90f, 0f, 20f * i));
                    break;
                case WalkLandmarkKind.CatRock:
                {
                    Color r = H("#B2ADA3");
                    Sph(L(lm, 0f, 0.55f, 0f), P(2.6f, 1.3f, 1.8f), r, 0.25f, rot: q);
                    Sph(L(lm, 1.15f, 0.95f, 0.35f), P(1.05f, 0.95f, 0.95f), r, 0.25f);
                    Cone(L(lm, 0.95f, 1.35f, 0.35f), 0.16f, 0.35f, r, q * Quaternion.Euler(0f, 0f, 15f));
                    Cone(L(lm, 1.4f, 1.35f, 0.35f), 0.16f, 0.35f, r, q * Quaternion.Euler(0f, 0f, -15f));
                    for (int i = 0; i < 6; i++)   // đuôi cong quanh thân
                    {
                        float a = Mathf.PI * (0.9f + i * 0.16f);
                        Sph(L(lm, Mathf.Cos(a) * 1.25f, 0.18f, Mathf.Sin(a) * 0.95f + 0.2f), Vector3.one * (0.34f - i * 0.03f), r, 0.25f);
                    }
                    Box(L(lm, 1.05f, 1f, 0.82f), P(0.14f, 0.03f, 0.03f), H("#4A4640"), q);
                    Box(L(lm, 1.3f, 1f, 0.82f), P(0.14f, 0.03f, 0.03f), H("#4A4640"), q);
                    break;
                }
                case WalkLandmarkKind.DandelionHill:
                    Low(L(lm, 0f, -0.12f, 0f), P(6.6f, 0.9f, 6f), k.Ground2, sh: true);
                    for (int i = 0; i < 46; i++)
                    {
                        float a = Rand(0f, Mathf.PI * 2f), d = Mathf.Sqrt(Rand(0f, 1f)) * 2.9f, y = 0.33f * (1f - d * d / 9f);
                        Vector3 m = L(lm, Mathf.Cos(a) * d, y, Mathf.Sin(a) * d);
                        Cyl(m, 0.01f, 0.3f, H("#6FAA52"), sh: false);
                        Low(m + Vector3.up * 0.32f, Vector3.one * 0.13f, H("#FAFAF4"), 0.05f);
                    }
                    break;
                case WalkLandmarkKind.Swing:
                {
                    foreach (float s in new[] { -1.05f, 1.05f }) Cyl(L(lm, s, 0f, 0f), 0.09f, 2.45f, darkWood);
                    Box(L(lm, 0f, 2.42f, 0f), P(2.4f, 0.12f, 0.12f), darkWood, q);
                    Transform pivot = Pivot("Swing", L(lm, 0f, 2.36f, 0f), q);
                    var sw = new MeshBatch(1000f);
                    foreach (float s in new[] { -0.36f, 0.36f })
                        sw.Add(MeshShapes.Cylinder, P(s, -1.75f, 0f), Quaternion.identity, P(0.025f, 1.75f, 0.025f), H("#D8C8A0"), 0.1f, true);
                    sw.Add(MeshShapes.Box, P(0f, -1.75f, 0f), Quaternion.identity, P(0.9f, 0.08f, 0.36f), wood, 0.1f, true);
                    sw.Build(pivot, "Swing");
                    _swing = pivot;
                    _swingBase = q;
                    break;
                }
                case WalkLandmarkKind.GiantMushroom:
                    Cyl(L(lm, 0f, 0f, 0f), 0.8f, 3.3f, H("#F2E6CF"));
                    Sph(L(lm, 0f, 3.35f, 0f), P(5.4f, 2.1f, 5.4f), H("#D94B4B"), 0.3f);
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i / 10f * Mathf.PI * 2f, d = i % 2 == 0 ? 1.4f : 2.1f;
                        Low(L(lm, Mathf.Cos(a) * d, 3.95f - d * 0.22f, Mathf.Sin(a) * d), P(0.5f, 0.12f, 0.5f), H("#FFF6E8"));
                    }
                    Box(L(lm, 0f, 0.6f, 0.75f), P(0.6f, 1.05f, 0.12f), darkWood, q);
                    Low(L(lm, 0.42f, 1.9f, 0.68f), P(0.32f, 0.32f, 0.1f), H("#FFD98A"), rot: q);
                    break;
                case WalkLandmarkKind.FairyRing:
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i / 12f * Mathf.PI * 2f;
                        Vector3 m = L(lm, Mathf.Cos(a) * 2.2f, 0f, Mathf.Sin(a) * 2.2f);
                        float ms = Rand(0.8f, 1.3f);
                        Cyl(m, 0.05f * ms, 0.24f * ms, H("#F2EBDD"), sh: false);
                        GlowSph(m + Vector3.up * 0.25f * ms, P(0.36f, 0.16f, 0.36f) * ms, GlowFx.Hdr(Pick(H("#F7A1C4"), H("#C9A0F0"), H("#FFE08A")), 1.1f));
                    }
                    GlowSph(L(lm, 0f, 0.1f, 0f), P(0.45f, 0.2f, 0.45f), GlowFx.Hdr(H("#E8D9FF"), 1.2f));
                    break;
                case WalkLandmarkKind.HollowTree:
                    Cyl(L(lm, 0f, 0f, 0f), 1.25f, 3.8f, H("#7A5638"));
                    Sph(L(lm, 0f, 1.05f, 1.05f), P(1f, 1.3f, 0.5f), hole, rot: q);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i / 6f * Mathf.PI * 2f;
                        Sph(L(lm, Mathf.Cos(a) * 1.4f, 4.6f + (i % 2) * 0.5f, Mathf.Sin(a) * 1.4f), Vector3.one * Rand(2.4f, 3f), Pick(k.Leaf1, k.Leaf2, k.Leaf3));
                    }
                    Sph(L(lm, 0f, 5.6f, 0f), Vector3.one * 3f, k.Leaf1);
                    for (int i = 0; i < 6; i++) Low(L(lm, -0.5f + i * 0.2f, 0.06f, 1.5f + (i % 2) * 0.15f), P(0.14f, 0.16f, 0.14f), H("#8A5A2B"));
                    break;
                case WalkLandmarkKind.MossLog:
                {
                    Quaternion lay = q * Quaternion.Euler(0f, 0f, -90f);
                    Cyl(L(lm, -2.1f, 0.62f, 0f), 0.62f, 4.2f, H("#7A5638"), lay);
                    Disc(L(lm, 2.11f, 0.62f, 0f), 0.55f, H("#D8B98A"), rot: lay);
                    for (int i = 0; i < 6; i++) Sph(L(lm, -1.7f + i * 0.7f, 1.12f, Rand(-0.2f, 0.2f)), P(0.8f, 0.22f, 0.7f), H("#6FA34F"), rot: q);
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 m = L(lm, -1.2f + i * 0.8f, 1.2f, 0.3f);
                        Cyl(m, 0.03f, 0.14f, H("#F2EBDD"), sh: false);
                        Low(m + Vector3.up * 0.14f, P(0.2f, 0.1f, 0.2f), H("#E58A3C"));
                    }
                    break;
                }
                case WalkLandmarkKind.StoneWell:
                    Cyl(L(lm, 0f, 0f, 0f), 0.95f, 0.75f, H("#A7A39B"));
                    Disc(L(lm, 0f, 0.755f, 0f), 0.72f, H("#1E2228"));
                    foreach (float s in new[] { -0.85f, 0.85f }) Cyl(L(lm, s, 0.7f, 0f), 0.07f, 1.5f, darkWood);
                    Cone(L(lm, 0f, 2.15f, 0f), 1.25f, 0.85f, H("#8A4E3A"));
                    Cyl(L(lm, 0f, 1.45f, 0f), 0.03f, 0.7f, H("#D8C8A0"), sh: false);
                    Cyl(L(lm, 0f, 1.2f, 0f), 0.14f, 0.26f, wood);
                    break;
                case WalkLandmarkKind.StoneLantern:
                    Box(L(lm, 0f, 0.1f, 0f), P(0.9f, 0.2f, 0.9f), stone, q);
                    Cyl(L(lm, 0f, 0.2f, 0f), 0.17f, 0.8f, stone);
                    Box(L(lm, 0f, 1.25f, 0f), P(0.62f, 0.5f, 0.62f), stone, q);
                    GlowSph(L(lm, 0f, 1.25f, 0f), P(0.36f, 0.3f, 0.66f), GlowFx.Hdr(H("#FFC86A"), 2.2f));
                    GlowSph(L(lm, 0f, 1.25f, 0f), P(0.66f, 0.3f, 0.36f), GlowFx.Hdr(H("#FFC86A"), 2.2f));
                    Cone(L(lm, 0f, 1.5f, 0f), 0.62f, 0.45f, H("#9C978E"));
                    Low(L(lm, 0f, 1.98f, 0f), Vector3.one * 0.16f, H("#9C978E"));
                    Sph(L(lm, 0.3f, 0.25f, 0.3f), P(0.4f, 0.1f, 0.3f), H("#6FA34F"));
                    break;
                case WalkLandmarkKind.Bridge:
                    foreach (float s in new[] { -0.95f, 0.95f })
                    {
                        Cyl(L(lm, s, 0.1f, 0f), 0.06f, 1.2f, darkWood);
                        GlowSph(L(lm, s, 1.35f, 0f), Vector3.one * 0.22f, GlowFx.Hdr(H("#FFD27A"), 2f));
                    }
                    break;
                case WalkLandmarkKind.Pier:
                    Sph(L(lm, 1.35f, 0.12f, 0.6f), P(1f, 0.38f, 2.3f), H("#8A5A36"), 0.3f, rot: q);
                    Sph(L(lm, 1.35f, 0.2f, 0.6f), P(0.78f, 0.2f, 1.9f), H("#5E3E26"), rot: q);
                    Box(L(lm, 1.35f, 0.36f, 0.6f), P(0.8f, 0.05f, 0.18f), wood, q);
                    Cyl(L(lm, 0.7f, -0.2f, 1f), 0.08f, 1.1f, darkWood);
                    break;
                case WalkLandmarkKind.DuckNest:
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i / 12f * Mathf.PI * 2f;
                        Low(L(lm, Mathf.Cos(a) * 0.55f, 0.12f, Mathf.Sin(a) * 0.55f), P(0.42f, 0.22f, 0.3f), H("#D8B468"), rot: Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), sh: true);
                    }
                    Disc(L(lm, 0f, 0.1f, 0f), 0.5f, H("#C9A458"));
                    for (int i = 0; i < 3; i++) Low(L(lm, -0.15f + i * 0.15f, 0.18f, (i % 2) * 0.12f), P(0.16f, 0.2f, 0.16f), H("#F5EFE0"), 0.3f);
                    for (int i = 0; i < 14; i++)
                    {
                        float a = Rand(0f, Mathf.PI * 2f), d = Rand(1f, 1.8f);
                        Vector3 m = L(lm, Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                        Cyl(m, 0.015f, Rand(0.8f, 1.3f), H("#7E9C4E"), sh: false);
                    }
                    break;
                case WalkLandmarkKind.LotusPond:
                    for (int i = 0; i < 12; i++)
                    {
                        Vector3 m = L(lm, Rand(-2.4f, 2.4f), 0.055f + i * 0.0005f, Rand(1.4f, 4.6f));
                        if (!Map.InWater(m.x, m.z, -0.3f)) continue;
                        Disc(m, Rand(0.3f, 0.55f), H("#5E9E4A"));
                        if (i % 2 != 0) continue;
                        for (int j = 0; j < 5; j++)
                            Low(m + Quaternion.Euler(0f, j * 72f, 0f) * P(0.09f, 0.1f, 0f), P(0.12f, 0.16f, 0.07f), H("#F59AC0"), 0.3f,
                                rot: Quaternion.Euler(0f, j * 72f, 30f));
                        Low(m + Vector3.up * 0.12f, Vector3.one * 0.08f, H("#F7D24A"));
                    }
                    break;
                case WalkLandmarkKind.Willow:
                {
                    Quaternion lean = q * Quaternion.Euler(12f, 0f, 0f);
                    Cyl(L(lm, 0f, 0f, 0f), 0.42f, 2.8f, H("#6E4B33"), lean);
                    Vector3 top = L(lm, 0f, 0f, 0f) + lean * (Vector3.up * 2.8f);
                    for (int i = 0; i < 4; i++)
                        Sph(top + P(Rand(-0.8f, 0.8f), Rand(0f, 0.6f), Rand(-0.8f, 0.8f)), Vector3.one * Rand(1.8f, 2.4f), Pick(k.Leaf1, k.Leaf2));
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i / 16f * Mathf.PI * 2f;
                        Low(top + P(Mathf.Cos(a) * 1.3f, -1f, Mathf.Sin(a) * 1.3f), P(0.24f, 2f, 0.24f), Pick(k.Leaf2, k.Leaf3));
                    }
                    break;
                }
                case WalkLandmarkKind.WaterWheel:
                {
                    Box(L(lm, 0f, 0.8f, -0.6f), P(2.2f, 1.6f, 1.7f), wood, q);
                    Cone(L(lm, 0f, 1.6f, -0.6f), 1.6f, 1f, H("#8A4E3A"));
                    Transform hub = Pivot("Wheel", L(lm, 0f, 1f, 0.75f), q);
                    var wheel = new MeshBatch(1000f);
                    for (int i = 0; i < 8; i++)
                    {
                        Quaternion r = Quaternion.Euler(i * 45f, 0f, 0f);
                        wheel.Add(MeshShapes.Box, r * P(0f, 0.55f, 0f), r, P(0.08f, 1.1f, 0.08f), darkWood, 0.1f, true);
                        wheel.Add(MeshShapes.Box, r * P(0f, 1.05f, 0f), r, P(0.5f, 0.06f, 0.36f), wood, 0.1f, true);
                    }
                    wheel.Add(MeshShapes.Cylinder, P(-0.3f, 0f, 0f), Quaternion.Euler(0f, 0f, -90f), P(0.2f, 0.6f, 0.2f), darkWood, 0.1f, true);
                    wheel.Build(hub, "Wheel");
                    _spinners.Add((hub, Vector3.right, -45f));
                    break;
                }
                case WalkLandmarkKind.BigSpring:
                case WalkLandmarkKind.MonkeyBath:
                case WalkLandmarkKind.GlowLake:
                {
                    float r = lm.Def.R;
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i / 16f * Mathf.PI * 2f + Rand(-0.1f, 0.1f);
                        Vector3 m = P(lm.X + Mathf.Cos(a) * (r + 0.35f), 0.1f, lm.Y + Mathf.Sin(a) * (r + 0.35f));
                        if (lm.Kind == WalkLandmarkKind.GlowLake && i % 3 == 0)
                        {
                            Cyl(m, 0.05f, 0.22f, H("#F2EBDD"), sh: false);
                            GlowSph(m + Vector3.up * 0.23f, P(0.32f, 0.14f, 0.32f), GlowFx.Hdr(Pick(H("#9CFF8A"), H("#8AD8FF")), 1.4f));
                        }
                        else Sph(m, P(Rand(0.5f, 0.9f), Rand(0.3f, 0.5f), Rand(0.45f, 0.8f)), Pick(k.Rock, k.Rock2), 0.3f);
                    }
                    if (lm.Kind == WalkLandmarkKind.MonkeyBath)   // gàu gỗ + khăn
                    {
                        Vector3 m = L(lm, r + 1f, 0f, 0.6f);
                        Cyl(m, 0.22f, 0.32f, wood);
                        Box(L(lm, r + 1.2f, 0.12f, -0.4f), P(0.7f, 0.05f, 0.45f), H("#F2F2F2"), q);
                    }
                    if (lm.Kind == WalkLandmarkKind.GlowLake)
                        for (int i = 0; i < 3; i++)
                            GlowCone(L(lm, r + 0.9f, 0f, -1f + i), 0.2f, Rand(0.8f, 1.4f), GlowFx.Hdr(H("#9FF3E8"), 1.5f), Quaternion.Euler(Rand(-20f, 20f), 0f, Rand(-20f, 20f)));
                    break;
                }
                case WalkLandmarkKind.Geyser:
                {
                    Cone(L(lm, 0f, 0f, 0f), 1.05f, 0.75f, H("#A0968A"), sm: 0.3f);
                    Disc(L(lm, 0f, 0.6f, 0f), 0.3f, H("#7FD3CF"), 0.9f);
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i / 9f * Mathf.PI * 2f;
                        Sph(L(lm, Mathf.Cos(a) * 1.2f, 0.1f, Mathf.Sin(a) * 1.2f), P(0.5f, 0.3f, 0.45f), Pick(k.Rock, k.Rock2), 0.3f);
                    }
                    Transform col = Pivot("Geyser", L(lm, 0f, 0.55f, 0f), Quaternion.identity);
                    var g = new MeshBatch(1000f);
                    g.AddGlow(MeshShapes.Cylinder, Vector3.zero, Quaternion.identity, P(0.5f, 1f, 0.5f), GlowFx.Hdr(H("#E8F6FA"), 1.1f));
                    g.AddGlow(MeshShapes.LowSphere, Vector3.up * 1f, Quaternion.identity, P(0.9f, 0.35f, 0.9f), GlowFx.Hdr(H("#F2FAFC"), 1.1f));
                    g.Build(col, "Geyser");
                    col.localScale = P(0.6f, 0.01f, 0.6f);
                    _geyser = col;
                    break;
                }
                case WalkLandmarkKind.RedGate:
                {
                    Color red = H("#C8463A"), dark = H("#3A2A28");
                    foreach (float s in new[] { -1.3f, 1.3f })
                    {
                        Cyl(L(lm, s, 0f, 0f), 0.22f, 3.1f, red);
                        Cyl(L(lm, s, 0f, 0f), 0.27f, 0.25f, dark);
                    }
                    Box(L(lm, 0f, 3.12f, 0f), P(3.8f, 0.26f, 0.34f), dark, q);
                    Box(L(lm, 0f, 2.6f, 0f), P(3.1f, 0.18f, 0.22f), red, q);
                    Box(L(lm, 0f, 2.86f, 0f), P(0.18f, 0.4f, 0.16f), red, q);
                    break;
                }
                case WalkLandmarkKind.Cairn:
                {
                    float y = 0f;
                    for (int i = 0; i < 6; i++)
                    {
                        float w = 1.1f - i * 0.15f, h = 0.32f - i * 0.02f;
                        Sph(L(lm, Rand(-0.06f, 0.06f), y + h * 0.5f, Rand(-0.06f, 0.06f)), P(w, h, w * 0.9f), i % 2 == 0 ? k.Rock : k.Rock2, 0.3f,
                            rot: Quaternion.Euler(0f, Rand(0f, 360f), 0f));
                        y += h * 0.85f;
                    }
                    for (int i = 0; i < 5; i++) Low(L(lm, Rand(-0.9f, 0.9f), 0.12f, Rand(0.6f, 1f)), Vector3.one * 0.09f, H("#F6D1DC"));
                    break;
                }
                case WalkLandmarkKind.BambooGrove:
                    foreach (WalkProp p in Map.Props)
                        if (p.Landmark == lm.Index) Bamboo(P(p.X, 0f, p.Y), Rand(1.1f, 1.4f), 4);
                    Box(L(lm, 0f, 0.38f, 0f), P(1.2f, 0.1f, 0.42f), stone, q);
                    foreach (float s in new[] { -0.45f, 0.45f }) Box(L(lm, s, 0.17f, 0f), P(0.16f, 0.34f, 0.36f), stone, q);
                    break;
                case WalkLandmarkKind.GiantCrystal:
                    GlowCone(L(lm, 0f, 0f, 0f), 0.95f, 3.8f, GlowFx.Hdr(H("#C59BFF"), 1.6f));
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i / 7f * Mathf.PI * 2f;
                        GlowCone(L(lm, Mathf.Cos(a) * 0.9f, 0f, Mathf.Sin(a) * 0.9f), Rand(0.3f, 0.55f), Rand(1.4f, 2.5f),
                                 GlowFx.Hdr(Pick(H("#9FF3E8"), H("#C59BFF"), H("#7FD0FF")), 1.5f), Quaternion.Euler(Mathf.Sin(a) * 25f, 0f, -Mathf.Cos(a) * 25f));
                    }
                    Sph(L(lm, 0f, 0.1f, 0f), P(2.6f, 0.5f, 2.4f), k.Rock2);
                    break;
                case WalkLandmarkKind.FireflyNest:
                    Cyl(L(lm, 0f, 0f, 0f), 0.5f, 0.85f, H("#3C3A48"));
                    for (int i = 0; i < 5; i++)
                        GlowCone(L(lm, Rand(-0.25f, 0.25f), 0.8f, Rand(-0.25f, 0.25f)), Rand(0.08f, 0.15f), Rand(0.4f, 0.8f), GlowFx.Hdr(H("#9FF3E8"), 1.6f),
                                 Quaternion.Euler(Rand(-25f, 25f), 0f, Rand(-25f, 25f)));
                    GlowSph(L(lm, 0f, 0.86f, 0f), P(0.5f, 0.12f, 0.5f), GlowFx.Hdr(H("#CFFFF5"), 1.2f));
                    break;
                case WalkLandmarkKind.Stalagmites:
                    foreach (WalkProp p in Map.Props)
                    {
                        if (p.Landmark != lm.Index) continue;
                        Cone(P(p.X, 0f, p.Y), p.R * 1.25f, Rand(2.4f, 3.4f), Pick(k.Rock, H("#6A6070")), sm: 0.35f);
                        Cone(P(p.X + 0.4f, 0f, p.Y + 0.3f), p.R * 0.55f, Rand(0.8f, 1.3f), k.Rock2, sm: 0.35f);
                    }
                    break;
                case WalkLandmarkKind.CrystalArch:
                    foreach (float s in new[] { -1.6f, 1.6f })
                        GlowCone(L(lm, s, 0f, 0f), 0.5f, 2.8f, GlowFx.Hdr(H("#7FD0FF"), 1.5f));
                    for (int i = 0; i <= 8; i++)
                    {
                        float a = i / 8f * Mathf.PI;
                        GlowSph(L(lm, Mathf.Cos(a) * 1.6f, 2.5f + Mathf.Sin(a) * 1.1f, 0f), Vector3.one * Rand(0.45f, 0.65f),
                                GlowFx.Hdr(Pick(H("#C59BFF"), H("#9FF3E8")), 1.5f));
                    }
                    break;
                case WalkLandmarkKind.CaveMural:
                {
                    Sph(L(lm, 0f, 1.25f, -0.2f), P(3.8f, 2.9f, 1.3f), H("#4F4C5E"), 0.2f, rot: q);
                    Color paint = GlowFx.Hdr(H("#E8A45A"), 0.9f), red = GlowFx.Hdr(H("#E0604E"), 0.9f);
                    _b.AddGlow(MeshShapes.LowSphere, L(lm, -0.6f, 1.4f, 0.42f), q, P(0.55f, 0.45f, 0.05f), paint);   // đầu thú
                    _b.AddGlow(MeshShapes.Cone, L(lm, -0.8f, 1.6f, 0.43f), q, P(0.18f, 0.25f, 0.04f), paint);
                    _b.AddGlow(MeshShapes.Cone, L(lm, -0.4f, 1.6f, 0.43f), q, P(0.18f, 0.25f, 0.04f), paint);
                    _b.AddGlow(MeshShapes.LowSphere, L(lm, -0.1f, 1.15f, 0.42f), q, P(0.8f, 0.45f, 0.05f), paint);   // thân
                    _b.AddGlow(MeshShapes.LowSphere, L(lm, 0.8f, 1.8f, 0.36f), q, P(0.45f, 0.45f, 0.05f), red);   // mặt trời
                    for (int i = 0; i < 4; i++)   // dấu chân
                        _b.AddGlow(MeshShapes.LowSphere, L(lm, 0.5f + i * 0.3f, 0.7f + (i % 2) * 0.15f, 0.48f), q, P(0.14f, 0.16f, 0.04f), red);
                    break;
                }
            }
        }
    }
}
