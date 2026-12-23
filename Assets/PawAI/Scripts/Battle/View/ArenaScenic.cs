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
    /// Cảnh đẹp cho bãi săn chương 1–3 (<see cref="ArenaScenery"/>): mặt đất nhấp nhô, cây / bụi / đá / nấm / lau / hoa của vườn (model
    /// Hunyuan nếu có file, không thì dựng bằng code), rừng xa, công trình dựng bằng code (phế tích, khúc gỗ, rễ, cầu ván), mặt hồ, trời + mây + núi. Sương theo vùng do <see cref="HuntScene"/> bật.
    /// Lỗi bất kỳ (thiếu shader...) → null: <see cref="ArenaBuilder"/> dùng bãi khối cũ.
    /// </summary>
    public static class ArenaScenic
    {
        private const float SkyRadius = 150f, CloudRadius = 120f, MountainRadius = 105f;

        public static ArenaScene Build(Transform parent, int region, float radius)
        {
            if (!SceneryUnity.ShadersReady || !ArenaScenery.Supports(region)) return null;
            ArenaScene scene;
            List<MeshData> big, small;
            MeshData dome, clouds, mountains;
            var available = new HashSet<string>();
            try
            {
                scene = ArenaScenery.Build(region, radius);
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
            Transform sky = Prim.Group(root, "Sky");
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
    }

    /// <summary>Mây trôi chậm quanh bãi săn.</summary>
    public sealed class ArenaCloudDrift : MonoBehaviour
    {
        private void Update() => transform.Rotate(0f, Time.deltaTime * 0.4f, 0f, Space.Self);
    }
}
