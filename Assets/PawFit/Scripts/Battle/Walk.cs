using System;
using System.Collections.Generic;
using System.Globalization;
using PawFit.Core;
using PawFit.Pet;

namespace PawFit.Battle
{
    /// <summary>Số liệu đi dạo — GDD G30 (chỉnh ở đây, không phải sửa code).</summary>
    public sealed class WalkConfig
    {
        public float TickSeconds = 1f / 30f;

        /// <summary>Bãi cỏ tròn bán kính bấy nhiêu mét (cùng cỡ bãi săn quái, nhìn từ trên xuống, màn dọc).</summary>
        public float ArenaRadius = 6f;
        public float PetSize = 0.4f;

        /// <summary>Đi dạo thong thả (chậm hơn lúc săn quái 3,4 m/s).</summary>
        public float MoveSpeed = 3f;
        public float StillBelow = 0.15f;

        /// <summary>1 lượt dạo dài bấy nhiêu giây (bé thấm mệt thì về).</summary>
        public float Duration = 75f;

        // ---- đồ trên bãi ----
        public int StartItems = 7;
        public int MaxItems = 9;
        public float SpawnEvery = 5f;

        /// <summary>Tỉ lệ đồ mới mọc ra: hoa / Coin / quả mọng / hạt giống / chỗ đánh hơi.</summary>
        public float[] ItemWeights = { 38f, 20f, 16f, 9f, 17f };

        /// <summary>Bé đi qua cách đồ bấy nhiêu mét thì nhặt.</summary>
        public float PickRadius = 0.75f;

        /// <summary>Đồng Coin rơi trên cỏ: CoinMin..CoinMax (+ chỉ số nơi đi dạo: nơi xa nhiều hơn).</summary>
        public int CoinMin = 1;
        public int CoinMax = 3;

        /// <summary>Chỗ đánh hơi: bé đứng yên gần đó bấy nhiêu giây thì đào lên hạt giống (SniffSeedChance) hoặc Coin.</summary>
        public float SniffReach = 0.95f;
        public float SniffSeconds = 1.2f;
        public float SniffSeedChance = 0.5f;
        public int SniffCoinMin = 3;
        public int SniffCoinMax = 6;

        // ---- bướm + bạn nhỏ ----
        public int Butterflies = 2;
        public float ButterflyReach = 0.8f;
        public float ButterflySpeed = 1.2f;
        public float ButterflyRespawn = 6f;

        /// <summary>Mỗi lượt dạo có FriendChance gặp bạn nhỏ sống ở đó (xuất hiện trong khoảng FriendAtMin..FriendAtMax giây).</summary>
        public float FriendChance = 0.65f;
        public float FriendAtMin = 12f;
        public float FriendAtMax = 35f;
        public float FriendReach = 1.3f;
        public float FriendSpeed = 1.1f;

        /// <summary>Bạn nhỏ ở lại bấy nhiêu giây rồi đi mất (gặp rồi thì ở thêm FriendAfterMeet giây). Gặp được: bạn tặng FriendCoins Coin.</summary>
        public float FriendStay = 16f;
        public float FriendAfterMeet = 3f;
        public int FriendCoins = 3;

        // ---- về nhà ----
        /// <summary>Mỗi ngày bé đi dạo tối đa bấy nhiêu lượt (bé cũng cần nghỉ).</summary>
        public int WalksPerDay = 3;
        public float MinEnergy = 15f;
        public float EnergyCost = 6f;
        public float SatietyCost = 4f;

        /// <summary>Đi dạo xong bé vui hẳn: +Mood (về sớm hơn FullMoodAfter giây thì vui ít hơn).</summary>
        public float Mood = 12f;
        public float FullMoodAfter = 30f;
        public float BerryMood = 3f;
        public float BerrySatiety = 4f;
        public float ButterflyMood = 2f;

        /// <summary>Mỗi mét đi được bấy nhiêu điểm Tốc độ (vẫn theo trần điểm tập mỗi ngày).</summary>
        public float SpeedPerMeter = 0.04f;

        /// <summary>Ép được loài hoa mới vào sổ: thưởng thêm bấy nhiêu Coin.</summary>
        public int NewFlowerCoins = 5;
    }

    public enum WalkItemKind { Flower = 0, Coin = 1, Berry = 2, Seed = 3, Sniff = 4, Butterfly = 5, Friend = 6 }

    /// <summary>1 thứ trên bãi cỏ. Value: loài hoa / số Coin / loại hạt (CropKind) / nơi của bạn nhỏ.</summary>
    public sealed class WalkItem
    {
        public int Id;
        public WalkItemKind Kind;
        public float X, Y;
        public int Value;
        public bool Alive = true;
        public float Age;

        /// <summary>Chỗ đánh hơi: đào được bao nhiêu phần (0..1). Đào lên: hạt (SniffSeed) hay Coin.</summary>
        public float Sniff01;
        public bool SniffSeed;

        /// <summary>Bướm / bạn nhỏ: hướng + đích đang đi tới; bạn nhỏ: đã gặp chưa, còn ở lại bao lâu.</summary>
        public float VX, VY, TargetX, TargetY;
        public bool Met;
        public float StayLeft;
        public bool Leaving;
    }

    public enum WalkEventKind { Picked = 0, SniffStart = 1, Dug = 2, FriendArrived = 3, FriendMet = 4, FriendLeft = 5, Butterfly = 6, Spawned = 7, TimeUp = 8 }

    public struct WalkEvent
    {
        public WalkEventKind Kind;
        public int Item;
        public WalkItemKind ItemKind;
        public int Value;

        /// <summary>Chỗ đánh hơi đào lên hạt (true) hay Coin.</summary>
        public bool Seed;
        public float X, Y;
    }

    /// <summary>Đồ nhặt được trong 1 lượt dạo (cộng khi về nhà).</summary>
    public sealed class WalkLoot
    {
        public int Coins;
        public readonly int[] Seeds = new int[4];
        public readonly int[] Flowers = new int[WalkPlaces.FlowerCount];
        public int Berries;
        public int Butterflies;
        public int Sniffs;
        public bool FriendMet;

        public int FlowerTotal
        {
            get
            {
                int n = 0;
                foreach (int f in Flowers) n += f;
                return n;
            }
        }

        public int SeedTotal => Seeds[0] + Seeds[1] + Seeds[2] + Seeds[3];

        /// <summary>Số món nhặt được (hoa + Coin rơi + quả mọng + hạt + chỗ đào + bạn nhỏ).</summary>
        public int Found;
    }

    /// <summary>
    /// 1 lượt đi dạo (Phase 12.4, C# thuần, chạy theo bước cố định như săn quái): KHÔNG có quái, không có máu.
    /// Kéo cần điều khiển dắt bé đi quanh bãi cỏ: đi qua hoa / Coin / quả mọng / hạt là nhặt; đứng yên cạnh chỗ đất lấp lánh
    /// thì bé tự đánh hơi rồi đào lên quà; chạm bướm = bé vờn bướm; đôi khi gặp bạn nhỏ sống ở đó (tới gần để chào).
    /// Hết giờ (hoặc bấm về nhà) thì <see cref="Done"/>. Cùng seed + cùng lệnh = cùng diễn biến.
    /// </summary>
    public sealed class WalkSimulation
    {
        private readonly WalkConfig _cfg;
        private readonly SeededRandom _rng;
        private readonly List<WalkItem> _items = new List<WalkItem>();
        private readonly float[] _butterflyBack;
        private float _moveX, _moveY;
        private float _spawnT;
        private float _friendAt = -1f;
        private bool _friendSpawned;
        private int _nextId = 1;

        public WalkSimulation(int place, ulong seed, WalkConfig cfg = null)
        {
            _cfg = cfg ?? new WalkConfig();
            Place = Math.Max(0, Math.Min(WalkPlaces.Count - 1, place));
            _rng = new SeededRandom(seed, 61UL);
            FaceY = 1f;
            for (int i = 0; i < _cfg.StartItems; i++) Spawn(false);
            _butterflyBack = new float[Math.Max(0, _cfg.Butterflies)];
            for (int i = 0; i < _butterflyBack.Length; i++) SpawnButterfly(false);
            if (_rng.NextDouble() < _cfg.FriendChance)
                _friendAt = _cfg.FriendAtMin + (float)_rng.NextDouble() * Math.Max(0f, _cfg.FriendAtMax - _cfg.FriendAtMin);
        }

        public WalkConfig Config => _cfg;
        public int Place { get; }
        public WalkPlaceDef Def => WalkPlaces.Def(Place);

        public float PetX { get; private set; }
        public float PetY { get; private set; }
        public float FaceX { get; private set; }
        public float FaceY { get; private set; }
        public bool Moving { get; private set; }

        /// <summary>Bé đang đứng đánh hơi chỗ nào (Id), 0 = không.</summary>
        public int Sniffing { get; private set; }

        /// <summary>Quãng đường bé đã đi (mét).</summary>
        public float Meters { get; private set; }

        public float Time { get; private set; }
        public float TimeLeft => Math.Max(0f, _cfg.Duration - Time);
        public bool Done { get; private set; }

        /// <summary>Lượt này có bạn nhỏ ghé không (đã định từ đầu theo seed).</summary>
        public bool FriendComing => _friendAt >= 0f;

        public IReadOnlyList<WalkItem> Items => _items;
        public readonly List<WalkEvent> Events = new List<WalkEvent>();
        public readonly WalkLoot Loot = new WalkLoot();

        public WalkItem Find(int id)
        {
            foreach (WalkItem it in _items)
                if (it.Id == id) return it;
            return null;
        }

        /// <summary>Cần điều khiển (View gọi mỗi frame). Dài hơn 1 thì tự thu về 1.</summary>
        public void SetMove(float x, float y)
        {
            float m = (float)Math.Sqrt(x * x + y * y);
            if (m > 1f)
            {
                x /= m;
                y /= m;
            }
            _moveX = x;
            _moveY = y;
        }

        /// <summary>Bấm "về nhà" sớm.</summary>
        public void Finish() => Done = true;

        public void Step()
        {
            Events.Clear();
            if (Done) return;
            float dt = _cfg.TickSeconds;
            Time += dt;
            MovePet(dt);
            foreach (WalkItem it in _items) it.Age += dt;
            UpdateButterflies(dt);
            UpdateFriend(dt);
            Collect(dt);
            _spawnT += dt;
            if (_spawnT >= _cfg.SpawnEvery)
            {
                _spawnT = 0f;
                if (CountGround() < _cfg.MaxItems) Spawn(true);
            }
            _items.RemoveAll(it => !it.Alive);
            if (Time >= _cfg.Duration)
            {
                Done = true;
                Events.Add(new WalkEvent { Kind = WalkEventKind.TimeUp, X = PetX, Y = PetY });
            }
        }

        private void MovePet(float dt)
        {
            float stick = (float)Math.Sqrt(_moveX * _moveX + _moveY * _moveY);
            Moving = stick >= _cfg.StillBelow;
            if (!Moving) return;
            float speed = _cfg.MoveSpeed * Math.Min(1f, stick);
            float x0 = PetX, y0 = PetY;
            float x = PetX + _moveX / stick * speed * dt, y = PetY + _moveY / stick * speed * dt;
            Clamp(ref x, ref y, _cfg.PetSize);
            PetX = x;
            PetY = y;
            FaceX = _moveX / stick;
            FaceY = _moveY / stick;
            Meters += Dist(x0, y0, x, y);
        }

        private void Collect(float dt)
        {
            int sniffing = 0;
            foreach (WalkItem it in _items)
            {
                if (!it.Alive) continue;
                float d = Dist(it.X, it.Y, PetX, PetY);
                switch (it.Kind)
                {
                    case WalkItemKind.Flower:
                    case WalkItemKind.Coin:
                    case WalkItemKind.Berry:
                    case WalkItemKind.Seed:
                        if (d <= _cfg.PickRadius) Pick(it);
                        break;
                    case WalkItemKind.Sniff:
                        if (Moving || d > _cfg.SniffReach || sniffing != 0) break;
                        sniffing = it.Id;
                        if (it.Sniff01 <= 0f) Emit(WalkEventKind.SniffStart, it);
                        it.Sniff01 += dt / Math.Max(0.05f, _cfg.SniffSeconds);
                        if (it.Sniff01 >= 1f) Dig(it);
                        break;
                    case WalkItemKind.Butterfly:
                        if (d > _cfg.ButterflyReach) break;
                        it.Alive = false;
                        Loot.Butterflies++;
                        Emit(WalkEventKind.Butterfly, it);
                        for (int i = 0; i < _butterflyBack.Length; i++)
                            if (_butterflyBack[i] <= 0f)
                            {
                                _butterflyBack[i] = _cfg.ButterflyRespawn;
                                break;
                            }
                        break;
                    case WalkItemKind.Friend:
                        if (it.Met || it.Leaving || d > _cfg.FriendReach) break;
                        it.Met = true;
                        it.StayLeft = _cfg.FriendAfterMeet;
                        Loot.FriendMet = true;
                        Loot.Coins += _cfg.FriendCoins;
                        Loot.Found++;
                        Emit(WalkEventKind.FriendMet, it);
                        break;
                }
            }
            Sniffing = sniffing;
        }

        private void Pick(WalkItem it)
        {
            it.Alive = false;
            Loot.Found++;
            switch (it.Kind)
            {
                case WalkItemKind.Flower: Loot.Flowers[it.Value]++; break;
                case WalkItemKind.Coin: Loot.Coins += it.Value; break;
                case WalkItemKind.Berry: Loot.Berries++; break;
                case WalkItemKind.Seed: Loot.Seeds[it.Value]++; break;
            }
            Emit(WalkEventKind.Picked, it);
        }

        private void Dig(WalkItem it)
        {
            it.Alive = false;
            Loot.Sniffs++;
            Loot.Found++;
            if (it.SniffSeed) Loot.Seeds[it.Value]++;
            else Loot.Coins += it.Value;
            var e = new WalkEvent { Kind = WalkEventKind.Dug, Item = it.Id, ItemKind = it.Kind, Value = it.Value, Seed = it.SniffSeed, X = it.X, Y = it.Y };
            Events.Add(e);
        }

        // ------------------------------------------------------------------ bướm + bạn nhỏ

        private void UpdateButterflies(float dt)
        {
            for (int i = 0; i < _butterflyBack.Length; i++)
            {
                if (_butterflyBack[i] <= 0f) continue;
                _butterflyBack[i] -= dt;
                if (_butterflyBack[i] <= 0f) SpawnButterfly(true);
            }
            foreach (WalkItem b in _items)
            {
                if (b.Kind != WalkItemKind.Butterfly || !b.Alive) continue;
                float ang = (float)Math.Atan2(b.VY, b.VX) + ((float)_rng.NextDouble() - 0.5f) * 3f * dt;
                float r2 = b.X * b.X + b.Y * b.Y, lim = _cfg.ArenaRadius - 1f;
                if (r2 > lim * lim)   // sát mép: lượn vào giữa
                {
                    float inward = (float)Math.Atan2(-b.Y, -b.X);
                    ang += Wrap(inward - ang) * Math.Min(1f, 2f * dt);
                }
                b.VX = (float)Math.Cos(ang) * _cfg.ButterflySpeed;
                b.VY = (float)Math.Sin(ang) * _cfg.ButterflySpeed;
                b.X += b.VX * dt;
                b.Y += b.VY * dt;
                Clamp(ref b.X, ref b.Y, 0.3f);
            }
        }

        private void UpdateFriend(float dt)
        {
            if (!_friendSpawned && _friendAt >= 0f && Time >= _friendAt)
            {
                _friendSpawned = true;
                float a = (float)(_rng.NextDouble() * Math.PI * 2.0);
                var f = new WalkItem
                {
                    Id = _nextId++, Kind = WalkItemKind.Friend, Value = Place, StayLeft = _cfg.FriendStay,
                    X = (float)Math.Cos(a) * (_cfg.ArenaRadius - 0.4f), Y = (float)Math.Sin(a) * (_cfg.ArenaRadius - 0.4f),
                };
                PickFriendTarget(f);
                _items.Add(f);
                Emit(WalkEventKind.FriendArrived, f);
            }
            foreach (WalkItem f in _items)
            {
                if (f.Kind != WalkItemKind.Friend || !f.Alive) continue;
                f.StayLeft -= dt;
                if (!f.Leaving && f.StayLeft <= 0f)   // về nhà: chạy ra mép bãi
                {
                    f.Leaving = true;
                    float d = Math.Max(1e-3f, (float)Math.Sqrt(f.X * f.X + f.Y * f.Y));
                    f.TargetX = f.X / d * (_cfg.ArenaRadius + 0.5f);
                    f.TargetY = f.Y / d * (_cfg.ArenaRadius + 0.5f);
                }
                if (f.Met && !f.Leaving)   // đã gặp: đứng cạnh bé
                {
                    f.TargetX = PetX + 0.9f;
                    f.TargetY = PetY;
                }
                float dx = f.TargetX - f.X, dy = f.TargetY - f.Y, dist = (float)Math.Sqrt(dx * dx + dy * dy);
                float step = _cfg.FriendSpeed * (f.Leaving ? 1.6f : 1f) * dt;
                if (dist <= step)
                {
                    f.X = f.TargetX;
                    f.Y = f.TargetY;
                    if (f.Leaving)
                    {
                        f.Alive = false;
                        Emit(WalkEventKind.FriendLeft, f);
                    }
                    else if (!f.Met) PickFriendTarget(f);
                }
                else
                {
                    f.X += dx / dist * step;
                    f.Y += dy / dist * step;
                    f.VX = dx / dist;
                    f.VY = dy / dist;
                }
            }
        }

        private void PickFriendTarget(WalkItem f)
        {
            float a = (float)(_rng.NextDouble() * Math.PI * 2.0);
            float r = (float)Math.Sqrt(_rng.NextDouble()) * (_cfg.ArenaRadius - 1.5f);
            f.TargetX = (float)Math.Cos(a) * r;
            f.TargetY = (float)Math.Sin(a) * r;
        }

        // ------------------------------------------------------------------ mọc đồ

        private int CountGround()
        {
            int n = 0;
            foreach (WalkItem it in _items)
                if (it.Alive && it.Kind <= WalkItemKind.Sniff) n++;
            return n;
        }

        private void Spawn(bool announce)
        {
            float[] w = _cfg.ItemWeights;
            float total = 0f;
            for (int i = 0; i < w.Length && i <= (int)WalkItemKind.Sniff; i++) total += Math.Max(0f, w[i]);
            double roll = _rng.NextDouble() * total;
            var kind = WalkItemKind.Flower;
            for (int i = 0; i < w.Length && i <= (int)WalkItemKind.Sniff; i++)
            {
                roll -= Math.Max(0f, w[i]);
                if (roll < 0) { kind = (WalkItemKind)i; break; }
            }
            var it = new WalkItem { Id = _nextId++, Kind = kind };
            switch (kind)
            {
                case WalkItemKind.Flower: it.Value = Place * WalkPlaces.FlowersPerPlace + _rng.Next(WalkPlaces.FlowersPerPlace); break;
                case WalkItemKind.Coin: it.Value = _rng.Range(_cfg.CoinMin, _cfg.CoinMax + 1) + Place; break;
                case WalkItemKind.Seed: it.Value = RollCrop(); break;
                case WalkItemKind.Sniff:
                    it.SniffSeed = _rng.NextDouble() < _cfg.SniffSeedChance;
                    it.Value = it.SniffSeed ? RollCrop() : _rng.Range(_cfg.SniffCoinMin, _cfg.SniffCoinMax + 1) + Place;
                    break;
            }
            PlaceItem(it);
            _items.Add(it);
            if (announce) Emit(WalkEventKind.Spawned, it);
        }

        /// <summary>Hạt giống: nơi gần nhà chỉ có dâu tây / cà rốt, càng đi xa càng có hạt quý (việt quất, bí ngô).</summary>
        private int RollCrop() => _rng.Next(Math.Min(4, 2 + Place));

        private void SpawnButterfly(bool announce)
        {
            float a = (float)(_rng.NextDouble() * Math.PI * 2.0);
            var b = new WalkItem { Id = _nextId++, Kind = WalkItemKind.Butterfly, VX = (float)Math.Cos(a + 2f), VY = (float)Math.Sin(a + 2f) };
            PlaceItem(b);
            _items.Add(b);
            if (announce) Emit(WalkEventKind.Spawned, b);
        }

        /// <summary>Chỗ trống: trong bãi, không sát bé, không chồng lên đồ khác.</summary>
        private void PlaceItem(WalkItem it)
        {
            for (int tries = 0; tries < 24; tries++)
            {
                float a = (float)(_rng.NextDouble() * Math.PI * 2.0);
                float r = 1.2f + (float)Math.Sqrt(_rng.NextDouble()) * (_cfg.ArenaRadius - 1.9f);
                float x = (float)Math.Cos(a) * r, y = (float)Math.Sin(a) * r;
                it.X = x;
                it.Y = y;
                if (Dist(x, y, PetX, PetY) < 1.6f) continue;
                bool clash = false;
                foreach (WalkItem o in _items)
                    if (o.Alive && Dist(x, y, o.X, o.Y) < 0.9f)
                    {
                        clash = true;
                        break;
                    }
                if (!clash) return;
            }
        }

        private void Emit(WalkEventKind kind, WalkItem it) =>
            Events.Add(new WalkEvent { Kind = kind, Item = it.Id, ItemKind = it.Kind, Value = it.Value, Seed = it.SniffSeed, X = it.X, Y = it.Y });

        private void Clamp(ref float x, ref float y, float size)
        {
            float r = _cfg.ArenaRadius - size;
            float d2 = x * x + y * y;
            if (d2 <= r * r) return;
            float d = (float)Math.Sqrt(d2);
            x = x / d * r;
            y = y / d * r;
        }

        private static float Dist(float ax, float ay, float bx, float by)
        {
            float dx = ax - bx, dy = ay - by;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        private static float Wrap(float a)
        {
            while (a > Math.PI) a -= (float)(Math.PI * 2.0);
            while (a < -Math.PI) a += (float)(Math.PI * 2.0);
            return a;
        }
    }

    /// <summary>"Người chơi" tự động để test + cân bằng: đi tới món gần nhất, ưu tiên chào bạn nhỏ, đứng yên đào chỗ đánh hơi.</summary>
    public sealed class WalkBot
    {
        private readonly SeededRandom _rng;
        private readonly float _skill;

        /// <param name="skill">0..1: người chơi càng giỏi càng ít lượn lờ.</param>
        public WalkBot(float skill, ulong seed)
        {
            _skill = Math.Max(0f, Math.Min(1f, skill));
            _rng = new SeededRandom(seed, 19UL);
        }

        public void Act(WalkSimulation sim)
        {
            WalkItem best = null;
            float bestScore = float.MaxValue;
            foreach (WalkItem it in sim.Items)
            {
                if (!it.Alive || (it.Kind == WalkItemKind.Friend && (it.Met || it.Leaving))) continue;
                float d = (float)Math.Sqrt((it.X - sim.PetX) * (it.X - sim.PetX) + (it.Y - sim.PetY) * (it.Y - sim.PetY));
                float score = it.Kind == WalkItemKind.Friend ? d * 0.3f : it.Kind == WalkItemKind.Butterfly ? d * 1.6f : d;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = it;
                }
            }
            if (best == null)
            {
                sim.SetMove(0f, 0f);
                return;
            }
            float dx = best.X - sim.PetX, dy = best.Y - sim.PetY, dist = (float)Math.Sqrt(dx * dx + dy * dy);
            if (best.Kind == WalkItemKind.Sniff && dist <= sim.Config.SniffReach * 0.8f)
            {
                sim.SetMove(0f, 0f);   // đứng yên cho bé đánh hơi
                return;
            }
            float wobble = (1f - _skill) * 0.9f;
            float jx = ((float)_rng.NextDouble() - 0.5f) * wobble, jy = ((float)_rng.NextDouble() - 0.5f) * wobble;
            sim.SetMove(dx / Math.Max(1e-3f, dist) + jx, dy / Math.Max(1e-3f, dist) + jy);
        }

        /// <summary>Đi hết 1 lượt dạo.</summary>
        public static void Play(WalkSimulation sim, WalkBot bot)
        {
            int guard = (int)(sim.Config.Duration / sim.Config.TickSeconds) + 10;
            while (!sim.Done && guard-- > 0)
            {
                bot.Act(sim);
                sim.Step();
            }
        }
    }

    /// <summary>Kết quả 1 lượt dạo (thẻ kết quả khi về nhà).</summary>
    public sealed class WalkResult
    {
        public int Place;
        public float Seconds;
        public float Meters;

        /// <summary>Tổng Coin (nhặt + đào + bạn tặng + thưởng loài hoa mới).</summary>
        public int Coins;
        public int[] Seeds = new int[4];
        public int[] Flowers = new int[WalkPlaces.FlowerCount];
        public List<int> NewFlowers = new List<int>();
        public int Berries;
        public int Butterflies;
        public int Sniffs;
        public bool FriendMet;
        public bool NewFriend;
        public int FriendMeets;
        public bool NewPlace;
        public float MoodGained;
        public float SpeedGained;
        public int Found;

        /// <summary>Các dòng của thẻ kết quả.</summary>
        public List<string> Lines()
        {
            WalkPlaceDef p = WalkPlaces.Def(Place);
            var lines = new List<string>();
            int flowers = 0;
            foreach (int f in Flowers) flowers += f;
            if (flowers > 0)
            {
                var parts = new List<string>();
                for (int i = 0; i < Flowers.Length; i++)
                    if (Flowers[i] > 0) parts.Add(Flowers[i] + " " + WalkPlaces.FlowerName(i));
                lines.Add("Hoa: " + string.Join(", ", parts));
            }
            foreach (int f in NewFlowers) lines.Add("Loài hoa mới ép vào sổ: " + WalkPlaces.FlowerName(f) + "!");
            int seeds = Seeds[0] + Seeds[1] + Seeds[2] + Seeds[3];
            if (seeds > 0)
            {
                var parts = new List<string>();
                for (int i = 0; i < 4; i++)
                    if (Seeds[i] > 0) parts.Add(Seeds[i] + " hạt " + CropNames.Of((CropKind)i));
                lines.Add("Hạt giống: " + string.Join(", ", parts) + " (đã cất vào vườn rau)");
            }
            if (Coins > 0) lines.Add("+" + Coins + " Coin");
            if (Berries > 0) lines.Add("Bé ăn " + Berries + " quả mọng dọc đường");
            if (Butterflies > 0) lines.Add("Vờn " + Butterflies + " chú bướm");
            if (FriendMet)
                lines.Add(NewFriend ? "Bé kết bạn với " + p.Friend + "!" : "Gặp lại " + p.Friend + " (lần thứ " + FriendMeets + ")");
            lines.Add("Đi " + Meters.ToString("0", CultureInfo.InvariantCulture) + " m · vui +" + MoodGained.ToString("0", CultureInfo.InvariantCulture) +
                      (SpeedGained > 0.05f ? " · Tốc độ +" + SpeedGained.ToString("0.#", CultureInfo.InvariantCulture) : ""));
            return lines;
        }
    }

    /// <summary>
    /// Đi dạo cùng bé (Phase 12.4, C# thuần) — chơi thư giãn cho người thích chăm bé, không đánh nhau:
    /// 5 nơi đi dạo mở dần theo tình thân, mỗi ngày tối đa vài lượt. Về nhà: Coin vào ví, hạt vào vườn rau, hoa ép vào sổ
    /// (loài mới thêm Coin), bạn nhỏ vào danh bạ của bé, bé vui + điểm Tốc độ (đi nhiều = tập chạy), tình thân + nhiệm vụ ngày.
    /// </summary>
    public sealed class WalkService
    {
        private readonly PetService _pets;
        private readonly EvolutionService _evo;
        private readonly HealthService _health;
        private readonly ITimeProvider _time;
        private readonly EventBus _bus;
        private readonly ICoinWallet _wallet;
        private readonly ISeedBag _seeds;
        private readonly WalkConfig _cfg;
        private readonly Func<DateTime, DateTime> _toLocal;
        private readonly ILog _log;

        public WalkService(PetService pets, EvolutionService evo, HealthService health, ITimeProvider time, EventBus bus, ICoinWallet wallet = null,
                           ISeedBag seeds = null, WalkConfig cfg = null, Func<DateTime, DateTime> toLocal = null, ILog log = null)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _evo = evo ?? throw new ArgumentNullException(nameof(evo));
            _health = health ?? throw new ArgumentNullException(nameof(health));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _wallet = wallet;
            _seeds = seeds;
            _cfg = cfg ?? new WalkConfig();
            _toLocal = toLocal ?? (utc => utc.ToLocalTime());
            _log = log;
        }

        public WalkConfig Config => _cfg;

        public int BondLevel => BondRules.Level(_pets.Bond, _pets.Config.Bond);

        public bool IsUnlocked(int place) => WalkPlaces.Unlocked(place, BondLevel);

        private string Today => _toLocal(_time.UtcNow).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        public int WalksLeftToday
        {
            get
            {
                BondData b = _pets.Bond;
                if (b == null) return 0;
                return b.WalkDay == Today ? Math.Max(0, _cfg.WalksPerDay - b.WalksToday) : _cfg.WalksPerDay;
            }
        }

        public bool CanStart(int place, out string why)
        {
            why = null;
            PetData p = _pets.Current;
            if (p == null) why = "không có thú";
            else if (place < 0 || place >= WalkPlaces.Count) why = "không có nơi này";
            else if (!IsUnlocked(place)) why = "thân hơn nữa (" + BondRules.Title(WalkPlaces.Def(place).BondLevel) + ") mới đi tới " + WalkPlaces.Def(place).Name;
            else if (p.IsSleeping) why = "bé đang ngủ";
            else if (_health.IsIll) why = "bé đang ốm, khỏi rồi đi dạo nhé";
            else if (p.Needs.Energy < _cfg.MinEnergy) why = "bé mệt rồi, cho bé ngủ đã";
            else if (WalksLeftToday <= 0) why = "hôm nay bé đi dạo đủ rồi, mai đi tiếp nhé";
            return why == null;
        }

        /// <summary>Bắt đầu 1 lượt dạo. Không được thì null (xem <see cref="CanStart"/>).</summary>
        public WalkSession Start(int place, ulong seed) => CanStart(place, out _) ? new WalkSession(this, place, seed) : null;

        // ---- sổ hoa + bạn bè (sổ tay của bé) ----

        public int FlowerCount(int species)
        {
            WalkData w = _pets.Walk;
            return w != null && species >= 0 && species < w.Flowers.Count ? w.Flowers[species] : 0;
        }

        /// <summary>Đã ép được bao nhiêu loài hoa (trên tổng WalkPlaces.FlowerCount).</summary>
        public int SpeciesFound
        {
            get
            {
                int n = 0;
                for (int i = 0; i < WalkPlaces.FlowerCount; i++)
                    if (FlowerCount(i) > 0) n++;
                return n;
            }
        }

        /// <summary>Bé đã gặp bạn nhỏ ở nơi `place` bao nhiêu lần.</summary>
        public int FriendMeets(int place)
        {
            BondData b = _pets.Bond;
            return b != null && place >= 0 && place < b.Friends.Count ? b.Friends[place] : 0;
        }

        public int FriendsMade
        {
            get
            {
                int n = 0;
                for (int i = 0; i < WalkPlaces.Count; i++)
                    if (FriendMeets(i) > 0) n++;
                return n;
            }
        }

        /// <summary>Về nhà: cộng hết phần thưởng, ghi sổ, báo tình thân + nhiệm vụ ngày.</summary>
        internal WalkResult Apply(WalkSimulation sim)
        {
            WalkLoot loot = sim.Loot;
            var r = new WalkResult
            {
                Place = sim.Place, Seconds = sim.Time, Meters = sim.Meters, Berries = loot.Berries, Butterflies = loot.Butterflies,
                Sniffs = loot.Sniffs, FriendMet = loot.FriendMet, Found = loot.Found,
            };
            Array.Copy(loot.Seeds, r.Seeds, 4);
            Array.Copy(loot.Flowers, r.Flowers, r.Flowers.Length);
            BondData b = _pets.Bond;
            WalkData w = _pets.Walk;
            DateTime now = _time.UtcNow;
            if (b == null || w == null) return r;   // bé mất giữa đường (không xảy ra trong game thật)

            string today = Today;
            if (b.WalkDay != today)
            {
                b.WalkDay = today;
                b.WalksToday = 0;
            }
            b.WalksToday++;
            b.Walks++;
            w.Total++;
            while (w.Places.Count <= sim.Place) w.Places.Add(0);
            w.Places[sim.Place]++;

            // kỷ niệm: lần đầu đi dạo / lần đầu tới nơi này
            bool firstWalk = !MemoryLog.Has(b, MemoryKind.FirstWalk);
            bool firstHere = !MemoryLog.Has(b, MemoryKind.FirstWalk, sim.Place) && !MemoryLog.Has(b, MemoryKind.NewPlace, sim.Place);
            r.NewPlace = firstHere;
            if (firstWalk) MemoryLog.Record(_pets, _bus, now, MemoryKind.FirstWalk, sim.Place, sim.Def.Name);
            else if (firstHere) MemoryLog.Record(_pets, _bus, now, MemoryKind.NewPlace, sim.Place, sim.Def.Name);

            // hoa ép vào sổ (loài mới: thêm Coin + kỷ niệm)
            int coins = loot.Coins;
            while (w.Flowers.Count < WalkPlaces.FlowerCount) w.Flowers.Add(0);
            for (int i = 0; i < WalkPlaces.FlowerCount; i++)
            {
                if (loot.Flowers[i] <= 0) continue;
                if (w.Flowers[i] == 0)
                {
                    r.NewFlowers.Add(i);
                    coins += _cfg.NewFlowerCoins;
                    MemoryLog.Record(_pets, _bus, now, MemoryKind.NewFlower, i, WalkPlaces.FlowerName(i));
                }
                w.Flowers[i] += loot.Flowers[i];
            }

            // bạn nhỏ
            if (loot.FriendMet)
            {
                while (b.Friends.Count <= sim.Place) b.Friends.Add(0);
                b.Friends[sim.Place]++;
                r.FriendMeets = b.Friends[sim.Place];
                r.NewFriend = r.FriendMeets == 1;
                if (r.NewFriend) MemoryLog.Record(_pets, _bus, now, MemoryKind.NewFriend, sim.Place, sim.Def.Friend, true);
            }

            // phần thưởng
            r.Coins = coins;
            if (coins > 0) _wallet?.Add(coins, "đi dạo " + sim.Def.Name);
            for (int i = 0; i < 4; i++)
                if (loot.Seeds[i] > 0)
                {
                    if (_seeds != null) _seeds.AddSeeds((CropKind)i, loot.Seeds[i]);
                    else
                    {
                        r.Coins += 5 * loot.Seeds[i];   // không có vườn rau: đổi hạt ra Coin
                        _wallet?.Add(5 * loot.Seeds[i], "hạt giống đi dạo");
                    }
                }

            // bé: vui, no (quả mọng), tốn sức, tập Tốc độ
            if (_pets.HasPet)
            {
                float full = Math.Min(1f, sim.Time / Math.Max(1f, _cfg.FullMoodAfter));
                float mood = _cfg.Mood * full + loot.Berries * _cfg.BerryMood + loot.Butterflies * _cfg.ButterflyMood;
                float before = _pets.Current.Needs.Mood;
                _pets.Spend(NeedType.Energy, _cfg.EnergyCost);
                _pets.Spend(NeedType.Satiety, _cfg.SatietyCost);
                if (_pets.HasPet && loot.Berries > 0) _pets.Care(NeedType.Satiety, loot.Berries * _cfg.BerrySatiety);
                if (_pets.HasPet && mood > 0f) _pets.Care(NeedType.Mood, mood);
                if (_pets.HasPet) r.MoodGained = Math.Max(0f, _pets.Current.Needs.Mood - before);
                r.SpeedGained = _evo.AddTraining(TrainingAxis.Speed, sim.Meters * _cfg.SpeedPerMeter);
            }
            _pets.Save();
            _log?.Info("[PawFit] Đi dạo " + sim.Def.Name + ": " + r.Found + " món, " + r.Coins + " Coin, " + r.Meters.ToString("0") + " m");
            _bus.Publish(new BondMoment(BondSource.Walk, "đi dạo " + sim.Def.Name));
            _bus.Publish(new WalkDone(sim.Place, r.Found));
            return r;
        }
    }

    /// <summary>1 lượt đi dạo đang diễn ra: chạy WalkSimulation theo thời gian thật, về nhà thì cộng thưởng (1 lần).</summary>
    public sealed class WalkSession
    {
        private readonly WalkService _svc;
        private readonly List<WalkEvent> _out = new List<WalkEvent>();
        private float _acc;

        internal WalkSession(WalkService svc, int place, ulong seed)
        {
            _svc = svc;
            Sim = new WalkSimulation(place, seed, svc.Config);
        }

        public WalkSimulation Sim { get; }
        public bool Finished { get; private set; }

        /// <summary>Phần thưởng (có sau khi về nhà).</summary>
        public WalkResult Result { get; private set; }

        public void Update(float dt)
        {
            if (Finished) return;
            float tick = Sim.Config.TickSeconds;
            _acc = Math.Min(_acc + Math.Max(0f, dt), 0.25f);
            while (_acc >= tick)
            {
                _acc -= tick;
                Sim.Step();
                _out.AddRange(Sim.Events);
                if (Sim.Done)
                {
                    Finish();
                    return;
                }
            }
        }

        public void Move(float x, float y)
        {
            if (!Finished) Sim.SetMove(x, y);
        }

        public void TakeEvents(List<WalkEvent> into)
        {
            into.AddRange(_out);
            _out.Clear();
        }

        /// <summary>Về nhà (hết giờ, hoặc bấm về sớm). Gọi nhiều lần cũng chỉ cộng thưởng 1 lần.</summary>
        public WalkResult Finish()
        {
            if (Finished) return Result;
            Finished = true;
            Sim.Finish();
            Result = _svc.Apply(Sim);
            return Result;
        }
    }
}
