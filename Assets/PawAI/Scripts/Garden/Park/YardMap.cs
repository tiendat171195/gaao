using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Core;
using PawAI.Garden.Scenery;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>
    /// Mặt bằng vườn nhà cho các bé khách đi lại (G116, C# thuần): né nhà, quầy, cây, bụi, ao, luống rau, đồ chơi. Vườn nào cũng chung 1 bố cục nên máy nào cũng ra cùng 1 bản đồ.
    /// </summary>
    public sealed class YardMap
    {
        private readonly GardenLayout _layout;
        private readonly GardenTerrain _terrain;
        private readonly List<Vector3> _blocks = new List<Vector3>();   // x, z, bán kính

        public YardMap(GardenLayout layout, GardenTerrain terrain = null, IReadOnlyList<TreeSpot> trees = null, IReadOnlyList<BushSpot> bushes = null)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _terrain = terrain;
            void Add(Vector2 p, float r) => _blocks.Add(new Vector3(p.X, p.Y, r));
            foreach (GardenZone z in layout.Zones)
                switch (z.Type)
                {
                    case ZoneType.Bed: Add(z.Center, 1.3f); break;
                    case ZoneType.FoodHut:
                        Add(z.Center, 1.6f);
                        Add(GardenSpots.FoodTray(z), 0.45f);
                        break;
                    case ZoneType.Shop: Add(z.Center, 1.3f); break;
                    case ZoneType.Memorial: Add(z.Center, 1f); break;
                    case ZoneType.Adventure: Add(z.Center, 0.5f); break;
                }
            Add(layout.FarmBasket, 0.3f);
            Add(GardenSpots.Mailbox, 0.3f);
            Add(GardenSpots.Toy(ToyKind.Ball), 0.2f);
            Add(GardenSpots.Toy(ToyKind.Feather), 0.25f);
            Add(GardenSpots.Toy(ToyKind.Bubbles), 0.35f);
            Add(GardenSpots.BookStand, 0.5f);
            Add(GardenSpots.GiftBox, 0.35f);
            Add(GardenSpots.EggNest, 0.5f);
            Add(GardenSpots.Decor(DecorKind.Bench), 0.8f);
            foreach (DressingSpot d in GardenSpots.Dressing)
                if (Scenery.SeasonAssets.SpotOf(d.Slot) >= 0) Add(d.At, d.Half.X);   // đồ theo mùa (G118)
            if (trees != null)
                foreach (TreeSpot t in trees) Add(new Vector2(t.Base.X, t.Base.Z), t.TrunkRadius + 0.05f);
            if (bushes != null)
                foreach (BushSpot b in bushes) Add(new Vector2(b.Pos.X, b.Pos.Z), b.Radius * 0.85f);
            var mid = new Vector2(0f, 0.5f);
            Grid = new WalkGrid(Blocked, p => YardPlan.Clamp(p.X, p.Y), mid, 24, 33);
        }

        public WalkGrid Grid { get; }

        public bool Blocked(Vector2 p, float pad)
        {
            if (!_layout.Contains(p, 0.45f)) return true;
            foreach (Vector3 b in _blocks)
                if (Vector2.DistanceSquared(p, new Vector2(b.X, b.Y)) < (b.Z + pad) * (b.Z + pad)) return true;
            foreach (Vector2 plot in _layout.FarmPlots)
                if (Math.Abs(p.X - plot.X) < GardenLayout.FarmHalfRow + pad && Math.Abs(p.Y - plot.Y) < 0.3f + pad * 0.5f) return true;
            if (_terrain == null) return false;
            return !GardenTerrain.OnBridge(p, 0f) && (_terrain.WaterDepth(p) > 0f || _terrain.InStream(p, out _));
        }
    }
}
