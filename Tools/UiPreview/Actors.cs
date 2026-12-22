using System.Collections.Generic;
using PawAI.Battle;
using PawAI.Garden.Scenery;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.Rendering;

// Thay các lớp Unity nặng (nhân vật, vật liệu vườn) bằng bản chỉ giữ thông tin để ghi cảnh: model FBX nạp lúc tô ảnh.
namespace PawAI.Garden.View
{
    public static class SceneryUnity
    {
        private static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
        public static bool ShadersReady => true;
        public static Texture Surface { get; } = new Texture { name = "SurfaceDetail" };
        public static Texture WaterNoise { get; } = new Texture { name = "WaterNoise" };
        public static Material CloudMat => One("Cloud", "PawAI/Sky");
        public static Material Mat(SceneryMat k) => One(k.ToString(), k == SceneryMat.Sky ? "PawAI/Sky" : k == SceneryMat.Water ? "PawAI/Water" : "PawAI/Scenery");
        private static Material One(string name, string shader) => Mats.TryGetValue(name, out Material m) ? m : Mats[name] = new Material(Shader.Find(shader)) { name = name };

        public static Mesh ToMesh(MeshData d, out Material[] mats)
        {
            if (!d.IsValid(out string why)) throw new System.Exception(d.Name + ": " + why);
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
}

namespace PawAI.Battle.View
{
    /// <summary>Nhân vật trong ảnh xem trước: đường dẫn model + bề cao thật; vị trí, hướng, cỡ, màu đọc từ cây vật thể.</summary>
    public sealed class ActorModel : MonoBehaviour
    {
        public string Path;
        public float Height, Yaw;
        public Color Tint = Color.white;
        public Color? Fur;
        public Renderer Skin;

        public static ActorModel Add(Transform parent, string path, float height, float yaw)
        {
            var go = new GameObject("Model");
            go.transform.SetParent(parent, false);
            var a = go.AddComponent<ActorModel>();
            a.Path = path;
            a.Height = height;
            a.Yaw = yaw;
            a.Skin = go.AddComponent<Renderer>();
            a.Skin.ActorHeight = height;
            a.Skin.sharedMaterial = new Material(Shader.Find("PawAI/PetFur"));
            return a;
        }
    }

    public sealed class FakeAvatar
    {
        public void PlayHop() { }
    }

    public sealed class HunterView : MonoBehaviour
    {
        public ActorModel Model;
        public FakeAvatar Avatar { get; } = new FakeAvatar();
        public Transform Body => transform;
        public void OnWin() { }

        public static HunterView Make(Transform parent, string model, float height, Color? fur)
        {
            var go = new GameObject("Hunter");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<HunterView>();
            v.Model = ActorModel.Add(go.transform, model, height, 0f);
            v.Model.Fur = fur;
            return v;
        }
    }

    public static class VillainLook
    {
        public static void Apply(HunterView v, bool boss)
        {
            v.Model.Skin.sharedMaterial.color = Color.Lerp(Color.white, new Color(0.22f, 0.12f, 0.3f), 0.5f);
            if (boss) v.transform.localScale = Vector3.one * 1.25f;
        }
    }

    public sealed class MonsterView : MonoBehaviour
    {
        public float Height { get; private set; }
        public Color Tint { get => _model.Tint; set => _model.Tint = value; }
        private ActorModel _model;
        private static readonly string[][] Body =
        {
            new[] { "#7DDB6B", "#9CC24D", "#6EC6FF", "#FF8C2E", "#C08CF2" }, new[] { "#7B5EA7", "#5B4636", "#8796B0", "#B8432E", "#E3A6F5" },
            new[] { "#D9443B", "#D9443B", "#4FB3A9", "#E36A2E", "#7FE3F0" }, new[] { "#8A5A3C", "#7A5236", "#6F6A7E", "#8A4B3A", "#5A4E7D" },
            new[] { "#9AA0A6", "#8C9A86", "#8C9A86", "#5C4A45", "#8E7BC0" },
        };

        public static MonsterView Create(Transform parent, HuntMonster m, int region)
        {
            var go = new GameObject("Monster");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<MonsterView>();
            v.Height = MonsterModelCatalog.Height(m.Kind, m.Size);
            v._model = ActorModel.Add(go.transform, MonsterModelCatalog.Path(m.Kind), v.Height, 0f);
            if (MonsterModelCatalog.Tinted(m.Kind)) v._model.Skin.sharedMaterial.color = Color.Lerp(PawAI.Core.Unity.Prim.Hex(Body[Mathf.Clamp((int)m.Kind, 0, 4)][region]), Color.white, 0.2f);
            return v;
        }

        public void Tick(float dt) { }
    }
}
