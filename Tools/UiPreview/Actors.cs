using System;
using System.Collections.Generic;
using System.IO;
using PawAI.Battle.View;
using PawAI.Core;
using PawAI.Garden.Scenery;
using PawAI.Pet;
using UnityEngine;

// Thay các lớp Unity nặng (nhân vật, vật liệu vườn) bằng bản chỉ giữ thông tin để ghi cảnh: model FBX nạp lúc tô ảnh.
namespace PawAI.Garden.View
{
    /// <summary>Giờ của vườn: bản xem thử không có trời, chỉ cần gọi được.</summary>
    public static class DayNightView
    {
        public static void FightHour(float hour) { }
    }

    /// <summary>Hình nộm tập đánh: bản xem thử không nạp model nên dùng khối dự phòng.</summary>
    public static class GardenBuilder
    {
    }

    public static class SceneryUnity
    {
        private static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
        public static bool ShadersReady => true;
        public static Texture Surface { get; } = new Texture { name = "SurfaceDetail" };
        public static Texture WaterNoise { get; } = new Texture { name = "WaterNoise" };
        public static Material CloudMat => One("Cloud", "PawAI/Sky");
        public static Material MountainMat => One("Mountains", "PawAI/Sky");

        public static GameObject Spawn(MeshData d, Transform parent, string name, UnityEngine.Rendering.ShadowCastingMode shadows = UnityEngine.Rendering.ShadowCastingMode.On)
        {
            if (d == null || d.IsEmpty) return null;
            var go = new GameObject(name ?? d.Name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = ToMesh(d, out Material[] mats);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = shadows;
            return go;
        }

        public static Transform SpawnSky(MeshData dome, MeshData clouds, MeshData mountains, Transform sky)
        {
            const UnityEngine.Rendering.ShadowCastingMode Off = UnityEngine.Rendering.ShadowCastingMode.Off;
            Spawn(dome, sky, "SkyDome", Off);
            GameObject c = Spawn(clouds, sky, "Clouds", Off);
            c.GetComponent<MeshRenderer>().sharedMaterials = new[] { CloudMat };
            Spawn(mountains, sky, "Mountains", Off).GetComponent<MeshRenderer>().sharedMaterials = new[] { MountainMat };
            return c.transform;
        }
        public static Material Mat(SceneryMat k) => One(k.ToString(), k == SceneryMat.Sky ? "PawAI/Sky" : k == SceneryMat.Water ? "PawAI/Water" : k == SceneryMat.Foliage ? "PawAI/Foliage" : k == SceneryMat.Grass ? "PawAI/Grass" : k == SceneryMat.Terrain ? "PawAI/Terrain" : "PawAI/Scenery");
        private static Material One(string name, string shader) => Mats.TryGetValue(name, out Material m) ? m : Mats[name] = new Material(Shader.Find(shader)) { name = name };

        public static Mesh ToMesh(MeshData d, out Material[] mats)
        {
            if (!d.IsValid(out string why)) throw new Exception(d.Name + ": " + why);
            var mesh = new Mesh { name = d.Name };
            for (int i = 0; i < d.VertexCount; i++)
            {
                mesh.Verts.Add(new Vector3(d.Pos[i].X, d.Pos[i].Y, d.Pos[i].Z));
                mesh.Normals.Add(new Vector3(d.Nrm[i].X, d.Nrm[i].Y, d.Nrm[i].Z));
                mesh.Cols.Add(new Color(d.Col[i].X, d.Col[i].Y, d.Col[i].Z, d.Col[i].W));
                mesh.Uv0.Add(new Vector2(d.Uv[i].X, d.Uv[i].Y));
                mesh.Uv1.Add(new Vector4(d.Extra[i].X, d.Extra[i].Y, d.Extra[i].Z, d.Extra[i].W));
            }
            var l = new List<Material>();
            for (int k = 0; k < d.Tris.Length; k++)
            {
                if (d.Tris[k].Count == 0) continue;
                mesh.Subs.Add(d.Tris[k]);
                l.Add(Mat((SceneryMat)k));
            }
            mats = l.ToArray();
            return mesh;
        }
    }

    /// <summary>Model ngoài của cây / đá: bản xem trước vẽ cây dựng bằng code hết.</summary>
    public static class SceneryModels
    {
        public static GameObject Pick(SceneryItem it) => null;
        public static Transform Place(SceneryItem it, GameObject prefab, Transform parent) => throw new NotSupportedException();
        public static int Batch(Transform root) => 0;
    }

    /// <summary>Bản giả: PetTalkView chỉ cần biết thân bé, đang ngủ, đang làm lễ.</summary>
    public sealed class PetController : UnityEngine.MonoBehaviour
    {
        public static bool UsePlaceholder => false;
        public PawAI.Pet.View.IPetAvatar Avatar => null;
        public bool IsSleeping => false;
        public bool InCeremony => false;
    }

    public static class FarmView
    {
        public static PawAI.Core.Unity.UiIcon CropIcon(PawAI.Core.CropKind k) =>
            k == PawAI.Core.CropKind.Carrot ? PawAI.Core.Unity.UiIcon.Carrot : k == PawAI.Core.CropKind.Blueberry ? PawAI.Core.Unity.UiIcon.Blueberry
            : k == PawAI.Core.CropKind.Pumpkin ? PawAI.Core.Unity.UiIcon.Pumpkin : PawAI.Core.Unity.UiIcon.Strawberry;
    }

    /// <summary>Thú ngồi xem: bản xem thử chỉ đặt model, không gập khớp.</summary>
    public sealed class CritterRig
    {
        public string Slot;
        public float Size;
        public static readonly CritterRig Duck = new CritterRig { Slot = "Critter_Duck", Size = 0.34f }, Duckling = new CritterRig { Slot = "Critter_Duckling", Size = 0.15f }, Rabbit = new CritterRig { Slot = "Critter_Rabbit", Size = 0.32f };
    }

    public sealed class GardenCritter
    {
        public Transform Root { get; private set; }
        public Transform Body { get; private set; }

        public static GardenCritter Create(CritterRig rig, Transform parent, string name, float lift, bool shadow)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            var body = new GameObject("Body").transform;
            body.SetParent(root, false);
            ActorModel.Add(body, "Garden/Models/" + rig.Slot, rig.Size);
            return new GardenCritter { Root = root, Body = body };
        }

        public void Bend(float a, float b, float c, float turn) { }
        public void Destroy() { }
    }

    /// <summary>Chữ 3D (số sát thương, "NÉ!"): cùng công thức cỡ như bản thật, ghi thành chữ trên lớp giao diện.</summary>
    public static class MemorialView
    {
        public static TextMesh Text3D(Transform parent, Vector3 localPos, string text, float height, Color color, FontStyle style)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = height * 0.16f;
            tm.color = color;
            return tm;
        }
    }
}

namespace PawAI.Core.Unity
{
    /// <summary>Model ngoài: file .fbx có trong Resources thì đặt 1 <see cref="ActorModel"/> (nạp lúc tô ảnh).</summary>
    public static class ModelMount
    {
        public static bool Has(string path) => path != null && File.Exists("Assets/PawAI/Resources/" + path + ".fbx");

        public static Transform Place(string path, Transform parent, Vector3 localPos, float height, float yaw, Quaternion turn, out Vector3 size)
        {
            size = Vector3.one * height;
            ActorModel a = ActorModel.Add(parent, path, height);
            a.transform.localPosition = localPos;
            a.transform.localRotation = turn * Quaternion.Euler(0f, yaw, 0f);
            return a.transform;
        }
    }

    public static class ModelTextures
    {
        public static Texture2D For(string file) => file != null && File.Exists("Assets/PawAI/Resources/ModelTextures/" + file + "_Albedo.jpg") ? new Texture2D(1, 1, TextureFormat.RGBA32, false) { name = file + "_Albedo" } : null;
    }

    public static class PropModels
    {
        public static Transform FindPart(Transform root, string name) => null;
        public static void Tint(GameObject go, Color c, float amount, float dark) { }
    }
}

namespace PawAI.Pet.View
{
    /// <summary>
    /// Thú trong ảnh xem trước. Có biến PET_MESH (thư mục lưới của Tools/PetPreview/dump.py): mèo THẬT — lông theo DNA, nắn hình, bộ chuyển động
    /// của game, bọc da theo xương. Không có: đúng model theo giai đoạn + hệ nhưng đứng yên 1 dáng.
    /// </summary>
    public sealed class SpeciesAvatar : MonoBehaviour, IPetAvatar
    {
        /// <summary>Dáng của bé người chơi trong ảnh (bé trong save giả luôn mới nở): đặt giai đoạn + hệ muốn xem.</summary>
        public static PetDna MineDna;
        public static GrowthLook MineLook;
        public static readonly string MeshDir = Environment.GetEnvironmentVariable("PET_MESH");

        private ActorModel _model;
        private PetDna _dna;
        private float _speed;
        private AvatarPose _pose;
        private Vector3? _lookAt;
        internal PetPreview.Film.Actor Live { get; private set; }
        public System.Collections.Generic.List<BodyTouch> Touches => Live?.Cm?.Touches;

        private static System.Numerics.Vector3 N(Vector3 v) => new System.Numerics.Vector3(v.x, v.y, v.z);
        private Vector3 BoneAt(string name, Vector3 otherwise)
        {
            if (Live == null) return transform.TransformPoint(otherwise);
            System.Numerics.Vector3 p = System.Numerics.Vector3.Transform(Live.Cm.Rig.WorldPos[Live.Cm.Rig[name]], MotionSkin.RootMatrix(Live.Cm));
            return transform.TransformPoint(new Vector3(p.X, p.Y, p.Z));
        }

        public Vector3 MouthPosition => BoneAt("socket_mouth", new Vector3(0f, 0.62f, 0.42f));
        public Vector3 HeadTop => BoneAt("socket_head_top", new Vector3(0f, 1.05f, 0.2f));
        public Transform Bone(string name) => null;
        public Transform HeadAnchor => transform;
        public float HeadRadius => 0.25f;
        public HeadWear Wear => null;

        /// <summary>2 mắt ở đâu trong thế giới (như SpeciesAvatar thật).</summary>
        public bool Eyes(out Vector3 left, out Vector3 right)
        {
            left = right = HeadTop;
            if (Live == null) return false;
            MorphAnchors.Eye[] e = Live.M.Anchors.Eyes;
            Vector3 At(int i)
            {
                // tâm mắt theo xương đầu: lệch so với đỉnh đầu lúc nghỉ, xoay theo đầu
                ModelPose.Copy(Live.Cm.Rig, Live.Shown, Live.Cm.NeckShareLeft);   // xương của khung hình này, không đợi tới lúc chụp
                int head = Live.Cm.Rig["head"];
                System.Numerics.Vector3 off = e[i].Center - Live.M.Bones["head"];
                System.Numerics.Matrix4x4 m = Live.Shown.SkinMatrices(MotionSkin.RootMatrix(Live.Cm))[Array.IndexOf(Live.M.Order, "head")];
                System.Numerics.Vector3 p = System.Numerics.Vector3.Transform(Live.D.Bones["head"] + off, m);
                return transform.TransformPoint(new Vector3(p.X, p.Y, p.Z));
            }
            left = At(0);
            right = At(1);
            return true;
        }

        public void Build(PetDna dna)
        {
            _dna = dna;
            _model = ActorModel.Add(transform, "Pets/Species/Cat_Baby", 0.7f);
            _model.Fur = DnaVisuals.Fur(dna);
        }

        public void SetGrowth(GrowthLook l)
        {
            if (MineDna != null && MineDna.Equals(_dna)) l = MineLook;
            AdultForm form = AdultForm.None;
            float best = 0.05f;
            foreach (AdultForm f in new[] { AdultForm.Fire, AdultForm.Water, AdultForm.Light, AdultForm.Steel, AdultForm.Shadow })
                if (l.Get(f) > best)
                {
                    best = l.Get(f);
                    form = f;
                }
            int stage = l.StageHint - 1;
            string species = Species.ToString(), el = "_" + (form == AdultForm.None ? "Fire" : form.ToString());
            string age = stage <= 0 ? "_Baby" : stage == 1 ? "_Child" : stage == 2 ? "_Teen" : l.Ultimate ? "_Ultimate" + el : "_Adult" + el;
            foreach (string n in new[] { species + age, "Cat" + age, stage <= 1 ? "Cat_Baby" : "Cat_Teen" })
            {
                if (!Core.Unity.ModelMount.Has("Pets/Species/" + n)) continue;
                _model.Path = "Pets/Species/" + n;
                break;
            }
            _model.Height = stage <= 0 ? 0.72f : stage == 1 ? 0.84f : stage == 2 ? 0.94f : 1.04f;
            _model.Skin.ActorHeight = _model.Height;
            _model.Fur = stage >= 3 ? (Color?)null : DnaVisuals.Fur(_dna);   // hình lớn mặc màu của hệ
            if (MeshDir == null || Live != null) return;
            var o = new Newtonsoft.Json.Linq.JObject
            {
                ["model"] = System.IO.Path.GetFileName(_model.Path), ["dna"] = Environment.GetEnvironmentVariable("PET_DNA") ?? DnaCodec.Encode(_dna), ["cute"] = l.Style.Cute, ["cool"] = l.Style.Cool,
            };
            if (stage == 1) o["child"] = 1;
            Live = PetPreview.Film.Cast(MeshDir, o);
            _model.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (Live == null) return;
            CreatureMotion cm = Live.Cm;
            float yaw = Mathf.Atan2(transform.forward.x, transform.forward.z) * Mathf.Rad2Deg;
            cm.Speed = _speed;
            cm.Sleep = _pose == AvatarPose.Sleep;
            if (_lookAt.HasValue) cm.LookAt = N(transform.InverseTransformPoint(_lookAt.Value));
            else cm.LookAt = null;
            cm.Place(N(transform.position), yaw);
            Vector4 w = Shader.GetGlobalVector("_PawAIWind");
            cm.Wind = new System.Numerics.Vector3(w.x, 0f, w.z) * (w.w * 2.5f);
            cm.Update(Time.deltaTime);
            Live.Pos = N(transform.position);
            Live.Yaw = yaw;
            PetPreview.Film.StepWhiskers(Live, Live.Pos, yaw, Time.deltaTime);
            Sway = Live.Sway.Step(Live.Pos + MotionMath.Rotate(MotionMath.Euler(0f, yaw, 0f), cm.RootPos), Time.deltaTime);
        }

        internal System.Numerics.Vector3 Sway;

        public void SetPose(AvatarPose pose)
        {
            _pose = pose;
            if (Live == null && pose == AvatarPose.Sleep) _model.transform.localRotation = Quaternion.Euler(0f, 0f, 78f);
        }
        public void SetMoveSpeed(float metersPerSecond) => _speed = metersPerSecond;
        public void PlayHop() => Live?.Cm.PlayHop();
        public void PlayLeap(float seconds) => Live?.Cm.PlayLeap(seconds);
        public void PlayEat() { }
        public void PlayBathe() { }
        public void PlayRefuse() { }
        public void PlayCry() => Live?.Cm.PlayCry();
        public void PlayYawn() { }
        public void PlayEmote(PetEmote emote) => Live?.Cm.PlayEmote(emote);
        public void PlayEmote(PetEmote emote, float seconds) => Live?.Cm.PlayEmote(emote, seconds);
        public void PlayTrain(float seconds) { }
        public void PlayTrick(TrickKind kind) { }
        public void SetPetted(float amount) { }
        public void SetPerch(Vector3 localOffset) { }
        public void SetWater(bool bathing, float submerged, float swim) { }
        public void SetLook(AvatarLook look) { }
        public void LookAt(Vector3? worldPoint) => _lookAt = worldPoint;
        public Species Species => (Species)_dna.Species;
        public static Pet.AttackMotion MotionOf(params object[] a) => default;
        public void PlayAttack(Pet.AttackMotion motion, float windup, float hold = 0f) => Live?.Cm.PlayAttack(motion, windup, hold);
        public void CancelAttack() => Live?.Cm.CancelAttack();
        public void SetGuard(float amount) => Live?.Cm.SetGuard(amount);
        public void SetStatusTint(params object[] a) { }
    }

    /// <summary>Kết quả dựng thân da liền (SculptModel thật ghi vào đây).</summary>
    public static class SpeciesModel
    {
        public sealed class Built
        {
            public Transform Root;
            public bool External;
            public readonly Dictionary<string, Transform> Bones = new Dictionary<string, Transform>();
            public readonly List<Material> Tint = new List<Material>(), Owned = new List<Material>(), Eyes = new List<Material>();
            public readonly List<Color> TintBase = new List<Color>(), EyeBase = new List<Color>();
            public readonly List<Mesh> Meshes = new List<Mesh>();
            public float HeadRadius = 0.2f, LegTop = -1f;
            public Vector3 HeadCenter;
            public Transform Bone(string name) => name != null && Bones.TryGetValue(name, out Transform t) ? t : null;
        }
    }

    public static class PetAvatarFactory
    {
        public static IPetAvatar Create(GameObject host, PetDna dna, bool forcePlaceholder = false)
        {
            var a = host.AddComponent<SpeciesAvatar>();
            a.Build(dna);
            return a;
        }
    }

    public static class AccessoryView { public static Transform Attach(IPetAvatar avatar, AccessoryKind kind) => null; }

    public sealed class PetMoodFx : MonoBehaviour
    {
        public void Init(IPetAvatar avatar) { }
        public void Hearts(int n) { }
    }
}

namespace PawAI.Battle.View
{
    /// <summary>Giáp bám theo xương của model thật: không có ở đây.</summary>
    public sealed class SpeciesArmor : MonoBehaviour
    {
        public int Count => 0;
        public float Shown => 0f;
        public static SpeciesArmor Attach(Pet.View.SpeciesAvatar avatar, BattleKit kit) => null;
        public Vector3 PieceAt(int i) => default;
        public Vector3 RandomPiece() => default;
        public void Pop() { }
        public void SetTarget(float k) { }
    }

    /// <summary>Nhân vật trong ảnh xem trước: đường dẫn model + bề cao thật; vị trí, hướng, cỡ, màu đọc từ cây vật thể.</summary>
    public sealed class ActorModel : MonoBehaviour
    {
        public string Path;
        public float Height;
        public Color? Fur;
        public SkinnedMeshRenderer Skin;

        public static ActorModel Add(Transform parent, string path, float height)
        {
            var go = new GameObject("Model");
            go.transform.SetParent(parent, false);
            var a = go.AddComponent<ActorModel>();
            a.Path = path;
            a.Height = height;
            a.Skin = go.AddComponent<SkinnedMeshRenderer>();
            a.Skin.ActorHeight = height;
            a.Skin.Actor = a;
            a.Skin.sharedMaterial = new Material(Shader.Find("PawAI/PetFur"));
            return a;
        }

        // ---- lưới + xương của model thật (Tools/TowerPreview/rig.js đọc FBX ra; biến PET_RIGS = thư mục đó): gai bóng đo lưng từ đây
        private static readonly Dictionary<string, Newtonsoft.Json.Linq.JObject> Files = new Dictionary<string, Newtonsoft.Json.Linq.JObject>();
        private string _key;
        private Mesh _rig;
        private Transform[] _bones;

        public Mesh Rig()
        {
            string key = Path + "|" + Height;
            if (_key == key) return _rig;
            _key = key;
            _rig = null;
            _bones = null;
            string name = System.IO.Path.GetFileName(Path);
            if (!Files.TryGetValue(name, out Newtonsoft.Json.Linq.JObject j))
            {
                string file = System.IO.Path.Combine(Environment.GetEnvironmentVariable("PET_RIGS") ?? "", name + ".json");
                Files[name] = j = File.Exists(file) ? Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(file)) : null;
                if (j == null) Debug.LogWarning("chưa có khung của " + name + " (Tools/TowerPreview/rig.js, PET_RIGS): không có gai bóng");
            }
            if (j == null) return null;
            float[] v = j["verts"].ToObject<float[]>();
            int[] b = j["bone"].ToObject<int[]>();
            _rig = new Mesh { name = name, boneWeights = new BoneWeight[b.Length] };
            for (int i = 0; i < b.Length; i++)
            {
                _rig.Verts.Add(new Vector3(v[i * 3], v[i * 3 + 1], v[i * 3 + 2]) * Height);
                _rig.boneWeights[i] = new BoneWeight { boneIndex0 = Math.Max(0, b[i]), weight0 = 1f };
            }
            var list = new List<Transform>();
            foreach (Newtonsoft.Json.Linq.JToken t in j["bones"])
            {
                float[] at = t["pos"].ToObject<float[]>();
                list.Add(Core.Unity.Prim.Group(transform, (string)t["name"], new Vector3(at[0], at[1], at[2]) * Height));
            }
            _bones = list.ToArray();
            return _rig;
        }

        public Transform[] Bones() => Rig() is null ? null : _bones;
    }
}
