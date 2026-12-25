using System.Numerics;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Bé đang giẫm lên gì (C# thuần) — chọn tiếng bước chân (24/12, G73).</summary>
    public static class StepGrounds
    {
        /// <summary>Trong vườn: nước, ván cầu, cát, đất, đá, cỏ theo đúng vật liệu đang tô trên mặt đất. Phiến đá lát do cảnh tự báo (`stone`).</summary>
        public static StepGround Garden(GardenTerrain t, Vector2 p, bool stone = false)
        {
            if (t == null) return StepGround.Grass;
            if (GardenTerrain.OnBridge(p)) return StepGround.Wood;
            if (t.WaterDepth(p) > 0.015f) return StepGround.Water;
            if (stone) return StepGround.Stone;
            switch (t.MixAt(p).Dominant)
            {
                case GroundKind.Path:
                case GroundKind.Soil:
                case GroundKind.Mud: return StepGround.Dirt;
                case GroundKind.Sand: return StepGround.Sand;
                case GroundKind.Rock: return StepGround.Stone;
                default: return StepGround.Grass;
            }
        }

        /// <summary>Trên đường đi dạo: cầu gỗ / đá bước / lội nước, lá khô ở các cảnh rừng, đất trên đường mòn, cỏ hai bên.</summary>
        public static StepGround Walk(WalkMap map, Vector2 p)
        {
            if (map == null) return StepGround.Grass;
            if (map.OnPlank(p, out bool wood)) return wood ? StepGround.Wood : StepGround.Stone;
            if (map.Water(p.X, p.Y, out float surface) && surface > map.Height(p.X, p.Y) + 0.01f) return StepGround.Water;
            float d = map.PathDistance(p.X, p.Y, 6f, out int edge, out float s);
            if (edge >= 0)
                switch (WalkZones.At(edge, s))
                {
                    case WalkZone.Oak:
                    case WalkZone.Birch:
                    case WalkZone.Maple:
                    case WalkZone.Pine: return StepGround.Leaves;
                    case WalkZone.Falls: return StepGround.Stone;
                }
            return d < 0.75f ? StepGround.Dirt : StepGround.Grass;
        }
    }
}
