using System.Collections.Generic;
using PawAI.Garden.Scenery;
using UnityEngine;
using UnityEngine.Rendering;
using NVec2 = System.Numerics.Vector2;
using NVec3 = System.Numerics.Vector3;
using NVec4 = System.Numerics.Vector4;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Cầu nối SceneryKit (C# thuần) → Unity (Phase 21): MeshData → Mesh (mỗi vật liệu 1 phần lưới), TexData → Texture2D,
    /// vật liệu dùng chung cho cả vườn (PawAI/Terrain, Scenery, Foliage, Grass, Water, Sky trong Resources/Shaders).
    /// Ảnh vân nằm ở Resources/Garden/Textures: Ground_Grass / Dirt / Pebble / Rock (mặt đất), FoliageAtlas (lá + hoa), SurfaceDetail (vân gỗ, đá, vữa).
    /// 3 ảnh sau không có file thì dựng bằng code.
    /// </summary>
    public static class SceneryUnity
    {
        private static readonly Dictionary<SceneryMat, Material> Mats = new Dictionary<SceneryMat, Material>();
        private static Material _clouds, _mountains, _puddle;
        private static Texture2D _leaf, _wild, _surface, _cloud, _water, _caustics;

        /// <summary>Màu đỉnh theo đúng không gian màu của dự án (xem <see cref="Pal"/>) — phải đặt trước khi bất kỳ bảng màu cảnh vật nào được dùng.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void UseProjectColorSpace() => Pal.Linear = QualitySettings.activeColorSpace == ColorSpace.Linear;

        /// <summary>Đủ shader cảnh vật không (thiếu / lỗi biên dịch → GardenBuilder dùng lại vườn khối cũ cho khỏi hồng tím).</summary>
        public static bool ShadersReady
        {
            get
            {
                foreach (string n in new[] { "PawAI/Terrain", "PawAI/Scenery", "PawAI/Foliage", "PawAI/Grass", "PawAI/Water", "PawAI/Sky" })
                {
                    Shader s = Shader.Find(n);
                    if (s == null || !s.isSupported)
                    {
                        Debug.LogWarning("[PawAI] Thiếu shader cảnh vật " + n + " — vườn dùng kiểu khối cũ. Gửi tôi dòng lỗi shader trong Console.");
                        return false;
                    }
                }
                return true;
            }
        }

        /// <summary>Đặt sẵn các ảnh dựng bằng code (dựng ở luồng phụ để vào vườn nhanh hơn). null = tự dựng khi cần.</summary>
        public static void UseTextures(TexData cloud, TexData water)
        {
            if (_water == null && water != null) _water = Slot("WaterNoise") ?? ToTexture(water, true, TextureWrapMode.Repeat);
            if (_cloud == null && cloud != null) _cloud = Slot("Cloud") ?? ToTexture(cloud, true, TextureWrapMode.Clamp);
        }

        private static Texture2D Slot(string name)
        {
            if (!SceneryModels.Enabled) return null;
            var t = Resources.Load<Texture2D>("Garden/Textures/" + name);
            if (t != null) Debug.Log("[PawAI] Dùng ảnh ngoài Garden/Textures/" + name);
            return t;
        }

        /// <summary>Ảnh lá + hoa thật (ô xem <see cref="LeafCell"/>). Thiếu file thì thẻ lá thành ô vuông xanh: thấy ngay là thiếu ảnh.</summary>
        public static Texture2D Leaf => _leaf ?? (_leaf = Resources.Load<Texture2D>("Garden/Textures/FoliageAtlas") ?? Flat("FoliageAtlas", new Color(0.36f, 0.48f, 0.24f, 1f)));

        /// <summary>Ảnh cây cỏ hoang của tuyến đi dạo (ô xem <see cref="WildCell"/>): chỉ nạp khi có cảnh dùng tới.</summary>
        public static Texture2D WildLeaf => _wild ?? (_wild = Resources.Load<Texture2D>("Garden/Textures/FoliageWild") ?? Flat("FoliageWild", new Color(0.36f, 0.48f, 0.24f, 1f)));

        /// <summary>Vân bề mặt (dữ liệu, không phải màu): R vữa, G vỏ cây, B đá, A thớ gỗ.</summary>
        public static Texture2D Surface => _surface ?? (_surface = Resources.Load<Texture2D>("Garden/Textures/SurfaceDetail") ?? Flat("SurfaceDetail", new Color(0.6f, 0.6f, 0.6f, 0.6f)));
        /// <summary>Vân nắng dưới đáy nước (tính bằng khúc xạ thật, Tools/Blender/garden_textures.py caustics).</summary>
        public static Texture2D Caustics => _caustics ?? (_caustics = Resources.Load<Texture2D>("Garden/Textures/Caustics") ?? Flat("Caustics", Color.black));

        public static Texture2D WaterNoise => _water ?? (_water = Slot("WaterNoise") ?? ToTexture(TextureGen.WaterNoise(), true, TextureWrapMode.Repeat));
        public static Texture2D CloudTex => _cloud ?? (_cloud = Slot("Cloud") ?? ToTexture(TextureGen.Cloud(), true, TextureWrapMode.Clamp));

        /// <summary>Ảnh vân 1 lớp mặt đất (alpha = độ cao). Thiếu file thì trả ảnh phẳng cùng màu trung bình: đất vẫn đúng màu, chỉ mất vân.</summary>
        private static Texture2D GroundLayer(string name, NVec4 mean)
        {
            var t = Resources.Load<Texture2D>("Garden/Textures/" + name);
            if (t != null) return t;
            Color c = new Color(mean.X, mean.Y, mean.Z, 0.5f).gamma;
            c.a = 0.5f;
            return Flat(name, c);
        }

        /// <summary>Ảnh 1 màu thay cho file bị thiếu trong Resources/Garden/Textures (có dòng cảnh báo trong Console).</summary>
        private static Texture2D Flat(string name, Color c)
        {
            Debug.LogWarning("[PawAI] Thiếu ảnh Resources/Garden/Textures/" + name + ".png — tạm dùng màu phẳng, cảnh vườn sẽ mất vân.");
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = c;
            var t = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Repeat };
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        /// <summary>`data` = ảnh chứa số đo (độ cao, vùng...), không phải màu: Unity không đổi sang tuyến tính khi đọc.</summary>
        public static Texture2D ToTexture(TexData d, bool mips, TextureWrapMode wrap, bool data = false)
        {
            var t = new Texture2D(d.Width, d.Height, TextureFormat.RGBA32, mips, data) { name = d.Name, wrapMode = wrap, filterMode = FilterMode.Trilinear, anisoLevel = 2 };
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
                    m = new Material(Shader.Find("PawAI/Terrain")) { name = "Garden_Terrain" };
                    m.SetTexture("_GrassTex", GroundLayer("Ground_Grass", GroundTex.GrassMean));
                    m.SetTexture("_DirtTex", GroundLayer("Ground_Dirt", GroundTex.DirtMean));
                    m.SetTexture("_PebbleTex", GroundLayer("Ground_Pebble", GroundTex.PebbleMean));
                    m.SetTexture("_RockTex", GroundLayer("Ground_Rock", GroundTex.RockMean));
                    m.SetTexture("_CausticTex", Caustics);
                    m.SetVector("_GrassMean", new Vector4(GroundTex.GrassMean.X, GroundTex.GrassMean.Y, GroundTex.GrassMean.Z, 0f));
                    break;
                case SceneryMat.Solid:
                case SceneryMat.Glow:
                    m = new Material(Shader.Find("PawAI/Scenery")) { name = "Garden_" + kind };
                    m.SetTexture("_DetailTex", Surface);
                    m.SetFloat("_GlowMode", kind == SceneryMat.Glow ? 1f : 0f);
                    break;
                case SceneryMat.Foliage:
                case SceneryMat.Wild:
                    m = new Material(Shader.Find("PawAI/Foliage")) { name = "Garden_" + kind };
                    m.SetTexture("_LeafTex", kind == SceneryMat.Wild ? WildLeaf : Leaf);
                    m.SetFloat("_Blossom", kind == SceneryMat.Wild ? -1f : 1f);   // mùa xuân: bảng lá vườn trổ hoa, bảng lá rừng thì phong ra lá non
                    break;
                case SceneryMat.Grass:
                    m = new Material(Shader.Find("PawAI/Grass")) { name = "Garden_Grass" };
                    break;
                case SceneryMat.Water:
                    m = new Material(Shader.Find("PawAI/Water")) { name = "Garden_Water" };
                    m.SetTexture("_NoiseTex", WaterNoise);   // 16/12: vân nước riêng (gợn mịn + ô bọt) — suối mới thấy chảy
                    break;
                default:
                    m = new Material(Shader.Find("PawAI/Sky")) { name = "Garden_Sky" };
                    m.SetTexture("_CloudTex", CloudTex);
                    m.SetTexture("_NoiseTex", WaterNoise);   // bụi ngân hà, vệt xám trên trăng
                    break;
            }
            Mats[kind] = m;
            return m;
        }

        /// <summary>
        /// Sao, ngân hà, trăng trên vòm trời (PawAI/Sky) theo độ tối `night` 0..1. Ban đêm đèn nắng chính là ánh trăng nên trăng nằm phía ánh sáng tới,
        /// hạ thấp xuống ~16° cho máy quay sau lưng bé thấy được (khung hình chỉ tới ~23° trên chân trời). Mây, mưa che bớt: shader tự đọc _PawAIWeather.
        /// </summary>
        public static void NightSky(float night, Light sun)
        {
            float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.85f, night));
            Vector3 src = sun != null ? -sun.transform.forward : Vector3.down;
            var flat = new Vector3(src.x, 0f, src.z);
            if (flat.sqrMagnitude < 1e-4f) flat = Vector3.forward;
            Vector3 moon = (flat.normalized * 0.96f + Vector3.up * 0.28f).normalized;
            Shader.SetGlobalVector("_PawAIStars", new Vector4(k, 0f, 0f, 0f));
            Shader.SetGlobalVector("_PawAIMoon", new Vector4(moon.x, moon.y, moon.z, src.y > 0.12f ? k : 0f));
        }

        /// <summary>Vũng nước mưa: nước của ao nhưng đáy là đất nâu, mặt lặng và soi trời rõ (vũng nông không có màu xanh ngọc).</summary>
        public static Material PuddleMat
        {
            get
            {
                if (_puddle != null) return _puddle;
                _puddle = new Material(Mat(SceneryMat.Water)) { name = "Garden_Puddle" };
                _puddle.SetColor("_ShallowColor", new Color(0.36f, 0.32f, 0.27f));
                _puddle.SetColor("_DeepColor", new Color(0.24f, 0.22f, 0.2f));
                _puddle.SetFloat("_WaveStrength", 0.22f);
                _puddle.SetFloat("_Mirror", 0.55f);
                return _puddle;
            }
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

        /// <summary>Núi xa vẽ sau mây (mây nằm sau núi).</summary>
        public static Material MountainMat
        {
            get
            {
                if (_mountains != null) return _mountains;
                _mountains = new Material(Mat(SceneryMat.Sky)) { name = "Garden_Mountains", renderQueue = 1002 };
                return _mountains;
            }
        }

        /// <summary>Vòm trời + mây + núi xa thành 3 con của `sky`, đúng thứ tự vẽ (trời → mây → núi), không nhận bóng. Trả về mây để cho trôi (null = không có mây).</summary>
        public static Transform SpawnSky(MeshData dome, MeshData clouds, MeshData mountains, Transform sky)
        {
            GameObject Layer(MeshData d, string name, Material mat)
            {
                GameObject go = Spawn(d, sky, name, ShadowCastingMode.Off);
                if (go == null) return null;
                var r = go.GetComponent<MeshRenderer>();
                if (mat != null) r.sharedMaterials = new[] { mat };
                r.receiveShadows = false;
                return go;
            }
            Layer(dome, "SkyDome", null);
            GameObject cloud = Layer(clouds, "Clouds", CloudMat);
            Layer(mountains, "Mountains", MountainMat);
            return cloud != null ? cloud.transform : null;
        }

        /// <summary>
        /// MeshData → Mesh: vị trí, pháp tuyến, màu đỉnh, UV0, UV1 (4 số), mỗi vật liệu có tam giác thành 1 phần lưới.
        /// `mats` = vật liệu theo đúng thứ tự phần lưới.
        /// </summary>
        public static Mesh ToMesh(MeshData d, out Material[] mats)
        {
            int n = d.VertexCount;
            ClearScratch(n);
            for (int i = 0; i < n; i++)
            {
                NVec3 p = d.Pos[i], q = d.Nrm[i];
                NVec4 c = d.Col[i], e = d.Extra[i];
                NVec2 u = d.Uv[i];
                TmpPos.Add(new Vector3(p.X, p.Y, p.Z));
                TmpNrm.Add(new Vector3(q.X, q.Y, q.Z));
                TmpCol.Add(new Color(c.X, c.Y, c.Z, c.W));
                TmpUv0.Add(new Vector2(u.X, u.Y));
                TmpUv1.Add(new Vector4(e.X, e.Y, e.Z, e.W));
            }
            var mesh = new Mesh { name = d.Name ?? "Scenery" };
            if (n > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(TmpPos);
            mesh.SetNormals(TmpNrm);
            mesh.SetColors(TmpCol);
            mesh.SetUVs(0, TmpUv0);
            mesh.SetUVs(1, TmpUv1);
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

        // Mảng dùng lại khi chuyển lưới sang Unity (chỉ luồng chính gọi): một lần vào vườn chuyển hàng trăm lưới, không tạo mảng mới cho từng cái.
        private static readonly List<Vector3> TmpPos = new List<Vector3>(), TmpNrm = new List<Vector3>();
        private static readonly List<Color> TmpCol = new List<Color>();
        private static readonly List<Color32> TmpCol32 = new List<Color32>();
        private static readonly List<Vector2> TmpUv0 = new List<Vector2>();
        private static readonly List<Vector4> TmpUv1 = new List<Vector4>();

        private static void ClearScratch(int n)
        {
            TmpPos.Clear();
            TmpNrm.Clear();
            TmpCol.Clear();
            TmpCol32.Clear();
            TmpUv0.Clear();
            TmpUv1.Clear();
            if (TmpPos.Capacity >= n) return;
            TmpPos.Capacity = n;
            TmpNrm.Capacity = n;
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

        /// <summary>Lưới lá cỏ (màu 8 bit, không UV) → GameObject dùng vật liệu PawAI/Grass, không đổ bóng.</summary>
        public static GameObject Spawn(BladeMesh d, Transform parent)
        {
            if (d == null || d.IsEmpty) return null;
            int n = d.VertexCount;
            ClearScratch(n);
            for (int i = 0; i < n; i++)
            {
                NVec3 p = d.Pos[i], q = d.Nrm[i];
                uint c = d.Col[i];
                TmpPos.Add(new Vector3(p.X, p.Y, p.Z));
                TmpNrm.Add(new Vector3(q.X, q.Y, q.Z));
                TmpCol32.Add(new Color32((byte)c, (byte)(c >> 8), (byte)(c >> 16), (byte)(c >> 24)));
            }
            var mesh = new Mesh { name = d.Name };
            if (n > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(TmpPos);
            mesh.SetNormals(TmpNrm);
            mesh.SetColors(TmpCol32);
            mesh.SetTriangles(d.Tris, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);   // bỏ bản sao trong RAM
            var go = new GameObject(d.Name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Mat(SceneryMat.Grass);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = true;
            return go;
        }

        /// <summary>Tạo GameObject vẽ lưới (MeshFilter + MeshRenderer).</summary>
        public static GameObject Spawn(MeshData d, Transform parent, string name, ShadowCastingMode shadows = ShadowCastingMode.On)
        {
            if (d == null || d.IsEmpty) return null;
            Mesh mesh = ToMesh(d, out Material[] mats);
            mesh.UploadMeshData(true);   // cảnh đứng yên, không ai đọc lại lưới: bỏ bản sao trong RAM (~25 MB cho cả vườn)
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

    /// <summary>Kết quả soát 1 model ngoài đã đặt vào vườn (Console + bảng DEV).</summary>
    public sealed class SceneryModelReport
    {
        public string Slot, File, Title;
        public Vector3 Min, Max;  // khung bao đo được trong khung món, tỉ lệ 1, trước khi game tự chỉnh gốc
        public int Tris;   // chỉ tính LOD0 nếu model có LODGroup
        public ModelCheck Check;

        /// <summary>Lưới bật Read/Write khi nhập (game gộp lô vẽ được: hàng trăm món → vài lô, nhẹ máy hơn).</summary>
        public bool Readable = true;

        public Vector3 Size => Max - Min;

        /// <summary>Đạt: cỡ + tam giác ổn (gốc lệch thì game đã tự chỉnh, vẫn tính là đạt).</summary>
        public bool Ok => Check.SizeOk && Check.TrisOk;

        /// <summary>Câu ngắn cho người làm model: đạt, hoặc lệch gì + cách sửa.</summary>
        public string Verdict
        {
            get
            {
                var why = new List<string>();
                if (Check.Turned) why.Add("thanh rào phải chạy dọc trục X (Blender: −X) — model đang chạy dọc Z, xoay 90°");
                else if (!Check.SizeOk)
                {
                    float r = Check.SizeRatio;
                    if (r > 20f || r < 0.05f) why.Add("lệch cỡ " + (r > 1f ? "to gấp " + r.ToString("0") : "nhỏ còn " + r.ToString("0.000")) + " lần — kiểm tra đơn vị mét / Scale Factor khi nhập");
                    else if (r > 2f || r < 0.5f) why.Add((r > 1f ? "to gấp " : "nhỏ bằng ") + r.ToString("0.0") + " lần cỡ chuẩn");
                    else why.Add("cao lệch " + Check.HeightRatio.ToString("0.0") + " lần (model nằm ngang? xem trục Y lên)");
                }
                if (!Check.TrisOk) why.Add(Tris.ToString("N0") + " tam giác, quá ngân sách");
                string fix = "";
                if (Check.Fixed)
                {
                    System.Numerics.Vector3 o = Check.Offset;
                    fix = "game đã tự chỉnh gốc (dời " + o.X.ToString("0.00") + ", " + o.Y.ToString("0.00") + ", " + o.Z.ToString("0.00") + " m" +
                          (Mathf.Abs(Check.ScaleX - 1f) > 1e-3f ? ", giãn X ×" + Check.ScaleX.ToString("0.00") : "") + ")";
                }
                if (!Readable) fix += (fix.Length > 0 ? "; " : "") + "nên bật Read/Write khi nhập để game gộp lô vẽ";
                if (why.Count == 0) return fix.Length == 0 ? "đạt" : "đạt, " + fix;
                return string.Join("; ", why) + (fix.Length > 0 ? "; " + fix : "");
            }
        }
    }

    /// <summary>
    /// Ô model ngoài cho cảnh vật (Phase 21): có file Resources/Garden/Models/&lt;Slot&gt; (FBX / prefab: Tree_Oak, Rock_Medium, House_FoodHut,
    /// Bush_Flower, Flower_Daisy, Fence_Post...) thì game đặt model đó thay cho bản dựng bằng code — cỡ, gốc, trục theo Docs/GARDEN_SPEC.md.
    /// 1 ô có tới 4 kiểu (&lt;Slot&gt;, &lt;Slot&gt;_2, _3, _4): mỗi món chọn 1 kiểu theo hạt giống. Bảng DEV ▸ Vườn 3D tắt được để so với bản dựng bằng code.
    /// </summary>
    public static class SceneryModels
    {
        /// <summary>Dùng model / ảnh ngoài nếu có (DEV tắt được). Đổi xong phải vào lại vườn.</summary>
        public static bool Enabled
        {
            get => _enabled;
            set
            {
                _enabled = value;
                PawAI.Core.Unity.PropModels.Enabled = value;   // 1 nút DEV cho cả cảnh vật lẫn đồ vật (Resources/Garden/Props)
            }
        }

        private static bool _enabled = true;

        private static readonly Dictionary<string, GameObject[]> Cache = new Dictionary<string, GameObject[]>();
        private static readonly List<SceneryModelReport> ReportList = new List<SceneryModelReport>();

        /// <summary>Soát các model ngoài của lần dựng vườn gần nhất (mỗi file 1 dòng).</summary>
        public static IReadOnlyList<SceneryModelReport> Reports => ReportList;

        /// <summary>Các kiểu model của ô (rỗng = không có model ngoài, dùng bản dựng bằng code).</summary>
        public static GameObject[] Variants(string slot)
        {
            if (!Enabled || string.IsNullOrEmpty(slot)) return System.Array.Empty<GameObject>();
            if (Cache.TryGetValue(slot, out GameObject[] v)) return v;
            var list = new List<GameObject>();
            for (int i = 0; i < SceneryCatalog.MaxVariants; i++)
            {
                var p = Resources.Load<GameObject>("Garden/Models/" + SceneryCatalog.VariantName(slot, i));
                if (p != null) list.Add(p);
                else if (i == 0) break;   // không có kiểu chính thì bỏ qua các kiểu phụ
            }
            v = list.ToArray();
            Cache[slot] = v;
            if (v.Length > 0) Debug.Log("[PawAI] Cảnh vật dùng model ngoài Garden/Models/" + slot + (v.Length > 1 ? " (" + v.Length + " kiểu)" : ""));
            return v;
        }

        /// <summary>Model chính của ô (null = không có).</summary>
        public static GameObject Prefab(string slot)
        {
            GameObject[] v = Variants(slot);
            return v.Length > 0 ? v[0] : null;
        }

        /// <summary>Kiểu model cho 1 món (tất định theo hạt giống của món).</summary>
        public static GameObject Pick(SceneryItem it)
        {
            GameObject[] v = Variants(it.Slot);
            return v.Length == 0 ? null : v[SceneryCatalog.PickVariant(it, v.Length)];
        }

        public static void ClearCache()
        {
            Cache.Clear();
            ReportList.Clear();
            PawAI.Core.Unity.PropModels.ClearCache();
            SceneryModelWind.ClearCache();
        }

        /// <summary>Bắt đầu 1 lần dựng vườn: xóa bảng soát cũ.</summary>
        public static void BeginBuild() => ReportList.Clear();

        /// <summary>
        /// Đặt 1 món có model ngoài: khung giữ `Slot` ở chỗ món (xoay Yaw, tỉ lệ <see cref="SceneryCatalog.ModelScale"/>) → khung "Fit"
        /// (game tự chỉnh gốc lệch / giãn thanh rào) → model, giữ nguyên xoay / tỉ lệ gốc của file (FBX từ Blender quên "Bake Axis Conversion"
        /// vẫn đứng thẳng). Bỏ collider, món nhỏ tắt bóng, soát cỡ + tam giác. Trả về khung giữ.
        /// </summary>
        public static Transform Place(SceneryItem it, GameObject prefab, Transform parent)
        {
            var holder = new GameObject(it.Slot).transform;
            holder.SetParent(parent, false);
            holder.SetPositionAndRotation(new Vector3(it.Pos.X, it.Pos.Y, it.Pos.Z), Quaternion.identity);   // đo cỡ lúc chưa xoay / co giãn
            Mount(it.Slot, prefab, holder, SceneryCatalog.IsSmall(it.Kind));
            holder.rotation = Quaternion.Euler(0f, it.Yaw, 0f);
            holder.localScale = Vector3.one * SceneryCatalog.ModelScale(it);
            if (it.Kind == PropKind.FenceRails) PlaceRails(holder, new Vector3(it.Pos.X, it.Pos.Y, it.Pos.Z), new Vector3(it.End.X, it.End.Y, it.End.Z));
            return holder;
        }

        /// <summary>
        /// Gắn model vào khung `holder` (đang ở tỉ lệ 1): khung con "Fit" + model, bỏ collider, đo (mỗi file 1 lần trong 1 lần dựng vườn),
        /// rồi chỉnh khung Fit theo kết quả soát của file. Trả về model.
        /// </summary>
        public static GameObject Mount(string slot, GameObject prefab, Transform holder, bool small)
        {
            var fit = new GameObject("Fit").transform;
            fit.SetParent(holder, false);
            GameObject go = Object.Instantiate(prefab, fit);
            go.name = prefab.name;
            PawAI.Core.Unity.ModelTextures.Fill(go, prefab.name);   // ảnh màu riêng (trước khi đổi sang shader gió, shader đọc ảnh từ vật liệu này)
            Prepare(go, small);
            SceneryModelReport rep = Inspect(slot, prefab.name, holder, go);
            if (rep != null && rep.Check.Fixed)
            {
                System.Numerics.Vector3 o = rep.Check.Offset;
                fit.localPosition = new Vector3(o.X, o.Y, o.Z);
                fit.localScale = new Vector3(rep.Check.ScaleX, 1f, 1f);
            }
            SceneryModelWind.Apply(slot, prefab.name, go, holder);   // model AI có ảnh riêng: lay theo gió, bóng mây, ướt mưa
            return go;
        }

        /// <summary>
        /// Chuẩn hóa model ngoài vừa đặt vào vườn: bỏ collider có sẵn trong model (game tự tạo collider theo cỡ chuẩn trong nhóm vật cản;
        /// collider lạ nằm ngoài nhóm đó sẽ thành mặt đi được của NavMesh — bé leo lên ngọn đá / mái nhà). Xóa ngay (DestroyImmediate) vì
        /// NavMesh nướng ngay trong khung hình này. Món nhỏ sát đất (hoa, nấm, lau, lá súng, đá kê) không đổ bóng cho nhẹ máy.
        /// </summary>
        public static void Prepare(GameObject go, bool small)
        {
            foreach (Collider c in go.transform.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            UseGameMaterials(go);
            if (!small) return;
            foreach (Renderer r in go.transform.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>
        /// Vật liệu tên PawAI_Solid / PawAI_Foliage / PawAI_Grass / PawAI_Glow (khuôn FBX ở Tools/Blender/garden_templates, hoặc model
        /// bạn sửa từ khuôn) → vật liệu dùng chung của vườn: màu đỉnh, ảnh lá, lay theo gió, vân chi tiết, đèn sáng ban đêm giống hệt bản code.
        /// Vật liệu tên khác (model AI có ảnh riêng) đổi sang PawAI/Model ở <see cref="SceneryModelWind"/> (lay theo gió, bóng mây, ướt mưa).
        /// </summary>
        private static void UseGameMaterials(GameObject go)
        {
            foreach (Renderer r in go.transform.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                bool changed = false, surface = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name;
                    SceneryMat? k = n.StartsWith("PawAI_Foliage") ? SceneryMat.Foliage
                                  : n.StartsWith("PawAI_Grass") ? SceneryMat.Grass
                                  : n.StartsWith("PawAI_Glow") ? SceneryMat.Glow
                                  : n.StartsWith("PawAI_Solid") ? SceneryMat.Solid : (SceneryMat?)null;
                    if (k == null) continue;
                    mats[i] = SceneryUnity.Mat(k.Value);
                    changed = true;
                    surface |= k == SceneryMat.Solid || k == SceneryMat.Glow;   // 2 loại này đọc kênh Extra (bóng, phát sáng, vân)
                }
                if (!changed) continue;
                r.sharedMaterials = mats;
                if (surface && r.GetComponent<MeshFilter>() is MeshFilter mf) PackExtra(mf.sharedMesh);
            }
        }

        /// <summary>
        /// FBX chỉ chở UV 2 số: khuôn xuất kênh Extra của bản code (độ bóng, phát sáng, thớ dọc, lốm đốm) thành 2 bộ UV phụ
        /// (UV1 = xy, UV2 = zw) — gộp lại thành UV1 4 số như shader cảnh vật đọc. Cần lưới bật Read/Write (không thì vân hơi khác bản code).
        /// Gộp lại lần nữa vẫn ra đúng số đó (đọc xy của UV1 + UV2), nên không sợ dựng vườn nhiều lần.
        /// </summary>
        private static void PackExtra(Mesh m)
        {
            if (m == null || !m.isReadable) return;
            int n = m.vertexCount;
            var xy = new List<Vector2>(n);
            var zw = new List<Vector2>(n);
            m.GetUVs(1, xy);
            m.GetUVs(2, zw);
            if (xy.Count != n) return;
            var e = new List<Vector4>(n);
            for (int i = 0; i < n; i++)
                e.Add(new Vector4(xy[i].x, xy[i].y, zw.Count == n ? zw[i].x : 0f, zw.Count == n ? zw[i].y : 0f));
            m.SetUVs(1, e);
        }

        /// <summary>
        /// Đo model (khung bao trong khung `holder` lúc chưa xoay / co giãn / chỉnh gốc, số tam giác), so với món chuẩn của ô,
        /// ghi bảng soát + Console (lệch thì cảnh báo kèm cách sửa). Mỗi file chỉ đo 1 lần trong 1 lần dựng vườn.
        /// </summary>
        public static SceneryModelReport Inspect(string slot, string file, Transform holder, GameObject go)
        {
            foreach (SceneryModelReport r in ReportList)
                if (r.File == file) return r;
            SlotInfo info = SceneryCatalog.Get(slot);
            if (info == null) return null;
            bool any = false, readable = true;
            Vector3 mn = Vector3.zero, mx = Vector3.zero;
            int tris = 0;
            // có LODGroup (lưới tên _LOD0, _LOD1... trong FBX): chỉ đếm tam giác của LOD0 (LOD sau thay chỗ LOD0 khi ở xa, không vẽ cùng lúc)
            var farLods = new HashSet<Renderer>();
            foreach (LODGroup g in go.transform.GetComponentsInChildren<LODGroup>(true))
            {
                LOD[] lods = g.GetLODs();
                for (int l = 1; l < lods.Length; l++)
                    if (lods[l].renderers != null)
                        foreach (Renderer lr in lods[l].renderers) if (lr != null) farLods.Add(lr);
            }
            foreach (Renderer rd in go.transform.GetComponentsInChildren<Renderer>(true))
            {
                Bounds b = rd.bounds;
                Vector3 c = b.center, e = b.extents;
                for (int k = 0; k < 8; k++)   // 8 góc khung bao thế giới → khung của món
                {
                    var corner = new Vector3(c.x + ((k & 1) != 0 ? e.x : -e.x), c.y + ((k & 2) != 0 ? e.y : -e.y), c.z + ((k & 4) != 0 ? e.z : -e.z));
                    Vector3 q = holder.InverseTransformPoint(corner);
                    if (!any) { mn = q; mx = q; any = true; }
                    else { mn = Vector3.Min(mn, q); mx = Vector3.Max(mx, q); }
                }
                Mesh mesh = rd is SkinnedMeshRenderer sk ? sk.sharedMesh : rd.GetComponent<MeshFilter>() is MeshFilter mf ? mf.sharedMesh : null;
                if (mesh == null) continue;
                if (!mesh.isReadable) readable = false;
                if (farLods.Contains(rd)) continue;
                for (int s = 0; s < mesh.subMeshCount; s++) tris += (int)(mesh.GetIndexCount(s) / 3);
            }
            var rep = new SceneryModelReport
            {
                Slot = slot, File = file, Title = info.Title, Min = mn, Max = mx, Tris = tris, Readable = readable,
                Check = any ? SceneryCatalog.Check(info, new System.Numerics.Vector3(mn.x, mn.y, mn.z), new System.Numerics.Vector3(mx.x, mx.y, mx.z), tris)
                            : new ModelCheck { ScaleX = 1f, SizeRatio = 0f, TrisOk = true },
            };
            ReportList.Add(rep);
            Vector3 size = rep.Size;
            System.Numerics.Vector3 std = info.Size;
            string line = "[PawAI] Model ngoài " + file + ": " + size.x.ToString("0.00") + " × " + size.y.ToString("0.00") + " × " + size.z.ToString("0.00") +
                          " m (chuẩn " + std.X.ToString("0.00") + " × " + std.Y.ToString("0.00") + " × " + std.Z.ToString("0.00") + "), " +
                          tris + " tam giác (ngân sách " + info.TriBudget + ") — " + (any ? rep.Verdict : "không có hình (thiếu MeshRenderer?)");
            if (rep.Ok && any) Debug.Log(line);
            else Debug.LogWarning(line + ". Xem Docs/GARDEN_SPEC.md");
            return rep;
        }

        /// <summary>
        /// Gộp lô vẽ các model ngoài đứng yên dưới `root` (static batching lúc chạy): hàng trăm cây xa / hoa / đá cùng vật liệu → vài lô vẽ.
        /// Chỉ gộp được lưới bật Read/Write khi nhập (lưới khác vẫn vẽ bình thường, từng cái một). Gọi sau khi đặt xong mọi món.
        /// Trả về số model đã gộp.
        /// </summary>
        public static int Batch(Transform root)
        {
            var gos = new List<GameObject>();
            foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(false))
            {
                Mesh m = f.sharedMesh;
                if (m != null && m.isReadable) gos.Add(f.gameObject);
            }
            if (gos.Count > 1) StaticBatchingUtility.Combine(gos.ToArray(), root.gameObject);
            return gos.Count;
        }

        /// <summary>
        /// Đặt 1 đoạn rào model ngoài giữa chân cột `a` và chân cột `b`: trục +X của model chỉ từ a sang b, nghiêng theo dốc,
        /// giãn theo chiều dài thật của đoạn (đoạn cuối mỗi cạnh vườn ngắn hơn 2 m).
        /// </summary>
        public static void PlaceRails(Transform t, Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            float len = new Vector2(d.x, d.z).magnitude;
            if (len < 0.05f)
            {
                t.gameObject.SetActive(false);
                return;
            }
            // Euler(0, yaw, pitch): quay quanh Z trước (nâng đầu +X theo dốc) rồi quanh Y (X ↦ (cos, 0, −sin) theo yaw)
            float yaw = Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg, pitch = Mathf.Atan2(d.y, len) * Mathf.Rad2Deg;
            t.SetPositionAndRotation(a, Quaternion.Euler(0f, yaw, pitch));
            t.localScale = new Vector3(Mathf.Sqrt(len * len + d.y * d.y) / SceneryCatalog.RailLength, 1f, 1f);
        }
    }
}
