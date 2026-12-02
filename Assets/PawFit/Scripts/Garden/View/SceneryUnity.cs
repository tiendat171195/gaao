using System.Collections.Generic;
using PawFit.Garden.Scenery;
using UnityEngine;
using UnityEngine.Rendering;
using NVec2 = System.Numerics.Vector2;
using NVec3 = System.Numerics.Vector3;
using NVec4 = System.Numerics.Vector4;

namespace PawFit.Garden.View
{
    /// <summary>
    /// Cầu nối SceneryKit (C# thuần) → Unity (Phase 21): MeshData → Mesh (mỗi vật liệu 1 phần lưới), TexData → Texture2D,
    /// vật liệu dùng chung cho cả vườn (PawFit/Terrain, Scenery, Foliage, Grass, Water, Sky trong Resources/Shaders).
    /// Ảnh đẹp hơn do bạn làm: đặt Resources/Garden/Textures/&lt;Tên&gt;.png (LeafAtlas, GroundDetail, SurfaceDetail, Cloud) → game dùng ảnh đó.
    /// </summary>
    public static class SceneryUnity
    {
        private static readonly Dictionary<SceneryMat, Material> Mats = new Dictionary<SceneryMat, Material>();
        private static Material _clouds;
        private static Texture2D _leaf, _ground, _surface, _cloud;

        /// <summary>Đủ shader cảnh vật không (thiếu / lỗi biên dịch → GardenBuilder dùng lại vườn khối cũ cho khỏi hồng tím).</summary>
        public static bool ShadersReady
        {
            get
            {
                foreach (string n in new[] { "PawFit/Terrain", "PawFit/Scenery", "PawFit/Foliage", "PawFit/Grass", "PawFit/Water", "PawFit/Sky" })
                {
                    Shader s = Shader.Find(n);
                    if (s == null || !s.isSupported)
                    {
                        Debug.LogWarning("[PawFit] Thiếu shader cảnh vật " + n + " — vườn dùng kiểu khối cũ. Gửi tôi dòng lỗi shader trong Console.");
                        return false;
                    }
                }
                return true;
            }
        }

        /// <summary>Đặt sẵn các ảnh dựng bằng code (dựng ở luồng phụ để vào vườn nhanh hơn). null = tự dựng khi cần.</summary>
        public static void UseTextures(TexData leaf, TexData ground, TexData surface, TexData cloud)
        {
            if (_leaf == null && leaf != null) _leaf = Slot("LeafAtlas") ?? ToTexture(leaf, true, TextureWrapMode.Clamp);
            if (_ground == null && ground != null) _ground = Slot("GroundDetail") ?? ToTexture(ground, true, TextureWrapMode.Repeat);
            if (_surface == null && surface != null) _surface = Slot("SurfaceDetail") ?? ToTexture(surface, true, TextureWrapMode.Repeat);
            if (_cloud == null && cloud != null) _cloud = Slot("Cloud") ?? ToTexture(cloud, true, TextureWrapMode.Clamp);
        }

        private static Texture2D Slot(string name)
        {
            if (!SceneryModels.Enabled) return null;
            var t = Resources.Load<Texture2D>("Garden/Textures/" + name);
            if (t != null) Debug.Log("[PawFit] Dùng ảnh ngoài Garden/Textures/" + name);
            return t;
        }

        public static Texture2D Leaf => _leaf ?? (_leaf = Slot("LeafAtlas") ?? ToTexture(TextureGen.LeafAtlas(), true, TextureWrapMode.Clamp));
        public static Texture2D Ground => _ground ?? (_ground = Slot("GroundDetail") ?? ToTexture(TextureGen.GroundDetail(), true, TextureWrapMode.Repeat));
        public static Texture2D Surface => _surface ?? (_surface = Slot("SurfaceDetail") ?? ToTexture(TextureGen.SurfaceDetail(), true, TextureWrapMode.Repeat));
        public static Texture2D CloudTex => _cloud ?? (_cloud = Slot("Cloud") ?? ToTexture(TextureGen.Cloud(), true, TextureWrapMode.Clamp));

        public static Texture2D ToTexture(TexData d, bool mips, TextureWrapMode wrap)
        {
            var t = new Texture2D(d.Width, d.Height, TextureFormat.RGBA32, mips) { name = d.Name, wrapMode = wrap, filterMode = FilterMode.Trilinear, anisoLevel = 2 };
            var px = new Color32[d.Width * d.Height];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(d.Rgba[i * 4], d.Rgba[i * 4 + 1], d.Rgba[i * 4 + 2], d.Rgba[i * 4 + 3]);
            t.SetPixels32(px);
            t.Apply(mips, true);
            return t;
        }

        /// <summary>Vật liệu dùng chung của 1 loại (dựng 1 lần cho cả vườn).</summary>
        public static Material Mat(SceneryMat kind)
        {
            if (Mats.TryGetValue(kind, out Material m) && m != null) return m;
            switch (kind)
            {
                case SceneryMat.Terrain:
                    m = new Material(Shader.Find("PawFit/Terrain")) { name = "Garden_Terrain" };
                    m.SetTexture("_GroundTex", Ground);
                    break;
                case SceneryMat.Solid:
                case SceneryMat.Glow:
                    m = new Material(Shader.Find("PawFit/Scenery")) { name = "Garden_" + kind };
                    m.SetTexture("_DetailTex", Surface);
                    m.SetFloat("_GlowMode", kind == SceneryMat.Glow ? 1f : 0f);
                    break;
                case SceneryMat.Foliage:
                    m = new Material(Shader.Find("PawFit/Foliage")) { name = "Garden_Foliage" };
                    m.SetTexture("_LeafTex", Leaf);
                    break;
                case SceneryMat.Grass:
                    m = new Material(Shader.Find("PawFit/Grass")) { name = "Garden_Grass" };
                    break;
                case SceneryMat.Water:
                    m = new Material(Shader.Find("PawFit/Water")) { name = "Garden_Water" };
                    m.SetTexture("_NoiseTex", Ground);
                    break;
                default:
                    m = new Material(Shader.Find("PawFit/Sky")) { name = "Garden_Sky" };
                    m.SetTexture("_CloudTex", CloudTex);
                    break;
            }
            Mats[kind] = m;
            return m;
        }

        /// <summary>Mây vẽ sau vòm trời (cùng shader Sky, hàng đợi vẽ sau 1 bậc).</summary>
        public static Material CloudMat
        {
            get
            {
                if (_clouds != null) return _clouds;
                _clouds = new Material(Mat(SceneryMat.Sky)) { name = "Garden_Clouds", renderQueue = 1001 };
                return _clouds;
            }
        }

        /// <summary>
        /// MeshData → Mesh: vị trí, pháp tuyến, màu đỉnh, UV0, UV1 (4 số), mỗi vật liệu có tam giác thành 1 phần lưới.
        /// `mats` = vật liệu theo đúng thứ tự phần lưới.
        /// </summary>
        public static Mesh ToMesh(MeshData d, out Material[] mats)
        {
            int n = d.VertexCount;
            var pos = new List<Vector3>(n);
            var nrm = new List<Vector3>(n);
            var col = new List<Color>(n);
            var uv0 = new List<Vector2>(n);
            var uv1 = new List<Vector4>(n);
            for (int i = 0; i < n; i++)
            {
                NVec3 p = d.Pos[i], q = d.Nrm[i];
                NVec4 c = d.Col[i], e = d.Extra[i];
                NVec2 u = d.Uv[i];
                pos.Add(new Vector3(p.X, p.Y, p.Z));
                nrm.Add(new Vector3(q.X, q.Y, q.Z));
                col.Add(new Color(c.X, c.Y, c.Z, c.W));
                uv0.Add(new Vector2(u.X, u.Y));
                uv1.Add(new Vector4(e.X, e.Y, e.Z, e.W));
            }
            var mesh = new Mesh { name = d.Name ?? "Scenery" };
            if (n > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(pos);
            mesh.SetNormals(nrm);
            mesh.SetColors(col);
            mesh.SetUVs(0, uv0);
            mesh.SetUVs(1, uv1);
            var used = new List<Material>();
            int sub = 0;
            for (int k = 0; k < d.Tris.Length; k++)
                if (d.Tris[k].Count > 0) sub++;
            mesh.subMeshCount = Mathf.Max(1, sub);
            sub = 0;
            for (int k = 0; k < d.Tris.Length; k++)
            {
                if (d.Tris[k].Count == 0) continue;
                mesh.SetTriangles(d.Tris[k], sub++);
                used.Add(Mat((SceneryMat)k));
            }
            mesh.RecalculateBounds();
            mats = used.ToArray();
            return mesh;
        }

        /// <summary>Lưới chỉ có vị trí + tam giác (collider, nguồn NavMesh).</summary>
        public static Mesh ToCollisionMesh(MeshData d)
        {
            var pos = new List<Vector3>(d.VertexCount);
            foreach (NVec3 p in d.Pos) pos.Add(new Vector3(p.X, p.Y, p.Z));
            var tris = new List<int>();
            foreach (List<int> t in d.Tris) tris.AddRange(t);
            var mesh = new Mesh { name = (d.Name ?? "Collider") + "_col" };
            if (d.VertexCount > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(pos);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Tạo GameObject vẽ lưới (MeshFilter + MeshRenderer).</summary>
        public static GameObject Spawn(MeshData d, Transform parent, string name, ShadowCastingMode shadows = ShadowCastingMode.On)
        {
            if (d == null || d.IsEmpty) return null;
            Mesh mesh = ToMesh(d, out Material[] mats);
            var go = new GameObject(name ?? d.Name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = shadows;
            r.receiveShadows = true;
            return go;
        }
    }

    /// <summary>
    /// Ô model ngoài cho cảnh vật (Phase 21): có file Resources/Garden/Models/&lt;Slot&gt; (FBX / prefab: Tree_Oak, Rock_Medium, House_FoodHut,
    /// Bush_Flower, Flower_Daisy, Fence_Post...) thì game đặt model đó thay cho bản dựng bằng code — cỡ, gốc, trục theo Docs/GARDEN_SPEC.md.
    /// Bảng DEV ▸ Cảnh vật tắt được để so với bản dựng bằng code.
    /// </summary>
    public static class SceneryModels
    {
        /// <summary>Dùng model / ảnh ngoài nếu có (DEV tắt được). Đổi xong phải vào lại vườn.</summary>
        public static bool Enabled { get; set; } = true;

        private static readonly Dictionary<string, GameObject> Cache = new Dictionary<string, GameObject>();

        public static GameObject Prefab(string slot)
        {
            if (!Enabled || string.IsNullOrEmpty(slot)) return null;
            if (Cache.TryGetValue(slot, out GameObject p)) return p;
            p = Resources.Load<GameObject>("Garden/Models/" + slot);
            Cache[slot] = p;
            if (p != null) Debug.Log("[PawFit] Cảnh vật dùng model ngoài Garden/Models/" + slot);
            return p;
        }

        public static void ClearCache() => Cache.Clear();

        /// <summary>
        /// Cỡ chuẩn của model ngoài theo ô (m) — model làm đúng cỡ này thì đặt với tỉ lệ 1 (Docs/GARDEN_SPEC.md):
        /// đá theo bề ngang, bụi theo bán kính, cây theo hệ số cỡ của bố trí (1 = cây cỡ chuẩn).
        /// </summary>
        public static float ScaleFor(SceneryItem it)
        {
            switch (it.Kind)
            {
                case PropKind.Rock:
                    float w = Mathf.Max(it.Size.X, it.Size.Z);
                    return w / (it.Slot == "Rock_Small" ? 0.3f : it.Slot == "Rock_Large" ? 1.0f : 0.6f);
                case PropKind.Bush: return it.Scale / 0.5f;
                case PropKind.SteppingStone: return it.Scale / 0.36f;
                case PropKind.LilyPad: return it.Scale / 0.2f;
                default: return it.Scale;
            }
        }
    }
}
