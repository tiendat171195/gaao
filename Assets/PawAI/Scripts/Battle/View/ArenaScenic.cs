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

        public static ArenaScene Build(Transform parent, int region, float radius, HuntMap look = null)
        {
            if (!SceneryUnity.ShadersReady || !ArenaScenery.Supports(region)) return null;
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
            if (scene.Water != null && look?.Ground != null) TintWater(root, Prim.Hex(look.Ground));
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
                if (!available.Contains(it.Slot) || look != null && look.Frozen && it.Kind == PropKind.LilyPad) continue;
                Transform holder = SceneryModels.Place(it, SceneryModels.Pick(it), mRoot);   // Place đặt toạ độ thế giới → đổi về toạ độ trong bãi
                holder.localPosition = new Vector3(it.Pos.X, it.Pos.Y, it.Pos.Z);
            }
            if (look?.Leaf != null) Recolor(mRoot, look);
            SceneryModels.Batch(mRoot);
            return scene;
        }

        /// <summary>Hồ của map có màu riêng (Hồ Băng: mặt nước trắng xanh như đóng băng).</summary>
        private static void TintWater(Transform root, Color to)
        {
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                Material old = r.sharedMaterial;
                if (old == null || !old.HasProperty("_ShallowColor")) continue;
                var m = new Material(old);
                m.SetColor("_ShallowColor", Color.Lerp(old.GetColor("_ShallowColor"), to, 0.85f));
                m.SetColor("_DeepColor", Color.Lerp(old.GetColor("_DeepColor"), to, 0.6f));
                r.sharedMaterial = m;
            }
        }

        /// <summary>Nhuộm model ngoài theo màu map: mỗi vật liệu 1 bản tô dùng chung cho cả bãi (vẫn gộp lượt vẽ được, không đụng vật liệu của vườn).</summary>
        private static void Recolor(Transform root, HuntMap look)
        {
            System.Numerics.Vector4 t = ArenaScenery.LeafTint(look);
            var leaf = new Color(t.X, t.Y, t.Z);
            var done = new Dictionary<Material, Material>();
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                Material[] m = r.sharedMaterials;
                for (int i = 0; i < m.Length; i++)
                {
                    if (!MatColor.Has(m[i])) continue;
                    if (!done.TryGetValue(m[i], out Material tinted))
                    {
                        tinted = new Material(m[i]);
                        Color c = MatColor.Get(m[i]);
                        MatColor.Set(tinted, new Color(c.r * leaf.r, c.g * leaf.g, c.b * leaf.b, c.a));
                        done[m[i]] = tinted;
                    }
                    m[i] = tinted;
                }
                r.sharedMaterials = m;
            }
        }
    }

    /// <summary>Mây trôi chậm quanh bãi săn.</summary>
    public sealed class ArenaCloudDrift : MonoBehaviour
    {
        private void Update() => transform.Rotate(0f, Time.deltaTime * 0.4f, 0f, Space.Self);
    }
}
