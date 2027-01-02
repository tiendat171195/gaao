using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;
using UnityEngine.Rendering;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Đồ cảnh có sẵn của vườn (22/12, Dat: "vườn cần đẹp hơn, yên bình hơn, giống thật hơn"): cầu gỗ qua suối, đèn đá bên hồ, thùng nước mưa,
    /// chậu hoa trước cửa, kệ củi, nhà chim (chỗ đặt: <see cref="GardenSpots.Dressing"/>). Hình = model Resources/Garden/Props/Garden_* dựng đúng mét
    /// (Tools/Blender/garden_build.py), lá hoa trong chậu mọc bằng code (<see cref="DressingGen"/>). Thiếu file thì bỏ món đó; riêng cầu có bản ván
    /// dựng bằng code vì địa hình đã tính mặt cầu là chỗ đứng.
    /// </summary>
    public static class GardenDressing
    {
        public static void Build(GardenBuildResult r)
        {
            GardenTerrain terrain = GardenGround.Terrain;
            if (terrain == null) return;
            BuildBridge(r, terrain);
            foreach (DressingSpot d in GardenSpots.Dressing)
            {
                Transform t = Prim.Group(r.Obstacles, d.Slot, new Vector3(d.At.X, terrain.HeightAt(d.At), d.At.Y));
                t.localRotation = Quaternion.Euler(0f, d.Yaw, 0f);
                int season = SeasonAssets.SpotOf(d.Slot);
                if (season >= 0)   // đồ theo mùa: khối chặn đứng yên cả năm, model do GardenAtmosphere thay
                {
                    Block(t, new Vector3(0f, d.Height * 0.5f, 0f), new Vector3(d.Half.X * 2f, d.Height, d.Half.Y * 2f));
                    if (r.Scenery != null) r.Scenery.Season.Add(Prim.Group(t, "Look", Vector3.zero), season);
                    continue;
                }
                if (!(PropModels.Mount(d.Slot, t) is PropMount)) { Object.Destroy(t.gameObject); continue; }
                Block(t, new Vector3(0f, d.Height * 0.5f, 0f), new Vector3(d.Half.X * 2f, d.Height, d.Half.Y * 2f));
                if (d.Slot == "Garden_Pots") SceneryUnity.Spawn(DressingGen.PotPlants(7), t, "PotPlants", ShadowCastingMode.On);
                else if (d.Slot == "Garden_StoneLantern") r.StoneLamp = t;
            }
        }

        /// <summary>Cầu gỗ: hình + mặt ván đi được (trong Walkable) + 2 hàng lan can chặn (trong Obstacles) để bé không bước ngang ra khỏi cầu.</summary>
        private static void BuildBridge(GardenBuildResult r, GardenTerrain terrain)
        {
            var at = new Vector3(GardenSpots.Bridge.X, terrain.BridgeBase, GardenSpots.Bridge.Y);
            Transform look = Prim.Group(r.Root, "Garden_Bridge", at);
            MeshData deck = DressingGen.BridgeCollider();
            if (PropModels.Mount("Garden_Bridge", look) == null)
            {
                for (int i = 0; i < deck.VertexCount; i++) deck.Col[i] = Pal.Hex("#87694D");
                SceneryUnity.Spawn(deck, look, "Deck", ShadowCastingMode.On);
            }
            Transform walk = Prim.Group(r.Walkable, "BridgeDeck", at);
            walk.gameObject.AddComponent<MeshCollider>().sharedMesh = SceneryUnity.ToCollisionMesh(deck);
            Transform rails = Prim.Group(r.Obstacles, "BridgeRails", at);
            foreach (float s in new[] { -1f, 1f })
                Block(rails, new Vector3(0f, 0.45f, s * (GardenSpots.BridgeWidth * 0.5f + 0.02f)), new Vector3(GardenSpots.BridgeLength + 0.1f, 0.9f, 0.08f));
        }

        private static void Block(Transform t, Vector3 center, Vector3 size)
        {
            var c = t.gameObject.AddComponent<BoxCollider>();
            c.center = center;
            c.size = size;
        }
    }
}
