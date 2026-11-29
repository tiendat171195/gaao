using System;
using PawFit.Core.Unity;
using PawFit.Pet;
using UnityEngine;

namespace PawFit.Battle.View
{
    /// <summary>
    /// Cảnh 5 nơi đi dạo (Phase 12.4, nhìn từ trên xuống như bãi săn quái): Đồi Cỏ Gió, Rừng Nấm, Hồ Sương dùng lại cảnh vùng
    /// Thám hiểm; Suối Nước Nóng = vũng nước ấm bốc hơi + đá ấm (không có dung nham); Hang Pha Lê = tinh thể lấp lánh.
    /// Thêm hoa trang trí rải quanh mép bãi cho đúng không khí đi dạo.
    /// </summary>
    public static class WalkScenery
    {
        public static void Build(Transform root, int place, float radius)
        {
            if (place == 3) HotSpring(root, radius);
            else ArenaBuilder.BuildClearing(root, place == 4 ? 4 : place, radius);
            var rng = new System.Random(97 + place);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            Color[] petals = WalkItemView.FlowerColors;
            for (int i = 0; i < 22; i++)   // hoa nhỏ mọc lác đác quanh mép bãi (chỉ để đẹp, không nhặt được)
            {
                float a = R(0f, Mathf.PI * 2f), r = radius * R(0.82f, 1.05f);
                Color c = petals[(place * 2 + i % 2) % petals.Length];
                Prim.Make(PrimitiveType.Sphere, root, new Vector3(Mathf.Cos(a) * r, 0.05f, Mathf.Sin(a) * r), Vector3.one * R(0.1f, 0.16f), c, smoothness: 0.3f);
            }
        }

        /// <summary>Suối nước nóng: nền đá ấm, 3 vũng nước xanh ngọc ở mép bãi (hơi nước do WalkScene thả lên), đá tròn quanh bãi.</summary>
        private static void HotSpring(Transform root, float radius)
        {
            Prim.Make(PrimitiveType.Cylinder, root, new Vector3(0f, -0.08f, 0f), new Vector3(60f, 0.05f, 60f), Prim.Hex("#7E8C7A") * 0.8f, smoothness: 0.02f);
            Prim.Make(PrimitiveType.Cylinder, root, new Vector3(0f, -0.04f, 0f), new Vector3(radius * 2f + 0.8f, 0.04f, radius * 2f + 0.8f), Prim.Hex("#A9B69A"), smoothness: 0.05f);
            Prim.Make(PrimitiveType.Cylinder, root, new Vector3(0f, -0.02f, 0f), new Vector3(radius * 2f, 0.03f, radius * 2f), Prim.Hex("#B9C7A4"), smoothness: 0.05f);
            for (int i = 0; i < 3; i++)
            {
                float a = 0.6f + i * 2.1f;
                Vector3 p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (radius + 1.6f);
                Prim.Make(PrimitiveType.Cylinder, root, p + Vector3.up * 0.01f, new Vector3(2.6f, 0.02f, 1.9f), Prim.Hex("#7FD3CF"), smoothness: 0.95f,
                          rotation: Quaternion.Euler(0f, a * 50f, 0f));
                Prim.Make(PrimitiveType.Cylinder, root, p, new Vector3(3f, 0.015f, 2.3f), Prim.Hex("#8E8A80"), smoothness: 0.3f,
                          rotation: Quaternion.Euler(0f, a * 50f, 0f));
            }
            var rng = new System.Random(53);
            for (int i = 0; i < 24; i++)
            {
                float a = (i + (float)rng.NextDouble() * 0.5f) / 24f * Mathf.PI * 2f, r = radius + 1f + (float)rng.NextDouble() * 2.4f;
                Vector3 p = new Vector3(Mathf.Cos(a) * r, 0.2f, Mathf.Sin(a) * r);
                Prim.Make(PrimitiveType.Sphere, root, p, new Vector3(0.9f, 0.55f, 0.8f) * (0.7f + (float)rng.NextDouble() * 0.7f),
                          Prim.Hex(i % 3 == 0 ? "#9B8F82" : "#B0A597"), smoothness: 0.25f);
            }
        }

        /// <summary>Chỗ suối nước nóng bốc hơi (WalkScene thả hơi nước lên ở đây).</summary>
        public static Vector3 SteamSpot(int i, float radius)
        {
            float a = 0.6f + (i % 3) * 2.1f;
            return new Vector3(Mathf.Cos(a), 0.1f, Mathf.Sin(a)) * (radius + 1.6f);
        }
    }

    /// <summary>
    /// Hình 1 thứ trên bãi đi dạo (theo WalkItem của WalkSimulation): hoa (10 loài, màu theo loài), đồng Coin xoay, chùm quả mọng,
    /// túi hạt nảy mầm, ụ đất lấp lánh (chỗ đánh hơi), bướm vỗ cánh, bạn nhỏ (thỏ / sóc / vịt con / khỉ tuyết / đom đóm pha lê).
    /// Nhặt được: bay vào bé rồi nhỏ dần; bướm bay vút lên; bạn nhỏ chạy đi.
    /// </summary>
    public sealed class WalkItemView : MonoBehaviour
    {
        /// <summary>Màu cánh hoa 10 loài: Bồ công anh, Cỏ ba lá, Chuông xanh, Hoa dại tím, Sen hồng, Lục bình, Đỗ quyên, Hoa trà, Hoa pha lê, Lan ánh trăng.</summary>
        public static readonly Color[] FlowerColors =
        {
            Prim.Hex("#FFFFFF"), Prim.Hex("#8BD46E"), Prim.Hex("#6FA8F2"), Prim.Hex("#B27FE0"), Prim.Hex("#F59AC0"),
            Prim.Hex("#B8A2F0"), Prim.Hex("#E8566C"), Prim.Hex("#F6D1DC"), Prim.Hex("#8FF0F5"), Prim.Hex("#FFF2A8"),
        };

        private static readonly Color[] WingColors = { Prim.Hex("#FFB347"), Prim.Hex("#9AD0F5"), Prim.Hex("#F7A1C4"), Prim.Hex("#FFF07A") };

        private Transform _body, _wingL, _wingR, _hop;
        private Func<Vector3> _flyTo;
        private Vector3 _from;
        private float _t, _seed, _goneT = -1f;
        private bool _flyUp;

        public int Id { get; private set; }
        public WalkItemKind Kind { get; private set; }

        /// <summary>Đã chạy xong cảnh biến mất (WalkScene hủy GameObject).</summary>
        public bool Done { get; private set; }

        public bool Leaving => _goneT >= 0f;

        public static WalkItemView Create(Transform parent, WalkItem it, int place)
        {
            var go = new GameObject("Walk_" + it.Kind);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(it.X, 0f, it.Y);
            var v = go.AddComponent<WalkItemView>();
            v.Id = it.Id;
            v.Kind = it.Kind;
            v._seed = (it.Id * 0.731f) % 6.28f;
            v._body = Prim.Group(go.transform, "Body");
            switch (it.Kind)
            {
                case WalkItemKind.Flower: v.BuildFlower(it.Value); break;
                case WalkItemKind.Coin: v.BuildCoin(); break;
                case WalkItemKind.Berry: v.BuildBerry(); break;
                case WalkItemKind.Seed: v.BuildSeed(); break;
                case WalkItemKind.Sniff: v.BuildSniff(); break;
                case WalkItemKind.Butterfly: v.BuildButterfly(it.Id); break;
                default: v.BuildFriend(place); break;
            }
            go.AddComponent<Garden.View.PopIn>();
            return v;
        }

        /// <summary>Theo vị trí trong mô phỏng (bướm / bạn nhỏ di chuyển; đồ trên đất đứng yên).</summary>
        public void Sync(WalkItem it, float dt)
        {
            if (Leaving) return;
            Vector3 want = new Vector3(it.X, 0f, it.Y);
            Vector3 prev = transform.localPosition;
            transform.localPosition = Vector3.Lerp(prev, want, 1f - Mathf.Exp(-dt * 16f));
            if (Kind == WalkItemKind.Friend || Kind == WalkItemKind.Butterfly)
            {
                Vector3 d = want - prev;
                d.y = 0f;
                if (d.sqrMagnitude > 1e-6f)
                    transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(d.normalized), 1f - Mathf.Exp(-dt * 10f));
                if (_hop != null) _hop.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(_t * 11f)) * 0.08f * Mathf.Clamp01(d.magnitude / Mathf.Max(1e-4f, dt) / 0.6f));
            }
            if (Kind == WalkItemKind.Sniff) _body.localScale = Vector3.one * (1f + 0.12f * Mathf.Clamp01(it.Sniff01) * Mathf.Abs(Mathf.Sin(_t * 18f)));
        }

        /// <summary>Bé nhặt được: bật lên rồi bay vào bé, nhỏ dần.</summary>
        public void Collect(Func<Vector3> to)
        {
            if (Leaving) return;
            _flyTo = to;
            _from = transform.position;
            _goneT = 0f;
        }

        /// <summary>Bướm bay vút lên / bạn nhỏ về nhà: nhỏ dần rồi biến mất.</summary>
        public void Leave(bool flyUp)
        {
            if (Leaving) return;
            _flyUp = flyUp;
            _from = transform.position;
            _goneT = 0f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _t += dt;
            if (_goneT >= 0f)
            {
                _goneT += dt;
                if (_flyTo != null)   // bật lên 0,3 giây rồi bay vào bé
                {
                    if (_goneT < 0.3f) transform.position = _from + Vector3.up * Mathf.Sin(_goneT / 0.3f * Mathf.PI * 0.5f) * 0.7f;
                    else
                    {
                        float f = Mathf.Clamp01((_goneT - 0.3f) / 0.35f);
                        transform.position = Vector3.Lerp(_from + Vector3.up * 0.7f, _flyTo(), f * f);
                        transform.localScale = Vector3.one * (1f - 0.85f * f);
                        if (f >= 1f) Done = true;
                    }
                }
                else
                {
                    float f = Mathf.Clamp01(_goneT / 0.8f);
                    transform.position = _from + (_flyUp ? Vector3.up * f * 3f : Vector3.zero);
                    transform.localScale = Vector3.one * (1f - f);
                    if (f >= 1f) Done = true;
                }
            }
            switch (Kind)
            {
                case WalkItemKind.Coin:   // xoay + nhấp nhô
                    _body.localRotation = Quaternion.Euler(0f, _t * 160f, 0f);
                    _body.localPosition = Vector3.up * (0.06f * Mathf.Sin(_t * 3f + _seed));
                    break;
                case WalkItemKind.Flower:   // đung đưa trong gió
                    _body.localRotation = Quaternion.Euler(Mathf.Sin(_t * 1.7f + _seed) * 6f, 0f, Mathf.Sin(_t * 1.3f + _seed) * 8f);
                    break;
                case WalkItemKind.Butterfly:   // vỗ cánh + bay lượn lên xuống
                    float flap = Mathf.Sin(_t * 22f + _seed) * 60f;
                    if (_wingL != null) _wingL.localRotation = Quaternion.Euler(0f, 0f, 20f + flap);
                    if (_wingR != null) _wingR.localRotation = Quaternion.Euler(0f, 0f, -20f - flap);
                    _body.localPosition = Vector3.up * (0.75f + 0.18f * Mathf.Sin(_t * 2.3f + _seed));
                    break;
                case WalkItemKind.Seed:
                    _body.localPosition = Vector3.up * (0.05f * Mathf.Abs(Mathf.Sin(_t * 2.6f + _seed)));
                    break;
                case WalkItemKind.Friend:   // đom đóm pha lê: vỗ cánh + bay lơ lửng
                    if (_wingL == null) break;
                    float buzz = Mathf.Sin(_t * 30f) * 50f;
                    _wingL.localRotation = Quaternion.Euler(0f, 0f, 15f + buzz);
                    _wingR.localRotation = Quaternion.Euler(0f, 0f, -15f - buzz);
                    _body.localPosition = Vector3.up * (0.12f * Mathf.Sin(_t * 2f + _seed));
                    break;
            }
        }

        // ------------------------------------------------------------------ dựng hình

        private void BuildFlower(int species)
        {
            Color c = FlowerColors[Mathf.Clamp(species, 0, FlowerColors.Length - 1)];
            bool glow = species >= 8;   // hoa trong Hang Pha Lê tự sáng
            Prim.Make(PrimitiveType.Cylinder, _body, new Vector3(0f, 0.16f, 0f), new Vector3(0.035f, 0.16f, 0.035f), Prim.Hex("#5E9E4A"));
            Prim.Make(PrimitiveType.Sphere, _body, new Vector3(0.07f, 0.1f, 0f), new Vector3(0.14f, 0.03f, 0.07f), Prim.Hex("#6DB85A"),
                      rotation: Quaternion.Euler(0f, 0f, 25f));
            if (species == 0)   // bồ công anh: quả cầu bông trắng
            {
                Prim.Make(PrimitiveType.Sphere, _body, new Vector3(0f, 0.38f, 0f), Vector3.one * 0.26f, c, smoothness: 0.05f);
                return;
            }
            if (species == 1)   // cỏ ba lá: 3 lá tròn
            {
                for (int i = 0; i < 3; i++)
                {
                    float a = i * Mathf.PI * 2f / 3f;
                    Prim.Make(PrimitiveType.Sphere, _body, new Vector3(Mathf.Cos(a) * 0.08f, 0.33f, Mathf.Sin(a) * 0.08f), new Vector3(0.14f, 0.04f, 0.14f), c);
                }
                return;
            }
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                GameObject p = Prim.Make(PrimitiveType.Sphere, _body, new Vector3(Mathf.Cos(a) * 0.08f, 0.34f, Mathf.Sin(a) * 0.08f),
                                         new Vector3(0.13f, 0.05f, 0.1f), c, smoothness: 0.3f, rotation: Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f));
                if (glow) p.GetComponent<Renderer>().sharedMaterial = MaterialFactory.Glow(c * 1.6f);
            }
            Prim.Make(PrimitiveType.Sphere, _body, new Vector3(0f, 0.35f, 0f), Vector3.one * 0.08f, Prim.Hex("#F7D24A"));
        }

        private void BuildCoin()
        {
            Prim.Make(PrimitiveType.Cylinder, _body, new Vector3(0f, 0.3f, 0f), new Vector3(0.3f, 0.02f, 0.3f), Prim.Hex("#F2C84B"), smoothness: 0.85f,
                      rotation: Quaternion.Euler(90f, 0f, 0f));
            Prim.Make(PrimitiveType.Cylinder, _body, new Vector3(0f, 0.3f, 0f), new Vector3(0.2f, 0.025f, 0.2f), Prim.Hex("#E0A93A"), smoothness: 0.85f,
                      rotation: Quaternion.Euler(90f, 0f, 0f));
        }

        private void BuildBerry()
        {
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                Prim.Make(PrimitiveType.Sphere, _body, new Vector3(Mathf.Cos(a) * 0.07f, 0.12f, Mathf.Sin(a) * 0.07f), Vector3.one * 0.13f,
                          Prim.Hex("#D93A4A"), smoothness: 0.75f);
            }
            Prim.Make(PrimitiveType.Sphere, _body, new Vector3(0f, 0.21f, 0f), new Vector3(0.16f, 0.03f, 0.08f), Prim.Hex("#5FA84F"));
        }

        private void BuildSeed()
        {
            Prim.Make(PrimitiveType.Sphere, _body, new Vector3(0f, 0.13f, 0f), new Vector3(0.2f, 0.24f, 0.2f), Prim.Hex("#C08A4A"), smoothness: 0.2f);
            Prim.Make(PrimitiveType.Cylinder, _body, new Vector3(0f, 0.26f, 0f), new Vector3(0.1f, 0.02f, 0.1f), Prim.Hex("#8A5A2B"));
            Prim.Make(PrimitiveType.Sphere, _body, new Vector3(0.05f, 0.33f, 0f), new Vector3(0.12f, 0.03f, 0.07f), Prim.Hex("#7CC36B"),
                      rotation: Quaternion.Euler(0f, 0f, 30f));
            Prim.Make(PrimitiveType.Sphere, _body, new Vector3(-0.05f, 0.33f, 0f), new Vector3(0.12f, 0.03f, 0.07f), Prim.Hex("#7CC36B"),
                      rotation: Quaternion.Euler(0f, 0f, -30f));
        }

        private void BuildSniff()
        {
            Prim.Make(PrimitiveType.Sphere, _body, new Vector3(0f, 0.02f, 0f), new Vector3(0.75f, 0.16f, 0.6f), Prim.Hex("#8A6A4A"), smoothness: 0.05f);
            Prim.Make(PrimitiveType.Sphere, _body, new Vector3(0.18f, 0.07f, 0.1f), new Vector3(0.12f, 0.08f, 0.1f), Prim.Hex("#9E7C58"));
            Prim.Make(PrimitiveType.Sphere, _body, new Vector3(-0.15f, 0.06f, -0.12f), new Vector3(0.1f, 0.07f, 0.09f), Prim.Hex("#7A5C3E"));
        }

        private void BuildButterfly(int id)
        {
            Color c = WingColors[Mathf.Abs(id) % WingColors.Length];
            Prim.Make(PrimitiveType.Sphere, _body, Vector3.zero, new Vector3(0.05f, 0.05f, 0.18f), Prim.Hex("#3A2E2B"));
            _wingL = Prim.Group(_body, "WingL", new Vector3(-0.02f, 0f, 0f));
            _wingR = Prim.Group(_body, "WingR", new Vector3(0.02f, 0f, 0f));
            Prim.Make(PrimitiveType.Sphere, _wingL, new Vector3(-0.12f, 0f, 0.02f), new Vector3(0.24f, 0.015f, 0.18f), c, smoothness: 0.4f);
            Prim.Make(PrimitiveType.Sphere, _wingR, new Vector3(0.12f, 0f, 0.02f), new Vector3(0.24f, 0.015f, 0.18f), c, smoothness: 0.4f);
        }

        /// <summary>Bạn nhỏ của từng nơi: 0 Thỏ Bông, 1 Sóc Nâu, 2 Vịt Con, 3 Khỉ Tuyết, 4 Đom Đóm Pha Lê.</summary>
        private void BuildFriend(int place)
        {
            _hop = Prim.Group(_body, "Hop");
            Color eye = Prim.Hex("#2B2321");
            switch (place)
            {
                case 0:   // thỏ trắng tai dài
                {
                    Color fur = Prim.Hex("#F4F1EC");
                    Prim.Make(PrimitiveType.Sphere, _hop, new Vector3(0f, 0.24f, 0f), new Vector3(0.42f, 0.38f, 0.5f), fur, smoothness: 0.1f);
                    Prim.Make(PrimitiveType.Sphere, _hop, new Vector3(0f, 0.48f, 0.2f), Vector3.one * 0.3f, fur, smoothness: 0.1f);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        Prim.Make(PrimitiveType.Sphere, _hop, new Vector3(0.07f * s, 0.75f, 0.16f), new Vector3(0.08f, 0.32f, 0.06f), fur,
                                  rotation: Quaternion.Euler(-10f, 0f, -10f * s));
                        Prim.Make(PrimitiveType.Sphere, _hop, new Vector3(0.07f * s, 0.74f, 0.19f), new Vector3(0.04f, 0.24f, 0.02f), Prim.Hex("#F2B3AC"),
                                  rotation: Quaternion.Euler(-10f, 0f, -10f * s));
                        Prim.Make(PrimitiveType.Sphere, _hop, new Vector3(0.08f * s, 0.52f, 0.33f), Vector3.one * 0.05f, eye);
                    }
                    Prim.Make(PrimitiveType.Sphere, _hop, new Vector3(0f, 0.28f, -0.26f), Vector3.one * 0.12f, Color.white);
                    break;
                }
                case 1:   // sóc nâu đuôi xù
                {
                    Color fur = Prim.Hex("#A0663A");
                    Prim.Make(PrimitiveType.Sphere, _hop, new Vector3(0f, 0.22f, 0f), new Vector3(0.32f, 0.36f, 0.4f), fur, smoothness: 0.1f);
                    Prim.Make(PrimitiveType.Sphere, _hop, new Vector3(0f, 0.44f, 0.16f), Vector3.one * 0.26f, fur, smoothness: 0.1f);
                    Prim.Make(PrimitiveType.Sphere, _hop, new Vector3(0f, 0.45f, -0.24f), new Vector3(0.26f, 0.56f, 0.24f), Prim.Hex("#B97A47"),
                              rotation: Quaternion.Euler(-20f, 0f, 0f));
                    foreach (float s in new[] { -1f, 1f })
                    {
                        Prim.Make(PrimitiveType.Sphere, _hop, new Vector3(0.08f * s, 0.6f, 0.13f), new Vector3(0.07f, 0.1f, 0.05f), fur);
                        Prim.Make(PrimitiveType.Sphere, _hop, new Vector3(0.07f * s, 0.47f, 0.27f), Vector3.one * 0.045f, eye);
                    }
                    break;
                }
                case 2:   // vịt con vàng
                {
                    Color fur = Prim.Hex("#F7D84A");
                    Prim.Make(PrimitiveType.Sphere, _hop, new Vector3(0f, 0.2f, 0f), new Vector3(0.38f, 0.32f, 0.44f), fur, smoothness: 0.2f);
                    Prim.Make(PrimitiveType.Sphere, _hop, new Vector3(0f, 0.42f, 0.14f), Vector3.one * 0.26f, fur, smoothness: 0.2f);
                    Prim.Make(PrimitiveType.Sphere, _hop, new Vector3(0f, 0.4f, 0.29f), new Vector3(0.12f, 0.05f, 0.12f), Prim.Hex("#F29A2E"));
                    foreach (float s in new[] { -1f, 1f }) Prim.Make(PrimitiveType.Sphere, _hop, new Vector3(0.07f * s, 0.47f, 0.24f), Vector3.one * 0.04f, eye);
                    break;
                }
                case 3:   // khỉ tuyết lông xám mặt đỏ
                {
                    Color fur = Prim.Hex("#B8B4AE");
                    Prim.Make(PrimitiveType.Sphere, _hop, new Vector3(0f, 0.26f, 0f), new Vector3(0.4f, 0.44f, 0.4f), fur, smoothness: 0.05f);
                    Prim.Make(PrimitiveType.Sphere, _hop, new Vector3(0f, 0.54f, 0.08f), Vector3.one * 0.32f, fur, smoothness: 0.05f);
                    Prim.Make(PrimitiveType.Sphere, _hop, new Vector3(0f, 0.53f, 0.21f), new Vector3(0.22f, 0.2f, 0.08f), Prim.Hex("#E8897A"));
                    foreach (float s in new[] { -1f, 1f })
                    {
                        Prim.Make(PrimitiveType.Sphere, _hop, new Vector3(0.17f * s, 0.56f, 0.05f), new Vector3(0.06f, 0.08f, 0.04f), fur);
                        Prim.Make(PrimitiveType.Sphere, _hop, new Vector3(0.05f * s, 0.57f, 0.25f), Vector3.one * 0.04f, eye);
                    }
                    break;
                }
                default:   // đom đóm pha lê: bay lơ lửng, tự sáng
                {
                    Color c = Prim.Hex("#9FF3E8");
                    GameObject core = Prim.Make(PrimitiveType.Sphere, _hop, new Vector3(0f, 0.85f, 0f), Vector3.one * 0.18f, c);
                    core.GetComponent<Renderer>().sharedMaterial = MaterialFactory.Glow(c * 2.2f);
                    Prim.Make(PrimitiveType.Sphere, _hop, new Vector3(0f, 0.88f, 0.1f), new Vector3(0.1f, 0.1f, 0.12f), Prim.Hex("#3E3557"));
                    _wingL = Prim.Group(_hop, "WingL", new Vector3(-0.04f, 0.92f, 0f));
                    _wingR = Prim.Group(_hop, "WingR", new Vector3(0.04f, 0.92f, 0f));
                    Prim.Make(PrimitiveType.Sphere, _wingL, new Vector3(-0.1f, 0f, 0f), new Vector3(0.18f, 0.01f, 0.1f), new Color(0.9f, 0.95f, 1f));
                    Prim.Make(PrimitiveType.Sphere, _wingR, new Vector3(0.1f, 0f, 0f), new Vector3(0.18f, 0.01f, 0.1f), new Color(0.9f, 0.95f, 1f));
                    break;
                }
            }
        }
    }
}
