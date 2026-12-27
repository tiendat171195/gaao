using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Cảnh đẹp cho bãi săn: map 4–10 có cảnh riêng (<see cref="HuntLands"/>, 27/12), map 1–3 + 1vs1 dùng <see cref="ArenaScenery"/>: mặt đất nhấp nhô, cây / bụi / đá / nấm / lau / hoa của vườn (model
    /// Hunyuan nếu có file, không thì dựng bằng code), rừng xa, công trình dựng bằng code (phế tích, khúc gỗ, rễ, cầu ván), mặt hồ, trời + mây + núi. Sương theo vùng do <see cref="HuntScene"/> bật.
    /// Lỗi bất kỳ (thiếu shader...) → null: <see cref="ArenaBuilder"/> dùng bãi khối cũ.
    /// </summary>
    public static class ArenaScenic
    {
        private const float SkyRadius = 150f, CloudRadius = 120f, MountainRadius = 105f;

        public static ArenaScene Build(Transform parent, int region, float radius, HuntMap look = null)
        {
            if (!SceneryUnity.ShadersReady || !ArenaScenery.Supports(region)) return null;
            bool land = HuntLands.Has(look);
            ArenaScene scene;
            List<MeshData> big, small;
            MeshData dome, clouds, mountains;
            var available = new HashSet<string>();
            try
            {
                scene = ArenaScenery.Build(region, radius, look);
                foreach (SceneryItem it in scene.Items)
                {
                    if (available.Contains(it.Slot)) continue;
                    if (SceneryModels.Pick(it) != null) available.Add(it.Slot);
                }
                bool Generated(SceneryItem it) => !available.Contains(it.Slot);
                bool Small(SceneryItem it) => SceneryCatalog.IsSmall(it.Kind) && it.Slot != ArenaScenery.LargeMushroom;   // nấm lớn đổ bóng như cây
                big = SceneryMeshes.Batch(scene.Items, 8f, it => Generated(it) && !Small(it), "ArenaProps");
                small = SceneryMeshes.Batch(scene.Items, 6f, it => Generated(it) && Small(it), "ArenaPlants");
                dome = SkyGen.Dome(SkyRadius);
                clouds = SkyGen.Clouds(23 + region, 12, CloudRadius);
                mountains = SkyGen.Mountains(53 + region, MountainRadius);
            }
            catch (Exception e)
            {
                Debug.LogError("[PawAI] Dựng cảnh bãi săn lỗi — dùng bãi khối cũ. " + e);
                return null;
            }

            var root = new GameObject("Scenic").transform;
            root.SetParent(parent, false);
            SceneryUnity.Spawn(scene.Ground, root, "Ground", ShadowCastingMode.Off);
            if (scene.Water != null) SceneryUnity.Spawn(scene.Water, root, "Lake", ShadowCastingMode.Off);
            if (scene.Structures != null) SceneryUnity.Spawn(scene.Structures, root, "Structures", ShadowCastingMode.On);
            if (land) SpawnLand(scene, root);
            Transform sky = Prim.Group(root, "Sky");
            if (land && look.Land != HuntLand.Volcano) mountains = null;   // cảnh riêng đã có vách, rừng, biển mây của nó
            if (land && look.Land == HuntLand.Crystal) clouds = null;
            Transform drift = SceneryUnity.SpawnSky(dome, clouds, mountains, sky);
            if (drift != null) drift.gameObject.AddComponent<ArenaCloudDrift>();

            Transform pRoot = Prim.Group(root, "Props");
            foreach (MeshData b in big) SceneryUnity.Spawn(b, pRoot, null, ShadowCastingMode.On);
            foreach (MeshData b in small) SceneryUnity.Spawn(b, pRoot, null, ShadowCastingMode.Off);

            Transform mRoot = Prim.Group(root, "Models");
            foreach (SceneryItem it in scene.Items)
            {
                if (!available.Contains(it.Slot)) continue;
                Transform holder = SceneryModels.Place(it, SceneryModels.Pick(it), mRoot);   // Place đặt toạ độ thế giới → đổi về toạ độ trong bãi
                holder.localPosition = new Vector3(it.Pos.X, it.Pos.Y, it.Pos.Z);
            }
            SceneryModels.Batch(mRoot);
            return scene;
        }

        /// <summary>
        /// Phần riêng của cảnh map 4–10: cỏ / lúa, dung nham, biển mây, cổng sao, quầng sáng, cánh cối xay, hạt bay. Mỗi lớp 1 lượt vẽ.
        /// Thiếu shader tự sáng thì bỏ lớp đó, phần đá và đất vẫn đủ hình.
        /// </summary>
        private static void SpawnLand(ArenaScene scene, Transform root)
        {
            if (scene.Plants != null) SceneryUnity.Spawn(scene.Plants, root, "Plants", ShadowCastingMode.Off);
            foreach (ArenaSpin s in scene.Spins)
            {
                GameObject go = SceneryUnity.Spawn(s.Mesh, root, "Spin", ShadowCastingMode.On);
                go.transform.localPosition = TowerMats.V(s.At);
                go.transform.localRotation = Quaternion.Euler(0f, s.Yaw, 0f);
                go.AddComponent<ArenaSpinner>().Speed = s.Speed;
            }
            if (!TowerMats.Ready) return;
            var own = root.gameObject.AddComponent<ArenaOwned>();
            foreach (ArenaLayer l in scene.Layers)
            {
                Material m = own.Keep(TowerMats.Flow(l.Mode, l.Level));
                TowerMats.Colors(m, l.A, l.B, l.C);
                m.SetFloat("_Scale", l.Scale);
                m.SetFloat("_Speed", l.Speed);
                TowerMats.Spawn(l.Mesh, root, l.Name, _ => m, ShadowCastingMode.Off);
            }
            if (scene.Motes == null) return;
            Material motes = own.Keep(TowerMats.Motes());
            Vector3 at = root.position;
            TowerMats.SetMotes(motes, scene.Motes, new System.Numerics.Vector3(at.x, at.y + 2.6f, at.z + 1.5f), new System.Numerics.Vector3(9f, 3.2f, 10f), 6f, 0.8f);
            TowerMats.SpawnMotes(root, motes, TowerMats.LowEnd ? 60 : 130, 5);
        }
    }

    /// <summary>Vật liệu tạo riêng cho 1 cảnh trận: đi khỏi trận thì huỷ theo (không để dồn qua nhiều trận).</summary>
    public sealed class ArenaOwned : MonoBehaviour
    {
        private readonly List<Material> _mats = new List<Material>();

        public Material Keep(Material m)
        {
            _mats.Add(m);
            return m;
        }

        private void OnDestroy()
        {
            foreach (Material m in _mats)
                if (m != null) Destroy(m);
        }
    }

    /// <summary>Cánh cối xay gió quay chậm.</summary>
    public sealed class ArenaSpinner : MonoBehaviour
    {
        public float Speed;
        private void Update() => transform.Rotate(0f, 0f, Time.deltaTime * Speed, Space.Self);
    }

    /// <summary>Mây trôi chậm quanh bãi săn.</summary>
    public sealed class ArenaCloudDrift : MonoBehaviour
    {
        private void Update() => transform.Rotate(0f, Time.deltaTime * 0.4f, 0f, Space.Self);
    }
}
