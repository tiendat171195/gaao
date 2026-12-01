using System.Collections.Generic;
using PawFit.Core.Unity;
using PawFit.Pet;
using PawFit.Pet.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace PawFit.Battle.View
{
    /// <summary>
    /// Giáp bám người theo loài (Phase 19.5) thay cho vòng khiên tròn: các mảnh giáp gắn thẳng vào XƯƠNG chuẩn của thú
    /// (lưng, vai, đầu, chân, cánh, mai, đốt sống...) nên nhún / lao / vung tay chân theo thú. Kiểu giáp theo kiểu thủ của loài:
    ///  * Lông giáp (mèo, chó, hổ, cáo, thỏ): mảnh giáp trên lưng, vai, mũ đầu, ống chân;
    ///  * Da dày (gấu, rồng): ít mảnh nhưng to, dày, có đinh;
    ///  * Khiên lông vũ (gà, chim): chùm lông vũ cứng xòe trước ngực + vai;
    ///  * Cánh che (đại bàng): tấm giáp dọc 2 cánh (cánh khép ra trước) + giáp ngực;
    ///  * Mai (rùa): mảnh mai lớn sáng lên + gai;
    ///  * Vảy (rắn): vảy giáp dọc từng đốt sống + cổ + đỉnh đầu.
    /// Càng lớn (Baby → Ultimate) càng nhiều mảnh, Ultimate có thêm gai. Màu theo hệ thủ (từ Teen): Lửa đỏ cam có than hồng,
    /// Nước xanh trong, Ánh Sáng vàng kim, Thép bạc ánh kim, Bóng Tối tím than viền sáng; chưa có hệ = sừng ngà.
    /// </summary>
    public sealed class SpeciesArmor : MonoBehaviour
    {
        private sealed class Piece
        {
            public Transform T;
            public Vector3 Pos, Normal;
            public float Delay;
        }

        private readonly List<Piece> _pieces = new List<Piece>();
        private float _target, _shown, _pop;
        private SpeciesAvatar _avatar;
        private SpeciesBlueprint _bp;
        private Material _plate, _rim, _glow;

        /// <summary>0 = không có giáp, 1 = giáp đủ.</summary>
        public float Shown => _shown;

        public int Count => _pieces.Count;

        /// <summary>Dựng giáp cho 1 thú theo loài (null nếu thú không dựng từ bản vẽ / model loài).</summary>
        public static SpeciesArmor Attach(SpeciesAvatar avatar, BattleKit kit)
        {
            if (avatar == null || avatar.Blueprint == null || avatar.Species == null) return null;
            var go = new GameObject("SpeciesArmor");
            go.transform.SetParent(avatar.transform, false);
            var a = go.AddComponent<SpeciesArmor>();
            a._avatar = avatar;
            a._bp = avatar.Blueprint;
            a.Build(avatar.Species.Defense, kit.ElementGuard ? kit.Element : BattleElement.None, kit.Stage);
            return a;
        }

        public void SetTarget(float v) => _target = Mathf.Clamp01(v);

        /// <summary>Vừa đỡ được / có giáp: các mảnh nảy to lên 1 nhịp.</summary>
        public void Pop() => _pop = 1f;

        public Vector3 RandomPiece() => _pieces.Count > 0 ? _pieces[Random.Range(0, _pieces.Count)].T.position : transform.position;

        /// <summary>Vị trí mảnh thứ i (vẽ lóe sáng khung phản đòn).</summary>
        public Vector3 PieceAt(int i) => _pieces.Count > 0 ? _pieces[((i % _pieces.Count) + _pieces.Count) % _pieces.Count].T.position : transform.position;

        // ------------------------------------------------------------------ dựng

        private void Build(DefenseStyle style, BattleElement e, int stage)
        {
            Materials(e);
            float more = stage <= 0 ? 0.35f : stage == 1 ? 0.5f : stage == 2 ? 0.7f : stage == 3 ? 0.9f : 1f;   // lớn lên giáp nhiều hơn
            bool spikes = stage >= 4;
            switch (style)
            {
                case DefenseStyle.FeatherShield: Feathers(more, spikes); break;
                case DefenseStyle.WingWrap: WingPlates(more, spikes); break;
                case DefenseStyle.ShellGuard: Shell(more, spikes); break;
                case DefenseStyle.ScaleHarden: Scales(more, spikes); break;
                case DefenseStyle.HideArmor: Fur(more, spikes, 1.35f, true); break;
                default: Fur(more, spikes, 1f, false); break;
            }
        }

        private void Materials(BattleElement e)
        {
            switch (e)
            {
                case BattleElement.Fire:
                    _plate = MaterialFactory.Lit(new Color(0.78f, 0.24f, 0.12f), 0.55f, 0.2f);
                    _rim = MaterialFactory.Lit(new Color(0.35f, 0.1f, 0.06f), 0.4f);
                    _glow = MaterialFactory.Glow(new Color(3f, 1.2f, 0.25f));
                    break;
                case BattleElement.Water:
                    _plate = MaterialFactory.Lit(new Color(0.35f, 0.75f, 0.98f), 0.95f, 0.1f);
                    _rim = MaterialFactory.Lit(new Color(0.85f, 0.97f, 1f), 0.95f);
                    _glow = MaterialFactory.Glow(new Color(0.6f, 1.8f, 2.6f));
                    break;
                case BattleElement.Light:
                    _plate = MaterialFactory.Lit(new Color(1f, 0.86f, 0.42f), 0.85f, 0.7f);
                    _rim = MaterialFactory.Lit(new Color(1f, 0.97f, 0.85f), 0.8f, 0.5f);
                    _glow = MaterialFactory.Glow(new Color(3f, 2.6f, 1.2f));
                    break;
                case BattleElement.Steel:
                    _plate = MaterialFactory.Lit(new Color(0.72f, 0.78f, 0.86f), 0.85f, 0.9f);
                    _rim = MaterialFactory.Lit(new Color(0.45f, 0.5f, 0.6f), 0.7f, 0.9f);
                    _glow = MaterialFactory.Glow(new Color(2.2f, 2.4f, 2.8f));
                    break;
                case BattleElement.Shadow:
                    _plate = MaterialFactory.Lit(new Color(0.2f, 0.14f, 0.3f), 0.7f, 0.3f);
                    _rim = MaterialFactory.Lit(new Color(0.42f, 0.28f, 0.62f), 0.6f);
                    _glow = MaterialFactory.Glow(new Color(1.6f, 0.6f, 2.8f));
                    break;
                default:   // chưa có hệ: giáp sừng ngà
                    _plate = MaterialFactory.Lit(new Color(0.93f, 0.86f, 0.72f), 0.55f, 0.05f);
                    _rim = MaterialFactory.Lit(new Color(0.62f, 0.52f, 0.4f), 0.4f);
                    _glow = null;
                    break;
            }
        }

        /// <summary>Elip (bộ phận Sphere không xoay) của bản vẽ để đặt mảnh giáp đúng mặt da.</summary>
        private bool Ell(string part, out string bone, out Vector3 c, out Vector3 r)
        {
            PartSpec p = _bp.Parts.Find(x => x.Name == part);
            bone = p?.Bone;
            c = p != null ? SpeciesModel.U(p.Pos) : Vector3.zero;
            r = p != null ? SpeciesModel.U(p.Size) * 0.5f : Vector3.one * 0.1f;
            return p != null && _avatar.Bone(p.Bone) != null;
        }

        /// <summary>1 mảnh giáp ôm mặt elip theo hướng `dir` (trong không gian đã chia bán trục): tấm dẹt + gờ viền + (tuỳ) đinh / than sáng.</summary>
        private void OnEll(string part, Vector3 dir, Vector3 size, float delay, bool spike = false, bool stud = false)
        {
            if (!Ell(part, out string bone, out Vector3 c, out Vector3 r)) return;
            Vector3 d = dir.normalized;
            Vector3 pos = c + Vector3.Scale(r, d);
            Vector3 n = new Vector3(d.x / r.x, d.y / r.y, d.z / r.z).normalized;
            Add(bone, pos + n * (size.z * 0.3f), n, size, delay, spike, stud);
        }

        private void Add(string bone, Vector3 pos, Vector3 normal, Vector3 size, float delay, bool spike = false, bool stud = false, Vector3? up = null)
        {
            Transform b = _avatar.Bone(bone);
            if (b == null) return;
            Transform t = Prim.Group(b, "Armor", pos);
            Vector3 hint = up ?? (Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up);
            t.localRotation = Quaternion.LookRotation(normal, hint);   // +Z local = pháp tuyến (mặt ngoài), tấm nằm trong mặt XY
            Part(t, PrimitiveType.Sphere, Vector3.zero, size, _plate);
            Part(t, PrimitiveType.Sphere, new Vector3(0f, 0f, -size.z * 0.15f), new Vector3(size.x * 1.08f, size.y * 1.08f, size.z * 0.6f), _rim);
            if (spike) Part(t, PrimitiveType.Capsule, new Vector3(0f, 0f, size.z * 0.6f), new Vector3(size.x * 0.18f, size.x * 0.28f, size.x * 0.18f), _rim,
                            Quaternion.Euler(90f, 0f, 0f));
            if (stud && _glow != null) Part(t, PrimitiveType.Sphere, new Vector3(0f, 0f, size.z * 0.45f), Vector3.one * Mathf.Min(size.x, size.y) * 0.28f, _glow, shadows: false);
            t.localScale = Vector3.zero;
            _pieces.Add(new Piece { T = t, Pos = pos, Normal = normal, Delay = delay });
        }

        private static void Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material m, Quaternion? rot = null, bool shadows = true)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        // ---------------------------------------------------------------- từng kiểu giáp

        /// <summary>Thú có lông (k = to hơn cho da dày): lưng → vai → mũ đầu → ống chân trước → ống chân sau → khúc đuôi.</summary>
        private void Fur(float more, bool spikes, float k, bool hide)
        {
            Ell("body_rear", out _, out _, out Vector3 rr);
            Ell("chest", out _, out _, out Vector3 cr);
            float w = rr.x * 2f;
            var plate = new Vector3(w * 0.5f * k, w * 0.38f * k, 0.035f * k);
            int n = 0;
            OnEll("body_rear", new Vector3(0f, 1f, -0.15f), plate, n++ * 0.05f, spikes, hide);
            OnEll("chest", new Vector3(0f, 1f, -0.05f), plate, n++ * 0.05f, spikes, hide);
            if (more >= 0.5f)
            {
                var shoulder = new Vector3(cr.x * 0.9f * k, cr.y * 0.8f * k, 0.035f * k);
                OnEll("chest", new Vector3(0.85f, 0.45f, 0.25f), shoulder, n++ * 0.05f, spikes, hide);
                OnEll("chest", new Vector3(-0.85f, 0.45f, 0.25f), shoulder, n++ * 0.05f, spikes, hide);
            }
            if (Ell("head_skull", out _, out _, out Vector3 hr))   // mũ giáp trên đầu (chừa mắt)
                OnEll("head_skull", new Vector3(0f, 1f, -0.25f), new Vector3(hr.x * 1.2f, hr.z * 0.9f, 0.03f * k), n++ * 0.05f, spikes && !hide, hide);
            if (more >= 0.7f) LegGuards(new[] { SpeciesBones.LegFL, SpeciesBones.LegFR }, k, ref n);
            if (more >= 0.9f)
            {
                LegGuards(new[] { SpeciesBones.LegBL, SpeciesBones.LegBR }, k, ref n);
                OnEll("body_rear", new Vector3(0f, 0.85f, -0.7f), plate * 0.85f, n++ * 0.05f, spikes, hide);
            }
            if (hide && more >= 0.7f)   // da dày: thêm mảnh hông to 2 bên
            {
                OnEll("body_rear", new Vector3(0.9f, 0.3f, -0.1f), new Vector3(rr.y * 1.1f, rr.y * 0.9f, 0.05f), n++ * 0.05f, spikes, true);
                OnEll("body_rear", new Vector3(-0.9f, 0.3f, -0.1f), new Vector3(rr.y * 1.1f, rr.y * 0.9f, 0.05f), n++ * 0.05f, spikes, true);
            }
        }

        /// <summary>Ống giáp phía trước cẳng chân.</summary>
        private void LegGuards(string[] legs, float k, ref int n)
        {
            foreach (string leg in legs)
            {
                PartSpec shin = _bp.Parts.Find(x => x.Name == leg + "_shin");
                if (shin == null) continue;
                float w = shin.Size.X;
                Add(SpeciesBones.Lower(leg), new Vector3(0f, shin.Pos.Y, w * 0.48f), Vector3.forward, new Vector3(w * 0.95f * k, shin.Size.Y * 0.55f, 0.03f * k),
                    n++ * 0.05f, false, false, Vector3.up);
            }
        }

        /// <summary>Khiên lông vũ: chùm lông cứng xòe hình quạt trước ngực + 2 vai.</summary>
        private void Feathers(float more, bool spikes)
        {
            if (!Ell("breast", out string bone, out Vector3 c, out Vector3 r)) return;
            int count = more >= 0.9f ? 7 : more >= 0.7f ? 5 : 3;
            for (int i = 0; i < count; i++)
            {
                float a = (i / (count - 1f) - 0.5f) * 1.6f;   // -0.8..0.8 rad
                Vector3 dir = new Vector3(Mathf.Sin(a) * 0.9f, 0.25f + Mathf.Cos(a) * 0.15f, 0.9f);
                Vector3 d = dir.normalized;
                Vector3 pos = c + Vector3.Scale(r, d);
                Vector3 n = new Vector3(d.x / r.x, d.y / r.y, d.z / r.z).normalized;
                Add(bone, pos + n * 0.02f, n, new Vector3(r.x * 0.45f, r.y * 1.1f, 0.025f), i * 0.04f, spikes, true, new Vector3(Mathf.Sin(a) * 0.6f, 1f, 0f));
            }
            if (more >= 0.5f && Ell("body", out string b2, out Vector3 c2, out Vector3 r2))
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 d = new Vector3(side * 0.85f, 0.5f, 0.15f).normalized;
                    Vector3 n = new Vector3(d.x / r2.x, d.y / r2.y, d.z / r2.z).normalized;
                    Add(b2, c2 + Vector3.Scale(r2, d) + n * 0.02f, n, new Vector3(r2.z * 0.6f, r2.y * 0.6f, 0.03f), 0.3f, spikes, true);
                }
        }

        /// <summary>Cánh che: tấm giáp dọc mặt ngoài 2 cánh (cánh khép ra trước) + giáp ngực.</summary>
        private void WingPlates(float more, bool spikes)
        {
            int per = more >= 0.9f ? 3 : more >= 0.5f ? 2 : 1;
            foreach (string wing in new[] { SpeciesBones.WingL, SpeciesBones.WingR })
            {
                float side = wing == SpeciesBones.WingL ? -1f : 1f;
                PartSpec panel = _bp.Parts.Find(x => x.Name == wing + "_panel");
                if (panel != null)   // chim: mảng cánh khép dọc thân
                {
                    Vector3 c = SpeciesModel.U(panel.Pos), s = SpeciesModel.U(panel.Size);
                    for (int i = 0; i < per; i++)
                    {
                        float z = c.z + (i - (per - 1) * 0.5f) * s.z * 0.3f;
                        Add(wing, new Vector3(c.x + side * s.x * 0.6f, c.y, z), new Vector3(side, 0f, 0f), new Vector3(s.z * 0.32f, s.y * 0.6f, 0.03f), i * 0.06f, spikes,
                            true, Vector3.up);
                    }
                }
                else   // rồng: dọc cánh tay vai -> cổ tay
                {
                    BoneSpec tip = _bp.Bone(SpeciesBones.Tip(wing));
                    if (tip == null) continue;
                    Vector3 to = SpeciesModel.U(tip.Pos);
                    for (int i = 0; i < per + 1; i++)
                    {
                        float f = (i + 0.5f) / (per + 1f);
                        Add(wing, to * f + Vector3.up * 0.03f, Vector3.up, new Vector3(0.09f, 0.07f, 0.03f), i * 0.06f, spikes, true, to.normalized);
                    }
                }
            }
            if (Ell("breast", out _, out _, out Vector3 br)) OnEll("breast", new Vector3(0f, 0.2f, 1f), new Vector3(br.x * 1.1f, br.y * 0.9f, 0.035f), 0.25f, spikes, true);
            else if (Ell("chest", out _, out _, out Vector3 cr)) OnEll("chest", new Vector3(0f, 0.1f, 1f), new Vector3(cr.x * 1.1f, cr.y * 0.9f, 0.035f), 0.25f, spikes, true);
            if (more >= 0.9f && _bp.Plan == BodyPlan.Dragon) Fur(0.5f, spikes, 1.2f, true);   // rồng lớn: thêm giáp da dày trên lưng
        }

        /// <summary>Mai: mảnh mai lớn sáng lên phủ vòm mai + gai.</summary>
        private void Shell(float more, bool spikes)
        {
            if (!Ell("shell_dome", out _, out _, out Vector3 r)) return;
            Vector3[] dirs =
            {
                new Vector3(0f, 1f, 0f), new Vector3(0f, 0.8f, 0.6f), new Vector3(0f, 0.8f, -0.6f), new Vector3(0.7f, 0.7f, 0.1f), new Vector3(-0.7f, 0.7f, 0.1f),
                new Vector3(0.6f, 0.6f, -0.55f), new Vector3(-0.6f, 0.6f, -0.55f), new Vector3(0.6f, 0.6f, 0.55f), new Vector3(-0.6f, 0.6f, 0.55f),
            };
            int count = Mathf.Clamp(Mathf.RoundToInt(dirs.Length * more), 3, dirs.Length);
            for (int i = 0; i < count; i++)
                OnEll("shell_dome", dirs[i], new Vector3(r.x * 0.62f, r.z * 0.52f, 0.04f), i * 0.04f, spikes || i == 0, true);
        }

        /// <summary>Vảy giáp: dọc từng đốt sống (mặt lưng), cổ, đỉnh đầu.</summary>
        private void Scales(float more, bool spikes)
        {
            int n = 0;
            for (int i = 0; i <= 6; i++)
            {
                string bone = i == 0 ? SpeciesBones.Body : SpeciesBones.SpineN(i);
                PartSpec seg = _bp.Parts.Find(x => x.Name == bone + "_seg");
                if (seg == null || (i % 2 == 1 && more < 0.7f)) continue;
                float r = seg.Size.X * 0.5f, h = seg.Size.Z * 0.5f;
                Vector3 mid = SpeciesModel.U(seg.Pos);
                Vector3 along = (Quaternion.Euler(seg.Euler.X, seg.Euler.Y, seg.Euler.Z) * Vector3.up).normalized;
                Add(bone, mid + Vector3.up * h * 0.95f, Vector3.up, new Vector3(r * 1.5f, seg.Size.Y * 0.4f, 0.03f), n++ * 0.04f, spikes, true, along);
            }
            PartSpec neck = _bp.Parts.Find(x => x.Name == SpeciesBones.Neck + "_seg");
            if (neck != null)
                Add(SpeciesBones.Neck, SpeciesModel.U(neck.Pos) + new Vector3(0f, 0f, -neck.Size.X * 0.45f), Vector3.back,
                    new Vector3(neck.Size.X * 0.9f, neck.Size.Y * 0.5f, 0.03f), n++ * 0.04f, spikes, true, Vector3.up);
            if (Ell("head_skull", out _, out _, out Vector3 hr))
                OnEll("head_skull", new Vector3(0f, 1f, -0.3f), new Vector3(hr.x * 1.1f, hr.z * 0.8f, 0.03f), n * 0.04f, spikes, true);
        }

        // ------------------------------------------------------------------ hiện / ẩn

        private void Update()
        {
            float dt = Time.deltaTime;
            _shown = Mathf.MoveTowards(_shown, _target, dt * (_target > _shown ? 7f : 3f));
            _pop = Mathf.MoveTowards(_pop, 0f, dt * 4f);
            for (int i = 0; i < _pieces.Count; i++)
            {
                Piece p = _pieces[i];
                if (p.T == null) continue;
                float k = Mathf.Clamp01((_shown - p.Delay) / Mathf.Max(0.2f, 1f - p.Delay));   // các mảnh mọc lần lượt
                float s = k <= 0f ? 0f : (k < 1f ? Mathf.Sin(k * Mathf.PI * 0.6f) / 0.81f : 1f) * (1f + 0.18f * _pop);
                p.T.localScale = Vector3.one * s;
                p.T.localPosition = p.Pos + p.Normal * (0.04f * (1f - k));   // bay từ ngoài vào ốp sát thân
            }
        }

        private void OnDestroy()
        {
            foreach (Piece p in _pieces)
                if (p.T != null) Destroy(p.T.gameObject);
            _pieces.Clear();
        }
    }
}
