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
                    bool has = it.Slot == ArenaScenery.DarkTree ? ModelMount.Has(ArenaBuilder.DarkTree) : Model(scene, it, out _) != null;
                    if (has) available.Add(it.Slot);
                }
                bool Generated(SceneryItem it) => !available.Contains(it.Slot);
                big = SceneryMeshes.Batch(scene.Items, 8f, it => Generated(it) && !SceneryCatalog.IsSmall(it.Kind), "ArenaProps");
                small = SceneryMeshes.Batch(scene.Items, 6f, it => Generated(it) && SceneryCatalog.IsSmall(it.Kind), "ArenaPlants");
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
            GameObject domeGo = SceneryUnity.Spawn(dome, sky, "SkyDome", ShadowCastingMode.Off);
            if (domeGo != null) domeGo.GetComponent<MeshRenderer>().receiveShadows = false;
            GameObject cloudGo = SceneryUnity.Spawn(clouds, sky, "Clouds", ShadowCastingMode.Off);
            if (cloudGo != null)
            {
                var r = cloudGo.GetComponent<MeshRenderer>();
                r.sharedMaterials = new[] { SceneryUnity.CloudMat };
                r.receiveShadows = false;
                cloudGo.AddComponent<ArenaCloudDrift>();
            }
            SceneryUnity.Spawn(mountains, sky, "Mountains", ShadowCastingMode.Off);

            Transform pRoot = Prim.Group(root, "Props");
            foreach (MeshData b in big) SceneryUnity.Spawn(b, pRoot, null, ShadowCastingMode.On);
            foreach (MeshData b in small) SceneryUnity.Spawn(b, pRoot, null, ShadowCastingMode.Off);

            Transform mRoot = Prim.Group(root, "Models");
            foreach (SceneryItem it in scene.Items)
            {
                if (!available.Contains(it.Slot)) continue;
                var local = new Vector3(it.Pos.X, it.Pos.Y, it.Pos.Z);
                GameObject tintTarget;
                string tintKey = it.Slot;
                if (it.Slot == ArenaScenery.DarkTree)
                {
                    Transform tree = ModelMount.Place(ArenaBuilder.DarkTree, mRoot, local, 3.7f * it.Scale, it.Yaw, Quaternion.identity, out Vector3 _);
                    tintTarget = tree != null ? tree.gameObject : null;
                }
                else
                {
                    Transform holder = SceneryModels.Place(it, Model(scene, it, out tintKey), mRoot);   // Place đặt toạ độ thế giới → đổi về toạ độ trong bãi
                    holder.localPosition = local;
                    tintTarget = holder.gameObject;
                }
                if (tintTarget != null && scene.ModelTint.TryGetValue(tintKey, out System.Numerics.Vector4 t))
                    PropModels.Tint(tintTarget, new Color(t.X, t.Y, t.Z), 1f, t.W);
            }
            SceneryModels.Batch(mRoot);
            return scene;
        }

        /// <summary>Model cho 1 món: file đổi theo vùng (<see cref="ArenaScene.ModelSwap"/>) nếu có, không thì model của ô. `key` = tên dùng để tô.</summary>
        private static GameObject Model(ArenaScene scene, SceneryItem it, out string key)
        {
            key = it.Slot;
            if (scene.ModelSwap.TryGetValue(it.Slot, out string file) && SceneryModels.Prefab(file) is GameObject swap)
            {
                key = file;
                return swap;
            }
            return SceneryModels.Pick(it);
        }
    }

    /// <summary>Mây trôi chậm quanh bãi săn.</summary>
    public sealed class ArenaCloudDrift : MonoBehaviour
    {
        private void Update() => transform.Rotate(0f, Time.deltaTime * 0.4f, 0f, Space.Self);
    }
}
