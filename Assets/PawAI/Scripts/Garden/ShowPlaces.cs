using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Core;
using PawAI.Garden.Scenery;

namespace PawAI.Garden
{
    /// <summary>Vật chắn đứng thẳng (trên mặt đất: tâm, bán kính, cao bao nhiêu): máy quay né ra, không chui vào và không để nó che bé.</summary>
    public readonly struct ShowBlocker
    {
        public readonly Vector2 At;
        public readonly float Radius, Tall;

        public ShowBlocker(Vector2 at, float radius, float tall)
        {
            At = at;
            Radius = radius;
            Tall = tall;
        }
    }

    /// <summary>
    /// Toạ độ các chỗ bé chạy tới trong màn pháo hoa / đèn trời + các vật chắn máy quay (2/1). Chỗ nấp luôn ở phía khuất hộp pháo. C# thuần.
    /// </summary>
    public sealed class ShowPlaces
    {
        private readonly GardenLayout _layout;
        private readonly IReadOnlyList<TreeSpot> _trees;
        private readonly IReadOnlyList<BushSpot> _bushes;
        private readonly List<ShowBlocker> _blockers = new List<ShowBlocker>();

        public ShowPlaces(GardenLayout layout, IReadOnlyList<TreeSpot> trees, IReadOnlyList<BushSpot> bushes)
        {
            _layout = layout;
            _trees = trees ?? Array.Empty<TreeSpot>();
            _bushes = bushes ?? Array.Empty<BushSpot>();
            foreach (TreeSpot t in _trees) _blockers.Add(new ShowBlocker(new Vector2(t.Base.X, t.Base.Z), t.TrunkRadius + 0.06f, t.Height));
            foreach (TreeSpot t in _trees)
                if (t.Kind == TreeKind.Willow) _blockers.Add(new ShowBlocker(new Vector2(t.Base.X, t.Base.Z), 1.5f, t.Height));   // liễu rủ sát đất: cả tán đều che
            foreach (BushSpot b in _bushes) _blockers.Add(new ShowBlocker(b.Center, b.Radius, b.Radius * 1.5f));
            foreach (GardenZone z in layout.Zones)
                if (z.Type == ZoneType.Bed || z.Type == ZoneType.FoodHut || z.Type == ZoneType.Shop) _blockers.Add(new ShowBlocker(z.Center, z.Type == ZoneType.Bed ? 1.75f : z.Type == ZoneType.Shop ? 1.15f : z.Radius, 3f));
            foreach (DressingSpot d in GardenSpots.Dressing) _blockers.Add(new ShowBlocker(d.At, Math.Max(d.Half.X, d.Half.Y) + 0.08f, d.Height));
            _blockers.Add(new ShowBlocker(Post(1f), 0.45f, 2.4f));
            _blockers.Add(new ShowBlocker(Post(-1f), 0.45f, 2.4f));
            _blockers.Add(new ShowBlocker(GardenSpots.Decor(DecorKind.Bench), 0.65f, 0.9f));
        }

        public IReadOnlyList<ShowBlocker> Blockers => _blockers;

        public Vector2 Min => _layout.Min;

        public Vector2 Max => _layout.Max;

        private static Vector2 Post(float side)
        {
            float a = GardenSpots.DecorYaw(DecorKind.FlowerArch) * (float)Math.PI / 180f;
            return GardenSpots.Decor(DecorKind.FlowerArch) + new Vector2((float)Math.Cos(a), -(float)Math.Sin(a)) * (GardenSpots.ArchHalf * side);
        }

        /// <summary>Bụi gần hộp pháo nhất (-1 = vườn không có bụi chui được). `from` = bé đang đứng đâu: 2 bụi 2 bên xa bằng nhau thì chọn bên gần bé.</summary>
        public int NearestBush(Vector2 from)
        {
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < _bushes.Count; i++)
            {
                float d = Vector2.Distance(_bushes[i].Center, SkyStage.Spot) + 0.5f * Vector2.Distance(_bushes[i].Center, from);
                if (d >= bestD) continue;
                bestD = d;
                best = i;
            }
            return best;
        }

        /// <summary>
        /// Chỗ `spot` nằm đâu. `from` = bé đang đứng đâu, `tall` = bé cao bao nhiêu (m), `bang` = tiếng nổ thứ mấy, `bush` = số bụi, `lantern` = chỗ dưới chân đèn.
        /// </summary>
        public Vector2 At(ShowSpot spot, Vector2 from, float tall, int bang, int bush, bool isLantern, Vector2 lantern)
        {
            Vector2 s = SkyStage.Spot, away = SkyStage.Away, right = SkyStage.Right;
            switch (spot)
            {
                case ShowSpot.Watch: return isLantern ? SkyStage.LanternPetSpot : SkyStage.PetSpot;
                case ShowSpot.Nose: return s + Vector2.Normalize(right * 0.75f - away * 0.55f) * (0.5f + 0.45f * tall);
                case ShowSpot.Far: return s + right * 3.5f - away * 1.5f;
                case ShowSpot.Mid: return s + right * 2f - away * 1.2f;
                case ShowSpot.You: return s - away * 3.6f + right * 0.55f;
                case ShowSpot.Arch: return Behind(Post(-1f), 0.5f + 0.55f * tall);
                case ShowSpot.Bench: return Behind(GardenSpots.Decor(DecorKind.Bench), 0.75f + 0.5f * tall);
                case ShowSpot.Stall:
                {
                    Vector2 shop = _layout.Get(ZoneType.Shop).Center, to = Vector2.Normalize(s - shop);   // nép vào góc sau quầy: đứng hẳn sau lưng quầy thì hàng hóa che mất bé
                    return Inside(shop + new Vector2(to.Y, -to.X) * (1.25f + 0.2f * tall) - to * 0.2f);
                }
                case ShowSpot.Porch: return new Vector2(-5.1f, -0.35f);
                case ShowSpot.Corner: return GardenSpots.BedShelter;
                case ShowSpot.Tree: return TreeBack(from, tall);
                case ShowSpot.Bush: return bush >= 0 ? _bushes[bush].Center : GardenSpots.BedShelter;
                case ShowSpot.BushMouth: return bush >= 0 ? Mouth(_bushes[bush]) : GardenSpots.BedShelter;
                case ShowSpot.Ember: return Ember(bang);
                case ShowSpot.UnderLantern:
                {
                    Vector2 d = lantern - s;   // đèn trôi ra phía hồ: bé theo tới trước vòm hoa thì thôi
                    return s + away * Math.Min(2.6f, Vector2.Dot(d, away)) + right * Vector2.Dot(d, right);
                }
                default: return from;
            }
        }

        /// <summary>Tàn của quả thứ `bang` rơi xuống đâu (ToyShowView vẽ tàn rơi đúng chỗ này).</summary>
        public static Vector2 Ember(int bang) => SkyStage.Spot + SkyStage.Right * (bang % 2 == 1 ? 1.9f : -1.5f) + SkyStage.Away * (bang % 2 == 1 ? 1f : 0.6f);

        /// <summary>Điểm thứ `i` trên vòng chạy quanh hộp pháo.</summary>
        public static Vector2 Lap(int i)
        {
            double a = -i * Math.PI / 3.0 + 0.4;
            return SkyStage.Spot + (SkyStage.Right * (float)Math.Cos(a) + SkyStage.Away * (float)Math.Sin(a)) * 1.75f;
        }

        private static Vector2 Behind(Vector2 thing, float gap) => thing + Vector2.Normalize(thing - SkyStage.Spot) * gap;

        private Vector2 Inside(Vector2 p) => _layout.Clamp(p, 0.65f);

        /// <summary>Miệng bụi quay về phía hộp pháo (chui ra là thấy trời).</summary>
        private Vector2 Mouth(BushSpot b) => Inside(b.Center + Vector2.Normalize(SkyStage.Spot - b.Center) * (b.Radius + 0.35f));

        /// <summary>Sau gốc cây gần nhất. Cây sát rào thì phía khuất nằm ngoài vườn: lách dần sang bên cho tới khi đứng được.</summary>
        private Vector2 TreeBack(Vector2 from, float tall)
        {
            TreeSpot pick = null;
            float best = float.MaxValue;
            foreach (TreeSpot t in _trees)
            {
                var p = new Vector2(t.Base.X, t.Base.Z);
                float d = Vector2.Distance(p, SkyStage.Spot) + 0.5f * Vector2.Distance(p, from);
                if (d >= best) continue;
                best = d;
                pick = t;
            }
            if (pick == null) return GardenSpots.BedShelter;
            var at = new Vector2(pick.Base.X, pick.Base.Z);
            float gap = pick.TrunkRadius + 0.22f + 0.5f * tall;
            Vector2 back = Vector2.Normalize(at - SkyStage.Spot), bestP = Inside(at + back * gap);
            float bestErr = float.MaxValue;
            for (int i = 0; i <= 20; i++)
            {
                double a = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 10.0 * Math.PI / 180.0;
                var dir = new Vector2((float)(back.X * Math.Cos(a) - back.Y * Math.Sin(a)), (float)(back.X * Math.Sin(a) + back.Y * Math.Cos(a)));
                Vector2 p = at + dir * gap;
                float err = Vector2.Distance(p, Inside(p));
                if (err >= bestErr - 1e-4f) continue;
                bestErr = err;
                bestP = Inside(p);
                if (err < 1e-3f) break;
            }
            return bestP;
        }
    }
}
