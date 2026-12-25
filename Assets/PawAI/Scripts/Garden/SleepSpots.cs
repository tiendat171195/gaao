using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Core;
using PawAI.Garden.Scenery;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>
    /// Mặt đất nhìn theo mắt 1 chú mèo tìm chỗ nằm (C# thuần): chỗ nào là cỏ phẳng, khô, trống đủ cho cả thân bé duỗi ra.
    /// Terrain / Trees / Blocks null (vườn phẳng cũ, test) thì chỉ xét khu và đồ đạc trong GardenLayout + GardenSpots.
    /// </summary>
    public sealed class SleepGround
    {
        /// <summary>Nửa thân bé lúc nằm duỗi (m): chỗ nằm phải trống ngần này quanh tâm.</summary>
        public const float BodyRadius = 0.5f;

        /// <summary>Mặt đất dưới thân (cách tâm BodyRadius) được chênh tối đa bấy nhiêu so với chỗ bé đứng: hơn nữa thì hông / đầu lún hoặc hở.</summary>
        public const float MaxBump = 0.035f;

        private readonly GardenLayout _layout;
        private readonly GardenTerrain _terrain;
        private readonly IReadOnlyList<TreeSpot> _trees;
        private readonly List<KeyValuePair<Vector2, float>> _blocks = new List<KeyValuePair<Vector2, float>>();

        public SleepGround(GardenLayout layout, GardenTerrain terrain = null, IReadOnlyList<TreeSpot> trees = null,
                           IReadOnlyList<KeyValuePair<Vector2, float>> blocks = null)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _terrain = terrain;
            _trees = trees;
            if (blocks == null) return;
            foreach (KeyValuePair<Vector2, float> b in blocks)
                if (!IsTree(b.Key)) _blocks.Add(b);   // chân cây trong bản quy hoạch chừa rộng cho tán: ở đây chỉ tránh thân cây, nằm dưới tán được
        }

        private bool IsTree(Vector2 at)
        {
            if (_trees != null)
                foreach (TreeSpot t in _trees)
                    if (Vector2.Distance(at, new Vector2(t.Base.X, t.Base.Z)) < 0.05f) return true;
            return false;
        }

        public GardenLayout Layout => _layout;
        public IReadOnlyList<TreeSpot> Trees => _trees;

        /// <summary>Nằm ngủ ở đây được không: trong rào, ngoài mọi khu, không vướng đồ, cỏ (không phải lối đất / cát / bùn), khô, phẳng.</summary>
        public bool CanLie(Vector2 p)
        {
            if (!_layout.Contains(p, 0.9f)) return false;
            foreach (GardenZone z in _layout.Zones)
                if (Vector2.Distance(p, z.Center) < z.Radius + 0.35f) return false;
            foreach (Vector2 plot in _layout.FarmPlots)
                if (Math.Abs(p.X - plot.X) < 2f && Math.Abs(p.Y - plot.Y) < 0.9f) return false;
            foreach (KeyValuePair<Vector2, float> s in Things)
                if (Vector2.Distance(p, s.Key) < s.Value + BodyRadius) return false;
            foreach (DressingSpot d in GardenSpots.Dressing)
                if (d.Contains(p, BodyRadius)) return false;
            if (GardenSpots.ArchPost(p, BodyRadius)) return false;
            if (_trees != null)
                foreach (TreeSpot t in _trees)
                    if (Vector2.Distance(p, new Vector2(t.Base.X, t.Base.Z)) < t.TrunkRadius + BodyRadius) return false;
            foreach (KeyValuePair<Vector2, float> b in _blocks)
                if (Vector2.Distance(p, b.Key) < b.Value + 0.35f) return false;
            return _terrain == null || Dry(p) && OnGrass(p) && Bump(p) <= MaxBump;
        }

        /// <summary>Cả thân nằm trên cỏ, không vắt ra lối mòn hay nền đất.</summary>
        private bool OnGrass(Vector2 p)
        {
            if (_terrain.MixAt(p).Grass <= 0.55f) return false;
            for (int i = 0; i < 8; i++)
                if (_terrain.MixAt(p + Around(i / 8f, BodyRadius)).Grass <= 0.5f) return false;
            return true;
        }

        private bool Dry(Vector2 p)
        {
            if (GardenTerrain.OnBridge(p, BodyRadius) || _terrain.WaterDepth(p) > 0f || _terrain.InStream(p, out _)) return false;
            for (int i = 0; i < 8; i++)
            {
                Vector2 q = p + Around(i / 8f, 0.7f);
                if (_terrain.WaterDepth(q) > 0f || _terrain.InStream(q, out _)) return false;
            }
            return true;
        }

        /// <summary>Mặt đất gồ ghề tới đâu dưới thân bé (m, so với chỗ bé đứng).</summary>
        public float Bump(Vector2 p)
        {
            if (_terrain == null) return 0f;
            float h = _terrain.HeightAt(p), worst = 0f;
            for (int i = 0; i < 8; i++) worst = Math.Max(worst, Math.Abs(_terrain.HeightAt(p + Around(i / 8f, BodyRadius)) - h));
            return worst;
        }

        internal static Vector2 Around(float turn, float r)
        {
            double a = turn * Math.PI * 2.0;
            return new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * r;
        }

        /// <summary>Đồ chơi, sổ tay, hộp quà, ổ trứng, giỏ quả, ghế: tâm + bán kính.</summary>
        private static readonly KeyValuePair<Vector2, float>[] Things =
        {
            new KeyValuePair<Vector2, float>(GardenSpots.Toy(ToyKind.Ball), 0.25f),
            new KeyValuePair<Vector2, float>(GardenSpots.Toy(ToyKind.Feather), 0.3f),
            new KeyValuePair<Vector2, float>(GardenSpots.Toy(ToyKind.Bubbles), 0.4f),
            new KeyValuePair<Vector2, float>(GardenSpots.BookStand, 0.5f),
            new KeyValuePair<Vector2, float>(GardenSpots.GiftBox, 0.35f),
            new KeyValuePair<Vector2, float>(GardenSpots.EggNest, 0.55f),
            new KeyValuePair<Vector2, float>(GardenSpots.Decor(DecorKind.Bench), 0.95f),
        };
    }

    /// <summary>Bé lúc buồn ngủ: những gì khiến bé chọn chỗ này hay chỗ kia.</summary>
    public struct SleepMind
    {
        public Vector2 PetPos;
        public float Energy;
        public bool Raining;

        /// <summary>0..1 nắng gắt (WeatherService.SunHeatNow).</summary>
        public float SunHeat;

        /// <summary>Đang ốm: không đi xa.</summary>
        public bool Ill;

        /// <summary>Nét bẩm sinh (Quirks.NapSpot = 1): bé mê ghế gỗ; còn lại mê bãi cỏ.</summary>
        public bool BenchLover;

        /// <summary>Chỗ đứng trước ghế gỗ (null = vườn chưa có ghế).</summary>
        public Vector2? Bench;

        /// <summary>Chỗ yêu thích của bé trong vườn (FavoriteRules), null = chưa có.</summary>
        public Vector2? Favorite;

        /// <summary>Bé quen ngủ chỗ nào (trí nhớ dài hạn, −1 ngại .. +1 thích). null = chưa có gì để nhớ.</summary>
        public Func<SleepPlace, float> Liking;
    }

    /// <summary>
    /// Bé buồn ngủ thì nằm đâu (Dat 25/12). Bé tự chọn trong bãi cỏ, bóng cây, ghế gỗ theo trời, độ mệt, nét riêng và thói quen;
    /// KHÔNG BAO GIỜ tự chọn vào chòi (chỉ người chơi chạm 2 lần mới vào). Mưa: chỉ chọn chỗ có che.
    /// </summary>
    public static class SleepSpots
    {
        /// <summary>Che dưới mức này lúc mưa là ướt (WeatherComfort.Cover): bé không nằm đây, đang nằm thì dậy đi chỗ khác.</summary>
        public const float RainCover = 0.3f;

        /// <summary>Khỏe thì chịu đi chừng này mét tới chỗ ưng ý; càng mệt / ốm càng nằm gần.</summary>
        public const float RoamFit = 7f, RoamSpent = 2f;

        /// <summary>Bé đi được bao xa lúc này để tìm chỗ ngủ (m, thang giảm điểm theo quãng đường).</summary>
        public static float Roam(in SleepMind m) => m.Ill ? RoamSpent : RoamSpent + (RoamFit - RoamSpent) * Clamp01((m.Energy - 5f) / 30f);

        /// <summary>Chọn chỗ ngủ. None = không có chỗ nào hợp (bên gọi cho bé nằm ngay tại chỗ).</summary>
        public static SleepSpot Choose(in SleepMind m, SleepGround ground, IRandom rng)
        {
            var spots = new List<SleepSpot>(24);
            var scores = new List<float>(24);
            float roam = Roam(m), hot = Clamp01((m.SunHeat - 0.45f) / 0.35f);
            Vector2 from = m.PetPos;
            Func<SleepPlace, float> liking = m.Liking;
            bool raining = m.Raining;

            void Add(SleepPlace place, Vector2 at, float want)
            {
                if (raining && Cover(at, ground, place) < RainCover) return;
                float near = (float)Math.Exp(-Vector2.Distance(from, at) / roam);
                float like = liking != null ? Math.Max(-1f, Math.Min(1f, liking(place))) : 0f;
                float s = want * near * (1f + (like > 0f ? 2.2f : 0.9f) * like);   // chỗ quen ngủ ngon kéo mạnh, chỗ ngại thì né bớt chứ không bỏ hẳn
                if (s <= 0f) return;
                spots.Add(new SleepSpot(place, at));
                scores.Add(s);
            }

            // bãi cỏ: ngay chỗ đang đứng (nằm vật ra luôn), hoặc vài đám cỏ quanh đó. Nắng gắt thì ngại nằm giữa nắng.
            if (!raining)
            {
                float open = (m.BenchLover ? 0.8f : 1.2f) * (1f - 0.75f * hot);
                if (ground.CanLie(from)) Add(SleepPlace.Grass, from, 0.35f * open);
                int found = 0;
                for (int i = 0; i < 40 && found < 6; i++)
                {
                    Vector2 p = ground.Layout.Clamp(from + SleepGround.Around((float)rng.NextDouble(), 0.8f + (float)rng.NextDouble() * roam), 1f);
                    if (!ground.CanLie(p)) continue;
                    found++;
                    Add(SleepPlace.Grass, p, 0.3f * open);
                }
                if (m.Favorite.HasValue && ground.CanLie(m.Favorite.Value)) Add(SleepPlace.Grass, m.Favorite.Value, 0.9f * open);
                if (m.Bench.HasValue) Add(SleepPlace.Bench, m.Bench.Value, (m.BenchLover ? 3.2f : 1.2f) * (1f - 0.4f * hot));
            }

            // dưới tán cây: mưa thì là chỗ chính, nắng gắt thì mát, ngày thường cũng hay
            IReadOnlyList<TreeSpot> trees = ground.Trees;
            if (trees != null)
                foreach (TreeSpot t in trees)
                {
                    if (t == null || t.CanopyRadius < 0.9f) continue;
                    var root = new Vector2(t.Base.X, t.Base.Z);
                    if (Vector2.Distance(root, from) > 18f) continue;
                    float r = Math.Max(t.TrunkRadius + SleepGround.BodyRadius + 0.05f, t.CanopyRadius * 0.4f);
                    Vector2 to = from - root;
                    float turn = to.LengthSquared() > 1e-4f ? (float)(Math.Atan2(to.Y, to.X) / (Math.PI * 2.0)) : -0.25f;
                    for (int k = 0; k < 8; k++)   // phía bé đang đứng trước, vướng thì vòng dần quanh gốc
                    {
                        Vector2 p = root + SleepGround.Around(turn + (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) / 8f, r);
                        if (!ground.CanLie(p)) continue;
                        Add(SleepPlace.Tree, p, raining ? 1.5f : 0.45f + 1.8f * hot);
                        break;
                    }
                }

            if (raining) Add(SleepPlace.Porch, GardenSpots.BedShelter, 0.5f);   // xa mọi gốc cây: nép trước cửa chòi, chỗ bé vẫn trú mưa (không vào trong)

            if (spots.Count == 0) return default;
            float sum = 0f;
            foreach (float s in scores) sum += s;
            float roll = (float)rng.NextDouble() * sum;
            for (int i = 0; i < spots.Count; i++)
                if ((roll -= scores[i]) <= 0f) return spots[i];
            return spots[spots.Count - 1];
        }

        /// <summary>
        /// Đang ngủ ngoài trời mà mưa xuống (chỗ nằm không che): true = bé thức giấc, đi tìm chỗ khô ngủ tiếp. Trong chòi thì không bao giờ.
        /// </summary>
        public static bool RainedOut(SleepPlace place, Vector2 at, bool raining, SleepGround ground) =>
            raining && place != SleepPlace.Hut && place != SleepPlace.None && Cover(at, ground, place) < RainCover - 0.1f;

        private static float Cover(Vector2 at, SleepGround ground, SleepPlace place) =>
            place == SleepPlace.Hut || place == SleepPlace.Porch ? 1f
            : WeatherComfort.Cover(at, ground.Trees, ground.Layout.Get(ZoneType.Bed)?.UsePoint);

        /// <summary>Gọi tên chỗ ngủ ("… đang ngủ say trên ghế gỗ").</summary>
        public static string Where(SleepPlace p)
        {
            switch (p)
            {
                case SleepPlace.Grass: return "trên bãi cỏ";
                case SleepPlace.Tree: return "dưới bóng cây";
                case SleepPlace.Bench: return "trên ghế gỗ";
                case SleepPlace.Porch: return "trước cửa chòi";
                case SleepPlace.Hut: return "trong chòi";
                default: return "trong vườn";
            }
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
