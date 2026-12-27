using System;
using System.Collections.Generic;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using UnityEngine;
using UnityEngine.Rendering;
using NVec3 = System.Numerics.Vector3;
using NVec4 = System.Numerics.Vector4;
using Object = UnityEngine.Object;

namespace PawAI.Battle.View
{
    /// <summary>Vật liệu + lưới của cảnh tháp (shader PawAI/Arena, ArenaFlow, ArenaMotes). Vật liệu tạo riêng cho từng cảnh, cảnh tự huỷ khi đóng.</summary>
    internal static class TowerMats
    {
        private const string ArenaShader = "PawAI/Arena", FlowShader = "PawAI/ArenaFlow", MoteShader = "PawAI/ArenaMotes";

        /// <summary>Có đủ shader để dựng cảnh tháp (thiếu thì dùng cảnh cũ).</summary>
        public static bool Ready => SceneryUnity.ShadersReady && Ok(ArenaShader) && Ok(FlowShader) && Ok(MoteShader);

        private static bool Ok(string name)
        {
            Shader s = Shader.Find(name);
            return s != null && s.isSupported;
        }

        /// <summary>Máy yếu: bớt bóng đổ, hạt bay, đảo xa.</summary>
        public static bool LowEnd => QualitySettings.GetQualityLevel() <= 0 || SystemInfo.systemMemorySize < 2500;

        public static Vector4 V(NVec4 v) => new Vector4(v.X, v.Y, v.Z, v.W);
        public static Vector3 V(NVec3 v) => new Vector3(v.X, v.Y, v.Z);
        public static NVec3 N(Vector3 v) => new NVec3(v.x, v.y, v.z);

        /// <summary>Mã màu sRGB → màu HDR tuyến tính cho GlowFx / đèn điểm.</summary>
        public static Color Hdr(string hex, float power)
        {
            NVec4 v = TowerArenaLook.Linear(hex, power);
            return new Color(v.X, v.Y, v.Z, 1f);
        }

        /// <summary>Đá, gỗ (1 mặt) hoặc vải, lá (2 mặt).</summary>
        public static Material Stone(bool cloth)
        {
            var m = new Material(Shader.Find(ArenaShader)) { name = cloth ? "Tower_Cloth" : "Tower_Stone" };
            m.SetTexture("_DetailTex", SceneryUnity.Surface);
            m.SetFloat("_Detail", cloth ? 0.5f : 0.85f);
            m.SetFloat("_Cull", cloth ? 0f : 2f);
            return m;
        }

        /// <summary>Vật tự sáng (ArenaFlow): kiểu 0, 1 đục; còn lại trong suốt, vẽ sau.</summary>
        public static Material Flow(int mode, float level = 1f)
        {
            var m = new Material(Shader.Find(FlowShader)) { name = "Tower_Flow" + mode };
            m.SetTexture("_NoiseTex", SceneryUnity.WaterNoise);
            m.SetFloat("_Mode", mode);
            m.SetFloat("_Level", level);
            m.SetFloat("_ZWrite", mode < 2 ? 1f : 0f);
            if (mode >= 2) m.renderQueue = mode == 2 ? 3000 : mode == 5 ? 3002 : 3005;
            return m;
        }

        public static void Colors(Material m, NVec4 a, NVec4 b, NVec4 c)
        {
            m.SetVector("_ColA", V(a));
            m.SetVector("_ColB", V(b));
            m.SetVector("_ColC", V(c));
        }

        public static Material Motes() => new Material(Shader.Find(MoteShader)) { name = "Tower_Motes" };

        public static void SetMotes(Material m, MoteLayer layer, NVec3 center, NVec3 box, float near, float amount)
        {
            foreach (KeyValuePair<string, NVec4> kv in TowerMotes.Values(layer, center, box, near, amount))
            {
                if (kv.Key == "_Shape" || kv.Key == "_Amount") m.SetFloat(kv.Key, kv.Value.X);
                else m.SetVector(kv.Key, V(kv.Value));
            }
        }

        /// <summary>Lưới hạt bay (shader tự đặt chỗ nên khung bao phải thật rộng để không bị cắt mất).</summary>
        public static MeshRenderer SpawnMotes(Transform parent, Material mat, int count, int seed)
        {
            MeshRenderer r = Spawn(TowerMotes.Mesh(count, seed), parent, "Motes", _ => mat, ShadowCastingMode.Off);
            r.GetComponent<MeshFilter>().sharedMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
            return r;
        }

        /// <summary>MeshData → vật thể, mỗi phần lưới lấy vật liệu theo loại. Lưới rỗng → null.</summary>
        public static MeshRenderer Spawn(MeshData d, Transform parent, string name, Func<SceneryMat, Material> mat, ShadowCastingMode shadows)
        {
            if (d == null || d.IsEmpty) return null;
            Mesh mesh = SceneryUnity.ToMesh(d, out Material[] mats);
            int n = 0;
            for (int k = 0; k < d.Tris.Length; k++)
                if (d.Tris[k].Count > 0) mats[n++] = mat((SceneryMat)k);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = shadows;
            r.receiveShadows = shadows != ShadowCastingMode.Off;
            return r;
        }

        /// <summary>Huỷ lưới của mọi vật thể bên dưới (lưới dựng bằng code không tự mất theo vật thể). Chỉ gọi cho nhánh do <see cref="Spawn"/> tạo: lưới của model là tài nguyên chung.</summary>
        public static void FreeMeshes(GameObject root)
        {
            if (root == null) return;
            foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(true))
                if (f.sharedMesh != null) Object.Destroy(f.sharedMesh);
        }
    }
}
