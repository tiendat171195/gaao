using System;
using PawAI.Garden.Scenery;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Vịt mẹ + đàn vịt con trên hồ sen (23/12): đường bơi = <see cref="DuckFamily"/> (C# thuần, có test); đây chỉ đặt model nổi đúng mực nước,
    /// gật đầu, ngoảnh nhìn, chúc đầu mò rong, và báo cho shader nước vẽ sóng rẽ chữ V sau lưng (_PawAIDuck0..3).
    /// </summary>
    public sealed class GardenDucks : MonoBehaviour
    {
        public const int MaxChicks = 3;

        // mực nước chạm thân (m trên bàn chân): bụng chìm, chót đuôi chớm mặt nước
        private const float MotherDraft = 0.092f, ChickDraft = 0.038f;

        private static readonly string[] Ids = { "_PawAIDuck0", "_PawAIDuck1", "_PawAIDuck2", "_PawAIDuck3" };

        private DuckFamily _family;
        private GardenScenery _scenery;
        private Func<Vector3?> _pet;
        private GardenCritter[] _bodies;

        public DuckFamily Family => _family;

        public static GardenDucks Create(Transform parent, GardenScenery scenery, Func<Vector3?> pet, int chicks)
        {
            if (scenery == null || scenery.Terrain == null) return null;
            var go = new GameObject("Ducks");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            chicks = Mathf.Clamp(chicks, 0, MaxChicks);
            var bodies = new GardenCritter[chicks + 1];
            for (int i = 0; i < bodies.Length; i++)
            {
                bodies[i] = GardenCritter.Create(i == 0 ? CritterRig.Duck : CritterRig.Duckling, go.transform, i == 0 ? "Mother" : "Chick" + i, i == 0 ? MotherDraft : ChickDraft, false);
                if (bodies[i] != null) continue;
                Destroy(go);   // thiếu model / shader: hồ không có vịt, không dựng khối tạm
                return null;
            }
            var d = go.AddComponent<GardenDucks>();
            d._scenery = scenery;
            d._pet = pet;
            d._bodies = bodies;
            d._family = new DuckFamily(scenery.Terrain, scenery.Plan != null ? scenery.Plan.Items : null, chicks);
            return d;
        }

        public void Step(float dt, float night, bool paused)
        {
            if (_family == null) return;
            foreach (GardenCritter b in _bodies)
                if (b.Root.gameObject.activeSelf == paused) b.Root.gameObject.SetActive(!paused);
            if (paused) return;
            Vector3? pet = _pet != null ? _pet() : null;
            _family.Step(dt, pet.HasValue ? new NVec2(pet.Value.x, pet.Value.z) : (NVec2?)null, night);
            float level = _scenery.Terrain.WaterLevel;
            foreach (NVec2 g in _family.Dips) _scenery.Splash(new Vector3(g.X, level, g.Y), 0.22f);

            NVec2 mid = _family.Ducks[0].Pos;
            float reach = 0f;
            for (int i = 0; i < _bodies.Length; i++)
            {
                Duck d = _family.Ducks[i];
                GardenCritter b = _bodies[i];
                b.Root.localPosition = new Vector3(d.Pos.X, level + d.Lift, d.Pos.Y);
                b.Root.localRotation = Quaternion.Euler(0f, d.Heading * Mathf.Rad2Deg, 0f);
                b.Body.localRotation = Quaternion.Euler(d.Pitch * Mathf.Rad2Deg, 0f, d.Roll * Mathf.Rad2Deg);
                if (d.Mother) b.Bend(d.Neck * 0.55f, d.Neck * 0.45f, 0f, d.Look);
                else b.Bend(0f, d.Neck, 0f, d.Look);
                NVec2 f = d.Forward * (0.2f + 0.8f * Mathf.Clamp01(d.Speed / 0.4f));   // độ dài = độ mạnh của sóng rẽ (0,2 = đứng yên)
                Shader.SetGlobalVector(Ids[i], new Vector4(d.Pos.X, d.Pos.Y, f.X, f.Y));
                reach = Mathf.Max(reach, NVec2.Distance(mid, d.Pos));
            }
            Shader.SetGlobalVector("_PawAIDuckBox", new Vector4(mid.X, mid.Y, reach + 1.1f, _bodies.Length));
        }

        private void OnDestroy()
        {
            Shader.SetGlobalVector("_PawAIDuckBox", Vector4.zero);
            if (_bodies == null) return;
            foreach (GardenCritter b in _bodies) b.Destroy();
        }
    }
}
