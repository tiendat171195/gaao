using System.Collections.Generic;
using PawAI.Garden.Scenery;
using UnityEngine;
using UnityEngine.Rendering;
using NVec3 = System.Numerics.Vector3;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Bông sen nở theo giờ (Dat 16/12: "sen nở theo ngày"): mỗi bông của các khóm sen dựng bằng code là 1 vật riêng trên đầu cọng hoa,
    /// đổi lưới theo <see cref="LotusBloom"/> (tờ mờ sáng hé, sáng nở xòe, đầu giờ chiều khép dần, chiều tối khép thành nụ, mưa khép bớt).
    /// Lưới mỗi mức nở dựng 1 lần rồi giữ lại (6 mức × vài bông). Khóm sen dùng model ngoài (ô Plant_Lotus) thì không có gì ở đây.
    /// </summary>
    public sealed class GardenLotusBloom : MonoBehaviour
    {
        private sealed class Head
        {
            public MeshFilter Filter;
            public float Size;
            public int Seed;
            public MeshRenderer Renderer;
            public Mesh[] Steps;
            public Material[][] Mats;
        }

        private readonly List<Head> _heads = new List<Head>();
        private readonly List<NVec3> _perches = new List<NVec3>();
        private int _step = -1;

        /// <summary>Đỉnh từng bông sen (chỗ chuồn chuồn đậu).</summary>
        public IReadOnlyList<NVec3> Perches => _perches;

        public int Count => _heads.Count;

        public static GardenLotusBloom Create(Transform parent, GardenScenery scenery)
        {
            if (scenery == null || scenery.Plan == null) return null;
            var go = new GameObject("LotusBloom");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var b = go.AddComponent<GardenLotusBloom>();
            foreach (SceneryItem it in scenery.Plan.Items)
            {
                if (it.Kind != PropKind.Lotus || !it.Flag) continue;
                System.Numerics.Matrix4x4 m = SceneryMeshes.Place(it);
                foreach (FloraGen.LotusHead h in FloraGen.LotusHeads(it.Seed, it.Scale))
                {
                    NVec3 w = NVec3.Transform(h.Pos, m);
                    var hg = new GameObject("Lotus_" + h.Seed);
                    hg.transform.SetParent(go.transform, false);
                    hg.transform.SetPositionAndRotation(new Vector3(w.X, w.Y, w.Z), Quaternion.Euler(0f, it.Yaw + h.Seed * 37f, 0f));
                    var f = hg.AddComponent<MeshFilter>();
                    var r = hg.AddComponent<MeshRenderer>();
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    b._heads.Add(new Head { Filter = f, Renderer = r, Size = h.Size, Seed = h.Seed, Steps = new Mesh[LotusBloom.Steps], Mats = new Material[LotusBloom.Steps][] });
                    b._perches.Add(w + new NVec3(0f, h.Size * 0.55f, 0f));
                }
            }
            if (b._heads.Count == 0)
            {
                Destroy(go);
                return null;
            }
            return b;
        }

        /// <param name="hour">Giờ trong ngày 0..24.</param>
        /// <param name="rain">Mưa 0..1.</param>
        public void Step(float hour, float rain)
        {
            int step = LotusBloom.Step(LotusBloom.Openness(hour, rain));
            if (step == _step) return;
            _step = step;
            foreach (Head h in _heads)
            {
                if (h.Steps[step] == null)
                {
                    MeshData d = FloraGen.LotusBlossom(LotusBloom.OpenOf(step), h.Seed, h.Size);
                    h.Steps[step] = SceneryUnity.ToMesh(d, out Material[] mats);
                    h.Mats[step] = mats;
                }
                h.Filter.sharedMesh = h.Steps[step];
                h.Renderer.sharedMaterials = h.Mats[step];
            }
        }

        private void OnDestroy()
        {
            foreach (Head h in _heads)
                foreach (Mesh m in h.Steps)
                    if (m != null) Destroy(m);
        }
    }
}
