using System.Collections.Generic;
using PawAI.Core.Unity;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Hình 1 con quái rừng (Phase 9.3; đi lại 2 chiều trên bãi rừng từ Phase 11.4): model ngoài (<see cref="MonsterModelCatalog"/>); heo, heo đầu đàn,
    /// người đá pha lê là lưới da liền dựng bằng code (<see cref="MonsterSculpt"/>); model thiếu file thì khối cơ bản. Hoạt cảnh bằng code.
    /// Chỉ đọc trạng thái từ HuntMonster (C# thuần): chất nhờn nảy tưng tưng, dơi vỗ cánh, nấm phồng mũ, heo cào đất rồi lao,
    /// người đá giơ tay đập. Lấy đà thì hiện dấu ! đỏ trên đầu; vùng đỏ dưới đất do HuntFx vẽ.
    /// </summary>
    public sealed class MonsterView : MonoBehaviour
    {
        private HuntMonster _m;
        private Transform _body, _alert, _hpRoot, _hpFill, _stars;
        private Transform[] _wings, _legs, _arms;
        private Transform _cap;
        // phần cử động thật của model ngoài (xương Wing0/1, Arm0/1, Cap do Tools/Blender/monster_parts.py thêm); null = không có
        private Part[] _wingParts, _armParts;
        private Part _capPart;
        private SpeciesModel.Built _skin;   // lưới da liền (MonsterSculpt): xương quay đúng theo trục thân
        private Transform _head, _tail, _orbit, _earL, _earR;
        private static readonly int FlashId = Shader.PropertyToID("_Flash"), GlowId = Shader.PropertyToID("_GlowScale"), EmberId = Shader.PropertyToID("_GlowFromTex"), FuzzId = Shader.PropertyToID("_FuzzScale"), PulseId = Shader.PropertyToID("_GlowPulse");
        private readonly Vector3[] _armRest = new Vector3[2];
        private float _spin;
        private readonly List<Material> _mats = new List<Material>();
        private readonly List<Color> _base = new List<Color>();
        private Vector2 _pos;
        private float _t, _flash, _deathT = -1f, _scale, _hpShow, _yaw, _roll;

        public HuntMonster Monster => _m;
        public Vector3 Center => transform.position + Vector3.up * (Height * 0.55f);
        public float Height { get; private set; }

        /// <summary>Nhân thêm lên màu thân: trắng = như thường, gần đen = bóng đen của tầng còn khóa trên bản đồ tháp.</summary>
        public Color Tint { get; set; } = Color.white;

        /// <summary>Đấu tay đôi: đang nhảy lùi lấy đà được mấy phần 0..1; −1 = không nhảy.</summary>
        public float Hop { get; set; } = -1f;

        /// <summary>Cảnh kết của Leo tháp: dời hình khỏi chỗ đứng trong trận / quay mặt về hướng này (mặt đất), null = theo trận.</summary>
        public Vector3 Offset { get; set; }
        public Vector3? Look { get; set; }

        /// <summary>Trận đã xong, luật đứng yên: bỏ đòn đang dở (tay giơ, đang húc, dấu !), chỉ đứng / đi theo <see cref="Offset"/>.</summary>
        public bool Resting { get; set; }

        private Vector2 _slide;

        /// <summary>Đấu tay đôi: chạm lúc này là đỡ được → dấu ! đổi vàng.</summary>
        public bool Golden { get; set; }

        /// <summary>Dấu ! đang hiện: đầu trên + đầu dưới của nó ngoài sân (nhãn chữ né chỗ này).</summary>
        public bool Marked(out Vector3 top, out Vector3 low)
        {
            top = low = default;
            if (_alert == null || !_alert.gameObject.activeSelf) return false;
            float k = _alert.localScale.y;
            top = _alert.position + Vector3.up * (0.36f * k);
            low = _alert.position - Vector3.up * (0.1f * k);
            return true;
        }

        /// <summary>Đang mặc áo dung nham (Người Đá ở núi lửa): phần rực tự phát sáng, nơi vẽ hiệu ứng thả thêm tàn lửa.</summary>
        public bool Molten { get; private set; }

        public static MonsterView Create(Transform parent, HuntMonster m, int region)
        {
            var go = new GameObject("Monster_" + m.Kind + "_" + m.Id);
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<MonsterView>();
            v._m = m;
            v._pos = new Vector2(m.X, m.Y);
            v._yaw = Mathf.Atan2(-m.FaceY, m.FaceX) * Mathf.Rad2Deg;
            v.Build(region);
            v.Tick(0f);
            return v;
        }

        // ------------------------------------------------------------------ dựng hình

        private static Color C(string hex) => Prim.Hex(hex);

        /// <summary>Màu thân theo loại + vùng (mỗi vùng 1 bảng màu).</summary>
        private static Color BodyColor(MonsterKind k, int region)
        {
            switch (k)
            {
                case MonsterKind.Slime: return C(new[] { "#7DDB6B", "#C6EC62", "#6EC6FF", "#FF8C2E", "#C08CF2" }[region]);
                case MonsterKind.Bat: return C(new[] { "#7B5EA7", "#B98BF0", "#A9BEE6", "#B8432E", "#E3A6F5" }[region]);
                case MonsterKind.Mushroom: return C(new[] { "#D9443B", "#D9443B", "#4FB3A9", "#E36A2E", "#7FE3F0" }[region]);
                case MonsterKind.Boar: return C(new[] { "#8A5A3C", "#7A5236", "#6F6A7E", "#8A4B3A", "#5A4E7D" }[region]);
                case MonsterKind.Golem: return C(new[] { "#9AA0A6", "#8C9A86", "#8C9A86", "#5C4A45", "#8E7BC0" }[region]);
                case MonsterKind.KingSlime: return C("#5FC94F");
                case MonsterKind.MushroomKing: return C("#B04BC0");
                case MonsterKind.StoneGolem: return C("#7D8C7A");
                case MonsterKind.BoarChief: return C("#5E2E22");
                default: return C("#6FD3E6");
            }
        }

        private void Build(int region)
        {
            region = Mathf.Clamp(region, 0, 4);
            MonsterDef d = _m.Def;
            float s = _m.Size;   // quái đầu đàn to hơn (Phase 24)
            _scale = s;
            _body = Prim.Group(transform, "Body");
            Color body = BodyColor(_m.Kind, region);
            bool model = BuildModel(s);
            if (!model && !BuildSculpt(s, region))
            switch (_m.Kind)
            {
                case MonsterKind.Slime:
                case MonsterKind.KingSlime:
                    BuildSlime(s, body);
                    if (_m.Kind == MonsterKind.KingSlime) Crown(new Vector3(0f, s * 1.62f, 0f), s * 0.7f);
                    break;
                case MonsterKind.Bat:
                    BuildBat(s, body);
                    break;
                case MonsterKind.Mushroom:
                case MonsterKind.MushroomKing:
                    BuildMushroom(s, body, _m.Kind == MonsterKind.MushroomKing ? C("#F2C84B") : Color.white);
                    if (_m.Kind == MonsterKind.MushroomKing) Crown(new Vector3(0f, s * 2.45f, 0f), s * 0.5f);
                    break;
                default:
                    BuildGolem(s, body, _m.Kind == MonsterKind.Golem && region == 4, _m.Kind == MonsterKind.StoneGolem ? C("#7FD3FF") : C("#FFD23F"));
                    break;
            }
            BuildAlert();
            BuildHpBar();
            Texture2D dress = model ? ModelTextures.For(MonsterModelCatalog.Dress(_m.Kind, region)) : null;
            // bản riêng của vật liệu: chớp trắng khi trúng đòn không làm đổi màu quái khác
            foreach (Renderer r in _body.GetComponentsInChildren<Renderer>())
            {
                if (r.sharedMaterial == null) continue;
                Material m = dress != null ? MoltenSkin(dress, r.sharedMaterial) : new Material(r.sharedMaterial);
                r.sharedMaterial = m;
                // model ngoài thân xám (quái thường): nhân màu vùng lên texture; trùm giữ màu texture
                if (model && MonsterModelCatalog.Tinted(_m.Kind)) MatColor.Set(m, Color.Lerp(body, Color.white, 0.2f));
                _mats.Add(m);
                _base.Add(MatColor.Get(m));
            }
        }

        /// <summary>Áo dung nham: dùng shader da của bé vì nó cho phần rực của ảnh tự phát sáng, nhấp nháy; thiếu shader thì chỉ thay ảnh.</summary>
        private Material MoltenSkin(Texture2D tex, Material old)
        {
            Shader s = Shader.Find("PawAI/ModelSkin");
            var m = new Material(s != null ? s : old.shader) { name = "Molten" };
            m.SetTexture("_BaseMap", tex);
            MatColor.Set(m, Color.white);
            Molten = true;
            if (s == null) return m;
            m.SetFloat("_TintAmount", 0f);
            m.SetFloat("_Wrap", 0.35f);
            m.SetFloat(FuzzId, 0.2f);
            return m;
        }

        /// <summary>
        /// Model ngoài Resources/Battle/Monsters/Mon_&lt;Loại&gt; (mặt trước +Z) có thì gắn thay khối code: xoay mặt về +X, co về bề cao bản code.
        /// Hoạt cảnh cả thân giữ nguyên (nảy / bay / lắc / nghiêng). Model có xương phần (Wing0/1, Arm0/1, Cap) thì cánh vỗ, tay vung, mũ phồng + lắc riêng;
        /// model cũ không xương: cánh / tay là khung rỗng, mũ phồng thì phồng cả model như trước.
        /// </summary>
        private bool BuildModel(float s)
        {
            string path = MonsterModelCatalog.Path(_m.Kind);
            if (path == null || !ModelMount.Has(path)) return false;
            float h = MonsterModelCatalog.Height(_m.Kind, s);
            Transform model = ModelMount.Place(path, _body, Vector3.zero, h, 0f, Quaternion.Euler(0f, 90f, 0f), out Vector3 _);
            if (model == null) return false;
            Height = h;
            _wingParts = Parts(model, "Wing0", "Wing1");
            _armParts = Parts(model, "Arm0", "Arm1");
            _capPart = FindPartOf(model, "Cap");
            _wings = new[] { Prim.Group(_body, "Wing0"), Prim.Group(_body, "Wing1") };
            _arms = new[] { Prim.Group(_body, "Arm0"), Prim.Group(_body, "Arm1") };
            _cap = _capPart.T != null ? Prim.Group(_body, "Cap") : model;   // không xương mũ: phồng cả model (đáy ở chân nên phồng từ đất lên)
            return true;
        }

        /// <summary>Heo, heo đầu đàn, người đá pha lê: 1 lưới da liền bám xương; bề cao như bản khối cũ để vạch máu, dấu !, tầm đánh không đổi.</summary>
        private bool BuildSculpt(float s, int region)
        {
            SculptMesh mesh = MonsterSculpt.MeshFor(_m.Kind, region);
            if (mesh == null) return false;
            Transform root = Prim.Group(_body, "Sculpt");
            root.localScale = Vector3.one * s;
            _skin = SculptModel.Build(mesh, root);
            Height = MonsterModelCatalog.Height(_m.Kind, s);
            _head = _skin.Bone(SpeciesBones.Head);
            _tail = _skin.Bone(MonsterSculpt.Tail);
            _orbit = _skin.Bone(MonsterSculpt.Orbit);
            _earL = _skin.Bone(SpeciesBones.EarL);
            _earR = _skin.Bone(SpeciesBones.EarR);
            if (_m.Kind == MonsterKind.CrystalGolem)
            {
                _arms = new[] { _skin.Bone(MonsterSculpt.Arm(0)), _skin.Bone(MonsterSculpt.Arm(1)) };
                _legs = new[] { _skin.Bone(MonsterSculpt.Leg(0)), _skin.Bone(MonsterSculpt.Leg(1)) };
                for (int i = 0; i < 2; i++) _armRest[i] = _arms[i].localPosition;
                return true;
            }
            _legs = new Transform[4];
            for (int i = 0; i < 4; i++) _legs[i] = _skin.Bone(MonsterSculpt.Leg(i));
            Stars(s);
            return true;
        }

        /// <summary>Xương phần của model: nhớ dáng nghỉ + phép đổi khung thân ↔ khung cha của xương để xoay "theo trục thân" như bản code.</summary>
        private struct Part
        {
            public Transform T;
            public Quaternion Rest, ToLocal;
            public Vector3 Scale;
            public int Up;   // trục riêng của xương gần trục đứng của thân nhất (0 x, 1 y, 2 z)
        }

        private Part FindPartOf(Transform model, string name)
        {
            Transform t = PropModels.FindPart(model, name);
            if (t == null || t.parent == null) return default;
            Vector3 up = Quaternion.Inverse(t.rotation) * _body.up;
            int ax = Mathf.Abs(up.x) >= Mathf.Abs(up.y) && Mathf.Abs(up.x) >= Mathf.Abs(up.z) ? 0 : Mathf.Abs(up.y) >= Mathf.Abs(up.z) ? 1 : 2;
            return new Part { T = t, Rest = t.localRotation, Scale = t.localScale, Up = ax, ToLocal = Quaternion.Inverse(t.parent.rotation) * _body.rotation };
        }

        private Part[] Parts(Transform model, string a, string b)
        {
            Part pa = FindPartOf(model, a), pb = FindPartOf(model, b);
            return pa.T != null && pb.T != null ? new[] { pa, pb } : null;
        }

        /// <summary>Xoay xương quanh khớp của nó một góc tính trong khung thân (trục x = hướng quái nhìn, y = lên).</summary>
        private static void TurnPart(in Part p, Quaternion inBody)
        {
            if (p.T == null) return;
            p.T.localRotation = p.ToLocal * inBody * Quaternion.Inverse(p.ToLocal) * p.Rest;
        }

        private void Eyes(Vector3 at, float size, float gap, Color pupil)
        {
            foreach (float z in new[] { -gap, gap })
            {
                Prim.Make(PrimitiveType.Sphere, _body, at + new Vector3(0f, 0f, z), Vector3.one * size, Color.white, smoothness: 0.6f);
                Prim.Make(PrimitiveType.Sphere, _body, at + new Vector3(size * 0.38f, 0f, z), Vector3.one * size * 0.55f, pupil, smoothness: 0.8f);
            }
        }

        private void Crown(Vector3 at, float w)
        {
            Color gold = C("#F2C84B");
            Prim.Make(PrimitiveType.Cylinder, _body, at, new Vector3(w, w * 0.18f, w), gold, smoothness: 0.8f);
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f;
                Prim.Make(PrimitiveType.Cube, _body, at + new Vector3(Mathf.Cos(a) * w * 0.42f, w * 0.28f, Mathf.Sin(a) * w * 0.42f),
                          new Vector3(w * 0.14f, w * 0.36f, w * 0.14f), gold, smoothness: 0.8f, rotation: Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 45f));
            }
        }

        private void BuildSlime(float s, Color body)
        {
            Height = s * 1.7f;
            Prim.Make(PrimitiveType.Sphere, _body, new Vector3(0f, s * 0.8f, 0f), new Vector3(s * 2.3f, s * 1.7f, s * 2.1f), body, smoothness: 0.75f);
            Prim.Make(PrimitiveType.Sphere, _body, new Vector3(-s * 0.35f, s * 1.3f, -s * 0.55f), Vector3.one * s * 0.4f, Color.white, smoothness: 1f);
            Eyes(new Vector3(s * 0.95f, s * 1f, 0f), s * 0.36f, s * 0.34f, C("#2B2B2B"));
        }

        private void BuildBat(float s, Color body)
        {
            Height = s * 2f;
            Prim.Make(PrimitiveType.Sphere, _body, new Vector3(0f, 0f, 0f), new Vector3(s * 1.7f, s * 1.5f, s * 1.5f), body, smoothness: 0.3f);
            foreach (float z in new[] { -0.35f, 0.35f })
                Prim.Make(PrimitiveType.Cube, _body, new Vector3(s * 0.1f, s * 0.75f, z * s), new Vector3(s * 0.3f, s * 0.55f, s * 0.12f), body,
                          rotation: Quaternion.Euler(0f, 0f, 10f));
            Eyes(new Vector3(s * 0.7f, s * 0.15f, 0f), s * 0.3f, s * 0.3f, C("#E2463F"));
            _wings = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                _wings[i] = Prim.Group(_body, "Wing" + i, new Vector3(0f, s * 0.1f, side * s * 0.6f));
                Prim.Make(PrimitiveType.Cube, _wings[i], new Vector3(0f, 0f, side * s * 0.85f), new Vector3(s * 1.1f, s * 0.07f, s * 1.7f), body * 0.8f,
                          smoothness: 0.2f);
            }
        }

        private void BuildMushroom(float s, Color cap, Color dots)
        {
            Height = s * 2.6f;
            Prim.Make(PrimitiveType.Cylinder, _body, new Vector3(0f, s * 0.7f, 0f), new Vector3(s * 1.15f, s * 0.7f, s * 1.15f), C("#F3E6C4"), smoothness: 0.2f);
            Eyes(new Vector3(s * 0.52f, s * 0.85f, 0f), s * 0.3f, s * 0.26f, C("#2B2B2B"));
            _cap = Prim.Group(_body, "Cap", new Vector3(0f, s * 1.55f, 0f));
            Prim.Make(PrimitiveType.Sphere, _cap, Vector3.zero, new Vector3(s * 2.5f, s * 1.3f, s * 2.5f), cap, smoothness: 0.5f);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.3f;
                Prim.Make(PrimitiveType.Sphere, _cap, new Vector3(Mathf.Cos(a) * s * 0.6f, s * 0.5f, Mathf.Sin(a) * s * 0.6f), Vector3.one * s * 0.32f, dots, smoothness: 0.5f);
            }
        }

        /// <summary>Sao quay trên đầu heo lúc choáng.</summary>
        private void Stars(float s)
        {
            _stars = Prim.Group(_body, "Stars", new Vector3(s * 1.2f, s * 2.1f, 0f));
            for (int i = 0; i < 3; i++)
                Prim.Make(PrimitiveType.Sphere, _stars, new Vector3(Mathf.Cos(i * 2.1f) * s * 0.45f, 0f, Mathf.Sin(i * 2.1f) * s * 0.45f), Vector3.one * s * 0.18f,
                          C("#FFE066"), smoothness: 0.9f);
            _stars.gameObject.SetActive(false);
        }

        private void BuildGolem(float s, Color body, bool crystal, Color eye)
        {
            Height = s * 2.6f;
            Prim.Make(PrimitiveType.Cube, _body, new Vector3(0f, s * 0.45f, 0f), new Vector3(s * 1.5f, s * 0.9f, s * 1.3f), body * 0.85f, smoothness: crystal ? 0.9f : 0.1f);
            Prim.Make(PrimitiveType.Cube, _body, new Vector3(0f, s * 1.35f, 0f), new Vector3(s * 1.9f, s * 1.1f, s * 1.6f), body, smoothness: crystal ? 0.9f : 0.1f,
                      rotation: Quaternion.Euler(0f, 8f, 0f));
            Prim.Make(PrimitiveType.Cube, _body, new Vector3(s * 0.15f, s * 2.15f, 0f), new Vector3(s * 0.95f, s * 0.75f, s * 0.95f), body * 1.05f, smoothness: crystal ? 0.9f : 0.1f);
            foreach (float z in new[] { -0.2f, 0.2f })
                Prim.Make(PrimitiveType.Cube, _body, new Vector3(s * 0.63f, s * 2.2f, z * s), new Vector3(s * 0.08f, s * 0.14f, s * 0.18f), eye, smoothness: 1f);
            if (!crystal)   // rêu
                for (int i = 0; i < 4; i++)
                    Prim.Make(PrimitiveType.Sphere, _body, new Vector3((i - 1.5f) * s * 0.4f, s * (1.9f + (i % 2) * 0.1f), (i % 2 == 0 ? 0.6f : -0.6f) * s),
                              new Vector3(s * 0.6f, s * 0.2f, s * 0.5f), C("#5FA84F"), smoothness: 0.1f);
            else
                for (int i = 0; i < 4; i++)
                    Prim.Make(PrimitiveType.Cube, _body, new Vector3((i % 2 == 0 ? -0.3f : 0.3f) * s, s * 2.1f, (i < 2 ? -0.85f : 0.85f) * s),
                              new Vector3(s * 0.25f, s * 0.8f, s * 0.25f), C(i % 2 == 0 ? "#7FE3F0" : "#E3A6F5"), smoothness: 0.95f,
                              rotation: Quaternion.Euler(i < 2 ? -25f : 25f, 0f, 15f));
            _arms = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                _arms[i] = Prim.Group(_body, "Arm" + i, new Vector3(0f, s * 1.75f, side * s * 1.05f));
                Prim.Make(PrimitiveType.Cube, _arms[i], new Vector3(0f, -s * 0.6f, 0f), new Vector3(s * 0.55f, s * 1.2f, s * 0.55f), body * 0.9f,
                          smoothness: crystal ? 0.9f : 0.1f);
            }
        }

        /// <summary>Dấu ! đỏ trên đầu + vòng đỏ trên đất (đập đất) + vạch đỏ (lao húc), chỉ hiện lúc lấy đà.</summary>
        private void BuildAlert()
        {
            _alert = Prim.Group(transform, "Alert", Vector3.up * (Height + 0.35f + _m.Def.Flying));
            _alertMat = new Material(MaterialFactory.Lit(AlertRed, 0.7f)) { name = "Alert" };
            _alert.gameObject.AddComponent<MeshFilter>().sharedMesh = Bang();
            _alert.gameObject.AddComponent<MeshRenderer>().sharedMaterial = _alertMat;
            _alert.gameObject.SetActive(false);
        }

        private static readonly Color AlertRed = new Color(2.2f, 0.16f, 0.1f), AlertGold = new Color(2.6f, 1.7f, 0.35f);
        private static Mesh _bang;
        private Material _alertMat;

        /// <summary>Dấu ! tròn xoay: nét trên to đầu thon đuôi, chấm tròn ở dưới (1 lưới dùng chung cho mọi con).</summary>
        private static Mesh Bang()
        {
            if (_bang != null) return _bang;
            const int seg = 14;
            var profile = new[]   // (bán kính, cao, pháp tuyến ngang, pháp tuyến đứng)
            {
                new Vector4(0f, 0.36f, 0f, 1f), new Vector4(0.05f, 0.348f, 0.5f, 0.86f), new Vector4(0.078f, 0.31f, 0.96f, 0.3f), new Vector4(0.074f, 0.25f, 0.99f, -0.12f),
                new Vector4(0.04f, 0.075f, 0.97f, -0.22f), new Vector4(0.026f, 0.052f, 0.6f, -0.8f), new Vector4(0f, 0.045f, 0f, -1f),
                new Vector4(0f, 0f, 0f, 1f), new Vector4(0.036f, -0.013f, 0.7f, 0.7f), new Vector4(0.052f, -0.05f, 1f, 0f), new Vector4(0.036f, -0.087f, 0.7f, -0.7f), new Vector4(0f, -0.1f, 0f, -1f),
            };
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i < profile.Length; i++)
                for (int k = 0; k <= seg; k++)
                {
                    float a = k * 2f * Mathf.PI / seg, x = Mathf.Cos(a), z = Mathf.Sin(a);
                    Vector4 p = profile[i];
                    v.Add(new Vector3(x * p.x, p.y, z * p.x));
                    n.Add(new Vector3(x * p.z, p.w, z * p.z).normalized);
                    if (k == seg || i == profile.Length - 1 || i == 6) continue;   // 6 → 7: khoảng hở giữa nét và chấm
                    int q = i * (seg + 1) + k;
                    t.AddRange(new[] { q, q + 1, q + seg + 1, q + 1, q + seg + 2, q + seg + 1 });
                }
            _bang = new Mesh { name = "Bang" };
            _bang.SetVertices(v);
            _bang.SetNormals(n);
            _bang.SetTriangles(t, 0);
            _bang.RecalculateBounds();
            return _bang;
        }

        private void BuildHpBar()
        {
            _hpRoot = Prim.Group(transform, "Hp", Vector3.up * (Height + 0.2f + _m.Def.Flying));
            float w = Mathf.Max(0.5f, _m.Size * 1.6f);
            Prim.Make(PrimitiveType.Cube, _hpRoot, Vector3.zero, new Vector3(w + 0.04f, 0.075f, 0.01f), C("#2B2B2B"), smoothness: 0f);
            _hpFill = Prim.Group(_hpRoot, "Fill", new Vector3(-w * 0.5f, 0f, -0.006f));
            Prim.Make(PrimitiveType.Cube, _hpFill, new Vector3(w * 0.5f, 0f, 0f), new Vector3(w, 0.05f, 0.01f), C("#7CFC6B"), smoothness: 0f);
            _hpRoot.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ hoạt cảnh

        /// <summary>Trúng đòn: chớp trắng + hiện vạch máu 1 lúc.</summary>
        public void Hit()
        {
            _flash = 0.12f;
            _hpShow = 2.5f;
        }

        public void Die()
        {
            if (_deathT >= 0f) return;
            _deathT = 0f;
            _alert.gameObject.SetActive(false);
            _hpRoot.gameObject.SetActive(false);
        }

        public bool Gone => _deathT >= 0.6f;

        public void Tick(float dt)
        {
            _t += dt;
            if (_deathT >= 0f)   // chết: xoay tròn, xẹp xuống
            {
                _deathT += dt;
                float k = Mathf.Clamp01(_deathT / 0.5f);
                _body.localScale = new Vector3(1f + k * 0.4f, 1f - k, 1f + k * 0.4f);
                _body.localRotation = Quaternion.Euler(0f, _deathT * 720f, 0f);
                return;
            }
            HuntMonster m = _m;
            MonsterPhase phase = Resting ? MonsterPhase.Approach : m.Phase;
            bool dizzy = !Resting && (m.Dizzy || phase == MonsterPhase.Stunned);
            float kx = 1f - Mathf.Exp(-dt * 20f);
            Vector2 prev = _pos + _slide;
            _pos = Vector2.Lerp(_pos, new Vector2(m.X, m.Y), dt <= 0f ? 1f : kx);
            _slide = new Vector2(Offset.x, Offset.z);
            float speed = dt > 0f ? (_pos + _slide - prev).magnitude / dt : 0f;
            transform.localPosition = new Vector3(_pos.x, 0f, _pos.y) + Offset;
            // quay mặt theo hướng quái nhìn (hình dựng nhìn về +x); lao húc thì quay rất nhanh
            float want = (Look.HasValue ? Mathf.Atan2(-Look.Value.z, Look.Value.x) : Mathf.Atan2(-m.FaceY, m.FaceX)) * Mathf.Rad2Deg;
            _yaw = Mathf.LerpAngle(_yaw, want, dt <= 0f ? 1f : 1f - Mathf.Exp(-dt * 10f));
            transform.localRotation = Quaternion.Euler(0f, _yaw, 0f);
            _body.localRotation = Quaternion.identity;

            bool windup = phase == MonsterPhase.Windup;
            float w01 = windup ? 1f - Mathf.Clamp01(m.WindupLeft01) : 0f;   // 0 → 1 trong lúc lấy đà
            float s = _scale;
            Vector3 pos = Vector3.zero;
            Vector3 scl = Vector3.one;
            switch (m.Kind)
            {
                case MonsterKind.Slime:
                case MonsterKind.KingSlime:
                {
                    float hop = speed > 0.1f ? Mathf.Abs(Mathf.Sin(_t * 7f)) * s * 0.5f : 0f;
                    float squash = windup ? 1f - 0.3f * w01 : 1f + 0.05f * Mathf.Sin(_t * 4f) - (hop < s * 0.05f && speed > 0.1f ? 0.12f : 0f);
                    pos.y = hop;
                    if (phase == MonsterPhase.Act || (phase == MonsterPhase.Recover && m.PhaseT < 0.15f)) pos.x = 0.35f;   // nhoài tới trước
                    scl = new Vector3(1f / Mathf.Sqrt(squash), squash, 1f / Mathf.Sqrt(squash));
                    break;
                }
                case MonsterKind.Bat:
                {
                    float flap = Mathf.Sin(_t * 22f) * 55f;
                    _wings[0].localRotation = Quaternion.Euler(-flap, 0f, 0f);
                    _wings[1].localRotation = Quaternion.Euler(flap, 0f, 0f);
                    if (_wingParts != null)   // cánh model: biên độ nhỏ hơn cho màng cánh khỏi méo, lệch xuống chút như đang vỗ thật
                    {
                        float f = Mathf.Sin(_t * 22f) * 40f - 8f;
                        TurnPart(_wingParts[0], Quaternion.Euler(-f, 0f, 0f));
                        TurnPart(_wingParts[1], Quaternion.Euler(f, 0f, 0f));
                    }
                    float fly = m.Def.Flying + Mathf.Sin(_t * 3f + m.Id) * 0.12f;
                    if (windup) fly += 0.35f * w01;   // vút lên lấy đà
                    if (phase == MonsterPhase.Act || (phase == MonsterPhase.Recover && m.PhaseT < 0.2f)) fly = 0.55f;   // bổ nhào
                    pos.y = fly;
                    break;
                }
                case MonsterKind.Mushroom:
                case MonsterKind.MushroomKing:
                {
                    float puff = windup ? 1f + 0.28f * w01 : (phase == MonsterPhase.Act ? 0.8f : 1f);
                    _cap.localScale = new Vector3(puff, 1f / puff, puff);
                    if (_capPart.T != null)   // mũ model: phồng dẹt theo trục đứng + lắc trễ nhịp sau thân
                    {
                        Vector3 k = Vector3.one * puff;
                        k[_capPart.Up] = 1f / puff;
                        _capPart.T.localScale = Vector3.Scale(_capPart.Scale, k);
                        float sway = Mathf.Sin(_t * 9f - 1.2f) * (speed > 0.1f ? 9f : 4f);
                        TurnPart(_capPart, Quaternion.Euler(sway, 0f, windup ? -6f * w01 : 0f));
                    }
                    _body.localRotation *= Quaternion.Euler(Mathf.Sin(_t * 9f) * (speed > 0.1f ? 7f : 2f), 0f, 0f);   // lạch bạch
                    break;
                }
                case MonsterKind.Boar:
                case MonsterKind.BoarChief:
                {
                    bool charging = phase == MonsterPhase.Act && m.Attack != null && m.Attack.Move == MonsterMove.Charge;
                    float run = charging ? 26f : speed > 0.1f ? 12f : 0f;
                    for (int i = 0; i < _legs.Length; i++)
                        _legs[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_t * run + (i % 2) * Mathf.PI) * (run > 0f ? 35f : 0f));
                    if (windup)   // cúi đầu cào đất, rung người
                    {
                        _legs[0].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_t * 30f) * 40f);
                        pos.x = Mathf.Sin(_t * 50f) * 0.03f;
                        _body.localRotation *= Quaternion.Euler(0f, 0f, -8f * w01);
                    }
                    if (charging) _body.localRotation *= Quaternion.Euler(0f, 0f, -10f);
                    if (_skin != null) BoarLife(speed, windup ? w01 : 0f, charging, dizzy);
                    _stars.gameObject.SetActive(dizzy);
                    _stars.localRotation = Quaternion.Euler(0f, _t * 300f, 0f);
                    break;
                }
                default:   // người đá: giơ 2 tay lên rồi đập xuống
                {
                    float raise = windup ? w01 : (phase == MonsterPhase.Act || (phase == MonsterPhase.Recover && m.PhaseT < 0.12f)) ? -0.25f : 0f;
                    float swing = Mathf.Sin(_t * 5f) * (speed > 0.1f ? 12f : 3f);
                    _arms[0].localRotation = Quaternion.Euler(-160f * raise + swing, 0f, 0f);
                    _arms[1].localRotation = Quaternion.Euler(-160f * raise - swing, 0f, 0f);
                    if (_armParts != null)   // tay model: giơ ra trước lên đầu (quanh trục ngang thân) rồi đập xuống, đi thì vung tay so le
                    {
                        float sw = Mathf.Sin(_t * 5f) * (speed > 0.1f ? 22f : 5f);
                        TurnPart(_armParts[0], Quaternion.Euler(0f, 0f, 120f * raise + sw));
                        TurnPart(_armParts[1], Quaternion.Euler(0f, 0f, 120f * raise - sw));
                    }
                    if (_skin != null) GolemLife(dt, speed, raise);
                    pos.y = Mathf.Abs(Mathf.Sin(_t * 5f)) * (speed > 0.1f ? 0.05f : 0f);
                    if (windup) _body.localRotation *= Quaternion.Euler(0f, 0f, 8f * w01);
                    Rolling(dt, phase == MonsterPhase.Act && m.Attack != null && m.Attack.Move == MonsterMove.Charge, speed, ref pos);
                    break;
                }
            }
            if (phase == MonsterPhase.Stunned && m.Kind != MonsterKind.Boar && m.Kind != MonsterKind.BoarChief)
                _body.localRotation *= Quaternion.Euler(Mathf.Sin(_t * 18f) * 8f, 0f, 0f);   // choáng: lắc lư
            if (phase == MonsterPhase.Act && m.Attack != null && m.Attack.Move == MonsterMove.Leap)   // nhảy đè: bay vồng lên rồi rơi xuống
            {
                float k = Mathf.Clamp01(m.LeapT / 0.42f);
                pos.y += Mathf.Sin(k * Mathf.PI) * (1.4f + s);
                scl = new Vector3(0.9f, 1.15f, 0.9f);
            }
            bool strike = phase == MonsterPhase.Act || (phase == MonsterPhase.Recover && m.PhaseT < 0.16f);
            if (m.Attack != null && m.Attack.Move == MonsterMove.Burst && (windup || strike))   // phá vây: thu người lại rung bần bật rồi bung ra
            {
                if (windup) pos.z += Mathf.Sin(_t * 70f) * 0.03f * s * w01;
                scl = windup ? new Vector3(1f + 0.14f * w01, 1f - 0.24f * w01, 1f + 0.14f * w01) : new Vector3(0.88f, 1.26f, 0.88f);
            }
            else if (m.Attack != null && m.Attack.Move == MonsterMove.Melee && (windup || strike) && m.Def.Flying <= 0f && m.Kind != MonsterKind.Slime && m.Kind != MonsterKind.KingSlime)
            {
                pos.x += windup ? -0.24f * s * w01 : 0.42f * s;   // tát / húc gần: lấy đà ra sau, vặn người rồi chồm tới
                _body.localRotation *= Quaternion.Euler(0f, windup ? -26f * w01 : 30f, windup ? 6f * w01 : -9f);
            }
            if (Hop >= 0f && !Resting)   // nhảy lùi lấy khoảng
            {
                float k = Mathf.Sin(Mathf.Clamp01(Hop) * Mathf.PI);
                pos.y += 0.55f * k;
                _body.localRotation *= Quaternion.Euler(0f, 0f, 15f * k);
            }
            if (m.StaggerLeft > 0f && !Resting)   // bị phá thế: sụp người xuống, lắc mạnh
            {
                scl = new Vector3(scl.x * 1.12f, scl.y * 0.82f, scl.z * 1.12f);
                _body.localRotation *= Quaternion.Euler(0f, 0f, Mathf.Sin(_t * 9f) * 10f);
            }
            if (m.RoarLeft > 0f && !Resting)   // trùm gầm sang giai đoạn 2: phình to rung
                scl *= 1f + 0.08f * Mathf.Abs(Mathf.Sin(_t * 22f));
            _body.localPosition = pos;
            _body.localScale = scl;

            // báo đòn: dấu ! nhấp nháy trên đầu (vùng đỏ dưới đất do HuntFx vẽ)
            _alert.gameObject.SetActive(windup);
            if (windup)
            {
                _alert.localScale = Vector3.one * ((Golden ? 1.55f : 1.15f) + 0.25f * Mathf.Abs(Mathf.Sin(_t * 14f)));
                MatColor.Set(_alertMat, Golden ? AlertGold : AlertRed);
            }

            // vạch máu: trùm luôn hiện (HUD có vạch to riêng), quái thường hiện 1 lúc sau khi trúng đòn
            _hpShow = Mathf.Max(0f, _hpShow - dt);
            bool showHp = _hpShow > 0f && !m.Def.Boss;
            _hpRoot.gameObject.SetActive(showHp);
            if (showHp)
            {
                _hpFill.localScale = new Vector3(Mathf.Max(0.001f, m.Hp01), 1f, 1f);
                _hpRoot.localPosition = new Vector3(0f, Height + 0.2f + pos.y, 0f);
                Camera cam = Camera.main;
                if (cam != null) _hpRoot.rotation = cam.transform.rotation;
            }

            // chớp trắng khi trúng; đỏ ửng khi trùm nổi giận
            _flash = Mathf.Max(0f, _flash - dt);
            float white = _flash > 0f ? 0.75f : 0f;
            float rage = m.Enraged ? 0.25f + 0.1f * Mathf.Sin(_t * 8f) : 0f;
            // pha lê xanh nhân với đỏ thì hóa xám: nổi giận ngả tím hồng
            Color angry = _m.Kind == MonsterKind.CrystalGolem ? new Color(1f, 0.42f, 1f) : new Color(1f, 0.25f, 0.2f);
            Color pop = MonsterModelCatalog.Tinted(_m.Kind) ? Color.white : new Color(1.25f, 1.25f, 1.25f);   // trùm giữ màu ảnh (vốn đã nhân trắng): phải sáng quá mức mới thấy chớp
            for (int i = 0; i < _mats.Count; i++)
            {
                Color c = Color.Lerp(_base[i], angry, rage) * Tint;
                MatColor.Set(_mats[i], Color.Lerp(c, pop, white));
                if (!_mats[i].HasProperty(FlashId)) continue;
                // da liền: chớp trắng, chỗ phát sáng (bờm lửa, tinh thể) và viền lông tắt theo khi là bóng đen của tầng khóa
                float lit = Mathf.Clamp01(Mathf.Max(Tint.r, Mathf.Max(Tint.g, Tint.b)));
                _mats[i].SetFloat(FlashId, 0.12f * Mathf.Clamp01(_flash / 0.12f));   // chớp nhẹ rồi tắt: bé cắn liên tục, chớp mạnh là trùm trắng xóa cả trận
                if (_skin == null)   // áo dung nham: lấy đà / nổi giận thì rực hơn
                {
                    _mats[i].SetFloat(EmberId, lit * (2.2f + 1.6f * w01 + 3f * rage));
                    continue;
                }
                _mats[i].SetFloat(GlowId, 2.2f * lit * (1f + rage));
                _mats[i].SetFloat(FuzzId, lit);
                _mats[i].SetFloat(PulseId, 0.7f);
            }
        }

        /// <summary>Heo da liền: thở, gật đầu, vẫy tai, ngoe nguẩy đuôi; lấy đà thì cúi gằm ngà xuống, choáng thì lắc đầu.</summary>
        private void BoarLife(float speed, float windup, bool charging, bool dizzy)
        {
            float run = charging ? 26f : 12f, nod = charging ? -14f : -20f * windup + Mathf.Sin(_t * (speed > 0.1f ? run : 1.9f)) * (speed > 0.1f ? 5f : 2.5f);
            float look = dizzy ? Mathf.Sin(_t * 7f) * 16f : windup > 0f || speed > 0.1f ? 0f : Mathf.Sin(_t * 0.7f + _m.Id) * 9f;
            _head.localRotation = Quaternion.Euler(dizzy ? Mathf.Sin(_t * 5f) * 12f : 0f, look, nod);
            float ear = charging ? 26f : Mathf.Max(0f, Mathf.Sin(_t * 2.3f + _m.Id)) * Mathf.Sin(_t * 17f) * 9f;   // chạy thì tai ép ra sau, đứng thì thỉnh thoảng phẩy tai
            _earL.localRotation = Quaternion.Euler(0f, 0f, ear);
            _earR.localRotation = Quaternion.Euler(0f, 0f, ear * 0.8f);
            _tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(_t * (speed > 0.1f ? 16f : 6f)) * 28f, charging ? -20f : 0f);
        }

        /// <summary>Người đá lăn (G75, chương 2 - 3): lao vệt đỏ thì gập người lăn tròn tới trước như tảng đá, dừng thì lăn nốt vòng cho đứng thẳng lại.</summary>
        private void Rolling(float dt, bool on, float speed, ref Vector3 pos)
        {
            float half = Height * 0.5f;
            if (on) _roll += dt * Mathf.Max(420f, speed / Mathf.Max(0.2f, half) * Mathf.Rad2Deg);
            else if (_roll > 0f)
            {
                _roll = Mathf.Repeat(_roll, 360f) + dt * 700f;
                if (_roll >= 360f) _roll = 0f;
            }
            if (_roll <= 0f) return;
            Quaternion turn = Quaternion.Euler(0f, 0f, -_roll);
            var mid = new Vector3(0f, half, 0f);   // lăn quanh giữa thân chứ không quanh bàn chân
            pos += mid - turn * mid;
            _body.localRotation = turn;
        }

        /// <summary>Người đá pha lê: 2 tay lơ lửng giơ qua đầu rồi đập xuống, mảnh vụn bay vòng (lấy đà thì quay nhanh), chân bước nhấc cao.</summary>
        private void GolemLife(float dt, float speed, float raise)
        {
            float step = Mathf.Sin(_t * 5f), sway = step * (speed > 0.1f ? 20f : 0f), hover = Mathf.Sin(_t * 1.8f) * 0.04f;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1f : -1f;
                _arms[i].localRotation = Quaternion.Euler(0f, 0f, 150f * raise + sway * side) * Quaternion.Euler(side * (3f + 2f * Mathf.Sin(_t * 1.8f + i)), 0f, 0f);
                Vector3 rest = _armRest[i];
                rest.y += hover + 0.03f * side * Mathf.Cos(_t * 1.3f);
                _arms[i].localPosition = rest;
                _legs[i].localRotation = Quaternion.Euler(0f, 0f, speed > 0.1f ? -side * step * 22f : 0f);
            }
            _head.localRotation = Quaternion.Euler(0f, raise > 0f ? 0f : Mathf.Sin(_t * 0.6f + _m.Id) * 10f, 10f * raise);
            _spin += dt * (raise > 0f ? 60f + 340f * raise : 38f);
            _orbit.localRotation = Quaternion.Euler(4f * Mathf.Sin(_t * 0.9f), _spin, 0f);
        }

        private void OnDestroy()
        {
            foreach (Material m in _mats)
                if (m != null) Destroy(m);
            if (_alertMat != null) Destroy(_alertMat);
            if (_skin == null) return;
            foreach (Material m in _skin.Owned)
                if (m != null) Destroy(m);
            foreach (Mesh m in _skin.Meshes)   // lưới tạo lúc chạy không tự mất theo GameObject
                if (m != null) Destroy(m);
        }
    }


}
